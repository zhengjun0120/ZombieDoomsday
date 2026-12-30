"""男性幸存者八向图（48x64/帧，384x64 表，Multiple 按 48x64 切片）。

八向顺序：0 down, 1 down_left, 2 left, 3 up_left, 4 up, 5 up_right, 6 right, 7 down_right。
0/4/6 直接复用三视图已验收单帧；1/2/3/5/7 由逐方向 2K raw 抠底、限色、清像素生成。
"""
import sys
from collections import Counter
from PIL import Image, ImageDraw

sys.path.insert(0, "docs/art/wastland")
import process_asset as pa
import process_survivor_male as sm

RAW = "docs/art/wastland/raw/"
OUT = "Assets/Art/wastland/characters/"
REFS = "docs/art/wastland/refs/"
NAME = "char_wastland_survivor_male"
DIRS = ["down", "down_left", "left", "up_left", "up", "up_right", "right", "down_right"]
NEW_RAW = {
    "down_left": "survivor_hardboiled_down_left.png",
    "left": "survivor_hardboiled_left.png",
    "up_left": "survivor_hardboiled_up_left.png",
    "up_right": "survivor_hardboiled_up_right.png",
    "down_right": "survivor_hardboiled_down_right.png",
}
W, H = sm.W, sm.H


def process_raw(path):
    im = Image.open(path).convert("RGBA")
    bg = pa.detect_bg(im)
    im = pa.key_out(im, bg)
    # 洋红底纯净，直接按 bbox 裁出主体（最终 48x64 上再做最大连通块清理）
    bbox = im.getbbox()
    crop = im.crop(bbox)
    cw, ch = crop.size
    scale = min((W - 2) / cw, (H - 2) / ch)
    tw, th = max(1, round(cw * scale)), max(1, round(ch * scale))
    small = sm.block_mode_dense(crop, tw, th)
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas.paste(small, ((W - tw) // 2, H - 1 - th))
    final = sm.rim_light(sm.keep_largest_component(sm.cleanup_local(canvas)))
    return final, (tw, th)


def fix_up_left_hair(im):
    """up_left 原图把头画成棕色背包卷铺；将 y=2..9 的头部棕色改回深灰短寸，背包保留在肩背。"""
    px = im.load()
    B, D = sm.PALETTE[5], sm.PALETTE[1]
    for y in range(2, 10):
        for x in range(12, 44):
            if px[x, y][3] and px[x, y][:3] == B:
                px[x, y] = (*D, 255)
    return im


def main():
    frames = {}
    for d in DIRS:
        if d in NEW_RAW:
            f, size = process_raw(RAW + NEW_RAW[d])
            if d == "up_left":
                f = fix_up_left_hair(f)
            f.save(OUT + f"{NAME}_{d}.png")
            print(d, "raw ->", size, "colors", len(Counter(p[:3] for p in f.get_flattened_data() if p[3])))
        else:
            f = Image.open(OUT + f"{NAME}_{d}.png").convert("RGBA")
            print(d, "reuse 3view baseline")
        frames[d] = f

    sheet = Image.new("RGBA", (W * 8, H), (0, 0, 0, 0))
    for i, d in enumerate(DIRS):
        sheet.paste(frames[d], (i * W, 0))
    sheet.save(OUT + NAME + "_8dir.png")

    scale = 3
    bg = Image.new("RGBA", (W * 8 * scale, H * scale), (46, 52, 64, 255))
    bg.alpha_composite(sheet.resize((W * 8 * scale, H * scale), Image.NEAREST))
    d = ImageDraw.Draw(bg)
    for i, name in enumerate(DIRS):
        d.text((i * W * scale + 4, 4), f"{i}:{name}", fill=(242, 180, 65))
    bg.convert("RGB").save(REFS + NAME + "_8dir_preview_3x.png")
    print("done", OUT + NAME + "_8dir.png")


if __name__ == "__main__":
    main()
