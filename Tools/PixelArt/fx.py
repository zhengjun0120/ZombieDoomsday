"""Combat light, debris and UI masks. Alpha is quantized at the native resolution."""
from PIL import Image, ImageDraw
from pathlib import Path
from random import Random

dest = Path(__file__).resolve().parents[2] / "Builds/PixelArt"
dest.mkdir(exist_ok=True, parents=True)

def start(w, h):
    global canvas, pen
    canvas = Image.new('RGBA', (w, h))
    pen = ImageDraw.Draw(canvas)

def write(name):
    canvas.save(dest / ('fx_' + name + '.png'), optimize=True)

# Tip at the right, staged halo, hot filament and a vanishing tail.
start(64, 7)
for x in range(64):
    a = (x//4+1)*15
    for dy in range(-3,4):
        color = [(255,250,190,min(255,a*2)), (255,176,44,a),
                 (255,101,22,a//2), (255,70,5,a//5)][abs(dy)]
        if abs(dy)*6 < x and x+abs(dy)<64:
            pen.point((x,3+dy),color)
pen.line((57,3,63,3),'#ffffff')
write('streak')

start(20, 6)
pen.ellipse((0,0,19,5), (5,7,18,75))
pen.ellipse((3,1,16,4), (5,7,18,98))
write('shadow')
start(2, 2)
pen.rectangle((0,0,1,1),'white')
write('chip')
start(20, 20)
for w,a in [(10,14),(8,24),(6,54),(4,90),(2,170)]:
    pen.ellipse((10-w,10-w,9+w,9+w),(255,255,255,a))
write('halo')
start(16, 16)
pen.polygon([(0,7),(5,5),(3,1),(9,5),(15,3),(12,7),(15,9),(9,10),(6,15),(5,10),(0,9)],'#ff7719')
pen.polygon([(0,8),(6,6),(5,4),(9,7),(14,5),(10,8),(12,9),(7,9),(6,12),(4,9)],'#ffd354')
pen.polygon([(0,8),(6,7),(11,8),(5,9)],'#fffbe3')
write('blast')
start(16,16)
pen.polygon([(1,7),(6,6),(7,1),(9,6),(15,7),(9,9),(8,15),(6,9)],"white")
write("spark")
start(16,16)
pen.ellipse((1,2,14,14),(239,237,225,122))
pen.ellipse((1,7,8,13),(255,255,255,160))
pen.ellipse((4,2,11,9),(255,255,255,152))
write("smoke")
start(16,16)
pen.rectangle((5,2,11,4),(135,225,53,116))
pen.ellipse((3,6,12,15),'#3e942d')
pen.ellipse((4,6,11,13),'#aef339')
pen.ellipse((6,8,9,12),'#fff9a1')
pen.point((4,3),'#94f436')
pen.line((8,0,8,6),'#b1f73b')
canvas = canvas.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
write("acid")

for n in range(3):
    rng = Random(2026+n)
    start(28,18)
    for i in range(31):
        x,y = rng.randint(2,24),rng.randint(1,16)
        r = max(0, 5-int(abs(x-14)*.4+abs(y-9)*.65))
        pen.ellipse((x-r,y-r//2,x+r,y+r//2),(255,255,255,rng.choice([130,170,210])))
        pen.point((x,y),(255,255,255,176))
    write("stain"+str(n))
start(160,90)
for x in range(160):
    for y in range(90):
        v = ((x-79.5)/80)**2+((y-44.5)/45)**2
        a = min(255,int(max(0,v-.45)*9)*25)
        if a: pen.point((x,y),(255,255,255,a))
write("vignette")
start(24,24)
for sx in (1,-1):
    for sy in (1,-1):
        for i in (5,6,7,8,9):
            x,y = (12 if sx>0 else 11)+sx*i, (12 if sy>0 else 11)+sy*i
            pen.rectangle((x-1,y-1,x+1,y+1),"#1b101b")
        for i in (5,6,7,8,9):
            x,y = (12 if sx>0 else 11)+sx*i, (12 if sy>0 else 11)+sy*i
            pen.point((x,y),"white")
            pen.point((x+sx,y),"white")
write("marker")
