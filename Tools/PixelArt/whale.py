"""Blue whale survivor. Native 56 x 72 layers and a compact overhead fallback."""
from PIL import Image, ImageDraw
from ink import setup, save

PALETTE = dict(zip("#nbcdhxyvawpsfg", (
    "100e1c", "171938", "252e60", "334b91", "476bc0", "76a8f6",
    "9be4ff", "2391e8", "716f98", "c0bfdf", "fff7ff",
    "da8380", "ffba99", "ffe4cf", "ffce71")))
# The 16 px legacy sprites use the lowercase palette. The battle character
# has one ink, cool violet shadows, and a lighter blue at the ends of the hair.
WIDTH, HEIGHT = 56, 72
PALETTE.update({
    "N": "0e1334", "U": "303568", "V": "414984", "B": "3b489d",
    "D": "5361b9", "H": "798cde", "I": "477adb", "X": "66a9f1",
    "Y": "9cd9ff", "W": "ccdafa", "L": "f2f6fb", "G": "f6d292",
    "S": "fceadf", "F": "f5c9c2", "P": "f69e9a"
})
COLORS = {k: tuple(bytes.fromhex(v)) + (255,) for k,v in PALETTE.items()}


class Canvas:
    def __init__(self, target=None):
        self.image = target if target is not None else Image.new("RGBA", (WIDTH, HEIGHT))
        self.pen = ImageDraw.Draw(self.image)
        self.x = self.y = 0
        self.flip = False

    def points(self, xy):
        return [(self.x + (-x if self.flip else x), self.y + y)
                for x,y in zip(xy[::2], xy[1::2])]

    def poly(self, key, *xy):
        self.pen.polygon(self.points(xy), fill=COLORS[key])

    def line(self, key, *xy):
        self.pen.line(self.points(xy), fill=COLORS[key])

    def spot(self, key, x, y, rx=0, ry=0):
        (u,v), = self.points((x,y))
        if not rx and not ry:
            self.pen.point((u,v), fill=COLORS[key])
        else:
            self.pen.ellipse((u-rx,v-ry,u+rx,v+ry), fill=COLORS[key])

    def patch(self, x, y, *rows):
        for j,row in enumerate(rows):
            for i,key in enumerate(row):
                if key != ".":
                    self.spot(key, x+i, y+j)


def stockings(direction, frame):
    """Place the sole of the supporting foot on row 69 for every stride."""
    c = Canvas()
    c.x = WIDTH // 2
    side = direction == 2
    for sign in (1, -1):
        step = sign * (0, 8, 5, 0, -8, -5)[frame]
        hip = (2 if side else 4) * sign
        reach = (0, 2, 8, 2, 0)[direction]
        foot = hip + round(step * reach / 8)
        if side:
            foot = step if step else (1 if not frame else -1) * sign
        lift = max(0, step if direction < 2 else -step) // 2
        # At push-off the heel folds up under the skirt. Keep the shin
        # underneath the knee on contact, then lead with the knee in passing.
        knee = (hip + foot) // 2
        if side:
            if step == -5:
                lift, knee = 5, 2
            elif step == -8:
                lift, knee = 2, -4
            elif step > 0:
                knee += 2
            elif frame == 3 and sign == 1:
                lift, knee = 3, 4
        y = 69 - lift
        c.poly("N", hip-4,48, hip+4,48, knee+3,58, foot+2,y-2,
               foot-3,y-2, knee-3,59)
        c.poly("F", hip-3,49, hip+3,49, knee+2,58, foot+1,y-3,
               foot-2,y-3, knee-2,59)
        c.poly("S", hip-2,53, hip+2,53, knee+2,58, foot+1,y-4,
               foot-1,y-4, knee-2,59)
        c.poly("L", knee-2,59, knee+2,59, foot+1,y-3, foot-2,y-3)
        # Cool shadow under the skirt and a narrow fold on the stockings.
        c.line("F", knee-2,57, knee+2,57)
        c.line("W", knee-2,59, knee+2,59)
        if not side or step >= 0:
            c.line("W", knee-2,60, foot-2,y-5)
        if side and step == -5:
            c.patch(foot-3, y-4, ".NNNNN...", "NUVGUNN..", "NUVVHHNN.",
                    ".NNUUUUUN", "...NNNNNN")
        elif side:
            c.patch(foot-3, y-4, "NNVVNN....", "NUUGVNNN..", "NVVVVHHVN.",
                    "NUUUUUUUUN", ".NNNNNNNNN")
        else:
            buckle = "NNUGUNN" if direction >= 3 else "NNUVUNN"
            c.patch(foot-3, y-4, "NUWWWUN", buckle, "NVHHVUN",
                    "NUUUUUN", ".NNNNN.")
    return c.image


