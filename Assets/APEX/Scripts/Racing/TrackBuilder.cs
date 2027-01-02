using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;
using Apex.Physics;

namespace Apex.Racing
{
    public struct TrackBuildResult
    {
        public RacingSpline Spline;
        public Vector3[] Checkpoints;   // world-space gate positions, ordered
        public Vector3 StartPosition;
        public Quaternion StartRotation;
        public GameObject Root;
    }

    /// <summary>
    /// Builds a complete race environment from a TrackDefinition at scene load:
    /// road ribbon, barriers, start gantry, checkpoint gates, weather/atmosphere and
    /// a distinct prop set per map. Textures are generated procedurally — no external
    /// binary assets are required for a playable track.
    /// </summary>
    public static class TrackBuilder
    {
        private const int RoadSamples = 320;

        public static TrackBuildResult Build(TrackDefinition def, Transform parent = null)
        {
            var root = new GameObject($"Track_{def.id}");
            if (parent != null) root.transform.SetParent(parent, false);

            var spline = new RacingSpline(def.controlPoints);

            ApplyAtmosphere(def);
            BuildGround(root.transform, def, spline);
            var road = BuildRoadMesh(def, spline);
            road.transform.SetParent(root.transform, false);
            var decals = BuildRoadDecals(def, spline);
            if (decals != null) decals.transform.SetParent(root.transform, false);
            BuildImportedProps(def, spline, root.transform);
            BuildViaductPillars(def, spline, root.transform);
            var walls = BuildBarriers(def, spline);
            walls.transform.SetParent(root.transform, false);
            BuildStartGantry(def, spline, root.transform);
            BuildProps(def, spline, root.transform);

            return new TrackBuildResult
            {
                Spline = spline,
                Checkpoints = BuildCheckpointGates(spline, 24),
                StartPosition = spline.Sample(0f) + Vector3.up * 0.4f,
                StartRotation = Quaternion.LookRotation(spline.Tangent(0f), Vector3.up),
                Root = root
            };
        }

