"""
STARFALL – one icon family for every card in the game.

Duotone glyphs: a soft filled body (30 % alpha) under crisp 100 % strokes and details.
All icons are white, so the UI tints them from Theme.cs (rarity, branch, value colours).
No hexagon frames, no glow halos – the card itself provides the frame.

  up_*    upgrade cards        (Art/Sprites, 112 px)
  perk_*  supply depot modules (Art/Menu, 192 px)
  cp_*    colony perk tree     (Art/Menu, 192 px)

Run:  python Tools/generate_icons.py
"""
import math
import os

from PIL import Image, ImageDraw

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art")
SS = 4
FILL_ALPHA = 0.3


class Pen:
    """Draws into a fill layer and a stroke layer in normalised 0..1 coordinates."""

    def __init__(self, n):
        self.n = n
        self.fill_img = Image.new("L", (n, n), 0)
        self.line_img = Image.new("L", (n, n), 0)
        self.f = ImageDraw.Draw(self.fill_img)
        self.l = ImageDraw.Draw(self.line_img)
        self.w = 0.045 * n

    def p(self, x, y):
        return (x * self.n, y * self.n)

    def pts(self, pts):
        return [self.p(*q) for q in pts]

    # filled body + outline
    def shape(self, pts, outline=True, body=True):
        if body:
            self.f.polygon(self.pts(pts), fill=255)
        if outline:
            self.stroke(pts + [pts[0]])

    def solid(self, pts):
        self.l.polygon(self.pts(pts), fill=255)

    def stroke(self, pts, w=1.0):
        q = self.pts(pts)
        width = int(self.w * w)
        self.l.line(q, fill=255, width=width, joint="curve")
        r = width / 2
        for x, y in (q[0], q[-1]):
            self.l.ellipse([x - r, y - r, x + r, y + r], fill=255)

    def circle(self, cx, cy, r, body=True, outline=True, solid=False, w=1.0):
        box = [self.p(cx - r, cy - r), self.p(cx + r, cy + r)]
        if solid:
            self.l.ellipse(box, fill=255)
            return
        if body:
            self.f.ellipse(box, fill=255)
        if outline:
            self.l.ellipse(box, outline=255, width=int(self.w * w))

    def arc(self, box, a0, a1, w=1.0, body=False):
        b = [self.p(box[0], box[1]), self.p(box[2], box[3])]
        if body:
            self.f.pieslice(b, a0, a1, fill=255)
        self.l.arc(b, a0, a1, fill=255, width=int(self.w * w))

    def rect(self, x0, y0, x1, y1, r=0.03, body=True, outline=True, solid=False):
        b = [self.p(x0, y0), self.p(x1, y1)]
        rad = r * self.n
        if solid:
            self.l.rounded_rectangle(b, radius=rad, fill=255)
            return
        if body:
            self.f.rounded_rectangle(b, radius=rad, fill=255)
        if outline:
            self.l.rounded_rectangle(b, radius=rad, outline=255, width=int(self.w))

    def result(self, size):
        a = Image.eval(self.fill_img, lambda v: int(v * FILL_ALPHA))
        a = Image.fromarray(__import__("numpy").maximum(__import__("numpy").array(a), __import__("numpy").array(self.line_img)))
        a = a.resize((size, size), Image.LANCZOS)
        img = Image.new("RGBA", (size, size), (255, 255, 255, 0))
        img.putalpha(a)
        return img


def make(folder, name, size, fn):
    pen = Pen(size * SS)
    fn(pen)
    path = os.path.join(ART, folder, name + ".png")
    pen.result(size).save(path)
    print("wrote", folder + "/" + name)


def sym(right):
    return right + [(1 - x, y) for x, y in reversed(right)]


