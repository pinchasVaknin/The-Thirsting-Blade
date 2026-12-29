"""Ren's bag, from the user's Tripo model in ArtSource/Gear/Bundle, which is never edited.
BagWorn    on his back as he stands at rest: the bundle, the rolled mat tied below it, and the strap over his right shoulder, laid round the kimono; Gear.Bag gives it to the bones
BagBody    the bundle without its knot, standing on the ground; its shape "Open" draws the mouth wide
BagKnotL/R the two halves of the knot with their ears: they go apart with the hands and hang over the rim
BagFloor   what is seen at the bottom of the open bag
Usage: blender -b --factory-startup -P make_bag.py -- <Assets/Game/Art> <folder for pictures or ->"""
import sys, os, math
import bpy, bmesh
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]; ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); SRC = f"{ROOT}/ArtSource/Gear/Bundle"
SIZE = .44            # the model is one metre long with its loop
MIDDLE = V((0, -.165, 0)); NECK = .415; WIDEST = .15
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{SRC}/Bundle.fbx")
raw = next(o for o in bpy.data.objects if o.type == "MESH"); raw.data.transform(raw.matrix_world); raw.parent = None; raw.matrix_world = Matrix.Identity(4); low = min(v.co.z for v in raw.data.vertices)
for v in raw.data.vertices: v.co = v.co - V((0, 0, low)) - MIDDLE
cloth = raw.data.materials[0]; cloth.name = "bundle"

def is_loop(c):
    if c.z > NECK + .07: return c.y > .10
    return c.y > .12 and (c.x / .42) ** 2 + (c.y / .345) ** 2 > 1.0 + .0 * c.z or (c.z > .30 and c.y > .24)
def part(name, keep):
    o = raw.copy(); o.data = raw.data.copy(); o.name = o.data.name = name; bpy.context.scene.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median())], context="FACES")
    # What hangs together with nothing else is a rag of the loop.
    left, best = set(bm.faces), []
    while left:
        todo = [left.pop()]; piece = list(todo)
        while todo:
            for e in todo.pop().edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); todo.append(g); piece.append(g)
        best = max(best, piece, key=len)
    gone = set(bm.faces) - set(best); bmesh.ops.delete(bm, geom=list(gone), context="FACES"); bm.to_mesh(o.data); bm.free(); return o
body = part("BagBody", lambda c: c.z < NECK and not is_loop(c)); knot = {s: part("BagKnot" + n, lambda c, s=s: c.z >= NECK and not is_loop(c) and c.x * s >= 0) for s, n in ((-1, "L"), (1, "R"))}
closed = part("Bundle", lambda c: not is_loop(c))
for o in (body, closed, *knot.values()):
    for v in o.data.vertices: v.co *= SIZE

# How far out the cloth is at its widest, in every direction.
rows = 48; wide = [0.0] * rows; at = lambda c: (math.atan2(c.y, c.x) / (2 * math.pi) % 1) * rows
for v in body.data.vertices: i = int(at(v.co)) % rows; wide[i] = max(wide[i], math.hypot(v.co.x, v.co.y))
for _ in range(6): wide = [(wide[i - 1] + 2 * wide[i] + wide[(i + 1) % rows]) / 4 for i in range(rows)]
def widest(c): a = at(c); i = int(a) % rows; f = a - int(a); return wide[i] * (1 - f) + wide[(i + 1) % rows] * f
# The mouth: what lay over the things stands up round them. A fold stays a fold.
body.shape_key_add(name="Closed"); key = body.shape_key_add(name="Open"); W, N, RISES = WIDEST * SIZE, NECK * SIZE, .085; rim = []
for i, v in enumerate(body.data.vertices):
    c = v.co; r = math.hypot(c.x, c.y); k = widest(c)
    if c.z < W or r < 1e-4: continue
    s = max(0, min(1, 1 - r / k)) * smooth(W, W + .03, c.z); s = max(s, smooth(W, N, c.z) * .9); out = k * (1.0 - .05 * s + .035 * smooth(.7, 1, s)) + .006 * math.sin(math.atan2(c.y, c.x) * 11 + c.z * 30) * s
    key.data[i].co = V((c.x / r * out, c.y / r * out, W + (RISES + .008 * math.sin(math.atan2(c.y, c.x) * 3)) * s))
    if s > .88: rim.append(key.data[i].co.copy())
