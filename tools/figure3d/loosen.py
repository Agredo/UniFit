"""Moves the key poses of an exercise as little as possible until nothing passes through anything any more.

    python tools/figure3d/loosen.py deadlift tree-pose ...     writes to UniFit.Data/Content/animations.json

Equal values stay equal: a planted foot stays planted, both sides stay mirrored, a loop stays closed. Between
two keys, hands, ankles and the pelvis may swing out ("lift" in the key). Look at the result afterwards:
the solver knows distances, not technique.
"""
import copy
import json
import re
import sys

import numpy as np
from scipy.optimize import least_squares

import clearance
import pose

SAMPLES = 16
MIRROR = np.array([1, 1, -1.])
# How far a value may go for the same price, in metres, or degrees for the feet.
ROOM = {"pelvis": .035, "hand": .06, "ankle": .045, "elbow": .4, "knee": .3, "foot": 12., "lift": .07}
POINTS = ["pelvis", "hand", "ankle", "elbow", "knee", "foot"]


class Problem:
    def __init__(self, clip):
        self.clip = copy.deepcopy(clip)
        self.start, self.room, self.slots, known = [], [], [], {}
        world = {"hand": clip["handSpace"] == "world", "ankle": clip["footSpace"] == "world"}
        keys = self.clip["keys"]
        for i, key in enumerate(keys):
            for name in POINTS:
                for side in ("",) if name == "pelvis" else ("R", "L"):
                    value = np.atleast_1d(np.array(key[name + side], float))
                    self.link(known, (name, tuple(self.fold(value, side))), value, side, self.room_of(name, value, key, side, world),
                              ("key", i, name + side))
            if i + 1 == len(keys):
                continue
            for name in ("pelvis", "hand", "ankle"):
                for side in ("",) if name == "pelvis" else ("R", "L"):
                    a, b = (tuple(self.fold(np.array(k[name + side], float), side)) for k in (key, keys[i + 1]))
                    if a == b:
                        continue
                    old = np.array((key.get("lift") or {}).get(name + side, [0, 0, 0]), float)
                    room = np.full(3, ROOM["lift"])
                    if name == "pelvis":
                        room[2] = 0
                    self.link(known, ("lift", name, min(a, b), max(a, b)), old, side, room, ("lift", i, name + side))
        self.start, self.room = np.array(self.start), np.array(self.room)

    @staticmethod
    def fold(value, side):
        return value * MIRROR if side == "L" and len(value) == 3 else value

    @staticmethod
    def room_of(name, value, key, side, world):
        room = np.full(len(value), ROOM[name])
        if name == "pelvis":
            room[2] = 0
        if name == "ankle" and world["ankle"] and abs(value[1] - .07) < .004 and key["foot" + side] == 0:
            room[1] = 0
        if name == "foot" and value[0] == 0 and key["ankle" + side][1] < .08:
            room[0] = 0
        if name == "hand" and world["hand"] and key["palm"] is not None:
            room[1] = .015
        return room

    def link(self, known, tag, value, side, room, slot):
        if tag not in known:
            known[tag] = len(self.start)
            self.start.extend(self.fold(value, side))
            self.room.extend(room)
        self.slots.append((slot, known[tag], len(value), side))

    def apply(self, x):
        full = self.start.copy()
        full[self.room > 0] = x
        for (kind, i, name), at, n, side in self.slots:
            value = self.fold(full[at:at + n], side).round(4).tolist()
            key = self.clip["keys"][i]
            if kind == "lift":
                key.setdefault("lift", {})
                key["lift"] = {**(key["lift"] or {}), name: value}
            else:
                key[name] = value if n > 1 else value[0]
        return self.clip

    def residuals(self, x, bodies):
        clip = self.apply(x)
        out = [(x - self.start[self.room > 0]) / self.room[self.room > 0] * .5]
        for k in range(SAMPLES):
            m, reach = pose.bones(clip, k / SAMPLES, with_reach=True)
            out.append([max(0, reach - .005) * 300])
            for body in bodies:
                found = clearance.check(body, clip, 0, m)
                out.append([max(0, found[key] - 3) / 5 for key in sorted(found)])
        return np.concatenate(out)

    def solve(self, bodies):
        free = self.room > 0
        x = self.start[free]
        steps = np.where(self.room[free] > 1, .5, np.where(self.room[free] > .2, .03, .004))

        def jacobian(x, *_):
            base = self.residuals(x, bodies)
            columns = []
            for i, step in enumerate(steps):
                y = x.copy()
                y[i] += step
                columns.append((self.residuals(y, bodies) - base) / step)
            return np.stack(columns, 1)

        done = least_squares(self.residuals, x, jac=jacobian, x_scale=self.room[free], args=(bodies,), max_nfev=14, ftol=1e-3, xtol=1e-3)
        return self.tidy(self.apply(done.x))

    @staticmethod
    def tidy(clip):
        for key in clip["keys"]:
            for name, value in key.items():
                if isinstance(value, list):
                    key[name] = [round(v, 3) + 0. for v in value]
            lift = {n: [round(v, 3) + 0. for v in o] for n, o in (key.get("lift") or {}).items() if max(map(abs, o)) > .004}
            key.pop("lift", None)
            if lift:
                key["lift"] = lift
        return clip


def write(clip):
    """Replaces the keys of one clip and leaves the rest of the file alone."""
    path = pose.ROOT / "UniFit.Data/Content/animations.json"
    text = path.read_text("utf-8")
    start = text.index(f'"id": "{clip["id"]}"')
    begin = re.compile(r'"keys":\s*\[').search(text, start).end()
    end = re.compile(r"\n\s*\]\s*\}").search(text, begin).start()
    rows = []
    for key in clip["keys"]:
        rows.append("\n      " + json.dumps({k: v for k, v in key.items() if k != "t"} | {"t": key["t"]}))
    path.write_text(text[:begin] + ",".join(rows) + text[end:], "utf-8")


def worst(clip, bodies):
    out = {}
    for body in bodies:
        for key, (depth, _) in clearance.scan(body, clip).items():
            out[key] = max(out.get(key, 0), depth)
    return max(out.items(), key=lambda item: item[1], default=(("nothing", ""), 0))


def main():
    bodies = [clearance.Body("male", 1400), clearance.Body("female", 1400)]
    for clip_id in sys.argv[1:]:
        clip = pose.CLIPS[clip_id]
        problem = Problem(clip)
        before = worst(clip, bodies)
        after = problem.solve(bodies)
        print(f"{clip_id}: {before[1]:.0f} mm {before[0]} -> {worst(after, bodies)[1]:.0f} mm {worst(after, bodies)[0]}", flush=True)
        write(after)


if __name__ == "__main__":
    main()
