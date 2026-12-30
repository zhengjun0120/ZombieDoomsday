# Wastland AI 生成记录表

依据 `Assets/Art/wastland/wastland_ai_pixel_spec.md` §7.3；原始输出放 `raw/`，参考与预览放 `refs/`，成品放 `Assets/Art/wastland/` 对应子目录。

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/props/prop_wastland_wreck_car.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.0** §6.4 模板 D + `{STYLE_CORE}` 全文，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 最近邻降采样到 19×30 并居中于 32×32 → 23 色板内 6 色限色 → 人工清像素并按原始构图重绘修正（`docs/art/wastland/paint_wreck_car.py`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | **已作废（v1.0 90° 正俯视，不符合 v1.1 斜 3/4 八向规范）；保留作参考，待重制为 `prop_wastland_wreck_car_8dir.png`** |

## 本次完整提示词

```text
top-down pixel art game asset, bird's-eye view, orthographic camera pitched about 75 degrees downward, not isometric, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, chunky pixels, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single top-down pixel art sprite of a wrecked sedan, front facing up, seen from directly above, weathered slate-gray body with brown rust patches, shattered windows, one door left open, faded hazard stripe on the roof, flattened tires, centered, occupying about 70 percent of the frame, isolated on a flat solid magenta background #FF00FF, no ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no logo, no license plate, no watermark, not isometric, no perspective, no 3D render, no photorealistic, no anti-aliasing, no blur, no gradient.
```

