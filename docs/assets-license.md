# 素材许可台账

本文件记录 ZombieDoomsday 使用的外部素材及其许可证，是 NFR-06 和项目开发计划 4.3 节的配套记录。

## 登记规则

- 只使用**自制、CC0、OFL 或其他可商用许可**的素材；禁止使用《使命召唤》的商标、角色、武器外观、音效或美术。
- 新增外部图片、字体、音频、模型、插件或工具自带资源前，先查许可并登记，再提交到仓库。
- 每个外部素材必须写清：来源链接、作者、许可证名称、获取日期、用途/使用位置、许可证文本存放位置。
- 许可证原文或截图放在 `docs/licenses/` 下，文件名与素材编号对应；纯自制素材在“来源/作者”写“组内自制”，并写制作人。
- 本台账中“状态”列用于区分已登记、待确认和已移除；D6 Beta 冻结前需要完成所有 Must 资源的许可核查。

## 1. 外部素材

目前暂无已确认并提交的外部图片、音频或模型素材。Unity 工程模板自带的 URP/TMP 等内容按 Unity 自身许可使用，不在此重复登记；若之后复制了模板中的第三方资源，再在此补充。

| 编号 | 素材/文件 | 类型 | 使用位置 | 作者/来源 | 来源链接 | 许可证 | 获取日期 | 状态/备注 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
|  |  |  |  |  |  |  |  |  |

### 待确认的外部素材

| 编号 | 候选素材 | 用途 | 候选来源 | 待确认项 | 负责人 | 状态 |
| --- | --- | --- | --- | --- | --- | --- |
| FNT-01 | 方舟像素字体（Ark Pixel Font）16px | 简体中文 UI/HUD 字体 | TakWolf / GitHub | 核对 SIL OFL 1.1 许可、简体中文覆盖率、TMP 生成效果；通过后记录许可文本到 `docs/licenses/` | 张宇恒 | 待确认 |

## 2. 组内自制素材登记

组内自制的 PNG、字体衍生资源、音频等也要留下记录，方便验收时确认素材来源。

