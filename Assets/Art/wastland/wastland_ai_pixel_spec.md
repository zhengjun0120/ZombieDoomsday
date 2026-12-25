# Wastland AI 像素生图规范

| 项目 | 内容 |
| --- | --- |
| 规范名称 | Wastland AI 像素生图规范 |
| 适用目录 | `Assets/Art/wastland/` |
| 主题关键词 | **俯视角 · 夜间 · 城市 · 末日** |
| 版本 | v1.0 |
| 日期 | 2026-12-25 |
| 适用工具 | Midjourney、Stable Diffusion（SDXL / Flux）、GPT-Image、即梦等文生图模型 + Aseprite 后处理 |
| 上游依据 | `docs/第14组-美术资源清单与制作规范.md`（v0.2）、`Assets/Art/P0/README.md`、`docs/art/zombiedoomsday_palette_v0.2.gpl` |

> **一句话原则**：AI 只负责出「构图与氛围草案」，进入 Unity 的每一张图都必须经过 **抠底 → 整数倍最近邻降采样 → 23 色限色 → 人工清像素** 四道工序，并由美术人工修过像素。模型原图不能直接进场景。

> 与主规范的关系：本规范是主规范 §1.1 四个室内区域之外新增的「废土夜间城市」主题扩展，继承主规范的 16px 网格、PPU 16、23 色板、命名前缀、Unity 导入设置和许可台账规则；只新增夜景用色、打光、AI 生图流程与提示词。两者冲突时以主规范为准，并回头统一。

---

## 1. 速查卡（30 秒上手）

**主风格块 `{STYLE_CORE}`**（每条提示词都以它开头）：

```text
top-down pixel art game asset, bird's-eye view, orthographic camera pitched about 75 degrees downward, not isometric, post-apocalyptic ruined city at night, 16-bit retro pixel style, limited 23-color palette, deep navy #0B0D12 and #1B1F2A shadows, cold blue-gray #2E3440 #4C566A #6D7378 concrete, bone-white #D8DEE9 highlights, warm sodium-amber #F2B441 pools of light, tiny signals of hazard red #E8473F, neon cyan #6AD6D8 and toxic green #84B94A, crisp 1-pixel dark outline #0B0D12, hard pixel edges, chunky pixels, no anti-aliasing, no smooth gradients, low-key night lighting, strong readable silhouette
```

**通用负面块 `{NEGATIVE}`**：

```text
isometric view, 45-degree angle, side view, side-scroller, horizon line, sky, vanishing point, perspective distortion, photorealistic, 3D render, CGI, painterly, watercolor, vector art, flat illustration, smooth gradient, airbrush, anti-aliasing, blurry, bloom, high-resolution detail, noise, text, letters, numbers, watermark, signature, logo, brand name, UI frame, border, bright daylight, sunrise, pure black #000000, pure white #FFFFFF, oversaturated colors
```

**三个必须记住的数字**：

| 项目 | 数值 |
| --- | --- |
| 基础格 | `16×16 px = 1 Unity 单位`，所有成品尺寸为 16 的倍数 |
| 色板 | 锁定 v0.2 的 **23 色**，成品不得出现表外颜色 |
| 单素材限色 | 16×16 ≤ **4 色**（含描边），32×32 ≤ 6 色，64×64 ≤ 8 色 |

---

## 2. 主题拆解：四个关键词怎么落到画面

| 关键词 | 必须做到 | 禁止出现 |
| --- | --- | --- |
| **俯视角** | 正交俯视，俯角约 75°–80°；画面以顶面为主，墙体/建筑/车辆只露 ≤1/4 高度的正面或侧面来交代厚度；屏幕上方 = 北；物件落在 16px 网格上 | 等距 45°（isometric）、斜 45° 透视、侧视、横版视角、地平线、天空、消失点 |
| **夜间** | 低照度夜景：冷色底 + 暖色光池 + 少量霓虹/警示点；每个光源都有载体（灯头、窗、霓虹管、车灯、屏幕）；暗部占画面 55% 以上 | 白天日光、均匀亮场、整图压成纯黑、没有来源的大面积辉光、半透明羽化光晕 |
| **城市** | 可识别的城市构件：柏油路、斑马线、路缘、人行道、路灯、红绿灯、废弃车辆、店面、楼房、招牌框架、市政设施；街道横平竖直、与网格对齐 | 真实品牌与商标、可读文字与真实车牌、照片素材、杂乱无结构的元素堆砌 |
| **末日** | 三层衰败线索：结构破损（破窗/裂缝/坍塌）+ 自然侵蚀（锈/杂草/积水）+ 人类撤离痕迹（路障/木板/垃圾/涂鸦色块）；保留少量「还亮着的人工光」制造反差；轻度卡通暴力 | 写实血腥、断肢残骸、恐怖猎奇、现实灾难或疫情指涉、真实宗教/政治符号 |

