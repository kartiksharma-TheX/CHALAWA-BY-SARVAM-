using System;
using System.IO;
using UnityEngine;
using Apex.Progression;

namespace Apex.SaveSystem
{
    /// <summary>
    /// JSON save game at Application.persistentDataPath/apex_save.json.
    /// Corruption-tolerant: a bad file is quarantined to apex_save.corrupt and a fresh
    /// profile is returned instead of crashing the boot flow.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "apex_save.json";
        private static readonly object Sync = new object();

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static PlayerProfile Load()
        {
            lock (Sync)
            {
                try
                {
                    if (!File.Exists(SavePath)) return new PlayerProfile();
                    string json = File.ReadAllText(SavePath);
                    var profile = JsonUtility.FromJson<PlayerProfile>(json);
                    if (profile == null) throw new InvalidDataException("Save deserialized to null.");
                    if (profile.ownedVehicleIds == null || profile.ownedVehicleIds.Count == 0)
                        profile.ownedVehicleIds = new System.Collections.Generic.List<string> { "kestrel-s", "corsa-veloce" };
                    if (profile.bestLaps == null) profile.bestLaps = new System.Collections.Generic.List<TrackBestLap>();
                    if (profile.settings == null) profile.settings = new SettingsProfile();
                    if (profile.vehicleTunes == null) profile.vehicleTunes = new System.Collections.Generic.List<VehicleTune>();
                    if (profile.completedEventIds == null) profile.completedEventIds = new System.Collections.Generic.List<string>();
                    if (profile.achievements == null) profile.achievements = new System.Collections.Generic.List<string>();
                    return profile;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveManager] Failed to load save: {ex.Message}. Quarantining corrupt file.");
                    try
                    {
                        if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".corrupt", true);
                    }
                    catch (IOException ioEx) { Debug.LogError($"[SaveManager] Quarantine failed: {ioEx.Message}"); }
                    return new PlayerProfile();
                }
            }
        }

        public static void Save(PlayerProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            lock (Sync)
            {
                string json = JsonUtility.ToJson(profile, true);
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
        }

        public static void DeleteSave()
        {
            lock (Sync) { if (File.Exists(SavePath)) File.Delete(SavePath); }
        }
    }
}
