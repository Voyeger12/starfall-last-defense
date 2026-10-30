"""
STARFALL - LAST DEFENSE : menu art generator (Hangar + Supply terminal).

Creates the illustrated backgrounds, the shared tech-frame UI kit and the custom icons
used by the redesigned Hangar and Supply menus. Everything is procedural and original.

Usage:  python Tools/generate_menu_art.py
Output: Assets/_Starfall/Art/Menu/*.png
"""
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Menu")
os.makedirs(OUT, exist_ok=True)
RNG = np.random.default_rng(4242)


def save(img, name):
    p = os.path.join(OUT, name + ".png")
    img.save(p)
    print("wrote", name, img.size)


def rgba(c, a=255):
    return tuple(int(max(0, min(255, v))) for v in c) + (int(a),)


def layer(size):
    return Image.new("RGBA", size, (0, 0, 0, 0))


def vgrad(size, stops):
    """Vertical gradient from list of (t, (r,g,b))."""
    w, h = size
    ys = np.linspace(0, 1, h)
    cols = np.zeros((h, 3))
    for i in range(3):
        cols[:, i] = np.interp(ys, [s[0] for s in stops], [s[1][i] for s in stops])
    arr = np.repeat(cols[:, None, :], w, axis=1)
    a = np.full((h, w, 1), 255)
    return Image.fromarray(np.concatenate([arr, a], axis=2).astype(np.uint8), "RGBA")


def glow(img, radius, strength=1.0):
    """Blurred copy for bloom-like light spill."""
    g = img.filter(ImageFilter.GaussianBlur(radius))
    if strength != 1.0:
        arr = np.asarray(g).astype(np.float32)
        arr[..., 3] *= strength
        g = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    return g


def add(base, top):
    """Additive blend of RGBA 'top' onto opaque 'base'."""
    b = np.asarray(base).astype(np.float32)
    t = np.asarray(top).astype(np.float32)
    k = t[..., 3:4] / 255.0
    b[..., :3] = np.clip(b[..., :3] + t[..., :3] * k, 0, 255)
    return Image.fromarray(b.astype(np.uint8), "RGBA")


def over(base, top):
    return Image.alpha_composite(base, top)


def finish(img, out_size):
    return img.resize(out_size, Image.LANCZOS)


def vignette(img, strength=0.65, power=2.2):
    w, h = img.size
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt(((xx / w - 0.5) / 0.62) ** 2 + ((yy / h - 0.5) / 0.6) ** 2)
    v = np.clip(1 - strength * np.clip(d, 0, 1.4) ** power, 0, 1)
    arr = np.asarray(img).astype(np.float32)
    arr[..., :3] *= v[..., None]
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def stars(d, box, n, rng):
    x0, y0, x1, y1 = box
    for _ in range(n):
        x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
        r = rng.uniform(0.6, 2.2)
        c = int(rng.uniform(120, 255))
        d.ellipse([x - r, y - r, x + r, y + r], fill=(c, c, min(255, c + 30), 255))


