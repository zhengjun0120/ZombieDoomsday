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
