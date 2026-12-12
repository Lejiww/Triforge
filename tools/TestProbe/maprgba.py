"""Turns the Probe's map_AA.rgba (PMAPRGBA=1) into a PNG, with a 16-px tile grid and tile numbers every 4 tiles.
Usage: python tools/TestProbe/maprgba.py IN.rgba OUT.png [x0 y0 x1 y1 in tiles] [scale]"""
import struct
import sys
from PIL import Image, ImageDraw

data = open(sys.argv[1], "rb").read()
w, h = struct.unpack("<ii", data[:8])
im = Image.frombytes("RGBA", (w, h), data[8:])
if len(sys.argv) >= 7:
    x0, y0, x1, y1 = (int(v) * 16 for v in sys.argv[3:7])
    im = im.crop((x0, y0, x1, y1))
else:
    x0 = y0 = 0
scale = int(sys.argv[7]) if len(sys.argv) > 7 else 2
im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
d = ImageDraw.Draw(im)
for gx in range(0, im.width, 16 * scale):
    t = (x0 + gx // scale) // 16
    d.line([(gx, 0), (gx, im.height)], fill=(0, 0, 0, 60 if t % 4 else 140))
    if t % 4 == 0:
        d.text((gx + 2, 2), str(t), fill=(255, 255, 0, 255))
for gy in range(0, im.height, 16 * scale):
    t = (y0 + gy // scale) // 16
    d.line([(0, gy), (im.width, gy)], fill=(0, 0, 0, 60 if t % 4 else 140))
    if t % 4 == 0:
        d.text((2, gy + 2), str(t), fill=(255, 255, 0, 255))
im.save(sys.argv[2])
print(f"{w}x{h} -> {sys.argv[2]}")
