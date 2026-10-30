"""
STARFALL – boot intro art.

  intro_studio_mark   studio emblem: a falling star streaking over the AEGIS dome arc (white, tinted in UI)
  intro_warning       photosensitivity warning glyph (white)
  intro_sweep         soft horizontal light band for the logo sweep

Run:  python Tools/generate_intro_art.py      (writes to Assets/_Starfall/Art/Menu)
"""
import math
import os

from PIL import Image, ImageChops, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Menu")
SS = 4


def canvas(n):
    return Image.new("L", (n * SS, n * SS), 0)


def finish(mask, n, name):
    mask = mask.resize((n, n), Image.LANCZOS)
    img = Image.new("RGBA", (n, n), (255, 255, 255, 0))
    img.putalpha(mask)
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


def star(d, cx, cy, r, inner, rot=0.0):
    pts = []
    for k in range(8):
        a = rot + k * math.pi / 4
        rr = r if k % 2 == 0 else inner
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    d.polygon(pts, fill=255)


def studio_mark():
    n = 512
    N = n * SS
    m = canvas(n)
    d = ImageDraw.Draw(m)
    # the dome: a thick arc, broken where the star crosses it
    cx, cy, r = 0.5 * N, 0.74 * N, 0.36 * N
    w = int(0.05 * N)
    d.arc([cx - r, cy - r, cx + r, cy + r], 192, 258, fill=255, width=w)
    d.arc([cx - r, cy - r, cx + r, cy + r], 282, 348, fill=255, width=w)
    # inner dome echo
    r2 = r * 0.78
    d.arc([cx - r2, cy - r2, cx + r2, cy + r2], 208, 332, fill=150, width=int(w * 0.38))
    # skyline under the dome: slim towers around a central spire
    base = cy + 0.02 * N
    towers = [(0.31, 0.04, 0.020), (0.355, 0.07, 0.016), (0.40, 0.05, 0.022), (0.445, 0.10, 0.016),
              (0.555, 0.09, 0.016), (0.60, 0.055, 0.022), (0.645, 0.075, 0.016), (0.69, 0.035, 0.020)]
    for x, h, hw in towers:
        d.rectangle([x * N - hw * N, base - h * N, x * N + hw * N, base], fill=255)
    d.polygon([(0.5 * N, base - 0.20 * N), (0.522 * N, base - 0.06 * N), (0.522 * N, base), (0.478 * N, base), (0.478 * N, base - 0.06 * N)], fill=255)
    d.rectangle([0.24 * N, base, 0.76 * N, base + 0.016 * N], fill=255)
    # the falling star streaks in from the upper left and drops through the gap in the dome
    hx, hy = 0.5 * N, cy - r - 0.01 * N
    tx, ty = 0.06 * N, 0.02 * N
    ang = math.atan2(hy - ty, hx - tx)
    nx, ny = -math.sin(ang), math.cos(ang)
    trail = Image.new("L", (N, N), 0)
    td = ImageDraw.Draw(trail)
    steps = 48
    for i in range(steps):
        k0, k1 = i / steps, (i + 1) / steps
        w0, w1 = 0.003 + 0.034 * k0 ** 1.6, 0.003 + 0.034 * k1 ** 1.6
        p0 = (tx + (hx - tx) * k0, ty + (hy - ty) * k0)
        p1 = (tx + (hx - tx) * k1, ty + (hy - ty) * k1)
        alpha = int(255 * (0.08 + 0.8 * k1 ** 1.3))
        td.polygon([(p0[0] + nx * w0 * N, p0[1] + ny * w0 * N), (p1[0] + nx * w1 * N, p1[1] + ny * w1 * N),
                    (p1[0] - nx * w1 * N, p1[1] - ny * w1 * N), (p0[0] - nx * w0 * N, p0[1] - ny * w0 * N)], fill=alpha)
    m = lighter(m, trail)
    d = ImageDraw.Draw(m)
    # four-point star head with a solid core
    star(d, hx, hy, 0.10 * N, 0.022 * N, rot=-math.pi / 2)
    star(d, hx, hy, 0.05 * N, 0.018 * N, rot=-math.pi / 4)
    d.ellipse([hx - 0.03 * N, hy - 0.03 * N, hx + 0.03 * N, hy + 0.03 * N], fill=255)
    for (sx, sy, sr) in ((0.66, 0.24, 0.02), (0.36, 0.20, 0.013)):
        star(d, sx * N, sy * N, sr * N, sr * N * 0.28, rot=-math.pi / 2)
    finish(m, n, "intro_studio_mark")


def lighter(a, b):
    from PIL import ImageChops
    return ImageChops.lighter(a, b)


def warning():
    n = 256
    N = n * SS
    m = canvas(n)
    d = ImageDraw.Draw(m)
    w = int(0.06 * N)
    pts = [(0.5 * N, 0.08 * N), (0.94 * N, 0.88 * N), (0.06 * N, 0.88 * N)]
    d.polygon(pts, outline=255, width=w)
    d.line(pts + [pts[0]], fill=255, width=w, joint="curve")
    # lightning bolt inside: flashing light
    bolt = [(0.54, 0.30), (0.40, 0.58), (0.50, 0.58), (0.44, 0.78), (0.62, 0.48), (0.52, 0.48), (0.58, 0.30)]
    d.polygon([(x * N, y * N) for x, y in bolt], fill=255)
    finish(m, n, "intro_warning")


def sweep():
    w, h = 512, 64
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    px = img.load()
    for x in range(w):
        k = x / (w - 1)
        a = math.exp(-((k - 0.5) / 0.16) ** 2)
        for y in range(h):
            px[x, y] = (255, 255, 255, int(255 * a))
    img.save(os.path.join(OUT, "intro_sweep.png"))
    print("wrote intro_sweep")


if __name__ == "__main__":
    studio_mark()
    warning()
    sweep()
