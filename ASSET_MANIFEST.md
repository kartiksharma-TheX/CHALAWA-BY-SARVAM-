# ASSET MANIFEST — APEX: WORLD TOUR

**Rule: no asset enters the project without a verified licence, attribution status and intended use recorded here.**

All assets below are **original works generated for this project** (code, synthesis or procedural geometry) — there are zero third-party vehicle meshes, zero downloaded car models, zero stock music, zero trademarked liveries. Generation scripts are in the repo; outputs are reproducible.

## 1. Vehicle models (31 cars)

| Asset | Source | Creator | Licence | Attribution | Intended use | Modifications |
|---|---|---|---|---|---|---|
| All 31 vehicle hulls, glasses, aero, wheels, lights, interiors | Procedural generator `Assets/APEX/Scripts/Vehicles/ApexMeshFactory.cs` at runtime | Apex Interactive (project code) | Project-original, all rights reserved | N/A | In-game vehicles + showcase | N/A |
| Vehicle stats & designs | `VehicleCatalog` (hand-authored data) | Apex Interactive | Project-original | N/A | Balance & identity | N/A |
| Deep metallic black paint direction | Creative direction per project brief | Apex Interactive | N/A | N/A | Flagship aesthetic | N/A |

## 2. Environment

| Asset | Source | Creator | Licence | Notes |
|---|---|---|---|---|
| Road ribbon mesh + lane markings | `TrackBuilder.BuildRoadMesh` + runtime-generated asphalt Texture2D | Apex Interactive | Project-original | Generated per build; no texture files |
| Barriers, gantries, tunnel ribs, props (neon signs, lamps, billboards, city blocks, warehouses, containers, pines, snow pines, palms, cliff rocks, dune mounds, spectator stands) | `TrackBuilder` composed primitives + generated materials | Apex Interactive | Project-original | Tokyo Neon fully dressed; other maps share the kit |
| Neon slogan palette | `TrackCatalog` data (`APEX`, `MIDNIGHT DRIVE`, `NEON SYNDICATE`, `TURBO RAMEN`, `VELOCITY`, `TOKYO GT`) | Apex Interactive | Project-original | No existing trademark reuse |
| Track splines (8 layouts) | `TrackCatalog` control points | Apex Interactive | Project-original | Unique per map |

## 3. Audio

| Asset | Source | Creator | Licence | Intended use |
|---|---|---|---|---|
| 19 engine loops (i4-turbo … concept incl. electric) | `tools/audio/gen_audio.py` additive synthesis | Apex Interactive | Project-original (synthesized) | Engine audio; RPM pitch-tracking |
| SFX: nitro burst, tyre screech loop, wind, rain, collision thud, countdown beep/go, victory & defeat stings, UI click, upgrade buy | `tools/audio/gen_audio.py` | Apex Interactive | Project-original (synthesized) | Game feedback |
| Music: `menu_theme.wav` (A-major additive synthwave), `race_theme.wav` (E-G-A riff) | `tools/audio/gen_audio.py` | Apex Interactive | Project-original (synthesized) | Menu & race music |

**Licensing notes on synthesized content:** every sample is computed from oscillators, harmonic series and filtered noise inside `gen_audio.py`. No recordings, samples, loops or compositions were imported. No attribution obligations. No melodies from existing works (riffs are pentatonic originals).

## 4. UI / fonts

| Asset | Source | Licence |
|---|---|---|
| All screens, icons, layout | Code-built UGUI (`Assets/APEX/Scripts/UI/`) | Project-original |
| Font | Unity built-in `LegacyRuntime` / system fonts | Unity engine asset, no redistribution of font binaries in repo |
| Sprites/icons | None — typography and primitives only | N/A |

## 5. Engine & packages

| Dependency | Version | Licence | Commercial use | Notes |
|---|---|---|---|---|
| Unity Editor | 6000.3.30f1 | Unity Companion Licence / EULA | Yes (royalty-free under seat) | Hub install; CI uses game-ci personal seat |
| Universal RP | 17.3.0 | Unity Companion Licence | Yes | Pinned in manifest |
| Addressables | 2.9.1 | Unity Companion Licence | Yes | Declared; content split planned |
| Input System | 1.20.2 | Unity Companion Licence | Yes | Pinned |
| Cinemachine | 3.1.7 | Unity Companion Licence | Yes | Declared; reserved for cinematics |
| ugui | 2.0.0 | Unity Companion Licence | Yes | Pinned |
| Test Framework | 1.4.5 | Unity Companion Licence | Yes | EditMode tests |

## 6. Deliberately excluded (researched, not used)

| Candidate | Reason |
|---|---|
| Mint CC0 car GLBs (mint.gg) | Verified CC0 and commercially usable, but project direction is fully procedural original models; also keeps repo free of third-party mesh licences. Revisit only if art bar requires |
| Kenney Car Kit (CC0) | Same reason; also blocked host (kenney.nl not in sandbox allowlist) — would require manual drop-in |
| glTF sample assets (Khronos, CC-BY-4.0) | Attribution-acceptable but visually off-brief (single concept car) |
| vecarz / Idle-Car-Empire models (CC-BY-NC-SA / mixed) | NC-SA terms restrict commercial use; rejected |
| Sketchfab scraping | Licence soup per model; rejected without per-model verification |
| "Unity racing starter kits" on GitHub | Licence ambiguity; rejected — physics and architecture written from scratch |

## 7. Verification log

- 2027-01-01 — No third-party binaries in repository. `find Assets -name '*.fbx' -o -name '*.glb'` → empty. All audio listed in §3 generated by repo script; total pack 4.1 MB.
- 2027-01-01 — Drive search for "license"/"APEX" files: no APEX-licensed assets found; project therefore ships zero third-party art.
- Future: any external asset must be added to this table **before** merge, with URL, licence text review date, and attribution string.
