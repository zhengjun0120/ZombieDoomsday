"""按 wastland_ai_pixel_spec.md 处理报废汽车：抠底 -> 最近邻降采样 -> 23 色限色 -> 清像素。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/prop_wastland_wreck_car_raw_01.png"
OUT = "Assets/Art/wastland/props/prop_wastland_wreck_car.png"
PREVIEW = "docs/art/wastland/refs/prop_wastland_wreck_car_preview_8x.png"

# 6 色夜景子集（全部来自 v0.2 23 色板）
PALETTE = [
    (0x0B, 0x0D, 0x12),  # 描边 / 车窗暗部
    (0x2E, 0x34, 0x40),  # 车身暗面 / 轮胎
    (0x4C, 0x56, 0x6A),  # 车身主色
    (0x88, 0x92, 0xA6),  # 月光高光 / 玻璃裂纹
    (0x8A, 0x5A, 0x35),  # 锈迹 / 熄灭的尾灯
    (0xF2, 0xB4, 0x41),  # 琥珀车灯 / 警示条
]
BG = (235, 40, 221)


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def nearest(c):
    return min(PALETTE, key=lambda p: dist(c, p))


def key_out(im):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            if dist((r, g, b), BG) < 90 or (r > 145 and b > 130 and g < 125 and abs(r - b) < 95):
                px[x, y] = (0, 0, 0, 0)
            else:
                px[x, y] = (r, g, b, 255)
    # 清理洋红溢色边缘
    src = im.copy().load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if src[x, y][3] == 0:
                continue
            near_bg = any(src[x + dx, y + dy][3] == 0 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)))
            r, g, b, _ = src[x, y]
            if near_bg and r > 110 and b > 100 and g < r * 0.6 and g < b * 0.6:
                px[x, y] = (0, 0, 0, 0)
    return im


def cleanup(im):
    px = im.load()
    w, h = im.size
    # 先量化
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (*nearest((r, g, b)), 255)
    # 1px 外描边
    src = im.copy().load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0:
                continue
            if any(
                x + dx < 0 or x + dx >= w or y + dy < 0 or y + dy >= h or src[x + dx, y + dy][3] == 0
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1))
            ):
                px[x, y] = (*PALETTE[0], 255)
    # 删除孤立噪点 / 填内部单像素洞
    for _ in range(2):
        src = im.copy().load()
        for y in range(h):
            for x in range(w):
                if src[x, y][3] == 0:
                    nbrs = [src[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                            if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h]
                    opaque = [n[:3] for n in nbrs if n[3]]
                    if len(opaque) >= 6:
                        px[x, y] = (*Counter(opaque).most_common(1)[0][0], 255)
                else:
                    c = src[x, y][:3]
                    nbrs = [src[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                            if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h and src[x + dx, y + dy][3]]
                    if not any(n[:3] == c for n in nbrs) and c != PALETTE[0]:
                        if nbrs:
                            px[x, y] = (*Counter(n[:3] for n in nbrs).most_common(1)[0][0], 255)
    return im


def main():
    im = Image.open(RAW).convert("RGBA")
    im = key_out(im)
    bbox = im.getbbox()
    crop = im.crop(bbox)
    cw, ch = crop.size
    scale = min(30 / cw, 30 / ch)
    tw, th = max(1, round(cw * scale)), max(1, round(ch * scale))
    small = crop.resize((tw, th), Image.NEAREST)
    canvas = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    canvas.paste(small, ((32 - tw) // 2, (32 - th) // 2))
    final = cleanup(canvas)
    final.save(OUT)
    final.resize((256, 256), Image.NEAREST).save(PREVIEW)
    colors = Counter(p[:3] for p in final.getdata() if p[3])
    print("bbox", bbox, "->", (tw, th), "centered in 32x32")
    print("colors:", len(colors))
    for c, n in colors.most_common():
        print("  #%02X%02X%02X" % c, n)


if __name__ == "__main__":
    main()
