using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Pet;
using EchoPets.Inventory;

namespace EchoPets.Core
{
    /// <summary>
    /// Saved data for an individual inventory slot or item stack.
    /// </summary>
    [Serializable]
    public class InventoryItemSaveData
    {
        public string itemID;
        public int count;
        public int slotIndex;

        public InventoryItemSaveData() { }

        public InventoryItemSaveData(string id, int count, int slot)
        {
            this.itemID = id;
            this.count = count;
            this.slotIndex = slot;
        }
    }

    /// <summary>
    /// Saved data for furniture placed in the pet's room.
    /// </summary>
    [Serializable]
    public class FurniturePlacementSaveData
    {
        public string instanceID;
        public string itemID;
        public float posX;
        public float posY;
        public float posZ;
        public float rotZ;
        public DecorSurfaceType surfaceType;

        public FurniturePlacementSaveData() { }

        public FurniturePlacementSaveData(string instanceId, string id, Vector3 pos, float rotZ, DecorSurfaceType surface)
        {
            this.instanceID = instanceId;
            this.itemID = id;
            this.posX = pos.x;
            this.posY = pos.y;
            this.posZ = pos.z;
            this.rotZ = rotZ;
            this.surfaceType = surface;
        }

        public Vector3 GetPosition() => new Vector3(posX, posY, posZ);
    }

    /// <summary>
    /// Saved data for achievement tracking.
    /// </summary>
    [Serializable]
    public class AchievementProgressSaveData
    {
        public string achievementID;
        public float currentProgress;
        public bool isUnlocked;
        public bool isRewardClaimed;
        public string unlockedTimestampUtc;

        public AchievementProgressSaveData() { }

        public AchievementProgressSaveData(string id, float progress, bool unlocked, bool rewardClaimed = false)
        {
            this.achievementID = id;
            this.currentProgress = progress;
            this.isUnlocked = unlocked;
            this.isRewardClaimed = rewardClaimed;
            this.unlockedTimestampUtc = unlocked ? DateTime.UtcNow.ToString("o") : string.Empty;
        }
    }

    /// <summary>
    /// Saved data for shop daily purchase limit tracking.
    /// </summary>
    [Serializable]
    public class ShopPurchaseSaveData
    {
        public string shopItemID;
        public int remainingPurchasesToday;

        public ShopPurchaseSaveData() { }

        public ShopPurchaseSaveData(string id, int remaining)
        {
            this.shopItemID = id;
            this.remainingPurchasesToday = remaining;
        }
    }

    /// <summary>
    /// Saved data for seasonal event milestone progress tracking.
    /// </summary>
    [Serializable]
    public class SeasonalMilestoneSaveData
    {
        public string milestoneID;
        public float currentProgress;
        public bool isClaimed;

        public SeasonalMilestoneSaveData() { }

        public SeasonalMilestoneSaveData(string id, float progress, bool claimed)
        {
            this.milestoneID = id;
            this.currentProgress = progress;
            this.isClaimed = claimed;
        }
    }

    /// <summary>
    /// Saved high score for a minigame at a specific difficulty.
    /// </summary>
    [Serializable]
    public class MinigameHighScoreSaveData
    {
        public string minigameID;
        public int difficulty;
        public int highScore;

        public MinigameHighScoreSaveData() { }

        public MinigameHighScoreSaveData(string id, int difficulty, int highScore)
        {
            this.minigameID = id;
            this.difficulty = difficulty;
            this.highScore = highScore;
        }
    }

    /// <summary>
    /// Saved data for player preferences and game settings.
    /// </summary>
    [Serializable]
    public class SettingsSaveData
    {
        // Audio
        public float masterVolume = 1.0f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
        public float uiVolume = 0.8f;
        public bool isMuted = false;

        // Graphics
        public int qualityLevel = 2; // 0=Low, 1=Medium, 2=High
        public int targetFPS = 60;
        public bool vsync = true;
        public bool dayNightCycleEnabled = true;
        public bool particlesEnabled = true;

        // Accessibility
        public bool highContrast = false;
        public bool reduceMotion = false;
        public bool largeText = false;
        public bool screenReaderAnnouncements = false;
        public bool visibleKeyboardFocus = false;

