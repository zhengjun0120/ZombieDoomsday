# Config 游戏数值说明

> 适用范围：`Assets/Configs/` 下的全部配置资产（共 21 个 `.asset`）
> 工程版本：Unity 2022.3.62f3c1 · 数据基准：2026-12-25 当前工程内的资产文件
> 说明：本文所有“当前值”均直接读自对应 `.asset` 的序列化字段；所有“推导值”均标注计算口径，资产改动后需同步本文。

## 0. 总览

| 资产文件 | configId | 作用 | 编辑面板 | 运行中修改的生效方式 |
| --- | --- | --- | --- | --- |
| `PlayerConfig.asset` | `player.base` | 玩家基础属性（血量/移速/回血） | Player Attributes 滑条面板 | 立即生效（`ReloadPlayerConfig`） |
| `WeaponPistolConfig.asset` | `weapon.pistol` | 初始武器手枪数值 | 默认 Inspector | 重开/新一局生效 |
| `WeaponRifleConfig.asset` | `weapon.rifle` | 步枪数值与购买点价格 | 默认 Inspector | 重开/新一局生效 |
| `ZombieNormalConfig.asset` | `zombie.normal` | 普通僵尸（近战）数值 | Zombie Config 面板 | 对之后新生成的僵尸生效 |
| `ZombieMutantConfig.asset` | `zombie.mutant` | 变异僵尸（远程）数值 | Zombie Config 面板 | 对之后新生成的僵尸生效 |
| `ZombieExploderConfig.asset` | `zombie.exploder` | 自爆僵尸（近战+死亡范围爆炸）数值 | Zombie Config 面板 | 对之后新生成的僵尸生效 |
| `ZombieBossConfig.asset` | `zombie.boss` | Boss 僵尸（近战 + 远程模式/冲刺/站桩爆炸三技能）数值 | Zombie Config 面板 | 对之后新生成的僵尸生效 |
| `RoundConfig.asset` | `rounds.default` | 5 个回合的波次表与出怪口/覆盖 | Round Config 面板 | 重开/新一局生效 |
| `UpgradeStationConfig.asset` | `upgrade.station` | 强化装置按武器多级升级配置（价格/多属性修改） | 默认 Inspector | 重开/新一局生效 |
| `MysteryBoxConfig.asset` | `mystery.box` | 神秘箱价格、权重、强化与武器池 | 默认 Inspector | 重开/新一局生效 |
| `ReviveConfig.asset` | `revive.rules` | 固定回合复活配给与复活无敌 | 默认 Inspector | 重开/新一局生效 |
| `DropConfig.asset` | `drop.table` | 击杀掉落概率、权重与增益时长 | 默认 Inspector | 重开/新一局生效 |
| `DrinkHealthConfig.asset` | `drink.health` | 生命饮料 | Drink Machine 面板 | 对之后购买生效（`ReloadDrinkConfigs`） |
| `DrinkFireRateConfig.asset` | `drink.fire_rate` | 射速饮料 | Drink Machine 面板 | 同上 |
| `DrinkReloadConfig.asset` | `drink.reload` | 换弹饮料 | Drink Machine 面板 | 同上 |
| `DrinkMoveSpeedConfig.asset` | `drink.move_speed` | 移速饮料 | Drink Machine 面板 | 同上 |
| `DrinkDamageConfig.asset` | `drink.damage` | 伤害饮料 | Drink Machine 面板 | 同上 |
| `InputConfig.asset` | `input.core` | 键鼠按键映射 | 默认 Inspector | 立即生效（每帧读取） |
| `SessionConfig.asset` | `session.core` | 会话阶段选项 | 默认 Inspector | 重新进入 Play 生效 |
| `DebugConfig.asset` | `debug` | 调试起始金币与局内改金币 | Debug Panel | 起始金币重开生效；Live Gold 立即生效 |
| `HudTextConfig.asset` | `hud.text` | HUD/提示/Toast 文案模板（非数值） | HUD Text Panel | 立即生效 |

通用规则：

- 所有配置资产**运行期只读**（RL-05），游戏逻辑不会写回资产；只有编辑器面板/生成器菜单会写资产。
- `configId` 必须全局唯一且非空，被 `ConfigCatalog` 校验；波次里的 `defaultZombieTypeId`/覆盖项 `zombieTypeId` 引用僵尸的 `configId`，改名会导致找不到而回退默认僵尸。**不要随意改 configId**。
- 面板上的滑块范围只是 UI 限幅；最小/最大限制以代码校验为准（如 `PlayerConfigAsset.OnValidate`、`DrinkDefinition` 下限钳制）。
- 表中单位：时间=秒(s)，距离/速度=世界单位（1 格 = 1 世界单位），金币/分数=整数。

---

## 1. 玩家：`PlayerConfig.asset`

| 字段 | 当前值 | 含义 | 面板范围 |
| --- | --- | --- | --- |
| `configId` | `player.base` | 配置标识（只读） | — |
| `maxHealth` | **100** | 玩家基础生命上限（与饮料乘算叠加） | 20 ~ 500，整数 |
| `moveSpeed` | **3** | 玩家基础移动速度（单位/秒） | 0.5 ~ 15，步进 0.1 |
| `regenDelaySeconds` | **5** | 最后一次受伤后开始回血所需等待 | 0 ~ 15 s，步进 0.5 |
| `regenPerSecond` | **1** | 脱战回血速度（生命/秒） | 0 ~ 100，整数 |

注意：

- 代码内的 `Default*` 常量是 **100 / 4.5 / 3.5 / 10**，面板 **Reset To Defaults** 恢复的是这组代码默认值，不是上面的当前资产值。
- 面板修改在 Play 中立即生效：改 `maxHealth` 时当前生命值只在调低上限时被收束到新上限（不致死、不立即回血）；`Ctrl+R` 重开或重新 Play 会重新读取资产。
- 回血规则：`距上次受伤 ≥ regenDelaySeconds` 且未满血时，按 `regenPerSecond` 恢复生命。**进入间歇回合**（回合清场后、以及开局整备阶段）时生命直接回满（`PlayerSurvival.RestoreFullHealth`），不受回血延迟/速度限制；死亡状态不回血。

