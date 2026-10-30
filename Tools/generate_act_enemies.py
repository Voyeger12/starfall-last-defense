"""
STARFALL – hostile ships introduced by the later campaign acts (same renderer as generate_art.py).

  enemy_minelayer  act 2: squat hauler with two mine racks, teal running lights
  enemy_sniper     act 3: long needle hull with a rail barrel and a red targeting eye
  enemy_carrier    act 4: wide drone carrier with an open hangar bay between two nacelles
  enemy_breaker    act 5: armoured ram with a drill prow – dives at the weakest dome section

Run:  python Tools/generate_act_enemies.py
"""
from generate_art import Canvas, out, sym, mirror_pts


def minelayer():
    c = Canvas(160, 160)
    # mine racks on both flanks, each holding two mines
    rack = [(0.66, 0.30), (0.88, 0.34), (0.92, 0.66), (0.70, 0.70)]
    for pts in (rack, mirror_pts(rack)):
        c.shaded(c.poly(pts), c.vgrad((0.22, 0.42, 0.42), (0.06, 0.14, 0.16), 0.3, 0.7), bevel=0.025)
    for x in (0.80, 0.20):
        for y in (0.42, 0.58):
            c.shaded(c.ellipse(x, y, 0.055, 0.055), (0.45, 0.30, 0.50), bevel=0.02, spec=0.5)
            c.emissive(c.ellipse(x, y, 0.02, 0.02), (1.0, 0.35, 0.6), glow_radius=0.02, glow_strength=1.3)
    # squat armoured hull
    hull = sym([(0.5, 0.12), (0.64, 0.16), (0.70, 0.40), (0.66, 0.74), (0.56, 0.88), (0.5, 0.90)])
    c.shaded(c.poly(hull), c.vgrad((0.30, 0.56, 0.54), (0.08, 0.16, 0.18), 0.12, 0.9), bevel=0.05, spec=0.4)
    c.darken(c.lines([(0.38, 0.32, 0.62, 0.32), (0.38, 0.52, 0.62, 0.52), (0.5, 0.16, 0.5, 0.30)], 1.2), 0.5)
    # rear mine chute (bottom = front, the ship drops mines ahead of itself)
    c.shaded(c.rect(0.44, 0.70, 0.56, 0.86), (0.10, 0.18, 0.20), bevel=0.015)
    c.emissive(c.rect(0.46, 0.80, 0.54, 0.85), (0.3, 1.0, 0.8), glow_radius=0.02, glow_strength=1.3)
    c.emissive(c.ellipse(0.5, 0.42, 0.06, 0.05), (0.35, 1.0, 0.85), glow_radius=0.035, glow_strength=1.5, core_amt=0.55)
    c.outer_glow((0.2, 0.9, 0.75), 0.05, 0.3)
    return c


def sniper():
    c = Canvas(144, 176)
    # thin swept wings
    wing = [(0.56, 0.22), (0.92, 0.12), (0.96, 0.20), (0.62, 0.44)]
    for pts in (wing, mirror_pts(wing)):
        c.shaded(c.poly(pts), c.vgrad((0.40, 0.42, 0.52), (0.10, 0.10, 0.16), 0.12, 0.44), bevel=0.02)
        tip = pts[2]
        c.emissive(c.ellipse(tip[0], tip[1], 0.015, 0.012), (1.0, 0.25, 0.25), glow_radius=0.012)
    # long needle hull
    hull = sym([(0.5, 0.04), (0.57, 0.10), (0.60, 0.36), (0.55, 0.62), (0.52, 0.70), (0.5, 0.71)])
    c.shaded(c.poly(hull), c.vgrad((0.46, 0.48, 0.58), (0.12, 0.12, 0.18), 0.04, 0.71), bevel=0.04, spec=0.55)
    # rail barrel pointing down
    c.shaded(c.rect(0.475, 0.60, 0.525, 0.97), c.vgrad((0.30, 0.30, 0.36), (0.10, 0.10, 0.12), 0.6, 0.97), bevel=0.012)
    c.darken(c.lines([(0.5, 0.64, 0.5, 0.95)], 0.8), 0.4)
    c.emissive(c.rect(0.485, 0.94, 0.515, 0.975), (1.0, 0.3, 0.3), glow_radius=0.02, glow_strength=1.5)
    # targeting eye
    c.emissive(c.ellipse(0.5, 0.30, 0.045, 0.05), (1.0, 0.2, 0.25), glow_radius=0.04, glow_strength=1.8, core_amt=0.6)
    c.outer_glow((1.0, 0.25, 0.3), 0.04, 0.28)
    return c


