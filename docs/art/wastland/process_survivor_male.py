"""男性幸存者三视图（正面 down / 右侧 right / 背面 up），48x64/视图，6 色子集。

按 v2.2 规范：角色设定三视图 48x64/视图，脚底基线统一落在 y=63，Bottom Center Pivot，
不烘焙方向性投影，月光轮廓光统一左上；成品为 144x64 三视图表 + 3 张 48x64 独立单帧。
"""
import sys
from collections import Counter
from PIL import Image

sys.path.insert(0, "docs/art/wastland")
import process_asset as pa

RAW = "docs/art/wastland/raw/char_wastland_survivor_male_hardboiled_3.png"
OUT = "Assets/Art/wastland/characters/"
REFS = "docs/art/wastland/refs/"
NAME = "char_wastland_survivor_male"
PALETTE_HEX = "0B0D12,2E3440,4C566A,8892A6,C98B62,8A5A35"
PALETTE = [pa.parse_hex(c) for c in PALETTE_HEX.split(",")]
W, H = 48, 64


def nearest(c, darken=1.0):
    return min(PALETTE, key=lambda p: pa.dist(c, p))


def block_mode_dense(crop, tw, th, threshold=0.25):
    """块主色降采样，降低覆盖阈值以保留瘦长人物的实心轮廓。"""
    src = crop.load()
    sw, sh = crop.size
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    dst = out.load()
    for y in range(th):
        y0, y1 = y * sh // th, (y + 1) * sh // th
        for x in range(tw):
            x0, x1 = x * sw // tw, (x + 1) * sw // tw
            cnt = Counter()
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    r, g, b, a = src[xx, yy]
                    if a:
                        cnt[nearest((r, g, b))] += 1
            if sum(cnt.values()) < (x1 - x0) * (y1 - y0) * threshold:
                continue
            dst[x, y] = (*cnt.most_common(1)[0][0], 255)
    return out


def fill_holes(im):
    """先填内部 1px 洞，避免 cleanup 把内部边界描成粗黑块。"""
    px = im.load()
    for _ in range(2):
        src = im.copy().load()
        for y in range(H):
            for x in range(W):
                if src[x, y][3]:
                    continue
                opaque = [src[x + dx, y + dy][:3] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                          if (dx or dy) and 0 <= x + dx < W and 0 <= y + dy < H and src[x + dx, y + dy][3]]
                if len(opaque) >= 5:
                    px[x, y] = (*Counter(opaque).most_common(1)[0][0], 255)
    return im


def keep_largest_component(im):
    """只保留最大 4-邻域连通块，清除三分裁切边界残留线与孤立噪点。"""
    px = im.load()
    seen = set()
    best = []
    for y in range(H):
        for x in range(W):
            if not px[x, y][3] or (x, y) in seen:
                continue
            stack, seen_mark, comp = [(x, y)], {(x, y)}, []
            while stack:
                cx, cy = stack.pop()
                comp.append((cx, cy))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = cx + dx, cy + dy
                    if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen_mark and px[nx, ny][3]:
                        seen_mark.add((nx, ny))
                        stack.append((nx, ny))
            seen |= seen_mark
            if len(comp) > len(best):
                best = comp
    keep = set(best)
    for y in range(H):
        for x in range(W):
            if px[x, y][3] and (x, y) not in keep:
                px[x, y] = (0, 0, 0, 0)
    return im


def fix_brows(im):
    """硬汉版正面眉眼修正：浓眉 1 行 + 肤色间隔 + 1 行双眼，避免连成墨镜横杠。"""
    px = im.load()
    K, S = PALETTE[0], PALETTE[4]
    for x in range(8, 24):
        if px[x, 12][3]:
            px[x, 12] = (*S, 255)
    for x in (9, 10, 11, 17, 18, 19, 20):
        if px[x, 11][3]:
            px[x, 11] = (*K, 255)
    for x in (10, 11, 18, 19):
        if px[x, 13][3]:
            px[x, 13] = (*K, 255)
    return im


