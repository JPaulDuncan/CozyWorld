using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// One planted cell.
    ///
    /// The plot does almost nothing itself — CropModel owns the maths, and it is the
    /// same code path the Python simulator validates. This class exists to hold the
    /// state, subscribe to the clock, and make the plant visibly grow at local rate.
    /// </summary>
    public sealed class PlotBehaviour : MonoBehaviour
    {
        [SerializeField] TemperVolume volume;
        [SerializeField] Transform plantVisual;
        [SerializeField] string speciesId;

        [Header("Charms")]
        [SerializeField] bool patientThumb;   // Depth 7+ harvests don't consume the plant
        [SerializeField] bool longWick;       // keeps simulating while you sleep

        ContentDatabase _db;
        CropModel _crop;

        [SerializeField] float growth;
        [SerializeField] float depth;

        public bool IsPlanted => _crop != null;
        public bool IsRipe => growth >= 1f;
        public float Growth => growth;
        public float Depth => depth;
        public string SpeciesId => speciesId;
        public bool LongWick => longWick;

        [SerializeField] WeatherDirector weather;

        /// <summary>
        /// Local temper at this plot: the conserved field, the Sough's breath, and
        /// any active Fever Haze.
        ///
        /// Fever is applied HERE rather than to the field, because it multiplies the
        /// rate things experience without adding temper to the basin. Folding it into
        /// the field would have created grains from weather and broken conservation.
        /// (It was left out of this getter entirely in the first draft, which meant
        /// Fever Haze — a headline weather event — did nothing to crops at all.)
        /// </summary>
        public float Tau
        {
            get
            {
                if (volume == null) return 1f;
                float tau = volume.SampleAuthoritative(transform.position);
                if (weather != null)
                {
                    string basinId = volume.BasinAt(transform.position);
                    if (basinId != null) tau *= weather.FeverMultiplier(basinId);
                }
                return tau;
            }
        }

        /// <summary>How well the current temper suits what is planted. 0 means the
        /// plant is outside its habitat band and is not growing at all — which the
        /// visual must communicate clearly, because "nothing is happening" is the
        /// single most confusing state in the game.</summary>
        public float BandFit => _crop == null ? 0f : _crop.Band(Tau);

        void Start()
        {
            if (ContentLoader.Ready) Bind(ContentLoader.Database);
            else
            {
                var loader = FindFirstObjectByType<ContentLoader>();
                if (loader != null) loader.Loaded += Bind;
            }
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked += OnHour;
        }

        void OnDestroy()
        {
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked -= OnHour;
        }

        void Bind(ContentDatabase db)
        {
            _db = db;
            if (!string.IsNullOrEmpty(speciesId)) Sow(speciesId);
        }

        public bool Sow(string id)
        {
            if (_db == null || !_db.Species.TryGetValue(id, out var species) || !species.Growable)
                return false;

            speciesId = id;
            _crop = new CropModel(_db, species);
            growth = 0f;
            depth = 0f;
            return true;
        }

        void OnHour(float hours)
        {
            if (_crop == null) return;
            _crop.Advance(ref growth, ref depth, Tau, hours);
            UpdateVisual();
        }

        void UpdateVisual()
        {
            if (plantVisual == null) return;

            // Scale with growth, but ALSO play the plant's idle animation at local
            // temper — ambient motion coupling is the honest cue for temper, because
            // it isn't an effect layered on top, it's the simulation being visible.
            plantVisual.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, Mathf.Clamp01(growth));

            var animator = plantVisual.GetComponent<Animator>();
            if (animator != null) animator.speed = Tau;
        }

        /// <summary>
        /// Harvest. Returns an empty stack if not ripe.
        ///
        /// The Patient Thumb charm makes a Depth-7+ harvest non-destructive: the plant
        /// resets to G=0 and keeps its roots, which turns a century-fruit tree from a
        /// one-shot into an orchard and is the reason to invest in the Rimewick at all.
        /// </summary>
        public ItemStack Harvest()
        {
            if (_crop == null || growth < 1f) return default;

            float tau = Tau;
            var stack = new ItemStack(_crop.Species.GoodId, _crop.YieldAt(tau), depth);

            bool perennial = patientThumb && depth >= 7f;
            growth = 0f;
            depth = 0f;
            if (!perennial)
            {
                _crop = null;
                speciesId = null;
            }
            UpdateVisual();
            return stack;
        }

        /// <summary>Advances the plot through a sleep. Only plots with the Long Wick
        /// keep running — and there is only ever one, so choosing which plot deserves
        /// it is a real weekly decision.</summary>
        public void AdvanceThroughSleep(float hours)
        {
            if (_crop == null || !longWick) return;
            _crop.Advance(ref growth, ref depth, Tau, hours);
            UpdateVisual();
        }

        /// <summary>What the player should aim the ladle at for this crop. Surfaced by
        /// the Almanac once the numeric readout is unlocked; before that the player
        /// finds it by feel, which is the intended way to learn it.</summary>
        public float RecommendedTau() => _crop?.TauOptimal() ?? 1f;

        public void SetCharm(string charmId, bool enabled)
        {
            switch (charmId)
            {
                case "patient_thumb": patientThumb = enabled; break;
                case "long_wick": longWick = enabled; break;
            }
        }
    }
}