print("## mouth", round(sum(p.xy.length for p in rim) / len(rim), 3), "high", round(sum(p.z for p in rim) / len(rim), 3), "neck", round(N, 3), "faces", len(body.data.polygons), {o.name: len(o.data.polygons) for o in knot.values()})
# Where the loop was cut off there is a hole: something dark behind it.
core = bmesh.new(); bmesh.ops.create_uvsphere(core, u_segments=18, v_segments=10, radius=1); uv = core.loops.layers.uv.new()
for v in core.verts: k = widest(v.co) * .90; v.co = V((v.co.x * k, v.co.y * k, W + v.co.z * (N - W if v.co.z > 0 else W) * .90))
for f in core.faces:
    f.smooth = True
    for l in f.loops: l[uv].uv = (.5 + l.vert.co.x, .5 + l.vert.co.y)
me = bpy.data.meshes.new("core"); core.to_mesh(me); core.free(); me.materials.append(cloth); core = bpy.data.objects.new("core", me); bpy.context.scene.collection.objects.link(core); core.hide_render = True
for x in bpy.data.objects: x.select_set(x in (closed, core))
core.data.uv_layers[0].name = closed.data.uv_layers[0].name; bpy.context.view_layer.objects.active = closed; bpy.ops.object.join()
# The bottom of the inside, a little uneven, and the lining up to the rim.
bm = bmesh.new(); uv = bm.loops.layers.uv.new(); rings = []
for j, (share, up) in enumerate(((0, 0), (.3, 0), (.6, 0), (.85, 0), (.95, 0), (.945, .5), (.93, 1))):
    rings.append([bm.verts.new((math.cos(a) * widest(V((math.cos(a), math.sin(a), 0))) * share, math.sin(a) * widest(V((math.cos(a), math.sin(a), 0))) * share, (.062 + .030 * share ** 5 + .005 * math.sin(a * 3 + j * 1.7) * share) * (1 - up) + (W + RISES - .004) * up)) for a in [2 * math.pi * i / 36 for i in range(36)]] if j else [bm.verts.new((0, 0, .062))])
for j in range(1, 7):
    for i in range(36):
        q = [rings[0][0], rings[1][i], rings[1][(i + 1) % 36]] if j == 1 else [rings[j - 1][i], rings[j][i], rings[j][(i + 1) % 36], rings[j - 1][(i + 1) % 36]]; f = bm.faces.new(q); f.smooth = True
        for l in f.loops: l[uv].uv = l.vert.co.xy * 4
me = bpy.data.meshes.new("BagFloor"); bm.to_mesh(me); bm.free(); floor = bpy.data.objects.new("BagFloor", me); bpy.context.scene.collection.objects.link(floor); inside = bpy.data.materials.new("bag_inside"); me.materials.append(inside)

# ------------------------------------------------ on his back
was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{ART}/Models/Samurai.fbx"); him = [o for o in bpy.data.objects if o not in was and o.type == "MESH"]; pts, faces = [], []
for b in him:
    n = len(pts); names = [m.name for m in b.data.materials]; pts += [b.matrix_world @ v.co for v in b.data.vertices]; faces += [[n + i for i in p.vertices] for p in b.data.polygons if any(w in names[p.material_index] for w in ("kimono", "skin", "trim", "hakama"))]
