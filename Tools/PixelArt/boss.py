"""Native, layered boss poses. Sheet rows run N, NE, E, SE, S."""
from pathlib import Path
from PIL import Image, ImageDraw
from ink import setup, save

W, H = 56, 48
ACTIONS = {"walk": 6, "attack": 3, "ranged": 3, "dash": 6, "charge": 3}
# Ink, gunmetal, exposed muscle, corpse, bone, eyes, acid.
PALETTE = dict(zip("#abcde12345uvwxyijtOYgG", (
    "100e1c", "201931", "333749", "515977", "788296", "a4b6c7",
    "431834", "842349", "c42c56", "ff5672", "ffac83",
    "26313c", "395056", "638679", "98b597", "c9d7a4",
    "875663", "c79b89", "f6e5c4", "ff6527", "ffed79", "64b647", "c9ff55")))

# A fractured brow, glowing sockets and broken lower jaw.
HEAD = (
    (".....#####.....", "...##yyxxw##...", "..#yxxww22vw#..", ".#xxxxwv322vw#.",
     ".#wxwwwv12wvw#.", "#vwwvwvv1vwwvv#", "#vwvvvvvvvuvvu#", "#uvuvuuvuvuuvu#",
     ".#uvuuuuuuuuu#.", "..#uuuuuuuuu#..", "...##uuuuu##...", ".....#####....."),
    (".....#####.....", "...##yyxxw##...", "..#yxxwwwxww#..", ".#xxxxwwv22vw#.",
     ".#wxwwwwv132v#.", "#vwwvvwvvv12vx#", "#vwvvvvvuuv1vv#", "#uvvvvuuuvuvvu#",
     ".#uuvuuuuvvuw#.", "..#uuuuuvvuwv#.", "...##uuuuuvv#..", ".....######...."),
    (".....#######.....", "...##yyxxwxx##...", "..#yxwwx23wxxx#..", ".#xwwwww12wwxxx#.",
     ".#wwvwww1wwyyxx#.", "#vvwvvwwwxww####.", "#vwwvvuvvxx#OYY#.", "#vvuvuuwvxxv#O#..",
     ".#uuuvuvwxwwvvx#.", "..#uvvuuwv#ttjt#.", "...#uuvv#2#t##t#.", "....#uvv#1###2#..",
     ".....#uv#jt#jt#..", "......#uuvvv#2...", ".......#####.3..."),
    (".....#######.....", "...##yxxwxxw##...", "..#yxww23wwxxx#..", ".#xxxww12wxyxxx#.",
     ".#wwvxxvwwwwwvw#.", "#vwwv##wxvvww###.", "#vwu#OO###vv#YO#.", "#uvuw#YYYO##YO#..",
     ".#uuvwwvvwx#vvw#.", "..#uvv2#ttjt#t#..", "...#uv#2t##1#t#..", "....#u#1###21#...",
     ".....##tj#tjt#...", "......#uvvvv#2...", ".......#####.3..."),
    (".....#######.....", "...##yyxxwxx##...", "..#yxxw23wwxxx#..", ".#xwwxw12wxyxxx#.",
     ".#wxwwxvwwwwwxw#.", "#ww###wxwwxx###v#", "#v#OO###vv###OO##", "#uv#YYY#xx#YYY#u#",
     ".#wwwvvx##xvvvw#.", "..#wv#ttjt#tt#v#.", "..#v2#t##11#t#u#.", "...#2#1###21#v#..",
     "....##tj#tjt##...", ".....#uvvvv#2....", "......#####.3...."),
)
PLATE = ("...#######...", ".##eeddddcc#.", "#ddccccccccc#", "#cbbbbbbbbba#",
         "#beccbbbbcea#", "#bcbbbbbbcba#", ".#baaaaaaab#.", "..##ccccc##..",
         "....#####....")
CLAW = ("...#####...", "..#454332#.", ".#44333221#", "#443222121#", "#32#321#21#",
        "#2j#2j#2j1#", "#jt#jt#jt#.", "#t.#t.#t#..", "#..#..##...")
