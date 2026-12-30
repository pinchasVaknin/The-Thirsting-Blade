"""Sounds of the riding horse: hooves on earth, a snort, the whistle that calls it, linen that is wound round its leg.   python make_horse_sounds.py <Audio folder>"""
import sys, wave
import numpy as np

OUT, SR = sys.argv[1], 44100
rng = np.random.default_rng(311)

def wav(name, s, loud=.85):
    s = s / (np.abs(s).max() + 1e-9) * loud
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s * 32767).astype("<i2").tobytes())

def t(d): return np.arange(int(SR * d)) / SR
def band(d, lo, hi):
    n = int(SR * d); f = np.fft.rfftfreq(n, 1 / SR); s = np.fft.rfft(rng.standard_normal(n))
    s = np.fft.irfft(s * np.exp(-((np.log(f + 1) - np.log((lo * hi) ** .5)) / np.log((hi / lo) ** .5)) ** 2), n)
    return s / np.abs(s).max()

# Earth: a dull weight, the hollow of the hoof, a few crumbs that fly after it.
for i, pitch in enumerate((78, 86, 72, 92)):
    k = t(.26)
    weight = np.sin(2 * np.pi * (pitch * k + 1.1 * (1 - np.exp(-k * 45)))) * np.exp(-k * 26)
    hollow = .32 * np.sin(2 * np.pi * (pitch * 4.3) * k) * np.exp(-k * 60)
    wav(f"hoof_{i}", weight + hollow + .55 * band(.26, 220, 1500) * np.exp(-k * 48) + .14 * band(.26, 1500, 5000) * np.exp(-((k - .05) / .03) ** 2))

# A horse blows through its nose: air that flutters, slower and slower.
k = t(.95); flutter = .55 + .45 * np.sin(2 * np.pi * (27 * k - 7 * k * k))
wav("horse_blow", band(.95, 260, 2600) * flutter * np.clip(k / .05, 0, 1) * np.exp(-np.maximum(0, k - .25) * 4.2) + .25 * band(.95, 90, 260) * flutter * np.exp(-k * 4), .7)

# Two fingers: short and rising, then long, up and down again.
k = t(.95)
pitch = np.where(k < .24, 1750 + 2600 * k, np.where(k < .30, 0, 1900 + 900 * np.sin(np.pi * np.clip((k - .30) / .60, 0, 1)) ** 1.3))
loud = np.clip(k / .02, 0, 1) * np.clip((.24 - k) / .03, 0, 1) + np.clip((k - .30) / .03, 0, 1) * np.clip((.92 - k) / .16, 0, 1)
phase = 2 * np.pi * np.cumsum(pitch * (1 + .004 * np.sin(2 * np.pi * 6 * k))) / SR
wav("whistle", (np.sin(phase) + .10 * np.sin(2 * phase) + .10 * band(.95, 1600, 4200)) * loud, .6)

# Linen drawn off its roll and pulled tight: a long soft rub, then a short one.
k = t(.85); weave = 1 + .35 * np.sin(2 * np.pi * (46 * k + 20 * k * k))
wav("cloth_winds", band(.85, 900, 5200) * weave * (np.exp(-((k - .26) / .14) ** 2) + .8 * np.exp(-((k - .66) / .05) ** 2)) + .3 * band(.85, 180, 600) * np.exp(-((k - .64) / .05) ** 2), .45)

# Paper that burns, for the scroll: a low breath and many small cracks. Its end goes over into its beginning.
n = int(SR * 3.0); s = .30 * band(3.0, 70, 420) * (1 + .5 * np.sin(2 * np.pi * np.arange(n) / n * 5)) + .10 * band(3.0, 900, 5000)
for _ in range(150):
    d = rng.uniform(.002, .018); a = int(rng.uniform(0, n)); c = band(.05, *((1200, 7000) if rng.random() < .7 else (400, 2200))) * np.exp(-t(.05) / d) * rng.uniform(.1, 1) ** 2
    s[(a + np.arange(len(c))) % n] += c
wav("paper_burns", s, .6)

# Steel that grows hot: a deep roar that boils, hissing gas. It goes round without a seam.
n = int(SR * 2.4); k = np.arange(n) / SR; turn = 2 * np.pi * k / 2.4
s = .8 * band(2.4, 38, 150) * (1 + .5 * np.sin(turn * 7)) + .30 * band(2.4, 160, 620) * (1 + .7 * np.sin(turn * 17 + 2 * np.sin(turn * 3))) + .10 * band(2.4, 2600, 9000) * (1 + .4 * np.sin(turn * 4)) + .16 * np.sin(turn * 132) * (1 + .3 * np.sin(turn * 5))
for _ in range(46):
    a = int(rng.uniform(0, n)); d = rng.uniform(.03, .09); m = int(SR * d); p = rng.uniform(70, 190); b = np.sin(2 * np.pi * np.cumsum(np.linspace(p, p * 2.1, m)) / SR) * np.sin(np.pi * np.arange(m) / m) ** 2 * rng.uniform(.1, .5)
    s[(a + np.arange(m)) % n] += b
wav("steel_burns", s, .75)
k = t(.9); wav("steel_hot", .9 * band(.9, 50, 190) * np.exp(-k * 5) + .5 * band(.9, 700, 5200) * np.exp(-k * 9) * np.clip(k / .01, 0, 1) + .35 * np.sin(2 * np.pi * (74 * k + 16 * np.exp(-k * 9))) * np.exp(-k * 4) + .12 * np.sin(2 * np.pi * 1180 * k) * np.exp(-k * 6), .85)
