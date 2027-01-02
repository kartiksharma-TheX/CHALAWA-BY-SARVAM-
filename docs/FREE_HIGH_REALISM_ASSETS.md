# Free high-realism assets — honest sourcing guide

What the game ships **today** vs what only **you** can fetch. Everything listed is
legally reusable in this game (CC0 / CC-BY / public domain). No real-marque car
names, badges or manufacturer trademarks anywhere in APEX.

## Already integrated (this build)

| Asset | Licence | Source |
|---|---|---|
| APEX Concept One (213k-tri concept car) | CC-BY 4.0 | Khronos glTF-Sample-Assets `CarConcept` |
| 6 CC0 racing cars (Bluehour S, Longnote GT, Broadside Muscle, Windshift RS, Quickstep Coupe, Skipjack Hatch) | CC0 1.0 | github.com/zuujis-cc0/free-game-assets-cars |
| 2 HDRI skyboxes (SkyDay = DaySkyHDRI026A 2K, SkyEvening = EveningSkyHDRI017A 2K) | CC0 1.0 | ambientCG via zuujis-cc0 GitHub mirror (ambientcg-hdris-3 / -5) |
| Road decals — repair patches + faded yellow box-junction / lane-arrow / shoulder-hatch (`Decals/*`) | CC0 1.0 | ambientCG via zuujis-cc0 GitHub mirror (ambientcg-decals / -decals-2) |
| 6 ground PBR materials for the map planes (`Textures/Ground/*_Diff/Normal`, 1K) | CC0 1.0 | Poly Haven via zuujis-cc0 GitHub mirror (polyhaven-textures-ground-and-terrain-5) |
| Road surface PBR (Asphalt033, 2K→1K) | CC0 | ambientCG / zuujis-cc0 GitHub mirror |
| Carbon fibre weave (splitters/wings) | CC-BY 4.0 | BabylonJS/Assets |
| 8 cinematic map plates + key art | AI-generated in-house | original |

### What the 6 CC0 cars add in-game
- 6 playable cars registered in `VehicleCatalog` (38 total), all brand-free fictional designs.
- Imported as OBJ (`tools/assets/glb2obj.py`, transforms baked, grounded to y=0), materials
  rebuilt to URP/Lit at runtime by `ApexMeshFactory.ApplyImportedMaterials` (paint tinted from
  `body.paint`; glass/chrome/rim/tyre/headlights wired with real PBR values + HDR emission).
- Tuned paint/rim tinting works on them too (`ApplyTint` matches both renderer and material names).
- Licence: CC0 — no attribution needed; listed in `CREDITS.md` + in-game credits anyway.
- Honest note: these are stylised-but-proper 3D models (~22–24k tris, metal/rough PBR), **not
  photoscanned**. The Mint pack below remains the photoreal route for bigger visual upgrades.

### Road decals in-game
- `TrackBuilder.BuildRoadDecals` scatters ~34 cosmetic quads per track (18 asphalt repair
  patches with normal map, 2 box-junction crosshatches, 6 lane-use arrows, 8 shoulder hatches).
- Transparent URP/Lit materials (alpha blend, no depth write), 4 cm above the road surface,
  aligned to the spline direction for markings (random rotation for patches).
- Source sets: `ambientcg-decals` AsphaltDamage001 (1K), `ambientcg-decals-2` RoadLines019A
  stencil sheet — cropped in-repo into Arrow / Box / Hatch sub-decals (see `Decals/*.png`).
- Honest note: LaneCar bicycle stencil (RoadLines017) was dropped — out of place on a race circuit.

### Ground PBR in-game
- `TrackBuilder.BuildGround` (via `GroundTextureFor`): sand (Dubai), snow (Alpine),
  dry grass (Miami), sparse grass (Italian Coast), red dirt (Industrial Night),
  limestone gravel (Hyperloop Grand). Tokyo / London keep the dark urban flat ground.
- Poly Haven 1K `diff` + OpenGL normal maps stored linear; imported as Unity Normal
  maps by `FixTextureImports` (Tools/APEX/6, runs in CI build). 64× repeat tiling,
  900 m ground plane, smoothness 0.06.