        private static void ApplyAtmosphere(TrackDefinition def)
        {
            // CC0 HDRI skyboxes (ambientCG, 2K) — panoramic cubemap shader with equirect EXR.
            // Evening/dusk maps get SkyEvening, everything else gets SkyDay. Night maps keep
            // the existing dark ambient light since the sun is below the horizon there.
            string skyResource = "Environment/SkyDay";
            if (def.map == MapId.LondonNightCircuit || def.map == MapId.IndustrialNightRun || def.map == MapId.TokyoNeonDistrict)
                skyResource = "Environment/SkyEvening"; // dusk sky reads better than full daylight on night-neon maps

            var skyTex = Resources.Load<Texture2D>(skyResource);
            var skyShader = Shader.Find("Skybox/Panoramic") ?? Shader.Find("Skybox/Cubemap") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (skyTex != null && skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.name = "ApexSky_" + def.id;
                sky.SetTexture("_MainTex", skyTex);
                if (skyShader.name == "Skybox/Panoramic")
                {
                    sky.SetFloat("_Rotation", 0f);
                    sky.SetFloat("_Exposure", def.night ? 0.35f : 1.0f);
                }
                else
                {
                    sky.SetFloat("_Exposure", def.night ? 0.35f : 1.0f);
                }
                RenderSettings.skybox = sky;
                DynamicGI.UpdateEnvironment();
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            }
            else
            {
                Debug.LogWarning($"[Apex] Skybox '{skyResource}' or shader unavailable; using flat ambient.");
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = def.skyAmbient;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = def.fogColor;
            RenderSettings.fogDensity = def.fogDensity;

            switch (def.weather)
            {
                case Weather.Wet:
                case Weather.Rain:
                    SurfaceConditions.GlobalGripMultiplier = def.weather == Weather.Rain ? 0.72f : 0.80f;
                    break;
                case Weather.Snow:
                    SurfaceConditions.GlobalGripMultiplier = 0.66f;
                    break;
                case Weather.Sandstorm:
                    SurfaceConditions.GlobalGripMultiplier = 0.80f;
                    break;
                default:
                    SurfaceConditions.GlobalGripMultiplier = 1f;
                    break;
            }
        }

        private static string GroundTextureFor(MapId map)
        {
            switch (map)
            {
                case MapId.DubaiDesertHighway: return "Sand01";          // Poly Haven sand_01 (CC0)
                case MapId.AlpineMountainPass: return "SnowAerial";      // Poly Haven snow_field_aerial (CC0)
                case MapId.MiamiCoastline: return "DryGrass";            // Poly Haven withered_grass (CC0)
                case MapId.ItalianCoast: return "SparseGrass";           // Poly Haven sparse_grass (CC0)
                case MapId.IndustrialNightRun: return "RedDirt";         // Poly Haven terrain_red_01 (CC0)
                case MapId.HyperloopGrandCircuit: return "LimestoneGravel"; // Poly Haven stadium_limestone_gravel_floor (CC0)
                default: return null;                                     // Tokyo/London night: keep dark urban flat
            }
        }

        private static void BuildGround(Transform parent, TrackDefinition def, RacingSpline spline)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.position = Vector3.down * 0.08f;
            ground.transform.localScale = new Vector3(90f, 1f, 90f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

            string groundTex = GroundTextureFor(def.map);
            var diff = groundTex != null ? Resources.Load<Texture2D>("Textures/Ground/" + groundTex + "_Diff") : null;
            if (diff != null)
            {
                // Poly Haven CC0 ground PBR; plane is 900 m so 64 tiles ≈ 14 m per tile.
                diff.wrapMode = TextureWrapMode.Repeat;
                diff.anisoLevel = 4;
                mat.mainTexture = diff;
                mat.mainTextureScale = new Vector2(64f, 64f);
                mat.color = Color.white;
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.06f);

                var normal = Resources.Load<Texture2D>("Textures/Ground/" + groundTex + "_Normal");
                if (normal != null)
                {
                    normal.wrapMode = TextureWrapMode.Repeat;
                    normal.anisoLevel = 4;
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 0.9f);
                }
            }
            else
            {
                mat.color = def.map == MapId.AlpineMountainPass ? new Color(0.92f, 0.93f, 0.97f)
                    : def.map == MapId.DubaiDesertHighway ? new Color(0.76f, 0.66f, 0.45f)
                    : def.map == MapId.MiamiCoastline ? new Color(0.85f, 0.78f, 0.55f)
                    : new Color(0.11f, 0.13f, 0.11f);
            }
            ground.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject BuildRoadMesh(TrackDefinition def, RacingSpline spline)
        {
            var go = new GameObject("Road");
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            var verts = new List<Vector3>((RoadSamples + 1) * 2);
            var uvs = new List<Vector2>((RoadSamples + 1) * 2);
            var tris = new List<int>(RoadSamples * 6);
            float half = def.roadWidth * 0.5f;

            for (int i = 0; i <= RoadSamples; i++)
            {
                float t = (float)i / RoadSamples;
                Vector3 center = spline.Sample(t);
                Vector3 tangent = spline.Tangent(t).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                verts.Add(center - right * half);
                verts.Add(center + right * half);
                float v = (t * spline.Length) / 8f;
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
                if (i < RoadSamples)
                {
                    int a = i * 2, b = i * 2 + 1, c = i * 2 + 2, d = i * 2 + 3;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = "ApexRoad" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh; // drivable surface — without this cars fall through elevated sections

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            var albedo = Resources.Load<Texture2D>("Textures/Road/RoadAsphaltAlbedo");
            if (albedo != null)
            {
                // Photoscanned ambientCG asphalt (CC0). UV.v already repeats every 8 m of track.
                albedo.wrapMode = TextureWrapMode.Repeat;
                albedo.anisoLevel = 4;
                mat.mainTexture = albedo;
                mat.color = Color.Lerp(Color.white, def.roadTint, 0.35f);
                // Constant mesosurface response: photoscanned albedo + real normal do the heavy lifting.
                mat.SetFloat("_Metallic", 0.05f);
                mat.SetFloat("_Smoothness", 0.46f);

                var normal = Resources.Load<Texture2D>("Textures/Road/RoadAsphaltNormal");
                if (normal != null)
                {
                    normal.wrapMode = TextureWrapMode.Repeat;
                    normal.anisoLevel = 4;
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 1.15f);
                }

            }
            else
            {
                // Fallback: procedural asphalt tile with dashed lane lines.
                mat.color = def.roadTint;
                mat.mainTexture = GenerateAsphaltTexture();
                mat.mainTexture.wrapMode = TextureWrapMode.Repeat;
            }
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Places CC0 Poly Haven photogrammetry props per map: concrete barriers, utility
        /// cabinets, manhole covers, tyre stacks, pit dressing (roller shutter, tarp car) and
        /// generators. Consistent with the primitive prop kit otherwise (spline-aligned, y = spline).
        /// All props are converted in-repo (tools/assets/gltf2objtex.py) and remapped to URP/Lit
        /// at runtime by ApexPropFactory.
        /// </summary>
        private static void BuildImportedProps(TrackDefinition def, RacingSpline spline, Transform parent)
        {
            var rng = new System.Random(def.id.GetHashCode() ^ 0x51de);
            float half = def.roadWidth * 0.5f;
            float barrier = def.barrierOffset;

            void Place(string id, float t, float lateral, bool faceRoad = false, float yawOffset = 0f, float yLift = 0f)
            {
                var prop = ApexPropFactory.Create(id, null);
                if (prop == null) return;
                t = Mathf.Repeat(t, 1f);
                Vector3 c = spline.Sample(t);
                Vector3 tang = spline.Tangent(t).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;
                float yaw;
                if (faceRoad)
                    yaw = Mathf.Atan2(-right.x * Mathf.Sign(lateral), -right.z * Mathf.Sign(lateral)) * Mathf.Rad2Deg;
                else
                    yaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg + 90f + yawOffset;
                prop.transform.SetParent(parent, true);
                prop.transform.position = c + right * lateral + Vector3.up * (c.y + yLift);
                prop.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            void TyreStack(float t, float lateral)
            {
                for (int i = 0; i < 3; i++)
                    Place("old_tyre", t, lateral, yawOffset: (float)rng.NextDouble() * 360f, yLift: i * 0.17f);
            }

            void Manholes(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float t = (i + 0.5f) / count + ((float)rng.NextDouble() - 0.5f) / count;
                    float lateral = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Max(0.3f, half - 1.6f);
                    Place("water_manhole_cover", t, lateral, yawOffset: (float)rng.NextDouble() * 360f, yLift: 0.03f);
                }
            }

            void ConcreteBarriers(string id, int count, float phase)
            {
                for (int i = 0; i < count; i++)
                {
                    float t = phase + i * (0.9f / count);
                    Place(id, t, (i % 2 == 0 ? 1f : -1f) * (half + 0.45f));
                }
            }

            switch (def.map)
            {
                case MapId.TokyoNeonDistrict:
                    TyreStack(0.18f, barrier - 1.3f);
                    TyreStack(0.44f, -(barrier - 1.4f));
                    TyreStack(0.70f, barrier - 1.2f);
                    Place("utility_box_01", 0.27f, barrier + 1.1f);
                    Place("power_box_01", 0.53f, -(barrier + 1.0f));
                    Place("power_box_01", 0.81f, barrier + 1.2f);
                    Place("covered_car", 0.88f, -(barrier + 2.6f), faceRoad: true);
                    Place("rollershutter_door", 0.36f, -(barrier + 1.9f), faceRoad: true);
                    Place("rusted_wheel_rim_01", 0.18f, barrier - 1.6f, yawOffset: 15f);
                    Place("rusted_wheel_rim_01", 0.47f, -(barrier - 1.5f), yawOffset: 190f);
                    Manholes(6);
                    break;
                case MapId.LondonNightCircuit:
                    Place("utility_box_01", 0.20f, barrier + 1.0f);
                    Place("utility_box_01", 0.62f, -(barrier + 1.1f));
                    Place("power_box_01", 0.42f, barrier + 1.1f);
                    Place("power_box_01", 0.86f, -(barrier + 1.0f));
                    Place("rollershutter_door", 0.32f, barrier + 1.9f, faceRoad: true);
                    Manholes(6);
                    break;
                case MapId.IndustrialNightRun:
                    Place("rollershutter_door", 0.22f, barrier + 1.9f, faceRoad: true);
                    Place("rollershutter_door", 0.58f, -(barrier + 1.9f), faceRoad: true);
                    Place("power_box_01", 0.12f, -(barrier + 1.0f));
                    Place("power_box_01", 0.47f, barrier + 1.0f);
                    Place("power_box_01", 0.79f, -(barrier + 1.1f));
                    Place("utility_box_01", 0.34f, barrier + 1.1f);
                    Place("utility_box_01", 0.90f, barrier + 1.0f);
                    Place("portable_generator", 0.66f, barrier + 2.2f, faceRoad: true);
                    Place("rusted_wheel_rim_01", 0.13f, -(barrier - 1.4f), yawOffset: 75f);
                    Place("concrete_road_barrier", 0.30f, barrier + 1.4f);
                    Place("concrete_road_barrier", 0.50f, -(barrier + 1.4f));
                    break;
                case MapId.MiamiCoastline:
                    Place("fire_hydrant", 0.18f, half - 0.6f);
                    Place("fire_hydrant", 0.74f, -(half - 0.6f));
                    Manholes(4);
                    Place("covered_car", 0.50f, -(barrier + 2.7f), faceRoad: true);
                    Place("portable_generator", 0.36f, barrier + 2.1f, faceRoad: true);
                    break;
                case MapId.DubaiDesertHighway:
                    ConcreteBarriers("concrete_road_barrier_02", 8, 0.06f);
                    Place("power_box_01", 0.40f, barrier + 1.1f);
                    Place("utility_box_01", 0.72f, -(barrier + 1.1f));
                    break;
                case MapId.AlpineMountainPass:
                    ConcreteBarriers("concrete_road_barrier", 6, 0.08f);
                    Place("utility_box_01", 0.50f, -(barrier + 1.0f));
                    break;
                case MapId.ItalianCoast:
                    ConcreteBarriers("concrete_road_barrier_02", 4, 0.12f);
                    Place("utility_box_01", 0.30f, barrier + 1.1f);
                    break;
                case MapId.HyperloopGrandCircuit:
                    ConcreteBarriers("concrete_road_barrier", 6, 0.09f);
                    Place("portable_generator", 0.28f, barrier + 2.0f, faceRoad: true);
                    Place("portable_generator", 0.62f, -(barrier + 2.0f), faceRoad: true);
                    Place("power_box_01", 0.45f, barrier + 1.1f);
                    Place("power_box_01", 0.80f, -(barrier + 1.1f));
                    break;
            }
        }

        /// <summary>
        /// Where the spline climbs, drops concrete viaduct pillars down to the flat ground so the
        /// elevated road reads as a real elevated highway instead of floating geometry.
        /// </summary>
        private static void BuildViaductPillars(TrackDefinition def, RacingSpline spline, Transform parent)
        {
            var mat = Mat(new Color(0.40f, 0.40f, 0.42f));
            float step = 16f / Mathf.Max(1f, spline.Length);
            for (float t = 0f; t < 1f; t += step)
            {
                Vector3 c = spline.Sample(t);
                if (c.y < 1.6f) continue;
                Vector3 tang = spline.Tangent(t).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;
                foreach (float side in new[] { -def.roadWidth * 0.34f, def.roadWidth * 0.34f })
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    p.name = "ViaductPillar";
                    DestroyCollider(p);
                    p.transform.SetParent(parent, false);
                    float h = c.y + 0.3f;
                    p.transform.position = c + right * side + Vector3.up * (h * 0.5f - 0.25f);
                    p.transform.localScale = new Vector3(1.1f, h * 0.5f, 1.1f);
                    p.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
        }

        /// <summary>
        /// Scatters CC0 road-surface decals (ambientCG AsphaltDamage repair patches +
        /// RoadLines019A worn yellow markings, all CC0) on the road ribbon. Cosmetic only:
        /// no colliders, transparent URP materials, 4 cm above the road to avoid z-fighting.
        /// Markings follow the road direction; repair patches are random rotations.
        /// </summary>
        private static GameObject BuildRoadDecals(TrackDefinition def, RacingSpline spline)
        {
            var patchTex = Resources.Load<Texture2D>("Decals/Decal_AsphaltPatch");
            var patchNormal = Resources.Load<Texture2D>("Decals/Decal_AsphaltPatch_Normal");
            var boxTex = Resources.Load<Texture2D>("Decals/Decal_MarkBox");
            var arrowTex = Resources.Load<Texture2D>("Decals/Decal_MarkArrow");
            var hatchTex = Resources.Load<Texture2D>("Decals/Decal_MarkHatch");
            if (patchTex == null && boxTex == null && arrowTex == null && hatchTex == null) return null;

            var root = new GameObject("RoadDecals");
            var patchMat = patchTex != null ? MakeDecalMaterial(patchTex, patchNormal, new Color(1f, 1f, 1f, 0.92f)) : null;
            var boxMat = boxTex != null ? MakeDecalMaterial(boxTex, null, new Color(1f, 1f, 1f, 0.5f)) : null;      // faded box junction
            var arrowMat = arrowTex != null ? MakeDecalMaterial(arrowTex, null, new Color(1f, 1f, 1f, 0.55f)) : null; // lane-use arrow
            var hatchMat = hatchTex != null ? MakeDecalMaterial(hatchTex, null, new Color(1f, 1f, 1f, 0.45f)) : null; // chevron hatch

            var rng = new System.Random(def.id.GetHashCode() ^ 0x3f2c91);
            float halfRoad = def.roadWidth * 0.5f;

            void Place(Material mat, float t, float lateral, float size, float yaw, string name)
            {
                if (mat == null) return;
                Vector3 center = spline.Sample(t);
                Vector3 right = Vector3.Cross(Vector3.up, spline.Tangent(t).normalized).normalized;
                Vector3 pos = center + right * lateral + Vector3.up * (center.y + 0.04f);
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
                go.transform.localScale = new Vector3(size, size, 1f);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mf.sharedMesh = QuadMesh();
                mr.sharedMaterial = mat;
            }

            // Asphalt repair patches: spread evenly down the track with jitter.
            const int patchCount = 18;
            for (int i = 0; i < patchCount; i++)
            {
                float t = Mathf.Repeat((i + 0.5f) / patchCount + ((float)rng.NextDouble() - 0.5f) * 0.02f, 1f);
                float lateral = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Max(0.5f, halfRoad - 1.1f);
                float size = 1.7f + (float)rng.NextDouble() * 2.2f;
                Place(patchMat, t, lateral, size, (float)rng.NextDouble() * 360f, "DecalAsphaltPatch");
            }

            // Box junction crosshatch: 2 per lap near the start/finish area.
            const int boxCount = 2;
            for (int i = 0; i < boxCount; i++)
            {
                float t = Mathf.Repeat(0.035f + i * 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.01f, 1f);
                Vector3 tang = spline.Tangent(t).normalized;
                float yaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg + 180f;
                Place(boxMat, t, 0f, Mathf.Min(def.roadWidth, 7.5f), yaw, "DecalMarkBox");
            }

            // Lane-use arrows: aligned with travel direction.
            const int arrowCount = 6;
            for (int i = 0; i < arrowCount; i++)
            {
                float t = Mathf.Repeat((i * 0.157f) + 0.09f + ((float)rng.NextDouble() - 0.5f) * 0.02f, 1f);
                Vector3 tang = spline.Tangent(t).normalized;
                float yaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg + 180f;
                float lateral = (i % 2 == 0 ? -1f : 1f) * (halfRoad - 1.6f);
                Place(arrowMat, t, lateral, 2.2f, yaw, "DecalMarkArrow");
            }

            // Chevron hatch blocks: at the road edges, aligned with the road like painted shoulder warnings.
            const int hatchCount = 8;
            for (int i = 0; i < hatchCount; i++)
            {
                float t = Mathf.Repeat((i * 0.118f) + 0.045f + ((float)rng.NextDouble() - 0.5f) * 0.02f, 1f);
                Vector3 tang = spline.Tangent(t).normalized;
                float yaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg + 180f + ((float)rng.NextDouble() - 0.5f) * 8f;
                float lateral = (i % 2 == 0 ? -1f : 1f) * (halfRoad - 0.55f);
                float size = 1.9f + (float)rng.NextDouble() * 0.9f;
                Place(hatchMat, t, lateral, size, yaw, "DecalMarkHatch");
            }
            return root;
        }

        private static Mesh _quadMesh;
        private static Mesh QuadMesh()
        {
            if (_quadMesh != null) return _quadMesh;
            var mesh = new Mesh { name = "ApexDecalQuad" };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),  new Vector3(0.5f, 0.5f, 0f),
            });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateNormals();
            _quadMesh = mesh;
            return mesh;
        }

