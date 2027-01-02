"""Draws what houses are built of: old timber, floor boards, earthen wall, reed thatch (its slope and its cut edge), a tatami mat, paper, a scroll, split shingles and roof tiles.
All repeat without a seam, except the mat and the scroll, which are whole things. Usage: python make_house_textures.py <Assets/Game/Art>"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX = f"{sys.argv[1]}/Textures"; N = 1024
y, x = np.mgrid[0:N, 0:N] / N

def noise(beta, stretch=(1, 1), seed=0):
    """Repeating noise in 0..1; a higher beta is smoother, stretch draws it out."""
    r = np.random.default_rng(seed); fy, fx = np.meshgrid(np.fft.fftfreq(N) * N * stretch[1], np.fft.fftfreq(N) * N * stretch[0], indexing="ij"); f = np.hypot(fx, fy); f[0, 0] = 1
    a = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) / f ** beta).real; lo, hi = np.percentile(a, [1, 99]); return np.clip((a - lo) / (hi - lo), 0, 1)

mix = lambda a, b, t: np.array(a) * (1 - t[..., None]) + np.array(b) * t[..., None]
step = lambda a, b, t: (lambda k: k * k * (3 - 2 * k))(np.clip((t - a) / (b - a), 0, 1))

def save(name, rgb, height, strength, smooth):
    """Colour (alpha: how smooth) and a normal map."""
    Image.fromarray((np.dstack([rgb, np.broadcast_to(smooth, (N, N))]).clip(0, 1) * 255).astype(np.uint8), "RGBA").save(f"{TEX}/{name}.png")
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength; dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(dx)]); n /= np.linalg.norm(n, axis=2, keepdims=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8), "RGB").save(f"{TEX}/{name}_n.png")

def strokes(count, length, width, seed, tilt=.1, upright=True):
    """Many short lines, wrapped round the edges: straw. Returns how light each point is, 0 where there is none."""
    r = np.random.default_rng(seed); im = Image.new("F", (N, N), 0); d = ImageDraw.Draw(im)
    for px, py, ln, a, tone in zip(r.random(count) * N, r.random(count) * N, r.uniform(.5, 1, count) * length, r.normal(0, tilt, count), r.uniform(.25, 1, count)):
        ex, ey = (np.sin(a) * ln, np.cos(a) * ln) if upright else (np.cos(a) * ln, np.sin(a) * ln)
        for ox in (0, -N, N):
            for oy in (0, -N): d.line([(px + ox, py + oy), (px + ex + ox, py + ey + oy)], fill=float(tone), width=width)
    return np.asarray(im)

def grain(seed, rings):
    """Growth rings of a sawn board, drawn out along it, with fine fibres."""
    bend = noise(1.7, (1, 5), seed) * rings + noise(1.2, (1, 14), seed + 1) * 1.2; ring = (bend % 1) ** 1.6; return ring, noise(.55, (1, 45), seed + 2)

# timber: a beam that has seen a hundred winters: silvered fibres, dark rings, thin cracks along it
ring, fibre = grain(1, 9); worn = noise(1.6, (1, 2), 5); crack = step(.90, .985, noise(.95, (1, 22), 6)) * step(.45, .75, noise(1.4, (1, 2), 7))
k = .45 * ring + .55 * fibre
save("timber", mix((.155, .105, .070), (.43, .325, .235), k) * (.78 + .4 * worn[..., None]) * (1 - .75 * crack[..., None]), k * .6 - crack * 1.3, 5, .10 + .12 * fibre)

# boards: five planks side by side, each cut from another tree
p = x * 5; who = np.floor(p).astype(int) % 5; edge = np.minimum(p % 1, 1 - p % 1); rgb = np.zeros((N, N, 3)); h = np.zeros((N, N))
for i, tone in enumerate((1.0, .84, 1.1, .92, 1.04)):
    ring, fibre = grain(20 + i * 5, 5 + i); k = .5 * ring + .5 * fibre; me = who == i
    rgb[me] = (mix((.20, .125, .075), (.46, .32, .205), k) * tone)[me]; h[me] = (k * .35 + tone * .3)[me]
gap = 1 - step(.012, .040, edge); save("boards", rgb * (1 - .88 * gap[..., None]) * (.86 + .22 * noise(1.5, seed=60)[..., None]), h - gap * 2.2, 4.5, (.34 + .14 * noise(1.3, seed=61)) * (1 - gap))

# clay: earth and chopped straw smoothed by hand, a few hairline cracks
cloud, mid, fine = noise(1.7, seed=70), noise(1.15, seed=71), noise(.45, seed=72); straw = strokes(1500, 34, 2, 73, 1.6); has = (straw > 0) * step(.25, .7, noise(1.1, seed=74))
c = noise(1.35, seed=75); hair = (1 - step(.0, .006, np.abs(c - .5))) * step(.55, .8, noise(1.5, seed=76))
save("clay", (mix((.52, .405, .27), (.70, .585, .43), .5 * cloud + .3 * mid + .2 * fine) * (1 - .35 * hair[..., None])) * (1 - .5 * has[..., None]) + (np.array((.78, .66, .44)) * (.6 + .4 * straw[..., None])) * .5 * has[..., None], .5 * mid + .22 * fine + .25 * has - .5 * hair, 3.5, .06)

# thatch, the slope: reeds running down the roof (down the picture), laid in courses, gone grey
long = strokes(5200, 210, 3, 80, .045); under = strokes(5200, 260, 4, 81, .06) * .6; reed = np.where(long > 0, long, under); clump = noise(1.2, (1, 5), 82); old = noise(1.7, seed=83)
course = (y * 4 + (noise(1.4, (1, 1), 84) - .5) * .35) % 1; lip = step(.80, 1, course)
k = np.clip(.62 * reed + .38 * clump, 0, 1)
save("thatch_slope", mix(mix((.115, .092, .062), (.47, .39, .27), k), mix((.13, .12, .10), (.46, .43, .37), k), old) * (1 - .20 * lip[..., None]), reed * .8 + clump * .7 + course * .2, 4.5, .04)

# thatch, the cut edge: thousands of reed ends in layers
r = np.random.default_rng(90); im = Image.new("RGB", (N, N), (38, 29, 18)); d = ImageDraw.Draw(im); hi = Image.new("F", (N, N), 0); dh = ImageDraw.Draw(hi)
for _ in range(15000):
    px, py = r.random(2) * N; s = r.uniform(3.2, 6.5); t = r.uniform(.55, 1.1) * (.72 + .28 * np.sin(py / N * 2 * np.pi * 5)); col = tuple(int(v * t) for v in ((176, 142, 90) if r.random() < .75 else (128, 108, 78)))
    for ox in (0, -N, N):
        for oy in (0, -N, N):
            if -9 < px + ox < N + 9 and -9 < py + oy < N + 9:
                b = [px + ox - s, py + oy - s * .8, px + ox + s, py + oy + s * .8]; d.ellipse(b, fill=col, outline=(46, 34, 20)); dh.ellipse(b, fill=float(t)); d.ellipse([px + ox - s * .3, py + oy - s * .25, px + ox + s * .3, py + oy + s * .25], fill=tuple(int(v * .45) for v in col))
save("thatch_cut", np.asarray(im.filter(ImageFilter.GaussianBlur(.7))) / 255., np.asarray(hi) * .8, 3, .05)

# tatami: one mat, woven rush with a dark cloth border along its long sides
rows = .5 + .5 * np.sin(y * 2 * np.pi * 180); knots = .5 + .5 * np.sin(x * 2 * np.pi * 64); rush = noise(.5, (30, 1), 100); wear = noise(1.6, seed=101); hem = np.maximum(1 - step(.036, .040, x), step(.960, .964, x))
weave = .5 + .5 * np.sin((x + y) * 2 * np.pi * 96) * np.sin((x - y) * 2 * np.pi * 96)
save("tatami", mix(mix((.46, .42, .24), (.66, .60, .37), .35 * rows + .45 * rush + .2 * knots) * (.86 + .22 * wear[..., None]), mix((.035, .05, .045), (.09, .12, .10), weave), hem), (.5 * rows + .4 * knots) * (1 - hem) + hem * (1.2 + .3 * weave), 1.6, .22 * (1 - hem))

# washi: paper with long fibres in it
fib = noise(.75, (3, 1), 110) * .5 + noise(.75, (1, 3), 111) * .5; hairs = strokes(420, 90, 1, 112, 1.6)
save("washi", mix((.80, .745, .63), (.90, .855, .755), fib) + .05 * hairs[..., None], fib * .4, 1, .08)

# scroll: one circle in one stroke of the brush, on paper framed with cloth
paper = np.asarray(Image.open(f"{TEX}/washi.png").convert("RGB")) / 255.; X, Y = (x - .5) * 1.0, (y - .46) * 2.4; far = np.hypot(X, Y); turn = (np.arctan2(Y, X) / (2 * np.pi) + .30) % 1
wide = .055 * (1 - .75 * turn) * (turn < .94); dry = noise(.8, (1, 1), 120); ink = step(1.0, .7, np.abs(far - .27 - .02 * np.sin(turn * 9)) / np.maximum(wide, 1e-4)) * np.clip(1.25 - turn * .9 * (dry > .45), 0, 1); ink[wide == 0] = 0
seal = ((np.abs(X - .24) < .035) & (np.abs(Y - .72) < .035)).astype(float); frame = ((x < .1) | (x > .9) | (y < .16) | (y > .86)).astype(float)
save("scroll", mix(mix(mix((1, 1, 1), (.05, .05, .06), ink) * paper, (.55, .10, .07), seal), mix((.13, .17, .20), (.20, .25, .27), noise(.6, seed=121)), frame), frame * .3, 2, .08)

# shingles: split boards in three courses, silver with age
c = y * 3; row = np.floor(c).astype(int) % 3; p = x * 9 + np.array([0, .45, .2])[row] + (noise(1.6, seed=130) - .5) * .12; col = np.floor(p).astype(int) % 9; tone = np.random.default_rng(131).uniform(.72, 1.18, (3, 9))[row, col]
ring, fibre = grain(132, 8); k = .4 * ring + .6 * fibre; end = c % 1; gap = 1 - step(.02, .07, np.minimum(p % 1, 1 - p % 1)); under = 1 - step(0, .10, end)  # the lower end of the course above throws a shadow
save("shingles", mix(mix((.17, .15, .125), (.43, .40, .355), k), mix((.16, .13, .10), (.38, .30, .22), k), noise(1.5, seed=136)) * tone[..., None] * (1 - .75 * gap[..., None]) * (1 - .6 * under[..., None]), k * .4 - gap * 1.6 + end * 1.4, 4, .12)

# tiles: four by four pantiles, each a hollow and a roll, one course over the other
u, v = x * 4 % 1, y * 4 % 1; wave = np.where(u < .68, -np.sin(np.pi * u / .68) * .45, np.sin(np.pi * (u - .68) / .32)); tone = np.random.default_rng(140).uniform(.82, 1.12, (4, 4))[np.floor(y * 4).astype(int) % 4, np.floor(x * 4).astype(int) % 4]; under = 1 - step(0, .16, v)
save("roof_tiles", mix((.155, .165, .18), (.30, .315, .335), .5 * noise(1.2, seed=141) + .3 * noise(.5, seed=142) + .2 * (wave * .5 + .5)) * tone[..., None] * (1 - .62 * under[..., None]) * (.72 + .28 * step(-.5, .3, wave))[..., None], wave * 3 + v * 2, 1.1, .38 + .12 * noise(1.3, seed=143))

# castle_stone: four metres of a castle wall: big split stones laid without mortar, small ones wedged into the joints
r = np.random.default_rng(150); rows, cols = 7, 6; pts = np.array([((c + .5 * (q % 2) + r.uniform(-.26, .26)) / cols % 1, (q + .5 + r.uniform(-.24, .24)) / rows) for q in range(rows + 1 - rows % 2 * 0) for c in range(cols) if q < rows])
wx, wy = (noise(2.3, seed=151) - .5) * .035, (noise(2.3, seed=152) - .5) * .035; d1, d2, who = np.full((N, N), 9.), np.full((N, N), 9.), np.zeros((N, N), int)
for i, (px, py) in enumerate(pts):
    dx, dy = (x + wx - px + .5) % 1 - .5, (y + wy - py + .5) % 1 - .5; d = (np.abs(dx * cols * .92) ** 3 + np.abs(dy * rows) ** 3) ** (1 / 3); near = d < d1; d2 = np.where(near, d1, np.minimum(d2, d)); who[near] = i; d1 = np.where(near, d, d1)
edge = d2 - d1; joint = 1 - step(.03, .13, edge); tone = r.uniform(.74, 1.16, len(pts))[who]; warm = r.uniform(0, 1, len(pts))[who]; rough, fine = noise(1.25, seed=153), noise(.5, seed=154); chips = step(.35, .75, noise(.9, seed=155)) * joint
rgb = mix(mix((.25, .255, .25), (.52, .52, .50), .6 * rough + .4 * fine), mix((.27, .24, .20), (.55, .49, .41), .6 * rough + .4 * fine), warm) * tone[..., None]; rain = noise(1.5, (1, 6), 156)
# In centimetres, for alpha holds the height here (Built.shader, _RELIEF): every stone bulges, leans a little its own way and stands out more or less than the next.
lean = r.normal(0, 1, (2, len(pts))); out = r.uniform(-1, 1, len(pts)); px, py = pts[who].transpose(2, 0, 1)
dx, dy = (x + wx - px + .5) % 1 - .5, (y + wy - py + .5) % 1 - .5
deep = step(.02, .22, edge) * (7.0 + 1.1 * out[who] + 21 * (lean[0][who] * dx + lean[1][who] * dy)) + 3.2 * step(.1, .75, edge) + 1.5 * rough + .22 * fine + .9 * chips
soft = np.exp(-2 * (np.pi * 2.2) ** 2 * (np.fft.fftfreq(N)[:, None] ** 2 + np.fft.fftfreq(N)[None] ** 2)); deep = np.fft.ifft2(np.fft.fft2(deep) * soft).real # or the rims look like fur
deep = (deep - deep.min()) / (deep.max() - deep.min()); HIGH = 11.
save("castle_stone", rgb * (.80 + .28 * rain[..., None]) * (1 - .72 * (joint * (1 - .55 * chips))[..., None]), deep * HIGH, N / 800 * 1.25, deep)
