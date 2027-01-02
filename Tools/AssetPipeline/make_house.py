"""Builds a farmhouse (minka) at its real size, to be walked into: earth-floored kitchen, a boarded room round an open hearth, a room of mats, a veranda, and a thick roof of thatch.
Measured in ken (1.82 m), as its carpenters did. Three versions (near, middle, far) and Minka_Solid, the plain boxes that stop people and the camera.
Colour of the corners, read by Built.shader: red = how much of the sky is seen from here, green = moss, blue = light of the hearth.
Usage: blender -b --factory-startup -P make_house.py -- <Assets/Game/Art> [folder for pictures]"""
import bpy, sys, os, math, random
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

ARGS = sys.argv[sys.argv.index("--") + 1:]; ART = ARGS[0]; V = Vector
KEN, FLOOR, LINTEL, TOP = 1.82, .42, 2.42, 3.5            # LINTEL: the underside of what is above a door
GABLE = .62; HEARTH = V((0, 0, FLOOR + .22)); TILE = {"timber": (.9, 1.7), "boards": (1.0, 1.7), "clay": (1.7, 1.7), "thatch_slope": (2.1, 2.1), "thatch_cut": (.8, .8), "washi": (.9, .9), "footing": (1.6, 1.6), "earth_floor": (2, 2)}

def plan(bays):
    """Sets the size of a thatched house, three ken deep: where its posts stand and how far its roof reaches."""
    global XS, YS, LEFT, RIGHT, FRONT, BACK, EAVE_X, EAVE_Y, EAVE, RIDGE
    XS = [(i - bays / 2) * KEN for i in range(bays + 1)]; YS = [(-1.5 + i) * KEN for i in range(4)]; LEFT, RIGHT, FRONT, BACK = XS[0], XS[-1], YS[0], YS[3]
    EAVE_X, EAVE_Y, EAVE, RIDGE = RIGHT + 1.22, 3.95, 2.98, 7.55

class Build:
    """A heap of faces that share nothing: every corner has its own normal, place on the picture and moss."""
    def __init__(self, version): 
        self.version, self.faces, self.solid, self.lids, self.rng = version, [], [], [], random.Random(7)
        self.shift, self.fires, self.weather = V(), [], V((3, 1, 5))  # shift moves whatever is built next; fires: (place, strength); weather: another place in it, another pattern of moss
    near = property(lambda self: self.version == 0)

    def face(self, pts, normals, uvs, mat, moss=None):
        pts = [V(p) + self.shift for p in pts]; g = (pts[1] - pts[0]).cross(pts[2] - pts[0]) + ((pts[2] - pts[0]).cross(pts[3] - pts[0]) if len(pts) > 3 else V())
        if g.length < 1e-9: return
        normals = [V(n).normalized() for n in normals]; moss = moss or [0] * len(pts)
        if g.dot(sum(normals, V())) < 0: pts, normals, uvs, moss = pts[::-1], normals[::-1], uvs[::-1], moss[::-1]
        self.faces.append((pts, normals, uvs, mat, moss))

    def sheet(self, o, a, b, n, uv, mat, cut=.5):
        """A flat rectangle from o along a and b, cut up so that shade can change across it. uv gives the picture for a point."""
        i, j = (max(1, round(a.length / cut)), max(1, round(b.length / cut))) if self.near else (1, 1)
        at = lambda s, t: o + a * (s / i) + b * (t / j)
        for s in range(i):
            for t in range(j): q = [at(s, t), at(s + 1, t), at(s + 1, t + 1), at(s, t + 1)]; self.face(q, [n] * 4, [uv(p) for p in q], mat)

    def box(self, lo, hi, mat, grain=None, skip="", whole=False, solid=False):
        """Sides are named x X y Y z Z (small letter: the lower one). grain: the axis the fibres follow. whole: the picture once over every side."""
        lo, hi = V(lo), V(hi); d = hi - lo; grain = max(range(3), key=lambda k: d[k]) if grain is None else grain; su, sv = TILE.get(mat, (1, 1)); ou, ov = (self.rng.random(), self.rng.random()) if mat in ("timber", "footing") else (0, 0)
        for k in range(3):
            i, j = [m for m in range(3) if m != k]
            if j != 2 and i == grain or (j == 2 and grain == i and mat in ("timber", "boards")): i, j = j, i  # j runs up the picture
            for far in (0, 1):
                if "xyzXYZ"[k + 3 * far] in skip: continue
                o = lo.copy(); o[k] = hi[k] if far else lo[k]; a, b, n = V(), V(), V(); a[i] = d[i]; b[j] = d[j]; n[k] = 1 if far else -1
                uv = (lambda p, i=i, j=j: ((p[i] - lo[i]) / d[i], (p[j] - lo[j]) / d[j])) if whole else (lambda p, i=i, j=j: (p[i] / su + ou, p[j] / sv + ov))
                self.sheet(o, a, b, n, uv, mat)
        if solid: self.stop(lo, hi)

    def lid(self, z):
        """Stops the camera, and nothing else, below the timbers of the roof: from up among them the people in the house are not to be seen. Its one side looks down."""
        self.lids.append([V(p) for p in ((LEFT - .3, FRONT - .3, z), (LEFT - .3, BACK + .3, z), (RIGHT + .3, BACK + .3, z), (RIGHT + .3, FRONT - .3, z))])

    def stop(self, lo, hi): self.solid.append((V(lo) + self.shift, V(hi) + self.shift))

    def beam(self, a, b, w, h=None, mat="timber", up=V((0, 0, 1)), solid=False, soft=.12):
        """Squared timber from a to b with its edges taken off."""
        a, b = V(a), V(b); h = h or w; d = (b - a).normalized(); side = d.cross(up); side = side.normalized() if side.length > .01 else V((1, 0, 0)); top = side.cross(d); c = min(w, h) * soft if self.near else 0
        ring = [(w / 2, -h / 2 + c), (w / 2, h / 2 - c), (w / 2 - c, h / 2), (-w / 2 + c, h / 2), (-w / 2, h / 2 - c), (-w / 2, -h / 2 + c), (-w / 2 + c, -h / 2), (w / 2 - c, -h / 2)] if c else [(w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2), (-w / 2, -h / 2)]
        at = [side * x + top * y for x, y in ring]; n = len(at); cuts = max(1, round((b - a).length / .75)) if self.near else 1; ou, ov = self.rng.random(), self.rng.random(); su, sv = TILE[mat]; u = 0
        for k in range(n):
            p, q = at[k], at[(k + 1) % n]; wide = (q - p).length; out = (q - p).cross(d); out = out if out.dot(p + q) > 0 else -out
            for s in range(cuts):
                e, f = a.lerp(b, s / cuts), a.lerp(b, (s + 1) / cuts); v0, v1 = [(x - a).length / sv + ov for x in (e, f)]
                self.face([e + p, e + q, f + q, f + p], [out] * 4, [(u / su + ou, v0), ((u + wide) / su + ou, v0), ((u + wide) / su + ou, v1), (u / su + ou, v1)], mat)
            u += wide
        if self.near:
            for end, way in ((a, -d), (b, d)): self.face([end + p for p in at], [way] * n, [(p.dot(side) / su + ou, p.dot(top) / su) for p in at], mat)
        if solid: r = side * (w / 2) + top * (h / 2); self.stop([min(a[k], b[k]) - abs(r[k]) for k in range(3)], [max(a[k], b[k]) + abs(r[k]) for k in range(3)])

    def pole(self, pts, radii, mat="timber", n=8, cap=True):
        """A round thing along a line."""
        pts = [V(p) for p in pts]; a = (pts[1] - pts[0]).orthogonal().normalized(); rows = []; length = 0; su, sv = TILE.get(mat, (1, 1)); ou = self.rng.random(); turns = max(1, round(2 * math.pi * max(radii) / su))
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = (a - d * a.dot(d)).normalized(); b = d.cross(a); length += (p - pts[i - 1]).length if i else 0
            rows.append([(p + (a * math.cos(t) + b * math.sin(t)) * radii[i], a * math.cos(t) + b * math.sin(t), (k / n * turns + ou, length / sv)) for k in range(n + 1) for t in [2 * math.pi * k / n]])
        for i in range(len(pts) - 1):
            for k in range(n): q = [rows[i][k], rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k]]; self.face([x[0] for x in q], [x[1] for x in q], [x[2] for x in q], mat)
        if cap:
            for row, way in ((rows[0], pts[0] - pts[1]), (rows[-1], pts[-1] - pts[-2])): self.face([x[0] for x in row[:-1]], [way] * n, [(.5 + math.cos(k) * .05, .5 + math.sin(k) * .05) for k in range(n)], mat)

    def turned(self, at, outline, mat, n=14):
        """A pot: an outline of (radius, height) turned about the upright through at."""
        at = V(at); rows = []
        for i, (r, z) in enumerate(outline):
            (r0, z0), (r1, z1) = outline[max(i - 1, 0)], outline[min(i + 1, len(outline) - 1)]
            rows.append([(at + V((math.cos(t) * r, math.sin(t) * r, z)), V((math.cos(t) * (z1 - z0), math.sin(t) * (z1 - z0), r0 - r1)), (k / n * 2, z)) for k in range(n + 1) for t in [2 * math.pi * k / n]])
        for i in range(len(rows) - 1):
            for k in range(n): q = [rows[i][k], rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k]]; q = q if outline[i][0] > .001 else q[1:]; self.face([x[0] for x in q], [x[1] for x in q], [x[2] for x in q], mat)

