using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Deterministic procedural mesh generators for the Chhalawa Himalayan horror environment.
    /// Every generator uses a fixed seed (System.Random, never UnityEngine.Random) so repeated
    /// runs produce byte-identical meshes. Meshes are written as .asset files under
    /// Assets/_Project/Art/Meshes.
    /// </summary>
    public static class ProceduralMeshKit
    {
        private const string MeshFolder = "Assets/_Project/Art/Meshes";

        // UV projection axes for axis-aligned faces (UVs are always in metres).
        private const int AxisXY = 0;
        private const int AxisZY = 1;
        private const int AxisXZ = 2;

        [MenuItem("CHHALAWA/Generate Art Meshes")]
        public static void GenerateAll()
        {
            EnsureFolder(MeshFolder);

            var report = new StringBuilder(2048);
            report.AppendLine("[ProceduralMeshKit] Generating Chhalawa art meshes into " + MeshFolder);

            SaveAsset(BuildKathKuniWall(), "KathKuniWall_4m", report);
            SaveAsset(BuildSlateRoofTile(), "SlateRoofTile", report);
            SaveAsset(BuildDeodarTreeLod0(), "DeodarTree_LOD0", report);
            SaveAsset(BuildDeodarTreeLod1(), "DeodarTree_LOD1", report);
            SaveAsset(BuildSnowBank(), "SnowBank_3m", report);
            SaveAsset(BuildWoodBeam(), "WoodBeam_3m", report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            report.AppendLine("[ProceduralMeshKit] Done.");
            Debug.Log(report.ToString());
        }

        // ------------------------------------------------------------------
        // KathKuniWall_4m : 4 m x 3 m x 0.5 m timber-and-stone wall module
        // ------------------------------------------------------------------
        private static Mesh BuildKathKuniWall()
        {
            var b = new MeshBuilder();
            var rng = new System.Random(90210);

            const float halfW = 2f;        // 4 m wide
            const float halfD = 0.25f;     // 0.5 m thick
            const float wallTop = 3f;
            const float plinthTop = 0.34f;
            const float joint = 0.02f;     // recessed mortar joint between blocks
            const float faceInset = 0.012f; // stones sit slightly behind the wall plane

            // Plinth course: five large foundation stones with a small overhang.
            const int plinthStones = 5;
            float plinthW = (halfW * 2f) / plinthStones;
            for (int i = 0; i < plinthStones; i++)
            {
                float x0 = -halfW + i * plinthW + joint * 0.5f;
                float x1 = x0 + plinthW - joint;
                float overhang = 0.02f + 0.012f * (float)rng.NextDouble();
                float depthJitter = 0.004f * (float)rng.NextDouble();
                b.AddBox(
                    new Vector3(x0, -0.03f, -halfD - overhang + depthJitter),
                    new Vector3(x1, plinthTop - 0.006f, halfD + overhang - depthJitter));
            }

            // Alternating courses: even = deodar timber beam, odd = stone rubble.
            const int courseCount = 8;
            float courseH = (wallTop - plinthTop) / courseCount;
            for (int c = 0; c < courseCount; c++)
            {
                float y0 = plinthTop + c * courseH;
                float y1 = y0 + courseH;

                if ((c & 1) == 0)
                {
                    // Two deodar beams per course, recessed 6 mm behind the stone face.
                    for (int s = 0; s < 2; s++)
                    {
                        float x0 = -halfW + s * halfW + (s == 0 ? 0f : joint * 0.5f);
                        float x1 = -halfW + (s + 1) * halfW - (s == 1 ? 0f : joint * 0.5f);
                        b.AddBox(
                            new Vector3(x0, y0 + 0.008f, -halfD + faceInset + 0.006f),
                            new Vector3(x1, y1 - 0.008f, halfD - faceInset - 0.006f));
                    }
                }
                else
                {
                    // Rubble stone course: 5 to 7 stones of jittered width and depth.
                    int count = 5 + rng.Next(3);
                    var weights = new float[count];
                    float sum = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        weights[i] = 0.7f + 0.6f * (float)rng.NextDouble();
                        sum += weights[i];
                    }

                    float cursor = -halfW;
                    for (int i = 0; i < count; i++)
                    {
                        float stoneW = (weights[i] / sum) * (halfW * 2f);
                        float x0 = cursor + joint * 0.5f;
                        float x1 = cursor + stoneW - joint * 0.5f;
                        float depthJitter = 0.012f * (float)rng.NextDouble();
                        float liftJitter = 0.010f * (float)rng.NextDouble();
                        b.AddBox(
                            new Vector3(x0, y0 + joint * 0.5f + liftJitter, -halfD + faceInset + depthJitter),
                            new Vector3(x1, y1 - joint * 0.5f, halfD - faceInset - depthJitter));
                        cursor += stoneW;
                    }
                }
            }

            return b.ToMesh("KathKuniWall_4m");
        }

        // ------------------------------------------------------------------
        // SlateRoofTile : 0.45 m x 0.32 m overlapping slate with sag and a chipped corner
        // ------------------------------------------------------------------
        private static Mesh BuildSlateRoofTile()
        {
            var b = new MeshBuilder();
            const int nx = 9;
            const int ny = 7;
            const float w = 0.45f;
            const float h = 0.32f;
            const float thick = 0.012f;
            const float sag = 0.010f;
            const float camber = 0.004f;

            int stride = nx + 1;
            int total = stride * (ny + 1);
            var top = new int[total];
            var bot = new int[total];

            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    int k = j * stride + i;
                    float u = i / (float)nx;
                    float v = j / (float)ny;
                    float x = (u - 0.5f) * w;
                    float y = (v - 0.5f) * h;

                    // Hand-split irregularity, stable per grid vertex.
                    x += (Hash01(k * 2) - 0.5f) * 0.0025f;
                    y += (Hash01(k * 2 + 1) - 0.5f) * 0.0025f;

                    // Chipped corner around (+w/2, -h/2).
                    float dx = w * 0.5f - x;
                    float dy = y + h * 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    const float chipR = 0.075f;
                    if (dist < chipR)
                    {
                        float t = 1f - dist / chipR;
                        float cut = t * t * 0.05f;
                        x -= cut * 0.72f;
                        y += cut * 0.72f;
                    }

                    // Sag along the slope plus a light cross-camber.
                    float z = -sag * 4f * u * (1f - u) - camber * 4f * v * (1f - v);
                    var uv = new Vector2(x + w * 0.5f, y + h * 0.5f);

                    top[k] = b.AddVertex(new Vector3(x, y, thick * 0.5f + z), uv);
                    bot[k] = b.AddVertex(new Vector3(x, y, -thick * 0.5f + z), uv);
                }
            }

            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int k = j * stride + i;
                    b.AddQuadIndices(top[k], top[k + 1], top[k + stride + 1], top[k + stride]);
                    b.AddQuadIndices(bot[k], bot[k + stride], bot[k + stride + 1], bot[k + 1]);
                }
            }

            // Rim: walk the boundary once and stitch top to bottom.
            var loop = new List<int>(2 * (nx + ny));
            for (int i = 0; i < nx; i++) loop.Add(i);
            for (int j = 0; j < ny; j++) loop.Add(j * stride + nx);
            for (int i = nx; i > 0; i--) loop.Add(ny * stride + i);
            for (int j = ny; j > 0; j--) loop.Add(j * stride);

            int n = loop.Count;
            var rimU = new float[n + 1];
            for (int k = 0; k < n; k++)
            {
                int k1 = (k + 1) % n;
                rimU[k + 1] = rimU[k] + Vector3.Distance(b.GetPosition(top[loop[k]]), b.GetPosition(top[loop[k1]]));
            }

            for (int k = 0; k < n; k++)
            {
                int k1 = (k + 1) % n;
                // The rim gets its own vertices: a crisp 90 degree edge and a valid UV quad.
                Vector3 b0 = b.GetPosition(bot[loop[k]]);
                Vector3 b1 = b.GetPosition(bot[loop[k1]]);
                Vector3 t1 = b.GetPosition(top[loop[k1]]);
                Vector3 t0 = b.GetPosition(top[loop[k]]);
                int i0 = b.AddVertex(b0, new Vector2(rimU[k], 0f));
                int i1 = b.AddVertex(b1, new Vector2(rimU[k + 1], 0f));
                int i2 = b.AddVertex(t1, new Vector2(rimU[k + 1], thick));
                int i3 = b.AddVertex(t0, new Vector2(rimU[k], thick));
                b.AddQuadIndices(i0, i1, i2, i3);
            }

            return b.ToMesh("SlateRoofTile");
        }

        // ------------------------------------------------------------------
        // DeodarTree_LOD0 / LOD1 : tapered trunk plus three tiers of crossed foliage cards
        // ------------------------------------------------------------------
        private static Mesh BuildDeodarTreeLod0()
        {
            // 8 sides x 7 rings (112 tris) + 600 crossed cards (2400 tris) = 2512 tris.
            return BuildDeodar(
                "DeodarTree_LOD0",
                sides: 8,
                rings: 7,
                tierBranchCounts: new[] { 220, 200, 180 },
                trunkHeight: 7.5f,
                baseRadius: 0.24f,
                tipRadius: 0.075f,
                canopyRadius: 1.55f,
                cardLengthScale: 0.95f,
                cardAspect: 0.62f,
                seed: 4101);
        }

        private static Mesh BuildDeodarTreeLod1()
        {
            // 6 sides x 4 rings (48 tris) + 163 crossed cards (652 tris) = 700 tris.
            return BuildDeodar(
                "DeodarTree_LOD1",
                sides: 6,
                rings: 4,
                tierBranchCounts: new[] { 61, 54, 48 },
                trunkHeight: 7.5f,
                baseRadius: 0.24f,
                tipRadius: 0.075f,
                canopyRadius: 1.55f,
                cardLengthScale: 1.35f,
                cardAspect: 0.80f,
                seed: 4102);
        }

        private static Mesh BuildDeodar(
            string meshName,
            int sides,
            int rings,
            int[] tierBranchCounts,
            float trunkHeight,
            float baseRadius,
            float tipRadius,
            float canopyRadius,
            float cardLengthScale,
            float cardAspect,
            int seed)
        {
            var b = new MeshBuilder(withColors: true);
            var rng = new System.Random(seed);

            float TrunkBend(float t) => 0.16f * Mathf.Sin(t * 1.9f) * t;
            float TrunkDepth(float t) => 0.05f * t;
            float TrunkRadius(float t) => Mathf.Lerp(baseRadius, tipRadius, Mathf.Pow(t, 0.85f));

            // --- trunk ---
            var ringCenter = new Vector3[rings];
            for (int r = 0; r < rings; r++)
            {
                float t = rings > 1 ? r / (float)(rings - 1) : 0f;
                ringCenter[r] = new Vector3(TrunkBend(t), trunkHeight * t, TrunkDepth(t));
            }

            int trunkStart = b.VertexCount;
            float circumference = 2f * Mathf.PI * baseRadius;
            for (int r = 0; r < rings; r++)
            {
                float t = rings > 1 ? r / (float)(rings - 1) : 0f;
                float radius = TrunkRadius(t);
                float sway = Mathf.Clamp01(t) * 0.25f;
                for (int s = 0; s <= sides; s++)
                {
                    float a = (s % sides) / (float)sides * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 p = ringCenter[r] + dir * radius;
                    var uv = new Vector2(s / (float)sides * circumference, ringCenter[r].y);
                    b.AddVertex(p, uv, new Color(sway, 0f, 0f, 1f));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = trunkStart + r * (sides + 1) + s;      // bottom, current
                    int bb = a + 1;                                 // bottom, next
                    int c = a + sides + 2;                          // top, next
                    int d = a + sides + 1;                          // top, current
                    b.AddQuadIndices(a, d, c, bb);                  // outward winding
                }
            }

            // Bottom cap.
            Vector3 bottomCenter = ringCenter[0] + new Vector3(0f, -0.01f, 0f);
            int bc = b.AddVertex(bottomCenter, new Vector2(bottomCenter.x, bottomCenter.z + 0.5f), new Color(0f, 0f, 0f, 1f));
            for (int s = 0; s < sides; s++)
            {
                b.AddTriangle(bc, trunkStart + s, trunkStart + s + 1);
            }

            // Top cap.
            int topRing = trunkStart + (rings - 1) * (sides + 1);
            Vector3 topCenter = ringCenter[rings - 1] + new Vector3(0f, 0.06f, 0f);
            int tc = b.AddVertex(topCenter, new Vector2(topCenter.x, topCenter.z + 0.5f), new Color(0.3f, 0f, 0f, 1f));
            for (int s = 0; s < sides; s++)
            {
                b.AddTriangle(tc, topRing + s + 1, topRing + s);
            }

            // --- three branch tiers of crossed foliage cards ---
            float[] tierHeight = { 0.40f, 0.60f, 0.79f };
            float[] tierScale = { 1.0f, 0.84f, 0.66f };
            for (int t = 0; t < 3; t++)
            {
                int count = tierBranchCounts[t];
                for (int i = 0; i < count; i++)
                {
                    float spin = (i + t * 0.37f) / count * Mathf.PI * 2f;
                    float hFrac = Mathf.Clamp01(tierHeight[t] + 0.035f * (float)rng.NextDouble());
                    float h = trunkHeight * hFrac;
                    float radius = TrunkRadius(hFrac);
                    var center = new Vector3(TrunkBend(hFrac), h, TrunkDepth(hFrac));
                    var outward = new Vector3(Mathf.Cos(spin), 0f, Mathf.Sin(spin));

                    Vector3 origin = center + outward * (radius * 0.9f);
                    float tilt = Mathf.Lerp(0.55f, 0.18f, t) + 0.12f * (float)rng.NextDouble();
                    Vector3 dir = (outward * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)).normalized;

                    float reach = Mathf.Max(0.18f, canopyRadius - radius);
                    float len = Mathf.Max(0.25f, reach * cardLengthScale * tierScale[t] * (0.75f + 0.3f * (float)rng.NextDouble()));
                    float hgt = Mathf.Max(0.18f, len * cardAspect);

                    int cell = (i + t * 3) % 16;
                    AddFoliageCard(b, origin, dir, len, hgt, cell);
                }
            }

            return b.ToMesh(meshName);
        }

        /// <summary>Two perpendicular quads sharing a branch axis, UVs sampled from a 4x4 atlas.</summary>
        private static void AddFoliageCard(MeshBuilder b, Vector3 origin, Vector3 dir, float len, float hgt, int atlasCell)
        {
            Vector3 mid = origin + dir * (len * 0.5f);
            Vector3 a1 = dir * (len * 0.5f);

            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(dir, Vector3.forward);
            side.Normalize();

            Vector3 a2 = Vector3.up * (hgt * 0.5f);
            Vector3 a2Cross = side * (hgt * 0.5f);

            float u0 = (atlasCell % 4) * 0.25f;
            float v0 = (atlasCell / 4) * 0.25f;
            const float du = 0.25f;

            AddCardQuad(b, mid, a1, a2, u0, v0, du);
            AddCardQuad(b, mid, a1, a2Cross, u0, v0, du);
        }

        private static void AddCardQuad(MeshBuilder b, Vector3 mid, Vector3 a1, Vector3 a2, float u0, float v0, float du)
        {
            Vector3 p0 = mid - a1 - a2;
            Vector3 p1 = mid + a1 - a2;
            Vector3 p2 = mid + a1 + a2;
            Vector3 p3 = mid - a1 + a2;

            var inner = new Color(0.12f, 0f, 0f, 1f);
            var outer = new Color(1f, 0f, 0f, 1f);

            b.AddQuad(p0, p1, p2, p3,
                new Vector2(u0, v0),
                new Vector2(u0 + du, v0),
                new Vector2(u0 + du, v0 + du),
                new Vector2(u0, v0 + du),
                inner, outer, outer, inner);
        }

        // ------------------------------------------------------------------
        // SnowBank_3m : 3 m wide, 1 m tall wind-shaped drift, smooth normals
        // ------------------------------------------------------------------
        private static Mesh BuildSnowBank()
        {
            var b = new MeshBuilder();
            var rng = new System.Random(7301);

            const int nx = 24;
            const int ny = 16;
            const float width = 3f;
            const float depth = 1.25f;
            const float peak = 1f;
            const float skirt = 0.06f;

            var phase = new float[3];
            for (int i = 0; i < phase.Length; i++) phase[i] = (float)rng.NextDouble() * Mathf.PI * 2f;

            int stride = nx + 1;
            int total = stride * (ny + 1);
            var height = new float[total];
            var flat = new Vector3[total];
            float maxHeight = 1e-4f;

            for (int j = 0; j <= ny; j++)
            {
                float v = j / (float)ny;
                for (int i = 0; i <= nx; i++)
                {
                    int k = j * stride + i;
                    float u = i / (float)nx;
                    float x = (u - 0.5f) * width;
                    float z = (v - 0.5f) * depth;

                    // Force the drift to reach y = 0 at the grid border.
                    float mask = Smooth01(u / 0.16f) * Smooth01((1f - u) / 0.16f)
                               * Smooth01(v / 0.20f) * Smooth01((1f - v) / 0.20f);

                    // Steep windward face (x < 0.35) and a long lee tail.
                    const float px = 0.35f;
                    float sigma = x < px ? 0.42f : 0.95f;
                    float main = Mathf.Exp(-((x - px) * (x - px)) / (2f * sigma * sigma))
                               * Mathf.Exp(-(z * z) / (2f * 0.30f * 0.30f));
                    float tail = 0.55f * Mathf.Exp(-((x + 0.55f) * (x + 0.55f)) / (2f * 0.80f * 0.80f))
                               * Mathf.Exp(-(z * z) / (2f * 0.22f * 0.22f));
                    float ripple = 0.03f * Mathf.Sin(x * 7.3f + phase[0]) * Mathf.Cos(z * 9.1f + phase[1]);

                    float h = Mathf.Max(0f, (main + tail + ripple) * mask);
                    height[k] = h;
                    if (h > maxHeight) maxHeight = h;
                    flat[k] = new Vector3(x, 0f, z);
                }
            }

            // Normalise so the drift is exactly 1 m tall.
            float scale = peak / maxHeight;
            var idx = new int[total];
            for (int k = 0; k < total; k++)
            {
                Vector3 p = flat[k];
                idx[k] = b.AddVertex(new Vector3(p.x, height[k] * scale, p.z),
                    new Vector2(p.x + width * 0.5f, p.z + depth * 0.5f));
            }

            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int k = j * stride + i;
                    b.AddQuadIndices(idx[k], idx[k + stride], idx[k + stride + 1], idx[k + 1]);
                }
            }

            // Closed skirt so the drift has no open edge and casts a solid shadow.
            var loop = new List<int>(2 * (nx + ny));
            for (int i = 0; i < nx; i++) loop.Add(idx[i]);
            for (int j = 0; j < ny; j++) loop.Add(idx[j * stride + nx]);
            for (int i = nx; i > 0; i--) loop.Add(idx[ny * stride + i]);
            for (int j = ny; j > 0; j--) loop.Add(idx[j * stride]);

            int n = loop.Count;

            // Arc length around the boundary: UVs along the perimeter never collapse,
            // which a flat (x, z) projection would do on the two long sides.
            var arc = new float[n + 1];
            for (int k = 0; k < n; k++)
            {
                Vector3 a = b.GetPosition(loop[k]);
                Vector3 c = b.GetPosition(loop[(k + 1) % n]);
                float edgeX = c.x - a.x;
                float edgeZ = c.z - a.z;
                arc[k + 1] = arc[k] + Mathf.Sqrt(edgeX * edgeX + edgeZ * edgeZ);
            }

            var topRing = new int[n];
            var bottomRing = new int[n];
            for (int k = 0; k < n; k++)
            {
                Vector3 p = b.GetPosition(loop[k]);
                topRing[k] = b.AddVertex(new Vector3(p.x, 0f, p.z), new Vector2(arc[k], skirt));
                bottomRing[k] = b.AddVertex(new Vector3(p.x, -skirt, p.z), new Vector2(arc[k], 0f));
            }

            for (int k = 0; k < n; k++)
            {
                int k1 = (k + 1) % n;
                b.AddQuadIndices(bottomRing[k1], bottomRing[k], topRing[k], topRing[k1]);
            }

            int center = b.AddVertex(new Vector3(0f, -skirt, 0f), new Vector2(arc[n] * 0.5f, -0.5f));
            for (int k = 0; k < n; k++)
            {
                int k1 = (k + 1) % n;
                b.AddTriangle(center, bottomRing[k], bottomRing[k1]);
            }

            return b.ToMesh("SnowBank_3m");
        }

        // ------------------------------------------------------------------
        // WoodBeam_3m : hand-hewn deodar beam, 3 m long, chamfered octagonal section
        // ------------------------------------------------------------------
        private static Mesh BuildWoodBeam()
        {
            var b = new MeshBuilder();
            var rng = new System.Random(5517);

            const int sides = 8;
            const float halfX = 0.15f;   // 0.30 m across
            const float halfY = 0.20f;   // 0.40 m deep
            const float chamfer = 0.045f;
            const float halfLen = 1.5f;

            var profile = new Vector2[sides];
            profile[0] = new Vector2(halfX - chamfer, -halfY);
            profile[1] = new Vector2(halfX, -halfY + chamfer);
            profile[2] = new Vector2(halfX, halfY - chamfer);
            profile[3] = new Vector2(halfX - chamfer, halfY);
            profile[4] = new Vector2(-halfX + chamfer, halfY);
            profile[5] = new Vector2(-halfX, halfY - chamfer);
            profile[6] = new Vector2(-halfX, -halfY + chamfer);
            profile[7] = new Vector2(-halfX + chamfer, -halfY);

            var perim = new float[sides + 1];
            for (int s = 0; s < sides; s++)
            {
                perim[s + 1] = perim[s] + Vector2.Distance(profile[s], profile[(s + 1) % sides]);
            }

            var ringZ = new[] { -halfLen, -halfLen * 0.34f, halfLen * 0.34f, halfLen };
            var rings = new Vector3[ringZ.Length][];
            for (int r = 0; r < ringZ.Length; r++)
            {
                rings[r] = new Vector3[sides];
                float taper = 1f - 0.02f * (r / (float)(ringZ.Length - 1));
                for (int s = 0; s < sides; s++)
                {
                    float jx = 0.006f * ((float)rng.NextDouble() * 2f - 1f);
                    float jy = 0.006f * ((float)rng.NextDouble() * 2f - 1f);
                    float jz = 0.004f * ((float)rng.NextDouble() * 2f - 1f);
                    rings[r][s] = new Vector3(profile[s].x * taper + jx, profile[s].y * taper + jy, ringZ[r] + jz);
                }
            }

            for (int r = 0; r < ringZ.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    Vector3 p0 = rings[r][s];
                    Vector3 p1 = rings[r][s1];
                    Vector3 p2 = rings[r + 1][s1];
                    Vector3 p3 = rings[r + 1][s];
                    b.AddQuad(p0, p1, p2, p3,
                        new Vector2(p0.z + halfLen, perim[s]),
                        new Vector2(p1.z + halfLen, perim[s + 1]),
                        new Vector2(p2.z + halfLen, perim[s + 1]),
                        new Vector2(p3.z + halfLen, perim[s]),
                        Color.white, Color.white, Color.white, Color.white);
                }
            }

            AddBeamCap(b, rings[0], true, halfX, halfY);
            AddBeamCap(b, rings[ringZ.Length - 1], false, halfX, halfY);

            return b.ToMesh("WoodBeam_3m");
        }

        private static void AddBeamCap(MeshBuilder b, Vector3[] ring, bool negativeZ, float halfX, float halfY)
        {
            int sides = ring.Length;
            Vector3 center = Vector3.zero;
            for (int s = 0; s < sides; s++) center += ring[s];
            center /= sides;

            var ringIdx = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                ringIdx[s] = b.AddVertex(ring[s], new Vector2(ring[s].x + halfX, ring[s].y + halfY));
            }
            int centerIdx = b.AddVertex(center, new Vector2(center.x + halfX, center.y + halfY));

            for (int s = 0; s < sides; s++)
            {
                int s1 = (s + 1) % sides;
                if (negativeZ) b.AddTriangle(centerIdx, ringIdx[s1], ringIdx[s]);
                else b.AddTriangle(centerIdx, ringIdx[s], ringIdx[s1]);
            }
        }

        // ------------------------------------------------------------------
        // Asset plumbing
        // ------------------------------------------------------------------
        private static void SaveAsset(Mesh mesh, string assetName, StringBuilder report)
        {
            string path = MeshFolder + "/" + assetName + ".asset";
            mesh.name = assetName;

            int nanCount;
            int degenerateCount;
            ValidateMesh(mesh, out nanCount, out degenerateCount);
            int vertexCount = mesh.vertexCount;
            int triangleCount = mesh.triangles.Length / 3;

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                // Keep the existing asset (and its GUID) so scene references survive.
                EditorUtility.CopySerialized(mesh, existing);
                if (existing.vertexCount != mesh.vertexCount || existing.triangles.Length != mesh.triangles.Length)
                {
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                    EditorUtility.SetDirty(existing);
                }
            }

            report.AppendLine(string.Format(
                "  {0,-20} verts {1,6}  tris {2,6}  NaN {3}  degenerate {4}  {5}",
                assetName, vertexCount, triangleCount, nanCount, degenerateCount, path));
        }

        private static void ValidateMesh(Mesh mesh, out int nanCount, out int degenerateCount)
        {
            Vector3[] verts = mesh.vertices;
            nanCount = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                    float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                {
                    nanCount++;
                }
            }

            Vector3[] normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++)
            {
                Vector3 nrm = normals[i];
                if (float.IsNaN(nrm.x) || float.IsNaN(nrm.y) || float.IsNaN(nrm.z)) nanCount++;
            }

            int[] tris = mesh.triangles;
            degenerateCount = 0;
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];
                if (i0 == i1 || i1 == i2 || i0 == i2)
                {
                    degenerateCount++;
                    continue;
                }
                Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                if (cross.sqrMagnitude < 1e-14f) degenerateCount++;
            }
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder);
            if (string.IsNullOrEmpty(parent)) return;
            parent = parent.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Stable integer hash in 0..1, used where a per-vertex value must not depend on call order.</summary>
        private static float Hash01(int n)
        {
            unchecked
            {
                uint h = (uint)n * 2654435761u;
                h ^= h >> 13;
                h *= 1597334677u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        // ------------------------------------------------------------------
        // Mesh builder: shared vertices stay shared, flat faces get their own verts
        // ------------------------------------------------------------------
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>(4096);
            private readonly List<Vector2> _uvs = new List<Vector2>(4096);
            private readonly List<Vector2> _uv2 = new List<Vector2>(4096);
            private readonly List<Color> _colors = new List<Color>(4096);
            private readonly List<int> _triangles = new List<int>(12288);
            private readonly bool _withColors;
            private readonly bool _withUv2;

            public MeshBuilder(bool withColors = false, bool withUv2 = false)
            {
                _withColors = withColors;
                _withUv2 = withUv2;
            }

            public int VertexCount => _vertices.Count;

            public Vector3 GetPosition(int index) => _vertices[index];

            public int AddVertex(Vector3 p, Vector2 uv)
            {
                return AddVertex(p, uv, Color.white);
            }

            public int AddVertex(Vector3 p, Vector2 uv, Color color)
            {
                int index = _vertices.Count;
                _vertices.Add(p);
                _uvs.Add(uv);
                if (_withUv2) _uv2.Add(Vector2.zero);
                if (_withColors) _colors.Add(color);
                return index;
            }

            public void AddTriangle(int a, int b, int c)
            {
                _triangles.Add(a);
                _triangles.Add(b);
                _triangles.Add(c);
            }

            public void AddQuadIndices(int a, int b, int c, int d)
            {
                _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
                _triangles.Add(a); _triangles.Add(c); _triangles.Add(d);
            }

            /// <summary>Quad wound so that cross(p1-p0, p2-p0) is the face normal.</summary>
            public void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3,
                Color c0, Color c1, Color c2, Color c3)
            {
                int i0 = AddVertex(p0, uv0, c0);
                int i1 = AddVertex(p1, uv1, c1);
                int i2 = AddVertex(p2, uv2, c2);
                int i3 = AddVertex(p3, uv3, c3);
                AddQuadIndices(i0, i1, i2, i3);
            }

            /// <summary>Planar quad with UVs taken from world metres on the given axis pair.</summary>
            public void AddPlane(Vector3 origin, Vector3 u, Vector3 v, int uvAxis)
            {
                Vector3 p0 = origin;
                Vector3 p1 = origin + u;
                Vector3 p2 = origin + u + v;
                Vector3 p3 = origin + v;
                AddQuad(p0, p1, p2, p3,
                    ProjectUv(p0, uvAxis), ProjectUv(p1, uvAxis), ProjectUv(p2, uvAxis), ProjectUv(p3, uvAxis),
                    Color.white, Color.white, Color.white, Color.white);
            }

            public void AddBox(Vector3 min, Vector3 max)
            {
                float dx = max.x - min.x;
                float dy = max.y - min.y;
                float dz = max.z - min.z;
                if (dx <= 0f || dy <= 0f || dz <= 0f)
                {
                    Debug.LogWarning("[ProceduralMeshKit] Skipped a box with non-positive size.");
                    return;
                }

                AddPlane(new Vector3(min.x, min.y, max.z), new Vector3(dx, 0f, 0f), new Vector3(0f, dy, 0f), AxisXY);
                AddPlane(new Vector3(max.x, min.y, min.z), new Vector3(-dx, 0f, 0f), new Vector3(0f, dy, 0f), AxisXY);
                AddPlane(new Vector3(max.x, min.y, max.z), new Vector3(0f, 0f, -dz), new Vector3(0f, dy, 0f), AxisZY);
                AddPlane(new Vector3(min.x, min.y, min.z), new Vector3(0f, 0f, dz), new Vector3(0f, dy, 0f), AxisZY);
                AddPlane(new Vector3(min.x, max.y, min.z), new Vector3(0f, 0f, dz), new Vector3(dx, 0f, 0f), AxisXZ);
                AddPlane(new Vector3(min.x, min.y, min.z), new Vector3(dx, 0f, 0f), new Vector3(0f, 0f, dz), AxisXZ);
            }

            private static Vector2 ProjectUv(Vector3 p, int axis)
            {
                switch (axis)
                {
                    case AxisZY: return new Vector2(p.z, p.y);
                    case AxisXZ: return new Vector2(p.x, p.z);
                    default: return new Vector2(p.x, p.y);
                }
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh();
                mesh.name = meshName;
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;

                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _uvs);
                if (_withUv2) mesh.SetUVs(1, _uv2);
                if (_withColors) mesh.SetColors(_colors);
                mesh.SetTriangles(_triangles, 0);

                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