# ===========================================================================
# HANGAR BACKGROUND – orbital launch bay
# ===========================================================================
def hangar_bg():
    W, H = 3840, 2160
    hz = int(H * 0.56)          # floor horizon
    vx, vy = W * 0.5, H * 0.44  # vanishing point
    bwL, bwR, bwT = int(W * 0.19), int(W * 0.81), int(H * 0.12)
    img = vgrad((W, H), [(0, (6, 9, 18)), (0.5, (12, 17, 30)), (0.56, (16, 22, 38)), (1, (7, 9, 18))])
    d = ImageDraw.Draw(img)

    # --- back wall
    d.rectangle([bwL, bwT, bwR, hz], fill=(20, 27, 44, 255))
    for i in range(18):
        x = bwL + (bwR - bwL) * i / 18
        d.line([(x, bwT), (x, hz)], fill=(12, 16, 28, 255), width=5)
    for y in np.linspace(bwT, hz, 9):
        d.line([(bwL, y), (bwR, y)], fill=(26, 35, 56, 255), width=3)

    # --- observation window with planet
    wx0, wy0, wx1, wy1 = int(W * 0.31), int(H * 0.15), int(W * 0.69), int(H * 0.41)
    space = vgrad((wx1 - wx0, wy1 - wy0), [(0, (3, 5, 14)), (1, (10, 14, 34))])
    sd = ImageDraw.Draw(space)
    stars(sd, (0, 0, wx1 - wx0, wy1 - wy0), 420, RNG)
    pr = int((wx1 - wx0) * 0.55)
    pcx, pcy = int((wx1 - wx0) * 0.78), int((wy1 - wy0) * 1.35)
    planet = layer(space.size)
    pd = ImageDraw.Draw(planet)
    pd.ellipse([pcx - pr, pcy - pr, pcx + pr, pcy + pr], fill=(18, 60, 92, 255))
    for k in range(9):
        yb = pcy - pr + k * pr * 0.11
        pd.ellipse([pcx - pr * 1.02, yb, pcx + pr * 1.02, yb + pr * 0.05], fill=(34, 96, 128, 120))
    planet = planet.filter(ImageFilter.GaussianBlur(3))
    rim = layer(space.size)
    ImageDraw.Draw(rim).ellipse([pcx - pr, pcy - pr, pcx + pr, pcy + pr], outline=(70, 130, 160, 200), width=6)
    space = over(space, planet)
    space = add(space, glow(rim, 8, 0.5))
    space = add(space, rim)
    img.paste(space, (wx0, wy0))
    # window frame, struts, inner light line
    d.rectangle([wx0 - 26, wy0 - 26, wx1 + 26, wy1 + 26], outline=(46, 58, 84, 255), width=26)
    for t in (0.33, 0.66):
        x = int(wx0 + (wx1 - wx0) * t)
        d.rectangle([x - 9, wy0, x + 9, wy1], fill=(36, 46, 70, 255))
    lightline = layer((W, H))
    ImageDraw.Draw(lightline).rectangle([wx0 - 4, wy0 - 4, wx1 + 4, wy1 + 4], outline=(60, 120, 150, 200), width=4)
    img = add(img, glow(lightline, 8, 0.4))
    img = add(img, lightline)
    d = ImageDraw.Draw(img)

    # --- wall details: lit panels and status strips
    lights = layer((W, H))
    ld = ImageDraw.Draw(lights)
    for x in (W * 0.36, W * 0.64):
        d.rectangle([x - 160, H * 0.455, x + 160, hz - 30], fill=(15, 20, 34, 255), outline=(30, 40, 60, 255), width=6)
        ld.rectangle([x - 120, H * 0.47, x - 40, H * 0.475], fill=rgba((229, 167, 79), 150))
    img = add(img, lights)
    d = ImageDraw.Draw(img)
    # big stencil "07" on the wall
    x, y = bwL + 130, hz - 330
    sc = (34, 44, 66, 255)
    d.rectangle([x, y, x + 140, y + 220], outline=sc, width=44)
    d.rectangle([x + 190, y, x + 330, y + 46], fill=sc)
    d.polygon([(x + 330, y), (x + 330, y + 46), (x + 250, y + 220), (x + 200, y + 220)], fill=sc)

    # --- ceiling
    d.polygon([(0, 0), (W, 0), (bwR, bwT), (bwL, bwT)], fill=(10, 13, 24, 255))
    for t in np.linspace(0.05, 0.95, 11):
        x = W * t
        d.line([(x, 0), (bwL + (bwR - bwL) * t, bwT)], fill=(22, 29, 46, 255), width=12)
    for t in (0.35, 0.65):
        d.line([(0, bwT * t), (W, bwT * t)], fill=(18, 24, 40, 255), width=14)

    # --- side walls with pillars
    for side in (0, 1):
        def X(x):
            return x if side == 0 else W - x
        poly = [(X(0), 0), (X(bwL), bwT), (X(bwL), hz), (X(0), H * 0.84)]
        d.polygon(poly, fill=(13, 18, 32, 255))
        for k in range(4):
            t0, t1 = k / 4 + 0.06, k / 4 + 0.13
            xa, xb = bwL * (1 - t0), bwL * (1 - t1)
            ya0, yb0 = bwT * (1 - t0), bwT * (1 - t1)
            ya1 = hz + (H * 0.84 - hz) * t0
            yb1 = hz + (H * 0.84 - hz) * t1
            d.polygon([(X(xa), ya0), (X(xb), yb0), (X(xb), yb1), (X(xa), ya1)], fill=(24, 32, 52, 255))
        strip = layer((W, H))
        sdraw = ImageDraw.Draw(strip)
        for k in range(4):
            t = k / 4 + 0.095
            xa = bwL * (1 - t)
            sdraw.line([(X(xa), bwT * (1 - t) + 40), (X(xa), hz + (H * 0.84 - hz) * t - 40)], fill=(60, 120, 150, 110), width=4)
        # cables
        for k in range(5):
            y0 = bwT + 60 + k * 70
            sdraw.line([(X(0), y0 + 120), (X(bwL * 0.5), y0 + 260 + k * 20), (X(bwL), y0 + 80)], fill=(30, 40, 60, 255), width=10)
        img = over(img, strip)
        d = ImageDraw.Draw(img)

    # --- floor
    floor = [(0, H * 0.84), (bwL, hz), (bwR, hz), (W, H * 0.84), (W, H), (0, H)]
    fl = vgrad((W, H), [(0, (10, 14, 26)), (0.56, (24, 32, 50)), (1, (10, 13, 24))])
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).polygon(floor, fill=255)
    img.paste(fl, (0, 0), mask)
    d = ImageDraw.Draw(img)
    grid = layer((W, H))
    gd = ImageDraw.Draw(grid)
    for k in range(-14, 15):
        xb = vx + k * W * 0.09
        # from horizon to bottom along the perspective direction
        ta = (hz - vy) / (H - vy)
        gd.line([(vx + (xb - vx) * ta, hz), (xb, H)], fill=(50, 70, 100, 90), width=3)
    for i in range(1, 14):
        t = (i / 14) ** 2
        y = hz + (H - hz) * t
        gd.line([(0, y), (W, y)], fill=(50, 70, 100, int(40 + 60 * t)), width=3)
    grid = Image.composite(grid, layer((W, H)), mask)
    img = over(img, grid)
    d = ImageDraw.Draw(img)

    # --- launch pad (matches UI holo ring at 50% / 72%)
    pcx, pcy, prx, pry = W * 0.5, H * 0.72, W * 0.2, H * 0.07
    d.ellipse([pcx - prx * 1.08, pcy - pry * 1.08, pcx + prx * 1.08, pcy + pry * 1.08], fill=(16, 21, 36, 255))
    d.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=(28, 36, 58, 255))
    pad = layer((W, H))
    pdr = ImageDraw.Draw(pad)
    for k, s in enumerate([1.0, 0.78, 0.55]):
        pdr.ellipse([pcx - prx * s, pcy - pry * s, pcx + prx * s, pcy + pry * s], outline=(52, 66, 92, 255), width=10 - k * 2)
    # bolt heads around the outer ring
    for i in range(24):
        a = i / 24 * 2 * math.pi
        bx, by = pcx + math.cos(a) * prx * 0.9, pcy + math.sin(a) * pry * 0.9
        pdr.ellipse([bx - 10, by - 5, bx + 10, by + 5], fill=(40, 52, 74, 255))
    # amber hazard dashes around the pad
    for i in range(48):
        a0 = i / 48 * 2 * math.pi
        if i % 2:
            continue
        pts = []
        for a in np.linspace(a0, a0 + 2 * math.pi / 48, 6):
            pts.append((pcx + math.cos(a) * prx * 1.16, pcy + math.sin(a) * pry * 1.16))
        pdr.line(pts, fill=(44, 54, 72, 255), width=10)
    img = over(img, pad)
    refl = layer((W, H))
    ImageDraw.Draw(refl).ellipse([pcx - prx * 0.7, pcy - pry * 0.5, pcx + prx * 0.7, pcy + pry * 0.5], fill=(120, 170, 200, 30))
    img = add(img, refl.filter(ImageFilter.GaussianBlur(60)))
    d = ImageDraw.Draw(img)

    # --- light cones from ceiling lamps
    cones = layer((W, H))
    cd = ImageDraw.Draw(cones)
    x = W * 0.5
    cd.rectangle([x - 110, bwT - 10, x + 110, bwT + 6], fill=(200, 220, 235, 255))
    cd.polygon([(x - 100, bwT), (x + 100, bwT), (x + 760, H * 0.78), (x - 760, H * 0.78)], fill=(150, 190, 215, 14))
    img = add(img, cones.filter(ImageFilter.GaussianBlur(50)))
    haze = layer((W, H))
    ImageDraw.Draw(haze).rectangle([0, hz - 60, W, hz + 120], fill=(50, 90, 120, 30))
    img = add(img, haze.filter(ImageFilter.GaussianBlur(90)))

    img = vignette(img, 0.78)
    save(finish(img, (1920, 1080)), "hangar_bg")


