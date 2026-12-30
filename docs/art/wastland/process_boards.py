"""四向封窗/封门木板渐进破坏序列（PPU 32，64x64/帧）。

方向：down/up（水平洞口，木板横向 6 块）/ left/right（竖直洞口，木板竖向 6 块），
与四向门、四向墙同一套遮挡规则与左上月光。
状态：s0 完整 → s1 轻微 → s2 中度轻 → s3 中度重 → s4 严重 → s5 完全破坏。
产出：每向 6 张独立单帧 + 一张 384x64 横向 6 帧状态表（Multiple 切片）。
"""
from PIL import Image, ImageDraw

OUT = "Assets/Art/wastland/boards/"
REFS = "docs/art/wastland/refs/"

# 8 色子集（全部取自 v0.2 23 色板）
K = (0x0B, 0x0D, 0x12)       # 描边、洞内深影
DARK = (0x1B, 0x1F, 0x2A)    # 墙垛暗面、洞内
H = (0x88, 0x92, 0xA6)       # 月光顶盖、钉子
WD = (0x4A, 0x33, 0x24)      # 深木/框/裂纹/背光面
R = (0x8A, 0x5A, 0x35)       # 木板主色
W = (0xB9, 0x8A, 0x55)       # 木板亮面
C = (0xC9, 0x8B, 0x62)       # 月光木板高光
G = (0x84, 0xB9, 0x4A)       # 洞内毒绿微光（出怪口提示）

# 每块木板状态
INTACT, CRACKED, CHIPPED, BROKEN, LOOSE, MISSING = "intact", "cracked", "chipped", "broken", "loose", "missing"

STATES = [
    [INTACT, INTACT, INTACT, INTACT, INTACT, INTACT],                                  # s0 完整
    [INTACT, CRACKED, INTACT, INTACT, CHIPPED, INTACT],                                # s1 轻微受损
    [INTACT, CRACKED, BROKEN, CHIPPED, INTACT, CRACKED],                               # s2 中度受损
    [CRACKED, MISSING, BROKEN, INTACT, MISSING, CRACKED],                              # s3 半毁
    [LOOSE, MISSING, MISSING, BROKEN, MISSING, LOOSE],                                 # s4 严重破损
    [MISSING, MISSING, MISSING, MISSING, MISSING, MISSING],                            # s5 完全破坏
]

# 洞口木板区：x0,y0 为起点；horizontal 决定木板走向；board_l 板长、board_t 板厚、step 步距
CFG = {
    "down":  dict(horizontal=True,  x0=10, y0=14, length=44, thick=6, step=7, back=False),
    "up":    dict(horizontal=True,  x0=10, y0=14, length=44, thick=6, step=7, back=True),
    "left":  dict(horizontal=False, x0=14, y0=10, length=44, thick=6, step=7, back=False),
    "right": dict(horizontal=False, x0=8,  y0=10, length=44, thick=6, step=7, back=True),
}


def h(x, y, s=0):
    v = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    v = (v ^ (v >> 13)) * 1274126177 & 0xFFFFFFFF
    return (v ^ (v >> 16)) & 0xFF


def put(im, x, y, c):
    if 0 <= x < 64 and 0 <= y < 64:
        im.putpixel((x, y), c)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            put(im, x, y, c)


