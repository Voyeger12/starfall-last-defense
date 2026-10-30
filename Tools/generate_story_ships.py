"""
STARFALL – cinematic ships and atmosphere for the story intro (Art/Menu).

All ships point up (the UI rotates them along their flight path).
  story_raider       Kryth raider: dark chitin arrowhead with glowing red seams and a core eye
  story_mothership   Kryth carrier: a huge crescent with spines and a red underglow
  story_ark          human refugee ark: long modular hull, cargo rings, blue engines
  story_trail        soft engine streak (white, tinted in UI)
  story_nebula       faint blue/violet nebula for the space shots
  story_vignette     radial edge darkening for the cinematic frame

Run:  python Tools/generate_story_ships.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Menu")
SS = 4


def layer(w, h):
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def P(pts, w, h):
    return [(x * w * SS, y * h * SS) for x, y in pts]


def mirror(pts):
    """Right half (x >= 0.5) → full symmetric outline."""
    left = [(1 - x, y) for x, y in reversed(pts)]
    return pts + left


def glow_from(img, radius, strength=1.0):
    a = img.split()[3].filter(ImageFilter.GaussianBlur(radius))
    if strength != 1.0:
        a = a.point(lambda v: min(255, int(v * strength)))
    g = Image.new("RGBA", img.size, img.getpixel((img.width // 2, img.height // 2))[:3] + (0,))
    return a


def tinted(alpha, rgb):
    out = Image.new("RGBA", alpha.size, rgb + (0,))
    out.putalpha(alpha)
    return out


def shade_vertical(img, top, bottom):
    """Multiply a vertical light gradient into a hull layer (lit from above)."""
    w, h = img.size
    grad = np.linspace(top, bottom, h)[:, None].repeat(w, 1)
    arr = np.asarray(img).astype(np.float64)
    arr[..., :3] *= grad[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def finish(img, w, h, name):
    img = img.resize((w, h), Image.LANCZOS)
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


# ---------------------------------------------------------------- Kryth raider
def raider():
    w = h = 256
    hull, d = layer(w, h)
    outline = mirror([(0.5, 0.04), (0.56, 0.22), (0.66, 0.40), (0.90, 0.58), (0.96, 0.78), (0.80, 0.70), (0.66, 0.74), (0.60, 0.92), (0.52, 0.80)])
    d.polygon(P(outline, w, h), fill=(46, 30, 52, 255))
    # chitin plates: lighter ridges along the wings
    plates = [[(0.5, 0.10), (0.555, 0.26), (0.5, 0.62), (0.445, 0.26)],
              mirror([(0.6, 0.42), (0.86, 0.60), (0.88, 0.70), (0.66, 0.62)])[:4],
              [(0.4, 0.42), (0.14, 0.60), (0.12, 0.70), (0.34, 0.62)]]
    for pl in plates:
        d.polygon(P(pl, w, h), fill=(78, 56, 88, 255))
    d.polygon(P([(0.5, 0.14), (0.53, 0.26), (0.5, 0.5), (0.47, 0.26)], w, h), fill=(110, 82, 120, 255))
    hull = shade_vertical(hull, 1.25, 0.55)
    # glowing seams and the core eye
    seams, sd = layer(w, h)
    red = (255, 70, 70, 255)
    lw = int(0.012 * w * SS)
    for line in ([(0.5, 0.62), (0.5, 0.80)], [(0.56, 0.44), (0.84, 0.64)], [(0.44, 0.44), (0.16, 0.64)],
                 [(0.62, 0.72), (0.58, 0.88)], [(0.38, 0.72), (0.42, 0.88)]):
        sd.line(P(line, w, h), fill=red, width=lw)
    cx, cy, r = 0.5 * w * SS, 0.56 * h * SS, 0.05 * w * SS
    sd.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 90, 80, 255))
    sd.ellipse([cx - r * 0.45, cy - r * 0.45, cx + r * 0.45, cy + r * 0.45], fill=(255, 230, 210, 255))
    halo = tinted(seams.split()[3].filter(ImageFilter.GaussianBlur(5 * SS)), (255, 60, 70))
    out = Image.new("RGBA", hull.size, (0, 0, 0, 0))
    out.alpha_composite(halo)
    out.alpha_composite(hull)
    out.alpha_composite(halo)
    out.alpha_composite(seams)
    finish(out, w, h, "story_raider")


# ---------------------------------------------------------------- Kryth carrier
def mothership():
    w, h = 1024, 512
    hull, d = layer(w, h)
    # crescent: outer arc minus inner arc, with spines on the rim
    outer = []
    for i in range(61):
        a = math.pi * (0.04 + 0.92 * i / 60)
        outer.append((0.5 + 0.48 * math.cos(a), 0.86 - 0.70 * math.sin(a)))
    inner = []
    for i in range(61):
        a = math.pi * (0.96 - 0.92 * i / 60)
        inner.append((0.5 + 0.34 * math.cos(a), 0.92 - 0.42 * math.sin(a)))
    d.polygon(P(outer + inner, w, h), fill=(40, 26, 48, 255))
    # spines along the back
    for i in range(13):
        a = math.pi * (0.12 + 0.76 * i / 12)
        bx, by = 0.5 + 0.47 * math.cos(a), 0.86 - 0.69 * math.sin(a)
        tx, ty = 0.5 + 0.56 * math.cos(a), 0.86 - 0.80 * math.sin(a)
        nx, ny = -math.sin(a) * 0.012, -math.cos(a) * 0.012
        d.polygon(P([(bx + nx, by + ny), (tx, ty), (bx - nx, by - ny)], w, h), fill=(58, 40, 66, 255))
    # armour bands
    for k in range(3):
        rr = 0.38 + k * 0.035
        pts = [(0.5 + rr * math.cos(math.pi * (0.1 + 0.8 * i / 40)), 0.9 - (0.48 + k * 0.08) * math.sin(math.pi * (0.1 + 0.8 * i / 40))) for i in range(41)]
        d.line(P(pts, w, h), fill=(84, 62, 96, 255), width=int(0.008 * w * SS))
    hull = shade_vertical(hull, 1.3, 0.5)
    lights, ld = layer(w, h)
    # rows of red ports on the underside and the central maw
    for i in range(28):
        a = math.pi * (0.12 + 0.76 * i / 27)
        x, y = 0.5 + 0.355 * math.cos(a), 0.91 - 0.44 * math.sin(a)
        r = 0.004 * w * SS
        ld.ellipse([x * w * SS - r, y * h * SS - r, x * w * SS + r, y * h * SS + r], fill=(255, 80, 80, 255))
    cx, cy = 0.5 * w * SS, 0.30 * h * SS
    for rr, col in ((0.05, (255, 70, 60, 255)), (0.028, (255, 180, 150, 255))):
        r = rr * w * SS
        ld.ellipse([cx - r, cy - r * 0.6, cx + r, cy + r * 0.6], fill=col)
    halo = tinted(lights.split()[3].filter(ImageFilter.GaussianBlur(6 * SS)), (255, 60, 70))
    under = tinted(hull.split()[3].filter(ImageFilter.GaussianBlur(14 * SS)).point(lambda v: int(v * 0.35)), (200, 30, 60))
    out = Image.new("RGBA", hull.size, (0, 0, 0, 0))
    out.alpha_composite(under)
    out.alpha_composite(hull)
    out.alpha_composite(halo)
    out.alpha_composite(lights)
    finish(out, w, h, "story_mothership")


# ---------------------------------------------------------------- refugee ark
def ark():
    """A laden colony freighter: wedge hull, container modules on both flanks, bridge, three engine bells."""
    w, h = 160, 320
    hull, d = layer(w, h)
    body = mirror([(0.5, 0.02), (0.58, 0.10), (0.64, 0.24), (0.66, 0.78), (0.62, 0.90), (0.56, 0.95)])
    d.polygon(P(body, w, h), fill=(150, 160, 176, 255))
    # flank modules: stacked containers in three colours of wear
    cols = [(118, 112, 104, 255), (96, 108, 120, 255), (128, 118, 96, 255)]
    for k in range(5):
        y0 = 0.30 + k * 0.095
        for side, x0 in ((0, 0.20), (1, 0.66)):
            c = cols[(k + side) % 3]
            d.rectangle(P([(x0, y0), (x0 + 0.14, y0 + 0.082)], w, h), fill=c)
            d.rectangle(P([(x0, y0), (x0 + 0.14, y0 + 0.012)], w, h), fill=tuple(min(255, v + 40) for v in c[:3]) + (255,))
    # struts tying the modules to the spine
    for k in range(5):
        y = 0.34 + k * 0.095
        d.rectangle(P([(0.34, y), (0.66, y + 0.012)], w, h), fill=(110, 118, 132, 255))
    # spine and bridge
    d.rectangle(P([(0.47, 0.12), (0.53, 0.86)], w, h), fill=(176, 186, 200, 255))
    d.polygon(P([(0.44, 0.15), (0.56, 0.15), (0.58, 0.24), (0.42, 0.24)], w, h), fill=(196, 204, 218, 255))
    # engine block and bells
    d.rectangle(P([(0.36, 0.86), (0.64, 0.93)], w, h), fill=(84, 92, 108, 255))
    for x in (0.40, 0.5, 0.60):
        d.polygon(P([(x - 0.045, 0.93), (x + 0.045, 0.93), (x + 0.06, 0.985), (x - 0.06, 0.985)], w, h), fill=(62, 68, 80, 255))
    hull = shade_vertical(hull, 1.18, 0.66)
    # key light from the left: a lit flank and a shadowed flank
    arr = np.asarray(hull).astype(np.float64)
    xs = np.linspace(1.12, 0.78, arr.shape[1])[None, :, None]
    arr[..., :3] *= xs
    hull = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    lights, ld = layer(w, h)
    r = 0.012 * w * SS
    for y in np.linspace(0.27, 0.80, 9):
        for x in (0.485, 0.515):
            ld.ellipse([x * w * SS - r, y * h * SS - r, x * w * SS + r, y * h * SS + r], fill=(255, 215, 150, 255))
    for x in (0.46, 0.5, 0.54):
        ld.rectangle(P([(x - 0.012, 0.19), (x + 0.012, 0.205)], w, h), fill=(180, 230, 255, 255))
    for x in (0.40, 0.5, 0.60):
        ld.ellipse(P([(x - 0.04, 0.95), (x + 0.04, 0.985)], w, h), fill=(140, 220, 255, 255))
    halo = tinted(lights.split()[3].filter(ImageFilter.GaussianBlur(2 * SS)), (150, 210, 255))
    out = Image.new("RGBA", hull.size, (0, 0, 0, 0))
    out.alpha_composite(hull)
    out.alpha_composite(halo)
    out.alpha_composite(lights)
    finish(out, w, h, "story_ark")


# ---------------------------------------------------------------- orbital dock (story only)
DOCK_BAYS = [(0.30, 0.27), (0.30, 0.50), (0.30, 0.73)]   # bay mouths (x, y) – used by StoryIntro


def dock():
    """Vesta's orbital shipyard: a tall spine, three hangar modules with bays facing the arrival lane (left),
    radiator wings to the right, beacons. Also written as three fragments for its destruction."""
    w, h = 300, 520
    hull, d = layer(w, h)
    d.rectangle(P([(0.47, 0.04), (0.53, 0.96)], w, h), fill=(132, 140, 154, 255))           # spine
    for y0 in (0.08, 0.90):
        d.rectangle(P([(0.40, y0), (0.60, y0 + 0.03)], w, h), fill=(150, 158, 172, 255))
    for (mx, my) in DOCK_BAYS:
        d.rounded_rectangle(P([(0.22, my - 0.085), (0.62, my + 0.085)], w, h), radius=0.02 * w * SS, fill=(158, 166, 180, 255))
        d.rectangle(P([(0.22, my - 0.085), (0.62, my - 0.07)], w, h), fill=(190, 198, 212, 255))
        d.rectangle(P([(0.24, my - 0.05), (0.36, my + 0.05)], w, h), fill=(14, 18, 26, 255))   # the dark bay mouth
        for k in range(3):
            d.rectangle(P([(0.40 + k * 0.07, my - 0.03), (0.44 + k * 0.07, my + 0.03)], w, h), fill=(120, 128, 142, 255))
    for k in range(4):                                                                       # radiator wings
        y0 = 0.16 + k * 0.19
        d.polygon(P([(0.56, y0), (0.94, y0 - 0.02), (0.94, y0 + 0.08), (0.56, y0 + 0.06)], w, h), fill=(70, 86, 110, 255))
        for g in range(5):
            x = 0.6 + g * 0.068
            d.line(P([(x, y0 - 0.002 - g * 0.003), (x, y0 + 0.062 + g * 0.003)], w, h), fill=(96, 116, 146, 255), width=SS)
    d.line(P([(0.5, 0.04), (0.5, 0.0)], w, h), fill=(170, 176, 190, 255), width=2 * SS)
    hull = shade_vertical(hull, 1.15, 0.7)
    arr = np.asarray(hull).astype(np.float64)
    arr[..., :3] *= np.linspace(1.15, 0.72, arr.shape[1])[None, :, None]                    # key light from the left
    hull = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    lights, ld = layer(w, h)
    for (mx, my) in DOCK_BAYS:
        ld.rectangle(P([(0.36, my - 0.05), (0.372, my + 0.05)], w, h), fill=(130, 210, 255, 255))   # inner bay rim
        for k in range(4):
            r = 0.008 * w * SS
            x, y = 0.43 + k * 0.05, my + 0.065
            ld.ellipse([x * w * SS - r, y * h * SS - r, x * w * SS + r, y * h * SS + r], fill=(255, 220, 160, 255))
    r = 0.014 * w * SS
    for (x, y, c) in ((0.5, 0.0, (255, 80, 80, 255)), (0.94, 0.14, (255, 80, 80, 255)), (0.94, 0.85, (90, 255, 140, 255))):
        ld.ellipse([x * w * SS - r, y * h * SS - r, x * w * SS + r, y * h * SS + r], fill=c)
    halo = tinted(lights.split()[3].filter(ImageFilter.GaussianBlur(2 * SS)), (150, 210, 255))
    out = Image.new("RGBA", hull.size, (0, 0, 0, 0))
    out.alpha_composite(hull)
    out.alpha_composite(halo)
    out.alpha_composite(lights)
    final = out.resize((w, h), Image.LANCZOS)
    final.save(os.path.join(OUT, "story_dock.png"))
    print("wrote story_dock")
    # three fragments along jagged break lines (top / middle / bottom) for the destruction
    a = np.asarray(final).copy()
    yy = np.arange(h)[:, None]
    xx = np.arange(w)[None, :]
    cut1 = (0.385 * h + 18 * np.sin(xx / 17.0) + 9 * np.sin(xx / 5.3)).astype(int)
    cut2 = (0.615 * h + 16 * np.sin(xx / 13.0 + 1.0) + 8 * np.sin(xx / 4.1)).astype(int)
    for k, mask in enumerate((yy < cut1, (yy >= cut1) & (yy < cut2), yy >= cut2)):
        frag = a.copy()
        frag[..., 3] = np.where(mask, frag[..., 3], 0)
        # scorched, glowing break edges
        edge = np.zeros((h, w), bool)
        for c in ((cut1,) if k == 0 else (cut1, cut2) if k == 1 else (cut2,)):
            edge |= np.abs(yy - c) < 4
        glow = edge & (frag[..., 3] > 0)
        frag[glow, 0] = 255
        frag[glow, 1] = (frag[glow, 1] * 0.5 + 60).astype(np.uint8)
        frag[glow, 2] = 40
        Image.fromarray(frag, "RGBA").save(os.path.join(OUT, "story_dock_part%d.png" % (k + 1)))
    print("wrote story_dock_part1..3")


# ---------------------------------------------------------------- atmosphere
def trail():
    # vertical streak: bright at the top (the engine), fading downwards
    w, h = 64, 512
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(-1, 1, w)[None, :]
    a = np.exp(-(x / (0.25 + 0.55 * y)) ** 2) * (1 - y) ** 1.6
    img = np.zeros((h, w, 4), np.uint8)
    img[..., :3] = 255
    img[..., 3] = np.clip(a * 255, 0, 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, "story_trail.png"))
    print("wrote story_trail")


def value_noise(n, octaves, seed, base=3):
    r = np.random.default_rng(seed)
    acc = np.zeros((n, n))
    amp = total = 0.0
    amp = 1.0
    for o in range(octaves):
        g = base * 2 ** o
        grid = r.random((g + 1, g + 1))
        im = Image.fromarray((grid * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        acc += np.asarray(im, np.float64) / 255 * amp
        total += amp
        amp *= 0.55
    return acc / total


def nebula():
    n = 1024
    a = value_noise(n, 6, 5)
    b = value_noise(n, 6, 17)
    dens = np.clip((a - 0.45) / 0.35, 0, 1) ** 1.6
    mix = np.clip((b - 0.3) / 0.4, 0, 1)[..., None]
    blue = np.array([60, 110, 200])
    violet = np.array([130, 70, 170])
    rgb = blue * (1 - mix) + violet * mix
    # soft falloff towards the edges so the image tiles invisibly into black
    # round, soft falloff: the sheet fades to nothing well before its square edge (no visible borders)
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    r = np.sqrt(x * x + y * y)
    edge = np.clip(1 - (r / 0.92) ** 2, 0, 1) ** 2.2
    alpha = dens * edge * 0.55
    img = np.dstack([rgb, alpha * 255]).astype(np.uint8)
    Image.fromarray(img, "RGBA").filter(ImageFilter.GaussianBlur(3)).save(os.path.join(OUT, "story_nebula.png"))
    print("wrote story_nebula")


def vignette():
    n = 512
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    r = np.sqrt(x * x + y * y) / math.sqrt(2)
    a = np.clip((r - 0.45) / 0.55, 0, 1) ** 1.5
    img = np.zeros((n, n, 4), np.uint8)
    img[..., 3] = (a * 235).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, "story_vignette.png"))
    print("wrote story_vignette")


if __name__ == "__main__":
    raider()
    mothership()
    ark()
    trail()
    nebula()
    vignette()
    dock()
