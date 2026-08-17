using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Inventory;

namespace EchoPets.UI
{
    /// <summary>
    /// Inventory grid: use, equip, sell selected slot.
    /// </summary>
    public class InventoryWindow : OverlayWindowView
    {
        private RectTransform _listRoot;
        private Text _detailText;
        private int _selectedSlot = -1;

        private void Awake()
        {
            BuildShell(UIWindowId.Inventory, "Inventory", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            _listRoot = UITheme.ScrollContent(ContentRoot, new Vector2(0.02f, 0.18f), new Vector2(0.62f, 0.96f), out _);
            _detailText = UITheme.Label(ContentRoot, "Detail", "Select an item.", 18, TextAnchor.UpperLeft, new Vector2(0.64f, 0.34f), new Vector2(0.98f, 0.96f));

            Button use = UITheme.ButtonAt(ContentRoot, "Use", "Use", new Vector2(0.64f, 0.22f), new Vector2(0.98f, 0.32f), UITheme.ButtonGood, 18);
            use.onClick.AddListener(UseSelected);
            Button equip = UITheme.ButtonAt(ContentRoot, "Equip", "Equip", new Vector2(0.64f, 0.11f), new Vector2(0.98f, 0.21f), UITheme.Button, 18);
            equip.onClick.AddListener(EquipSelected);
            Button sell = UITheme.ButtonAt(ContentRoot, "Sell", "Sell", new Vector2(0.64f, 0.01f), new Vector2(0.98f, 0.10f), UITheme.ButtonDanger, 18);
            sell.onClick.AddListener(SellSelected);
        }

        private void OnEnable()
        {
            InventoryManager.OnInventoryUpdated += Refresh;
        }

        private void OnDisable()
        {
            InventoryManager.OnInventoryUpdated -= Refresh;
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
            if (InventoryManager.Instance == null)
            {
                UITheme.Label(_listRoot, "Empty", "Inventory is not ready.", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                return;
            }

            var occupied = InventoryManager.Instance.GetOccupiedSlots();
            if (occupied.Count == 0)
            {
                LayoutElement empty = UITheme.Row(_listRoot, "Empty", 64f, UITheme.Cream);
                UITheme.Label(empty.transform, "Label", "Your bag is empty.", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                return;
            }

            for (int i = 0; i < occupied.Count; i++)
            {
                InventorySlot slot = occupied[i];
                if (slot == null || slot.IsEmpty) continue;
                int slotIndex = slot.SlotIndex;
                Color color = slotIndex == _selectedSlot ? UITheme.Selected : UITheme.Cream;
                LayoutElement row = UITheme.Row(_listRoot, "Slot" + slotIndex, 72f, color);
                Button button = row.gameObject.AddComponent<Button>();
                UITheme.Label(row.transform, "Label", $"{slot.Item.ItemName}  x{slot.Count}\n{slot.Item.Type}", 18, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
                button.onClick.AddListener(() =>
                {
                    _selectedSlot = slotIndex;
                    Refresh();
                });
            }
        }

        private void UpdateDetail()
        {
            if (_detailText == null) return;
            InventorySlot slot = GetSelected();
            if (slot == null || slot.IsEmpty)
            {
                string equipment = InventoryManager.Instance == null
                    ? string.Empty
                    : $"Equipped\nHead: {NameOrDash(InventoryManager.Instance.EquippedHead)}\nBody: {NameOrDash(InventoryManager.Instance.EquippedBody)}\nAcc: {NameOrDash(InventoryManager.Instance.EquippedAccessory)}";
                _detailText.text = "Select an item.\n\n" + equipment;
                return;
            }

            ItemData item = slot.Item;
            _detailText.text = $"{item.ItemName}\n{item.Type}  ·  x{slot.Count}\n\n{item.Description}\n\nSell ~{Mathf.Max(1, item.CostCoins / 2)} coins each.";
        }

        private void UseSelected()
        {
            InventorySlot slot = GetSelected();
            if (slot == null || slot.IsEmpty)
            {
                UIManager.Instance?.ShowToast("Select an item first.");
                return;
            }

            if (slot.Item.Type == ItemType.Consumable)
            {
                string name = slot.Item.ItemName;
                bool ok = InventoryManager.Instance.ConsumeItemFromSlot(slot.SlotIndex);
                UIManager.Instance?.ShowToast(ok ? $"Used {name}." : "Could not use that item.");
                return;
            }

            if (slot.Item.Type == ItemType.Decoration)
            {
                UIManager.Instance?.ShowToast("Place decorations from the room editor.");
                return;
            }

            UIManager.Instance?.ShowToast("That item cannot be used directly.");
        }

        private void EquipSelected()
        {
            InventorySlot slot = GetSelected();
            if (slot == null || slot.IsEmpty)
            {
                UIManager.Instance?.ShowToast("Select an item first.");
                return;
            }

            if (slot.Item.Type != ItemType.Equipment)
            {
                UIManager.Instance?.ShowToast("Only equipment can be worn.");
                return;
            }

            string name = slot.Item.ItemName;
            bool ok = InventoryManager.Instance.EquipItem(slot.SlotIndex);
            UIManager.Instance?.ShowToast(ok ? $"Equipped {name}." : "Could not equip that item.");
        }

        private void SellSelected()
        {
            InventorySlot slot = GetSelected();
            if (slot == null || slot.IsEmpty)
            {
                UIManager.Instance?.ShowToast("Select an item first.");
                return;
            }

            string name = slot.Item.ItemName;
            bool ok = InventoryManager.Instance.SellItem(slot.SlotIndex, 1);
            UIManager.Instance?.ShowToast(ok ? $"Sold 1x {name}." : "Could not sell that item.");
        }

        private InventorySlot GetSelected()
        {
            if (InventoryManager.Instance == null || _selectedSlot < 0) return null;
            if (_selectedSlot >= InventoryManager.Instance.Slots.Count) return null;
            return InventoryManager.Instance.Slots[_selectedSlot];
        }

        private static string NameOrDash(ItemData item)
        {
            return item != null ? item.ItemName : "—";
        }
    }
}