# ---------------------------------------------------------------- walls
class Side:
    """A stretch of wall between two posts: u runs along it, out is how far outside its middle."""
    def __init__(self, h, axis, line, start, out): self.h, self.axis, self.line, self.start, self.out = h, axis, line, start, out
    def at(self, u, out, z): p = V((0, 0, z)); p[self.axis] = self.start + u; p[1 - self.axis] = self.line + out * self.out; return p
    def slab(self, u0, u1, z0, z1, mat, thick=.08, out=0, **k):
        a, b = self.at(u0, out - thick / 2, z0), self.at(u1, out + thick / 2, z1); self.h.box([min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)], mat, **k)
    def rail(self, z, w=.07, h=.13, u0=0, u1=KEN, out=0): self.h.beam(self.at(u0, out, z), self.at(u1, out, z), w, h)
    def stile(self, u, z0, z1, w=.06, d=.07, out=0): a = self.at(u, out, z0); self.h.beam(a, self.at(u, out, z1), *((w, d) if self.axis == 0 else (d, w)), up=V((0, 1, 0)), soft=.1)

def clay_wall(h, axis, line, start, out, window=None, skirt=True, bottom=.1, top=TOP, wide=KEN):
    s = Side(h, axis, line, start, out); lo = FLOOR + .62
    if skirt:
        s.slab(0, wide, bottom, lo, "boards", .03, .055, grain=2); s.slab(0, wide, bottom, lo, "clay", .07, skip="z")
        if h.near:
            for i in range(5): s.stile((i + .5) * wide / 5, bottom, lo, .03, .022, .078)
        s.rail(lo + .03, .15, .07, u1=wide, out=.02)
    else: lo = bottom
    if window:
        u0, u1, z0, z1 = window
        for a, b, c, d in ((0, u0, lo, top), (u1, wide, lo, top), (u0, u1, lo, z0), (u0, u1, z1, top)): s.slab(a, b, c, d, "clay", skip="z")
        s.rail(z0, .15, .07, u0 - .05, u1 + .05, .01); s.rail(z1, .15, .07, u0 - .05, u1 + .05, .01); s.stile(u0, z0, z1, .06, .13, .01); s.stile(u1, z0, z1, .06, .13, .01)
        n = round((u1 - u0) / .13)
        for i in range(1, n): s.stile(u0 + (u1 - u0) * i / n, z0, z1, .042, .042, .03)
    else: s.slab(0, wide, lo, top, "clay", skip="z")
    s.rail(LINTEL + .06, .11, .12, u1=wide)
    a, b = s.at(0, -.06, 0), s.at(wide, .09, top); h.stop([min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)])

def screen(h, axis, line, start, out, wide, offset, paper="washi", z0=FLOOR, lattice=True):
    """A sliding panel: paper on a frame. offset: which of the two grooves it runs in."""
    s = Side(h, axis, line, start, out); z1 = LINTEL; e = .035
    foot = z0 + (.34 if lattice else .05)
    if lattice: s.slab(e, wide - e, z0 + e, foot, "boards", .014, offset, grain=2 if h.near else None)
    s.slab(e, wide - e, foot, z1 - e, paper, .006 if lattice else .02, offset - (.008 if lattice else 0))
    if h.version < 2:
        for u in (e / 2, wide - e / 2): s.stile(u, z0, z1, e, .032, offset)
        for z in (z0 + e / 2, z1 - e / 2) + ((foot,) if lattice else ()): s.rail(z, .030, e, e, wide - e, offset)
    if lattice and h.version < 2:
        for i in range(1, 4): s.stile(wide * i / 4, foot, z1 - e, .011, .014, offset + .004)
        for i in range(1, 7): s.rail(foot + (z1 - e - foot) * i / 7, .014, .011, e, wide - e, offset + .004)
    if not lattice and h.near: s.slab(wide * .10, wide * .10 + .05, z0 + .85, z0 + .98, "cast_iron", .026, offset)
    a, b = s.at(0, offset - .02, z0), s.at(wide, offset + .02, z1); h.stop([min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)])

def frame(h, stands, great):
    """Posts on their stones, and what ties them together. stands: is there a post at these numbers? great: the thick one."""
    for i, x in enumerate(XS):
        for j, y in enumerate(YS):
            if not stands(i, j): continue
            w = .30 if (i, j) == great else .16; h.beam((x, y, .1), (x, y, TOP), w, up=V((0, 1, 0)), solid=True)
            if h.near: h.box((x - w * .85, y - w * .85, -.1), (x + w * .85, y + w * .85, .11), "footing", skip="z")
    for y in (FRONT, BACK): h.beam((LEFT - .3, y, TOP + .08), (RIGHT + .3, y, TOP + .08), .17, .22)
    for x in (LEFT, RIGHT): h.beam((x, FRONT - .3, TOP + .05), (x, BACK + .3, TOP + .05), .17, .2)
    h.lid(TOP - .08)
    if not h.near: return
    for i in range(1, len(XS) - 1):  # crooked logs across the house, then the slanting legs that carry the roof
        x = XS[i]; rise = h.rng.uniform(.10, .2); h.pole([(x, FRONT - .1, TOP + .1), (x + .04, -1.2, TOP + .1 + rise), (x - .03, .9, TOP + .1 + rise), (x, BACK + .1, TOP + .1)], [.13, .15, .145, .12], n=9)
        for s in (-1, 1): h.pole([(x, s * (BACK - .1), TOP + .2), (x, s * .06, 6.72)], [.085, .07], n=7)
    h.pole([(LEFT + 1, -.9, TOP + .42), (LEFT * .18, -.86, TOP + .50), (RIGHT * .27, -.93, TOP + .47), (RIGHT - 1, -.9, TOP + .42)], [.15, .16, .15, .13], n=9)
    for y, z in ((1.45, 5.02), (.72, 5.86)):
        long = EAVE_X - (2.08 if y > 1 else 2.48)
        for s in (-1, 1): h.pole([(-long, s * y, z), (long, s * y, z)], [.05, .05], "timber", 6)