**四关键词合成自检**：把成品缩成纯黑白剪影，仍能看出「这是从上往下看的夜间废墟城市一角」，才算合格。

---

## 3. 色板规范（锁定 23 色）

### 3.1 原则

- 只使用主规范 v0.2 的 23 色（`docs/art/zombiedoomsday_palette_v0.2.gpl` / `.hex`），**不新增颜色**。
- 确需新增色（例如某种霓虹色反复吸附失败）时，走主规范变更流程：同步更新主规范 §2.2 与 `docs/art/` 下的调色板文件，再回写本规范；不得只在本目录私自加色。
- 禁止纯黑 `#000000`、纯白 `#FFFFFF` 以及 23 色之外的任何中间色、半透明过渡色。

### 3.2 23 色在 Wastland 夜景中的分工

| 色值 | 主规范名称 | Wastland 夜景用途 | 常用度 |
| --- | --- | --- | --- |
| `#0B0D12` | 描边/最深色 | 所有外轮廓、门洞/窗洞、最深阴影 | 必用 |
| `#1B1F2A` | 阴影/深底 | 未受光地面、屋顶暗面、暗区底色 | 必用 |
| `#2E3440` | 深灰 | 墙体侧面、暗部柏油、车辆暗面 | 必用 |
| `#4C566A` | 中灰 | 柏油路主色、人行道暗部、冷调中间调 | 必用 |
| `#6D7378` | 混凝土/尘土 | 受月光的混凝土、路缘、人行道、瓦砾亮面 | 常用 |
| `#8892A6` | 浅灰 | 金属高光、月光边缘、窗框/护栏 | 常用 |
| `#D8DEE9` | 骨白/正文 | 月照最亮面、薄雾、灯罩高光 | 少用 |
| `#F2F4F7` | 高光/白 | 灯芯、积水强反光、枪口/特效（单像素级） | 点缀 |
| `#3D6FB6` | 实验蓝 | 夜空反光、深色玻璃、蓝色招牌底 | 少用 |
| `#6AD6D8` | 科技青 | 青色霓虹、月光轮廓光、电子屏、积水青色反光 | 点缀 |
| `#7A4FB3` | 警示紫 | 紫色霓虹、远处招牌、污染雾气过渡 | 点缀 |
| `#F2B441` | 分数金 | 钠灯/路灯暖光、亮窗、光池主色、可交互高亮 | 必用（暖光） |
| `#B98A55` | 浅木 | 暖光外圈过渡、受光墙面、纸箱 | 常用 |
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
| 暗部基底 | `#0B0D12` `#1B1F2A` `#2E3440` | 55%–65% | 描边、暗区、阴影面、墙体侧面 |
| 冷调中间调 | `#4C566A` `#6D7378` `#8892A6` | 25%–35% | 路面、人行道、受月光混凝土与金属 |
| 暖光/受光面 | `#F2B441` `#B98A55` `#8A5A35` `#4A3324` | 8%–12% | 路灯、窗光、光池及受光材质 |
| 发光点缀 | `#E8473F` `#6AD6D8` `#7A4FB3` `#84B94A` `#F2F4F7` `#3D6FB6` | ≤5% | 霓虹、警示、屏幕、反光；高饱和只允许出现在这里 |

### 3.4 光照规则

1. **夜景 ≠ 白天调暗**：先定暗部（`#0B0D12`–`#2E3440`），再放光池，最后点霓虹；亮色合计不超过画面 15%。
2. **光必须有载体**：灯头、窗、霓虹管、车灯、火堆、应急灯、屏幕；不允许「地面凭空发亮」。
3. **光池画法**：落在可通行地面上，用 2–4 级色阶画成同心阶梯块或 2×2 有序抖动（外圈 `#B98A55` → 核心 `#F2B441`），直径 5–9 格；边界禁止羽化、半透明、模糊。光池建议做成独立贴花，不烘进地面瓦片。
4. **月光统一来自左上（NW）**：只给静态环境瓦片和建筑顶面画 1px 冷色受光边（`#8892A6` / `#6AD6D8`）。
5. **可旋转物件不烘焙方向性阴影**：车辆、角色、掉落物只保留自身 1px 轮廓光和受光高光，避免旋转后光影穿帮（与 P0 约定一致）。
6. **功能光色不要混用**：红 = 封锁/危险，青 = 科技/设施/门禁，绿 = 出怪/毒，金 = 可购买/分数。
7. **不压黑可玩区域**：主可玩地面明度保持在 `#2E3440`–`#4C566A`，只有角落和不可达区域压到 `#1B1F2A`；角色必须在任何地面上都能看清。
8. 玻璃、积水、金属只用 1–2px 断续高光，不做渐变。

---

## 4. 尺寸、朝向与像素规范

### 4.1 尺寸与资产规格