def carrier():
    c = Canvas(224, 192)
    # engine nacelles
    for cx in (0.84, 0.16):
        c.shaded(c.rect(cx - 0.07, 0.18, cx + 0.07, 0.70), c.vgrad((0.40, 0.34, 0.66), (0.12, 0.10, 0.26), 0.18, 0.7), bevel=0.03, spec=0.4)
        c.emissive(c.rect(cx - 0.04, 0.16, cx + 0.04, 0.20), (0.6, 0.45, 1.0), glow_radius=0.02)
        c.emissive(c.rect(cx - 0.03, 0.66, cx + 0.03, 0.70), (0.8, 0.4, 1.0), glow_radius=0.02, glow_strength=1.3)
    # wide deck
    deck = sym([(0.5, 0.14), (0.74, 0.18), (0.80, 0.36), (0.78, 0.66), (0.66, 0.80), (0.5, 0.82)])
    c.shaded(c.poly(deck), c.vgrad((0.46, 0.40, 0.74), (0.12, 0.10, 0.26), 0.14, 0.82), bevel=0.05, spec=0.35)
    # open hangar bay (bottom) with drones waiting inside
    bay = sym([(0.5, 0.48), (0.64, 0.50), (0.64, 0.80), (0.5, 0.80)])
    c.shaded(c.poly(bay), (0.06, 0.04, 0.10), bevel=0.02)
    c.emissive(c.rect(0.38, 0.74, 0.62, 0.79), (0.85, 0.4, 1.0), glow_radius=0.03, glow_strength=1.2)
    for x in (0.43, 0.57):
        c.shaded(c.ellipse(x, 0.62, 0.035, 0.035), (0.45, 0.25, 0.55), bevel=0.012, spec=0.5)
        c.emissive(c.ellipse(x, 0.62, 0.012, 0.012), (1.0, 0.45, 0.95), glow_radius=0.012)
    c.darken(c.lines([(0.30, 0.30, 0.70, 0.30), (0.5, 0.18, 0.5, 0.44)], 1.3), 0.5)
    c.emissive(c.ellipse(0.5, 0.33, 0.05, 0.045), (0.75, 0.45, 1.0), glow_radius=0.03, glow_strength=1.4, core_amt=0.5)
    c.outer_glow((0.6, 0.35, 1.0), 0.05, 0.3)
    return c


def breaker():
    c = Canvas(144, 144)
    # armour plates sweeping back
    plate = [(0.56, 0.12), (0.86, 0.22), (0.80, 0.52), (0.60, 0.62)]
    for pts in (plate, mirror_pts(plate)):
        c.shaded(c.poly(pts), c.vgrad((0.70, 0.46, 0.20), (0.24, 0.12, 0.04), 0.12, 0.62), bevel=0.03, spec=0.45)
    # wedge body with a drill prow pointing down
    body = sym([(0.5, 0.10), (0.62, 0.18), (0.66, 0.48), (0.58, 0.70), (0.5, 0.97)])
    c.shaded(c.poly(body), c.vgrad((0.62, 0.56, 0.52), (0.16, 0.12, 0.10), 0.1, 0.97), bevel=0.045, spec=0.6)
    for i in range(4):
        y = 0.66 + i * 0.07
        w = 0.07 - i * 0.015
        c.darken(c.lines([(0.5 - w, y, 0.5 + w, y + 0.03)], 1.4), 0.55)
    c.emissive(c.poly(sym([(0.5, 0.86), (0.52, 0.90), (0.5, 0.97)])), (1.0, 0.75, 0.25), glow_radius=0.03, glow_strength=1.6)
    c.emissive(c.ellipse(0.5, 0.36, 0.055, 0.06), (1.0, 0.6, 0.15), glow_radius=0.04, glow_strength=1.7, core_amt=0.6)
    c.outer_glow((1.0, 0.55, 0.15), 0.05, 0.35)
    return c


if __name__ == "__main__":
    minelayer().result(out("Sprites", "enemy_minelayer"))
    sniper().result(out("Sprites", "enemy_sniper"))
    carrier().result(out("Sprites", "enemy_carrier"))
    breaker().result(out("Sprites", "enemy_breaker"))