| `Assets/Art/wastland/props/prop_wastland_wreck_car_up_left.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.2** §6.4 模板 D 索引 3（`up_left`）+ v1.2 `{STYLE_CORE}` 全文，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 94×60 居中于 96×64 → 23 色板内 9 色限色 → 1px 描边与人工清像素（`docs/art/wastland/process_wreck_car_up_left.py`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |
| `Assets/Art/wastland/props/prop_wastland_manhole.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.2** §6.4 模板 C + v1.2 `{STYLE_CORE}`，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 62×45 居中于 64×64 → 23 色板内 7 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |
| `Assets/Art/wastland/props/prop_wastland_streetlamp.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.2** §6.4 模板 C + v1.2 `{STYLE_CORE}`，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 14×62 居中于 32×64 → 23 色板内 7 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |
| `Assets/Art/wastland/decals/decal_wastland_lightpool_warm.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.2** §6.4 模板 E 光池变体，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 最近邻缩到 94×78 居中于 96×96 → 按亮度分 3 档映射到 `#8A5A35`/`#B98A55`/`#F2B441`，保留 2×2 抖动外缘，无描边（`docs/art/wastland/process_lightpool.py`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Sorting -5、Center Pivot |
| `Assets/Art/wastland/props/prop_wastland_barricade.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.2** §6.4 模板 C，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 60×62 居中于 64×64 → 23 色板内 7 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot；`raw_01` 深色纹理背景作废，采用 `raw_02` |
| `Assets/Art/wastland/tiles/tile_wastland.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.3** §6.4 模板 A（4×4 分格要求），见下方 | 工具未返回 | 2048×2048（2K，1:1） | 模型出连续街景 → 按 16 个区域逐格裁切、6 色子集块主色降采样到 32×32 并拼成 128×128（`docs/art/wastland/process_tileset.py`） | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 已验收，128×128（4×4，16 格）、11 色 / 12 色上限、每格 ≤6 色、PPU 32、Multiple 切片 |
| `Assets/Art/wastland/props/prop_wastland_vending.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.3** §6.4 模板 C，红色版提示词见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 30×52 居中于 32×64 → 23 色板内 8 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`）+ 手工补回青色屏幕 3×3 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot；灰蓝版 `raw_01` 作废，采用红色版 `raw_02` |
| `Assets/Art/wastland/tiles/tile_wastland_asphalt.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.3** §6.4 模板 A 沥青路面变体，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 从周期纹理错位裁 16 块 448×448 → 6 色冷调子集块主色降采样到 32×32 并去孤立噪点（`docs/art/wastland/process_asphalt.py`） | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 已验收，128×128（4×4，16 格）、6 色、PPU 32、Multiple 切片 |
| `Assets/Art/wastland/tiles/tile_wastland_sidewalk.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.3** §6.4 模板 A 人行道变体，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 按 raw 的 4×4 混凝土板格各裁 512×512 → 6 色冷调子集块主色降采样到 32×32 并去孤立噪点（`docs/art/wastland/process_sidewalk.py`） | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 已验收，128×128（4×4，16 格）、6 色、PPU 32、Multiple 切片 |
| `Assets/Art/wastland/tiles/tile_wastland_curb.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.3** §6.4 模板 A 路缘交接变体，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 按 raw 的 4×4 路缘格各裁 512×512 → 6 色冷调子集块主色降采样到 32×32 并去孤立噪点（`docs/art/wastland/process_curb.py`） | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 已验收，128×128（4×4，16 格）、6 色、PPU 32、Multiple 切片；上人行道/下马路朝向 |
| `Assets/Art/wastland/tiles/tile_wastland_curb_reverse.png` | 无新 AI 生图（由已验收素材合成） | 规范 v1.4 §10 WT-T06 | — | 128×128（4×4） | 由 `tile_wastland_curb.png` 定向重绘：上马路 / 1px 路面投影 / 3px 月光顶盖 / 暗缝 / 下人行道，保留左上月光（`docs/art/wastland/process_curb_variants.py`） | WorkBuddy | 2026-12-25 | 已验收，6 色、PPU 32、Multiple 切片 |
| `Assets/Art/wastland/tiles/tile_wastland_curb_corner.png` | 无新 AI 生图（由已验收素材合成） | 规范 v1.4 §10 WT-T07 | — | 128×128（4×4） | 由三套地面瓦片按 L 型几何合成：NW/NE/SW/SE 四象限各 4 变体，水平边按南向/北向遮挡、垂直边 2px 顶盖 + 1px 侧面（`docs/art/wastland/process_curb_variants.py`） | WorkBuddy | 2026-12-25 | 已验收，6 色、PPU 32、Multiple 切片 |
| `tile_wastland_asphalt.png` / `tile_wastland_sidewalk.png`（色阶修正） | 无新 AI 生图 | 规范 v1.4 地面色阶统一约定 | — | 128×128 | 各提亮 1 级，与 `tile_wastland_curb.png` 的柏油/人行道色阶对齐（`docs/art/wastland/unify_ground_palette.py`） | WorkBuddy | 2026-12-25 | 已验收，6 色、PPU 32 |
| `Assets/Art/wastland/props/prop_wastland_traffic_light.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 C，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 29×62 居中于 32×64 → 23 色板内 7 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`）+ 人工熄灭中灯、加强上灯红芯 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |

## v1.4 红绿灯提示词（模板 C）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, rust brown #8A5A35, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single isolated object: tall abandoned traffic light at a city intersection, dark metal vertical pole with a bent horizontal arm, rectangular three-lamp signal housing with visible top face, front face and shadowed side face, amber and green lenses dark and broken, only the top red #E8473F lens still glowing faintly, rust patches, cracked glass, dangling wire, cold moonlight on the upper-left edges, centered, strong readable silhouette, 1px dark outline. IMPORTANT: the entire background behind the object must be a completely flat, uniform, solid bright magenta #FF00FF color filling the whole canvas edge to edge with no gradient, no vignette, no texture, no dark border, no blue or purple glow. No ground, no light pool on ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no numbers, no logo, no brand, no watermark, no dark blue background, no black background, no navy background, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出：`docs/art/wastland/raw/prop_wastland_traffic_light_raw_01.png`
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_traffic_light_preview_6x.png`
- 预检结果：`check_asset.py` 通过，32×64、7 色 / 8 色上限、无半透明像素、全部在 23 色板内

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/props/prop_wastland_trashcan.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 C | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 19×30 居中于 32×32 → 6 色限色 → 1px 描边与清像素（`process_asset.py`，`--darken 0.86`）+ 手工补锈斑与月光高光 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |
| `Assets/Art/wastland/props/prop_wastland_hydrant.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 C | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 19×30 居中于 32×32 → 6 色限色 → 1px 描边与清像素（`process_asset.py`，`--darken 0.86`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |

- 垃圾桶原始输出：`docs/art/wastland/raw/prop_wastland_trashcan_raw_01.png`，6× 预览 `refs/prop_wastland_trashcan_preview_6x.png`（6 色）
- 消防栓原始输出：`docs/art/wastland/raw/prop_wastland_hydrant_raw_01.png`，6× 预览 `refs/prop_wastland_hydrant_preview_6x.png`（6 色）
- 预检结果：两件均 `check_asset.py` 通过，32×32、6 色 / 6 色上限、无半透明像素、全部在 23 色板内

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/decals/decal_wastland_ground.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 E 贴花图集，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 4×4 分格抠洋红底 → 块主色降采样到 32×32 → 每行 6 色子集限色、去孤立噪点（`docs/art/wastland/process_decals.py`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，128×128（16×32×32）、9 色、每格 ≤6 色、PPU 32、Sorting -5 |

## v1.4 地面杂物贴花图集提示词（模板 E）

```text
oblique 3/4 top-down pixel art game decal sheet, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, flat even ambient light, no perspective, no horizon. A strict 4 columns by 4 rows square grid of 16 separate ground decal sprites, each decal centered inside its 32x32 cell with clear empty margin around it so decals never touch cell borders, each decal isolated on a completely flat uniform solid bright magenta #FF00FF background. Row 1: thin road crack, branching crack web, jagged pothole crack, small rubble crack. Row 2: small stylized dark blood spatters, dark blood smear, dried blood stain, tiny blood droplets (stylized not gory). Row 3: scattered paper scraps, torn newspaper fragments, crumpled flyer pieces, paper and fine dust. Row 4: crack with paper scraps, blood stain with crack, scattered small gravel and dust, mixed debris of paper and grit. Colors: dark navy #0B0D12 and #1B1F2A outlines, cold blue-gray #2E3440 #4C566A #6D7378 concrete tones, bone-white #D8DEE9 paper, dark blood #6B1824 and #B82332, rust brown #8A5A35. No ground tiles, no asphalt background, no sidewalk, no curb, no props, no characters, no cars, no text, no letters, no readable words, no logo, no watermark, no vignette, no dark border, no blue or purple glow, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur, no drop shadow.
```

- 原始输出：`docs/art/wastland/raw/decal_wastland_ground_raw_01.png`
- 4× 放大预览（深灰底衬托透明）：`docs/art/wastland/refs/decal_wastland_ground_preview_4x.png`
- 16 格顺序：行 1 裂纹 ×4；行 2 风格化血迹 ×4；行 3 纸屑 ×4；行 4 混合杂物 ×4
- 预检结果：`check_asset.py` 通过，128×128、9 色 / 12 色上限、每格 ≤6 色、无半透明像素、全部在 23 色板内

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/props/prop_wastland_rubble_pile.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 C | 工具未返回 | 2048×2048（2K，1:1） | 抠洋红底 → 块主色降采样到 62×49 居中于 64×64 → 23 色板内 7 色限色 → 1px 描边与清像素（`docs/art/wastland/process_asset.py`，`--darken 0.86`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，PPU 32、Bottom Center Pivot |

- 原始输出：`docs/art/wastland/raw/prop_wastland_rubble_pile_raw_01.png`
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_rubble_pile_preview_6x.png`
- 预检结果：`check_asset.py` 通过，64×64、7 色 / 8 色上限、无半透明像素、全部在 23 色板内

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/tiles/tile_wastland_wall.png` | ImageGen（构图参考）+ 程序化像素绘制 | 规范 **v1.4** §10 WT-T08 | 工具未返回 | 2048×2048（2K，参考图） | AI 行 1 砖墙/破窗构图参考；因 512→32 降采样混叠砖缝、侧向出图方向不符，改由 `docs/art/wastland/process_wall.py` 在 32×32 网格精确绘制四向各 4 变体，统一 6 色地面色阶与左上月光 | WorkBuddy | 2026-12-25 | 已验收，128×128、6 色、PPU 32、Multiple 切片 |

- 参考原始输出：`docs/art/wastland/raw/tile_wastland_wall_raw_01.png`
- 4× 放大预览：`docs/art/wastland/refs/tile_wastland_wall_preview_4x.png`
- 行序（每方向 4 变体）：行 1 北墙（月光顶盖 + 砖墙正面 + 暗窗 + 柏油）；行 2 南墙（柏油 + 投影 + 窄顶盖 + 暗砖背面）；行 3 西墙（月光顶盖 + 5px 东向侧面 + 柏油）；行 4 东墙（柏油 + 5px 西向侧面 + 月光顶盖）
- 预检结果：`check_asset.py` 通过，128×128、6 色、无半透明像素、全部在 23 色板内

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Assets/Art/wastland/decals/decal_wastland_blood.png` | ImageGen（默认模型，工具未返回具体模型号） | 规范 **v1.4** §6.4 模板 E 血迹图集，见下方 | 工具未返回 | 2048×2048（2K，1:1） | 4×4 分格内缩 16px 抠洋红底避开格线 → 块主色降采样到 32×32 → 血色系 ≤5 色限色 → 黑块内部改暗血、保留 1px 外描边（`docs/art/wastland/process_blood.py`） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 已验收，128×128（16×32×32）、5 色、PPU 32、Sorting -5 |

## v1.4 丰富血迹贴花提示词（模板 E）

