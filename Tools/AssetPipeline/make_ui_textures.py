"""Pictures of the interface: life as a sword, the mark of a task, what is found. Usage: python make_ui_textures.py <Assets/Game/Art>
life.png          the katana as it was forged, alpha its shape
life_dark.png     the same sword when Mukuro has it: broken, held together by fire, grown over with thorns. The game shows one more and more through the other
life_map.png      red: how far along the blade, 0 at the guard; green: when this place turns, 0 first; blue: how much it glows; alpha: 1 the blade, .5 the thread of breath below it
mark.png          an exclamation mark drawn with a brush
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

# The line of the sword: a shallow bow, the point to the right and a little up.
G0, TIP = 262.0, 1004.0
bow = lambda x: 92 + 30 * ((x - 560) / 460) ** 2 - 12 * (x - 200) / 800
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
r = np.random.default_rng(12); n = 120; px, py = r.uniform(G0 - 20, TIP + 10, n), r.uniform(-.25, 1.25, n); best = np.full((2, H, W), 1e9); warp = noise(60, 12, 5) - .5
for a, b in zip(px, py):
    d = np.hypot((X + warp * 26 - a) / 13.5, (across + warp * .5 - b) * 2.1); best = np.sort(np.concatenate([best, d[None]]), axis=0)[:2]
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

# ---------------------------------------------------------------- small pictures
def brush(size, draw_, colour, rim=(.10, .05, .03), wide=5):
    k = 4; im = Image.new("L", (size * k, size * k)); draw_(ImageDraw.Draw(im), k); im = im.filter(ImageFilter.GaussianBlur(k * .7)).resize((size, size), Image.LANCZOS); a = np.asarray(im) / 255.0
    ink = noise(9, 26, 6, 3, size, size); a = np.clip(a * (.86 + .28 * ink), 0, 1); dark_ = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(wide)).filter(ImageFilter.GaussianBlur(2.2))) / 255.0
    img = np.zeros((size, size, 4)); over(img, np.array(rim), dark_ * .85); over(img, np.array(colour) * (.86 + .22 * ink)[..., None], a); return img
def bang(d, k):
    d.polygon([(p[0] * k, p[1] * k) for p in ((47, 10), (62, 6), (80, 13), (78, 34), (71, 60), (66, 82), (58, 83), (54, 58), (48, 32))], fill=255); d.ellipse([54 * k, 93 * k, 73 * k, 113 * k], fill=255)
save("mark", brush(128, bang, (1.0, .70, .24)))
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
