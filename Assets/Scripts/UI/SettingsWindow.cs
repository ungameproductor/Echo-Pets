using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;

namespace EchoPets.UI
{
    /// <summary>
    /// Lightweight settings until AudioManager lands in step 16. Persists to SaveData.settings.
    /// </summary>
    public class SettingsWindow : OverlayWindowView
    {
        private Slider _master;
        private Slider _music;
        private Slider _sfx;
        private Text _langText;
        private Text _qualityText;
        private static readonly string[] Languages = { "en", "it", "es", "fr" };
        private static readonly string[] LanguageLabels = { "EN", "IT", "ES", "FR" };

        private void Awake()
        {
            BuildShell(UIWindowId.Settings, "Settings", new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.88f));
            UITheme.Label(ContentRoot, "AudioTitle", "Audio", 22, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.94f));
            _master = CreateSlider("Master", 0.72f);
            _music = CreateSlider("Music", 0.58f);
            _sfx = CreateSlider("SFX", 0.44f);

            UITheme.Label(ContentRoot, "LangTitle", "Language", 22, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.32f), new Vector2(0.40f, 0.42f));
            _langText = UITheme.Label(ContentRoot, "LangValue", "EN", 20, TextAnchor.MiddleCenter, new Vector2(0.42f, 0.32f), new Vector2(0.62f, 0.42f));
            Button langPrev = UITheme.ButtonAt(ContentRoot, "LangPrev", "<", new Vector2(0.64f, 0.32f), new Vector2(0.76f, 0.42f), UITheme.ButtonAlt, 22);
            langPrev.onClick.AddListener(() => CycleLanguage(-1));
            Button langNext = UITheme.ButtonAt(ContentRoot, "LangNext", ">", new Vector2(0.78f, 0.32f), new Vector2(0.90f, 0.42f), UITheme.ButtonAlt, 22);
            langNext.onClick.AddListener(() => CycleLanguage(1));

            UITheme.Label(ContentRoot, "QualityTitle", "Graphics", 22, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.16f), new Vector2(0.40f, 0.28f));
            _qualityText = UITheme.Label(ContentRoot, "QualityValue", "High", 20, TextAnchor.MiddleCenter, new Vector2(0.42f, 0.16f), new Vector2(0.62f, 0.28f));
            Button qPrev = UITheme.ButtonAt(ContentRoot, "QPrev", "<", new Vector2(0.64f, 0.16f), new Vector2(0.76f, 0.28f), UITheme.ButtonAlt, 22);
            qPrev.onClick.AddListener(() => CycleQuality(-1));
            Button qNext = UITheme.ButtonAt(ContentRoot, "QNext", ">", new Vector2(0.78f, 0.16f), new Vector2(0.90f, 0.28f), UITheme.ButtonAlt, 22);
            qNext.onClick.AddListener(() => CycleQuality(1));

            Button save = UITheme.ButtonAt(ContentRoot, "Save", "Save", new Vector2(0.30f, 0.03f), new Vector2(0.70f, 0.12f), UITheme.ButtonGood, 20);
            save.onClick.AddListener(Persist);
        }

        public override void Refresh()
        {
            SettingsSaveData settings = GetSettings();
            if (settings == null) return;
            if (_master != null) _master.value = settings.masterVolume;
            if (_music != null) _music.value = settings.musicVolume;
            if (_sfx != null) _sfx.value = settings.sfxVolume;
            UpdateLanguageLabel();
            UpdateQualityLabel();
        }

        private Slider CreateSlider(string label, float yMin)
        {
            float yMax = yMin + 0.10f;
            UITheme.Label(ContentRoot, label + "Label", label, 18, TextAnchor.MiddleLeft, new Vector2(0.06f, yMin), new Vector2(0.22f, yMax));
            Image track = UITheme.Panel(ContentRoot, label + "Track", new Vector2(0.24f, yMin + 0.03f), new Vector2(0.92f, yMax - 0.03f), UITheme.Track);
            Slider slider = track.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            Image fill = UITheme.Panel(track.transform, "Fill", Vector2.zero, Vector2.one, UITheme.ButtonGood);
            slider.fillRect = fill.rectTransform;
            Image handle = UITheme.Panel(track.transform, "Handle", new Vector2(0.48f, 0f), new Vector2(0.52f, 1f), UITheme.Button);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.onValueChanged.AddListener(_ => WriteToSettings());
            return slider;
        }

        private void CycleLanguage(int delta)
        {
            SettingsSaveData settings = GetSettings();
            if (settings == null) return;
            int index = System.Array.IndexOf(Languages, settings.languageCode);
            if (index < 0) index = 0;
            index = (index + delta + Languages.Length) % Languages.Length;
            settings.languageCode = Languages[index];
            UpdateLanguageLabel();
            Persist();
        }

        private void CycleQuality(int delta)
        {
            SettingsSaveData settings = GetSettings();
            if (settings == null) return;
            settings.qualityLevel = Mathf.Clamp(settings.qualityLevel + delta, 0, 2);
            QualitySettings.SetQualityLevel(settings.qualityLevel, true);
            UpdateQualityLabel();
            Persist();
        }

        private void WriteToSettings()
        {
            SettingsSaveData settings = GetSettings();
            if (settings == null) return;
            if (_master != null) settings.masterVolume = _master.value;
            if (_music != null) settings.musicVolume = _music.value;
            if (_sfx != null) settings.sfxVolume = _sfx.value;
            AudioListener.volume = settings.isMuted ? 0f : Mathf.Clamp01(settings.masterVolume);
        }

        private void Persist()
        {
            WriteToSettings();
            GameManager.Instance?.SaveCurrentSession();
            UIManager.Instance?.ShowToast("Settings saved.");
        }

        private void UpdateLanguageLabel()
        {
            SettingsSaveData settings = GetSettings();
            int index = settings != null ? System.Array.IndexOf(Languages, settings.languageCode) : 0;
            if (index < 0) index = 0;
            if (_langText != null) _langText.text = LanguageLabels[index];
        }

        private void UpdateQualityLabel()
        {
            SettingsSaveData settings = GetSettings();
            int level = settings != null ? settings.qualityLevel : 2;
            string label = level == 0 ? "Low" : level == 1 ? "Medium" : "High";
            if (_qualityText != null) _qualityText.text = label;
        }

        private static SettingsSaveData GetSettings()
        {
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            if (data == null)
            {
                return null;
            }

            if (data.settings == null)
            {
                data.settings = new SettingsSaveData();
            }

            return data.settings;
        }
    }
}
