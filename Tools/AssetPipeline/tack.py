"""Saddle and bridle of the riding horse, fitted to its skin: a Japanese wooden saddle (kura) with its cloth, girth, breast cord and open stirrups, a bridle with bit rings.
Used by import_horse.py, which puts it into the same model on the same bones. Metres; the horse looks to -y, so "ahead" here is -y.
The reins are not here: they hang between the bit and the hands and are drawn by the game (Reins.cs)."""
import bpy, math
import numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

WOOD, LEATHER, CLOTH, CORD, IRON = range(5)  # strips of the picture, from the bottom
HANG, STEP = V((.235, -.055, 1.335)), V((.335, -.045, .705))  # of the left side: where the strap of the stirrup hangs, and the middle of the sole in it
FRONT, REAR = -.155, .235  # where the two arches of the saddle stand


class Tack:
    def __init__(self, body, head, muzzle):
        self.tree = BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices], [tuple(p.vertices) for p in body.data.polygons])
        self.head, self.muzzle = V(head), V(muzzle)
        self.at, self.uv, self.faces, self.bone = [], [], [], []  # a bone by name, or None: whatever moves the skin below

    # ------------------------------------------------ the skin of the horse
    def round(self, y, degrees, lift, middle=1.12):
        """A point on the skin at the length y of the trunk, so many degrees from straight up."""
        a = math.radians(degrees); d = V((math.sin(a), 0, math.cos(a))); c = V((0, y, middle))
        hit = self.tree.ray_cast(c + d * .5, -d)[0]  # from nearer than the legs
        return hit + d * lift

    def face(self, t, degrees, lift):
        """A point on the skin of the head: t from the poll to the muzzle, degrees from the forehead."""
        axis = (self.muzzle - self.head).normalized(); c = self.head.lerp(self.muzzle, t); up = axis.cross(V((1, 0, 0))).normalized(); up = up if up.y < 0 else -up
        a = math.radians(degrees); d = up * math.cos(a) + V((1, 0, 0)) * math.sin(a)
        hit = self.tree.ray_cast(c + d * .4, -d)[0]
        return (hit or c + d * .08) + d * lift

    # ------------------------------------------------ shapes
    def grid(self, rows, strip, bone, across=1., along=1., closed=False):
        """A sheet through rows of points; the picture runs along the rows."""
        n, m = len(self.at), len(rows[0]); far = 0
        for i, row in enumerate(rows):
            length = 0
            for j, p in enumerate(row):
                if j: length += (V(p) - V(row[j - 1])).length
                self.at.append(tuple(p)); self.uv.append((length * along * 2.2, (strip + .06 + .88 * min(1, across * i / max(1, len(rows) - 1))) / 5)); self.bone.append(bone)
        for i in range(len(rows) - 1):
            for j in range(m - 1): a = n + i * m + j; self.faces.append((a, a + 1, a + m + 1, a + m))

    def ribbon(self, line, outs, wide, thick, strip, bone, closed=False):
        """A flat band along a line: four sides, the broad one looking along "outs"."""
        L = [V(p) for p in line]; rows = [[], [], [], [], []]; n = len(L)
        for i, p in enumerate(L):
            t = (L[(i + 1) % n] - L[i - 1]) if closed else L[min(n - 1, i + 1)] - L[max(0, i - 1)]
            o = V(outs[i]).normalized(); s = t.normalized().cross(o).normalized(); w = wide[i] if hasattr(wide, "__len__") else wide
            c = [s * w / 2 + o * thick, s * -w / 2 + o * thick, s * -w / 2, s * w / 2]
            for k in range(5): rows[k].append(p + c[k % 4])
        if closed: rows = [r + r[:1] for r in rows]
        self.grid(rows, strip, bone)
        if not closed:
            for e in (0, n - 1):
                b = len(self.at)
                for k in range(4): self.at.append(tuple(rows[k][e])); self.uv.append((.1 * k, (strip + .5) / 5)); self.bone.append(bone)
                self.faces.append((b, b + 1, b + 2, b + 3) if e else (b + 3, b + 2, b + 1, b))

    def cord(self, line, r, strip, bone, closed=False, sides=6):
        L = [V(p) for p in line]; n = len(L); rows = [[] for _ in range(sides + 1)]; o = None
        for i, p in enumerate(L):
            t = ((L[(i + 1) % n] - L[i - 1]) if closed else L[min(n - 1, i + 1)] - L[max(0, i - 1)]).normalized()
            o = (V((0, 0, 1)) if abs(t.z) < .9 else V((1, 0, 0))) if o is None else o
            o = (o - t * o.dot(t)).normalized(); s = t.cross(o)
            for k in range(sides + 1): a = -k * 2 * math.pi / sides; rows[k].append(p + o * (r * math.cos(a)) + s * (r * math.sin(a)))
        if closed: rows = [r_ + r_[:1] for r_ in rows]
        self.grid(rows, strip, bone, along=1.6)

    def slab(self, outline, y, thick, lean, strip, bone, bevel=.007):
        """An arch of wood: an outline (x, z, how far in the other side of the wood is), standing across the horse. "lean" tips its top back."""
        low = min(z for _, z, *_ in outline[0]); n = len(outline[0]); mid = lambda a, b: (a[0] + (b[0] - a[0]) * bevel / .06, a[1] + (b[1] - a[1]) * bevel / .06)
        rows = []
        for inner, d in ((1, bevel), (0, bevel), (0, 0), (0, 0), (0, 0), (0, bevel), (1, bevel), (1, bevel)): rows.append((inner, d))
        depth = [0, 0, bevel, thick / 2, thick - bevel, thick, thick, 0]
        lines = []
        for (inner, d), w in zip(rows, depth):
            line = []
            for a, b in zip(outline[0], outline[1]):  # outer edge, inner edge
                p = b if inner else (mid(a, b) if d else a); line.append(V((p[0], y + w + (p[1] - low) * lean, p[1])))
            lines.append(line)
        self.grid(lines, strip, bone)

    # ------------------------------------------------ the things
    def saddle(self):
        back = lambda y: self.round(y, 0, 0).z
        # A cloth of indigo, and on it a flap of leather against the stirrup.
        for (y0, y1, wide, lift, strip) in ((-.215, .335, 62, .010, CLOTH), (-.135, .165, 98, .020, LEATHER)):
            ys = np.linspace(y0, y1, 8); rows = []
            for i, y in enumerate(ys):
                e = abs(2 * i / 7 - 1); most = wide * (1 - .10 * e ** 4); line = []
                for a in np.linspace(-most, most, 25):
                    if strip == LEATHER and abs(a) < 20: a = 20 * (1 if a >= 0 else -1) * abs(a) / 20
                    edge = 1 if i in (0, 7) or abs(abs(a) - most) < .1 else 0
                    line.append(self.round(y, a, (lift + .016 * (i < 3) * math.exp(-(a / 22) ** 2)) * (1 - .75 * edge * (abs(a) > 25))))  # over the last hair of the mane
                rows.append(line)
            self.grid(rows, strip, "Trunk")
        # Two arches of lacquered wood; the front one is higher in the middle, the rear one lies back.
        def arch(y, top, wide, foot, thick, lean, window):
            outer, inner = [], []
            for a in np.linspace(-foot, foot, 23):
                s = self.round(y, a, .022); t = a / foot; c = math.cos(t * math.pi / 2)
                h = top * (max(0, c) ** .55) * (1 - .10 * math.exp(-(t / .16) ** 2) * window) + .012
                p = self.round(y, a * wide, .022); d = V((math.sin(math.radians(a * .72)), 0, math.cos(math.radians(a * .72))))
                outer.append((p.x + d.x * h, p.z + d.z * h)); inner.append((s.x, s.z + .008 + .034 * window * max(0, c) ** 2))
            self.slab((outer, inner), y, thick, lean, WOOD, "Trunk")
        arch(FRONT, .112, 1.0, 44, .040, -.10, 1)
        arch(REAR - .035, .095, 1.0, 46, .036, .42, .6)
        # Two boards along the ribs carry the arches; the seat of leather is slung between them.
        for s in (1, -1):
            rows = []
            for a, up in ((14, .030), (14, .052), (24, .056), (36, .050), (42, .036), (42, .024)):
                rows.append([self.round(y, s * a, up) for y in np.linspace(FRONT + .03, REAR - .01, 9)][::s])
            self.grid(rows, WOOD, "Trunk")
        rows = []
        for y in np.linspace(FRONT + .034, REAR + .012, 10):
            t = (y - FRONT) / (REAR - FRONT); rise = .052 + .042 * (2 * t - 1) ** 2 + (.02 if t > .8 else 0) * (t - .8) / .2; line = []
            for a in np.linspace(-37, 37, 13):
                p = self.round(y, a, .020 + rise * (1 - .45 * (abs(a) / 37) ** 3)); line.append(p)
            rows.append(line)
        self.grid(rows, LEATHER, "Trunk", across=.98)
        # The girth, and the cord round the breast.
        loop = [self.round(-.035, a, .004) for a in np.linspace(64, 296, 30)]; outs = [(p - V((0, p.y, 1.12))) for p in loop]
        self.ribbon(loop, outs, .085, .007, CLOTH, "Trunk")
        # From the front arch, over the shoulders and round the breast.
        line = []
        for t in np.linspace(0, 1, 33):
            s = 1 - 2 * t; a = s * 90; r = math.radians(a)
            c = V((0, -.22, 1.29 - .25 * math.cos(r))); d = V((math.sin(r), -math.cos(r), 0))
            hit, n, *_ = self.tree.ray_cast(c + d * .9, -d); line.append(hit + n * .010)
        first, last = self.round(FRONT + .02, 40, .04), self.round(FRONT + .02, -40, .04)
        for _ in range(2): line = [line[0]] + [(line[i - 1] + line[i] * 2 + line[i + 1]) / 4 for i in range(1, len(line) - 1)] + [line[-1]]
        line = [p + (self.tree.find_nearest(p)[1] * max(0, .010 - (p - self.tree.find_nearest(p)[0]).dot(self.tree.find_nearest(p)[1]))) for p in line]
        n = len(self.at); self.cord([first] + line + [last], .0085, CORD, None)

    def stirrup(self, s):
        name = "StirrupL" if s > 0 else "StirrupR"; hang, step = V((HANG.x * s, HANG.y, HANG.z)), V((STEP.x * s, STEP.y, STEP.z))
        # From the heel along the sole, up before the toes and back over them to the eye of the strap.
        side = [(.125, .004), (.09, 0), (.03, 0), (-.03, 0), (-.085, .004), (-.125, .020), (-.150, .050), (-.155, .085), (-.138, .120), (-.105, .150), (-.065, .172), (-.030, .186), (-.004, .200)]
        wide = [.095, .112, .118, .120, .118, .108, .094, .078, .064, .052, .042, .034, .028]
        line = [step + V((0, y, z)) for y, z in side]; outs = []
        for i in range(len(line)):
            t = line[min(len(line) - 1, i + 1)] - line[max(0, i - 1)]; outs.append(V((0, t.z, -t.y)) if True else t)
        self.ribbon(line, outs, wide, .009, IRON, name)
        for e in (1, -1):  # a low wall on both sides of the sole
            wall = [step + V((e * (w / 2 - .004), y, z + .008)) for (y, z), w in zip(side[:8], wide[:8])]; h = [.012, .020, .022, .022, .026, .030, .028, .018]
            tops = []
            for i, p in enumerate(wall): tops.append(p + outs[i].normalized() * h[i])
            self.grid([wall, tops] if e > 0 else [tops, wall], IRON, name); self.grid([[p + V((-e * .005, 0, 0)) for p in tops], [p + V((-e * .005, 0, 0)) for p in wall]] if e > 0 else [[p + V((-e * .005, 0, 0)) for p in wall], [p + V((-e * .005, 0, 0)) for p in tops]], IRON, name)
        eye = line[-1] + V((0, 0, .004)); strap = [hang.lerp(eye, t) for t in np.linspace(0, 1, 7)]; strap = [p + V((s * .020 * math.sin(t * math.pi), 0, 0)) for p, t in zip(strap, np.linspace(0, 1, 7))]
        self.ribbon(strap, [V((s, 0, .1))] * 7, .030, .006, LEATHER, name)

    def bridle(self):
        def band(points, wide, closed=False):
            c = self.head.lerp(self.muzzle, .45); outs = []
            for p in points: q, n, *_ = self.tree.find_nearest(p); outs.append(n)
            outs = [(outs[i - 1] + outs[i] * 2 + outs[(i + 1) % len(outs)]) if closed or 0 < i < len(outs) - 1 else outs[i] for i in range(len(outs))]
            self.ribbon(points, outs, wide, .005, CORD, "Head", closed)
        self.ring = {s: self.face(.90, s * 97, .012) for s in (1, -1)}
        cheeks = [self.face(t, a, .004) for t, a in ((.86, 97), (.74, 92), (.60, 88), (.46, 86), (.32, 84), (.18, 82), (.06, 78))]
        poll = [self.face(-.09, a, .004) for a in (62, 40, 20)]; half = cheeks + poll
        band(half + [self.face(-.10, 0, .004)] + [V((-p.x, p.y, p.z)) for p in reversed(half)], .022)
        band([self.face(.62, a, .004) for a in np.linspace(0, 360, 25)[:-1]], .022, True)
        band([self.face(.155 - .035 * math.cos(math.radians(a)), a, .004) for a in np.linspace(-82, 82, 13)], .020)
        for s in (1, -1):
            c = self.ring[s]; self.cord([c + V((0, .028 * math.cos(a), .028 * math.sin(a))) for a in np.linspace(0, 2 * math.pi, 15)[:-1]], .0042, IRON, "Head", True, 5)

    def build(self, material):
        mesh = bpy.data.meshes.new("Tack"); mesh.from_pydata(self.at, [], self.faces); uv = mesh.uv_layers.new(name="UVMap")
        for l in mesh.loops: uv.data[l.index].uv = self.uv[l.vertex_index]
        mesh.materials.append(material); mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons)); mesh.set_sharp_from_angle(angle=math.radians(38))
        o = bpy.data.objects.new("Tack", mesh); bpy.context.scene.collection.objects.link(o)
        return o


