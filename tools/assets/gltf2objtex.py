#!/usr/bin/env python3
"""
glTF 2.0 (.gltf + external .bin/.jpg) -> Unity-friendly OBJ + derived maps, APEX: WORLD TOUR.

Differences vs glb2obj.py:
- emits `vt` texture coordinates and faces `f v/vt/vn`;
- copies referenced textures (diff/arm/nor) into the output folder;
- derives a Unity metallic-gloss map (R=metallic from arm.B, A=smoothness = 255-arm.G)
  per material that declares a metallicRoughnessTexture;
- writes a `pbr.json` sidecar: material name -> {diff, normal, gloss, metallicFactor,
  roughnessFactor, baseColor} for the runtime URP/Lit rebuild (ApexPropFactory);
- bakes node hierarchy transforms into world-space vertices (matches Unity OBJ import).

Usage: python3 tools/assets/gltf2objtex.py <src-dir-with-name.gltf> <output-dir>
"""
import json, math, struct, sys, os, shutil
from pathlib import Path
from PIL import Image

def accessor(g, idx):
    a = g["accessors"][idx]
    bv = g["bufferViews"][a["bufferView"]]
    blob = g["_blob"]
    offset = (bv.get("byteOffset") or 0) + (a.get("byteOffset") or 0)
    n = a["count"]
    comp = {5120:('b',1),5121:('B',1),5122:('h',2),5123:('H',2),5125:('I',4),5126:('f',4)}[a["componentType"]]
    ctype, csize = comp
    numtype = {'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a["type"]]
    total = n*numtype*csize
    vals = list(struct.unpack_from('<'+str(n*numtype)+ctype, blob, offset))
    it = iter(vals)
    rows = []
    for _ in range(n):
        rows.append(tuple(next(it) for _ in range(numtype)))
    return rows

def node_matrix(n):
    if n.get("matrix") is not None:
        m = n["matrix"]
        return [m[0],m[1],m[2],m[3],m[4],m[5],m[6],m[7],m[8],m[9],m[10],m[11],m[12],m[13],m[14],m[15]]
    t = n.get("translation") or [0,0,0]; r = n.get("rotation") or [0,0,0,1]; s = n.get("scale") or [1,1,1]
    x,y,z,w = r
    xx,yy,zz = x*x,y*y,z*z; xy,xz,yz = x*y,x*z,y*z; wx,wy,wz = w*x,w*y,w*z
    R = [(1-2*(yy+zz))*s[0], (2*(xy+wz))*s[0], (2*(xz-wy))*s[0],
         (2*(xy-wz))*s[1], (1-2*(xx+zz))*s[1], (2*(yz+wx))*s[1],
         (2*(xz+wy))*s[2], (2*(yz-wx))*s[2], (1-2*(xx+yy))*s[2]]
    return [R[0],R[1],R[2],0, R[3],R[4],R[5],0, R[6],R[7],R[8],0, t[0],t[1],t[2],1]

def mat_mul(a,b):
    out = [0.0]*16
    for c in range(4):
        for r in range(4):
            out[c*4+r] = sum(a[k*4+r]*b[c*4+k] for k in range(4))
    return out

def xform_point(m, p):
    x,y,z = p
    return (m[0]*x + m[4]*y + m[8]*z + m[12],
            m[1]*x + m[5]*y + m[9]*z + m[13],
            m[2]*x + m[6]*y + m[10]*z + m[14])

def xform_normal(m, n):
    x,y,z = n
    return (m[0]*x + m[4]*y + m[8]*z,
            m[1]*x + m[5]*y + m[9]*z,
            m[2]*x + m[6]*y + m[10]*z)

def img_uri(g, tex_index):
    if tex_index is None: return None
    t = g["textures"][tex_index]
    src = t.get("source")
    if src is None: return None
    uri = g["images"][src].get("uri")
    if uri is None: return None
    return uri  # relative path, e.g. textures/foo.jpg

def main():
    args = sys.argv[1:]
    xmin = None
    res = "1k"
    positional = []
    for a in args:
        if a.startswith("--xmin="):
            xmin = float(a.split("=", 1)[1])
        elif a.startswith("--res="):
            res = a.split("=", 1)[1]
        else:
            positional.append(a)
    src_dir, out_dir = Path(positional[0]), Path(positional[1])
    gltf_path = next(src_dir.glob(f"*_{res}.gltf"))
    g = json.loads(gltf_path.read_text())
    gltf_path = Path(gltf_path)

    # Load external buffer(s) into memory.
    for buf in g.get("buffers", []):
        if "uri" not in buf:
            raise SystemExit("embedded buffer not supported by this converter")
        buf_path = src_dir / buf["uri"]
        data = buf_path.read_bytes()
        if len(data) != buf["byteLength"]:
            sys.stderr.write(f"warning: {buf['uri']} size mismatch ({len(data)} vs {buf['byteLength']})\n")
        g["_blob"] = data if g.get("_blob") is None else g["_blob"] + data
    if "_blob" not in g:
        raise SystemExit("no buffers found")

    out_dir.mkdir(parents=True, exist_ok=True)
    tex_out = out_dir / "textures"
    tex_out.mkdir(exist_ok=True)

    # Copy all referenced textures.
    copied = {}
    def copy_tex(uri):
        if not uri: return None
        if uri in copied: return copied[uri]
        src = src_dir / uri
        dst = tex_out / Path(uri).name
        if not dst.exists():
            shutil.copy2(src, dst)
        copied[uri] = dst
        return dst

    # Collect materials.
    mats = []
    for m in g.get("materials", []):
        pbr = m.get("pbrMetallicRoughness", {})
        base = pbr.get("baseColorFactor", [1,1,1,1])
        entry = {
            "name": m.get("name") or f"mat{len(mats)}",
            "baseColor": list(base[:3]),
            "diff": img_uri(g, (pbr.get("baseColorTexture") or {}).get("index")),
            "arm": img_uri(g, (pbr.get("metallicRoughnessTexture") or {}).get("index")),
            "normal": img_uri(g, (m.get("normalTexture") or {}).get("index")),
            "emission": img_uri(g, (m.get("emissiveTexture") or {}).get("index")),
            "metallicFactor": pbr.get("metallicFactor"),
            "roughnessFactor": pbr.get("roughnessFactor"),
            "gloss": None,
        }
        for key in ("diff","arm","normal","emission"):
            if entry[key]:
                copy_tex(entry[key])
        mats.append(entry)

    # Derive metallic-gloss map from arm (glTF: G=roughness, B=metallic).
    for entry in mats:
        arm = entry["arm"]
        if not arm:
            continue
        arm_img = Image.open(src_dir / arm).convert("RGB")
        _, gg, b = arm_img.split()
        smooth = gg.point(lambda v: 255 - v)
        black = Image.new("L", arm_img.size, 0)
        # R = metallic (arm.B), A = smoothness (255 - arm.G); G/B = 0
        gloss = Image.merge("RGBA", (b, black, black, smooth))
        gloss_name = Path(arm).name.rsplit("_arm", 1)[0] + "_metallicGloss.png"
        gloss.save(tex_out / gloss_name, optimize=True)
        entry["gloss"] = "textures/" + gloss_name

    # Bake scene.
    scene = g["scenes"][g.get("scene", 0)]
    identity = [1.0,0.0,0.0,0.0, 0.0,1.0,0.0,0.0, 0.0,0.0,1.0,0.0, 0.0,0.0,0.0,1.0]
    work = [(ni, identity) for ni in scene["nodes"]]
    items = []
    while work:
        ni, parent = work.pop()
        node = g["nodes"][ni]
        if xmin is not None:
            t = node.get("translation") or [0, 0, 0]
            if t[0] < xmin:
                continue  # parts-catalog island; keep the coherent building slab only
        M = mat_mul(parent, node_matrix(node))
        if node.get("mesh") is not None:
            items.append((node["mesh"], M, node.get("name") or f"mesh{node['mesh']}"))
        for child in node.get("children", []):
            work.append((child, M))

    stem = gltf_path.stem
    for suffix in (f"_{res}", "_1k", "_2k"):
        if stem.endswith(suffix):
            stem = stem[: -len(suffix)]
            break
    name = stem
    out_lines = [f"mtllib {name}.mtl\n"]
    vt_base = 0
    bounds = [[1e9]*3, [-1e9]*3]
    for mesh_idx, M, node_name in items:
        mesh = g["meshes"][mesh_idx]
        for pi, prim in enumerate(mesh["primitives"]):
            pos = accessor(g, prim["attributes"]["POSITION"])
            nor = accessor(g, prim["attributes"]["NORMAL"]) if "NORMAL" in prim["attributes"] else None
            uvs = accessor(g, prim["attributes"]["TEXCOORD_0"]) if "TEXCOORD_0" in prim["attributes"] else None
            if prim.get("indices") is not None:
                flat = [t[0] for t in accessor(g, prim["indices"])]
            else:
                flat = list(range(len(pos)))
            mat_name = 'default'
            if prim.get("material") is not None:
                mat_name = g["materials"][prim["material"]].get("name") or f"mat{prim['material']}"
            out_lines.append(f"g {node_name}_{mat_name}\n")
            out_lines.append(f"usemtl {mat_name}\n")
            base = vt_base
            for v in pos:
                p = xform_point(M, v)
                for k in range(3):
                    bounds[0][k] = min(bounds[0][k], p[k]); bounds[1][k] = max(bounds[1][k], p[k])
                out_lines.append(f"v {p[0]:.6f} {p[1]:.6f} {p[2]:.6f}\n")
            for t in (uvs or []):
                out_lines.append(f"vt {t[0]:.6f} {1.0 - t[1]:.6f}\n")
            for v in (nor or []):
                n = xform_normal(M, v)
                l = math.sqrt(sum(x*x for x in n)) or 1.0
                out_lines.append(f"vn {n[0]/l:.6f} {n[1]/l:.6f} {n[2]/l:.6f}\n")
            has_uv = uvs is not None
            for t0 in range(0, len(flat), 3):
                a,b,c = flat[t0], flat[t0+1], flat[t0+2]
                i = base + a + 1; j = base + b + 1; k = base + c + 1
                if has_uv and nor:
                    out_lines.append(f"f {i}/{i}/{i} {j}/{j}/{j} {k}/{k}/{k}\n")
                elif has_uv:
                    out_lines.append(f"f {i}/{i} {j}/{j} {k}/{k}\n")
                else:
                    out_lines.append(f"f {i} {j} {k}\n")
            vt_base += len(pos)

    (out_dir / f"{name}.obj").write_text("".join(out_lines))

    # MTL: minimal but valid, with texture references for the Unity importer.
    mtl_lines = []
    for entry in mats:
        mtl_lines.append(f"newmtl {entry['name']}\n")
        bc = entry["baseColor"]
        mtl_lines.append(f"Kd {bc[0]:.3f} {bc[1]:.3f} {bc[2]:.3f}\n")
        mtl_lines.append("Ka 0.0 0.0 0.0\nKs 0.1 0.1 0.1\nNs 32.0\n")
        if entry["diff"]: mtl_lines.append(f"map_Kd {entry['diff']}\n")
        if entry["normal"]: mtl_lines.append(f"map_Bump {entry['normal']}\n")
        mtl_lines.append("\n")
    (out_dir / f"{name}.mtl").write_text("".join(mtl_lines))

    (out_dir / "pbr.json").write_text(json.dumps({"materials": mats}, indent=1))

    print(f"asset={name}")
    print('bounds min', [round(x,3) for x in bounds[0]], 'max', [round(x,3) for x in bounds[1]])
    print('size_m', [round(bounds[1][i]-bounds[0][i],3) for i in range(3)])

if __name__ == "__main__":
    main()
