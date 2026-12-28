"""Finds limbs and equipment that pass through the body, in every exercise.

    python tools/figure3d/clearance.py            all exercises, worst first
    python tools/figure3d/clearance.py deadlift   one exercise, over its loop

The body is taken from sculpt.py: its solids move with their bones, the skin of the other parts is
tested against them. Depths are in millimetres. Parts that meet at a joint are left out.
"""
import sys

import numpy as np

import equipment
import mesh
import pose
import rig
import sculpt

# Bones that touch each other in any natural pose.
NEIGHBOURS = {frozenset(p) for p in (
    ("Axial", "UpperArm"), ("UpperArm", "Forearm"), ("Forearm", "Hand"), ("Axial", "Thigh"), ("Thigh", "Shin"), ("Shin", "Foot"))}
LIMBS = ["UpperArm", "Forearm", "Hand", "Thigh", "Shin", "Foot"]


class Grid:
    """Distances to a part on a 1 cm grid, looked up instead of computed."""

    STEP = .01
    REACH = .10

    def __init__(self, solids, axial):
        boxes = [s.box(self.REACH) for s in solids]
        self.low = np.min([b[0] for b in boxes], 0)
        high = np.max([b[1] for b in boxes], 0)
        if axial:
            self.low[2] = 0
        n = np.ceil((high - self.low) / self.STEP).astype(int) + 1
        points = np.stack(np.meshgrid(*[self.low[i] + self.STEP * np.arange(n[i]) for i in range(3)], indexing="ij"), -1)
        self.values = sculpt.merge(points.reshape(-1, 3), solids).reshape(n)

    def __call__(self, p):
        q = (p - self.low) / self.STEP
        inside = ((q >= 0) & (q <= np.array(self.values.shape) - 1.001)).all(1)
        out = np.full(len(p), self.REACH)
        q = q[inside]
        i = q.astype(int)
        f = q - i
        total = np.zeros(len(q))
        for corner in np.ndindex(2, 2, 2):
            w = np.prod(np.where(corner, f, 1 - f), 1)
            total += w * self.values[i[:, 0] + corner[0], i[:, 1] + corner[1], i[:, 2] + corner[2]]
        out[inside] = total
        return out


class Body:
    def __init__(self, body, triangles=2600):
        sculpt.use(body)
        self.v = mesh.build(step=.008, triangles=triangles)[0]
        joints, weights = rig.weights(self.v)
        self.main = joints[np.arange(len(self.v)), weights.argmax(1)]
        self.sure = weights.max(1) > .9
        self.joints, self.weights = joints, weights
        self.inverse = np.linalg.inv(rig.bind())
        self.sides = np.array([b[-1] if b[:-1] in sculpt.BIND else "" for b in rig.BONES])
        self.parts = np.array([self.part(i) for i in range(len(rig.BONES))])
        self.solids = {}
        for name in ["Axial"] + LIMBS:
            self.solids[name] = Grid([s for s in sculpt.SOLIDS if s.limb == name], name == "Axial")

    def part(self, bone):
        return "Axial" if bone < 3 else rig.BONES[bone][:-1].replace("FingerTips", "Hand").replace("Fingers", "Hand")

    def skin(self, matrices):
        m = matrices @ self.inverse
        blend = (m[self.joints] * self.weights[:, :, None, None]).sum(1)
        return np.einsum("nij,nj->ni", blend[:, :3, :3], self.v) + blend[:, :3, 3]

    def depth(self, points, part, side, matrices):
        """Distance of points to a part in its pose; negative inside."""
        if part != "Axial":
            q = self.to_bind(points, matrices, part + side)
            return self.solids[part](q * ([1, 1, -1] if side == "L" else [1, 1, 1]))
        out = np.full(len(points), 1e3)
        for bone, low, high in (("Lumbar", -9, 1.17), ("Thorax", 1.17, 1.46), ("Head", 1.46, 9)):
            q = self.to_bind(points, matrices, bone)
            d = self.solids["Axial"](sculpt.mirrored(q))
            d = np.maximum(d, np.maximum(low - q[:, 1], q[:, 1] - high))
            out = np.minimum(out, d)
        return out

    def to_bind(self, points, matrices, bone):
        i = rig.BONES.index(bone)
        m = np.linalg.inv(self.inverse[i]) @ np.linalg.inv(matrices[i])
        return points @ m[:3, :3].T + m[:3, 3]


GEAR = {}


