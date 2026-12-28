"""Builds the models in assets/figure.

unifit-figure-male.glb, unifit-figure-female.glb: one skinned mesh, one material per muscle, one bone per Segment
plus the fingers. unifit-equipment.glb: one node per weight or piece of furniture."""
import json
import pathlib
import struct

import numpy as np

import equipment
import mesh
import rig
import sculpt

TARGET = pathlib.Path(__file__).resolve().parents[2] / "assets/figure"
COLORS = {"Body": "#DCE7E0", "Hair": "#4A3B33", "Shoes": "#4DE790", "Top": "#2F6B52", "Shorts": "#2F6B52",
          "Glutes": "#2F6B52", "HipFlexors": "#2F6B52", "Abductors": "#2F6B52"}   # as in SkiaFigureRenderer
MUSCLE = "#B9C8BF"


def linear(color):
    c = np.array([int(color[i:i + 2], 16) for i in (1, 3, 5)]) / 255
    return [round(float(x), 4) for x in np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)] + [1.0]


def quaternion(m):
    """x, y, z, w of a rotation matrix (columns = axes)."""
    k = np.array([
        [m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0],
        [m[0, 1] + m[1, 0], m[1, 1] - m[0, 0] - m[2, 2], 0, 0],
        [m[0, 2] + m[2, 0], m[1, 2] + m[2, 1], m[2, 2] - m[0, 0] - m[1, 1], 0],
        [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], np.trace(m)]]) / 3
    values, vectors = np.linalg.eigh(k)
    q = vectors[:, -1]
    return q if q[3] >= 0 else -q


class Glb:
    def __init__(self):
        self.data = bytearray()
        self.json = {"asset": {"version": "2.0", "generator": "UniFit tools/figure3d"}, "bufferViews": [], "accessors": []}

    def add(self, array, kind, target=None, bounds=False):
        component = {"f4": 5126, "u4": 5125, "u2": 5123, "u1": 5121}[array.dtype.str[1:]]
        view = {"buffer": 0, "byteOffset": len(self.data), "byteLength": array.nbytes}
        if target:
            view["target"] = target
        self.data += array.tobytes()
        self.data += b"\0" * (-len(self.data) % 4)
        accessor = {"bufferView": len(self.json["bufferViews"]), "componentType": component, "count": len(array), "type": kind}
        if bounds:
            flat = array.reshape(len(array), -1)
            accessor["min"], accessor["max"] = flat.min(0).tolist(), flat.max(0).tolist()
        self.json["bufferViews"].append(view)
        self.json["accessors"].append(accessor)
        return len(self.json["accessors"]) - 1

    def save(self, path):
        self.json["buffers"] = [{"byteLength": len(self.data)}]
        text = json.dumps(self.json, separators=(",", ":")).encode()
        text += b" " * (-len(text) % 4)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(
            struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(self.data))
            + struct.pack("<I4s", len(text), b"JSON") + text
            + struct.pack("<I4s", len(self.data), b"BIN\0") + bytes(self.data))


def material(name, color, metal=0., rough=.7):
    return {"name": name, "pbrMetallicRoughness": {"baseColorFactor": linear(color), "metallicFactor": metal, "roughnessFactor": rough}}


def figure(body):
    sculpt.use(body)
    colors = COLORS | ({"Chest": COLORS["Top"]} if body == "female" else {})
    v, n, f, surface = mesh.build()
    joints, weights = rig.weights(v)
    glb = Glb()
    primitives, materials = [], []
    for i, name in enumerate(sculpt.SURFACES):
        if not (surface == i).any():
            continue
        used, index = np.unique(f[surface == i], return_inverse=True)
        primitives.append({
            "attributes": {
                "POSITION": glb.add(v[used].astype("<f4"), "VEC3", 34962, bounds=True),
                "NORMAL": glb.add(n[used].astype("<f4"), "VEC3", 34962),
                "JOINTS_0": glb.add(joints[used], "VEC4", 34962),
                "WEIGHTS_0": glb.add(weights[used].astype("<f4"), "VEC4", 34962)},
            "indices": glb.add(index.reshape(-1).astype("<u2"), "SCALAR", 34963),
            "material": len(materials)})
        materials.append(material(name, colors.get(name, MUSCLE)))

    bind = rig.bind()
    inverse = np.linalg.inv(bind).transpose(0, 2, 1).astype("<f4")   # column-major
    count = len(rig.BONES)
    glb.json |= {
        "scene": 0, "scenes": [{"nodes": [count, count + 1]}],
        "nodes": [{"name": name, "translation": m[:3, 3].tolist(), "rotation": quaternion(m[:3, :3]).tolist()}
                  for name, m in zip(rig.BONES, bind)]
                 + [{"name": "Skeleton", "children": list(range(count))}, {"name": "Figure", "mesh": 0, "skin": 0}],
        "meshes": [{"name": "Figure", "primitives": primitives}],
        "materials": materials,
        "skins": [{"joints": list(range(count)), "skeleton": count,
                   "inverseBindMatrices": glb.add(inverse.reshape(-1, 16), "MAT4")}]}
    return glb, len(v), len(f)


def equipment_models():
    glb = Glb()
    names = list(equipment.COLORS)
    nodes, meshes = [], []
    for name, make in equipment.MODELS.items():
        primitives = []
        for key, (p, n, f) in equipment.merged(make()).items():
            primitives.append({
                "attributes": {"POSITION": glb.add(p.astype("<f4"), "VEC3", 34962, bounds=True),
                               "NORMAL": glb.add(n.astype("<f4"), "VEC3", 34962)},
                "indices": glb.add(f.reshape(-1).astype("<u2"), "SCALAR", 34963), "material": names.index(key)})
        nodes.append({"name": name, "mesh": len(meshes)})
        meshes.append({"name": name, "primitives": primitives})
    glb.json |= {
        "scene": 0, "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": meshes,
        "materials": [material(k, c, metal=1. if k == "Metal" else 0., rough=.35 if k == "Metal" else 1. if k in ("Floor", "Wall") else .65)
                      for k, c in equipment.COLORS.items()]}
    return glb


if __name__ == "__main__":
    for body in ("male", "female"):
        glb, vertices, triangles = figure(body)
        glb.save(TARGET / f"unifit-figure-{body}.glb")
        print(f"{body}: {vertices} vertices, {triangles} triangles")
    equipment_models().save(TARGET / "unifit-equipment.glb")
