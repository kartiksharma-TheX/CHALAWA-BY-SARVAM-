using System;
using UnityEngine;

namespace Chhalawa.Platform
{
    public enum Tier { Low = 0, Standard = 1, Flagship = 2, Pc = 3 }

    /// <summary>
    /// Cheap runtime tier guess from system memory and graphics memory (GDD 20).
    /// Never the only signal: the published tested-device list is the source of truth.
    /// </summary>
    public static class DeviceTier
    {
        public static Tier Detect()
        {
#if UNITY_STANDALONE
            return Tier.Pc;
#else
            int ramMb = SystemInfo.systemMemorySize;
            if (ramMb <= 0) return Tier.Standard;
            if (ramMb < 7000) return Tier.Low;
            if (ramMb < 11000) return Tier.Standard;
            return Tier.Flagship;
#endif
        }

        public static string Describe(Tier tier) => tier switch
        {
            Tier.Low => "Low: 30 FPS, 0.75 render scale, no cloth",
            Tier.Standard => "Standard: 30 FPS, cloth strips, 8k particles",
            Tier.Flagship => "Flagship: 60 FPS target, 30k particles",
            _ => "PC: reference build, no compromises"
        };
    }
}
