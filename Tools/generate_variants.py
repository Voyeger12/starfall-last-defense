"""
STARFALL – visual variety for the hostile fleet.

Bosses (1024 x 576, same anchor layout as the Harbinger: core at (0.5, 0.44), muzzle at the bottom centre):
  boss_harbinger_t2_p1/p2   Harbinger MK II – horned, crimson/gold reactor
  boss_matriarch_t1_p1/p2   Matriarch – wide carrier disc with hangar bays and three generator sockets
  boss_matriarch_t2_p1/p2   Matriarch MK II – extra brood wings, teal-violet lights
  boss_executor_t1_p1/p2    Executor – narrow blade duelist with a heat-vent spine
  boss_executor_t2_p1/p2    Executor MK II – twin blades, white-hot vents
  (Harbinger MK I keeps boss_phase1/boss_phase2 from generate_art.py)

Regular enemies – two extra silhouettes per type plus a veteran look (heavier plating, hotter core):
  enemy_<type>_b, enemy_<type>_c, enemy_<type>_vet   for scout, assault, destroyer, kamikaze, warden
  enemy_elite_b

Run:  python Tools/generate_variants.py
"""
import numpy as np

from generate_art import Canvas, out, sym, mirror_pts

MAG = (1.0, 0.28, 0.8)
VIO = (0.75, 0.35, 1.0)
ORA = (1.0, 0.55, 0.2)
RED = (1.0, 0.25, 0.15)
HOT = (1.0, 0.85, 0.55)


def grad(top, bottom, y0=0.0, y1=1.0):
    return lambda c: c.vgrad(top, bottom, y0, y1)


def cracks(c, mask, seed, color=(1.0, 0.35, 0.1)):
    rng = np.random.default_rng(seed)
    segs = []
    for _ in range(16):
        x, y = rng.uniform(0.2, 0.8), rng.uniform(0.15, 0.8)
        for _ in range(3):
            nx, ny = x + rng.uniform(-0.05, 0.05), y + rng.uniform(-0.06, 0.06)
            segs.append((x, y, nx, ny))
            x, y = nx, ny
    c.emissive(c.lines(segs, 1.4) * mask, color, glow_radius=0.004, glow_strength=1.2, core_amt=0.3)


