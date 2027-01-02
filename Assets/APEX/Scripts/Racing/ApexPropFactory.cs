using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Racing
{
    /// <summary>
    /// Loads CC0 Poly Haven photogrammetry props (converted GLB→OBJ in-repo by
    /// tools/assets/gltf2objtex.py, with a pbr.json sidecar) and rebuilds proper
    /// URP/Lit materials at runtime: base colour, normal map and a metallic-gloss
    /// map derived from glTF's ARM packing (R=metallic, A=smoothness).
    ///
    /// Props are grounded (bounds.min.y == 0) by the factory, so TrackBuilder only
    /// has to position them relative to the spline.
    /// </summary>
    public static class ApexPropFactory
    {
        public static GameObject Create(string propId, Transform parent = null)
        {
            var prefab = Resources.Load<GameObject>("Models/Props/" + propId + "/" + propId);
            if (prefab == null)
            {
                Debug.LogWarning($"[Apex] Prop '{propId}' not found in Resources; skipping.");
                return null;
            }
            var instance = UnityEngine.Object.Instantiate(prefab);
            instance.name = propId;
            // Grounding happens inside a wrapper, so callers can position the wrapper freely.
            var root = new GameObject("Prop_" + propId);
            instance.transform.SetParent(root.transform, false);
            if (parent != null) root.transform.SetParent(parent, false);

            var sidecar = Resources.Load<TextAsset>("Models/Props/" + propId + "/pbr");
            var entries = sidecar != null ? JsonUtility.FromJson<PropPbrList>(sidecar.text) : null;
            var byName = new Dictionary<string, PropPbrEntry>(StringComparer.OrdinalIgnoreCase);
            if (entries != null && entries.materials != null)
                foreach (var m in entries.materials) byName[(m.name ?? "").ToLowerInvariant()] = m;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name == "PropGround") continue;
                var imported = renderer.sharedMaterials;
                var rebuilt = new Material[imported.Length];
                for (int i = 0; i < imported.Length; i++)
                {
                    string key = (imported[i] != null ? imported[i].name : "").ToLowerInvariant();
                    if (!byName.TryGetValue(key, out var e))
                    {
                        // Fallback: keep a sane dark PBR instead of whatever the OBJ importer made.
                        rebuilt[i] = new Material(shader)
                        {
                            name = imported[i] != null ? imported[i].name : propId,
                            color = new Color(0.55f, 0.55f, 0.55f)
                        };
                        rebuilt[i].SetFloat("_Metallic", 0.05f);
                        rebuilt[i].SetFloat("_Smoothness", 0.35f);
                        continue;
                    }
                    var mat = new Material(shader) { name = e.name };
                    Color baseColor = (e.baseColor != null && e.baseColor.Length >= 3)
                        ? new Color(e.baseColor[0], e.baseColor[1], e.baseColor[2], 1f)
                        : Color.white;

                    var diff = LoadTexture(propId, e.diff);
                    if (diff != null) { mat.mainTexture = diff; mat.mainTextureScale = Vector2.one; }
                    mat.color = baseColor;

                    var gloss = LoadTexture(propId, e.gloss);
                    if (gloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", gloss);
                        mat.SetFloat("_Metallic", 1f);      // metallic comes from R channel
                        mat.SetFloat("_Smoothness", 1f);    // smoothness comes from A channel
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", e.metallicFactor ?? 0.05f);
                        mat.SetFloat("_Smoothness", 1f - (e.roughnessFactor ?? 0.55f));
                    }

                    var normal = LoadTexture(propId, e.normal);
                    if (normal != null)
                    {
                        mat.EnableKeyword("_NORMALMAP");
                        mat.SetTexture("_BumpMap", normal);
                        mat.SetFloat("_BumpScale", 1.0f);
                    }

                    var emission = LoadTexture(propId, e.emission);
                    if (emission != null)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetTexture("_EmissionMap", emission);
                        mat.SetColor("_EmissionColor", Color.white * 1.4f);
                    }
                    rebuilt[i] = mat;
                }
                renderer.sharedMaterials = rebuilt;
            }

            // Ground the prop inside the wrapper: bottom of its renderer bounds sits on y = 0.
            var bounds = ComputeWorldBounds(instance);
            if (bounds.HasValue)
                instance.transform.localPosition = new Vector3(0f, -bounds.Value.min.y, 0f);
            return root;
        }

        private static Texture2D LoadTexture(string propId, string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string noExt = path.Substring(0, path.Length - System.IO.Path.GetExtension(path).Length).Replace('\\', '/');
            // pbr.json stores paths relative to the prop folder, e.g. "textures/foo_diff_1k.jpg"
            var tex = Resources.Load<Texture2D>("Models/Props/" + propId + "/" + noExt);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 4;
            }
            else Debug.LogWarning($"[Apex] Prop texture missing: Models/Props/{propId}/{noExt}");
            return tex;
        }

        private static Bounds? ComputeWorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return null;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        [Serializable]
        private sealed class PropPbrList
        {
            public List<PropPbrEntry> materials;
        }

        [Serializable]
        private sealed class PropPbrEntry
        {
            public string name;
            public float[] baseColor;
            public string diff;
            public string normal;
            public string gloss;
            public string emission;
            public float? metallicFactor;
            public float? roughnessFactor;
        }
    }
}
