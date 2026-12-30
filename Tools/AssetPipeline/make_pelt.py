"""The pelt of the bear, laid flat for the straw mat, from the user's model (ArtSource/Gear/BearPelt, never edited).
The model is a stuffed body whose head hangs under it. Only its fur side is kept: it is laid flat, gets a clean rim at the neck, and a bare hide of its own underneath, so the head goes with everything that was behind.
BearPelt.fbx     x across, y along the back with the neck at +y, the hide on z = 0, 1.5 m long; materials bear_fur and bear_hide
bear_fur.png     the fur as it is seen from above, taken from the user's picture, so it has no seams; bear_hide.png  scraped skin, yellowish, darker towards the rim; each with its _n
Usage: blender -b --factory-startup -P make_pelt.py -- <Assets/Game/Art> <folder for pictures or ->"""
import math, os, sys
import bmesh, bpy, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

ART, PICS = sys.argv[sys.argv.index("--") + 1:][:2]; ROOT = os.path.abspath(f"{os.path.dirname(os.path.abspath(__file__))}/../.."); SRC = f"{ROOT}/ArtSource/Gear/BearPelt"
LONG = 1.5; NECK = .150  # half as wide is the neck, in the measure of the model
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(); bpy.ops.import_scene.fbx(filepath=f"{SRC}/BearPelt.fbx")
raw = next(o for o in bpy.context.scene.objects if o.type == "MESH"); bm = bmesh.new(); bm.from_mesh(raw.data); bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.normal_update()
# ------------------------------------------------ the fur side: what is seen from before it
n = sum((f.normal * f.calc_area() for f in bm.faces if f.normal.y < -.2), V()).normalized(); u = V((1, 0, 0)); u = (u - n * u.dot(n)).normalized(); v = n.cross(u); v = v if v.z > 0 else -v; tree = BVHTree.FromBMesh(bm);
# The fur seen from above: a picture of it, before anything is cut.
F, WIDE = 1536, 1.12; im = bpy.data.images.load(f"{SRC}/bearpelt_basecolor.jpg"); iw, ih = im.size; colours = np.array(im.pixels[:], np.float32).reshape(ih, iw, 4)[..., :3]; bm.faces.ensure_lookup_table(); lay = bm.loops.layers.uv.active
tris = [(V(a.vert.co), b.vert.co - a.vert.co, c.vert.co - a.vert.co, a[lay].uv.copy(), b[lay].uv - a[lay].uv, c[lay].uv - a[lay].uv) for a, b, c in (f.loops for f in bm.faces)]; bed = sum(w.co.dot(v) for w in bm.verts) / len(bm.verts)
fur_, hits = np.zeros((F, F, 3), np.float32), np.zeros((F, F), np.float32)
for j in range(F):
    row = v * (bed + ((j + .5) / F - .5) * WIDE) + n * 2 - u * (WIDE / 2)
    for i in range(F):
        hit = tree.ray_cast(row + u * ((i + .5) / F * WIDE), -n)
        if hit[0] is None: continue
        o, e, g, t, te, tg = tris[hit[2]]; d = hit[0] - o; ee, gg, eg, de, dg = e.dot(e), g.dot(g), e.dot(g), d.dot(e), d.dot(g); q = ee * gg - eg * eg
        if q < 1e-14: continue
        t = t + te * ((de * gg - dg * eg) / q) + tg * ((dg * ee - de * eg) / q); x, y = t.x * iw - .5, t.y * ih - .5; x0, y0 = int(x // 1), int(y // 1); fx, fy = x - x0, y - y0
        a, b = colours[y0 % ih], colours[(y0 + 1) % ih]; fur_[j, i] = (a[x0 % iw] * (1 - fx) + a[(x0 + 1) % iw] * fx) * (1 - fy) + (b[x0 % iw] * (1 - fx) + b[(x0 + 1) % iw] * fx) * fy; hits[j, i] = 1
for step in (1,) * 6 + (2, 4, 8, 16, 32, 64):  # and it goes on beyond the rim
    c, w = np.zeros_like(fur_), np.zeros_like(hits)
    for dy, dx in ((0, step), (0, -step), (step, 0), (-step, 0)): c += np.roll(fur_ * hits[..., None], (dy, dx), (0, 1)); w += np.roll(hits, (dy, dx), (0, 1))
    new = (hits == 0) & (w > 0); fur_[new] = c[new] / w[new][:, None]; hits[new] = 1
def seen(f):
    c = f.calc_center_median(); hit = tree.ray_cast(c + n * 2, -n); return f.normal.dot(n) > .03 and (hit[0] - c).length < .012
bmesh.ops.delete(bm, geom=[f for f in bm.faces if not seen(f)], context="FACES")
def grown(start):
    out, todo = {start}, [start]
    while todo:
        for e in todo.pop().edges:
            for g in e.link_faces:
                if g not in out: out.add(g); todo.append(g)
    return out
rest, pieces = set(bm.faces), []
while rest: pieces.append(grown(next(iter(rest)))); rest -= pieces[-1]
keep = max(pieces, key=len); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in keep], context="FACES")
for _ in range(9):  # single teeth at the rim, holes, and places where two rims touch
    teeth = [f for f in bm.faces if sum(e.is_boundary for e in f.edges) >= 2]; bmesh.ops.delete(bm, geom=teeth, context="FACES")
    knots = [w for w in bm.verts if sum(e.is_boundary for e in w.link_edges) > 2]; bmesh.ops.delete(bm, geom=knots, context="VERTS")
    if not teeth and not knots: break
