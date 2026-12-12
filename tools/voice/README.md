# Placeholder voiceover

These clips are **synthetic placeholders**, generated offline with [Piper](https://github.com/rhasspy/piper),
an MIT-licensed neural text-to-speech engine. They are not final casting and not a performance.

## Why they exist

The dialogue pipeline, subtitle timing, lip-sync pass and language switching all need real audio of
the right length to be tested. Silence does not test anything.

## Voices used

| Key | Model | Licence |
|---|---|---|
| hi_M | `hi_IN-pratham-medium` | Piper voice model, freely redistributable |
| hi_F | `hi_IN-priyamvada-medium` | Piper voice model, freely redistributable |
| en | `en_US-lessac-medium` | Piper voice model, freely redistributable |

## What was done to the audio

- Synthesised at the model's native 22,050 Hz, resampled to **48 kHz** to match the project spec.
- Leading and trailing silence trimmed, 25 ms of padding kept so a footstep does not clip the head.
- Peak-normalised to **-3 dBFS**.
- Mono, 16-bit PCM.

## Regenerate

```bash
python3 tools/voice/gen_vo.py Assets/_Project/Audio/Dialogue hi,en
```

Models are not shipped in this zip (183 MB). Download them into `voices/` first:

```bash
mkdir -p voices && cd voices
B=https://huggingface.co/rhasspy/piper-voices/resolve/main
curl -sLO $B/hi/hi_IN/pratham/medium/hi_IN-pratham-medium.onnx
curl -sLO $B/hi/hi_IN/pratham/medium/hi_IN-pratham-medium.onnx.json
curl -sLO $B/hi/hi_IN/priyamvada/medium/hi_IN-priyamvada-medium.onnx
curl -sLO $B/hi/hi_IN/priyamvada/medium/hi_IN-priyamvada-medium.onnx.json
curl -sLO $B/en/en_US/lessac/medium/en_US-lessac-medium.onnx
curl -sLO $B/en/en_US/lessac/medium/en_US-lessac-medium.onnx.json
```

## Replacing them with real actors

1. Record each line at 48 kHz, 24-bit, mono, dry, with 200 ms of head and tail room tone.
2. Name the file exactly `DLG_Ch01_001_hi.wav` or `DLG_Ch01_001_en.wav` and drop it in
   `Assets/_Project/Audio/Dialogue/`, overwriting the placeholder.
3. Run `CHHALAWA → Import Dialogue Script`. The importer rebinds clips and resets every
   `EndOffset` from the new clip length, so subtitles and lip-sync follow automatically.

No code changes are needed when the real voices arrive. That is the whole point of the naming
convention.
