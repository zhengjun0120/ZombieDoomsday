"""Architectural surfaces and prop sprites at 16 texels per world unit."""
from random import Random
from ink import setup, save, rect, pixel_line as line, dot, poly
rng = Random(326)
pick, rand = rng.choice, rng.randint
dark, shadow, steel, mid, edge, bright = "101423 1a2030 2a3245 424d60 687383 94a1aa".split()
rust, red, orange, yellow, cream = "6c3231 cc3533 ed7034 f3b854 fff1b3".split()

# Dull concrete slabs. Minimize high contrast seams behind moving characters.
def concrete(x, y, v):
    rect("303847", x, y, x+15, y+15)
    rect("474f5d", x, y, x+14, y+14)
    rect("414957", x, y+13, x+14, y+14)
    line("555e69", x+1, y, x+12, y)
    line("505765", x, y+2, x, y+11)
    line("4b5361", x+5, y+1, x+10, y+1)
    line("434b59", x+13, y+4, x+13, y+12)
    dot("394150", x, y)
    dot("424a5a", x+14, y)
    if v:
        for _ in range(10):
            u, w = x+rand(1,12), y+rand(2,12)
            line(pick(["343b4c","525a66","404757"]),u,w,u+rand(0,2),w)
        if v%2:
            line("303646",x+5,y,x+8,y+4,x+7,y+5,x+10,y+8)

setup(16,16)
concrete(0,0,0)
save("tile_floor",12,16)

# Chamfered steel and concrete barricade with a recessed face.
setup(16,16)
rect(dark,0,0,15,15)
rect(steel,0,1,15,12)
rect("556077",0,0,15,8)
rect(edge,1,1,14,6)
line(bright,1,0,14,0)
line("78879b",1,1,1,6)
rect(mid,3,2,12,5)
rect("606e83",4,3,12,5)
line("8491a1",2,7,13,7)
line(shadow,0,9,15,9)
rect(mid,2,10,13,12)
rect(steel,4,11,11,13)
rect(shadow,4,11,11,11)
for x in (1,13):
    rect(shadow,x,3,x+1,4)
    dot(bright,x,3)
    rect("33394c",x,11,x+1,13)
    dot(edge,x,11)
for x in (0,15):
    dot(shadow,x,0)
    line(mid,x,2,x,5)
    dot(shadow,x,8)
save("tile_wall",12,16)

for name in ("lobby","storage"):
    setup(112,32)
    for i in range(14):
        x,y = i%7*16,i//7*16
        if name=="lobby":
            concrete(x,y,i)
            continue
        rect("3b272c",x,y,x+15,y+15)
        for j in range(3):
            u = y+j*5
            length = 4 if j==2 else 3
            rect(pick(["764735","754333","724032"]),x,u,x+15,u+length)
            line("915436",x,u,x+15,u)
            line("5b342f",x,u+length,x+15,u+length)
            for _ in range(4):
                a,b = x+rand(0,12),u+rand(1,2)
                line(pick(["663930","824a35"]),a,b,min(x+15,a+rand(1,6)),b)
            if i or j==1:
                a = x+(j*8+4+i*3)%16
                line("482c2c",a,u,a,u+length)
                if a<x+13:
                    dot("482c2c",a+2,u+2)
                    dot("a16642",a+2,u+1)
        if i>0:
            line("4c2e2a",x+1,y+1,x+4,y+3,x+9,y+3)
            line("8a4d33",x+3,y+3,x+7,y+4)
    save("tile_"+name,6,20)

# Side profiles are authored facing right. Store with the muzzle up for PlayerView.
# Each row is one pixel high. The bore sits between rows 4 and 5.
def held_weapon(name, rows):
    length = len(rows[0])
    setup(16,length)
    palette = dict(zip("#ndmshbctlag", (
        "0a0d1a","182032","303b52","546985","92aec6","e3eddf",
        "a66641","e9b573","57e3d9","904131","c5743d","fdb95e")))
    for y,row in enumerate(rows):
        assert len(row)==length, row
        for x,ch in enumerate(row):
            if ch!=".":
                dot(palette[ch], y+3, length-1-x)
    save("wpn_"+name,16,16)

held_weapon("rifle", [
    "..........####..........",
    "..........#mt#....##....",
    "#......##.#dt#....#s#.##",
    "##########mmm###########",
    "#mssss#mhssmms#hcccc#ms#",
    "#mndd##ndmnnmd#bnbnb#nd#",
    "#dm###.##dhddm#cbggc#.##",
    "#m#.....#gg##dm##aa#....",
    "##.....#da#.#dm#.##.....",
    ".......###..#ndm#.......",
    ".............#dm#.......",
    "..............##........",
])

# Looking down the length of the rifle, the butt is tucked under the
# shoulder. Keep the same 12 pixels ahead of the pivot as the side view.
held_weapon("rifle_front", [
    "................",
    "..####..........",
    ".##mt#....##....",
    "##mmd######s####",
    "#hssmms#hccc#ms#",
    "#dmnnmd#bnbb#nd#",
    "#ndhdm#cbggc#.##",
    ".#gg#dm##aa#....",
    ".#aa#dm#.##.....",
    "..###ndm#.......",
    ".....###........",
])

