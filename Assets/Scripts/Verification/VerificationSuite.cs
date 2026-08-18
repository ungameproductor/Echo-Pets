using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using EchoPets.Audio;
using EchoPets.Core;
using EchoPets.Events;
using EchoPets.Inventory;
using EchoPets.Minigames;
using EchoPets.Pet;
using EchoPets.Room;
using EchoPets.Settings;
using EchoPets.Shop;
using EchoPets.Tutorial;
using EchoPets.UI;
using Object = UnityEngine.Object;

namespace EchoPets.Verification
{
    public readonly struct CheckResult
    {
        public readonly string Name;
        public readonly bool Passed;
        public readonly string Detail;

        public CheckResult(string name, bool passed, string detail)
        {
            Name = name;
            Passed = passed;
            Detail = detail ?? string.Empty;
        }

        public override string ToString()
        {
            return Passed ? $"PASS  {Name}" : $"FAIL  {Name}: {Detail}";
        }
    }

    /// <summary>
    /// End-to-end checks for save/offline, DNA, care locks, room surfaces, minigames, loc, tutorial.
    /// Safe to run from Edit Mode: save I/O uses an isolated temp folder.
    /// </summary>
    public static class VerificationSuite
    {
        public static List<CheckResult> RunAll()
        {
            var results = new List<CheckResult>();
            string previousOverride = null;
            string folder = Path.Combine(Path.GetTempPath(), "EchoPetsVerification_" + Guid.NewGuid().ToString("N"));

#if UNITY_EDITOR
            previousOverride = SaveManager.EditorSaveFolderOverride;
            SaveManager.EditorSaveFolderOverride = folder;
#endif
            Directory.CreateDirectory(folder);

            try
            {
                CheckOfflineFourHours(results);
                CheckOfflineCap(results);
                CheckClockRollback(results);
                CheckSaveRoundTripAndBackupRecovery(results, folder);
                CheckPetDnaHatching(results);
                CheckFavoriteItemsExistInCatalog(results);
                CheckCareLocks(results);
                CheckCarePreviews(results);
                CheckRoomSurfaceValidation(results);
                CheckMinigamePayouts(results);
                CheckLocalization(results);
                CheckTutorialPersistence(results);
                CheckSessionBootstrap(results);
            }
            finally
            {
#if UNITY_EDITOR
                SaveManager.EditorSaveFolderOverride = previousOverride;
#endif
                try
                {
                    if (Directory.Exists(folder))
                    {
                        Directory.Delete(folder, true);
                    }
                }
                catch (Exception)
                {
                    // Temp cleanup is best-effort.
                }
            }

            return results;
        }

        public static string FormatReport(IReadOnlyList<CheckResult> results)
        {
            int passed = 0;
            var builder = new StringBuilder();
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Passed) passed++;
                builder.AppendLine(results[i].ToString());
            }

