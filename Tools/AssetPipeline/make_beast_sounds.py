"""Voices of the bear and the wolf: a call (roar, howl), a growl, a yelp.   python make_beast_sounds.py <Audio folder>"""
import sys, wave
import numpy as np

OUT, SR = sys.argv[1], 44100
rng = np.random.default_rng(77)

def wav(name, s, loud=.85):
    n = int(SR * .012); s = s.copy(); s[:n] *= np.linspace(0, 1, n); s[-n * 4:] *= np.linspace(1, 0, n * 4)
    s = s / (np.abs(s).max() + 1e-9) * loud
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s * 32767).astype("<i2").tobytes())

def curve(d, *points): return np.interp(np.arange(int(SR * d)) / SR, *zip(*points))
def smooth(n, per): return np.interp(np.arange(n), np.arange(0, n + per, per), rng.standard_normal(n // per + 2)[: len(np.arange(0, n + per, per))])

def throat(pitch, rough, *formants):
    """Folds that open and shut unevenly, and the hollows of throat and mouth above them. Formants: middle, width, strength."""
    n = len(pitch); phase = np.cumsum(pitch * (1 + rough * .16 * smooth(n, 420))) / SR
    pulse = (1 - phase % 1) ** 3 - .25
    s = pulse * (1 + rough * .7 * smooth(n, 900)) + rough * .55 * rng.standard_normal(n) * (.3 + pulse.clip(0))
    f = np.fft.rfftfreq(n, 1 / SR); shape = sum(a * np.exp(-((f - m) / w) ** 2) for m, w, a in formants)
    return np.tanh(1.6 * np.fft.irfft(np.fft.rfft(s) * shape, n) / .12)

# The bear: deep, torn, out of a great chest.
d = 2.3; wav("bear_calls", throat(curve(d, (0, 62), (.5, 96), (1.3, 84), (2.3, 52)), 1.0, (190, 130, 1.0), (520, 190, .8), (1150, 380, .35), (2500, 700, .10)) * curve(d, (0, .1), (.35, 1), (1.4, .85), (2.3, 0)))
d = 1.0; wav("bear_growls", throat(curve(d, (0, 44), (.4, 60), (1, 40)), .9, (150, 100, 1.0), (430, 170, .6), (1000, 300, .18)) * curve(d, (0, .3), (.3, 1), (1, 0)), .8)
d = .7; wav("bear_yelps", throat(curve(d, (0, 120), (.12, 150), (.7, 66)), .8, (260, 150, 1.0), (680, 220, .8), (1500, 400, .25)) * curve(d, (0, 1), (.2, .8), (.7, 0)), .8)

# The wolf: the howl is almost a clear note that climbs, stands and sinks.
d = 5.2; k = np.arange(int(SR * d)) / SR
p = curve(d, (0, 270), (.55, 430), (1.1, 520), (2.9, 505), (4.1, 440), (5.2, 300)) * (1 + .007 * np.sin(2 * np.pi * 5.1 * k)); a = 2 * np.pi * np.cumsum(p) / SR
howl = np.sin(a) + .42 * np.sin(2 * a) + .16 * np.sin(3 * a) + .05 * np.sin(4 * a) + .05 * rng.standard_normal(len(k))
howl *= curve(d, (0, 0), (.5, .7), (1.2, 1), (3.2, .85), (4.4, .4), (5.2, 0))
far = howl.copy()  # the wood gives it back
for late, soft in ((.17, .24), (.31, .17), (.52, .11)): m = int(SR * late); far[m:] += soft * howl[:-m]
wav("wolf_calls", far, .7)
d = .85; wav("wolf_growls", throat(curve(d, (0, 74), (.3, 104), (.85, 70)), .9, (330, 160, 1.0), (850, 260, .7), (1900, 500, .3)) * curve(d, (0, .4), (.25, 1), (.85, 0)), .7)
d = .42; wav("wolf_yelps", throat(curve(d, (0, 420), (.08, 760), (.42, 380)), .18, (650, 330, 1.0), (1500, 500, .6), (2900, 700, .2)) * curve(d, (0, .6), (.06, 1), (.42, 0)), .75)

# A knife through hide: one long pull that tears in small steps, wet underneath.
d = .95; k = np.arange(int(SR * d)) / SR; hiss = rng.standard_normal(len(k)); f = np.fft.rfftfreq(len(k), 1 / SR)
band = lambda lo, hi: np.fft.irfft(np.fft.rfft(hiss) * np.exp(-((np.log(f + 1) - np.log((lo * hi) ** .5)) / np.log(hi / lo) * 2.2) ** 2), len(k))
steps = np.clip(.45 + .55 * smooth(len(k), 260), 0, 1.6) ** 2
wav("knife_cuts", (band(900, 4200) * steps + 2.2 * band(160, 700) * np.clip(.4 + .5 * smooth(len(k), 1300), 0, 1)) * curve(d, (0, 0), (.12, .8), (.62, 1), (.95, 0)), .4)

# A brook, to be heard in a ring: water over stones, and bubbles that close with a small rising note.
d = 9.0; n = int(SR * d); hiss = rng.standard_normal(n); f = np.fft.rfftfreq(n, 1 / SR)
ring = lambda lo, hi: np.fft.irfft(np.fft.rfft(hiss) * np.exp(-((np.log(f + 1) - np.log((lo * hi) ** .5)) / np.log(hi / lo) * 2) ** 2), n)
slow = lambda k: np.interp(np.arange(n), np.linspace(0, n, k + 1), (lambda v: np.append(v, v[0]))(rng.uniform(.55, 1, k)))
s = ring(260, 1100) * slow(38) * 1.1 + ring(900, 4200) * slow(70) * .45 + ring(70, 220) * slow(16) * .8; s /= np.abs(s).max()
for _ in range(620):
    m = int(SR * rng.uniform(.012, .05)); p = rng.uniform(380, 1900); a = int(rng.uniform(0, n)); k = np.arange(m) / SR
    s[(a + np.arange(m)) % n] += np.sin(2 * np.pi * (p * k + p * 2.2 * k * k)) * np.exp(-k * rng.uniform(70, 160)) * rng.uniform(.03, .22)
s = s / np.abs(s).max() * .6
with wave.open(f"{OUT}/brook.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s * 32767).astype("<i2").tobytes())