def outside(h, open_front=True):
    """The four sides of a thatched house. open_front: paper panels and a veranda before the rooms, or walls of clay."""
    # Front: a window of the kitchen, the way in, and the panels of the two rooms behind the veranda.
    clay_wall(h, 0, FRONT, XS[0], -1, (.42, 1.40, 1.32, 2.10))
    s = Side(h, 0, FRONT, XS[1], -1); s.slab(0, KEN, LINTEL + .1, TOP, "clay", skip="z"); s.rail(LINTEL + .06, .14, .14); s.rail(.09, .14, .08); h.stop((XS[1], FRONT - .05, LINTEL), (XS[2], FRONT + .05, TOP))
    d = Side(h, 0, FRONT + .10, XS[1] - 1.12, -1); d.slab(0, 1.5, .1, LINTEL, "boards", .035, 0, grain=2); h.stop((XS[1] - 1.12, FRONT + .06, .1), (XS[1] + .38, FRONT + .14, LINTEL))
    if h.version < 2:
        for z in (.35, 1.25, 2.15): d.rail(z, .03, .09, 0, 1.5, .03)
        for u in (.04, 1.46): d.stile(u, .1, LINTEL, .07, .045, .01)
        for i in range(3):  # a short curtain over the way in
            u = .46 + i * .44; q = [s.at(u + .43 * k / 4, .09 + .018 * math.sin(k * 1.9 + i), z) for z in (LINTEL - .02, LINTEL - .22, LINTEL - .43) for k in range(5)]; n = V((0, -1, 0))
            for r in range(2):
                for k in range(4): f = [r * 5 + k, r * 5 + k + 1, r * 5 + k + 6, r * 5 + k + 5]; b = V((-(q[f[1]] - q[f[0]]).y * -1, -1, 0)); h.face([q[m] for m in f], [b] * 4, [(q[m].x * 2, q[m].z * 2) for m in f], "noren"); h.face([q[m] + V((0, .004, 0)) for m in f], [-b] * 4, [(q[m].x * 2, q[m].z * 2) for m in f], "noren")
        h.pole([s.at(.3, .1, LINTEL - .02), s.at(1.86, .1, LINTEL - .02)], [.016, .016], "old_bamboo", 6)
    for start in XS[2:-1:2] if open_front else ():
        s = Side(h, 0, FRONT, start, -1); long = 2 * KEN; s.rail(LINTEL + .07, .15, .14, u1=long); s.rail(FLOOR - .05, .16, .12, u1=long); s.slab(0, long, LINTEL + .14, TOP, "clay", skip="z"); h.stop((start, FRONT - .05, LINTEL), (start + long, FRONT + .05, TOP)); w = long / 4
        for i in range(4):
            open_ = start == XS[2]; k = {1: 0.12, 2: 2.88}.get(i, i) if open_ else i; screen(h, 0, FRONT, start + k * w, -1, w, .022 if i in (0, 3) else -.022)
    # The other three sides.
    clay_wall(h, 0, BACK, XS[0], 1); clay_wall(h, 0, BACK, XS[1], 1, (.45, 1.37, 1.45, 2.1))
    for x in () if open_front else XS[2:-1]: clay_wall(h, 0, FRONT, x, -1, (.35, 1.47, 1.35, 2.15) if x != XS[3] else None)
    for x in XS[2:-1]: clay_wall(h, 0, BACK, x, 1, (.35, 1.47, 1.35, 2.15) if x == XS[3] else None)
    for j, y in enumerate(YS[:3]): clay_wall(h, 1, LEFT, y, -1, (.3, 1.52, 1.35, 2.15) if j == 1 else None); clay_wall(h, 1, RIGHT, y, 1, (.2, 1.62, 1.2, 2.2) if j == 1 else None)
    s = Side(h, 1, RIGHT, YS[1], 1); s.slab(.2, 1.62, 1.2, 2.2, "washi", .006, -.03)
    # Low stones under the walls, the veranda and the stone to step up from.
    for a, b in (((LEFT - .1, FRONT - .1), (XS[1] if open_front else RIGHT + .1, FRONT + .1)), ((LEFT - .1, BACK - .1), (RIGHT + .1, BACK + .1)), ((LEFT - .1, FRONT + .1), (LEFT + .1, BACK - .1)), ((RIGHT - .1, FRONT - .1), (RIGHT + .1, BACK - .1))): h.box((*a, -.15), (*b, .12), "footing", skip="z")
    if h.version < 2: stone(h, (XS[1] + .29, FRONT - .75, -.1), (XS[1] + 1.54, FRONT - .16, .10))
    if open_front: veranda(h)

def veranda(h):
    y = FRONT - .95; h.box((XS[2] - .05, y, FLOOR - .075), (RIGHT + .1, FRONT - .06, FLOOR - .03), "boards", grain=0, solid=True); h.beam((XS[2] - .05, y + .05, FLOOR - .12), (RIGHT + .1, y + .05, FLOOR - .12), .09, .14)
    h.box((XS[2], FRONT, 0), (RIGHT, FRONT + .03, FLOOR - .06), "boards", grain=2, skip="zZ")
    if h.version < 2:
        for x in XS[2:]:
            h.beam((x, y + .07, .08), (x, y + .07, FLOOR - .1), .11, up=V((0, 1, 0)))
            if h.near: h.box((x - .13, y - .06, -.1), (x + .13, y + .2, .09), "footing", skip="z")
        m = XS[2] + KEN; stone(h, (m - .85, y - .52, -.1), (m + .85, y - .04, .20))

def stone(h, lo, hi):
    """A flat stone to step on, with a worn, uneven edge."""
    lo, hi = V(lo), V(hi); m = (lo + hi) / 2; d = (hi - lo) / 2; n = 18 if h.near else 10; ring = []
    for k in range(n): t = 2 * math.pi * k / n; c, s = math.cos(t), math.sin(t); r = (abs(c) ** 5 + abs(s) ** 5) ** -.2 * (1 + .07 * math.sin(t * 3 + 1) + .05 * math.sin(t * 5)); ring.append(V((c * d.x * r, s * d.y * r, 0)))
    rows = [[m + p + V((0, 0, -d.z)) for p in ring], [m + p * .99 + V((0, 0, d.z - .05)) for p in ring], [m + p * .93 + V((0, 0, d.z)) for p in ring]]; uv = lambda p: ((p.x + p.z) / 1.6, (p.y + p.z) / 1.6)
    for i in range(2):
        for k in range(n): j = (k + 1) % n; out = [ring[k].normalized() + V((0, 0, i * .8)), ring[j].normalized() + V((0, 0, i * .8))]; q = [rows[i][k], rows[i][j], rows[i + 1][j], rows[i + 1][k]]; h.face(q, [out[0], out[1], out[1], out[0]], [uv(p) for p in q], "footing")
    h.face(rows[2], [V((0, 0, 1))] * n, [uv(p) for p in rows[2]], "footing"); h.stop(lo, hi)