---

## 2. 武器

公共字段：`damage` 单发伤害、`fireInterval` 射击间隔(s)、`reloadSeconds` 换弹时间(s)、`magazineSize` 弹匣容量、`reserveAmmo` 备弹、`bulletSpeed` 弹速(单位/s)、`bulletLifetimeSeconds` 子弹寿命(s)、`muzzleOffset` 枪口偏移(单位)、`purchasePrice` 购买价(金币)、`refillPrice` 补弹价(金币)。

| 字段 | `WeaponPistolConfig`（手枪） | `WeaponRifleConfig`（步枪） |
| --- | --- | --- |
| `configId` | `weapon.pistol` | `weapon.rifle` |
| `displayName` | 手枪 | 步枪 |
| `damage` | **20** | **25** |
| `fireInterval` | **0.2 s** | **0.12 s** |
| `reloadSeconds` | **1.2 s** | **1.6 s** |
| `magazineSize` | **12** | **24** |
| `reserveAmmo` | **60** | **120** |
| `bulletSpeed` | **20** | **24** |
| `bulletLifetimeSeconds` | **1 s** | **1.2 s** |
| `muzzleOffset` | **0.55** | **0.6** |
| `purchasePrice` | 代码默认 500（资产未显式写） | **500** |
| `refillPrice` | 代码默认 100（资产未显式写） | **100** |

用途与推导：

- 手枪是开局初始武器（`CombatDirector.initialWeapons`）；步枪是武器购买点出售/补弹的武器（`buyPointWeaponConfig`），购买点价格读取步枪的 `purchasePrice=500`、`refillPrice=100`，手枪的价格字段当前流程不参与。
- **武器栏**：默认最多持有 **3 把**武器（`WeaponInventory.DefaultMaxSlots = 3`），新武器优先填入空槽并成为当前武器，满 3 把后再获得新武器才替换当前槽；`Q`（`swapKey`）在当前持有的武器间循环切换。
- **理论 DPS（不含换弹/饮料/强化）= damage ÷ fireInterval**：手枪 `20 ÷ 0.2 = 100.0 HP/s`；步枪 `25 ÷ 0.12 ≈ 208.33 HP/s`。
- **弹道最大射程 ≈ bulletSpeed × bulletLifetimeSeconds**：手枪 `20×1 = 20` 单位；步枪 `24×1.2 = 28.8` 单位。
- **备弹总输出（未计增益/换弹）= (magazineSize + reserveAmmo) × damage**：手枪 `72×20 = 1440`；步枪 `144×25 = 3600`。
- **换弹规则**：无手动换弹键（原 R 键及对应输入已移除）。**弹匣打空（射出最后一发）后自动开始换弹**，耗时 `reloadSeconds`（受换弹饮料等修改），换弹完成后从备弹补满弹匣；换弹期间不能开火。切枪会取消进行中的换弹，切回后再次开火会自动开始换弹；备弹为 0 时不换弹，空仓开火返回 Empty（HUD 仅显示无弹药提示）。无限子弹（掉落增益）不消耗弹药，因此不会触发换弹。

---

## 3. 僵尸

公共字段（所有僵尸种类）：`displayName`、`maxHealth` 生命、`moveSpeed` 移速(单位/s)、`tearSecondsPerPlank` 拆一块木板耗时(s)、`killScore` 击杀分数、`killGold` 击杀金币。击杀时分数与金币各按配置发放（命中不发放），不随回合倍率变化。

### 3.1 当前四种僵尸

| 字段 | `ZombieNormalConfig`（普通僵尸，近战） | `ZombieMutantConfig`（变异僵尸，远程） | `ZombieExploderConfig`（自爆僵尸） |
| --- | --- | --- | --- |
| `configId` | `zombie.normal` | `zombie.mutant` | `zombie.exploder` |
| 机制（代码） | Melee 近战 | Ranged 远程 | Exploder（存活时近战，被击杀时爆炸） |
| `maxHealth` | **50** | **80** | **60** |
| `moveSpeed` | **1.8** | **1.5** | **1.7** |
| `tearSecondsPerPlank` | **2.5 s** | **2.5 s** | **2.5 s** |
| `killScore` / `killGold` | **50 / 50** | **80 / 80** | **60 / 60** |
| `attackDamage` | **10** | **12**（单发弹体伤害） | **12**（近战伤害） |
| `attackRange` | **0.85**（停步/近战距离） | **7**（最大射击距离） | **0.85** |
| `attackIntervalSeconds` | **1 s** | **2 s** | **1.1 s** |
| `preferredRange` | —（近战无此项） | **4**（靠近到该距离即停步） | — |
| `projectileSpeed` | — | **8** 单位/s | — |
| `projectileLifetime` | — | **3 s**（弹体最长飞行时间） | — |
| `bodyScale` | —（默认 1） | —（默认 1） | **1.5**（体型/碰撞半径为普通 1.5 倍） |
| `explosionRadius` | — | — | **2.5** 世界单位 |
| `explosionDamage` | — | — | **40**（范围内恒定伤害） |

行为口径：

- 近战：与玩家距离 ≤ `attackRange` 时停步并按 `attackIntervalSeconds` 冷却造成 `attackDamage` 直伤。
- 远程：距离 ≤ `preferredRange` 且有视线时停步，若距离 ≤ `attackRange` 则按冷却发射弹体（速度 `projectileSpeed`、寿命 `projectileLifetime`，命中造成 `attackDamage`）；无视线时继续绕路靠近。
- 自爆：存活时按近战口径攻击；被击杀时在死亡位置爆炸，播放粒子特效并小幅镜头震动，若玩家与爆炸中心距离 ≤ `explosionRadius` 则立刻造成 `explosionDamage` 伤害（圆内恒定、无衰减、无墙体遮挡）；`explosionRadius` 或 `explosionDamage` ≤ 0 时不触发爆炸。当前爆炸只伤害玩家，不伤害其他僵尸。
- 体型：`bodyScale` 同时作用于占位外观与 `CircleCollider2D` 半径（普通 0.32 → 自爆 0.48）；自爆僵尸美术为占位（内置 Sprites/Default 材质 + 运行时橙色方块）。
- 拆板：单只僵尸每拆一块板累计自身 `tearSecondsPerPlank` 秒；多只不同耗时僵尸按板分数（`dt / 各自耗时`）叠加。
- 面板可调范围（UI 限幅）：Max Health 1~20000、Move Speed 0.1~10、Tear Plank 0.1~15s、Kill Score/Kill Gold 0~500；近战：攻击 0~200 / 距离 0.2~3 / 间隔 0.1~5s；远程：伤害 0~200 / 射程 1~20 / 间隔 0.1~10s / 偏好距离 0.5~20 / 弹速 1~40 / 弹体寿命 0.2~10s；自爆：近战三项同上，Body Scale 0.5~3、Explosion Radius 0.5~10、Explosion Damage 0~300。

