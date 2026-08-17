using UnityEngine;
using UnityEngine.UI;
using EchoPets.Minigames;

namespace EchoPets.UI
{
    /// <summary>
    /// Play hub: three games, difficulty 1-5, high scores, start session.
    /// </summary>
    public class MinigameHubWindow : OverlayWindowView
    {
        private RectTransform _listRoot;
        private Text _detailText;
        private Text _difficultyText;
        private MinigameType _selected = MinigameType.ReactionTime;
        private int _difficulty = 1;

        private void Awake()
        {
            BuildShell(UIWindowId.MinigameHub, "Play", new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f));
            _listRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.03f, 0.22f), new Vector2(0.58f, 0.96f), out _);
            _detailText = UITheme.Label(ContentRoot, "Detail", string.Empty, 18, TextAnchor.UpperLeft, new Vector2(0.61f, 0.34f), new Vector2(0.97f, 0.96f));

            Button minus = UITheme.ButtonAt(ContentRoot, "Minus", "−", new Vector2(0.61f, 0.22f), new Vector2(0.70f, 0.32f), UITheme.ButtonAlt, 28);
            minus.onClick.AddListener(() => SetDifficulty(_difficulty - 1));
            _difficultyText = UITheme.Label(ContentRoot, "Diff", "Lv 1", 20, TextAnchor.MiddleCenter, new Vector2(0.71f, 0.22f), new Vector2(0.87f, 0.32f));
            Button plus = UITheme.ButtonAt(ContentRoot, "Plus", "+", new Vector2(0.88f, 0.22f), new Vector2(0.97f, 0.32f), UITheme.ButtonAlt, 28);
            plus.onClick.AddListener(() => SetDifficulty(_difficulty + 1));

            Button play = UITheme.ButtonAt(ContentRoot, "Play", "Play", new Vector2(0.61f, 0.04f), new Vector2(0.97f, 0.18f), UITheme.ButtonGood, 22);
            play.onClick.AddListener(StartSelected);
        }

        private void OnEnable()
        {
            MinigameManager.OnMinigameCompleted += HandleFinished;
            MinigameManager.OnMinigameAbandoned += HandleFinished;
            MinigameManager.OnMinigameBlocked += HandleBlocked;
        }

        private void OnDisable()
        {
            MinigameManager.OnMinigameCompleted -= HandleFinished;
            MinigameManager.OnMinigameAbandoned -= HandleFinished;
            MinigameManager.OnMinigameBlocked -= HandleBlocked;
        }

        public override void Refresh()
        {
            base.Refresh();
            RebuildList();
            UpdateDetail();
            if (_difficultyText != null)
            {
                _difficultyText.text = $"Lv {_difficulty}";
            }
        }

        private void RebuildList()
        {
            UITheme.ClearChildren(_listRoot);
            if (MinigameManager.Instance == null) return;

            var catalog = MinigameManager.Instance.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                MinigameDefinition def = catalog[i];
                if (def == null) continue;
                MinigameType type = def.type;
                Color color = type == _selected ? UITheme.Selected : UITheme.Cream;
                LayoutElement row = UITheme.Row(_listRoot, def.minigameID, 92f, color);
                Button button = row.gameObject.AddComponent<Button>();
                int best = MinigameManager.Instance.GetHighScore(type, _difficulty);
                UITheme.Label(row.transform, "Label", $"{def.displayName}\nBest Lv{_difficulty}: {best}\n{def.description}", 16, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
                button.onClick.AddListener(() =>
                {
                    _selected = type;
                    Refresh();
                });
            }
        }

        private void UpdateDetail()
        {
            if (_detailText == null || MinigameManager.Instance == null) return;
            MinigameDefinition def = MinigameManager.Instance.GetDefinition(_selected);
            if (def == null)
            {
                _detailText.text = "Select a mini-game.";
                return;
            }

            MinigameRewardPreview preview = MinigameManager.Instance.GetRewardPreview(_selected, _difficulty);
            string hint = _selected == MinigameType.MemoryMatch
                ? "Keys 1-0 flip the first 10 cards."
                : _selected == MinigameType.EndlessRunner
                    ? "Space or tap to jump."
                    : "Click when GO appears. Don't jump the gun.";
            _detailText.text = $"{def.displayName}\nDifficulty {_difficulty}\nBest {preview.currentHighScore}\nReward {preview.minCoins}-{preview.maxCoins} coins\n\n{hint}";
        }

        private void SetDifficulty(int value)
        {
            _difficulty = Mathf.Clamp(value, 1, 5);
            Refresh();
        }

        private void StartSelected()
        {
            if (MinigameManager.Instance == null)
            {
                UIManager.Instance?.ShowToast("Play hub is not ready.");
                return;
            }

            if (!MinigameManager.Instance.CanStartGame(_selected, _difficulty, out string reason))
            {
                UIManager.Instance?.ShowToast(reason);
                return;
            }

            if (MinigameManager.Instance.StartGame(_selected, _difficulty))
            {
                UIManager.Instance?.CloseWindow(UIWindowId.MinigameHub);
                UIManager.Instance?.ShowToast("Mini-game started!");
            }
        }

        private void HandleFinished(MinigameResult result)
        {
            if (result == null) return;
            string prefix = result.abandoned ? "Abandoned" : "Finished";
            UIManager.Instance?.ShowToast($"{prefix}: {result.score} pts · {result.coinsEarned} coins");
            if (isActiveAndEnabled)
            {
                Refresh();
            }
        }

        private void HandleBlocked(string reason)
        {
            UIManager.Instance?.ShowToast(reason);
        }
    }
}
