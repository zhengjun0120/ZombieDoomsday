# Wastland AI 像素生图规范

| 项目 | 内容 |
| --- | --- |
| 规范名称 | Wastland AI 像素生图规范 |
| 适用目录 | `Assets/Art/wastland/` |
| 主题关键词 | **斜俯视（3/4 视角）· 八方向图 · 夜间 · 城市 · 末日 · 高像素密度** |
| 版本 | v2.3（v2.2 男性幸存者三视图 + 八向图；取代 v1.0 正俯视方案） |
| 日期 | 2026-12-25 |
| 适用工具 | Midjourney、Stable Diffusion（SDXL / Flux）、GPT-Image、即梦等文生图模型 + Aseprite 后处理 |
| 上游依据 | `docs/第14组-美术资源清单与制作规范.md`（v0.2）、`docs/第14组-软件需求说明书-v2.md`（FR-02-01 八方向移动）、`Assets/Art/P0/README.md`、`docs/art/zombiedoomsday_palette_v0.2.gpl` |

> **一句话原则**：AI 只负责出「构图与氛围草案」，进入 Unity 的每一张图都必须经过 **抠底 → 整数倍最近邻降采样 → 23 色限色 → 人工清像素** 四道工序，并由美术人工修过像素；**斜俯视下所有可朝向对象一律使用八方向图，不能用一张正俯视图靠引擎 360° 旋转代替**。模型原图不能直接进场景。

> 与主规范的关系：本规范是主规范 §1.1 四个室内区域之外新增的「废土夜间城市」主题扩展，继承其 23 色板、命名前缀、Sorting Layer 和许可台账规则，但**像素密度与朝向方案单独提高**，见下方冲突说明。
> **已识别冲突（需全组确认）**：
> 1. 主规范 §2.1 为 `16×16/格、PPU 16`，本规范 v1.2 为 `32×32/格、PPU 32`（1 格仍 = 1 Unity 单位，世界尺寸不变，像素密度翻倍）；
> 2. 主规范 §2.3 与 P0 采用「4 向 + 单图旋转 / Center Pivot / 正俯视」，本规范采用「八方向 + 斜俯视 + Bottom Center Pivot + Y 排序」。
> Wastland 主题内部以本规范为准；若要推广到全项目，须另行修订主规范并替换 P0 资产。

---

## 1. 速查卡（30 秒上手）

**主风格块 `{STYLE_CORE}`**（每条提示词都以它开头）：

```text
oblique 3/4 top-down pixel art game asset, camera pitched about 45 to 55 degrees from horizontal, orthogonal square grid, not isometric diamond, seen from above at an angle so the roof plus front and side faces are both visible, eight-direction sprite sheet ready, high pixel density, fine crisp 1-pixel details, chunky readable pixel clusters, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette
```

**通用负面块 `{NEGATIVE}`**：

```text
pure top-down 90-degree bird's-eye view, flat overhead view, isometric diamond grid, 45-degree rotated grid, rotated camera, side-scroller view, horizon line, sky, vanishing point, perspective distortion, photorealistic, 3D render, CGI, painterly, watercolor, vector art, flat illustration, smooth gradient, airbrush, anti-aliasing, blurry, bloom, high-resolution detail, noise, text, letters, numbers, watermark, signature, logo, brand name, UI frame, border, bright daylight, sunrise, pure black #000000, pure white #FFFFFF, oversaturated colors
```

**四个必须记住的数字 / 约定**：

| 项目 | 数值 |
| --- | --- |
| 基础格 | `32×32 px = 1 Unity 单位`，**PPU = 32**（v1.1 为 16×16 / PPU 16）；所有成品尺寸为 16 的倍数，实际以 32 的倍数为准 |
| 色板 | 锁定 v0.2 的 **23 色**，成品不得出现表外颜色 |
| 单素材限色 | 32×32 ≤ **6 色**、64×64 ≤ **8 色**、96×64 – 128×128 ≤ **12 色**（含描边）；同一八向表共用一套色 |
| 方向 | 固定 **8 向**：`down → down_left → left → up_left → up → up_right → right → down_right` |

---

## 2. 主题拆解：关键词怎么落到画面

### 2.1 斜俯视（3/4 视角）+ 八方向图 —— 本版核心

| 项目 | 规范 | 禁止 |
| --- | --- | --- |
| 镜头 | 正交方格地面 + 斜俯视，俯角约 **45°–55°**（从水平面量起）；物体顶面可见，同时能看到明显的正面/侧面与高度 | 90° 正俯视（只见顶面、靠旋转出方向）；旋转 45° 的等距菱形网格（isometric diamond）；横版侧视；地平线/天空/消失点 |
| 网格 | 地面仍是横平竖直的 32×32 正交方格，与现有 Tilemap 按 1 格 = 1 Unity 单位对齐；墙体画「墙顶 + 墙面」两段 | 菱形地砖、斜向街道、透视收缩的正方形 |
| 体积 | 建筑：平屋顶 + 正面立面（约 2/3 高度）+ 侧面；车辆：车顶 + 引擎盖/后备箱 + 车头/车尾 + 侧门与车轮；道具：顶面 + 正面 + 侧面 | 压扁成纯顶面贴片、没有立面、看不出朝向 |
| 八向对象 | 玩家、僵尸、车辆、可旋转机械等**所有可朝向对象**按 8 个方向出图，见下表 | 一张俯视图 360° 旋转；只做 4 向再补斜向；各方向身高/基线/体积不一致 |
| 静态对象 | 瓦片、墙体、路灯、垃圾桶、售货机、公交亭、建筑不旋转，按统一斜俯视角绘制 | 同一物件在场景里出现两种视角 |
| 光照 | 月光统一来自左上（NW）：顶面最亮，正面中灰，右侧面暗 1–2 级；窗光/路灯可同时照亮地面与相邻立面 | 每方向重画一套光源方向；镜像后高光跟着翻到右下 |

**八向顺序与画面内容（固定索引 0–7，全项目不得换序）**

| 索引 | 后缀 | 中文 | 画面内容（以车辆/角色为例） |
| --- | --- | --- | --- |
| 0 | `down` | 正下（面向玩家） | 正面 + 少量顶面；角色正脸、车辆前脸/引擎盖/车顶 |
| 1 | `down_left` | 左下 3/4 | 正面 + 屏幕右侧面 + 顶面；车头朝左下，右侧车身可见 |
| 2 | `left` | 正左 | 朝左的侧面 + 顶面；车辆侧面轮廓 |
| 3 | `up_left` | 左上 3/4 | 背面 + 屏幕左侧面（靠近镜头的左下侧车身）+ 顶面；车尾与后窗朝下偏右、车头朝左上 |
| 4 | `up` | 正上（背对玩家） | 背面 + 顶面；角色背影、车辆后备箱/后窗/车顶 |
| 5 | `up_right` | 右上 3/4 | 背面 + 屏幕右侧面（靠近镜头的右下侧车身）+ 顶面 |
| 6 | `right` | 正右 | 朝右的侧面 + 顶面 |
| 7 | `down_right` | 右下 3/4 | 正面 + 屏幕左侧面 + 顶面 |

- **八向表排布**：横向 8 列 = 方向 0–7（固定顺序），纵向 = 动画帧（静态对象 1 行，动画对象 N 行）；切片后按 `<资源名>_<方向>_<帧>` 使用。
- **镜像规则**：`left` / `up_left` / `down_left` 可以先由 `right` / `up_right` / `down_right` 水平镜像得到构图底稿，但**必须把轮廓光与受光边改回统一左上月光方向**，禁止整图直接镜像后使用。
- **武器覆盖层**：八向图下不做一张武器图 360° 旋转了事；至少按「朝上 / 朝下 / 朝左 / 朝右」处理手位与前后遮挡（朝下时武器在身前，朝上时被身体挡住），斜向取最近方向，可在代码中加 y 偏移与分前后层。

| 关键词 | 必须做到 | 禁止出现 |
| --- | --- | --- |
| **夜间** | 低照度夜景：冷色底 + 暖色光池 + 少量霓虹/警示点；每个光源都有载体（灯头、窗、霓虹管、车灯、屏幕）；暗部占画面 55% 以上 | 白天日光、均匀亮场、整图压成纯黑、没有来源的大面积辉光、半透明羽化光晕 |
| **城市** | 可识别的城市构件：柏油路、斑马线、路缘、人行道、路灯、红绿灯、废弃车辆、店面立面、卷帘门、破窗、楼房、空白招牌框、市政设施；街道横平竖直对齐正交网格 | 真实品牌与商标、可读文字与真实车牌、照片素材、杂乱无结构的元素堆砌 |
| **末日** | 三层衰败线索：结构破损（破窗/裂缝/坍塌）+ 自然侵蚀（锈/杂草/积水）+ 人类撤离痕迹（路障/木板/垃圾/涂鸦色块）；保留少量「还亮着的人工光」制造反差；轻度卡通暴力 | 写实血腥、断肢残骸、恐怖猎奇、现实灾难或疫情指涉、真实宗教/政治符号 |

**合成自检**：把成品缩成纯黑白剪影，仍能看出「这是斜上方俯视的、带立面高度的夜间废墟城市一角」；八向表并排看，是同一个对象的 8 个朝向，而不是 8 张不同的车/人。

---

## 3. 色板规范（锁定 23 色）

### 3.1 原则

- 只使用主规范 v0.2 的 23 色（`docs/art/zombiedoomsday_palette_v0.2.gpl` / `.hex`），**不新增颜色**；提高像素密度只增加像素数与细节层次，不扩充色板。
- 确需新增色时，走主规范变更流程：同步更新主规范 §2.2 与 `docs/art/` 调色板文件，再回写本规范；不得只在本目录私自加色。
- 禁止纯黑 `#000000`、纯白 `#FFFFFF` 以及 23 色之外的任何中间色、半透明过渡色。

### 3.2 23 色在 Wastland 夜景中的分工

| 色值 | 主规范名称 | Wastland 夜景用途 | 常用度 |
| --- | --- | --- | --- |
| `#0B0D12` | 描边/最深色 | 所有外轮廓、门洞/窗洞、最深阴影 | 必用 |
| `#1B1F2A` | 阴影/深底 | 未受光地面、屋顶暗面、暗区底色 | 必用 |
| `#2E3440` | 深灰 | 墙体侧面、建筑背光立面、暗部柏油、车辆暗面 | 必用 |
| `#4C566A` | 中灰 | 柏油路主色、建筑正面、车身主色 | 必用 |
| `#6D7378` | 混凝土/尘土 | 受月光的混凝土、路缘、人行道、瓦砾亮面 | 常用 |
| `#8892A6` | 浅灰 | 顶面月光高光、金属高光、月光轮廓光、窗框/护栏 | 常用 |
| `#D8DEE9` | 骨白/正文 | 月照顶面最亮面、薄雾、灯罩高光 | 少用 |
| `#F2F4F7` | 高光/白 | 灯芯、积水强反光、枪口/特效（单像素级） | 点缀 |
| `#3D6FB6` | 实验蓝 | 夜空反光、深色玻璃、蓝色招牌底 | 少用 |
| `#6AD6D8` | 科技青 | 青色霓虹、月光轮廓光、电子屏、积水青色反光 | 点缀 |
| `#7A4FB3` | 警示紫 | 紫色霓虹、远处招牌、污染雾气过渡 | 点缀 |
| `#F2B441` | 分数金 | 钠灯/路灯暖光、亮窗、光池主色、可交互高亮 | 必用（暖光） |
| `#B98A55` | 浅木 | 暖光外圈过渡、受光立面、纸箱 | 常用 |
| `#8A5A35` | 木色 | 锈迹主色、封窗木板、路障木料 | 常用 |
| `#4A3324` | 深木 | 锈斑阴影、木料暗面、泥土 | 常用 |
| `#E8473F` | 警示红 | 红色霓虹、尾灯、封锁标志、危险提示 | 点缀 |
| `#B82332` | 血色 | 血迹贴花亮部、红灯暗面 | 限定（贴花） |
| `#6B1824` | 暗血 | 血迹阴影、暗红砖墙、暗处招牌 | 少用 |
| `#84B94A` | 毒绿高光 | 毒绿发光、苔藓/杂草亮部、出怪口提示 | 点缀 |
| `#4F8A3D` | 废土/僵尸绿 | 植物/苔藓主色、毒液暗部 | 少用 |
| `#33552B` | 重装深绿 | 深植物暗部、阴影中的苔藓 | 限定 |
| `#C98B62` | 肤色亮 | 仅角色/幸存者皮肤 | 限定（角色） |
| `#8C5A3C` | 肤色暗 | 仅角色皮肤阴影 | 限定（角色） |

