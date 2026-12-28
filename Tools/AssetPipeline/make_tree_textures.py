"""Draws what trees are made of: sprays of needles and maple leaves (four on a picture, each growing up from the middle of its lower edge) and bark.
Usage: python make_tree_textures.py <Assets/Game/Art>"""
import os, sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX = f"{sys.argv[1]}/Textures"
CELL, FINE = 512, 3  # a spray in pixels; drawn three times finer

def shade(c, k): return tuple(int(max(0, min(255, x * k))) for x in c) + (255,)

def along(p, a, d): return p[0] + math.sin(a) * d, p[1] - math.cos(a) * d

def twig(draw, p, a, length, width, colour, bend=0.0, steps=8):
    """A bent line; returns the points and directions on it."""
    out = [(p, a)]
    for i in range(steps):
        q = along(p, a, length / steps); w = max(1, width * (1 - .7 * i / steps))
        draw.line([p, q], fill=colour, width=int(w)); p = q; a += bend / steps; out.append((p, a))
    return out

def needles(draw, p, a, size, rng, tone):
    """A tuft: stiff needles in all directions but backwards, the far ones dark, the near ones light."""
    n = 32  # few and strong: from afar each tuft must still read as a star
    for i in range(n):
        near = i / n; turn = rng.gauss(0, .80); ln = size * rng.uniform(.75, 1.05) * (1 - .22 * abs(turn))
        c = rng.choice([(62, 92, 48), (74, 104, 52), (54, 84, 50), (92, 116, 56)])
        tip = along(p, a + turn, ln); w = CELL * FINE * .0085
        side = (math.cos(a + turn) * w / 2, math.sin(a + turn) * w / 2)
        draw.polygon([(p[0] - side[0], p[1] - side[1]), (p[0] + side[0], p[1] + side[1]), (tip[0] + side[0] * .45, tip[1] + side[1] * .45), (tip[0] - side[0] * .45, tip[1] - side[1] * .45)], fill=shade(c, tone * (.55 + .65 * near)))

def pine_spray(rng):
    s = CELL * FINE; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); bark = (84, 66, 48, 255); tufts = []
    main = twig(d, (s * .5, s), rng.uniform(-.08, .08), s * .72, s * .016, bark, rng.uniform(-.25, .25), 10)
    for i, side in ((2, -1), (3, 1), (5, -1), (6, 1), (8, -1)):
        p, a = main[i]; end = twig(d, p, a + side * rng.uniform(.75, 1.0), s * (.33 - .022 * i) * rng.uniform(.9, 1.1), s * .010, bark, -side * .5, 5)
        tufts += [(end[2], .8), (end[-1], 1)]
    tufts += [(main[4], .72), (main[6], .8), (main[8], .9), (main[-1], 1.05)]
    for (p, a), tone in sorted(tufts, key=lambda t: t[1]): needles(d, p, a, s * .175, rng, tone)
    return im

def maple_leaf(draw, p, a, size, colour, rng):
    """Seven pointed fingers."""
    lobes = [(-2.15, .40), (-1.38, .70), (-.67, .92), (0, 1.0), (.67, .92), (1.38, .70), (2.15, .40)]; pts = []; thin = rng.uniform(.75, 1)
    at = lambda t, r: (p[0] + math.sin(a) * math.cos(t) * r * size + math.cos(a) * math.sin(t) * r * size * thin, p[1] - math.cos(a) * math.cos(t) * r * size + math.sin(a) * math.sin(t) * r * size * thin)
    for i, (t, r) in enumerate(lobes):
        pts += [at(t - .17, r * .60), at(t, r), at(t + .17, r * .60)]
        if i < 6: pts.append(at((t + lobes[i + 1][0]) / 2, .30))
    pts.append(at(math.pi, .06)); draw.polygon(pts, fill=shade(colour, 1))
    for t, r in lobes: draw.line([p, at(t, r * .85)], fill=shade(colour, .78), width=max(1, int(size * .022)))
    draw.line([p, at(math.pi, .45)], fill=shade((110, 40, 28), 1), width=max(1, int(size * .03)))

