using System;
using System.Collections.Generic;

namespace Slowglass.Core
{
    /// <summary>
    /// The First Week.
    ///
    /// Slowglass asks the player to hold fourteen ideas that no other game has
    /// taught them — chief among them that temper is CONSERVED, which nothing in
    /// their experience of resources prepares them for. An earlier draft of this
    /// game had no tutorial at all, on the principle that a good world cue beats a
    /// tooltip. Auditing it found the onboarding taught 1 of those 14 concepts.
    /// That was a stance, not a design.
    ///
    /// So: a real tutorial, structured and paced, delivered in fiction. And an
    /// escalation ladder that ends in plain words, because a designer's taste is
    /// never worth a player being stuck.
    ///
    /// Engine-free. `sim/tests.py` asserts every concept is taught before the game
    /// first requires it.
    /// </summary>
    public sealed class Tutorial
    {
        public enum HintMode
        {
            /// <summary>Ambient world cues only. For players who want to be lost.</summary>
            Off,
            /// <summary>Escalates through margin notes, the cat, an NPC remark, then plain words.</summary>
            Diegetic,
            /// <summary>States the objective plainly, immediately. No penalty, nothing withheld.</summary>
            Plain,
        }

        public enum HintRung { Ambient, AlmanacMargin, Kettle, NpcLine, Explicit }

        public sealed class Beat
        {
            public string Id;
            public string Teaches;
            public string Teacher;
            public string Line;
            public string Objective;
            public string Verify;
            public string Staging;
            public float TaughtAtHour;
            public int Day;
            public bool Critical;
        }

        public sealed class Rung
        {
            public int AfterMinutes;
            public HintRung Kind;
            public string Text;
        }

        readonly List<Beat> _beats = new List<Beat>();
        readonly List<Rung> _ladder = new List<Rung>();
        readonly HashSet<string> _completed = new HashSet<string>();
        readonly HashSet<string> _conceptsTaught = new HashSet<string>();

        Beat _active;
        float _minutesOnActive;

        public HintMode Mode { get; set; } = HintMode.Diegetic;

        public Beat Active => _active;
        public IReadOnlyCollection<string> Completed => _completed;
        public bool Teaches(string conceptId) => _conceptsTaught.Contains(conceptId);
        public int BeatCount => _beats.Count;

        /// <summary>Raised when a beat's objective is met. The Almanac writes the
        /// beat's line into "The first week", where it stays readable forever.</summary>
        public event Action<Beat> BeatCompleted;

        /// <summary>Raised when the hint ladder escalates. The Unity layer decides
        /// how to render each rung — a margin note, the cat getting up, an NPC
        /// speaking, or plain text.</summary>
        public event Action<Beat, Rung> HintEscalated;

        HintRung _lastRung = HintRung.Ambient;

        public Tutorial(string tutorialJson)
        {
            var root = Json.Parse(tutorialJson);

            foreach (var b in root["beats"].Items)
            {
                _beats.Add(new Beat
                {
                    Id = b["id"].AsString(),
                    Teaches = b["teaches"].AsString(),
                    Teacher = b["teacher"].AsString(),
                    Line = b["line"].AsString(),
                    Objective = b["objective"].AsString(),
                    Verify = b["verify"].AsString(),
                    Staging = b["staging"].AsString(),
                    TaughtAtHour = b["taught_at_hour"].AsFloat(),
                    Day = b["day"].AsInt(),
                    Critical = b["critical"].AsBool(),
                });
            }
            _beats.Sort((x, y) => x.TaughtAtHour.CompareTo(y.TaughtAtHour));

            foreach (var e in root["escalation"].Items)
            {
                _ladder.Add(new Rung
                {
                    AfterMinutes = e["after_minutes"].AsInt(),
                    Kind = ParseRung(e["kind"].AsString()),
                    Text = e["text"].AsString(),
                });
            }
            _ladder.Sort((x, y) => x.AfterMinutes.CompareTo(y.AfterMinutes));
        }

        static HintRung ParseRung(string s)
        {
            switch (s)
            {
                case "almanac_margin": return HintRung.AlmanacMargin;
                case "kettle": return HintRung.Kettle;
                case "npc_line": return HintRung.NpcLine;
                case "explicit": return HintRung.Explicit;
                default: return HintRung.Ambient;
            }
        }

