using UnityEngine;
using UnityEngine.UI;
using EchoPets.Events;

namespace EchoPets.UI
{
    /// <summary>
    /// Achievement list with progress and one-shot reward claims.
    /// </summary>
    public class AchievementsWindow : OverlayWindowView
    {
        private RectTransform _listRoot;

        private void Awake()
        {
            BuildShell(UIWindowId.Achievements, "Achievements", new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f));
            _listRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f), out _);
        }

        private void OnEnable()
        {
            AchievementManager.OnAchievementUnlocked += HandleUnlocked;
        }

        private void OnDisable()
        {
            AchievementManager.OnAchievementUnlocked -= HandleUnlocked;
        }

        public override void Refresh()
        {
            base.Refresh();
            UITheme.ClearChildren(_listRoot);
            if (AchievementManager.Instance == null) return;

            var statuses = AchievementManager.Instance.GetVisibleStatuses();
            for (int i = 0; i < statuses.Count; i++)
            {
                AchievementStatus status = statuses[i];
                if (status.Definition == null) continue;
                string id = status.Definition.achievementID;
                Color color = status.CanClaimReward ? UITheme.Selected : status.IsUnlocked ? UITheme.ButtonGood : UITheme.Cream;
                LayoutElement row = UITheme.Row(_listRoot, id, 96f, color);
                string progress = status.Definition.isProgressive
                    ? $"{status.CurrentProgress:0}/{status.Definition.targetValue:0}"
                    : (status.IsUnlocked ? "Done" : "Locked");
                string reward = status.IsRewardClaimed ? "Reward claimed" : $"{status.Definition.rewardCoins}c / {status.Definition.rewardGems}g";
                UITheme.Label(row.transform, "Label", $"{status.VisibleName}  ·  {progress}\n{status.VisibleDescription}\n{reward}", 16, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(status.CanClaimReward ? 0.68f : 0.97f, 0.92f));

                if (status.CanClaimReward)
                {
                    Button claim = UITheme.ButtonAt(row.transform, "Claim", "Claim", new Vector2(0.72f, 0.28f), new Vector2(0.97f, 0.72f), UITheme.ButtonGood, 16);
                    claim.onClick.AddListener(() =>
                    {
                        bool ok = AchievementManager.Instance.ClaimReward(id);
                        UIManager.Instance?.ShowToast(ok ? "Achievement reward claimed." : "Could not claim reward.");
                        Refresh();
                    });
                }
            }
        }

        private void HandleUnlocked(AchievementDefinition definition)
        {
            if (isActiveAndEnabled)
            {
                Refresh();
            }
        }
    }
}