def tail(c, direction, swing):
    # The fluke trails the hem by one pose.
    c.flip = direction != 0
    c.x += swing
    c.y += 2 + swing
    c.poly("N", 1,45, 6,46, 14,55, 16,55, 17,50, 21,48, 21,53, 19,56,
           23,57, 25,60, 20,60, 16,59, 13,60, 9,58, 3,52)
    c.poly("B", 3,46, 6,47, 13,56, 17,56, 20,58, 13,59, 10,58, 5,53)
    c.poly("D", 6,50, 13,56, 17,56, 18,51, 20,49, 20,53, 18,56, 23,59,
           16,58, 12,58, 9,55)
    c.poly("X", 14,57, 17,56, 18,51, 20,50, 17,57, 21,57, 23,59, 18,58)
    c.poly("I", 13,56, 17,53, 19,52, 18,56, 22,58, 18,58, 16,57, 13,58)
    c.line("Y", 19,51, 17,55)
    c.line("X", 18,57, 22,58)
    c.line("H", 9,54, 12,57, 15,57)
    c.line("W", 11,57, 13,58, 15,58)
    c.line("Y", 18,57, 20,57, 22,58)
    c.line("B", 18,56, 19,54)
    c.spot("L", 19,51)
    c.y -= 2 + swing
    c.x -= swing
    c.flip = False


