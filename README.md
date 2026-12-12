# CHHALAWA: Barf Ke Neeche — Part 1

**Phase 1 (Foundation) scaffold.** Unity 6000.3.30f1 + URP 17.3.0.
Generated from GDD v7.0, Section 22 and Appendix E.

## What this is

Real, compile-ready C# and project files for Phase 1. No art, no story content, no horror.
The five verbs that must work before anything else is built: **walk, interact, save, quit, reload.**

## What this is NOT

- **Not run.** No Unity editor exists in the environment that generated this, so nothing here has
  been compiled, tested or profiled. Treat the first `unity -batchmode` run as the real test.
- No URP asset, no scenes, no prefabs, no textures. Those are created in the editor (steps below).

## Setup (30 minutes, once)

1. Unity Hub → **New project → Universal 3D** → name it `CHHALAWA`, Unity **6000.3.30f1**.
2. Close Unity. Copy `Assets/`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`
   into the project root, overwriting.
3. Reopen Unity. Let it resolve packages (Input System, Addressables, Test Framework).
4. When prompted about the new Input System backend, choose **Yes** (restart).
5. Create `Assets/_Project/Settings/URP/ChhalawaURP.asset` (Create → Rendering → URP Asset).
   Set: HDR on, MSAA 2x, shadow distance 40 m, soft shadows, one additional light.
   Assign it in Project Settings → Graphics and Quality.
6. Create `Assets/_Project/Scenes/Bootstrap/Bootstrap.unity` with a GameObject named
   `GameBootstrap` and attach `GameBootstrap.cs`.
7. Window → General → Test Runner → EditMode → **Run All**. All tests must be green (G1/G2).

## Assemblies

| Assembly | Depends on | Job |
|---|---|---|
| Chhalawa.Core | — | boot, services, settings, warmth |
| Chhalawa.Save | Core | versioned atomic saves, export/import |
| Chhalawa.Platform | Core, Save | locale detect, voice pack download, device tier |
| Chhalawa.Narrative | Core | dialogue lines, subtitle tracks |
| Chhalawa.UI | Core, Narrative | subtitle view |
| Chhalawa.Player | Core | first-person controller |
| Chhalawa.Interaction | Core | interactable contract, probe, doors |
| Chhalawa.Audio | Core | audio bus routing |
| Chhalawa.World | Core | zone streaming |
| Chhalawa.AI | Core | tension director scorer |
| Chhalawa.EditorTools | all | build validation, CI entry |

`Chhalawa.EditorTools` is the only assembly allowed to reference `UnityEditor`.

## Language

English voice + English subtitles ship in the base. Hindi voice is an optional 37 MB pack,
downloaded from Settings. First launch auto-detects the device locale offline.
`VoicePackManager` is the **only** component permitted to open a network socket.

---

## Phase 2 — vertical slice scaffolding (added)

Two things now exist on top of Phase 1:

**Runtime**
- `ReplaySession` — the Replay Test as pure logic: 3 questions, 1.2 s answer, 4 s silence, withdraw at 3
  unanswered, 4 warmth per wrong question. Unit-tested without a scene.
- `ReplayTest` — scene wrapper: plays the replay clip, applies the warmth penalty, fires events.
- `EntityVoiceLibrary` — ScriptableObject of everything the entity has heard in a place (Law 1).
- `DialogueRunner` — plays a sequence on the voice bus, feeds the subtitle view, ducks music per line.
- `DialogueDatabase` — a named sequence of lines (one conversation, one broadcast, one memory echo).

**Editor**
- `CHHALAWA/Build Phase 2 Scaffolding` builds, from code:
  - `Prefabs/Player.prefab` — CharacterController, camera, probe, warmth, audio, controller wired
  - `Prefabs/SubtitleCanvas.prefab` — canvas, scaler, panel, label, SubtitleView wired
  - `Prefabs/ReplayDoor.prefab` — hinge, leaf, DoorInteractable, ReplayTest, audio source
  - `Scenes/Bootstrap/Bootstrap.unity` — GameBootstrap, systems, player, canvas, light
  - `Scenes/Ch01/Ch01_VerticalSlice.unity` — graybox bus, roadblock, dhaba, forest gate, mansion
    facade, replay door, player, fog — all labelled by zone id
  - Both scenes added to Build Settings

### Run order

1. Open the project in Unity 6000.3.30f1, let packages resolve.
2. `CHHALAWA → Build Phase 2 Scaffolding`.
3. Open `Assets/_Project/Scenes/Bootstrap/Bootstrap.unity`, press Play.
4. Test Runner → EditMode → Run All (save, locale, subtitle wrap, replay session).

### Still not built (deliberately)

No art, no audio assets, no animations, no nav mesh, no Chhalawa AI movement, no Replay Test UI
panel. The graybox exists so movement, interaction, subtitles and the save loop can be proven on a
device before a single texture is authored. That is the G2 gate.

**Nothing in this repository has been compiled or run.** No Unity editor exists in the environment
that generated it. The first batch-mode build is the real test.

---

## Phase 3 — Chapter 1 content, art kit, foley (added)

### Runtime
- `BusDoorInteractable`, `RoadblockInteractable`, `ChaiStationInteractable`, `RadioPickupInteractable`,
  `ForestGateInteractable` — the five Chapter 1 beats, all behind the one `IInteractable` contract.
- `InteractionPromptView` — prompt text plus the touch button, never colour-only.
- `EntityStalker` — five-state NavMesh stalker: 1.4 m/s walk, 4.2 m/s charge with a 0.6 s tell,
  hard 6-second cap on open chase.
- `ChapterFlags` — every evidence, side-investigation and ending string, defined once.
- `DialogueRunner.PlayById` — interactions reference sequences by id, never by scene reference.

### Art (procedural, editor)
- `ProceduralMeshKit` — Kath-Kuni wall (912 verts), slate tile, deodar tree LOD0 (2,512 tris) and
  LOD1 (700), snow bank, hand-hewn beam. Deterministic seeds, tangents and UVs in real metres.
- `SnowDeformation.shader` — URP heightmap displacement, wind normals, footprint strength.
- `VertexWind.shader` — two-sided vegetation sway driven by vertex-colour wind weight.
- `MaterialFactory` — six URP materials including a generated default snow height map.

### Audio (synthesised, no samples)
- `tools/audio/gen_foley.py` — 19 WAVs, 48 kHz mono, deterministic, byte-identical on rerun.
  24.6 seconds of audio generated in 0.48 s.
- The WAVs are already generated into `Assets/_Project/Audio/` in this zip.
- `AudioImportSettings` — one menu item applies force-to-mono, Vorbis quality, and streaming rules.

### Chapter 1 assembly
- `CHHALAWA/Build Chapter 1 Content` wires the graybox: bus door, roadblock, chai station, radio
  pickup, forest gate with an armed Replay Test, and creates `SEQ_Ch01_BhimWarning` plus
  `EVL_Ch01_ForestGate`.

### Full menu order

1. `CHHALAWA → Generate Art Meshes`
2. `CHHALAWA → Generate Materials`
3. `CHHALAWA → Build Phase 2 Scaffolding`
4. `CHHALAWA → Build Chapter 1 Content`
5. `CHHALAWA → Apply Audio Import Settings`
6. `CHHALAWA → Validate Project`
7. Open `Scenes/Bootstrap/Bootstrap.unity`, press Play.

### Honest status

Nothing here has been compiled by Unity. The Python foley tool was run and its output verified.
Every C# and HLSL file is complete with no placeholders, but the first batch-mode build is the
real test. Voice clips are intentionally absent: the three Chapter 1 lines exist as text in all
three subtitle tracks, and `BuildValidation` will flag the missing audio until it is recorded.

---

## Phase 4 — voiceover, dialogue script, importer (added)

### Voiceover: 36 clips, real audio, generated offline
- `tools/voice/gen_vo.py` — Piper (MIT) neural TTS, run locally, no cloud service, no scraped audio.
- 18 lines x 2 languages = 36 clips, 48 kHz mono, trimmed, peak-normalised to -3 dBFS, 71.7 s total.
- Hindi uses `hi_IN-pratham-medium` (male) and `hi_IN-priyamvada-medium` (female), English uses
  `en_US-lessac-medium`. Voice is picked by the speaker's gender column in the script.
- These are **placeholders**, not final casting. `tools/voice/README.md` explains replacement:
  record, drop the file in with the same name, run the importer, done.

### Dialogue script
- `Assets/_Project/Content/Dialogue/script_part1.csv` — 18 lines, Chapter 1 and Chapter 2,
  with Hindi in Devanagari, Hinglish in Roman, and English, plus speaker and gender.

### Importer
- `CHHALAWA/Import Dialogue Script` builds every `DialogueLine` asset from the CSV, binds
  `_hi` and `_en` clips by filename, and sets `EndOffset` from the real clip length so subtitles
  and lip-sync are timed from the audio, never from a guess.

### Menu order (updated)

1. `CHHALAWA → Generate Art Meshes`
2. `CHHALAWA → Generate Materials`
3. `CHHALAWA → Build Phase 2 Scaffolding`
4. `CHHALAWA → Import Dialogue Script`
5. `CHHALAWA → Build Chapter 1 Content`
6. `CHHALAWA → Apply Audio Import Settings`
7. `CHHALAWA → Validate Project`
8. Open `Scenes/Bootstrap/Bootstrap.unity`, press Play.

---

## Batch 2 — Chapters 3 to 5, evidence, save UI

**Chapter 3**
- `PolaroidCamera` + `ResidueMarker` — eight shots, 20 s development, 45 s of revealed 2021 residue.
- `SandookLock` — one lock, three modes: digits, word, ordered placement. Records evidence on open.
- `MemoryEcho` — plays a 2021 sequence and triggers the time shift behind the player.
- `TantrikEncounter` — Baba Narsingh, two meetings, will not cross the gate.

**Chapter 4 and 5**
- `ChaseSequence` — authored chase with a hard six-second open-ground cap.
- `ObriDoor` — the latch is broken, not opened; `ObriOpened` is what the ending reads.
- `RestorationBench` — band isolation on a 41 s clip; the player's own filtering produces the line.

**Endings and UI**
- `EndingResolver` — Jal, Bandh, Naam, with Naam needing six of eight side investigations.
- `EvidenceBoard`, `SaveSlotPanel` (three slots, autosave, export, import), `ChapterSelectPanel`.
- `SceneBootstrapper` — creates Ch02 to Ch05 scenes with light, fog and systems, and adds them to Build Settings.

**Art tooling**
- `tools/art/gen_pbr.py` — procedural PBR sets (albedo, normal, ORM, height), deterministic.
- `tools/art/budget.py` — the 7-9 GB source to 3.50 GB shipped model, with measured per-set sizes.

### Menu order (final)

1. `CHHALAWA → Generate Art Meshes`
2. `CHHALAWA → Generate Materials`
3. `CHHALAWA → Build Phase 2 Scaffolding`
4. `CHHALAWA → Import Dialogue Script`
5. `CHHALAWA → Build Chapter 1 Content`
6. `CHHALAWA → Create Missing Chapter Scenes`
7. `CHHALAWA → Apply Audio Import Settings`
8. `CHHALAWA → Validate Project`
9. `CHHALAWA → Validate Packaging`
