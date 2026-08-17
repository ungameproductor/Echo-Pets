using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Events;
using EchoPets.Pet;

namespace EchoPets.UI
{
    /// <summary>
    /// Root UI facade: canvas/HUD lifecycle, toast queue, and window stack for Step 15 screens.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private static UIManager _instance;

        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<UIManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [SerializeField] private HUDController _hud;
        [SerializeField] private float _toastDurationSeconds = 2.4f;

        private readonly Dictionary<UIWindowId, WindowView> _windows = new Dictionary<UIWindowId, WindowView>();
        private readonly Stack<UIWindowId> _openStack = new Stack<UIWindowId>();
        private readonly Queue<string> _toastQueue = new Queue<string>();

        private Text _toastText;
        private CanvasGroup _toastGroup;
        private float _toastTimer;
        private string _activeToast;

        #region Events

        /// <summary> Fired when a window opens (id). </summary>
        public static event Action<UIWindowId> OnWindowOpened;

        /// <summary> Fired when a window closes (id). </summary>
        public static event Action<UIWindowId> OnWindowClosed;

        /// <summary> Fired when a toast is shown (message). </summary>
        public static event Action<string> OnToastShown;

        #endregion

        #region Properties

        public HUDController HUD => _hud;
        public UIWindowId TopWindow => _openStack.Count > 0 ? _openStack.Peek() : UIWindowId.None;
        public bool IsHudVisible => _hud != null && _hud.gameObject.activeInHierarchy;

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
            EnsureEventSystem();

            if (_hud == null)
            {
                _hud = GetComponent<HUDController>();
                if (_hud == null)
                {
                    _hud = gameObject.AddComponent<HUDController>();
                }
            }

