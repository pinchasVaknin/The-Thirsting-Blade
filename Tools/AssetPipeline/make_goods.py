"""What lies in Ren's bag beside money and arrows (BagView): made small and light, for up to five of a kind lie on each other.
From the user's models (ArtSource/Gear, never edited): WolfPelt, Fang, HunterKnife. The fur of the bear is the picture of make_pelt.py (run that first).
FoldedBear, FoldedWolf  a pelt folded in three, the back of the animal on top; near side to -y
Fang, HunterKnife       true to size, lying flat along y
OldKnife, Meat, FoldedMap  ours: a rusty knife, meat in a sheath of bamboo, the map of the cedar road folded up
Usage: blender -b --factory-startup -P make_goods.py -- <Assets/Game/Art> <folder for pictures or ->"""
import math, os, sys
import bmesh, bpy, numpy as np
from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree

ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]; ROOT = os.path.abspath(f"{os.path.dirname(os.path.abspath(__file__))}/../.."); SRC = f"{ROOT}/ArtSource/Gear"
dice = np.random.default_rng(5)

def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True)
def pixels(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)[..., :3]
def keep(a, name, data=False):
    o = bpy.data.images.new("o", a.shape[1], a.shape[0], alpha=False, is_data=data); o.pixels.foreach_set(np.concatenate([np.clip(a, 0, 1), np.ones((*a.shape[:2], 1))], -1).astype(np.float32).ravel())
    o.filepath_raw = f"{ART}/Textures/{name}.png"; o.file_format = "PNG"; o.save()
def smaller(a, n): k = a.shape[0] // n; return a[:n * k, :n * k].reshape(n, k, n, k, 3).mean((1, 3))
def soft(a, r):
    for _ in range(r): a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    return a
def noise(n, r): a = soft(dice.standard_normal((n, n)), r); return a / a.std()
def bumps(high, much): dy, dx = np.gradient(high); b = np.stack([-dx * much, -dy * much, np.ones_like(dx)], -1); return b / np.linalg.norm(b, axis=-1, keepdims=True) * .5 + .5

def made(name, points, faces, uvs, mats, of=None, smooth=True):
    m = bpy.data.meshes.new(name); m.from_pydata(points, [], faces); layer = m.uv_layers.new(name="UVMap")
    for p, uv in zip(m.polygons, uvs):
        for l, c in zip(p.loop_indices, uv): layer.data[l].uv = c
        p.use_smooth = smooth
    for x in mats: m.materials.append(bpy.data.materials.get(x) or bpy.data.materials.new(x))
    if of is not None: m.polygons.foreach_set("material_index", of)
    o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free(); return o

def give(o):
    for x in bpy.data.objects: x.select_set(x == o)
    bpy.context.view_layer.objects.active = o; c = np.array([v.co[:] for v in o.data.vertices]); print("##", o.name, "tris", sum(len(p.vertices) - 2 for p in o.data.polygons), "from", c.min(0).round(3), "to", c.max(0).round(3), flush=True)
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{o.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False)
    show(o)

LOOKS = {"bear_fur": "bear_fur", "wolf_fur": "wolf_fur", "bear_hide": "bear_hide", "fang": "fang", "hunter_knife": "hunter_knife", "old_knife": "old_knife", "meat": "meat", "map_folded": "map_folded"}
def show(o):
    if PICS == "-": return
    for m in o.data.materials:
        m.use_nodes = True; s = m.node_tree.nodes["Principled BSDF"]; s.inputs["Roughness"].default_value = .8
        if m.name in LOOKS: i = m.node_tree.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(f"{ART}/Textures/{LOOKS[m.name]}.png"); m.node_tree.links.new(i.outputs[0], s.inputs[0])
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x = s.render.resolution_y = 420; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = .7
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.7, .3, .4); s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = max(o.dimensions) * 1.25
    c = np.array([v.co[:] for v in o.data.vertices]); mid = V((c.min(0) + c.max(0)) / 2)
    for k, d in enumerate((V((0, -.5, .85)), V((.75, -.6, .3)))): cam.location = mid + d.normalized() * 3; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = f"{PICS}/g_{o.name}_{k}.png"; bpy.ops.render.render(write_still=True)

def user(name):
    """The user's model with everything where it stands."""
    fresh(); bpy.ops.import_scene.fbx(filepath=f"{SRC}/{name}/{name}.fbx"); o = next(x for x in bpy.data.objects if x.type == "MESH"); o.parent = None; o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); return o

