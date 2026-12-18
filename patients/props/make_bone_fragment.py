"""
Cuts a broken bone fragment out of the Sketchfab femur model and writes it as OBJ + texture for Unity.

    python make_bone_fragment.py femur_bone.glb ../../Assets/MciTriage/Art/Props/OpenFracture

Source model: "Femur bone" by Vikrama Raghuraman, CC-BY-4.0,
https://sketchfab.com/3d-models/femur-bone-64d265b5ac5b4b2e979afa69c150bf87

What it does (pure Python, no packages):
- reads all meshes of the GLB (they share one parent, the bone runs along local Y),
- keeps a piece of the shaft from the middle of the bone, ~9 cm long, with a jagged break at the top end,
- reduces the triangle count by vertex clustering (2 mm cells),
- moves/scales it to metres: shaft ~2.6 cm thick (like a tibia), running along +Y; the origin is the point
  where the fragment leaves the skin, ~5 cm stick out above it,
- writes BoneFragment.obj and BoneFragment_diffuse.jpg.
"""
import json
import math
import os
import struct
import sys

SHAFT_DIAMETER = 0.026   # m, target thickness of the shaft
FRAGMENT_LENGTH = 0.09   # m, from the straight inner cut to the highest jag
OUTSIDE = 0.05           # m, part above the skin (highest jag)
JAG_DEPTH = 0.018        # m, depth of the jagged break
CELL = 0.002             # m, clustering cell size


def read_glb(path):
    data = open(path, "rb").read()
    json_len, = struct.unpack_from("<I", data, 12)
    gltf = json.loads(data[20:20 + json_len])
    off = 20 + json_len
    bin_len, = struct.unpack_from("<I", data, off)
    return gltf, data[off + 8:off + 8 + bin_len]


def accessor(gltf, binary, index):
    acc = gltf["accessors"][index]
    view = gltf["bufferViews"][acc["bufferView"]]
    comps = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[acc["type"]]
    fmt, size = {5126: ("f", 4), 5125: ("I", 4), 5123: ("H", 2), 5121: ("B", 1)}[acc["componentType"]]
    stride = view.get("byteStride", comps * size)
    start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
    out = []
    for i in range(acc["count"]):
        vals = struct.unpack_from("<" + fmt * comps, binary, start + i * stride)
        out.append(vals if comps > 1 else vals[0])
    return out


