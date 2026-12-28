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