def draw_surround(im, direction, cfg, state):
    """四向墙垛、顶盖、投影与洞框（与四向门/墙同一遮挡与左上月光）。"""
    back = cfg["back"]
    horiz = cfg["horizontal"]
    x0, y0 = cfg["x0"], cfg["y0"]
    L, T = cfg["length"], cfg["thick"] + cfg["step"] * 5
    x1, y1 = x0 + (T if horiz else L), y0 + (L if horiz else T)

    # 墙垛暗面（DARK + 少量 WD 砖/木纹）
    if horiz:
        rect(im, 2, 7, 62, y0 - 2, DARK)
        rect(im, 2, y1 + 1, 62, 60, DARK)
        rect(im, 2, y0 - 2, x0 - 2, y1 + 1, DARK)
        rect(im, x1 + 1, y0 - 2, 62, y1 + 1, DARK)
        for y in range(8, 60, 4):
            for x in range(2, 62, 8):
                if x < x0 - 2 or x > x1 or y < y0 - 2 or y > y1:
                    if h(x, y, 5) % 7 == 0:
                        put(im, x, y, WD)
    else:
        rect(im, 2, 3, x0 - 2, 61, DARK)
        rect(im, x1 + 1, 3, 62, 61, DARK)
        rect(im, x0 - 2, 3, x1 + 1, y0 - 2, DARK)
        rect(im, x0 - 2, y1 + 1, x1 + 1, 61, DARK)
        for y in range(4, 61, 4):
            for x in range(2, 62, 8):
                if x < x0 - 2 or x > x1 or y < y0 - 2 or y > y1:
                    if h(x, y, 9) % 7 == 0:
                        put(im, x, y, WD)

    # 月光顶盖与投影
    if direction == "down":
        rect(im, 2, 4, 62, 6, H)                       # 北墙月光顶盖
        for x in range(2, 62, 5):
            put(im, x, 4, WD)
        rect(im, 2, 7, 62, 7, K)
        rect(im, 3, y1 + 2, 61, y1 + 3, DARK)           # 洞口下沿投影
    elif direction == "up":
        rect(im, 3, 10, 61, 11, DARK)                   # 地面投影
        rect(im, 2, 12, 62, 13, H)                      # 南墙窄顶盖（背面）
        rect(im, 2, 14, 62, 14, K)
        rect(im, 2, 58, 62, 60, WD)                     # 暗背面横撑
        rect(im, 2, 58, 62, 58, K)
    elif direction == "left":
        rect(im, 56, 4, 58, 60, H)                      # 东墙月光顶盖
        for y in range(4, 60, 5):
            put(im, 57, y, WD)
        rect(im, 55, 4, 55, 60, K)
        rect(im, x0 - 3, y0 - 1, x0 - 3, y1, DARK)      # 洞口左沿投影
    else:  # right
        rect(im, 3, 10, 61, 11, DARK)                   # 地面投影
        rect(im, 6, 4, 8, 60, H)                        # 西墙月光顶盖
        for y in range(4, 60, 5):
            put(im, 7, y, WD)
        rect(im, 9, 4, 9, 60, K)
        rect(im, 2, 58, 5, 60, WD)                      # 暗背面竖撑

    # 洞内暗底（破坏越重，毒绿微光越明显）
    rect(im, x0 - 1, y0 - 1, x1 + 1, y1 + 1, K)
    rect(im, x0, y0, x1, y1, DARK)
    for y in range(y0, y1):
        for x in range(x0, x1):
            if (x + y) % 11 == 0:
                put(im, x, y, K)
    if state >= 3:
        # 洞口深处中心一团毒绿微光（2x2 有序抖动，向外快速衰减），避免满屏噪点
        cx = (x0 + x1) // 2
        cy = (y0 + y1) // 2
        rad = 5 + (state - 3) * 3
        for y in range(y0 + 3, y1 - 3):
            for x in range(x0 + 3, x1 - 3):
                dx, dy = x - cx, y - cy
                if dx * dx + dy * dy > rad * rad:
                    continue
                if (x % 2 == 0) and (y % 2 == 0) and (dx + dy) % 3 != 0:
                    put(im, x, y, G)

    # 木框：外 1px 描边 + 2px 深木框，左上月光边
    fx0, fy0, fx1, fy1 = x0 - 2, y0 - 2, x1 + 2, y1 + 2
    rect(im, fx0, fy0, fx1, fy0 + 2, WD)
    rect(im, fx0, fy1 - 2, fx1, fy1, WD)
    rect(im, fx0, fy0, fx0 + 2, fy1, WD)
    rect(im, fx1 - 2, fy0, fx1, fy1, WD)
    # 左上月光 1px 高光
    rect(im, fx0, fy0, fx1 if horiz else fx0 + 2, fy0 + 1, W)
    rect(im, fx0, fy0, fx0 + 2, fy1, W if horiz else H)
    # 外轮廓
    for x in range(fx0 - 1, fx1 + 1):
        put(im, x, fy0 - 1, K)
        put(im, x, fy1, K)
    for y in range(fy0 - 1, fy1 + 1):
        put(im, fx0 - 1, y, K)
        put(im, fx1, y, K)


