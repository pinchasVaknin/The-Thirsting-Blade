"""Builds what stands round the farmhouse: two cottages, a shop, a smithy, a storehouse, a barn, and the small things of a village.
Everything is made with the tools of make_house.py: real size, three versions, light in the corners, <Name>_Solid to stop people. Fronts look to -y.
Usage: blender -b --factory-startup -P make_village.py -- <Assets/Game/Art> <folder for pictures or -> [names...]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_house as M
from make_house import V, KEN, FLOOR, LINTEL, Side, clay_wall, screen, bucket, stone, uneven, publish, picture

M.TILE.update(canvas=(.7, .7), shingles=(1.5, 1.35), roof_tiles=(1.12, 1.12), lime=(2.4, 2.4), straw=(1.2, 1.2), dark_boards=(1.0, 1.7), sack=(.5, .5))

# ---------------------------------------------------------------- roofs and walls
class Gable:
    """A roof of two slopes whose ridge runs along x. line: how high it lies over the walls, at half the depth of the house."""
    def __init__(self, x0, x1, half, line, pitch, over, thick): self.x0, self.x1, self.pitch, self.thick, self.reach = x0, x1, pitch, thick, half + over; self.eave, self.ridge = line - pitch * over, line + pitch * half
    def at(self, x, s, t, down=0): return V((x, s * self.reach * (1 - t), self.eave + (self.ridge - self.eave) * t - down))
    def under(self, y): return self.ridge - self.pitch * abs(y) - self.thick

def gable_roof(h, g, mat, sides=(-1, 1), stones=False):
    su, sv = M.TILE[mat]; near = h.near; nx = max(2, round((g.x1 - g.x0) / .55)) if near else 1; nt = 6 if near else 1; long = math.hypot(g.reach, g.ridge - g.eave); wild = {"shingles": .05, "thatch_slope": .09}.get(mat, 0) if near else 0
    for s in sides:
        up = V((0, s * g.pitch, 1)).normalized()
        def p(i, k): q = g.at(g.x0 + (g.x1 - g.x0) * i / nx, s, k / nt); return q + up * (uneven(q, wild) if wild else 0)
        for i in range(nx):
            for k in range(nt):
                q = [p(i, k), p(i + 1, k), p(i + 1, k + 1), p(i, k + 1)]; uv = [((g.x0 + (g.x1 - g.x0) * a / nx) / su, long * b / nt / sv) for a, b in ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))]
                damp = [min(1, max(0, .10 + M.noise.noise(v * .9 + h.weather) * .9 + (.22 if s > 0 else 0))) * (.45 if mat == "roof_tiles" else 1) for v in q]; h.face(q, [up] * 4, uv, mat, damp)
                low = [g.at(v.x, s, t / nt, g.thick) for v, t in zip(q, (k, k, k + 1, k + 1))]; h.face(low, [-up] * 4, [(v.x / 1.0, v.y / 1.7) for v in low], "thatch_slope" if mat == "thatch_slope" else "boards")
            a, b = p(i, 0), p(i + 1, 0); lower = [g.at(a.x, s, 0, g.thick), g.at(b.x, s, 0, g.thick)]; edge = {"thatch_slope": "thatch_cut", "roof_tiles": "tile_edge"}.get(mat, "timber"); h.face([lower[0], lower[1], b, a], [(0, s, 0)] * 4, [(v.x / .8, v.z / .8) for v in (*lower, b, a)], edge)
        for x, out in ((g.x0, -1), (g.x1, 1)):  # the ends of the roof
            i = 0 if out < 0 else nx
            for k in range(nt): q = [p(i, k), p(i, k + 1), g.at(x, s, (k + 1) / nt, g.thick), g.at(x, s, k / nt, g.thick)]; h.face(q, [(out, 0, 0)] * 4, [(v.y / .8, v.z / .8) for v in q], "thatch_cut" if mat == "thatch_slope" else "timber")
            if h.version < 2 and mat != "thatch_slope": h.beam(g.at(x - out * .03, s, 0, g.thick + .03), g.at(x - out * .03, s, 1, g.thick + .03), .05, .20)
        if near:
            for i in range(n := max(2, round((g.x1 - g.x0) / .5))): x = g.x0 + .12 + (g.x1 - g.x0 - .24) * i / (n - 1); h.beam(g.at(x, s, .03, g.thick + .045), g.at(x, s, .97, g.thick + .045), .06, .08, soft=0)
            if mat == "roof_tiles":  # the round ends of the rolls along the eaves
                x = math.ceil(g.x0 / .28) * .28 + .235
                while x < g.x1 - .05: q = g.at(x, s, 0); h.pole([q + V((0, s * .035, -.01)), q + V((0, -s * .10, .055))], [.058, .05], "tile_edge", 8); x += .28
        if stones and h.version < 2:  # battens, and stones that keep the shingles down
            for t in (.14, .42, .70):
                q0, q1 = g.at(g.x0 + .04, s, t) + up * .05, g.at(g.x1 - .04, s, t) + up * .05; h.beam(q0, q1, .07, .05, up=up, soft=0)
                for i in range(n := round((g.x1 - g.x0) / .8)):
                    x = g.x0 + .35 + (g.x1 - g.x0 - .7) * i / (n - 1) + h.rng.uniform(-.14, .14); r = h.rng.uniform(.085, .125); c = g.at(x, s, t + .035) + up * .01
                    h.turned(c, [(r * .9, -.05), (r, .0), (r * .82, .045), (r * .45, .066), (0, .07)], "footing", 7 if near else 5)
    if len(sides) < 2: return
    a, b, z = g.x0, g.x1, g.ridge
    if mat == "roof_tiles":
        h.box((a - .02, -.13, z - .10), (b + .02, .13, z + .15), "tile_edge"); h.pole([(a - .06, 0, z + .16), (b + .06, 0, z + .16)], [.10, .10], "tile_edge", 10 if near else 5)
        if h.version < 2:
            for x, out in ((a, -1), (b, 1)): h.box((min(x, x + out * .09), -.20, z - .16), (max(x, x + out * .09), .20, z + .30), "tile_edge"); h.pole([(x, 0, z + .25), (x + out * .05, 0, z + .47)], [.11, .05], "tile_edge", 7)
    elif mat == "shingles":
        for s in (-1, 1): h.beam((a - .03, s * .10, z + .005), (b + .03, s * .10, z + .005), .24, .035, up=V((0, s * g.pitch, 1)).normalized(), soft=0)
        h.beam((a - .06, 0, z + .06), (b + .06, 0, z + .06), .10, .08)
    else:
        n = 6; prof = [V((0, -math.cos(math.pi * i / n) * .38, z - .24 + math.sin(math.pi * i / n) * .40)) for i in range(n + 1)]
        for i in range(n): q = [prof[i] + V((a - .05, 0, 0)), prof[i] + V((b + .05, 0, 0)), prof[i + 1] + V((b + .05, 0, 0)), prof[i + 1] + V((a - .05, 0, 0))]; h.face(q, [V((0, v.y, v.z - z + .24)) for v in q], [(v.x / 2.1, (i + (j > 1)) / n * .6) for j, v in enumerate(q)], "thatch_slope", [.3] * 4)
        for x, out in ((a - .05, -1), (b + .05, 1)): h.face([v + V((x, 0, 0)) for v in prof], [(out, 0, 0)] * len(prof), [(v.y / .8, v.z / .8) for v in prof], "thatch_cut")
        if h.version < 2:
            for y, up in ((-.38, -.14), (0, .20), (.38, -.14)): h.pole([(a - .15, y, z + up), (b + .15, y, z + up)], [.04, .04], "old_bamboo", 6)
    for s in sides:  # the camera and the player stop at the roof: a stair of boxes along each slope
        for k in range(6): p0, p1 = g.at(a, s, k / 6), g.at(b, s, (k + 1) / 6); h.stop((a, min(p0.y, p1.y), p0.z - g.thick - .02), (b, max(p0.y, p1.y), p1.z - .02))

def lay(nx, ny):
    M.XS = [(i - nx / 2) * KEN for i in range(nx + 1)]; M.YS = [(i - ny / 2) * KEN for i in range(ny + 1)]; M.LEFT, M.RIGHT, M.FRONT, M.BACK = M.XS[0], M.XS[-1], M.YS[0], M.YS[-1]
    return M.LEFT, M.RIGHT, M.FRONT, M.BACK

def skeleton(h, g, top, missing=(), wide=.15):
    """Posts round a gabled house on their stones, plates on them, and tie beams that carry the ridge. missing: places without a post."""
    L, R, F, B = M.LEFT, M.RIGHT, M.FRONT, M.BACK; ny = len(M.YS) - 1
    for i, x in enumerate(M.XS):
        for j, y in enumerate(M.YS):
            if (i not in (0, len(M.XS) - 1) and j not in (0, ny)) or (i, j) in missing: continue
            h.beam((x, y, .08), (x, y, top), wide, up=V((0, 1, 0)), solid=True)
            if h.near: h.box((x - .14, y - .14, -.1), (x + .14, y + .14, .10), "footing", skip="z")
    h.lid(top - .06)
    for y in (F, B): h.beam((g.x0 + .12, y, top + .06), (g.x1 - .12, y, top + .06), .15, .20)
    for x in M.XS if h.near else (L, R):
        h.beam((x, F - .16, top + .02), (x, B + .16, top + .02), .15, .20); h.beam((x, 0, top + .1), (x, 0, g.under(0) - .1), .13, up=V((0, 1, 0)))
        if h.near:
            for s in (-1, 1): y = s * B * .52; h.beam((x, y, top + .1), (x, y, g.under(y) - .08), .11, up=V((0, 1, 0)))
    if h.near:
        h.beam((g.x0 + .1, 0, g.under(0) - .14), (g.x1 - .1, 0, g.under(0) - .14), .15, .19)
        for s in (-1, 1): y = s * B * .52; h.beam((g.x0 + .1, y, g.under(y) - .15), (g.x1 - .1, y, g.under(y) - .15), .12, .14)

def gable_wall(h, g, top, mat):
    for x, out in ((M.LEFT, -1), (M.RIGHT, 1)):
        for off, way in ((.035 * out, out), (-.035 * out, -out)):
            half = [V((x + off, M.FRONT, top)), V((x + off, M.FRONT, g.under(M.FRONT))), V((x + off, 0, g.under(0))), V((x + off, M.BACK, g.under(M.BACK))), V((x + off, M.BACK, top))]
            h.face(half, [(way, 0, 0)] * 5, [((v.z / 1.0, v.y / 1.7) if mat == "dark_boards" else (v.y / 1.7, v.z / 1.7)) for v in half], mat)

def board_wall(h, axis, line, start, out, z0, z1, wide=KEN, window=None):
    """Upright boards with laths over the joints."""
    s = Side(h, axis, line, start, out); parts = [(0, wide, z0, z1)] if not window else [(0, window[0], z0, z1), (window[1], wide, z0, z1), (window[0], window[1], z0, window[2]), (window[0], window[1], window[3], z1)]
    for a, b, c, d in parts: s.slab(a, b, c, d, "dark_boards", .035, 0, grain=2)
    if h.near:
        for i in range(1, 6):
            u = i * wide / 6
            if not window or not window[0] - .03 < u < window[1] + .03: s.stile(u, z0, z1, .04, .02, .026)
    if h.version < 2:
        for z in (z0 + .1, (z0 + z1) / 2, z1 - .12):
            if not window or not window[2] < z < window[3]: s.rail(z, .05, .09, u1=wide, out=-.035)
    if window:
        s.rail(window[2], .11, .06, window[0] - .05, window[1] + .05); s.rail(window[3], .11, .06, window[0] - .05, window[1] + .05); n = round((window[1] - window[0]) / .14)
        for i in range(n + 1): s.stile(window[0] + (window[1] - window[0]) * i / n, window[2], window[3], .035, .035)
    a, b = s.at(0, -.05, z0), s.at(wide, .05, z1); h.stop([min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)])

def sill(h, *sides):
    for lo, hi in sides: h.box((*lo, -.15), (*hi, .12), "footing", skip="z")

def curtain(h, x0, x1, y, z, long, mat="noren", parts=4):
    """Cloth over an opening: the sign of a shop."""
    w = (x1 - x0) / parts; h.pole([(x0 - .08, y, z), (x1 + .08, y, z)], [.018, .018], "old_bamboo", 6); n = 5 if h.near else 1
    for i in range(parts):
        at = lambda k, r: V((x0 + w * (i + .02 + .96 * k / n), y - .012 - (.022 * math.sin(k * 1.9 + i) * r if n > 1 else 0), z - long * r / 2))
        for r in range(2):
            for k in range(n):
                q = [at(k, r), at(k + 1, r), at(k + 1, r + 1), at(k, r + 1)]; uv = [(v.x * 2, v.z * 2) for v in q]
                for way in (-1, 1): h.face([v + V((0, way * .003, 0)) for v in q], [(0, way, 0)] * 4, uv, mat)

# ---------------------------------------------------------------- goods
def sack(h, x, y, z, r=.26, tall=.5, mat="sack"):
    """Slumped under its own weight, its mouth tied with rope. A black one stands open: charcoal."""
    n = 14 if h.near else 6; at = V((x, y, z)); k0 = h.rng.uniform(0, 6)
    line = [(r * .86, 0), (r * 1.08, tall * .10), (r * 1.10, tall * .28), (r * .98, tall * .52), (r * .74, tall * .72), (r * .30, tall * .86), (r * .17, tall * .91), (r * .36, tall * 1.02), (r * .30, tall * 1.05), (0, tall * .97)] if mat == "sack" else [(r * .86, 0), (r * 1.05, tall * .12), (r * 1.02, tall * .7), (r * 1.06, tall * .78), (r * .92, tall * .80), (r * .9, tall * .70), (0, tall * .78)]
    def p(i, k): q, up = line[i]; t = 2 * math.pi * k / n; lump = 1 + (.07 * math.sin(3 * t + k0) + .05 * math.sin(5 * t + k0 * 2 + i * .6) if h.near else 0); return at + V((math.cos(t) * q * lump, math.sin(t) * q * lump * .88, up))
    for i in range(len(line) - 1):
        for k in range(n):
            q = [p(i, k), p(i, k + 1), p(i + 1, k + 1), p(i + 1, k)]; (r0, z0), (r1, z1) = line[i], line[i + 1]; ns = [V((math.cos(t) * (z1 - z0), math.sin(t) * (z1 - z0), r0 - r1)) for t in (2 * math.pi * k / n, 2 * math.pi * (k + 1) / n)]
            h.face(q if line[i + 1][0] > .001 else q[:3], [ns[0], ns[1], ns[1], ns[0]][:4 if line[i + 1][0] > .001 else 3], [(k / n * 2, z0 * 2), ((k + 1) / n * 2, z0 * 2), ((k + 1) / n * 2, z1 * 2), (k / n * 2, z1 * 2)][:4 if line[i + 1][0] > .001 else 3], "sack" if mat == "sack" or i < 4 else "charcoal")
    if h.near and mat == "sack": h.turned(at, [(r * .24, tall * .87), (r * .27, tall * .90), (r * .22, tall * .93)], "rope", 10)

def bale(h, x, y, z, along=0, r=.21, long=.72):
    """Rice in straw, tied round."""
    d = V((long / 2, 0, 0)) if along == 0 else V((0, long / 2, 0)); c = V((x, y, z + r)); h.pole([c - d, c - d * .86, c + d * .86, c + d], [r * .8, r, r, r * .8], "straw", 12 if h.near else 6)
    if h.near:
        for t in (-.6, 0, .6): h.pole([c + d * t - d.normalized() * .015, c + d * t + d.normalized() * .015], [r + .012, r + .012], "rope", 12, False)

def barrel(h, x, y, z, r=.27, tall=.62, lid=True):
    n = 16 if h.near else 8; h.turned((x, y, z), [(r * .86, 0), (r, tall), (r * .9, tall), (r * .9, tall - .05), (0, tall - .05)], "boards", n)
    if h.version < 2:
        for t in (.15, .5, .85): q = r * (.86 + .14 * t); h.turned((x, y, z + tall * t), [(q, -.02), (q + .014, -.01), (q + .014, .01), (q, .02)], "old_bamboo", n)

def basket(h, x, y, z, r, fill):
    h.turned((x, y, z), [(r * .7, 0), (r, .16), (r * 1.04, .17), (r * .95, .15), (r * .6, .06), (0, .06)], "straw", 12 if h.near else 6)
    if h.near and fill:
        for i in range(9): t = i * 2.4; q = r * .24 * math.sqrt(i); h.turned((x + math.cos(t) * q, y + math.sin(t) * q, z + .10), [(.03, 0), (.055, .035), (.04, .075), (0, .085)], fill, 6)

def straw_sheaf(h, foot, tip, r=.13): f, t = V(foot), V(tip); h.pole([f, f.lerp(t, .55), f.lerp(t, .66), t], [r, r * .62, r * .45, r * .8], "straw", 9 if h.near else 5); h.near and h.pole([f.lerp(t, .60), f.lerp(t, .66)], [r * .56, r * .54], "rope", 9, False)

# ---------------------------------------------------------------- houses
def cottage(h, bays, open_front, weather):
    """A small farmhouse: the kitchen and one room round the hearth."""
    M.plan(bays); h.weather = V(weather); last = bays; X, L, R, F, B = M.XS, M.LEFT, M.RIGHT, M.FRONT, M.BACK
    M.frame(h, lambda i, j: (i in (0, last) or j in (0, 3) or i == 2) and not (open_front and j == 0 and i == 3), (2, 1)); M.outside(h, open_front)
    h.box((L, F, -.1), (X[2], B, .05), "earth_floor", skip="z", solid=True); h.stop((X[2], F, 0), (R, B, FLOOR)); m = (X[2] + R) / 2
    if h.version == 2: h.box((X[2], F, 0), (R, B, FLOOR), "boards", grain=0, skip="z")
    else:
        M.hearth_floor(h, X[2], R); h.box((X[2] - .02, F, .05), (X[2] + .01, B, FLOOR - .1), "boards", grain=2); h.beam((X[2], F + .1, FLOOR - .07), (X[2], B - .1, FLOOR - .07), .16, .15); h.box((X[2] - .48, -1.0, .05), (X[2] - .08, 1.0, .22), "timber", grain=1, solid=True)
    if h.near:
        h.shift = V((m, 0, 0)); M.hearth(h); h.shift = V(); M.stove(h, L + 2.06); M.jar(h); M.shelf(h); M.chest(h, R - 1.4)
        for x, y in ((-.95, .1), (.1, 1.05), (.98, -.15)): M.cushion(h, m + x, y)
        bucket(h, (L + 1.15, B - .5, .05), .19, .30)
        for i in range(3): bale(h, L + .55, F + .45 + i * .46, .05, r=.20); 
        bale(h, L + .55, F + .68, .40, r=.20); h.stop((L + .1, F + .2, 0), (L + .95, F + 1.65, .75))
        for i in range(5): straw_sheaf(h, (R - .5 - i * .30, F + .4, 3.0), (R - .5 - i * .30, F + .42, 2.3), .09)
        h.pole([(X[2] + .1, F + .42, 2.72), (R - .1, F + .42, 2.72)], [.025, .025], "old_bamboo", 6)
    if h.version < 2: M.futon(h, m - .67, 2.15, (1, 0))
    M.roof(h); M.yard(h)

def shop(h):
    """Open to the street: a passage of earth on the left, a raised floor full of goods on the right. Tiled roof, a lower one of shingles over the front."""
    L, R, F, B = lay(4, 3); X = M.XS; top = 3.25; h.weather = V((8, 2, 1)); g = Gable(L - .55, R + .55, B, top + .36, .50, .70, .13); skeleton(h, g, top, ()); gable_wall(h, g, top, "lime"); gable_roof(h, g, "roof_tiles")
    for i in range(4): clay_wall(h, 0, B, X[i], 1, (.45, 1.37, 1.45, 2.1) if i == 2 else None, top=top) if i else None
    for j, y in enumerate(M.YS[:3]): clay_wall(h, 1, L, y, -1, None, top=top); clay_wall(h, 1, R, y, 1, (.3, 1.52, 1.35, 2.15) if j == 1 else None, top=top)
    s = Side(h, 0, B, L, 1); s.slab(0, KEN, LINTEL + .1, top, "clay", skip="z"); s.rail(LINTEL + .06, .14, .14); s.rail(.09, .14, .08); h.stop((L, B - .05, LINTEL), (X[1], B + .05, top))  # the back door
    s = Side(h, 0, F, L, -1); s.slab(0, 4 * KEN, LINTEL + .16, top, "lime", skip="z"); s.rail(LINTEL + .08, .16, .18, u1=4 * KEN); h.stop((L, F - .06, LINTEL), (R, F + .06, top))
    s = Side(h, 0, F, X[3], -1)  # lattice before the last bay
    for i in range(1, 17 if h.near else 9): s.stile(KEN * i / (17 if h.near else 9), FLOOR, LINTEL, .035, .05)
    for z in (FLOOR + .05, 1.4): s.rail(z, .09, .07)
    s.slab(0, KEN, .1, FLOOR, "boards", .03, .02, grain=2); h.stop((X[3], F - .05, 0), (R, F + .05, LINTEL))
    sill(h, ((L - .1, B - .1), (R + .1, B + .1)), ((L - .1, F - .1), (L + .1, B)), ((R - .1, F - .1), (R + .1, B)))
    h.box((L, F - .1, -.1), (X[1], B, .05), "earth_floor", skip="z", solid=True); h.box((X[1], F, FLOOR - .04), (R, B, FLOOR), "boards", grain=0, skip="z"); h.stop((X[1], F, 0), (R, B, FLOOR)); h.box((X[1] - .02, F, .02), (X[1] + .01, B, FLOOR), "boards", grain=2); h.box((X[1], F - .01, .02), (X[3], F + .02, FLOOR), "boards", grain=2)
    h.box((X[1] + .1, F - .52, FLOOR - .16), (X[3] - .05, F - .02, FLOOR - .10), "boards", grain=0, solid=True)
    for x in (X[1] + .2, X[2], X[3] - .15): h.beam((x, F - .45, 0), (x, F - .45, FLOOR - .14), .08, up=V((0, 1, 0)))
    # The lower roof over the street, on brackets.
    low = Gable(L - .35, R + .35, 0, 3.42, .34, 1.45, .06); h.shift = V((0, F, 0)); gable_roof(h, low, "shingles", (-1,), True); h.shift = V(); h.stop((L - .35, F - 1.45, 2.85), (R + .35, F, 3.0))
    for x in X: h.beam((x, F, 3.00), (x, F - 1.2, 2.86), .09, .13); h.beam((x, F, 2.45), (x, F - .75, 2.86), .07, .09)
    h.beam((L - .3, F - 1.2, 2.90), (R + .3, F - 1.2, 2.90), .09, .11)
    if h.version < 2: curtain(h, X[0] + .15, X[1] - .15, F - .12, LINTEL - .02, .50); curtain(h, X[1] + .15, X[3] - .15, F - .12, LINTEL - .02, .42, parts=8)
    # A board that hangs out over the street: plain wood.
    h.box((X[1] - .03, F - 1.02, 1.95), (X[1] + .03, F - .42, 2.72), "timber", grain=2, solid=True)
    if h.version == 2: return
    for k, (z, deep) in enumerate(((FLOOR + .02, .42), (1.0, .36), (1.5, .34), (2.0, .32))): h.box((X[1] + .15, B - .05 - deep, z), (X[2] - .05, B - .06, z + .035), "timber", grain=0); h.box((X[3] + .05, B - .05 - deep, z), (R - .1, B - .06, z + .035), "timber", grain=0)
    for x in (X[1] + .15, X[2] - .08, X[3] + .05, R - .13): h.box((x, B - .42, FLOOR), (x + .03, B - .06, 2.25), "timber", grain=2)
    h.stop((X[1] + .15, B - .5, FLOOR), (X[2], B, 2.3)); h.stop((X[3], B - .5, FLOOR), (R, B, 2.3))
    if h.near:
        for a, b in ((X[1] + .3, X[2] - .2), (X[3] + .2, R - .25)):
            for r, z in enumerate((FLOOR + .055, 1.035, 1.535, 2.035)):
                n = 5 + r % 2
                for i in range(n):
                    x = a + (b - a) * i / (n - 1); q = h.rng.uniform(.8, 1.15); kind = (i + r * 2) % 4
                    if kind == 0: h.turned((x, B - .24, z), [(.05 * q, 0), (.10 * q, .08), (.095 * q, .17), (.045 * q, .23), (.055 * q, .26), (0, .25)], "glaze", 10)
                    elif kind == 1: h.box((x - .09, B - .32, z), (x + .09, B - .14, z + .15 * q), "timber")
                    elif kind == 2: h.turned((x, B - .24, z), [(.035, 0), (.09, .07), (.08, .07), (0, .03)], "clay", 10)
                    else:
                        for m in range(3): h.pole([(x - .10, B - .33 + m * .075, z + .037), (x + .10, B - .33 + m * .075, z + .037)], [.036, .036], ("noren", "red_cloth", "washi")[(m + i) % 3], 7)
        M.lamp(h, X[3] + .4, .2); h.fires[-1] = (h.fires[-1][0], .9)
    # On the edge of the floor: baskets, a slanting tray; in the passage and outside: bales, barrels, sacks.
    for i in range(5): basket(h, X[1] + .42 + i * .62, F + .38, FLOOR, .25, ("persimmon", "leaf_green", "radish")[i % 3])
    for i in range(3): sack(h, X[1] + .5 + i * .56, F + 1.15, FLOOR, .22, .44)
    h.box((X[2] + .9, -.5, FLOOR), (X[2] + 1.7, .0, FLOOR + .30), "timber", grain=0, solid=True); M.cushion(h, X[2] + 1.3, .5)  # where the merchant will sit
    for x, y, z in ((L + .5, .9, .05), (L + .5, 1.4, .05), (L + .5, 1.15, .42)): bale(h, x, y, z)
    h.stop((L + .1, .65, 0), (L + .9, 1.65, .8)); barrel(h, L + .45, -.2, .05); barrel(h, R - .4, F - .55, 0); barrel(h, R - .98, F - .5, 0, .22, .5); sack(h, R - 1.45, F - .45, 0); h.stop((R - 1.7, F - .85, 0), (R - .1, F - .2, .65)); h.stop((L + .15, -.5, 0), (L + .75, .1, .7))

def smithy(h):
    """One room of beaten earth, black with smoke, two bays open to the street. A forge, an anvil, blades on the wall."""
    L, R, F, B = lay(3, 3); X, Y = M.XS, M.YS; top = 3.0; h.weather = V((1, 9, 4)); g = Gable(L - .75, R + .75, B, top + .27, .46, .95, .06); skeleton(h, g, top); gable_wall(h, g, top, "dark_boards"); gable_roof(h, g, "shingles", stones=True)
    for i in range(3): board_wall(h, 0, B, X[i], 1, .1, top)
    for j in range(3): board_wall(h, 1, L, Y[j], -1, .1, top, window=(.4, 1.42, 1.3, 2.1) if j == 1 else None); board_wall(h, 1, R, Y[j], 1, .1, top, window=(.4, 1.42, 1.3, 2.1) if j == 0 else None)
    board_wall(h, 0, F, X[2], -1, .1, top, window=(.35, 1.47, 1.25, 2.1)); s = Side(h, 0, F, L, -1); s.slab(0, 2 * KEN, LINTEL + .15, top, "dark_boards", .035, grain=2, skip="z"); s.rail(LINTEL + .08, .14, .16, u1=2 * KEN); h.stop((L, F - .05, LINTEL), (X[2], F + .05, top))
    sill(h, ((L - .1, B - .1), (R + .1, B + .1)), ((L - .1, F - .1), (L + .1, B)), ((R - .1, F - .1), (R + .1, B)), ((X[2], F - .1), (R, F + .1))); h.box((L, F - .1, -.1), (R, B, .05), "earth_floor", skip="z", solid=True)
    if h.version < 2: curtain(h, L + .15, X[1] - .12, F - .1, LINTEL, .45)
    # The forge against the back wall, with a hood of clay.
    x, y = .75, B - 1.15; h.box((x - .75, y, .05), (x + .75, B - .06, .62), "clay", skip="z", solid=True); h.box((x - .42, y - .01, .60), (x + .42, y + .75, .635), "charcoal", skip="z")
    for lo, hi in (((x - .75, y), (x - .42, B - .1)), ((x + .42, y), (x + .75, B - .1))): h.box((*lo, .62), (*hi, .86), "clay", skip="z", solid=True)
    a = [V((x + s * .75, y + t, 1.95)) for s, t in ((-1, -.05), (1, -.05), (1, 1.1), (-1, 1.1))]; b = [V((x + s * .28, y + t, 3.0)) for s, t in ((-1, .45), (1, .45), (1, 1.1), (-1, 1.1))]
    for i in range(4): q = [a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]]; n = (q[1] - q[0]).cross(q[3] - q[0]); n = n if n.dot(q[0] - V((x, y + .6, 2.5))) > 0 else -n; uv = [((v.x + v.y) / 1.7, v.z / 1.7) for v in q]; h.face(q, [n] * 4, uv, "clay"); h.face([v - n.normalized() * .02 for v in q], [-n] * 4, uv, "charcoal")
    h.box((x - .28, y + .45, 3.0), (x + .28, B - .1, g.under(B - .6) + .05), "clay", skip="zZ"); h.stop((x - .75, y, 1.95), (x + .75, B, 3.2))
    if h.version == 2: return
    for i in range(12 if h.near else 5): t = i * 2.4; q = .035 * i; c = V((x + math.cos(t) * q * .9, y + .36 + math.sin(t) * q * .7, .65)); w = V((math.cos(t * 3), math.sin(t * 3), .3)) * .05; h.pole([c - w, c + w], [.035, .03], "ember" if i % 3 else "charcoal", 6)
    h.fires.append((V((x, y + .3, .85)), 1.5)); h.fires.append((V((x, y - 1.3, 1.9)), .7))  # and what the smoky walls give back
    h.box((x - 1.75, y + .2, .05), (x - .80, y + .72, .72), "boards", grain=0, skip="z", solid=True); h.pole([(x - 2.15, y + .46, .42), (x - 1.75, y + .46, .42)], [.022, .022], "timber", 7); h.pole([(x - 2.15, y + .32, .42), (x - 2.15, y + .60, .42)], [.022, .022], "timber", 7)  # the bellows, a box with a rod
    ax, ay = .15, -.25; h.pole([(ax, ay, 0), (ax, ay, .42)], [.24, .22], "log", 12); h.box((ax - .20, ay - .09, .42), (ax + .20, ay + .09, .60), "plain_steel"); h.stop((ax - .24, ay - .24, 0), (ax + .24, ay + .24, .62))
    if h.near: h.pole([(ax - .30, ay - .02, .63), (ax + .34, ay + .03, .63)], [.016, .016], "timber", 6); h.box((ax - .36, ay - .09, .605), (ax - .26, ay + .06, .665), "cast_iron"); h.box((ax - .05, ay + .02, .602), (ax + .55, ay + .055, .612), "ember")
    h.box((-.95, .1, .05), (-.45, .95, .40), "boards", grain=1, solid=True); h.box((-.91, .14, .37), (-.49, .91, .405), "water", skip="xXyYz")  # the trough
    for i in range(3): sack(h, R - .4, B - .5 - i * .52, .05, .24, .5, "charcoal" if i == 1 else "sack")
    h.stop((R - .7, B - 1.8, 0), (R - .1, B - .2, .6)); h.box((L + .08, -.6, .72), (L + .62, 1.35, .78), "timber", grain=1, solid=True)
    for y in (-.5, 1.25): h.beam((L + .52, y, .05), (L + .52, y, .72), .07, up=V((0, 1, 0)))
    if h.near:
        for i in range(5): z = 1.05 + i * .20; y = -.35; h.pole([(L + .07, y, z), (L + .10, y + .35, z + .035), (L + .10, y + .72, z + .03), (L + .07, y + 1.05, z)] if i % 2 else [(L + .08, y + .05, z), (L + .08, y + .95, z + .02)], [.012, .016, .016, .006] if i % 2 else [.014, .010], "plain_steel", 4)
        for i in range(6): y = -.45 + i * .28; h.pole([(L + .2, y, .80), (L + .5, y + .06, .80)], [.014, .014], "timber" if i % 2 else "plain_steel", 6); h.box((L + .47, y, .782), (L + .58, y + .09, .84), "cast_iron")
        barrel(h, R - .4, F + .45, .05); h.stop((R - .7, F + .15, 0), (R - .1, F + .75, .7))

def storehouse(h):
    """Thick walls of white lime, small openings, a tiled roof: it must not burn. Kept shut."""
    L, R, F, B = lay(3, 2); top = 4.0; h.weather = V((5, 5, 0)); g = Gable(L - .60, R + .60, B + .1, top + .42, .52, .55, .13); w = .12
    h.box((L - .22, F - .22, -.2), (R + .22, B + .22, .34), "footing", skip="z", solid=True); h.box((L - w, F - w, .34), (R + w, B + w, 1.35), "dark_boards", grain=2, skip="zZ"); h.box((L - w + .03, F - w + .03, 1.35), (R + w - .03, B + w - .03, top + .1), "lime", skip="zZ"); h.stop((L - w, F - w, 0), (R + w, B + w, top + .4))
    for z, out in ((top - .30, .05), (top - .12, .11), (top + .06, .17)): h.box((L - w - out, F - w - out, z), (R + w + out, B + w + out, z + .19), "lime")
    if h.version < 2: h.box((L - w - .025, F - w - .025, 1.32), (R + w + .025, B + w + .025, 1.41), "timber", grain=0)
    for x, out in ((L - w + .03, -1), (R + w - .03, 1)):
        q = [V((x, F - .1, top)), V((x, F - .1, g.under(F - .1))), V((x, 0, g.under(0))), V((x, B + .1, g.under(B + .1))), V((x, B + .1, top))]; h.face(q, [(out, 0, 0)] * 5, [(v.y / 2.4, v.z / 2.4) for v in q], "lime")
        h.box((x - .10, -.30, top - .62), (x + .10, .30, top + .02), "lime"); h.box((min(x, x + out * .11), -.2, top - .52), (max(x, x + out * .11), .2, top - .08), "cast_iron")
    if h.near:
        for i in range(17): u = L + (R - L) * i / 16; h.beam((u, F - w - .012, .36), (u, F - w - .012, 1.32), .035, .02, up=V((0, 1, 0)), soft=0); h.beam((u, B + w + .012, .36), (u, B + w + .012, 1.32), .035, .02, up=V((0, 1, 0)), soft=0)
    gable_roof(h, g, "roof_tiles")
    f = F - w; h.box((-.95, f - .10, .34), (.95, f + .02, 2.62), "lime")  # a thick frame, two doors, their iron
    for s in (-1, 1):
        a, b = sorted((s * .02, s * .74)); h.box((a, f - .15, .42), (b, f - .09, 2.42), "boards", grain=2)
        if h.version < 2:
            for z in (.62, 1.4, 2.2): h.box((a, f - .162, z), (b, f - .148, z + .07), "cast_iron")
            h.pole([(s * .10, f - .16, 1.52), (s * .10, f - .21, 1.44), (s * .18, f - .21, 1.44), (s * .18, f - .16, 1.52)], [.010] * 4, "cast_iron", 6)
    if h.near: h.box((-.11, f - .20, 1.22), (.11, f - .145, 1.36), "cast_iron")
    low = Gable(-1.35, 1.35, 0, 3.18, .38, .95, .11); h.shift = V((0, f, 0)); gable_roof(h, low, "roof_tiles", (-1,)); h.shift = V(); h.stop((-1.35, f - .95, 2.68), (1.35, f, 3.05))
    for s in (-1, 1): h.beam((s * 1.15, f, 2.95), (s * 1.15, f - .8, 2.72), .08, .11); h.beam((s * 1.15, f, 2.35), (s * 1.15, f - .55, 2.75), .07, .08)
    if h.version < 2: stone(h, (-.95, f - .85, -.1), (.95, f - .12, .20))

def barn(h):
    """Open in front, boards on three sides, a plain roof of thatch: straw, tools, room for an animal."""
    L, R, F, B = lay(3, 2); X, Y = M.XS, M.YS; top = 2.7; h.weather = V((2, 7, 7)); g = Gable(L - .7, R + .7, B, top + .50, .85, .75, .30); skeleton(h, g, top); gable_wall(h, g, top, "dark_boards"); gable_roof(h, g, "thatch_slope")
    for i in range(3): board_wall(h, 0, B, X[i], 1, .1, top)
    for j in range(2): board_wall(h, 1, L, Y[j], -1, .1, top); board_wall(h, 1, R, Y[j], 1, .1, top, window=(.4, 1.42, 1.3, 2.0) if j else None)
    h.box((L, F - .1, -.1), (R, B, .05), "earth_floor", skip="z", solid=True)
    if h.version == 2: return
    h.beam((X[2], F, 1.1), (X[2], B, 1.1), .09, .12); h.beam((X[2], F, .6), (X[2], B, .6), .09, .12); h.beam((X[2], 0, .05), (X[2], 0, 1.2), .11, up=V((0, 1, 0))); h.stop((X[2] - .05, F, 0), (X[2] + .05, B, 1.2)); h.beam((X[2], F, 1.05), (R, F, 1.05), .08, .11); h.stop((X[2], F - .05, 0), (R, F + .05, 1.15))
    h.box((X[2] + .15, B - .55, .35), (R - .12, B - .10, .75), "boards", grain=0, solid=True); h.box((X[2] + .19, B - .51, .60), (R - .16, B - .14, .77), "straw")
    for i in range(16 if h.near else 6): r = i // 6; straw_sheaf(h, (L + .30 + (i % 6) * .36 + r * .15, B - .32 - r * .35, .05), (L + .35 + (i % 6) * .36 + r * .15, B - .12 - r * .12, 1.35), .20)
    h.stop((L + .05, B - 1.15, 0), (L + 2.5, B, 1.3))
    for x, y, z in ((L + .5, F + .6, .05), (L + .5, F + 1.08, .05), (L + .5, F + .84, .42)): bale(h, x, y, z)
    h.stop((L + .1, F + .35, 0), (L + .9, F + 1.35, .85))
    if h.near:
        for i, x in enumerate((X[2] - .28, X[2] - .55)): h.pole([(x, .9, .05), (x - .05, B - .1, 1.75)], [.018, .018], "timber", 6); h.box((x - .10, .80, .05), (x + .10, .92, .10), "cast_iron")

# ---------------------------------------------------------------- where the sword is learned
STRAW, WINDS, WINDER = (0, .1), math.radians(43), 2.45  # where the straw man stands; from him to the axle that winds him up: which way, how far. As in Winder.cs

def practice_house(h):
    """A small hall, open to the front: a floor of boards to stand on, on the walls pictures of men who fight (paintings.png, make_paintings.py), wooden swords on a rack, and in the middle the foot on which the straw man turns."""
    L, R, F, B = lay(3, 3); X, Y = M.XS, M.YS; top = 2.75; h.weather = V((8, 1, 3)); g = Gable(L - .65, R + .65, B, top + .52, .62, .85, .07); skeleton(h, g, top, missing=((1, 0), (2, 0))); gable_wall(h, g, top, "dark_boards"); gable_roof(h, g, "shingles", stones=True)
    for i in range(3): board_wall(h, 0, B, X[i], 1, .1, top)
    for j in range(3): board_wall(h, 1, L, Y[j], -1, .1, top, window=(.4, 1.42, 1.3, 2.0) if j == 0 else None); board_wall(h, 1, R, Y[j], 1, .1, top, window=(.4, 1.42, 1.3, 2.0) if j == 0 else None)
    h.beam((L, F, top - .12), (R, F, top - .12), .15, .24)
    h.box((L, F - .12, -.1), (R, B, .12), "boards", grain=0, skip="z", solid=True); stone(h, (-.75, F - .62, -.1), (.75, F - .16, .06))
    def picture_(n, axis, line, mid, way):
        """Number n of the six, on paper, held between two sticks. way: where the wall looks to."""
        wide, z0, z1 = 1.36, 1.02, 2.00; u0, v0 = (n % 3) / 3, .5 - (n // 3) * .5
        at = lambda u, z, off: V((mid - way * u, line + way * off, z)) if axis == 0 else V((line + way * off, mid + way * u, z))
        k = 4 if h.near else 1
        for a in range(k):
            for b in range(2 if h.near else 1):
                c = 2 if h.near else 1; q = [(-.5 + a / k, b / c), (-.5 + (a + 1) / k, b / c), (-.5 + (a + 1) / k, (b + 1) / c), (-.5 + a / k, (b + 1) / c)]
                normal = V((0, way, 0)) if axis == 0 else V((way, 0, 0)); h.face([at(x * wide, z0 + (z1 - z0) * y, .075) for x, y in q], [normal] * 4, [(u0 + (x + .5) / 3, v0 + y / 2) for x, y in q], "paintings")
        if h.version < 2:
            for z in (z0, z1): h.pole([at(-wide / 2 - .05, z, .08), at(wide / 2 + .05, z, .08)], [.017, .017], "timber", 7)
    if h.version == 2: return
    for j in (1, 2): picture_(j - 1, 1, L, (Y[j] + Y[j + 1]) / 2, 1); picture_(j + 1, 1, R, (Y[j] + Y[j + 1]) / 2, -1)
    picture_(4, 0, B, (X[0] + X[1]) / 2, -1); picture_(5, 0, B, (X[2] + X[3]) / 2, -1)
    # The rack: two uprights with pegs. The highest place is free, for the sword of whoever practises.
    for s in (-1, 1):
        h.beam((s * .42, B - .16, .12), (s * .42, B - .16, 1.62), .06, .05, up=V((0, 1, 0)))
        for z in (.72, .98, 1.24, 1.50): h.beam((s * .42, B - .17, z), (s * .42, B - .30, z + .025), .035, .035)
    h.beam((-.50, B - .16, 1.62), (.50, B - .16, 1.62), .07, .05); h.stop((-.5, B - .32, 0), (.5, B, 1.65))
    for z in (.76, 1.02, 1.28): h.pole([(-.50, B - .245, z), (-.24, B - .245, z - .002), (.1, B - .245, z + .012), (.54, B - .245, z + .045)], [.016, .016, .0145, .009], "timber", 8)
    # Two rings cut into the floor round the straw man: between them he is within reach of a sword, and whoever stands there of his arm.
    dx, dy = STRAW; up_ = [(0, 0, 1)] * 4; n = 72 if h.near else 28
    def cut_(q): h.face([V((x, y, .1225)) for x, y in q], up_, [(0, 0)] * 4, "charcoal")
    for r in (1.0, 1.35):
        for i in range(n): cut_([(dx + math.cos(a) * e, dy + math.sin(a) * e) for a, e in ((2 * math.pi * i / n, r - .012), (2 * math.pi * (i + 1) / n, r - .012), (2 * math.pi * (i + 1) / n, r + .012), (2 * math.pi * i / n, r + .012))][::-1])
    if h.near:
        for i in range(24):
            a = 2 * math.pi * i / 24; u, v = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0)) * .007; o = V((dx, dy, 0)); long = .11 if i % 6 == 0 else .045
            for r0, r1 in ((1.0, 1.0 + long), (1.35 - long, 1.35)): cut_([((o + u * r + v * s).x, (o + u * r + v * s).y) for r, s in ((r0, -1), (r1, -1), (r1, 1), (r0, 1))])
    # The works that turn him (winder_*): a frame with an axle in the corner, a rope down from it to a shaft in a slot of the floor, and a stone on a rope over the beam.
    u = V((math.cos(WINDS), math.sin(WINDS), 0)); s = V((-u.y, u.x, 0)); o = V((dx, dy, 0)); w = o + u * WINDER; at = lambda along, aside, z: w + u * along + s * aside + V((0, 0, z))
    q = [o + u * .30 + s * -.05, w + u * .05 + s * -.05, w + u * .05 + s * .05, o + u * .30 + s * .05]; cut_([(p.x, p.y) for p in q])
    for a in (-.22, .30):
        h.beam(at(a, 0, .12), at(a, 0, 1.25), .085, up=u); h.beam(at(a, -.30, .16), at(a, .30, .16), .08, .09)
        for k in (-1, 1): h.beam(at(a, k * .27, .18), at(a, 0, .62), .05, up=u)
    h.beam(at(-.27, 0, 1.27), at(.35, 0, 1.27), .10, .06)
    for k in (-1, 1): h.pole([at(0, k * .222, 1.0), at(0, k * .078, .11)], [.009, .009], "rope", 6, False)
    h.beam(at(.16, -.35, 2.56), at(.16, .45, 2.56), .09, .10); h.pole([at(.12, .13, 2.44), at(.20, .13, 2.44)], [.085, .085], "timber", 14)
    h.pole([at(.16, .055, 1.0), at(.16, .055, 2.44)], [.009, .009], "rope", 6, False)
    c = w + u * .04; h.stop((c.x - .34, c.y - .34, 0), (c.x + .34, c.y + .34, 1.30))
    for x, y in ((L + .35, F + .42), (L + .62, F + .36)): bale(h, x, y + .5, .12, 1)
    h.stop((L + .1, F + .35, 0), (L + .9, F + 1.4, .55))
    # Two lanterns of paper on the floor beside the rack.
    for x in (-.80, .80): h.shift = V((0, 0, .12 - FLOOR)); M.lamp(h, x, B - .30); h.shift = V(); h.fires[-1] = (V((x, B - .5, .60)), 1.5)

def straw_man(h):
    """What stands on that foot and turns: a post, a body of straw bound with rope, a head of sacking, and to each side an arm that ends in a stick. Its middle is where it turns, its feet are the floor."""
    n = 18 if h.near else 9
    h.pole([(0, 0, .03), (0, 0, 1.52)], [.045, .042], "hammer_wood", 10)
    h.turned((0, 0, 0), [(.075, .60), (.150, .64), (.165, .80), (.150, .98), (.175, 1.16), (.188, 1.30), (.150, 1.38), (.07, 1.405)], "dummy_straw", n)
    for z, r in ((.72, .164), (.97, .155), (1.20, .184)): h.turned((0, 0, z), [(r - .004, -.022), (r + .011, -.012), (r + .013, 0), (r + .011, .012), (r - .004, .022)], "dummy_rope", n)
    if h.near:
        for i in range(34):  # ends of straw that stand out below and at the neck
            a = i * 2.39996; low = i % 3 > 0; r = .148 if low else .10; z = .655 if low else 1.385; d = V((math.cos(a), math.sin(a), 0)); h.pole([d * r + V((0, 0, z)), d * (r + h.rng.uniform(.015, .05)) + V((0, 0, z + (-h.rng.uniform(.05, .10) if low else h.rng.uniform(.01, .05))))], [.006, .003], "dummy_straw", 4, False)
    h.turned((0, 0, 1.52), [(.045, -.12), (.07, -.10), (.105, -.045), (.118, .02), (.108, .085), (.07, .13), (0, .148)], "dummy_sack", n); h.turned((0, 0, 1.52), [(.055, -.128), (.066, -.118), (.066, -.106), (.055, -.096)], "dummy_rope", n)
    for s in (-1, 1):
        h.pole([(s * .08, 0, 1.27), (s * .30, 0, 1.27), (s * .50, 0, 1.265)], [.070, .062, .050], "dummy_straw", 10 if h.near else 6)
        for x in (.27, .45): h.pole([(s * (x - .014), 0, 1.268), (s * (x + .014), 0, 1.268)], [.068, .066] if x < .3 else [.057, .056], "dummy_rope", 10 if h.near else 6, False)
        h.pole([(s * .44, 0, 1.265), (s * .80, 0, 1.262), (s * 1.14, 0, 1.262)], [.019, .018, .015], "hammer_wood", 8)

def disc(h, y0, y1, r, mat, n): h.pole([(0, y0, 0), (0, y1, 0)], [r, r], mat, n)

def winder_crank(h):
    """The axle, along y, with its handle at -y: a wheel for the rope that goes down, and a drum for the rope of the stone."""
    n = 22 if h.near else 10; h.pole([(0, -.36, 0), (0, .34, 0)], [.026, .026], "hammer_wood", 10); disc(h, -.030, .030, .205, "hammer_wood", n); disc(h, -.040, -.026, .228, "hammer_wood", n); disc(h, .026, .040, .228, "hammer_wood", n); disc(h, -.012, .012, .217, "dummy_rope", n)
    disc(h, .08, .24, .045, "hammer_wood", 12)
    for i in range(5): disc(h, .098 + i * .026, .122 + i * .026, .056, "dummy_rope", 12)
    h.beam((0, -.335, -.05), (0, -.335, .185), .05, .035, up=V((0, 1, 0))); h.pole([(0, -.34, .15), (0, -.50, .15)], [.019, .021], "hammer_wood", 10)
    for i in range(4): a = i * math.pi / 2 + .4; h.pole([(math.cos(a) * .13, -.046, math.sin(a) * .13), (math.cos(a) * .13, .046, math.sin(a) * .13)], [.014, .014], "hammer_iron", 6)

def winder_shaft(h):
    """What lies in the slot of the floor and turns, from the foot of the frame (0) to the straw man (-y)."""
    end = -(WINDER - .31); h.pole([(0, .05, 0), (0, end, 0)], [.022, .022], "hammer_wood", 8); disc(h, -.020, .020, .066, "dummy_rope", 14)
    for y in (-.03, .03): disc(h, y - .006, y + .006, .078, "hammer_wood", 14)
    for i in range(7): y = -.35 - i * .25; disc(h, y - .012, y + .012, .029, "hammer_iron", 8)
    for i in range(6): a = i * math.pi / 3; h.pole([(math.cos(a) * .042, end - .02, math.sin(a) * .042), (math.cos(a) * .042, end + .05, math.sin(a) * .042)], [.008, .008], "hammer_wood", 6)
    for y in (end - .02, end + .05): disc(h, y - .006, y + .006, .054, "hammer_wood", 12)

def winder_table(h):
    """The round piece of floor on which the straw man stands: it turns, driven at the pegs of its rim."""
    n = 30 if h.near else 14; h.turned((0, 0, 0), [(.30, 0), (.30, .026), (.285, .032), (.12, .032), (.115, .05), (.10, .17), (.06, .18), (0, .18)], "hammer_wood", n)
    for i in range(20): a = i * math.pi / 10; h.pole([(math.cos(a) * .272, math.sin(a) * .272, .02), (math.cos(a) * .272, math.sin(a) * .272, .058)], [.011, .009], "hammer_iron" if i % 5 == 0 else "hammer_wood", 6)

def winder_weight(h):
    """A stone in a sling, hanging from 0."""
    n = 14 if h.near else 8; h.turned((0, 0, -.42), [(0, 0), (.09, .005), (.142, .05), (.155, .13), (.135, .22), (.08, .27), (0, .275)], "dummy_stone", n)
    for i in range(4): a = i * math.pi / 2 + .3; c, d = math.cos(a), math.sin(a); h.pole([(c * .03, d * .03, -.424), (c * .147, d * .147, -.375), (c * .162, d * .162, -.29), (c * .142, d * .142, -.20), (c * .06, d * .06, -.10), (0, 0, 0)], [.009] * 6, "dummy_rope", 6, False)

def winder_rope(h): h.pole([(0, 0, 0), (0, 0, -1)], [.009, .009], "dummy_rope", 6, False)

def bokken(h):
    """A sword of oak, as long and as curved as the katana, held at the same place. The point ahead (-y), the edge down."""
    n = 14 if h.near else 6; rows = []
    for i in range(n + 1):
        t = i / n; y = .265 - t * .985; blade = max(0, -y / .72); bow = .012 * blade - .018 * (1 - (2 * blade - 1) ** 2) if y < 0 else 0; k = min(1, max(0, (blade - .93) / .07)); w = (.0165 - .0035 * blade) * (1 - .75 * k); th = (.0125 - .003 * blade) * (1 - .5 * k)
        rows.append([V((th * math.cos(a), y, w * math.sin(a) + bow + .010 * k)) for a in [2 * math.pi * j / 10 for j in range(10)]])
    for i in range(n):
        for j in range(10):
            q = [rows[i][j], rows[i][(j + 1) % 10], rows[i + 1][(j + 1) % 10], rows[i + 1][j]]; m = [sum(rows[r], V()) / 10 for r in (i, i, i + 1, i + 1)]; h.face(q, [p - c for p, c in zip(q, m)], [(p.x * 20, p.y * 3) for p in q], "hammer_wood")
    for row, way in ((rows[0], 1), (rows[-1], -1)): h.face(row, [(0, way, 0)] * 10, [(0, 0)] * 10, "hammer_wood")

# ---------------------------------------------------------------- small things
def well(h):
    h.weather = V((3, 3, 9)); w = .55; g = Gable(-1.15, 1.15, 0, 2.95, .55, .95, .05)
    for r in range(4):
        z = .10 + r * .19
        for s in (-1, 1): h.beam((-w - .16, s * w, z), (w + .16, s * w, z), .10, .17); h.beam((s * w, -w - .16, z + .02), (s * w, w + .16, z + .02), .10, .17)
    h.stop((-w - .1, -w - .1, 0), (w + .1, w + .1, .80)); h.box((-w, -w, .28), (w, w, .30), "water", skip="xXyYz")
    if h.version < 2: stone(h, (-1.25, -1.45, -.1), (1.25, -.72, .07))
    for s in (-1, 1): h.beam((s * .92, 0, 0), (s * .92, 0, 2.85), .13, up=V((0, 1, 0)), solid=True)
    h.beam((-1.1, 0, 2.42), (1.1, 0, 2.42), .12, .15, solid=True); gable_roof(h, g, "shingles", stones=False)
    if h.version == 2: return
    h.pole([(0, -.05, 2.08), (0, .05, 2.08)], [.17, .17], "timber", 14 if h.near else 8); h.pole([(0, 0, 2.08), (0, 0, 2.36)], [.012, .012], "cast_iron", 5)
    for x in (-.17, .17): h.pole([(x, 0, 2.08), (x, 0, 1.12 if x < 0 else .5)], [.012, .012], "rope", 5)
    bucket(h, (-.17, 0, .83), .14, .24); bucket(h, (1.0, -.95, 0), .19, .30)

def gate(h):
    """Two posts and a small roof where the path enters the village."""
    h.weather = V((7, 1, 2)); g = Gable(-2.35, 2.35, 0, 3.95, .42, .80, .06)
    for s in (-1, 1):
        x = s * 1.85; h.beam((x, 0, -.1), (x, 0, 3.55), .24, up=V((0, 1, 0)), solid=True); h.beam((x, .75, -.1), (x, .75, 2.1), .15, up=V((0, 1, 0)), solid=True)
        for z in (.65, 1.75): h.beam((x, -.12, z), (x, .85, z), .08, .13)
        if h.near: h.box((x - .22, -.22, -.1), (x + .22, .22, .12), "footing", skip="z")
        h.beam((x, -.65, 3.52), (x, .65, 3.52), .11, .15)
    h.stop((-2.3, -.08, 2.90), (2.3, .08, 3.64)); h.beam((-2.3, 0, 3.05), (2.3, 0, 3.05), .16, .24); h.beam((-2.2, 0, 3.55), (2.2, 0, 3.55), .14, .18); gable_roof(h, g, "shingles", stones=True)
    if h.near:
        for i in range(9): x = -1.5 + i * .375; h.pole([(x, 0, 2.93), (x, .01, 2.93 - .10 - .10 * (i % 2))], [.03, .008], "straw", 6)
        h.pole([(-1.75, -.02, 2.94), (-.8, -.02, 2.88), (0, -.02, 2.92), (.8, -.02, 2.88), (1.75, -.02, 2.94)], [.028] * 5, "rope", 7)

def brush_fence(h):
    """Thin branches bound between bamboo: low, round and dark."""
    h.weather = V((4, 4, 4))
    for x in (-1.2, 1.2): h.pole([(x, 0, -.2), (x, 0, 1.12)], [.05, .045], "log", 7)
    n = 40 if h.near else 14
    for i in range(n): x = -1.28 + 2.56 * i / (n - 1); s = -1 if i % 2 else 1; r = .030 if h.near else .055; h.pole([(x + h.rng.uniform(-.03, .03), s * .03, -.05), (x + h.rng.uniform(-.05, .05), s * h.rng.uniform(.01, .05), h.rng.uniform(.88, 1.06))], [r, r * .55], "log", 4 if h.near else 3, False)
    for z in (.22, .78):
        for s in (-1, 1): h.pole([(-1.3, s * .075, z), (1.3, s * .075, z + .01)], [.022, .022], "old_bamboo", 6 if h.near else 4)
    h.stop((-1.3, -.08, 0), (1.3, .08, 1.05))

def rack(h):
    """Rice straw hung to dry over a pole."""
    for x in (-1.7, 0, 1.7):
        for s in (-1, 1): h.pole([(x, s * .5, -.1), (x, -s * .09, 1.75)], [.035, .03], "old_bamboo", 6)
    h.pole([(-2.0, 0, 1.58), (2.0, 0, 1.58)], [.04, .035], "old_bamboo", 7); n = 20 if h.near else 9
    for i in range(n):
        x = -1.75 + 3.5 * i / (n - 1)
        for s in (-1, 1): straw_sheaf(h, (x + h.rng.uniform(-.03, .03), s * .27, .68 + h.rng.uniform(-.05, .05)), (x, s * .02, 1.70), .12)
    h.stop((-1.9, -.35, 0), (1.9, .35, 1.7))

def cart(h):
    """Two wheels, a bed of boards, two shafts resting on the ground."""
    tilt = lambda x, y, z: V((x, y, z + (y + .3) * .22)); n = 14 if h.near else 8
    for s in (-1, 1):
        x = s * .62; ring = [V((x, .25 + math.cos(2 * math.pi * k / n) * .52, .54 + math.sin(2 * math.pi * k / n) * .52)) for k in range(n)]
        for k in range(n): h.beam(ring[k], ring[(k + 1) % n], .06, .09, up=V((1, 0, 0)), soft=0)
        for k in range(6): t = math.pi * k / 3; h.beam((x, .25, .54), (x, .25 + math.cos(t) * .49, .54 + math.sin(t) * .49), .035, .05, up=V((1, 0, 0)), soft=0)
        h.pole([(x - .09, .25, .54), (x + .09, .25, .54)], [.09, .09], "timber", 9); h.beam(tilt(s * .42, -2.1, .52), tilt(s * .42, 1.25, .52), .08, .10)
    h.pole([(-.68, .25, .54), (.68, .25, .54)], [.035, .035], "timber", 7)
    for i in range(6): y = -.75 + i * .38; h.beam(tilt(-.52, y, .60), tilt(.52, y, .60), .36, .03, mat="boards", soft=0)
    h.beam(tilt(-.45, -2.05, .52), tilt(.45, -2.05, .52), .06, .06)
    for x, y in ((-.2, .15), (.22, .15), (0, .75)): bale(h, x, y, .60 + (y + .3) * .22, 1, .19, .66)
    h.stop((-.7, -.9, 0), (.7, 1.3, 1.05)); h.stop((-.45, -2.1, 0), (.45, -.9, .5))

def crops(h):
    """A ridge of earth with greens, four metres of it."""
    n = 8 if h.near else 2; prof = [(-.42, -.06), (-.22, .13), (0, .17), (.22, .13), (.42, -.06)]
    for k in range(n):
        for i in range(4):
            q = [V((-2 + 4 * (k + a) / n, prof[i + b][0], prof[i + b][1])) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]; q = [p + V((0, 0, uneven(p * 1.7, .07))) for p in q]; h.face(q, [V((0, p.y * 1.4, .5)) for p in q], [(p.x / 2, p.y / 2) for p in q], "earth_floor")
    for i in range(11 if h.version < 2 else 0):
        x = -1.85 + i * .37 + h.rng.uniform(-.05, .05); size = h.rng.uniform(.75, 1.2); m = 9 if h.near else 5
        for k in range(m):
            t = k * 2.4 + i; d = V((math.cos(t), math.sin(t), 0)); side = V((-d.y, d.x, 0)); rise = .30 - .022 * k; far = (.10 + .017 * k) * size; o = V((x, 0, .14)); a, b, c = o, o + d * far * .7 + V((0, 0, rise * size * .75)), o + d * far * 1.75 + V((0, 0, rise * size * (.95 - .05 * k)))
            for p, q, wa, wb in ((a, b, .012, .065 * size), (b, c, .065 * size, .012)):
                f = [p - side * wa, p + side * wa, q + side * wb, q - side * wb]; up = (d * -.4 + V((0, 0, 1))); h.face(f, [up] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "leaf_green", [.2] * 4); h.near and h.face(f, [-up] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "leaf_green", [.2] * 4)

def stall(h):
    """Where the merchant sits before the shop: a mat, a cushion, and the best of the goods beside it."""
    h.box((-1.35, -.55, -.05), (1.35, .55, .035), "straw", grain=0); M.cushion(h, 0, .05, .03, .31)
    if h.version == 2: return
    basket(h, -.95, -.18, .035, .25, "persimmon"); basket(h, -.95, .34, .035, .21, "radish"); basket(h, .98, -.20, .035, .23, "leaf_green")
    h.box((.72, .12, .035), (1.24, .48, .26), "timber", grain=0)
    if h.near:
        for i, x in enumerate((.82, .98, 1.13)): h.turned((x, .30, .26), [(.035, 0), (.065, .06), (.06, .13), (.03, .17), (.037, .19), (0, .18)], "glaze" if i % 2 == 0 else "clay", 10)

def bench(h):
    """A low bench of planks before a house, to sit on in the evening. The front looks to -y."""
    for i in range(3): h.box((-.80, -.20 + i * .137, .355), (.80, -.075 + i * .137, .40), "boards", grain=0)
    h.stop((-.80, -.20, 0), (.80, .20, .56))  # higher than people climb, or they plan their way across it
    for x in (-.58, .58):
        h.box((x - .035, -.17, -.04), (x + .035, -.10, .355), "timber", grain=2); h.box((x - .035, .10, -.04), (x + .035, .17, .355), "timber", grain=2)
        if h.version < 2: h.box((x - .025, -.10, .14), (x + .025, .10, .20), "timber", grain=1); h.box((x - .04, -.19, .315), (x + .04, .19, .355), "timber", grain=1)
    if h.version < 2: h.box((-.58, -.02, .15), (.58, .02, .19), "timber", grain=0)

def tea_bowl(h): h.turned((0, 0, -.035), [(.028, 0), (.032, .008), (.058, .035), (.062, .072), (.056, .072), (.048, .032), (0, .018)], "bowl_glaze", 18 if h.near else 8)

def hammer(h): h.pole([(0, .10, 0), (0, -.27, 0)], [.015, .017], "hammer_wood", 8); h.box((-.026, -.30, -.085), (.026, -.245, .065), "hammer_iron")

def token(h):
    """A piece of wood as big as a palm, burned with a wheel: Raizo's mark. It lies on the ground."""
    n = 28 if h.near else 12; h.turned((0, 0, 0), [(.038, 0), (.042, .003), (.042, .009), (.039, .012), (0, .012)], "hammer_wood", n)
    def ring(r, w):
        for i in range(n):
            a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; q = [V((math.cos(t) * e, math.sin(t) * e, .0124)) for t, e in ((a, r), (a, r + w), (b, r + w), (b, r))]; h.face(q, [(0, 0, 1)] * 4, [(0, 0)] * 4, "burned")
    ring(.030, .0035); ring(.006, .004)
    for i in range(8): d = V((math.cos(i * math.pi / 4), math.sin(i * math.pi / 4), 0)); s = V((-d.y, d.x, 0)) * .0013; z = V((0, 0, .0124)); h.face([d * .009 - s + z, d * .031 - s + z, d * .031 + s + z, d * .009 + s + z], [(0, 0, 1)] * 4, [(0, 0)] * 4, "burned")

