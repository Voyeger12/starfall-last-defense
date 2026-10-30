"""
STARFALL – the final boss: the Kryth mothership (same renderer as generate_art.py, 1024 x 576 like every boss).

  boss_mothership_p1   intact: a wide crescent fortress, four generator sockets on the flanks, three hangar bays
                       below, the reactor sealed under an armoured dome
  boss_mothership_p2   breached: armour torn off the dome, the reactor glowing in the open, fires along the hull
  boss_gate            stage 2 target: an armoured hangar gate with shutters and a glowing launch slit

Feature positions match Boss.Mothership.cs (generator sockets, hangar gates, core).

Run:  python Tools/generate_mothership_boss.py
"""
import math

from generate_art import Canvas, out, sym, mirror_pts


def mothership(phase):
    c = Canvas(1024, 576)
    broken = phase >= 2
    # rear spines (behind the hull)
    for x, h in [(0.18, 0.20), (0.32, 0.28), (0.68, 0.28), (0.82, 0.20)]:
        c.shaded(c.poly([(x - 0.012, 0.30), (x, 0.30 - h), (x + 0.012, 0.30)]), (0.22, 0.16, 0.30), bevel=0.004)
        c.emissive(c.ellipse(x, 0.30 - h + 0.01, 0.006, 0.01), (1.0, 0.3, 0.75), glow_radius=0.008, glow_strength=1.4)
    # main crescent hull
    hull = sym([(0.5, 0.12), (0.62, 0.15), (0.76, 0.22), (0.90, 0.32), (0.99, 0.46), (0.97, 0.58), (0.88, 0.62),
                (0.76, 0.70), (0.64, 0.78), (0.56, 0.86), (0.5, 0.88)])
    c.shaded(c.poly(hull), c.vgrad((0.34, 0.24, 0.46), (0.06, 0.03, 0.10), 0.12, 0.88), bevel=0.02, spec=0.35)
    # armour bands
    for k, y in enumerate((0.30, 0.42, 0.54)):
        band = sym([(0.5, y), (0.70, y + 0.02), (0.88, y + 0.06 + k * 0.01), (0.86, y + 0.09 + k * 0.01), (0.68, y + 0.06), (0.5, y + 0.045)])
        c.shaded(c.poly(band), c.vgrad((0.44, 0.34, 0.58), (0.14, 0.09, 0.20), y, y + 0.09), bevel=0.008, spec=0.45)
    c.darken(c.lines([(0.5, 0.14, 0.5, 0.86), (0.28, 0.26, 0.20, 0.58), (0.72, 0.26, 0.80, 0.58),
                      (0.12, 0.48, 0.40, 0.62), (0.88, 0.48, 0.60, 0.62)], 1.6), 0.5)
    # generator sockets on the flanks (the pods themselves are separate sprites)
    for u, v in [(0.12, 0.62), (0.30, 0.70), (0.70, 0.70), (0.88, 0.62)]:
        c.shaded(c.ellipse(u, v, 0.045, 0.07), (0.10, 0.06, 0.14), bevel=0.01)
        c.emissive(c.ellipse(u, v, 0.016, 0.026), (1.0, 0.35, 0.85) if not broken else (0.5, 0.2, 0.4), glow_radius=0.01, glow_strength=1.1)
    # hangar bays
    for u in (0.36, 0.5, 0.64):
        bay = c.rect(u - 0.045, 0.74, u + 0.045, 0.84)
        c.shaded(bay, (0.05, 0.03, 0.08), bevel=0.006)
        c.emissive(c.rect(u - 0.04, 0.825, u + 0.04, 0.835), (1.0, 0.4, 0.85) if not broken else (1.0, 0.45, 0.15), glow_radius=0.012, glow_strength=1.3)
        for k in range(3):
            c.darken(c.lines([(u - 0.045, 0.76 + k * 0.025, u + 0.045, 0.76 + k * 0.025)], 1.0), 0.6)
    # running lights along the rim
    for k in range(18):
        t = k / 17
        x = 0.06 + t * 0.88
        y = 0.47 + 0.11 * (abs(t - 0.5) * 2) ** 2 - 0.08
        c.emissive(c.ellipse(x, y + 0.06, 0.004, 0.006), (1.0, 0.4, 0.8), glow_radius=0.005, glow_strength=1.0)
    # reactor dome
    if not broken:
        dome = c.ellipse(0.5, 0.42, 0.12, 0.13)
        c.shaded(dome, c.vgrad((0.52, 0.40, 0.66), (0.16, 0.10, 0.24), 0.29, 0.55), bevel=0.02, spec=0.6)
        for a in range(6):
            ang = a / 6 * math.tau
            c.darken(c.lines([(0.5, 0.42, 0.5 + math.cos(ang) * 0.12, 0.42 + math.sin(ang) * 0.13)], 1.2), 0.45)
        c.emissive(c.ellipse(0.5, 0.42, 0.03, 0.032), (1.0, 0.35, 0.9), glow_radius=0.03, glow_strength=1.4, core_amt=0.4)
    else:
        # torn armour ring and the open reactor
        ring = c.ellipse(0.5, 0.42, 0.13, 0.14)
        hole = c.ellipse(0.5, 0.42, 0.095, 0.105)
        c.shaded(ring * (1 - hole), (0.30, 0.20, 0.36), bevel=0.012, spec=0.4)
        # tight glows: a wide one bleeds over the whole canvas and shows as a box in game
        c.emissive(c.ellipse(0.5, 0.42, 0.09, 0.1), (1.0, 0.45, 0.25), glow_radius=0.022, glow_strength=1.2, core_amt=0.7)
        c.emissive(c.ellipse(0.5, 0.42, 0.045, 0.05), (1.0, 0.85, 0.6), glow_radius=0.012, glow_strength=1.1, core_amt=0.9)
        # scorch marks and fires
        for u, v, r in [(0.22, 0.46, 0.05), (0.78, 0.40, 0.06), (0.40, 0.62, 0.04), (0.62, 0.58, 0.045), (0.12, 0.52, 0.03), (0.90, 0.52, 0.035)]:
            c.darken(c.ellipse(u, v, r, r * 0.7), 0.55)
            c.emissive(c.ellipse(u, v, r * 0.3, r * 0.22), (1.0, 0.5, 0.15), glow_radius=0.008, glow_strength=1.1)
    c.outer_glow((0.8, 0.3, 0.9) if not broken else (1.0, 0.45, 0.3), 0.04, 0.25)
    return c


