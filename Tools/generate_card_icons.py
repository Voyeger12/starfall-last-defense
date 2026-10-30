"""
STARFALL – upgrade card icons in the art-direction style.

Flat, monochrome line glyphs (white on transparent) without hexagon frames or glow halos.
The UI tints them with the design tokens, so the colour always follows Theme.cs.

Run:  python Tools/generate_card_icons.py   (overwrites Art/Sprites/up_*.png)
"""
import os

from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Sprites")
SIZE = 112
SS = 4
N = SIZE * SS
W = 5.2 * SS  # stroke width in supersampled pixels


def P(x, y):
    return (x * N, y * N)


def line(d, pts, w=W):
    pts = [P(*p) for p in pts]
    d.line(pts, fill=255, width=int(w), joint="curve")
    r = w / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse([x - r, y - r, x + r, y + r], fill=255)


def poly(d, pts, fill=True):
    pts = [P(*p) for p in pts]
    if fill:
        d.polygon(pts, fill=255)
    else:
        d.line(pts + [pts[0]], fill=255, width=int(W), joint="curve")


def circle(d, cx, cy, r, fill=False, w=W):
    box = [P(cx - r, cy - r), P(cx + r, cy + r)]
    if fill:
        d.ellipse([box[0], box[1]], fill=255)
    else:
        d.ellipse([box[0], box[1]], outline=255, width=int(w))


def icon(name, draw):
    m = Image.new("L", (N, N), 0)
    draw(ImageDraw.Draw(m))
    m = m.resize((SIZE, SIZE), Image.LANCZOS)
    img = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
    img.putalpha(m)
    path = os.path.join(ROOT, "up_" + name + ".png")
    img.save(path)
    print("wrote", os.path.relpath(path, ROOT))


def damage(d):      # sharpened round
    poly(d, [(0.5, 0.16), (0.62, 0.42), (0.62, 0.84), (0.38, 0.84), (0.38, 0.42)], fill=False)
    line(d, [(0.38, 0.62), (0.62, 0.62)])


def rate(d):        # three rising bolts
    for x, y0 in ((0.3, 0.3), (0.5, 0.18), (0.7, 0.3)):
        line(d, [(x, y0 + 0.5), (x, y0)])


def pierce(d):      # bolt through two plates
    line(d, [(0.5, 0.86), (0.5, 0.14)])
    line(d, [(0.4, 0.26), (0.5, 0.14), (0.6, 0.26)])
    line(d, [(0.26, 0.44), (0.74, 0.44)])
    line(d, [(0.26, 0.62), (0.74, 0.62)])


def missile(d):     # rocket on a curved track
    poly(d, [(0.5, 0.14), (0.6, 0.3), (0.6, 0.62), (0.4, 0.62), (0.4, 0.3)], fill=False)
    line(d, [(0.4, 0.54), (0.3, 0.68)])
    line(d, [(0.6, 0.54), (0.7, 0.68)])
    line(d, [(0.46, 0.76), (0.46, 0.86)])
    line(d, [(0.54, 0.76), (0.54, 0.86)])


def drone(d):       # orbiting satellite
    circle(d, 0.5, 0.5, 0.26)
    circle(d, 0.5, 0.5, 0.08, fill=True)
    circle(d, 0.68, 0.31, 0.07, fill=True)


def dash(d):        # chevrons
    line(d, [(0.22, 0.28), (0.44, 0.5), (0.22, 0.72)])
    line(d, [(0.48, 0.28), (0.7, 0.5), (0.48, 0.72)])


def hull(d):        # shield crest
    poly(d, [(0.5, 0.14), (0.78, 0.26), (0.74, 0.56), (0.5, 0.86), (0.26, 0.56), (0.22, 0.26)], fill=False)
    line(d, [(0.5, 0.32), (0.5, 0.68)])


def grid(d):        # shield grid cells
    line(d, [(0.18, 0.58), (0.82, 0.58)])
    line(d, [(0.18, 0.38), (0.82, 0.38)])
    line(d, [(0.38, 0.2), (0.38, 0.8)])
    line(d, [(0.62, 0.2), (0.62, 0.8)])


def magnet(d):
    line(d, [(0.3, 0.2), (0.3, 0.52)])
    line(d, [(0.7, 0.2), (0.7, 0.52)])
    d.arc([P(0.3, 0.32), P(0.7, 0.72)], 0, 180, fill=255, width=int(W))
    line(d, [(0.22, 0.2), (0.38, 0.2)])
    line(d, [(0.62, 0.2), (0.78, 0.2)])


def combo(d):       # chain links
    d.rounded_rectangle([P(0.14, 0.38), P(0.56, 0.62)], radius=0.12 * N, outline=255, width=int(W))
    d.rounded_rectangle([P(0.44, 0.38), P(0.86, 0.62)], radius=0.12 * N, outline=255, width=int(W))


def city(d):        # skyline under a dome
    d.arc([P(0.14, 0.2), P(0.86, 0.96)], 180, 360, fill=255, width=int(W))
    poly(d, [(0.3, 0.8), (0.3, 0.62), (0.4, 0.62), (0.4, 0.5), (0.52, 0.5), (0.52, 0.58), (0.62, 0.58), (0.62, 0.46),
             (0.7, 0.46), (0.7, 0.8)])
    line(d, [(0.12, 0.8), (0.88, 0.8)])


def main():
    for name, fn in [("damage", damage), ("rate", rate), ("pierce", pierce), ("missile", missile), ("drone", drone),
                     ("dash", dash), ("hull", hull), ("grid", grid), ("magnet", magnet), ("combo", combo), ("city", city)]:
        icon(name, fn)


if __name__ == "__main__":
    main()