def rims():
    left, out = {e for e in bm.edges if e.is_boundary}, []
    while left:
        e = left.pop(); loop = [e.verts[0], e.verts[1]]
        while True:
            e = next((e for e in loop[-1].link_edges if e in left), None)
            if e is None: break
            left.discard(e); w = e.other_vert(loop[-1])
            if w is loop[0]: break
            loop.append(w)
        out.append(loop)
    return sorted(out, key=len, reverse=True)
holes = rims()[1:]; print("## holes", [len(h) for h in holes])
for h in holes:  # what lay behind a tuft
    es = [e for k, w in enumerate(h) for e in w.link_edges if e.is_boundary and e.other_vert(w) is h[(k + 1) % len(h)]]
    for f in bmesh.ops.triangle_fill(bm, edges=list(dict.fromkeys(es)), use_beauty=True)["geom"]:
        if isinstance(f, bmesh.types.BMFace) and f.normal.dot(n) < 0: f.normal_flip()
print("## rims left", len(rims()))
bm.verts.index_update(); rim = rims()[0]; print("## fur side", len(bm.faces), "rim", len(rim))
at = np.array([(w.co.dot(u), w.co.dot(v), w.co.dot(n)) for w in bm.verts]); seen_at = np.stack([at[:, 0] / WIDE + .5, (at[:, 1] - bed) / WIDE + .5], 1); at[:, 0] -= (at[:, 0].min() + at[:, 0].max()) / 2; R = [w.index for w in rim]
near = [[e.other_vert(w).index for e in w.link_edges] for w in bm.verts]; edge = np.zeros(len(at), bool); edge[R] = True
# ------------------------------------------------ the neck: one soft bow, a little uneven, as a knife leaves it
top = at[np.abs(at[:, 0]) < NECK * .8][:, 1].max(); bow = lambda x: top - .040 + .022 * (np.abs(x) / NECK) ** 2 + .004 * np.sin(x * 47 + 1) + .003 * np.sin(x * 101)
side = np.clip(1 - smooth(NECK * .95, NECK * 1.35, np.abs(at[:, 0])), 0, 1); low = top - .17
for i in range(len(at)):  # all of the last 17 cm is drawn in or out until its rim lies on the bow
    if side[i] > 0 and at[i, 1] > low:
        x = at[i, 0]; own = [at[k, 1] for k in R if abs(at[k, 0] - x) < .022 and at[k, 1] > low]
        if own: ends = at[i, 1] if edge[i] else max(own); at[i, 1] += side[i] * (bow(x) - ends) * np.clip((at[i, 1] - low) / max(ends - low, .02), 0, 1)
