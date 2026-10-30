"""
STARFALL – icons for the second card wave (up_*) and the prototype market (proto_*).
Same duotone pen as generate_icons.py (white, tinted in the UI).

Run:  python Tools/generate_icons_v2.py
"""
import math

from generate_icons import Pen, make, sym, star_burst


def ring_arrows(p, cx, cy, r, n=3):
    for k in range(n):
        a0 = k * 360 / n
        p.arc((cx - r, cy - r, cx + r, cy + r), a0 + 15, a0 + 95, 0.7)


# ----------------------------------------------------------------- cards
def gravity(p):
    for k, r in enumerate((0.36, 0.25, 0.14)):
        p.arc((0.5 - r, 0.5 - r, 0.5 + r, 0.5 + r), 20 + k * 60, 300 + k * 60, 0.7 + 0.15 * k)
    p.circle(0.5, 0.5, 0.06, solid=True)


def splitter(p):
    p.shape([(0.44, 0.84), (0.44, 0.52), (0.5, 0.44), (0.56, 0.52), (0.56, 0.84)])
    p.stroke([(0.5, 0.44), (0.26, 0.16)])
    p.stroke([(0.5, 0.44), (0.74, 0.16)])
    p.solid([(0.2, 0.1), (0.32, 0.12), (0.24, 0.22)])
    p.solid([(0.8, 0.1), (0.68, 0.12), (0.76, 0.22)])


def blades(p):
    p.circle(0.5, 0.5, 0.12)
    for k in range(3):
        a = k * 2 * math.pi / 3
        cx, cy = 0.5 + math.cos(a) * 0.3, 0.5 + math.sin(a) * 0.3
        tip = (0.5 + math.cos(a + 0.6) * 0.42, 0.5 + math.sin(a + 0.6) * 0.42)
        p.shape([(cx, cy), tip, (0.5 + math.cos(a - 0.2) * 0.2, 0.5 + math.sin(a - 0.2) * 0.2)])


def chain_det(p):
    for x, y, r in ((0.3, 0.62, 0.14), (0.62, 0.38, 0.18)):
        p.circle(x, y, r)
        star_burst(p, x, y, r + 0.04, r + 0.12, 8, 0.5)


def slug(p):
    p.shape([(0.36, 0.86), (0.36, 0.34), (0.5, 0.12), (0.64, 0.34), (0.64, 0.86)])
    p.stroke([(0.36, 0.5), (0.64, 0.5)], 0.6)
    p.stroke([(0.36, 0.62), (0.64, 0.62)], 0.6)
    for y in (0.7, 0.8):
        p.stroke([(0.16, y), (0.28, y)], 0.5)
        p.stroke([(0.72, y), (0.84, y)], 0.5)


def seekers(p):
    p.circle(0.66, 0.3, 0.12, w=0.7)
    p.circle(0.66, 0.3, 0.03, solid=True)
    p.arc((0.1, 0.3, 0.7, 0.98), 190, 290, 0.9)
    p.solid([(0.5, 0.36), (0.58, 0.46), (0.46, 0.48)])


def cryo(p):
    for k in range(3):
        a = math.radians(k * 60)
        dx, dy = math.cos(a) * 0.36, math.sin(a) * 0.36
        p.stroke([(0.5 - dx, 0.5 - dy), (0.5 + dx, 0.5 + dy)])
        for s in (-1, 1):
            mx, my = 0.5 + dx * 0.6 * s, 0.5 + dy * 0.6 * s
            p.stroke([(mx, my), (mx + math.cos(a + 0.8) * 0.08 * s, my + math.sin(a + 0.8) * 0.08 * s)], 0.6)
    p.circle(0.5, 0.5, 0.08)


def hourglass(p):
    p.shape([(0.28, 0.14), (0.72, 0.14), (0.52, 0.5), (0.72, 0.86), (0.28, 0.86), (0.48, 0.5)])
    p.stroke([(0.22, 0.14), (0.78, 0.14)])
    p.stroke([(0.22, 0.86), (0.78, 0.86)])


