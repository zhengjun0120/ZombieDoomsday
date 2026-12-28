"""地面杂物贴花图集：4x4 分格抠洋红底 -> 块主色降采样到 32x32 -> 每格 <=6 色限色。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/decal_wastland_ground_raw_01.png"
OUT = "Assets/Art/wastland/decals/decal_wastland_ground.png"
PREVIEW = "docs/art/wastland/refs/decal_wastland_ground_preview_4x.png"
BG = (255, 0, 255)
PAL = {
    "K": (0x0B, 0x0D, 0x12),
    "d": (0x1B, 0x1F, 0x2A),
    "D": (0x2E, 0x34, 0x40),
    "M": (0x4C, 0x56, 0x6A),
    "L": (0x6D, 0x73, 0x78),
    "H": (0x88, 0x92, 0xA6),
    "R": (0x8A, 0x5A, 0x35),
    "W": (0xD8, 0xDE, 0xE9),
    "b": (0x6B, 0x18, 0x24),
    "B": (0xB8, 0x23, 0x32),
}
# 每行 6 色子集，保证每格贴花 <=6 色
ROW_PAL = [
    ["K", "d", "D", "M", "L", "H"],          # 裂纹
    ["K", "b", "B", "R", "D", "M"],          # 血迹
    ["K", "D", "M", "L", "W", "H"],          # 纸屑
    ["K", "D", "M", "L", "W", "b"],          # 混合
]


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


def key_out(im):
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, _ = px[x, y]
            if dist((r, g, b), BG) < 95 or (r > 140 and b > 125 and g < 120 and abs(r - b) < 100):
                px[x, y] = (0, 0, 0, 0)
            else:
                px[x, y] = (r, g, b, 255)
    return im


def main():
    raw = Image.open(RAW).convert("RGBA")
    sheet = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    for row in range(4):
        palette = [PAL[k] for k in ROW_PAL[row]]
        for col in range(4):
            cell = raw.crop((col * 512, row * 512, (col + 1) * 512, (row + 1) * 512))
            cell = key_out(cell)
            src = cell.load()
            out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
            dst = out.load()
            for y in range(32):
                y0, y1 = y * 512 // 32, (y + 1) * 512 // 32
                for x in range(32):
                    x0, x1 = x * 512 // 32, (x + 1) * 512 // 32
                    cnt = Counter()
                    for yy in range(y0, y1):
                        for xx in range(x0, x1):
                            r, g, b, a = src[xx, yy]
                            if a:
                                cnt[min(palette, key=lambda p: dist((r, g, b), p))] += 1
                    if sum(cnt.values()) < (x1 - x0) * (y1 - y0) * 0.35:
                        continue
                    dst[x, y] = (*cnt.most_common(1)[0][0], 255)
            # 去孤立噪点
            for _ in range(2):
                s = out.copy().load()
                for y in range(32):
                    for x in range(32):
                        if not s[x, y][3]:
                            continue
                        c = s[x, y][:3]
                        nbrs = [s[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                                if (dx or dy) and 0 <= x + dx < 32 and 0 <= y + dy < 32 and s[x + dx, y + dy][3]]
                        if nbrs and not any(n[:3] == c for n in nbrs):
                            dst[x, y] = (*Counter(n[:3] for n in nbrs).most_common(1)[0][0], 255)
            sheet.paste(out, (col * 32, row * 32))
            print(f"r{row}c{col} colors={len({p[:3] for p in out.get_flattened_data() if p[3]})}")
    sheet.save(OUT)
    # 4x 预览铺在深灰底上便于查看透明贴花
    bg = Image.new("RGBA", (512, 512), (46, 52, 64, 255))
    bg.alpha_composite(sheet.resize((512, 512), Image.NEAREST))
    bg.save(PREVIEW)


if __name__ == "__main__":
    main()