### 3.3 环境工作集（16 色）与画面占比

夜景环境资产只从下面 16 色里取色；另外 7 色（`#D8DEE9` 薄雾高光、`#B82332`/`#6B1824` 血迹、`#4F8A3D`/`#33552B` 植被、`#C98B62`/`#8C5A3C` 角色皮肤）按用途限定使用。

| 功能组 | 色值 | 画面占比 | 用法 |
| --- | --- | --- | --- |
| 暗部基底 | `#0B0D12` `#1B1F2A` `#2E3440` | 55%–65% | 描边、暗区、背光立面、阴影面 |
| 冷调中间调 | `#4C566A` `#6D7378` `#8892A6` | 25%–35% | 路面、正面立面、月光顶面与金属 |
| 暖光/受光面 | `#F2B441` `#B98A55` `#8A5A35` `#4A3324` | 8%–12% | 路灯、窗光、光池及受光材质 |
| 发光点缀 | `#E8473F` `#6AD6D8` `#7A4FB3` `#84B94A` `#F2F4F7` `#3D6FB6` | ≤5% | 霓虹、警示、屏幕、反光；高饱和只允许出现在这里 |

### 3.4 斜俯视下的明度分层与光照规则

1. **三面明度阶梯**：同一物体的 **顶面（月光）> 正面/受光侧面 > 背光侧面/底部**，相邻面至少差 1 级明度；顶面用 `#8892A6`/`#6D7378`，正面 `#4C566A`，背光侧面 `#2E3440`，开口与缝隙 `#0B0D12`。这是斜俯视能读出立体感的关键。
2. **夜景 ≠ 白天调暗**：先定暗部（`#0B0D12`–`#2E3440`），再放光池，最后点霓虹；亮色合计不超过画面 15%。
3. **光必须有载体**：灯头、窗、霓虹管、车灯、火堆、应急灯、屏幕；不允许「地面凭空发亮」。
4. **光池画法**：落在正交方格地面上，用 2–4 级色阶画成同心阶梯块或 2×2 有序抖动（外圈 `#B98A55` → 核心 `#F2B441`），直径 5–9 格；边界禁止羽化、半透明、模糊。光池建议做成独立贴花，不烘进地面瓦片。
5. **月光统一来自左上（NW）**：给顶面、左侧与正面左上缘画 1px 冷色受光边（`#8892A6` / `#6AD6D8`）。八向镜像时须把这条高光改回左上，不跟着翻。
6. **功能光色不要混用**：红 = 封锁/危险，青 = 科技/设施/门禁，绿 = 出怪/毒，金 = 可购买/分数。
7. **不压黑可玩区域**：主可玩地面明度保持在 `#2E3440`–`#4C566A`，只有角落和不可达区域压到 `#1B1F2A`；角色必须在任何地面上都能看清。
8. 玻璃、积水、金属只用 1–2px 断续高光，不做渐变；窗户可同时画「亮窗内光 + 窗台 1px 暖反光」。

---

## 4. 尺寸、八向表、朝向与像素规范

### 4.1 尺寸与资产规格（v1.2 高像素密度）

| 类别 | 成品尺寸 | 建议生成尺寸（raw） | 最近邻降采样 | 命名示例 | 说明 |
| --- | --- | --- | --- | --- | --- |
| 地面/墙体瓦片 | **32×32 / 格** | 2048×2048（连续街景或 4×4 分格图） | 裁切/块主色降采样 → 128×128（4×4，16 格） | `tile_wastland.png` | 墙体 tile 画「墙顶 + 墙面」两段；每格 ≤6 色；Multiple 按 32×32 切片 |
| 小道具 | **32×32 / 帧** | 1024×1024 | ÷32 | `prop_wastland_trashcan.png` | 顶面 + 正面 + 侧面 |
| 高道具 | **32×64 / 帧** | 512×1024 或 1024×2048 | ÷16 | `prop_wastland_streetlamp.png` | 路灯、红绿灯、售货机、电话亭 |
| 中型道具/建筑构件 | **64×64 / 帧** | 1024×1024 或 2048×2048 | ÷16 或 ÷32 | `prop_wastland_rubble_pile.png` | 瓦砾堆、掩体 |
| 宽道具 | **64×32 / 96×64 / 128×64** | 1024×512 等 | 整数倍 | `prop_wastland_bus_stop.png` | 公交站、围栏 |
| 建筑 | **128×128 / 128×96** | 2048×2048 | ÷16 | `prop_wastland_building_block.png` | 屋顶 + 正面立面 + 侧面 |
| **单方向废弃车辆（推荐先做）** | **96×64 / 方向** | 2048×2048（2K，1:1） | 按块主色降采样到 94×60 居中 | `prop_wastland_wreck_car_up_left.png` | 斜 3/4 车体横向更宽，96×64 比 64×64 多约 50% 有效像素 |
| **八向静态车辆表** | **768×64（8×96×64）** | 逐方向 2048×2048 ×8 张 | 同上 | `prop_wastland_wreck_car_8dir.png` | 横向 8 列 = 8 方向，Multiple 切片 |
| **八向角色/僵尸（每动作）** | **256×32×N（8×32×32×N 帧）**；高精度角色采用 **384×64（8×48×64）** | 逐方向 1024×1024 或 2048×2048 ×8 张 | ÷32 / 分方向抠底降采样 | `char_wastland_survivor_male_8dir.png` | 横向 8 方向，纵向 N 帧；高精度档与角色设定三视图 48×64 一致，脚底基线 y=63 |
| **角色设定三视图（高精度）** | **144×64（3×48×64）** | 2048×2048（正面/侧面/背面横排） | 分三等分抠底 → 块主色降采样到 23×62 居中于 48×64 | `char_wastland_survivor_male_3view.png` | 48×64/视图，Multiple 按 48×64 切片；脚底基线统一 y=63、6 色、Bottom Center Pivot；同时导出 3 张独立单帧 `_down`/`_right`/`_up`。八向游戏帧仍按 32×32/帧，如需与设定稿一致须另行升档 |
| 光池/地面贴花 | **32×32、64×32、96×96、128×128** | 1024×1024 | ÷32 / ÷16 / ÷8 | `decal_wastland_lightpool_warm.png` | 平贴地面，不受斜视角拉伸 |
| 图标（HUD/地图，可选） | 32×32 / 64×64 | 1024×1024 | ÷32 / ÷16 | `ui_wastland_icon_lamp.png` | 与场景像素密度一致 |
| 概念氛围图 | 不限制（展示用） | 2048×1152（16:9） | ÷4 展示 | `docs/art/wastland/refs/` | 只用于定调，不裁进游戏 |

- 所有成品尺寸必须是 16 的倍数；推荐 32 的倍数。不得出现 20×20、36×36 这类尺寸，也不靠整图非整数缩放假装像素风。
- **为什么提高精度**：v1.1 的 32×32 车辆在车灯、碎玻璃、锈斑、敞开的车门上只有 2–3px 空间，细节糊成色块；v1.2 将每格像素数翻倍，并针对斜 3/4 车体横向更宽的特点把单方向车辆定为 **96×64**（比 64×64 多约 50% 有效像素，比 v1.1 的 32×32 多约 6 倍），可用 1px 描边与 10 色做出清晰的立体面、裂纹、尾灯与破损层次。提高的是像素密度而非世界尺寸（PPU 同步提高，1 格仍 = 1 Unity 单位）。

### 4.2 朝向、Pivot 与排序

| 项目 | 约定 |
| --- | --- |
| 地面朝向 | 屏幕上方 = 北；街道、建筑、墙体横平竖直对齐正交方格 |
| 八向索引 | 固定 `0:down, 1:down_left, 2:left, 3:up_left, 4:up, 5:up_right, 6:right, 7:down_right`，见 §2.1 |
| 单方向文件 | 未凑齐八向时按方向后缀单独出图，如 `prop_wastland_wreck_car_up_left.png`；凑齐后拼为 `_8dir` 表 |
| 八向 Pivot | **Bottom Center（脚底 / 车轮触地点中心）**；八向之间脚底基线必须落在同一行像素，保证站在格子上不漂移 |
| 静态道具/建筑 Pivot | Bottom Center（落地底边中心）；瓦片、贴花、光池 Pivot = Center |
| 武器覆盖层 | 按 8 向贴合手位；朝上/朝下分别置于身体后/前层，不得只靠旋转 |
| 排序 | 沿用主规范 Sorting Layer（地面 -10、贴花 -5、道具 0、门/出怪/拾取 5、角色 10、武器 15、特效 20、提示 25）；**同一 Layer 内按脚底 Y 坐标动态排序**（Y 越大越靠前），保证斜俯视遮挡正确 |
| 方向性阴影 | 静态环境允许烘焙左上月光投影；八向角色与车辆不烘焙方向性阴影，只保留 1px 轮廓光，随方向图自带 |

### 4.3 像素级红线

- 禁止抗锯齿、羽化、半透明灰边；Alpha 只有 0 和 255。
- 1px 深色外描边 `#0B0D12`；顶面/正面/侧面的分界用 1px 色阶跳变或暗线交代，不描满结构线。
- 线条横平竖直或 1px 阶梯；不出现 2px 粗细不一的「毛线」。
- 删除孤立单像素噪点；每个像素都要为剪影、受光或材质服务。
- 高像素密度下要**用得出细节**：96×64 车辆应能分辨车窗裂纹、车灯、车门缝、锈斑与轮胎，而不是把低分辨率色块简单放大（禁止最近邻放大低清图充数）。
- 32×32 先过剪影测试（纯黑轮廓仍可辨）再上色；细节删到 6 色能读为止；不要往 32×32 里塞招牌、文字、复杂机械结构。
- **八向一致性**：8 个方向必须来自同一对象——车长/车宽、轮胎位置、车顶警示条、破损与锈斑位置相对一致；角色身高、头身比、脚底基线、服装配色一致；不得各方向各画一辆不同的车。
- 不把多张模型图拼成一张成品；拼接处像素密度和描边必然不一致（八向表拼合后须统一描边与色板）。

### 4.4 夜景可读性层级