```text
oblique 3/4 top-down pixel art game decal sheet, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, flat even ambient light, no perspective, no horizon, stylized cartoon violence, not gory, no bodies, no organs, no graphic horror. A strict 4 columns by 4 rows square grid of 16 separate ground blood decal sprites, each decal centered inside its 32x32 cell with clear empty margin around it so decals never touch cell borders, each decal isolated on a completely flat uniform solid bright magenta #FF00FF background. Colors only: dark dried blood #6B1824, blood red #B82332, tiny warning red highlight #E8473F, dark outline #0B0D12. Row 1: small blood droplets, medium splatter, large radial splatter, scattered fine spray. Row 2: small blood puddle, irregular blood pool, dried dark blood stain, cracked dried blood. Row 3: short drag smear, long drag trail, bloody boot print, smeared handprint shape. Row 4: blood with road cracks, blood with scattered paper scraps, blood with dust and gravel, faded dark blood residue. No ground tiles, no asphalt background, no sidewalk, no curb, no props, no characters, no cars, no text, no letters, no logo, no watermark, no vignette, no dark border, no blue or purple glow, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur, no drop shadow.
```

- 原始输出：`docs/art/wastland/raw/decal_wastland_blood_raw_01.png`
- 深灰底 4× 放大预览：`docs/art/wastland/refs/decal_wastland_blood_preview_4x.png`
- 16 格顺序：行 1 滴落/飞溅 ×4；行 2 血泊/干涸 ×4；行 3 拖痕/脚印/手印 ×4；行 4 混合裂纹/纸屑/灰尘/残迹 ×4
- 预检结果：`check_asset.py` 通过，128×128、5 色 / 12 色上限、每格 ≤5 色、无半透明像素、全部在 23 色板内

## v1.3 路缘交接提示词（模板 A 路缘变体）

```text
oblique 3/4 top-down pixel art game tileset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 reflections, tiny neon cyan #6AD6D8 glints, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting. A strict 4 columns by 4 rows square grid of 16 separate seamless 32x32 curb-edge transition tiles, each tile fills its square cell completely edge to edge with no gap, no grid line, no border, no margin, flat even ambient light, no perspective. Every tile shows the sidewalk-to-asphalt boundary in the same orientation: lighter concrete sidewalk #6D7378 across the upper portion, darker asphalt #4C566A across the lower portion, with a horizontal curb edge across the middle made of a bright moonlit top cap #8892A6 on the upper third of the curb and a vertical shadowed front face #2E3440 on the lower two thirds, plus 1px dark outline #0B0D12. Variants include: clean straight curb, cracked curb, chipped curb corner, curb with storm drain grate, curb with dead weeds in seam, curb with shallow amber-reflecting puddle, curb ramp, curb with scattered rubble, curb with faded yellow paint fragment. No walls, no buildings, no props, no cars, no characters, no text, no letters, no logo, no watermark, no magenta background, no dark border, no vignette, no frame, not pure top-down flat, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出：`docs/art/wastland/raw/tile_wastland_curb_raw_01.png`（模型直接出 4×4 路缘格）
- 4× 放大预览：`docs/art/wastland/refs/tile_wastland_curb_preview_4x.png`
- 预检结果：`check_asset.py` 通过，128×128、6 色、每格 ≤6 色、无半透明像素、全部在 23 色板内

## v1.3 人行道提示词（模板 A 人行道变体）

```text
oblique 3/4 top-down pixel art game tileset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 reflections, tiny neon cyan #6AD6D8 glints, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting. A seamless top-down concrete sidewalk pavement texture made for slicing into 32x32 square tiles: weathered concrete slabs with straight expansion joint seams, chipped slab edges, fine cracks, dark oil and dirt stains, small scattered gravel, a few dead weeds in seams, faint damp patches, subtle aggregate grain; flat even ambient light, no perspective, no horizon, no asphalt road, no curb wall, no wall, no props, no cars, no characters, no text, no letters, no logo, no watermark, no magenta background, no dark border, no vignette, no frame, not pure top-down with visible side faces, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出：`docs/art/wastland/raw/tile_wastland_sidewalk_raw_01.png`（模型直接出 4×4 混凝土板格）
- 4× 放大预览：`docs/art/wastland/refs/tile_wastland_sidewalk_preview_4x.png`
- 预检结果：`check_asset.py` 通过，128×128、6 色、每格 6 色、无半透明像素、全部在 23 色板内

## v1.3 柏油马路提示词（模板 A 路面变体）

```text
oblique 3/4 top-down pixel art game tileset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 reflections, tiny neon cyan #6AD6D8 glints, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting. A seamless top-down asphalt road surface texture made for slicing into 32x32 square tiles: worn dark blue-gray asphalt with subtle aggregate grain, fine cracks, darker potholes, oil stains, damp patches with faint amber streetlight reflections, faded road paint fragments, scattered small gravel and dust, a few dead weeds at cracks; flat even ambient light, no perspective, no horizon, no curb, no sidewalk, no wall, no props, no cars, no characters, no text, no letters, no logo, no watermark, no magenta background, no dark border, no vignette, no frame, not pure top-down with visible side faces, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出：`docs/art/wastland/raw/tile_wastland_asphalt_raw_01.png`（高频亮点在清像素阶段剔除，仅保留 6 色低对比冷调）
- 4× 放大预览：`docs/art/wastland/refs/tile_wastland_asphalt_preview_4x.png`
- 预检结果：`check_asset.py` 通过，128×128、6 色、每格 6 色、无半透明像素、全部在 23 色板内

## v1.3 红色售货机提示词（模板 C，替换原灰蓝版）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, faded crimson red #B82332 and bright warning red #E8473F painted metal body, dark red #6B1824 shadow side, concrete #6D7378, bone-white #D8DEE9 highlights, warm brown rust #8A5A35, neon cyan #6AD6D8 accents, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single isolated object: tall abandoned RED vending machine, faded crimson red #B82332 painted metal cabinet with bright red #E8473F highlights on the top face and dark red #6B1824 shadow on the side face, boarded-up glass front with brown wooden planks, small dim flickering cyan #6AD6D8 screen on the front face, rust patches and chipped paint revealing dark metal, coin slot and empty selection buttons, visible top face, front face and shadowed side face, cold moonlight on the upper-left edges, faint cyan glow on the screen bezel, centered, strong readable silhouette, 1px dark outline. IMPORTANT: the entire background behind the object must be a completely flat, uniform, solid bright magenta #FF00FF color filling the whole canvas edge to edge with no gradient, no vignette, no texture, no dark border, no blue or purple glow. No ground, no light pool on ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no numbers, no logo, no brand, no watermark, no dark blue background, no black background, no navy background, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出（采用，红色版）：`docs/art/wastland/raw/prop_wastland_vending_red_raw_02.png`
- 作废原始输出：`docs/art/wastland/raw/prop_wastland_vending_raw_01.png`（灰蓝版，按用户要求改红）
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_vending_preview_6x.png`
- 预检结果：`check_asset.py` 通过，32×64、8 色 / 8 色上限、无半透明像素、全部在 23 色板内

