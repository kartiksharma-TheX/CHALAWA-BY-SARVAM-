#!/usr/bin/env python3
"""Procedural PBR texture sets for CHHALAWA.

Real maps, not filler: fractal noise shaped per material, then baked into
albedo / normal / ORM / height. Deterministic per material name, so reruns
produce byte-identical files.

    python3 tools/art/gen_pbr.py <outdir> [--res 2048] [--materials stone,timber]
"""
import argparse, hashlib, json, os
import numpy as np
from scipy import ndimage
from PIL import Image

def seed_for(name):
    return int(hashlib.sha256(name.encode()).hexdigest()[:8], 16)

def fbm(shape, seed, octaves=5, persistence=0.55, lacunarity=2.1):
    rng = np.random.default_rng(seed)
    out = np.zeros(shape, dtype=np.float32)
    amp, total, freq = 1.0, 0.0, 4
    for _ in range(octaves):
        base = rng.random((freq, freq)).astype(np.float32)
        up = ndimage.zoom(base, (shape[0] / freq, shape[1] / freq), order=3)[:shape[0], :shape[1]]
        out += amp * up
        total += amp
        amp *= persistence
        freq = int(freq * lacunarity)
    out /= total
    return (out - out.min()) / (np.ptp(out) + 1e-6)

def worley(shape, seed, cells=12):
    rng = np.random.default_rng(seed)
    pts = rng.random((cells, cells, 2))
    gy, gx = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    gy = (gy / shape[0] * cells) % 1.0
    gx = (gx / shape[1] * cells) % 1.0
    best = np.full(shape, 9.0, dtype=np.float32)
    for y in range(cells):
        for x in range(cells):
            dy = np.minimum(np.abs(gy - pts[y, x, 0]), 1 - np.abs(gy - pts[y, x, 0]))
            dx = np.minimum(np.abs(gx - pts[y, x, 1]), 1 - np.abs(gx - pts[y, x, 1]))
            d = np.sqrt(dy * dy + dx * dx)
            best = np.minimum(best, d)
    return (best - best.min()) / (np.ptp(best) + 1e-6)

MATERIALS = {
    # name: (base rgb, roughness, metallic, pattern)
    "stone_rubble":   ((0.42, 0.40, 0.37), 0.90, 0.0, "rubble"),
    "timber_deodar":  ((0.31, 0.22, 0.15), 0.70, 0.0, "grain"),
    "slate_roof":     ((0.26, 0.27, 0.29), 0.80, 0.0, "rubble"),
    "snow_deep":      ((0.88, 0.90, 0.94), 0.85, 0.0, "drift"),
    "plaster_mud":    ((0.55, 0.49, 0.42), 0.88, 0.0, "grain"),
    "iron_latch":     ((0.22, 0.21, 0.20), 0.45, 0.9, "metal"),
    "copper_utensil": ((0.62, 0.40, 0.24), 0.35, 1.0, "metal"),
    "wool_rug":       ((0.38, 0.20, 0.18), 0.95, 0.0, "weave"),
    # --- Chapter 2: mansion interior -------------------------------------
    "oak_floor":      ((0.30, 0.21, 0.14), 0.62, 0.0, "grain"),
    "pine_plank":     ((0.38, 0.28, 0.18), 0.70, 0.0, "grain"),
    "brass_fitting":  ((0.55, 0.44, 0.20), 0.32, 1.0, "metal"),
    "iron_hinge":     ((0.18, 0.17, 0.16), 0.50, 0.9, "metal"),
    "lime_plaster":   ((0.72, 0.69, 0.63), 0.92, 0.0, "grain"),
    "mud_daub":       ((0.46, 0.38, 0.29), 0.95, 0.0, "rubble"),
    # --- Chapter 3: 2021 memory ------------------------------------------
    "worn_rug_red":   ((0.42, 0.16, 0.14), 0.96, 0.0, "weave"),
    "wool_blanket":   ((0.34, 0.30, 0.26), 0.97, 0.0, "weave"),
    "brass_lamp":     ((0.58, 0.46, 0.22), 0.38, 1.0, "metal"),
    "glass_pane":     ((0.62, 0.68, 0.72), 0.12, 0.0, "drift"),
    # --- Chapter 4: the hunt ---------------------------------------------
    "frozen_wood":    ((0.28, 0.24, 0.22), 0.66, 0.0, "grain"),
    "frost_stone":    ((0.52, 0.55, 0.60), 0.74, 0.0, "rubble"),
    "rust_iron":      ((0.36, 0.20, 0.12), 0.78, 0.7, "metal"),
    "soot_plaster":   ((0.22, 0.20, 0.19), 0.90, 0.0, "grain"),
    # --- Chapter 5: the Obri ---------------------------------------------
    "cellar_stone":   ((0.30, 0.29, 0.27), 0.93, 0.0, "rubble"),
    "wet_stone":      ((0.24, 0.25, 0.26), 0.35, 0.0, "rubble"),
    "ice_sheet":      ((0.74, 0.82, 0.88), 0.08, 0.0, "drift"),
    "packed_snow":    ((0.84, 0.87, 0.91), 0.88, 0.0, "drift"),
    # --- shared kit ------------------------------------------------------
    "deodar_bark":    ((0.26, 0.18, 0.13), 0.88, 0.0, "grain"),
    "slate_wet":      ((0.20, 0.21, 0.23), 0.55, 0.0, "rubble"),
    "copper_old":     ((0.44, 0.33, 0.22), 0.58, 1.0, "metal"),
    "canvas_sack":    ((0.55, 0.48, 0.36), 0.94, 0.0, "weave"),
    "coal_chunk":     ((0.12, 0.12, 0.13), 0.82, 0.1, "rubble"),
    "ash_dust":       ((0.42, 0.41, 0.40), 0.98, 0.0, "drift"),
}

