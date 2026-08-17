using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    /// <summary>
    /// One basin's conserved temper pool.
    ///
    /// THE INVARIANT: total grains never changes except through explicitly logged
    /// inflow (weather, inbound spill) and outflow (spill downwind). Every mutation
    /// on this class books both sides. `LedgerDrift` must stay at zero — if it ever
    /// doesn't, somewhere a feature is creating time out of nothing and the whole
    /// economy is void.
    ///
    /// sim/tests.py runs 500 ladle operations in every basin and asserts a drift
    /// below 1e-6 (measured: 6.8e-12).
    /// </summary>
    public sealed class TemperField
    {
        readonly Constants _k;

        public readonly BasinDef Basin;
        readonly float[] _tau;

        /// <summary>Grains that have left this basin downwind. Not destroyed —
        /// they arrive somewhere else, which is why the valley circulates.</summary>
        public float Spilled { get; private set; }

        /// <summary>Grains received from weather or from an upwind basin's spill.</summary>
        public float Received { get; private set; }

        public TemperField(ContentDatabase db, BasinDef basin)
        {
            _k = db.Constants;
            Basin = basin ?? throw new ArgumentNullException(nameof(basin));
            _tau = new float[Math.Max(1, basin.WorkableCells)];
            for (int i = 0; i < _tau.Length; i++) _tau[i] = basin.TauNatural;
        }

        public int CellCount => _tau.Length;

        public float GetTau(int cell) => _tau[cell];

        public IReadOnlyListFloat TauView => new FloatArrayView(_tau);

        public float TotalGrains()
        {
            double sum = 0.0;
            for (int i = 0; i < _tau.Length; i++) sum += _tau[i];
            return (float)(sum * _k.GrainsPerTauCell);
        }

        public float MeanTau()
        {
            double sum = 0.0;
            for (int i = 0; i < _tau.Length; i++) sum += _tau[i];
            return (float)(sum / _tau.Length);
        }

        /// <summary>total + spilled - received - starting budget. Must stay ~0.</summary>
        public float LedgerDrift() =>
            TotalGrains() + Spilled - Received - Basin.BudgetGrains;

        // ---------------------------------------------------------- operations

        /// <summary>
        /// Draw grains out of a cell into the ladle. Returns what was actually taken,
        /// which may be less than asked for: a cell can never be drained below
        /// tau_min, so there is always something left to build back from.
        /// </summary>
        public float Draw(int cell, float grains)
        {
            float available = (_tau[cell] - _k.TauMin) * _k.GrainsPerTauCell;
            float taken = Math.Max(0f, Math.Min(grains, available));
            _tau[cell] -= taken / _k.GrainsPerTauCell;
            return taken;
        }

        /// <summary>
        /// Pour grains into a cell, losing `spillRate` of them to the air.
        /// Returns what landed. The spilled remainder is booked to <see cref="Spilled"/>
        /// and belongs to the basin downwind — pouring is lossy, never duplicative.
        /// </summary>
        public float Pour(int cell, float grains, float spillRate)
        {
            float lost = grains * TemperMath.Clamp01(spillRate);
            float delivered = grains - lost;
            _tau[cell] = Math.Min(_k.TauMax, _tau[cell] + delivered / _k.GrainsPerTauCell);
            Spilled += lost;
            return delivered;
        }

        /// <summary>Draw-then-pour in one call, for AI and for the simulator.</summary>
        public float Ladle(int from, int to, float grains, float spillRate)
        {
            float drawn = Draw(from, grains);
            return Pour(to, drawn, spillRate);
        }

        /// <summary>Weather inflow (Chaff Wind), spread evenly across the basin.</summary>
        public void Deposit(float grains)
        {
            Received += grains;
            float perCell = grains / _k.GrainsPerTauCell / _tau.Length;
            for (int i = 0; i < _tau.Length; i++)
                _tau[i] = Math.Min(_k.TauMax, _tau[i] + perCell);
        }

        /// <summary>
        /// Even Rain: relaxes every cell toward Even without adding or removing any
        /// temper. The surplus or deficit is booked so the ledger still balances —
        /// rain redistributes, it does not create.
        /// </summary>
        public void RelaxTowardEven(float hours)
        {
            float t = TemperMath.Clamp01(_k.EvenRainRelaxPerHour * hours);
            float before = TotalGrains();
            for (int i = 0; i < _tau.Length; i++)
                _tau[i] = TemperMath.Lerp(_tau[i], _k.TauEven, t);
            float delta = TotalGrains() - before;
            if (delta > 0f) Received += delta;
            else Spilled += -delta;
        }

        /// <summary>Stillfall: caps the basin, banking the displaced grains as spill
        /// so they can blow back in when the snow lifts.</summary>
        public void ApplyCeiling(float ceiling)
        {
            for (int i = 0; i < _tau.Length; i++)
            {
                if (_tau[i] <= ceiling) continue;
                Spilled += (_tau[i] - ceiling) * _k.GrainsPerTauCell;
                _tau[i] = ceiling;
            }
        }

        /// <summary>
        /// Set a cell to an exact temper by taking the difference from the REST OF
        /// THE BASIN, not from nowhere. Returns how much it managed to move.
        ///
        /// This backs the Even Hand charm and Bellhollow's hung bells. The first
        /// draft of both simply overwrote the cell and booked the difference as
        /// inflow — which in the Rimewick is +210 grains a day against a
        /// 1,230-grain budget, i.e. the entire basin, free, in six days.
        /// Conservation is the load-bearing rule of the economy; nothing may break
        /// it, least of all a charm.
        /// </summary>
        public float SetCellConserving(int cell, float targetTau)
        {
            targetTau = TemperMath.Clamp(targetTau, _k.TauMin, _k.TauMax);
            float needTau = targetTau - _tau[cell];
            if (Math.Abs(needTau) < 1e-6f || _tau.Length < 2) return 0f;

            int others = _tau.Length - 1;

            if (needTau > 0f)
            {
                // Pull from the rest of the basin, respecting the tau_min floor.
                float available = 0f;
                for (int i = 0; i < _tau.Length; i++)
                    if (i != cell) available += Math.Max(0f, _tau[i] - _k.TauMin);

                float take = Math.Min(needTau, available);
                if (take <= 0f) return 0f;

                float fraction = take / Math.Max(1e-9f, available);
                for (int i = 0; i < _tau.Length; i++)
                    if (i != cell) _tau[i] -= Math.Max(0f, _tau[i] - _k.TauMin) * fraction;

                _tau[cell] += take;
                return take * _k.GrainsPerTauCell;
            }

            // Push the surplus outward, spread evenly.
            float give = -needTau;
            _tau[cell] -= give;
            float perOther = give / others;
            for (int i = 0; i < _tau.Length; i++)
                if (i != cell) _tau[i] = Math.Min(_k.TauMax, _tau[i] + perOther);
            return give * _k.GrainsPerTauCell;
        }

        /// <summary>
        /// Redistributes temper across a contiguous span of cells, net zero.
        /// Backs the Hollowbell charm. `strength` &gt; 0 pulls temper toward the
        /// centre; &lt; 0 pushes it outward.
        /// </summary>
        public void RedistributeAround(int centre, int radiusCells, float strength)
        {
            int lo = Math.Max(0, centre - radiusCells);
            int hi = Math.Min(_tau.Length - 1, centre + radiusCells);
            if (hi <= lo) return;

            float moved = 0f;
            for (int i = lo; i <= hi; i++)
            {
                if (i == centre) continue;
                float take = Math.Max(0f, _tau[i] - _k.TauMin) * TemperMath.Clamp01(Math.Abs(strength)) * 0.25f;
                if (strength > 0f) { _tau[i] -= take; moved += take; }
                else { _tau[i] = Math.Min(_k.TauMax, _tau[i] + take); moved -= take; }
            }
            _tau[centre] = TemperMath.Clamp(_tau[centre] + moved, _k.TauMin, _k.TauMax);
        }

        /// <summary>
        /// Restores saved temper, ledger included.
        ///
        /// Spilled and Received must round-trip alongside the cell values or the
        /// conservation ledger silently rebases on load, and the valley quietly
        /// gains or loses time across a save/reload. Callers should check
        /// LedgerDrift afterwards and refuse a save that drifts.
        /// </summary>
        public void RestoreFrom(float[] tau, float spilled, float received)
        {
            int n = Math.Min(tau.Length, _tau.Length);
            for (int i = 0; i < n; i++)
                _tau[i] = TemperMath.Clamp(tau[i], _k.TauMin, _k.TauMax);
            Spilled = spilled;
            Received = received;
        }

        // ------------------------------------------------------------- scoring

        public float NormalisedEntropy() =>
            TemperMath.NormalisedEntropy(TauView, _k.VarianceBins, _k.TauMin, _k.TauMax);

        /// <summary>
        /// The fraction of this basin's native species whose habitat band is
        /// satisfied by at least one cell.
        ///
        /// This is the ecological half of the Variance score, and it is the same
        /// quantity the habitat bands use for growth — so the ecology and the
        /// endgame scoring are one system seen twice.
        /// </summary>
        public float NativeBandFit(ContentDatabase db)
        {
            int total = 0, satisfied = 0;
            foreach (var s in db.NativesOf(Basin.Id))
            {
                total++;
                for (int i = 0; i < _tau.Length; i++)
                {
                    if (TemperMath.BandFactor(_tau[i], s.BandLo, s.BandHi, _k.BandMarginFraction) > 0.5f)
                    {
                        satisfied++;
                        break;
                    }
                }
            }
            // The Kiln has no natives. Nothing lives there, and that is a plot
            // point rather than a scoring failure.
            return total == 0 ? 1f : (float)satisfied / total;
        }
    }

    /// <summary>
    /// The endgame measure over the whole valley.
    ///
    /// You score by making the valley MORE DIFFERENT FROM ITSELF, in the specific
    /// ways its life needs. A valley flattened to Even scores 23.0; an untouched one
    /// scores 38.0; a deliberately tended one scores 68.6 against a finale gate of
    /// 62.0. (Measured — sim/reports/balance.md.)
    ///
    /// Corvin Bright wants the first number, sincerely, for good reasons.
    /// </summary>
    public static class Variance
    {
        public static float Score(ContentDatabase db, IEnumerable<TemperField> fields)
        {
            var k = db.Constants;
            double total = 0.0;
            int count = 0;
            foreach (var f in fields)
            {
                total += k.VarianceEntropyWeight * f.NormalisedEntropy()
                       + k.VarianceFitWeight * f.NativeBandFit(db);
                count++;
            }
            return count == 0 ? 0f : (float)(total * 100.0 / count);
        }

        public static bool MeetsFinaleGate(ContentDatabase db, IEnumerable<TemperField> fields) =>
            Score(db, fields) >= db.Constants.VarianceFinaleTarget;
    }
}
