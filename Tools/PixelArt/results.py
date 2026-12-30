# Native 32 px stat emblems, block lettering and 640 x 360 results backdrop.
from random import Random
import math
from ink import setup, poly, dot, pixel_line as line, rect, ellipse, save

black, deep, plum = '090c18', '19172a', '3f283b'
ivory, orange, red, shade = 'fff1d1', 'ff9054', 'ef4134', '962633'
lemon, gold, ochre = 'fff5aa', 'ffca49', 'c36429'
# The first light of another day, matching the day indicator on the HUD.
setup(32, 32)
for x, y, u, v in [(15, 1, 16, 5), (4, 7, 6, 9), (25, 7, 27, 9),
                   (1, 16, 4, 17), (27, 16, 30, 17)]:
    rect(gold, x, y, u, v)
dot(None, 4, 9)
dot(None, 6, 7)
dot(None, 25, 7)
dot(None, 27, 9)
ellipse(gold, 15, 18, 9, 10)
rect(None, 3, 19, 27, 30)
line(lemon, 8, 14, 10, 11, 13, 9, 17, 9)
rect(orange, 6, 17, 24, 18)
rect(orange, 1, 20, 30, 21)
rect(red, 5, 24, 26, 25)
rect(shade, 10, 28, 21, 29)
save("ui_icon_stat_round", 7, 8)

# Skull
setup(32, 32)
ellipse(shade, 15, 13, 12, 12)
rect(shade, 8, 18, 23, 29)
rect(shade, 10, 27, 21, 30)
ellipse(red, 15, 12, 12, 11)
rect(red, 5, 15, 25, 21)
rect(red, 9, 18, 21, 27)
poly('ff6651', 4, 13, 5, 7, 11, 2, 19, 2, 25, 6, 26, 12, 16, 10, 9, 14)
line('ffb477', 5, 10, 7, 6, 11, 3, 18, 3)
for x, f in [(7, 1), (23, -1)]:
    poly(deep, x, 12, x+6*f, 14, x+6*f, 17, x+4*f, 19, x, 19, x-f, 17)
    line(shade, x, 11, x+5*f, 13)
    line('ff8461', x, 20, x+3*f, 20)
poly(deep, 15, 18, 17, 22, 13, 22)
for x in [11, 15, 19]:
    rect(deep, x, 25, x, 30)
line(shade, 20, 3, 17, 7, 19, 7, 17, 10)
save("ui_icon_stat_kills", 7, 8)

# Gold star with five beveled points
setup(32, 32)
star = [(15, 1), (20, 10), (30, 12), (23, 19), (25, 29),
        (15, 24), (5, 29), (7, 19), (0, 12), (10, 10)]
poly('934623', *(v+i%2 for i, v in enumerate(a for pair in star for a in pair)))
for i, pt in enumerate(star):
    poly([gold, lemon, gold, ochre, 'f78c2b', ochre, gold, 'fa9b33', lemon, 'ffe474'][i],
         *pt, *star[(i+1)%10], 15, 16)
line(ivory, 1, 12, 10, 10, 15, 1)
line(lemon, 15, 2, 19, 10, 29, 12)
save("ui_icon_stat_score", 7, 8)

# 生存结束. Draw strokes in a local grid, then shear whole rows.
setup(224, 60)
face = set()

def stroke(x, y, w, h, offset=0):
    for j in range(h):
        u = x + 4 + (48-y-j)//6 + (offset*j)//max(1, h-1)
        for i in range(w):
            face.add((u+i, y+j+3))

stroke(8, 2, 8, 18, -8)
stroke(6, 9, 40, 7)
stroke(5, 24, 38, 7)
stroke(20, 0, 9, 45)
stroke(0, 39, 48, 7)

stroke(53, 6, 47, 7)
stroke(69, 0, 10, 26, -16)
stroke(58, 22, 8, 25)
stroke(71, 16, 27, 6)
stroke(91, 20, 8, 7, -10)
stroke(80, 25, 8, 21)
stroke(69, 28, 31, 6)
stroke(73, 40, 10, 7)

