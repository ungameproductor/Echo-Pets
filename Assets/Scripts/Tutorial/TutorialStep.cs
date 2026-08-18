namespace EchoPets.Tutorial
{
    /// <summary>
    /// Ordered onboarding beats. Values are persisted on SaveData.currentTutorialStep.
    /// </summary>
    public enum TutorialStep
    {
        Welcome = 0,
        Stats = 1,
        Feed = 2,
        Inventory = 3,
        InventoryWindow = 4,
        Shop = 5,
        ShopWindow = 6,
        Complete = 7
    }
}
