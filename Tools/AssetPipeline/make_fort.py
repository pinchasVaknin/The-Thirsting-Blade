"""Builds the ruined fort of Raizo: walls of stone in lengths of eight metres, their corners, the plaster walls on top, gates, towers, the hall and the keep.
Everything is made with the tools of make_house.py and make_village.py. What a wall holds back lies behind it (+y); its face leans and looks to -y. Where each stands: FortPlan (Core), FortPlace (Editor).
Usage: blender -b --factory-startup -P make_fort.py -- <Assets/Game/Art> <folder for pictures or -> [names...]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_village as W
W_ = W  # W is a width in most of what is built here
import make_house as M
from make_village import Gable, gable_roof, wheel, bale, barrel, sack, straw_sheaf
from make_house import V, uneven, publish, picture

M.TILE.update(castle_stone=(4, 4), charred=(.9, 1.7), banner=(1, 1))
LONG, HIGH, LEAN, DEEP = 8.0, 6.3, 1.7, 1.7                  # a length of wall: how long, how high, how far its foot stands out, how thick its flat top
def lean(t): return LEAN * t ** 1.45                          # t: 0 at the top, 1 at the foot. Steep above, spreading below, as they built them
UP = V((0, 0, 1))

def damp(h, p):
    wet = M.noise.noise(p * .5 + h.weather)
    if getattr(h, "goes_on", False): k = p.x / LONG + .5; wet = wet * (1 - k) + M.noise.noise((p - V((LONG, 0, 0))) * .5 + h.weather) * k # the same at both ends, or one sees where two lengths meet
    return min(1, max(0, .30 + wet * 1.1 + (p.z < -3) * .15))

# ---------------------------------------------------------------- stone
def face_of(h, at, u0, u1, n, m, out, rough=True):
    """A leaning face. at(u, t): the point; out(t): which way it looks."""
    for i in range(n):
        for j in range(m):
            q = []; uv = []
            for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                u, t = a / n, b / m; p = at(u, t); w = out(t)
                if rough and 0 < a < n and 0 < b < m: p = p + w * (M.noise.noise(p * .9 + h.weather) * .14 + M.noise.noise(p * 2.3) * .06)
                q.append(p); uv.append(((u0(t) + (u1(t) - u0(t)) * u) / 4, -t * HIGH * 1.04 / 4))
            h.face(q, [out(t) for t in (j / m, j / m, (j + 1) / m, (j + 1) / m)], uv, "castle_stone", [damp(h, p) for p in q])

def slant(t): return V((0, -1, 1.45 * LEAN / HIGH * max(t, .02) ** .45)).normalized()

def fort_stone(h):
    h.weather = V((4, 2, 7)); h.goes_on = True; n, m = ((10, 8), (4, 4), (1, 3))[h.version]; x = LONG / 2
    face_of(h, lambda u, t: V((-x + LONG * u, -lean(t), -HIGH * t)), lambda t: -x, lambda t: x, n, m, slant, h.near)
    k = 8 if h.near else 1
    for i in range(k):
        a, b = -x + LONG * i / k, -x + LONG * (i + 1) / k
        q = [V((a, 0, 0)), V((b, 0, 0)), V((b, DEEP, 0)), V((a, DEEP, 0))]; h.face(q, [UP] * 4, [(p.x / 4, p.y / 4) for p in q], "castle_stone", [.6] * 4)
        q = [V((a, DEEP, 0)), V((b, DEEP, 0)), V((b, DEEP, -1.2)), V((a, DEEP, -1.2))]; h.face(q, [(0, 1, 0)] * 4, [(p.x / 4, p.z / 4) for p in q], "castle_stone", [.4] * 4)
    h.stop((-x, 0, -HIGH), (x, DEEP, 0)); h.lids.append([V((-x, -LEAN, -HIGH)), V((x, -LEAN, -HIGH)), V((x, 0, 0)), V((-x, 0, 0))])

def fort_corner(h):
    """Where two walls meet, its top at the origin: one runs along +x and looks to -y, the other along +y and looks to -x. Long stones lie across each other on the edge."""
    h.weather = V((1, 6, 3)); n, m = ((10, 8), (4, 4), (1, 3))[h.version]; turn = lambda p: V((p.y, p.x, p.z))
    for flip in (False, True):
        f = turn if flip else (lambda p: p)
        face_of(h, lambda u, t: f(V((-lean(t) + (LONG + lean(t)) * u, -lean(t), -HIGH * t))), lambda t: -lean(t), lambda t: LONG, n, m, lambda t: f(slant(t)), h.near)
        rows = 9
        for r in range(rows if h.version < 2 else 0):
            t0, t1 = (r + .04) / rows, (r + .96) / rows; long = 1.55 if (r % 2 == 0) == flip else .80; o = .055
            at = lambda u, t: f(V((-lean(t) - o + long * u, -lean(t) - o, -HIGH * t)))
            q = [at(0, t0), at(1, t0), at(1, t1), at(0, t1)]; w = f(slant((t0 + t1) / 2)); k = r * .37 + flip * .2
            h.face(q, [w] * 4, [(k, 0), (k + long / 1.6, 0), (k + long / 1.6, .42), (k, .42)], "footing", [damp(h, p) * .6 for p in q])
            for a, b in ((0, 1), (1, 2), (2, 3)):
                inwards = f(V((0, o + .03, 0))); e = [q[a], q[b], q[b] + inwards, q[a] + inwards]; mid = (q[0] + q[2]) / 2; h.face(e, [(q[a] + q[b]) / 2 - mid] * 4, [(0, 0), (.3, 0), (.3, .05), (0, .05)], "footing")
    top = [V((0, 0, 0)), V((LONG, 0, 0)), V((LONG, DEEP, 0)), V((DEEP, DEEP, 0)), V((DEEP, LONG, 0)), V((0, LONG, 0))]
    for q in ([top[0], top[1], top[2], V((0, DEEP, 0))], [V((0, DEEP, 0)), top[3], top[4], top[5]]): h.face(q, [UP] * 4, [(p.x / 4, p.y / 4) for p in q], "castle_stone", [.6] * 4)
    for q, w in (([V((DEEP, DEEP, 0)), top[2], top[2] - UP * 1.2, V((DEEP, DEEP, -1.2))], (0, 1, 0)), ([V((DEEP, DEEP, 0)), top[4], top[4] - UP * 1.2, V((DEEP, DEEP, -1.2))], (1, 0, 0))): h.face(q, [w] * 4, [((p.x + p.y) / 4, p.z / 4) for p in q], "castle_stone", [.4] * 4)
    h.stop((0, 0, -HIGH), (LONG, DEEP, 0)); h.stop((0, DEEP, -HIGH), (DEEP, LONG, 0))
    h.lids.append([V((-LEAN, -LEAN, -HIGH)), V((LONG, -LEAN, -HIGH)), V((LONG, 0, 0)), V((0, 0, 0))]); h.lids.append([V((0, 0, 0)), V((0, LONG, 0)), V((-LEAN, LONG, -HIGH)), V((-LEAN, -LEAN, -HIGH))])

# ---------------------------------------------------------------- the walls on top
MID = .62                                                     # how far behind the edge the plaster wall stands
def strip(h, x0, x1, z0, z1, y0, y1, mat, skip="z", grain=None): h.box((x0, MID + y0, z0), (x1, MID + y1, z1), mat, skip=skip, grain=grain)

def whole(h, x0, x1):
    """White plaster over clay, black boards below, a little roof of tiles. Holes to shoot through."""
    strip(h, x0, x1, 0, 1.98, -.15, .15, "lime"); strip(h, x0, x1, .06, .84, -.185, -.15, "dark_boards", "zY", 2)
    if h.version < 2:
        h.beam((x0, MID - .18, .87), (x1, MID - .18, .87), .07, .09); n = max(1, round((x1 - x0) / 2))
        for i in range(n + 1): x = x0 + (x1 - x0) * i / n; h.beam((x, MID + .19, 0), (x, MID + .19, 1.95), .15, .13, up=V((0, 1, 0))); h.beam((x, MID + 1.0, -.02), (x, MID + .22, 1.35), .11)
        for i in range(n):
            x = x0 + (x1 - x0) * (i + .5) / n; s = .12 if i % 2 else .09; tall = .30 if i % 2 else .18
            for y, w in ((-.152, -1), (.152, 1)): h.face([V((x + a * s, MID + y, 1.28 + b * tall)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, w, 0)] * 4, [(0, 0)] * 4, "charcoal")
    roof_on(h, x0, x1)
    h.stop((x0, MID - .2, 0), (x1, MID + .2, 2.35))

def roof_on(h, x0, x1): h.shift = V((0, MID, 0)); gable_roof(h, Gable(x0 - .02, x1 + .02, .15, 2.02, .55, .34, .06), "roof_tiles"); h.shift = V()

def torn(h, x0, x1, z0, z1, n, seed):
    """Clay whose plaster has come off, its top broken."""
    top = [z0 + (z1 - z0) * (i / n) ** 1.3 + (M.noise.noise(V((i * .83, seed, 0))) * .55 if 0 < i < n else 0) for i in range(n + 1)]; top = [max(.25, t) for t in top]
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        for y, w in ((-.13, -1), (.13, 1)): q = [V((a, MID + y, 0)), V((b, MID + y, 0)), V((b, MID + y, top[i + 1])), V((a, MID + y, top[i]))]; h.face(q, [(0, w, 0)] * 4, [(p.x / 1.7, p.z / 1.7) for p in q], "clay")
        q = [V((a, MID - .13, top[i])), V((b, MID - .13, top[i + 1])), V((b, MID + .13, top[i + 1])), V((a, MID + .13, top[i]))]; h.face(q, [UP] * 4, [(p.x / 1.7, p.y / 1.7) for p in q], "clay", [.5] * 4); h.stop((a, MID - .13, 0), (b, MID + .13, max(.25, min(top[i], top[i + 1]))))

def rubble(h, x0, x1, count, y0=1.0, y1=2.9, z=-.6):
    for i in range(count if h.near else count // 3 if h.version == 1 else 0):
        x, y, r = h.rng.uniform(x0, x1), h.rng.uniform(y0, y1), h.rng.uniform(.06, .22); h.turned((x, y, z), [(r, -.05), (r * .95, r * .4), (r * .55, r * .75), (0, r * .8)], "clay" if i % 3 else "tile_edge", 6)

def fort_wall(h): h.weather = V((2, 9, 4)); whole(h, -LONG / 2, LONG / 2)

def fort_wall_broken(h):
    """A third still stands as it was; then bare clay, falling away to nothing."""
    h.weather = V((7, 1, 4)); whole(h, -LONG / 2, -1.3); torn(h, -1.3, 2.9, 1.9, .35, 9 if h.version < 2 else 3, 3.3); rubble(h, -1.6, 3.6, 26)
    if h.version < 2:
        for x, top in ((-.1, 2.1), (1.4, 1.5), (2.9, 1.9)): h.beam((x, MID, 0), (x + .05, MID + .04, top), .14, up=V((0, 1, 0)))

def fort_wall_burnt(h):
    """Only posts are left, black from the fire, and the clay between two of them."""
    h.weather = V((3, 3, 8)); xs = (-3.9, -2.0, 0, 2.0, 3.9)
    for i, x in enumerate(xs):
        top = (2.0, 1.1, 1.9, .6, 2.1)[i]; h.beam((x, MID, -.02), (x + .06 * (i % 3 - 1), MID + .05 * (i % 2), top), .16, mat="charred", up=V((0, 1, 0))); h.stop((x - .08, MID - .08, 0), (x + .08, MID + .08, top))
    h.beam((-3.9, MID, 1.9), (-2.3, MID + .05, 1.15), .13, .15, mat="charred"); h.beam((.1, MID + .05, 1.75), (2.3, MID + 1.2, -.5), .13, .15, mat="charred"); torn(h, -2.0, 0, 1.5, .5, 5 if h.version < 2 else 2, 8.1); rubble(h, -3.8, 3.8, 20)

# ---------------------------------------------------------------- big roofs
def skirt(h, inner, outer, z, rise, mat="roof_tiles", x_from=None, x_to=None):
    """A roof round a storey: from (half width, half depth) inside to outside, falling by rise, its corners turned up. x_from, x_to: only the part between."""
    (a, b), (c, d) = inner, outer; su, sv = M.TILE[mat]; k = 5 if h.near else 1; n = 14 if h.near else 4 if h.version == 1 else 2; lo_x, hi_x = x_from if x_from is not None else -99, x_to if x_to is not None else 99
    for side in range(4):
        along, deep, al, dl = (a, b, c, d) if side % 2 == 0 else (b, a, d, c); s = 1 if side > 1 else -1
        def at(u, t, low=0):
            l = along + (al - along) * t; x = -l + 2 * l * u; y = s * (deep + (dl - deep) * t); z_ = z - rise * (1.18 * t - .18 * t * t) + .42 * t ** 2 * abs(2 * u - 1) ** 5 - low; return V((x, y, z_)) if side % 2 == 0 else V((y, x, z_))
        way = V((0, s * rise, dl - deep)).normalized() if side % 2 == 0 else V((s * rise, 0, dl - deep)).normalized(); long = math.hypot(dl - deep, rise)
        for i in range(n):
            for j in range(k):
                c4 = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); q = [at(p / n, r / k) for p, r in c4]; mid = sum(q, V()) / 4
                if not lo_x < mid.x < hi_x: continue
                uv = [((-al + 2 * al * p / n) / su, -long * r / k / sv) for p, r in c4]; h.face(q, [way] * 4, uv, mat, [min(1, max(0, .05 + M.noise.noise(p * .7 + h.weather) * .5)) for p in q])
                low = [at(p / n, r / k, .13) for p, r in c4]; h.face(low, [-way] * 4, [(v.x, v.y / 1.7) for v in low], "boards")
                if j == k - 1: e = [at(i / n, 1), at((i + 1) / n, 1), at((i + 1) / n, 1, .15), at(i / n, 1, .15)]; h.face(e, [V((0, s, 0)) if side % 2 == 0 else V((s, 0, 0))] * 4, [(0, 0)] * 4, "tile_edge")
        if h.version < 2:
            for u in (0, 1):
                p0, p1 = at(u, 0), at(u, 1)
                if lo_x < (p0.x + p1.x) / 2 < hi_x and side % 2 == 0: h.pole([p0 + UP * .05, at(u, .5) + UP * .05, p1 + UP * .08], [.10, .10, .12], "tile_edge", 6)
            if h.near:
                for i in range(m := round(2 * al / .6)):  # the ends of the rafters
                    u = (i + .5) / m; p0, p1 = at(u, .05, .2), at(u, .96, .2)
                    if lo_x < (p0.x + p1.x) / 2 < hi_x: h.beam(p0, p1, .08, .10, soft=0)

def storey(h, a, b, z0, z1, x0=None, x1=None, windows=True, door=None):
    """Four walls: black boards below, white plaster above, windows with bars. x0..x1: how much of its width still has them. door: (from, to, how high), an opening in front; then there is a room behind it."""
    x0, x1 = -a if x0 is None else x0, a if x1 is None else x1; cut = z0 + (z1 - z0) * .42
    if door: fronts = ((-b, -1, x0, door[0]), (-b, -1, door[1], x1), (b, 1, x0, x1)); h.box((door[0], -b, door[2]), (door[1], -b + .16, z1), "lime", skip="xX"); h.stop((door[0], -b - .05, door[2]), (door[1], -b + .2, z1))
    else: fronts = ((-b, -1, x0, x1), (b, 1, x0, x1))
    left, right = x0, x1
    for y, w, x0, x1 in fronts:
        if door: h.stop((x0, min(y + .05 * w, y - .2 * w), z0), (x1, max(y + .05 * w, y - .2 * w), z1))
        o = .04 * w; h.box((x0, min(y, y - .16 * w), cut), (x1, max(y, y - .16 * w), z1), "lime", skip="zZ"); h.box((x0, min(y + o, y - .16 * w), z0), (x1, max(y + o, y - .16 * w), cut), "dark_boards", skip="z", grain=2)
        if h.version < 2: h.beam((x0, y + o, cut), (x1, y + o, cut), .10, .12)
        if windows:
            n = max(1, int((x1 - x0) / 2.6))
            for i in range(n):
                x = x0 + (x1 - x0) * (i + .5) / n; z = cut + (z1 - cut) * .42; wide, tall = .48, min(.42, (z1 - cut) * .30)
                h.face([V((x + p * wide, y + .006 * w, z + q * tall)) for p, q in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, w, 0)] * 4, [(0, 0)] * 4, "charcoal")
                if h.version < 2: [h.beam((x + k * wide / 2.5, y + .03 * w, z - tall), (x + k * wide / 2.5, y + .03 * w, z + tall), .07, up=V((0, 1, 0)), soft=0) for k in (-2, -1, 0, 1, 2)]; [h.beam((x - wide - .06, y + .03 * w, z + s * tall), (x + wide + .06, y + .03 * w, z + s * tall), .10, .09, soft=0) for s in (-1, 1)]
    x0, x1 = left, right
    for x, w, there in ((-a, -1, x0 <= -a), (a, 1, x1 >= a)):
        if there and door: h.stop((min(x + .05 * w, x - .2 * w), -b, z0), (max(x + .05 * w, x - .2 * w), b, z1))
        if there: o = .04 * w; h.box((min(x, x - .16 * w), -b, cut), (max(x, x - .16 * w), b, z1), "lime", skip="zZ"); h.box((min(x + o, x - .16 * w), -b, z0), (max(x + o, x - .16 * w), b, cut), "dark_boards", skip="z", grain=2)
    if not door: h.stop((x0, -b, z0), (x1, b, z1))

def crown(h, a, b, z, over=1.15, pitch=.62, x0=None, x1=None):
    """The roof on top: a skirt, and a gable with white ends standing on it."""
    skirt(h, (a * .72, b * .55), (a + over, b + over), z + .95, 1.15, x_from=x0, x_to=x1); l, r = -a * .78 if x0 is None else x0, a * .78 if x1 is None else x1
    g = Gable(l, r, b * .50, z + .92, pitch, b * .12, .10); gable_roof(h, g, "roof_tiles")
    for x, w in ((l + .25, -1), (r - .25, 1)): q = [V((x, -b * .5, z + .7)), V((x, b * .5, z + .7)), V((x, 0, g.under(0)))]; h.face(q, [(w, 0, 0)] * 3, [(p.y / 2.4, p.z / 2.4) for p in q], "lime")
    return g

def burnt_frame(h, xs, ys, z0, tops, tie=True):
    """What fire leaves of a storey: posts of different heights and a few beams between them."""
    at = {}
    for i, x in enumerate(xs):
        for j, y in enumerate(ys):
            t = tops[(i * len(ys) + j) % len(tops)]
            if t <= 0: continue
            at[i, j] = p = V((x + h.rng.uniform(-.1, .1), y + h.rng.uniform(-.1, .1), z0 + t)); h.beam((x, y, z0 - .1), p, .22, mat="charred", up=V((0, 1, 0))); h.stop((x - .12, y - .12, z0), (x + .12, y + .12, z0 + t))
    if tie:
        for (i, j), p in at.items():
            for q in ((i + 1, j), (i, j + 1)):
                if q in at and abs(at[q].z - p.z) < 1.3 and (i + j * 2) % 3: h.beam(p - UP * .1, at[q] - UP * .1, .18, .22, mat="charred")

# ---------------------------------------------------------------- towers
def plinth(h, a, b, z0, z1, spread=.0): h.box((-a, -b, z0), (a, b, z1), "castle_stone", skip="z", grain=0); h.stop((-a, -b, z0), (a, b, z1))

def fort_tower(h):
    """Two storeys over the corner of a wall. Its middle is the origin, z = 0 the top of the stone."""
    h.weather = V((8, 2, 2)); plinth(h, 3.5, 3.5, -1.2, .12); storey(h, 3.4, 3.4, .12, 3.3); skirt(h, (2.6, 2.6), (4.5, 4.5), 4.15, 1.05); storey(h, 2.55, 2.55, 3.6, 6.3); crown(h, 2.55, 2.55, 6.25)

def fort_tower_burnt(h):
    h.weather = V((2, 5, 9)); plinth(h, 3.5, 3.5, -1.2, .12); burnt_frame(h, (-3.2, -1.1, 1.1, 3.2), (-3.2, 0, 3.2), .12, (3.2, 2.9, 3.4, 1.2, 0, 2.6, .6, 0, 3.1, 2.2, 1.6, .8))
    h.beam((-3.1, -3.0, 3.3), (1.4, 1.0, .2), .2, .24, mat="charred"); h.beam((1.0, 3.0, 2.9), (3.6, -1.6, .2), .18, .22, mat="charred"); h.shift = V((0, -MID, .72)); rubble(h, -2.8, 2.8, 40, -2.2, 3.4); h.shift = V()

def fort_keep(h):
    """The keep: three storeys on a base of its own. Fire took its right side and most of the top. What is left of the ground floor is one great room: here Raizo sits, by a fire sunk into the floor."""
    h.weather = V((3, 7, 5)); base = 3.6; n, m = ((12, 5), (6, 3), (2, 2))[h.version]; A, B = 9.0, 7.2
    for side in range(4):
        al, de = (A, B) if side % 2 == 0 else (B, A); s = 1 if side > 1 else -1; f = (lambda p, s=s: V((p.x, -s * p.y, p.z))) if side % 2 == 0 else (lambda p, s=s: V((-s * p.y, p.x, p.z))); o = lambda t: 1.3 * t ** 1.4
        face_of(h, lambda u, t: f(V((-(al + o(t)) + 2 * (al + o(t)) * u, -(de + o(t)), base - (base + .8) * t))), lambda t: -al - o(t), lambda t: al + o(t), n, m, lambda t: f(V((0, -1, .4 * max(t, .05) ** .4)).normalized()), h.near)
        c = [f(V((-(al + 1.3), -(de + 1.3), -.8))), f(V((al + 1.3, -(de + 1.3), -.8))), f(V((al, -de, base))), f(V((-al, -de, base)))]; w = (c[1] - c[0]).cross(c[2] - c[0]); h.lids.append(c if w.dot(f(V((0, -1, 0)))) > 0 else c[::-1])
    q = [V((-A, -B, base)), V((A, -B, base)), V((A, B, base)), V((-A, B, base))]; h.face(q, [UP] * 4, [(p.x / 4, p.y / 4) for p in q], "castle_stone", [.5] * 4); h.stop((-A, -B, base - .3), (A, B, base))
    storey(h, 8.0, 6.2, base, base + 3.7, x1=4.2, door=(*DOOR[:2], base + DOOR[2])); skirt(h, (6.5, 4.8), (9.4, 7.6), base + 4.7, 1.25, x_to=4.0); storey(h, 6.4, 4.7, base + 4.0, base + 7.3, x1=2.6); skirt(h, (4.5, 3.3), (7.5, 5.8), base + 8.2, 1.15, x_to=2.0)
    storey(h, 4.4, 3.2, base + 7.5, base + 10.3, x1=.4); crown(h, 4.4, 3.2, base + 10.2, x1=.3)
    for z0, xs, ys, tops in ((base, (4.4, 6.2, 7.9), (-6.1, -2, 2, 6.1), (3.7, 3.7, 3.7, 3.7, 2.1, 0, 2.9, 3.4, .9, 1.8, 0, 2.6)), (base + 4.0, (2.9, 4.6, 6.2), (-4.6, 0, 4.6), (3.2, 2.9, 3.1, 2.3, 0, 2.8, .7, 0, 1.7)), (base + 7.5, (.7, 2.5, 4.3), (-3.1, 3.1), (2.9, 2.7, 2.2, 1.0, .5, 1.6))): burnt_frame(h, xs, ys, z0, tops)
    for a, b in (((.4, 0, base + 12.3), (4.6, -.8, base + 8.1)), ((2.3, -4.4, base + 7.2), (7.4, -6.6, base + .2)), ((4.0, 5.9, base + 3.7), (8.6, 7.0, base + .1)), ((2.4, 2, base + 7.1), (8.2, 3.5, base + 1.0))): h.beam(a, b, .24, .30, mat="charred")
    for y in (-4.6, -1.5, 1.5, 4.6): h.beam((2.4, y, base + 3.95), (4.6 + .5 * (y > 0), y, base + 3.9), .2, .26, mat="charred")
    # A stair of stone up to the door; each step low enough for a man to walk up.
    n, deep = 16, .29
    for i in range(n): front = -B - 1.3 - (n - i) * deep; h.box((-3.6, front, -.8), (-1.2, front + deep + (.0 if i < n - 1 else 1.35), (i + 1) * 3.6 / n), "footing", grain=0, skip="z"); h.stop((-3.6, front, -.8), (-1.2, -B - .2, (i + 1) * 3.6 / n))
    l, r, high = DOOR
    for x in (l, r): h.beam((x, -6.16, base), (x, -6.16, base + high + .1), .26, .30, up=V((0, 1, 0)))
    h.beam((l - .5, -6.16, base + high + .12), (r + .5, -6.16, base + high + .12), .30, .28); h.box((l, -6.36, base), (r, -6.0, base + .06), "timber", grain=0)
    # One leaf hangs open, the other has fallen and lies burnt on the ledge.
    h.box((l - 1.28, -6.44, base + .04), (l - .02, -6.36, base + high), "dark_boards", grain=2, solid=True)
    for z in (.45, 1.35, 2.2): h.beam((l - 1.26, -6.47, base + z), (l - .04, -6.47, base + z), .05, .12, mat="iron_bands" if "iron_bands" in M.TILE else "charred")
    throne(h, base)

DOOR = (-3.6, -1.2, 2.55)
def throne(h, base):
    """The room itself: 12 m by 12, dark boards, four posts as thick as a man, the floor of the storey above for a ceiling. At the back a step higher: his place under the wheel. On the right the fire took the wall, and the evening looks in."""
    A, B, x1 = 8.0, 6.2, 4.2; top = base + 3.7; fl = base + .03
    h.box((-A + .1, -B + .1, base - .02), (x1 + .5, B - .1, fl), "boards", grain=0, skip="z"); h.box((-A, -B, top - .06), (x1 + .1, B, top), "boards", grain=1); h.stop((-A, -B, top - .06), (x1, B, top + .35))
    for i in range(14 if h.version < 2 else 5):  # the boards end where the fire ended
        n = 14 if h.version < 2 else 5; w = 2 * (B - .2) / n; y = -B + .2 + i * w; h.box((x1 + .5, y, base - .02), (x1 + .8 + 1.9 * abs(M.noise.noise(V((i * .7, 1, 5)))), y + w - .02, fl), "charred", grain=0, skip="z")
    for y in (-4.1, -1.4, 1.4, 4.1): h.beam((-A + .1, y, top - .2), (x1 + .5, y, top - .2), .26, .30)
    for x in (-5.4, .9):
        h.beam((x, -B + .1, top - .46), (x, B - .1, top - .46), .30, .34, up=UP)
        for y in (-2.3, 2.5): h.beam((x, y, base), (x, y, top - .3), .40, .40, up=V((0, 1, 0)), soft=.1); h.stop((x - .2, y - .2, base), (x + .2, y + .2, top))
    # His place: a low floor of dark wood, three mats, a cloth with the wheel behind it.
    c = HEARTH_X; h.box((c - 2.6, 3.0, fl), (c + 2.6, B - .16, fl + .20), "timber", grain=0, skip="z", solid=True)
    for k in range(3): a = c - 1.38 + k * .92; q = [V((a, 3.35, fl + .215)), V((a + .91, 3.35, fl + .215)), V((a + .91, 5.17, fl + .215)), V((a, 5.17, fl + .215))]; h.face(q, [UP] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "tatami")
    n, m = (8, 8) if h.near else (3, 3); f = lambda u, t: V((c - 1.9 + 3.8 * u, B - .24 - .03 * math.sin(u * 16) * t, top - .55 - 2.1 * t - .10 * math.sin(math.pi * u) * (1 - t)))
    for i in range(n):
        for j in range(m): q = [f(a / n, b / m) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; h.face(q, [(0, -1, 0)] * 4, [(p.x, p.z) for p in q], "banner")
    h.pole([(c - 2.05, B - .24, top - .53), (c + 2.05, B - .24, top - .53)], [.024, .024], "old_bamboo", 6); k = 28 if h.near else 12; mid = V((c, B - .30, top - 1.62))
    on = lambda a, r: mid + V((math.cos(a) * r, 0, math.sin(a) * r))
    for r0, r1 in ((.60, .76), (.08, .22)): [h.face([on(2 * math.pi * i / k, r0), on(2 * math.pi * i / k, r1), on(2 * math.pi * (i + 1) / k, r1), on(2 * math.pi * (i + 1) / k, r0)], [(0, -1, 0)] * 4, [(0, 0)] * 4, "charcoal") for i in range(k)]
    for i in range(6): a = i * math.pi / 3; h.face([on(a - .35, .2), on(a - .09, .62), on(a + .09, .62), on(a + .35, .2)], [(0, -1, 0)] * 4, [(0, 0)] * 4, "charcoal")
    # The fire sunk into the floor before it, wide enough to warm a whole guard.
    h.shift = V((c, HEARTH_Y, 0)); e, g = 1.15, .62; h.box((-e, -g, fl), (e, g, fl + .035), "ash", skip="z")
    for a, b in (((-e, -g), (e, -g)), ((e, -g), (e, g)), ((e, g), (-e, g)), ((-e, g), (-e, -g))): h.beam((*a, fl + .05), (*b, fl + .05), .16, .13, mat="charred")
    for i in range(16 if h.near else 7): t = i * 2.4; r = .05 + .035 * i; p = V((math.cos(t) * r * 1.2, math.sin(t) * r * .7, fl + .07)); w = V((math.cos(t + .5), math.sin(t + .5), .2)) * .17; h.pole([p - w, p + w], [.040, .032], "ember" if i % 2 else "charcoal", 6)
    h.fires.append((V((0, 0, fl + .35)) + h.shift, 2.4)); h.fires.append((V((0, .9, fl + 1.5)) + h.shift, 1.1)); h.shift = V()
HEARTH_X, HEARTH_Y = -2.25, 1.15

# ---------------------------------------------------------------- where his men live
def fort_stable(h):
    """Four stalls under one roof of shingles, open in front: posts, a wall of boards between two horses, straw, a rail across each. The front looks to -y."""
    W_.lay(4, 3); h.weather = V((4, 8, 3)); W, n = 2.3, 4; L = -W * n / 2; F, B, top = -1.9, 1.9, 2.75; g = Gable(L - .5, -L + .5, B, top + .28, .42, .85, .06); gable_roof(h, g, "shingles", stones=True, old=.3); W_.gable_wall(h, g, top, "dark_boards")
    for i in range(n + 1):
        x = L + i * W
        for y in (F, B): h.beam((x, y, -.3), (x, y, top + .1), .17, up=V((0, 1, 0))); h.stop((x - .09, y - .09, 0), (x + .09, y + .09, top))
        h.beam((x, F - .5, top + .02), (x, B + .5, top + .02), .15, .20); h.beam((x, 0, top), (x, 0, g.under(0) - .05), .13, up=V((0, 1, 0)))
        if 0 < i < n:
            for k in range(5): h.box((x - .03, F + .1, .12 + k * .27), (x + .03, B - .05, .36 + k * .27), "boards", grain=1)
            h.stop((x - .05, F, 0), (x + .05, B, 1.5))
    for y in (F, B): h.beam((L - .3, y, top + .16), (-L + .3, y, top + .16), .16, .20)
    h.beam((L - .4, 0, g.under(0) - .1), (-L + .4, 0, g.under(0) - .1), .15, .18)
    h.box((L, B - .03, -.1), (-L, B + .04, top + .1), "dark_boards", grain=2, skip="z"); h.stop((L, B - .05, 0), (-L, B + .08, top))
    for s in (-1, 1): x = s * -L; h.box((min(x, x + .07 * s), F, -.1), (max(x, x + .07 * s), B, top + .1), "dark_boards", grain=2, skip="z"); h.stop((x - .08, F, 0), (x + .08, B, top))
    h.lids.append([V(p) for p in ((L - .5, F - .8, top + .0), (L - .5, B + .8, top + .0), (-L + .5, B + .8, top + .0), (-L + .5, F - .8, top + .0))])
    h.box((L - .1, F - .3, -.2), (-L + .1, B, .04), "earth_floor", grain=0, skip="z")
    for i in range(n):
        x = L + (i + .5) * W; h.pole([(x - W / 2, F - .11, 1.04), (x + W / 2, F - .11, 1.02)], [.042, .038], "log", 8 if h.near else 5); h.stop((x - W / 2, F - .16, .2), (x + W / 2, F - .06, 1.2))
        h.box((x - .85, B - .62, .55), (x + .85, B - .06, .60), "boards", grain=0); h.box((x - .85, B - .64, .55), (x + .85, B - .59, .88), "boards", grain=0)  # the manger
        for k in range(18 if h.near else 6): t = h.rng.uniform(0, 6.3); r = h.rng.uniform(.2, .95); straw_sheaf(h, (x + math.cos(t) * r * .8, math.sin(t) * r * 1.5, .03), (x + math.cos(t + 1.9) * r * .7, math.sin(t + 1.9) * r * 1.3, .07), .05)
        for k in range(7 if h.near else 3): a = x - .7 + k * 1.4 / (6 if h.near else 2); straw_sheaf(h, (a, B - .35, .62), (a + h.rng.uniform(-.2, .2), B - .45 + h.rng.uniform(-.1, .1), .98), .06)
    if h.version < 2: barrel(h, -L + .45, F + .3, 0, .30, .66); [straw_sheaf(h, (L - .45 - .28 * (k % 2), -.9 + k * .42, .0), (L - .28, -.85 + k * .42, 1.15), .15) for k in range(5)]; h.stop((L - .9, -1.2, 0), (L - .1, 1.0, 1.0))

def fort_tavern(h):
    """What his men made of the old guard house: two bays of earth with a plank to drink at and barrels behind it, two bays of raised floor where they play. Open to the yard (-y)."""
    L, R, F, B = W_.lay(4, 3); X, Y = M.XS, M.YS; top, K, lin = 3.05, M.KEN, W_.LINTEL; h.weather = V((7, 3, 2)); g = Gable(L - .7, R + .7, B, top + .30, .48, 1.25, .07); W_.skeleton(h, g, top); W_.gable_wall(h, g, top, "dark_boards"); gable_roof(h, g, "shingles", stones=True, old=.2)
    for i in range(4): W_.board_wall(h, 0, B, X[i], 1, .1, top, window=(.4, 1.42, 1.5, 2.1) if i == 2 else None)
    for j in range(3): W_.board_wall(h, 1, L, Y[j], -1, .1, top); W_.board_wall(h, 1, R, Y[j], 1, .1, top, window=(.4, 1.42, 1.3, 2.1) if j == 1 else None)
    s = M.Side(h, 0, F, L, -1); s.slab(0, 4 * K, lin + .15, top, "dark_boards", .035, grain=2, skip="z"); s.rail(lin + .08, .14, .16, u1=4 * K); h.stop((L, F - .05, lin), (R, F + .05, top))
    W_.sill(h, ((L - .1, B - .1), (R + .1, B + .1)), ((L - .1, F - .1), (L + .1, B)), ((R - .1, F - .1), (R + .1, B))); fl = M.FLOOR
    h.box((L, F - .1, -.1), (X[2], B, .05), "earth_floor", skip="z", solid=True); h.box((X[2], F, fl - .04), (R, B, fl), "boards", grain=0, skip="z"); h.stop((X[2], F, 0), (R, B, fl)); h.box((X[2] - .03, F, .02), (X[2], B, fl), "boards", grain=1); h.box((X[2], F - .03, .02), (R, F, fl), "boards", grain=0)
    W_.curtain(h, L + .15, X[2] - .12, F - .12, lin, .52, mat="red_cloth", parts=6)
    for a in (X[1], X[3]): h.beam((a, F, lin - .5), (a, F - .7, top - .1), .07, .09)
    if h.version == 2: return
    # The plank where she pours, barrels behind it, cups.
    y = .80; h.box((L + 1.05, y - .24, .86), (X[2] - .15, y + .24, .92), "timber", grain=0); barrel(h, L + 1.40, y, .05, .30, .80); barrel(h, X[2] - .55, y, .05, .30, .80); h.stop((L + 1.05, y - .26, 0), (X[2] - .15, y + .26, 1.0))
    for i in range(5): barrel(h, L + .45 + i * .68, B - .40, .05, .31, .66)
    for i in range(3): barrel(h, L + .80 + i * .68, B - .40, .73, .30, .62)
    h.stop((L + .1, B - .70, 0), (L + 3.5, B - .1, 1.3)); cup = [(.022, 0), (.026, .006), (.045, .028), (.048, .05), (.043, .05), (.036, .024), (0, .014)]
    jug = [(.045, 0), (.065, .03), (.066, .10), (.045, .15), (.022, .18), (.020, .21), (.030, .23), (0, .225)]
    for x, z in ((L + 1.25, .92), (L + 1.5, .92), (L + 2.35, .92)): h.turned((x, y - .05, z), cup, "bowl_glaze", 12)
    for x in (L + 1.75, L + 1.9, L + 2.7): h.turned((x, y + .07, .92), jug, "clay", 12)
    # The plank where they drink: a board on two barrels.
    tx, ty = TABLE; h.box((tx - .95, ty - .24, .62), (tx + .95, ty + .24, .67), "boards", grain=0); barrel(h, tx - .6, ty, .05, .24, .57); barrel(h, tx + .6, ty, .05, .24, .57); h.stop((tx - .95, ty - .24, 0), (tx + .95, ty + .24, .70))
    for x, yy, what in ((tx - .45, ty + .1, cup), (tx + .35, ty + .12, cup), (tx - .05, ty - .05, jug), (tx + .7, ty - .1, jug)): h.turned((x, yy, .67), what, "bowl_glaze" if what is cup else "clay", 12)
    # Where they play: two cushions, a bowl for the dice, strings of coins. A lamp in the corner.
    px, py = PLAY
    for s in (-1, 1): M.cushion(h, px, py + s * .80)
    h.box((px - .34, py - .26, fl), (px + .34, py + .26, fl + .05), "straw", grain=0); h.turned((px + .05, py, fl + .05), [(.06, 0), (.10, .03), (.11, .06), (.10, .06), (.08, .025), (0, .02)], "bowl_glaze", 14); h.turned((px - .62, py + .2, fl), jug, "clay", 12)
    for a, b in ((-.2, .12), (-.17, -.14), (.24, -.1)): h.turned((px + a, py + b, fl + .05), [(.014, 0), (.014, .035), (0, .035)], "brass" if "brass" in M.TILE else "timber", 8)
    M.lamp(h, R - .55, B - .6); h.fires[-1] = (h.fires[-1][0], 1.1); h.fires.append((V((L + 2.0, .2, 2.1)), .9))
    for i in range(3): sack(h, R - .45, F + .5 + i * .55, fl, .22, .42)
    barrel(h, L - .5, F + .5, 0, .30, .68); barrel(h, L - .5, F + 1.2, 0, .28, .62); h.stop((L - .85, F + .1, 0), (L - .1, F + 1.6, .75))
TABLE, PLAY = (-1.95, -1.55), (1.75, -.45)

def tent_cloth(h, at, n, m, mat="canvas"): W_.cloth_over(h, at, n, m, lambda v: (v.x * 1.4, (v.y + v.z) * 1.4))

def fort_tent(h):
    """A tent for two: a cloth over a ridge pole between two forked trunks, pegged down, patched; open to -y. Straw and a roll of cloth on each side."""
    h.weather = V((2, 5, 7)); W, D, top = 1.45, 1.55, 1.82
    for y in (-D, D): h.pole([(.01, y, -.3), (0, y, top + .10)], [.048, .038], "log", 8 if h.near else 5); h.pole([(0, y, top - .04), (.10, y, top + .20)], [.028, .016], "log", 5)
    h.pole([(.0, -D - .30, top + .03), (0, D + .25, top + .02)], [.040, .034], "log", 8 if h.near else 5); n, m = (10, 9) if h.near else (4, 4)
    for s in (-1, 1):
        def at(i, k, s=s): u, t = i / n, k / m; return V((s * (.02 + (W + .05) * t), -D - .12 + (2 * D + .2) * u, (top + .07) * (1 - t) + .02 - .13 * math.sin(math.pi * t) * (.55 + .45 * math.sin(math.pi * u)) + .018 * math.sin(i * 2.1 + k * 1.3 + s)))
        tent_cloth(h, at, n, m)
        for u in (0, .5, 1): y = -D - .12 + (2 * D + .2) * u; h.pole([(s * (W + .30), y, -.06), (s * (W + .20), y, .20)], [.018, .022], "log", 5); h.pole([(s * (W + .02), y, .07), (s * (W + .24), y, .13)], [.006, .006], "rope", 4)
        if h.near: p = [at(4 + a, 4 + b) + V((s * .012, 0, .012)) for a, b in ((0, 0), (1.6, .1), (1.7, 1.3), (-.1, 1.2))]; h.face(p, [(s * .7, 0, .7)] * 4, [(v.y * 3, v.z * 3) for v in p], "sack")
        h.stop((min(s * .75, s * W), -D, 0), (max(s * .75, s * W), D, .95)); h.stop((min(s * .2, s * .8), -D, .85), (max(s * .2, s * .8), D, top))
        h.box((s * .72 - .36, -1.05, -.03), (s * .72 + .36, 1.15, .08), "straw", grain=1); h.pole([(s * .72 - .24, .98, .14), (s * .72 + .24, .96, .14)], [.085, .085], "noren" if s < 0 else "red_cloth", 9 if h.near else 6)
    q = [V((-W, D + .06, 0)), V((W, D + .06, 0)), V((0, D + .06, top + .05))]
    for w in (-1, 1): h.face([p + V((0, w * .004, 0)) for p in q], [(0, w, 0)] * 3, [(p.x * 1.4, p.z * 1.4) for p in q], "canvas")
    h.stop((-W, D - .05, 0), (W, D + .1, top - .2))
    for s in (-1, 1): h.pole([(0, s * D, top + .04), (.02, s * (D + 1.25), .02)], [.007, .007], "rope", 4); h.pole([(.02, s * (D + 1.3), -.08), (.02, s * (D + 1.2), .22)], [.022, .026], "log", 5)

def fort_tent_great(h):
    """A tent for those who have been with him longer: walls of cloth as high as a man's chest, a roof over them, one side rolled up (-y). A floor of straw, a chest, a stand with a spear."""
    h.weather = V((8, 1, 4)); W, D, low, top = 2.5, 1.9, 1.55, 2.75; n, m = (14, 7) if h.near else (5, 3)
    for x in (-W + .5, W - .5): h.pole([(x, 0, -.3), (x, 0, top)], [.06, .046], "log", 9 if h.near else 5); h.stop((x - .07, -.07, 0), (x + .07, .07, top))
    h.pole([(-W + .1, 0, top + .02), (W - .1, 0, top + .03)], [.044, .04], "log", 8 if h.near else 5)
    for x in (-W, -W / 3, W / 3, W):
        for y in (-D, D): h.pole([(x, y, -.25), (x, y, low + .06)], [.032, .026], "old_bamboo", 7 if h.near else 5); h.pole([(x, y, low), (x, y * 1.55, .04)], [.006, .006], "rope", 4); h.pole([(x, y * 1.58, -.08), (x, y * 1.53, .2)], [.02, .024], "log", 5)
        h.stop((x - .04, -D - .04, 0), (x + .04, -D + .04, low))
    for s in (-1, 1):
        tent_cloth(h, lambda i, k, s=s: V(((-W - .12 + (2 * W + .24) * i / n) * (1 - .17 * (1 - k / m)), s * (D + .28) * k / m, top + .08 - (top + .08 - low + .12) * (k / m) - .10 * math.sin(math.pi * k / m) * (.6 + .4 * math.sin(i * 1.5)))), n, m)
        x = s * W; tent_cloth(h, lambda i, k, x=x: V((x + .03 * math.sin(i * 1.7), -D + 2 * D * i / n, (low + .02) * (1 - k / m))), n, m); h.stop((x - .06, -D, 0), (x + .06, D, low + .1))
        q = [V((x * .99, -D, low)), V((x * .99, D, low)), V((x * .85, 0, top + .02))]
        for w in (-1, 1): h.face([p + V((w * .004, 0, 0)) for p in q], [(w, 0, 0)] * 3, [(p.y * 1.4, p.z * 1.4) for p in q], "canvas")
    tent_cloth(h, lambda i, k: V((-W + 2 * W * i / n, D + .03 * math.sin(i * 1.7), (low + .02) * (1 - k / m))), n, m); h.stop((-W, D - .06, 0), (W, D + .06, low + .1))
    h.pole([(-W, -D - .04, low - .04), (W, -D - .04, low - .05)], [.075, .075], "canvas", 9 if h.near else 5)
    h.lids.append([V(p) for p in ((-W, -D, low + .25), (-W, D, low + .25), (W, D, low + .25), (W, -D, low + .25))])
    h.box((-W + .1, -D + .15, -.05), (W - .1, D - .1, .03), "straw", grain=0)
    for x, c in ((-1.75, "noren"), (-.55, "red_cloth"), (.65, "noren")): h.box((x - .42, -.55, .0), (x + .42, 1.5, .12), "straw", grain=1); h.box((x - .38, -.45, .11), (x + .38, .75, .16), c, grain=1); h.pole([(x - .26, 1.3, .19), (x + .26, 1.3, .19)], [.09, .09], "sack", 9 if h.near else 6)
    h.box((1.55, .55, 0), (2.25, 1.1, .46), "timber", grain=0, solid=True); h.box((1.52, .52, .46), (2.28, 1.13, .50), "dark_boards", grain=0)
    for k in range(3): h.pole([(1.62 + k * .2, 1.72, 0), (1.66 + k * .2, 1.60, 2.0)], [.018, .016], "timber", 6)

