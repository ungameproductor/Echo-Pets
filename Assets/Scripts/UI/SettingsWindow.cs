using UnityEngine;
using UnityEngine.UI;
using EchoPets.Audio;
using EchoPets.Core;
using EchoPets.Settings;
using EchoPets.Tutorial;

namespace EchoPets.UI
{
    /// <summary>
    /// Full settings: audio buses, graphics, accessibility, controls, EN/IT/ES/FR, backups.
    /// </summary>
    public class SettingsWindow : OverlayWindowView
    {
        private enum Tab
        {
            Audio,
            Graphics,
            Accessibility,
            Controls,
            Language,
            Save
        }

        private Tab _tab = Tab.Audio;
        private RectTransform _content;
        private readonly Button[] _tabButtons = new Button[6];

        private void Awake()
        {
            BuildShell(UIWindowId.Settings, Localization.Get("window.Settings"), new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.94f));

            string[] keys =
            {
                "settings.tab.audio", "settings.tab.graphics", "settings.tab.accessibility",
                "settings.tab.controls", "settings.tab.language", "settings.tab.save"
            };
            Tab[] tabs = { Tab.Audio, Tab.Graphics, Tab.Accessibility, Tab.Controls, Tab.Language, Tab.Save };
            float height = 1f / keys.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                float yMax = 1f - i * height;
                Button tab = UITheme.ButtonAt(ContentRoot, keys[i], Localization.Get(keys[i]), new Vector2(0.02f, yMax - height + 0.01f), new Vector2(0.22f, yMax - 0.01f), UITheme.ButtonAlt, 16);
                Tab captured = tabs[i];
                tab.onClick.AddListener(() =>
                {
                    _tab = captured;
                    Refresh();
                });
                _tabButtons[i] = tab;
            }

