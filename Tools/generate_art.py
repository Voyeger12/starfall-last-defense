"""
STARFALL - LAST DEFENSE : procedural art generator.

Generates every sprite, particle texture, UI element and background used by the game.
All art is original and created by this script (no external assets).

Usage:  python Tools/generate_art.py
Output: Assets/_Starfall/Art/**.png
"""
import os
import math
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art")
SS = 4  # supersampling factor
RNG = np.random.default_rng(1337)


def out(sub, name):
    d = os.path.join(ROOT, sub)
    os.makedirs(d, exist_ok=True)
    return os.path.join(d, name + ".png")


def save_rgba(rgb, a, path):
    img = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA").save(path)
    print("wrote", os.path.relpath(path, ROOT))


# ---------------------------------------------------------------------------
# Supersampled premultiplied canvas
# ---------------------------------------------------------------------------
class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.W, self.H = w * SS, h * SS
        self.P = np.zeros((self.H, self.W, 3))  # premultiplied colour
        self.A = np.zeros((self.H, self.W))
        yy, xx = np.mgrid[0:self.H, 0:self.W]
        self.X = (xx + 0.5) / self.W
        self.Y = (yy + 0.5) / self.H

    # --- masks -------------------------------------------------------------
    def poly(self, pts):
        img = Image.new("L", (self.W, self.H), 0)
        ImageDraw.Draw(img).polygon([(x * self.W, y * self.H) for x, y in pts], fill=255)
        return np.asarray(img, dtype=np.float64) / 255.0

    def ellipse(self, cx, cy, rx, ry):
        img = Image.new("L", (self.W, self.H), 0)
        ImageDraw.Draw(img).ellipse([(cx - rx) * self.W, (cy - ry) * self.H, (cx + rx) * self.W, (cy + ry) * self.H], fill=255)
        return np.asarray(img, dtype=np.float64) / 255.0

    def rect(self, x0, y0, x1, y1):
        return self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])

    def lines(self, segs, width):
        img = Image.new("L", (self.W, self.H), 0)
        d = ImageDraw.Draw(img)
        for (x0, y0, x1, y1) in segs:
            d.line([(x0 * self.W, y0 * self.H), (x1 * self.W, y1 * self.H)], fill=255, width=max(1, int(width * SS)))
        return np.asarray(img, dtype=np.float64) / 255.0

    # --- colour helpers ------------------------------------------------------
    def vgrad(self, c0, c1, y0=0.0, y1=1.0):
        t = np.clip((self.Y - y0) / max(1e-6, (y1 - y0)), 0, 1)[..., None]
        return np.array(c0) * (1 - t) + np.array(c1) * t

    def radial(self, c0, c1, cx, cy, r):
        d = np.sqrt(((self.X - cx) * self.W) ** 2 + ((self.Y - cy) * self.H) ** 2) / (r * self.W)
        t = np.clip(d, 0, 1)[..., None]
        return np.array(c0) * (1 - t) + np.array(c1) * t

    # --- compositing -----------------------------------------------------------
    def over(self, mask, color):
        c = np.broadcast_to(np.asarray(color, dtype=np.float64), self.P.shape)
        m = mask[..., None]
        self.P = c * m + self.P * (1 - m)
        self.A = mask + self.A * (1 - mask)

    def under(self, mask, color):
        c = np.broadcast_to(np.asarray(color, dtype=np.float64), self.P.shape)
        k = (mask * (1 - self.A))[..., None]
        self.P = self.P + c * k
        self.A = self.A + mask * (1 - self.A)

    def add(self, mask, color):
        """Emissive additive light, clipped to existing coverage."""
        c = np.asarray(color, dtype=np.float64)
        self.P = self.P + c * (mask * self.A)[..., None]

    def darken(self, mask, amount):
        self.P = self.P * (1 - amount * mask)[..., None]

    def shaded(self, mask, base, bevel=0.03, light=(-0.45, -0.65, 0.62), ambient=0.38, diffuse=0.75, spec=0.35, gloss=18):
        """Paint mask with pseudo-3D bevel lighting (2.5D look)."""
        bpx = max(2.0, bevel * self.W)
        dist = ndimage.distance_transform_edt(mask > 0.5)
        h = np.clip(dist / bpx, 0, 1)
        h = np.sin(h * math.pi / 2)
        h = ndimage.gaussian_filter(h, bpx * 0.25)
        gy, gx = np.gradient(h * bpx * 0.9)
        n = np.dstack([-gx, -gy, np.ones_like(h)])
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        L = np.array(light, dtype=np.float64)
        L /= np.linalg.norm(L)
        ndl = np.clip((n * L).sum(axis=2), 0, 1)
        Hv = L + np.array([0, 0, 1.0])
        Hv /= np.linalg.norm(Hv)
        sp = np.clip((n * Hv).sum(axis=2), 0, 1) ** gloss
        base = np.broadcast_to(np.asarray(base, dtype=np.float64), self.P.shape)
        col = base * (ambient + diffuse * ndl)[..., None] + spec * sp[..., None]
        self.over(mask, col)

    def glow_from(self, mask, color, radius, strength):
        g = ndimage.gaussian_filter(mask, radius * self.W) * strength
        self.under(np.clip(g, 0, 1), color)

    def emissive(self, mask, color, glow_radius=0.03, glow_strength=1.2, core=(1, 1, 1), core_amt=0.5):
        g = np.clip(ndimage.gaussian_filter(mask, glow_radius * self.W) * glow_strength, 0, 1)
        c = np.asarray(color, dtype=np.float64)
        # glow (alpha) plus bright core
        self.over(g * 0.85, c)
        self.over(mask, c * (1 - core_amt) + np.asarray(core) * core_amt)

    def outer_glow(self, color, radius=0.05, strength=0.5):
        g = np.clip(ndimage.gaussian_filter(self.A, radius * self.W) * strength * 2.0, 0, 1) * strength
        self.under(g, color)

    def result(self, path):
        P = self.P.reshape(self.h, SS, self.w, SS, 3).mean(axis=(1, 3))
        A = self.A.reshape(self.h, SS, self.w, SS).mean(axis=(1, 3))
        rgb = np.where(A[..., None] > 1e-5, P / np.maximum(A[..., None], 1e-5), 0)
        save_rgba(rgb, A, path)
        return rgb, A


def sym(right):
    """Mirror a list of right-half points (top to bottom) around x = 0.5."""
    left = [(1 - x, y) for x, y in reversed(right)]
    return right + left


def mirror_pts(pts):
    return [(1 - x, y) for x, y in pts]