# =========================================================================== bosses
def harbinger_mk2(phase):
    c = Canvas(1024, 576)
    light = (1.0, 0.75, 0.3) if phase == 1 else (1.0, 0.3, 0.15)
    for cx in (0.835, 0.165):
        c.shaded(c.rect(cx - 0.014, 0.50, cx + 0.014, 0.82), (0.32, 0.2, 0.22), bevel=0.004)
        c.shaded(c.ellipse(cx, 0.52, 0.07, 0.12), c.vgrad((0.52, 0.26, 0.32), (0.14, 0.05, 0.08), 0.4, 0.64), bevel=0.012, spec=0.5)
        c.emissive(c.ellipse(cx, 0.52, 0.024, 0.042), light, glow_radius=0.012, glow_strength=1.5, core_amt=0.5)
    # horns sweeping forward
    horn = [(0.66, 0.12), (0.80, 0.0), (0.84, 0.02), (0.74, 0.2)]
    for p in (horn, mirror_pts(horn)):
        c.shaded(c.poly(p), c.vgrad((0.6, 0.3, 0.35), (0.2, 0.06, 0.1), 0.0, 0.2), bevel=0.008, spec=0.6)
    hull = sym([(0.5, 0.06), (0.63, 0.09), (0.76, 0.18), (0.95, 0.24), (0.995, 0.40), (0.96, 0.56), (0.85, 0.63),
                (0.78, 0.80), (0.66, 0.82), (0.6, 0.94), (0.5, 0.985)])
    hm = c.poly(hull)
    c.shaded(hm, c.vgrad((0.46, 0.22, 0.30), (0.09, 0.03, 0.06), 0.05, 0.98), bevel=0.018, spec=0.4)
    plates = [sym([(0.5, 0.1), (0.61, 0.13), (0.68, 0.32), (0.61, 0.56), (0.5, 0.6)]),
              [(0.7, 0.24), (0.93, 0.29), (0.97, 0.42), (0.87, 0.54), (0.71, 0.47)]]
    plates.append(mirror_pts(plates[1]))
    for i, p in enumerate(plates):
        if phase == 2 and i == 0:
            continue
        c.shaded(c.poly(p), c.vgrad((0.6, 0.34, 0.38), (0.2, 0.08, 0.12), 0.1, 0.75), bevel=0.01, spec=0.55)
    # gold trim
    for p in ([(0.7, 0.2), (0.95, 0.255), (0.96, 0.275), (0.7, 0.225)],):
        for q in (p, mirror_pts(p)):
            c.emissive(c.poly(q), light, glow_radius=0.006, glow_strength=1.2, core_amt=0.35)
    if phase == 1:
        c.shaded(c.ellipse(0.5, 0.44, 0.09, 0.17), c.vgrad((0.5, 0.3, 0.3), (0.12, 0.05, 0.06), 0.28, 0.6), bevel=0.02, spec=0.6)
        for k in range(5):
            c.emissive(c.rect(0.47, 0.33 + k * 0.045, 0.53, 0.342 + k * 0.045), light, glow_radius=0.006, glow_strength=1.3)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.08, 0.155), RED, glow_radius=0.03, glow_strength=1.6, core_amt=0.45)
        c.emissive(c.ellipse(0.5, 0.44, 0.032, 0.06), HOT, glow_radius=0.02, glow_strength=1.5, core_amt=0.8)
        cracks(c, hm, 11)
    c.shaded(c.rect(0.48, 0.78, 0.52, 0.95), (0.28, 0.16, 0.18), bevel=0.004)
    c.emissive(c.ellipse(0.5, 0.95, 0.02, 0.024), light, glow_radius=0.01, glow_strength=1.5)
    c.outer_glow((1.0, 0.45, 0.25), 0.02, 0.35)
    return c


def matriarch(tier, phase):
    c = Canvas(1024, 576)
    light = (1.0, 0.35, 0.85) if tier == 1 else (0.4, 0.9, 1.0)
    hullc = ((0.34, 0.30, 0.52), (0.07, 0.05, 0.13)) if tier == 1 else ((0.26, 0.34, 0.48), (0.05, 0.07, 0.12))
    if tier == 2:
        # brood wings
        wing = [(0.78, 0.30), (0.99, 0.18), (0.97, 0.36), (0.86, 0.5)]
        for p in (wing, mirror_pts(wing)):
            c.shaded(c.poly(p), c.vgrad((0.3, 0.36, 0.5), (0.08, 0.1, 0.16), 0.18, 0.5), bevel=0.008, spec=0.5)
            c.emissive(c.poly([(0.84, 0.30), (0.97, 0.22), (0.965, 0.24), (0.85, 0.33)]) if p is wing else c.poly(mirror_pts([(0.84, 0.30), (0.97, 0.22), (0.965, 0.24), (0.85, 0.33)])), light, glow_radius=0.005)
    # wide carrier disc
    disc = c.ellipse(0.5, 0.5, 0.46, 0.33)
    c.shaded(disc, c.vgrad(hullc[0], hullc[1], 0.17, 0.83), bevel=0.02, spec=0.4)
    top = c.ellipse(0.5, 0.42, 0.3, 0.2)
    c.shaded(top, c.vgrad(tuple(min(1, v * 1.3) for v in hullc[0]), hullc[1], 0.22, 0.62), bevel=0.015, spec=0.55)
    # hangar bays along the rim
    for k in range(6):
        x = 0.2 + k * 0.12
        y = 0.66 + 0.04 * np.sin((k + 0.5) / 6 * np.pi)
        c.shaded(c.rect(x - 0.03, y - 0.03, x + 0.03, y + 0.03), (0.12, 0.1, 0.18), bevel=0.004)
        c.emissive(c.rect(x - 0.02, y - 0.006, x + 0.02, y + 0.006), light, glow_radius=0.006, glow_strength=1.1)
    # generator sockets (pods sit here)
    for sx, sy in ((0.125, 0.86), (0.875, 0.86), (0.5, 0.94)):
        c.shaded(c.ellipse(sx, sy, 0.05, 0.06), (0.18, 0.14, 0.26), bevel=0.008)
        c.darken(c.ellipse(sx, sy, 0.03, 0.035), 0.6)
    for sx in (0.125, 0.875):
        c.shaded(c.poly([(sx - 0.03, 0.72), (sx + 0.03, 0.72), (sx + 0.015, 0.84), (sx - 0.015, 0.84)]), (0.22, 0.18, 0.3), bevel=0.006)
    c.shaded(c.rect(0.485, 0.8, 0.515, 0.9), (0.22, 0.18, 0.3), bevel=0.004)
    # turrets on the wings
    for cx in (0.835, 0.165):
        c.shaded(c.ellipse(cx, 0.69, 0.04, 0.05), (0.3, 0.26, 0.4), bevel=0.01, spec=0.5)
        c.emissive(c.ellipse(cx, 0.7, 0.014, 0.018), light, glow_radius=0.008)
    c.darken(c.lines([(0.08, 0.5, 0.92, 0.5), (0.2, 0.3, 0.8, 0.3), (0.5, 0.18, 0.5, 0.62)], 1.6), 0.45)
    if phase == 1:
        c.emissive(c.ellipse(0.5, 0.44, 0.07, 0.11), light, glow_radius=0.03, glow_strength=1.4, core_amt=0.55)
        c.darken(c.ellipse(0.5, 0.44, 0.04, 0.06), 0.4)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.08, 0.13), RED, glow_radius=0.035, glow_strength=1.6, core_amt=0.5)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.05), HOT, glow_radius=0.02, glow_strength=1.4, core_amt=0.8)
        cracks(c, disc, 21 + tier)
    c.outer_glow(light, 0.02, 0.3)
    return c


