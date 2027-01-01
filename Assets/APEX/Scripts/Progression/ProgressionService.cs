using System;
using System.Collections.Generic;
using Apex.Core;
using Apex.Vehicles;

namespace Apex.Progression
{
    /// <summary>
    /// XP / credits / unlocks / achievements. All state lives in PlayerProfile;
    /// SaveManager persists it. No real-money mechanics anywhere in this economy.
    /// </summary>
    public sealed class ProgressionService
    {
        private readonly PlayerProfile _profile;

        public ProgressionService(PlayerProfile profile) => _profile = profile;
        public PlayerProfile Profile => _profile;

        public VehicleTune GetTune(string vehicleId)
        {
            var tune = _profile.vehicleTunes.Find(t => t.vehicleId == vehicleId);
            if (tune == null)
            {
                tune = new VehicleTune(vehicleId);
                _profile.vehicleTunes.Add(tune);
            }
            return tune;
        }

        public Dictionary<UpgradeCategory, int> GetUpgradeLevels(string vehicleId)
        {
            var t = GetTune(vehicleId);
            return new Dictionary<UpgradeCategory, int>
            {
                { UpgradeCategory.Engine, t.engine },
                { UpgradeCategory.Turbo, t.turbo },
                { UpgradeCategory.Transmission, t.transmission },
                { UpgradeCategory.Tyres, t.tyres },
                { UpgradeCategory.Suspension, t.suspension },
                { UpgradeCategory.Brakes, t.brakes },
                { UpgradeCategory.Nitro, t.nitro },
            };
        }

        public bool IsOwned(string vehicleId) => _profile.ownedVehicleIds.Contains(vehicleId);

        public bool MeetsUnlockRequirement(ApexVehicleDefinition def) =>
            _profile.level >= def.unlockLevel;

        public bool TryPurchase(ApexVehicleDefinition def)
        {
            if (def == null || IsOwned(def.id)) return false;
            if (!MeetsUnlockRequirement(def)) return false;
            if (_profile.credits < def.purchaseCredits) return false;
            _profile.credits -= def.purchaseCredits;
            _profile.ownedVehicleIds.Add(def.id);
            EventBus.Publish(new CreditsChanged { Delta = -def.purchaseCredits, Balance = _profile.credits });
            EventBus.Publish(new VehicleUnlocked { VehicleId = def.id });
            return true;
        }

        public bool TryBuyUpgrade(string vehicleId, UpgradeCategory category)
        {
            var t = GetTune(vehicleId);
            int current = CategoryLevel(t, category);
            int cost = UpgradeSystem.CostFor(category, current);
            if (cost < 0 || _profile.credits < cost) return false;
            _profile.credits -= cost;
            SetCategoryLevel(t, category, current + 1);
            EventBus.Publish(new CreditsChanged { Delta = -cost, Balance = _profile.credits });
            EventBus.Publish(new VehicleUpgraded { VehicleId = vehicleId, Category = category.ToString(), Level = current + 1 });
            return true;
        }

        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            _profile.xp += amount;
            int newLevel = XpToLevel(_profile.xp);
            if (newLevel != _profile.level)
            {
                _profile.level = newLevel;
                EventBus.Publish(new XpGained { Amount = amount, NewLevel = newLevel });
            }
            else EventBus.Publish(new XpGained { Amount = amount, NewLevel = _profile.level });
        }

        public void AddCredits(int amount)
        {
            _profile.credits = Math.Max(0, _profile.credits + amount);
            EventBus.Publish(new CreditsChanged { Delta = amount, Balance = _profile.credits });
        }

        public static int XpToLevel(int xp)
        {
            int level = 1;
            long cumulative = 0;
            while (true)
            {
                long need = ApexMath.XpForLevel(level);
                if (cumulative + need > xp) return level;
                cumulative += need;
                level++;
                if (level > 60) return level;
            }
        }

        public void RecordRaceComplete(bool won, string trackId, float bestLap, int xpReward, int creditReward)
        {
            _profile.racesCompleted++;
            if (won) _profile.racesWon++;
            if (bestLap > 0f)
            {
                var entry = _profile.bestLaps.Find(b => b.trackId == trackId);
                if (entry == null) _profile.bestLaps.Add(new TrackBestLap { trackId = trackId, bestLapSeconds = bestLap });
                else if (bestLap < entry.bestLapSeconds) entry.bestLapSeconds = bestLap;
            }
            AddXp(xpReward);
            AddCredits(creditReward);
            CheckAchievements(won);
        }

        private void CheckAchievements(bool won)
        {
            UnlockAchievement("first-finish", _profile.racesCompleted >= 1);
            UnlockAchievement("first-win", _profile.racesWon >= 1);
            UnlockAchievement("ten-wins", _profile.racesWon >= 10);
            UnlockAchievement("credit-collector", _profile.credits >= 100000);
            UnlockAchievement("collector-6", _profile.ownedVehicleIds.Count >= 6);
            UnlockAchievement("collector-12", _profile.ownedVehicleIds.Count >= 12);
            UnlockAchievement("level-10", _profile.level >= 10);
            UnlockAchievement("level-25", _profile.level >= 25);
        }

        private void UnlockAchievement(string id, bool condition)
        {
            if (!condition) return;
            if (_profile.achievements.Contains(id)) return;
            _profile.achievements.Add(id);
            EventBus.Publish(new AchievementUnlocked { AchievementId = id });
        }

        private static int CategoryLevel(VehicleTune t, UpgradeCategory c) => c switch
        {
            UpgradeCategory.Engine => t.engine,
            UpgradeCategory.Turbo => t.turbo,
            UpgradeCategory.Transmission => t.transmission,
            UpgradeCategory.Tyres => t.tyres,
            UpgradeCategory.Suspension => t.suspension,
            UpgradeCategory.Brakes => t.brakes,
            UpgradeCategory.Nitro => t.nitro,
            _ => 0
        };

        private static void SetCategoryLevel(VehicleTune t, UpgradeCategory c, int level)
        {
            switch (c)
            {
                case UpgradeCategory.Engine: t.engine = level; break;
                case UpgradeCategory.Turbo: t.turbo = level; break;
                case UpgradeCategory.Transmission: t.transmission = level; break;
                case UpgradeCategory.Tyres: t.tyres = level; break;
                case UpgradeCategory.Suspension: t.suspension = level; break;
                case UpgradeCategory.Brakes: t.brakes = level; break;
                case UpgradeCategory.Nitro: t.nitro = level; break;
            }
        }

        /// <summary>Apply the player's tuning to base stats for a vehicle.</summary>
        public VehicleStats TunedStats(ApexVehicleDefinition def) =>
            UpgradeSystem.Apply(def.baseStats, GetUpgradeLevels(def.id));
    }
}
