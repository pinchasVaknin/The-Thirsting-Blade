"""Ren's bag, from the user's Tripo model in ArtSource/Gear/Bundle, which is never edited.
BagWorn    on his back as he stands at rest: the bundle, the rolled mat tied below it, and the strap over his right shoulder, laid round the kimono; Gear.Bag gives it to the bones
BagCloth   the same bundle as one cloth, from the tied knot until it lies open: simulated by bag_cloth/bag_cloth.cs (.NET 10 or later), read by BagCloth in the editor
bundle_cloth.png  its picture: left the outside, taken from the model where the tied cloth touches it; right the inside, worn where it was creased
Usage: blender -b --factory-startup -P make_bag.py -- <Assets/Game/Art> <folder for pictures or -> [-keep: the cloth as it is, only the rest]"""
import sys, os, math, struct, subprocess
import numpy as np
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
body = part("BagBody", lambda c: c.z < NECK + .01 and not is_loop(c)); closed = part("Bundle", lambda c: not is_loop(c))
for o in (body, closed):
    for v in o.data.vertices: v.co *= SIZE

# How far out the cloth is at its widest, in every direction.
rows = 48; wide = [0.0] * rows; at = lambda c: (math.atan2(c.y, c.x) / (2 * math.pi) % 1) * rows
for v in body.data.vertices: i = int(at(v.co)) % rows; wide[i] = max(wide[i], math.hypot(v.co.x, v.co.y))
for _ in range(6): wide = [(wide[i - 1] + 2 * wide[i] + wide[(i + 1) % rows]) / 4 for i in range(rows)]
def widest(c): a = at(c); i = int(a) % rows; f = a - int(a); return wide[i] * (1 - f) + wide[(i + 1) % rows] * f
W, N = WIDEST * SIZE, NECK * SIZE
# The cloth that is untied and spread out before him: how far the bundle reaches in every direction, and the cloth is tied against it and opened again by bag_cloth.cs.
HEART, AROUND, ROWS = V((0, 0, .085)), 72, 36
def reaches():
    tree = BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices], [list(p.vertices) for p in body.data.polygons]); all_ = []
    for k in range(ROWS):
        b, row = (k + .5) / ROWS * math.pi, []
        for i in range(AROUND):
            a = i / AROUND * 2 * math.pi; d = V((math.sin(b) * math.cos(a), math.sin(b) * math.sin(a), math.cos(b))); hit = tree.ray_cast(HEART + d * .4, -d); row.append((hit[0] - HEART).length if hit[0] else None)
        for i in range(AROUND):  # no cloth there: as far as beside it
            if row[i] is None: row[i] = next((row[(i + s * j) % AROUND] for j in range(1, 30) for s in (1, -1) if row[(i + s * j) % AROUND]), .095)
        all_ += [min(r, .098) if k < 3 else r for r in row]
    return all_
CLOTH = f"{ART}/Models/BagCloth.bytes"; form = f"{os.path.dirname(os.path.abspath(__file__))}/bag_cloth/form.txt"; open(form, "w").write("\n".join(f"{r:.4f}" for r in reaches()))
if "-keep" not in sys.argv: print(subprocess.run(["dotnet", "run", "-c", "Release", "bag_cloth.cs", "--", form, CLOTH], cwd=f"{os.path.dirname(os.path.abspath(__file__))}/bag_cloth", check=True, capture_output=True, text=True).stdout)

closed_shape = closed.copy(); closed_shape.data = closed.data.copy(); bpy.context.scene.collection.objects.link(closed_shape); closed_shape.hide_render = True
# Where the loop was cut off there is a hole: something dark behind it.
core = bmesh.new(); bmesh.ops.create_uvsphere(core, u_segments=18, v_segments=10, radius=1); uv = core.loops.layers.uv.new()
for v in core.verts: k = widest(v.co) * .90; v.co = V((v.co.x * k, v.co.y * k, W + v.co.z * (N - W if v.co.z > 0 else W) * .90))
for f in core.faces:
    f.smooth = True
    for l in f.loops: l[uv].uv = (.5 + l.vert.co.x, .5 + l.vert.co.y)
me = bpy.data.meshes.new("core"); core.to_mesh(me); core.free(); me.materials.append(cloth); core = bpy.data.objects.new("core", me); bpy.context.scene.collection.objects.link(core); core.hide_render = True
for x in bpy.data.objects: x.select_set(x in (closed, core))
core.data.uv_layers[0].name = closed.data.uv_layers[0].name; bpy.context.view_layer.objects.active = closed; bpy.ops.object.join()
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

