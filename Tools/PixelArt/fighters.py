"""Layered survivors and infected. Separate native grids for the survivor and infected."""
from pathlib import Path
from PIL import Image, ImageDraw
from ink import setup, save

from whale import heroine, legacy, WIDTH, HEIGHT

ink, steel, boots, white, smoke = "100e1c 333749 4a2a2a e6e4c7 788296".split()
brown, copper, red = "492535 8c4033 981d34".split()

def fighter(kind, direction, frame, attack=False, legs=False):
    if kind == "player":
        return heroine(direction, frame, legs)
    image = Image.new("RGBA", (24, 32))
    pen = ImageDraw.Draw(image)
    def rect(t, x, y, u, v):
        pen.rectangle((min(x,u),min(y,v),max(x,u),max(y,v)),fill="#"+t)
    def line(t, *seq):
        pen.line(list(zip(seq[::2], seq[1::2])),fill="#"+t)
    def dot(t, x, y):
        pen.point((x,y),fill="#"+t)
    def patch(rows, x, y, palette):
        for row, data in enumerate(rows):
            for col, char in enumerate(data):
                if char != ".":
                    dot(palette[char], x+col, y+row)

    mutant = kind=="mutant"
    front, side = (direction>2), (direction==2)
    forward = [0,1,2,1,0][direction]
    step = 0 if attack else (0,2,3,0,-2,-3)[frame]
    lift = 0 if attack else (0,1,2,0,1,2)[frame]
    lean = (0,2,1)[frame] if attack else 0
    bob = (0,1,1)[frame] if attack else (0,0,-1,0,0,-1)[frame]
    jacket = (
        ("211431","402145","6d3257","a74b65","ee8a72") if mutant else
        ("22182b","382942","654152","925860","bc7563"))
    s0,s1,s2,s3,s4 = jacket
    flesh = (
        ("39304d","69517b","bd80ae","eda3ad") if mutant else
        ("304039","65804b","a7bb65","e1df88"))
    f0,f1,f2,f3 = flesh
    # Walking legs, distinct heel strike and passing poses.
    for sign in (-1,1):
        hip = 11 + (2 if side else 3)*sign
        stride = step*sign
        dx = stride if side else (stride*forward//2)
        raised = lift if stride<0 else 0
        foot = hip + dx + (0 if side else sign)
        y = 29-raised
        thigh = s1
        rect(ink,hip-2,18,hip+2,25)
        rect(thigh,hip-1,20,hip+1,24)
        line(ink,hip,23,foot, y-1)
        for i in range(-2,3):
            line(ink,hip+i,23,foot+i,y-1)
        for i in range(-1,2):
            line(thigh,hip+i,23,foot+i,y-2)
        rect(thigh,hip-2,21,hip+2,23)
        line(steel,hip-1,21,hip-2,23,hip-1,24)
        rect(steel,hip,23,hip+1,24)
        line(boots,foot-1,y-3,foot+1,y-3)
        if sign==-1:
            rect(ink,hip-3,20,hip-1,23)
            rect(s2,hip-3,20,hip-2,22)
            dot(s3,hip-2,20)
        rect(ink,foot-2,y-2,foot+2+forward//2,y+1)
        rect(boots,foot-1,y-2,foot+1+forward//2,y-1)
        line(copper,foot-1,y-2,foot+1,y-2)
        line(f0,hip-1,24,hip,25)
        dot(f1,hip-1,24)

    cx = 11 + (lean if forward else 0)
    y = bob + 1
    # Layer the arms behind the torso when the figure turns away.
    def arm(sign):
        x = cx+sign*(4 if side else (6 if mutant else 5))
        v = 14+y
        swing = -step*sign//2
        reach = (0,4,2)[frame] if attack else 0
        hand = min(22, x+forward*2+reach+(sign if not forward else 0))
        tip = v+[-5,-2,1,4,5][direction]+swing+(reach if front else -reach)
        if attack and frame==0:
            tip -= 4
        elbow = x+sign+(1 if forward else 0)
        ey = v+4
        for a,b,c,j,color in [(x,v,elbow,ey,s2),(elbow,ey,hand,tip,f1)]:
            for i in range(-2,3):
                line(ink,a+i,b,c+i,j)
                line(ink,a,b+i,c,j+i)
            for i in range(-1,2):
                line(color,a+i,b,c+i,j)
                line(color,a,b+i,c,j+i)
        line(s3,x-1,v-1,elbow-1,ey-1)
        dot(s4,x-1,v-1)
        rect(ink,hand-2,tip-1,hand+1,tip+2)
        rect(f2,hand-1,tip,hand,tip+1)
        line(f1,hand+1,tip,hand+2,tip+1)
        dot(f3,hand-1,tip)
    if direction<=2:
        arm(1)
    if direction<2:
        arm(-1)
    x = cx-5
    patch([
        "..#########.",".#44433333#.","#3333222221#","#2322222221#","#2212122121#",
        ".#22221221#.",".#12122111#.",".#11111110#.",".#00000000#.",".##########."
    ],x,12+y,dict(zip("#01234",(ink,*jacket))))
    line(boots,x+2,20+y,x+9,20+y)
    rect(smoke,x+5,20+y,x+6,20+y)
    rect(s0,x+4,13+y,x+7,19+y)
    line(red,x+4,14+y,x+6,16+y,x+5,18+y)
    for i in (2,4,8):
        dot(f0,x+i,17+y)
    if mutant:
        for i in (1,3,7,9):
            rect("59883c",x+i,13+y,x+i+1,15+y)
            dot("cdff61",x+i,13+y)
    if direction>=2:
        arm(-1)
    if direction>2:
        arm(1)
    # Center the 13px head on the shoulders. cx already follows an attack lunge.
    hx = cx-6
    hy = y+2
    patch(["...######....","..#333222##..",".#322122222#.",".#222222122#.",
           ".#221222221#.",".#222222222#.","..#12221221#.","..#12111211#.",
           "...#111111#..","....######..."],hx,hy,dict(zip("#123",(ink,f0,f1,f2))))
    if mutant:
        for u,v in [(2,1),(5,-1),(8,0),(0,4)]:
            rect(ink,hx+u,hy+v,hx+u+2,hy+v+3)
            rect('84bf39',hx+u+1,hy+v+1,hx+u+2,hy+v+2)
            dot('dcff83',hx+u+1,hy+v+1)
    else:
        line(ink,hx+1,hy+4,hx+2,hy+1,hx+7,hy)
        line(brown,hx+3,hy+2,hx+6,hy+1)
        dot(red,hx+7,hy+2)
    if direction>=2:
        x0 = hx+[0,0,5,3,2][direction]
        end = hx+(10 if direction==4 else 11)
        rect(f2,x0,hy+4,end,hy+8)
        rect(f0,x0,hy+5,end,hy+6)
        dot(f2,end-2,hy+5)
        for u in ([end-1] if side else [x0+1,end-1]):
            rect(ink,u-1,hy+4,u+1,hy+6)
            dot("d9ff67" if mutant else "ffcc3e",u,hy+5)
            dot("75cb41" if mutant else red,u,hy+6)
        rect(ink,x0+1,hy+8,end,hy+(11 if attack else 10))
        dot(f0,x0+1,hy+3)
        line(f0,x0,hy+7,x0+1,hy+8)
        for u in range(x0+2,end,2):
            dot(white,u,hy+8)
        dot(red,end-1,hy+(11 if attack else 10))
        dot(f0,end-2,hy+7)
        if mutant:
            dot('99ea43',end-2,hy+10)
        dot(f1,hx+3,hy+6)
        dot(f3,hx+4,hy+3)
        line(red,hx+9,hy+9,hx+10,hy+11)
    return image

legacy()
for kind in ["player","normal","mutant"]:
    for layer in (["legs","torso"] if kind=="player" else ["walk","attack"]):
        n = 3 if layer=="attack" else 6
        size = (WIDTH, HEIGHT) if kind == "player" else (24, 32)
        w, h = size
        sheet = setup(w*n,h*5)
        for direction in range(5):
            for index in range(n):
                frame = fighter(kind,direction,index,layer=="attack",layer=="legs")
                assert frame.size == size
                if kind == "player":
                    x0,y0,x1,y1 = frame.getbbox()
                    if min(x0,y0,w-x1,h-y1) < 1:
                        raise ValueError(f"Clipped {layer}, direction {direction}, frame {index}")
                sheet.paste(frame, (w*index,h*direction))
        save(("chr_" if kind=="player" else "zmb_")+kind+"_"+layer,3,32)

# Contact sheet. Only the preview doubles the infected to match world scale.
board = Image.new("RGB",(WIDTH*5,HEIGHT*3),"#464e60")
for j, kind in enumerate(("player","normal","mutant")):
    for i in range(5):
        for lower in ([True,False] if j==0 else [False]):
            frame = fighter(kind,i,0,False,lower)
            if j:
                frame = frame.resize((48,64),Image.Resampling.NEAREST)
            board.paste(frame,(i*WIDTH+(WIDTH-frame.width)//2,j*HEIGHT+HEIGHT-frame.height),frame)
board.resize((WIDTH*20,HEIGHT*12),Image.Resampling.NEAREST).save(Path(__file__).resolve().parents[2]/"Builds/PixelArt/roster_preview.png")

# Six native frames in Unity row order reversed for a front-first preview.
frames = []
for f in range(6):
    board = Image.new("RGB",(316,92),"#171d33")
    draw = ImageDraw.Draw(board)
    for i,d in enumerate((4,3,2,1,0)):
        x = i*62+6
        draw.rectangle((x,6,x+55,85),"#303b56")
        draw.rectangle((x,63,x+55,85),"#35415c")
        draw.ellipse((x+10,76,x+46,82),"#202743")
        for lower in (True,False):
            layer = heroine(d,f,lower)
            board.paste(layer,(x,10),layer)
    frames.append(board.resize((948,276),Image.Resampling.NEAREST))
dest = Path(__file__).resolve().parents[2]/"Builds/PixelArt"
frames[0].save(dest/"whale_walk.gif",save_all=True,append_images=frames[1:],
               duration=100,loop=0,optimize=False)
