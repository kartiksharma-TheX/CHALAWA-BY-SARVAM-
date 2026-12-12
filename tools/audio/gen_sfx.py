#!/usr/bin/env python3
"""54 horror sound effects for CHHALAWA, synthesised. Deterministic per name."""
import argparse, hashlib, os, wave
import numpy as np
from scipy import signal

SR = 48000

def seed_for(n): return int(hashlib.sha256(n.encode()).hexdigest()[:8], 16)

def noise(dur, seed, colour="white"):
    rng = np.random.default_rng(seed)
    x = rng.standard_normal(int(dur * SR)).astype(np.float32)
    if colour == "pink":
        b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
        a = [1, -2.494956002, 2.017265875, -0.522189400]
        x = signal.lfilter(b, a, x).astype(np.float32)
    elif colour == "brown":
        x = np.cumsum(x); x -= x.mean(); x /= (np.abs(x).max() + 1e-9)
    return x

def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [max(0.001, lo/(SR/2)), min(0.99, hi/(SR/2))], "band")
    return signal.lfilter(b, a, x).astype(np.float32)

def lp(x, hz, order=4):
    b, a = signal.butter(order, min(0.99, hz/(SR/2)), "low")
    return signal.lfilter(b, a, x).astype(np.float32)

def hp(x, hz, order=2):
    b, a = signal.butter(order, max(0.001, hz/(SR/2)), "high")
    return signal.lfilter(b, a, x).astype(np.float32)

def decay(n, rate): return np.exp(-rate * np.linspace(0, 1, n)).astype(np.float32)

def modal(freq, dur, seed, partials=((1,1),(2.76,.5),(5.4,.28)), rate=4.0):
    n = int(dur*SR); t = np.arange(n, dtype=np.float32)/SR
    out = np.zeros(n, dtype=np.float32)
    for r, a in partials:
        out += a*np.sin(2*np.pi*freq*r*t + (seed % 97)) * decay(n, rate*r*0.4)
    return out.astype(np.float32)

def thump(freq, dur, seed):
    n = int(dur*SR); t = np.arange(n, dtype=np.float32)/SR
    body = np.sin(2*np.pi*freq*t*np.exp(-t*6)).astype(np.float32) * decay(n, 9)
    click = hp(noise(dur, seed), 900) * decay(n, 40) * 0.3
    return body + click