#### 3.1.1 Boss 僵尸：`ZombieBossConfig.asset`（`configId = zombie.boss`）

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| 机制（代码） | Boss（默认近战 + 三技能状态机 `BossZombieSkills`） | 技能按 Explode（近距）→ Dash（中距）→ Ranged（有视线）优先级触发；每项技能冷却从该技能结束时开始计时 |
| `maxHealth` / `moveSpeed` | **10000** / **1.4** | 生命 / 移速 |
| `tearSecondsPerPlank` | **1.5 s** | 拆一块木板耗时 |
| `killScore` / `killGold` | **500 / 500** | 击杀奖励 |
| `bodyScale` | **2.2** | 体型与碰撞半径倍率（普通 0.32 → Boss 0.704）；56×48 像素方向帧按 32/48 等比缩放后再应用体型倍率 |
| 常态近战 `attackDamage` / `attackRange` / `attackIntervalSeconds` | **20** / **1.0** / **1.2 s** | 未释放技能时的近战三参数 |
| 技能 1 远程模式：`rangedDuration` / `rangedCooldown` | **3.5 s** / **8 s** | 进入远程模式后的持续时间 / 两次远程模式之间的间隔（从结束起算） |
| 技能 1：`rangedAttackRange` / `rangedDamage` / `rangedAttackInterval` | **9** / **14** / **0.8 s** | 射击距离 / 单发弹体伤害 / 射击间隔 |
| 技能 1：`rangedProjectileSpeed` / `rangedProjectileLifetime` | **9** 单位/s / **3 s** | 弹速 / 弹体寿命 |
| 技能 2 冲刺：`dashSpeed` / `dashDamage` | **10** 单位/s / **25** | 冲刺速度 / 冲刺途中碰到玩家的单次伤害（每次冲刺只结算一次） |
| 技能 2：`dashCooldown` / `dashTriggerRange` / `dashMaxDuration` | **7 s** / **9** / **3 s** | 冲刺间隔（从冲刺结束起算）/ 触发距离 / 未撞墙时的最长冲刺时间（保险上限） |
| 技能 3 爆炸：`explodeChargeSeconds` / `explodeRadius` / `explodeDamage` | **2.0 s** / **3.5** / **45** | 原地不动蓄力时间 / 爆炸半径 / 范围内恒定伤害 |
| 技能 3：`explodeCooldown` / `explodeTriggerRange` | **12 s** / **5** | 爆炸间隔（从爆炸后起算）/ 触发距离 |

行为口径：

- 常态：与玩家距离 ≤ 近战 `attackRange` 时停步并按 `attackIntervalSeconds` 冷却造成近战伤害；技能激活期间停止常规追击/近战。
- 技能 1（远程模式）：有视线且距离 ≤ `rangedAttackRange` 时原地停下并进入远程模式 `rangedDuration` 秒，每 `rangedAttackInterval` 秒朝玩家发射一枚弹体（速度 `rangedProjectileSpeed`、伤害 `rangedDamage`、寿命 `rangedProjectileLifetime`），结束后回到常态。
- 技能 2（冲刺）：距离 ≤ `dashTriggerRange` 时朝玩家方向以 `dashSpeed` 冲刺，碰到玩家造成一次 `dashDamage`；撞到墙/障碍（导航格不可走或前进受阻）立即停下并进入冷却；`dashMaxDuration` 到了也会停下。冲刺期间不参与近战攻击。
- 技能 3（站桩爆炸）：距离 ≤ `explodeTriggerRange` 时原地不动 `explodeChargeSeconds` 秒（双臂逐步张开，胸口和背部的核心变亮，全身脉冲变红），蓄力结束播放粒子爆炸 + 轻震屏，玩家在 `explodeRadius` 内受到 `explodeDamage` 恒定伤害（同自爆僵尸规则，无衰减/无遮挡）；Boss 自身不会因爆炸死亡或扣血。被击杀时**不会**触发死亡爆炸（`ExplosionRadius`/`ExplosionDamage` 为 0），爆炸只来自技能 3。
- 技能 3 追加效果：爆炸结束后立刻在爆炸点周围随机召唤 **2 只非 Boss 僵尸**（从普通/变异/自爆中按种类等概率可重复抽取；生成点取爆炸点周围环形候选位中导航可走格，全被挡时退回爆炸中心）；战斗阶段计入本回合存活数，需一并击杀才清场。
- 技能 3 特效与镜头：Boss 爆炸走独立 `ZombieExplosionFx.PlayBoss` 多层特效（白热闪光、火球+高速火星、扩散到约 `2.2×explodeRadius` 直径的双层冲击波环、烟尘环、残留焦痕），尺寸随 `explodeRadius` 缩放；镜头震动 `Shake(0.65, 0.6s)`（自爆僵尸死亡爆炸仍为旧特效与 `Shake(0.22, 0.24s)`）。
- 技能 1/2 特效：Boss 冲刺期间每 0.05s 在身后留下尘烟+火星拖尾（`BossDashFx.PlayTrail`），撞到墙/空气墙或撞到玩家时在撞击点爆出碎片/火星（`BossDashFx.PlayImpact`）；远程模式与变异僵尸发射的敌方弹体带持续拖尾粒子（`EnemyProjectileView` 内置世界空间拖尾，65 粒/秒），发射瞬间有酸液喷溅（`EnemyProjectileFx.PlayLaunch`），命中玩家或到期时爆出酸液溅射（`EnemyProjectileFx.PlayImpact`）。
- Boss 战区域与空气墙：场景根对象 `BossSpawnZone` 的 `zoneCollider` 定义触发区（x 57~88、y -40~-35），`SpawnPoint` 为 Boss 生成点（71.5, -48.5），`Barrier` 子物体的碰撞体定义空气墙区域（当前 x 70.5~74.5、y -35~-34，即底部房间通往走廊的口子）。Boss 生成（开战）时升起空气墙，位于独立层 `BossBarrier`（层 8，阻挡玩家层 6 与僵尸/Boss 默认层 0，子弹忽略该层可穿透）；Boss 被击杀、玩家死亡或重开时移除。
- 面板可调范围（UI 限幅）：近战：攻击 0~200 / 距离 0.2~3 / 间隔 0.1~5s / Body Scale 0.5~4；远程：Duration 0~15 / Cooldown 0~60 / Range 1~20 / Damage 0~300 / Interval 0.1~5 / Projectile Speed 1~40 / Lifetime 0.2~10；冲刺：Speed 1~30 / Damage 0~300 / Cooldown 0~60 / Trigger Range 1~20 / Max Duration 0.2~10；爆炸：Charge Time 0~10 / Radius 0.5~15 / Damage 0~300 / Cooldown 0~60 / Trigger Range 1~20。

