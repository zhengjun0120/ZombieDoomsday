"""血迹贴花图集：4x4 分格抠洋红底（内缩避开格线）-> 32x32 块主色降采样 -> 血色系限色。"""
from collections import Counter
from PIL import Image

RAW = "docs/art/wastland/raw/decal_wastland_blood_raw_01.png"
OUT = "Assets/Art/wastland/decals/decal_wastland_blood.png"
PREVIEW = "docs/art/wastland/refs/decal_wastland_blood_preview_4x.png"
BG = (255, 0, 255)
PAL = {
    "K": (0x0B, 0x0D, 0x12),
    "b": (0x6B, 0x18, 0x24),
    "B": (0xB8, 0x23, 0x32),
    "E": (0xE8, 0x47, 0x3F),
    "D": (0x2E, 0x34, 0x40),
    "W": (0xD8, 0xDE, 0xE9),
}
ROW_PAL = [
    ["K", "b", "B", "E"],             # 滴落 / 飞溅
    ["K", "b", "B", "E"],             # 血泊 / 干涸
    ["K", "b", "B", "E"],             # 拖痕 / 脚印 / 手印
    ["K", "b", "B", "D", "W"],        # 混合裂纹 / 纸屑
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
            # 内缩 16px 避开模型画出的 4x4 分格线
            cell = raw.crop((col * 512 + 16, row * 512 + 16, (col + 1) * 512 - 16, (row + 1) * 512 - 16))
            cell = key_out(cell)
            src = cell.load()
            out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
            dst = out.load()
            for y in range(32):
                y0, y1 = y * 480 // 32, (y + 1) * 480 // 32
                for x in range(32):
                    x0, x1 = x * 480 // 32, (x + 1) * 480 // 32
                    cnt = Counter()
                    for yy in range(y0, y1):
                        for xx in range(x0, x1):
                            r, g, b, a = src[xx, yy]
                            if a:
                                cnt[min(palette, key=lambda p: dist((r, g, b), p))] += 1
                    if sum(cnt.values()) < (x1 - x0) * (y1 - y0) * 0.35:
                        continue
                    dst[x, y] = (*cnt.most_common(1)[0][0], 255)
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
    bg = Image.new("RGBA", (512, 512), (76, 86, 106, 255))
    bg.alpha_composite(sheet.resize((512, 512), Image.NEAREST))
    bg.save(PREVIEW)


if __name__ == "__main__":
    main()
