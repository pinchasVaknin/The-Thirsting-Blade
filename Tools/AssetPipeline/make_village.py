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

def gable_roof(h, g, mat, sides=(-1, 1), stones=False, old=0):
    su, sv = M.TILE[mat]; near = h.near; nx = max(2, round((g.x1 - g.x0) / .55)) if near else 1; nt = 6 if near else 1; long = math.hypot(g.reach, g.ridge - g.eave); wild = {"shingles": .05, "thatch_slope": .09}.get(mat, 0) if near else 0
    for s in sides:
        up = V((0, s * g.pitch, 1)).normalized()
        def p(i, k): q = g.at(g.x0 + (g.x1 - g.x0) * i / nx, s, k / nt); return q + up * (uneven(q, wild) if wild else 0)
        for i in range(nx):
            for k in range(nt):
                q = [p(i, k), p(i + 1, k), p(i + 1, k + 1), p(i, k + 1)]; uv = [((g.x0 + (g.x1 - g.x0) * a / nx) / su, long * b / nt / sv) for a, b in ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))]
                damp = [min(1, max(0, .10 + old + M.noise.noise(v * .9 + h.weather) * .9 + (.22 if s > 0 else 0))) * (.45 if mat == "roof_tiles" else 1) for v in q]; h.face(q, [up] * 4, uv, mat, damp)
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

def wheel(h, at, axle, r=.52):
    """A wheel with six spokes round its axle."""
    c, d = V(at), V(axle).normalized(); a = d.orthogonal().normalized(); b = d.cross(a); n = 18 if h.near else 9; on = lambda t, q: c + (a * math.cos(t) + b * math.sin(t)) * q
    for k in range(n): h.beam(on(2 * math.pi * k / n, r), on(2 * math.pi * (k + 1) / n, r), .06, .09, up=d, soft=0)
    for k in range(3): h.beam(on(math.pi * k / 3, r - .03), on(math.pi * k / 3 + math.pi, r - .03), .035, .05, up=d, soft=0)
    h.pole([c - d * .09, c + d * .09], [.09, .09], "timber", 10 if h.near else 6)

def capsized_cart(h):
    """A rice cart turned over, its wheels to the sky. It turns about its far edge, which lies along x at 0; the near edge is at y 1.42 and can be lifted there (CartTrap.cs).
    Below the bed is a hollow, .42 high, big enough for two men who lie down."""
    L, W = 1.32, 1.42
    for y in (.02, W - .02):
        for k in range(2): h.beam((-L, y, .105 + .21 * k), (L, y, .105 + .21 * k), .035, .195, mat="boards", soft=0)
        for x in (-1.22, 0, 1.22): h.beam((x, y + (.035 if y > 1 else -.035), .01), (x, y + (.035 if y > 1 else -.035), .52), .06, .045, up=V((1, 0, 0)))
    for x in (-L, L):
        for k in range(2): h.beam((x, .02, .105 + .21 * k), (x, W - .02, .105 + .21 * k), .035, .195, mat="boards", soft=0)
    for i in range(7): y = .10 + i * .2035; h.beam((-L - .03, y, .435), (L + .03, y, .435), .195, .03, mat="boards", soft=0)
    # The shafts go on under the bed; one of them has been broken off for a long time.
    for y, far in ((.36, -3.05), (1.06, -2.05)): h.beam((far, y, .50), (1.25, y, .50), .08, .10)
    if h.near:
        for i in range(5): a = V((-2.05, 1.03 + .015 * i, .47 + .014 * i)); h.beam(a, a + V((-.10 - .05 * (i % 3), .012 * (i - 2), .01)), .014, .02, soft=0)
    h.beam((-2.0, .36, .56), (-2.0, 1.06, .56), .05, .05)
    for x in (-.9, 1.0): h.beam((x, .04, .47), (x, W - .04, .47), .07, .05)
    h.pole([(.12, -.26, .64), (.12, W + .16, .64)], [.036, .036], "timber", 8); h.beam((.12, .30, .585), (.12, 1.12, .585), .10, .09)
    wheel(h, (.12, -.17, .64), (0, 1, 0))
    # A mat that lay over the load hangs down over a part of the opening.
    m, n = (9, 4) if h.near else (3, 1); at = lambda i, k: V((-.10 - 1.08 * i / m, W + .035 + .02 * math.sin(i * 1.9) + .035 * k / n, .30 - (.56 + .045 * math.sin(i * 2.6) + .02 * math.sin(i * 5.1)) * k / n))
    for i in range(m):
        for k in range(n):
            q = [at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)]
            for way in (1, -1): h.face([p + V((0, .003 * way, 0)) for p in q], [(0, way, .1)] * 4, [(p.x, p.z) for p in q], "straw")
    h.stop((-L, 0, 0), (L, W, .48)); h.stop((-.40, -.24, .1), (.64, -.08, 1.12)); h.stop((-2.1, .30, .4), (-L, 1.12, .58))

def spilled_load(h):
    """What fell from that cart, for the same place: bales, one of them burst, and it is only straw; the wheel that came off, and its pin, which somebody has laid on a stone."""
    for x, y, r, turned, long in ((-2.25, -.35, .21, 0, .72), (-1.95, .62, .20, 1, .70), (-2.62, .30, .21, 1, .72), (2.35, -.40, .21, 0, .72), (1.80, -1.02, .20, 0, .70), (-.9, -.85, .21, 0, .72)): bale(h, x, y, -.03, turned, r, long)
    bale(h, -2.15, .02, .36, 0, .19, .66)
    wheel(h, (-2.40, 1.95, .10), (0, .14, 1))
    h.turned((-1.42, 2.02, -.03), [(.13, 0), (.15, .05), (.11, .10), (0, .115)], "footing", 9 if h.near else 6); h.pole([(-1.49, 2.00, .098), (-1.34, 2.045, .100)], [.013, .010], "hammer_iron", 7); h.turned((-1.49, 2.00, .085), [(.022, 0), (.024, .012), (.020, .028), (0, .03)], "hammer_iron", 8)
    for i in range(70 if h.near else 14 if h.version == 1 else 0):
        t, q = h.rng.uniform(0, 6.28), h.rng.random() ** .6; x, y = 1.32 + math.cos(t) * q * .62, -.55 + math.sin(t) * q * .55; w = h.rng.uniform(0, 3.14); d = V((math.cos(w), math.sin(w), h.rng.uniform(-.1, .25))) * h.rng.uniform(.08, .17); z = .015 + .10 * (1 - q) * h.rng.random()
        side = V((-d.y, d.x, 0)).normalized() * .006; a = V((x, y, z)); h.face([a - side, a + side, a + d + side, a + d - side], [(0, 0, 1)] * 4, [(0, 0), (.02, 0), (.02, .3), (0, .3)], "straw")
    h.stop((-2.9, -.6, 0), (-1.75, .98, .52)); h.stop((1.42, -1.26, 0), (2.75, -.18, .46)); h.stop((-1.3, -1.06, 0), (-.5, -.64, .42))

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

def bridge(h):
    """Over a stream, ten metres from bank to bank, low and slightly arched, wide enough for a cart. The way over it goes along y; 0 is the height of the road."""
    top = lambda y: .06 + .34 * (1 - (y / 5) ** 2); n = 34 if h.near else 12
    for s in (-1, 1):
        for x in (.95, .32): 
            for k in range(6): a, b = -5 + 10 * k / 6, -5 + 10 * (k + 1) / 6; h.beam((s * x, a, top(a) - .19), (s * x, b, top(b) - .19), .20, .24)
        for k in range(5): a, b = -4.6 + 9.2 * k / 5, -4.6 + 9.2 * (k + 1) / 5; h.beam((s * 1.36, a, top(a) + .74), (s * 1.36, b, top(b) + .74), .10, .09); h.version < 2 and h.beam((s * 1.36, a, top(a) + .38), (s * 1.36, b, top(b) + .38), .06, .07)
        for k in range(6): y = -4.6 + 9.2 * k / 5; h.beam((s * 1.36, y, top(y) - .25), (s * 1.36, y, top(y) + .86), .13, up=V((0, 1, 0)))
        for y in (-2.0, 2.0): h.pole([(s * .9, y, -2.2), (s * .9, y, top(y) - .3)], [.13, .12], "log", 9 if h.near else 6)
    for y in (-2.0, 2.0): h.beam((-1.45, y, top(y) - .38), (1.45, y, top(y) - .38), .20, .20)
    for k in range(n): y = -5 + 10 * (k + .5) / n; z = top(y) + h.rng.uniform(-.008, .008); h.box((-1.45 + h.rng.uniform(-.03, .03), y - 5 / n + .008, z - .06), (1.45 + h.rng.uniform(-.03, .03), y + 5 / n - .008, z), "boards", grain=0)
    for k in range(10): a = -5 + k; z = max(top(a), top(a + 1)) - .01; h.stop((-1.5, a, z - .3), (1.5, a + 1, z))
    for s in (-1, 1): h.stop((s * 1.36 - .07, -4.65, 0), (s * 1.36 + .07, 4.65, 1.15))

def hokora(h):
    """A shrine as high as a man, for whoever goes by: a wooden box with doors on a pedestal of field stones, under a roof of shingles. It looks to -y."""
    h.weather = V((7, 2, 5))
    for z, w, d in ((0, .72, .66), (.22, .58, .52)): h.box((-w, -d, z - (.15 if z == 0 else 0)), (w, d, z + .22), "footing", grain=0)
    for x in (-.36, .36):
        for y in (-.30, .30): h.beam((x, y, .44), (x, y, 1.42), .075, up=V((0, 1, 0)))
    h.box((-.42, -.36, .50), (.42, .36, .56), "boards", grain=0); h.box((-.34, -.27, .56), (.34, .28, 1.36), "boards", grain=2)
    if h.version < 2:
        for x in (-.165, .165): h.box((x - .155, -.295, .62), (x + .155, -.268, 1.28), "dark_boards", grain=2); h.box((x - .10, -.302, .92), (x + .10, -.292, 1.20), "washi", grain=2)
        h.pole([(-.40, -.40, 1.36), (-.15, -.41, 1.30), (.15, -.41, 1.30), (.40, -.40, 1.36)], [.02, .034, .034, .02], "straw", 7)
        for x in (-.2, 0, .2): h.box((x - .035, -.415, 1.10), (x + .035, -.411, 1.29), "washi", grain=2)
        h.turned((-.2, -.46, .44), [(.028, 0), (.032, .008), (.058, .035), (.062, .072), (.056, .072), (0, .018)], "bowl_glaze", 10)
    for s in (-1, 1): h.beam((-.68, s * .33, 1.555), (.68, s * .33, 1.555), .84, .07, mat="shingles", up=V((0, s * .47, 1)), soft=.05)
    h.beam((-.72, 0, 1.75), (.72, 0, 1.75), .13, .11)
    h.stop((-.72, -.66, 0), (.72, .66, 1.8))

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

# ---------------------------------------------------------------- alone in the cedar forest
PELT = [(.03, 1.0), (.13, .93), (.16, .74), (.30, .80), (.56, .92), (.60, .80), (.40, .56), (.36, .10), (.42, -.38), (.62, -.70), (.54, -.80), (.28, -.66), (.10, -.72), (.05, -1.0), (.015, -1.18)]  # half of it, from the neck to the tail

