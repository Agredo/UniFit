"""Python port of ClipSampler, PoseSolver and FigureRig, only used to check the model and for previews."""
import json
import pathlib

import numpy as np

import rig
import sculpt as s

ROOT = pathlib.Path(__file__).resolve().parents[2]
CLIPS = {c["id"]: c for c in json.loads((ROOT / "UniFit.Data/Content/animations.json").read_text("utf-8"))}
X, Y, Z = np.eye(3)


def sample(clip, phase):
    phase %= 1
    keys = clip["keys"]
    for a, b in zip(keys, keys[1:]):
        if a["t"] <= phase <= b["t"]:
            u = (phase - a["t"]) / max(1e-6, b["t"] - a["t"])
            u = u * u * (3 - 2 * u)
            out = {}
            for name in a:
                if a[name] is None or b[name] is None:
                    out[name] = a[name] if u < .5 else b[name]
                else:
                    out[name] = np.array(a[name], float) * (1 - u) + np.array(b[name], float) * u
            return out
    return keys[-1]


def direction(deg):
    return np.array([np.cos(np.radians(deg)), np.sin(np.radians(deg)), 0.])


def safe(v, fallback):
    n = np.linalg.norm(v)
    return v / n if n > 1e-6 else fallback


def turn(v, axis, deg):
    a = np.radians(deg)
    return v * np.cos(a) + np.cross(axis, v) * np.sin(a) + axis * (axis @ v) * (1 - np.cos(a))


def bones(clip, phase):
    """World matrices in the order of rig.BONES, like FigureRig.Place."""
    k = sample(clip, phase)
    lower, upper, up_head = direction(k["spine"][0]), direction(k["spine"][1]), direction(k["head"])
    hip_right = turn(Z, lower, k["roll"])
    shoulder_right = turn(Z, upper, k["roll"] + k["twist"])
    head_right = turn(Z, up_head, k["roll"] + k["twist"])
    pelvis = np.array(k["pelvis"], float)
    waist = pelvis + lower * s.LUMBAR
    chest = waist + upper * s.THORAX
    out = {"Lumbar": rig.frame(pelvis, lower, np.cross(lower, hip_right)),
           "Thorax": rig.frame(waist, upper, np.cross(upper, shoulder_right)),
           "Head": rig.frame(chest, up_head, np.cross(up_head, head_right))}

    def limb(space, root, up, right, target, pole, l1, l2):
        orient = (lambda v: np.array(v, float)) if space == "world" else (
            lambda v: up * v[0] + np.cross(up, right) * v[1] + right * v[2])
        target = np.array(target, float) if space == "world" else root + orient(target)
        pole = orient(pole)
        axis = safe(target - root, -Y)
        d = np.clip(np.linalg.norm(target - root), abs(l1 - l2) + .001, l1 + l2 - .001)
        along = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
        bend = safe(pole - axis * (pole @ axis), safe(np.cross(axis, Z), X))
        return root + axis * along + bend * np.sqrt(max(0, l1 * l1 - along * along)), root + axis * d, bend

    for side, sign in (("R", 1), ("L", -1)):
        shoulder = chest + shoulder_right * sign * s.SHOULDER_HALF
        elbow, wrist, bend = limb(clip["handSpace"], shoulder, upper, shoulder_right, k["hand" + side], k["elbow" + side],
                                  s.UPPER_ARM, s.FOREARM)
        fore = safe(wrist - elbow, -Y)
        hand = fore if k["palm"] is None else direction(k["palm"])
        out["UpperArm" + side] = rig.frame(shoulder, elbow - shoulder, -bend)
        out["Forearm" + side] = rig.frame(elbow, fore, -bend)
        thumb = bent_front(fore, -bend, hand) if k["palm"] is None else -sign * shoulder_right
        out["Hand" + side] = rig.frame(wrist, hand, thumb)
        hip = pelvis + hip_right * sign * s.HIP_HALF
        knee, ankle, bend = limb(clip["footSpace"], hip, lower, hip_right, k["ankle" + side], k["knee" + side], s.THIGH, s.SHIN)
        shin = safe(ankle - knee, -Y)
        foot = direction(k["foot" + side])
        out["Thigh" + side] = rig.frame(hip, knee - hip, bend)
        out["Shin" + side] = rig.frame(knee, shin, bend)
        out["Foot" + side] = rig.frame(ankle, foot, bent_front(shin, bend, foot))
    return np.stack([out[b] for b in rig.BONES])


def bent_front(parent, front, child):
    """Front of a hand or foot: the shortest turn from the parent segment to the child, applied to the front."""
    front = safe(front - parent * (front @ parent), X)
    axis = np.cross(parent, child)
    sin, cos = np.linalg.norm(axis), parent @ child
    if sin < 1e-6:
        return front if cos > 0 else -front
    axis /= sin
    return front * cos + np.cross(axis, front) * sin + axis * (axis @ front) * (1 - cos)


def skin(v, n, joints, weights, matrices):
    m = matrices @ np.linalg.inv(rig.bind())
    blend = (m[joints] * weights[:, :, None, None]).sum(1)
    p = np.einsum("nij,nj->ni", blend[:, :3, :3], v) + blend[:, :3, 3]
    q = np.einsum("nij,nj->ni", blend[:, :3, :3], n)
    return p, q / np.linalg.norm(q, axis=1, keepdims=True)