| 编号 | 素材/文件 | 类型 | 使用位置 | 制作人 | 制作日期 | 状态/备注 |
| --- | --- | --- | --- | --- | --- | --- |
| ART-01 | `docs/art/zombiedoomsday_palette_v0.2.gpl`、`.hex`、`zombiedoomsday_palette_v0.2_preview.png` | 调色板与预览图 | 美术规范、Aseprite/GIMP 导入 | 张宇恒 | 2026-12-22 | 自制；颜色表由本组设计，预览图为内部参考 |
| ART-02 | `docs/art/zombiedoomsday_zombie_colors_v0.2_preview.png`、`docs/art/zombiedoomsday_hit_feedback_v0.2_preview.png` | 角色配色与受击反馈预览图 | 美术规范 | 张宇恒 | 2026-12-22 | 自制；角色像素为效果示意，不代表最终游戏素材 |
| ART-03 | `Assets/Art/P0/Props/` 下 12 个 PNG（门、出怪口、木板、区域瓦片、光效、VFX、武器购买点）、`PreviewTiles/` 28 个预览 Tile、`Assets/Scenes/MapDefenseArtPreview.unity` 预览场景及 `docs/art/map_defense_assets_v1_preview.png` | 地图防御素材、预览场景与总览预览图 | 第四批地图防御、购买点 | 张宇恒 | 2026-12-23 | 自制；按《第四批-地图防御开发手册》§2；P1/P2 为可选增强；含第三批遗留 `prop_weapon_buy.png` |
| ART-04 | `Assets/Art/P0/Props/` 下 22 个 PNG（5 台饮料机、强化机、神秘箱 3 个文件、3 个掉落物、3 个增益 HUD 图标、5 个饮料 HUD 图标、2 个 VFX）及 `docs/art/growth_assets_v1_preview.png` | 成长内容设施、掉落物、HUD 图标与光效 | 第五批成长内容 | 张宇恒 | 2026-12-23 | 自制；按《第五批-成长内容开发手册》§2；P1/P2 为可选增强 |
| ART-05 | `Assets/Art/wastland/props/prop_wastland_wreck_car.png` | Wastland 夜间城市废弃轿车（v1.0 正俯视旧版） | Wastland 主题场景（WT-P02） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；**已作废，规范升至 v1.1 斜 3/4 八向，保留作参考，待重制为 `prop_wastland_wreck_car_8dir.png`** |
| ART-06 | `Assets/Art/wastland/props/prop_wastland_wreck_car_up_left.png` | Wastland 废弃轿车左上 3/4（索引 3，高像素密度单体） | Wastland 主题场景（WT-P02a） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；96×64、9 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-07 | `Assets/Art/wastland/props/prop_wastland_manhole.png` | Wastland 锈蚀铸铁井盖（斜 3/4 俯视） | Wastland 主题场景（WT-P11） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-08 | `Assets/Art/wastland/props/prop_wastland_streetlamp.png` | Wastland 破损路灯（琥珀灯头，斜 3/4 俯视） | Wastland 主题场景（WT-P01） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-09 | `Assets/Art/wastland/decals/decal_wastland_lightpool_warm.png` | Wastland 暖色路灯/窗光光池贴花 | Wastland 主题场景（WT-D01） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；96×96、3 色 + 透明、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-10 | `Assets/Art/wastland/props/prop_wastland_barricade.png` | Wastland 路障/封锁栏（褪色警示条，斜 3/4 俯视） | Wastland 主题场景（WT-P03） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-11 | `Assets/Art/wastland/tiles/tile_wastland.png` | Wastland 4×4 瓦片集（路面、斑马线、人行道、路缘、积水、井盖、瓦砾、杂草、墙顶/墙面/转角/侧面、门槛、尘土） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、11 色、每格 ≤6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-12 | `Assets/Art/wastland/props/prop_wastland_vending.png` | Wastland 红色封板售货机（微亮青色屏幕，斜 3/4 俯视） | Wastland 主题场景（WT-P06） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、8 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-13 | `Assets/Art/wastland/tiles/tile_wastland_asphalt.png` | Wastland 专用柏油马路瓦片集（4×4，16 格低对比夜景沥青） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-14 | `Assets/Art/wastland/tiles/tile_wastland_sidewalk.png` | Wastland 专用人行道瓦片集（4×4，16 格混凝土板） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-15 | `Assets/Art/wastland/tiles/tile_wastland_curb.png` | Wastland 人行道↔马路路缘交接瓦片集（4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-16 | `Assets/Art/wastland/tiles/tile_wastland_curb_reverse.png` | Wastland 反向路缘瓦片集（上马路 / 下人行道，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（由已验收素材合成） | 2026-12-25 | 自制；无新 AI 生图，按左上月光重绘，无外部受版权素材；128×128、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-17 | `Assets/Art/wastland/tiles/tile_wastland_curb_corner.png` | Wastland L 型路缘转角瓦片集（NW/NE/SW/SE 各 4 变体，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（由已验收素材合成） | 2026-12-25 | 自制；无新 AI 生图，按斜俯视遮挡关系合成，无外部受版权素材；128×128、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-18 | `Assets/Art/wastland/props/prop_wastland_traffic_light.png` | Wastland 废弃红绿灯（仅上方红灯仍亮，斜 3/4 俯视） | Wastland 主题场景（WT-P07） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.4 验收 |
| ART-19 | `Assets/Art/wastland/props/prop_wastland_trashcan.png` | Wastland 锈蚀垃圾桶（溢出垃圾袋，斜 3/4 俯视） | Wastland 主题场景（WT-P04） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×32、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-20 | `Assets/Art/wastland/props/prop_wastland_hydrant.png` | Wastland 褪色红色消防栓（斜 3/4 俯视） | Wastland 主题场景（WT-P05） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×32、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-21 | `Assets/Art/wastland/decals/decal_wastland_ground.png` | Wastland 地面杂物贴花图集（裂纹、血迹、纸屑、混合杂物，4×4，16 格） | Wastland 主题地图贴花层 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；128×128（16×32×32）、9 色、每格 ≤6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-22 | `Assets/Art/wastland/props/prop_wastland_rubble_pile.png` | Wastland 瓦砾堆（坍塌混凝土块、弯钢筋、碎砖，斜 3/4 俯视） | Wastland 主题场景（WT-P09） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-23 | `Assets/Art/wastland/tiles/tile_wastland_wall.png` | Wastland 四向墙壁瓦片集（北/南/东/西各 4 变体，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（AI 构图参考 + 程序化像素绘制） | 2026-12-25 | 自制；AI 构图参考 + 程序化像素绘制，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-24 | `Assets/Art/wastland/decals/decal_wastland_blood.png` | Wastland 丰富血迹贴花图集（滴落、飞溅、血泊、拖痕、脚印、手印、混合，4×4，16 格） | Wastland 主题地图贴花层 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，轻度卡通不血腥，无外部受版权素材；128×128（16×32×32）、5 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |

## 3. 许可证文本存放

- `docs/licenses/` 用于存放外部素材的许可证原文（如 OFL 字体许可证、CC0 声明截图等）。
- 许可证文本不提交到 LFS 以外的特殊位置；如超过 1MB，按仓库 LFS 规则处理。
- 每次更新本台账时，同时在 PR 说明中列出新增素材编号和对应的许可结论。
