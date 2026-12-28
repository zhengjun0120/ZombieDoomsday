"""便利店室内地板与瓷砖墙瓦片集：按 AI 原图的红白棋盘/红条瓷砖构图，在 32x32 网格精确绘制 4x4 各 16 格。"""
from PIL import Image

TILES = "Assets/Art/wastland/tiles/"
REFS = "docs/art/wastland/refs/"
K, DARK, D, M, L, H, W, RED = [(0x0B, 0x0D, 0x12), (0x1B, 0x1F, 0x2A), (0x2E, 0x34, 0x40),
                               (0x4C, 0x56, 0x6A), (0x6D, 0x73, 0x78), (0x88, 0x92, 0xA6),
                               (0xD8, 0xDE, 0xE9), (0xB8, 0x23, 0x32)]


def h(x, y, s=0):
    v = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    v = (v ^ (v >> 13)) * 1274126177 & 0xFFFFFFFF
    return (v ^ (v >> 16)) & 0xFF


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def floor_tile(variant):
    """32x32 棋盘瓷砖地板：4x4 大格，交替 L/M，部分格褪色红，砖缝 D。"""
    im = Image.new("RGB", (32, 32), D)
    cell = 8
    for gy in range(4):
        for gx in range(4):
            x0, y0 = gx * cell, gy * cell
            base = L if (gx + gy) % 2 == 0 else M
            # 褪色红格（按变体分布）
            if variant % 4 in (1, 2, 3) and (gx * 3 + gy * 5 + variant * 3) % 7 == 0:
                base = RED if (gx + gy) % 2 == 0 else D
            for y in range(y0 + 1, y0 + cell):
                for x in range(x0 + 1, x0 + cell):
                    r = h(x // 4, y // 4, variant + 7) % 19
                    c = base if r > 2 else (D if r < 2 else DARK)
                    # 变体 1/2/3 的裂纹、缺砖、污渍
                    if variant % 4 == 1 and (gx, gy) == (1, 2):
                        c = DARK if (x + y) % 9 == 0 else c
                    if variant % 4 == 2 and (gx, gy) == (2, 1):
                        c = D if (x + y) % 5 else DARK
                    if variant % 4 == 3 and (gx, gy) == (3, 3):
                        c = D if (x - y) % 7 else DARK
                    put(im, x, y, c)
    # 砖缝 1px
    for i in range(0, 32, cell):
        for y in range(32):
            put(im, i, y, D if h(i, y, variant) % 4 else DARK)
        for x in range(32):
            put(im, x, i, D if h(x, i, variant) % 4 else DARK)
    return im


def wall_tile(variant):
    """32x32 便利店瓷砖墙：骨白瓷砖 + 中部褪色红横条 + 砖缝 + 破损变体。"""
    im = Image.new("RGB", (32, 32), D)
    for gy in range(4):
        y0 = gy * 8
        for gx in range(4):
            x0 = gx * 8
            base = W if gy in (0, 1, 3) else L
            if gy == 2:
                base = RED if (gx + variant * 2) % 3 else M
            for y in range(y0 + 1, y0 + 8):
                for x in range(x0 + 1, x0 + 8):
                    r = h(x // 4, y // 4, variant + 31) % 17
                    c = base if r > 2 else (D if r < 2 else H)
                    if variant % 4 == 1 and (gx, gy) == (1, 1):
                        c = DARK if (x + y) % 7 == 0 else c
                    if variant % 4 == 2 and (gx, gy) == (2, 3):
                        c = M  # 缺砖露水泥
                    if variant % 4 == 3 and (gx, gy) == (3, 0):
                        c = DARK if (x - y) % 6 == 0 else c
                    put(im, x, y, c)
    for i in range(0, 32, 8):
        for y in range(32):
            put(im, i, y, D)
        for x in range(32):
            put(im, x, i, D)
    return im


def build(fn, out, preview, name):
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for v in range(16):
        t = fn(v)
        sheet.paste(t.convert("RGBA"), ((v % 4) * 32, (v // 4) * 32))
    sheet.save(out)
    sheet.resize((512, 512), Image.NEAREST).save(preview)
    from collections import Counter
    print(name, "colors", len(Counter(p[:3] for p in sheet.get_flattened_data() if p[3])))


if __name__ == "__main__":
    build(floor_tile, TILES + "tile_wastland_store_floor.png", REFS + "tile_wastland_store_floor_preview_4x.png", "floor")
    build(wall_tile, TILES + "tile_wastland_store_wall.png", REFS + "tile_wastland_store_wall_preview_4x.png", "wall")
