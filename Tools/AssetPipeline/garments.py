"""Puts the kimono and hakama of ArtSource/Clothes (made in Tripo) on one of our bodies.
They come as one closed lump each: the openings are cleared, the shape is fitted to the body, and the loose parts get nets of cloth bones (cloth.py)."""
import bpy, bmesh, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from cloth import Net, around_arm, around_hips, put
from skeleton import half

SOURCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../ArtSource/Clothes")
PRE = "mixamorig:"
SKIRT_ROWS = 13
SLEEVE_COLUMNS = 12

def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def load(name, material):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{SOURCE}/{name}/{name}.fbx")
    new = [o for o in bpy.data.objects if o not in before]; o = next(o for o in new if o.type == "MESH")
    o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity(); o.name = name.lower()
    for other in new:
        if other != o: bpy.data.objects.remove(other)
    o.data.materials.clear(); o.data.materials.append(material); o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    return o

UNFOLDED = []  # the places in the picture (three corners each) where a fold was taken out of the kimono

def lift_shadows(pixels, folds, size):
    """A fold that is no longer there must not stay behind as a painted shadow: there the cloth gets the brightness of the cloth around it, and lies flat."""
    import numpy as np
    w, h = size; mask = np.zeros((h, w), np.float32)
    for tri in UNFOLDED:
        t = np.array(tri) * (w, h); x0, y0 = np.floor(t.min(0)).astype(int); x1, y1 = np.ceil(t.max(0)).astype(int)
        if x1 - x0 > w / 8 or y1 - y0 > h / 8: continue
        x, y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); side = [(b[0] - a[0]) * (y + .5 - a[1]) - (b[1] - a[1]) * (x + .5 - a[0]) for a, b in zip(t, np.roll(t, -1, 0))]
        inside = np.all([k >= -1 for k in side], 0) | np.all([k <= 1 for k in side], 0); mask[y[inside] % h, x[inside] % w] = 1
    def blur(a, r):
        for axis in (0, 1):
            for _ in range(2):
                c = np.cumsum(np.concatenate([np.take(a, range(-r - 1, 0), axis), a, np.take(a, range(r), axis)], axis), axis); n = a.shape[axis]
                a = (np.take(c, range(2 * r + 1, 2 * r + 1 + n), axis) - np.take(c, range(n), axis)) / (2 * r + 1)
        return a
    soft = np.clip(blur(mask, 4) * 1.6, 0, 1); grey = pixels[:, :3].mean(1).reshape(h, w); low = blur(grey, 5)
    if mask.sum() < 1: return
    goal = np.median(grey[mask > 0]) * 1.1; cloth = np.median(pixels[:, :3][(mask > 0).ravel() & (grey.ravel() > goal * .9)], 0); weave = np.clip(grey / np.maximum(low, .01), .7, 1.4)
    k = (soft * np.clip((goal - low) / (goal * .35), 0, 1)).reshape(-1, 1)  # deep shadow has no colour of its own left: it is woven anew
    pixels[:, :3] = pixels[:, :3] * (1 - k) + np.clip(cloth * (goal / cloth.mean()) * weave.reshape(-1, 1), 0, 1) * k
    k = soft.reshape(-1, 1); folds[:, :3] = folds[:, :3] * (1 - k) + np.array((.5, .5, 1), np.float32) * k
    print(f"## shadows lifted on {mask.mean() * 100:.1f} % of the picture")

def save_textures(art):
    """Colour with the smoothness in its alpha, and the folds. Shared by everyone who wears the garment; the game tints them."""
    import numpy as np
    for name in ("Kimono", "Hakama"):
        colour, rough, folds = (bpy.data.images.load(f"{SOURCE}/{name}/{f}.jpg") for f in ("basecolor", "roughness", "normal"))
        size = colour.size[:]; rough.scale(*size); a, b = (np.array(i.pixels[:], dtype=np.float32).reshape(-1, 4) for i in (colour, rough))
        bumps = np.array(folds.pixels[:], dtype=np.float32).reshape(-1, 4)
        if name == "Kimono" and folds.size[:] == size: lift_shadows(a, bumps, size); folds.pixels = bumps.ravel().tolist()
        out = bpy.data.images.new(name.lower(), *size, alpha=True); a[:, 3] = np.clip(1 - b[:, 0], .02, .3); out.pixels = a.ravel().tolist(); out.file_format = "PNG"; out.filepath_raw = f"{art}/Textures/{name.lower()}.png"; out.save()
        folds.pixels[0]; folds.file_format = "PNG"; folds.filepath_raw = f"{art}/Textures/{name.lower()}_n.png"; folds.save()

