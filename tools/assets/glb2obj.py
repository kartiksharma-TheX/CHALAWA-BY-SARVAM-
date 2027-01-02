#!/usr/bin/env python3
"""
Minimal glTF 2.0 binary (.glb) -> Wavefront OBJ converter for APEX: WORLD TOUR.
Bakes node hierarchy transforms into world-space vertices, groups by
"<mesh>_<primitiveMaterial>" so the Unity OBJ importer creates one material
entry per glTF material. Textureless PBR models only (embedded images unsupported).
Positions in metres (+Y up, +Z forward, matching glTF and Unity).
Usage: python3 tools/assets/glb2obj.py input.glb output.obj
"""
import json, struct, sys, math
from pathlib import Path
from pygltflib import GLTF2

def accessor(g, idx):
    a = g.accessors[idx]
    bv = g.bufferViews[a.bufferView]
    buf = g.binary_blob()
    offset = (bv.byteOffset or 0) + (a.byteOffset or 0)
    n = a.count
    comp = {5120:('b',1),5121:('B',1),5122:('h',2),5123:('H',2),5125:('I',4),5126:('f',4)}[a.componentType]
    ctype, csize = comp
    numtype = {'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a.type]
    total = n*numtype*csize
    vals = list(struct.unpack_from('<'+str(n*numtype)+ctype, buf, offset))
    it = iter(vals)
    rows = []
    for _ in range(n):
        rows.append(tuple(next(it) for _ in range(numtype)))
    return rows

def node_matrix(n):
    if n.matrix is not None:
        m = n.matrix
        return [m[0],m[1],m[2],m[3],m[4],m[5],m[6],m[7],m[8],m[9],m[10],m[11],m[12],m[13],m[14],m[15]]
    t = n.translation or [0,0,0]; r = n.rotation or [0,0,0,1]; s = n.scale or [1,1,1]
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

def main():
    src, dst = sys.argv[1], sys.argv[2]
    g = GLTF2.load(src)
    g.convert_buffers(buffer_format='glb') if False else None
    scene = g.scenes[g.scene or 0]
    # gather (node, world_matrix)
    identity = [1.0,0.0,0.0,0.0, 0.0,1.0,0.0,0.0, 0.0,0.0,1.0,0.0, 0.0,0.0,0.0,1.0]
    work = [(ni, identity) for ni in scene.nodes]
    items = []
    while work:
        ni, parent = work.pop()
        node = g.nodes[ni]
        M = mat_mul(parent, node_matrix(node))
        if node.mesh is not None:
            items.append((node.mesh, M, node.name or f'mesh{node.mesh}'))
        for child in (node.children or []):
            work.append((child, M))
    out = [f'mtllib {Path(dst).stem}.mtl\n']
    vt_base = 0
    bounds = [[1e9]*3, [-1e9]*3]
    for mesh_idx, M, node_name in items:
        mesh = g.meshes[mesh_idx]
        for pi, prim in enumerate(mesh.primitives):
            pos = accessor(g, prim.attributes.POSITION)
            nor = accessor(g, prim.attributes.NORMAL) if prim.attributes.NORMAL is not None else None
            if prim.indices is not None:
                flat = [t[0] for t in accessor(g, prim.indices)]
            else:
                flat = list(range(len(pos)))
            mat_name = 'default'
            if prim.material is not None:
                mat_name = g.materials[prim.material].name or f'mat{prim.material}'
            out.append(f'g {node_name}_{mat_name}\n')
            out.append(f'usemtl {mat_name}\n')
            base = vt_base
            for v in pos:
                p = xform_point(M, v)
                for k in range(3):
                    bounds[0][k] = min(bounds[0][k], p[k]); bounds[1][k] = max(bounds[1][k], p[k])
                out.append(f'v {p[0]:.6f} {p[1]:.6f} {p[2]:.6f}\n')
            for v in (nor or []):
                n = xform_normal(M, v)
                l = math.sqrt(sum(x*x for x in n)) or 1.0
                out.append(f'vn {n[0]/l:.6f} {n[1]/l:.6f} {n[2]/l:.6f}\n')
            for t0 in range(0, len(flat), 3):
                a,b,c = flat[t0],flat[t0+1],flat[t0+2]
                i = base+ a +1; j = base+ b +1; k = base+ c +1
                if nor:
                    out.append(f'f {i}//{i} {j}//{j} {k}//{k}\n')
                else:
                    out.append(f'f {i} {j} {k}\n')
            vt_base += len(pos)
    with open(dst, 'w') as f:
        f.write(''.join(out))
    print(f'dst={dst}')
    print('bounds min', [round(x,3) for x in bounds[0]], 'max', [round(x,3) for x in bounds[1]])
    print('size_m', [round(bounds[1][i]-bounds[0][i],3) for i in range(3)])

if __name__ == '__main__':
    main()
