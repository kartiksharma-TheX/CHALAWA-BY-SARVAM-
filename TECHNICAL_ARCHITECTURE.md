# TECHNICAL ARCHITECTURE — APEX: WORLD TOUR

**Unity 6000.3.30f1 · URP 17.3.0 · Addressables 2.9.1 · Input System 1.20.2 · Cinemachine 3.1.7 (reserved, see §9)**

## 1. Layering & assemblies

```
APEX.Core        → no dependencies
APEX.Vehicles    → Core
APEX.Physics     → Core, Vehicles
APEX.Racing      → Core, Vehicles, Physics
APEX.AI          → Core, Vehicles, Physics, Racing
APEX.Progression → Core, Vehicles
APEX.Garage      → Core, Vehicles, Progression
APEX.UI          → Core, Vehicles, Racing, Progression, Garage
APEX.Camera      → Core, Vehicles, Physics
APEX.Mobile      → Core, Physics, Racing, Unity.InputSystem
APEX.SaveSystem  → Core
APEX.Audio       → Core
APEX.Gameplay    → all of the above (scene coordinators)
APEX.EditorTools → editor-only, CI build entry
APEX.Tests.EditMode → editor-only, NUnit
```

Rules: dependencies point one way; no cycles; `APEX.EditorTools` is never referenced by runtime code; `tools/ci/check_asmdefs.py` fails CI on unresolved references.

## 2. Core services

- **ServiceLocator** — typed service registry (ProgressionService, GarageService, persistence wrappers, ShowcasePresenter). Registered at boot; scenes may also self-register as a safety net.
- **EventBus** — static typed pub/sub (`RaceCountdownTick`, `RaceStarted`, `RaceFinished`, `LapCompleted`, `NitroActivated/Deactivated`, `VehicleUpgraded`, `CreditsChanged`, `XpGained`, `AchievementUnlocked`, `PauseRequested`…). UI and gameplay never touch each other directly for signals.
- **ApexPool** — generic prewarmable pool for high-frequency spawns.
- **ApexQuality** — LOW/MEDIUM/HIGH/ULTRA presets with device-default detection, FPS caps 30/60/90/120, shadow distance and cascades per tier.
- **ApexMath** — pure functions (steering falloff, weight transfer, traction circle, slip angle, XP curve) — EditMode-tested.

## 3. Vehicle model

`ApexVehicleDefinition` — plain serializable data (id, class, origin, unlock level, price, stats envelope, `BodyDesign` parameters, engine profile). `VehicleCatalog` holds 31 original definitions in one place (single source of truth; an editor bake to ScriptableObjects can be added without changing consumers).

**Procedural modeling** (`ApexMeshFactory`): hull is a lofted 7-sided cross-section through 9 stations (razor nose → hood → windshield → roof → haunches → tail) with wedge/haunch/wing morphs; separate glass canopy, carbon splitter, ducktail or pylon+swan-neck wing, diffuser, quad exhausts (hidden on EV), full-width LED tail, angular LED heads, interior pod with seats, four wheels with tyre/rim/brake-disc/caliper, mirrors. Paint is deep metallic black by direction; per-car tune hex overrides apply on spawn. No external meshes.

## 4. Physics (arcade-sim hybrid)

`ApexVehicleController` on a `Rigidbody` (ContinuousDynamic, interpolate) with custom planar dynamics — no WheelColliders:

- **Engine**: speed-tapered force curve `engineAccel(1 − v²/vmax²)` + drag `k·v²` + rolling + engine braking; **ABS-style brake modulation** (force cut under high slip).
- **Steering**: speed-sensitive max steer (38° low → 9° high) with smooth cubic falloff curve; yaw rate authority from handling stat + traction clamp at low speed.
- **Grip**: lateral velocity decomposition with a traction circle budget (`grip` stat + surface multiplier); drift state entered via handbrake or slip > 26°; counter-steer assistance scales with `driftFactor`.
- **Suspension**: 4 raycast feel via single ground probe + visual wheel raycast placement; body roll (steering) and pitch (accel) via damped springs.
- **Airborne**: raycast miss → reduced authority; on touchdown, pitch/roll blend to ground and angular velocity damped (landing stability).
- **Surfaces**: global grip multiplier (asphalt 1.0 / wet 0.80 / rain 0.72 / snow 0.66 / sand 0.80) set per track.
- **Damage**: impacts above threshold accumulate 0..1; effective stats decay up to 25%; smoke hooks via events.
- **Nitro** (`NitroSystem`): 100-unit meter, recharge ~6.5/s, +22 bonus on drift exit; **perfect nitro** = activation within 0.9 s after drift exit → ×1.5 power; HUD shows perfect window; exhaust flames/FOV punch read through `NitroSystem.IsActive`.
- **Gearbox**: 6-speed, RPM 900–7800, up at 7100 / down at 2600, exponential RPM approach; HUD shows gear; audio pitch tracks RPM.

