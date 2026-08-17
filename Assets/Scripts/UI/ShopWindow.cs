using UnityEngine;
using UnityEngine.UI;
using EchoPets.Shop;

namespace EchoPets.UI
{
    /// <summary>
    /// Shop catalog with category tabs and buy actions.
    /// </summary>
    public class ShopWindow : OverlayWindowView
    {
        private RectTransform _listRoot;
        private Text _detailText;
        private ShopCategory? _category;
        private string _selectedId = string.Empty;

        private void Awake()
        {
            BuildShell(UIWindowId.Shop, "Shop", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));

            string[] labels = { "All", "Food", "Gear", "Decor", "Bundles", "Gems" };
            ShopCategory?[] cats = { null, ShopCategory.Consumables, ShopCategory.Equipment, ShopCategory.Decorations, ShopCategory.Bundles, ShopCategory.Currency };
            float width = 1f / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                ShopCategory? cat = cats[i];
                float xMin = i * width + 0.01f;
                Button tab = UITheme.ButtonAt(ContentRoot, labels[i], labels[i], new Vector2(xMin, 0.88f), new Vector2((i + 1) * width - 0.01f, 0.97f), UITheme.ButtonAlt, 16);
                tab.onClick.AddListener(() =>
                {
                    _category = cat;
                    Refresh();
                });
            }

            _listRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.02f, 0.12f), new Vector2(0.62f, 0.86f), out _);
            _detailText = UITheme.Label(ContentRoot, "Detail", "Pick a listing.", 18, TextAnchor.UpperLeft, new Vector2(0.64f, 0.22f), new Vector2(0.98f, 0.86f));
            Button buy = UITheme.ButtonAt(ContentRoot, "Buy", "Buy", new Vector2(0.64f, 0.02f), new Vector2(0.98f, 0.14f), UITheme.ButtonGood, 22);
            buy.onClick.AddListener(BuySelected);
        }

        private void OnEnable()
        {
            ShopManager.OnShopCatalogUpdated += Refresh;
            ShopManager.OnPurchaseSuccess += HandlePurchase;
            ShopManager.OnPurchaseFailed += HandleFailed;
        }

        private void OnDisable()
        {
            ShopManager.OnShopCatalogUpdated -= Refresh;
            ShopManager.OnPurchaseSuccess -= HandlePurchase;
            ShopManager.OnPurchaseFailed -= HandleFailed;
        }

        public override void Refresh()
        {
            base.Refresh();
            RebuildList();
            UpdateDetail();
        }

        private void RebuildList()
        {
            UITheme.ClearChildren(_listRoot);
            if (ShopManager.Instance == null)
            {
                return;
            }

            var catalog = _category.HasValue
                ? ShopManager.Instance.GetCatalogByCategory(_category.Value)
                : ShopManager.Instance.Catalog;

            for (int i = 0; i < catalog.Count; i++)
            {
                ShopItem item = catalog[i];
                if (item == null) continue;
                string id = item.ShopItemID;
                Color color = id == _selectedId ? UITheme.Selected : UITheme.Cream;
                LayoutElement row = UITheme.Row(_listRoot, id, 78f, color);
                Button button = row.gameObject.AddComponent<Button>();
                string price = FormatPrice(item);
                UITheme.Label(row.transform, "Label", $"{item.DisplayName}\n{item.Category}  ·  {price}", 18, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
                button.onClick.AddListener(() =>
                {
                    _selectedId = id;
                    Refresh();
                });
            }
        }

        private void UpdateDetail()
        {
            ShopItem item = ShopManager.Instance != null ? ShopManager.Instance.GetShopItem(_selectedId) : null;
            if (item == null)
            {
                _detailText.text = "Pick a listing.";
                return;
            }

            string limit = item.PurchaseLimitPerDay > 0 ? $"\nLeft today: {item.RemainingPurchasesToday}" : string.Empty;
            _detailText.text = $"{item.DisplayName}\n{FormatPrice(item)}{limit}\n\n{item.Description}";
        }

        private void BuySelected()
        {
            if (ShopManager.Instance == null)
            {
                UIManager.Instance?.ShowToast("Shop is not ready.");
                return;
            }

            ShopItem item = ShopManager.Instance.GetShopItem(_selectedId);
            if (item == null)
            {
                UIManager.Instance?.ShowToast("Pick a listing first.");
                return;
            }

            PurchaseResult result = ShopManager.Instance.BuyItem(item);
            if (!result.Success)
            {
                UIManager.Instance?.ShowToast(result.Message);
            }
        }

        private void HandlePurchase(ShopItem item)
        {
            UIManager.Instance?.ShowToast(item != null ? $"Bought {item.DisplayName}." : "Purchase complete.");
            Refresh();
        }

        private void HandleFailed(ShopItem item, PurchaseFailureReason reason)
        {
            Refresh();
        }

        private static string FormatPrice(ShopItem item)
        {
            if (item.CostGems > 0 && item.CostCoins > 0)
            {
                return $"{item.CostCoins} coins + {item.CostGems} gems";
            }

            if (item.CostGems > 0)
            {
                return $"{item.CostGems} gems";
            }

            return $"{item.CostCoins} coins";
        }
    }
}
