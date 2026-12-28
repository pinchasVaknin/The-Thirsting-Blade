"""The horse of a trader: a small, strong mountain horse, bay, thick black mane and tail, that rests one hind leg. Built as one soft body out of
balls and tubes, with a few bones for Horse.cs (Neck, Head, Tail0..2, EarL, EarR, Chest). It looks to -y, stands on z = 0.
Usage: blender -b --factory-startup -P make_horse.py -- <Assets/Game/Art> [folder for pictures]"""
import bpy, sys, os, math, random
import numpy as np
from mathutils import Vector as V, noise

ARGS = sys.argv[sys.argv.index("--") + 1:]; ART = ARGS[0]
bpy.ops.wm.read_factory_settings(use_empty=True); RND = random.Random(4)

def put(name, vs, fs):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(v) for v in vs], [], fs); m.update(); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o

def tube(pts, n=20, caps=True):
    """Rings of (centre, half width across, half height in the plane of the horse): a limb or a trunk."""
    vs, fs = [], []; c = [V(p[0]) for p in pts]
    for i, (_, a, b) in enumerate(pts):
        d = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized(); x = V((1, 0, 0)); u = d.cross(x).normalized(); x = u.cross(d).normalized()
        vs += [c[i] + x * a * math.cos(2 * math.pi * k / n) + u * b * math.sin(2 * math.pi * k / n) for k in range(n)]
    for i in range(len(c) - 1): fs += [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for k in range(n)]
    if caps: fs += [tuple(range(n))[::-1], tuple(range((len(c) - 1) * n, len(c) * n))]
    return put("part", vs, fs)

def ball(at, r):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, location=at); o = bpy.context.object; o.scale = r; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o

# ---------------------------------------------------------------- the body: metres, withers at 1.33
SPINE = [((0, .80, 1.02), .10, .12), ((0, .70, 1.03), .205, .235), ((0, .52, 1.03), .245, .275), ((0, .30, 1.00), .240, .265), ((0, .05, .965), .265, .290), ((0, -.18, .960), .265, .300), ((0, -.38, .985), .235, .305), ((0, -.56, 1.00), .185, .255), ((0, -.68, 1.00), .10, .15)]
NECK = [((0, -.36, 1.07), .13, .25), ((0, -.52, 1.17), .115, .235), ((0, -.68, 1.25), .095, .190), ((0, -.83, 1.31), .080, .155), ((0, -.94, 1.345), .072, .125)]  # carried low, at rest
HEAD = [((0, -.90, 1.40), .070, .080), ((0, -.965, 1.345), .098, .128), ((0, -1.03, 1.255), .092, .125), ((0, -1.09, 1.155), .070, .095), ((0, -1.14, 1.065), .056, .072), ((0, -1.175, .995), .058, .066), ((0, -1.195, .945), .046, .048)]
def fore(x, y, step=0.0):
    return [((x * .85, y - .02, 1.02), .085, .16), ((x, y, .86), .080, .125), ((x, y + .015, .70), .060, .082), ((x, y, .52), .043, .052), ((x, y - .012, .43), .047, .054), ((x, y - .002, .36), .035, .040), ((x, y + .004, .22), .029, .036), ((x, y - .002, .145), .036, .043), ((x, y - .030, .095), .032, .037), ((x, y - .055, .055), .045, .055)]
def hind(x, y, rests=False):
    k = 1 if rests else 0; dz, dy = .055 * k, -.09 * k
    return [((x * .75, y - .05, 1.04), .13, .24), ((x, y - .08, .86), .115, .20), ((x * 1.04, y - .095, .72), .082, .135), ((x, y - .01, .60 + dz * .4), .056, .080), ((x, y + .090 + dy * .3, .50 + dz), .045, .066), ((x, y + .095 + dy * .5, .43 + dz), .040, .055), ((x, y + .075 + dy * .8, .30 + dz), .031, .040), ((x, y + .060 + dy, .165 + dz * .9), .037, .044), ((x, y + .030 + dy * 1.1, .105 + dz * .7), .032, .037), ((x, y + .0 + dy * 1.3, .058 + dz * .5), .045, .052)]