for _ in range(2):  # the rest of the rim: tufts stay, spikes go
    old = at.copy()
    for a, b, c in zip(R, R[1:] + R[:1], R[2:] + R[:2]): at[b, :2] = old[b, :2] * .6 + (old[a, :2] + old[c, :2]) * .2
# One knot after the other along one line: none may step back behind the one before it.
cut = [b for b in R if abs(at[b, 0]) < NECK * 1.55 and at[b, 1] > low]; first = next(q for q, b in enumerate(R) if b in cut and R[q - 1] not in cut); cut = [b for b in R[first:] + R[:first] if b in cut]
xs = np.linspace(at[cut[0], 0], at[cut[-1], 0], len(cut)); line_ = np.polyval(np.polyfit(at[cut, 0], at[cut, 1], 4), xs); ends = np.minimum(np.arange(len(cut)), np.arange(len(cut))[::-1]); blend = smooth(0, 4, ends + .5)
at[cut, 0] = xs; at[cut, 1] = at[cut, 1] * (1 - blend) + (line_ + .0025 * np.sin(xs * 61) + .0015 * np.sin(xs * 143)) * blend; print("## neck", len(cut), "knots")
# Nothing may lie over another part once it is flat.
for round_ in range(200):
    turned = [f for f in bm.faces if (lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]))(*(at[w.index] for w in f.verts)) * SIGN < 2e-7] if "SIGN" in globals() else None
    if turned is None: SIGN = np.sign(sum((lambda a, b, c: (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]))(*(at[w.index] for w in f.verts)) for f in bm.faces)); continue
    if not turned: break
    for i in {q for f in turned for w in f.verts for q in ([w.index] + (near[w.index] if round_ > 40 else []))} - set(R): at[i, :2] = at[i, :2] * .5 + at[near[i], :2].mean(0) * .5
print("## still turned over", len(turned))
# ------------------------------------------------ laid flat: of the stuffed body only the lie of the fur is left
k = LONG / (at[:, 1].max() - at[:, 1].min()); at *= k; at[:, 1] -= (at[:, 1].min() + at[:, 1].max()) / 2
line = at[R, :2]; ab = np.roll(line, -1, 0) - line
def inside(p): d = p - line; t = np.clip((d * ab).sum(1) / ((ab * ab).sum(1) + 1e-12), 0, 1)[:, None]; return np.sqrt(((d - ab * t) ** 2).sum(1).min())
deep = np.array([inside(p) for p in at[:, :2]]); even = at[:, 2].copy()
for _ in range(14): even = np.array([even[i] * .4 + even[near[i]].mean() * .6 for i in range(len(at))])
tufts = np.clip((at[:, 2] - even) * .8, -.010, .012); X, Y = at[:, 0], at[:, 1]
lies = .006 * (1 + np.sin(X * 6.1 + Y * 3.3 + .4) * np.sin(Y * 5.2 - X * 2.1)) * smooth(0, .12, deep) + .009 * smooth(.42, .72, np.hypot(X, Y)) * (1 + np.sin(np.arctan2(Y, X) * 7))  # it never lies quite flat, least of all the legs
high = lies + .009 + .026 * smooth(0, .11, deep) + tufts * smooth(.0, .05, deep)
# ------------------------------------------------ both sides in one mesh
out = bmesh.new(); uv = out.loops.layers.uv.new("UVMap"); up = [out.verts.new((x, y, z)) for (x, y, _), z in zip(at, high)]; centre = at[:, :2].mean(0)
inward = np.zeros((len(at), 2))
for a, b, c in zip(R[-1:] + R[:-1], R, R[1:] + R[:1]): d = at[c, :2] - at[a, :2]; m = np.array((-d[1], d[0])) / (np.linalg.norm(d) + 1e-9); inward[b] = m if inside(at[b, :2] + m * .004) and tree else m
area = sum(line[i][0] * line[(i + 1) % len(line)][1] - line[(i + 1) % len(line)][0] * line[i][1] for i in range(len(line))); inward *= np.sign(area)
under = [out.verts.new((x, y, z)) for (x, y), z in zip(at[:, :2] + inward * .005, lies)]; step = inward * (1 / k / WIDE); drawn = seen_at + step * .012; turned_in = seen_at + step * .035; flat = lambda p: (.5 + p.x / 1.7, .5 + p.y / 1.7)
for f in bm.faces:
    ls = list(f.loops) if SIGN > 0 else list(f.loops)[::-1]; g = out.faces.new([up[l.vert.index] for l in ls]); g.smooth = True
    for a, b in zip(g.loops, ls): a[uv].uv = drawn[b.vert.index]
    g = out.faces.new([under[l.vert.index] for l in ls[::-1]]); g.smooth = True; g.material_index = 1
    for a in g.loops: a[uv].uv = flat(a.vert.co)
