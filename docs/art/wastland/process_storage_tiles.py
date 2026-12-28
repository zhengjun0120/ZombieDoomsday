"""B 储藏室地板与墙面瓦片集：按 AI 原图的水泥地＋琥珀安全线、水泥砖墙＋木梁＋警示条构图，在 32x32 网格精确绘制。"""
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
    """32x32 仓库水泥地：8x8 分块、膨胀缝、琥珀安全线、油渍与木屑。"""
    im = Image.new("RGB", (32, 32), M)
    for y in range(32):
        for x in range(32):
            r = h(x // 4, y // 4, v + 17) % 19
            c = M if r > 2 else (D if r < 2 else L)
            # 膨胀缝（8px 网格）
            if x % 8 == 0 or y % 8 == 0:
                c = D if h(x, y, v) % 4 else DARK
            put(im, x, y, c)
    # 琥珀安全线（部分格）+ 油渍/木屑（变体）
    if v % 4 in (0, 2):
        ly = 4 + (v % 3) * 8
        for x in range(2, 30):
            if (x + v) % 7 != 0:
                put(im, x, ly, A if (x + v) % 5 else D)
                put(im, x, ly + 1, D)
    if v % 4 == 1:
        for y in range(18, 24):
            for x in range(18, 25):
                if (x - 21) ** 2 + (y - 21) ** 2 < 9:
                    put(im, x, y, DARK if (x + y) % 3 else D)
    elif v % 4 == 3:
        for i in range(6):
            put(im, 6 + i, 24 + (i % 2), R if i % 2 else D)
    return im


def wall_tile(v):
    """32x32 仓库墙：水泥砖 + 深木立柱 + 琥珀黄黑警示条。"""
    im = Image.new("RGB", (32, 32), D)
    for gy in range(4):
        y0 = gy * 8
        for gx in range(4):
            x0 = gx * 8
            base = M if (gx + gy + v) % 2 == 0 else L
            for y in range(y0 + 1, y0 + 8):
                for x in range(x0 + 1, x0 + 8):
                    r = h(x // 4, y // 4, v + 43) % 17
                    c = base if r > 2 else (D if r < 2 else H)
                    if v % 4 == 1 and (gx, gy) == (1, 1):
                        c = DARK if (x + y) % 7 == 0 else c
                    if v % 4 == 2 and (gx, gy) == (2, 2):
                        c = D if (x + y) % 5 else DARK
                    put(im, x, y, c)
    for i in range(0, 32, 8):
        for y in range(32):
            put(im, i, y, D)
        for x in range(32):
            put(im, x, i, D)
    # 深木立柱（每格右缘）与琥珀警示条
    for y in range(32):
        put(im, 30, y, R if y % 3 else DARK)
        put(im, 31, y, DARK)
    wy = 19 + (v % 2) * 2
    for x in range(32):
        put(im, x, wy, A if (x // 3 + v) % 2 == 0 else K)
        put(im, x, wy + 1, DARK)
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
    build(floor_tile, TILES + "tile_wastland_storage_floor.png", REFS + "tile_wastland_storage_floor_preview_4x.png", "storage_floor")
    build(wall_tile, TILES + "tile_wastland_storage_wall.png", REFS + "tile_wastland_storage_wall_preview_4x.png", "storage_wall")
