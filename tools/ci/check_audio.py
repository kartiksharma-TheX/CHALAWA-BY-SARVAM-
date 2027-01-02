#!/usr/bin/env python3
"""Apex CI gate: generated audio pack is present, complete and non-trivial."""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
AUDIO = os.path.join(ROOT, "Assets", "APEX", "Resources", "Audio")

expected_engines = [
    "i4-turbo", "i6-turbo", "i6-twin", "v6", "v6-mid", "v8-na", "v8-muscle",
    "v8-biturbo", "v8-supercharged", "v8-hybrid", "v10", "v12-hybrid",
    "w16-hybrid", "flat6-turbo", "race-v8", "race-v6", "race-i4", "electric", "concept",
]
expected_sfx = [
    "nitro_burst", "tyre_screech_loop", "wind_loop", "rain_loop", "collision_thud",
    "countdown_beep", "countdown_go", "victory_sting", "defeat_sting", "ui_click", "upgrade_buy",
]
expected_music = ["menu_theme", "race_theme"]

failures = []
total_bytes = 0
for group, names in (("Engines", expected_engines), ("SFX", expected_sfx), ("Music", expected_music)):
    for name in names:
        path = os.path.join(AUDIO, group, name + ".wav")
        if not os.path.isfile(path):
            failures.append(f"missing {group}/{name}.wav")
            continue
        size = os.path.getsize(path)
        total_bytes += size
        if size < 1500:
            failures.append(f"suspiciously small {group}/{name}.wav ({size} bytes)")

if failures:
    for f in failures:
        print("FAIL  " + f)
    sys.exit(1)
print(f"audio gate passed — {len(expected_engines)} engines, {len(expected_sfx)} sfx, {len(expected_music)} music ({total_bytes / 1024 / 1024:.1f} MB)")
