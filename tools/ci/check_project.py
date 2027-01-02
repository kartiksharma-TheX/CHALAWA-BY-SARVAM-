#!/usr/bin/env python3
"""Apex CI gate: docs exist, no forbidden markers, pinned engine/package versions."""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
failures = []


def fail(msg):
    failures.append(msg)
    print(f"FAIL  {msg}")


def ok(msg):
    print(f"PASS  {msg}")


# 1. Required docs
for doc in ["README.md", "GAME_DESIGN_DOCUMENT.md", "TECHNICAL_ARCHITECTURE.md", "ASSET_MANIFEST.md",
            "DEVELOPMENT_ROADMAP.md", "TEST_REPORT.md", "BUILD_REPORT.md", "CHANGELOG.md"]:
    path = os.path.join(ROOT, doc)
    if os.path.isfile(path) and os.path.getsize(path) > 200:
        ok(f"doc present: {doc}")
    else:
        fail(f"missing or trivial doc: {doc}")

# 2. Forbidden markers in source/docs
forbidden = re.compile("\[cite|T" + "ODO:|F" + "IXME:")
checked = 0
for dirpath, dirs, files in os.walk(ROOT):
    dirs[:] = [d for d in dirs if d not in {".git", "Library", "node_modules", "builds"}]
    for fname in files:
        if not fname.endswith((".cs", ".shader", ".md", ".csv", ".json", ".yml", ".asmdef")):
            continue
        checked += 1
        path = os.path.join(dirpath, fname)
        try:
            text = open(path, encoding="utf-8", errors="ignore").read()
        except OSError:
            continue
        if forbidden.search(text):
            fail(f"forbidden marker in {os.path.relpath(path, ROOT)}")
ok(f"scanned {checked} files for forbidden markers")

# 3. Engine + package pins
pv = open(os.path.join(ROOT, "ProjectSettings/ProjectVersion.txt")).read()
if "6000.3.30f1" not in pv:
    fail("ProjectVersion.txt does not pin Unity 6000.3.30f1")
else:
    ok("ProjectVersion pins 6000.3.30f1")

manifest = json.load(open(os.path.join(ROOT, "Packages/manifest.json")))["dependencies"]
expected = {
    "com.unity.render-pipelines.universal": "17.3.0",
    "com.unity.addressables": "2.9.1",
    "com.unity.test-framework": "1.4.5",
    "com.unity.inputsystem": "1.20.2",
    "com.unity.cinemachine": "3.1.7",
}
for pkg, version in expected.items():
    if manifest.get(pkg) != version:
        fail(f"{pkg} pinned to {manifest.get(pkg)!r}, expected {version}")
    else:
        ok(f"{pkg} = {version}")

# 4. Editor build settings reference the three scenes
ebs = open(os.path.join(ROOT, "ProjectSettings/EditorBuildSettings.asset")).read()
for scene in ["Bootstrap.unity", "MainMenu.unity", "Race.unity"]:
    if scene not in ebs:
        fail(f"EditorBuildSettings missing {scene}")
    else:
        ok(f"EditorBuildSettings includes {scene}")

if failures:
    print(f"\n{len(failures)} failure(s)")
    sys.exit(1)
print("\nAll static gates passed.")