# ------------------------------------------------ where his hands are
raw_ = open(CLOTH, "rb").read(); n, count, _ = struct.unpack_from("<iif", raw_); held = np.frombuffer(raw_, "<f4", count * 6, 12).reshape(count, 6)
with open(f"{ROOT}/Assets/Game/Runtime/Characters/BagGrips.cs", "w", newline="\n") as f: f.write('''namespace Game
{
    /// <summary>Where Ren's hands hold the cloth of the bag from the knot until it lies open: left x y z, right x y z, metres from the foot of the bag. Written by make_bag.py together with the cloth itself, do not edit.</summary>
    public static class BagGrips
    {
        public static readonly float[] At =
        {
''' + "".join("            " + ", ".join(f"{x:.4f}f" for x in row) + ",\n" for row in held) + '''        };
    }
}
''')
# ------------------------------------------------ the picture of the cloth
raw_ = open(CLOTH, "rb").read(); n, count, _ = struct.unpack_from("<iif", raw_); tied = np.frombuffer(raw_, "<i2", n * n * 3, 12 + count * 24).reshape(n, n, 3) / 40000.0
P = 1024; src = bpy.data.images.load(f"{SRC}/bundle_basecolor.jpg"); sw, sh = src.size; pixels = np.array(src.pixels[:], np.float32).reshape(sh, sw, 4)[..., :3]
def finer(a, size=P):  # from the threads that were counted to the picture
    x = np.linspace(0, n - 1.001, size); i = x.astype(int); f = (x - i).reshape(-1, 1); f = f * f * (3 - 2 * f) if a.ndim == 2 else f
    if a.ndim == 2: a = a[..., None]
    b = a[i] * (1 - f[..., None]) + a[i + 1] * f[..., None]; return b[:, i] * (1 - f[None]) + b[:, i + 1] * f[None]
def soft(a, r):
    for axis in (0, 1):
        pad = [(r, r) if k == axis else (0, 0) for k in range(a.ndim)]; c = np.cumsum(np.pad(a, pad, "edge"), axis=axis, dtype=np.float64); c = np.concatenate([np.zeros_like(np.take(c, [0], axis)), c], axis); m = a.shape[axis]
        a = ((np.take(c, range(2 * r + 1, m + 2 * r + 1), axis) - np.take(c, range(0, m), axis)) / (2 * r + 1)).astype(np.float32)
    return a
me = closed_shape.data; uvs = me.uv_layers[0].data; tris = [(tuple(p.vertices), tuple(p.loop_indices)) for p in me.polygons]; skin = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [t[0] for t in tris])
Q = 512; where = finer(tied, Q); outer, seen = np.zeros((Q, Q, 3), np.float32), np.zeros((Q, Q), np.float32)
from mathutils.geometry import barycentric_transform
for j in range(Q):
    for i in range(Q):
        x, y, z = where[j, i]; hit = skin.find_nearest(V((x, z, y)), .012)
        if hit[0] is None: continue
        vs, ls = tris[hit[2]]; a, b, c = (V((*uvs[l].uv, 0)) for l in ls[:3]); t = barycentric_transform(hit[0], *(me.vertices[v].co for v in vs[:3]), a, b, c)
        outer[j, i] = pixels[int(t.y % 1 * sh) % sh, int(t.x % 1 * sw) % sw]; seen[j, i] = 1 - smooth(.004, .010, hit[3])
