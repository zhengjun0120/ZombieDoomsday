"""v1.2 处理流程：2048 raw -> 抠洋红底 -> 整数倍最近邻降采样 -> 23 色板内限色 -> 清像素。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/prop_wastland_wreck_car_up_left_raw_01.png"
OUT = "Assets/Art/wastland/props/prop_wastland_wreck_car_up_left.png"
PREVIEW = "docs/art/wastland/refs/prop_wastland_wreck_car_up_left_preview_6x.png"

SIZE = (96, 64)
# 10 色夜景子集（全部来自 v0.2 23 色板；96x64 上限 12 色）
PALETTE = [
    (0x0B, 0x0D, 0x12),  # 描边 / 最深阴影
    (0x1B, 0x1F, 0x2A),  # 暗部 / 轮胎阴影
    (0x2E, 0x34, 0x40),  # 玻璃暗部 / 车身暗面
    (0x4C, 0x56, 0x6A),  # 车身主色
    (0x6D, 0x73, 0x78),  # 车身受光面
    (0x88, 0x92, 0xA6),  # 月光顶面高光 / 裂纹亮边
    (0x8A, 0x5A, 0x35),  # 锈迹
    (0xF2, 0xB4, 0x41),  # 琥珀车灯 / 警示条
    (0xE8, 0x47, 0x3F),  # 尾灯红
    (0x6A, 0xD6, 0xD8),  # 碎玻璃青色反光
]
BG = (231, 23, 205)


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def nearest(c):
    # 夜景压暗系数：避免车身整体吸附到最亮的 #8892A6
    r, g, b = c[0] * 0.86, c[1] * 0.86, c[2] * 0.86
    # 保护高饱和的青/红/琥珀发光色不被压暗
    if max(c) - min(c) > 70:
        r, g, b = c
    return min(PALETTE, key=lambda p: dist((r, g, b), p))


def key_out(im):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            if dist((r, g, b), BG) < 95 or (r > 140 and b > 125 and g < 120 and abs(r - b) < 100):
                px[x, y] = (0, 0, 0, 0)
            else:
                px[x, y] = (r, g, b, 255)
    src = im.copy().load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if src[x, y][3] == 0:
                continue
            near_bg = any(src[x + dx, y + dy][3] == 0 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)))
            r, g, b, _ = src[x, y]
            if near_bg and r > 110 and b > 95 and g < r * 0.55 and g < b * 0.55:
                px[x, y] = (0, 0, 0, 0)
    return im


def cleanup(im):
    px = im.load()
    w, h = im.size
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
    # 删孤立噪点 / 填内部单像素洞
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


def block_mode(crop, tw, th):
    """按目标像素块取主色降采样（清像素阶段的去噪取舍），保留硬边与 1px 轮廓。"""
    src = crop.load()
    sw, sh = crop.size
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    dst = out.load()
    for y in range(th):
        y0, y1 = y * sh // th, (y + 1) * sh // th
        for x in range(tw):
            x0, x1 = x * sw // tw, (x + 1) * sw // tw
            cnt = Counter()
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    r, g, b, a = src[xx, yy]
                    if a:
                        cnt[(r, g, b)] += 1
            if sum(cnt.values()) < (x1 - x0) * (y1 - y0) * 0.5:
                continue
            q = Counter()
            for c, n in cnt.items():
                q[nearest(c)] += n
            dst[x, y] = (*q.most_common(1)[0][0], 255)
    return out


def main():
    im = Image.open(RAW).convert("RGBA")
    im = key_out(im)
    bbox = im.getbbox()
    crop = im.crop(bbox)
    cw, ch = crop.size
    scale = min((SIZE[0] - 2) / cw, (SIZE[1] - 2) / ch)
    tw, th = max(1, round(cw * scale)), max(1, round(ch * scale))
    small = block_mode(crop, tw, th)
    canvas = Image.new("RGBA", SIZE, (0, 0, 0, 0))
    canvas.paste(small, ((SIZE[0] - tw) // 2, (SIZE[1] - th) // 2))
    final = cleanup(canvas)
    final.save(OUT)
    final.resize((SIZE[0] * 6, SIZE[1] * 6), Image.NEAREST).save(PREVIEW)
    colors = Counter(p[:3] for p in final.get_flattened_data() if p[3])
    print("bbox", bbox, "->", (tw, th), f"centered in {SIZE}; colors:", len(colors))
    for c, n in colors.most_common():
        print("  #%02X%02X%02X" % c, n)


if __name__ == "__main__":
    main()
