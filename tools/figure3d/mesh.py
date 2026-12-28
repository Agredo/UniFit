"""Turns the sculpture into a triangle mesh with clean borders between the muscles."""
import fast_simplification
import numpy as np
from skimage.measure import marching_cubes

import sculpt


def gradient(field, p, e=1e-3):
    g = np.stack([field(p + e * axis) - field(p - e * axis) for axis in np.eye(3)], 1)
    return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)


def build(step=.005, triangles=12000):
    """Right half, reduced, then mirrored. Returns positions, normals, triangles, surface per triangle."""
    field, axes = sculpt.grid(step)
    # Cut exactly in the middle: the half mesh ends at z = 0.
    middle = int(round(-axes[2][0] / step))
    v, f, *_ = marching_cubes(field[:, :, middle:], 0, spacing=(step,) * 3)
    v += [axes[0][0], axes[1][0], 0]
    v, f = fast_simplification.simplify(v.astype(np.float32), f.astype(np.int32), target_count=triangles, agg=4)
    v = v.astype(np.float64)

    used = np.unique(f)
    remap = np.full(len(v), -1)
    remap[used] = np.arange(len(used))
    v, f = v[used], remap[f]
    rim = np.zeros(len(v), bool)
    edges = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    unique, count = np.unique(edges, axis=0, return_counts=True)
    rim[unique[count == 1].ravel()] = True

    for _ in range(3):
        move = -gradient(sculpt.body, v) * np.clip(sculpt.body(v), -.004, .004)[:, None]
        v += move
        v[rim, 2] = 0
    v[~rim, 2] = np.maximum(v[~rim, 2], 1e-4)

    # Outward faces.
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    if (n * gradient(sculpt.body, v[f].mean(1))).sum() < 0:
        f = f[:, ::-1]

    v, f, labels = split_by_surface(v, f, sculpt.surface_fields(v))
    rim = np.abs(v[:, 2]) < 1e-9

    left = v * [1, 1, -1]
    index = np.arange(len(v)) + len(v)
    index[rim] = np.flatnonzero(rim)
    v = np.concatenate([v, left])
    f = np.concatenate([f, index[f][:, ::-1]])
    labels = np.concatenate([labels, labels])
    used = np.unique(f)
    remap = np.full(len(v), -1)
    remap[used] = np.arange(len(used))
    v, f = v[used], remap[f]
    return v, gradient(sculpt.body, v), f, labels


def split_by_surface(v, f, fields):
    """Cuts every triangle along the line where another surface starts to win."""
    owner = fields.argmin(1)
    points = list(v)
    cuts = {}

    def cut(a, b):
        key = (min(a, b), max(a, b))
        if key not in cuts:
            i, j = key
            la, lb = owner[i], owner[j]
            di, dj = fields[i, lb] - fields[i, la], fields[j, la] - fields[j, lb]
            t = np.clip(di / max(di + dj, 1e-12), .12, .88)
            points.append(v[i] * (1 - t) + v[j] * t)
            cuts[key] = len(points) - 1
        return cuts[key]

    faces, labels = [], []

    def add(label, *triangle):
        faces.append(triangle)
        labels.append(label)

    for a, b, c in f:
        la, lb, lc = owner[a], owner[b], owner[c]
        if la == lb == lc:
            add(la, a, b, c)
        elif la != lb and lb != lc and la != lc:
            ab, bc, ca = cut(a, b), cut(b, c), cut(c, a)
            points.append((points[ab] + points[bc] + points[ca]) / 3)
            m = len(points) - 1
            for corner, out, back in ((a, ab, ca), (b, bc, ab), (c, ca, bc)):
                add(owner[corner], corner, out, m)
                add(owner[corner], corner, m, back)
        else:
            while not (owner[b] == owner[c]):   # rotate until `a` is the odd one out
                a, b, c = b, c, a
            ab, ca = cut(a, b), cut(c, a)
            add(owner[a], a, ab, ca)
            add(owner[b], ab, b, c)
            add(owner[b], ab, c, ca)
    return np.array(points), np.array(faces), np.array(labels)
