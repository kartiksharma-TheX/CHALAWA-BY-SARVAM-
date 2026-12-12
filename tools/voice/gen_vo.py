#!/usr/bin/env python3
"""Generate placeholder voiceover with Piper (MIT, offline). Not final VO: temp performance
so the dialogue pipeline, subtitle timing and lip-sync pass can be tested end to end."""
import csv, os, sys, wave
import numpy as np
from scipy.signal import resample_poly

VOICES = {
    "hi_M": "voices/hi_IN-pratham-medium.onnx",
    "hi_F": "voices/hi_IN-priyamvada-medium.onnx",
    "en":   "voices/en_US-lessac-medium.onnx",
}
OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Audio/Dialogue"
CSVPATH = "Assets/_Project/Content/Dialogue/script_part1.csv"

def load(path):
    from piper import PiperVoice
    return PiperVoice.load(path)

def synth(voice, text):
    parts, rate = [], 22050
    for chunk in voice.synthesize(text):
        parts.append(np.asarray(chunk.audio_float_array, dtype=np.float32))
        rate = chunk.sample_rate
    if not parts:
        return np.zeros(1, dtype=np.float32), rate
    audio = np.concatenate(parts)
    # 22050 -> 48000, then trim silence and normalise to -3 dBFS
    audio = resample_poly(audio, 48000, rate).astype(np.float32)
    audio = trim(audio)
    peak = float(np.max(np.abs(audio))) or 1.0
    return (audio / peak * 0.708).astype(np.float32), 48000

def trim(a, thresh=0.004):
    idx = np.where(np.abs(a) > thresh)[0]
    if idx.size == 0:
        return a
    pad = 1200
    return a[max(0, idx[0] - pad): min(len(a), idx[-1] + pad)]

def write(path, audio, rate):
    pcm = np.clip(audio, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
        w.writeframes(pcm.tobytes())

def main():
    os.makedirs(OUT, exist_ok=True)
    rows = list(csv.DictReader(open(CSVPATH, encoding="utf-8")))
    langs = sys.argv[2].split(",") if len(sys.argv) > 2 else ["hi", "en"]
    cache = {}
    made = []
    for row in rows:
        for lang in langs:
            if lang == "hi":
                key = "hi_" + row["Gender"]
                text = row["HindiDevanagari"]
            else:
                key = "en"
                text = row["English"]
            if key not in cache:
                cache[key] = load(VOICES[key])
            audio, rate = synth(cache[key], text)
            name = f'{row["LineId"]}_{lang}.wav'
            write(os.path.join(OUT, name), audio, rate)
            made.append((name, len(audio) / rate))
    print(f"generated {len(made)} clips into {OUT}")
    for name, dur in made:
        print(f"  {name:28s} {dur:5.2f}s")

if __name__ == "__main__":
    main()
