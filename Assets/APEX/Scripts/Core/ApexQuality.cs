using UnityEngine;

namespace Apex.Core
{
    public enum ApexQualityLevel { Low = 0, Medium = 1, High = 2, Ultra = 3 }

    /// <summary>
    /// Device quality scaling. Defaults per platform; user override in Settings.
    /// Never auto-raises quality beyond the device's preset.
    /// </summary>
    public static class ApexQuality
    {
        public const string PrefKey = "apex.quality";

        public static ApexQualityLevel Current
        {
            get => (ApexQualityLevel)PlayerPrefs.GetInt(PrefKey, (int)DefaultForDevice());
            set
            {
                PlayerPrefs.SetInt(PrefKey, (int)value);
                Apply(value);
            }
        }

        public static ApexQualityLevel DefaultForDevice()
        {
#if UNITY_ANDROID || UNITY_IOS
            int ram = SystemInfo.systemMemorySize; // MB
            if (ram < 3000) return ApexQualityLevel.Low;
            if (ram < 5500) return ApexQualityLevel.Medium;
            if (ram < 7500) return ApexQualityLevel.High;
            return ApexQualityLevel.Ultra;
#else
            return ApexQualityLevel.Ultra;
#endif
        }

        public static void Apply(ApexQualityLevel level)
        {
            switch (level)
            {
                case ApexQualityLevel.Low:
                    QualitySettings.SetQualityLevel(0, true);
                    QualitySettings.shadowDistance = 40f;
                    QualitySettings.shadowCascades = 1;
                    Application.targetFrameRate = 30;
                    break;
                case ApexQualityLevel.Medium:
                    QualitySettings.SetQualityLevel(1, true);
                    QualitySettings.shadowDistance = 80f;
                    QualitySettings.shadowCascades = 2;
                    Application.targetFrameRate = 60;
                    break;
                case ApexQualityLevel.High:
                    QualitySettings.SetQualityLevel(2, true);
                    QualitySettings.shadowDistance = 130f;
                    QualitySettings.shadowCascades = 2;
                    Application.targetFrameRate = 60;
                    break;
                case ApexQualityLevel.Ultra:
                    QualitySettings.SetQualityLevel(3, true);
                    QualitySettings.shadowDistance = 180f;
                    QualitySettings.shadowCascades = 4;
                    Application.targetFrameRate = 120;
                    break;
            }
        }

        /// <summary>User-adjustable FPS limit (15/30/60/120).</summary>
        public static int FpsLimit
        {
            get => PlayerPrefs.GetInt("apex.fps", Application.targetFrameRate);
            set
            {
                PlayerPrefs.SetInt("apex.fps", Mathf.Clamp(value, 15, 120));
                Application.targetFrameRate = Mathf.Clamp(value, 15, 120);
            }
        }
    }
}