def carve(o, axis_y, extra, edges):
    """Empties the opening on top (its floor and the inner walls up to the rim, where the cloth turns outwards) and drops the faces that satisfy extra(centre, normal).
    edges: planes (point, normal) where the cloth is cut off straight."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bm.faces.ensure_lookup_table()
    floor = bm.faces[BVHTree.FromBMesh(bm).ray_cast(Vector((0, axis_y, 3)), Vector((0, 0, -1)))[2]]; dead, todo = {floor}, [floor]
    while todo:
        for e in todo.pop().edges:
            for f in e.link_faces:
                c = f.calc_center_median()
                if f not in dead and f.normal.dot(Vector((c.x, c.y - axis_y, 0)).normalized()) < .12: dead.add(f); todo.append(f)
    dead |= {f for f in bm.faces if extra(f.calc_center_median(), f.normal)}
    bmesh.ops.delete(bm, geom=list(dead), context="FACES")
    for point, normal in edges: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=point, plane_no=normal, clear_outer=True)
    left, best = set(bm.verts), []
    while left:  # crumbs that hang in the air
        todo = [left.pop()]; piece = todo[:]
        while todo:
            for e in todo.pop().link_edges:
                for v in e.verts:
                    if v in left: left.remove(v); todo.append(v); piece.append(v)
        if len(piece) > len(best): best = piece
    keep = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in keep], context="VERTS")
    bm.to_mesh(o.data); bm.free()

def neighbours(o):
    near = [[] for _ in o.data.vertices]
    for e in o.data.edges: a, b = e.vertices; near[a].append(b); near[b].append(a)
    return near

def refine(o, longest):
    """Splits long threads. A triangle that reaches from one ring of the net to another cannot bend between them: it folds like cardboard and the cloth seems torn."""
    bm = bmesh.new(); bm.from_mesh(o.data); before = len(bm.faces)
    for _ in range(4):
        long = [e for e in bm.edges if e.calc_length() > longest]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(o.data); bm.free(); print(f"## {o.name}: {before} -> {len(o.data.polygons)} faces")

def relax(o, where, turns):
    """Irons out the folds that are modelled into the cloth, where the real ones are made by movement. A modelled fold opens like a mouth when the cloth is pressed together."""
    near = neighbours(o); co = [v.co.copy() for v in o.data.vertices]; how = [where(p) for p in co]
    edge, uses = set(), {}
    for f in o.data.polygons:
        for k in f.edge_keys: uses[k] = uses.get(k, 0) + 1
    for k, n in uses.items():
        if n == 1: edge.update(k)  # the rim of the cuff keeps its place
    for turn in range(turns):
        for step in (.5, -.53):  # in, and back out a little more: folds go, the tube keeps its width
            new = []
            for i, p in enumerate(co):
                if how[i] <= 0 or i in edge or not near[i]: new.append(p); continue
                new.append(p + (sum((co[j] for j in near[i]), Vector()) / len(near[i]) - p) * step * how[i])
            co = new
    for v, p in zip(o.data.vertices, co): v.co = p

def unfold(o, body, where, painted):
    """Folds that are modelled as pockets, cloth over cloth over cloth, cannot be ironed: their inside comes out as a dark hole when the arm moves. They are found by the
    second layer above or below them, and the cloth is stretched smooth from one side of the fold to the other. painted: where shadows of folds are in the picture as well."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bm.verts.ensure_lookup_table(); total = 0; uv = bm.loops.layers.uv.active
    for turn in range(3):
        tree = BVHTree.FromBMesh(bm); marked = set()
        for f in bm.faces:
            c = f.calc_center_median()
            if not where(c): continue
            hit, n, _, _ = body.find_nearest(c, .3)
            if hit is None: continue
            out = c - hit if (c - hit).dot(n) > .004 else n; out = out.normalized()
            if f.normal.dot(out) < .1 or any(tree.ray_cast(c + way * .0006, way, .022)[0] for way in (out, -out)): marked.update(f.verts)
        if not marked: break
        total += len(marked)
        for _ in range(2): marked |= {e.other_vert(v) for v in marked for e in v.link_edges}
        marked = [v for v in marked if where(v.co) and not v.is_boundary]; UNFOLDED.extend([tuple(l[uv].uv) for l in f.loops] for f in {f for v in marked for f in v.link_faces} if len(f.verts) == 3)
        for _ in range(150):
            new = [sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) for v in marked]
            for v, q in zip(marked, new): v.co = v.co.lerp(q, .8)
        bm.normal_update()
    UNFOLDED.extend([tuple(l[uv].uv) for l in f.loops] for f in bm.faces if len(f.verts) == 3 and painted(f.calc_center_median()))
    print("## unfolded", total, "last", len(marked)); bm.to_mesh(o.data); bm.free()

