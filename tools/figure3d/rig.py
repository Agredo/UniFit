"""Bones and skin weights. Mirrors UniFit.Motion/FigureRig.cs: a bone's y axis runs along the segment,
its z axis is the front of the segment, x = y cross z. Bones are not nested, so a pose can be applied
to each of them directly."""
import numpy as np

import sculpt

BONES = ["Lumbar", "Thorax", "Head",
         "UpperArmR", "ForearmR", "HandR", "ThighR", "ShinR", "FootR",
         "UpperArmL", "ForearmL", "HandL", "ThighL", "ShinL", "FootL",
         "FingersR", "FingerTipsR", "FingersL", "FingerTipsL"]
MIRROR = np.array([1, 1, -1.])


def frame(origin, direction, front):
    """4x4, columns = axes and origin."""
    y = sculpt.unit(direction)
    z = sculpt.unit(front - y * (front @ y))
    m = np.eye(4)
    m[:3, 0], m[:3, 1], m[:3, 2], m[:3, 3] = np.cross(y, z), y, z, origin
    return m


def bind():
    out = []
    for name in BONES:
        side = name[-1] if name[:-1] in sculpt.BIND else ""
        o, d, f = sculpt.BIND[name[:-1] if side else name]
        out.append(frame(o * MIRROR, d * MIRROR, f * MIRROR) if side == "L" else frame(o, d, f))
    return np.stack(out)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def weights(v, softness=.011):
    limbs = ["Axial", "UpperArm", "Forearm", "Hand", "Thigh", "Shin", "Foot"]
    d = np.stack([sculpt.limb_fields(v, limb) for limb in limbs], 1)
    # Wide joints (shoulder, hip) need a wider blend than elbows and knees.
    e = np.exp(-(d - d.min(1, keepdims=True)) / softness)
    e /= e.sum(1, keepdims=True)

    # The lower half of the glutes moves with the thigh.
    glutes = np.exp(-np.maximum(sculpt.merge(sculpt.mirrored(v), [s for s in sculpt.SOLIDS if s.surface == "Glutes"]), 0) / .008)
    share = .45 * glutes * (1 - smoothstep(.86, .97, v[:, 1])) * e[:, 0]
    e[:, 0] -= share
    e[:, 4] += share

    w = np.zeros((len(v), len(BONES)))
    y, z = v[:, 1], np.abs(v[:, 2])
    up = smoothstep(sculpt.WAIST[1] - .08, sculpt.WAIST[1] + .08, y)
    skull = smoothstep(sculpt.CHEST[1] + .01, sculpt.CHEST[1] + .13, y) * (1 - smoothstep(.07, .12, z))
    w[:, 0] = e[:, 0] * (1 - up)
    w[:, 1] = e[:, 0] * up * (1 - skull)
    w[:, 2] = e[:, 0] * up * skull
    right = v[:, 2] >= 0
    for i in range(6):
        w[right, 3 + i] = e[right, 1 + i]
        w[~right, 9 + i] = e[~right, 1 + i]

    # The hand is one solid; its fingers take over behind the knuckles. The thumb stays with the palm.
    wrist, along, front = sculpt.BIND["Hand"]
    q = sculpt.mirrored(v) - wrist
    fingers = smoothstep(.074, .092, q @ along) * (1 - smoothstep(.040, .046, q @ front))
    tips = smoothstep(.112, .130, q @ along)
    for hand, first in ((5, 15), (11, 17)):
        w[:, first] = w[:, hand] * fingers * (1 - tips)
        w[:, first + 1] = w[:, hand] * fingers * tips
        w[:, hand] *= 1 - fingers

    # Four bones per vertex, the usual limit of game engines.
    joints = np.argsort(-w, 1)[:, :4]
    top = np.take_along_axis(w, joints, 1)
    top[top < .004] = 0
    joints[top == 0] = 0
    return joints.astype(np.uint8), (top / top.sum(1, keepdims=True)).astype(np.float32)


def curl(hand, side, grip):
    """Matrices of the two finger bones for a hand matrix. grip: 0 = open, 1 = around a bar."""
    def bend(at, degrees):
        a = np.radians(degrees) * grip * (1 if side == "R" else -1)
        m = np.eye(4)
        m[:2, :2] = [[np.cos(a), -np.sin(a)], [np.sin(a), np.cos(a)]]
        m[1, 3] = at
        return m
    fingers = hand @ bend(.083, FINGER_BEND)
    return fingers, fingers @ bend(.038, FINGER_BEND)


FINGER_BEND = 88
