using UnityEngine;
using UnityEngine.Rendering;

// URP post-processing pipeline (Bloom / Vignette / Chromatic Aberration / colour grade).
// Built at runtime so no asset wiring is needed; quality-gated via ApexQuality.
namespace Apex.Gameplay
{
    public static class ApexPostFx
    {
        private static Volume _volume;

        /// <summary>Idempotent. Cheap to call from every scene bootstrap.</summary>
        public static void Ensure()
        {
            if (_volume != null) return;
            if (Core.ApexQuality.Current == Core.ApexQualityLevel.Low) return; // weak devices: skip the extra blits

            var go = new GameObject("APEX PostFX Volume");
            Object.DontDestroyOnLoad(go);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            var bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(overrides: true);
            bloom.intensity.Override(0.62f);
            bloom.threshold.Override(0.78f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.92f));

            var vignette = profile.Add<UnityEngine.Rendering.Universal.Vignette>(overrides: true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.52f);

            var ca = profile.Add<UnityEngine.Rendering.Universal.ChromaticAberration>(overrides: true);
            ca.intensity.Override(0.16f);

            var adjust = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(overrides: true);
            adjust.postExposure.Override(0.14f);
            adjust.contrast.Override(14f);
            adjust.saturation.Override(16f);

            _volume = volume;
        }
    }
}
