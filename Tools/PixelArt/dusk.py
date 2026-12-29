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

# Survivor, backlit. Paint from the boots up.
ink, denim, blue, fold, stitch = '101529 17233c 213354 314568 4b678a'.split()
coal, crease, khaki, light = '161321 231b2b 39293a 584053'.split()
leather, warm, lit, skin = '482332 713133 ad4533 d4683d'.split()
ellipse(K, 498, 330, 66, 5)
for x, f in [(470, -1), (527, 1)]:
    def polygon(col, *points):
        poly(col, *[a if i%2 else x+a*f for i, a in enumerate(points)])
    def line(col, *points):
        pixel_line(col, *[a if i%2 else x+a*f for i, a in enumerate(points)])
    polygon(K, -9, 280, 11, 280, 11, 302, 13, 313, 22, 321, 22, 328, -10, 328, -11, 318, -7, 312)
    polygon(coal, -5, 289, 9, 288, 10, 315, 19, 321, 19, 324, -8, 324, -6, 311)
    polygon(crease, -3, 289, 8, 289, 9, 309, 7, 315, 18, 321, 0, 318, -3, 315)
    polygon(khaki, 0, 316, 8, 316, 17, 321, 8, 319)
    line(warm, 10, 292, 10, 311, 14, 317, 20, 321)
    for v in [298, 304, 311]:
        polygon(K, -6, v, 9, v-1, 9, v+1, -6, v+3)
        line(khaki, -5, v, 6, v-1)
        line(light, 6, v-1, 8, v-1)
    line(lit, 11, 295, 11, 313, 21, 321)
    line(R, 12, 312, 21, 320)
    line(khaki, -9, 323, 10, 323, 19, 324)
    for i in range(-6, 21, 4):
        line(crease, i, 326, i, 327)

poly(K, 473, 183, 522, 181, 536, 218, 535, 235, 541, 251, 539, 270, 543, 279, 540, 287, 542, 293, 534, 298, 519, 298, 514, 292, 515, 288, 511, 280, 510, 265, 505, 257, 503, 239, 497, 224, 488, 245, 487, 264, 484, 277, 486, 286, 479, 295, 476, 298, 458, 297, 454, 292, 456, 283, 452, 280, 458, 264, 457, 247, 462, 233, 461, 218)
poly(crease, 476, 190, 519, 188, 531, 211, 530, 230, 536, 256, 533, 269, 540, 284, 526, 291, 516, 287, 520, 273, 509, 246, 510, 226, 502, 213, 497, 217, 486, 231, 482, 253, 483, 263, 479, 278, 481, 288, 469, 293, 457, 290, 462, 279, 455, 278, 462, 262, 460, 246, 467, 229)
poly(khaki, 471, 205, 482, 210, 494, 205, 479, 217, 485, 215, 468, 243, 466, 252, 461, 257, 466, 235)
poly(coal, 494, 193, 500, 217, 482, 238, 477, 239, 485, 220)
poly(khaki, 503, 211, 517, 199, 519, 196, 530, 219, 525, 235, 533, 250, 514, 233, 518, 235, 509, 215)
poly(coal, 505, 216, 522, 225, 518, 227, 529, 259, 517, 246, 524, 268, 513, 257, 509, 239)
for x, f in [(460, 1), (537, -1)]:
    for y in (251, 264, 278, 288):
        n = rand(9, 17)
        poly(coal, x, y+4, x+f*n, y-4, x+f*(n-4), y+2, x+f*(n+2), y+3, x+f*6, y+6)
        pixel_line(khaki, x, y+3, x+f*5, y+1, x+f*(n-1), y-4)
    poly(K, x, 211, x+f*13, 209, x+f*10, 234, x-f*3, 235)
    poly(khaki, x+f, 212, x+f*11, 212, x+f*8, 231, x-f, 232)
    poly(crease, x+f, 218, x+f*10, 218, x+f*7, 229, x+f, 231)
    pixel_line(K, x, 218, x+f*4, 220, x+f*10, 218)
    pixel_line(light, x+f, 213, x+f*11, 212)
    dot(light, x+f*5, 217)
