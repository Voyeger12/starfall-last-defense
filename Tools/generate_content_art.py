"""
STARFALL – content update art.

Bosses (1024 x 576, core at (0.5, 0.44), muzzle at the bottom centre):
  boss_siegebreaker_t1/t2_p1/p2   heavy bomber with bomb bays and a drill under the nose
  boss_hive_t1/t2_p1/p2           organic queen with four brood-sac sockets
Boss parts:  boss_bomb (siege bomb), boss_sac (brood sac)
Colony structures (Art/Background, PPU like the city):
  col_flak, col_pylon, col_bastion, col_coil, col_silo, col_dronebay, col_drone, col_launcher, col_trade, col_emitter

Run:  python Tools/generate_content_art.py
"""
import numpy as np

from generate_art import Canvas, out, sym, mirror_pts
from generate_variants import cracks, RED, HOT


# =========================================================================== bosses
def siegebreaker(tier, phase):
    c = Canvas(1024, 576)
    light = (1.0, 0.55, 0.2) if tier == 1 else (1.0, 0.85, 0.35)
    hullc = ((0.40, 0.30, 0.30), (0.09, 0.06, 0.07)) if tier == 1 else ((0.36, 0.34, 0.26), (0.08, 0.07, 0.05))
    # long flying-wing bomber
    wing = sym([(0.5, 0.16), (0.7, 0.2), (0.995, 0.46), (0.97, 0.56), (0.74, 0.6), (0.6, 0.72), (0.5, 0.74)])
    wm = c.poly(wing)
    c.shaded(wm, c.vgrad(hullc[0], hullc[1], 0.16, 0.74), bevel=0.016, spec=0.4)
    if tier == 2:
        for p in ([(0.78, 0.36), (0.98, 0.3), (0.97, 0.38), (0.82, 0.44)],):
            for q in (p, mirror_pts(p)):
                c.shaded(c.poly(q), (0.5, 0.42, 0.3), bevel=0.006, spec=0.6)
    # armoured spine plates
    for k in range(4):
        y = 0.22 + k * 0.1
        c.shaded(c.poly(sym([(0.5, y), (0.6, y + 0.02), (0.58, y + 0.08), (0.5, y + 0.09)])), c.vgrad((0.5, 0.42, 0.4), (0.18, 0.12, 0.12), y, y + 0.09), bevel=0.006, spec=0.6)
    # bomb bays under the wings
    for cx in (0.3, 0.38, 0.62, 0.7):
        c.shaded(c.rect(cx - 0.025, 0.56, cx + 0.025, 0.66), (0.12, 0.08, 0.08), bevel=0.004)
        c.emissive(c.rect(cx - 0.016, 0.62, cx + 0.016, 0.64), light, glow_radius=0.006, glow_strength=1.2)
    # drill under the nose
    c.shaded(c.poly(sym([(0.5, 0.7), (0.54, 0.74), (0.52, 0.94), (0.5, 0.99)])), c.vgrad((0.6, 0.55, 0.5), (0.2, 0.15, 0.12), 0.7, 0.99), bevel=0.006, spec=0.8)
    c.darken(c.lines([(0.47, 0.78, 0.53, 0.8), (0.475, 0.84, 0.525, 0.86), (0.48, 0.9, 0.52, 0.92)], 1.6), 0.5)
    # engine row at the trailing edge
    for cx in (0.2, 0.8):
        c.emissive(c.ellipse(cx, 0.5, 0.03, 0.02), light, glow_radius=0.012)
    c.darken(c.lines([(0.08, 0.48, 0.92, 0.48), (0.3, 0.3, 0.7, 0.3)], 1.4), 0.45)
    if phase == 1:
        c.shaded(c.ellipse(0.5, 0.44, 0.07, 0.1), c.vgrad((0.5, 0.36, 0.34), (0.12, 0.06, 0.06), 0.34, 0.54), bevel=0.02, spec=0.6)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.045), light, glow_radius=0.02, glow_strength=1.5)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.08, 0.12), RED, glow_radius=0.03, glow_strength=1.6, core_amt=0.45)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.05), HOT, glow_radius=0.02, glow_strength=1.4, core_amt=0.8)
        cracks(c, wm, 41 + tier)
    c.outer_glow(light, 0.02, 0.3)
    return c