# ---------------------------------------------------------------- gates
def fort_gate(h):
    """The great gate: a house on two blocks of stone, five metres wide and high enough for a rider. The right half of the house is burnt away. z = 0: the road through it."""
    h.weather = V((6, 4, 3)); IN, OUT, D, top = 2.6, 8.0, 3.0, 4.7
    for s in (-1, 1):
        n, m = ((7, 6), (3, 3), (1, 2))[h.version]
        for w in (-1, 1): face_of(h, lambda u, t: V((s * (IN + (OUT - IN) * u), w * (D + .7 * t ** 1.4), top - (top + 3.9) * t)), lambda t: s * IN, lambda t: s * OUT, n, m, lambda t: V((0, w, .12)).normalized(), h.near)
        for x, way in ((IN, -s), (OUT, s)): q = [V((s * x, -D - .7, -3.9)), V((s * x, D + .7, -3.9)), V((s * x, D, top)), V((s * x, -D, top))]; h.face(q, [(way, 0, 0)] * 4, [(p.y / 4, p.z / 4) for p in q], "castle_stone", [.35] * 4)
        q = [V((s * IN, -D, top)), V((s * OUT, -D, top)), V((s * OUT, D, top)), V((s * IN, D, top))]; h.face(q, [UP] * 4, [(p.x / 4, p.y / 4) for p in q], "castle_stone", [.5] * 4)
        h.stop((min(s * IN, s * OUT), -D - .3, -3.9), (max(s * IN, s * OUT), D + .3, top))
        for y in (-1.5, 1.5): h.beam((s * (IN - .24), y, -.3), (s * (IN - .24), y, top - .5), .44, .44, up=V((0, 1, 0))); h.stop((s * (IN - .24) - .23, y - .23, 0), (s * (IN - .24) + .23, y + .23, top - .5))
        if h.near: [h.turned((s * (IN - .24), y, .0), [(.34, -.2), (.34, .16), (.30, .20), (0, .2)], "footing", 10) for y in (-1.5, 1.5)]
    for y in (-1.5, 1.5): h.beam((-IN - .3, y, top - .3), (IN + .3, y, top - .3), .46, .56); h.stop((-IN, y - .25, top - .6), (IN, y + .25, top + .1))
    if h.version < 2: [h.beam((-IN + .4 + i * (2 * IN - .8) / 5, -D, top + .02), (-IN + .4 + i * (2 * IN - .8) / 5, D, top + .02), .22, .24) for i in range(6)]
    h.box((-OUT + .3, -D + .2, top + .12), (.9, D - .2, top + .24), "boards", grain=0); h.stop((-OUT, -D, top), (OUT, D, top + .24)); wheel(h, 0, -1.86, top - .34, .62)
    # The house: whole on the left, black posts on the right.
    h.shift = V((-3.4, 0, 0)); storey(h, 4.3, 2.7, top + .2, top + 3.0); h.shift = V((-3.4, 0, 0)); crown(h, 4.3, 2.7, top + 2.95, over=1.05); h.shift = V()
    burnt_frame(h, (1.3, 3.4, 5.5, 7.5), (-2.6, 2.6), top, (2.9, 2.7, 2.6, 1.3, .8, 2.3, 1.7, .5)); h.beam((.9, .2, top + 3.9), (5.9, -.6, top + .3), .22, .28, mat="charred"); h.beam((1.4, 2.5, top + 2.6), (6.8, 2.9, top + .9), .18, .22, mat="charred"); h.beam((3.3, -2.6, top + 2.4), (5.6, -2.7, top + 2.1), .18, .22, mat="charred")
    # One leaf hangs open against the stone, the other has burnt off and leans there.
    def leaf(a, b, lean_=0.0, mat="dark_boards", tall=3.7, parts=7):
        a, b = V(a), V(b); d = b - a; side = V((-d.y, d.x, 0)).normalized() * (1 if a.x < 0 else -1)
        for i in range(parts):
            p, q = a + d * (i / parts + .004), a + d * ((i + 1) / parts - .004); t = tall - (h.rng.uniform(.1, 1.3) if mat == "charred" else 0); u = side * lean_
            for off, w in ((0, -1), (.10, 1)): k = [p + side * off, q + side * off, q + side * off + u + UP * t, p + side * off + u + UP * t]; h.face(k, [side * w] * 4, [(i / parts * 1.5, 0), ((i + 1) / parts * 1.5, 0), ((i + 1) / parts * 1.5, t / 1.7), (i / parts * 1.5, t / 1.7)], mat)
        for z in (.5, 1.8, 3.1) if mat != "charred" else (.5, 1.6): h.beam(a + side * (.15 + lean_ * z / tall) + UP * z, b + side * (.15 + lean_ * z / tall) + UP * z, .10, .24, mat="timber" if mat != "charred" else mat)
        lo, hi = [min(a[k], b[k]) - .15 for k in (0, 1)], [max(a[k], b[k]) + .15 for k in (0, 1)]; h.stop((*lo, 0), (*hi, tall))
    leaf((-IN + .06, 1.85, .05), (-IN + .02, 4.15, .05)); leaf((IN - .10, 4.35, 0), (IN + .2, 2.1, 0), 0.0, "charred", 2.7)

