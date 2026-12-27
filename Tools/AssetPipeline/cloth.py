"""Gives loose cloth a net of bones of its own. A net is a tube: rows go along it (from where it is held to its free edge), columns go round it.
Every knot of the net is a bone; the game (GarmentCloth) moves the knots as real cloth and the garment, however detailed, rides on them.
Bone names tell the game everything: Cloth_<piece>_<row>_<column>, with _held at the end where the knot is sewn to the body."""
import math
from mathutils import Vector

def bone(piece, row, column, held=False): return f"Cloth_{piece}_{row:02}_{column:02}" + ("_held" if held else "")

class Net:
    def __init__(self, piece, knots, held, place, stitched=(0, 1)):
        """knots[row][column]: points. held(row, point): sewn to the body? place(point) -> (row, column), both with fractions.
        stitched: in so many rows from the top the pleats are sewn down: what is seen there, and what lies on it (a bow), follows only every so-many-th column. The cloth moves in
        broad smooth sheets; if every fold of a bow followed another pleat, it would be torn to shreds."""
        self.piece, self.knots, self.place = piece, knots, place
        n = len(knots[0]); rows, step = stitched; m = max(3, round(n / step)); self.sewn, self.breadths = rows, [round(k * n / m) for k in range(m)]
        self.names = [[bone(piece, r, c, held(r, p)) for c, p in enumerate(row)] for r, row in enumerate(knots)]
    def add_bones(self, edit, parent, outwards=None):
        """parent(row, point) -> name of the bone that carries it when it is held."""
        for r, row in enumerate(self.knots):
            for c, p in enumerate(row):
                b = edit.new(self.names[r][c]); b.head = p; b.tail = p + Vector((0, 0, .03)); b.parent = edit[parent(r, p)]
                if outwards: b.align_roll(outwards(p))  # one axis through the pleats, one across them: the game opens and closes them by scale
    def columns(self, row, j, b):
        if row >= self.sewn: return (j, 1 - b), (j + 1, b)
        n = len(self.knots[0]); c = j % n + b; c += n if c < self.breadths[0] else 0
        for low, high in zip(self.breadths, self.breadths[1:] + [self.breadths[0] + n]):
            if c <= high: return (low, (high - c) / (high - low)), (high, (c - low) / (high - low))
    def weights(self, p):
        """The four knots around a point."""
        r, c = self.place(p); rows, columns = len(self.knots), len(self.knots[0]); r = min(rows - 1.001, max(0, r)); i, j = int(r), math.floor(c); a, b = r - i, c - j; out = {}
        for row, x in ((i, 1 - a), (i + 1, a)):
            for column, y in self.columns(row, j, b): n = self.names[row][column % columns]; out[n] = out.get(n, 0) + x * y
        return out

def around_hips(surface, middle, top, hem, rows):
    """The net of a pleated skirt. Its columns run down the ridges and the valleys of the pleats that are modelled into the cloth, so in the game a pleat is
    real: a thread from ridge to valley keeps its length, and when a leg pushes, the pleat opens and gives the cloth that was folded in it.
    surface: a BVHTree of the garment. Plain cloth between two pleats gets columns too."""
    turn = 2 * math.pi; fine = 720
    def outline(z):
        out = []
        for k in range(fine):
            a = turn * k / fine; way = Vector((math.cos(a), math.sin(a), 0)); axis = Vector((middle.x, middle.y, z)); hit, within = surface.ray_cast(axis + way * 2, -way)[0], surface.ray_cast(axis, way)[0]
            if hit and within and (hit - within).length > .02: hit = within  # what stands so far off the cloth is a bow, not a pleat
            out.append(math.hypot(hit.x - middle.x, hit.y - middle.y) if hit else None)
        known = [x for x in out if x]; return [x or sum(known) / len(known) for x in out]
    def pleats(line):
        """How far every place stands out from the cloth around it."""
        wide = 18; return [line[k] - sum(line[(k + j) % fine] for j in range(-wide, wide + 1)) / (2 * wide + 1) for k in range(fine)]
    heights = [top + (hem - top) * r / (rows - 1) for r in range(rows)]; lines = [outline(z) for z in heights]; deep = [pleats(l) for l in lines]
    # Ridge, valley, ridge ... in the lower half, where the pleats are clearest.
    start = round(rows * .65); d = deep[start]; found = []
    for k in range(fine):
        near = [d[(k + j) % fine] for j in range(-5, 6)]
        if d[k] == max(near) and d[k] > 0: found.append((k, 1))
        elif d[k] == min(near) and d[k] < 0: found.append((k, -1))
    k = 0
    while len(found) > 2 and k < len(found):  # the same kind twice, or hardly a pleat: keep the clearer one
        (a, x), (b, y) = found[k], found[(k + 1) % len(found)]
        if x == y or abs(d[a] - d[b]) < .004: found.pop(k if abs(d[a]) < abs(d[b]) else (k + 1) % len(found)); k = 0
        else: k += 1
    columns = []
    for (a, x), (b, _) in zip(found, found[1:] + found[:1]):
        gap = (b - a) % fine; parts = max(1, math.ceil(gap / fine * 360 / 13)); columns.append((a, x))
        columns += [(a + gap * i / parts, 0) for i in range(1, parts)]
    n = len(columns); ways = [None] * rows; ways[start] = [k for k, _ in columns]
    for k in range(1, n):
        while ways[start][k] < ways[start][k - 1]: ways[start][k] += fine
    for r in list(range(start + 1, rows)) + list(range(start - 1, -1, -1)):  # follow every fold up to the belt and down to the hem
        before = ways[r - 1 if r > start else r + 1]; now = []
        for a, (_, kind) in zip(before, columns):
            near = range(round(a) - 5, round(a) + 6); best = max(near, key=lambda k: kind * deep[r][k % fine] - abs(k - a) * .0004) if kind else a; now.append(a + (best - a) * .6)
        for _ in range(3): now = [(now[c] * 2 + (now[c - 1] - (fine if c == 0 else 0) + before[c] - before[c - 1] + (fine if c == 0 else 0)) + (now[(c + 1) % n] + (fine if c == n - 1 else 0) - (before[(c + 1) % n] + (fine if c == n - 1 else 0) - before[c]))) / 4 for c in range(n)]
        ways[r] = now
    def far(r, a):
        k = math.floor(a); return lines[r][k % fine] * (1 - a + k) + lines[r][(k + 1) % fine] * (a - k)
    knots = [[Vector((middle.x + far(r, a) * math.cos(turn * a / fine), middle.y + far(r, a) * math.sin(turn * a / fine), z)) for a in ways[r]] for r, z in enumerate(heights)]
    print(f"## skirt: {sum(k != 0 for _, k in columns)} folds, {n} columns, {rows} rows; cloth round the hem {sum((a - b).length for a, b in zip(knots[-1], knots[-1][1:] + knots[-1][:1])):.2f} m")
    def place(p):
        row = (top - p.z) / (top - hem) * (rows - 1); i = min(rows - 2, max(0, int(row))); t = min(1, max(0, row - i)); line = [x + (y - x) * t for x, y in zip(ways[i], ways[i + 1])]
        a = math.atan2(p.y - middle.y, p.x - middle.x) % turn / turn * fine
        while a < line[0]: a += fine
        while a >= line[0] + fine: a -= fine
        for c in range(n):
            b = line[c + 1] if c + 1 < n else line[0] + fine
            if a < b: return row, c + max(0, a - line[c]) / max(1e-6, b - line[c])
        return row, 0
    return knots, place