def main(src, out_dir):
    gltf, binary = read_glb(src)

    # All triangles as (p, n, uv) x 3 in the meshes' common local space.
    tris = []
    for mesh in gltf["meshes"]:
        for prim in mesh["primitives"]:
            a = prim["attributes"]
            pos = accessor(gltf, binary, a["POSITION"])
            nrm = accessor(gltf, binary, a["NORMAL"])
            uv = accessor(gltf, binary, a["TEXCOORD_0"])
            idx = accessor(gltf, binary, prim["indices"])
            for i in range(0, len(idx), 3):
                tris.append([(pos[j], nrm[j], uv[j]) for j in idx[i:i + 3]])
    ys = [v[0][1] for t in tris for v in t]
    y_min, y_max = min(ys), max(ys)
    print(f"source: {len(tris)} triangles, bone along Y {y_min:.2f}..{y_max:.2f}")

    # Shaft centre and radius in a slice through the middle.
    y_mid = (y_min + y_max) / 2
    ring = [v[0] for t in tris for v in t if abs(v[0][1] - y_mid) < 0.3]
    cx = sum(p[0] for p in ring) / len(ring)
    cz = sum(p[2] for p in ring) / len(ring)
    radius = sorted(math.hypot(p[0] - cx, p[2] - cz) for p in ring)[int(len(ring) * 0.9)]
    s = SHAFT_DIAMETER / (2 * radius)  # units -> metres
    print(f"shaft radius {radius:.3f} units -> scale {s:.5f} m/unit (bone length {(y_max - y_min) * s:.2f} m)")

    # Piece of the shaft: straight cut at the bottom, jagged break at the top.
    y_top = y_mid + FRAGMENT_LENGTH / 2 / s
    y_bottom = y_mid - FRAGMENT_LENGTH / 2 / s

    def cut_top(x, z):
        a = math.atan2(z - cz, x - cx)
        jag = 0.55 * (0.5 + 0.5 * math.sin(3 * a + 0.7)) + 0.30 * (0.5 + 0.5 * math.sin(7 * a + 2.1)) \
            + 0.15 * (0.5 + 0.5 * math.sin(13 * a + 0.3))
        return y_top - jag * JAG_DEPTH / s

    piece = []
    for t in tris:
        if min(v[0][1] for v in t) < y_bottom:
            continue
        gx = sum(v[0][0] for v in t) / 3
        gy = sum(v[0][1] for v in t) / 3
        gz = sum(v[0][2] for v in t) / 3
        if gy <= cut_top(gx, gz):
            piece.append(t)

    # To metres, origin at the skin exit point, highest jag at +OUTSIDE.
    def to_m(p):
        return ((p[0] - cx) * s, (p[1] - y_top) * s + OUTSIDE, (p[2] - cz) * s)

    # Vertex clustering.
    clusters = {}
    faces = []
    for t in piece:
        ids = []
        for p, n, uv in t:
            q = to_m(p)
            key = (round(q[0] / CELL), round(q[1] / CELL), round(q[2] / CELL))
            c = clusters.get(key)
            if c is None:
                c = clusters[key] = [len(clusters), [0.0, 0.0, 0.0], [0.0, 0.0, 0.0], uv, 0]
            c[1] = [c[1][k] + q[k] for k in range(3)]
            c[2] = [c[2][k] + n[k] for k in range(3)]
            c[4] += 1
            ids.append(c[0])
        if len(set(ids)) == 3:
            faces.append(ids)
    seen = set()
    unique = []
    for f in faces:
        key = tuple(sorted(f))
        if key not in seen:
            seen.add(key)
            unique.append(f)
    verts = [None] * len(clusters)
    for c in clusters.values():
        p = [x / c[4] for x in c[1]]
        # Radial normals (the shaft is a tube along Y). Averaging the scan's normals per cluster mixes outer and
        # inner walls and leaves dark, inverted patches.
        ln = math.hypot(p[0], p[2]) or 1.0
        verts[c[0]] = (p, [p[0] / ln, 0.0, p[2] / ln], c[3])
    print(f"fragment: {len(piece)} triangles -> {len(unique)} after clustering, {len(verts)} vertices")

    # The scan is only the outer surface: close both cut ends. Top (broken end): a ring of solid bone
    # (cortex) and dark red marrow in the middle, a bit lower. Bottom (inside the leg): plain cap.
    marrow = close_ends(verts, unique)
    print(f"caps: {len(unique)} bone + {len(marrow)} marrow triangles")

    os.makedirs(out_dir, exist_ok=True)
    with open(os.path.join(out_dir, "BoneFragment.obj"), "w") as f:
        f.write("# Bone fragment cut from 'Femur bone' by Vikrama Raghuraman (CC-BY-4.0, Sketchfab)\n")
        f.write("# generated by patients/props/make_bone_fragment.py - units: metres, +Y out of the skin\n")
        f.write("o BoneFragment\n")
        for p, _, _ in verts:
            f.write(f"v {p[0]:.5f} {p[1]:.5f} {p[2]:.5f}\n")
        for _, _, uv in verts:
            f.write(f"vt {uv[0]:.5f} {1 - uv[1]:.5f}\n")  # glTF UV origin top-left, OBJ bottom-left
        for _, n, _ in verts:
            f.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
        for name, faces_ in (("Bone", unique), ("Marrow", marrow)):
            f.write(f"usemtl {name}\n")
            for a, b, c in faces_:
                f.write(f"f {a + 1}/{a + 1}/{a + 1} {b + 1}/{b + 1}/{b + 1} {c + 1}/{c + 1}/{c + 1}\n")

    image = gltf["images"][0]
    view = gltf["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    ext = ".jpg" if image.get("mimeType") == "image/jpeg" else ".png"
    with open(os.path.join(out_dir, "BoneFragment_diffuse" + ext), "wb") as f:
        f.write(binary[start:start + view["byteLength"]])
    print("written to", out_dir)


CORTEX = 0.004  # m, thickness of the solid bone ring around the marrow


def close_ends(verts, faces):
    """Adds caps to the open ends (bone faces go into `faces`), returns the marrow faces."""
    edges = {}
    for f in faces:
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
            key = (min(a, b), max(a, b))
            edges[key] = edges.get(key, 0) + 1
    border = {v for e, n in edges.items() if n == 1 for v in e}
    ys = [verts[i][0][1] for i in range(len(verts))]
    y_half = (min(ys) + max(ys)) / 2

    def add_vertex(p, uv, n):
        verts.append((p, n, uv))
        return len(verts) - 1

    marrow = []
    for top in (True, False):
        loop = [i for i in border if (verts[i][0][1] > y_half) == top]
        if len(loop) < 3:
            continue
        cx = sum(verts[i][0][0] for i in loop) / len(loop)
        cz = sum(verts[i][0][2] for i in loop) / len(loop)
        loop.sort(key=lambda i: math.atan2(verts[i][0][2] - cz, verts[i][0][0] - cx))
        normal = [0.0, 1.0 if top else -1.0, 0.0]
        y_low = min(verts[i][0][1] for i in loop) if top else max(verts[i][0][1] for i in loop)
        centre = add_vertex([cx, y_low - 0.004 if top else y_low, cz], verts[loop[0]][2], normal)
        if not top:
            for k in range(len(loop)):
                faces.append([loop[k], loop[(k + 1) % len(loop)], centre])
            continue
        inner = []
        for i in loop:
            p, _, uv = verts[i]
            r = math.hypot(p[0] - cx, p[2] - cz) or 1e-6
            f = max(0.2, (r - CORTEX) / r)
            # Flat at the lowest point of the break: the jags stand around the marrow like a crater rim.
            inner.append(add_vertex([cx + (p[0] - cx) * f, y_low - 0.001, cz + (p[2] - cz) * f], uv, normal))
        for k in range(len(loop)):
            k2 = (k + 1) % len(loop)
            faces.append([loop[k], loop[k2], inner[k2]])
            faces.append([loop[k], inner[k2], inner[k]])
            marrow.append([inner[k], inner[k2], centre])
    return marrow


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
