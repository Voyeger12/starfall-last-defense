"""
STARFALL - LAST DEFENSE : colony command art (third Fleet Ops tab).

Background "colony_bg" (the colony asteroid under its dome, seen from the command centre with a
holographic planning grid) and the eighteen colony perk icons. Reuses helpers of generate_menu_art.py.

Usage:  python Tools/generate_colony_art.py   (--new-icons: only the second-layer perk icons)
Output: Assets/_Starfall/Art/Menu/colony_bg.png, cp_*.png
"""
import os
import sys
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_menu_art import (save, layer, vgrad, glow, add, over, finish, vignette, stars, icon, hexpts, RNG)  # noqa: E402

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art")


def colony_bg():
    W, H = 3840, 2160
    img = vgrad((W, H), [(0, (3, 8, 14)), (0.55, (6, 18, 24)), (1, (3, 8, 12))])
    d = ImageDraw.Draw(img)
    stars(d, (0, 0, W, H * 0.7), 900, RNG)

    # distant gas giant limb
    pl = layer((W, H))
    pd = ImageDraw.Draw(pl)
    pd.ellipse([W * 0.62, -H * 0.55, W * 1.35, H * 0.42], fill=(18, 60, 70, 255))
    for k in range(12):
        y = -H * 0.5 + k * H * 0.08
        pd.ellipse([W * 0.6, y, W * 1.4, y + H * 0.03], fill=(30, 90, 95, 90))
    pl = pl.filter(ImageFilter.GaussianBlur(6))
    rim = layer((W, H))
    ImageDraw.Draw(rim).ellipse([W * 0.62, -H * 0.55, W * 1.35, H * 0.42], outline=(110, 255, 200, 255), width=10)
    img = over(img, pl)
    img = add(img, glow(rim, 26))

    # the colony asteroid with its dome
    col = Image.open(os.path.join(ROOT, "Background", "colony.png")).convert("RGBA")
    cw = int(W * 0.86)
    ch = int(col.height * cw / col.width * 0.9)
    col = col.resize((cw, ch), Image.LANCZOS)
    cx, cy = (W - cw) // 2, int(H * 0.98 - ch)
    img = over(img, _pad(col, (W, H), (cx, cy)))
    dome = layer((W, H))
    dd = ImageDraw.Draw(dome)
    rx, ry = cw * 0.53, ch * 0.62
    ccx, ccy = W * 0.5, cy + ch * 0.58
    dd.pieslice([ccx - rx, ccy - ry, ccx + rx, ccy + ry], 180, 360, fill=(80, 255, 190, 26))
    dd.arc([ccx - rx, ccy - ry, ccx + rx, ccy + ry], 180, 360, fill=(120, 255, 210, 255), width=8)
    img = add(img, glow(dome, 20))
    img = add(img, dome)

    # holographic planning grid and target rings
    holo = layer((W, H))
    hd = ImageDraw.Draw(holo)
    for x in range(0, W, 96):
        hd.line([(x, 0), (x, H)], fill=(80, 255, 190, 16), width=2)
    for y in range(0, H, 96):
        hd.line([(0, y), (W, y)], fill=(80, 255, 190, 16), width=2)
    for (x, y, r) in [(W * 0.18, H * 0.3, 260), (W * 0.18, H * 0.3, 180), (W * 0.83, H * 0.62, 200)]:
        hd.ellipse([x - r, y - r, x + r, y + r], outline=(90, 255, 200, 70), width=4)
    for k in range(36):
        a = k / 36 * 2 * math.pi
        x, y = W * 0.18, H * 0.3
        hd.line([(x + math.cos(a) * 270, y + math.sin(a) * 270), (x + math.cos(a) * (290 if k % 3 else 310), y + math.sin(a) * (290 if k % 3 else 310))], fill=(90, 255, 200, 110), width=4)
    img = add(img, holo)
    img = vignette(img, 0.7)
    save(finish(img, (1920, 1080)), "colony_bg")


def _pad(im, size, pos):
    out = layer(size)
    out.paste(im, pos, im)
    return out


