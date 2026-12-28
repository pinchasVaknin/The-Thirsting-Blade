"""The steel of the katana and the cracks of the cursed blade. Usage: python make_sword_textures.py <Assets/Game/Art>
blade.png, blade_n.png: u from guard to point, v from the edge (0) to the back (1).
crack_map.png: the same length, v from the back (0) to 31 mm (1). Red: millimetres to the nearest crack / 8, green: half its width / 1.5,
blue: how far the breaking must have come before it opens (part of the blade), alpha: grit."""
import sys, os
import numpy as np
from PIL import Image

TEX = os.path.join(sys.argv[1], "Textures")
LONG, WIDE = 720.0, 31.0

def noise(w, h, cells_x, cells_y, seed, octaves=4):
    """Smooth value noise, not tiled: a blade has two ends."""
    r, out, total = np.random.default_rng(seed), np.zeros((h, w)), 0
    for o in range(octaves):
        cx, cy = int(cells_x * 2 ** o) + 2, int(cells_y * 2 ** o) + 2
        g = r.random((cy + 1, cx + 1)); y, x = np.linspace(0, cy - 1.001, h), np.linspace(0, cx - 1.001, w)
        iy, ix = y.astype(int), x.astype(int); fy, fx = y - iy, x - ix; fy, fx = (fy * fy * (3 - 2 * fy))[:, None], (fx * fx * (3 - 2 * fx))[None]
        a = g[np.ix_(iy, ix)] * (1 - fx) + g[np.ix_(iy, ix + 1)] * fx; b = g[np.ix_(iy + 1, ix)] * (1 - fx) + g[np.ix_(iy + 1, ix + 1)] * fx
        out += (a * (1 - fy) + b * fy) / 2 ** o; total += 1 / 2 ** o
    return out / total

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def write(name, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f"{TEX}/{name}.png")

def steel():
    w, h = 2048, 256
    v, u = (np.arange(h) + .5)[:, None] / h * np.ones((1, w)), (np.arange(w) + .5)[None] / w * np.ones((h, 1))
    # The temper line: slow waves with small clouds on them, running out into the point.
    line = .27 + .055 * (noise(w, 1, 15, 1, 3, 1) - .5) * 2 + .045 * (noise(w, 1, 60, 1, 4, 2) - .5) * 2
    mist = noise(w, h, 260, 30, 5, 3) - .5
    hard = smooth(.035, -.035, v - line - .05 * mist)
    crest = np.exp(-((v - line - .03 * mist) / .016) ** 2)
    grain = noise(w, h, 26, 26, 6, 5); layers = .5 + .5 * np.sin((v * 34 + grain * 9 + noise(w, h, 9, 4, 8, 2) * 7) * 2 * np.pi) # folded steel
    ridge = .68
    flat = smooth(ridge - .004, ridge + .004, v)
    body = np.array((.36, .39, .44))[None, None] * (.90 + .13 * layers + .10 * (grain - .5))[..., None]
    white = np.array((.80, .82, .84))[None, None] * (.95 + .10 * mist)[..., None]
    polished = np.array((.50, .53, .58))[None, None] * (.98 + .04 * noise(w, h, 6, 90, 9, 2))[..., None]
    rgb = body * (1 - hard[..., None]) + white * hard[..., None]
    rgb = rgb * (1 - .55 * crest[..., None]) + np.array((.97, .98, 1.))[None, None] * .55 * crest[..., None]
    rgb = rgb * (1 - flat[..., None]) + polished * flat[..., None]
    # A groove along the back part, from the collar to three quarters.
    ends = smooth(.02, .035, u) * smooth(.80, .77, u); across = (v - .82) / .045
    groove = ends * smooth(1.15, .85, np.abs(across))
    rgb *= (1 - .55 * groove)[..., None]
    rgb[v < .012] = (.95, .96, .98) # the edge itself
    gloss = (.80 - .20 * hard - .03 * layers) * (1 - flat) + .87 * flat - .12 * groove
    write("blade", np.dstack([rgb, gloss]))
    deep = -groove * 3 + .10 * layers * (1 - flat) * (1 - hard) + .12 * mist * hard
    gy, gx = np.gradient(deep); n = np.dstack([-gx * .6, -gy * .6, np.ones_like(deep)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    write("blade_n", n * .5 + .5)

def cracks():
    w, h = 4096, 256; r = np.random.default_rng(23)
    x, y = (np.arange(w) + .5) / w * LONG, (np.arange(h) + .5) / h * WIDE
    pieces = [] # ax, ay, bx, by, half width at a, at b, opens at a, at b
    def wide(at): return .95 * (1 - at / LONG) ** 1.1 + .12
    def branch(px, py, angle, length, half, opens, depth):
        done = 0
        while done < length:
            step = min(r.uniform(3, 11), length - done + .5); angle += r.uniform(-.55, .55)
            qx, qy = px + np.cos(angle) * step, py + np.sin(angle) * step * .8
            a, b = half * (1 - done / length) + .04, half * (1 - min(1, (done + step) / length)) + .03
            o = opens + step / 520; pieces.append((px, py, qx, qy, a, b, opens, o))
            if depth and r.random() < .42: branch(qx, qy, angle + r.choice((-1, 1)) * r.uniform(.5, 1.2), length * r.uniform(.25, .5), b * .75, o, depth - 1)
            px, py, opens, done = qx, qy, o, done + step
            if not 0 < py < WIDE or px < 0: return
    px, py, up = 0., 13., 1
    while px < 640:
        qx = px + r.uniform(5, 19); qy = np.clip(py + up * r.uniform(1.5, 7), 5, 21); up = -up if r.random() < .72 else up
        if qy in (5, 21): up = -up
        o = px / LONG; pieces.append((px, py, qx, qy, wide(px), wide(qx), o, qx / LONG))
        if r.random() < .80 - .35 * px / LONG:
            side = 1 if qy < 13 else -1
            if r.random() < .3: side = -side
            branch(qx, qy, side * r.uniform(.35, 1.15), r.uniform(12, 52) * (1.15 - .6 * qx / LONG), wide(qx) * .62, qx / LONG + .015, 2)
        px, py = qx, qy
    jag = (noise(w, h, 420, 22, 31, 2) - .5) * .5
    best, dist, half, opens = np.full((h, w), 99.), np.full((h, w), 8.), np.zeros((h, w)), np.ones((h, w))
    for ax, ay, bx, by, wa, wb, oa, ob in pieces:
        i0, i1 = np.searchsorted(x, (min(ax, bx) - 9, max(ax, bx) + 9)); j0, j1 = np.searchsorted(y, (min(ay, by) - 9, max(ay, by) + 9))
        if i0 == i1 or j0 == j1: continue
        X, Y = np.meshgrid(x[i0:i1], y[j0:j1]); dx, dy = bx - ax, by - ay
        t = np.clip(((X - ax) * dx + (Y - ay) * dy) / (dx * dx + dy * dy), 0, 1); d = np.hypot(X - ax - t * dx, Y - ay - t * dy); hw = wa + (wb - wa) * t
        box = (slice(j0, j1), slice(i0, i1)); near = d - hw < best[box]
        best[box] = np.where(near, d - hw, best[box]); dist[box] = np.where(near, d, dist[box]); half[box] = np.where(near, hw, half[box]); opens[box] = np.where(near, oa + (ob - oa) * t, opens[box])
    dist = np.clip(dist + jag * smooth(0, 1.2, dist + .5), 0, 8)
    write("crack_map", np.dstack([dist / 8, half / 1.5, opens, noise(w, h, 300, 20, 41, 3)]))
    print("pieces of crack", len(pieces))

steel(); cracks()