def star_burst(pen, cx, cy, r0, r1, n=8, w=0.8):
    for k in range(n):
        a = k / n * 2 * math.pi
        pen.stroke([(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], w)


# ----------------------------------------------------------------- upgrade cards
def up_damage(p):        # armour-piercing round with impact spark
    p.shape([(0.42, 0.34), (0.5, 0.16), (0.58, 0.34), (0.58, 0.8), (0.42, 0.8)])
    p.stroke([(0.42, 0.66), (0.58, 0.66)])
    p.stroke([(0.42, 0.72), (0.58, 0.72)], 0.6)
    star_burst(p, 0.5, 0.16, 0.08, 0.14, 6, 0.6)


def up_rate(p):          # three bolts with speed trails
    for x, top in ((0.3, 0.32), (0.5, 0.2), (0.7, 0.32)):
        p.shape([(x - 0.05, top + 0.08), (x, top), (x + 0.05, top + 0.08), (x + 0.05, top + 0.3), (x - 0.05, top + 0.3)])
        p.stroke([(x, top + 0.38), (x, top + 0.5)], 0.6)


def up_pierce(p):        # bolt through two armour plates
    p.rect(0.2, 0.4, 0.8, 0.48, 0.01)
    p.rect(0.2, 0.6, 0.8, 0.68, 0.01)
    p.stroke([(0.5, 0.86), (0.5, 0.16)])
    p.stroke([(0.38, 0.28), (0.5, 0.15), (0.62, 0.28)])


def up_missile(p):       # seeker missile with lock-on reticle
    p.shape(sym([(0.5, 0.14), (0.57, 0.26), (0.57, 0.58), (0.66, 0.7), (0.57, 0.7)]) )
    p.stroke([(0.46, 0.78), (0.46, 0.88)], 0.6)
    p.stroke([(0.54, 0.78), (0.54, 0.88)], 0.6)
    p.circle(0.5, 0.36, 0.035, solid=True)


def up_drone(p):         # escort drone on its orbit
    p.arc((0.18, 0.18, 0.82, 0.82), 200, 520, 0.6)
    p.shape(sym([(0.5, 0.36), (0.58, 0.44), (0.58, 0.56), (0.5, 0.64)]))
    p.circle(0.74, 0.32, 0.07, solid=True)


def up_dash(p):          # afterburner chevrons with motion lines
    p.shape([(0.34, 0.26), (0.62, 0.5), (0.34, 0.74), (0.46, 0.5)])
    p.shape([(0.56, 0.26), (0.84, 0.5), (0.56, 0.74), (0.68, 0.5)], body=False)
    for y in (0.38, 0.5, 0.62):
        p.stroke([(0.12, y), (0.26, y)], 0.6)


def up_hull(p):          # reinforced shield crest with rivets
    p.shape([(0.5, 0.14), (0.8, 0.26), (0.76, 0.56), (0.5, 0.86), (0.24, 0.56), (0.2, 0.26)])
    p.stroke([(0.5, 0.28), (0.5, 0.72)], 0.7)
    p.stroke([(0.32, 0.42), (0.68, 0.42)], 0.7)


def up_grid(p):          # dome segment grid
    p.arc((0.12, 0.26, 0.88, 1.02), 180, 360, 1.0, body=True)
    for x in (0.34, 0.5, 0.66):
        p.stroke([(x, 0.64), (x, 0.36 if x == 0.5 else 0.42)], 0.6)
    p.stroke([(0.18, 0.54), (0.82, 0.54)], 0.6)
    p.stroke([(0.1, 0.64), (0.9, 0.64)])


def up_magnet(p):        # tractor magnet with pull field
    p.stroke([(0.32, 0.18), (0.32, 0.5)])
    p.stroke([(0.68, 0.18), (0.68, 0.5)])
    p.arc((0.32, 0.32, 0.68, 0.68), 0, 180)
    p.rect(0.26, 0.14, 0.38, 0.26, 0.01, solid=True)
    p.rect(0.62, 0.14, 0.74, 0.26, 0.01, solid=True)
    p.arc((0.2, 0.62, 0.8, 0.92), 20, 160, 0.5)


def up_combo(p):         # chain links with multiplier spark
    p.rect(0.1, 0.38, 0.54, 0.62, 0.12)
    p.rect(0.46, 0.38, 0.9, 0.62, 0.12, body=False)
    star_burst(p, 0.78, 0.2, 0.04, 0.1, 4, 0.6)


def up_city(p):          # skyline under the dome
    p.arc((0.12, 0.2, 0.88, 0.98), 180, 360, 0.8, body=True)
    p.solid([(0.28, 0.8), (0.28, 0.6), (0.38, 0.6), (0.38, 0.46), (0.48, 0.46), (0.48, 0.36), (0.52, 0.36), (0.52, 0.46),
             (0.62, 0.46), (0.62, 0.56), (0.72, 0.56), (0.72, 0.8)])
    p.stroke([(0.1, 0.8), (0.9, 0.8)])


def up_salvage(p):       # salvage crate with tractor beam
    p.rect(0.28, 0.56, 0.72, 0.84, 0.02)
    p.stroke([(0.28, 0.66), (0.72, 0.66)], 0.6)
    p.shape([(0.4, 0.16), (0.6, 0.16), (0.72, 0.5), (0.28, 0.5)], outline=False)
    p.stroke([(0.4, 0.16), (0.28, 0.5)], 0.6)
    p.stroke([(0.6, 0.16), (0.72, 0.5)], 0.6)
    p.stroke([(0.38, 0.12), (0.62, 0.12)])


def up_nova(p):          # dash shockwave
    p.circle(0.5, 0.5, 0.34, body=False, w=0.6)
    p.circle(0.5, 0.5, 0.22, w=0.8)
    p.shape([(0.4, 0.38), (0.56, 0.5), (0.4, 0.62), (0.46, 0.5)], body=False)
    p.shape([(0.52, 0.38), (0.68, 0.5), (0.52, 0.62), (0.58, 0.5)], body=False)


def up_weld(p):          # nano welder repairing a grid segment
    p.arc((0.08, 0.36, 0.92, 1.1), 180, 360, 1.0, body=True)
    p.stroke([(0.5, 0.36), (0.5, 0.62)], 0.6)
    p.stroke([(0.62, 0.14), (0.4, 0.4)])
    p.solid([(0.36, 0.44), (0.42, 0.36), (0.46, 0.42)])
    star_burst(p, 0.36, 0.46, 0.04, 0.1, 6, 0.5)


def up_mirror(p):        # shot reflected off the lattice
    p.arc((0.08, 0.44, 0.92, 1.2), 180, 360, 1.0, body=True)
    p.stroke([(0.24, 0.14), (0.5, 0.46)], 0.8)
    p.stroke([(0.5, 0.46), (0.76, 0.14)], 0.8)
    p.solid([(0.82, 0.08), (0.8, 0.24), (0.68, 0.14)])


# ----------------------------------------------------------------- supply modules
def perk_grid(p):
    up_grid(p)
    p.stroke([(0.5, 0.12), (0.5, 0.24)], 0.6)
    p.stroke([(0.44, 0.18), (0.56, 0.18)], 0.6)


def perk_arsenal(p):     # weapon crate with rounds
    p.rect(0.18, 0.5, 0.82, 0.82, 0.02)
    p.stroke([(0.18, 0.62), (0.82, 0.62)], 0.6)
    p.rect(0.44, 0.66, 0.56, 0.74, 0.01, solid=True)
    for x in (0.32, 0.5, 0.68):
        p.shape([(x - 0.05, 0.28), (x, 0.18), (x + 0.05, 0.28), (x + 0.05, 0.48), (x - 0.05, 0.48)])


def perk_reroll(p):      # recycle arrows around a card
    p.rect(0.38, 0.3, 0.62, 0.7, 0.03)
    p.arc((0.14, 0.14, 0.86, 0.86), 200, 320)
    p.arc((0.14, 0.14, 0.86, 0.86), 20, 140)
    p.solid([(0.79, 0.2), (0.86, 0.36), (0.7, 0.34)])
    p.solid([(0.21, 0.8), (0.14, 0.64), (0.3, 0.66)])


def perk_credit(p):      # coin stack with plus
    for i, y in enumerate((0.72, 0.6, 0.48)):
        p.circle(0.42, y, 0.0, body=False, outline=False)
        p.f.ellipse([p.p(0.18, y - 0.08), p.p(0.66, y + 0.08)], fill=255)
        p.l.ellipse([p.p(0.18, y - 0.08), p.p(0.66, y + 0.08)], outline=255, width=int(p.w * 0.8))
    p.stroke([(0.76, 0.18), (0.76, 0.42)])
    p.stroke([(0.64, 0.3), (0.88, 0.3)])


def perk_ship(p):        # reserve ship with plus
    p.shape(sym([(0.5, 0.16), (0.55, 0.4), (0.76, 0.64), (0.76, 0.72), (0.55, 0.66), (0.58, 0.84), (0.5, 0.84)]))
    p.stroke([(0.82, 0.14), (0.82, 0.34)])
    p.stroke([(0.72, 0.24), (0.92, 0.24)])


# ----------------------------------------------------------------- colony perks
def cp_dome(p):          # dome plating
    p.arc((0.14, 0.3, 0.86, 1.02), 180, 360, 1.0, body=True)
    p.arc((0.26, 0.42, 0.74, 0.9), 180, 360, 0.6)
    p.stroke([(0.1, 0.66), (0.9, 0.66)])
    p.stroke([(0.5, 0.12), (0.5, 0.28)], 0.7)
    p.stroke([(0.42, 0.2), (0.58, 0.2)], 0.7)


def cp_recharge(p):      # energy bolt in a ring
    p.circle(0.5, 0.5, 0.34, w=0.7)
    p.shape([(0.56, 0.16), (0.32, 0.54), (0.48, 0.54), (0.42, 0.84), (0.68, 0.44), (0.52, 0.44)])


def cp_phalanx(p):       # heavy shield wall
    p.shape([(0.5, 0.12), (0.84, 0.24), (0.8, 0.56), (0.5, 0.88), (0.2, 0.56), (0.16, 0.24)])
    p.shape([(0.5, 0.26), (0.7, 0.33), (0.67, 0.54), (0.5, 0.74), (0.33, 0.54), (0.3, 0.33)], body=False)
    p.stroke([(0.5, 0.26), (0.5, 0.74)], 0.6)


def cp_flak(p):          # turret with twin barrels
    p.arc((0.22, 0.5, 0.78, 1.06), 180, 360, 1.0, body=True)
    p.stroke([(0.16, 0.78), (0.84, 0.78)])
    p.stroke([(0.46, 0.56), (0.62, 0.22)])
    p.stroke([(0.56, 0.6), (0.72, 0.26)])
    star_burst(p, 0.7, 0.16, 0.04, 0.1, 5, 0.5)


def cp_surge(p):         # lances rising from the dome
    p.arc((0.12, 0.56, 0.88, 1.12), 180, 360, 0.8, body=True)
    for x, top in ((0.3, 0.3), (0.5, 0.14), (0.7, 0.3)):
        p.stroke([(x, 0.7), (x, top + 0.06)])
        p.solid([(x - 0.07, top + 0.12), (x, top), (x + 0.07, top + 0.12)])


def cp_retaliation(p):   # missile fan
    for ang in (-28, 0, 28):
        a = math.radians(ang - 90)
        x0, y0 = 0.5, 0.8
        x1, y1 = x0 + math.cos(a) * 0.5, y0 + math.sin(a) * 0.5
        p.stroke([(x0 + math.cos(a) * 0.16, y0 + math.sin(a) * 0.16), (x1, y1)])
        p.circle(x1, y1, 0.05, solid=True)
    p.arc((0.2, 0.7, 0.8, 1.1), 200, 340, 0.8, body=True)


def cp_drones(p):        # repair quad drone
    p.rect(0.4, 0.4, 0.6, 0.6, 0.04)
    for cx, cy in ((0.24, 0.24), (0.76, 0.24), (0.24, 0.76), (0.76, 0.76)):
        p.stroke([(0.5 + (cx - 0.5) * 0.35, 0.5 + (cy - 0.5) * 0.35), (cx, cy)], 0.7)
        p.circle(cx, cy, 0.11, w=0.6)
    p.stroke([(0.5, 0.44), (0.5, 0.56)], 0.6)
    p.stroke([(0.44, 0.5), (0.56, 0.5)], 0.6)


def cp_supply(p):        # parachute crate
    p.arc((0.16, 0.1, 0.84, 0.62), 180, 360, 1.0, body=True)
    p.stroke([(0.16, 0.36), (0.4, 0.62)], 0.6)
    p.stroke([(0.84, 0.36), (0.6, 0.62)], 0.6)
    p.stroke([(0.5, 0.36), (0.5, 0.62)], 0.6)
    p.rect(0.36, 0.62, 0.64, 0.86, 0.02)
    p.stroke([(0.36, 0.74), (0.64, 0.74)], 0.6)


def cp_trade(p):         # coin + rising trend
    p.circle(0.3, 0.66, 0.16)
    p.stroke([(0.3, 0.58), (0.3, 0.74)], 0.6)
    p.stroke([(0.46, 0.72), (0.6, 0.52), (0.7, 0.6), (0.86, 0.3)])
    p.solid([(0.9, 0.22), (0.9, 0.38), (0.76, 0.3)])


# ----------------------------------------------------------------- combat-overhaul cards
def up_ricochet(p):      # bolt bouncing off a target
    p.circle(0.3, 0.68, 0.12)
    p.stroke([(0.18, 0.2), (0.3, 0.56)])
    p.stroke([(0.38, 0.6), (0.78, 0.3)])
    p.solid([(0.86, 0.24), (0.72, 0.24), (0.8, 0.36)])


def up_arc(p):           # lightning chain between nodes
    for x, y in ((0.2, 0.7), (0.5, 0.3), (0.8, 0.66)):
        p.circle(x, y, 0.09)
    p.stroke([(0.26, 0.62), (0.36, 0.5), (0.32, 0.46), (0.44, 0.36)], 0.7)
    p.stroke([(0.56, 0.38), (0.64, 0.5), (0.6, 0.54), (0.72, 0.6)], 0.7)


def up_concussive(p):    # shell cracking a plate
    p.rect(0.18, 0.56, 0.82, 0.7, 0.01)
    p.stroke([(0.5, 0.56), (0.42, 0.64), (0.5, 0.7)], 0.6)
    p.stroke([(0.5, 0.56), (0.6, 0.66)], 0.6)
    p.shape([(0.42, 0.14), (0.5, 0.06), (0.58, 0.14), (0.58, 0.44), (0.42, 0.44)])


def up_momentum(p):      # rising chevrons
    for k, y in enumerate((0.74, 0.54, 0.34)):
        p.stroke([(0.24, y + 0.1), (0.5, y - 0.06), (0.76, y + 0.1)], 1.0 if k == 2 else 0.8)
    p.solid([(0.5, 0.08), (0.62, 0.22), (0.38, 0.22)])


def up_execute(p):       # crosshair over a cracked target
    p.circle(0.5, 0.5, 0.28, w=0.8)
    for a, b in (((0.5, 0.1), (0.5, 0.3)), ((0.5, 0.7), (0.5, 0.9)), ((0.1, 0.5), (0.3, 0.5)), ((0.7, 0.5), (0.9, 0.5))):
        p.stroke([a, b])
    p.circle(0.5, 0.5, 0.07, solid=True)


def up_glass(p):         # cracked cannon shell
    p.shape([(0.4, 0.3), (0.5, 0.12), (0.6, 0.3), (0.6, 0.86), (0.4, 0.86)])
    p.stroke([(0.44, 0.44), (0.54, 0.56), (0.46, 0.66), (0.56, 0.78)], 0.6)


def up_bounty(p):        # wanted skull-marker: coin with target notch
    p.circle(0.5, 0.52, 0.3)
    p.stroke([(0.5, 0.32), (0.5, 0.72)], 0.7)
    p.stroke([(0.38, 0.42), (0.62, 0.42)], 0.7)
    p.stroke([(0.38, 0.62), (0.62, 0.62)], 0.7)
    for x in (0.16, 0.84):
        p.stroke([(x, 0.18), (x, 0.3)], 0.6)


def up_laststand(p):     # single hull pip with a flare
    p.shape([(0.5, 0.18), (0.76, 0.3), (0.72, 0.58), (0.5, 0.82), (0.28, 0.58), (0.24, 0.3)])
    p.stroke([(0.5, 0.36), (0.42, 0.52), (0.56, 0.52), (0.48, 0.68)], 0.8)


def perk_hull(p):        # hull plating: ship silhouette with armour plate
    p.shape([(0.5, 0.12), (0.58, 0.36), (0.84, 0.62), (0.84, 0.72), (0.58, 0.64), (0.6, 0.86), (0.5, 0.86), (0.4, 0.86), (0.42, 0.64), (0.16, 0.72), (0.16, 0.62), (0.42, 0.36)])
    p.rect(0.36, 0.44, 0.64, 0.56, 0.02, solid=True)


def main():
    for name, fn in [("damage", up_damage), ("rate", up_rate), ("pierce", up_pierce), ("missile", up_missile),
                     ("drone", up_drone), ("dash", up_dash), ("hull", up_hull), ("grid", up_grid),
                     ("magnet", up_magnet), ("combo", up_combo), ("city", up_city),
                     ("salvage", up_salvage), ("nova", up_nova), ("weld", up_weld), ("mirror", up_mirror),
                     ("ricochet", up_ricochet), ("arc", up_arc), ("concussive", up_concussive), ("momentum", up_momentum),
                     ("execute", up_execute), ("glass", up_glass), ("bounty", up_bounty), ("laststand", up_laststand)]:
        make("Sprites", "up_" + name, 112, fn)
    for name, fn in [("grid", perk_grid), ("arsenal", perk_arsenal), ("reroll", perk_reroll), ("credit", perk_credit), ("ship", perk_ship), ("hull", perk_hull)]:
        make("Menu", "perk_" + name, 192, fn)
    for name, fn in [("dome", cp_dome), ("recharge", cp_recharge), ("phalanx", cp_phalanx), ("flak", cp_flak), ("surge", cp_surge),
                     ("retaliation", cp_retaliation), ("drones", cp_drones), ("supply", cp_supply), ("trade", cp_trade)]:
        make("Menu", "cp_" + name, 192, fn)


if __name__ == "__main__":
    main()