held_weapon("pistol", [
    "................",
    "................",
    "......##.....##.",
    ".....###########",
    ".....#hssmsshms#",
    ".....#mdmdmmmdm#",
    ".....##nddn#####",
    ".....#ga##.#....",
    ".....#al###.....",
    "....#al#........",
    "....####........",
])

# Unused shotgun placeholder.
setup(16,16)
rect(dark,6,2,9,15)
rect("56657b",7,3,8,14)
rect("c3d8da",7,3,7,6)
rect(dark,5,6,10,12)
rect(mid,6,7,9,11)
rect("c29a68",6,6,9,8)
line(orange,6,6,6,8)
line(edge,6,9,6,11)
dot(cream,7,9)
save("wpn_shotgun",12,16)

# Vending machines use a common steel cabinet, glass and bottle silhouette.
for name, base, glow, symbol in [
    ("health","c02743","ff6364",["..##..","..##..","######","######","..##..","..##.."]),
    ("damage","c05d21","ffb62e",["...##.","..##..",".####.","...##.","..##..",".##..."]),
    ("move","47853f","a3e549",["#..#..","##.##.",".##.##",".##.##","##.##.","#..#.."]),
    ("reload","11798a","60ecda",[".####.","##..##","##....","##.###","##..##",".####."]),
    ("quick","7445b4","d990ff",["######",".####.","..##..","..##..",".####.","######"])
]:
    setup(16,32)
    rect(dark,1,2,14,30)
    rect(dark,0,4,15,28)
    rect(mid,1,3,14,27)
    rect(steel,2,5,13,26)
    rect(shadow,2,14,13,24)
    rect(dark,2,4,13,13)
    rect(base,3,5,12,12)
    rect(glow,2,3,13,3)
    rect(bright,4,2,11,2)
    line(glow,1,5,1,20)
    line(base,14,6,14,21)
    for row,data in enumerate(symbol):
        for col,ch in enumerate(data):
            if ch=="#": dot("fff3da",5+col,6+row)
    for x in [3,6,9]:
        rect(base,x,16,x+1,19)
        dot(glow,x,16)
        line(cream,x,18,x+1,18)
    rect(dark,4,22,10,25)
    rect(glow,5,22,9,22)
    rect(yellow,12,16,12,17)
    line(bright,1,27,13,27)
    rect(dark,2,29,4,30)
    rect(dark,11,29,13,30)
    save("fac_drink_"+name,8,16)

# An amber sidearm supply crate and a cyan rifle counter.
for pistol in (False,True):
    setup(32,32)
    glow, stencil = ("ffb132","fff2b0") if pistol else ("53b4bf","d7ffed")
    rect(dark,1,6,30,26)
    rect(steel,2,7,29,24)
    rect(edge,3,7,28,8)
    rect(shadow,4,10,27,21)
    rect(dark,5,11,26,20)
    for x in (2,26):
        rect(mid,x,7,x+3,25)
        rect(yellow,x,8,x+3,10)
        rect(orange,x,21,x+3,23)
        line(bright,x,7,x+2,7)
    line(glow,7,9,24,9)
    if pistol:
        rect(glow,8,13,18,15)
        rect(stencil,8,13,18,13)
        poly(glow,10,15,13,15,11,19,8,19)
        line(glow,12,17,15,17,16,15)
        for x in (20,23):
            rect(glow,x,14,x+1,18)
            dot(stencil,x,13)
            rect(stencil,x,18,x+1,18)
    else:
        poly(glow,7,14,12,14,7,17)
        rect(glow,10,14,22,15)
        rect(stencil,11,14,21,14)
        rect(glow,13,16,14,18)
        rect(glow,16,16,17,17)
        rect(glow,17,18,18,19)
        rect(stencil,14,12,16,13)
        line(glow,22,14,24,14)
    rect(edge,10,22,21,23)
    rect(dark,13,23,18,25)
    save("prop_pistol_ammo" if pistol else "prop_weapon_buy",8,16)

for opened in [False,True]:
    setup(32,32)
    rect(dark,0,1,31,30)
    rect(steel,1,2,30,28)
    rect(mid,2,3,29,26)
    rect(dark,4,5,27,26)
    rect("281522" if opened else shadow,5,6,26,25)
    line(edge,2,3,28,3)
    for x in (1,28):
        rect(steel,x,4,x+2,26)
        for y in (5,24): dot(bright,x+1,y)
    for x in range(6,26,4):
        poly(yellow if not opened else red,x,3,x+2,3,x+1,5,x-1,5)
        if not opened: rect(steel,x,7,x+1,24)
    line(edge,4,27,27,27)
    if opened:
        for x,y in [(8,14),(17,11),(19,21)]:
            rect(red,x,y,x+1,y+1)
            rect(red,x+5,y,x+6,y+1)
            dot(yellow,x,y)
    save("spawn_hatch_"+("open" if opened else "closed"),6,16)
