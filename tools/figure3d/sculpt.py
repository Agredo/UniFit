"""The shape of the figure: solids for bones, flesh and muscles, in the bind pose.

Axes and units are those of UniFit.Motion: metres, x = where the figure looks, y = up, z = its right.
Only the right half is described; z is mirrored.
"""
from dataclasses import dataclass

import numpy as np

# Same numbers as UniFit.Motion/Skeleton.cs (Proportions). FigureModelTests checks that they agree.
THIGH, SHIN, FOOT = .43, .43, .19
LUMBAR, THORAX, NECK = .24, .26, .225
UPPER_ARM, FOREARM, HAND = .29, .26, .09
HIP_HALF, SHOULDER_HALF = .09, .17

MUSCLES = ["Chest", "Shoulders", "Biceps", "Triceps", "Forearms", "UpperBack", "Lats", "LowerBack", "Abs",
           "Obliques", "HipFlexors", "Glutes", "Quads", "Hamstrings", "Adductors", "Abductors", "Calves"]
SURFACES = ["Body", "Hair", "Shoes", "Top", "Shorts"] + MUSCLES


def vec(*v):
    return np.array(v, dtype=np.float64)


def unit(v):
    return v / np.linalg.norm(v)


X, Y, Z = np.eye(3)
ARM_ANGLE, LEG_ANGLE = np.radians(48), np.radians(4)

PELVIS = vec(0, .93, 0)
WAIST = PELVIS + LUMBAR * Y
CHEST = WAIST + THORAX * Y
HEAD = CHEST + NECK * Y
arm = vec(0, -np.sin(ARM_ANGLE), np.cos(ARM_ANGLE))
leg = vec(0, -np.cos(LEG_ANGLE), np.sin(LEG_ANGLE))
SHOULDER = CHEST + SHOULDER_HALF * Z
ELBOW = SHOULDER + UPPER_ARM * arm
WRIST = ELBOW + FOREARM * arm
HIP = PELVIS + HIP_HALF * Z
KNEE = HIP + THIGH * leg
ANKLE = KNEE + SHIN * leg

# Bind pose: name -> (origin, direction, front). The left side is mirrored in rig.py.
BIND = {
    "Lumbar": (PELVIS, Y, X), "Thorax": (WAIST, Y, X), "Head": (CHEST, Y, X),
    "UpperArm": (SHOULDER, arm, X), "Forearm": (ELBOW, arm, X), "Hand": (WRIST, arm, X),
    "Fingers": (WRIST + .083 * arm, arm, X), "FingerTips": (WRIST + .121 * arm, arm, X),
    "Thigh": (HIP, leg, X), "Shin": (KNEE, leg, X), "Foot": (ANKLE, X, Y),
}


@dataclass
class Solid:
    surface: str
    limb: str          # Axial or a limb bone; decides the skinning weights
    kind: str          # "cone" or "ball"
    a: np.ndarray
    b: np.ndarray      # cone: other end, ball: radii
    r: object          # cone: (r1, r2), ball: 3x3 rows = axes
    k: float           # width of the smooth joint to the rest
    power: float = 2   # ball: above 2 it gets boxier

    def distance(self, p):
        if self.kind == "cone":
            ab = self.b - self.a
            t = np.clip((p - self.a) @ ab / (ab @ ab), 0, 1)
            return np.linalg.norm(p - self.a - t[:, None] * ab, axis=1) - (self.r[0] + (self.r[1] - self.r[0]) * t)
        q = (p - self.a) @ self.r.T
        k0 = np.linalg.norm(q / self.b, axis=1) if self.power == 2 else (
            (np.abs(q / self.b) ** self.power).sum(1) ** (1 / self.power))
        k1 = np.linalg.norm(q / self.b ** 2, axis=1)
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)

    def box(self, margin):
        if self.kind == "cone":
            r = max(self.r)
            return np.minimum(self.a, self.b) - r - margin, np.maximum(self.a, self.b) + r + margin
        half = np.sqrt(((self.r * self.b[:, None]) ** 2).sum(0)) * (1 if self.power == 2 else 1.25)
        return self.a - half - margin, self.a + half + margin


SOLIDS: list[Solid] = []
FIGURE = "male"
GIRTH: dict[str, float] = {}    # thickness of the limbs, 1 = male


