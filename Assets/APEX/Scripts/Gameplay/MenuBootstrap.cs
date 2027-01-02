using UnityEngine;
using Apex.Core;
using Apex.Vehicles;
using Apex.Progression;
using Apex.Garage;

namespace Apex.Gameplay
{
    /// <summary>
    /// Main menu scene (MainMenu.unity): showcase platform with the selected car,
    /// orbit camera, and the full menu UI. Survives nothing — clean scene per load.
    /// </summary>
    public sealed class MenuBootstrap : MonoBehaviour
    {
        private GameObject _carInstance;
        private CameraRig.ApexCameraRig _rig;

        private void Start()
        {
            ApexPostFx.Ensure();
            if (!ServiceLocator.TryResolve<ProgressionService>(out var progression))
            {
                // Safety net when the menu scene is entered directly in the editor.
                var profile = SaveSystem.SaveManager.Load();
                progression = new ProgressionService(profile);
                ServiceLocator.Register(progression);
                ServiceLocator.Register(new GarageService(progression));
                ServiceLocator.Register(new Apex.UI.GaragePersistence(() => SaveSystem.SaveManager.Save(progression.Profile)));
                ServiceLocator.Register(new Apex.UI.ShowcasePresenter());
            }

            BuildShowcaseStage();
            BuildMenuCamera();
            BuildUI();
            Apex.Audio.ApexAudio.ApplyVolumes(progression.Profile.settings);
            var music = gameObject.AddComponent<Apex.Audio.MenuMusic>();
            music.Play();

            ServiceLocator.Resolve<Apex.UI.ShowcasePresenter>().RefreshAction = RefreshShowcase;
        }

        private void BuildShowcaseStage()
        {
            // Lighting: warm key + cool rim for the hypercar reveal.
            RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.13f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = false;

            var stage = new GameObject("ShowcaseStage");
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            platform.name = "Turntable";
            platform.transform.SetParent(stage.transform, false);
            platform.transform.localScale = new Vector3(7.4f, 0.14f, 7.4f);
            platform.transform.position = new Vector3(0f, 0f, 0f);
            var pm = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            pm.color = new Color(0.05f, 0.05f, 0.06f);
            pm.SetFloat("_Metallic", 0.85f);
            pm.SetFloat("_Smoothness", 0.6f);
            platform.GetComponent<Renderer>().sharedMaterial = pm;

            var key = new GameObject("KeyLight").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.5f;
            key.color = new Color(1f, 0.9f, 0.8f);
            key.transform.rotation = Quaternion.Euler(38f, -30f, 0f);

            var rim = new GameObject("RimLight").AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.35f, 0.55f, 1.0f);
            rim.intensity = 1.8f;
            rim.range = 12f;
            rim.transform.position = new Vector3(-3.4f, 2.2f, -2.6f);

            var fill = new GameObject("FillLight").AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(1f, 0.35f, 0.25f);
            fill.intensity = 1.4f;
            fill.range = 10f;
            fill.transform.position = new Vector3(3.2f, 1.6f, 2.4f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(stage.transform, false);
            floor.transform.position = new Vector3(0f, -0.14f, 0f);
            floor.transform.localScale = new Vector3(30f, 1f, 30f);
            var fm = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            fm.color = new Color(0.02f, 0.02f, 0.025f);
            fm.SetFloat("_Metallic", 0.6f);
            fm.SetFloat("_Smoothness", 0.4f);
            floor.GetComponent<Renderer>().sharedMaterial = fm;

            RefreshShowcase();
        }

        private void RefreshShowcase()
        {
            if (_carInstance != null) Destroy(_carInstance);
            var progression = ServiceLocator.Resolve<ProgressionService>();
            var def = VehicleCatalog.Find(progression.Profile.selectedVehicleId) ?? VehicleCatalog.All[0];
            var tune = progression.GetTune(def.id);

            _carInstance = ApexMeshFactory.BuildVehicle(def, null);
            _carInstance.name = "ShowcaseCar";
            _carInstance.transform.position = new Vector3(0f, 0.02f, 0f);

            Color paint = ParseHex(tune.paintHex, def.body.paint);
            ApplyTint(_carInstance, "Hull", paint, 0.85f, 0.82f);
            Color rim = ParseHex(tune.rimColorHex, new Color(0.62f, 0.63f, 0.68f));
            ApplyTint(_carInstance, "Rim", rim, 0.95f, 0.75f);

            if (tune.underglowIndex > 0)
            {
                Color[] glow = { Color.clear, new Color(1f, 0.12f, 0.12f), new Color(0.1f, 0.85f, 1f), new Color(0.6f, 0.2f, 1f), new Color(0.9f, 0.95f, 1f), new Color(0.4f, 1f, 0.3f) };
                int idx = Mathf.Clamp(tune.underglowIndex, 0, glow.Length - 1);
                var under = new GameObject("Underglow").AddComponent<Light>();
                under.transform.SetParent(_carInstance.transform, false);
                under.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                under.type = LightType.Point;
                under.color = glow[idx];
                under.range = 4.4f;
                under.intensity = 1.6f;
            }
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            return ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var c) ? c : fallback;
        }

        private static void ApplyTint(GameObject car, string rendererName, Color color, float metallic, float smoothness)
        {
            // Procedural factory names renderers "Hull"/"Rim"; imported OBJ cars get a single
            // multi-submesh renderer with ApexPaint_*/ApexRim materials. Tint matching slots only.
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                bool byRenderer = r.name == rendererName || r.name.StartsWith(rendererName);
                var mats = r.materials; // instance copies
                if (mats == null) continue;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mn = mats[i] != null ? (mats[i].name ?? "").ToLowerInvariant() : "";
                    bool slotMatch = rendererName == "Hull" ? mn.Contains("paint") : mn.Contains("rim");
                    if (!byRenderer && !slotMatch) continue;
                    if (byRenderer && !slotMatch && mats.Length > 1) continue; // multi-submesh: only paint/rim slots
                    mats[i].color = color;
                    mats[i].SetFloat("_Metallic", metallic);
                    mats[i].SetFloat("_Smoothness", smoothness);
                    changed = true;
                }
                if (changed) r.materials = mats;
            }
        }

        private void BuildMenuCamera()
        {
            var camGo = new GameObject("MenuCamera", typeof(Camera));
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            _rig = camGo.AddComponent<CameraRig.ApexCameraRig>();
            if (_carInstance == null) RefreshShowcase();
            _rig.Configure(_carInstance.transform, CameraRig.CameraMode.Chase);
            _rig.OrbitLocked = true; // orbit is driven from Update in the menu
        }

        private void BuildUI()
        {
            var uiGo = new GameObject("UIManager", typeof(Apex.UI.UIManager));
            uiGo.GetComponent<Apex.UI.UIManager>().OnEventSelected = (trackId, mode, laps) =>
            {
                GameLaunchSelection.Set(trackId, mode, laps);
                UnityEngine.SceneManagement.SceneManager.LoadScene("Race");
                return true;
            };
            Apex.UI.GarageNavigator.Factory = (ui, pushBack) => Apex.UI.GarageScreen.Build(ui, pushBack);
        }

        private void Update()
        {
            if (_rig != null && _carInstance != null)
                _rig.OrbitAround(_carInstance.transform, 6.4f, 1.7f, 12f);
        }
    }
}
