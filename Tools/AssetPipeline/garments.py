"""Puts the kimono and hakama of ArtSource/Clothes (made in Tripo) on one of our bodies.
They come as one closed lump each: the openings are cleared, the shape is fitted to the body, and the loose parts get nets of cloth bones (cloth.py)."""
import bpy, bmesh, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from cloth import Net, around_arm, around_hips, put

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

def save_textures(art):
    """Colour with the smoothness in its alpha, and the folds. Shared by everyone who wears the garment; the game tints them."""
    import numpy as np
    for name in ("Kimono", "Hakama"):
        colour, rough, folds = (bpy.data.images.load(f"{SOURCE}/{name}/{f}.jpg") for f in ("basecolor", "roughness", "normal"))
        size = colour.size[:]; rough.scale(*size); a, b = (np.array(i.pixels[:], dtype=np.float32).reshape(-1, 4) for i in (colour, rough))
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

def dress(human, arm, outfit, material):
    """Returns (kimono, hakama, nets); weights are set, the bones of the nets are in the armature."""
    J = lambda b: arm.data.bones[PRE + b].head_local.copy()
    shoulder, elbow, wrist, hips, foot = J("LeftArm"), J("LeftForeArm"), J("LeftHand"), J("Hips"), J("LeftFoot")
    deps = bpy.context.evaluated_depsgraph_get(); body = BVHTree.FromObject(human, deps)
    waist = hips.z + .09; belt = waist - .005; cuff = elbow.x + (wrist.x - elbow.x) * outfit["cuff"]
    middle_y = lambda z: (lambda ys: (min(ys) + max(ys)) / 2)([v.co.y for v in human.data.vertices if abs(v.co.z - z) < .03 and abs(v.co.x) < .12])

    # ---- the kimono: from the sash up; the rest of it is under the trousers
    kimono = load("Kimono", material("kimono"))
    carve(kimono, .03, lambda c, n: abs(c.x) > .44 and n.x * math.copysign(1, c.x) > .75 or c.z < .42,
          [((s * .478, 0, .79), (s, 0, -.1)) for s in (1, -1)])
    seam, high = .19, 1.07; back = middle_y(waist + .2)
    for v in kimono.data.vertices:
        x, y, z = v.co; a = abs(x); out = a * 1.10 if a < seam else seam * 1.10 + (a - seam) / (.5 - seam) * (cuff - seam * 1.10)
        v.co = Vector((math.copysign(out, x), back + y * 1.14, waist + .010 + (z - .495) * high))
    # The arm goes through the middle of its sleeve, with room around it.
    # The cloth also rests on it: a sleeve that stands high above the arm would puff up when the arm goes down.
    ends = [v.co for v in kimono.data.vertices if abs(v.co.x) > elbow.x - .05]; low, up = min(p.y for p in ends), max(p.y for p in ends); room = max(1, .15 / (up - low)); drop = max(p.z for p in ends) - (elbow.z + .060)
    for v in kimono.data.vertices:
        t = smooth(shoulder.x - .02, shoulder.x + .16, abs(v.co.x)); v.co.y += t * (elbow.y + (v.co.y - (low + up) / 2) * room - v.co.y); v.co.z -= drop * smooth(.08, shoulder.x + .06, abs(v.co.x))
        if v.co.z < elbow.z: v.co.z += (elbow.z - v.co.z) * (1 - outfit["sleeve"]) * smooth(shoulder.x + .02, shoulder.x + .16, abs(v.co.x))  # how deep the sleeves hang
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

    # ---- the hakama
    hakama = load("Hakama", material("hakama")); hem = foot.z - .05 + outfit["hem"]
    carve(hakama, 0, lambda c, n: c.z < .10 and n.z < -.6, [((0, 0, .022), (0, 0, -1))])
    patch_hips(hakama)
    wide = outfit["flare"]; centre = middle_y(waist)
    for v in hakama.data.vertices:
        x, y, z = v.co; k = 1.12 + (wide - 1) * (1 - z) * .5
        v.co = Vector((x * k, centre + y * k, hem + z / .945 * (belt - hem)))
    push_out(hakama, [(body, .022), (BVHTree.FromObject(kimono, bpy.context.evaluated_depsgraph_get()), .007)], lambda p: smooth(hips.z - .25, hips.z - .05, p.z))

    refine(kimono, .032); refine(hakama, .04)
    relax(kimono, lambda p: smooth(shoulder.x - .05, shoulder.x + .03, abs(p.x)) * (1 - smooth(cuff - .07, cuff - .015, abs(p.x))), 40)
    push_out(kimono, [(body, .010)], lambda p: smooth(shoulder.x - .07, shoulder.x + .01, abs(p.x)))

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
        # From the chest to the arm the cloth passes over the whole breadth of the shoulder. A narrow passage turns inside out when the arm goes down, and looks torn.
        # The arm's share goes with the ring the sleeve is sewn to, not with the bone: the bone turns with the hand, the cloth does not.
        side = name or ("Left" if p.x > 0 else "Right")
        w = {n: x for n, x in w.items() if n not in (PRE + "LeftArm", PRE + "RightArm")}; total = sum(w.values()) or 1
        if not sum(w.values()): w = {PRE + "Spine2": 1}
        out = smooth(shoulder.x - .05, shoulder.x + .10, abs(p.x)); low = smooth(under - .06, under + .06, p.z)
        loose = max(out, 1 - low) if name else out * low  # below the armhole the sleeve is free of the flank
        w = {n: x / total * (1 - loose) for n, x in w.items()}
        if loose:
            for n, x in nets[side].weights(p if name else Vector(((shoulder.x + .035) * math.copysign(1, p.x), p.y, p.z))).items(): w[n] = w.get(n, 0) + x * loose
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
