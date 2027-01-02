"""The user's Tripo models that villagers wear (vest, straw cape, straw hats) and that stand about (fire basket, stolen goods), brought to real size; the models themselves are never edited.
What is worn is fitted to one person and lies in the place of the body at rest; Gear.cs hangs it on the bones.
Usage: blender -b --factory-startup -P make_worn.py -- <Assets/Game/Art> <folder for pictures or -> [names...]"""
import sys, os, math
import bpy
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]; ONLY = sys.argv[sys.argv.index("--") + 3:]
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# folder, pictures, who wears it, size (x, y, z) of the model that is about 1 high, how high its middle is, how far behind the middle of the chest, how near to the body, metres
CLOTHES = {"HunterVest": ("Clothes/HunterVest", "hunter_vest", "Hunter", (.60, .58, .66), 1.215, .0, .016),
           "StrawCape": ("Clothes/StrawCape", "strawcape", "OldRider", (.72, .74, .74), 1.20, .02, .022)}
HATS = {"StrawHat_Burner": "Burner", "StrawHat_Sawyer": "Sawyer", "StrawHat_OldRider": "OldRider", "StrawHat_FortRounder": "FortLong"}
# folder, pictures, size, triangles of the three versions as a share
THINGS = {"FireBasket": ("Props/FireBasket", "firebasket", 1.25, (1, .45, .15)), "StolenGoods": ("Props/StolenGoods", "stolengoods", 1.35, (1, .4, .12))}

def picture(src, out, data=False, most=1024):
    im = bpy.data.images.load(src); w, h = im.size
    if max(w, h) > most: im.scale(most * w // max(w, h), most * h // max(w, h))
    o = bpy.data.images.new("o", *im.size, alpha=False, is_data=data); o.pixels = list(im.pixels); o.filepath_raw = out; o.file_format = "PNG"; o.save()

def pictures(folder, pics):
    picture(f"{ROOT}/ArtSource/{folder}/{pics}_basecolor.jpg", f"{ART}/Textures/{pics}.png"); picture(f"{ROOT}/ArtSource/{folder}/{pics}_normal.jpg", f"{ART}/Textures/{pics}_n.png", True)

def person(who):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{ROOT}/Assets/Game/Art/Models/{who}.fbx"); return [o for o in bpy.data.objects if o.type == "MESH"]

def model(folder, pics):
    was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{ROOT}/ArtSource/{folder}/{folder.split('/')[1]}.fbx"); o = next(x for x in bpy.data.objects if x not in was and x.type == "MESH")
    o.parent = None; o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); o.data.materials[0].name = pics; return o

def of_material(body, *names):
    """Corners and faces of these parts of a person."""
    pts, faces = [], []
    for b in body:
        n = len(pts); pts += [b.matrix_world @ v.co for v in b.data.vertices]
        faces += [[n + i for i in p.vertices] for p in b.data.polygons if not names or any(b.data.materials[p.material_index].name.split(".")[0].endswith(x) for x in names)]
    used = {i for f in faces for i in f}; return pts, faces, [pts[i] for i in used]

def save(o, name):
    o.name = o.data.name = name
    for x in list(bpy.data.objects): x.select_set(x == o)
    bpy.context.view_layer.objects.active = o; export(name)

def export(name): bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)

def clothe(name):
    """Scaled to the person, then pushed out wherever the shirt would come through: both its skins alike, or it would be squeezed flat."""
    folder, pics, who, size, high, behind, gap = CLOTHES[name]; body = person(who); pts, faces, shirt = of_material(body, "_kimono", "_hakama", "_trim", "_skin")
    chest = [p for p in shirt if abs(p.z - 1.25) < .06 and abs(p.x) < .16]; y = (min(p.y for p in chest) + max(p.y for p in chest)) / 2 + behind
    o = model(folder, pics)
    for v in o.data.vertices: c = v.co; v.co = V((c.x * size[0], c.y * size[1] + y, (c.z - .5) * size[2] + high))
    # Seen from the middle of the chest: how far out the body is in every direction, how near the inner skin.
    heart = V((0, y, high)); A, B = 48, 24
    def cell(d): return (math.atan2(d.x, -d.y) / (2 * math.pi) * A, (math.asin(max(-1, min(1, d.normalized().z))) / math.pi + .5) * B)
    need = [[0.] * B for _ in range(A)]; inner = [[9.] * B for _ in range(A)]; out = [[0.] * B for _ in range(A)]
    half = max(abs(v.co.x) for v in o.data.vertices)
    for v in o.data.vertices:
        d = v.co - heart; a, b = cell(d); a, b = int(a) % A, min(B - 1, int(b)); inner[a][b] = min(inner[a][b], d.length)
    wide = .215 if name == "HunterVest" else .30
    for f in faces:
        for p in (sum((pts[i] for i in f), V()) / len(f), *(pts[i] for i in f)):
            if abs(p.x) > wide or abs(p.z - high) > size[2] * .5 + .01 or p.z > 1.52: continue
            d = p - heart; a, b = cell(d); a, b = int(a) % A, min(B - 1, int(b)); out[a][b] = max(out[a][b], d.length)
    for a in range(A):
        for b in range(B):
            if inner[a][b] < 9 and out[a][b] > 0: need[a][b] = max(0, min(.10, out[a][b] + gap - inner[a][b]))
    for _ in range(3): need = [[max(need[a][b] * .92, sum(need[(a + i) % A][max(0, min(B - 1, b + k))] for i in (-1, 0, 1) for k in (-1, 0, 1)) / 9) for b in range(B)] for a in range(A)]
    def at(d):
        a, b = cell(d); a -= .5; b = max(0, min(B - 1.001, b - .5)); i, k = math.floor(a), int(b); s, t = a - i, b - k
        g = lambda i, k: need[i % A][min(B - 1, k)]; return (g(i, k) * (1 - s) + g(i + 1, k) * s) * (1 - t) + (g(i, k + 1) * (1 - s) + g(i + 1, k + 1) * s) * t
    for v in o.data.vertices: d = v.co - heart; v.co += d.normalized() * at(d)
    o.data.update(); print("##", name, "pushed out at most", round(max(map(max, need)), 3), "size", *[round(a, 3) for a in o.dimensions], flush=True)
    if PICS != "-": show(name, V((0, y, high + .1)), 1.15)
    save(o, name); pictures(folder, pics)

