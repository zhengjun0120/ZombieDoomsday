# 原生像素画

项目默认在原生分辨率下绘制游戏资产。AI 图仅作概念参考。轮廓、光影和纹理由整数坐标、色块和固定调色板定义。绘图程序从空白画布开始，不读取外部图片或字体。街景的碎石、窗户和笔画磨损使用固定随机种子。

| 文件 | 原生画布 | 不透明颜色数 | 绘图源文件 |
| --- | --- | ---: | --- |
| `Assets/Art/Menu/ui_menu_bg.png` | 640×360 | 70 | [dusk.py](dusk.py) |
| `Assets/Art/Menu/ui_logo_zombiedoomsday.png` | 256×80 | 13 | [title.py](title.py) |
| `Assets/Art/Hud/ui_survivor.png` | 48×48 | 15 | [gear.py](gear.py) |
| `Assets/Art/Hud/ui_weapons.png` | 64×64 | 13 | [gear.py](gear.py) |
| `Assets/Art/P0/UI/ui_crosshair.png` | 40×40 | 3 | [gear.py](gear.py) |
| `Assets/Art/Results/ui_results_bg.png` | 640×360 | 60 | [results.py](results.py) |
| `Assets/Art/Results/ui_results_title.png` | 224×60 | 11 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_round.png` | 32×32 | 5 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_kills.png` | 32×32 | 6 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_score.png` | 32×32 | 8 | [results.py](results.py) |

## 主菜单

[dusk.py](dusk.py) 在 640×360 画布上绘制夕阳废墟、尸群和 Q 版鲸鱼娘持枪近景。AI 概念图仅供观察构图，程序用手动指定的轮廓、色块和像素折线绘制，不读取参考图片。主菜单的人物与战斗头像使用独立的画稿。左侧暗部留给 Unity 叠加标题、菜单和按键提示。

![主菜单实机画面](../../docs/art/main_menu_preview.png)

## 角色、地图与特效

战斗主角参考用户提供的鲸鱼娘动图，保留[原设定图](https://github.com/TreapGoGo/deepseek-whale-girl/blob/main/characters/dafeiyu/reference-sheets/dafeiyu-mature-character-sheet.png)中的呆毛、鲸鳍、头饰和围裙。角色使用大块蓝紫色、浅蓝发梢和简化的明暗层次，绘图程序直接在空白像素网格上绘制。原图来自社区维护的[鲸鱼娘开源资产库](https://github.com/TreapGoGo/deepseek-whale-girl#代码内容与素材许可)，未打包进游戏。该仓库的 MIT 许可仅覆盖网站代码，图片使用请单独核对来源说明。

- [whale.py](whale.py) 由 [fighters.py](fighters.py) 调用。上身按瞄准方向切换，六帧步态中，长发和裙摆跟随步幅摆动，尾鳍错开一帧。侧面转头时头顶保持居中，眼睛和刘海向瞄准方向偏移。下身按移动方向切换，支撑脚的鞋底固定在第 69 行（从 0 开始）。旧场景的 16×16 待机和行走图独立绘制。
- 主角单帧 56×72，两张 336×360 图集均保持 16 PPU。战斗场景的 Player/Visual/Body 等比缩放至 0.5，局部 Y 偏移 0.09375 使鞋底保留原来的落地点。Weapon 保留在 Player/Visual 下，枪口和后坐力独立于人物缩放。
- [portrait.py](portrait.py) 在独立的 48×48 画布上逐像素绘制 HUD 头像，复用 [whale.py](whale.py) 的 15 色战斗角色调色板。白发带、鲸鳍、蓝色发梢和表情与斜向正面的战斗角色保持一致。运行 [gear.py](gear.py) 导出头像。
- [fighters.py](fighters.py) 分别绘制主角上身和下身。普通僵尸和变异僵尸沿用 24×32 单帧，分别有行走和攻击动作。五个方向经游戏内镜像组成八方向。六张图集共 150 帧，保留 `Assets/Art/P0/Characters/` 中的切片 ID。
- [exploder.py](exploder.py) 在 32×32 网格上绘制自爆僵尸。额外的横向空间用于挥爪，脚底与普通僵尸对齐。按北、东北、东、东南、南排列，每个方向行走 6 帧、挥爪 3 帧。肩背和腹部的橙红囊体随动作变亮，表示死亡时会爆炸。游戏沿用配置中的 1.5 倍体型与原有死亡爆炸特效。
- [boss.py](boss.py) 在 56×48 网格绘制首领。行走、冲刺每方向各 6 帧，近战、远程喷吐和爆炸蓄力各 3 帧。五个方向共 105 帧，西侧通过镜像补齐。使用 16 PPU，外观先乘以 32/48，再应用体型倍率。碰撞体仅应用体型倍率。
- [district.py](district.py) 绘制 `Assets/Art/P0/` 中的武器、地面、墙体、区域地块、出怪口、饮料机和武器购买点。游戏中按地图位置绘制阴影和地面磨损，固定的随机种子让每次载入的细节一致。
- [fx.py](fx.py) 绘制 `Assets/Art/Combat/Resources/CombatFx/` 中的光迹、火花、烟雾、污迹、阴影、准星提示和屏幕边缘遮罩。光迹原图为 64×7 像素，亮端朝右，运行时按弹头方向旋转。

![鲸鱼娘步态预览](../../docs/art/whale_walk.gif)

![Unity 八方向持枪](../../docs/art/whale_hero_preview.png)

![角色方向预览](../../docs/art/combat_roster_preview.png)

![自爆僵尸，上排行走，下排挥爪与拆板](../../docs/art/exploder.gif)

![首领动作，从左至右为行走、近战、喷吐、冲刺和蓄力](../../docs/art/boss.gif)

手持图用独立的像素网格绘制，沿用图标的枪托、瞄具、护木和弹匣配色。`district.py` 里的侧视图朝右，导出时枪口朝上。手枪的原点距底边 5 像素，MK18 侧视图为 12 像素，朝下时使用枪托缩短的正视图，原点距底边 4 像素。武器层缩放为 0.8 时，枪口离角色中心分别为 0.55 和 0.6 世界单位，与武器配置一致。

![Unity 中的 MK18 八方向持枪效果](../../docs/art/mk18_preview.png)

准星为独立贴图，中心点占 4×4 像素，每个方向的线条含描边占 4×12 像素。HUD 取顶部线条旋转到四个方向，随移动散布调整间距。黄色手枪箱和青色步枪箱都由 `district.py` 在 32×32 网格绘制。

## 重新绘制

Unity 直接使用已提交的 PNG。仅重绘时需要 Python 和 Pillow，本次使用 Python 3.12.10 与 Pillow 12.3.0。安装好 Pillow 后，在仓库根目录运行以下命令。

```powershell
python -B Tools/PixelArt/dusk.py
python -B Tools/PixelArt/title.py
python -B Tools/PixelArt/gear.py
python -B Tools/PixelArt/results.py
python -B Tools/PixelArt/fighters.py
python -B Tools/PixelArt/exploder.py
python -B Tools/PixelArt/boss.py
python -B Tools/PixelArt/district.py
python -B Tools/PixelArt/fx.py
```

[ink.py](ink.py) 提供逐点、线段、矩形、多边形和椭圆绘制操作，导出前检查颜色上限与透明度。输出位于 `Builds/PixelArt/`，带 `_preview` 的是最近邻放大预览。检查原尺寸和放大效果后，用原尺寸 PNG 替换表中同名文件，保留 Unity 的 `.meta` 与切片 ID。

## 导入和检查

- 世界素材沿用 16 PPU。优先复用 [P0 调色板](../../Assets/Art/P0/README.md)，使用 Point 过滤、无压缩，关闭 Mipmap。尽量以整数倍显示，分别检查 720p 与 1080p。
- 武器图集上半格为手枪，下半格为 MK18。Unity 使用左下角原点，两格的矩形分别为 `(0,32,64,32)` 和 `(0,0,64,32)`。
- 在主菜单检查标题可读性和场景裁切。进入战斗后检查头像、初始手枪以及购买和切换步枪后的图标。
