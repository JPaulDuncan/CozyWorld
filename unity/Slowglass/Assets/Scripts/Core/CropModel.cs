using System;

namespace Slowglass.Core
{
    /// <summary>
    /// Growth, Depth, yield and value for one growable species.
    ///
    /// These formulas are the game. They are stated in docs/04, implemented here,
    /// mirrored in sim/model.py, and asserted against a numeric integration by
    /// sim/tests.py (worst relative error 0.0026). If you change one, change all
    /// four, and re-run `python3 -m sim.tests`.
    ///
    ///     GROWTH  dG/dt = (tau^ge / T) * band(tau)          harvest at G >= 1
    ///     DEPTH   dD/dt = r * tau^(-de) * band(tau)         clamped to [0, DepthMax]
    ///     YIELD   n     = max(1, floor(base_yield * tau^ye))
    ///     VALUE   p     = base * (D / pivot)^ve * demand
    /// </summary>
    public sealed class CropModel
    {
        readonly ContentDatabase _db;
        readonly Constants _k;

        public readonly SpeciesDef Species;
        public readonly GoodDef Good;

        public CropModel(ContentDatabase db, SpeciesDef species)
        {
            if (species == null) throw new ArgumentNullException(nameof(species));
            if (!species.Growable)
                throw new ArgumentException($"'{species.Id}' is fauna, not a crop", nameof(species));

            _db = db;
            _k = db.Constants;
            Species = species;
            db.Goods.TryGetValue(species.GoodId, out Good);
        }

        public float BandLo => Species.BandLo;
        public float BandHi => Species.BandHi;

        // ------------------------------------------------------------ habitat

        /// <summary>1 inside the band, smoothstepping to 0 over a margin outside it.
        /// Outside the margin a crop does not grow *at all* — which is why the map
        /// matters, and why a flattened valley is a dead one.</summary>
        public float Band(float tau) =>
            TemperMath.BandFactor(tau, Species.BandLo, Species.BandHi, _k.BandMarginFraction);

        // -------------------------------------------------- closed-form results

        public float HoursToMaturity(float tau)
        {
            float rate = (float)Math.Pow(tau, _k.GrowthTauExponent) / Species.T * Band(tau);
            return rate <= 0f ? float.PositiveInfinity : 1f / rate;
        }

        public float DepthAtMaturity(float tau)
        {
            float hours = HoursToMaturity(tau);
            if (float.IsInfinity(hours)) return 0f;
            float depth = Species.R * (float)Math.Pow(tau, -_k.DepthTauExponent) * hours;
            return Math.Min(Species.DepthMax, depth);
        }

        public int YieldAt(float tau)
        {
            if (Band(tau) <= 0f) return 0;
            double n = Species.BaseYield * Math.Pow(tau, _k.YieldTauExponent);
            return Math.Max(1, (int)Math.Floor(n + 1e-9));
        }

        /// <summary>
        /// The temper at which Depth exactly reaches its cap: tau_cap = (rT/Dmax)^(2/3).
        ///
        /// Below it you accrue Depth you cannot bank; above it you trade Depth for
        /// speed. So it is also the revenue optimum — and it is different for every
        /// crop, which is what makes allocating a conserved temper budget a puzzle
        /// rather than a lookup.
        /// </summary>
        public float TauCap()
        {
            if (Species.DepthMax <= 0f) return _k.TauMin;
            return (float)Math.Pow(Species.R * Species.T / Species.DepthMax, 2.0 / 3.0);
        }

        /// <summary>TauCap clamped into the habitat band — the temper a player
        /// should actually aim the ladle at.</summary>
        public float TauOptimal() => TemperMath.Clamp(TauCap(), Species.BandLo, Species.BandHi);

        /// <summary>Deepest this crop can be grown anywhere in its band. Depth rises
        /// as temper falls, so this is evaluated at the slow edge.</summary>
        public float MaxAchievableDepth() => DepthAtMaturity(Species.BandLo);

        // --------------------------------------------------------------- value

        public float UnitValue(float depth, float demand = 1f)
        {
            if (Good == null) return 0f;
            return Good.Base * (float)Math.Pow(depth / _k.ValueDepthPivot, _k.ValueDepthExponent) * demand;
        }

        public float MarksPerHour(float tau, float demand = 1f)
        {
            float hours = HoursToMaturity(tau);
            if (float.IsInfinity(hours) || hours <= 0f) return 0f;
            return UnitValue(DepthAtMaturity(tau), demand) * YieldAt(tau) / hours;
        }

        // ----------------------------------------------------------- stepping

        /// <summary>Advances one plot. Returns true when it has become harvestable.
        /// Callers own the harvest so that perennials (the Patient Thumb charm) can
        /// reset growth without losing the plant.</summary>
        public bool Advance(ref float growth, ref float depth, float tau, float hours)
        {
            float band = Band(tau);
            if (band <= 0f) return false;

            growth += (float)Math.Pow(tau, _k.GrowthTauExponent) / Species.T * band * hours;
            depth = Math.Min(Species.DepthMax,
                             depth + Species.R * (float)Math.Pow(tau, -_k.DepthTauExponent) * band * hours);
            return growth >= 1f;
        }
    }
}
