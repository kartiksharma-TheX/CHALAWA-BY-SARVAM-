using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Chhalawa.Narrative;
using UnityEditor;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// G1 and G2 automation (GDD 23). Menu: CHHALAWA/Validate. CI: -executeMethod
    /// Chhalawa.EditorTools.BuildValidation.RunAllCI
    /// </summary>
    public static class BuildValidation
    {
        const string ScriptsRoot = "Assets/_Project/Scripts";

        [MenuItem("CHHALAWA/Validate Project")]
        public static void RunAllMenu()
        {
            bool ok = RunAll();
            EditorUtility.DisplayDialog("CHHALAWA validation",
                ok ? "All checks passed." : "Validation failed. See the Console.", "OK");
        }

        /// <summary>Exit code 1 on failure so CI stops.</summary>
        public static void RunAllCI()
        {
            bool ok = RunAll();
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool RunAll()
        {
            bool ok = true;
            ok &= CheckEditorLeaks();
            ok &= CheckDialogueTracks();
            ok &= CheckSavePath();
            Debug.Log(ok ? "[Validation] PASS" : "[Validation] FAIL");
            return ok;
        }

        /// <summary>No runtime assembly may reference UnityEditor.</summary>
        static bool CheckEditorLeaks()
        {
            if (!Directory.Exists(ScriptsRoot))
            {
                Debug.LogError($"[Validation] {ScriptsRoot} is missing.");
                return false;
            }

            var pattern = new Regex(@"^\s*using\s+UnityEditor", RegexOptions.Multiline);
            bool ok = true;

            foreach (var file in Directory.GetFiles(ScriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains("EditorTools")) continue;
                string text = File.ReadAllText(file);
                if (pattern.IsMatch(text))
                {
                    Debug.LogError($"[Validation] Editor namespace leak: {file}");
                    ok = false;
                }
            }

            return ok;
        }

        /// <summary>Every dialogue line must carry all three subtitle tracks.</summary>
        static bool CheckDialogueTracks()
        {
            var guids = AssetDatabase.FindAssets("t:DialogueLine");
            bool ok = true;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var line = AssetDatabase.LoadAssetAtPath<DialogueLine>(path);
                if (line == null) continue;

                if (string.IsNullOrWhiteSpace(line.Hindi) ||
                    string.IsNullOrWhiteSpace(line.Hinglish) ||
                    string.IsNullOrWhiteSpace(line.English))
                {
                    Debug.LogError($"[Validation] {path} is missing a subtitle track.");
                    ok = false;
                }

                if (line.HindiVoice == null && line.EnglishVoice == null)
                {
                    Debug.LogError($"[Validation] {path} has no voice clip in either language.");
                    ok = false;
                }
            }

            Debug.Log($"[Validation] {guids.Length} dialogue lines checked.");
            return ok;
        }

        static bool CheckSavePath()
        {
            try
            {
                string root = Path.Combine(Application.persistentDataPath, "saves");
                Directory.CreateDirectory(root);
                string probe = Path.Combine(root, ".write_probe");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Validation] save path is not writable: {e.Message}");
                return false;
            }
        }
    }
}