def vengeance(p):
    p.shape([(0.5, 0.2), (0.72, 0.3), (0.7, 0.56), (0.5, 0.8), (0.3, 0.56), (0.28, 0.3)], body=False)
    star_burst(p, 0.5, 0.5, 0.36, 0.46, 12, 0.6)
    p.stroke([(0.42, 0.36), (0.5, 0.5), (0.42, 0.64)], 0.7)


def combo_nova(p):
    p.circle(0.5, 0.5, 0.36, body=False, w=0.6)
    p.circle(0.5, 0.5, 0.24, body=False, w=0.8)
    p.stroke([(0.4, 0.4), (0.6, 0.6)])
    p.stroke([(0.4, 0.6), (0.6, 0.4)])


def phantom(p):
    ship = [(0.5, 0.16), (0.56, 0.4), (0.74, 0.62), (0.74, 0.7), (0.56, 0.64), (0.58, 0.82), (0.5, 0.82)]
    p.shape(sym(ship), body=False)
    off = [(x - 0.18, y + 0.04) for x, y in sym(ship)]
    p.shape(off, outline=False)


def kinetic(p):
    p.shape([(0.5, 0.3), (0.86, 0.5), (0.5, 0.7), (0.58, 0.5)])
    for y in (0.36, 0.5, 0.64):
        p.stroke([(0.12, y), (0.4, y)], 0.6)
    star_burst(p, 0.86, 0.5, 0.05, 0.12, 5, 0.5)


def berserk(p):
    p.arc((0.12, 0.42, 0.88, 1.12), 180, 360, 0.8, body=True)
    p.shape([(0.5, 0.14), (0.62, 0.34), (0.56, 0.34), (0.6, 0.6), (0.42, 0.3), (0.48, 0.3)])


def deathwish(p):
    p.circle(0.5, 0.42, 0.24)
    p.circle(0.42, 0.42, 0.05, solid=True)
    p.circle(0.58, 0.42, 0.05, solid=True)
    p.stroke([(0.42, 0.66), (0.42, 0.78)], 0.6)
    p.stroke([(0.58, 0.66), (0.58, 0.78)], 0.6)
    p.stroke([(0.12, 0.2), (0.88, 0.86)], 0.5)


def pact(p):
    p.shape([(0.5, 0.12), (0.7, 0.46), (0.62, 0.74), (0.5, 0.84), (0.38, 0.74), (0.3, 0.46)])
    p.stroke([(0.2, 0.84), (0.8, 0.84)], 0.6)


def reactor(p):
    p.circle(0.5, 0.5, 0.18)
    ring_arrows(p, 0.5, 0.5, 0.34)
    p.shape([(0.54, 0.34), (0.44, 0.52), (0.52, 0.52), (0.46, 0.66), (0.58, 0.48), (0.5, 0.48)], body=False)


def battery(p):
    p.rect(0.3, 0.22, 0.7, 0.86, 0.03)
    p.rect(0.42, 0.14, 0.58, 0.22, 0.01, solid=True)
    for y in (0.62, 0.72):
        p.rect(0.36, y, 0.64, y + 0.06, 0.01, solid=True)
    p.arc((0.1, 0.02, 0.9, 0.42), 200, 340, 0.6)


def sentry(p):
    p.rect(0.3, 0.6, 0.7, 0.86, 0.02)
    p.circle(0.5, 0.52, 0.14)
    p.stroke([(0.5, 0.52), (0.78, 0.2)])
    p.stroke([(0.2, 0.86), (0.8, 0.86)])


def phase_shield(p):
    p.shape([(0.5, 0.14), (0.8, 0.26), (0.76, 0.56), (0.5, 0.86), (0.24, 0.56), (0.2, 0.26)], body=False)
    p.arc((0.32, 0.32, 0.68, 0.68), 30, 330, 0.7)
    p.solid([(0.66, 0.38), (0.74, 0.5), (0.6, 0.5)])


def tractor(p):
    p.stroke([(0.5, 0.14), (0.5, 0.4)])
    p.arc((0.3, 0.3, 0.7, 0.7), 200, 340, 0.8)
    for k in range(3):
        y = 0.56 + k * 0.1
        p.arc((0.5 - 0.1 - k * 0.08, y - 0.04, 0.5 + 0.1 + k * 0.08, y + 0.04), 0, 180, 0.5)
    p.rect(0.42, 0.84, 0.58, 0.92, 0.01, solid=True)


