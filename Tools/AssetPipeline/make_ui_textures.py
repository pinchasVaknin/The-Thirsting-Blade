"""Pictures of the interface: life as a sword, the mark of a task, what is found. Usage: python make_ui_textures.py <Assets/Game/Art>
life.png          the katana as it was forged, alpha its shape
life_dark.png     the same sword when Mukuro has it: broken, held together by fire, grown over with thorns. The game shows one more and more through the other
life_map.png      red: how far along the blade, 0 at the guard; green: when this place turns, 0 first; blue: how much it glows; alpha: 1 the blade, .5 the thread of breath below it
shards_map.png    which shard of the blade this place belongs to: 6 for the first after the guard, 12, 18...; 0 none. life_shards.txt: the place of each in the picture (x y width height), and how much of the blade is left without it, in thousandths
mark.png          an exclamation mark drawn with a brush
aim.png           the head of an arrow, pointing down, white: the game colours it
found_key.png, found_token.png"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX = os.path.join(sys.argv[1], "Textures"); W, H = 1024, 192; X, Y = np.meshgrid(np.arange(W) + .5, np.arange(H) + .5)
def noise(cx, cy, seed, octaves=4, w=W, h=H):
    r, out, total = np.random.default_rng(seed), np.zeros((h, w)), 0
    for o in range(octaves):
        a = Image.fromarray(r.random((int(cy * 2 ** o) + 3, int(cx * 2 ** o) + 3)).astype(np.float32)).resize((w, h), Image.BICUBIC); out += np.asarray(a) / 2 ** o; total += 2.0 ** -o
    return out / total
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def over(base, rgb, alpha): base[..., :3] = base[..., :3] * (1 - alpha[..., None]) + np.asarray(rgb) * alpha[..., None]; base[..., 3] = np.maximum(base[..., 3], alpha)
def save(name, a): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f"{TEX}/{name}.png")

# The line of the sword: it hangs like a smile, both ends up and the edge below, as a katana is bent.
G0, TIP = 262.0, 1004.0
bow = lambda x: 106 - 30 * ((x - 560) / 460) ** 2 - 12 * (x - 200) / 800
t = np.clip((X - G0) / (TIP - G0), 0, 1); c = bow(X); half = 15.5 - 4.5 * t
back, edge = c - half, c + half
point = smooth(.945, 1.0, t); lower = edge - (edge - back) * point ** 1.3  # the point: the edge runs up to the back
blade = smooth(-.8, .8, Y - back) * smooth(-.8, .8, lower - Y) * (X > G0) * (X < TIP)
across = np.clip((Y - back) / np.maximum(1, edge - back), 0, 1)

def handle(img, wrap, under, iron, brass, worn=0.0):
    u = X - 14; hc = bow(X); hh = 17.5 - 1.6 * np.sin(np.pi * np.clip(u / 226, 0, 1)); inside = smooth(-.8, .8, hh - np.abs(Y - hc)) * (X > 14) * (X < 240)
    v = (Y - hc) / hh; cross = np.minimum(np.abs(((u / 33 + v * .5) % 1) - .5), np.abs(((u / 33 - v * .5) % 1) - .5)); band = smooth(.20, .25, .5 - cross); round_ = np.sqrt(np.clip(1 - v ** 2 * .85, 0, 1))
    col = np.asarray(under) * (1 - band[..., None]) + np.asarray(wrap) * band[..., None]; col = col * (.35 + .75 * round_)[..., None] * (1 - worn * .5 * noise(40, 9, 8)[..., None]); over(img, col, inside)
    for x0, x1, metal in ((8, 26, iron), (232, 243, brass), (255, 276, brass)):
        r = 1.10 if x0 != 255 else .92; inside = smooth(-.8, .8, hh * r - np.abs(Y - hc)) * smooth(-.8, .8, X - x0) * smooth(-.8, .8, x1 - X); over(img, np.asarray(metal) * (.45 + .8 * np.sqrt(np.clip(1 - ((Y - hc + 5) / (hh * 1.2)) ** 2, 0, 1)))[..., None], inside)
    gx = 248; d = np.maximum(np.abs(X - gx) / 7.0, 0); gh = 36; inside = smooth(-.8, .8, gh - np.abs(Y - hc)) * smooth(-.8, .8, 6.5 - np.abs(X - gx)); over(img, np.asarray(iron) * (.6 + .7 * np.exp(-((X - gx + 2.5) / 2.2) ** 2))[..., None], inside)

clean = np.zeros((H, W, 4))
temper = .60 + .10 * np.sin(X / 23 + 2 * np.sin(X / 61)) + .05 * np.sin(X / 9.1); hard = smooth(-.05, .05, across - temper); ridge = np.exp(-((across - .30) / .035) ** 2)
steel = np.array((.47, .52, .60)) * (.80 + .35 * smooth(.32, .0, across) + .05 * noise(90, 20, 2))[..., None]; steel = steel * (1 - hard[..., None]) + np.array((.93, .95, .97)) * hard[..., None]; steel = steel + ridge[..., None] * .28; steel *= (1 - .35 * np.exp(-((across - .16) / .05) ** 2) * (t < .8))[..., None]
over(clean, np.clip(steel, 0, 1), blade); handle(clean, (.13, .15, .20), (.80, .77, .68), (.20, .20, .22), (.86, .66, .30))
save("life", clean)

# The other one. Cracks: the borders between random cells, longer along the blade than across it.
r = np.random.default_rng(12); n = 120; px, py = r.uniform(G0 - 20, TIP + 10, n), r.uniform(-.25, 1.25, n); best = np.full((2, H, W), 1e9); warp = noise(60, 12, 5) - .5; cell = np.zeros((H, W), int)
for i, (a, b) in enumerate(zip(px, py)):
    d = np.hypot((X + warp * 26 - a) / 13.5, (across + warp * .5 - b) * 2.1); cell = np.where(d < best[0], i, cell); best = np.sort(np.concatenate([best, d[None]]), axis=0)[:2]
gap = best[1] - best[0]; crack = np.exp(-(gap / .11) ** 2); halo = np.exp(-(gap / .42) ** 2)
thorn = np.zeros((H, W))
pic = Image.new("L", (W * 2, H * 2)); draw = ImageDraw.Draw(pic)
for i in range(26):
    x = r.uniform(G0 + 8, TIP - 60); up = r.random() < .62; y = (bow(x) - 13 if up else bow(x) + 11) * 2; long = r.uniform(9, 25) * (1.15 - .5 * (x - G0) / (TIP - G0)) * 2; lean = r.uniform(10, 26) * 2 * (1 if r.random() < .7 else -1); wide = r.uniform(5, 9) * 2; s = -1 if up else 1; x *= 2
    draw.polygon([(x - wide, y - s * 6), (x + lean * .35 - wide * .4, y + s * long * .5), (x + lean, y + s * long), (x + lean * .30 + wide * .5, y + s * long * .4), (x + wide, y - s * 6)], fill=255)
for s in (-1, 1):  # two horns grow from the guard and bend towards the fist
    pts = [(248 - 58 * a ** 1.6, bow(248) + s * (30 + 38 * np.sin(a * 1.75)), 7.5 * (1 - a) + .8) for a in np.linspace(0, 1, 24)]
    for x, y, w in pts: draw.ellipse([(x - w) * 2, (y - w) * 2, (x + w) * 2, (y + w) * 2], fill=255)
thorn = np.asarray(pic.resize((W, H), Image.LANCZOS)) / 255.0
dark = np.zeros((H, W, 4)); shade = noise(70, 16, 21)
over(dark, np.array((.105, .075, .085)) * (.6 + .9 * shade)[..., None], thorn)
husk = np.array((.20, .155, .17)) * (.55 + .8 * shade + .55 * np.exp(-((across - .28) / .07) ** 2))[..., None] + np.array((.55, .07, .02)) * (halo * .55)[..., None] + np.array((.30, .05, .03)) * (smooth(.7, 1, across))[..., None]
husk = husk * (1 - crack[..., None]) + np.array((1.0, .42, .12)) * crack[..., None]; over(dark, np.clip(husk, 0, 1), blade); handle(dark, (.075, .055, .065), (.42, .06, .035), (.10, .075, .085), (.38, .13, .08), .8)
save("life_dark", dark)

along = t.copy(); turns = np.where(X > G0, .06 + .80 * t + .26 * (noise(46, 9, 31) - .5), .42 - .36 * np.clip(X / G0, 0, 1) + .2 * (noise(46, 9, 32) - .5)); glow = np.clip(crack * blade + .35 * halo * blade, 0, 1)
# The thread: breath. It hangs under the blade like the cord of the scabbard and grows thin to its end.
T0, T1 = 284.0, 812.0; s = np.clip((X - T0) / (T1 - T0), 0, 1); ty = bow(X) + 33 + 3.0 * np.sin(s * np.pi); th = 3.9 * (1 - .62 * s); thread = smooth(-.9, .9, th - np.abs(Y - ty)) * (X > T0) * (X < T1); near = (np.abs(Y - ty) < 9) & (X > T0 - 4) & (X < T1 + 4)
out = np.zeros((H, W, 4)); out[..., 0] = np.where(near, s, along); out[..., 1] = np.clip(turns, .01, .99); out[..., 2] = np.where(near, thread, glow); out[..., 3] = np.where(near, .5, (X > G0) * 1.0); save("life_map", out)

# The shards the blade bursts into. They break along the cracks of the cursed sword: some of its cells together, now one, now ten, so that no piece is like another.
# Taken off from the point to the guard; what would be left hanging in the air goes with the piece that held it.
FROM = 280.0; r = np.random.default_rng(9); steel_ = (blade > .5) & (X > FROM); crumb = (noise(170, 34, 77) - .5) * 5
near_ = np.full((H, W), 1e9)
for i, (a, b) in enumerate(zip(px, py)):  # the same cells, their borders crumbled
    d = np.hypot((X + warp * 26 + crumb - a) / 13.5, (across + warp * .5 + crumb * .05 - b) * 2.1); cell = np.where(d < near_, i, cell); near_ = np.minimum(near_, d)
borders = set()
for a, b, ok in ((cell[:, 1:], cell[:, :-1], steel_[:, 1:] & steel_[:, :-1]), (cell[1:], cell[:-1], steel_[1:] & steel_[:-1])):
    k = ok & (a != b); q, c_ = np.unique(np.stack([a[k], b[k]]), axis=1, return_counts=True); borders |= {frozenset(map(int, p)) for p, m in zip(q.T, c_) if m > 2}
area = np.bincount(cell[steel_], minlength=n); left = {i for i in range(n) if area[i] > 0}; mid = {i: X[steel_ & (cell == i)].mean() for i in left}; root = {int(v) for v in np.unique(cell[steel_ & (X < FROM + 3)])}
touch = {i: {j for b in borders if i in b for j in b if j != i and j in left} for i in left}; pieces = []
while left:
    one = {max(left, key=lambda i: mid[i] + r.uniform(0, 34))}; size = int(r.choice([1, 1, 1, 2, 2, 3, 4, 5, 6])) if len(pieces) > 3 else int(r.choice([1, 2, 3]))
    while len(one) < size and sum(area[i] for i in one) < .045 * area.sum():
        round_ = {j for i in one for j in touch[i] if j in left} - one
        if not round_: break
        one.add(max(round_, key=lambda i: mid[i] + r.uniform(0, 60)))
    rest = left - one; held, new = set(), root & rest
    while new: held |= new; new = {j for i in new for j in touch[i] if j in rest} - held
    if len(rest - held) <= 6 or not held: one |= rest - held
    pieces.append(one); left -= one
pieces.reverse(); number = np.zeros(n + 1, int); assert len(pieces) <= 41, len(pieces)
for i, one in enumerate(pieces):
    for k in one: number[k] = i + 1
for i in range(n):  # cells beside the blade, under a thorn: with their nearest neighbour
    if number[i] == 0: number[i] = number[min(mid, key=lambda k: abs(mid[k] - px[i]))]
which = np.where(X > FROM, np.asarray(Image.fromarray(number[cell].astype(np.uint8)).filter(ImageFilter.ModeFilter(7))), 0)
fine, sure = np.zeros((H * 2, W * 2, 4)), np.zeros((H * 2, W * 2)); fine[..., 3] = 1  # twice as fine as the picture, or the breaks look like stairs
for i in range(len(pieces) + 1):
    m = np.asarray(Image.fromarray(((which == i) * 255).astype(np.uint8)).resize((W * 2, H * 2), Image.BICUBIC).filter(ImageFilter.GaussianBlur(3))).astype(int) + (which.repeat(2, 0).repeat(2, 1) == i); fine[..., 0] = np.where(m > sure, i * 6 / 255.0, fine[..., 0]); sure = np.maximum(sure, m)
save("shards_map", fine)
some = np.maximum(clean[..., 3], dark[..., 3]) > .004; before = 0
with open(f"{TEX}/life_shards.txt", "w", newline="\n") as f:
    for i in range(1, len(pieces) + 1):
        ys, xs = np.nonzero(some & (which == i)); f.write(f"{xs.min() - 2} {ys.min() - 2} {xs.max() - xs.min() + 5} {ys.max() - ys.min() + 5} {round(1000 * before / steel_.sum())}\n"); before += (steel_ & (which == i)).sum()

# ---------------------------------------------------------------- small pictures
def brush(size, draw_, colour, rim=(.10, .05, .03), wide=5):
    k = 4; im = Image.new("L", (size * k, size * k)); draw_(ImageDraw.Draw(im), k); im = im.filter(ImageFilter.GaussianBlur(k * .7)).resize((size, size), Image.LANCZOS); a = np.asarray(im) / 255.0
    ink = noise(9, 26, 6, 3, size, size); a = np.clip(a * (.86 + .28 * ink), 0, 1); dark_ = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(wide)).filter(ImageFilter.GaussianBlur(2.2))) / 255.0
    img = np.zeros((size, size, 4)); over(img, np.array(rim), dark_ * .85); over(img, np.array(colour) * (.86 + .22 * ink)[..., None], a); return img
def bang(d, k):
    d.polygon([(p[0] * k, p[1] * k) for p in ((47, 10), (62, 6), (80, 13), (78, 34), (71, 60), (66, 82), (58, 83), (54, 58), (48, 32))], fill=255); d.ellipse([54 * k, 93 * k, 73 * k, 113 * k], fill=255)
save("mark", brush(128, bang, (1.0, .70, .24)))
def head(d, k):
    for p in (((22, 30), (31, 22), (44, 42), (56, 72), (69, 112), (62, 119), (44, 88), (30, 58)), ((104, 20), (112, 27), (99, 56), (82, 90), (66, 119), (60, 110), (74, 76), (90, 42))): d.polygon([(x * k, y * k) for x, y in p], fill=255)
save("aim", brush(128, head, (1.0, 1.0, 1.0)))
def key(d, k):
    q = lambda *p: [float(v * k) for v in p]; d.ellipse(q(16, 70, 50, 104), outline=255, width=6 * k); d.line(q(45, 74, 104, 22), fill=255, width=7 * k); d.line(q(88, 36, 100, 50), fill=255, width=7 * k); d.line(q(99, 27, 113, 42), fill=255, width=7 * k); d.arc(q(-14, 82, 34, 128), 230, 60, fill=200, width=3 * k)
save("found_key", brush(128, key, (.80, .80, .82), wide=3))
def wheel(d, k):
    q = lambda *p: [float(v * k) for v in p]; d.ellipse(q(12, 12, 116, 116), fill=255)
img = brush(128, wheel, (.56, .36, .20), wide=3)
def burned(d, k):
    q = lambda *p: [float(v * k) for v in p]; d.ellipse(q(26, 26, 102, 102), outline=255, width=6 * k); d.ellipse(q(55, 55, 73, 73), outline=255, width=5 * k)
    for i in range(8): a = i * np.pi / 4; d.line(q(64 + 10 * np.cos(a), 64 + 10 * np.sin(a), 64 + 36 * np.cos(a), 64 + 36 * np.sin(a)), fill=255, width=4 * k)
b = brush(128, burned, (0, 0, 0), wide=3); over(img, np.array((.09, .045, .025)), b[..., 3] * .92); save("found_token", img)
def book(d, k):
    q = lambda *p: [(float(x * k), float(y * k)) for x, y in p]
    for s in (-1, 1): d.polygon(q(*[(64 + s * x, y) for x, y in ((2, 40), (12, 33), (28, 30), (52, 35), (54, 40), (54, 94), (50, 93), (28, 87), (13, 90), (2, 98))]), fill=255)
def lines(d, k):
    d.line([64 * k, 39 * k, 64 * k, 99 * k], fill=255, width=4 * k)
    for s in (-1, 1):
        for i in range(5): y = 44 + i * 9.4; d.line([float(v * k) for v in (64 + s * 12, y - 1, 64 + s * 28, y - 4, 64 + s * (47 - (i == 4) * 12), y)], fill=255, width=int(2.6 * k), joint="curve")
img = brush(128, book, (1.0, .86, .58)); b = brush(128, lines, (0, 0, 0), wide=3); over(img, np.array((.30, .13, .05)), b[..., 3] * .9); save("book", img)
def bow_(d, k):
    p = [((26 + 62 * np.sin(np.pi * t) ** .8 * 1.0) * k, (8 + 112 * t) * k) for t in np.linspace(0, 1, 30)]; d.line(p, fill=255, width=6 * k, joint="curve"); d.line([p[0], p[-1]], fill=170, width=int(1.6 * k))
    d.line([20 * k, 74 * k, 116 * k, 58 * k], fill=235, width=3 * k); d.polygon([(118 * k, 57.5 * k), (105 * k, 53 * k), (107 * k, 66 * k)], fill=255)
save("found_bow", brush(128, bow_, (.80, .62, .40), wide=3))
def arrows(d, k):
    for x0, x1 in ((40, 26), (62, 64), (84, 102)): d.line([x1 * k, 116 * k, x0 * k, 16 * k], fill=255, width=4 * k); d.polygon([(x0 * k, 6 * k), ((x0 - 6) * k, 24 * k), ((x0 + 6) * k, 24 * k)], fill=255); d.line([x1 * k, 116 * k, (x1 + (x0 - x1) * .26) * k, 90 * k], fill=230, width=11 * k)
save("found_arrows", brush(128, arrows, (.86, .76, .60), wide=3))
def coins(d, k):
    for x, y in ((40, 82), (66, 60), (92, 84), (62, 98)): q = [v * k for v in (x - 24, y - 24, x + 24, y + 24)]; d.ellipse(q, fill=0); d.ellipse([q[0] + 2 * k, q[1] + 2 * k, q[2] - 2 * k, q[3] - 2 * k], fill=255); d.ellipse([q[0] + 6 * k, q[1] + 6 * k, q[2] - 6 * k, q[3] - 6 * k], outline=120, width=2 * k); d.rectangle([(x - 6) * k, (y - 6) * k, (x + 6) * k, (y + 6) * k], fill=0)
save("found_coins", brush(128, coins, (.86, .58, .30), wide=3))
def comb(d, k):
    d.chord([14 * k, 26 * k, 114 * k, 122 * k], 180, 360, fill=255); d.rectangle([14 * k, 66 * k, 114 * k, 76 * k], fill=255)
    for i in range(13):
        if i not in (4, 9): x = 17 + i * 7.6; d.polygon([(x * k, 74 * k), ((x + 4.6) * k, 74 * k), ((x + 3.2) * k, 106 * k), ((x + 1.4) * k, 106 * k)], fill=255)
save("found_comb", brush(128, comb, (.86, .66, .38), wide=3))
def map_(d, k):
    d.polygon([(x * k, y * k) for x, y in ((12, 26), (38, 18), (64, 26), (90, 18), (116, 26), (114, 106), (90, 98), (64, 106), (38, 98), (14, 106))], fill=255)
def ways(d, k):
    for x, a, b in ((38, 20, 97), (64, 27, 104), (90, 20, 97)): d.line([x * k, a * k, x * k, b * k], fill=120, width=2 * k)
    d.line([v * k for v in (24, 94, 34, 78, 52, 74, 58, 58, 76, 52, 84, 38, 102, 34)], fill=255, width=4 * k, joint="curve"); d.line([96 * k, 28 * k, 108 * k, 40 * k], fill=255, width=4 * k); d.line([108 * k, 28 * k, 96 * k, 40 * k], fill=255, width=4 * k)
img = brush(128, map_, (.88, .74, .50), wide=3); b = brush(128, ways, (0, 0, 0), wide=3); over(img, np.array((.30, .10, .05)), b[..., 3] * .85); save("found_map", img)
def sandal(d, k):
    p = [((64 + 27 * np.sin(a) * (1 + .12 * np.cos(a))) * k, (66 - 52 * np.cos(a)) * k) for a in np.linspace(0, 2 * np.pi, 40)]; d.polygon(p, fill=255)
def straws(d, k):
    for i in range(12): y = 24 + i * 7.6; w = 24 * (1 - abs((y - 66) / 54) ** 3) ** .5; d.line([(64 - w) * k, (y + 1.5) * k, (64 + w) * k, (y - 1.5) * k], fill=190, width=int(1.7 * k))
    for s in (-1, 1): d.line([64 * k, 34 * k, (64 + s * 17) * k, 54 * k, (64 + s * 25) * k, 82 * k], fill=255, width=6 * k, joint="curve")
img = brush(128, sandal, (.86, .72, .44), wide=3); b = brush(128, straws, (0, 0, 0), wide=3); over(img, np.array((.24, .15, .06)), b[..., 3] * .85); save("found_sandal", img)
def two(name, shape, colour, marks, dark_colour=(.12, .07, .04)):
    im = brush(128, shape, colour, wide=3); b = brush(128, marks, (0, 0, 0), wide=3); over(im, np.array(dark_colour), b[..., 3] * .85); save(name, im)
def poly(*pts): return lambda d, k: d.polygon([(x * k, y * k) for x, y in pts], fill=255)
def strokes(w, *lines_): return lambda d, k: [d.line([v * k for v in l], fill=255, width=int(w * k), joint="curve") for l in lines_]
two("found_old_knife", poly((22, 104), (32, 114), (66, 80), (96, 52), (104, 34), (94, 30), (86, 40), (58, 68)), (.62, .44, .32), strokes(3, (56, 66, 70, 80), (52, 70, 66, 84), (48, 74, 62, 88), (80, 58, 84, 62), (90, 46, 94, 50)))
two("found_hunter_knife", poly((16, 106), (26, 116), (58, 84), (92, 54), (112, 22), (104, 18), (78, 40), (48, 72)), (.84, .84, .84), strokes(4, (46, 70, 60, 84), (18, 106, 48, 76), (24, 112, 54, 82)))
hide = ((64, 10), (74, 24), (92, 20), (112, 28), (108, 38), (92, 42), (90, 62), (94, 82), (112, 92), (106, 102), (86, 98), (72, 104), (66, 122), (60, 122), (56, 104), (42, 98), (22, 102), (16, 92), (34, 82), (38, 62), (36, 42), (20, 38), (16, 28), (36, 20), (54, 24))
hairs = strokes(2.4, (64, 22, 64, 96), (54, 40, 50, 52), (74, 40, 78, 52), (54, 60, 50, 72), (74, 60, 78, 72), (56, 80, 52, 90), (72, 80, 76, 90))
two("found_wolf_pelt", poly(*hide), (.70, .66, .60), hairs); two("found_bear_pelt", poly(*hide), (.40, .30, .24), hairs, (.05, .03, .02))
def fang_(d, k): d.polygon([((64 - 26 * np.cos(a) * (1 - t) + 26 * t * t - 8) * k, (18 + 94 * t) * k) for a, t in [(0, t) for t in np.linspace(0, 1, 16)] + [(np.pi, t) for t in np.linspace(1, 0, 16)]], fill=255)
two("found_fang", fang_, (.94, .88, .74), strokes(2.2, (44, 30, 80, 30), (50, 42, 58, 68)), (.40, .28, .16))
two("found_meat", poly((12, 58), (24, 38), (60, 30), (100, 34), (116, 54), (114, 82), (92, 96), (50, 98), (20, 86)), (.80, .66, .42), strokes(5, (42, 34, 38, 94), (78, 32, 80, 96)), (.45, .10, .07))