| 类别 | 成品尺寸 | 建议生成尺寸 | 降采样 | 命名示例 | 说明 |
| --- | --- | --- | --- | --- | --- |
| 地面/墙体瓦片 | 16×16 / 格 | 1024×1024（8×8 图集） | ÷8 → 128×128 后切 16×16 | `tile_wastland.png` | 汇成一张 tileset，Multiple 切片 |
| 小道具 | 16×16 | 1024×1024 | ÷64 或 ÷32 | `prop_wastland_trashcan.png` | 垃圾桶、消防栓、交通锥等 |
| 高道具 | 16×32 | 768×1024 或 1024×1024 | ÷32 | `prop_wastland_streetlamp.png` | 路灯、红绿灯、售货机、电话亭 |
| 中型道具/车辆 | 32×32 | 1024×1024 | ÷32 | `prop_wastland_wreck_car.png` | 轿车、路障堆、瓦砾堆 |
| 宽道具 | 32×16 / 48×32 / 64×32 | 1024×512 或 1024×1024 | 整数倍 | `prop_wastland_bus_stop.png` | 公交站、围栏、公交/卡车 |
| 建筑 | 64×64 / 64×48 | 1024×1024 | ÷16 | `prop_wastland_building_block.png` | 可拆成屋顶 + 立面条 |
| 光池/地面贴花 | 16×16、32×16、48×48、64×64 | 1024×1024 | ÷16 | `decal_wastland_lightpool_warm.png` | 低对比、透明底、不抢角色 |
| 概念氛围图 | 不限制（展示用） | 1536×864（16:9） | ÷4 展示 | `docs/art/wastland/refs/` | 只用于定调，不裁进游戏 |
| 角色/僵尸（如需） | 16×16 / 帧 | 1024×1024 | ÷64 | `zmb_normal_walk_down.png` | 沿用主规范四向与帧数 |

所有成品尺寸必须是 16 的整数倍；不得出现 20×20、36×36 这类尺寸，也不靠整图非整数缩放假装像素风。

### 4.2 朝向与 Pivot

| 项目 | 约定 |
| --- | --- |
| 地图朝向 | 屏幕上方 = 北；街道、建筑、墙体横平竖直对齐网格 |
| 静态道具/建筑 | 按地图朝向绘制，不旋转；Pivot = Bottom Center（落地底边中心） |
| 可旋转物件（车辆、可拾取物、角色） | 车头/正面朝上（+Y）；Pivot = Center，由程序旋转 |
| 瓦片 | Pivot = Center |
| 贴花/光池/特效 | Pivot = Center |
| 方向性阴影 | 静态环境可烘焙左上月光；可旋转物件一律不烘焙 |

### 4.3 像素级红线

- 禁止抗锯齿、羽化、半透明灰边；Alpha 只有 0 和 255。
- 1px 深色外描边 `#0B0D12`，只描外轮廓；内部结构线可用同一暗色但允许断开，不描满。
- 线条横平竖直或 1px 阶梯；不出现 2px 粗细不一的「毛线」。
- 删除孤立单像素噪点；每个像素都要为剪影、受光或材质服务。
- 16×16 资产先过剪影测试（纯黑轮廓仍可辨）再上色，细节删到 4 色能读为止；不要往 16×16 里塞招牌、文字、复杂机械结构。
- 不把多张模型图拼成一张成品；拼接处像素密度和描边必然不一致。

### 4.4 夜景可读性层级

| 层级 | 内容 | 明度/对比要求 |
| --- | --- | --- |
| 地面 | 柏油、人行道、贴花 | 对比最低；主色 `#4C566A`/`#6D7378`，贴花与地面色差 ≤1 级 |
| 墙体/不可通行 | 墙顶、墙侧、围栏、建筑 | 与地面至少 2 级明度差，或 1px 描边 + 顶面/侧面高度差 |
| 掩体/道具 | 车辆、路障、售货机 | 顶面受光 + 1px 描边，外轮廓可辨 |
| 可交互/设施 | 门、出怪口、购买点、机关 | 发光或高饱和点缀（≤5% 画面），并预留 1 格空位给 TMP 文字/图标 |
| 角色/僵尸 | 玩家、僵尸 | 全画面最高对比：亮色主体 + 深底描边 + 1px 轮廓光，夜景下同样可辨 |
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
3. 准备参考图三件套：v0.2 调色板预览图、P0 瓦片/角色素材、本批第一张通过验收的样图。
4. 打开生成记录表（见 §7.3），记录工具、模型、seed、prompt 版本、后处理人。

### Step 1 定调（概念图）

- 先生成 2–3 张 16:9 概念图，只用来确认「光位、主色占比、街景密度、破损程度」，选 1 张作本批参考图。
- 概念图不裁切进游戏；不放角色和 UI，避免模型把人物比例和界面一起画进去。

### Step 2 生成资产

- **单体素材**：一图一物，主体居中占画面 60%–75%，纯洋红底 `#FF00FF`，无地面、无投影、无边框。
- **瓦片集**：一张图只放同尺寸同类的 8×8 瓦片，格子对齐无间距，每格铺满；不混入道具和角色。
- 画面内需要文字、价格、品牌的位置留空或只画抽象色块。
- 每个资产至少出 2–3 个候选，先看视角和剪影，再看细节。