---

### 3.2 按回合倍率后的实际数值（推导）

口径：`实际生命 = maxHealth × 回合 healthMultiplier`；`实际移速 = moveSpeed × 回合 speedMultiplier`（`ZombieRuntime` 构造时计算）。

| 回合 | 出怪种类 | 实际生命 | 实际移速 | 满清奖励（分数/金币各） |
| --- | --- | --- | --- | --- |
| 1 | 普通 ×6 | 50 | 1.8 | 6×50 = 300 |
| 2 | 普通 ×6、变异 ×1、自爆 ×1 | 普通 50×1.15 = **57.5**；变异 80×1.15 = **92**；自爆 60×1.15 = **69** | 普通 1.8；变异 1.5；自爆 1.7 | 6×50 + 1×80 + 1×60 = 440 |
| 3 | 变异 ×10 | 80×1.3 = **104** | 1.5×1.05 = **1.575** | 10×80 = 800 |
| 4 | 普通 ×12 | 50×1.5 = **75** | 1.8×1.1 = **1.98** | 12×50 = 600 |
| 5 及以后 | 普通 ×14 | 50×1.75 = **87.5** | 1.8×1.15 = **2.07** | 14×50 = 700 |

---

## 4. 波次：`RoundConfig.asset`

全局字段：

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `rounds.default` | 配置标识 |
| `intermissionSeconds` | **3** | 间歇时长，仅作为 `IntermissionStarted` 事件的载荷/兼容字段；**当前不会自动开战**，每回合需按 Tab（屏幕顶部提示 `Press TAB to continue to the next round`）才开始 |
| `rounds` | **7 条** | 每个元素是一回合；**第 6 行 = Boss 日（`zombieCount: 0`，普通出怪口不刷怪，仅 BossSpawnZone 生成的 Boss 及其爆炸召唤）**；第 7 行 = 延续波次（与第 5 天相同配置，供第 7 回合起按“超过配置条数沿用最后一行”继续） |

每回合字段：`zombieCount` 总数、`spawnInterval` 间隔(s)、`firstSpawnDelay` 首只延迟(s)、`maxAlive` 同屏存活上限、`healthMultiplier` 生命倍率、`speedMultiplier` 移速倍率、`defaultZombieTypeId` 默认僵尸种类（空=Director 上第一个僵尸配置）、`allowedHatchIds` 允许出怪口（空=全部已解锁出怪口）、`overrides` 个例覆盖。

| 回合 | zombieCount | spawnInterval | firstSpawnDelay | maxAlive | healthMult | speedMult | defaultZombieTypeId | allowedHatchIds | overrides |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | **6** | **1 s** | 0 | **4** | 1 | 1 | `zombie.exploder` | `hatch_a_1`, `hatch_a_2` | — |
| 2 | **8** | **0.9 s** | 0 | **5** | 1.15 | 1 | `zombie.normal` | `hatch_b_1`, `hatch_b_2` | 2 条（见下） |
| 3 | **10** | **0.8 s** | 0 | **6** | 1.3 | 1.05 | `zombie.mutant` | `hatch_c_1` | — |
| 4 | **16** | **0.7 s** | 0 | **7** | 1.5 | 1.1 | `zombie.normal` | `hatch_a_1/a_2/b_1/b_2/c_1/d_1/d_2` | — |
| 5 | **22** | **0.6 s** | 0 | **8** | 1.75 | 1.15 | `zombie.normal` | 空（=全部已解锁） | 1 条（`zombieIndex=0` → `zombie.boss`） |

第 5 回合覆盖项：`zombieIndex = 0`（本回合第 1 只）、`useCustomTime = false`、`zombieTypeId = zombie.boss`、`hatchId = 空（轮转）`；因此第 5 回合为普通 ×21 + Boss ×1（Boss 实际生命 10000×1.75 = **17500**、实际移速 1.4×1.15 = **1.61**）。

第 2 回合覆盖项：`zombieIndex = 0`（本回合第 1 只）、`useCustomTime = true`、`spawnTime = 5 s`、`zombieTypeId = zombie.mutant`、`hatchId = 空（轮转）`；以及 `zombieIndex = 1`（本回合第 2 只）、`useCustomTime = false`（按间隔 0.9 s 计划）、`zombieTypeId = zombie.exploder`、`hatchId = 空（轮转）`。因此第 2 回合构成为普通 ×6、变异 ×1、自爆 ×1；自爆实际生命 = 60 × 1.15 = **69**、实际移速 = 1.7。

调度口径（`SpawnScheduler`）：

- 基础计划：第 i 只（i 从 0 起）计划时间 = `firstSpawnDelay + i × spawnInterval`；覆盖项可把该只改为固定 `spawnTime`，并可改种类 / 指定出怪口（空则按回合可选口轮转；指定口若不在本回合可用/已解锁列表则回退轮转）。
- 每帧最多产出一个出怪请求；到期但同屏已达 `maxAlive` 时会保持待发，等有位置立即出。