def snug(o, body, gap, where):
    """Lets cloth that stands off lie down on the body: over the shoulder nothing holds it up, and there it would look like a puffed sleeve."""
    near = neighbours(o); move = []
    for v in o.data.vertices:
        w = where(v.co); hit = n = None
        if w > 0: hit, n, _, _ = body.find_nearest(v.co, .12)
        off = (v.co - hit).dot(n) - gap if hit else 0; move.append(n * -off * .8 * w if off > 0 else Vector())
    for _ in range(6): move = [m * .5 + sum((move[j] for j in near[i]), Vector()) * (.5 / max(1, len(near[i]))) for i, m in enumerate(move)]
    for v, m in zip(o.data.vertices, move): v.co += m

def iron_rims(o, cuff):
    """The rim of each cuff becomes one smooth line."""
    near, uses = {}, {}
    for f in o.data.polygons:
        for k in f.edge_keys: uses[k] = uses.get(k, 0) + 1
    for (a, b), n in uses.items():
        if n == 1 and all(abs(o.data.vertices[i].co.x) > cuff - .03 for i in (a, b)): near.setdefault(a, []).append(b); near.setdefault(b, []).append(a)
    co = {i: Vector((math.copysign(cuff, o.data.vertices[i].co.x), *o.data.vertices[i].co.yz)) for i in near}
    for _ in range(20): co = {i: p.lerp(sum((co[j] for j in near[i]), Vector()) / len(near[i]), .5) for i, p in co.items()}
    for i, p in co.items(): o.data.vertices[i].co = p

