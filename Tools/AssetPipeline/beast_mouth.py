"""The mouth of an animal that came as one closed shell: cut open along the lips, lined with gums and palate, with teeth and a tongue. Used by import_beast.py.
Everything lies in the measure of the source, the head looks to -y and is straight, so its middle is x = 0. The lining has its own small picture (beast_mouth.png):
from lip to palate upwards, from front to throat sideways; teeth and tongue have a strip of their own."""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector as V

LINING, TOOTH, TONGUE = (0, .5), (.62, .72), (.80, .98)  # strips of the picture, bottom and top

def picture(path, save):
    """Dark lip, gum, flesh that grows dark towards the throat; ivory; a tongue with a furrow."""
    h, w = 128, 128; px = np.ones((h, w, 4), np.float32); u, v = np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h); chance = np.random.default_rng(5); grain = 1 + .10 * (chance.random((h, w)) - .5)
    t = np.clip(v / LINING[1], 0, 1)[..., None]; stops = np.array([(.10, .07, .07), (.20, .11, .11), (.52, .24, .24), (.44, .17, .17), (.30, .09, .09)]); at = np.array([0, .22, .42, .75, 1.])
    flesh = np.stack([np.interp(t[..., 0], at, stops[:, i]) for i in range(3)], -1); ridges = 1 + .13 * np.sin(u * 70) * np.clip((t[..., 0] - .55) * 4, 0, 1)
    px[..., :3] = flesh * ridges[..., None] * (1 - .86 * np.clip((u - .45) / .5, 0, 1) ** 1.2)[..., None]
    tooth = (v > .56) & (v < .76); k = np.clip((v - TOOTH[0]) / (TOOTH[1] - TOOTH[0]), 0, 1)[..., None]; ivory = (1 - k) * np.array((.66, .57, .42)) + k * np.array((.90, .87, .78)); px[tooth, :3] = ivory[tooth]
    tongue = v >= .76; k = np.clip((v - TONGUE[0]) / (TONGUE[1] - TONGUE[0]), 0, 1); c = np.array((.66, .30, .30)) * (1 - .35 * np.exp(-((k - .5) / .06) ** 2))[..., None] * (1 - .75 * np.clip((u - .5) / .5, 0, 1))[..., None]; px[tongue, :3] = c[tongue]
    px[..., :3] = np.clip(px[..., :3] * grain[..., None], 0, 1); px[..., 3] = .62; px[tooth, 3] = .7; save(px, w, h, path, True)

def height(line, y): return np.interp(y, [p[0] for p in line], [p[1] for p in line])

def cut(bm, line, wide):
    """Splits the shell along a line seen from the side, in front of its last point. Returns the vertices of the upper and of the lower lip in order, from left corner to right corner."""
    front, corner = line[0][0], line[-1][0]
    def near(): return [f for f in bm.faces if all(abs(v.co.x) < wide for v in f.verts) and min(v.co.y for v in f.verts) < corner + .004 and min(abs(v.co.z - height(line, v.co.y)) for v in f.verts) < .05]
    def slice_(co, no, faces): bmesh.ops.bisect_plane(bm, geom=list({*faces, *(e for f in faces for e in f.edges), *(v for f in faces for v in f.verts)}), dist=1e-5, plane_co=co, plane_no=no)
    for y, z in line[1:]: slice_((0, y, z), (0, 1, 0), near())
    for (y0, z0), (y1, z1) in zip(line, line[1:]):
        some = [f for f in near() if all(y0 - 2e-5 <= v.co.y <= y1 + 2e-5 for v in f.verts)]; slice_((0, y0, z0), (0, z0 - z1, y1 - y0), some)
    on = lambda v: v.co.y < corner + 2e-5 and abs(v.co.z - height(line, v.co.y)) < 3e-5 and abs(v.co.x) < wide
    # The way of the lips: from the left corner round the front to the right corner, over the skin and as near to the line as it goes (the skin has folds and ledges there).
    ends = [v for v in bm.verts if on(v) and v.co.y > corner - 2e-5]; left, right = max(ends, key=lambda v: v.co.x), min(ends, key=lambda v: v.co.x)
    far = {left: (0., None)}; todo = {left}; done = set(); edges = set()
    while right not in done:
        v = min(todo, key=lambda v: far[v][0]); todo.discard(v); done.add(v)
        for e in v.link_edges:
            o = e.other_vert(v); d = far[v][0] + e.calc_length() * (1 + 400 * abs(o.co.z - height(line, o.co.y)))
            if o.co.y < corner + 2e-5 and o not in done and (o not in far or d < far[o][0]): far[o] = (d, e); todo.add(o)
    v = right
    while far[v][1] is not None: e = far[v][1]; edges.add(e); v = e.other_vert(v)
    bmesh.ops.split_edges(bm, edges=list(edges))
    rim = {e for e in bm.edges if e.is_boundary and all(v.co.y < corner + 2e-5 and abs(v.co.x) < wide for v in e.verts)}; ways = []
    for first in [e for e in left.link_edges if e in rim]:
        way, e, v = [left], first, first.other_vert(left)
        while True:
            way.append(v)
            if v is right: break
            e = next(o for o in v.link_edges if o in rim and o is not e); v = e.other_vert(v)
        ways.append(way)
    def side(way):
        """All of the skin in front of the corner that hangs together with one lip."""
        todo = [f for v in way[1:-1] for f in v.link_faces]; mine = set(todo)
        while todo:
            for e in todo.pop().edges:
                for f in e.link_faces:
                    if f not in mine and f.calc_center_median().y < corner: mine.add(f); todo.append(f)
        return mine
    a, b = ways; A, B_ = side(a), side(b); high = lambda faces: sum(f.calc_center_median().z for f in faces) / len(faces)
    if high(A) < high(B_): a, b, A, B_ = b, a, B_, A
    print("## lips", len(a), len(b), "skin above and below", len(A), len(B_), "shared", len(A & B_)); return a, b, {v for f in B_ for v in f.verts if v is not left and v is not right}

