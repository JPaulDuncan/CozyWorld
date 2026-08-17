using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    /// <summary>
    /// What the player knows, and how they came to know it.
    ///
    /// The Almanac is the game's menu, and its central claim is that YOU WRITE IT.
    /// Nothing here is unlocked by a flag set from a quest script; every fact is
    /// derived from something the player actually did. The model is deliberately
    /// stingy — <see cref="KnownBand"/> returns null rather than the true value if
    /// the player has not earned it, so a UI cannot accidentally leak a number the
    /// fiction says they have not learned yet.
    ///
    /// Engine-free and pure, so the progression can be simulated and tested.
    /// </summary>
    public sealed class Almanac
    {
        /// <summary>How much of a species' page has been filled in.</summary>
        public enum PlateStage
        {
            Unseen = 0,      // blank paper
            Sketched = 1,    // pencil outline and a name — seen in the wild
            Named = 2,       // ink illustration, basin, rough time to ripen — grown one
            Banded = 3,      // the habitat band drawn as a shaded strip — see BandLearned
            Mastered = 4,    // tau* marked with a small cross — grown one to full Depth
        }

        public sealed class Plate
        {
            public string SpeciesId;
            public PlateStage Stage;
            public int TimesGrown;
            public float BestDepth;
            public readonly List<float> TempersTried = new List<float>();
            public readonly List<string> MarginNotes = new List<string>();

            /// <summary>Distinct tempers this crop has been grown at, to a tolerance.</summary>
            public int DistinctTempers(float tolerance = 0.15f)
            {
                int count = 0;
                for (int i = 0; i < TempersTried.Count; i++)
                {
                    bool novel = true;
                    for (int j = 0; j < i; j++)
                        if (Math.Abs(TempersTried[i] - TempersTried[j]) < tolerance) { novel = false; break; }
                    if (novel) count++;
                }
                return count;
            }

            /// <summary>
            /// Has the player seen enough to draw the band?
            ///
            /// Three successful tempers OR two plus a failure — because YOU LEARN AN
            /// EDGE BY OVERSHOOTING IT. Planting something where it will not take
            /// teaches you where the band stops, and that is a real observation.
            ///
            /// This second route is not a convenience. With the starting ladle's
            /// 0.5 precision, Hearthfall's two opening crops admit only TWO
            /// placements inside their bands, so a three-success rule made the
            /// opening pages — and therefore the numeric readout gated behind them —
            /// unreachable until the player bought a better tool. Found by
            /// sim/tests.py enumerating actually-reachable tempers.
            /// </summary>
            public bool BandLearned =>
                DistinctTempers() >= 3 || (DistinctTempers() >= 2 && MarginNotes.Count >= 1);
        }

        readonly ContentDatabase _db;
        readonly Dictionary<string, Plate> _plates = new Dictionary<string, Plate>();
        readonly HashSet<string> _visitedBasins = new HashSet<string>();
        readonly HashSet<string> _knownRecipes = new HashSet<string>();
        readonly HashSet<int> _foundPanes = new HashSet<int>();

        /// <summary>
        /// The numeric temper readout. FALSE at the start of the game.
        ///
        /// Before this, temper is purely tactile — shimmer, hum, chaff drift, and
        /// where the cat is sitting. Delaying the number by a few hours is what
        /// teaches players to read the world instead of the HUD, and it is worth
        /// far more than the convenience it costs.
        /// </summary>
        public bool NumericReadout { get; private set; }

        public Almanac(ContentDatabase db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public IReadOnlyDictionary<string, Plate> Plates => _plates;
        public int PanesFound => _foundPanes.Count;
        public int BasinsVisited => _visitedBasins.Count;

        Plate PlateFor(string speciesId)
        {
            if (!_plates.TryGetValue(speciesId, out var p))
            {
                p = new Plate { SpeciesId = speciesId, Stage = PlateStage.Unseen };
                _plates[speciesId] = p;
            }
            return p;
        }

        public PlateStage StageOf(string speciesId) =>
            _plates.TryGetValue(speciesId, out var p) ? p.Stage : PlateStage.Unseen;

        // ------------------------------------------------------------ observations

        /// <summary>Saw it growing somewhere. Earns a pencil sketch, nothing more.</summary>
        public void ObserveInWild(string speciesId)
        {
            var p = PlateFor(speciesId);
            if (p.Stage < PlateStage.Sketched) p.Stage = PlateStage.Sketched;
        }

        /// <summary>
        /// Harvested one. This is the observation that does the real work — it
        /// records the temper it was grown at, and enough distinct tempers is what
        /// reveals the habitat band.
        /// </summary>
        public void ObserveHarvest(string speciesId, float tau, float depth)
        {
            if (!_db.Species.TryGetValue(speciesId, out var species)) return;

            var p = PlateFor(speciesId);
            p.TimesGrown++;
            p.TempersTried.Add(tau);
            if (depth > p.BestDepth) p.BestDepth = depth;

            if (p.Stage < PlateStage.Named) p.Stage = PlateStage.Named;
            if (p.BandLearned && p.Stage < PlateStage.Banded) p.Stage = PlateStage.Banded;
            if (depth >= species.DepthMax - 0.05f) p.Stage = PlateStage.Mastered;
        }

        /// <summary>
        /// Planted it somewhere it cannot grow.
        ///
        /// "Nothing is happening" is the most confusing state in the game, so a
        /// failed planting must always produce something the player can read. It
        /// writes itself into the margin in their own words.
        /// </summary>
        public void ObserveFailure(string speciesId, float tau)
        {
            var p = PlateFor(speciesId);
            if (p.Stage < PlateStage.Sketched) p.Stage = PlateStage.Sketched;
            string note = $"nothing, at {tau:0.00}";
            if (!p.MarginNotes.Contains(note)) p.MarginNotes.Add(note);

            // A failure can complete the band alongside two successes.
            if (p.BandLearned && p.Stage < PlateStage.Banded) p.Stage = PlateStage.Banded;
        }

        public void ObserveBasin(string basinId)
        {
            if (basinId != null) _visitedBasins.Add(basinId);
        }

        public void ObserveRecipe(string recipeId)
        {
            if (recipeId != null) _knownRecipes.Add(recipeId);
        }

        public void ObservePane(int paneNumber) => _foundPanes.Add(paneNumber);

        /// <summary>
        /// Grants the numeric readout. Called once, a few hours in, when the player
        /// has grown enough different things at enough different tempers to have
        /// formed the intuition the number is about to formalise.
        /// </summary>
        public bool TryUnlockNumericReadout()
        {
            if (NumericReadout) return false;

            int banded = 0;
            foreach (var p in _plates.Values)
                if (p.Stage >= PlateStage.Banded) banded++;

            if (banded < 2 || _visitedBasins.Count < 2) return false;
            NumericReadout = true;
            return true;
        }

        // ------------------------------------------------------------- what it shows

        /// <summary>
        /// The habitat band, or null if the player has not earned it yet.
        ///
        /// Returning null rather than the true value is the point: a UI that asks
        /// for a fact the player has not learned gets nothing back, so the fiction
        /// cannot be broken by a careless binding.
        /// </summary>
        public (float lo, float hi)? KnownBand(string speciesId)
        {
            if (StageOf(speciesId) < PlateStage.Banded) return null;
            if (!_db.Species.TryGetValue(speciesId, out var s)) return null;
            return (s.BandLo, s.BandHi);
        }

        /// <summary>The sweet spot, marked with a small cross — only once the player
        /// has actually grown one to full Depth.</summary>
        public float? KnownOptimalTau(string speciesId)
        {
            if (StageOf(speciesId) < PlateStage.Mastered) return null;
            if (!_db.Species.TryGetValue(speciesId, out var s) || !s.Growable) return null;
            return new CropModel(_db, s).TauOptimal();
        }

        /// <summary>What the plate says about ripening time, at the player's current
        /// level of knowledge. Vague before they have grown it repeatedly.</summary>
        public string KnownRipeningText(string speciesId, float tau)
        {
            var stage = StageOf(speciesId);
            if (stage < PlateStage.Named) return null;
            if (!_db.Species.TryGetValue(speciesId, out var s) || !s.Growable) return null;

            float hours = new CropModel(_db, s).HoursToMaturity(tau);
            if (float.IsInfinity(hours)) return "will not take here";

            if (stage < PlateStage.Banded)
                return hours < 24f ? "within a day" : hours < 24f * 7f ? "the best part of a week" : "a long while";

            if (!NumericReadout)
                return hours < 24f ? $"about {Math.Max(1, (int)Math.Round(hours))} hours"
                                   : $"about {Math.Max(1, (int)Math.Round(hours / 24f))} days";

            return hours < 48f ? $"{hours:0.0} h" : $"{hours / 24f:0} days";
        }

        /// <summary>
        /// The recipe's gate, phrased as a goal rather than a locked door.
        /// A Depth gate the player cannot yet meet should read like something to
        /// aim at, so it is written in their own hand in the margin.
        /// </summary>
        public string RecipeGateNote(string recipeId, float bestDepthOnHand)
        {
            if (!_db.Recipes.TryGetValue(recipeId, out var r) || r.MinInputDepth <= 0f) return null;
            if (bestDepthOnHand >= r.MinInputDepth) return null;

            string worst = r.Inputs.Count > 0 ? r.Inputs[0].GoodId : "the makings";
            if (_db.Goods.TryGetValue(worst, out var g)) worst = g.Name.ToLowerInvariant();
            return $"needs {worst}, deeper than I have managed";
        }

        /// <summary>Completion, for the book's endpapers. Deliberately not a
        /// percentage bar in the HUD — you find out how much you know by reading.</summary>
        public (int known, int total) PlateProgress()
        {
            int known = 0;
            int total = 0;
            foreach (var s in _db.Species.Values)
            {
                total++;
                if (StageOf(s.Id) >= PlateStage.Named) known++;
            }
            return (known, total);
        }
    }
}