            Image panel = UITheme.Panel(ContentRoot, "Panel", new Vector2(0.24f, 0.02f), new Vector2(0.98f, 0.98f), new Color(1f, 1f, 1f, 0.06f));
            _content = panel.rectTransform;
        }

        private void OnEnable()
        {
            SettingsManager.OnLanguageChanged += Refresh;
        }

        private void OnDisable()
        {
            SettingsManager.OnLanguageChanged -= Refresh;
        }

        public override void Refresh()
        {
            base.Refresh();
            SetTitle(Localization.Get("window.Settings"));
            string[] keys =
            {
                "settings.tab.audio", "settings.tab.graphics", "settings.tab.accessibility",
                "settings.tab.controls", "settings.tab.language", "settings.tab.save"
            };
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                if (_tabButtons[i] == null) continue;
                Text label = _tabButtons[i].GetComponentInChildren<Text>();
                if (label != null) label.text = Localization.Get(keys[i]);
                Image image = _tabButtons[i].GetComponent<Image>();
                if (image != null)
                {
                    image.color = (Tab)i == _tab ? UITheme.Selected : UITheme.ButtonAlt;
                }
            }

            RebuildContent();
        }

        private void RebuildContent()
        {
            UITheme.ClearChildren(_content);
            SettingsSaveData data = SettingsManager.Current;
            if (data == null) return;

            switch (_tab)
            {
                case Tab.Audio:
                    BuildAudio(data);
                    break;
                case Tab.Graphics:
                    BuildGraphics(data);
                    break;
                case Tab.Accessibility:
                    BuildAccessibility(data);
                    break;
                case Tab.Controls:
                    BuildControls(data);
                    break;
                case Tab.Language:
                    BuildLanguage(data);
                    break;
                case Tab.Save:
                    BuildSave();
                    break;
            }
        }

        private void BuildAudio(SettingsSaveData data)
        {
            CreateSlider(Localization.Get("settings.master"), 0.82f, data.masterVolume, v => SettingsManager.Instance.SetMasterVolume(v));
            CreateSlider(Localization.Get("settings.music"), 0.66f, data.musicVolume, v => SettingsManager.Instance.SetMusicVolume(v));
            CreateSlider(Localization.Get("settings.sfx"), 0.50f, data.sfxVolume, v => SettingsManager.Instance.SetSfxVolume(v));
            CreateSlider(Localization.Get("settings.ui"), 0.34f, data.uiVolume, v => SettingsManager.Instance.SetUiVolume(v));
            CreateToggle(Localization.Get("settings.mute"), 0.18f, data.isMuted, v => SettingsManager.Instance.SetMuted(v));
            Button test = UITheme.ButtonAt(_content, "Test", Localization.Get("settings.test"), new Vector2(0.08f, 0.04f), new Vector2(0.48f, 0.14f), UITheme.Button, 18);
            test.onClick.AddListener(() => AudioManager.Instance?.Play(SoundId.TestTone));
            Button save = UITheme.ButtonAt(_content, "Save", Localization.Get("ui.save"), new Vector2(0.52f, 0.04f), new Vector2(0.92f, 0.14f), UITheme.ButtonGood, 18);
            save.onClick.AddListener(Persist);
        }

        private void BuildGraphics(SettingsSaveData data)
        {
            CreateCycle(Localization.Get("settings.quality"), QualityLabel(data.qualityLevel), 0.82f,
                () => SettingsManager.Instance.SetQuality(data.qualityLevel - 1),
                () => SettingsManager.Instance.SetQuality(data.qualityLevel + 1));
            CreateCycle(Localization.Get("settings.fps"), FpsLabel(data.targetFPS), 0.64f, () => CycleFps(-1), () => CycleFps(1));
            CreateToggle(Localization.Get("settings.vsync"), 0.46f, data.vsync, v => SettingsManager.Instance.SetVsync(v));
            CreateToggle(Localization.Get("settings.daynight"), 0.32f, data.dayNightCycleEnabled, v => SettingsManager.Instance.SetDayNightCycle(v));
            CreateToggle(Localization.Get("settings.particles"), 0.18f, data.particlesEnabled, v => SettingsManager.Instance.SetParticles(v));
            CreateSaveButton(0.04f);
        }

        private void BuildAccessibility(SettingsSaveData data)
        {
            CreateToggle(Localization.Get("settings.high_contrast"), 0.82f, data.highContrast, v => SettingsManager.Instance.SetHighContrast(v));
            CreateToggle(Localization.Get("settings.large_text"), 0.66f, data.largeText, v => SettingsManager.Instance.SetLargeText(v));
            CreateToggle(Localization.Get("settings.reduce_motion"), 0.50f, data.reduceMotion, v => SettingsManager.Instance.SetReduceMotion(v));
            CreateToggle(Localization.Get("settings.screen_reader"), 0.34f, data.screenReaderAnnouncements, v => SettingsManager.Instance.SetScreenReader(v));
            CreateToggle(Localization.Get("settings.focus"), 0.18f, data.visibleKeyboardFocus, v => SettingsManager.Instance.SetVisibleFocus(v));
            CreateSaveButton(0.04f);
        }

        private void BuildControls(SettingsSaveData data)
        {
            CreateToggle(Localization.Get("settings.confirm_actions"), 0.72f, data.confirmBeforeActions, v => SettingsManager.Instance.SetConfirmBeforeActions(v));
            CreateToggle(Localization.Get("settings.hold_to_act"), 0.50f, data.holdToAct, v => SettingsManager.Instance.SetHoldToAct(v));
            CreateToggle(Localization.Get("settings.vibration"), 0.28f, data.vibrationEnabled, v => SettingsManager.Instance.SetVibration(v));
            CreateSaveButton(0.08f);
        }

        private void BuildLanguage(SettingsSaveData data)
        {
            CreateLanguageButton(GameLanguage.English, "settings.lang.en", 0.78f);
            CreateLanguageButton(GameLanguage.Italian, "settings.lang.it", 0.60f);
            CreateLanguageButton(GameLanguage.Spanish, "settings.lang.es", 0.42f);
            CreateLanguageButton(GameLanguage.French, "settings.lang.fr", 0.24f);
            CreateSaveButton(0.06f);
        }

        private void BuildSave()
        {
            if (SaveManager.Instance == null)
            {
                UITheme.Label(_content, "None", Localization.Get("settings.backup.none"), 18, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.7f), UITheme.InkMuted);
                CreateSaveAndReplay(0.08f);
                return;
            }

            var paths = SaveManager.Instance.GetExistingBackupPaths();
            if (paths == null || paths.Count == 0)
            {
                UITheme.Label(_content, "None", Localization.Get("settings.backup.none"), 18, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.7f), UITheme.InkMuted);
                CreateSaveAndReplay(0.08f);
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                int index = i + 1;
                string path = SaveManager.Instance.GetBackupFilePath(index);
                bool exists = System.IO.File.Exists(path);
                float y = 0.78f - i * 0.2f;
                string label = exists
                    ? Localization.Format("settings.backup.restore", index) + "  " + System.IO.File.GetLastWriteTime(path).ToString("g")
                    : Localization.Format("settings.backup.restore", index);
                Button button = UITheme.ButtonAt(_content, "Bak" + index, label, new Vector2(0.08f, y - 0.12f), new Vector2(0.92f, y), exists ? UITheme.Button : UITheme.Track, 16);
                button.interactable = exists;
                int captured = index;
                button.onClick.AddListener(() => RestoreBackup(captured));
            }

            CreateSaveAndReplay(0.04f);
        }

        private void CreateLanguageButton(GameLanguage language, string key, float y)
        {
            bool selected = Localization.FromCode(SettingsManager.Current.languageCode) == language;
            Button button = UITheme.ButtonAt(_content, key, Localization.Get(key), new Vector2(0.12f, y - 0.12f), new Vector2(0.88f, y), selected ? UITheme.Selected : UITheme.Button, 20);
            button.onClick.AddListener(() =>
            {
                SettingsManager.Instance.SetLanguage(language);
                Persist();
            });
        }

        private void CreateSlider(string label, float y, float value, System.Action<float> onChanged)
        {
            UITheme.Label(_content, label + "L", label, 18, TextAnchor.MiddleLeft, new Vector2(0.04f, y), new Vector2(0.28f, y + 0.12f));
            Image track = UITheme.Panel(_content, label + "T", new Vector2(0.30f, y + 0.03f), new Vector2(0.94f, y + 0.09f), UITheme.Track);
            Slider slider = track.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            Image fill = UITheme.Panel(track.transform, "Fill", Vector2.zero, Vector2.one, UITheme.ButtonGood);
            slider.fillRect = fill.rectTransform;
            Image handle = UITheme.Panel(track.transform, "Handle", new Vector2(0.48f, 0f), new Vector2(0.52f, 1f), UITheme.Button);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChanged(v));
        }

        private void CreateToggle(string label, float y, bool value, System.Action<bool> onChanged)
        {
            Button button = UITheme.ButtonAt(_content, label, $"{label}: {(value ? Localization.Get("settings.on") : Localization.Get("settings.off"))}", new Vector2(0.08f, y), new Vector2(0.92f, y + 0.12f), value ? UITheme.ButtonGood : UITheme.Button, 18);
            button.onClick.AddListener(() =>
            {
                onChanged(!value);
                Refresh();
            });
        }

        private void CreateCycle(string label, string value, float y, System.Action prev, System.Action next)
        {
            UITheme.Label(_content, label, label, 18, TextAnchor.MiddleLeft, new Vector2(0.06f, y), new Vector2(0.36f, y + 0.12f));
            UITheme.Label(_content, label + "V", value, 18, TextAnchor.MiddleCenter, new Vector2(0.38f, y), new Vector2(0.64f, y + 0.12f));
            Button left = UITheme.ButtonAt(_content, label + "P", "<", new Vector2(0.66f, y + 0.02f), new Vector2(0.78f, y + 0.10f), UITheme.ButtonAlt, 20);
            left.onClick.AddListener(() =>
            {
                prev();
                Refresh();
            });
            Button right = UITheme.ButtonAt(_content, label + "N", ">", new Vector2(0.80f, y + 0.02f), new Vector2(0.92f, y + 0.10f), UITheme.ButtonAlt, 20);
            right.onClick.AddListener(() =>
            {
                next();
                Refresh();
            });
        }

        private void CreateSaveButton(float y)
        {
            Button save = UITheme.ButtonAt(_content, "Save", Localization.Get("ui.save"), new Vector2(0.28f, y), new Vector2(0.72f, y + 0.10f), UITheme.ButtonGood, 18);
            save.onClick.AddListener(Persist);
        }

        private void CreateSaveAndReplay(float y)
        {
            Button replay = UITheme.ButtonAt(_content, "ReplayTut", Localization.Get("tutorial.replay"), new Vector2(0.06f, y), new Vector2(0.48f, y + 0.10f), UITheme.ButtonAlt, 16);
            replay.onClick.AddListener(ReplayTutorial);
            Button save = UITheme.ButtonAt(_content, "Save", Localization.Get("ui.save"), new Vector2(0.52f, y), new Vector2(0.94f, y + 0.10f), UITheme.ButtonGood, 16);
            save.onClick.AddListener(Persist);
        }

        private static void ReplayTutorial()
        {
            UIManager.Instance?.CloseWindow(UIWindowId.Settings);
            TutorialManager.Instance?.Replay();
        }

        private void CycleFps(int delta)
        {
            int[] options = { 30, 60, 120, 0 };
            int current = SettingsManager.Current.targetFPS;
            int index = 1;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == current) index = i;
            }

            index = (index + delta + options.Length) % options.Length;
            SettingsManager.Instance.SetTargetFps(options[index]);
        }

        private static string QualityLabel(int level)
        {
            if (level <= 0) return Localization.Get("settings.quality.low");
            if (level == 1) return Localization.Get("settings.quality.medium");
            return Localization.Get("settings.quality.high");
        }

        private static string FpsLabel(int fps)
        {
            return fps <= 0 ? "∞" : fps.ToString();
        }

        private void RestoreBackup(int index)
        {
            bool ok = SaveManager.Instance != null && SaveManager.Instance.RestoreFromBackup(index);
            UIManager.Instance?.ShowToast(Localization.Get(ok ? "settings.backup.restored" : "settings.backup.failed"));
            if (ok)
            {
                GameManager.Instance?.LoadExistingGame();
            }
        }

        private static void Persist()
        {
            SettingsManager.Instance?.Persist();
            UIManager.Instance?.ShowToast(Localization.Get("settings.saved"));
        }
    }
}