            builder.AppendLine();
            builder.Append(passed).Append('/').Append(results.Count).Append(" checks passed.");
            return builder.ToString();
        }

        public static bool AllPassed(IReadOnlyList<CheckResult> results)
        {
            for (int i = 0; i < results.Count; i++)
            {
                if (!results[i].Passed) return false;
            }

            return results.Count > 0;
        }

        #region Checks

        public static void CheckOfflineFourHours(List<CheckResult> results)
        {
            const float hours = 4f;
            PetStats stats = FreshStats();
            OfflineProgression.Apply(stats, hours * 3600f);
            bool ok = Nearly(stats.Hunger, OfflineProgression.ExpectedHunger(100f, hours))
                      && Nearly(stats.Energy, OfflineProgression.ExpectedEnergy(100f, hours))
                      && Nearly(stats.Hygiene, OfflineProgression.ExpectedHygiene(100f, hours))
                      && Nearly(stats.Boredom, OfflineProgression.ExpectedBoredom(0f, hours));
            results.Add(new CheckResult(
                "Offline 4h decay",
                ok,
                $"H={stats.Hunger:F1} E={stats.Energy:F1} Hy={stats.Hygiene:F1} B={stats.Boredom:F1}"));
        }

        public static void CheckOfflineCap(List<CheckResult> results)
        {
            DateTime saved = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            DateTime now = saved.AddHours(12);
            float seconds = SaveManager.CalculateOfflineElapsedSeconds(saved, now, OfflineProgression.DefaultMaxHours);
            bool capOk = Nearly(seconds, OfflineProgression.DefaultMaxHours * 3600f);

            PetStats stats = FreshStats();
            OfflineProgression.Apply(stats, seconds);
            bool decayOk = Nearly(stats.Hunger, OfflineProgression.ExpectedHunger(100f, OfflineProgression.DefaultMaxHours));
            results.Add(new CheckResult(
                "Offline 12h clamped to 8h",
                capOk && decayOk,
                $"seconds={seconds:F0} hunger={stats.Hunger:F1}"));
        }

        public static void CheckClockRollback(List<CheckResult> results)
        {
            DateTime saved = DateTime.UtcNow.AddHours(2);
            float seconds = SaveManager.CalculateOfflineElapsedSeconds(saved, DateTime.UtcNow, 8f);
            results.Add(new CheckResult("Clock rollback yields 0s", Nearly(seconds, 0f), $"seconds={seconds}"));
        }

        public static void CheckSaveRoundTripAndBackupRecovery(List<CheckResult> results, string folder)
        {
            GameObject host = new GameObject("Verification_SaveManager");
            host.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                SaveManager save = host.AddComponent<SaveManager>();
                SaveData original = new SaveData
                {
                    coins = 1250,
                    gems = 45,
                    isTutorialCompleted = true,
                    currentTutorialStep = (int)TutorialStep.Complete
                };
                original.petStats.PetName = "Mochi";
                original.petStats.Hunger = 88f;

                if (!save.SaveGame(original))
                {
                    results.Add(new CheckResult("Save write", false, "SaveGame returned false"));
                    return;
                }

                original.coins = 1300;
                save.SaveGame(original);

                string json = JsonUtility.ToJson(original);
                SaveData roundTrip = JsonUtility.FromJson<SaveData>(json);
                bool roundOk = roundTrip != null
                               && roundTrip.coins == 1300
                               && roundTrip.petStats != null
                               && roundTrip.petStats.PetName == "Mochi"
                               && roundTrip.isTutorialCompleted;
                results.Add(new CheckResult("SaveData JSON round-trip", roundOk, roundOk ? "ok" : "fields missing after FromJson"));

                string mainPath = Path.Combine(folder, "savegame.json");
                File.WriteAllText(mainPath, "{ this is not json");

                SaveData recovered = save.LoadGame();
                bool recoveredOk = recovered != null
                                   && recovered.petStats != null
                                   && recovered.petStats.PetName == "Mochi"
                                   && recovered.coins == 1300;
                results.Add(new CheckResult(
                    "Corrupted save recovers from backup",
                    recoveredOk,
                    recoveredOk ? "backup #1 restored" : "load did not restore Mochi/1300"));

                original.coins = 1400;
                save.SaveGame(original);
                original.coins = 1500;
                save.SaveGame(original);
                bool restore = save.RestoreFromBackup(1);
                SaveData fromBackup = save.CurrentSaveData;
                bool restoreOk = restore && fromBackup != null && fromBackup.coins >= 1400;
                results.Add(new CheckResult("RestoreFromBackup(1)", restoreOk, restoreOk ? $"coins={fromBackup.coins}" : "restore failed"));

                save.DeleteSaveData();
            }
            catch (Exception ex)
            {
                results.Add(new CheckResult("Save/load recovery", false, ex.Message));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        public static void CheckPetDnaHatching(List<CheckResult> results)
        {
            UnityEngine.Random.InitState(18);
            var seenSpecies = new HashSet<SpeciesType>();
            var seenFood = new HashSet<string>();
            var seenRarity = new HashSet<Rarity>();
            bool favoritesOk = true;
            foreach (EggTheme theme in Enum.GetValues(typeof(EggTheme)))
            {
                for (int i = 0; i < 8; i++)
                {
                    PetDNA dna = PetDNAGenerator.GenerateDNA(theme);
                    seenSpecies.Add(dna.Species);
                    seenRarity.Add(dna.Rarity);
                    seenFood.Add(dna.FavoriteFoodID);
                    if (!Contains(PetDNAGenerator.CatalogFavoriteFoodIds, dna.FavoriteFoodID) ||
                        !Contains(PetDNAGenerator.CatalogFavoriteToyIds, dna.FavoriteToyID))
                    {
                        favoritesOk = false;
                    }
                }
            }

            bool ok = favoritesOk && seenSpecies.Count >= 2 && seenRarity.Count >= 1 && seenFood.Count >= 2;
            results.Add(new CheckResult(
                "Hatching unique DNA / favorites",
                ok,
                $"species={seenSpecies.Count} rarities={seenRarity.Count} foods={seenFood.Count} favoritesInPool={favoritesOk}"));
        }

        public static void CheckFavoriteItemsExistInCatalog(List<CheckResult> results)
        {
            ItemDatabase db = ItemDatabase.EnsureInstance();
            bool ok = db != null;
            string missing = string.Empty;
            if (db != null)
            {
                foreach (string id in PetDNAGenerator.CatalogFavoriteFoodIds)
                {
                    if (db.GetItem(id) == null)
                    {
                        ok = false;
                        missing += id + " ";
                    }
                }

                foreach (string id in PetDNAGenerator.CatalogFavoriteToyIds)
                {
                    if (db.GetItem(id) == null)
                    {
                        ok = false;
                        missing += id + " ";
                    }
                }
            }

            results.Add(new CheckResult("Favorite IDs exist in ItemDatabase", ok, ok ? "catalog aligned" : "missing " + missing));
        }

        public static void CheckCareLocks(List<CheckResult> results)
        {
            var nightPlay = new PetStateMachine(PetStateType.Idle);
            bool playBlockedAtNight = !nightPlay.IsActionAllowed(PetActionType.Play, true, out string nightReason);

            var sleeping = new PetStateMachine(PetStateType.Sleeping);
            bool playBlockedAsleep = !sleeping.IsActionAllowed(PetActionType.Play, false, out string sleepReason);
            bool wakeAllowed = sleeping.IsActionAllowed(PetActionType.WakeUp, false, out _);

            var sick = new PetStateMachine(PetStateType.Sick);
            bool playBlockedSick = !sick.IsActionAllowed(PetActionType.Play, false, out string sickReason);

            bool ok = playBlockedAtNight && playBlockedAsleep && wakeAllowed && playBlockedSick
                      && !string.IsNullOrEmpty(nightReason)
                      && !string.IsNullOrEmpty(sleepReason)
                      && !string.IsNullOrEmpty(sickReason);
            results.Add(new CheckResult(
                "Care locks (night / sleep / sick)",
                ok,
                $"night='{nightReason}' sleep='{sleepReason}' sick='{sickReason}'"));
        }

        public static void CheckCarePreviews(List<CheckResult> results)
        {
            GameObject host = new GameObject("Verification_Care");
            host.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                CareActionHandler care = host.AddComponent<CareActionHandler>();
                StatModifiers feed = care.GetDefaultActionModifiers(CareActionType.Feed);
                StatModifiers play = care.GetDefaultActionModifiers(CareActionType.Play);
                bool ok = feed.hungerModifier > 0f && play.hungerModifier < 0f && play.happinessModifier > 0f && play.boredomModifier < 0f;
                results.Add(new CheckResult(
                    "Care hover previews (green/red deltas)",
                    ok,
                    $"feed hunger {feed.hungerModifier:+0;-0} play hunger {play.hungerModifier:+0;-0} happy {play.happinessModifier:+0;-0}"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        public static void CheckRoomSurfaceValidation(List<CheckResult> results)
        {
            GameObject host = new GameObject("Verification_Grid");
            host.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                PlacementGrid grid = host.AddComponent<PlacementGrid>();
                grid.InitializeGrid();
                Vector2Int size = Vector2Int.one;
                bool rugOnFloor = grid.IsValidPlacement(new Vector2Int(0, 0), size, DecorSurfaceType.Floor);
                bool rugOnWall = grid.IsValidPlacement(new Vector2Int(0, 6), size, DecorSurfaceType.Floor);
                bool paperOnWall = grid.IsValidPlacement(new Vector2Int(0, 6), size, DecorSurfaceType.Wall);
                bool paperOnFloor = grid.IsValidPlacement(new Vector2Int(0, 0), size, DecorSurfaceType.Wall);
                bool ok = rugOnFloor && !rugOnWall && paperOnWall && !paperOnFloor;
                results.Add(new CheckResult(
                    "Room surface validation",
                    ok,
                    $"floorRug={rugOnFloor} wallRug={rugOnWall} wallPaper={paperOnWall} floorPaper={paperOnFloor}"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        public static void CheckMinigamePayouts(List<CheckResult> results)
        {
            bool ok = true;
            string detail = string.Empty;
            MinigameType[] types = { MinigameType.ReactionTime, MinigameType.MemoryMatch, MinigameType.EndlessRunner };
            int[] diffs = { 1, 5 };
            for (int t = 0; t < types.Length; t++)
            {
                for (int d = 0; d < diffs.Length; d++)
                {
                    int difficulty = diffs[d];
                    int threshold = ThresholdOf(types[t], difficulty);
                    var pass = new MinigameResult
                    {
                        type = types[t],
                        minigameID = types[t].ToString(),
                        difficulty = difficulty,
                        score = threshold + 10,
                        passedThreshold = true
                    };
                    MinigamePayout.ApplyToResult(pass, 0);
                    if (pass.coinsEarned != MinigamePayout.MaxCoins(difficulty) || pass.xpEarned <= 0f || !pass.isNewRecord)
                    {
                        ok = false;
                        detail += $"{types[t]} d{difficulty} pass failed; ";
                    }

                    var fail = new MinigameResult
                    {
                        type = types[t],
                        minigameID = types[t].ToString(),
                        difficulty = difficulty,
                        score = Mathf.Max(0, threshold / 4),
                        passedThreshold = false
                    };
                    MinigamePayout.ApplyToResult(fail, 99999);
                    int expectedReduced = Mathf.Max(1, Mathf.RoundToInt(MinigamePayout.MaxCoins(difficulty) * 0.4f));
                    if (fail.coinsEarned != expectedReduced || fail.isNewRecord)
                    {
                        ok = false;
                        detail += $"{types[t]} d{difficulty} reduced failed; ";
                    }
                }
            }

            var abandoned = new MinigameResult { abandoned = true, difficulty = 5, score = 9000 };
            MinigamePayout.ApplyToResult(abandoned, 10);
            if (abandoned.coinsEarned != 0 || abandoned.xpEarned != 0f)
            {
                ok = false;
                detail += "abandon still paid; ";
            }

            results.Add(new CheckResult("Minigame payouts d1/d5", ok, ok ? "full vs 40% vs abandon" : detail));
        }

        public static void CheckLocalization(List<CheckResult> results)
        {
            string[] required =
            {
                "ui.close", "menu.new_game", "hud.feed", "hud.play", "window.Inventory", "window.Shop",
                "tutorial.welcome.title", "tutorial.feed.body", "tutorial.replay", "settings.tab.language"
            };

            bool keysOk = true;
            string missing = string.Empty;
            for (int i = 0; i < required.Length; i++)
            {
                if (!Localization.HasKey(required[i]))
                {
                    keysOk = false;
                    missing += required[i] + " ";
                }
            }

            GameLanguage previous = Localization.Language;
            bool translated = true;
            try
            {
                Localization.SetLanguage(GameLanguage.English);
                string en = Localization.Get("hud.feed");
                Localization.SetLanguage(GameLanguage.Italian);
                string it = Localization.Get("hud.feed");
                Localization.SetLanguage(GameLanguage.Spanish);
                string es = Localization.Get("hud.feed");
                Localization.SetLanguage(GameLanguage.French);
                string fr = Localization.Get("hud.feed");
                translated = en != it && en != es && en != fr && it != es;

                foreach (string key in Localization.Keys)
                {
                    Localization.SetLanguage(GameLanguage.Italian);
                    if (Localization.Get(key) == key)
                    {
                        translated = false;
                        missing += "empty:" + key + " ";
                    }
                }
            }
            finally
            {
                Localization.SetLanguage(previous);
            }

            results.Add(new CheckResult("Localization EN/IT/ES/FR", keysOk && translated, keysOk && translated ? "strings differ per language" : missing));
        }

        public static void CheckTutorialPersistence(List<CheckResult> results)
        {
            bool order = (int)TutorialStep.Welcome == 0
                         && TutorialStep.Feed == TutorialStep.Welcome + 2
                         && TutorialStep.Inventory == TutorialStep.Feed + 1
                         && TutorialStep.Shop == TutorialStep.InventoryWindow + 1
                         && TutorialStep.Complete == TutorialStep.ShopWindow + 1;

            var data = new SaveData();
            data.isTutorialCompleted = false;
            data.currentTutorialStep = (int)TutorialStep.Feed;
            string json = JsonUtility.ToJson(data);
            SaveData loaded = JsonUtility.FromJson<SaveData>(json);
            bool persist = loaded != null && !loaded.isTutorialCompleted && loaded.currentTutorialStep == (int)TutorialStep.Feed;
            results.Add(new CheckResult("Tutorial step persistence", order && persist, $"step={loaded?.currentTutorialStep}"));
        }

        public static void CheckSessionBootstrap(List<CheckResult> results)
        {
            GameObject host = new GameObject("Verification_GameManager");
            host.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                GameManager manager = host.AddComponent<GameManager>();
                manager.InitializeSession();
                bool ok = GameManager.Instance != null
                          && SaveManager.Instance != null
                          && SettingsManager.Instance != null
                          && UIManager.Instance != null
                          && TutorialManager.Instance != null
                          && manager.CurrentState == GameState.MainMenu;
                results.Add(new CheckResult(
                    "Play-mode bootstrap (managers + main menu)",
                    ok,
                    ok ? "GameManager reached MainMenu" : $"state={manager.CurrentState}"));
            }
            catch (Exception ex)
            {
                results.Add(new CheckResult("Play-mode bootstrap", false, ex.Message));
            }
            finally
            {
                CleanupSpawnedManagers(host);
            }
        }

        #endregion

        #region Helpers

        private static PetStats FreshStats()
        {
            return new PetStats
            {
                Hunger = 100f,
                Energy = 100f,
                Happiness = 100f,
                Hygiene = 100f,
                Boredom = 0f,
                Health = 100f
            };
        }

        private static int ThresholdOf(MinigameType type, int difficulty)
        {
            switch (type)
            {
                case MinigameType.ReactionTime: return ReactionTimeGame.GetScoreThreshold(difficulty);
                case MinigameType.MemoryMatch: return MemoryMatchGame.GetScoreThreshold(difficulty);
                case MinigameType.EndlessRunner: return EndlessRunnerGame.GetScoreThreshold(difficulty);
                default: return 0;
            }
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value) return true;
            }

            return false;
        }

        private static bool Nearly(float a, float b)
        {
            return Mathf.Abs(a - b) < 0.05f;
        }

        private static void CleanupSpawnedManagers(GameObject host)
        {
            DestroyIfPresent(TutorialManager.Instance);
            DestroyIfPresent(UIManager.Instance);
            DestroyIfPresent(CareActionHandler.Instance);
            DestroyIfPresent(PetController.Instance);
            DestroyIfPresent(ShopManager.Instance);
            DestroyIfPresent(InventoryManager.Instance);
            DestroyIfPresent(MinigameManager.Instance);
            DestroyIfPresent(AchievementManager.Instance);
            DestroyIfPresent(SeasonalEventManager.Instance);
            DestroyIfPresent(DailyRewardManager.Instance);
            DestroyIfPresent(EconomyManager.Instance);
            DestroyIfPresent(TimeManager.Instance);
            DestroyIfPresent(AudioManager.Instance);
            DestroyIfPresent(SettingsManager.Instance);
            DestroyIfPresent(SaveManager.Instance);
            DestroyIfPresent(GameManager.Instance);

            EventSystem eventSystem = Object.FindObjectOfType<EventSystem>();
            if (eventSystem != null)
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }

            if (host != null)
            {
                Object.DestroyImmediate(host);
            }
        }

        private static void DestroyIfPresent(Component component)
        {
            if (component != null)
            {
                Object.DestroyImmediate(component.gameObject);
            }
        }

        #endregion
    }
}