FEET = [(.155, -.42, 0), (-.150, -.46, 0), (.150, .62, 1), (-.155, .66, 0)]
parts = [tube(SPINE, 28), tube(NECK, 24), tube(HEAD, 22)]
for i, (x, y, k) in enumerate(FEET): parts.append(tube(fore(x, y) if i < 2 else hind(x, y, bool(k)), 16))
parts += [ball((0, -.40, 1.235), (.075, .20, .085)), ball((0, .52, 1.17), (.19, .24, .13)), ball((0, -.60, .93), (.17, .14, .17))]
for s in (-1, 1):
    parts += [ball((s * .155, .50, .97), (.115, .24, .25)), ball((s * .165, -.44, .98), (.085, .15, .23)), ball((s * .062, -.985, 1.245), (.038, .078, .088)), ball((s * .074, -1.005, 1.335), (.026, .032, .028)), ball((s * .030, -1.183, .985), (.030, .030, .034))]
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); body = bpy.context.object; body.name = "Horse_LOD0"
r = body.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .0125; s = body.modifiers.new("s", "SMOOTH"); s.factor = .5; s.iterations = 9
bpy.ops.object.modifier_apply(modifier="r"); bpy.ops.object.modifier_apply(modifier="s")

# ---------------------------------------------------------------- what is put on it: ears, eyes, hooves, mane, tail, the harness
def ear(s):
    rows = [(0, .028), (.35, .034), (.7, .024), (1, .003)]; base = V((s * .045, -.925, 1.445)); up = V((s * .18, .10, 1)).normalized(); vs, fs = [], []
    for t, w in rows: vs += [base + up * .125 * t + V((math.cos(a) * w, -math.sin(a) * w * .8 + .012, 0)) for a in [math.pi * (k / 6 * 1.5 - .25) for k in range(7)]]
    for i in range(3): fs += [(i * 7 + k, i * 7 + k + 1, i * 7 + 8 + k, i * 7 + 7 + k) for k in range(6)]
    return put("ear" + "LR"[s > 0], vs, fs)
ears = [ear(-1), ear(1)]
eyes = [ball((s * .0905, -1.006, 1.325), (.010, .019, .015)) for s in (-1, 1)]
hooves = []
for i, (x, y, k) in enumerate(FEET):
    p = fore(x, y)[-1][0] if i < 2 else hind(x, y, bool(k))[-1][0]; lift = .03 if k else 0; n = 16; vs = []
    for z, r_, f in ((.075, .046, 0), (.0, .060, -.022)): vs += [(p[0] + math.cos(2 * math.pi * a / n) * r_, p[1] + f + math.sin(2 * math.pi * a / n) * r_ * 1.12, z + lift + (.028 * (1 - math.sin(2 * math.pi * a / n)) * .5 if k and z == 0 else 0) - (lift if k and math.sin(2 * math.pi * a / n) < -.3 and z == 0 else 0)) for a in range(n)]
    hooves.append(put("hoof", vs, [(a, (a + 1) % n, n + (a + 1) % n, n + a) for a in range(n)] + [tuple(range(n))[::-1], tuple(range(n, 2 * n))]))

def lock(root, way, long, wide, fall, n=5):
    """One flat strand of hair that hangs down."""
    root, way = V(root), V(way).normalized(); across = way.cross(V((0, 0, 1))); across = across.normalized() if across.length > .1 else V((0, 1, 0)); vs, fs = [], []; bend = RND.uniform(-.3, .3)
    for i in range(n + 1):
        t = i / n; c = root + way * long * (t - .45 * fall * t * t) + V((0, 0, -1)) * long * fall * (.25 * t + .75 * t * t) + across * bend * .04 * math.sin(3 * t); w = wide * (1 - .75 * t ** 2); vs += [c - across * w, c + across * w]
    for i in range(n): fs.append((2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2))
    return vs, fs