def pelt(h, at, right, up, mat="fur", sag=0.0):
    """The skin of an animal, spread flat: right and up are half its size and the way it lies."""
    at, right, up = V(at), V(right), V(up); n = right.cross(up).normalized(); p = lambda x, y: at + right * x + up * y + n * (sag * (1 - abs(y)) * (1 - min(1, abs(x) * 1.6)))
    line = []
    for i in range(len(PELT) - 1):  # round, as skin is
        a, b, c, d = (V((*PELT[max(0, min(len(PELT) - 1, i + k))], 0)) for k in (-1, 0, 1, 2)); line += [.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for t in ((0, .25, .5, .75) if h.near else (0,))]
    for (x0, y0, _), (x1, y1, _) in zip(line, line[1:] + [V((*PELT[-1], 0))]):
        for s in (-1, 1):
            q = [p(0, y0), p(s * x0, y0), p(s * x1, y1), p(0, y1)]
            for way in (1, -1): h.face([v + n * way * .004 for v in q], [n * way] * 4, [((v - at).dot(right) / right.length * .9, (v - at).dot(up) / up.length * .9) for v in q], mat)

def field_hearth(h, x, y, burns):
    """A fire on the earth between field stones."""
    for i in range(9): t = 2 * math.pi * i / 9; r = h.rng.uniform(.08, .12); h.turned((x + math.cos(t) * .42, y + math.sin(t) * .42, .05), [(r * .9, -.03), (r, .03), (r * .8, .09), (0, .125)], "footing", 7 if h.near else 5)
    h.turned((x, y, .05), [(.37, 0), (.33, .03), (.12, .05), (0, .055)], "ash", 12)
    for i in range(4): t = i * 1.6 + .3; h.pole([(x + math.cos(t) * .33, y + math.sin(t) * .33, .10), (x + math.cos(t) * .04, y + math.sin(t) * .04, .17)], [.036, .03], "charcoal", 6)
    if burns: h.turned((x, y, .09), [(.14, 0), (.10, .03), (0, .055)], "ember", 8); h.fires.append((V((x, y, .30)), burns))
    h.stop((x - .5, y - .5, 0), (x + .5, y + .5, .5))

def hut(h, thatched, burns, nx=3, ny=2):
    """One room under one roof, three ken by two or larger: earth to walk on, a floor of boards to sleep on at the right. The way in is the second bay of the front."""
    L, R, F, B = lay(nx, ny); X, Y = M.XS, M.YS; top = 2.78
    g = Gable(L - .6, R + .6, B, top + .45, .88, .70, .28) if thatched else Gable(L - .5, R + .5, B, top + .34, .56, .80, .08)
    skeleton(h, g, top); gable_wall(h, g, top, "clay" if thatched else "dark_boards"); gable_roof(h, g, "thatch_slope" if thatched else "shingles", stones=not thatched)
    wall = (lambda *a, window=None: clay_wall(h, *a, window, top=top)) if thatched else (lambda *a, window=None: board_wall(h, *a, .1, top, window=window))
    wall(0, F, X[0], -1, window=(.45, 1.37, 1.25, 1.95)); [wall(0, F, X[i], -1, window=(.45, 1.37, 1.25, 1.95) if i == 3 else None) for i in range(2, nx)]
    for i in range(nx): wall(0, B, X[i], 1)
    for j in range(ny): wall(1, L, Y[j], -1); wall(1, R, Y[j], 1, window=(.45, 1.37, 1.30, 1.95) if j == 0 else None)
    s = Side(h, 0, F, X[1], -1); s.slab(0, KEN, LINTEL + .08, top, "clay" if thatched else "dark_boards", skip="z"); s.rail(LINTEL + .05, .13, .13); h.stop((X[1], F - .05, LINTEL), (X[2], F + .05, top))
    sill(h, ((L - .1, B - .1), (R + .1, B + .1)), ((L - .1, F - .1), (L + .1, B)), ((R - .1, F - .1), (R + .1, B)), ((X[2], F - .1), (R, F + .1)), ((L, F - .1), (X[1], F + .1)))
    h.box((L, F - .1, -.1), (R, B, .05), "earth_floor", skip="z", solid=True)
    h.box((X[2] + .1, F, FLOOR - .04), (R, B, FLOOR), "boards", grain=0, skip="z"); h.box((X[2] + .08, F, .05), (X[2] + .11, B, FLOOR), "boards", grain=1); h.beam((X[2] + .10, F + .08, FLOOR - .05), (X[2] + .10, B - .08, FLOOR - .05), .12, .11); h.stop((X[2] + .05, F, 0), (R, B, FLOOR))
    stone(h, (X[1] + .45, F - .62, 0), (X[2] - .45, F - .20, .09)); field_hearth(h, X[1] + .55, .35, burns)
    return L, R, F, B, X