tree = BVHTree.FromPolygons(pts, faces)
def back_at(x, z): hit = tree.ray_cast(V((x, .8, z)), V((0, -1, 0))); return hit[0].y if hit[0] else 0
HIGH = 1.15; lies = max(back_at(x, z) for x in (-.08, 0, .08) for z in (HIGH - .08, HIGH, HIGH + .06)); print("## his back at", round(lies, 3), "at the obi", round(max(back_at(x, .99) for x in (-.1, 0, .1)), 3))
worn = closed; worn.name = worn.data.name = "BagWorn"
# Its bottom to his back: a bundle lies flat there, the knot looks away from him and up.
turn = Matrix.Rotation(math.radians(-62), 4, "X"); worn.data.transform(Matrix.Diagonal((1, 1, .86, 1)))
worn.data.transform(turn)
ps = [v.co.copy() for v in worn.data.vertices]; front = sorted(p.y for p in ps)[len(ps) // 50]; mz = (min(p.z for p in ps) + max(p.z for p in ps)) / 2
worn.data.transform(Matrix.Translation((.0, lies - front - .012, HIGH - mz)))
for v in worn.data.vertices:  # where his back is, the cloth gives way
    y = back_at(v.co.x, v.co.z) + .004
    if v.co.y < y and abs(v.co.x) < .17: v.co.y = y
extra = bmesh.new(); uv = extra.loops.layers.uv.new()
def tube(points, radius, n, mat, sides=True):
    rings = []
    for i, (p, r) in enumerate(zip(points, radius)): rings.append([extra.verts.new(p + V((0, math.cos(a), math.sin(a))) * r) for a in [2 * math.pi * k / n for k in range(n)]])
    for a, b, i in zip(rings, rings[1:], range(99)):
        for k in range(n):
            f = extra.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])); f.material_index = mat; f.smooth = True
            for l, w in zip(f.loops, ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))): l[uv].uv = (.10 + w[0] / (len(points) - 1) * .62, w[1] / n * .30)
    for ring, turned in ((rings[0], False), (rings[-1], True)):
        c = sum((v.co for v in ring), V()) / n
        f = extra.faces.new(ring if turned else ring[::-1]); f.material_index = mat
        for l in f.loops: l[uv].uv = ((l.vert.co.y - c.y) * 3, (l.vert.co.z - c.z) * 3)
under = min(v.co.z for v in worn.data.vertices); R = .046; mz = under - R + .012; my = max(back_at(x, z) for x in (-.15, 0, .15) for z in (mz - R * .7, mz, mz + R * .7)) + R + .004
tube([V((x, my, mz)) for x in (-.31, -.29, .29, .31)], [R * .97, R, R, R * .97], 18, 1)
for x in (-.13, .13): tube([V((x - .011, my, mz)), V((x + .011, my, mz))], [R + .0035, R + .0035], 18, 0)
# The strap: a slanting ring round his chest, over the right shoulder (-x) and under the left arm.
def torso(c, d):  # the outermost cloth that way
    best, p, gone = 0, c, 0
    while gone < .36:
        hit = tree.ray_cast(p, d, .36 - gone)
        if not hit[0]: break
        gone += hit[3] + 1e-4; best = gone; p = c + d * gone
    return best
top, bottom = V((-.115, 0, 1.50)), V((.155, 0, 1.06)); along = (top - bottom).normalized(); centre = (top + bottom) / 2 + V((0, .0, 0)); n = 72; across = along.cross(V((0, 1, 0))).normalized(); reach = [torso(centre, along * math.cos(a) + V((0, 1, 0)) * math.sin(a)) for a in [2 * math.pi * i / n for i in range(n)]]
for _ in range(5): reach = [max(reach[i], (reach[i - 1] + reach[(i + 1) % n]) / 2) for i in range(n)]
for _ in range(2): reach = [(reach[i - 1] + 2 * reach[i] + reach[(i + 1) % n]) / 4 for i in range(n)]
print("## strap", round(min(reach), 3), round(max(reach), 3)); ring = []
for i, r in enumerate(reach):
    a = 2 * math.pi * i / n; d = along * math.cos(a) + V((0, 1, 0)) * math.sin(a); row = []
    for w, off in ((-.021, .006), (0, .0095), (.021, .006), (.021, .002), (-.021, .002)):
        p = centre + across * w; row.append(extra.verts.new(p + d * (max(r, torso(p, d) if r - .03 < torso(p, d) < r + .012 else 0) + off)))
    ring.append(row)
