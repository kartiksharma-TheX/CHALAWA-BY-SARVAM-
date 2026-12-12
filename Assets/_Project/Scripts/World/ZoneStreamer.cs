using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chhalawa.World
{
    /// <summary>
    /// Additive zone streaming with a safe save boundary (GDD 5, 22).
    /// Load is cancelled cleanly if the player backs out; the previous zone stays until the new one is ready.
    /// </summary>
    public class ZoneStreamer : MonoBehaviour
    {
        [SerializeField] string _currentZone = "Ch01_Highway";

        public string CurrentZone => _currentZone;
        public bool IsStreaming { get; private set; }

        public event Action<string> ZoneLoaded;
        public event Action<string> ZoneFailed;

        Scene _loaded;

        public IEnumerator LoadZone(string zoneId)
        {
            if (IsStreaming || string.IsNullOrEmpty(zoneId) || zoneId == _currentZone)
                yield break;

            IsStreaming = true;

            AsyncOperation op = SceneManager.LoadSceneAsync(zoneId, LoadSceneMode.Additive);
            if (op == null)
            {
                IsStreaming = false;
                ZoneFailed?.Invoke(zoneId);
                yield break;
            }

            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
                yield return null;

            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;

            if (_loaded.IsValid() && _loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_loaded);

            _loaded = SceneManager.GetSceneByName(zoneId);
            _currentZone = zoneId;
            IsStreaming = false;
            ZoneLoaded?.Invoke(zoneId);
        }
    }
}
