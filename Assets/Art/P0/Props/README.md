# 地图防御 Props 素材（第四批）

依据《第四批-地图防御开发手册》§2 制作，统一放在 `Assets/Art/P0/Props/`，供本批的 `CombatSceneBuilder` 按文件名引用；全部为本组自制素材，制作日期 2026-12-23。

预览图：`docs/art/map_defense_assets_v1_preview.png`（[打开预览](../../../../docs/art/map_defense_assets_v1_preview.png)）。

## 文件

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

## 导入设置

- Image Type：Sprite；PPU：16；Pivot：Center；Filter：Point；Compression：None；Mipmap：关闭；Wrap：Clamp；Alpha Is Transparency：开启。
- 单帧图：Sprite Mode = Single。
- 多帧图：Sprite Mode = Multiple，按下列名称切帧（`*_0` 开始，和 P0 其他动画表一致）：
  - `spawn_hatch_glow_0..1`
  - `vfx_board_repair_0..2`
  - `vfx_board_break_0..2`
- 瓦片集：Sprite Mode = Multiple，按 7×2 切为 14 片，名称为 `tile_lobby_0..13` / `tile_storage_0..13`；无空白切片。

## 瓦片索引（两套相同）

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

## 预览场景

- `Assets/Scenes/MapDefenseArtPreview.unity`：第四批美术的静态预览场景，未加入 Build Settings。
- 按手册 4.2 的两区布局用 `tile_lobby` / `tile_storage` 瓦片搭出 A/B 区域，放了门（开启态）、4 个出怪口（木板 6/3/0/0 块）、B 区武器购买点和 P0 角色比例参考。
- 地图下方有一条素材展示条：门关闭/开启、出怪口关闭/开启、完整/破损木板、购买点、`spawn_hatch_glow` 2 帧、修板/拆板 VFX 各 3 帧。
- 场景使用 `Assets/Art/P0/Props/PreviewTiles/` 下的 28 个 Tile 资产（每区 14 片）；这些 Tile 目前只服务预览，正式接入按 `CombatSceneBuilder` 的实现决定。

## 使用说明

- 门图 16×32 竖置在隔墙 1×2 门格；关闭态为深色金属双扇门 + 警示条 + 红锁，开启态上下收门，中间为不透明金属地面板与绿色指示灯。开启图中央（x=4..11，y=9..22）已画入不透明地面，不需要门格下方再铺地板。
- 出怪口为 32×32、2×2 格，中心对齐出口格；封闭态是金属盖板，开启态是黑洞。木板（16×16）由代码在出怪口上叠加 6 块，随板数显隐；木板遮挡物仍按手册由程序控制，不包含在图中。
- A→B 门关闭/开启、出怪口关闭/开启均为独立单帧文件，方便替换。
- `spawn_hatch_glow.png` 与 VFX 图都是横向帧表，从左到右播放；P1/P2 可选，不阻塞主流程。
- `prop_weapon_buy.png` 是第三批手册中的可选 P0 道具；第四批手册提到若仍缺失则继续用色块占位。本稿已补齐 32×32 版本，仍放在同一 Props 目录。它不属于第四批强制表，可按需采用。

## 来源与许可

- 全部为本组自制，制作人：张宇恒，制作日期：2026-12-23。
- 未使用外部图片、字体、音频或付费素材；调色板沿用 `docs/art/zombiedoomsday_palette_v0.2`。
- 素材台账登记见 `docs/assets-license.md` 的组内自制表。