### Step 3 抠底与降采样

1. **抠底**：按 `#FF00FF` 容差（≤8%）抠成透明，先清掉洋红溢色和残留投影，Alpha 二值化为 0/255。
2. **降采样**：最近邻（Nearest Neighbor），只用整数倍：1024→64（÷16）、1024→32（÷32）、1024→128 后切 8×8 个 16×16（÷8）。
3. 禁止 Bilinear / Bicubic / Lanczos；禁止先缩小再让模型补细节。

```text
Aseprite：Sprite > Sprite Size...，Interpolation 选 Nearest-neighbor，输入目标尺寸
ImageMagick：magick raw.png -filter point -resize 64x64 out.png
```

### Step 4 限色与清像素

1. Aseprite：`Sprite > Color Mode > Indexed`，使用 v0.2 色板，Dithering 选 **None**（只有大面积光池允许 ≤10% 的 2×2 有序抖动）。
2. 表外颜色逐个吸附到最近色；吸附后并色过度的地方手工补回中间调。
3. 清像素：删孤立噪点 → 拉直 1px 线 → 外轮廓统一 `#0B0D12` → 去掉灰边和半透明像素 → 对齐 16px 网格与底边基线。
4. 用黑白剪影检查轮廓；删到 16×16 ≤4 色、32×32 ≤6 色、64×64 ≤8 色仍能读。
5. 超过 64×32 的建筑/车辆拆成可复用部件（车体 32×32 + 灯/掩体 16×16），不要硬缩。

### Step 5 入库

1. 按 §7 命名并放进 `Assets/Art/wastland/` 对应子目录。
2. Unity 导入设置（与主规范一致，`.meta` 随 PNG 一起提交）：

| 设置项 | 值 |
| --- | --- |
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Single（单图）/ Multiple（tileset、sheet） |
| Pixels Per Unit | 16 |
| Filter Mode | Point (no filter) |
| Compression | None |
| Generate Mip Maps | 关 |
| sRGB (Color Texture) | 开 |
| Alpha Is Transparency | 开 |
| Wrap Mode | Clamp |
| Max Size | 2048 |
| Read/Write | 关 |
| Mesh Type | Full Rect |

3. 排序沿用主规范：地面瓦片 -10、贴花/光池 -5、场景道具 0、门/出怪口/可拾取 5、角色 10、武器覆盖层 15、特效 20、世界提示 25。
4. 确认 Git LFS 接管 PNG；在 `docs/assets-license.md` 登记（写清：AI 辅助生成、工具与模型、人工像素重绘/修正说明、制作人、日期）。

### Step 6 验收

逐项过 §8 清单，并用附录 A 脚本预检颜色、尺寸和半透明像素；不通过不进场景。

---

## 6. 提示词规范

### 6.1 写法五条

1. **风格块永远放最前**，主体描述放中间，负面要求单独放负面字段（MJ 用 `--no`，对话式模型写成「不要……」）。
2. 英文为主（模型对英文像素风词更稳），中文只作辅助说明；一条提示词只描述一个资产。
3. 一次只改一个变量（视角 / 光位 / 主体 / 材质），改完对比 2–3 张再决定保留。
4. 同一批资产固定参考图和 seed；连续 3 次不合格就换参考图或换模板，不要靠堆词。
5. 模板里的 `{ }` 是占位符，替换成 §6.5 词库里的具体词。

### 6.2 风格核心块

英文版见 §1 的 `{STYLE_CORE}`。中文对照（给对话式模型或人工核对用）：

> 俯视角像素风游戏素材，鸟瞰正交视角，镜头向下约 75°，非等距视角；末日废墟城市夜景；16-bit 复古像素风；限定 23 色：深海军蓝 `#0B0D12`/`#1B1F2A` 阴影、冷蓝灰 `#2E3440`/`#4C566A`/`#6D7378` 混凝土、骨白 `#D8DEE9` 高光、暖钠灯琥珀 `#F2B441` 光池、少量警示红 `#E8473F`、霓虹青 `#6AD6D8`、毒绿 `#84B94A`；1px 深色描边 `#0B0D12`，硬边像素，大颗粒像素，无抗锯齿，无平滑渐变，低调夜景光，剪影清晰可读。

### 6.3 通用负面块

英文版见 §1 的 `{NEGATIVE}`。按需追加：

| 场景 | 追加负面词（EN） |
| --- | --- |
| 单体道具/车辆/贴花 | `isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no drop shadow, no frame`（放正面要求里，负面加 `ground, floor, shadow, pedestal, frame`） |
| 瓦片集 | `props, characters, perspective, gaps, grid lines, borders` |
| 概念图 | `characters, UI, HUD, text, logo, cut-off edges` |
| 角色 | `side view, back view, extra limbs, head turned` |

