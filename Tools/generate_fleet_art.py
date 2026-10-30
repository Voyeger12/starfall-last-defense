"""
STARFALL - LAST DEFENSE : hangar fleet art.

Draws the additional player ships (each with its own silhouette) and their weapon projectiles.
Reuses the canvas helpers of generate_art.py.

Usage:  python Tools/generate_fleet_art.py
Output: Assets/_Starfall/Art/Sprites/ship_*.png, bolt_*.png, shell_heavy.png
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_art import Canvas, sym, mirror_pts, out, capsule_bolt, orb  # noqa: E402


def nozzles(c, pts, color, r=0.024):
    for (x, y) in pts:
        c.emissive(c.ellipse(x, y, r, r * 0.55), color, glow_radius=0.012, glow_strength=1.4, core_amt=0.7)


def mirror_segs(segs):
    return segs + [(1 - a, b, 1 - c, d) for (a, b, c, d) in segs]


def ship_valkyrie():
    c = Canvas(256, 256)
    wing = [(0.55, 0.56), (0.84, 0.38), (0.91, 0.40), (0.72, 0.66), (0.56, 0.73)]
    for p in (wing, mirror_pts(wing)):
        c.shaded(c.poly(p), c.vgrad((0.98, 0.55, 0.85), (0.42, 0.08, 0.36), 0.38, 0.73), bevel=0.02)
    can = [(0.54, 0.27), (0.67, 0.29), (0.68, 0.33), (0.54, 0.36)]
    for p in (can, mirror_pts(can)):
        c.shaded(c.poly(p), (0.8, 0.3, 0.7), bevel=0.01)
    hull = sym([(0.5, 0.02), (0.53, 0.14), (0.555, 0.42), (0.565, 0.7), (0.545, 0.9), (0.5, 0.93)])
    c.shaded(c.poly(hull), c.vgrad((0.96, 0.93, 0.98), (0.5, 0.42, 0.6), 0.02, 0.93), bevel=0.03, spec=0.6)
    c.darken(c.lines([(0.5, 0.45, 0.5, 0.86)], 1.2), 0.45)
    stripe = [(0.57, 0.6), (0.82, 0.43), (0.84, 0.45), (0.6, 0.64)]
    for p in (stripe, mirror_pts(stripe)):
        c.emissive(c.poly(p), (1.0, 0.4, 0.9), glow_radius=0.01, core_amt=0.4)
    c.shaded(c.ellipse(0.5, 0.3, 0.026, 0.08), c.vgrad((1.0, 0.6, 0.95), (0.4, 0.05, 0.4), 0.22, 0.38), bevel=0.015, spec=0.9, gloss=30)
    nozzles(c, [(0.5, 0.92)], (1.0, 0.5, 0.95), 0.03)
    c.outer_glow((1.0, 0.3, 0.8), 0.03, 0.35)
    return c


def ship_wraith():
    c = Canvas(256, 256)
    body = sym([(0.5, 0.08), (0.62, 0.37), (0.95, 0.76), (0.88, 0.83), (0.66, 0.78), (0.58, 0.88), (0.5, 0.84)])
    c.shaded(c.poly(body), c.vgrad((0.36, 0.33, 0.5), (0.07, 0.06, 0.13), 0.08, 0.88), bevel=0.035, spec=0.3)
    plate = sym([(0.5, 0.3), (0.56, 0.42), (0.55, 0.7), (0.5, 0.74)])
    c.shaded(c.poly(plate), (0.18, 0.16, 0.28), bevel=0.02)
    edge = mirror_segs([(0.505, 0.1, 0.62, 0.38), (0.62, 0.38, 0.94, 0.76)])
    c.emissive(c.lines(edge, 1.4), (0.7, 0.4, 1.0), glow_radius=0.01, glow_strength=1.0, core_amt=0.35)
    c.emissive(c.poly(sym([(0.5, 0.42), (0.52, 0.44), (0.52, 0.52), (0.5, 0.54)])), (0.8, 0.5, 1.0), glow_radius=0.02)
    nozzles(c, [(0.58, 0.86), (0.42, 0.86)], (0.75, 0.45, 1.0))
    c.outer_glow((0.6, 0.3, 1.0), 0.03, 0.3)
    return c


def ship_bastion():
    c = Canvas(320, 320)
    for cx in (0.79, 0.21):
        c.shaded(c.rect(cx - 0.075, 0.3, cx + 0.075, 0.8), c.vgrad((0.5, 0.48, 0.5), (0.18, 0.17, 0.2), 0.3, 0.8), bevel=0.02)
        for y in (0.4, 0.55, 0.7):
            c.emissive(c.rect(cx - 0.06, y, cx + 0.06, y + 0.018), (1.0, 0.6, 0.2), glow_radius=0.006, core_amt=0.3)
    hull = sym([(0.5, 0.06), (0.61, 0.1), (0.67, 0.3), (0.7, 0.82), (0.62, 0.93), (0.5, 0.95)])
    c.shaded(c.poly(hull), c.vgrad((0.62, 0.6, 0.62), (0.2, 0.19, 0.22), 0.06, 0.95), bevel=0.04, spec=0.4)
    armor = sym([(0.5, 0.12), (0.6, 0.15), (0.63, 0.3), (0.5, 0.34)])
    c.shaded(c.poly(armor), (0.75, 0.5, 0.25), bevel=0.02, spec=0.5)
    c.darken(c.lines([(0.36, 0.45, 0.64, 0.45), (0.36, 0.6, 0.64, 0.6), (0.36, 0.75, 0.64, 0.75)], 1.4), 0.5)
    c.emissive(c.rect(0.47, 0.2, 0.53, 0.26), (1.0, 0.75, 0.3), glow_radius=0.01)
    nozzles(c, [(0.79, 0.81), (0.21, 0.81), (0.56, 0.94), (0.44, 0.94)], (1.0, 0.65, 0.3), 0.026)
    c.outer_glow((1.0, 0.55, 0.2), 0.025, 0.3)
    return c


def ship_kodiak():
    c = Canvas(320, 320)
    c.over(c.lines(mirror_segs([(0.56, 0.3, 0.9, 0.3), (0.56, 0.68, 0.9, 0.68)]), 3.0), (0.3, 0.3, 0.34))
    cols = [(0.15, 0.55, 0.6), (0.85, 0.7, 0.2), (0.7, 0.25, 0.2), (0.3, 0.45, 0.7)]
    k = 0
    for x0 in (0.6, 0.75):
        for y0 in (0.24, 0.47):
            for side in (0, 1):
                xa = x0 if side == 0 else 1 - x0 - 0.13
                col = cols[k % 4]
                k += 1
                c.shaded(c.rect(xa, y0, xa + 0.13, y0 + 0.2), c.vgrad(tuple(v * 1.2 for v in col), tuple(v * 0.45 for v in col), y0, y0 + 0.2), bevel=0.012)
                ribs = [(xa + f, y0 + 0.02, xa + f, y0 + 0.18) for f in (0.03, 0.065, 0.1)]
                c.darken(c.lines(ribs, 1.0), 0.35)
    for cx in (0.92, 0.08):
        c.shaded(c.rect(cx - 0.018, 0.28, cx + 0.018, 0.62), (0.4, 0.38, 0.4), bevel=0.008)
        c.emissive(c.ellipse(cx, 0.28, 0.016, 0.012), (1.0, 0.85, 0.3), glow_radius=0.008)
    spine_pts = sym([(0.5, 0.06), (0.565, 0.1), (0.575, 0.9), (0.5, 0.94)])
    spine = c.poly(spine_pts)
    c.shaded(spine, c.vgrad((0.7, 0.68, 0.6), (0.25, 0.24, 0.22), 0.06, 0.94), bevel=0.03, spec=0.4)
    c.shaded(c.ellipse(0.5, 0.13, 0.04, 0.05), c.vgrad((1.0, 0.9, 0.5), (0.5, 0.35, 0.05), 0.08, 0.18), bevel=0.01, spec=0.8)
    for i in range(5):
        if i % 2 == 0:
            x = 0.43 + i * 0.03
            c.over(c.poly([(x, 0.84), (x + 0.03, 0.84), (x + 0.015, 0.88), (x - 0.015, 0.88)]) * spine, (1.0, 0.8, 0.1))
    nozzles(c, [(0.535, 0.93), (0.465, 0.93)], (1.0, 0.8, 0.35), 0.03)
    c.outer_glow((1.0, 0.8, 0.3), 0.02, 0.25)
    return c


def ship_titan():
    c = Canvas(320, 320)
    spon = [(0.62, 0.4), (0.82, 0.47), (0.84, 0.7), (0.66, 0.76)]
    for p in (spon, mirror_pts(spon)):
        c.shaded(c.poly(p), c.vgrad((0.45, 0.55, 0.72), (0.14, 0.18, 0.28), 0.4, 0.76), bevel=0.02)
    hull = sym([(0.5, 0.02), (0.58, 0.12), (0.62, 0.34), (0.67, 0.56), (0.65, 0.86), (0.58, 0.96), (0.5, 0.97)])
    c.shaded(c.poly(hull), c.vgrad((0.68, 0.76, 0.9), (0.18, 0.22, 0.34), 0.02, 0.97), bevel=0.035, spec=0.5)
    c.darken(c.lines([(0.4, 0.25, 0.6, 0.25), (0.38, 0.45, 0.62, 0.45), (0.37, 0.65, 0.63, 0.65), (0.4, 0.82, 0.6, 0.82)], 1.3), 0.45)
    for y in (0.3, 0.52):
        c.shaded(c.ellipse(0.5, y, 0.065, 0.055), (0.3, 0.36, 0.5), bevel=0.015, spec=0.6)
        for dx in (-0.018, 0.018):
            c.shaded(c.rect(0.5 + dx - 0.008, y - 0.13, 0.5 + dx + 0.008, y - 0.02), (0.55, 0.6, 0.7), bevel=0.004)
    for cx in (0.74, 0.26):
        c.shaded(c.ellipse(cx, 0.58, 0.04, 0.035), (0.3, 0.36, 0.5), bevel=0.01)
        c.shaded(c.rect(cx - 0.006, 0.47, cx + 0.006, 0.56), (0.55, 0.6, 0.7), bevel=0.003)
    c.shaded(c.rect(0.465, 0.66, 0.535, 0.78), (0.4, 0.46, 0.6), bevel=0.01, spec=0.6)
    for i in range(5):
        c.emissive(c.rect(0.47, 0.68 + i * 0.02, 0.53, 0.688 + i * 0.02), (0.4, 0.9, 1.0), glow_radius=0.004, core_amt=0.3)
    stripe = [(0.63, 0.5), (0.8, 0.56), (0.81, 0.58), (0.64, 0.53)]
    for p in (stripe, mirror_pts(stripe)):
        c.emissive(c.poly(p), (0.35, 0.85, 1.0), glow_radius=0.008, core_amt=0.35)
    nozzles(c, [(0.5, 0.96), (0.58, 0.9), (0.42, 0.9)], (0.4, 0.85, 1.0), 0.028)
    c.outer_glow((0.35, 0.7, 1.0), 0.02, 0.3)
    return c


def ship_leviathan():
    c = Canvas(352, 352)
    hull = sym([(0.5, 0.05), (0.66, 0.14), (0.86, 0.3), (0.9, 0.62), (0.78, 0.86), (0.6, 0.95), (0.5, 0.96)])
    hm = c.poly(hull)
    c.shaded(hm, c.vgrad((0.42, 0.18, 0.2), (0.1, 0.04, 0.06), 0.05, 0.96), bevel=0.03, spec=0.4)
    inner = sym([(0.5, 0.12), (0.62, 0.2), (0.75, 0.34), (0.77, 0.6), (0.68, 0.8), (0.5, 0.86)])
    c.shaded(c.poly(inner), c.vgrad((0.3, 0.12, 0.14), (0.12, 0.05, 0.07), 0.12, 0.86), bevel=0.02, spec=0.5)
    trim = mirror_segs([(0.5, 0.05, 0.66, 0.14), (0.66, 0.14, 0.86, 0.3), (0.86, 0.3, 0.9, 0.62)])
    c.emissive(c.lines(trim, 1.6) * hm, (1.0, 0.75, 0.3), glow_radius=0.006, glow_strength=0.9, core_amt=0.3)
    for side in (1, -1):
        for i in range(6):
            x = 0.5 + side * (0.28 + (i % 2) * 0.06)
            y = 0.32 + (i // 2) * 0.1
            c.emissive(c.rect(x - 0.02, y, x + 0.02, y + 0.03), (1.0, 0.45, 0.15), glow_radius=0.008, core_amt=0.4)
    c.emissive(c.ellipse(0.5, 0.5, 0.08, 0.08), (1.0, 0.35, 0.15), glow_radius=0.04, glow_strength=1.5, core_amt=0.4)
    c.emissive(c.ellipse(0.5, 0.5, 0.035, 0.035), (1.0, 0.9, 0.5), glow_radius=0.02, core_amt=0.8)
    for dx in (-0.12, 0.12):
        c.shaded(c.rect(0.5 + dx - 0.015, 0.1, 0.5 + dx + 0.015, 0.3), (0.5, 0.4, 0.3), bevel=0.006)
    nozzles(c, [(0.62, 0.93), (0.54, 0.95), (0.46, 0.95), (0.38, 0.93)], (1.0, 0.55, 0.25), 0.026)
    c.outer_glow((1.0, 0.4, 0.2), 0.02, 0.3)
    return c


if __name__ == "__main__":
    ship_valkyrie().result(out("Sprites", "ship_valkyrie"))
    ship_wraith().result(out("Sprites", "ship_wraith"))
    ship_bastion().result(out("Sprites", "ship_bastion"))
    ship_kodiak().result(out("Sprites", "ship_kodiak"))
    ship_titan().result(out("Sprites", "ship_titan"))
    ship_leviathan().result(out("Sprites", "ship_leviathan"))
    capsule_bolt(20, 64, (1, 0.95, 1), (1.0, 0.35, 0.85), out("Sprites", "bolt_needle"))
    capsule_bolt(24, 96, (1, 1, 1), (0.75, 0.55, 1.0), out("Sprites", "bolt_rail"))
    capsule_bolt(24, 64, (1, 1, 0.9), (1.0, 0.8, 0.25), out("Sprites", "bolt_cannon"))
    orb(56, (1, 1, 1), (0.35, 0.85, 1.0), out("Sprites", "shell_heavy"), core_r=0.36)
    capsule_bolt(30, 72, (1, 0.97, 0.9), (1.0, 0.45, 0.2), out("Sprites", "bolt_broadside"))
    print("done")