stroke(114, 1, 8, 17, -10)
stroke(104, 14, 13, 6)
stroke(117, 11, 7, 19, -13)
stroke(104, 27, 17, 6, 0)
stroke(104, 39, 18, 6, 0)
stroke(122, 7, 32, 7)
stroke(134, 0, 8, 20)
stroke(124, 17, 28, 6)
stroke(124, 26, 28, 6)
stroke(124, 28, 7, 19)
stroke(145, 28, 7, 19)
stroke(124, 40, 28, 6)

stroke(158, 5, 49, 6)
stroke(161, 14, 43, 6)
stroke(161, 16, 8, 13)
stroke(196, 16, 8, 13)
stroke(161, 24, 43, 6)
stroke(178, 0, 9, 47)
stroke(174, 30, 9, 15, -16)
stroke(182, 30, 9, 15, 16)
for x, y in [(12, 45), (42, 11), (70, 33), (105, 41), (136, 52), (158, 28), (208, 36)]:
    for j in range(6):
        face.discard((x+j, y-j))
        if j < 3:
            face.discard((x+j+1, y-j))
for x, y in [(132, 47), (148, 48), (176, 41), (186, 49), (202, 44)]:
    for j in range(8):
        face.add((x, y+j))
        if j < 4:
            face.add((x+1, y+j))
for x, y in face:
    rect(black, x-2, y-2, x+2, y+4)
for x, y in face:
    rect('574052' if x < 111 else '681125', x, y, x+1, y+3)
for x, y in face:
    ramp = ('fffedc', ivory, 'edd2b1', 'b38b84') if x < 111+(30-y)//6 else ('ff9965', 'ff4a32', 'f72d24', 'b71a2b')
    tone = 1 if y < 31 else 2
    if (x, y+1) not in face or (x+1, y) not in face:
        tone = 3
    elif (x, y-1) not in face or (x-1, y) not in face:
        tone = 0
    dot(ramp[tone], x, y)
save("ui_results_title", 4, 16)

# Open sky behind the report. Hand-picked ramps for dusk, smoke and haze.
rng = Random(715)
rand, pick = rng.randint, rng.choice
setup(640, 360)
sky = "090d1e 0f1227 17152c 211933 2c1c38 421d3a 5e1e3b 86233d ac2a3c d73637 f54936 ff693d ff9054".split()
sun = "ffed9b ffda79 ffc565 ffaa50 ff9044 ff7139 f85533".split()
for y in range(360):
    for x in range(640):
        # Keep the center cool so that the red title reads against it.
        dy = (y-213)*1.32
        heat = max(13-math.hypot((x-105)*.59, dy)/20,
                   10-math.hypot((x-568)*.44, dy)/21, y/23)
        idx = int(heat + .10*((x+y)%2))
        dot(sky[min(12, max(0, idx))], x, y)