### 6.4 分类型提示词模板

**A. 瓦片集（地面/墙体，16×16/格，最终汇入 `tile_wastland.png`）**

```text
{STYLE_CORE}
top-down street ground tile sheet, 8 columns by 8 rows on a strict square grid, each cell is a separate seamless top-down ground tile filling its cell edge to edge: cracked asphalt, faded crosswalk stripes, broken sidewalk slabs, concrete curb, shallow puddle reflecting amber streetlight, metal manhole cover, scattered rubble, dead weeds in cracks; flat even ambient light, tiles repeat cleanly side by side, no gaps, no grid lines, no props, no characters, no text
```

要点：生成 1024×1024 → 最近邻 ÷8 到 128×128 → 切成 64 格挑 12–24 格可用；每格 ≤4 色；相邻格拼接不出现明显接缝。

**B. 建筑（屋顶 + ≤1/4 高度立面，64×64 / 64×48）**

```text
{STYLE_CORE}
top-down view of one ruined city building block, flat tar roof with a water tank, air-conditioner units, broken skylight and rubble, narrow front wall strip at the bottom showing dark broken windows, a doorway and blank signboard shapes without readable text, cold moonlight on roof edges, one warm amber window still lit, isolated on a flat solid magenta background #FF00FF, no ground, no cast shadow, no frame
```

要点：立面只露底部一条来交代高度；窗户只画暗洞或暖色亮格，不画室内透视；招牌留空。

**C. 街道道具（16×16 / 16×32 / 32×16 / 48×32）**

```text
{STYLE_CORE}
single top-down pixel art sprite, {OBJECT}, centered, seen from above at 75 degrees, strong readable silhouette, 1px dark outline, {LIGHT_DETAIL}, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no border
```

- `{OBJECT}` 示例：`broken street lamp with an amber emissive lamp head`、`boarded-up vending machine with a dim cyan screen`、`police barricade with faded hazard stripes`、`rusted fire hydrant`、`trash can overflowing with garbage bags`
- `{LIGHT_DETAIL}` 示例：`amber glow on its upper edge`、`faint cyan screen light on the front`、`dull rust patches in brown`
- 路灯/售货机的**地面光池不要画进 sprite**，用独立贴花 `decal_wastland_lightpool_*.png` 叠加。

**D. 废弃车辆（车头朝上，32×32 / 48×32）**

```text
{STYLE_CORE}
single top-down pixel art sprite of a wrecked sedan, front facing up, seen from directly above, weathered slate-gray body with brown rust patches, shattered windows, one door left open, faded hazard stripe on the roof, flattened tires, isolated on flat solid magenta background #FF00FF, no ground, no cast shadow, no border
```

要点：车头朝 +Y；不烘焙方向性阴影；顶面留 1–2 处 1px 高光交代金属；不做真实车标和车牌。

**E. 地面贴花 / 光池（16×16 – 64×64）**

```text
{STYLE_CORE}
top-down pixel art ground decal: {DECAL}, flat on the ground, no thickness, centered, low contrast, isolated on flat solid magenta background #FF00FF, no frame
```

- `{DECAL}` 示例：`zigzag road cracks`、`irregular puddle reflecting amber and cyan light in 2-pixel blocks`、`scattered paper scraps and dust`、`stylized dark blood stain, not gory`
- 光池专用：`soft-edged amber light pool made of 3 hard color steps, stepped edge, no gradient, no blur, centered on transparent-like flat magenta background`，成品只允许 3 色 + 透明，边缘用阶梯/2×2 抖动。

**F. 概念氛围图（16:9，仅参考）**

```text
top-down pixel art key art, 16:9, night view of an abandoned city street block after the apocalypse, cracked asphalt avenue with faded crosswalk, rusted wrecked cars, boarded-up storefronts, a few street lamps still glowing warm amber, one cyan neon sign shape without readable letters, red hazard barriers, cold moonlight from top-left, low-key lighting, deep navy shadows, limited 23-color palette, crisp pixels, no characters, no UI, no text
```

**G. 角色/僵尸夜间版（可选，沿用主规范四向与帧数）**

```text
{STYLE_CORE}
top-down pixel art character sprite, {CHARACTER}, facing up, centered, 16x16-grid proportions, 1px dark outline, cold cyan rim light on the upper-left edges, faint warm bounce light on the lower-right edges, no ground, no cast shadow, isolated on flat solid magenta background #FF00FF
```

要点：只加 1px 冷色轮廓光与轻微暖色反光，不整体压暗角色（可读性优先）；四向、帧数、镜像规则照主规范 §2.3。

**H. 图标（32×32，HUD/地图/购买点可选）**

```text
flat pixel art icon, 32x32, {OBJECT}, limited 8-color night palette, 1px dark outline #0B0D12, centered, isolated on flat solid magenta background #FF00FF, no text, no frame
```

### 6.5 可拼接词库

