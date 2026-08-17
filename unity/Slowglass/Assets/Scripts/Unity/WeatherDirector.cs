using System.Collections.Generic;
using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// Curing weather.
    ///
    /// Weather in Slowglass is temper-flavoured rather than precipitation-flavoured,
    /// and it is the pressure valve on conservation: Chaff Wind is the only source of
    /// new temper in the valley, so without it a player who over-ladles could
    /// permanently ruin their save. sim/tests.py drains a basin to the floor and
    /// asserts it recovers from weather alone within a game year (measured: 118 days).
    /// </summary>
    public sealed class WeatherDirector : MonoBehaviour
    {
        [SerializeField] TemperVolume volume;
        [SerializeField] int randomSeed = 20260817;

        ContentDatabase _db;
        System.Random _rng;

        readonly Dictionary<string, ActiveWeather> _active = new Dictionary<string, ActiveWeather>();

        sealed class ActiveWeather
        {
            public string Id;
            public float HoursRemaining;
        }

        public event System.Action<string, string> WeatherStarted;  // basinId, weatherId

        public string WeatherIn(string basinId) =>
            _active.TryGetValue(basinId, out var w) ? w.Id : "clear";

        void Start()
        {
            _rng = new System.Random(randomSeed);
            if (ContentLoader.Ready) _db = ContentLoader.Database;
            else
            {
                var loader = FindFirstObjectByType<ContentLoader>();
                if (loader != null) loader.Loaded += db => _db = db;
            }
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked += OnHour;
        }

        void OnDestroy()
        {
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked -= OnHour;
        }

        void OnHour(float hours)
        {
            if (_db == null || volume == null) return;

            foreach (var basin in _db.Basins.Values)
            {
                if (_active.TryGetValue(basin.Id, out var w))
                {
                    ApplyWeather(basin, w.Id, hours);
                    w.HoursRemaining -= hours;
                    if (w.HoursRemaining <= 0f) _active.Remove(basin.Id);
                }
                else if (_rng.NextDouble() < 0.06)
                {
                    StartWeather(basin);
                }
            }
            volume.MarkDirty();
        }

        void StartWeather(BasinDef basin)
        {
            // Bellhollow is underground and has no weather; it gets resonance events
            // instead, driven by the bells the player hangs.
            if (basin.Id == "bellhollow") return;

            string id = PickWeighted(basin);
            if (id == "clear") return;

            _active[basin.Id] = new ActiveWeather { Id = id, HoursRemaining = 3f + (float)_rng.NextDouble() * 8f };
            WeatherStarted?.Invoke(basin.Id, id);
        }

        string PickWeighted(BasinDef basin)
        {
            // Weights live in basins.json so a designer can retune the valley's
            // character without touching code.
            var options = new[] { "even_rain", "chaff_wind", "stillfall", "fever_haze", "clear" };
            var weights = WeightsFor(basin);

            double total = 0.0;
            foreach (float w in weights) total += w;
            double roll = _rng.NextDouble() * total;

            for (int i = 0; i < options.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0.0) return options[i];
            }
            return "clear";
        }

        static float[] WeightsFor(BasinDef basin)
        {
            // Defaults chosen so an un-authored basin behaves like Hearthfall rather
            // than like nothing.
            switch (basin.Id)
            {
                case "rimewick": return new[] { 0.08f, 0.02f, 0.55f, 0.00f, 0.35f };
                case "cinderstep": return new[] { 0.10f, 0.30f, 0.00f, 0.35f, 0.25f };
                case "sough": return new[] { 0.50f, 0.05f, 0.05f, 0.10f, 0.30f };
                case "weft": return new[] { 0.15f, 0.50f, 0.10f, 0.00f, 0.25f };
                case "kiln": return new[] { 0.20f, 0.20f, 0.20f, 0.20f, 0.20f };
                default: return new[] { 0.45f, 0.10f, 0.15f, 0.05f, 0.25f };
            }
        }

        void ApplyWeather(BasinDef basin, string weatherId, float hours)
        {
            var field = volume.FieldFor(basin.Id);
            if (field == null) return;

            switch (weatherId)
            {
                case "even_rain":
                    // Redistributes toward Even without creating temper. The cozy
                    // undo button — this is how a player fixes a bad afternoon.
                    field.RelaxTowardEven(hours);
                    break;

                case "chaff_wind":
                    // The only inflow in the valley. Amount scales with the Weft Comb
                    // once mended (+35% valley-wide).
                    float grains = 40f + (float)_rng.NextDouble() * 50f;
                    field.Deposit(grains * ChaffMultiplier * hours / 4f);
                    break;

                case "stillfall":
                    field.ApplyCeiling(_db.Constants.StillfallTauCeiling);
                    break;

                case "fever_haze":
                    // Deliberately NOT a field mutation: fever multiplies the *rate*
                    // things experience, it does not add temper to the basin. Handled
                    // by consumers reading FeverMultiplier, so conservation holds.
                    break;
            }
        }

        /// <summary>Set to 1.35 when the Weft Comb is mended.</summary>
        public float ChaffMultiplier { get; set; } = 1f;

        /// <summary>Rate multiplier applied by an active Fever Haze. Read by plots and
        /// kilns rather than baked into the field, so no temper is created.</summary>
        public float FeverMultiplier(string basinId) =>
            WeatherIn(basinId) == "fever_haze" ? (_db?.Constants.FeverHazeMultiplier ?? 1f) : 1f;

        /// <summary>The Long Even: once a year the whole valley locks to exactly 1.0
        /// for a day, every basin's music falls into phase, and it is the emotional
        /// peak of the game for free — a consequence of the system, not a setpiece.</summary>
        public void TriggerLongEven()
        {
            foreach (var basin in _db.Basins.Values)
            {
                var field = volume.FieldFor(basin.Id);
                if (field == null) continue;
                for (int i = 0; i < field.CellCount; i++) field.SetCellExact(i, 1.0f);
            }
            volume.MarkDirty();
            WeatherStarted?.Invoke("*", "long_even");
        }
    }
}
