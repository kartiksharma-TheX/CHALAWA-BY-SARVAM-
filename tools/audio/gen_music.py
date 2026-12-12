#!/usr/bin/env python3
"""Horror score for CHHALAWA, synthesised from scratch.

Sixteen beds: drones, bowed tones, a music box, a chase pulse and three ending pieces.
No samples, no downloads, deterministic per track name.

    python3 tools/audio/gen_music.py <outdir> [--only name,name]
"""
import argparse, hashlib, os, wave
import numpy as np
from scipy import signal

SR = 48000

def seed_for(name):
    return int(hashlib.sha256(name.encode()).hexdigest()[:8], 16)

def env(n, attack=0.05, release=0.4, sustain=1.0):
    a = int(attack * SR); r = int(release * SR)
    e = np.ones(n, dtype=np.float32) * sustain
    if a > 0: e[:a] = np.linspace(0, sustain, a)
    if r > 0 and r < n: e[-r:] *= np.linspace(1, 0, r)
    return e

def osc(freq, dur, kind="sine", detune=0.0, vib=0.0, vib_hz=5.0):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    f = freq * (1.0 + detune) * (1.0 + vib * np.sin(2 * np.pi * vib_hz * t))
    phase = 2 * np.pi * np.cumsum(f) / SR
    if kind == "sine":   return np.sin(phase).astype(np.float32)
    if kind == "saw":    return (2 * (phase / (2 * np.pi) % 1.0) - 1).astype(np.float32)
    if kind == "tri":    return (2 * np.abs(2 * (phase / (2 * np.pi) % 1.0) - 1) - 1).astype(np.float32)
    if kind == "square": return np.sign(np.sin(phase)).astype(np.float32)
    return np.sin(phase).astype(np.float32)

def lowpass(x, hz, order=4):
    b, a = signal.butter(order, min(0.99, hz / (SR / 2)), "low")
    return signal.lfilter(b, a, x).astype(np.float32)

def highpass(x, hz, order=2):
    b, a = signal.butter(order, max(0.001, hz / (SR / 2)), "high")
    return signal.lfilter(b, a, x).astype(np.float32)

def bandpass(x, lo, hi, order=2):
    b, a = signal.butter(order, [max(0.001, lo / (SR / 2)), min(0.99, hi / (SR / 2))], "band")
    return signal.lfilter(b, a, x).astype(np.float32)

def noise(dur, seed, colour="white"):
    rng = np.random.default_rng(seed)
    n = int(dur * SR)
    x = rng.standard_normal(n).astype(np.float32)
    if colour == "pink":
        b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
        a = [1, -2.494956002, 2.017265875, -0.522189400]
        x = signal.lfilter(b, a, x).astype(np.float32)
    elif colour == "brown":
        x = np.cumsum(x); x -= x.mean(); x /= (np.abs(x).max() + 1e-9)
    return x

def reverb(x, seconds=2.2, mix=0.35, seed=7):
    """Convolution with a generated decaying-noise impulse response."""
    n = int(seconds * SR)
    rng = np.random.default_rng(seed)
    ir = rng.standard_normal(n).astype(np.float32) * np.exp(-np.linspace(0, 6, n))
    ir = lowpass(ir, 5200)
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    wet = signal.fftconvolve(x, ir)[: len(x)].astype(np.float32)
    return (1 - mix) * x + mix * wet

def bell(freq, dur, seed, decay=3.0):
    """Inharmonic partials, like a small temple bell."""
    n = int(dur * SR); t = np.arange(n, dtype=np.float32) / SR
    parts = [(1.0, 1.0), (2.76, 0.5), (5.4, 0.28), (8.9, 0.16), (13.3, 0.09)]
    out = np.zeros(n, dtype=np.float32)
    for ratio, amp in parts:
        out += amp * np.sin(2 * np.pi * freq * ratio * t + seed * ratio) * np.exp(-decay * ratio * 0.5 * t)
    return out.astype(np.float32)

def pad(freqs, dur, kind="saw", detune=0.004, cutoff=1800):
    layers = []
    for i, f in enumerate(freqs):
        for d in (-detune, 0.0, detune):
            layers.append(osc(f, dur, kind, detune=d + (i * 0.0007)))
    x = np.mean(layers, axis=0)
    return lowpass(x, cutoff)

def pulse(dur, bpm, seed, accent=1.0):
    """Sparse percussive heartbeat-style pulse."""
    n = int(dur * SR)
    out = np.zeros(n, dtype=np.float32)
    step = int(60.0 / bpm * SR)
    i = 0
    rng = np.random.default_rng(seed)
    while i < n - SR // 8:
        hit = noise(0.12, int(rng.integers(1 << 30)), "brown")
        hit = lowpass(hit, 180) * np.exp(-np.linspace(0, 9, len(hit)))
        length = min(len(hit), n - i)
        out[i:i + length] += hit[:length] * accent
        i += step
    return out

