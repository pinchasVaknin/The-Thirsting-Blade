"""The skin of Ren with the cut that half an arrow left on his left cheek: at that moment (Samurai_skin_grazed.png), and when it has bled (Samurai_skin_cut.png). Usage: make_cheek_cut.py <Art>. Run it after make_human.py Samurai.
The face lies on its side in the picture: his left ear is up, his chin to the right, so blood runs to the right."""
import random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ART, S = sys.argv[1], 4
X, Y, W, H = 1690, 800, 260, 220                      # the part of the picture that is painted
FRONT, BACK = (1792, 946), (1776, 858)                # where the edge met the cheek, and where it left it
rng = random.Random(5)
skin = Image.open(f"{ART}/Textures/Samurai_skin.png").convert("RGB")
part = skin.crop((X, Y, X + W, Y + H)).resize((W * S, H * S), Image.LANCZOS)
at = lambda p: ((p[0] - X) * S, (p[1] - Y) * S)
along = lambda t, off=0: at((FRONT[0] + (BACK[0] - FRONT[0]) * t + 3.2 * (t - t * t) * 4 + off, FRONT[1] + (BACK[1] - FRONT[1]) * t))

def layer(draws, blur):
    m = Image.new("L", part.size, 0); draws(ImageDraw.Draw(m)); return m.filter(ImageFilter.GaussianBlur(blur * S))
def lay(colour, mask, much):
    global part; part = Image.composite(Image.new("RGB", part.size, colour), part, mask.point(lambda v: int(v * much)))
def line(wide):
    def draws(d):
        n = 40
        for i in range(n):
            t = i / (n - 1); r = wide * S * (max(0, 1 - abs(2 * t - .85) ** 2.4)) ** .6 * rng.uniform(.85, 1.1) + .3 * S; x, y = along(t); d.ellipse((x - r, y - r * 1.4, x + r, y + r * 1.4), fill=255)
    return draws
def runs(d):
    for t, far, r in ((.22, 46, 1.5), (.40, 88, 2.0), (.55, 30, 1.3), (.70, 58, 1.6)):
        x, y = along(t); x0 = x
        while x < x0 + far * S:
            k = (x - x0) / (far * S); q = r * S * (1 - .45 * k + (.5 if k > .93 else 0)); d.ellipse((x - q, y - q, x + q, y + q), fill=255); x += S; y += rng.uniform(-.75, .85) * S * .55 + .10 * S

lay((176, 72, 58), layer(line(7), 5), .55)            # the skin round it is sore
sore = part
for name, bled in (("grazed", False), ("cut", True)):
    part = sore
    if bled: lay((118, 14, 12), layer(runs, .7), .88)
    lay((150, 26, 20), layer(line(2.6 if bled else 1.6), .7), .95)
    lay((58, 6, 7), layer(line(1.1), .4), .95)
    skin.paste(part.resize((W, H), Image.LANCZOS), (X, Y))
    skin.save(f"{ART}/Textures/Samurai_skin_{name}.png")