def red_cloth(h):
    """A pole beside the goods with a strip of red cloth on it, to be seen from the edge of the woods."""
    h.pole([(0, 0, -.2), (.01, 0, 1.2), (0, 0, 2.55)], [.024, .022, .018], "old_bamboo", 8); h.pole([(-.04, 0, 2.42), (.56, 0, 2.46)], [.014, .012], "old_bamboo", 6); n = 12 if h.near else 3; m = 5 if h.near else 1
    at = lambda i, k: V((.05 + .46 * k / m, (.05 * math.sin(i * .9 + k * .8) + .03 * math.sin(k * 2.1)) * i / n, 2.43 + .03 * k / m - 1.35 * i / n))
    for i in range(n):
        for k in range(m):
            q = [at(i, k), at(i, k + 1), at(i + 1, k + 1), at(i + 1, k)]; normal = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
            for way in (-1, 1): h.face([v + normal * (.002 * way) for v in q], [normal * way] * 4, [(v.x * 2, v.z * 2) for v in q], "red_cloth")

def wrapped_stick(h):
    """What a boy makes of a stick and a black rag. It lies along x, the bare end to the right."""
    h.pole([(-.44, 0, 0), (-.1, .008, .004), (.2, -.005, 0), (.46, .006, .005)], [.013, .014, .013, .011], "hammer_wood", 8 if h.near else 5)
    line = [(-.46 + .72 * i / 22, .0165 + .003 * math.sin(i * 2.3) + (.006 if i in (5, 12, 18) else 0)) for i in range(23)]
    h.pole([(x, .004 * math.sin(x * 9), .002) for x, _ in line], [r * (.4 if i in (0, 22) else 1) for i, (_, r) in enumerate(line)], "black_rag", 9 if h.near else 5)
    for s in (0, 1): a = V((.25, .004, .012)); b = a + V((.05 + .03 * s, -.03 - .02 * s, -.045 - .02 * s)); w = V((.012, .012, 0)); [h.face([a - w, a + w, b + w, b - w], [(0, way, .3)] * 4, [(0, 0), (.1, 0), (.1, .2), (0, .2)], "black_rag") for way in (-1, 1)]