for i in range(n):
    for k in range(5):
        f = extra.faces.new((ring[i][k], ring[(i + 1) % n][k], ring[(i + 1) % n][(k + 1) % 5], ring[i][(k + 1) % 5])); f.material_index = 2; f.smooth = k < 2
        for l, w in zip(f.loops, ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))): l[uv].uv = (w[0] * .06, w[1] * .06)
bmesh.ops.recalc_face_normals(extra, faces=list(extra.faces)); me = bpy.data.meshes.new("more"); extra.to_mesh(me); more = bpy.data.objects.new("more", me); bpy.context.scene.collection.objects.link(more)
mat, strap = bpy.data.materials.new("bag_mat"), bpy.data.materials.new("bag_strap")
for m in (cloth, mat, strap): me.materials.append(m)
for x in bpy.data.objects: x.select_set(x in (worn, more))
more.data.uv_layers[0].name = worn.data.uv_layers[0].name  # two of different names are not joined
bpy.context.view_layer.objects.active = worn; bpy.ops.object.join()
used = [m.name for m in worn.data.materials]; print("## worn", len(worn.data.polygons), used)

def picture(src, out, size, data=False):
    im = bpy.data.images.load(src); im.scale(size, size); o = bpy.data.images.new("o", size, size, alpha=False, is_data=data); o.pixels = list(im.pixels); o.filepath_raw = out; o.file_format = "PNG"; o.save()
picture(f"{SRC}/bundle_basecolor.jpg", f"{ART}/Textures/bundle.png", 1024); picture(f"{SRC}/bundle_normal.jpg", f"{ART}/Textures/bundle_n.png", 1024, True)

if PICS != "-":
    for m, c in ((mat, (.55, .47, .27, 1)), (strap, (.03, .05, .11, 1)), (inside, (.05, .07, .14, 1))): m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs[0].default_value = c
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x = s.render.resolution_y = 520; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.8, .85, .95, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.7, .2, .6); s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; i = 0
    for im in bpy.data.images:
        for k in ("basecolor", "normal", "roughness", "metallic"):
            if k in im.name: im.filepath = f"{SRC}/bundle_{k}.jpg"; im.reload()
    raw.hide_render = True; own = (body, floor, *knot.values())
    def shoot(at, d, big):
        global i
        cam.data.ortho_scale = big; cam.location = at + V(d) * 3; cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = f"{PICS}/bag_{i}.png"; i += 1; bpy.ops.render.render(write_still=True)
    for o in own: o.hide_render = True
    for d in ((0, 1, .1), (1, .3, .1), (0, -1, .1), (-.8, .8, .5)): shoot(V((0, .05, 1.15)), d, 1.1)
    worn.hide_render = True
    for o in him: o.hide_render = True
    for o in own: o.hide_render = False
    for open_ in (0, 1):
        key.value = open_; floor.hide_render = not open_
        for side, o in knot.items():
            if open_: o.matrix_world = Matrix.Translation((side * wide[0] * .94, 0, W + RISES - .022)) @ Matrix.Rotation(side * math.radians(118), 4, "Y") @ Matrix.Translation((0, 0, -N))
        for d in ((0, -1, .3), (.2, -.8, 1)): shoot(V((0, 0, .1)), d, .55)
    key.value = 0
    for o in knot.values(): o.matrix_world = Matrix.Identity(4)
for o in (body, floor, worn, *knot.values()):
    o.hide_render = False
    for x in list(bpy.data.objects): x.select_set(x == o)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{o.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)
