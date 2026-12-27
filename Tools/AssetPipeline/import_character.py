"""Turns a rigged Tripo/Mixamo character (mixamorig bones, T-pose) into a game-ready FBX plus textures.
Usage: blender -b --factory-startup -P import_character.py -- <name> <source dir> <art dir> [height in metres] [extra neck in metres]
The source dir holds <name>.fbx, basecolor.jpg, normal.jpg and roughness.jpg. Unity material: <name>_body."""
import bpy, sys, os
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cloth import Net, around_hips, put
from skeleton import add_twist, spread_back, weigh_back

args = sys.argv[sys.argv.index("--") + 1:]
NAME, SRC, ART = args[:3]; HEIGHT = float(args[3]) if len(args) > 3 else 1.80
NECK = float(args[4]) if len(args) > 4 else 0  # metres to add to a neck that came out too short

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f"{SRC}/{NAME}.fbx")
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = [o for o in bpy.data.objects if o.type == "MESH" and o.vertex_groups]
missing = [b for b in ("Hips", "Spine", "Head", "LeftHand", "RightHand", "RightHandIndex1", "LeftFoot") if "mixamorig:" + b not in arm.data.bones]
assert not missing, f"bones missing: {missing}"
for o in body:
    w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
zs = [(o.matrix_world @ v.co).z for o in body for v in o.data.vertices]; k = HEIGHT / (max(zs) - min(zs))
for o in [arm] + body: o.matrix_world = Matrix.Scale(k, 4) @ Matrix.Translation((0, 0, -min(zs))) @ o.matrix_world
bpy.ops.object.select_all(action="DESELECT")
for o in [arm] + body: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

if NECK:
    base, top = (arm.data.bones["mixamorig:" + b].head_local.z for b in ("Neck", "Head"))
    for o in body:
        idx = {g.index for g in o.vertex_groups if g.name.split(":")[-1] in ("Neck", "Head", "HeadTop_End")}
        for v in o.data.vertices:
            t = min(1, max(0, (v.co.z - base + .01) / (top - base + .01)))
            v.co.z += NECK * t * min(1, sum(g.weight for g in v.groups if g.group in idx))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for n in ("Head", "HeadTop_End"):
        b = arm.data.edit_bones.get("mixamorig:" + n)
        if b: b.use_connect = False; b.head.z += NECK; b.tail.z += NECK
    bpy.ops.object.mode_set(mode="OBJECT")

spread_back(arm)
for o in body: weigh_back(o, arm)

# Unity reads "forward" from the bones' own axes. Tripo rolls them freely, which twists the head; use Mixamo's convention.
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for b in arm.data.edit_bones:
    n = b.name.split(":")[-1]
    if n in ("Hips", "Neck", "Head") or n.startswith("Spine"):
        b.use_connect = False
        for c in b.children: c.use_connect = False
        b.tail = b.head + Vector((0, 0, b.length)); b.align_roll(Vector((0, -1, 0)))
    elif "Thumb" in n: continue
    elif any(k in n for k in ("Shoulder", "Arm", "Hand")): b.align_roll(Vector((0, 0, -1)))
    elif "UpLeg" in n or n.endswith("Leg"): b.align_roll(Vector((0, -1, 0)))
    elif "Foot" in n or "Toe" in n: b.align_roll(Vector((0, 0, 1)))
bpy.ops.object.mode_set(mode="OBJECT")

def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def hang_robe(o):
    """Wide trousers get bones of their own and hang from the hips. The feet, the belt and the sleeves stay as they are."""
    J = lambda b: arm.data.bones["mixamorig:" + b].head_local
    names = {g.index: g.name for g in o.vertex_groups}
    hip, ankle, mid = J("LeftUpLeg").z, J("LeftFoot").z, J("Hips").x; robe = {}
    for v in o.data.vertices:
        x, y, z = v.co
        if z < ankle + .02 or z > hip + .08 or abs(x - mid) > .45: continue
        side = "Left" if x > mid else "Right"; shin, foot = J(side + "Leg"), J(side + "Foot")
        t = min(1, max(0, (z - foot.z) / (shin.z - foot.z))); c = foot.lerp(shin, t)
        if z < ankle + .2 and (Vector((x, y)) - Vector((c.x, c.y))).length < .075: continue  # the ankle itself
        old = {names[g.group]: g.weight for g in v.groups}
        if sum(w for n, w in old.items() if "Arm" in n or "Hand" in n) > .05: continue  # a hanging sleeve
        robe[v.index] = old
    points = [o.data.vertices[i].co.copy() for i in robe]
    knots, place = around_hips(points, J("Hips"), hip + .03, min(p.z for p in points) + .012, 9, 20); net = Net("Hakama", knots, lambda r, p: r == 0, place)
    bpy.ops.object.mode_set(mode="EDIT"); net.add_bones(arm.data.edit_bones, lambda r, p: "mixamorig:Hips"); bpy.ops.object.mode_set(mode="OBJECT")
    for i, old in robe.items():
        z = o.data.vertices[i].co.z; keep = smooth(hip + .02, hip + .08, z); new = {n: w * (1 - keep) for n, w in net.weights(o.data.vertices[i].co).items()}
        for n, w in old.items():
            n = "mixamorig:Hips" if "Leg" in n else n; new[n] = new.get(n, 0) + w * keep
        put(o, i, new)

material = bpy.data.materials.new(f"{NAME}_body")
for o in body:
    o.data.materials.clear(); o.data.materials.append(material)
    o.data.uv_layers[0].name = "UVMap"
    o.parent = arm
    m = next((m for m in o.modifiers if m.type == "ARMATURE"), None) or o.modifiers.new("Armature", "ARMATURE"); m.object = arm
    hang_robe(o)
add_twist(arm, body)
for o in body:
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
arm.name = NAME; body[0].name = NAME + "_Body"
bpy.ops.object.select_all(action="DESELECT")
for o in [arm] + body: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{NAME}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    bake_space_transform=False, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="OFF")

def pixels(name):
    im = bpy.data.images.load(f"{SRC}/{name}.jpg"); w, h = im.size
    return np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4), w, h
def save(px, w, h, path, alpha):
    im = bpy.data.images.new("out", w, h, alpha=alpha); im.alpha_mode = "CHANNEL_PACKED" if alpha else "NONE"
    im.pixels = px.ravel().tolist(); im.file_format = "PNG"; im.filepath_raw = path; im.save()
color, w, h = pixels("basecolor"); rough, _, _ = pixels("roughness")
color[..., 3] = 1 - rough[..., 0]  # the game keeps smoothness in the colour texture's alpha
save(color, w, h, f"{ART}/Textures/{NAME}_body.png", True)
normal, w, h = pixels("normal"); save(normal, w, h, f"{ART}/Textures/{NAME}_body_n.png", False)
print("##", NAME, "tris", sum(len(p.vertices) - 2 for o in body for p in o.data.polygons), "scale", round(k, 3))
