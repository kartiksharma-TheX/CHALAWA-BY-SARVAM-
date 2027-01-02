#!/usr/bin/env python3
"""Generate original procedural audio for APEX: WORLD TOUR.

Outputs 16-bit WAV files into Assets/APEX/Resources/Audio/{Engines,SFX,Music}.
Everything is synthesized from first principles (additive synthesis, shaped noise) —
no samples, no third-party audio, no licensing concerns.
"""
import math
import os
import random
import struct
import wave

SR = 22050
ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "APEX", "Resources", "Audio")
random.seed(20270101)


def write_wav(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max(1e-6, max(abs(s) for s in samples))
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        frames = bytearray()
        for s in samples:
            v = int(max(-1.0, min(1.0, (s / peak) * 0.92)) * 32767)
            frames += struct.pack("<h", v)
        wf.writeframes(bytes(frames))


def engine(profile, harmonics, duration=2.0, growl=0.5):
    """Additive engine: cylinder firing harmonics with RPM-like slow rise."""
    n = int(SR * duration)
    base = 55.0 + hash(profile) % 140  # distinct fundamental per profile
    out = []
    for i in range(n):
        t = i / SR
        rpm_lfo = 1.0 + 0.22 * math.sin(2 * math.pi * 0.55 * t)  # throttle breathing
        s = 0.0
        for h_idx, weight in harmonics:
            f = base * h_idx * rpm_lfo
            s += weight * math.sin(2 * math.pi * f * t + math.sin(f * 0.11) * 2.0)
        noise = (random.random() * 2.0 - 1.0) * growl * 0.30 * (0.5 + 0.5 * math.sin(2 * math.pi * base * 0.5 * t))
        envelope = 0.75 + 0.25 * math.sin(2 * math.pi * t / duration * math.pi)
        out.append((s * 0.55 + noise * 0.45) * envelope)
    return out


def tone(freq, duration, harmonics=((1, 1.0),), fade=0.01):
    n = int(SR * duration)
    out = []
    for i in range(n):
        t = i / SR
        env = min(1.0, t / fade, (duration - t) / fade)
        out.append(sum(w * math.sin(2 * math.pi * freq * h * t) for h, w in harmonics) * env * 0.8)
    return out


def noise(duration, level=0.7, lowpass=0.25, fade=0.005):
    n = int(SR * duration)
    out, prev = [], 0.0
    for i in range(n):
        t = i / SR
        env = min(1.0, t / fade, (duration - t) / fade)
        raw = random.random() * 2.0 - 1.0
        prev = prev + lowpass * (raw - prev)  # cheap one-pole lowpass
        out.append(prev * level * env)
    return out


def concat(*chunks):
    out = []
    for c in chunks:
        out.extend(c)
    return out


def add(*chunks):
    length = max(len(c) for c in chunks)
    out = []
    for i in range(length):
        out.append(sum(c[i] for c in chunks if i < len(c)))
    return out


def sine_sweep(f0, f1, duration, fade=0.01):
    n = int(SR * duration)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = f0 + (f1 - f0) * (t / duration)
        phase += 2 * math.pi * f / SR
        env = min(1.0, t / fade, (duration - t) / fade)
        out.append(math.sin(phase) * env * 0.85)
    return out


def main():
    engines = {
        "i4-turbo":      [(1, 0.7), (2, 0.9), (3, 0.75), (4, 0.6), (6, 0.45), (8, 0.25)],
        "i6-turbo":      [(1, 0.75), (2, 0.85), (3, 0.7), (4, 0.55), (5, 0.4), (7, 0.3)],
        "i6-twin":       [(1, 0.8), (3, 0.8), (5, 0.75), (6, 0.6), (7, 0.5), (9, 0.35)],
        "v6":            [(1, 0.7), (2, 0.8), (3, 0.85), (4, 0.6), (6, 0.5)],
        "v6-mid":        [(1, 0.65), (2, 0.75), (4, 0.7), (5, 0.55), (7, 0.4)],
        "v8-na":         [(1, 0.75), (2, 0.85), (3, 0.65), (4, 0.7), (5, 0.55), (8, 0.35), (10, 0.2)],
        "v8-muscle":     [(1, 0.85), (2, 0.8), (3, 0.75), (4, 0.55), (6, 0.35)],
        "v8-biturbo":    [(1, 0.7), (2, 0.8), (4, 0.75), (6, 0.6), (8, 0.45), (10, 0.25)],
        "v8-supercharged":[(1, 0.72), (2, 0.78), (4, 0.8), (5, 0.6), (6, 0.45)],
        "v8-hybrid":     [(1, 0.68), (3, 0.8), (5, 0.7), (6, 0.55), (8, 0.4)],
        "v10":           [(1, 0.7), (2, 0.75), (4, 0.8), (5, 0.65), (6, 0.5), (8, 0.35)],
        "v12-hybrid":    [(1, 0.72), (3, 0.82), (5, 0.75), (7, 0.6), (9, 0.4)],
        "w16-hybrid":    [(1, 0.75), (2, 0.7), (4, 0.85), (6, 0.65), (8, 0.45), (12, 0.25)],
        "flat6-turbo":   [(1, 0.8), (2, 0.85), (3, 0.6), (5, 0.55), (7, 0.4)],
        "race-v8":       [(1, 0.6), (2, 0.7), (4, 0.8), (6, 0.75), (8, 0.6), (10, 0.35), (12, 0.2)],
        "race-v6":       [(1, 0.62), (3, 0.75), (5, 0.7), (7, 0.55), (9, 0.4)],
        "race-i4":       [(1, 0.6), (3, 0.7), (5, 0.65), (7, 0.55), (9, 0.4), (11, 0.25)],
        "electric":      [(4, 0.5), (6, 0.45), (8, 0.65), (10, 0.4), (12, 0.5), (16, 0.3)],
        "concept":       [(5, 0.55), (7, 0.5), (9, 0.7), (11, 0.45), (14, 0.35)],
    }
    for name, harmonics in engines.items():
        write_wav(os.path.join(ROOT, "Engines", name + ".wav"), engine(name, harmonics, duration=2.0,
                                                                        growl=0.75 if "electric" not in name and "concept" not in name else 0.15))

    sfx = {
        "nitro_burst": add(sine_sweep(140, 900, 0.55), noise(0.55, 0.5, 0.35)),
        "tyre_screech_loop": add(noise(1.4, 0.32, 0.5), tone(1560, 1.4, ((1, 0.12),))),
        "wind_loop": noise(1.6, 0.5, 0.12),
        "rain_loop": noise(1.8, 0.42, 0.35),
        "collision_thud": add(tone(58, 0.32, ((1, 1.0), (2, 0.6))), noise(0.18, 0.6, 0.4)),
        "countdown_beep": tone(620, 0.16, ((1, 1.0), (2, 0.35))),
        "countdown_go": tone(940, 0.42, ((1, 1.0), (2, 0.5), (3, 0.25))),
        "victory_sting": concat(tone(392, 0.22, ((1, 1), (2, 0.6), (4, 0.3))),
                                tone(523, 0.22, ((1, 1), (2, 0.6), (4, 0.3))),
                                tone(659, 0.55, ((1, 1), (2, 0.6), (5, 0.35)))),
        "defeat_sting": concat(tone(330, 0.35, ((1, 1), (2, 0.5))),
                               tone(247, 0.6, ((1, 1), (2, 0.5), (4, 0.25)))),
        "ui_click": tone(1150, 0.06, ((1, 1.0), (3, 0.3))),
        "upgrade_buy": add(tone(700, 0.12, ((1, 1), (2, 0.6))), tone(1050, 0.18, ((1, 1), (3, 0.4)))),
    }
    for name, samples in sfx.items():
        write_wav(os.path.join(ROOT, "SFX", name + ".wav"), samples)

    # Original synthwave loops (menu 16 bars, race 24 bars) — pure additive synthesis.
    chord = [110.0, 138.59, 164.81]  # A2, C#3, E3 — A major pedal
    menu = []
    for bar in range(8):
        for _ in range(2):
            for note_idx, freq in enumerate(chord):
                menu.extend(tone(freq, 0.85, ((1, 0.55), (2, 0.3), (4, 0.18))))
    write_wav(os.path.join(ROOT, "Music", "menu_theme.wav"), menu)

    race = []
    riff = [164.81, 164.81, 196.0, 220.0]  # E E G A
    for bar in range(6):
        for step in range(8):
            f = riff[step % len(riff)] * (2 if step % 8 >= 6 else 1)
            race.extend(tone(f, 0.22, ((1, 0.6), (2, 0.35), (3, 0.3), (5, 0.15))))
    write_wav(os.path.join(ROOT, "Music", "race_theme.wav"), race)

    print("Generated audio pack in", os.path.normpath(ROOT))


if __name__ == "__main__":
    main()
