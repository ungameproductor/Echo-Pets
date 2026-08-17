using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;

namespace EchoPets.UI
{
    /// <summary>
    /// Boot title: new game, load save, quit.
    /// </summary>
    public class MainMenuWindow : OverlayWindowView
    {
        private Button _loadButton;
        private Text _statusText;
        private GameObject _confirmRoot;

        private void Awake()
        {
            BuildShell(UIWindowId.MainMenu, "Echo Pets", new Vector2(0.30f, 0.16f), new Vector2(0.70f, 0.84f), false);

            UITheme.Label(ContentRoot, "Tagline", "A cozy pet to care for, even when you're away.", 20, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.92f), UITheme.InkMuted);

            Button newGame = UITheme.ButtonAt(ContentRoot, "NewGame", "New Game", new Vector2(0.18f, 0.58f), new Vector2(0.82f, 0.74f), UITheme.ButtonGood, 24);
            newGame.onClick.AddListener(HandleNewGame);

            _loadButton = UITheme.ButtonAt(ContentRoot, "Load", "Continue", new Vector2(0.18f, 0.38f), new Vector2(0.82f, 0.54f), UITheme.Button, 24);
            _loadButton.onClick.AddListener(HandleLoad);

            Button quit = UITheme.ButtonAt(ContentRoot, "Quit", "Quit", new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.34f), UITheme.ButtonDanger, 22);
            quit.onClick.AddListener(() => GameManager.Instance?.QuitGame());

            _statusText = UITheme.Label(ContentRoot, "Status", string.Empty, 16, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.16f), UITheme.InkMuted);

            BuildConfirm();
        }

        public override void Refresh()
        {
            bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
            if (_loadButton != null)
            {
                _loadButton.interactable = hasSave;
            }

            if (_statusText != null)
            {
                _statusText.text = hasSave ? "A save is waiting for you." : "No save yet — start a new game.";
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
                UIManager.Instance?.ShowToast("No save file found.");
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
            UITheme.Label(card.transform, "Title", "Start over?", 24, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.92f));
            UITheme.Label(card.transform, "Body", "This replaces your current save with a new egg.", 18, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.62f), UITheme.InkMuted);

            Button yes = UITheme.ButtonAt(card.transform, "Yes", "Overwrite", new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.32f), UITheme.ButtonDanger, 18);
            yes.onClick.AddListener(OpenEggCarousel);
            Button no = UITheme.ButtonAt(card.transform, "No", "Cancel", new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.32f), UITheme.ButtonAlt, 18);
            no.onClick.AddListener(() => _confirmRoot.SetActive(false));
            _confirmRoot.SetActive(false);
        }
    }
}