## v1.3 瓦片集提示词（模板 A）

```text
oblique 3/4 top-down pixel art game tileset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 accents, crisp 1-pixel dark outline where applicable, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting. A strict 4 columns by 4 rows square grid of 16 separate seamless 32x32 ground and wall tiles, each tile fills its square cell completely edge to edge with no gap, no grid line, no border, no margin, flat even ambient light, no perspective, tiles repeat cleanly side by side. Row 1 left to right: cracked asphalt, clean worn asphalt, faded white crosswalk stripes on asphalt, faded stop line on asphalt. Row 2: broken sidewalk concrete slabs, concrete curb transition, shallow puddle reflecting amber streetlight and cyan glint, round metal manhole cover. Row 3: scattered concrete rubble, dead weeds growing in road cracks, wall top cap with cold moonlight on the upper third, vertical wall front face with dark cracks on the lower two thirds. Row 4: wall corner piece showing top cap and front face, wall side face in shadow, doorway threshold, scattered paper scraps and dust. No props, no characters, no cars, no text, no letters, no logo, no watermark, no magenta background, no dark background, no vignette, no frame, not pure top-down, not isometric, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出：`docs/art/wastland/raw/tile_wastland_raw_01.png`（模型出连续街景而非分格图，按 §5 Step 3 人工裁切修成瓦片）
- 4× 放大预览：`docs/art/wastland/refs/tile_wastland_preview_4x.png`
- 16 格顺序（从左到右、从上到下）：`asphalt_clean, asphalt_crack, crosswalk, stop_line, sidewalk, curb, puddle, manhole, rubble, weeds, wall_top, wall_front, wall_corner, wall_side, doorway, paper_dust`
- 预检结果：`check_asset.py` 通过，128×128、11 色 / 12 色上限、每格 ≤6 色、无半透明像素、全部在 23 色板内

## v1.2 路障提示词（模板 C，强制纯洋红底）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single isolated object: weathered road barricade with faded amber and dark hazard stripes, wide horizontal barrier board with visible top face and front face, metal A-frame legs, small broken amber warning lamp on one end, rust patches and chipped paint, centered, strong readable silhouette, 1px dark outline, cold moonlight on upper-left edges, faint amber glow on the broken warning lamp. IMPORTANT: the entire background behind the object must be a completely flat, uniform, solid bright magenta #FF00FF color filling the whole canvas edge to edge with no gradient, no vignette, no texture, no dark border, no blue or purple glow. No ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no numbers, no logo, no watermark, no dark blue background, no black background, no navy background, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur.
```

- 原始输出（采用）：`docs/art/wastland/raw/prop_wastland_barricade_raw_02.png`
- 作废原始输出：`docs/art/wastland/raw/prop_wastland_barricade_raw_01.png`（模型出深蓝纹理背景，未采用）
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_barricade_preview_6x.png`
- 预检结果：`check_asset.py` 通过，64×64、7 色 / 8 色上限、无半透明像素、全部在 23 色板内

## v1.2 暖色光池提示词（模板 E 光池变体）

```text
oblique 3/4 top-down pixel art game asset, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting. Top-down pixel art ground decal lying flat on the orthogonal square ground: soft-edged warm amber streetlight pool made of 3 hard stepped color bands, dark warm brown outer ring #8A5A35, muted amber middle #B98A55, bright sodium-amber core #F2B441, irregular stepped oval silhouette with 2x2 ordered dither at the outer edge, no blur, no feathering, no cast shadow, no ground texture, no road, no props, no characters, centered, isolated on flat solid magenta background #FF00FF, no border, no frame, no text, no letters, no logo, no watermark, not isometric, no perspective, no 3D render, no photorealistic, no anti-aliasing, no blur, no gradient.
```

- 原始输出：`docs/art/wastland/raw/decal_wastland_lightpool_warm_raw_01.png`
- 4× 放大预览：`docs/art/wastland/refs/decal_wastland_lightpool_warm_preview_4x.png`
- 预检结果：`check_asset.py` 通过，96×96、3 色 + 透明、无半透明像素、全部在 23 色板内

## v1.2 路灯提示词（模板 C）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, eight-direction sprite sheet ready, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single oblique 3/4 top-down pixel art sprite, broken street lamp with an amber emissive lamp head, tall slightly bent cast-iron pole, cracked glass lantern glowing warm sodium-amber #F2B441, rusted base plate, dangling power wire, small rust patches, centered, showing top face plus front and side faces, strong readable silhouette, 1px dark outline, cold moonlight on the upper-left edges of the pole, amber glow on the lamp head and adjacent metal, isolated on flat solid magenta background #FF00FF, no ground, no light pool on ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no logo, no watermark, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur, no gradient.
```

- 原始输出：`docs/art/wastland/raw/prop_wastland_streetlamp_raw_01.png`
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_streetlamp_preview_6x.png`
- 预检结果：`check_asset.py` 通过，32×64、7 色 / 8 色上限、无半透明像素、全部在 23 色板内

## v1.2 井盖提示词（模板 C）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, eight-direction sprite sheet ready, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single oblique 3/4 top-down pixel art sprite, rusted circular cast-iron manhole cover seen at an oblique 3/4 angle, elliptical lid with raised rim, concentric diamond tread pattern, four small bolt heads, thick iron edge facing the viewer, small cracks and brown rust patches, a thin broken asphalt collar around the rim, centered, showing top face plus front and side faces, strong readable silhouette, 1px dark outline, cold moonlight on the upper-left rim, faint amber reflection from a distant streetlight on the wet metal, tiny cyan glint in a crack, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no logo, no watermark, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur, no gradient.
```

- 原始输出：`docs/art/wastland/raw/prop_wastland_manhole_raw_01.png`
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_manhole_preview_6x.png`
- 预检结果：`check_asset.py` 通过，64×64、7 色 / 8 色上限、无半透明像素、全部在 23 色板内

## v1.2 高精度单方向提示词（车头朝左上，索引 3）

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, eight-direction sprite sheet ready, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette. Single oblique 3/4 top-down pixel art sprite of a wrecked sedan, facing up-left three-quarter, rear and screen-left side visible, showing roof, trunk, rear window, side doors and wheels with clear volume and height, weathered slate-gray body with brown rust patches, shattered rear windshield, one side door left open, faded amber hazard stripe on the roof, flattened tires, cold moonlight on the top face and upper-left edges, 1px dark outline, consistent proportions and wheel-contact baseline, centered, occupying about 70 percent of the frame, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no drop shadow, no border, no frame, no text, no letters, no logo, no license plate, no watermark, not pure top-down, not isometric, no perspective distortion, no 3D render, no photorealistic, no anti-aliasing, no blur, no gradient.
```