def creak(dur, seed, f0=180, f1=90):
    """Stick-slip hinge: filtered noise with a wandering resonant frequency."""
    n = int(dur*SR); t = np.arange(n, dtype=np.float32)/SR
    carrier = noise(dur, seed, "pink")
    wobble = f0 + (f1-f0)*(t/dur) + 25*np.sin(2*np.pi*3.1*t)
    out = np.zeros(n, dtype=np.float32)
    seg = max(1, n//24)
    for i in range(0, n-seg, seg):
        centre = float(wobble[i])
        out[i:i+seg] = bp(carrier[i:i+seg], centre*0.7, centre*1.4)
    grain = 0.5 + 0.5*np.abs(np.sin(2*np.pi*(6+3*np.sin(2*np.pi*0.7*t))*t))
    return (out*grain).astype(np.float32)

def whisper(dur, seed, f_lo=600, f_hi=2600):
    """Formant-shaped noise with syllable-rate amplitude: reads as speech without words."""
    n = int(dur*SR); t = np.arange(n, dtype=np.float32)/SR
    x = bp(noise(dur, seed, "white"), f_lo, f_hi)
    syl = 0.5 + 0.5*np.sin(2*np.pi*(3.4+0.6*np.sin(2*np.pi*0.5*t))*t)
    return (x*syl).astype(np.float32)

def build(name, seed):
    if name.startswith("whisper_female"):
        d = 2.2; return whisper(d, seed, 700, 3200) * decay(int(d*SR), 1.2) * 0.6
    if name == "whisper_chorus":
        d = 4.0; x = np.zeros(int(d*SR), dtype=np.float32)
        for k in range(4):
            w = whisper(d, seed+k, 500+200*k, 2400+400*k)
            x += np.concatenate([np.zeros(k*SR//8, dtype=np.float32), w])[:len(x)] * 0.25
        return x
    if name == "entity_breath":
        d = 2.6; x = bp(noise(d, seed, "pink"), 180, 900)
        return (x*decay(int(d*SR), 1.1)).astype(np.float32)
    if name == "entity_scrape":
        d = 1.8; x = bp(noise(d, seed, "white"), 1200, 6000)
        grain = 0.35+0.65*np.abs(np.sin(2*np.pi*17*np.arange(len(x))/SR))
        return (x*grain*decay(len(x), 1.6)).astype(np.float32)
    if name.startswith("knock_wood"):
        d = 0.35; return thump(120, d, seed)*0.9 + modal(220, d, seed, ((1,1),(2.2,.4)), 12)*0.3
    if name.startswith("door_creak"):
        d = 1.9; return creak(d, seed, 200, 110)*0.8
    if name.startswith("wood_break"):
        d = 0.6; x = bp(noise(d, seed, "white"), 300, 5000)
        return (x*decay(len(x), 12) + thump(90, d, seed)*0.5).astype(np.float32)
    if name == "latch_02":
        d = 0.4; return bp(noise(d, seed), 1500, 7000)*decay(int(d*SR), 14)*0.7
    if name == "chain_rattle":
        d = 1.2; x = np.zeros(int(d*SR), dtype=np.float32); rng = np.random.default_rng(seed)
        for _ in range(18):
            i = int(rng.integers(0, len(x)-SR//10)); c = modal(rng.uniform(1800,4200), 0.08, int(rng.integers(999)), ((1,1),(3.1,.4)), 30)
            n = min(len(c), len(x)-i); x[i:i+n] += c[:n]*0.35
        return x
    if name == "copper_pot":
        d = 0.9; return modal(520, d, seed, ((1,1),(2.7,.6),(4.3,.3),(6.8,.15)), 6)*0.8
    if name == "glass_clink":
        d = 0.5; return modal(2400, d, seed, ((1,1),(2.9,.5),(5.1,.25)), 12)*0.6
    if name == "switch_click":
        d = 0.09; return hp(noise(d, seed), 2500)*decay(int(d*SR), 60)*0.8
    if name == "bukhari_lid":
        d = 0.7; return bp(noise(d, seed), 700, 4000)*decay(int(d*SR), 10)*0.6 + thump(140, d, seed)*0.4
    if name.startswith("bell_temple"):
        d = 3.0; return modal(660, d, seed, ((1,1),(2.76,.5),(5.4,.28),(8.9,.15)), 2.0)*0.8
    if name == "bell_far":
        d = 4.5; x = modal(520, d, seed, ((1,1),(2.7,.4),(5.1,.2)), 1.2)*0.5
        return lp(x, 2000)
    if name.startswith("wind_gust"):
        d = 3.2; x = bp(noise(d, seed, "pink"), 200, 2200)
        swell = np.sin(np.linspace(0, np.pi, len(x)))**2
        return (x*swell).astype(np.float32)*0.9
    if name.startswith("ice_crack"):
        d = 1.1; x = np.zeros(int(d*SR), dtype=np.float32); rng = np.random.default_rng(seed)
        for _ in range(7):
            i = int(rng.integers(0, len(x)-SR//8)); c = hp(noise(0.06, int(rng.integers(999))), 2000)*decay(int(0.06*SR), 50)
            n = min(len(c), len(x)-i); x[i:i+n] += c[:n]*rng.uniform(0.3, 0.9)
        x += lp(noise(d, seed+3, "brown"), 200)*decay(len(x), 3)*0.5
        return x
    if name == "snow_step_deep":
        d = 0.45; x = bp(noise(d, seed), 250, 2600); return (x*decay(len(x), 9)).astype(np.float32)
    if name == "snow_avalanche_far":
        d = 6.0; x = lp(noise(d, seed, "brown"), 300)
        swell = np.sin(np.linspace(0, np.pi, len(x)))**1.5
        return lp((x*swell).astype(np.float32), 600)*0.9
    if name.startswith("breath_shiver"):
        d = 1.6; x = bp(noise(d, seed, "pink"), 300, 1400)
        trem = 0.6+0.4*np.sin(2*np.pi*9*np.arange(len(x))/SR)
        return (x*trem*decay(len(x), 2.0)).astype(np.float32)
    if name == "heartbeat_slow":
        d = 2.4; x = np.zeros(int(d*SR), dtype=np.float32)
        for i, at in enumerate((0.0, 0.35, 1.2, 1.55)):
            b = thump(55, 0.35, seed+i); j = int(at*SR); n = min(len(b), len(x)-j)
            if n > 0: x[j:j+n] += b[:n]*(0.9 if i % 2 == 0 else 0.6)
        return x
    if name == "heartbeat_fast":
        d = 2.0; x = np.zeros(int(d*SR), dtype=np.float32)
        for i in range(8):
            at = i*0.24; b = thump(62, 0.28, seed+i); j = int(at*SR); n = min(len(b), len(x)-j)
            if n > 0: x[j:j+n] += b[:n]*0.8
        return x
    if name.startswith("radio_tune"):
        d = 1.6; x = bp(noise(d, seed, "white"), 300, 3400)
        sweep = np.abs(np.sin(np.linspace(0, 3*np.pi, len(x))))
        return (x*sweep).astype(np.float32)*0.8
    if name == "radio_whistle":
        d = 2.2; t = np.arange(int(d*SR))/SR
        f = 900 + 300*np.sin(2*np.pi*0.6*t) + 80*np.sin(2*np.pi*7*t)
        x = np.sin(2*np.pi*np.cumsum(f)/SR).astype(np.float32)
        return (x*decay(len(x), 1.4)*0.5).astype(np.float32)
    if name == "tape_insert":
        d = 0.9; x = bp(noise(d, seed), 400, 5000)*decay(int(d*SR), 5)*0.5
        return x + thump(180, d, seed)*0.5
    if name == "tape_rewind":
        d = 2.4; x = bp(noise(d, seed, "white"), 800, 7000)
        grain = 0.4+0.6*np.abs(np.sin(2*np.pi*45*np.arange(len(x))/SR))
        return (x*grain*0.5).astype(np.float32)
    if name == "paper_turn":
        d = 0.5; x = hp(noise(d, seed, "white"), 3000)
        return (x*decay(len(x), 18)).astype(np.float32)*0.7
    if name == "cloth_rustle_02":
        d = 0.8; x = bp(noise(d, seed, "pink"), 800, 5000)
        return (x*(0.5+0.5*np.sin(2*np.pi*13*np.arange(len(x))/SR))*decay(len(x), 6)).astype(np.float32)
    if name == "phone_vibrate":
        d = 1.2; x = lp(noise(d, seed, "brown"), 220)
        buzz = np.sign(np.sin(2*np.pi*180*np.arange(len(x))/SR))*0.3
        return ((x*0.6 + buzz)*decay(len(x), 3)).astype(np.float32)
    if name == "phone_ring_old":
        d = 3.0; t = np.arange(int(d*SR))/SR
        ring = (np.sin(2*np.pi*440*t) + np.sin(2*np.pi*480*t)).astype(np.float32)
        gate = ((t % 2.0) < 1.1).astype(np.float32)
        return (ring*gate*0.35).astype(np.float32)
    if name == "fire_crackle_burst":
        d = 1.6; x = lp(noise(d, seed, "brown"), 400)*0.3
        rng = np.random.default_rng(seed)
        for _ in range(22):
            i = int(rng.integers(0, len(x)-SR//20)); c = hp(noise(0.03, int(rng.integers(999))), 1500)*decay(int(0.03*SR), 60)
            n = min(len(c), len(x)-i); x[i:i+n] += c[:n]*rng.uniform(0.2, 0.8)
        return x
    if name == "water_drip":
        d = 1.0; t = np.arange(int(d*SR))/SR
        x = np.sin(2*np.pi*1400*t*np.exp(-t*8)).astype(np.float32)*decay(int(d*SR), 14)
        return x*0.6
    if name == "fuse_spark":
        d = 0.8; x = hp(noise(d, seed, "white"), 4000)
        rng = np.random.default_rng(seed)
        gate = (rng.random(len(x)) > 0.985).astype(np.float32)
        return (x*gate*3.0).astype(np.float32)
    if name == "stone_slide":
        d = 1.8; x = lp(noise(d, seed, "brown"), 500)
        return (x*decay(len(x), 2.5)).astype(np.float32)
    if name == "owl_distant":
        d = 1.8; t = np.arange(int(d*SR))/SR
        f = 380*(1+0.06*np.sin(2*np.pi*6*t))
        x = np.sin(2*np.pi*np.cumsum(f)/SR).astype(np.float32)
        gate = ((t > 0.1) & (t < 0.6) | (t > 0.8) & (t < 1.3)).astype(np.float32)
        return lp((x*gate*0.3).astype(np.float32), 1200)
    if name.startswith("dog_bark"):
        d = 0.7; x = thump(180, d, seed)*0.5 + bp(noise(d, seed, "pink"), 300, 1800)*decay(int(d*SR), 8)*0.5
        return lp(x.astype(np.float32), 2500 if name.endswith("far") else 6000)
    if name == "crow_flap":
        d = 1.0; x = np.zeros(int(d*SR), dtype=np.float32); rng = np.random.default_rng(seed)
        for k in range(6):
            i = int(k*0.15*SR); c = bp(noise(0.12, int(rng.integers(999))), 400, 2500)*decay(int(0.12*SR), 12)
            n = min(len(c), len(x)-i)
            if n > 0: x[i:i+n] += c[:n]*0.6
        return x
    if name == "silence_thump":
        d = 0.9; return thump(42, d, seed)*0.9
    if name == "entity_scream_soft":
        d = 2.2; t = np.arange(int(d*SR))/SR
        f = 220 + 120*np.sin(2*np.pi*0.8*t) - 60*(t/d)
        x = np.sin(2*np.pi*np.cumsum(f)/SR) + 0.5*np.sin(2*np.pi*np.cumsum(f*2.02)/SR)
        x = lp(x.astype(np.float32), 1800)
        return (x*decay(len(x), 2.2)*0.5).astype(np.float32)
    if name == "shutter_metal":
        d = 1.4; x = bp(noise(d, seed), 600, 6000)*decay(int(d*SR), 4)
        return (x + modal(320, d, seed, ((1,1),(2.4,.4)), 5)*0.3).astype(np.float32)
    raise SystemExit(f"unknown sfx: {name}")

SFX = ["whisper_female_01","whisper_female_02","whisper_female_03","whisper_chorus",
       "entity_breath","entity_scrape",
       "knock_wood_01","knock_wood_02","knock_wood_03",
       "door_creak_02","door_creak_03","door_creak_04",
       "wood_break_01","wood_break_02",
       "latch_02","chain_rattle","copper_pot","glass_clink","switch_click","bukhari_lid",
       "bell_temple_02","bell_temple_03","bell_far",
       "wind_gust_02","wind_gust_03","ice_crack_01","ice_crack_02","ice_crack_03",
       "snow_step_deep","snow_avalanche_far",
       "breath_shiver_01","breath_shiver_02","heartbeat_slow","heartbeat_fast",
       "radio_tune_01","radio_tune_02","radio_whistle","tape_insert","tape_rewind",
       "paper_turn","cloth_rustle_02","phone_vibrate","phone_ring_old",
       "fire_crackle_burst","water_drip","fuse_spark","stone_slide",
       "owl_distant","dog_bark_far","dog_bark_near","crow_flap",
       "silence_thump","entity_scream_soft","shutter_metal"]

def write(path, x):
    peak = np.abs(x).max() or 1.0
    pcm = np.clip(x / peak * 0.708, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("outdir"); a = ap.parse_args()
    os.makedirs(a.outdir, exist_ok=True)
    total = 0
    for name in SFX:
        x = build(name, seed_for(name))
        path = os.path.join(a.outdir, f"{name}.wav")
        write(path, x)
        s = os.path.getsize(path); total += s
        print(f"  {name:22s} {len(x)/SR:5.2f}s {s/1024:6.1f} KB")
    print(f"\n{len(SFX)} sfx, {total/1048576:.1f} MB")

if __name__ == "__main__":
    main()
