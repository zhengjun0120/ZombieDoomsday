"""Blue whale survivor. Native 56 x 72 layers and a compact overhead fallback."""
from PIL import Image, ImageDraw
from ink import setup, save

PALETTE = dict(zip("#nbcdhxyvawpsfg", (
    "100e1c", "171938", "252e60", "334b91", "476bc0", "76a8f6",
    "9be4ff", "2391e8", "716f98", "c0bfdf", "fff7ff",
    "da8380", "ffba99", "ffe4cf", "ffce71")))
# Shared coordinates for Unity's two independent sprite layers. Anchor the
# soles at row 69, palms near row 39 and the crown over the middle of the feet.
WIDTH, HEIGHT = 56, 72
PALETTE.update({
    "N":"100b28", "B":"1d1758", "D":"32319b", "H":"5365d6", "X":"7fafff", "Y":"a0eaff",
    "T":"18123e", "K":"24153b", "U":"3d285e", "V":"62417c", "A":"ac82c3",
    "W":"edcefa", "L":"fff3ff", "R":"893755", "P":"fa829a", "F":"ffcab9", "S":"ffe6d9",
    "J":"1751c5", "I":"338bff", "G":"ffc256", "E":"645be1"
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
    """Step through contact and passing poses with alternating planted feet."""
    c = Canvas()
    side = direction == 2
    for sign in (1, -1):
        step = sign * (0, 4, 7, 0, -4, -7)[frame]
        hip = 28 + sign * (2 if side else 4)
        if side:
            foot = 28 + (step if step else (2 if not frame else -2)*sign)
        else:
            foot = hip + (round(step/3) if direction % 2 else 0)
        lift = max(0, step if direction < 2 else -step) // 2
        y = 69-lift
        c.poly("N",hip-3,52, hip+3,52, foot+3,y-4, foot-3,y-4)
        c.poly("A",hip-2,54, hip+2,54, foot+2,y-4, foot-2,y-4)
        c.poly("L",hip-2,57, hip+1,57, foot+1,y-4, foot-1,y-4)
        if side:
            c.patch(foot-4,y-7,".NNNNNNN....",".NUVGGUN....",".NKUGGKN....",".NUUUUUNNN..",
                    ".NVAVVUUUUN.",".NUUUUKKUKN.",".NKVVVVVVKN.",".NNNNNNNNNN.")
        elif direction >= 3:
            c.patch(foot-4,y-7,".NNNNNNN.",".NUGGGUN.",".NKGVGKN.",".NUUGUUN.",
                    "NVAAVUUUN","NUUUUKKKN","NKVVVVVKN","NNNNNNNNN")
        else:
            c.patch(foot-4,y-7,".NNNNNNN.",".NUVVUUN.",".NKKKKKN.",".NVVVUUN.",
                    ".NVVUUUN.",".NUUKKKN.",".NKVVVKN.",".NNNNNNN.")
    return c.image


def tail(c):
    # Curled tail with a notched fluke above the end of the arc.
    c.poly("N",6,49,14,55,17,55,19,53,16,50,16,46,19,47,21,49,
           24,48,26,48,25,52,22,54,20,58,16,60,11,60,6,57)
    c.poly("B",7,51,13,56,18,56,20,53,17,49,17,47,21,50,25,49,
           24,52,21,53,19,57,16,59,11,59)
    c.poly("D",12,58,17,57,20,54,19,57,16,58)
    c.poly("D",17,47,21,50,25,49,23,52,20,52,18,50)
    c.line("X",17,47,19,48,20,49)
    c.line("Y",22,50,24,49)
    c.line("H",14,57,17,57,19,55)


def skirt(c, direction):
    p,l,a = c.poly,c.line,c.patch
    p("N",-9,42,8,42,14,49,16,54,15,56,10,58,4,59,-4,59,-11,58,-16,55,-15,51)
    p("A",-11,48,12,48,15,54,12,56,4,58,-4,58,-12,56,-15,54)
    for x in range(-12,13,4):
        y=56-x*x//64
        a(x-2,y-1,".AWL.", "WLLL.", ".WLA.")
    p("N",-9,43,8,43,15,53,11,55,7,55,4,56,-4,56,-10,55,-14,54,-15,53)
    p("U",-7,44,7,44,14,52,10,54,5,54,3,55,-4,55,-10,54,-14,52)
    for x in (-10,-5,5,10):
        p("K",x//2,46,x,54,x-2,54)
        l("V",x//2,46,x+1,52)
    if direction < 2:
        return
    shift = (0,0,8,4,0)[direction]
    c.x += shift
    w = (0,0,5,8,9)[direction]
    for x in range(-w,w+1,3):
        a(x-1,53-x*x//27,"AAW","WLL",".WA")
    for sign in (-1,1):
        c.flip = sign<0
        a(w-2,45,"AWWA","WLLW","AWAA","WLLA","AWL.","WLA.")
    c.flip = False
    p("A",-w+2,43,w-2,43,w,49,w-1,51,w-4,53,-w+3,53,-w,50)
    p("W",-w+2,44,w-2,44,w-1,49,w-3,52,-w+4,52,-w+1,50)
    p("L",-w+2,45,w-3,45,w-1,49,w-4,51,-w+4,51,-w+2,49)
    l("A",-w+2,45,-w+4,47,-w+5,47)
    if direction != 2:
        a(1,47,"...H..","....DD",".DDDD.","DXDD..",".DD...")
    c.x -= shift


def sash(c):
    for flip in (False,True):
        c.flip = flip
        c.poly("N",1,44,6,43,10,49,10,53,6,52,4,54)
        c.poly("W",2,45,5,44,9,51,6,51,4,52)
        c.poly("L",3,45,5,45,8,50,6,50,5,51)
        c.patch(1,40,"....NNNNN","..NNLLLLN","NNLLLLLLN","NAAVVWWLN",
                    "NWAAAAWLN","NNWLLLLWN","..NNWWWAN","....NNNN.")
    c.flip=False
    c.patch(-2,42,".NNN.","NLLWN","NWLWN","NAAAN",".NNN.")


def jacket(c, direction):
    c.poly("N",-8,30,8,30,10,36,8,44,-8,44,-10,36)
    c.poly("U",-7,31,7,31,9,36,7,43,-7,43,-9,36)
    c.patch(-7,42,"AWWWWLWWWLWLLWA","WWALLWLLLWWWAAW")
    if direction < 2:
        return
    c.x += (0,0,6,3,0)[direction]
    c.patch(-5,32,"WWKKKKKKKWW","ALVKUGGUKLA","WLUKGXIGKWW","AWWUKJGKWLA","WALKUKUKWLW")
    c.x -= (0,0,6,3,0)[direction]
    for sign in (1,-1):
        if direction == 2 and sign == 1:
            continue
        c.flip=sign<0
        shift = (0,0,5,2,0)[direction]
        c.x += shift
        c.poly("N",6,33,9,33,11,38,10,42,7,44,1,43,0,38,5,37)
        c.poly("U",7,34,9,35,10,39,8,42,4,42,4,38)
        c.line("V",9,37,9,40,7,41)
        c.patch(5,33,".WWAA","WLLLW",".AWLA","..AW.")
        c.patch(0,37,".NNNWA.","NFFRAWL","NSSFPWA","NFSSAWL",".RFPAW.",".NNNA..")
        c.x -= shift
    c.flip=False


def locks(c,direction,sway):
    """Layer the long curls behind the shoulders or over the back."""
    p,l=c.poly,c.line
    edge=7 if direction==2 else 15
    p("N",-14,17,edge,18,edge,32,edge,44,9,48,-10,48,-16,43,-17,30)
    p("B",-13,18,edge-1,19,edge-1,34,edge-1,43,8,47,-10,47,-15,41)
    for sign in (1,-1):
        if sign==1 and direction==2:
            continue
        c.flip=sign<0
        u= (0,-4,0,-5,0)[direction] if sign==1 else 0
        c.x+=u
        a=19+sign*sway
        p("N",11,20,15,23,17,30,a,33,a+2,32,a+1,29,a+4,31,a+4,35,a+2,37,
          a+5,40,a+5,43,a+3,45,a+1,46,a,48,a+2,49,a+1,51,a-3,51,a-6,49,
          a-7,47,10,48,6,46,5,35)
        p("B",12,22,15,27,16,31,a+1,36,a+4,40,a+4,43,a,46,a-4,48,
          a-4,45,10,47,7,45,7,32)
        p("D",13,30,16,33,a+3,39,a+4,42,a+1,45,a-1,46,a-2,49,a+1,50,
          a-3,50,a-5,48,a-5,45,a-2,41)
        p("X",a,37,a+4,40,a+4,43,a,46,a-2,49,a,50,a-3,50,a-5,48,a-4,45,
          a-2,43,a+1,44,a+2,42)
        l("Y",a+3,40,a+4,42,a+3,44,a+1,45)
        l("Y",a-4,47,a-3,49,a-2,50)
        p("N",10,24,14,23,17,30,a,33,a+2,32,a+1,29,a+4,32,a+4,35,a+2,37,
          a-2,37,15,35,13,33,15,38,16,41,14,44,10,45,6,43,4,39)
        p("D",11,26,14,26,15,30,a-1,34,a+2,34,a+3,32,a+3,35,a+1,36,
          a-2,36,14,33,12,30,10,32,14,38,15,41,12,44,8,44,6,43,10,41,10,38,8,34)
        p("X",15,31,a-1,34,a+2,34,a+3,32,a+3,35,a+1,36,a-2,36,16,35)
        l("Y",a+2,31,a+3,33,a+3,34,a+2,35)
        p("H",12,35,15,39,15,41,12,44,8,44,11,42,13,40)
        l("X",14,39,14,41,12,43,9,44,7,43)
        c.x-=u
    c.flip=False
def tiara(c,direction):
    # Forehead band follows the skull in profile.
    side=direction==2
    diag=direction in (1,3)
    if side:
        path = [(-7,16),(-7,13),(-6,10),(-4,8),(-1,6),(2,6)]
    elif diag:
        path = [(-12,16),(-11,12),(-9,9),(-6,7),(-2,6),(2,6),(6,7),(9,9),(11,12)]
    else:
        path = [(-13,16),(-12,13),(-10,10),(-7,8),(-4,6),(0,6),(4,6),(7,8),(10,10),(12,13),(13,16)]
    for x,y in path:
        c.spot("N",x,y,3,3)
    for x,y in path:
        c.spot("W",x,y,2,2)
        c.spot("L",x,y-1,1,1)
        c.line("A",x-1,y,x,y+1,x,y+2)
        c.spot("V",x+2,y-1)
    if side:
        c.line("V",-6,17,-5,12,-2,8,2,7)
        c.line("L",-5,17,-4,12,-1,9,2,8)
    else:
        for k in (0,1,2):
            c.line(("V","L","N")[k],-13+k,17,-11+k,13,-8+k,10,-4,8+k,3,8+k,8-k,10,11-k,13,13-k,17)


def cheek(c,direction):
    # The head stays centred. Only facial landmarks turn with the aim.
    p=c.poly
    if direction==2:
        p("N",0,17,12,17,14,21,14,27,16,28,16,30,11,34,4,34,-1,30)
        p("F",1,18,11,18,13,22,13,27,15,28,15,30,11,33,4,33,1,30)
        p("S",2,22,13,22,13,27,15,28,15,30,11,32,4,32,2,27)
        return
    x=4 if direction==3 else 0
    c.x+=x
    w=10 if x else 11
    p("N",-12,16,w,17,w,28,w-3,31,4,34,-4,34,-10,31,-12,28)
    p("F",-11,17,w-1,18,w-1,28,w-4,31,3,33,-4,33,-9,30,-11,28)
    p("S",-9,22,6,19,w-1,24,w-1,28,w-4,30,3,32,-4,32,-9,29)
    c.x-=x


def eyes(c,direction):
    a=c.patch
    if direction==2:
        a(6,21,"..RRR...","..NNNNN.","NNNBBBN.","NLWBELW.",".WLBHXL.",".WLEJXL.","..FXYYL.")
        a(5,28,"FPPFPF","PFPFF.")
        a(13,30,"RR")
        return
    x=4 if direction==3 else 0
    c.x+=x
    for sign in (-1,1):
        c.flip=sign<0
        if sign==1 and x:
            a(3,22,".NNNNNN","NNBBBN.", "WLBBEW.","LBHHXL.","FHEXSL.",".YYXF..")
            a(4,28,"FPFPF","PFPF.")
        else:
            a(2,22,"..NNNNNN",".NNBBBNN","NWLBBEWL","LDBBBELW","LHEXIXL.",".XXYYXF.","..XYX...")
            a(5,29,"PFPFP","FPFP.")
    c.flip=False
    a(-2,30,"R.R.R",".R.R.")
    c.x-=x


def bangs(c,direction):
    p,l=c.poly,c.line
    # A central S curl bends into the gap between the eyes.
    offset=(0,0,6,3,0)[direction]
    c.x+=offset
    p("T",-13,20,-10,13,-6,10,-1,9,5,10,10,13,13,18,12,24,9,22,5,18,4,21,
      2,20,3,25,0,24,-4,20,-5,18,-7,21,-12,24)
    p("D",-12,20,-9,14,-5,11,-2,10,4,11,9,14,11,18,11,22,8,20,5,16,5,13,
      3,11,4,16,4,20,1,18,1,21,2,24,-2,21,-4,17,-4,13,-7,19,-11,22)
    p("H",-10,16,-7,12,-6,13,-7,16,-8,15,-10,17)
    p("H",-4,13,-3,14,-1,13,-1,16,-3,15,-4,16)
    p("H",0,13,2,14,3,13,4,16,2,15,1,16)
    p("H",6,13,9,14,10,17,8,16,7,17)
    l("X",-9,15,-8,14)
    l("X",1,14,2,14)
    l("B",-1,10,-2,14,-1,17,1,19,4,20)
    l("H",-4,17,-3,20,0,23)
    l("B",-6,12,-9,18,-9,20)
    l("R",-6,20,-4,21)
    l("R",4,21,5,20)
    c.x-=offset
    if direction==2:
        # Profile forelock terminates above the bridge of the nose.
        p("N",12,11,15,14,16,18,16,21,14,23,13,20,11,18)
        p("D",11,11,14,15,15,18,15,21,14,19,12,17)
        l("H",12,12,15,16,15,18)
        l("X",13,12,15,14)
    for sign in (-1,1):
        if sign>0 and direction==2:
            continue
        c.flip=sign<0
        shift = (0,0,7,3 if sign<0 else 2,0)[direction]
        c.x += shift
        p("T",10,16,14,18,14,25,11,29,8,29,10,27,9,22)
        p("D",11,17,13,19,13,25,11,28,9,28,11,26,10,22)
        l("H",11,23,12,26,10,28)
        p("T",14,23,15,28,13,32,9,34,6,33,10,31)
        p("D",14,25,14,28,12,31,9,33,7,33,12,29)
        l("H",13,29,11,32,9,33)
        c.x -= shift
    c.flip=False


def back(c,direction):
    p,l=c.poly,c.line
    p("B",-12,18,-9,13,0,10,9,13,13,20,10,33,8,42,4,46,-4,46,-10,42,-9,35,-14,26)
    c.x-=4 if direction==1 else 0
    p("D",-10,17,-7,12,-3,10,4,10,9,14,11,20,9,28,10,31,13,31,10,34,6,33,
      4,31,5,36,9,41,6,41,2,39,4,43,2,45,-2,45,-6,41,-5,35,-8,38,-7,32,-11,28)
    l("B",-4,11,-6,16,-6,23,-4,27,-5,31)
    l("B",4,11,6,16,6,24,5,28,7,32,10,33)
    p("B",2,22,2,27,-2,32,-6,34,-8,33,-3,31,1,27)
    l("H",1,26,-2,31,-6,33,-9,32)
    l("H",7,26,8,30,11,32,13,31)
    l("H",4,34,5,38,8,40,10,40)
    l("X",8,40,10,40)
    l("B",-2,32,-3,37,-1,41,3,44)
    for sign in (-1,1):
        c.flip=sign<0
        p("H",0,17,3,16,5,14,5,17,3,17,1,18)
        p("H",6,14,9,15,10,19,8,17,7,18)
        l("X",7,15,8,16)
    c.flip=False
    l("H",-4,34,-5,37,-4,40,-2,41)
    l("X",-5,38,-4,40)
    if direction==1:
        c.x+=4
        c.poly("N",9,19,14,17,15,27,12,31,9,32,7,27)
        c.poly("F",10,20,14,19,14,27,12,30,9,31)
        c.poly("S",11,23,14,24,14,27,11,30)
        c.patch(12,26,".RP","PFP")
        c.poly("B",6,16,11,14,12,21,10,27,12,29,8,28)
        c.line("H",11,19,10,24,11,27)


def fins(c,direction):
    for sign in (-1,1):
        if direction==2 and sign==1:
            continue
        c.flip=sign<0
        root = (14, 14 if sign==1 else 8, 5, 14 if sign==1 else 10, 14)[direction]
        c.x += sign*root
        c.poly("N",-1,19,3,20,9,23,8,25,4,28,0,28,-2,26)
        c.poly("D",0,20,4,22,8,23,5,25,0,25)
        c.line("X",2,21,5,23,8,23)
        c.poly("W",0,24,4,25,8,24,4,27,0,27)
        c.line("L",1,27,4,27,7,25)
        c.patch(-4,17,".NNNN..NNN.","NIXIINNIJIN","NJIIJXIJJIN",".NJJJNJNNN.",
              ".NJJNNJN...","..NN.NJN...",".....NJN...",".....NJJN..",".....NNNN..")
        c.x -= sign*root
    c.flip=False


def crown(c,direction,sway):
    c.spot("N",0,20,15,14)
    c.spot("B",0,20,14,13)
    c.spot("D",0,19,13,12)
    if direction==2:
        c.line("H",-13,20,-12,16,-9,12,-7,11)
        c.line("X",-12,16,-10,13)
    tiara(c,direction)
    if direction>=2:
        cheek(c,direction)
        bangs(c,direction)
        eyes(c,direction)
    else:
        back(c,direction)
    fins(c,direction)
    # Hair loop arches above the band, with an open centre.
    c.flip=direction<3
    z=-15+sway
    c.line("N",0,10,0,6,-2,3,-5,2,z+5,2,z+2,3,z,5,z-1,8,z,10,z+3,10)
    c.line("N",2,9,2,6,0,3,-4,1,z+4,1,z,3,z-2,6,z-2,9,z,11,z+3,11)
    c.line("D",1,9,1,6,-1,3,-4,2,z+4,2,z+1,3,z-1,6,z-1,9,z+1,10,z+3,10)
    c.line("X",z-1,7,z,5,z+3,3,z+5,2)
    c.line("H",z-1,8,z,9,z+2,10)
    c.flip=False


def heroine(direction, frame, lower):
    if lower:
        return stockings(direction,frame)
    c=Canvas()
    sway=(0,-1,-1,0,1,1)[frame]
    c.x,c.y=WIDTH//2,(0,1,0,0,1,0)[frame]
    c.flip=direction != 4
    c.y-=sway
    tail(c)
    c.y+=sway
    c.flip=False
    if direction>=2:
        locks(c,direction,sway)
    c.x+=sway
    skirt(c,direction)
    c.x-=sway
    jacket(c,direction)
    if direction<2:
        locks(c,direction,sway)
    crown(c,direction,sway)
    if direction!=4:
        off=(0,-4,-10,-12,0)[direction]
        c.x+=off+sway
        if direction<2:
            sash(c)
        else:
            c.patch(-5,41,".NNNNN.NN","NLLLWWNWN","NWWAAVNAN","NLWAAWNWN","NWWWNWWNN",".NNNWLAN.","...NWAN..","..NLWN...","..NWN....")
        c.x-=off+sway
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