# ---------------------------------------------------------------- roof
def slope(t): return EAVE_Y * (1 - t) ** 1.12, EAVE + (RIDGE - EAVE) * t  # how deep the roof still is, and how high, on its way from the eaves to the ridge

def ring(b, z, n, inner=0.0, drop=0.0):
    """Once round the roof: a rectangle with round corners. Points and which way they look."""
    a = EAVE_X - (EAVE_Y - b); r = .25 + .75 * b / EAVE_Y; a, b = a - inner, b - inner; out = []; long, deep, corner = n
    def line(p, q, k, way):
        for i in range(k): out.append((V(p).lerp(V(q), i / k), V(way)))
    def bend(cx, cy, from_):
        for i in range(corner): t = from_ + math.pi / 2 * i / corner; w = V((math.cos(t), math.sin(t), 0)); out.append((V((cx, cy, 0)) + w * r, w))
    line((-a + r, -b, 0), (a - r, -b, 0), long, (0, -1, 0)); bend(a - r, -b + r, -math.pi / 2); line((a, -b + r, 0), (a, b - r, 0), deep, (1, 0, 0)); bend(a - r, b - r, 0)
    line((a - r, b, 0), (-a + r, b, 0), long, (0, 1, 0)); bend(-a + r, b - r, math.pi / 2); line((-a, b - r, 0), (-a, -b + r, 0), deep, (-1, 0, 0)); bend(-a + r, -b + r, math.pi)
    return [(p + V((0, 0, z - drop)), w) for p, w in out]

def uneven(p, k=.05): return (noise.noise(p * 1.3) * .6 + noise.noise(p * 4.1) * .4) * k

def moss(p, weather): return min(1, max(0, .42 + noise.noise(p * .8 + weather) * 1.0 + (.28 if p.y > 0 else -.10) - (p.z - EAVE) * .11))

def roof(h):
    n = [(20, 9, 5), (10, 5, 3), (4, 2, 2)][h.version]; steps = [9, 5, 2][h.version]; count = 2 * (n[0] + n[1]) + 4 * n[2]
    def skin(rows, mat, flip=1, length0=0.0, wild=0.0, ends=True):
        """rows: (points with directions, lean) from the bottom up."""
        around = [0.0]
        for k in range(count): around.append(around[-1] + (rows[0][0][(k + 1) % count][0] - rows[0][0][k][0]).length)
        su, sv = TILE[mat]; total = max(1, round(around[-1] / su)); L = length0
        for i in range(len(rows) - 1):
            (lo, e0), (hi, e1) = rows[i], rows[i + 1]; step = (hi[1][0] - lo[1][0]).length
            for k in range(count):
                j = (k + 1) % count; q = [lo[k][0], lo[j][0], hi[j][0], hi[k][0]]; w = [(lo[k][1] + V((0, 0, e0))) * flip, (lo[j][1] + V((0, 0, e0))) * flip, (hi[j][1] + V((0, 0, e1))) * flip, (hi[k][1] + V((0, 0, e1))) * flip]
                g = [moss(p, h.weather) if flip > 0 and mat == "thatch_slope" else 0 for p in q]
                if wild: q = [p + d.normalized() * uneven(p, wild) for p, d in zip(q, w)]
                self_uv = [(around[k] / around[-1] * total, L / sv), (around[k + 1] / around[-1] * total, L / sv), (around[k + 1] / around[-1] * total, (L + step) / sv), (around[k] / around[-1] * total, (L + step) / sv)]
                h.face(q, w, self_uv, mat, g)
            L += step
    ts = [GABLE * i / steps for i in range(steps + 1)]; lean = .92
    skin([(ring(*slope(t), n), lean) for t in ts], "thatch_slope", wild=.10 if h.near else 0)
    lip = [(ring(EAVE_Y, EAVE, n, .13, .50), -.35), (ring(EAVE_Y, EAVE, n, .02, .22), 0), (ring(EAVE_Y, EAVE, n, 0, .05), .25), (ring(EAVE_Y, EAVE, n, 0, 0), lean)]
    skin(lip if h.near else [lip[0], lip[3]], "thatch_cut", wild=.10 if h.near else 0)
    under = [ring(EAVE_Y, EAVE, n, .13, .50)] + [ring(*slope(t), n, .34, .38) for t in ts[1 if h.version else 1:]]
    skin([(r, lean) for r in under], "thatch_slope", -1)
    # Above the gable line: a saddle whose ends stand out over two small gables.
    b0, z0 = slope(GABLE); a0 = EAVE_X - (EAVE_Y - b0); wide = a0 + .30; ups = [GABLE + (1 - GABLE) * i / (4 if h.near else 2) for i in range((4 if h.near else 2) + 1)]; thick = .36
    outer = [V((0, -b, z)) for b, z in map(slope, ups)]; outer = outer + [V((0, -p.y, p.z)) for p in outer[-2::-1]]; inner = [V((0, p.y * .80, p.z - thick * (.55 if i in (0, len(outer) - 1) else 1))) for i, p in enumerate(outer)]
    xs = [-wide + 2 * wide * i / (14 if h.near else 3) for i in range((14 if h.near else 3) + 1)]; su, sv = TILE["thatch_slope"]; mid = len(outer) // 2
    for i, s in ((0, -1), (-1, 1)): outer[i] = outer[i] + V((0, s * .10, -.09))  # laid over the lower roof like a shingle
    for i in range(len(outer) - 1):
        front = i < mid; way = V((0, -1 if front else 1, lean)); v = [abs(slope(ups[m if m <= mid else 2 * mid - m])[1] - z0) * 1.4 / sv for m in (i, i + 1)]
        for k in range(len(xs) - 1):
            X = V((xs[k], 0, 0)), V((xs[k + 1], 0, 0)); q = [outer[i] + X[0], outer[i] + X[1], outer[i + 1] + X[1], outer[i + 1] + X[0]]; g = [moss(p, h.weather) for p in q]; m = [p + way.normalized() * uneven(p, .10 if h.near else 0) if abs(p.x) < wide - .01 else p for p in q]
            h.face(m, [way] * 4, [(xs[k] / su, v[0]), (xs[k + 1] / su, v[0]), (xs[k + 1] / su, v[1]), (xs[k] / su, v[1])], "thatch_slope", g)
            q = [inner[i] + X[0], inner[i] + X[1], inner[i + 1] + X[1], inner[i + 1] + X[0]]; h.face(q, [-way] * 4, [(p.x / su, p.y / sv) for p in q], "thatch_slope")
        for s in (-1, 1): q = [outer[i], outer[i + 1], inner[i + 1], inner[i]]; q = [p + V((s * wide, 0, 0)) for p in q]; h.face(q, [(s, 0, 0)] * 4, [(p.y / .8, p.z / .8) for p in q], "thatch_cut")
    for s in (-1, 1):
        x = s * (a0 - .22); tip = V((x, 0, inner[mid].z)); feet = V((x, -b0 * .82, z0 - .05)), V((x, b0 * .82, z0 - .05)); q = [feet[0], feet[1], tip]; h.face(q, [(s, 0, 0)] * 3, [(p.y, p.z / 1.7) for p in q], "boards"); h.face([p - V((s * .02, 0, 0)) for p in q], [(-s, 0, 0)] * 3, [(p.y, p.z / 1.7) for p in q], "boards")
        for sign in (-1, 1): shelf = [V((x, sign * b0, z0)), V((s * a0, sign * b0, z0)), V((s * a0, 0, z0)), V((x, 0, z0))]; h.face(shelf, [(0, 0, 1)] * 4, [(p.x / su, p.y / sv) for p in shelf], "thatch_slope", [.4] * 4)
        if h.version < 2:
            for f in feet: h.beam(f + V((s * .05, 0, .06)), tip + V((s * .05, 0, .0)), .05, .13)
            h.beam(feet[0].lerp(tip, .33) + V((s * .05, 0, 0)), feet[1].lerp(tip, .33) + V((s * .05, 0, 0)), .05, .10); h.beam((x + s * .05, 0, z0), tip + V((s * .05, 0, 0)), .05, .09)
    # The ridge: a cap of thatch held down by poles and by pairs of logs riding on it.
    cap = 8 if h.near else 4; prof = [V((0, -math.cos(math.pi * i / cap) * .50, RIDGE - .36 + math.sin(math.pi * i / cap) * .62)) for i in range(cap + 1)]; cut = 10 if h.near else 1; e = wide + .12
    for i in range(cap):
        for k in range(cut):
            x0, x1 = -e + 2 * e * k / cut, -e + 2 * e * (k + 1) / cut; q = [prof[i] + V((x0, 0, 0)), prof[i] + V((x1, 0, 0)), prof[i + 1] + V((x1, 0, 0)), prof[i + 1] + V((x0, 0, 0))]; m = V((0, 0, RIDGE - .36))
            h.face([p + V((0, 0, uneven(p, .05 if h.near else 0))) for p in q], [V((0, p.y, p.z - m.z)) for p in q], [(p.x / su, (i + (j > 1)) / cap * .8) for j, p in enumerate(q)], "thatch_slope", [moss(p, h.weather) * .7 for p in q])
    for s in (-1, 1): h.face([p + V((s * e, 0, 0)) for p in prof], [(s, 0, 0)] * len(prof), [(p.y / .8, p.z / .8) for p in prof], "thatch_cut")
    if h.version == 2: return
    pole = 7 if h.near else 4
    for y, z in ((-.50, RIDGE - .22), (-.36, RIDGE + .14), (0, RIDGE + .30), (.36, RIDGE + .14), (.50, RIDGE - .22)): h.pole([(-e - .15, y, z), (0, y, z - .02), (e + .15, y, z)], [.045, .04, .045], "old_bamboo", pole)
    logs = max(3, round((2 * e - .9) / 1.34) + 1)
    for i in range(logs):
        x = -e + .45 + i * (2 * e - .9) / (logs - 1)
        for s in (-1, 1): h.pole([(x + s * .05, s * .92, RIDGE - .62), (x + s * .05, -s * .26, RIDGE + .66)], [.062, .052], "timber", pole)
    if h.near:  # rafters under the thatch, seen from the veranda and from inside
        out = int((EAVE_X - 1.25) / .6)
        for i in range(-out, out + 1):
            x = i * .6
            for s in (-1, 1):
                b1 = EAVE_Y - .55; lo = 2.62
                y1 = max(.15, abs(x) - (EAVE_X - EAVE_Y) + .45) if abs(x) > EAVE_X - EAVE_Y + .87 else .15  # the ends of the roof cut the outer ones short
                if y1 < b1 - .3: h.pole([(x, s * b1, lo), (x, s * y1, lo + (b1 - y1) * 1.13)], [.038, .032], "timber", 5, False)