def uniform(c, direction, sway):
    p, line = c.poly, c.line
    c.x += sway
    p("N", -7,40, 7,40, 13,49, 14,53, 11,55, 4,56, -7,56, -15,53, -14,50)
    p("L", -7,43, 8,43, 13,52, 10,54, 4,55, -6,55, -14,52)
    p("U", -7,41, 7,41, 13,51, 9,53, 3,54, -5,54, -14,51)
    p("V", -5,42, 6,42, 11,51, 8,52, -4,53, -11,51)
    for x in (-10, -6, 6, 10):
        line("U", x//2,44, x,52)
        c.patch(x-1, 52-abs(x)//5, "VG", "GG")
    # Catch a little reflected light on the peaks of the pleats.
    for sign in (-1, 1):
        c.flip = sign < 0
        line("D", 5,46, 8,50, 8,52)
        line("W", 5,55, 8,54)
        c.spot("W", 11,53)
    c.flip = False
    if direction >= 2:
        dx = (0, 0, 7, 4, 0)[direction]
        w = (0, 0, 5, 7, 8)[direction]
        c.x += dx
        p("W", -w+3,41, w-3,41, w,50, w-3,53, -w+2,53, -w,50)
        p("L", -w+3,42, w-3,42, w-1,50, w-3,52, -w+2,52, -w+1,50)
        line("W", -w+3,45, -w+4,47)
        line("W", w-3,45, w-4,46)
        # A whale in six pixels of width, foreshortened in profile.
        if direction == 2:
            c.patch(-1, 47, "...X", ".IIX", "IXI.", ".D..")
        else:
            c.patch(-2, 47, "....XX", ".II.X.", "ILIIX.", ".DDD..")
        c.x -= dx
    c.x -= sway
    p("N", -7,31, 7,31, 9,37, 7,44, -8,44, -10,37)
    p("U", -6,32, 6,32, 8,37, 6,43, -7,43, -9,37)
    if direction < 2:
        return
    dx = (0, 0, 5, 3, 0)[direction]
    c.x += dx
    p("L", -5,33, 4,33, 4,43, -4,43)
    c.patch(-4, 33, "WWLLSLLWW", "LWWWLWWWL", "LLUBGBULL", ".UBGYGBU.", "..UBIBU..")
    if direction == 2:
        line("N", 5,36, 5,42, 7,46)
        line("W", 4,37, 4,42, 6,46)
    # Elbows sit either side of the independently rotating weapon.
    for sign in (-1, 1):
        if sign > 0 and direction == 2:
            continue
        c.flip = sign < 0
        p("N", 5,33, 9,34, 11,39, 9,43, 3,43, 1,39, 5,37)
        p("V", 6,34, 8,35, 10,39, 8,42, 4,42, 4,38)
        line("W", 5,34, 7,34, 8,35)
        line("U", 9,37, 9,40, 7,41)
        c.patch(1, 38, ".NNWL.", "NSSLWG", "NSFFWW", ".NNWU.")
    c.flip = False
    c.x -= dx


def hair(c, direction, sweep):
    """Lock the crown to the skull and move the pale tips independently."""
    p, line = c.poly, c.line
    wind = (0, -3, -5, -3, 0)[direction] + sweep
    p("N", -12,21, 11,21, 11,31, wind+11,41, wind+6,46, wind-7,46, -13,32)
    p("B", -11,22, 10,22, 10,31, wind+10,40, wind+6,45, wind-7,45, -12,31)
    for sign in (-1, 1):
        if sign > 0 and direction == 2:
            continue
        c.flip = sign < 0
        a = 14 + sign*wind
        p("N", 9,19, 13,23, 14,30, a+3,37, a+3,41, a,44, a+1,46,
          a-2,46, a-4,49, a-8,49, a-10,46, 5,35)
        p("B", 10,21, 12,24, 13,30, a+2,37, a+2,41, a,44, a+1,45,
          a-3,45, a-4,48, a-7,48, a-9,46, 6,34)
        p("D", 9,25, 12,28, a+1,37, a+1,41, a-3,45, a-5,47, a-8,44, 8,35)
        p("I", a+1,37, a+1,41, a-2,45, a-5,47, a-8,43, a-6,40, a-5,42, a-2,39)
        p("X", a,39, a,42, a-3,45, a-5,46, a-7,44, a-4,44, a-3,41)
        line("H", 12,30, a+1,36, a+1,38)
        line("B", 10,31, a-2,36, a-2,38)
        line("Y", a-2,43, a-4,45)
        line("H", a+2,39, a+1,42, a-1,44)
        p("X", a-8,44, a-6,46, a-3,46, a-6,47, a-8,46)
        line("B", a-4,36, a-6,39, a-6,41)
        line("Y", a,40, a-1,42)
        line("H", a-3,37, a-4,39, a-4,40)
    c.flip = False
    if direction == 2:
        p("B", -2,25, -3,34, -6,42, wind-5,46, wind-8,44, -12,28)
    if direction <= 2:
        p("D", -12,21, 10,20, 9,29, wind+10,36, wind+6,42,
          wind+2,44, wind-6,43, wind-9,40, -11,30)
        p("I", wind-9,36, wind-6,39, wind-2,37, wind,40, wind+6,38,
          wind+9,35, wind+7,43, wind+2,45, wind-7,44)
        p("X", wind-8,39, wind-5,41, wind-3,39, wind,42, wind+3,40, wind+6,40,
          wind+8,38, wind+6,43, wind+2,44, wind,43, wind-4,45)
        line("Y", wind-6,42, wind-3,44)
        line("B", wind+4,37, wind+2,41, wind+3,43)
        line("B", wind-8,34, wind-5,38, wind-5,40)
        line("Y", wind+6,41, wind+4,43)
        line("H", wind-4,35, wind-3,37, wind-1,38)
        line("I", wind,40, wind+1,42)


def face(c, direction):
    p = c.poly
    if direction == 2:
        p("N", 0,20, 12,20, 12,27, 13,28, 13,30, 9,34, 3,34, -2,30)
        p("F", 1,22, 11,21, 11,27, 12,28, 12,30, 8,33, 3,33, 0,30)
        p("S", 3,23, 10,23, 11,28, 12,29, 9,32, 5,32, 3,31)
        c.patch(6, 24, ".NNNNN", "NNNBU.", "SLBLX.", "SLDIX.", ".FYXL.")
        c.patch(5, 29, "FPFP")
        c.spot("P", 11,30)
        return
    shift = 3 if direction == 3 else 0
    c.x += shift
    p("N", -10,18, 9,19, 10,28, 8,31, 3,34, -3,34, -9,30)
    p("F", -9,19, 8,20, 9,28, 7,31, 3,33, -3,33, -8,30)
    p("S", -8,21, 7,21, 8,28, 6,31, 3,33, -2,33, -7,30)
    for sign in (-1, 1):
        c.flip = sign < 0
        if shift and sign == 1:
            c.patch(4, 24, ".NNNN", "NNBU.", "LBLX.", "LDIX.", ".YYL.")
        else:
            c.patch(3, 24, ".NNNNN", "NNUBNN", "LBLBXL", "LDIIXL", ".XYYL.")
        c.patch(4, 29, "FPFP")
    c.flip = False
    c.patch(-1, 31, "P.P", ".P.")
    c.x -= shift


def fringe(c, direction):
    p, line = c.poly, c.line
    if direction == 2:
        p("B", 1,11, 8,12, 12,16, 15,21, 14,24, 9,24, 4,26, 2,30, -3,31, -5,19)
        p("D", 1,10, 7,12, 11,16, 14,21, 13,23, 11,22, 7,23, 3,25, 2,29, -3,29)
        line("N", 7,11, 11,14, 13,17, 15,21, 15,23, 12,24)
        p("H", 2,16, 4,14, 7,15, 9,17, 6,16, 4,17)
        line("X", 3,15, 4,15)
        line("B", 10,18, 12,21, 12,22)
        c.spot("H", 10,17)
        line("H", 2,19, 2,21)
        line("B", 6,19, 5,22, 5,24)
        line("B", 2,27, 3,31, 1,33)
        p("D", -7,28, 1,27, 0,31, -5,36, -9,38)
        line("I", -2,31, -6,36, -9,37)
        line("X", -4,35, -7,37, -9,37)
        line("H", -1,29, -2,32, -4,33)
        line("Y", -7,37, -8,37)
        return
    offset = 3 if direction == 3 else 0
    c.x += offset
    p("B", -11,16, -6,11, 4,11, 9,15, 10,23, 9,27, 6,23, 3,21,
      2,25, -2,23, -3,20, -5,23, -8,25, -8,30, -12,27)
    p("D", -11,16, -6,11, 4,11, 9,16, 9,24, 7,23, 3,19,
      2,23, -2,22, -3,18, -6,23, -9,24, -9,28, -12,26)
    p("H", -8,17, -6,14, -3,14, -4,16, -6,16, -6,18)
    line("X", -6,15, -5,15)
    p("H", -2,15, 1,16, 3,15, 3,17, 1,18, 0,17, -2,17)
    p("H", 4,14, 7,15, 8,18, 6,16, 5,17)
    line("B", -5,18, -6,21, -8,23)
    line("B", 5,19, 6,21, 8,22)
    line("B", 0,18, 1,21, 2,23)
    for sign in (-1, 1):
        c.flip = sign < 0
        p("B", 10,22, 12,25, 11,31, 8,34, 9,30, 8,28)
        p("D", 10,23, 11,26, 10,31, 9,29)
        line("H", 11,27, 10,30)
        line("X", 10,30, 9,32)
        if sign < 0 and direction == 3:
            p("D", 11,25, 15,28, 15,33, 11,36, 13,32)
            line("X", 14,31, 13,34, 11,36)
    c.flip = False
    c.x -= offset


def head(c, direction, swing):
    p, line = c.poly, c.line
    # Keep the dome centred even when looking over the shoulder.
    c.spot("N", 0,21, 14,13)
    c.spot("D", 0,21, 13,12)
    if direction < 2:
        p("D", -12,23, 12,23, 11,32, 8,36, -8,36, -12,32)
        line("B", -9,29, -7,32, -7,35)
        line("B", 9,28, 7,31, 7,34)
        # Continue the highlight across the back without outlining every lock.
        p("H", -11,18, -9,15, -7,14, -7,16, -9,16)
        p("H", -6,15, -3,16, 0,16, 3,15, 2,17, -2,18, -4,17, -6,18)
        line("X", -5,16, -4,16)
        p("H", 5,14, 8,15, 10,18, 7,16, 6,17)
        line("B", -7,19, -8,23, -7,27)
        line("B", 6,18, 7,21, 7,24)
        p("B", 1,24, 2,28, 1,31, -2,34, -5,34, -1,31)
        line("H", 0,29, -2,32, -4,33)
        line("H", 5,30, 4,33, 5,35)
        line("B", 3,31, 3,34, 5,36)
        if direction == 1:
            p("N", 11,20, 14,22, 14,29, 10,32, 8,32)
            p("S", 11,24, 13,24, 13,29, 10,31, 9,31)
            p("D", 8,22, 11,22, 10,29, 9,32, 7,31)
            line("B", 10,27, 9,30)
            c.spot("P", 11,29)
    else:
        face(c, direction)
        fringe(c, direction)

    # A single pale ribbon around the crown, seen edge-on in profile.
    if direction == 2:
        p("L", 1,8, 4,8, 0,14, -1,20, 0,24, -5,23, -5,18, -3,12)
        p("W", -4,17, -3,20, -1,20, 0,24, -5,23)
        line("X", -6,21, -5,23, -2,24)
        line("H", -11,17, -9,15, -7,15)
        line("W", -3,15, -2,12, 1,9)
        line("B", -10,21, -10,24, -8,27)
    else:
        edge = 11 if direction in (1, 3) else 13
        p("L", -edge,19, -edge+1,14, -7,10, -3,8, 4,8, 10,12, 13,16,
          13,20, 10,16, 7,13, 3,11, -3,11, -8,14)
        line("W", -edge,19, -9,15, -6,13)
        line("W", 9,14, 12,18)
        line("W", -5,11, -3,10, 3,10, 6,12)
        line("N", -edge,15, -9,12, -4,8, 4,8, 9,11, 12,14)

    for sign in (-1, 1):
        if sign == 1 and direction == 2:
            continue
        c.flip = sign < 0
        ear = (11, 12 if sign == 1 else 8, 2, 12 if sign == 1 else 9, 11)[direction]
        c.x += sign * ear
        p("N", -1,23, 2,24, 7,24, 5,27, 2,28, -1,28)
        p("D", 0,24, 5,25, 3,27, 0,27)
        line("W", 0,26, 3,26, 5,25)
        line("X", 0,23, 0,25)
        c.patch(-1, 23, ".XH", "IGB", "YXB")
        line("H", 2,27, 4,26)
        c.spot("W", 4,25)
        c.x -= sign * ear
    c.flip = False
    # Swept cowlick with a small loop of negative space.
    t = 8 + swing
    line("N", 3,9, 0,6, 1,4, 4,2, t,2, t+3,5, t+3,8, t+2,9)
    line("N", 4,8, 2,6, 3,5, t-1,5, t+1,6, t+2,8)
    line("D", 3,8, 1,6, 2,4, 4,3, t,3, t+2,5, t+2,7)
    line("B", 3,4, t-1,4, t+1,5)
    line("H", 2,4, 4,3)
    line("X", 4,3, 6,3)


def heroine(direction, frame, lower):
    if lower:
        return stockings(direction, frame)
    c = Canvas()
    c.x = WIDTH // 2
    c.y = (0, 0, -1, 0, 0, -1)[frame]
    sway = (0, -1, -1, 0, 1, 1)[frame]
    sweep = (0, -1, -2, 0, 1, 2)[frame]
    # Keep frame zero neutral for idle, delay the tail on each step.
    tail(c, direction, (0, 1, 0, -1, -1, 0)[frame])
    if direction >= 2:
        hair(c, direction, sweep)
    uniform(c, direction, sway)
    if direction < 2:
        hair(c, direction, sweep)
    head(c, direction, sway)
    return c.image


def legacy():
    # Old top-down scenes still use the separate 16 px single-layer sprites.
    for name, count in (("idle", 1), ("walk", 4)):
        sheet = setup(16*count, 16)
        c = Canvas(sheet)
        for f in range(count):
            x = f*16
            c.patch(x+3, 8, "..#bcbb#..", ".#nbccbba#", "#bbawaacb#", "#bcbgggcb#",
                            ".#awaawa#.", "..#a..a#..")
            c.patch(x+5, 13-(f==1), "wn", "nb")
            c.patch(x+9, 13-(f==3), "nw", "bn")
            c.patch(x+1, 1, "....#aww#.....", "...#wddcw#....", "..#cdhhdcb#...",
                            ".#ybbbybby#...", "#wbcddhdcbw#..", ".#bdcdcdcc#...",
                            ".#cdhdhdhc#...", "..#hhxhhx#....", "...#awwa#.....")
        save("chr_player_"+name+"_up", 8, 16)
