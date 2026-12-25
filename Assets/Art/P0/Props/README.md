# Props 素材（第四批地图防御 + 第五批成长内容）

本目录包含第四批（地图防御）与第五批（成长内容）的 Props 素材，统一放在 `Assets/Art/P0/Props/`，供 `CombatSceneBuilder` 按文件名引用；全部为本组自制素材，制作日期 2026-12-23。

- 第四批预览图：`docs/art/map_defense_assets_v1_preview.png`（[打开预览](../../../../docs/art/map_defense_assets_v1_preview.png)）。
- 第五批预览图：`docs/art/growth_assets_v1_preview.png`（[打开预览](../../../../docs/art/growth_assets_v1_preview.png)）。

## 第四批地图防御文件

| 优先级 | 编号 | 文件 | 尺寸 / 帧数 | 用途 |
| --- | --- | --- | --- | --- |
| P0 必须 | DOR-01 | `door_a_b_closed.png` | 16×32，1 帧 | A→B 门关闭 |
| P0 必须 | DOR-01 | `door_a_b_open.png` | 16×32，1 帧 | A→B 门开启 |
| P0 必须 | SPA-01 | `spawn_hatch_closed.png` | 32×32，1 帧 | 出怪口封闭 |
| P0 必须 | SPA-01 | `spawn_hatch_open.png` | 32×32，1 帧 | 出怪口开启 |
| P0 必须 | SPA-02 | `spawn_board_plank.png` | 16×16，1 帧 | 单块木板，代码叠加 6 块 |
| P1 建议 | SPA-03 | `spawn_board_damaged.png` | 16×16，1 帧 | 破损木板 |
| P1 建议 | SPA-04 | `spawn_hatch_glow.png` | 32×32，2 帧（横向） | 出怪口开启内部光效 |
| P1 建议 | ENV-01 | `tile_lobby.png` | 16×16 × 14，7×2 瓦片集 | A 门厅地板 / 墙体 / 门槛 / 装饰 |
| P1 建议 | ENV-02 | `tile_storage.png` | 16×16 × 14，7×2 瓦片集 | B 储藏室地板 / 墙体 / 门槛 / 装饰 |
| P2 可选 | VFX-05 | `vfx_board_repair.png` | 16×16，3 帧（横向） | 修板木屑 / 闪光 |
| P2 可选 | VFX-06 | `vfx_board_break.png` | 16×16，3 帧（横向） | 拆板木片 / 碎片 |
| 补充 | 第三批遗留 | `prop_weapon_buy.png` | 32×32，1 帧 | 武器购买点道具（当前 `CombatSceneBuilder` 已引用） |

## 第四批导入设置

- Image Type：Sprite；PPU：16；Pivot：Center；Filter：Point；Compression：None；Mipmap：关闭；Wrap：Clamp；Alpha Is Transparency：开启。
- 单帧图：Sprite Mode = Single。
- 多帧图：Sprite Mode = Multiple，按下列名称切帧（`*_0` 开始，和 P0 其他动画表一致）：
  - `spawn_hatch_glow_0..1`
  - `vfx_board_repair_0..2`
  - `vfx_board_break_0..2`
- 瓦片集：Sprite Mode = Multiple，按 7×2 切为 14 片，名称为 `tile_lobby_0..13` / `tile_storage_0..13`；无空白切片。

## 第四批瓦片索引（两套相同）

按行优先排列：

| 索引 | 内容 |
| --- | --- |
| 0-3 | 地板 4 款（基础 / 变化 / 裂纹 / 排水格栅） |
| 4 | 墙体左上角（左上高光） |
| 5 | 墙体上边 |
| 6 | 墙体右上角 |
| 7 | 墙体左边 |
| 8 | 墙体右边 |
| 9 | 墙体左下角 |
| 10 | 墙体下边 |
| 11 | 墙体右下角 |
| 12 | 门槛 |
| 13 | 装饰 / 污渍（A 暖光、B 油渍） |

说明：8 个墙体片按“4 条边 + 4 个角”绘制，适配本批两区一图中 1 格厚的墙体；没有单独的墙体中心填充片。A 区为冷灰金属 / 混凝土加暖光，B 区为木色 / 橙黄；B 区墙体已明显区别于 A 区。预览场景已用这些切片生成了 `PreviewTiles`；正式接入仍可继续用 P0 的 `FloorTile` / `WallTile`，或按切片接线后替换。

## 第四批预览场景

- `Assets/Scenes/MapDefenseArtPreview.unity`：第四批美术的静态预览场景，未加入 Build Settings。
- 按手册 4.2 的两区布局用 `tile_lobby` / `tile_storage` 瓦片搭出 A/B 区域，放了门（开启态）、4 个出怪口（木板 6/3/0/0 块）、B 区武器购买点和 P0 角色比例参考。
- 地图下方有一条素材展示条：门关闭/开启、出怪口关闭/开启、完整/破损木板、购买点、`spawn_hatch_glow` 2 帧、修板/拆板 VFX 各 3 帧。
- 场景使用 `Assets/Art/P0/Props/PreviewTiles/` 下的 28 个 Tile 资产（每区 14 片）；初始这些 Tile 只服务预览。2026-12-25 起 `Combat` 场景新增的木地板 D1/D2 两个分区直接复用 `StorageTile_0..2` 作为地面，这 3 个 Tile 已进入运行期地图；其余 25 个仍只服务预览。

