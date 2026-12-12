#!/usr/bin/env python3
"""Chhalawa - Himalayan winter horror: procedural foley generator.

Synthesises every sound from noise and oscillators only. No samples, no
network, no downloads. numpy + scipy only.

Usage:
    python3 gen_foley.py [output_dir]

Defaults to ./build/audio. Writes 48 kHz mono WAVs, deterministic output.
"""

import hashlib
import math
import os
import sys
import time

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000
SEED_TAG = "chhalawa-foley-v1"
SFX_PEAK_DB = -3.0
LOOP_PEAK_DB = -6.0
LOOP_XFADE_MS = 20.0


# --------------------------------------------------------------------------
# output format detection
# --------------------------------------------------------------------------
# scipy.io.wavfile has no 24-bit writer: an int32 array is written as a 32-bit
# container (verified against the fmt chunk), and there is no 3-byte path.
# 24-bit is therefore not supported cleanly, so we write 16-bit PCM.
BITS = 16


# --------------------------------------------------------------------------
# basic helpers
# --------------------------------------------------------------------------
def nsamp(dur):
    return int(round(dur * SR))


def rng_for(name):
    """Stable per-sound RNG: independent of call order, identical every run."""
    h = hashlib.sha256((SEED_TAG + "|" + name).encode("utf-8")).digest()
    return np.random.default_rng(int.from_bytes(h[:8], "little"))


def zeros(dur):
    return np.zeros(nsamp(dur), dtype=np.float64)


def _sos(kind, lo, hi=None, order=2):
    nyq = SR * 0.5
    if kind == "low":
        wn = min(max(lo / nyq, 1e-5), 0.999)
        return signal.butter(order, wn, btype="low", output="sos")
    if kind == "high":
        wn = min(max(lo / nyq, 1e-5), 0.999)
        return signal.butter(order, wn, btype="high", output="sos")
    lo_n = min(max(lo / nyq, 1e-5), 0.998)
    hi_n = min(max(hi / nyq, lo_n * 1.01), 0.999)
    return signal.butter(order, [lo_n, hi_n], btype="band", output="sos")


def lp(x, fc, order=2):
    return signal.sosfilt(_sos("low", fc, order=order), x)


def hp(x, fc, order=2):
    return signal.sosfilt(_sos("high", fc, order=order), x)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(_sos("band", lo, hi, order=order), x)


def noise(rng, n):
    return rng.standard_normal(n)


def decay_env(n, tau, attack=0.0015):
    """Exponential decay with a short anti-click attack."""
    t = np.arange(n) / SR
    env = np.exp(-t / max(tau, 1e-4))
    a = max(int(attack * SR), 1)
    if a < n:
        env[:a] *= np.linspace(0.0, 1.0, a)
    return env