| 层级 | 内容 | 明度/对比要求 |
| --- | --- | --- |
| 地面 | 柏油、人行道、贴花 | 对比最低；主色 `#4C566A`/`#6D7378`，贴花与地面色差 ≤1 级 |
| 墙体/不可通行 | 墙顶、墙面、围栏、建筑立面 | 墙顶受月光、墙面暗 1–2 级，与地面至少 2 级明度差或 1px 描边 |
| 掩体/道具 | 车辆、路障、售货机 | 顶面 + 正面 + 侧面三面明度分层，外轮廓可辨 |
| 可交互/设施 | 门、出怪口、购买点、机关 | 发光或高饱和点缀（≤5% 画面），并预留 1 格空位给 TMP 文字/图标 |
| 角色/僵尸 | 玩家、僵尸（八向） | 全画面最高对比：亮色主体 + 深底描边 + 1px 轮廓光，夜景下同样可辨 |
| 弹道/特效/准星 | 子弹、枪口焰、受击、掉落闪光 | `#F2F4F7` / `#F2B441` 高亮，不参与夜景压暗 |

### 4.5 夜景摆场规则

- 一整屏（约 20×12 格）放 3–5 个光池，光池之间保留暗区，形成「亮—暗—亮」节奏；不铺满全屏均匀亮。
- 暖光（钠灯）为主，青/紫霓虹为点缀；同一小片区域最多 2 种发光色，避免色相打架。
- 大面积高饱和只用于光源本体与极小反光，地面和墙体保持低饱和。
- 招牌、路牌只做抽象色块或空框；需要文字的位置留空，回 Unity 用 TextMeshPro 或独立图标叠上去，不把文字烘焙进 PNG。

---

## 5. AI 生图工作流（六步）

### Step 0 准备与记录

1. 固定工具与模型版本（同一批资产不要中途换 checkpoint / 模型版本）。
2. 把 `docs/art/zombiedoomsday_palette_v0.2.gpl` 载入 Aseprite（`Sprite > Palette > Load Palette...`）。
3. 准备参考图三件套：v0.2 调色板预览图、已通过验收的斜俯视样图、本批八向表（先完成 `down` 方向作为基准）。
4. 打开生成记录表（见 §7.3），记录工具、模型、seed、prompt 版本、后处理人。

### Step 1 定调（概念图）

- 先生成 2–3 张 16:9 斜俯视概念图，只用来确认「俯角、立面高度、光位、主色占比、街景密度」，选 1 张作本批参考图。
- 概念图不裁切进游戏；不放角色和 UI，避免模型把人物比例和界面一起画进去。

### Step 2 生成资产（含八向表的做法）

- **单体静态素材**：一图一物，主体居中占画面 60%–75%，纯洋红底 `#FF00FF`，无地面、无投影、无边框；提示词强制写出顶面 + 正面 + 侧面，并带 `{STYLE_CORE}` 中的 `high pixel density, fine crisp 1-pixel details`。
- **瓦片集**：一张图只放同尺寸同类的 8×8 瓦片，格子对齐无间距，每格铺满；不混入道具和角色。
- **八向表（推荐流程）**：
  1. 先单独做出索引 0 `down`（面向玩家）并验收，作为整个对象的基准；
  2. 再做索引 7 `down_right` 与索引 6 `right`，确认俯角、顶面占比、车长/身高一致；
  3. 其余方向逐张单独生成（或由相邻方向镜像 + 人工改回左上轮廓光），每张 2048×2048 纯洋红底；
  4. 降采样到 96×64（车辆）或 32×32（角色）后拼成横向 8 列表，统一基线、描边、色板与破损细节位置。
  - 不推荐让模型一次在一张图里画全 8 个方向：方向顺序、大小和细节极易漂移，返工成本更高。
- 画面内需要文字、价格、品牌的位置留空或只画抽象色块。

### Step 3 抠底与降采样

1. **抠底**：按 `#FF00FF` 容差（≤8%）抠成透明，先清掉洋红溢色和残留投影，Alpha 二值化为 0/255。
2. **降采样**：优先最近邻（Nearest Neighbor）整数倍；当 raw 的像素块边界与目标格不对齐、出现椒盐噪点时，在清像素阶段用「目标像素块取主色（block-mode）」重采样去噪（见 `docs/art/wastland/process_wreck_car_up_left.py`），仍保持硬边与 1px 像素，不做模糊插值：
   - 车辆单方向 96×64：`2048 raw` 抠底后按 94×60 块主色降采样并居中于 96×64；
   - 中型地面道具 64×64：如井盖，`2048 raw` 抠底后按 62×45（保持原比例）块主色降采样并居中；
   - 角色单帧 32×32：`1024 → 32` 为 ÷32；
   - 瓦片集 4×4（16 格）：若模型出 4×4 分格图则 `2048 → 128` 为 ÷16 后切 16 格；若模型按连续街景出图（常见），按 `docs/art/wastland/process_tileset.py` 从 raw 逐格裁切、按 6 色子集块主色降采样到 32×32 并拼成 128×128；
   - 建筑 128×128：`2048 → 128` 为 ÷16。
   - 通用批处理脚本：`docs/art/wastland/process_asset.py`（参数 `--size`、`--palette`、`--darken`，默认夜景压暗系数 0.86，饱和色自动豁免）。
3. 禁止 Bilinear / Bicubic / Lanczos；禁止先缩小再让模型补细节；**禁止把 32×32 旧成品最近邻放大到 96×64 冒充高精度**。

```text
Aseprite：Sprite > Sprite Size...，Interpolation 选 Nearest-neighbor，输入目标尺寸
ImageMagick：magick raw.png -filter point -resize 64x64 out.png
```

### Step 4 限色与清像素

1. Aseprite：`Sprite > Color Mode > Indexed`，使用 v0.2 色板，Dithering 选 **None**（只有大面积光池允许 ≤10% 的 2×2 有序抖动）。
2. 表外颜色逐个吸附到最近色；吸附后并色过度的地方手工补回中间调。
3. 清像素：删孤立噪点 → 拉直 1px 线 → 外轮廓统一 `#0B0D12` → 去掉灰边和半透明像素 → 对齐 32px 网格与底边基线（八向表尤其要统一脚底/车轮触地行）。
4. 检查三面明度阶梯（顶面 > 正面 > 背光侧面）与左上月光轮廓光；检查八向之间同一特征（锈斑、门窗、警示条）位置一致。
5. 用黑白剪影检查轮廓；按尺寸限色（32×32 ≤6 色、64×64 ≤8 色、96×64 – 128×128 ≤12 色）删到仍能读为止。
6. 超过 128×64 的建筑/车辆拆成可复用部件（车体 + 灯/掩体），不要硬缩。

### Step 5 入库

1. 按 §7 命名并放进 `Assets/Art/wastland/` 对应子目录；八向表用 `_8dir` 后缀，Sprite Mode = Multiple。
2. Unity 导入设置（**PPU = 32**，与主规范 PPU 16 不同；`.meta` 随 PNG 一起提交）：

| 设置项 | 值 |
| --- | --- |
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single（单图）/ Multiple（tileset、八向表、动画表） |
| Pixels Per Unit | **32**（Wastland v1.2 高像素密度；1 格 32×32 px = 1 Unity 单位） |
| Filter Mode | Point (no filter) |
| Compression | None |
| Generate Mip Maps | 关 |
| sRGB (Color Texture) | 开 |
| Alpha Is Transparency | 开 |
| Wrap Mode | Clamp |
| Max Size | 2048 |
| Read/Write | 关 |
| Mesh Type | Full Rect |
| Pivot | 八向角色/车辆与静态道具/建筑 = **Bottom Center**；瓦片、贴花、光池 = Center |

3. 排序沿用主规范 Sorting Layer，并在脚本中按脚底 Y 做动态排序（见 §4.2）；武器覆盖层按朝向分前后层。
4. 确认 Git LFS 接管 PNG；在 `docs/assets-license.md` 登记（写清：AI 辅助生成、工具与模型、人工像素重绘/修正说明、制作人、日期）。

### Step 6 验收

逐项过 §8 清单，并用附录 A 脚本预检颜色、尺寸和半透明像素；不通过不进场景。

---

## 6. 提示词规范

### 6.1 写法五条

1. **风格块永远放最前**，主体描述放中间，负面要求单独放负面字段（MJ 用 `--no`，对话式模型写成「不要……」）。
2. 英文为主（模型对英文像素风词更稳），中文只作辅助说明；一条提示词只描述一个资产或一个方向。
3. 一次只改一个变量（俯角 / 朝向 / 光位 / 主体 / 材质），改完对比 2–3 张再决定保留。
4. 同一批资产固定参考图和 seed；连续 3 次不合格就换参考图或换模板，不要靠堆词。
5. 模板里的 `{ }` 是占位符，替换成 §6.5 词库里的具体词；`{DIRECTION}` 必须用 §2.1 的固定 8 向措辞。**高精度要求由 `{STYLE_CORE}` 中的 `high pixel density, fine crisp 1-pixel details` 固定提供，不必每条重复堆词。**

### 6.2 风格核心块

英文版见 §1 的 `{STYLE_CORE}`。中文对照（给对话式模型或人工核对用）：

> 斜 3/4 俯视像素风游戏素材，镜头相对水平面俯角约 45°–55°，正交方格地面，非等距菱形网格；从斜上方看，同时可见顶面、正面与侧面；八方向图风格；高像素密度、精细 1px 细节、清晰可读的像素簇；末日废墟城市夜景；16-bit 复古像素风；限定 23 色：深海军蓝 `#0B0D12`/`#1B1F2A` 阴影、冷蓝灰 `#2E3440`/`#4C566A`/`#6D7378` 混凝土、骨白 `#D8DEE9` 高光、暖钠灯琥珀 `#F2B441` 光池、少量警示红 `#E8473F`、霓虹青 `#6AD6D8`、毒绿 `#84B94A`；1px 深色描边 `#0B0D12`，硬边像素，无抗锯齿，无平滑渐变，低调夜景光，剪影清晰可读。

### 6.3 通用负面块

英文版见 §1 的 `{NEGATIVE}`。按需追加：

| 场景 | 追加负面词（EN） |
| --- | --- |
| 单体道具/车辆/贴花 | `isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no drop shadow, no frame`（放正面要求里，负面加 `ground, floor, shadow, pedestal, frame`） |
| 八向表 | `inconsistent size, mismatched direction order, wrong facing, extra vehicles, multiple characters` |
| 瓦片集 | `props, characters, perspective, gaps, grid lines, borders, diamond tiles` |
| 概念图 | `characters, UI, HUD, text, logo, cut-off edges` |

### 6.4 分类型提示词模板

**A. 瓦片集（正交方格地面/墙面，32×32/格，汇入 `tile_wastland.png`）**

```text
{STYLE_CORE}
oblique 3/4 top-down street tile sheet, 4 columns by 4 rows on a strict orthogonal square grid, not isometric diamond, each cell is a separate seamless 32x32 ground or wall tile filling its square cell completely edge to edge with no gap and no grid line: cracked asphalt, faded crosswalk stripes, broken sidewalk slabs, concrete curb, shallow puddle reflecting amber streetlight, metal manhole cover, scattered rubble, dead weeds in cracks, wall top cap, wall front face, wall corner, doorway threshold; flat even ambient light, no perspective, tiles repeat cleanly side by side, no props, no characters, no text
```

要点：优先 4×4 分格图（2048 → ÷16 → 128×128 切 16 格）；若模型默认出连续街景，不必强求重生成，可直接按 `docs/art/wastland/process_tileset.py` 从 raw 逐格裁切并修成 32×32 瓦片（每格 ≤6 色）。墙体 tile 单独补一句 `wall tile showing top cap on the upper third and vertical wall face on the lower two thirds, cold moonlight on the cap`。

