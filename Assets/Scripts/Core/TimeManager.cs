using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EchoPets.Core
{
    /// <summary>
    /// Represents four distinct phases of the day/night cycle.
    /// </summary>
    public enum DayNightPhase
    {
        Dawn,   // 05:00 - 07:59
        Day,    // 08:00 - 17:59
        Sunset, // 18:00 - 20:59
        Night   // 21:00 - 04:59
    }

    /// <summary>
    /// Manages game time, system clock synchronization, 2D ambient lighting transitions,
    /// day/night phase updates, and night time action restrictions.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Header("Clock Settings")]
        [Tooltip("Use real-world system clock for current time. If false, uses simulated game clock.")]
        [SerializeField] private bool _useSystemClock = true;

        [Tooltip("Speed multiplier for simulated game clock when system clock is disabled.")]
        [SerializeField] private float _simulatedTimeScale = 60f; // 1 real second = 1 game minute by default

        [Header("Phase Hour Thresholds (24h format)")]
        [Range(0, 23)] [SerializeField] private int _dawnStartHour = 5;   // 05:00
        [Range(0, 23)] [SerializeField] private int _dayStartHour = 8;    // 08:00
        [Range(0, 23)] [SerializeField] private int _sunsetStartHour = 18; // 18:00
        [Range(0, 23)] [SerializeField] private int _nightStartHour = 21;  // 21:00

        [Header("2D Lighting Settings")]
        [Tooltip("Global Light2D component controlled by day/night cycle transitions.")]
        [SerializeField] private Light2D _globalLight2D;

        [Tooltip("Ambient color during Dawn.")]
        [SerializeField] private Color _dawnColor = new Color(1.0f, 0.78f, 0.65f, 1.0f);

        [Tooltip("Ambient color during Day.")]
        [SerializeField] private Color _dayColor = new Color(1.0f, 0.98f, 0.95f, 1.0f);

        [Tooltip("Ambient color during Sunset.")]
        [SerializeField] private Color _sunsetColor = new Color(0.95f, 0.55f, 0.42f, 1.0f);

        [Tooltip("Ambient color during Night.")]
        [SerializeField] private Color _nightColor = new Color(0.2f, 0.25f, 0.48f, 1.0f);

        [Tooltip("Duration in minutes for light color blending across phase transitions.")]
        [SerializeField] private float _transitionBlendMinutes = 30f;

        #region Events

        /// <summary> Fired when the day/night phase changes. </summary>
        public static event Action<DayNightPhase> OnPhaseChanged;

        /// <summary> Fired every minute change (hour, minute). </summary>
        public static event Action<int, int> OnTimeUpdated;

        /// <summary> Fired when midnight strikes or a new day begins. </summary>
        public static event Action OnDayPassed;

        #endregion

        #region State Variables

        private DayNightPhase _currentPhase = DayNightPhase.Day;
        private int _currentHour = 12;
        private int _currentMinute = 0;
        private float _simulatedMinuteAccumulator = 0f;
        private int _lastEvaluatedDay = -1;

        private bool _visualDayNightEnabled = true;

        #endregion

        #region Properties

        /// <summary> Current active day/night phase. </summary>
        public DayNightPhase CurrentPhase => _currentPhase;

        /// <summary> Current hour of the day (0-23). </summary>
        public int CurrentHour => _currentHour;

        /// <summary> Current minute of the hour (0-59). </summary>
        public int CurrentMinute => _currentMinute;

        /// <summary> Returns true if current phase is Night. </summary>
        public bool IsNightTime => _currentPhase == DayNightPhase.Night;

        /// <summary> Assigned global 2D light component. </summary>
        public Light2D GlobalLight2D
        {
            get => _globalLight2D;
            set => _globalLight2D = value;
        }

        /// <summary> When false, lighting stays on the daytime color. </summary>
        public bool VisualDayNightEnabled
        {
            get => _visualDayNightEnabled;
            set
            {
                _visualDayNightEnabled = value;
                UpdateLightingColor();
            }
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            UpdateClockTime();
            _lastEvaluatedDay = DateTime.Now.Day;
        }

        private void Update()
        {
            if (_useSystemClock)
            {
                UpdateClockTime();
            }
            else
            {
                AdvanceSimulatedClock(Time.deltaTime);
            }

            UpdateLightingColor();
        }

        #endregion

        #region Clock Logic

        private void UpdateClockTime()
        {
            DateTime now = DateTime.Now;
            int newHour = now.Hour;
            int newMinute = now.Minute;

            if (now.Day != _lastEvaluatedDay && _lastEvaluatedDay != -1)
            {
                _lastEvaluatedDay = now.Day;
                OnDayPassed?.Invoke();
            }

            SetTime(newHour, newMinute);
        }

        private void AdvanceSimulatedClock(float deltaTime)
        {
            _simulatedMinuteAccumulator += deltaTime * (_simulatedTimeScale / 60f);

            if (_simulatedMinuteAccumulator >= 1.0f)
            {
                int minutesToAdd = Mathf.FloorToInt(_simulatedMinuteAccumulator);
                _simulatedMinuteAccumulator -= minutesToAdd;

                int totalMinutes = _currentMinute + minutesToAdd;
                int newMinute = totalMinutes % 60;
                int hoursToAdd = totalMinutes / 60;
                int newHour = (_currentHour + hoursToAdd) % 24;

                if (_currentHour + hoursToAdd >= 24)
                {
                    OnDayPassed?.Invoke();
                }

                SetTime(newHour, newMinute);
            }
        }

        private void SetTime(int hour, int minute)
        {
            bool minuteChanged = (_currentMinute != minute || _currentHour != hour);

            _currentHour = hour;
            _currentMinute = minute;

            DayNightPhase evaluatedPhase = CalculatePhaseForHour(hour);
            if (evaluatedPhase != _currentPhase)
            {
                _currentPhase = evaluatedPhase;
                Debug.Log($"[TimeManager] Day/Night Phase changed to: {_currentPhase}");
                OnPhaseChanged?.Invoke(_currentPhase);
            }

            if (minuteChanged)
            {
                OnTimeUpdated?.Invoke(_currentHour, _currentMinute);
            }
        }

        /// <summary>
        /// Evaluates phase classification given an hour of the day (0-23).
        /// </summary>
        public DayNightPhase CalculatePhaseForHour(int hour)
        {
            if (hour >= _dawnStartHour && hour < _dayStartHour)
            {
                return DayNightPhase.Dawn;
            }
            if (hour >= _dayStartHour && hour < _sunsetStartHour)
            {
                return DayNightPhase.Day;
            }
            if (hour >= _sunsetStartHour && hour < _nightStartHour)
            {
                return DayNightPhase.Sunset;
            }
            return DayNightPhase.Night;
        }

        #endregion

        #region Lighting & Visuals

        /// <summary>
        /// Updates the 2D ambient light color based on current phase and time smooth interpolation.
        /// </summary>
        private void UpdateLightingColor()
        {
            if (_globalLight2D == null) return;

            Color targetColor = _visualDayNightEnabled ? GetTargetLightColor() : _dayColor;
            _globalLight2D.color = targetColor;
        }

        /// <summary>
        /// Computes current ambient light color interpolated between phase colors using transition blend window.
        /// </summary>
        public Color GetTargetLightColor()
        {
            float timeInHours = _currentHour + (_currentMinute / 60f);
            float blendWindowHours = Mathf.Clamp(_transitionBlendMinutes / 60f, 0.1f, 3.0f);

            // Interpolate smoothly around transition boundary hours
            switch (_currentPhase)
            {
                case DayNightPhase.Dawn:
                    float dawnProgress = Mathf.InverseLerp(_dawnStartHour, _dawnStartHour + blendWindowHours, timeInHours);
                    return Color.Lerp(_dawnColor, _dayColor, dawnProgress);

                case DayNightPhase.Day:
                    float dayProgress = Mathf.InverseLerp(_dayStartHour, _dayStartHour + blendWindowHours, timeInHours);
                    return Color.Lerp(_dayColor, _sunsetColor, dayProgress);

                case DayNightPhase.Sunset:
                    float sunsetProgress = Mathf.InverseLerp(_sunsetStartHour, _sunsetStartHour + blendWindowHours, timeInHours);
                    return Color.Lerp(_sunsetColor, _nightColor, sunsetProgress);

                case DayNightPhase.Night:
                default:
                    // Night spans across midnight (21:00 to 05:00)
                    float nightTimeVal = timeInHours >= _nightStartHour ? timeInHours : timeInHours + 24f;
                    float nightEndVal = _dawnStartHour + 24f;
                    float nightProgress = Mathf.InverseLerp(_nightStartHour, _nightStartHour + blendWindowHours, nightTimeVal);
                    return Color.Lerp(_nightColor, _dawnColor, nightProgress);
            }
        }

        #endregion

        #region Night Action Restrictions

        /// <summary>
        /// Checks whether a specific gameplay action is permitted during Night phase.
        /// </summary>
        /// <param name="actionName">Action name (e.g., Minigame, Training, Walk, Feed, Sleep, Medicine).</param>
        /// <returns>True if allowed at night, false if restricted.</returns>
        public bool IsActionAllowedAtNight(string actionName)
        {
            if (!IsNightTime) return true;

            if (string.IsNullOrEmpty(actionName)) return true;

            string normalized = actionName.Trim().ToLowerInvariant();

            // Care/Essential actions permitted at night
            switch (normalized)
            {
                case "sleep":
                case "rest":
                case "medicine":
                case "heal":
                case "pet":
                case "cuddle":
                case "quietread":
                case "clean":
                case "feed":
                    return true;

                // High energy or outdoor activities blocked at night
                case "minigame":
                case "playminigame":
                case "outdoorwalk":
                case "walk":
                case "heavytraining":
                case "train":
                case "loudmusic":
                case "explore":
                    return false;

                default:
                    return true;
            }
        }

        /// <summary>
        /// Checks if an action can be performed now, returning an explanatory message if blocked by night phase.
        /// </summary>
        public bool CanPerformAction(string actionType, out string blockReason)
        {
            if (IsActionAllowedAtNight(actionType))
            {
                blockReason = string.Empty;
                return true;
            }

            blockReason = "Shh! Your pet is resting during nighttime. Loud or energetic activities are unavailable until morning.";
            return false;
        }

        #endregion
    }
}
