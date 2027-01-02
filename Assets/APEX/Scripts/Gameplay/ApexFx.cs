using UnityEngine;

// Arcade "juice" for the race scene — everything procedural, no external assets:
// nitro exhaust flames, drift smoke, skid marks and speed streaks. Driven each frame
// from the race coordinator via Tick(). No per-frame allocations in steady state.
namespace Apex.Gameplay
{
    public sealed class ApexFx : MonoBehaviour
    {
        private ParticleSystem _flameCore, _flameOuter, _driftSmoke, _speedStreaks;
        private TrailRenderer _skidL, _skidR;
        private bool _configured;

        /// <summary>rearLeft/rearRight: rear wheel transforms (for skid trails).</summary>
        public void Configure(Transform rearLeft, Transform rearRight, float carLength, float carWidth)
        {
            if (_configured) return;
            _configured = true;

            // --- Nitro flames: two cones pointing backwards, emitted only while boosting ---
            _flameCore = MakeFlame("NitroFlameCore",
                new Vector3(0f, 0.30f, -carLength * 0.52f),
                new Color(0.55f, 0.88f, 1f), 0.055f, 90f, 0.16f, 12f);
            _flameOuter = MakeFlame("NitroFlameOuter",
                new Vector3(0f, 0.30f, -carLength * 0.54f),
                new Color(1f, 0.55f, 0.12f), 0.10f, 55f, 0.30f, 9f);

            // --- Drift smoke: soft grey puffs at the rear axle, world-simulated so they linger ---
            var smokeGo = new GameObject("DriftSmoke", typeof(ParticleSystem));
            smokeGo.transform.SetParent(transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.22f, -carLength * 0.42f);
            _driftSmoke = smokeGo.GetComponent<ParticleSystem>();
            var sMain = _driftSmoke.main;
            sMain.startLifetime = 1.35f;
            sMain.startSize = 0.75f;
            sMain.startSpeed = 0.6f;
            sMain.startColor = new Color(0.82f, 0.82f, 0.85f, 0.55f);
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.maxParticles = 220;
            var sShape = _driftSmoke.shape;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(carWidth * 0.82f, 0.10f, 0.30f);
            var sEmission = _driftSmoke.emission;
            sEmission.rateOverTime = 0f;
            var sSize = _driftSmoke.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(1f, 2.1f)));
            var sColor = _driftSmoke.colorOverLifetime;
            sColor.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.85f, 0.85f, 0.88f), 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.65f), 1f) },
                new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.0f, 1f) });
            sColor.color = grad;
            ApplyRenderer(smokeGo, new Color(0.8f, 0.8f, 0.82f, 0.5f), false);
            _driftSmoke.Play();

            // --- Speed streaks: small world-space particles fired backwards; the world rushes past ---
            var streakGo = new GameObject("SpeedStreaks", typeof(ParticleSystem));
            streakGo.transform.SetParent(transform, false);
            streakGo.transform.localPosition = Vector3.zero;
            _speedStreaks = streakGo.GetComponent<ParticleSystem>();
            var m = _speedStreaks.main;
            m.startLifetime = 0.30f;
            m.startSize = 0.045f;
            m.startSpeed = 26f;
            m.startColor = new Color(0.85f, 0.92f, 1f, 0.75f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 240;
            var shape = _speedStreaks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = carWidth * 0.95f;
            shape.rotation = new Vector3(0f, 180f, 0f); // backwards relative to the car
            var emission = _speedStreaks.emission;
            emission.rateOverTime = 0f;
            ApplyRenderer(streakGo, new Color(0.85f, 0.93f, 1f, 0.75f), true);
            _speedStreaks.Play();

            _skidL = MakeSkid(rearLeft);
            _skidR = MakeSkid(rearRight);
        }

        /// <summary>Call every frame from the race coordinator.</summary>
        public void Tick(float speed01, bool nitroActive, bool drifting)
        {
            if (!_configured) return;
            float speed = Mathf.Clamp01(speed01);

            var flameCore = _flameCore.emission;
            flameCore.rateOverTime = nitroActive ? 90f : 0f;
            var flameOuter = _flameOuter.emission;
            flameOuter.rateOverTime = nitroActive ? 55f : 0f;

            var smoke = _driftSmoke.emission;
            smoke.rateOverTime = drifting && speed > 0.12f ? 42f * Mathf.Clamp01(speed * 1.6f) : 0f;

            // Streaks only above ~55% speed; quadratic ramp, boosted further by nitro.
            float streakRate = speed > 0.55f
                ? Mathf.Pow((speed - 0.55f) / 0.45f, 2f) * 70f * (nitroActive ? 1.7f : 1f)
                : 0f;
            var streaks = _speedStreaks.emission;
            streaks.rateOverTime = streakRate;

            if (_skidL != null) _skidL.emitting = drifting && speed > 0.08f;
            if (_skidR != null) _skidR.emitting = drifting && speed > 0.08f;
        }

        private ParticleSystem MakeFlame(string name, Vector3 localPos, Color color,
            float size, float rate, float startSizeJitter, float startSpeed)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.32f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.35f);
            main.startSpeed = startSpeed;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 160;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 13f;
            shape.radius = 0.045f;
            shape.rotation = new Vector3(0f, 180f, 0f); // point backwards
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.05f)));
            ApplyRenderer(go, color, true);
            ps.Play();
            return ps;
        }

        private static void ApplyRenderer(GameObject go, Color color, bool additive)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                      ?? Shader.Find("Universal Render Pipeline/Particles/Simple Lit")
                      ?? Shader.Find("Particles/Standard Unlit")
                      ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader) { color = color };
            if (additive)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // URP transparent
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.renderQueue = 3000;
            }
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Note: velocity-aligned stretched billboards are not exposed consistently across
            // Unity 6 URP particle renderers; keep default billboarding (bloom carries the glow).
        }

        private static TrailRenderer MakeSkid(Transform wheel)
        {
            if (wheel == null) return null;
            var go = new GameObject("SkidTrail");
            go.transform.SetParent(wheel, false);
            go.transform.localPosition = new Vector3(0f, -0.28f, 0f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 1.35f;
            trail.startWidth = 0.16f;
            trail.endWidth = 0.13f;
            trail.minVertexDistance = 0.25f;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            trail.material = new Material(shader) { color = new Color(0.05f, 0.05f, 0.055f, 0.85f) };
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.05f, 0.05f, 0.06f), 0f), new GradientColorKey(new Color(0.05f, 0.05f, 0.06f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.0f, 1f) });
            trail.colorGradient = grad;
            return trail;
        }
    }
}