| 类别 | 英文词 | 中文 |
| --- | --- | --- |
| 视角 | `top-down view`, `bird's-eye view`, `orthographic view`, `seen from directly above`, `75-degree downward pitch` | 俯视、鸟瞰、正交、正上方、约 75° 俯角 |
| 街道 | `cracked asphalt`, `faded crosswalk`, `broken sidewalk`, `concrete curb`, `manhole cover`, `storm drain`, `puddle`, `scattered rubble`, `dead weeds`, `garbage bags`, `wrecked sedan`, `overturned bus`, `barricade`, `chain-link fence`, `traffic cone`, `fire hydrant`, `street lamp`, `traffic light`, `bus stop shelter`, `vending machine`, `phone booth`, `power pole`, `sagging power lines` | 裂纹柏油、褪色斑马线、破损人行道、路缘、井盖、雨水口、积水、瓦砾、枯草、垃圾袋、废弃轿车、翻倒公交、路障、铁丝网、交通锥、消防栓、路灯、红绿灯、公交站、售货机、电话亭、电线杆、垂落电线 |
| 建筑 | `ruined apartment block`, `boarded-up storefront`, `shattered glass`, `flat tar roof`, `water tank`, `air-conditioner unit`, `broken skylight`, `fire escape`, `ventilation duct`, `blank signboard frame`, `brick wall`, `cracked plaster`, `dark window`, `emergency light` | 废弃公寓、封板店面、碎玻璃、沥青平屋顶、水塔、空调外机、破天窗、消防梯、通风管、空白招牌框、砖墙、裂灰泥、暗窗、应急灯 |
| 光源 | `warm sodium street lamp`, `amber pool of light`, `cold moonlight`, `cyan neon tube`, `flickering red hazard light`, `toxic green glow`, `distant fire glow`, `car headlight beam`, `dim window light`, `emergency exit light` | 暖钠灯、琥珀光池、冷月光、青霓虹管、红警示灯、毒绿发光、远处火光、车灯、暗窗光、应急出口灯 |
| 氛围 | `night`, `low-key lighting`, `deep navy shadows`, `thin haze`, `damp ground`, `wet reflections`, `power outage`, `silent abandoned street`, `overgrown`, `end-of-the-world mood` | 夜、低调光、深蓝阴影、薄雾、潮湿地面、湿反光、停电、死寂街道、杂草丛生、末世氛围 |
| 破损等级 | `slightly worn` / `damaged` / `heavily ruined` / `collapsed` | 轻微磨损 / 破损 / 重度损毁 / 坍塌 |

### 6.6 参数与工具差异

| 工具类型 | 建议参数 | 说明 |
| --- | --- | --- |
| Midjourney（v6/v7） | `--ar 1:1 --style raw --stylize 50`，负面词用 `--no isometric, text, logo, ...` | 单体/瓦片 1:1，概念图 `--ar 16:9`；`--sref` 只引用本批通过的样图 |
| Stable Diffusion / ComfyUI（SDXL / Flux） | CFG 5.0–7.0，Steps 24–36，采样 DPM++ 2M Karras 或 Euler，img2img / 参考强度 0.4–0.65 | 像素风 LoRA 可用，但许可证必须可商用并登记；同批固定 checkpoint + LoRA + seed |
| 对话式生图（GPT-Image / 即梦 / 豆包等） | 直接贴完整 `{STYLE_CORE}` + 主体描述 + 「不要……」清单 | 明确要求「1:1、单物件居中、纯洋红底、无投影」；不依赖工具自带「像素化」滤镜 |
| 生成分辨率 | 单体/图集 1024×1024；宽道具 1024×512；概念图 1536×864 或 1024×576 | 不低于 768，不用 2048 以上（降采样后无差别，只浪费时间） |
| 降采样 | 最近邻，整数倍 | 1024→64/32/16 或 →128 后切瓦片 |
| Seed | 每个资产记录 seed；同批资产用同一 seed 段 | 记录在 §7.3 生成记录表，便于复现和微调 |

### 6.7 迭代策略

- 先构图（视角、剪影）→ 再光位（暗部/光池/点缀占比）→ 最后细节（锈、裂缝、垃圾）。
- 每次只改一个变量，出 2–3 张对比；不要一次把 prompt 改得面目全非。
- 模型免费重画比人手工抠一个错误视角更便宜：视角不对就重生成，不要硬修。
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
    tile_wastland.png            16×16 切片 tileset（Multiple）
  props/
    prop_wastland_*.png          道具、车辆、建筑（16 的倍数尺寸）
  decals/
    decal_wastland_*.png         光池、裂缝、血迹、纸张、积水贴花

docs/art/wastland/
  refs/                          本批参考图、定调概念图
  raw/                           模型原始输出（≥1024，永不直接引用）
  prompts_log.md                 生成记录表（见 §7.3）