def clean_edges(path):
    """The outer glow reaches the canvas border at a very low alpha; cut that floor and fade to zero towards the
    edges, otherwise the sprite shows as a faint box against the dark sky."""
    import numpy as np
    from PIL import Image
    im = np.asarray(Image.open(path).convert("RGBA")).astype(np.float64)
    h, w = im.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    edge = np.minimum(np.minimum(xx, w - 1 - xx) / (w * 0.06), np.minimum(yy, h - 1 - yy) / (h * 0.08))
    fade = np.clip(edge, 0, 1)
    a = np.clip((im[..., 3] - 12) / (255 - 12), 0, 1) * 255 * fade
    im[..., 3] = a
    Image.fromarray(im.astype(np.uint8), "RGBA").save(path)


def gate():
    c = Canvas(160, 128)
    frame = sym([(0.5, 0.10), (0.86, 0.14), (0.94, 0.50), (0.86, 0.88), (0.5, 0.92)])
    c.shaded(c.poly(frame), c.vgrad((0.40, 0.30, 0.52), (0.10, 0.06, 0.16), 0.1, 0.92), bevel=0.05, spec=0.45)
    c.shaded(c.rect(0.22, 0.24, 0.78, 0.78), (0.08, 0.05, 0.12), bevel=0.02)
    for k in range(4):
        y = 0.28 + k * 0.12
        c.shaded(c.rect(0.24, y, 0.76, y + 0.08), (0.30, 0.24, 0.38), bevel=0.012, spec=0.4)
    c.emissive(c.rect(0.26, 0.74, 0.74, 0.78), (1.0, 0.4, 0.85), glow_radius=0.04, glow_strength=1.6)
    for x in (0.12, 0.88):
        c.emissive(c.ellipse(x, 0.5, 0.03, 0.05), (1.0, 0.35, 0.8), glow_radius=0.02, glow_strength=1.3)
    c.outer_glow((1.0, 0.4, 0.85), 0.05, 0.35)
    return c


if __name__ == "__main__":
    import sys
    if "--clean" in sys.argv:
        for n in ("boss_mothership_p1", "boss_mothership_p2"):
            clean_edges(out("Sprites", n))
    elif "--p2" in sys.argv:
        mothership(2).result(out("Sprites", "boss_mothership_p2"))
        clean_edges(out("Sprites", "boss_mothership_p2"))
    elif "--gate" in sys.argv:
        gate().result(out("Sprites", "boss_gate"))
    else:
        mothership(1).result(out("Sprites", "boss_mothership_p1"))
        mothership(2).result(out("Sprites", "boss_mothership_p2"))
        for n in ("boss_mothership_p1", "boss_mothership_p2"):
            clean_edges(out("Sprites", n))
        gate().result(out("Sprites", "boss_gate"))