def executor(tier, phase):
    c = Canvas(1024, 576)
    light = (1.0, 0.3, 0.4) if tier == 1 else (1.0, 0.92, 0.8)
    vent = (1.0, 0.6, 0.2) if phase == 1 else (1.0, 0.3, 0.1)
    blades = [(0.5, 0.0)] if tier == 1 else [(0.42, 0.04), (0.58, 0.04)]
    # swept-back blade wings
    wing = [(0.56, 0.30), (0.80, 0.18), (0.96, 0.08), (0.92, 0.26), (0.72, 0.52), (0.58, 0.58)]
    for p in (wing, mirror_pts(wing)):
        c.shaded(c.poly(p), c.vgrad((0.42, 0.22, 0.34), (0.1, 0.04, 0.08), 0.08, 0.58), bevel=0.012, spec=0.55)
    edge = [(0.8, 0.18), (0.96, 0.08), (0.955, 0.1), (0.8, 0.2)]
    for p in (edge, mirror_pts(edge)):
        c.emissive(c.poly(p), light, glow_radius=0.005, glow_strength=1.3)
    # narrow spine
    for bx, by in blades:
        spine = [(bx, by), (bx + 0.06, by + 0.18), (bx + 0.075, 0.6), (bx + 0.03, 0.92), (bx, 0.99), (bx - 0.03, 0.92), (bx - 0.075, 0.6), (bx - 0.06, by + 0.18)]
        c.shaded(c.poly(spine), c.vgrad((0.5, 0.3, 0.4), (0.1, 0.05, 0.08), 0.0, 0.99), bevel=0.012, spec=0.6)
    sm = c.poly([(0.5, 0.05), (0.57, 0.2), (0.58, 0.62), (0.53, 0.93), (0.5, 0.99), (0.47, 0.93), (0.42, 0.62), (0.43, 0.2)])
    # heat vents along the spine
    for k in range(6):
        y = 0.24 + k * 0.07
        col = vent if phase == 1 or k % 2 else RED
        c.emissive(c.rect(0.475, y, 0.525, y + 0.02), col, glow_radius=0.008, glow_strength=1.3)
    c.darken(c.lines([(0.5, 0.06, 0.5, 0.2), (0.6, 0.36, 0.78, 0.26), (0.4, 0.36, 0.22, 0.26)], 1.4), 0.5)
    if phase == 1:
        c.shaded(c.ellipse(0.5, 0.44, 0.06, 0.1), c.vgrad((0.45, 0.25, 0.35), (0.1, 0.04, 0.08), 0.34, 0.54), bevel=0.02, spec=0.7)
        c.emissive(c.ellipse(0.5, 0.44, 0.025, 0.04), light, glow_radius=0.02, glow_strength=1.5)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.07, 0.12), RED, glow_radius=0.03, glow_strength=1.6, core_amt=0.45)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.05), HOT, glow_radius=0.02, glow_strength=1.5, core_amt=0.8)
        cracks(c, sm, 31 + tier)
    c.emissive(c.ellipse(0.5, 0.95, 0.02, 0.025), light, glow_radius=0.012, glow_strength=1.6)
    c.outer_glow(light, 0.02, 0.3)
    return c


