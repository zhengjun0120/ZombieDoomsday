# UI 系统设计说明

> 版本：v1（2026-12-25）· 工程：ZombieDoomsday（Unity 2022.3.62f3c1）
> 范围：游戏主界面、游戏内 HUD、ESC 暂停菜单，以及为后续特效预留的表现层架构。
> 相关配置：`Assets/Configs/HudTextConfig.asset`（HUD Text Panel，60 条文案模板）；设计文档 `docs/Config游戏数值说明.md` 第 13 节同步。

## 1. 设计目标

| 目标 | 落地方式 |
| --- | --- |
| 新布局：左血条+子弹数、中第X天/间歇提示、右金币+得分 | `CombatHudView` 运行时按锚点构建布局（1920×1080 参考分辨率） |
| 后期可加特效：受击血条变红、回复绿色发光、得分/金币字体震动、血条伸缩变化 | 表现数据与渲染分离：`HealthBarAnimator`（纯规则）+ `HealthBarView`（多层渲染）+ `UiTextShake`（曲线公式）；`CameraFollow2D.Shake` 作为预留镜头震动能力（当前金币/得分不触发） |
| 游戏主界面：开始游戏 / 退出游戏 | `Assets/Scenes/MainMenu.unity` + `MainMenuView`（运行时构建 UI） |
| 游戏内 ESC 菜单并暂停：回到首页 / 重新开始 | `PauseMenuView`（监听 `SessionPhase.Paused` 显示，按钮走 `SceneManager` / `GameSession.RestartSession`） |
| 文案可配置 | 全部新 UI 文案进入 `HudTextConfigAsset`（新增 Menus 分组 7 条），支持运行时面板修改即时生效 |
| 不破坏现有场景 | `CombatHudView` 启动时隐藏旧版场景 Text 并重建新布局；`Combat.unity` 无需重新生成；`DebugHud` 调试层（阶段/计时/提示）默认隐藏，可在 Inspector 勾选 `showDebugOverlay` 找回 |

## 2. 分层与文件

```
                 规则层 / 数据层                         表现层（UI 系统）                         输出
┌──────────────────────────────┐     只读快照     ┌─────────────────────────────────┐    ┌────────────┐
│ GameSession (Phase/Events)   │ ───────────────▶ │ PauseMenuView / MainMenuView     │    │ Canvas     │
│ CombatDirector (Health/Gold/ │                  │ CombatHudView (Presenter)        │ ─▶ │ UI / Camera│
│ Score/Round/Weapon/Prompt)   │ ◀── 命令调用 ─── │  ├─ HealthBarView ◀ Animator     │    │ 世界位移   │
│ CameraFollow2D (关注点)      │                  │  ├─ UiTextShake（公式）           │    │            │
└──────────────────────────────┘                  │  └─ UiFactory / UiFonts          │    └────────────┘
```

