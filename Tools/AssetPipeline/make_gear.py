"""Fits what is worn on the head, from the user's Tripo models in ArtSource/Headwear, to the head of one person, and brings its pictures into the game.
The model stays where it is worn, in the place of the body at rest; Gear.cs hangs it on the bones.
Usage: blender -b --factory-startup -P make_gear.py -- <Assets/Game/Art> <folder for pictures or -> [names...]"""
import sys, os
import bpy
from mathutils import Vector as V, Matrix
ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]; ONLY = sys.argv[sys.argv.index("--") + 3:]
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
MODELS = f"{ROOT}/Assets/Game/Art/Models"
# folder, pictures, who wears it, size (x, y, z), which place of the model (0..1 of its height) lies at the height of the eyes, how far its front stands before the eyes, colour and light of the picture
THINGS = {"OniMask": ("OniMask", "oni_mask", "BanditBoss", (.262, .270, .252), .585, .053, (1, 1, 1)),
          "FaceScarf": ("FaceScarf", "face_scarf", "BanditYoung", (.300, .430, .300), .935, .016, (.42, .40, .42))}

def picture(src, out, tint, data=False):
    im = bpy.data.images.load(src); w, h = im.size; px = list(im.pixels)
    if tint != (1, 1, 1):
        for i in range(0, len(px), 4):
            grey = .3 * px[i] + .5 * px[i + 1] + .2 * px[i + 2]
            for k in range(3): px[i + k] = min(1, (.45 * px[i + k] + .55 * grey) * tint[k] * 1.6)
    o = bpy.data.images.new("o", w, h, alpha=False, is_data=data); o.pixels = px; o.filepath_raw = out; o.file_format = "PNG"; o.save()

def open_holes(o, src):
    """Tripo closes the eyes and the mouth of a mask with a sheet of pure white: it is taken out, so that the eyes behind it are seen."""
    import bmesh
    im = bpy.data.images.load(src); w, h = im.size; px = list(im.pixels); bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv.active; white = []
    for f in bm.faces:
        c = [l[uv].uv for l in f.loops]; at = [sum(p[k] for p in c) / len(c) for k in (0, 1)]; i = 4 * (min(h - 1, int(at[1] % 1 * h)) * w + min(w - 1, int(at[0] % 1 * w))); m = f.calc_center_median()
        if min(px[i:i + 3]) > .85 and .06 < abs(m.x) < .235 and .53 < m.z < .632 and m.y > -.16: white.append((f, m))
    # The sheet has a back, which is seen from within: it goes too.
    back = [f for f in bm.faces if f.normal.y > .3 and any(abs((m := f.calc_center_median()).x - w_.x) < .02 and abs(m.z - w_.z) < .02 and abs(m.y - w_.y) < .07 for _, w_ in white)]
    gone = list({f for f, _ in white} | set(back)); print("## holes:", len(white), "+", len(back), "faces"); bmesh.ops.delete(bm, geom=gone, context="FACES"); bm.to_mesh(o.data); bm.free()

