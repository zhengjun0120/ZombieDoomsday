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
| FNT-02 | `Assets/Fonts/fusion-pixel-12px-proportional-zh_hans.ttf` | 简体中文比例字体 | 游戏 UI | TakWolf 与贡献者 | [Fusion Pixel Font 2026.11.10](https://github.com/TakWolf/fusion-pixel-font/releases/tag/2026.11.10) | SIL OFL 1.1 | 2026-12-30 | 已登记，使用原版 TTF。[许可原文](licenses/FNT-02-OFL.txt) 和[上游许可](../Assets/StreamingAssets/Licenses/FusionPixel/)随游戏分发 |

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
| ART-05 | `Assets/Art/P0/Characters/` 下 `chr_player_legs.png`、`chr_player_torso.png`、`zmb_normal_walk.png`、`zmb_normal_attack.png`、`zmb_mutant_walk.png`、`zmb_mutant_attack.png`，以及 `Assets/Art/P0/Weapons/` 下 `wpn_pistol.png`、`wpn_rifle.png`、`wpn_shotgun.png` | 八方向玩家分层、普通/变异僵尸行走与攻击、三把武器覆盖层 | Combat 场景角色表现 | 张宇恒 | 2026-12-25 | 自制；5 个唯一方向+水平镜像，详见 `Assets/Art/P0/README.md` 的八方向角色改版章节 |
| ART-06 | `Assets/Art/Menu/ui_menu_bg.png`、`ui_logo_zombiedoomsday.png` 与 `docs/art/main_menu_preview.png` | 640×360 末日街景、256×80 原创中文标题及 Unity 预览图 | 主菜单 | Codex 使用 `Tools/PixelArt/dusk.py`、`title.py` 逐像素绘制 | 2026-12-29 | 参考旧版 OpenAI 生成图的构图与配色，从空白画布绘制，字形由代码定义 |
| ART-07 | `Assets/Art/Menu/ui_button_normal.png`、`ui_button_selected.png` | 像素按钮九宫格切片 | 主菜单、暂停与死亡菜单 | Codex 使用 Unity 按像素绘制 | 2026-12-29 | 项目自制，文字使用 FNT-02 |
| ART-08 | `Assets/Art/Hud/ui_survivor.png`、`ui_weapons.png` | 48×48 角色头像、两格 64×32 武器图标 | 战斗 HUD | Codex 使用 `Tools/PixelArt/gear.py` 逐像素绘制 | 2026-12-29 | 旧版 OpenAI 生成图只作概念参考，成品使用自绘轮廓与固定调色板 |
| ART-09 | `Assets/Art/Hud/` 其余 10 张 PNG 与 `docs/art/combat_hud_preview.png` | 像素面板、按键、状态图标及预览图 | 战斗 HUD | Codex 使用 Unity 按像素绘制并在 PlayMode 截图 | 2026-12-29 | 项目自制，准星、饮料与增益图标复用现有 P0 资源 |
| ART-10 | `Assets/Art/Results/` 下 5 张 PNG 与 `docs/art/death_results_preview.png` | 暮色墓园、中文标题、回合、击杀、得分图标及预览图 | 死亡结算 | Codex 使用 `Tools/PixelArt/results.py` 逐像素绘制并在 Unity PlayMode 截图 | 2026-12-30 | 项目自制，复用主菜单按钮、余烬和 HUD 面板 |
| ART-11 | `Assets/Art/P0/` 下本次重绘的 21 张 PNG、`Assets/Art/Combat/` 下 13 张 PNG、角色与曳光弹预览 | 角色、武器、设施、地块和视觉特效 | 战斗 | Codex 使用[原生像素绘图脚本](../Tools/PixelArt/README.md)逐像素绘制并在 PlayMode 截图 | 2026-12-30 | 项目自制，沿用 ART-03 至 ART-05 的切片布局 |
| ART-12 | `Assets/Art/wastland/props/prop_wastland_wreck_car.png` | Wastland 夜间城市废弃轿车（v1.0 正俯视旧版） | Wastland 主题场景（WT-P02） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；**已作废，规范升至 v1.1 斜 3/4 八向，保留作参考，待重制为 `prop_wastland_wreck_car_8dir.png`** |
| ART-13 | `Assets/Art/wastland/props/prop_wastland_wreck_car_up_left.png` | Wastland 废弃轿车左上 3/4（索引 3，高像素密度单体） | Wastland 主题场景（WT-P02a） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；96×64、9 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-14 | `Assets/Art/wastland/props/prop_wastland_manhole.png` | Wastland 锈蚀铸铁井盖（斜 3/4 俯视） | Wastland 主题场景（WT-P11） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-15 | `Assets/Art/wastland/props/prop_wastland_streetlamp.png` | Wastland 破损路灯（琥珀灯头，斜 3/4 俯视） | Wastland 主题场景（WT-P01） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-16 | `Assets/Art/wastland/decals/decal_wastland_lightpool_warm.png` | Wastland 暖色路灯/窗光光池贴花 | Wastland 主题场景（WT-D01） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；96×96、3 色 + 透明、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-17 | `Assets/Art/wastland/props/prop_wastland_barricade.png` | Wastland 路障/封锁栏（褪色警示条，斜 3/4 俯视） | Wastland 主题场景（WT-P03） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.2 验收 |
| ART-18 | `Assets/Art/wastland/tiles/tile_wastland.png` | Wastland 4×4 瓦片集（路面、斑马线、人行道、路缘、积水、井盖、瓦砾、杂草、墙顶/墙面/转角/侧面、门槛、尘土） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、11 色、每格 ≤6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-19 | `Assets/Art/wastland/props/prop_wastland_vending.png` | Wastland 红色封板售货机（微亮青色屏幕，斜 3/4 俯视） | Wastland 主题场景（WT-P06） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、8 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-20 | `Assets/Art/wastland/tiles/tile_wastland_asphalt.png` | Wastland 专用柏油马路瓦片集（4×4，16 格低对比夜景沥青） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-21 | `Assets/Art/wastland/tiles/tile_wastland_sidewalk.png` | Wastland 专用人行道瓦片集（4×4，16 格混凝土板） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-22 | `Assets/Art/wastland/tiles/tile_wastland_curb.png` | Wastland 人行道↔马路路缘交接瓦片集（4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（AI 辅助 + 人工裁切修像素） | 2026-12-25 | 自制；AI 辅助生成 + 人工裁切修像素，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.3 验收 |
| ART-23 | `Assets/Art/wastland/tiles/tile_wastland_curb_reverse.png` | Wastland 反向路缘瓦片集（上马路 / 下人行道，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（由已验收素材合成） | 2026-12-25 | 自制；无新 AI 生图，按左上月光重绘，无外部受版权素材；128×128、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-24 | `Assets/Art/wastland/tiles/tile_wastland_curb_corner.png` | Wastland L 型路缘转角瓦片集（NW/NE/SW/SE 各 4 变体，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（由已验收素材合成） | 2026-12-25 | 自制；无新 AI 生图，按斜俯视遮挡关系合成，无外部受版权素材；128×128、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-25 | `Assets/Art/wastland/props/prop_wastland_traffic_light.png` | Wastland 废弃红绿灯（仅上方红灯仍亮，斜 3/4 俯视） | Wastland 主题场景（WT-P07） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按 `Assets/Art/wastland/wastland_ai_pixel_spec.md` v1.4 验收 |
| ART-26 | `Assets/Art/wastland/props/prop_wastland_trashcan.png` | Wastland 锈蚀垃圾桶（溢出垃圾袋，斜 3/4 俯视） | Wastland 主题场景（WT-P04） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×32、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-27 | `Assets/Art/wastland/props/prop_wastland_hydrant.png` | Wastland 褪色红色消防栓（斜 3/4 俯视） | Wastland 主题场景（WT-P05） | WorkBuddy（AI 辅助 + 人工像素重绘） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素重绘/修正，无外部受版权素材；32×32、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-28 | `Assets/Art/wastland/decals/decal_wastland_ground.png` | Wastland 地面杂物贴花图集（裂纹、血迹、纸屑、混合杂物，4×4，16 格） | Wastland 主题地图贴花层 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；128×128（16×32×32）、9 色、每格 ≤6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-29 | `Assets/Art/wastland/props/prop_wastland_rubble_pile.png` | Wastland 瓦砾堆（坍塌混凝土块、弯钢筋、碎砖，斜 3/4 俯视） | Wastland 主题场景（WT-P09） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；64×64、7 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-30 | `Assets/Art/wastland/tiles/tile_wastland_wall.png` | Wastland 四向墙壁瓦片集（北/南/东/西各 4 变体，4×4，16 格） | Wastland 主题地图 Tilemap | WorkBuddy（AI 构图参考 + 程序化像素绘制） | 2026-12-25 | 自制；AI 构图参考 + 程序化像素绘制，无外部受版权素材；128×128（16×32×32）、6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-31 | `Assets/Art/wastland/decals/decal_wastland_blood.png` | Wastland 丰富血迹贴花图集（滴落、飞溅、血泊、拖痕、脚印、手印、混合，4×4，16 格） | Wastland 主题地图贴花层 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-25 | 自制；AI 辅助生成 + 人工像素修正，轻度卡通不血腥，无外部受版权素材；128×128（16×32×32）、5 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.4 验收 |
| ART-32 | `Assets/Art/wastland/tiles/tile_wastland_store_floor.png`、`tile_wastland_store_wall.png` | Wastland 便利店室内棋盘瓷砖地板与红条瓷砖墙（各 4×4，16 格） | 便利店室内 Tilemap | WorkBuddy（AI 配色参考 + 程序化像素绘制） | 2026-12-28 | 自制；无外部受版权素材；各 128×128、5/6 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.5 验收 |
| ART-33 | `Assets/Art/wastland/props/` 下 `prop_wastland_storefront.png`、`prop_wastland_shelf.png`、`prop_wastland_counter.png`、`prop_wastland_fridge.png`、`prop_wastland_ceiling_lamp.png` | Wastland 便利店室内道具 5 件（门面、倾倒货架、收银台、冷柜、荧光灯） | 便利店室内场景 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-28 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；96×64 / 64×64 / 64×32 / 32×64 / 32×32，PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.5 验收 |
| ART-34 | `Assets/Art/wastland/decals/decal_wastland_lightpool_cyan.png` | Wastland 青色霓虹/屏幕光池贴花 | 便利店室内与夜间设施 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-28 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；96×96、3 色 + 透明、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.5 验收 |
| ART-35 | `Assets/Art/wastland/tiles/tile_wastland_lobby_floor.png`、`tile_wastland_lobby_wall.png` | Wastland A 门厅冷灰大理石地砖与石墙＋木护墙板（各 4×4，16 格） | A 门厅室内 Tilemap | WorkBuddy（AI 配色参考 + 程序化像素绘制） | 2026-12-28 | 自制；无外部受版权素材；各 128×128、5/7 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.6 验收 |
| ART-36 | `Assets/Art/wastland/props/` 下 `prop_wastland_reception_desk.png`、`prop_wastland_bench.png`、`prop_wastland_plant.png`、`prop_wastland_signboard.png`、`prop_wastland_lobby_door.png` | Wastland A 门厅道具 5 件（接待台、长椅、枯萎盆栽、告示牌、破损玻璃入口大门） | A 门厅室内场景 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-28 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；64×32 / 32×32 / 32×64 / 96×64，PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.6 验收 |
| ART-37 | `Assets/Art/wastland/tiles/tile_wastland_storage_floor.png`、`tile_wastland_storage_wall.png` | Wastland B 储藏室水泥地板与水泥砖墙＋木立柱＋警示条（各 4×4，16 格） | B 储藏室室内 Tilemap | WorkBuddy（AI 配色参考 + 程序化像素绘制） | 2026-12-28 | 自制；无外部受版权素材；各 128×128、6/8 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v1.7 验收 |
| ART-38 | `Assets/Art/wastland/props/` 下 `prop_wastland_crate.png`、`prop_wastland_barrel.png`、`prop_wastland_pallet.png`、`prop_wastland_storage_shelf.png`、`prop_wastland_weapon_buy.png` | Wastland B 储藏室道具 5 件（板条箱、铁桶、木托盘、重型货架、步枪购买点） | B 储藏室室内场景 | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-28 | 自制；AI 辅助生成 + 人工像素修正，无外部受版权素材；32×32 / 64×32 / 64×64 / 32×64，PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.7 验收 |
| ART-39 | `Assets/Art/wastland/doors/` 下 `door_wastland_{down,up,left,right}_{closed,open,8frame}.png` | Wastland 上下左右四向通用门（各含关闭/开启两态与 8 帧动画） | 区域门禁 | WorkBuddy（AI 辅助 + 程序化动画合成） | 2026-12-28 | 自制；AI 辅助生成关闭态 + 程序化合成开合动画，无外部受版权素材；64×64 单帧 / 512×64 八帧表，7~8 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v1.9 验收 |
| ART-40 | `Assets/Art/wastland/tiles/tile_wastland_wall.png` 及 `tile_wastland_{store,lobby,storage,lab,armory}_wall_4dir.png` | Wastland 户外与室内五区域四向墙壁边缘瓦片集（共 6 套，各 4×4 16 格） | 户外与各室内区域 Tilemap | WorkBuddy（程序化像素绘制） | 2026-12-28 | 自制；无外部受版权素材；各 128×128、6~8 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v2.0 验收 |
| ART-41 | `Assets/Art/wastland/boards/` 下 `board_wastland_{down,up,left,right}_{s0..s5,6state}.png` | Wastland 上下左右四向封板木板渐进破坏序列（每向 6 级，共 28 个 PNG） | 出怪口与封窗/封门（FR-17） | WorkBuddy（程序化像素绘制） | 2026-12-28 | 自制；无新 AI 生图、无外部受版权素材；64×64 单帧 / 384×64 六帧表、5~8 色、PPU 32；见 `docs/art/wastland/prompts_log.md`；按规范 v2.1 验收 |
| ART-42 | `Assets/Art/wastland/characters/char_wastland_survivor_male_3view.png` 及 `char_wastland_survivor_male_{down,right,up}.png` | Wastland 男性幸存者 3 头身 Q 版硬汉三视图（正面/右侧/背面）及 3 张独立单帧 | 玩家角色造型设定（CH-01） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-29 | 自制；AI 辅助生成 + 抠底、限色、描边与月光轮廓光修正，无外部受版权素材；144×64（3×48×64）表 + 48×64 单帧、6 色、PPU 32；真人比例 `raw_01`、少年感 `raw_02` 作废，采用硬汉版 `raw_03`；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v2.2 验收 |
| ART-43 | `Assets/Art/wastland/characters/char_wastland_survivor_male_8dir.png` 及 `char_wastland_survivor_male_{down_left,left,up_left,up_right,down_right}.png` | Wastland 男性幸存者八向图（384×64 八向表 + 5 张新方向单帧） | 玩家角色八向移动（CH-01） | WorkBuddy（AI 辅助 + 人工像素修正） | 2026-12-29 | 自制；逐方向 AI 辅助生成 + 抠底、限色、清像素与月光轮廓光修正，无外部受版权素材；384×64（8×48×64）表 + 48×64 单帧、6 色、PPU 32；工具、提示词与原始图见 `docs/art/wastland/prompts_log.md`；按规范 v2.3 验收 |
## 3. 许可证文本存放

- `docs/licenses/` 用于存放外部素材的许可证原文（如 OFL 字体许可证、CC0 声明截图等）。
- 许可证文本不提交到 LFS 以外的特殊位置；如超过 1MB，按仓库 LFS 规则处理。
- 每次更新本台账时，同时在 PR 说明中列出新增素材编号和对应的许可结论。
