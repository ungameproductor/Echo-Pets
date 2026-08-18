using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EchoPets.Verification;

namespace EchoPets.EditorTools
{
    public static class EchoPetsVerificationMenu
    {
        [MenuItem("Echo Pets/Run Verification (Step 18)")]
        public static void RunVerification()
        {
            Scene previous = EditorSceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scratch);
            try
            {
                var results = VerificationSuite.RunAll();
                string report = VerificationSuite.FormatReport(results);
                if (VerificationSuite.AllPassed(results))
                {
                    Debug.Log("[Echo Pets] Verification passed.\n" + report);
                    EditorUtility.DisplayDialog("Echo Pets — Verification", report, "OK");
                }
                else
                {
                    Debug.LogError("[Echo Pets] Verification failed.\n" + report);
                    EditorUtility.DisplayDialog("Echo Pets — Verification failed", report, "OK");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scratch, true);
                if (previous.IsValid())
                {
                    EditorSceneManager.SetActiveScene(previous);
                }
            }
        }
    }
}