def cone(surface, limb, a, b, r1, r2, k=.02):
    g = GIRTH.get(limb, 1)
    SOLIDS.append(Solid(surface, limb, "cone", np.asarray(a, float), np.asarray(b, float), (r1 * g, r2 * g), k))


def ball(surface, limb, center, radii, up=Y, front=X, k=.02, power=2):
    """radii: to the front, along `up`, sideways."""
    up = unit(np.asarray(up, float))
    front = unit(front - up * (front @ up))
    SOLIDS.append(Solid(surface, limb, "ball", np.asarray(center, float), np.asarray(radii, float),
                        np.stack([front, up, np.cross(front, up)]), k, power))


def on(bone, length, t, front=0., side=0.):
    """A point on a limb: fraction along it, metres to the front, metres outwards."""
    origin, direction, f = BIND[bone]
    g = GIRTH.get(bone, 1)
    return origin + direction * (t * length) + f * (front * g) + np.cross(f, -direction) * (side * g)


def limb_ball(surface, bone, length, t, front, side, half, depth, width, k=.012, tilt=0.):
    direction, g = BIND[bone][1], GIRTH.get(bone, 1)
    outward = np.cross(X, -direction)
    ball(surface, bone, on(bone, length, t, front, side), (depth * g, half, width * g), up=direction + outward * tilt, k=k)


def trunk():
    a = "Axial"
    ball("Body", a, (0, 1.285, 0), (.100, .185, .138), k=.03)
    ball("Body", a, (-.008, 1.375, 0), (.080, .085, .150), k=.03)
    ball("Body", a, (.004, 1.10, 0), (.080, .17, .118), k=.04)
    ball("Body", a, (-.002, .955, 0), (.088, .105, .140), k=.04)
    cone("Body", a, (-.018, 1.42, 0), (-.004, 1.58, 0), .055, .050, k=.03)
    cone("Body", a, (.0, 1.425, .03), (-.004, 1.43, .165), .036, .040, k=.03)
    cone("Body", a, (.030, 1.435, .012), (-.010, 1.585, .050), .012, .013, k=.02)     # neck muscle

    ball("Chest", a, (.060, 1.342, .074), (.040, .064, .074), up=vec(-.24, 1, 0), k=.018, power=3.2)
    cone("Chest", a, (.062, 1.352, .115), (.026, 1.392, .172), .034, .026, k=.022)
    for y, h, x in ((1.236, .036, .068), (1.170, .036, .068), (1.104, .036, .067)):
        ball("Abs", a, (x, y, .035), (.026, h, .037), k=.012, power=3)
    ball("Abs", a, (.060, 1.020, .029), (.030, .062, .036), up=vec(0, 1, .12), k=.014, power=2.5)
    ball("Obliques", a, (.012, 1.095, .088), (.070, .100, .040), up=vec(-.20, 1, .05), k=.026)
    ball("Obliques", a, (.038, 1.195, .096), (.040, .062, .036), up=vec(-.5, 1, .1), k=.026)

    cone("UpperBack", a, (-.036, 1.545, .020), (-.022, 1.462, .130), .030, .027, k=.03)
    cone("UpperBack", a, (-.050, 1.500, .010), (-.062, 1.420, .060), .032, .040, k=.03)
    ball("UpperBack", a, (-.062, 1.385, .058), (.042, .085, .074), up=vec(0, 1, .2), k=.022)
    ball("UpperBack", a, (-.066, 1.365, .118), (.034, .056, .046), up=vec(0, 1, -.5), k=.022)
    cone("UpperBack", a, (-.078, 1.40, .014), (-.076, 1.27, .012), .026, .016, k=.022)
    ball("Lats", a, (-.044, 1.250, .104), (.052, .118, .048), up=vec(.10, 1, .35), k=.022)
    cone("Lats", a, (-.064, 1.205, .070), (-.062, 1.100, .050), .040, .026, k=.022)
    cone("LowerBack", a, (-.070, 1.225, .024), (-.066, 1.01, .030), .024, .031, k=.018)

    ball("Glutes", a, (-.058, .925, .074), (.062, .084, .074), up=vec(-.1, 1, .2), k=.022)
    ball("Abductors", a, (.002, .950, .116), (.058, .074, .042), k=.026)
    ball("HipFlexors", a, (.044, .915, .086), (.040, .072, .040), up=vec(.10, 1, .50), k=.026)