        private static Material MakeDecalMaterial(Texture2D tex, Texture2D normal, Color tint)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = "ApexDecal_" + (tex != null ? tex.name : "missing") };
            // URP Lit transparent configuration (alpha blend, no depth write).
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.anisoLevel = 4;
                m.mainTexture = tex;
                m.SetFloat("_Metallic", 0.0f);
                m.SetFloat("_Smoothness", 0.35f);
            }
            m.color = tint;
            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Clamp;
                normal.anisoLevel = 4;
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 0.85f);
            }
            return m;
        }

        private static Texture2D GenerateAsphaltTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rand = new System.Random(1337);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = (float)(rand.NextDouble() * 0.28 + 0.36);
                // Lane markings: two dashed centre lines.
                bool laneMark = (Mathf.Abs(x - size * 0.5f) < 3f) && (y % 64) < 32;
                tex.SetPixel(x, y, laneMark ? new Color(0.85f, 0.85f, 0.82f) : new Color(n, n, n, 1f));
            }
            tex.Apply();
            return tex;
        }

        private static GameObject BuildBarriers(TrackDefinition def, RacingSpline spline)
        {
            var root = new GameObject("Barriers");
            var matL = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            matL.color = new Color(0.75f, 0.75f, 0.78f);
            matL.SetFloat("_Metallic", 0.6f);
            matL.SetFloat("_Smoothness", 0.35f);

            const int segments = 200;
            for (int i = 0; i < segments; i++)
            {
                float t = (float)i / segments;
                Vector3 center = spline.Sample(t);
                Vector3 tangent = spline.Tangent(t).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                foreach (float side in new[] { def.barrierOffset, -def.barrierOffset })
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.name = "Barrier";
                    wall.transform.SetParent(root.transform, false);
                    wall.transform.position = center + right * side + Vector3.up * 0.55f;
                    wall.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
                    wall.transform.localScale = new Vector3(0.35f, 1.1f, spline.Length / segments * 1.05f);
                    wall.GetComponent<Renderer>().sharedMaterial = matL;
                }
            }
            return root;
        }

        private static void BuildStartGantry(TrackDefinition def, RacingSpline spline, Transform parent)
        {
            Vector3 p0 = spline.Sample(0f);
            Vector3 tangent = spline.Tangent(0f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = new Color(0.12f, 0.12f, 0.15f) };

            foreach (float side in new[] { def.barrierOffset, -def.barrierOffset })
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "GantryPost";
                post.transform.SetParent(parent, false);
                post.transform.position = p0 + right * side + Vector3.up * 2.75f;
                post.transform.localScale = new Vector3(0.5f, 2.75f, 0.5f);
                post.GetComponent<Renderer>().sharedMaterial = mat;
            }
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "GantryBeam";
            beam.transform.SetParent(parent, false);
            beam.transform.position = p0 + Vector3.up * 5.6f;
            beam.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            beam.transform.localScale = new Vector3(def.barrierOffset * 2f + 1f, 0.7f, 0.7f);
            var beamMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = new Color(0.9f, 0.15f, 0.12f) };
            beamMat.EnableKeyword("_EMISSION");
            beamMat.SetColor("_EmissionColor", new Color(0.9f, 0.12f, 0.1f) * 1.6f);
            beam.GetComponent<Renderer>().sharedMaterial = beamMat;
        }

        private static void BuildProps(TrackDefinition def, RacingSpline spline, Transform parent)
        {
            if (def.props == null) return;
            var rng = new System.Random(def.id.GetHashCode());
            foreach (var prop in def.props)
            {
                if (Mathf.Approximately(prop.startT, prop.endT))
                {
                    PlaceProp(def, spline, parent, prop, prop.startT, rng);
                    continue;
                }
                float arcLength = spline.Length * (prop.endT - prop.startT);
                int count = Mathf.Max(1, Mathf.FloorToInt(arcLength / Mathf.Max(1f, prop.spacing)));
                for (int i = 0; i <= count; i++)
                {
                    float t = Mathf.Lerp(prop.startT, prop.endT, count == 0 ? 0f : (float)i / count);
                    PlaceProp(def, spline, parent, prop, t, rng);
                }
            }
        }

        private static void PlaceProp(TrackDefinition def, RacingSpline spline, Transform parent, EnvProp prop, float t, System.Random rng)
        {
            Vector3 center = spline.Sample(t);
            Vector3 tangent = spline.Tangent(t).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            Vector3 pos = center + right * prop.lateralOffset + Vector3.up * prop.height;
            Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up);

            switch (prop.kind)
            {
                case PropKind.NeonSign: PlaceNeonSign(def, parent, pos, rot, rng); break;
                case PropKind.LampPost: PlaceLampPost(parent, pos, rot, def.night); break;
                case PropKind.Billboard: PlaceBillboard(parent, pos, rot, rng); break;
                case PropKind.AdvertisingBoard: PlaceBillboard(parent, pos, rot, rng); break;
                case PropKind.Gantry: PlaceGanetry(parent, pos, rot, def); break;
                case PropKind.CityBlock: PlaceCityBlock(parent, pos, rot, rng); break;
                case PropKind.TunnelShell: PlaceTunnelSegment(parent, center, tangent, def); break;
                case PropKind.Warehouse: PlaceBox(parent, pos, rot, new Vector3(26f, 8f, 16f), new Color(0.32f, 0.31f, 0.29f)); break;
                case PropKind.ContainerStack: PlaceContainerStack(parent, pos, rot, rng); break;
                case PropKind.PineTree: PlaceTree(parent, pos, new Color(0.13f, 0.30f, 0.12f), 5f + (float)rng.NextDouble() * 3f); break;
                case PropKind.SnowPine: PlaceTree(parent, pos, new Color(0.75f, 0.82f, 0.80f), 5f + (float)rng.NextDouble() * 3f); break;
                case PropKind.PalmTree: PlacePalm(parent, pos, rng); break;
                case PropKind.CliffRock: PlaceBox(parent, pos, rot, new Vector3(10f + (float)rng.NextDouble() * 14f, 7f + (float)rng.NextDouble() * 9f, 8f), new Color(0.42f, 0.40f, 0.38f)); break;
                case PropKind.DuneMound: PlaceSphere(parent, pos, new Vector3(18f + (float)rng.NextDouble() * 20f, 3f + (float)rng.NextDouble() * 2.2f, 12f), new Color(0.80f, 0.70f, 0.48f)); break;
                case PropKind.SpectatorStand: PlaceBox(parent, pos, rot, new Vector3(14f, 3.5f, 5f), new Color(0.55f, 0.10f, 0.10f)); break;
            }
        }

        private static Material Mat(Color c, float emission = 0f, bool unlit = false)
        {
            var m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")
                                 ?? Shader.Find(unlit ? "Unlit/Color" : "Standard")) { color = c };
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
            return m;
        }

        private static void PlaceNeonSign(TrackDefinition def, Transform parent, Vector3 pos, Quaternion rot, System.Random rng)
        {
            Color[] palette =
            {
                new Color(1f, 0.08f, 0.45f), new Color(0.05f, 0.95f, 1f), new Color(0.62f, 0.15f, 1f),
                new Color(1f, 0.55f, 0.05f), new Color(0.1f, 1f, 0.35f)
            };
            Color c = palette[rng.Next(palette.Length)];
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "NeonSign";
            DestroyCollider(sign);
            sign.transform.SetParent(parent, false);
            sign.transform.position = pos + Vector3.right * ((float)rng.NextDouble() - 0.5f) * 2f;
            sign.transform.rotation = rot * Quaternion.Euler(0f, 0f, 0f);
            sign.transform.localScale = new Vector3(3.4f + (float)rng.NextDouble() * 4f, 1.2f + (float)rng.NextDouble() * 2.2f, 1f);
            sign.GetComponent<Renderer>().sharedMaterial = Mat(c, 2.6f, true);
            var light = new GameObject("NeonGlow").AddComponent<Light>();
            light.transform.SetParent(sign.transform, false);
            light.transform.localPosition = new Vector3(0f, 0f, -1.5f);
            light.type = LightType.Point;
            light.color = c;
            light.range = 9f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        private static void PlaceLampPost(Transform parent, Vector3 pos, Quaternion rot, bool night)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "LampPost";
            DestroyCollider(pole);
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos + Vector3.up * 2.4f;
            pole.transform.localScale = new Vector3(0.22f, 2.4f, 0.22f);
            pole.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.16f, 0.16f, 0.17f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyCollider(head);
            head.transform.SetParent(pole.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.05f, 0.35f);
            head.transform.localScale = new Vector3(1.4f, 0.12f, 0.5f);
            head.GetComponent<Renderer>().sharedMaterial = Mat(new Color(1f, 0.95f, 0.8f), night ? 2.4f : 0.2f, true);
            if (night)
            {
                var light = new GameObject("LampLight").AddComponent<Light>();
                light.transform.SetParent(head.transform, false);
                light.transform.localPosition = new Vector3(0f, -0.5f, 0f);
                light.type = LightType.Point;
                light.range = 14f;
                light.intensity = 1.1f;
                light.shadows = LightShadows.None;
            }
        }

        private static void PlaceBillboard(Transform parent, Vector3 pos, Quaternion rot, System.Random rng)
        {
            Color[] colors = { new Color(0.9f, 0.25f, 0.15f), new Color(0.1f, 0.45f, 0.95f), new Color(0.95f, 0.8f, 0.1f) };
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "BillboardPole";
            DestroyCollider(pole);
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos + Vector3.up * 2.6f;
            pole.transform.localScale = new Vector3(0.35f, 2.6f, 0.35f);
            pole.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.2f, 0.2f, 0.2f));
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyCollider(board);
            board.transform.SetParent(pole.transform, false);
            board.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            board.transform.localScale = new Vector3(5.2f, 1.9f, 0.25f);
            board.GetComponent<Renderer>().sharedMaterial = Mat(colors[rng.Next(colors.Length)], 0.7f, true);
        }

        private static void PlaceGanetry(Transform parent, Vector3 pos, Quaternion rot, TrackDefinition def)
        {
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "SignGantry";
            DestroyCollider(beam);
            beam.transform.SetParent(parent, false);
            beam.transform.position = pos + Vector3.up * 5.6f;
            beam.transform.rotation = rot;
            beam.transform.localScale = new Vector3(def.barrierOffset * 2f, 0.55f, 0.55f);
            beam.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.10f, 0.35f, 0.12f), 0.9f, true);
        }

        private static void PlaceCityBlock(Transform parent, Vector3 pos, Quaternion rot, System.Random rng)
        {
            float h = 14f + (float)rng.NextDouble() * 46f;
            float w = 12f + (float)rng.NextDouble() * 18f;
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "CityBlock";
            block.transform.SetParent(parent, false);
            block.transform.position = pos + Vector3.up * (h * 0.5f - 0.5f);
            block.transform.rotation = rot;
            block.transform.localScale = new Vector3(w, h, w * 0.8f);
            float shade = 0.08f + (float)rng.NextDouble() * 0.10f;
            block.GetComponent<Renderer>().sharedMaterial = Mat(new Color(shade * 1.1f, shade * 1.05f, shade * 1.5f));
        }

        private static void PlaceTunnelSegment(Transform parent, Vector3 center, Vector3 tangent, TrackDefinition def)
        {
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "TunnelRib";
            DestroyCollider(frame);
            frame.transform.SetParent(parent, false);
            frame.transform.position = center + Vector3.up * (4.4f);
            frame.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            frame.transform.localScale = new Vector3(def.barrierOffset * 2f + 2.4f, 0.5f, 0.9f);
            frame.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.14f, 0.14f, 0.16f));
        }

        private static void PlaceContainerStack(Transform parent, Vector3 pos, Quaternion rot, System.Random rng)
        {
            Color[] cont = { new Color(0.75f, 0.2f, 0.1f), new Color(0.1f, 0.35f, 0.6f), new Color(0.15f, 0.5f, 0.2f), new Color(0.6f, 0.5f, 0.1f) };
            for (int i = 0; i < 3; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "Container";
                DestroyCollider(box);
                box.transform.SetParent(parent, false);
                box.transform.position = pos + Vector3.up * (1.3f + i * 2.6f);
                box.transform.rotation = rot;
                box.transform.localScale = new Vector3(6f, 2.5f, 2.4f);
                box.GetComponent<Renderer>().sharedMaterial = Mat(cont[rng.Next(cont.Length)]);
            }
        }

        private static void PlaceTree(Transform parent, Vector3 pos, Color color, float height)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyCollider(trunk);
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = pos + Vector3.up * (height * 0.25f);
            trunk.transform.localScale = new Vector3(0.5f, height * 0.25f, 0.5f);
            trunk.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.28f, 0.18f, 0.1f));
            var crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyCollider(crown);
            crown.transform.SetParent(trunk.transform, false);
            crown.transform.localPosition = new Vector3(0f, height * 0.42f, 0f);
            crown.transform.localScale = new Vector3(4.2f, height * 0.32f, 4.2f);
            crown.GetComponent<Renderer>().sharedMaterial = Mat(color);
        }

        private static void PlacePalm(Transform parent, Vector3 pos, System.Random rng)
        {
            float h = 5f + (float)rng.NextDouble() * 2.5f;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyCollider(trunk);
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = pos + Vector3.up * (h * 0.5f);
            trunk.transform.rotation = Quaternion.Euler(6f, 0f, 6f);
            trunk.transform.localScale = new Vector3(0.45f, h * 0.5f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.35f, 0.27f, 0.18f));
            var fronds = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyCollider(fronds);
            fronds.transform.SetParent(trunk.transform, false);
            fronds.transform.localPosition = new Vector3(0f, h * 0.55f, 0f);
            fronds.transform.localScale = new Vector3(3.4f, 1.0f, 3.4f);
            fronds.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.15f, 0.42f, 0.15f));
        }

        private static void PlaceSphere(Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyCollider(s);
            s.transform.SetParent(parent, false);
            s.transform.position = pos;
            s.transform.localScale = scale;
            s.GetComponent<Renderer>().sharedMaterial = Mat(color);
        }

        private static void PlaceBox(Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Color color)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "Prop";
            b.transform.SetParent(parent, false);
            b.transform.position = pos + Vector3.up * (scale.y * 0.5f - 0.2f);
            b.transform.rotation = rot;
            b.transform.localScale = scale;
            b.GetComponent<Renderer>().sharedMaterial = Mat(color);
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
        }

        private static Vector3[] BuildCheckpointGates(RacingSpline spline, int count)
        {
            var gates = new Vector3[count];
            for (int i = 0; i < count; i++) gates[i] = spline.Sample((float)i / count);
            return gates;
        }
    }
}