def hair(name, locks):
    vs, fs = [], []
    for a, b in locks: fs += [tuple(k + len(vs) for k in f) for f in b]; vs += a
    return put(name, vs, fs)
crest = [V((0, -.33, 1.315)), V((0, -.48, 1.385)), V((0, -.64, 1.440)), V((0, -.80, 1.468)), V((0, -.905, 1.485))]
def on_crest(t): t *= len(crest) - 1; i = min(int(t), len(crest) - 2); return crest[i].lerp(crest[i + 1], t - i)
mane = hair("mane", [lock(on_crest(t) + V((RND.uniform(-.008, .012), 0, RND.uniform(-.03, -.005))), (1 if RND.random() < .84 else -1, RND.uniform(-.25, .25), .25), RND.uniform(.22, .31), RND.uniform(.018, .032), 1.0) for t in [RND.random() for _ in range(190)]])
forelock = hair("forelock", [lock((RND.uniform(-.03, .03), -.925, 1.475), (RND.uniform(-.35, .35), -1, .1), RND.uniform(.16, .24), .016, 1.0, 4) for _ in range(26)])
tail = hair("tail", [lock((RND.uniform(-.03, .03), .80 + RND.uniform(-.01, .02), 1.13 - k * .10 + RND.uniform(-.03, .03)), (RND.uniform(-.35, .35), 1, .1), RND.uniform(.60, .80) - k * .06, RND.uniform(.02, .034), 1.22, 7) for k in (0, 1, 2, 3) for _ in range(38)])

def ringed(rows, n=22):  # straps and the blanket: rings of (y, z, width, height, from, to in turns)
    vs, fs = [], []
    for c, a, b in rows: vs += [V(c) + V((a * math.cos(t), 0, b * math.sin(t))) for t in [math.pi * (-.10 + 1.20 * k / n) for k in range(n + 1)]]
    m = n + 1
    for i in range(len(rows) - 1): fs += [(i * m + k, i * m + k + 1, i * m + m + k + 1, i * m + m + k) for k in range(n)]
    return vs, fs
blanket = put("blanket", *ringed([((0, y, 1.0), w, h) for y, w, h in ((-.27, .284, .292), (-.15, .292, .292), (0, .294, .285), (.14, .284, .284), (.27, .268, .284))]))
def strap(pts, r=.0075, n=5):
    vs, fs = [], []; pts = [V(p) for p in pts]
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = d.cross(V((.3, .2, 1))).normalized(); b = d.cross(a); vs += [p + a * r * math.cos(2 * math.pi * k / n) + b * r * math.sin(2 * math.pi * k / n) for k in range(n)]
    for i in range(len(pts) - 1): fs += [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for k in range(n)]
    return vs, fs
def loop(c, a, b, tilt, n=20): return [V(c) + V((a * math.cos(t), 0, b * math.sin(t))) + V((0, math.sin(t) * tilt, 0)) for t in [2 * math.pi * k / n for k in range(n + 1)]]
halter = [strap(loop((0, -1.105, 1.12), .078, .070, .058)), strap(loop((0, -.945, 1.385), .096, .13, .055))] + [strap([(s * .080, -1.085, 1.135), (s * .100, -1.03, 1.25), (s * .100, -.955, 1.36)]) for s in (-1, 1)] + [strap([(0, -1.145, 1.055), (.02, -1.18, .90), (.03, -1.21, .72), (.02, -1.25, .60), (.0, -1.31, .60), (.0, -1.37, .74), (.0, -1.42, .95)], .007)]
girth = [strap(loop((0, -.06, .96), .288, .318, 0, 26), .010)]
harness = hair("harness", halter + girth)

# ---------------------------------------------------------------- colour: u is how dark (0 bay .. 1 black), v runs along the hair
def dark(p):
    legs = 0 if p.z > .66 else min(1, (.66 - p.z) / .18); muzzle = max(0, min(1, (1.10 - p.z) / .12)) if p.y < -1.0 else 0; back = max(0, 1 - abs(p.x) / .035) * .6 if p.z > 1.2 and p.y > -.35 else 0; belly = -.18 if p.z < .80 and -.4 < p.y < .5 and p.z > .6 else 0
    return min(.97, max(.03, .20 + .22 * noise.noise(p * 2.3) + belly + max(legs * .8, muzzle * .75, back)))
