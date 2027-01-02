# CREDITS — APEX: WORLD TOUR

## Third-party assets

**APEX Concept One — "Car Concept"**
- Author: Eric Chadwick / Darmstadt Graphics Group GmbH © 2024
- License: **Creative Commons Attribution 4.0 International (CC BY 4.0)**
- Source: KhronosGroup/glTF-Sample-Assets, `Models/CarConcept`
- Original model: public-domain "Free Concept Car 004" by Unity Fan (Sketchfab)
- Modifications by Apex Interactive: converted glTF → OBJ (custom pipeline),
  triangle-winding normalisation, original APEX badge texture replaced the
  Khronos plate texture, materials remapped to URP/Lit with tuned PBR factors.
- This attribution also appears in-game (SETTINGS → CREDITS).

**Road surface ("RoadAsphalt*") — ambientCG Asphalt033**
- Author: ambientCG (asphalt photos + PBR maps)
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: ambientcg.com/a/Asphalt033 (via the zuujis-cc0 GitHub mirror; now the **2K-JPG** set)
- Modifications by Apex Interactive: 2K photoscanned Color + NormalGL rebuilt
  (`tools/assets/make_road_albedo.py`): composited worn lane markings (solid white edge lines,
  dashed double-yellow centre, wheel-track wear) into the albedo with a noise-erosion mask;
  UnsharpMask to keep aggregate sparkle; normal map (OpenGL) stored linear as PNG and imported
  as a Unity Normal map in the CI build (FixTextureImports).

**Carbon fibre ("Textures/CarbonFiber/*") — BabylonJS Assets "ClearCoatShaderBall"**
- Author: BabylonJS / Khronos Group community (Substance-generated PBR maps)
- License: **Creative Commons Attribution 4.0 International (CC BY 4.0)**
- Source: BabylonJS/Assets, `meshes/ClearCoatShaderBall/`
- Used for: procedural vehicle splitters, wings, diffusers (subtle 2x2 twill weave).
- Modification: none; linear-encoded BC5/DXT5n normal via Normal-map importer.

**6 racing cars ("Models/ImportedCars/*") — zuujis CC0 racing pack**
- Author: Zuujis (original 3D racing cars)
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: github.com/zuujis-cc0/free-game-assets-cars (`models/<name>/<name>.glb`, `car.json`)
- Cars imported: Bluehour S (Hypercar), Longnote GT (Supercar), Broadside Muscle (TunedPerformance),
  Windshift RS (TrackWeapon), Quickstep Coupe (StreetSport), Skipjack Hatch (StreetSport)
- Modifications by Apex Interactive: glTF → OBJ (`tools/assets/glb2obj.py`, node transforms baked,
  +Y up / +Z forward preserved, vertices grounded to y=0), materials renamed per sub-mesh
  (paint/glass/chrome/rim/tyre/interior/headlight/taillight/signal/trim) and remapped to URP/Lit at
  runtime by `ApexMeshFactory.ApplyImportedMaterials`; paint tinted per vehicle definition.
- All six are fictional, brand-free designs; no manufacturer badges or trade dress.
- In-game credits: SETTINGS → CREDITS.

**2 HDRI skyboxes ("Environment/SkyDay.exr", "Environment/SkyEvening.exr") — ambientCG HDRIs**
- Author: ambientCG (DaySkyHDRI026A 2K, EveningSkyHDRI017A 2K)
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: github.com/zuujis-cc0/ambientcg-hdris-3 / -5 (2K EXR)
- Used for: per-map skybox (`Skybox/Panoramic`) with `RenderSettings.ambientMode = Skybox`;
  day sky for daylight maps (Italian Coast, Alpine Pass, Miami Coast, Dubai Desert, Hyperloop Grand),
  evening sky for night maps (Tokyo Neon, London Night, Industrial Night). Exposure 0.35 on night maps.

**Road decals ("Decals/*") — ambientCG AsphaltDamage001 + RoadLines019A, CC0**
- Author: ambientCG
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: github.com/zuujis-cc0/ambientcg-decals / -decals-2 (1K-JPG sets)
- Used for: worn asphalt repair-patch decals + faded yellow road markings
  (box-junction crosshatch, lane-use arrow, shoulder hatch) scattered on the road ribbon.
- Modifications by Apex Interactive: alpha-composited colour × opacity; RoadLines019A stencil
  sheet cropped into individual markings; normal map green channel flipped DX → Unity
  (OpenGL) convention and stored linear (Normal-map importer in CI build); transparent, no depth write.

