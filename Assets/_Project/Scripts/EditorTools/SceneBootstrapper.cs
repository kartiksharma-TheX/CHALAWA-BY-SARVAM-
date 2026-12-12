using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Creates the chapter scenes that do not exist yet, each with a light, fog and the systems
    /// the chapter needs. Menu: CHHALAWA/Create Missing Chapter Scenes.
    /// </summary>
    public static class SceneBootstrapper
    {
        const string SceneDir = "Assets/_Project/Scenes";

        static readonly Dictionary<string, string> Chapters = new Dictionary<string, string>
        {
            { "Ch02_Mansion", "Ch02" },
            { "Ch03_TimeShift", "Ch03" },
            { "Ch04_ChaarDeewar", "Ch04" },
            { "Ch05_Obri", "Ch05" }
        };

        [MenuItem("CHHALAWA/Create Missing Chapter Scenes")]
        public static void Create()
        {
            var created = new List<string>();

            foreach (var pair in Chapters)
            {
                string folder = $"{SceneDir}/{pair.Value}";
                string path = $"{folder}/{pair.Key}.unity";

                if (File.Exists(path)) continue;
                if (!AssetDatabase.IsValidFolder(folder)) Directory.CreateDirectory(folder);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 0.35f;
                light.color = new Color(0.68f, 0.76f, 0.95f);
                lightGo.transform.rotation = Quaternion.Euler(24f, -42f, 0f);

                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.58f, 0.63f, 0.72f);
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.03f;

                var systems = new GameObject("Systems");
                systems.AddComponent<Chhalawa.Narrative.DialogueRunner>();
                systems.AddComponent<Chhalawa.AI.TensionDirector>();

                EditorSceneManager.SaveScene(scene, path);
                created.Add(path);
            }

            if (created.Count == 0)
            {
                Debug.Log("[Scenes] all chapter scenes already exist.");
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var path in created)
                if (!scenes.Exists(s => s.path == path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Scenes] created {created.Count}: {string.Join(", ", created)}");
        }
    }
}
