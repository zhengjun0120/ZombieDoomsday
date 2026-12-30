"""Exploder. Native 32px poses, N to S. Leave room on either side for the swipe."""
from pathlib import Path
from PIL import Image, ImageDraw
from ink import setup, save


# Cold, torn work clothes, olive skin, and a hot core with a dark red shell.
COLORS = dict(zip("#abcd1234rROYWt", (
    "100e1c", "201931", "333749", "56627a", "8a91a3",
    "304039", "65804b", "a7bb65", "e1df88",
    "641b33", "b62a30", "f55221", "ffad22", "fff18a", "e6e4c7")))
HEAD = (
    ("....######...", "..##444333#..", ".#433332223#.", ".#3322rR222#.",
     "#23222r22221#", "#22221222121#", "#12222211211#", ".#112111111#.",
     "..#1111111#..", "...##111##...", ".....###....."),
    ("....######...", "..##444333#..", ".#433332233#.", ".#3322rR223#.",
     "#23222r22221#", "#22221222213#", "#12222211223#", ".#112111112#.",
     "..#11111221#.", "...##1111##..", ".....####...."),
    ("....######...", "..##444333##.", ".#4333322333#", ".#3322rR3333#",
     "#23222r222###", "#22121223#WW#", "#12222231#O#.", ".#1121133223#",
     "..#1112#t#t##", "...#112#rrR#.", "....###R###.."),
    ("....######...", "..##444333##.", ".#4333322333#", ".#3322rR3333#",
     "#2322##233###", "#2213#WW#1#W#", "#1222#RO#3#O#", ".#1122333133#",
     "..#112#t#tt##", "...#12#rr#R#.", "....##R####.."),
    ("....#####....", "..##44433##..", ".#433332233#.", ".#3322rR333#.",
     "#23##2r22##2#", "#2#WW#1#WW#2#", "#1#RO#3#OR#1#", ".#233313332#.",
     "..#2#tt#tt#..", "...##r##R#...", "....####R#..."),
)
CORE = (
    "...#######...", "..#rROOORr#..", ".#ROYYYYYOR#.", "#rOYWWYYWYO#.",
    "#ROYWYYYWWOR#", "#ROYYYYYYYOY#", "#rROYOOYYOOR#", ".#rROOOOORr#.",
    "..##rRRrr##..", "....#####....")
BUD = ("..###..", ".#YYY#.", "#YWWYO#", "#OYOOO#", "#ROORr#", ".#rrr#.", "..###..")
BLISTER = (".##.", "#WY#", "#OR#", ".##.")


