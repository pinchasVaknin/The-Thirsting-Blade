"""What every character's skeleton gets beyond the Mixamo bones: a back that bends along its whole length,
and helper bones that spread the turning of an arm or a thigh along the limb, as flesh does. The game (TwistBones) turns the helpers."""
import math
import bpy
from mathutils import Vector

PRE = "mixamorig:"
# Where the back bends, from the hips (0) to the base of the neck (1): the small of the back, under the ribs, between the shoulder blades.
BACK = {"Spine": .155, "Spine1": .40, "Spine2": .645}
CURVE = .016  # the upper back is rounded, metres

# Bone, and the joint at its far end. The near end of the flesh does not turn at all, the far end turns fully.
LIMBS = [(side + bone, side + end) for side in ("Left", "Right") for bone, end in (("Arm", "ForeArm"), ("ForeArm", "Hand"), ("UpLeg", "Leg"))]
HELPERS = 3
def helper(limb, i): return f"Twist_{limb}_{i}"  # i = 0 does not turn; the limb's own bone is the last step

def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def back_weights(arm):
    """weights(z) -> {bone: weight} for flesh of the trunk; each joint bends the flesh evenly to both sides of it."""
    z = [arm.data.bones[PRE + b].head_local.z for b in BACK]; reach = (z[1] - z[0]) * .55
    def weights(h):
        t = [smooth(a - reach, a + reach, h) for a in z]
        out = {"Hips": 1 - t[0], "Spine": t[0] - t[1], "Spine1": t[1] - t[2], "Spine2": t[2]}
        return {b: max(0, w) for b, w in out.items()}
    return weights

def spread_back(arm):
    """Moves the joints of the back to where a back bends. The flesh stays; give it its weights with weigh_back."""
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    edit = arm.data.edit_bones; hips, neck = edit[PRE + "Hips"].head.copy(), edit[PRE + "Neck"].head.copy(); low = edit[PRE + "Spine"].head.y
    for b in edit: b.use_connect = False
    for name, f in BACK.items():
        b = edit[PRE + name]; up = (f - BACK["Spine"]) / (1 - BACK["Spine"]); length = b.length
        b.head = Vector((hips.x, low + (neck.y - low) * up + CURVE * math.sin(math.pi * up), hips.z + (neck.z - hips.z) * f)); b.tail = b.head + Vector((0, 0, length))
    bpy.ops.object.mode_set(mode="OBJECT")

def weigh_back(o, arm):
    """Shares what the trunk bones held of each vertex anew by height; arms, legs and neck keep their part."""
    weights = back_weights(arm); names = {g.index: g.name for g in o.vertex_groups}; trunk = {PRE + b for b in ("Hips", *BACK)}
    for b in trunk:
        if b not in o.vertex_groups: o.vertex_groups.new(name=b)
    for v in o.data.vertices:
        held = sum(g.weight for g in v.groups if names.get(g.group) in trunk)
        if held < .001: continue
        for b, w in weights(v.co.z).items():
            if w > .001: o.vertex_groups[PRE + b].add([v.index], w * held, "REPLACE")
            else: o.vertex_groups[PRE + b].remove([v.index])

def half(side): return f"Half_{side}Arm"

def add_half(arm, meshes):
    """A helper in each shoulder that goes half the way with the arm (TwistBones). The flesh between trunk and arm follows it, so the shoulder stays round and the armpit
    does not fold up: between a bone that stands still and one that is turned by a right angle, flesh would shrink to nothing."""
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    edit = arm.data.edit_bones
    for side in ("Left", "Right"):
        a = edit[f"{PRE}{side}Arm"]; b = edit.new(half(side)); b.head = a.head; b.tail = a.head + (a.tail - a.head).normalized() * .05; b.roll = a.roll; b.parent = edit[f"{PRE}{side}Shoulder"]
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in meshes:
        names = {g.index: g.name for g in o.vertex_groups}
        for side in ("Left", "Right"):
            limb = {f"{PRE}{side}Arm"} | {helper(side + "Arm", i) for i in range(HELPERS)}; trunk = {PRE + b for b in ("Hips", *BACK, "Neck", side + "Shoulder")}; g = o.vertex_groups.get(half(side)) or o.vertex_groups.new(name=half(side))
            for v in o.data.vertices:
                held = [(e.group, e.weight, names.get(e.group)) for e in v.groups]
                a, b = (sum(w for _, w, n in held if n in part) for part in (limb, trunk)); both = min(a, b)
                if both < .001: continue
                for i, w, n in held:
                    if n in limb: o.vertex_groups[i].add([v.index], w * (1 - both / a), "REPLACE")
                    elif n in trunk: o.vertex_groups[i].add([v.index], w * (1 - both / b), "REPLACE")
                g.add([v.index], both * 2, "REPLACE")

def add_twist(arm, meshes):
    """Adds the helpers and gives them the flesh of their limb."""
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    edit = arm.data.edit_bones
    for limb, end in LIMBS:
        a = edit[PRE + limb]; way = edit[PRE + end].head - a.head
        for i in range(HELPERS):
            b = edit.new(helper(limb, i)); b.head = a.head + way * (i / HELPERS); b.tail = b.head + (a.tail - a.head).normalized() * .05; b.roll = a.roll; b.parent = a
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in meshes:
        for limb, end in LIMBS:
            g = o.vertex_groups.get(PRE + limb)
            if not g: continue
            start = arm.data.bones[PRE + limb].head_local; way = arm.data.bones[PRE + end].head_local - start
            steps = [o.vertex_groups.new(name=helper(limb, i)) for i in range(HELPERS)] + [g]
            for v in o.data.vertices:
                w = next((e.weight for e in v.groups if e.group == g.index), 0)
                if w <= 0: continue
                t = (v.co - start).dot(way) / way.length_squared; at = min(1, max(0, (t - .06) / .86)) * HELPERS; i = min(HELPERS - 1, int(at))
                g.remove([v.index])
                for step, part in ((i, 1 - (at - i)), (i + 1, at - i)):
                    if part * w > .001: steps[step].add([v.index], part * w, "REPLACE")