def fort_inner_gate(h):
    """Two great posts, two behind them, a roof of tiles: the gates between the yards. Their leaves are long gone."""
    h.weather = V((9, 2, 6)); X, Z = 2.35, 3.7
    for s in (-1, 1):
        x = s * X; h.beam((x, 0, -.8), (x, 0, Z + .2), .42, .42, up=V((0, 1, 0))); h.beam((x, 1.9, -.8), (x, 1.9, 2.9), .26, up=V((0, 1, 0))); h.stop((x - .22, -.22, -.5), (x + .22, .22, Z)); h.stop((x - .14, 1.76, -.5), (x + .14, 2.04, 2.9))
        for z in (1.0, 2.6): h.beam((x, -.3, z), (x, 2.05, z), .14, .22)
        h.box((x - .36, -.36, -.8), (x + .36, .36, .16), "footing", skip="z"); h.beam((x, -1.2, Z + .18), (x, 2.3, Z + .18), .2, .26); h.beam((x, 0, Z + .3), (x, 0, Z + 1.0), .2, up=V((0, 1, 0)))
    h.beam((-X - .9, 0, Z - .12), (X + .9, 0, Z - .12), .34, .48); h.stop((-X, -.2, Z - .4), (X, .2, Z + .3)); gable_roof(h, Gable(-X - 1.2, X + 1.2, 0, Z + 1.35, .62, 1.75, .10), "roof_tiles"); wheel(h, 0, -.26, Z - .1, .42)