# =========================================================================== regular enemies
def scout_b():
    c = Canvas(128, 128)   # delta dart
    c.shaded(c.poly(sym([(0.5, 0.92), (0.62, 0.56), (0.96, 0.3), (0.9, 0.22), (0.58, 0.32), (0.5, 0.1)])),
             c.vgrad((0.85, 0.3, 0.8), (0.3, 0.05, 0.32), 0.1, 0.92), bevel=0.04, spec=0.5)
    c.darken(c.lines([(0.5, 0.18, 0.5, 0.78), (0.62, 0.5, 0.86, 0.3), (0.38, 0.5, 0.14, 0.3)], 1.0), 0.45)
    c.emissive(c.ellipse(0.5, 0.56, 0.06, 0.08), MAG, glow_radius=0.03, glow_strength=1.6, core_amt=0.6)
    c.outer_glow((0.9, 0.2, 0.8), 0.05, 0.35)
    return c


def scout_c():
    c = Canvas(128, 128)   # ring saucer with twin fins
    for p in ([(0.62, 0.3), (0.82, 0.12), (0.78, 0.4)], mirror_pts([(0.62, 0.3), (0.82, 0.12), (0.78, 0.4)])):
        c.shaded(c.poly(p), (0.6, 0.18, 0.6), bevel=0.02)
    ring = c.ellipse(0.5, 0.52, 0.32, 0.26) * (1 - c.ellipse(0.5, 0.52, 0.17, 0.13))
    c.shaded(ring, c.vgrad((0.6, 0.3, 0.75), (0.15, 0.05, 0.25), 0.26, 0.78), bevel=0.05, spec=0.55)
    c.emissive(c.ellipse(0.5, 0.52, 0.09, 0.07), MAG, glow_radius=0.04, glow_strength=1.7, core_amt=0.6)
    for a in range(6):
        t = a / 6 * 2 * np.pi
        c.emissive(c.ellipse(0.5 + np.cos(t) * 0.25, 0.52 + np.sin(t) * 0.2, 0.012, 0.012), (1.0, 0.5, 0.9), glow_radius=0.01)
    c.outer_glow((0.9, 0.2, 0.8), 0.05, 0.35)
    return c


def assault_b():
    c = Canvas(160, 160)   # forward-swept interceptor
    wing = [(0.58, 0.48), (0.95, 0.2), (0.98, 0.3), (0.7, 0.66), (0.58, 0.64)]
    for p in (wing, mirror_pts(wing)):
        c.shaded(c.poly(p), c.vgrad((1.0, 0.6, 0.2), (0.45, 0.15, 0.04), 0.2, 0.66), bevel=0.025)
    c.shaded(c.poly(sym([(0.5, 0.1), (0.58, 0.2), (0.62, 0.6), (0.56, 0.9), (0.5, 0.94)])),
             c.vgrad((0.5, 0.44, 0.48), (0.13, 0.1, 0.13), 0.1, 0.94), bevel=0.04, spec=0.45)
    for cx in (0.9, 0.1):
        c.emissive(c.ellipse(cx, 0.24, 0.022, 0.02), ORA, glow_radius=0.012)
    c.emissive(c.poly(sym([(0.5, 0.6), (0.53, 0.64), (0.52, 0.82), (0.5, 0.84)])), (1.0, 0.35, 0.1), glow_radius=0.02, glow_strength=1.3)
    c.outer_glow((1.0, 0.45, 0.1), 0.05, 0.3)
    return c


