using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Vehicles;

namespace Apex.AI
{
    public enum DrivingStyle
    {
        AggressiveOvertaker, DefensiveRacer, PrecisionDriver, DriftSpecialist,
        NitroSpecialist, ShortcutHunter, Professional, AdaptiveChampion, EliteFinalBoss
    }

    /// <summary>
    /// Rival personality definition. Every weight is 0..1 unless noted.
    /// These drive concrete decisions in AIDriver — not flavour text.
    /// </summary>
    [Serializable]
    public class RivalPersonality
    {
        public string id;
        public string displayName;
        public string nickname;
        public string nationality;
        public DrivingStyle style;
        public string signatureVehicleId;     // VehicleCatalog id
        [Range(0, 100)] public int skillRating;
        [Range(0, 1)] public float aggression;
        [Range(0, 1)] public float overtakePreference; // vs defending space
        [Range(0, 1)] public float brakingLateBias;    // higher = brakes later
        [Range(0, 1)] public float nitroAggression;    // uses nitro often / early
        [Range(0, 1)] public float mistakeProbability; // per corner
        [Range(0, 1)] public float rubberBandLimit;    // max +- influence of adaptive aid
        public string archetype;                       // short human tag for UI
        public string backstory;
    }

    /// <summary>The nine recurring APEX rivals.</summary>
    public static class RivalCatalog
    {
        private static List<RivalPersonality> _all;
        public static IReadOnlyList<RivalPersonality> All => _all ??= Build();

        public static RivalPersonality Find(string id)
        {
            foreach (var r in All) if (r.id == id) return r;
            return null;
        }

        private static List<RivalPersonality> Build() => new List<RivalPersonality>
        {
            new RivalPersonality {
                id = "ryo-kurogane", displayName = "Ryo Kurogane", nickname = "The Shinkansen",
                nationality = "Japan", style = DrivingStyle.AggressiveOvertaker,
                signatureVehicleId = "kaizen-blackwing", skillRating = 88,
                aggression = 0.85f, overtakePreference = 0.8f, brakingLateBias = 0.7f,
                nitroAggression = 0.75f, mistakeProbability = 0.08f, rubberBandLimit = 0.35f,
                archetype = "Aggressive Overtaker",
                backstory = "Ex-touge prodigy. Hunts slipstreams into the final corner and sends it. Brakes later than physics enjoys."
            },
            new RivalPersonality {
                id = "petra-lindqvist", displayName = "Petra Lindqvist", nickname = "The Wall",
                nationality = "Sweden", style = DrivingStyle.DefensiveRacer,
                signatureVehicleId = "ironclad-gt1000", skillRating = 82,
                aggression = 0.55f, overtakePreference = 0.15f, brakingLateBias = 0.35f,
                nitroAggression = 0.35f, mistakeProbability = 0.04f, rubberBandLimit = 0.3f,
                archetype = "Defensive Racer",
                backstory = "Former rally co-driver turned ice-circuit enforcer. Defends the inside like a bailiff with a warrant."
            },
            new RivalPersonality {
                id = "amara-osei", displayName = "Amara Osei", nickname = "Metronome",
                nationality = "Ghana", style = DrivingStyle.PrecisionDriver,
                signatureVehicleId = "sereno-lp640", skillRating = 85,
                aggression = 0.35f, overtakePreference = 0.4f, brakingLateBias = 0.5f,
                nitroAggression = 0.5f, mistakeProbability = 0.02f, rubberBandLimit = 0.3f,
                archetype = "Precision Driver",
                backstory = "Data-obsessed engineer. Every apex clipped within ten centimetres. Rarely spectacular. Never wrong."
            },
            new RivalPersonality {
                id = "luca-moretti", displayName = "Luca Moretti", nickname = "Laterale",
                nationality = "Italy", style = DrivingStyle.DriftSpecialist,
                signatureVehicleId = "corsa-veloce", skillRating = 74,
                aggression = 0.7f, overtakePreference = 0.65f, brakingLateBias = 0.6f,
                nitroAggression = 0.6f, mistakeProbability = 0.12f, rubberBandLimit = 0.35f,
                archetype = "Drift Specialist",
                backstory = "Posters of him sliding sideways hang in every karting club in Turin. Fastest sideways is his religion."
            },
            new RivalPersonality {
                id = "danny-reyes", displayName = "Danny Reyes", nickname = "Nitrous",
                nationality = "USA", style = DrivingStyle.NitroSpecialist,
                signatureVehicleId = "aurora-x", skillRating = 78,
                aggression = 0.75f, overtakePreference = 0.7f, brakingLateBias = 0.55f,
                nitroAggression = 0.95f, mistakeProbability = 0.1f, rubberBandLimit = 0.35f,
                archetype = "Nitro Specialist",
                backstory = "Drag-strip convert. If there is NOS in the bottle and asphalt ahead, he is already gone."
            },
            new RivalPersonality {
                id = "yusuf-rahman", displayName = "Yusuf Rahman", nickname = "Shortline",
                nationality = "UAE", style = DrivingStyle.ShortcutHunter,
                signatureVehicleId = "mistral-r", skillRating = 71,
                aggression = 0.6f, overtakePreference = 0.75f, brakingLateBias = 0.5f,
                nitroAggression = 0.55f, mistakeProbability = 0.15f, rubberBandLimit = 0.4f,
                archetype = "Risk-Taking Shortcut Hunter",
                backstory = "Reads kerbs like scripture. Finds the fifty metres the designers didn't think you'd dare."
            },
            new RivalPersonality {
                id = "charlotte-beauchamp", displayName = "Charlotte Beauchamp", nickname = "The Professor",
                nationality = "United Kingdom", style = DrivingStyle.Professional,
                signatureVehicleId = "solstice-s8", skillRating = 83,
                aggression = 0.5f, overtakePreference = 0.5f, brakingLateBias = 0.45f,
                nitroAggression = 0.5f, mistakeProbability = 0.03f, rubberBandLimit = 0.3f,
                archetype = "Consistent Professional",
                backstory = "Three-time series champion. Never improvises, never panics, never misses the podium."
            },
            new RivalPersonality {
                id = "mateo-vidal", displayName = "Mateo Vidal", nickname = "El Campeón",
                nationality = "Argentina", style = DrivingStyle.AdaptiveChampion,
                signatureVehicleId = "valkyrie-am", skillRating = 91,
                aggression = 0.72f, overtakePreference = 0.68f, brakingLateBias = 0.65f,
                nitroAggression = 0.7f, mistakeProbability = 0.06f, rubberBandLimit = 0.45f,
                archetype = "Adaptive Championship Rival",
                backstory = "Reads the race like chess. Changes lines, changes plan, changes outcome. The championship favourite."
            },
            new RivalPersonality {
                id = "kael-volkov", displayName = "Kael Volkov", nickname = "Apex Predator",
                nationality = "Monaco", style = DrivingStyle.EliteFinalBoss,
                signatureVehicleId = "vantablack-one", skillRating = 97,
                aggression = 0.9f, overtakePreference = 0.85f, brakingLateBias = 0.8f,
                nitroAggression = 0.85f, mistakeProbability = 0.02f, rubberBandLimit = 0.5f,
                archetype = "Elite Final Boss",
                backstory = "Reigning APEX World Tour champion. Undefeated in eleven meetings. The throne you came to take."
            }
        };
    }
}