def head():
    a = "Axial"
    ball("Body", a, (-.006, 1.672, 0), (.094, .098, .076), k=.03)
    ball("Body", a, (.036, 1.612, 0), (.054, .056, .050), k=.03)
    ball("Body", a, (.072, 1.578, 0), (.018, .016, .022), k=.02)
    cone("Body", a, (.088, 1.668, 0), (.104, 1.632, 0), .008, .012, k=.012)
    ball("Body", a, (-.004, 1.645, .077), (.018, .029, .009), k=.006)
    ball("Hair", a, (-.018, 1.692, 0), (.098, .092, .084), up=vec(.25, 1, 0), k=.006)
    ball("Hair", a, (-.050, 1.640, 0), (.056, .066, .072), k=.012)


def limbs():
    u = ("UpperArm", UPPER_ARM)
    cone("Body", "UpperArm", SHOULDER, ELBOW, .040, .033)
    limb_ball("Shoulders", *u, .14, .000, .010, .088, .060, .052, k=.016)
    limb_ball("Shoulders", *u, .16, .026, .004, .078, .034, .040, k=.012, tilt=-.08)
    limb_ball("Shoulders", *u, .16, -.026, .004, .078, .034, .040, k=.012, tilt=-.08)
    limb_ball("Biceps", *u, .60, .021, -.002, .092, .032, .034, k=.010)
    limb_ball("Triceps", *u, .52, -.021, .012, .105, .031, .028, k=.010)
    limb_ball("Triceps", *u, .56, -.022, -.013, .095, .030, .026, k=.010)

    f = ("Forearm", FOREARM)
    cone("Body", "Forearm", ELBOW, WRIST, .034, .023)
    limb_ball("Forearms", *f, .26, .010, .015, .095, .031, .027, k=.012, tilt=-.08)
    limb_ball("Forearms", *f, .28, .002, -.014, .100, .032, .025, k=.012, tilt=.06)
    limb_ball("Forearms", *f, .34, -.016, .002, .100, .020, .024, k=.012)

    # The palm faces the thigh; the thumb points to the front.
    h = ("Hand", HAND)
    limb_ball("Body", *h, .50, .002, .0, .050, .040, .017, k=.014)
    for i, reach in enumerate((.072, .082, .076, .060)):
        front = .029 - i * .0185
        cone("Body", "Hand", on(*h, .92, front, .0), on(*h, .92 + reach / HAND, front * .92, -.012), .0105, .0082, k=.006)
    cone("Body", "Hand", on(*h, .25, .022, -.004), on(*h, .95, .062, -.014), .0145, .0098, k=.012)

    t = ("Thigh", THIGH)
    cone("Body", "Thigh", HIP, KNEE, .070, .047)
    limb_ball("Quads", *t, .46, .042, .004, .200, .038, .042, k=.012)
    limb_ball("Quads", *t, .50, .016, .038, .200, .050, .036, k=.012, tilt=-.05)
    limb_ball("Quads", *t, .72, .026, -.026, .095, .034, .030, k=.012, tilt=.08)
    limb_ball("Hamstrings", *t, .52, -.038, .021, .195, .038, .033, k=.012)
    limb_ball("Hamstrings", *t, .52, -.038, -.019, .195, .037, .032, k=.012)
    limb_ball("Adductors", *t, .27, .000, -.042, .145, .050, .038, k=.014, tilt=.12)
    ball("Body", "Shin", KNEE + .026 * X, (.030, .036, .031), k=.018)

    s = ("Shin", SHIN)
    cone("Body", "Shin", KNEE, ANKLE, .043, .031)
    limb_ball("Body", *s, .36, .012, .010, .130, .030, .028, k=.02)
    limb_ball("Calves", *s, .27, -.032, .017, .112, .035, .030, k=.010)
    limb_ball("Calves", *s, .30, -.032, -.018, .118, .036, .030, k=.010)
    limb_ball("Calves", *s, .52, -.020, .0, .120, .026, .032, k=.012)

    # Shoe; its sole is the floor (y = 0).
    z = ANKLE[2]
    cone("Shoes", "Foot", (-.022, .040, z), (.075, .034, z + .004), .039, .036, k=.02)
    cone("Shoes", "Foot", (.075, .032, z + .004), (.165, .026, z + .008), .036, .028, k=.02)
    cone("Shoes", "Foot", (-.006, .088, z), (.030, .060, z), .036, .036, k=.015)
    cone("Shoes", "Foot", (.110, .028, z + .018), (.150, .026, z + .020), .028, .024, k=.02)