        // Controls & Local
        public bool confirmBeforeActions = false;
        public bool holdToAct = false;
        public bool vibrationEnabled = false;
        public string languageCode = "en"; // "en", "it", "es", "fr"
        public int settingsSchema = 2;
    }

    /// <summary>
    /// Main serializable data structure containing the entire saved game state for Echo Pets.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        [Header("Meta Information")]
        public int saveVersion = 1;
        public string lastSavedUtc = string.Empty;
        public float totalPlayTimeSeconds = 0f;

        [Header("Pet Data")]
        public PetDNA petDNA = new PetDNA();
        public PetStats petStats = new PetStats();
        public string currentState = "Idle";
        public List<string> discoveredFavoriteItemIDs = new List<string>();
        public string equippedHeadItemID = string.Empty;
        public string equippedBodyItemID = string.Empty;
        public string equippedAccessoryItemID = string.Empty;

        [Header("Inventory Data")]
        public int maxInventorySlots = 24;
        public List<InventoryItemSaveData> inventoryItems = new List<InventoryItemSaveData>();

        [Header("Room & Furniture Data")]
        public string floorThemeID = "wood_floor";
        public string wallThemeID = "cozy_wallpaper";
        public List<FurniturePlacementSaveData> placedFurniture = new List<FurniturePlacementSaveData>();

        [Header("Economy Data")]
        public int coins = 100;
        public int gems = 10;
        public int dailyCoinEarnings = 0;
        public string lastEarningResetDate = string.Empty;

        [Header("Daily Rewards & Events")]
        public int loginStreak = 0;
        public int consecutiveLoginDays = 0;
        public string lastLoginClaimTimestampUtc = string.Empty;
        public string activeSeasonalEventID = string.Empty;
        public List<string> claimedSeasonalMilestones = new List<string>();
        public List<SeasonalMilestoneSaveData> seasonalEventProgress = new List<SeasonalMilestoneSaveData>();

        [Header("Achievements Data")]
        public List<AchievementProgressSaveData> achievements = new List<AchievementProgressSaveData>();

        [Header("Minigame Data")]
        public List<MinigameHighScoreSaveData> minigameHighScores = new List<MinigameHighScoreSaveData>();

        [Header("Shop Data")]
        public string lastShopResetDate = string.Empty;
        public List<ShopPurchaseSaveData> dailyShopPurchases = new List<ShopPurchaseSaveData>();

        [Header("Tutorial Data")]
        public bool isTutorialCompleted = false;
        public int currentTutorialStep = 0;

        [Header("Settings Data")]
        public SettingsSaveData settings = new SettingsSaveData();

        /// <summary>
        /// Default constructor initializing non-null default lists and timestamps.
        /// </summary>
        public SaveData()
        {
            saveVersion = 1;
            lastSavedUtc = DateTime.UtcNow.ToString("o");
            totalPlayTimeSeconds = 0f;

            petDNA = new PetDNA();
            petStats = new PetStats();
            currentState = "Idle";

            discoveredFavoriteItemIDs = new List<string>();
            inventoryItems = new List<InventoryItemSaveData>();
            placedFurniture = new List<FurniturePlacementSaveData>();
            activeSeasonalEventID = string.Empty;
            claimedSeasonalMilestones = new List<string>();
            seasonalEventProgress = new List<SeasonalMilestoneSaveData>();
            achievements = new List<AchievementProgressSaveData>();
            minigameHighScores = new List<MinigameHighScoreSaveData>();
            dailyShopPurchases = new List<ShopPurchaseSaveData>();
            settings = new SettingsSaveData();
        }

        /// <summary>
        /// Updates the last saved timestamp to current UTC time.
        /// </summary>
        public void UpdateTimestamp()
        {
            lastSavedUtc = DateTime.UtcNow.ToString("o");
        }

        /// <summary>
        /// Parses the saved timestamp string into a UTC DateTime object. Returns DateTime.UtcNow if parsing fails.
        /// </summary>
        public DateTime GetLastSavedDateTime()
        {
            if (string.IsNullOrEmpty(lastSavedUtc))
            {
                return DateTime.UtcNow;
            }

            if (DateTime.TryParse(lastSavedUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime parsedTime))
            {
                return parsedTime.ToUniversalTime();
            }

            return DateTime.UtcNow;
        }
    }
}