def rim_light(im):
    """左上月光轮廓光：仅左上外缘 1px 冷灰高光（#8892A6），不烘焙投影。"""
    src = im.copy().load()
    px = im.load()
    H_COL = PALETTE[3]
    for y in range(H):
        for x in range(W):
            if not src[x, y][3]:
                continue
            if src[x, y][:3] == PALETTE[0]:
                # 左上方向（左/上邻域为空）的描边像素改为月光轮廓光
                left_empty = x == 0 or src[x - 1, y][3] == 0
                up_empty = y == 0 or src[x, y - 1][3] == 0
                if (left_empty or up_empty) and not (x == W - 1 or y == H - 1):
                    px[x, y] = (*H_COL, 255)
    return im


def main():
    import os
    os.makedirs(OUT, exist_ok=True)
    im = Image.open(RAW).convert("RGBA")
    bg = pa.detect_bg(im)
    im = pa.key_out(im, bg)
    W0, H0 = im.size
    thirds = [(0, 0, W0 // 3, H0), (W0 // 3, 0, W0 * 2 // 3, H0), (W0 * 2 // 3, 0, W0, H0)]
    views = []

    for box in thirds:
        part = im.crop(box)
        bbox = part.getbbox()
        crop = part.crop(bbox)
        cw, ch = crop.size
        scale = min((W - 2) / cw, (H - 2) / ch)
        tw, th = max(1, round(cw * scale)), max(1, round(ch * scale))
        small = block_mode_dense(crop, tw, th)
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        # 脚底基线固定在 y=63（Bottom Center Pivot 对齐）
        canvas.paste(small, ((W - tw) // 2, H - 1 - th))
        final = keep_largest_component(cleanup_local(canvas))
        if len(views) == 0:
            final = fix_brows(final)
        final = rim_light(final)
        views.append(final)
        print("view", len(views), "bbox", bbox, "->", (tw, th),
              "colors", len(Counter(p[:3] for p in final.get_flattened_data() if p[3])))

    sheet = Image.new("RGBA", (W * 3, H), (0, 0, 0, 0))
    for i, v in enumerate(views):
        sheet.paste(v, (i * W, 0))
    sheet.save(OUT + NAME + "_3view.png")

    for suffix, v in zip(("down", "right", "up"), views):
        v.save(OUT + f"{NAME}_{suffix}.png")

    # 4x 预览（深灰底便于看透明与轮廓光）
    scale = 4
    bg_im = Image.new("RGBA", (W * 3 * scale, H * scale), (46, 52, 64, 255))
    bg_im.alpha_composite(sheet.resize((W * 3 * scale, H * scale), Image.NEAREST))
    bg_im.convert("RGB").save(REFS + NAME + "_3view_preview_4x.png")
    print("done", OUT + NAME + "_3view.png")


def cleanup_local(im):
    """吸附 6 色板 + 仅外轮廓 1px 描边 + 去孤立噪点。"""
    px = im.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (*nearest((r, g, b)), 255)
    im = fill_holes(im)
    px = im.load()
    src = im.copy().load()
    for y in range(H):
        for x in range(W):
            if not src[x, y][3]:
                continue
            if any(x + dx < 0 or x + dx >= W or y + dy < 0 or y + dy >= H or src[x + dx, y + dy][3] == 0
                   for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1))):
                px[x, y] = (*PALETTE[0], 255)
    # 去孤立单像素噪点
    src = im.copy().load()
    for y in range(H):
        for x in range(W):
            if src[x, y][3] and src[x, y][:3] != PALETTE[0]:
                nbrs = [src[x + dx, y + dy][:3] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                        if (dx or dy) and 0 <= x + dx < W and 0 <= y + dy < H and src[x + dx, y + dy][3]]
                if not any(c == src[x, y][:3] for c in nbrs):
                    px[x, y] = (0, 0, 0, 0)
    return im


if __name__ == "__main__":
    main()