```

### 7.2 命名

沿用主规范 §3.2 的前缀与全小写 snake_case：

| 前缀 | 含义 | 示例 |
| --- | --- | --- |
| `tile_` | 区域瓦片集 | `tile_wastland.png` |
| `prop_` | 场景道具、车辆、建筑 | `prop_wastland_streetlamp.png`、`prop_wastland_wreck_car.png` |
| `decal_` | 地面贴花、光池 | `decal_wastland_lightpool_warm.png`、`decal_wastland_crack.png` |
| `vfx_` | 特效（如需） | `vfx_wastland_spark.png` |
| `ui_` | 图标（如需） | `ui_wastland_icon_lamp.png` |

- 区域标识统一用 `wastland`（与目录名一致），不要混用 `wasteland` / `wtl` 等别名。
- 文件名不带空格、中文、帧序号；tileset 切片名由 Unity 自动生成 `_0`、`_1`。
- 原型/草稿放 `docs/art/wastland/raw/`，命名加 `_draft`，不抢正式文件名。

### 7.3 AI 生成记录表模板

文件：`docs/art/wastland/prompts_log.md`。每张入库素材至少一行；`raw/` 下的原始文件按「成品名_raw_序号.png」命名。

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

**像素与色板**

- [ ] 成品尺寸为 16 的整数倍；瓦片为 16×16；PPU 16。
- [ ] 所有不透明像素都在 23 色板内（附录 A 脚本通过）。
- [ ] Alpha 只有 0/255，无半透明灰边、无抗锯齿残留、无洋红溢色。
- [ ] 外轮廓为 1px `#0B0D12`；无孤立噪点、无粗细不匀的毛线。
- [ ] 16×16 ≤4 色、32×32 ≤6 色、64×64 ≤8 色；画面亮色合计 ≤15%。

**引擎入库**

- [ ] 命名、目录符合 §7；文件放 `Assets/Art/wastland/` 对应子目录。
- [ ] PNG 与 `.meta` 一并提交；Filter Point、Compression None、Mip Maps 关、Alpha Is Transparency 开。
- [ ] Pivot 与排序符合 §4.2 与 §5 Step 5。
- [ ] Git LFS 已接管；`docs/assets-license.md` 与 `prompts_log.md` 已登记。

**场景可读性**

- [ ] 1× 缩放下（不放大）能分辨地面、墙体、掩体、可交互物、角色和子弹。
- [ ] 地面没有被整体压黑：可玩区明度在 `#2E3440`–`#4C566A`，角色在所有地面上都清晰。
- [ ] 光池有载体、边界为硬边阶梯；光池中心直径 5–9 格，每屏 3–5 个。
- [ ] 可旋转物件的旋转测试通过，没有跟着转的方向性阴影。
- [ ] 与现有四区素材并排无违和（同一套描边和像素密度）。

---

## 9. 常见问题与修正

| 症状 | 原因 | 修正 |
| --- | --- | --- |
| 出等距 45° / 斜视角 | 模型把 top-down 理解成 isometric | 强化 `orthographic, seen from directly above, 75-degree downward pitch, not isometric`；负面加 `isometric, 45-degree`；参考图换成 P0 瓦片 |
| 像高清插画或矢量画 | 像素密度不统一、没走降采样 | 必须最近邻降采样 + Indexed 限色；追加 `chunky pixels, 16-bit, limited color palette` |
| 边缘发灰、半透明 | 抗锯齿像素残留 | Alpha 二值化，删半透明像素，用 `#0B0D12` 1px 描边覆盖边缘 |
| 底色抠不干净 | 背景有渐变、投影或洋红溢色 | 重生成时强调 `flat solid magenta background #FF00FF, no gradient, no shadow`；抠底容差 ≤8%，边缘手清 |
| 画面里出现文字/招牌/品牌 | 模型默认加细节 | 负面加 `text, letters, logo, brand`；招牌留空或只画抽象色块 |
| 夜景发白像黄昏/白天 | 光比不够、暖光过多 | 暗部压到 `#1B1F2A`/`#2E3440`，暖光控制在 10%，加 `low-key lighting, night, deep navy shadows` |
| 16×16 糊成一团 | 细节太多、色数太多 | 降采样后人工删细节、保剪影；强制 ≤4 色；先黑白剪影测试 |
| 颜色像但不在色板 | 模型自创中间色 | Indexed 模式强制吸附；并色过度处手工补色；不得新增色 |
| 生成尺寸不是 16 倍数 | 画布设错 | 成品只用 16 的倍数；生成尺寸用 1024/512 等 2 的幂再整除 |
| 车辆/角色旋转后光影穿帮 | 烘焙了方向性阴影 | 可旋转物件不画投影，只留 1px 轮廓光和顶面高光 |

---

## 10. 首批推荐生成清单（建议 P1 先出）

