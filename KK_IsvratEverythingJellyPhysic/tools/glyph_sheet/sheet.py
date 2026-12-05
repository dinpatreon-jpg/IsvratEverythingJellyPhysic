"""Assembles glyphs.bin into a labelled PNG sheet: each cell shows the glyph
at 64 px (pink solid, grey context) and at 22 px, on the window's dark
background."""
import struct
import sys

from PIL import Image, ImageDraw, ImageFont

src, dst = sys.argv[1], sys.argv[2]
data = open(src, "rb").read()
pos = 0


def read_str():
    global pos
    n = data[pos]
    pos += 1
    s = data[pos:pos + n].decode("utf-8")
    pos += n
    return s


count = struct.unpack_from("<i", data, pos)[0]
pos += 4
sizes = (64, 22)
glyphs = []
for _ in range(count):
    name = read_str()
    layers = {}
    for px in sizes:
        for layer in range(2):
            layers[(px, layer)] = data[pos:pos + px * px]
            pos += px * px
    glyphs.append((name, layers))

BG = (18, 15, 24)
CARD = (28, 24, 37)
INK = (255, 99, 146)
CTX = (182, 172, 198)
cols = 8
cw, ch = 132, 118
rows = (len(glyphs) + cols - 1) // cols
img = Image.new("RGB", (cols * cw, rows * ch), BG)
draw = ImageDraw.Draw(img)
try:
    font = ImageFont.truetype("arial.ttf", 12)
except OSError:
    font = ImageFont.load_default()


def blit(x0, y0, px, layers, ctx_alpha, ink):
    for layer, color, alpha in ((1, CTX, ctx_alpha), (0, ink, 1.0)):
        a = layers[(px, layer)]
        for i in range(px):
            for j in range(px):
                k = a[i * px + j] / 255.0 * alpha
                if k <= 0:
                    continue
                bx, by = x0 + j, y0 + i
                b = img.getpixel((bx, by))
                img.putpixel((bx, by), tuple(int(b[c] * (1 - k) + color[c] * k) for c in range(3)))


for idx, (name, layers) in enumerate(glyphs):
    cx, cy = (idx % cols) * cw, (idx // cols) * ch
    draw.rectangle([cx + 4, cy + 4, cx + cw - 4, cy + ch - 4], fill=CARD)
    blit(cx + 12, cy + 12, 64, layers, 0.5, INK)
    blit(cx + 92, cy + 20, 22, layers, 0.5, INK)
    blit(cx + 92, cy + 50, 22, layers, 0.5, (240, 236, 247))
    draw.text((cx + 10, cy + 92), name, fill=(230, 230, 240), font=font)
img.save(dst)
print("saved", dst, img.size)