# ---------------------------------------------------------------------------
# Ships
# ---------------------------------------------------------------------------
def player_ship():
    c = Canvas(256, 256)
    # wings (behind hull)
    wing_r = [(0.575, 0.47), (0.70, 0.585), (0.89, 0.70), (0.935, 0.80), (0.88, 0.845), (0.70, 0.815), (0.60, 0.86)]
    for pts in (wing_r, mirror_pts(wing_r)):
        c.shaded(c.poly(pts), c.vgrad((0.62, 0.68, 0.82), (0.24, 0.27, 0.40), 0.45, 0.86), bevel=0.025)
    # wing tip fins
    fin = [(0.855, 0.655), (0.895, 0.60), (0.95, 0.80), (0.905, 0.83)]
    for pts in (fin, mirror_pts(fin)):
        c.shaded(c.poly(pts), c.vgrad((0.55, 0.28, 0.70), (0.25, 0.08, 0.35), 0.6, 0.83), bevel=0.012)
    # engine pods
    for cx in (0.645, 0.355):
        c.shaded(c.rect(cx - 0.035, 0.66, cx + 0.035, 0.92), c.vgrad((0.5, 0.56, 0.7), (0.2, 0.22, 0.32), 0.66, 0.92), bevel=0.02)
    # main hull
    hull = sym([(0.5, 0.03), (0.535, 0.12), (0.563, 0.30), (0.578, 0.46), (0.60, 0.58), (0.612, 0.80), (0.585, 0.905), (0.5, 0.925)])
    hm = c.poly(hull)
    c.shaded(hm, c.vgrad((0.88, 0.92, 0.98), (0.40, 0.46, 0.60), 0.03, 0.92), bevel=0.04, spec=0.5)
    # dark spine + panel lines
    c.darken(c.poly(sym([(0.5, 0.42), (0.52, 0.45), (0.525, 0.86), (0.5, 0.88)])), 0.45)
    c.darken(c.lines([(0.45, 0.55, 0.55, 0.55), (0.44, 0.68, 0.56, 0.68), (0.52, 0.14, 0.555, 0.40), (0.48, 0.14, 0.445, 0.40),
                      (0.72, 0.62, 0.80, 0.78), (0.28, 0.62, 0.20, 0.78)], 1.2), 0.45)
    # cyan accent stripes on wing leading edges
    stripe = [(0.60, 0.555), (0.70, 0.615), (0.88, 0.725), (0.885, 0.75), (0.70, 0.645), (0.60, 0.59)]
    for pts in (stripe, mirror_pts(stripe)):
        c.emissive(c.poly(pts), (0.1, 0.85, 1.0), glow_radius=0.012, glow_strength=1.0, core_amt=0.35)
    # cockpit
    cm = c.ellipse(0.5, 0.33, 0.036, 0.095)
    c.shaded(cm, c.vgrad((0.55, 0.95, 1.0), (0.05, 0.25, 0.55), 0.24, 0.42), bevel=0.02, spec=0.9, gloss=30)
    c.add(c.ellipse(0.49, 0.29, 0.010, 0.03), (0.7, 0.7, 0.7))
    # wing tip lights
    for x in (0.925, 0.075):
        c.emissive(c.ellipse(x, 0.79, 0.012, 0.012), (1.0, 0.25, 0.85), glow_radius=0.01, glow_strength=1.5)
    # nozzles
    for cx in (0.645, 0.355, 0.5):
        c.emissive(c.ellipse(cx, 0.915 if cx != 0.5 else 0.915, 0.026, 0.014), (0.3, 0.9, 1.0), glow_radius=0.012, glow_strength=1.4, core_amt=0.7)
    c.outer_glow((0.2, 0.7, 1.0), 0.03, 0.35)
    return c


def scout():
    c = Canvas(128, 128)
    fin = [(0.60, 0.28), (0.93, 0.40), (0.96, 0.62), (0.86, 0.60), (0.64, 0.56)]
    for pts in (fin, mirror_pts(fin)):
        c.shaded(c.poly(pts), c.vgrad((0.95, 0.30, 0.80), (0.40, 0.06, 0.40), 0.28, 0.62), bevel=0.03)
    prong = [(0.54, 0.58), (0.62, 0.62), (0.58, 0.90), (0.53, 0.70)]
    for pts in (prong, mirror_pts(prong)):
        c.shaded(c.poly(pts), (0.55, 0.15, 0.55), bevel=0.02)
    body = c.ellipse(0.5, 0.44, 0.205, 0.23)
    c.shaded(body, c.vgrad((0.55, 0.32, 0.72), (0.14, 0.05, 0.24), 0.22, 0.66), bevel=0.07, spec=0.5)
    c.darken(c.lines([(0.32, 0.36, 0.68, 0.36), (0.5, 0.21, 0.5, 0.33)], 1.0), 0.5)
    c.emissive(c.ellipse(0.5, 0.50, 0.075, 0.065), (1.0, 0.3, 0.85), glow_radius=0.03, glow_strength=1.6, core_amt=0.6)
    for x in (0.90, 0.10):
        c.emissive(c.ellipse(x, 0.5, 0.018, 0.018), (1.0, 0.5, 0.9), glow_radius=0.015)
    c.outer_glow((0.9, 0.2, 0.8), 0.05, 0.35)
    return c


def assault():
    c = Canvas(160, 160)
    wing = [(0.60, 0.20), (0.90, 0.28), (0.975, 0.62), (0.91, 0.67), (0.78, 0.50), (0.61, 0.52)]
    for pts in (wing, mirror_pts(wing)):
        c.shaded(c.poly(pts), c.vgrad((1.0, 0.62, 0.20), (0.50, 0.17, 0.04), 0.2, 0.67), bevel=0.025)
    for cx in (0.82, 0.18):
        c.shaded(c.rect(cx - 0.022, 0.42, cx + 0.022, 0.78), (0.35, 0.33, 0.36), bevel=0.015)
        c.emissive(c.ellipse(cx, 0.78, 0.02, 0.014), (1.0, 0.6, 0.2), glow_radius=0.012)
    hull = sym([(0.5, 0.04), (0.59, 0.09), (0.645, 0.34), (0.605, 0.70), (0.535, 0.95), (0.5, 0.97)])
    c.shaded(c.poly(hull), c.vgrad((0.50, 0.46, 0.50), (0.14, 0.11, 0.14), 0.05, 0.95), bevel=0.04, spec=0.45)
    c.darken(c.lines([(0.42, 0.30, 0.58, 0.30), (0.43, 0.45, 0.57, 0.45), (0.70, 0.33, 0.86, 0.45), (0.30, 0.33, 0.14, 0.45)], 1.2), 0.5)
    c.emissive(c.poly(sym([(0.5, 0.52), (0.53, 0.56), (0.515, 0.72), (0.5, 0.74)])), (1.0, 0.35, 0.10), glow_radius=0.02, glow_strength=1.3)
    c.emissive(c.ellipse(0.5, 0.07, 0.04, 0.02), (1.0, 0.6, 0.25), glow_radius=0.02)
    c.outer_glow((1.0, 0.45, 0.1), 0.05, 0.3)
    return c


def destroyer():
    c = Canvas(224, 224)
    for cx in (0.83, 0.17):
        c.shaded(c.rect(cx - 0.07, 0.26, cx + 0.07, 0.64), c.vgrad((0.42, 0.40, 0.70), (0.14, 0.12, 0.30), 0.26, 0.64), bevel=0.03)
        c.shaded(c.rect(cx - 0.02, 0.55, cx + 0.02, 0.76), (0.30, 0.28, 0.40), bevel=0.012)
    hull = sym([(0.5, 0.08), (0.74, 0.11), (0.90, 0.25), (0.94, 0.48), (0.86, 0.70), (0.70, 0.79), (0.60, 0.88), (0.5, 0.90)])
    c.shaded(c.poly(hull), c.vgrad((0.50, 0.46, 0.85), (0.12, 0.10, 0.28), 0.08, 0.9), bevel=0.05, spec=0.35)
    plate = sym([(0.5, 0.14), (0.70, 0.17), (0.80, 0.30), (0.78, 0.50), (0.64, 0.60), (0.5, 0.62)])
    c.shaded(c.poly(plate), c.vgrad((0.60, 0.58, 0.90), (0.25, 0.22, 0.48), 0.14, 0.62), bevel=0.03, spec=0.5)
    c.darken(c.lines([(0.5, 0.14, 0.5, 0.62), (0.32, 0.30, 0.68, 0.30), (0.30, 0.45, 0.70, 0.45),
                      (0.86, 0.50, 0.76, 0.66), (0.14, 0.50, 0.24, 0.66)], 1.3), 0.5)
    c.shaded(c.rect(0.455, 0.60, 0.545, 0.97), c.vgrad((0.35, 0.32, 0.45), (0.12, 0.10, 0.16), 0.6, 0.97), bevel=0.02)
    c.emissive(c.rect(0.47, 0.93, 0.53, 0.965), (0.75, 0.35, 1.0), glow_radius=0.02, glow_strength=1.4)
    c.emissive(c.ellipse(0.5, 0.40, 0.06, 0.06), (0.70, 0.35, 1.0), glow_radius=0.035, glow_strength=1.5, core_amt=0.55)
    for i in range(4):
        y = 0.20 + i * 0.075
        for x in (0.88 - i * 0.005, 0.12 + i * 0.005):
            c.emissive(c.rect(x - 0.012, y, x + 0.012, y + 0.03), (0.6, 0.4, 1.0), glow_radius=0.01, glow_strength=1.0)
    c.outer_glow((0.5, 0.3, 1.0), 0.05, 0.3)
    return c