- 原始输出：`docs/art/wastland/raw/prop_wastland_wreck_car_up_left_raw_01.png`
- 6× 放大预览：`docs/art/wastland/refs/prop_wastland_wreck_car_up_left_preview_6x.png`
- 预检结果：`check_asset.py` 通过，96×64、9 色 / 12 色上限、无半透明像素、全部在 23 色板内

---

## v1.0 旧版记录（已作废）

- 原始输出：`docs/art/wastland/raw/prop_wastland_wreck_car_raw_01.png`
- 8× 放大预览：`docs/art/wastland/refs/prop_wastland_wreck_car_preview_8x.png`
- 自动降采样试稿脚本：`docs/art/wastland/process_wreck_car.py`（降采样后细节糊成色块，未采用）
- 人工像素修正脚本：`docs/art/wastland/paint_wreck_car.py`（成品采用）
- 预检结果：`check_asset.py` 通过，32×32、6 色、无半透明像素、全部在 23 色板内

## v1.5 便利店室内场景批次（2026-12-28）

共用风格块：v1.4 `{STYLE_CORE}` 中的斜 3/4 俯视、正交方格、高像素密度、23 色板、左上月光；道具类均强制 `entire background completely flat uniform solid bright magenta #FF00FF`。工具：ImageGen 默认模型（未返回模型号与 seed），生成尺寸 2048×2048（2K，1:1）。

| 成品文件 | 主体提示词要点 | 后处理 | 状态 |
| --- | --- | --- | --- |
| `Assets/Art/wastland/tiles/tile_wastland_store_floor.png` | `4x4 square grid of 16 seamless 32x32 interior floor tiles, worn checkered ceramic tiles, cracked tiles, missing tile, faded red checker pattern, dirt stains` | AI 原图小砖格密度过高，降采样混叠；按红白棋盘配色由 `process_store_tiles.py` 在 32×32 网格精确绘制 16 格 | 已验收，128×128、5 色 |
| `Assets/Art/wastland/tiles/tile_wastland_store_wall.png` | `4x4 square grid of 16 seamless 32x32 interior wall tiles, white ceramic wall tiles with faded red stripe, cracked tiles, missing tiles showing concrete, water damage` | 同上，由 `process_store_tiles.py` 精确绘制骨白瓷砖 + 红条 16 格 | 已验收，128×128、6 色 |
| `Assets/Art/wastland/props/prop_wastland_storefront.png` | `broken convenience store storefront facade with shattered glass window panels, crooked metal door frame, faded red awning strip, blank signboard frame` | `process_asset.py --size 96x64 --darken 0.86`，7 色 | 已验收，96×64、7 色 |
| `Assets/Art/wastland/props/prop_wastland_shelf.png` | `toppled metal store shelf knocked over at an angle, bent frame, empty shelves with scattered cans and cardboard debris` | 抠底后连通域仅保留最大主体、剔除洋红底散点，再 64×64 限色 8 色 | 已验收，64×64、8/8 色 |
| `Assets/Art/wastland/props/prop_wastland_counter.png` | `abandoned convenience store checkout counter with broken cash register, bent metal frame, empty display rack, scattered paper scraps` | `process_asset.py --size 64x32 --darken 0.86`，7 色 | 已验收，64×32、7 色 |
| `Assets/Art/wastland/props/prop_wastland_fridge.png` | `tall abandoned glass-door beverage refrigerator with dim flickering cyan #6AD6D8 interior light, cracked glass door, empty shelves, rusted frame` | `process_asset.py --size 32x64 --darken 0.86`，7 色（含青光） | 已验收，32×64、7 色 |
| `Assets/Art/wastland/props/prop_wastland_ceiling_lamp.png` | `hanging ceiling fluorescent tube lamp fixture, one tube still glowing warm amber #F2B441, the other broken, dangling crooked from short wires` | `process_asset.py --size 32x32 --darken 0.86`，5 色（原 32×16 过窄改 32×32） | 已验收，32×32、5 色 |
| `Assets/Art/wastland/decals/decal_wastland_lightpool_cyan.png` | `cyan neon light pool made of 3 hard stepped color bands #3D6FB6 -> #6AD6D8 -> #D8DEE9, 2x2 ordered dither outer edge` | `process_lightpool_cyan.py` 提取青蓝区域、剔除外围碎石与散点、亮度分 3 档 | 已验收，96×96、3 色 + 透明 |

- 8 张原始输出：`docs/art/wastland/raw/{tile_wastland_store_floor,tile_wastland_store_wall,prop_wastland_storefront,prop_wastland_shelf,prop_wastland_counter,prop_wastland_fridge,prop_wastland_ceiling_lamp,decal_wastland_lightpool_cyan}_raw_01.png`
- 原图总览：`docs/art/wastland/refs/store_raw_contact.png`；道具预览总览：`refs/store_props_contact.png`
- 预检：8 件均通过 `check_asset.py`，PPU 32，色板、尺寸与 Alpha 合规；复用已完成的红色售货机、垃圾桶、暖光池、地面杂物与血迹贴花即可拼装整间便利店

## v1.6 A 门厅室内场景批次（2026-12-28）

共用风格块：v1.4 `{STYLE_CORE}` 中的斜 3/4 俯视、正交方格、高像素密度、23 色板、左上月光；单体道具强制 `entire background completely flat uniform solid bright magenta #FF00FF`。工具：ImageGen 默认模型（未返回模型号与 seed），2048×2048（2K，1:1）。

| 成品文件 | 主体提示词要点 | 后处理 | 状态 |
| --- | --- | --- | --- |
| `Assets/Art/wastland/tiles/tile_wastland_lobby_floor.png` | `4x4 grid of 16 seamless 32x32 interior lobby floor tiles, worn cold gray marble and terrazzo square tiles with warm amber veining, cracked tiles, chipped corners` | AI 小裂纹密度过高，按冷灰大理石＋琥珀金纹配色由 `process_lobby_tiles.py` 精确绘制 16 格 | 已验收，128×128、5 色 |
| `Assets/Art/wastland/tiles/tile_wastland_lobby_wall.png` | `4x4 grid of 16 seamless 32x32 interior lobby wall tiles, cold gray stone wall panels with dark wood wainscoting, thin warm amber brass trim line` | 同上，精确绘制石墙＋黄铜条＋深木护墙 16 格 | 已验收，128×128、7 色 |
| `Assets/Art/wastland/props/prop_wastland_reception_desk.png` | `abandoned reception desk with dark wood top, cold stone front panel, broken small desk lamp still glowing warm amber #F2B441, scattered paper scraps` | 模型出**纯黑背景**，改用四边 flood-fill 抠近黑像素（`max(rgb)<42`），再 64×32 限色 7 色 | 已验收，64×32、7 色 |
| `Assets/Art/wastland/props/prop_wastland_bench.png` | `old lobby waiting bench with rusted metal legs and broken wooden slats, one end slightly collapsed` | `process_asset.py --size 64x32 --darken 0.86` | 已验收，64×32、6 色 |
| `Assets/Art/wastland/props/prop_wastland_plant.png` | `dead potted lobby plant in a cracked terracotta pot, withered toxic-green leaves and dry branches, spilled soil` | `process_asset.py --size 32x32 --darken 0.86` | 已验收，32×32、4 色 |
| `Assets/Art/wastland/props/prop_wastland_signboard.png` | `freestanding lobby notice board with bent metal frame, blank torn notice panels, small warm amber emergency light clipped to the top` | `process_asset.py --size 32x64 --darken 0.86` | 已验收，32×64、7 色 |
| `Assets/Art/wastland/props/prop_wastland_lobby_door.png` | `broken double glass entrance door, one glass panel shattered with jagged shards, crooked metal frame, faded red blank sign header, stone threshold step` | `process_asset.py --size 96x64 --darken 0.86` | 已验收，96×64、7 色 |

