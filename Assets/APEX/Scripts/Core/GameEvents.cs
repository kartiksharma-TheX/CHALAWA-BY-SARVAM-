using System;

namespace Apex.Core
{
    // ---- Race lifecycle ----
    public struct RaceCountdownTick { public int Count; }
    public struct RaceStarted { public int GridCount; }
    public struct RaceFinished { public string WinnerId; public int PlayerPosition; public float WinningTime; }
    public struct LapCompleted { public string VehicleId; public int Lap; public float LapTime; }

    // ---- Vehicle ----
    public struct NitroActivated { public string VehicleId; public bool Perfect; }
    public struct NitroDeactivated { public string VehicleId; }
    public struct VehicleUpgraded { public string VehicleId; public string Category; public int Level; }
    public struct VehicleUnlocked { public string VehicleId; }

    // ---- Progression ----
    public struct XpGained { public int Amount; public int NewLevel; }
    public struct CreditsChanged { public int Delta; public int Balance; }
    public struct AchievementUnlocked { public string AchievementId; }

    // ---- UI ----
    public struct ScreenRequested { public string ScreenId; }
    public struct SettingsChanged { public string Key; }
}
