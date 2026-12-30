"""从街景 raw 人工裁切并修成 4x4 瓦片集（每格 32x32，PPU 32，每格 <=6 色，全部来自 v0.2 23 色板）。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/tile_wastland_raw_01.png"
OUT = "Assets/Art/wastland/tiles/tile_wastland.png"
PREVIEW = "docs/art/wastland/refs/tile_wastland_preview_4x.png"

COOL = ["0B0D12", "1B1F2A", "2E3440", "4C566A", "6D7378", "8892A6"]
STRIPE = ["0B0D12", "2E3440", "4C566A", "6D7378", "8892A6", "D8DEE9"]
PUDDLE = ["0B0D12", "1B1F2A", "2E3440", "4C566A", "F2B441", "6AD6D8"]
DUST = ["0B0D12", "1B1F2A", "2E3440", "4C566A", "8A5A35", "B98A55"]

# (名称, 预览图 512x512 上的 x0,y0,w,h, 调色板)
TILES = [
    ("asphalt_clean",   (64,  128, 48, 48), COOL),
    ("asphalt_crack",   (64,  180, 48, 48), COOL),
    ("crosswalk",       (280, 16,  48, 48), STRIPE),
    ("stop_line",       (384, 72,  48, 48), STRIPE),
    ("sidewalk",        (128, 128, 48, 48), COOL),
    ("curb",            (0,   136, 48, 48), COOL),
    ("puddle",          (272, 176, 48, 48), PUDDLE),
    ("manhole",         (422, 144, 64, 64), COOL),
    ("rubble",          (0,   256, 64, 64), COOL),
    ("weeds",           (128, 256, 64, 64), DUST),
    ("wall_top",        (256, 256, 48, 48), COOL),
    ("wall_front",      (320, 288, 48, 48), COOL),
    ("wall_corner",     (256, 288, 48, 48), COOL),
    ("wall_side",       (384, 256, 48, 48), COOL),
    ("doorway",         (256, 384, 64, 64), COOL),
    ("paper_dust",      (384, 384, 64, 64), DUST),
]


def rgb(s):
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def block_mode(crop, tw, th, palette):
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
                    r, g, b = src[xx, yy]
                    r, g, b = r * 0.86, g * 0.86, b * 0.86
                    if max(r, g, b) - min(r, g, b) > 70:
                        r, g, b = src[xx, yy]
                    cnt[min(palette, key=lambda p: dist((r, g, b), p))] += 1
            dst[x, y] = cnt.most_common(1)[0][0]
    return out


def despeckle(im, palette):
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
    for idx, (name, (x0, y0, w, h), pal_hex) in enumerate(TILES):
        pal = [rgb(c) for c in pal_hex]
        crop = raw.crop((x0 * 4, y0 * 4, (x0 + w) * 4, (y0 + h) * 4))
        tile = despeckle(block_mode(crop, 32, 32, pal), pal)
        sheet.paste(tile.convert("RGBA"), ((idx % 4) * 32, (idx // 4) * 32))
        n = len(set(tile.get_flattened_data()))
        print(f"{idx:02d} {name:14s} colors={n}  {pal_hex[0]}..{pal_hex[-1]}")
    sheet.save(OUT)
    sheet.resize((512, 512), Image.NEAREST).save(PREVIEW)


if __name__ == "__main__":
    main()