- 7 张原始输出：`docs/art/wastland/raw/{tile_wastland_lobby_floor,tile_wastland_lobby_wall,prop_wastland_reception_desk,prop_wastland_bench,prop_wastland_plant,prop_wastland_signboard,prop_wastland_lobby_door}_raw_01.png`
- 原图总览：`docs/art/wastland/refs/lobby_raw_contact.png`；道具预览总览：`refs/lobby_props_contact.png`
- 预检：7 件均通过 `check_asset.py`，PPU 32，色板、尺寸与 Alpha 合规；复用暖光池、荧光灯、地面杂物与血迹贴花即可拼装整间门厅

## v1.7 B 储藏室室内场景批次（2026-12-28）

共用风格块：v1.4 `{STYLE_CORE}` 中的斜 3/4 俯视、正交方格、高像素密度、23 色板、左上月光；单体道具强制 `entire background completely flat uniform solid bright magenta #FF00FF`。工具：ImageGen 默认模型（未返回模型号与 seed），2048×2048（2K，1:1）。

| 成品文件 | 主体提示词要点 | 后处理 | 状态 |
| --- | --- | --- | --- |
| `Assets/Art/wastland/tiles/tile_wastland_storage_floor.png` | `4x4 grid of 16 seamless 32x32 warehouse floor tiles, worn concrete with expansion joints, faded amber safety lane markings, oil stains, tire scuffs, wood splinters` | AI 细节密度过高，按水泥＋琥珀安全线配色由 `process_storage_tiles.py` 精确绘制 16 格 | 已验收，128×128、6 色 |
| `Assets/Art/wastland/tiles/tile_wastland_storage_wall.png` | `4x4 grid of 16 seamless 32x32 warehouse wall tiles, concrete block wall with dark wood support beams, faded amber safety stripe, cracks, water damage` | 同上，精确绘制水泥砖＋木立柱＋黄黑警示条 16 格 | 已验收，128×128、8 色 |
| `Assets/Art/wastland/props/prop_wastland_crate.png` | `weathered wooden shipping crate with plank slats, metal corner brackets, blank label area, a broken plank` | `process_asset.py --size 32x32 --darken 0.86`，限色 6 色（首次 7 色超限，剔除 `#6D7378` 重做） | 已验收，32×32、6/6 色 |
| `Assets/Art/wastland/props/prop_wastland_barrel.png` | `dented rusted metal oil drum barrel with a faded amber paint band, lid with bung cap, dents and rust patches` | `process_asset.py --size 32x32 --darken 0.86`，限色 6 色（首次 7 色超限，剔除 `#6D7378` 重做） | 已验收，32×32、6/6 色 |
| `Assets/Art/wastland/props/prop_wastland_pallet.png` | `flat wooden shipping pallet with spaced top slats and three bottom runners, one broken slat, dust` | `process_asset.py --size 64x32 --darken 0.86`，板条间镂空透明 | 已验收，64×32、5 色 |
| `Assets/Art/wastland/props/prop_wastland_storage_shelf.png` | `tall heavy-duty industrial warehouse metal shelving rack with three tiers, a few wooden crates, bent upright post, dust and rust` | `process_asset.py --size 64x64 --darken 0.86` | 已验收，64×64、7 色 |
| `Assets/Art/wastland/props/prop_wastland_weapon_buy.png` | `wall-mounted weapon purchase rack for a rifle with a glowing warm amber indicator lamp, empty metal hooks, blank price display area` | `process_asset.py --size 32x64 --darken 0.86`；价格文字留空由 TMP 显示 | 已验收，32×64、7 色 |

- 7 张原始输出：`docs/art/wastland/raw/{tile_wastland_storage_floor,tile_wastland_storage_wall,prop_wastland_crate,prop_wastland_barrel,prop_wastland_pallet,prop_wastland_storage_shelf,prop_wastland_weapon_buy}_raw_01.png`
- 原图总览：`docs/art/wastland/refs/storage_raw_contact.png`；道具预览总览：`refs/storage_props_contact.png`
- 预检：7 件均通过 `check_asset.py`，PPU 32，色板、尺寸与 Alpha 合规

## v1.9 上下左右四向门与开合动画（2026-12-28）

> v1.8 三道区域门（a_b/b_c/c_d）已按用户要求整体作废并删除，以下为替代方案。

共用风格块：v1.4 `{STYLE_CORE}` 中的斜 3/4 俯视、正交方格、高像素密度、23 色板、左上月光；强制纯洋红底。工具：ImageGen 默认模型（未返回模型号与 seed），2048×2048（2K，1:1）。每向只生成 1 张关闭态 raw，再由 `process_doors.py` 合成 8 帧开合动画与开启态单帧，避免多次生成导致门框漂移。

| 方向 | 主体提示词要点 | 后处理 | 状态 |
| --- | --- | --- | --- |
| `down` | `closed double sliding door in a horizontal wall across the UPPER part, door FRONT face pointing DOWN, metal doorframe, two wooden panels, warm amber status lamp` | `process_asset.py --size 64x64` → 8 色 → `process_doors.py` 左右滑开 8 帧 | 已验收，64×64 / 512×64、8 色 |
| `up` | `BACK SIDE VIEW of a closed double door set in a horizontal wall across the LOWER part, pointing UP away from viewer, moonlit wall top cap, dark rear side of two wooden panels` | `raw_01` 出成正面视角作废，重生成 `raw_02` 为背向矮墙门；8 色 → 左右滑开 8 帧 | 已验收，64×64 / 512×64、8 色 |
| `left` | `closed double sliding door in a VERTICAL wall along the RIGHT side, door face pointing LEFT, narrow side face, thick moonlit top cap` | `process_asset.py --size 64x64` → 7 色 → 上下滑开 8 帧 | 已验收，64×64 / 512×64、7~8 色 |
| `right` | `closed double sliding door in a VERTICAL wall along the LEFT side, door face pointing RIGHT, narrow side face, thick moonlit top cap` | `process_asset.py --size 64x64` → 8 色 → 上下滑开 8 帧 | 已验收，64×64 / 512×64、8 色 |

