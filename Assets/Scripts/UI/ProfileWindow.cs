using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Events;
using EchoPets.Inventory;
using EchoPets.Pet;

namespace EchoPets.UI
{
    /// <summary>
    /// Pet identity, DNA summary, equipment slots, and rename.
    /// </summary>
    public class ProfileWindow : OverlayWindowView
    {
        private Text _bodyText;
        private InputField _nameField;

        private void Awake()
        {
            BuildShell(UIWindowId.Profile, "Profile", new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f));
            _bodyText = UITheme.Label(ContentRoot, "Body", string.Empty, 18, TextAnchor.UpperLeft, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.96f));
            _nameField = UITheme.Input(ContentRoot, "Name", "Pet name", new Vector2(0.05f, 0.18f), new Vector2(0.62f, 0.30f));
            Button rename = UITheme.ButtonAt(ContentRoot, "Rename", "Rename", new Vector2(0.64f, 0.18f), new Vector2(0.95f, 0.30f), UITheme.Button, 18);
            rename.onClick.AddListener(RenamePet);

            Button head = UITheme.ButtonAt(ContentRoot, "UnequipHead", "Unequip Head", new Vector2(0.05f, 0.04f), new Vector2(0.34f, 0.14f), UITheme.ButtonAlt, 16);
            head.onClick.AddListener(() => Unequip(EquipmentSlot.Head));
            Button body = UITheme.ButtonAt(ContentRoot, "UnequipBody", "Unequip Body", new Vector2(0.36f, 0.04f), new Vector2(0.65f, 0.14f), UITheme.ButtonAlt, 16);
            body.onClick.AddListener(() => Unequip(EquipmentSlot.Body));
            Button acc = UITheme.ButtonAt(ContentRoot, "UnequipAcc", "Unequip Acc", new Vector2(0.67f, 0.04f), new Vector2(0.95f, 0.14f), UITheme.ButtonAlt, 16);
            acc.onClick.AddListener(() => Unequip(EquipmentSlot.Accessory));
        }

        public override void Refresh()
        {
            base.Refresh();
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            PetStats stats = data != null ? data.petStats : null;
            PetDNA dna = data != null ? data.petDNA : null;

            if (_nameField != null && stats != null && string.IsNullOrEmpty(_nameField.text))
            {
                _nameField.text = stats.PetName;
            }

            string equipment = InventoryManager.Instance == null
                ? string.Empty
                : $"Head: {ItemName(InventoryManager.Instance.EquippedHead)}  ·  Body: {ItemName(InventoryManager.Instance.EquippedBody)}  ·  Acc: {ItemName(InventoryManager.Instance.EquippedAccessory)}";

            if (stats == null || dna == null)
            {
                _bodyText.text = "No pet is in this session yet.";
                return;
            }

            _bodyText.text =
                $"{stats.PetName}  ·  Gen {stats.Generation}  ·  Lv {stats.Level}\n" +
                $"{dna.Species}  ·  {dna.Rarity}  ·  {dna.BodyShape}\n" +
                $"Age {stats.Age} days  ·  Bond {stats.BondLevel:0}\n\n" +
                $"Traits: {UITheme.JoinList(dna.SpecialTraits)}\n" +
                $"Mutations: {UITheme.JoinList(dna.Mutations)}\n" +
                $"Personality: {UITheme.JoinList(dna.PersonalityTraits)}\n\n" +
                equipment;
        }

        private void RenamePet()
        {
            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.CurrentSaveData : null;
            if (data == null || data.petStats == null)
            {
                UIManager.Instance?.ShowToast("No pet to rename.");
                return;
            }

            string name = _nameField != null ? _nameField.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                UIManager.Instance?.ShowToast("Enter a name first.");
                return;
            }

            data.petStats.PetName = name;
            AchievementManager.Instance?.RegisterPetNamed(name);
            GameManager.Instance?.SaveCurrentSession();
            UIManager.Instance?.ShowToast($"Hello, {name}!");
            Refresh();
        }

        private static void Unequip(EquipmentSlot slot)
        {
            if (InventoryManager.Instance == null)
            {
                UIManager.Instance?.ShowToast("Inventory is not ready.");
                return;
            }

            bool ok = InventoryManager.Instance.UnequipSlot(slot);
            UIManager.Instance?.ShowToast(ok ? $"Unequipped {slot}." : $"Nothing in {slot}.");
        }

        private static string ItemName(ItemData item)
        {
            return item != null ? item.ItemName : "—";
        }
    }
}
