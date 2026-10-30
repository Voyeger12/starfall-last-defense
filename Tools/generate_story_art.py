"""
STARFALL – art for the new-game story intro (Art/Menu, 1024 px).

  story_earth          Earth before the invasion: oceans, continents, clouds, atmosphere rim
  story_earth_burning  the same globe after the Kryth: scorched land, fire fronts, ash clouds
  story_vesta          asteroid Vesta seen from orbit, the lights of HAVEN under the AEGIS dome

Run:  python Tools/generate_story_art.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Menu")
N = 1024
rng = np.random.default_rng(2291)


def value_noise(n, octaves, seed, base=4):
    """Smooth fractal noise in 0..1 (bilinear-upsampled random grids)."""
    r = np.random.default_rng(seed)
    acc = np.zeros((n, n))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        g = base * 2 ** o
        grid = r.random((g + 1, g + 1))
        img = Image.fromarray((grid * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        acc += np.asarray(img, dtype=np.float64) / 255.0 * amp
        total += amp
        amp *= 0.5
    return acc / total


def sphere(n, radius):
    y, x = np.mgrid[0:n, 0:n]
    cx = cy = (n - 1) / 2
    dx, dy = (x - cx) / radius, (y - cy) / radius
    d2 = dx * dx + dy * dy
    inside = d2 <= 1.0
    z = np.sqrt(np.clip(1 - d2, 0, 1))
    # light from the upper left
    lx, ly, lz = -0.55, -0.45, 0.7
    l = np.sqrt(lx * lx + ly * ly + lz * lz)
    shade = np.clip((dx * lx + dy * ly + z * lz) / l, 0, 1)
    return dx, dy, z, d2, inside, shade


def to_image(rgb, alpha):
    arr = np.dstack([np.clip(rgb, 0, 1) * 255, np.clip(alpha, 0, 1) * 255]).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def warp(dx, dy, z, noise):
    """Look up planar noise with a fake spherical squash so features curve around the limb."""
    n = noise.shape[0]
    u = ((dx / (z + 0.6)) * 0.5 + 0.5) * (n - 1)
    v = ((dy / (z + 0.6)) * 0.5 + 0.5) * (n - 1)
    return noise[np.clip(v.astype(int), 0, n - 1), np.clip(u.astype(int), 0, n - 1)]


def earth(burning):
    R = N * 0.40
    dx, dy, z, d2, inside, shade = sphere(N, R)
    land_n = warp(dx, dy, z, value_noise(N, 6, 11))
    cloud_n = warp(dx * 1.1 + 0.2, dy * 1.4, z, value_noise(N, 6, 23, base=6))
    land = land_n > 0.53
    coast = np.abs(land_n - 0.53) < 0.012
    ocean = np.array([0.06, 0.22, 0.45])
    deep = np.array([0.03, 0.10, 0.25])
    green = np.array([0.18, 0.42, 0.22])
    desert = np.array([0.55, 0.47, 0.30])
    rgb = np.zeros((N, N, 3))
    t = np.clip((land_n - 0.3) / 0.25, 0, 1)[..., None]
    rgb[:] = deep * (1 - t) + ocean * t
    dry = np.clip((land_n - 0.6) / 0.15, 0, 1)[..., None]
    land_col = green * (1 - dry) + desert * dry
    rgb = np.where(land[..., None], land_col, rgb)
    if burning:
        # scorched continents, boiling seas, glowing fire fronts along the coasts
        ash = np.array([0.16, 0.12, 0.11])
        sea = np.array([0.10, 0.07, 0.10])
        rgb = np.where(land[..., None], ash + 0.08 * land_n[..., None], sea + 0.05 * land_n[..., None])
        fire_n = warp(dx, dy, z, value_noise(N, 5, 41, base=8))
        fire = np.clip((fire_n - 0.58) / 0.08, 0, 1) * land
        fire = np.maximum(fire, coast * 0.9)
        rgb = rgb + fire[..., None] * np.array([1.0, 0.42, 0.12])
    clouds = np.clip((cloud_n - 0.55) / 0.2, 0, 1)
    cloud_col = np.array([0.30, 0.22, 0.20]) if burning else np.array([0.92, 0.95, 1.0])
    rgb = rgb * (1 - clouds[..., None] * 0.75) + cloud_col * clouds[..., None] * 0.75
    # lighting: day side, a soft terminator, a dim night side
    light = 0.12 + 0.95 * shade
    rgb = rgb * light[..., None]
    if burning:
        # fires glow on the night side too
        rgb = rgb + (1 - shade[..., None]) * fire[..., None] * np.array([0.9, 0.3, 0.08]) * 0.8
    alpha = inside.astype(float)
    # anti-aliased edge
    edge = np.clip((1 - np.sqrt(d2)) * R / 1.5, 0, 1)
    alpha = alpha * edge
    img = to_image(rgb, alpha)
    # atmosphere rim
    rim_col = (255, 110, 60) if burning else (110, 180, 255)
    rim = Image.new("RGBA", (N, N), rim_col + (0,))
    dist = np.sqrt(d2)
    rim_a = np.clip(1 - np.abs(dist - 1.0) / 0.05, 0, 1) * (0.35 + 0.65 * shade.clip(0.2, 1))
    rim_a = np.where(dist > 1.0, np.clip(1 - (dist - 1.0) / 0.06, 0, 1) * 0.8, rim_a * 0.5)
    rim.putalpha(Image.fromarray((rim_a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4)))
    out = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    out.alpha_composite(rim)
    out.alpha_composite(img)
    name = "story_earth_burning" if burning else "story_earth"
    out.save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


def vesta():
    R = N * 0.42
    y, x = np.mgrid[0:N, 0:N]
    cx = cy = (N - 1) / 2
    ang = np.arctan2(y - cy, x - cx)
    lump = 1 + 0.06 * np.sin(ang * 3 + 0.5) + 0.04 * np.sin(ang * 5 + 1.3) + 0.03 * np.sin(ang * 9)
    dist = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / (R * lump)
    inside = dist <= 1
    z = np.sqrt(np.clip(1 - dist ** 2, 0, 1))
    dx, dy = (x - cx) / R, (y - cy) / R
    lx, ly, lz = -0.6, -0.5, 0.62
    l = math.sqrt(lx * lx + ly * ly + lz * lz)
    rock = value_noise(N, 7, 7, base=5)
    # craters: dark bowls with a lit rim
    crater = np.zeros((N, N))
    for _ in range(60):
        px, py = rng.uniform(-0.8, 0.8, 2)
        rr = rng.uniform(0.03, 0.14)
        d = np.sqrt((dx - px) ** 2 + (dy - py) ** 2) / rr
        crater += np.where(d < 1, -(1 - d) * 0.5, 0) + np.where((d > 0.85) & (d < 1.1), 0.15, 0)
    nx_ = dx + crater * 0.15
    ny_ = dy + crater * 0.15
    shade = np.clip((nx_ * lx + ny_ * ly + z * lz) / l, 0, 1)
    base = np.array([0.36, 0.33, 0.31]) * (0.7 + 0.5 * rock[..., None])
    rgb = base * (0.08 + 1.0 * shade[..., None])
    # HAVEN: city lights in a basin on the night side, under a faint dome
    hx, hy, hr = 0.25, 0.32, 0.22
    dd = np.sqrt((dx - hx) ** 2 + ((dy - hy) * 1.6) ** 2) / hr
    lights_n = value_noise(N, 3, 99, base=64)
    lights = (dd < 1) * (lights_n > 0.62) * (1 - dd) * 1.6
    rgb = rgb + lights[..., None] * np.array([1.0, 0.82, 0.45])
    dome = np.clip(1 - np.abs(dd - 1.0) / 0.04, 0, 1) * (dy < hy + 0.02)
    rgb = rgb + dome[..., None] * np.array([0.25, 0.75, 0.85]) * 0.9
    alpha = inside * np.clip((1 - dist) * R / 1.5, 0, 1)
    img = to_image(rgb, alpha)
    glow = Image.new("RGBA", (N, N), (255, 200, 120, 0))
    g = Image.fromarray((np.clip(lights, 0, 1) * 160).astype(np.uint8)).filter(ImageFilter.GaussianBlur(10))
    glow.putalpha(g)
    img.alpha_composite(glow)
    img.save(os.path.join(OUT, "story_vesta.png"))
    print("wrote story_vesta")


if __name__ == "__main__":
    earth(False)
    earth(True)
    vesta()
