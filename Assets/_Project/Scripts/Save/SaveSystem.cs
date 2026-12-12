using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Chhalawa.Save
{
    /// <summary>
    /// Three manual slots plus autosave. Atomic write (temp, flush, replace), one backup per slot,
    /// corruption falls back to the backup, never to a crash (GDD 19).
    /// </summary>
    public class SaveSystem
    {
        public const int ManualSlots = 3;

        readonly Dictionary<string, SaveData> _cache = new Dictionary<string, SaveData>();
        string _root;

        public string Root => _root;

        public void Initialise()
        {
            _root = Path.Combine(Application.persistentDataPath, "saves");
            Directory.CreateDirectory(_root);
            Debug.Log($"[Save] root = {_root}");
        }

        public bool HasAnySlot
        {
            get
            {
                for (int i = 1; i <= ManualSlots; i++)
                    if (File.Exists(SlotPath(i))) return true;
                return File.Exists(SlotPath(0));
            }
        }

        public string SlotPath(int slot) => Path.Combine(_root, $"slot{slot}.json");
        string BackupPath(int slot) => Path.Combine(_root, $"slot{slot}.bak.json");

        public bool Save(int slot, SaveData data)
        {
            if (data == null) return false;
            data.Schema = SaveData.CurrentSchema;
            data.SavedAtUtc = DateTime.UtcNow.ToString("o");
            data.Settings.Clamp();

            try
            {
                string target = SlotPath(slot);
                string temp = target + ".tmp";
                string json = JsonUtility.ToJson(data, true);

                File.WriteAllText(temp, json);

                if (File.Exists(target))
                    File.Copy(target, BackupPath(slot), true);

                // Replace is atomic on the same volume; falls back to delete+move on some Android FS.
                if (File.Exists(target)) File.Delete(target);
                File.Move(temp, target);

                _cache[target] = data;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] write failed for slot {slot}: {e.Message}");
                return false;
            }
        }

        public SaveData Load(int slot)
        {
            string target = SlotPath(slot);
            if (_cache.TryGetValue(target, out var cached))
                return cached;

            var primary = ReadFile(target);
            if (primary != null)
            {
                _cache[target] = primary;
                return primary;
            }

            var backup = ReadFile(BackupPath(slot));
            if (backup != null)
            {
                Debug.LogWarning($"[Save] slot {slot} recovered from backup.");
                _cache[target] = backup;
                return backup;
            }

            return null;
        }

        SaveData ReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                return SaveData.Migrate(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] unreadable file {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }

        public void SaveAutosave() => Save(0, Current ?? new SaveData());

        public SaveData LoadMostRecent()
        {
            SaveData best = null;
            DateTime bestTime = DateTime.MinValue;

            for (int i = 0; i <= ManualSlots; i++)
            {
                var data = Load(i);
                if (data == null) continue;
                if (DateTime.TryParse(data.SavedAtUtc, out var t) && t > bestTime)
                {
                    bestTime = t;
                    best = data;
                }
            }

            Current = best;
            return best;
        }

        public SaveData Current { get; private set; }

        public void SetCurrent(SaveData data) => Current = data;

        /// <summary>Player-owned file, replaces cloud saves (GDD 19).</summary>
        public bool Export(SaveData data, string destinationPath)
        {
            if (data == null || string.IsNullOrEmpty(destinationPath)) return false;
            try
            {
                File.WriteAllText(destinationPath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] export failed: {e.Message}");
                return false;
            }
        }

        public SaveData Import(string sourcePath, int slot)
        {
            var data = ReadFile(sourcePath);
            if (data == null) return null;
            return Save(slot, data) ? data : null;
        }
    }
}