def cage_cart(h):
    """Jubei's cart, held level by a prop: a cage of bamboo on it, high enough for a child on his feet. The open side, where the door hangs, looks to -y. Its floor is .66 above the ground."""
    n = 14 if h.near else 8
    for s in (-1, 1):
        x = s * .66; ring = [V((x, .05 + math.cos(2 * math.pi * k / n) * .50, .50 + math.sin(2 * math.pi * k / n) * .50)) for k in range(n)]
        for k in range(n): h.beam(ring[k], ring[(k + 1) % n], .06, .09, up=V((1, 0, 0)), soft=0)
        for k in range(6): t = math.pi * k / 3 + .3; h.beam((x, .05, .50), (x, .05 + math.cos(t) * .47, .50 + math.sin(t) * .47), .035, .05, up=V((1, 0, 0)), soft=0)
        h.pole([(x - .08, .05, .50), (x + .08, .05, .50)], [.09, .09], "timber", 9); h.beam((s * .42, -.84, .56), (s * .42, 2.1, .56), .08, .10)
        h.pole([(s * .34, 1.72, .53), (s * .40, 1.80, -.08)], [.03, .034], "timber", 7)
    h.pole([(-.70, .05, .50), (.70, .05, .50)], [.035, .035], "timber", 7); h.beam((-.46, 2.05, .56), (.46, 2.05, .56), .06, .06)
    for i in range(5): y = -.66 + i * .345; h.beam((-.55, y, .63), (.55, y, .63), .335, .04, mat="boards", soft=0)
    x, front, back, low, top = .52, -.80, .86, .65, 1.94; m = 7 if h.near else 5
    for a in (-x, x):
        for b in (front, back): h.pole([(a, b, low - .05), (a, b, top + .06)], [.036, .034], "timber", m)
        for z in (low + .05, 1.32, top): h.pole([(a, front - .05, z), (a, back + .05, z)], [.024, .024], "old_bamboo", m)
        for k in range(1, 9): y = front + (back - front) * k / 9; h.pole([(a, y, low), (a + .006 * math.sin(k * 5), y, top + .03)], [.0165, .015], "old_bamboo", m)
    for z in (low + .05, 1.32, top): h.pole([(-x - .05, back, z), (x + .05, back, z)], [.024, .024], "old_bamboo", m)
    for z in (low + .03, top + .02): h.pole([(-x - .05, front, z), (x + .05, front, z)], [.026, .026], "timber", m)
    for k in range(1, 6): a = -x + 2 * x * k / 6; h.pole([(a, back, low), (a, back + .005, top + .03)], [.0165, .015], "old_bamboo", m)
    for k in range(9): y = front + (back - front) * k / 8; h.pole([(-x - .04, y, top + .04), (x + .04, y + .01, top + .04)], [.019, .017], "old_bamboo", m)
    if h.near:
        for a in (-x, x):
            for b in (front, back):
                for z in (1.32, top): h.pole([(a, b, z - .045), (a, b, z + .045)], [.046, .046], "rope", 8)
    h.stop((-.72, -.84, 0), (.72, .95, 2.0)); h.stop((-.46, .95, 0), (.46, 2.1, .62))

