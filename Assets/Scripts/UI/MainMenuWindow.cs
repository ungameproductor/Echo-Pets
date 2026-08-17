using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Settings;

namespace EchoPets.UI
{
    /// <summary>
    /// Boot title: new game, load save, quit.
    /// </summary>
    public class MainMenuWindow : OverlayWindowView
    {
        private Button _newGameButton;
        private Button _loadButton;
        private Button _quitButton;
        private Text _tagline;
        private Text _statusText;
        private GameObject _confirmRoot;
        private Text _confirmTitle;
        private Text _confirmBody;
        private Text _confirmYes;
        private Text _confirmNo;

        private void Awake()
        {
            BuildShell(UIWindowId.MainMenu, Localization.Get("window.MainMenu"), new Vector2(0.30f, 0.16f), new Vector2(0.70f, 0.84f), false);

            _tagline = UITheme.Label(ContentRoot, "Tagline", Localization.Get("menu.tagline"), 20, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.92f), UITheme.InkMuted);

            _newGameButton = UITheme.ButtonAt(ContentRoot, "NewGame", Localization.Get("menu.new_game"), new Vector2(0.18f, 0.58f), new Vector2(0.82f, 0.74f), UITheme.ButtonGood, 24);
            _newGameButton.onClick.AddListener(HandleNewGame);

            _loadButton = UITheme.ButtonAt(ContentRoot, "Load", Localization.Get("menu.continue"), new Vector2(0.18f, 0.38f), new Vector2(0.82f, 0.54f), UITheme.Button, 24);
            _loadButton.onClick.AddListener(HandleLoad);

            _quitButton = UITheme.ButtonAt(ContentRoot, "Quit", Localization.Get("menu.quit"), new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.34f), UITheme.ButtonDanger, 22);
            _quitButton.onClick.AddListener(() => GameManager.Instance?.QuitGame());

            _statusText = UITheme.Label(ContentRoot, "Status", string.Empty, 16, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.16f), UITheme.InkMuted);

            BuildConfirm();
        }

        public override void Refresh()
        {
            base.Refresh();
            SetButtonText(_newGameButton, Localization.Get("menu.new_game"));
            SetButtonText(_loadButton, Localization.Get("menu.continue"));
            SetButtonText(_quitButton, Localization.Get("menu.quit"));
            if (_tagline != null) _tagline.text = Localization.Get("menu.tagline");
            if (_confirmTitle != null) _confirmTitle.text = Localization.Get("menu.overwrite_title");
            if (_confirmBody != null) _confirmBody.text = Localization.Get("menu.overwrite_body");
            if (_confirmYes != null) _confirmYes.text = Localization.Get("menu.overwrite");
            if (_confirmNo != null) _confirmNo.text = Localization.Get("ui.cancel");

            bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
            if (_loadButton != null)
            {
                _loadButton.interactable = hasSave;
            }

            if (_statusText != null)
            {
                _statusText.text = Localization.Get(hasSave ? "menu.save_ready" : "menu.no_save");
            }

            if (_confirmRoot != null)
            {
                _confirmRoot.SetActive(false);
            }
        }

        private void HandleNewGame()
        {
            bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
            if (hasSave)
            {
                if (_confirmRoot != null)
                {
                    _confirmRoot.SetActive(true);
                }
                return;
            }

            OpenEggCarousel();
        }

        private void HandleLoad()
        {
            if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveFile())
            {
                UIManager.Instance?.ShowToast(Localization.Get("menu.no_save"));
                return;
            }

            GameManager.Instance?.LoadExistingGame();
        }

        private void OpenEggCarousel()
        {
            if (_confirmRoot != null)
            {
                _confirmRoot.SetActive(false);
            }

            EggCarouselWindow.HatchAsSuccessor = false;
            UIManager.Instance?.OpenWindow(UIWindowId.EggCarousel);
        }

        private void BuildConfirm()
        {
            Image dim = UITheme.Panel(ContentRoot, "Confirm", Vector2.zero, Vector2.one, new Color(0.12f, 0.08f, 0.06f, 0.72f));
            _confirmRoot = dim.gameObject;
            Image card = UITheme.Panel(dim.transform, "Box", new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.78f), UITheme.Cream);
            _confirmTitle = UITheme.Label(card.transform, "Title", Localization.Get("menu.overwrite_title"), 24, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.92f));
            _confirmBody = UITheme.Label(card.transform, "Body", Localization.Get("menu.overwrite_body"), 18, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.62f), UITheme.InkMuted);

            Button yes = UITheme.ButtonAt(card.transform, "Yes", Localization.Get("menu.overwrite"), new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.32f), UITheme.ButtonDanger, 18);
            _confirmYes = yes.GetComponentInChildren<Text>();
            yes.onClick.AddListener(OpenEggCarousel);
            Button no = UITheme.ButtonAt(card.transform, "No", Localization.Get("ui.cancel"), new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.32f), UITheme.ButtonAlt, 18);
            _confirmNo = no.GetComponentInChildren<Text>();
            no.onClick.AddListener(() => _confirmRoot.SetActive(false));
            _confirmRoot.SetActive(false);
        }

        private static void SetButtonText(Button button, string text)
        {
            if (button == null) return;
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) label.text = text;
        }
    }
}