def perk_icons():
    W = (255, 255, 255, 255)
    S = lambda s, v: s * v  # noqa: E731

    def dome(d, s, im):
        d.arc([s * 0.12, s * 0.28, s * 0.88, s * 1.0], 180, 360, fill=W, width=int(s * 0.06))
        d.line([(s * 0.08, s * 0.66), (s * 0.92, s * 0.66)], fill=W, width=int(s * 0.05))
        d.line([(s * 0.5, s * 0.06), (s * 0.5, s * 0.3)], fill=W, width=int(s * 0.06))
        d.line([(s * 0.38, s * 0.18), (s * 0.62, s * 0.18)], fill=W, width=int(s * 0.06))
    icon("cp_dome", 192, dome)

    def recharge(d, s, im):
        d.polygon(hexpts(s / 2, s / 2, s * 0.4, math.pi / 6), outline=W, width=int(s * 0.045))
        d.polygon([(s * 0.55, s * 0.2), (s * 0.34, s * 0.54), (s * 0.48, s * 0.54), (s * 0.42, s * 0.8), (s * 0.66, s * 0.44), (s * 0.52, s * 0.44)], fill=W)
    icon("cp_recharge", 192, recharge)

    def phalanx(d, s, im):
        pts = [(s * 0.2, s * 0.18), (s * 0.8, s * 0.18), (s * 0.78, s * 0.56), (s * 0.5, s * 0.88), (s * 0.22, s * 0.56)]
        d.polygon(pts, outline=W, width=int(s * 0.05))
        for y in (0.34, 0.48, 0.62):
            d.line([(s * 0.3, s * y), (s * 0.7, s * y)], fill=W, width=int(s * 0.045))
        d.line([(s * 0.5, s * 0.22), (s * 0.5, s * 0.8)], fill=W, width=int(s * 0.04))
    icon("cp_phalanx", 192, phalanx)

    def flak(d, s, im):
        d.pieslice([s * 0.2, s * 0.5, s * 0.8, s * 1.0], 180, 360, fill=W)
        d.rectangle([s * 0.14, s * 0.74, s * 0.86, s * 0.82], fill=W)
        for dx in (-0.08, 0.08):
            d.line([(s * (0.5 + dx), s * 0.6), (s * (0.5 + dx + 0.22), s * 0.18)], fill=W, width=int(s * 0.06))
        for k in range(6):
            a = -math.pi / 2 + (k - 2.5) * 0.25
            d.line([(s * 0.78 + math.cos(a) * s * 0.06, s * 0.12 + math.sin(a) * s * 0.06), (s * 0.78 + math.cos(a) * s * 0.13, s * 0.12 + math.sin(a) * s * 0.13)], fill=W, width=int(s * 0.025))
    icon("cp_flak", 192, flak)

    def surge(d, s, im):
        for x in (0.26, 0.5, 0.74):
            d.line([(s * x, s * 0.86), (s * x, s * 0.26)], fill=W, width=int(s * 0.07))
            d.polygon([(s * (x - 0.09), s * 0.32), (s * x, s * 0.12), (s * (x + 0.09), s * 0.32)], fill=W)
        d.arc([s * 0.08, s * 0.66, s * 0.92, s * 1.1], 180, 360, fill=W, width=int(s * 0.04))
    icon("cp_surge", 192, surge)

    def retaliation(d, s, im):
        for k, (x, y) in enumerate([(0.28, 0.66), (0.5, 0.56), (0.72, 0.66)]):
            ang = -math.pi / 2 + (k - 1) * 0.35
            dx, dy = math.cos(ang), math.sin(ang)
            d.line([(s * x, s * y), (s * (x + dx * 0.32), s * (y + dy * 0.32))], fill=W, width=int(s * 0.06))
            tip = (s * (x + dx * 0.4), s * (y + dy * 0.4))
            d.polygon([tip, (s * (x + dx * 0.3 - dy * 0.06), s * (y + dy * 0.3 + dx * 0.06)), (s * (x + dx * 0.3 + dy * 0.06), s * (y + dy * 0.3 - dx * 0.06))], fill=W)
        d.line([(s * 0.12, s * 0.86), (s * 0.88, s * 0.86)], fill=W, width=int(s * 0.05))
    icon("cp_retaliation", 192, retaliation)

    def drones(d, s, im):
        d.ellipse([s * 0.38, s * 0.38, s * 0.62, s * 0.62], fill=W)
        for (x, y) in [(0.24, 0.24), (0.76, 0.24), (0.24, 0.76), (0.76, 0.76)]:
            d.line([(s * 0.5, s * 0.5), (s * x, s * y)], fill=W, width=int(s * 0.05))
            d.ellipse([s * (x - 0.12), s * (y - 0.05), s * (x + 0.12), s * (y + 0.05)], outline=W, width=int(s * 0.035))
    icon("cp_drones", 192, drones)

    def supply(d, s, im):
        d.arc([s * 0.16, s * 0.06, s * 0.84, s * 0.6], 180, 360, fill=W, width=int(s * 0.05))
        d.line([(s * 0.16, s * 0.33), (s * 0.84, s * 0.33)], fill=W, width=int(s * 0.03))
        for x in (0.2, 0.5, 0.8):
            d.line([(s * x, s * 0.33), (s * 0.5, s * 0.56)], fill=W, width=int(s * 0.025))
        d.rectangle([s * 0.34, s * 0.56, s * 0.66, s * 0.86], outline=W, width=int(s * 0.05))
        d.line([(s * 0.34, s * 0.71), (s * 0.66, s * 0.71)], fill=W, width=int(s * 0.03))
    icon("cp_supply", 192, supply)

    def trade(d, s, im):
        for k in range(3):
            y = s * (0.72 - k * 0.12)
            d.ellipse([s * 0.12, y - s * 0.06, s * 0.5, y + s * 0.06], outline=W, width=int(s * 0.035))
        d.line([(s * 0.56, s * 0.8), (s * 0.66, s * 0.6), (s * 0.76, s * 0.66), (s * 0.9, s * 0.3)], fill=W, width=int(s * 0.05))
        d.polygon([(s * 0.92, s * 0.22), (s * 0.94, s * 0.38), (s * 0.8, s * 0.3)], fill=W)
    icon("cp_trade", 192, trade)