def cage_door(h):
    """The door of the cage, hung at x = 0, shut along +x; the lock sits at its other edge."""
    m = 7 if h.near else 5; wide, top = .97, 1.22
    for x in (.02, wide): h.pole([(x, 0, 0), (x, 0, top)], [.022, .021], "old_bamboo", m)
    for z in (.06, .62, top - .05): h.pole([(-.01, 0, z), (wide + .03, 0, z)], [.021, .021], "old_bamboo", m)
    for k in range(1, 6): x = wide * k / 6; h.pole([(x, 0, .01), (x, .004, top)], [.0155, .0145], "old_bamboo", m)
    for x in (wide - .035, wide + .03): h.pole([(x, -.004, .655), (x, -.034, .655)], [.008, .008], "cast_iron", 6)

def cage_lock(h):
    """The iron lock of the cage, as wide as a hand. Its middle is at 0, the keyhole looks to -y, the bow stands over it."""
    h.box((-.058, -.020, -.060), (.058, .020, .060), "cast_iron", grain=0); m = 6
    h.pole([(-.034, 0, .055), (-.034, 0, .092), (-.018, 0, .108), (.018, 0, .108), (.034, 0, .092), (.034, 0, .055)], [.0075] * 6, "cast_iron", m)
    for z in (-.046, .046): h.box((-.061, -.023, z - .007), (.061, .023, z + .007), "hammer_iron", grain=0)
    h.pole([(0, -.0195, .006), (0, -.0235, .006)], [.013, .013], "hammer_iron", 10); h.pole([(0, -.022, .006), (0, -.0243, .006)], [.0055, .0055], "charcoal", 8); h.box((-.0025, -.0243, -.010), (.0025, -.0225, .006), "charcoal", grain=0)