# ---------------------------------------------------------------- the hall
def fort_hall(h):
    """Where his men eat when it rains: twenty-two metres long, open in front. Over its left half the roof still holds; over the right one the sky looks in between black beams. Floor at .5."""
    h.weather = V((1, 1, 9)); X = [-10.92 + 3.64 * i for i in range(7)]; F, B, top, fl = -6.4, 6.4, 4.3, .5; near = h.near; cut = X[3] + .6; g = Gable(X[0] - 1.5, cut, B, top + .55, .62, 1.7, .14); gable_roof(h, g, "roof_tiles")
    for i, x in enumerate(X):
        for j, y in enumerate((F, -2.13, 2.13, B)):
            burnt = x > cut; t = top if not burnt else (2.4, 4.0, 1.1, 4.1, 3.7, .9, 3.3, 2.0, 4.2, 1.4, 0, 3.6)[((i - 4) * 4 + j) % 12]
            if t <= 0 or (not burnt and j in (1, 2) and i == 1): continue
            h.beam((x, y, -.2), (x + (.08 if burnt else 0), y, t), .32 if not burnt else .28, mat="charred" if burnt else "timber", up=V((0, 1, 0))); h.stop((x - .17, y - .17, 0), (x + .17, y + .17, t))
            if near: h.box((x - .3, y - .3, -.3), (x + .3, y + .3, .12), "footing", skip="z")
    for y in (F, -2.13, 2.13, B): h.beam((X[0] - 1.3, y, top + .05), (cut, y, top + .05), .24, .34)
    for x in X[:4]:
        h.beam((x, F - .3, top + .0), (x, B + .3, top + .0), .28, .36); h.beam((x, 0, top + .1), (x, 0, g.under(0) - .1), .22, up=V((0, 1, 0)))
        if near: [h.beam((x, s * 3.3, top + .1), (x, s * 3.3, g.under(3.3) - .1), .18, up=V((0, 1, 0))) for s in (-1, 1)]
    if h.version < 2:
        for y in (-3.3, 0, 3.3): h.beam((X[0] - 1.3, y, g.under(y) - .16), (cut + (1.6 if y == 0 else .5), y, g.under(y) - .16), .2, .26)
    h.lids.append([V(p) for p in ((X[0] - .3, F - .3, top - .2), (X[0] - .3, B + .3, top - .2), (cut, B + .3, top - .2), (cut, F - .3, top - .2))])
    for a, b in (((cut, 0, g.under(0) - .3), (X[5] + .9, -1.1, fl + .1)), ((X[4], F, 3.9), (X[6], F + .5, 3.1)), ((X[3], B, top), (X[6] + .6, B - .1, 3.9)), ((X[4] + .1, 2.1, 1.1), (X[6] - .2, 4.4, fl + .1)), ((X[3], -2.13, top), (X[4] + .1, -2.1, 3.9))): h.beam(a, b, .26, .32, mat="charred")
    for k in range(10):
        p, q = [V((cut, 0, g.under(0) - .3)).lerp(V((X[5] + .9, -1.1, fl + .1)), t / 10) for t in (k, k + 1)]; h.stop((p.x, min(p.y, q.y) - .14, q.z - .16), (q.x, max(p.y, q.y) + .14, p.z + .16))
    # The floor: boards on a base of stone, torn up under the open sky. Two steps along the front.
    h.box((X[0] - .4, F - .4, -.9), (X[6] + .4, B + .4, fl - .12), "castle_stone", grain=0, skip="z"); h.stop((X[0] - .4, F - .4, -.9), (X[6] + .4, B + .4, fl))
    h.box((X[0] - .2, F - .2, fl - .05), (cut + 1.1, B + .2, fl), "boards", grain=0, skip="z")
    for i in range(22 if h.version < 2 else 8):
        n = 22 if h.version < 2 else 8; w = (B - F + .4) / n; y = F - .2 + i * w; x1 = cut + 1.1 + (X[6] + .2 - cut - 1.1) * (.25 + .75 * abs(M.noise.noise(V((i * .9, 4, 2)))) * 1.9); h.box((cut + 1.1, y + .01, fl - .05), (min(X[6] + .2, x1), y + w - .01, fl - .005), "boards" if i % 3 else "charred", grain=0, skip="z")
    for k, (z, y) in enumerate(((.17, F - 1.15), (.34, F - .78))): h.box((X[1], y, -.5), (X[4], F - .4, z), "footing", grain=0, skip="z", solid=True)
    # Walls: whole at the back and on the left, with the clay showing; half gone on the right.
    for i in range(6):
        x = X[i]; wide = 3.64; s = M.Side(h, 0, B, x, 1)
        if x < cut - 1: s.slab(0, wide, fl, 1.5, "dark_boards", .06, .05, grain=2); s.slab(0, wide, fl, top, "lime", .12, skip="z"); s.rail(1.5, .14, .12, u1=wide, out=.03); h.stop((x, B - .08, 0), (x + wide, B + .1, top))
        else: z = (1.9, .9, 1.3)[i - 3]; s.slab(0, wide * .7, fl, z, "clay", .14); h.stop((x, B - .08, 0), (x + wide * .7, B + .1, z))
    for j, y in enumerate((F, -2.13, 2.13)):
        wide = 4.27; s = M.Side(h, 1, X[0], y, -1); s.slab(0, wide, fl, 1.5, "dark_boards", .06, .05, grain=2); s.slab(0, wide, fl, top, "lime", .12, skip="z"); s.rail(1.5, .14, .12, u1=wide, out=.03); h.stop((X[0] - .1, y, 0), (X[0] + .08, y + wide, top))
        if j == 2: s = M.Side(h, 1, X[6], y, 1); s.slab(0, wide, fl, 1.2, "clay", .14); h.stop((X[6] - .08, y, 0), (X[6] + .1, y + wide, 1.2))
    q = [V((X[0], F, top)), V((X[0], F, g.under(F))), V((X[0], 0, g.under(0))), V((X[0], B, g.under(B))), V((X[0], B, top))]
    for o, w in ((-.05, -1), (.05, 1)): h.face([p + V((o, 0, 0)) for p in q], [(w, 0, 0)] * 5, [(p.y / 2.4, p.z / 2.4) for p in q], "lime")
    # The place of whoever ruled here: a step higher at the left end, two mats.
    h.box((X[0] + .1, -3.0, fl), (X[1] - .3, 3.0, fl + .22), "timber", grain=1, skip="z", solid=True)
    for k in range(2): q = [V((X[0] + .55 + k * .95, -.95, fl + .235)), V((X[0] + 1.46 + k * .95, -.95, fl + .235)), V((X[0] + 1.46 + k * .95, .87, fl + .235)), V((X[0] + .55 + k * .95, .87, fl + .235))]; h.face(q, [UP] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "tatami")
    h.shift = V((0, -MID, fl + .62)); rubble(h, cut + .5, X[6], 40, F + 1, B - .5); h.shift = V()

