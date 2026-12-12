"""Mock-ups of map16 layouts without running the game: tiles are taken from an area picture (PMAPRGBA's .rgba) by
the tile numbers of the same area (the .txt of PAREAS, or a list of rows), then any grid of tile numbers is drawn.
Usage: python tilemock.py AREA.rgba AREA.txt LAYOUT.txt OUT.png [scale]
LAYOUT.txt: rows of hex tile numbers (3 digits, spaces between); '---' or unknown numbers are drawn magenta."""
import struct
import sys
from PIL import Image

data = open(sys.argv[1], "rb").read()
w, h = struct.unpack("<ii", data[:8])
area = Image.frombytes("RGBA", (w, h), data[8:])
tiles = {}
for y, line in enumerate(open(sys.argv[2])):
    for x, t in enumerate(line.split()):
        tiles.setdefault(int(t, 16), (x, y))
rows = [l.split() for l in open(sys.argv[3]) if l.strip() and not l.startswith("#")]
scale = int(sys.argv[5]) if len(sys.argv) > 5 else 2
out = Image.new("RGBA", (max(len(r) for r in rows) * 16, len(rows) * 16), (255, 0, 255, 255))
for y, r in enumerate(rows):
    for x, t in enumerate(r):
        if t == "---" or int(t, 16) not in tiles:
            continue
        tx, ty = tiles[int(t, 16)]
        out.paste(area.crop((tx * 16, ty * 16, tx * 16 + 16, ty * 16 + 16)), (x * 16, y * 16))
out.resize((out.width * scale, out.height * scale), Image.NEAREST).save(sys.argv[4])
print(f"{len(rows)} rows -> {sys.argv[4]}")
