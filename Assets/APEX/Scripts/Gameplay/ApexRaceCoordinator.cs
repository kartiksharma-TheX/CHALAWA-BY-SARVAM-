using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Apex.Core;
using Apex.Vehicles;
using Apex.Racing;
using Apex.AI;
using Apex.Progression;
using Apex.Garage;
using Apex.Physics;
using Apex.UI;
using Apex.Mobile;

namespace Apex.Gameplay
{
    /// <summary>
    /// Race scene coordinator. Consumes GameLaunchSelection (set by the menu), builds the
    /// track, grids the player + AI rivals, drives the countdown → racing → results flow,
    /// feeds the HUD and pays out progression rewards. No invented outcomes — the result
    /// screen shows exactly what RaceSession computed.
    /// </summary>
    public sealed class ApexRaceCoordinator : MonoBehaviour
    {
        private TrackDefinition _track;
        private RaceSession _session;
        private GameObject _playerCar;
        private ApexVehicleController _playerController;
        private HUDScreen _hud;
        private UIManager _ui;
        private Apex.CameraRig.ApexCameraRig _rig;
        private ApexFx _fx;
        private Apex.Audio.VehicleAudioRig _audioRig;
        private float _goHideTimer;
        private bool _resultsShown;

        private void Start()
        {
            // Services (race scene may be entered directly in the editor).
            if (!ServiceLocator.TryResolve<ProgressionService>(out var progression))
            {
                var profile = SaveSystem.SaveManager.Load();
                progression = new ProgressionService(profile);
                ServiceLocator.Register(progression);
                ServiceLocator.Register(new GarageService(progression));
                ServiceLocator.Register(new Apex.UI.GaragePersistence(() => SaveSystem.SaveManager.Save(progression.Profile)));
                ServiceLocator.Register(new Apex.UI.ShowcasePresenter());
            }
            ApexQuality.Apply(ApexQuality.Current);
            ApexPostFx.Ensure();

            _track = TrackCatalog.Find(GameLaunchSelection.TrackId) ?? TrackCatalog.All[0];
            var mode = GameLaunchSelection.Mode;
            int laps = GameLaunchSelection.Laps;

            BuildTrack(out Vector3 startPos, out Quaternion startRot, out Vector3[] gates, out RacingSpline spline);
            SpawnLighting();
            SpawnPlayer(startPos, startRot, mode, spline);
            SpawnRivals(startPos, startRot, spline, progression);
            BuildRaceSystems(mode, gates, laps);
            BuildCamera();
            BuildTouchUI(mode);
            BuildHUDAndUi();
            Apex.Audio.ApexAudio.ApplyVolumes(progression.Profile.settings);
            var raceMusic = gameObject.AddComponent<Apex.Audio.RaceMusic>();
            raceMusic.Play();

            // Reward the player through the real services.
            EventBus.Subscribe<RaceFinished>(OnRaceFinished);
            EventBus.Subscribe<RaceCountdownTick>(OnCountdownTick);
            EventBus.Subscribe<RaceStarted>(OnRaceStarted);
        }

        private void OnCountdownTick(RaceCountdownTick tick) => _hud?.SetCountdown(tick.Count);

        private void OnRaceStarted(RaceStarted started)
        {
            _hud?.SetCountdown(0); // GO!
            _goHideTimer = 0.9f;
        }

        private void BuildTrack(out Vector3 startPos, out Quaternion startRot, out Vector3[] gates, out RacingSpline spline)
        {
            var result = TrackBuilder.Build(_track);
            spline = result.Spline;
            gates = result.Checkpoints;
            startPos = result.StartPosition;
            startRot = result.StartRotation;
        }

        private void SpawnLighting()
        {
            // Sun/moon is track-specific; keep a neutral disastrous-good key light.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = _track.night ? 0.35f : 1.25f;
            sun.color = _track.night ? new Color(0.62f, 0.68f, 0.95f) : new Color(1f, 0.96f, 0.88f);
            sun.transform.rotation = Quaternion.Euler(_track.night ? 28f : 52f, _track.night ? 160f : 35f, 0f);
            if (!_track.night) sun.shadows = LightShadows.Soft;
        }

