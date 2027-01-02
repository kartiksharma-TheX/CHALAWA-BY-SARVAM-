#!/usr/bin/env python3
"""Apex CI gate: catalog data integrity via structural scan of the C# sources.

We can't run Unity in CI, so we verify the invariants that the C# compiler
won't catch but the tests rely on: roster depth, uniqueness, mode coverage.
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
vehicles = open(os.path.join(ROOT, "Assets/APEX/Scripts/Vehicles/ApexVehicleDefinition.cs"), encoding="utf-8").read()
rivals = open(os.path.join(ROOT, "Assets/APEX/Scripts/AI/RivalPersonality.cs"), encoding="utf-8").read()
tracks = open(os.path.join(ROOT, "Assets/APEX/Scripts/Racing/TrackCatalog.cs"), encoding="utf-8").read()
events = open(os.path.join(ROOT, "Assets/APEX/Scripts/Racing/EventCatalog.cs"), encoding="utf-8").read()
modes = open(os.path.join(ROOT, "Assets/APEX/Scripts/Racing/TrackDefinition.cs"), encoding="utf-8").read()

failures = []

vehicle_ids = re.findall(r'V\("([a-z0-9\-]+)"', vehicles)
if len(vehicle_ids) < 30:
    failures.append(f"expected >= 30 vehicles, found {len(vehicle_ids)}")
if len(set(vehicle_ids)) != len(vehicle_ids):
    failures.append("duplicate vehicle ids")

rival_ids = re.findall(r'id = "([a-z\-]+)", displayName', rivals)
if len(rival_ids) != 9:
    failures.append(f"expected 9 rivals, found {len(rival_ids)}")
if len(set(rival_ids)) != 9:
    failures.append("duplicate rival ids")

track_ids = re.findall(r'id = "([a-z\-]+)",', tracks)
if len(track_ids) != 8:
    failures.append(f"expected 8 tracks, found {len(track_ids)}: {track_ids}")
if len(set(track_ids)) != 8:
    failures.append("duplicate track ids")

mode_values = re.findall(r"^\s*([A-Za-z]+) = \d+,?$", modes, re.MULTILINE)
if len(mode_values) != 13:
    failures.append(f"expected 13 race modes, found {len(mode_values)}: {mode_values}")

event_modes = re.findall(r"Mode = RaceMode\.([A-Za-z]+)", events)
if len(set(event_modes)) < 13:
    failures.append(f"EventCatalog does not cover all 13 modes: {sorted(set(event_modes))}")

if failures:
    for f in failures:
        print("FAIL  " + f)
    sys.exit(1)
print(f"catalog gate passed — {len(vehicle_ids)} vehicles, {len(rival_ids)} rivals, {len(track_ids)} tracks, {len(mode_values)} modes")
