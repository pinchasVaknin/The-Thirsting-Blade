"""The skins of bear and wolf with their eyes shut: fur over the painted eye and the line where the lids meet (<name>_shut.png).
Where the eyes are in the picture is found by hand and written down again in BeastSetup.cs.   python make_beast_lids.py <Textures folder>"""
import sys
import numpy as np
from PIL import Image

OUT = sys.argv[1]
# Middle, the way the slit runs, half its length and half the height of the eye, in pixels of 1024.
EYES = dict(wolf=(((676.6, 689.1), (180, 130), 13, 8.5), ((777.5, 678.1), (50, -150), 12, 8.5)), bear=(((153.6, 510.2), (160, 25), 10, 5.5), ((198.9, 549.2), (30, 150), 10, 5.5)))

for name, eyes in EYES.items():
    skin = np.asarray(Image.open(f"{OUT}/{name}.png").convert("RGB")).astype(float); shut = skin.copy()
    yy, xx = np.mgrid[0:skin.shape[0], 0:skin.shape[1]]
    for (cx, cy), way, long, high in eyes:
        a = np.array(way) / np.hypot(*way); along = (xx - cx) * a[0] + (yy - cy) * a[1]; over = -(xx - cx) * a[1] + (yy - cy) * a[0]
        near = np.hypot(along / long, over / high)
        # The colour of the fur round the eye, with the hairs of a piece beside it.
        ring = (near > 1.25) & (near < 1.9); tone = np.median(skin[ring], axis=0)
        side = np.where(over >= 0, 1, -1); far = (2.6 * high - np.abs(over)) * side
        sx = np.clip(np.rint(cx + along * a[0] - far * a[1]), 0, 1023).astype(int); sy = np.clip(np.rint(cy + along * a[1] + far * a[0]), 0, 1023).astype(int)
        hairs = skin[sy, sx]; lid = tone + .55 * (hairs - tone)
        cover = np.clip((1.18 - near) / .22, 0, 1)[..., None]
        shut = shut * (1 - cover) + lid * cover
        bend = over - .18 * high * (1 - (along / long) ** 2)  # the lids meet a little below the middle
        line = np.clip(1.5 - np.abs(bend), 0, 1) * np.clip((1 - np.abs(along) / long) * 5, 0, 1)
        shut *= 1 - .78 * line[..., None]
    Image.fromarray(shut.clip(0, 255).astype("uint8")).save(f"{OUT}/{name}_shut.png")
