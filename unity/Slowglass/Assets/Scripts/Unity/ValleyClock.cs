using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// The Even hour — the valley's shared clock.
    ///
    /// It ticks at exactly one rate everywhere, regardless of local temper. This is
    /// what the market, the NPC calendar, and the save file run on. Local time is a
    /// *multiplier applied to processes*, not a second clock; without one shared
    /// reference the whole fiction of "we are separated by rate" has nothing to be
    /// separated against.
    ///
    /// A day is 21 real minutes. A Firing (season) is 28 days.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class ValleyClock : MonoBehaviour
    {
        public static ValleyClock Instance { get; private set; }

        [SerializeField] bool paused;

        Constants _k;

        /// <summary>Hours since the game began, on the Even clock.</summary>
        public float TotalHours { get; private set; }

        public int Day => Mathf.FloorToInt(TotalHours / Mathf.Max(1, _k?.HoursPerDay ?? 24));
        public float HourOfDay => TotalHours % Mathf.Max(1, _k?.HoursPerDay ?? 24);
        public int FiringIndex => _k == null ? 0 : (Day / Mathf.Max(1, _k.DaysPerFiring)) % 4;
        public int DayOfFiring => _k == null ? 0 : Day % Mathf.Max(1, _k.DaysPerFiring);
        public int Year => _k == null ? 0 : Day / Mathf.Max(1, _k.DaysPerFiring * 4);

        public string FiringName
        {
            get
            {
                switch (FiringIndex)
                {
                    case 0: return "Greenware";
                    case 1: return "Bisque";
                    case 2: return "Glaze";
                    default: return "Anneal";
                }
            }
        }

        /// <summary>Fires once per in-game hour. Everything that simulates over time
        /// subscribes here rather than integrating in Update, so a single authority
        /// decides how much time passed — including across a sleep skip.</summary>
        public event System.Action<float> HourTicked;

        /// <summary>Fires on the first hour of a new day.</summary>
        public event System.Action<int> DayStarted;

        /// <summary>Fires when the Firing changes. Greenware drifts the valley fast,
        /// Anneal drifts it slow, and Anneal is the season the game is about.</summary>
        public event System.Action<int> FiringChanged;

        float _accumulator;
        int _lastDay = -1;
        int _lastFiring = -1;

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            if (ContentLoader.Ready) _k = ContentLoader.Database.Constants;
            else
            {
                var loader = FindFirstObjectByType<ContentLoader>();
                if (loader != null) loader.Loaded += db => _k = db.Constants;
            }
        }

        void Update()
        {
            if (paused || _k == null) return;

            float hoursPerRealSecond = _k.HoursPerDay / (_k.RealMinutesPerDay * 60f);
            _accumulator += Time.deltaTime * hoursPerRealSecond;

            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                Tick(1f);
            }
        }

        void Tick(float hours)
        {
            TotalHours += hours;
            HourTicked?.Invoke(hours);

            if (Day != _lastDay)
            {
                _lastDay = Day;
                DayStarted?.Invoke(Day);
            }
            if (FiringIndex != _lastFiring)
            {
                _lastFiring = FiringIndex;
                FiringChanged?.Invoke(FiringIndex);
            }
        }

        /// <summary>
        /// Sleeping, or the Reedbreath charm running you forward through fast ground.
        ///
        /// Advances in hourly steps rather than one big jump so that every subscriber
        /// integrates correctly — a crop that should have matured, rotted, and been
        /// replanted twice during a long skip actually does.
        /// </summary>
        public void SkipHours(float hours)
        {
            int whole = Mathf.Max(0, Mathf.FloorToInt(hours));
            for (int i = 0; i < whole; i++) Tick(1f);
        }

        public void SkipToMorning(int wakeHour = 6)
        {
            int hoursPerDay = Mathf.Max(1, _k?.HoursPerDay ?? 24);
            float now = HourOfDay;
            float target = wakeHour;
            float delta = target > now ? target - now : hoursPerDay - now + target;
            SkipHours(delta);
        }

        public void SetPaused(bool value) => paused = value;
    }
}
