using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Pet;

namespace EchoPets.UI
{
    /// <summary>
    /// Farewell overlay after a pet dies, then a new egg while keeping bag and wallet.
    /// </summary>
    public class GoodbyeWindow : OverlayWindowView
    {
        private Text _bodyText;

        private void Awake()
        {
            BuildShell(UIWindowId.Goodbye, "Goodbye", new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.82f), false);
            _bodyText = UITheme.Label(ContentRoot, "Body", string.Empty, 20, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.86f));
            Button hatch = UITheme.ButtonAt(ContentRoot, "Hatch", "Hatch a new egg", new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.34f), UITheme.ButtonGood, 22);
            hatch.onClick.AddListener(OpenSuccessorEgg);
            Button menu = UITheme.ButtonAt(ContentRoot, "Menu", "Main Menu", new Vector2(0.18f, 0.04f), new Vector2(0.82f, 0.14f), UITheme.ButtonAlt, 18);
            menu.onClick.AddListener(() => GameManager.Instance?.ChangeState(GameState.MainMenu));
        }

        public override void Refresh()
        {
            base.Refresh();
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            string name = data != null && data.petStats != null ? data.petStats.PetName : "your friend";
            int generation = data != null && data.petStats != null ? data.petStats.Generation : 1;
            _bodyText.text = $"{name} has gone to rest.\nGeneration {generation} stays in your memories.\n\nYour items and coins remain. Choose a new egg when you are ready.";
        }

        private static void OpenSuccessorEgg()
        {
            EggCarouselWindow.HatchAsSuccessor = true;
            UIManager.Instance?.OpenWindow(UIWindowId.EggCarousel);
        }
    }
}
