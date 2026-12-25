"""人工像素重绘/修正：按 AI 原始图构图，在 v0.2 23 色板的 6 色夜景子集内绘制 32x32 成品。"""
from collections import Counter
from PIL import Image

OUT = "Assets/Art/wastland/props/prop_wastland_wreck_car.png"
PREVIEW = "docs/art/wastland/refs/prop_wastland_wreck_car_preview_8x.png"

C = {
    "K": (0x0B, 0x0D, 0x12),  # 描边 / 车窗暗部 / 轮胎
    "D": (0x2E, 0x34, 0x40),  # 玻璃暗面 / 车身暗部
    "M": (0x4C, 0x56, 0x6A),  # 车身主色
    "L": (0x88, 0x92, 0xA6),  # 月光高光 / 玻璃裂纹
    "R": (0x8A, 0x5A, 0x35),  # 锈迹 / 熄灭的尾灯
    "A": (0xF2, 0xB4, 0x41),  # 琥珀车灯 / 警示条
}

g = [["." for _ in range(32)] for _ in range(32)]


def px(x, y, c):
    if 0 <= x < 32 and 0 <= y < 32:
        g[y][x] = c


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px(x, y, c)


# 1. 车身主体（圆角矩形，车头朝上）
rect(9, 1, 22, 1, "M")
rect(7, 2, 24, 2, "M")
rect(6, 3, 25, 28, "M")
rect(7, 29, 24, 29, "M")
rect(9, 30, 22, 30, "M")

# 2. 四只车轮（压扁、外露）
for x0, x1 in ((3, 5), (26, 28)):
    for y0, y1 in ((6, 9), (22, 25)):
        rect(x0, y0, x1, y1, "K")
        if x0 == 3:
            px(4, y0 + 1, "D")
            px(4, y0 + 2, "D")
        else:
            px(27, y0 + 1, "D")
            px(27, y0 + 2, "D")

# 3. 右侧敞开的车门（向外掀开，保留可辨识的浅色门板，右侧留 1px 边距）
for y in range(12, 20):
    t = y - 12
    x = 26 + t // 3
    px(26, y, "M")  # 门轴连接，避免门板与车身之间出现透明断缝
    for dx in range(3):
        px(x + dx, y, "M")
    px(x, y, "L")
    if 2 <= t <= 5:
        px(x + 1, y, "D")
# 敞开的门洞（暗），只在门轴内侧留阴影
rect(25, 13, 25, 18, "K")

# 4. 引擎盖与车灯
rect(7, 4, 9, 5, "A")
rect(22, 4, 24, 5, "A")
px(7, 4, "L")
px(22, 4, "L")
rect(12, 3, 13, 3, "R")
px(13, 4, "R")
px(8, 6, "K")
rect(9, 6, 22, 6, "K")
px(23, 6, "K")

# 5. 前挡风玻璃 + 碎裂纹
rect(8, 7, 23, 10, "D")
for i in range(4):
    px(10 + i, 7 + i, "L")
    px(18 + i, 7 + i, "K")
px(14, 9, "L")
px(15, 9, "L")
px(16, 8, "L")
rect(8, 11, 23, 11, "K")

# 6. 车顶：月光高光 + 褪色警示斜条 + 锈斑
rect(8, 12, 9, 14, "L")
px(10, 12, "L")
for y in range(12, 20):
    x = 10 + (y - 12)
    px(x, y, "A")
    px(x + 1, y, "A" if (y % 3) else "R")
# 锈斑
for x, y in ((19, 12), (20, 12), (19, 13), (21, 14), (20, 15),
             (9, 17), (10, 17), (10, 18), (9, 19), (21, 18)):
    px(x, y, "R")

# 7. 后挡风玻璃 + 碎裂纹
rect(8, 20, 23, 24, "D")
rect(8, 20, 23, 20, "K")
for i in range(4):
    px(12 + i, 21 + i, "L")
    px(19 - i, 21 + i, "K")
px(14, 22, "L")
px(16, 23, "L")
rect(8, 25, 23, 25, "K")

# 8. 后备箱、锈斑与熄灭的尾灯
for x, y in ((10, 26), (11, 26), (11, 27), (21, 27), (22, 27), (21, 28)):
    px(x, y, "R")
px(9, 26, "L")
px(10, 27, "L")
rect(7, 28, 9, 29, "R")
rect(22, 28, 24, 29, "R")
px(8, 28, "A")
px(23, 28, "A")

# 9. 1px 深色外轮廓
src = [row[:] for row in g]
for y in range(32):
    for x in range(32):
        if src[y][x] == ".":
            continue
        if any(
            x + dx < 0 or x + dx >= 32 or y + dy < 0 or y + dy >= 32 or src[y + dy][x + dx] == "."
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1))
        ):
            g[y][x] = "K"

# 10. 左上月光轮廓光（1px，不破坏外轮廓连续性）
for y in range(11, 15):
    px(7, y, "L")
for x in range(9, 13):
    px(x, 2, "L")

# 11. 输出 + 自检
im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
for y in range(32):
    for x in range(32):
        if g[y][x] != ".":
            im.putpixel((x, y), (*C[g[y][x]], 255))
im.save(OUT)
im.resize((256, 256), Image.NEAREST).save(PREVIEW)

counts = Counter(p[:3] for p in im.get_flattened_data() if p[3])
print("colors:", len(counts))
for c, n in counts.most_common():
    print("  #%02X%02X%02X" % c, n)
