"""White linen for the bandage of the horse (BandageMesh.cs): u along the cloth, v across it. A coarse weave, hems, and the shadow that the next round throws on this one, just below its edge.
Usage: python make_linen_texture.py"""
import os
import numpy as np
from PIL import Image

W, H = 512, 128
NEXT = .52  # so far up this round the next one lies over it
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Game", "Art", "Textures", "linen.png")
rng = np.random.default_rng(5)
v, u = np.mgrid[0:H, 0:W].astype(np.float32); v = 1 - (v + .5) / H; u = (u + .5) / W
threads = lambda n: np.interp(np.arange(n), np.arange(0, n, 4), rng.normal(0, 1, len(range(0, n, 4))))
light = .93 + .022 * np.sin(2 * np.pi * u * 128) * np.sin(2 * np.pi * v * 32) + .016 * threads(W)[None, :] + .020 * threads(H)[:, None]
long = sum(a * np.sin(2 * np.pi * (k * u + p)) * np.exp(-((v - c) / .05) ** 2) for k, p, c, a in ((2, .1, .2, .05), (3, .6, .33, .05), (1, .4, .12, .04)))  # folds of a cloth that is pulled
shadow = .52 * np.clip(1 - (NEXT + .015 - v) / .17, 0, 1) ** 2 * (v < NEXT + .02)
hem = .16 * np.exp(-((v - .035) / .012) ** 2)
light = np.clip(light + long - shadow - hem, 0, 1)
tint = np.array([1, .985, .95]) * light[..., None] ** np.array([1, 1.04, 1.12])
Image.fromarray((np.clip(tint, 0, 1) * 255).astype(np.uint8)).save(OUT)