def female_trunk():
    a = "Axial"
    ball("Body", a, (0, 1.285, 0), (.088, .180, .124), k=.03)
    ball("Body", a, (-.010, 1.375, 0), (.068, .080, .140), k=.03)
    ball("Body", a, (.002, 1.115, 0), (.071, .170, .100), k=.04)
    ball("Body", a, (-.002, .950, 0), (.088, .110, .146), k=.05)
    cone("Body", a, (-.018, 1.42, 0), (-.004, 1.58, 0), .045, .041, k=.03)
    cone("Body", a, (-.002, 1.425, .03), (-.006, 1.43, .165), .031, .032, k=.03)
    cone("Body", a, (.022, 1.432, .012), (-.010, 1.585, .042), .010, .011, k=.02)

    ball("Chest", a, (.066, 1.300, .064), (.046, .049, .054), up=vec(-.25, 1, 0), k=.022)
    ball("Chest", a, (.046, 1.350, .078), (.036, .056, .064), up=vec(-.45, 1, 0), k=.030)

    for y, h, x in ((1.215, .034, .058), (1.155, .036, .056), (1.095, .036, .055)):
        ball("Abs", a, (x, y, .031), (.023, h, .033), k=.016, power=3)
    ball("Abs", a, (.054, 1.012, .027), (.030, .062, .034), up=vec(0, 1, .12), k=.018, power=2.5)
    ball("Obliques", a, (.008, 1.100, .074), (.062, .100, .034), up=vec(-.20, 1, .02), k=.03)
    ball("Obliques", a, (.028, 1.190, .084), (.040, .056, .034), up=vec(-.4, 1, .1), k=.03)

    cone("UpperBack", a, (-.034, 1.535, .016), (-.022, 1.458, .125), .024, .022, k=.03)
    cone("UpperBack", a, (-.048, 1.495, .010), (-.058, 1.415, .055), .028, .036, k=.03)
    ball("UpperBack", a, (-.054, 1.385, .054), (.038, .080, .068), up=vec(0, 1, .2), k=.024)
    ball("UpperBack", a, (-.058, 1.368, .108), (.030, .052, .040), up=vec(0, 1, -.5), k=.024)
    cone("UpperBack", a, (-.070, 1.40, .014), (-.068, 1.28, .012), .024, .016, k=.022)
    ball("Lats", a, (-.036, 1.250, .090), (.046, .112, .042), up=vec(.10, 1, .30), k=.024)
    cone("Lats", a, (-.054, 1.205, .062), (-.050, 1.100, .046), .036, .024, k=.024)
    cone("LowerBack", a, (-.060, 1.225, .022), (-.058, 1.01, .028), .022, .029, k=.020)

    ball("Glutes", a, (-.056, .922, .076), (.066, .086, .076), up=vec(-.1, 1, .2), k=.026)
    ball("Abductors", a, (.002, .940, .120), (.058, .082, .044), k=.030)
    ball("HipFlexors", a, (.040, .912, .088), (.040, .072, .042), up=vec(.10, 1, .50), k=.028)


def female_head():
    a = "Axial"
    ball("Body", a, (-.006, 1.670, 0), (.090, .095, .072), k=.03)
    ball("Body", a, (.036, 1.612, 0), (.048, .052, .043), k=.03)
    ball("Body", a, (.068, 1.580, 0), (.014, .013, .015), k=.02)
    cone("Body", a, (.085, 1.664, 0), (.097, 1.634, 0), .007, .0095, k=.012)
    ball("Body", a, (-.004, 1.643, .073), (.016, .026, .008), k=.006)
    ball("Hair", a, (-.018, 1.690, 0), (.095, .092, .081), up=vec(.25, 1, 0), k=.006)
    ball("Hair", a, (-.048, 1.630, 0), (.054, .062, .066), k=.012)
    ball("Hair", a, (-.112, 1.735, 0), (.042, .044, .044), k=.012)


