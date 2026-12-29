"""Small integer-grid drawing vocabulary. No image inputs or font files."""
from PIL import Image, ImageDraw
from pathlib import Path


def setup(w, h):
    global im, pen
    im = Image.new('RGBA', (w, h))
    pen = ImageDraw.Draw(im)
    return im

def c(color):
    return '#'+color if color else (0, 0, 0, 0)

def pts(seq):
    return list(zip(seq[::2], seq[1::2]))

def poly(color, *xy):
    pen.polygon(pts(xy), fill=c(color))

def pixel_line(color, *xy):
    pen.line(pts(xy), fill=c(color))

def dot(color, x, y):
    pen.point((x, y), fill=c(color))

def rect(color, x, y, u, v):
    pen.rectangle((min(x, u), min(y, v), max(x, u), max(y, v)), fill=c(color))

def ellipse(color, x, y, w, h):
    pen.ellipse((x-w, y-h, x+w, y+h), fill=c(color))

def band(colors, y0, y1):
    return colors[min(len(colors)-1, max(0, int(y0*len(colors)/y1)))]


# Keep authoring output outside the live Unity project until reviewed.
def save(name, scale, max_colors):
    colors  =  im.getcolors(max_colors + 1)
    if not colors or sum(px[3] == 255 for _, px in colors) > max_colors:
        raise ValueError(f"{name} exceeds {max_colors} colors")
    if any(px[3] not in (0, 255) for _, px in colors):
        raise ValueError(f"{name} has translucent pixels")
    dest  =  Path(__file__).resolve().parents[2] / "Builds" / "PixelArt"
    dest.mkdir(parents=True, exist_ok=True)
    print(name, im.size, sum(px[3] == 255 for _, px in colors), "colors")
    im.save(dest / (name + ".png"), optimize=True)
    large  =  im.resize((im.width * scale, im.height * scale), Image.Resampling.NEAREST)
    large.save(dest / (name + "_preview.png"))