pixel_line(skin, 472, 192, 464, 207, 460, 210, 457, 234, 461, 235, 457, 248, 458, 263, 452, 278, 456, 283, 454, 291)
pixel_line(R, 526, 193, 532, 208, 537, 212, 540, 234, 536, 236, 541, 251, 539, 269, 543, 280)
pixel_line(A, 527, 194, 532, 207, 537, 211)
pixel_line(lit, 539, 271, 544, 281, 540, 287, 542, 293, 538, 295)
pixel_line(warm, 499, 226, 505, 244, 506, 256, 510, 266)
# belt
poly(K, 470, 181, 524, 180, 526, 194, 474, 199)
poly(leather, 472, 188, 523, 185, 525, 190, 471, 194)
pixel_line(lit, 486, 189, 523, 186)
for x in (480, 491, 515, 520):
    rect(coal, x, 186, x+2, 193)
# Bare forearms, watch, gloved grip, sidearm
poly(K, 455, 159, 474, 161, 469, 181, 462, 201, 465, 207, 462, 215, 456, 216, 450, 210, 451, 202, 450, 197)
poly(warm, 455, 161, 470, 164, 466, 180, 459, 201, 462, 207, 461, 212, 456, 214, 451, 208, 453, 191)
poly(skin, 455, 165, 464, 167, 456, 193, 456, 204, 459, 214, 453, 211, 452, 198)
pixel_line(A, 455, 168, 450, 196, 451, 202, 449, 209, 454, 214)
pixel_line(lit, 463, 175, 462, 183, 460, 186)
pixel_line(leather, 456, 205, 454, 208, 456, 212)
pixel_line(K, 461, 204, 458, 207, 460, 212)
poly(K, 449, 190, 463, 193, 461, 200, 448, 197)
poly(blue, 450, 192, 455, 193, 454, 196, 450, 196)
pixel_line(stitch, 451, 192, 454, 193)
dot(F, 452, 193)
poly(K, 523, 160, 543, 161, 549, 188, 554, 199, 552, 207, 545, 212, 537, 209, 536, 204, 538, 198, 530, 179)
poly(warm, 526, 164, 541, 165, 547, 188, 552, 199, 548, 206, 541, 208, 538, 203, 540, 198)
poly(skin, 533, 166, 541, 165, 548, 193, 552, 201, 544, 197, 540, 184)
pixel_line(A, 543, 164, 550, 190, 555, 201)
pixel_line(F, 544, 169, 549, 189)
poly(K, 537, 201, 543, 198, 549, 200, 553, 203, 557, 200, 565, 224, 558, 227, 551, 210, 545, 212, 538, 208)
poly(fold, 555, 204, 557, 204, 563, 223, 561, 223)
pixel_line(stitch, 557, 205, 563, 220)
pixel_line(U, 552, 209, 559, 225)
pixel_line(R, 557, 201, 565, 223)
pixel_line(leather, 540, 208, 545, 210, 549, 207)
poly(K, 551, 214, 553, 211, 557, 215, 557, 218, 551, 217)
pixel_line(blue, 553, 215, 555, 216)
# Denim body and sleeves
poly(K, 482, 104, 514, 105, 530, 112, 538, 119, 540, 139, 546, 154, 545, 165, 527, 170, 522, 161, 525, 182, 528, 187, 507, 186, 474, 190, 467, 183, 469, 168, 451, 166, 447, 161, 449, 151, 454, 141, 457, 119, 463, 113)
poly(denim, 461, 117, 485, 106, 514, 108, 532, 117, 529, 151, 521, 156, 524, 182, 471, 186, 469, 144)
poly(blue, 463, 115, 482, 109, 518, 110, 530, 117, 520, 129, 514, 159, 515, 173, 488, 177, 494, 169, 475, 172, 483, 144, 474, 151)
poly(fold, 464, 116, 479, 110, 517, 112, 528, 117, 519, 121, 492, 121, 475, 125)
poly(denim, 480, 116, 494, 118, 501, 117, 505, 120, 520, 114, 500, 112)
pixel_line(K, 470, 128, 489, 125, 520, 125, 527, 126)
pixel_line(fold, 475, 129, 489, 126, 522, 126)
pixel_line(stitch, 463, 116, 476, 111, 484, 110)
poly(denim, 481, 127, 482, 144, 486, 132, 490, 136, 489, 127)
poly(denim, 516, 132, 509, 158, 511, 148, 498, 165, 515, 157, 511, 171, 521, 174, 516, 154)
poly(ink, 523, 129, 522, 162, 516, 154, 519, 136)
poly(denim, 502, 141, 487, 164, 486, 149, 490, 161)
poly(ink, 486, 171, 510, 168, 493, 173, 513, 172, 490, 176)
poly(fold, 493, 179, 510, 173, 521, 177, 522, 181, 503, 180)
pixel_line(K, 473, 182, 508, 180, 523, 183)
pixel_line(fold, 480, 184, 508, 182, 523, 185)
for x in (497, 513, 518):
    pixel_line(denim, x, 176, x+1, 182)