def assault_c():
    c = Canvas(160, 160)   # twin-boom gunship
    for cx in (0.3, 0.7):
        c.shaded(c.rect(cx - 0.06, 0.12, cx + 0.06, 0.86), c.vgrad((0.55, 0.48, 0.5), (0.15, 0.12, 0.14), 0.12, 0.86), bevel=0.03, spec=0.45)
        c.emissive(c.rect(cx - 0.03, 0.8, cx + 0.03, 0.86), ORA, glow_radius=0.015)
    c.shaded(c.poly(sym([(0.5, 0.3), (0.66, 0.34), (0.68, 0.56), (0.5, 0.6)])), c.vgrad((1.0, 0.6, 0.2), (0.45, 0.16, 0.04), 0.3, 0.6), bevel=0.025)
    c.emissive(c.ellipse(0.5, 0.45, 0.05, 0.05), (1.0, 0.4, 0.12), glow_radius=0.025, glow_strength=1.4)
    c.darken(c.lines([(0.3, 0.2, 0.3, 0.78), (0.7, 0.2, 0.7, 0.78)], 1.0), 0.4)
    c.outer_glow((1.0, 0.45, 0.1), 0.05, 0.3)
    return c


def destroyer_b():
    c = Canvas(224, 224)   # hammerhead cruiser
    c.shaded(c.poly(sym([(0.5, 0.12), (0.92, 0.14), (0.96, 0.3), (0.7, 0.36), (0.66, 0.82), (0.5, 0.92)])),
             c.vgrad((0.5, 0.45, 0.85), (0.12, 0.1, 0.28), 0.12, 0.92), bevel=0.05, spec=0.4)
    c.shaded(c.poly(sym([(0.5, 0.2), (0.62, 0.22), (0.62, 0.7), (0.5, 0.74)])), c.vgrad((0.62, 0.6, 0.92), (0.25, 0.22, 0.48), 0.2, 0.74), bevel=0.03, spec=0.5)
    for x in (0.84, 0.16):
        c.emissive(c.rect(x - 0.04, 0.2, x + 0.04, 0.24), VIO, glow_radius=0.015, glow_strength=1.2)
    c.emissive(c.ellipse(0.5, 0.48, 0.05, 0.07), VIO, glow_radius=0.035, glow_strength=1.5, core_amt=0.55)
    c.emissive(c.rect(0.47, 0.86, 0.53, 0.9), (0.75, 0.35, 1.0), glow_radius=0.02)
    c.outer_glow((0.5, 0.3, 1.0), 0.05, 0.3)
    return c


def destroyer_c():
    c = Canvas(224, 224)   # broad monitor with gun barbettes
    c.shaded(c.ellipse(0.5, 0.5, 0.42, 0.34), c.vgrad((0.46, 0.42, 0.8), (0.1, 0.08, 0.24), 0.16, 0.84), bevel=0.05, spec=0.35)
    for cx, cy in ((0.3, 0.42), (0.7, 0.42), (0.5, 0.66)):
        c.shaded(c.ellipse(cx, cy, 0.09, 0.09), (0.36, 0.32, 0.6), bevel=0.02, spec=0.6)
        c.shaded(c.rect(cx - 0.015, cy + 0.04, cx + 0.015, cy + 0.17), (0.25, 0.22, 0.38), bevel=0.008)
        c.emissive(c.ellipse(cx, cy, 0.03, 0.03), VIO, glow_radius=0.02, glow_strength=1.3)
    c.darken(c.lines([(0.12, 0.5, 0.88, 0.5)], 1.4), 0.4)
    c.outer_glow((0.5, 0.3, 1.0), 0.05, 0.3)
    return c