# ===========================================================================
# SUPPLY BACKGROUND – logistics bay with racks and crates
# ===========================================================================
def crate(d, x, y, w, h, rng, base):
    shade = rng.uniform(0.75, 1.15)
    c = tuple(int(v * shade) for v in base)
    d.rectangle([x, y, x + w, y + h], fill=c + (255,))
    d.rectangle([x, y, x + w, y + h], outline=tuple(int(v * 1.5) for v in c) + (255,), width=4)
    d.line([(x + 8, y + 8), (x + w - 8, y + h - 8)], fill=tuple(int(v * 0.7) for v in c) + (255,), width=6)
    if rng.uniform() < 0.6:
        d.rectangle([x + w * 0.15, y + h * 0.38, x + w * 0.85, y + h * 0.52], fill=(200, 140, 40, 255))
    if rng.uniform() < 0.4:
        d.rectangle([x + w * 0.1, y + h * 0.7, x + w * 0.4, y + h * 0.8], fill=(230, 230, 230, 255))


def supply_bg():
    W, H = 3840, 2160
    hz = int(H * 0.62)
    img = vgrad((W, H), [(0, (10, 9, 10)), (0.6, (26, 22, 22)), (0.62, (30, 26, 24)), (1, (10, 9, 10))])
    d = ImageDraw.Draw(img)
    # back wall plates
    for i in range(24):
        x = W * i / 24
        d.line([(x, 0), (x, hz)], fill=(16, 14, 15, 255), width=6)

    # racks: three shelves of crates
    shelf_y = [int(H * 0.17), int(H * 0.33), int(H * 0.49)]
    palette = [(34, 44, 56), (40, 48, 58), (30, 38, 50), (46, 44, 46)]
    lights = layer((W, H))
    ldr = ImageDraw.Draw(lights)
    for si, sy in enumerate(shelf_y):
        top = sy - int(H * 0.13)
        x = int(W * 0.04)
        while x < W * 0.96:
            cw = int(RNG.uniform(120, 260))
            ch = int(RNG.uniform(H * 0.07, H * 0.12))
            crate(d, x, sy - ch, cw, ch, RNG, palette[int(RNG.integers(0, 4))])
            if RNG.uniform() < 0.35 and ch < H * 0.1:
                c2 = int(cw * RNG.uniform(0.5, 0.8))
                crate(d, x + 10, sy - ch - int(H * 0.05), c2, int(H * 0.05), RNG, palette[int(RNG.integers(0, 4))])
            x += cw + int(RNG.uniform(10, 40))
        d.rectangle([0, sy, W, sy + 26], fill=(46, 40, 36, 255))
        ldr.line([(0, sy + 2), (W, sy + 2)], fill=(150, 120, 80, 90), width=3)
        for px in np.linspace(W * 0.03, W * 0.97, 13):
            d.rectangle([px - 14, top - 30, px + 14, sy + 26], fill=(34, 30, 28, 255))
    img = add(img, lights)
    d = ImageDraw.Draw(img)

    # overhead crane rail with a hanging crate
    d.rectangle([0, int(H * 0.035), W, int(H * 0.06)], fill=(40, 36, 34, 255))
    for x in np.linspace(0, W, 40):
        d.line([(x, H * 0.035), (x + 48, H * 0.06)], fill=(60, 52, 46, 255), width=4)
    cx = int(W * 0.24)
    d.rectangle([cx - 70, int(H * 0.04), cx + 70, int(H * 0.08)], fill=(70, 60, 50, 255))
    d.line([(cx, H * 0.08), (cx, H * 0.15)], fill=(90, 90, 90, 255), width=6)
    crate(d, cx - 120, int(H * 0.15), 240, 150, RNG, (80, 60, 30))

    # left terminal wall + right bulkhead door
    term = layer((W, H))
    td = ImageDraw.Draw(term)
    td.rectangle([int(W * 0.015), int(H * 0.2), int(W * 0.12), int(H * 0.56)], fill=(16, 24, 34, 255), outline=(40, 58, 74, 255), width=6)
    img = over(img, term)
    d = ImageDraw.Draw(img)
    dx0 = int(W * 0.88)
    d.rectangle([dx0, int(H * 0.12), int(W * 0.99), hz], fill=(36, 32, 30, 255))
    for k in range(14):
        y0 = H * 0.12 + k * 60
        d.polygon([(dx0, y0), (dx0 + 60, y0), (dx0, y0 + 60)], fill=(44, 42, 44, 255))
    # floor with grating and hazard stripes
    fl = vgrad((W, H - hz), [(0, (36, 32, 30)), (1, (12, 11, 12))])
    img.paste(fl, (0, hz))
    d = ImageDraw.Draw(img)
    for x in range(0, W, 28):
        d.line([(x, hz), (W * 0.5 + (x - W * 0.5) * 2.4, H)], fill=(24, 22, 22, 255), width=3)
    for i in range(1, 12):
        y = hz + (H - hz) * (i / 12) ** 1.8
        d.line([(0, y), (W, y)], fill=(22, 20, 20, 255), width=3)
    stripe = layer((W, H))
    sd = ImageDraw.Draw(stripe)
    y0, y1 = hz + 40, hz + 110
    for x in range(-200, W + 200, 140):
        sd.polygon([(x, y1), (x + 70, y1), (x + 140, y0), (x + 70, y0)], fill=(60, 56, 52, 120))
    img = over(img, stripe)
    # amber cones
    cones = layer((W, H))
    cd = ImageDraw.Draw(cones)
    x = W * 0.36
    cd.rectangle([x - 90, H * 0.06, x + 90, H * 0.075], fill=(230, 215, 190, 255))
    cd.polygon([(x - 80, H * 0.07), (x + 80, H * 0.07), (x + 700, H), (x - 700, H)], fill=(220, 180, 130, 18))
    img = add(img, cones.filter(ImageFilter.GaussianBlur(40)))
    img = vignette(img, 0.72)
    save(finish(img, (1920, 1080)), "supply_bg")


