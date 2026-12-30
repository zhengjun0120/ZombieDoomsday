"""四向墙壁瓦片集：按 AI 原图的砖墙/破窗/裂纹构图，在 32x32 像素网格上精确绘制四向各 4 变体。"""
from PIL import Image

OUT = "Assets/Art/wastland/tiles/tile_wastland_wall.png"
PREVIEW = "docs/art/wastland/refs/tile_wastland_wall_preview_4x.png"
K, DARK, D, M, L, H = [(0x0B, 0x0D, 0x12), (0x1B, 0x1F, 0x2A), (0x2E, 0x34, 0x40),
                       (0x4C, 0x56, 0x6A), (0x6D, 0x73, 0x78), (0x88, 0x92, 0xA6)]


def h(x, y, salt=0):
    v = (x * 374761393 + y * 668265263 + salt * 1442695041) & 0xFFFFFFFF
    v = (v ^ (v >> 13)) * 1274126177 & 0xFFFFFFFF
    return (v ^ (v >> 16)) & 0xFF


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def asphalt(im, x0, y0, x1, y1, salt):
    """与 tile_wastland_asphalt 同色阶的柏油：主色 M + 少量 D/L 颗粒。"""
    for y in range(y0, y1):
        for x in range(x0, x1):
            r = h(x, y, salt) % 23
            c = M if r > 2 else (D if r < 2 else L)
            put(im, x, y, c)


def brick_face(im, x0, y0, x1, y1, variant, back=False, salt=0):
    """4x2 错缝砖墙；back=True 时整体暗一级、无窗。"""
    for y in range(y0, y1):
        row = (y - y0) // 2
        for x in range(x0, x1):
            bx = (x - x0 + (row % 2) * 2) % 4
            by = (y - y0) % 2
            if by == 1 or bx == 0:
                c = DARK if not back else K
            else:
                r = h(x // 4, row, salt + variant) % 11
                if back:
                    c = D if r > 2 else DARK
                else:
                    c = M if r > 2 else (L if r > 0 else D)
            put(im, x, y, c)
    # 变体细节
    if not back:
        # 暗窗洞（除 clean 变体）
        if variant in (1, 2, 3):
            wx = 3 + variant * 6
            wy = y0 + 5
            for y in range(wy, wy + 4):
                for x in range(wx, wx + 4):
                    put(im, x, y, K if (x in (wx, wx + 3) or y in (wy, wy + 3)) else DARK)
            put(im, wx + 1, wy + 1, D)
        # 裂纹 / 缺角 / 外露钢筋
        if variant == 1:
            for i in range(8):
                put(im, 18 + i, y0 + 2 + i, DARK)
        elif variant == 2:
            for x in range(x0 + 2, x0 + 8):
                put(im, x, y1 - 1, DARK)
            for y in range(y1 - 5, y1):
                put(im, x0 + 2, y, DARK)
        elif variant == 3:
            put(im, x0 + 22, y0 + 3, D)
            put(im, x0 + 23, y0 + 2, D)
            put(im, x0 + 24, y0 + 1, D)


def north(variant):
    im = Image.new("RGB", (32, 32), M)
    for x in range(32):
        put(im, x, 0, H if x < 26 else L)
        put(im, x, 1, H if (x % 5) else L)
        put(im, x, 2, DARK)
    brick_face(im, 0, 3, 32, 20, variant, salt=11)
    for x in range(32):
        put(im, x, 20, DARK)
    asphalt(im, 0, 21, 32, 32, 21 + variant)
    return im


def south(variant):
    im = Image.new("RGB", (32, 32), M)
    asphalt(im, 0, 0, 32, 11, 31 + variant)
    for x in range(32):
        put(im, x, 11, D if x < 5 else DARK)
        put(im, x, 12, H if (x < 26 or x % 4) else L)
        put(im, x, 13, L if x % 5 else H)
        put(im, x, 14, DARK)
    brick_face(im, 0, 15, 32, 32, variant, back=True, salt=41)
    return im


def west(variant):
    im = Image.new("RGB", (32, 32), M)
    asphalt(im, 8, 0, 32, 32, 51 + variant)
    for y in range(32):
        put(im, 0, y, H if y < 28 else L)
        put(im, 1, y, L if y % 5 else H)
        put(im, 2, y, DARK)
        for x in range(3, 8):
            c = D if (y // 2 + x) % 4 else DARK
            put(im, x, y, c)
    for y in range(2, 32, 2):
        put(im, 3, y, DARK)
        put(im, 7, y, DARK)
    if variant == 1:
        for i in range(6):
            put(im, 5, 8 + i, DARK)
    elif variant == 3:
        put(im, 4, 6, D)
        put(im, 5, 5, D)
    return im


def east(variant):
    im = Image.new("RGB", (32, 32), M)
    asphalt(im, 0, 0, 24, 32, 61 + variant)
    for y in range(32):
        for x in range(25, 30):
            c = D if (y // 2 + x) % 4 else DARK
            put(im, x, y, c)
        put(im, 24, y, DARK)
        put(im, 30, y, L if y % 5 else H)
        put(im, 31, y, H if y < 28 else L)
    for y in range(2, 32, 2):
        put(im, 25, y, DARK)
        put(im, 29, y, DARK)
    if variant == 2:
        for y in range(10, 16):
            put(im, 27, y, DARK)
    return im


def main():
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    funcs = [north, south, west, east]
    for row, fn in enumerate(funcs):
        for col in range(4):
            t = fn(col)
            sheet.paste(t.convert("RGBA"), (col * 32, row * 32))
            print(f"row{row} col{col} colors={len(set(t.get_flattened_data()))}")
    sheet.save(OUT)
    sheet.resize((512, 512), Image.NEAREST).save(PREVIEW)


if __name__ == "__main__":
    main()
