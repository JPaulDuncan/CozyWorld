using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// How fast the player is living, right now.
    ///
    ///     tau_player = 1 + (tau_local - 1) * (1 - ballast)
    ///
    /// This is the mechanic the whole game is quietly about. Ballast is not a stat to
    /// max out: the Reedbreath charm *inverts* it on demand, which is how you travel
    /// and how you wait, and the cost of both is that you age while the valley doesn't.
    ///
    /// Pell notices. That is the only place the game comments on it.
    /// </summary>
    public sealed class PlayerTempo : MonoBehaviour
    {
        [SerializeField] TemperVolume volume;

        [Header("Charms")]
        [SerializeField] bool ballastBead;      // 0.35 -> 0.72
        [SerializeField] bool reedbreath;       // hold to be fully swept
        [SerializeField] bool ashheart;         // carried goods stop decaying

        [Header("State")]
        [SerializeField, Range(0f, 1f)] float fatigue;

        Constants _k;
        bool _reedbreathHeld;

        /// <summary>Local temper at the player's feet.</summary>
        public float LocalTau { get; private set; } = 1f;

        /// <summary>The player's own rate. 1.0 means you and the valley agree.</summary>
        public float PlayerTau { get; private set; } = 1f;

        /// <summary>Subjective hours the player has lived. Diverges from the valley
        /// clock, and the Sundering Coat charm is what finally shows you by how much.</summary>
        public float SubjectiveHours { get; private set; }

        /// <summary>Cumulative strain from living far from Even. Resolved by sleeping.
        /// Never fatal — nothing in Slowglass kills you.</summary>
        public float Sickness { get; private set; }

        public bool IsTemperSick => _k != null && Sickness >= _k.TemperSicknessHours;
        public bool AshheartActive => ashheart;

        public float Ballast
        {
            get
            {
                if (_k == null) return 0.35f;
                if (reedbreath && _reedbreathHeld) return 0f;   // fully swept, on purpose

                float b = ballastBead ? 0.72f : _k.BallastBase;
                b -= fatigue * 0.15f;                            // tired means less anchored
                return TemperMath.Clamp01(b);
            }
        }

        void Start()
        {
            if (ContentLoader.Ready) _k = ContentLoader.Database.Constants;
            else
            {
                var loader = FindFirstObjectByType<ContentLoader>();
                if (loader != null) loader.Loaded += db => _k = db.Constants;
            }
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked += OnHour;
        }

        void OnDestroy()
        {
            if (ValleyClock.Instance != null)
                ValleyClock.Instance.HourTicked -= OnHour;
        }

        void Update()
        {
            if (_k == null || volume == null) return;
            LocalTau = volume.SampleAuthoritative(transform.position);
            PlayerTau = TemperMath.PlayerTau(LocalTau, Ballast);
        }

        void OnHour(float valleyHours)
        {
            if (_k == null) return;

            float subjective = valleyHours * PlayerTau;
            SubjectiveHours += subjective;

            // Living far from Even is tiring. The threshold is generous; this is a
            // nudge toward the bed, not a survival system.
            if (Mathf.Abs(PlayerTau - 1f) > 1.5f)
                Sickness += subjective;
            else
                Sickness = Mathf.Max(0f, Sickness - valleyHours * 0.5f);

            fatigue = TemperMath.Clamp01(fatigue + subjective * 0.012f);
        }

        /// <summary>Reedbreath. Held, not toggled — being swept along should feel like
        /// a thing you are actively doing.</summary>
        public void SetReedbreath(bool held)
        {
            if (!reedbreath) return;
            _reedbreathHeld = held;
        }

        /// <summary>Sleep. Clears sickness and fatigue; the only "healing" in the game
        /// and it costs nothing but the night.</summary>
        public void Sleep()
        {
            Sickness = 0f;
            fatigue = 0f;
            ValleyClock.Instance?.SkipToMorning();
        }

        public void SetCharm(string charmId, bool enabled)
        {
            switch (charmId)
            {
                case "ballast_bead": ballastBead = enabled; break;
                case "reedbreath": reedbreath = enabled; break;
                case "ashheart": ashheart = enabled; break;
            }
        }

        /// <summary>How many valley hours the player has "missed" relative to someone
        /// standing at Even the whole time. This is the number Pell is reacting to,
        /// and the number the Sundering Coat puts on screen.</summary>
        public float SunderingHours =>
            ValleyClock.Instance == null ? 0f : ValleyClock.Instance.TotalHours - SubjectiveHours;
    }
}