| 文件 | 职责 |
| --- | --- |
| `Assets/scripts/UI/UiSceneNames.cs` | 场景名常量：`MainMenu` / `Combat` |
| `Assets/scripts/UI/UiFonts.cs` | 动态获取系统中文字体（微软雅黑/黑体/苹方/Noto 等），取不到时回退 `LegacyRuntime.ttf`；缓存一份 |
| `Assets/scripts/UI/UiFactory.cs` | 运行时 UI 工厂：Canvas（ScreenSpaceOverlay + CanvasScaler 1920×1080）、白色 Sprite、`EnsureEventSystem()`、Text/Image/Button、锚点放置 `Place/Stretch` |
| `Assets/scripts/UI/HealthBarAnimator.cs` | **纯 C# 表现状态**：目标填充、显示填充、受击红闪强度、回复绿光强度；`SetHealth/PlayHitFlash/PlayHealGlow/Tick` |
| `Assets/scripts/UI/HealthBarView.cs` | 血条视图：底层填充（`Image.Type.Filled`）、红闪覆盖层、绿光脉冲覆盖层；Update 用 `unscaledDeltaTime` 驱动 Animator 并渲染 |
| `Assets/scripts/UI/UiTextShake.cs` | 纯函数震动曲线：给定已播放时间/时长/振幅返回 `Vector2` 偏移，末端衰减为 0，确定性无随机状态 |
| `Assets/scripts/UI/PauseMenuView.cs` | ESC 暂停菜单：半透明遮罩（拦截点击）+ 标题 + 两个按钮 + 继续提示；每帧读取 `CompositionRoot.Session.CurrentPhase` 决定显隐 |
| `Assets/scripts/UI/MainMenuView.cs` | 主界面：背景、标题、开始游戏、退出游戏；`Start` 加载 Combat，`Quit` 退出应用（编辑器内停止 Play） |
| `Assets/scripts/Gameplay/Combat/CombatHudView.cs` | HUD 总控：构建新布局、读取 `CombatDirector` 快照与 `HudTextConfigAsset`、驱动文案缓存；把血量/金币/得分变化分发给特效钩子；创建并绑定 `PauseMenuView` |
| `Assets/scripts/Gameplay/Combat/CameraFollow2D.cs` | 新增 `Shake(amplitude, duration)`：在跟随基准位置之上叠加短促衰减位移（unscaled 时间，独立 `basePosition` 不污染 SmoothDamp） |
| `Assets/scripts/DebugUI/DebugHudView.cs` | 调试层默认隐藏（`showDebugOverlay=false`：Awake 隐藏阶段/计时/提示三行文本，Update 直接返回）；勾选后把三行文本锚定到左下角 `(20,16)/(20,42)/(20,68)` |
| `Assets/Scenes/MainMenu.unity` | 新场景（以 SampleScene 模板为基础，仅含场景设置/相机 + 一个 `MainMenu` 根物体挂 `MainMenuView`，UI 全部运行时构建）；已加入 Build Settings 并排在第 0 位 |
| `Assets/Configs/HudTextConfig.asset` | 文案配置：原 53 条 + Menus 分组 7 条 = **60 条**；更新 `roundFormat`=`第{0}天`、`nextRoundPrompt`=`按下TAB迎接第{0}天` |
| `Assets/Editor/HudTextConfigAssetInspector.cs` | HUD Text Panel 新增 Menus 分组；更新 Day/Top Tab Prompt 提示文案 |
| `Assets/Tests/EditMode/UiSystemTests.cs` | 6 条单测：血条首次吸附/平滑/instant、红闪绿光衰减、maxHealth=0 归零、震动窗口/衰减/确定性 |

## 3. 游戏内 HUD 布局规范

所有锚点以 1920×1080 参考分辨率、Canvas `ScaleWithScreenSize`（match 0.5）为准：

