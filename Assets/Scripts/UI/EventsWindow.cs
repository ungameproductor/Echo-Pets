using UnityEngine;
using UnityEngine.UI;
using EchoPets.Events;

namespace EchoPets.UI
{
    /// <summary>
    /// 7-day login calendar plus active seasonal milestones.
    /// </summary>
    public class EventsWindow : OverlayWindowView
    {
        private Text _streakText;
        private RectTransform _calendarRoot;
        private RectTransform _seasonRoot;

        private void Awake()
        {
            BuildShell(UIWindowId.Events, "Events", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f));
            _streakText = UITheme.Label(ContentRoot, "Streak", string.Empty, 20, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.90f), new Vector2(0.70f, 0.98f));
            Button claim = UITheme.ButtonAt(ContentRoot, "Claim", "Claim today", new Vector2(0.72f, 0.90f), new Vector2(0.97f, 0.98f), UITheme.ButtonGood, 16);
            claim.onClick.AddListener(ClaimDaily);
            _calendarRoot = UITheme.Panel(ContentRoot, "Calendar", new Vector2(0.02f, 0.52f), new Vector2(0.98f, 0.88f), new Color(1f, 1f, 1f, 0.06f)).rectTransform;
            UITheme.Label(ContentRoot, "SeasonTitle", "Seasonal event", 20, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.52f));
            _seasonRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.44f), out _);
        }

        private void OnEnable()
        {
            DailyRewardManager.OnRewardClaimed += HandleDailyClaimed;
            DailyRewardManager.OnClaimStatusChanged += HandleClaimStatus;
            SeasonalEventManager.OnMilestoneClaimed += HandleMilestoneClaimed;
        }

        private void OnDisable()
        {
            DailyRewardManager.OnRewardClaimed -= HandleDailyClaimed;
            DailyRewardManager.OnClaimStatusChanged -= HandleClaimStatus;
            SeasonalEventManager.OnMilestoneClaimed -= HandleMilestoneClaimed;
        }

        public override void Refresh()
        {
            base.Refresh();
            RebuildCalendar();
            RebuildSeason();
        }

        private void RebuildCalendar()
        {
            UITheme.ClearChildren(_calendarRoot);
            if (DailyRewardManager.Instance == null) return;

            DailyRewardManager.Instance.CheckStreakStatus();
            int streak = DailyRewardManager.Instance.GetCurrentStreakDay();
            bool canClaim = DailyRewardManager.Instance.CanClaimToday();
            int nextDay = DailyRewardManager.Instance.GetNextClaimDay();
            if (_streakText != null)
            {
                _streakText.text = canClaim
                    ? $"Day {nextDay} is ready to claim."
                    : $"Streak day {streak} claimed today.";
            }

            var calendar = DailyRewardManager.Instance.Get7DayCalendar();
            float width = 1f / 7f;
            for (int i = 0; i < calendar.Count && i < 7; i++)
            {
                DailyRewardData reward = calendar[i];
                int day = reward.day;
                bool claimed = streak >= day;
                bool today = canClaim && day == nextDay;
                Color color = today ? UITheme.Selected : claimed ? UITheme.ButtonGood : UITheme.Cream;
                float xMin = i * width + 0.01f;
                Image card = UITheme.Panel(_calendarRoot, "Day" + day, new Vector2(xMin, 0.08f), new Vector2((i + 1) * width - 0.01f, 0.92f), color);
                UITheme.Label(card.transform, "Label", $"Day {day}\n{reward.description}", 14, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            }
        }

        private void RebuildSeason()
        {
            UITheme.ClearChildren(_seasonRoot);
            if (SeasonalEventManager.Instance == null || !SeasonalEventManager.Instance.HasActiveEvent)
            {
                LayoutElement empty = UITheme.Row(_seasonRoot, "None", 64f, UITheme.Cream);
                UITheme.Label(empty.transform, "Label", "No seasonal event is running right now.", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                return;
            }

            SeasonalEventDefinition active = SeasonalEventManager.Instance.ActiveEvent;
            LayoutElement header = UITheme.Row(_seasonRoot, "Header", 72f, UITheme.Header);
            UITheme.Label(header.transform, "Label", $"{active.displayName}\n{active.description}", 16, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));

            var milestones = SeasonalEventManager.Instance.GetActiveMilestoneStatuses();
            for (int i = 0; i < milestones.Count; i++)
            {
                SeasonalMilestoneStatus status = milestones[i];
                if (status.Definition == null) continue;
                string id = status.Definition.milestoneID;
                LayoutElement row = UITheme.Row(_seasonRoot, id, 88f, UITheme.Cream);
                string state = status.IsClaimed ? "Claimed" : status.IsComplete ? "Ready" : $"{status.CurrentProgress:0}/{status.Definition.targetValue:0}";
                UITheme.Label(row.transform, "Label", $"{status.Definition.displayName}  ·  {state}\n{status.Definition.description}", 16, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.92f));
                if (status.IsComplete && !status.IsClaimed)
                {
                    Button claim = UITheme.ButtonAt(row.transform, "Claim", "Claim", new Vector2(0.72f, 0.22f), new Vector2(0.97f, 0.78f), UITheme.ButtonGood, 16);
                    claim.onClick.AddListener(() =>
                    {
                        bool ok = SeasonalEventManager.Instance.ClaimMilestone(id);
                        UIManager.Instance?.ShowToast(ok ? "Seasonal reward claimed." : "Could not claim milestone.");
                        Refresh();
                    });
                }
            }
        }

        private void ClaimDaily()
        {
            if (DailyRewardManager.Instance == null)
            {
                UIManager.Instance?.ShowToast("Daily rewards are not ready.");
                return;
            }

            if (!DailyRewardManager.Instance.ClaimTodayReward())
            {
                UIManager.Instance?.ShowToast(DailyRewardManager.Instance.HasClaimedToday()
                    ? "Already claimed today."
                    : "Nothing to claim yet.");
            }
        }

        private void HandleDailyClaimed(DailyRewardData reward, int day)
        {
            Refresh();
        }

        private void HandleClaimStatus(bool canClaim)
        {
            if (isActiveAndEnabled)
            {
                Refresh();
            }
        }

        private void HandleMilestoneClaimed(SeasonalMilestoneData milestone)
        {
            UIManager.Instance?.ShowToast(milestone != null ? $"Claimed {milestone.displayName}." : "Milestone claimed.");
            Refresh();
        }
    }
}