for x, f in [(458, 1), (535, -1)]:
    def cloth(col, *points):
        poly(col, *[a if i%2 else x+a*f for i, a in enumerate(points)])
    cloth(denim, 0, 118, 5, 114, 12, 125, 11, 142, 16, 150, 11, 163, 3, 164, -8, 160, -7, 151, -3, 140)
    cloth(fold, 0, 119, 4, 116, 10, 128, 6, 125, 5, 140, 0, 148, 2, 149, -6, 151, -1, 137)
    cloth(blue, 3, 119, 8, 131, 6, 146, 0, 147, 4, 142)
    cloth(ink, 10, 129, 12, 143, 8, 148, 14, 147, 12, 152, -4, 156, -7, 152, 1, 153, 9, 145)
    cloth(fold, -7, 156, 9, 154, 13, 156, 8, 162, -7, 162)
    cloth(blue, -6, 160, 3, 157, 12, 156, 7, 160, 1, 161)
    pixel_line(K, x+f*5, 116, x+f*11, 123, x+f*13, 141, x+f*10, 146)
    pixel_line(stitch, x-7*f, 157, x+f*3, 155)
    pixel_line(skin, x+f*23, 106, x+f*5, 113, x-f, 118, x-f*4, 140, x-f*9, 151, x-f*8, 156, x-f*10, 158, x-f*8, 165)
    pixel_line(A, x+f*24, 105, x+f*5, 112, x-f*2, 119, x-f*4, 137)
    pixel_line(F, x+f*14, 108, x+f*5, 112)
    pixel_line(A, x-f*5, 143, x-f*10, 151)
    for i in range(6):
        a = x+rand(0, 6)*f
        b = rand(139, 146)
        pixel_line(choose([warm, lit, leather]), a, b, a+f, b-1)
