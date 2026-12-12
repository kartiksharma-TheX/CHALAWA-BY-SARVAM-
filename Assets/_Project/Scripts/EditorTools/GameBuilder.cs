using System.IO;
using Chhalawa.Audio;
using Chhalawa.Core;
using Chhalawa.Player;
using Chhalawa.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Turns the scaffold into a playable build, from code, with no manual editor work:
    /// URP asset, player prefab, UI canvas, dialogue assets, Chapter 1 wiring, audio, build settings.
    /// Called by BuildSceneSetup before every player build.
    /// </summary>
    public static class GameBuilder
    {
        const string UrpDir = "Assets/_Project/Settings/URP";
        const string BootstrapScene = "Assets/_Project/Scenes/Bootstrap/Bootstrap.unity";

        public static void Prepare()
        {
            EnsureUrp();

            // Scenes and prefabs
            SliceScaffolder.Build();
            DialogueCsvImporter.Import();
            Chapter1Builder.Build();
            SceneBootstrapper.Create();

            WireAudio();
            OrderBuildScenes();
            FixVisuals();
            ApplyTextures();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GameBuilder] project prepared for a player build.");
        }

        static void EnsureUrp()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpDir + "/ChhalawaURP.asset");
            if (existing == null)
            {
                if (!AssetDatabase.IsValidFolder(UrpDir))
                {
                    Directory.CreateDirectory(UrpDir);
                    AssetDatabase.Refresh();
                }

                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "ChhalawaRenderer";
                AssetDatabase.CreateAsset(rendererData, UrpDir + "/ChhalawaRenderer.asset");

                existing = UniversalRenderPipelineAsset.Create(rendererData);
                existing.name = "ChhalawaURP";
                AssetDatabase.CreateAsset(existing, UrpDir + "/ChhalawaURP.asset");
                Debug.Log("[GameBuilder] created the URP asset.");
            }

            GraphicsSettings.defaultRenderPipeline = existing;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = existing;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
        }

        static void WireAudio()
        {
            var scene = EditorSceneManager.OpenScene(BootstrapScene, OpenSceneMode.Single);

            var systems = GameObject.Find("Systems");
            if (systems == null) systems = new GameObject("Systems");

            var director = systems.GetComponent<AudioDirector>();
            if (director == null) director = systems.AddComponent<AudioDirector>();

            var so = new SerializedObject(director);
            SetClip(so, "_exploreBed", "Assets/_Project/Audio/Music/mansion_drone.ogg");
            SetClip(so, "_tensionBed", "Assets/_Project/Audio/Music/tension_mid.ogg");
            SetClip(so, "_chaseBed", "Assets/_Project/Audio/Music/chase.ogg");
            SetClip(so, "_ambience", "Assets/_Project/Audio/Music/forest_night.ogg");
            SetClipArray(so, "_snowSteps", new[]
            {
                "Assets/_Project/Audio/footstep_snow_01.wav",
                "Assets/_Project/Audio/footstep_snow_02.wav",
                "Assets/_Project/Audio/footstep_snow_03.wav"
            });
            SetClipArray(so, "_woodSteps", new[]
            {
                "Assets/_Project/Audio/footstep_wood_01.wav",
                "Assets/_Project/Audio/footstep_wood_02.wav"
            });
            SetClipArray(so, "_slateSteps", new[]
            {
                "Assets/_Project/Audio/footstep_slate_01.wav",
                "Assets/_Project/Audio/footstep_slate_02.wav"
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            // Player footsteps into the audio director
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var controller = player.GetComponent<FirstPersonController>();
                if (controller != null)
                {
                    var playerSo = new SerializedObject(controller);
                    var cam = playerSo.FindProperty("_camera");
                    if (cam != null && cam.objectReferenceValue == null)
                    {
                        var child = player.transform.Find("Camera");
                        if (child != null) cam.objectReferenceValue = child;
                    }
                    playerSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Boot flow: bootstrap scene hands over to Chapter 1.
            var boot = GameObject.Find("GameBootstrap");
            if (boot != null && boot.GetComponent<BootFlow>() == null)
                boot.AddComponent<BootFlow>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameBuilder] audio wired into the bootstrap scene.");
        }

        static void SetClip(SerializedObject so, string field, string path)
        {
            var prop = so.FindProperty(field);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (prop != null && clip != null) prop.objectReferenceValue = clip;
            else if (clip == null) Debug.LogWarning($"[GameBuilder] clip not found: {path}");
        }

        static void SetClipArray(SerializedObject so, string field, string[] paths)
        {
            var prop = so.FindProperty(field);
            if (prop == null) return;

            prop.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
        }

        /// <summary>
        /// A generated project has no skybox and no ambient set, so the camera clears to black and the
        /// phone shows an empty screen. This gives every scene a visible background, a lit ground
        /// material and an on-device readout.
        /// </summary>
        static void FixVisuals()
        {
            var sky = new Color(0.55f, 0.62f, 0.72f);

            foreach (var path in new[]
            {
                BootstrapScene,
                "Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity"
            })
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                RenderSettings.skybox = null;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = sky;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.012f;

                foreach (var cam in Object.FindObjectsOfType<Camera>())
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = sky;
                    cam.farClipPlane = 200f;
                }

                var ground = GameObject.Find("Ground_Snow_Graybox");
                if (ground != null)
                {
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.color = new Color(0.86f, 0.89f, 0.94f);
                    ground.GetComponent<Renderer>().sharedMaterial = mat;
                }

                foreach (var box in new[] { "Ch01_Bus", "Ch01_Roadblock", "Ch01_Dhaba", "Ch01_ForestGate", "Ch01_MansionFacade" })
                {
                    var go = GameObject.Find(box);
                    if (go == null) continue;
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.color = new Color(0.42f, 0.36f, 0.30f);
                    go.GetComponent<Renderer>().sharedMaterial = mat;
                }

                if (GameObject.Find("DebugHud") == null)
                {
                    var hud = new GameObject("DebugHud");
                    hud.AddComponent<Chhalawa.UI.DebugHud>();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[GameBuilder] visuals fixed: sky colour, ground and box materials, debug HUD.");
        }

        /// <summary>Puts the generated PBR sets on the Chapter 1 graybox so the build is not flat colour.</summary>
        static void ApplyTextures()
        {
            const string texDir = "Assets/_Project/Art/Textures";
            const string matDir = "Assets/_Project/Art/Materials/Generated";

            if (!AssetDatabase.IsValidFolder(matDir))
            {
                Directory.CreateDirectory(matDir);
                AssetDatabase.Refresh();
            }

            var map = new (string objectName, string texture)[]
            {
                ("Ground_Snow_Graybox", "snow_deep"),
                ("Ch01_Bus", "timber_deodar"),
                ("Ch01_Roadblock", "stone_rubble"),
                ("Ch01_Dhaba", "timber_deodar"),
                ("Ch01_ForestGate", "timber_deodar"),
                ("Ch01_MansionFacade", "slate_roof")
            };

            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity", OpenSceneMode.Single);
            int applied = 0;

            foreach (var entry in map)
            {
                var go = GameObject.Find(entry.objectName);
                if (go == null) continue;

                string albedoPath = $"{texDir}/{entry.texture}_albedo.png";
                string normalPath = $"{texDir}/{entry.texture}_normal.png";
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (albedo == null) continue;

                string matPath = $"{matDir}/M_{entry.texture}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.SetTexture("_BaseMap", albedo);
                    var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    mat.SetFloat("_Smoothness", entry.texture == "snow_deep" ? 0.15f : 0.3f);
                    AssetDatabase.CreateAsset(mat, matPath);
                }

                var renderer = go.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = mat;
                applied++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[GameBuilder] textures applied to {applied} objects.");
        }

        static void OrderBuildScenes()
        {
            var order = new[]
            {
                BootstrapScene,
                "Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity",
                "Assets/_Project/Scenes/Ch02/Ch02_Mansion.unity",
                "Assets/_Project/Scenes/Ch03/Ch03_TimeShift.unity",
                "Assets/_Project/Scenes/Ch04/Ch04_ChaarDeewar.unity",
                "Assets/_Project/Scenes/Ch05/Ch05_Obri.unity"
            };

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var path in order)
                if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));

            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log($"[GameBuilder] {list.Count} scenes in Build Settings.");
        }
    }
}
