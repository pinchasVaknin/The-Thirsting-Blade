"""Creates a character from scratch on the shared body: a MakeHuman (MPFB) body fitted to one common skeleton,
and the clothes of garments.py. Who is who: people.py. "Body" is the bare body and writes the common skeleton.
Usage: BLENDER_USER_RESOURCES=<repo>/Tools/.blender blender -b -P make_human.py -- <name> <art dir> [preview dir]
Needs MPFB and its "makehuman system assets" pack in Tools/.blender (both free; the assets are CC0)."""
import bpy, bmesh, sys, os, math, json
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import convex_hull_2d
from mathutils.kdtree import KDTree
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

args = sys.argv[sys.argv.index("--") + 1:]
NAME, ART = args[:2]; PREVIEW = args[2] if len(args) > 2 else None
DATA = os.path.join(os.environ["BLENDER_USER_RESOURCES"], "extensions/.user/blender_org/mpfb/data").replace("\\", "/")
HEIGHT = 1.78

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import FLESH, PEOPLE, SKELETON
from garments import dress, save_textures
from skeleton import BACK, add_half, add_twist, spread_back, weigh_back
WHO = PEOPLE[NAME]; OUTFIT = WHO["outfit"]
JOINTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "body_joints.json")
MACRO = {**SKELETON, **WHO["build"]}
SKIN, HAIR, BROWS = WHO["skin"], WHO["hair"], WHO["brows"]

