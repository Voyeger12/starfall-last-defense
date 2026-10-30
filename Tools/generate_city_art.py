"""
STARFALL – the AEGIS colony, art-direction pass 2.

Same restrained palette as the rest of the game, but with a real skyline:
  * two depth layers (hazy back towers, detailed front blocks)
  * a central landmark: the AEGIS spire that projects the dome (teal emitter ring, red beacon)
  * varied architecture: stepped towers, slanted roofs, twin towers with a skybridge,
    rooftop tanks and antennas, a landing pad with marker lights
  * lit floors in bands (people live here), warm with a few cool accents
  * industry on the asteroid flanks: mining derricks, pipes, habitat windows in the rock
  * one key light from the upper left (lit roof edges / left facades), soft warm light haze

Writes Art/Background/colony.png (2560 x 400).  Run:  python Tools/generate_city_art.py
"""
import numpy as np
from scipy import ndimage

from generate_art import out, save_rgba

W, H = 2560, 400
BG = np.array([0x0B, 0x12, 0x20]) / 255.0
WARM = np.array([0.98, 0.80, 0.52])
COOL = np.array([0.55, 0.84, 0.90])
TEAL = np.array([0x47, 0xC9, 0xDA]) / 255.0
RED = np.array([0.92, 0.34, 0.34])


class City:
    def __init__(self, seed):
        self.rng = np.random.default_rng(seed)
        self.rgb = np.zeros((H, W, 3))
        self.a = np.zeros((H, W))

    def put(self, y0, y1, x0, x1, col, alpha=1.0):
        y0, y1, x0, x1 = max(0, int(y0)), min(H, int(y1)), max(0, int(x0)), min(W, int(x1))
        if y1 <= y0 or x1 <= x0:
            return
        self.rgb[y0:y1, x0:x1] = col
        self.a[y0:y1, x0:x1] = np.maximum(self.a[y0:y1, x0:x1], alpha)

    def lights(self, y0, y1, x0, x1, density, warm=0.85, size=(4, 3), pitch=(9, 7), band=True):
        rng = self.rng
        for wy in range(int(y0) + 6, int(y1) - 4, pitch[0]):
            # whole floors switch on together → reads as inhabited, not noise
            floor_on = rng.uniform() < density * 1.6 if band else True
            for wx in range(int(x0) + 4, int(x1) - 3, pitch[1]):
                p = 0.75 if floor_on else density * 0.35
                if rng.uniform() < p:
                    c = WARM if rng.uniform() < warm else COOL
                    self.put(wy, wy + size[0], wx, wx + size[1], np.minimum(c * rng.uniform(0.85, 1.15), 1.0))


def rock_mask(rng):
    xs = np.arange(W) / W
    plateau = 0.47 + 0.012 * np.sin(xs * 23) + 0.008 * ndimage.gaussian_filter1d(rng.standard_normal(W), 6)
    taper = np.clip(np.minimum(xs, 1 - xs) / 0.09, 0, 1)
    top = plateau + (1 - np.sin(taper * np.pi / 2)) * 0.42
    bottom = 1.05 + 0.08 * ndimage.gaussian_filter1d(rng.standard_normal(W), 20) - 0.25 * (1 - taper) ** 2
    return top, bottom


