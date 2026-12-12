# Chhalawa — procedural foley toolchain

Every sound in this pack is synthesised from noise and oscillators at runtime of the
generator. No samples, no network, no downloads. `numpy` + `scipy` only.

```
tools/audio/gen_foley.py                        the generator
tools/audio/README.md                           this file
Assets/_Project/Scripts/EditorTools/AudioImportSettings.cs   Unity 6 editor importer
```

---

## 1. Run the generator

Requirements: Python 3.9+, `numpy`, `scipy`. Nothing else, and nothing is installed by
the script.

```bash
# from the repository root
python3 tools/audio/gen_foley.py                      # writes ./build/audio
python3 tools/audio/gen_foley.py Assets/_Project/Audio  # write straight into Unity
```

The output directory is `argv[1]`, created if missing. The script prints a manifest
table of filename, duration, peak level and file size, and finishes in well under a
second on a normal laptop (measured: 0.45 s for all 19 files).

Output format: **48 kHz mono, 16-bit PCM WAV**.

Why 16-bit and not 24-bit: `scipy.io.wavfile.write` has no 24-bit writer. Passing an
`int32` array produces a **32-bit** container (verified against the `fmt` chunk bit
depth), and there is no 3-byte-per-sample path. Since 24-bit cannot be written cleanly
with the allowed dependencies, the pack is 16-bit. 16-bit at −3 dBFS peak gives ~93 dB
of headroom above the noise floor of these synthetic sources, which is ample.

Determinism: each sound derives its own RNG from `sha256("chhalawa-foley-v1|<name>")`,
so seeds are fixed, independent of generation order, and reruns are **byte-identical**
(verified with `md5sum` over two separate runs).

Levels: every one-shot is peak-normalised to **−3 dBFS**; the three seamless loops are
peak-normalised to **−6 dBFS** so they sit under dialogue and stingers.

---

## 2. Sound list and intended in-game use

`Chhalawa` is set in a snowbound Himalayan village. All names below are the exact
output filenames.

### Footsteps — snow (0.25 s each, 3 variants)

| File | Use |
|---|---|
| `footstep_snow_01.wav` | Player walking outdoors on packed snow. Primary step. |
| `footstep_snow_02.wav` | Variant for round-robin; slightly brighter crunch. |
| `footstep_snow_03.wav` | Variant for round-robin; heavier, higher squeak. |

Crunch = 84–112 filtered noise grains in the first ~100 ms plus a 98→52 Hz boot thump.
Cycle the three at random pitch (±5 %) and gain (±3 dB) in a footstep component to
avoid machine-gun repetition.

### Footsteps — wood (0.22 s each, 2 variants)

| File | Use |
|---|---|
| `footstep_wood_01.wav` | Interior floors of the guesthouse and the shrine room. |
| `footstep_wood_02.wav` | Slightly higher-pitched board; use for the upper landing. |

Hollow knock from a five-mode inharmonic stack on a 212/226 Hz fundamental with a short
body resonance. Sounds like a loose board, not a drum.

### Footsteps — slate (0.20 s each, 2 variants)

| File | Use |
|---|---|
| `footstep_slate_01.wav` | Stone flags of the courtyard and the temple steps. |
| `footstep_slate_02.wav` | Brighter grit variant for wet/iced slate. |

Sharp gritty tick plus a short 1180/1270 Hz slate ping.

### Footsteps — ice (0.30 s each, 2 variants)

| File | Use |
|---|---|
| `footstep_ice_01.wav` | Frozen stream crossing, the pond behind the house. |
| `footstep_ice_02.wav` | Denser crackle — use when the player runs on ice. |

Crackle burst (32–38 impulses) followed by a thin 2.48 kHz ring of the ice sheet. The
ring is the tension cue: it tells the player the surface is talking.

### Doors and mechanisms

| File | Use |
|---|---|
| `door_creak_01.wav` (1.60 s) | Slow stick-slip hinge, pitch rising then falling. Play on any door the player opens slowly; also the cellar door in Act 2. |
| `latch_bolt.wav` (0.45 s) | Iron bolt sliding (0–0.30 s) then a metal clack as it seats. Locking the player in; opening the shrine gate. |

### Fire and weather loops

