"""按 wastland_ai_pixel_spec.md §5 Step 5 批量修正 Wastland PNG 的 Unity .meta 导入设置。

- 全部：PPU 32、Filter Mode Point、无压缩、无 Mipmap、sRGB、Alpha Is Transparency
- 图集（tiles/*.png 128x128 → 32x32；*_8frame.png 512x64 → 64x64；*_6state.png 384x64 → 64x64）
  Sprite Mode = Multiple，并按 Unity 2022.3 spriteSheet 格式写入切片子 Sprite
- 单图保持 Sprite Mode = Single
"""
import os
import re
import sys
import uuid
from PIL import Image

ROOT = "Assets/Art/wastland"


def cell_size(rel):
    """返回 (切片宽, 切片高)；0 表示 Single 单图。"""
    name = os.path.basename(rel)
    if "/tiles/" in rel:
        return (32, 32)
    # decals 中 4x4 贴花瓦片集（透明底、每格 32x32）；96x96 光池为单张贴花保持 Single
    if name in ("decal_wastland_ground.png", "decal_wastland_blood.png"):
        return (32, 32)
    if name.endswith("_3view.png") or name.endswith("_8dir.png"):
        return (48, 64)
    if name.endswith("_8frame.png"):
        return (64, 64)
    if name.endswith("_6state.png"):
        return (64, 64)
    return (0, 0)


def sprite_sheet(name, w, h, cw, ch):
    cols, rows = w // cw, h // ch
    lines = [
        "  spriteSheet:",
        "    serializedVersion: 2",
        "    sprites:",
    ]
    table = []
    for r in range(rows):
        for c in range(cols):
            idx = r * cols + c
            sname = f"{name}_{idx}"
            internal_id = str(uuid.uuid4().int % (2**63) * 2 - 2**63)
            sprite_id = uuid.uuid4().hex[:16] + "0800000000000000"
            table.append((sname, internal_id))
            lines += [
                "    - serializedVersion: 2",
                f"      name: {sname}",
                "      rect:",
                "        serializedVersion: 2",
                f"        x: {c * cw}",
                f"        y: {(rows - 1 - r) * ch}",
                f"        width: {cw}",
                f"        height: {ch}",
                "      alignment: 0",
                "      pivot: {x: 0.5, y: 0.5}",
                "      border: {x: 0, y: 0, z: 0, w: 0}",
                "      outline: []",
                "      physicsShape: []",
                "      tessellationDetail: -1",
                "      bones: []",
                f"      spriteID: {sprite_id}",
                f"      internalID: {internal_id}",
                "      vertices: []",
                "      indices: ",
                "      edges: []",
                "      weights: []",
            ]
    lines += [
        "    outline: []",
        "    physicsShape: []",
        "    bones: []",
        f"    spriteID: {uuid.uuid4().hex[:16]}0800000000000000",
        "    internalID: 0",
        "    vertices: []",
        "    indices: ",
        "    edges: []",
        "    weights: []",
        "    secondaryTextures: []",
        "    nameFileIdTable:",
    ]
    for sname, internal_id in sorted(table):
        lines.append(f"      {sname}: {internal_id}")
    return "\n".join(lines) + "\n", len(table)


def fix(rel):
    meta_path = rel + ".meta"
    s = open(meta_path, encoding="utf-8").read()
    cell = cell_size(rel)

    s = re.sub(r"filterMode: \d+", "filterMode: 0", s)
    s = re.sub(r"spritePixelsToUnits: [\d.]+", "spritePixelsToUnits: 32", s)
    s = re.sub(r"textureCompression: \d+", "textureCompression: 0", s)
    s = re.sub(r"enableMipMap: \d+", "enableMipMap: 0", s)
    s = re.sub(r"alphaIsTransparency: \d+", "alphaIsTransparency: 1", s)
    s = re.sub(r"sRGBTexture: \d+", "sRGBTexture: 1", s)
    cw, ch = cell
    s = re.sub(r"spriteMode: \d+", f"spriteMode: {2 if cw else 1}", s)

    # 移除旧 spriteSheet 块（若有），保留其余字段
    s = re.sub(r"  spriteSheet:\n(?:    .*\n|\n)*", "", s)
    count = 0
    if cw:
        w, h = Image.open(rel).size
        assert w % cw == 0 and h % ch == 0, (rel, w, h, cw, ch)
        sheet, count = sprite_sheet(os.path.splitext(os.path.basename(rel))[0], w, h, cw, ch)
        marker = "  mipmapLimitGroupName: "
        assert marker in s, rel
        s = s.replace(marker, sheet + marker)

    open(meta_path, "w", encoding="utf-8", newline="\n").write(s)
    return count


def main():
    total, sprites = 0, 0
    roots = sys.argv[1:] or [ROOT]
    targets = []
    for root in roots:
        if os.path.isfile(root):
            targets.append(root.replace("\\", "/"))
        else:
            for dirpath, _, files in os.walk(root):
                for fn in sorted(files):
                    if fn.endswith(".png"):
                        targets.append(os.path.join(dirpath, fn).replace("\\", "/"))
    for rel in targets:
        n = fix(rel)
        total += 1
        sprites += n
        if n:
            print(f"{rel}: {n} sprites")
    print(f"fixed {total} .meta files, {sprites} sliced sprites")


if __name__ == "__main__":
    main()
