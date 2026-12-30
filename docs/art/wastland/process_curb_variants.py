"""由已验收的路缘/人行道/柏油瓦片合成反向路缘与四向转角，保持 6 色板与左上月光一致。"""
from PIL import Image

DIR = "Assets/Art/wastland/tiles/"
REFS = "docs/art/wastland/refs/"
CURB = DIR + "tile_wastland_curb.png"
SIDEWALK = DIR + "tile_wastland_sidewalk.png"
ASPHALT = DIR + "tile_wastland_asphalt.png"
OUT_REV = DIR + "tile_wastland_curb_reverse.png"
OUT_CORNER = DIR + "tile_wastland_curb_corner.png"

K = (0x0B, 0x0D, 0x12)
DARK = (0x1B, 0x1F, 0x2A)
D = (0x2E, 0x34, 0x40)
M = (0x4C, 0x56, 0x6A)
L = (0x6D, 0x73, 0x78)
H = (0x88, 0x92, 0xA6)
BASE = {K, DARK, D, M, L, H}


def tile(img, idx):
    return img.crop(((idx % 4) * 32, (idx // 4) * 32, (idx % 4 + 1) * 32, (idx // 4 + 1) * 32)).convert("RGB")


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def joints_of(src, x0=0, x1=32):
    return {x for y in range(13, 16) for x in range(x0, x1) if src.getpixel((x, y)) in (K, DARK, D)}


def make_reverse(src, side_src, asp_src):
    """反向路缘：上马路 / 下人行道；立面朝北不可见，画 1px 投影 + 3px 月光顶盖 + 暗缝。"""
    out = Image.new("RGB", (32, 32), M)
    road = src.crop((0, 22, 32, 32)).transpose(Image.FLIP_TOP_BOTTOM)
    for y in range(10):
        for x in range(32):
            put(out, x, y, road.getpixel((x, y)))
    # y=10 路缘投在马路上的硬边暗影（月光左上，左侧略浅）
    for x in range(32):
        put(out, x, 10, D if x < 5 else DARK)
    # y=11..13 月光顶盖（左上亮），保留原板缝
    joints = joints_of(src)
    for y in range(11, 14):
        for x in range(32):
            put(out, x, y, H if (y == 11 or x < 26) else L)
    for x in joints:
        put(out, x, 12, D)
        put(out, x, 13, D)
    # y=14 暗缝
    for x in range(32):
        put(out, x, 14, DARK)
    # y=15..31 人行道（原人行道翻转 12px + 人行道瓦片补 5px）
    side = src.crop((0, 0, 32, 12)).transpose(Image.FLIP_TOP_BOTTOM)
    for y in range(12):
        for x in range(32):
            put(out, x, 15 + y, side.getpixel((x, y)))
    for y in range(5):
        for x in range(32):
            put(out, x, 27 + y, side_src.getpixel((x, 20 + y)))
    return out


def make_corner(src, side_src, asp_src, quadrant):
    """L 型转角：人行道占 quadrant 象限，水平边按南向/北向遮挡，垂直边画 2px 顶盖 + 1px 侧面。"""
    out = Image.new("RGB", (32, 32), M)
    for y in range(32):
        for x in range(32):
            put(out, x, y, asp_src.getpixel((x, y)))

    north_side = quadrant in ("NW", "NE")   # 人行道在北：南向立面可见
    west_side = quadrant in ("NW", "SW")    # 人行道在西：东侧窄侧面可见
    hx0, hx1 = (0, 16) if west_side else (16, 32)
    vy0, vy1 = (0, 16) if north_side else (16, 32)

    # 1) 人行道象限（含板缝）
    for y in range(vy0, vy1):
        for x in range(hx0, hx1):
            put(out, x, y, side_src.getpixel((x, y)))

    # 2) 水平路缘带（10px，与标准路缘一致）
    joints = joints_of(src, hx0, hx1)
    if north_side:
        for x in range(hx0, hx1):
            put(out, x, 12, DARK)
            for y in (13, 14, 15):
                put(out, x, y, H)
            for y in range(16, 22):
                put(out, x, y, D)
        for x in joints:
            put(out, x, 13, D)
            put(out, x, 14, D)
    else:
        for x in range(hx0, hx1):
            put(out, x, 14, DARK)
            for y in (15, 16, 17):
                put(out, x, y, H if y == 15 else L)
        for x in joints:
            put(out, x, 15, D)
            put(out, x, 16, D)

    # 3) 垂直路缘带（3px：月光顶盖 2px + 侧面 1px；朝马路一侧）
    cx0, cx1 = (14, 16) if west_side else (16, 18)
    fx = 16 if west_side else 15
    for y in range(vy0, vy1):
        for x in range(cx0, cx1):
            put(out, x, y, H if x == cx0 else L)
        put(out, x=fx, y=y, c=D)

    # 4) 转角交汇：统一为顶盖 + 暗角，消除两套带交界冲突
    if north_side:
        for y in (13, 14, 15):
            for x in range(cx0, cx1):
                put(out, x, y, H)
        for x in range(cx0, cx1):
            put(out, x, 12, DARK)
    else:
        for y in (15, 16, 17):
            for x in range(cx0, cx1):
                put(out, x, y, H if y == 15 else L)
        for x in range(cx0, cx1):
            put(out, x, 14, DARK)
    put(out, fx, 16 if north_side else 17, DARK)
    return out


def main():
    curb = Image.open(CURB).convert("RGB")
    side = Image.open(SIDEWALK).convert("RGB")
    asp = Image.open(ASPHALT).convert("RGB")

    rev = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for i in range(16):
        t = make_reverse(tile(curb, i), tile(side, i), tile(asp, i))
        rev.paste(t.convert("RGBA"), ((i % 4) * 32, (i // 4) * 32))
    rev.save(OUT_REV)
    rev.resize((512, 512), Image.NEAREST).save(REFS + "tile_wastland_curb_reverse_preview_4x.png")

    # 2x2 象限块排布：左上 NW / 右上 NE / 左下 SW / 右下 SE，每象限 4 个变体
    corner = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    layout = [("NW", 0, 0), ("NE", 2, 0), ("SW", 0, 2), ("SE", 2, 2)]
    for q, bx, by in layout:
        for v in range(4):
            i = v * 4 + v  # 取不同源格做板缝变化
            t = make_corner(tile(curb, i), tile(side, i), tile(asp, i), q)
            corner.paste(t.convert("RGBA"), ((bx + v % 2) * 32, (by + v // 2) * 32))
    corner.save(OUT_CORNER)
    corner.resize((512, 512), Image.NEAREST).save(REFS + "tile_wastland_curb_corner_preview_4x.png")
    print("done")


if __name__ == "__main__":
    main()