# Hair and collar
poly(K, 484, 109, 485, 101, 480, 94, 478, 82, 481, 81, 477, 80, 486, 76, 487, 72, 490, 74, 504, 70, 501, 73, 511, 73, 517, 81, 514, 80, 520, 88, 516, 87, 515, 94, 512, 93, 509, 101, 510, 108)
poly(coal, 485, 98, 480, 90, 482, 81, 488, 77, 500, 73, 510, 75, 515, 83, 511, 82, 515, 90, 510, 87, 506, 98, 501, 94, 493, 100, 494, 94, 489, 97, 485, 92)
poly(crease, 481, 87, 486, 80, 489, 81, 488, 76, 497, 74, 496, 77, 505, 74, 511, 77, 514, 83, 507, 79, 509, 88, 504, 81, 505, 91, 496, 83, 498, 89, 491, 83, 491, 92, 486, 87, 484, 91)
poly(leather, 483, 85, 488, 77, 491, 77, 498, 74, 493, 80, 498, 78, 495, 84, 490, 79, 489, 84, 486, 82)
pixel_line(warm, 492, 77, 498, 74, 503, 74, 506, 76)
pixel_line(lit, 481, 87, 484, 80, 490, 76, 487, 75)
pixel_line(R, 478, 90, 480, 83, 477, 81, 485, 77, 487, 73)
pixel_line(skin, 490, 74, 504, 70, 500, 73, 510, 73, 516, 80)
pixel_line(B, 515, 82, 518, 86, 516, 86, 515, 94)
pixel_line(warm, 481, 94, 483, 98, 484, 95)
poly(K, 476, 108, 479, 101, 486, 99, 505, 99, 515, 102, 518, 109, 511, 114, 487, 115)
poly(denim, 478, 108, 481, 102, 491, 100, 505, 100, 514, 103, 516, 108, 510, 112, 486, 113)
poly(fold, 480, 106, 483, 102, 502, 100, 512, 103, 500, 102, 497, 104, 490, 103)
pixel_line(stitch, 482, 102, 495, 100, 504, 100)
poly(ink, 479, 108, 489, 105, 507, 106, 515, 104, 507, 109, 495, 107, 506, 111, 490, 110, 489, 112)
pixel_line(F, 476, 108, 479, 101, 484, 99)
pixel_line(A, 511, 100, 516, 102, 518, 107)

# Leather strap and satchel
poly(K, 518, 107, 529, 111, 485, 186, 471, 180)
poly(leather, 519, 108, 527, 111, 484, 182, 473, 180)
pixel_line(warm, 519, 108, 475, 180)
pixel_line(lit, 520, 109, 508, 127)
pixel_line(khaki, 526, 112, 485, 180)
for i in (0, 15, 33, 52):
    x = 518-int(i*.62)
    y = 111+i
    poly(K, x, y, x+8, y+4, x+6, y+7, x-2, y+3)
    pixel_line(light, x-1, y+2, x+6, y+5)
    dot(F, x, y+2)
poly(K, 464, 171, 489, 161, 495, 167, 495, 194, 466, 201, 461, 193)
poly(leather, 465, 174, 488, 166, 492, 168, 493, 192, 467, 197)
poly(warm, 464, 172, 487, 164, 490, 171, 487, 179, 464, 185)
poly(coal, 487, 180, 493, 169, 493, 191, 488, 194)
pixel_line(lit, 465, 171, 484, 165, 489, 165)
pixel_line(K, 464, 186, 486, 180, 490, 176)
pixel_line(crease, 468, 195, 481, 192, 484, 181)
poly(K, 471, 170, 477, 168, 478, 191, 473, 193)
rect(khaki, 471, 179, 478, 185)
rect(K, 472, 180, 477, 183)
pixel_line(stitch, 471, 179, 478, 178)
dot(A, 473, 180)
dot(warm, 475, 187)
pixel_line(skin, 463, 172, 462, 187, 465, 197)
for i in range(11):
    x, y = rand(505, 517), rand(154, 169)
    pixel_line(choose([leather, warm, lit]), x, y, x+1, y+rand(-2, 1))
# Backlight on the satchel, pockets and hair
pixel_line(R, 463, 172, 463, 184, 466, 193)
pixel_line(skin, 468, 172, 484, 166)
pixel_line(lit, 486, 167, 488, 177)
pixel_line(warm, 469, 190, 471, 189)
pixel_line(lit, 480, 194, 487, 192)
pixel_line(R, 481, 81, 486, 76, 490, 75)
pixel_line(B, 497, 73, 505, 70)
pixel_line(skin, 510, 74, 513, 78)
pixel_line(lit, 535, 246, 536, 259, 534, 265)
pixel_line(warm, 484, 262, 482, 274)
pixel_line(fold, 468, 126, 469, 134)

save('ui_menu_bg', 2, 96)