def line_mouth(bm, uv, upper, lower, m, carry):
    """Lips have a thickness, then gum, then palate or floor; behind the corners both run into the throat. carry(vert, bone) says who carries a new vertex."""
    corner = m["line"][-1][0]; rows = {}
    for tag, loop, s in (("up", upper, 1), ("low", lower, -1)):
        front = min(v.co.y for v in loop); long = corner - front; rings = [loop]
        for k, (inward, rise) in enumerate(((.10, .10), (.24, .55), (.60, 1.), (1., .85 if s > 0 else .35))):
            ring = []
            for v in loop:
                c = v.co; deep = max(0, 1 - (corner - c.y) / (long * .30)); mid = V((0, min(max(c.y, front + long * .32), corner), c.z))
                p = c.lerp(mid, inward); p.z += s * m["deep"] * rise * (1 - .35 * deep) * (1 if s > 0 else .8); p.y += deep * (inward ** .7) * m["throat"]; p.z -= deep * inward * m["throat"] * .35
                n = bm.verts.new(p); carry(n, "Head" if s > 0 else "Jaw"); ring.append(n)
            rings.append(ring)
        rows[tag] = rings
        def at(v, k): return (min(.98, max(.02, (v.co.y - front) / (long + m["throat"]))), k / 4 * LINING[1] * .98 + .004)
        for k in range(4):
            for i in range(len(loop) - 1):
                q = [rings[k][i], rings[k][i + 1], rings[k + 1][i + 1], rings[k + 1][i]]
                if s < 0: q.reverse()
                f = bm.faces.new(q); f.material_index = 1; f.smooth = True
                for l in f.loops: l[uv].uv = at(l.vert, k + (l.vert in rings[k + 1]))
    for end in (0, -1):  # the wall behind each corner
        a, b = [r[end] for r in rows["up"]], [r[end] for r in rows["low"]]
        for k in range(4):
            q = [a[k], a[k + 1], b[k + 1], b[k]]; q = [v for i, v in enumerate(q) if v not in q[:i]]
            f = bm.faces.new(q); f.material_index = 1; f.smooth = True; f.normal_update(); c = f.calc_center_median()
            if f.normal.dot(V((0, c.y - long, c.z)) - c) < 0: f.normal_flip()
            for l in f.loops: l[uv].uv = (.74 + .05 * k, .30 + .04 * k)
    return rows

def cone(bm, uv, root, way, thick, long, bend, carry, bone, sides=6, flat=1.):
    """A tooth: bent back a little, flat ones are blades."""
    way = way.normalized(); a = way.cross(V((1, 0, 0))).normalized(); b = V((1, 0, 0)); rings = []
    for t, r in ((-.08, 1.), (.0, 1.), (.55, .62)):
        ring = []
        for i in range(sides):
            w = i / sides * math.tau; n = bm.verts.new(root + way * long * t + V((0, bend * max(0, t) ** 2, 0)) + (a * math.cos(w) * thick + b * math.sin(w) * thick * flat) * r); carry(n, bone); ring.append(n)
        rings.append(ring)
    tip = bm.verts.new(root + way * long + V((0, bend, 0))); carry(tip, bone)
    def put(vs, ts):
        f = bm.faces.new(vs); f.material_index = 1; f.smooth = True
        for l, t in zip(f.loops, ts): l[uv].uv = (.5, TOOTH[0] + (TOOTH[1] - TOOTH[0]) * t)
    for k in range(2):
        for i in range(sides): j = (i + 1) % sides; put([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], (k * .4, k * .4, k * .4 + .4, k * .4 + .4))
    for i in range(sides): put([rings[2][i], rings[2][(i + 1) % sides], tip], (.8, .8, 1))