def tower(c, x, w, ground, h, base, layer_front, style):
    """One building. style: block, stepped, slant, needle."""
    rng = c.rng
    y_top = ground - h
    g = np.linspace(1.25, 0.78, max(1, int(h)))[:, None, None]

    def body(x0, x1, yt):
        hh = ground - int(yt)
        if hh <= 0:
            return
        c.rgb[int(yt):ground, int(x0):int(x1)] = base * g[-hh:]
        c.a[int(yt):ground, int(x0):int(x1)] = 1.0
        # key light: left facade and roof edge catch the light
        c.rgb[int(yt):ground, int(x0):int(x0) + 2] *= 1.3
        roof = np.array([0.46, 0.55, 0.6]) if layer_front else np.array([0.3, 0.38, 0.46])
        c.put(yt, yt + 2, x0, x1, roof)

    if style == "stepped":
        body(x, x + w, y_top + h * 0.35)
        body(x + w * 0.15, x + w * 0.85, y_top + h * 0.12)
        body(x + w * 0.32, x + w * 0.68, y_top)
    elif style == "slant":
        body(x, x + w, y_top + 10)
        for k in range(10):          # slanted roof
            c.put(y_top + k, y_top + k + 1, x, x + w * (0.3 + 0.07 * k), base * 1.15)
        c.put(y_top, y_top + 2, x, x + w * 0.3, np.array([0.46, 0.55, 0.6]))
    elif style == "needle":
        body(x, x + w, y_top + 18)
        c.put(y_top, y_top + 18, x + w * 0.4, x + w * 0.6, base * 1.1)
    else:
        body(x, x + w, y_top)
    if layer_front:
        c.lights(y_top + 4, ground - 2, x, x + w, density=0.34)
        if rng.uniform() < 0.35 and h > 70:        # rooftop tank / antenna
            ax = int(x + w * rng.uniform(0.25, 0.7))
            c.put(y_top - 14, y_top, ax, ax + 2, np.array([0.25, 0.29, 0.33]))
            if rng.uniform() < 0.5:
                c.put(y_top - 16, y_top - 13, ax - 1, ax + 3, RED * 0.9)
        elif rng.uniform() < 0.3:
            c.put(y_top - 6, y_top, x + 6, x + 18, np.array([0.2, 0.24, 0.28]))
    else:
        c.lights(y_top + 4, ground - 2, x, x + w, density=0.14, warm=0.6, size=(3, 2), pitch=(9, 8))


def spire(c, cx, ground):
    """The AEGIS emitter – the landmark the dome is projected from."""
    base = np.array([0.24, 0.3, 0.38])
    h = 172
    for y in range(ground - h, ground):
        t = (y - (ground - h)) / h
        half = 6 + 26 * t ** 1.6
        c.put(y, y + 1, cx - half, cx + half, base * (0.85 + 0.4 * (1 - t)))
        c.put(y, y + 1, cx - half, cx - half + 2, base * 1.5)
    # emitter ring and mast
    c.put(ground - h - 26, ground - h, cx - 2, cx + 2, np.array([0.3, 0.36, 0.4]))
    c.put(ground - h + 30, ground - h + 34, cx - 16, cx + 16, TEAL * 0.75)
    c.put(ground - h + 64, ground - h + 67, cx - 21, cx + 21, TEAL * 0.55)
    c.put(ground - h - 30, ground - h - 25, cx - 3, cx + 3, RED)
    # lit observation band
    c.lights(ground - h + 80, ground - h + 110, cx - 24, cx + 24, density=1.0, warm=1.0, size=(2, 2), pitch=(5, 4), band=False)


def domes(c, top):
    for cx in (0.25, 0.75):
        px = int(cx * W)
        r = 62
        ground = int(top[px] * H) + 4
        yy, xx = np.mgrid[0:H, 0:W]
        d = np.sqrt((xx - px) ** 2 + ((yy - ground) * 1.3) ** 2)
        dome = (d < r) & (yy < ground)
        edge = dome & (d > r - 2)
        glass = dome & ~edge
        c.rgb[glass] = c.rgb[glass] * 0.6 + np.array([0.12, 0.2, 0.24]) * 0.55
        c.a[glass] = np.maximum(c.a[glass], 0.85)
        # greenery under the glass
        park = glass & (yy > ground - 14)
        c.rgb[park] = np.array([0.18, 0.32, 0.26])
        c.rgb[edge] = np.array([0.45, 0.6, 0.66])
        c.a[edge] = 1.0


