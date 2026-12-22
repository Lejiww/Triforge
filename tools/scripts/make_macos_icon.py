"""Triforge.app's icon (macOS), from the logo's emblem: the system's shape, a rounded square of 824 points in a picture of
1024, night blue, a soft shadow under it. Writes tools/release/macos/Triforge.icns (16 to 1024 pixels).
Usage: python tools/scripts/make_macos_icon.py [preview.png]"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter
from app_emblem import R, night, on_canvas

S, A, RADIUS = 1024, 100, 185
k = 2                                                     # (drawn twice as big, for clean edges)
shape = Image.new('L', (S * k, S * k), 0)
ImageDraw.Draw(shape).rounded_rectangle((A * k, A * k, (S - A) * k, (S - A) * k), RADIUS * k, fill=255)
icon = Image.new('RGBA', (S * k, S * k), (0, 0, 0, 0))
shadow = Image.new('L', shape.size, 0); shadow.paste(shape, (0, 10 * k))
shadow = shadow.filter(ImageFilter.GaussianBlur(12 * k)).point(lambda a: a * 3 // 10)
icon.paste((0, 0, 0, 255), (0, 0), shadow)
tile = night(S * k); tile.alpha_composite(on_canvas(S * k, 560 * k))
icon.paste(tile, (0, 0), shape)
icon = icon.resize((S, S), Image.LANCZOS)
sizes = [16, 32, 64, 128, 256, 512]
out = os.path.join(R, 'tools', 'release', 'macos', 'Triforge.icns')
icon.save(out, append_images=[icon.resize((s, s), Image.LANCZOS) for s in sizes])
if len(sys.argv) > 1:
    icon.save(sys.argv[1])
