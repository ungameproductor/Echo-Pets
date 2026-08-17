using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;

namespace EchoPets.UI
{
    /// <summary>
    /// Offline social stub: mock profiles and a 1-gem room visit.
    /// </summary>
    public class SocialWindow : OverlayWindowView
    {
        private struct MockFriend
        {
            public string Name;
            public string Species;
            public string Room;
        }

        private static readonly MockFriend[] Friends =
        {
            new MockFriend { Name = "Luna", Species = "Fluffling", Room = "Moon loft" },
            new MockFriend { Name = "Pip", Species = "Sparkite", Room = "Storm den" },
            new MockFriend { Name = "Moss", Species = "EchoPet", Room = "Garden nook" },
            new MockFriend { Name = "Tide", Species = "Murkwing", Room = "Harbor attic" }
        };

        private InputField _search;
        private RectTransform _listRoot;
        private string _query = string.Empty;

        private void Awake()
        {
            BuildShell(UIWindowId.Social, "Friends", new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.90f));
            UITheme.Label(ContentRoot, "Hint", "Offline friends nearby. Visiting a room costs 1 gem.", 16, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.96f), UITheme.InkMuted);
            _search = UITheme.Input(ContentRoot, "Search", "Search names", new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.86f));
            _search.onValueChanged.AddListener(value =>
            {
                _query = value ?? string.Empty;
                RebuildList();
            });
            _listRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.74f), out _);
        }

        public override void Refresh()
        {
            base.Refresh();
            RebuildList();
        }

        private void RebuildList()
        {
            UITheme.ClearChildren(_listRoot);
            string filter = (_query ?? string.Empty).Trim().ToLowerInvariant();

            for (int i = 0; i < Friends.Length; i++)
            {
                MockFriend friend = Friends[i];
                if (!string.IsNullOrEmpty(filter) && !friend.Name.ToLowerInvariant().Contains(filter))
                {
                    continue;
                }

                LayoutElement row = UITheme.Row(_listRoot, friend.Name, 88f, UITheme.Cream);
                UITheme.Label(row.transform, "Label", $"{friend.Name}  ·  {friend.Species}\n{friend.Room}", 18, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.08f), new Vector2(0.62f, 0.92f));
                string captured = friend.Name;
                string room = friend.Room;
                Button visit = UITheme.ButtonAt(row.transform, "Visit", "Visit 1g", new Vector2(0.66f, 0.22f), new Vector2(0.96f, 0.78f), UITheme.Button, 16);
                visit.onClick.AddListener(() => Visit(captured, room));
            }
        }

        private static void Visit(string name, string room)
        {
            if (EconomyManager.Instance == null)
            {
                UIManager.Instance?.ShowToast("Wallet is not ready.");
                return;
            }

            if (!EconomyManager.Instance.SpendGems(1, "SocialVisit"))
            {
                UIManager.Instance?.ShowToast("Need 1 gem to visit.");
                return;
            }

            UIManager.Instance?.ShowToast($"Visited {name}'s {room} (offline preview).");
        }
    }
}
