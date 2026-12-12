using System.Collections.Generic;
using System.IO;
using Chhalawa.Narrative;
using UnityEditor;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// Builds DialogueLine assets from Content/Dialogue/script_part1.csv and binds the generated
    /// voice clips by filename: DLG_Ch01_001_hi.wav and DLG_Ch01_001_en.wav.
    /// Menu: CHHALAWA/Import Dialogue Script.
    /// </summary>
    public static class DialogueCsvImporter
    {
        const string CsvPath = "Assets/_Project/Content/Dialogue/script_part1.csv";
        const string LineDir = "Assets/_Project/Content/Dialogues";
        const string VoiceDir = "Assets/_Project/Audio/Dialogue";

        [MenuItem("CHHALAWA/Import Dialogue Script")]
        public static void Import()
        {
            if (!File.Exists(CsvPath))
            {
                Debug.LogError($"[Dialogue] {CsvPath} not found.");
                return;
            }

            EnsureFolder(LineDir);
            var clips = IndexClips();

            string[] lines = File.ReadAllLines(CsvPath);
            int created = 0, updated = 0, missingVoice = 0;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cells = SplitCsv(lines[i]);
                if (cells.Length < 6) continue;

                string id = cells[0].Trim();
                string speaker = cells[1].Trim();
                string hindi = cells[3].Trim();
                string hinglish = cells[4].Trim();
                string english = cells[5].Trim();

                string path = $"{LineDir}/{id}.asset";
                var line = AssetDatabase.LoadAssetAtPath<DialogueLine>(path);
                bool isNew = line == null;

                if (isNew)
                {
                    line = ScriptableObject.CreateInstance<DialogueLine>();
                    AssetDatabase.CreateAsset(line, path);
                }

                line.LineId = id;
                line.Speaker = speaker;
                line.Hindi = hindi;
                line.Hinglish = hinglish;
                line.English = english;

                line.HindiVoice = Lookup(clips, id + "_hi");
                line.EnglishVoice = Lookup(clips, id + "_en");

                var reference = line.HindiVoice != null ? line.HindiVoice : line.EnglishVoice;
                line.StartOffset = 0f;
                line.EndOffset = reference != null ? reference.length : -1f;

                if (reference == null) missingVoice++;

                EditorUtility.SetDirty(line);
                if (isNew) created++; else updated++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Dialogue] {created} created, {updated} updated, {missingVoice} lines still without voice.");
        }

        static Dictionary<string, AudioClip> IndexClips()
        {
            var map = new Dictionary<string, AudioClip>();
            if (!Directory.Exists(VoiceDir)) return map;

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string key = Path.GetFileNameWithoutExtension(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) map[key] = clip;
            }

            return map;
        }

        static AudioClip Lookup(Dictionary<string, AudioClip> map, string key) =>
            map.TryGetValue(key, out var clip) ? clip : null;

        static string[] SplitCsv(string row)
        {
            var cells = new List<string>();
            bool inQuotes = false;
            var current = new System.Text.StringBuilder();

            foreach (char c in row)
            {
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { cells.Add(current.ToString()); current.Clear(); continue; }
                current.Append(c);
            }

            cells.Add(current.ToString());
            return cells.ToArray();
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}
