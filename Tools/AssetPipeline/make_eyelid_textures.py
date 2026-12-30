"""Draws what the eye looks like when the lid is over it, one picture per person: their own skin from above the eye, with the lashes along the lower edge.
The models have no lids that move; Eyelids.cs changes the picture on the ball of the eye. Run after make_human.py: python make_eyelid_textures.py
Also the eye of whoever has heard the sword: a red ring round the iris (<Name>_eye_red.png)."""
import glob, os
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Game", "Art", "Textures")
SIZE = 512
EYES = ((361, 152), (150, 363))  # where the two eyes lie in the picture of the eye, the same for everybody
LID = (.813, .472, .824, .490)  # the upper lid in the picture of the skin (the face lies on its side there)

y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
for path in sorted(glob.glob(os.path.join(ROOT, "*_skin.png"))):
    skin = Image.open(path).convert("RGB")
    patch = np.asarray(skin.crop([round(v * skin.width) for v in LID]), dtype=np.float32).reshape(-1, 3)
    colour = np.median(patch, axis=0)
    near = np.argmin([(x - a) ** 2 + (y - b) ** 2 for a, b in EYES], axis=0)
    cx, cy = np.array(EYES, dtype=np.float32)[near].transpose(2, 0, 1)
    dx, dy = x - cx, y - cy
    edge = 27 - .0022 * dx ** 2  # the lashes sag in the middle
    light = 1 - .10 * np.clip((dy + 60) / 100, 0, 1) - .10 * np.exp(-((dy + 48) / 9) ** 2)
    lashes = np.exp(-((dy - edge) / 10) ** 4)
    out = colour * light[..., None]
    out = out * (1 - lashes[..., None]) + np.array([28, 17, 13]) * lashes[..., None]
    name = os.path.basename(path).replace("_skin", "_lid")
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8)).save(os.path.join(ROOT, name))
    print(name, colour)

RED = ("Samurai",)
for who in RED:
    eye = Image.open(os.path.join(ROOT, who + "_eye.png")); alpha = eye.convert("RGBA").getchannel("A").resize((SIZE, SIZE)); picture = np.asarray(eye.convert("RGB").resize((SIZE, SIZE)), dtype=np.float32)
    for a, b in EYES:
        r = np.hypot(x - a, y - b); round_ = np.arctan2(y - b, x - a)
        ring = np.exp(-((r - 51 - 1.6 * np.sin(round_ * 23) * np.sin(round_ * 7)) / 5.5) ** 2) + .35 * np.exp(-((r - 40) / 12) ** 2)
        picture = picture * (1 - np.clip(ring, 0, 1)[..., None]) + np.array([255, 34, 12]) * np.clip(ring, 0, 1)[..., None]
    out = Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8)); out.putalpha(alpha); out.save(os.path.join(ROOT, who + "_eye_red.png")); print(who + "_eye_red.png")

BLIND = ("BlindWoman",)  # the iris under a milky skin; does nothing to eyes that have it already
for who in BLIND:
    eye = Image.open(os.path.join(ROOT, who + "_eye.png")); alpha = eye.convert("RGBA").getchannel("A").resize((SIZE, SIZE)); picture = np.asarray(eye.convert("RGB").resize((SIZE, SIZE)), dtype=np.float32)
    if picture[EYES[0][1] - 4:EYES[0][1] + 4, EYES[0][0] - 4:EYES[0][0] + 4].mean() > 90: continue
    for a, b in EYES:
        veil = (.80 / (1 + np.exp((np.hypot(x - a, y - b) - 54) / 3)))[..., None]
        picture = picture * (1 - veil) + np.array([178, 188, 190]) * veil
    out = Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8)); out.putalpha(alpha); out.save(os.path.join(ROOT, who + "_eye.png")); print(who + "_eye.png is blind")