def patch_hips(o):
    """The model has a flap on each hip that stands off like a wing, with no cloth behind it: a thigh that rises tears it open. It is cut out (in the measures
    of the source model) and smooth cloth is sewn in, which spans from one edge of the hole to the other and looks like the cloth below it."""
    front, back, low, high = math.radians(-16), math.radians(32), .712, .914; middle, down = -.03, 14  # angles from straight aside, seen from the middle of the belt
    whole = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()); bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active
    like = [[(l.vert.co.copy(), l[uv].uv.copy()) for l in f.loops] for f in bm.faces]
    for side in (1, -1):
        way = lambda a: Vector((side * math.cos(a), math.sin(a), 0)); at = lambda a, far, z: Vector((0, middle, z)) + way(a) * far
        angle = lambda p: math.atan2(p.y - middle, p.x * side); far = lambda p: math.hypot(p.x, p.y - middle)
        def skin(a, z):
            """How far out the garment is there."""
            hit = whole.ray_cast(at(a, 1, z), -way(a))[0]; return far(hit)
        inside = lambda p, more=0: p.x * side > 0 and front - more < angle(p) < back + more and low - more < p.z < high + more
        for point, normal in ((at(0, 0, 0), way(front).cross(Vector((0, 0, 1)))), (at(0, 0, 0), way(back).cross(Vector((0, 0, 1)))), ((0, 0, low), (0, 0, 1)), ((0, 0, high), (0, 0, 1))):  # straight edges for the hole
            faces = [f for f in bm.faces if all(v.co.x * side > .05 and v.co.z > low - .1 for v in f.verts)]
            bmesh.ops.bisect_plane(bm, geom=faces + list({e for f in faces for e in f.edges}) + list({v for f in faces for v in f.verts}), dist=1e-5, plane_co=point, plane_no=normal)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if inside(f.calc_center_median())], context="FACES")
        for v in bm.verts:  # where the strap of the flap came out from under the belt
            if v.co.x * side > 0 and front < angle(v.co) < back and high - .001 < v.co.z < high + .012: v.co = at(angle(v.co), min(far(v.co), skin(angle(v.co), high + .02) - .004), v.co.z)
        # The cloth at the four edges; the patch reaches a little under the belt and over the rest.
        # The lowest row is the edge of the hole itself, so no seam is seen there.
        edge = []
        for v in sorted({v for e in bm.edges if e.is_boundary and all(inside(v.co, .004) and abs(v.co.z - low) < .0005 for v in e.verts) for v in e.verts}, key=lambda v: angle(v.co)):
            if not edge or angle(v.co) - angle(edge[-1].co) > .004: edge.append(v)
        first, last = angle(edge[0].co), angle(edge[-1].co); us, vs = [(angle(v.co) - first) / (last - first) for v in edge], [k / down for k in range(down + 1)]; across = len(edge) - 1
        # The patch goes on under the cloth beside it, so no slit opens; farthest behind, below the belt, where the strap hid that there is no cloth.
        a_, z_ = lambda u, v=0: (front - .07 + (back - front + .14 + .33 * (1 - v)) * u) * (1 - v ** 4) + (first + (last - first) * u) * v ** 4, lambda v: high + .008 + (low - high - .008) * v
        left, right, under = [skin(a_(0, v), z_(max(v, .08))) for v in vs], [skin(a_(1, v), z_(max(v, .08))) for v in vs], [far(v.co) for v in edge]
        top = [skin(a_(u), high + .02) - .012 for u in us]; left[0], right[0] = top[0], top[-1]
        for line in (left, right):
            for _ in range(2): line[1:-1] = [(a + 2 * b + c) / 4 for a, b, c in zip(line, line[1:], line[2:])]
        corner = lambda u, v: (1 - u) * (1 - v) * top[0] + u * (1 - v) * top[-1] + (1 - u) * v * under[0] + u * v * under[-1]
        grid = [[bm.verts.new(at(a_(u, v), -.004 * (1 - v) * max(0, 1 - min(u, 1 - u) / .1) + (1 - v) * top[a] + v * under[a] + (1 - u) * left[b] + u * right[b] - corner(u, v), z_(v))) for a, u in enumerate(us)] for b, v in enumerate(vs[:-1])] + [edge]
        new = [bm.faces.new([grid[b][a], grid[b][a + 1], grid[b + 1][a + 1], grid[b + 1][a]][::-side]) for b in range(down) for a in range(across)]
        # It looks like the cloth below it, mirrored at the seam: the pattern runs on without an edge.
        turn = lambda p: at(angle(p), far(p), low - (p.z - low) * .4)
        for f in new:
            f.smooth = True; c = turn(f.calc_center_median()); axis = at(0, 0, c.z); _, _, k, _ = whole.ray_cast(axis + (c - axis).normalized(), axis - c)
            (a, ua), (b, ub), (d, ud) = like[k][:3]; e1, e2 = b - a, d - a; g11, g12, g22 = e1.dot(e1), e1.dot(e2), e2.dot(e2); det = g11 * g22 - g12 * g12
            for l in f.loops: q = turn(l.vert.co) - a; r1, r2 = q.dot(e1), q.dot(e2); l[uv].uv = ua + (ub - ua) * ((g22 * r1 - g12 * r2) / det) + (ud - ua) * ((g11 * r2 - g12 * r1) / det)
        bmesh.ops.triangulate(bm, faces=new); calm = [(v, 1 - abs(v.co.z - low) / .06) for v in bm.verts if inside(v.co, -.03 * (v.co.z > low)) or low - .06 < v.co.z <= low and v.co.x * side > 0 and front < angle(v.co) < back]
        for _ in range(12):
            for v, w in calm:
                if w > 0 and not v.is_boundary: v.co = v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), w * .6)
    bm.normal_update(); bm.to_mesh(o.data); bm.free()

def push_out(o, bodies, where):
    """Moves cloth that is inside a body, or too near, outwards. The movement is spread over the cloth, so folds and knots keep their shape."""
    near = neighbours(o); rest = [v.co.copy() for v in o.data.vertices]; move = [Vector() for _ in rest]
    for turn in range(24):
        for i, p in enumerate(rest):
            w = where(p)
            if w <= 0: continue
            for tree, gap in bodies:
                q = p + move[i]; hit, n, _, far = tree.find_nearest(q, .25)
                if hit is None: continue
                need = gap - (q - hit).dot(n)
                if 0 < need < .2: move[i] = move[i] + n * need * w
        if turn < 20:
            for _ in range(3): move = [m * .4 + sum((move[j] for j in near[i]), Vector()) * (.6 / max(1, len(near[i]))) for i, m in enumerate(move)]
    for v, p, m in zip(o.data.vertices, rest, move): v.co = p + m
    print(f"## {o.name}: pushed out by at most {max(m.length for m in move) * 100:.1f} cm")

