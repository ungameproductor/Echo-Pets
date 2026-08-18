using System;
using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Pet;
using EchoPets.Settings;
using EchoPets.UI;

namespace EchoPets.Tutorial
{
    /// <summary>
    /// First-session spotlight coach: HUD, Feed, Inventory, Shop. Progress is saved.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        private static TutorialManager _instance;

        public static TutorialManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<TutorialManager>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        public static event Action<TutorialStep> OnTutorialStepChanged;
        public static event Action OnTutorialCompleted;

        private Canvas _canvas;
        private RectTransform _overlayRoot;
        private Image _dimTop;
        private Image _dimBottom;
        private Image _dimLeft;
        private Image _dimRight;
        private Image _frame;
        private RectTransform _coach;
        private Text _title;
        private Text _body;
        private Text _nextLabel;
        private Text _skipLabel;
        private Button _nextButton;

        private TutorialStep _step = TutorialStep.Welcome;
        private Rect _holeScreen;
        private bool _running;

        public bool IsRunning => _running;
        public TutorialStep CurrentStep => _step;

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
            BuildOverlay();
            HideOverlay();
        }

        private void OnEnable()
        {
            GameManager.OnGameStarted += HandleGameStarted;
            GameManager.OnGameStateChanged += HandleGameStateChanged;
            GameManager.OnNewGameStarted += HandleNewGame;
            CareActionHandler.OnCareActionExecuted += HandleCare;
            UIManager.OnWindowOpened += HandleWindowOpened;
            SettingsManager.OnLanguageChanged += RefreshCopy;
            HUDController.OnHudReady += HandleHudReady;
        }

        private void OnDisable()
        {
            GameManager.OnGameStarted -= HandleGameStarted;
            GameManager.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.OnNewGameStarted -= HandleNewGame;
            CareActionHandler.OnCareActionExecuted -= HandleCare;
            UIManager.OnWindowOpened -= HandleWindowOpened;
            SettingsManager.OnLanguageChanged -= RefreshCopy;
            HUDController.OnHudReady -= HandleHudReady;
        }

        private void LateUpdate()
        {
            if (_running)
            {
                LayoutHole(GetTarget(), instant: SettingsManager.ReduceMotion);
            }
        }

        #endregion

        #region Public API

        public bool AllowsCare(CareActionType action)
        {
            if (!_running) return true;
            if (_step == TutorialStep.Feed)
            {
                return action == CareActionType.Feed;
            }

            return _step == TutorialStep.InventoryWindow || _step == TutorialStep.ShopWindow;
        }

        public bool AllowsWindow(UIWindowId id)
        {
            if (!_running) return true;
            if (_step == TutorialStep.Inventory) return id == UIWindowId.Inventory;
            if (_step == TutorialStep.Shop) return id == UIWindowId.Shop;
            if (_step == TutorialStep.InventoryWindow) return id == UIWindowId.Inventory;
            if (_step == TutorialStep.ShopWindow) return id == UIWindowId.Shop;
            return false;
        }

        public void Replay()
        {
            SaveData data = GetSave();
            if (data != null)
            {
                data.isTutorialCompleted = false;
                data.currentTutorialStep = (int)TutorialStep.Welcome;
            }

            UIManager.Instance?.CloseAllWindows();
            Begin(TutorialStep.Welcome);
        }

        #endregion

        #region Flow

        private void HandleNewGame()
        {
            SaveData data = GetSave();
            if (data == null) return;
            data.isTutorialCompleted = false;
            data.currentTutorialStep = (int)TutorialStep.Welcome;
        }

        private void HandleGameStarted()
        {
            TryBeginFromSave();
        }

        private void HandleHudReady()
        {
            if (_running)
            {
                ShowStep(_step);
            }
            else
            {
                TryBeginFromSave();
            }
        }

        private void HandleGameStateChanged(GameState previous, GameState next)
        {
            if (next == GameState.MainMenu || next == GameState.GameOver)
            {
                HideOverlay();
                _running = false;
                return;
            }

            if (!_running) return;

            if (next == GameState.Playing)
            {
                ShowStep(_step);
            }
            else
            {
                HideOverlay();
            }
        }

        private void TryBeginFromSave()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            SaveData data = GetSave();
            if (data == null || data.isTutorialCompleted) return;
            TutorialStep step = (TutorialStep)Mathf.Clamp(data.currentTutorialStep, 0, (int)TutorialStep.Complete);
            if (step >= TutorialStep.Complete)
            {
                Complete();
                return;
            }

            Begin(step);
        }

        private void Begin(TutorialStep step)
        {
            _running = true;
            UIManager.Instance?.SetHudVisible(true);
            ShowStep(step);
        }

        private void ShowStep(TutorialStep step)
        {
            _step = step;
            PersistStep();
            if (_overlayRoot != null)
            {
                _overlayRoot.gameObject.SetActive(true);
            }

            RefreshCopy();
            LayoutHole(GetTarget(), instant: true);
            OnTutorialStepChanged?.Invoke(_step);
        }

        private void Advance()
        {
            if (_step >= TutorialStep.Complete)
            {
                Complete();
                return;
            }

            TutorialStep next = _step + 1;
            if (next >= TutorialStep.Complete)
            {
                Complete();
                return;
            }

            if (_step == TutorialStep.InventoryWindow && UIManager.Instance != null)
            {
                UIManager.Instance.CloseWindow(UIWindowId.Inventory);
            }

            if (_step == TutorialStep.ShopWindow && UIManager.Instance != null)
            {
                UIManager.Instance.CloseWindow(UIWindowId.Shop);
            }

            ShowStep(next);
        }

        private void Complete()
        {
            SaveData data = GetSave();
            if (data != null)
            {
                data.isTutorialCompleted = true;
                data.currentTutorialStep = (int)TutorialStep.Complete;
            }

            _running = false;
            HideOverlay();
            GameManager.Instance?.SaveCurrentSession();
            UIManager.Instance?.ShowToast(Localization.Get("tutorial.complete.toast"));
            OnTutorialCompleted?.Invoke();
        }

        private void HandleCare(CareActionType action, CareActionResult result)
        {
            if (!_running || _step != TutorialStep.Feed || !result.Success) return;
            if (action == CareActionType.Feed)
            {
                Advance();
            }
        }

        private void HandleWindowOpened(UIWindowId id)
        {
            if (!_running) return;
            if (_step == TutorialStep.Inventory && id == UIWindowId.Inventory)
            {
                ShowStep(TutorialStep.InventoryWindow);
            }
            else if (_step == TutorialStep.Shop && id == UIWindowId.Shop)
            {
                ShowStep(TutorialStep.ShopWindow);
            }
        }

        #endregion

        #region Overlay

        private void BuildOverlay()
        {
            GameObject canvasGo = new GameObject("TutorialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 180;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _overlayRoot = canvasGo.GetComponent<RectTransform>();

            _dimTop = CreateDim("DimTop");
            _dimBottom = CreateDim("DimBottom");
            _dimLeft = CreateDim("DimLeft");
            _dimRight = CreateDim("DimRight");
            _frame = UITheme.Panel(_overlayRoot, "Frame", Vector2.zero, Vector2.one, new Color(1f, 0.92f, 0.55f, 0.0f));
            _frame.raycastTarget = false;
            Outline outline = _frame.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.92f, 0.55f, 0.95f);
            outline.effectDistance = new Vector2(6f, 6f);

            Image coach = UITheme.Panel(_overlayRoot, "Coach", new Vector2(0.28f, 0.62f), new Vector2(0.72f, 0.92f), UITheme.Card);
            _coach = coach.rectTransform;
            _title = UITheme.Label(_coach, "Title", string.Empty, 26, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.95f));
            _body = UITheme.Label(_coach, "Body", string.Empty, 18, TextAnchor.UpperLeft, new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.72f), UITheme.InkMuted);

            _nextButton = UITheme.ButtonAt(_coach, "Next", Localization.Get("tutorial.next"), new Vector2(0.52f, 0.06f), new Vector2(0.95f, 0.24f), UITheme.ButtonGood, 18);
            _nextLabel = _nextButton.GetComponentInChildren<Text>();
            _nextButton.onClick.AddListener(HandleNextClicked);

            Button skip = UITheme.ButtonAt(_coach, "Skip", Localization.Get("tutorial.skip"), new Vector2(0.05f, 0.06f), new Vector2(0.48f, 0.24f), UITheme.ButtonAlt, 18);
            _skipLabel = skip.GetComponentInChildren<Text>();
            skip.onClick.AddListener(Complete);
        }

        private Image CreateDim(string name)
        {
            Image image = UITheme.Panel(_overlayRoot, name, Vector2.zero, Vector2.one, new Color(0.08f, 0.05f, 0.04f, 0.72f));
            image.raycastTarget = true;
            return image;
        }

        private void HideOverlay()
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.gameObject.SetActive(false);
            }
        }

        private void RefreshCopy()
        {
            if (_title == null) return;
            GetCopy(_step, out string titleKey, out string bodyKey, out bool waitForAction);
            _title.text = Localization.Get(titleKey);
            _body.text = Localization.Get(bodyKey);
            if (_nextLabel != null)
            {
                _nextLabel.text = _step >= TutorialStep.ShopWindow
                    ? Localization.Get("tutorial.done")
                    : Localization.Get("tutorial.next");
            }

            if (_skipLabel != null)
            {
                _skipLabel.text = Localization.Get("tutorial.skip");
            }

            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(!waitForAction);
            }

            _title.fontSize = Mathf.RoundToInt(26f * SettingsManager.TextScale);
            _body.fontSize = Mathf.RoundToInt(18f * SettingsManager.TextScale);
        }

        private void HandleNextClicked()
        {
            if (RequiresAction(_step)) return;
            Advance();
        }

        private void LayoutHole(RectTransform target, bool instant)
        {
            Rect hole = target != null ? ScreenRectOf(target) : FallbackHole();
            hole.xMin -= 10f;
            hole.yMin -= 10f;
            hole.xMax += 10f;
            hole.yMax += 10f;
            hole.xMin = Mathf.Clamp(hole.xMin, 8f, Screen.width - 16f);
            hole.yMin = Mathf.Clamp(hole.yMin, 8f, Screen.height - 16f);
            hole.xMax = Mathf.Clamp(hole.xMax, hole.xMin + 24f, Screen.width - 8f);
            hole.yMax = Mathf.Clamp(hole.yMax, hole.yMin + 24f, Screen.height - 8f);

            float t = instant || SettingsManager.ReduceMotion ? 1f : 12f * Time.unscaledDeltaTime;
            _holeScreen.xMin = Mathf.Lerp(_holeScreen.xMin == 0f ? hole.xMin : _holeScreen.xMin, hole.xMin, t);
            _holeScreen.yMin = Mathf.Lerp(_holeScreen.yMin == 0f ? hole.yMin : _holeScreen.yMin, hole.yMin, t);
            _holeScreen.xMax = Mathf.Lerp(_holeScreen.xMax == 0f ? hole.xMax : _holeScreen.xMax, hole.xMax, t);
            _holeScreen.yMax = Mathf.Lerp(_holeScreen.yMax == 0f ? hole.yMax : _holeScreen.yMax, hole.yMax, t);
            if (instant) _holeScreen = hole;

            PlaceDim(_dimTop.rectTransform, 0f, _holeScreen.yMax, Screen.width, Screen.height);
            PlaceDim(_dimBottom.rectTransform, 0f, 0f, Screen.width, _holeScreen.yMin);
            PlaceDim(_dimLeft.rectTransform, 0f, _holeScreen.yMin, _holeScreen.xMin, _holeScreen.yMax);
            PlaceDim(_dimRight.rectTransform, _holeScreen.xMax, _holeScreen.yMin, Screen.width, _holeScreen.yMax);
            PlaceDim(_frame.rectTransform, _holeScreen.xMin, _holeScreen.yMin, _holeScreen.xMax, _holeScreen.yMax);

            PlaceCoach(_holeScreen.center.y < Screen.height * 0.45f);
        }

        private void PlaceCoach(bool targetIsLow)
        {
            if (_coach == null) return;
            bool inspectWindow = _step == TutorialStep.InventoryWindow || _step == TutorialStep.ShopWindow;
            float yMin = inspectWindow ? 0.02f : (targetIsLow ? 0.58f : 0.08f);
            float yMax = inspectWindow ? 0.22f : (targetIsLow ? 0.92f : 0.42f);
            _coach.anchorMin = new Vector2(0.22f, yMin);
            _coach.anchorMax = new Vector2(0.78f, yMax);
            _coach.offsetMin = Vector2.zero;
            _coach.offsetMax = Vector2.zero;
        }

        private void PlaceDim(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            if (rt == null || _overlayRoot == null) return;
            Vector2 min = ScreenToOverlay(new Vector2(xMin, yMin));
            Vector2 max = ScreenToOverlay(new Vector2(xMax, yMax));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = min;
            rt.sizeDelta = new Vector2(Mathf.Max(0f, max.x - min.x), Mathf.Max(0f, max.y - min.y));
        }

        private Vector2 ScreenToOverlay(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlayRoot, screen, null, out Vector2 local);
            return local - _overlayRoot.rect.min;
        }

        private static Rect ScreenRectOf(RectTransform target)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float xMin = Mathf.Min(corners[0].x, corners[2].x);
            float xMax = Mathf.Max(corners[0].x, corners[2].x);
            float yMin = Mathf.Min(corners[0].y, corners[2].y);
            float yMax = Mathf.Max(corners[0].y, corners[2].y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Rect FallbackHole()
        {
            return new Rect(Screen.width * 0.35f, Screen.height * 0.4f, Screen.width * 0.3f, Screen.height * 0.2f);
        }

        private RectTransform GetTarget()
        {
            HUDController hud = HUDController.Instance;
            switch (_step)
            {
                case TutorialStep.Welcome:
                    return hud != null ? hud.HeaderRect : null;
                case TutorialStep.Stats:
                    return hud != null ? hud.StatBarRect : null;
                case TutorialStep.Feed:
                    return hud != null ? hud.GetCareButtonRect(CareActionType.Feed) : null;
                case TutorialStep.Inventory:
                    return hud != null ? hud.GetNavButtonRect(UIWindowId.Inventory) : null;
                case TutorialStep.InventoryWindow:
                    return CardOf(UIWindowId.Inventory);
                case TutorialStep.Shop:
                    return hud != null ? hud.GetNavButtonRect(UIWindowId.Shop) : null;
                case TutorialStep.ShopWindow:
                    return CardOf(UIWindowId.Shop);
                default:
                    return hud != null ? hud.HeaderRect : null;
            }
        }

        private static RectTransform CardOf(UIWindowId id)
        {
            OverlayWindowView view = UIManager.Instance != null ? UIManager.Instance.GetOverlay(id) : null;
            return view != null ? view.CardRect : null;
        }

        #endregion

        #region Copy & Save

        private static bool RequiresAction(TutorialStep step)
        {
            return step == TutorialStep.Feed || step == TutorialStep.Inventory || step == TutorialStep.Shop;
        }

        private static void GetCopy(TutorialStep step, out string titleKey, out string bodyKey, out bool waitForAction)
        {
            waitForAction = RequiresAction(step);
            switch (step)
            {
                case TutorialStep.Welcome:
                    titleKey = "tutorial.welcome.title";
                    bodyKey = "tutorial.welcome.body";
                    break;
                case TutorialStep.Stats:
                    titleKey = "tutorial.stats.title";
                    bodyKey = "tutorial.stats.body";
                    break;
                case TutorialStep.Feed:
                    titleKey = "tutorial.feed.title";
                    bodyKey = "tutorial.feed.body";
                    break;
                case TutorialStep.Inventory:
                    titleKey = "tutorial.inventory.title";
                    bodyKey = "tutorial.inventory.body";
                    break;
                case TutorialStep.InventoryWindow:
                    titleKey = "tutorial.inventory.window.title";
                    bodyKey = "tutorial.inventory.window.body";
                    break;
                case TutorialStep.Shop:
                    titleKey = "tutorial.shop.title";
                    bodyKey = "tutorial.shop.body";
                    break;
                case TutorialStep.ShopWindow:
                    titleKey = "tutorial.shop.window.title";
                    bodyKey = "tutorial.shop.window.body";
                    break;
                default:
                    titleKey = "tutorial.complete.title";
                    bodyKey = "tutorial.complete.body";
                    waitForAction = false;
                    break;
            }
        }

        private void PersistStep()
        {
            SaveData data = GetSave();
            if (data == null) return;
            data.currentTutorialStep = (int)_step;
            data.isTutorialCompleted = false;
            GameManager.Instance?.SaveCurrentSession();
        }

        private static SaveData GetSave()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
        }

        #endregion
    }
}
