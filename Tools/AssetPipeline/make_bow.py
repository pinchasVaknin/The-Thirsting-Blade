"""The bow of the bandits' leader and what belongs to it, made with the tools of make_house.py.
Bow: a short lacquered bow (1.6 m), held below its middle as in Japan. The grip is at 0, it stands along z, shoots to -y, the string is not part of it:
     Bow.cs draws it between the tips. The shape key "Drawn" bends it; where the tips are then is written there too (tip()).
ArrowHalf: that arrow split along its length. Arrow: its point at -.45, the notch at +.45, along y. Quiver: 0 is where the belt holds it, the feathers up. RopeTurn: one turn of rope round a man who sits, and what is behind him.
Usage: blender -b --factory-startup -P make_bow.py -- <Assets/Game/Art> <folder for pictures or -> [names...]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import make_house as M
from make_house import V, Build, mesh, picture

UPPER, LOWER = .98, .62
M.TILE.update(bow_lacquer=(.3, .3), bow_rattan=(.1, .1), quiver_hide=(.5, .5))

def limb(t, drawn):
    """The middle of the wood at t: -1 the lower tip, 0 the grip, 1 the upper tip."""
    long, k = (UPPER if t > 0 else LOWER), abs(t); s = 1 if t > 0 else -1
    rest = V((0, .20 * k ** 1.5 - .055 * max(0, k - .72) / .28 * k, s * long * (k - .02 * k ** 3)))
    bent = V((0, .40 * k ** 1.55, s * long * (k - .135 * k ** 3)))
    return bent if drawn else rest

def tip(drawn): return limb(1, drawn), limb(-1, drawn)

def bow(h, drawn=False):
    n = 34 if h.near else 14; pts = [limb(-1 + 2 * i / n, drawn) for i in range(n + 1)]
    wide = [.0145 - .0075 * abs(-1 + 2 * i / n) ** 2 for i in range(n + 1)]; h.pole(pts, wide, "bow_lacquer", 10 if h.near else 6)
    # Rattan wound round it, in the old way: close at the grip, sparse towards the tips.
    for a, b in [(-.13, .13)] + [(s * k - .012, s * k + .012) for k in (.24, .36, .48, .62, .78, .93) for s in (-1, 1)]:
        m = 5 if b - a > .1 else 1; at = [a + (b - a) * i / m for i in range(m + 1)]; h.pole([limb(t, drawn) for t in at], [.0165 - .0075 * abs(t) ** 2 for t in at], "bow_grip" if m > 1 else "bow_rattan", 10 if h.near else 6)

def shaft(h, foot, head, n=6):
    """An arrow from its notch to its point."""
    a, b = V(foot), V(head); d = (b - a).normalized(); h.pole([a, b - d * .05], [.0042, .0042], "arrow_reed", n); h.pole([b - d * .055, b - d * .035, b], [.0048, .0062, .0008], "hammer_iron", n)
    side = d.orthogonal().normalized(); up = d.cross(side)
    for k in range(3):
        t = 2 * math.pi * k / 3; r = side * math.cos(t) + up * math.sin(t); out = r.cross(d)
        rows = [(a + d * .025 + r * .004, a + d * .025 + r * .017), (a + d * .14 + r * .004, a + d * .125 + r * .014)]
        for way in (1, -1): h.face([rows[0][0], rows[0][1], rows[1][1], rows[1][0]], [out * way] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "arrow_feather")

def arrow(h): shaft(h, (0, .45, 0), (0, -.45, 0), 8 if h.near else 4)

def arrow_half(h):
    """One half of an arrow that a blade has split from the point to the notch: its flat side, fresh wood, looks to -x. The other half is the same turned round."""
    n = 8; ring = [math.pi * (k / n - .5) for k in range(n + 1)]
    def part(rows, mat, inner):
        plain = len(rows) == 2
        if plain: (y0, r0), (y1, r1) = rows; rows = [(y0 + (y1 - y0) * i / 14, r0) for i in range(15)]  # so that it can bend
        at = [[V((max(0, math.cos(t)) * r, y, math.sin(t) * r)) for t in ring] for y, r in rows]
        for a, b in zip(at, at[1:]):
            for k in range(n): h.face([a[k], a[k + 1], b[k + 1], b[k]], [V((math.cos(ring[k + e]), 0, math.sin(ring[k + e]))) for e in (0, 1, 1, 0)], [(k / n, a[k].y), ((k + 1) / n, a[k].y), ((k + 1) / n, b[k].y), (k / n, b[k].y)], mat)
        cuts = 14; edge = lambda i, s: V((0, rows[0][0] + (rows[-1][0] - rows[0][0]) * i / cuts, s * rows[0][1]))
        if plain: [h.face([edge(i, -1), edge(i, 1), edge(i + 1, 1), edge(i + 1, -1)], [(-1, 0, 0)] * 4, [(0, i), (1, i), (1, i + 1), (0, i + 1)], inner) for i in range(cuts)]
        else: [h.face([a[0], a[-1], b[-1], b[0]], [(-1, 0, 0)] * 4, [(0, 0)] * 4, inner) for a, b in zip(at, at[1:])]
    part([(.45, .0048), (-.40, .0048)], "arrow_reed", "fresh_wood"); part([(-.395, .0050), (-.415, .0064), (-.45, .0007)], "hammer_iron", "plain_steel")
    for up in (1, -1):  # one feather above, the half of one below
        r = V((.35, 0, up)).normalized(); wide = .017 if up > 0 else .012; q = [V((0, .425, 0)) + r * .004, V((0, .425, 0)) + r * wide, V((0, .325, 0)) + r * wide * .82, V((0, .31, 0)) + r * .004]
        for way in (1, -1): h.face(q, [r.cross(V((0, 1, 0))) * way] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], "arrow_feather")

def quiver(h):
    """A long box of hide, narrow below, with a flap of bands; the arrows stand in it with their feathers up."""
    n = 14 if h.near else 8; prof = [(-.42, .036, .030), (-.36, .043, .034), (-.05, .050, .038), (.10, .058, .042), (.12, .061, .045)]; rows = [[V((a * math.cos(2 * math.pi * k / n), b * math.sin(2 * math.pi * k / n), z)) for k in range(n + 1)] for z, a, b in prof]
    for low, high in zip(rows, rows[1:]):
        for k in range(n): q = [low[k], low[k + 1], high[k + 1], high[k]]; h.face(q, [V((p.x, p.y, 0)) for p in q], [(p.x * 3, p.z * 3) for p in q], "quiver_hide")
    h.face(rows[0][:-1], [(0, 0, -1)] * n, [(0, 0)] * n, "quiver_hide"); inside = [V((p.x * .86, p.y * .86, .118)) for p in rows[-1][:-1]]; h.face(inside, [(0, 0, 1)] * n, [(0, 0)] * n, "burned")
    for z, r in ((.115, .0065), (-.20, .005), (-.34, .005)):
        a, b = [(x, y) for zz, x, y in prof if zz <= z + .02][-1]; h.pole([V((a * 1.03 * math.cos(2 * math.pi * k / n), b * 1.03 * math.sin(2 * math.pi * k / n), z)) for k in range(n + 1)], [r] * (n + 1), "dummy_rope", 6, False)
    for i, (x, y) in enumerate(((-.034, .008), (-.018, -.017), (-.006, .018), (.012, -.012), (.022, .015), (.037, -.004), (.002, .001))): shaft(h, (x * 1.35 + .004 * math.sin(i * 7), y * 1.3, .47 + .018 * math.sin(i * 5)), (x * .7, y * .7, -.36), 5)

def rope_turn(h):
    """Round the chest and the arms of a man who sits at 0 with his back to +y, and round what is behind him."""
    n = 40 if h.near else 18; e = lambda t: V((.255 * math.copysign(abs(math.cos(t)) ** .82, math.cos(t)), (-.165 if math.sin(t) < 0 else .30) * abs(math.sin(t)) ** .82, .006 * math.sin(3 * t)))
    h.pole([e(2 * math.pi * k / n) for k in range(n + 1)], [.0095] * (n + 1), "dummy_rope", 7 if h.near else 5, False)

def rope_knot(h):
    """The knot before his chest, with two ends that hang down."""
    for a, b, r in (((-.030, 0, .014), (.030, -.008, -.012), .012), ((-.028, -.006, -.014), (.028, 0, .016), .012), ((0, -.016, -.022), (.003, -.014, .024), .011)): h.pole([a, V(a).lerp(V(b), .5) + V((0, -.010, 0)), b], [r, r * 1.15, r], "dummy_rope", 8)
    for s, long in ((-1, .20), (1, .15)): h.pole([(s * .01, -.012, -.01), (s * .035, -.022, -.05), (s * .040, -.012, -long * .7), (s * .046, -.010, -long)], [.0085, .0085, .008, .0095], "dummy_rope", 7)

def arrow_bundle(h):
    """Twelve arrows tied together, as they lie in the chest of the camp: y along them, heads and feathers by turns."""
    for i in range(12):
        x, z, s = -.055 + (i % 5) * .026 + (.013 if i // 5 % 2 else 0), .012 + (i // 5) * .021, -1 if i % 3 == 1 else 1; slip = h.rng.uniform(-.02, .02)
        shaft(h, (x + h.rng.uniform(-.006, .006), s * .44 + slip, z), (x, -s * .44 + slip, z), 5)
    for y in (-.17, .19): h.pole([(-.075, y, .012), (-.05, y, .066), (.05, y, .068), (.078, y, .012), (0, y, -.004), (-.075, y, .012)], [.006] * 6, "rope", 5, False)

THINGS = {"ArrowBundle": (arrow_bundle, (-.6, -.7, .5), 0), "Bow": (bow, (-1.6, -1.6, .3), .2), "Arrow": (arrow, (-.5, -.6, .3), 0), "ArrowHalf": (arrow_half, (-.5, -.6, .3), 0), "Quiver": (quiver, (-.6, -.9, .4), .05), "RopeTurn": (rope_turn, (-.5, -.7, .5), 0), "RopeKnot": (rope_knot, (-.15, -.35, .1), -.05)}

def write(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); h = Build(0); THINGS[name][0](h); o = mesh(f"{name}_LOD0", h)
    if name == "Bow":
        other = Build(0); bow(other, True); o.shape_key_add(name="Rest"); key = o.shape_key_add(name="Drawn"); at = [p for face in other.faces for p in face[0]]
        # A face turned round for the one shape is turned round for the other alike: the corners are paired by their place along the wood.
        for face, bent in zip(h.faces, other.faces): assert len(face[0]) == len(bent[0])
        assert len(at) == len(key.data)
        for i, p in enumerate(at): key.data[i].co = p
        print("## tips at rest", *[tuple(round(x, 4) for x in t) for t in tip(False)], "drawn", *[tuple(round(x, 4) for x in t) for t in tip(True)])
    o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{M.ARGS[0]}/Models/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False, colors_type="SRGB", use_mesh_modifiers=False)
    print("##", name, "tris", sum(len(p.vertices) - 2 for p in o.data.polygons), flush=True)
    if M.ARGS[1] != "-": picture(f"{M.ARGS[1]}/v_{name}.png", THINGS[name][1], (0, 0, THINGS[name][2]))
    if M.ARGS[1] != "-" and name == "Bow": key.value = 1; picture(f"{M.ARGS[1]}/v_BowDrawn.png", THINGS[name][1], (0, 0, THINGS[name][2]))

if __name__ == "__main__":
    for name in M.ARGS[2:] or THINGS: write(name)
