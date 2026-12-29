"""The keepsake box of the ruined house: red lacquer over black, worn through at the edges, two maple leaves in gold on its lid. Usage: python make_box_textures.py <Assets/Game/Art>
lacquer_box.png, lacquer_box_n.png: above v = .36 the lid from above, front down; below it the wall all the way round, its upper edge up."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX = os.path.join(sys.argv[1], "Textures"); N = 1024; SPLIT = int(N * .64)  # rows from the top that belong to the lid
def noise(cells, seed, octaves=5, stretch=1):
    r, out, total = np.random.default_rng(seed), np.zeros((N, N)), 0
    for o in range(octaves):
        a = r.random((int(cells * 2 ** o) + 3, int(cells * stretch * 2 ** o) + 3)).astype(np.float32); out += np.asarray(Image.fromarray(a).resize((N, N), Image.BICUBIC)) / 2 ** o; total += 2. ** -o
    return out / total
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, t: np.asarray(a) * (1 - t[..., None]) + np.asarray(b) * t[..., None]

Y, X = np.mgrid[0:N, 0:N] + .5
lid = Y < SPLIT
edge = np.where(lid, np.minimum(np.minimum(X, N - X), np.minimum(Y, SPLIT - Y) * 1.0), np.minimum(Y - SPLIT, N - Y) * .9)  # how far from an edge
rough, fine = noise(5, 3), noise(40, 4, 4)

# Gold: a double line along the edges and two leaves with their stems, one half over the other.
S = 2; gold = Image.new("L", (N * S, N * S)); d = ImageDraw.Draw(gold); veins = Image.new("L", (N * S, N * S)); dv = ImageDraw.Draw(veins)
def leaf(cx, cy, size, turn, flat=1.0):
    pts = []; lobes = [(-128, .46), (-84, .74), (-42, .93), (0, 1.08), (42, .93), (84, .74), (128, .46)]
    at = lambda a, r: ((cx + math.sin(math.radians(a + turn)) * r * size) * S, (cy - math.cos(math.radians(a + turn)) * r * size * flat) * S)
    pts.append(at(180, .10))
    for i, (a, r) in enumerate(lobes):
        for da, k in ((-13, .52), (-8.5, .70), (-9.5, .66), (-5, .84), (0, 1), (5, .84), (9.5, .66), (8.5, .70), (13, .52)): pts.append(at(a + da, r * k))
        if i < 6: pts.append(at(a + (lobes[i + 1][0] - a) / 2, .27))
    d.polygon(pts, fill=255)
    for a, r in lobes: dv.line([at(0, 0), at(a, r * .86)], fill=255, width=int(2.6 * S))
    stem = [at(180 + 16 * t * t, .1 + .75 * t) for t in np.linspace(0, 1, 12)]; d.line(stem, fill=255, width=int(6 * S))
leaf(585, 262, 168, 24); leaf(398, 408, 122, -38)
for x, y, s, t in ((790, 480, 40, 70), (215, 190, 34, -100)): leaf(x, y, s, t)
for off, w in ((38, 5), (50, 2)): d.rounded_rectangle([off * S, off * S, (N - off) * S, (SPLIT - off) * S], 46 * S, outline=255, width=w * S)
for y, w in ((SPLIT + 26, 5), (SPLIT + 38, 2), (N - 34, 3)): d.line([(0, y * S), (N * S, y * S)], fill=255, width=w * S)
get = lambda im: np.asarray(im.resize((N, N), Image.LANCZOS)) / 255.
gold, veins = get(gold), get(veins)
gold = gold * (1 - .75 * veins) * smooth(.30, .44, .55 * rough + .45 * fine + .10)  # rubbed off here and there

wear = smooth(.0, 1., 1 - edge / 34) * .9 + smooth(.60, .72, rough) * .55; wear = smooth(.50, .80, wear + (fine - .5) * .9)  # the black below shows
scratch = Image.new("L", (N, N)); ds = ImageDraw.Draw(scratch); r = np.random.default_rng(8)
for _ in range(120): x, y, a, l = r.uniform(0, N), r.uniform(0, N), r.normal(.2, .5), r.uniform(15, 130); ds.line([(x, y), (x + math.cos(a) * l, y + math.sin(a) * l)], fill=int(r.uniform(40, 170)), width=1)
scratch = np.asarray(scratch.filter(ImageFilter.GaussianBlur(.6))) / 255.
dust = smooth(.42, .75, noise(3, 11)) * .30 + .06

rgb = mix((.36, .050, .026), (.50, .085, .040), noise(3, 5, 3)); rgb = mix(rgb, (.045, .026, .022), wear * .92); rgb = mix(rgb, (.80, .56, .22), gold * .95); rgb = mix(rgb, (.46, .30, .20), scratch * .35); rgb = mix(rgb, (.42, .36, .28), dust * .55)
shine = np.clip(.62 - .30 * wear - .45 * dust - .2 * scratch + .08 * gold, .05, 1)
high = gold * .55 - wear * .5 - scratch * .25 + noise(60, 9, 3) * .10
high = sum(np.roll(high, (a, b), (0, 1)) for a in (-1, 0, 1) for b in (-1, 0, 1)) / 9
gy, gx = np.gradient(high); n = np.stack([-gx * 2.2, gy * 2.2, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
out = lambda name, a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f"{TEX}/{name}.png")
out("lacquer_box", np.dstack([rgb, shine])); out("lacquer_box_n", n * .5 + .5)