# ---------------------------------------------------------------- inside
def hearth_floor(h, x0, x1):
    """A boarded floor with a square left out in its middle for the hearth."""
    e, m = .45, (x0 + x1) / 2
    for lo, hi in (((x0, FRONT), (x1, -e)), ((x0, e), (x1, BACK)), ((x0, -e), (m - e, e)), ((m + e, -e), (x1, e))): h.box((*lo, FLOOR - .04), (*hi, FLOOR), "boards", grain=0, skip="z")

def floors(h):
    h.box((LEFT, FRONT, -.1), (XS[2], BACK, .05), "earth_floor", skip="z", solid=True); h.stop((XS[2], FRONT, 0), (RIGHT, BACK, FLOOR))
    if h.version == 2: h.box((XS[2], FRONT, 0), (RIGHT, BACK, FLOOR), "boards", grain=0, skip="z"); return
    hearth_floor(h, XS[2], XS[4])
    h.box((XS[2] - .02, FRONT, .05), (XS[2] + .01, BACK, FLOOR - .1), "boards", grain=2); h.beam((XS[2], FRONT + .1, FLOOR - .07), (XS[2], BACK - .1, FLOOR - .07), .16, .15)
    h.box((XS[2] - .48, -1.0, .05), (XS[2] - .08, 1.0, .22), "timber", grain=1, solid=True)
    for i in range(2):  # twelve mats, laid in rows that turn
        for j in range(3):
            x, y = XS[4 + i], YS[j]
            for k in range(2):
                across = (i + j) % 2; lo, hi = ((x, y + k * .91), (x + KEN, y + k * .91 + .91)) if across else ((x + k * .91, y), (x + k * .91 + .91, y + KEN)); lo = V((*lo, FLOOR - .03)); hi = V((*hi, FLOOR + .015)); c = [V((lo.x, lo.y, hi.z)), V((hi.x, lo.y, hi.z)), V((hi.x, hi.y, hi.z)), V((lo.x, hi.y, hi.z))]; uv = [(0, 0), (1, 0), (1, 1), (0, 1)] if not across else [(0, 1), (0, 0), (1, 0), (1, 1)]
                a, b = c[1] - c[0], c[3] - c[0]; m = 3 if h.near else 1
                for s in range(m):
                    for t in range(m):
                        q = [(s / m, t / m), ((s + 1) / m, t / m), ((s + 1) / m, (t + 1) / m), (s / m, (t + 1) / m)]; h.face([c[0] + a * p + b * r for p, r in q], [(0, 0, 1)] * 4, [(r, p) if across else (p, r) for p, r in q], "tatami")

def rooms(h):
    if h.version == 2: return
    # Between the two rooms: paper doors, the middle pair pushed aside; above them clay up to the beams, and a boarded ceiling over the mats.
    for j, y in enumerate(YS[:3]):
        s = Side(h, 1, XS[4], y, 1); s.rail(LINTEL + .06, .13, .12); s.slab(0, KEN, LINTEL + .12, TOP + .1, "clay", skip="z")
        h.stop((XS[4] - .04, y, LINTEL), (XS[4] + .04, y + KEN, TOP + .1))
        if j != 1:
            for k in range(2): screen(h, 1, XS[4], y + k * .91, 1, .91, .02 if k else -.02, lattice=False)
    h.box((XS[4] - .07, FRONT, FLOOR - .05), (XS[4] + .07, BACK, FLOOR + .02), "timber", grain=1)
    h.box((XS[4], FRONT, 3.0), (RIGHT, BACK, 3.03), "boards", grain=1, skip="xXyY"); h.stop((XS[4], FRONT, 3.0), (RIGHT, BACK, 3.03))
    if not h.near: return
    for i in range(7): x = XS[4] + .3 + i * .5; h.beam((x, FRONT + .1, 2.985), (x, BACK - .1, 2.985), .035, .035)
    hearth(h); stove(h, -3.4); jar(h)
    for x, y in ((-.95, .1), (.1, -1.05), (.98, .15)): cushion(h, x, y)
    bucket(h, (LEFT + 1.15, BACK - .5, .05), .19, .30); bucket(h, (LEFT + .5, -.1, .05), .17, .26); shelf(h); chest(h, -1.5); mats(h)

