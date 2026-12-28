"""Grows trees at their real size: trunk, limbs, and flat sprays of foliage (make_tree_textures.py). Each has three versions: near, middle, far.
Usage: blender -b --factory-startup -P make_trees.py -- <Assets/Game/Art> [picture.png] [names...]"""
import bpy, sys, os, math, random
from mathutils import Vector, Quaternion

ARGS = sys.argv[sys.argv.index("--") + 1:]; ART = ARGS[0]; UP = Vector((0, 0, 1))
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))

class Tree:
    """Limbs are lines with a thickness; sprays are places with a direction. Both become a mesh once for every version."""
    def __init__(self, name, bark, leaves, seed): self.name, self.bark, self.leaves, self.rng, self.limbs, self.sprays = name, bark, leaves, random.Random(seed), [], []

    def limb(self, start, way, length, thick, thin, steps, bend, wander=.12, level=0):
        """Grows from start; bend is the direction it turns to on its way. Returns its points."""
        p, d = Vector(start), Vector(way).normalized(); pts = [p.copy()]
        for i in range(steps):
            d = (d + Vector(bend) / steps + Vector([self.rng.gauss(0, wander) for _ in range(3)])).normalized(); p = p + d * length / steps; pts.append(p.copy())
        self.limbs.append((pts, [thick + (thin - thick) * (i / steps) ** .8 for i in range(steps + 1)], level)); return pts

    def spray(self, at, way, size, dark): self.sprays.append((Vector(at), Vector(way).normalized(), size, self.rng.uniform(-1, 1), self.rng.randrange(4), dark))

    def mesh(self, version, sides, deepest, keep, grow, heart):
        """keep: the share of sprays that stay; the rest are made up for by the size of these (grow)."""
        vs, fs, uvs, slots, normals, shades = [], [], [], [], [], []
        for pts, radii, level in self.limbs:
            if level > deepest: continue
            n = sides[level]; first = len(vs); length = 0; a = (pts[1] - pts[0]).orthogonal().normalized(); step = 1 if version == 0 else 2
            use = list(range(0, len(pts) - 1, step)) + [len(pts) - 1]
            for k, i in enumerate(use):
                d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = (a - d * a.dot(d)).normalized(); b = d.cross(a)
                if k: length += (pts[i] - pts[use[k - 1]]).length
                for s in range(n + 1):
                    t = 2 * math.pi * s / n; out = a * math.cos(t) + b * math.sin(t); r = radii[i]
                    if level == 0 and pts[i].z < .9: r *= 1 + (1 - smooth(-.1, .9, pts[i].z)) * (.45 + .35 * math.sin(t * 5 + 1) if version == 0 else .5)  # roots
                    vs.append(pts[i] + out * r); normals.append(out); shades.append(.75); uvs.append((round(max(1, radii[0] * 7)) * s / n, length * .8))
            for k in range(len(use) - 1):
                for s in range(n): i = first + k * (n + 1) + s; fs.append((i, i + 1, i + n + 2, i + n + 1)); slots.append(0)
        for k, (at, way, size, roll, pick, dark) in enumerate(self.sprays):
            if (k * 0.6180339) % 1 >= keep: continue
            size *= grow; side = way.cross(UP); side = (side if side.length > .05 else Vector((1, 0, 0))).normalized(); side = Quaternion(way, roll) @ side; face = side.cross(way); half = size * .33; first = len(vs)
            u0, v0 = (pick % 2) * .5, .5 - (pick // 2) * .5
            rows = (0, 1)  # folded along the middle and hanging a little at the tip
            for t in rows:
                for x in (-1, 0, 1):
                    p = at + way * size * (t - .12) + side * half * x - face * abs(x) * size * .10 - UP * size * .10 * t * t; vs.append(p); uvs.append((u0 + .25 + x * .165, v0 + .01 + t * .47))
                    out = (p - heart); out.z = out.z * 1.3 + .4; normals.append((out.normalized() * .8 + face * (.35 if face.z > 0 else -.35)).normalized()); shades.append(dark)
            for r in range(len(rows) - 1):
                for x in range(2): i = first + r * 3 + x; fs.append((i, i + 1, i + 4, i + 3)); slots.append(1)
        me = bpy.data.meshes.new(f"{self.name}_LOD{version}"); me.from_pydata(vs, [], fs)
        for m in (self.bark, self.leaves): me.materials.append(material(m))
        me.polygons.foreach_set("material_index", slots); me.polygons.foreach_set("use_smooth", [True] * len(fs)); layer = me.uv_layers.new(name="UVMap")
        for l in me.loops: layer.data[l.index].uv = uvs[l.vertex_index]
        paint = me.color_attributes.new("Shade", "BYTE_COLOR", "CORNER")
        for l in me.loops: s = shades[l.vertex_index]; paint.data[l.index].color_srgb = (s, s, s, 1)
        me.normals_split_custom_set_from_vertices(normals); o = bpy.data.objects.new(me.name, me); bpy.context.collection.objects.link(o); return o

    def export(self, versions, heart):
        made = [self.mesh(i, *v, heart) for i, v in enumerate(versions)]
        for o in bpy.data.objects: o.select_set(o in made)
        bpy.context.view_layer.objects.active = made[0]
        bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{self.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False, colors_type="SRGB")
        print("##", self.name, "tris", [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made], "sprays", len(self.sprays), "high", round(max(v.co.z for v in made[0].data.vertices), 1), flush=True); return made

def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{ART}/Textures/{name}.png"); b = m.node_tree.nodes["Principled BSDF"]
    m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .9
    if name.startswith("spray"): m.node_tree.links.new(t.outputs[1], b.inputs["Alpha"])
    return m

def pine(name, seed, high, way, upright, wander, lowest, reach, n):
    """A Japanese black pine: a trunk that has given way to the wind, long level limbs, and foliage lying on them in flat clouds with air between."""
    t = Tree(name, "bark_pine", "spray_pine", seed); r = t.rng; trunk = t.limb((0, 0, -.25), way, high, .025 * high, .045, 16, (0, 0, upright), wander)
    def cloud(at, wide):
        n = max(8, int(27 * wide)); turn = r.uniform(0, 6.28)
        for k in range(n):
            a = turn + k * 2.39996; far = math.sqrt((k + .3) / n); rise = .95 - .85 * far + r.uniform(-.1, .15); out = Vector((math.cos(a), math.sin(a), rise))
            p = at + Vector((math.cos(a), math.sin(a), 0)) * wide * far * .55 + UP * (.18 * (1 - far) + r.uniform(-.05, .05)); t.spray(p, out, r.uniform(.66, .92), .68 + .32 * min(1, .35 + rise))
    for i in range(n):
        s = i / (n - 1); k = (lowest + (.95 - lowest) * s) * 16; j = int(k); start = trunk[j].lerp(trunk[min(16, j + 1)], k - j); a = i * 2.39996 + r.uniform(-.35, .35); long = (reach * (1 - s) ** .75 + .75) * r.uniform(.8, 1.12)
        b = t.limb(start, (math.cos(a), math.sin(a), .30 + .5 * s), long, .085 * (1 - .6 * s), .02, 7, (0, 0, -.35), .11, 1); cloud(b[-1], 1.0 - .2 * s)
        for q, side in ((3, 1), (4, -1), (6, 1)):
            if long < 1.5 and q == 3: continue
            d = (b[q] - b[q - 1]).normalized(); w = Quaternion(UP, side * r.uniform(.7, 1.1)) @ d; w.z += .15; c = t.limb(b[q], w, long * r.uniform(.24, .36), .030, .012, 3, (0, 0, .1), .1, 2); cloud(c[-1], r.uniform(.62, .85) * (1 - .25 * s))
    cloud(trunk[-1], .8)
    return t.export([((9, 6, 4), 2, 1, 1), ((6, 4, 3), 1, .42, 1.42), ((5, 3, 3), 1, .17, 2.05)], Vector((trunk[9].x, trunk[9].y, high * .52)))

def maple(name, seed, fork, limbs, spread, tall):
    """A Japanese maple: forks low, limbs rise and spread wide, leaves lie in level layers up to the outside of a round crown."""
    t = Tree(name, "bark_maple", "spray_maple", seed); r = t.rng; trunk = t.limb((0, 0, -.2), (.06, -.05, 1), fork, .19, .09, 6, (0, 0, .1), .06)
    def layer(at, d, wide):
        n = max(5, int(12 * wide)); flat = Vector((d.x, d.y, 0)).normalized()
        for k in range(n):
            a = r.uniform(-1.9, 1.9); w = Quaternion(UP, a) @ flat; p = at + w * wide * r.uniform(0, .55) + UP * r.uniform(-.12, .16); w.z = r.uniform(-.25, .38); inside = min(1, (Vector((p.x, p.y, (p.z - 3.5) * 1.05)).length) / 3.1)
            t.spray(p, w, r.uniform(.72, .98), .6 + .4 * inside * inside)
    for i in range(limbs):
        a = i * 2 * math.pi / limbs + r.uniform(-.25, .25); lean = r.uniform(.45, .8) * spread if i else .12
        big = t.limb(trunk[-2] - UP * .04 * i,  # begins inside the trunk
                     (math.cos(a) * lean, math.sin(a) * lean, 1), r.uniform(3.7, 4.3) * tall if i else 4.6 * tall, .125, .03, 8, (math.cos(a) * .3, math.sin(a) * .3, .15), .09, 0 if i < 2 else 1)
        for q in (2, 3, 4, 5, 6, 7, 8):
            for side in ((-1, 1) if q > 3 else (r.choice((-1, 1)),)):
                d = (big[q] - big[q - 1]).normalized(); w = Quaternion(UP, side * r.uniform(.6, 1.25)) @ Vector((d.x, d.y, 0)).normalized(); w.z = .30 if q < 8 else .6
                c = t.limb(big[q], w, r.uniform(1.0, 1.6) * (1.12 - .06 * q), .032, .010, 4, (0, 0, -.35), .1, 2); dd = (c[-1] - c[-2]).normalized(); layer(c[-1], dd, .8); layer(c[2], dd, .5)
        layer(big[-1], big[-1] - big[-2] + Vector((math.cos(a), math.sin(a), 0)) * .1, .7)
    return t.export([((9, 6, 4), 2, 1, 1), ((6, 4, 3), 1, .42, 1.42), ((5, 3, 3), 1, .17, 2.05)], Vector((0, 0, fork + 1.6 * tall)))

def cedar(name, seed, high, thick, lowest, reach, n):
    """A Japanese cedar in a wood: a mast without limbs far up, then a narrow crown. The limbs sink a little and turn up at their ends, the foliage hangs on them in tufts."""
    t = Tree(name, "bark_cedar", "spray_cedar", seed); r = t.rng; trunk = t.limb((0, 0, -.35), (r.uniform(-.012, .012), r.uniform(-.012, .012), 1), high, thick, .05, 16, (0, 0, .4), .006)
    for i in range(5):  # dead stumps of limbs below the crown
        k = 16 * r.uniform(.2, lowest); j = int(k); a = r.uniform(0, 6.28); t.limb(trunk[j].lerp(trunk[j + 1], k - j), (math.cos(a), math.sin(a), .05), thick + r.uniform(.3, .9), .035, .012, 2, (0, 0, -.1), .1, 2)
    for i in range(n):
        s = i / (n - 1); k = (lowest + (.97 - lowest) * s) * 16; j = int(k); start = trunk[j].lerp(trunk[min(16, j + 1)], k - j); a = i * 2.39996 + r.uniform(-.4, .4); long = (reach * (1 - s) ** .7 * min(1, .62 + s * 3) + .55) * r.uniform(.78, 1.15)
        b = t.limb(start, (math.cos(a), math.sin(a), -.06 + .45 * s), long, .055 * (1 - .5 * s), .014, 5, (0, 0, .35), .07, 1)
        for q in range(1, 6):
            d = (b[q] - b[q - 1]).normalized(); out = q / 5
            for side in (-1, 1):
                w = Quaternion(UP, side * r.uniform(.35, 1.05)) @ d; w.z += r.uniform(-.75, .15) if side > 0 else r.uniform(-.1, .65); t.spray(b[q] + UP * r.uniform(-.12, .10), w, r.uniform(1.35, 1.85) * (1 - .25 * s), .42 + .58 * out)
            if q > 1: t.spray(b[q], (d.x * .5 + r.uniform(-.5, .5), d.y * .5 + r.uniform(-.5, .5), -.8), r.uniform(1.0, 1.4) * (1 - .3 * s), .30 + .55 * out)  # hangs
        t.spray(b[-1], b[-1] - b[-2], 1.4 * (1 - .2 * s), 1)
    for i in range(7): a = i * 2.4; t.spray(trunk[-1] - UP * .16 * i, (math.cos(a) * .5, math.sin(a) * .5, .9), 1.2, 1)
    return t.export([((10, 5, 4), 2, 1, 1), ((7, 3, 3), 1, .46, 1.38), ((5, 3, 3), 0, .20, 2.15)], Vector((0, 0, high * .62)))

def fern(name, seed, count, long):
    """A shuttlecock of fronds that rise, arch over and hang at their tips. No bark: the same two materials as a tree, one of them unused, would cost a call."""
    rng = random.Random(seed); made = []; fronds = [(i * 2.39996 + rng.uniform(-.3, .3), long * rng.uniform(.72, 1.08), rng.uniform(.95, 1.30), rng.randrange(4)) for i in range(count)]
    for version, (keep, steps, wide) in enumerate(((count, 5, 1), (count * 6 // 10, 2, 1.35))):
        vs, fs, uvs, normals, shades = [], [], [], [], []
        for a, size, rise, pick in fronds[:keep]:
            out = Vector((math.cos(a), math.sin(a), 0)); side = Vector((-out.y, out.x, 0)); u0, v0 = (pick % 2) * .5, .5 - (pick // 2) * .5; first = len(vs)
            line = [Vector((0, 0, -.03)) + out * .04]; fine = 20
            for k in range(fine): e = rise - 1.75 * (k / fine) ** 1.25; line.append(line[-1] + (out * math.cos(e) + UP * math.sin(e)) * size / fine)
            for k in range(steps + 1):
                t = k / steps; j = round(t * fine); p = line[j]; d = (line[min(fine, j + 1)] - line[max(0, j - 1)]).normalized(); up = side.cross(d) * -1
                if up.z < 0: up = -up
                for x in (-1, 0, 1): vs.append(p + side * x * size * .25 * wide + up * abs(x) * size * .045); uvs.append((u0 + .25 + x * .245, v0 + .004 + t * .485)); normals.append((up + UP * .6 + out * .2).normalized()); shades.append(.42 + .58 * min(1, t * 1.7))
            for k in range(steps):
                for x in range(2): i = first + k * 3 + x; fs.append((i, i + 1, i + 4, i + 3))
        me = bpy.data.meshes.new(f"{name}_LOD{version}"); me.from_pydata(vs, [], fs); me.materials.append(material("spray_fern")); me.polygons.foreach_set("use_smooth", [True] * len(fs)); layer = me.uv_layers.new(name="UVMap"); paint = me.color_attributes.new("Shade", "BYTE_COLOR", "CORNER")
        for l in me.loops: layer.data[l.index].uv = uvs[l.vertex_index]; s = shades[l.vertex_index]; paint.data[l.index].color_srgb = (s, s, s, 1)
        me.normals_split_custom_set_from_vertices(normals); o = bpy.data.objects.new(me.name, me); bpy.context.collection.objects.link(o); made.append(o)
    for o in bpy.data.objects: o.select_set(o in made)
    bpy.context.view_layer.objects.active = made[0]
    bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False, colors_type="SRGB"); return made

bpy.ops.wm.read_factory_settings(use_empty=True); ALL = {
    "WoodFern0": lambda: fern("WoodFern0", 3, 13, .95),
    "WoodFern1": lambda: fern("WoodFern1", 9, 9, .70),
    "BlackPine0": lambda: pine("BlackPine0", 12, 10.0, (.10, .03, 1), .25, .075, .27, 3.1, 17),   # bent by the wind
    "BlackPine1": lambda: pine("BlackPine1", 31, 11.8, (.02, -.04, 1), .5, .045, .40, 2.9, 17),   # tall, bare below
    "BlackPine2": lambda: pine("BlackPine2", 44, 8.2, (-.12, .04, 1), .6, .07, .24, 3.5, 15),     # low and wide, only slightly bent: the user found a leaning one too crooked
    "RedMaple0": lambda: maple("RedMaple0", 5, 2.0, 5, 1.0, 1.0),
    "RedMaple1": lambda: maple("RedMaple1", 17, 1.5, 6, 1.3, .86),                               # low and spreading
    "RedMaple2": lambda: maple("RedMaple2", 23, 2.4, 4, .8, 1.15),                               # slender
    "Cedar0": lambda: cedar("Cedar0", 7, 25.0, .42, .40, 2.8, 54),
    "Cedar1": lambda: cedar("Cedar1", 19, 20.5, .33, .34, 2.5, 50),
    "Cedar2": lambda: cedar("Cedar2", 28, 29.0, .62, .36, 3.5, 60)}                               # old, as they stand beside a road
made = [ALL[name]() for name in ARGS[2:] or ALL]
if len(ARGS) > 1:  # a quick picture of all versions, to judge the shape before it goes to the game
    x = 0
    for tree in made:
        for o in tree: o.location.x = x; x += 7.5
    world = bpy.data.worlds.new("w"); bpy.context.scene.world = world; world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (.55, .65, .8, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3.5; sun.rotation_euler = (.8, .2, .6); bpy.context.collection.objects.link(sun)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.type = "ORTHO"; cam.data.ortho_scale = max(x + .5, 60 if "Cedar0" in ARGS else 0); cam.location = (x / 2 - 3.7, -40, 13 if "Cedar0" in ARGS else 5.6); cam.rotation_euler = (math.radians(88), 0, 0); bpy.context.collection.objects.link(cam)
    s = bpy.context.scene; s.camera = cam; s.render.engine = "CYCLES"; s.cycles.samples = 12; s.cycles.transparent_max_bounces = 24; s.render.resolution_x, s.render.resolution_y = 2200, 1100 if "Cedar0" in ARGS else 600; s.view_settings.view_transform = "Standard"; s.render.filepath = ARGS[1]; bpy.ops.render.render(write_still=True)