**B. 建筑（屋顶 + 正面立面 + 侧面，128×128 / 128×96）**

```text
{STYLE_CORE}
oblique 3/4 top-down view of one ruined city building on an orthogonal grid, flat tar roof with a water tank, air-conditioner units, broken skylight and rubble, clearly visible front facade and side wall showing boarded-up storefront, dark broken windows, a doorway and blank signboard shapes without readable text, cold moonlight on the roof and upper-left edges, one warm amber window still lit, isolated on a flat solid magenta background #FF00FF, no ground, no cast shadow, no frame
```

要点：正面立面约占建筑高度 2/3，顶面与立面分 2 级明度；窗户只画暗洞或暖色亮格，不画室内透视；招牌留空。

**C. 街道道具（32×32 / 32×64 / 64×32 / 96×64，单视角不旋转）**

```text
{STYLE_CORE}
single oblique 3/4 top-down pixel art sprite, {OBJECT}, centered, showing top face plus front and side faces, strong readable silhouette, 1px dark outline, {LIGHT_DETAIL}, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no border
```

- `{OBJECT}` 示例：`broken street lamp with an amber emissive lamp head`、`boarded-up vending machine with a dim cyan screen`、`police barricade with faded hazard stripes`、`rusted fire hydrant`、`trash can overflowing with garbage bags`
- `{LIGHT_DETAIL}` 示例：`amber glow on lamp head and upper-left edges`、`faint cyan screen light on the front face`、`dull rust patches in brown`
- 路灯/售货机的**地面光池不要画进 sprite**，用独立贴花 `decal_wastland_lightpool_*.png` 叠加。

**D. 报废汽车（单方向 96×64，或八向表 768×64）**

单方向模板（推荐，替换 `{DIRECTION}` 为 §2.1 的方向短语）：

```text
{STYLE_CORE}
single oblique 3/4 top-down pixel art sprite of a wrecked sedan, {DIRECTION}, showing roof, hood or trunk, front or rear face, side doors and wheels with clear volume and height, weathered slate-gray body with brown rust patches, shattered windshield, one door left open, faded amber hazard stripe on the roof, flattened tires, cold moonlight on the top face and upper-left edges, 1px dark outline, consistent proportions and wheel-contact baseline, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no border, no text, no logo, no license plate
```

`{DIRECTION}` 取值（严格对应索引 0–7）：

| 索引 | `{DIRECTION}` |
| --- | --- |
| 0 | `facing down toward the viewer, front grille and hood visible` |
| 1 | `facing down-left three-quarter, front and screen-right side visible` |
| 2 | `facing left, left side profile and roof visible` |
| 3 | `facing up-left three-quarter, rear and screen-left side visible` |
| 4 | `facing up away from the viewer, trunk, rear window and roof visible` |
| 5 | `facing up-right three-quarter, rear and screen-right side visible` |
| 6 | `facing right, right side profile and roof visible` |
| 7 | `facing down-right three-quarter, front and screen-left side visible` |

若工具能稳定一次出全表，可用整表模板（仍需人工校方向与基线）：

```text
{STYLE_CORE}
eight-direction sprite sheet of a single wrecked sedan, 8 separate views of the same car arranged in one horizontal row in this exact order: facing down toward viewer, facing down-left, facing left, facing up-left, facing up away from viewer, facing up-right, facing right, facing down-right; oblique 3/4 top-down camera showing roof, hood, front grille, side doors and wheels, weathered slate-gray body with brown rust patches, shattered windshield, one door left open, faded amber hazard stripe on the roof, flattened tires; all 8 views identical size, proportions and wheel-contact baseline, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no border, no text, no logo, no license plate
```

**E. 地面贴花 / 光池（32×32 – 128×128，平贴地面）**

```text
{STYLE_CORE}
top-down pixel art ground decal: {DECAL}, lying flat on the orthogonal square ground, no thickness, no perspective tilt, centered, low contrast, isolated on flat solid magenta background #FF00FF, no frame
```

- `{DECAL}` 示例：`zigzag road cracks`、`irregular puddle reflecting amber and cyan light in 2-pixel blocks`、`scattered paper scraps and dust`、`stylized dark blood stain, not gory`
- 光池专用：`soft-edged amber light pool made of 3 hard color steps, stepped edge, no gradient, no blur, centered on flat solid magenta background`，成品只允许 3 色 + 透明，边缘用阶梯/2×2 抖动。

**F. 概念氛围图（16:9，仅参考）**

```text
oblique 3/4 top-down pixel art key art, 16:9, night view of an abandoned city street block after the apocalypse on an orthogonal square grid, not isometric diamond, cracked asphalt avenue with faded crosswalk, rusted wrecked cars showing roof and side faces, boarded-up storefront facades with broken windows, a few street lamps still glowing warm amber, one cyan neon sign shape without readable letters, red hazard barriers, cold moonlight from top-left, low-key lighting, deep navy shadows, limited 23-color palette, crisp pixels, no characters, no UI, no text
```

**G. 角色/僵尸八向图（32×32/帧，沿用主规范帧数）**

```text
{STYLE_CORE}
eight-direction sprite sheet of a single {CHARACTER}, 8 separate views arranged in one horizontal row in exact order: facing down, facing down-left, facing left, facing up-left, facing up, facing up-right, facing right, facing down-right; oblique 3/4 top-down view, feet and front or back or side faces visible, consistent 32x32-grid proportions and foot baseline, 1px dark outline, cold cyan rim light on the upper-left edges, faint warm bounce light on the lower-right edges, no ground, no cast shadow, isolated on flat solid magenta background #FF00FF
```

要点：先出 `down` 与 `down_right` 定基准；镜像得到的左向图须把轮廓光改回左上；受击闪白用 Shader 实现，不新增颜色。

**H. 图标（32×32 / 64×64，HUD/地图/购买点可选）**

```text
flat pixel art icon, {ICON_SIZE}, {OBJECT}, limited 8-color night palette, 1px dark outline #0B0D12, centered, isolated on flat solid magenta background #FF00FF, no text, no frame
```

### 6.5 可拼接词库

| 类别 | 英文词 | 中文 |
| --- | --- | --- |
| 视角/精度 | `oblique 3/4 top-down view`, `camera pitched 45 to 55 degrees`, `orthogonal square grid`, `not isometric diamond`, `roof and front side faces visible`, `seen from above at an angle`, `consistent foot baseline`, `high pixel density`, `fine crisp 1-pixel details` | 斜 3/4 俯视、俯角 45°–55°、正交方格、非等距菱形、可见顶面与正面侧面、统一脚底基线、高像素密度、精细 1px 细节 |
| 八向 | `facing down`, `facing down-left`, `facing left`, `facing up-left`, `facing up`, `facing up-right`, `facing right`, `facing down-right`, `three-quarter view`, `side profile` | 正下、左下、正左、左上、正上、右上、正右、右下、3/4 斜向、正侧面 |
| 街道 | `cracked asphalt`, `faded crosswalk`, `broken sidewalk`, `concrete curb`, `manhole cover`, `storm drain`, `puddle`, `scattered rubble`, `dead weeds`, `garbage bags`, `wrecked sedan`, `overturned bus`, `barricade`, `chain-link fence`, `traffic cone`, `fire hydrant`, `street lamp`, `traffic light`, `bus stop shelter`, `vending machine`, `phone booth`, `power pole`, `sagging power lines` | 裂纹柏油、褪色斑马线、破损人行道、路缘、井盖、雨水口、积水、瓦砾、枯草、垃圾袋、废弃轿车、翻倒公交、路障、铁丝网、交通锥、消防栓、路灯、红绿灯、公交站、售货机、电话亭、电线杆、垂落电线 |
| 建筑立面 | `ruined apartment block`, `boarded-up storefront`, `rolling shutter`, `shattered glass`, `flat tar roof`, `water tank`, `air-conditioner unit`, `broken skylight`, `fire escape`, `ventilation duct`, `blank signboard frame`, `brick wall`, `cracked plaster`, `dark window`, `emergency light`, `front facade`, `side wall` | 废弃公寓、封板店面、卷帘门、碎玻璃、沥青平屋顶、水塔、空调外机、破天窗、消防梯、通风管、空白招牌框、砖墙、裂灰泥、暗窗、应急灯、正面立面、侧墙 |
| 光源 | `warm sodium street lamp`, `amber pool of light`, `cold moonlight`, `cyan neon tube`, `flickering red hazard light`, `toxic green glow`, `distant fire glow`, `car headlight beam`, `dim window light`, `emergency exit light` | 暖钠灯、琥珀光池、冷月光、青霓虹管、红警示灯、毒绿发光、远处火光、车灯、暗窗光、应急出口灯 |
| 氛围 | `night`, `low-key lighting`, `deep navy shadows`, `thin haze`, `damp ground`, `wet reflections`, `power outage`, `silent abandoned street`, `overgrown`, `end-of-the-world mood` | 夜、低调光、深蓝阴影、薄雾、潮湿地面、湿反光、停电、死寂街道、杂草丛生、末世氛围 |
| 破损等级 | `slightly worn` / `damaged` / `heavily ruined` / `collapsed` | 轻微磨损 / 破损 / 重度损毁 / 坍塌 |

### 6.6 参数与工具差异

| 工具类型 | 建议参数 | 说明 |
| --- | --- | --- |
| Midjourney（v6/v7） | `--ar 1:1 --style raw --stylize 50`，负面词用 `--no isometric, pure top-down, text, logo, ...` | 单体/单方向 1:1，概念图 `--ar 16:9`；`--sref` 引用已验收的 `down` 方向样图 |
| Stable Diffusion / ComfyUI（SDXL / Flux） | CFG 5.0–7.0，Steps 24–36，采样 DPM++ 2M Karras 或 Euler，img2img / 参考强度 0.4–0.65 | 像素风 LoRA 可用，但许可证必须可商用并登记；同批固定 checkpoint + LoRA + seed |
| 对话式生图（GPT-Image / 即梦 / 豆包等） | 直接贴完整 `{STYLE_CORE}` + 主体与 `{DIRECTION}` + 「不要……」清单 | 明确要求「1:1、单物件居中、纯洋红底、无投影」；不依赖工具自带「像素化」滤镜 |
| 生成分辨率 | 单体/单方向 1024×1024 或 2048×2048（本工具仅支持 2K 则用 2048×2048）；概念图 16:9 | 高精度成品需 2048 raw 才有足够细节降采样到 96×64 / 128×128 |
| 八向表 | **推荐逐方向 8 张单独生成后拼表**；若一次出全表用 2048×512 并人工校正方向与基线 | 单张全表易出现方向顺序错、尺寸漂移 |
| 降采样 | 最近邻，整数倍 | 2048→64 (÷32)、1024→32 (÷32)、1024→256 (÷4) |
| Seed | 每个资产/方向记录 seed；同对象 8 向尽量复用参考图 | 记录在 §7.3 生成记录表，便于复现和微调 |

### 6.7 迭代策略

- 先定俯角与剪影 → 再定 `down` 基准方向 → 再推其余 7 向 → 最后统一光位与细节。
- 每次只改一个变量，出 2–3 张对比；不要一次把 prompt 改得面目全非。
- 视角不对就重生成，不要硬修；八向表方向或基线不齐，优先回退到逐方向重做。
- 已通过验收的图作为下一批的参考图，风格会越滚越稳。

---

## 7. 目录、命名与归档

### 7.1 目录约定

