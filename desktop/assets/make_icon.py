"""Generate the Cadence desktop app icon (Cadence.ico + Cadence.png).

Requires Pillow (and numpy, available in the bundled DSH Python runtime).
Run from this directory: python make_icon.py
"""
from PIL import Image, ImageDraw, ImageFilter
import math

S = 1024


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


# Rounded-square dark gradient background.
bg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
grad = Image.new("RGBA", (S, S))
gp = grad.load()
top_left, top_right, bottom_left, bottom_right = (26, 35, 72, 255), (25, 22, 62, 255), (11, 17, 38, 255), (10, 13, 29, 255)
for y in range(S):
    ty = y / (S - 1)
    for x in range(S):
        tx = x / (S - 1)
        c = lerp(lerp(top_left, top_right, tx), lerp(bottom_left, bottom_right, tx), ty)
        gp[x, y] = c
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle((20, 20, S - 20, S - 20), radius=225, fill=255)
bg.paste(grad, (0, 0), mask)

# Soft colored glows.
glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((110, 430, 700, 980), fill=(0, 231, 228, 72))
gd.ellipse((470, 60, 960, 560), fill=(255, 83, 153, 68))
glow = glow.filter(ImageFilter.GaussianBlur(100))
bg = Image.alpha_composite(bg, Image.composite(glow, Image.new("RGBA", (S, S)), mask))

# Orbit ring (rotated ellipse), then planets.
ring = Image.new("RGBA", (S, S), (0, 0, 0, 0))
rd = ImageDraw.Draw(ring)
rd.ellipse((100, 350, 924, 674), outline=(235, 247, 255, 210), width=34)
ring = ring.rotate(-28, resample=Image.BICUBIC)
bg = Image.alpha_composite(bg, ring)


def planet(image, cx, cy, r, inner, outer, rim):
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    # soft shadow halo
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse((cx - r * 1.1, cy - r * 1.1, cx + r * 2.1, cy + r * 2.1), fill=(0, 0, 0, 85))
    sh = sh.filter(ImageFilter.GaussianBlur(38))
    image.alpha_composite(sh)
    px = layer.load()
    for y in range(max(0, int(cy - r)), min(S, int(cy + r) + 1)):
        for x in range(max(0, int(cx - r)), min(S, int(cx + r) + 1)):
            dx, dy = (x - cx) / r, (y - cy) / r
            d = dx * dx + dy * dy
            if d <= 1.0:
                # light from upper-left
                t = max(0.0, min(1.0, 0.25 + 0.65 * (-dx - dy) * 0.5 + 0.25 * (1 - math.sqrt(d))))
                c = lerp(outer, inner, t)
                px[x, y] = c + (255,)
    ImageDraw.Draw(layer).ellipse((cx - r, cy - r, cx + r, cy + r), outline=rim + (220,), width=10)
    image.alpha_composite(layer)


planet(bg, 315, 476, 138, (199, 255, 252), (0, 200, 205), (205, 255, 255))
planet(bg, 713, 600, 120, (255, 213, 227), (240, 72, 145), (255, 225, 238))

# Little sparkle / star at top-right.
sp = Image.new("RGBA", (S, S), (0, 0, 0, 0))
sd = ImageDraw.Draw(sp)
sd.ellipse((796, 154, 876, 234), fill=(255, 237, 173, 245))
sd.rectangle((826, 124, 846, 264), fill=(255, 237, 173, 245))
sd.rectangle((766, 184, 906, 204), fill=(255, 237, 173, 245))
sp = sp.filter(ImageFilter.GaussianBlur(1.5))
bg = Image.alpha_composite(bg, sp)

# Apply rounded mask so corners are transparent.
bg.putalpha(mask)
bg.save("Cadence.png")
bg.resize((256, 256), Image.LANCZOS).save("Cadence.ico", sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print("generated Cadence.ico and Cadence.png")