# ---------------------------------------------------------------- small
def fort_ruin(h):
    """A house of the soldiers after the fire: its stones, black posts, a wall that did not burn."""
    h.weather = V((5, 5, 5)); A, B = 5.4, 2.9; h.box((-A - .3, -B - .3, -.5), (A + .3, B + .3, .10), "footing", grain=0, skip="z"); h.stop((-A - .3, -B - .3, -.5), (A + .3, B + .3, .10)); h.box((-A, -B, .1), (A, B, .13), "earth_floor", skip="z", grain=0)
    burnt_frame(h, [-A + i * 2 * A / 5 for i in range(6)], (-B, B), .1, (2.7, 2.5, 1.4, 2.6, .5, 2.4, 2.2, .9, 2.6, 1.9, 1.1, 2.7)); h.shift = V((0, B - MID, .1)); torn(h, -A, .2, 2.3, .5, 9 if h.version < 2 else 3, 5.5); h.shift = V()
    for a, b in (((-A + .2, -B, 2.6), (-1.0, .4, .2)), ((2.0, B, 2.3), (4.6, -1.5, .25)), ((-3.0, 1.2, .3), (1.8, .2, .25))): h.beam(a, b, .2, .24, mat="charred")
    h.shift = V((0, 0, .72)); rubble(h, -A + .4, A - .4, 46, -B + .4, B - .4); h.shift = V()

