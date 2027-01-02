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
- Source: ambientcg.com/a/Asphalt033 (via the zuujis-cc0 GitHub mirror, used directly from codeload tarball)
- Modifications by Apex Interactive: 1024px downsize, composited worn lane
  markings (solid edge lines, dashed double-yellow centre, wheel-track wear) into the
  albedo; normal map pre-encoded for Unity's default sRGB import.

**Carbon fibre ("Textures/CarbonFiber/*") — BabylonJS Assets "ClearCoatShaderBall"**
- Author: BabylonJS / Khronos Group community (Substance-generated PBR maps)
- License: **Creative Commons Attribution 4.0 International (CC BY 4.0)**
- Source: BabylonJS/Assets, `meshes/ClearCoatShaderBall/`
- Used for: procedural vehicle splitters, wings, diffusers (subtle 2x2 twill weave).
- Modification: normal map pre-encoded for Unity's default sRGB import.

## Original works

- All vehicle models except the above (generated procedurally by `ApexMeshFactory`)
- All track geometry, textures and props (generated procedurally by `TrackBuilder`)
- All audio: engine loops, SFX, music (generated in-repo by `tools/audio/gen_audio.py`)
- Key art (`Assets/APEX/Resources/Art/menu_keyart.png`, `Resources/Art/maps/*.png`)
  (AI-generated in-house, no third-party IP; stylisation, not depiction of any production vehicle or licensed design)
- Fonts: system fonts; UI: original