`Assets/Art/wastland/` 下**只放最终入库的运行时 PNG 和本规范**；AI 原始输出、参考图、提示词记录不放进 `Assets/`（避免 Unity 把草稿也导入、撑大仓库），统一放 `docs/art/wastland/`。

```text
Assets/Art/wastland/
  wastland_ai_pixel_spec.md      本规范
  wastland_ai_pixel_spec.md.meta（Unity 自动生成，随文件提交）
  tiles/
    tile_wastland.png            32×32 切片 tileset（Multiple，PPU 32）
  props/
    prop_wastland_*.png          道具、建筑、单方向车辆（16 的倍数尺寸）
    prop_wastland_*_8dir.png     八向静态对象表（Multiple，横向 8 列）
  doors/
    door_wastland_<down|up|left|right>_closed.png  关闭态单帧（64×64）
    door_wastland_<down|up|left|right>_open.png    开启态单帧（64×64）
    door_wastland_<down|up|left|right>_8frame.png  开合动画表（512×64，8 帧横向 64×64）
  boards/
    board_wastland_<down|up|left|right>_s<0..5>.png  六态独立单帧（64×64）
    board_wastland_<down|up|left|right>_6state.png   渐进破坏状态表（384×64，6 帧横向 64×64）
  characters/
    char_wastland_*_3view.png       角色设定三视图（144×64，3 帧横向 48×64）
    char_wastland_*_<方向>.png      三视图独立单帧（48×64）
  decals/
    decal_wastland_*.png         光池、裂缝、血迹、纸张、积水贴花

docs/art/wastland/
  refs/                          本批参考图、定调概念图、放大预览
  raw/                           模型原始输出（≥1024，永不直接引用）
  prompts_log.md                 生成记录表（见 §7.3）
```

### 7.2 命名

沿用主规范 §3.2 的前缀与全小写 snake_case：

| 前缀/后缀 | 含义 | 示例 |
| --- | --- | --- |
| `tile_` | 区域瓦片集 | `tile_wastland.png` |
| `prop_` | 场景道具、建筑、车辆 | `prop_wastland_streetlamp.png`、`prop_wastland_wreck_car_up_left.png` |
| `decal_` | 地面贴花、光池 | `decal_wastland_lightpool_warm.png`、`decal_wastland_crack.png` |
| `vfx_` | 特效（如需） | `vfx_wastland_spark.png` |
| `ui_` | 图标（如需） | `ui_wastland_icon_lamp.png` |
| `_8dir` | 八向表（横向 8 列，顺序见 §2.1） | `prop_wastland_wreck_car_8dir.png`、`zmb_normal_walk_8dir.png` |
| `_<方向>` | 单方向成品（未凑齐八向时） | `prop_wastland_wreck_car_up_left.png` |

- 区域标识统一用 `wastland`（与目录名一致），不要混用 `wasteland` / `wtl` 等别名。
- 文件名不带空格、中文、帧序号；切片名由 Unity 自动生成，按 `0..7` 对应 §2.1 方向顺序。
- 原型/草稿放 `docs/art/wastland/raw/`，命名加 `_draft`，不抢正式文件名。

### 7.3 AI 生成记录表模板

文件：`docs/art/wastland/prompts_log.md`。每张入库素材（八向表按方向记多行或一行注明 8 张）至少一行；`raw/` 下的原始文件按「成品名_raw_方向_序号.png」命名。

| 成品文件 | 工具/模型版本 | 提示词版本 | Seed | 生成尺寸 | 后处理（降采样/限色/重绘） | 制作人 | 日期 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
|  |  |  |  |  |  |  |  |  |

`docs/assets-license.md` 登记口径：类型写「AI 辅助生成 + 人工像素重绘」，来源写工具与模型名称，备注写「prompt/seed 见 `docs/art/wastland/prompts_log.md`，无外部受版权素材」。

---

## 8. 验收清单

**生成与合规**

- [ ] 工具与模型版本、seed、prompt 已记录；未使用不可商用的模型/LoRA/素材。
- [ ] 画面无真实品牌、商标、真实车牌、可读文字、真实宗教/政治符号、写实血腥。
- [ ] 单人/单物件、同批风格一致（与参考图并排看不出两套画风）。

**斜俯视与八向**

- [ ] 地面为正交方格，非等距菱形；俯角约 45°–55°，能同时看到顶面与正面/侧面。
- [ ] 顶面 > 正面 > 背光侧面的三面明度阶梯成立，左上月光方向统一。
- [ ] 八向表严格按 `down → down_left → left → up_left → up → up_right → right → down_right` 排列，切片索引 0–7 与 §2.1 一致；单方向成品使用对应方向后缀。
- [ ] 八向之间的体型、基线、破损/锈斑/门窗/警示条位置一致；镜像方向已改回左上轮廓光。

**像素精度与色板**

- [ ] 成品尺寸符合 v1.2 高像素密度规格（瓦片 32×32、单方向车辆 96×64、八向车辆表 768×64、角色单帧 32×32）；**不是低清图最近邻放大**。
- [ ] PPU = 32；所有不透明像素都在 23 色板内（附录 A 脚本通过）。
- [ ] Alpha 只有 0/255，无半透明灰边、无抗锯齿残留、无洋红溢色。
- [ ] 外轮廓为 1px `#0B0D12`；无孤立噪点、无粗细不匀的毛线；96×64 车辆能分辨车窗裂纹、车灯、车门缝、锈斑与轮胎。
- [ ] 限色达标：32×32 ≤6 色、64×64 ≤8 色、96×64 – 128×128 ≤12 色；画面亮色合计 ≤15%。

**引擎入库**

- [ ] 命名、目录符合 §7；文件放 `Assets/Art/wastland/` 对应子目录。
- [ ] PNG 与 `.meta` 一并提交；PPU 32、Filter Point、Compression None、Mip Maps 关、Alpha Is Transparency 开。
- [ ] Pivot 符合 §4.2（八向角色/车辆与静态道具 Bottom Center）；按脚底 Y 动态排序已接入；武器按朝向分层。
- [ ] Git LFS 已接管；`docs/assets-license.md` 与 `prompts_log.md` 已登记。

**场景可读性**

- [ ] 1× 缩放下（不放大）能分辨地面、墙体、掩体、可交互物、角色和子弹。
- [ ] 地面没有被整体压黑：可玩区明度在 `#2E3440`–`#4C566A`，角色在所有地面上都清晰。
- [ ] 光池有载体、边界为硬边阶梯；光池中心直径 5–9 格，每屏 3–5 个。
- [ ] 与现有四区素材并排无违和（同一套描边和像素密度；跨规范替换前须全组确认）。

---

## 9. 常见问题与修正

| 症状 | 原因 | 修正 |
| --- | --- | --- |
| 出 90° 正俯视，只见车顶/头顶 | 模型把 top-down 理解成 bird's-eye | 强化 `oblique 3/4, camera pitched 45 to 55 degrees, roof plus front and side faces visible`；负面加 `pure top-down, flat overhead` |
| 出等距菱形网格（isometric） | 模型把「带角度俯视」理解成等距 | 加 `orthogonal square grid, not isometric diamond`；负面加 `isometric, diamond tiles, rotated grid`；参考图换正交斜俯视样图 |
| 用一张正俯视图旋转出 8 向，斜向穿帮 | 旋转只适用于 90° 俯视 | 按 §5 Step 2 逐方向生成八向表；不要用旋转替代 |
| 八向表方向错乱/大小不一 | 模型一次画 8 个方向易漂移 | 改为逐方向单独生成，先定 `down` 与 `down_right` 基准，再人工拼表统一基线与描边 |
| 镜像后高光跑到右下来 | 整图水平镜像把月光一起翻了 | 镜像只作构图底稿，手工把左上轮廓光与受光边改回 NW |
| 像素精度低、细节糊成色块 | 成品画布太小，或 2K raw 降采样后细节不足 | 采用 v1.2 规格（车辆单方向 96×64、PPU 32），raw 用 2048×2048 → 块主色降采样到 94×60；补画 1px 裂纹/车灯/车门缝；**不得把 32×32 放大充数** |
| 像高清插画或矢量画 | 像素密度不统一、没走降采样 | 必须最近邻降采样 + Indexed 限色；追加 `chunky readable pixel clusters, 16-bit, limited color palette` |
| 边缘发灰、半透明 | 抗锯齿像素残留 | Alpha 二值化，删半透明像素，用 `#0B0D12` 1px 描边覆盖边缘 |
| 底色抠不干净，或模型出深色纹理背景 | 背景有渐变、投影、暗角/深蓝纹理，或洋红溢色 | 重生成时要求 `entire background completely flat uniform solid magenta #FF00FF filling the whole canvas edge to edge, no vignette, no dark blue background`；抠底容差 ≤8%，边缘手清；**深色纹理背景不要硬抠，直接重生成** |
| 画面里出现文字/招牌/品牌 | 模型默认加细节 | 负面加 `text, letters, logo, brand`；招牌留空或只画抽象色块 |
| 夜景发白像黄昏/白天 | 光比不够、暖光过多 | 暗部压到 `#1B1F2A`/`#2E3440`，暖光控制在 10%，加 `low-key lighting, night, deep navy shadows` |
| 颜色像但不在色板 | 模型自创中间色 | Indexed 模式强制吸附；并色过度处手工补色；不得新增色 |
| 生成尺寸不是 16 倍数 | 画布设错 | 成品只用 16 的倍数（推荐 32 的倍数）；生成尺寸用 2 的幂再整除 |
| 角色/车辆在场景里互相穿透或遮挡错 | 缺 Y 排序 | 按脚底 Y 动态排序；武器按朝向分前后层 |
| 瓦片集拖进 Tile Palette 只变成一个瓦片 | Texture Importer 仍是默认 `Sprite Mode = Single`，或 `spriteSheet.sprites` 为空（如在 Inspector 切换 Sprite Mode 触发重导入后未切片），整张图只算 1 个 Sprite；或拖的是 Texture2D 而不是切片后的子 Sprite | 设 `Sprite Mode = Multiple`、PPU 32、Point、No Compression，Sprite Editor 按 `32×32` 切片（`_8frame`/`_6state` 表按 `64×64`、角色表按 `48×64`）；在 Project 展开贴图，**多选全部子 Sprite 一起拖入 Palette**。可运行 `docs/art/wastland/fix_unity_importer.py` 批量修 `.meta`（备份在 `docs/art/wastland/meta_backup/`）。`decals/` 中 `decal_wastland_ground.png`、`decal_wastland_blood.png` 同为 4×4 16 格贴花瓦片集，须按 32×32 切片；两张 96×96 光池为单张贴花保持 Single。切换 Sprite Mode 会清空切片，重导后重跑脚本即可 |

---

## 10. 首批推荐生成清单（建议 P1 先出）

> 所有瓦片、建筑、道具均按**斜俯视（顶面 + 正面/侧面）**绘制，PPU 32；八向适用于车辆与角色/僵尸。八向凑齐前先按单方向后缀出图。