def kamikaze():
    c = Canvas(128, 128)
    spikes = sym([(0.5, 0.06), (0.56, 0.30), (0.72, 0.10), (0.64, 0.40), (0.95, 0.50), (0.64, 0.60), (0.58, 0.82), (0.5, 0.98)])
    c.shaded(c.poly(spikes), c.vgrad((1.0, 0.25, 0.22), (0.35, 0.02, 0.05), 0.06, 0.98), bevel=0.04, spec=0.5)
    inner = sym([(0.5, 0.30), (0.58, 0.45), (0.58, 0.58), (0.5, 0.75)])
    c.shaded(c.poly(inner), (0.25, 0.04, 0.06), bevel=0.03)
    c.emissive(c.ellipse(0.5, 0.52, 0.065, 0.085), (1.0, 0.85, 0.2), glow_radius=0.04, glow_strength=1.8, core_amt=0.7)
    c.outer_glow((1.0, 0.2, 0.1), 0.05, 0.35)
    return c


def elite():
    c = Canvas(192, 192)
    cres = sym([(0.5, 0.32), (0.68, 0.18), (0.90, 0.07), (0.985, 0.30), (0.88, 0.55), (0.72, 0.70), (0.585, 0.86), (0.5, 0.78)])
    c.shaded(c.poly(cres), c.vgrad((1.0, 0.88, 0.45), (0.45, 0.30, 0.06), 0.07, 0.86), bevel=0.04, spec=0.6, gloss=24)
    c.shaded(c.poly(sym([(0.5, 0.40), (0.55, 0.50), (0.53, 0.97), (0.5, 0.99)])), c.vgrad((0.9, 0.78, 0.4), (0.4, 0.3, 0.1), 0.4, 0.99), bevel=0.02)
    tl = [(0.62, 0.30, 0.90, 0.14), (0.62, 0.44, 0.88, 0.40), (0.60, 0.56, 0.75, 0.62)]
    tl += [(1 - a, b, 1 - c_, d) for (a, b, c_, d) in tl]
    c.emissive(c.lines(tl, 1.6), (0.15, 1.0, 0.85), glow_radius=0.012, glow_strength=1.2, core_amt=0.4)
    c.emissive(c.ellipse(0.5, 0.50, 0.07, 0.07), (0.2, 1.0, 0.9), glow_radius=0.04, glow_strength=1.7, core_amt=0.6)
    c.outer_glow((1.0, 0.8, 0.3), 0.05, 0.35)
    return c


def asteroid(seed, size=128):
    rng = np.random.default_rng(seed)
    c = Canvas(size, size)
    n = 22
    ang = np.linspace(0, 2 * math.pi, n, endpoint=False)
    r = 0.38 + rng.uniform(-0.06, 0.05, n)
    r = ndimage.gaussian_filter1d(r, 1.2, mode="wrap")
    pts = [(0.5 + math.cos(a) * rr, 0.5 + math.sin(a) * rr) for a, rr in zip(ang, r)]
    m = c.poly(pts)
    noise = ndimage.gaussian_filter(rng.standard_normal((c.H, c.W)), 6 * SS / 4)
    noise = (noise - noise.min()) / (noise.max() - noise.min())
    base = np.dstack([0.42 + 0.2 * noise, 0.36 + 0.16 * noise, 0.33 + 0.12 * noise])
    c.shaded(m, base, bevel=0.12, ambient=0.25, diffuse=0.95, spec=0.15)
    for _ in range(6):
        cx, cy = rng.uniform(0.3, 0.7, 2)
        rr = rng.uniform(0.03, 0.08)
        c.darken(c.ellipse(cx, cy, rr, rr) * m, 0.35)
        c.add(c.ellipse(cx + rr * 0.25, cy + rr * 0.25, rr * 0.6, rr * 0.6) * m, (0.06, 0.05, 0.04))
    # hot cracks
    c.outer_glow((1.0, 0.5, 0.2), 0.04, 0.18)
    return c


def boss(phase):
    c = Canvas(1024, 576)
    # side turret pods (behind hull)
    for cx in (0.835, 0.165):
        c.shaded(c.rect(cx - 0.012, 0.50, cx + 0.012, 0.80), (0.30, 0.26, 0.36), bevel=0.004)
        c.shaded(c.ellipse(cx, 0.52, 0.065, 0.115), c.vgrad((0.45, 0.35, 0.58), (0.12, 0.08, 0.18), 0.40, 0.64), bevel=0.012, spec=0.5)
        c.emissive(c.ellipse(cx, 0.80, 0.010, 0.016), (1.0, 0.25, 0.7), glow_radius=0.006, glow_strength=1.5)
        c.emissive(c.ellipse(cx, 0.52, 0.022, 0.04), (1.0, 0.2, 0.65) if phase == 1 else (1.0, 0.25, 0.15), glow_radius=0.012, glow_strength=1.5, core_amt=0.5)
    hull = sym([(0.5, 0.05), (0.62, 0.075), (0.75, 0.16), (0.92, 0.22), (0.995, 0.38), (0.965, 0.55), (0.86, 0.62),
                (0.79, 0.78), (0.67, 0.80), (0.605, 0.93), (0.5, 0.985)])
    hm = c.poly(hull)
    c.shaded(hm, c.vgrad((0.36, 0.28, 0.50), (0.07, 0.04, 0.11), 0.05, 0.98), bevel=0.018, spec=0.35)
    # armour plates
    plates = [
        sym([(0.5, 0.10), (0.60, 0.12), (0.66, 0.30), (0.60, 0.55), (0.5, 0.58)]),
        [(0.70, 0.22), (0.90, 0.27), (0.95, 0.40), (0.86, 0.52), (0.70, 0.46)],
        [(0.67, 0.52), (0.82, 0.58), (0.76, 0.74), (0.66, 0.74)],
    ]
    plates.append(mirror_pts(plates[1]))
    plates.append(mirror_pts(plates[2]))
    for i, p in enumerate(plates):
        if phase == 2 and i in (0, 2, 4):
            continue
        c.shaded(c.poly(p), c.vgrad((0.48, 0.40, 0.66), (0.16, 0.11, 0.25), 0.1, 0.75), bevel=0.01, spec=0.5)
    segs = [(0.5, 0.10, 0.5, 0.58), (0.74, 0.30, 0.92, 0.36), (0.72, 0.40, 0.88, 0.46), (0.68, 0.60, 0.80, 0.64), (0.62, 0.65, 0.56, 0.90)]
    segs += [(1 - a, b, 1 - c_, d) for (a, b, c_, d) in segs]
    c.darken(c.lines(segs, 1.6), 0.5)
    # magenta wing strips
    strip = [(0.70, 0.18), (0.93, 0.235), (0.94, 0.255), (0.70, 0.205)]
    for p in (strip, mirror_pts(strip)):
        c.emissive(c.poly(p), (1.0, 0.25, 0.75), glow_radius=0.006, glow_strength=1.2, core_amt=0.35)
    # window lights
    for i in range(7):
        x = 0.70 + i * 0.03
        for xx in (x, 1 - x):
            c.emissive(c.rect(xx - 0.006, 0.48 + i * 0.008, xx + 0.006, 0.50 + i * 0.008), (0.85, 0.4, 1.0), glow_radius=0.004, glow_strength=1.0)
    # core
    if phase == 1:
        c.shaded(c.ellipse(0.5, 0.44, 0.085, 0.17), c.vgrad((0.40, 0.32, 0.55), (0.10, 0.06, 0.16), 0.28, 0.6), bevel=0.02, spec=0.6)
        for k in range(5):
            y = 0.33 + k * 0.045
            c.emissive(c.rect(0.47, y, 0.53, y + 0.012), (0.95, 0.3, 1.0), glow_radius=0.006, glow_strength=1.3)
    else:
        c.emissive(c.ellipse(0.5, 0.44, 0.075, 0.15), (1.0, 0.22, 0.12), glow_radius=0.03, glow_strength=1.6, core_amt=0.45)
        c.emissive(c.ellipse(0.5, 0.44, 0.03, 0.06), (1.0, 0.85, 0.5), glow_radius=0.02, glow_strength=1.5, core_amt=0.8)
        # cracks
        rng = np.random.default_rng(7)
        cracks = []
        for _ in range(14):
            x, y = rng.uniform(0.25, 0.75), rng.uniform(0.15, 0.75)
            for _ in range(3):
                nx, ny = x + rng.uniform(-0.05, 0.05), y + rng.uniform(-0.06, 0.06)
                cracks.append((x, y, nx, ny))
                x, y = nx, ny
        c.emissive(c.lines(cracks, 1.4) * hm, (1.0, 0.35, 0.1), glow_radius=0.004, glow_strength=1.2, core_amt=0.3)
    # muzzle under the core
    c.shaded(c.rect(0.48, 0.78, 0.52, 0.95), (0.25, 0.2, 0.3), bevel=0.004)
    c.emissive(c.ellipse(0.5, 0.95, 0.018, 0.022), (1.0, 0.3, 0.8), glow_radius=0.01, glow_strength=1.5)
    c.outer_glow((0.8, 0.2, 1.0) if phase == 1 else (1.0, 0.25, 0.2), 0.02, 0.35)
    return c