def hive(tier, phase):
    c = Canvas(1024, 576)
    light = (0.75, 1.0, 0.45) if tier == 1 else (1.0, 0.45, 0.75)
    flesh = ((0.42, 0.24, 0.42), (0.1, 0.04, 0.12)) if tier == 1 else ((0.46, 0.2, 0.3), (0.12, 0.03, 0.06))
    # carapace segments
    for k, (rx, ry, y) in enumerate(((0.38, 0.3, 0.42), (0.3, 0.22, 0.38), (0.2, 0.15, 0.36))):
        m = c.ellipse(0.5, y, rx, ry)
        c.shaded(m, c.vgrad(tuple(min(1, v * (1 + 0.15 * k)) for v in flesh[0]), flesh[1], y - ry, y + ry), bevel=0.02, spec=0.5 + 0.1 * k)
    body = c.ellipse(0.5, 0.42, 0.38, 0.3)
    # legs / mandibles
    for side in (-1, 1):
        for k in range(3):
            x0 = 0.5 + side * (0.2 + k * 0.06)
            c.shaded(c.lines([(x0, 0.55, x0 + side * 0.12, 0.8 + k * 0.04)], 5.0), (0.24, 0.12, 0.24), bevel=0.006, spec=0.4)
    c.shaded(c.poly(sym([(0.5, 0.64), (0.56, 0.7), (0.53, 0.92), (0.5, 0.96)])), c.vgrad((0.5, 0.3, 0.5), (0.15, 0.05, 0.15), 0.64, 0.96), bevel=0.008, spec=0.6)
    # sac sockets
    for sx, sy in ((0.22, 0.56), (0.36, 0.7), (0.64, 0.7), (0.78, 0.56)):
        c.shaded(c.ellipse(sx, sy, 0.045, 0.055), (0.18, 0.08, 0.18), bevel=0.008)
        c.emissive(c.ellipse(sx, sy, 0.018, 0.022), light, glow_radius=0.01, glow_strength=1.0)
    # veins
    rng = np.random.default_rng(5 + tier)
    veins = []
    for _ in range(12):
        x, y = rng.uniform(0.25, 0.75), rng.uniform(0.2, 0.6)
        for _ in range(4):
            nx, ny = x + rng.uniform(-0.04, 0.04), y + rng.uniform(-0.04, 0.04)
            veins.append((x, y, nx, ny))
            x, y = nx, ny
    c.emissive(c.lines(veins, 1.2) * body, light, glow_radius=0.005, glow_strength=0.9, core_amt=0.3)
    if phase == 1:
        c.emissive(c.ellipse(0.5, 0.44, 0.06, 0.08), light, glow_radius=0.035, glow_strength=1.5, core_amt=0.6)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.08, 0.11), RED, glow_radius=0.03, glow_strength=1.6, core_amt=0.45)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.045), HOT, glow_radius=0.02, glow_strength=1.4, core_amt=0.8)
        cracks(c, body, 51 + tier, (0.9, 1.0, 0.4))
    c.outer_glow(light, 0.02, 0.3)
    return c


def bomb():
    c = Canvas(112, 112)
    c.shaded(c.poly(sym([(0.5, 0.1), (0.64, 0.24), (0.64, 0.72), (0.5, 0.92)])), c.vgrad((0.5, 0.42, 0.36), (0.14, 0.1, 0.08), 0.1, 0.92), bevel=0.05, spec=0.6)
    for p in ([(0.6, 0.12), (0.78, 0.04), (0.7, 0.26)], mirror_pts([(0.6, 0.12), (0.78, 0.04), (0.7, 0.26)])):
        c.shaded(c.poly(p), (0.3, 0.24, 0.22), bevel=0.02)
    c.emissive(c.rect(0.4, 0.5, 0.6, 0.56), (1.0, 0.55, 0.2), glow_radius=0.03, glow_strength=1.5)
    c.emissive(c.ellipse(0.5, 0.9, 0.06, 0.04), (1.0, 0.4, 0.2), glow_radius=0.04, glow_strength=1.6)
    return c


