"""Builds props and plants as FBX.
Usage: blender -b --factory-startup -P build_models.py -- <group> <art dir> <projects dir> [props...]   group = props | plants"""
import bpy, bmesh, sys, os, math, re, base64, struct, random
import numpy as np
from mathutils import Vector, Matrix

GROUP, ART, SRC = sys.argv[sys.argv.index("--") + 1:][:3]
ONLY = sys.argv[sys.argv.index("--") + 4:] # names of single props
OUT, TEX = os.path.join(ART, "Models"), os.path.join(ART, "Textures")
os.makedirs(OUT, exist_ok=True)
random.seed(4)

# ---------------------------------------------------------------- helpers
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name):
    """Material slot named after the Unity material that will replace it."""
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = f"{TEX}/{name}.png"
    if os.path.exists(p):
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True)
        m.node_tree.links.new(t.outputs[0], m.node_tree.nodes["Principled BSDF"].inputs[0])
    return m

def obj(name, verts, faces, material, uvs=None, smooth=False):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.materials.append(mat(material))
    if uvs is not None:
        l = me.uv_layers.new(name="UVMap")
        for lp in me.loops: l.data[lp.index].uv = uvs[lp.vertex_index]
    if smooth: me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o

def box_uv(o, scale=.5):
    """World-size box projection so texel density is the same on every prop."""
    me = o.data; l = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        n = p.normal; a = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co
            l.data[li].uv = ((c.y, c.z) if a == 0 else (c.x, c.z) if a == 1 else (c.x, c.y)); l.data[li].uv *= scale

def box(size, at, material, bevel=.015, rot=None, uv=.5):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect="EDGES")
    me = bpy.data.meshes.new("b"); bm.to_mesh(me); bm.free(); me.materials.append(mat(material))
    o = bpy.data.objects.new("b", me); bpy.context.collection.objects.link(o); box_uv(o, uv)
    me.transform(Matrix.Translation(at) @ (rot.to_4x4() if rot else Matrix()))
    return o

def tube(points, radii, material, seg=12, uv=(1, 1), cap=True, squash=1.0, smooth=True):
    """Lofts rings along a poly-line. A radius may be a number or (rx, ry)."""
    vs, uvs, fs = [], [], []; L = 0
    for i, p in enumerate(points):
        p = Vector(p); d = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
        a = d.orthogonal().normalized() if abs(d.z) < .9 else Vector((1, 0, 0)); a = (a - d * a.dot(d)).normalized(); b = d.cross(a)
        if i: L += (p - Vector(points[i - 1])).length
        r = radii[i]; rx, ry = r if isinstance(r, tuple) else (r, r * squash)
        for s in range(seg + 1):
            t = 2 * math.pi * s / seg; vs.append(p + a * math.cos(t) * rx + b * math.sin(t) * ry); uvs.append((s / seg * uv[0], L * uv[1]))
    w = seg + 1
    for i in range(len(points) - 1):
        for s in range(seg): fs.append((i * w + s, i * w + s + 1, (i + 1) * w + s + 1, (i + 1) * w + s))
    if cap: fs += [tuple(range(seg))[::-1], tuple((len(points) - 1) * w + s for s in range(seg))]
    return obj("t", vs, fs, material, uvs, smooth)