# ------------------------------------------------ pelts
def wolf_fur():
    """The fur of the wolf as it is seen from above, 768 points wide, out of the user's model."""
    o = user("WolfPelt"); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.faces.ensure_lookup_table(); lay = bm.loops.layers.uv.active; tree = BVHTree.FromBMesh(bm)
    a = pixels(f"{SRC}/WolfPelt/wolfpelt_basecolor.jpg"); h, w = a.shape[:2]; n = 768; out, hits = np.zeros((n, n, 3), np.float32), np.zeros((n, n), np.float32)
    away = sum((f.normal * f.calc_area() for f in bm.faces if f.normal.y < -.2), V()).normalized(); u = V((1, 0, 0)); u = (u - away * u.dot(away)).normalized(); v = away.cross(u); v = v if v.z > 0 else -v
    c = np.array([x.co[:] for x in bm.verts]); mid = V((c.min(0) + c.max(0)) / 2)
    for j in range(n):
        for i in range(n):
            p, _, k, _ = tree.ray_cast(mid + away * 2 + u * ((i + .5) / n - .5) * 1.1 + v * ((j + .5) / n - .5) * 1.1, -away)
            if p is None: continue
            f = bm.faces[k]; q = [l.vert.co for l in f.loops]; full = (q[1] - q[0]).cross(q[2] - q[0]).length + 1e-12
            s = [(q[(e + 1) % 3] - p).cross(q[(e + 2) % 3] - p).length / full for e in range(3)]; t = sum((f.loops[e][lay].uv * s[e] for e in range(3)), V((0, 0)))
            out[j, i] = a[int(t.y * h) % h, int(t.x * w) % w]; hits[j, i] = 1
    for step in (1,) * 6 + (2, 4, 8, 16, 32, 64, 128):  # beyond the rim it goes on
        s, m = np.zeros_like(out), np.zeros_like(hits)
        for r in ((0, step), (0, -step), (step, 0), (-step, 0)): s += np.roll(out * hits[..., None], r, (0, 1)); m += np.roll(hits, r, (0, 1))
        new = (hits == 0) & (m > 0); out[new] = s[new] / m[new][:, None]; hits[new] = 1
    keep(out, "wolf_fur"); g = out.mean(-1); keep(bumps(g / (soft(g, 30) + .03), 1.4), "wolf_fur_n", True)

def folded(name, fur, wide, deep, thick, shown):
    """In three: down along the bed, up at the near side, back, up at the far side and home. The back of the animal runs over the top. A band round every layer, fur outside, a little hide seen where it was cut."""
    fresh(); half = deep / 2 - thick; path = []
    def bow(y, z, a, b, n): [path.append((y + thick * .52 * math.cos(q), z + thick * .52 * math.sin(q))) for q in np.linspace(a, b, n)]
    n = 7; z = thick * .5
    for y in np.linspace(half * .92, -half, n): path.append((y, z))
    bow(-half, z + thick * .52, -math.pi / 2 - .5, -math.pi * 1.5 + .5, 4)
    for y in np.linspace(-half, half, n): path.append((y, z + thick * 1.04))
    bow(half, z + thick * 1.56, -math.pi / 2 + .5, math.pi / 2 - .5, 4)
    for y in np.linspace(half, -half * .90, n + 3): path.append((y, z + thick * 2.08))
    p = np.array(path); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; side = np.stack([-d[:, 1], d[:, 0]], 1); along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); along /= along[-1]
    W, N = 15, len(p); points, faces, uvs, of = [], [], [], []; wave = dice.uniform(0, 6.28, 8)
    ring = N * 2
    for i in range(W):
        t = i / (W - 1) * 2 - 1; edge = 1 - abs(t) ** 7 * .72
        for k in range(ring):
            q, s = (k, 1) if k < N else (ring - 1 - k, -1); ends = min(1, .35 + 4 * min(along[q], 1 - along[q]) * 3)
            tuft = 1 + .16 * math.sin(k * 2.3 + i * 1.7 + wave[0]) + .12 * math.sin(k * 1.1 - i * 2.9 + wave[1]); lie = .10 * thick * math.sin(t * 3 + wave[2] + q * .25)
            y, z = p[q] + side[q] * s * thick * .5 * edge * ends * tuft; layer = q / N
            x = t * wide / 2 * (1 + .035 * math.sin(q * .9 + wave[3]) + .02 * math.sin(q * 2.1 + wave[4])) + .004 * math.sin(y * 60 + wave[5])
            points.append((x, y, max(.0008, z + lie * layer)))
    cut = lambda q: (.16 + .50 * along[q])
    for i in range(W - 1):
        for k in range(ring):
            a, b = i * ring + k, i * ring + (k + 1) % ring; faces.append((a, b, b + ring, a + ring)); q = lambda k: k if k < N else ring - 1 - k; u = lambda i: .5 + (i / (W - 1) - .5) * shown
            uvs.append([(u(i), cut(q(k))), (u(i), cut(q((k + 1) % ring))), (u(i + 1), cut(q((k + 1) % ring))), (u(i + 1), cut(q(k)))]); of.append(0)
    for i in (0, W - 1):  # the ends of the layers
        for k in range(N - 1):
            a, b = i * ring + k, i * ring + ring - 1 - k; faces.append((a, a + 1, b - 1, b)); c = .5 + (.5 if i else -.5) * shown; uvs.append([(c, cut(k)), (c, cut(k + 1)), (c, cut(k + 1)), (c, cut(k))]); of.append(0)
    give(made(name, points, faces, uvs, [fur], of))