- 关闭态原始输出：`docs/art/wastland/raw/door_wastland_{down,left,right}_closed_raw_01.png`、`door_wastland_up_closed_raw_02.png`（`up_raw_01` 正面视角作废）
- 原图总览 `refs/doors_4dir_raw_contact.png`；四向 8 帧动画总览 `refs/doors_4dir_animation_contact.png`
- 帧序：`0` 关闭 → `1` 开 1/4 → `2` 半开 → `3` 开 3/4 → `4` 全开 → `5` 关至 3/4 → `6` 半关 → `7` 将关；开门播 `0→4`，关门播 `4→7→0`
- 预检：12 个 PNG 全部通过 `check_asset.py`，PPU 32，色板、尺寸与 Alpha 合规

## v2.0 户外与室内全区域四向墙瓦片集（2026-12-28）

无新 AI 生图：以四向门同一套斜 3/4 遮挡规则与左上月光，由 `docs/art/wastland/process_wall_4dir.py` 统一程序化绘制 6 套四向墙壁边缘瓦片集（4×4 共 16 格，128×128，32×32/格，PPU 32，Multiple 切片，6~8 色）。行 1 北墙 / 行 2 南墙 / 行 3 西墙 / 行 4 东墙，每向 4 变体。

| 成品文件 | 区域 | 墙面特征 / 强调色 | 颜色数 |
| --- | --- | --- | --- |
| `Assets/Art/wastland/tiles/tile_wastland_wall.png` | 户外（WT-T08 升级） | 冷灰砖墙＋月光顶盖 / `#8A5A35` | 6 |
| `Assets/Art/wastland/tiles/tile_wastland_store_wall_4dir.png` | 便利店 | 骨白瓷砖＋褪色红横条 / `#B82332` | 7 |
| `Assets/Art/wastland/tiles/tile_wastland_lobby_wall_4dir.png` | A 门厅 | 冷灰石墙＋黄铜条＋深木护墙 / `#F2B441` | 6 |
| `Assets/Art/wastland/tiles/tile_wastland_storage_wall_4dir.png` | B 储藏室 | 水泥砖＋木立柱＋黄黑警示条 / `#F2B441` | 8 |
| `Assets/Art/wastland/tiles/tile_wastland_lab_wall_4dir.png` | C 实验区 | 蓝灰金属板＋青灯带＋毒绿管线 / `#6AD6D8` | 7 |
| `Assets/Art/wastland/tiles/tile_wastland_armory_wall_4dir.png` | D 军械库 | 钢灰装甲板＋铆钉＋警示红条 / `#E8473F` | 7 |

- 6 套总览：`docs/art/wastland/refs/walls_4dir_contact.png`；各套 4× 预览 `refs/tile_wastland_*_wall*_preview_4x.png`
- 预检：6 套均通过 `check_asset.py`，PPU 32，色板、尺寸与 Alpha 合规

## v2.1 四向封板木板与渐进破坏序列（2026-12-28）

无新 AI 生图：按 §10.4 四向门同一套斜 3/4 遮挡规则与左上月光，由 `docs/art/wastland/process_boards.py` 确定性绘制 `down/up/left/right` 四向封窗/封门木板，每向 6 级渐进破坏（`s0` 完整 → `s5` 完全破坏），对应主规范 FR-17「出怪口木板 0–6 块视觉」。

| 状态 | 木板形态 | 洞内效果 |
| --- | --- | --- |
| `s0` | 6 块完整、钉子齐全 | 暗洞封闭 |
| `s1` | 1 块裂纹、1 块缺角 | 暗洞 |
| `s2` | 1 块断裂、2 块裂纹、1 块缺角 | 露出窄缝 |
| `s3` | 2 块脱落、1 块断裂 | 洞口半开，中心毒绿 `#84B94A` 2×2 抖动微光 |
| `s4` | 仅 2 块残板悬空、1 块断裂 | 洞口大开，微光增强 |
| `s5` | 全数脱落，仅残钉与地面木屑 | 洞口全开，微光最亮 |

- 色彩：8 色子集 `#0B0D12` / `#1B1F2A` / `#8892A6` / `#4A3324` / `#8A5A35` / `#B98A55` / `#C98B62` / `#84B94A`（全部取自 v0.2 23 色板），1px 外描边、透明底、PPU 32、Center Pivot
- 成品：`Assets/Art/wastland/boards/board_wastland_<down|up|left|right>_{s0..s5,6state}.png`（共 28 个 PNG：24 张 64×64 单帧 + 4 张 384×64 横向 6 帧状态表，Multiple 切片）
- 4×6 总览：`docs/art/wastland/refs/boards_4dir_damage_contact.png`
- 预检：28 个 PNG 全部通过 `check_asset.py`，单帧 5~8 色（上限 8），状态表 7~8 色（上限 12）

## v2.2 男性幸存者三视图（2026-12-29）

工具：ImageGen 默认模型（未返回模型号与 seed），2048×2048（2K，1:1），纯洋红底一次成功。

**提示词要点（`{STYLE_CORE}` + 模板 G 三视图变体）**：
`oblique 3/4 top-down pixel art character turnaround sheet, camera pitched about 45 to 55 degrees, orthogonal square grid, not isometric diamond, high pixel density, limited 23-color palette, three separate views of the SAME adult male survivor arranged in ONE HORIZONTAL ROW: front facing down, right side profile, back facing up; tattered gray-blue jacket, bandaged forearm, brown leather backpack straps, utility belt, cargo pants, boots; identical height, head-to-body ratio, clothing colors, gear placement and foot baseline; cold moonlight rim light from upper-left, 1px dark outline, no ground, no cast shadow, no weapons, no text; entire background completely flat uniform solid bright magenta #FF00FF`

| 成品文件 | 后处理 | 状态 |
| --- | --- | --- |
| `Assets/Art/wastland/characters/char_wastland_survivor_male_3view.png` | 抠洋红底 → 按三等分裁正面/右侧/背面 → 块主色降采样到 23×62、脚底对齐 y=63 居中于 48×64 → 填洞、1px 描边、左上月光轮廓光、6 色限色 → 拼 144×64 表（`docs/art/wastland/process_survivor_male.py`） | 已验收，144×64（3×48×64）、6 色、PPU 32、Multiple 切片 |
| `Assets/Art/wastland/characters/char_wastland_survivor_male_{down,right,up}.png` | 从三视图表导出独立单帧（对应八向索引 0/6/4） | 已验收，48×64、6 色、PPU 32、Bottom Center Pivot |