for e in bm.edges:
    if e.is_boundary:
        l = e.link_loops[0]; a, b = l.vert.index, l.link_loop_next.vert.index
        if SIGN < 0: a, b = b, a
        g = out.faces.new((up[b], up[a], under[a], under[b])); g.smooth = True
        for c, q in zip(g.loops, (drawn[b], drawn[a], turned_in[a], turned_in[b])): c[uv].uv = q
bmesh.ops.dissolve_degenerate(out, edges=out.edges, dist=1e-5); bmesh.ops.triangulate(out, faces=out.faces)
print("## open edges", sum(not e.is_manifold for e in out.edges), "faces", len(out.faces), "volume", round(out.calc_volume(signed=True), 4))
me = bpy.data.meshes.new("BearPelt"); out.to_mesh(me); pelt = bpy.data.objects.new("BearPelt", me); bpy.context.scene.collection.objects.link(pelt); lo, hi = np.min([w.co[:] for w in me.vertices], 0), np.max([w.co[:] for w in me.vertices], 0); print("## size", (hi - lo).round(3), "lies on", lo[2].round(4))
fur, hide = (bpy.data.materials.new(x) for x in ("bear_fur", "bear_hide")); me.materials.append(fur); me.materials.append(hide)
# ------------------------------------------------ the pictures
P = 1024
def soft(a, r):
    for axis in (0, 1):
        for _ in range(2): c = np.cumsum(np.pad(a, [(r + 1, r) if q == axis else (0, 0) for q in (0, 1)], "edge"), axis=axis, dtype=np.float64); m = a.shape[axis]; a = ((np.take(c, range(2 * r + 1, m + 2 * r + 1), axis) - np.take(c, range(0, m), axis)) / (2 * r + 1)).astype(np.float32)
    return a
dice = np.random.default_rng(11)
def noise(rx, ry=None): a = dice.standard_normal((P, P)).astype(np.float32); a = soft(a, rx) if ry is None else soft(np.stack([np.convolve(row, np.ones(rx) / rx, "same") for row in a]).astype(np.float32), ry); return (a - a.mean()) / a.std()
def keepit(a, name, data=False):
    o = bpy.data.images.new("o", a.shape[1], a.shape[0], alpha=False, is_data=data); o.pixels.foreach_set(np.concatenate([np.clip(a, 0, 1), np.ones((*a.shape[:2], 1))], -1).astype(np.float32).ravel()); o.filepath_raw = f"{ART}/Textures/{name}.png"; o.file_format = "PNG"; o.save()