# ---------------------------------------------------------------------------
# Projectiles / particles (analytic)
# ---------------------------------------------------------------------------
def analytic(w, h, fn):
    yy, xx = np.mgrid[0:h, 0:w]
    x = (xx + 0.5) / w * 2 - 1
    y = (yy + 0.5) / h * 2 - 1
    rgb, a = fn(x, y)
    return rgb, a


def capsule_bolt(w, h, core, glow, path):
    def fn(x, y):
        dy = np.clip(np.abs(y) - 0.55, 0, None)
        d = np.sqrt((x * 1.0) ** 2 + (dy * (h / w)) ** 2 * 0.25)
        corev = np.exp(-(d / 0.22) ** 2)
        glowv = np.exp(-(d / 0.6) ** 2) * (1 - np.clip(np.abs(y), 0, 1) ** 4)
        a = np.clip(corev + glowv * 0.85, 0, 1)
        rgb = (np.array(core) * corev[..., None] + np.array(glow) * glowv[..., None] * 0.85) / np.maximum(a[..., None], 1e-4)
        return rgb, a
    save_rgba(*analytic(w, h, fn), path)


def orb(size, core, ring, path, core_r=0.28, glow_r=0.75):
    def fn(x, y):
        d = np.sqrt(x * x + y * y)
        corev = np.clip(1 - (d / core_r) ** 3, 0, 1)
        ringv = np.exp(-((d - core_r * 1.25) / 0.2) ** 2)
        glowv = np.exp(-(d / glow_r) ** 2) * np.clip(1 - d, 0, 1)
        a = np.clip(corev + ringv * 0.9 + glowv * 0.6, 0, 1)
        rgb = (np.array(core) * corev[..., None] + np.array(ring) * (ringv * 0.9 + glowv * 0.6)[..., None]) / np.maximum(a[..., None], 1e-4)
        return np.clip(rgb, 0, 1), a
    save_rgba(*analytic(size, size, fn), path)


def beam(path, core, glow, w=64, h=64):
    def fn(x, y):
        corev = np.exp(-(x / 0.16) ** 2)
        glowv = np.exp(-(x / 0.55) ** 2) * (1 - np.abs(x))
        a = np.clip(corev + glowv * 0.8, 0, 1)
        rgb = (np.array(core) * corev[..., None] + np.array(glow) * glowv[..., None] * 0.8) / np.maximum(a[..., None], 1e-4)
        return np.clip(rgb, 0, 1), a
    save_rgba(*analytic(w, h, fn), path)


def particle_textures():
    white = (1, 1, 1)
    save_rgba(*analytic(64, 64, lambda x, y: (np.ones(x.shape + (3,)), np.clip(np.exp(-((x * x + y * y) / 0.18)) * np.clip(1 - np.sqrt(x * x + y * y), 0, 1) * 1.1, 0, 1))), out("Particles", "soft"))
    save_rgba(*analytic(128, 128, lambda x, y: (np.ones(x.shape + (3,)), np.clip((1 / (1 + 22 * (x * x + y * y)) - 0.045) * np.clip(1 - np.sqrt(x * x + y * y), 0, 1) * 1.05, 0, 1))), out("Particles", "glow"))
    save_rgba(*analytic(16, 64, lambda x, y: (np.ones(x.shape + (3,)), np.clip(np.exp(-(x / 0.35) ** 2) * (1 - np.abs(y)) ** 1.5, 0, 1))), out("Particles", "spark"))
    save_rgba(*analytic(128, 128, lambda x, y: (np.ones(x.shape + (3,)), np.clip(np.exp(-((np.sqrt(x * x + y * y) - 0.82) / 0.07) ** 2), 0, 1))), out("Particles", "ring"))

    def flare(x, y):
        d = np.sqrt(x * x + y * y)
        star = np.exp(-(np.abs(x) / 0.05)) * np.exp(-np.abs(y) * 2.5) + np.exp(-(np.abs(y) / 0.05)) * np.exp(-np.abs(x) * 2.5)
        core = np.exp(-(d / 0.12) ** 2)
        a = np.clip((star * 0.8 + core) * np.clip(1 - d, 0, 1), 0, 1)
        return np.ones(x.shape + (3,)), a
    save_rgba(*analytic(128, 128, flare), out("Particles", "flare"))

    rng = np.random.default_rng(3)
    n = ndimage.gaussian_filter(rng.standard_normal((128, 128)), 5)
    n = (n - n.min()) / (n.max() - n.min())

    def smoke(x, y):
        d = np.sqrt(x * x + y * y)
        a = np.clip((1 - d) * 1.3, 0, 1) ** 1.5 * (0.45 + 0.8 * n)
        return np.ones(x.shape + (3,)), np.clip(a, 0, 1)
    save_rgba(*analytic(128, 128, smoke), out("Particles", "smoke"))

    c = Canvas(32, 32)
    c.over(c.poly([(0.5, 0.05), (0.9, 0.7), (0.55, 0.95), (0.15, 0.6)]), (1, 1, 1))
    c.result(out("Particles", "shard"))

    # telegraph line (horizontal profile, stretched vertically in game)
    save_rgba(*analytic(32, 32, lambda x, y: (np.ones(x.shape + (3,)), np.clip(np.exp(-(x / 0.3) ** 2), 0, 1))), out("Particles", "line"))

    # afterimage-ready white circle
    save_rgba(*analytic(64, 64, lambda x, y: (np.ones(x.shape + (3,)), np.clip((1 - np.sqrt(x * x + y * y)) * 30, 0, 1))), out("Particles", "disc"))


def projectiles():
    capsule_bolt(24, 72, (1, 1, 1), (0.15, 0.85, 1.0), out("Sprites", "bolt_player"))
    capsule_bolt(24, 60, (1, 0.95, 1), (0.65, 0.35, 1.0), out("Sprites", "bolt_spread"))
    capsule_bolt(20, 56, (1, 0.95, 0.85), (1.0, 0.35, 0.10), out("Sprites", "bolt_enemy"))
    orb(48, (1, 0.97, 0.9), (1.0, 0.45, 0.1), out("Sprites", "orb_orange"))
    orb(48, (1, 0.92, 1.0), (1.0, 0.2, 0.75), out("Sprites", "orb_magenta"))
    orb(72, (1, 0.9, 1.0), (0.7, 0.25, 1.0), out("Sprites", "orb_violet"))
    orb(48, (1, 1.0, 0.9), (1.0, 0.85, 0.2), out("Sprites", "orb_gold"))
    beam(out("Sprites", "beam_player"), (1, 1, 1), (0.2, 0.8, 1.0))
    beam(out("Sprites", "beam_boss"), (1, 0.95, 0.95), (1.0, 0.15, 0.35))


