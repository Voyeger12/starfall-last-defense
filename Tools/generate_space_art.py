"""
STARFALL – art direction pass for the backdrop.

Replaces the busy neon starfield with a calm, deep space:
  * far fewer stars, clustered by a density field so real dark voids remain
  * a dark, low-saturation nebula (blue/teal with one muted violet cloud)
  * planets with one consistent key light (top-left), crisp limb and a dim rim
  * the asteroid colony in the same restrained palette (fewer, warmer windows,
    no neon signs, no glow halo) so it reads as a place, not a light show

Run:  python Tools/generate_space_art.py
"""
import math

import numpy as np
from scipy import ndimage

from generate_art import out, periodic_noise, save_rgba, planet

BG = np.array([0x0B, 0x12, 0x20]) / 255.0


def smooth(v, lo, hi):
    t = np.clip((v - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def nebula():
    n = 1024
    a = periodic_noise(n, 1.6, 111)
    b = periodic_noise(n, 1.4, 112)
    d = periodic_noise(n, 1.9, 113)
    v = periodic_noise(n, 1.2, 114)
    deep = BG * 0.55
    teal = np.array([0.03, 0.10, 0.14])
    blue = np.array([0.04, 0.07, 0.16])
    violet = np.array([0.10, 0.05, 0.14])
    cloud = smooth(a, 0.5, 0.95)
    rgb = (deep
           + blue * smooth(b, 0.45, 0.9)[..., None]
           + teal * (cloud * smooth(v, 0.4, 0.8))[..., None]
           + violet * (smooth(a, 0.72, 1.0) * smooth(v, 0.55, 0.95))[..., None])
    # dust lanes and voids keep large areas near-black
    rgb *= (1 - 0.6 * smooth(d, 0.5, 0.9))[..., None]
    rgb *= (0.55 + 0.45 * smooth(v, 0.25, 0.7))[..., None]
    save_rgba(np.clip(rgb, 0, 1), np.ones((n, n)), out("Background", "nebula_base"))

    e = periodic_noise(n, 1.3, 121)
    f = periodic_noise(n, 1.7, 122)
    m = smooth(e, 0.62, 1.0) * smooth(f, 0.5, 0.95)
    col = np.dstack([0.55 + 0.2 * f, 0.7 + 0.1 * e, 0.95 + 0 * f])
    save_rgba(col, np.clip(m * 0.6, 0, 1), out("Background", "nebula_wisps"))


def stars(name, count, size_range, bright_range, seed, flare_count=0, n=1024):
    rng = np.random.default_rng(seed)
    density = periodic_noise(n, 1.5, seed + 500)
    density = smooth(density, 0.3, 0.85) ** 1.4
    img = np.zeros((n, n, 3))
    placed = 0
    tries = 0
    while placed < count and tries < count * 40:
        tries += 1
        x, y = rng.uniform(0, n, 2)
        if rng.uniform() > density[int(y), int(x)]:
            continue
        placed += 1
        sz = rng.uniform(*size_range)
        br = rng.uniform(*bright_range) ** 1.8
        temp = rng.uniform()
        col = np.array([0.82, 0.89, 1.0]) if temp < 0.7 else (np.array([1.0, 0.92, 0.8]) if temp < 0.93 else np.array([0.95, 0.85, 0.95]))
        flare = placed <= flare_count
        r = int(math.ceil(sz * (7 if flare else 3.5))) + 2
        yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
        dx = xx - (x - math.floor(x))
        dy = yy - (y - math.floor(y))
        d2 = dx * dx + dy * dy
        k = np.exp(-d2 / (2 * (sz * 0.55) ** 2)) + 0.12 * np.exp(-d2 / (2 * (sz * 1.8) ** 2))
        if flare:
            # very faint diffraction cross on a handful of bright stars only
            k += 0.22 * np.exp(-np.abs(dx) / (sz * 0.3)) * np.exp(-np.abs(dy) / (sz * 3)) \
                 + 0.22 * np.exp(-np.abs(dy) / (sz * 0.3)) * np.exp(-np.abs(dx) / (sz * 3))
            br = max(br, 0.85)
        ix = (np.arange(-r, r + 1) + int(math.floor(x))) % n
        iy = (np.arange(-r, r + 1) + int(math.floor(y))) % n
        img[np.ix_(iy, ix)] += k[..., None] * col * br
    a = np.clip(img.max(axis=2), 0, 1)
    rgb = np.where(a[..., None] > 1e-4, img / np.maximum(img.max(axis=2, keepdims=True), 1e-4), 0)
    save_rgba(rgb, a, out("Background", name))
    print(name, placed, "stars")


def colony():
    """Asteroid colony in the restrained palette (see generate_art.colony for the original)."""
    W, H = 2560, 400
    rng = np.random.default_rng(91)
    xs = np.arange(W) / W
    plateau = 0.47 + 0.015 * np.sin(xs * 23) + 0.01 * ndimage.gaussian_filter1d(rng.standard_normal(W), 6)
    taper = np.clip(np.minimum(xs, 1 - xs) / 0.09, 0, 1)
    top = plateau + (1 - np.sin(taper * np.pi / 2)) * 0.42
    bottom = 1.05 + 0.08 * ndimage.gaussian_filter1d(rng.standard_normal(W), 20) - 0.25 * (1 - taper) ** 2
    yy = (np.arange(H) / H)[:, None]
    rock = ((yy > top[None, :]) & (yy < bottom[None, :])).astype(float)
    rock = ndimage.gaussian_filter(rock, 0.8)
    n1 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 3)
    n2 = ndimage.gaussian_filter(rng.standard_normal((H, W)), 12)
    nz = (n1 / np.abs(n1).max() * 0.5 + n2 / np.abs(n2).max())
    depth = np.clip((yy - top[None, :]) / 0.4, 0, 1)
    base = np.array([0.17, 0.17, 0.20])
    rgb = base[None, None, :] * (0.78 + 0.3 * nz[..., None]) * (1.1 - 0.8 * depth[..., None])
    # key light from the upper left: lit plateau edge, dim teal skylight
    rim = np.exp(-((yy - top[None, :]) / 0.012) ** 2) * (yy >= top[None, :] - 0.01)
    rgb += rim[..., None] * np.array([0.20, 0.34, 0.38])
    for _ in range(30):
        x = int(rng.integers(40, W - 40))
        y = int(min(H - 3, (top[x] + rng.uniform(0.1, 0.45)) * H))
        if rock[y, x] < 0.5:
            continue
        rgb[y - 1:y + 2, x - 1:x + 2] = np.array([0.85, 0.6, 0.32]) * 0.8
    a = np.clip(rock, 0, 1)

    x = int(W * 0.08)
    while x < W * 0.92:
        bw = int(rng.integers(28, 90))
        x1 = min(int(W * 0.92), x + bw)
        ground = int(top[(x + x1) // 2] * H) + 4
        bh = int(rng.integers(40, 150) * (0.6 + 0.4 * np.sin(np.pi * (x - W * 0.08) / (W * 0.84))))
        y0 = max(6, ground - bh)
        shade = rng.uniform(0.8, 1.05)
        col = np.array([0.13, 0.17, 0.23]) * shade
        g = np.linspace(1.3, 0.75, max(1, ground - y0))[:, None, None]
        rgb[y0:ground, x:x1] = col * g
        a[y0:ground, x:x1] = 1.0
        # roofs catch the key light – no neon trim
        rgb[y0:y0 + 2, x:x1] = np.array([0.42, 0.52, 0.58])
        rgb[y0:ground, x:x + 2] *= 1.25
        for wy in range(y0 + 6, ground - 4, 7):
            for wx in range(x + 4, x1 - 3, 6):
                if rng.uniform() < 0.2:
                    wc = np.array([0.95, 0.8, 0.55]) if rng.uniform() < 0.8 else np.array([0.6, 0.85, 0.9])
                    rgb[wy:wy + 3, wx:wx + 2] = wc * rng.uniform(0.45, 0.85)
        if rng.uniform() < 0.25 and bh > 90:
            ax = (x + x1) // 2
            rgb[y0 - 22:y0, ax:ax + 2] = 0.22
            a[y0 - 22:y0, ax:ax + 2] = 1
            rgb[y0 - 24:y0 - 21, ax - 1:ax + 3] = [0.9, 0.35, 0.35]
            a[y0 - 24:y0 - 21, ax - 1:ax + 3] = 1
        x = x1 + int(rng.integers(0, 10))
    for cx in (0.22, 0.5, 0.78):
        px = int(cx * W)
        r = int(rng.integers(55, 80))
        ground = int(top[px] * H) + 4
        yy2, xx2 = np.mgrid[0:H, 0:W]
        d = np.sqrt((xx2 - px) ** 2 + ((yy2 - ground) * 1.25) ** 2)
        dome = (d < r) & (yy2 < ground)
        edge = dome & (d > r - 2)
        glass = dome & ~edge
        rgb[glass] = rgb[glass] * 0.7 + np.array([0.12, 0.22, 0.28]) * 0.5
        a[glass] = np.maximum(a[glass], 0.85)
        rgb[edge] = np.array([0.45, 0.62, 0.68])
        a[edge] = 1.0
    # supersample-style softening so the pixel detail does not shimmer
    rgb = ndimage.gaussian_filter(rgb, (0.6, 0.6, 0))
    rgb = np.where(a[..., None] > 0.01, rgb, BG)
    save_rgba(np.clip(rgb, 0, 1), np.clip(a, 0, 1), out("Background", "colony"))


def main():
    nebula()
    stars("stars_far", 760, (0.5, 0.85), (0.2, 0.6), seed=31)
    stars("stars_mid", 130, (0.75, 1.2), (0.4, 0.85), seed=32)
    stars("stars_near", 16, (1.0, 1.5), (0.7, 1.0), seed=33, flare_count=4)
    # one key light for everything (top-left), crisp limb, dim rim
    planet("planet_gas", 512, [(0.04, 0.07, 0.14), (0.16, 0.28, 0.38), (0.48, 0.58, 0.66)], True, 41, (0.22, 0.38, 0.48))
    planet("planet_moon", 256, [(0.10, 0.08, 0.09), (0.34, 0.27, 0.24), (0.66, 0.56, 0.48)], False, 42, (0.38, 0.30, 0.26))
    colony()
    print("space art done")


if __name__ == "__main__":
    main()