def hearth(h):
    # Hearth: frame, ash, embers, a kettle on a hook from the beam.
    e = .45; h.box((-e, -e, FLOOR - .3), (e, e, FLOOR - .12), "ash", skip="z")
    for a, b in (((-e, -e), (e, -e)), ((e, -e), (e, e)), ((e, e), (-e, e)), ((-e, e), (-e, -e))): h.beam((*a, FLOOR - .05), (*b, FLOOR - .05), .10, .17)
    for i in range(7): t = i * 2.4; r = .05 + .02 * i; x, y = math.cos(t) * r, math.sin(t) * r; w = V((math.cos(t + .5), math.sin(t + .5), .25)) * .11; c = V((x, y, FLOOR - .085)); h.pole([c - w, c + w], [.026, .022], "ember" if i % 2 else "charcoal", 6)
    h.pole([(0, 0, FLOOR + .52), (0, 0, TOP + .3)], [.017, .017], "old_bamboo", 6); h.pole([(0, 0, FLOOR + .56), (.05, 0, FLOOR + .50), (.03, 0, FLOOR + .44), (0, 0, FLOOR + .43)], [.009] * 4, "cast_iron", 5)
    h.turned((0, 0, FLOOR + .10), [(0, 0), (.09, .005), (.135, .05), (.145, .10), (.12, .16), (.06, .185), (.055, .20), (.02, .205), (.018, .235), (0, .24)], "cast_iron", 16)
    h.pole([(.12, 0, FLOOR + .24), (.10, 0, FLOOR + .36), (0, 0, FLOOR + .42), (-.10, 0, FLOOR + .36), (-.12, 0, FLOOR + .24)], [.008] * 5, "cast_iron", 5); h.pole([(.12, .03, FLOOR + .19), (.18, .05, FLOOR + .24), (.21, .055, FLOOR + .29)], [.022, .016, .012], "cast_iron", 6)
    h.fires.append((HEARTH + h.shift, .85))

def stove(h, x0):
    """Of clay, with two pots."""
    y0 = BACK - .95; h.box((x0, y0, .05), (x0 + 1.45, y0 + .75, .72), "clay", skip="z", solid=True); h.box((x0 - .04, y0 - .04, .05), (x0 + 1.49, y0 + .79, .16), "clay", skip="z")
    for i in range(2):
        cx = x0 + .38 + i * .68; h.box((cx - .13, y0 - .008, .18), (cx + .13, y0 + .02, .42), "charcoal", skip="zZY"); h.turned((cx, y0 + .37, .68), [(.24, 0), (.27, .04), (.27, .06), (.22, .07), (.22, .14)], "cast_iron"); h.turned((cx, y0 + .37, .80), [(.235, 0), (.235, .035), (0, .036)], "timber"); h.box((cx - .16, y0 + .35, .83), (cx + .16, y0 + .39, .87), "timber")

def jar(h):
    h.turned((LEFT + .55, BACK - .6, .05), [(.16, 0), (.27, .22), (.30, .42), (.25, .62), (.20, .68), (.22, .72), (.18, .71), (.17, .6), (0, .58)], "glaze", 18); h.stop((LEFT + .28, BACK - .87, 0), (LEFT + .82, BACK - .33, .75))

def shelf(h):
    """Bowls on a board, on the wall at the left."""
    h.box((LEFT + .06, -1.0 + .3, 1.02), (LEFT + .34, .95, 1.055), "timber", grain=1); h.box((LEFT + .06, -.7, 1.02), (LEFT + .30, -.67, .8), "timber")
    for i, y in enumerate((-.45, -.18, .1, .42, .68)): h.turned((LEFT + .2, y, 1.055), [(.04, 0), (.05, .01), (.075 + .01 * (i % 2), .07 + .03 * (i % 3)), (.065, .07 + .03 * (i % 3)), (.03, .02), (0, .02)], "glaze" if i % 2 else "clay", 12)

def chest(h, x):
    """Three drawers with iron on them, against the back wall."""
    y = BACK - .54; h.box((x, y, FLOOR), (x + 1.05, y + .46, FLOOR + .92), "boards", grain=0, solid=True)
    for r in range(3):
        z = FLOOR + .06 + r * .29; h.box((x + .04, y - .014, z), (x + 1.01, y, z + .26), "timber", grain=0, skip="Y")
        for u in (.10, .28, .77, .95): h.box((x + u - .02, y - .02, z + .02), (x + u + .02, y - .012, z + .24), "cast_iron", skip="Y")
        h.pole([(x + .46, y - .02, z + .15), (x + .47, y - .045, z + .11), (x + .58, y - .045, z + .11), (x + .59, y - .02, z + .15)], [.007] * 4, "cast_iron", 5)

def mats(h):
    """The best room: an alcove with a scroll and a pot, a low table, a paper lamp."""
    x0 = XS[5]; h.box((x0, BACK - .72, FLOOR), (RIGHT, BACK, FLOOR + .13), "boards", grain=0, solid=True); h.beam((x0, BACK - .72, FLOOR + .07), (RIGHT, BACK - .72, FLOOR + .07), .10, .15); h.pole([(x0, BACK - .72, FLOOR), (x0 + .015, BACK - .72, 1.7), (x0, BACK - .72, 3.0)], [.07, .062, .06], "log", 10); h.stop((x0 - .07, BACK - .79, FLOOR), (x0 + .07, BACK - .65, 3))
    h.box((x0 + .02, BACK - .74, 2.5), (RIGHT, BACK - .70, 3.0), "clay"); h.beam((x0, BACK - .72, 2.5), (RIGHT, BACK - .72, 2.5), .07, .09); h.box((x0 - .02, BACK - .72, FLOOR), (x0 + .02, BACK, 3.0), "clay", skip="yY")
    m = x0 + .95; q = [V((m - .23, BACK - .06, 1.02)), V((m + .23, BACK - .06, 1.02)), V((m + .23, BACK - .06, 2.22)), V((m - .23, BACK - .06, 2.22))]; h.face(q, [(0, -1, 0)] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "scroll")
    for z in (1.02, 2.22): h.pole([(m - .27, BACK - .065, z), (m + .27, BACK - .065, z)], [.014, .014], "timber", 6)
    h.turned((m + .45, BACK - .36, FLOOR + .13), [(.05, 0), (.085, .05), (.095, .12), (.05, .20), (.035, .25), (.045, .27), (.03, .26), (0, .2)], "glaze", 14)
    x, y = 3.3, -.35; h.box((x - .45, y - .3, FLOOR + .26), (x + .45, y + .3, FLOOR + .295), "timber", grain=0); h.stop((x - .45, y - .3, FLOOR), (x + .45, y + .3, FLOOR + .295))
    for a in (-.38, .38):
        for b in (-.24, .24): h.beam((x + a, y + b, FLOOR + .01), (x + a, y + b, FLOOR + .26), .045, up=V((0, 1, 0)))
    for a, b in ((3.3, -1.0), (3.3, .32)): cushion(h, a, b)
    lamp(h, 4.95, -2.2); futon(h, 4.65, -.95, (0, -1))