| 编号 | 成品文件 | 内容 | 成品尺寸 | 优先级 | 提示词要点 |
| --- | --- | --- | --- | --- | --- |
| **WT-T01** | **`tile_wastland.png`** | **4×4 共 16 格：柏油路 ×2、斑马线、停止线、人行道、路缘、积水反光、井盖、瓦砾、裂缝杂草、墙顶/墙面/转角/侧面、门槛、纸屑尘土** | **128×128（16×32×32）** | **P1（已完成）** | 模板 A；正交方格，每格 ≤6 色，PPU 32，Multiple 按 32×32 切片；由街景 raw 逐格裁切修成 |
| WT-T02 | — | 井盖、瓦砾、裂缝杂草、积水反光 | — | 已并入 WT-T01 | 独立井盖道具另见 WT-P11 |
| **WT-T03** | **`tile_wastland_asphalt.png`** | **专用柏油马路瓦片集：4×4 共 16 格低对比夜景沥青（裂纹、坑洼、骨料颗粒、油渍、潮斑变化）** | **128×128（16×32×32）** | **P2（已完成）** | 6 色冷调子集、基色 `#4C566A`、无高饱和亮点，PPU 32、Multiple 切片；与 WT-T01 的路面格可混铺 |
| **WT-T04** | **`tile_wastland_sidewalk.png`** | **专用人行道瓦片集：4×4 共 16 格混凝土板（板缝、缺角、裂纹、污渍、枯草变化）** | **128×128（16×32×32）** | **P2（已完成）** | 6 色冷调子集、基色 `#6D7378` 比沥青亮 1 级，PPU 32、Multiple 切片；与 WT-T05 路缘格衔接 |
| **WT-T05** | **`tile_wastland_curb.png`** | **人行道↔马路路缘交接瓦片集：4×4 共 16 格（月光路缘顶盖 + 阴影立面 + 排水口、坡道、裂纹、枯草、积水、瓦砾、褪色黄漆）** | **128×128（16×32×32）** | **P2（已完成）** | 6 色冷调子集，固定「上人行道 / 下马路」朝向；PPU 32、Multiple 切片 |
| **WT-T06** | **`tile_wastland_curb_reverse.png`** | **反向路缘：4×4 共 16 格（上马路 / 下人行道，1px 路面投影 + 3px 月光顶盖 + 暗缝，立面朝北不可见）** | **128×128（16×32×32）** | **P2（已完成）** | 由 WT-T05 合成（`process_curb_variants.py`），月光仍来自左上，不整图旋转；PPU 32、Multiple 切片 |
| **WT-T07** | **`tile_wastland_curb_corner.png`** | **L 型转角：4×4 共 16 格（左上 NW / 右上 NE / 左下 SW / 右下 SE 四个象限各 4 变体，人行道占 1/4 象限）** | **128×128（16×32×32）** | **P2（已完成）** | 由 WT-T03/T04/T05 合成，水平边按南向/北向遮挡、垂直边 2px 顶盖 + 1px 侧面，月光统一左上；PPU 32、Multiple 切片 |
| **WT-T08** | **`tile_wastland_wall.png`** | **四向墙壁瓦片集：4×4 共 16 格（行 1 北墙 / 行 2 南墙 / 行 3 西墙 / 行 4 东墙，各 4 变体：完整砖墙、裂纹、缺角、破窗/外露钢筋）** | **128×128（16×32×32）** | **P2（已完成）** | 6 色地面色阶、月光顶盖 `#8892A6` 统一左上；北墙可见正面、南墙仅顶盖+投影+暗背面、东西墙 5px 窄侧面；PPU 32、Multiple 切片 |

> **地面色阶统一约定（v1.4）**：`tile_wastland_asphalt` 基色 `#4C566A`、`tile_wastland_sidewalk` 基色 `#6D7378`、`tile_wastland_curb` 月光顶盖 `#8892A6` / 立面 `#2E3440` / 暗缝 `#1B1F2A` / 描边 `#0B0D12`。五套地面瓦片共用这一 6 级冷调色阶，可无缝混铺；新增地面瓦片必须先对齐此色阶再验收。
| **WT-D01** | **`decal_wastland_lightpool_warm.png`** | **暖色路灯/窗光光池（3 色硬边阶梯 + 2×2 抖动外缘）** | **96×96** | **P1（已完成）** | 模板 E 光池变体；3 色 + 透明、无描边/羽化，PPU 32、Sorting -5；需要 5–9 格大光池时按整数倍 scale 2 摆放（192×192 = 6×6 格） |
| WT-D02 | `decal_wastland_lightpool_cyan.png` | 青色霓虹/屏幕光池 | 96×96 | P2（已完成，见 §10.1） | 模板 E；只作点缀，覆盖率 ≤5% |
| **WT-P01** | **`prop_wastland_streetlamp.png`** | **路灯（灯头 `#F2B441` 自发光，不含地面光池）** | **32×64** | **P1（已完成）** | 模板 C；`amber emissive lamp head`，7 色、`--darken 0.86`，PPU 32、Bottom Center Pivot |
| **WT-P02a** | **`prop_wastland_wreck_car_up_left.png`** | **报废轿车左上 3/4（索引 3，车头朝左上）单方向高精图** | **96×64** | **P1（已完成）** | 模板 D 索引 3；2048 raw 块主色降采样到 94×60，12 色内（实得 9 色）人工清像素 |
| WT-P02b | `prop_wastland_wreck_car_8dir.png` | 报废轿车其余方向，凑齐 8 向后拼表 | 768×64（8×96×64） | P1 | 模板 D 逐方向生成；统一车轮基线、车顶警示条与锈斑位置 |
| **WT-P03** | **`prop_wastland_barricade.png`** | **路障/封锁栏（褪色警示条、A 字支架、破损警示灯，可见顶面和正面）** | **64×64** | **P1（已完成）** | 模板 C；`faded hazard stripes`，7 色、`--darken 0.86`，PPU 32、Bottom Center Pivot；raw 须为纯洋红底，暗蓝纹理背景需重生成 |
| **WT-P04** | **`prop_wastland_trashcan.png`** | **锈蚀金属垃圾桶（歪盖、溢出的垃圾袋与纸屑、锈斑、月光高光）** | **32×32** | **P2（已完成）** | 模板 C；`dented rusted metal trash can overflowing with dark garbage bags`，6 色、`--darken 0.86` + 手工锈斑/高光，PPU 32、Bottom Center Pivot |
| **WT-P05** | **`prop_wastland_hydrant.png`** | **褪色红色消防栓（圆顶、两侧喷嘴、剥落红漆、底座）** | **32×32** | **P2（已完成）** | 模板 C；`old city fire hydrant with chipped faded red paint`，6 色、`--darken 0.86`，PPU 32、Bottom Center Pivot |
| **WT-P06** | **`prop_wastland_vending.png`** | **红色封板售货机（褪色红机身、微亮青色正面屏幕、木板封窗、锈斑）** | **32×64** | **P2（已完成，红色版）** | 模板 C；`faded crimson red #B82332 ... boarded-up glass, dim cyan screen`，8 色、`--darken 0.86`，PPU 32、Bottom Center Pivot；`raw_01` 灰蓝版作废，采用 `raw_02` |
| **WT-P07** | **`prop_wastland_traffic_light.png`** | **熄灭的红绿灯（仅上方红灯仍亮，弯臂、垂落电线、锈斑、底座）** | **32×64** | **P2（已完成）** | 模板 C；`only the top red #E8473F lens still glowing faintly`，7 色、`--darken 0.86` + 人工熄灭中灯，PPU 32、Bottom Center Pivot |
| WT-P08 | `prop_wastland_bus_stop.png` | 公交站亭（碎玻璃 + 空白广告框） | 96×64 | P2 | 模板 C；广告框留空，不烘焙文字 |
| **WT-P09** | **`prop_wastland_rubble_pile.png`** | **瓦砾堆（坍塌混凝土块、外露弯钢筋、碎砖与石块）** | **64×64** | **P2（已完成）** | 模板 C；`pile of collapsed concrete rubble and broken bricks with exposed bent rebar`，7 色、`--darken 0.86`，与地面 6 级色阶对齐，PPU 32、Bottom Center Pivot |
| **WT-P11** | **`prop_wastland_manhole.png`** | **锈蚀铸铁井盖（斜 3/4 俯视，凸缘/螺栓/菱形防滑纹/破损沥青圈）** | **64×64** | **P1（已完成）** | 模板 C；`rusted circular cast-iron manhole cover`，7 色、`--darken 0.86`，PPU 32、Bottom Center Pivot |
| WT-P10 | `prop_wastland_building_block.png` | 废弃街区楼（屋顶 + 正面立面 + 侧面） | 128×96 或 128×128 | P2 | 模板 B；正面立面约 2/3 高度，招牌留空 |
| **WT-D03~04** | **`decal_wastland_ground.png`** | **地面杂物贴花图集：4×4 共 16 格透明底贴花（裂纹 ×4、风格化血迹 ×4、纸屑 ×4、混合杂物 ×4）** | **128×128（16×32×32）** | **P2（已完成）** | 模板 E；每格 ≤6 色、全图 9 色，PPU 32、Sorting -5、Center Pivot、Multiple 切片；血迹轻度卡通不血腥，纸屑 `#D8DEE9` 仅小面积点缀 |
| WT-D05 | `decal_wastland_puddle.png` | 积水贴花（青/金反光，可与 WT-D01 暖光池配套） | 64×32 | P2（未做） | 模板 E；1–2px 断续高光 |
| **WT-D06** | **`decal_wastland_blood.png`** | **丰富血迹贴花图集：4×4 共 16 格透明底（滴落 ×4、血泊/干涸 ×4、拖痕/脚印/手印 ×4、混合裂纹/纸屑/灰尘 ×4）** | **128×128（16×32×32）** | **P2（已完成）** | 模板 E；仅 `#6B1824`/`#B82332`/`#E8473F` + 1px `#0B0D12` 外描边，轻度卡通不血腥，PPU 32、Sorting -5、Multiple 切片 |

> 角色/僵尸、门、出怪口、可交互设施如用于 Wastland，须按本规范 §6.4 模板 G 出**八向图**（32×32/帧），帧数与动作状态沿用主规范；P0 现有正俯视占位资产作为回退，不在本主题内混用。

### 10.1 便利店室内场景（已完成）

主色褪色红 `#B82332` + 冷灰 `#4C566A` + 骨白 `#D8DEE9`；室内地板基色 `#6D7378` 比室外柏油亮半级，门口用门槛过渡；光色为售货机青屏 `#6AD6D8` + 荧光管暖光 `#F2B441` + 破窗左上月光，一屏 3–5 个光池。可复用已完成的红色售货机、垃圾桶、暖光池、地面杂物与血迹贴花。

| 编号 | 成品文件 | 内容 | 尺寸 | 状态 | 说明 |
| --- | --- | --- | --- | --- | --- |
| WT-IN01 | `tiles/tile_wastland_store_floor.png` | 棋盘瓷砖地板 4×4 共 16 格（冷灰交替 + 褪色红点缀、裂纹、缺砖、污渍） | 128×128 | 已完成 | 5 色、PPU 32、Multiple 切片；程序化像素绘制 |
| WT-IN02 | `tiles/tile_wastland_store_wall.png` | 骨白瓷砖 + 褪色红横条墙面 4×4 共 16 格（破损、缺砖、水渍） | 128×128 | 已完成 | 6 色、PPU 32、Multiple 切片；与 WT-T08 四向墙壁边缘配套 |
| WT-IN03 | `props/prop_wastland_storefront.png` | 破碎便利店门面（碎玻璃、歪门框、褪色红雨棚、空白招牌框） | 96×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-IN04 | `props/prop_wastland_shelf.png` | 倾倒金属货架（弯框、空层、散落罐头与纸屑） | 64×64 | 已完成 | 8 色、PPU 32、Bottom Center Pivot |
| WT-IN05 | `props/prop_wastland_counter.png` | 收银台（损坏收银机、金属支架、散纸屑） | 64×32 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-IN06 | `props/prop_wastland_fridge.png` | 玻璃门冷柜（微亮青色内光、裂玻璃、空货架） | 32×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-IN07 | `props/prop_wastland_ceiling_lamp.png` | 吊装双管荧光灯（一管亮暖琥珀、一管损坏、垂落吊线） | 32×32 | 已完成 | 5 色、PPU 32、Center Pivot |
| **WT-D02** | **`decals/decal_wastland_lightpool_cyan.png`** | **青色霓虹/屏幕光池（3 色硬边阶梯 + 2×2 抖动外缘）** | **96×96** | **已完成** | 3 色 + 透明、PPU 32、Sorting -5、Center Pivot；与 WT-IN06 冷柜、红色售货机青屏配套 |

