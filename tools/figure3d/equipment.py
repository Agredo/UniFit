"""Weights and furniture for the exercises. Every model is a list of (material, positions, normals, triangles).

Held weights: origin = middle of the grip, y = axis of the bar. Furniture: origin on the floor, axes of the scene."""
import numpy as np

COLORS = {"Metal": "#B7C2BC", "Iron": "#3F4A44", "Pad": "#2F6B52", "Frame": "#5C6B62", "Wall": "#3A4A40", "Floor": "#22382C"}
SIDES = 40


def circle(radius, y, sides=SIDES, center=(0, 0)):
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    return np.stack([center[0] + radius * np.cos(a), np.full(sides, y), center[1] - radius * np.sin(a)], 1)


def loft(material, rings, smooth=False, closed=False):
    """Skin between rings that wind to the left around the direction from ring to ring."""
    parts = []
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    n = len(rings[0])
    for a, b in pairs:
        i, j = np.arange(n), (np.arange(n) + 1) % n
        p = np.concatenate([a, b])
        f = np.concatenate([np.stack([i, j, n + j], 1), np.stack([i, n + j, n + i], 1)])
        parts.append((p, f))
    if smooth:
        p = np.concatenate(rings)
        m = len(rings)
        f = np.concatenate([(f % n) + n * ((k + f // n) % m) for k, (_, f) in enumerate(parts)])
        parts = [(p, f)]
    return [(material, p, normals(p, f), f) for p, f in parts]


def normals(p, f):
    face = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
    out = np.zeros_like(p)
    for c in range(3):
        np.add.at(out, f[:, c], face)
    length = np.linalg.norm(out, axis=1, keepdims=True)
    return np.where(length > 1e-12, out / np.maximum(length, 1e-12), [0, 1, 0])


def cap(material, ring, up):
    p = np.concatenate([ring, ring.mean(0, keepdims=True)])
    i, n = np.arange(len(ring)), len(ring)
    f = np.stack([i, (i + 1) % n, np.full(n, n)], 1)
    return [(material, p, normals(p, f if up else f[:, ::-1]), f if up else f[:, ::-1])]


def turned(material, profile, sides=SIDES):
    """Solid of revolution around y; profile = (radius, y) from the bottom to the top."""
    rings = [circle(r, y, sides) for r, y in profile]
    return cap(material, rings[0], False) + loft(material, rings) + cap(material, rings[-1], True)


def disc(material, radius, y0, y1, bevel=.006, hub=0.):
    out = [(radius - bevel, y0), (radius, y0 + bevel), (radius, y1 - bevel), (radius - bevel, y1)]
    if hub:     # a recess on both faces, as cast plates have
        inner, d = radius * .80, (y1 - y0) * .22
        out = [(hub, y0), (hub + .004, y0 + d), (inner - .004, y0 + d), (inner, y0)] + out + [
            (inner, y1), (inner - .004, y1 - d), (hub + .004, y1 - d), (hub, y1)]
    return turned(material, out)


def tube(material, path, radius, sides=16, closed=False):
    """Round bar along a path in the x-y plane."""
    path = np.asarray(path, float)
    ahead = np.roll(path, -1, 0) if closed else np.concatenate([path[1:], path[-1:]])
    behind = np.roll(path, 1, 0) if closed else np.concatenate([path[:1], path[:-1]])
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)[:, None]
    rings = []
    for p, t in zip(path, ahead - behind):
        t = t / np.linalg.norm(t)
        side = np.cross(t, [0, 0, 1])
        rings.append(p + radius * (np.cos(a) * side + np.sin(a) * np.cross(t, side)))
    out = loft(material, rings, smooth=True, closed=closed)
    if not closed:
        out += cap(material, rings[0], False) + cap(material, rings[-1], True)
    return out


def rounded(material, low, high, corner, bevel=.008):
    """Box with rounded upright edges and a bevel at the top and the bottom."""
    low, high = np.asarray(low, float), np.asarray(high, float)

    def ring(y, inset):
        points = []
        r = max(corner - inset, .001)
        for sx, sz, start in ((1, -1, 0), (-1, -1, 90), (-1, 1, 180), (1, 1, 270)):
            cx = (high if sx > 0 else low)[0] - sx * (inset + r)
            cz = (high if sz > 0 else low)[2] - sz * (inset + r)
            for a in np.radians(np.linspace(start, start + 90, 7)):
                points.append((cx + r * np.cos(a), y, cz - r * np.sin(a)))
        return np.array(points)
    steps = [(low[1], bevel), (low[1] + bevel, 0), (high[1] - bevel, 0), (high[1], bevel)]
    rings = [ring(y, i) for y, i in steps]
    return cap(material, rings[0], False) + loft(material, rings) + cap(material, rings[-1], True)


def mirrored(profile):
    return profile + [(r, -y) for r, y in reversed(profile)]


def dumbbell():
    out = turned("Metal", [(.0145, -.062), (.0165, -.03), (.0165, .03), (.0145, .062)])
    for sign in (-1, 1):
        for radius, a, b in ((.056, .060, .084), (.047, .085, .104)):
            out += disc("Iron", radius, min(sign * a, sign * b), max(sign * a, sign * b), hub=.020)
        out += turned("Metal", sorted([(.017, sign * .104), (.017, sign * .112), (.012, sign * .116)], key=lambda p: p[1]))
    return out


def loaded_bar(half, plates, bent=False):
    out = []
    if bent:
        y = np.linspace(-half, half, 121)
        path = np.stack([.022 * np.cos(y / .30 * 4 * np.pi) * np.clip((.30 - np.abs(y)) / .05, 0, 1), y, 0 * y], 1)
        out += tube("Metal", path, .0135)
    else:
        out += turned("Metal", [(.0145, -half), (.0145, half)])
    for sign in (-1, 1):
        def span(a, b):
            return min(sign * a, sign * b), max(sign * a, sign * b)
        first = plates[0][1]
        out += turned("Metal", [(.031, span(first - .022, first)[0]), (.031, span(first - .022, first)[1])])
        out += turned("Metal", [(.024, span(first, half + .004)[0]), (.024, span(first, half + .004)[1])])
        for radius, a, b in plates:
            out += disc("Iron", radius, *span(a, b), hub=.045)
    return out


def kettlebell():
    a = np.linspace(-1.05, np.pi + 1.05, 40)
    # The grip is at the origin and the ball hangs along +y, as the arms do.
    handle = np.stack([.056 * np.cos(a), .046 - .046 * np.sin(a) * 1.0, 0 * a], 1)
    out = tube("Metal", handle[::-1], .0145)
    ys = np.linspace(-1, 1, 30)
    out += [part for part in loft("Iron", [circle(max(.088 * np.sqrt(max(1 - y * y, 0)), .001), .158 + .084 * y) for y in ys], smooth=True)]
    out += disc("Iron", .055, .232, .246)
    return out


def feet(xs, z, height):
    out = []
    for x in xs:
        for s in (-1, 1):
            out += rounded("Frame", (x - .018, .012, s * z - .018), (x + .018, height, s * z + .018), .006, .002)
        out += rounded("Frame", (x - .022, 0, -z - .05), (x + .022, .032, z + .05), .010, .004)
    return out


def bench(length):
    out = rounded("Pad", (0, .325, -.145), (length, .400, .145), .035, .016)
    out += rounded("Frame", (.05, .295, -.03), (length - .05, .327, .03), .008, .003)
    return out + feet((.10, length - .10), .10, .327)


def pull_up_bar():
    out = [(m, p[:, [0, 2, 1]] * [1, 1, -1] + [0, 2.1, 0], n[:, [0, 2, 1]] * [1, 1, -1], f)
           for m, p, n, f in turned("Metal", [(.0155, -.66), (.0155, .66)])]
    for s in (-1, 1):
        out += rounded("Frame", (-.028, .03, s * .66 - .028), (.028, 2.15, s * .66 + .028), .008, .004)
        out += rounded("Frame", (-.45, 0, s * .66 - .035), (.45, .045, s * .66 + .035), .012, .006)
    out += rounded("Frame", (-.445, .005, -.64), (-.395, .040, .64), .008, .004)
    return out


def wall():
    return rounded("Wall", (0, 0, -.65), (.06, 2.1, .65), .01, .008)


MODELS = {
    "Dumbbell": dumbbell, "Kettlebell": kettlebell,
    "Barbell": lambda: loaded_bar(.80, [(.170, .590, .628), (.125, .630, .655)]),
    "CurlBar": lambda: loaded_bar(.50, [(.115, .385, .412), (.085, .414, .436)], bent=True),
    "Bench": lambda: bench(1.04), "Box": lambda: bench(.46), "PullUpBar": pull_up_bar, "Wall": wall,
    "Floor": lambda: disc("Floor", 1.7, -.025, 0, bevel=.012),
}


def merged(parts):
    """One mesh per material."""
    out = {}
    for m, p, n, f in parts:
        q = out.setdefault(m, [[], [], [], 0])
        q[0].append(p)
        q[1].append(n)
        q[2].append(f + q[3])
        q[3] += len(p)
    return {m: tuple(np.concatenate(x) for x in q[:3]) for m, q in out.items()}