## 5. Racing systems

`RacingSpline` — closed Catmull-Rom, arc-length-aware evaluation, `Curvature(t)` via tangent delta (AI braking), `ClosestParameter` (coarse 48 + 3 refine passes — re-anchors AI twice per second), O(n) gates.
`TrackBuilder` — runtime construction: road ribbon mesh (320 samples, generated asphalt+lane texture), barriers (200 segments/side), start gantry, checkpoint gates, ground, fog/ambient/weather lighting, per-map props (neon signs, tunnels, lamps, warehouses, dunes, pines, palms, city blocks). Tokyo Neon fully dressed; others drivable with unique identity.
`RaceSession` — countdown (3·2·1·GO), lap/checkpoint tracking (24 gates), live standings by (lap, gate, distance), Elimination (last place out every 22 s), Drift Challenge (score ≥ 1500 in 90 s), Nitro Challenge (12 s nitro in 100 s), Checkpoint Rush (34 gates in 110 s), Time Trial, Sprint, Classic, Career, Championship, Rival Showdown, Final Boss, Daily Challenge, Special Event. `RaceResult` is the only channel to progression (position, times, XP, credits, standings).
`EventCatalog` — 13 events per map, all implemented; Tokyo Neon adds a 15-level boss unlock.

## 6. AI rivals

`RivalPersonality` (id, nickname, style, skill, aggression, overtakePreference, brakingLateBias, nitroAggression, mistakeProbability, rubberBandLimit) — 9 authored personalities. `AIDriver` (an `IApexVehicleInput` consumed by the same controller the player uses — zero physics cheats):

1. Arc-length line tracking on the shared spline, re-anchored 2×/s.
2. Speed planning from `Curvature` (lateral accel budget per skill rating).
3. Lateral lane selection: corner-exit line; overtake lane moves to the flank opposite the car ahead (weighted by `overtakePreference`).
4. Nitro only on straights or when hunting within 26 m, gated by `nitroAggression` and charge > 35.
5. Mistake model: per-corner probability of a decaying steering disturbance.
6. Drift-specialist handbrake entries; defensive personalities hold the inside (lane target < 0).
7. **Rubber-band = honest**: ±(limit × 8%) top-speed nudge based on the gap; no teleport, no ghosting through barriers. Elite stat bumps are explicit (±10% max) and difficulty-scaled, not hidden.

## 7. Garage & progression

`GarageService` — owns every customization dimension (paint hex, rim hex, wheel design, spoiler, body kit, underglow, calipers, decals) persisted per vehicle in `VehicleTune`. `ProgressionService` — XP (curve `950·L^1.55`), credits, purchases (level-gated), 7 upgrade lines with per-level costs (engine/turbo/transmission/tyres/suspension/brakes/nitro), stat application `Apply()`, tune rating 0–100, achievements, career chapter, best laps per track. `SaveManager` — JSON at `persistentDataPath/apex_save.json`, atomic tmp→rename, corrupt-file quarantine to `.corrupt`, fresh profile on failure.

## 8. UI & mobile

UGUI built entirely in code (`UIManager` + `MenuScreens` + `GarageScreen` + `HUDScreen` + `RaceScreens`): every button is wired at runtime; safe-area aware; 1920×1080 reference with match 0.5. HUD: speed, gear, RPM-driven nitro bar with perfect-window flash, P/laps/timer, objective line, pause. `TouchControls` — hold-to-drive pedals (GAS/BRAKE/DRIFT/N2O), steer buttons or tilt (`TiltReader` on `Input.acceleration`), layouts default/lefty/compact/minimal; keyboard fallback in editor. Pause via isolated overlay with timescale 0.

## 9. What is deliberately not wired yet (honest)

- **Cinemachine** is declared in the manifest and used as the intended cutscene path, but the runtime camera system is the procedural `ApexCameraRig` (compiles without package API churn); a Cinemachine pass replaces the finish-line cinematic once in-editor tuning lands.
- **Addressables** is declared; content ships in Resources for now (generated audio). Addressable groups are the planned split when bundle sizes demand it.
- **8-map art depth**: Tokyo Neon is fully dressed (neon signs + tunnel + rain wet grip); other maps share the prop system with unique splines/atmospheres but lighter dressing. This is a content-depth gap, not a systems gap.
- **Scene inspection**: scenes are generated by `Tools/APEX/1 Build Scenes` so prefabs stay consistent; there is no hand-tuned scene YAML to review.

## 10. CI

`CI (no Unity)` — python gates: docs, pinned versions, forbidden markers, asmdef closure, catalog integrity (30+ vehicles/9 rivals/8 tracks/13 modes), audio pack presence. `Build Android APK` — manual, game-ci/unity-builder@v6, UNITY_EMAIL/UNITY_PASSWORD seat, serialized `unity-android-seat` concurrency, APK artifact upload.