def lamp(h, x, y):
    w = .115; h.fires.append((V((x, y, FLOOR + .4)) + h.shift, .5))
    for a in (-w, w):
        for b in (-w, w): h.beam((x + a, y + b, FLOOR + .015), (x + a, y + b, FLOOR + .66), .018, up=V((0, 1, 0)))
    h.box((x - w, y - w, FLOOR + .17), (x + w, y + w, FLOOR + .60), "lamp_paper", skip="zZ"); h.box((x - w - .02, y - w - .02, FLOOR + .10), (x + w + .02, y + w + .02, FLOOR + .125), "timber"); h.stop((x - w, y - w, FLOOR), (x + w, y + w, FLOOR + .66))

def cushion(h, x, y, z=FLOOR + .012, s=.29):
    n = 4; at = lambda i, j: V((x + (i / n * 2 - 1) * s, y + (j / n * 2 - 1) * s, z + .07 * (max(0, 1 - abs(i / n * 2 - 1) ** 3) * max(0, 1 - abs(j / n * 2 - 1) ** 3)) ** .5))
    for i in range(n):
        for j in range(n): q = [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)]; h.face(q, [V(((p.x - x) * 1.6, (p.y - y) * 1.6, .7)) for p in q], [(p.x * 2, p.y * 2) for p in q], "noren")

def pad(h, lo, hi, z, high, mat, nx=6, ny=9, seam=3):
    """Something soft and flat: highest in the middle, falling off to its seams."""
    n = (nx, ny) if h.near else (2, 3); full = lambda t: max(0, 1 - abs(t * 2 - 1) ** seam)
    at = lambda i, j: V((lo[0] + (hi[0] - lo[0]) * i / n[0], lo[1] + (hi[1] - lo[1]) * j / n[1], z + high * (full(i / n[0]) * full(j / n[1])) ** .5))
    c = (V((*lo, 0)) + V((*hi, 0))) / 2; w = V((hi[0] - lo[0], hi[1] - lo[1], 0)) / 2; lean = lambda p: V(((p.x - c.x) / w.x * abs((p.x - c.x) / w.x) ** 3, (p.y - c.y) / w.y * abs((p.y - c.y) / w.y) ** 5, .55))
    for i in range(n[0]):
        for j in range(n[1]): q = [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)]; h.face(q, [lean(p) for p in q], [(p.x * 1.6, p.y * 1.6) for p in q], mat)

def futon(h, x, y, way):
    """A bed on the floor: a mattress of cotton and a round pillow. way: where the feet are, (1, 0) or (0, -1) and so on."""
    a, b = (1.0, .48) if way[0] else (.48, 1.0); z = FLOOR + .012; pad(h, (x - a, y - b), (x + a, y + b), z, .10, "sack", *((9, 6) if way[0] else (6, 9)), seam=8)
    p = V((x - way[0] * .80, y - way[1] * .80, z + .125)); s = V((way[1], way[0], 0)) * .21; h.pole([p - s, p - s * .9, p + s * .9, p + s], [.035, .06, .06, .035], "red_cloth", 12 if h.near else 6)

def bucket(h, at, r, high):
    h.turned(at, [(r * .86, 0), (r, high), (r * .9, high), (r * .78, .06), (0, .05)], "boards", 14)
    for z in (.22, .78): h.turned(at, [(r * (.87 + .14 * z) + .002, high * z - .012), (r * (.87 + .14 * z) + .010, high * z), (r * (.87 + .14 * z) + .002, high * z + .012)], "old_bamboo", 14)

def yard(h):
    """What people leave under the eaves."""
    if h.version == 2: return
    y0, y1, r = -2.5, -1.05, .065; x = LEFT - .13
    for row in range(11):  # split wood, stacked against the wall of the kitchen
        for k in range(int((y1 - y0) / .135) - row % 2):
            y = y0 + (k + .5 + row % 2 * .5) * .135; z = .10 + row * .112; s = h.rng.uniform(.80, 1.08); long = h.rng.uniform(.33, .42)
            if h.near: h.pole([(x - long, y, z), (x - .01, y, z)], [r * s, r * s], "log" if h.rng.random() < .55 else "timber", 6)
    if not h.near: h.box((x - .38, y0, .05), (x, y1, 1.28), "timber", grain=0)
    h.stop((x - .42, y0, 0), (x + .1, y1, 1.3))
    if h.near:
        for y in (y0 - .04, y1 + .04): h.pole([(x - .2, y, 0), (x - .2, y, 1.45)], [.03, .026], "timber", 6)
    bucket(h, (XS[1] - .45, FRONT - .55, 0), .27, .55); h.stop((XS[1] - .72, FRONT - .82, 0), (XS[1] - .18, FRONT - .28, .55)); h.turned((XS[1] - .45, FRONT - .55, .44), [(.235, 0), (0, .001)], "water", 14)

# ---------------------------------------------------------------- light, meshes
def sphere(n):
    return [V((math.cos(i * 2.39996) * r, math.sin(i * 2.39996) * r, z)) for i in range(n) for z in [1 - 2 * (i + .5) / n] for r in [math.sqrt(1 - z * z)]]

def light(h):
    """For every corner: the share of the sky it sees (paper lets half of the light through, the ground gives some back) and the light of the hearth."""
    vs, fs, kind = [], [], []
    for pts, _, _, mat, _ in h.faces: fs.append(tuple(range(len(vs), len(vs) + len(pts)))); vs += pts; kind.append({"washi": .55, "lamp_paper": .3}.get(mat, 0))
    far = 30; fs.append(tuple(range(len(vs), len(vs) + 4))); vs += [V((-far, -far, 0)), V((far, -far, 0)), V((far, far, 0)), V((-far, far, 0))]; kind.append(.30)
    tree = BVHTree.FromPolygons(vs, fs); rays = sphere(72 if h.near else 40); known = {}; out = []
    for pts, normals, _, mat, _ in h.faces:
        mid = sum(pts, V()) / len(pts); row = []
        for p, n in zip(pts, normals):
            key = (*[round(x, 2) for x in p], *[round(x, 1) for x in n]); got = known.get(key)
            if got is None:
                start = p.lerp(mid, .06) + n * (.075 if mat == "clay" else .02); total = seen = 0
                for d in rays:
                    c = d.dot(n)
                    if c <= .05: continue
                    total += c; hit = tree.ray_cast(start, d, 25)
                    seen += c * (1 if hit[2] is None else kind[hit[2]])
                fire = 0
                for source, power in h.fires:
                    for lift in (0, .3):
                        way = source + V((0, 0, lift)) - start; r = way.length; way /= r; c = way.dot(n) * .8 + .2
                        if c > 0:
                            hit = tree.ray_cast(start, way, max(.01, r - .34)); fire += .5 * power * c / (.55 + r * r * .42) * (1 if hit[2] is None else .12)
                got = known[key] = (seen / max(total, 1e-6), min(1, fire))
            row.append(got)
        out.append(row)
    return out