# ---------------------------------------------------------------------------
# Power-ups, shield
# ---------------------------------------------------------------------------
def hexagon(cx, cy, r, rot=0.0):
    return [(cx + r * math.cos(rot + i * math.pi / 3), cy + r * math.sin(rot + i * math.pi / 3)) for i in range(6)]


def powerup(name, color, icon):
    c = Canvas(112, 112)
    col = np.array(color)
    outer = c.poly(hexagon(0.5, 0.5, 0.40, math.pi / 6))
    inner = c.poly(hexagon(0.5, 0.5, 0.33, math.pi / 6))
    c.glow_from(outer, col, 0.06, 0.9)
    c.over(outer, col * 0.9 + 0.1)
    c.over(inner, c.radial(col * 0.35, (0.02, 0.03, 0.08), 0.5, 0.42, 0.36))
    c.add(c.poly(hexagon(0.5, 0.5, 0.40, math.pi / 6)) * (c.Y < 0.35) * (1 - inner), (0.25, 0.25, 0.25))
    icon(c, col)
    c.result(out("Sprites", "pu_" + name))


def icon_spread(c, col):
    segs = [(0.5, 0.68, 0.5, 0.32), (0.5, 0.68, 0.34, 0.36), (0.5, 0.68, 0.66, 0.36)]
    c.emissive(c.lines(segs, 3.2), col, glow_radius=0.03, glow_strength=1.0, core_amt=0.7)


def icon_laser(c, col):
    c.emissive(c.rect(0.46, 0.27, 0.54, 0.73), col, glow_radius=0.04, glow_strength=1.2, core_amt=0.7)
    c.emissive(c.ellipse(0.5, 0.72, 0.08, 0.04), col, glow_radius=0.03, core_amt=0.6)


def icon_overdrive(c, col):
    bolt = [(0.56, 0.24), (0.36, 0.53), (0.49, 0.53), (0.43, 0.77), (0.65, 0.45), (0.52, 0.45), (0.58, 0.24)]
    c.emissive(c.poly(bolt), col, glow_radius=0.03, glow_strength=1.1, core_amt=0.7)


def icon_shield(c, col):
    sh = sym([(0.5, 0.25), (0.66, 0.31), (0.65, 0.52), (0.58, 0.68), (0.5, 0.76)])
    m = c.poly(sh)
    c.emissive(m, col, glow_radius=0.03, glow_strength=1.0, core_amt=0.45)
    c.darken(c.poly(sym([(0.5, 0.33), (0.6, 0.37), (0.59, 0.52), (0.5, 0.66)])), 0.55)


def icon_repair(c, col):
    m = np.clip(c.rect(0.44, 0.28, 0.56, 0.72) + c.rect(0.28, 0.44, 0.72, 0.56), 0, 1)
    c.emissive(m, col, glow_radius=0.03, glow_strength=1.1, core_amt=0.7)


def icon_bomb(c, col):
    c.emissive(c.ellipse(0.5, 0.5, 0.13, 0.13), col, glow_radius=0.04, glow_strength=1.2, core_amt=0.7)
    ring = np.clip(c.ellipse(0.5, 0.5, 0.22, 0.22) - c.ellipse(0.5, 0.5, 0.18, 0.18), 0, 1)
    c.emissive(ring, col, glow_radius=0.02, core_amt=0.5)


def shield_bubble():
    def fn(x, y):
        d = np.sqrt(x * x + y * y)
        # hex grid pattern
        q = x * 9
        r = y * 9
        hexv = np.abs(np.sin(q * 1.0) * np.sin(r * 0.866 + q * 0.5) * np.sin(r * 0.866 - q * 0.5))
        lines = np.clip(1 - hexv * 6, 0, 1)
        fres = np.clip(d, 0, 1) ** 3
        rim = np.exp(-((d - 0.92) / 0.05) ** 2)
        inside = (d < 0.97).astype(float) * np.clip((0.97 - d) * 40, 0, 1)
        a = np.clip((fres * 0.45 + lines * 0.18 * fres + 0.04) * inside + rim, 0, 1)
        rgb = np.ones(x.shape + (3,)) * np.array([0.55, 1.0, 0.95])
        rgb = rgb * (1 - rim[..., None] * 0.3) + rim[..., None] * 0.3
        return rgb, a
    save_rgba(*analytic(256, 256, fn), out("Sprites", "shield"))


def engine_flame():
    def fn(x, y):
        # flame pointing down (y>0)
        t = (y + 1) / 2  # 0 top .. 1 bottom
        width = 0.55 * (1 - t) ** 0.7 + 0.02
        core = np.exp(-(x / (width * 0.45)) ** 2) * np.clip(1 - t * 1.3, 0, 1)
        glow = np.exp(-(x / width) ** 2) * np.clip(1 - t, 0, 1) ** 1.2
        a = np.clip(core + glow * 0.8, 0, 1)
        rgb = (np.array([1, 1, 1]) * core[..., None] + np.array([0.3, 0.75, 1.0]) * glow[..., None] * 0.8) / np.maximum(a[..., None], 1e-4)
        return np.clip(rgb, 0, 1), a
    save_rgba(*analytic(48, 128, fn), out("Sprites", "flame"))


# ---------------------------------------------------------------------------
# UI
# ---------------------------------------------------------------------------
def ui():
    # 9-slice panel with chamfered corners
    s = 96
    c = Canvas(s, s)
    ch = 0.17
    outer = [(ch, 0.0), (1 - ch, 0.0), (1, ch), (1, 1 - ch), (1 - ch, 1), (ch, 1), (0, 1 - ch), (0, ch)]
    b = 2.5 / s
    inner = [(ch + b * 0.4, b), (1 - ch - b * 0.4, b), (1 - b, ch + b * 0.4), (1 - b, 1 - ch - b * 0.4), (1 - ch - b * 0.4, 1 - b), (ch + b * 0.4, 1 - b), (b, 1 - ch - b * 0.4), (b, ch + b * 0.4)]
    om, im = c.poly(outer), c.poly(inner)
    c.over(om, (0.55, 0.9, 1.0))
    c.over(im, c.vgrad((0.05, 0.09, 0.18), (0.015, 0.025, 0.06)))
    c.A = c.A * np.where(im > 0.5, 0.86, 1.0)
    c.result(out("UI", "panel"))

    c = Canvas(s, s)
    c.over(om, (1, 1, 1))
    c.over(im, c.vgrad((0.30, 0.30, 0.30), (0.12, 0.12, 0.12)))
    c.A = c.A * np.where(im > 0.5, 0.55, 1.0)
    c.result(out("UI", "button"))

    c = Canvas(64, 64)
    c.over(c.poly(outer), (1, 1, 1))
    c.result(out("UI", "solid"))

    # horizontal fade for banners
    def fade(x, y):
        a = np.clip(1 - np.abs(x), 0, 1) ** 0.6 * np.clip(1 - np.abs(y) ** 8, 0, 1)
        return np.ones(x.shape + (3,)), a
    save_rgba(*analytic(256, 32, fade), out("UI", "fade"))

    c = Canvas(32, 32)
    c.over(c.poly([(0.5, 0.05), (0.95, 0.5), (0.5, 0.95), (0.05, 0.5)]), (1, 1, 1))
    c.result(out("UI", "pip"))

    # bar: rounded rectangle 64x16
    c = Canvas(64, 16)
    c.over(c.poly([(0.06, 0), (0.94, 0), (1, 0.5), (0.94, 1), (0.06, 1), (0, 0.5)]), (1, 1, 1))
    c.result(out("UI", "bar"))

    # vignette-like scanline overlay
    def scan(x, y):
        yy = (y + 1) / 2 * 4
        a = (np.sin(yy * math.pi) ** 2) * 0.07
        return np.zeros(x.shape + (3,)), a
    save_rgba(*analytic(4, 4, scan), out("UI", "scanline"))