# ----------------------------------------------------------------- prototypes
def p_beacon(p):
    p.stroke([(0.5, 0.86), (0.5, 0.36)])
    p.circle(0.5, 0.3, 0.08, solid=True)
    for r in (0.18, 0.3):
        p.arc((0.5 - r, 0.3 - r, 0.5 + r, 0.3 + r), 200, 340, 0.6)
    p.stroke([(0.32, 0.86), (0.68, 0.86)])


def p_contract(p):
    for k in range(4):
        x = 0.18 + k * 0.17
        p.rect(x, 0.28 + (k % 2) * 0.04, x + 0.16, 0.74 + (k % 2) * 0.04, 0.02, body=k == 3)


def p_blackbox(p):
    p.rect(0.22, 0.3, 0.78, 0.8, 0.03)
    p.stroke([(0.22, 0.44), (0.78, 0.44)], 0.6)
    p.circle(0.5, 0.62, 0.06, solid=True)
    p.stroke([(0.5, 0.12), (0.5, 0.3)], 0.6)


def p_lucky(p):
    for k in range(4):
        a = math.radians(45 + k * 90)
        p.circle(0.5 + math.cos(a) * 0.17, 0.5 + math.sin(a) * 0.17, 0.15)
    p.stroke([(0.5, 0.5), (0.6, 0.9)], 0.7)


def p_escort(p):
    p.shape(sym([(0.5, 0.2), (0.56, 0.42), (0.72, 0.6), (0.56, 0.6), (0.5, 0.74)]))
    for x in (0.2, 0.8):
        p.shape([(x, 0.44), (x + 0.06, 0.56), (x, 0.62), (x - 0.06, 0.56)], body=False)


def p_predator(p):
    p.shape([(0.5, 0.18), (0.86, 0.5), (0.5, 0.82), (0.14, 0.5)], body=False)
    p.circle(0.5, 0.5, 0.12)
    p.circle(0.5, 0.5, 0.04, solid=True)


def p_bounty(p):
    p.circle(0.5, 0.5, 0.3, body=False, w=0.6)
    p.circle(0.5, 0.5, 0.16)
    for a, b in (((0.5, 0.08), (0.5, 0.24)), ((0.5, 0.76), (0.5, 0.92)), ((0.08, 0.5), (0.24, 0.5)), ((0.76, 0.5), (0.92, 0.5))):
        p.stroke([a, b], 0.7)


def p_overcharge(p):
    p.arc((0.12, 0.38, 0.88, 1.14), 180, 360, 0.8, body=True)
    p.shape([(0.56, 0.08), (0.38, 0.4), (0.5, 0.4), (0.44, 0.62), (0.64, 0.32), (0.52, 0.32)], body=False)


def p_phoenix(p):
    p.shape(sym([(0.5, 0.22), (0.58, 0.32), (0.86, 0.2), (0.72, 0.46), (0.6, 0.5), (0.56, 0.82), (0.5, 0.88)]))


def p_chrono(p):
    p.circle(0.5, 0.52, 0.32)
    p.stroke([(0.5, 0.52), (0.5, 0.32)])
    p.stroke([(0.5, 0.52), (0.64, 0.6)])
    p.stroke([(0.44, 0.12), (0.56, 0.12)])


def p_magnet(p):
    p.stroke([(0.3, 0.16), (0.3, 0.48)])
    p.stroke([(0.7, 0.16), (0.7, 0.48)])
    p.arc((0.3, 0.28, 0.7, 0.68), 0, 180)
    for k in range(3):
        p.circle(0.3 + k * 0.2, 0.86, 0.04, solid=True)


def p_profiteer(p):
    p.circle(0.42, 0.56, 0.24)
    p.stroke([(0.42, 0.42), (0.42, 0.7)], 0.6)
    p.stroke([(0.66, 0.36), (0.86, 0.16)])
    p.solid([(0.9, 0.1), (0.9, 0.26), (0.76, 0.12)])


