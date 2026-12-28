"""光池贴花处理：按亮度分档映射到 3 色硬边阶梯 + 2x2 抖动外缘，无描边、无羽化。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/decal_wastland_lightpool_warm_raw_01.png"
OUT = "Assets/Art/wastland/decals/decal_wastland_lightpool_warm.png"
PREVIEW = "docs/art/wastland/refs/decal_wastland_lightpool_warm_preview_4x.png"
BG = (255, 61, 255)
SIZE = (96, 96)
BANDS = [
    (145, (0x8A, 0x5A, 0x35)),  # 外圈
    (185, (0xB9, 0x8A, 0x55)),  # 中圈
    (999, (0xF2, 0xB4, 0x41)),  # 核心
]


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def band(c):
    v = lum(c)
    return next(color for limit, color in BANDS if v < limit)


im = Image.open(RAW).convert("RGBA")
px = im.load()
w, h = im.size
for y in range(h):
    for x in range(w):
        r, g, b, _ = px[x, y]
        if dist((r, g, b), BG) < 95 or (r > 140 and b > 125 and g < 120 and abs(r - b) < 100):
            px[x, y] = (0, 0, 0, 0)
        else:
            px[x, y] = (*band((r, g, b)), 255)
bbox = im.getbbox()
crop = im.crop(bbox)
cw, ch = crop.size
scale = min((SIZE[0] - 2) / cw, (SIZE[1] - 2) / ch)
tw, th = round(cw * scale), round(ch * scale)
small = crop.resize((tw, th), Image.NEAREST)  # 保留 2x2 抖动外缘
canvas = Image.new("RGBA", SIZE, (0, 0, 0, 0))
canvas.paste(small, ((SIZE[0] - tw) // 2, (SIZE[1] - th) // 2))
canvas.save(OUT)
canvas.resize((SIZE[0] * 4, SIZE[1] * 4), Image.NEAREST).save(PREVIEW)
colors = Counter(p[:3] for p in canvas.get_flattened_data() if p[3])
print("bbox", bbox, "->", (tw, th), f"centered in {SIZE}; colors:", len(colors))
for c, n in colors.most_common():
    print("  #%02X%02X%02X" % c, n)