# ------------------------------------------------ the user's fang and knife
def lay(o, long):
    """Along y, the flat side down, on the ground, true to size."""
    c = np.array([v.co[:] for v in o.data.vertices]); mid = c.mean(0); w, e = np.linalg.eigh(np.cov((c - mid).T)); m = np.stack([e[:, 1], e[:, 2], e[:, 0]]); m[0] *= np.linalg.det(m); c = (c - mid) @ m.T
    k = long / (c[:, 1].max() - c[:, 1].min()); c *= k; c[:, 2] -= c[:, 2].min(); c[:, 0] -= (c[:, 0].min() + c[:, 0].max()) / 2; c[:, 1] -= (c[:, 1].min() + c[:, 1].max()) / 2; o.data.vertices.foreach_set("co", c.astype(np.float32).ravel()); o.data.update()
def lighter(o, share): m = o.modifiers.new("d", "DECIMATE"); m.ratio = share; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="d")
def fang():
    o = user("Fang"); lay(o, .078); lighter(o, .5); o.name = o.data.name = "Fang"; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new("fang")); keep(smaller(pixels(f"{SRC}/Fang/fang_basecolor.jpg"), 256), "fang"); give(o)
def hunter_knife():
    o = user("HunterKnife"); lay(o, .30)
    y = np.array([v.co.y for v in o.data.vertices]); x = np.array([v.co.x for v in o.data.vertices]); wide = lambda s: np.ptp(x[s]) if s.any() else 0
    lighter(o, .55); o.name = o.data.name = "HunterKnife"; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new("hunter_knife"))
    for of, to in (("basecolor", ""), ("normal", "_n")): keep(smaller(pixels(f"{SRC}/HunterKnife/hunterknife_{of}.jpg"), 512), "hunter_knife" + to, bool(to))
    give(o)

# ------------------------------------------------ ours
def tube(rows, ring, u0, u1, points, faces, uvs, flat=0):
    k0 = len(points)
    for y, rx, rz, x, z in rows:
        for k in range(ring): a = 2 * math.pi * k / ring; points.append((x + rx * math.cos(a), y, z + rz * math.sin(a)))
    ys = [r[0] for r in rows]; v = lambda y: (y - min(ys)) / (max(ys) - min(ys) + 1e-9)
    for i in range(len(rows) - 1):
        for k in range(ring):
            a, b = k0 + i * ring + k, k0 + i * ring + (k + 1) % ring; faces.append((a, b, b + ring, a + ring)); f = lambda k: u0 + (u1 - u0) * k / ring; uvs.append([(f(k), v(ys[i])), (f(k + 1), v(ys[i])), (f(k + 1), v(ys[i + 1])), (f(k), v(ys[i + 1]))])
    for i in (0, len(rows) - 1): faces.append(tuple(k0 + i * ring + k for k in range(ring))); uvs.append([((u0 + u1) / 2, v(ys[i]))] * ring)