        private void SpawnPlayer(Vector3 startPos, Quaternion startRot, RaceMode mode, RacingSpline spline)
        {
            var progression = ServiceLocator.Resolve<ProgressionService>();
            var def = VehicleCatalog.Find(progression.Profile.selectedVehicleId) ?? VehicleCatalog.All[0];
            var tuned = progression.TunedStats(def);

            _playerCar = ApexMeshFactory.BuildVehicle(def, null);
            _playerCar.name = "PlayerCar";
            ApplyTunePaint(_playerCar, progression.GetTune(def.id), def);

            // Grid slot 4 (behind the AI pole sitters) on the racing line.
            Vector3 tangent = startRot * Vector3.forward;
            _playerCar.transform.SetPositionAndRotation(startPos - tangent * 8f + Vector3.up * 0.35f, startRot);

            var rb = _playerCar.AddComponent<Rigidbody>();
            rb.mass = tuned.weightKg;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var controller = _playerCar.AddComponent<ApexVehicleController>();
            bool touchPreferred = Application.isMobilePlatform || UnityEngine.Input.touchSupported;
            IApexVehicleInput input = touchPreferred ? (IApexVehicleInput)new TouchVehicleInput() : new KeyboardVehicleInput();
            controller.Initialize(def, tuned, input);
            _playerController = controller;

            // Wire wheels for suspension/spin visuals.
            var wheels = _playerCar.GetComponentsInChildren<Transform>().Where(t => t.name == "Wheel").ToArray();
            AssignWheels(controller, wheels);

            var audioRig = _playerCar.AddComponent<Apex.Audio.VehicleAudioRig>();
            bool rain = _track.weather == Weather.Rain || _track.weather == Weather.Wet;
            audioRig.Configure(def.engineProfile, rain);
            _audioRig = audioRig;

            // Arcade juice: nitro flames, drift smoke, skid marks, speed streaks.
            var fx = _playerCar.AddComponent<ApexFx>();
            if (wheels.Length >= 4) fx.Configure(wheels[2], wheels[3], def.body.lengthM, def.body.widthM);
            _fx = fx;
        }

        private void AssignWheels(ApexVehicleController controller, Transform[] wheels)
        {
            // Order in hierarchy: FL, FR, RL, RR (factory creation order).
            if (wheels.Length >= 4) controller.SetWheels(wheels[0], wheels[1], wheels[2], wheels[3]);
        }

