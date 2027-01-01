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
    /// quality/settings, then transitions to the main menu with a minimal loading overlay.
    /// </summary>
    public sealed class ApexBootstrap : MonoBehaviour
    {
        private Canvas _canvas;
        private Text _loadingText;

        private void Start()
        {
            BuildLoadingOverlay();
            LoadServices();
            _loadingText.text = "LOADING WORLD TOUR…";
            var op = SceneManager.LoadSceneAsync("MainMenu");
            if (op != null) op.completed += _ => ApplyQualityFromSave();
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

        private void ApplyQualityFromSave()
        {
            var progression = ServiceLocator.Resolve<ProgressionService>();
            int q = progression.Profile.settings.quality;
            ApexQuality.Current = q < 0 ? ApexQuality.DefaultForDevice() : (ApexQualityLevel)Mathf.Clamp(q, 0, 3);
            int fps = progression.Profile.settings.fpsLimit;
            if (fps > 0) ApexQuality.FpsLimit = fps;
            Audio.ApexAudio.ApplyVolumes(progression.Profile.settings);
            Destroy(gameObject); // bootstrap object should not persist into gameplay
            if (_canvas != null) Destroy(_canvas.gameObject); // overlay canvas is a root DontDestroyOnLoad object
        }
    }
}
