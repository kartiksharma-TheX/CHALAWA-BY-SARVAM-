# ASSET MANIFEST — APEX: WORLD TOUR

**Rule: no asset enters the project without a verified licence, attribution status and intended use recorded here.**

All entries are licence-clean for commercial use (CC0 / CC BY 4.0 / Unity engine assets / project-original). Generation scripts and conversion notes for third-party sources are in the repo; outputs are reproducible.

## 1. Vehicle models (38 total)

| Asset | Source | Creator | Licence | Attribution | Intended use | Modifications |
|---|---|---|---|---|---|---|
| 31 vehicle hulls, glasses, aero, wheels, lights, interiors | Procedural generator `Assets/APEX/Scripts/Vehicles/ApexMeshFactory.cs` at runtime | Apex Interactive (project code) | Project-original, all rights reserved | N/A | In-game vehicles + showcase | N/A |
| **APEX Concept One** (real 213k-tri mesh, `Models/CarConcept/CarConcept.obj`) | Khronos glTF-Sample-Assets `Models/CarConcept` | Eric Chadwick / Darmstadt Graphics Group GmbH © 2024, based on public-domain "Free Concept Car 004" by Unity Fan | **CC BY 4.0** | In-game SETTINGS → CREDITS + `CREDITS.md` | Showcase vehicle (real mesh) | GLB→OBJ converter (`tools/assets/glb2obj.py` pattern), triangle-winding normalisation, Khronos plate badge replaced with original APEX badge texture, materials remapped to URP/Lit |
| **7 CC0 racing cars** (`Models/ImportedCars/{bluehour,broadside,longnote,quickstep,skipjack,windshift,spectral_gt_rs}/`) — Bluehour S (Hypercar), Longnote GT (Supercar), Broadside Muscle (TunedPerformance), Windshift RS (TrackWeapon), Quickstep Coupe, Skipjack Hatch (StreetSport) | github.com/zuujis-cc0/free-game-assets-cars (`models/<n>/<n>.glb`, `car.json`) | Zuujis | **CC0 1.0 Universal** | Not required; listed in `CREDITS.md` + in-game credits anyway | Playable roster; brand-free, fictional marques + Spectral GT RS (Supercar, `Models/ImportedCars/spectral_gt_rs/`, from github.com/JaronKBragg7337/spectral-gt-rs, author's procedural Blender build, **CC0-1.0** licensed) | GLB→OBJ via `tools/assets/glb2obj.py` (node transforms baked, metres, +Z fwd, grounded y=0); MTL rebuilt (Kd per sub-mesh); URP/Lit remap + HDR emission at runtime (`ApexMeshFactory.ApplyImportedMaterials`); paint tinted from `body.paint`; tuned paint/rim tints supported via material-name matching |
| Vehicle stats & designs (roster data) | `VehicleCatalog` | Apex Interactive | Project-original | N/A | Balance & identity | N/A |
| Deep metallic black paint direction | Creative direction per project brief | Apex Interactive | N/A | N/A | Flagship aesthetic | N/A |

## 2. Environment

| Asset | Source | Creator | Licence | Notes |
|---|---|---|---|---|
| Road ribbon mesh + lane markings | `TrackBuilder.BuildRoadMesh` | Apex Interactive | Project-original | Generated per build |
| **Ground PBR** (`Textures/Ground/{Sand01,SnowAerial,DryGrass,SparseGrass,RedDirt,LimestoneGravel}_{Diff,Normal}.jpg`, **2K**) | Poly Haven (sand_01, snow_field_aerial, withered_grass, sparse_grass, terrain_red_01, stadium_limestone_gravel_floor), via zuujis-cc0 GitHub mirror | Poly Haven | **CC0 1.0** | Per-map 900 m ground planes (`TrackBuilder.GroundTextureFor`); Tokyo/London keep flat urban dark; 64× tiling; normal maps imported as Unity Normal maps in CI |
| Road asphalt PBR albedo + normal ("RoadAsphaltAlbedo.jpg" + "RoadAsphaltNormal.png", native **2K-JPG**) | ambientCG **Asphalt033** (CC0), via zuujis-cc0 GitHub mirror (`ambientcg-materials-asphalt-3`) | ambientCG | **CC0 1.0** | 2K rebuild via `tools/assets/make_road_albedo.py`: worn lane markings composited (solid white edges, dashed double-yellow centre, wheel-track wear, noise-erosion stencil), UnsharpMask; normal (OpenGL) stored linear PNG, imported as Normal map type in CI build |
| Carbon fibre weave ("Textures/CarbonFiber/*") for splitters/wings/diffusers | BabylonJS Assets `meshes/ClearCoatShaderBall/` | BabylonJS / Khronos community | **CC BY 4.0** | Splitters/wings/diffusers; 2×2 twill; normal map linear-encoded, imported as Normal map type; in-game credits |
| **HDRI skyboxes** (`Environment/SkyDay.exr` = ambientCG DaySkyHDRI026A 2K; `Environment/SkyEvening.exr` = ambientCG EveningSkyHDRI017A 2K) | ambientCG, via zuujis-cc0 GitHub mirror (`ambientcg-hdris-3`, `ambientcg-hdris-5`; EXR read via `gh api .../contents` raw) | ambientCG | **CC0 1.0** | Per-map `Skybox/Panoramic` + `ambientMode = Skybox`; Day for daylight maps, Evening for night-neon maps; `_Exposure` 1.0 (0.35 on night maps). Fog unchanged. Horizons contain sand/field tones (accepted trade-off) |
| **Road decals** (`Decals/Decal_AsphaltPatch.png` + `_Normal.png` = ambientCG AsphaltDamage001 1K; `Decals/Decal_Mark{Box,Arrow,Hatch}.png` = crops of ambientCG RoadLines019A stencil 1K) | ambientCG, via zuujis-cc0 GitHub mirror (`ambientcg-decals`, `ambientcg-decals-2`) | ambientCG | **CC0 1.0** | Cosmetic road-surface quads scattered by `TrackBuilder.BuildRoadDecals` (18 asphalt repair patches + normal map, 2 box-junction crosshatches, 6 lane-use arrows, 8 shoulder hatches); transparent URP/Lit, alpha blend, no depth write, 4 cm above road; normal green channel flipped DX→Unity |
| Barriers, gantries, tunnel ribs, props (neon signs, lamps, billboards, city blocks, warehouses, containers, pines, snow pines, palms, cliff rocks, dune mounds, spectator stands) | `TrackBuilder` composed primitives + generated materials | Apex Interactive | Project-original | Tokyo Neon fully dressed; other maps share the kit |
| Neon slogan palette | `TrackCatalog` data | Apex Interactive | Project-original | No existing trademark reuse |
| Track splines (8 layouts) | `TrackCatalog` control points | Apex Interactive | Project-original | Unique per map |

## 3. Audio

| Asset | Source | Creator | Licence | Intended use |
|---|---|---|---|---|
| 19 engine loops (i4-turbo … concept incl. electric) | `tools/audio/gen_audio.py` additive synthesis | Apex Interactive | Project-original (synthesized) | Engine audio; RPM pitch-tracking |
| SFX: nitro burst, tyre screech loop, wind, rain, collision thud, countdown beep/go, victory & defeat stings, UI click, upgrade buy | `tools/audio/gen_audio.py` | Apex Interactive | Project-original (synthesized) | Game feedback |
| Music: `menu_theme.wav`, `race_theme.wav` | `tools/audio/gen_audio.py` | Apex Interactive | Project-original (synthesized) | Menu & race music |
| Music soundtrack: `Menu/shenzhen_nightlife.mp3`, `Menu/apex.mp3`, `Race/cornfield_chase.mp3`, `Race/city_run.mp3`, `Race/rush.mp3`, `Race/circuit.mp3`, `Race/driving_concern.mp3` | FreePD (Kevin MacLeod, incompetech.com) via the CC0-1.0 Music corpus mirror (SoundSafari/CC0-1.0-Music on GitHub) | Kevin MacLeod | **CC0 1.0** | Menu/race soundtrack, random per session/race |

**Licensing notes on synthesized content:** every sample is computed from oscillators, harmonic series and filtered noise inside `gen_audio.py`. No recordings, samples, loops or compositions were imported. No attribution obligations. No melodies from existing works.

## 4. UI / fonts

| Asset | Source | Licence |
|---|---|---|
| All screens, icons, layout | Code-built UGUI (`Assets/APEX/Scripts/UI/`) | Project-original |
| Font | Unity built-in `LegacyRuntime` / system fonts | Unity engine asset |
| Sprites/icons | None — typography and primitives only | N/A |
| Key art + 8 cinematic map plates | AI-generated in-house | Project-original |

## 5. Engine & packages

| Dependency | Version | Licence | Commercial use | Notes |
|---|---|---|---|---|
| Unity Editor | 6000.3.30f1 | Unity Companion Licence / EULA | Yes (royalty-free under seat) | CI uses game-ci |
| Universal RP | 17.3.0 | Unity Companion Licence | Yes | Pinned in manifest |
| Addressables | 2.9.1 | Unity Companion Licence | Yes | Declared; content split planned |
| Input System | 1.20.2 | Unity Companion Licence | Yes | Pinned |
| Cinemachine | 3.1.7 | Unity Companion Licence | Yes | Declared; reserved for cinematics |
| ugui | 2.0.0 | Unity Companion Licence | Yes | Pinned |
| Test Framework | 1.4.5 | Unity Companion Licence | Yes | EditMode tests |

## 6. Deliberately excluded (researched, not used)

| Candidate | Reason |
|---|---|
| Mint CC0 car GLBs (mint.gg) | Verified CC0 and commercially usable; URLs kept in `docs/FREE_HIGH_REALISM_ASSETS.md` for user-side fetch. Kept out so far because repo size and because the six zuujis CC0 cars + CarConcept already fill the roster; remains the photoreal upgrade path |
| Kenney Car Kit (CC0) | Host blocked (kenney.nl not in sandbox allowlist) |
| vecarz / Idle-Car-Empire models (CC-BY-NC-SA / mixed) | NC-SA terms restrict commercial use; rejected |
| Sketchfab scraping | Licence soup; rejected without per-model verification |
| `librecorsa/lc-gt3` | AGPL-3.0, copyleft against a shipped game |
| `ferrari_458_italia.glb` (Three.js sample) | Unverifiable licence + Ferrari trademark |
| `ahnuchen/auto-atlas` (BMW M3 E30, Tesla Model 3, Chery Arrizo) | Real marques + unverifiable provenance |
| `ambientcg-models` mirror (569 MB, CC0) | Candidate for world dressing; not integrated yet (size; selective picking required) |
| "Unity racing starter kits" on GitHub | Licence ambiguity; rejected — physics and architecture written from scratch |
| GitHub Release-asset zips (e.g. carRent v2.0.0) | No assets attached; release CDN unreachable from sandbox anyway |
| BabylonJS ClearCoatShaderBall *model* | Texture set only is used; model itself is a test shader ball |

## 7. Verification log

- 2027-01-01 — No third-party meshes in repository at that time; road/carbon/CarConcept added later (see below).
- 2027-01-02 — CI gates green (`tools/ci/*`); build #23 shipped CarConcept; build #26 shipped road PBR + carbon fibre.
- 2027-01-02 — 6 CC0 zuujis cars + 2 ambientCG CC0 HDRI EXRs + ambientCG CC0 road decals integrated. Licences re-verified per asset: all CC0 1.0; no trademarks; brand-free. `ambientcg-models`, `ambientcg-terrains`, `polyhaven-models-nature-4` (pine_tree_01, ~1 GB of 1K-bin photogrammetry — not game-ready), Kenney kits (low-poly style, against brief) — all rejected.
- Future: any external asset must be added to this table **before** merge, with URL, licence review date, and attribution string.
