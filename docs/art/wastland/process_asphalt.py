"""柏油马路瓦片集：从 raw 纹理的不同相位裁 16 块，块主色降采样到 32x32，6 色低对比夜景沥青。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/tile_wastland_asphalt_raw_01.png"
OUT = "Assets/Art/wastland/tiles/tile_wastland_asphalt.png"
PREVIEW = "docs/art/wastland/refs/tile_wastland_asphalt_preview_4x.png"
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
    # 16 个不同相位/位置的 448x448 裁切（raw 纹理约每 512px 重复，错位裁切得到不同裂纹与斑块组合）；
    # 所有格共用同一沥青基色 #4C566A，随机铺设时底色无缝，裂纹自然断开。
    boxes = [
        (0, 0), (176, 64), (352, 128), (96, 256),
        (272, 320), (448, 384), (64, 512), (240, 576),
        (416, 640), (128, 768), (304, 832), (32, 960),
        (208, 1024), (384, 1088), (160, 1216), (336, 1280),
    ]
    for i, (x0, y0) in enumerate(boxes):
        crop = raw.crop((x0, y0, x0 + 448, y0 + 448))
        tile = despeckle(block_mode(crop, 32, 32))
        sheet.paste(tile.convert("RGBA"), ((i % 4) * 32, (i // 4) * 32))
        print(f"{i:02d} colors={len(set(tile.get_flattened_data()))}")
    sheet.save(OUT)
    sheet.resize((512, 512), Image.NEAREST).save(PREVIEW)


if __name__ == "__main__":
    main()