keepit(fur_, "bear_fur"); grey = fur_.mean(-1); grey = grey / (soft(grey, 24) + .02); dy, dx = np.gradient(soft(grey, 1)); b = np.stack([-dx * 1.6, -dy * 1.6, np.ones_like(dx)], -1); b /= np.linalg.norm(b, axis=-1, keepdims=True); keepit((b * .5 + .5).astype(np.float32), "bear_fur_n", True)
Q = 256; g = (np.arange(Q) + .5) / Q * 1.7 - .85; far = np.array([[inside(np.array((x, y))) for x in g] for y in g], np.float32); far = np.repeat(np.repeat(far, 4, 0), 4, 1); far = soft(far, 3)
px, py = np.meshgrid((np.arange(P) + .5) / P * 1.7 - .85, (np.arange(P) + .5) / P * 1.7 - .85)
cloud, spots, fine = noise(60) * .6 + noise(22) * .5, noise(7), noise(1); scraped = noise(34, 2)  # the strokes of the knife, across
vein = lambda r: np.exp(-(noise(r) / .10) ** 2); veins = soft((vein(26) * .7 + vein(13) * .4).astype(np.float32), 1); grain = noise(2) * .6 + noise(4) * .5
ragged = far + .010 * noise(9) + .004 * noise(2); rimmed = 1 - smooth(.004, .075, ragged); hair = 1 - smooth(.002, .014, ragged)
back = np.exp(-(px / .05) ** 2) * smooth(-.55, -.3, py) * (1 - smooth(.45, .6, py))
bare, dark, root = np.array((.61, .505, .385)), np.array((.36, .225, .125)), np.array((.075, .058, .048)); light = 1 + .085 * cloud + .012 * scraped + .022 * grain + .012 * fine - .07 * veins
c = bare * light[..., None]; m = np.clip(rimmed * .8 + .13 * np.clip(cloud - .5, 0, 2) + .10 * np.clip(spots - 1.2, 0, 2) + .22 * back, 0, 1)[..., None]; c = c * (1 - m) + dark * (light ** 2)[..., None] * m; h = hair[..., None]; c = c * (1 - h) + root * (1 + .3 * fine[..., None]) * h
keepit(c.astype(np.float32), "bear_hide")
height = soft((scraped * .10 + cloud * 2.6 + spots * .7 + grain * .22 + fine * .05 - veins * .5).astype(np.float32), 1); dy, dx = np.gradient(height); b = np.stack([-dx * 1.1, -dy * 1.1, np.ones_like(dx)], -1); b /= np.linalg.norm(b, axis=-1, keepdims=True); keepit((b * .5 + .5).astype(np.float32), "bear_hide_n", True)
for o in list(bpy.context.scene.objects): o.select_set(o is pelt)
bpy.context.view_layer.objects.active = pelt
bpy.ops.export_scene.fbx(filepath=f"{ART}/Models/BearPelt.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, bake_anim=False)

if PICS != "-":
    for m, name in ((fur, "bear_fur"), (hide, "bear_hide")):
        m.use_nodes = True; t = m.node_tree; s = t.nodes["Principled BSDF"]; s.inputs["Roughness"].default_value = .85; i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(f"{ART}/Textures/{name}.png"); t.links.new(i.outputs[0], s.inputs[0])
        i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(f"{ART}/Textures/{name}_n.png"); i.image.colorspace_settings.name = "Non-Color"; q = t.nodes.new("ShaderNodeNormalMap"); t.links.new(i.outputs[0], q.inputs[1]); t.links.new(q.outputs[0], s.inputs["Normal"])
    raw.hide_render = True; s = bpy.context.scene; s.render.engine = "BLENDER_EEVEE"; s.render.resolution_x = s.render.resolution_y = 800; s.view_settings.view_transform = "Standard"; w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .6, .7, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; s.collection.objects.link(sun); cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"
    for i, (d, size, on) in enumerate((((0, -.001, 1), 1.6, (0, 0, 0)), ((0, -.001, -1), 1.6, (0, 0, 0)), ((1, 0, .06), 1.6, (0, 0, 0)), ((.5, .8, .5), 1.5, (0, 0, 0)), ((0, .7, .7), .7, (0, .55, 0)), ((0, .7, -.7), .7, (0, .55, 0)))):
        d = V(d).normalized(); cam.data.ortho_scale = size; cam.location = V(on) + d * 4; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); sun.rotation_euler = (d + V((.7, .5, .2 if d.z > 0 else -.2))).to_track_quat("Z", "Y").to_euler(); s.render.filepath = f"{PICS}/new_{i}.png"; bpy.ops.render.render(write_still=True)