def mesh(name, h):
    shade = light(h); vs, fs, mats, names = [], [], [], []
    for pts, _, _, mat, _ in h.faces:
        if mat not in names: names.append(mat)
        fs.append(tuple(range(len(vs), len(vs) + len(pts)))); vs += pts; mats.append(names.index(mat))
    me = bpy.data.meshes.new(name); me.from_pydata(vs, [], fs)
    for m in names: me.materials.append(material(m))
    me.polygons.foreach_set("material_index", mats); me.polygons.foreach_set("use_smooth", [True] * len(fs)); uv = me.uv_layers.new(name="UVMap"); paint = me.color_attributes.new("Shade", "BYTE_COLOR", "CORNER"); i = 0; normals = []
    for (pts, ns, uvs, _, green), row in zip(h.faces, shade):
        for n, t, g, (sky, fire) in zip(ns, uvs, green, row): uv.data[i].uv = t; paint.data[i].color_srgb = (min(1, .17 + .83 * sky ** .6), g, fire, 1); normals.append(n); i += 1
    me.normals_split_custom_set(normals); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def solid(name, h, thatched=True):
    """Boxes, and the roof in a few faces, so that the camera stays under it."""
    vs, fs = [], []
    for lo, hi in h.solid:
        k = len(vs); vs += [V((x, y, z)) for z in (lo.z, hi.z) for y in (lo.y, hi.y) for x in (lo.x, hi.x)]; fs += [tuple(k + i for i in f) for f in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5))]
    for lid in h.lids: k = len(vs); vs += lid; fs.append((k, k + 1, k + 2, k + 3))
    if not thatched: return stopper(name, vs, fs)
    # The roof has an outer and an inner skin: a thing that stops is felt only from the side it looks to.
    n = (1, 1, 4); far = EAVE_X - 2.68
    for way, rows, top in ((1, [ring(EAVE_Y, EAVE, n, .13, .5), ring(EAVE_Y, EAVE, n), ring(*slope(GABLE), n)], RIDGE), (-1, [ring(EAVE_Y, EAVE, n, .13, .5)] + [ring(*slope(t), n, .34, .38) for t in (.03, .3, GABLE)], RIDGE - .5)):
        points = [[p for p, _ in r] for r in rows]; ends = [V((s * far, 0, top)) for s in (-1, 1)]; c = len(points[0])
        skin = [(low[j], low[(j + 1) % c], high[(j + 1) % c], high[j]) for low, high in zip(points, points[1:]) for j in range(c)]
        skin += [(p, q, ends[p.x + q.x > .001]) for p, q in ((points[-1][j], points[-1][(j + 1) % c]) for j in range(c))] + [(points[-1][j], ends[1 - k], ends[k]) for j, k in ((1, 0), (c // 2, 0))]
        for f in skin:
            k = len(vs); vs += f; mid = sum(f, V()) / len(f); looks = (f[1] - f[0]).cross(f[-1] - f[0]); out = mid - V((max(-far, min(far, mid.x)), 0, EAVE - 1)); order = range(k, k + len(f))
            fs.append(tuple(order) if looks.dot(out) * way > 0 else tuple(reversed(order)))
    return stopper(name, vs, fs)

def stopper(name, vs, fs):
    me = bpy.data.meshes.new(name); me.from_pydata(vs, [], fs); me.materials.append(material("timber")); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .9; file = {"footing": "rock", "earth_floor": "dirt", "noren": "fabric", "lamp_paper": "washi", "log": "bark_maple", "old_bamboo": "bamboo", "straw": "thatch_slope", "lime": "plaster", "red_cloth": "fabric", "keep_cloth": "fabric", "dark_boards": "boards", "sack": "washi", "kiln_clay": "clay", "charred": "timber", "banner": "fabric", "fur": "fabric", "raw_hide": "washi", "tile_edge": "roof_tiles_plain", "dummy_straw": "thatch_slope", "dummy_sack": "fabric", "dummy_stone": "rock"}.get(name, name); path = f"{ART}/Textures/{file}.png"; plain = {"cast_iron": (.02, .02, .02, 1), "ember": (1, .2, .03, 1), "glaze": (.06, .04, .03, 1), "ash": (.3, .29, .27, 1), "charcoal": (.01, .01, .01, 1), "water": (.02, .03, .03, 1), "leaf_green": (.10, .20, .05, 1), "mugwort": (.17, .24, .11, 1), "mugwort_tip": (.33, .27, .16, 1), "hammer_iron": (.05, .05, .05, 1), "rope": (.35, .27, .15, 1), "tile_edge": (.05, .055, .06, 1), "persimmon": (.75, .25, .04, 1), "radish": (.8, .78, .7, 1), "plain_steel": (.35, .36, .38, 1), "dummy_rope": (.35, .27, .15, 1), "hammer_iron": (.12, .12, .13, 1), "hammer_wood": (.42, .28, .16, 1), "copper": (.30, .13, .06, 1), "comb_wood": (.62, .42, .20, 1), "old_brass": (.50, .34, .13, 1), "old_gold": (.80, .52, .12, 1), "box_black": (.02, .012, .01, 1)}
    mul = t.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1; paint = t.nodes.new("ShaderNodeVertexColor"); paint.layer_name = "Shade"; red = t.nodes.new("ShaderNodeSeparateColor"); t.links.new(paint.outputs[0], red.inputs[0]); t.links.new(red.outputs[0], mul.inputs[7])
    if os.path.exists(path): i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(path, check_existing=True); i.image.alpha_mode = "CHANNEL_PACKED"; t.links.new(i.outputs[0], mul.inputs[6])
    else: mul.inputs[6].default_value = plain.get(name, (1, 0, 1, 1))
    t.links.new(mul.outputs[2], b.inputs["Base Color"]); return m

def publish(name, build, versions=3, thatched=False):
    """Builds every version, bakes its light and writes the model."""
    bpy.ops.wm.read_factory_settings(use_empty=True); made = []; stop = None
    for version in range(versions):
        h = Build(version); build(h); made.append(mesh(f"{name}_LOD{version}", h))
        if version == 0 and h.solid: stop = solid(f"{name}_Solid", h, thatched)
    for o in bpy.data.objects: o.select_set(True)
    bpy.context.view_layer.objects.active = made[0]
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False, colors_type="SRGB")
    print("##", name, "tris", [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made], "materials", [len(o.data.materials) for o in made], flush=True)
    for o in made[1:] + ([stop] if stop else []): o.hide_render = True

def picture(path, eye, look):
    """What the near version looks like, without the game."""
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x, s.render.resolution_y = 1000, 640; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .65, .85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.3
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 5; sun.rotation_euler = (math.radians(50), 0, math.radians(-35)); s.collection.objects.link(sun); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 30
    cam.location = eye; cam.rotation_euler = (V(look) - V(eye)).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = path; bpy.ops.render.render(write_still=True)

def minka(h):
    plan(6); frame(h, lambda i, j: (i in (0, 6) or j in (0, 3) or i in (2, 4)) and not (j == 0 and i in (3, 5)), (2, 1))  # the front of the rooms is open for four panels at a time
    outside(h); floors(h); rooms(h); roof(h); yard(h)

if __name__ == "__main__":
    publish("Minka", minka, thatched=True)
    if len(ARGS) > 1: picture(f"{ARGS[1]}/minka_front.png", (-6, -13, 1.7), (0, 0, 3))
