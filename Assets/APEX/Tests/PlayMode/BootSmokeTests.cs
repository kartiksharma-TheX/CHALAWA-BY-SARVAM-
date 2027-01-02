using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Apex.Tests
{
    /// <summary>
    /// Boot smoke test — the loading-forever hang (P0) must never regress.
    /// Loads the procedurally generated Bootstrap scene in a real play session
    /// and fails if the game does not reach MainMenu within a generous budget,
    /// or if Bootstrap shows its hard-error banner. Best-effort screenshot of
    /// the reached screen is written to the repo root for CI artifact upload.
    ///
    /// Scenes must exist before this test runs: CI executes
    /// Apex.Editor.ApexEditorTools.PrepareBootSmokeTest first (BuildScenes + URP + import fixes).
    ///
    /// The assembly targets all platforms (NOT Editor-only): Unity Test
    /// Framework classifies platform assemblies as Play Mode tests by default,
    /// and the installed test-framework 1.4.5 has no RequirePlayMode attribute
    /// to override an Editor-only classification.
    /// </summary>
    public class BootSmokeTests
    {
        [UnityTest]
        public IEnumerator Bootstrap_ReachesMainMenu_WithoutHang()
        {
            SceneManager.LoadScene("Bootstrap");

            const float budgetSeconds = 30f;
            float deadline = Time.realtimeSinceStartup + budgetSeconds;
            bool reached = false;
            string failBanner = null;
            int frame = 0;

            while (Time.realtimeSinceStartup < deadline)
            {
                frame++;
                yield return null;

                if (SceneManager.GetActiveScene().name == "MainMenu")
                {
                    reached = true;
                    break;
                }

                if (frame % 15 == 0)
                {
                    foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None))
                    {
                        if (t == null) continue;
                        if (t.text.Contains("BOOT FAILED") || t.text.Contains("LOAD FAILED") || t.text.Contains("FORCED MENU LOAD"))
                        {
                            failBanner = t.text;
                            break;
                        }
                    }
                    if (failBanner != null) break;
                }
            }

            // Let the menu build (and its first frame render logically) before checking.
            if (reached) yield return new WaitForSecondsRealtime(2f);
            // No screenshot: the pruned built-in module list has no screencapture
            // module, and headless (-nographics) captures would be blank anyway.

            Assert.IsNull(failBanner, "Bootstrap showed a hard-error banner instead of reaching the menu:\n" + failBanner);
            Assert.IsTrue(reached, $"Bootstrap did not reach MainMenu within {budgetSeconds}s — the loading-forever hang is present.");
        }
    }
}
