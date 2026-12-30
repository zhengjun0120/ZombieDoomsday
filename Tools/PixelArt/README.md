# 原生像素画

项目默认在原生分辨率下绘制游戏资产。AI 图仅作概念参考。轮廓、光影和纹理由整数坐标、色块和固定调色板定义。绘图程序从空白画布开始，不读取外部图片或字体。街景的碎石、窗户和笔画磨损使用固定随机种子。

| 文件 | 原生画布 | 不透明颜色数 | 绘图源文件 |
| --- | --- | ---: | --- |
| `Assets/Art/Menu/ui_menu_bg.png` | 640×360 | 92 | [dusk.py](dusk.py) |
| `Assets/Art/Menu/ui_logo_zombiedoomsday.png` | 256×80 | 13 | [title.py](title.py) |
| `Assets/Art/Hud/ui_survivor.png` | 48×48 | 15 | [gear.py](gear.py) |
| `Assets/Art/Hud/ui_weapons.png` | 64×64 | 13 | [gear.py](gear.py) |
| `Assets/Art/P0/UI/ui_crosshair.png` | 40×40 | 3 | [gear.py](gear.py) |
| `Assets/Art/Results/ui_results_bg.png` | 640×360 | 60 | [results.py](results.py) |
| `Assets/Art/Results/ui_results_title.png` | 224×60 | 11 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_round.png` | 32×32 | 5 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_kills.png` | 32×32 | 6 | [results.py](results.py) |
| `Assets/Art/Results/ui_icon_stat_score.png` | 32×32 | 8 | [results.py](results.py) |

## 角色、地图与特效

- [fighters.py](fighters.py) 以 24×32 像素为一帧。主角的上身、下身分别绘制，普通僵尸和变异僵尸分别有行走和攻击动作。五个方向经游戏内镜像组成八方向。六张图集共 150 帧，沿用 `Assets/Art/P0/Characters/` 中的切片。
- [district.py](district.py) 绘制 `Assets/Art/P0/` 中的武器、地面、墙体、区域地块、出怪口、饮料机和武器购买点。游戏中按地图位置绘制阴影和地面磨损，固定的随机种子让每次载入的细节一致。
- [fx.py](fx.py) 绘制 `Assets/Art/Combat/Resources/CombatFx/` 中的光迹、火花、烟雾、污迹、阴影、准星提示和屏幕边缘遮罩。光迹原图为 64×7 像素，亮端朝右，运行时按弹头方向旋转。

![角色方向预览](../../docs/art/combat_roster_preview.png)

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
python -B Tools/PixelArt/district.py
python -B Tools/PixelArt/fx.py
```

[ink.py](ink.py) 提供逐点、线段、矩形、多边形和椭圆绘制操作，导出前检查颜色上限与透明度。输出位于 `Builds/PixelArt/`，带 `_preview` 的是最近邻放大预览。检查原尺寸和放大效果后，用原尺寸 PNG 替换表中同名文件，保留 Unity 的 `.meta` 与切片 ID。

## 导入和检查

- 世界素材沿用 16 PPU。优先复用 [P0 调色板](../../Assets/Art/P0/README.md)，使用 Point 过滤、无压缩，关闭 Mipmap。尽量以整数倍显示，分别检查 720p 与 1080p。
- 武器图集上半格为手枪，下半格为 MK18。Unity 使用左下角原点，两格的矩形分别为 `(0,32,64,32)` 和 `(0,0,64,32)`。
- 在主菜单检查标题可读性和场景裁切。进入战斗后检查头像、初始手枪以及购买和切换步枪后的图标。