# ===========================================================================
# UI KIT (9-slice frames, buttons, bars, chips)
# ===========================================================================
SS = 4


def kit(w, h, draw_fn):
    big = layer((w * SS, h * SS))
    draw_fn(ImageDraw.Draw(big), w * SS, h * SS, big)
    return big.resize((w, h), Image.LANCZOS)


def chamfer(w, h, c, cuts=(1, 1, 1, 1)):
    tl, tr, br, bl = [c * k for k in cuts]
    return [(tl, 0), (w - tr, 0), (w, tr), (w, h - br), (w - br, h), (bl, h), (0, h - bl), (0, tl)]


def frame_panel():
    def fn(d, w, h, im):
        c = w * 0.22
        d.polygon(chamfer(w, h, c), fill=(255, 255, 255, 255))
        b = 2.2 * SS
        inner = [(x + (b if x < w / 2 else -b), y + (b if y < h / 2 else -b)) for x, y in chamfer(w, h, c)]
        d.polygon(inner, fill=(0, 0, 0, 0))
        # corner brackets (thick L's)
        t = 5 * SS
        L = w * 0.36
        for (x, y, sx, sy) in [(0, 0, 1, 1), (w, 0, -1, 1), (w, h, -1, -1), (0, h, 1, -1)]:
            pass

    save(kit(128, 128, fn), "frame_panel")


