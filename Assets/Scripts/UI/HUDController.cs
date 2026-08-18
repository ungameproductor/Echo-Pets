using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Pet;
using EchoPets.Audio;
using EchoPets.Inventory;
using EchoPets.Settings;
using EchoPets.Tutorial;

namespace EchoPets.UI
{
    /// <summary>
    /// Home HUD: pet identity, currency, clock/phase, six threshold-colored stat bars,
    /// care action bar with hover previews, and navigation stubs for later windows.
    /// Builds a runtime canvas if no UI is assigned in the scene.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        public static event Action OnHudReady;

        [Header("Optional Scene Bindings")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private Text _petNameText;
        [SerializeField] private Text _rarityText;
        [SerializeField] private Text _stateText;
        [SerializeField] private Text _coinsText;
        [SerializeField] private Text _gemsText;
        [SerializeField] private Text _clockText;
        [SerializeField] private Text _phaseText;
        [SerializeField] private Text _previewHintText;
        [SerializeField] private RectTransform _statBarRoot;
        [SerializeField] private RectTransform _careBarRoot;
        [SerializeField] private RectTransform _navBarRoot;

        private readonly Dictionary<string, StatBarWidgets> _statBars = new Dictionary<string, StatBarWidgets>();
        private readonly List<CareButtonWidgets> _careButtons = new List<CareButtonWidgets>();
        private readonly List<(Text text, string key)> _navLabels = new List<(Text, string)>();
        private readonly Dictionary<UIWindowId, RectTransform> _navRects = new Dictionary<UIWindowId, RectTransform>();
        private Image _headerImage;
        private CareActionType? _hoveredAction;
        private CareActionType _holdAction;
        private float _holdStart = -1f;
        private Font _uiFont;
        private bool _builtRuntimeHud;

        private static readonly Color CriticalColor = new Color(0.86f, 0.32f, 0.32f);
        private static readonly Color LowColor = new Color(0.93f, 0.62f, 0.28f);
        private static readonly Color NormalColor = new Color(0.55f, 0.72f, 0.58f);
        private static readonly Color HighColor = new Color(0.45f, 0.78f, 0.72f);
        private static readonly Color PreviewPositive = new Color(0.35f, 0.78f, 0.42f, 0.85f);
        private static readonly Color PreviewNegative = new Color(0.82f, 0.28f, 0.32f, 0.85f);

        private struct StatBarWidgets
        {
            public Image fill;
            public Image preview;
            public Text valueText;
            public Text deltaText;
        }

        private class CareButtonWidgets
        {
            public CareActionType action;
            public Button button;
            public Text label;
            public Image background;
        }

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (_canvas == null)
            {
                BuildRuntimeHud();
            }
            else
            {
                OnHudReady?.Invoke();
            }
        }