def burner_hut(h):
    """Where the charcoal burner lives: clay walls gone dark, thatch, everything he owns in one room."""
    h.weather = V((5, 1, 8)); L, R, F, B, X = hut(h, True, .8)
    if h.version == 2: return
    for i in range(4): sack(h, L + .42 + (i % 2) * .56, B - .45 - (i // 2) * .52, .05, .24, .62, "charcoal")
    h.stop((L + .1, B - 1.3, 0), (L + 1.35, B - .1, .7)); M.futon(h, (X[2] + R) / 2 + .1, .55, (0, -1))
    if h.near:
        for i in range(3): straw_sheaf(h, (X[2] + .4 + i * .3, B - .22, 2.45), (X[2] + .4 + i * .3, B - .20, 1.75), .08)
        bucket(h, (L + .45, F + .5, .05), .19, .30); basket(h, X[2] + .55, F + .42, FLOOR, .23, "radish"); h.turned((X[2] + 1.15, F + .38, FLOOR), [(.04, 0), (.05, .01), (.08, .08), (.07, .08), (0, .02)], "clay", 12)
        h.pole([(L + .12, F + .9, .05), (L + .10, F + .75, 1.65)], [.017, .015], "timber", 6); h.box((L + .05, F + .60, 1.52), (L + .11, F + .86, 1.62), "cast_iron")  # an axe

def hunter_hut(h):
    """Of boards, roofed with shingles and stones. He is out: the fire is down, his second bow hangs on the wall."""
    h.weather = V((1, 9, 3)); L, R, F, B, X = hut(h, False, .45)
    if h.version == 2: return
    # Antlers over the door.
    for s in (-1, 1):
        o = V((s * .05, F - .12, LINTEL - .04)); tip = [o, o + V((s * .16, -.07, .06)), o + V((s * .30, -.13, .20)), o + V((s * .31, -.15, .42))]
        h.pole(tip, [.020, .018, .014, .005], "lime", 7)
        for k, d in ((1, (.02, -.12, .15)), (2, (.14, -.05, .10))): h.pole([tip[k], tip[k] + V((s * d[0], d[1], d[2]))], [.013, .003], "lime", 6)
    # The skins are the user's own models: LonelyPlaces.SetPelts hangs and lays them there.
    h.box((X[2] + .25, -.45, FLOOR), (R - .14, 1.42, FLOOR + .03), "straw", grain=1); h.pole([(X[2] + .55, 1.45, FLOOR + .10), (R - .35, 1.45, FLOOR + .10)], [.09, .09], "noren", 9)
    # The bow and its arrows, snares, a work bench.
    bow = [V((X[2] - .55 + (.12 * math.cos(t * 1.45) - .12), B - .09, 1.55 + t * .80)) for t in (-1, -.75, -.4, 0, .4, .75, 1)]; h.pole(bow, [.006, .012, .015, .017, .015, .012, .006], "bow_lacquer", 8); h.pole([bow[0], bow[-1]], [.0025, .0025], "bow_string", 4)
    h.box((L + .12, F + .35, .72), (L + .62, B - .3, .77), "timber", grain=1); h.stop((L + .1, F + .35, 0), (L + .65, B - .3, .85))
    for y in (F + .5, B - .45): h.box((L + .18, y - .04, .05), (L + .56, y + .04, .72), "timber", grain=2)
    if h.near:
        h.turned((L + .36, .3, .77), [(.05, 0), (.075, .02), (.085, .30), (.075, .30), (0, .05)], "quiver_hide", 12)
        for i in range(7): t = i * 2.4; h.pole([(L + .36 + math.cos(t) * .015 * i ** .5, .3 + math.sin(t) * .015 * i ** .5, .83), (L + .36 + math.cos(t) * .03 * i ** .5, .3 + math.sin(t) * .03 * i ** .5, 1.42)], [.004, .004], "arrow_reed", 5)
        h.box((L + .30, -.12, .77), (L + .33, .10, .785), "hammer_iron")
        for i in range(3): x = L + .75 + i * .22; h.pole([(x + math.cos(k * .7) * .09, B - .10, 1.62 + math.sin(k * .7) * .11) for k in range(10)], [.006] * 10, "rope", 5)

def forest_house(h, nx, ny, weather, kind):
    """A house of the village among the cedars: boards gone grey, shingles held down with stones, firewood under the eaves. kind: what those do who live in it."""
    h.weather = V(weather); L, R, F, B, X = hut(h, False, .6, nx, ny)
    if h.version == 2: return
    # Split wood stacked along the front, under the eaves, right of the way in.
    for row in range(6):
        for k in range(int((R - X[2] - .5) / .15) - row % 2):
            x = X[2] + .42 + (k + row % 2 * .5) * .15; r = .072 * h.rng.uniform(.8, 1.05); y = F - .36 + h.rng.uniform(-.03, .03); h.pole([(x, y - .18, .07 + row * .125), (x, y + .20, .07 + row * .125)], [r, r], "log", 6 if h.near else 4)
    h.stop((X[2] + .3, F - .62, 0), (R - .05, F - .08, .85)); m = (X[2] + R) / 2
    if kind == "hall":
        M.futon(h, R - .75, B - 1.35, (0, -1)); [M.cushion(h, x, y) for x, y in ((X[2] + .75, -.55), (X[2] + 1.65, .35), (X[2] + .75, 1.05))]; M.chest(h, R - 2.35)
        for i in range(3): bale(h, L + .5, B - .5 - i * .46, .05, r=.20)
        h.stop((L + .1, B - 1.7, 0), (L + .95, B - .1, .5))
    else: M.futon(h, m + .1, .55, (0, -1))
    if not h.near: return
    # Radishes and mushrooms on strings dry under the eaves.
    for i in range(7 if kind == "hall" else 4):
        x = L + .35 + i * .23; h.pole([(x, F - .30, 2.62), (x, F - .30, 1.95)], [.005, .005], "rope", 4)
        for k in range(5): h.turned((x, F - .30, 2.0 + k * .115), [(.012, -.02), (.05, 0), (.045, .03), (0, .045)], "mushroom", 7)
    bucket(h, (L + .45, F + .5, .05), .19, .30); basket(h, X[2] + .55, F + .42, FLOOR, .23, "mushroom" if kind != "saw" else "radish")
    if kind == "saw": [h.beam((L + .10 + i * .07, B - 1.6, .05), (L + .06 + i * .07, B - 1.55, 2.3), .22, .03, up=V((1, 0, 0))) for i in range(4)]
    else: barrel(h, L + .5, .1 if ny == 2 else -.4, .05)

def mushroom_logs(h):
    """Oak logs leaning on a rail in the shade, with mushrooms growing out of them. The open side looks to -y."""
    h.weather = V((2, 7, 7)); n = 11
    for x in (-1.7, 1.7): h.pole([(x, .02, -.1), (x, 0, .86)], [.045, .04], "log", 7)
    h.pole([(-1.85, 0, .84), (1.85, 0, .84)], [.04, .04], "log", 7)
    for s in (-1, 1):
        for i in range(n):
            x = -1.5 + 3.0 * i / (n - 1) + s * .06 + h.rng.uniform(-.03, .03); r = h.rng.uniform(.048, .068); a, b = V((x, s * .52, -.03)), V((x + h.rng.uniform(-.04, .04), -s * .07, 1.02 + h.rng.uniform(-.06, .08))); h.pole([a, b], [r, r * .9], "log", 8 if h.near else 5)
            if h.version == 2: continue
            for k in range(h.rng.randint(3, 6)):
                p = a.lerp(b, h.rng.uniform(.2, .92)); t = h.rng.uniform(-1.1, 1.1); q = p + V((math.sin(t) * r, s * math.cos(t) * r, 0)); w = h.rng.uniform(.028, .052); h.turned(q + V((math.sin(t) * w * .5, s * math.cos(t) * w * .5, 0)), [(w * .3, -.022), (w * .95, -.004), (w, .004), (w * .7, .018), (0, .026)], "mushroom", 8 if h.near else 5)
    h.stop((-1.85, -.55, 0), (1.85, .55, 1.05))

def saw_place(h):
    """A log raised on trestles, half sawn into boards, the big saw standing in the cut, boards stacked beside it with laths between. The sawyer stands at -y."""
    h.weather = V((6, 2, 4)); r = .27
    for x in (-1.25, 1.25):
        for s in (-1, 1): h.pole([(x, s * .55, -.08), (x, -s * .10, 1.02)], [.055, .05], "log", 8 if h.near else 5)
    h.pole([(-2.1, 0, 1.12), (2.1, 0, 1.12)], [r, r * .93], "log", 18 if h.near else 8)
    h.box((-2.12, -.012, 1.36), (.55, .012, 1.405), "burned")
    if h.version < 2:  # the saw: a broad blade, a grip at its end
        h.box((.42, -.006, .78), (.80, .006, 1.72), "plain_steel"); h.pole([(.60, 0, 1.70), (.60, -.02, 2.02)], [.018, .018], "timber", 8)
        for i in range(20 if h.near else 0): h.box((.395, -.005, .80 + i * .045), (.42, .005, .825 + i * .045), "plain_steel")
    for k in range(6):
        h.box((-1.7, 1.15, .10 + k * .085), (1.7, 1.15 + .82 - (k % 2) * .08, .145 + k * .085), "fresh_boards", grain=0)
        for x in (-1.3, 0, 1.3): h.box((x - .02, 1.15, .055 + k * .085), (x + .02, 1.95, .10 + k * .085), "timber", grain=1)
    h.stop((-1.75, 1.1, 0), (1.75, 2.0, .62)); h.stop((-2.1, -.55, 0), (2.1, .55, 1.4))
    if h.near:
        for i in range(60): t = h.rng.uniform(0, 6.28); q = h.rng.uniform(0, .8) ; h.box((.5 + math.cos(t) * q - .03, math.sin(t) * q * .7 - .012, -.005), (.5 + math.cos(t) * q + .03, math.sin(t) * q * .7 + .012, .012), "fresh_boards")

def shingle_block(h):
    """Where shingles are split: a billet on a stump, a heavy knife set on it to be struck with the mallet, bundles of what is done. He stands at -y, as at the anvil of the smithy."""
    h.weather = V((7, 7, 2)); h.pole([(0, 0, -.05), (0, 0, .30)], [.27, .25], "log", 14 if h.near else 7); h.pole([(.07, .02, .30), (.07, .02, .595)], [.125, .12], "log", 12 if h.near else 6); h.box((-.02, -.07, .592), (.16, .11, .598), "fresh_boards")
    h.stop((-.28, -.28, 0), (.28, .28, .62))
    if h.version < 2: h.box((-.13, -.006, .595), (.25, .006, .655), "plain_steel"); h.pole([(-.38, -.01, .63), (-.12, 0, .63)], [.017, .015], "timber", 8)
    for x, y, turn in ((-.95, .55, 0), (-.95, .55, 1), (-.95, .55, 2), (-1.25, -.05, 0), (-1.25, -.05, 1), (.95, .75, 0)):  # bundles, tied
        for k in range(5 if h.version < 2 else 1): z = turn * .15 + k * .026; h.box((x - .17, y - .07, z), (x + .17 - (k % 2) * .012, y + .07, z + (.020 if h.version < 2 else .13)), "fresh_boards", grain=0)
        if h.near: h.box((x - .012, y - .076, turn * .15), (x + .012, y + .076, turn * .15 + .132), "rope")
    h.stop((-1.45, -.2, 0), (-.72, .68, .47))
    if h.near:
        for i in range(46): t = h.rng.uniform(0, 6.28); q = h.rng.uniform(.3, 1.1); x, y = math.cos(t) * q, math.sin(t) * q * .8; h.box((x - .035, y - .008, -.004), (x + .035, y + .008, .008), "fresh_boards")

def mallet(h): h.pole([(0, .10, 0), (0, -.24, 0)], [.015, .017], "hammer_wood", 8); h.pole([(0, -.29, -.10), (0, -.29, .10)], [.052, .052], "hammer_wood", 14)

def wheel_sign(h):
    """A board on two posts at the end of the village, a wheel burned into it: whoever lives here has Raizo's word. It looks to -y."""
    h.weather = V((5, 8, 3))
    for x in (-.46, .46): h.pole([(x, 0, -.2), (x, 0, 2.12)], [.055, .05], "log", 9 if h.near else 5)
    h.box((-.56, -.035, 1.20), (.56, .0, 1.98), "boards", grain=0); h.beam((-.72, -.10, 2.10), (.72, -.10, 2.10), .26, .03, up=V((0, -.5, 1)).normalized()); h.beam((-.72, .10, 2.10), (.72, .10, 2.10), .26, .03, up=V((0, .5, 1)).normalized())
    n = 32 if h.near else 14; c = V((0, -.0365, 1.59)); at = lambda t, r: c + V((math.cos(t) * r, 0, math.sin(t) * r))
    def ring(r, w):
        for i in range(n): a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; h.face([at(a, r), at(a, r + w), at(b, r + w), at(b, r)], [(0, -1, 0)] * 4, [(0, 0)] * 4, "burned")
    ring(.27, .035); ring(.05, .04)
    for i in range(8): t = i * math.pi / 4; d = V((math.cos(t), 0, math.sin(t))); s = V((-d.z, 0, d.x)) * .012; h.face([c + d * .08 - s, c + d * .28 - s, c + d * .28 + s, c + d * .08 + s], [(0, -1, 0)] * 4, [(0, 0)] * 4, "burned")
    h.stop((-.55, -.08, 0), (.55, .08, 2.1))

def skin_frame(h):
    """The pelt of a bear laced into a frame of poles to dry, leaning on its props. Its good side looks to -y."""
    lean = lambda x, z: V((x, z * .22, z))
    for x in (-.88, .88): h.pole([lean(x, -.06), lean(x * .97, 2.02)], [.036, .030], "log", 7); h.pole([(x, 1.05, -.05), lean(x * .97, 1.75)], [.028, .024], "log", 6)
    for z in (.22, 1.90): h.pole([lean(-1.02, z), lean(1.02, z + .02)], [.032, .028], "log", 7)
    up = (lean(0, 1) - lean(0, 0)); at = lean(0, 1.09) + V((0, -.01, 0))  # the pelt itself: LonelyPlaces.SetPelts
    if h.version < 2:
        for x, y in PELT[3:12:2]:
            for s in (-1, 1): a = at + V((s * x * .80, 0, 0)) + up * .68 * y; h.pole([a, lean(s * .87, max(.25, min(1.88, a.z + .10 * (1 if y > 0 else -1))))], [.005, .005], "rope", 4)
    h.stop((-1.0, -.05, 0), (1.0, 1.05, 1.9))

def wood_pile(h):
    """Logs of one length between posts, cut for the kiln. The ends look to -y."""
    r = .075
    for row in range(8):
        for k in range(16 - row % 2):
            x = -1.17 + (k + row % 2 * .5) * .156; z = .07 + row * .132; q = r * h.rng.uniform(.82, 1.05); y = h.rng.uniform(-.04, .04)
            if h.version < 2: h.pole([(x, -.45 + y, z), (x, .45 + y, z)], [q, q], "log" if h.rng.random() < .8 else "timber", 7 if h.near else 4)
    if h.version == 2: h.box((-1.25, -.45, 0), (1.25, .45, 1.08), "log", grain=1)
    for x in (-1.32, 1.32):
        for y in (-.3, .3): h.pole([(x, y, -.1), (x * 1.01, y, 1.28)], [.035, .03], "log", 6)
    h.stop((-1.35, -.48, 0), (1.35, .48, 1.15))

def kiln(h):
    """Where wood turns to charcoal: a low dome of clay in a ring of stones, its mouth walled up but for a hole, a flue behind. The mouth looks to -y."""
    h.weather = V((3, 3, 9)); n = 28 if h.near else 12; line = [(1.62, -.1), (1.60, .35), (1.50, .72), (1.28, 1.04), (.95, 1.26), (.50, 1.38), (0, 1.42)]
    def p(i, k): r, z = line[i]; t = 2 * math.pi * k / n; q = V((math.cos(t) * r, math.sin(t) * r, z)); return q * (1 + uneven(q, .07) if h.near else 1)
    for i in range(len(line) - 1):
        for k in range(n):
            q = [p(i, k), p(i, k + 1), p(i + 1, k + 1), p(i + 1, k)][:4 if line[i + 1][0] else 3]; (r0, z0), (r1, z1) = line[i], line[i + 1]
            h.face(q, [V((v.x * .9, v.y * .9, .35 + v.z)) for v in q], [(math.atan2(v.y, v.x) * 1.0 if 0 < k < n - 1 else (k + (j in (1, 2))) / n * 6.28, v.z + (1.6 - math.hypot(v.x, v.y))) for j, v in enumerate(q)], "kiln_clay", [max(0, min(.5, M.noise.noise(v * 1.1 + h.weather) * .8)) for v in q])
    for i in range(22 if h.near else 10):
        t = 2 * math.pi * i / (22 if h.near else 10); r = h.rng.uniform(.15, .24)
        if abs(math.atan2(math.sin(t + math.pi / 2), math.cos(t + math.pi / 2))) > .32: h.turned((math.cos(t) * 1.68, math.sin(t) * 1.68, 0), [(r * .9, -.1), (r, .06), (r * .8, .20), (r * .4, .27), (0, .28)], "footing", 7 if h.near else 5)
    # The mouth: two stones, one over them, clay between, the glow through the hole below.
    for s in (-1, 1): h.box((s * .46 - .13, -1.84, -.1), (s * .46 + .13, -1.30, .86), "footing", grain=2)
    h.box((-.66, -1.86, .84), (.66, -1.26, 1.06), "footing", grain=0); h.box((-.34, -1.66, .24), (.34, -1.40, .86), "kiln_clay"); h.box((-.34, -1.60, -.05), (.34, -1.35, .24), "charcoal")
    h.box((-.22, -1.63, .02), (.22, -1.59, .15), "ember"); h.fires.append((V((0, -1.95, .16)), .8)); h.turned((0, -2.0, 0), [(.55, -.02), (.42, .025), (0, .04)], "ash", 12)
    h.pole([(0, 1.45, .2), (0, 1.50, 1.55)], [.21, .15], "kiln_clay", 10 if h.near else 6); h.turned((0, 1.50, 1.54), [(.15, 0), (.155, .03), (.10, .03), (.09, -.10)], "charcoal", 10)
    for q, z0, z1 in ((1.54, 0, .80), (1.12, .80, 1.40)): h.stop((-q, -q * .8, z0), (q, q * .8, z1)); h.stop((-q * .8, -q, z0), (q * .8, q, z1))  # steps too high to climb
    h.stop((-.62, -1.86, 0), (.62, -1.2, 1.06)); h.stop((-.2, 1.2, 0), (.2, 1.72, 1.55))

def ruined_house(h):
    """A farmhouse nobody has come back to. Over its left half the roof still holds; the right half has come down, and one looks up into the trees."""
    L, R, F, B = lay(4, 3); X, Y = M.XS, M.YS; top = 2.9; h.weather = V((6, 6, 1)); m = X[2]; near = h.near
    g = Gable(L - .7, m + .30, B, top + .50, .85, .75, .30); gable_roof(h, g, "thatch_slope", old=.42)
    # What still stands: posts, plates, tie beams over the left half.
    def post(x, y, to, dx=0.0, dy=0.0): h.beam((x, y, .02), (x + dx, y + dy, to), .16, up=V((0, 1, 0))); h.stop((min(x, x + dx * .6) - .09, min(y, y + dy * .6) - .09, 0), (max(x, x + dx * .6) + .09, max(y, y + dy * .6) + .09, to)); near and h.box((x - .15, y - .15, -.1), (x + .15, y + .15, .09), "footing", skip="z")
    for i in range(3):
        for y in (F, B): post(X[i], y, top)
    for y in Y[1:3]: post(L, y, top)
    post(m, .25, top)
    for y in (F, B): h.beam((L - .5, y, top + .06), (m + .55, y, top + .06), .16, .20)
    for x in X[:3]:
        h.beam((x, F - .16, top + .02), (x, B + .16, top + .02), .16, .20); h.beam((x, 0, top + .1), (x, 0, g.under(0) - .1), .13, up=V((0, 1, 0)))
    if near:
        for y in (0, F * .52, B * .52): h.beam((L - .5, y, g.under(y) - .14), (m + .6 + abs(y) * .2, y, g.under(y) - .16), .13, .15)
    h.lids.append([V(p) for p in ((L - .3, F - .3, top - .06), (L - .3, B + .3, top - .06), (m + .2, B + .3, top - .06), (m + .2, F - .3, top - .06))])
    half = [V((0, F, top)), V((0, F, g.under(F))), V((0, 0, g.under(0))), V((0, B, g.under(B))), V((0, B, top))]
    for off, way in ((-.035, -1), (.035, 1)): q = [v + V((L + off, 0, 0)) for v in half]; h.face(q, [(way, 0, 0)] * 5, [(v.y / 1.7, v.z / 1.7) for v in q], "clay")
    # The right half: stumps and leaning posts, the ridge broken off and lying from the old roof down to the ground.
    post(X[3], F, 1.1); post(R, F, 2.1, .30, -.12); post(R, Y[1], .7); post(R, B, 2.6, .12, .22); post(X[3], B, 2.75, .05, .10); h.beam((m + .3, B, top - .02), (R + .16, B + .24, 2.58), .15, .19)
    h.beam((m + .15, .1, g.under(0) - .55), (R + .75, -.55, .12), .17, .21); h.beam((m + .5, 1.5, 2.2), (X[3] + 1.0, .7, .15), .12, .15); h.beam((X[3] - .3, F + .5, .30), (R + .9, F - .5, .12), .13, .17)
    h.stop((X[3] + .55, -.75, 0), (R + .75, -.05, 1.0))
    ridge, foot = V((m + .15, .1, g.under(0) - .55)), V((R + .75, -.55, .12))  # the fallen ridge stops the camera too
    for k in range(12):
        p, q = ridge.lerp(foot, k / 12), ridge.lerp(foot, (k + 1) / 12)
        if q.z > .9: h.stop((p.x, min(p.y, q.y) - .12, q.z - .14), (q.x, max(p.y, q.y) + .12, p.z + .14))
    for i, y in enumerate((-1.9, -1.1, .6, 1.6, 2.3)): h.pole([(m - .1, y * .8, g.under(y * .8) - .05), (m + .75 + .35 * (i % 3), y, g.under(y) - .5 - .25 * (i % 2))], [.05, .035], "log", 6)
    # Thatch: hanging from the torn edge, and in heaps where it fell.
    for i in range(30 if near else 12):
        s = -1 if i % 2 else 1; t = (i + .5) / (30 if near else 12); q = g.at(m + .22, s, t * .96, .12); d = h.rng.uniform(.30, .75); straw_sheaf(h, q + V((-.15, 0, .05)), q + V((d, h.rng.uniform(-.15, .15), -d * h.rng.uniform(.7, 1.6))), h.rng.uniform(.10, .16))
    def heap(x, y, a, b, high):
        n, k = (12, 9) if near else (6, 4)
        at = lambda i, j: V((x + (i / n * 2 - 1) * a, y + (j / k * 2 - 1) * b, -.04 + high * max(0, 1 - (i / n * 2 - 1) ** 2) ** .8 * max(0, 1 - (j / k * 2 - 1) ** 2) ** .8)) ; w = lambda i, j: at(i, j) + V((0, 0, uneven(at(i, j) * 2.2, .30) if 0 < i < n and 0 < j < k else 0))
        for i in range(n):
            for j in range(k): q = [w(i, j), w(i + 1, j), w(i + 1, j + 1), w(i, j + 1)]; h.face(q, [V(((v.x - x) / a * .8, (v.y - y) / b * .8, .8)) for v in q], [(v.x / 1.4, v.y / 1.4) for v in q], "thatch_slope", [min(1, max(0, .55 + M.noise.noise(v * 1.3 + h.weather))) for v in q])
        if near:
            for i in range(9): t = i * 2.4; c = V((x + math.cos(t) * a * .55, y + math.sin(t) * b * .55, high * .45)); straw_sheaf(h, c, c + V((math.cos(t * 1.7) * .6, math.sin(t * 1.7) * .6, -high * .2)), .11)
        h.stop((x - a * .6, y - b * .6, 0), (x + a * .6, y + b * .6, high * .75))
    heap(X[3] + .55, 1.35, 1.35, 1.0, .85); heap(R + .1, -1.75, .95, .8, .5)
    # Walls: clay with its holes, some bays gone altogether.
    clay_wall(h, 0, F, X[0], -1, (.42, 1.40, 1.32, 2.05), top=top); clay_wall(h, 0, B, X[0], 1, None, top=top); clay_wall(h, 1, L, Y[0], -1, None, top=top); clay_wall(h, 1, L, Y[2], -1, None, top=top); clay_wall(h, 0, B, X[1], 1, (.3, 1.3, 1.2, 2.1), top=top)
    s = Side(h, 0, B, X[2], 1); s.slab(0, 1.1, .1, 1.25, "clay"); s.slab(1.1, KEN, .1, .7, "clay"); h.stop((X[2], B - .06, 0), (X[3], B + .06, 1.0)); s = Side(h, 1, R, Y[0], 1); s.slab(0, .9, .1, .9, "clay"); h.stop((R - .06, F, 0), (R + .06, F + .9, .9))
    s = Side(h, 1, L, Y[1], -1)  # only the laths are left here
    for i in range(1, 9): s.stile(i * KEN / 9 + h.rng.uniform(-.03, .03), .1, top if i % 3 else h.rng.uniform(1.2, 2.2), .025, .025)
    for z in (.7, 1.4, 2.1): s.rail(z, .03, .03)
    h.stop((L - .05, Y[1], 0), (L + .05, Y[2], top)); s = Side(h, 0, F, X[1], -1); s.slab(0, KEN, LINTEL + .12, top, "clay", skip="z"); s.rail(LINTEL + .06, .14, .14); h.stop((X[1], F - .05, LINTEL), (m, F + .05, top))
    # The earth of the kitchen, and what remained: a floor with its boards torn up, a cold hearth, a jar, a bucket on its side.
    h.box((L, F - .05, -.1), (m, B, .04), "earth_floor", skip="z", solid=True)
    for i in range(9):
        y = .15 + i * .29
        if i in (3, 6): continue
        x1 = m - .15 - (.9 if i in (2, 7) else 0); h.box((L + .1, y, .24), (x1, y + .27, .28), "boards", grain=0)
    for y in (.2, 1.4, B - .2): h.beam((L + .1, y, .17), (m - .1, y, .17), .10, .12)
    h.stop((L, .15, 0), (m - .1, B, .28)); h.beam((m - 1.2, .4, .30), (m + .5, -.75, .06), .27, .035, mat="boards")
    if h.version < 2:
        field_hearth(h, X[1] + .5, -1.0, 0); h.turned((L + .5, F + .6, .04), [(.16, 0), (.27, .22), (.30, .42), (.25, .62), (.20, .68), (.22, .72), (.18, .71), (0, .5)], "glaze", 16); h.stop((L + .2, F + .3, 0), (L + .8, F + .9, .75))
        h.pole([(X[1] + 1.0, F + .55, .2), (X[1] + 1.32, F + .72, .2)], [.17, .19], "boards", 12); clay = h.rng
        for i in range(12 if near else 4): x, y, r = clay.uniform(m, R + .6), clay.uniform(F - .5, B + .4), clay.uniform(.07, .16); h.turned((x, y, 0), [(r, -.03), (r * .9, r * .5), (0, r * .8)], "clay", 5)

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

# ---------------------------------------------------------------- the toll gate on the high road
def wheel(h, x, y, z, r, mat="timber"):
    """The mark of Raizo: a wheel with six spokes, hung flat, seen from -y."""
    n = 20 if h.near else 10; rim = [(x + math.cos(2 * math.pi * i / n) * r, y, z + math.sin(2 * math.pi * i / n) * r) for i in range(n + 1)]
    h.pole(rim, [r * .115] * (n + 1), mat, 6, cap=False); h.pole([(x, y - .05, z), (x, y + .05, z)], [r * .22, r * .22], mat, 10)
    for i in range(6): a = math.pi * i / 3 + .26; h.beam((x + math.cos(a) * r * .15, y, z + math.sin(a) * r * .15), (x + math.cos(a) * r * .97, y, z + math.sin(a) * r * .97), r * .10, r * .13, mat=mat)

def toll_gate(h):
    """Posts and beams across the high road, wide enough for a loaded cart. The front, where travellers come from, looks to -y. The leaves are apart (toll_leaf)."""
    h.weather = V((3, 9, 1)); g = Gable(-2.65, 2.65, 0, 3.72, .40, .74, .06)
    for s in (-1, 1):
        x = s * 1.92; h.beam((x, 0, -.6), (x, 0, 3.35), .30, .30, up=V((0, 1, 0))); h.stop((x - .17, -.17, 0), (x + .17, .17, 3.3))
        h.beam((x, .95, -.5), (x, .95, 2.2), .18, up=V((0, 1, 0)), solid=True)
        for z in (.70, 1.90): h.beam((x, -.24, z), (x, 1.06, z), .10, .15)
        h.box((x - .30, -.30, -.6), (x + .30, .30, .10), "footing", grain=0); h.beam((x, -.62, 3.32), (x, .62, 3.32), .12, .16)
    h.beam((-2.5, 0, 2.86), (2.5, 0, 2.86), .20, .28); h.beam((-2.4, 0, 3.34), (2.4, 0, 3.34), .16, .20); h.stop((-2.4, -.1, 2.72), (2.4, .1, 3.5)); gable_roof(h, g, "shingles", stones=True)
    h.box((-1.76, -.10, -.5), (1.76, .10, .03), "timber", grain=0); wheel(h, 0, -.17, 3.02, .40)
    if h.version < 2:
        for s in (-1, 1): h.pole([(s * .2, -.14, 3.45), (s * .2, -.17, 3.34)], [.012, .012], "rope", 5)

def toll_leaf(h):
    """One leaf, hung at x = 0, shut along +x. Its bars and the brackets for the beam look to -y: it is shut from the side of the guards."""
    wide, top = 1.73, 2.18; n = 7
    for i in range(n): h.box((wide * i / n + .005, -.02, .06 + .02 * (i % 3)), (wide * (i + 1) / n - .005, .035, top - .05 * ((i * 5) % 3)), "dark_boards", grain=2)
    for z in (.36, 1.14, 1.88): h.box((0, -.095, z - .07), (wide, -.02, z + .07), "timber", grain=0)
    h.beam((.12, -.058, .45), (wide - .12, -.058, 1.80), .05, .12)
    h.box((wide - .46, -.21, 1.27), (wide - .34, -.02, 1.32), "cast_iron", grain=0); h.box((wide - .46, -.23, 1.27), (wide - .34, -.21, 1.42), "cast_iron", grain=0)  # the hook for the bar
    if h.near: [h.turned((x, -.10, z), [(0, -.018), (.018, 0), (0, .018)], "cast_iron", 6) for x in (.10, .60, 1.10, 1.62) for z in (.36, 1.88)]

def toll_bar(h): h.beam((-.85, 0, 0), (.85, 0, 0), .11, .14, soft=0)

def forest_gate(h):
    """The gate of the village among the cedars: two trunks as they grew, two more across, the wheel of Raizo on them. The leaves are those of the toll (toll_leaf). Who comes from outside sees -y."""
    h.weather = V((3, 6, 2)); n = 12 if h.near else 7
    for s in (-1, 1):
        x = s * 1.95; h.pole([(x, 0, -.8), (x + s * .01, 0, 1.6), (x + s * .03, .01, 3.75)], [.19, .175, .15], "log", n); h.stop((x - .17, -.17, 0), (x + .17, .17, 3.6))
        h.pole([(x + s * .02, 1.15, -.6), (x, .10, 2.3)], [.09, .075], "log", 7)
        if h.version < 2:
            for z in (2.94, 3.42): h.turned((x + s * .02, 0, z), [(.19, -.06), (.21, 0), (.19, .06)], "rope", 9)
    h.pole([(-2.75, -.02, 2.98), (0, -.02, 3.03), (2.8, -.02, 2.97)], [.13, .14, .12], "log", n); h.pole([(-2.5, .01, 3.46), (2.55, .01, 3.48)], [.10, .11], "log", n); h.stop((-2.6, -.14, 2.84), (2.6, .14, 3.6))
    h.box((-1.76, -.10, -.5), (1.76, .10, .03), "timber", grain=0); wheel(h, 0, -.19, 3.04, .36)
    if h.near:  # a rope of straw with its tufts, against what should stay outside
        h.pole([(-1.8, -.15, 2.80), (-.9, -.17, 2.66), (0, -.17, 2.62), (.9, -.17, 2.66), (1.8, -.15, 2.80)], [.032] * 5, "rope", 7)
        for i in range(7): x = -1.35 + i * .45; z = 2.62 + .09 * abs(x); h.pole([(x, -.17, z), (x + .01, -.17, z - .22 - .05 * (i % 2))], [.028, .010], "straw", 6)

def palisade(h):
    """Four and a half metres of fence: young cedars side by side, sharpened at the top, bound to two rails. It goes deep, for the ground is not level."""
    h.weather = V((5, 3, 6)); wide = 2.3; rng = h.rng
    if h.version == 2: h.box((-wide, -.06, -1.2), (wide, .06, 2.06), "log", grain=2)
    else:
        n = 27 if h.near else 18
        for i in range(n):
            x = -wide + (i + .5) * 2 * wide / n; r = wide / n * rng.uniform(.93, 1.07); top = rng.uniform(1.96, 2.24); y = rng.uniform(-.015, .015)
            h.pole([(x, y, -1.2), (x + rng.uniform(-.012, .012), y, top - .17), (x, y, top)], [r, r * .92, .012], "log", 7 if h.near else 5)
    for z in (.55, 1.55):
        h.pole([(-wide - .05, .13, z), (wide + .05, .13, z + .02)], [.05, .045], "log", 6)
        if h.near: [h.turned((x, .06, z), [(.02, -.05), (.12, -.03), (.12, .03), (.02, .05)], "rope", 6) for x in (-1.6, 0, 1.6)]
    h.stop((-wide, -.12, -1.2), (wide, .16, 2.2))

def toll_wall(h):
    """Three metres of rough wall: stones, clay that nobody has whitened, shingles on top. It goes deep, for the ground is not level."""
    h.weather = V((5, 2, 8)); h.box((-1.5, -.24, -1.4), (1.5, .24, .50), "footing", grain=0); h.box((-1.5, -.15, .50), (1.5, .15, 2.02), "clay", grain=0)
    if h.version < 2: [h.beam((x, 0, .4), (x, 0, 2.05), .15, .34, up=V((0, 1, 0))) for x in (-1.5, 0, 1.5)]
    gable_roof(h, Gable(-1.52, 1.52, .15, 2.04, .55, .24, .05), "shingles"); h.stop((-1.5, -.24, -1.4), (1.5, .24, 2.35))

def toll_breach(h):
    """The same three metres where a tree has fallen on it: in the middle nothing is left but the stones and a little clay, breast high. Nobody walks through; whoever has two hands gets over."""
    h.weather = V((5, 2, 8)); near = h.near; h.box((-1.5, -.24, -1.4), (1.5, .24, .50), "footing", grain=0); h.stop((-1.5, -.24, -1.4), (1.5, .24, .5))
    steps = [(-1.5, 1.98), (-1.28, 1.93), (-1.10, 1.62), (-.98, 1.22), (-.86, .98), (-.45, .88), (0, .84), (.42, .89), (.80, .95), (.94, 1.30), (1.06, 1.42), (1.20, 1.86), (1.5, 1.96)]
    for (x0, z0), (x1, z1) in zip(steps, steps[1:]):  # clay with a broken top
        a, b, c, d = V((x0, -.15, .5)), V((x1, -.15, .5)), V((x1, -.15, z1)), V((x0, -.15, z0)); back = V((0, .30, 0))
        h.face([a, b, c, d], [(0, -1, 0)] * 4, [(v.x / 1.7, v.z / 1.7) for v in (a, b, c, d)], "clay"); q = [b + back, a + back, d + back, c + back]; h.face(q, [(0, 1, 0)] * 4, [(v.x / 1.7, v.z / 1.7) for v in q], "clay")
        q = [d, c, c + back, d + back]; up = V((z0 - z1, 0, x1 - x0)).normalized(); h.face(q, [up] * 4, [(v.x / 1.7, v.y / 1.7) for v in q], "clay", [.5] * 4); h.stop((x0, -.15, .5), (x1, .15, max(z0, z1)))
    if h.version < 2:
        for i, (x, z) in enumerate(((-.92, 1.55), (-.78, 1.30), (-1.02, 1.80), (.88, 1.60), (1.02, 1.84))): h.pole([(x, .02, .7), (x + .03 * (i % 2), -.02, z)], [.013, .008], "old_bamboo", 5)
        for z, x0, x1 in ((1.18, -1.2, -.70), (1.45, -1.2, -.88), (1.15, .75, 1.2)): h.pole([(x0, 0, z), (x1, .03, z - .05)], [.012, .008], "old_bamboo", 5)
        h.beam((-1.5, 0, .4), (-1.5, 0, 2.05), .15, .34, up=V((0, 1, 0))); h.beam((1.5, 0, .4), (1.5, 0, 2.05), .15, .34, up=V((0, 1, 0)))
        for i in range(22 if near else 8):  # what fell lies on both sides, beside the way over
            s = -1 if i % 2 else 1; x = h.rng.uniform(.55, 1.6) * (-1 if i % 4 < 2 else 1); r = h.rng.uniform(.05, .15); h.turned((x, s * h.rng.uniform(.30, .95), -.02), [(r, -.05), (r * .95, r * .45), (r * .5, r * .8), (0, r * .85)], "clay" if i % 3 else "footing", 6)
    for x0, x1 in ((-1.52, -1.22), (1.24, 1.52)): gable_roof(h, Gable(x0, x1, .15, 2.04, .55, .24, .05), "shingles")

def toll_hut(h):
    """Where the guards sit when it rains: open to the front, boards on three sides, a bench along the back."""
    h.weather = V((1, 6, 4)); g = Gable(-1.75, 1.75, 1.0, 2.25, .42, .48, .06)
    for x in (-1.4, 1.4):
        for y in (-1.0, 1.0): h.beam((x, y, -.4), (x, y, 2.3), .13, up=V((0, 1, 0)), solid=True)
        h.beam((x, -1.15, 2.22), (x, 1.15, 2.22), .12, .15); h.beam((x, 0, 2.25), (x, 0, 2.62), .10, up=V((0, 1, 0)))
        for i in range(7): h.box((x - .02, -1.0 + i * 2 / 7 + .006, .10), (x + .02, -1.0 + (i + 1) * 2 / 7 - .006, 2.16), "dark_boards", grain=2)
        h.stop((x - .05, -1, 0), (x + .05, 1, 2.2))
    for y in (-1, 1): h.beam((-1.62, y, 2.25), (1.62, y, 2.25), .12, .14)
    for i in range(10): h.box((-1.4 + i * .28 + .006, .98, .10), (-1.4 + (i + 1) * .28 - .006, 1.02, 2.18), "dark_boards", grain=2)
    h.stop((-1.4, .95, 0), (1.4, 1.05, 2.2)); h.box((-1.3, .48, .40), (1.3, .92, .45), "boards", grain=0, solid=True)
    for x in (-1.1, 0, 1.1): h.beam((x, .70, 0), (x, .70, .40), .10, .30, up=V((0, 1, 0)))
    gable_roof(h, g, "shingles", stones=True)

def toll_table(h):
    """Three boards on two trestles, where the coins are laid down."""
    for i in range(3): h.box((-.62, -.27 + i * .18 + .004, .755), (.62, -.27 + (i + 1) * .18 - .004, .79), "boards", grain=0)
    for x in (-.45, .45):
        h.beam((x, -.24, .73), (x, .24, .73), .07, .06)
        for s in (-1, 1): h.beam((x, s * .27, 0), (x, s * .10, .72), .055, .06, up=V((1, 0, 0)))
    h.beam((-.45, 0, .34), (.45, 0, .34), .05, .06); h.stop((-.62, -.27, 0), (.62, .27, .79))

def strongbox(h):
    """A small chest bound in iron, without its lid. It opens to -y."""
    w, d, t = .30, .19, .30
    for y0, y1 in ((-d, -d + .025), (d - .025, d)): h.box((-w, y0, .02), (w, y1, t), "timber", grain=0)
    for x0, x1 in ((-w, -w + .025), (w - .025, w)): h.box((x0, -d + .025, .02), (x1, d - .025, t), "timber", grain=0)
    h.box((-w, -d, 0), (w, d, .03), "timber", grain=0)
    for x in (-.20, .20): h.box((x - .022, -d - .005, 0), (x + .022, d + .005, .006), "cast_iron", grain=0); h.box((x - .022, -d - .006, 0), (x + .022, -d, t), "cast_iron", grain=0); h.box((x - .022, d, 0), (x + .022, d + .006, t), "cast_iron", grain=0)
    h.box((-.045, -d - .010, t - .11), (.045, -d, t - .02), "cast_iron", grain=0); h.stop((-w, -d, 0), (w, d, .36))

def strongbox_lid(h):
    """Its lid, hung at the back edge: the hinge is the origin, it is shut along -y."""
    w, d = .30, .19
    for i in range(4): h.box((-w, -2 * d * (i + 1) / 4, 0), (w, -2 * d * i / 4, .035 + .025 * math.sin(math.pi * (i + .5) / 4)), "timber", grain=0)
    for x in (-.20, .20): h.box((x - .022, -2 * d - .006, .0), (x + .022, 0, .066), "cast_iron", grain=0)
    h.box((-.03, -2 * d - .014, -.07), (.03, -2 * d - .004, .03), "cast_iron", grain=0)

ARROWS = (.54, .20, .28)  # the chest for arrows: half its length, half its depth, how high the lid lies

def arrow_chest(h):
    """A long box of rough boards with handles of rope, made for arrows. It opens to -y."""
    w, d, t = ARROWS
    for y0, y1 in ((-d, -d + .022), (d - .022, d)):
        for k in range(2): h.box((-w, y0, .03 + k * (t - .03) / 2 + .002), (w, y1, .03 + (k + 1) * (t - .03) / 2 - .002), "dark_boards", grain=0)
    for x0, x1 in ((-w, -w + .022), (w - .022, w)): h.box((x0, -d + .022, .03), (x1, d - .022, t), "dark_boards", grain=1)
    h.box((-w, -d, 0), (w, d, .03), "dark_boards", grain=0)
    for x in (-w * .72, w * .72): h.box((x - .028, -d - .014, 0), (x + .028, -d, t), "timber", grain=2); h.box((x - .028, d, 0), (x + .028, d + .014, t), "timber", grain=2)
    for s in (-1, 1): h.pole([(s * w, -.09, t - .06), (s * (w + .035), -.05, t - .11), (s * (w + .035), .05, t - .11), (s * w, .09, t - .06)], [.011] * 4, "rope", 7 if h.near else 4)
    h.stop((-w, -d, 0), (w, d, t + .05))

def arrow_chest_lid(h):
    """Its lid, hung at the back edge: the hinge is the origin, it is shut along -y."""
    w, d, _ = ARROWS
    for i in range(3): h.box((-w - .012, -2 * d * (i + 1) / 3 - (.012 if i == 2 else 0) + .002, 0), (w + .012, -2 * d * i / 3 - .002, .024), "dark_boards", grain=0)
    for x in (-w * .72, w * .72): h.box((x - .028, -2 * d - .004, .024), (x + .028, -.02, .044), "timber", grain=1)

KEEP = (.170, .115, .150)  # the box of the ruined house: half its width, half its depth, how high the lid lies

def rounded(w, d, r, n):
    """A rectangle with round corners, from the middle of its back edge round by the left: points, the way out, how far along (0..1)."""
    pts = [(V((0, d, 0)), V((0, 1, 0)))]
    for cx, cy, a in ((-w + r, d - r, 90), (-w + r, -d + r, 180), (w - r, -d + r, 270), (w - r, d - r, 360)):
        for i in range(n + 1): t = math.radians(a + 90 * i / n); o = V((math.cos(t), math.sin(t), 0)); pts.append((V((cx, cy, 0)) + o * r, o))
    pts.append(pts[0]); far = [0]
    for (p, _), (q, _) in zip(pts, pts[1:]): far.append(far[-1] + (q - p).length)
    return [(p, o, f / far[-1]) for (p, o), f in zip(pts, far)]

def hoop(h, ring, rows, mat, uv, part=lambda f: True):
    """A wall along a ring: rows of (height, how far out, slope of the normal upwards)."""
    for (p, o, f), (q, u, g) in zip(ring, ring[1:]):
        if not part((f + g) / 2): continue
        for (z0, e0, n0), (z1, e1, n1) in zip(rows, rows[1:]):
            up = lambda k: V((0, 0, k)); h.face([p + o * e0 + up(z0), q + u * e0 + up(z0), q + u * e1 + up(z1), p + o * e1 + up(z1)], [o + up(n0), u + up(n0), u + up(n1), o + up(n1)], [uv(f, z0), uv(g, z0), uv(g, z1), uv(f, z1)], mat)

def keep_box(h):
    """A box for keepsakes, of red lacquer with fittings of brass, black inside, a cloth folded in it. It opens to -y. Pictures: make_box_textures.py."""
    w, d, t = KEEP; n = 7 if h.near else 2; ring = rounded(w, d, .030, n); inner = rounded(w - .010, d - .010, .021, n); wall = lambda f, z: (f, .02 + .30 * z / t)
    hoop(h, ring, [(0, -.003, -.6), (.004, 0, 0), (t - .003, 0, 0), (t, -.003, .8)], "lacquer_box", wall)
    hoop(h, ring, [(t, -.003, 1), (t, -.010, 1)], "box_black", wall)
    for (p, o, _), (q, u, _) in zip(inner, inner[1:]): h.face([p + V((0, 0, .02)), q + V((0, 0, .02)), q + V((0, 0, t)), p + V((0, 0, t))], [-o, -u, -u, -o], [(0, 0)] * 4, "box_black")
    # Brass: caps round the lower corners, a band at the foot, the plate of the lock with its ring.
    corners = [ring[1 + k * (n + 1) + n // 2][2] for k in range(4)]; near = lambda f: min(abs(f - c) for c in corners) < .040
    hoop(h, ring, [(0, .0004, 0), (0, .0020, 0), (.034, .0020, .3), (.036, .0004, 1)], "old_brass", wall, near); hoop(h, ring, [(0, .0004, 0), (0, .0014, 0), (.008, .0014, .5), (.009, .0002, 1)], "old_brass", wall)
    if h.near:
        for k in range(4):
            p, o, _ = ring[1 + k * (n + 1) + n // 2]; h.pole([p + o * .001 + V((0, 0, .024)), p + o * .0042 + V((0, 0, .024))], [.0032, .0016], "old_brass", 8)
    m = 24 if h.near else 8; petals = [V((math.cos(2 * math.pi * i / m) * (.0235 + .0022 * math.cos(16 * math.pi * i / m)), 0, math.sin(2 * math.pi * i / m) * (.0235 + .0022 * math.cos(16 * math.pi * i / m)))) for i in range(m)]; c = V((0, -d - .0026, t - .031))
    h.face([c + p for p in petals], [(0, -1, 0)] * m, [(0, 0)] * m, "old_brass")
    for i in range(m): a, b = petals[i], petals[(i + 1) % m]; back = V((0, .0026, 0)); h.face([c + a, c + b, c + b + back, c + a + back], [a, b, b, a], [(0, 0)] * 4, "old_brass")
    if h.near:
        h.pole([c + V((0, .001, .004)), c + V((0, -.006, .004))], [.0042, .0036], "old_brass", 10)
        h.pole([c + V((math.sin(2 * math.pi * i / 18) * .0125, -.0055 + .0012 * math.cos(2 * math.pi * i / 18), -.0085 + math.cos(2 * math.pi * i / 18) * .0125)) for i in range(19)], [.0016] * 19, "old_brass", 6, cap=False)
    # The cloth: it fills the box and is pressed down in the middle, one corner laid over.
    k = 22 if h.near else 5; W, D = w - .011, d - .011
    def cloth(a, b): x, y = a * W, b * D; hollow = max(0, 1 - (a / .62) ** 2 - (b / .66) ** 2); return V((x, y, .092 - .020 * hollow ** .8 + .0045 * math.sin(a * 5.2 + b * 2.1) * (1 - hollow) + .0030 * math.sin(b * 9 - a * 6.5) * (1 - .7 * hollow) + .0016 * math.sin(a * 21 + b * 8)))
    def drape(at, mat="keep_cloth"):
        for i in range(k):
            for j in range(k):
                ab = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; e = .5 / k; normals = [(at((a + e) / k, b / k) - at((a - e) / k, b / k)).cross(at(a / k, (b + e) / k) - at(a / k, (b - e) / k)) for a, b in ab]; q = [at(a / k, b / k) for a, b in ab]
                h.face(q, normals, [(v.x * 5, v.y * 5) for v in q], mat)
    drape(lambda a, b: cloth(a * 2 - 1, b * 2 - 1))
    drape(lambda a, b: cloth(-1 + a * (1.0 - .85 * b), 1 - b * 1.25) + V((0, 0, .0045 + .004 * math.sin(math.pi * min(1, max(0, b))) - .003 * a)))

def keep_box_lid(h):
    """Its lid, hung at the back edge: the hinge is the origin, it is shut along -y. A little higher in the middle, two leaves in gold on it."""
    w, d, _ = KEEP; n = 7 if h.near else 2; go = V((0, -d, 0)); ring = [(p + go, o, f) for p, o, f in rounded(w, d, .030, n)]; inner = [(p + go, o, f) for p, o, f in rounded(w - .010, d - .010, .021, n)]
    top = lambda p: (.03 + .94 * (p.x + w) / (2 * w), .37 + .60 * (p.y + 2 * d) / (2 * d)); side = lambda f, z: (f, .335 + .3 * (z - .030) / KEEP[2])
    hoop(h, ring, [(0, -.003, -.8), (.003, 0, 0), (.026, 0, .1)], "lacquer_box", side); hoop(h, ring, [(0, -.010, -1), (0, -.003, -1)], "box_black", side)
    rows = [(1.0, .026, .3), (.985, .0315, 1.2), (.955, .0345, 4), (.80, .0375, 12), (.55, .040, 20), (.28, .0415, 30), (0, .042, 1e4)]; mid = V((0, -d, 0))
    for (p, o, _), (q, u, _) in zip(ring, ring[1:]):
        for (s0, z0, n0), (s1, z1, n1) in zip(rows, rows[1:]):
            at = lambda v, s, z: mid.lerp(v, s) + V((0, 0, z)); f = [at(p, s0, z0), at(q, s0, z0), at(q, s1, z1), at(p, s1, z1)]; f = f if s1 else f[:3]; h.face(f, [o + V((0, 0, n0)), u + V((0, 0, n0)), u + V((0, 0, n1)), o + V((0, 0, n1))][:len(f)], [top(v) for v in f], "lacquer_box")
    for (p, o, _), (q, u, _) in zip(inner, inner[1:]): h.face([p, q, q + V((0, 0, .022)), p + V((0, 0, .022))], [-o, -u, -u, -o], [(0, 0)] * 4, "box_black"); h.face([mid + V((0, 0, .022)), p + V((0, 0, .022)), q + V((0, 0, .022))], [(0, 0, -1)] * 3, [(0, 0)] * 3, "box_black")
    h.box((-.011, -2 * d - .0030, -.020), (.011, -2 * d + .001, .022), "old_brass"); h.box((-.014, -2 * d - .0036, .010), (.014, -2 * d, .020), "old_brass")  # the tongue of the lock
    for x in (-.095, .095): h.pole([(x - .018, .0028, 0), (x + .018, .0028, 0)], [.0036, .0036], "old_brass", 8); h.box((x - .015, -.001, .002), (x + .015, .0022, .024), "old_brass")

def comb(h):
    """A half-moon comb of boxwood, lying flat; three of its teeth are gone."""
    n = 26 if h.near else 7; w = .048
    for i in range(n):
        x0, x1 = -w + 2 * w * i / n, -w + 2 * w * (i + 1) / n; m = (x0 + x1) / 2; top = .004 + .024 * max(0, 1 - (m / (w * 1.04)) ** 2) ** .5; g = (x1 - x0) * .22
        h.box((x0, .002, 0), (x1, top, .0062), "comb_wood", grain=0)
        if i not in ((7, 8, 17) if h.near else ()): h.box((x0 + g, -.020, .0012), (x1 - g, .002, .0050), "comb_wood", grain=1)

def keepsakes(h):
    """What lies in the box: the comb, and before it seven coins on a red thread, fallen over in a row."""
    comb(h); n = 20 if h.near else 8; r = .0125
    for i in range(7): c = V((-.036 + .0115 * i, -.040 + .0022 * math.sin(i * 2.2), .0030 + .0012 * (i % 2) + (.0022 if i else 0))); way = V((-.24 if i else 0, .05 * math.sin(i * 1.7), 1)).normalized() * .0009; h.pole([c - way, c + way], [r, r], "old_gold", n)
    if h.near:
        h.pole([(-.054, -.046, .0010), (-.044, -.041, .0040), (-.036, -.040, .0068), (.010, -.039, .0085), (.036, -.040, .0072), (.047, -.043, .0020), (.056, -.036, .0010), (.062, -.040, .0010)], [.0009] * 8, "red_cloth", 5)
        h.turned((-.054, -.046, .0), [(.0020, 0), (.0026, .0016), (0, .0032)], "red_cloth", 6)

def comb_alone(h): comb(h)

def scroll(h):
    """The scroll of the master, rolled up and tied: old paper, a cover of dark silk, two knobs of black wood. It lies along x."""
    n = 22 if h.near else 9; r = .021; z = r + .001
    h.pole([(-.118, 0, z), (.118, 0, z)], [r, r], "sack", n)
    h.pole([(-.112, 0, z), (.112, 0, z)], [r + .0012, r + .0012], "noren", n)
    for s in (-1, 1):
        h.pole([(s * .118, 0, z), (s * .124, 0, z), (s * .130, 0, z), (s * .142, 0, z), (s * .146, 0, z)], [.007, .012, .0095, .0125, .008], "box_black", 12 if h.near else 6)
    for x in (-.010, .0, .010): h.pole([(x + .002 * math.sin(a * 2), math.cos(a) * (r + .0028), z + math.sin(a) * (r + .0028)) for a in [2 * math.pi * k / 18 for k in range(19)]], [.0017] * 19, "red_cloth", 5, cap=False)
    for s, l in ((1, .034), (-1, .046)): h.pole([(0, -r * .7, z + r * .8), (s * .012, -r - .012, z * .5), (s * .020, -r - l, .003)], [.0018, .0017, .0013], "red_cloth", 5)

def coin_string(h):
    """Copper coins on a cord, tied in a loop, lying flat."""
    n = 40 if h.near else 14; r = .042
    h.pole([(math.cos(2 * math.pi * i / 16) * r, math.sin(2 * math.pi * i / 16) * r, .012) for i in range(17)], [.0022] * 17, "rope", 5, cap=False)
    for i in range(n):
        a = 2 * math.pi * i / (n + 3); c = V((math.cos(a) * r, math.sin(a) * r, .0125)); way = V((-math.sin(a), math.cos(a), .35 * math.sin(i * 2.3))).normalized() * .0011; h.pole([c - way, c + way], [.012, .012], "copper", 12 if h.near else 7)
    for s in (-1, 1): h.pole([(r + .002, -.012, .010), (r + .03, -.02 * s - .012, .004), (r + .05, -.03 * s - .01, .003)], [.002, .002, .0015], "rope", 5)

# ---------------------------------------------------------------- the camp of the bandits
POST, STEPS = 1.40, 7  # how high the floor of the watch post lies, and the steps up to it: BanditCamp.cs knows both

def watch_post(h):
    """A floor on four trunks, just high enough to see over the ferns: a rail on three sides, steps up from behind, a board to beat when somebody comes. Rough wood, made in two days."""
    h.weather = V((3, 7, 1)); W, D = 1.15, 1.05
    for x in (-W + .08, W - .08):
        for y in (-D + .08, D - .08): h.pole([(x * 1.06, y * 1.06, -.4), (x, y, POST + (.98 if y < 0 else 1.0))], [.085, .062], "log", 9 if h.near else 6)
        h.pole([(x * 1.09, -D, .18), (x * 1.03, D, POST - .22)], [.034, .030], "log", 6); h.pole([(x, -D - .06, POST - .09), (x, D + .06, POST - .08)], [.06, .055], "log", 8 if h.near else 5)
        h.pole([(x * 1.02, -D - .05, POST + .88), (x * 1.02, D + .10, POST + .90)], [.036, .032], "log", 7 if h.near else 5); h.pole([(x * 1.02, -D, POST + .45), (x * 1.02, D, POST + .47)], [.026, .024], "log", 6 if h.near else 4)
        h.stop((min(x, x * 1.04) - .05, -D, POST), (max(x, x * 1.04) + .05, D, POST + .92))
    h.pole([(-W * 1.05, -D + .06, .20), (W * 1.05, -D + .06, POST - .25)], [.034, .030], "log", 6)
    h.pole([(-W - .10, -D + .07, POST + .90), (W + .12, -D + .07, POST + .89)], [.037, .033], "log", 7 if h.near else 5); h.pole([(-W, -D + .07, POST + .46), (W, -D + .07, POST + .45)], [.026, .024], "log", 6 if h.near else 4)
    h.stop((-W, -D, POST), (W, -D + .10, POST + .92)); n = 11
    for i in range(n): x0 = -W + 2 * W * i / n; h.box((x0 + .008, -D + h.rng.uniform(-.05, .02), POST - .035), (x0 + 2 * W / n - .008, D + h.rng.uniform(-.02, .05), POST + h.rng.uniform(-.006, .004)), "dark_boards", grain=1)
    h.stop((-W, -D, POST - .12), (W, D, POST))
    # Half trunks on two leaning poles.
    going = .40
    for x in (-.42, .42): h.pole([(x, D + going * STEPS + .02, -.06), (x, D - .02, POST - .10)], [.058, .052], "log", 8 if h.near else 5)
    for k in range(1, STEPS):
        z, y = POST * (1 - k / STEPS), D + going * k - going * .5; h.beam((-.52, y, z - .035), (.52, y + h.rng.uniform(-.015, .015), z - .035), going * .72, .07, "timber", soft=.3); h.stop((-.52, y - going / 2, 0), (.52, y + going / 2, z))
    # The board hangs beside the steps, the mallet on a cord with it.
    h.pole([(W - .08, D - .08, POST + .98), (W - .05, D + .02, POST + 1.62)], [.05, .036], "log", 7); h.pole([(W + .16, D - .02, POST + 1.50), (W - .62, D - .02, POST + 1.53)], [.026, .022], "log", 6)
    for x in (-.16, .16): h.pole([(W - .38 + x, D - .02, POST + 1.50), (W - .38 + x, D - .02, POST + 1.30)], [.005, .005], "rope", 4)
    h.box((W - .62, D - .04, POST + 1.06), (W - .14, D - .005, POST + 1.31), "timber", grain=0); h.pole([(W - .06, D, POST + 1.18), (W - .06, D, POST + .94)], [.013, .012], "timber", 6); h.pole([(W - .11, D, POST + .93), (W - .01, D, POST + .93)], [.026, .026], "timber", 8)

def brush_shelter(h):
    """A roof of branches and straw leaning on a pole between two forked trunks, open to the fire (-y). Two can lie in it."""
    h.weather = V((6, 2, 5)); W, top = 1.45, 1.50; front, back = -.55, 1.30
    for x in (-W, W):
        h.pole([(x, front, -.3), (x * 1.01, front, top + .02)], [.055, .043], "log", 8 if h.near else 5)
        for s in (-1, 1): h.pole([(x * 1.01, front, top - .06), (x * 1.01, front + s * .11, top + .16)], [.034, .018], "log", 5)
        h.pole([(x * 1.02, front - .03, top - .02), (x * 1.08, back + .05, -.05)], [.036, .034], "log", 6)
    h.pole([(-W - .22, front, top + .04), (W + .2, front + .02, top + .05)], [.045, .036], "log", 8 if h.near else 5)
    at = lambda x, t, off=0: V((x, front + (back - front) * t, top * (1 - t))) + V((0, top, back - front)).normalized() * off
    for i in range(1, 6): x = -W + 2 * W * i / 6; h.pole([at(x, -.06, .03), at(x, 1.0, .02)], [.020, .024], "log", 5 if h.near else 3)
    rows, many = (5, 17) if h.near else (3, 8)
    for r in range(rows):
        for i in range(many):
            x = -W + 2 * W * (i + (.5 if r % 2 else .15)) / many; t = 1 - r / rows; wild = h.rng.uniform(-.05, .05); up = max(-.05, t - 1.30 / rows - .06)
            q = h.rng.uniform(.095, .125) if h.near else .2; low, high = at(x + wild, min(1.02, t + .02), .06), at(x, up, .10); h.pole([low, low.lerp(high, .5), high], [q, q * .85, q * .30], "straw", 8 if h.near else 5)
    for t in (.16, .52, .86): h.pole([at(-W - .1, t, .17), at(W + .1, t + .02, .17)], [.022, .020], "log", 6 if h.near else 4)
    for x in (-.70, .68): h.box((x - .46, -.72, -.03), (x + .46, .78, .07), "straw", grain=1); h.pole([(x - .24, .62, .14), (x + .24, .60, .14)], [.085, .085], "noren", 9 if h.near else 6)
    h.stop((-W, .35, 0), (W, back, .95))

def stolen_rice(h):
    """What was carried off out of the Vale: bales on two poles, so that they stay dry, and a few sacks leaning on them."""
    for y in (-.22, .22): h.pole([(-1.25, y, .03), (1.25, y + .02, .03)], [.05, .05], "log", 7)
    for level, (count, start) in enumerate(((3, -.78), (2, -.40), (1, .02))):
        for i in range(count):
            for y in ((0,) if level else (0,)): bale(h, start + i * .78, y + h.rng.uniform(-.04, .04), .08 + level * .37, 0)
    for i in range(3): bale(h, -.62 + i * .46, .47, .0, 1)
    for x, y in ((-1.45, -.12), (1.42, .10), (1.20, -.52)): sack(h, x, y, 0)
    h.stop((-1.2, -.26, 0), (1.2, .85, .5)); h.stop((-.8, -.24, 0), (.8, .24, 1.0)); h.stop((-1.68, -.38, 0), (-1.2, .14, .5)); h.stop((1.0, -.76, 0), (1.66, .34, .5))

# ---------------------------------------------------------------- the man with the sandal
def fallen_trunk(h):
    """A trunk that came down long ago beside the road, as high as a seat; bark gone on top where people sit. Its broken end on the right, the front looks to -y."""
    h.weather = V((3, 8, 2)); m = 16 if h.near else 9 if h.version == 1 else 6; n = 9 if h.near else 5
    path = [V((-1.75 + 3.5 * i / n, .05 * math.sin(i * 1.3), .235 + .012 * math.sin(i * 2.1))) for i in range(n + 1)]
    h.pole(path, [.262 - .035 * i / n + .008 * math.sin(i * 3.7) for i in range(n + 1)], "log", m)
    h.stop((-1.75, -.21, 0), (1.75, .21, .50))
    if h.version == 2: return
    for i in range(9): a = i * .7; r = .06 + .13 * h.rng.random(); p = V((1.72, .05 * math.sin(n * 1.3) + math.cos(a) * r, .24 + math.sin(a) * r)); h.pole([p, p + V((h.rng.uniform(.06, .24), h.rng.uniform(-.02, .02), h.rng.uniform(-.03, .05)))], [.030, .006], "timber", 5)
    for x, y, z, l in ((-1.15, .8, .62, .5), (.95, .62, .75, .34), (-.2, .9, .2, .30)): d = V((.35, y, z)).normalized(); p = V((x, .04, .25)); h.pole([p + d * .16, p + d * (.24 + l * .5), p + d * (.24 + l) + V((.03, 0, .03))], [.050, .038, .020], "log", 7)

def small_sandal(h):
    """A child's sandal of straw, a good hand long, with a loose end where it is mended. It lies on its sole, the toes to -y."""
    long_, wide, rows = .088, .034, 15 if h.near else 8
    outline = lambda t: wide * (1 - abs(t) ** 3.2) ** .5 * (1 + .10 * -t)
    for i in range(rows):
        t = -.95 + 1.9 * i / (rows - 1); w = outline(t); s = 1 if i % 2 else -1
        h.pole([(-w, t * long_, .006), (-w * .4, t * long_, .0085 + .001 * s), (w * .4, t * long_, .0085 - .001 * s), (w, t * long_, .006)], [.0062] * 4, "straw", 7 if h.near else 5)
    rim = [(math.copysign(outline(math.sin(a)), math.cos(a)) * 1.03 if abs(math.cos(a)) > .02 else 0, math.sin(a) * long_, .007) for a in [2 * math.pi * k / 20 for k in range(21)]]
    h.pole(rim, [.0052] * 21, "straw", 6 if h.near else 4, cap=False)
    toe = V((0, -.058, .012))
    for s in (-1, 1): h.pole([toe, V((s * .013, -.030, .030)), V((s * .029, .010, .026)), V((s * .035, .036, .010))], [.0032, .0036, .0034, .0030], "rope", 6)
    h.pole([toe - V((0, 0, .008)), toe + V((0, 0, .010))], [.004, .0045], "rope", 6)
    for s, l in ((1, .040), (-1, .026)): h.pole([(s * .034, .036, .010), (s * .045, .052, .012), (s * .040 + .012, .058 + l, .003)], [.0022, .0019, .0010], "straw", 5)

def hoe(h):
    """A hoe for the field: a long handle and a broad blade that looks back to whoever holds it. It lies along y, the blade at -y, its middle at the lower hand."""
    h.pole([(0, .60, 0), (0, 0, 0), (0, -.60, 0)], [.0145, .0155, .0170], "hammer_wood", 10 if h.near else 6)
    h.box((-.030, -.640, -.030), (.030, -.560, .022), "hammer_wood", grain=1)
    a, b = V((0, -.612, -.012)), V((0, -.500, -.275)); side = V((1, 0, 0)); n = (b - a).cross(side).normalized() * .004
    for k, (w0, w1, t0, t1, mat) in enumerate(((.050, .072, 0, .55, "hammer_wood"), (.075, .078, .50, 1, "hammer_iron"))):
        p, q = a.lerp(b, t0), a.lerp(b, t1); g = n * (1.6 if k else 1)
        for f in (1, -1): h.face([p - side * w0 + g * f, p + side * w0 + g * f, q + side * w1 + g * f, q - side * w1 + g * f][::f], [tuple(n.normalized() * f)] * 4, [(0, 0), (.1, 0), (.1, .15), (0, .15)][::f], mat)
        h.face([q - side * w1 + g, q + side * w1 + g, q + side * w1 - g, q - side * w1 - g], [tuple((b - a).normalized())] * 4, [(0, 0)] * 4, mat)

def archery_target(h):
    """A thick round of straw rope on three legs, to be shot at. It looks to -y."""
    n = 30 if h.near else 14; z = 1.18
    h.pole([(0, .02, z), (0, .20, z)], [.60, .58], "dummy_straw", n)
    for k in range(6 if h.near else 0 if h.version == 2 else 3):  # the rope goes round and round
        r = .58 - k * (.095 if h.near else .19); m = max(10, int(n * r / .58)); h.pole([(math.cos(a) * r, .012, z + math.sin(a) * r) for a in (2 * math.pi * i / m for i in range(m + 1))], [.030] * (m + 1), "dummy_rope" if k in (0, 2, 5) else "dummy_straw", 6, False)
    for x in (-1, 1): h.pole([(x * .62, .02, -.15), (x * .17, .17, 1.95)], [.034, .026], "log", 7)
    h.pole([(0, .95, -.15), (0, .20, 1.90)], [.034, .026], "log", 7); h.pole([(-.50, .06, .55), (.50, .06, .55)], [.024, .024], "log", 7)
    h.stop((-.55, .0, .62), (.55, .20, 1.74)); h.stop((-.5, .05, 0), (.5, .3, .62))

THINGS = {
    "ArcheryTarget": (archery_target, False, (-1.3, -3.0, 1.5)),
    "FallenTrunk": (fallen_trunk, False, (-1.6, -2.9, 1.3)), "SmallSandal": (small_sandal, False, (-.16, -.24, .20)), "Hoe": (hoe, False, (-.9, -1.1, .7)),
    "ArrowChest": (arrow_chest, False, (-.9, -1.3, .8)), "ArrowChestLid": (arrow_chest_lid, False, (-.9, -1.2, .7)),
    "WatchPost": (watch_post, False, (-3.2, 4.6, 2.1)), "BrushShelter": (brush_shelter, False, (-2.2, -3.6, 1.5)), "StolenRice": (stolen_rice, False, (-1.6, -3.0, 1.6)),
    "ForestGate": (forest_gate, False, (-4, -7.5, 1.7)), "Palisade": (palisade, False, (-3, -5, 1.7)),
    "TollGate": (toll_gate, False, (-4, -7.5, 1.7)), "TollLeaf": (toll_leaf, False, (-1.5, -3.6, 1.6)), "TollBar": (toll_bar, False, (-.9, -1.6, .5)), "TollWall": (toll_wall, False, (-3, -4.5, 1.7)), "TollBreach": (toll_breach, False, (-2, -4.2, 1.7)),
    "TollHut": (toll_hut, False, (-2.6, -5.5, 1.7)), "TollTable": (toll_table, False, (-1.2, -2.2, 1.5)), "Strongbox": (strongbox, False, (-.7, -1.1, .8)), "StrongboxLid": (strongbox_lid, False, (-.7, -1.1, .6)), "CoinString": (coin_string, False, (-.10, -.16, .14)), "Comb": (comb_alone, False, (-.04, -.10, .11)), "Scroll": (scroll, False, (-.16, -.24, .20)), "KeepBox": (keep_box, False, (-.3, -.5, .45)), "KeepBoxLid": (keep_box_lid, False, (-.3, -.6, .4)), "Keepsakes": (keepsakes, False, (-.04, -.10, .11)),
    "BurnerHut": (burner_hut, False, (-4, -8.5, 1.7)), "HunterHut": (hunter_hut, False, (3.6, -8, 1.7)), "RuinedHouse": (ruined_house, False, (4.5, -10, 1.8)), "Kiln": (kiln, False, (-2.6, -5, 1.7)), "ForestHouse0": (lambda h: forest_house(h, 3, 2, (4, 6, 1), "home"), False, (-4, -8.5, 1.7)), "ForestHouse1": (lambda h: forest_house(h, 3, 2, (9, 3, 5), "saw"), False, (4, -8.5, 1.7)), "ForestHall": (lambda h: forest_house(h, 4, 3, (2, 2, 9), "hall"), False, (-5, -10, 1.7)), "MushroomLogs": (mushroom_logs, False, (-2.2, -3.6, 1.6)), "SawPlace": (saw_place, False, (-2.6, -4.4, 1.9)), "ShingleBlock": (shingle_block, False, (-1.2, -2.4, 1.5)), "Mallet": (mallet, False, (-.5, -.5, .3)), "WheelSign": (wheel_sign, False, (-1.6, -3.4, 1.6)),
    "WoodPile": (wood_pile, False, (-1.6, -3.2, 1.5)), "SkinFrame": (skin_frame, False, (-1.6, -3.6, 1.6)),
    "Bridge": (bridge, False, (-6, -8, 2.2)), "Hokora": (hokora, False, (-1.8, -3.2, 1.6)),
    "CageLock": (cage_lock, False, (-.4, -.9, .45)), "TradeGoods": (trade_goods, False, (-2.2, -3.6, 1.8)), "CampFire": (camp_fire, False, (-1.6, -2.9, 1.6)), "CampBed": (camp_bed, False, (-2.4, -3.4, 1.5)), "Grave": (grave, False, (-1.9, -3.2, 1.6)), "Hitch": (hitch, False, (-1.8, 2.8, 1.4)),
    "SchoolGate": (school_gate, False, (-4, -7.5, 1.7)), "SchoolLeaf": (school_leaf, False, (-1.5, 3.6, 1.6)), "GateBar": (gate_bar, False, (-.9, -1.6, .5)), "SchoolWall": (school_wall, False, (-3, -4.5, 1.7)),
    "Cottage0": (lambda h: cottage(h, 4, True, (9, 4, 2)), True, (-5, -12, 1.7)), "Cottage1": (lambda h: cottage(h, 5, False, (2, 8, 6)), True, (6, -12, 1.7)), "Shop": (shop, False, (-4.5, -9.5, 1.7)), "Smithy": (smithy, False, (-4.5, -9.5, 1.7)), "Storehouse": (storehouse, False, (6, -9, 1.7)), "Barn": (barn, False, (-4, -9, 1.7)),
    "PracticeHouse": (practice_house, False, (-3.5, -8, 1.8)), "StrawMan": (straw_man, False, (-1.2, -2.6, 1.5)), "Bokken": (bokken, False, (-.9, -.9, .5)),
    "WinderCrank": (winder_crank, False, (-.9, -1.1, .6)), "WinderShaft": (winder_shaft, False, (-1.6, -2.4, 1.2)), "WinderTable": (winder_table, False, (-.6, -.9, .7)), "WinderWeight": (winder_weight, False, (-.7, -1.0, .1)), "WinderRope": (winder_rope, False, (-.7, -1.0, .1)),
    "Well": (well, False, (-3, -4.5, 1.7)), "VillageGate": (gate, False, (-3.5, -7, 1.7)), "BrushFence": (brush_fence, False, (-1.5, -3, 1.5)), "StrawRack": (rack, False, (-2.5, -4.5, 1.6)), "Cart": (cart, False, (-3, -3.5, 1.7)), "CapsizedCart": (capsized_cart, False, (-1.9, 4.6, 1.5)), "SpilledLoad": (spilled_load, False, (-3.4, 4.2, 1.6)), "Crops": (crops, False, (-1.5, -3, 1.5)),
    "Stall": (stall, False, (-1.5, -3, 1.5)), "Bench": (bench, False, (-1.6, -2.6, 1.3)), "TeaBowl": (tea_bowl, False, (-.2, -.3, .2)), "Hammer": (hammer, False, (-.5, -.5, .3)),
    "Token": (token, False, (-.06, -.08, .1)), "RedCloth": (red_cloth, False, (-1.5, -3, 1.5)), "WrappedStick": (wrapped_stick, False, (-.4, -.7, .5)),
    "CageCart": (cage_cart, False, (-2.2, -3.4, 1.9)), "CageDoor": (cage_door, False, (-.6, -2.2, 1.2)), "CageKey": (cage_key, False, (-.1, -.25, .2)), "Mugwort": (mugwort, False, (-.7, -1.5, 1.2)),
}
if __name__ == "__main__":
    for name in M.ARGS[2:] or THINGS:
        build, thatched, eye = THINGS[name]; publish(name, build, thatched=thatched)
        if M.ARGS[1] != "-": picture(f"{M.ARGS[1]}/v_{name}.png", eye, (0, 0, 2.2 if name in ("Cottage0", "Cottage1", "Shop", "Smithy", "Storehouse", "Barn", "PracticeHouse", "BurnerHut", "HunterHut", "RuinedHouse", "ForestHouse0", "ForestHouse1", "ForestHall", "VillageGate", "SchoolGate", "TollGate") else .35 if name in ("CageLock", "TradeGoods", "CampFire", "CampBed", "Hitch", "GateBar") else .3 if name == "FallenTrunk" else .0 if name in ("SmallSandal", "Hoe", "Bokken", "CoinString", "StrongboxLid", "KeepBox", "KeepBoxLid", "Keepsakes") else .9))
