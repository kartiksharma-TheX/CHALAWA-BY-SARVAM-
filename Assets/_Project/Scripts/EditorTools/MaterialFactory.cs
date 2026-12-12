using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Creates the Chhalawa environment materials: URP Lit for stone, timber, slate and snow,
    /// plus the two custom Chhalawa shaders for deformable snow and wind-blown vegetation.
    /// </summary>
    public static class MaterialFactory
    {
        private const string MaterialFolder = "Assets/_Project/Art/Materials";
        private const string TextureFolder = "Assets/_Project/Art/Textures";
        private const string HeightMapPath = TextureFolder + "/SnowHeightMap_Default.asset";

        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string SnowShaderName = "Chhalawa/SnowDeformation";
        private const string WindShaderName = "Chhalawa/VertexWind";

        [MenuItem("CHHALAWA/Generate Materials")]
        public static void GenerateAll()
        {
            EnsureFolders();

            Shader lit = Shader.Find(LitShaderName);
            Shader snow = Shader.Find(SnowShaderName);
            Shader wind = Shader.Find(WindShaderName);

            if (lit == null || snow == null || wind == null)
            {
                Debug.LogError(string.Format(
                    "[MaterialFactory] Missing shader(s): Lit={0} SnowDeformation={1} VertexWind={2}. " +
                    "Make sure the URP package is installed and both Chhalawa shaders are imported.",
                    lit != null, snow != null, wind != null));
                return;
            }

            var created = new List<string>();

            // --- URP Lit materials ------------------------------------------------
            // URP Lit exposes smoothness, not roughness: smoothness = 1 - roughness.
            Material stone = CreateOrUpdate("M_Stone_Rubble", lit,
                new Color(0.34f, 0.32f, 0.29f, 1f), roughness: 0.90f, metallic: 0f);
            created.Add(Describe(stone));

            Material timber = CreateOrUpdate("M_Timber_Deodar", lit,
                new Color(0.21f, 0.13f, 0.08f, 1f), roughness: 0.70f, metallic: 0f);
            created.Add(Describe(timber));

            Material slate = CreateOrUpdate("M_Slate_Roof", lit,
                new Color(0.15f, 0.16f, 0.18f, 1f), roughness: 0.82f, metallic: 0f);
            created.Add(Describe(slate));

            // Snow albedo: near white with a slight cold blue tint.
            Material snowLit = CreateOrUpdate("M_Snow_Deep", lit,
                new Color(0.92f, 0.95f, 1.00f, 1f), roughness: 0.85f, metallic: 0f);
            created.Add(Describe(snowLit));

            // --- Chhalawa/SnowDeformation -----------------------------------------
            Material snowDeform = CreateOrUpdate("M_Snow_Deformable", snow,
                new Color(0.92f, 0.95f, 1.00f, 1f), roughness: 0.85f, metallic: 0f);
            if (snowDeform != null)
            {
                SetFloat(snowDeform, "_SnowDepth", 0.35f);
                SetFloat(snowDeform, "_FootprintStrength", 0.6f);
                SetFloat(snowDeform, "_WindStrength", 0.35f);
                SetFloat(snowDeform, "_WindScale", 2.5f);
                SetVector(snowDeform, "_WindVector", new Vector4(0.8f, 0f, 0.35f, 0f));
                SetVector(snowDeform, "_SnowOrigin", new Vector4(0f, 0f, 0f, 0f));
                SetVector(snowDeform, "_SnowSize", new Vector4(32f, 32f, 0f, 0f));

                // Default height map so the material works before a level bakes its own.
                // A runtime level override is Shader.SetGlobalTexture("_SnowHeightMap", map)
                // after clearing this material slot.
                Texture2D heightMap = CreateOrUpdateSnowHeightMap(HeightMapPath);
                if (heightMap != null && snowDeform.HasProperty("_SnowHeightMap"))
                {
                    snowDeform.SetTexture("_SnowHeightMap", heightMap);
                }

                EditorUtility.SetDirty(snowDeform);
                created.Add(Describe(snowDeform));
            }

            // --- Chhalawa/VertexWind ---------------------------------------------
            Material foliage = CreateOrUpdate("M_Deodar_Foliage", wind,
                new Color(1f, 1f, 1f, 1f), roughness: 0.80f, metallic: 0f);
            if (foliage != null)
            {
                SetFloat(foliage, "_Cutoff", 0.5f);
                SetFloat(foliage, "_WindStrength", 0.25f);
                SetFloat(foliage, "_WindFrequency", 1.6f);
                SetFloat(foliage, "_WindMaskSource", 0f); // 0 = vertex colour red
                SetVector(foliage, "_WindVector", new Vector4(0.8f, 0f, 0.35f, 0f));
                foliage.enableInstancing = true;
                EditorUtility.SetDirty(foliage);
                created.Add(Describe(foliage));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = new StringBuilder(1024);
            report.AppendLine("[MaterialFactory] Materials in " + MaterialFolder + ":");
            for (int i = 0; i < created.Count; i++)
            {
                report.AppendLine("  " + created[i]);
            }
            report.AppendLine("[MaterialFactory] Total: " + created.Count + " materials.");
            Debug.Log(report.ToString());
        }

        private static void EnsureFolders()
        {
            ProceduralMeshKit.EnsureFolder(MaterialFolder);
            ProceduralMeshKit.EnsureFolder(TextureFolder);
        }

        private static Material CreateOrUpdate(string name, Shader shader, Color albedo, float roughness, float metallic)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", albedo);

            // URP Lit and the Chhalawa shaders both expose _Smoothness.
            SetFloat(material, "_Smoothness", Mathf.Clamp01(1f - roughness));
            SetFloat(material, "_Metallic", Mathf.Clamp01(metallic));

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        private static void SetVector(Material material, string property, Vector4 value)
        {
            if (material.HasProperty(property)) material.SetVector(property, value);
        }

        private static string Describe(Material material)
        {
            return string.Format("{0,-20} shader {1}  {2}",
                material.name, material.shader.name, AssetDatabase.GetAssetPath(material));
        }

        /// <summary>Small deterministic height map (R = height) used as the default snow map.</summary>
        private static Texture2D CreateOrUpdateSnowHeightMap(string path)
        {
            const int size = 64;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                texture.name = "SnowHeightMap_Default";
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float h = 0.5f
                            + 0.32f * Mathf.Sin(u * 12.566f + 1.1f) * Mathf.Cos(v * 18.849f + 0.4f)
                            + 0.14f * Mathf.Sin((u + v) * 31.416f);
                    h = Mathf.Clamp01(h);
                    pixels[y * size + x] = new Color32((byte)(h * 255f), 0, 0, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            if (AssetDatabase.Contains(texture))
            {
                EditorUtility.SetDirty(texture);
            }
            else
            {
                AssetDatabase.CreateAsset(texture, path);
            }

            return texture;
        }
    }
}