def perk_icons_v2():
    """The nine perks of the second tree layer (second base/advanced perk per branch and the capstones)."""
    W = (255, 255, 255, 255)

    def shell(d, s, im):
        # city skyline under a thick double arc
        for x0, h in [(0.18, 0.22), (0.30, 0.34), (0.42, 0.26), (0.54, 0.40), (0.66, 0.28), (0.78, 0.2)]:
            d.rectangle([s * x0, s * (0.86 - h), s * (x0 + 0.09), s * 0.86], fill=W)
        d.arc([s * 0.06, s * 0.2, s * 0.94, s * 1.3], 180, 360, fill=W, width=int(s * 0.07))
        d.arc([s * 0.16, s * 0.32, s * 0.84, s * 1.18], 180, 360, fill=W, width=int(s * 0.03))
    icon("cp_shell", 192, shell)

    def reform(d, s, im):
        pts = hexpts(s / 2, s / 2, s * 0.3, math.pi / 6)
        for k in range(0, 6, 2):
            d.line([pts[k], pts[(k + 1) % 6]], fill=W, width=int(s * 0.05))
        d.arc([s * 0.08, s * 0.08, s * 0.92, s * 0.92], 200, 330, fill=W, width=int(s * 0.04))
        d.polygon([(s * 0.86, s * 0.30), (s * 0.94, s * 0.44), (s * 0.78, s * 0.42)], fill=W)
        d.arc([s * 0.08, s * 0.08, s * 0.92, s * 0.92], 20, 150, fill=W, width=int(s * 0.04))
        d.polygon([(s * 0.14, s * 0.70), (s * 0.06, s * 0.56), (s * 0.22, s * 0.58)], fill=W)
    icon("cp_reform", 192, reform)

    def bastion(d, s, im):
        d.arc([s * 0.08, s * 0.14, s * 0.92, s * 1.06], 180, 360, fill=W, width=int(s * 0.06))
        d.rectangle([s * 0.38, s * 0.40, s * 0.62, s * 0.86], outline=W, width=int(s * 0.05))
        for x in (0.38, 0.47, 0.56):
            d.rectangle([s * x, s * 0.34, s * (x + 0.06), s * 0.42], fill=W)
        d.line([(s * 0.08, s * 0.86), (s * 0.92, s * 0.86)], fill=W, width=int(s * 0.05))
        cx, cy, r = s * 0.5, s * 0.6, s * 0.07
        star = [(cx + math.cos(math.pi / 2 + k * math.pi / 5) * (r if k % 2 == 0 else r * 0.45),
                 cy - math.sin(math.pi / 2 + k * math.pi / 5) * (r if k % 2 == 0 else r * 0.45)) for k in range(10)]
        d.polygon(star, fill=W)
    icon("cp_bastion", 192, bastion)

    def pointdef(d, s, im):
        d.ellipse([s * 0.18, s * 0.18, s * 0.82, s * 0.82], outline=W, width=int(s * 0.04))
        for (a, b) in [((0.5, 0.08), (0.5, 0.3)), ((0.5, 0.7), (0.5, 0.92)), ((0.08, 0.5), (0.3, 0.5)), ((0.7, 0.5), (0.92, 0.5))]:
            d.line([(s * a[0], s * a[1]), (s * b[0], s * b[1])], fill=W, width=int(s * 0.04))
        d.line([(s * 0.5, s * 0.5), (s * 0.78, s * 0.22)], fill=W, width=int(s * 0.03))
        d.ellipse([s * 0.72, s * 0.16, s * 0.84, s * 0.28], fill=W)
    icon("cp_pointdef", 192, pointdef)

    def overcharge(d, s, im):
        d.ellipse([s * 0.12, s * 0.12, s * 0.88, s * 0.88], outline=W, width=int(s * 0.045))
        d.polygon([(s * 0.56, s * 0.18), (s * 0.32, s * 0.54), (s * 0.48, s * 0.54), (s * 0.40, s * 0.84), (s * 0.68, s * 0.44), (s * 0.52, s * 0.44)], fill=W)
        d.polygon([(s * 0.78, s * 0.06), (s * 0.92, s * 0.24), (s * 0.82, s * 0.24), (s * 0.82, s * 0.34), (s * 0.74, s * 0.34), (s * 0.74, s * 0.24), (s * 0.64, s * 0.24)], fill=W)
    icon("cp_overcharge", 192, overcharge)

    def lance(d, s, im):
        d.polygon([(s * 0.44, s * 0.04), (s * 0.56, s * 0.04), (s * 0.53, s * 0.66), (s * 0.47, s * 0.66)], fill=W)
        for k in range(8):
            a = k / 8 * math.tau
            d.line([(s * 0.5 + math.cos(a) * s * 0.1, s * 0.76 + math.sin(a) * s * 0.06),
                    (s * 0.5 + math.cos(a) * s * 0.26, s * 0.76 + math.sin(a) * s * 0.15)], fill=W, width=int(s * 0.035))
        d.line([(s * 0.12, s * 0.92), (s * 0.88, s * 0.92)], fill=W, width=int(s * 0.04))
    icon("cp_lance", 192, lance)

    def salvage(d, s, im):
        d.rectangle([s * 0.14, s * 0.50, s * 0.56, s * 0.86], outline=W, width=int(s * 0.05))
        d.line([(s * 0.14, s * 0.62), (s * 0.56, s * 0.62)], fill=W, width=int(s * 0.03))
        d.line([(s * 0.62, s * 0.78), (s * 0.84, s * 0.30)], fill=W, width=int(s * 0.07))
        d.arc([s * 0.70, s * 0.10, s * 0.96, s * 0.36], 120, 420, fill=W, width=int(s * 0.06))
    icon("cp_salvage", 192, salvage)

    def hospital(d, s, im):
        d.polygon(hexpts(s / 2, s / 2, s * 0.4, math.pi / 6), outline=W, width=int(s * 0.045))
        d.rectangle([s * 0.43, s * 0.26, s * 0.57, s * 0.74], fill=W)
        d.rectangle([s * 0.26, s * 0.43, s * 0.74, s * 0.57], fill=W)
    icon("cp_hospital", 192, hospital)

    def wing(d, s, im):
        for (cx, cy, k) in [(0.5, 0.36, 1.0), (0.24, 0.66, 0.7), (0.76, 0.66, 0.7)]:
            w, h = 0.22 * k, 0.26 * k
            d.polygon([(s * cx, s * (cy - h)), (s * (cx + w), s * (cy + h * 0.6)), (s * cx, s * (cy + h * 0.25)), (s * (cx - w), s * (cy + h * 0.6))], fill=W)
    icon("cp_wing", 192, wing)


if __name__ == "__main__":
    if "--new-icons" in sys.argv:
        perk_icons_v2()
    else:
        perk_icons()
        perk_icons_v2()
        colony_bg()
    print("done")
