# P0 占位素材（最小原型）

本目录是实现「最小可运行原型」所需的第一批占位美术，不是最终美术。

依据：本轮 P0 素材清单（玩家 / 普通僵尸 / 子弹 / 地板与墙体 / HUD 占位 / 可选准星）。
不在本批：玩家与僵尸逻辑、HUD 图片、P1 素材（枪口火光、受击闪白、死亡血迹、换弹提示）。

## 2026-12-25 八方向角色改版（当前 Combat 场景使用）

为了修正“角色整体按方向旋转导致像爬行”的问题，Combat 场景的角色已切换为方向帧表；
旧的 `*_up` 文件继续保留，作为旧场景和 `CombatSceneBuilder` 的回退素材。

- **玩家分层**：`Characters/chr_player_legs.png`（腿部，跟随移动方向）+
  `Characters/chr_player_torso.png`（上身，跟随瞄准方向）；两层都为 24×32 单帧、
  5 个唯一方向（N、NE、E、SE、S，西半侧运行时水平镜像）、每方向 6 帧、PPU16、Center pivot。
- **武器覆盖层**：`Weapons/wpn_pistol.png`、`wpn_rifle.png`、`wpn_shotgun.png`，
  16×16、PPU16、底部中心 pivot；运行时由 `PlayerView` 独立旋转，不旋转躯干。
  握枪的双手也画在武器层内部，因此手枪、步枪、霰弹枪旋转时手始终和枪一起运动；
  躯干只画从肩部收向胸前的袖子，袖口不再单独画手。
- **僵尸**：`Characters/zmb_normal_walk.png`、`zmb_normal_attack.png`、
  `zmb_mutant_walk.png`、`zmb_mutant_attack.png`；5 个唯一方向，行走 6 帧、攻击 3 帧，
  24×32、PPU16、Center pivot；`ZombieView` 按 `zombie.normal` / `zombie.mutant` 选择。
- **朝向规则**：不再把 3/4 角色贴图整体旋转 360°；`CharacterVisualMath` 负责 8 方向映射，
  `PlayerView` 只旋转独立枪层，`ZombieView` 使用方向帧并对左半区做 `flipX`。
- **动画节奏**：玩家 `walkFrameSeconds = 0.10`，僵尸 `frameSeconds = 0.11`。
- 角色造型更新为战术幸存者（棕发、背包、夹克、耳机、枪套）和两种可区分的僵尸轮廓
  （普通僵尸灰蓝工装、变异僵尸紫色变异臂）。

## 规格

- 画布：单个角色帧 16×16，地块 16×16。
- PPU：16，1 个地块 = 1 个 Unity 单位。
- 朝向：全部**朝上（+Y）**绘制；运行时用 `transform.up` 指向鼠标/目标，不再做四方向帧。
- 轴心：全部 **Center**（0.5, 0.5），让角色围绕中心旋转。
- 未烘焙方向性阴影，旋转后不会出现“影子跟着转”的问题。
- 筛选：Point；压缩：None；Mipmap：关；Alpha Is Transparency：开；Wrap：Clamp。
- 动画表：横向排列，帧宽 16、帧高 16，从左到右播放。

## 文件

| 文件 | 帧数 | 尺寸 | 说明 |
| --- | --- | --- | --- |
| `Characters/chr_player_idle_up.png` | 1 | 16×16 | 玩家待机，P0 必做 |
| `Characters/chr_player_walk_up.png` | 4 | 64×16 | 玩家行走，可选 |
| `Characters/zmb_normal_walk_up.png` | 4 | 64×16 | 普通僵尸行走 |
| `Characters/zmb_normal_attack_up.png` | 2 | 32×16 | 普通僵尸攻击 |
| `Projectiles/prj_bullet.png` | 1 | 16×16 | 子弹亮点/短条；也可由程序画圆点替代 |
| `Environment/Tiles/tile_floor.png` | 1 | 16×16 | 地板地块贴图 |
| `Environment/Tiles/tile_wall.png` | 1 | 16×16 | 墙体地块贴图 |
| `Environment/Tiles/FloorTile.asset` | - | - | Unity Tile 资产，Collider Type = None |
| `Environment/Tiles/WallTile.asset` | - | - | Unity Tile 资产，Collider Type = Grid，供墙体碰撞使用 |
| `UI/ui_crosshair.png` | 1 | 16×16 | 可选准星；也可以继续用系统光标 |

