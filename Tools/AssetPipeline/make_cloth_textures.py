"""The kimono of ArtSource/Clothes is dyed indigo. This makes the same cloth undyed, so that every villager can wear a colour of his own.
Usage: python make_cloth_textures.py <art dir>/Textures"""
import sys
import numpy as np
from PIL import Image

folder = sys.argv[1]
cloth = np.asarray(Image.open(f"{folder}/kimono.png").convert("RGBA"), np.float32) / 255
light = cloth[..., :3] @ np.array([.2, .4, .4], np.float32)
light = np.clip(.60 * (light / np.median(light)) ** .45, .12, .95)  # folds and wear stay, but softer: undyed cloth is lighter
out = np.dstack([light, light * .985, light * .96, cloth[..., 3] * .6])  # hemp shines less than the dyed silk
Image.fromarray((out * 255).astype(np.uint8), "RGBA").save(f"{folder}/kimono_plain.png")
