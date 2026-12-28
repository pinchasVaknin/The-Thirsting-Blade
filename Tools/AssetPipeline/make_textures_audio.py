"""Generates every tileable texture and sound effect. Usage: python make_textures_audio.py <Assets/Game/Art>"""
import sys, os, wave
import numpy as np
from PIL import Image

ART = sys.argv[1]
TEX, AUD = os.path.join(ART, "Textures"), os.path.join(ART, "Audio")
os.makedirs(TEX, exist_ok=True); os.makedirs(AUD, exist_ok=True)
N = 512
rng = np.random.default_rng(7)

def noise(beta, stretch=(1, 1), seed=0):
    """Tileable spectral noise in 0..1; a higher beta is smoother."""
    r = np.random.default_rng(seed)
    fy, fx = np.meshgrid(np.fft.fftfreq(N) * N * stretch[1], np.fft.fftfreq(N) * N * stretch[0], indexing="ij")
    f = np.hypot(fx, fy); f[0, 0] = 1
    s = np.fft.fft2(r.standard_normal((N, N))) / f ** beta; s[0, 0] = 0
    a = np.fft.ifft2(s).real
    lo, hi = np.percentile(a, [1, 99])
    return np.clip((a - lo) / (hi - lo), 0, 1)

def mix(a, b, t): return np.array(a)[None, None] * (1 - t[..., None]) + np.array(b)[None, None] * t[..., None]

def save(name, rgb, height, strength, smooth):
    """Writes albedo (alpha = smoothness) and an OpenGL normal map."""
    a = np.dstack([np.clip(rgb, 0, 1), np.clip(np.broadcast_to(smooth, (N, N)), 0, 1)])
    Image.fromarray((a * 255).astype(np.uint8), "RGBA").save(f"{TEX}/{name}.png")
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(dx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8), "RGB").save(f"{TEX}/{name}_n.png")

y, x = np.mgrid[0:N, 0:N] / N
big, mid, fine = noise(1.6, seed=1), noise(1.1, seed=2), noise(.5, seed=3)

save("grass", mix((.13, .19, .06), (.33, .37, .13), .55 * mid + .45 * fine) * (.8 + .35 * big[..., None]), .5 * mid + .5 * fine, 5, .08)
peb = np.clip((noise(.9, seed=5) - .68) * 4, 0, 1)
save("dirt", mix((.24, .17, .11), (.45, .35, .24), .6 * big + .4 * fine) * (1 - .15 * peb[..., None]) + .1 * peb[..., None], .4 * mid + .25 * fine + .6 * peb, 6, .12)
leaf = noise(.8, seed=8)
save("forest", mix((.12, .10, .05), (.40, .24, .10), leaf * fine) * (.75 + .5 * mid[..., None]), leaf * .7 + fine * .3, 7, .1)
save("rock", mix((.22, .22, .21), (.50, .49, .46), .6 * mid + .4 * fine) * mix((1, 1, 1), (.72, .82, .58), np.clip(big * 1.6 - .8, 0, 1)), .7 * mid + .3 * fine, 9, .2)
grain = noise(.9, (1, 14), 11); g2 = noise(.6, (1, 40), 12)
save("wood", mix((.10, .06, .035), (.33, .21, .12), .6 * grain + .4 * g2), .6 * grain + .4 * g2, 4, .25)
save("lacquer", mix((.42, .05, .03), (.60, .11, .06), .5 * grain + .5 * big), grain, 1.5, .5)
save("plaster", mix((.72, .67, .57), (.86, .82, .72), .7 * big + .3 * fine), .3 * mid + .3 * fine, 2, .1)
straw, s2 = noise(.7, (14, 1), 14), noise(.4, (40, 1), 15)
save("thatch", mix((.20, .15, .08), (.52, .42, .25), .5 * straw + .5 * s2), .5 * straw + .5 * s2, 8, .05)
weave = .5 + .25 * np.sin(x * 2 * np.pi * 128) + .25 * np.sin(y * 2 * np.pi * 128)
save("fabric", mix((.62, .62, .62), (.95, .95, .95), .45 * weave + .55 * mid), weave * .5 + mid, 2, .08)
bam = np.exp(-((y * 4 % 1 - .5) / .025) ** 2)
save("bamboo", mix((.22, .33, .10), (.45, .55, .20), .6 * noise(1, (1, 10), 17) + .4 * big) * (1 - .5 * bam[..., None]), bam, 5, .45)
grid = np.maximum((np.abs(x * 4 % 1 - .5) > .46), (np.abs(y * 6 % 1 - .5) > .45)).astype(float)
save("shoji", mix((.92, .86, .72), (.13, .08, .05), grid) * (.92 + .1 * fine[..., None]), grid, 4, .1)
wrap = np.abs(((x * 8 + y * 8) % 1) - .5) + np.abs(((x * 8 - y * 8) % 1) - .5)
save("tsuka", mix((.75, .70, .60), (.05, .05, .07), (wrap > .32).astype(float)), wrap, 5, .2)
steel = noise(.8, (1, 30), 19)
save("steel", mix((.60, .62, .65), (.78, .80, .83), steel), steel, .6, .82)
Image.fromarray((np.clip(1 - np.hypot(x - .5, y - .5) * 2, 0, 1)[..., None] ** 1.6 * np.array([0, 0, 0, 255]) + np.array([255, 255, 255, 0])).astype(np.uint8), "RGBA").resize((128, 128)).save(f"{TEX}/soft_dot.png")