## Unity 导入结果

已配置（由 Unity 自动生成的 `.meta` 固化）：

- Sprite Mode：单帧用 Single，动画表用 Multiple；动画表按 16×16 切帧。
- 切帧名：`<文件名>_0` 开始，例如 `chr_player_walk_up_0`。
- 所有 Sprite 的 Pivot 为 Center，PPU 为 16。
- 贴图采用 Point / Uncompressed / 无 Mipmap，适合像素风占位。
- `P0ArtPreview.unity` 是静态预览场景，用来验收房间、角色和素材大小；**未加入 Build Settings**。

## 使用约定

- 玩家/僵尸：把渲染对象的 `transform.up` 指向目标方向即可；角色碰撞体、移动速度与射击判定由程序另行配置。
- 玩家行走表是可选动画，可以直接只用 `chr_player_idle_up.png`，或按 4 帧播放 `chr_player_walk_up_0..3`。
- 普通僵尸：行走 `zmb_normal_walk_up_0..3`，攻击 `zmb_normal_attack_up_0..1`；死亡按 P0 约定用同图做程序化淡出/缩放。
- 子弹：`prj_bullet.png` 只有一帧；若程序直接画圆点也可以不使用该图。
- 地板/墙体：`FloorTile.asset` 和 `WallTile.asset` 可直接用于 Tilemap；墙体已经设置为 Grid 碰撞类型，程序在墙体 Tilemap 上加 `TilemapCollider2D` 即可作为房间边界视觉。
- 准星可选用；若使用系统光标，忽略 `ui_crosshair.png` 即可。
- HUD 按 P0 清单不生成图片素材：当前原型用 uGUI 内置字体文本 + 描边显示生命、弹药、回合数和当前武器（未额外做血条图片）。`ui_crosshair.png` 是可选素材。

## 玩家枪口说明

玩家俯视图的枪在右侧（为了旋转时仍能看清角色与枪）。旋转中心仍是 Sprite 的 Center；子弹发射点、枪口位置需要程序按实际画面再设置，不要把 Sprite 中心默认当成枪口。

## 配色（继承本组 v0.2 调色板）

- 玩家：夹克 `#6AD6D8`，背心/裤 `#3D6FB6`，皮肤 `#C98B62` / `#8C5A3C`，头发 `#4A3324`，枪 `#8892A6` / `#D8DEE9`。
- 普通僵尸：皮肤 `#4F8A3D` / `#84B94A`，工装 `#4C566A`，裤/靴 `#2E3440` / `#1B1F2A`，眼睛 `#F2B441`，伤口 `#B82332` / `#6B1824`。
- 通用：描边 `#0B0D12`，地板 `#4C566A`，墙体 `#2E3440` 等。
- 后续如果做受击闪白，建议用 Shader/材质实现，不新增美术颜色。

## 来源与许可

- 本目录的图片、Tile 资产和 `P0ArtPreview` 场景均为组内自制（张宇恒，2026-12-22），不含外部图片、字体、音频或付费资源。
- 外部素材许可台账与最终美术规范仍在独立的美术文档分支 `docs/art-assets`（PR #1）中；该 PR 合并后，可将本目录的自制素材编号补进 `docs/assets-license.md`。

## 后续替换

最终美术如按 `docs/第14组-美术资源清单与制作规范.md` 的四方向方案制作，可在不改变玩法逻辑的前提下替换本目录的角色/地块；当前 P0 目录保留为占位和回退素材。