### HDRI skyboxes in-game
- Per-map `Skybox/Panoramic` with `_Exposure` 1.0 (0.35 on night maps), `RenderSettings.ambientMode = Skybox`.
- Day sky: Italian Coast, Alpine Pass, Miami Coast, Dubai Desert, Hyperloop Grand (default).
- Evening sky: Tokyo Neon, London Night, Industrial Night.
- Fog untouched; note both horizons contain sand/field tones (chosen to blend with desert/coast/field maps).

## Why you can't have "just download it from GitHub" for photoreal supercars

- My sandbox reaches only `github.com`, `codeload.github.com`, `api.github.com`,
  `registry.npmjs.org`, `pypi.org`, `files.pythonhosted.org`. **cdn.mint.gg,
  Sketchfab, Fab, Poly Haven, ambientCG.com and GitHub release assets are all
  blocked** (SSL dropped). Only car meshes committed straight into a git repo are
  fetchable by me — and essentially the only legally-clean, high-quality committed
  car on GitHub is the Khronos CarConcept (already in the game).
- "Real" supercar GLBs on GitHub are overwhelmingly license-unknown re-uploads
  (NOASSERTION) or trademark-covered (Ferrari/Lamborghini/McLaren bodies). Not
  used. API/License checks were run on every candidate; rejects are documented in
  BUILD_REPORT.md.
- New find (this build): the **zuujis-cc0 GitHub org** mirrors CC0 assets asplain git
  files — fetchable via `gh api .../contents/<path>` with
  `Accept: application/vnd.github.raw` (raw.githubusercontent.com is blocked).
  Its `free-game-assets-cars` pack ships six fully original, fictional, brand-free
  racing cars under **CC0 1.0** — all six are now wired in. It also mirrors
  **ambientCG HDRIs** (`ambientcg-hdris-3/-5`, CC0 — in use as skyboxes) and
  **ambientCG decals** (`ambientcg-decals` / `ambientcg-decals-2`, CC0 — in use as
  road decals). `ambientcg-models` (569 MB, CC0) was inspected and **rejected**: it is
  entirely food props (apples, breads, cakes, a tree stump). Also rejected after
  inspection: `ambientcg-terrains` (heightfield splat maps, not tiled tiling PBR —
  wrong shape for flat ground planes), `polyhaven-models-nature-4` pine_tree_01
  (~1 GB of 1K-bin photogrammetry geometry — not game-ready, no in-sandbox
  decimator), Kenney kits (`opengameart-kenney-3d-art`: car-kit / racing-kit /
  city-kit-* — all stylised low-poly, against the high-realism brief),
  `polyhaven-models-weapons` / `tools-and-equipment` (no racing use).
  Sprite-only packs (`free-game-assets-props/nature/effects`) are 2D — not used in a
  3D Android racer.
- Sandbox egress recap (2027-01-02): `gh api` works; raw.githubusercontent.com, mint.gg CDN,
  polyhaven, ambientcg.com, jsdelivr are all blocked (http=000).

## The realistic path: Mint CC0 cars (~1.5–2.7 MB each)

