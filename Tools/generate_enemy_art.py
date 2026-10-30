"""
STARFALL – additional hostile sprites for the combat overhaul (same renderer as generate_art.py).

  enemy_warden  support ship that projects shields onto nearby allies
  boss_pod      shield generator pod of the MATRIARCH boss
  enemy_mine    drifting mine laid by the MATRIARCH

Run:  python Tools/generate_enemy_art.py
"""
from generate_art import Canvas, out, sym


def warden():
    c = Canvas(176, 176)
    # wide saucer hull with two forward prongs
    hull = sym([(0.5, 0.18), (0.70, 0.22), (0.90, 0.38), (0.96, 0.52), (0.86, 0.66), (0.66, 0.74), (0.5, 0.76)])
    c.shaded(c.poly(hull), c.vgrad((0.46, 0.34, 0.66), (0.12, 0.08, 0.24), 0.18, 0.76), bevel=0.05, spec=0.4)
    for x in (0.30, 0.70):
        c.shaded(c.rect(x - 0.035, 0.62, x + 0.035, 0.90), c.vgrad((0.34, 0.28, 0.48), (0.10, 0.08, 0.16), 0.62, 0.9), bevel=0.015)
        c.emissive(c.rect(x - 0.02, 0.86, x + 0.02, 0.9), (1.0, 0.35, 0.8), glow_radius=0.015, glow_strength=1.2)
    # shield projector ring on top
    ring = c.ellipse(0.5, 0.46, 0.2, 0.2)
    hole = c.ellipse(0.5, 0.46, 0.14, 0.14)
    c.shaded(ring * (1 - hole), (0.32, 0.26, 0.5), bevel=0.02, spec=0.6)
    c.emissive(c.ellipse(0.5, 0.46, 0.09, 0.09), (1.0, 0.4, 0.85), glow_radius=0.04, glow_strength=1.6, core_amt=0.6)
    c.darken(c.lines([(0.16, 0.50, 0.30, 0.50), (0.70, 0.50, 0.84, 0.50)], 1.2), 0.5)
    c.outer_glow((0.85, 0.3, 0.9), 0.05, 0.3)
    return c


def pod():
    c = Canvas(160, 160)
    hexa = sym([(0.5, 0.08), (0.84, 0.28), (0.84, 0.72), (0.5, 0.92)])
    c.shaded(c.poly(hexa), c.vgrad((0.42, 0.36, 0.62), (0.12, 0.10, 0.22), 0.08, 0.92), bevel=0.06, spec=0.45)
    inner = sym([(0.5, 0.22), (0.72, 0.36), (0.72, 0.64), (0.5, 0.78)])
    c.shaded(c.poly(inner), (0.18, 0.14, 0.28), bevel=0.03)
    c.emissive(c.ellipse(0.5, 0.5, 0.13, 0.13), (1.0, 0.4, 0.85), glow_radius=0.05, glow_strength=1.8, core_amt=0.7)
    c.darken(c.lines([(0.5, 0.08, 0.5, 0.22), (0.5, 0.78, 0.5, 0.92)], 1.4), 0.5)
    c.outer_glow((0.9, 0.3, 0.9), 0.05, 0.35)
    return c


def mine():
    c = Canvas(96, 96)
    c.shaded(c.ellipse(0.5, 0.5, 0.3, 0.3), c.vgrad((0.45, 0.30, 0.50), (0.12, 0.06, 0.16), 0.2, 0.8), bevel=0.06, spec=0.5)
    c.darken(c.lines([(0.5, 0.12, 0.5, 0.88), (0.12, 0.5, 0.88, 0.5), (0.24, 0.24, 0.76, 0.76), (0.24, 0.76, 0.76, 0.24)], 2.4), 0.35)
    c.emissive(c.ellipse(0.5, 0.5, 0.1, 0.1), (1.0, 0.35, 0.6), glow_radius=0.05, glow_strength=1.8, core_amt=0.7)
    return c


if __name__ == "__main__":
    warden().result(out("Sprites", "enemy_warden"))
    pod().result(out("Sprites", "boss_pod"))
    mine().result(out("Sprites", "enemy_mine"))