# ------------------------------------------------------------------ tracks
def build(name, seed):
    rng = np.random.default_rng(seed)

    if name == "theme_pehli_barf":
        dur = 96.0
        base = pad([110.0, 164.81, 220.0], dur, "saw", cutoff=1200) * 0.35
        mel = np.zeros(int(dur * SR), dtype=np.float32)
        notes = [(0.0, 220.0), (6.0, 246.94), (12.0, 196.0), (20.0, 164.81),
                 (28.0, 220.0), (36.0, 293.66), (46.0, 246.94), (56.0, 220.0),
                 (68.0, 196.0), (78.0, 164.81)]
        for start, f in notes:
            tone = bell(f, 9.0, 3.0, decay=1.1) * 0.22
            i = int(start * SR); n = min(len(tone), len(mel) - i)
            if n > 0: mel[i:i + n] += tone[:n]
        x = base + mel + noise(dur, seed, "brown") * 0.05
        return reverb(x, 3.4, 0.42)

    if name == "mansion_drone":
        dur = 84.0
        x = pad([55.0, 82.41, 110.0], dur, "saw", cutoff=700) * 0.5
        x += lowpass(noise(dur, seed, "brown"), 240) * 0.18
        x *= env(len(x), 2.0, 3.0)
        return reverb(x, 4.0, 0.5)

    if name == "forest_night":
        dur = 90.0
        wind = bandpass(noise(dur, seed, "pink"), 180, 1400) * 0.3
        mod = 0.6 + 0.4 * np.sin(np.linspace(0, 6 * np.pi, len(wind)))
        x = wind * mod.astype(np.float32)
        for start in (12.0, 38.0, 61.0, 77.0):
            b = bell(rng.uniform(380, 520), 6.0, 1.7, decay=1.4) * 0.12
            i = int(start * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        return reverb(x, 3.0, 0.35)

    if name == "blizzard":
        dur = 72.0
        x = bandpass(noise(dur, seed, "white"), 300, 6000) * 0.34
        x += lowpass(noise(dur, seed + 1, "brown"), 120) * 0.4
        x *= env(len(x), 1.5, 2.0)
        return x

    if name == "obri_under":
        dur = 80.0
        sub = osc(32.7, dur, "sine") * 0.4
        sub *= (0.7 + 0.3 * np.sin(np.linspace(0, 3 * np.pi, len(sub)))).astype(np.float32)
        breath = bandpass(noise(dur, seed, "pink"), 200, 900) * 0.16
        x = sub + breath
        return reverb(x, 5.0, 0.55)

    if name == "chase":
        dur = 60.0
        x = pulse(dur, 132, seed, 0.9)
        x += pad([146.83, 207.65, 293.66], dur, "saw", cutoff=2400) * 0.22
        stab = np.zeros(int(dur * SR), dtype=np.float32)
        for start in range(2, 58, 6):
            t = osc(rng.uniform(400, 700), 0.9, "square") * np.exp(-np.linspace(0, 8, int(0.9 * SR)))
            i = int(start * SR); n = min(len(t), len(stab) - i)
            if n > 0: stab[i:i + n] += t[:n] * 0.08
        x += stab
        return reverb(x, 1.6, 0.22)

    if name == "tension_low":
        dur = 70.0
        x = pad([41.2, 61.74], dur, "tri", cutoff=400) * 0.5
        x += lowpass(noise(dur, seed, "brown"), 90) * 0.2
        return reverb(x, 3.6, 0.4)

    if name == "tension_mid":
        dur = 70.0
        x = pad([82.41, 123.47, 164.81], dur, "saw", cutoff=900) * 0.34
        x += bandpass(noise(dur, seed, "pink"), 400, 2600) * 0.1
        return reverb(x, 2.8, 0.38)

    if name == "dhaba_warm":
        dur = 64.0
        x = pad([98.0, 146.83, 196.0], dur, "tri", cutoff=1600) * 0.3
        for start in (4.0, 18.0, 33.0, 47.0):
            b = bell(392.0, 5.0, 2.2, decay=1.6) * 0.1
            i = int(start * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        x += lowpass(noise(dur, seed, "brown"), 300) * 0.08
        return reverb(x, 2.2, 0.3)

    if name == "memory_2021":
        dur = 72.0
        x = np.zeros(int(dur * SR), dtype=np.float32)
        tune = [(0, 523.25), (2, 587.33), (4, 659.25), (6, 523.25), (8, 493.88),
                (10, 440.0), (12, 493.88), (14, 523.25), (18, 659.25), (20, 587.33),
                (22, 523.25), (26, 440.0), (28, 392.0), (32, 523.25)]
        for beat, f in tune:
            b = bell(f, 4.0, 1.3, decay=2.2) * 0.16
            i = int(beat * 2.2 * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        x += pad([130.81, 196.0], dur, "tri", cutoff=1200) * 0.12
        return reverb(x, 3.2, 0.45)

    if name == "tara_theme":
        dur = 68.0
        x = np.zeros(int(dur * SR), dtype=np.float32)
        line = [(0, 440.0, 3.0), (3, 493.88, 2.0), (5, 523.25, 4.0), (9, 587.33, 3.0),
                (12, 523.25, 3.0), (15, 440.0, 5.0), (20, 392.0, 3.0), (23, 440.0, 4.0),
                (27, 523.25, 3.0), (30, 587.33, 5.0), (35, 659.25, 4.0), (39, 587.33, 3.0),
                (42, 523.25, 6.0), (48, 440.0, 6.0)]
        for start, f, length in line:
            tone = osc(f, length, "sine", vib=0.004, vib_hz=4.6) * 0.14
            tone += osc(f * 2, length, "sine") * 0.04
            tone *= env(len(tone), 0.15, length * 0.6)
            i = int(start * SR); n = min(len(tone), len(x) - i)
            if n > 0: x[i:i + n] += tone[:n]
        x += pad([110.0, 164.81], dur, "tri", cutoff=900) * 0.1
        return reverb(x, 3.8, 0.5)

    if name == "ending_jal":
        dur = 84.0
        x = pad([98.0, 146.83, 196.0, 246.94], dur, "tri", cutoff=1400) * 0.28
        for start in (8.0, 30.0, 52.0, 70.0):
            b = bell(392.0, 8.0, 1.1, decay=0.9) * 0.12
            i = int(start * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        x *= env(len(x), 3.0, 6.0)
        return reverb(x, 4.2, 0.5)

    if name == "ending_bandh":
        dur = 84.0
        x = pad([73.42, 110.0, 155.56], dur, "saw", cutoff=600) * 0.32
        x += lowpass(noise(dur, seed, "brown"), 160) * 0.16
        x *= env(len(x), 4.0, 8.0)
        return reverb(x, 5.0, 0.6)

    if name == "credits_pehli_barf":
        dur = 110.0
        x = np.zeros(int(dur * SR), dtype=np.float32)
        melody = [(0, 523.25), (2.5, 587.33), (5, 659.25), (7.5, 587.33), (10, 523.25),
                  (13, 493.88), (16, 440.0), (19, 493.88), (22, 523.25), (26, 659.25),
                  (29, 587.33), (32, 523.25), (36, 440.0), (40, 392.0), (44, 440.0),
                  (48, 523.25), (54, 587.33), (60, 523.25), (66, 440.0)]
        for beat, f in melody:
            b = bell(f, 5.0, 2.0, decay=1.8) * 0.15
            i = int(beat * 2.0 * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        x += pad([130.81, 196.0, 261.63], dur, "tri", cutoff=1500) * 0.14
        return reverb(x, 3.6, 0.44)

    if name == "radio_bed":
        dur = 60.0
        x = bandpass(noise(dur, seed, "white"), 300, 3400) * 0.2
        for start in (6.0, 21.0, 39.0):
            t = osc(rng.uniform(700, 900), 1.4, "sine", vib=0.02, vib_hz=6.0) * 0.1
            t *= env(len(t), 0.1, 0.8)
            i = int(start * SR); n = min(len(t), len(x) - i)
            if n > 0: x[i:i + n] += t[:n]
        return x

    if name == "cellar_breath":
        dur = 64.0
        x = lowpass(noise(dur, seed, "brown"), 110) * 0.34
        for start in range(2, 60, 7):
            b = bandpass(noise(1.8, int(rng.integers(1 << 30)), "pink"), 220, 1000)
            b *= env(len(b), 0.5, 1.1) * 0.12
            i = int(start * SR); n = min(len(b), len(x) - i)
            if n > 0: x[i:i + n] += b[:n]
        return reverb(x, 4.4, 0.5)

    raise SystemExit(f"unknown track: {name}")

TRACKS = ["theme_pehli_barf", "mansion_drone", "forest_night", "blizzard", "obri_under",
          "chase", "tension_low", "tension_mid", "dhaba_warm", "memory_2021",
          "tara_theme", "ending_jal", "ending_bandh", "credits_pehli_barf",
          "radio_bed", "cellar_breath"]

def write_stereo(path, mono):
    # Slight decorrelation for width, then normalise.
    delay = int(0.011 * SR)
    left = mono
    right = np.concatenate([np.zeros(delay, dtype=np.float32), mono[:-delay]]) * 0.97
    peak = max(np.abs(left).max(), np.abs(right).max()) or 1.0
    scale = 0.5 * 0.891 / peak          # -6 dBFS for beds
    stereo = np.stack([left * scale, right * scale], axis=1)
    pcm = np.clip(stereo, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("outdir")
    ap.add_argument("--only", default="")
    a = ap.parse_args()
    os.makedirs(a.outdir, exist_ok=True)

    names = a.only.split(",") if a.only else TRACKS
    total = 0
    for name in names:
        name = name.strip()
        if not name: continue
        mono = build(name, seed_for(name))
        peak = np.abs(mono).max() or 1.0
        mono = (mono / peak).astype(np.float32)
        path = os.path.join(a.outdir, f"{name}.wav")
        write_stereo(path, mono)
        size = os.path.getsize(path)
        total += size
        print(f"  {name:22s} {len(mono)/SR:6.1f}s  {size/1048576:5.1f} MB")
    print(f"\n{len(names)} tracks, {total/1048576:.1f} MB total")

if __name__ == "__main__":
    main()
