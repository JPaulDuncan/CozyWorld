using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    public enum FiringOutcome { OnCurve, Overfired, Underfired }

    public sealed class CraftResult
    {
        public bool Success;
        public string Reason;
        public ItemStack Output;
        public ItemStack Byproduct;      // grog from a cracked firing — never nothing
        public FiringOutcome Outcome = FiringOutcome.OnCurve;
    }

    /// <summary>
    /// Recipe resolution: Depth propagation, gate checks, and the firing curve.
    ///
    /// The cozy contract is enforced here (docs/01 pillar P4): there is no path
    /// through this class that returns empty hands. An over-fired pot becomes grog,
    /// which is a real input to stronger bodies; an under-fired one is soft but
    /// usable, or can be re-fired.
    /// </summary>
    public sealed class Crafting
    {
        readonly ContentDatabase _db;

        public Crafting(ContentDatabase db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        /// <summary>Is this recipe offerable given the Depths on hand?</summary>
        public bool CanCraft(RecipeDef recipe, IReadOnlyDictionary<string, ItemStack> inventory, out string reason)
        {
            foreach (var input in recipe.Inputs)
            {
                if (!inventory.TryGetValue(input.GoodId, out var stack) || stack.Quantity < input.Qty)
                {
                    reason = $"Not enough {NameOf(input.GoodId)}";
                    return false;
                }
                if (stack.Depth < recipe.MinInputDepth - 1e-4f)
                {
                    reason = $"{NameOf(input.GoodId)} is too shallow " +
                             $"(Depth {stack.Depth:0.0}, needs {recipe.MinInputDepth:0.0})";
                    return false;
                }
            }

            if (recipe.RequiresFuel &&
                (!inventory.TryGetValue(recipe.FuelGoodId, out var fuel) || fuel.Quantity < recipe.FuelQty))
            {
                reason = $"Not enough {NameOf(recipe.FuelGoodId)}";
                return false;
            }

            reason = null;
            return true;
        }

        string NameOf(string goodId) =>
            _db.Goods.TryGetValue(goodId, out var g) ? g.Name : goodId;

        /// <summary>
        /// Resolves the output Depth from the input Depths.
        ///
        /// `curve` is the kiln: the player steers local temper over the burn and the
        /// result is the time-weighted mean of tau^-0.5, normalised. `curveQuality`
        /// is 0..1, how well they held the target shape.
        /// </summary>
        public float ResolveDepth(RecipeDef recipe, IReadOnlyDictionary<string, ItemStack> inventory,
                                  float curveQuality = 1f)
        {
            if (recipe.Inputs.Count == 0) return 0f;

            float sum = 0f, min = float.MaxValue, weightedSum = 0f, weight = 0f;
            foreach (var input in recipe.Inputs)
            {
                float d = inventory.TryGetValue(input.GoodId, out var s) ? s.Depth : 0f;
                sum += d;
                if (d < min) min = d;
                weightedSum += d * input.Qty;
                weight += input.Qty;
            }
            float mean = sum / recipe.Inputs.Count;

            float depth;
            switch (recipe.DepthMode)
            {
                case "min":
                    depth = min;
                    break;
                case "bonus":
                    depth = mean + recipe.DepthBonus;
                    break;
                case "weighted":
                    depth = weight > 0f ? weightedSum / weight : mean;
                    break;
                case "curve":
                    depth = mean + _db.FiringCurveMaxDepthGain * TemperMath.Clamp01(curveQuality);
                    break;
                default:
                    depth = mean;
                    break;
            }
            return Math.Min(recipe.OutputDepthMax, Math.Max(0f, depth));
        }

        /// <summary>
        /// Runs a recipe. `curveQuality` is only consulted for `curve` recipes.
        /// `kilnskin` is the accessibility charm: no failure, but Depth capped at 4.
        /// </summary>
        public CraftResult Craft(RecipeDef recipe, IReadOnlyDictionary<string, ItemStack> inventory,
                                 float curveQuality = 1f, bool kilnskin = false, bool grogTooth = false)
        {
            if (!CanCraft(recipe, inventory, out string reason))
                return new CraftResult { Success = false, Reason = reason };

            bool isFiring = recipe.DepthMode == "curve";
            var outcome = FiringOutcome.OnCurve;

            if (isFiring && !kilnskin)
            {
                float deviation = 1f - TemperMath.Clamp01(curveQuality);
                if (deviation > _db.FiringCrackTolerance)
                    outcome = FiringOutcome.Overfired;
                else if (curveQuality < 0.62f)
                    outcome = FiringOutcome.Underfired;
            }

            if (outcome == FiringOutcome.Overfired)
            {
                // Cracked. Not a loss — grog is a real material, and 30 failures
                // earn the Grog Tooth charm, which makes being bad at firing into
                // its own viable economy.
                int inputUnits = 0;
                foreach (var input in recipe.Inputs) inputUnits += input.Qty;
                int grog = inputUnits * 2 * (grogTooth ? 2 : 1);
                return new CraftResult
                {
                    Success = true,
                    Outcome = FiringOutcome.Overfired,
                    Reason = "Cracked in the cooling. The pieces will make good grog.",
                    Output = default,
                    Byproduct = new ItemStack("grog", grog, grogTooth ? 6f : 3f),
                };
            }

            float depth = ResolveDepth(recipe, inventory, curveQuality);
            if (kilnskin && isFiring)
                depth = Math.Min(depth, _db.KilnskinDepthCap);
            if (outcome == FiringOutcome.Underfired)
                depth *= 0.6f;

            return new CraftResult
            {
                Success = true,
                Outcome = outcome,
                Reason = outcome == FiringOutcome.Underfired
                    ? "Soft-bodied. Usable, or put it back in."
                    : null,
                Output = new ItemStack(recipe.OutputGoodId, recipe.OutputQty, depth),
            };
        }

        /// <summary>How long this recipe takes at a given local temper. Processing
        /// obeys the same clock as everything else — park a brew in slow ground and
        /// it takes longer in valley hours but no longer in yours.</summary>
        public float HoursAt(RecipeDef recipe, float localTau) =>
            localTau <= 0f ? float.PositiveInfinity : recipe.Hours / localTau;

        /// <summary>
        /// Proves every Depth gate in the content is satisfiable.
        ///
        /// Run from an editor validation menu. This is the check that caught bell
        /// bronze requiring Depth 4 from emberkin, which caps at 3 — and bell bronze
        /// gates two Regulators, so it was a hard progression softlock that nothing
        /// else would have found until a playtester hit it twenty hours in.
        /// </summary>
        public List<string> ValidateGates()
        {
            var problems = new List<string>();

            foreach (var recipe in _db.Recipes.Values)
            {
                if (recipe.MinInputDepth <= 0f) continue;
                foreach (var input in recipe.Inputs)
                {
                    float max = _db.MaxAchievableDepth(input.GoodId);
                    if (max < recipe.MinInputDepth - 1e-4f)
                        problems.Add(
                            $"UNMAKEABLE: recipe '{recipe.Id}' needs {input.GoodId} at Depth " +
                            $"{recipe.MinInputDepth:0.0}, but it caps at {max:0.00}");
                }
            }

            foreach (var reg in _db.Regulators.Values)
            {
                for (int i = 0; i < reg.CostGoods.Count; i++)
                {
                    float need = i < reg.CostGoodMinDepth.Count ? reg.CostGoodMinDepth[i] : 0f;
                    float max = _db.MaxAchievableDepth(reg.CostGoods[i].GoodId);
                    if (max < need - 1e-4f)
                        problems.Add(
                            $"SOFTLOCK: Regulator '{reg.Id}' needs {reg.CostGoods[i].GoodId} at Depth " +
                            $"{need:0.0}, but it caps at {max:0.00}");
                }
            }

            return problems;
        }
    }
}