            BuildToastOverlay();
            BuildWindows();
        }

        private void OnEnable()
        {
            GameManager.OnGameStateChanged += HandleGameStateChanged;
            GameManager.OnGameStarted += HandleGameStarted;
            CareActionHandler.OnCareActionFailed += HandleCareFailed;
            CareActionHandler.OnCareActionExecuted += HandleCareExecuted;
            PetController.OnAnyPetDied += HandlePetDied;
            AchievementManager.OnAchievementUnlocked += HandleAchievementUnlocked;
            DailyRewardManager.OnRewardClaimed += HandleDailyRewardClaimed;
        }

        private void OnDisable()
        {
            GameManager.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.OnGameStarted -= HandleGameStarted;
            CareActionHandler.OnCareActionFailed -= HandleCareFailed;
            CareActionHandler.OnCareActionExecuted -= HandleCareExecuted;
            PetController.OnAnyPetDied -= HandlePetDied;
            AchievementManager.OnAchievementUnlocked -= HandleAchievementUnlocked;
            DailyRewardManager.OnRewardClaimed -= HandleDailyRewardClaimed;
        }

        private void Start()
        {
            bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;
            SetHudVisible(playing);
            if (!playing && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu)
            {
                OpenWindow(UIWindowId.MainMenu);
            }
        }

        private void Update()
        {
            UpdateToast(Time.unscaledDeltaTime);
            HandleEscape();
        }

        #endregion

        #region HUD

        public void SetHudVisible(bool visible)
        {
            if (_hud != null)
            {
                _hud.SetVisible(visible);
            }
        }

        #endregion

        #region Windows

        public void RegisterWindow(WindowView view)
        {
            if (view == null || view.WindowId == UIWindowId.None) return;
            _windows[view.WindowId] = view;
            view.Close();
        }

        public void UnregisterWindow(UIWindowId id)
        {
            _windows.Remove(id);
        }

        public bool IsWindowOpen(UIWindowId id)
        {
            return _openStack.Contains(id);
        }

        /// <summary>
        /// Opens a registered overlay window.
        /// </summary>
        public bool OpenWindow(UIWindowId id)
        {
            if (id == UIWindowId.None) return false;

            if (!_windows.TryGetValue(id, out WindowView view) || view == null)
            {
                ShowToast($"{id} opens in the next UI pass.");
                OnWindowOpened?.Invoke(id);
                return false;
            }

            if (IsWindowOpen(id))
            {
                if (TopWindow == id)
                {
                    view.Refresh();
                    return true;
                }

                CloseWindow(id);
            }

            view.Open();
            view.Refresh();
            _openStack.Push(id);
            OnWindowOpened?.Invoke(id);
            return true;
        }

        public void CloseTopWindow()
        {
            if (_openStack.Count == 0) return;
            CloseWindow(_openStack.Peek());
        }

        public void CloseWindow(UIWindowId id)
        {
            if (_windows.TryGetValue(id, out WindowView view) && view != null)
            {
                view.Close();
            }

            if (_openStack.Count > 0 && _openStack.Peek() == id)
            {
                _openStack.Pop();
            }
            else if (_openStack.Count > 0)
            {
                Stack<UIWindowId> leftover = new Stack<UIWindowId>();
                while (_openStack.Count > 0)
                {
                    UIWindowId current = _openStack.Pop();
                    if (current != id)
                    {
                        leftover.Push(current);
                    }
                }

                while (leftover.Count > 0)
                {
                    _openStack.Push(leftover.Pop());
                }
            }

            OnWindowClosed?.Invoke(id);
        }

        public void CloseAllWindows()
        {
            while (_openStack.Count > 0)
            {
                CloseWindow(_openStack.Peek());
            }
        }

        #endregion

        #region Toasts

        public void ShowToast(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            _toastQueue.Enqueue(message);
            if (string.IsNullOrEmpty(_activeToast))
            {
                ShowNextToast();
            }
        }

        private void ShowNextToast()
        {
            if (_toastQueue.Count == 0)
            {
                _activeToast = null;
                if (_toastGroup != null)
                {
                    _toastGroup.alpha = 0f;
                }
                return;
            }

            _activeToast = _toastQueue.Dequeue();
            _toastTimer = _toastDurationSeconds;
            if (_toastText != null)
            {
                _toastText.text = _activeToast;
            }

            if (_toastGroup != null)
            {
                _toastGroup.alpha = 1f;
            }

            OnToastShown?.Invoke(_activeToast);
        }

        private void UpdateToast(float deltaTime)
        {
            if (string.IsNullOrEmpty(_activeToast)) return;

            _toastTimer -= deltaTime;
            if (_toastGroup != null && _toastTimer < 0.4f)
            {
                _toastGroup.alpha = Mathf.Clamp01(_toastTimer / 0.4f);
            }

            if (_toastTimer <= 0f)
            {
                ShowNextToast();
            }
        }

        #endregion

        #region Event Handlers

        private void HandleGameStateChanged(GameState previous, GameState next)
        {
            switch (next)
            {
                case GameState.Playing:
                    CloseWindow(UIWindowId.MainMenu);
                    CloseWindow(UIWindowId.EggCarousel);
                    CloseWindow(UIWindowId.Goodbye);
                    SetHudVisible(true);
                    break;
                case GameState.MainMenu:
                    SetHudVisible(false);
                    CloseAllWindows();
                    OpenWindow(UIWindowId.MainMenu);
                    break;
                case GameState.GameOver:
                    SetHudVisible(false);
                    OpenWindow(UIWindowId.Goodbye);
                    break;
                default:
                    SetHudVisible(false);
                    break;
            }
        }

        private void HandleGameStarted()
        {
            SetHudVisible(true);
        }

        private void HandleCareFailed(CareActionType action, string reason)
        {
            ShowToast(reason);
        }

        private void HandleCareExecuted(CareActionType action, CareActionResult result)
        {
            if (result.Success && !string.IsNullOrEmpty(result.Message))
            {
                ShowToast(result.Message);
            }
        }

        private void HandlePetDied()
        {
            GameManager.Instance?.HandlePetPassed();
        }

        private void HandleAchievementUnlocked(AchievementDefinition definition)
        {
            if (definition != null)
            {
                ShowToast($"Achievement: {definition.displayName}");
            }
        }

        private void HandleDailyRewardClaimed(DailyRewardData reward, int day)
        {
            string desc = reward != null ? reward.description : "Reward";
            ShowToast($"Day {day}: {desc}");
        }

        private void HandleEscape()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            UIWindowId top = TopWindow;
            if (top == UIWindowId.None || top == UIWindowId.MainMenu || top == UIWindowId.Goodbye)
            {
                return;
            }

            CloseTopWindow();
        }

        #endregion

        #region Setup

        private void BuildWindows()
        {
            CreateWindow<MainMenuWindow>("MainMenuWindow");
            CreateWindow<EggCarouselWindow>("EggCarouselWindow");
            CreateWindow<InventoryWindow>("InventoryWindow");
            CreateWindow<ShopWindow>("ShopWindow");
            CreateWindow<MinigameHubWindow>("MinigameHubWindow");
            CreateWindow<EventsWindow>("EventsWindow");
            CreateWindow<AchievementsWindow>("AchievementsWindow");
            CreateWindow<ProfileWindow>("ProfileWindow");
            CreateWindow<SocialWindow>("SocialWindow");
            CreateWindow<SettingsWindow>("SettingsWindow");
            CreateWindow<GoodbyeWindow>("GoodbyeWindow");
        }

        private void CreateWindow<T>(string name) where T : OverlayWindowView
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            T view = go.AddComponent<T>();
            RegisterWindow(view);
        }

        private void BuildToastOverlay()
        {
            GameObject toastGo = new GameObject("Toast", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            toastGo.transform.SetParent(transform, false);
            Canvas canvas = toastGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = toastGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _toastGroup = toastGo.GetComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;

            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(toastGo.transform, false);
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.25f, 0.82f);
            panelRt.anchorMax = new Vector2(0.75f, 0.9f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.28f, 0.2f, 0.16f, 0.88f);

            GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(panel.transform, false);
            RectTransform textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(16f, 4f);
            textRt.offsetMax = new Vector2(-16f, -4f);
            _toastText = textGo.GetComponent<Text>();
            _toastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            _toastText.fontSize = 22;
            _toastText.alignment = TextAnchor.MiddleCenter;
            _toastText.color = Color.white;
            _toastText.raycastTarget = false;
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
            DontDestroyOnLoad(eventSystem);
        }

        #endregion
    }
}
