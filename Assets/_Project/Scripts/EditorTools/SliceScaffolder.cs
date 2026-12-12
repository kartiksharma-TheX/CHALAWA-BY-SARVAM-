using System.IO;
using Chhalawa.AI;
using Chhalawa.Boot;
using Chhalawa.Core;
using Chhalawa.Interaction;
using Chhalawa.Narrative;
using Chhalawa.Player;
using Chhalawa.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Builds the Phase 2 scaffolding from code so nothing is hand-assembled (GDD 15, zero-placeholder rule).
    /// Menu: CHHALAWA/Build Phase 2 Scaffolding. Run it once on a clean project.
    /// Creates: Player prefab, Subtitle canvas prefab, Replay Door prefab, Bootstrap scene, graybox slice scene.
    /// </summary>
    public static class SliceScaffolder
    {
        const string Root = "Assets/_Project";
        const string PrefabDir = Root + "/Prefabs";
        const string SceneDir = Root + "/Scenes";

        [MenuItem("CHHALAWA/Build Phase 2 Scaffolding")]
        public static void Build()
        {
            EnsureFolders();

            var player = CreatePlayerPrefab();
            var canvas = CreateSubtitleCanvas();
            CreateReplayDoorPrefab();

            CreateBootstrapScene(player, canvas);
            CreateSliceScene(player);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Scaffolder] Phase 2 scaffolding built. Open Scenes/Bootstrap/Bootstrap.unity and press Play.");
        }

        static void EnsureFolders()
        {
            string[] folders =
            {
                PrefabDir, SceneDir + "/Bootstrap", SceneDir + "/Ch01", SceneDir + "/Shared",
                Root + "/Content/Dialogues", Root + "/Content/Encounters", Root + "/Audio/Dialogue"
            };

            foreach (var folder in folders)
                if (!AssetDatabase.IsValidFolder(folder)) Directory.CreateDirectory(folder);

            AssetDatabase.Refresh();
        }

        static GameObject CreatePlayerPrefab()
        {
            var go = new GameObject("Player");

            var controller = go.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.28f;

            var warmth = go.AddComponent<WarmthSystem>();
            var probe = go.AddComponent<InteractionProbe>();
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;

            var fps = go.AddComponent<FirstPersonController>();

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(go.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();

            Wire(fps, "_camera", camGo.transform);
            Wire(probe, "_camera", camGo.transform);
            SetBool(probe, "_mask", true);

            var path = PrefabDir + "/Player.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject CreateSubtitleCanvas()
        {
            var canvasGo = new GameObject("SubtitleCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var panel = new GameObject("SubtitlePanel");
            panel.transform.SetParent(canvasGo.transform, false);
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0f, 0f, 0f, 0.7f);
            panelImage.raycastTarget = false;

            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, 0.06f);
            rect.anchorMax = new Vector2(0.92f, 0.18f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var group = panel.AddComponent<CanvasGroup>();

            var labelGo = new GameObject("SubtitleLabel");
            labelGo.transform.SetParent(panel.transform, false);
            var label = labelGo.AddComponent<Text>();
#if UNITY_2022_2_OR_NEWER
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            label.fontSize = 34;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24f, 12f);
            labelRect.offsetMax = new Vector2(-24f, -12f);

            var view = canvasGo.AddComponent<SubtitleView>();
            Wire(view, "_label", label);
            Wire(view, "_background", panelImage);
            Wire(view, "_group", group);

            var path = PrefabDir + "/SubtitleCanvas.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, path);
            Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        static void CreateReplayDoorPrefab()
        {
            var root = new GameObject("ReplayDoor");

            var hinge = new GameObject("Hinge");
            hinge.transform.SetParent(root.transform, false);

            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf";
            leaf.transform.SetParent(hinge.transform, false);
            leaf.transform.localScale = new Vector3(0.9f, 2f, 0.08f);
            leaf.transform.localPosition = new Vector3(0.45f, 1f, 0f);

            var source = root.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.playOnAwake = false;

            var door = root.AddComponent<DoorInteractable>();
            Wire(door, "_hinge", hinge.transform);
            Wire(door, "_audio", source);

            root.AddComponent<ReplayTest>();

            var path = PrefabDir + "/ReplayDoor.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreateBootstrapScene(GameObject playerPrefab, GameObject canvasPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<GameBootstrap>();

            var systems = new GameObject("Systems");
            systems.AddComponent<DialogueRunner>();

            if (playerPrefab != null)
                PrefabUtility.InstantiatePrefab(playerPrefab, systems.transform);

            if (canvasPrefab != null)
                PrefabUtility.InstantiatePrefab(canvasPrefab);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.6f;
            light.color = new Color(0.78f, 0.84f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(38f, -35f, 0f);

            var path = SceneDir + "/Bootstrap/Bootstrap.unity";
            EditorSceneManager.SaveScene(scene, path);
            AddSceneToBuild(path, 0);
        }

        static void CreateSliceScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Snow_Graybox";
            ground.transform.localScale = new Vector3(12f, 1f, 12f);

            // Bus, roadblock, dhaba, forest gate, mansion facade: graybox only, labelled by zone id.
            Box("Ch01_Bus", new Vector3(0f, 1.4f, 8f), new Vector3(2.6f, 2.8f, 9f));
            Box("Ch01_Roadblock", new Vector3(0f, 0.6f, 17f), new Vector3(7f, 1.2f, 2.5f));
            Box("Ch01_Dhaba", new Vector3(9f, 1.6f, 24f), new Vector3(6f, 3.2f, 5f));
            Box("Ch01_ForestGate", new Vector3(-4f, 1.2f, 36f), new Vector3(3f, 2.4f, 0.4f));
            Box("Ch01_MansionFacade", new Vector3(-14f, 3f, 52f), new Vector3(12f, 6f, 7f));

            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/ReplayDoor.prefab");
            if (doorPrefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab);
                instance.transform.position = new Vector3(-4f, 0f, 36f);
            }

            if (playerPrefab != null)
            {
                var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                player.transform.position = new Vector3(0f, 0.1f, 0f);
            }

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.5f;
            light.color = new Color(0.72f, 0.8f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(28f, -40f, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.02f;

            var path = SceneDir + "/Ch01/Ch01_VerticalSlice.unity";
            EditorSceneManager.SaveScene(scene, path);
            AddSceneToBuild(path, 1);
        }

        static GameObject Box(string name, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = size;
            return go;
        }

        static void AddSceneToBuild(string path, int index)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(Mathf.Min(index, scenes.Count), new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void Wire(Object target, string field, Object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogWarning($"[Scaffolder] field {field} not found on {target.name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.intValue = value ? ~0 : 0;   // LayerMask is an int
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
