from random import Random
from ink import setup, rect, dot, save

# Original brush lettering. Lay out the strokes before applying the row offsets.
setup(256, 80)
mask = set()
def box(x, y, w, h):
    for j in range(y, y+h):
        for i in range(x, x+w):
            mask.add((i, j))
def stroke(x1, y1, x2, y2, w):
    for j in range(y1, y2+1):
        x = x1+(x2-x1)*(j-y1)//(y2-y1)
        box(x, j, w, 1)

# 僵
stroke(8, 1, 0, 23, 10)
box(5, 17, 9, 40)
for j in (2, 27, 51):
    box(17, j, 38, 6)
for j in (10, 35):
    box(19, j, 34, 4)
    box(19, j+11, 34, 4)
    box(19, j+6, 34, 3)
    for i in (19, 33, 47):
        box(i, j+3, 6, 10)
# 尸
box(63, 3, 51, 10)
box(103, 10, 11, 20)
box(65, 21, 48, 9)
box(63, 11, 12, 24)
stroke(63, 32, 57, 56, 12)
# 末
box(142, 0, 11, 57)
box(122, 7, 52, 9)
box(125, 21, 46, 9)
stroke(138, 29, 119, 51, 11)
stroke(146, 29, 165, 51, 11)
# 日
box(181, 3, 51, 10)
box(181, 9, 11, 48)
box(221, 9, 11, 48)
box(188, 25, 36, 9)
box(188, 46, 36, 9)

# Blunt corners, scrapes and long diagonal fractures
rng = Random(91)
for x, y, h in [(11, 1, 3), (46, 2, 3), (28, 53, 6), (71, 24, 3), (95, 1, 5), (111, 28, 3),
              (68, 47, 3), (133, 7, 3), (151, 13, 8), (168, 49, 4), (192, 0, 6), (225, 31, 4), (201, 49, 3)]:
    for i in range(h):
        mask.discard((x-i//2, y+i))
        if i<2:
            mask.discard((x-i//2+1, y+i))
for _ in range(50):
    x, y = rng.choice(sorted(mask))
    if (x-1, y) not in mask or (x, y-1) not in mask:
        mask.discard((x, y))
face = {(x+5+(57-y)//5, y+5) for x, y in mask}
white = ('fffeec', 'ffebcf', 'efcfad', '9f8180', '6e5a64', '403748')
red = ('ff8e4f', 'ff3d25', 'ee241e', 'bf1421', '931226', '530f21')
for x, y in [(135, 57), (149, 60), (152, 58), (187, 60), (212, 57), (227, 58)]:
    h = rng.randint(6, 15)
    for j in range(h):
        face.add((x, y+j))
        if j<h//2:
            face.add((x+1, y+j))
for x, y in face:
    rect('080a16', x-2, y-2, x+3, y+6)
for y in range(5, 77):
    for x in range(1, 252):
        if (x, y) not in face:
            continue
        palette = white if x<122+(62-y)//5 else red
        rect(palette[5], x+1, y+1, x+1, y+4)
        rect(palette[4], x, y+1, x, y+3)
for x, y in face:
    palette = white if x<122+(62-y)//5 else red
    tone = 1 if y<39 else 2
    if (x, y+1) not in face or (x+1, y) not in face:
        tone=3
    elif (x, y-1) not in face or (x-1, y) not in face:tone=0
    elif y==39 and x%4==0:tone=1
    dot(palette[tone], x, y)
save('ui_logo_zombiedoomsday', 4, 16)