BOOT = ("..#######..", ".#bccccba#.", ".#ccccbba#.", "#dcbbbaaaa#", "#cbbbbbaaa#",
        "#aaaaaaaaa#", ".#########.")
HEART = ("...#####...", "..#33133#..", ".#3444433#.", ".#3455432#.", "#234543321#",
         ".#2343321#.", "..#23221#..", "...#121#...", "....###....")


def pose(action, d, f):
    walk, attack = action == "walk", action == "attack"
    dash, charge, ranged = action == "dash", action == "charge", action == "ranged"
    side = (0, 1, 2, 1, 0)[d]
    back = d < 2
    phase = f if walk or dash else 0
    stride = (3, 1, -2, -3, -1, 2)[phase] if walk or dash else 0
    bounce = (0, -1, -1, 0, -1, -1)[phase]
    if attack:
        bounce = (-2, 3, 1)[f]
    if charge:
        bounce = (2, 1, -1)[f]
    if ranged:
        bounce = (0, -2, 1)[f]
    # Pivot at (28,24), shoe sole at 46. The shoulders take the lead during a dash.
    cx = 27 + side * (2 if dash else 1 if attack and f == 1 else 0)
    cy = 20 + bounce + (3 if dash else 0)
    canvas = Image.new("RGBA", (W, H))
    pen = ImageDraw.Draw(canvas)
    colors = {k: "#"+v for k, v in PALETTE.items()}
    if charge:
        for k, v in zip("2345", ("2345", "3O5Y", "4OYY")[f]):
            colors[k] = "#"+PALETTE[v]

    def stamp(rows, x, y, flip=False):
        for j, row in enumerate(rows):
            for i, k in enumerate(row[::-1] if flip else row):
                if k != ".":
                    pen.point((x+i, y+j), colors[k])

    def line(k, *points, width=1):
        pen.line(points, colors[k], width)

    def fill(k, *points):
        pen.polygon(points, colors[k])

    def muscle(a, b, r):
        for k, n in (("#", r), ("1", r-1), ("2", r-2)):
            line(k, a, b, width=2*n+1)
            for x, y in (a, b):
                pen.ellipse((x-n, y-n, x+n, y+n), colors[k])
        line("3", (a[0]-2, a[1]-2), (b[0]-2, b[1]-2), width=2)
        line("4", (a[0]-2, a[1]-2), (a[0], a[1]-2))

    def spike(x, y, dx, height):
        tip = (x+dx, y-height)
        fill("#", (x-4, y), tip, (x+dx+1, y-height), (x+4, y), (x, y+2))
        fill("i", (x-3, y-1), (x+dx, y-height+2), (x+2, y-1), (x, y+1))
        line("t", (x-2, y-2), (x+dx, y-height+1))
        line("j", (x, y-1), (x+dx//2, y-height//2))
        line("2", (x-2, y), (x+2, y))

    # Split greaves, steel toe caps and deep boot treads.
    for s in (1, -1):
        hip = 27 + s*(7-side)
        lift = (0, 3, 2, 0, 0, 0)[(phase+(3 if s > 0 else 0)) % 6] if walk or dash else 0
        foot = hip + int(s*stride*side/2)
        if d == 2 and (walk or dash):
            foot = 27 + s*(7, 3, -3, -7, -3, 3)[f]
        if dash:
            if d == 2:
                foot = 25 + s*(11, 6, -5, -11, -6, 5)[f]
            else:
                foot += s*stride - side*2
            lift += int(lift > 0)
        if charge:
            foot += s*2
        sole = 46-lift
        knee = hip + side + (2 if dash else 0)
        for k, width in (("#", 11), ("a", 9), ("b", 6)):
            line(k, (hip, 27), (knee, 36-lift), (foot, sole-6), width=width)
        line("1", (knee-3, 35-lift), (knee-2, 39-lift), width=3)
        line("3", (knee-3, 36-lift), (knee-2, 37-lift))
        stamp((".#####.", "#dcccb#", "#cbbba#", ".#baa#.", "..###.."), knee-3, 33-lift)
        stamp(BOOT, foot-5+side, sole-6, s < 0 and not side)

    # Shreds of the uniform trail the shoulder in a rush.
    if dash and side:
        tail = cy+(0, 1, -1, 0, -2, 1)[f]
        fill("#", (cx-8, cy-6), (4, tail-9), (10, tail-6), (3, tail-4),
             (cx-9, cy+2))
        fill("2", (cx-9, cy-5), (8, tail-8), (13, tail-5), (6, tail-4), (cx-10, cy))
        line("3", (11, tail-7), (cx-9, cy-5))

    def arm(s):
        sx = cx + s*(13-side*3)
        sy = cy-2
        ex, ey = sx+s*3, cy+6
        hx = sx+s*3 + side*3 - int(s*stride*side/2)
        hy = cy+10 + s*stride - (4-d)*2
        if attack:
            hx = cx + s*(19, 8, 14)[f] + side*(1, 8, 5)[f]
            hy = cy + (-12, 11 if d >= 3 else -4, 7 if d >= 3 else 1)[f]
            ex, ey = sx+s*5+side*f, cy+(-5, 4, 5)[f]
            if d == 2 and f > 0:
                hx, hy = cx+(17 if f == 1 else 11), cy+4+s*4
                ex, ey = cx+3, cy+3
        if dash:
            hx, hy = cx+s*10+side*4, cy+(d-2)*4
            ex, ey = sx+s*2-side*3, cy+4
            if d == 2:
                hx, hy = cx+(13 if s < 0 else 18), cy+(6 if s < 0 else 1)
                ex, ey = sx+2, cy+7
        if charge:
            hx, hy = cx+s*(8, 13, 20)[f], cy+(10, 5, -6)[f]
            ex, ey = sx+s*5, cy+(6, 6, 1)[f]
        if ranged:
            hx, hy = cx+s*15+side*2, cy+(7, 10, 5)[f]
            ex, ey = sx+s*4, cy+4
        hx = max(6, min(49, hx))
        raised = (attack and f == 0) or (charge and f == 2)
        muscle((sx, sy), (ex, ey), 5)
        muscle((ex, ey), (hx, hy), 5)
        if d == 2 and (dash or attack and f == 1):
            line("1", (ex+1, ey+3), (hx-3, hy+2), width=2)
            line("3", (ex+4, ey-1), (hx-2, hy-1), width=2)
            # A broken gauntlet borders the knuckles on the outstretched arm.
            stamp((".####.", "#dccb#", "#dbba#", "#cbaa#", "#bbba#", "#bdaa#",
                   ".#baa#", ".#aa#.", "..##.."), hx-10, hy-4)
        # One huge split pauldron, one exposed arm. Keep their overlaps in depth order.
        plated = s == (-1 if back else 1)
        if plated:
            stamp(PLATE, sx-6, sy-5)
            line("j", (sx-3, sy-2), (sx-5, sy))
            line("j", (sx, sy-2), (sx-2, sy))
        else:
            spike(sx+s*2, sy, s*6, 7)
            spike(sx, sy-1, s*2, 10)
        if dash and d == 2:
            stamp(("..#######.", ".#ddcccca#", "#cbbbbbaa#", "#baaaaaa#.",
                   ".#######.."), ex-4, ey-2)
        else:
            stamp((".#######.", "#dccbbbc#", "#cbaaaab#", ".#######."), ex-4, ey-2)
        claw = CLAW
        if raised:
            claw = claw[::-1]
        elif (attack or dash) and d == 2:
            claw = tuple("".join(row) for row in zip(*claw))[::-1]
        stamp(claw, hx-5, hy-4, s > 0 and d != 2)

    if d <= 2:
        arm(1)
    if back:
        arm(-1)
    # Barrel chest and belt. The steel ribs part around an exposed beating core.
    x, y = cx, cy
    fill("#", (x-15, y-7), (x-6, y-12), (x+7, y-12), (x+15, y-7),
         (x+10, y+12), (x+6, y+15), (x-7, y+15), (x-11, y+12))
    fill("a", (x-13, y-6), (x, y-10), (x+13, y-6), (x+9, y+12), (x-9, y+12))
    core = cx + (0, -2, 5, 3, 0)[d]
    for s in (-1, 1):
        for j in range(3):
            a = (x+s*(13-j), y-5+4*j)
            b = (core+s*(3+j), y-1+4*j)
            line("b", a, b, width=4)
            line("c", (a[0], a[1]-2), (b[0], b[1]-2))
            line("d", (a[0], a[1]-2), (a[0]-s*3, a[1]-1))
        spike(x+s*10, y-6, s*3, 9)
    line("#", (x-9, y+11), (x+9, y+11), width=5)
    line("c", (x-9, y+10), (x+9, y+10))
    stamp(("#####", "#ddc#", "#cab#", "#bbb#", "#####"), x-2+side, y+9)
    stamp(HEART, core-5, y)
    if charge:
        r = 1 + 2*f
        line("Y", (core-r, y+4), (core+r, y+4))
        line("Y", (core, y+4-r), (core, y+4+r))
        if f == 2:
            line("t", (core-2, y+4), (core+2, y+4), width=3)
    if not back:
        arm(-1)
    if d > 2:
        arm(1)
    # Forward tilt in profile. The jaw opens on impact and glows in sync with spit.
    hx = cx + side*(4 if dash else 2)
    hy = cy-16 + (2 if dash else 0) + (1 if d in (2, 3) else 0)
    if ranged:
        hy += (-1, 2, 0)[f]
    if charge:
        hy -= f
    stamp(HEAD[d], hx-len(HEAD[d][0])//2, hy)
    if back:
        for k in (-1, 0, 1):
            stamp((".###.", "#jti#", ".#i#.", "..#.."), core-2, y-7+k*3)
    elif (attack and f == 1) or ranged:
        mx = hx + (0, 0, 4, 2, 0)[d]
        stamp(("#tt#tt#", "#11111#", "#2###1#", "#32#22#", "#tj#jt#", ".#####."), mx-3, hy+9)
        if ranged:
            acid = ((".ggg.", "#gGg#", ".ggg."), ("gGGGg", "GGtGG", "gGGGg"), ("..g..", ".gGg.", "..g.."))
            stamp(acid[f], mx-2, hy+10)
    if ranged:
        for s in (-1, 1):
            vent = ((".###.", "#gGg#", ".#g#."), ("..G..", ".#g#.", "#GGG#", "#gGg#", ".#g#."),
                    (".....", ".#g#.", "..#.."))[f]
            stamp(vent, cx+s*10-2, cy-7)
    return canvas


def export():
    for action, count in ACTIONS.items():
        sheet = setup(W*count, H*5)
        for d in range(5):
            for f in range(count):
                frame = pose(action, d, f)
                l, t, r, b = frame.getbbox()
                if min(l, t, W-r, H-b) < 1 or b != 47:
                    raise ValueError(f"Clipped or floating {action} d{d} f{f} {frame.getbbox()}")
                sheet.paste(frame, (W*f, H*d))
        save("zmb_boss_"+action, 3, 32)


def preview():
    # Left to right: the five actions. Frames are held to show the three charge stages.
    frames = []
    for i in range(18):
        board = Image.new("RGB", (314, 168), "#171d33")
        pen = ImageDraw.Draw(board)
        for row, d in enumerate((4, 2, 1)):
            for col, action in enumerate(ACTIONS):
                x, y = 4+col*62, 4+row*54
                pen.rectangle((x, y, x+57, y+51), "#303b56")
                pen.rectangle((x, y+38, x+57, y+51), "#394563")
                pen.ellipse((x+7, y+45, x+50, y+50), "#202743")
                f = (i % 6, i % 3, (1, 2, 0, 0, 0, 0)[i % 6], i % 6, i//6)[col]
                sprite = pose(action, d, f)
                board.paste(sprite, (x+1, y+2), sprite)
        frames.append(board.resize((942, 504), Image.Resampling.NEAREST))
    dest = Path(__file__).resolve().parents[2] / "Builds/PixelArt/boss.gif"
    frames[0].save(dest, save_all=True, append_images=frames[1:], duration=110, loop=0)


if __name__ == "__main__":
    export()
    preview()
