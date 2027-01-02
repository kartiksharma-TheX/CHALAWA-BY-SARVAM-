#!/usr/bin/env python3
"""
Build the APEX road albedo at 2K: photoscanned ambientCG Asphalt033 (CC0) +
worn lane markings (solid white edge lines, dashed double-yellow centre line)
and wheel-track wear, all erased by an organic noise mask so the paint reads
as years of traffic, not a fresh stencil.

Input : path to Asphalt033_2K-JPG_Color.jpg (2048x2048)
Output: path to output JPEG (same size)

Usage: python3 tools/assets/make_road_albedo.py <asphalt_color_jpg> <out_jpg>
"""
import sys
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def worn_mask(size, seed):
    rng = np.random.default_rng(seed)
    a = rng.random((size[1], size[0]), dtype=np.float32)
    im = Image.fromarray((a * 255).astype(np.uint8)).resize((size[0] // 4, size[1] // 4))
    im = im.resize(size, Image.BILINEAR).filter(ImageFilter.GaussianBlur(6))
    return np.asarray(im, dtype=np.float32) / 255.0


def main():
    src, dst = sys.argv[1], sys.argv[2]
    base = Image.open(src).convert("RGB")
    w, h = base.size
    arr = np.asarray(base, dtype=np.float32)

    # --- wheel-track wear: darken two bands along v at fixed u positions ---
    xs = np.arange(w, dtype=np.float32) / w
    wear = np.ones(w, dtype=np.float32)
    for centre in (0.295, 0.705):
        band = np.exp(-0.5 * ((xs - centre) / 0.085) ** 2)
        wear = wear * (1.0 - 0.22 * band)
    arr = arr * wear[None, :, None]

    paint = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(paint)
    W = float(w)
    H = float(h)

    def hline(u, half_w_frac, rgb, alpha, dash=None):
        x = u * W
        y = 0.0
        lh = dash[0] * H if dash else H + 1
        gap = dash[1] * H if dash else 0.0
        while y < H:
            d.rectangle([x - half_w_frac * W, y, x + half_w_frac * W, min(y + lh, H)], fill=rgb + (alpha,))
            y += lh + gap

    edge_rgb = (235, 235, 228)
    yellow_rgb = (214, 164, 32)
    hline(0.055, 0.011, edge_rgb, 200)
    hline(0.945, 0.011, edge_rgb, 200)
    hline(0.472, 0.0085, yellow_rgb, 190, dash=(0.085, 0.06))
    hline(0.528, 0.0085, yellow_rgb, 190, dash=(0.085, 0.06))

    a = np.asarray(paint, dtype=np.float32)
    erosion = worn_mask((w, h), seed=2027)                       # 0..1, organic clumps
    keep = np.clip((erosion - 0.18) * 2.2 + 1.0, 0.0, 1.0)       # 1 keeps paint, 0 erases
    alpha = np.clip(a[..., 3] * keep, 0, 255)
    a[..., 3] = alpha

    pa = a / 255.0
    pa_a = pa[..., 3:4]
    out = arr * (1 - pa_a) + pa[..., :3] * 255.0 * pa_a
    out = np.clip(out, 0, 255).astype(np.uint8)

    img = Image.fromarray(out)
    img = img.filter(ImageFilter.UnsharpMask(radius=2, percent=35, threshold=3))
    quality = 88
    img.save(dst, "JPEG", quality=quality, optimize=True, progressive=True)
    print(f"wrote {dst} {img.size} q={quality}, bytes={os.path.getsize(dst)}, kept_paint_pixels={int((alpha > 30).sum())}")


if __name__ == "__main__":
    main()