def cage_key(h):
    """An iron key as long as a hand, on a loop of rope. It lies on the ground."""
    m = 8; h.pole([(-.055, 0, .007), (.06, 0, .007)], [.005, .005], "hammer_iron", m); ring = [V((-.075 + .02 * math.cos(2 * math.pi * k / 12), .02 * math.sin(2 * math.pi * k / 12), .007)) for k in range(13)]; h.pole(ring, [.004] * 13, "hammer_iron", 6)
    for x in (.040, .056): h.box((x - .004, 0, .003), (x + .004, .026, .011), "hammer_iron", grain=0)
    loop = [V((-.125 + .04 * math.cos(2 * math.pi * k / 14), .008 + .026 * math.sin(2 * math.pi * k / 14), .006)) for k in range(15)]; h.pole(loop, [.0035] * 15, "rope", 5)

def mugwort(h):
    """A bush of mugwort, knee-high and a little more: grey-green leaves cut into fingers, pale tips."""
    stems = 9 if h.near else 6 if h.version == 1 else 4
    for i in range(stems):
        t = i * 2.4; lean = V((math.cos(t), math.sin(t), 0)) * h.rng.uniform(.10, .30); tall = h.rng.uniform(.82, 1.16); foot = lean * .28; at = lambda k: foot + lean * k * k + V((0, 0, tall * k - .04 * (1 - k)))
        h.pole([at(0), at(.5), at(1)], [.007, .005, .003], "mugwort", 5 if h.near else 3, False); rows = 9 if h.near else 6 if h.version == 1 else 4
        for r in range(rows):
            k = .16 + .74 * r / (rows - 1); long = .235 * (1.15 - .75 * k) * h.rng.uniform(.85, 1.15) * (1 if h.near else 1.35)
            for side in range(2):
                a = t + r * 1.9 + side * math.pi + h.rng.uniform(-.3, .3); d = V((math.cos(a), math.sin(a), 0)); w = V((-d.y, d.x, 0)); o = at(k)
                fingers = ((0, 1, .2), (.75, .72, .16), (-.75, .72, .16)) if h.version < 2 else ((0, 1, .5),)
                for turn, part, fat in fingers:
                    f = (d * math.cos(turn) + w * math.sin(turn)); g = V((-f.y, f.x, 0)); far = long * part; mid, tip = o + d * long * .18 + f * far * .5 + V((0, 0, far * .32)), o + d * long * .18 + f * far + V((0, 0, far * .16)); up = V((0, 0, 1)) - f * .3
                    h.face([o + d * long * .10, mid - g * far * fat, tip, mid + g * far * fat], [up] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)], "mugwort", [.1] * 4)
        top = at(1); h.pole([at(.9), top, top + V((0, 0, .10)) + lean * .1], [.013, .017, .003], "mugwort_tip", 5 if h.near else 3)

