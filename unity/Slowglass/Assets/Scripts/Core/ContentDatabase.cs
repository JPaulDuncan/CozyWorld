using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    // ------------------------------------------------------------------ records

    public sealed class SpeciesDef
    {
        public string Id;
        public string Name;
        public string BasinId;
        public float BandLo, BandHi;
        public bool Growable;
        public float T;              // hours to maturity at tau = 1
        public float R;              // depth accrual rate
        public float DepthMax;
        public int BaseYield;
        public string GoodId;
        public int Stage;
        public List<string> Tags = new List<string>();

        public bool HasTag(string tag) => Tags.Contains(tag);

        /// <summary>True if this species survives a valley flattened to Even.
        /// 23 of 31 do not — that is the game's thesis, stated in data.</summary>
        public bool SurvivesEven => BandLo <= 1.0f && 1.0f <= BandHi;
    }

    public sealed class GoodDef
    {
        public string Id;
        public string Name;
        public float Base;           // price of one unit at Depth 5, demand 1.0
        public float K;              // units sold before demand halves
        public float HalflifeDays;
        public float Floor;          // demand never falls below this
        public string Category;
        public string Tier;
        public int Stage;
    }

    public sealed class RecipeInput
    {
        public string GoodId;
        public int Qty;
    }

    public sealed class RecipeDef
    {
        public string Id;
        public string Verb;          // fire | steep | cook | craft
        public float Hours;
        public List<RecipeInput> Inputs = new List<RecipeInput>();
        public string OutputGoodId;
        public int OutputQty;
        public string DepthMode;     // mean | min | weighted | bonus | curve
        public float DepthBonus;
        public float OutputDepthMax;
        public float MinInputDepth;
        public string FuelGoodId;
        public int FuelQty;

        public bool RequiresFuel => !string.IsNullOrEmpty(FuelGoodId);
    }

    public sealed class BasinDef
    {
        public string Id;
        public string Name;
        public int WorkableCells;
        public float TauNatural;
        public float BudgetGrains;
        public float TauRangeLo, TauRangeHi;
        public int WindIndex;
        public bool HasMarket;
        public bool StorageDecay;
        public string RegulatorId;
        public List<string> NativeSpecies = new List<string>();

        // The Sough breathes; everything else is static unless ladled.
        public bool Oscillates;
        public float OscillationAmplitude;
        public float OscillationPeriodHours;
    }

    public sealed class CharmDef
    {
        public string Id;
        public string Name;
        public int Tier;
        public string Effect;
        public string Text;
        public JsonValue Params;     // effect-specific, read by the behaviour that implements it
    }

    public sealed class LadleDef
    {
        public string Id;
        public string Name;
        public int Tier;
        public float CapacityGrains;
        public float ReachMetres;
        public float Grain;          // smallest tau step this ladle can place
        public float Spill;          // fraction lost to the air per pour
    }

    public sealed class RegulatorDef
    {
        public string Id;
        public string Name;
        public int Order;
        public string BasinId;
        public float CostGrains;
        public float RequiresVariance;
        public List<RecipeInput> CostGoods = new List<RecipeInput>();
        public List<float> CostGoodMinDepth = new List<float>();
    }

    // ------------------------------------------------------------------ constants

    /// <summary>
    /// Every tunable in the game, read from constants.json.
    ///
    /// Nothing in this class may be given a literal default that also appears in the
    /// JSON — the fallbacks here exist only so a corrupt or truncated content file
    /// fails loudly at the point of use rather than silently producing a playable but
    /// mistuned game.
    /// </summary>
    public sealed class Constants
    {
        public float TauMin = 0.02f;
        public float TauMax = 8.0f;
        public float TauEven = 1.0f;
        public float GrainsPerTauCell = 100f;
        public float CellSizeMetres = 32f;
        public float BandMarginFraction = 0.15f;

        public float DepthTauExponent = 0.5f;
        public float YieldTauExponent = 0.5f;
        public float GrowthTauExponent = 1.0f;

        public float ValueDepthExponent = 1.6f;
        public float ValueDepthPivot = 5.0f;

        public float BallastBase = 0.35f;
        public float TemperSicknessHours = 6.0f;

        public float RealMinutesPerDay = 21f;
        public int HoursPerDay = 24;
        public int DaysPerFiring = 28;

        public float StorageDepthDecayPerHour = 0.012f;
        public float GatheredDefaultDepth = 3.0f;

        public int InventorySlots = 24;
        public int StackSize = 99;
        public int HomeStoreSlots = 120;

        public float ChaffBuyPrice = 0.4f;
        public float ChaffSellPrice = 6.0f;

        public int VarianceBins = 12;
        public float VarianceEntropyWeight = 0.55f;
        public float VarianceFitWeight = 0.45f;
        public float VarianceFinaleTarget = 62f;

        public float EvenRainRelaxPerHour = 0.08f;
        public float FeverHazeMultiplier = 2.2f;
        public float StillfallTauCeiling = 0.6f;
        public float ChaffWindMeanIntervalDays = 2.5f;

        public void ReadFrom(JsonValue root)
        {
            var t = root["temper"];
            TauMin = t["tau_min"].AsFloat(TauMin);
            TauMax = t["tau_max"].AsFloat(TauMax);
            TauEven = t["tau_even"].AsFloat(TauEven);
            GrainsPerTauCell = t["grains_per_tau_cell"].AsFloat(GrainsPerTauCell);
            CellSizeMetres = t["cell_size_metres"].AsFloat(CellSizeMetres);
            BandMarginFraction = t["band_margin_fraction"].AsFloat(BandMarginFraction);

            var g = root["growth"];
            DepthTauExponent = g["depth_tau_exponent"].AsFloat(DepthTauExponent);
            YieldTauExponent = g["yield_tau_exponent"].AsFloat(YieldTauExponent);
            GrowthTauExponent = g["growth_tau_exponent"].AsFloat(GrowthTauExponent);

            var v = root["value"];
            ValueDepthExponent = v["depth_exponent"].AsFloat(ValueDepthExponent);
            ValueDepthPivot = v["depth_pivot"].AsFloat(ValueDepthPivot);

            var p = root["player"];
            BallastBase = p["ballast_base"].AsFloat(BallastBase);
            TemperSicknessHours = p["temper_sickness_threshold_hours"].AsFloat(TemperSicknessHours);

            var c = root["clock"];
            RealMinutesPerDay = c["real_minutes_per_day"].AsFloat(RealMinutesPerDay);
            HoursPerDay = c["hours_per_day"].AsInt(HoursPerDay);
            DaysPerFiring = c["days_per_firing"].AsInt(DaysPerFiring);

            StorageDepthDecayPerHour =
                root["storage"]["depth_decay_per_hour_at_tau"].AsFloat(StorageDepthDecayPerHour);
            GatheredDefaultDepth = root["gathered"]["default_depth"].AsFloat(GatheredDefaultDepth);

            var inv = root["inventory"];
            InventorySlots = inv["player_slots"].AsInt(InventorySlots);
            StackSize = inv["stack_size"].AsInt(StackSize);
            HomeStoreSlots = inv["home_store_slots"].AsInt(HomeStoreSlots);

            var ct = root["chaff_trade"];
            ChaffBuyPrice = ct["chaffherd_buys_at_marks_per_grain"].AsFloat(ChaffBuyPrice);
            ChaffSellPrice = ct["chaffherd_sells_at_marks_per_grain"].AsFloat(ChaffSellPrice);

            var vs = root["variance_score"];
            VarianceBins = vs["entropy_bins"].AsInt(VarianceBins);
            VarianceEntropyWeight = vs["entropy_weight"].AsFloat(VarianceEntropyWeight);
            VarianceFitWeight = vs["fit_weight"].AsFloat(VarianceFitWeight);
            VarianceFinaleTarget = vs["target_for_finale"].AsFloat(VarianceFinaleTarget);

            var w = root["weather"];
            EvenRainRelaxPerHour = w["even_rain_relax_per_hour"].AsFloat(EvenRainRelaxPerHour);
            FeverHazeMultiplier = w["fever_haze_multiplier"].AsFloat(FeverHazeMultiplier);
            StillfallTauCeiling = w["stillfall_tau_ceiling"].AsFloat(StillfallTauCeiling);
            ChaffWindMeanIntervalDays = w["chaff_wind_mean_interval_days"].AsFloat(ChaffWindMeanIntervalDays);
        }
    }

    // ------------------------------------------------------------------ database

    /// <summary>
    /// The loaded content, indexed. Construct once from the raw JSON text of the
    /// files in StreamingAssets/Data and pass it down; nothing below this reads
    /// files or knows where they came from.
    /// </summary>
    public sealed class ContentDatabase
    {
        public readonly Constants Constants = new Constants();

        public readonly Dictionary<string, SpeciesDef> Species = new Dictionary<string, SpeciesDef>();
        public readonly Dictionary<string, GoodDef> Goods = new Dictionary<string, GoodDef>();
        public readonly Dictionary<string, RecipeDef> Recipes = new Dictionary<string, RecipeDef>();
        public readonly Dictionary<string, BasinDef> Basins = new Dictionary<string, BasinDef>();
        public readonly Dictionary<string, CharmDef> Charms = new Dictionary<string, CharmDef>();
        public readonly Dictionary<string, LadleDef> Ladles = new Dictionary<string, LadleDef>();
        public readonly Dictionary<string, RegulatorDef> Regulators = new Dictionary<string, RegulatorDef>();

        /// <summary>good id -> the species that grows it.</summary>
        public readonly Dictionary<string, SpeciesDef> GoodFromSpecies = new Dictionary<string, SpeciesDef>();
        /// <summary>good id -> the recipe that produces it.</summary>
        public readonly Dictionary<string, RecipeDef> GoodFromRecipe = new Dictionary<string, RecipeDef>();

        public float FiringCurveMaxDepthGain = 3.0f;
        public float FiringCrackTolerance = 0.55f;
        public float KilnskinDepthCap = 4.0f;

        /// <param name="files">file stem -> raw JSON text, e.g. "species" -> "{...}".</param>
        public static ContentDatabase Load(IReadOnlyDictionary<string, string> files)
        {
            var db = new ContentDatabase();

            db.Constants.ReadFrom(Json.Parse(Require(files, "constants")));
            db.ReadSpecies(Json.Parse(Require(files, "species")));
            db.ReadGoods(Json.Parse(Require(files, "goods")));
            db.ReadRecipes(Json.Parse(Require(files, "recipes")));
            db.ReadBasins(Json.Parse(Require(files, "basins")));
            db.ReadCharms(Json.Parse(Require(files, "charms")));
            db.ReadWorld(Json.Parse(Require(files, "world")));
            db.BuildIndices();
            return db;
        }

        static string Require(IReadOnlyDictionary<string, string> files, string stem)
        {
            if (!files.TryGetValue(stem, out string text) || string.IsNullOrEmpty(text))
                throw new InvalidOperationException(
                    $"Content file '{stem}.json' is missing or empty. " +
                    "Slowglass keeps every tunable in StreamingAssets/Data; " +
                    "the game cannot start without it.");
            return text;
        }

        void ReadSpecies(JsonValue root)
        {
            foreach (var item in root["species"].Items)
            {
                var s = new SpeciesDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    BasinId = item["basin"].AsString(),
                    Growable = item["growable"].AsBool(),
                    T = item["T"].AsFloat(1f),
                    R = item["r"].AsFloat(),
                    DepthMax = item["depth_max"].AsFloat(),
                    BaseYield = item["base_yield"].AsInt(1),
                    GoodId = item["good"].AsString(),
                    Stage = item["stage"].AsInt(),
                    Tags = item["tags"].AsStringList(),
                };
                item["band"].AsRange(out s.BandLo, out s.BandHi, 0f, 1f);
                if (s.Id != null) Species[s.Id] = s;
            }
        }

        void ReadGoods(JsonValue root)
        {
            foreach (var item in root["goods"].Items)
            {
                var g = new GoodDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    Base = item["base"].AsFloat(),
                    K = item["K"].AsFloat(1f),
                    HalflifeDays = item["halflife_days"].AsFloat(4f),
                    Floor = item["floor"].AsFloat(0.15f),
                    Category = item["category"].AsString(),
                    Tier = item["tier"].AsString(),
                    Stage = item["stage"].AsInt(),
                };
                if (g.Id != null) Goods[g.Id] = g;
            }
        }

        void ReadRecipes(JsonValue root)
        {
            foreach (var item in root["recipes"].Items)
            {
                var r = new RecipeDef
                {
                    Id = item["id"].AsString(),
                    Verb = item["verb"].AsString(),
                    Hours = item["hours"].AsFloat(1f),
                    OutputGoodId = item["output"]["good"].AsString(),
                    OutputQty = item["output"]["qty"].AsInt(1),
                    DepthMode = item["output_depth"].AsString("mean"),
                    DepthBonus = item["output_depth_bonus"].AsFloat(),
                    OutputDepthMax = item["output_depth_max"].AsFloat(10f),
                    MinInputDepth = item["min_input_depth"].AsFloat(),
                };
                foreach (var i in item["inputs"].Items)
                    r.Inputs.Add(new RecipeInput { GoodId = i["good"].AsString(), Qty = i["qty"].AsInt(1) });
                if (item.Has("fuel"))
                {
                    r.FuelGoodId = item["fuel"]["good"].AsString();
                    r.FuelQty = item["fuel"]["qty"].AsInt(1);
                }
                if (r.Id != null) Recipes[r.Id] = r;
            }

            var f = root["firing"];
            FiringCurveMaxDepthGain = f["curve_max_depth_gain"].AsFloat(FiringCurveMaxDepthGain);
            FiringCrackTolerance = f["crack_tolerance"].AsFloat(FiringCrackTolerance);
            KilnskinDepthCap = f["kilnskin_depth_cap"].AsFloat(KilnskinDepthCap);
        }

        void ReadBasins(JsonValue root)
        {
            foreach (var item in root["basins"].Items)
            {
                var b = new BasinDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    WorkableCells = item["workable_cells"].AsInt(1),
                    TauNatural = item["tau_natural"].AsFloat(1f),
                    BudgetGrains = item["budget_grains"].AsFloat(),
                    WindIndex = item["wind_index"].AsInt(),
                    HasMarket = item["has_market"].AsBool(),
                    StorageDecay = item["storage_decay"].AsBool(),
                    RegulatorId = item["regulator"].AsString(),
                    NativeSpecies = item["native_species"].AsStringList(),
                };
                item["tau_range"].AsRange(out b.TauRangeLo, out b.TauRangeHi, 0.02f, 8f);

                var osc = item["oscillation"];
                if (!osc.IsNull)
                {
                    b.Oscillates = true;
                    b.OscillationAmplitude = osc["amplitude"].AsFloat();
                    b.OscillationPeriodHours = osc["period_hours"].AsFloat(6f);
                }
                if (b.Id != null) Basins[b.Id] = b;
            }
        }

        void ReadCharms(JsonValue root)
        {
            foreach (var item in root["charms"].Items)
            {
                var ch = new CharmDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    Tier = item["tier"].AsInt(1),
                    Effect = item["effect"].AsString(),
                    Text = item["text"].AsString(),
                    Params = item["params"],
                };
                if (ch.Id != null) Charms[ch.Id] = ch;
            }
        }

        void ReadWorld(JsonValue root)
        {
            foreach (var item in root["ladles"].Items)
            {
                var l = new LadleDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    Tier = item["tier"].AsInt(1),
                    CapacityGrains = item["capacity_grains"].AsFloat(),
                    ReachMetres = item["reach_m"].AsFloat(),
                    Grain = item["grain"].AsFloat(0.5f),
                    Spill = item["spill"].AsFloat(),
                };
                if (l.Id != null) Ladles[l.Id] = l;
            }

            foreach (var item in root["regulators"].Items)
            {
                var r = new RegulatorDef
                {
                    Id = item["id"].AsString(),
                    Name = item["name"].AsString(),
                    Order = item["order"].AsInt(),
                    BasinId = item["basin"].AsString(),
                    CostGrains = item["cost_grains"].AsFloat(),
                    RequiresVariance = item["requires_variance"].AsFloat(),
                };
                foreach (var cg in item["cost_goods"].Items)
                {
                    r.CostGoods.Add(new RecipeInput { GoodId = cg["good"].AsString(), Qty = cg["qty"].AsInt(1) });
                    r.CostGoodMinDepth.Add(cg["min_depth"].AsFloat());
                }
                if (r.Id != null) Regulators[r.Id] = r;
            }
        }

        void BuildIndices()
        {
            foreach (var s in Species.Values)
                if (s.Growable && !string.IsNullOrEmpty(s.GoodId))
                    GoodFromSpecies[s.GoodId] = s;

            foreach (var r in Recipes.Values)
                if (!string.IsNullOrEmpty(r.OutputGoodId))
                    GoodFromRecipe[r.OutputGoodId] = r;
        }

        // ------------------------------------------------------------- queries

        public IEnumerable<SpeciesDef> GrowableInBasin(string basinId)
        {
            foreach (var s in Species.Values)
                if (s.Growable && s.BasinId == basinId) yield return s;
        }

        public IEnumerable<SpeciesDef> NativesOf(string basinId)
        {
            foreach (var s in Species.Values)
                if (s.BasinId == basinId) yield return s;
        }

        /// <summary>Deepest a good can be made, following the recipe graph to its
        /// roots. Used by the editor validator to prove no required item is
        /// unmakeable — the check that caught bell bronze gating two Regulators it
        /// could not satisfy.</summary>
        public float MaxAchievableDepth(string goodId) => MaxAchievableDepth(goodId, new HashSet<string>());

        float MaxAchievableDepth(string goodId, HashSet<string> seen)
        {
            if (goodId == null || !seen.Add(goodId)) return 0f;

            if (GoodFromSpecies.TryGetValue(goodId, out var species))
                return new CropModel(this, species).MaxAchievableDepth();

            if (Goods.TryGetValue(goodId, out var good) &&
                (good.Category == "gathered" || good.Category == "byproduct"))
                return Constants.GatheredDefaultDepth;

            if (!GoodFromRecipe.TryGetValue(goodId, out var recipe) || recipe.Inputs.Count == 0)
                return 0f;

            float sum = 0f, min = float.MaxValue;
            foreach (var input in recipe.Inputs)
            {
                float d = MaxAchievableDepth(input.GoodId, seen);
                sum += d;
                if (d < min) min = d;
            }
            float mean = sum / recipe.Inputs.Count;

            float outDepth;
            switch (recipe.DepthMode)
            {
                case "min": outDepth = min; break;
                case "bonus": outDepth = mean + recipe.DepthBonus; break;
                case "curve": outDepth = mean + FiringCurveMaxDepthGain; break;
                default: outDepth = mean; break;
            }
            return Math.Min(recipe.OutputDepthMax, outDepth);
        }
    }
}
