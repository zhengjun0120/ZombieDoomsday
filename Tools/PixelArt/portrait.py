"""The same 48px portrait grid in the combat HUD and in the sunset light."""
from ink import dot, pixel_line, poly

# Outline, dress, hair, ribbon, lace, blush, lips and skin.
DAY = "100e20 181533 252560 314394 5068cf 79aaff a9efff 2497f2 695b93 bdb8e3 fffaff ae4668 ff8e95 ffccbb fff1dd".split()
SUNSET = "090c19 111427 161e40 223466 324e91 4a73ba 81bcf3 497fd2 4a4268 796996 d8c6da 893249 ec7362 ffaf79 ffda9c".split()


def portrait(menu=False):
    K,N,B,C,D,H,X,Y,V,A,W,P,R,S,F = SUNSET if menu else DAY

    def at(x,y):
        return (523-x, 62+y) if menu else (x,y)

    def path(seq):
        return [v for x,y in zip(seq[::2],seq[1::2]) for v in at(x,y)]

    def fill(col,*seq):
        poly(col,*path(seq))

    def line(col,*seq):
        pixel_line(col,*path(seq))

    def mark(col,x,y):
        dot(col,*at(x,y))

    def grid(x,y,*rows):
        colors = dict(zip("#nbcdhxyvawprsF", SUNSET if menu else DAY))
        for j,row in enumerate(rows):
            for i,k in enumerate(row):
                if k != ".":
                    mark(colors[k], x+i, y+j)

    # Loose hair at the far shoulder and a fin with a white scalloped edge.
    fill(K,5,40,10,20,14,10,21,5,32,6,39,11,42,28,46,37,43,40,12,38)
    fill(B,8,39,13,16,22,7,33,8,38,13,41,29,44,36,36,39)
    fill(K,36,15,41,19,47,25,44,27,37,27)
    fill(C,38,18,46,25,38,24)
    line(W,39,24,42,25,43,26,46,25)
    # Face and soft cheek shadows.
    fill(K,13,15,31,8,39,16,40,23,39,30,36,34,30,38,26,38,17,33,14,26)
    fill(P,15,16,32,11,38,17,39,23,38,30,34,34,30,37,26,37,17,32)
    fill(R,17,17,32,12,37,18,38,26,37,31,32,35,28,37,18,32)
    fill(S,18,16,34,14,37,20,38,28,36,32,31,36,27,36,18,31)
    fill(F,19,23,23,19,31,22,35,17,37,21,35,27,36,31,31,35,27,35,20,31)
    # Reflected sky under the pupils and two different catchlights.
    grid(17,19, "...ppp....","..s...ps..","n.#####n..",".##nbbb#n.",".s#w#bbbn.",
         "..w##bdww.","..wdcbhww.","..shyxxdF.","...scbbs..","..rrsrs...","...srs....")
    grid(31,17, "..ppp..",".s...s.","..n###n",".#nbb##","nww#bb#","w##bbhw","wdcdyhw",
         "Fhxxds.",".sbbFs.","...rrs.","..srs..")
    mark(S,30,27)
    grid(26,30,"p....p",".pppr.",".prr..","..s...")
    # Bangs sweep across the bridge of the nose. The lower curls follow the tilt.
    fill(N,10,25,10,15,14,9,21,6,31,5,39,11,42,20,41,28,39,32,36,34,
         39,26,38,21,33,15,31,13,32,21,29,19,30,23,25,20,22,15,20,20,17,22,
         18,28,21,32,17,31,21,36,16,35,14,31,11,34)
    fill(B,11,28,11,16,15,10,22,7,31,6,38,11,41,20,40,29,38,31,40,24,
         36,17,30,11,31,19,27,16,29,22,24,18,22,13,19,19,16,22,17,28,19,31,
         15,29,18,34,14,31,12,32)
    fill(C,12,26,12,16,17,11,23,8,30,7,36,10,40,18,36,15,36,17,29,10,30,17,
         26,13,27,20,22,14,21,11,19,17,15,22,16,17)
    fill(D,13,20,15,14,20,10,18,14,19,14,16,18,16,16)
    fill(D,22,11,24,9,27,12,26,15,24,14,24,16)
    fill(D,27,9,31,8,35,11,37,15,33,12,33,14)
    line(H,14,16,16,14,16,15)
    line(H,23,12,24,13,25,12,26,13)
    line(H,31,10,33,11)
    line(D,22,15,26,20,28,21)
    line(D,13,20,14,26,16,29)
    line(H,14,25,15,28,18,30)
    line(H,40,25,39,29,37,32)
    fill(C,13,28,16,33,18,35,17,39,13,42,11,45,10,41,14,36)
    line(D,15,32,16,36,11,41,11,43)
    line(H,16,34,16,37,12,41,12,43)
    line(X,14,39,12,41)
    line(D,38,31,37,34,39,37,42,38)
    line(H,37,32,37,34,40,37)
    for x,y in [(10,16),(11,12),(14,9),(17,7),(21,6),(25,5),(29,5),(33,6),(36,8),(39,11)]:
        grid(x-2,y-3, ".nnn.","nwwan","wawwa","awwan","vvav.")
    line(K,24,7,23,3,20,0,13,0,8,4,7,7,9,8)
    line(D,23,7,22,3,19,1,13,1,9,4,8,6)
    line(H,21,3,19,1,15,1)
    # Near fin and blue grosgrain ribbon.
    fill(K,12,16,16,22,12,26,3,30,0,30,2,26)
    fill(C,12,18,14,22,10,26,2,28)
    fill(D,11,20,12,23,5,27)
    line(W,2,29,7,27,8,27,10,25,12,25,14,23)
    grid(7,14,"nnn...nnn","bhyn.nyhb","bxyybyyxb","bdbyxybdb","byybnbyyb","bbn...nbb")
    if menu:
        fill("090c19",10,16,12,20,8,25,-1,27,3,22)
        fill("324e91",10,17,11,21,6,24,1,26)
        line("d8c6da",1,26,6,24,8,24,11,21)
        mark("fff1b5",21,23)
        mark("fff1b5",34,21)
        line("81bcf3",21,26,23,26)
        line("81bcf3",33,24,34,24)
        # Rim light on the outward-facing edge.
        line("ff793e",38,8,41,11,42,18,47,24)
        line("ffad50",41,12,42,18)
        line("ffad50",13,0,19,0,22,2)
        line("ff793e",1,28,3,25,7,21)
        line("ffad50",8,5,12,1)
        line("ff793e",37,32,33,35,30,37)
        line("ffad50",35,34,33,35)