| File | Use |
|---|---|
| `bukhari_fire_loop.wav` (4.00 s, loop) | The bukhari (wood stove) in the main room. Low roar + 120 crackles + ember ticks. Loop seamlessly; randomise the loop start offset per session. |
| `wind_loop.wav` (6.00 s, loop) | Exterior wind bed. Filtered noise with slow amplitude modulation and a drifting thin whistle. |
| `wind_gust_01.wav` (2.50 s) | One gust swell for scripted moments: the window blows open, the blizzard rises. Layer over `wind_loop`. |
| `radio_static_loop.wav` (3.00 s, loop) | The transistor radio between broadcasts, band-limited 300–3400 Hz with carrier flutter. Use under garbled VO. |

All three loops are made seamless by generating 20 ms of extra tail and folding it back
into the head with an equal-power crossfade, so the first and last 20 ms blend into each
other and the loop point has no click.

### Props and creature-adjacent detail

| File | Use |
|---|---|
| `chai_pour.wav` (1.20 s) | Pouring tea into a steel cup. 46 rising bubble tones over a flow bed with a rising vessel resonance. Warmth beat, and a signal that someone else is in the room. |
| `bell_single.wav` (2.00 s) | Small temple bell — six inharmonic partials (1, 2.74, 5.19, 8.42, 11.87, 15.62 × 784 Hz), each detuned ±0.55 Hz for slow beating. Ritual beats, and the wrong-time bell at night. |
| `cloth_rustle.wav` (0.60 s) | Fabric movement: 170 micro grains with a two-swell envelope. Player turning, someone shifting in the next room. |
| `breath_cold.wav` (1.10 s) | Visible exhale in freezing air, with a faint 7.6 Hz shiver tremolo. Player idle loop at low stamina, and the off-screen breather. |

---

## 3. Unity steps after generating

The importer is at `Assets/_Project/Scripts/EditorTools/AudioImportSettings.cs`
(namespace `Chhalawa.EditorTools`).

1. **Generate into the project.**
   ```bash
   python3 tools/audio/gen_foley.py Assets/_Project/Audio
   ```
   If you prefer the default `build/audio` folder, copy or move the WAVs into
   `Assets/_Project/Audio` afterwards — the importer only walks that folder.

2. **Let Unity import.** Switch to the Editor window and wait for the import spinner to
   finish before applying settings, otherwise the `.meta` files may not exist yet.

3. **Apply settings.** Menu bar → **CHHALAWA → Apply Audio Import Settings**.
   The Console prints one line per file plus a summary, e.g.
   `Summary: SFX=16  Ambience=3  Skipped=0  Failed=0`.

   What it sets, per clip:

   | Setting | SFX | Ambience loop |
   |---|---|---|
   | Force To Mono | on | off |
   | Load In Background | on | on |
   | Preload Audio Data | on if ≤ 3 s, off if longer | off (all loops are > 3 s) |
   | Compression Format | Vorbis | Vorbis |
   | Quality | 0.7 | 0.5 |
   | Load Type | Compressed In Memory | Compressed In Memory |
   | Sample Rate Setting | Preserve Sample Rate | Preserve Sample Rate |

   Classification: a clip is an ambience loop if its path contains `/Ambience/` or
   `/Loops/`, or its name contains `_loop`, `_ambience` or `_bed`. Everything else under
   `Assets/_Project/Audio` is SFX. To force a file into the ambience rule, either put it
   in `Assets/_Project/Audio/Loops/` or add the `_loop` suffix.

4. **Optional tidy-up.** Create `Assets/_Project/Audio/Loops/` and move
   `bukhari_fire_loop.wav`, `wind_loop.wav` and `radio_static_loop.wav` there — they are
   already detected by name, so this only helps browsing.

5. **Verify one file.** Select any footstep WAV and check the Inspector:
   Force To Mono ✔, Vorbis ✔, Quality 0.7, Preload Audio Data ✔. Select
   `wind_loop.wav`: Force To Mono ✘, Quality 0.5, Preload Audio Data ✘.

6. **Regenerating.** The generator is deterministic, so rerunning it overwrites the WAVs
   with identical bytes; Unity will not reimport anything that has not changed. If you
   change a synth parameter, rerun step 1 and then step 3 again.

### Notes for wiring these in the game

- Footstep variants: put each family in an array and pick with a no-repeat shuffle; add
  ±5 % pitch and ±3 dB gain jitter per play.
- Loops: use `AudioSource.loop = true` with `PlayScheduled` on the audio DSP clock if you
  need sample-accurate continuity between two ambience layers.
- The loops peak at −6 dBFS while one-shots peak at −3 dBFS, so ambience can sit at
  unity gain and still leave room for footsteps and stingers.
- The pack is mono by design; spatialise with `AudioSource.spatialBlend` and a 3D
  rolloff. Ambience beds are the exception — route them through a 2D source or a mixer
  group with an ambience snapshot.
