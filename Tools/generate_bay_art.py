"""
STARFALL – Fleet Ops backdrops in the art-direction style (hangar + supply bay).

Both rooms share one architecture: a dark bay with a wide panoramic window onto calm space
(the colony far below), a matte floor and one soft key light. No neon strips, no hazard stripes,
no glowing frames – the UI panels carry the information, the room only gives depth.

The hangar pad stays at (50 %, 72 %) with radii (20 %, 7 %) so the UI ring/shadow still line up.

Run:  python Tools/generate_bay_art.py   → Art/Menu/hangar_bg.png, Art/Menu/supply_bg.png
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from generate_menu_art import vgrad, layer, over, add, finish, vignette, stars, save, RNG

W, H = 3840, 2160
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art")
WALL = (14, 21, 33)
WALL_LO = (10, 15, 25)
MULLION = (20, 29, 43)
EDGE = (40, 56, 74)


def window_view(x0, y0, x1, y1, warm):
    """Calm space seen through the bay window, with the colony asteroid far below."""
    ww, wh = x1 - x0, y1 - y0
    view = vgrad((ww, wh), [(0, (6, 10, 20)), (1, (12, 19, 32))])
    stars(ImageDraw.Draw(view), (0, 0, ww, wh), 260, RNG)
    # gas giant limb, lit from the upper left
    pl = layer((ww, wh))
    box = [ww * 0.62, wh * 0.18, ww * 1.25, wh * 1.6]
    ImageDraw.Draw(pl).ellipse(box, fill=(24, 38, 52, 255))
    for k in range(8):
        y = wh * 0.22 + k * wh * 0.12
        ImageDraw.Draw(pl).ellipse([ww * 0.6, y, ww * 1.3, y + wh * 0.03], fill=(34, 52, 66, 110))
    m = Image.new("L", (ww, wh), 0)
    ImageDraw.Draw(m).ellipse(box, fill=255)
    pl.putalpha(Image.composite(pl.getchannel("A"), Image.new("L", (ww, wh), 0), m))
    view = over(view, pl.filter(ImageFilter.GaussianBlur(2)))
    rim = layer((ww, wh))
    ImageDraw.Draw(rim).arc(box, 170, 250, fill=(90, 130, 150, 180), width=5)
    view = add(view, rim)
    # the colony far below the window, small and warm
    col = Image.open(os.path.join(ROOT, "Background", "colony.png")).convert("RGBA")
    cw = int(ww * 0.5)
    ch = int(col.height * cw / col.width)
    col = col.resize((cw, ch), Image.LANCZOS)
    pad = layer((ww, wh))
    pad.paste(col, (int(ww * 0.12), int(wh - ch * 0.72)), col)
    view = over(view, pad)
    glow = layer((ww, wh))
    ImageDraw.Draw(glow).ellipse([ww * 0.1, wh * 0.7, ww * 0.64, wh * 1.2], fill=warm + (24,))
    view = add(view, glow.filter(ImageFilter.GaussianBlur(80)))
    return view


def bay(name, warm, extras):
    hz = int(H * 0.56)
    img = vgrad((W, H), [(0, (8, 12, 21)), (0.56, WALL), (0.57, (16, 23, 35)), (1, (7, 10, 18))])
    d = ImageDraw.Draw(img)

    # panoramic window with heavy mullions
    wx0, wy0, wx1, wy1 = int(W * 0.08), int(H * 0.1), int(W * 0.92), int(H * 0.48)
    img.paste(window_view(wx0, wy0, wx1, wy1, warm), (wx0, wy0))
    d = ImageDraw.Draw(img)
    d.rectangle([wx0 - 36, wy0 - 36, wx1 + 36, wy1 + 36], outline=MULLION, width=36)
    for t in (0.25, 0.5, 0.75):
        x = int(wx0 + (wx1 - wx0) * t)
        d.rectangle([x - 14, wy0, x + 14, wy1], fill=MULLION)
    d.line([(wx0, wy0 + 2), (wx1, wy0 + 2)], fill=EDGE, width=3)          # top edge catches the light
    # wall under the window
    d.rectangle([0, wy1 + 36, W, hz], fill=WALL)
    d.line([(0, wy1 + 38), (W, wy1 + 38)], fill=EDGE, width=3)
    for k in range(12):
        x = W * (k + 0.5) / 12
        d.line([(x, wy1 + 40), (x, hz)], fill=WALL_LO, width=5)
    # ceiling band
    d.rectangle([0, 0, W, wy0 - 36], fill=(7, 11, 19))

    # floor: matte plates in perspective
    vx, vy = W * 0.5, H * 0.42
    fl = vgrad((W, H - hz), [(0, (20, 28, 41)), (1, (8, 11, 19))])
    img.paste(fl, (0, hz))
    d = ImageDraw.Draw(img)
    for k in range(-12, 13):
        xb = vx + k * W * 0.1
        ta = (hz - vy) / (H - vy)
        d.line([(vx + (xb - vx) * ta, hz), (xb, H)], fill=(24, 33, 47), width=3)
    for i in range(1, 10):
        y = hz + (H - hz) * (i / 10) ** 1.9
        d.line([(0, y), (W, y)], fill=(24, 33, 47), width=3)
    d.line([(0, hz), (W, hz)], fill=EDGE, width=3)

    img = extras(img)

    # one key light from above, soft pool on the floor
    cone = layer((W, H))
    cd = ImageDraw.Draw(cone)
    cd.polygon([(W * 0.46, 0), (W * 0.54, 0), (W * 0.72, H * 0.86), (W * 0.28, H * 0.86)], fill=(170, 200, 220, 10))
    cd.ellipse([W * 0.26, H * 0.62, W * 0.74, H * 0.84], fill=(150, 190, 215, 26))
    img = add(img, cone.filter(ImageFilter.GaussianBlur(70)))
    img = vignette(img, 0.75)
    save(finish(img, (1920, 1080)), name)


def hangar_extras(img):
    d = ImageDraw.Draw(img)
    pcx, pcy, prx, pry = W * 0.5, H * 0.72, W * 0.2, H * 0.07
    # mechanical pad: plinth, deck, inner lift ring, bolt heads
    d.ellipse([pcx - prx * 1.1, pcy - pry * 1.1 + 18, pcx + prx * 1.1, pcy + pry * 1.1 + 18], fill=(6, 9, 15))
    d.ellipse([pcx - prx * 1.06, pcy - pry * 1.06, pcx + prx * 1.06, pcy + pry * 1.06], fill=(26, 35, 50), outline=EDGE, width=6)
    d.ellipse([pcx - prx * 0.78, pcy - pry * 0.78, pcx + prx * 0.78, pcy + pry * 0.78], outline=(36, 48, 66), width=8)
    d.ellipse([pcx - prx * 0.5, pcy - pry * 0.5, pcx + prx * 0.5, pcy + pry * 0.5], fill=(30, 40, 56), outline=(40, 54, 72), width=5)
    for i in range(28):
        a = i / 28 * 2 * math.pi
        bx, by = pcx + math.cos(a) * prx * 0.92, pcy + math.sin(a) * pry * 0.92
        d.ellipse([bx - 9, by - 4, bx + 9, by + 4], fill=(44, 58, 78))
    # two service gantries framing the pad
    for side in (-1, 1):
        x = pcx + side * W * 0.31
        d.rectangle([x - 26, H * 0.3, x + 26, H * 0.74], fill=(12, 18, 28))
        d.rectangle([x - 26, H * 0.3, x - 20, H * 0.74], fill=EDGE)
        d.rectangle([x - 60, H * 0.73, x + 60, H * 0.75], fill=(18, 25, 37))
    return img


def supply_extras(img):
    d = ImageDraw.Draw(img)
    rng = np.random.default_rng(5)
    # cargo stacks on both sides, silhouettes with a lit top edge
    for side in (-1, 1):
        base_x = W * 0.5 + side * W * 0.34
        y_floor = H * 0.8
        for col_i in range(4):
            x = base_x + side * col_i * W * 0.045 - W * 0.02
            h_total = 0
            for k in range(int(rng.integers(2, 5))):
                cw, ch = W * 0.04, H * rng.uniform(0.06, 0.09)
                y1 = y_floor - h_total
                d.rectangle([x, y1 - ch, x + cw, y1], fill=(16, 23, 34), outline=(24, 33, 47), width=4)
                d.line([(x, y1 - ch), (x + cw, y1 - ch)], fill=EDGE, width=3)
                if rng.uniform() < 0.3:
                    d.rectangle([x + cw * 0.15, y1 - ch * 0.6, x + cw * 0.45, y1 - ch * 0.5], fill=(120, 96, 64))
                h_total += ch + 6
    # loading platform in the middle
    d.rectangle([W * 0.3, H * 0.78, W * 0.7, H * 0.8], fill=(22, 30, 43))
    d.line([(W * 0.3, H * 0.78), (W * 0.7, H * 0.78)], fill=EDGE, width=3)
    return img


if __name__ == "__main__":
    bay("hangar_bg", (150, 190, 215), hangar_extras)
    bay("supply_bg", (229, 167, 79), supply_extras)