### 10.2 A 门厅室内场景（已完成）

对应主规范 §1.1 A 门厅：冷灰 `#2E3440`/`#4C566A`/`#6D7378` + 暖黄灯 `#F2B441` + 深木护墙 `#8A5A35` + 毒绿残叶 `#84B94A`。地板基色 `#6D7378` 与室外人行道齐平，通过 `prop_wastland_lobby_door.png` 的石门槛过渡；光色为接待台暖灯＋告示牌应急灯＋破窗左上月光，复用 `decal_wastland_lightpool_warm.png` 与 `prop_wastland_ceiling_lamp.png`。A 区出怪口仍按主规范木板 0–6 块与毒绿 `#84B94A` 提示实现。

| 编号 | 成品文件 | 内容 | 尺寸 | 状态 | 说明 |
| --- | --- | --- | --- | --- | --- |
| WT-L01 | `tiles/tile_wastland_lobby_floor.png` | 冷灰大理石棋盘地砖 4×4 共 16 格（琥珀金纹、裂纹、缺角、污渍） | 128×128 | 已完成 | 5 色、PPU 32、Multiple 切片；程序化像素绘制 |
| WT-L02 | `tiles/tile_wastland_lobby_wall.png` | 冷灰石墙板＋黄铜条＋深木护墙板 4×4 共 16 格 | 128×128 | 已完成 | 7 色、PPU 32、Multiple 切片；与 WT-T08 四向墙壁配套 |
| WT-L03 | `props/prop_wastland_reception_desk.png` | 接待台（深木台面、冷白石材前板、暖黄台灯、散纸屑） | 64×32 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-L04 | `props/prop_wastland_bench.png` | 等候长椅（锈蚀金属腿、破损木条、一端塌陷） | 64×32 | 已完成 | 6 色、PPU 32、Bottom Center Pivot |
| WT-L05 | `props/prop_wastland_plant.png` | 枯萎盆栽（裂陶盆、毒绿残叶、洒出泥土） | 32×32 | 已完成 | 4 色、PPU 32、Bottom Center Pivot |
| WT-L06 | `props/prop_wastland_signboard.png` | 告示立牌（弯金属框、空白破损告示纸、暖黄应急灯） | 32×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-L07 | `props/prop_wastland_lobby_door.png` | 破损双开玻璃入口大门（碎玻璃、歪门框、空白红招牌框、石门槛） | 96×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |

### 10.3 B 储藏室室内场景（已完成）

对应主规范 §1.1 B 储藏室：木色 `#8A5A35`/`#B98A55` + 橙黄 `#F2B441` + 冷灰水泥 `#4C566A`，与门厅的冷灰＋暖黄、便利店的褪色红形成区域区分。地板基色 `#4C566A` 与室外柏油齐平，用琥珀安全线做通道引导；光源为暖橙吊灯＋步枪购买点暖黄指示灯，复用 `decal_wastland_lightpool_warm.png`、`prop_wastland_ceiling_lamp.png`、`decal_wastland_ground.png` 与 `decal_wastland_blood.png`。强健饮料机可复用红色售货机换色，或另出独立资产。

| 编号 | 成品文件 | 内容 | 尺寸 | 状态 | 说明 |
| --- | --- | --- | --- | --- | --- |
| WT-S01 | `tiles/tile_wastland_storage_floor.png` | 仓库水泥地 4×4 共 16 格（膨胀缝、琥珀安全线、油渍、木屑） | 128×128 | 已完成 | 6 色、PPU 32、Multiple 切片；程序化像素绘制 |
| WT-S02 | `tiles/tile_wastland_storage_wall.png` | 水泥砖墙＋深木立柱＋琥珀黄黑警示条 4×4 共 16 格 | 128×128 | 已完成 | 8 色、PPU 32、Multiple 切片；与 WT-T08 四向墙壁配套 |
| WT-S03 | `props/prop_wastland_crate.png` | 木板条箱（金属角码、空白标签区、断板） | 32×32 | 已完成 | 6 色、PPU 32、Bottom Center Pivot |
| WT-S04 | `props/prop_wastland_barrel.png` | 锈蚀铁桶（凹陷桶身、琥珀色带、桶盖） | 32×32 | 已完成 | 6 色、PPU 32、Bottom Center Pivot |
| WT-S05 | `props/prop_wastland_pallet.png` | 木托盘（间隔板条、三底梁、断板，镂空处透明） | 64×32 | 已完成 | 5 色、PPU 32、Bottom Center Pivot |
| WT-S06 | `props/prop_wastland_storage_shelf.png` | 三层重型金属仓储货架（木箱、弯曲立柱、锈迹） | 64×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot |
| WT-S07 | `props/prop_wastland_weapon_buy.png` | 壁挂步枪购买点（空挂钩、暖黄指示灯、空白价格区） | 32×64 | 已完成 | 7 色、PPU 32、Bottom Center Pivot；价格文字由 TMP 显示 |

### 10.4 上下左右四向门（已完成，v1.9 取代 v1.8 三道区域门）

按门面朝向提供 `down / up / left / right` 四套通用门，每套交付 3 个文件：`door_wastland_<方向>_closed.png`（关闭态）、`_open.png`（开启态）、`_8frame.png`（512×64 横向 8 帧动画表，Multiple 按 64×64 切片），均 PPU 32、7~8 色、1px `#0B0D12` 描边、月光左上，可与 `tile_wastland_wall.png` 四向墙壁直接衔接。

**帧序与播放**：`0` 关闭 → `1` 开 1/4 → `2` 半开 → `3` 开 3/4 → `4` 全开 → `5` 关至 3/4 → `6` 半关 → `7` 将关。开门播 `0→4`，关门播 `4→7→0`，整表循环即往复开合；`down/up` 为门板左右滑开、`left/right` 为门板上下滑开，门框固定不漂移，门洞内透出暖琥珀通道微光。价格与提示文字由 TMP 显示，不烘焙进 PNG。

| 方向后缀 | 门的位置与视角 | 滑开轴 | 状态灯 |
| --- | --- | --- | --- |
| `down` | 上墙段，门面朝下（正面可见） | 左右（x） | 琥珀 `#F2B441` |
| `up` | 下墙段，门面朝上（墙顶盖＋门背面可见） | 左右（x） | 琥珀 `#F2B441` |
| `left` | 右墙段，门面朝左（窄侧面可见） | 上下（y） | 琥珀 `#F2B441` |
| `right` | 左墙段，门面朝右（窄侧面可见） | 上下（y） | 琥珀 `#F2B441` |

### 10.5 户外与室内各区域四向墙瓦片集（已完成，v2.0）

按 §10.4 四向门同一套遮挡规则与左上月光，为户外及全部室内区域各交付一套**四向墙壁边缘瓦片集**：每套 4×4 共 16 格（128×128，32×32/格，PPU 32、Multiple 切片、6~8 色），行 1 北墙（月光顶盖＋可见正面＋地面）、行 2 南墙（地面＋投影＋窄顶盖＋暗背面）、行 3 西墙（顶盖＋5px 东向侧面＋地面）、行 4 东墙（地面＋5px 西向侧面＋顶盖），每向 4 变体（裂纹、缺砖、破损/管线）。由 `docs/art/wastland/process_wall_4dir.py` 统一程序化绘制，色阶与对应地面瓦片、四向门一致。

| 区域 | 文件 | 墙面特征 / 强调色 | 地面色 |
| --- | --- | --- | --- |
| 户外（WT-T08 升级） | `tiles/tile_wastland_wall.png` | 冷灰砖墙＋月光顶盖 / 锈 `#8A5A35` | 柏油 `#4C566A` |
| 便利店 | `tiles/tile_wastland_store_wall_4dir.png` | 骨白瓷砖＋褪色红横条 / `#B82332` | 棋盘 `#6D7378` |
| A 门厅 | `tiles/tile_wastland_lobby_wall_4dir.png` | 冷灰石墙＋黄铜条＋深木护墙 / `#F2B441` | 大理石 `#6D7378` |
| B 储藏室 | `tiles/tile_wastland_storage_wall_4dir.png` | 水泥砖＋木立柱＋黄黑警示条 / `#F2B441` | 水泥 `#4C566A` |
| C 实验区 | `tiles/tile_wastland_lab_wall_4dir.png` | 蓝灰金属板＋青灯带＋毒绿管线 / `#6AD6D8` | 蓝灰 `#4C566A` |
| D 军械库 | `tiles/tile_wastland_armory_wall_4dir.png` | 钢灰装甲板＋铆钉＋警示红条 / `#E8473F` | 钢灰 `#4C566A` |

> 与既有「墙面纹理」瓦片的区别：`tile_wastland_store_wall.png` / `tile_wastland_lobby_wall.png` / `tile_wastland_storage_wall.png` 为纯平面墙贴图，用于大块墙面填充；本表 `_wall_4dir` 为**带顶面/侧面/地面衔接的四向边缘瓦片**，用于房间边界与四向门拼接。

### 10.6 四向封板木板与渐进破坏序列（已完成，v2.1）

对应主规范 FR-17「出怪口木板 0–6 块视觉」，按 §10.4 同一套四向遮挡与左上月光，交付 `down / up / left / right` 四向封窗/封门木板，每向 6 级渐进破坏。每向交付 7 个文件：`board_wastland_<方向>_s0.png` ~ `_s5.png`（64×64 独立单帧）与 `board_wastland_<方向>_6state.png`（384×64 横向 6 帧状态表，Multiple 按 64×64 切片）。均透明底、PPU 32、Center Pivot、5~8 色，1px `#0B0D12` 描边，月光统一左上。

| 状态 | 木板形态（6 块板） | 出怪口进度 |
| --- | --- | --- |
| `s0` | 6 块完整，钉子齐全 | 完全封死 |
| `s1` | 1 块裂纹、1 块缺角 | 轻微受损 |
| `s2` | 1 块断裂、2 块裂纹、1 块缺角，露出窄缝 | 中度受损 |
| `s3` | 2 块整块脱落、1 块断裂，洞口露出约半幅，深处透出毒绿 `#84B94A` 微光 | 半开 |
| `s4` | 仅 2 块残板悬空、1 块断裂，洞口大开 | 即将破坏 |
| `s5` | 全部木板脱落，仅留残钉与地面木屑，洞口全开、毒绿微光最亮 | 完全破坏 |

四向区别：`down` 上墙段正面可见（月光顶盖＋下沿投影）、`up` 下墙段背面可见（窄顶盖＋暗面横撑）、`left/right` 竖直洞口（木板竖排 6 块＋侧向月光顶盖）。由 `docs/art/wastland/process_boards.py` 确定性像素绘制，无需额外 AI 生图；可直接叠放或替换四向门／窗位置，价格与提示文字由 TMP 显示。

### 10.7 男性幸存者三视图（已完成，v2.2）

