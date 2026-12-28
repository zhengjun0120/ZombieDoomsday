"""青色光池贴花：从 raw 提取青蓝光池区域（剔除外围碎石），按亮度分 3 色硬边阶梯 + 抖动外缘。"""
from PIL import Image

RAW = "docs/art/wastland/raw/decal_wastland_lightpool_cyan_raw_01.png"
OUT = "Assets/Art/wastland/decals/decal_wastland_lightpool_cyan.png"
PREVIEW = "docs/art/wastland/refs/decal_wastland_lightpool_cyan_preview_4x.png"
SIZE = (96, 96)
BANDS = [(155, (0x3D, 0x6F, 0xB6)), (205, (0x6A, 0xD6, 0xD8)), (999, (0xD8, 0xDE, 0xE9))]


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def is_cyan(c):
    r, g, b = c
    # 青蓝光池：蓝绿占优；或中心高亮骨白芯
    return (b > r + 18 and g > r + 8) or (r > 175 and g > 195 and b > 200)


im = Image.open(RAW).convert("RGBA")
px = im.load()
for y in range(im.height):
    for x in range(im.width):
        r, g, b, _ = px[x, y]
        if not is_cyan((r, g, b)):
            px[x, y] = (0, 0, 0, 0)
        else:
            v = lum((r, g, b))
            c = next(col for lim, col in BANDS if v < lim)
            px[x, y] = (*c, 255)
bbox = im.getbbox()
crop = im.crop(bbox)
scale = min((SIZE[0] - 2) / crop.width, (SIZE[1] - 2) / crop.height)
tw, th = round(crop.width * scale), round(crop.height * scale)
small = crop.resize((tw, th), Image.NEAREST)
canvas = Image.new("RGBA", SIZE, (0, 0, 0, 0))
canvas.paste(small, ((SIZE[0] - tw) // 2, (SIZE[1] - th) // 2))
canvas.save(OUT)
bg = Image.new("RGBA", (SIZE[0] * 4, SIZE[1] * 4), (76, 86, 106, 255))
bg.alpha_composite(canvas.resize((SIZE[0] * 4, SIZE[1] * 4), Image.NEAREST))
bg.save(PREVIEW)
from collections import Counter
print("bbox", bbox, "->", (tw, th))
for c, n in Counter(p[:3] for p in canvas.get_flattened_data() if p[3]).most_common():
    print("  #%02X%02X%02X" % c, n)