def frame_card():
    def fn(d, w, h, im):
        c = w * 0.2
        d.polygon(chamfer(w, h, c, (0, 1, 0, 1)), fill=(255, 255, 255, 255))
        b = 2.2 * SS
        d.polygon(chamfer(w - 2 * b, h - 2 * b, c - b, (0, 1, 0, 1)), fill=(0, 0, 0, 0))
        inner = layer((w, h))
        ImageDraw.Draw(inner).polygon([(x + b, y + b) for x, y in chamfer(w - 2 * b, h - 2 * b, c - b, (0, 1, 0, 1))], fill=(255, 255, 255, 60))
        im.alpha_composite(inner)
    save(kit(128, 128, fn), "frame_card")


def frame_card_line():
    def fn(d, w, h, im):
        c = w * 0.2
        d.polygon(chamfer(w, h, c, (0, 1, 0, 1)), fill=(255, 255, 255, 255))
        b = 2.6 * SS
        d.polygon([(x + b, y + b) for x, y in chamfer(w - 2 * b, h - 2 * b, c - b, (0, 1, 0, 1))], fill=(0, 0, 0, 0))
    save(kit(128, 128, fn), "frame_card_line")


def frame_solid():
    def fn(d, w, h, im):
        d.polygon(chamfer(w, h, w * 0.2, (0, 1, 0, 1)), fill=(255, 255, 255, 255))
    save(kit(128, 128, fn), "frame_solid")


def plate(w, h, cut):
    # same chamfer as frame_solid: top-right and bottom-left corners cut
    return [(0, 0), (w - cut, 0), (w, cut), (w, h), (cut, h), (0, h - cut)]


def button_primary():
    def fn(d, w, h, im):
        d.polygon(plate(w, h, h * 0.22), fill=(255, 255, 255, 255))
    save(kit(192, 64, fn), "button_slant")

    def fn2(d, w, h, im):
        d.polygon(plate(w, h, h * 0.22), fill=(255, 255, 255, 255))
        b = 2 * SS
        inner = plate(w - 2 * b, h - 2 * b, h * 0.22 - b * 0.6)
        d.polygon([(x + b, y + b) for x, y in inner], fill=(0, 0, 0, 0))
    save(kit(192, 64, fn2), "button_slant_outline")


def tab():
    def fn(d, w, h, im):
        d.polygon(plate(w, h, h * 0.25), fill=(255, 255, 255, 255))
    save(kit(160, 48, fn), "tab")


def segment():
    def fn(d, w, h, im):
        d.rectangle([0, h * 0.2, w - 3 * SS, h * 0.8], fill=(255, 255, 255, 255))
    save(kit(24, 40, fn), "seg")


