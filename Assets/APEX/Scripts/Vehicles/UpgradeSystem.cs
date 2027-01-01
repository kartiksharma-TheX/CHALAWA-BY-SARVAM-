using System;
using System.Collections.Generic;
using Apex.Core;

namespace Apex.Vehicles
{
    /// <summary>
    /// Seven upgrade categories, five levels each. Each level costs credits and
    /// shifts the corresponding stats by a fixed, meaningful amount (see Apply).
    /// </summary>
    public static class UpgradeSystem
    {
        public const int MaxLevel = 5;

        public static readonly Dictionary<UpgradeCategory, int[]> CostPerLevel = new Dictionary<UpgradeCategory, int[]>
        {
            { UpgradeCategory.Engine,        new[] { 6000, 12000, 22000, 38000, 60000 } },
            { UpgradeCategory.Turbo,         new[] { 7000, 14000, 25000, 42000, 65000 } },
            { UpgradeCategory.Transmission,  new[] { 5000, 10000, 18000, 30000, 48000 } },
            { UpgradeCategory.Tyres,         new[] { 4500,  9000, 16000, 27000, 42000 } },
            { UpgradeCategory.Suspension,    new[] { 4500,  9000, 16000, 27000, 42000 } },
            { UpgradeCategory.Brakes,        new[] { 4000,  8000, 15000, 24000, 38000 } },
            { UpgradeCategory.Nitro,         new[] { 5500, 11000, 20000, 33000, 52000 } },
        };

        public static int CostFor(UpgradeCategory category, int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxLevel) return -1;
            return CostPerLevel[category][currentLevel];
        }

        /// <summary>
        /// Stat multipliers contributed by a set of upgrade levels.
        /// Engine: +4% top speed and +6% acceleration per level.
        /// Turbo: +7% acceleration per level.
        /// Transmission: +3% acceleration and +1.5% top speed per level.
        /// Tyres: +5% grip per level.
        /// Suspension: +5% handling per level.
        /// Brakes: +6% braking per level.
        /// Nitro: +8% nitro power per level.
        /// </summary>
        public static VehicleStats Apply(VehicleStats baseStats, IReadOnlyDictionary<UpgradeCategory, int> levels)
        {
            int L(UpgradeCategory c) => levels != null && levels.TryGetValue(c, out var v) ? v : 0;
            var s = baseStats;
            s.topSpeedKmh *= 1f + 0.04f * L(UpgradeCategory.Engine) + 0.015f * L(UpgradeCategory.Transmission);
            s.acceleration *= 1f + 0.06f * L(UpgradeCategory.Engine) + 0.07f * L(UpgradeCategory.Turbo) + 0.03f * L(UpgradeCategory.Transmission);
            s.handling *= 1f + 0.05f * L(UpgradeCategory.Suspension);
            s.braking *= 1f + 0.06f * L(UpgradeCategory.Brakes);
            s.grip *= 1f + 0.05f * L(UpgradeCategory.Tyres);
            s.nitroPower *= 1f + 0.08f * L(UpgradeCategory.Nitro);
            s.acceleration = Math.Min(s.acceleration, 1.35f);
            s.grip = Math.Min(s.grip, 1.30f);
            s.handling = Math.Min(s.handling, 1.30f);
            s.braking = Math.Min(s.braking, 1.35f);
            return s;
        }

        /// <summary>0..100 "collection tune rating" for UI bars.</summary>
        public static float TuneRating(VehicleStats stats)
        {
            float top = UnityEngine.Mathf.InverseLerp(160f, 340f, stats.topSpeedKmh);
            return UnityEngine.Mathf.Clamp01(
                0.22f * top + 0.18f * stats.acceleration + 0.15f * stats.handling +
                0.12f * stats.braking + 0.13f * stats.grip + 0.10f * stats.nitroPower + 0.10f * stats.driftFactor
            ) * 100f;
        }
    }
}
