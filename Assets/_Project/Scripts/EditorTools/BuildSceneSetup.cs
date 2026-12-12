using Chhalawa.EditorTools;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Runs immediately before any player build and makes sure the scenes and Build Settings exist.
    /// This is why the repository does not need a committed .unity file: the scene is generated
    /// from code in the same editor process that builds the player, so CI gets a buildable project
    /// without anyone opening the editor.
    /// </summary>
    public class BuildSceneSetup : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            Debug.Log($"[Build] preparing scenes for {report.summary.platform}");
            SceneBootstrapper.Create();

            if (EditorBuildSettings.scenes == null || EditorBuildSettings.scenes.Length == 0)
                Debug.LogError("[Build] no scenes in Build Settings after setup; the player will be empty.");
        }
    }
}