def fort_banner(h):
    """A tall narrow flag on a pole, the wheel on it. It hangs still: there is no wind between these walls."""
    top = 6.2; h.pole([(0, 0, -.5), (.01, 0, top)], [.055, .035], "old_bamboo", 8 if h.near else 5); h.pole([(-.05, 0, top - .25), (.95, 0, top - .22)], [.022, .018], "old_bamboo", 6); h.stop((-.07, -.07, 0), (.07, .07, 2.4)); n, m = ((6, 14), (3, 5), (1, 2))[h.version]; z0, high, wide = top - .28, 4.2, .82
    f = lambda u, t: V((.05 + wide * u, .07 * math.sin(u * 5 + t * 3) * t + .03 * math.sin(t * 9) * u, z0 - high * t - .05 * u * t))
    for i in range(n):
        for j in range(m):
            c = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); q = [f(a / n, b / m) for a, b in c]
            for w in (-1, 1): h.face([p + V((0, w * .003, 0)) for p in q], [(.2 * math.cos(a), w, 0) for a, b in c], [(p.x, p.z) for p in q], "banner")
    k = 24 if h.near else 10
    for w in (-1, 1):
        def on(a, r): u, t = .5 + math.cos(a) * r / wide, .24 + math.sin(a) * r / high; return f(u, t) + V((0, w * .012, 0))
        def bow(r0, r1): [h.face([on(2 * math.pi * i / k, r0), on(2 * math.pi * i / k, r1), on(2 * math.pi * (i + 1) / k, r1), on(2 * math.pi * (i + 1) / k, r0)], [(0, w, 0)] * 4, [(0, 0)] * 4, "charcoal") for i in range(k)]
        bow(.25, .32); bow(.03, .09)
        for i in range(6): a = i * math.pi / 3; h.face([on(a - .35, .08), on(a - .09, .26), on(a + .09, .26), on(a + .35, .08)], [(0, w, 0)] * 4, [(0, 0)] * 4, "charcoal")