def use(body):
    """Selects the figure: "male" or "female". Both share the bones, so every exercise fits both."""
    global FIGURE
    FIGURE = body
    SOLIDS.clear()
    GIRTH.clear()
    if body == "female":
        GIRTH.update(UpperArm=.80, Forearm=.84, Hand=.88, Shin=.92, Foot=.93, Thigh=1.0)
        female_trunk()
        female_head()
    else:
        trunk()
        head()
    limbs()


use("male")


def smooth_min(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def mirrored(p):
    q = np.array(p, dtype=np.float64)
    q[:, 2] = np.abs(q[:, 2])
    return q


def merge(p, solids):
    d = np.full(len(p), 1e3)
    for s in solids:
        d = smooth_min(d, s.distance(p), s.k)
    return d


def _flat_sole(p, d):
    return np.maximum(d, -p[:, 1])


def cloth(p, chest, rest):
    """The sports top of the female figure: below 0 where fabric lies on the skin. The chest itself keeps
    its own surface, so that it can light up; build.py gives it the colour of the fabric."""
    if FIGURE != "female":
        return np.full(len(p), 1.)
    y, z = p[:, 1], p[:, 2]
    band = np.maximum(np.abs(y - 1.262) - .021, z - .2)
    strap = np.maximum(np.abs(z - np.interp(y, [1.27, 1.38, 1.50], [.060, .078, .088])) - .0125, np.abs(y - 1.40) - .13)
    return np.maximum(np.minimum(band, strap), rest - chest)


def split_chest(q):
    return merge(q, [s for s in SOLIDS if s.surface == "Chest"]), merge(q, [s for s in SOLIDS if s.surface != "Chest"])


def body(p):
    q = mirrored(p)
    fabric = .0035 * np.clip(-cloth(q, *split_chest(q)) / .003, 0, 1) if FIGURE == "female" else 0
    return _flat_sole(q, merge(q, SOLIDS) - fabric)


def surface_fields(p):
    """One column per surface; the smallest value wins the point."""
    q = mirrored(p)
    out = np.stack([merge(q, [s for s in SOLIDS if s.surface == name]) for name in SURFACES], 1)
    out[:, SURFACES.index("Body")] += .0015
    # Shorts: only the skin between the muscles of the hips, never a muscle. build.py gives those the same colour.
    out[:, SURFACES.index("Shorts")] = out[:, SURFACES.index("Body")] + np.maximum(np.maximum(np.abs(q[:, 1] - .92) - .085, q[:, 2] - .25), -.0008)
    top, chest = SURFACES.index("Top"), SURFACES.index("Chest")
    skin = np.delete(out, [top, chest], 1).min(1)
    out[:, top] = np.minimum(skin, out[:, chest]) + cloth(q, out[:, chest], skin)
    return out


def limb_fields(p, limb):
    q = mirrored(p)
    return merge(q, [s for s in SOLIDS if s.limb == limb])


def grid(step):
    """The field on a grid over the right half (z from slightly left of the middle)."""
    low, high = vec(-.16, -.02, -step), vec(.24, 1.82, .74)
    n = np.ceil((high - low) / step).astype(int) + 1
    axes = [low[i] + step * np.arange(n[i]) for i in range(3)]
    field = np.full(n, .05, dtype=np.float32)
    points = np.stack(np.meshgrid(*axes, indexing="ij"), -1)
    points[..., 2] = np.abs(points[..., 2])
    for s in SOLIDS:
        lo, hi = s.box(.05)
        i0 = np.clip(np.floor((lo - low) / step).astype(int), 0, n)
        i1 = np.clip(np.ceil((hi - low) / step).astype(int) + 1, 0, n)
        w = tuple(slice(a, b) for a, b in zip(i0, i1))
        block = points[w]
        field[w] = smooth_min(field[w], s.distance(block.reshape(-1, 3)).reshape(block.shape[:3]), s.k)
    return np.maximum(field, -points[..., 1]), axes