def fit_kimono(body, J, outfit, material, waist, back, cuff, tidy):
    """Brings the kimono onto a body. tidy: mends what is wrong with the sleeves of the model; without it, it is only the thing the trousers are worn over."""
    shoulder, elbow = J("LeftArm"), J("LeftForeArm")
    kimono = load("Kimono", material("kimono"))
    carve(kimono, .03, lambda c, n: abs(c.x) > .44 and n.x * math.copysign(1, c.x) > .75 or c.z < .42,
          [((s * .478, 0, .79), (s, 0, -.1)) for s in (1, -1)])
    seam, high = .19, 1.07
    for v in kimono.data.vertices:
        x, y, z = v.co; a = abs(x); out = a * 1.10 if a < seam else seam * 1.10 + (a - seam) / (.5 - seam) * (cuff - seam * 1.10)
        v.co = Vector((math.copysign(out, x), back + y * 1.14, waist + .010 + (z - .495) * high))
    # The arm goes through the middle of its sleeve, with room around it.
    # The cloth also rests on it: a sleeve that stands high above the arm would puff up when the arm goes down.
    ends = [v.co for v in kimono.data.vertices if abs(v.co.x) > elbow.x - .05]; low, up = min(p.y for p in ends), max(p.y for p in ends); room = max(1, .15 / (up - low)); drop = max(p.z for p in ends) - (elbow.z + .060)
    for v in kimono.data.vertices:
        t = smooth(shoulder.x - .02, shoulder.x + .16, abs(v.co.x)); v.co.y += t * (elbow.y + (v.co.y - (low + up) / 2) * room - v.co.y); v.co.z -= drop * smooth(.08, shoulder.x + .06, abs(v.co.x))
        if v.co.z < elbow.z: v.co.z += (elbow.z - v.co.z) * (1 - outfit["sleeve"]) * smooth(shoulder.x + .02, shoulder.x + .16, abs(v.co.x))  # how deep the sleeves hang
    if tidy: straighten_cuffs(kimono, elbow, cuff); close_armpits(kimono, shoulder)
    # The model closes its sleeves to a narrow cuff. A cuff as tight as the arm gets caught at the elbow and stays up like a rolled sleeve: open it as wide as the sleeve is.
    def size(x):
        ring = [v.co for v in kimono.data.vertices if abs(abs(v.co.x) - x) < .03]; return max(p.y for p in ring) - min(p.y for p in ring) + max(p.z for p in ring) - min(p.z for p in ring)
    full = size(elbow.x + .02); wider = [(x, min(2, max(1, full / size(x)) * more)) for x, more in ((cuff - .12, 1), (cuff - .08, 1), (cuff - .04, 1.04), (cuff - .01, 1.1))]; print("## cuff opened", [round(k, 2) for _, k in wider])
    for v in kimono.data.vertices:
        a = abs(v.co.x)
        if a <= elbow.x + .02: continue
        points = [(elbow.x + .02, 1)] + wider; k = wider[-1][1]
        for (x0, k0), (x1, k1) in zip(points, points[1:]):
            if x0 <= a <= x1: k = k0 + (k1 - k0) * (a - x0) / (x1 - x0); break
        v.co.y = elbow.y + (v.co.y - elbow.y) * k; v.co.z = elbow.z + (v.co.z - elbow.z) * k
    push_out(kimono, [(body, .009)], lambda p: 1)
    return kimono

def straighten_cuffs(o, elbow, cuff):
    """The model ends its sleeves askew and frayed. Every thread of the forearm is drawn out until the rim is one straight ring."""
    uses = {}
    for f in o.data.polygons:
        for k in f.edge_keys: uses[k] = uses.get(k, 0) + 1
    rim = {i for k, n in uses.items() if n == 1 for i in k}
    for side in (1, -1):
        ends = [o.data.vertices[i].co.copy() for i in rim if o.data.vertices[i].co.x * side > cuff - .12]; low = min(p.z for p in ends); high = max(p.z for p in ends); steps = 12; reach = []
        for n in range(steps + 1):  # how far out the cloth goes at every height
            z = low + (high - low) * n / steps; reach.append(max(abs(p.x) for p in ends if abs(p.z - z) < (high - low) / steps * 1.5 or p in (min(ends, key=lambda q: abs(q.z - z)),)))
        for v in o.data.vertices:
            a = v.co.x * side
            if a < elbow.x + .04: continue
            t = min(steps - .001, max(0, (v.co.z - low) / (high - low) * steps)); n = int(t); end = reach[n] + (reach[n + 1] - reach[n]) * (t - n)
            v.co.x = side * (elbow.x + .04 + (a - elbow.x - .04) * (cuff + .004 - elbow.x - .04) / (end - elbow.x - .04))

