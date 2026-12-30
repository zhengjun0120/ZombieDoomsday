from portrait import portrait
import math
from ink import setup, poly, pixel_line, rect, ellipse, dot, band, save
from random import Random
rng = Random(144)
rand, choose = rng.randint, rng.choice
canvas = setup(640, 360)
K, N, Q, U, Y = '090c19 111427 1a1b31 28253d 41334b'.split()
L, D, Z, O, B, R, A, F, I = '63374b 8a3746 bf3440 e83831 fe5232 ff793e ffad50 ffda77 fff1b5'.split()
rose = 'e16b55'
# Sunset. Limited ramps with thin ordered transitions at the color breaks.
sky = '591533 751630 951934 b42132 d32b2c e83831 f24630 fe5232 ff6635 ff793e ff9251'.split()
sun = 'fff1b5 ffe998 ffda77 ffc763 ffad50 ff9343 ff793e'.split()
rect('a6444b', 0, 0, 639, 359)
for y in range(225):
    for x in range(200, 640):
        t = int(math.hypot((x-495)*.8, (y-165)*1.32))
        idx = max(0, 10-(t+((x+y)%2)*3)//24)
        dot(sky[idx], x, y)
for x in range(425, 568):
    for y in range(33, 178):
        if (x-496)**2+(y-105)**2<=69**2:
            dot(band(sun, y-36+(2 if (x+y)%2 else 0), 138), x, y)

def cloud(x, y, w, h, base, light):
    # Long broken edges, with short fragments of light below.
    for _ in range(w//7):
        dx = rand(-w//2, w//2)
        hh = max(1, int(h*(1-abs(dx*1.8/w))))
        a, b = x+dx, y+rand(-hh, 0)
        rect(base, a, b, a+rand(5, 22), b+rand(0, hh//2))
    for _ in range(w//6):
        a = x+rand(-w//2, w//2)
        b = y+rand(0, 3)
        pixel_line(light, a, b, a+rand(1, 17), b)
for x, y, w, h, b, t in [
    (319, 47, 150, 14, '951934', O), (398, 23, 85, 6, 'b42132', B),
    (573, 19, 140, 12, '751630', 'd32b2c'), (598, 64, 119, 9, 'd32b2c', B),
    (322, 88, 181, 9, 'd32b2c', B), (384, 62, 112, 5, O, R), (594, 76, 94, 5, O, R),
    (436, 82, 58, 2, R, F), (561, 101, 78, 4, B, A), (309, 116, 190, 14, 'b42132', O),
    (407, 123, 154, 6, O, R), (410, 132, 117, 2, B, A), (550, 137, 118, 6, O, R),
    (545, 150, 202, 6, B, A), (355, 157, 165, 6, 'd32b2c', B)]:
    cloud(x, y, w, h, b, t)
for x, y, z in [(422, 52, 2), (437, 62, 1), (399, 36, 1), (541, 39, 1), (414, 71, 1)]:
    poly(N, x-z*4, y-2*z, x-z, y-z, x, y, x+2*z, y-z, x+4*z, y-z, x+z, y+z, x, y+2*z, x-z, y)

# Wildfire plume
for i in range(44):
    x = 377-i+int(7*math.sin(i/3))
    y = 162-i*3
    w = rand(4, 9)+i//4
    for j in range(4):
        a = x+rand(-w, w)
        b = y+rand(-6, 6)
        col = choose([D, '992438', '842137', 'a52837']) if i>3 else choose([B, O, 'a52837'])
        if i>31:
            col=choose(['951934', 'b42132', 'a52837'])
        ellipse(col, a, b, w//2, w//3)
        pixel_line(col, a-12, b+1, a+3, b+1)
for _ in range(45):
    dot(choose([B, A, F]), rand(362, 388), rand(125, 162))

# Damaged towers. The bottom floors disappear into smoke.
def tower(x, y, w, depth, ruin=False):
    face, shade, hole, edge = [
        ('c9514a', 'b63c43', 'af3740', 'ee7051'),
        ('983a45', '843244', '74263c', 'e45e48'),
        ('652b40', '4c253d', '442038', 'bd4b44'),
        ('412039', '2e1b33', '211a2d', '9a4142'),
        ('282036', '1a182c', '0e1121', '734052')][depth]
    side = max(2, w//4)
    gap = depth*2+3
    flip = x>496
    a, b = (x, x+w-side) if flip else (x+side, x+w)
    rect(shade, x, y, x+w, 229)
    rect(face, a, y, b, 229)
    pixel_line(edge, a if flip else b, y, a if flip else b, 218)
    for i in range(rand(1, 4)):
        u = rand(x, x+w-2)
        rect(shade, u, y-rand(1, gap), u+rand(0, 2), y)
    if depth>1:
        rect(shade, x-1, y-1, x+w+1, y+1)
        pixel_line(edge, x, y-1, x+w, y-1)
        for i in range(5):
            u = rand(x+1, x+w-2)
            pixel_line(hole, u, y-2, u, y-rand(3, gap+3))
    for v in range(y+4, 223, gap+3):
        if depth>=3:
            rect(shade, a, v+gap-1, b, v+gap)
            pixel_line(edge, a, v+gap-1, b, v+gap-1)
        for u in range(a+2, b-gap//2, gap):
            if rand(1, 9)==1:
                continue
            lit = rand(1, 13)==1
            t = choose([R, A, B]) if lit else hole
            rect(t, u, v, u+gap//2, v+gap-3)
            if depth>=2:
                pixel_line(shade, u+1, v, u+gap//2, v)
                if lit:
                    pixel_line(F, u, v+2, u, v+gap-3)
                if depth>2 and rand(0, 2):
                    pixel_line(face, u+gap//4, v, u+gap//4, v+gap-3)
        if ruin and rand(0, 2)==1:
            rect(hole, a, v-2, a+rand(5, 13), v+gap)
        if depth>=3:
            for i in range(rand(2, 6)):
                u = rand(a, b-2)
                pixel_line(shade, u, v+gap, u, v+gap+rand(1, 6))
    if ruin:
        for i in range(8):
            u = rand(a, b)
            pixel_line(hole, u, y, u, y+rand(1, 10))
    for i in range(w//5):
        u = rand(x, x+w)
        v = rand(y+3, 219)
        dot(edge, u, v)
for i in range(239, 640, 11):
    tower(i, rand(150, 195), rand(9, 18), 0)
for args in [(335, 149, 18, 1), (383, 159, 21, 1), (406, 174, 18, 1), (442, 164, 23, 1), (530, 149, 22, 1), (549, 131, 21, 1), (567, 163, 20, 1),
             (310, 127, 28, 2), (334, 158, 19, 2), (352, 144, 14, 2), (367, 153, 21, 2), (386, 180, 11, 2),
             (270, 95, 34, 3, True), (300, 164, 20, 3), (568, 111, 33, 3, True), (603, 64, 49, 4, True)]:
    tower(*args)
for x, y in [(372, 151), (380, 154), (326, 181), (614, 143), (589, 169)]:
    for i in range(12):
        u = x+rand(-6, 6)
        v = y-rand(1, 10)
        poly(B, u-2, y, u, v, u+2, y)
        pixel_line(A, u, y, u+1, (v+y)//2)
        dot(F, u, y-1)
        dot(R, u, v-4)
for y in range(180, 229):
    for x in range(267, 640):
        haze = int((y-180+2*((x+y)%2))//13)
        if haze>0:
            col = canvas.getpixel((x, y))
            if col[0]<160:
                ramp = ['5c3046', '7c3745', 'a04348', 'b34b49', 'be5751']
                dot(ramp[min(4, haze-1+col[0]//69)], x, y)
for j in range(102):
    x = rand(283, 630)
    y = rand(193, 232)
    pixel_line(choose(['a6444b', 'be5751', rose]), x, y, x+rand(1, 18), y)

# Utility lines and crows
def cable(a, b, c1, h, slack, t):
    for x in range(a, c1+1):
        f = (x-a)/(c1-a)
        dot(t, x, round(b+f*(h-b)+4*f*(1-f)*slack))
for x, y, w, col in [(429, 157, 2, '662842'), (409, 133, 3, '4c2037'), (303, 66, 6, N)]:
    poly(col, x, y, x+w, y, x+w-7, 229, x-7, 229)
    for i in [7, 16]:
        rect(col, x-w*2, y+i, x+3*w, y+i+w//2)
        for a in [x-2*w+1, x+w*2+1]:
            rect(col, a, y+i-w//2-1, a+w//2, y+i)
    pixel_line(col, x-2*w, y+7, x, y+7+2*w, x+3*w, y+7)
    pixel_line(rose, x+w, y, x+w-6, 195)
for i in [0, 3, 8]:
    cable(294, 73+i, 405, 140+i, 17+i//2, N)
    cable(319, 73+i, 419, 140+i, 12, '321a32')
    cable(412, 140+i, 436, 164+i, 7, '51253a')
    cable(202, 44+i, 299, 73+i, 6, K)
cable(225, 0, 521, -11, 53, K)
cable(260, 0, 489, -9, 49, N)
cable(543, -12, 680, 12, 30, N)
for x, y in [(292, 73), (302, 72), (312, 72), (407, 140)]:
    ellipse(K, x, y-3, 2, 2)
    pixel_line(K, x, y-3, x+3, y-5)
    pixel_line(K, x, y, x-3, y+3)

# Flooded intersection, with broken reflections of the bright skyline.
rect('703046', 200, 229, 639, 359)
road = ['472339', '53263e', '713348', '883b4a', 'a3464b', 'bc4948']
for y in range(229, 360):
    v = (y-229)
    tone = max(0, 4-v//26)
    rect(road[tone], 200, y, 639, y)
    for i in range(34):
        x = rand(240, 640)
        w = rand(2, 18+v//5)
        col = road[min(5, max(0, tone+rand(-3, 2)))]
        rect(col, x, y, x+w, y+rand(0, 1))
    for i in range(6):
        x = rand(386-v//2, 475+v//2)
        pixel_line(choose([Z, B, 'cf5448', rose]), x, y, x+rand(3, 24), y)
    if rand(0, 7)>1:
        u = rand(419-v//3, 436+v//5)
        for t in [B, R, A, choose([A, F, I])]:
            pixel_line(t, u-rand(1, 19), y, u+rand(2, 16), y)
for x, y in [(295, 235), (338, 240), (355, 246), (385, 238), (469, 250), (574, 238), (611, 254)]:
    for j in range(32):
        a = x+rand(-4, 2)
        b = y+j
        pixel_line(choose([U, Y, L]), a-rand(0, 7), b, a+rand(4, 10), b)
for i in range(110):
    x, y = rand(245, 640), rand(230, 340)
    pixel_line(choose([U, Y, L, 'b75a55']), x, y, x+rand(2, 31), y)
for i in range(80):
    x, y = rand(268, 640), rand(237, 345)
    w = rand(1, 6)
    poly(choose([K, N, U, Y]), x-w, y, x, y-w//2, x+w, y)
    pixel_line(choose([L, Y, rose]), x, y-w//2, x+w, y)

# The horde. Offset the heads and hands individually to break the rhythm.
def walker(x, y, size, lean, coat, skin, glow, grasp=False):
    scale = size/80
    def coords(points):
        return [round((y-size+t*scale) if i%2 else (x+(lean*max(0, 1-points[i+1]/60)+t)*scale))
                for i, t in enumerate(points)]
    def shape(t, *a):poly(t, *coords(a))
    def line(t, *a):pixel_line(t, *coords(a))
    shade = choose(['452438', '59283a', '562237']) if size>45 else coat
    # Legs, shredded hems and loose sleeves
    shape(coat, -11, 40, 10, 39, 11, 56, 6, 73, 10, 76, 10, 78, 1, 78, 1, 66, 3, 57, 0, 49, -7, 58, -13, 75, -12, 79, -24, 79, -23, 76, -19, 74, -14, 55)
    shape(shade, -10, 45, -3, 48, -12, 56, -17, 71, -15, 55)
    shape(shade, 6, 44, 10, 48, 8, 58, 5, 56, 7, 54)
    shape(coat, -8, 11, -16, 15, -22, 26, -21, 35, -17, 32, -13, 25, -10, 44, -7, 42, -6, 47, 1, 41, 4, 46, 9, 42, 13, 44, 10, 29, 15, 16, 6, 11)
    shape(shade, -14, 16, -8, 12, -3, 19, 2, 29, -3, 38, -8, 39, -10, 22, -16, 29)
    shape(shade, 8, 14, 13, 16, 9, 31, 11, 38, 5, 35, 3, 26)
    shape(skin, -20, 30, -16, 31, -20, 44, -18, 48, -21, 51, -22, 47, -24, 52, -26, 48, -24, 43)
    if grasp:
        shape(coat, 10, 15, 17, 16, 25, 12, 28, 18, 18, 25, 11, 24)
        shape(skin, 24, 13, 29, 11, 32, 7, 35, 8, 39, 10, 36, 14, 31, 14, 27, 19)
        for a in [(30, 10, 31, 4, 34, 2), (33, 9, 37, 5, 41, 6), (36, 10, 42, 9, 44, 12), (35, 12, 40, 14, 39, 17)]:
            line(skin, *a)
        line(glow, 11, 14, 17, 15, 24, 11, 27, 11, 31, 6, 32, 4)
        shape(Y, -6, 14, -13, 15, -18, 25, -14, 24, -12, 22, -10, 32, -12, 40, -4, 36, -1, 28)
        shape(Y, 9, 14, 14, 16, 10, 27, 8, 26, 10, 39, 3, 34)
        line(L, -7, 17, 0, 25, 8, 17)
        line(K, 1, 24, -2, 33, -6, 34)
        line(D, -11, 29, -8, 30, -7, 33)
        line(U, -10, 18, -7, 23, -3, 24)
        line(K, 6, 27, 10, 26)
        line(K, -21, 32, -17, 32, -15, 34)
        line(D, -21, 36, -19, 41)
        line(skin, -20, 45, -17, 45, -16, 49)
        line(skin, -22, 46, -22, 51)
        line(glow, -17, 56, -21, 69)
    else:
        shape(coat, 12, 15, 18, 19, 17, 29, 24, 42, 20, 47, 15, 38, 11, 33, 10, 24)
        line(coat, 21, 40, 26, 45, 25, 49)
    shape(skin, -8, 5, -5, 2, 1, 0, 7, 3, 8, 10, 4, 18, -2, 17, -7, 12)
    shape(coat, -9, 8, -8, 3, 0, 0, 6, 2, 7, 5, 1, 4, -1, 7, -2, 5, -6, 10)
    line(glow, -8, 11, -15, 14, -21, 25)
    line(glow, -6, 3, 0, 0, 5, 1, 8, 6)
    if size>50:
        shape(L, -3, 12, 0, 10, 4, 11, 4, 16, 0, 18, -3, 16)
        shape(K, -2, 13, 2, 12, 3, 16, -2, 16)
        line(D, 1, 16, 2, 20)
        line(shade, 0, 6, -2, 11, 1, 10)
    for a in [-4, 4]:
        u, v = coords([a, 8])
        dot(A, u, v)
        if size>49:
            dot(F, u+1, v)
            dot(B, u, v+1)
    for j in range(5):
        line(choose([K, U, Y]), -22+rand(-6, 2), 80, 8+rand(-2, 7), 80)

for i in [307, 319, 342, 351, 371, 389, 400, 409, 426, 441, 461, 473, 552, 561, 575, 594, 623]:
    walker(i, rand(228, 234), rand(21, 40), rand(-8, 6), '743047', '59253b', 'd6614a')
for args in [(326, 241, 55, 6), (397, 239, 43, -2), (450, 240, 50, -4), (575, 242, 47, 8), (607, 246, 65, -6)]:
    walker(*args, '351e33', '201827', 'ed6c45')
walker(361, 253, 82, -2, N, K, R, True)

# Shattered foreground, bits of rebar and luminous edges.
def slab(x, y, w, h):
    poly(K, x, y+6, x+w//3, y, x+w, y-3, x+w+3, y+h, x+1, y+h+4)
    poly(Q, x, y+6, x+w//3, y, x+w, y-3, x+w-7, y+6, x+3, y+10)
    poly(U, x+4, y+4, x+w//3, y, x+w-4, y-3, x+w-10, y, x+12, y+6)
    pixel_line(rose, x, y+6, x+w//3, y, x+w-1, y-3)
    for _ in range(int(w*.4)):
        a = rand(x+4, x+w-3)
        b = y+rand(-1, 7)
        pixel_line(choose([N, U, Y, L]), a, b, a+rand(1, 5), b)
    for _ in range(w//7):
        a = rand(x+4, x+w-3)
        b = y+rand(6, 10)
        pixel_line(choose([N, Q, U]), a, b, a-1, b+rand(3, 11))
for x, y in [(294, 262), (596, 259), (618, 251), (273, 274), (608, 268)]:
    slab(x, y, 42, 22)
for i in range(14):
    slab(rand(260, 631), rand(319, 349), rand(18, 77), 48)
for x, y in [(322, 336), (577, 322), (598, 330), (626, 301)]:
    for i in range(3):
        pixel_line(N, x+i, y, x+8+i, y-23, x+22+i, y-29, x+23+i, y-16)
    pixel_line(R, x+7, y-23, x+22, y-30)
slab(589, 307, 69, 64)
slab(412, 326, 162, 36)
slab(430, 336, 90, 32)
slab(557, 337, 50, 32)
slab(328, 350, 93, 42)
# Wrecked sedan
poly(N, 238, 201, 265, 191, 292, 193, 309, 216, 331, 226, 334, 243, 328, 248, 244, 246)
poly(Y, 243, 202, 270, 193, 291, 195, 305, 217, 312, 219, 290, 234, 240, 235)
poly(K, 263, 198, 276, 197, 280, 213, 262, 213)
poly(Q, 282, 198, 290, 198, 303, 215, 286, 213)
pixel_line(rose, 253, 194, 269, 192, 292, 194, 310, 216, 330, 225, 331, 226)
pixel_line(L, 280, 197, 284, 214, 307, 216, 311, 237)
pixel_line(N, 264, 217, 305, 219, 312, 238)
pixel_line(N, 281, 219, 284, 233)
rect(K, 267, 220, 274, 221)
rect(U, 261, 224, 283, 227)
poly(L, 311, 221, 329, 226, 329, 231, 315, 230)
pixel_line(rose, 317, 225, 329, 227)
for a in [269, 306]:
    ellipse(K, a, 241, 10, 13)
    ellipse(Q, a, 242, 5, 8)
    ellipse(N, a, 242, 3, 5)
    pixel_line(L, a+1, 235, a+4, 238, a+5, 243)
for i in range(7):
    slab(rand(245, 321), rand(247, 256), rand(12, 27), 10)

# Broken wall, framing the menu.
poly(K, 0, 0, 363, 0, 337, 14, 326, 11, 316, 26, 307, 20, 287, 49, 282, 81, 273, 87, 270, 131, 262, 147, 267, 171, 262, 222, 269, 230, 269, 270, 278, 284, 281, 321, 314, 359, 0, 359)
poly(N, 218, 0, 360, 0, 342, 11, 309, 17, 285, 49, 275, 85, 269, 114, 259, 127, 246, 133, 225, 132, 238, 116, 249, 115, 258, 96, 261, 62, 273, 27, 242, 30)
poly(Q, 266, 54, 278, 26, 306, 14, 289, 42, 283, 69, 273, 89, 259, 110, 268, 80)
poly(U, 273, 71, 280, 39, 291, 33, 284, 48, 283, 63, 277, 69, 275, 81)
pixel_line(R, 303, 26, 287, 49, 283, 81, 273, 87, 271, 117)
poly(N, 229, 156, 258, 138, 265, 156, 263, 214, 266, 234, 277, 289, 297, 359, 177, 359, 203, 333, 220, 307, 247, 297, 254, 265, 241, 279, 224, 276, 249, 245, 251, 178)
poly(Q, 237, 270, 257, 236, 253, 199, 261, 173, 266, 231, 275, 282, 269, 314, 260, 289, 258, 260)
pixel_line(rose, 264, 200, 262, 222, 269, 230, 270, 266, 278, 284)
def brick(x, y):
    rect(K, x, y, x+22, y+8)
    rect(choose([U, Q, '37243a']), x+1, y+1, x+21, y+7)
    pixel_line(Y, x+2, y+1, x+15, y+1)
    for j in range(3):
        a = x+rand(1, 15)
        b = y+rand(2, 6)
        pixel_line(N, a, b, a+rand(1, 6), b)
for x, y in [(237, 127), (247, 118), (253, 109), (253, 133), (232, 136), (245, 145), (248, 154), (247, 251), (253, 260), (254, 269), (237, 278), (255, 284), (269, 333), (261, 342)]:
    brick(x, y)
for i in range(100):
    x = rand(236, 275)
    y = rand(28, 344)
    if x<259 or y<88 or y>242:
        pixel_line(choose([K, N, Q, U]), x, y, x+1, y-rand(1, 7))
for yy in range(0, 360, 9):
    if yy<60 or yy>218:
        for i in range(3):
            x = rand(-6, 38)
            pixel_line(N, x, yy, x+rand(1, 24), yy)
for x, y in [(10, 0), (26, 0), (-18, 9), (0, 18), (44, 9), (32, 341), (5, 313), (18, 322), (-4, 331), (63, 349)]:
    rect(N, x, y+1, x+21, y+7)
for i in range(3):
    cable(98+i*22, -6, 260, -3, 29+8*i, N)
def board(x, y, w, dy):
    poly(K, x, y, x+w, y+dy, x+w, y+dy+19, x, y+19)
    poly('402334', x, y, x+w, y+dy, x+w, y+dy+14, x, y+14)
    pixel_line(L, x, y, x+w, y+dy)
    for _ in range(w//3):
        j = rand(3, w-7)
        n = rand(2, min(24, w-j))
        v = y+int(dy*j/w)+rand(1, 12)
        pixel_line(choose([N, U, L, '512639']), x+j, v, x+j+n, v+int(dy*n/w))
    for a in (8, w-10):
        b = y+round(dy*a/w)+6
        rect(K, x+a-1, b-1, x+a+2, b+2)
        rect(Y, x+a, b-1, x+a+1, b)
        dot('af6660', x+a, b-1)
board(239, 18, 112, -28)
board(566, 13, 105, -31)
board(189, 353, 116, -49)
board(221, 331, 94, 29)
for _ in range(34):
    x = choose([rand(3, 52), rand(215, 267), rand(293, 636)])
    y = rand(2, 348)
    dot(choose([R, Z, L]), x, y)

# Blue whale survivor, backlit by the setting sun.
ink, navy, blue, fold, silk, azure = '101529 161e40 223466 324e91 4a73ba 81bcf3'.split()
violet, dusk, lace, pearl = '4a4268 796996 b8abcf f8e6e2'.split()
warm, skin = '713133 d4683d'.split()
ellipse(K, 498, 330, 65, 5)


def curve(*coords):
    # Cubic paths snapped to pixel centres, sharing endpoints.
    pts = list(zip(coords[::2], coords[1::2]))
    result = []
    for i in range(0, len(pts)-1, 3):
        for j in range(41):
            t, u = j/40, 1-j/40
            for a,b,c,d in zip(*pts[i:i+4]):
                result.append(round(a*u**3+3*b*t*u*u+3*c*u*t*t+d*t**3))
    return result


def arc(color, *coords):
    pixel_line(color, *curve(*coords))


def shape(color, *coords):
    poly(color, *curve(*coords))


# White stockings and ankle straps.
def mirrored(points):
    return [v if i%2 else 497+v*sign for i,v in enumerate(points)]

def patch(col, *points):
    poly(col, *mirrored(points))

def trim(col, *points):
    pixel_line(col, *mirrored(points))

for sign in (-1, 1):
    patch(K, 2,218, 25,219, 21,257, 23,270, 20,291, 19,307, 28,322, 27,328, 7,328, 6,317, 9,306, 6,281, 7,262, 4,247)
    patch(violet, 4,225, 23,224, 19,258, 21,269, 17,305, 11,309, 8,279, 9,260)
    patch(dusk, 11,246, 21,240, 18,258, 20,271, 16,303, 13,306, 11,279, 14,264, 10,258)
    trim(lace, 20,255, 22,270, 19,291, 18,302)
    trim(A, 21,255, 23,270, 20,293)
    trim(warm, 7,266, 7,283, 9,299)
    patch(K, 8,303, 19,302, 21,313, 29,321, 30,327, 17,328, 15,324, 14,328, 6,328, 6,318)
    patch(navy, 9,304, 18,304, 21,315, 27,322, 26,324, 18,323, 13,319, 8,320)
    trim(fold, 10,306, 17,305, 18,313, 23,319)
    trim(skin, 20,310, 21,314, 28,321, 29,325)
    trim(K, 9,296, 20,295, 20,298, 9,299, 9,297, 19,296)
    trim(A, 18,295, 20,295, 20,298, 18,298)
    trim(blue, 9,321, 9,326)
    patch(dusk,10,300,17,300,20,312,17,316,11,315)
    patch(lace,12,302,16,302,18,312,14,314)
    patch(blue,12,318,19,316,25,321,22,322,15,321)
    trim(silk,14,318,18,317,20,318)
    trim(skin,12,325,27,325)
    trim(A,17,295,20,296,20,299,17,299,17,296)
    trim(violet,9,279,13,294)
    trim(lace,17,271,16,280)

# Tail curves behind the right edge of the skirt.

shape(K, 511,161, 586,164, 587,210, 574,221, 594,222, 615,249, 610,273,
          599,254, 580,260, 569,237, 559,256, 530,251, 524,270,
          521,249, 537,225, 561,220, 557,202, 525,198, 536,165)
shape(blue, 512,163, 583,165, 586,210, 571,223, 593,223, 609,248, 609,267,
          594,251, 575,254, 569,232, 558,252, 536,249, 526,265,
          526,245, 539,226, 564,222, 560,200, 529,194, 537,167)
shape(fold, 519,165, 578,171, 584,202, 570,218, 573,195, 546,195, 542,169)
shape(fold, 568,224, 588,221, 604,245, 608,265, 594,247, 574,256, 568,224)
shape(fold, 567,224, 553,236, 540,227, 527,263, 541,247, 562,253, 567,224)
shape(silk, 567,232, 555,251, 538,243, 526,264, 541,249, 561,252, 567,232)
shape(silk, 571,235, 581,248, 598,244, 608,265, 593,251, 580,253, 571,235)
arc(azure, 528,261, 541,249, 561,251, 567,234)
arc(azure, 572,239, 584,254, 600,250, 608,266)
arc(silk, 556,176, 578,186, 577,203, 572,211)
arc(R, 573,222, 598,225, 614,258, 610,272)
for x,y in ((554,239),(548,243),(545,240),(584,243),(592,244),(571,196),(568,191)):
    pixel_line(azure, x,y, x+1,y+1)
# Lace underskirt and pleated dress with gold scallops.
for layer in (1,0):
    for i in range(21):
        x = 429+i*7+layer*2
        y = 238-round((x-498)**2/245)+layer*9
        poly(K, x-5,y-13, x+5,y-13, x+6,y, x+1,y+4, x-5,y+2)
        poly(dusk if layer else lace, x-4,y-13, x+3,y-13, x+4,y, x+1,y+3, x-4,y+1)
        pixel_line(lace if layer else pearl, x-1,y-9, x-3,y, x+1,y+2)
        pixel_line(skin if layer else pearl, x-2,y, x,y+1)
shape(K, 478,157, 454,165, 437,188, 422,218, 460,244, 536,244, 575,218, 561,187, 537,166, 515,156)
for i in range(11):
    x = 426+i*13
    y = 235-round((x-498)**2/264)
    top = 479+i*3
    poly(navy, top,161, x,y-1, x+9,y, top+3,161)
    poly(blue, top,167, x+1,y-3, x+6,y-2)
    pixel_line(fold, x+2,y-6, x+round((top-x)*.35),y-24)
for i in range(141):
    x = 428+i
    y = 233-round((x-498)**2/264)
    dot(skin, x,y)
    dot(dusk, x,y-2)
    dot(warm, x,y-5+round(2*math.cos(i*.45)))
    if i%14==0:
        pixel_line(A, x-2,y-5, x,y-10, x+2,y-5, x,y-3, x-2,y-5)
        dot(F,x,y-6)
pixel_line(A, 423,218, 440,189, 460,170, 480,157)
pixel_line(R, 574,218, 558,188, 537,168, 517,156)
# Hair silhouette and ribbon-like waves.
shape(K, 497,68, 519,68, 518,91, 524,109, 530,124, 554,142, 538,168,
      523,179, 521,156, 501,166, 466,157, 466,185, 448,162,
      438,144, 469,128, 473,103, 476,81, 480,68, 497,68)
for sign in (-1,1):
    def wave(col, *points):
        arc(col, *mirrored(points))

    def lock(col, *points):
        shape(col, *mirrored(points))

    wave(K, 19,95, 18,124, 69,139, 46,167)
    wave(skin, 21,103, 28,127, 68,144, 46,167)
    lock(navy, 0,70, 24,71, 18,100, 29,118, 41,134, 57,156, 36,170,
         38,166, 39,159, 36,156, 34,168, 14,156, 0,166)
    lock(blue, 1,72, 17,72, 20,89, 22,106, 23,126, 59,146, 37,166,
         48,149, 26,130, 27,129, 48,166, 21,149, 1,164)
    lock(fold, 12,108, 17,132, 58,152, 31,170, 43,150, 8,143, 12,108)
    lock(silk, 18,127, 24,139, 48,151, 34,167, 39,149, 21,148, 18,127)
    wave(azure, 24,138, 30,147, 42,150, 35,164)
    wave(R, 12,73, 25,78, 19,100, 31,117, 39,131, 59,147, 40,169)
    wave(F, 23,105, 28,118, 36,124, 41,135)
    wave(blue, 24,121, 49,144, 27,165, 48,172)
    wave(silk, 40,159, 42,168, 47,172, 51,167)
    wave(K, 20,99, 21,114, 38,119, 33,129)
    lock(blue, 1,83, 25,91, 6,117, 25,137, 44,167, 10,146, 0,164)
    lock(fold, 6,111, 10,137, 41,144, 17,157, 27,145, 1,142, 6,111)
    wave(silk, 8,127, 9,141, 30,147, 13,154)
    wave(navy, 14,99, 8,129, 33,121, 31,147)
    wave(fold, 17,101, 17,128, 42,133, 42,147)
    wave(fold, 5,94, 4,124, 1,134, 14,142)
    wave(navy, 2,97, 11,111, -9,135, 4,144)
    wave(silk, 15,140, 21,144, 24,148, 19,151)
# Loose locks lift to the left, catching the light over the shoulder.
shape(K, 473,105, 468,130, 427,125, 443,162, 428,149, 431,140, 418,142,
      429,136, 441,144, 441,142, 441,127, 465,125, 473,105)
shape(blue, 472,110, 468,132, 434,125, 441,158, 430,143, 444,129, 451,127,
      458,123, 464,122, 472,110)
shape(fold, 472,114, 464,136, 434,129, 440,152, 436,131, 461,131, 472,114)
arc(silk, 468,121, 462,129, 435,132, 440,152)
arc(A, 473,105, 461,128, 444,122, 437,140)
arc(skin, 437,152, 419,125, 450,134, 457,115)
arc(K, 467,113, 454,133, 417,121, 426,144)
arc(R, 464,115, 452,130, 417,122, 425,144)
shape(blue, 466,130, 460,151, 430,145, 421,156, 430,141, 446,151, 466,130)
arc(silk, 457,141, 446,148, 428,145, 424,153)
arc(fold, 462,135, 454,153, 424,149, 434,164)
arc(R, 436,166, 426,158, 441,153, 449,154)
arc(K, 504,112, 504,151, 464,133, 478,165)
shape(fold, 503,119, 502,145, 464,140, 483,165, 475,144, 505,149, 503,119)
arc(silk, 499,134, 493,144, 473,142, 481,163)
arc(azure, 494,139, 489,142, 486,142, 481,147)
arc(navy, 514,123, 516,143, 475,144, 498,158)
arc(fold, 517,128, 516,145, 484,146, 498,156)
arc(silk, 515,139, 511,145, 488,149, 499,155)
arc(azure, 505,147, 501,148, 496,151, 497,153)
arc(K, 523,109, 536,124, 564,119, 555,143)
arc(R, 523,108, 540,123, 564,119, 556,141)
arc(F, 525,110, 530,115, 543,117, 547,119)
arc(fold, 529,120, 561,139, 540,153, 559,157)
arc(silk, 546,137, 549,143, 548,154, 558,156)
# Lace bib with a pleated edge, cinched into the waistband.
for i in range(25):
    t = math.pi*i/24
    x = round(497+44*math.cos(t))
    y = round(165+45*math.sin(t))
    ellipse(K,x,y,6,7)
    ellipse(dusk,x,y,5,6)
    ellipse(lace,x,y+2,4,3)
    pixel_line(pearl,x-2,y+3,x+1,y+5,x+3,y+3)
shape(violet, 475,154, 456,160, 450,182, 455,192, 471,219, 516,218, 536,195,
      545,179, 530,157, 518,154)
shape(dusk, 477,155, 457,163, 453,179, 458,190, 468,210, 510,217, 532,197,
      542,181, 530,160, 516,155)
shape(lace, 478,158, 473,164, 449,179, 471,197, 484,204, 513,211, 529,197,
      533,186, 524,165, 516,159)
poly(dusk, 473,159, 486,161, 465,188, 472,174, 461,181)
poly(violet, 476,160, 482,161, 472,172)
poly(dusk, 509,159, 524,163, 532,187, 519,173, 520,183)
poly(pearl,486,163,494,164,479,190,483,175)
arc(pearl,466,193,478,205,509,211,529,196)
# Little whale embroidered on the apron.
ellipse(blue,512,191,6,4)
poly(blue,515,191,520,190,521,187,525,187,523,190,524,193,520,192,514,195)
pixel_line(pearl,508,193,511,194,514,194)
dot(pearl,509,190)
pixel_line(blue,511,185,509,182,507,183)
pixel_line(fold,513,185,514,180,516,181)

shade, blush, face = '893249 ec7362 ffaf79'.split()
# Detached sleeves, frills and a lowered sidearm.
poly(K, 477,103, 515,103, 533,114, 538,138, 520,157, 475,157, 459,137, 466,115)
for sign in (-1, 1):
    patch(warm, 21,108, 32,115, 37,137, 21,137)
    patch(skin, 28,118, 33,120, 37,133, 30,132)
    patch(blush,24,111,30,115,34,124,32,128,24,126)
    trim(A,29,114,34,122,34,128)
    if sign == -1:
        continue
    patch(K, 21,127, 35,126, 41,134, 39,146, 48,182, 38,188, 30,167, 24,150, 18,143)
    patch(navy, 22,128, 34,128, 39,135, 37,145, 46,181, 38,186, 26,150, 20,143)
    patch(blue, 34,130, 38,135, 34,143, 36,149, 32,145, 39,163, 36,161, 44,179, 40,185, 28,153, 24,138)
    trim(fold, 32,130, 36,135, 32,144)
    trim(fold, 27,148, 33,146, 37,148)
    trim(A, 33,124, 40,134, 39,145, 48,182)
    trim(F, 34,135, 34,142)
    trim(A, 31,137, 36,137)
    patch(K, 35,179, 47,176, 52,191, 40,196)
    patch(dusk, 35,180, 46,177, 49,182, 47,184, 40,187, 37,186)
    trim(pearl, 37,182, 39,184, 39,181, 42,182, 44,179, 47,180)
    trim(skin, 41,191, 49,188)
    patch(K, 40,196, 50,190, 56,200, 54,208, 44,210)
    patch(warm, 42,196, 49,192, 54,200, 52,207, 45,208)
    trim(A, 50,192, 55,199, 54,205)
    trim(skin, 46,196, 49,203, 48,207)
poly(K, 541,201, 546,198, 551,200, 554,203, 558,200, 569,226, 562,229, 552,210, 545,212, 540,208)
poly(fold, 556,204, 558,204, 567,224, 565,224)
pixel_line(silk, 559,205, 567,222)
pixel_line(R, 558,201, 569,225)
pixel_line(blue, 543,205, 546,209, 550,206)
# A relaxed greeting with the free hand. Elbow below the cuff.
poly(K,473,129,461,122,452,133,453,143,445,151,437,136,424,141,
     432,168,440,175,448,175,466,155,471,140)
poly(navy,468,129,461,125,454,134,456,145,445,154,436,138,426,142,434,167,443,173,448,172,467,150)
poly(blue,464,128,459,130,458,143,462,140,454,153,446,158,443,163,450,165,464,148)
poly(fold,459,132,463,129,461,137,458,140)
poly(blue,428,143,435,142,446,165,438,159,442,168,435,165)
pixel_line(fold,430,146,435,158,441,162)
pixel_line(K,457,143,462,145,458,148,454,147)
pixel_line(A,460,133,460,140)
pixel_line(F,457,136,463,136)
pixel_line(A,453,141,452,133,458,125)
pixel_line(R,426,147,432,167,440,174)
pixel_line(skin,441,174,447,174,461,160)
# The index and middle fingers form a small V.
poly(K,425,138,417,131,417,126,420,124,416,114,417,112,420,112,425,122,
     427,111,430,110,431,112,430,124,433,124,435,128,433,135,434,138)
poly(blush,426,137,418,130,419,126,422,125,417,114,419,113,425,124,
     428,112,430,112,429,125,433,125,434,129,431,135)
poly(face,424,128,429,125,432,128,429,133,425,134)
pixel_line(face,419,114,423,124,428,125,429,112)
pixel_line(warm,418,128,422,131,424,130,421,126)
pixel_line(shade,424,125,427,128,425,131)
pixel_line(blush,431,127,431,130,427,132)
pixel_line(shade,433,129,429,129,427,131)
pixel_line(F,417,114,419,120)
pixel_line(A,427,112,426,119)
poly(K,419,137,434,131,439,141,423,147)
poly(blue,421,138,433,133,436,140,425,145)
pixel_line(A,424,142,435,137)
for x,y in [(425,146),(429,144),(434,143),(438,141)]:
    ellipse(violet,x,y,3,3)
    ellipse(lace,x,y-1,2,2)
    dot(pearl,x-1,y)
# Fitted bodice, with narrow lace straps and a sapphire bow.
poly(K,487,91,504,91,506,103,522,110,525,124,517,144,517,157,476,157,477,144,468,126,471,111,487,104)
poly(shade,488,94,502,94,504,105,522,112,519,130,474,128,473,112,489,104)
poly(blush,486,105,498,111,506,106,520,112,516,127,475,126,475,113)
poly(face,475,115,492,111,496,116,504,112,517,115,513,123,478,125)
poly(navy,470,118,522,118,515,144,517,158,477,157,479,145)
shape(violet,471,119,483,121,492,117,496,121,504,117,512,121,520,119,
      528,140,506,144,497,141,489,144,465,143,471,119)
shape(lace,472,120,477,122,490,118,496,122,503,119,514,122,519,120,
      524,135,515,141,497,137,480,142,467,136,472,120)
for sign in (-1,1):
    patch(dusk,3,123,9,121,6,131,7,137,4,136)
    patch(pearl,12,124,18,122,20,128,17,134,13,135)
    trim(violet,1,139,12,140,19,137)
    patch(blue,10,143,17,141,15,154,10,153)
    trim(fold,15,143,14,151)
    for y in (145,151):
        ellipse(warm,497+sign*9,y,2,2)
        ellipse(A,497+sign*9,y,1,1)
        dot(F,497+sign*9-1,y)
    for i in range(6):
        x,y=497+sign*(18+i),108+i*3
        ellipse(violet,x,y,4,3)
        ellipse(lace,x,y-1,3,2)
        pixel_line(pearl,x-2,y,x,y-2,x+1,y)
    patch(K,0,108,10,104,12,111,7,113,12,121,5,120,3,122,0,113)
    patch(blue,1,109,9,105,11,110,5,110,10,119,5,118,1,112)
    trim(silk,2,108,7,107)
    trim(skin,5,118,9,119)
for y in (125,131,137):
    ellipse(navy,496,y,1,1)
    dot(fold,496,y-1)
ellipse(A,496,109,4,4)
ellipse(blue,496,109,3,3)
ellipse(silk,496,110,2,2)
dot(pearl,495,108)
pixel_line(azure,496,111,497,110)
poly(violet,475,154,517,154,520,161,475,161)
poly(lace,475,155,517,155,518,159,476,158)
pixel_line(pearl,479,155,511,155)
pixel_line(dusk,484,157,504,158,511,157)
# Long curling locks over both shoulders.
for sign in (-1,1):
    lock(K,15,80, 36,95, 10,111, 27,130, 8,120, 26,102, 12,92)
    lock(blue,16,82, 33,96, 12,111, 25,128, 11,119, 25,103, 13,91)
    wave(fold,16,89, 28,99, 13,110, 20,121)
    wave(silk,20,93, 26,101, 13,114, 22,124)
    wave(azure,20,108, 18,114, 19,119, 22,122)
    wave(blue,26,102, 32,113, 11,128, 30,132)
    wave(silk,26,111, 19,126, 25,129, 30,130)
# Gun slide and hand, outlined against the blue tail.
poly(blue,546,206,556,202,567,224,564,226,555,210,546,211)
pixel_line(silk,556,203,566,223)
pixel_line(azure,558,205,564,217)
pixel_line(K,552,211,554,216,558,217)
pixel_line(R,558,201,569,225)
poly(shade,541,199,547,199,551,203,549,209,544,208)
pixel_line(blush,543,200,550,203,547,204,543,203,548,206,543,206)
pixel_line(face,549,200,551,202,551,204)
pixel_line(lace,488,102,493,104,503,102)
pixel_line(pearl,488,103,493,105,503,103)
portrait(menu=True)
save('ui_menu_bg', 2, 100)
