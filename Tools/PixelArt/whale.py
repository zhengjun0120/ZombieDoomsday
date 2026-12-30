"""Blue whale survivor. Native 24 x 32 layers and a compact overhead fallback."""
from PIL import Image, ImageDraw
from ink import setup, save

PALETTE = dict(zip("#nbcdhxyvawpsfg", (
    "100e1c", "171938", "252e60", "334b91", "476bc0", "76a8f6",
    "9be4ff", "2391e8", "716f98", "c0bfdf", "fff7ff",
    "da8380", "ffba99", "ffe4cf", "ffce71")))
COLORS = {k: tuple(bytes.fromhex(v)) + (255,) for k,v in PALETTE.items()}


def stamp(image, x, y, rows):
    for j, row in enumerate(rows):
        for i, key in enumerate(row):
            if key != ".":
                image.putpixel((x+i, y+j), COLORS[key])


def legs(direction, frame):
    image = Image.new("RGBA", (24, 32))
    pen = ImageDraw.Draw(image)
    side = direction == 2
    step = (0, 2, 3, 0, -2, -3)[frame]
    for sign in (1, -1):
        hip = (11 if sign < 0 else 12) + sign * (1 if side else 2)
        stride = sign * step
        if side:
            foot = hip + sign if not frame else 12 + (stride or -sign)
        else:
            foot = hip + (stride // 2 if direction % 2 else 0)
        height = 30 - (0, 0, 1, 2)[max(0, -stride)]
        # White stockings, dark straps, brass buckles and a one-pixel heel.
        for i, key in enumerate("#vaw#"):
            pen.line((hip+i-2, 19, foot+i-2, height-1), COLORS[key])
        stamp(image, foot-2, height-2,
              ["#bg##.", "#nbbb#", "##.###"] if side else ["#ngn#", "#bvb#", ".###."])
    return image


# North, north-east, east, south-east, south. The hairline and braid turn
# inside a fixed silhouette so mirroring never displaces the head.
FACES = [
    ["..#wwaww#.", ".#wccddcw#", "#acdhhdcba", "#bddddccb#", "#bcbcbbcb#", "#nbyhyybn#", "#cbbyybbc#", "#cdybbydc#", "#cdcbbcdc#"],
    ["..#wwaww#.", ".#bccddcw#", "#bcdhhdcca", "#bcddcdcb#", "#bcbcbcbd#", "#yhybbbyc#", "#bybbccbs#", "#yccdcbsf#", "#bcdcbnp#."],
    ["..#baww#..", ".#bcdcdw#.", "#bcdhdcda#", "#bccdcbdc#", "#cbbcbsssb", "#bbyyds##s", "#bcbbds#fs", "#cbdcsfyf#", "#bcdbpss#."],
    ["..#awaww#.", ".#acddccw#", "#wcdhhdcc#", "#bddcdcdcb", "#cbcsscss#", "#byb#ss#s#", "#bcs#ff#f#", "#ccsyffys#", "#cdcsssp#."],
    ["..#wwaww#.", ".#wccddcw#", "#acdhhdcca", "#bcdcdcdcb", "#csfscssb#", "#c##ss##b#", "#cs#ff#sb#", "#cfyffyfb#", "#dcsppscd#"],
]


def heroine(direction, frame, lower):
    if lower:
        return legs(direction, frame)
    im = Image.new("RGBA", (24, 32))
    y = (0, 0, -1, 0, 0, -1)[frame]
    sway = (0, -1, -1, 0, 1, 1)[frame]
    front, side = direction >= 3, direction == 2

    def draw(x, top, *rows):
        stamp(im, x, top+y, rows)

    def fluke():
        flip = direction == 0
        x = 16 if flip else 5
        tail = ["..#bc#...", ".#bdcd#..", ".#dhcd#..", ".#cdc#...", "..#dh#...",
                "..#dh#...", ".#chhd#..", "#chxxhd#.", "#hx#.#xh#", "#x#...#x#"]
        for j, row in enumerate(tail):
            offset = sway if j > 4 else 0
            draw(x + offset - 3, 17+j, row[::-1] if flip else row)

    if direction == 3:
        fluke()
    # Windblown hair at the far shoulder.
    drift = (0, -1, -2, -1, 0)[direction]
    draw(5+drift, 7, "..#bbccccbb#..", ".#bccccccdbb#.", ".#cbddddbccb#.",
         ".#dcbbcdccbd#.", "#bccccdcdcccb#", "#cddccdbbcdcd#", "#ddhdcbbbdhdd#")
    draw((3 if front else 4)+drift+sway, 14, ".#cdhddcccdhddc#.", "#cdddhdccdhdddhc#", "#dhdhccbbccdhhdh#",
         "#hxcb#.....#bchx#", ".#hh#.......#hh#.", "..##.........##..")
    # Bell skirt with gold piping. Keep the hem above both animated feet.
    draw(4, 15, "....#nbccbn#....", "...#bbccbbcb#...", "...#bcdcbbcb#...",
         "..#nbcdbccbdn#..", ".#bbccdnbcbdcb#.", ".#bccdbnbcbbcb#.",
         "#nbccdbnbcbbdcn#", "#bcccbnbccbbbdc#", "#bgccbnbcbbbcgb#",
         "#vaaggaggggaavv#", ".#wwawawawawaw#.", "..##vavaavav##..")
    if front or side:
        x = (0, 0, 14, 10, 8)[direction]
        if side:
            draw(x, 16, "#a#", "#wa#", "#ww#", ".#wa#", ".#wa#", "..#a#")
        else:
            draw(x, 16, "awwwwwwa", "awwwwwwa", "vwwwwwwa", "vwwwbwwa", ".awwbbav", "..avaav.")
    if not front:
        fluke()
    draw(7, 10, "..#assv#..", ".#wwxbww#.", "#waawwaaw#", "#swwwwwws#",
         "#navvvvan#", ".#ngbbgn#.", ".#bgbbgb#.", ".#awwwwa#.")
    if not front:
        draw(5+drift, 8, "..#bccccccb#..", ".#bccdccccdb#.", ".#dccdcdcdcb#.",
             ".#dcbdcbdcbd#.", "#bccdcccdccdb#", "#cdcdccddcdcc#", "#dhdddhdhdddc#",
             ".#hdhhhhdhdh#.", "..#hxhhxhxh#..")
        draw(8+drift, 16, "#wa..aw#", "#awwaww#", "#wvaavw#", ".#a##a#.", ".#w#.#a#")
    if side:
        draw(11, 11, "#awss#", "#swww#", "#nawa#", "#nbbn#")
    # Cuffs and hands point towards the independent weapon layer.
    if front:
        draw(5, 11, ".#a#", "#sw#", "#bb#", "#nb#", "#cbn#", ".#bba#", "..#awf#", "...###")
        draw(15, 11, "#a#.", "#ws#", "#bb#", "#bn#", "#bc#", "#bn#", "aw#", "sf#", ".#.")
    elif side:
        draw(9, 11, "#aw#", "#ss#", "#bn#", "#nbb#....", "#bcbnbbaw#", ".#bbnbbwsf#", "..########")
    else:
        draw(5, 11, "#ws#", "#bb#", "#bn#", "#nb#", ".##.")
        draw(15, 10, "#wa#", "#ss#", "#nb#", "#bn#", ".##.")
    # Frilled headband, loop of hair, whale fins with white undersides.
    draw(9, 1, ".bcdc#", "d...#b")
    draw(7, 3, *FACES[direction])
    ear = (7, 6, 8, 7, 7)[direction]
    draw(ear-4, 7, "...#y#", "..#chb", ".#dcc#", "#aaw#.", ".##...")
    if direction != 2:
        draw(16, 7, "#y#...", "bdc#..", "#ccd#.", ".#waa#", "...##.")
    return im


def legacy():
    # Old top-down scenes still use the separate 16 px single-layer sprites.
    for name, count in (("idle", 1), ("walk", 4)):
        sheet = setup(16*count, 16)
        for f in range(count):
            x = f*16
            stamp(sheet, x+3, 8, ["..#bcbb#..", ".#nbccbba#", "#bbawaacb#", "#bcbgggcb#",
                                  ".#awaawa#.", "..#a..a#.."])
            stamp(sheet, x+5, 13-(f==1), ["wn", "nb"])
            stamp(sheet, x+9, 13-(f==3), ["nw", "bn"])
            stamp(sheet, x+1, 1, ["....#aww#.....", "...#wddcw#....", "..#cdhhdcb#...",
                                  ".#ybbbybby#...", "#wbcddhdcbw#..", ".#bdcdcdcc#...",
                                  ".#cdhdhdhc#...", "..#hhxhhx#....", "...#awwa#....."])
        save("chr_player_"+name+"_up", 8, 16)