def sac():
    c = Canvas(128, 128)
    c.shaded(c.ellipse(0.5, 0.52, 0.34, 0.38), c.vgrad((0.6, 0.35, 0.55), (0.16, 0.05, 0.16), 0.14, 0.9), bevel=0.06, spec=0.6)
    for k in range(3):
        c.emissive(c.ellipse(0.4 + k * 0.1, 0.5 + (k % 2) * 0.1, 0.05, 0.05), (0.75, 1.0, 0.45), glow_radius=0.04, glow_strength=1.3)
    c.darken(c.lines([(0.3, 0.3, 0.5, 0.6), (0.7, 0.32, 0.55, 0.62)], 1.4), 0.4)
    c.outer_glow((0.7, 1.0, 0.4), 0.05, 0.3)
    return c


# =========================================================================== colony structures
STEEL = (0.38, 0.44, 0.5)
DARK = (0.14, 0.17, 0.22)
TEAL = (0.28, 0.79, 0.85)
WARM = (0.98, 0.8, 0.52)


def flak():
    c = Canvas(96, 96)
    c.shaded(c.rect(0.3, 0.6, 0.7, 0.98), c.vgrad(STEEL, DARK, 0.6, 0.98), bevel=0.03)
    c.shaded(c.ellipse(0.5, 0.58, 0.22, 0.16), c.vgrad((0.5, 0.56, 0.62), DARK, 0.42, 0.74), bevel=0.04, spec=0.6)
    for x in (0.44, 0.56):
        c.shaded(c.rect(x - 0.03, 0.12, x + 0.03, 0.55), (0.3, 0.34, 0.4), bevel=0.01, spec=0.6)
    c.emissive(c.rect(0.38, 0.8, 0.62, 0.84), (0.4, 1.0, 0.6), glow_radius=0.02, glow_strength=1.0)
    return c


def pylon():
    c = Canvas(64, 128)
    c.shaded(c.rect(0.38, 0.3, 0.62, 1.0), c.vgrad(STEEL, DARK, 0.3, 1.0), bevel=0.04)
    for k in range(3):
        y = 0.12 + k * 0.1
        c.shaded(c.ellipse(0.5, y, 0.3, 0.04), (0.42, 0.5, 0.56), bevel=0.02, spec=0.7)
    c.emissive(c.ellipse(0.5, 0.08, 0.12, 0.06), TEAL, glow_radius=0.06, glow_strength=1.4)
    return c


def bastion():
    c = Canvas(192, 64)
    c.shaded(c.poly([(0.0, 1.0), (0.0, 0.35), (0.1, 0.2), (0.9, 0.2), (1.0, 0.35), (1.0, 1.0)]), c.vgrad((0.45, 0.5, 0.56), DARK, 0.2, 1.0), bevel=0.04, spec=0.5)
    for k in range(7):
        x = 0.1 + k * 0.13
        c.darken(c.rect(x, 0.45, x + 0.06, 0.8), 0.5)
    c.emissive(c.rect(0.05, 0.24, 0.95, 0.28), TEAL, glow_radius=0.02, glow_strength=0.9)
    return c


def coil():
    c = Canvas(80, 128)
    c.shaded(c.rect(0.4, 0.4, 0.6, 1.0), c.vgrad(STEEL, DARK, 0.4, 1.0), bevel=0.03)
    for k in range(5):
        y = 0.12 + k * 0.08
        c.shaded(c.ellipse(0.5, y, 0.32 - k * 0.03, 0.035), (0.6, 0.45, 0.25), bevel=0.02, spec=0.8)
    c.emissive(c.ellipse(0.5, 0.06, 0.1, 0.05), (0.6, 1.0, 1.0), glow_radius=0.08, glow_strength=1.6)
    return c


def silo():
    c = Canvas(96, 96)
    c.shaded(c.rect(0.15, 0.4, 0.85, 1.0), c.vgrad(STEEL, DARK, 0.4, 1.0), bevel=0.04, spec=0.5)
    c.shaded(c.poly([(0.15, 0.4), (0.35, 0.2), (0.4, 0.4)]), (0.45, 0.5, 0.55), bevel=0.02)
    c.shaded(c.poly([(0.85, 0.4), (0.65, 0.2), (0.6, 0.4)]), (0.45, 0.5, 0.55), bevel=0.02)
    for x in (0.38, 0.5, 0.62):
        c.shaded(c.poly(sym([(0.5, 0.34), (0.53, 0.38), (0.53, 0.6), (0.5, 0.6)])) if x == 0.5 else c.rect(x - 0.03, 0.38, x + 0.03, 0.6), (0.7, 0.4, 0.3), bevel=0.01)
    c.emissive(c.rect(0.25, 0.7, 0.75, 0.74), (1.0, 0.45, 0.35), glow_radius=0.02, glow_strength=1.0)
    return c