        // --------------------------------------------------------------- flow

        /// <summary>
        /// The next beat whose time has come and which is not done.
        ///
        /// Beats are a SCHEDULE, NOT A CORRIDOR: the player may wander off on day
        /// one and go anywhere, and a beat simply waits. Nothing here blocks play,
        /// and nothing can be failed.
        /// </summary>
        public Beat NextBeat(float valleyHours)
        {
            foreach (var b in _beats)
            {
                if (_completed.Contains(b.Id)) continue;
                if (b.TaughtAtHour <= valleyHours) return b;
            }
            return null;
        }

        public void Tick(float valleyHours, float realMinutesElapsed)
        {
            var next = NextBeat(valleyHours);
            if (next != _active)
            {
                _active = next;
                _minutesOnActive = 0f;
                _lastRung = HintRung.Ambient;
                if (_active != null && Mode == HintMode.Plain)
                    Escalate(FinalRung());
                return;
            }
            if (_active == null || Mode != HintMode.Diegetic) return;

            _minutesOnActive += realMinutesElapsed;
            for (int i = _ladder.Count - 1; i >= 0; i--)
            {
                if (_minutesOnActive < _ladder[i].AfterMinutes) continue;
                if (_ladder[i].Kind <= _lastRung) break;
                Escalate(_ladder[i]);
                break;
            }
        }

        void Escalate(Rung rung)
        {
            if (rung == null || _active == null) return;
            _lastRung = rung.Kind;
            HintEscalated?.Invoke(_active, rung);
        }

        Rung FinalRung() => _ladder.Count == 0 ? null : _ladder[_ladder.Count - 1];

        /// <summary>
        /// Reports that the player did something. If it satisfies the active
        /// beat's objective, the beat completes.
        ///
        /// Verification strings are matched by prefix so a caller can pass
        /// "harvested:table_pea:3" against a requirement of "harvested:table_pea:1".
        /// </summary>
        public bool Report(string verificationToken)
        {
            if (_active == null || string.IsNullOrEmpty(verificationToken)) return false;
            if (!Satisfies(verificationToken, _active.Verify)) return false;

            _completed.Add(_active.Id);
            if (!string.IsNullOrEmpty(_active.Teaches)) _conceptsTaught.Add(_active.Teaches);
            BeatCompleted?.Invoke(_active);
            _active = null;
            _minutesOnActive = 0f;
            _lastRung = HintRung.Ambient;
            return true;
        }

        static bool Satisfies(string reported, string required)
        {
            if (string.IsNullOrEmpty(required)) return false;
            if (reported == required) return true;

            // "harvested:table_pea:3" satisfies "harvested:table_pea:1"
            int ri = required.LastIndexOf(':');
            int pi = reported.LastIndexOf(':');
            if (ri <= 0 || pi <= 0) return false;
            if (string.CompareOrdinal(required, 0, reported, 0, ri) != 0) return false;

            return float.TryParse(required.Substring(ri + 1), out float need)
                && float.TryParse(reported.Substring(pi + 1), out float got)
                && got >= need;
        }

        /// <summary>
        /// "I have played this before." Marks the first week taught and jumps the
        /// clock. Nothing is withheld for using it.
        /// </summary>
        public void SkipFirstWeek()
        {
            foreach (var b in _beats)
            {
                if (b.TaughtAtHour > 6f) continue;
                _completed.Add(b.Id);
                if (!string.IsNullOrEmpty(b.Teaches)) _conceptsTaught.Add(b.Teaches);
            }
            _active = null;
        }

        /// <summary>Everything taught so far, re-readable in the Almanac under
        /// "The first week". Nothing taught is ever unavailable again.</summary>
        public IEnumerable<Beat> Recap()
        {
            foreach (var b in _beats)
                if (_completed.Contains(b.Id)) yield return b;
        }

        /// <summary>Progress, for the book's endpapers — never a HUD bar.</summary>
        public (int done, int total) Progress() => (_completed.Count, _beats.Count);
    }
}
