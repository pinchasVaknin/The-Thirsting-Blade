"""The pictures of the scroll of what Ren can do, ink on nothing: the paper lies behind them. People from photographs of the game's own poses, things and strokes with the brush alone.
First in Unity: Game > Photograph Models For Paintings. Usage: python make_skill_textures.py <Assets/Game/Art> <TestResults/Paintings>
skill_<name>.png what he can and may learn, skill_blot0..3.png what nobody knows
film_<name>.png the movements seen behind the burning scroll, 5 x 5 moments"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw

TEX, SRC = os.path.join(sys.argv[1], "Textures"), sys.argv[2]; OUT, N = 256, 1024
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def noise(cx, cy, seed, octaves=4):
    r, out, total = np.random.default_rng(seed), np.zeros((N, N)), 0
    for o in range(octaves): out += np.asarray(Image.fromarray(r.random((int(cy * 2 ** o) + 3, int(cx * 2 ** o) + 3)).astype(np.float32)).resize((N, N), Image.BICUBIC)) / 2 ** o; total += 2.0 ** -o
    return out / total
def blur(a, r):
    k = np.arange(-int(r * 3) - 1, int(r * 3) + 2); g = np.exp(-(k / r) ** 2 / 2); g /= g.sum(); n = len(k) // 2
    for axis in (0, 1): p = np.pad(a, [(n, n) if i == axis else (0, 0) for i in (0, 1)], mode="edge"); a = sum(g[i] * np.take(p, range(i, i + a.shape[axis]), axis=axis) for i in range(len(k)))
    return a
INK, BLUE, RED = (.085, .070, .070), (.13, .19, .35), (.62, .11, .06)

class Sheet:
    def __init__(s): s.rgb, s.a = np.zeros((N, N, 3)) + np.array(INK), np.zeros((N, N))
    def wash(s, rgb, a):
        a = np.clip(a, 0, 1); total = a + s.a * (1 - a); s.rgb = np.where(total[..., None] > 1e-4, (np.array(rgb) * a[..., None] + s.rgb * (s.a * (1 - a))[..., None]) / np.maximum(total, 1e-4)[..., None], s.rgb); s.a = total
    def save(s, name): Image.fromarray((np.clip(np.dstack([s.rgb, s.a]), 0, 1) * 255 + .5).astype(np.uint8), "RGBA").resize((OUT, OUT), Image.LANCZOS).save(f"{TEX}/skill_{name}.png")

def stroke(points, wide, seed, dry=.5, tail=.12):
    """One stroke of a wide brush: full where it is set down, its hairs showing where it runs dry."""
    pts = np.array(points, float); d = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(pts, axis=0).T))]); t = d / d[-1]; u = np.linspace(0, 1, 420); xs, ys = np.interp(u, t, pts[:, 0]), np.interp(u, t, pts[:, 1])
    r = np.random.default_rng(seed); hairs = 46; pic = Image.new("L", (N, N)); draw = ImageDraw.Draw(pic); gx, gy = np.gradient(xs), np.gradient(ys); l = np.hypot(gx, gy) + 1e-6; nx, ny = -gy / l, gx / l; press = smooth(-.02, .10, u) * (1 - smooth(1 - tail * 2.2, 1.0, u) * .85)
    for h in range(hairs):
        off = (h / (hairs - 1) - .5) * wide; ends = 1 - dry * r.random() ** 2.2 if r.random() < .75 else 1; begins = r.uniform(0, .02); wave = off * press + 1.6 * np.sin(u * 9 + r.uniform(0, 6)); k = (u >= begins) & (u <= ends)
        line = [(float(x), float(y)) for x, y in zip((xs + nx * wave)[k], (ys + ny * wave)[k])]
        if len(line) > 2: draw.line(line, fill=int(r.uniform(150, 255)), width=int(max(2, wide / hairs * r.uniform(1.2, 2.6))), joint="curve")
    return blur(np.asarray(pic) / 255.0, 1.6) * (.72 + .5 * noise(30, 30, seed + 1))

def person(s, name, faint=1.0):
    im = Image.open(f"{SRC}/skill_{name}.png").convert("RGB").resize((N, N), Image.LANCZOS); a = np.asarray(im) / 255.0; body = 1 - smooth(.10, .45, np.minimum(a[..., 0], a[..., 2]) - a[..., 1])
    # As large as it can be on its sheet.
    ys, xs = np.nonzero(body > .5); x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max(); size = max(x1 - x0, y1 - y0) * 1.10; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    im = im.transform((N, N), Image.EXTENT, (cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2), Image.BICUBIC, fillcolor=(255, 0, 255)); a = np.asarray(im) / 255.0; body = 1 - smooth(.10, .45, np.minimum(a[..., 0], a[..., 2]) - a[..., 1])
    light = a @ np.array((.3, .59, .11)); flow = noise(22, 18, 5) - .5; full = smooth(.35, .75, blur(body, 3) + flow * .3); blue = smooth(.03, .14, a[..., 2] - a[..., 0]); skin = smooth(.36, .5, a[..., 0]) * smooth(.05, .15, a[..., 0] - a[..., 2])
    s.wash((.93, .88, .76), full * .55 * faint); s.wash(BLUE, full * blue * (.34 + flow * .5) * faint); s.wash((.80, .55, .38), full * skin * .35 * faint)
    s.wash(INK, full * smooth(.36, .08, blur(light, 3)) * (.62 + flow * .8) * faint)
    soft = blur(light * body, 3.4); gx, gy = np.gradient(soft); fold = smooth(.0045, .016, np.hypot(gx, gy)); bx, by = np.gradient(blur(body, 2.6)); rim = smooth(.03, .10, np.hypot(bx, by))
    ink = np.maximum(blur(rim, 2.4) * 1.45, fold * full * .60) * smooth(.16, .38, noise(26, 24, 40) + .10); s.wash(INK, np.clip(ink, 0, .97) * faint)

def ground(s, seed): Y, X = np.mgrid[0:N, 0:N] / N; s.wash(INK, np.exp(-((Y - .955 - .006 * np.sin(X * 9)) / .010) ** 2) * smooth(.35, .62, noise(12, 40, seed)) * smooth(.06, .2, X) * smooth(.94, .8, X) * .7)
arc = lambda cx, cy, rx, ry, a, b, n=60: [(cx + rx * np.cos(np.radians(t)), cy + ry * np.sin(np.radians(t))) for t in np.linspace(a, b, n)]

s = Sheet(); s.wash(INK, stroke(arc(500, 560, 430, 400, -150, 20), 74, 3, .7) * .34); person(s, "cut"); ground(s, 1); s.save("cut")
s = Sheet(); s.wash(INK, stroke([(1000, 560), (40, 470)], 60, 5, .8) * .26); person(s, "thrust"); ground(s, 2); s.save("thrust")
s = Sheet(); person(s, "guard"); s.wash(RED, stroke([(120, 90), (330, 300)], 26, 7, .6) * .75); ground(s, 3); s.save("guard")
s = Sheet(); person(s, "kick"); s.wash(INK, stroke(arc(330, 560, 300, 260, 60, 150), 40, 9, .8) * .30); ground(s, 4); s.save("kick")
# Held back: smoke rises from the blade, and sparks.
s = Sheet(); r = np.random.default_rng(4)
for i in range(4): x = 420 + i * 95; s.wash(INK, stroke([(x + 60 * np.sin(t * 5 + i * 1.7) * t, 640 - 600 * t) for t in np.linspace(0, 1, 50)], 60 - i * 6, 20 + i, .9, .4) * .42)
person(s, "charge", .9); pic = Image.new("L", (N, N)); d = ImageDraw.Draw(pic)
for _ in range(46): x, y, q = r.normal(560, 190), r.uniform(20, 520), r.uniform(3, 9); d.ellipse([x - q, y - q * 1.6, x + q, y + q * 1.6], fill=255)
s.wash(RED, blur(np.asarray(pic) / 255.0, 1.4)); s.save("charge")
# A bow drawn full, the arrow on it.
s = Sheet(); bow = [(330 + 330 * np.sin(np.pi * t) ** .85, 40 + 940 * t) for t in np.linspace(0, 1, 70)]; s.wash(INK, stroke(bow, 34, 31, .25, .06)); s.wash(INK, stroke([bow[0], (130, 600), bow[-1]], 7, 33, .1, .01)); s.wash(INK, stroke([(120, 602), (930, 560)], 15, 35, .1, .01))
pic = Image.new("L", (N, N)); d = ImageDraw.Draw(pic); d.polygon([(1000, 556), (905, 528), (925, 562), (908, 596)], fill=255)
for k in (-1, 1): d.polygon([(135, 601), (185, 598 + k * 40), (300, 594 + k * 38), (262, 595)], fill=205)
s.wash(INK, blur(np.asarray(pic) / 255.0, 2) * (.7 + .5 * noise(30, 30, 36))); s.save("bow")
# A broad knife, and a fang.
s = Sheet(); pic = Image.new("L", (N, N)); d = ImageDraw.Draw(pic); d.polygon([(150, 800), (560, 330), (690, 215), (800, 130), (770, 290), (690, 440), (262, 896)], fill=170); s.wash(INK, blur(np.asarray(pic) / 255.0, 3) * (.35 + .5 * noise(20, 20, 41)))
s.wash(INK, stroke([(300, 640), (560, 330), (690, 215), (800, 130)], 16, 43, .1)); s.wash(INK, stroke([(800, 130), (770, 290), (690, 440), (400, 756)], 22, 44, .2)); s.wash(INK, stroke([(395, 660), (110, 960)], 104, 45, .1, .02))
fang = [(720 + 150 * np.sin(t * 1.5) - 40 * t, 590 + 380 * t) for t in np.linspace(0, 1, 40)]; s.wash((.93, .88, .76), stroke(fang, 84, 46, 0, .5) * .8); s.wash(INK, stroke([(x - 46 * (1 - i / 40), y) for i, (x, y) in enumerate(fang)], 13, 47, .1)); s.wash(INK, stroke([(x + 46 * (1 - i / 40), y) for i, (x, y) in enumerate(fang)], 20, 48, .2)); s.wash(INK, stroke(arc(722, 590, 46, 22, 180, 540), 12, 49, .1)); s.save("hunter")
# Only the feet, and one stroke all the way round them.
s = Sheet(); s.wash(INK, stroke(arc(512, 520, 420, 330, 100, 440, 140), 92, 51, .75, .2) * .9)
for x, y, turn in ((440, 430, -28), (590, 610, 22)):
    c, z = np.cos(np.radians(turn)), np.sin(np.radians(turn)); q = lambda px, py: (x + px * c - py * z, y + px * z + py * c); pic = Image.new("L", (N, N)); d = ImageDraw.Draw(pic); d.polygon([q(38 * np.sin(a) * (1 + .28 * np.cos(a)) , -98 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 50)], fill=230)
    s.wash(INK, blur(np.asarray(pic) / 255.0, 3) * (.45 + .6 * noise(24, 24, int(x))))
s.save("turn")
# Blots: ink that fell on the paper, a question in the middle that the paper leaves open.
for n in range(4):
    r = np.random.default_rng(70 + n); Y, X = np.mgrid[0:N, 0:N].astype(float); ang, rad = np.arctan2(Y - 520, X - 512), np.hypot(X - 512, Y - 520); edge = 285 + sum(r.uniform(10, 34) / k ** .4 * np.sin(k * ang + r.uniform(0, 6)) for k in (2, 3, 5, 7, 11)) + 46 * (noise(14, 14, 80 + n) - .5); blot = smooth(9, -9, rad - edge)
    for _ in range(20): g, l, q = r.uniform(0, 6.28), r.uniform(320, 490), r.uniform(4, 22); blot = np.maximum(blot, smooth(4, -4, np.hypot(X - 512 - np.cos(g) * l, (Y - 520 - np.sin(g) * l)) - q))
    for _ in range(5): g, l = r.uniform(0, 6.28), r.uniform(330, 440); blot = np.maximum(blot, np.minimum(1, stroke([(512 + np.cos(g) * 240, 520 + np.sin(g) * 240), (512 + np.cos(g) * l, 520 + np.sin(g) * l)], 20, 90 + n, .1, .5) * 1.3))
    shade = .56 + .34 * noise(6, 6, 60 + n) + .30 * smooth(40, 0, np.abs(rad - edge + 14))
    mark = np.clip(stroke(arc(512, 420, 108, 100, 190, 395, 60) + [(560, 540), (520, 580), (512, 650)], 52, 61, .05, .03) * 1.6, 0, 1); mark = np.maximum(mark, smooth(5, -5, np.hypot(X - 512, Y - 728) - 32)); s = Sheet(); s.wash(INK, blot * shade * (1 - mark * .94)); s.save(f"blot{n}")
# The movements: where he is, is where red and green behind him make no difference.
for name in ("cut", "thrust", "guard", "kick", "charge"):
    out = Image.new("RGBA", (1600, 1600))
    for i in range(25):
        r, g = (np.asarray(Image.open(f"{SRC}/film_{name}_{i:02}_{c}.png").convert("RGB")) / 255.0 for c in "rg")
        a = np.clip(1 - np.maximum(r[..., 0] - g[..., 0], g[..., 1] - r[..., 1]), 0, 1); c = np.dstack([g[..., 0], r[..., 1], r[..., 2]]) / np.maximum(a, .05)[..., None]
        out.paste(Image.fromarray((np.clip(np.dstack([c, a]), 0, 1) * 255 + .5).astype(np.uint8), "RGBA"), (i % 5 * 320, i // 5 * 320))
    out.save(f"{TEX}/film_{name}.png")