# ---------------------------------------------------------------------------
# Backgrounds (tileable)
# ---------------------------------------------------------------------------
def periodic_noise(n, power, seed):
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(n)
    fx, fy = np.meshgrid(f, f)
    k = np.sqrt(fx * fx + fy * fy)
    k[0, 0] = 1
    spec = (rng.standard_normal((n, n)) + 1j * rng.standard_normal((n, n))) / k ** power
    spec[0, 0] = 0
    v = np.real(np.fft.ifft2(spec))
    v = (v - v.min()) / (v.max() - v.min())
    return v


def nebula():
    n = 1024
    a = periodic_noise(n, 1.55, 11)
    b = periodic_noise(n, 1.35, 12)
    d = periodic_noise(n, 1.8, 13)
    w = periodic_noise(n, 1.1, 14)

    def s(v, lo, hi):
        return np.clip((v - lo) / (hi - lo), 0, 1) ** 2

    base = np.array([0.008, 0.010, 0.028])
    violet = np.array([0.30, 0.07, 0.42])
    blue = np.array([0.03, 0.14, 0.40])
    magenta = np.array([0.45, 0.06, 0.30])
    cyan = np.array([0.02, 0.30, 0.38])
    rgb = (base
           + violet * s(a, 0.45, 0.95)[..., None] * 0.9
           + blue * s(b, 0.40, 0.90)[..., None] * 0.9
           + magenta * (s(a, 0.62, 1.0) * s(w, 0.5, 1.0))[..., None] * 0.9
           + cyan * (s(b, 0.6, 1.0) * s(w, 0.45, 0.9))[..., None] * 0.6)
    dust = s(d, 0.55, 0.95)
    rgb *= (1 - 0.55 * dust)[..., None]
    rgb = np.clip(rgb * 0.85, 0, 1)
    save_rgba(rgb, np.ones((n, n)), out("Background", "nebula_base"))

    e = periodic_noise(n, 1.25, 21)
    f = periodic_noise(n, 1.6, 22)
    m = s(e, 0.55, 1.0) * s(f, 0.4, 0.9)
    col = np.dstack([0.35 + 0.65 * f, 0.25 + 0.3 * e, 0.9 - 0.3 * f])
    save_rgba(col, np.clip(m * 0.9, 0, 1), out("Background", "nebula_wisps"))


def stars(name, count, size_range, bright_range, flare=False, seed=0, n=1024):
    rng = np.random.default_rng(seed)
    img = np.zeros((n, n, 3))
    for _ in range(count):
        x, y = rng.uniform(0, n, 2)
        sz = rng.uniform(*size_range)
        br = rng.uniform(*bright_range) ** 1.5
        temp = rng.uniform()
        col = np.array([0.75, 0.85, 1.0]) if temp < 0.55 else (np.array([1.0, 0.9, 0.75]) if temp < 0.8 else np.array([0.9, 0.7, 1.0]))
        r = int(math.ceil(sz * (8 if flare else 4))) + 2
        yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
        dx = xx - (x - math.floor(x))
        dy = yy - (y - math.floor(y))
        d2 = dx * dx + dy * dy
        k = np.exp(-d2 / (2 * (sz * 0.6) ** 2)) + 0.25 * np.exp(-d2 / (2 * (sz * 2.0) ** 2))
        if flare:
            k += 0.5 * np.exp(-np.abs(dx) / (sz * 0.35)) * np.exp(-np.abs(dy) / (sz * 4)) + 0.5 * np.exp(-np.abs(dy) / (sz * 0.35)) * np.exp(-np.abs(dx) / (sz * 4))
        ix = (np.arange(-r, r + 1) + int(math.floor(x))) % n
        iy = (np.arange(-r, r + 1) + int(math.floor(y))) % n
        img[np.ix_(iy, ix)] += k[..., None] * col * br
    a = np.clip(img.max(axis=2), 0, 1)
    rgb = np.where(a[..., None] > 1e-4, img / np.maximum(img.max(axis=2, keepdims=True), 1e-4), 0)
    save_rgba(rgb, a, out("Background", name))


def planet(name, size, palette, bands, seed, rim, ring=False):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:size, 0:size]
    x = (xx + 0.5) / size * 2 - 1
    y = (yy + 0.5) / size * 2 - 1
    R = 0.78
    d = np.sqrt(x * x + y * y) / R
    inside = d < 1
    z = np.sqrt(np.clip(1 - d * d, 0, 1))
    nx, ny = x / R, y / R
    turb = ndimage.gaussian_filter(rng.standard_normal((size, size)), size / 60)
    turb = turb / np.abs(turb).max()
    if bands:
        lat = ny + turb * 0.08 + 0.04 * np.sin(nx * 6 + ny * 3)
        t = 0.5 + 0.5 * np.sin(lat * 16) * 0.6 + 0.25 * np.sin(lat * 37 + 1.3)
    else:
        t = 0.5 + turb * 0.6
        for _ in range(16):
            cx, cy, cr = rng.uniform(-0.7, 0.7), rng.uniform(-0.7, 0.7), rng.uniform(0.04, 0.16)
            cd = np.sqrt((nx - cx) ** 2 + (ny - cy) ** 2) / cr
            t -= 0.35 * np.exp(-((cd - 1) / 0.25) ** 2) * 0.5 - 0.25 * (cd < 1)
    t = np.clip(t, 0, 1)
    p0, p1, p2 = (np.array(c) for c in palette)
    col = np.where((t < 0.5)[..., None], p0 * (1 - t[..., None] * 2) + p1 * t[..., None] * 2, p1 * (2 - t[..., None] * 2) + p2 * (t[..., None] * 2 - 1))
    L = np.array([-0.55, -0.45, 0.70])
    L /= np.linalg.norm(L)
    ndl = np.clip(nx * L[0] + ny * L[1] + z * L[2], 0, 1)
    shade = 0.06 + 1.05 * ndl ** 0.9
    rgb = col * shade[..., None]
    rimv = np.exp(-((d - 1.0) / 0.06) ** 2) * np.clip(0.3 + 0.9 * (1 - (nx * -L[0] + ny * -L[1])), 0.2, 1.3)
    rgb = rgb * inside[..., None] + np.array(rim) * rimv[..., None] * 0.9
    a = np.clip(inside * 1.0 + rimv * 0.85, 0, 1)
    edge = np.clip((1 - d) * size * 0.5, 0, 1)
    a = np.maximum(a * np.where(inside, edge, 1), rimv * 0.85 * (~inside))
    rgb = np.where(a[..., None] > 1e-4, rgb / np.maximum(a[..., None], 1e-4) * np.minimum(a[..., None], 1), 0)
    save_rgba(np.clip(rgb, 0, 1), a, out("Background", name))


def main():
    print("Generating STARFALL art into", os.path.abspath(ROOT))
    player_ship().result(out("Sprites", "player"))
    scout().result(out("Sprites", "enemy_scout"))
    assault().result(out("Sprites", "enemy_assault"))
    destroyer().result(out("Sprites", "enemy_destroyer"))
    kamikaze().result(out("Sprites", "enemy_kamikaze"))
    elite().result(out("Sprites", "enemy_elite"))
    asteroid(5).result(out("Sprites", "asteroid_a"))
    asteroid(9, 96).result(out("Sprites", "asteroid_b"))
    boss(1).result(out("Sprites", "boss_phase1"))
    boss(2).result(out("Sprites", "boss_phase2"))
    projectiles()
    particle_textures()
    engine_flame()
    shield_bubble()
    powerup("spread", (0.70, 0.40, 1.0), icon_spread)
    powerup("laser", (0.15, 0.85, 1.0), icon_laser)
    powerup("overdrive", (1.0, 0.60, 0.15), icon_overdrive)
    powerup("shield", (0.25, 1.0, 0.70), icon_shield)
    powerup("repair", (1.0, 0.30, 0.50), icon_repair)
    powerup("nova", (1.0, 0.95, 0.4), icon_bomb)
    ui()
    nebula()
    stars("stars_far", 2600, (0.5, 0.9), (0.25, 0.7), seed=31)
    stars("stars_mid", 420, (0.8, 1.4), (0.45, 0.95), seed=32)
    stars("stars_near", 70, (1.0, 1.8), (0.7, 1.0), flare=True, seed=33)
    planet("planet_gas", 512, [(0.05, 0.12, 0.35), (0.25, 0.55, 0.75), (0.75, 0.85, 0.95)], True, 41, (0.4, 0.8, 1.0))
    planet("planet_moon", 256, [(0.25, 0.10, 0.12), (0.65, 0.35, 0.25), (0.95, 0.75, 0.55)], False, 42, (1.0, 0.6, 0.4))
    print("done")