def join(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name
    return o

def recalc(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()

def export(name, objs, armature=False):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=not armature, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE")
    print("##", name, "tris", sum(len(p.vertices) - 2 for o in objs if o.type == "MESH" for p in o.data.polygons), flush=True)

def lods(name, base, ratios):
    out = [base]; base.name = name + "_LOD0"
    for i, r in enumerate(ratios, 1):
        c = base.copy(); c.data = base.data.copy(); c.name = f"{name}_LOD{i}"; bpy.context.collection.objects.link(c)
        d = c.modifiers.new("d", "DECIMATE"); d.ratio = r; bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier="d"); out.append(c)
    export(name, out)

# ---------------------------------------------------------------- props
def katana():
    """Origin at the guard; blade runs along +Y (Unity +Z after export), edge faces -Z. SwordMark.cs lays its skin over the same rings."""
    n, L = 44, .72; vs, uv, fs = [], [], []
    across = (0, .68, .965, 1, .965, .68, 0) # on the picture blade.png: edge, ridge, back, and round to the edge again
    for i in range(n + 1):
        t = i / n; y = t * L; sori = .018 * (1 - (2 * t - 1) ** 2) * -1 + .012 * t
        w = .031 - .008 * t; th = .0034 - .001 * t
        k = min(1, max(0, (t - .945) / .055)); edge = -w * (1 - k) ** .7; ridge = -w * .32 * (1 - k * .8)
        for (px, pz), v in zip(((0, edge), (th, ridge), (th * .8, 0), (0, .0025), (-th * .8, 0), (-th, ridge)), across):
            vs.append((px, y, pz + sori + .012 * k)); uv.append((t, v))
    for i in range(n):
        for s in range(6): fs.append((i * 6 + s, (i + 1) * 6 + s, (i + 1) * 6 + (s + 1) % 6, i * 6 + (s + 1) % 6))
    fs.append(tuple(n * 6 + s for s in range(6)))
    blade = obj("b", vs, fs, "blade", uv, True)
    # Round along the blade, sharp at its edge, ridge and back.
    for e in blade.data.edges:
        a, b = e.vertices; e.use_edge_sharp = a % 6 == b % 6 or min(a, b) >= n * 6
    # The guard: four soft lobes of iron with a rim of brass, two slots for the small knives.
    def lobes(r, y, material, inner=0, thick=.0022):
        seg, v2, f2 = 64, [], []
        for j in range(seg):
            a = 2 * math.pi * j / seg; out = r * (1 + .055 * math.cos(4 * a))
            for rad, h in ((inner * (1 + .055 * math.cos(4 * a)), thick), (out - .0012, thick), (out, thick * .4), (out, -thick * .4), (out - .0012, -thick), (inner * (1 + .055 * math.cos(4 * a)), -thick)):
                v2.append((rad * math.cos(a), y + h, rad * math.sin(a)))
        for j in range(seg):
            for s in range(6 if inner else 5): p, q = j * 6, (j + 1) % seg * 6; f2.append((p + s, q + s, q + (s + 1) % 6, p + (s + 1) % 6))
        return obj("g", v2, f2, material, [(v[0] * 12, v[2] * 12) for v in v2], True)
    def oval(cy, cz, material, r, h, x=0): return tube([(x, cy - h, cz), (x, cy, cz), (x, cy + h, cz)], [(r[0] * .8, r[1] * .9), r, (r[0] * .8, r[1] * .9)], material, 18)
    parts = [blade, lobes(.0345, 0, "iron", 0, .0021), lobes(.0372, 0, "brass", .0342, .0028),
             oval(.0035, -.010, "brass", (.0085, .0195), .0012), oval(-.0035, -.002, "brass", (.0125, .0185), .0012),
             tube([(0, .004, -.012), (0, .024, -.012), (0, .029, -.012)], [(.0055, .0172), (.0050, .0166), (.0043, .0160)], "brass", 16),
             tube([(0, -.255, .004), (0, -.19, .001), (0, -.10, 0), (0, -.008, -.003)], [(.0125, .0175), (.012, .0165), (.0118, .016), (.0135, .0185)], "tsuka", 14, (2, 8)),
             tube([(0, -.020, -.002), (0, -.014, -.002), (0, -.006, -.002)], [(.0136, .0186), (.0142, .0192), (.0142, .0192)], "iron", 18),
             tube([(0, -.268, .004), (0, -.262, .004), (0, -.248, .004)], [(.009, .013), (.0135, .0185), (.0135, .0185)], "iron", 18)]
    for side, y in ((1, -.075), (-1, -.165)): parts.append(tube([(side * .0118, y - .018, 0), (side * .0128, y, .001), (side * .0118, y + .018, 0)], [(.0008, .001), (.0022, .0036), (.0008, .001)], "brass", 8))
    o = join("Katana", parts); recalc(o); export("Katana", [o])
    pts = [(0, i / 8 * .74, -.012 + .018 * (1 - (2 * i / 8 - 1) ** 2) * -1 + .012 * i / 8) for i in range(9)]
    s = join("Saya", [tube(pts, [(.0125, .024 - .0004 * i) for i in range(9)], "saya", 14)]); recalc(s); export("Saya", [s])

def torii():
    P = "lacquer"; o = []
    for s in (-1, 1):
        o += [tube([(s * 2.05, 0, .25), (s * 1.92, 0, 4.4)], [.2, .17], P, 16, (1, .5)), tube([(s * 2.06, 0, -.6), (s * 2.05, 0, .34)], [.27, .25], "black", 16)]
    o += [box((4.9, .2, .3), (0, 0, 3.55), P), box((.32, .16, .62), (0, 0, 4.05), P)]
    for z, h, d, m, L in ((4.5, .26, .32, P, 5.5), (4.74, .2, .44, "black", 6.1)):
        vs, fs = [], []
        for i in range(17):
            u = i / 8 - 1; z0 = z + .3 * abs(u) ** 2.5
            for a, b in ((-d / 2, -h / 2), (d / 2, -h / 2), (d / 2, h / 2), (-d / 2, h / 2)): vs.append((u * L / 2, a, z0 + b))
        for i in range(16):
            for s in range(4): fs.append((i * 4 + s, i * 4 + (s + 1) % 4, i * 4 + 4 + (s + 1) % 4, i * 4 + 4 + s))
        fs += [(3, 2, 1, 0), (64, 65, 66, 67)]; b = obj("k", vs, fs, m); recalc(b); box_uv(b); o.append(b)
    export("Torii", [join("Torii", o)])

def house():
    """Minka farmhouse: stone plinth, timber frame, plaster and shoji walls, thatched hip roof, veranda."""
    W, D, H = 9.0, 6.4, 2.7; o = [box((W + 2, D + 2, 1.2), (0, 0, -.2), "rock", .05, uv=.35)]; base = .4
    xs = [-W / 2 + i * W / 5 for i in range(6)]; ys = [-D / 2 + i * D / 3 for i in range(4)]
    for x in xs:
        for y in (-D / 2, D / 2): o.append(box((.2, .2, H), (x, y, base + H / 2), "wood"))
    for y in ys[1:3]:
        for x in (-W / 2, W / 2): o.append(box((.2, .2, H), (x, y, base + H / 2), "wood"))
    for z in (base + .1, base + 1.95, base + H - .1):
        for y in (-D / 2, D / 2): o.append(box((W + .3, .15, .17), (0, y, z), "wood"))
        for x in (-W / 2, W / 2): o.append(box((.15, D + .3, .17), (x, 0, z), "wood"))
    for i in range(5):
        cx = (xs[i] + xs[i + 1]) / 2
        for y, front in ((-D / 2, True), (D / 2, False)):
            lower = "shoji" if front and i in (1, 2, 3) else "plaster"
            p = box((W / 5, .07, 1.85), (cx, y, base + 1.02), lower, 0, uv=.5 if lower == "plaster" else .55); o += [p, box((W / 5, .07, .7), (cx, y, base + 2.3), "plaster", 0)]
    for j in range(3):
        for x in (-W / 2, W / 2): o.append(box((.07, D / 3, H), (x, (ys[j] + ys[j + 1]) / 2, base + H / 2), "plaster", 0))
    o.append(box((W, 1.1, .1), (0, -D / 2 - .6, base + .02), "wood", uv=.8))
    for x in (xs[0], xs[2], xs[3], xs[5]): o.append(box((.14, .14, H - .1), (x, -D / 2 - 1.05, base + H / 2 - .05), "wood"))
    o += [box((1.6, .5, .22), (0, -D / 2 - 1.5, .28), "rock", .04)]
    # thatch: rings from the eaves to the ridge, slightly concave, with a thick lip
    rings = [(W / 2 + 1.35, D / 2 + 1.55, 2.62), (W / 2 + 1.5, D / 2 + 1.7, 2.78), (W / 2 + 1.42, D / 2 + 1.6, 3.12), (W / 2 + .35, D / 2 + .35, 3.95), (W / 2 - .7, D / 2 - 1.0, 5.0), (W / 2 - 1.7, .28, 6.35)]
    vs, fs, uv = [], [], []; per = 40
    for k, (a, b, z) in enumerate(rings):
        for s in range(per + 1):
            t = 2 * math.pi * s / per; c, q = math.cos(t), math.sin(t); m = (abs(c) ** 7 + abs(q) ** 7) ** (-1 / 7)
            jit = random.uniform(-.035, .035) if 0 < s < per else 0
            vs.append((c * m * a, q * m * b, z + base + jit)); uv.append((s / per * 16, k * 1.1))
    for k in range(len(rings) - 1):
        for s in range(per): fs.append((k * (per + 1) + s, k * (per + 1) + s + 1, (k + 1) * (per + 1) + s + 1, (k + 1) * (per + 1) + s))
    fs += [tuple(range(per))[::-1], tuple((len(rings) - 1) * (per + 1) + s for s in range(per))]
    o += [obj("r", vs, fs, "thatch", uv, True), tube([(-W / 2 + 1.2, 0, 6.35 + base), (W / 2 - 1.2, 0, 6.35 + base)], [.34, .34], "thatch", 10, (3, 1))]
    for i in range(5): x = -W / 2 + 1.8 + i * (W - 3.6) / 4; o += [box((.13, .13, 1.5), (x, s * .3, 6.42 + base), "wood", rot=Matrix.Rotation(s * .7, 3, "X")) for s in (-1, 1)]
    h = join("House", o); recalc(h); lods("House", h, [.45])

def lantern():
    o = [box((.62, .62, .5), (0, 0, .02), "rock", .05, uv=1), tube([(0, 0, .25), (0, 0, .4), (0, 0, 1.0), (0, 0, 1.1)], [.17, .13, .12, .18], "rock", 10, (1, 1)),
         tube([(0, 0, 1.08), (0, 0, 1.2)], [.2, .29], "rock", 6, smooth=False), box((.26, .26, .3), (0, 0, 1.36), "lantern_glow", 0)]
    o += [box((.07, .07, .32), (sx * .15, sy * .15, 1.36), "rock", .01, uv=1) for sx in (-1, 1) for sy in (-1, 1)]
    o += [tube([(0, 0, 1.5), (0, 0, 1.57), (0, 0, 1.72), (0, 0, 1.8)], [.36, .4, .16, .08], "rock", 6, smooth=False), tube([(0, 0, 1.78), (0, 0, 1.88), (0, 0, 1.98)], [.05, .08, .01], "rock", 8)]
    export("StoneLantern", [join("StoneLantern", o)])

def rocks():
    from mathutils import noise as mn
    for k in range(3):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1); off = Vector((k * 9.1, 3, 5))
        for v in bm.verts:
            p = v.co.copy(); d = mn.noise(p * .9 + off) * .45 + mn.noise(p * 2.3 + off) * .16 + mn.noise(p * 6 + off) * .04
            v.co = p * (1 + d); v.co.z *= .68 + .1 * k; v.co.x *= 1.25 - .15 * k
        me = bpy.data.meshes.new("r"); bm.to_mesh(me); bm.free(); me.materials.append(mat("rock")); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        o = bpy.data.objects.new("r", me); bpy.context.collection.objects.link(o); box_uv(o, .45); lods(f"Rock{k}", o, [.2])

