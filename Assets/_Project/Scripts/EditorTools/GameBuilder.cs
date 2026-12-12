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

        public static string BuildStamp { get; private set; } = "0.0.0";

        public static void Prepare()
        {
            StampVersion();
            EnsureUrp();

            // Scenes and prefabs
            SliceScaffolder.Build();
            DialogueCsvImporter.Import();
            Chapter1Builder.Build();
            SceneBootstrapper.Create();
            BuildMenuScene();       // before the build order, so the menu is scene 0

            WireAudio();
            FixVisuals();
            ApplyTextures();
            PlaceMeshes();
            BuildReplayPanel();
            BuildMaterialLibrary();
            PopulateChapters();
            WireChapterAudio();
            OrderBuildScenes();     // last, so it sees every scene that was just created

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GameBuilder] project prepared for a player build.");
        }

        /// <summary>
        /// Every build gets a new version code and a visible stamp. Without this Android treats two
        /// builds as the same app and the phone keeps running the old one.
        /// </summary>
        static void StampVersion()
        {
            int previous = PlayerSettings.Android.bundleVersionCode;
            int next = Mathf.Max(previous + 1, 1);

            BuildStamp = $"0.1.{next}";
            PlayerSettings.bundleVersion = BuildStamp;
            PlayerSettings.Android.bundleVersionCode = next;
            PlayerSettings.productName = "CHHALAWA";

            AssetDatabase.SaveAssets();
            Debug.Log($"[GameBuilder] build stamp {BuildStamp} (versionCode {next})");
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
            var canvas = GameObject.Find("SubtitleCanvas");
            if (canvas != null && canvas.GetComponent<Chhalawa.UI.PersistentObject>() == null)
                canvas.AddComponent<Chhalawa.UI.PersistentObject>();

            // The menu scene owns the entry point now, so BootFlow is removed if a previous build added it.
            var boot = GameObject.Find("GameBootstrap");
            if (boot != null)
            {
                var flow = boot.GetComponent<BootFlow>();
                if (flow != null) Object.DestroyImmediate(flow);
            }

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

        /// <summary>Real geometry in Chapter 1: a Kath-Kuni courtyard, deodar trees, snow banks.</summary>
        static void PlaceMeshes()
        {
            ProceduralMeshKit.GenerateAll();

            var wall = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/KathKuniWall_4m.asset");
            var tree = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/DeodarTree_LOD0.asset");
            var bank = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/SnowBank_3m.asset");

            if (wall == null || tree == null)
            {
                Debug.LogWarning("[GameBuilder] mesh kit produced no meshes; skipping placement.");
                return;
            }

            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity", OpenSceneMode.Single);

            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_stone_rubble.mat");
            var timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_timber_deodar.mat");
            var snow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_snow_deep.mat");

            var root = GameObject.Find("GeneratedGeometry");
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("GeneratedGeometry");

            // Courtyard: four walls forming a 12 x 12 m enclosure in front of the mansion.
            var centre = new Vector3(-14f, 0f, 44f);
            for (int i = 0; i < 3; i++)
            {
                Spawn(wall, stone, root.transform, centre + new Vector3(-6f + i * 4f, 0f, -6f), Quaternion.identity, "Wall_N" + i);
                Spawn(wall, stone, root.transform, centre + new Vector3(-6f + i * 4f, 0f, 6f), Quaternion.Euler(0, 180, 0), "Wall_S" + i);
            }
            for (int i = 0; i < 3; i++)
            {
                Spawn(wall, stone, root.transform, centre + new Vector3(-6f, 0f, -4f + i * 4f), Quaternion.Euler(0, 90, 0), "Wall_W" + i);
                Spawn(wall, stone, root.transform, centre + new Vector3(6f, 0f, -4f + i * 4f), Quaternion.Euler(0, -90, 0), "Wall_E" + i);
            }

            // Deodar line along the forest path.
            for (int i = 0; i < 10; i++)
            {
                float z = 26f + i * 3.2f;
                float x = (i % 2 == 0) ? -3.2f : 3.4f;
                Spawn(tree, timber, root.transform, new Vector3(x, 0f, z), Quaternion.Euler(0, i * 37f, 0), "Deodar_" + i);
            }

            // Snow banks at the path edges.
            for (int i = 0; i < 6; i++)
                Spawn(bank, snow, root.transform, new Vector3((i % 2 == 0) ? -5f : 5.2f, 0f, 22f + i * 5f), Quaternion.Euler(0, i * 61f, 0), "Bank_" + i);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameBuilder] placed courtyard walls, deodar line and snow banks.");
        }

        static void Spawn(Mesh mesh, Material mat, Transform parent, Vector3 pos, Quaternion rot, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            else renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        /// <summary>Three-question interrogation panel, wired to the Replay Test on the forest gate door.</summary>
        static void BuildReplayPanel()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity", OpenSceneMode.Single);

            var old = GameObject.Find("ReplayPanel");
            if (old != null) Object.DestroyImmediate(old);

            var canvasGo = new GameObject("ReplayPanel");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var questionGo = new GameObject("QuestionText");
            questionGo.transform.SetParent(canvasGo.transform, false);
            var questionText = questionGo.AddComponent<UnityEngine.UI.Text>();
            questionText.font = font;
            questionText.fontSize = 34;
            questionText.color = Color.white;
            questionText.alignment = TextAnchor.UpperCenter;
            questionText.text = "Sawal baaki: 3";
            var qr = questionText.rectTransform;
            qr.anchorMin = new Vector2(0.1f, 0.78f); qr.anchorMax = new Vector2(0.9f, 0.95f);
            qr.offsetMin = Vector2.zero; qr.offsetMax = Vector2.zero;

            var statusGo = new GameObject("StatusText");
            statusGo.transform.SetParent(canvasGo.transform, false);
            var statusText = statusGo.AddComponent<UnityEngine.UI.Text>();
            statusText.font = font;
            statusText.fontSize = 28;
            statusText.color = new Color(1f, 0.85f, 0.4f);
            statusText.alignment = TextAnchor.LowerCenter;
            var sr = statusText.rectTransform;
            sr.anchorMin = new Vector2(0.1f, 0.2f); sr.anchorMax = new Vector2(0.9f, 0.3f);
            sr.offsetMin = Vector2.zero; sr.offsetMax = Vector2.zero;

            var buttons = new UnityEngine.UI.Button[3];
            for (int i = 0; i < 3; i++)
            {
                var btnGo = new GameObject("Question" + i);
                btnGo.transform.SetParent(canvasGo.transform, false);
                var image = btnGo.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(0.15f, 0.15f, 0.18f, 0.9f);
                buttons[i] = btnGo.AddComponent<UnityEngine.UI.Button>();

                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(btnGo.transform, false);
                var label = labelGo.AddComponent<UnityEngine.UI.Text>();
                label.font = font;
                label.fontSize = 26;
                label.color = Color.white;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = i == 0 ? "Tara kaunsa gaana gaati thi?" :
                             i == 1 ? "Aaj kaun sa din hai?" :
                                      "Main abhi kya pehen ke hoon?";
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero; lr.offsetMax = Vector2.zero;

                var br = btnGo.GetComponent<RectTransform>();
                br.anchorMin = new Vector2(0.08f, 0.42f - i * 0.11f);
                br.anchorMax = new Vector2(0.92f, 0.51f - i * 0.11f);
                br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            }

            var panel = canvasGo.AddComponent<Chhalawa.UI.ReplayTestPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_root").objectReferenceValue = canvasGo;
            so.FindProperty("_questionText").objectReferenceValue = questionText;
            so.FindProperty("_statusText").objectReferenceValue = statusText;

            var encounter = Object.FindObjectOfType<Chhalawa.AI.ReplayTest>();
            if (encounter != null) so.FindProperty("_encounter").objectReferenceValue = encounter;

            var buttonsProp = so.FindProperty("_questionButtons");
            if (buttonsProp != null)
            {
                buttonsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    buttonsProp.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            }

            var questionsProp = so.FindProperty("_questions");
            if (questionsProp != null)
            {
                questionsProp.arraySize = 3;
                string[] ids = { "SAFE_TARA_SONG", "TRAP_WHAT_DAY", "TRAP_WHAT_AM_I_WEARING" };
                string[] texts =
                {
                    "Tara kaunsa gaana gaati thi?",
                    "Aaj kaun sa din hai?",
                    "Main abhi kya pehen ke hoon?"
                };
                for (int i = 0; i < 3; i++)
                {
                    var el = questionsProp.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("Id").stringValue = ids[i];
                    el.FindPropertyRelative("Hindi").stringValue = texts[i];
                    el.FindPropertyRelative("Hinglish").stringValue = texts[i];
                    el.FindPropertyRelative("English").stringValue = texts[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameBuilder] replay panel built and wired.");
        }

        /// <summary>Main menu scene: New Game, Continue, Chapters, Quit. This is the app's first scene.</summary>
        static void BuildMenuScene()
        {
            const string path = "Assets/_Project/Scenes/Menu/Menu.unity";
            Directory.CreateDirectory("Assets/_Project/Scenes/Menu");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("MenuCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.08f, 0.10f);
            camGo.transform.position = new Vector3(0f, 1.6f, -6f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);

            var bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<Chhalawa.Boot.GameBootstrap>();

            var systems = new GameObject("Systems");
            systems.AddComponent<Chhalawa.Audio.AudioDirector>();

            var canvasGo = new GameObject("MenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(canvasGo.transform, false);
            var title = titleGo.AddComponent<UnityEngine.UI.Text>();
            title.font = font;
            title.fontSize = 64;
            title.color = new Color(0.86f, 0.16f, 0.16f);
            title.alignment = TextAnchor.MiddleCenter;
            title.text = "CHHALAWA";
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0.1f, 0.72f); tr.anchorMax = new Vector2(0.9f, 0.88f);
            tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;

            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(canvasGo.transform, false);
            var sub = subGo.AddComponent<UnityEngine.UI.Text>();
            sub.font = font;
            sub.fontSize = 30;
            sub.color = new Color(0.75f, 0.78f, 0.85f);
            sub.alignment = TextAnchor.MiddleCenter;
            sub.text = "Barf Ke Neeche";
            var subr = sub.rectTransform;
            subr.anchorMin = new Vector2(0.1f, 0.66f); subr.anchorMax = new Vector2(0.9f, 0.73f);
            subr.offsetMin = Vector2.zero; subr.offsetMax = Vector2.zero;

            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var menu = canvasGo.AddComponent<Chhalawa.UI.MenuController>();

            string[] labels = { "Naya khel", "Jari rakho", "Chapter chuno", "Band karo" };
            var buttons = new UnityEngine.UI.Button[4];

            for (int i = 0; i < labels.Length; i++)
            {
                var btnGo = new GameObject("Button_" + i);
                btnGo.transform.SetParent(canvasGo.transform, false);

                var image = btnGo.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(0.14f, 0.14f, 0.17f, 0.95f);

                buttons[i] = btnGo.AddComponent<UnityEngine.UI.Button>();

                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(btnGo.transform, false);
                var label = labelGo.AddComponent<UnityEngine.UI.Text>();
                label.font = font;
                label.fontSize = 32;
                label.color = Color.white;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = labels[i];
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero; lr.offsetMax = Vector2.zero;

                var br = btnGo.GetComponent<RectTransform>();
                br.anchorMin = new Vector2(0.18f, 0.46f - i * 0.085f);
                br.anchorMax = new Vector2(0.82f, 0.53f - i * 0.085f);
                br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            }

            buttons[0].onClick.AddListener(menu.NewGame);
            buttons[1].onClick.AddListener(menu.ContinueGame);
            buttons[2].onClick.AddListener(menu.OpenChapters);
            buttons[3].onClick.AddListener(menu.Quit);

            var buildGo = new GameObject("BuildLabel");
            buildGo.transform.SetParent(canvasGo.transform, false);
            var buildText = buildGo.AddComponent<UnityEngine.UI.Text>();
            buildText.font = font;
            buildText.fontSize = 40;
            buildText.color = new Color(1f, 0.85f, 0.2f);
            buildText.alignment = TextAnchor.UpperCenter;
            buildText.text = "BUILD " + BuildStamp;
            var br2 = buildText.rectTransform;
            br2.anchorMin = new Vector2(0.1f, 0.90f); br2.anchorMax = new Vector2(0.9f, 0.98f);
            br2.offsetMin = Vector2.zero; br2.offsetMax = Vector2.zero;

            var noteGo = new GameObject("Note");
            noteGo.transform.SetParent(canvasGo.transform, false);
            var note = noteGo.AddComponent<UnityEngine.UI.Text>();
            note.font = font;
            note.fontSize = 22;
            note.color = new Color(0.55f, 0.58f, 0.64f);
            note.alignment = TextAnchor.LowerCenter;
            note.text = "Free. Offline. No ads.";
            var nr = note.rectTransform;
            nr.anchorMin = new Vector2(0.1f, 0.04f); nr.anchorMax = new Vector2(0.9f, 0.10f);
            nr.offsetMin = Vector2.zero; nr.offsetMax = Vector2.zero;

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[GameBuilder] menu scene built.");
        }

        /// <summary>Every chapter gets its own bed, so the score changes when the chapter does.</summary>
        /// <summary>
        /// Gives Chapters 2 to 5 the same treatment as Chapter 1: a walkable room built from the mesh kit,
        /// a player, a replay door and the debug HUD. No chapter is an empty scene any more.
        /// </summary>
        /// <summary>
        /// One URP material per generated PBR set, and one visible object using each of them in every
        /// chapter. A texture that no material references is stripped from the build, so wiring the
        /// library into the scenes is what actually makes the content ship.
        /// </summary>
        static void BuildMaterialLibrary()
        {
            const string texDir = "Assets/_Project/Art/Textures";
            const string matDir = "Assets/_Project/Art/Materials/Library";

            if (!AssetDatabase.IsValidFolder(matDir))
            {
                Directory.CreateDirectory(matDir);
                AssetDatabase.Refresh();
            }

            var albedos = Directory.GetFiles(texDir, "*_albedo.png");
            int made = 0;

            foreach (var albedoPath in albedos)
            {
                string name = Path.GetFileName(albedoPath).Replace("_albedo.png", "");
                string matPath = $"{matDir}/M_{name}.mat";

                var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (existing != null) { made++; continue; }

                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (albedo == null) continue;

                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetTexture("_BaseMap", albedo);

                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/{name}_normal.png");
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }

                mat.SetFloat("_Smoothness", name.Contains("snow") || name.Contains("ice") ? 0.15f : 0.3f);
                AssetDatabase.CreateAsset(mat, matPath);
                made++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[GameBuilder] material library: {made} materials.");
        }

        static void PopulateChapters()
        {
            var wall = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/KathKuniWall_4m.asset");
            var beam = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/WoodBeam_3m.asset");
            var bank = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/SnowBank_3m.asset");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/ReplayDoor.prefab");

            if (wall == null || playerPrefab == null)
            {
                Debug.LogWarning("[GameBuilder] chapter population skipped: mesh kit or player prefab missing.");
                return;
            }

            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_stone_rubble.mat");
            var timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_timber_deodar.mat");
            var snow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Generated/M_snow_deep.mat");

            var chapters = new[]
            {
                "Assets/_Project/Scenes/Ch02/Ch02_Mansion.unity",
                "Assets/_Project/Scenes/Ch03/Ch03_TimeShift.unity",
                "Assets/_Project/Scenes/Ch04/Ch04_ChaarDeewar.unity",
                "Assets/_Project/Scenes/Ch05/Ch05_Obri.unity"
            };

            int done = 0;

            foreach (var path in chapters)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                var old = GameObject.Find("GeneratedGeometry");
                if (old != null) Object.DestroyImmediate(old);
                var root = new GameObject("GeneratedGeometry");

                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground_Snow_Graybox";
                ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = new Vector3(2f, 1f, 2f);
                if (snow != null) ground.GetComponent<Renderer>().sharedMaterial = snow;

                // A 16 x 16 m room: four walls per side, two walls deep.
                for (int side = 0; side < 4; side++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float offset = -6f + i * 4f;
                        Vector3 pos;
                        Quaternion rot;

                        switch (side)
                        {
                            case 0: pos = new Vector3(offset, 0f, 8f); rot = Quaternion.Euler(0, 180, 0); break;
                            case 1: pos = new Vector3(offset, 0f, -8f); rot = Quaternion.identity; break;
                            case 2: pos = new Vector3(-8f, 0f, offset); rot = Quaternion.Euler(0, 90, 0); break;
                            default: pos = new Vector3(8f, 0f, offset); rot = Quaternion.Euler(0, -90, 0); break;
                        }

                        Spawn(wall, stone, root.transform, pos, rot, $"Wall_{side}_{i}");
                    }
                }

                // Ceiling beams across the room.
                if (beam != null)
                    for (int i = 0; i < 4; i++)
                        Spawn(beam, timber, root.transform, new Vector3(-6f + i * 4f, 3f, 0f), Quaternion.Euler(0, 90, 0), "Beam_" + i);

                if (bank != null)
                    for (int i = 0; i < 4; i++)
                        Spawn(bank, snow, root.transform, new Vector3(-6f + i * 4f, 0f, 6.5f), Quaternion.Euler(0, i * 45f, 0), "Bank_" + i);

                if (doorPrefab != null)
                {
                    var door = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab);
                    door.transform.position = new Vector3(0f, 0f, 7.4f);
                }

                var existingPlayer = GameObject.Find("Player");
                if (existingPlayer == null)
                {
                    var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                    player.transform.position = new Vector3(0f, 0.2f, 0f);
                }

                PlaceMaterialRow(root.transform);

                if (GameObject.Find("DebugHud") == null)
                    new GameObject("DebugHud").AddComponent<Chhalawa.UI.DebugHud>();

                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.72f);
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.02f;

                foreach (var cam in Object.FindObjectsOfType<Camera>())
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.5f, 0.56f, 0.66f);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                done++;
            }

            Debug.Log($"[GameBuilder] populated {done} chapter scenes.");
        }

        /// <summary>A row of blocks, one per library material, so every texture is referenced and shipped.</summary>
        static void PlaceMaterialRow(Transform parent)
        {
            var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art/Materials/Library" });
            if (guids.Length == 0) return;

            int i = 0;
            foreach (var guid in guids)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null) continue;

                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "MatRow_" + mat.name;
                block.transform.SetParent(parent, false);
                block.transform.localPosition = new Vector3(-7f + (i % 8) * 2f, 0.5f, -6.5f + (i / 8) * 2f);
                block.transform.localScale = new Vector3(1.6f, 1f, 1.6f);
                block.GetComponent<Renderer>().sharedMaterial = mat;
                i++;
            }
        }

        static void WireChapterAudio()
        {
            var chapters = new (string scene, string explore, string tension)[]
            {
                ("Assets/_Project/Scenes/Ch01/Ch01_VerticalSlice.unity", "forest_night", "tension_mid"),
                ("Assets/_Project/Scenes/Ch02/Ch02_Mansion.unity", "mansion_drone", "tension_low"),
                ("Assets/_Project/Scenes/Ch03/Ch03_TimeShift.unity", "memory_2021", "tension_low"),
                ("Assets/_Project/Scenes/Ch04/Ch04_ChaarDeewar.unity", "mansion_drone", "tension_mid"),
                ("Assets/_Project/Scenes/Ch05/Ch05_Obri.unity", "obri_under", "cellar_breath")
            };

            int wired = 0;

            foreach (var chapter in chapters)
            {
                if (!File.Exists(chapter.scene)) continue;

                var scene = EditorSceneManager.OpenScene(chapter.scene, OpenSceneMode.Single);

                var systems = GameObject.Find("Systems");
                if (systems == null) systems = new GameObject("Systems");

                var director = systems.GetComponent<Chhalawa.Audio.AudioDirector>();
                if (director == null) director = systems.AddComponent<Chhalawa.Audio.AudioDirector>();

                var so = new SerializedObject(director);
                SetClip(so, "_exploreBed", $"Assets/_Project/Audio/Music/{chapter.explore}.ogg");
                SetClip(so, "_tensionBed", $"Assets/_Project/Audio/Music/{chapter.tension}.ogg");
                SetClip(so, "_chaseBed", "Assets/_Project/Audio/Music/chase.ogg");
                SetClip(so, "_ambience", "Assets/_Project/Audio/Music/blizzard.ogg");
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

                if (GameObject.Find("DebugHud") == null)
                    new GameObject("DebugHud").AddComponent<Chhalawa.UI.DebugHud>();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                wired++;
            }

            Debug.Log($"[GameBuilder] chapter audio wired in {wired} scenes.");
        }

        static void OrderBuildScenes()
        {
            var order = new[]
            {
                "Assets/_Project/Scenes/Menu/Menu.unity",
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