for x in range(48, 160):
    for y in range(79, 195):
        if (x-103)**2+(y-137)**2 < 52**2:
            dot(sun[(y-85+(x+y)%2)//15], x, y)

def cloud(x, y, w, h, shadow, rim):
    for _ in range(w//3):
        dx = rand(-w//2, w//2)
        height = max(1, int(h*(1-abs(dx*1.85/w))))
        a, b = x+dx, y-rand(0, height)
        rect(shadow, a, b, a+rand(4, 24), y-rand(0, 2))
    for _ in range(w//5):
        a, b = x+rand(-w//2, w//2), y+rand(0, 3)
        line(rim, a, b, a+rand(1, 12), b)

for args in [(62, 51, 182, 17, 1, 3), (593, 55, 174, 22, 1, 3),
             (4, 80, 114, 12, 4, 6), (197, 84, 109, 10, 3, 5),
             (546, 94, 156, 15, 3, 5), (192, 107, 135, 8, 5, 8),
             (33, 119, 104, 4, 7, 10), (21, 129, 96, 3, 8, 10),
             (584, 128, 122, 13, 5, 8), (158, 142, 92, 4, 8, 10),
             (69, 161, 144, 4, 9, 11), (555, 164, 119, 7, 7, 9)]:
    x, y, w, h, base, rim = args
    cloud(x, y, w, h, sky[base], sky[rim])
for _ in range(42):
    x, y = rand(0, 640), rand(8, 89)
    dot(pick(('77404e', '77404e', 'bd7255')), x, y)

for x, y, z in [(151, 75, 1), (132, 90, 2), (115, 78, 1), (71, 101, 1), (85, 108, 2),
                (480, 114, 1), (466, 106, 1)]:
    poly(black, x-4*z, y-z, x-z, y, x, y+z, x+2*z, y-z, x+4*z, y-z,
         x+2*z, y, x, y+2*z, x-z, y+z)

# Ruined blocks and antennae receding into the red haze.
for step, ranges, wall, facade, hole in [
    (10, (169, 198), 'cb413c', 'd74b39', 'b6323d'),
    (17, (158, 209), '882037', 'a32a39', '761e39'),
    (23, (183, 215), '531b34', '662338', '36192f')]:
    for x in range(-4, 640, step):
        y = rand(*ranges)
        w = rand(step-5, step+6)
        rect(wall, x, y, x+w, 241)
        rect(facade, x, y+1, x+w*2//3, 232)
        for _ in range(rand(1, 4)):
            a = x+rand(0, w-2)
            rect(wall, a, y-rand(2, 9), a+rand(0, 2), y+1)
        for b in range(y+4, 229, 6):
            for a in range(x+2, x+w-2, 5):
                if rand(0, 4):
                    col = pick(sun[3:]) if rand(0, 14) == 0 else hole
                    rect(col, a, b, a+1, b+2)
        if step == 23:
            line(wall, x, y, x, y-rand(4, 19))
            line(wall, x-3, y-6, x+3, y-6)

# Broken utility cables
for x, y, w in [(166, 128, 4), (21, 75, 6), (460, 156, 3)]:
    poly(deep, x, y, x+w, y, x+w+11, 238, x+10, 238)
    for j in (5, 13):
        rect(deep, x-2*w, y+j, x+3*w, y+j+2)
        for u in (x-2*w+2, x+3*w-3):
            rect(deep, u, y+j-3, u+1, y+j)
    line(deep, x-2*w, y+6, x+3, y+20, x+3*w, y+6)
for x1, y1, x2, y2, sag in [(0, 80, 10, 80, 1), (11, 81, 159, 134, 27),
                            (36, 81, 177, 134, 23), (178, 134, 267, 152, 19),
                            (461, 162, 621, 186, 25), (464, 171, 545, 206, 12)]:
    for x in range(x1, x2+1):
        f = (x-x1)/(x2-x1)
        v = round(y1+f*(y2-y1)+4*f*(1-f)*sag)
        dot(deep, x, v)
        dot(plum, x, v+5)

# Cemetery skyline in three planes.
def cross(x, y, height, width, tilt, color):
    u = x+tilt
    v = y-height
    poly(color, x-width, y, u-width, v, u+width, v, x+width, y)
    a, b = x+tilt*3//4, v+height//4
    dx, dy = height//4, tilt//4
    poly(color, a-dx, b-dy-width, a+dx, b+dy-width,
         a+dx, b+dy+width, a-dx, b-dy+width)

def ground(y, color, h, crosses):
    coords = []
    for x in range(-10, 660, 4):
        crest = round(y-h*math.cos(x/99)+4*math.sin(x/14)+rand(-2, 2))
        coords.extend([x, crest])
        if rand(0, 17) == 0:
            cross(x, crest+3, rand(16, 35), 1, rand(-6, 6), color)
        for _ in range(4):
            line(color, x, crest+2, x+rand(-5, 5), crest-rand(2, 9))
    poly(color, *coords, 650, 359, 0, 359)
    for values in crosses:
        cross(*values, color)

ground(221, '35182e', 4, [(70, 226, 58, 3, 7), (118, 225, 42, 2, -6),
                           (561, 220, 45, 2, 5), (624, 223, 70, 3, -8)])
ground(252, '19162a', 20, [(36, 234, 73, 4, 8), (126, 240, 59, 3, -4),
                           (200, 270, 63, 4, 6), (500, 261, 39, 2, -8), (598, 238, 51, 2, 6)])
night, edge, ember = '080b16', '3d2536', 'c84a39'
ground(288, night, 31, [(85, 277, 85, 5, -16), (155, 290, 56, 3, 7),
                        (473, 293, 35, 2, -6), (608, 265, 64, 4, 12)])
rect(night, 0, 318, 639, 359)
for a, b, h in [(10, 264, 49), (98, 280, 37), (183, 304, 33),
                (464, 300, 45), (593, 264, 49), (637, 264, 55)]:
    ellipse(night, a, b-h, h//4, 6)
    rect(night, a-h//4, b-h, a+h//4, b)
    line(edge, a-h//4, b-h, a-h//4+3, b-h-4, a, b-h-6)
for i in range(90):
    x, y = rand(0, 640), rand(269, 319)
    if x < 219 or x > 421:
        line(pick((edge, deep, night)), x, y, x+rand(2, 14), y-2)

# A weathered grave marker, a torn strip of red cloth and a helmet.
cross(548, 283, 172, 8, 14, night)
poly('161525', 541, 257, 553, 111, 562, 112, 551, 265)
poly('201a2a', 511, 142, 601, 149, 600, 155, 510, 148)
line('ff8944', 510, 142, 601, 149)
line(ember, 553, 112, 551, 145)
line(ember, 551, 161, 543, 249)
line(edge, 511, 151, 534, 154, 548, 153)
line(edge, 557, 186, 551, 198, 549, 235)
for x, y in [(518, 149), (592, 155), (555, 158), (560, 154)]:
    rect(black, x, y, x+2, y+2)
    line('935048', x, y, x+1, y)
poly('842036', 552, 160, 569, 155, 565, 175, 578, 197, 570, 212, 572, 200, 565, 198, 558, 178)
poly('ad1d30', 549, 154, 562, 157, 567, 166, 547, 175, 528, 174, 509, 188,
     497, 190, 508, 180, 485, 185, 503, 171, 519, 158, 540, 160)
poly(red, 551, 154, 560, 157, 553, 162, 539, 167, 520, 163, 504, 173, 514, 162, 522, 158, 540, 160)
poly('69132e', 546, 166, 532, 170, 518, 169, 505, 178, 523, 173, 539, 177)
line('ff733d', 498, 175, 520, 158, 541, 160, 550, 154)
line('eb3227', 562, 175, 572, 192, 573, 202)
line('ff512b', 562, 157, 566, 163, 554, 167)
# Steel helmet
ellipse(night, 560, 112, 23, 22)
poly(night, 537, 104, 582, 115, 590, 126, 586, 131, 532, 119, 530, 114)
ellipse('1e1c30', 559, 111, 20, 19)
poly('302338', 537, 111, 541, 101, 550, 94, 566, 93, 573, 99, 556, 97, 548, 103, 546, 114)
poly('100f20', 564, 95, 577, 101, 582, 121, 549, 114, 561, 113, 573, 114, 570, 102)
poly(night, 535, 111, 584, 121, 587, 130, 532, 118)
poly('342235', 532, 114, 542, 113, 583, 122, 589, 126, 566, 121, 539, 117)
line(orange, 530, 116, 539, 113, 565, 118)
line('ffb84d', 536, 110, 541, 98, 550, 91, 559, 89)
line('d65539', 533, 112, 540, 99, 552, 92, 565, 91)
line('723244', 543, 106, 548, 99, 558, 95)
line('523042', 549, 102, 548, 106)
line(edge, 541, 119, 542, 132, 547, 137, 553, 139, 564, 134, 568, 125)
line(ember, 541, 121, 542, 131, 547, 136)
rect(edge, 560, 106, 562, 108)
dot('a35246', 560, 106)

# Clumps of grass and sparks at the feet of the monument
for x in range(497, 600):
    b = 291-round(29*math.sin((x-497)/103*math.pi))
    line(night, x, b+10, x+rand(-12, 12), b-rand(9, 35))
    if rand(0, 4) == 0:
        line(edge, x, b, x+rand(-7, 7), b-rand(1, 17))
for _ in range(135):
    x = pick((rand(0, 152), rand(488, 639)))
    y = rand(172, 326)
    dot(pick((orange, ember, shade, plum)), x, y)
save("ui_results_bg", 2, 64)
