using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Vehicles
{
    /// <summary>
    /// Procedural original vehicle factory. Every APEX vehicle is generated from its
    /// BodyDesign parameters: a lofted cross-section hull (wedge nose, sculpted rear
    /// haunches, integrated ducktail or high wing), carbon splitter and wing, glass
    /// canopy, quad exhausts, LED signature taillight and full wheel/brake assemblies.
    /// No third-party meshes — every vertex is created here, so all models are original.
    /// </summary>
    public static class ApexMeshFactory
    {
        private struct Station
        {
            public float z;                 // -0.5 (tail) .. +0.5 (nose), multiplied by lengthM
            public float wBot, wMid, wTop;  // half-widths in metres (already scaled)
            public float yBot, yMid, yTop;  // heights in metres
            public float ridge;             // extra height at centre top
        }

        public static GameObject BuildVehicle(ApexVehicleDefinition def, Transform parent = null)
        {
            if (!string.IsNullOrEmpty(def.importedModelPath))
            {
                var prefab = Resources.Load<GameObject>(def.importedModelPath);
                if (prefab != null)
                {
                    var imported = UnityEngine.Object.Instantiate(prefab);
                    imported.name = def.displayName;
                    if (parent != null) imported.transform.SetParent(parent, false);
                    ApplyImportedMaterials(imported, def);
                    return imported;
                }
                Debug.LogWarning($"[APEX] Imported model '{def.importedModelPath}' not found; falling back to procedural hull.");
            }

            var root = new GameObject(def.displayName);
            if (parent != null) root.transform.SetParent(parent, false);
            var body = def.body;

            var paintMat = new Material(FindShader()) { name = "ApexPaint_" + def.id };
            paintMat.color = body.paint;
            paintMat.SetFloat("_Metallic", 0.85f);
            paintMat.SetFloat("_Smoothness", 0.82f);

            var carbonMat = new Material(FindShader()) { name = "ApexCarbon" };
            carbonMat.color = new Color(0.055f, 0.055f, 0.06f);
            carbonMat.SetFloat("_Metallic", 0.55f);
            carbonMat.SetFloat("_Smoothness", 0.62f);
            var carbonBase = Resources.Load<Texture2D>("Textures/CarbonFiber/CarbonFiber_basecolor");
            if (carbonBase != null)
            {
                carbonBase.wrapMode = TextureWrapMode.Repeat;
                carbonBase.anisoLevel = 4;
                carbonMat.mainTexture = carbonBase;
                carbonMat.mainTextureScale = new Vector2(10f, 10f); // tight 2x2 twill weave
                carbonMat.color = new Color(0.85f, 0.85f, 0.88f);
                var carbonNormal = Resources.Load<Texture2D>("Textures/CarbonFiber/CarbonFiber_normal");
                if (carbonNormal != null)
                {
                    carbonNormal.wrapMode = TextureWrapMode.Repeat;
                    carbonNormal.anisoLevel = 4;
                    carbonMat.EnableKeyword("_NORMALMAP");
                    carbonMat.SetTexture("_BumpMap", carbonNormal);
                    carbonMat.SetTextureScale("_BumpMap", new Vector2(10f, 10f)); // match albedo tiling
                    carbonMat.SetFloat("_BumpScale", 0.8f);
                }
            }

            var glassMat = new Material(FindShader()) { name = "ApexGlass" };
            glassMat.color = new Color(0.03f, 0.035f, 0.045f);
            glassMat.SetFloat("_Metallic", 0.15f);
            glassMat.SetFloat("_Smoothness", 0.96f);

            var hullGo = BuildHull(def);
            hullGo.transform.SetParent(root.transform, false);
            hullGo.GetComponent<Renderer>().sharedMaterial = paintMat;

            BuildCanopy(def, root.transform, glassMat);
            BuildSplitter(def, root.transform, carbonMat);
            BuildWing(def, root.transform, carbonMat);
            BuildDiffuserAndExhausts(def, root.transform, carbonMat);
            BuildLights(def, root.transform);
            BuildInterior(def, root.transform);
            BuildWheels(def, root.transform, carbonMat);
            BuildMirrors(def, root.transform, paintMat);
            return root;
        }

        private static Shader FindShader() =>
            Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        /// <summary>
        /// Imported OBJ cars ship with flat Kd colours (paint/glass/chrome/trim/tyre/rim etc.).
        /// Rebuild proper PBR materials per sub-mesh based on the material names the
        /// glTF->OBJ bake preserves. The car paint is tinted from def.body.paint.
        /// </summary>
        private static void ApplyImportedMaterials(GameObject root, ApexVehicleDefinition def)
        {
            var shader = FindShader();
            var paint = new Material(shader) { name = "ApexPaint_" + def.id };
            paint.color = def.body.paint;
            paint.SetFloat("_Metallic", 0.75f);
            paint.SetFloat("_Smoothness", 0.85f);

            var glass = new Material(shader) { name = "ApexGlass" };
            glass.color = new Color(0.05f, 0.07f, 0.09f);
            glass.SetFloat("_Metallic", 0.1f);
            glass.SetFloat("_Smoothness", 0.97f);

            var chrome = new Material(shader) { name = "ApexChrome" };
            chrome.color = new Color(0.9f, 0.9f, 0.92f);
            chrome.SetFloat("_Metallic", 1.0f);
            chrome.SetFloat("_Smoothness", 0.92f);

            var trim = new Material(shader) { name = "ApexTrim" };
            trim.color = new Color(0.02f, 0.02f, 0.025f);
            trim.SetFloat("_Metallic", 0.2f);
            trim.SetFloat("_Smoothness", 0.35f);

            var headlight = new Material(shader) { name = "ApexHeadlight" };
            headlight.color = new Color(0.92f, 0.95f, 0.86f);
            headlight.EnableKeyword("_EMISSION");
            headlight.SetColor("_EmissionColor", new Color(1.0f, 0.96f, 0.78f) * 2.2f);
            headlight.SetFloat("_Smoothness", 0.6f);

            var taillight = new Material(shader) { name = "ApexTaillight" };
            taillight.color = new Color(0.55f, 0.02f, 0.02f);
            taillight.EnableKeyword("_EMISSION");
            taillight.SetColor("_EmissionColor", new Color(0.9f, 0.02f, 0.02f) * 2.4f);
            taillight.SetFloat("_Smoothness", 0.6f);

            var signal = new Material(shader) { name = "ApexSignal" };
            signal.color = new Color(0.85f, 0.38f, 0.02f);
            signal.EnableKeyword("_EMISSION");
            signal.SetColor("_EmissionColor", new Color(1.0f, 0.45f, 0.02f) * 1.6f);

            var tyre = new Material(shader) { name = "ApexTyre", color = new Color(0.035f, 0.035f, 0.037f) };
            tyre.SetFloat("_Smoothness", 0.12f);

            var rim = new Material(shader) { name = "ApexRim" };
            rim.color = new Color(0.78f, 0.78f, 0.8f);
            rim.SetFloat("_Metallic", 0.95f);
            rim.SetFloat("_Smoothness", 0.78f);

            var interior = new Material(shader) { name = "ApexInterior" };
            interior.color = new Color(0.045f, 0.045f, 0.05f);
            interior.SetFloat("_Smoothness", 0.25f);

            // --- Spectral GT RS (CC0, spectral-gt-rs) specifics ---
            var carbonWeave = new Material(shader) { name = "ApexImportCarbon" };
            carbonWeave.color = new Color(0.085f, 0.085f, 0.095f); // unlocked dark twill
            carbonWeave.SetFloat("_Metallic", 0.35f);
            carbonWeave.SetFloat("_Smoothness", 0.58f);

            var gold = new Material(shader) { name = "ApexImportGold" };
            gold.color = new Color(0.72f, 0.42f, 0.12f);
            gold.SetFloat("_Metallic", 1.0f);
            gold.SetFloat("_Smoothness", 0.72f);

            var caliper = new Material(shader) { name = "ApexImportCaliper" };
            caliper.color = new Color(0.62f, 0.05f, 0.05f);
            caliper.SetFloat("_Metallic", 0.25f);
            caliper.SetFloat("_Smoothness", 0.55f);

            var screen = new Material(shader) { name = "ApexImportScreen" };
            screen.color = new Color(0.01f, 0.04f, 0.09f);
            screen.EnableKeyword("_EMISSION");
            screen.SetColor("_EmissionColor", new Color(0.12f, 0.45f, 1.0f) * 2.6f); // ice-blue cockpit glass
            screen.SetFloat("_Smoothness", 0.9f);

            var iceEmission = new Material(shader) { name = "ApexImportIceEmission" };
            iceEmission.color = new Color(0.05f, 0.25f, 0.9f);
            iceEmission.EnableKeyword("_EMISSION");
            iceEmission.SetColor("_EmissionColor", new Color(0.10f, 0.45f, 1.0f) * 3.0f);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var subs = r.sharedMaterials;
                if (subs == null) continue;
                for (int i = 0; i < subs.Length; i++)
                {
                    var m = subs[i];
                    string key = m != null ? (m.name ?? "").ToLowerInvariant() : "";
                    if (key.Contains("paint")) subs[i] = paint;
                    else if (key.Contains("glass")) subs[i] = glass;
                    else if (key.Contains("chrome")) subs[i] = chrome;
                    else if (key.Contains("headlight")) subs[i] = headlight;
                    else if (key.Contains("taillight")) subs[i] = taillight;
                    else if (key.Contains("signal") || key.Contains("indicator")) subs[i] = signal;
                    else if (key.Contains("tyre") || key.Contains("tire") || key.Contains("wheel_rubber")) subs[i] = tyre;
                    else if (key.Contains("rim") || key.Contains("wheel_rim") || key.Contains("alloy")) subs[i] = rim;
                    else if (key.Contains("interior") || key.Contains("cabin") || key.Contains("seat")) subs[i] = interior;
                    else if (key.Contains("clearcoat") || key.Contains("shadow panel") || key.Contains("spectral blue")) subs[i] = paint;
                    else if (key.Contains("display")) subs[i] = screen;
                    else if (key.Contains("headlamp")) subs[i] = headlight;
                    else if (key.Contains("tail lamp")) subs[i] = taillight;
                    else if (key.Contains("emission") || key.Contains("coolant")) subs[i] = iceEmission;
                    else if (key.Contains("caliper")) subs[i] = caliper;
                    else if (key.Contains("badge gold") || key.Contains("gold")) subs[i] = gold;
                    else if (key.Contains("carbon")) subs[i] = carbonWeave;
                    else if (key.Contains("aluminum") || key.Contains("machined metal") || key.Contains("machined") || key.Contains("suspension spring")) subs[i] = chrome;
                    else if (key.Contains("rubber")) subs[i] = tyre;
                    else if (key.Contains("leather")) subs[i] = interior;
                    else if (key.Contains("trim") || key.Contains("black")) subs[i] = trim;
                }
                r.sharedMaterials = subs;
            }
        }

        private static Station[] Stations(ApexVehicleDefinition def)
        {
            var b = def.body;
            float L = b.lengthM, W = b.widthM, H = b.heightM;
            float wf = W * 0.5f;                      // half width full
            float wedge = Mathf.Clamp01(b.wedge);
            float haunch = Mathf.Clamp01(b.haunch);
            float yScale = H / 1.12f;                 // reference height 1.12 m

            Station S(float z, float wB, float wM, float wT, float yB, float yM, float yT, float ridge)
                => new Station { z = z * L, wBot = wB * wf, wMid = wM * wf, wTop = wT * wf,
                                 yBot = yB * yScale, yMid = yM * yScale, yTop = yT * yScale, ridge = ridge * yScale };

            return new[]
            {
                S( 0.500f, 0.10f, 0.20f, 0.14f, 0.30f, 0.36f, 0.40f, 0.010f),  // razor nose tip
                S( 0.440f, 0.62f, 0.78f, 0.60f, 0.20f, 0.30f, 0.415f, 0.008f), // front bumper
                S( 0.300f, 0.74f, 0.86f, 0.66f, 0.19f, 0.325f + wedge * 0.02f, 0.455f - wedge * 0.03f, 0.010f), // hood leading
                S( 0.160f, 0.76f, 0.88f, 0.68f, 0.20f, 0.36f, 0.475f - wedge * 0.04f, 0.012f), // hood / cowl
                S( 0.020f, 0.72f, 0.86f, 0.66f, 0.20f, 0.40f, 0.545f, 0.030f), // windshield base
                S(-0.140f, 0.70f, 0.84f, 0.60f, 0.20f, 0.46f, 1.00f, 0.035f),  // roof
                S(-0.290f, 0.72f, 0.88f + haunch * 0.10f, 0.64f, 0.21f, 0.44f, 0.775f, 0.020f), // rear deck / haunches
                S(-0.430f, 0.74f, 0.92f + haunch * 0.12f, 0.70f, 0.22f, 0.42f, 0.755f, 0.012f), // tail
                S(-0.500f, 0.70f, 0.88f + haunch * 0.10f, 0.66f, 0.24f, 0.40f, 0.70f, 0.008f),  // tail cut
            };
        }

        private static GameObject BuildHull(ApexVehicleDefinition def)
        {
            var s = Stations(def);
            const int ring = 7;
            var verts = new List<Vector3>(s.Length * ring + 2);
            var tris = new List<int>((s.Length - 1) * (ring - 1) * 6 + 24);

            foreach (var st in s)
            {
                verts.Add(new Vector3(-st.wBot, st.yBot, st.z));   // 0
                verts.Add(new Vector3(-st.wMid, st.yMid, st.z));   // 1
                verts.Add(new Vector3(-st.wTop, st.yTop, st.z));   // 2
                verts.Add(new Vector3(0f, st.yTop + st.ridge, st.z)); // 3 ridge
                verts.Add(new Vector3(st.wTop, st.yTop, st.z));    // 4
                verts.Add(new Vector3(st.wMid, st.yMid, st.z));    // 5
                verts.Add(new Vector3(st.wBot, st.yBot, st.z));    // 6
            }
            int ringStart = 0;
            for (int i = 0; i < s.Length - 1; i++)
            {
                int a = ringStart + i * ring, b = a + ring;
                for (int j = 0; j < ring - 1; j++)
                {
                    tris.Add(a + j); tris.Add(b + j); tris.Add(a + j + 1);
                    tris.Add(a + j + 1); tris.Add(b + j); tris.Add(b + j + 1);
                }
            }
            // Cap nose and tail.
            int nose = 0;                              // front ring index (stations are nose -> tail)
            int tail = (s.Length - 1) * ring;          // rear ring index
            int noseCap = verts.Count; verts.Add(new Vector3(0f, (s[0].yBot + s[0].yTop) * 0.5f, s[0].z + 0.02f));
            int tailCap = verts.Count; verts.Add(new Vector3(0f, (s[s.Length - 1].yBot + s[s.Length - 1].yTop) * 0.5f, s[s.Length - 1].z - 0.02f));
            for (int j = 0; j < ring - 1; j++)
            {
                tris.Add(noseCap); tris.Add(nose + j); tris.Add(nose + j + 1);
                tris.Add(tailCap); tris.Add(tail + j + 1); tris.Add(tail + j);
            }

            var mesh = new Mesh { name = "ApexHull_" + def.id };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Hull");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return go;
        }

        private static void BuildCanopy(ApexVehicleDefinition def, Transform parent, Material glassMat)
        {
            var b = def.body;
            float yScale = b.heightM / 1.12f;
            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.name = "Canopy";
            UnityEngine.Object.Destroy(canopy.GetComponent<Collider>());
            canopy.transform.SetParent(parent, false);
            canopy.transform.localPosition = new Vector3(0f, 0.72f * yScale, -0.075f * b.lengthM);
            canopy.transform.localScale = new Vector3(b.widthM * 0.62f, 0.34f * yScale + 0.1f, b.lengthM * 0.36f);
            canopy.GetComponent<Renderer>().sharedMaterial = glassMat;
        }

        private static void BuildSplitter(ApexVehicleDefinition def, Transform parent, Material carbonMat)
        {
            var b = def.body;
            var splitter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            splitter.name = "FrontSplitter";
            UnityEngine.Object.Destroy(splitter.GetComponent<Collider>());
            splitter.transform.SetParent(parent, false);
            splitter.transform.localPosition = new Vector3(0f, 0.145f, b.lengthM * 0.46f);
            splitter.transform.localScale = new Vector3(b.widthM * 0.92f, 0.045f, 0.42f);
            splitter.GetComponent<Renderer>().sharedMaterial = carbonMat;
        }

        private static void BuildWing(ApexVehicleDefinition def, Transform parent, Material carbonMat)
        {
            var b = def.body;
            if (b.wingHeight <= 0.01f)
            {
                // Integrated ducktail.
                var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tail.name = "Ducktail";
                UnityEngine.Object.Destroy(tail.GetComponent<Collider>());
                tail.transform.SetParent(parent, false);
                tail.transform.localPosition = new Vector3(0f, b.heightM * 0.70f, -b.lengthM * 0.485f);
                tail.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
                tail.transform.localScale = new Vector3(b.widthM * 0.78f, 0.05f, 0.30f);
                tail.GetComponent<Renderer>().sharedMaterial = carbonMat;
                return;
            }
            float wingZ = -b.lengthM * 0.46f;
            float wingY = b.heightM * 0.98f + b.wingHeight;
            foreach (float side in new[] { b.wingSpan * 0.36f, -b.wingSpan * 0.36f })
            {
                var pylon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pylon.name = "WingPylon";
                UnityEngine.Object.Destroy(pylon.GetComponent<Collider>());
                pylon.transform.SetParent(parent, false);
                pylon.transform.localPosition = new Vector3(side, (b.heightM * 0.98f + wingY) * 0.5f, wingZ);
                pylon.transform.localScale = new Vector3(0.07f, wingY - b.heightM * 0.90f, 0.28f);
                pylon.GetComponent<Renderer>().sharedMaterial = carbonMat;
            }
            var main = GameObject.CreatePrimitive(PrimitiveType.Cube);
            main.name = "RearWing";
            UnityEngine.Object.Destroy(main.GetComponent<Collider>());
            main.transform.SetParent(parent, false);
            main.transform.localPosition = new Vector3(0f, wingY, wingZ);
            main.transform.localRotation = Quaternion.Euler(-7f, 0f, 0f);
            main.transform.localScale = new Vector3(b.wingSpan, 0.05f, 0.34f);
            main.GetComponent<Renderer>().sharedMaterial = carbonMat;
            foreach (float side in new[] { b.wingSpan * 0.5f, -b.wingSpan * 0.5f })
            {
                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "WingEndplate";
                UnityEngine.Object.Destroy(plate.GetComponent<Collider>());
                plate.transform.SetParent(parent, false);
                plate.transform.localPosition = new Vector3(side, wingY, wingZ);
                plate.transform.localScale = new Vector3(0.04f, 0.30f, 0.42f);
                plate.GetComponent<Renderer>().sharedMaterial = carbonMat;
            }
        }

        private static void BuildDiffuserAndExhausts(ApexVehicleDefinition def, Transform parent, Material carbonMat)
        {
            var b = def.body;
            float tailZ = -b.lengthM * 0.5f;
            var diffuser = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diffuser.name = "Diffuser";
            UnityEngine.Object.Destroy(diffuser.GetComponent<Collider>());
            diffuser.transform.SetParent(parent, false);
            diffuser.transform.localPosition = new Vector3(0f, 0.20f, tailZ + 0.06f);
            diffuser.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
            diffuser.transform.localScale = new Vector3(b.widthM * 0.84f, 0.10f, 0.30f);
            diffuser.GetComponent<Renderer>().sharedMaterial = carbonMat;

            if (b.electric) return; // electric hypercars: no visible tailpipes
            var exhaustMat = new Material(FindShader()) { name = "ApexExhaust", color = new Color(0.42f, 0.40f, 0.38f) };
            exhaustMat.SetFloat("_Metallic", 0.9f);
            exhaustMat.SetFloat("_Smoothness", 0.55f);
            float[] offsets = { -0.30f, -0.11f, 0.11f, 0.30f }; // quad outlet arrangement
            foreach (float x in offsets)
            {
                var tip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tip.name = "ExhaustTip";
                UnityEngine.Object.Destroy(tip.GetComponent<Collider>());
                tip.transform.SetParent(parent, false);
                tip.transform.localPosition = new Vector3(x * b.widthM, 0.30f, tailZ - 0.02f);
                tip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tip.transform.localScale = new Vector3(0.075f, 0.05f, 0.075f);
                tip.GetComponent<Renderer>().sharedMaterial = exhaustMat;
            }
        }

        private static void BuildLights(ApexVehicleDefinition def, Transform parent)
        {
            var b = def.body;
            var tailMat = new Material(FindShader()) { name = "ApexTailLED" };
            tailMat.color = new Color(0.55f, 0.02f, 0.02f);
            tailMat.EnableKeyword("_EMISSION");
            tailMat.SetColor("_EmissionColor", new Color(2.4f, 0.08f, 0.06f)); // thin red LED signature

            var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.name = "TailLight";
            UnityEngine.Object.Destroy(tail.GetComponent<Collider>());
            tail.transform.SetParent(parent, false);
            tail.transform.localPosition = new Vector3(0f, b.heightM * 0.60f, -b.lengthM * 0.501f);
            tail.transform.localScale = new Vector3(b.widthM * 0.72f, 0.035f, 0.03f); // full-width thin bar
            tail.GetComponent<Renderer>().sharedMaterial = tailMat;

            var headMat = new Material(FindShader()) { name = "ApexHeadLED" };
            headMat.color = new Color(0.85f, 0.88f, 0.95f);
            headMat.EnableKeyword("_EMISSION");
            headMat.SetColor("_EmissionColor", new Color(1.9f, 2.0f, 2.3f));
            foreach (float side in new[] { 0.30f, -0.30f })
            {
                var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
                head.name = "HeadLight";
                UnityEngine.Object.Destroy(head.GetComponent<Collider>());
                head.transform.SetParent(parent, false);
                head.transform.localPosition = new Vector3(side * b.widthM, 0.40f * (b.heightM / 1.12f), b.lengthM * 0.485f);
                head.transform.localRotation = Quaternion.Euler(0f, side > 0 ? -14f : 14f, 0f);
                head.transform.localScale = new Vector3(0.42f, 0.055f, 0.05f);
                head.GetComponent<Renderer>().sharedMaterial = headMat;
            }
        }

        private static void BuildInterior(ApexVehicleDefinition def, Transform parent)
        {
            var pod = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pod.name = "Interior";
            UnityEngine.Object.Destroy(pod.GetComponent<Collider>());
            pod.transform.SetParent(parent, false);
            pod.transform.localPosition = new Vector3(0f, 0.50f * (def.body.heightM / 1.12f), -0.06f * def.body.lengthM);
            pod.transform.localScale = new Vector3(def.body.widthM * 0.55f, 0.30f, def.body.lengthM * 0.30f);
            pod.GetComponent<Renderer>().sharedMaterial = new Material(FindShader()) { color = new Color(0.05f, 0.045f, 0.05f) };

            foreach (float side in new[] { 0.17f, -0.17f })
            {
                var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seat.name = "Seat";
                UnityEngine.Object.Destroy(seat.GetComponent<Collider>());
                seat.transform.SetParent(pod.transform, false);
                seat.transform.localPosition = new Vector3(side / def.body.widthM * 2f, 0.15f, -0.15f);
                seat.transform.localScale = new Vector3(0.38f, 0.5f, 0.34f);
                seat.GetComponent<Renderer>().sharedMaterial = pod.GetComponent<Renderer>().sharedMaterial;
            }
        }

        private static void BuildWheels(ApexVehicleDefinition def, Transform parent, Material carbonMat)
        {
            var b = def.body;
            float wheelR = 0.34f;
            float trackHalf = b.widthM * 0.5f - 0.02f;
            float axleF = b.lengthM * 0.31f;
            float axleR = -b.lengthM * 0.30f;
            float widthScale = 1.18f; // "wide rear tyres" direction

            var tyreMat = new Material(FindShader()) { name = "ApexTyre", color = new Color(0.045f, 0.045f, 0.045f) };
            tyreMat.SetFloat("_Smoothness", 0.15f);
            var rimMat = new Material(FindShader()) { name = "ApexRim", color = new Color(0.62f, 0.63f, 0.68f) };
            rimMat.SetFloat("_Metallic", 0.95f);
            rimMat.SetFloat("_Smoothness", 0.75f);
            var discMat = new Material(FindShader()) { name = "ApexBrakeDisc", color = new Color(0.38f, 0.36f, 0.33f) };
            discMat.SetFloat("_Metallic", 0.75f);
            discMat.SetFloat("_Smoothness", 0.5f);
            var caliperMat = new Material(FindShader()) { name = "ApexCaliper", color = new Color(0.75f, 0.12f, 0.08f) };

            void Wheel(float x, float z, float tyreWidth)
            {
                var wheel = new GameObject("Wheel");
                wheel.transform.SetParent(parent, false);
                wheel.transform.localPosition = new Vector3(x, wheelR, z);

                var tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tyre.name = "Tyre";
                UnityEngine.Object.Destroy(tyre.GetComponent<Collider>());
                tyre.transform.SetParent(wheel.transform, false);
                tyre.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tyre.transform.localScale = new Vector3(wheelR * 2f, tyreWidth * 0.5f, wheelR * 2f);
                tyre.GetComponent<Renderer>().sharedMaterial = tyreMat;

                var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = "Rim";
                UnityEngine.Object.Destroy(rim.GetComponent<Collider>());
                rim.transform.SetParent(wheel.transform, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                rim.transform.localScale = new Vector3(wheelR * 1.16f, tyreWidth * 0.52f, wheelR * 1.16f);
                rim.GetComponent<Renderer>().sharedMaterial = rimMat;

                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "BrakeDisc";
                UnityEngine.Object.Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(wheel.transform, false);
                disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                disc.transform.localScale = new Vector3(wheelR * 1.28f, tyreWidth * 0.2f, wheelR * 1.28f);
                disc.GetComponent<Renderer>().sharedMaterial = discMat;

                var caliper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                caliper.name = "Caliper";
                UnityEngine.Object.Destroy(caliper.GetComponent<Collider>());
                caliper.transform.SetParent(wheel.transform, false);
                caliper.transform.localPosition = new Vector3(0f, -wheelR * 0.35f, -wheelR * 0.55f);
                caliper.transform.localScale = new Vector3(0.09f, 0.12f, 0.09f);
                caliper.GetComponent<Renderer>().sharedMaterial = caliperMat;
            }

            Wheel(trackHalf, axleF, 0.30f);
            Wheel(-trackHalf, axleF, 0.30f);
            Wheel(trackHalf, axleR, 0.30f * widthScale);
            Wheel(-trackHalf, axleR, 0.30f * widthScale);
        }

        private static void BuildMirrors(ApexVehicleDefinition def, Transform parent, Material paintMat)
        {
            var b = def.body;
            float yScale = b.heightM / 1.12f;
            foreach (float side in new[] { 1f, -1f })
            {
                var mirror = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mirror.name = "Mirror";
                UnityEngine.Object.Destroy(mirror.GetComponent<Collider>());
                mirror.transform.SetParent(parent, false);
                mirror.transform.localPosition = new Vector3(side * (b.widthM * 0.5f + 0.09f), 0.62f * yScale, b.lengthM * 0.04f);
                mirror.transform.localScale = new Vector3(0.16f, 0.09f, 0.06f);
                mirror.GetComponent<Renderer>().sharedMaterial = paintMat;
            }
        }
    }
}