| 区域 | 锚点 / 位置（anchoredPosition） | 内容 | 文案配置字段 | 说明 |
| --- | --- | --- | --- | --- |
| 左上 · 血条 | 左上 `(28,-24)`，尺寸 `420×30` | 背景 + 绿色填充（`Image.Filled`）+ 受击红闪层 + 回复绿光层 + 数值文本 | `healthFormat`（如 `HP {0}/{1}`） | 填充由 `HealthBarView` 平滑变化；数值显示 `Ceil(current)/Ceil(max)` |
| 左上 · 子弹数 | 左上 `(30,-62)`，尺寸 `560×36` | 武器名 + 弹匣/备弹 + 状态后缀 | `weaponFormat` + `weaponReloadingSuffix` / `weaponDeviceSuffix` / `weaponMysterySuffix` | 位于血条正下方 |
| 正上 · 天/间歇 | 顶部居中 `(0,-18)`，尺寸 `1200×60`，字号 42 | 战斗：`第X天`；间歇：`按下TAB迎接第X+1天` | `roundFormat`（`第{0}天`）、`nextRoundPrompt`（`按下TAB迎接第{0}天`） | 见 §4 天数和回合映射 |
| 正上 · Toast | 顶部居中 `(0,-88)` | 临时提示（单条，2.5s） | 13 条 `toast*` 字段（`ShowToast` 模板） | 位于天/提示下方 |
| 右上 · 金币 | 右上 `(-28,-22)`，右对齐，字号 32 | `金币 X` | `goldFormat` | 获得金币时该文本抖动 |
| 右上 · 得分 | 右上 `(-28,-62)`，右对齐，字号 32 | `得分 X` | `scoreFormat` | 获得得分时该文本抖动 |
| 右上 · 辅助信息 | 右上 `(-28,-106)`、`(-28,-130)`，小字号 18 | 复活数、限时增益剩余时间 | `reviveFormat`、`doubleDamageFormat`、`infiniteAmmoFormat`、`buffSeparator` | 保留原有信息，不占用主视觉 |
| 底部 · 交互提示 | 底部居中 `(0,78)`，字号 28 | 购买/修板/开门/强化/开箱等 | 20 条 `prompt*` 字段（`InteractionPromptFormatter`） | 原有交互提示保留 |
| 底部 · 状态提示 | 底部居中 `(0,34)`，字号 26 | 死亡/无弹药/间歇 | `hintDead`、`hintEmptyNoReserve`、`hintPrepare` | 换弹/按 R 提示已随自动换弹移除 |
| 左下 · 调试 HUD（已隐藏） | 默认不显示；`showDebugOverlay=1` 时左下锚点 `(20,16)/(20,42)/(20,68)`，字号 20/20/16 | `Phase: …`、`00:00`、`[Esc] Pause …` | `debugPhaseFormat`、`debugPausedHint`、`debugRunningHint` | 按用户要求（2026-12-25）去除左下角计时器等调试文本，`DebugHudView.Awake` 默认隐藏 |

兼容处理：现有 `Combat.unity` 里旧的右侧 `RoundText/HealthText/...` 与 `NextRoundPrompt` 若存在，会在 `CombatHudView.Awake` 中被 `SetActive(false)` 隐藏，然后由代码新建 `HudLayout`；旧场景无需重跑生成器。`CombatHudView` 保留旧序列化字段仅为兼容引用，不参与显示。

## 4. 天数 / 间歇提示映射

设 `RoundNumber` 为 `RoundFlow` 当前回合号（开局为 1；清空第 N 回合后变为 N+1 并进入 Intermission）：

| 状态 | RoundNumber | 顶部居中显示 | 计算 |
| --- | --- | --- | --- |
| 开局/间歇等待第 1 天 | 1 | `按下TAB迎接第1天` | `Fill(nextRoundPrompt, round=1)` |
| 第 1 天战斗 | 1 | `第1天` | `Fill(roundFormat, round=1)` |
| 清空第 1 天后间歇 | 2 | `按下TAB迎接第2天` | `Fill(nextRoundPrompt, round=2)` |
| 第 N 天战斗 | N | `第N天` | `Fill(roundFormat, round=N)` |
| 清空第 N 天后间歇 | N+1 | `按下TAB迎接第N+1天` | `Fill(nextRoundPrompt, round=N+1)` |

即“当前天 X”= 已完成/进行中的回合数：间歇时显示的是“迎接 X+1 天”提示，战斗时显示“第 X 天”。（需求中的“初始为 0”对应开局间歇的 X=0，此时显示 `迎接第1天`。）

## 5. 特效系统设计（已实现基线 + 扩展方式）

### 5.1 变化效果：血条平滑伸缩

- `HealthBarAnimator.SetHealth(current, max, instant)`：`TargetFill = clamp01(current/max)`；首次或 `instant=true` 时 `DisplayedFill = TargetFill`（开局不播动画），之后仅更新目标。
- 每帧 `Tick(unscaledDeltaTime)`：`DisplayedFill = MoveTowards(DisplayedFill, TargetFill, FillSpeed * dt)`，`FillSpeed=2.5`（满条约 0.4s 走完）；血条缩小/增加均走同一路径。
- `HealthBarView.Update` 只做渲染：`fillImage.fillAmount = DisplayedFill`。
- 扩展：若以后想用缓动/弹簧，只改 `HealthBarAnimator.Tick`（或替换填充公式），视图与 HUD 无需改动。

