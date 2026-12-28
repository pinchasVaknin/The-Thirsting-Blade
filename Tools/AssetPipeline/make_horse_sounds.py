"""Sounds of the riding horse: hooves on earth, a snort, the whistle that calls it, a stone that comes out of a hoof.   python make_horse_sounds.py <Audio folder>"""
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

# The stone lets go of the hoof.
k = t(.30)
wav("stone_out", .8 * band(.30, 700, 3200) * np.exp(-((k - .05) / .03) ** 2) + sum(a * np.sin(2 * np.pi * f * k) * np.exp(-np.maximum(0, k - .09) * d) * (k > .09) for f, a, d in ((1380, .8, 70), (2350, .5, 95), (640, .5, 60))), .6)