def trade_goods(h):
    """What a trader carries: bales and chests stacked against the weather, half under a cloth, a basket, sacks, a barrel. The open side looks to -y."""
    h.box((-1.30, -.52, .0), (1.05, .62, .07), "boards", grain=0)
    for i in range(3): bale(h, -.88 + i * .46, .20, .07, 0, .21, .80)
    for i in range(2): bale(h, -.65 + i * .46, .20, .45, 0, .21, .80)
    for x0, y0, x1, y1, z0, z1 in ((.42, -.16, 1.02, .44, .07, .55), (.47, -.12, .97, .40, .56, .92)):
        h.box((x0, y0, z0), (x1, y1, z1), "dark_boards", grain=2)
        for x in (x0 + .05, x1 - .05): h.box((x - .022, y0 - .008, z0 + .02), (x + .022, y1 + .008, z1 + .008), "cast_iron", grain=0)
        h.pole([((x0 + x1) / 2 - .07, y0 - .012, z0 + .26), ((x0 + x1) / 2 - .05, y0 - .035, z0 + .20), ((x0 + x1) / 2 + .05, y0 - .035, z0 + .20), ((x0 + x1) / 2 + .07, y0 - .012, z0 + .26)], [.007] * 4, "cast_iron", 5)
    # The cloth lies over the bales and hangs down behind and at the end.
    n, m = (14, 12) if h.near else (6, 5)
    line = [(-.37, .60), (-.31, .77), (-.15, .885), (.20, .905), (.52, .87), (.66, .70), (.72, .40), (.76, .10)]
    def over(i, k):
        t = max(0, min(k / m, 1)) * (len(line) - 1); a = min(int(t), len(line) - 2); y, z = V((0, *line[a])).lerp(V((0, *line[a + 1])), t - a)[1:]; x = -1.24 + 1.52 * i / n; end = max(0, (-.98 - x) / .26)
        return V((x + .03 * math.sin(k * 1.9), y + .018 * math.sin(i * 2.1 + k), z - .33 * end ** 1.5 + .018 * math.sin(i * 1.7) * math.sin(k * 1.3)))
    cloth_over(h, over, n, m, lambda v: (v.x * 1.4, (v.y + v.z) * 1.4))
    if h.version < 2:
        for x in (-.95, -.12): h.pole([over((x + 1.24) / 1.52 * n // 1, k) + V((0, 0, .012)) for k in range(m + 1)], [.009] * (m + 1), "rope", 5)
        sack(h, -1.58, -.22, 0, .25, .50); sack(h, -1.50, .30, 0, .23, .44); basket(h, -.15, -.85, 0, .24, "persimmon"); basket(h, .44, -.74, 0, .21, "radish")
        for i, x in enumerate((.60, .78, .93)): h.turned((x, .12, .92), [(.035, 0), (.065, .06), (.06, .13), (.03, .17), (.037, .19), (0, .18)], "glaze" if i % 2 == 0 else "clay", 10)
    barrel(h, 1.42, .16, 0, .27, .62)
    h.stop((-1.85, -.50, 0), (1.70, .75, 1.1))

def cloth_over(h, at, n, m, uv, up=V((0, 0, 1))):
    """A cloth given by at(i, k), round at every corner of its net."""
    def normal(i, k):
        v = (at(i + .5, k) - at(i - .5, k)).cross(at(i, k + .5) - at(i, k - .5)).normalized(); return v if v.dot(up) > -.2 else -v
    for i in range(n):
        for k in range(m): c = [(i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1)]; q = [at(*p) for p in c]; h.face(q, [normal(*p) for p in c], [uv(v) for v in q], "canvas", [0] * 4)

def camp_fire(h):
    """A fire of a few days: stones, ash, logs, a kettle on three poles, and a log to sit on."""
    n = 11 if h.near else 7
    for i in range(n): t = 2 * math.pi * i / n; r = h.rng.uniform(.09, .13); h.turned((math.cos(t) * .46, math.sin(t) * .46, 0), [(r * .9, -.05), (r, .02), (r * .8, .09), (r * .4, .125), (0, .13)], "footing", 7 if h.near else 5)
    h.turned((0, 0, .0), [(.40, -.02), (.36, .025), (.15, .05), (0, .055)], "ash", 14); h.turned((0, 0, .02), [(.17, 0), (.13, .035), (.06, .06), (0, .065)], "ember", 9)
    for i in range(5): t = i * 1.26 + .3; h.pole([(math.cos(t) * .38, math.sin(t) * .38, .05), (math.cos(t) * .05, math.sin(t) * .05, .15)], [.042, .036], "charcoal" if i % 2 else "log", 7)
    for i in range(3): t = i * 2.094 + .5; h.pole([(math.cos(t) * .66, math.sin(t) * .66, -.03), (-math.cos(t) * .05, -math.sin(t) * .05, 1.34)], [.022, .017], "old_bamboo", 6)
    h.pole([(0, 0, 1.24), (0, 0, .66)], [.005, .005], "cast_iron", 4); h.turned((0, 0, .36), [(.05, 0), (.13, .03), (.155, .10), (.13, .18), (.08, .205), (.02, .225), (0, .25)], "cast_iron", 14 if h.near else 8)
    h.pole([(-.12, 0, .52), (-.09, 0, .64), (0, 0, .68), (.09, 0, .64), (.12, 0, .52)], [.006] * 5, "cast_iron", 5)
    h.pole([(-.75, -1.25, .15), (.0, -1.32, .16), (.72, -1.22, .15)], [.16, .165, .15], "log", 10 if h.near else 6)
    h.stop((-.5, -.5, 0), (.5, .5, 1.2)); h.stop((-.75, -1.45, 0), (.72, -1.1, .5))

def camp_bed(h):
    """Where he sleeps: a slanting cloth between two poles, straw and a mat under it. The open side looks to -y."""
    for x in (-1.15, 1.15): h.pole([(x, -.62, -.1), (x, -.55, 1.42)], [.026, .022], "old_bamboo", 7); h.pole([(x, -.55, 1.38), (x * 1.02, -1.25, -.03)], [.006, .006], "rope", 4)
    h.pole([(-1.35, -.55, 1.38), (1.35, -.55, 1.38)], [.022, .02], "old_bamboo", 7); n, m = (12, 9) if h.near else (5, 4)
    at = lambda i, k: V((-1.28 + 2.56 * i / n, -.60 + 1.72 * k / m, 1.41 * (1 - k / m) - .16 * math.sin(math.pi * k / m) * (.6 + .4 * math.sin(math.pi * i / n)) + .02 * math.sin(i * 1.9 + k)))
    cloth_over(h, at, n, m, lambda v: (v.x * 1.4, v.y * 1.4))
    h.box((-.98, -.42, -.03), (.98, .42, .09), "straw", grain=0); h.pole([(.72, -.30, .15), (.72, .30, .15)], [.09, .09], "noren", 9)
    h.stop((-1.0, .1, 0), (1.0, 1.0, .8))

def grave(h):
    """Where the village has buried a stranger: fresh earth heaped up, field stones round it, a post without a name, a bowl. The head is at y+."""
    n, m = (18, 12) if h.near else (8, 6)
    def at(i, k):
        y = -1.12 + 2.24 * i / n; x = -.58 + 1.16 * k / m; r = min(1, math.hypot(x / .58, y / 1.12)); p = V((x, y, 0)); return V((x, y, -.07 + .40 * math.sqrt(max(0, 1 - r * r)) + uneven(p * 2.3, .10) * (1 - r * .6)))
    for i in range(n):
        for k in range(m):
            c = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]; q = [at(*p) for p in c]
            if max(p.z for p in q) < -.045: continue
            def up(i, k): v = (at(i, k + .5) - at(i, k - .5)).cross(at(i + .5, k) - at(i - .5, k)); return v if v.z > 0 else -v
            order = q if (q[1] - q[0]).cross(q[2] - q[0]).z > 0 else q[::-1]; h.face(order, [up(*p) for p in (c if order is q else c[::-1])], [(p.x / 1.1, p.y / 1.1) for p in order], "earth_floor")
    for i in range(15):
        t = 2 * math.pi * (i + h.rng.uniform(-.15, .15)) / 15; r = h.rng.uniform(.075, .125); h.turned((math.cos(t) * .60, math.sin(t) * 1.13, 0), [(r * .9, -.06), (r, .01), (r * .8, r * .65), (r * .4, r * .95), (0, r)], "footing", 8 if h.near else 5)
    h.beam((.012, 1.30, -.2), (-.03, 1.32, 1.02), .115, .105, up=V((0, 1, 0))); h.pole([(-.03, 1.32, 1.02), (-.032, 1.32, 1.07)], [.055, .01], "timber", 4)
    h.box((-.17, -1.52, -.03), (.17, -1.28, .05), "footing", grain=0); h.turned((0, -1.40, .05), [(.028, 0), (.032, .008), (.058, .035), (.062, .072), (.056, .072), (.048, .032), (0, .018)], "bowl_glaze", 14 if h.near else 7)
    h.stop((-.09, 1.24, 0), (.09, 1.40, 1.0))

def hitch(h):
    """A rail between two posts, and hay before it."""
    for x in (-.85, .85): h.pole([(x, 0, -.2), (x, 0, 1.08)], [.05, .042], "timber", 8)
    h.pole([(-1.05, 0, .95), (1.05, .01, .97)], [.036, .034], "old_bamboo", 8)
    for i in range(16 if h.near else 7): t = h.rng.uniform(0, 6.3); r = h.rng.uniform(.05, .28); straw_sheaf(h, (math.cos(t) * r, .34 + math.sin(t) * r * .7, .0), (math.cos(t) * (r + .26), .34 + math.sin(t) * (r + .2), h.rng.uniform(.06, .24)), .055)
    h.stop((-1.05, -.08, 0), (1.05, .08, 1.1))

def school_gate(h):
    """The gate of the sword school: two heavy posts, a roof of tiles, and stones under it. The leaves are apart (school_leaf). It is passed along y."""
    g = Gable(-2.55, 2.55, .95, 3.05, .52, .42, .16)
    for s in (-1, 1):
        h.beam((s * 1.62, 0, -.1), (s * 1.62, 0, 3.05), .34, .34); h.beam((s * 1.62, .85, -.1), (s * 1.62, .85, 2.55), .20, .20); h.beam((s * 1.62, -.1, 2.15), (s * 1.62, .95, 2.15), .10, .18)
        h.box((s * 1.62 - .30, -.30, -.12), (s * 1.62 + .30, .30, .10), "footing", grain=0); h.stop((s * 1.62 - .20, -.2, 0), (s * 1.62 + .20, .95, 3.2))
    h.beam((-2.35, 0, 2.82), (2.35, 0, 2.82), .26, .36)
    for x in (-1.62, 0, 1.62): h.beam((x, -.95, 3.05), (x, .95, 3.05), .16, .20); h.beam((x, 0, 3.0), (x, 0, 3.42), .14, .14)
    gable_roof(h, g, "roof_tiles"); h.box((-1.45, -.12, -.10), (1.45, .12, .05), "timber", grain=0)

def school_leaf(h):
    """One leaf of the gate, hung at x = 0, shut along +x. The bars on its back look to +y: the inside."""
    wide, top = 1.44, 2.58; n = 6
    for i in range(n): h.box((wide * i / n + .004, -.035, .07), (wide * (i + 1) / n - .004, .025, top), "dark_boards", grain=2)
    for z in (.34, 1.22, 2.30): h.box((.0, .025, z - .075), (wide, .10, z + .075), "timber", grain=0)
    for z in (.34, 2.30): h.box((-.02, -.045, z - .05), (.62, -.033, z + .05), "cast_iron", grain=0); [h.turned((x, -.045, z), [(0, -.02), (.02, 0), (0, .02)], "cast_iron", 6) for x in (.12, .34, .54) if h.near]
    for z in (1.10, 1.46): h.box((wide - .42, .10, z - .04), (wide - .30, .20, z + .04), "cast_iron", grain=0)

def gate_bar(h): h.beam((-.95, 0, 0), (.95, 0, 0), .10, .13, soft=0)

def school_wall(h):
    """Three metres of the wall round the school: clay on a foot of stones, white above, tiles on top."""
    h.box((-1.5, -.20, -.4), (1.5, .20, .42), "footing", grain=0); h.box((-1.5, -.14, .42), (1.5, .14, 1.95), "lime", grain=0)
    if h.near: [h.box((-1.5, -.147, z - .02), (1.5, .147, z + .02), "timber", grain=0) for z in (.62, 1.80)]
    gable_roof(h, Gable(-1.5, 1.5, .14, 1.98, .55, .26, .07), "roof_tiles"); h.stop((-1.5, -.2, 0), (1.5, .2, 2.4))

THINGS = {
    "CageLock": (cage_lock, False, (-.4, -.9, .45)), "TradeGoods": (trade_goods, False, (-2.2, -3.6, 1.8)), "CampFire": (camp_fire, False, (-1.6, -2.9, 1.6)), "CampBed": (camp_bed, False, (-2.4, -3.4, 1.5)), "Grave": (grave, False, (-1.9, -3.2, 1.6)), "Hitch": (hitch, False, (-1.8, 2.8, 1.4)),
    "SchoolGate": (school_gate, False, (-4, -7.5, 1.7)), "SchoolLeaf": (school_leaf, False, (-1.5, 3.6, 1.6)), "GateBar": (gate_bar, False, (-.9, -1.6, .5)), "SchoolWall": (school_wall, False, (-3, -4.5, 1.7)),
    "Cottage0": (lambda h: cottage(h, 4, True, (9, 4, 2)), True, (-5, -12, 1.7)), "Cottage1": (lambda h: cottage(h, 5, False, (2, 8, 6)), True, (6, -12, 1.7)), "Shop": (shop, False, (-4.5, -9.5, 1.7)), "Smithy": (smithy, False, (-4.5, -9.5, 1.7)), "Storehouse": (storehouse, False, (6, -9, 1.7)), "Barn": (barn, False, (-4, -9, 1.7)),
    "PracticeHouse": (practice_house, False, (-3.5, -8, 1.8)), "StrawMan": (straw_man, False, (-1.2, -2.6, 1.5)), "Bokken": (bokken, False, (-.9, -.9, .5)),
    "WinderCrank": (winder_crank, False, (-.9, -1.1, .6)), "WinderShaft": (winder_shaft, False, (-1.6, -2.4, 1.2)), "WinderTable": (winder_table, False, (-.6, -.9, .7)), "WinderWeight": (winder_weight, False, (-.7, -1.0, .1)), "WinderRope": (winder_rope, False, (-.7, -1.0, .1)),
    "Well": (well, False, (-3, -4.5, 1.7)), "VillageGate": (gate, False, (-3.5, -7, 1.7)), "BrushFence": (brush_fence, False, (-1.5, -3, 1.5)), "StrawRack": (rack, False, (-2.5, -4.5, 1.6)), "Cart": (cart, False, (-3, -3.5, 1.7)), "Crops": (crops, False, (-1.5, -3, 1.5)),
    "Stall": (stall, False, (-1.5, -3, 1.5)), "Bench": (bench, False, (-1.6, -2.6, 1.3)), "TeaBowl": (tea_bowl, False, (-.2, -.3, .2)), "Hammer": (hammer, False, (-.5, -.5, .3)),
    "Token": (token, False, (-.06, -.08, .1)), "RedCloth": (red_cloth, False, (-1.5, -3, 1.5)), "WrappedStick": (wrapped_stick, False, (-.4, -.7, .5)),
    "CageCart": (cage_cart, False, (-2.2, -3.4, 1.9)), "CageDoor": (cage_door, False, (-.6, -2.2, 1.2)), "CageKey": (cage_key, False, (-.1, -.25, .2)), "Mugwort": (mugwort, False, (-.7, -1.5, 1.2)),
}
if __name__ == "__main__":
    for name in M.ARGS[2:] or THINGS:
        build, thatched, eye = THINGS[name]; publish(name, build, thatched=thatched)
        if M.ARGS[1] != "-": picture(f"{M.ARGS[1]}/v_{name}.png", eye, (0, 0, 2.2 if name in ("Cottage0", "Cottage1", "Shop", "Smithy", "Storehouse", "Barn", "PracticeHouse", "VillageGate", "SchoolGate") else .35 if name in ("CageLock", "TradeGoods", "CampFire", "CampBed", "Hitch", "GateBar") else .0 if name == "Bokken" else .9))
