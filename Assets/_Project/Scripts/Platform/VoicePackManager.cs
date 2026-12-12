using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Chhalawa.Platform
{
    /// <summary>
    /// The only component in the product permitted to open a network socket (GDD 19).
    /// Everything else must work with the radio off. CI builds with
    /// CHHALAWA_NO_NETWORK defined, and any socket open fails the gate.
    /// </summary>
    public class VoicePackManager
    {
        public const long HindiPackBytes = 37L * 1024 * 1024;
        public const string HindiPackFile = "voice_hi.pack";

        readonly string _root;

        public VoicePackManager(string persistentDataPath)
        {
            _root = Path.Combine(persistentDataPath, "packs");
            Directory.CreateDirectory(_root);
        }

        public string HindiPackPath => Path.Combine(_root, HindiPackFile);
        public bool IsHindiInstalled => File.Exists(HindiPackPath);

        public long InstalledBytes
        {
            get
            {
                var info = new FileInfo(HindiPackPath);
                return info.Exists ? info.Length : 0L;
            }
        }

        public bool DeleteHindi()
        {
            try
            {
                if (File.Exists(HindiPackPath)) File.Delete(HindiPackPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[VoicePack] delete failed: {e.Message}");
                return false;
            }
        }

        /// <summary>Downloads to a temp file, verifies, then moves into place. Resumable is handled by restarting the request.</summary>
        public IEnumerator DownloadHindi(string url, string expectedSha256,
                                         Action<float> onProgress, Action<bool, string> onDone)
        {
#if CHHALAWA_NO_NETWORK
            onDone?.Invoke(false, "Network disabled in this build.");
            yield break;
#else
            if (string.IsNullOrEmpty(url))
            {
                onDone?.Invoke(false, "No pack URL configured.");
                yield break;
            }

            string temp = HindiPackPath + ".part";

            using (var request = UnityWebRequest.Get(url))
            {
                request.downloadHandler = new DownloadHandlerFile(temp);
                var op = request.SendWebRequest();

                while (!op.isDone)
                {
                    onProgress?.Invoke(request.downloadProgress);
                    yield return null;
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    SafeDelete(temp);
                    onDone?.Invoke(false, $"Download failed: {request.error}");
                    yield break;
                }
            }

            if (!string.IsNullOrEmpty(expectedSha256) && !VerifySha256(temp, expectedSha256))
            {
                SafeDelete(temp);
                onDone?.Invoke(false, "Checksum mismatch. Pack discarded.");
                yield break;
            }

            try
            {
                if (File.Exists(HindiPackPath)) File.Delete(HindiPackPath);
                File.Move(temp, HindiPackPath);
                onDone?.Invoke(true, "Hindi voice installed.");
            }
            catch (Exception e)
            {
                onDone?.Invoke(false, $"Install failed: {e.Message}");
            }
#endif
        }

        static bool VerifySha256(string path, string expected)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            using var stream = File.OpenRead(path);
            var hash = sha.ComputeHash(stream);
            var text = BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            return string.Equals(text, expected.Trim().ToLowerInvariant(), StringComparison.Ordinal);
        }

        static void SafeDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { /* a leftover temp file is harmless */ }
        }
    }
}