按当前表推导的出怪时间点（未计 `maxAlive` 阻塞）：

| 回合 | 时间点（秒） | 最后一只计划时间 |
| --- | --- | --- |
| 1 | 0, 1, 2, 3, 4, 5 | 5.0 s |
| 2 | 0.9(#1 普通), 1.8(#2), 2.7(#3), 3.6(#4), 4.5(#5), **5.0(#0 变异)**, 5.4(#6), 6.3(#7) | 6.3 s |
| 3 | 0, 0.8, 1.6, …, 7.2（10 只，0.8 等距） | 7.2 s |
| 4 | 0, 0.7, 1.4, …, 7.7（12 只） | 7.7 s |
| 5 | 0, 0.6, 1.2, …, 7.8（14 只） | 7.8 s |

面板可调范围（UI 限幅）：Intermission 0~60；Zombie Count 0~100；Spawn Interval 0~10；First Spawn Delay 0~30；Max Alive 1~50；Health/Speed Multiplier 0.1~10；覆盖 `zombieIndex` 0~`zombieCount-1`；`spawnTime` 0~120；面板底部有按时间排序的出怪计划预览。

联动注意：

- 可选出怪口 = 本回合 `allowedHatchIds`（空则不限）∩ 当前已解锁出怪口。出怪口解锁来自门：付费门 `Door1`（`door1`，500 金）解锁 `hatch_b_1`、`Door2`（`door2`，750 金）解锁 `hatch_c_1`，付费打开后从下一回合起参与刷怪；特殊门 `Door3`（`door3`，Opening Mode = FixedRound，`Open Round`=**6**）在第 5 天清场后的整备期提示「迎接最终挑战」，按 Tab 开始第 6 天时自动打开（不扣金币、无交互提示）并解锁其关联出怪口，玩家经走廊进入下方 Boss 房间；`hatch_a_1/a_2` 初始可用。
- 若某回合的可选口全部未解锁/被删，则本回合没有可出怪口，无法清场，因此改门回合或删出怪口时要同步检查 `allowedHatchIds`。
- 回合表在 `BeginRun` 时转成定义，Play 中修改波次需重新 Play 或 `Ctrl+R` 才生效。

---

## 5. 强化装置：`UpgradeStationConfig.asset`

字段结构（每把武器独立一条升级轨道，每级可配置独立价格与多条属性修改）：

| 字段 | 含义 |
| --- | --- |
| `configId` | `upgrade.station` |
| `label` | 交互提示名称（`Upgrade Station`） |
| `defaultLevels` | 未配置专属轨道的武器使用的默认升级序列（`price` + `modifiers[]`） |
| `weaponTracks[]` | 按武器配置的轨道：`weaponId` 精确匹配武器 `WeaponId`；`levels[]` 为按顺序购买的升级等级；空轨道表示该武器不可强化 |
| `levels[].price` | 该级金币价格（分数不扣） |
| `levels[].modifiers[]` | 该级应用的属性修改：`stat`（0=`WeaponDamage` 伤害、1=`WeaponFireInterval` 射击间隔、2=`WeaponReloadTime` 换弹时间）、`op`（0=Add 加算，1=Multiply 乘算）、`value` |

当前配置：

| 武器轨道 | 等级 | 价格（金币） | 修改参数 | 示例（基础值 → 满级） |
| --- | --- | --- | --- | --- |
| 默认 `defaultLevels`（未配置专属轨道的武器） | Lv1 | 400 | 伤害 ×1.35 | 20 → 27 |
| 手枪 `weapon.pistol` | Lv1 | 400 | 伤害 ×1.35 | 伤害 20 → 27 |
| | Lv2 | 700 | 伤害 ×1.25、射击间隔 ×0.9 | 伤害 27 → 33.75；间隔 0.2s → 0.18s |
| | Lv3 | 1100 | 伤害 ×1.3、换弹时间 ×0.85 | 伤害 33.75 → 43.875；换弹 1.2s → 1.02s |
| 步枪 `weapon.rifle` | Lv1 | 500 | 伤害 ×1.25 | 伤害 25 → 31.25 |
| | Lv2 | 800 | 射击间隔 ×0.9、换弹时间 ×0.85 | 间隔 0.12s → 0.108s；换弹 1.6s → 1.36s |
| | Lv3 | 1300 | 伤害 ×1.3 | 伤害 31.25 → 40.625 |
| 霰弹枪 `weapon.shotgun` | Lv1 | 600 | 伤害 ×1.2 | 伤害 18 → 21.6 |
| | Lv2 | 900 | 换弹时间 ×0.8 | 换弹 2.4s → 1.92s |
| | Lv3 | 1400 | 伤害 ×1.3、射击间隔 ×0.9 | 伤害 21.6 → 28.08；间隔 0.667s → 0.6s |

口径：只强化**当前手持武器**；每次交互购买该武器轨道的下一级（`CurrentTier` 从 0 起、`MaxTier` 为该武器轨道等级数），满级后提示 Already Upgraded 且不扣费。每级使用独立来源 `upgrade:device`（Lv1）/`upgrade:device:<n>`（Lv n）叠加到该武器 `StatBlock`，并补满该武器弹药；每把武器单独记录已购等级，切换武器后按该武器下一级报价。未配置专属轨道的武器回退到 `defaultLevels`（默认 1 级、400 金、伤害 ×1.35）；其余数值与饮料/回合等来源继续叠算。

---

## 6. 神秘箱：`MysteryBoxConfig.asset`

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `mystery.box` | 配置标识 |
| `label` | `Mystery Box` | 交互提示名称 |
| `price` | **600**（金币） | 开箱一次价格；金币不足/开箱中拒绝且不扣费 |
| `spinSeconds` | **2.5 s** | 抽奖转动时间，结束后才结算结果 |
| `ownedWeightFactor` | **0.35** | 已拥有武器的抽取权重系数（未拥有=1） |
| `repeatStat` | **0**（`WeaponDamage`） | 抽到重复武器的强化属性 |
| `repeatOp` | **1**（`Multiply`） | 重复强化叠算方式 |
| `repeatValue` | **1.15** | 每层重复强化倍率：该武器伤害 ×1.15 |
| `weaponPool` | `[WeaponPistolConfig, WeaponRifleConfig]` | 可抽武器池（2 把） |

权重推导（`MysteryBoxLogic.WeightOf`：已拥有=0.35，未拥有=1）：

| 当前持有情况 | 权重 | 抽取概率 |
| --- | --- | --- |
| 只有手枪（开局） | 手枪 0.35、步枪 1；合计 1.35 | 抽到步枪（新武器）`1÷1.35 ≈ 74.07%`；抽到手枪（重复强化）`0.35÷1.35 ≈ 25.93%` |
| 同时拥有手枪与步枪 | 0.35 : 0.35 | 各 `50%`，均为重复强化 |

口径：抽到未拥有武器 → 加入武器栏并获得该武器；抽到已拥有武器 → 该武器获得一层神秘箱强化（伤害 ×1.15/层，按层乘算，HUD 显示 `[MYST xN]`），并降低已有武器权重使新武器更易出现。已拥有武器若有全局饮料加成，新武器获得时同样继承。

---

## 7. 复活配给：`ReviveConfig.asset`

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `revive.rules` | 配置标识 |
| `grants[0]` | `round = 3, count = 1` | 第 3 回合开始时配给 1 次复活 |
| `grants[1]` | `round = 6, count = 1` | 第 6 回合开始时配给 1 次复活 |
| `invulnerabilitySeconds` | **1.5 s** | 复活触发后的短无敌时间 |

口径：

- 每个配给节点每局只发一次，按**回合号精确匹配**在回合开始时发放（`ReviveService.OnRoundStarted`）；到达致命伤时自动消耗 1 次，触发复活并保留死亡前已获得的增益。
- 复活只能由回合配给获得，不售卖、不掉落。第 6 回合（Boss 日）存在：该回合 `zombieCount = 0`，原有房间/出怪口不产生僵尸，Boss 由 BossSpawnZone 在玩家进入底部房间时生成并计入存活；第 7 回合起沿用最后一行（与第 5 天相同的波次配置）。
- 初始复活次数为 0；HUD 的 `Revives: N` 显示当前可用数。

---

## 8. 僵尸掉落：`DropConfig.asset`

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `drop.table` | 配置标识 |
| `dropChancePercent` | **4**（%） | 每次击杀先判定是否掉落 |
| `doubleDamageWeight` | **1** | 双倍伤害掉落权重 |
| `infiniteAmmoWeight` | **1** | 无限子弹掉落权重 |
| `ammoRefillWeight` | **1** | 补满子弹掉落权重 |
| `doubleDamageSeconds` | **15 s** | 双倍伤害持续时间 |
| `doubleDamageMultiplier` | **2** | 双倍伤害倍率（武器伤害 ×2） |
| `infiniteAmmoSeconds` | **15 s** | 无限子弹持续时间（射击不消耗弹药） |
| `dropLifetimeSeconds` | **25 s** | 掉落物地面存在时间，超时消失 |
| `pickupRadius` | **0.9** | 自动拾取半径（单位） |

概率推导（权重合计 1+1+1=3，三类等概率）：

- 单次击杀掉落率 = **4%** → 平均每 `1 ÷ 0.04 = 25` 次击杀掉 1 个。
- 掉落发生时各类型条件概率 = `1 ÷ 3`；单次击杀得到指定类型概率 = `4% × 1/3 ≈ 1.33%`。
- 单回合期望掉落数 = 该回合僵尸总数 × 4%：第 1 回合 `6×4% = 0.24` 个；第 5 回合 `14×4% = 0.56` 个（仅期望值，实际随机）。

增益效果：双倍伤害 15s 内武器伤害 ×2；无限子弹 15s 内开火不消耗弹药；补满子弹为即时效果，将所有已拥有武器的**弹匣与备弹补满**并取消正在进行的换弹（不改变备弹上限）。

---

## 9. 普通饮料（5 个 `Drink*Config.asset`）

公共字段：`configId`、`displayName` 提示名、`kind` 种类枚举（0=MaxHealth、1=FireInterval、2=ReloadTime、3=MoveSpeed、4=Revive、5=Damage）、`price` 价格(金币)、`maxPurchases` 每局购买上限、`stat` 作用属性（`StatId`：0=WeaponDamage、1=WeaponFireInterval、2=WeaponReloadTime、3=PlayerMoveSpeed、4=PlayerMaxHealth）、`op` 叠算方式（0=Add、1=Multiply）、`value` 数值。

| 资产 | configId | 名称 | kind | price | maxPurchases | stat | op | value | 单次效果 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `DrinkHealthConfig` | `drink.health` | 生命饮料 | 0 MaxHealth | **300** | **3** | 4 PlayerMaxHealth | 1 Multiply | **1.25** | 生命上限 ×1.25 |
| `DrinkFireRateConfig` | `drink.fire_rate` | 射速饮料 | 1 FireInterval | **350** | **3** | 1 WeaponFireInterval | 1 Multiply | **0.85** | 射击间隔 ×0.85（更快） |
| `DrinkReloadConfig` | `drink.reload` | 换弹饮料 | 2 ReloadTime | **300** | **3** | 2 WeaponReloadTime | 1 Multiply | **0.8** | 换弹时间 ×0.8 |
| `DrinkMoveSpeedConfig` | `drink.move_speed` | 移速饮料 | 3 MoveSpeed | **250** | **3** | 3 PlayerMoveSpeed | 1 Multiply | **1.12** | 移速 ×1.12 |
| `DrinkDamageConfig` | `drink.damage` | 伤害饮料 | 5 Damage | **400** | **3** | 0 WeaponDamage | 1 Multiply | **1.2** | 武器伤害 ×1.2 |

口径与推导：

- 每次购买新增一层独立属性源（`drink:<id>`、`drink:<id>#2`…），多层**乘算叠加**；达到 `maxPurchases` 后提示 `Limit reached: 名称 [3/3]`，再交互拒绝且不扣金币；金币不足时拒绝且层数/金币/分数不变。
- 饮料影响的是属性管线（`StatBlock`）：武器类属性对当前武器与之后获得的新武器都生效；生命上限类只提升上限，当前生命值不立即回满。
- 买满 3 层的累计倍率：生命上限 `1.25³ = 1.953125`（100 → **195.3125**）；射击间隔 `0.85³ = 0.614125`（手枪 0.2→**0.1228s**，步枪 0.12→**0.0737s**）；换弹 `0.8³ = 0.512`（手枪 1.2→**0.6144s**，步枪 1.6→**0.8192s**）；移速 `1.12³ = 1.404928`（当前基础移速 3→**4.2148 单位/s**）；伤害 `1.2³ = 1.728`（手枪 20→**34.56**，步枪 25→**43.2** 单发，未计强化等其它来源）。
- 买满一种饮料的金币成本：生命 3×300=**900**、射速 3×350=**1050**、换弹 3×300=**900**、移速 3×250=**750**、伤害 3×400=**1200**；五种全部买满合计 **4800** 金币。
- 第 6 类 `Revive`（kind 4）**不在饮料机出售**，其配给由 `ReviveConfig.asset` 决定（见第 7 节）。
- 购买次数与属性层在每局开始（`Ctrl+R` 重开）清空；Play 中在饮料面板改 `Price / Max Purchases / Value` 后，对之后的购买生效，已买层数保留。
- 面板范围：Price 0~2000、Max Purchases 1~20、Value 0.1~5（步进 0.01）。

---

## 10. 按键映射：`InputConfig.asset`

| 字段 | 当前键码 | 对应按键 |
| --- | --- | --- |
| `moveUp` | 119 | W |
| `moveDown` | 115 | S |
| `moveLeft` | 97 | A |
| `moveRight` | 100 | D |
| `fireKey` | 323 | 鼠标左键（Mouse0） |
| `interactKey` | 101 | E（含按住修木板） |
| `swapKey` | 113 | Q |
| `pauseKey` | 27 | Esc |
| `nextRoundKey` | 9 | Tab（停歇时开始下一回合） |

口径：旧版 Input Manager（`activeInputHandler: 0`），`LegacyInputSource` 每帧读取这些配置；暂停时除 `pauseKey` 外输入被门控清零（`nextRoundKey` 在非 Running 阶段也无效）。**原 `reloadKey`（R 键手动换弹）已移除**：输入快照中的 `ReloadPressed` 仅保留为恒 false 的兼容成员（供未改动的 P0 原型脚本编译），主流程不再读取 R 键，武器改为弹匣打空后自动换弹。

---

## 11. 会话：`SessionConfig.asset`

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `session.core` | 配置标识 |
| `allowPauseDuringReady` | **0（false）** | 是否允许在 Ready 阶段暂停；当前流程开始会话后直接进入 Running，Ready 阶段基本不出现，属于预留开关 |
| `logPhaseTransitions` | **1（true）** | 阶段切换是否输出 `GameLog` 日志 |

---

## 12. 调试金币：`DebugConfig.asset`

| 字段 | 当前值 | 含义 |
| --- | --- | --- |
| `configId` | `debug` | 配置标识 |
| `startingGold` | **0**（金币） | 每局开局（Play / Ctrl+R）赠送给钱包的起始金币；0 表示不赠送 |

口径：仅调试用。`Debug Panel` 在 Play 中还可通过 `Current Gold + Apply`、`+100/+500/+1000/+5000`、`Set To Starting Gold`、`Set To 0` 即时改当前金币；所有调试值钳制在 **0 ~ 9,999,999**，只改金币、**不改分数**。`Starting Gold` 修改在下次运行（重开/重新 Play）生效；Live Gold 立即生效。调试完建议把 `startingGold` 改回 0。

---

## 13. HUD 文案配置：`HudTextConfig.asset`（非数值）

`configId = hud.text`，共 **60 条文本模板**（2026-12-25 新增主界面/暂停菜单 7 条；HUD 布局改版见 `docs/UI系统设计.md`），不含游戏数值，用于统一修改界面文字（详见第四批手册附录 B / HUD Text Panel）：

| 分组 | 条数 | 内容 |
| --- | --- | --- |
| Round / Status | 7 | 回合（战斗/间歇）、顶部 Tab 提示、HP、Score、Gold、Revives |
| Weapon / Buffs | 7 | 武器行格式、Reloading/DEV/MYST 后缀、双倍伤害/无限弹药、分隔符 |
| Hints | 3 | 死亡、无弹药（弹匣与备弹皆空）、间歇提示（换弹中/按 R 换弹提示已随自动换弹移除） |
| Menus | 7 | 主界面标题与开始/退出按钮、暂停菜单标题与回到首页/重新开始按钮、继续提示 |
| Interaction Prompts | 20 | 武器购买/补弹/强化、修木板、饮料（含次数后缀）、神秘箱等提示 |
| Toasts | 13 | 复活、饮料、升级、神秘箱、掉落增益、弹药补满等浮动提示 |
| Debug HUD | 3 | 左上角阶段文本与暂停/运行操作提示 |

口径：`{0}`、`{1}`… 为实时值占位符（各字段 Tooltip 有说明）；字段留空=内置默认；非法模板也会安全回退默认；`Reset All To Defaults` 恢复全部默认；Play 中修改即时生效（Revision 触发 HUD / 菜单重建）。新 HUD 顶部居中战斗显示 `roundFormat`（`第{0}天`），间歇显示 `nextRoundPrompt`（`按下TAB迎接第{0}天`，`{0}`=即将开始的天的编号）。新 UI 中文使用运行时系统动态字体（`UiFonts`，微软雅黑等），不再依赖 `LegacyRuntime.ttf`；无中文字体的机器会回退且可能缺字。

---

## 14. 生效时机速查

| 资产 | 读取/重建时机 | Play 中修改何时生效 |
| --- | --- | --- |
| `PlayerConfig` | Start 校验 + 每次 `BeginRun` | 立即（面板回调 `ReloadPlayerConfig`；当前生命值仅调低上限时收束） |
| `WeaponPistol` / `WeaponRifle` | `BeginRun` 创建武器与购买点 | 重开/新一局；新购买的武器使用当时配置 |
| `ZombieNormal` / `ZombieMutant` | Start、`BeginRun`、僵尸面板修改 | 新生成的僵尸生效，已生成僵尸保持原数值 |
| `RoundConfig` | `BeginRun` 创建 `RoundFlow` | 重开/新一局生效 |
| `UpgradeStation` / `MysteryBox` / `Revive` / `Drop` | `BeginRun` | 重开/新一局生效 |
| `Drink*` | `BeginRun` 绑定饮料机 | 面板修改后对之后购买生效（`ReloadDrinkConfigs`），已买层保留 |
| `InputConfig` | 每帧采样 | 保存后即时生效 |
| `SessionConfig` | 场景启动绑定会话时 | 重新进入 Play 生效 |
| `DebugConfig` | `BeginRun` 读 `startingGold` | 起始金币重开生效；Live Gold 立即生效 |
| `HudTextConfig` | HUD 每帧检测 Revision | 立即生效 |

---

## 15. 不在 `Assets/Configs` 的常用数值（避免找错位置）

| 数值 | 当前位置 | 当前值 |
| --- | --- | --- |
| 门开启方式与回合 | 场景门对象 `Door1` / `Door2` / `Door3` 的 Door Panel → `Opening Mode` | `door1` 付费 500；`door2` 付费 750；`door3` 为特殊门（FixedRound），`Open Round`=**6**（第 6 回合开始时自动开门、不扣金币；第 5 天清场后的整备期顶部提示「迎接最终挑战」） |
| 出怪口木板与修板参数 | 场景 `SpawnHatch_*` 的 `SpawnHatchView` | `maxBoards`=6、`repairSecondsPerPlank`=1.5s、`repairScore`=10、`interactionRadius`=1.7；`tearSecondsPerPlank`=2.5 仅旧重载回退（实际拆板用僵尸配置的 `tearSecondsPerPlank`） |
| 僵尸/子弹/掉落/敌人弹体物理参数 | 预制体与场景对象（`Zombie.prefab` 等） | 僵尸碰撞半径 0.32、子弹触发半径 0.12 等 |
| 玩家出生点 | 场景 `Player` 对象位置 | 场景摆放值 |
| 相机跟随/缩放 | `Main Camera` 的 `CameraFollow2D` + 场景字段 | 默认正交尺寸 9（范围 5~16），滚轮每格 0.8 |

---

## 16. 常见配置联动与排错

1. **回合没怪/清不了场**：检查该回合 `allowedHatchIds` 里的出怪口是否存在且已解锁；`hatch_b_1` 要等 `Door1` 付费打开，`hatch_c_1` 要等 `Door2` 付费打开；`Door3` 是特殊门，到第 6 回合自动打开（可在门 Inspector 调 `Open Round`，整备期顶部提示文案在 `HudTextConfig.asset` 的 `nextRoundPromptFinal`）；`allowedHatchIds` 留空表示全部已解锁出怪口。
2. **改了波次没效果**：`RoundConfig` 只在 `BeginRun` 读取，需要重新 Play / 按 `Ctrl+R`；`Ctrl+R` 会回到第 1 回合并清零金币、分数、饮料与强化。
3. **僵尸种类不生效**：`defaultZombieTypeId` / 覆盖项 `zombieTypeId` 必须与僵尸资产的 `configId` 完全一致（`zombie.normal` / `zombie.mutant`），且该僵尸配置需挂在 `CombatDirector.zombieConfigs` 列表中；找不到会回退首个僵尸配置。
4. **击杀不给分/金币**：确认击杀奖励配置在僵尸面板的 `Kill Score` / `Kill Gold`（命中不结算，只有击杀结算，同一只只结算一次）。
5. **改完出现红字/配置校验失败**：`CombatDirector.ValidateAndLoadConfigs` 会检查必填配置是否缺失、`configId` 是否为空或重复；按控制台 `[Config]` 日志修正。
6. **调试金币残留**：调完把 `DebugConfig.startingGold` 改回 0，避免每局开局自带金币影响正常试玩与冒烟测试。

## 17. 2D 光照（`CombatLightingRig` + `Light2D`，运行时安装）

- 场景 SpriteRenderer / TilemapRenderer 已使用 URP `Sprite-Lit-Default` 材质（`Renderer2D.m_DefaultMaterialType=0 Lit`），无需替换材质即可受 2D 光照影响。
- `CombatDirector.Start` 调 `CombatLightingRig.Install(runtimeRoot, playerView.transform)`，运行时创建（不改场景 YAML）：
  - 全局环境光 `AmbientLight`：`Light2D.Global`，颜色 (0.74, 0.8, 1.0)，强度 **0.58**（整体略暗、偏冷）。
  - 玩家光环 `PlayerAuraLight`：挂为 Player 子物体自动跟随，`Light2D.Point`，颜色 (1, 0.93, 0.82)，强度 **1.1**，内半径 1.2、外半径 5.5、falloff 0.62（玩家周围更亮、暖色）。
- 玩家子弹火光：`BulletView` 发射时给子弹对象挂 `Light2D.Point`（对象池子弹只建一次），颜色 (1, 0.62, 0.28)、基础强度 **0.9**（LateUpdate `0.86 + 0.14×sin(42t)` 轻微闪烁），外半径 2.6、falloff 0.6；回收（Stop）时关闭。
- 爆炸照亮：`LightFlashFx.Spawn(...)` 瞬时点光（二次方衰减 + 外半径略扩张后自销毁，`Time.unscaledDeltaTime` 计时）：
  - 自爆僵尸死亡爆炸：外半径 `radius×2.4`、峰值强度 2.4、暖橙 (1, 0.55, 0.22)、持续 0.45s。
  - Boss 爆炸技能：外半径 `radius×2.8`（radius=3.5 → 9.8）、峰值强度 4.6、橙黄 (1, 0.62, 0.3)、持续 0.7s。
- 运行/编译依赖：`ZombieDoomsday.Runtime.asmdef` 已添加 `Unity.RenderPipelines.Universal.Runtime` 引用；若移除 URP 包需同步删掉该引用。

---

银橙AI出品，官网 https://yinchengai.cn/，反馈邮箱：yincheng@yinchengai.cn，微信公众号：银橙AI。