def board_pixels(im, cfg, idx, state_brd, back, salt):
    """画单块木板：板长方向从 a 到 a+length，横向厚 6px，步距 7px。"""
    horiz = cfg["horizontal"]
    x0, y0 = cfg["x0"], cfg["y0"]
    a = x0 if horiz else y0
    b = y0 + idx * cfg["step"] if horiz else x0 + idx * cfg["step"]
    L, T = cfg["length"], cfg["thick"]

    def bp(u, v, c):
        """u 沿板长方向，v 沿板厚方向；c=None 表示擦除露出洞内。"""
        x, y = (a + u, b + v) if horiz else (b + v, a + u)
        if c is None:
            erase(im, x, y)
        else:
            put(im, x, y, c)

    if state_brd == MISSING:
        # 仅留钉子与断茬
        for u in (3, 4, L - 5, L - 4):
            if h(u, idx, salt) % 3 != 0:
                bp(u, 2, H)
                bp(u, 3, WD)
        return

    # 各状态的有效长度区间
    segs = [(0, L)]
    if state_brd == BROKEN:
        cut = 16 + (salt * 7) % 12
        segs = [(0, cut), (cut + 6, L)]
    elif state_brd == LOOSE:
        segs = [(0, 14 + (salt * 3) % 6)]

    for u0, u1 in segs:
        for u in range(u0, u1):
            for v in range(T):
                c = WD if back else R
                if v == 0:
                    c = R if back else C if u < L * 0.7 else W
                elif v == 1 and not back:
                    c = W if (u // 5 + idx) % 3 else C
                elif v == T - 1:
                    c = WD
                elif (u + v * 3 + idx * 5) % 11 == 0:
                    c = WD if (u + idx) % 2 else R
                bp(u, v, c)
        # 断口锯齿
        if u0 > 0:
            for v in range(T):
                if (v + salt) % 2 == 0:
                    bp(u0 - 1, v, WD)
        if u1 < L:
            for v in range(T):
                if (v + idx) % 2 == 0:
                    bp(u1, v, WD)

    # 裂纹 / 缺角
    if state_brd in (CRACKED, CHIPPED):
        cu = 12 + (salt * 9 + idx * 5) % (L - 22)
        for v in range(T):
            bp(cu + (1 if v >= 3 else 0), v, K if v % 2 else WD)
        if state_brd == CHIPPED:
            for u in range(L - 7, L):
                for v in range(0, 3):
                    if (u + v) % 2 == 0:
                        bp(u, v, None)  # 擦除露出洞内
    if state_brd == LOOSE:
        # 残板轻微下垂：末端 2px 变深
        u_end = segs[0][1]
        for v in range(T):
            bp(u_end - 1, v, WD)

    # 钉子（两端 2px 金属 + 1px 暗影）
    nail_v = 2 if not back else 3
    for u in (3, L - 5):
        if state_brd == LOOSE and u == L - 5:
            continue
        if state_brd == CHIPPED and u == L - 5:
            continue
        bp(u, nail_v, H)
        bp(u + 1, nail_v, H)
        bp(u, nail_v + 1, WD)

    # 松脱钉子（破损状态）
    if state_brd in (BROKEN, CRACKED, CHIPPED) and (salt + idx) % 2 == 0:
        bp(8 + idx * 3, 1, H)


def erase(im, x, y):
    if 0 <= x < 64 and 0 <= y < 64:
        im.putpixel((x, y), (0, 0, 0, 0))


def draw_debris(im, direction, cfg, state):
    """地面散落木屑：破坏越重越多，置于洞口前方的地面侧。"""
    if state == 0:
        return
    n = state * 2
    horiz = cfg["horizontal"]
    for i in range(n):
        if horiz:
            x = 16 + (h(i, state, 31) % 32)
            y = 60 + (h(i, state, 47) % 3) if direction == "down" else 3 + (h(i, state, 47) % 3)
        else:
            x = 2 + (h(i, state, 53) % 3) if direction == "left" else 60 + (h(i, state, 53) % 3)
            y = 16 + (h(i, state, 61) % 32)
        c = (R, W)[h(i, state, 71) % 2]
        put(im, x, y, c)
        if i % 2 == 0:
            put(im, x + (1 if horiz else 0), y + (0 if horiz else 1), c)


def frame(direction, state):
    cfg = CFG[direction]
    im = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    draw_surround(im, direction, cfg, state)
    for i, brd in enumerate(STATES[state]):
        board_pixels(im, cfg, i, brd, cfg["back"], salt=state * 13 + i * 7 + len(direction))
    draw_debris(im, direction, cfg, state)
    return im


def main():
    import os
    os.makedirs(OUT, exist_ok=True)
    for direction in ("down", "up", "left", "right"):
        sheet = Image.new("RGBA", (384, 64), (0, 0, 0, 0))
        for s in range(6):
            f = frame(direction, s)
            f.save(OUT + f"board_wastland_{direction}_s{s}.png")
            sheet.paste(f, (s * 64, 0))
        sheet.save(OUT + f"board_wastland_{direction}_6state.png")
        print("done", direction)

    # 4 行 × 6 列总览（深灰底便于看透明），每格 2x 放大
    contact = Image.new("RGB", (6 * 128, 4 * 128), (46, 52, 64))
    d = ImageDraw.Draw(contact)
    for r, direction in enumerate(("down", "up", "left", "right")):
        for s in range(6):
            im = Image.open(OUT + f"board_wastland_{direction}_s{s}.png").convert("RGBA")
            bg = Image.new("RGBA", (128, 128), (46, 52, 64, 255))
            bg.alpha_composite(im.resize((128, 128), Image.NEAREST))
            contact.paste(bg.convert("RGB"), (s * 128, r * 128))
            d.text((s * 128 + 4, r * 128 + 4), f"{direction} s{s}", fill=(242, 180, 65))
    contact.save(REFS + "boards_4dir_damage_contact.png")


if __name__ == "__main__":
    main()