def pose(d, f, attack):
    img = Image.new("RGBA", (32, 32))
    pen = ImageDraw.Draw(img)
    colors = {k: "#" + v for k, v in COLORS.items()}
    heat = (0, 2, 1)[f] if attack else (0, 1, 2, 1, 0, 0)[f]
    hot = dict(colors)
    hot["Y"] = ("#ff8622", "#ffad22", "#ffce39")[heat]
    hot["O"] = ("#ec3c20", "#f55221", "#ff7622")[heat]

    def stamp(rows, x, y, palette=colors):
        for j, row in enumerate(rows):
            for i, k in enumerate(row):
                if k != ".":
                    pen.point((x+i, y+j), palette[k])

    def box(k, x, y, w, h):
        pen.rectangle((x, y, x+w-1, y+h-1), colors[k])

    def limb(k, start, end, radius):
        for i in range(-radius, radius+1):
            x, y = start
            u, v = end
            pen.line((x+i, y, u+i, v), colors[k])
            pen.line((x, y+i, u, v+i), colors[k])

    # Two staggered footfalls, the planted sole stays on row 30.
    side = (0, 1, 2, 1, 0)[d]
    stride = 0 if attack else (3, 1, -2, -3, -1, 2)[f]
    bob = (-1, 1, 0)[f] if attack else (0, -1, -1, 0, -1, -1)[f]
    reach = (-1, 3, 1)[f] if attack else 0
    for sign in (1, -1):
        hip = 15 + sign * (5-side)
        step = sign * stride
        heel = hip + int(step*side/2)
        if side == 2 and not attack:
            heel = 15 + sign * (5, 2, -2, -5, -2, 2)[f]
        lift = 0 if attack else (0, 2, 1, 0, 0, 0)[(f + (3 if sign > 0 else 0)) % 6]
        sole = 30 - lift
        limb("#", (hip, 21), (heel, sole-3), 3)
        limb("a", (hip, 21), (heel, sole-3), 2)
        box("b", hip-2, 22, 3, 3)
        box("c", hip-2, 23, 2, 1)
        box("2", heel-1, sole-4, 2, 1)
        box("#", heel-3, sole-2, 7+side, 3)
        box("a", heel-2, sole-2, 5+side, 2)
        box("b", heel-2, sole-2, 3+side, 1)
        box("b" if side == 2 and sign == 1 else "c", heel-2+side, sole-2, 3, 1)

    cx = 15 + (side if attack and f == 1 else 0)
    y = 10 + bob

    def arm(sign):
        # Tuck the far arm behind the ribcage in profile.
        x = cx + sign*(8-2*side)
        swing = 0 if attack else sign*stride
        elbow = (x+sign*2, y+7)
        hx = x + side*3 + sign + int(side*(reach-swing)/2)
        hy = y+5 + (d-2)*3 + (reach if d > 2 else -reach) + swing
        if attack:
            if d == 2:
                elbow = (x + (1, 5, 3)[f], y+(5, 6, 7)[f])
                hx = cx + (6, 11, 9)[f]
                hy = y+(-1, 6, 8)[f]+sign*2
            else:
                elbow = (x+sign*(3, 1, 2)[f], y+(3, 7, 6)[f])
                hx = cx + sign*(11, 6 if d > 2 else 9, 9)[f] + side*2
                hy = y+((0, 11, 8) if d > 2 else (0, -4, -2))[f]
        hx = min(hx, 27)
        for k, r in (("#", 3), ("b", 2)):
            limb(k, (x, y+3), elbow, r)
        box("c", x-1, y+2, 3, 2)
        box("d", x-1, y+2, 2, 1)
        for k, r in (("#", 2), ("2", 1)):
            limb(k, elbow, (hx, hy), r)
        if attack:
            claw = (".#####.", "#43332#", "#33232#", "#2#2#1#", "#t#t#t#", ".#.#.#.")
            if d == 2:
                claw = tuple("".join(row) for row in zip(*claw))[::-1]
            elif d < 2 or f == 0:
                claw = claw[::-1]
            stamp(claw, hx-3, hy-2)
        else:
            stamp((".###.", "#432#", "#332#", "#2#1#", ".#.#."), hx-2, hy-1)
        stamp(BLISTER, x-2, y+3, hot)

    if d <= 2:
        arm(1)
    if d < 2:
        arm(-1)
    # A distended torso. A second cluster grows high over the left shoulder.
    stamp(("....#########....", "..##ccbbbbbbb##..", ".#cbbbbaaaabbbc#.",
           "#cbaarrRRRrraabc#", "#barROOOOOORrabb#", "#aROOOOOOOOORrab#",
           "#rROOOOOOOOOORra#", "#rROOOOOOOOOORra#", "#arROOOOOOOORra#.",
           ".#barROOOORrabba#", ".#cbbarrrrraabb#.", "..#bbbaaaabaaa#..",
           "...#aabbddbaa#...", "....#########...."), cx-8, y)
    core = cx + (0, -2, 1, 2, 0)[d]
    stamp(CORE, core-6, y+3, hot)
    # Broken straps follow the curve of the swollen sac.
    for sign in (-1, 1):
        x = core + sign*4
        for row, offset in enumerate((0, 0, 1, 1, 1, 1, 1, 0, 0)):
            box("a", x+sign*offset-1, y+3+row, 2, 1)
        box("c", x+sign-1, y+5, 2, 2)
        box("d", x+sign-1, y+5, 1, 1)
    if d >= 2:
        arm(-1)
    if d > 2:
        arm(1)
    hump = cx - 7
    stamp(BUD, hump-3, y-4, hot)
    stamp(BLISTER, hump-4, y+1, hot)
    stamp(BLISTER, cx+4, y-2, hot)
    # Head pitched forward, ears and teeth follow the facing direction.
    head = cx + (0, 2, 3, 2, 0)[d]
    top = y-7 + (0, 0, 1, 1, 1)[d]
    stamp(HEAD[d], head-6, top)
    if d >= 2:
        if attack:
            jaw = ("#rrr#", "#Rt##", ".###.") if d == 2 else ("#rrrr#", "#Rt#t#", ".####.")
            stamp(jaw, head+(1 if d == 2 else -1 if d == 3 else -3), top+9)
        box("R", head+(2 if d == 4 else 4), top+10, 1, 2+int(attack))
    if d < 2:
        stamp(BUD, cx-3, y, hot)
        stamp(BLISTER, cx+3, y+1, hot)
    stamp(BLISTER, hump-1, y-6, hot)
    return img


def export():
    for name, count in (("walk", 6), ("attack", 3)):
        sheet = setup(32*count, 160)
        for d in range(5):
            for f in range(count):
                frame = pose(d, f, name == "attack")
                x0, y0, x1, y1 = frame.getbbox()
                if min(x0, y0, 32-x1, 32-y1) < 1:
                    raise ValueError(f"Clipped {name} d{d} f{f} {frame.getbbox()}")
                if y1 != 31:
                    raise ValueError(f"Floating foot in {name} d{d} f{f}")
                sheet.paste(frame, (32*f, 32*d))
        save("zmb_exploder_"+name, 5, 24)


def preview():
    frames = []
    for f in range(6):
        board = Image.new("RGB", (204, 86), "#171d33")
        pen = ImageDraw.Draw(board)
        for col, d in enumerate((4, 3, 2, 1, 0)):
            for row in (0, 1):
                x, y = 4 + 40*col, 4 + 40*row
                pen.rectangle((x, y, x+35, y+37), "#303b56")
                pen.rectangle((x, y+27, x+35, y+37), "#394563")
                pen.ellipse((x+5, y+30, x+30, y+35), "#202743")
                sprite = pose(d, f % 3 if row else f, bool(row))
                board.paste(sprite, (x+2, y+2), sprite)
        frames.append(board.resize((816, 344), Image.Resampling.NEAREST))
    dest = Path(__file__).resolve().parents[2] / "Builds/PixelArt/exploder.gif"
    frames[0].save(dest, save_all=True, append_images=frames[1:], duration=110, loop=0)


if __name__ == "__main__":
    export()
    preview()