        /// <summary>Applies tune paint/rim colours to a spawned vehicle instance.</summary>
        public static void ApplyTunePaint(GameObject car, VehicleTune tune, ApexVehicleDefinition def)
        {
            if (tune == null) return;
            if (ColorUtility.TryParseHtmlString("#" + tune.paintHex?.TrimStart('#'), out var paint))
                ApplyTint(car, "Hull", paint, 0.85f, 0.82f);
            if (ColorUtility.TryParseHtmlString("#" + tune.rimColorHex?.TrimStart('#'), out var rim))
                ApplyTint(car, "Rim", rim, 0.95f, 0.75f);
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

        private void SpawnRivals(Vector3 startPos, Quaternion startRot, RacingSpline spline, ProgressionService progression)
        {
            var rng = new System.Random(System.Environment.TickCount);
            List<RivalPersonality> lineup;

            switch (GameLaunchSelection.Mode)
            {
                case RaceMode.RivalShowdown:
                    var featured = FeaturedRivalForMap(_track.id);
                    lineup = new List<RivalPersonality> { featured, RivalCatalog.All[0], RivalCatalog.All[2] };
                    break;
                case RaceMode.FinalBoss:
                    lineup = new List<RivalPersonality>
                    {
                        RivalCatalog.Find("kael-volkov"), RivalCatalog.Find("mateo-vidal"), RivalCatalog.Find("charlotte-beauchamp")
                    };
                    break;
                case RaceMode.Championship:
                case RaceMode.Career:
                    // Progressive difficulty: pick rivals around the player's win count.
                    int wins = progression.Profile.racesWon;
                    var ordered = RivalCatalog.All.OrderBy(r => r.skillRating).ToList();
                    int center = Mathf.Clamp(wins * 2, 1, ordered.Count - 2);
                    lineup = ordered.Skip(center - 1).Take(3).ToList();
                    break;
                default:
                    lineup = RivalCatalog.All.OrderBy(_ => rng.Next()).Take(3).ToList();
                    break;
            }

            Vector3 tangent = startRot * Vector3.forward;
            Vector3 right = startRot * Vector3.right;
            for (int i = 0; i < lineup.Count; i++)
            {
                var rival = lineup[i];
                if (rival == null) continue;
                var def = VehicleCatalog.Find(rival.signatureVehicleId) ?? VehicleCatalog.All[0];
                var tuned = UpgradeSystem.Apply(def.baseStats, new Dictionary<UpgradeCategory, int>
                {
                    { UpgradeCategory.Engine, Mathf.Clamp(rival.skillRating / 14, 0, 5) },
                    { UpgradeCategory.Tyres, Mathf.Clamp(rival.skillRating / 17, 0, 5) },
                    { UpgradeCategory.Suspension, Mathf.Clamp(rival.skillRating / 17, 0, 5) },
                });
                tuned.topSpeedKmh *= Mathf.Lerp(0.92f, 1.10f, Mathf.InverseLerp(0f, 100f, rival.skillRating));
                tuned.acceleration *= Mathf.Lerp(0.92f, 1.12f, Mathf.InverseLerp(0f, 100f, rival.skillRating));

                var car = ApexMeshFactory.BuildVehicle(def, null);
                car.name = "AI_" + rival.id;
                Vector3 gridPos = startPos + tangent * (-2f - i * 3.4f) + right * ((i % 2 == 0 ? 1.6f : -1.6f)) + Vector3.up * 0.35f;
                car.transform.SetPositionAndRotation(gridPos, startRot);

                var rb = car.AddComponent<Rigidbody>();
                rb.mass = tuned.weightKg;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var ai = car.AddComponent<ApexVehicleController>();
                var aiDriver = car.AddComponent<AIDriver>();
                var startT = Mathf.Repeat(0f - (i * 3.4f) / Mathf.Max(1f, spline.Length), 1f);
                aiDriver.Setup(spline, rival, startT, new List<Transform> { _playerCar.transform }, _playerCar.transform);
                // Opponent lists for on-track awareness (all cars know each other).
                ai.Initialize(def, tuned, aiDriver);
                AssignWheels(ai, car.GetComponentsInChildren<Transform>().Where(t => t.name == "Wheel").ToArray());
            }

            // Hand all car transforms to each AI so they can lane-manage and overtake.
            var allCars = FindObjectsByType<AIDriver>(FindObjectsSortMode.None);
            foreach (var ai in allCars)
            {
                var others = allCars.Where(o => o != ai).Select(o => o.transform).ToList();
                others.Add(_playerCar.transform);
                ai.SetOpponents(others);
            }
        }

        private RivalPersonality FeaturedRivalForMap(string trackId)
        {
            // Each destination is associated with one recurring rival.
            string id = trackId switch
            {
                "tokyo-neon" => "ryo-kurogane",
                "dubai-desert" => "yusuf-rahman",
                "alpine-pass" => "petra-lindqvist",
                "miami-coast" => "danny-reyes",
                "london-night" => "charlotte-beauchamp",
                "italian-coast" => "luca-moretti",
                "industrial-night" => "amara-osei",
                "hyperloop-grand" => "mateo-vidal",
                _ => "charlotte-beauchamp"
            };
            return RivalCatalog.Find(id);
        }

        private void BuildRaceSystems(RaceMode mode, Vector3[] gates, int laps)
        {
            var sessionGo = new GameObject("RaceSession", typeof(RaceSession));
            _session = sessionGo.GetComponent<RaceSession>();
            _session.Setup(_track, mode, mode == RaceMode.CheckpointRush || mode == RaceMode.DriftChallenge || mode == RaceMode.NitroChallenge ? 99 : laps, gates);
            _session.AddParticipant("player", ServiceLocator.Resolve<ProgressionService>().Profile.playerName, true, _playerCar.transform);
            foreach (var aiCar in FindObjectsByType<AIDriver>(FindObjectsSortMode.None))
            {
                string driverName = aiCar.Personality != null ? aiCar.Personality.displayName : aiCar.name;
                bool isBoss = aiCar.Personality != null && aiCar.Personality.style == DrivingStyle.EliteFinalBoss;
                _session.AddParticipant("ai_" + aiCar.gameObject.name, driverName, false, aiCar.transform, isBoss);
            }
        }

        private void BuildCamera()
        {
            var camGo = new GameObject("RaceCamera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = _playerCar.transform.position - _playerCar.transform.forward * 8f + Vector3.up * 3.5f;
            camGo.transform.LookAt(_playerCar.transform);
            _rig = camGo.AddComponent<Apex.CameraRig.ApexCameraRig>();
            int camMode = ServiceLocator.Resolve<ProgressionService>().Profile.settings.cameraMode;
            _rig.Configure(_playerCar.transform, (Apex.CameraRig.CameraMode)Mathf.Clamp(camMode, 0, 3));
            _rig.transform.position = camGo.transform.position;
        }

        private void BuildTouchUI(RaceMode mode)
        {
            bool touchPreferred = Application.isMobilePlatform || UnityEngine.Input.touchSupported;
            string layout = ServiceLocator.Resolve<ProgressionService>().Profile.settings.controlLayout ?? "default";
            if (touchPreferred)
            {
                var input = TouchControls.Build(transform, layout);
                input.TiltEnabled = ServiceLocator.Resolve<ProgressionService>().Profile.settings.tiltSteering;
                var tilt = gameObject.AddComponent<TiltReader>();
                tilt.Input = input;
                _playerController.SetInput(input);
            }
        }

        private void BuildHUDAndUi()
        {
            var uiGo = new GameObject("UIManager", typeof(UIManager));
            _ui = uiGo.GetComponent<UIManager>();
            var hudGo = HUDScreen.Create(_ui);
            _hud = hudGo.GetComponent<HUDScreen>();
        }

        private void Update()
        {
            if (_session == null || _hud == null) return;

            // Countdown display is driven by RaceCountdownTick / RaceStarted events.
            if (_goHideTimer > 0f)
            {
                _goHideTimer -= Time.deltaTime;
                if (_goHideTimer <= 0f) _hud.HideCountdown();
            }

            // Telemetry.
            _hud.SetSpeed(_playerController.SpeedKmh);
            _hud.SetGear(_playerController.Gearbox.CurrentGear);
            _hud.SetTimer(_session.RaceTime);
            _hud.SetPosition(_session.PlayerPosition(), _session.Participants.Count);
            int laps = GameLaunchSelection.Laps;
            var playerParticipant = _session.Participants.FirstOrDefault(p => p.IsPlayer);
            int currentLap = Mathf.Clamp((playerParticipant?.Lap ?? 0) + 1, 1, laps);
            _hud.SetLap(currentLap, laps);
            _hud.SetNitro(_playerController.Nitro.Normalized,
                _playerController.Nitro.PerfectWindowRemaining > 0f,
                _playerController.Nitro.IsActive);
            _hud.SetObjective(ObjectiveLine());

            // Audio telemetry.
            _audioRig?.Tick(
                Mathf.Clamp01((_playerController.Gearbox.Rpm - Gearbox.MinRpm) / (Gearbox.MaxRpm - Gearbox.MinRpm)),
                _playerController.IsDrifting,
                _playerController.Nitro.IsActive,
                Mathf.Clamp01(_playerController.SpeedKmh / 340f));
            _fx?.Tick(
                Mathf.Clamp01(_playerController.SpeedKmh / 340f),
                _playerController.Nitro.IsActive,
                _playerController.IsDrifting);

            // Pause requests from the HUD button.
            if (_pauseRequested)
            {
                _pauseRequested = false;
                ShowPauseMenu();
            }
        }

        private bool _pauseRequested;

        private void OnEnable() => EventBus.Subscribe<PauseRequested>(OnPauseRequested);
        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseRequested>(OnPauseRequested);
            EventBus.Unsubscribe<RaceFinished>(OnRaceFinished);
            EventBus.Unsubscribe<RaceCountdownTick>(OnCountdownTick);
            EventBus.Unsubscribe<RaceStarted>(OnRaceStarted);
        }

        private void OnPauseRequested(PauseRequested _) => _pauseRequested = true;

        private string ObjectiveLine()
        {
            switch (_session.Mode)
            {
                case RaceMode.DriftChallenge: return $"DRIFT  {_session.DriftScore:0} / 1500  ·  {_session.ModeTimer:0}s";
                case RaceMode.NitroChallenge: return $"NITRO USED  {_session.NitroSeconds:0.0}s / 12s  ·  {_session.ModeTimer:0}s";
                case RaceMode.CheckpointRush:
                    int gates = _session.Participants.Where(p => p.IsPlayer).Sum(p => p.GatesPassed);
                    return $"CHECKPOINTS  {gates} / 34  ·  {_session.ModeTimer:0}s";
                case RaceMode.Elimination: return $"ELIMINATION  LAST PLACE OUT IN {_session.EliminationTimer:0}s";
                case RaceMode.TimeTrial: return "TIME TRIAL  SET YOUR BEST LAP";
                default: return _session.Mode == RaceMode.FinalBoss ? "FINAL BOSS  BEAT KAEL VOLKOV" : "";
            }
        }

        private void ShowPauseMenu()
        {
            Time.timeScale = 0f;
            GameObject pause = null;
            pause = RaceScreens.BuildPauseMenu(_ui,
                onResume: () => { Time.timeScale = 1f; TeardownOverlay(pause); },
                onRestart: () => { Time.timeScale = 1f; SceneManager.LoadScene("Race"); },
                onQuitToMenu: () => { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); });
            pause.transform.SetParent(_ui.Root.transform, false);
        }

        private void TeardownOverlay(GameObject overlay) => Destroy(overlay);

        private void OnRaceFinished(RaceFinished evt)
        {
            if (_resultsShown) return;
            _resultsShown = true;
            _goHideTimer = 0f;
            _hud.HideCountdown();

            var progression = ServiceLocator.Resolve<ProgressionService>();
            var result = _session.LastResult;
            progression.RecordRaceComplete(
                result.ObjectiveMet && result.PlayerPosition == 1,
                result.TrackId,
                result.BestLap,
                result.XpEarned,
                result.CreditsEarned);
            SaveSystem.SaveManager.Save(progression.Profile);

            bool won = result.ObjectiveMet && result.PlayerPosition == 1;
            var sfx = won ? Apex.Audio.ApexAudio.WinSting : Apex.Audio.ApexAudio.LoseSting;
            if (sfx != null) AudioSource.PlayClipAtPoint(sfx, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.9f);

            var results = RaceScreens.BuildResults(_ui, result,
                onRetry: () => SceneManager.LoadScene("Race"),
                onNext: () => SceneManager.LoadScene("MainMenu"),
                onMainMenu: () => SceneManager.LoadScene("MainMenu"));
            results.transform.SetParent(_ui.Root.transform, false);
        }
    }
}
