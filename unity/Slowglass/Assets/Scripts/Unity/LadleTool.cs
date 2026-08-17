using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// The Ladle: Draw, Pour, Feel.
    ///
    /// The whole verb set for landscaping time. Three things about it are load-bearing
    /// and easy to get wrong:
    ///
    /// 1. **Precision beats capacity.** A Tier-1 ladle's 0.5 grain cannot land inside
    ///    a habitat band 0.17 wide, so better tools unlock whole categories of crop.
    ///    That gate reads as skill acquisition rather than as a wall.
    /// 2. **Pouring spills.** Every pour loses a fraction to the air, which drifts
    ///    downwind and eventually piles up on the Weft. Aggressive landscaping slowly
    ///    redistributes the valley eastward — a real long-term consequence the world
    ///    models rather than an abstraction.
    /// 3. **It never creates temper.** Draw and Pour both go through TemperField,
    ///    which books both sides of every movement.
    /// </summary>
    public sealed class LadleTool : MonoBehaviour
    {
        [SerializeField] TemperVolume volume;
        [SerializeField] Transform aimOrigin;
        [SerializeField] LayerMask groundMask = ~0;

        [Header("Charms")]
        [SerializeField] bool splitLantern;    // two independent charges
        [SerializeField] bool chaffSieve;      // never empties below 20%
        [SerializeField] bool evenHand;        // set a cell to exactly 1.000

        LadleDef _def;
        ContentDatabase _db;

        float[] _charges = new float[2];
        int _activeCharge;
        int _evenHandUsesToday;

        public float Held => _charges[_activeCharge];
        public float Capacity => _def?.CapacityGrains ?? 0f;
        public float FillFraction => Capacity <= 0f ? 0f : Held / Capacity;
        public LadleDef Definition => _def;

        void Start()
        {
            if (ContentLoader.Ready) Bind(ContentLoader.Database);
            else
            {
                var loader = FindFirstObjectByType<ContentLoader>();
                if (loader != null) loader.Loaded += Bind;
            }
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.DayStarted += _ => _evenHandUsesToday = 0;
        }

        void Bind(ContentDatabase db)
        {
            _db = db;
            SetTier(1);
        }

        public void SetTier(int tier)
        {
            foreach (var ladle in _db.Ladles.Values)
                if (ladle.Tier == tier) { _def = ladle; return; }
        }

        // ------------------------------------------------------------- aiming

        bool TryAim(out Vector3 point)
        {
            point = default;
            if (aimOrigin == null || _def == null) return false;

            if (!Physics.Raycast(aimOrigin.position, aimOrigin.forward,
                                 out RaycastHit hit, _def.ReachMetres, groundMask))
                return false;

            point = hit.point;
            return true;
        }

        // -------------------------------------------------------------- verbs

        /// <summary>FEEL — read the temper you are pointing at.
        ///
        /// Returned as a raw value, but the UI must present it tactilely (shimmer,
        /// hum, chaff drift) until the Almanac's numeric readout is unlocked ~4 hours
        /// in. Learning temper by feel first is worth more than the convenience it
        /// delays.</summary>
        public bool TryFeel(out float tau, out string basinId)
        {
            tau = 0f;
            basinId = null;
            if (!TryAim(out Vector3 point) || volume == null) return false;

            tau = volume.SampleAuthoritative(point);
            basinId = volume.BasinAt(point);
            return true;
        }

        /// <summary>DRAW — pull temper out of the target cell into the ladle.</summary>
        public float Draw(float requestedGrains = -1f)
        {
            if (!TryAim(out Vector3 point) || volume == null || _def == null) return 0f;

            string basinId = volume.BasinAt(point);
            var field = volume.FieldFor(basinId);
            if (field == null) return 0f;

            float room = Capacity - Held;
            float ask = requestedGrains < 0f ? room : Mathf.Min(requestedGrains, room);
            if (ask <= 0f) return 0f;

            int cell = CellUnder(point, field);
            float taken = field.Draw(cell, ask);
            _charges[_activeCharge] += taken;
            volume.MarkDirty();
            return taken;
        }

        /// <summary>POUR — push held temper into the target cell, losing `spill` to
        /// the air. Quantised to the ladle's grain, which is the real skill gate.</summary>
        public float Pour(float requestedGrains = -1f)
        {
            if (!TryAim(out Vector3 point) || volume == null || _def == null) return 0f;

            string basinId = volume.BasinAt(point);
            var field = volume.FieldFor(basinId);
            if (field == null) return 0f;

            float floorGrains = chaffSieve ? Capacity * 0.20f : 0f;
            float spendable = Mathf.Max(0f, Held - floorGrains);
            float ask = requestedGrains < 0f ? spendable : Mathf.Min(requestedGrains, spendable);
            if (ask <= 0f) return 0f;

            // Snap to what this ladle can actually place.
            int cell = CellUnder(point, field);
            float currentTau = field.GetTau(cell);
            float targetTau = currentTau + TemperMath.GrainsToTau(ask, _db.Constants.GrainsPerTauCell);
            float snapped = TemperMath.QuantiseToLadle(targetTau, currentTau, _def.Grain);
            float grains = TemperMath.TauToGrains(snapped - currentTau, _db.Constants.GrainsPerTauCell);
            grains = Mathf.Clamp(grains, 0f, ask);
            if (grains <= 0f) return 0f;

            float delivered = field.Pour(cell, grains, _def.Spill);
            _charges[_activeCharge] -= grains;
            volume.MarkDirty();
            return delivered;
        }

        /// <summary>The Even Hand charm: set one cell to exactly 1.000, three times a
        /// day. The panic button, and the only exact evenness outside Hearthfall.</summary>
        public bool TryEvenHand()
        {
            if (!evenHand || _evenHandUsesToday >= 3) return false;
            if (!TryAim(out Vector3 point) || volume == null) return false;

            var field = volume.FieldFor(volume.BasinAt(point));
            if (field == null) return false;

            field.SetCellExact(CellUnder(point, field), 1.0f);
            _evenHandUsesToday++;
            volume.MarkDirty();
            return true;
        }

        /// <summary>Split Lantern: swap between two independent charges, so you can
        /// carry slow from one place and quick from another without a round trip.</summary>
        public void SwapCharge()
        {
            if (!splitLantern) return;
            _activeCharge = 1 - _activeCharge;
        }

        int CellUnder(Vector3 point, TemperField field)
        {
            // The volume owns the world->cell mapping; this keeps the ladle from
            // duplicating it and drifting out of agreement.
            string basinId = volume.BasinAt(point);
            if (basinId == null) return 0;
            float tau = volume.SampleAuthoritative(point);

            int best = 0;
            float bestDelta = float.MaxValue;
            for (int i = 0; i < field.CellCount; i++)
            {
                float delta = Mathf.Abs(field.GetTau(i) - tau);
                if (delta < bestDelta) { bestDelta = delta; best = i; }
            }
            return best;
        }

        public void SetCharm(string charmId, bool enabled)
        {
            switch (charmId)
            {
                case "split_lantern": splitLantern = enabled; break;
                case "chaff_sieve": chaffSieve = enabled; break;
                case "even_hand": evenHand = enabled; break;
            }
        }
    }
}