def height_for(kind, shape, seed):
    if kind == "rubble":
        return 0.65 * fbm(shape, seed) + 0.35 * worley(shape, seed + 7, 14)
    if kind == "grain":
        n = fbm(shape, seed, octaves=6)
        return 0.7 * n + 0.3 * np.abs(np.sin(np.linspace(0, 60 * np.pi, shape[1])[None, :]))
    if kind == "drift":
        return fbm(shape, seed, octaves=4, persistence=0.65)
    if kind == "metal":
        return 0.5 + 0.5 * fbm(shape, seed, octaves=5)
    if kind == "weave":
        yy, xx = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
        return 0.5 + 0.25 * np.sin(yy / 3.0) * np.sin(xx / 3.0) + 0.25 * fbm(shape, seed)
    return fbm(shape, seed)

def normal_from_height(h, strength=2.0):
    dy, dx = np.gradient(h * strength)
    n = np.dstack((-dx, -dy, np.ones_like(h)))
    n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-8
    return (n * 0.5 + 0.5)

def to_u8(a):
    return np.clip(a * 255.0, 0, 255).astype(np.uint8)

def generate(name, res, outdir):
    base, rough, metal, kind = MATERIALS[name]
    seed = seed_for(name)
    shape = (res, res)

    h = height_for(kind, shape, seed)
    albedo = np.dstack([np.clip(base[i] * (0.72 + 0.56 * h), 0, 1) for i in range(3)])
    normal = normal_from_height(h, 2.0 if kind != "metal" else 0.8)

    # ORM packed: R occlusion, G roughness, B metallic (glTF convention)
    ao = np.clip(1.0 - (1.0 - h) * 0.35, 0, 1)
    r = np.clip(rough + (h - 0.5) * 0.12, 0.05, 1.0)
    orm = np.dstack([ao, r, np.full(shape, metal, dtype=np.float32)])

    os.makedirs(outdir, exist_ok=True)
    paths = {}
    for suffix, arr in (("albedo", albedo), ("normal", normal), ("orm", orm), ("height", np.dstack([h] * 3))):
        p = os.path.join(outdir, f"{name}_{suffix}.png")
        Image.fromarray(to_u8(arr)).save(p, optimize=True)
        paths[suffix] = os.path.getsize(p)
    return paths

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("outdir")
    ap.add_argument("--res", type=int, default=1024)
    ap.add_argument("--materials", default=",".join(MATERIALS))
    a = ap.parse_args()

    total = 0
    rows = []
    for name in a.materials.split(","):
        if name not in MATERIALS:
            print(f"  skip unknown material: {name}")
            continue
        sizes = generate(name.strip(), a.res, a.outdir)
        s = sum(sizes.values())
        total += s
        rows.append((name, s))

    print(f"\n{a.res}x{a.res} | {len(rows)} sets | {total/1048576:.1f} MB")
    for name, s in rows:
        print(f"  {name:18s} {s/1048576:6.2f} MB")
    print(json.dumps({"res": a.res, "sets": len(rows), "bytes": total}))

if __name__ == "__main__":
    main()