def paint(o, how, mat):
    m = o.data; uv = m.uv_layers.new(name="UVMap") if not m.uv_layers else m.uv_layers[0]
    for l in m.loops: p = m.vertices[l.vertex_index].co; uv.data[l.index].uv = how(p, l)
    m.materials.clear(); m.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
    for f in m.polygons: f.use_smooth = True
coat = lambda p, l: (dark(p), (p.y * 1.1 + p.z * .8 + abs(p.x) * .5) % 50)
paint(body, coat, "horse")
for o in ears: paint(o, lambda p, l: (.45, p.z * 3), "horse")
for o in eyes: paint(o, lambda p, l: (.5, .5), "horse_eye")
for o in hooves: paint(o, lambda p, l: (.5, .5), "horse_hoof")
for o in (mane, forelock, tail): paint(o, lambda p, l: (.99, (p.z * 2 + p.y) % 50), "horse_hair")
paint(blanket, lambda p, l: (p.x * 1.5 + p.z, p.y * 1.5), "horse_cloth"); paint(harness, lambda p, l: (p.x, p.z), "horse_rope")

# ---------------------------------------------------------------- bones and who follows them
arm = bpy.data.objects.new("Armature", bpy.data.armatures.new("Armature")); bpy.context.scene.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT")
BONES = {"Root": ((0, .1, .9), (0, -.2, .9), None), "Chest": ((0, .0, 1.0), (0, -.3, 1.0), "Root"), "Neck": ((0, -.42, 1.12), (0, -.90, 1.36), "Root"), "Head": ((0, -.90, 1.38), (0, -1.19, .95), "Neck"),
         "EarL": ((-.045, -.925, 1.445), (-.065, -.91, 1.57), "Head"), "EarR": ((.045, -.925, 1.445), (.065, -.91, 1.57), "Head"),
         "Tail0": ((0, .80, 1.13), (0, .87, .95), "Root"), "Tail1": ((0, .87, .95), (0, .90, .70), "Tail0"), "Tail2": ((0, .90, .70), (0, .91, .40), "Tail1")}
for n, (a, b, up) in BONES.items():
    e = arm.data.edit_bones.new(n); e.head, e.tail = a, b
    if up: e.parent = arm.data.edit_bones[up]
bpy.ops.object.mode_set(mode="OBJECT")
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
def of_body(p):
    neck = ss(-.34, -.72, p.y) if p.z > .80 else 0; head = ss(-.86, -.99, p.y + (p.z - 1.36) * .35) if p.y < -.80 else 0; w = {"Head": head, "Neck": neck * (1 - head)}; left = 1 - sum(w.values())
    chest = left * .8 * ss(.45, .1, p.y) * ss(.66, .80, p.z); return {**w, "Chest": chest, "Root": left - chest}
def of_tail(p): a, b = ss(1.02, .88, p.z), ss(.78, .60, p.z); return {"Tail0": 1 - a, "Tail1": a * (1 - b), "Tail2": b}
def weigh(o, how):
    g = {n: o.vertex_groups.new(name=n) for n in BONES}
    for v in o.data.vertices:
        for n, w in how(v.co).items():
            if w > .001: g[n].add([v.index], w, "REPLACE")
weigh(body, of_body); weigh(ears[0], lambda p: {"EarL": 1}); weigh(ears[1], lambda p: {"EarR": 1}); weigh(tail, of_tail); weigh(blanket, of_body)
for o in (mane, harness): weigh(o, of_body)
for o in eyes + [forelock]: weigh(o, lambda p: {"Head": 1})
for o in hooves: weigh(o, lambda p: {"Root": 1})

def thin(o, share):
    if share >= 1: return
    bpy.context.view_layer.objects.active = o; d = o.modifiers.new("d", "DECIMATE"); d.ratio = share; bpy.ops.object.modifier_apply(modifier="d")
