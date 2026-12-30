"""四向墙壁边缘瓦片集（户外 + 便利店 + A门厅 + B储藏室 + C实验区 + D军械库）。

每套 4x4 共 16 格（128x128，32x32/格，PPU 32）：
  行1 北墙（月光顶盖 + 可见正面 + 地面）
  行2 南墙（地面 + 投影 + 窄顶盖 + 暗背面）
  行3 西墙（月光顶盖 + 5px 东向窄侧面 + 地面）
  行4 东墙（地面 + 5px 西向窄侧面 + 月光顶盖）
月光统一左上；每向 4 变体（完整、裂纹、缺砖、破损/管线）。
"""
from PIL import Image

DIR = "Assets/Art/wastland/tiles/"
REFS = "docs/art/wastland/refs/"
K, DARK, D, M, L, H, W = [(0x0B, 0x0D, 0x12), (0x1B, 0x1F, 0x2A), (0x2E, 0x34, 0x40),
                          (0x4C, 0x56, 0x6A), (0x6D, 0x73, 0x78), (0x88, 0x92, 0xA6),
                          (0xD8, 0xDE, 0xE9)]
R, WDL, A, RED, BLUE, CYAN, GREEN = [(0x8A, 0x5A, 0x35), (0xB9, 0x8A, 0x55), (0xF2, 0xB4, 0x41),
                                     (0xE8, 0x47, 0x3F), (0x3D, 0x6F, 0xB6), (0x6A, 0xD6, 0xD8),
                                     (0x84, 0xB9, 0x4A)]
BLOOD = (0xB8, 0x23, 0x32)

# 每套墙：文件、地面主色、墙面主色、强调色、纹样、暗部色
AREAS = {
    "outdoor": dict(file="tile_wastland_wall.png", ground=M, face=M, face2=D, accent=R,
                    pattern="brick", seam=DARK, cap=H),
    "store":   dict(file="tile_wastland_store_wall_4dir.png", ground=L, face=W, face2=L, accent=BLOOD,
                    pattern="tile", seam=D, cap=H),
    "lobby":   dict(file="tile_wastland_lobby_wall_4dir.png", ground=L, face=M, face2=L, accent=A,
                    pattern="panel", seam=D, cap=H, trim=R),
    "storage": dict(file="tile_wastland_storage_wall_4dir.png", ground=M, face=M, face2=L, accent=A,
                    pattern="block", seam=D, cap=H, trim=R),
    "lab":     dict(file="tile_wastland_lab_wall_4dir.png", ground=M, face=BLUE, face2=D, accent=CYAN,
                    pattern="panel", seam=DARK, cap=H, trim=GREEN),
    "armory":  dict(file="tile_wastland_armory_wall_4dir.png", ground=M, face=M, face2=L, accent=RED,
                    pattern="armor", seam=DARK, cap=H),
}


def h(x, y, s=0):
    v = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    v = (v ^ (v >> 13)) * 1274126177 & 0xFFFFFFFF
    return (v ^ (v >> 16)) & 0xFF