def over_the_ears(o, body, ez):
    """The scarf goes over the ears, not through them: its rim is drawn up over each ear, and wherever something of the head is further out than the cloth, all its layers give way together."""
    import math
    from mathutils.bvhtree import BVHTree
    pts, faces = [], []
    for b in body:
        n = len(pts); pts += [b.matrix_world @ v.co for v in b.data.vertices]; faces += [[n + i for i in p.vertices] for p in b.data.polygons]
    tree = BVHTree.FromPolygons(pts, faces); smooth = lambda t: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, t)))
    near = [p for p in pts if ez - .06 < p.z < ez + .05 and abs(p.x) < .13]; side = [p for p in near if p.z < ez + .022]; ears = [p for p in side if abs(p.x) > max(abs(q.x) for q in side) - .012]  # higher up it is the hair
    ear_y, ear_top = sum(p.y for p in ears) / len(ears), max(p.z for p in ears); vs = o.data.vertices
    rim = max(v.co.z for v in vs if abs(v.co.y - ear_y) < .025 and abs(v.co.x) > .05); lift = max(0, ear_top + .012 - rim)
    for v in vs:
        c = v.co; c.z += lift * smooth((c.z - ez + .10) / .08) * math.exp(-((c.y - ear_y) / .06) ** 2) * smooth(abs(c.x) / .06)
    middle = (min(p.y for p in near) + max(p.y for p in near)) / 2; need = []
    for v in vs:
        c = v.co; way = V((c.x, c.y - middle, 0)); r = way.length; way.normalize(); axis = V((0, middle, c.z)); hit = tree.ray_cast(axis + way * .3, -way, .3)
        need.append(max(0, .3 - hit[3] + .012 - r) if hit[0] and c.z > ez - .13 and r > .05 else 0)
    pushed = [(vs[i].co.copy(), n) for i, n in enumerate(need) if n > 0]; most = 0
    for v in vs:
        c = v.co; by = max((n * (1 - smooth((c - q).length / .045)) for q, n in pushed), default=0); by = max(by, need[v.index]); most = max(most, by)
        way = V((c.x, c.y - middle, 0)).normalized(); c += way * by if by else V()
    print("## ears at", round(ear_y, 3), round(ear_top, 3), "rim lifted", round(lift, 3), "pushed out", len(pushed), "at most", round(most, 3))

def fit(name):
    folder, pics, who, size, eyes_at, before, tint = THINGS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{MODELS}/{who}.fbx"); body = [o for o in bpy.data.objects if o.type == "MESH"]
    eye = []
    for o in body:
        for p in o.data.polygons:
            if o.data.materials and o.data.materials[p.material_index].name.split(".")[0] == f"{who}_eye": eye += [o.matrix_world @ o.data.vertices[i].co for i in p.vertices]
    ey, ez = min(p.y for p in eye), (min(p.z for p in eye) + max(p.z for p in eye)) / 2
    was = set(bpy.data.objects); src = f"{ROOT}/ArtSource/Headwear/{folder}"; bpy.ops.import_scene.fbx(filepath=f"{src}/{folder}.fbx"); o = next(x for x in bpy.data.objects if x not in was and x.type == "MESH")
    o.parent = None; o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); pts = [v.co.copy() for v in o.data.vertices]; lo, hi = V(map(min, *pts)), V(map(max, *pts)); mid = (lo + hi) / 2
    if name == "OniMask": open_holes(o, f"{src}/{pics}_basecolor.jpg")
    # The front that counts is the middle of the thing at the height of the eyes, not its nose.
    row = [p.y for p in pts if abs((p.z - lo.z) / (hi.z - lo.z) - min(eyes_at, .93)) < .06 and abs(p.x - mid.x) < .25 * (hi.x - lo.x)]; front = min(row)
    for v in o.data.vertices: c = v.co; v.co = V(((c.x - mid.x) * size[0], (c.y - front) * size[1] + ey - before, (c.z - lo.z - eyes_at * (hi.z - lo.z)) * size[2] + ez))
    if name == "FaceScarf": over_the_ears(o, body, ez)
    o.data.update(); o.name = o.data.name = name; m = o.data.materials[0]; m.name = pics
    if PICS != "-": show(name, V((0, ey + .05, ez - .04)))
    for x in list(bpy.data.objects): x.select_set(x == o)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)
    picture(f"{src}/{pics}_basecolor.jpg", f"{ART}/Textures/{pics}.png", tint); picture(f"{src}/{pics}_normal.jpg", f"{ART}/Textures/{pics}_n.png", (1, 1, 1), True)
    print("##", name, "eyes at", round(ey, 3), round(ez, 3), "size", *[round(a, 3) for a in o.dimensions], flush=True)

def show(name, at):
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x = s.render.resolution_y = 620; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.7, .75, .85, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.8, .2, .6); s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = .55
    for i, d in enumerate(((0, -1, 0), (1, 0, 0), (.7, -.8, .25), (-.5, .9, .2))): cam.location = at + V(d) * 2; cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = f"{PICS}/g_{name}_{i}.png"; bpy.ops.render.render(write_still=True)

for name in ONLY or THINGS: fit(name)