def teeth(bm, uv, upper, lower, m, carry, detail, hidden=None):
    """upper and lower: the lips as lists of points. A canine at each side, small teeth between them, blades behind.
    hidden(point): whether a place is under the skin while the mouth is shut; a tooth that would stick out is moved in. Lower teeth stand a little inside of the upper ones and ahead of them."""
    line = m["line"]; corner = line[-1][0]
    for loop, s, bone in ((upper, -1, "Head"), (lower, 1, "Jaw")):
        front = min(p.y for p in loop); long = corner - front
        def rim(y, side):
            q = [p for p in loop if p.x * side > 0]; q.sort(key=lambda p: p.y); return float(np.interp(y, [p.y for p in q], [abs(p.x) for p in q]))
        inside = m["inside"] * (1 if s < 0 else 1.35); y0 = front + long * (m["canine"] if s < 0 else m["canine"] - .075); wide = max(.006, min(rim(y0, 1), rim(y0, -1)) - inside)
        def lip(y): return float(height(line, y)) - s * m["gum"]
        def seat(x, y, long_):
            for _ in range(40):
                if hidden is None or all(hidden(V((x, y - .10 * long_ * t, lip(y) + s * long_ * t))) for t in (-.08, .5, .8, 1)): break
                x *= .955; y += .0012
            return V((x, y, lip(y)))
        for side in (1, -1):
            cone(bm, uv, seat(side * wide, y0, m["tooth"] * (1 if s < 0 else .85) + m["gum"]), V((side * .06, -.10, s)), m["tooth"] * .24, m["tooth"] * (1 if s < 0 else .85) + m["gum"], m["tooth"] * .22, carry, bone)
            if not detail: continue
            for i in range(5):
                t = i / 4; y = y0 + long * (.17 + .47 * t); r = max(.006, min(rim(y, 1), rim(y, -1)) - inside * .9); big = m["tooth"] * (.26 + .22 * math.sin(math.pi * min(1, t * 1.1)))
                cone(bm, uv, seat(side * r, y, big + m["gum"]), V((side * .03, .0, s)), long * .050, big + m["gum"], 0, carry, bone, 5, .42)
        if detail:
            for i in range(6):
                t = (i - 2.5) / 2.5; x = t * wide * .66; y = front + (y0 - front) * (.42 + .30 * t * t) + (.002 if s > 0 else 0); cone(bm, uv, seat(x, y, m["tooth"] * .24 + m["gum"]), V((0, -.06, s)), wide * .11, m["tooth"] * .24 + m["gum"], 0, carry, bone, 4)

def tongue(bm, uv, m, carry):
    line = m["line"]; corner = line[-1][0]; front = m["front"]; n, sides = 7, 8; rings = []; a, b = corner + m["throat"] * .5, front + (corner - front) * .20
    for i in range(n):
        t = i / (n - 1); y = a + (b - a) * t; w = m["tongue"] * (1 - .30 * t) * math.sqrt(max(.02, 1 - max(0, (t - .72) / .28) ** 2)); h = w * .30; z = float(height(line, min(y, corner))) - m["deep"] * .30 - (m["throat"] * .15 if t < .1 else 0) + .10 * m["deep"] * math.sin(t * math.pi)
        ring = []
        for k in range(sides):
            c = k / sides * math.tau; v = bm.verts.new((math.cos(c) * w, y, z + math.sin(c) * h - (h * .55 * math.exp(-(math.cos(c) / .3) ** 2) if math.sin(c) > .5 else 0))); carry(v, "Tongue" if t > .55 else "Jaw", min(1, abs(t - .55) * 5 + .5)); ring.append(v)
        rings.append(ring)
    for i in range(n - 1):
        for k in range(sides):
            j = (k + 1) % sides; f = bm.faces.new([rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]]); f.material_index = 1; f.smooth = True
            for l, (r, q) in zip(f.loops, ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))): l[uv].uv = (.92 * (1 - r / (n - 1)) + .02, TONGUE[0] + (TONGUE[1] - TONGUE[0]) * (.5 + .5 * math.cos(q / sides * math.tau)))
    f = bm.faces.new(rings[-1]); f.material_index = 1
    for l in f.loops: l[uv].uv = (.03, TONGUE[0] + .02)
