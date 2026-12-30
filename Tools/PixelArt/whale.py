"""Blue whale survivor. Native 56 x 72 layers and a compact overhead fallback."""
from PIL import Image, ImageDraw
from ink import setup, save

PALETTE = dict(zip("#nbcdhxyvawpsfg", (
    "100e1c", "171938", "252e60", "334b91", "476bc0", "76a8f6",
    "9be4ff", "2391e8", "716f98", "c0bfdf", "fff7ff",
    "da8380", "ffba99", "ffe4cf", "ffce71")))
# Secondary ramps for the larger battle canvas. The 16px fallback above
# uses the original colours. All coordinates include the outline.
WIDTH, HEIGHT = 56, 72
PALETTE.update(dict(zip("NBDHXYAVWPFRLG", (
    "151332", "232465", "364697", "516bd2", "78a7ff", "a4eaff",
    "968aba", "554f82", "e0dafa", "ef8598", "ffccba", "a44163",
    "fff0dd", "e69a5c"))))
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
    c = Canvas()
    poly, line, patch = c.poly, c.line, c.patch
    side = direction == 2
    for sign in (1, -1):
        stride = (0, 4, 7, 0, -4, -7)[frame]*sign
        foot = 28 + (sign * 5 if not side else sign * 3)
        if side and frame:
            foot = 28 + (stride or -3*sign)
        elif direction % 2:
            foot += stride//2
        y = 69 - max(0, -stride)//2
        knee = 28 + sign*4 + (stride//2 if side else 0)
        poly("#",knee-4,47,knee+4,47,knee+3,57,foot+2,y-2,foot-3,y-2,knee-4,57)
        poly("v",knee-3,48,knee+3,48,knee+2,57,foot+1,y-2,foot-2,y-2,knee-3,57)
        poly("a",knee-2,54,knee+2,54,knee+1,58,foot,y-3,foot-2,y-3)
        line("W",knee-2,57,foot-1,y-5)
        if side:
            patch(foot-3,y-5,"#nngn#...", "#AWaw#...", "#nnWa##..", "#nbnbbb##",
                  "#nnnnnVb#", "##.######")
        else:
            patch(foot-3,y-5,"#ngnn#","#aWWa#","#bAWb#","#nbVb#","#nVbn#",".####.")
    return c.image


def fluke(c, sway):
    # The two lobes move together around the narrow part of the tail.
    poly, line = c.poly, c.line
    x = 15+sway
    poly("#",0,40,8,41,14,45,x+2,50,x+1,54,x+6,56,x+9,62,x+9,65,
         x+6,62,x+1,60,x-1,58,x-4,61,x-10,62,x-13,65,x-12,60,
         x-9,56,x-3,54,8,51,1,49,-2,45)
    poly("B",0,41,8,42,13,46,x+1,50,x,54,x-2,55,7,50,1,48)
    poly("D",1,42,8,43,13,47,x,52,9,49,5,48)
    line("H",5,43,10,46,13,49)
    line("X",6,43,8,44)
    poly("D",x-2,55,x+1,55,x+5,57,x+8,62,x+2,59,x-1,56,
         x-5,60,x-10,61,x-11,62,x-8,57)
    line("H",x-2,55,x-7,58,x-11,61)
    line("X",x-3,58,x-6,60,x-10,61,x-11,62)
    line("X",x+1,58,x+6,61,x+8,63)
    line("Y",x-9,61,x-11,62)
    line("Y",x+6,61,x+8,63)


def dress(c, direction, sway):
    poly, line, patch = c.poly, c.line, c.patch
    front = direction > 2
    side = direction == 2
    c.x += sway
    poly("#",-8,39,7,39,12,44,16,51,16,54,11,56,4,57,-5,57,-13,56,-17,54,-15,48)
    for i in range(-15,16,3):
        y = 54 - (i*i)//96
        patch(i-1,y,"vav","aWa","Wwa")
    poly("N",-7,40,7,40,13,47,15,52,8,54,-7,54,-15,52,-13,47)
    for i in range(-12,13,6):
        y = 53 - i*i//96
        poly("b",i//2,41,i+2,y,i-2,y)
        line("V",i//2,43,i-1,y-2)
        patch(i-1,y-2,".G.","g.G")
    line("G",-14,51,-6,53,6,53,14,51)
    if front or side:
        c.x += (0,0,9,4,0)[direction]
        w = 4 if side else 10
        poly("V",-w+3,40,w-3,40,w+1,47,w,50,w-5,53,-w+4,53,-w,50,-w-1,48)
        poly("W",-w+3,41,w-3,41,w,48,w-3,51,-w+3,51,-w,48)
        poly("w",-w+4,41,w-4,41,w-2,48,1,50,-w+3,48)
        line("a",-w+3,41,-w+5,44,-w+5,46)
        for x in range(-w+1,w,3):
            patch(x-1,50-x*x//25,".w.","wWa",".a.")
        if front:
            patch(2,45,"..d..","d...d",".ddd.",".bcb.","..b..")
        c.x -= (0,0,9,4,0)[direction]
    c.x -= sway
    poly("#",-6,27,6,27,10,32,7,40,6,42,-7,42,-9,32)
    poly("b",-6,28,7,28,8,33,6,40,-6,40,-8,32)
    poly("W",-6,29,6,29,8,33,7,35,4,36,-6,36,-8,34)
    poly("w",-5,29,5,29,7,33,3,35,-6,34)
    patch(-4,29,"nbb...bbn","bbngxgnbb","..nbYbn..","..bn.bn..",".nn...nn.")
    patch(-5,37,".g......g.",".G......G.","..........","aWWWWWWWWa","wwWWawwwWa")


def waves(c, sway):
    poly, line = c.poly, c.line
    poly("#",-12,22,11,20,14,28,18,37,12,42,-13,42,-18,35,-14,26)
    poly("B",-11,23,10,22,13,27,17,36,9,41,-10,41,-16,35,-12,27)
    for sign in (-1,1):
        c.flip = sign < 0
        a = 16 + sway*sign
        poly("#",10,21,14,24,a,28,a+4,33,a+5,38,a+4,42,a+1,45,a+2,41,
             a-3,44,8,42,4,32)
        poly("b",10,22,13,24,a-1,28,a+3,33,a+4,38,a+3,42,a+2,38,a-3,43,8,41,5,32)
        poly("D",10,22,12,26,a+2,33,a+3,38,a,35,a+1,39,a-1,42,7,40,6,30)
        poly("H",9,28,a-1,34,a,39,a-3,42,a-2,39,a-4,36,9,34)
        line("X",10,33,a-3,36,a-2,39,a-4,41)
        line("Y",a-3,37,a-3,38)
        line("H",12,25,a+2,33,a+3,36)
        line("B",a+2,30,a+5,33,a+6,36,a+5,38)
        line("b",8,19,7,28,10,33)
        line("H",13,28,a,32,a+2,36)
        line("X",a+1,33,a+2,35)
        c.spot("Y",a+1,36)
    c.flip = False
    poly("D",-9,19,8,18,9,30,12,36,10,40,3,42,-7,41,-11,36)
    poly("b",-7,22,-4,32,1,37,-3,41,-1,37,-7,35)
    line("H",-6,31,-4,34,1,37,1,39)
    line("X",-7,37,-5,39,-1,40)
    poly("B",5,23,4,29,1,33,5,39,5,36,9,34,6,34)
    line("H",6,29,4,32,8,36,8,38,5,40)
    line("X",7,35,9,37,8,39)


def arms(c, direction):
    poly, line, patch = c.poly, c.line, c.patch
    for sign in (1,-1):
        if direction == 2 and sign == 1:
            continue
        c.flip = sign < 0
        near = direction == 2
        c.x += 4 if near else 0
        poly("#",6,28,10,28,13,32,13,36,11,40,7,39,6,34)
        patch(7,29,"aWwa.","wawFs","aFFLs","pFFFs","bpppn")
        poly("N",7,33,12,33,12,37,10,40,7,38)
        patch(8,33,"bVVb",".g.b","gGgb",".g.b")
        if near:
            poly("#",11,37,7,35,-4,36,-7,38,-7,41,6,42,10,41)
            poly("b",10,37,6,36,-1,37,-1,40,7,41,10,40)
            line("V",8,37,0,38)
            patch(-8,37,".pFawW","sLLWav","pFsaWv",".p#av.")
        elif direction > 2:
            poly("#",12,37,11,41,6,44,1,43,1,40,7,37)
            poly("b",11,37,10,40,6,43,4,40,6,38)
            patch(2,39,"..Wwb",".sWaw","pFLwa",".ppv.")
        c.x -= 4 if near else 0
    c.flip = False

def face(c, direction):
    poly, line, patch, spot = c.poly, c.line, c.patch, c.spot
    side = direction == 2
    # The chin shifts inside a centred crown.
    c.x += (0,0,5,3,0)[direction]
    poly("N",-10,13,6,13,10,19,9,25,4,29,-4,29,-10,25)
    poly("p",-9,14,6,14,9,19,8,25,3,28,-3,28,-9,25)
    poly("F",-8,14,6,15,8,19,7,25,3,28,-3,28,-8,25)
    poly("L",-6,19,7,18,7,24,3,27,-2,27,-7,24)
    if side:
        poly("N",6,16,9,18,9,22,10,23,8,24,8,26,5,29,0,29)
        poly("F",5,17,8,19,8,22,9,23,7,24,7,26,4,28,-1,28)
        poly("L",4,20,7,20,7,25,5,27,1,27,-1,25)
        patch(3,18,"RRp.","###.","n#B.","w#W.","wdy.",".Yc.")
        patch(0,24,"PPP.","pFp.")
        line("R",4,25,5,25)
    else:
        for sign in (-1,1):
            c.flip = sign < 0
            patch(2,18,"ppRR..",".####n","nBB#n.","wDw#w.","wXdhL.",".bYb..")
            patch(5,24,"PPP","sFs")
        c.flip = False
        patch(-1,25,"R..R",".RP.")
    c.x -= (0,0,5,3,0)[direction]


def crown(c, direction, sway):
    poly, line, patch, spot = c.poly, c.line, c.patch, c.spot
    spot("#",0,16,13,11)
    spot("B",0,16,12,11)
    # Crisp white ruffles separated from the bangs by a blue shadow.
    if direction == 2:
        for x,y in [(-5,14),(-4,11),(-3,9),(-2,7),(0,6),(3,6)]:
            patch(x-2,y-1,".###.","#wWa#","#Wwa#",".va#.")
    else:
        for x,y in [(-11,14),(-10,11),(-8,9),(-5,7),(-2,6),(1,6),(4,7),(7,8),(10,10),(11,13)]:
            patch(x-2,y-2,".###.","#WwW#","#wwa#","#aWa#",".vv#.")
    off = 2 if direction in (1,2,3) else 0
    c.x += off
    spot("B",0,16,11,10)
    spot("D",0,16,10,8)
    if direction >= 2:
        c.x -= off
        face(c,direction)
        c.x += off
        # Teardrop bangs, a loose curl on the cheek and bright reflected light.
        poly("B",-11,14,-8,12,-5,14,-8,22,-6,27,-11,24,-9,30,-13,26)
        poly("D",-10,13,-5,13,-8,19,-9,23,-7,26,-10,25)
        poly("B",-8,13,-3,10,7,11,10,16,10,21,7,16,4,15,6,19,1,17,1,19,-2,18,-5,16,-7,19)
        poly("D",-8,14,-4,11,7,12,10,18,6,14,3,13,4,16,1,15,1,18,-2,16,-5,13)
        line("H",-5,11,-4,15,-2,18,0,18)
        if direction == 2:
            poly("B",5,12,8,12,11,15,13,18,9,17,7,16)
            line("H",7,13,10,15)
        else:
            poly("B",9,14,11,17,12,26,9,30,10,24,7,27,9,22)
            line("H",9,17,10,21,9,24)
        line("H",-9,16,-10,21,-9,24,-7,26)
        line("X",-9,23,-8,25)
    else:
        poly("D",-10,13,9,13,11,20,6,24,-8,24,-11,20)
        line("B",-6,10,-8,15,-8,19)
        line("B",4,10,7,15,7,18)
        line("H",0,10,2,14,2,18)
    poly("H",-10,16,-8,12,-4,10,-6,13,-6,12)
    poly("H",-4,11,-2,10,2,12,2,14,0,13,-2,14)
    poly("H",2,10,6,11,9,15,6,13,6,14)
    line("X",-8,14,-7,13)
    line("X",-3,12,-2,12,-1,13)
    line("X",5,12,6,12)
    line("b",0,9,3,12,4,15)
    # Loop of hair flexes on the passing frames.
    line("#",0,8,0,5,-2,3,-6+sway,3,-9+sway,4,-9+sway,6,-8+sway,7)
    line("H",-1,8,-1,5,-3,4,-6+sway,4,-8+sway,5,-8+sway,6)
    line("X",-6+sway,4,-4+sway,4)
    c.x -= off
    if direction == 2:
        for x,y in ((-3,12),(-3,9),(-2,6),(0,5),(3,5)):
            patch(x-1,y-1, "vWWv","awWa","vaV.")
        # A side lock beneath the ear narrows the visible cheek.
        poly("B",-5,20,4,18,5,22,3,25,5,28,-4,25)
        poly("D",-5,20,3,20,2,23,3,26,-2,24)
        line("H",2,21,1,24,3,26)
        line("X",2,25,4,27)
    if direction < 2:
        for i in range(-10,11,3):
            patch(i-1,19-abs(i)//4,".bbb","bDcb",".nb.")
        c.x -= off*2
        patch(-5,18,"bhyb...byhb","byyhbybhyyb",".bhyxxxhbb.",".bbdxyxdhb.",
              "...dybyd...","..dyb.byd..","..yh...hy..",".dd.....dd.")
        c.x += off*2
    for sign in (-1,1):
        if sign > 0 and direction == 2:
            continue
        c.flip = sign < 0
        a = 11 if direction != 2 else 2
        c.x += (a-11)*sign
        poly("#",10,16,14,17,21,23,17,23,13,22,10,21)
        poly("D",11,17,13,17,19,22,12,20)
        line("W",11,20,14,21,16,21,17,22,19,22)
        patch(9,13,"bdb.bd","hxybyh","byxxyb","bdybyd")
        c.x -= (a-11)*sign
    c.flip = False


def heroine(direction, frame, lower):
    if lower:
        return stockings(direction, frame)
    c = Canvas()
    sway = (0, -1, -2, 0, 1, 2)[frame]
    drift = (0,-2,-3,-2,0)[direction]
    c.x, c.y = 28,(0,0,-1,0,0,-1)[frame]
    if direction >= 2:
        c.x += drift
        waves(c, sway)
        c.x -= drift
    if direction == 3:
        c.flip = True
        fluke(c, sway)
        c.flip = False
    dress(c, direction, sway//2)
    if direction < 2:
        arms(c, direction)
        c.x += drift
        waves(c, sway)
        c.x -= drift
    if direction <= 2:
        c.flip = direction != 0
        fluke(c, sway)
        c.x += drift
        c.patch(-8,39,"##.............##","#wwWaV.....VaWww#","#aWwwWaAAAaWwwWa#",
                ".vaaaAWwWWAaaav..",".WwwaaWwwWaawwW..",".aWaVWavvaWVaWa..",
                "..vaWaV...VaWav..","...Waa.....aaW...","..WwaV.....VawW..",
                "..aaV.......Vaa..")
        c.x -= drift
        c.flip = False
    if direction >= 2:
        arms(c, direction)
    c.y -= 1
    crown(c, direction, sway//2)
    # Front curls fall across the shoulders in front of the cuffs.
    if direction >= 2:
        for sign in (-1, 1):
            if sign > 0 and direction == 2:
                continue
            c.flip = sign < 0
            c.x += (3 if direction == 3 else 6 if direction == 2 else 0)
            c.poly("b",9,21,12,25,11,29,8,32,9,35,6,33,7,30,10,27)
            c.poly("D",10,23,11,27,7,32,8,29)
            c.line("H",10,26,9,29,7,31,7,33)
            c.line("X",8,30,7,32,8,34)
            c.x -= (3 if direction == 3 else 6 if direction == 2 else 0)
    else:
        c.poly("D",-9,24,8,24,9,28,-1,30,-9,27)
        c.line("B",-9,24,-8,29,-6,32)
        c.line("B",6,24,5,29,4,31)
        c.line("H",7,25,7,29,10,33,10,36)
        c.line("X",10,34,11,36,10,38)
        c.line("b",0,24,0,28,-2,31)
        c.line("H",-4,25,-5,28,-5,31)
        if direction == 1:
            c.patch(10,20,"bsF#","dpFL","csFs","bpp#")
            c.line("D",9,20,10,25,9,28)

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