def picture(path, save):
    """Five strips: lacquered wood, leather, indigo cloth, cord, iron. How smooth it is lies in the alpha."""
    n = 512; rng = np.random.default_rng(5); h = n // 5; px = np.zeros((n, n, 4), np.float32); x = np.arange(n) / n
    def noise(w, k, stretch=1):
        a = rng.random((max(2, k), max(2, int(k * w / h / stretch)))); a = np.concatenate([a, a[:, :1]], 1); yy = np.linspace(0, a.shape[0] - 1.001, h); xx = np.linspace(0, a.shape[1] - 1.001, w)
        i, j = yy.astype(int), xx.astype(int); f, g = (yy - i)[:, None], (xx - j)[None]
        return (a[i][:, j] * (1 - f) + a[i + 1][:, j] * f) * (1 - g) + (a[i][:, j + 1] * (1 - f) + a[i + 1][:, j + 1] * f) * g
    v, u = np.mgrid[0:h, 0:n]
    fine, broad = noise(n, 60), noise(n, 8)
    def put(k, rgb, light, smooth): px[k * h:(k + 1) * h, :, :3] = np.clip(np.array(rgb)[None, None] * light[..., None], 0, 1); px[k * h:(k + 1) * h, :, 3] = np.clip(smooth, 0, 1)
    grain = noise(n, 50, 14); worn = np.clip((noise(n, 14, 3) - .72) * 6, 0, 1)
    put(0, (.155, .085, .055), .75 + .45 * grain + .25 * broad, .62 - .2 * fine); px[:h, :, :3] = px[:h, :, :3] * (1 - worn[..., None] * .7) + np.array((.34, .23, .14)) * worn[..., None] * .7; px[:h, :, 3] -= worn * .3
    put(1, (.205, .125, .075), .70 + .35 * broad + .30 * fine, .34 + .12 * broad)
    weave = .85 + .15 * np.sin(u * math.pi / 2) * np.sin(v * math.pi / 2); stitch = ((v % 14) == 6) & ((u % 12) < 7)
    put(2, (.095, .125, .215), weave * (.8 + .4 * broad), .10 + 0 * fine); q = px[2 * h:3 * h]; q[stitch, :3] = (.50, .50, .47)
    twist = .55 + .45 * np.abs(np.sin((u + v * 1.0) * math.pi / 16)); put(3, (.40, .13, .085), twist * (.8 + .4 * broad), .12 + 0 * fine)
    rust = np.clip((noise(n, 12) - .6) * 4, 0, 1); put(4, (.085, .080, .080), .8 + .4 * fine, .50 - .3 * rust); px[4 * h:5 * h, :, :3] += np.array((.10, .045, .02)) * rust[..., None]
    px[5 * h:] = px[5 * h - 1:5 * h]
    return save(px, n, n, path, True)
