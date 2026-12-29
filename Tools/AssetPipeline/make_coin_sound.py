"""A string of copper coins laid on wood: many small rings close together. Usage: python make_coin_sound.py [folder of the sounds]"""
import sys, wave
from pathlib import Path
import numpy as np

RATE = 44100
out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parents[2] / "Assets/Game/Art/Audio"
rng = np.random.default_rng(11)
t = np.arange(int(RATE * .62)) / RATE
sound = np.zeros_like(t)
for i in range(26):
    at = .012 + .20 * rng.random() ** 1.7; loud = rng.uniform(.25, 1.0) * (1 - at * 2.2); high = rng.uniform(3300, 5200); s = t - at; on = s > 0
    for k, part, dies in ((1, 1.0, 34), (1.52, .55, 46), (2.31, .35, 70), (2.9, .2, 95)):
        sound[on] += loud * part * np.sin(2 * np.pi * high * k * s[on] + rng.uniform(0, 6)) * np.exp(-s[on] * dies * rng.uniform(.8, 1.3))
s = t - .012; on = s > 0  # the wood under them
sound[on] += 2.2 * np.sin(2 * np.pi * 210 * s[on]) * np.exp(-s[on] * 60) + 1.1 * rng.normal(size=on.sum()) * np.exp(-s[on] * 160)
sound *= .7 / np.abs(sound).max()
with wave.open(str(out / "coins.wav"), "wb") as f:
    f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE); f.writeframes((sound * 32767).astype("<i2").tobytes())