按 §6.4 模板 G 与 §3.2 角色限定色，交付 `Assets/Art/wastland/characters/char_wastland_survivor_male_3view.png`（144×64，横向 3 帧 48×64，Multiple 按 48×64 切片），左→右依次为**正面 `down` / 右侧 `right` / 背面 `up`**，对应八向索引 0 / 6 / 4；另导出 3 张独立单帧 `char_wastland_survivor_male_{down,right,up}.png`。

- **比例（v2.2 修订）**：统一 **3 头身 Q 版游戏比例**（大头约占身高 1/3、紧凑短躯干、宽肩、短粗腿、加厚大靴与大背包），与 `Assets/Art/P0/Characters/` 占位剪影（16×16 中头 5px / 身 6px / 腿 4px）一致；**禁止 7 头身写实真人比例**。提示词固定加入 `stylized CHIBI game character proportions: exactly 3-head-tall, oversized big head, compact short torso, short sturdy stubby legs, oversized chunky boots, bulky oversized backpack, not realistic human proportions, not 7-head-tall`。真人比例旧版 `raw_01`、少年感 `raw_02` 均作废，采用硬汉版 `raw_03`（`char_wastland_survivor_male_hardboiled_3.png`）。
- **造型（硬汉版）**：方下颌、短寸、浓眉、胡茬与脸颊疤痕、严肃表情；灰蓝破旧夹克＋战术背心＋金属护肩、宽厚肩线、大金属扣皮带、露指手套、前臂绷带、磨损棕色大背包（带卷铺）、厚军靴；**不要可爱少年感 / 日系脸**。无武器、无文字与品牌，便于后续按主规范叠加武器层。
- **像素与色彩**：6 色子集 `#0B0D12` 描边、`#2E3440` 暗部、`#4C566A` 夹克、`#8892A6` 月光轮廓光、`#C98B62` 肤色（限定角色）、`#8A5A35` 背包/皮带/靴；Alpha 仅 0/255，PPU 32、Bottom Center Pivot，三视图脚底基线统一 y=63。
- **光照**：月光统一左上，仅给左上外缘 1px 冷色轮廓光，不烘焙方向性投影；受击闪白由 Shader 实现，不新增颜色。
- 由 `docs/art/wastland/process_survivor_male.py` 从 2K raw 抠底、分三等分降采样、填洞、1px 描边与左上轮廓光生成；`.meta` 已按 PPU 32 / Point / Multiple 48×64 切片配置。

**八向图（v2.3 完成）**：`char_wastland_survivor_male_8dir.png`（384×64，横向 8 帧 48×64，Multiple 按 48×64 切片），固定顺序 `0 down → 1 down_left → 2 left → 3 up_left → 4 up → 5 up_right → 6 right → 7 down_right`。其中 `0/4/6` 复用三视图已验收单帧，`1/2/3/5/7` 由逐方向 2K raw 生成并统一到 6 色、脚底基线 y=63、左上月光轮廓光；同时导出 8 张独立单帧 `char_wastland_survivor_male_<方向>.png`。`up_left` 原图把背包卷铺画到头顶，已在后处理中改回深灰短寸以与其余方向统一。由 `docs/art/wastland/process_survivor_8dir.py` 生成，月光不随方向翻转，不烘焙方向性投影；受击闪白由 Shader 实现。

---

## 11. 变更记录与相关文档

| 版本 | 日期 | 变更 |
| --- | --- | --- |
| v1.0 | 2026-12-25 | 首次建立 Wastland 主题 AI 像素生图规范（90° 正俯视单图旋转方案，16×16/格、PPU 16） |
| v1.1 | 2026-12-25 | **视角改版**：改为「正交方格 + 45°–55° 斜 3/4 俯视 + 八方向图」；新增八向顺序表与镜像光照规则、三面明度阶梯、Bottom Center Pivot 与 Y 排序、八向表尺寸与切片、逐方向生成流程、八向提示词模板 D/G、验收项与故障排查 |
| v1.2 | 2026-12-25 | **像素精度提升**：基础格 16×16 → **32×32，PPU 16 → 32**（1 格仍 = 1 Unity 单位）；车辆单方向 32×32 → **96×64**（斜 3/4 车体横向更宽，比 64×64 多约 50% 有效像素），八向车辆表 → 768×64，角色单帧 → 32×32，建筑 → 128×128；限色上限调整为 32×32 ≤6、64×64 ≤8、96×64 – 128×128 ≤12；降采样加入块主色去噪，提示词核心块加入 `high pixel density, fine crisp 1-pixel details`；明确禁止低清图最近邻放大充数；新增单方向文件命名 `_<方向>` 与 WT-P02a；修正八向表中 `up_left`/`up_right` 的可见侧面描述 |
| v1.3 | 2026-12-25 | **瓦片集落地细化**：瓦片集定为 4×4 共 16 格（128×128，32×32/格，每格 ≤6 色），WT-T02 并入 WT-T01；新增「模型出连续街景而非分格图时按 `process_tileset.py` 逐格裁切修成瓦片」的做法；补充纯洋红底强制要求与深色纹理背景重生成规则（§9） |
| v1.4 | 2026-12-25 | **地面色阶统一与路缘补全**：独立柏油/人行道瓦片各提亮 1 级，统一为「人行道 `#6D7378`、柏油 `#4C566A`、月光顶盖 `#8892A6`、立面 `#2E3440`」6 级色阶；新增反向路缘 WT-T06 与 L 型转角 WT-T07（按斜俯视遮挡关系与左上月光合成，不整图旋转） |
| v1.5 | 2026-12-28 | **便利店室内场景落地**：新增 §10.1 室内场景约定与 8 件资产（WT-IN01~07 + WT-D02 青色光池），室内地板基色比室外柏油亮半级、门口用门槛过渡，月光只从破窗按左上射入、其余靠人工光源；补充高密度小瓷砖降采样易混叠时改用程序化像素绘制的处理经验 |
| v1.6 | 2026-12-28 | **A 门厅室内场景落地**：新增 §10.2 门厅约定与 7 件资产（WT-L01~07：冷灰大理石地砖、石墙＋木护墙板、接待台、长椅、盆栽、告示牌、破损玻璃入口大门）；补充近黑纯色背景的边缘 flood-fill 抠图做法（接待台） |
| v1.7 | 2026-12-28 | **B 储藏室室内场景落地**：新增 §10.3 储藏室约定与 7 件资产（WT-S01~07：水泥地板、水泥砖墙＋木立柱＋警示条、板条箱、铁桶、木托盘、重型仓储货架、步枪购买点）；明确 32×32 道具 6 色上限须在限色阶段严格执行 |
| v1.8 | 2026-12-28 | （已作废）三道区域门与开合动画；按用户要求废弃并清理 |
| v1.9 | 2026-12-28 | **四向门与开合动画**：废弃 v1.8 三道区域门，改为门面朝 `down/up/left/right` 四向通用门，每向含 closed/open 单帧与 512×64 八帧动画表；`down/up` 左右滑开、`left/right` 上下滑开，与四向墙壁瓦片衔接 |
| v2.0 | 2026-12-28 | **户外与室内全区域四向墙瓦片集**：新增 §10.5，交付户外（升级 WT-T08）＋便利店、A 门厅、B 储藏室、C 实验区、D 军械库共 6 套四向墙，每套 4×4 16 格、128×128、PPU 32；与四向门共用遮挡规则与左上月光，由 `process_wall_4dir.py` 统一生成 |
| v2.1 | 2026-12-28 | **四向封板木板与渐进破坏序列**：新增 `boards/` 目录与 §10.6，对应主规范 FR-17 出怪口木板 0–6 块视觉；每向 `s0` 完整 → `s5` 完全破坏共 6 级，交付 64×64 单帧与 384×64 六帧状态表，共 28 个 PNG，由 `process_boards.py` 确定性绘制 |
| v2.2 | 2026-12-29 | **男性幸存者三视图与 Unity 导入修复**：新增 `characters/` 目录与 §10.7，角色设定三视图 48×64/视图（144×64 表，6 色、脚底基线 y=63、左上月光轮廓光），并导出 `down/right/up` 单帧；角色统一 **3 头身 Q 版硬汉比例**（对齐 P0 占位剪影，真人比例 `raw_01`、少年感 `raw_02` 作废，采用硬汉版 `raw_03`）；§4.1 补充三视图规格；§9 补充「瓦片集拖入 Palette 只变成一个瓦片」排查；批量修正全部 Wastland `.meta` 为 PPU 32 / Point / Multiple 切片 |
| v2.3 | 2026-12-29 | **男性幸存者八向图**：逐方向生成 `down_left/left/up_left/up_right/down_right` 5 张 2K raw，与三视图 `down/right/up` 拼成 `char_wastland_survivor_male_8dir.png`（384×64、8×48×64、6 色、脚底 y=63、左上月光）及 8 张独立单帧；§4.1 与 §10.7 补充高精度八向档；修正 `up_left` 头顶误画背包卷铺 |

相关文档：

- `docs/第14组-美术资源清单与制作规范.md`（v0.2，色板、命名前缀与 Sorting Layer 的最终依据）
- `docs/第14组-软件需求说明书-v2.md`（FR-02-01 玩家八方向移动）
- `Assets/Art/P0/README.md`（P0 正俯视占位素材约定，仅作回退参考）
- `docs/art/zombiedoomsday_palette_v0.2.gpl` / `.hex` / `_preview.png`（锁定色板）
- `docs/assets-license.md`（素材登记台账）

---

## 附录 A 自动化预检脚本（可选）

入库前运行，检查尺寸、23 色、半透明像素和按尺寸分级的色数上限；仅依赖 Pillow。已保存为 `docs/art/wastland/check_asset.py`，不放进 `Assets/`。

```python
# 用法: python check_asset.py <png> [<png> ...]
import sys
from PIL import Image

PALETTE = {
    0x0B0D12, 0x1B1F2A, 0x2E3440, 0x4C566A, 0x8892A6, 0xD8DEE9, 0xF2F4F7,
    0x6D7378, 0x4A3324, 0x8A5A35, 0xB98A55, 0xC98B62, 0x8C5A3C, 0x33552B,
    0x6B1824, 0xB82332, 0xE8473F, 0x4F8A3D, 0x84B94A, 0x3D6FB6, 0x6AD6D8,
    0x7A4FB3, 0xF2B441,
}


def color_cap(w, h):
    m = max(w, h)
    if m <= 32:
        return 6
    if m <= 64:
        return 8
    return 12


def check(path):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    errors, colors, bad_alpha = [], set(), 0
    if w % 16 or h % 16:
        errors.append(f"尺寸 {w}x{h} 不是 16 的倍数")
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a not in (0, 255):
                bad_alpha += 1
            elif a == 255:
                rgb = (r << 16) | (g << 8) | b
                colors.add(rgb)
                if rgb not in PALETTE:
                    errors.append(f"({x},{y}) #{rgb:06X} 不在 23 色板")
    if bad_alpha:
        errors.append(f"{bad_alpha} 个半透明像素")
    cap = color_cap(w, h)
    if len(colors) > cap:
        errors.append(f"不透明色数 {len(colors)} > {cap}（{w}x{h} 上限）")
    print(path, f"{w}x{h}", f"colors={len(colors)}/{cap}", "OK" if not errors else "FAIL")
    for e in errors[:10]:
        print("  -", e)
    return not errors


if __name__ == "__main__":
    ok = all(check(p) for p in sys.argv[1:])
    sys.exit(0 if ok else 1)
```