def close_armpits(o, shoulder):
    """In the model the inner corner of each sleeve hangs down free beside the flank. On a raised arm that is a flap with a gap behind it, like a tear. The underside of the
    sleeve is led straight from the armpit to the elbow instead."""
    pit, far, cell = shoulder.x + .012, shoulder.x + .20, .012
    for side in (1, -1):
        mine = [v for v in o.data.vertices if v.co.x * side > pit]; low = {}
        for v in mine: k = int((v.co.x * side - pit) / cell); low[k] = min(low.get(k, 9), v.co.z)
        end = low[int((far - pit) / cell)]; start = shoulder.z - .125; top = shoulder.z - .02
        for v in mine:
            x = v.co.x * side
            if x > far or v.co.z > top: continue
            t = (x - pit) / cell - .5; k = max(0, int(t)); a, b = low[k], low.get(k + 1, low[k]); lowest = min(a, b, a + (b - a) * max(0, t - k)); goal = start + (end - start) * (x - pit) / (far - pit)
            if lowest < goal: v.co.z = top + (v.co.z - top) * (top - goal) / (top - lowest)
        # What is left of the corner on the inner side of the armpit; it is told from the flank by following the cloth from the sleeve.
        near = neighbours(o); co = [v.co for v in o.data.vertices]; todo = [v.index for v in mine if v.co.x * side < pit + .03 and v.co.z < start + .03]; corner = set(todo)
        while todo:
            for j in near[todo.pop()]:
                if j not in corner and shoulder.x - .03 < co[j].x * side <= pit and co[j].z < start: corner.add(j); todo.append(j)
        for i in corner:
            if co[i].z < start: co[i].z = start - (start - co[i].z) * .1

def renew_cuffs(o, elbow, cuff):
    """The model ends its sleeves frayed, with scraps of a second layer inside. The last piece is cut off, and the clean piece before it is laid on once more, mirrored:
    a straight rim, and the weave goes on without a seam."""
    bm = bmesh.new(); bm.from_mesh(o.data); long = .10; cut = cuff - long
    for s in (1, -1):
        for x, clear in ((cut, True), (cut - long, False)):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(s * x, 0, 0), plane_no=(s, 0, 0), clear_outer=clear, dist=1e-6)
        piece = [f for f in bm.faces if f.calc_center_median().x * s > cut - long]
        made = bmesh.ops.duplicate(bm, geom=piece)["geom"]; faces = [g for g in made if isinstance(g, bmesh.types.BMFace)]; verts = [g for g in made if isinstance(g, bmesh.types.BMVert)]
        for v in verts:
            out = cut - v.co.x * s; k = 1 + .12 * smooth(0, long, out)
            v.co = Vector((s * (cut + out), elbow.y + (v.co.y - elbow.y) * k, elbow.z + (v.co.z - elbow.z) * k))
        bmesh.ops.reverse_faces(bm, faces=faces)
        bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if abs(v.co.x * s - cut) < 1e-4], dist=1e-4)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    print("## cuffs: open edges before the rim", sum(e.is_boundary and all(elbow.x < abs(v.co.x) < cuff - .002 for v in e.verts) for e in bm.edges))
    bm.to_mesh(o.data); bm.free()