def old_knife():
    """Left half of the picture: rust. Right half: a handle of grey wood with a crack, wound with a thin cord near the blade."""
    fresh(); n = 256; a = np.zeros((n, n, 3)); rust = np.clip(.5 + .28 * noise(n, 9) + .16 * noise(n, 2), 0, 1)[..., None]; a[:] = np.array((.20, .19, .18)) * (1 - rust) + np.array((.36, .17, .08)) * rust
    y, x = np.mgrid[0:n, 0:n] / n; bright = np.clip(1 - np.abs(x - .06) / .05, 0, 1)[..., None] * np.clip(.6 + .3 * noise(n, 5), 0, 1)[..., None]; a = a * (1 - .6 * bright) + np.array((.52, .50, .46)) * .6 * bright
    grain = .5 + .22 * np.sin(x * 190 + 5 * soft(noise(n, 12), 6)) + .12 * noise(n, 1); wood = np.stack([.33 + .13 * grain, .26 + .11 * grain, .19 + .08 * grain], -1); wood[(np.abs(x - .73 - .01 * np.sin(y * 21)) < .006) & (y < .62)] = (.07, .05, .04)
    cord = (y > .72) & (y < .94); wood[cord] = (np.array((.34, .27, .17)) * (.55 + .6 * np.abs(np.sin(y * 170 + x * 9)))[..., None])[cord]; a[:, n // 2:] = wood[:, n // 2:]; keep(a, "old_knife")
    points, faces, uvs = [], [], []; tube([(-.115, .0100, .0072, 0, .0095), (-.112, .0125, .0090, 0, .0095), (-.06, .0128, .0092, .001, .0095), (-.01, .0118, .0086, .0005, .0095), (0, .0112, .008, 0, .0095)], 10, .52, .98, points, faces, uvs)
    k0 = len(points); m = 9  # the blade: short, broken off at the point, notched
    for i in range(m + 1):
        t = i / m; y = -.002 + .118 * t; back = .0105 - .002 * t; edge = -.0125 + .003 * t + (.0016 if i in (4, 7) else 0) + .012 * max(0, t - .86) / .14; h = .0017 * (1 - .4 * t); points.extend(((back, y, .0095 + h), (edge * .3, y, .0095 + h * .9), (edge, y, .0095), (edge * .3, y, .0095 - h * .9), (back, y, .0095 - h)))
    for i in range(m):
        for k in range(5): a, b = k0 + i * 5 + k, k0 + i * 5 + (k + 1) % 5; faces.append((a, b, b + 5, a + 5)); f = (.42, .25, .04, .25, .42, .42); uvs.append([(f[k], i / m), (f[k + 1], i / m), (f[k + 1], (i + 1) / m), (f[k], (i + 1) / m)])
    faces.append(tuple(k0 + m * 5 + k for k in range(5))); uvs.append([(.3, .97)] * 5); give(made("OldKnife", points, faces, uvs, ["old_knife"]))
def meat():
    """A piece as long as a hand, wrapped in the sheath of a bamboo shoot, the red of it seen at the open end. Left three quarters of the picture: the sheath; the rest: meat."""
    fresh(); n = 256; y, x = np.mgrid[0:n, 0:n] / n; streak = .5 + .20 * np.sin(x * 260 + 2 * noise(n, 14)) + .10 * noise(n, 1); spots = np.clip(noise(n, 3) - 1.0, 0, 1.2) * .5
    a = np.stack([.56 + .17 * streak - .30 * spots, .44 + .15 * streak - .30 * spots, .25 + .10 * streak - .17 * spots], -1); fat = np.clip(noise(n, 5) - .75, 0, 1)[..., None]; red = np.array((.40, .075, .065)) * (1 + .16 * noise(n, 3))[..., None]; red = red * (1 - fat) + np.array((.80, .66, .56)) * fat; a[:, n * 3 // 4:] = red[:, n * 3 // 4:]; keep(a, "meat")
    points, faces, uvs, of = [], [], [], []; rows = []
    for t in np.linspace(0, 1, 11): bulge = 1 - abs(t * 2 - 1) ** 3 * .45; tie = 1 - .13 * math.exp(-((t - .34) / .035) ** 2) - .13 * math.exp(-((t - .70) / .035) ** 2); rows.append((-.070 + .135 * t, .038 * bulge * tie, .020 * bulge * tie, 0, .021))
    tube(rows, 14, 0, .74, points, faces, uvs); of += [0] * len(faces); k = len(faces)
    tube([(.052, .028, .013, 0, .021), (.070, .029, .0135, .001, .020), (.079, .022, .010, .001, .019)], 12, .77, .98, points, faces, uvs); of += [0] * (len(faces) - k)
    for y0 in (-.070 + .135 * .34, -.070 + .135 * .70):  # tied with straw
        k0, k = len(points), len(faces); r = 14
        for i in range(r):
            q = 2 * math.pi * i / r; c = V((.0355 * math.cos(q), y0, .021 + .0186 * math.sin(q))); out = V((math.cos(q), 0, math.sin(q)))
            for e in range(4): h = math.pi / 2 * e; points.append(tuple(c + out * (.0022 * math.cos(h)) + V((0, .0030 * math.sin(h), 0))))
        for i in range(r):
            for e in range(4): p, s = k0 + i * 4, k0 + (i + 1) % r * 4; faces.append((p + e, p + (e + 1) % 4, s + (e + 1) % 4, s + e)); uvs.append([(i * .1, e * .1)] * 4)
        of += [1] * (len(faces) - k)
    for q in points[:]: pass
    o = made("Meat", points, faces, uvs, ["meat", "straw"], of); low = min(v.co.z for v in o.data.vertices)
    for v in o.data.vertices: v.co.z = max(v.co.z - low, .0) if v.co.z - low > .004 else (v.co.z - low) * .5 + .001
    give(o)
def folded_map():
    """Folded twice each way: four leaves that do not lie quite on each other. The picture is worn paper, a corner of the painted road on it."""
    fresh(); n = 256; y, x = np.mgrid[0:n, 0:n] / n; a = np.array((.74, .64, .46)) * (1 + .045 * noise(n, 20) + .03 * noise(n, 2))[..., None]; rim = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)); a *= (.80 + .20 * np.clip(rim / .06, 0, 1))[..., None]
    for c in (.335, .665): a *= (1 - .16 * np.exp(-((x - c) / .006) ** 2))[..., None]
    ink = np.zeros((n, n)); road = .5 + .17 * np.sin(y * 5 + .6) + .03 * np.sin(y * 17); ink = np.maximum(ink, np.exp(-((np.abs(x - road) - .022) / .006) ** 2) * .8)
    for cx, cy, s in ((.2, .7, .07), (.28, .62, .06), (.8, .33, .08), (.72, .24, .06), (.84, .72, .07), (.17, .25, .06)):  # hills, as a brush makes them
        h = cy + s * np.exp(-((x - cx) / (s * .7)) ** 2); ink = np.maximum(ink, np.exp(-((y - h) / .008) ** 2) * (np.abs(x - cx) < s * 1.5) * .75)
    a = a * (1 - ink[..., None]) + np.array((.09, .075, .06)) * ink[..., None]; keep(a, "map_folded")
    points, faces, uvs = [], [], []; g = 6
    for leaf in range(4):
        z0, dx, dy, r = .0007 + leaf * .0019, .0012 * ((leaf * 7) % 3 - 1), .0010 * ((leaf * 5) % 3 - 1), (leaf - 1.5) * .008; k0 = len(points)
        for lay_ in (0, 1):
            for j in range(g + 1):
                for i in range(g + 1): u, v = i / g, j / g; px, py = (u - .5) * .165, (v - .5) * .115; points.append((px + dx - py * r, py + dy + px * r, z0 + lay_ * .0009 + leaf * .0011 * (abs(u - .5) * 2) ** 3 + .0012 * leaf * (v ** 4)))
        s = (g + 1) ** 2
        for j in range(g):
            for i in range(g):
                a, b = k0 + j * (g + 1) + i, k0 + (j + 1) * (g + 1) + i; c = [(i / g, j / g), ((i + 1) / g, j / g), ((i + 1) / g, (j + 1) / g), (i / g, (j + 1) / g)]; faces.append((a + s, a + 1 + s, b + 1 + s, b + s)); uvs.append(c); faces.append((a, b, b + 1, a + 1)); uvs.append([c[0], c[3], c[2], c[1]])
        rim_ = [(i, 0) for i in range(g)] + [(g, i) for i in range(g)] + [(g - i, g) for i in range(g)] + [(0, g - i) for i in range(g)]
        for q, (i, j) in enumerate(rim_): i2, j2 = rim_[(q + 1) % len(rim_)]; a, b = k0 + j * (g + 1) + i, k0 + j2 * (g + 1) + i2; faces.append((a, b, b + s, a + s)); uvs.append([(i / g, j / g), (i2 / g, j2 / g)] * 1 + [(i2 / g, j2 / g), (i / g, j / g)])
    give(made("FoldedMap", points, faces, uvs, ["map_folded"], smooth=False))

wolf_fur(); folded("FoldedBear", "bear_fur", .34, .235, .0115, .46); folded("FoldedWolf", "wolf_fur", .26, .175, .0085, .44); fang(); hunter_knife(); old_knife(); meat(); folded_map()