def hat(name):
    """It rests on the crown of the head, hair and all, tipped a little to the back, so that the eyes are seen."""
    who = HATS[name]; body = person(who); _, _, head = of_material(body, "_skin", "_hair"); top = max(p.z for p in head); crown = [p for p in head if p.z > top - .24 and p.z > 1.55]
    y = (min(p.y for p in crown) + max(p.y for p in crown)) / 2 - .012; o = model("Headwear/StrawHat", "strawhat"); wide = .50; tip = Matrix.Rotation(math.radians(-7), 3, "X")
    for v in o.data.vertices: c = v.co; v.co = tip @ V((c.x * wide, c.y * wide, c.z * wide * .92))
    o.data.update(); tree = BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [list(p.vertices) for p in o.data.polygons])
    # So high that nothing of the head comes through: the lowest skin of the hat over every point of it.
    lift = -9
    for p in crown:
        hit = tree.ray_cast(V((p.x, p.y - y, -1)), V((0, 0, 1)))[0]
        if hit: lift = max(lift, p.z - hit.z)
    lift += .030
    for v in o.data.vertices: v.co += V((0, y, lift))
    o.data.update(); print("##", name, "rim at", round(min(v.co.z for v in o.data.vertices), 3), "top of head", round(top, 3), flush=True)
    if PICS != "-": show(name, V((0, y, top - .1)), .8)
    save(o, name); pictures("Headwear/StrawHat", "strawhat")

def thing(name):
    folder, pics, size, shares = THINGS[name]; bpy.ops.wm.read_factory_settings(use_empty=True); o = model(folder, pics)
    for v in o.data.vertices: v.co *= size
    made = []
    for i, share in enumerate(shares):
        k = o.copy(); k.data = o.data.copy(); bpy.context.scene.collection.objects.link(k); k.name = k.data.name = f"{name}_LOD{i}"
        if share < 1:
            m = k.modifiers.new("d", "DECIMATE"); m.ratio = share; bpy.context.view_layer.objects.active = k
            bpy.ops.object.modifier_apply(modifier="d")
        made.append(k)
    pts = [v.co for v in o.data.vertices]; lo, hi = V(map(min, *pts)), V(map(max, *pts)); bpy.ops.mesh.primitive_cube_add(size=1); s = bpy.context.object; s.data.transform(Matrix.Translation((lo + hi) / 2) @ Matrix.Diagonal((*[a * .84 for a in (hi - lo)], 1))); s.data.materials.append(o.data.materials[0]); s.name = s.data.name = f"{name}_Solid"; made.append(s)
    bpy.data.objects.remove(o)
    for x in list(bpy.data.objects): x.select_set(x in made)
    export(name); pictures(folder, pics); print("##", name, [len(k.data.polygons) for k in made], [round(a, 2) for a in hi - lo], flush=True)

def show(name, at, wide):
    s = bpy.context.scene; s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.light = "STUDIO"; s.display.shading.color_type = "MATERIAL"; s.render.resolution_x = s.render.resolution_y = 420
    for m in bpy.data.materials: n = m.name; m.diffuse_color = (.75, .55, .25, 1) if n.startswith(("straw", "hunter_vest")) else (.85, .65, .55, 1) if "skin" in n else (.1, .1, .1, 1) if "hair" in n else (.3, .4, .6, 1)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = wide
    for i, d in enumerate(((0, -1, 0), (1, -.05, 0), (.7, -.8, .35), (-.4, .9, .3))): cam.location = at + V(d).normalized() * 4; cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = f"{PICS}/w_{name}_{i}.png"; bpy.ops.render.render(write_still=True)

for name in ONLY or [*CLOTHES, *HATS, *THINGS]: (clothe if name in CLOTHES else hat if name in HATS else thing)(name)