def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def activate(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
def apply_modifiers(o):
    activate(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
def material(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def mesh(name, verts, faces, mat):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.materials.append(material(f"{NAME}_{mat}"))
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    return o

# ---- body ------------------------------------------------------------------------------------------------
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
human = HumanService.create_human(scale=.1, macro_detail_dict=MACRO)
for target, weight in WHO["face"].items():
    path = TargetService.target_full_path(target)
    assert path, target
    TargetService.load_target(human, path, weight=weight, name=target)
arm = HumanService.add_builtin_rig(human, "mixamo_unity")
parts = {}
for kind, file in (("Eyes", "eyes/low-poly/low-poly"), ("Eyebrows", f"eyebrows/{BROWS}/{BROWS}"), ("Hair", f"hair/{HAIR}/{HAIR}")):
    if kind == "Hair" and not HAIR: continue
    parts[kind] = HumanService.add_mhclo_asset(f"{DATA}/{file}.mhclo", human, asset_type=kind, subdiv_levels=0, material_type="MAKESKIN")
TargetService.bake_targets(human)
PLAIN = []  # the body before its muscles
def add_flesh():
    """The muscles of FLESH, only above the ribs: the waist stays as it is, for the trousers are cut to it."""
    much = WHO.get("flesh", 1 if MACRO["gender"] > .5 else .3); plain = [v.co.copy() for v in human.data.vertices]
    for target, weight in FLESH.items(): TargetService.load_target(human, TargetService.target_full_path(target), weight=weight * much, name=target)
    TargetService.bake_targets(human); PLAIN.extend(plain); hip, top = (arm.data.bones["mixamorig:" + b].head_local.z for b in ("Hips", "LeftArm"))
    for v, p in zip(human.data.vertices, plain): v.co = p.lerp(v.co, smooth(hip + (top - hip) * .45, hip + (top - hip) * .72, p.z))
add_flesh()

def J(b): return arm.data.bones["mixamorig:" + b].head_local.copy()
def pose_straight():
    """Arms straight out: the pose Unity expects, and the one a robe hangs from evenly."""
    for side, sign in (("Left", 1), ("Right", -1)):
        for b in ("Arm", "ForeArm", "Hand"):
            pb = arm.pose.bones[f"mixamorig:{side}{b}"]; d = (pb.tail - pb.head).normalized()
            turn = d.rotation_difference(Vector((sign, 0, 0))).to_matrix().to_4x4()
            pb.matrix = Matrix.Translation(pb.head) @ turn @ Matrix.Translation(-pb.head) @ pb.matrix
            bpy.context.view_layer.update()
    # Legs straight down with the feet flat. Spread legs here would be spread in every stance and every step.
    before = arm.pose.bones["mixamorig:LeftFoot"].head.z
    for side, sign in (("Left", 1), ("Right", -1)):
        foot_ = arm.pose.bones[f"mixamorig:{side}Foot"]; flat = foot_.matrix.copy()
        for b in ("UpLeg", "Leg"):
            pb = arm.pose.bones[f"mixamorig:{side}{b}"]; child = arm.pose.bones[f"mixamorig:{side}{'Leg' if b == 'UpLeg' else 'Foot'}"]
            d = (child.head - pb.head).normalized(); goal = Vector((sign * .025, d.y, d.z)).normalized()
            pb.matrix = Matrix.Translation(pb.head) @ d.rotation_difference(goal).to_matrix().to_4x4() @ Matrix.Translation(-pb.head) @ pb.matrix
            bpy.context.view_layer.update()
        flat.translation = foot_.head; foot_.matrix = flat; bpy.context.view_layer.update()
    return before - arm.pose.bones["mixamorig:LeftFoot"].head.z  # how much lower the feet are now
zs = [v.co.z for v in human.data.vertices]; floor = min(zs) - pose_straight(); k = HEIGHT / (max(zs) - floor)
MAIN = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"] + [s_ + b for s_ in ("Left", "Right") for b in ("Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase")]
def share_skeleton():
    """Moves every main joint to where the shared body has it; the flesh follows. Everyone then bends and reaches alike."""
    if not os.path.exists(JOINTS): return  # the very first body decides; after that flesh may change, the joints stay
    joints = json.load(open(JOINTS)); far = 0
    for b in MAIN:  # parents come before children
        if b in BACK and b != "Spine": continue  # spread_back places these; no flesh moves with them
        pb = arm.pose.bones["mixamorig:" + b]; to = (Vector(joints[b]) - Vector((0, 0, .022))) / k + Vector((0, 0, floor))
        far = max(far, (to - pb.head).length * k)
        m = pb.matrix.copy(); m.translation = to; pb.matrix = m
        bpy.context.view_layer.update()
    print(f"## joints moved to the shared skeleton, at most {far * 100:.1f} cm"); assert far < .08, "build too far from the shared body"
share_skeleton()
everything = [human] + list(parts.values())
def keep_shoulders():
    """Straightening the arms wrings the shoulders thin, and that would stay in the model. Above the ribs the flesh is moved so that it keeps its volume; below, where trousers are worn, as always."""
    armature = next(m for m in human.modifiers if m.type == "ARMATURE"); deps = bpy.context.evaluated_depsgraph_get(); threads = []
    joint, elbow, hips = (arm.pose.bones["mixamorig:" + b].head.copy() for b in ("LeftArm", "LeftForeArm", "Hips")); low, high = (hips.z + (joint.z - hips.z) * f for f in (.60, .78)); size = (elbow.x - joint.x) * .36  # about 9 cm
    def shape(full):
        armature.use_deform_preserve_volume = full; bpy.context.view_layer.update(); me = human.evaluated_get(deps).to_mesh(); out = [v.co.copy() for v in me.vertices]; threads[:] = [tuple(e.vertices) for e in me.edges]; human.evaluated_get(deps).to_mesh_clear(); return out
    thin = shape(False)
    out = [b.lerp(a, smooth(low, high, b.z) * (.3 + .7 * smooth(joint.z - size * .7, joint.z + size * .1, b.z))) for a, b in zip(shape(True), thin)]
    # Between chest and arm the armpit is one smooth hollow.
    near = [[] for _ in out]
    for a, b in threads: near[a].append(b); near[b].append(a)
    pit = [(1 - smooth(size * .6, size * 1.5, abs(abs(p.x) - joint.x * .98))) * (1 - smooth(joint.z - size * .4, joint.z + size * .1, p.z)) * smooth(joint.z - size * 2.6, joint.z - size * 1.6, p.z) for p in out]
    for _ in range(10): out = [p.lerp(sum((out[j] for j in near[i]), Vector()) / len(near[i]), pit[i] * .5) if pit[i] > 0 and near[i] else p for i, p in enumerate(out)]
    fleshy = [v.co.copy() for v in human.data.vertices]
    for v, p in zip(human.data.vertices, PLAIN): v.co = p
    human.data.update(); plain = shape(False)
    for v, p in zip(human.data.vertices, fleshy): v.co = p
    human.data.update(); return out, plain
shoulders, plain = keep_shoulders()
for o in everything:
    apply_modifiers(o)
    if o == human and len(shoulders) == len(o.data.vertices):
        for v, p in zip(o.data.vertices, shoulders): v.co = p
    elif o == human: raise RuntimeError("the body changed its vertices")
    if o == human:  # what the trousers are fitted to: they sit well, and nothing that is done to the shoulders may change them
        form = human.copy(); form.data = human.data.copy(); form.name = "form"; bpy.context.collection.objects.link(form)
        for v, p in zip(form.data.vertices, plain): v.co = p
        w = form.matrix_world.copy(); form.parent = None; form.matrix_world = w
    w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
activate(arm); bpy.ops.object.mode_set(mode="POSE"); bpy.ops.pose.armature_apply(); bpy.ops.object.mode_set(mode="OBJECT")
for o in [arm, form] + everything: o.matrix_world = Matrix.Translation((0, 0, .022)) @ Matrix.Scale(k, 4) @ Matrix.Translation((0, 0, -floor)) @ o.matrix_world
bpy.ops.object.select_all(action="DESELECT")
for o in [arm, form] + everything: o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
def stand():
    """Below the ankle the flesh is stretched so that the sole rests exactly on the sandal or the floor."""
    for side in (1, -1):
        ankle = J("LeftFoot" if side > 0 else "RightFoot").z; low = [v for v in human.data.vertices if v.co.z < ankle and v.co.x * side > 0]
        ground = min(v.co.z for v in low); f = (ankle - .022) / (ankle - ground)
        for v in low: v.co.z = ankle - (ankle - v.co.z) * f
stand()
spread_back(arm); weigh_back(human, arm)
if NAME == "Body" and not os.path.exists(JOINTS): json.dump({b: [round(c, 5) for c in J(b)] for b in MAIN}, open(JOINTS, "w"), indent=1)

hips, neck, knee, foot, shoulder, elbow, wrist = J("Hips"), J("Neck"), J("LeftLeg"), J("LeftFoot"), J("LeftArm"), J("LeftForeArm"), J("LeftHand")
WAIST = hips.z + .09
tree = BVHTree.FromObject(human, bpy.context.evaluated_depsgraph_get())

kimono = hakama = hat = None; soles = []
if OUTFIT:
    kimono, hakama, nets = dress(human, form, arm, OUTFIT, lambda part: material(f"{NAME}_{part}"))
    save_textures(ART)
    bpy.data.objects.remove(form)
    # Under the trousers the legs are slimmer, from the hip to the middle of the shin: between two knots of the cloth a knee must not come through. After dressing: the clothes are cut to the body as it is.
    names = {g.index: g.name for g in human.vertex_groups}
    for v in human.data.vertices:
        if v.co.z > hips.z or not any(names[g.group].endswith(("UpLeg", "Leg")) or "Twist" in names[g.group] and "Leg" in names[g.group] for g in v.groups): continue
        side = "Left" if v.co.x > 0 else "Right"; a, b, c = J(side + "UpLeg"), J(side + "Leg"), J(side + "Foot"); t = v.co.z
        axis = a.lerp(b, min(1, max(0, (a.z - t) / (a.z - b.z)))) if t > b.z else b.lerp(c, min(1, (b.z - t) / (b.z - c.z)))
        slim = (.20 + .12 * smooth(b.z + .06, b.z + .20, t)) * min(1, max(0, (hips.z - .02 - t) / .10)) * min(1, max(0, (t - (b.z + c.z) / 2) / .10)); v.co.x += (axis.x - v.co.x) * slim; v.co.y += (axis.y - v.co.y) * slim

    # ---- a straw hat ------------------------------------------------------------------------------------------------
    if OUTFIT.get("hat"):
        skull = [v.co for v in human.data.vertices if v.co.z > J("Head").z + .06]; crown = max(p.z for p in skull)
        hy = (min(p.y for p in skull) + max(p.y for p in skull)) / 2; n, vs, fs = 40, [], []
        profile = ((.004, .075), (.06, .062), (.15, .012), (.245, -.052), (.250, -.060), (.240, -.057), (.15, .002), (.06, .050), (.004, .062))
        for r_, z_ in profile:
            for s in range(n): q = 2 * math.pi * s / n; vs.append((r_ * math.cos(q), hy + r_ * math.sin(q), crown + z_ + .012 - r_ * math.sin(q) * -.10))
        for i in range(len(profile) - 1):
            for s in range(n): a, b = i * n + s, i * n + (s + 1) % n; fs.append((a, b, b + n, a + n))
        hat = mesh("hat", vs, fs, "hat")

    def strap(points, width, mat, thick=.006):
        vs, fs = [], []
        for p, across in points:
            a = Vector(across).normalized() * width / 2; p = Vector(p)
            vs += [p - a, p + Vector((0, -thick, 0)), p + a, p + Vector((0, thick, 0))]
        for i in range(len(points) - 1):
            for s in range(4): a, b = i * 4 + s, i * 4 + (s + 1) % 4; fs.append((a, b, b + 4, a + 4))
        fs += [(0, 1, 2, 3), tuple(len(vs) - 4 + s for s in (3, 2, 1, 0))]
        return mesh("tie", vs, fs, mat)
    # ---- sandals: the outline of the foot, made into a sole --------------------------------------------------------
    soles = []
    for side in (1, -1):
        pts = [Vector((v.co.x, v.co.y)) for v in human.data.vertices if v.co.z < .07 and v.co.x * side > 0]
        hull = [pts[i] for i in convex_hull_2d(pts)]; c = sum(hull, Vector((0, 0))) / len(hull)
        edge = [hull[i].lerp(hull[(i + 1) % len(hull)], t) for i in range(len(hull)) for t in (0, .5)]
        for _ in range(3): edge = [(edge[i - 1] + edge[i] * 2 + edge[(i + 1) % len(edge)]) / 4 for i in range(len(edge))]
        outline = [c + (p - c) * 1.05 for p in edge]; n = len(outline)
        vs = [(x, y, z) for z in (0, .020) for x, y in outline]; fs = [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(s, (s + 1) % n, (s + 1) % n + n, s + n) for s in range(n)]
        soles.append((side, mesh("sole", vs, fs, "sandal")))
        toe = min((v.co for v in human.data.vertices if v.co.x * side > 0 and v.co.z < .06), key=lambda q: q.y); between = Vector((toe.x + side * .012, toe.y + .045, .0))
        for e in (-1, 1):
            row = []
            for t in (0, .25, .5, .75, 1):
                p = between.lerp(Vector((c[0] + e * .040, c[1] + .015, .0)), t); up = tree.ray_cast(Vector((p.x, p.y, .16)), Vector((0, 0, -1)))[0]
                row.append(((p.x, p.y, (up.z if up else .02) + .004 - .012 * (t == 1)), (1, .3 * e, 0)))
            soles.append((side, strap(row, .016, "trim", .004)))

    # ---- keep only the skin that shows ------------------------------------------------------------------------------
    bm = bmesh.new(); bm.from_mesh(human.data)
    # The legs stay up to the hip: when somebody falls the hem may ride up, and a leg must not end in the air.
    hidden = [v for v in bm.verts if v.co.z < neck.z - .10 and v.co.z > hips.z - .10 and abs(v.co.x) < elbow.x - .07 or neck.z - .24 <= v.co.z < neck.z + .1 and shoulder.x * .42 < abs(v.co.x) < elbow.x - .07 or v.co.z < neck.z + .025 and v.co.z > neck.z - .3 and abs(v.co.x) > .062 and v.co.y > neck.y - .05 and abs(v.co.x) < elbow.x - .07 or v.co.z < neck.z + .0 and v.co.z > neck.z - .3 and v.co.y > neck.y + .05 and abs(v.co.x) < elbow.x - .07]
    bmesh.ops.delete(bm, geom=hidden, context="VERTS"); bm.to_mesh(human.data); bm.free()
# ---- what the bare parts are made of
human.data.materials.clear(); human.data.materials.append(material(f"{NAME}_skin")); human.data.materials.append(material(f"{NAME}_tabi"))
def is_cloth(c):
    if OUTFIT: return c.z < foot.z + .2 and abs(c.x) < .4
    return c.z < neck.z - .02 and abs(c.x) < wrist.x - .04 and c.z > foot.z + .03  # the plain undersuit
if not OUTFIT:  # clean edges for it
    m = human.modifiers.new("d", "DECIMATE"); m.ratio = .6; apply_modifiers(human)
    bm = bmesh.new(); bm.from_mesh(human.data)
    for p, n in (((0, 0, neck.z - .02), (0, 0, 1)), ((0, 0, foot.z + .03), (0, 0, 1)), ((wrist.x - .04, 0, 0), (1, 0, 0)), ((.04 - wrist.x, 0, 0), (1, 0, 0))):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=p, plane_no=n)
    bm.to_mesh(human.data); bm.free()
for p in human.data.polygons: p.material_index = 1 if is_cloth(p.center) else 0
if OUTFIT:  # dark leggings from the ankle up: what shows for a moment when the hem swings aside
    human.data.materials.append(material(f"{NAME}_trim"))
    for p in human.data.polygons:
        if p.center.z > foot.z + .06 and p.center.z < hips.z and abs(p.center.x) < .4: p.material_index = 2
        if elbow.x - .12 < abs(p.center.x) < wrist.x - .05 and p.center.z > WAIST: p.material_index = 2  # and an under-sleeve, close to the arm
    for v in human.data.vertices:
        a = abs(v.co.x); t = smooth(elbow.x - .10, elbow.x - .04, a) * (1 - smooth(wrist.x - .09, wrist.x - .05, a)) if v.co.z > WAIST else 0
        if t: v.co.y += (elbow.y - v.co.y) * .22 * t; v.co.z += (elbow.z - v.co.z) * .22 * t
def reduce(o, tris):
    now = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if now > tris: m = o.modifiers.new("d", "DECIMATE"); m.ratio = tris / now; apply_modifiers(o)
if OUTFIT: reduce(human, 12000)
if HAIR: reduce(parts["Hair"], 3500)

def straw(o):
    """A pattern at one real-world scale."""
    l = o.data.uv_layers.new(name="UVMap")
    for p in o.data.polygons:
        for li in p.loop_indices: c = o.data.vertices[o.data.loops[li].vertex_index].co; l.data[li].uv = (c.x * 3, c.y * 3)

# ---- weights -------------------------------------------------------------------------------------------------------
def weigh(o, fn):
    for v in o.data.vertices:
        for b, w in fn(v.co).items():
            if w > .001: (o.vertex_groups.get("mixamorig:" + b) or o.vertex_groups.new(name="mixamorig:" + b)).add([v.index], w, "REPLACE")
for side, o in soles: weigh(o, lambda c, s="Left" if side > 0 else "Right": {s + "Foot": 1})
for o in parts.values():
    o.vertex_groups.clear(); weigh(o, lambda c: {"Head": 1})
if hat: weigh(hat, lambda c: {"Head": 1})
clothing = [o for o in (kimono, hakama, hat) if o]
if hat: straw(hat)
for kind, slot in (("Hair", "hair"), ("Eyebrows", "brow"), ("Eyes", "eye")):
    if kind not in parts: continue
    o = parts[kind]; src = next(n.image for m in o.data.materials for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image)
    im = src.copy(); size = {"hair": 1024, "brow": 512, "eye": 512}[slot]; im.scale(size, size); px = np.array(im.pixels[:], dtype=np.float32).reshape(-1, 4)
    if slot != "eye": g = px[:, :3].mean(1, keepdims=True); px[:, :3] = g * np.array([WHO.get("hair_tint", (.20, .18, .175))]) + .012
    im.pixels = px.ravel().tolist(); im.file_format = "PNG"; im.filepath_raw = f"{ART}/Textures/{NAME}_{slot}.png"; im.save()
    o.data.materials.clear(); o.data.materials.append(material(f"{NAME}_{slot}"))
folder = f"{DATA}/skins/{SKIN}"; im = bpy.data.images.load(f"{folder}/" + next(f for f in os.listdir(folder) if f.endswith(".png"))); im.scale(2048, 2048)
px = np.array(im.pixels[:], dtype=np.float32).reshape(-1, 4); px[:, :3] = np.clip(px[:, :3], 0, 1) ** 1.18 * np.array([WHO.get("skin_tint", (.94, .86, .80))]); px[:, 3] = 1  # weathered by the sun
im.pixels = px.ravel().tolist(); im.file_format = "PNG"; im.filepath_raw = f"{ART}/Textures/{NAME}_skin.png"; im.save()

# ---- one body, one skeleton --------------------------------------------------------------------------------------------
keep = {b.name for b in arm.data.bones if not any(x in b.name for x in ("Breast", "Buttock", "Jaw", "Eye", "Orbicularis", "Root"))}
pieces = [human, *clothing, *[o for _, o in soles], *parts.values()]
for o in pieces:
    o.parent = None
    for l in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(l)
    (o.data.uv_layers[0] if o.data.uv_layers else o.data.uv_layers.new()).name = "UVMap"
    o.data.shape_keys and activate(o)
    for old, new in (("Breast", "Spine2"), ("Buttock", "Hips"), ("Jaw", "Head"), ("Eye", "Head"), ("Orbicularis", "Head")):
        for g in [g for g in o.vertex_groups if g.name.startswith("mixamorig:") and old in g.name]:
            to = o.vertex_groups.get("mixamorig:" + new) or o.vertex_groups.new(name="mixamorig:" + new); gi = g.index
            for v in o.data.vertices:
                for e in v.groups:
                    if e.group == gi and e.weight > 0: to.add([v.index], e.weight, "ADD"); break
    for g in [g for g in o.vertex_groups if g.name not in keep and not g.name.startswith("Half_")]: o.vertex_groups.remove(g)
bpy.ops.object.select_all(action="DESELECT")
for o in pieces: o.select_set(True)
bpy.context.view_layer.objects.active = human; bpy.ops.object.join()
human.name = NAME + "_Body"; human.data.name = NAME + "_Body"
loose = sum(1 for v in human.data.vertices if not v.groups); assert loose == 0, f"{loose} vertices follow no bone"
activate(arm); bpy.ops.object.mode_set(mode="EDIT")
for b in list(arm.data.edit_bones):
    if b.name not in keep: arm.data.edit_bones.remove(b)
for b in arm.data.edit_bones:  # Mixamo's bone axes, as in import_character.py
    n = b.name.split(":")[-1]; b.use_connect = False
    if n in ("Hips", "Neck", "Head") or n.startswith("Spine"): b.tail = b.head + Vector((0, 0, b.length)); b.align_roll(Vector((0, -1, 0)))
    elif "Thumb" in n: continue
    elif any(q in n for q in ("Shoulder", "Arm", "Hand")): b.align_roll(Vector((0, 0, -1)))
    elif "UpLeg" in n or n.endswith("Leg"): b.align_roll(Vector((0, -1, 0)))
    elif "Foot" in n or "Toe" in n: b.align_roll(Vector((0, 0, 1)))
bpy.ops.object.mode_set(mode="OBJECT")
add_twist(arm, [human]); add_half(arm, [human]); activate(human)
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
human.parent = arm; human.modifiers.new("Armature", "ARMATURE").object = arm; arm.name = NAME
bpy.ops.object.select_all(action="DESELECT"); human.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{NAME}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    bake_space_transform=False, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="OFF")
print("##", NAME, "tris", sum(len(p.vertices) - 2 for p in human.data.polygons), "slots", [m.name for m in human.data.materials])

if PREVIEW:
    look = dict(trim=(.02, .025, .04), inner=(.75, .72, .65), tabi=(.6, .58, .53) if OUTFIT else (.16, .18, .20), sandal=(.45, .32, .16), hat=(.55, .42, .22))
    for m in human.data.materials:
        m.use_nodes = True; bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); bsdf.inputs["Roughness"].default_value = .7; slot = m.name.split("_")[-1]
        if slot in look: bsdf.inputs["Base Color"].default_value = (*look[slot], 1); continue
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{ART}/Textures/{slot if slot in ('kimono', 'hakama') else NAME + '_' + slot}.png", check_existing=False); m.node_tree.links.new(t.outputs[0], bsdf.inputs[0])
        if slot in ("hair", "brow"): m.node_tree.links.new(t.outputs[1], bsdf.inputs["Alpha"])
    s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.4, .45, .5, 1)
    for e, p in ((160, (2, -3, 3.5)), (50, (-3, -2, 2)), (80, (0, 3, 3))):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = 1.2; lo = bpy.data.objects.new("l", l); lo.location = p; lo.rotation_euler = (Vector((0, 0, 1)) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); s.collection.objects.link(lo)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 70; s.render.resolution_x = s.render.resolution_y = 700
    for i, (deg, z, d) in enumerate(((0, .92, 4.0), (40, .92, 4.0), (180, .92, 4.0), (0, 1.60, .95), (38, 1.60, .95), (90, 1.60, .95))):
        a = math.radians(deg); t = Vector((0, 0, z)); p = t + Vector((math.sin(a) * d, -math.cos(a) * d, .05)); cam.location = p; cam.rotation_euler = (t - p).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = f"{PREVIEW}/p{i}.png"; bpy.ops.render.render(write_still=True)