### 5.2 受击血条变红

- 触发：`CombatHudView.Update` 比较本帧 `PlayerHealth` 与上一帧 `previousHealth`，下降超过 0.01 即 `healthBar.PlayHitFlash()`（也覆盖复活以外的任何扣血，含敌方弹体）。
- 状态：`HealthBarAnimator.HitFlash` 置 1（或取较大值），按 `HitFlashSeconds=0.28s` 线性衰减到 0。
- 渲染：`HealthBarView` 的 `HitFlash` 覆盖层（铺满血条的红色 Image）`alpha = 0.85 × HitFlash`，为 0 时禁用。
- 扩展：可在此触发点追加红屏边缘、粒子、音效等（通过新增 Effect 组件并在 `PlayHitFlash` 或 HUD 触发处调用）；不用改血条布局与血量数值逻辑。

### 5.3 回复绿色发光

- 触发：同一帧比较中 `PlayerHealth` 上升（自然回血或复活恢复）且未死亡 → `healthBar.PlayHealGlow()`。
- 状态：`HealGlow` 置 1，按 `HealGlowSeconds=0.7s` 衰减；渲染层 `HealGlow` 覆盖层绿色 Image，`alpha = 0.55 × HealGlow × (0.78 + 0.22 × sin(18t))` 形成脉冲发光；为 0 时禁用。
- 扩展：可换成 Shader/描边/粒子/音效，只需替换/追加 `HealGlow` 的表现实现。

### 5.4 得分 / 金币字体震动

- 触发：`CombatHudView` 比较本帧 `director.Score` / `director.Gold` 与上一帧值；**增加**时分别启动 `scoreText` / `goldText` 的震动计时（减少如消费金币不震动）。
- 曲线：`UiTextShake.Offset(elapsed, duration, amplitude)`：`duration=0.24s`、`amplitude=10px`，`decay=1-elapsed/duration`，`offset=(sin(52t)·A·decay, cos(67.6t)·0.45A·decay)`；不在窗口内返回 0。
- 渲染：HUD 保存 `scoreRect/goldRect` 的静止 `anchoredPosition`，每帧 `anchoredPosition = rest + Offset(...)`，结束复位；两个文本独立计时、互不影响。
- 扩展：可调 `DefaultDuration/DefaultAmplitude` 或替换曲线；也可给其他文本（如血条数值、Toasts）复用同一函数。

### 5.5 镜头抖动（预留能力，当前未启用）

- 现状：按用户要求（2026-12-25），获得金币/得分时**只保留字体震动**（5.4），`CombatHudView` 不再调用镜头抖动，避免高频击杀时画面晃动干扰瞄准。
- 实现保留：`CameraFollow2D.Shake(amplitude, duration)` 仍保留为通用能力——`CameraFollow2D` 维护独立 `basePosition`（跟随 SmoothDamp 的结果），`Shake` 只叠加 `sin/cos` 衰减偏移到最终 `transform.position`，不会反向污染跟随后续帧的起点；使用 `unscaledDeltaTime`，暂停/慢放也能正常衰减；重复触发时取更强的一次。
- 扩展：后续若给爆炸、Boss 受击等低频事件加镜头冲击，直接调用 `director.CameraFollow.Shake(...)` 即可，或继续扩展为 `ShakeProfile`（振幅/时长/频率）。

### 5.6 不触发/边界规则

- 首帧不触发任何反馈（`effectsInitialized=false` 时只记录 `previous*`）。
- 配置面板改文案（Revision 变化）只重建文本缓存，不重置 `previous*`，不会误触发红闪/绿光/震动。
- 无限子弹不扣弹、不触发自动换弹；血条上限变化（饮料/配置）只改变 `TargetFill`，不触发受击/回复（因为比较的是 `PlayerHealth` 实际值变化）。
- 暂停时 `CombatDirector.Update` 不推进战斗；HUD/HealthBar 的动画使用 `unscaledDeltaTime`，不会卡住。

## 6. 菜单与场景流程