**Ground PBR ("Textures/Ground/*") — Poly Haven (sand_01, snow_field_aerial, withered_grass,
sparse_grass, terrain_red_01, stadium_limestone_gravel_floor)**
- Authors: Poly Haven (photogrammetric PBR materials)
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: github.com/zuujis-cc0/polyhaven-textures-ground-and-terrain-5 (now the **2K** diff+nor_gl sets)
- Used for: the 8 map ground planes — sand (Dubai), snow (Alpine), dry grass (Miami),
  sparse grass (Italian Coast), red dirt (Industrial Night), limestone gravel (Hyperloop Grand);
  Tokyo/London keep the dark urban flat ground. Normal maps (OpenGL) stored linear, imported as Unity
  Normal maps in the CI build. 64× repeat tiling.

**Soundtrack ("Audio/Music/Menu/*, Audio/Music/Race/*") — Kevin MacLeod via FreePD, CC0**
- Composer: Kevin MacLeod (incompetech.com) — all seven tracks composed by him
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: freepd.com archive via the CC0-1.0 Music corpus on GitHub
  (github.com/SoundSafari/CC0-1.0-Music, `freepd.com/`); repo LICENSE is CC0-1.0
- Tracks: Shenzhen Nightlife (menu), Apex (menu), Cornfield Chase, City Run, Rush, Circuit,
  Driving Concern (race). Played via `ApexAudio.MenuTracks()` / `RaceTracks()` with a random
  pick per menu session / race; falls back to the original synthesized themes.
- Modifications: none (MP3 as-is); rename to lowercase asset paths.

**Spectral GT RS ("Models/ImportedCars/spectral_gt_rs/") — procedural Blender sports car, CC0**
- Author: JaronKBragg7337 (game-oriented export of their CC0 Spectral GT RS asset)
- License: **CC0 1.0 Universal** — see repo LICENSE; no attribution required, listed here anyway
- Source: github.com/JaronKBragg7337/spectral-gt-rs (`spectral_gt_rs_game_ready.glb`, 4.7 MB,
  152k triangles, 23 named materials, authored in metres, +X forward)
- Modifications by Apex Interactive: GLB→OBJ via `tools/assets/glb2obj.py`; OBJ root-transform
  double-application bug fixed first (`glb2obj.py` / `gltf2objtex.py` now start at identity) —
  this also re-baked 6 of the 11 track props to correct bounds. +X forward baked to +Z forward,
  vertices grounded to y=0; materials remapped to URP/Lit at runtime
  (`ApexMeshFactory.ApplyImportedMaterials`, spectral-specific buckets: clearcoat→paint tinted
  to deep midnight blue, glass→smoked, cockpit display→ice-blue emissive, chrome/aluminium→bright,
  carbon→dark weave, badge gold→metallic gold, lamps/indicators→emissive); fictional marque,
  brand-free by construction (no badges/real marques).

**Track props ("Models/Props/*") — Poly Haven 1K photogrammetry models, CC0**
- Authors: Poly Haven
- License: **CC0 1.0 Universal (public domain)** — no attribution required, listed here anyway
- Source: github.com/zuujis-cc0/polyhaven-models-industrial-and-infrastructure
  and github.com/zuujis-cc0/polyhaven-models-vehicles-and-transport / -architecture (1K sets)
- Models used: concrete_road_barrier, concrete_road_barrier_02, covered_car, fire_hydrant,
  old_tyre, portable_generator, power_box_01, rollershutter_door, rusted_wheel_rim_01,
  utility_box_01, water_manhole_cover
- Modifications by Apex Interactive: glTF → OBJ conversion in-repo (`tools/assets/gltf2objtex.py`);
  node world transforms baked, vertices grounded to y=0; metallic-gloss map derived from glTF ARM
  packing (metallic=R, smoothness=255−G) stored linear and imported by `Tools/APEX/6 FixTextureImports`;
  1K normal maps imported as Unity Normal maps; materials remapped to URP/Lit at runtime by
  `ApexPropFactory`; placed on-track by `TrackBuilder.BuildImportedProps` (per map) with y = road surface.
- Triangles on the road are real scan data, not lookalikes; placements are decorative (no colliders).
- Re-baked with the corrected scene-root transform (doubled-root-rotation bug, fixed 2027-01-02):
  covered_car, fire_hydrant, portable_generator, power_box_01, rollershutter_door now have correct
  bounds and orientation (e.g. rollershutter_door 3.08 m wide, was 5.08 m with a doubled yaw).
- Rejected as unusable after inspection: `modular_urban_apartments_facade` and `modular_factory_facade`
  (prefab parts catalogs, ~190 nodes each — not coherent buildings); `modular_fire_escape` converted
  but not placed (needs a building wall to attach to).

## Original works

- All vehicle models except the above (generated procedurally by `ApexMeshFactory`)
- All track geometry and remaining props (generated procedurally by `TrackBuilder`)
- All audio: engine loops, SFX, music (generated in-repo by `tools/audio/gen_audio.py`)
- Key art (`Assets/APEX/Resources/Art/menu_keyart.png`, `Resources/Art/maps/*.png`)
  (AI-generated in-house, no third-party IP; stylisation, not depiction of any production vehicle or licensed design)
- Fonts: system fonts; UI: original
