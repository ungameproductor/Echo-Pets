using System;
using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;

namespace EchoPets.Settings
{
    /// <summary>
    /// Loads and applies audio, graphics, accessibility, controls, and language preferences.
    /// Device prefs stay in PlayerPrefs; a copy is also stored on SaveData.settings.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        private const string PrefsKey = "EchoPets.SettingsJson";

        private static SettingsManager _instance;
        private static SettingsSaveData _current = new SettingsSaveData();

        public static SettingsManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<SettingsManager>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        public static SettingsSaveData Current => _current ?? (_current = new SettingsSaveData());

        public static event Action OnAudioChanged;
        public static event Action OnGraphicsChanged;
        public static event Action OnAccessibilityChanged;
        public static event Action OnLanguageChanged;
        public static event Action OnSettingsChanged;

        public static bool HighContrast => Current.highContrast;
        public static bool LargeText => Current.largeText;
        public static bool ReduceMotion => Current.reduceMotion;
        public static bool ConfirmBeforeActions => Current.confirmBeforeActions;
        public static bool HoldToAct => Current.holdToAct;
        public static float TextScale => Current.largeText ? 1.28f : 1f;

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
            LoadFromPrefs();
            ApplyAll();
        }

        private void OnEnable()
        {
            GameManager.OnSaveDataLoaded += HandleSaveLoaded;
            GameManager.OnNewGameStarted += HandleSaveLoaded;
            GameManager.OnGameInitialized += HandleSaveLoaded;
        }

        private void OnDisable()
        {
            GameManager.OnSaveDataLoaded -= HandleSaveLoaded;
            GameManager.OnNewGameStarted -= HandleSaveLoaded;
            GameManager.OnGameInitialized -= HandleSaveLoaded;
        }

        #endregion

        #region Public API

        public void SetMasterVolume(float value)
        {
            Current.masterVolume = Mathf.Clamp01(value);
            NotifyAudio();
        }

        public void SetMusicVolume(float value)
        {
            Current.musicVolume = Mathf.Clamp01(value);
            NotifyAudio();
        }

        public void SetSfxVolume(float value)
        {
            Current.sfxVolume = Mathf.Clamp01(value);
            NotifyAudio();
        }

        public void SetUiVolume(float value)
        {
            Current.uiVolume = Mathf.Clamp01(value);
            NotifyAudio();
        }

        public void SetMuted(bool muted)
        {
            Current.isMuted = muted;
            NotifyAudio();
        }

        public void SetQuality(int level)
        {
            Current.qualityLevel = Mathf.Clamp(level, 0, 2);
            ApplyGraphics();
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void SetTargetFps(int fps)
        {
            Current.targetFPS = fps;
            ApplyGraphics();
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void SetVsync(bool enabled)
        {
            Current.vsync = enabled;
            ApplyGraphics();
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void SetDayNightCycle(bool enabled)
        {
            Current.dayNightCycleEnabled = enabled;
            ApplyGraphics();
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void SetParticles(bool enabled)
        {
            Current.particlesEnabled = enabled;
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void SetHighContrast(bool enabled)
        {
            Current.highContrast = enabled;
            NotifyAccessibility();
        }

        public void SetLargeText(bool enabled)
        {
            Current.largeText = enabled;
            NotifyAccessibility();
        }

        public void SetReduceMotion(bool enabled)
        {
            Current.reduceMotion = enabled;
            NotifyAccessibility();
        }

        public void SetScreenReader(bool enabled)
        {
            Current.screenReaderAnnouncements = enabled;
            NotifyAccessibility();
        }

        public void SetVisibleFocus(bool enabled)
        {
            Current.visibleKeyboardFocus = enabled;
            NotifyAccessibility();
        }

        public void SetConfirmBeforeActions(bool enabled)
        {
            Current.confirmBeforeActions = enabled;
            OnSettingsChanged?.Invoke();
        }

        public void SetHoldToAct(bool enabled)
        {
            Current.holdToAct = enabled;
            OnSettingsChanged?.Invoke();
        }

        public void SetVibration(bool enabled)
        {
            Current.vibrationEnabled = enabled;
            OnSettingsChanged?.Invoke();
        }

        public void SetLanguage(GameLanguage language)
        {
            Current.languageCode = Localization.ToCode(language);
            Localization.SetLanguage(language);
            OnLanguageChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public void Persist()
        {
            PersistPrefs();
            GameManager.Instance?.SaveCurrentSession();
        }

        public void PersistPrefs()
        {
            CopyIntoSave();
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public void ApplyAll()
        {
            Localization.SetLanguageCode(Current.languageCode);
            ApplyGraphics();
            OnAudioChanged?.Invoke();
            OnAccessibilityChanged?.Invoke();
            OnLanguageChanged?.Invoke();
            OnGraphicsChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        public static void TryVibrate()
        {
            if (Current == null || !Current.vibrationEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        public static ColorBlock ApplyFocus(ColorBlock colors)
        {
            if (!Current.visibleKeyboardFocus) return colors;
            colors.highlightedColor = Color.Lerp(colors.highlightedColor, Color.yellow, 0.45f);
            colors.selectedColor = Color.Lerp(colors.selectedColor, Color.yellow, 0.35f);
            return colors;
        }

        #endregion

        #region Internals

        private void HandleSaveLoaded()
        {
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            if (!PlayerPrefs.HasKey(PrefsKey) && data != null && data.settings != null)
            {
                _current = Clone(data.settings);
                UpgradeSettings(_current);
            }

            CopyIntoSave();
            ApplyAll();
        }

        private void LoadFromPrefs()
        {
            if (!PlayerPrefs.HasKey(PrefsKey))
            {
                _current = new SettingsSaveData();
                return;
            }

            try
            {
                _current = JsonUtility.FromJson<SettingsSaveData>(PlayerPrefs.GetString(PrefsKey)) ?? new SettingsSaveData();
                UpgradeSettings(_current);
            }
            catch
            {
                _current = new SettingsSaveData();
            }
        }

        private static void CopyIntoSave()
        {
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            if (data == null) return;
            data.settings = Clone(Current);
        }

        private static void UpgradeSettings(SettingsSaveData data)
        {
            if (data == null) return;
            if (data.settingsSchema >= 2) return;
            if (data.uiVolume <= 0.001f)
            {
                data.uiVolume = data.sfxVolume > 0.001f ? data.sfxVolume : 0.8f;
            }

            data.particlesEnabled = true;
            data.settingsSchema = 2;
        }

        private static SettingsSaveData Clone(SettingsSaveData source)
        {
            return JsonUtility.FromJson<SettingsSaveData>(JsonUtility.ToJson(source));
        }

        private void ApplyGraphics()
        {
            QualitySettings.SetQualityLevel(Mathf.Clamp(Current.qualityLevel, 0, 2), true);
            QualitySettings.vSyncCount = Current.vsync ? 1 : 0;
            Application.targetFrameRate = Current.targetFPS <= 0 ? -1 : Current.targetFPS;
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.VisualDayNightEnabled = Current.dayNightCycleEnabled;
            }
        }

        private void NotifyAudio()
        {
            OnAudioChanged?.Invoke();
            OnSettingsChanged?.Invoke();
            PersistPrefs();
        }

        private void NotifyAccessibility()
        {
            OnAccessibilityChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }

        #endregion
    }
}
