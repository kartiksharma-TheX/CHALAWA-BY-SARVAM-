using System.Collections;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Apex.Core;
using Apex.Progression;
using Apex.SaveSystem;
using Apex.Garage;

namespace Apex.Gameplay
{
    /// <summary>
    /// Boot entry point (Bootstrap.unity): loads the save, registers services, applies
    /// quality/settings, then transitions to the main menu with a loading overlay.
    ///
    /// Defensive by design: every stage reports to the overlay, any exception is shown
    /// on screen (instead of an infinite silent "LOADING…"), and a hard timeout forces a
    /// synchronous scene load so the player can never be stuck on this screen.
    /// </summary>
    public sealed class ApexBootstrap : MonoBehaviour
    {
        private Canvas _canvas;
        private Text _loadingText;
        private bool _sceneActivated;

        private void Start()
        {
            try
            {
                Status("STARTING ENGINES…");
                BuildLoadingOverlay();

                Status("LOADING SAVE DATA…");
                LoadServices();

                Status("LOADING WORLD TOUR…");
                StartCoroutine(LoadMenuWithTimeout());
            }
            catch (Exception ex)
            {
                ShowError("BOOT FAILED AT START", ex);
            }
        }

        private void Status(string message)
        {
            Debug.Log("[ApexBootstrap] " + message);
            if (_loadingText != null) _loadingText.text = message;
        }

        private IEnumerator LoadMenuWithTimeout()
        {
            AsyncOperation op = null;
            try
            {
                op = SceneManager.LoadSceneAsync("MainMenu");
            }
            catch (Exception ex)
            {
                ShowError("SCENE LOAD THREW", ex);
                op = null;
            }

            if (op == null)
            {
                Debug.LogWarning("[ApexBootstrap] LoadSceneAsync returned null — forcing synchronous load.");
                Status("FORCING MENU LOAD…");
                ForceSyncLoad();
                yield break;
            }

            op.completed += _ => { _sceneActivated = true; ApplyQualityFromSaveSafe(); };

            // Hard timeout: if the async load never completes (slow device, asset issue),
            // destroy the overlay and force a synchronous single-mode load.
            const float timeoutSeconds = 6f;
            float elapsed = 0f;
            while (!_sceneActivated && elapsed < timeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                Status(elapsed < 1f ? "LOADING WORLD TOUR…" : $"LOADING WORLD TOUR… {Mathf.Clamp01(op.progress / 0.9f) * 100f:0}%");
                yield return null;
            }

            if (!_sceneActivated)
            {
                Debug.LogWarning($"[ApexBootstrap] Scene load timed out after {timeoutSeconds}s (progress {op.progress:0.00}) — forcing synchronous load.");
                ForceSyncLoad();
            }
        }

        private void ForceSyncLoad()
        {
            try
            {
                SceneManager.LoadScene("MainMenu"); // synchronous, Single mode
                ApplyQualityFromSaveSafe();
            }
            catch (Exception ex)
            {
                ShowError("FORCED MENU LOAD FAILED", ex);
            }
        }

        private void BuildLoadingOverlay()
        {
            var go = new GameObject("BootOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var br = (RectTransform)bg.transform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.015f, 0.015f, 0.02f);

            var txtGo = new GameObject("Logo", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            var tr = (RectTransform)txtGo.transform;
            tr.anchorMin = new Vector2(0.5f, 0.5f); tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, 60f); tr.sizeDelta = new Vector2(1200f, 160f);
            var txt = txtGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = "APEX";
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 150;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.96f, 0.96f, 1f);

            var subGo = new GameObject("Loading", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(go.transform, false);
            var sr = (RectTransform)subGo.transform;
            sr.anchorMin = new Vector2(0.5f, 0.5f); sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -60f); sr.sizeDelta = new Vector2(1200f, 60f);
            _loadingText = subGo.GetComponent<Text>();
            _loadingText.font = txt.font;
            _loadingText.text = "STARTING ENGINES…";
            _loadingText.alignment = TextAnchor.MiddleCenter;
            _loadingText.fontSize = 30;
            _loadingText.color = new Color(0.8f, 0.2f, 0.16f);
        }

        private void ShowError(string stage, Exception ex)
        {
            Debug.LogError($"[ApexBootstrap] {stage}: {ex}");
            if (_loadingText != null)
            {
                _loadingText.color = new Color(1f, 0.35f, 0.3f);
                _loadingText.text = $"{stage}\n{ex.Message}\n\nRESTART THE APP. IF THIS REPEATS, SCREENSHOT THIS SCREEN.";
            }
        }

        private void LoadServices()
        {
            var profile = SaveManager.Load();
            var progression = new ProgressionService(profile);
            var garage = new GarageService(progression);

            ServiceLocator.Register(progression);
            ServiceLocator.Register(garage);
            ServiceLocator.Register(new Apex.UI.GaragePersistence(() => SaveManager.Save(progression.Profile)));
            ServiceLocator.Register(new Apex.UI.ShowcasePresenter());
        }

        private void ApplyQualityFromSaveSafe()
        {
            try { ApplyQualityFromSave(); }
            catch (Exception ex)
            {
                Debug.LogError($"[ApexBootstrap] ApplyQualityFromSave failed: {ex}");
                // Still tear down the overlay so the player reaches the menu even if quality failed.
                if (_canvas != null) Destroy(_canvas.gameObject);
                if (gameObject != null) Destroy(gameObject);
            }
        }

        private void ApplyQualityFromSave()
        {
            var progression = ServiceLocator.Resolve<ProgressionService>();
            int q = progression.Profile.settings != null ? progression.Profile.settings.quality : -1;
            var level = q < 0 ? ApexQuality.DefaultForDevice() : (ApexQualityLevel)Mathf.Clamp(q, 0, 3);
            try
            {
                ApexQuality.Current = level; // PlayerPrefs-backed setter applies the level
            }
            catch (Exception ex)
            {
                // Quality settings must never block boot (device quality array may differ).
                Debug.LogWarning($"[ApexBootstrap] ApexQuality apply failed for {level}: {ex.Message}");
                try { QualitySettings.SetQualityLevel(Mathf.Min((int)level, QualitySettings.names.Length - 1), true); }
                catch (Exception inner) { Debug.LogWarning($"[ApexBootstrap] Quality fallback failed: {inner.Message}"); }
            }
            int fps = progression.Profile.settings != null ? progression.Profile.settings.fpsLimit : 0;
            try { if (fps > 0) ApexQuality.FpsLimit = fps; }
            catch (Exception ex) { Debug.LogWarning($"[ApexBootstrap] FpsLimit apply failed: {ex.Message}"); }
            try { Audio.ApexAudio.ApplyVolumes(progression.Profile.settings); }
            catch (Exception ex) { Debug.LogWarning($"[ApexBootstrap] Audio volumes apply failed: {ex.Message}"); }

            if (_canvas != null) Destroy(_canvas.gameObject); // overlay is a root DontDestroyOnLoad object
            if (this != null) Destroy(gameObject); // already gone when this fires from the async scene-load callback (single-mode load unloads us) — fake-null check avoids MissingReferenceException
        }
    }
}
