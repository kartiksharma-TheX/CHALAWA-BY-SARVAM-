using System;
using Chhalawa.Core;
using Chhalawa.Platform;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Boot
{
    /// <summary>
    /// Single entry point. Order matters: settings, save, platform, then gameplay.
    /// Nothing else in the project creates a service (GDD 22).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] bool _loadAutosaveOnStart = true;

        public static GameBootstrap Instance { get; private set; }
        public bool IsReady { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            try
            {
                Boot();
            }
            catch (Exception e)
            {
                Debug.LogError($"[Bootstrap] failed: {e}");
                IsReady = false;
            }
        }

        void Boot()
        {
            ServiceLocator.ResetForTests();

            var settings = GameSettings.Defaults();
            ServiceLocator.Register(settings);

            var save = new SaveSystem();
            ServiceLocator.Register(save);
            save.Initialise();

            var platform = new PlatformServices();
            ServiceLocator.Register(platform);
            platform.Initialise(settings, save);

            if (_loadAutosaveOnStart && save.HasAnySlot)
                save.LoadMostRecent();

            ServiceLocator.Seal();
            IsReady = true;
            Debug.Log("[Bootstrap] ready.");
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || !IsReady) return;
            if (ServiceLocator.TryGet<SaveSystem>(out var save))
                save.SaveAutosave();
        }

        void OnApplicationQuit()
        {
            if (!IsReady) return;
            if (ServiceLocator.TryGet<SaveSystem>(out var save))
                save.SaveAutosave();
        }
    }
}