def fence():
    o = [box((.12, .12, 1.4), (x, 0, .45), "wood") for x in (-1.2, 1.2)]
    o += [tube([(-1.32, .07, z), (1.32, .07, z + .02)], [.03, .027], "bamboo", 8, (1, .4)) for z in (.3, .62, .94)]
    o += [tube([(x, .0, -.1), (x + random.uniform(-.02, .02), .0, 1.06 + random.uniform(-.05, .05))], [.026, .024], "bamboo", 7, (1, .4)) for x in np.linspace(-1.02, 1.02, 14)]
    export("BambooFence", [join("BambooFence", o)])

def bamboo():
    for k in range(2):
        o = []; lv, lf, lu = [], [], []
        for c in range(5):
            a = random.uniform(0, 6.28); r = random.uniform(.1, .75); bx, by = math.cos(a) * r, math.sin(a) * r; h = random.uniform(6.5, 9.5); lean = Vector((random.uniform(-.9, .9), random.uniform(-.9, .9), 0))
            P = lambda t: Vector((bx, by, -.2)) + lean * t ** 2 + Vector((0, 0, h * t))
            o.append(tube([P(i / 6) for i in range(7)], [.055 * (1 - .75 * i / 6) for i in range(7)], "bamboo", 6, (1, .33), cap=False))
            for _ in range(64):
                t = random.uniform(.38, 1); b = P(t); az = random.uniform(0, 6.28); d = Vector((math.cos(az), math.sin(az), random.uniform(-.7, .15))).normalized()
                s = b + d * random.uniform(.05, .75) * (1.25 - t); ln = random.uniform(.35, .6); side = d.cross(Vector((0, 0, 1))).normalized() * .045; i0 = len(lv)
                lv += [s, s + d * ln * .4 + side, s + d * ln + Vector((0, 0, -.12)), s + d * ln * .4 - side]; lu += [(0, 0), (.5, .5), (1, 1), (.5, .5)]; lf.append((i0, i0 + 1, i0 + 2, i0 + 3))
        o.append(obj("l", lv, lf, "bamboo_leaf", lu)); b = join(f"Bamboo{k}", o); lods(f"Bamboo{k}", b, [.4])

