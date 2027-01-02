#!/usr/bin/env python3
"""Apex CI gate: asmdefs are valid JSON, references resolve, editor/test boundaries respected."""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KNOWN_UNITY_REFS = {
    "Unity.InputSystem", "UnityEngine.TestRunner", "UnityEditor.TestRunner",
    "Unity.Addressables", "Unity.RenderPipelines.Universal.Runtime",
    "Unity.RenderPipelines.Core.Runtime",
    # Built-in package assemblies (ship with Unity; not produced by Assets/).
    "UnityEngine.UI",
}

asmdefs = {}
for dirpath, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
    dirs[:] = [d for d in dirs if d != "Library"]
    for fname in files:
        if fname.endswith(".asmdef"):
            path = os.path.join(dirpath, fname)
            name = fname[:-len(".asmdef")]
            try:
                asmdefs[name] = json.load(open(path))
            except json.JSONDecodeError as exc:
                print(f"FAIL  {path}: invalid JSON: {exc}")
                sys.exit(1)

failures = []
all_names = set(asmdefs)
for name, data in asmdefs.items():
    for ref in data.get("references", []):
        if ref in all_names or ref in KNOWN_UNITY_REFS:
            continue
        failures.append(f"{name}: unresolved reference {ref}")

# Editor-only assemblies must stay editor-only.
for name, data in asmdefs.items():
    if "Editor" in name or name == "APEX.Tests.EditMode":
        if data.get("includePlatforms") != ["Editor"]:
            failures.append(f"{name}: must be includePlatforms [\"Editor\"]")

# Runtime assemblies must not reference the editor assembly.
for name, data in asmdefs.items():
    if "APEX.EditorTools" in data.get("references", []):
        failures.append(f"{name}: runtime assembly references APEX.EditorTools")

if failures:
    for f in failures:
        print("FAIL  " + f)
    sys.exit(1)
print(f"asmdef gate passed ({len(asmdefs)} assemblies, references closed)")