# ---------------------------------------------------------------------------
# Extra content: city, shield grid, accessibility bullets, upgrade icons
# ---------------------------------------------------------------------------
def city():
    w, h = 2048, 256
    rng = np.random.default_rng(77)
    rgb = np.zeros((h, w, 3))
    a = np.zeros((h, w))
    x = 0
    layers = [(0.55, (0.05, 0.05, 0.12), 0.45), (1.0, (0.09, 0.08, 0.18), 1.0)]
    for depth, base, light in layers:
        x = 0
        while x < w:
            bw = int(rng.integers(40, 130))
            bh = int(rng.integers(50, 210) * depth + 20)
            x1 = min(w, x + bw)
            y0 = h - bh
            grad = np.linspace(1.3, 0.6, bh)[:, None, None]
            rgb[y0:h, x:x1] = np.array(base) * grad
            a[y0:h, x:x1] = 1.0
            # rim light on the roof
            rgb[y0:y0 + 2, x:x1] = np.array([0.3, 0.8, 1.0]) * 0.8 * light
            # windows
            for wy in range(y0 + 8, h - 6, 9):
                for wx in range(x + 5, x1 - 5, 8):
                    if rng.uniform() < 0.42 * light:
                        c = [np.array([1.0, 0.85, 0.5]), np.array([0.4, 0.9, 1.0]), np.array([1.0, 0.4, 0.85])][int(rng.integers(0, 3))]
                        rgb[wy:wy + 4, wx:wx + 3] = c * rng.uniform(0.5, 1.0) * light
            if rng.uniform() < 0.3 and bh > 120:
                ax = (x + x1) // 2
                rgb[y0 - 26:y0, ax:ax + 2] = 0.15
                a[y0 - 26:y0, ax:ax + 2] = 1
                rgb[y0 - 29:y0 - 25, ax - 1:ax + 3] = [1, 0.2, 0.2]
                a[y0 - 29:y0 - 25, ax - 1:ax + 3] = 1
            if rng.uniform() < 0.18:
                sy = int(rng.integers(y0 + 15, h - 20))
                col = [np.array([1.0, 0.3, 0.8]), np.array([0.3, 0.9, 1.0])][int(rng.integers(0, 2))]
                rgb[sy:sy + 5, x + 6:x1 - 6] = col
            x = x1 + int(rng.integers(0, 12))
    # make horizontally tileable by blending the ends
    blend = 64
    for i in range(blend):
        t = i / blend
        rgb[:, i] = rgb[:, i] * t + rgb[:, w - blend + i] * (1 - t)
        a[:, i] = a[:, i] * t + a[:, w - blend + i] * (1 - t)
    glow = ndimage.gaussian_filter(a, 6) * 0.35
    rgb = np.where(a[..., None] > 0.01, rgb, np.array([0.2, 0.6, 1.0]))
    a = np.clip(np.maximum(a, glow), 0, 1)
    save_rgba(rgb, a, out("Background", "city"))


def grid_segment():
    w, h = 256, 64
    yy, xx = np.mgrid[0:h, 0:w]
    x = xx / w
    y = yy / h
    q = x * 18
    r = y * 4.5
    hexv = np.abs(np.sin(q * np.pi) * np.sin((r + q * 0.5) * np.pi * 0.866) * np.sin((r - q * 0.5) * np.pi * 0.866))
    lines = np.clip(1 - hexv * 5, 0, 1)
    edge = np.exp(-((y - 0.18) / 0.06) ** 2)
    fall = np.clip(1 - y, 0, 1) ** 1.5
    side = np.clip(np.minimum(x, 1 - x) * 25, 0, 1)
    a = np.clip((lines * 0.45 * fall + edge + 0.08 * fall) * side, 0, 1)
    rgb = np.ones((h, w, 3)) * np.array([0.7, 1.0, 1.0])
    save_rgba(rgb, a, out("Sprites", "grid_segment"))


def contrast_bullets():
    def fn(x, y):
        d = np.sqrt(x * x + y * y)
        core = np.clip((0.42 - d) * 20, 0, 1)
        ring = np.clip((0.72 - d) * 20, 0, 1) - core
        outline = np.clip((0.95 - d) * 20, 0, 1) - core - ring
        a = np.clip(core + ring + outline, 0, 1)
        rgb = np.ones(x.shape + (3,))
        rgb = rgb * core[..., None] + np.array([1.0, 0.92, 0.1]) * ring[..., None] + np.array([0.0, 0.0, 0.0]) * outline[..., None]
        rgb = np.where(a[..., None] > 0, rgb / np.maximum(a[..., None], 1e-4), 0)
        return np.clip(rgb, 0, 1), a
    save_rgba(*analytic(48, 48, fn), out("Sprites", "orb_contrast"))
    capsule_bolt(24, 64, (1, 1, 1), (1.0, 0.6, 0.2), out("Sprites", "missile"))


def up_icon(name, color, draw):
    c = Canvas(112, 112)
    col = np.array(color)
    outer = c.poly(hexagon(0.5, 0.5, 0.40, 0))
    inner = c.poly(hexagon(0.5, 0.5, 0.34, 0))
    c.glow_from(outer, col, 0.05, 0.8)
    c.over(outer, col * 0.85 + 0.15)
    c.over(inner, c.radial(col * 0.3, (0.02, 0.03, 0.08), 0.5, 0.4, 0.36))
    draw(c, col)
    c.result(out("Sprites", "up_" + name))


def ic_lines(segs, w=3.0):
    return lambda c, col: c.emissive(c.lines(segs, w), col, glow_radius=0.025, glow_strength=1.0, core_amt=0.7)


def ic_poly(pts):
    return lambda c, col: c.emissive(c.poly(pts), col, glow_radius=0.025, glow_strength=1.0, core_amt=0.7)