```
MainMenu.unity ──[开始游戏 / MainMenuView.OnStartClicked]──▶ Combat.unity
     ▲                                                             │
     │                                                    [ESC pause → PauseMenuView]
     │                                                             │
     ├────────────[回到首页 / PauseMenuView.OnHomeClicked]──────────┤
     │                                                             │
     │                                                    [重新开始 / OnRestartClicked]
     │                                                             ▼
     └────────────────────────────（留在 Combat，Session.RestartSession 重置本局）
```

- **主界面**：`MainMenu.unity`（Build Settings 第 0 位；工程已有场景仍保留）。场景内只有一个 `MainMenu` 对象挂 `MainMenuView`，`Awake` 中：
  - `PrepareCamera()`：设置主相机纯色深蓝灰背景；若场景无相机则创建一个（含 AudioListener）；
  - `BuildUi()`：`UiFactory` 创建 Canvas（sorting 10）、背景、上下装饰带、标题、`开始游戏`、`退出游戏` 两个按钮；
  - `UiFactory.EnsureEventSystem()` 保证无 EventSystem 的 MainMenu 场景也能点击（Combat 场景自带 EventSystem）；
  - 开始游戏：`SceneManager.LoadScene("Combat")`（`loading` 防止重复点击）；退出游戏：`Application.Quit()`，编辑器内 `EditorApplication.isPlaying = false`。
  - 文案来自 `MainMenuView.textConfig`（场景引用 `HudTextConfig.asset`，为空回退默认）并随配置 Revision 实时刷新。
- **游戏内 ESC 暂停菜单**：
  - 暂停输入沿用 `CompositionRoot`：`InputSnapshot.PausePressed`（Esc）在 Running 调 `GameSession.PauseSession()`（`GameClock.SetRunning(false)` 是唯一设置 `Time.timeScale=0` 的入口，符合 RL-01），再次 Esc `ResumeSession()`；
  - `PauseMenuView` 每帧读取 `CompositionRoot.Session.CurrentPhase`，`Paused` 时显示全屏半透明遮罩（`raycastTarget=true`，阻止点击穿透）+ 标题 `已暂停` + `回到首页` / `重新开始` + `按 ESC 继续` 小提示，`Running/Ended` 隐藏；显示时 `SetAsLastSibling()` 保证盖在 HUD 之上；
  - 回到首页：`SceneManager.LoadScene("MainMenu")`（旧场景销毁时 `CompositionRoot.OnDestroy` 会 `Shutdown` 并恢复时钟）；
  - 重新开始：`CompositionRoot.Instance.Session.RestartSession()`（Paused→Ended→Running，触发清理与 `BeginRun`，与 Ctrl+R 同源）；下一次 `Update` 检测到 Running 自动隐藏；
  - 暂停期间 UI 由 `EventSystem` + `StandaloneInputModule` 处理鼠标点击（旧版 Input Manager）；`InputSnapshotGate` 会把暂停阶段的战斗输入清零，只保留 Pause 键。
- **UI 层级排序**：Combat 场景 `CombatHud` Canvas（原 sortingOrder 0）承载新 HUD；`PauseMenu` 作为其最后子物体并显示时置顶；`DebugHud` Canvas 独立且默认隐藏（左下角不再显示调试文本）；主菜单 Canvas sortingOrder 10。

## 7. 文案与字体

- `HudTextConfig.asset` 共 **60 条**：
  - Round / Status 7、Weapon / Buffs 7、Hints 3、Interaction Prompts 20、Toasts 13、**Menus 7**、Debug HUD 3。
  - 新增 Menus 字段：`menuTitle`（默认 `Zombie Doomsday`）、`menuStartButton`（`开始游戏`）、`menuQuitButton`（`退出游戏`）、`pauseTitle`（`已暂停`）、`pauseHomeButton`（`回到首页`）、`pauseRestartButton`（`重新开始`）、`pauseResumeHint`（`按 ESC 继续`）。
  - 更新：`roundFormat = 第{0}天`、`nextRoundPrompt = 按下TAB迎接第{0}天`；其他玩家已本地化的字段（得分/金币/弹匣为空等）保持不变。
  - 面板修改后 `NotifyChanged()` 递增 `Revision`；`CombatHudView`、`PauseMenuView`、`MainMenuView` 检测 Revision 重建文案。
