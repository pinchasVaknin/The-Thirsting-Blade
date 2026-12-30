"""Turns the bear and the wolf of ArtSource/Animals (one closed shell each, no bones, head to one side, feet not level) into animals the game can move: looking straight ahead,
real size, a skeleton, skin that follows it, a mouth that opens, three versions (near, middle, far) and textures. The sources are never changed. BeastBody.cs moves them.
Bones of both: Root, Trunk (the ribs, carries Breath), Chest, Neck0..2, Head, Jaw, Tongue, EarL, EarR, Loin, Croup, Tail0.., and per leg (FL FR HL HR)
Blade, Arm, Forearm, Foot, Toes in front, Thigh, Shin, Foot, Toes behind. A bear stands on the whole Foot, a wolf on its Toes.
Everything below is given in the measure of the source: the animal looks to -y, its left is +x, up is z.
Usage: blender -b --factory-startup -P import_beast.py -- <Bear|Wolf> <Assets/Game/Art> [folder for pictures] [only these]"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import beast_mouth as mouths

ARGS = sys.argv[sys.argv.index("--") + 1:]; NAME, ART = ARGS[:2]; OUT = ARGS[2] if len(ARGS) > 2 else None; ONLY = ARGS[3].split(",") if len(ARGS) > 3 else []
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../ArtSource/Animals", NAME)

# legs: joints from the top down as (y, z) of the left and of the right leg, for they do not stand alike; x is measured.
BEASTS = {
    "Bear": dict(yaw=0, shift=0, height=1.35 / .66, look=27.5, through=(-.100, -.407), skull=(.125, .555), ear=((.088, .110, .610), (.102, .112, .668), .65), nose=(-.108, .500),
        mouth=dict(line=[(-.545, .4775), (-.495, .4775), (-.478, .4805), (-.465, .4870), (-.448, .4935)], wide=.06, jaw=(-.385, .515), deep=.013, throat=.040, canine=.13, inside=.009, gum=.003, tooth=.0115, tongue=.013, lift=.010, open=True),
        spine=[("Trunk", (.10, .48), (-.06, .48)), ("Chest", (-.06, .48), (-.20, .50))], neck=(-.21, .51), loin=((.10, .49), (.21, .50)), croup=((.21, .50), (.38, .48)),
        tail=[(.415, .545), (.460, .515), (.500, .470)],
        fore=dict(x=(.085, .110), L=[(-.09, .600), (-.215, .430), (-.120, .290), (-.150, .080), (-.228, .026), (-.280, .016)], R=[(-.09, .600), (-.200, .430), (-.095, .290), (-.115, .080), (-.192, .026), (-.245, .016)]),
        hind=dict(x=(.085, .115), L=[(.320, .450), (.275, .285), (.402, .075), (.322, .026), (.280, .016)], R=[(.300, .450), (.232, .285), (.352, .075), (.270, .026), (.226, .016)])),
    "Wolf": dict(yaw=-47.6, shift=-.083, height=.80 / .785, look=44.5, through=(-.173, -.430), skull=(.080, .835), ear=((.068, .045, .900), (.084, .040, .995), .49), nose=(-.108, .740),
        mouth=dict(line=[(-.640, .7118), (-.585, .7118), (-.565, .7105), (-.548, .7160), (-.525, .7290), (-.497, .7410)], wide=.075, jaw=(-.440, .775), deep=.014, throat=.045, canine=.19, inside=.006, gum=.003, tooth=.018, tongue=.013, lift=.012, open=False),
        spine=[("Trunk", (.10, .64), (-.06, .63)), ("Chest", (-.06, .63), (-.20, .64))], neck=(-.20, .66), loin=((.10, .64), (.22, .68)), croup=((.22, .68), (.38, .68)),
        tail=[(.415, .690), (.470, .610), (.500, .510), (.520, .410), (.530, .310), (.545, .170)],
        fore=dict(x=(.055, .070), L=[(-.09, .755), (-.265, .570), (-.150, .455), (-.188, .150), (-.238, .040), (-.300, .018)], R=[(-.09, .755), (-.258, .570), (-.140, .455), (-.172, .150), (-.228, .040), (-.290, .018)]),
        hind=dict(x=(.058, .075), L=[(.330, .660), (.245, .455), (.385, .225), (.322, .042), (.272, .022)], R=[(.330, .660), (.245, .455), (.385, .225), (.322, .042), (.272, .022)])),
}
B = BEASTS[NAME]; K = B["height"]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f"{SRC}/{NAME}.fbx")
body = next(o for o in bpy.data.objects if o.type == "MESH")
body.data.transform(Matrix.Translation((B["shift"], 0, 0)) @ Matrix.Rotation(math.radians(B["yaw"]), 4, "Z") @ body.matrix_world); body.matrix_world = Matrix.Identity(4); body.parent = None
P = np.array([v.co for v in body.data.vertices]); P[:, 2] -= P[:, 2].min()
body.data.vertices.foreach_set("co", P.ravel()); body.data.update()
def ramp(a, b, t): t = np.clip((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- joints, where they are and where they shall be
# The head by itself: "across" to its left, "back" from the nose, both level. It is only turned aside, not tilted: judged by eye on pictures from ahead.
look = math.radians(B["look"]); ACROSS = np.array([math.cos(look), -math.sin(look), 0]); BACK = np.array([math.sin(look), math.cos(look), 0]); THROUGH = np.array([*B["through"], 0])
H = np.stack([(P - THROUGH) @ ACROSS, (P - THROUGH) @ BACK, P[:, 2]], 1)
def in_head(p): return V(THROUGH + ACROSS * p[0] + BACK * p[1] + np.array([0, 0, p[2]]))
J, REST = {}, {}  # name: (from, to, parent) in the source and as the animal shall stand
def bone(name, a, b, up, a1, b1): J[name] = (V(a), V(b), up); REST[name] = (V(a1), V(b1), up)
def same(name, a, b, up): bone(name, a, b, up, a, b)
def mid(p): return (0, *p)
same("Root", (0, .10, B["spine"][0][1][1]), (0, .0, B["spine"][0][1][1]), None)
for (name, a, b), up in zip(B["spine"], ("Root", "Trunk")): same(name, mid(a), mid(b), up)
same("Breath", (0, .08, B["spine"][0][1][1] - .06), (0, -.02, B["spine"][0][1][1] - .06), "Trunk")
same("Loin", *map(mid, B["loin"]), "Trunk"); same("Croup", *map(mid, B["croup"]), "Loin")
for i in range(len(B["tail"]) - 1): same(f"Tail{i}", mid(B["tail"][i]), mid(B["tail"][i + 1]), f"Tail{i - 1}" if i else "Croup")

# The neck bends aside in the source; straightened it is as long as before.
start, skull = V(mid(B["neck"])), in_head((0, *B["skull"])); far = (skull - start).length
def curve(t): a, b = start + V((0, -far * .4, (skull.z - start.z) * .3)), skull + V(BACK) * far * .3; u = 1 - t; return a * 3 * u * u * t + b * 3 * u * t * t + start * u ** 3 + skull * t ** 3
bent = [curve(i / 3) for i in range(4)]; straight = [start.copy()]
for i in range(3): d = bent[i + 1] - bent[i]; straight.append(straight[-1] + V((0, -math.hypot(d.x, d.y), d.z)))
for i in range(3): bone(f"Neck{i}", bent[i], bent[i + 1], f"Neck{i - 1}" if i else "Chest", straight[i], straight[i + 1])
def head_bone(name, a, b, up): o = straight[3] - V((0, *B["skull"])); bone(name, in_head(a), in_head(b), up, V(a) + o, V(b) + o)
head_bone("Head", (0, *B["skull"]), (0, *B["nose"]), "Neck2")
for side, s in (("L", 1), ("R", -1)):
    a, b, _ = B["ear"]; head_bone("Ear" + side, (a[0] * s, *a[1:]), (b[0] * s, *b[1:]), "Head")

def middle(side, y, z, wide):
    near = (np.abs(P[:, 2] - z) < .03) & (np.abs(P[:, 1] - y) < .06) & (P[:, 0] * side > .005)
    return (P[near, 0].min() + P[near, 0].max()) / 2 if near.sum() > 3 else side * wide
for part, names, up in (("fore", ("Blade", "Arm", "Forearm", "Foot", "Toes"), "Chest"), ("hind", ("Thigh", "Shin", "Foot", "Toes"), "Croup")):
    leg = B[part]; n = len(names) - 3; at = {}
    for side, s in (("L", 1), ("R", -1)):
        xs = [s * leg["x"][0]] + [s * leg["x"][1]] * n + [middle(s, y, z, leg["x"][1]) for y, z in leg[side][n + 1:]]
        xs[-1] = xs[-2] + (xs[-1] - xs[-2]) * .5; at[s] = [V((x, y, z)) for x, (y, z) in zip(xs, leg[side])]
    both = [V(((l.x - r.x) / 2, (l.y + r.y) / 2, (l.z + r.z) / 2)) for l, r in zip(at[1], at[-1])]
    print("##", part, [tuple(round(c, 3) for c in p) for p in both])
    for side, s in (("L", 1), ("R", -1)):
        goal = [V((s * p.x, p.y, p.z)) for p in both]
        for i, name in enumerate(names): bone(name + part[0].upper() + side, at[s][i], at[s][i + 1], up if i == 0 else names[i - 1] + part[0].upper() + side, goal[i], goal[i + 1])

def skeleton(name, joints, all_=False):
    arm = bpy.data.objects.new(name, bpy.data.armatures.new(name)); bpy.context.scene.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm
    for o in bpy.data.objects: o.select_set(o is arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for n, (a, b, up) in joints.items():
        e = arm.data.edit_bones.new(n); e.head, e.tail = a, b
        if up: e.parent = arm.data.edit_bones[up]
        e.use_deform = all_ or n not in ("Root", "Breath")
    bpy.ops.object.mode_set(mode="OBJECT"); return arm

# ---------------------------------------------------------------- skin: heat from the bones, then the places where heat knows nothing of an animal
arm = skeleton("bent", J)
for o in bpy.data.objects: o.select_set(o in (body, arm))
bpy.context.view_layer.objects.active = arm; bpy.ops.object.parent_set(type="ARMATURE_AUTO")
names = [g.name for g in body.vertex_groups]; col = {n: i for i, n in enumerate(names)}
for n in list(J) + ["Jaw", "Tongue"]:
    if n not in col: col[n] = len(names); names.append(n)
W = np.zeros((len(P), len(names)))
for v in body.data.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
E = np.array([e.vertices for e in body.data.edges]); n_ = np.bincount(E.ravel(), minlength=len(P))[:, None]
lost = W.sum(1) < .01; print("## without heat", int(lost.sum()))
def spread(W, keep):
    S = np.zeros_like(W); np.add.at(S, E[:, 0], W[E[:, 1]]); np.add.at(S, E[:, 1], W[E[:, 0]]); return W * keep + (S / n_) * (1 - keep)
for _ in range(60):  # from the neighbours
    if not lost.any(): break
    W = np.where(lost[:, None], spread(W, 0.), W); lost = W.sum(1) < 1e-4
x, y, z = P.T; hx, hy, hz = H.T
def cols(*start): return [i for i, n in enumerate(names) if n.startswith(start)]
for tag, s in (("L", 1), ("R", -1)):  # a left leg moves nothing of the right one
    for f in "FH":
        c = [i for i, n in enumerate(names) if n.endswith(f + tag)]; W[:, c] *= ramp(-.016, .016, x * s)[:, None]
W[:, cols("Trunk", "Loin", "Croup")] += .0001
W /= W.sum(1, keepdims=True)

# The skull does not bend; ears by their own bones.
nearby = np.linalg.norm(H - np.array([0, 0, B["skull"][1]]), axis=1) < .30; sy, sz = B["skull"]
skull_ = ramp(sy + .010, sy - .045, hy + .35 * (sz - hz)) * nearby * (np.abs(hx) < .16)
(ex, ey, ez), _, slope = B["ear"]; ear = {s: ramp(-.008, .014, hz - ez + slope * (hx * s - ex)) * (hx * s > ex * .45) * (np.abs(hy - ey) < .055) * nearby for s in (1, -1)}; ears = np.maximum(ear[1], ear[-1])
W[:, cols("Ear")] = 0; W *= (1 - np.maximum(skull_, ears))[:, None]; W[:, col["Head"]] += np.maximum(skull_, ears) - ears
for s, side in ((1, "L"), (-1, "R")): W[:, col["Ear" + side]] += ear[s]
# Breath: the flanks and the belly between elbow and knee.
by, bz = B["spine"][0][1]; low = z[(np.abs(y) < .05)].min(); flank = ramp(-.13, .0, y) * ramp(.24, .12, y) * ramp(bz + .10, bz - .02, z) * ramp(low - .02, low + .03, z) * .65
W *= (1 - flank)[:, None]; W[:, col["Breath"]] += flank
W /= W.sum(1, keepdims=True)
firm = np.maximum.reduce([ears, (z < .03).astype(float) * .8, skull_ * .8])[:, None]
for _ in range(8): W = spread(W, .5 + .5 * firm)

# ---------------------------------------------------------------- straightened: every bone carries its skin to where it shall be
def turn(n):
    (a, b, _), (a1, b1, _) = J[n], REST[n]
    if n.startswith(("Head", "Ear")): return Matrix.Rotation(look, 3, "Z")
    if n.startswith("Neck"): d = b - a; yaw = Matrix.Rotation(-math.atan2(d.x, -d.y), 3, "Z"); return yaw
    return (b - a).rotation_difference(b1 - a1).to_matrix()
N = np.zeros_like(P); used = np.zeros(len(P))
for n in J:
    w = W[:, col[n]]; r = np.array(turn(n)); N += w[:, None] * ((P - np.array(J[n][0])) @ r.T + np.array(REST[n][0])); used += w
P = N / used[:, None]
for part in ("FL", "FR", "HL", "HR"):  # each sole on the ground
    w = W[:, col["Foot" + part]] + W[:, col["Toes" + part]]; sole = P[w > .9][:, 2].min(); P[:, 2] -= sole * w; print("## sole", part, round(sole, 4))
J = REST; body.data.vertices.foreach_set("co", P.ravel()); body.modifiers.clear(); body.parent = None; bpy.data.objects.remove(arm)
if body.data.has_custom_normals:
    bpy.context.view_layer.objects.active = body; bpy.ops.mesh.customdata_custom_splitnormals_clear()
for f in body.data.polygons: f.use_smooth = True
body.data.update()
if NAME == "Wolf":  # loose folds of the source at the corners of the mouth
    fold = ramp(.030, .038, np.abs(P[:, 0])) * ramp(.074, .064, np.abs(P[:, 0])) * ramp(-.568, -.556, P[:, 1]) * ramp(-.478, -.490, P[:, 1]) * ramp(.712, .720, P[:, 2]) * ramp(.768, .758, P[:, 2])
    for _ in range(25): P = P + (spread(P, 0.) - P) * fold[:, None] * .7
    body.data.vertices.foreach_set("co", P.ravel()); body.data.update()
# ---------------------------------------------------------------- the mouth
shell = BVHTree.FromPolygons([V(p) for p in P], [tuple(f.vertices) for f in body.data.polygons])
def under_skin(p):
    hit, normal, _, far = shell.find_nearest(p); return far > .0022 and (hit - p).dot(normal) > 0
M = B["mouth"]; line = M["line"]; corner = line[-1]; hinge = M["jaw"]; M["front"] = P[(np.abs(P[:, 0]) < .012) & (P[:, 1] < corner[0]) & (P[:, 2] < mouths.height(line, P[:, 1])) & (P[:, 2] > corner[1] - .07)][:, 1].min()
def lower_jaw(p, below):
    """How much of a place of the skin goes with the lower jaw: in front of the corner all or nothing, behind it less and less."""
    if p.y <= corner[0]: return float(below)
    t = (p.y - corner[0]) / (hinge[0] + .02 - corner[0]); z = corner[1] + (hinge[1] - corner[1]) * t; r = .004 + (p.y - corner[0]) * .8
    return float((1 - ramp(0, 1, t)) * ramp(-.3 * r, .7 * r, z - p.z) * ramp(.13, .10, abs(p.x)))
J["Jaw"] = (V((0, *hinge)), V((0, M["front"], float(mouths.height(line, M["front"])) - .012)), "Head")
tip = M["front"] + (corner[0] - M["front"]) * .2; root = corner[0] - (corner[0] - M["front"]) * .15; J["Tongue"] = (V((0, root, corner[1] - M["deep"] * .4)), V((0, tip, float(mouths.height(line, tip)) - M["deep"] * .3)), "Jaw")

body.vertex_groups.clear()
for n in names: body.vertex_groups.new(name=n)
low4 = np.sort(W, 1)[:, -4][:, None]; W = np.where(W >= low4, W, 0); W /= W.sum(1, keepdims=True)
for i in range(len(names)):
    for v in np.nonzero(W[:, i] > .002)[0]: body.vertex_groups[i].add([int(v)], float(W[v, i]), "REPLACE")
skin, inside = bpy.data.materials.new(NAME.lower()), bpy.data.materials.new("beast_mouth")
body.data.materials.clear(); body.data.materials.append(skin); body.data.materials.append(inside); body.data.uv_layers[0].name = "UVMap"

def version(split, detail):
    """The animal as a mesh. split: with a mouth that opens."""
    bm = bmesh.new(); bm.from_mesh(body.data); uv = bm.loops.layers.uv.active; group = bm.verts.layers.deform.verify(); lift = bm.verts.layers.float.new("lift"); jaw = col["Jaw"]
    def carry(v, bone, share=1.):
        d = v[group]; d.clear(); d[col[bone]] = share
        if share < 1: d[jaw] = d.get(jaw, 0) + 1 - share
    upper = lower = lowers = None
    if split:
        if not M["open"]: upper, lower, lowers = mouths.cut(bm, line, M["wide"])
    for v in bm.verts:
        c = v.co
        if c.y > hinge[0] + .03 or abs(c.x) > .14 or abs(c.z - hinge[1]) > .16: continue
        if v.link_faces: m = sum((f.calc_center_median() for f in v.link_faces), V()) / len(v.link_faces); below = m.z < mouths.height(line, m.y)
        else: below = False
        if lowers is not None and c.y < corner[0] and abs(c.x) < M["wide"]: below = v in lowers
        s = lower_jaw(c, below)
        if s > .003:
            d = v[group]
            for k in d.keys(): d[k] *= 1 - s
            d[jaw] = d.get(jaw, 0) + s
        over = c.z - float(mouths.height(line, c.y)); long = corner[0] - M["front"]
        if not (below and c.y < corner[0]): v[lift] = float(ramp(.004, .018, abs(c.x)) * ramp(.048, .010, over) * ramp(-.02, 0, over) * ramp(corner[0] + .025, corner[0] - .015, c.y) * (.65 + .35 * ramp(M["front"] - .02, M["front"] + long * .35, c.y)))
    if split:
        if upper:
            rows = mouths.line_mouth(bm, uv, upper, lower, M, carry)
            for ring, share in ((rows["up"][1], .95), (rows["up"][2], .35)):
                for v, first in zip(ring, upper): v[lift] = first[lift] * share
            rims = [[v.co.copy() for v in r] for r in (upper, lower)]
        else:  # its jaws are apart already, joined in front by flesh that would be drawn out like dough: that goes, and a throat is put in behind
            through = [f for f in bm.faces if f.calc_center_median().y < corner[0] - .003 and all(abs(v.co.x) < M["wide"] for v in f.verts) and min(v[group].get(jaw, 0) for v in f.verts) < .5 < max(v[group].get(jaw, 0) for v in f.verts)]
            print("## flesh between the jaws taken out:", len(through)); bmesh.ops.delete(bm, geom=through, context="FACES"); rims = [[], []]; loops = []
            for r, s, bone in ((0, 1, "Head"), (1, -1, "Jaw")):
                halves = []
                for side in (1, -1):
                    half = []
                    for y in np.linspace(M["front"] + .004, corner[0], 9):
                        z = float(mouths.height(line, y)); q = [abs(v.co.x) for v in bm.verts if abs(v.co.y - y) < .012 and 0 < (v.co.z - z) * s < .020 and v.co.x * side > 0]; half.append(V((side * max(q, default=.02), y, z)))
                    halves.append(half); rims[r] += half
                ring = []
                for p in halves[0][::-1] + halves[1]:
                    v = bm.verts.new((p.x * (.80 if p.y < corner[0] - .002 else .97), p.y, p.z + (s * .003 if p.y < corner[0] - .002 else 0))); carry(v, bone); ring.append(v)
                loops.append(ring)
            mouths.line_mouth(bm, uv, *loops, M, carry)
        mouths.teeth(bm, uv, *rims, M, carry, detail, None if M["open"] else under_skin); mouths.tongue(bm, uv, M, carry)
    me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free()
    for m in (skin, inside): me.materials.append(m)
    return me

def thing(name, me):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    for n in names: o.vertex_groups.new(name=n)
    return o
def only(me, keep):
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != keep], context="FACES"); bm.to_mesh(me); bm.free(); return me
def active(*obs):
    for o in bpy.data.objects: o.select_set(o in obs)
    bpy.context.view_layer.objects.active = obs[0]
def fewer(o, share, bones):
    active(o); m = o.modifiers.new("d", "DECIMATE"); m.ratio = share; bpy.ops.object.modifier_apply(modifier="d")
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=bones); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

made = [thing(f"{NAME}_LOD0", version(True, True))]
second = thing(f"{NAME}_LOD1", only(version(True, False), 0)); fewer(second, .36, 4); lining = thing("lining", only(version(True, False), 1)); active(second, lining); bpy.ops.object.join(); made.append(second)
third = thing(f"{NAME}_LOD2", version(False, False)); fewer(third, .10, 2); made.append(third)
arm = skeleton(NAME, J, True)
size = Matrix.Scale(K, 4)
for o in made: o.data.transform(size)
arm.data.transform(size)
for o in made:
    active(o); bpy.ops.object.vertex_group_clean(group_select_mode="ALL", limit=.002); bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    for f in o.data.polygons: f.use_smooth = True
    o.data.update(); o.name = o.data.name = o.name; o.parent = arm; o.modifiers.new("Armature", "ARMATURE").object = arm
near = made[0]; near.shape_key_add(name="Basis"); key = near.shape_key_add(name="Snarl", from_mix=False); lifts = near.data.attributes["lift"].data
for i, v in enumerate(near.data.vertices):
    a = lifts[i].value * M["lift"] * K
    if a > 1e-6: key.data[i].co = v.co + V((a * .22 * (1 if v.co.x > 0 else -1), a * .40, a))
for o in made: o.data.attributes.remove(o.data.attributes["lift"])
bpy.data.objects.remove(body)
active(arm, *made)
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{NAME}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="OFF")
print("##", NAME, "tris", [sum(len(f.vertices) - 2 for f in c.data.polygons) for c in made])

# ---------------------------------------------------------------- textures
def pixels(name): im = bpy.data.images.load(f"{SRC}/{NAME.lower()}_{name}.jpg"); w, h = im.size; return np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4), w, h
def save(px, w, h, path, alpha):
    im = bpy.data.images.new("out", w, h, alpha=alpha); im.alpha_mode = "CHANNEL_PACKED" if alpha else "NONE"; im.pixels = px.ravel(); im.file_format = "PNG"; im.filepath_raw = path; im.save(); return im
color, w, h = pixels("basecolor"); rough, rw, rh = pixels("roughness"); print("## textures", w, h, rw, rh)
if (rw, rh) == (w, h): color[..., 3] = 1 - rough[..., 0]  # the game keeps smoothness in the colour picture
coat = save(color, w, h, f"{ART}/Textures/{NAME.lower()}.png", True); n, w, h = pixels("normal"); save(n, w, h, f"{ART}/Textures/{NAME.lower()}_n.png", False)
lining = mouths.picture(f"{ART}/Textures/beast_mouth.png", save)
# ---------------------------------------------------------------- pictures of bent joints
if OUT:
    os.makedirs(OUT, exist_ok=True)
    for m, image in ((skin, coat), (inside, bpy.data.images["out.002"])):
        m.use_nodes = True; m.use_backface_culling = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = .6; tx = m.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = image; m.node_tree.links.new(tx.outputs[0], b.inputs[0])
    sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 800, 640; wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.7, .74, .82, 1); wd.node_tree.nodes["Background"].inputs[1].default_value = .8
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (.8, 0, .9); sc.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    for c in made[1:]: c.hide_render = True
    def turned(name, deg, axis=(1, 0, 0)):
        """Turns a bone about an axis of the world, as it stands now. About x: positive brings what hangs ahead (to -y)."""
        bpy.context.view_layer.update(); p = arm.pose.bones[name]; at = p.matrix.translation.copy(); p.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg if axis != (1, 0, 0) else -deg), 4, V(axis)) @ Matrix.Translation(-at) @ p.matrix
    Z = (0, 0, 1); Y = (0, 1, 0)
    poses = {
        "0_rest": [],
        "1_folded": [("BladeFL", 10), ("ArmFL", -20), ("ForearmFL", 60), ("FootFL", -75), ("ToesFL", -20), ("ThighHL", 35), ("ShinHL", -65), ("FootHL", 45), ("ToesHL", -20)],
        "2_stretched": [("BladeFL", 14), ("ArmFL", 34), ("ForearmFL", 6), ("BladeFR", -12), ("ArmFR", -28), ("ForearmFR", -12), ("FootFR", -20), ("ThighHL", -30), ("ShinHL", 8), ("FootHL", -25), ("ToesHL", 40), ("ThighHR", 32), ("ShinHR", 4), ("FootHR", -6)],
        "3_down": [("Neck0", -30), ("Neck1", -26), ("Neck2", -18), ("Head", 22), ("Jaw", -8)],
        "4_call": [("Neck0", 18), ("Neck1", 18), ("Neck2", 14), ("Head", 12), ("Jaw", -26), ("Tongue", 6)],
        "5_aside": [("Chest", 10, Z), ("Neck0", 18, Z), ("Neck1", 18, Z), ("Neck2", 14, Z), ("Head", 8, Z), ("Tail1", 22, Y), ("Tail0", 20, Y), ("Loin", -8, Z), ("Croup", -8, Z), ("EarL", 30, Z), ("EarR", -30, (1, 0, 0.001))],
        "6_threat": [("Jaw", -14), ("EarL", -35), ("EarR", -35)],
        "7_wide": [("Jaw", -34)],
    }
    tall = J["Croup"][0].z * K; hy_, hz_ = J["Head"][0].y * K, J["Head"][0].z * K
    for n, turns in poses.items():
        if ONLY and n not in ONLY: continue
        for p in arm.pose.bones: p.matrix_basis.identity()
        for name, deg, *axis in turns: turned(name, deg, *axis)
        key.value = 1. if n in ("6_threat",) else 0.; bpy.context.view_layer.update()
        head = arm.pose.bones["Head"].matrix.translation.lerp(arm.pose.bones["Jaw"].tail, .6)
        for view, eye, at, lens in (("side", V((4.6, -.1, .9)), V((0, -.05, tall * .72)), 75), ("quarter", V((2.6, -3.2, 1.3)), V((0, -.1, tall * .72)), 68), ("head", head + V((.75, -1.0, .10)), head, 85), ("front", head + V((.05, -1.3, -.10)), head, 85), ("mouth", head + V((.50, -.55, .0)), head + V((0, -.03, -.03)), 95)):
            cam.data.lens = lens; cam.location = eye; cam.rotation_euler = (at - eye).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{OUT}/{NAME}_{n}_{view}.png"; bpy.ops.render.render(write_still=True)
