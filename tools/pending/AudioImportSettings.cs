// Chhalawa - audio import settings applier.
// Walks Assets/_Project/Audio and applies SFX / ambience import rules.
// Unity 6 (6000.x) / URP 17 editor API only.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Chhalawa.EditorTools
{
    /// <summary>
    /// One-click import settings for the procedural foley WAVs.
    /// Menu: CHHALAWA > Apply Audio Import Settings.
    /// </summary>
    public static class AudioImportSettings
    {
        // Root folder that holds the generated audio, relative to the project.
        private const string AudioRoot = "Assets/_Project/Audio";

        // Vorbis quality per category.
        private const float SfxQuality = 0.7f;
        private const float AmbienceQuality = 0.5f;

        // Clips longer than this are never preloaded.
        private const float PreloadThresholdSeconds = 3f;

        // Extensions we treat as audio. Everything else is skipped, not thrown on.
        private static readonly HashSet<string> AudioExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".wav", ".mp3", ".ogg", ".aif", ".aiff", ".flac", ".m4a"
        };

        // Path fragments / filename fragments that mark a looping ambience bed.
        private static readonly string[] AmbiencePathMarkers = { "/Ambience/", "/Loops/", "/Ambience_Loops/" };
        private static readonly string[] AmbienceNameMarkers = { "_loop", "_ambience", "_bed" };

        private struct Stats
        {
            public int Sfx;
            public int Ambience;
            public int Skipped;
            public int Failed;
        }

        [MenuItem("CHHALAWA/Apply Audio Import Settings")]
        public static void ApplyAudioImportSettings()
        {
            if (!AssetDatabase.IsValidFolder(AudioRoot))
            {
                Debug.LogError("[Chhalawa] Audio folder not found: " + AudioRoot +
                               ". Generate the WAVs first (tools/audio/gen_foley.py).");
                return;
            }

            string absoluteRoot = ToAbsolutePath(AudioRoot);
            if (!Directory.Exists(absoluteRoot))
            {
                Debug.LogError("[Chhalawa] Audio folder missing on disk: " + absoluteRoot);
                return;
            }

            string[] files = Directory.GetFiles(absoluteRoot, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            Stats stats = new Stats();
            StringBuilder report = new StringBuilder();
            report.AppendLine("[Chhalawa] Applying audio import settings under " + AudioRoot);

            for (int i = 0; i < files.Length; i++)
            {
                string absolute = files[i];
                string fileName = Path.GetFileName(absolute);

                if (EditorUtility.DisplayCancelableProgressBar(
                        "Chhalawa - Audio Import Settings",
                        fileName,
                        files.Length > 0 ? (float)i / files.Length : 0f))
                {
                    report.AppendLine("Cancelled by user after " + i + " file(s).");
                    break;
                }

                // Non-audio files and Unity sidecar files are skipped quietly.
                if (!AudioExtensions.Contains(Path.GetExtension(absolute)))
                {
                    stats.Skipped++;
                    continue;
                }

                string assetPath = ToAssetPath(absolute);
                try
                {
                    if (ApplyToAsset(assetPath, out string line, out bool isAmbience))
                    {
                        if (isAmbience)
                        {
                            stats.Ambience++;
                        }
                        else
                        {
                            stats.Sfx++;
                        }

                        report.AppendLine("  OK   " + line);
                    }
                    else
                    {
                        stats.Skipped++;
                        report.AppendLine("  SKIP " + assetPath + " (not an AudioImporter asset)");
                    }
                }
                catch (Exception e)
                {
                    stats.Failed++;
                    report.AppendLine("  FAIL " + assetPath + " -> " + e.GetType().Name + ": " + e.Message);
                }
            }

            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();

            report.AppendLine("Summary: SFX=" + stats.Sfx +
                              "  Ambience=" + stats.Ambience +
                              "  Skipped=" + stats.Skipped +
                              "  Failed=" + stats.Failed);
            Debug.Log(report.ToString());
        }

        /// <summary>
        /// Applies the settings for a single asset path. Returns false when the
        /// asset is not an audio importer (e.g. a stray texture or prefab).
        /// </summary>
        private static bool ApplyToAsset(string assetPath, out string line, out bool isAmbience)
        {
            line = string.Empty;
            isAmbience = false;

            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            AudioImporter audioImporter = importer as AudioImporter;
            if (audioImporter == null)
            {
                return false;
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                // Importer exists but no clip loaded: nothing sensible to set.
                return false;
            }

            isAmbience = IsAmbience(assetPath, clip);

            float duration = clip.length;
            bool longClip = duration > PreloadThresholdSeconds;

            AudioImporterSampleSettings settings = audioImporter.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isAmbience ? AmbienceQuality : SfxQuality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            // 0 = no forced conversion; the 48 kHz source is imported as authored.
            settings.conversionMode = 0f;

            audioImporter.defaultSampleSettings = settings;

            // Mono for point SFX; looping beds stay as authored (mono here, but rules hold).
            audioImporter.forceToMono = !isAmbience;
            audioImporter.loadInBackground = true;
            // Never preload anything longer than three seconds.
            audioImporter.preloadAudioData = !longClip;

            audioImporter.SaveAndReimport();

            line = string.Format(
                CultureInfo.InvariantCulture,
                "{0} | {1} | {2:0.00}s | vorbis q{3:0.0} | mono={4} | preload={5} | bg={6}",
                assetPath,
                isAmbience ? "ambience" : "sfx",
                duration,
                settings.quality,
                audioImporter.forceToMono,
                audioImporter.preloadAudioData,
                audioImporter.loadInBackground);
            return true;
        }

        /// <summary>Ambience if the path or clip name says so, or if it is a long loop.</summary>
        private static bool IsAmbience(string assetPath, AudioClip clip)
        {
            string normalised = assetPath.Replace('\\', '/');

            for (int i = 0; i < AmbiencePathMarkers.Length; i++)
            {
                if (normalised.IndexOf(AmbiencePathMarkers[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            string name = clip != null ? clip.name : Path.GetFileNameWithoutExtension(assetPath);
            string lower = name.ToLowerInvariant();
            for (int i = 0; i < AmbienceNameMarkers.Length; i++)
            {
                if (lower.Contains(AmbienceNameMarkers[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static string ToAssetPath(string absolutePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            string full = Path.GetFullPath(absolutePath).Replace('\\', '/');
            string root = projectRoot.Replace('\\', '/');
            if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                return full.Substring(root.Length).TrimStart('/');
            }

            return full;
        }
    }
}
