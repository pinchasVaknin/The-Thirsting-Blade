"""Paints the six pictures of fighters that hang in the practice house, with ink and thin colour on paper, from photographs of the game's own poses.
First in Unity: Game > Photograph Models For Paintings. Usage: python make_paintings.py <Assets/Game/Art> <TestResults/Paintings>"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX, SRC = os.path.join(sys.argv[1], "Textures"), sys.argv[2]; W, H, K = 683, 512, 2; w, h = W * K, H * K
def noise(cx, cy, seed, octaves=4):
    r, out, total = np.random.default_rng(seed), np.zeros((h, w)), 0
    for o in range(octaves): out += np.asarray(Image.fromarray(r.random((int(cy * 2 ** o) + 3, int(cx * 2 ** o) + 3)).astype(np.float32)).resize((w, h), Image.BICUBIC)) / 2 ** o; total += 2.0 ** -o
    return out / total
def blur(a, r):
    k = np.arange(-int(r * 3) - 1, int(r * 3) + 2); g = np.exp(-(k / r) ** 2 / 2); g /= g.sum(); n = len(k) // 2
    for axis in (0, 1): p = np.pad(a, [(n, n) if i == axis else (0, 0) for i in (0, 1)], mode="edge"); a = sum(g[i] * np.take(p, range(i, i + a.shape[axis]), axis=axis) for i in range(len(k)))
    return a
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
PER_METRE = 208 * K

def figure(name, x):
    """The photograph laid on the sheet: what is somebody, and its colours."""
    im = Image.open(f"{SRC}/{name}.png").convert("RGB"); size = round(2.9 * PER_METRE); im = im.resize((size, size), Image.LANCZOS); sheet = Image.new("RGB", (w, h), (255, 0, 255)); sheet.paste(im, (round(x * w - size / 2), round(h * .90 - size * .915)))
    a = np.asarray(sheet) / 255.0; body = 1 - smooth(.10, .45, np.minimum(a[..., 0], a[..., 2]) - a[..., 1]); return body, a

def paint(n):
    paper = np.array((.90, .83, .68)) * (.90 + .14 * noise(5, 4, 60 + n) + .07 * noise(160, 9, 70 + n))[..., None]; X, Y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
    paper *= (1 - .22 * smooth(.40, .56, np.maximum(np.abs(X - .5), np.abs(Y - .5) + .02) + .05 * noise(6, 5, 80 + n)))[..., None]; img = paper.copy()
    def wash(rgb, a): img[...] = img * (1 - a[..., None] * (1 - np.array(rgb)))  # thin colour: the paper shines through
    ground = np.exp(-((Y - .915 - .012 * np.sin(X * 9 + n)) / .012) ** 2) * smooth(.35, .62, noise(12, 40, 90 + n)) * smooth(.03, .15, X) * smooth(.97, .85, X); wash((.30, .28, .27), ground * .8)
    hills = smooth(.0, .03, Y - (.42 + .16 * noise(4, 1, 20 + n)[:1] + .05 * np.sin(X * 7 + n * 2))) * smooth(.30, .0, Y - .45); wash((.62, .64, .66), hills * .32)
    for side, x in (("left", .25), ("right", .75)):
        body, a = figure(f"{n}_{side}", x + (.03 if side == "left" else -.03)); light = a @ np.array((.3, .59, .11)); flow = noise(26, 20, 5 + n) - .5
        red, blue = smooth(.08, .28, a[..., 0] - a[..., 1]) * smooth(.45, .30, a[..., 1]), smooth(.06, .2, a[..., 2] - a[..., 0]); skin = smooth(.42, .55, a[..., 0]) * smooth(.04, .14, a[..., 0] - a[..., 2])
        full = blur(body, 2.2 * K); full = smooth(.35, .75, full + flow * .5)
        img[...] = img * (1 - full[..., None] * .35) + np.array((.93, .88, .76)) * full[..., None] * .35
        wash((.16, .24, .46), full * blue * (.75 + flow * .7)); wash((.72, .17, .10), full * red * (1 - skin) * (.80 + flow * .6)); wash((.93, .74, .58), full * skin * .6)
        dark = full * smooth(.34, .10, blur(light, 1.5 * K)) * (1 - red) * (1 - blue); wash((.22, .21, .22), dark * (.72 + flow * .9))
        # The brush: along the outline, and where the folds are deep. It swells and runs dry.
        soft = blur(light * body, 1.6 * K); gx, gy = np.gradient(soft); fold = smooth(.010, .034, np.hypot(gx, gy) * 2); bx, by = np.gradient(blur(body, 1.1 * K)); rim = smooth(.07, .20, np.hypot(bx, by) * 2)
        ink = np.clip(np.maximum(blur(rim, .8 * K) * 1.35, fold * full * .62), 0, 1) * smooth(.20, .42, noise(34, 30, 40 + n + (side == "left")) + .12); wash((.09, .08, .09), np.clip(ink, 0, .96))
    r = np.random.default_rng(100 + n); pic = Image.new("L", (w, h)); d = ImageDraw.Draw(pic)
    if n % 2 == 0:  # a bough of pine reaches in from above
        s = 1 if n % 4 else -1; o = 0 if s > 0 else w; pts = [(o + s * w * t * .36, h * (.05 + .13 * t + .025 * np.sin(t * 9 + n))) for t in np.linspace(-.05, 1, 30)]
        for i, (px, py) in enumerate(pts): q = (7 - i * .2) * K; d.ellipse([px - q, py - q * .7, px + q, py + q * .7], fill=235)
        for _ in range(13):
            px, py = pts[r.integers(6, 30)]; px += r.uniform(-14, 14) * K; py += r.uniform(-16, 12) * K
            for _ in range(24): g = r.uniform(-np.pi, 0) * .92; l = r.uniform(13, 27) * K; d.line([px, py, px + np.cos(g) * l, py + np.sin(g) * l], fill=int(r.uniform(120, 235)), width=K)
    else:
        for _ in range(26): px, py, q = r.uniform(.05, .95) * w, r.uniform(.05, .8) * h, r.uniform(2, 5) * K; d.ellipse([px - q, py - q * .5, px + q, py + q * .5], fill=int(r.uniform(90, 200)))
    a = np.asarray(pic) / 255.0; wash((.10, .11, .11) if n % 2 == 0 else (.70, .20, .10), blur(a, .5 * K) * .9)
    seal = Image.new("L", (w, h)); d = ImageDraw.Draw(seal); x0, y0, q = (.045 if n % 2 else .915) * w, .80 * h, 13 * K; d.rounded_rectangle([x0, y0, x0 + 2 * q, y0 + 2 * q], 3 * K, fill=255)
    for i in range(3): d.line([x0 + 5 * K, y0 + (6 + i * 7) * K, x0 + (21 - (i == 1) * 7) * K, y0 + (6 + i * 7) * K], fill=0, width=2 * K)
    d.line([x0 + (9 + n) * K, y0 + 4 * K, x0 + (9 + n) * K, y0 + 22 * K], fill=0, width=2 * K); wash((.72, .12, .07), np.asarray(seal) / 255.0 * (.75 + .35 * noise(60, 50, 9)))
    return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS)

all_ = Image.new("RGB", (2048, 1024))
for n in range(6): p = paint(n).resize((2048 * (n % 3 + 1) // 3 - 2048 * (n % 3) // 3, 512), Image.LANCZOS); all_.paste(p, (2048 * (n % 3) // 3, 512 * (n // 3)))
out = np.dstack([np.asarray(all_), np.full((1024, 2048), 20, np.uint8)]); Image.fromarray(out, "RGBA").save(f"{TEX}/paintings.png")
g = np.asarray(all_.convert("L")).astype(np.float32) / 255; dx, dy = np.gradient(g, axis=1) * -.35, np.gradient(g, axis=0) * .35; v = np.dstack([dx, dy, np.ones_like(g)]); v /= np.linalg.norm(v, axis=2, keepdims=True); Image.fromarray(((v * .5 + .5) * 255).astype(np.uint8), "RGB").save(f"{TEX}/paintings_n.png")
