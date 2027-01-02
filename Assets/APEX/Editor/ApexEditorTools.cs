using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Apex.Editor
{
    /// <summary>
    /// Editor tooling: one-click scenes, URP asset creation and the CI build entry point.
    /// The UNITY_EMAIL/UNITY_PASSWORD secrets on the repo drive the Android APK build
    /// via game-ci; this file provides the BuildMethod it calls.
    /// </summary>
    public static class ApexEditorTools
    {
        #region Scenes

        [MenuItem("Tools/APEX/1 Build Scenes", false, 10)]
        public static void BuildScenes()
        {
            Directory.CreateDirectory("Assets/APEX/Scenes");
            BuildScene("Assets/APEX/Scenes/Bootstrap.unity", "Bootstrap",
                root => { root.AddComponent<Apex.Gameplay.ApexBootstrap>(); });
            BuildScene("Assets/APEX/Scenes/MainMenu.unity", "MainMenu",
                root => { root.AddComponent<Apex.Gameplay.MenuBootstrap>(); });
            BuildScene("Assets/APEX/Scenes/Race.unity", "Race",
                root => { root.AddComponent<Apex.Gameplay.ApexRaceCoordinator>(); });

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/APEX/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/APEX/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/APEX/Scenes/Race.unity", true),
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[APEX] Scenes built and registered in EditorBuildSettings.");
        }

        private static void BuildScene(string path, string rootName, Action<GameObject> configure)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(rootName);
            configure(root);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[APEX] Scene saved: {path}");
        }

        #endregion

        #region URP assets

        [MenuItem("Tools/APEX/2 Create URP Assets", false, 20)]
        public static void CreateUrpAssets()
        {
            const string dir = "Assets/APEX/Settings/URP";
            Directory.CreateDirectory(dir);

            // Renderer data first (must exist before the pipeline asset).
            var rendererData = UnityEngine.Rendering.Universal.UniversalRendererData.CreateInstance<UnityEngine.Rendering.Universal.UniversalRendererData>();
            rendererData.name = "ApexRenderer";
            AssetDatabase.CreateAsset(rendererData, dir + "/ApexRenderer.asset");

            var urpAsset = UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.CreateInstance<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>();
            urpAsset.name = "ApexURP";
            try
            {
                // URP 12+: the pipeline asset stores a LIST of renderer data plus a default index.
                var so = new SerializedObject(urpAsset);
                var list = so.FindProperty("m_RendererDataList");
                if (list != null && list.isArray)
                {
                    list.ClearArray();
                    list.InsertArrayElementAtIndex(0);
                    list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                    var idx = so.FindProperty("m_DefaultRendererIndex");
                    if (idx != null) idx.intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    var single = so.FindProperty("m_RendererData");
                    if (single != null) { single.objectReferenceValue = rendererData; so.ApplyModifiedPropertiesWithoutUndo(); }
                    else Debug.LogWarning("[APEX] No renderer-data property found on UniversalRenderPipelineAsset; assign ApexRenderer manually.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[APEX] Could not bind renderer data automatically ({ex.Message}). Assign ApexRenderer to ApexURP manually in the Inspector.");
            }
            AssetDatabase.CreateAsset(urpAsset, dir + "/ApexURP.asset");
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            Debug.Log("[APEX] URP asset created and assigned to Graphics/Quality settings.");
        }

        #endregion

        #region Data validation (also runnable headless)

        [MenuItem("Tools/APEX/3 Validate Game Data", false, 30)]
        public static void ValidateGameData()
        {
            int errors = 0;
            void Check(bool condition, string message)
            {
                if (condition) Debug.Log($"[APEX VALIDATE] PASS — {message}");
                else { Debug.LogError($"[APEX VALIDATE] FAIL — {message}"); errors++; }
            }

            Check(Vehicles.VehicleCatalog.All.Count >= 5, $"vehicle roster >= 5 (found {Vehicles.VehicleCatalog.All.Count})");
            Check(AI.RivalCatalog.All.Count == 9, $"9 rival personalities (found {AI.RivalCatalog.All.Count})");
            Check(Racing.TrackCatalog.All.Count == 8, $"8 track definitions (found {Racing.TrackCatalog.All.Count})");
            foreach (var track in Racing.TrackCatalog.All)
            {
                var spline = new Racing.RacingSpline(track.controlPoints);
                Check(spline.Length > 800f, $"{track.displayName} spline is race-scale ({spline.Length:0} m)");
                Check(track.controlPoints.Length >= 8, $"{track.displayName} has >= 8 control points");
            }
            Check(Enum.GetValues(typeof(Racing.RaceMode)).Length == 13, "13 race modes registered");

            if (errors > 0) throw new InvalidOperationException($"[APEX] Data validation failed with {errors} error(s).");
            Debug.Log("[APEX] Data validation finished — all checks passed.");
        }

        #endregion

        #region Boot smoke test (called by CI before PlayMode tests)

        [MenuItem("Tools/APEX/4 Prepare Boot Smoke Test", false, 40)]
        public static void PrepareBootSmokeTest()
        {
            FixTextureImports();
            FixConceptCarMaterials();
            FixImportedCarMaterials();
            BuildScenes();
            CreateUrpAssets();
            Debug.Log("[APEX] Boot smoke prepared: imports fixed, scenes built, URP assets ready.");
        }

        #endregion

        #region Android APK build (called by CI)

        /// <summary>Converts the imported OBJ materials to URP/Lit with correct PBR parameters.</summary>
        [MenuItem("Tools/APEX/4 Fix Concept Car Materials", false, 40)]
        public static void FixConceptCarMaterials()
        {
            const string modelPath = "Assets/APEX/Resources/Models/CarConcept/CarConcept.obj";
            const string sidecarPath = "Assets/APEX/Editor/Generated/CarConcept_materials.json";
            const string modelDir = "Assets/APEX/Resources/Models/CarConcept/";
            if (!File.Exists(modelPath) || !File.Exists(sidecarPath))
            {
                Debug.LogWarning("[APEX] CarConcept assets missing; skipping material fix.");
                return;
            }

            var list = JsonUtility.FromJson<MatList>("{\"items\":" + File.ReadAllText(sidecarPath) + "}");
            var byName = new Dictionary<string, MatDef>();
            foreach (var d in list.items) byName[d.name ?? ""] = d;

            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            int fixedCount = 0;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (!(asset is Material mat)) continue;
                if (!byName.TryGetValue(mat.name, out var d)) continue;
                Undo.RecordObject(mat, "APEX fix CarConcept material");
                mat.shader = lit;

                var bc = d.baseColorFactor ?? new float[] { 0.8f, 0.8f, 0.8f, 1f };
                var color = new Color(bc[0], bc[1], bc[2], bc.Length > 3 ? bc[3] : 1f);
                mat.SetColor("_BaseColor", color);
                mat.SetColor("_Color", color);

                float metallic = Mathf.Clamp01(d.metallicFactor);
                float smooth = 1f - Mathf.Clamp01(d.roughnessFactor);
                if (mat.name.StartsWith("Paint")) metallic = Mathf.Clamp01(metallic * 0.85f); // flake look, not chrome
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smooth);

                if (!string.IsNullOrEmpty(d.baseColorTextureFile))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(modelDir + d.baseColorTextureFile);
                    if (t != null) { mat.SetTexture("_BaseMap", t); mat.SetTexture("_MainTex", t); }
                }
                if (!string.IsNullOrEmpty(d.normalTextureFile))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(modelDir + d.normalTextureFile);
                    if (t != null) { mat.SetTexture("_BumpMap", t); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
                }

                // Glass: smoked, transparent.
                bool glass = mat.name == "Glass" || (d.alphaMode ?? "OPAQUE") == "BLEND";
                if (glass)
                {
                    mat.SetColor("_BaseColor", new Color(0.045f, 0.06f, 0.085f, 0.52f));
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_SrcBlend", 5f);  // SrcAlpha
                    mat.SetFloat("_DstBlend", 10f); // OneMinusSrcAlpha
                    mat.SetFloat("_ZWrite", 0f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                    mat.SetFloat("_Smoothness", 0.95f);
                }

                // Emission: glTF emissiveFactor * emissiveStrength (HDR for bloom).
                var em = d.emissiveFactor ?? new float[] { 0f, 0f, 0f };
                float es = Mathf.Max(0.01f, d.emissiveStrength);
                var emission = new Color(em[0] * es * 1.5f, em[1] * es * 1.5f, em[2] * es * 1.5f);
                if (!string.IsNullOrEmpty(d.emissiveTextureFile))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(modelDir + d.emissiveTextureFile);
                    if (t != null)
                    {
                        mat.SetTexture("_EmissionMap", t);
                        emission = new Color(1.6f, 1.6f, 1.6f); // APEX badge glows
                    }
                }
                if (emission.maxColorComponent > 0.01f)
                {
                    mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(mat);
                fixedCount++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[APEX] CarConcept materials fixed: {fixedCount}.");
        }

        [Serializable]
        private sealed class MatDef
        {
            public string name;
            public float[] baseColorFactor;
            public float metallicFactor = 1f;
            public float roughnessFactor = 1f;
            public float[] emissiveFactor;
            public float emissiveStrength = 1f;
            public string alphaMode;
            public string baseColorTextureFile;
            public string normalTextureFile;
            public string emissiveTextureFile;
        }

        [Serializable]
        private sealed class MatList
        {
            public List<MatDef> items;
        }


        /// <summary>Converts imported OBJ (Zuujis CC0 cars) materials to URP/Lit; tints paint from each sub-asset's Kd is skipped — paint colour is applied at runtime by ApexMeshFactory.ApplyImportedMaterials.</summary>
        [MenuItem("Tools/APEX/5 Fix Imported Car Materials", false, 41)]
        public static void FixImportedCarMaterials()
        {
            string[] cars = { "bluehour", "broadside", "longnote", "quickstep", "skipjack", "windshift" };
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            int fixedCount = 0;
            foreach (var car in cars)
            {
                string objPath = $"Assets/APEX/Resources/Models/ImportedCars/{car}/{car}.obj";
                if (!File.Exists(objPath))
                {
                    Debug.LogWarning($"[APEX] Imported car missing: {objPath}; skipping.");
                    continue;
                }
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(objPath))
                {
                    if (!(asset is Material mat)) continue;
                    Undo.RecordObject(mat, "APEX fix imported car material");
                    mat.shader = lit;
                    string key = (mat.name ?? "").ToLowerInvariant();
                    // OBJ MTL Kd values are flat colours: keep them as base colour but give sane PBR values.
                    float metallic = 0.0f, smooth = 0.35f;
                    if (key.Contains("paint")) { metallic = 0.75f; smooth = 0.85f; }
                    else if (key.Contains("glass")) { metallic = 0.1f; smooth = 0.95f; }
                    else if (key.Contains("chrome")) { metallic = 1.0f; smooth = 0.9f; }
                    else if (key.Contains("rim")) { metallic = 0.95f; smooth = 0.75f; }
                    else if (key.Contains("headlight") || key.Contains("taillight") || key.Contains("signal")) { metallic = 0.2f; smooth = 0.6f; }
                    else if (key.Contains("tyre")) { metallic = 0.0f; smooth = 0.12f; }
                    mat.SetFloat("_Metallic", metallic);
                    mat.SetFloat("_Smoothness", smooth);
                    mat.SetFloat("_Surface", key.Contains("glass") ? 1f : 0f);
                    if (key.Contains("glass"))
                    {
                        mat.SetFloat("_SrcBlend", 5f);
                        mat.SetFloat("_DstBlend", 10f);
                        mat.SetFloat("_ZWrite", 0f);
                        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        mat.renderQueue = 3000;
                        mat.SetColor("_BaseColor", new Color(0.05f, 0.07f, 0.09f, 0.55f));
                    }
                    if (key.Contains("headlight"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(1.0f, 0.96f, 0.78f) * 2.0f);
                    }
                    else if (key.Contains("taillight"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(0.9f, 0.02f, 0.02f) * 2.2f);
                    }
                    else if (key.Contains("signal"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(1.0f, 0.45f, 0.02f) * 1.5f);
                    }
                    EditorUtility.SetDirty(mat);
                    fixedCount++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[APEX] Imported car materials fixed: {fixedCount}.");
        }

        /// <summary>
        /// Forces correct importer settings for textures under Assets/APEX/Resources.
        /// The repo does not commit .meta files (CI regenerates them), so Unity defaults
        /// every texture to "Default, sRGB on" — which corrupts normal maps. Any texture
        /// whose name contains "Normal" is imported as a true Normal map (linear, BC5/DXT5n).
        /// All four normal-map assets now store linear-encoded data.
        /// </summary>
        [MenuItem("Tools/APEX/6 Fix Texture Imports", false, 42)]
        public static void FixTextureImports()
        {
            int fixedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/APEX/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool looksNormal = file.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0
                                   || file.IndexOf("_nor_", StringComparison.OrdinalIgnoreCase) >= 0;
                bool looksGloss = file.IndexOf("metallicGloss", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!looksNormal && !looksGloss) continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (looksNormal)
                {
                    if (importer.textureType == TextureImporterType.NormalMap && !importer.sRGBTexture) continue;
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                }
                else
                {
                    // metallicGloss packs metallic (R) + smoothness (A): linear data, Default type.
                    if (importer.textureType == TextureImporterType.Default && !importer.sRGBTexture) continue;
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                }
                importer.SaveAndReimport();
                fixedCount++;
            }
            Debug.Log($"[APEX] Texture imports fixed (normal maps set to NormalMap type): {fixedCount}.");
        }

        public static void BuildAndroidAPK()
        {
            FixTextureImports();
            FixConceptCarMaterials();
            FixImportedCarMaterials();
            BuildScenes();
            CreateUrpAssets();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            PlayerSettings.applicationIdentifier = "com.apex.worldtour";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = int.Parse(Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER") ?? "1");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            string keystore = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(keystore) && File.Exists(keystore))
            {
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME") ?? string.Empty;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS") ?? string.Empty;
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS") ?? string.Empty;
            }
            // No keystore -> Unity signs with the default debug keystore (fine for sideloading).

            var outDir = Path.Combine(Directory.GetCurrentDirectory(), "builds");
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/APEX/Scenes/Bootstrap.unity",
                    "Assets/APEX/Scenes/MainMenu.unity",
                    "Assets/APEX/Scenes/Race.unity",
                },
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
                locationPathName = Path.Combine(outDir, "apex-world-tour.apk"),
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException($"[APEX] Android build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            Debug.Log($"[APEX] Android APK built at {options.locationPathName}");
        }

        #endregion
    }
}
