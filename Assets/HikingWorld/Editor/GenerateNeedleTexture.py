"""Author a deterministic fine-needle albedo/alpha atlas for the existing spruce cards."""
from pathlib import Path
import math
import random
from PIL import Image, ImageDraw, ImageFilter

random.seed(13102026)
size = 2048
image = Image.new("RGBA", (size, size), (39, 66, 37, 0))
draw = ImageDraw.Draw(image)

def line(a, b, color, width):
    draw.line((tuple(v * 2 for v in a), tuple(v * 2 for v in b)), fill=color, width=max(1, int(width * 2)))

line((510, 994), (510, 45), (75, 66, 43, 255), 3)
for row in range(12):
    height = 105 + row * 72
    extent = (height / 1024) ** .78 * 415
    for side in (-1, 1):
        start = (510 + random.uniform(-3, 3), height + random.uniform(-24, 24))
        end = (510 + side * extent * random.uniform(.74, 1.02), height - random.uniform(60, 135))
        line(start, end, (65, 67, 39, 255), 2)
        dx, dy = end[0] - start[0], end[1] - start[1]
        length = math.hypot(dx, dy)
        ux, uy = dx / length, dy / length
        for j in range(int(length / 16)):
            t = j / max(1, int(length / 16))
            bx, by = start[0] + dx * t, start[1] + dy * t
            for wing in (-1, 1):
                twig = random.uniform(16, 34) * (1 - .4 * t)
                tx, ty = ux * .65 - uy * wing * .76, uy * .65 + ux * wing * .76
                tip = (bx + tx * twig, by + ty * twig)
                line((bx, by), tip, (51, 64, 36, 255), 1)
                for n in range(int(twig / 2.7)):
                    f = n * 2.7
                    px, py = bx + tx * f, by + ty * f
                    for ns in (-1, 1):
                        needle = random.uniform(5, 11)
                        shade = random.uniform(.88, 1.12)
                        color = (int(55 * shade), int(82 * shade), int(45 * shade), 255)
                        line((px, py), (px + tx * needle * .5 - ty * ns * needle * .86,
                                       py + ty * needle * .5 + tx * ns * needle * .86), color, 1.25)
image = image.resize((1024, 1024), Image.Resampling.LANCZOS)
# Dilated RGB prevents black mip fringes while alpha retains gaps between needles.
rgb = image.convert("RGB").filter(ImageFilter.MaxFilter(3))
rgb.putalpha(image.getchannel("A"))
path = Path(__file__).resolve().parents[1] / "Generated" / "NoonPineNeedles.png"
rgb.save(path)
print(path)
