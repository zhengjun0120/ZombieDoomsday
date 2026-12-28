"""A 门厅地板与墙面瓦片集：按 AI 原图的冷灰大理石+琥珀金纹、石墙板+深木护墙+黄铜条构图，在 32x32 网格精确绘制。"""
from PIL import Image

TILES = "Assets/Art/wastland/tiles/"
REFS = "docs/art/wastland/refs/"
K, DARK, D, M, L, H, A, R = [(0x0B, 0x0D, 0x12), (0x1B, 0x1F, 0x2A), (0x2E, 0x34, 0x40),
                             (0x4C, 0x56, 0x6A), (0x6D, 0x73, 0x78), (0x88, 0x92, 0xA6),
                             (0xF2, 0xB4, 0x41), (0x8A, 0x5A, 0x35)]


def h(x, y, s=0):
    v = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    v = (v ^ (v >> 13)) * 1274126177 & 0xFFFFFFFF
    return (v ^ (v >> 16)) & 0xFF


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def floor_tile(v):
    """32x32 冷灰大理石方砖：4x4 大格，琥珀金纹 + 裂纹 + 缺角。"""
    im = Image.new("RGB", (32, 32), D)
    cell = 8
    for gy in range(4):
        for gx in range(4):
            x0, y0 = gx * cell, gy * cell
            base = L if (gx + gy) % 2 == 0 else M
            if v % 4 == 2 and (gx * 3 + gy * 5 + v) % 9 == 0:
                base = D
            for y in range(y0 + 1, y0 + cell):
                for x in range(x0 + 1, x0 + cell):
                    r = h(x // 4, y // 4, v + 11) % 19
                    c = base if r > 2 else (D if r < 2 else DARK)
                    # 琥珀细纹（大理石脉络）
                    if (x + y * 2 + gx * 3 + gy * 5 + v) % 31 == 0:
                        c = A if (gx + gy) % 2 == 0 else D
                    put(im, x, y, c)
    for i in range(0, 32, cell):
        for y in range(32):
            put(im, i, y, D if h(i, y, v) % 4 else DARK)
        for x in range(32):
            put(im, x, i, D if h(x, i, v) % 4 else DARK)
    # 变体裂纹与污渍
    if v % 4 == 1:
        for i in range(9):
            put(im, 12 + i, 6 + i, DARK)
    elif v % 4 == 3:
        for x in range(18, 25):
            put(im, x, 22, DARK if (x + v) % 3 else D)
    return im


def wall_tile(v):
    """32x32 门厅墙：上石墙板 + 中黄铜条 + 下深木护墙板。"""
    im = Image.new("RGB", (32, 32), D)
    for gy in range(4):
        y0 = gy * 8
        for gx in range(4):
            x0 = gx * 8
            if gy < 2:
                base = M if (gx + gy) % 2 == 0 else L
            elif gy == 2:
                base = R
            else:
                base = R if (gx + gy) % 2 == 0 else D
            for y in range(y0 + 1, y0 + 8):
                for x in range(x0 + 1, x0 + 8):
                    r = h(x // 4, y // 4, v + 41) % 17
                    c = base if r > 2 else (D if r < 2 else (H if gy < 2 else DARK))
                    if v % 4 == 1 and (gx, gy) == (1, 0):
                        c = DARK if (x + y) % 7 == 0 else c
                    if v % 4 == 2 and (gx, gy) == (2, 3):
                        c = M
                    if v % 4 == 3 and (gx, gy) == (3, 1):
                        c = DARK if (x - y) % 6 == 0 else c
                    put(im, x, y, c)
    for i in range(0, 32, 8):
        for y in range(32):
            put(im, i, y, D)
        for x in range(32):
            put(im, x, i, D)
    # 黄铜装饰条（石墙与木护墙之间）
    for x in range(32):
        put(im, x, 15, A if x % 7 else H)
        put(im, x, 16, DARK)
    return im


def build(fn, out, preview, name):
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for v in range(16):
        sheet.paste(fn(v).convert("RGBA"), ((v % 4) * 32, (v // 4) * 32))
    sheet.save(out)
    sheet.resize((512, 512), Image.NEAREST).save(preview)
    from collections import Counter
    print(name, "colors", len(Counter(p[:3] for p in sheet.get_flattened_data() if p[3])))


if __name__ == "__main__":
    build(floor_tile, TILES + "tile_wastland_lobby_floor.png", REFS + "tile_wastland_lobby_floor_preview_4x.png", "lobby_floor")
    build(wall_tile, TILES + "tile_wastland_lobby_wall.png", REFS + "tile_wastland_lobby_wall_preview_4x.png", "lobby_wall")
