#!/usr/bin/env python3
"""Fail if any script uses a Chhalawa namespace its assembly does not reference.

This exists because a missing asmdef reference compiles fine in isolation and then breaks
the whole Unity build with a single CS0234 that costs a five minute CI round trip.
"""
import glob, json, os, re, sys

asmdefs = {}
for f in glob.glob("Assets/**/*.asmdef", recursive=True):
    d = json.load(open(f))
    asmdefs[os.path.dirname(f)] = (d["name"], set(d.get("references", [])))

NAMESPACES = {"Core", "Save", "Platform", "Audio", "Narrative", "AI",
              "World", "Interaction", "Player", "UI", "Boot"}

def assembly_for(path):
    best = None
    for folder, info in asmdefs.items():
        if path.startswith(folder) and (best is None or len(folder) > len(best[0])):
            best = (folder, info)
    return best[1] if best else (None, set())

problems = 0
for cs in glob.glob("Assets/**/*.cs", recursive=True):
    name, refs = assembly_for(cs)
    if not name:
        continue
    src = open(cs, encoding="utf-8").read()
    for m in re.finditer(r"^\s*using\s+(Chhalawa\.[A-Za-z]+)\s*;", src, re.M):
        if m.group(1) != name and m.group(1) not in refs:
            print(f"MISSING REF  {cs}: {m.group(1)}")
            problems += 1
    for m in re.finditer(r"\bChhalawa\.([A-Za-z]+)\.", src):
        if m.group(1) not in NAMESPACES:
            continue
        target = "Chhalawa." + m.group(1)
        if target != name and target not in refs:
            print(f"MISSING REF  {cs}: {target} (qualified)")
            problems += 1

# every reference must resolve
names = {v[0] for v in asmdefs.values()} | {
    "UnityEngine.TestRunner", "UnityEditor.TestRunner",
    "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Core.Runtime",
    "Unity.RenderPipelines.Universal.Editor", "Unity.RenderPipelines.Core.Editor",
    "Unity.InputSystem", "Unity.Addressables", "Unity.ResourceManager",
    "Unity.ugui", "UnityEngine.UI",
}
for f in glob.glob("Assets/**/*.asmdef", recursive=True):
    for r in json.load(open(f)).get("references", []):
        if r not in names:
            print(f"UNRESOLVED   {f}: {r}")
            problems += 1

print(f"{problems} assembly problems")
sys.exit(1 if problems else 0)
