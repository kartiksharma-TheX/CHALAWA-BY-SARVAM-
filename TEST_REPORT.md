# TEST REPORT — APEX: WORLD TOUR

**Rule: this document reports only what actually ran.** Every entry states its environment. "Static" = cannot detect runtime/compile errors; "CI" = runs on GitHub-hosted runners; "Editor" = requires Unity (none of the editor-marked rows have executed yet in the current environment).

## 2027-01-01 — CI executed on branch (GitHub Actions)

| Run | Workflow | Result |
|---|---|---|
| 53141890677 | CI (no Unity) | **SUCCESS** — docs, version pins, asmdef closure, catalog integrity, audio pack |
| 53184598594 (run #18) | Build Android APK | **SUCCESS** — Unity 6000.3.30f1 batch compile PASS (0 CS errors); APK produced. See BUILD_REPORT for the 11 preceding failure iterations and their fixes |
| 53251963749 (run #19) | Build Android APK | FAILED — particlesystem built-in module + URP Core.Runtime ref (`3ea02b4`) |
| 53253572619 (run #20) | Build Android APK | FAILED — `ParticleSystemRenderer.renderAlignment` absent in Unity 6 (`ac988d8`) |
| 53255122904 (run #21) | Build Android APK | **SUCCESS** — feel-pack build: full solution compiles with new ApexFx/ApexPostFx; artifact `apex-world-tour-apk-21` (27.1 MB). Runtime look/behaviour still not device-tested |

## 2027-01-01 — Static & structural gates (executed locally)

| # | Test | Method | Result |
|---|---|---|---|
| T1 | No forbidden markers (cite/TODO/FIXME markers) anywhere in tracked sources | `tools/ci/check_project.py` | **PASS** |
| T2 | Pinned versions Unity 6000.3.30f1 · URP 17.3.0 · Addressables 2.9.1 · InputSystem 1.20.2 · Cinemachine 3.1.7 · ugui 2.0.0 · test-framework 1.4.5 | `check_project.py` | **PASS** |
| T3 | Required 8 docs exist with real content | `check_project.py` | **PASS** |
| T4 | asmdef JSON valid; references closed; Editor assemblies editor-only; runtime does not reference APEX.EditorTools | `tools/ci/check_asmdefs.py` | **PASS** (15 assemblies) |
| T5 | Audio pack: 19 engines + 11 SFX + 2 music present, all > 1.5 KB; manifest lists all 32 | `tools/ci/check_audio.py` | **PASS** (4.1 MB) |
| T6 | Catalog integrity: ≥ 30 vehicles unique ids; 9 unique rivals; 8 unique tracks; 13 modes | `tools/ci/check_catalogs.py` | **PASS** (31/9/8/13) |
| T7 | Vehicle catalog spot audit: `kestrel-s`, `ronin-gt500` stats within envelope | `check_catalogs.py` + manual read | **PASS** |
| T8 | Python syntax of `gen_audio.py` + gate scripts | `python3 -m py_compile` | **PASS** |
| T9 | Gearbox RPM/shift logic, spline math, upgrade costs, progression curve, save round-trip | `Assets/APEX/Tests/EditMode/ApexTests.cs` (NUnit) | **WRITTEN — NOT EXECUTED** (requires Unity Test Runner) |
| T10 | Unity compilation of the full solution | Build Android APK CI | **EXECUTED — PASS** (run #18, 53184598594; re-verified run #21, 53255122904 with feel pack) |
| T11 | Scene generation via `Tools/APEX/1 Build Scenes` | Editor batch (inside CI build) | **EXECUTED — PASS** (run #18): scenes generated headless as part of BuildAndroidAPK; APK packaged |
| T12 | Play-in-editor: menu → Tokyo Neon → race completion flow | Editor | **NOT EXECUTED** |
| T13 | On-device performance (60 fps HIGH tier) | Android hardware | **NOT EXECUTED** |

## What CI will run (future runs of `CI (no Unity)`)

T1–T6 automatically on every push/PR. The Android APK workflow executes T10–T11 on demand; artifacts attach APK + build log.

## Known verification gaps (explicit)

1. **Compile risk is real.** The repo currently contains no generated `.csproj`/library; Unity batch has not run. Any API drift (uGUI, Input System, URP) may surface compile errors; the first CI run is the gate. All scripts are written defensively (plain C#, minimal engine API surface) but are unproven.
2. **Scenes are authoritative only after `Tools/APEX/1` runs**; the three `.unity` files in git are placeholders until regenerated in Editor/CI.
3. **Balance is unverified.** Torque/grip curves, AI braking distances and nitro pricing have no telemetry behind them yet.
4. **Save/load**: corruption-quarantine path is implemented but untested against malformed JSON in the field.

## Honesty statement

An Android APK (`apex-world-tour-apk-18`, run #18) has been built by CI and is downloadable from the Actions artifact for 14 days (expires 2027-01-15). No device has run this game. Physics, AI, UI and progression code are implemented and now compile-verified, but remain unverified at runtime. Play-in-editor and on-device passes are still owed.