        private void Update()
        {
            if (!isActiveAndEnabled) return;
            RefreshHud();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        #endregion

        #region Public API

        public void SetVisible(bool visible)
        {
            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        public void ClearPreview()
        {
            _hoveredAction = null;
            if (_previewHintText != null)
            {
                _previewHintText.text = string.Empty;
            }
        }

        public void ShowActionPreview(CareActionType action)
        {
            _hoveredAction = action;
        }

        public bool IsReady => _canvas != null;

        public RectTransform HeaderRect => _headerImage != null ? _headerImage.rectTransform : _petNameText != null ? _petNameText.rectTransform : null;

        public RectTransform StatBarRect => _statBarRoot;

        public RectTransform GetCareButtonRect(CareActionType action)
        {
            for (int i = 0; i < _careButtons.Count; i++)
            {
                if (_careButtons[i].action == action && _careButtons[i].button != null)
                {
                    return _careButtons[i].button.transform as RectTransform;
                }
            }

            return null;
        }

        public RectTransform GetNavButtonRect(UIWindowId id)
        {
            return _navRects.TryGetValue(id, out RectTransform rect) ? rect : null;
        }

        #endregion

        #region Refresh

        private void RefreshHud()
        {
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            PetStats stats = data != null ? data.petStats : (PetController.Instance != null ? PetController.Instance.Stats : null);
            PetDNA dna = data != null ? data.petDNA : (PetController.Instance != null ? PetController.Instance.DNA : null);

            if (_petNameText != null)
            {
                _petNameText.text = stats != null && !string.IsNullOrEmpty(stats.PetName) ? stats.PetName : "Echo";
            }

            if (_rarityText != null)
            {
                _rarityText.text = dna != null ? dna.Rarity.ToString() : "Common";
            }

            if (_stateText != null)
            {
                PetStateType state = PetController.Instance != null && PetController.Instance.StateMachine != null
                    ? PetController.Instance.StateMachine.CurrentState
                    : PetStateType.Idle;
                _stateText.text = state.ToString();
            }

            if (_coinsText != null)
            {
                int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : (data != null ? data.coins : 0);
                _coinsText.text = Localization.Format("hud.coins", coins.ToString("N0"));
            }

            if (_gemsText != null)
            {
                int gems = EconomyManager.Instance != null ? EconomyManager.Instance.Gems : (data != null ? data.gems : 0);
                _gemsText.text = Localization.Format("hud.gems", gems.ToString("N0"));
            }

            if (TimeManager.Instance != null)
            {
                if (_clockText != null)
                {
                    _clockText.text = $"{TimeManager.Instance.CurrentHour:00}:{TimeManager.Instance.CurrentMinute:00}";
                }

                if (_phaseText != null)
                {
                    _phaseText.text = TimeManager.Instance.CurrentPhase.ToString();
                }
            }

            StatModifiers preview = default;
            bool hasPreview = false;
            if (_hoveredAction.HasValue && CareActionHandler.Instance != null)
            {
                preview = CareActionHandler.Instance.GetActionStatModifiers(_hoveredAction.Value);
                hasPreview = true;
                if (_previewHintText != null)
                {
                    string reason;
                    bool allowed = CareActionHandler.Instance.CanPerformAction(_hoveredAction.Value, out reason);
                    _previewHintText.text = allowed
                        ? $"Preview: {_hoveredAction.Value}"
                        : reason;
                }
            }
            else if (_previewHintText != null)
            {
                _previewHintText.text = string.Empty;
            }

            RefreshStatBar("hunger", Localization.Get("hud.hunger"), stats != null ? stats.Hunger : 0f, hasPreview ? preview.hungerModifier : 0f, false);
            RefreshStatBar("energy", Localization.Get("hud.energy"), stats != null ? stats.Energy : 0f, hasPreview ? preview.energyModifier : 0f, false);
            RefreshStatBar("happiness", Localization.Get("hud.happiness"), stats != null ? stats.Happiness : 0f, hasPreview ? preview.happinessModifier : 0f, false);
            RefreshStatBar("hygiene", Localization.Get("hud.hygiene"), stats != null ? stats.Hygiene : 0f, hasPreview ? preview.hygieneModifier : 0f, false);
            RefreshStatBar("boredom", Localization.Get("hud.boredom"), stats != null ? stats.Boredom : 0f, hasPreview ? preview.boredomModifier : 0f, true);
            RefreshStatBar("health", Localization.Get("hud.health"), stats != null ? stats.Health : 0f, hasPreview ? preview.healthModifier : 0f, false);

            RefreshCareButtons();
            RefreshLocalizedChrome();
        }

        private void RefreshStatBar(string id, string label, float value, float delta, bool invert)
        {
            if (!_statBars.TryGetValue(id, out StatBarWidgets widgets)) return;

            float normalized = Mathf.Clamp01(value / PetStats.MaxStatValue);
            StatThreshold threshold = invert ? PetStats.GetBoredomThreshold(value) : PetStats.GetThreshold(value);
            Color fillColor = ColorForThreshold(threshold);

            if (widgets.fill != null)
            {
                widgets.fill.color = fillColor;
                widgets.fill.rectTransform.anchorMax = new Vector2(normalized, 1f);
            }

            if (widgets.preview != null)
            {
                float previewValue = Mathf.Clamp(value + delta, PetStats.MinStatValue, PetStats.MaxStatValue);
                float previewNorm = Mathf.Clamp01(previewValue / PetStats.MaxStatValue);
                bool showPreview = Mathf.Abs(delta) > 0.01f;
                widgets.preview.enabled = showPreview;
                if (showPreview)
                {
                    float min = Mathf.Min(normalized, previewNorm);
                    float max = Mathf.Max(normalized, previewNorm);
                    widgets.preview.color = delta >= 0f ? PreviewPositive : PreviewNegative;
                    widgets.preview.rectTransform.anchorMin = new Vector2(min, 0f);
                    widgets.preview.rectTransform.anchorMax = new Vector2(max, 1f);
                }
            }

            if (widgets.valueText != null)
            {
                widgets.valueText.text = $"{label}  {value:0}";
            }

            if (widgets.deltaText != null)
            {
                if (Mathf.Abs(delta) > 0.01f)
                {
                    widgets.deltaText.color = delta >= 0f ? PreviewPositive : PreviewNegative;
                    widgets.deltaText.text = delta >= 0f ? $"+{delta:0}" : $"{delta:0}";
                }
                else
                {
                    widgets.deltaText.text = string.Empty;
                }
            }
        }

        private void RefreshCareButtons()
        {
            bool sleeping = PetController.Instance != null &&
                            PetController.Instance.StateMachine != null &&
                            PetController.Instance.StateMachine.IsSleeping;

            for (int i = 0; i < _careButtons.Count; i++)
            {
                CareButtonWidgets widget = _careButtons[i];
                CareActionType action = widget.action;
                if (action == CareActionType.Sleep && sleeping)
                {
                    action = CareActionType.Wake;
                }

                string reason;
                bool allowed = CareActionHandler.Instance == null ||
                               CareActionHandler.Instance.CanPerformAction(action, out reason);

                if (widget.label != null)
                {
                    widget.label.text = CareLabel(action);
                }

                if (widget.background != null)
                {
                    widget.background.color = allowed
                        ? new Color(0.98f, 0.86f, 0.74f)
                        : new Color(0.72f, 0.68f, 0.64f);
                }

                if (widget.button != null)
                {
                    widget.button.interactable = allowed;
                }
            }
        }

        private void RefreshLocalizedChrome()
        {
            float scale = SettingsManager.TextScale;
            if (_petNameText != null) _petNameText.fontSize = Mathf.RoundToInt(28f * scale);
            for (int i = 0; i < _navLabels.Count; i++)
            {
                if (_navLabels[i].text != null)
                {
                    _navLabels[i].text.text = Localization.Get(_navLabels[i].key);
                    _navLabels[i].text.fontSize = Mathf.RoundToInt(16f * scale);
                }
            }

            for (int i = 0; i < _careButtons.Count; i++)
            {
                if (_careButtons[i].label != null)
                {
                    _careButtons[i].label.fontSize = Mathf.RoundToInt(18f * scale);
                }
            }
        }

        #endregion

        #region Runtime HUD Construction

        private void BuildRuntimeHud()
        {
            if (_builtRuntimeHud) return;
            _builtRuntimeHud = true;
            _uiFont = ResolveUiFont();

            GameObject canvasGo = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image rootBg = CreatePanel(canvasGo.transform, "SafeArea", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0f));

            Image headerPanel = CreatePanel(rootBg.transform, "Header", new Vector2(0f, 0.9f), Vector2.one, new Color(1f, 0.95f, 0.9f, 0.92f));
            _headerImage = headerPanel;
            RectTransform header = headerPanel.rectTransform;
            _petNameText = CreateText(header, "PetName", "Echo", 28, TextAnchor.MiddleLeft, new Vector2(0.02f, 0f), new Vector2(0.28f, 1f));
            _rarityText = CreateText(header, "Rarity", "Common", 20, TextAnchor.MiddleLeft, new Vector2(0.28f, 0f), new Vector2(0.42f, 1f));
            _stateText = CreateText(header, "State", "Idle", 20, TextAnchor.MiddleLeft, new Vector2(0.42f, 0f), new Vector2(0.55f, 1f));
            _clockText = CreateText(header, "Clock", "12:00", 22, TextAnchor.MiddleCenter, new Vector2(0.55f, 0f), new Vector2(0.66f, 1f));
            _phaseText = CreateText(header, "Phase", "Day", 20, TextAnchor.MiddleCenter, new Vector2(0.66f, 0f), new Vector2(0.76f, 1f));
            _coinsText = CreateText(header, "Coins", "Coins 0", 20, TextAnchor.MiddleRight, new Vector2(0.76f, 0f), new Vector2(0.88f, 1f));
            _gemsText = CreateText(header, "Gems", "Gems 0", 20, TextAnchor.MiddleRight, new Vector2(0.88f, 0f), new Vector2(0.99f, 1f));

            Image statsPanel = CreatePanel(rootBg.transform, "Stats", new Vector2(0.015f, 0.28f), new Vector2(0.28f, 0.88f), new Color(1f, 0.97f, 0.94f, 0.88f));
            _statBarRoot = statsPanel.rectTransform;
            CreateStatBar("hunger", "Hunger", 0);
            CreateStatBar("energy", "Energy", 1);
            CreateStatBar("happiness", "Happiness", 2);
            CreateStatBar("hygiene", "Hygiene", 3);
            CreateStatBar("boredom", "Boredom", 4);
            CreateStatBar("health", "Health", 5);

            _previewHintText = CreateText(rootBg.transform, "PreviewHint", string.Empty, 18, TextAnchor.MiddleCenter, new Vector2(0.3f, 0.22f), new Vector2(0.7f, 0.27f));

            Image carePanel = CreatePanel(rootBg.transform, "CareBar", new Vector2(0.02f, 0.11f), new Vector2(0.72f, 0.21f), new Color(1f, 0.94f, 0.88f, 0.92f));
            _careBarRoot = carePanel.rectTransform;
            CreateCareButton(CareActionType.Feed, 0);
            CreateCareButton(CareActionType.Clean, 1);
            CreateCareButton(CareActionType.Bath, 2);
            CreateCareButton(CareActionType.Sleep, 3);
            CreateCareButton(CareActionType.Play, 4);
            CreateCareButton(CareActionType.Cure, 5);

            Image navPanel = CreatePanel(rootBg.transform, "NavBar", new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.1f), new Color(0.93f, 0.88f, 0.96f, 0.92f));
            _navBarRoot = navPanel.rectTransform;
            CreateNavButton("hud.nav.inventory", UIWindowId.Inventory, 0);
            CreateNavButton("hud.nav.shop", UIWindowId.Shop, 1);
            CreateNavButton("hud.nav.games", UIWindowId.MinigameHub, 2);
            CreateNavButton("hud.nav.events", UIWindowId.Events, 3);
            CreateNavButton("hud.nav.achieve", UIWindowId.Achievements, 4);
            CreateNavButton("hud.nav.social", UIWindowId.Social, 5);
            CreateNavButton("hud.nav.profile", UIWindowId.Profile, 6);
            CreateNavButton("hud.nav.settings", UIWindowId.Settings, 7);
            OnHudReady?.Invoke();
        }

