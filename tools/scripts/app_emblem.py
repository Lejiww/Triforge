"""The logo's emblem alone (src/Triforge/Branding/triforge_logo.png: the triangle, without the letters), for the apps' icons."""
import os
from PIL import Image, ImageDraw, ImageFilter
R = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
logo = Image.open(os.path.join(R, 'src', 'Triforge', 'Branding', 'triforge_logo.png')).convert('RGBA')
k = logo.width / 1400                                     # (the numbers below: on the logo at 1400 across)
emblem = logo.crop((round(24 * k), round(12 * k), round(478 * k), round(412 * k)))
# the triangle alone: the glow round it kept close, the letters' beginnings out
mask = Image.new('L', emblem.size, 0)
top, left, right = (228 * k, 16 * k), (14 * k, 376 * k), (442 * k, 376 * k)
ImageDraw.Draw(mask).polygon([top, left, right], fill=255)
mask = mask.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(2 * k))
alone = Image.new('RGBA', emblem.size, (0, 0, 0, 0))
alone.paste(emblem, (0, 0), mask)
alone.putalpha(Image.composite(emblem.getchannel('A'), Image.new('L', emblem.size, 0), mask))
box = alone.getbbox()
alone = alone.crop(box)

NIGHT = ((36, 30, 104), (9, 8, 44))                       # the icons' background, its top and its foot

def on_canvas(s, width, lift=0.60):
    """The emblem on a clear square of s pixels, that wide, a warm glow round it."""
    im = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    w = round(width); h = round(w * alone.height / alone.width)
    e = alone.resize((w, h), Image.LANCZOS)
    at = ((s - w) // 2, round(s / 2 - h * lift))          # (between its middle and its centre of mass: it looks centred)
    glow = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    glow.paste(Image.new('RGBA', e.size, (255, 178, 60, 255)), at, e.getchannel('A'))
    glow = glow.filter(ImageFilter.GaussianBlur(w * 3.2 / 54))
    glow.putalpha(glow.getchannel('A').point(lambda a: a * 5 // 10))
    im.alpha_composite(glow); im.alpha_composite(e, at)
    return im

def night(s):
    bg = Image.new('RGBA', (s, s)); d = ImageDraw.Draw(bg)
    for y in range(s):
        d.line([(0, y), (s, y)], fill=tuple(round(a + (b - a) * y / s) for a, b in zip(*NIGHT)) + (255,))
    return bg
