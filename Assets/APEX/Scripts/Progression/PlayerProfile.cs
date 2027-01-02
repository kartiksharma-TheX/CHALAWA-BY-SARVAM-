using System;
using System.Collections.Generic;

namespace Apex.Progression
{
    /// <summary>Serialisable player profile. Stored as JSON by SaveManager.</summary>
    [Serializable]
    public class PlayerProfile
    {
        public string playerName = "Rookie";
        public int level = 1;
        public int xp = 0;
        public int credits = 12000;            // enough to feel the garage, not the endgame
        public string selectedVehicleId = "apex-concept-one";
        public List<string> ownedVehicleIds = new List<string> { "kestrel-s", "corsa-veloce" };
        public List<VehicleTune> vehicleTunes = new List<VehicleTune>();
        public List<string> achievements = new List<string>();
        public int careerChapter = 1;          // 1..5 career acts
        public int racesWon = 0;
        public int racesCompleted = 0;
        public List<TrackBestLap> bestLaps = new List<TrackBestLap>();
        public long lastDailyChallengeUtcTicks = 0;
        public int dailyStreak = 0;
        public int championshipPoints = 0;
        public List<string> completedEventIds = new List<string>();
        public SettingsProfile settings = new SettingsProfile();
    }

    [Serializable]
    public class VehicleTune
    {
        public string vehicleId;
        public int engine, turbo, transmission, tyres, suspension, brakes, nitro;
        public string paintHex = "#0A0A0F";
        public string rimColorHex = "#9EA0AB";
        public int wheelDesignIndex = 0;
        public int underglowIndex = 0;         // 0 = off
        public int spoilerIndex = 0;           // 0 = factory
        public int brakeCaliperIndex = 0;
        public int bodyKitIndex = 0;
        public string decalId = "none";

        public VehicleTune() { }
        public VehicleTune(string id) { vehicleId = id; }
    }

    [Serializable]
    public class TrackBestLap
    {
        public string trackId;
        public float bestLapSeconds;
    }

    [Serializable]
    public class SettingsProfile
    {
        public int quality = -1;        // -1 = device default
        public int fpsLimit = -1;       // -1 = quality preset
        public float steeringSensitivity = 1.0f;
        public bool tiltSteering = false;
        public bool vibration = true;
        public float masterVolume = 0.8f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.85f;
        public string controlLayout = "default";
        public int cameraMode = 0;      // 0 chase, 1 close, 2 hood, 3 cockpit
    }
}