def flank_industry(c, top, bottom):
    rng = c.rng
    for side in (0, 1):
        for k in range(3):
            fx = 0.04 + 0.018 * k
            x = int((fx if side == 0 else 1 - fx) * W)
            y = int(top[x] * H)
            # derrick
            for j in range(24):
                c.put(y - j * 2, y - j * 2 + 1, x - (12 - j // 2), x + (12 - j // 2), np.array([0.2, 0.22, 0.26]))
            c.put(y - 52, y - 48, x - 1, x + 2, np.array([0.85, 0.55, 0.3]))
        # pipes along the slope
        for j in range(3):
            xs = np.arange(int(0.02 * W), int(0.1 * W)) if side == 0 else np.arange(int(0.9 * W), int(0.98 * W))
            for x in xs[::1]:
                y = int(top[x] * H) + 10 + j * 9
                if y < H - 2:
                    c.put(y, y + 3, x, x + 1, np.array([0.24, 0.26, 0.3]))
    # habitat windows cut into the rock
    for _ in range(46):
        x = int(rng.integers(int(0.1 * W), int(0.9 * W)))
        y = int((top[x] + rng.uniform(0.12, 0.38)) * H)
        if y >= bottom[x] * H - 10 or y >= H - 4:
            continue
        w = int(rng.integers(3, 9))
        c.put(y, y + 3, x, x + w, WARM * rng.uniform(0.45, 0.7))


def colony():
    rng = np.random.default_rng(91)
    top, bottom = rock_mask(rng)
    yy = (np.arange(H) / H)[:, None]
    rock = ((yy > top[None, :]) & (yy < bottom[None, :])).astype(float)
    rock = ndimage.gaussian_filter(rock, 0.8)
    n1 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 3)
    n2 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 12)
    nz = n1 / np.abs(n1).max() * 0.5 + n2 / np.abs(n2).max()
    depth = np.clip((yy - top[None, :]) / 0.4, 0, 1)
    strata = 0.06 * np.sin((yy * 90 + n2 * 2.5) * 1.0)
    rock_rgb = np.array([0.2, 0.2, 0.23])[None, None, :] * (0.8 + 0.28 * nz[..., None] + strata[..., None]) * (1.15 - 0.75 * depth[..., None])
    rim = np.exp(-((yy - top[None, :]) / 0.01) ** 2) * (yy >= top[None, :] - 0.01)
    rock_rgb += rim[..., None] * np.array([0.22, 0.32, 0.36])

    back = City(7)
    front = City(91)
    lo, hi = int(W * 0.1), int(W * 0.9)

    def ground_at(x):
        return int(top[int(np.clip(x, 0, W - 1))] * H) + 4

    def envelope(x):
        return 0.55 + 0.45 * np.sin(np.pi * (x - lo) / (hi - lo))

    # back layer: tall, hazy, few lights
    x = lo + 20
    while x < hi - 40:
        w = int(back.rng.integers(30, 70))
        h = int(back.rng.integers(90, 150) * envelope(x))
        tower(back, x, w, ground_at(x + w // 2) - 4, h, np.array([0.17, 0.22, 0.3]), False,
              back.rng.choice(["block", "stepped", "needle"]))
        x += w + int(back.rng.integers(10, 40))

    # front layer: varied blocks, landmark, skybridge, landing pad
    cx = W // 2
    x = lo
    styles = ["block", "block", "stepped", "slant", "needle"]
    while x < hi:
        if abs(x - cx) < 70:
            x = cx + 70
            continue
        if abs(x - int(W * 0.25)) < 70 or abs(x - int(W * 0.75)) < 70:
            x += 140
            continue
        w = int(front.rng.integers(26, 84))
        h = int(front.rng.integers(30, 120) * envelope(x))
        tower(front, x, w, ground_at(x + w // 2), h, np.array([0.22, 0.28, 0.36]) * front.rng.uniform(0.85, 1.08), True,
              front.rng.choice(styles))
        x += w + int(front.rng.integers(2, 12))
    # twin towers with a skybridge
    for tx in (int(W * 0.38), int(W * 0.62)):
        g = ground_at(tx)
        tower(front, tx - 52, 34, g, 140, np.array([0.24, 0.3, 0.38]), True, "block")
        tower(front, tx + 18, 34, g, 128, np.array([0.24, 0.3, 0.38]), True, "block")
        front.put(g - 100, g - 92, tx - 18, tx + 18, np.array([0.2, 0.26, 0.32]))
        front.lights(g - 100, g - 92, tx - 18, tx + 18, density=1.0, warm=0.5, size=(2, 2), pitch=(4, 4), band=False)
    spire(front, cx, ground_at(cx))
    # landing pad on the right flank of the plateau
    px = int(W * 0.86)
    g = ground_at(px)
    front.put(g - 8, g, px - 50, px + 50, np.array([0.2, 0.23, 0.27]))
    for k in range(5):
        front.put(g - 10, g - 8, px - 46 + k * 23, px - 44 + k * 23, TEAL * 0.8 if k % 2 == 0 else WARM * 0.8)

    # composite: rock → back (hazed) → front
    rgb = rock_rgb.copy()
    a = rock.copy()
    haze = np.array([0.1, 0.15, 0.22])
    brgb = back.rgb * 0.85 + haze * 0.15
    rgb = rgb * (1 - back.a[..., None]) + brgb * back.a[..., None]
    a = np.maximum(a, back.a)
    rgb = rgb * (1 - front.a[..., None]) + front.rgb * front.a[..., None]
    a = np.maximum(a, front.a)
    domes_c = City(3)
    domes_c.rgb, domes_c.a = rgb, a
    domes(domes_c, top)
    flank_industry(domes_c, top, bottom)
    rgb, a = domes_c.rgb, domes_c.a

    # soft warm light spill over the skyline (very subtle)
    spill = ndimage.gaussian_filter(front.a * 1.0, 18) * 0.16
    rgb = rgb + spill[..., None] * WARM * 0.5
    a = np.maximum(a, spill * 0.6)
    rgb = ndimage.gaussian_filter(rgb, (0.5, 0.5, 0))
    rgb = np.where(a[..., None] > 0.01, rgb, BG)
    save_rgba(np.clip(rgb, 0, 1), np.clip(a, 0, 1), out("Background", "colony"))


if __name__ == "__main__":
    colony()


def colony_bg():
    """Colony command tab backdrop: the colony under its dome, calm space, one gas giant limb."""
    import os
    from PIL import Image, ImageDraw, ImageFilter
    from generate_menu_art import vgrad, layer, over, add, glow, finish, vignette, stars, save, RNG

    Wd, Hd = 3840, 2160
    img = vgrad((Wd, Hd), [(0, (8, 13, 24)), (0.6, (14, 22, 36)), (1, (8, 12, 22))])
    stars(ImageDraw.Draw(img), (0, 0, Wd, Hd * 0.75), 320, RNG)

    # gas giant limb, lit from the upper left like every planet in the game
    pl = layer((Wd, Hd))
    pd = ImageDraw.Draw(pl)
    box = [Wd * 0.58, -Hd * 0.62, Wd * 1.32, Hd * 0.36]
    pd.ellipse(box, fill=(22, 36, 50, 255))
    for k in range(10):
        y = -Hd * 0.55 + k * Hd * 0.09
        pd.ellipse([Wd * 0.57, y, Wd * 1.33, y + Hd * 0.025], fill=(34, 52, 66, 120))
    mask = Image.new("L", (Wd, Hd), 0)
    ImageDraw.Draw(mask).ellipse(box, fill=255)
    pl.putalpha(Image.composite(pl.getchannel("A"), Image.new("L", (Wd, Hd), 0), mask))
    img = over(img, pl.filter(ImageFilter.GaussianBlur(3)))
    rim = layer((Wd, Hd))
    ImageDraw.Draw(rim).arc(box, 95, 200, fill=(90, 130, 150, 200), width=6)
    img = add(img, rim)

    # the colony, same art as in-game, slightly larger
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art")
    col = Image.open(os.path.join(root, "Background", "colony.png")).convert("RGBA")
    cw = int(Wd * 0.9)
    ch = int(col.height * cw / col.width)
    col = col.resize((cw, ch), Image.LANCZOS)
    cx, cy = (Wd - cw) // 2, int(Hd * 1.0 - ch * 0.86)
    padded = layer((Wd, Hd))
    padded.paste(col, (cx, cy), col)

    # dome: faint fill + thin hairline, very soft bloom
    dome = layer((Wd, Hd))
    dd = ImageDraw.Draw(dome)
    rx, ry = cw * 0.5, ch * 0.62
    ccx, ccy = Wd * 0.5, cy + ch * 0.5
    dd.pieslice([ccx - rx, ccy - ry, ccx + rx, ccy + ry], 180, 360, fill=(71, 201, 218, 14))
    line = layer((Wd, Hd))
    ImageDraw.Draw(line).arc([ccx - rx, ccy - ry, ccx + rx, ccy + ry], 180, 360, fill=(71, 201, 218, 170), width=5)
    img = over(img, dome)
    img = over(img, padded)
    img = add(img, glow(line, 10, 0.35))
    img = over(img, line)
    # warm light haze above the skyline
    haze = layer((Wd, Hd))
    ImageDraw.Draw(haze).ellipse([Wd * 0.2, cy - ch * 0.1, Wd * 0.8, cy + ch * 0.35], fill=(229, 167, 79, 22))
    img = add(img, haze.filter(ImageFilter.GaussianBlur(120)))
    img = vignette(img, 0.72)
    save(finish(img, (1920, 1080)), "colony_bg")


if __name__ == "__main__" and True:
    colony_bg()