- 原始输出：`docs/art/wastland/raw/char_wastland_survivor_male_3view_raw_01.png`
- 缩小预览与 4× 成品预览：`docs/art/wastland/refs/char_wastland_survivor_male_3view_raw_01_small.png`、`refs/char_wastland_survivor_male_3view_preview_4x.png`
- 色彩：6 色子集 `#0B0D12` / `#2E3440` / `#4C566A` / `#8892A6` / `#C98B62`（肤色限定）/ `#8A5A35`，Alpha 仅 0/255
- 预检：4 个 PNG 全部通过 `check_asset.py`；`.meta` 已按 PPU 32 / Point / Multiple 48×64 切片配置（3 个子 Sprite）

### v2.2 修订：男性幸存者改为 3 头身 Q 版比例（2026-12-29）

> 首版 `char_wastland_survivor_male_3view_raw_01.png` 约 7 头身、比例接近真人，按用户要求作废；成品已由 `char_wastland_survivor_male_chibi_3view.png` 覆盖重做，`.meta` 与 GUID 保持不变。

- 新提示词在 v2.2 原提示词基础上，将风格改为 `16-bit retro top-down shooter game sprite, stylized CHIBI game character proportions: exactly 3-head-tall (oversized big head about one third of total height, compact short torso, broad shoulders, short sturdy stubby legs, oversized chunky boots, bulky oversized backpack), not realistic human proportions, not slender adult, not 7-head-tall`，并加入 `big face with simple pixel eyes, messy short hair, big rounded backpack silhouette`。
- 比例依据：`Assets/Art/P0/Characters/chr_player_idle_up.png` 16×16 占位剪影（头 5px / 身 6px / 腿 4px，约 3 头身）。
- 后处理不变（`process_survivor_male.py`）：抠洋红底 → 三等分 → 块主色降采样到 27~29×62 居中于 48×64、脚底 y=63 → 填洞、1px 描边、左上月光轮廓光、6 色限色 → 144×64 三视图表 + 3 张单帧。
- 预检：4 个 PNG 全部通过 `check_asset.py`，6 色、PPU 32；4× 预览 `refs/char_wastland_survivor_male_3view_preview_4x.png`；原图缩小预览 `refs/char_wastland_survivor_male_chibi_3view_raw_small.png`。

### v2.2 修订 2：男性幸存者改硬汉造型（2026-12-29）

> Q 版少年感 `char_wastland_survivor_male_chibi_3view.png`（`raw_02`）作废；成品已由 `char_wastland_survivor_male_hardboiled_3.png`（`raw_03`）覆盖重做，`.meta` 与 GUID 不变。

- 保持 3 头身 CHIBI 游戏比例，新增硬汉特征提示词：`RUGGED TOUGH HARD-BOILED MALE SURVIVOR: square blocky jaw, close-cropped buzz cut hair, thick dark eyebrows, short stubble beard and mustache, small cheek scar, grim determined expression, not cute, not boyish, not anime; worn dark gray-blue tactical vest with metal shoulder pads, heavy leather utility belt with large metal buckle, fingerless gloves, bandaged forearm, big scuffed brown leather backpack with bedroll, heavy dark combat boots`。
- 后处理：`process_survivor_male.py` 新增「只保留最大连通块」清除三分裁切边界残留线，以及正面 `fix_brows()` 把浓眉与双眼拆成 1 行眉 + 肤色间隔 + 1 行眼，避免 6 色限色后连成墨镜横杠；其余流程不变（27~37×62 居中于 48×64、脚底 y=63、6 色、左上月光轮廓光）。
- 预检：4 个 PNG 全部通过 `check_asset.py`，6 色、PPU 32；4× 预览 `refs/char_wastland_survivor_male_3view_preview_4x.png`；原图缩小预览 `refs/char_wastland_survivor_male_hardboiled_raw_small.png`。

## v2.3 男性幸存者八向图（2026-12-29）

沿用已验收的 3 头身 Q 版硬汉造型与 6 色子集（`process_survivor_male.py` 的 `PALETTE_HEX`），按规范 §5 Step 2 逐方向生成 5 张 2K raw（`down/right/up` 直接复用三视图单帧作为基准），避免一次画 8 向导致方向错乱。工具：ImageGen 默认模型（未返回模型号与 seed），2048×2048（2K，1:1），纯洋红底均一次成功。

| 方向（索引） | 主体提示词要点 | 原始输出 |
| --- | --- | --- |
| `down_left` (1) | `FACING DOWN-LEFT three-quarter, toward LOWER-LEFT of the screen, front face + screen-right side with backpack edge` | `raw/survivor_hardboiled_down_left.png` |
| `left` (2) | `FACING LEFT, pure left side profile, square jaw in profile, bulky brown backpack protruding to the right` | `raw/survivor_hardboiled_left.png` |
| `up_left` (3) | `FACING UP-LEFT three-quarter, back of head + full backpack with bedroll + narrow sliver of screen-right cheek` | `raw/survivor_hardboiled_up_left.png` |
| `up_right` (5) | `FACING UP-RIGHT three-quarter, back of head + full backpack with bedroll + narrow sliver of screen-left cheek` | `raw/survivor_hardboiled_up_right.png` |
| `down_right` (7) | `FACING DOWN-RIGHT three-quarter, toward LOWER-RIGHT of the screen, front face + screen-left side with backpack edge` | `raw/survivor_hardboiled_down_right.png` |

- 后处理（`docs/art/wastland/process_survivor_8dir.py`）：抠洋红底 → bbox 裁切 → 块主色降采样到 36~40×62 并脚底对齐 y=63 居中于 48×64 → 填洞、1px 描边、左上月光轮廓光、6 色限色 → 按固定顺序拼 384×64 八向表；`up_left` 原图把背包卷铺画到头顶，已在后处理中把 y=2..9 的头部棕色改回深灰短寸。
- 成品：`Assets/Art/wastland/characters/char_wastland_survivor_male_8dir.png`（384×64、8×48×64、6 色、PPU 32、Multiple 切片）及 8 张独立单帧 `char_wastland_survivor_male_<down|down_left|left|up_left|up|up_right|right|down_right>.png`（48×64、6 色、Bottom Center Pivot）。
- 八向顺序：`0 down → 1 down_left → 2 left → 3 up_left → 4 up → 5 up_right → 6 right → 7 down_right`；月光统一左上，不随方向翻转、不烘焙方向性投影。
- 预览：`docs/art/wastland/refs/char_wastland_survivor_male_8dir_preview_3x.png`；5 张新 raw 总览 `refs/survivor_8dir_new_raw_contact.png`。
- 预检：全部 11 个 PNG 通过 `check_asset.py`；`.meta` 已按 PPU 32 / Point / Multiple 48×64 配置（八向表 8 个子 Sprite）。
