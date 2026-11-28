"""python tools/make_icon.py: draws release/icon.png (256x256), an original sleeping crescent moon. Needs Pillow."""
import os, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 4; N = 256 * S
BACK, MOON, SHADE, INK, ZED, STAR = (6, 6, 14), (255, 226, 150), (236, 184, 96), (70, 44, 24), (176, 190, 255), (210, 216, 255)
s = lambda *v: tuple(int(x * S) for x in v)

def glow(img, layer, radius, strength):
    """Adds a soft light around everything drawn on the layer."""
    blur = layer.filter(ImageFilter.GaussianBlur(radius * S))
    blur.putalpha(blur.getchannel("A").point(lambda a: min(255, int(a * strength))))
    img.alpha_composite(blur); img.alpha_composite(layer)

img = Image.new("RGBA", (N, N), BACK + (255,))
d = ImageDraw.Draw(img)
rnd = random.Random(7)
for _ in range(34):
    x, y, r = rnd.uniform(8, 248), rnd.uniform(8, 248), rnd.choice((0.7, 0.9, 1.3))
    d.ellipse(s(x - r, y - r, x + r, y + r), fill=STAR + (255,))

# crescent: a circle with another circle cut out of its upper right
full = Image.new("L", (N, N), 0); ImageDraw.Draw(full).ellipse(s(26, 46, 214, 234), fill=255)
cut = Image.new("L", (N, N), 0); ImageDraw.Draw(cut).ellipse(s(104, 22, 258, 176), fill=255)
mask = ImageChops.subtract(full, cut)
moon = Image.new("RGBA", (N, N), (0, 0, 0, 0))
moon.paste(MOON + (255,), (0, 0), mask)
spots = Image.new("L", (N, N), 0); sd = ImageDraw.Draw(spots)
for x, y, r in ((62, 112, 9), (150, 212, 8), (54, 160, 6), (180, 196, 5)):
    sd.ellipse(s(x - r, y - r, x + r, y + r), fill=255)
moon.paste(SHADE + (255,), (0, 0), ImageChops.multiply(spots, mask))
glow(img, moon, 13, 0.75)

# sleeping face
d = ImageDraw.Draw(img)
for x, y in ((76, 150), (112, 172)):
    d.arc(s(x - 13, y - 12, x + 13, y + 10), 15, 165, fill=INK + (255,), width=int(4.5 * S))
d.ellipse(s(80, 187, 92, 199), fill=INK + (255,))

# three Zs floating up
zs = Image.new("RGBA", (N, N), (0, 0, 0, 0)); zd = ImageDraw.Draw(zs)
for x, y, w, t in ((132, 112, 22, 6), (163, 72, 31, 8), (202, 24, 38, 10)):
    zd.line([s(x, y), s(x + w, y), s(x, y + w), s(x + w, y + w)], fill=ZED + (255,), width=int(t * S), joint="curve")
glow(img, zs, 5, 0.9)

out = os.path.join(R, "release", "icon.png")
os.makedirs(os.path.dirname(out), exist_ok=True)
img.convert("RGB").resize((256, 256), Image.LANCZOS).save(out, optimize=True)
print(out, os.path.getsize(out) // 1024, "KB")
