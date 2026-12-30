"""人行道瓦片集：按 raw 的 4x4 混凝土板格各裁 512x512 -> 32x32，6 色冷调低对比。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/tile_wastland_sidewalk_raw_01.png"
OUT = "Assets/Art/wastland/tiles/tile_wastland_sidewalk.png"
PREVIEW = "docs/art/wastland/refs/tile_wastland_sidewalk_preview_4x.png"
PALETTE = [tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))
           for c in ("0B0D12", "1B1F2A", "2E3440", "4C566A", "6D7378", "8892A6")]


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def nearest(c):
    r, g, b = c[0] * 0.86, c[1] * 0.86, c[2] * 0.86
    return min(PALETTE, key=lambda p: dist((r, g, b), p))


def block_mode(crop, tw, th):
    src = crop.load()
    sw, sh = crop.size
    out = Image.new("RGB", (tw, th))
    dst = out.load()
    for y in range(th):
        y0, y1 = y * sh // th, (y + 1) * sh // th
        for x in range(tw):
            x0, x1 = x * sw // tw, (x + 1) * sw // tw
            cnt = Counter()
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    cnt[nearest(src[xx, yy])] += 1
            dst[x, y] = cnt.most_common(1)[0][0]
    return out


def despeckle(im):
    px = im.load()
    w, h = im.size
    for _ in range(2):
        src = im.copy().load()
        for y in range(h):
            for x in range(w):
                c = src[x, y]
                nbrs = [src[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                        if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h]
                if not any(n == c for n in nbrs):
                    px[x, y] = Counter(nbrs).most_common(1)[0][0]
    return im


def main():
    raw = Image.open(RAW).convert("RGB")
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for row in range(4):
        for col in range(4):
            crop = raw.crop((col * 512, row * 512, (col + 1) * 512, (row + 1) * 512))
            tile = despeckle(block_mode(crop, 32, 32))
            sheet.paste(tile.convert("RGBA"), (col * 32, row * 32))
            print(f"r{row}c{col} colors={len(set(tile.get_flattened_data()))}")
    sheet.save(OUT)
    sheet.resize((512, 512), Image.NEAREST).save(PREVIEW)


if __name__ == "__main__":
    main()
