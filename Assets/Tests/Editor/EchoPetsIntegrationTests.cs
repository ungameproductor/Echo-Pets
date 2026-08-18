using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using EchoPets.Core;
using EchoPets.Verification;

namespace EchoPets.Tests
{
    /// <summary>
    /// Step 18 Edit Mode integration suite. Run from Test Runner or Echo Pets > Run Verification.
    /// </summary>
    public class EchoPetsIntegrationTests
    {
        private Scene _previous;
        private Scene _scratch;

        [SetUp]
        public void SetUp()
        {
            _previous = EditorSceneManager.GetActiveScene();
            _scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(_scratch);
        }

        [TearDown]
        public void TearDown()
        {
            if (_scratch.IsValid())
            {
                EditorSceneManager.CloseScene(_scratch, true);
            }

            if (_previous.IsValid())
            {
                EditorSceneManager.SetActiveScene(_previous);
            }
        }

        [Test]
        public void OfflineFourHoursDecaysStats()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckOfflineFourHours(results);
            AssertPassed(results);
        }

        [Test]
        public void OfflineTwelveHoursIsCappedAtEight()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckOfflineCap(results);
            AssertPassed(results);
        }

        [Test]
        public void ClockRollbackDoesNotApplyNegativeDecay()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckClockRollback(results);
            AssertPassed(results);
        }

        [Test]
        public void CorruptedSaveRecoversFromBackup()
        {
            var results = new List<CheckResult>();
            string folder = Path.Combine(Path.GetTempPath(), "EchoPetsSaveCheck_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string previous = SaveManager.EditorSaveFolderOverride;
            SaveManager.EditorSaveFolderOverride = folder;
            try
            {
                VerificationSuite.CheckSaveRoundTripAndBackupRecovery(results, folder);
                AssertPassed(results);
            }
            finally
            {
                SaveManager.EditorSaveFolderOverride = previous;
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void HatchingProducesCatalogFavoritesAndVariety()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckPetDnaHatching(results);
            VerificationSuite.CheckFavoriteItemsExistInCatalog(results);
            AssertPassed(results);
        }

        [Test]
        public void CareActionsBlockedWhenSleepingSickOrNight()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckCareLocks(results);
            VerificationSuite.CheckCarePreviews(results);
            AssertPassed(results);
        }

        [Test]
        public void FloorAndWallPlacementRejectMismatchedSurfaces()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckRoomSurfaceValidation(results);
            AssertPassed(results);
        }

        [Test]
        public void MinigamesPayFullReducedAndZeroOnAbandon()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckMinigamePayouts(results);
            AssertPassed(results);
        }

        [Test]
        public void LocalizationCoversEnItEsFr()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckLocalization(results);
            AssertPassed(results);
        }

        [Test]
        public void TutorialProgressSerializesOnSaveData()
        {
            var results = new List<CheckResult>();
            VerificationSuite.CheckTutorialPersistence(results);
            AssertPassed(results);
        }

        [Test]
        public void FullVerificationSuitePasses()
        {
            var results = VerificationSuite.RunAll();
            Assert.IsTrue(VerificationSuite.AllPassed(results), VerificationSuite.FormatReport(results));
        }

        private static void AssertPassed(List<CheckResult> results)
        {
            Assert.IsTrue(VerificationSuite.AllPassed(results), VerificationSuite.FormatReport(results));
        }
    }
}
