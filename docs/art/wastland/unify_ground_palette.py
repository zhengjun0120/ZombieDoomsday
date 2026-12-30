"""统一地面三套瓦片色阶： asphalt / sidewalk 各提亮 1 级，与 curb 的人行道 L、柏油 M 对齐。"""
from PIL import Image

DIR = "Assets/Art/wastland/tiles/"
REFS = "docs/art/wastland/refs/"
MAP = {
    (0x0B, 0x0D, 0x12): (0x0B, 0x0D, 0x12),  # K 描边不变
    (0x1B, 0x1F, 0x2A): (0x2E, 0x34, 0x40),  # d -> D
    (0x2E, 0x34, 0x40): (0x4C, 0x56, 0x6A),  # D -> M
    (0x4C, 0x56, 0x6A): (0x6D, 0x73, 0x78),  # M -> L
    (0x6D, 0x73, 0x78): (0x88, 0x92, 0xA6),  # L -> H
    (0x88, 0x92, 0xA6): (0x88, 0x92, 0xA6),  # H 不变
}

for name in ("tile_wastland_asphalt", "tile_wastland_sidewalk"):
    im = Image.open(DIR + name + ".png").convert("RGBA")
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (*MAP[(r, g, b)], 255)
    im.save(DIR + name + ".png")
    im.resize((512, 512), Image.NEAREST).save(REFS + name + "_preview_4x.png")
    print("unified", name)
