# CHANGELOG — APEX: WORLD TOUR

All notable changes to this project are documented here. Format follows Keep a Changelog; versioning is semantic.

## [0.1.0] — 2027-01-01 — Initial APEX: WORLD TOUR

### Changed (breaking)
- **Project replaced.** The previous CHHALAWA project was removed (commit `61b0e1f`) and superseded by APEX: WORLD TOUR. Original backup retained externally (Drive archive `chhalawa-backup-e5171706.tar.gz`, 3 parts) per user instruction.

### Added
- Unity 6000.3.30f1 + URP 17.3.0 scaffold: `Packages/manifest.json`, `ProjectSettings/` (URP active via Tools menu, IL2CPP Android, ARM64, API 24/35, Portrait + landscape-right off), `.gitignore` (Unity standard + `builds/`), `.gitattributes` (LFS for binaries), full asmdef graph (15 assemblies).
- **Core**: EventBus (typed pub/sub), ServiceLocator, ApexPool, ApexQuality (LOW→ULTRA, FPS caps, device detect), ApexMath, Game version/IO helpers.
- **Vehicles**: `ApexVehicleDefinition`, 31-car `VehicleCatalog` across all 8 classes (Starters: Kestrel S, Corsa Veloce), `UpgradeSystem` (7 lines × 5 levels, costs, tune rating, apply), `ApexMeshFactory` procedural models (deep black hull loft, glass, aero, LED signatures, quad exhausts, wheels).
- **Physics**: `ApexVehicleController` (arcade-sim hybrid; traction circle, drift model, airborne, damage, speed-tapered steering), `Gearbox` (6-speed RPM), `NitroSystem` (recharge, drift-exit perfect window ×1.5), `IApexVehicleInput` + keyboard.
- **Racing**: `TrackCatalog` (8 destinations, splines, weather, props), `RacingSpline` (Catmull-Rom, curvature, closest-parameter), `TrackBuilder` (road ribbon, barriers, gantry, tunnels, neon, fog/lighting), `RaceSession` (all 13 modes, countdown, standings, elimination, time trials), `EventCatalog` (13 events per map + tokyo-neon boss), `RaceResult`/progression payout.
- **AI**: 9 rival personalities + `AIDriver` spline racing, curvature braking, overtake lanes, nitro discipline, mistake model, ±limit honest rubber-banding.
- **Progression**: XP/level curve, credit economy, achievements (12), career, best-lap tracking, `VehicleTune` persistence.
- **SaveSystem**: atomic JSON save with corruption quarantine.
- **Garage**: paint/rim hex, wheel designs, spoilers, body kits, underglows, calipers, decals; `GarageService` + screen.
- **UI**: code-built UGUI (1920×1080, safe area) — main menu, world-tour select, event select (13 modes, level gates), collection, profile, settings (quality/FPS/camera/layout/sensitivity/tilt/vibration/volumes), credits, garage (stats, tune rating, upgrade pips), HUD (speed/gear/position/lap/timer/nitro with perfect flash), pause, results, achievement toast.
- **Camera**: procedural rig — Chase/CloseChase/Hood/Cockpit, speed+nitro FOV, impact shake, menu/garage orbit, finish-line cinematic orbit.
- **Mobile**: touch controls (GAS/BRAKE/DRIFT/N2O pedals, steer buttons/tilt, default/lefty/compact/minimal layouts), `TouchVehicleInput`, `TiltReader`.
- **Audio**: 19 engine loops, 11 SFX, 2 original music themes (4.1 MB) — additive synthesis generator `tools/audio/gen_audio.py` (no samples, project-original).
- **Editor tooling**: `Tools/APEX/1 Build Scenes`, `Tools/APEX/2 Create URP Assets`, `Tools/APEX/3 Validate Game Data`, `BuildAndroidAPK` (game-ci entry).
- **Tests**: EditMode NUnit suite (math, gearbox, spline, catalogs, upgrades, progression, save round-trip).
- **CI**: `CI (no Unity)` (static gates: docs, pins, asmdefs, catalogs, audio) + `Build Android APK` (manual, Unity Personal seat, APK artifact).
- **Docs**: README, GAME_DESIGN_DOCUMENT, TECHNICAL_ARCHITECTURE, ASSET_MANIFEST (zero third-party assets; excluded-asset research log), DEVELOPMENT_ROADMAP, TEST_REPORT, BUILD_REPORT, this CHANGELOG.

### Known gaps (honest)
- Scenes regenerate in Editor/CI (`Tools/APEX/1`); EditorBuildSettings GUIDs are placeholders until then.
- Tokyo Neon fully dressed; the other seven maps share the prop kit but have lighter dressing (see DEVELOPMENT_ROADMAP).
- Unity compile/runtime behaviour **unverified** in the current sandbox; first APK run via GitHub Actions is the gate (see BUILD_REPORT).