def dronebay():
    c = Canvas(160, 80)
    c.shaded(c.poly([(0.05, 1.0), (0.05, 0.4), (0.2, 0.15), (0.8, 0.15), (0.95, 0.4), (0.95, 1.0)]), c.vgrad((0.42, 0.48, 0.54), DARK, 0.15, 1.0), bevel=0.04, spec=0.5)
    c.darken(c.rect(0.3, 0.5, 0.7, 1.0), 0.7)
    c.emissive(c.rect(0.32, 0.5, 0.68, 0.55), TEAL, glow_radius=0.03, glow_strength=1.2)
    for x in (0.15, 0.85):
        c.emissive(c.ellipse(x, 0.35, 0.03, 0.06), WARM, glow_radius=0.02)
    return c


def drone():
    c = Canvas(48, 48)
    c.shaded(c.ellipse(0.5, 0.5, 0.2, 0.14), (0.5, 0.56, 0.62), bevel=0.06, spec=0.7)
    for x in (0.18, 0.82):
        c.shaded(c.ellipse(x, 0.4, 0.16, 0.05), (0.3, 0.34, 0.4), bevel=0.02)
    c.emissive(c.ellipse(0.5, 0.56, 0.07, 0.05), (0.4, 1.0, 0.6), glow_radius=0.08, glow_strength=1.4)
    return c


def launcher():
    c = Canvas(96, 128)
    c.shaded(c.rect(0.2, 0.75, 0.8, 1.0), c.vgrad(STEEL, DARK, 0.75, 1.0), bevel=0.04)
    c.shaded(c.poly([(0.4, 0.78), (0.6, 0.78), (0.8, 0.1), (0.68, 0.06)]), c.vgrad((0.5, 0.55, 0.6), DARK, 0.06, 0.78), bevel=0.02, spec=0.6)
    c.shaded(c.rect(0.62, 0.08, 0.78, 0.2), (0.8, 0.6, 0.3), bevel=0.02, spec=0.6)
    c.emissive(c.rect(0.3, 0.85, 0.7, 0.88), WARM, glow_radius=0.02)
    return c


def trade():
    c = Canvas(96, 192)
    c.shaded(c.poly(sym([(0.5, 0.05), (0.56, 0.3), (0.62, 1.0)])), c.vgrad((0.5, 0.56, 0.62), DARK, 0.05, 1.0), bevel=0.03, spec=0.6)
    ring = c.ellipse(0.5, 0.36, 0.42, 0.06) * (1 - c.ellipse(0.5, 0.36, 0.34, 0.035))
    c.emissive(ring, (0.9, 0.7, 0.35), glow_radius=0.02, glow_strength=1.0, core_amt=0.4)
    for k in range(5):
        c.emissive(c.rect(0.47, 0.5 + k * 0.08, 0.53, 0.53 + k * 0.08), WARM, glow_radius=0.01)
    return c


def emitter():
    c = Canvas(80, 96)
    c.shaded(c.poly([(0.2, 1.0), (0.35, 0.4), (0.65, 0.4), (0.8, 1.0)]), c.vgrad(STEEL, DARK, 0.4, 1.0), bevel=0.04, spec=0.5)
    c.shaded(c.ellipse(0.5, 0.36, 0.22, 0.12), (0.4, 0.48, 0.56), bevel=0.03, spec=0.7)
    c.emissive(c.ellipse(0.5, 0.3, 0.12, 0.08), TEAL, glow_radius=0.08, glow_strength=1.6)
    return c


if __name__ == "__main__":
    for tier in (1, 2):
        for phase in (1, 2):
            siegebreaker(tier, phase).result(out("Sprites", "boss_siegebreaker_t%d_p%d" % (tier, phase)))
            hive(tier, phase).result(out("Sprites", "boss_hive_t%d_p%d" % (tier, phase)))
    bomb().result(out("Sprites", "boss_bomb"))
    sac().result(out("Sprites", "boss_sac"))
    for name, fn in [("flak", flak), ("pylon", pylon), ("bastion", bastion), ("coil", coil), ("silo", silo), ("dronebay", dronebay),
                     ("drone", drone), ("launcher", launcher), ("trade", trade), ("emitter", emitter)]:
        fn().result(out("Sprites", "col_" + name))
    print("content art done")