def upgrade_icons():
    up_icon("damage", (1.0, 0.35, 0.3), ic_poly([(0.5, 0.24), (0.6, 0.5), (0.53, 0.5), (0.53, 0.76), (0.47, 0.76), (0.47, 0.5), (0.4, 0.5)]))
    up_icon("rate", (1.0, 0.7, 0.2), ic_lines([(0.38, 0.72, 0.38, 0.3), (0.5, 0.72, 0.5, 0.3), (0.62, 0.72, 0.62, 0.3)]))
    up_icon("pierce", (0.4, 0.8, 1.0), ic_lines([(0.5, 0.75, 0.5, 0.25), (0.36, 0.42, 0.64, 0.42), (0.36, 0.58, 0.64, 0.58)]))
    up_icon("missile", (1.0, 0.55, 0.2), ic_lines([(0.35, 0.72, 0.5, 0.45), (0.5, 0.45, 0.62, 0.3), (0.62, 0.3, 0.54, 0.31), (0.62, 0.3, 0.61, 0.38)]))
    up_icon("drone", (0.3, 1.0, 0.9), lambda c, col: (c.emissive(np.clip(c.ellipse(0.5, 0.5, 0.2, 0.2) - c.ellipse(0.5, 0.5, 0.17, 0.17), 0, 1), col, 0.02, 1.0, core_amt=0.5),
                                                       c.emissive(c.ellipse(0.66, 0.38, 0.06, 0.06), col, 0.02, 1.2, core_amt=0.8)))
    up_icon("dash", (0.4, 0.9, 1.0), ic_lines([(0.3, 0.5, 0.7, 0.5), (0.58, 0.38, 0.7, 0.5), (0.58, 0.62, 0.7, 0.5), (0.3, 0.38, 0.45, 0.38), (0.3, 0.62, 0.45, 0.62)]))
    up_icon("hull", (1.0, 0.35, 0.55), ic_poly(sym([(0.5, 0.26), (0.66, 0.32), (0.64, 0.55), (0.5, 0.76)])))
    up_icon("grid", (0.3, 0.95, 1.0), ic_lines([(0.3, 0.42, 0.7, 0.42), (0.3, 0.58, 0.7, 0.58), (0.4, 0.3, 0.4, 0.7), (0.6, 0.3, 0.6, 0.7)], 2.4))
    up_icon("magnet", (0.8, 0.5, 1.0), ic_lines([(0.35, 0.3, 0.35, 0.55), (0.65, 0.3, 0.65, 0.55), (0.35, 0.55, 0.5, 0.72), (0.65, 0.55, 0.5, 0.72)]))
    up_icon("combo", (1.0, 0.85, 0.3), ic_lines([(0.36, 0.36, 0.64, 0.64), (0.36, 0.64, 0.64, 0.36)], 3.4))
    up_icon("city", (0.5, 1.0, 0.6), ic_poly([(0.28, 0.72), (0.28, 0.48), (0.38, 0.48), (0.38, 0.32), (0.5, 0.32), (0.5, 0.42), (0.62, 0.42), (0.62, 0.28), (0.72, 0.28), (0.72, 0.72)]))


def extra():
    colony()
    grid_segment()
    contrast_bullets()
    upgrade_icons()
    powerup("gridcell", (0.3, 0.95, 1.0), lambda c, col: c.emissive(c.lines([(0.32, 0.44, 0.68, 0.44), (0.32, 0.58, 0.68, 0.58), (0.42, 0.32, 0.42, 0.7), (0.58, 0.32, 0.58, 0.7)], 2.6), col, glow_radius=0.025, core_amt=0.7))


if __name__ == "__main__":
    import sys
    if "--extra" in sys.argv:
        extra()
    else:
        main()
        extra()


def colony():
    """Floating asteroid colony: a rocky chunk with the last human city on top (the thing you defend)."""
    W, H = 2560, 400
    rng = np.random.default_rng(91)
    xs = np.arange(W) / W
    # rock silhouette: flat plateau for the city, tapering ends, jagged underside
    plateau = 0.47 + 0.015 * np.sin(xs * 23) + 0.01 * ndimage.gaussian_filter1d(rng.standard_normal(W), 6)
    taper = np.clip(np.minimum(xs, 1 - xs) / 0.09, 0, 1)
    top = plateau + (1 - np.sin(taper * np.pi / 2)) * 0.42
    bottom = 1.05 + 0.08 * ndimage.gaussian_filter1d(rng.standard_normal(W), 20) - 0.25 * (1 - taper) ** 2
    yy = (np.arange(H) / H)[:, None]
    rock = ((yy > top[None, :]) & (yy < bottom[None, :])).astype(float)
    rock = ndimage.gaussian_filter(rock, 0.8)
    n1 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 3)
    n2 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 12)
    n = (n1 / np.abs(n1).max() * 0.5 + n2 / np.abs(n2).max())
    depth = np.clip((yy - top[None, :]) / 0.4, 0, 1)
    base = np.array([0.22, 0.16, 0.24])
    rgb = base[None, None, :] * (0.75 + 0.35 * n[..., None]) * (1.15 - 0.75 * depth[..., None])
    # cyan rim light along the surface
    rim = np.exp(-((yy - top[None, :]) / 0.012) ** 2) * (yy >= top[None, :] - 0.01)
    rgb += rim[..., None] * np.array([0.25, 0.7, 0.9])
    # glowing mine lights / cracks in the rock
    for _ in range(70):
        x = int(rng.integers(40, W - 40))
        y0 = top[x] + rng.uniform(0.1, 0.45)
        y = int(min(H - 3, y0 * H))
        if rock[y, x] < 0.5:
            continue
        c = np.array([1.0, 0.6, 0.25]) if rng.uniform() < 0.6 else np.array([0.3, 0.9, 1.0])
        rr = int(rng.integers(1, 3))
        rgb[y - rr:y + rr + 1, x - rr:x + rr + 1] = c
    a = np.clip(rock, 0, 1)

    # city on the plateau
    x = int(W * 0.08)
    while x < W * 0.92:
        bw = int(rng.integers(28, 90))
        x1 = min(int(W * 0.92), x + bw)
        ground = int(top[(x + x1) // 2] * H) + 4
        bh = int(rng.integers(40, 150) * (0.6 + 0.4 * np.sin(np.pi * (x - W * 0.08) / (W * 0.84))))
        y0 = max(6, ground - bh)
        shade = rng.uniform(0.75, 1.1)
        col = np.array([0.10, 0.10, 0.22]) * shade
        g = np.linspace(1.4, 0.7, max(1, ground - y0))[:, None, None]
        rgb[y0:ground, x:x1] = col * g
        a[y0:ground, x:x1] = 1.0
        rgb[y0:y0 + 2, x:x1] = np.array([0.35, 0.85, 1.0])
        for wy in range(y0 + 6, ground - 4, 7):
            for wx in range(x + 4, x1 - 3, 6):
                if rng.uniform() < 0.45:
                    wc = [np.array([1.0, 0.85, 0.5]), np.array([0.45, 0.9, 1.0]), np.array([1.0, 0.45, 0.85])][int(rng.integers(0, 3))]
                    rgb[wy:wy + 3, wx:wx + 2] = wc * rng.uniform(0.6, 1.0)
        if rng.uniform() < 0.25 and bh > 90:
            ax = (x + x1) // 2
            rgb[y0 - 22:y0, ax:ax + 2] = 0.2
            a[y0 - 22:y0, ax:ax + 2] = 1
            rgb[y0 - 25:y0 - 21, ax - 1:ax + 3] = [1, 0.25, 0.25]
            a[y0 - 25:y0 - 21, ax - 1:ax + 3] = 1
        if rng.uniform() < 0.15:
            sy = int(rng.integers(y0 + 10, max(y0 + 11, ground - 10)))
            rgb[sy:sy + 4, x + 5:x1 - 5] = [np.array([1.0, 0.3, 0.8]), np.array([0.3, 0.9, 1.0])][int(rng.integers(0, 2))]
        x = x1 + int(rng.integers(0, 10))
    # glass domes
    for cx in (0.22, 0.5, 0.78):
        px = int(cx * W)
        r = int(rng.integers(55, 80))
        ground = int(top[px] * H) + 4
        yy2, xx2 = np.mgrid[0:H, 0:W]
        d = np.sqrt((xx2 - px) ** 2 + ((yy2 - ground) * 1.25) ** 2)
        dome = (d < r) & (yy2 < ground)
        edge = dome & (d > r - 3)
        glass = dome & ~edge
        rgb[glass] = rgb[glass] * 0.6 + np.array([0.15, 0.4, 0.6]) * 0.6
        a[glass] = np.maximum(a[glass], 0.85)
        rgb[edge] = np.array([0.5, 0.95, 1.0])
        a[edge] = 1.0
    # soft atmospheric glow above the city
    glow = ndimage.gaussian_filter(a, 10) * 0.35
    rgb = np.where(a[..., None] > 0.01, rgb, np.array([0.25, 0.6, 1.0]))
    a = np.clip(np.maximum(a, glow), 0, 1)
    save_rgba(np.clip(rgb, 0, 1), a, out("Background", "colony"))