# ---- audio ----
SR = 44100
def wav(name, s):
    s = s / (np.abs(s).max() + 1e-9) * .85
    with wave.open(f"{AUD}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s * 32767).astype("<i2").tobytes())
def t(d): return np.arange(int(SR * d)) / SR
def band(d, lo, hi, loop=False):
    n = int(SR * d); f = np.fft.rfftfreq(n, 1 / SR); s = np.fft.rfft(rng.standard_normal(n))
    return np.fft.irfft(s * np.exp(-((np.log(f + 1) - np.log((lo * hi) ** .5)) / np.log((hi / lo) ** .5)) ** 2), n)
for i, base in enumerate((1850, 2130, 1640)):
    k = t(1.1)
    s = sum(a * np.sin(2 * np.pi * base * m * k + rng.random() * 6) * np.exp(-k * d) for m, a, d in ((1, 1, 6), (1.51, .8, 8), (2.27, .7, 11), (3.14, .5, 16), (4.4, .4, 24)))
    wav(f"clash_{i}", s + 3 * band(1.1, 2500, 9000) / 1 * np.exp(-k * 60) * 3)
k = t(1.6); wav("parry", sum(a * np.sin(2 * np.pi * f * k) * np.exp(-k * d) for f, a, d in ((2900, 1, 3.2), (4370, .7, 4), (6120, .4, 6), (1450, .4, 5))))
for i in range(2):
    k = t(.32); wav(f"swing_{i}", band(.32, 500 + 200 * i, 2600) * np.sin(np.pi * k / .32) ** 3)
k = t(.35); wav("hit", band(.35, 120, 900) * np.exp(-k * 18) + .05 * np.sin(2 * np.pi * 85 * k) * np.exp(-k * 14))
for i in range(3):
    k = t(.18); wav(f"step_{i}", band(.18, 160 + 40 * i, 1300) * np.exp(-k * 28) * np.minimum(1, k * 200))
k = t(.7); wav("draw", band(.7, 2500, 8000) * (k / .7) ** 1.5 * np.exp(-np.maximum(0, k - .5) * 25))
k = t(8); wav("wind", band(8, 150, 700) * (1 + .5 * np.sin(2 * np.pi * k / 8) + .3 * np.sin(2 * np.pi * 3 * k / 8)))
# balance lost: a deep drum. decisive cut: a rush of air into the drum. (own random stream, so earlier files stay the same)
rng = np.random.default_rng(77)
def drum(k, pitch): return np.sin(2 * np.pi * (pitch * k + 1.6 * (1 - np.exp(-k * 28)))) * np.exp(-k * 5.5)
k = t(1.1); wav("opened", drum(k, 58) + .10 * band(1.1, 90, 500) / .3 * np.exp(-k * 16))
k = t(1.0); wav("decisive", .8 * drum(k, 74) + .5 * band(1.0, 900, 5000) * np.exp(-((k - .04) / .05) ** 2) * 4)
print("textures and audio done")
# The sword wakes: one heavy beat of a heart, felt more than heard, and the breath under its voice.
k = t(1.6); wav("heartbeat", drum(k, 44) + .75 * np.where(k > .27, drum(np.maximum(0, k - .27), 39), 0))
k = t(3.0); wav("sword_wakes", band(3.0, 60, 260) * np.sin(np.pi * k / 3) ** 2 + .35 * band(3.0, 1800, 4200) * np.sin(np.pi * k / 3) ** 6 * (.6 + .4 * np.sin(2 * np.pi * 5 * k)))
# A plant is torn from the ground; an iron lock springs open and a bamboo door swings.
k = t(.45); wav("pluck", band(.45, 900, 6500) * (np.exp(-((k - .07) / .035) ** 2) + .7 * np.exp(-((k - .19) / .05) ** 2)) + .5 * band(.45, 120, 500) * np.exp(-np.maximum(0, k - .16) * 26) * (k > .16))
k = t(1.5); wav("cage_opens", 1.1 * sum(a * np.sin(2 * np.pi * f * k) * np.exp(-k * d) for f, a, d in ((1850, .5, 34), (3120, .35, 42), (640, .4, 30))) + .35 * np.sign(np.sin(2 * np.pi * (150 * k + 22 * k * k))) * band(1.5, 300, 1500) * np.sin(np.pi * np.clip((k - .35) / .95, 0, 1)) ** 2 + .5 * band(1.5, 150, 900) * np.exp(-np.maximum(0, k - 1.27) * 40) * (k > 1.27))
# The sword drinks: a drop on earth; blood that goes upwards, a breath drawn in through wet teeth; steel that gives way under strain.
k = t(.22); wav("drip", np.sin(2 * np.pi * (520 * k + 2600 * k * k)) * np.exp(-k * 38) + .35 * band(.22, 300, 1800) * np.exp(-k * 60))
k = t(5.2); r = (k / 5.2); wav("blood_rises", (.5 * band(5.2, 90, 420) + .35 * band(5.2, 1500, 5200) * (.55 + .45 * np.sin(2 * np.pi * (3 * k + 1.1 * k * k)))) * r ** 2.2 * np.minimum(1, (1 - r) * 9) + .25 * np.sin(2 * np.pi * (42 * k + 5 * k * k)) * r ** 1.5 * np.minimum(1, (1 - r) * 9))
k = t(.9); wav("steel_breaks", sum(a * np.sin(2 * np.pi * f * k) * np.exp(-k * d) for f, a, d in ((2310, .5, 16), (3870, .4, 22), (5230, .3, 30), (1240, .35, 12), (610, .3, 9))) * np.minimum(1, k * 900) + .9 * band(.9, 1800, 9000) * (np.exp(-k * 70) + .6 * np.exp(-((k - .06) / .012) ** 2) + .4 * np.exp(-((k - .11) / .010) ** 2)) + .5 * drum(k, 62) * np.exp(-k * 6))
# A key turns in an iron lock, the bow springs open, and half a second later it lies on the ground. (own random stream again)
rng = np.random.default_rng(91)
k = t(1.3); wav("lock_opens", .30 * band(1.3, 1500, 5200) * np.exp(-((k - .05) / .05) ** 2) + sum(a * np.sin(2 * np.pi * f * k) * np.exp(-np.maximum(0, k - .16) * d) * (k > .16) for f, a, d in ((1720, .5, 30), (2980, .35, 38), (4410, .2, 46), (560, .4, 26))) + .8 * (k > .68) * (drum(np.maximum(0, k - .68), 70) * .5 + sum(a * np.sin(2 * np.pi * f * k) * np.exp(-np.maximum(0, k - .68) * d) for f, a, d in ((1310, .3, 22), (2210, .2, 30)))) + .30 * (k > .84) * np.sin(2 * np.pi * 1480 * k) * np.exp(-np.maximum(0, k - .84) * 40))
# A heavy wooden gate, and a cry in the night behind it: steel, muffled by snow.
k = t(2.6); wav("gate_opens", .5 * np.sign(np.sin(2 * np.pi * (62 * k + 9 * np.sin(1.7 * k)))) * band(2.6, 180, 900) * np.sin(np.pi * np.clip((k - .3) / 2.1, 0, 1)) + .9 * drum(k, 52) * np.exp(-k * 5) + .7 * band(2.6, 70, 420) * np.exp(-np.maximum(0, k - 2.25) * 22) * (k > 2.25))
# A wooden sword on a body of straw: dull, with a rustle; and on wood. (own random stream again)
rng = np.random.default_rng(117)
k = t(.5); wav("straw_thud", drum(k, 82) * np.exp(-k * 14) + 1.6 * band(.5, 1400, 6000) * np.exp(-((k - .02) / .06) ** 2) + .5 * band(.5, 1800, 7000) * np.exp(-k * 9))
k = t(.4); wav("wood_knock", sum(a * np.sin(2 * np.pi * f * k) * np.exp(-k * d) for f, a, d in ((610, 1, 34), (1130, .7, 44), (1790, .35, 60), (285, .5, 30))) + .8 * band(.4, 900, 5000) * np.exp(-k * 140))
# Dry wood that turns in wood. (own random stream again)
rng = np.random.default_rng(118)
k = t(.55); wav("wood_creak", np.sign(np.sin(2 * np.pi * (74 * k + 26 * k * k + 2.2 * np.sin(9 * k)))) * band(.55, 260, 1500) * np.sin(np.pi * k / .55) ** 1.5 + .35 * band(.55, 700, 3000) * np.exp(-((k - .1) / .02) ** 2))
# A bow of bamboo and wood bends: it rises with small cracks, and is still when the string is fully drawn (.95 s, see Archery.Draws); the string is let go; an arrow in wood or earth. (own random stream again)
rng = np.random.default_rng(141)
k = t(1.0); r = k / .95; wav("bow_bends", (.9 * np.sign(np.sin(2 * np.pi * (30 * k + 62 * k * k))) * band(1.0, 420, 2100) + .30 * np.sin(2 * np.pi * (150 * k + 170 * k * k) + 1.5 * np.sin(2 * np.pi * (30 * k + 62 * k * k))) * r + sum(a * band(1.0, 1100, 4800) * np.exp(-((k - at) / .006) ** 2) for at, a in ((.24, .8), (.49, 1.1), (.70, 1.4), (.86, 1.8)))) * r ** 1.4 * np.clip((.955 - k) / .035, 0, 1))
k = t(.5); wav("bow_string", 1.2 * np.sin(2 * np.pi * (126 * k + 5 * np.exp(-k * 30))) * np.exp(-k * 17) + .7 * np.sin(2 * np.pi * 377 * k) * np.exp(-k * 26) + .9 * band(.5, 700, 4600) * np.exp(-k * 95) + .25 * band(.5, 2200, 7000) * np.exp(-((k - .07) / .05) ** 2))
k = t(.35); wav("arrow_sticks", drum(k, 132) * np.exp(-k * 22) + .8 * band(.35, 700, 3600) * np.exp(-k * 80) + .25 * np.sin(2 * np.pi * 41 * k) * np.sin(2 * np.pi * 310 * k) * np.exp(-k * 13))