def maple_spray(rng):
    s = CELL * FINE; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); bark = (92, 66, 54, 255); leaves = []
    main = twig(d, (s * .5, s), rng.uniform(-.1, .1), s * .76, s * .012, bark, rng.uniform(-.3, .3), 12)
    for i in range(2, 12, 2):
        for side in (-1, 1):
            p, a = main[i]; end = twig(d, p, a + side * rng.uniform(.75, 1.05), s * (.36 - .020 * i) * rng.uniform(.85, 1.1), s * .007, bark, -side * .4, 6)
            leaves += [(end[k], a + side * rng.uniform(.3, 1.5)) for k in (2, 4, 6)]
    leaves += [(main[k], main[k][1] + rng.uniform(-1.3, 1.3)) for k in (3, 5, 7, 9, 11, 12)]; rng.shuffle(leaves)
    for k, ((p, _), a) in enumerate(leaves):
        c = rng.choice([(196, 52, 26), (212, 72, 28), (178, 36, 24), (224, 100, 36), (160, 30, 26)]); near = k / len(leaves)
        maple_leaf(d, p, a, s * rng.uniform(.085, .115), tuple(x * (.62 + .45 * near) for x in c), rng)
    return im

def cedar_spray(rng):
    """Cords, not fans: every twig is wrapped in short awls that bend towards its tip."""
    s = CELL * FINE; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); cords = []
    main = twig(d, (s * .5, s), rng.uniform(-.06, .06), s * .80, s * .014, (78, 62, 40, 255), rng.uniform(-.2, .2), 14); cords.append((main[2:], 1.05))
    for i in range(1, 14):
        for side in (-1, 1):
            p, a = main[i]; long = s * (.40 - .018 * i) * rng.uniform(.8, 1.12); cord = twig(d, p, a + side * rng.uniform(.75, 1.0), long, s * .008, (70, 72, 40, 255), -side * rng.uniform(.4, .8), 9); cords.append((cord, rng.uniform(.62, 1)))
            if i < 9: q, b = cord[4]; cords.append((twig(d, q, b + side * .6, long * .45, s * .006, (70, 72, 40, 255), -side * .5, 5), rng.uniform(.6, .95)))
    rng.shuffle(cords); cords.sort(key=lambda c: c[1])
    for cord, tone in cords:
        for (p, a), (q, _) in zip(cord, cord[1:]):
            for k in range(5):
                o = (p[0] + (q[0] - p[0]) * k / 5, p[1] + (q[1] - p[1]) * k / 5)
                for side in (-1, 1):
                    tip = along(o, a + side * rng.uniform(.35, .75), s * rng.uniform(.026, .036)); w = s * .0042; c = rng.choice([(44, 78, 42), (54, 88, 44), (38, 70, 44), (70, 98, 48)])
                    d.polygon([(o[0] - math.cos(a) * w, o[1] - math.sin(a) * w), (o[0] + math.cos(a) * w, o[1] + math.sin(a) * w), tip], fill=shade(c, tone * rng.uniform(.85, 1.1)))
    return im

def fern_spray(rng):
    """One frond, from the foot to the tip."""
    s = CELL * FINE; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); n = 26; tone = rng.uniform(.85, 1.1)
    main = twig(d, (s * .5, s), 0, s * .96, s * .012, (96, 84, 44, 255), rng.uniform(-.06, .06), n)
    for i in range(3, n):
        t = i / n; long = s * .33 * min(1, (t - .05) * 4.2) * (1 - t) ** .62 + s * .008
        for side in (-1, 1):
            p, a = main[i]; b = a + side * rng.uniform(1.12, 1.24); c = shade(rng.choice([(62, 98, 40), (74, 112, 44), (54, 90, 42)]), tone * rng.uniform(.88, 1.12)); pinna = twig(d, p, b, long, s * .008, c, -side * .25, 9)
            for k, (q, e) in enumerate(pinna[:-1]):
                small = s * .023 * (1 - k / 10) * min(1, long / (s * .10)) + s * .002; w = s * .0105
                for way in (-1, 1):
                    tip = along(q, e + way * 1.05, small); d.polygon([along(q, e, -w), along(q, e, w), tip], fill=c)
    return im

