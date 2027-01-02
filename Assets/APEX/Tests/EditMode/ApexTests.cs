using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Apex.Core;
using Apex.Physics;
using Apex.Racing;
using Apex.Vehicles;
using Apex.Progression;
using Apex.AI;
using Apex.SaveSystem;

namespace Apex.Tests
{
    public class CoreMathTests
    {
        [Test]
        public void SteeringFalloff_DecreasesWithSpeed()
        {
            Assert.Greater(ApexMath.SteeringFactor(0f), ApexMath.SteeringFactor(0.5f));
            Assert.Greater(ApexMath.SteeringFactor(0.5f), ApexMath.SteeringFactor(1f));
            Assert.AreEqual(1f, ApexMath.SteeringFactor(0f), 1e-4f);
        }

        [Test]
        public void WeightTransfer_BrakingPitchesForward()
        {
            Assert.Greater(ApexMath.LongitudinalTransfer(8f, 2.6f, 0.55f), 0f);
            Assert.Less(ApexMath.LongitudinalTransfer(-8f, 2.6f, 0.55f), 0f);
        }

        [Test]
        public void TractionCircle_ClampsOverBudgetForce()
        {
            var clamped = ApexMath.TractionCircle(new Vector2(10f, 0f), 5f);
            Assert.AreEqual(5f, clamped.magnitude, 1e-4f);
            var inside = ApexMath.TractionCircle(new Vector2(3f, 4f), 10f);
            Assert.AreEqual(5f, inside.magnitude, 1e-4f); // 3-4-5 triangle untouched
        }

        [Test]
        public void PerfectWindow_OnlyInsideWindow()
        {
            Assert.IsTrue(ApexMath.InPerfectWindow(0.5f, 0.9f));
            Assert.IsFalse(ApexMath.InPerfectWindow(1.2f, 0.9f));
        }

        [Test]
        public void SlipAngle_ZeroWhenStationary()
        {
            Assert.AreEqual(0f, ApexMath.SlipAngleDegrees(Vector3.forward, Vector3.zero), 1e-4f);
        }
    }

    public class GearboxTests
    {
        [Test]
        public void ShiftsUpUnderThrottle()
        {
            var gearbox = new Gearbox();
            bool shifted = false;
            for (int i = 0; i < 600; i++) shifted |= gearbox.Update(30f + i * 0.8f, 260f, 1f, 0.016f);
            Assert.Greater(gearbox.CurrentGear, 1);
            Assert.IsTrue(shifted);
        }

        [Test]
        public void RpmStaysInRange()
        {
            var gearbox = new Gearbox();
            for (int i = 0; i < 1000; i++) gearbox.Update(Random.Range(0f, 250f), 260f, 1f, 0.02f);
            Assert.GreaterOrEqual(gearbox.Rpm, Gearbox.MinRpm - 1f);
            Assert.LessOrEqual(gearbox.Rpm, Gearbox.MaxRpm + 1f);
        }
    }

    public class SplineTests
    {
        private static readonly Vector3[] Square =
        {
            new Vector3(0, 0, 0), new Vector3(100, 0, 0), new Vector3(100, 0, 100),
            new Vector3(0, 0, 100), new Vector3(-20, 0, 50), new Vector3(-10, 0, -20),
        };

        [Test]
        public void ClosedLoop_SamplesContinuously()
        {
            var spline = new RacingSpline(Square);
            var a = spline.Sample(0.999f);
            var b = spline.Sample(0.001f);
            Assert.Less(Vector3.Distance(a, b), spline.Length * 0.2f);
        }

        [Test]
        public void ClosestParameter_TracksNearbyPoint()
        {
            var spline = new RacingSpline(Square);
            float t = spline.ClosestParameter(new Vector3(100f, 0f, 50f), 64);
            float distance = Vector3.Distance(spline.Sample(t), new Vector3(100f, 0f, 50f));
            Assert.Less(distance, 25f);
        }

        [Test]
        public void Curvature_PositiveOnCorner()
        {
            var spline = new RacingSpline(Square);
            Assert.Greater(spline.Curvature(0.2f), 0f);
        }

        [Test]
        public void Length_IsPositive()
        {
            Assert.Greater(new RacingSpline(Square).Length, 100f);
        }
    }

    public class CatalogTests
    {
        [Test]
        public void VehicleCatalog_HasUniqueIds_AndRosterDepth()
        {
            var ids = VehicleCatalog.All.Select(v => v.id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "Duplicate vehicle ids in catalog");
            Assert.GreaterOrEqual(ids.Count, 30);
        }

        [Test]
        public void VehicleCatalog_StarterCarsAvailableAtLevelOne()
        {
            var starters = VehicleCatalog.All.Where(v => v.unlockLevel == 0).ToList();
            Assert.GreaterOrEqual(starters.Count, 2);
            foreach (var s in starters) Assert.AreEqual(0, s.purchaseCredits);
        }

        [Test]
        public void RivalCatalog_NineDistinctPersonalities()
        {
            var ids = RivalCatalog.All.Select(r => r.id).ToList();
            Assert.AreEqual(9, ids.Count);
            Assert.AreEqual(9, ids.Distinct().Count());
        }

        [Test]
        public void TrackCatalog_EightMaps_AllUnique()
        {
            var ids = TrackCatalog.All.Select(t => t.id).ToList();
            Assert.AreEqual(8, ids.Count);
            Assert.AreEqual(8, ids.Distinct().Count());
            Assert.AreEqual(8, TrackCatalog.All.Select(t => t.map).Distinct().Count());
        }

