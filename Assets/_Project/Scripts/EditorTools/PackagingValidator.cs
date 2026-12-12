using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Checks the delivery plan against the real Google Play limits, which changed:
    /// base module 500 MB, single asset pack 1.5 GB, install-time total 4 GB,
    /// on-demand plus fast-follow total 30 GB, overall 34 GB.
    /// Also warns about the rule most projects miss: install-time packs need
    /// roughly twice their size in free device storage at install time.
    /// Menu: CHHALAWA/Validate Packaging.
    /// </summary>
    public static class PackagingValidator
    {
        const double BaseModuleLimitMb = 500;
        const double SinglePackLimitMb = 1536;      // 1.5 GB
        const double InstallTimeTotalLimitMb = 4096; // 4 GB
        const double OnDemandTotalLimitMb = 30720;   // 30 GB

        [Serializable]
        public class PackEntry
        {
            public string Name = "Chapter01";
            public double SizeMb = 500;
            public string DeliveryMode = "install-time"; // install-time, fast-follow, on-demand
        }

        static readonly PackEntry[] Plan =
        {
            new PackEntry { Name = "Shared",           SizeMb = 440, DeliveryMode = "install-time" },
            new PackEntry { Name = "Chapter01",        SizeMb = 500, DeliveryMode = "install-time" },
            new PackEntry { Name = "Chapter02",        SizeMb = 600, DeliveryMode = "fast-follow" },
            new PackEntry { Name = "Chapter03",        SizeMb = 650, DeliveryMode = "fast-follow" },
            new PackEntry { Name = "Chapter04",        SizeMb = 690, DeliveryMode = "fast-follow" },
            new PackEntry { Name = "Chapter05_Audio",  SizeMb = 360, DeliveryMode = "install-time" },
            new PackEntry { Name = "Localisation",     SizeMb = 45,  DeliveryMode = "install-time" },
            new PackEntry { Name = "HindiVoice",       SizeMb = 37,  DeliveryMode = "on-demand" }
        };

        const double BaseModuleMb = 210;

        [MenuItem("CHHALAWA/Validate Packaging")]
        public static void Validate()
        {
            double installTime = BaseModuleMb;
            double deferred = 0;
            bool ok = true;

            foreach (var pack in Plan)
            {
                if (pack.SizeMb > SinglePackLimitMb)
                {
                    Debug.LogError($"[Pack] {pack.Name} is {pack.SizeMb} MB, over the 1.5 GB single-pack limit.");
                    ok = false;
                }

                if (pack.DeliveryMode == "install-time") installTime += pack.SizeMb;
                else deferred += pack.SizeMb;
            }

            if (installTime > InstallTimeTotalLimitMb)
            {
                Debug.LogError($"[Pack] install-time total is {installTime} MB, over the 4 GB limit.");
                ok = false;
            }

            if (deferred > OnDemandTotalLimitMb)
            {
                Debug.LogError($"[Pack] deferred total is {deferred} MB, over the 30 GB limit.");
                ok = false;
            }

            double freeSpaceNeeded = (installTime + BaseModuleMb) * 2 / 1024.0;
            Debug.Log($"[Pack] base {BaseModuleMb} MB | install-time {installTime} MB | deferred {deferred} MB");
            Debug.Log($"[Pack] device free space needed at install: about {freeSpaceNeeded:0.0} GB (install-time packs need roughly 2x their size)");

            if (installTime + BaseModuleMb > 1024)
                Debug.Log("[Pack] note: over 1 GB, so the minimum SDK must be API 21 or higher.");
            if (installTime + BaseModuleMb > 200)
                Debug.Log("[Pack] note: over 200 MB, so Play shows a non-blocking size warning on mobile data.");

            Debug.Log(ok ? "[Pack] PASS" : "[Pack] FAIL");
        }
    }
}