def sheet(name, spray, seed):
    rng = random.Random(seed); out = Image.new("RGBA", (CELL * 2, CELL * 2))
    for k in range(4):
        im = spray(rng); a = np.asarray(im).astype(np.float32); m = a[..., 3:] / 255  # colours are averaged by how much leaf there is, so no dark rim appears
        small = lambda x: x.reshape(CELL, FINE, CELL, FINE, -1).mean((1, 3))
        cover = small(m); rgb = small(a[..., :3] * m) / np.maximum(cover, 1e-4); mean = (a[..., :3] * m).sum((0, 1)) / m.sum()
        rgb = np.where(cover > .02, rgb, mean)
        cell = np.dstack([rgb, cover * 255]); edge = np.ones((CELL, CELL)); edge[:3] = 0; edge[:, :3] = 0; edge[:, -3:] = 0; cell[..., 3] *= edge  # sprays must not touch their neighbours
        out.paste(Image.fromarray(cell.clip(0, 255).astype(np.uint8), "RGBA"), ((k % 2) * CELL, (k // 2) * CELL))
    out.save(f"{TEX}/{name}.png"); print(name, "leaf share", round(float((np.asarray(out)[..., 3] > 100).mean()), 2))

# ---------------------------------------------------------------- bark, tileable
N = 512
def noise(beta, stretch=(1, 1), seed=0):
    r = np.random.default_rng(seed); fy, fx = np.meshgrid(np.fft.fftfreq(N) * N * stretch[1], np.fft.fftfreq(N) * N * stretch[0], indexing="ij"); f = np.hypot(fx, fy); f[0, 0] = 1
    a = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) / f ** beta).real; lo, hi = np.percentile(a, [1, 99]); return np.clip((a - lo) / (hi - lo), 0, 1)

def plates(count, tall, seed):
    """Distance to the crack between two plates of bark, and a number for every plate."""
    r = np.random.default_rng(seed); pts = r.random((count, 2)); y, x = np.mgrid[0:N, 0:N] / N
    x = x + (noise(1.5, seed=seed + 1) - .5) * .05; y = y + (noise(1.5, seed=seed + 2) - .5) * .08; first = np.full((N, N), 9.0); second = first.copy(); who = np.zeros((N, N), int)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(x - px) % 1; dy = np.abs(y - py) % 1; e = np.hypot(np.minimum(dx, 1 - dx) * tall, np.minimum(dy, 1 - dy))
        closer = e < first; second = np.where(closer, first, np.minimum(second, e)); who = np.where(closer, i, who); first = np.where(closer, e, first)
    return second - first, r.random(count)[who]

def bark(name, rgb, height, strength, smooth):
    Image.fromarray((np.dstack([rgb, np.full((N, N), smooth)]).clip(0, 1) * 255).astype(np.uint8), "RGBA").save(f"{TEX}/{name}.png")
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength; dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(dx)]); n /= np.linalg.norm(n, axis=2, keepdims=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8), "RGB").save(f"{TEX}/{name}_n.png")

mix = lambda a, b, t: np.array(a) * (1 - t[..., None]) + np.array(b) * t[..., None]
sheet("spray_pine", pine_spray, 3); sheet("spray_maple", maple_spray, 8); sheet("spray_cedar", cedar_spray, 21); sheet("spray_fern", fern_spray, 6)
gap, each = plates(70, 2.0, 5); plate = np.clip(gap / .055, 0, 1) ** .6; grain = noise(.9, (1, 3), 11)
bark("bark_pine", mix((.09, .065, .05), (.36, .27, .21), plate * (.55 + .45 * grain)) * (.8 + .35 * each[..., None]), plate * (.8 + .2 * each) + .25 * grain, 6, .12)
streak = noise(1.1, (1, 6), 21); patch = noise(1.7, seed=22)
bark("bark_maple", mix((.20, .17, .145), (.40, .36, .31), .6 * streak + .4 * patch), streak * .7 + .3 * noise(.6, seed=23), 3.5, .15)
# Cedar: long red-brown strips that peel off upwards and downwards, grey where the weather has been at them.
strip = np.clip(.5 + (noise(.75, (.22, 8), 31) - .5) * 1.7, 0, 1); hair = noise(.7, (.5, 9), 37); old = noise(1.6, (1, 1.6), 41)
bark("bark_cedar", mix(mix((.13, .075, .05), (.42, .27, .18), strip * (.6 + .4 * hair)), (.40, .36, .31), np.clip(old * 1.2 - .6, 0, 1) * strip * .55), strip * .8 + .3 * hair, 5, .08)
# The ripples of the stream: only their slopes are used.
wave = noise(2.3, (1.6, .8), 51) * .8 + noise(1.8, (1, 1), 52) * .2
bark("ripples", np.full((N, N, 3), .5), wave, 5, 1); os.remove(f"{TEX}/ripples.png")