THINGS = {
    "FortStone": (fort_stone, (-7, -12, -1)), "FortCorner": (fort_corner, (-9, -11, 0)), "FortWall": (fort_wall, (-6, -9, 2.0)), "FortWallBroken": (fort_wall_broken, (5, -8, 2.5)), "FortWallBurnt": (fort_wall_burnt, (5, -8, 2.5)),
    "FortGate": (fort_gate, (-9, -19, 3.5)), "FortInnerGate": (fort_inner_gate, (-6, -10, 2)), "FortTower": (fort_tower, (-11, -14, 2)), "FortTowerBurnt": (fort_tower_burnt, (-9, -12, 4)),
    "FortKeep": (fort_keep, (10, -32, 4)), "FortHall": (fort_hall, (8, -21, 4.5)), "FortRuin": (fort_ruin, (7, -12, 3.5)), "FortStable": (fort_stable, (6, -10, 2.5)), "FortTavern": (fort_tavern, (-3.5, -9.5, 2.2)), "FortTent": (fort_tent, (2.5, -5.5, 1.8)), "FortTentGreat": (fort_tent_great, (3, -7, 2.0)), "FortBanner": (fort_banner, (-3, -8, 2)),
}
if __name__ == "__main__":
    for name in M.ARGS[2:] or THINGS:
        build, eye = THINGS[name]; publish(name, build)
        if M.ARGS[1] != "-": picture(f"{M.ARGS[1]}/v_{name}.png", eye, (0, 0, {"FortStone": -3, "FortCorner": -3, "FortKeep": 7, "FortGate": 4, "FortTower": 4, "FortHall": 2.5, "FortBanner": 3.5}.get(name, 1.2)))
