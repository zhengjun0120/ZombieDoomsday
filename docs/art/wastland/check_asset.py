"""入库前预检（见 wastland_ai_pixel_spec.md v1.2 附录 A）：尺寸、23 色、半透明像素、分级色数上限。"""
import sys
from PIL import Image

PALETTE = {
    0x0B0D12, 0x1B1F2A, 0x2E3440, 0x4C566A, 0x8892A6, 0xD8DEE9, 0xF2F4F7,
    0x6D7378, 0x4A3324, 0x8A5A35, 0xB98A55, 0xC98B62, 0x8C5A3C, 0x33552B,
    0x6B1824, 0xB82332, 0xE8473F, 0x4F8A3D, 0x84B94A, 0x3D6FB6, 0x6AD6D8,
    0x7A4FB3, 0xF2B441,
}


def color_cap(w, h):
    m = max(w, h)
    if m <= 32:
        return 6
    if m <= 64:
        return 8
    return 12


def check(path):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    errors, colors, bad_alpha = [], set(), 0
    if w % 16 or h % 16:
        errors.append(f"尺寸 {w}x{h} 不是 16 的倍数")
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a not in (0, 255):
                bad_alpha += 1
            elif a == 255:
                rgb = (r << 16) | (g << 8) | b
                colors.add(rgb)
                if rgb not in PALETTE:
                    errors.append(f"({x},{y}) #{rgb:06X} 不在 23 色板")
    if bad_alpha:
        errors.append(f"{bad_alpha} 个半透明像素")
    cap = color_cap(w, h)
    if len(colors) > cap:
        errors.append(f"不透明色数 {len(colors)} > {cap}（{w}x{h} 上限）")
    print(path, f"{w}x{h}", f"colors={len(colors)}/{cap}", "OK" if not errors else "FAIL")
    for e in errors[:10]:
        print("  -", e)
    return not errors


if __name__ == "__main__":
    ok = all(check(p) for p in sys.argv[1:])
    sys.exit(0 if ok else 1)
