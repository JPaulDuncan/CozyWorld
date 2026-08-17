using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    /// <summary>
    /// Per-good demand saturation with half-life recovery.
    ///
    ///     on sale of n:  sat += n
    ///     over time:     sat *= 2^(-hours / halflife)
    ///     demand      =  clamp(1 / (1 + sat/K), floor, 1)
    ///
    /// Note what this does NOT do, because the design doc originally claimed it did:
    /// saturation alone does not defeat monoculture on a large farm. Once every good
    /// you produce is pinned at its floor, the ratio between them is unchanged.
    /// What defeats monoculture is PROCESSING — a pear and a pear-brandy saturate
    /// independently, so value-adding buys you a fresh market at demand 1.0.
    /// Measured at up to 4.17x, never a loss. See docs/04 section 4.2b.
    /// </summary>
    public sealed class Market
    {
        readonly ContentDatabase _db;
        readonly Dictionary<string, float> _saturation = new Dictionary<string, float>();

        public Market(ContentDatabase db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Advance(float hours)
        {
            if (hours <= 0f) return;
            var keys = new List<string>(_saturation.Keys);
            foreach (var id in keys)
            {
                if (!_db.Goods.TryGetValue(id, out var good)) { _saturation.Remove(id); continue; }
                float halflifeHours = Math.Max(1e-3f, good.HalflifeDays * 24f);
                float value = _saturation[id] * (float)Math.Pow(0.5, hours / halflifeHours);
                if (value < 1e-4f) _saturation.Remove(id);
                else _saturation[id] = value;
            }
        }

        public float SaturationOf(string goodId) =>
            _saturation.TryGetValue(goodId, out float v) ? v : 0f;

        public float Demand(string goodId)
        {
            if (!_db.Goods.TryGetValue(goodId, out var good)) return 0f;
            float raw = 1f / (1f + SaturationOf(goodId) / Math.Max(1e-3f, good.K));
            return TemperMath.Clamp(raw, good.Floor, 1f);
        }

        public float UnitPrice(string goodId, float depth)
        {
            if (!_db.Goods.TryGetValue(goodId, out var good)) return 0f;
            var k = _db.Constants;
            return good.Base
                 * (float)Math.Pow(depth / k.ValueDepthPivot, k.ValueDepthExponent)
                 * Demand(goodId);
        }

        /// <summary>
        /// Sells unit by unit so saturation bites within a single transaction — you
        /// cannot dodge the curve by dumping a whole harvest in one click.
        /// `shippingFee` is charged when selling from a basin with no market.
        /// </summary>
        public float Sell(string goodId, int quantity, float depth, float shippingFee = 0f)
        {
            if (quantity <= 0 || !_db.Goods.ContainsKey(goodId)) return 0f;

            float gross = 0f;
            for (int i = 0; i < quantity; i++)
            {
                gross += UnitPrice(goodId, depth);
                _saturation[goodId] = SaturationOf(goodId) + 1f;
            }
            return gross * (1f - TemperMath.Clamp01(shippingFee));
        }

        /// <summary>What the player would get right now, without actually selling.
        /// Backs the Beggar's Tally charm and the market board preview.</summary>
        public float Quote(string goodId, int quantity, float depth)
        {
            if (quantity <= 0 || !_db.Goods.TryGetValue(goodId, out var good)) return 0f;

            float saved = SaturationOf(goodId);
            float total = 0f;
            for (int i = 0; i < quantity; i++)
            {
                float raw = 1f / (1f + (saved + i) / Math.Max(1e-3f, good.K));
                float demand = TemperMath.Clamp(raw, good.Floor, 1f);
                var k = _db.Constants;
                total += good.Base * (float)Math.Pow(depth / k.ValueDepthPivot, k.ValueDepthExponent) * demand;
            }
            return total;
        }

        /// <summary>Days until this good's demand recovers to `target`. Shown by the
        /// Beggar's Tally as a forecast; the game is fully playable without it.</summary>
        public float DaysToRecover(string goodId, float target = 0.9f)
        {
            if (!_db.Goods.TryGetValue(goodId, out var good)) return 0f;
            float sat = SaturationOf(goodId);
            if (sat <= 0f) return 0f;

            float targetSat = good.K * (1f / TemperMath.Clamp(target, 0.01f, 1f) - 1f);
            if (sat <= targetSat) return 0f;
            return good.HalflifeDays * (float)(Math.Log(sat / targetSat) / Math.Log(2.0));
        }

        // ------------------------------------------------------------ chaff

        /// <summary>
        /// The Chaffherd's rates. A 15x spread, deliberately: if money could buy
        /// temper at a fair price the game collapses into "earn marks, buy fast time,
        /// earn more marks", an unbounded compounding loop.
        /// </summary>
        public float CostToBuyChaff(float grains) => grains * _db.Constants.ChaffSellPrice;

        public float ValueOfSellingChaff(float grains) => grains * _db.Constants.ChaffBuyPrice;

        /// <summary>Always negative. sim/tests.py asserts it.</summary>
        public float ChaffRoundTripProfit(float grains) =>
            ValueOfSellingChaff(grains) - CostToBuyChaff(grains);
    }

    /// <summary>A stack of a good carrying its Depth. Depth travels with the item
    /// everywhere in the game — it is what makes a slow-grown pear a different
    /// object from a fast-grown one rather than the same object with a bigger number.</summary>
    public struct ItemStack
    {
        public string GoodId;
        public int Quantity;
        public float Depth;

        public ItemStack(string goodId, int quantity, float depth)
        {
            GoodId = goodId;
            Quantity = quantity;
            Depth = depth;
        }

        public bool IsEmpty => Quantity <= 0 || string.IsNullOrEmpty(GoodId);

        /// <summary>
        /// Storage decay: goods held in fast temper lose Depth. This is what stops
        /// the obvious exploit of warehousing everything in the Cinderstep, and it
        /// is why the Ashheart charm matters. Zero at or below Even.
        /// </summary>
        public void Decay(Constants k, float localTau, float hours)
        {
            if (localTau <= 1f) return;
            Depth = Math.Max(0f, Depth - k.StorageDepthDecayPerHour * (localTau - 1f) * hours);
        }
    }
}
