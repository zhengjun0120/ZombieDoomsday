"""四向门动画：由各方向关闭态合成开启态与 8 帧开合动画表（512x64，横向 8 帧，每帧 64x64）。"""
from PIL import Image

DIR = "Assets/Art/wastland/doors/"
REFS = "docs/art/wastland/refs/"
K, DARK, D, M, H, R, W, A = [(0x0B, 0x0D, 0x12), (0x1B, 0x1F, 0x2A), (0x2E, 0x34, 0x40),
                             (0x4C, 0x56, 0x6A), (0x88, 0x92, 0xA6), (0x8A, 0x5A, 0x35),
                             (0xB9, 0x8A, 0x55), (0xF2, 0xB4, 0x41)]

# box=(x0,y0,x1,y1) 门板区域；mid 中缝；axis 滑动轴（x=左右滑，y=上下滑）
DOORS = {
    "down":  {"box": (17, 29, 47, 55), "mid": 32, "axis": "x"},
    "up":    {"box": (20, 27, 43, 47), "mid": 31, "axis": "x"},
    "left":  {"box": (23, 25, 37, 50), "mid": 37, "axis": "y"},
    "right": {"box": (26, 27, 41, 50), "mid": 38, "axis": "y"},
}
PROGRESS = [0.0, 0.25, 0.5, 0.75, 1.0, 0.75, 0.5, 0.25]  # 0关闭->4全开->7将关


def put(im, x, y, c):
    if 0 <= x < 64 and 0 <= y < 64:
        im.putpixel((x, y), c)


def passage(box, axis):
    """门后通道底图：暗走廊 + 暖琥珀微光 + 透视地砖线（仅用门体已有 8 色）。"""
    x0, y0, x1, y1 = box
    im = Image.new("RGBA", (x1 - x0, y1 - y0), (*DARK, 255))
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            if axis == "x":
                center = abs((x - w / 2) / (w / 2))
            else:
                center = abs((y - h / 2) / (h / 2))
            if center < 0.35 and (x + y) % 3 != 0:
                c = A if center < 0.14 else R
            else:
                c = DARK if (x + y) % 5 else D
            if (x if axis == "y" else y) in (5, 12, 19):
                c = K if c == DARK else D
            px[x, y] = (*c, 255)
    return im


def frame(closed, cfg, p):
    im = closed.copy()
    x0, y0, x1, y1 = cfg["box"]
    mid = cfg["mid"]
    axis = cfg["axis"]
    if p > 0:
        im.paste(passage(cfg["box"], axis), (x0, y0))
    if p < 1:
        if axis == "x":
            first = closed.crop((x0, y0, mid, y1))
            second = closed.crop((mid, y0, x1, y1))
            dx = round((mid - x0) * p)
            im.paste(first, (x0 - dx, y0), first)
            im.paste(second, (mid + dx, y0), second)
            # 门框遮罩：恢复门洞矩形外被门板覆盖的像素
            for y in range(y0, y1):
                for x in range(x0 - dx - 1, x0):
                    c = closed.getpixel((x, y))
                    if c[3]:
                        put(im, x, y, c[:3])
                for x in range(x1, x1 + dx + 1):
                    c = closed.getpixel((x, y))
                    if c[3]:
                        put(im, x, y, c[:3])
        else:
            first = closed.crop((x0, y0, x1, mid))
            second = closed.crop((x0, mid, x1, y1))
            dy = round((mid - y0) * p)
            im.paste(first, (x0, y0 - dy), first)
            im.paste(second, (x0, mid + dy), second)
            for x in range(x0, x1):
                for y in range(y0 - dy - 1, y0):
                    c = closed.getpixel((x, y))
                    if c[3]:
                        put(im, x, y, c[:3])
                for y in range(y1, y1 + dy + 1):
                    c = closed.getpixel((x, y))
                    if c[3]:
                        put(im, x, y, c[:3])
    if p > 0:
        if axis == "x":
            for y in range(y0, y1):
                put(im, x0, y, K)
                put(im, x1 - 1, y, K)
        else:
            for x in range(x0, x1):
                put(im, x, y0, K)
                put(im, x, y1 - 1, K)
    return im


def main():
    for name, cfg in DOORS.items():
        closed = Image.open(DIR + f"door_wastland_{name}_closed.png").convert("RGBA")
        sheet = Image.new("RGBA", (512, 64), (0, 0, 0, 0))
        for i, p in enumerate(PROGRESS):
            f = frame(closed, cfg, p)
            sheet.paste(f, (i * 64, 0))
            if i == 4:
                f.save(DIR + f"door_wastland_{name}_open.png")
        sheet.save(DIR + f"door_wastland_{name}_8frame.png")
        print("done", name)


if __name__ == "__main__":
    main()