def dress(human, form, arm, outfit, material):
    """Returns (kimono, hakama, nets); weights are set, the bones of the nets are in the armature. form: the body the trousers are cut to."""
    J = lambda b: arm.data.bones[PRE + b].head_local.copy()
    shoulder, elbow, wrist, hips, foot = J("LeftArm"), J("LeftForeArm"), J("LeftHand"), J("Hips"), J("LeftFoot")
    deps = bpy.context.evaluated_depsgraph_get(); body = BVHTree.FromObject(human, deps); plain = BVHTree.FromObject(form, deps)
    waist = hips.z + .09; belt = waist - .005; cuff = elbow.x + (wrist.x - elbow.x) * outfit["cuff"]
    middle_y = lambda z: (lambda ys: (min(ys) + max(ys)) / 2)([v.co.y for v in form.data.vertices if abs(v.co.z - z) < .03 and abs(v.co.x) < .12])

    # ---- the kimono: from the sash up; the rest of it is under the trousers
    under = fit_kimono(plain, J, outfit, material, waist, middle_y(waist + .2), cuff, False)
    kimono = fit_kimono(body, J, outfit, material, waist, middle_y(waist + .2), cuff, True)
    for v, u in zip(kimono.data.vertices, under.data.vertices): v.co = u.co.lerp(v.co, max(smooth(waist + .06, waist + .14, u.co.z), smooth(shoulder.x - .012, shoulder.x + .005, abs(u.co.x))))  # at the belt the trousers fit it as it was

    # ---- the hakama
    hakama = load("Hakama", material("hakama")); hem = foot.z - .05 + outfit["hem"]
    carve(hakama, 0, lambda c, n: c.z < .10 and n.z < -.6, [((0, 0, .022), (0, 0, -1))])
    patch_hips(hakama)
    wide = outfit["flare"]; centre = middle_y(waist)
    for v in hakama.data.vertices:
        x, y, z = v.co; k = 1.12 + (wide - 1) * (1 - z) * .5
        v.co = Vector((x * k, centre + y * k, hem + z / .945 * (belt - hem)))
    push_out(hakama, [(plain, .022), (BVHTree.FromObject(under, bpy.context.evaluated_depsgraph_get()), .007)], lambda p: smooth(hips.z - .25, hips.z - .05, p.z))

    bpy.data.objects.remove(under); renew_cuffs(kimono, elbow, cuff)
    refine(kimono, .032); refine(hakama, .04)
    relax(kimono, lambda p: smooth(shoulder.x - .05, shoulder.x + .03, abs(p.x)) , 40)
    unfold(kimono, body, lambda p: p.z > shoulder.z - .12 and (shoulder.x - .02 < abs(p.x) < cuff - .03 or .06 < abs(p.x) <= shoulder.x - .02 and p.y > centre + .02 and p.z < shoulder.z + .03),
           lambda p: shoulder.x + .03 < abs(p.x) < elbow.x + .05)
    relax(kimono, lambda p: smooth(shoulder.x, shoulder.x + .06, abs(p.x)) * (1 - smooth(elbow.x, elbow.x + .08, abs(p.x))), 60)
    snug(kimono, body, .012, lambda p: smooth(.11, .17, abs(p.x)) * (1 - smooth(shoulder.x + .10, shoulder.x + .22, abs(p.x))) * smooth(shoulder.z - .09, shoulder.z - .01, p.z))
    push_out(kimono, [(body, .010)], lambda p: smooth(shoulder.x - .07, shoulder.x + .01, abs(p.x)))
    iron_rims(kimono, cuff)
    bpy.context.view_layer.objects.active = kimono  # the model brings its own normals, which still see the folds that are gone: black spots on smooth cloth
    if kimono.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    kimono.data.polygons.foreach_set("use_smooth", [True] * len(kimono.data.polygons))

    # ---- nets
    top = hips.z + .02; middle = Vector((0, centre, 0))
    knots, place = around_hips(BVHTree.FromObject(hakama, bpy.context.evaluated_depsgraph_get()), middle, top, min(v.co.z for v in hakama.data.vertices) + .012, SKIRT_ROWS)
    nets = {"Hakama": Net("Hakama", knots, lambda r, p: r == 0, place, stitched=(4, 3))}
    near = neighbours(kimono); co = [v.co.copy() for v in kimono.data.vertices]; under = shoulder.z - .13; sleeve_of = {}
    for name, side in (("Left", 1), ("Right", -1)):
        # Below the armhole the inner edge of a sleeve hangs free; it is told from the flank by following the cloth from the cuff.
        todo = [i for i, p in enumerate(co) if p.x * side > shoulder.x + .16]; mine = set(todo)
        while todo:
            for j in near[todo.pop()]:
                if j not in mine and co[j].x * side > .17 and (co[j].z < under or co[j].x * side > shoulder.x + .03): mine.add(j); todo.append(j)
        for i in mine: sleeve_of[i] = name
        # One row lies exactly on the elbow, so a bent elbow stays covered.
        a, b, c = shoulder.x + .035, elbow.x, cuff - .006; n = max(2, round((c - b) / .07))
        xs = [side * x for x in [a + (b - a) * k / 3 for k in range(3)] + [b + (c - b) * k / n for k in range(n + 1)]]
        knots, place = around_arm([co[i] for i in mine], xs, SLEEVE_COLUMNS)
        nets[name] = Net("Sleeve" + name, knots, lambda r, p: r == 0, place)

    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT"); edit = arm.data.edit_bones
    nets["Hakama"].add_bones(edit, lambda r, p: PRE + "Hips", lambda p: Vector((p.x, p.y - centre, 0)))
    for name in ("Left", "Right"): nets[name].add_bones(edit, lambda r, p: PRE + name + "Arm")
    bpy.ops.object.mode_set(mode="OBJECT")

    # ---- what follows what
    names = {g.index: g.name for g in human.vertex_groups}; skin = KDTree(len(human.data.vertices))
    for v in human.data.vertices: skin.insert(v.co, v.index)
    skin.balance()
    def like_body(p):
        out = {}
        for _, i, _ in skin.find_n(p, 12):
            for g in human.data.vertices[i].groups:
                n = names[g.group]
                if not n.startswith(PRE): continue  # MakeHuman's own groups are no bones
                if any(b in n for b in ("Neck", "Head", "Jaw")): n = PRE + "Spine2"
                if any(b in n for b in ("ForeArm", "Hand", "UpLeg", "Leg")): n = PRE + ("LeftArm" if "Left" in n else "RightArm") if "Arm" in n or "Hand" in n else PRE + "Hips"
                out[n] = out.get(n, 0) + g.weight / 12
        return out
    soft = [like_body(p) for p in co]
    for _ in range(12):
        blurred = []
        for i, w in enumerate(soft):
            out = {n: x * .5 for n, x in w.items()}
            for j in near[i]:
                for n, x in soft[j].items(): out[n] = out.get(n, 0) + x * .5 / len(near[i])
            blurred.append(out)
        soft = blurred
    follows = []
    for i, p in enumerate(co):
        w = soft[i]; name = sleeve_of.get(i)
        # From the chest to the arm the cloth passes over the whole breadth of the shoulder, by way of the helper that goes half the way with the arm (skeleton.add_half):
        # first trunk, then half, then sleeve. A narrow passage, or one without the half, turns inside out or stands up in a point when the arm goes down.
        # The arm's share goes with the ring the sleeve is sewn to, not with the bone: the bone turns with the hand, the cloth does not.
        side = name or ("Left" if p.x > 0 else "Right"); arms = (PRE + "LeftArm", PRE + "RightArm")
        held = sum(x for n, x in w.items() if n in arms); w = {n: x for n, x in w.items() if n not in arms}; total = sum(w.values()) or 1
        if not sum(w.values()): w = {PRE + "Spine2": 1}
        out = smooth(shoulder.x - .07, shoulder.x + .09, abs(p.x)); low = smooth(under - .06, under + .06, p.z)
        loose = max(held, out if name else out * low); both = 1 - abs(2 * loose - 1); ring = max(0, 2 * loose - 1)
        w = {n: x / total * (1 - both - ring) for n, x in w.items()}
        if both > .001: w[half(side)] = both
        if ring > 0:
            for n, x in nets[side].weights(p if name else Vector(((shoulder.x + .035) * math.copysign(1, p.x), p.y, p.z))).items(): w[n] = w.get(n, 0) + x * ring
        follows.append(w)
    # Where the sleeve leaves the shoulder no thread may go with the body while its neighbour goes with the cloth: that would tear open.
    for _ in range(12):
        blurred = []
        for i, w in enumerate(follows):
            x = 1 - smooth(shoulder.x + .11, shoulder.x + .16, abs(co[i].x))
            if x <= 0 or not near[i]: blurred.append(w); continue
            out = {n: v * (1 - x * .5) for n, v in w.items()}
            for j in near[i]:
                for n, v in follows[j].items(): out[n] = out.get(n, 0) + v * x * .5 / len(near[i])
            blurred.append(out)
        follows = blurred
    for i, w in enumerate(follows):
        w = dict(sorted(w.items(), key=lambda e: -e[1])[:4]); total = sum(w.values()); put(kimono, i, {n: v / total for n, v in w.items()})
    for v in hakama.data.vertices:
        loose = 1 - smooth(top - .01, top + .03, v.co.z)
        w = {n: x * loose for n, x in nets["Hakama"].weights(v.co).items()}; w[PRE + "Hips"] = w.get(PRE + "Hips", 0) + 1 - loose
        put(hakama, v.index, w)
    return kimono, hakama, nets