| 编号 | 成品文件 | 内容 | 成品尺寸 | 优先级 | 提示词要点 |
| --- | --- | --- | --- | --- | --- |
| WT-T01 | `tile_wastland.png` | 柏油路 ×2（干净/裂纹）、斑马线/停止线、人行道 ×2、路缘过渡、墙顶/墙侧/转角 | 16×16/格 | P1 | 模板 A；每格 ≤4 色，对比压低 |
| WT-T02 | `tile_wastland.png` | 井盖、瓦砾、裂缝杂草、积水反光 | 16×16/格 | P2 | 模板 A；积水只用 1–2px 青/金反光 |
| WT-D01 | `decal_wastland_lightpool_warm.png` | 暖色路灯/窗光光池（3 色硬边阶梯） | 48×48 / 64×64 | P1 | 模板 E 光池变体；边缘阶梯或 2×2 抖动 |
| WT-D02 | `decal_wastland_lightpool_cyan.png` | 青色霓虹/屏幕光池 | 48×48 | P2 | 模板 E；只作点缀，覆盖率 ≤5% |
| WT-P01 | `prop_wastland_streetlamp.png` | 路灯（灯头 `#F2B441` 自发光，不含地面光池） | 16×32 | P1 | 模板 C；`amber emissive lamp head` |
| WT-P02 | `prop_wastland_wreck_car.png` | 废弃轿车（车头朝上） | 32×32 | P1 | 模板 D；锈斑 `#8A5A35`/`#4A3324` |
| WT-P03 | `prop_wastland_barricade.png` | 路障/封锁栏（褪色警示条） | 32×16 | P1 | 模板 C；`faded hazard stripes` |
| WT-P04 | `prop_wastland_trashcan.png` | 溢出的垃圾桶 + 垃圾袋 | 16×16 | P2 | 模板 C；16×16 剪影优先 |
| WT-P05 | `prop_wastland_hydrant.png` | 锈蚀消防栓 | 16×16 | P2 | 模板 C；`rusted`，少量暗红 |
| WT-P06 | `prop_wastland_vending.png` | 封板售货机（微亮青色屏幕） | 16×32 | P2 | 模板 C；`dim cyan screen` |
| WT-P07 | `prop_wastland_traffic_light.png` | 熄灭的红绿灯（单颗红灯仍亮） | 16×32 | P2 | 模板 C；`one red light still on` |
| WT-P08 | `prop_wastland_bus_stop.png` | 公交站亭（碎玻璃 + 空白广告框） | 48×32 | P2 | 模板 C；广告框留空，不烘焙文字 |
| WT-P09 | `prop_wastland_rubble_pile.png` | 瓦砾/混凝土碎块堆 | 32×32 | P2 | 模板 C；混凝土 `#6D7378`/`#8892A6` |
| WT-P10 | `prop_wastland_building_block.png` | 废弃街区楼（屋顶 + 底部立面条） | 64×48 或 64×64 | P2 | 模板 B；立面 ≤1/4 高度，招牌留空 |
| WT-D03 | `decal_wastland_crack.png` | 路面裂纹 | 32×16 | P2 | 模板 E；≤2 色，与地面色差 ≤1 级 |
| WT-D04 | `decal_wastland_blood.png` | 风格化暗色血迹 | 16×16 | P2 | 模板 E；`not gory`，`#6B1824`/`#B82332` |
| WT-D05 | `decal_wastland_puddle.png` | 积水贴花（青/金反光） | 32×16 | P2 | 模板 E；1–2px 断续高光 |

> 角色/僵尸、门、出怪口、可交互设施仍按主规范四区清单与帧数执行；若 Wastland 需要独立主题的上述资源，再单独追加清单，不混进本表。

---

## 11. 变更记录与相关文档

| 版本 | 日期 | 变更 |
| --- | --- | --- |
| v1.0 | 2026-12-25 | 首次建立 Wastland 主题 AI 像素生图规范：四关键词落地规则、夜景 16 色工作集与打光规则、尺寸/朝向/可读性约定、六步生图流水线、提示词模板与词库、目录与记录表、验收清单、首批资产清单 |

相关文档：

- `docs/第14组-美术资源清单与制作规范.md`（v0.2，技术基线与命名前缀的最终依据）
- `Assets/Art/P0/README.md`（占位素材约定：朝上绘制、Center Pivot、不烘焙方向性阴影）
- `docs/art/zombiedoomsday_palette_v0.2.gpl` / `.hex` / `_preview.png`（锁定色板）
- `docs/assets-license.md`（素材登记台账）

---

## 附录 A 自动化预检脚本（可选）

入库前运行，检查尺寸、23 色、半透明像素和单素材色数；仅依赖 Pillow。建议保存为 `docs/art/wastland/check_asset.py`，不放进 `Assets/`。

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
    if len(colors) > 8:
        errors.append(f"不透明色数 {len(colors)} > 8（单素材上限）")
    print(path, f"{w}x{h}", f"colors={len(colors)}", "OK" if not errors else "FAIL")
    for e in errors[:10]:
        print("  -", e)
    return not errors

if __name__ == "__main__":
    ok = all(check(p) for p in sys.argv[1:])
    sys.exit(0 if ok else 1)
```