outer, seen = (np.repeat(np.repeat(a, 2, 0), 2, 1) for a in (outer, seen)); outer = soft(outer, 1); seen = soft(seen, 5)[..., None]
dice = np.random.default_rng(3); noise = lambda r, k=1: (lambda a: (a - a.mean()) / a.std())(soft(soft(dice.standard_normal((P, P)).astype(np.float32), r), max(1, r // 2))) * k
weight = seen * seen; plain = (outer * weight).sum((0, 1)) / weight.sum((0, 1)); print("## indigo", plain.round(3), "seen", round(float(seen.mean()), 2))
threads = lambda axis: (lambda a: (a - a.mean()) / a.std())(sum(np.roll(dice.standard_normal((P, P)), k, axis) for k in range(14)))
weave = (.55 * threads(0) + .45 * threads(1)).astype(np.float32); worn_ = noise(40) * .5 + noise(12) * .2
# Where it was bent when it was tied the colour has gone, in the fold behind it is dirt.
g = tied.astype(np.float32); bent = np.zeros((n, n), np.float32); up = np.zeros_like(g)
for s in (1, 2):
    q = np.pad(g, ((s, s), (s, s), (0, 0)), "edge"); lap = (q[2 * s:, s:-s] + q[:-2 * s, s:-s] + q[s:-s, 2 * s:] + q[s:-s, :-2 * s]) / 4 - g; along, across = q[s:-s, 2 * s:] - q[s:-s, :-2 * s], q[2 * s:, s:-s] - q[:-2 * s, s:-s]
    normal = np.cross(across, along); normal /= np.linalg.norm(normal, axis=-1, keepdims=True) + 1e-9; bent += (lap * normal).sum(-1) / s
bent[:2] = bent[-2:] = 0; bent[:, :2] = bent[:, -2:] = 0; crease = soft(finer(np.clip(bent / .0035, -1, 1))[..., 0].astype(np.float32), 4); around_ = np.hypot(*np.meshgrid(*[np.linspace(-.42, .42, P)] * 2)); crease *= np.clip((around_ - .15) / .09, 0, 1).astype(np.float32); rubbed = np.clip(.8 + .16 * noise(2) + .14 * noise(12), 0, 1.4)
line = np.arange(P) / P * .84; rim = np.minimum(line, line[::-1]); rim = np.minimum(rim[:, None], rim[None]); run = np.add.outer(np.arange(P), np.arange(P)) // 9 % 2
stitch = ((abs(rim - .011) < .0009) & (run == 0)).astype(np.float32); hem = np.clip(1 - rim / .003, 0, 1).astype(np.float32); seam = np.exp(-((rim - .014) / .0016) ** 2).astype(np.float32)
def dyed(base, side):
    light = 1 + .13 * weave + .13 * worn_ + side * crease * rubbed * .30 - .22 * seam; pale = np.array((.34, .37, .42), np.float32)
    c = base * np.clip(light, .3, 2.2)[..., None]; wear = np.clip(np.clip(side * crease * rubbed - .3, 0, 1) * .32 + stitch * .75 + hem * .5 * rubbed, 0, .9)[..., None]; return c * (1 - wear) + pale * wear
out = outer * seen + dyed(plain, 1) * (1 - seen); mark = np.clip(stitch * .75 + hem * .5 * rubbed, 0, .9)[..., None]; out = out * (1 - mark) + np.array((.34, .37, .42)) * mark
inn = dyed(plain * 1.22, -1); both = np.concatenate([out, inn], 1); high = np.concatenate([weave * .5, weave * .5 - crease * 1.5], 1) + np.concatenate([stitch - seam] * 2, 1)
dx, dy = np.gradient(soft(high.astype(np.float32), 1), axis=1), np.gradient(soft(high.astype(np.float32), 1), axis=0); bump = np.stack([-dx * .55, -dy * .55, np.ones_like(dx)], -1); bump /= np.linalg.norm(bump, axis=-1, keepdims=True)
def keep(a, file, data=False):
    o = bpy.data.images.new("o", a.shape[1], a.shape[0], alpha=False, is_data=data); o.pixels.foreach_set(np.concatenate([np.clip(a, 0, 1), np.ones((*a.shape[:2], 1))], -1).astype(np.float32).ravel()); o.filepath_raw = file; o.file_format = "PNG"; o.save()
keep(both, f"{ART}/Textures/bundle_cloth.png"); keep(bump * .5 + .5, f"{ART}/Textures/bundle_cloth_n.png", True)

if PICS != "-":
    for m, c in ((mat, (.55, .47, .27, 1)), (strap, (.03, .05, .11, 1))): m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs[0].default_value = c
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x = s.render.resolution_y = 520; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.8, .85, .95, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.7, .2, .6); s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"
    for im in bpy.data.images:
        for k in ("basecolor", "normal", "roughness", "metallic"):
            if k in im.name: im.filepath = f"{SRC}/bundle_{k}.jpg"; im.reload()
    for o in (raw, body, closed_shape): o.hide_render = True
    for i, d in enumerate(((0, 1, .1), (1, .3, .1), (0, -1, .1), (-.8, .8, .5))):
        cam.data.ortho_scale = 1.1; cam.location = V((0, .05, 1.15)) + V(d) * 3; cam.rotation_euler = (V((0, .05, 1.15)) - cam.location).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = f"{PICS}/bag_{i}.png"; bpy.ops.render.render(write_still=True)
for x in list(bpy.data.objects): x.select_set(x == worn)
bpy.context.view_layer.objects.active = worn
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/BagWorn.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)