def grass():
    vs, fs, uv = [], [], []
    for _ in range(11):
        a = random.uniform(0, 6.28); r = random.uniform(0, .26); b = Vector((math.cos(a) * r, math.sin(a) * r, -.03)); h = random.uniform(.22, .46); f = random.uniform(0, 6.28)
        s = Vector((math.cos(f), math.sin(f), 0)) * .013; bend = Vector((-s.y, s.x, 0)).normalized() * random.uniform(.04, .16); i = len(vs)
        vs += [b - s, b + s, b + bend * .35 + Vector((0, 0, h * .6)) + s * .75, b + bend * .35 + Vector((0, 0, h * .6)) - s * .75, b + bend + Vector((0, 0, h))]
        uv += [(0, 0), (1, 0), (1, .6), (0, .6), (.5, 1)]; fs += [(i, i + 1, i + 2, i + 3), (i + 3, i + 2, i + 4)]
    export("GrassTuft", [obj("GrassTuft", vs, fs, "grass_blade", uv)])

# ---------------------------------------------------------------- plants (user's own packed models)
def plants():
    todo = {"Pine": "Trees/PineTree", "Maple": "Trees/OakYellow", "Oak": "Trees/OakGreen", "Fern": "Bushes/ForestFern", "Bush": "Bushes/ForestBush"}
    al = lambda v: (v + 3) & ~3
    for name, path in todo.items():
        reset(); txt = open(f"{SRC}/Models/Plants/{path}_Complete.ts", encoding="utf8").read()
        for mid, ext, data in re.findall(r'^\s+(\d+): "data:image/(\w+);base64,([^"]+)"', txt, re.M):
            raw = f"{TEX}/{name}_{mid}.{ext}"; open(raw, "wb").write(base64.b64decode(data))
            im = bpy.data.images.load(raw); im.scale(512, 512); im.file_format = "PNG"; im.save(filepath=f"{TEX}/{name}_{mid}.png"); os.remove(raw)
        b = base64.b64decode(re.search(r'_PACK_B64 = "([^"]+)"', txt).group(1)); n = struct.unpack_from("<I", b, 0)[0]; o = 4; parts = []
        for _ in range(n):
            m, nv, ni = struct.unpack_from("<HHI", b, o); f = np.frombuffer(b, "<f4", 10, o + 8); o += 48
            p = np.frombuffer(b, "<u2", nv * 3, o).reshape(-1, 3) / 65535 * f[3:6] + f[:3]; o = al(o + nv * 6); o = al(o + nv * 3)
            u = np.frombuffer(b, "<u2", nv * 2, o).reshape(-1, 2) / 65535 * f[8:10] + f[6:8]; o = al(o + nv * 4)
            idx = np.frombuffer(b, "<u2", ni, o).reshape(-1, 3); o = al(o + ni * 2)
            if m == 7: continue
            flip = re.search(r"flipY\s*=\s*(\w+)", txt); v = 1 - u[:, 1] if (flip and flip.group(1) == "false") else u[:, 1]
            parts.append(obj("p", np.c_[p[:, 0], -p[:, 2], p[:, 1]], [tuple(map(int, t)) for t in idx], f"{name}_{m}", np.c_[u[:, 0], v], True))
        j = join(name, parts)
        if name in ("Fern", "Bush"): j.name = name; export(name, [j])
        else: lods(name, j, [.4])

# ---------------------------------------------------------------- characters
if GROUP == "props":
    for f in (katana, torii, house, lantern, rocks, fence, bamboo, grass):
        if len(ONLY) == 0 or f.__name__ in ONLY: reset(); f()
elif GROUP == "plants": plants()