rest = [*ears, *eyes, *hooves, mane, forelock, tail, blanket, harness]; made = []
for version, (share, small) in enumerate(((.42, 1), (.10, .5), (.025, .22))):
    group = []
    for o in [body] + rest:
        c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c)
        if o is body: thin(c, share)
        elif version and o in (mane, forelock, tail):  # fewer and wider strands
            per = {mane: 5, forelock: 4, tail: 7}[o]; c.data = c.data.copy(); keep = 2 if version == 1 else 5; import bmesh; bm = bmesh.new(); bm.from_mesh(c.data); bm.faces.ensure_lookup_table(); gone = [f for f in bm.faces if (f.index // per) % keep]
            bmesh.ops.delete(bm, geom=gone, context="FACES"); bm.to_mesh(c.data); bm.free()
        elif version: thin(c, small)
        group.append(c)
    for o in bpy.data.objects: o.select_set(o in group)
    bpy.context.view_layer.objects.active = group[0]; bpy.ops.object.join(); j = bpy.context.object; j.name = j.data.name = f"Horse_LOD{version}"; made.append(j)
for o in [body] + rest: bpy.data.objects.remove(o)
for v, j in enumerate(made): j.name = f"Horse_LOD{v}"; j.parent = arm; j.modifiers.new("Armature", "ARMATURE").object = arm
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/Horse.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False)
print("## Horse tris", [sum(len(f.vertices) - 2 for f in j.data.polygons) for j in made], [m.name for m in made[0].data.materials])

# the coat: from bay to black, short hair along it
w, h = 256, 512; g = np.random.default_rng(3); u = np.linspace(0, 1, w)[None, :, None] * np.ones((h, 1, 1)); fur = g.random((h, 1)) * np.ones((1, w)) + .35 * g.random((h, w)); fur = (fur - fur.mean()) / fur.std()
bay, deep, black = (np.array(c) for c in ((.36, .205, .115), (.19, .098, .055), (.045, .036, .034))); t = u * 2; rgb = np.where(t < 1, bay + (deep - bay) * t, deep + (black - deep) * (t - 1)); rgb = np.clip(rgb * (1 + .045 * fur[..., None]), 0, 1)
img = bpy.data.images.new("horse", w, h); img.pixels = np.concatenate([rgb, np.ones((h, w, 1))], 2).astype(np.float32).ravel(); img.filepath_raw = f"{ART}/Textures/horse.png"; img.file_format = "PNG"; img.save()

if len(ARGS) > 1:
    look = {"horse_eye": (.01, .008, .008), "horse_hoof": (.09, .075, .06), "horse_hair": (.012, .010, .010), "horse_cloth": (.03, .055, .16), "horse_rope": (.42, .33, .19)}
    for m in bpy.data.materials:
        m.use_nodes = True; b = m.node_tree.nodes.get("Principled BSDF"); b.inputs["Roughness"].default_value = .25 if m.name == "horse_eye" else .62
        if m.name == "horse": x = m.node_tree.nodes.new("ShaderNodeTexImage"); x.image = img; m.node_tree.links.new(x.outputs[0], b.inputs[0])
        else: b.inputs[0].default_value = (*look[m.name], 1)
    for j in made[1:]: j.hide_render = True
    sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 900, 700; wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.55, .65, .85, 1)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 4; sun.rotation_euler = (math.radians(50), 0, math.radians(35)); sc.collection.objects.link(sun); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 42
    for n, eye, at in (("side", (3.6, -.1, 1.2), (0, -.15, .8)), ("front", (1.9, -3.2, 1.5), (0, -.2, .85)), ("back", (-2.4, 2.9, 1.5), (0, 0, .8)), ("head", (1.0, -1.9, 1.35), (0, -1.0, 1.22))):
        cam.location = eye; cam.rotation_euler = (V(at) - V(eye)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{ARGS[1]}/horse_{n}.png"; bpy.ops.render.render(write_still=True)