## 第四批使用说明

- 门图 16×32 竖置在隔墙 1×2 门格；关闭态为深色金属双扇门 + 警示条 + 红锁，开启态上下收门，中间为不透明金属地面板与绿色指示灯。开启图中央（x=4..11，y=9..22）已画入不透明地面，不需要门格下方再铺地板。
- 出怪口为 32×32、2×2 格，中心对齐出口格；封闭态是金属盖板，开启态是黑洞。木板（16×16）由代码在出怪口上叠加 6 块，随板数显隐；木板遮挡物仍按手册由程序控制，不包含在图中。
- A→B 门关闭/开启、出怪口关闭/开启均为独立单帧文件，方便替换。
- `spawn_hatch_glow.png` 与 VFX 图都是横向帧表，从左到右播放；P1/P2 可选，不阻塞主流程。
- `prop_weapon_buy.png` 是第三批手册中的可选 P0 道具；第四批手册提到若仍缺失则继续用色块占位。本稿已补齐 32×32 版本，仍放在同一 Props 目录。它不属于第四批强制表，可按需采用。

## 第五批成长内容新增

依据《第五批-成长内容开发手册》§2 制作，文件与第四批同目录。该批代码目前尚未实施；素材先就位，供后续 `CombatSceneBuilder` 按文件名自动引用，缺省时仍会走运行时色块占位。

| 优先级 | 编号 | 文件 | 尺寸 / 帧数 | 用途 |
| --- | --- | --- | --- | --- |
| P0 必须 | FAC-03 | `fac_drink_health.png` | 16×32，1 帧 | 生命上限饮料机（红） |
| P0 必须 | FAC-04 | `fac_drink_quick.png` | 16×32，1 帧 | 射速饮料机（橙黄） |
| P0 必须 | 本批新增 | `fac_drink_reload.png` | 16×32，1 帧 | 换弹饮料机（青） |
| P0 必须 | 本批新增 | `fac_drink_move.png` | 16×32，1 帧 | 移速饮料机（绿） |
| P0 必须 | 本批新增 | `fac_drink_damage.png` | 16×32，1 帧 | 伤害饮料机（紫红） |
| P0 必须 | FAC-05 | `fac_upgrade_machine.png` | 32×32，1 帧 | 强化机（蓝色向上箭头 + 武器屏幕） |
| P0 必须 | FAC-06 | `fac_mystery_box_closed.png`、`fac_mystery_box_open.png` | 32×32，各 1 帧 | 神秘箱关闭 / 开启 |
| P0 必须 | FAC-06 | `fac_mystery_box_spin.png` | 32×32，4 帧（横向） | 开箱循环，`fac_mystery_box_spin_0..3` |
| P0 必须 | ITM-01 | `item_double_damage.png`、`item_infinite_ammo.png`、`item_ammo_refill.png` | 16×16，各 1 帧 | 三种击杀掉落物 |
| P1 增强 | ITM-02 | `ui_icon_buff_double_damage.png`、`ui_icon_buff_infinite_ammo.png`、`ui_icon_buff_ammo_refill.png` | 32×32，各 1 帧 | 限时增益 HUD 图标 |
| P1 增强 | ITM-03 | `ui_icon_drink_health.png`、`ui_icon_drink_quick.png`、`ui_icon_drink_reload.png`、`ui_icon_drink_move.png`、`ui_icon_drink_damage.png` | 32×32，各 1 帧 | 饮料 HUD 图标 |
| P2 可选 | VFX-04 | `vfx_pickup_glow.png` | 16×16，2 帧（横向） | 拾取闪光 |
| P2 可选 | VFX-08 | `vfx_mystery_beam.png` | 32×32，3 帧（横向） | 神秘箱光柱 |

- 导入设置沿用同目录的规则：Sprite、PPU 16、Pivot Center、Point、Uncompressed、无 Mipmap、Clamp、Alpha Is Transparency。除本表列出的 3 张多帧图外均为单帧 Sprite。
- 新增多帧图切片名：`fac_mystery_box_spin_0..3`、`vfx_pickup_glow_0..1`、`vfx_mystery_beam_0..2`。
- 五台饮料机共用机柜结构，通过顶部效果图标、罐身配色和底部灯条区分；图标对应关系为：生命上限=红底白十字、射速=橙黄底闪电、换弹=青底环形箭头、移速=绿底双箭头、伤害=紫底子弹。
- 神秘箱为暗紫 + 金色宝箱：关闭、开启各 1 帧；4 帧循环在开启状态上做星光/金色光效变化。
- 掉落物使用 16×16 圆角暗底徽章，增益图标使用同一符号的 32×32 版本；掉落物/增益符号分别为火焰（双倍伤害）、无限符号（无限子弹）、弹药箱+加号（补满子弹）。饮料 HUD 图标为 32×32 彩色罐体 + 暗色标签板 + 2× 效果符号。
- P1 两套 HUD 图标和 P2 光效均为可选增强，不阻塞主流程；如后续表现批次调整命名，只需同步 `CombatSceneBuilder` 的加载路径。

## 来源与许可

- 全部为本组自制，制作人：张宇恒，制作日期：2026-12-23。
- 未使用外部图片、字体、音频或付费素材；调色板沿用 `docs/art/zombiedoomsday_palette_v0.2`。
- 素材台账登记见 `docs/assets-license.md` 的组内自制表。