- 字体：中文由 `UiFonts.Get()` 通过 `Font.CreateDynamicFontFromOSFont` 取系统字体（首选 Microsoft YaHei / SimHei，其次 PingFang SC / Noto / WenQuanYi / Arial Unicode MS），失败才退回 `LegacyRuntime.ttf`（无中文字形，会缺字）。这是运行时字体方案，换机器/换平台若缺少上述字体，中文可能显示异常，后续可改为打包内置字体资产。

## 8. 后续接特效的推荐入口

| 想加的特效 | 触发点 | 推荐做法 |
| --- | --- | --- |
| 受击更强红屏/闪白 | `CombatHudView.Update` 的 `health < previousHealth` 分支 | 新增 `HudEffectsView` 组件，在 `healthBar.PlayHitFlash()` 后调用；或订阅 `PlayerDamaged` 事件 |
| 回复粒子/绿色描边 | `health > previousHealth` 分支 | 在 `PlayHealGlow` 调用处追加 ParticleSystem/Outline 脉冲；参数放 `HealthBarAnimator` 属性 |
| 血条数值数字滚动/延迟条 | `HealthBarAnimator.DisplayedFill` | 新增第二层延迟填充 Image 读取另一个 animator 字段或第二实例 |
| 得分金币文字弹性缩放/描字 | `score > previousScore` / `gold > previousGold` | 复用 `UiTextShake` 计时思路扩 `UiTextPop`（缩放曲线），HUD 缓存 baseScale |
| 镜头震动曲线/方向冲击 | `CameraFollow2D.Shake` | 扩展为 `ShakeProfile`（振幅/时长/频率），HUD 只传参数 |
| 音效 | 上述四个触发点 | 后续 `AudioService` 订阅相同事件或由 HUD/表现层触发；现行 UI 系统不依赖音频 |

## 9. 自检与验证

- 静态检查：新增/修改脚本括号配对通过；`HudTextConfig` 代码字段 60 / 面板字段 60 / 资产字段 60 / `ResetToDefaults` 60 全部一致。
- 场景检查：`MainMenu.unity` 含 MainMenu、Main Camera、Global Light 2D；`EditorBuildSettings.asset` 已加入 MainMenu（第 0 位）。
- 单元测试新增：`UiSystemTests` 6 条（EditMode）；`HudTextConfigTests` 默认值断言更新为 `第{0}天`、`按下TAB迎接第{0}天` 与 7 条菜单默认文案。
- 待你在 Unity 侧完成：刷新编译 → 运行 EditMode/PlayMode 全量测试 → 打开 `MainMenu.unity` Play 验证 开始/退出、Combat 内 HUD 与 ESC 菜单、受击/回血/得分金币特效。

## 10. 边界与注意

- 主界面/暂停菜单的按钮文字为中文，依赖系统字体（见 §7）；无中文字体的机器会回退到无字形字体。
- `MainMenu.unity` 是在 SampleScene 模板上复制场景设置并添加 `MainMenu` 根物体；若后续希望重建，可由编辑器脚本按 `MainMenuView` 同样方式生成（当前无独立生成菜单，直接编辑场景即可）。
- 新 HUD 隐藏旧场景 Text，不会删除场景对象；旧生成器 `CombatSceneBuilder` 仍会创建旧占位文本（运行时被隐藏），不影响显示。
- 暂停用 `Time.timeScale = 0` 实现（`GameClock` 唯一写入），UI 动画使用 `unscaledDeltaTime`；若后续加入依赖 `Time.deltaTime` 的特效，需要在暂停时自行处理。
- 现有 PlayMode 测试不依赖旧 HUD Text 对象；本轮新增 Pure C# 测试可直接在 EditMode 运行。

银橙AI出品，官网 https://yinchengai.cn/，反馈邮箱：yincheng@yinchengai.cn，微信公众号：银橙AI。
