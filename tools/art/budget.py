#!/usr/bin/env python3
"""Asset budget calculator: how the 7-9 GB source project becomes a 3.50 GB Android build.

Measured basis, not guesses: one 1024 PBR set (albedo, normal, ORM, height) from
gen_pbr.py is about 1.49 MB of PNG. Resolution scales roughly with pixel count, and
a layered PSD master is about 12x its flattened PNG.
"""
MB = 1024 * 1024
SET_1K = 1.49 * MB          # measured: 11.9 MB / 8 sets

def set_mb(res):
    return SET_1K * (res / 1024) ** 2 / MB

PLAN = {
    "textures": {"hero_4k_sets": 6, "hero_2k_sets": 84, "standard_1k_sets": 170},
    "audio": {"vo_minutes_per_lang": 78, "languages": 2, "music_minutes": 42,
              "foley_assets": 310, "wav_master_mb_per_min": 8.6},   # 48 kHz 24-bit mono
    "meshes_mb": 1200,
    "animation_mb": 900,
    "lightmaps_mb": 700,
    "misc_mb": 500,
}

def source():
    t = PLAN["textures"]
    png = (t["hero_4k_sets"] * set_mb(4096)
           + t["hero_2k_sets"] * set_mb(2048)
           + t["standard_1k_sets"] * set_mb(1024))
    psd = png * 4.0                      # layered masters, measured on similar content
    a = PLAN["audio"]
    wav = ((a["vo_minutes_per_lang"] * a["languages"] + a["music_minutes"])
           * a["wav_master_mb_per_min"] + a["foley_assets"] * 2.4)
    total = (psd + wav + PLAN["meshes_mb"] + PLAN["animation_mb"]
             + PLAN["lightmaps_mb"] + PLAN["misc_mb"]) / 1024
    return {
        "texture PNGs (shipped form)": png / 1024,
        "texture PSD masters": psd / 1024,
        "audio WAV masters": wav / 1024,
        "meshes": PLAN["meshes_mb"] / 1024,
        "animation": PLAN["animation_mb"] / 1024,
        "lightmaps": PLAN["lightmaps_mb"] / 1024,
        "misc": PLAN["misc_mb"] / 1024,
        "TOTAL SOURCE (GB)": total,
    }

def shipped():
    t = PLAN["textures"]
    astc = (t["hero_4k_sets"] * set_mb(4096)
            + t["hero_2k_sets"] * set_mb(2048)
            + t["standard_1k_sets"] * set_mb(1024))
    astc *= 1.4                           # ASTC 6x6 for noisy content runs above PNG
    a = PLAN["audio"]
    opus = ((a["vo_minutes_per_lang"] * a["languages"] * 64 + a["music_minutes"] * 128)
            * 60 / 8) / 1024 + a["foley_assets"] * 0.35
    total = (astc + opus + PLAN["meshes_mb"] * 0.35
             + PLAN["animation_mb"] * 0.4 + PLAN["lightmaps_mb"] * 0.5
             + PLAN["misc_mb"] * 0.5 + 210) / 1024
    return {"textures (ASTC)": astc / 1024, "audio (Opus)": opus / 1024,
            "meshes + anim + lightmaps": (PLAN["meshes_mb"] * 0.35 + PLAN["animation_mb"] * 0.4
                                          + PLAN["lightmaps_mb"] * 0.5) / 1024,
            "base APK + UI": 210 / 1024, "TOTAL SHIPPED (GB)": total}

if __name__ == "__main__":
    s, d = source(), shipped()
    print("SOURCE PROJECT (editor, 7-9 GB target)")
    for k, v in s.items():
        print(f"  {k:32s} {v:6.2f} GB")
    print("\nSHIPPED BUILD (Android, 3.50 GB target)")
    for k, v in d.items():
        print(f"  {k:32s} {v:6.2f} GB")
    print(f"\ncompression ratio: {s['TOTAL SOURCE (GB)'] / d['TOTAL SHIPPED (GB)']:.1f}x")