def fade(x, ms_in=1.5, ms_out=1.5):
    """Raised-cosine fades to keep one-shots click free."""
    y = x.copy()
    n = len(y)
    a = min(int(ms_in * SR / 1000.0), n // 2)
    b = min(int(ms_out * SR / 1000.0), n // 2)
    if a > 1:
        y[:a] *= 0.5 - 0.5 * np.cos(np.pi * np.linspace(0.0, 1.0, a))
    if b > 1:
        y[-b:] *= 0.5 + 0.5 * np.cos(np.pi * np.linspace(0.0, 1.0, b))
    return y


def add_at(buf, pos, sig, gain=1.0):
    """Mix sig into buf at sample offset pos, clipping to the buffer end."""
    pos = int(pos)
    if pos >= len(buf) or len(sig) == 0:
        return
    n = min(len(sig), len(buf) - pos)
    if n <= 0:
        return
    buf[pos:pos + n] += sig[:n] * gain


def smooth_noise(rng, n, fc, order=2):
    """Low-passed noise normalised to 0..1, used as a slow modulator."""
    v = lp(noise(rng, n), fc, order=order)
    v = v - v.min()
    peak = v.max()
    if peak > 1e-12:
        v = v / peak
    return v


def sweep_sine(freq_curve, dur, phase0=0.0):
    """Sine with an arbitrary instantaneous-frequency curve."""
    n = nsamp(dur)
    f = np.asarray(freq_curve, dtype=np.float64)
    if f.shape[0] != n:
        f = np.interp(np.linspace(0.0, 1.0, n), np.linspace(0.0, 1.0, f.shape[0]), f)
    phase = 2.0 * np.pi * np.cumsum(f) / SR + phase0
    return np.sin(phase)


def grain(rng, dur, lo, hi, tau, attack=0.0008):
    """One filtered noise grain."""
    n = nsamp(dur)
    if n < 4:
        n = 4
    g = noise(rng, n) * decay_env(n, tau, attack)
    if hi is None:
        g = lp(g, lo)
    elif lo is None:
        g = hp(g, hi)
    else:
        g = bp(g, lo, hi)
    return g


def metal_clack(rng, dur, f0, ratios, amps, taus):
    """Inharmonic struck-metal body."""
    n = nsamp(dur)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for r, a, tau in zip(ratios, amps, taus):
        f = f0 * r * (1.0 + rng.uniform(-0.004, 0.004))
        out += a * np.sin(2.0 * np.pi * f * t + rng.uniform(0.0, 2.0 * np.pi)) * np.exp(-t / tau)
    return out


def wrap_xfade(x, n, xf):
    """Seamless loop: fold the tail into the head with an equal-power crossfade."""
    y = x[:n].copy()
    if xf <= 0 or xf >= n:
        return y
    tail = x[n:n + xf]
    if len(tail) < xf:
        tail = np.pad(tail, (0, xf - len(tail)))
    ramp = np.linspace(0.0, 1.0, xf)
    fade_in = 0.5 - 0.5 * np.cos(np.pi * ramp)
    fade_out = 1.0 - fade_in
    y[:xf] = tail * fade_out + y[:xf] * fade_in
    return y


def normalise(x, peak_db):
    peak = np.max(np.abs(x)) if len(x) else 0.0
    if peak < 1e-12:
        return x
    target = 10.0 ** (peak_db / 20.0)
    return x * (target / peak)


# --------------------------------------------------------------------------
# one-shot sounds
# --------------------------------------------------------------------------
def footstep_snow(variant):
    rng = rng_for("footstep_snow_%02d" % variant)
    dur = 0.25
    x = zeros(dur)
    # Crunch: dense micro grains in the first 90 ms.
    count = 70 + 14 * variant
    for _ in range(count):
        start = rng.uniform(0.0, 0.105) ** 1.15 * 0.18
        g = grain(rng, rng.uniform(0.004, 0.022),
                  rng.uniform(1500.0, 2900.0), rng.uniform(4500.0, 7500.0),
                  rng.uniform(0.0014, 0.0040))
        add_at(x, nsamp(start), g, rng.uniform(0.35, 1.7))
    # Soft low thump: boot pressure through snow.
    thump = sweep_sine(np.linspace(98.0, 52.0, nsamp(dur)), dur) * decay_env(nsamp(dur), 0.055, 0.002)
    x += 0.30 * thump
    # Padded body: low-passed noise swell.
    body = lp(noise(rng, nsamp(dur)), 260.0) * decay_env(nsamp(dur), 0.045, 0.004)
    x += 0.22 * body
    # Tiny squeak of cold snow, higher on later variants.
    sq = bp(noise(rng, nsamp(0.06)), 2600.0 + 200 * variant, 5200.0) * decay_env(nsamp(0.06), 0.010, 0.002)
    add_at(x, nsamp(0.012), sq, 0.16)
    return fade(x, 1.0, 12.0)


def footstep_wood(variant):
    rng = rng_for("footstep_wood_%02d" % variant)
    dur = 0.22
    x = zeros(dur)
    base = 212.0 + 14.0 * variant
    modes = [1.0, 1.94, 2.86, 4.12, 5.9]
    amps = [1.0, 0.55, 0.38, 0.22, 0.12]
    taus = [0.075, 0.052, 0.036, 0.024, 0.016]
    knock = metal_clack(rng, dur, base, modes, amps, taus)
    x += knock * 1.0
    # Board thump below the hollow modes.
    x += 0.20 * sweep_sine(np.linspace(78.0, 60.0, nsamp(dur)), dur) * decay_env(nsamp(dur), 0.05, 0.002)
    # Heel contact tick.
    tick = hp(noise(rng, nsamp(0.012)), 1800.0) * decay_env(nsamp(0.012), 0.0016, 0.0003)
    add_at(x, 0, tick, 0.5)
    # Short hollow body resonance, slightly detuned for realism.
    hollow = bp(noise(rng, nsamp(dur)), 300.0, 900.0) * decay_env(nsamp(dur), 0.03, 0.002)
    x += 0.40 * hollow
    return fade(x, 0.8, 10.0)


def footstep_slate(variant):
    rng = rng_for("footstep_slate_%02d" % variant)
    dur = 0.20
    x = zeros(dur)
    # Sharp gritty tick.
    tick = hp(noise(rng, nsamp(0.010)), 3000.0 + 200 * variant) * decay_env(nsamp(0.010), 0.0011, 0.0002)
    add_at(x, 0, tick, 1.0)
    # Slate resonance ping.
    ping = metal_clack(rng, 0.06, 1180.0 + 90.0 * variant, [1.0, 2.31, 3.9], [1.0, 0.42, 0.2], [0.018, 0.011, 0.007])
    add_at(x, 0, ping, 0.55)
    # Grit: scattered small chips.
    for _ in range(22):
        start = rng.uniform(0.0, 0.060)
        g = grain(rng, rng.uniform(0.0015, 0.006),
                  rng.uniform(2600.0, 4600.0), rng.uniform(5500.0, 8500.0),
                  rng.uniform(0.0006, 0.0018))
        add_at(x, nsamp(start), g, rng.uniform(0.18, 0.75))
    # Small low body.
    x += 0.12 * sweep_sine(np.linspace(88.0, 62.0, nsamp(dur)), dur) * decay_env(nsamp(dur), 0.028, 0.002)
    return fade(x, 0.6, 8.0)


def footstep_ice(variant):
    rng = rng_for("footstep_ice_%02d" % variant)
    dur = 0.30
    x = zeros(dur)
    # Crackle: sparse hard impulses over the first 120 ms.
    count = 26 + 6 * variant
    for _ in range(count):
        start = rng.uniform(0.0, 0.12) ** 0.85 * 0.20
        amp = rng.uniform(0.08, 0.9) * (1.0 - start / 0.22)
        g = grain(rng, rng.uniform(0.0012, 0.005),
                  rng.uniform(2200.0, 4000.0), rng.uniform(6000.0, 10000.0),
                  rng.uniform(0.0005, 0.0016))
        add_at(x, nsamp(start), g, amp)
    # Low body under the crack.
    x += 0.5 * sweep_sine(np.linspace(80.0, 54.0, nsamp(dur)), dur) * decay_env(nsamp(dur), 0.045, 0.002)
    x += 0.3 * lp(noise(rng, nsamp(dur)), 300.0) * decay_env(nsamp(dur), 0.03, 0.003)
    # Thin ring of the ice sheet, starts after the crack.
    ring_t = np.arange(nsamp(0.24)) / SR
    ring = np.zeros(len(ring_t))
    for r, a, tau in zip([1.0, 1.62, 2.31, 3.44], [1.0, 0.55, 0.3, 0.16], [0.085, 0.06, 0.042, 0.028]):
        f = (2480.0 + 60.0 * variant) * r * (1.0 + rng.uniform(-0.003, 0.003))
        ring += a * np.sin(2.0 * np.pi * f * ring_t + rng.uniform(0.0, 6.28)) * np.exp(-ring_t / tau)
    add_at(x, nsamp(0.055), ring, 0.28)
    return fade(x, 0.6, 10.0)


def door_creak():
    rng = rng_for("door_creak_01")
    dur = 1.60
    n = nsamp(dur)
    t = np.arange(n) / SR
    prog = np.clip(t / dur, 0.0, 1.0)
    # Stick-slip rate: rises through the swing, then falls as the hinge binds.
    f0 = 92.0 + 126.0 * np.sin(np.pi * prog) ** 0.75
    phase = 2.0 * np.pi * np.cumsum(f0) / SR
    body = np.zeros(n)
    for k, a in zip([1.0, 2.03, 3.11, 4.37, 5.92], [1.0, 0.55, 0.34, 0.20, 0.11]):
        body += a * np.sin(k * phase + rng.uniform(0.0, 2.0 * np.pi))
    # Stick-slip amplitude modulation gives the grinding texture.
    stick = smooth_noise(rng, n, 190.0)
    stick = 0.35 + 0.65 * stick
    body *= stick
    # Dry hinge noise bed, same modulation.
    bed = bp(noise(rng, n), 900.0, 3600.0) * stick
    x = 0.85 * body + 0.18 * bed
    # Slow envelope: ease in, hold, release.
    env = np.clip(t / 0.22, 0.0, 1.0) ** 1.4
    env *= np.clip((dur - t) / 0.42, 0.0, 1.0) ** 1.2
    env *= 0.85 + 0.15 * smooth_noise(rng, n, 6.0)
    x *= env
    return fade(x, 3.0, 20.0)


def latch_bolt():
    rng = rng_for("latch_bolt")
    dur = 0.45
    n = nsamp(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    # Iron bolt sliding in the keeper: friction bursts, 0 - 0.30 s.
    slide_len = nsamp(0.30)
    slide = bp(noise(rng, slide_len), 700.0, 6500.0)
    burst = smooth_noise(rng, slide_len, 70.0) ** 1.6
    slide *= 0.15 + 0.85 * burst
    slide *= np.clip(np.arange(slide_len) / (0.02 * SR), 0.0, 1.0)
    x[:slide_len] += 0.55 * slide
    # Scrape tone of the bolt on iron.
    scrape_f = np.linspace(320.0, 470.0, slide_len)
    scrape = np.sin(2.0 * np.pi * np.cumsum(scrape_f) / SR) * burst * 0.10
    x[:slide_len] += scrape
    # Metal clack as the bolt seats.
    clack = metal_clack(rng, 0.16, 1240.0, [1.0, 1.51, 2.13, 2.74, 3.81],
                        [1.0, 0.7, 0.45, 0.3, 0.18], [0.030, 0.022, 0.016, 0.011, 0.007])
    add_at(x, nsamp(0.295), clack, 1.0)
    add_at(x, nsamp(0.295), hp(noise(rng, nsamp(0.006)), 2500.0) * decay_env(nsamp(0.006), 0.0009, 0.0002), 0.6)
    # Small settle click a moment later.
    settle = metal_clack(rng, 0.09, 1680.0, [1.0, 1.83, 2.92], [1.0, 0.5, 0.25], [0.018, 0.012, 0.008])
    add_at(x, nsamp(0.355), settle, 0.35)
    # Bolt thud into the wood frame.
    x += 0.35 * sweep_sine(np.linspace(96.0, 62.0, n), dur) * decay_env(n, 0.06, 0.004)
    x *= 0.6 + 0.4 * np.clip(1.0 - t / dur, 0.0, 1.0) ** 0.5
    return fade(x, 1.0, 15.0)


def wind_gust():
    rng = rng_for("wind_gust_01")
    dur = 2.50
    n = nsamp(dur)
    t = np.arange(n) / SR
    prog = np.clip(t / dur, 0.0, 1.0)
    # Gust envelope: slow swell, faster collapse.
    env = np.where(prog < 0.62,
                   (prog / 0.62) ** 1.7,
                   np.clip((1.0 - prog) / 0.38, 0.0, 1.0) ** 1.5)
    env = env * (0.75 + 0.25 * smooth_noise(rng, n, 5.0))
    # Noise bed, cutoff opens as the gust builds.
    src = noise(rng, n)
    low_band = lp(src, 420.0) * 1.0
    mid_band = bp(src, 400.0, 1800.0) * 0.55
    high_band = bp(src, 1600.0, 5200.0) * 0.16
    opening = np.clip(prog / 0.62, 0.0, 1.0) ** 1.2
    bed = low_band * (1.0 - 0.35 * opening) + (mid_band + high_band) * opening
    # Resonant whistle as the air crosses the eaves.
    f_w = 520.0 + 340.0 * opening + 18.0 * lp(noise(rng, n), 3.0)
    whistle = np.sin(2.0 * np.pi * np.cumsum(f_w) / SR) * (0.12 * opening)
    x = (bed + whistle) * env
    return fade(x, 30.0, 60.0)


def chai_pour():
    rng = rng_for("chai_pour")
    dur = 1.20
    n = nsamp(dur)
    t = np.arange(n) / SR
    prog = np.clip(t / dur, 0.0, 1.0)
    x = np.zeros(n)
    # Bubbles: short gliding tones, each higher than the last.
    count = 46
    for i in range(count):
        start = rng.uniform(0.0, dur - 0.12) ** 0.9 * (dur - 0.10)
        gl = rng.uniform(0.020, 0.075)
        m = nsamp(gl)
        f_lo = 330.0 + 780.0 * (start / dur) + rng.uniform(-60.0, 60.0)
        f_hi = f_lo * rng.uniform(1.6, 2.8)
        bub = sweep_sine(np.linspace(f_lo, f_hi, m), gl) * decay_env(m, gl * 0.32, 0.0015)
        add_at(x, nsamp(start), bub, rng.uniform(0.12, 0.55) * (1.0 - 0.35 * prog[int(start * SR)]))
    # Liquid flow bed, resonance rises across the pour.
    flow = bp(noise(rng, n), 900.0, 4800.0)
    flow *= 0.35 + 0.65 * smooth_noise(rng, n, 22.0)
    x += 0.30 * flow * np.clip(t / 0.06, 0.0, 1.0)
    # Rising resonance of the vessel filling up.
    f_r = np.linspace(430.0, 1380.0, n)
    res = np.sin(2.0 * np.pi * np.cumsum(f_r) / SR) * 0.10
    res *= np.clip(t / 0.18, 0.0, 1.0) * np.clip((dur - t) / 0.30, 0.0, 1.0)
    x += res
    # Cup set down at the tail.
    x += 0.18 * sweep_sine(np.linspace(120.0, 90.0, n), dur) * decay_env(n, 0.05, 0.003)
    env = np.clip(t / 0.05, 0.0, 1.0) * np.clip((dur - t) / 0.22, 0.0, 1.0) ** 1.3
    x *= env
    return fade(x, 2.0, 25.0)


def bell_single():
    rng = rng_for("bell_single")
    dur = 2.00
    n = nsamp(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    f0 = 784.0
    ratios = [1.0, 2.74, 5.19, 8.42, 11.87, 15.62]
    amps = [1.0, 0.62, 0.42, 0.26, 0.16, 0.09]
    taus = [0.60, 0.42, 0.28, 0.18, 0.12, 0.08]
    for r, a, tau in zip(ratios, amps, taus):
        f = f0 * r
        # Two slightly detuned partials give the slow shimmer of struck bronze.
        for det in (-0.55, 0.55):
            ph = rng.uniform(0.0, 2.0 * np.pi)
            x += 0.5 * a * np.sin(2.0 * np.pi * (f + det) * t + ph) * np.exp(-t / tau)
    # Strike transient.
    strike = bp(noise(rng, nsamp(0.010)), 2200.0, 9000.0) * decay_env(nsamp(0.010), 0.0012, 0.0002)
    add_at(x, 0, strike, 0.35)
    x *= np.clip(t / 0.0015, 0.0, 1.0)
    return fade(x, 0.5, 40.0)


def cloth_rustle():
    rng = rng_for("cloth_rustle")
    dur = 0.60
    n = nsamp(dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for _ in range(170):
        start = rng.uniform(0.0, dur - 0.01)
        g = grain(rng, rng.uniform(0.0018, 0.008),
                  rng.uniform(1500.0, 3500.0), rng.uniform(5000.0, 8500.0),
                  rng.uniform(0.0007, 0.0022))
        add_at(x, nsamp(start), g, rng.uniform(0.05, 0.55))
    # Overall fabric movement envelope with two overlapping swells.
    env = np.zeros(n)
    for centre, width in ((0.22, 0.16), (0.42, 0.20)):
        env += np.exp(-0.5 * ((t - centre) / width) ** 2)
    env /= env.max()
    env *= 0.65 + 0.35 * smooth_noise(rng, n, 45.0)
    x *= env
    x += 0.06 * bp(noise(rng, n), 600.0, 1800.0) * env
    return fade(x, 2.0, 12.0)


def breath_cold():
    rng = rng_for("breath_cold")
    dur = 1.10
    n = nsamp(dur)
    t = np.arange(n) / SR
    src = noise(rng, n)
    # Chest band and air band.
    chest = bp(src, 180.0, 700.0) * 0.55
    air = bp(src, 600.0, 2600.0) * 1.0
    hiss = bp(src, 2500.0, 6000.0) * 0.12
    # Shiver: faint tremolo with jittered rate.
    jitter = lp(noise(rng, n), 3.0)
    jitter = jitter / (np.max(np.abs(jitter)) + 1e-12)
    rate = 7.6 + 1.4 * jitter
    trem = 1.0 - 0.14 * (0.5 + 0.5 * np.sin(2.0 * np.pi * np.cumsum(rate) / SR))
    x = (chest + air * trem + hiss * trem)
    # Exhale envelope: quick onset, long release.
    env = np.where(t < 0.07, (t / 0.07) ** 1.4, np.exp(-(t - 0.07) / 0.40))
    env *= np.clip((dur - t) / 0.18, 0.0, 1.0)
    x *= env
    return fade(x, 4.0, 20.0)


# --------------------------------------------------------------------------
# seamless loops
# --------------------------------------------------------------------------
def bukhari_fire_loop():
    rng = rng_for("bukhari_fire_loop")
    dur = 4.00
    xf = nsamp(LOOP_XFADE_MS / 1000.0)
    n = nsamp(dur)
    total = n + xf
    t = np.arange(total) / SR
    # Low roar: brown-ish noise, low passed, with a slow breathing modulation.
    src = noise(rng, total)
    brown = np.cumsum(src)
    brown = hp(brown, 22.0)
    roar = lp(brown, 520.0)
    roar = roar / (np.max(np.abs(roar)) + 1e-12)
    rumble = lp(noise(rng, total), 90.0)
    rumble = rumble / (np.max(np.abs(rumble)) + 1e-12)
    breath = 0.55 + 0.45 * smooth_noise(rng, total, 0.9)
    x = (0.70 * roar + 0.40 * rumble) * breath
    # Crackles: random pops with fast decays, weighted toward a hot spot.
    count = 120
    for _ in range(count):
        start = rng.uniform(0.0, dur)
        g = grain(rng, rng.uniform(0.003, 0.014),
                  rng.uniform(1100.0, 2600.0), rng.uniform(3000.0, 7000.0),
                  rng.uniform(0.0006, 0.0030))
        amp = rng.uniform(0.10, 1.00) ** 1.25
        add_at(x, nsamp(start), g, amp)
        if rng.random() < 0.22:
            add_at(x, nsamp(start + rng.uniform(0.004, 0.02)), g * 0.6, amp * 0.6)
    # Ember ticks: very short high clicks.
    for _ in range(40):
        start = rng.uniform(0.0, dur)
        g = hp(noise(rng, nsamp(0.0015)), 4500.0) * decay_env(nsamp(0.0015), 0.0004, 0.0001)
        add_at(x, nsamp(start), g, rng.uniform(0.05, 0.35))
    x = hp(x, 20.0)
    return wrap_xfade(x, n, xf)


def wind_loop():
    rng = rng_for("wind_loop")
    dur = 6.00
    xf = nsamp(LOOP_XFADE_MS / 1000.0)
    n = nsamp(dur)
    total = n + xf
    t = np.arange(total) / SR
    src = noise(rng, total)
    low = lp(src, 380.0)
    mid = bp(src, 350.0, 1400.0)
    high = bp(src, 1300.0, 4200.0)
    # Slow amplitude modulation, several seconds per cycle.
    slow = smooth_noise(rng, total, 0.55)
    slow = 0.30 + 0.70 * slow
    faster = 0.75 + 0.25 * smooth_noise(rng, total, 2.2)
    bed = (low * 1.0 + mid * 0.45 * slow + high * 0.18 * slow * faster)
    # Distant thin whistle drifting with the gust.
    f_w = 430.0 + 260.0 * smooth_noise(rng, total, 0.7) + 9.0 * lp(noise(rng, total), 4.0)
    whistle = np.sin(2.0 * np.pi * np.cumsum(f_w) / SR) * (0.10 * slow ** 2)
    x = (bed + whistle) * slow
    # Keep the crossfade region decorrelated from the head.
    return wrap_xfade(x, n, xf)


def radio_static_loop():
    rng = rng_for("radio_static_loop")
    dur = 3.00
    xf = nsamp(LOOP_XFADE_MS / 1000.0)
    n = nsamp(dur)
    total = n + xf
    src = noise(rng, total)
    # Band limit hard to 300-3400 Hz (telephony / shortwave band).
    band = bp(src, 300.0, 3400.0, order=4)
    band = bp(band, 300.0, 3400.0, order=4)
    band = band / (np.max(np.abs(band)) + 1e-12)
    # Carrier flutter and slow signal drift.
    flutter = 1.0 - 0.18 * (0.5 + 0.5 * np.sin(2.0 * np.pi * 52.0 * np.arange(total) / SR))
    drift = 0.55 + 0.45 * smooth_noise(rng, total, 1.4)
    x = band * flutter * drift
    # Sparse crackle bursts.
    for _ in range(18):
        start = rng.uniform(0.0, dur)
        g = bp(noise(rng, nsamp(rng.uniform(0.002, 0.010))), 400.0, 5000.0)
        g *= decay_env(len(g), 0.0015, 0.0002)
        add_at(x, nsamp(start), g, rng.uniform(0.1, 0.6))
    return wrap_xfade(x, n, xf)


# --------------------------------------------------------------------------
# registry and writer
# --------------------------------------------------------------------------
def build_specs():
    specs = []
    for v in (1, 2, 3):
        specs.append(("footstep_snow_%02d.wav" % v, lambda v=v: footstep_snow(v), False))
    for v in (1, 2):
        specs.append(("footstep_wood_%02d.wav" % v, lambda v=v: footstep_wood(v), False))
    for v in (1, 2):
        specs.append(("footstep_slate_%02d.wav" % v, lambda v=v: footstep_slate(v), False))
    for v in (1, 2):
        specs.append(("footstep_ice_%02d.wav" % v, lambda v=v: footstep_ice(v), False))
    specs.append(("door_creak_01.wav", door_creak, False))
    specs.append(("latch_bolt.wav", latch_bolt, False))
    specs.append(("bukhari_fire_loop.wav", bukhari_fire_loop, True))
    specs.append(("wind_loop.wav", wind_loop, True))
    specs.append(("wind_gust_01.wav", wind_gust, False))
    specs.append(("radio_static_loop.wav", radio_static_loop, True))
    specs.append(("chai_pour.wav", chai_pour, False))
    specs.append(("bell_single.wav", bell_single, False))
    specs.append(("cloth_rustle.wav", cloth_rustle, False))
    specs.append(("breath_cold.wav", breath_cold, False))
    return specs


def write_wav(path, x):
    """Peak normalise already applied. Quantise, write, return (peak_db, bytes)."""
    x = np.nan_to_num(x, nan=0.0, posinf=0.0, neginf=0.0)
    scale = 32767.0
    data = np.clip(np.round(x * scale), -32768.0, 32767.0).astype(np.int16)
    wavfile.write(path, SR, data)
    peak = float(np.max(np.abs(data))) if len(data) else 0.0
    peak_db = 20.0 * math.log10(peak / (scale + 1.0)) if peak > 0 else -math.inf
    size = os.path.getsize(path)
    return peak_db, size


def main(argv):
    out_dir = argv[1] if len(argv) > 1 else os.path.join("build", "audio")
    out_dir = os.path.abspath(out_dir)
    os.makedirs(out_dir, exist_ok=True)

    started = time.time()
    rows = []
    for name, fn, is_loop in build_specs():
        x = np.asarray(fn(), dtype=np.float64)
        x = np.nan_to_num(x, nan=0.0, posinf=0.0, neginf=0.0)
        x = normalise(x, LOOP_PEAK_DB if is_loop else SFX_PEAK_DB)
        path = os.path.join(out_dir, name)
        peak_db, size = write_wav(path, x)
        rows.append((name, len(x) / float(SR), peak_db, size / 1024.0, is_loop))
    elapsed = time.time() - started

    hdr = ("%-24s %9s %10s %9s" % ("FILE", "DURATION", "PEAK dBFS", "SIZE KB"))
    print("Chhalawa foley manifest  |  %d Hz mono  |  %d-bit PCM  |  %d files"
          % (SR, BITS, len(rows)))
    print("-" * len(hdr))
    print(hdr)
    print("-" * len(hdr))
    for name, dur, peak_db, kb, is_loop in rows:
        tag = " loop" if is_loop else ""
        print("%-24s %8.2fs %9.2f %9.1f%s" % (name, dur, peak_db, kb, tag))
    print("-" * len(hdr))
    print("Total %.2f s of audio in %.2f s wall clock." % (sum(r[1] for r in rows), elapsed))
    print("Output: %s" % out_dir)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
