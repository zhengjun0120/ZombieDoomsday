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

## 3. 许可证文本存放

- `docs/licenses/` 用于存放外部素材的许可证原文（如 OFL 字体许可证、CC0 声明截图等）。
- 许可证文本不提交到 LFS 以外的特殊位置；如超过 1MB，按仓库 LFS 规则处理。
- 每次更新本台账时，同时在 PR 说明中列出新增素材编号和对应的许可结论。