def p_crate(p):
    p.rect(0.2, 0.36, 0.8, 0.84, 0.02)
    p.stroke([(0.2, 0.5), (0.8, 0.5)], 0.6)
    p.stroke([(0.44, 0.2), (0.5, 0.12), (0.58, 0.2), (0.5, 0.3)], 0.6)
    p.circle(0.5, 0.66, 0.05, solid=True)


def p_weaponkit(p):
    p.rect(0.18, 0.5, 0.82, 0.84, 0.02)
    for a in (-24, 0, 24):
        r = math.radians(a)
        p.stroke([(0.5, 0.46), (0.5 + math.sin(r) * 0.32, 0.46 - math.cos(r) * 0.32)], 0.8)


def p_scavenger(p):
    p.shape([(0.3, 0.3), (0.56, 0.2), (0.78, 0.38), (0.74, 0.66), (0.46, 0.76), (0.24, 0.58)])
    p.circle(0.5, 0.48, 0.07, solid=True)
    star_burst(p, 0.82, 0.2, 0.04, 0.1, 4, 0.5)


def p_minefield(p):
    for x, y in ((0.28, 0.56), (0.72, 0.56), (0.5, 0.3)):
        p.circle(x, y, 0.1)
        star_burst(p, x, y, 0.12, 0.17, 6, 0.4)
    p.arc((0.1, 0.62, 0.9, 1.2), 200, 340, 0.6)


def p_orbital(p):
    p.rect(0.36, 0.12, 0.64, 0.28, 0.02)
    p.stroke([(0.2, 0.2), (0.36, 0.2)], 0.6)
    p.stroke([(0.64, 0.2), (0.8, 0.2)], 0.6)
    p.shape([(0.44, 0.3), (0.56, 0.3), (0.6, 0.88), (0.4, 0.88)])


def p_combobank(p):
    p.rect(0.2, 0.48, 0.8, 0.84, 0.02)
    p.stroke([(0.2, 0.6), (0.8, 0.6)], 0.6)
    p.rect(0.14, 0.4, 0.86, 0.48, 0.01, solid=True)
    p.stroke([(0.36, 0.16), (0.64, 0.34)], 0.8)
    p.stroke([(0.36, 0.34), (0.64, 0.16)], 0.8)


def p_heirloom(p):
    p.shape([(0.5, 0.14), (0.78, 0.36), (0.5, 0.86), (0.22, 0.36)])
    p.stroke([(0.22, 0.36), (0.78, 0.36)], 0.6)
    p.stroke([(0.38, 0.36), (0.5, 0.86), (0.62, 0.36)], 0.5)


def p_nanite(p):
    p.shape([(0.5, 0.14), (0.78, 0.26), (0.74, 0.56), (0.5, 0.86), (0.26, 0.56), (0.22, 0.26)], body=False)
    p.stroke([(0.5, 0.34), (0.5, 0.64)])
    p.stroke([(0.35, 0.49), (0.65, 0.49)])


if __name__ == "__main__":
    cards = [("gravity", gravity), ("splitter", splitter), ("blades", blades), ("chaindet", chain_det), ("slug", slug),
             ("seekers", seekers), ("cryo", cryo), ("timedil", hourglass), ("vengeance", vengeance), ("combonova", combo_nova),
             ("phantom", phantom), ("kinetic", kinetic), ("berserk", berserk), ("deathwish", deathwish), ("pact", pact),
             ("reactor", reactor), ("battery", battery), ("sentry", sentry), ("phaseshield", phase_shield), ("tractor", tractor)]
    for name, fn in cards:
        make("Sprites", "up_" + name, 112, fn)
    protos = [("beacon", p_beacon), ("contract", p_contract), ("blackbox", p_blackbox), ("lucky", p_lucky), ("escort", p_escort),
              ("predator", p_predator), ("bounty", p_bounty), ("overcharge", p_overcharge), ("phoenix", p_phoenix), ("chrono", p_chrono),
              ("magnet", p_magnet), ("profiteer", p_profiteer), ("crate", p_crate), ("weaponkit", p_weaponkit), ("scavenger", p_scavenger),
              ("minefield", p_minefield), ("orbital", p_orbital), ("combobank", p_combobank), ("heirloom", p_heirloom), ("nanite", p_nanite)]
    for name, fn in protos:
        make("Menu", "proto_" + name, 192, fn)
    print("icons v2 done")