def put(im, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        im.putpixel((x, y), c)


def ground(im, y0, y1, cfg, v):
    """地面纹理：与主地面瓦片同色阶，低对比。"""
    base = cfg["ground"]
    for y in range(y0, y1):
        for x in range(32):
            r = h(x // 4, y // 4, v + 7) % 19
            c = base if r > 2 else (D if r < 2 else L)
            put(im, x, y, c)


def face_color(cfg, x, y, v, variant, back=False):
    """按区域纹样返回墙面像素颜色。"""
    pat = cfg["pattern"]
    if pat == "brick":
        row = y // 4
        bx = (x + (row % 2) * 3) % 6
        by = y % 4
        if by == 0 or bx == 0:
            c = cfg["seam"]
        else:
            c = cfg["face"] if h(x // 3, row, v + 3) % 9 > 2 else cfg["face2"]
    elif pat == "tile":
        row, col = y // 8, (x + (y // 8 % 2) * 4) // 8
        if y % 8 == 0 or (x + (y // 8 % 2) * 4) % 8 == 0:
            c = cfg["seam"]
        else:
            c = cfg["face"] if row != 2 else cfg["accent"]
            if row == 2 and h(x // 4, row, v) % 7 == 0:
                c = M
    elif pat == "panel":
        row, col = y // 8, x // 8
        if y % 8 == 0 or x % 8 == 0:
            c = cfg["seam"]
        else:
            c = cfg["face"] if (row + col) % 2 == 0 else cfg["face2"]
            if y in (14, 15):
                c = cfg["accent"]  # 黄铜条 / 青灯带
            elif pat == "panel" and "trim" in cfg and y >= 22:
                c = cfg["trim"] if y % 3 else DARK  # 深木护墙 / 毒绿管线
    elif pat == "block":
        row, col = y // 8, (x + (y // 8 % 2) * 4) // 8
        if y % 8 == 0 or (x + (y // 8 % 2) * 4) % 8 == 0:
            c = cfg["seam"]
        else:
            c = cfg["face"] if h(x // 4, y // 4, v + 9) % 9 > 2 else cfg["face2"]
            if x >= 28:
                c = cfg["trim"] if y % 3 else DARK  # 木立柱
            if y in (19, 20):
                c = cfg["accent"] if (x // 3 + v) % 2 == 0 else K  # 黄黑警示条
    else:  # armor
        row, col = y // 8, x // 8
        if y % 8 == 0 or x % 8 == 0:
            c = cfg["seam"]
        else:
            c = cfg["face"] if (row + col) % 2 == 0 else cfg["face2"]
            if (x % 8 == 2 or x % 8 == 6) and (y % 8 == 2 or y % 8 == 6):
                c = K  # 铆钉
            if y in (16, 17) and (x // 4 + v) % 3 == 0:
                c = cfg["accent"]  # 警示红条
    # 变体细节
    if variant == 1 and (x + y * 2 + v) % 19 == 0:
        c = DARK
    elif variant == 2 and (x * 2 - y + v) % 23 == 0:
        c = DARK
    elif variant == 3 and (x + y + v) % 29 == 0:
        c = cfg["accent"] if pat in ("brick", "block") else DARK
    if back:
        # 背面降一级：去掉亮面与强调条，保留暗结构
        if c in (W, H, L, cfg["accent"], cfg.get("trim", K)):
            c = D if c != cfg["accent"] else DARK
    return c


def north(cfg, v):
    im = Image.new("RGB", (32, 32), M)
    for x in range(32):
        put(im, x, 0, cfg["cap"] if x < 26 else L)
        put(im, x, 1, cfg["cap"] if (x % 5) else L)
        put(im, x, 2, DARK)
    for y in range(3, 21):
        for x in range(32):
            put(im, x, y, face_color(cfg, x, y, v, v % 4))
    for x in range(32):
        put(im, x, 21, DARK)
    ground(im, 22, 32, cfg, v)
    return im


def south(cfg, v):
    im = Image.new("RGB", (32, 32), M)
    ground(im, 0, 11, cfg, v)
    for x in range(32):
        put(im, x, 11, D if x < 5 else DARK)
        put(im, x, 12, cfg["cap"] if (x < 26 or x % 4) else L)
        put(im, x, 13, L if x % 5 else cfg["cap"])
        put(im, x, 14, DARK)
    for y in range(15, 32):
        for x in range(32):
            put(im, x, y, face_color(cfg, x, y, v, v % 4, back=True))
    return im


def west(cfg, v):
    im = Image.new("RGB", (32, 32), M)
    ground(im, 0, 32, cfg, v + 3) if False else None
    for y in range(32):
        for x in range(8, 32):
            put(im, x, y, cfg["ground"] if h(x // 4, y // 4, v + 17) % 19 > 2 else D)
    for y in range(32):
        put(im, 0, y, cfg["cap"] if y < 28 else L)
        put(im, 1, y, L if y % 5 else cfg["cap"])
        put(im, 2, y, DARK)
        for x in range(3, 8):
            c = face_color(cfg, x * 3, y, v, v % 4, back=True)
            put(im, x, y, c if c not in (DARK, K) else D)
    for y in range(2, 32, 2):
        put(im, 3, y, DARK)
        put(im, 7, y, DARK)
    return im


def east(cfg, v):
    im = Image.new("RGB", (32, 32), M)
    for y in range(32):
        for x in range(0, 24):
            put(im, x, y, cfg["ground"] if h(x // 4, y // 4, v + 23) % 19 > 2 else D)
    for y in range(32):
        for x in range(25, 30):
            c = face_color(cfg, x * 3 + 7, y, v, v % 4, back=True)
            put(im, x, y, c if c not in (DARK, K) else D)
        put(im, 24, y, DARK)
        put(im, 30, y, L if y % 5 else cfg["cap"])
        put(im, 31, y, cfg["cap"] if y < 28 else L)
    for y in range(2, 32, 2):
        put(im, 25, y, DARK)
        put(im, 29, y, DARK)
    return im


def build(area, cfg):
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for row, fn in enumerate([north, south, west, east]):
        for col in range(4):
            t = fn(cfg, row * 4 + col)
            sheet.paste(t.convert("RGBA"), (col * 32, row * 32))
    sheet.save(DIR + cfg["file"])
    sheet.resize((512, 512), Image.NEAREST).save(REFS + cfg["file"].replace(".png", "_preview_4x.png"))
    from collections import Counter
    print(area, cfg["file"], "colors", len(Counter(p[:3] for p in sheet.get_flattened_data() if p[3])))


if __name__ == "__main__":
    for area, cfg in AREAS.items():
        build(area, cfg)