def keycap():
    def fn(d, w, h, im):
        d.rounded_rectangle([SS, SS, w - SS, h - SS], radius=8 * SS, outline=(255, 255, 255, 255), width=int(2.5 * SS))
        d.line([(10 * SS, h - 7 * SS), (w - 10 * SS, h - 7 * SS)], fill=(255, 255, 255, 120), width=SS)
    save(kit(48, 48, fn), "keycap")


def soft_shapes():
    # radial soft glow, holo ring, scan line, light beam, grid pattern
    def radial(size, falloff=2.2):
        yy, xx = np.mgrid[0:size, 0:size]
        r = np.sqrt((xx - size / 2) ** 2 + (yy - size / 2) ** 2) / (size / 2)
        a = np.clip(1 - r, 0, 1) ** falloff
        arr = np.dstack([np.full_like(a, 255), np.full_like(a, 255), np.full_like(a, 255), a * 255]).astype(np.uint8)
        return Image.fromarray(arr, "RGBA")
    save(radial(256), "glow_soft")

    def ring(d, w, h, im):
        cx, cy = w / 2, h / 2
        for r, wd, a in [(0.48, 3, 255), (0.44, 1.5, 140), (0.36, 2, 200), (0.30, 1, 120)]:
            rr = r * w
            d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], outline=(255, 255, 255, a), width=int(wd * SS))
        for i in range(72):
            a = i / 72 * 2 * math.pi
            r0, r1 = 0.40 * w, (0.425 if i % 6 else 0.46) * w
            d.line([(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], fill=(255, 255, 255, 200), width=int(1.5 * SS))
        for k in range(3):
            a0 = k * 120 + 10
            d.arc([cx - 0.33 * w, cy - 0.33 * w, cx + 0.33 * w, cy + 0.33 * w], a0, a0 + 70, fill=(255, 255, 255, 255), width=int(5 * SS))
    save(kit(512, 512, ring), "holo_ring")

    w, h = 512, 32
    yy = np.linspace(-1, 1, h)[:, None]
    xx = np.linspace(-1, 1, w)[None, :]
    a = np.exp(-(yy / 0.18) ** 2) * np.clip(1 - np.abs(xx) ** 3, 0, 1)
    arr = np.dstack([np.full((h, w), 255.0), np.full((h, w), 255.0), np.full((h, w), 255.0), a * 255]).astype(np.uint8)
    save(Image.fromarray(arr, "RGBA"), "scan_line")

    w, h = 256, 512
    yy = np.linspace(0, 1, h)[:, None]
    xx = np.linspace(-1, 1, w)[None, :]
    width = 0.18 + 0.82 * yy
    a = np.exp(-(xx / width) ** 2 * 2.5) * (1 - yy) ** 0.8 * np.clip(yy * 8, 0, 1)
    arr = np.dstack([np.full((h, w), 255.0), np.full((h, w), 255.0), np.full((h, w), 255.0), a * 200]).astype(np.uint8)
    save(Image.fromarray(arr, "RGBA"), "light_beam")

    def hexgrid(d, w, h, im):
        r = 14 * SS
        for row in range(-1, int(h / (r * 1.5)) + 2):
            for col in range(-1, int(w / (r * 1.732)) + 2):
                cx = col * r * 1.732 + (row % 2) * r * 0.866
                cy = row * r * 1.5
                pts = [(cx + r * math.cos(math.pi / 6 + k * math.pi / 3), cy + r * math.sin(math.pi / 6 + k * math.pi / 3)) for k in range(6)]
                d.polygon(pts, outline=(255, 255, 255, 60), width=SS)
    save(kit(128, 128, hexgrid), "hex_tile")


# ===========================================================================
# ICONS (white, tinted in UI)
# ===========================================================================
def icon(name, size, fn):
    big = layer((size * SS, size * SS))
    fn(ImageDraw.Draw(big), size * SS, big)
    g = glow(big, 3 * SS, 0.55)
    out = Image.alpha_composite(g, big).resize((size, size), Image.LANCZOS)
    save(out, name)


def hexpts(cx, cy, r, rot=0.0):
    return [(cx + r * math.cos(rot + k * math.pi / 3), cy + r * math.sin(rot + k * math.pi / 3)) for k in range(6)]


def icons():
    W = (255, 255, 255, 255)

    def credit(d, s, im):
        c = s / 2
        d.polygon(hexpts(c, c, s * 0.44, math.pi / 6), fill=W)
        d.polygon(hexpts(c, c, s * 0.34, math.pi / 6), fill=(0, 0, 0, 0))
        d.polygon(hexpts(c, c, s * 0.27, math.pi / 6), fill=W)
        d.arc([c - s * 0.15, c - s * 0.15, c + s * 0.15, c + s * 0.15], 40, 320, fill=(0, 0, 0, 0), width=int(s * 0.07))
    icon("icon_credit", 64, credit)

    def lock(d, s, im):
        d.arc([s * 0.3, s * 0.14, s * 0.7, s * 0.56], 180, 360, fill=W, width=int(s * 0.09))
        d.line([(s * 0.3, s * 0.35), (s * 0.3, s * 0.46)], fill=W, width=int(s * 0.09))
        d.line([(s * 0.7, s * 0.35), (s * 0.7, s * 0.46)], fill=W, width=int(s * 0.09))
        d.rounded_rectangle([s * 0.2, s * 0.44, s * 0.8, s * 0.86], radius=s * 0.06, fill=W)
        d.rectangle([s * 0.47, s * 0.56, s * 0.53, s * 0.72], fill=(0, 0, 0, 0))
    icon("icon_lock", 64, lock)

    def check(d, s, im):
        d.line([(s * 0.2, s * 0.52), (s * 0.42, s * 0.74), (s * 0.82, s * 0.28)], fill=W, width=int(s * 0.12), joint="curve")
    icon("icon_check", 64, check)

    def hull(d, s, im):
        d.polygon([(s * 0.5, s * 0.12), (s * 0.84, s * 0.26), (s * 0.78, s * 0.6), (s * 0.5, s * 0.9), (s * 0.22, s * 0.6), (s * 0.16, s * 0.26)], fill=W)
        d.polygon([(s * 0.5, s * 0.24), (s * 0.72, s * 0.33), (s * 0.68, s * 0.56), (s * 0.5, s * 0.76), (s * 0.32, s * 0.56), (s * 0.28, s * 0.33)], fill=(0, 0, 0, 0))
    icon("stat_hull", 64, hull)

    def speed(d, s, im):
        for k in range(3):
            x = s * (0.2 + k * 0.22)
            d.line([(x, s * 0.22), (x + s * 0.2, s * 0.5), (x, s * 0.78)], fill=W, width=int(s * 0.1))
    icon("stat_speed", 64, speed)

    def dash(d, s, im):
        d.line([(s * 0.14, s * 0.5), (s * 0.86, s * 0.5)], fill=W, width=int(s * 0.1))
        d.line([(s * 0.62, s * 0.28), (s * 0.86, s * 0.5), (s * 0.62, s * 0.72)], fill=W, width=int(s * 0.1))
        for y in (0.3, 0.7):
            d.line([(s * 0.14, s * y), (s * 0.42, s * y)], fill=W, width=int(s * 0.07))
    icon("stat_dash", 64, dash)

    def rate(d, s, im):
        for k in range(4):
            x = s * (0.2 + k * 0.2)
            d.rounded_rectangle([x - s * 0.05, s * 0.2, x + s * 0.05, s * 0.8], radius=s * 0.05, fill=W)
    icon("stat_rate", 64, rate)

    def damage(d, s, im):
        pts = []
        for k in range(16):
            a = k / 16 * 2 * math.pi
            r = s * (0.42 if k % 2 == 0 else 0.2)
            pts.append((s / 2 + math.cos(a) * r, s / 2 + math.sin(a) * r))
        d.polygon(pts, fill=W)
    icon("stat_damage", 64, damage)

    def threat(d, s, im):
        d.polygon([(s * 0.5, s * 0.1), (s * 0.92, s * 0.86), (s * 0.08, s * 0.86)], outline=W, width=int(s * 0.08))
        d.rectangle([s * 0.46, s * 0.36, s * 0.54, s * 0.62], fill=W)
        d.rectangle([s * 0.46, s * 0.68, s * 0.54, s * 0.76], fill=W)
    icon("icon_threat", 64, threat)

    def city(d, s, im):
        for x0, h in [(0.12, 0.4), (0.27, 0.6), (0.42, 0.3), (0.55, 0.72), (0.7, 0.45)]:
            d.rectangle([s * x0, s * (0.86 - h), s * (x0 + 0.12), s * 0.86], fill=W)
        d.line([(s * 0.06, s * 0.88), (s * 0.94, s * 0.88)], fill=W, width=int(s * 0.05))
    icon("icon_city", 64, city)

    def gridico(d, s, im):
        for k in range(3):
            d.polygon(hexpts(s * (0.25 + k * 0.25), s * 0.5, s * 0.13), outline=W, width=int(s * 0.06))
    icon("icon_grid", 64, gridico)

    def ships(d, s, im):
        d.polygon([(s * 0.5, s * 0.1), (s * 0.62, s * 0.55), (s * 0.9, s * 0.75), (s * 0.6, s * 0.78), (s * 0.5, s * 0.9), (s * 0.4, s * 0.78), (s * 0.1, s * 0.75), (s * 0.38, s * 0.55)], fill=W)
    icon("icon_ship", 64, ships)

    # large supply module icons (192 px)
    def p_grid(d, s, im):
        d.arc([s * 0.12, s * 0.2, s * 0.88, s * 0.96], 180, 360, fill=W, width=int(s * 0.05))
        for k in range(5):
            a = math.pi + (k + 0.5) / 5 * math.pi
            cx, cy = s / 2 + math.cos(a) * s * 0.3, s * 0.58 + math.sin(a) * s * 0.3
            d.polygon(hexpts(cx, cy, s * 0.085), outline=W, width=int(s * 0.03))
        for x0, h in [(0.3, 0.12), (0.42, 0.2), (0.54, 0.14), (0.64, 0.1)]:
            d.rectangle([s * x0, s * (0.78 - h), s * (x0 + 0.08), s * 0.78], fill=W)
        d.line([(s * 0.1, s * 0.8), (s * 0.9, s * 0.8)], fill=W, width=int(s * 0.04))
    icon("perk_grid", 192, p_grid)

    def p_arsenal(d, s, im):
        d.rectangle([s * 0.16, s * 0.48, s * 0.84, s * 0.84], outline=W, width=int(s * 0.045))
        d.line([(s * 0.16, s * 0.6), (s * 0.84, s * 0.6)], fill=W, width=int(s * 0.03))
        for k in range(3):
            x = s * (0.32 + k * 0.18)
            d.rounded_rectangle([x - s * 0.05, s * 0.14 + k * s * 0.03, x + s * 0.05, s * 0.5], radius=s * 0.05, fill=W)
        d.rectangle([s * 0.42, s * 0.66, s * 0.58, s * 0.76], fill=W)
    icon("perk_arsenal", 192, p_arsenal)

    def p_reroll(d, s, im):
        d.arc([s * 0.16, s * 0.16, s * 0.84, s * 0.84], 200, 340, fill=W, width=int(s * 0.06))
        d.arc([s * 0.16, s * 0.16, s * 0.84, s * 0.84], 20, 160, fill=W, width=int(s * 0.06))
        d.polygon([(s * 0.84, s * 0.32), (s * 0.94, s * 0.5), (s * 0.72, s * 0.48)], fill=W)
        d.polygon([(s * 0.16, s * 0.68), (s * 0.06, s * 0.5), (s * 0.28, s * 0.52)], fill=W)
        d.rounded_rectangle([s * 0.38, s * 0.32, s * 0.62, s * 0.68], radius=s * 0.03, outline=W, width=int(s * 0.04))
    icon("perk_reroll", 192, p_reroll)

    def p_credit(d, s, im):
        for k in range(3):
            y = s * (0.66 - k * 0.14)
            d.ellipse([s * 0.22, y - s * 0.08, s * 0.78, y + s * 0.08], outline=W, width=int(s * 0.04))
        d.polygon(hexpts(s * 0.5, s * 0.3, s * 0.14, math.pi / 6), fill=W)
        d.line([(s * 0.78, s * 0.18), (s * 0.78, s * 0.36)], fill=W, width=int(s * 0.04))
        d.line([(s * 0.69, s * 0.27), (s * 0.87, s * 0.27)], fill=W, width=int(s * 0.04))
    icon("perk_credit", 192, p_credit)

    def p_ship(d, s, im):
        d.polygon([(s * 0.42, s * 0.12), (s * 0.52, s * 0.5), (s * 0.78, s * 0.68), (s * 0.5, s * 0.7), (s * 0.42, s * 0.82), (s * 0.34, s * 0.7), (s * 0.06, s * 0.68), (s * 0.32, s * 0.5)], fill=W)
        d.line([(s * 0.8, s * 0.2), (s * 0.8, s * 0.44)], fill=W, width=int(s * 0.05))
        d.line([(s * 0.68, s * 0.32), (s * 0.92, s * 0.32)], fill=W, width=int(s * 0.05))
    icon("perk_ship", 192, p_ship)


if __name__ == "__main__":
    import sys
    if "--bg" in sys.argv:
        hangar_bg()
        raise SystemExit
    icons()
    frame_panel()
    frame_card()
    frame_card_line()
    frame_solid()
    button_primary()
    tab()
    segment()
    keycap()
    soft_shapes()
    hangar_bg()
    supply_bg()
    print("done")
