"""Brings the user's Tripo weapons (ArtSource/Weapons) into the hands of the game: true to size, along the blade like katana() in build_models.py
(origin where the fists begin, blade along +Y, edge to -Z), and makes the scabbard of the long sword.
Usage: blender -b --factory-startup -P make_weapons.py -- <Assets/Game/Art> <folder for pictures or ->"""
import sys, os, math
import bpy
from mathutils import Vector as V, Matrix
ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

def smooth(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def bow(y):
    """The curve of every sword of the game, part of one circle: SwordDraw.cs moves the blade out of the scabbard along it."""
    return (max(y, 0) - .30) ** 2 / 7.2 - .0125

def take(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{ROOT}/ArtSource/Weapons/{name}/{name}.fbx")
    o = next(x for x in bpy.data.objects if x.type == "MESH"); o.parent = None; o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); o.name = o.data.name = name
    return o

def give(o):
    o.data.update()
    for x in bpy.data.objects: x.select_set(x == o)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{o.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)
    print("##", o.name, "tris", sum(len(p.vertices) - 2 for p in o.data.polygons), "size", *[round(a, 3) for a in o.dimensions], "from", round(min(v.co.y for v in o.data.vertices), 3), flush=True)

def pictures(folder, name):
    for of, to in (("basecolor", ""), ("normal", "_n")):
        im = bpy.data.images.load(f"{ROOT}/ArtSource/Weapons/{folder}/{name}_{of}.jpg"); im.colorspace_settings.name = "sRGB" if not to else "Non-Color"
        o = bpy.data.images.new("o", *im.size, alpha=False, is_data=bool(to)); o.pixels = im.pixels[:]; o.filepath_raw = f"{ART}/Textures/{name}{to}.png"; o.file_format = "PNG"; o.save()

def kanabo():
    """1.2 m. The staff is made thin enough for a fist, the head keeps its weight."""
    long, grip = 1.2, .34; o = take("Kanabo")
    for v in o.data.vertices:
        x, y, z = v.co; head = smooth(.56, .68, z)
        v.co = V((x * (.66 + .62 * head), z * long - grip, y * (.66 + .30 * head)))
    o.data.flip_normals() # two axes changed places
    o.data.materials[0].name = "kanabo"; give(o); show(o); pictures("Kanabo", "kanabo")

def nodachi():
    """A blade of .90 m on a handle of .37 m. The steel and what is held are two materials, for steel shines."""
    blade, guard = .90, .218; o = take("Nodachi"); s = blade / (.5 + guard - .002)
    for v in o.data.vertices:
        x, y, z = v.co; at = -(x - guard); t = at * s; steel = smooth(.012, .03, at)
        z = (z - .068) * .64 if at < .012 else (z - .068) * (.62 + .10 * steel)
        v.co = V((y * (.48 - .10 * steel), t, z + (bow(t) + .0125 - .0125 * smooth(0, .03, t) if t > 0 else 0)))
    flip = sum((p.normal.dot(p.center - V((0, p.center.y, 0)))) * p.area for p in o.data.polygons) < 0
    if flip: o.data.flip_normals()
    m = o.data.materials[0]; m.name = "nodachi"; b = m.copy(); b.name = "nodachi_steel"; o.data.materials.append(b)
    for p in o.data.polygons: p.material_index = int(p.center.y > .035)
    give(o); show(o); pictures("Nodachi", "nodachi")

def saya():
    bpy.ops.wm.read_factory_settings(use_empty=True); n, ring = 14, 16; vs, fs, uv = [], [], []
    for i in range(n + 1):
        y = i / n * .925; r = (.0125, .0245 - .003 * i / n); end = 1 if i < n else .75
        for k in range(ring): a = 2 * math.pi * k / ring; vs.append((r[0] * end * math.cos(a), y, bow(y) - .001 + r[1] * end * math.sin(a))); uv.append((k / ring, i / n * 2))
    for i in range(n):
        for k in range(ring): a, b = i * ring + k, i * ring + (k + 1) % ring; fs.append((a, a + ring, b + ring, b))
    fs += [tuple(range(ring)), tuple(range(n * ring + ring - 1, n * ring - 1, -1))]
    m = bpy.data.meshes.new("NodachiSaya"); m.from_pydata(vs, [], fs); layer = m.uv_layers.new()
    for l in m.loops: layer.data[l.index].uv = uv[l.vertex_index]
    for p in m.polygons: p.use_smooth = len(p.vertices) == 4
    m.materials.append(bpy.data.materials.new("saya")); o = bpy.data.objects.new("NodachiSaya", m); bpy.context.scene.collection.objects.link(o)
    import bmesh; b = bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free(); give(o)

def show(o):
    if PICS == "-": return
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x, s.render.resolution_y = 1400, 420; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.7, .75, .85, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.8, .2, .6); s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = 1.35
    mid = V((0, (min(v.co.y for v in o.data.vertices) + max(v.co.y for v in o.data.vertices)) / 2, 0))
    for i, d in enumerate((V((1, 0, 0)), V((0, 0, 1)))):
        cam.location = mid + d * 2; cam.rotation_euler = Matrix((V((0, 1, 0)), d.cross(V((0, 1, 0))), d)).transposed().to_euler(); s.render.filepath = f"{PICS}/w_{o.name}_{i}.png"; bpy.ops.render.render(write_still=True)

kanabo(); nodachi(); saya()