        private void CreateStatBar(string id, string label, int slot)
        {
            float rowHeight = 1f / 6f;
            float yMax = 1f - slot * rowHeight;
            float yMin = yMax - rowHeight;

            RectTransform row = CreatePanel(_statBarRoot, id, new Vector2(0.04f, yMin + 0.04f), new Vector2(0.96f, yMax - 0.02f), new Color(1f, 1f, 1f, 0.15f)).rectTransform;

            Image track = CreatePanel(row, "Track", new Vector2(0f, 0.15f), new Vector2(0.72f, 0.85f), new Color(0.9f, 0.86f, 0.82f, 1f));
            Image fill = CreatePanel(track.transform, "Fill", Vector2.zero, new Vector2(1f, 1f), HighColor);
            fill.type = Image.Type.Simple;
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);

            Image preview = CreatePanel(track.transform, "Preview", Vector2.zero, new Vector2(0f, 1f), PreviewPositive);
            preview.enabled = false;

            Text value = CreateText(row, "Value", label, 16, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.72f, 1f));
            Text delta = CreateText(row, "Delta", string.Empty, 16, TextAnchor.MiddleRight, new Vector2(0.74f, 0f), Vector2.one);

            _statBars[id] = new StatBarWidgets
            {
                fill = fill,
                preview = preview,
                valueText = value,
                deltaText = delta
            };
        }

        private void CreateCareButton(CareActionType action, int slot)
        {
            float width = 1f / 6f;
            RectTransform rt = CreatePanel(_careBarRoot, action.ToString(), new Vector2(slot * width + 0.01f, 0.1f), new Vector2((slot + 1) * width - 0.01f, 0.9f), new Color(0.98f, 0.86f, 0.74f)).rectTransform;

            Button button = rt.gameObject.AddComponent<Button>();
            Image background = rt.GetComponent<Image>();
            Text label = CreateText(rt, "Label", CareLabel(action), 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            CareActionType captured = action;
            button.onClick.AddListener(() => HandleCareClicked(captured));
            button.colors = SettingsManager.ApplyFocus(button.colors);

            EventTrigger trigger = rt.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerEnter, _ => ShowActionPreview(ResolveSleepAction(captured)));
            AddTrigger(trigger, EventTriggerType.PointerExit, _ =>
            {
                ClearPreview();
                _holdStart = -1f;
            });
            AddTrigger(trigger, EventTriggerType.PointerDown, _ =>
            {
                _holdAction = captured;
                _holdStart = Time.unscaledTime;
            });
            AddTrigger(trigger, EventTriggerType.PointerUp, _ =>
            {
                if (SettingsManager.HoldToAct && _holdStart > 0f && Time.unscaledTime - _holdStart >= 0.35f)
                {
                    ExecuteCare(ResolveSleepAction(_holdAction), skipHoldGate: true);
                }

                _holdStart = -1f;
            });

            _careButtons.Add(new CareButtonWidgets
            {
                action = action,
                button = button,
                label = label,
                background = background
            });
        }

        private void CreateNavButton(string locKey, UIWindowId windowId, int slot)
        {
            float width = 1f / 8f;
            RectTransform rt = CreatePanel(_navBarRoot, locKey, new Vector2(slot * width + 0.008f, 0.12f), new Vector2((slot + 1) * width - 0.008f, 0.88f), new Color(0.85f, 0.78f, 0.94f)).rectTransform;
            Button button = rt.gameObject.AddComponent<Button>();
            button.colors = SettingsManager.ApplyFocus(button.colors);
            Text label = CreateText(rt, "Label", Localization.Get(locKey), 16, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            _navLabels.Add((label, locKey));
            _navRects[windowId] = rt;
            UIWindowId captured = windowId;
            button.onClick.AddListener(() =>
            {
                AudioManager.PlayUiClick();
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.OpenWindow(captured);
                }
            });
        }

        private void HandleCareClicked(CareActionType action)
        {
            if (SettingsManager.HoldToAct)
            {
                return;
            }

            ExecuteCare(ResolveSleepAction(action), skipHoldGate: true);
        }

        private void ExecuteCare(CareActionType action, bool skipHoldGate)
        {
            if (!skipHoldGate && SettingsManager.HoldToAct)
            {
                return;
            }

            if (CareActionHandler.Instance == null)
            {
                UIManager.Instance?.ShowToast("Care system is not ready.");
                return;
            }

            if (TutorialManager.Instance != null && TutorialManager.Instance.IsRunning && !TutorialManager.Instance.AllowsCare(action))
            {
                UIManager.Instance?.ShowToast(Localization.Get("tutorial.blocked"));
                return;
            }

            if (SettingsManager.ConfirmBeforeActions)
            {
                UIManager.Instance?.ShowConfirm(
                    Localization.Get("care.confirm_title"),
                    Localization.Format("care.confirm_body", CareLabel(action)),
                    () => RunCare(action));
                return;
            }

            RunCare(action);
        }

        private static void RunCare(CareActionType action)
        {
            if (CareActionHandler.Instance == null) return;
            CareActionResult result = CareActionHandler.Instance.ExecuteAction(action);
            if (!result.Success)
            {
                UIManager.Instance?.ShowToast(result.Message);
            }
        }

        private static CareActionType ResolveSleepAction(CareActionType action)
        {
            if (action != CareActionType.Sleep) return action;
            bool sleeping = PetController.Instance != null &&
                            PetController.Instance.StateMachine != null &&
                            PetController.Instance.StateMachine.IsSleeping;
            return sleeping ? CareActionType.Wake : CareActionType.Sleep;
        }

        #endregion

        #region UI Helpers

        private Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        private Text CreateText(Transform parent, string name, string content, int size, TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text text = go.GetComponent<Text>();
            text.font = _uiFont;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = new Color(0.28f, 0.2f, 0.16f);
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> callback)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(callback);
            trigger.triggers.Add(entry);
        }

        private static Font ResolveUiFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return font;
        }

        private static Color ColorForThreshold(StatThreshold threshold)
        {
            switch (threshold)
            {
                case StatThreshold.Critical: return CriticalColor;
                case StatThreshold.Low: return LowColor;
                case StatThreshold.High: return HighColor;
                default: return NormalColor;
            }
        }

        private static string CareLabel(CareActionType action)
        {
            switch (action)
            {
                case CareActionType.Feed: return Localization.Get("hud.feed");
                case CareActionType.Clean: return Localization.Get("hud.clean");
                case CareActionType.Bath: return Localization.Get("hud.bath");
                case CareActionType.Sleep: return Localization.Get("hud.sleep");
                case CareActionType.Wake: return Localization.Get("hud.wake");
                case CareActionType.Play: return Localization.Get("hud.play");
                case CareActionType.Cure: return Localization.Get("hud.cure");
                default: return action.ToString();
            }
        }

        #endregion
    }
}