def kamikaze_b():
    c = Canvas(128, 128)   # spinning star
    pts = []
    for k in range(10):
        t = k / 10 * 2 * np.pi - np.pi / 2
        r = 0.45 if k % 2 == 0 else 0.2
        pts.append((0.5 + np.cos(t) * r, 0.5 + np.sin(t) * r))
    c.shaded(c.poly(pts), c.vgrad((1.0, 0.3, 0.25), (0.35, 0.03, 0.05), 0.05, 0.95), bevel=0.04, spec=0.5)
    c.emissive(c.ellipse(0.5, 0.5, 0.08, 0.08), (1.0, 0.85, 0.2), glow_radius=0.04, glow_strength=1.8, core_amt=0.7)
    c.outer_glow((1.0, 0.2, 0.1), 0.05, 0.35)
    return c


def kamikaze_c():
    c = Canvas(128, 128)   # warhead with fins
    for p in ([(0.6, 0.6), (0.85, 0.85), (0.58, 0.8)], mirror_pts([(0.6, 0.6), (0.85, 0.85), (0.58, 0.8)])):
        c.shaded(c.poly(p), (0.6, 0.1, 0.1), bevel=0.02)
    c.shaded(c.poly(sym([(0.5, 0.06), (0.62, 0.3), (0.62, 0.8), (0.5, 0.86)])), c.vgrad((1.0, 0.35, 0.25), (0.3, 0.03, 0.05), 0.06, 0.86), bevel=0.05, spec=0.55)
    c.emissive(c.rect(0.42, 0.4, 0.58, 0.46), (1.0, 0.85, 0.2), glow_radius=0.02, glow_strength=1.4)
    c.emissive(c.ellipse(0.5, 0.86, 0.06, 0.04), (1.0, 0.6, 0.2), glow_radius=0.03, glow_strength=1.6)
    c.outer_glow((1.0, 0.2, 0.1), 0.05, 0.35)
    return c


def warden_b():
    c = Canvas(176, 176)   # tri-emitter frame
    for t in (np.pi * 0.5, np.pi * 1.17, np.pi * 1.83):
        x, y = 0.5 + np.cos(t) * 0.32, 0.5 + np.sin(t) * 0.32
        c.shaded(c.lines([(0.5, 0.5, x, y)], 6.0), (0.3, 0.24, 0.46), bevel=0.01)
        c.shaded(c.ellipse(x, y, 0.09, 0.09), c.vgrad((0.5, 0.36, 0.7), (0.14, 0.08, 0.26), y - 0.09, y + 0.09), bevel=0.03, spec=0.5)
        c.emissive(c.ellipse(x, y, 0.04, 0.04), (1.0, 0.45, 0.85), glow_radius=0.03, glow_strength=1.5)
    c.shaded(c.ellipse(0.5, 0.5, 0.14, 0.14), (0.36, 0.28, 0.54), bevel=0.03, spec=0.6)
    c.emissive(c.ellipse(0.5, 0.5, 0.06, 0.06), (1.0, 0.45, 0.85), glow_radius=0.04, glow_strength=1.6, core_amt=0.6)
    c.outer_glow((0.85, 0.3, 0.9), 0.05, 0.3)
    return c


def warden_c():
    c = Canvas(176, 176)   # lantern tower
    c.shaded(c.poly(sym([(0.5, 0.08), (0.64, 0.2), (0.7, 0.62), (0.6, 0.9), (0.5, 0.92)])), c.vgrad((0.46, 0.34, 0.66), (0.12, 0.08, 0.24), 0.08, 0.92), bevel=0.05, spec=0.45)
    for k in range(3):
        y = 0.3 + k * 0.16
        c.emissive(c.ellipse(0.5, y, 0.07, 0.05), (1.0, 0.45, 0.85), glow_radius=0.03, glow_strength=1.3)
    for p in ([(0.66, 0.4), (0.92, 0.5), (0.68, 0.6)], mirror_pts([(0.66, 0.4), (0.92, 0.5), (0.68, 0.6)])):
        c.shaded(c.poly(p), (0.32, 0.26, 0.5), bevel=0.02)
    c.outer_glow((0.85, 0.3, 0.9), 0.05, 0.3)
    return c


