"""Wastland v1.2 通用后处理：抠洋红底 -> 块主色降采样 -> 23 色板限色 -> 1px 描边与清像素。

用法:
  python docs/art/wastland/process_asset.py <raw.png> <out.png> <preview.png> \
      --size 64x64 --palette 0B0D12,1B1F2A,2E3440,4C566A,6D7378,8892A6,8A5A35,F2B441
"""
import argparse
from collections import Counter
from PIL import Image


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def parse_hex(s):
    s = s.strip().lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def key_out(im, bg):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            if dist((r, g, b), bg) < 95 or (r > 140 and b > 125 and g < 120 and abs(r - b) < 100):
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


def detect_bg(im):
    w, h = im.size
    px = im.load()
    c = Counter()
    for y in range(0, h, 8):
        for x in list(range(0, min(200, w), 8)) + list(range(max(0, w - 200), w, 8)):
            c[px[x, y][:3]] += 1
    return c.most_common(1)[0][0]


def block_mode(crop, tw, th, nearest, darken):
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
                q[nearest(c, darken)] += n
            dst[x, y] = (*q.most_common(1)[0][0], 255)
    return out


def cleanup(im, nearest, palette, darken):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (*nearest((r, g, b), darken), 255)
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
                px[x, y] = (*palette[0], 255)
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
                    if not any(n[:3] == c for n in nbrs) and c != palette[0]:
                        if nbrs:
                            px[x, y] = (*Counter(n[:3] for n in nbrs).most_common(1)[0][0], 255)
    return im


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("raw")
    ap.add_argument("out")
    ap.add_argument("preview")
    ap.add_argument("--size", default="64x64")
    ap.add_argument("--palette", required=True, help="逗号分隔的 hex 色值，第 1 个为描边色")
    ap.add_argument("--darken", type=float, default=0.86, help="夜景压暗系数，饱和色自动豁免")
    ap.add_argument("--preview-scale", type=int, default=6)
    args = ap.parse_args()
    palette = [parse_hex(c) for c in args.palette.split(",")]
    W, H = (int(v) for v in args.size.lower().split("x"))

    def nearest(c, darken):
        r, g, b = c
        if max(c) - min(c) <= 70:
            r, g, b = r * darken, g * darken, b * darken
        return min(palette, key=lambda p: dist((r, g, b), p))

    im = Image.open(args.raw).convert("RGBA")
    bg = detect_bg(im)
    im = key_out(im, bg)
    bbox = im.getbbox()
    crop = im.crop(bbox)
    cw, ch = crop.size
    scale = min((W - 2) / cw, (H - 2) / ch)
    tw, th = max(1, round(cw * scale)), max(1, round(ch * scale))
    small = block_mode(crop, tw, th, nearest, args.darken)
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas.paste(small, ((W - tw) // 2, (H - th) // 2))
    final = cleanup(canvas, nearest, palette, args.darken)
    final.save(args.out)
    final.resize((W * args.preview_scale, H * args.preview_scale), Image.NEAREST).save(args.preview)
    colors = Counter(p[:3] for p in final.get_flattened_data() if p[3])
    print("bg", "#%02X%02X%02X" % bg, "bbox", bbox, "->", (tw, th), f"centered in {W}x{H}; colors:", len(colors))
    for c, n in colors.most_common():
        print("  #%02X%02X%02X" % c, n)


if __name__ == "__main__":
    main()
