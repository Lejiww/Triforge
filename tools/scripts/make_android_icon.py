"""The Android app's icon, from the logo's emblem (src/Triforge/Branding/triforge_logo.png): an adaptive icon, whose
foreground is the emblem alone within the part every phone shows (the middle 66 of its 108 points), over a night-blue
background that fills any shape the phone cuts (Resources/drawable/icon_background.xml).
Usage: python tools/scripts/make_android_icon.py [preview.png]"""
import os, sys
from PIL import Image, ImageDraw
from app_emblem import R, night, on_canvas
RES = os.path.join(R, 'src', 'Triforge.Android', 'Resources')

def foreground(px):
    return on_canvas(px * 4, px * 4 * 54 / 108).resize((px, px), Image.LANCZOS)

for name, px in (('mdpi', 108), ('hdpi', 162), ('xhdpi', 216), ('xxhdpi', 324), ('xxxhdpi', 432)):
    d = os.path.join(RES, 'mipmap-' + name); os.makedirs(d, exist_ok=True)
    foreground(px).save(os.path.join(d, 'icon_foreground.png'), optimize=True)
if len(sys.argv) > 1:
    sheet = Image.new('RGB', (4 * 460, 460), '#808080')
    for i, shape in enumerate(('circle', 'squircle', 'square', 'full')):
        s = 432; bg = night(s)
        bg.alpha_composite(foreground(s))
        m = Image.new('L', (s, s), 0); d = ImageDraw.Draw(m); a, b = s // 6, s - s // 6
        {'circle': lambda: d.ellipse((a, a, b, b), fill=255), 'squircle': lambda: d.rounded_rectangle((a, a, b, b), 70, fill=255),
         'square': lambda: d.rounded_rectangle((a, a, b, b), 24, fill=255), 'full': lambda: d.rectangle((0, 0, s, s), fill=255)}[shape]()
        sheet.paste(bg.convert('RGB'), (i * 460 + 14, 14), m)
    sheet.save(sys.argv[1])