[Mint free-3d-models](https://mint.gg/free-3d-models/category/cars) — **CC0 1.0**,
commercial use, no attribution, no account. 543 "realistic" car GLBs, single mesh,
3 embedded textures, brand-free designs. My sandbox cannot download them, but the
catalog gives direct CDN links. Recommended starter set (all ~19k tris, CC0):

| # | Model | Tris | MB | Direct link (GLB) |
|---|-------|------|----|-------------------|
| 1 | 1990s Supercar | 19,984 | 1.8 | `https://cdn.mint.gg/owned-artifacts/ccf62d51ba387661730e1a3e973722a0258295c9f859d4754fec6b9f4bd6a578` |
| 2 | Gullwing Door Supercar | 19,706 | 2.0 | `https://cdn.mint.gg/owned-artifacts/8149ad1f2c7e6259b34137c5a12efcaeeb804e95ae3bbe94d52c3c0a314d6aad` |
| 3 | JDM Tuner Sports Car | 19,656 | 1.9 | `https://cdn.mint.gg/owned-artifacts/925ca97df63c57783b5a6fa5c456f2c91a097e42342f5af345553e3425cda555` |
| 4 | Grand Tourer Coupe | 19,884 | 1.9 | `https://cdn.mint.gg/owned-artifacts/e9a7bbbfefc0a98ef9f9304bcc90577fbf7443fe9644c52e947c2eeda12e9f25` |
| 5 | 1960s Italian Sports Car | 19,864 | 1.7 | `https://cdn.mint.gg/owned-artifacts/1c5301c6aceb64b6434930addc288166b9b4fa984505b1e8ab669f23a0f427b6` |
| 6 | White Sports Car | 19,986 | 1.7 | `https://cdn.mint.gg/owned-artifacts/acc954efb46bff72fba0f3f1135e5a658b6bce6c5882ff1c2259c78f5ab1bfe4` |
| 7 | Orange Sports Car | 19,682 | 1.5 | `https://cdn.mint.gg/owned-artifacts/e8cd89d0a93067138ea1375a92d947c164cef4dbb4e5ca9e5a48c90b7568bdc6` |
| 8 | 1980s Wedge Sports Car | 19,976 | 1.8 | `https://cdn.mint.gg/owned-artifacts/f0ab800cdf830ed8b9468fac49af78a51de80b274ce2a19d1d143b3223806794` |
| 9 | Modern Muscle Car | 19,644 | 1.8 | `https://cdn.mint.gg/owned-artifacts/dd36fbf555e89d61484236d00643b3b5fb1b617a2944090ef9a8a751a2e70294` |
| 10 | Drag Racing Muscle Car | 19,956 | 2.3 | `https://cdn.mint.gg/owned-artifacts/63e3728e1ed8a06904fe111832a63cb8ed1b875874a087b5fb8c794310598aaa` |
| 11 | Electric Coupe | 19,790 | 1.7 | `https://cdn.mint.gg/owned-artifacts/bb7680502f4f7038a117668dccfab0bbd9a2a1aef3dec574819c0e3538050839` |
| 12 | Burgundy Coupe Car | 19,850 | 1.7 | `https://cdn.mint.gg/owned-artifacts/8dc27bb8fbaba7427136ce738f47eb11ab85cf64df5716762564bb9b63eac914` |
| 13 | Vintage Grand Prix Race Car | 19,712 | 2.0 | `https://cdn.mint.gg/owned-artifacts/23f65711d78bff6a599f3f0383c97eafd3eab5d0e9a55b760922432c739cc281` |
| 14 | White Compact Coupe | 19,978 | 1.9 | `https://cdn.mint.gg/owned-artifacts/e72e8fd13e5c4ce2bd479f96b5e5c1e3d3428582ae02210429dafd17267bc854` |

### How to hand them over

1. Download the 14 GLBs (browser click or `curl -L -O <url>`), rename to the slug
   (`1990s-supercar.glb` etc. — the slug is in the model's mint.gg page URL).
2. Drop them in `Assets/APEX/Resources/IncomingModels/` (create it) and commit,
   **or** just tell me and attach them in chat.
3. Ask me to wire them. I will: GLB → OBJ+MTL via an in-repo Python converter
   (same pipeline as CarConcept), remap UVs/materials, register each car in
   `VehicleCatalog` with original APEX brand lore (no real marques), run the CI
   build, and ship a new APK (~+30 MB).

## Bigger budget packs (if you want the full ~500 MB experience)

- **Unity Asset Store** (paid, ~USD 20–80): modern supercar/road packs with 4K PBR.
  Buy → drop the FBX/OBJ into the repo → I wire them like CarConcept.
- **Sketchfab CC0 filter** (filter search by "Downloadable + CC0"): many
  photoscanned vehicles; download requires your clicks (blocked here).
- **ambientCG** (CC0, 4K/8K): materials for every surface of the world — roads,
  concrete, gravel, painted metal, signs. The biggest and cleanest way to bulk the
  "photoreal" budget legally; needs you to pick and drop folders.
- Honest expectation setting: free CC0 realistic supercar *meshes* are ~19k tris
  and ~2 MB each. Realism at Asphalt level = materials + lighting + post. That is
  mostly engineering (already in flight) plus art direction, not just file size.

## Rejected (do not re-add)

- `librecorsa/lc-gt3` — AGPL-3.0, copyleft against a shipped game.
- `ferrari_458_italia.glb` (Three.js example, Sketchfab) — unverifiable licence + Ferrari trademark.
- `ahnuchen/auto-atlas` models (BMW M3 E30, Tesla Model 3, Chery Arrizo) — real
  marques + unverifiable provenance/licence.
- Mint **release-asset zips** on GitHub (e.g. carRent v2.0.0) — no assets attached; the CDN is unreachable from here anyway.
- BabylonJS ClearCoatShaderBall *model* — texture set only is used; model itself is a test shader ball.
