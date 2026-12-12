import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

# Draws the Triforge logo (src/Triforge/Branding/triforge_logo.png): the gem of the earlier logo (argv[1]: lejiww_logo.png,
# in git history before 2eebe3e), "TRIFORGE" in gold, "ADVENTURE ENGINE" in blue; written to argv[2].
src, out = sys.argv[1], sys.argv[2]
old = Image.open(src).convert("RGBA")
gem = old.crop((0, 0, 360, old.height))
bbox = gem.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
gem = gem.crop(bbox)

W, H = 1600, 538
img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gh = 470
gem = gem.resize((int(gem.width * gh / gem.height), gh), Image.LANCZOS)
img.alpha_composite(gem, (12, (H - gh) // 2))

def gradient_text(text, font, top, bottom, x, y, stroke, spacing=0):
    # The letters' mask, its outline (dark) and a vertical gradient through it.
    mask = Image.new("L", (W, H), 0)
    outline = Image.new("L", (W, H), 0)
    d, o = ImageDraw.Draw(mask), ImageDraw.Draw(outline)
    cx = x
    for ch in text:
        d.text((cx, y), ch, font=font, fill=255)
        o.text((cx, y), ch, font=font, fill=255, stroke_width=stroke, stroke_fill=255)
        cx += font.getlength(ch) + spacing
    box = outline.getbbox()
    grad = Image.new("RGBA", (W, H))
    gd = ImageDraw.Draw(grad)
    for yy in range(box[1], box[3] + 1):
        t = (yy - box[1]) / max(1, box[3] - box[1])
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,)
        gd.line([(0, yy), (W, yy)], fill=c)
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    shadow.putalpha(outline.filter(ImageFilter.GaussianBlur(6)).point(lambda a: a * 0.6))
    img.alpha_composite(shadow, (6, 8))
    dark = Image.new("RGBA", (W, H), (18, 16, 28, 255)); dark.putalpha(outline)
    img.alpha_composite(dark)
    fill = Image.new("RGBA", (W, H), (0, 0, 0, 0)); fill.paste(grad, (0, 0), mask)
    img.alpha_composite(fill)
    # A soft highlight on the top third of the letters.
    hl = Image.new("L", (W, H), 0)
    ImageDraw.Draw(hl).rectangle([0, box[1], W, box[1] + (box[3] - box[1]) // 3], fill=70)
    shine = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    shine.putalpha(Image.composite(hl, Image.new("L", (W, H), 0), mask))
    img.alpha_composite(shine)
    return cx - spacing

big = ImageFont.truetype(r"C:\Windows\Fonts\seguibl.ttf", 230)
small = ImageFont.truetype(r"C:\Windows\Fonts\seguibl.ttf", 64)
tx = 400
end = gradient_text("TRIFORGE", big, (255, 236, 140), (230, 150, 20), tx, 40, 14, 6)
sub = "ADVENTURE ENGINE"
sp = 22
sw = sum(small.getlength(c) for c in sub) + sp * (len(sub) - 1)
gradient_text(sub, small, (210, 240, 255), (60, 140, 230), tx + (end - tx - sw) / 2, 360, 7, sp)
img = img.crop(img.getchannel("A").getbbox())
img.save(out)
print(img.size)
