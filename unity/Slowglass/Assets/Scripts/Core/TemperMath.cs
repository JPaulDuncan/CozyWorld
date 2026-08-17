using System;

namespace Slowglass.Core
{
    /// <summary>
    /// Pure temper mathematics. No state, no engine types.
    ///
    /// Deliberately free of UnityEngine.Mathf so the whole balance layer can run in
    /// a test harness and in the Python reference simulator without divergence.
    /// </summary>
    public static class TemperMath
    {
        public static float Clamp(float v, float lo, float hi) =>
            v < lo ? lo : (v > hi ? hi : v);

        public static float Clamp01(float v) => Clamp(v, 0f, 1f);

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float SmoothStep(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The habitat band: 1 inside [lo, hi], smoothstepping to 0 over a margin
        /// proportional to the band's own width, and hard 0 beyond that.
        ///
        /// The margin is proportional rather than absolute on purpose: a narrow band
        /// like century-fruit's [0.05, 0.22] gets a narrow shoulder, so it stays a
        /// genuinely precise target, while a broad band like heather's is forgiving.
        /// </summary>
        public static float BandFactor(float tau, float lo, float hi, float marginFraction)
        {
            if (tau >= lo && tau <= hi) return 1f;

            float margin = (hi - lo) * marginFraction;
            if (margin <= 0f) return 0f;

            float distance = tau < lo ? lo - tau : tau - hi;
            if (distance >= margin) return 0f;

            return SmoothStep(1f - distance / margin);
        }

        /// <summary>
        /// The player's effective tempo in a cell.
        ///
        ///     tau_player = 1 + (tau_local - 1) * (1 - ballast)
        ///
        /// ballast 0 means you are fully swept along by local time; ballast 1 means
        /// you keep your own clock perfectly. Base is 0.35, so the world does pull at
        /// you — standing in a fever zone is meant to feel like standing in a river.
        /// </summary>
        public static float PlayerTau(float localTau, float ballast) =>
            1f + (localTau - 1f) * (1f - Clamp01(ballast));

        /// <summary>Grains &lt;-&gt; tau, for one cell. 1 grain = 0.01 tau-cell.</summary>
        public static float GrainsToTau(float grains, float grainsPerTauCell) =>
            grainsPerTauCell <= 0f ? 0f : grains / grainsPerTauCell;

        public static float TauToGrains(float tau, float grainsPerTauCell) =>
            tau * grainsPerTauCell;

        /// <summary>
        /// Snaps a target temper to what a given ladle can actually place.
        ///
        /// Precision matters more than capacity: a Tier-1 ladle's 0.5 grain cannot
        /// land inside a band 0.17 wide, so whole categories of crop are gated behind
        /// a better tool. That reads as skill acquisition rather than as a wall.
        /// </summary>
        public static float QuantiseToLadle(float targetTau, float referenceTau, float grain)
        {
            if (grain <= 0f) return targetTau;
            float steps = (float)Math.Round((targetTau - referenceTau) / grain);
            return referenceTau + steps * grain;
        }

        /// <summary>The Sough's six-hour breath. Amplitude and period both live in
        /// basins.json, and the period is retunable once the Bellows is mended.</summary>
        public static float Oscillate(float baseTau, float amplitude, float periodHours, float hoursNow)
        {
            if (periodHours <= 0f) return baseTau;
            return baseTau + amplitude * (float)Math.Sin(2.0 * Math.PI * hoursNow / periodHours);
        }

        /// <summary>Shannon entropy of a temper distribution, normalised to [0,1].
        /// Binned in log-temper so that the 0.02-8.0 range is weighted evenly rather
        /// than dominated by the fast end.</summary>
        public static float NormalisedEntropy(IReadOnlyListFloat values, int bins, float tauMin, float tauMax)
        {
            if (values == null || values.Count == 0 || bins < 2) return 0f;

            var counts = new int[bins];
            double logLo = Math.Log(tauMin);
            double logSpan = Math.Log(tauMax) - logLo;
            if (logSpan <= 0) return 0f;

            for (int i = 0; i < values.Count; i++)
            {
                double frac = (Math.Log(Math.Max(values[i], tauMin)) - logLo) / logSpan;
                int index = (int)(frac * bins);
                if (index < 0) index = 0;
                if (index >= bins) index = bins - 1;
                counts[index]++;
            }

            double h = 0.0;
            int total = values.Count;
            for (int i = 0; i < bins; i++)
            {
                if (counts[i] == 0) continue;
                double p = (double)counts[i] / total;
                h -= p * Math.Log(p);
            }
            return (float)(h / Math.Log(bins));
        }
    }

    /// <summary>Tiny read-only float list view, so TemperMath can take either an
    /// array or a list without allocating or referencing engine collections.</summary>
    public interface IReadOnlyListFloat
    {
        int Count { get; }
        float this[int index] { get; }
    }

    public sealed class FloatArrayView : IReadOnlyListFloat
    {
        readonly float[] _values;
        readonly int _count;

        public FloatArrayView(float[] values, int count = -1)
        {
            _values = values ?? Array.Empty<float>();
            _count = count < 0 ? _values.Length : Math.Min(count, _values.Length);
        }

        public int Count => _count;
        public float this[int index] => _values[index];
    }
}