def elite_b():
    c = Canvas(192, 192)   # gold manta
    c.shaded(c.poly(sym([(0.5, 0.18), (0.72, 0.24), (0.99, 0.5), (0.8, 0.6), (0.6, 0.78), (0.5, 0.92)])),
             c.vgrad((1.0, 0.86, 0.45), (0.42, 0.28, 0.06), 0.18, 0.92), bevel=0.04, spec=0.6, gloss=24)
    c.emissive(c.lines([(0.62, 0.3, 0.92, 0.5), (0.38, 0.3, 0.08, 0.5), (0.5, 0.3, 0.5, 0.8)], 1.6), (0.15, 1.0, 0.85), glow_radius=0.012, glow_strength=1.2, core_amt=0.4)
    c.emissive(c.ellipse(0.5, 0.48, 0.06, 0.06), (1.0, 0.95, 0.6), glow_radius=0.04, glow_strength=1.6, core_amt=0.7)
    c.outer_glow((1.0, 0.8, 0.3), 0.05, 0.35)
    return c


def veteranize(fn, size, color):
    """Veteran look: the base silhouette with heavy armour plates and a white-hot core."""
    def make():
        c = fn()
        body = np.clip(c.A * 1.0, 0, 1)
        # dark reinforced shoulder plates riveted onto the silhouette
        plates = (c.ellipse(0.3, 0.42, 0.13, 0.08) + c.ellipse(0.7, 0.42, 0.13, 0.08) + c.rect(0.42, 0.22, 0.58, 0.3)) * body
        c.shaded(np.clip(plates, 0, 1), c.vgrad((0.38, 0.3, 0.42), (0.12, 0.08, 0.14), 0.2, 0.55), bevel=0.02, spec=0.7)
        # thin crimson pinstripes on the plates
        trim = c.lines([(0.2, 0.42, 0.4, 0.42), (0.6, 0.42, 0.8, 0.42)], 0.9) * plates
        c.emissive(np.clip(trim, 0, 1), (1.0, 0.25, 0.3), glow_radius=0.008, glow_strength=1.0, core_amt=0.3)
        c.emissive(c.ellipse(0.5, 0.48, 0.05, 0.05), HOT, glow_radius=0.04, glow_strength=1.6, core_amt=0.8)
        c.outer_glow((1.0, 0.3, 0.35), 0.06, 0.4)
        return c
    return make


if __name__ == "__main__":
    import generate_art as ga
    for phase in (1, 2):
        harbinger_mk2(phase).result(out("Sprites", "boss_harbinger_t2_p%d" % phase))
        for tier in (1, 2):
            matriarch(tier, phase).result(out("Sprites", "boss_matriarch_t%d_p%d" % (tier, phase)))
            executor(tier, phase).result(out("Sprites", "boss_executor_t%d_p%d" % (tier, phase)))
    for name, fn in [("scout_b", scout_b), ("scout_c", scout_c), ("assault_b", assault_b), ("assault_c", assault_c),
                     ("destroyer_b", destroyer_b), ("destroyer_c", destroyer_c), ("kamikaze_b", kamikaze_b),
                     ("kamikaze_c", kamikaze_c), ("warden_b", warden_b), ("warden_c", warden_c), ("elite_b", elite_b)]:
        fn().result(out("Sprites", "enemy_" + name))
    import generate_enemy_art as gea
    for name, fn, col in [("scout", ga.scout, (1.0, 0.8, 0.95)), ("assault", ga.assault, (1.0, 0.85, 0.6)),
                          ("destroyer", ga.destroyer, (0.9, 0.8, 1.0)), ("kamikaze", ga.kamikaze, (1.0, 0.75, 0.6)),
                          ("warden", gea.warden, (1.0, 0.8, 0.95))]:
        veteranize(fn, 0, col)().result(out("Sprites", "enemy_" + name + "_vet"))
    print("variants done")