def around_arm(points, xs, columns):
    """The net of a wide sleeve, arm along x, a row at every x of xs: each is the outline of the sleeve there, its knots evenly spaced, the first on top."""
    from mathutils.geometry import convex_hull_2d
    rows = len(xs); outlines = []
    for x in xs:
        flat = [Vector((p.y, p.z)) for p in points if abs(p.x - x) < .03]
        outlines.append([flat[i] for i in convex_hull_2d(flat)])
    def walk(outline):
        """Closed line from the top, towards the front; with the length passed at each corner."""
        area = sum(a.x * b.y - b.x * a.y for a, b in zip(outline, outline[1:] + outline[:1]))
        if area < 0: outline = outline[::-1]  # the same way round in every row
        n = len(outline); mid = (min(p.x for p in outline) + max(p.x for p in outline)) / 2; high = max(p.y for p in outline)
        best = None
        for i in range(n):  # where the vertical through the middle leaves the top
            a, b = outline[i], outline[(i + 1) % n]
            if (a.x - mid) * (b.x - mid) <= 0 and a.x != b.x:
                p = a.lerp(b, (mid - a.x) / (b.x - a.x))
                if best is None or p.y > best[1].y: best = (i, p)
        i, p = best; line = [p] + [outline[(i + 1 + k) % n] for k in range(n)] + [p]; far = [0]
        for a, b in zip(line, line[1:]): far.append(far[-1] + (b - a).length)
        return line, far
    walks = [walk(o) for o in outlines]
    def at(w, share):
        line, far = w; d = share % 1 * far[-1]
        for k in range(len(line) - 1):
            if d <= far[k + 1]: return line[k].lerp(line[k + 1], (d - far[k]) / max(1e-6, far[k + 1] - far[k]))
        return line[-1]
    knots = [[Vector((xs[r], *at(w, c / columns))) for c in range(columns)] for r, w in enumerate(walks)]
    def place(p):
        far_out = [abs(x) for x in xs]; k = min(rows - 2, max(0, sum(a <= abs(p.x) for a in far_out) - 1)); row = k + (abs(p.x) - far_out[k]) / (far_out[k + 1] - far_out[k]); line, far = walks[min(rows - 1, max(0, round(row)))]; q = Vector((p.y, p.z)); best = (9, 0)
        for k in range(len(line) - 1):
            a, d = line[k], line[k + 1] - line[k]; t = min(1, max(0, (q - a).dot(d) / max(1e-9, d.length_squared))); gap = (a + d * t - q).length
            if gap < best[0]: best = (gap, (far[k] + d.length * t) / far[-1])
        return row, best[1] * columns
    return knots, place

def put(o, index, weights):
    """Replaces every weight of one vertex."""
    for g in o.vertex_groups: g.remove([index])
    for n, w in weights.items():
        if w > .001: (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([index], w, "REPLACE")