        [Test]
        public void EventCatalog_EveryTrackOffersThirteenModes()
        {
            foreach (var track in TrackCatalog.All)
            {
                int expected = track.id == "tokyo-neon" ? 14 : 13; // tokyo-neon adds the story Final Boss
                Assert.AreEqual(expected, EventCatalog.ForMap(track.id).Count, $"{track.displayName} missing modes");
                var modes = EventCatalog.ForMap(track.id).Select(e => e.Mode).Distinct().Count();
                Assert.AreEqual(13, modes, $"{track.displayName} mode coverage");
            }
        }

        [Test]
        public void VehicleStats_AreWithinSaneEnvelope()
        {
            foreach (var def in VehicleCatalog.All)
            {
                Assert.Greater(def.baseStats.topSpeedKmh, 150f, def.id);
                Assert.LessOrEqual(def.baseStats.topSpeedKmh, 340f, def.id);
                Assert.Greater(def.baseStats.weightKg, 900f, def.id);
                Assert.LessOrEqual(def.baseStats.weightKg, 2600f, def.id);
            }
        }
    }

    public class UpgradeTests
    {
        [Test]
        public void Costs_IncreasePerLevel_AndEndAtMax()
        {
            foreach (UpgradeCategory cat in System.Enum.GetValues(typeof(UpgradeCategory)))
            {
                int previous = 0;
                for (int level = 0; level < UpgradeSystem.MaxLevel; level++)
                {
                    int cost = UpgradeSystem.CostFor(cat, level);
                    Assert.Greater(cost, previous, $"{cat} level {level}");
                    previous = cost;
                }
                Assert.AreEqual(-1, UpgradeSystem.CostFor(cat, UpgradeSystem.MaxLevel));
            }
        }

        [Test]
        public void MaxLevelUpgrades_MeaningfullyRaiseStats()
        {
            var def = VehicleCatalog.All.First(v => v.id == "kestrel-s");
            var maxed = new System.Collections.Generic.Dictionary<UpgradeCategory, int>
            {
                { UpgradeCategory.Engine, 5 }, { UpgradeCategory.Turbo, 5 }, { UpgradeCategory.Transmission, 5 },
                { UpgradeCategory.Tyres, 5 }, { UpgradeCategory.Suspension, 5 }, { UpgradeCategory.Brakes, 5 }, { UpgradeCategory.Nitro, 5 }
            };
            var tuned = UpgradeSystem.Apply(def.baseStats, maxed);
            Assert.Greater(tuned.acceleration, def.baseStats.acceleration * 1.3f);
            Assert.Greater(tuned.grip, def.baseStats.grip * 1.2f);
            Assert.Greater(tuned.nitroPower, def.baseStats.nitroPower * 1.3f);
        }
    }

    public class ProgressionTests
    {
        [Test]
        public void XpToLevel_Monotonic()
        {
            int prev = 1;
            for (int xp = 0; xp < 500000; xp += 977)
            {
                int level = ProgressionService.XpToLevel(xp);
                Assert.GreaterOrEqual(level, prev);
                prev = level;
            }
        }

        [Test]
        public void PurchaseFlow_DeductsCredits_AndAddsOwnership()
        {
            var profile = new PlayerProfile { credits = 100000 };
            var progression = new ProgressionService(profile);
            var def = VehicleCatalog.All.First(v => v.purchaseCredits == 42000 && v.unlockLevel == 4); // ronin-gt500
            profile.level = Mathf.Max(profile.level, def.unlockLevel);
            Assert.IsTrue(progression.TryPurchase(def));
            Assert.AreEqual(100000 - def.purchaseCredits, profile.credits);
            Assert.IsTrue(progression.IsOwned(def.id));
            // Second purchase must fail silently.
            Assert.IsFalse(progression.TryPurchase(def));
        }

        [Test]
        public void RecordRaceComplete_AddsXpCreditsAndCounts()
        {
            var profile = new PlayerProfile { credits = 0 };
            var progression = new ProgressionService(profile);
            progression.RecordRaceComplete(true, "tokyo-neon", 88.5f, 500, 9000);
            Assert.AreEqual(1, profile.racesCompleted);
            Assert.AreEqual(1, profile.racesWon);
            Assert.AreEqual(9000, profile.credits);
            Assert.Greater(profile.xp, 0);
            Assert.AreEqual(1, profile.bestLaps.Count);
        }
    }

    public class SaveRoundtripTests
    {
        [Test]
        public void SaveLoad_RoundtripsProfile()
        {
            var original = new PlayerProfile
            {
                playerName = "Roundtrip Rookie",
                credits = 54321,
                level = 7,
                racesCompleted = 12,
                racesWon = 4,
            };
            original.ownedVehicleIds = new System.Collections.Generic.List<string> { "kestrel-s", "corsa-veloce", "ronin-gt500" };
            original.bestLaps = new System.Collections.Generic.List<TrackBestLap> { new TrackBestLap { trackId = "tokyo-neon", bestLapSeconds = 77.7f } };
            try
            {
                SaveManager.Save(original);
                var loaded = SaveManager.Load();
                Assert.AreEqual("Roundtrip Rookie", loaded.playerName);
                Assert.AreEqual(54321, loaded.credits);
                Assert.AreEqual(7, loaded.level);
                Assert.AreEqual(3, loaded.ownedVehicleIds.Count);
                Assert.AreEqual(1, loaded.bestLaps.Count);
                Assert.AreEqual(77.7f, loaded.bestLaps[0].bestLapSeconds, 1e-4f);
            }
            finally
            {
                SaveManager.DeleteSave();
            }
        }
    }
}