def gear_points(name):
    """Points inside the bars and plates, so that a thin bar inside a thigh is found as well."""
    if name not in GEAR:
        GEAR[name] = np.concatenate([p[::3] for p, _, _ in equipment.merged(equipment.MODELS[name]()).values()])
        if name in ("Barbell", "CurlBar", "Dumbbell"):
            half = np.abs(GEAR[name][:, 1]).max()
            y = np.linspace(-half, half, 160)
            GEAR[name] = np.concatenate([GEAR[name], np.stack([0 * y, y, 0 * y], 1)])
    return GEAR[name]


def check(body, clip, phase, matrices=None):
    """{(what, into what): depth in mm} for one moment; 0 where nothing touches."""
    m = pose.bones(clip, phase) if matrices is None else matrices
    skin = body.skin(m)
    found = {}

    def note(what, part, depth):
        found[(what, part)] = max(found.get((what, part), 0), depth * 1000)

    sides, parts = body.sides, body.parts
    # Two hands around one short handle overlap on purpose.
    held = clip.get("held")
    shared = held is not None and held["kind"] in ("dumbbell", "kettlebell") and not held.get("oneHand")
    for part in ["Axial"] + LIMBS:
        for side in ([""] if part == "Axial" else ["R", "L"]):
            for other in LIMBS:
                for s in "RL":
                    if shared and part == other == "Hand":
                        continue
                    if (part, side) == (other, s) or (side in ("", s) and frozenset((part, other)) in NEIGHBOURS):
                        continue
                    mine = body.sure & (parts[body.main] == other) & (sides[body.main] == s)
                    d = body.depth(skin[mine], part, side, m)
                    note(other + s, part + side, -d.min())
    # An upper arm in the ribs is only wrong away from the shoulder.
    for s in "RL":
        for other, near in (("UpperArm", .16), ("Thigh", .22)):
            i = rig.BONES.index(other + s)
            mine = body.sure & (body.main == i)
            p = skin[mine]
            far = np.linalg.norm(p - m[i][:3, 3], axis=1) > near
            if far.any():
                note(other + s, "Axial", -body.depth(p[far], "Axial", "", m).min())

    for name, world in pose.equipment(clip, m):
        if name in ("Wall", "PullUpBar", "Bench", "Box"):
            local = (skin - world[:3, 3]) @ np.linalg.inv(world[:3, :3]).T
            if name == "Wall":
                inside = np.where((np.abs(local[:, 2]) < .65) & (local[:, 1] < 2.1), local[:, 0], -1)
            elif name == "PullUpBar":
                hands = np.isin(parts[body.main], ["Hand"])
                inside = np.where(hands, -1, .0155 - np.hypot(local[:, 0], local[:, 1] - 2.1))
            else:
                length = 1.04 if name == "Bench" else .46
                inside = np.minimum.reduce([local[:, 0], length - local[:, 0], .145 - np.abs(local[:, 2]), .4 - local[:, 1], local[:, 1] - .3])
            worst = inside.argmax()
            note("Skin", name, inside[worst])
            continue
        p = gear_points(name) @ world[:3, :3].T + world[:3, 3]
        for part in ["Axial"] + LIMBS:
            if part == "Hand":
                continue
            for side in ([""] if part == "Axial" else ["R", "L"]):
                note(name, part + side, -body.depth(p, part, side, m).min())
        note(name, "Floor", -p[:, 1].min())
    note("Skin", "Floor", -skin[:, 1].min())
    return found


def scan(body, clip, samples=12):
    worst = {}
    for k in range(samples):
        for key, depth in check(body, clip, k / samples).items():
            if depth > worst.get(key, (0, 0))[0]:
                worst[key] = (depth, k / samples)
    return worst


def main():
    chosen = sys.argv[1:]
    limit = 12
    for name in ("male", "female"):
        body = Body(name)
        rows = []
        for clip_id, clip in pose.CLIPS.items():
            if chosen and clip_id not in chosen:
                continue
            for (what, part), (depth, phase) in scan(body, clip).items():
                if depth > limit:
                    rows.append((depth, clip_id, what, part, phase))
        print(f"{name}: {len(rows)} places in {len({r[1] for r in rows})} exercises deeper than {limit} mm")
        for depth, clip_id, what, part, phase in sorted(rows, reverse=True):
            print(f"  {depth:4.0f} mm  {clip_id:24} {what} in {part}, at {phase:.2f}")


if __name__ == "__main__":
    main()
