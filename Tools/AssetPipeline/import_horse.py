"""Turns the horse of ArtSource/Animals/Horse (one closed shell without bones, looking to -y) into a riding horse for the game: real size, a skeleton, skin that
follows it, three versions (near, middle, far) and its textures. The source is never changed. HorseBody.cs moves it.
Saddle and bridle (tack.py) go into the same model, on the same bones, as Tack_LOD0..2.
Bones: Root, Trunk (the ribs, carries Saddle and Breath), Chest, Neck0..2, Head, Jaw, EarL, EarR, Loin, Croup, Tail0..4, and per leg (FL FR HL HR)
Blade, Arm, Forearm, Cannon, Pastern, Hoof in front, Thigh, Gaskin, Cannon, Pastern, Hoof behind;
StirrupL, StirrupR under the Saddle, BitL, BitR under the Head for the reins.
Usage: blender -b --factory-startup -P import_horse.py -- <Assets/Game/Art> [folder for pictures of bent joints] [only these]"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector as V, Matrix, Quaternion
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tack as tacks

ARGS = sys.argv[sys.argv.index("--") + 1:]; ART = ARGS[0]
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../ArtSource/Animals/Horse")
WITHERS = 1.45  # metres from the ground to the withers
NAME = "RidingHorse"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f"{SRC}/Horse.fbx")
body = next(o for o in bpy.data.objects if o.type == "MESH")
K = WITHERS / .566  # in the source the withers are .566 high
body.data.transform(Matrix.Scale(K, 4) @ body.matrix_world); body.matrix_world = Matrix.Identity(4); body.parent = None
P = np.array([v.co for v in body.data.vertices])

# ---------------------------------------------------------------- joints
def middle(z, side, front):
    """The middle of a leg at a height: legs of the model do not stand quite alike."""
    y = P[:, 1] / K; near = (np.abs(P[:, 2] / K - z) < .008) & (P[:, 0] * side > .03 * K) & ((y < .05) if front else ((y > .22) & (y < .425)))
    q = P[near] / K; return V(((q[:, 0].min() + q[:, 0].max()) / 2, (q[:, 1].min() + q[:, 1].max()) / 2, z))
J = {}
def bone(name, a, b, up): J[name] = (V(a) * K, V(b) * K, up)
bone("Root", (0, .10, .42), (0, .0, .42), None)
bone("Trunk", (0, .10, .47), (0, -.04, .47), "Root")
bone("Saddle", (0, .035, .535), (0, -.02, .535), "Trunk")
bone("Breath", (0, .06, .42), (0, -.02, .42), "Trunk")
bone("Chest", (0, -.04, .47), (0, -.12, .47), "Trunk")
bone("Neck0", (0, -.120, .475), (0, -.200, .530), "Chest")
bone("Neck1", (0, -.200, .530), (0, -.285, .575), "Neck0")
bone("Neck2", (0, -.285, .575), (0, -.365, .605), "Neck1")
bone("Head", (0, -.365, .605), (0, -.475, .47), "Neck2")
bone("Jaw", (0, -.375, .535), (0, -.455, .445), "Head")
bone("Loin", (0, .10, .47), (0, .22, .49), "Trunk")
bone("Croup", (0, .22, .49), (0, .36, .50), "Loin")
tail = [(.385, .527), (.432, .515), (.462, .455), (.470, .375), (.472, .29), (.470, .12)]
for i in range(5): bone(f"Tail{i}", (0, *tail[i]), (0, *tail[i + 1]), f"Tail{i - 1}" if i else "Croup")
for side, s in (("L", 1), ("R", -1)):  # it looks to -y, so its left is +x
    bone("Ear" + side, (s * .029, -.385, .628), (s * .037, -.415, .664), "Head")
    f = "F" + side; m = [middle(z, s, True) for z in (.327, .200, .070, .024)]
    elbow, knee, fetlock, foot = m; elbow.x = s * .064  # there the chest is in the way of measuring
    elbow.y += .004; fetlock.y -= .002
    bone("Blade" + f, (s * .050, -.055, .535), (s * .078, -.170, .398), "Chest"); bone("Arm" + f, (s * .078, -.170, .398), elbow, "Blade" + f)
    bone("Forearm" + f, elbow, knee, "Arm" + f); bone("Cannon" + f, knee, fetlock, "Forearm" + f); bone("Pastern" + f, fetlock, foot, "Cannon" + f)
    bone("Hoof" + f, foot, foot + V((0, -.030, -.020)), "Pastern" + f)
    h = "H" + side; hock, fetlock, foot = (middle(z, s, False) for z in (.218, .068, .024)); hock.y += .004
    bone("Thigh" + h, (s * .058, .322, .458), (s * .078, .272, .358), "Croup"); bone("Gaskin" + h, (s * .078, .272, .358), hock, "Thigh" + h)
    bone("Cannon" + h, hock, fetlock, "Gaskin" + h); bone("Pastern" + h, fetlock, foot, "Cannon" + h); bone("Hoof" + h, foot, foot + V((0, -.030, -.020)), "Pastern" + h)

tack = tacks.Tack(body, J["Head"][0], J["Head"][1]); tack.saddle(); tack.stirrup(1); tack.stirrup(-1); tack.bridle()
for side, s in (("L", 1), ("R", -1)):
    top = V((tacks.HANG.x * s, tacks.HANG.y, tacks.HANG.z)); J["Stirrup" + side] = (top, top - V((0, 0, .2)), "Saddle"); J["Bit" + side] = (tack.ring[s], tack.ring[s] + V((0, .05, 0)), "Head")

arm = bpy.data.objects.new(NAME, bpy.data.armatures.new(NAME)); bpy.context.scene.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for n, (a, b, up) in J.items():
    e = arm.data.edit_bones.new(n); e.head, e.tail = a, b
    if up: e.parent = arm.data.edit_bones[up]
    e.use_deform = n not in ("Root", "Saddle", "Breath", "Jaw") and not n.startswith(("Stirrup", "Bit"))
bpy.ops.object.mode_set(mode="OBJECT")

# ---------------------------------------------------------------- skin: heat from the bones, then the places where heat knows nothing of a horse
for o in bpy.data.objects: o.select_set(o in (body, arm))
bpy.context.view_layer.objects.active = arm; bpy.ops.object.parent_set(type="ARMATURE_AUTO")
names = [g.name for g in body.vertex_groups]; col = {n: i for i, n in enumerate(names)}
for n in J:
    if n not in col: col[n] = len(names); names.append(n)
W = np.zeros((len(P), len(names)))
for v in body.data.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
print("## without heat", int((W.sum(1) < .01).sum()))
Q = P / K; x, y, z = Q.T
def ramp(a, b, t): t = np.clip((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def cols(*start): return [i for i, n in enumerate(names) if n.startswith(start)]

# The tail hangs free of the rump: hair behind the line of the buttocks belongs to it alone.
rump = np.interp(z, [.0, .10, .22, .26, .30, .36, .42, .47, .50, .53, .56], [.40, .402, .418, .412, .392, .404, .414, .409, .400, .382, .376])
hair = np.where((z > .09), ramp(-.003, .009, y - rump), 0) * (np.abs(x) < .062)
near = [[] for _ in P]  # below the buttocks: whatever hangs together with the tip, so that the hocks beside it stay out
for e in body.data.edges: a, b = e.vertices; near[a].append(b); near[b].append(a)
todo = [int(i) for i in np.nonzero((hair > .4) & (z > .26) & (z < .30))[0]] + [int(np.argmin(np.where(y > .43, z, 9)))]; hangs = set(todo)
while todo:
    for b in near[todo.pop()]:
        if b not in hangs and z[b] < .30: hangs.add(b); todo.append(b)
hanging = np.zeros(len(P)); hanging[list(hangs)] = 1; hair = np.where(z < .30, hanging, hair); print("## tail below the buttocks", len(hangs), "reaches forward to", round(y[hanging > 0].min(), 3))
T = np.zeros((len(P), 5))
along = np.interp(-z, [-.535, -.515, -.455, -.375, -.29, -.12], [0, 1, 2, 3, 4, 5]); along = np.where((z > .50) & (y < .432), np.interp(y, [.375, .432], [0, 1]), along)
for i in range(5): T[:, i] = np.clip(1 - np.abs(along - (i + .5)), 0, 1)
T[along < .5, 0] = 1; T[along > 4.5, 4] = 1; T /= T.sum(1, keepdims=True)
W[:, cols("Tail")] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-6); W *= (1 - hair)[:, None]
for i in range(5): W[:, col[f"Tail{i}"]] = T[:, i] * hair
lost = W.sum(1) < .01; W[lost, col["Croup"]] = 1

# A left leg moves nothing of the right one, front legs nothing of the hind ones; the legs let go of the back.
for tag, s in (("L", 1), ("R", -1)):
    for f in "FH":
        c = [i for i, n in enumerate(names) if n.endswith(f + tag) and not n.startswith("Ear")]
        keep = ramp(-.022, .022, x * s); W[:, c] *= keep[:, None]
top = ramp(.565, .500, z); W[:, cols("Blade")] *= top[:, None]
W[:, cols("Thigh")] *= ramp(.545, .455, z)[:, None]
W[:, cols("Loin", "Trunk", "Croup")] += .0001

# Mane and forelock are carried by the crest below them.
def spread(names_, at, amount):
    """Shares a weight out over bones that lie one behind the other, by where a point is along them."""
    out = np.zeros((len(P), len(names_)))
    for i in range(len(names_)): out[:, i] = np.clip(1 - np.abs(at - i), 0, 1)
    return out * amount[:, None]
a0, a1 = V((0, -.120, .475)), V((0, -.365, .605)); d = (a1 - a0); t = ((y - a0.y) * d.y + (z - a0.z) * d.z) / d.length_squared
necks = ["Chest", "Neck0", "Neck1", "Neck2", "Head"]; crest = ramp(.05, .16, t) * ramp(.50, .56, z - .25 * (y + .12)) * (y < -.05) * (y > -.40)
smooth = spread(necks, np.clip(t * 3 + .5, 0, 4), crest * .85); W *= (1 - crest * .85)[:, None]
for i, n in enumerate(necks): W[:, col[n]] += smooth[:, i]
# The skull does not bend: in front of the cheeks everything is head, ears by their own bones.
skull = ramp(-.368, -.395, y + .30 * (z - .56)); ear = {s: ramp(.626, .640, z) * (x * s > .012) * (y > -.43) for s in (1, -1)}; ears = np.maximum(ear[1], ear[-1]); keep = 1 - np.maximum(skull, ears)
W *= keep[:, None]; W[:, col["Head"]] += skull * (1 - ears); W[:, col["EarL"]] += ear[1]; W[:, col["EarR"]] += ear[-1]
# The lower jaw: behind the corner of the mouth it fades into the cheek.
low = ramp(.005, -.012, (z - .463) - (-.62) * (y + .455) * .75) * ramp(-.395, -.43, y) * skull; W[:, col["Head"]] -= np.minimum(W[:, col["Head"]], low * .9); W[:, col["Jaw"]] += low * .9
# Breath: the flanks and the belly between elbow and stifle.
flank = ramp(-.07, .0, y) * ramp(.25, .16, y) * ramp(.52, .45, z) * ramp(.275, .315, z) * .65;  # not the legs
W *= (1 - flank)[:, None]; W[:, col["Breath"]] += flank
# Horn is hard.
for tag in ("FL", "FR", "HL", "HR"):
    s = 1 if tag[1] == "L" else -1; foot = (x * s > 0) & ((y < .05) if tag[0] == "F" else ((y > .22) & (hair < .5))); hard = ramp(.040, .030, z) * foot
    W *= (1 - hard)[:, None]; W[:, col["Hoof" + tag]] += hard

W /= W.sum(1, keepdims=True)
# Smooth over the skin, except where borders are meant.
E = np.array([e.vertices for e in body.data.edges]); n_ = np.bincount(E.ravel(), minlength=len(P))[:, None]
firm = np.maximum.reduce([hair, ears, (z < .05).astype(float), skull * .8])[:, None]
for _ in range(6):
    S = np.zeros_like(W); np.add.at(S, E[:, 0], W[E[:, 1]]); np.add.at(S, E[:, 1], W[E[:, 0]]); W = W * (.5 + .5 * firm) + (S / n_) * (.5 - .5 * firm)
low4 = np.sort(W, 1)[:, -4][:, None]; W = np.where(W >= low4, W, 0); W /= W.sum(1, keepdims=True)
body.vertex_groups.clear()
for i, n in enumerate(names):
    g = body.vertex_groups.new(name=n)
    for v in np.nonzero(W[:, i] > .002)[0]: g.add([int(v)], float(W[v, i]), "REPLACE")

# ---------------------------------------------------------------- versions
body.data.materials.clear(); body.data.materials.append(bpy.data.materials.new("riding_horse")); body.data.uv_layers[0].name = "UVMap"
made = []
for v, share in enumerate((1, .34, .09)):
    c = body.copy(); c.data = body.data.copy(); bpy.context.scene.collection.objects.link(c); c.name = c.data.name = f"{NAME}_LOD{v}"
    if share < 1:
        for o in bpy.data.objects: o.select_set(o is c)
        bpy.context.view_layer.objects.active = c; m = c.modifiers.new("d", "DECIMATE"); m.ratio = share; c.modifiers.move(1, 0); bpy.ops.object.modifier_apply(modifier="d")
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4 if v == 1 else 2); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    made.append(c)
# The tack: hard things hang on one bone, a cord that lies on the skin goes with the skin.
gear = tack.build(bpy.data.materials.new("tack")); near = tacks.BVHTree.FromPolygons([V(p) for p in P], [tuple(f.vertices) for f in body.data.polygons])
for n in J: gear.vertex_groups.new(name=n)
for i, n in enumerate(tack.bone):
    if n: gear.vertex_groups[n].add([i], 1, "REPLACE"); continue
    face = body.data.polygons[near.find_nearest(V(tack.at[i]))[2]]; w = W[list(face.vertices)].mean(0); w[w < .06] = 0; w /= w.sum()
    for k in np.nonzero(w)[0]: gear.vertex_groups[names[k]].add([i], float(w[k]), "REPLACE")
gear.parent = arm; gear.modifiers.new("Armature", "ARMATURE").object = arm; tacked = []
for v, share in enumerate((1, .45, .16)):
    c = gear.copy(); c.data = gear.data.copy(); bpy.context.scene.collection.objects.link(c); c.name = c.data.name = f"Tack_LOD{v}"
    if share < 1:
        for o in bpy.data.objects: o.select_set(o is c)
        bpy.context.view_layer.objects.active = c; m = c.modifiers.new("d", "DECIMATE"); m.ratio = share; c.modifiers.move(1, 0); bpy.ops.object.modifier_apply(modifier="d")
    tacked.append(c)
bpy.data.objects.remove(gear); print("## Tack tris", [sum(len(f.vertices) - 2 for f in c.data.polygons) for c in tacked])
bpy.data.objects.remove(body)
for v, c in enumerate(made): c.name = f"{NAME}_LOD{v}"
for o in bpy.data.objects: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{NAME}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False)
print("##", NAME, "tris", [sum(len(f.vertices) - 2 for f in c.data.polygons) for c in made])

def pixels(name): im = bpy.data.images.load(f"{SRC}/horse_{name}.jpg"); w, h = im.size; return np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4), w, h
def save(px, w, h, path, alpha):
    im = bpy.data.images.new("out", w, h, alpha=alpha); im.alpha_mode = "CHANNEL_PACKED" if alpha else "NONE"; im.pixels = px.ravel(); im.file_format = "PNG"; im.filepath_raw = path; im.save(); return im
color, w, h = pixels("basecolor"); rough, rw, rh = pixels("roughness"); print("## textures", w, h, rw, rh)
if (rw, rh) == (w, h): color[..., 3] = 1 - rough[..., 0]  # the game keeps smoothness in the colour picture
skin = save(color, w, h, f"{ART}/Textures/riding_horse.png", True)
n, w, h = pixels("normal"); save(n, w, h, f"{ART}/Textures/riding_horse_n.png", False)

gear = tacks.picture(f"{ART}/Textures/tack.png", save)

# ---------------------------------------------------------------- pictures of bent joints
if len(ARGS) > 1:
    out = ARGS[1]; os.makedirs(out, exist_ok=True)
    for m, image in ((made[0].data.materials[0], skin), (tacked[0].data.materials[0], gear)):
        m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .6; tx = m.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = image; m.node_tree.links.new(tx.outputs[0], b.inputs[0])
    sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 900, 720; wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.6, .65, .75, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.8, 0, .9); sc.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    for c in made[1:] + tacked[1:]: c.hide_render = True
    def turn(name, deg, axis=(1, 0, 0)):
        """Turns a bone about an axis of the world, as it stands now. About x: positive swings what hangs forward (to -y)."""
        bpy.context.view_layer.update(); p = arm.pose.bones[name]; at = p.matrix.translation.copy(); p.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg), 4, V(axis)) @ Matrix.Translation(-at) @ p.matrix
    only = ARGS[2].split(",") if len(ARGS) > 2 else []
    poses = {
        "0_rest": [],
        "1_folded": [("BladeFL", -12), ("ArmFL", -25), ("ForearmFL", -40), ("CannonFL", 95), ("PasternFL", 35), ("HoofFL", 15), ("ThighHL", -35), ("GaskinHL", 75), ("CannonHL", -65), ("PasternHL", 30), ("HoofHL", 12)],
        "2_stretched": [("BladeFL", -12), ("ArmFL", -28), ("ForearmFL", 8), ("BladeFR", 10), ("ArmFR", 28), ("PasternFR", 25), ("ThighHL", 32), ("GaskinHL", -8), ("CannonHL", 12), ("PasternHL", 25), ("ThighHR", -28), ("GaskinHR", 6), ("CannonHR", -4)],
        "3_grazing": [("Neck0", -42), ("Neck1", -26), ("Neck2", -14), ("Head", 6), ("Jaw", -9)],
        "4_proud": [("Neck0", 16), ("Neck1", 8), ("Neck2", -6), ("Head", -20), ("Tail0", -30), ("Tail1", -20), ("Tail2", -14), ("Loin", 6), ("Croup", 8)],
        "5_aside": [("Neck0", 20, (0, 0, 1)), ("Neck1", 18, (0, 0, 1)), ("Neck2", 14, (0, 0, 1)), ("Head", 8, (0, 0, 1)), ("Tail1", 22, (0, 1, 0)), ("Tail2", 20, (0, 1, 0)), ("Loin", -6, (0, 0, 1)), ("EarL", 35, (0, 0, 1))],
    }
    for n, turns in poses.items():
        for p in arm.pose.bones: p.matrix_basis.identity()
        for name, deg, *axis in turns: turn(name, -deg if not axis else deg, *axis)
        if only and n not in only: continue
        for view, eye, at in (("side", (4.6, -.1, 1.1), (0, -.0, .85)), ("quarter", (2.6, -2.9, 1.5), (0, -.1, .85)), ("saddle", (1.5, -1.3, 2.1), (0, .02, 1.2)), ("behind", (1.4, 1.9, 1.7), (.1, .0, 1.15)), ("head", (1.0, -2.1, 1.7), (0, -1.05, 1.35))):
            cam.location = eye; cam.rotation_euler = (V(at) - V(eye)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{out}/{n}_{view}.png"; bpy.ops.render.render(write_still=True)
    print("## joints", {n: tuple(round(c, 3) for c in a) for n, (a, b, up) in J.items() if n[-2:] in ("FL", "HL")})
