using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Slowglass.Core
{
    /// <summary>
    /// The whole save file, as plain data.
    ///
    /// Serialisation lives in Core rather than in the Unity layer for one specific
    /// reason: the temper fields ARE the save. A Slowglass save is mostly a few
    /// hundred floats describing how the player has reshaped time in seven basins,
    /// and that state has to round-trip exactly or the conservation ledger breaks
    /// across a reload — a bug that would be invisible until someone noticed their
    /// valley had quietly gained temper overnight.
    ///
    /// Written as text, not binary, so a broken save can be inspected and repaired
    /// rather than thrown away.
    /// </summary>
    public sealed class SaveState
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public float TotalHours;
        public float SubjectiveHours;
        public float Marks;
        public string LadleId = "cupped_hand";
        public float LadleCharge;

        public readonly List<string> EquippedCharms = new List<string>();
        public readonly List<string> OwnedCharms = new List<string>();
        public readonly List<string> MendedRegulators = new List<string>();
        public readonly List<int> FoundPanes = new List<int>();
        public readonly List<string> SpentOshaQuestions = new List<string>();

        public readonly Dictionary<string, float> Regard = new Dictionary<string, float>();
        public readonly Dictionary<string, float> MarketSaturation = new Dictionary<string, float>();

        /// <summary>basin id -> per-cell temper, plus the spill/received ledger.</summary>
        public readonly Dictionary<string, BasinSave> Basins = new Dictionary<string, BasinSave>();

        public readonly List<PlotSave> Plots = new List<PlotSave>();
        public readonly List<StackSave> Inventory = new List<StackSave>();

        public sealed class BasinSave
        {
            public float[] Tau = Array.Empty<float>();
            public float Spilled;
            public float Received;
        }

        public sealed class PlotSave
        {
            public string BasinId;
            public int Cell;
            public string SpeciesId;
            public float Growth;
            public float Depth;
            public bool LongWick;
        }

        public sealed class StackSave
        {
            public string GoodId;
            public int Quantity;
            public float Depth;
        }

        // ------------------------------------------------------------ capture

        public static SaveState Capture(
            ContentDatabase db,
            IReadOnlyDictionary<string, TemperField> fields,
            float totalHours, float subjectiveHours, float marks)
        {
            var save = new SaveState
            {
                TotalHours = totalHours,
                SubjectiveHours = subjectiveHours,
                Marks = marks,
            };

            foreach (var kv in fields)
            {
                var field = kv.Value;
                var basin = new BasinSave
                {
                    Tau = new float[field.CellCount],
                    Spilled = field.Spilled,
                    Received = field.Received,
                };
                for (int i = 0; i < field.CellCount; i++) basin.Tau[i] = field.GetTau(i);
                save.Basins[kv.Key] = basin;
            }
            return save;
        }

        /// <summary>
        /// Restores temper exactly, ledger included.
        ///
        /// Returns the worst per-basin ledger drift after restore. A caller should
        /// treat anything above a small epsilon as a corrupt save rather than load it
        /// — silently accepting drift is how a conserved economy stops being conserved.
        /// </summary>
        public float Restore(IReadOnlyDictionary<string, TemperField> fields)
        {
            float worst = 0f;
            foreach (var kv in Basins)
            {
                if (!fields.TryGetValue(kv.Key, out var field)) continue;
                field.RestoreFrom(kv.Value.Tau, kv.Value.Spilled, kv.Value.Received);
                float drift = Math.Abs(field.LedgerDrift());
                if (drift > worst) worst = drift;
            }
            return worst;
        }

        // ------------------------------------------------------ serialisation

        /// <summary>A compact line-based text format. Deliberately not JSON: temper
        /// arrays are the bulk of the file and round-tripping thousands of floats
        /// through a general parser is both slower and less precise than writing
        /// round-trippable ("R") literals directly.</summary>
        public string Serialise()
        {
            var sb = new StringBuilder();
            var inv = CultureInfo.InvariantCulture;

            sb.Append("slowglass ").Append(Version).Append('\n');
            sb.Append("clock ").Append(TotalHours.ToString("R", inv)).Append(' ')
              .Append(SubjectiveHours.ToString("R", inv)).Append('\n');
            sb.Append("marks ").Append(Marks.ToString("R", inv)).Append('\n');
            sb.Append("ladle ").Append(LadleId).Append(' ')
              .Append(LadleCharge.ToString("R", inv)).Append('\n');

            AppendList(sb, "charm.equipped", EquippedCharms);
            AppendList(sb, "charm.owned", OwnedCharms);
            AppendList(sb, "regulator.mended", MendedRegulators);
            AppendList(sb, "osha.spent", SpentOshaQuestions);

            sb.Append("panes");
            foreach (int pane in FoundPanes) sb.Append(' ').Append(pane);
            sb.Append('\n');

            foreach (var kv in Regard)
                sb.Append("regard ").Append(kv.Key).Append(' ')
                  .Append(kv.Value.ToString("R", inv)).Append('\n');

            foreach (var kv in MarketSaturation)
                sb.Append("sat ").Append(kv.Key).Append(' ')
                  .Append(kv.Value.ToString("R", inv)).Append('\n');

            foreach (var kv in Basins)
            {
                sb.Append("basin ").Append(kv.Key).Append(' ')
                  .Append(kv.Value.Spilled.ToString("R", inv)).Append(' ')
                  .Append(kv.Value.Received.ToString("R", inv));
                foreach (float t in kv.Value.Tau) sb.Append(' ').Append(t.ToString("R", inv));
                sb.Append('\n');
            }

            foreach (var plot in Plots)
                sb.Append("plot ").Append(plot.BasinId).Append(' ').Append(plot.Cell).Append(' ')
                  .Append(plot.SpeciesId ?? "-").Append(' ')
                  .Append(plot.Growth.ToString("R", inv)).Append(' ')
                  .Append(plot.Depth.ToString("R", inv)).Append(' ')
                  .Append(plot.LongWick ? 1 : 0).Append('\n');

            foreach (var stack in Inventory)
                sb.Append("item ").Append(stack.GoodId).Append(' ').Append(stack.Quantity)
                  .Append(' ').Append(stack.Depth.ToString("R", inv)).Append('\n');

            return sb.ToString();
        }

        static void AppendList(StringBuilder sb, string key, List<string> values)
        {
            sb.Append(key);
            foreach (string v in values) sb.Append(' ').Append(v);
            sb.Append('\n');
        }

        public static SaveState Deserialise(string text)
        {
            var save = new SaveState();
            var inv = CultureInfo.InvariantCulture;

            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split(' ');

                switch (parts[0])
                {
                    case "slowglass":
                        save.Version = int.Parse(parts[1], inv);
                        if (save.Version > CurrentVersion)
                            throw new InvalidOperationException(
                                $"Save is version {save.Version}; this build understands {CurrentVersion}.");
                        break;

                    case "clock":
                        save.TotalHours = ParseFloat(parts[1]);
                        save.SubjectiveHours = ParseFloat(parts[2]);
                        break;

                    case "marks": save.Marks = ParseFloat(parts[1]); break;

                    case "ladle":
                        save.LadleId = parts[1];
                        save.LadleCharge = ParseFloat(parts[2]);
                        break;

                    case "charm.equipped": AddRange(save.EquippedCharms, parts); break;
                    case "charm.owned": AddRange(save.OwnedCharms, parts); break;
                    case "regulator.mended": AddRange(save.MendedRegulators, parts); break;
                    case "osha.spent": AddRange(save.SpentOshaQuestions, parts); break;

                    case "panes":
                        for (int i = 1; i < parts.Length; i++)
                            if (parts[i].Length > 0) save.FoundPanes.Add(int.Parse(parts[i], inv));
                        break;

                    case "regard": save.Regard[parts[1]] = ParseFloat(parts[2]); break;
                    case "sat": save.MarketSaturation[parts[1]] = ParseFloat(parts[2]); break;

                    case "basin":
                    {
                        var basin = new BasinSave
                        {
                            Spilled = ParseFloat(parts[2]),
                            Received = ParseFloat(parts[3]),
                            Tau = new float[parts.Length - 4],
                        };
                        for (int i = 4; i < parts.Length; i++) basin.Tau[i - 4] = ParseFloat(parts[i]);
                        save.Basins[parts[1]] = basin;
                        break;
                    }

                    case "plot":
                        save.Plots.Add(new PlotSave
                        {
                            BasinId = parts[1],
                            Cell = int.Parse(parts[2], inv),
                            SpeciesId = parts[3] == "-" ? null : parts[3],
                            Growth = ParseFloat(parts[4]),
                            Depth = ParseFloat(parts[5]),
                            LongWick = parts[6] == "1",
                        });
                        break;

                    case "item":
                        save.Inventory.Add(new StackSave
                        {
                            GoodId = parts[1],
                            Quantity = int.Parse(parts[2], inv),
                            Depth = ParseFloat(parts[3]),
                        });
                        break;
                }
            }
            return save;
        }

        static float ParseFloat(string s) =>
            float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        static void AddRange(List<string> target, string[] parts)
        {
            for (int i = 1; i < parts.Length; i++)
                if (parts[i].Length > 0) target.Add(parts[i]);
        }
    }
}
