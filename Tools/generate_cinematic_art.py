"""
STARFALL – texture set for the story cinematic (Assets/_Starfall/Art/Cinematic).

Earth (equirectangular 2048x1024, seamless – rendered as a rotating globe by Starfall/UIPlanet):
  earth_surface, earth_surface_burnt, earth_clouds (alpha), earth_lights (night side), earth_fires
Vesta and debris (lit by Starfall/UILit through normal maps):
  vesta (albedo + alpha), vesta_n (normal), vesta_e (emission: HAVEN's lights and dome rim)
  rock1..rock4 (+ _n), rock_fg1..2 (defocused foreground silhouettes)
Kryth carrier (lit): mothership, mothership_n, mothership_e
Light: sun (soft core), sun_streak (anamorphic line), dust (soft speck)

Everything is procedural (no external assets): noise on the unit sphere for seamless planets,
height fields with craters/fractures for rocks, normals from the height gradient.

Run:  python Tools/generate_cinematic_art.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Cinematic")
os.makedirs(OUT, exist_ok=True)


def save_rgb(arr, name):
    Image.fromarray(np.clip(arr * 255, 0, 255).astype(np.uint8), "RGB").save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


def save_rgba(rgb, a, name):
    img = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)[..., None]])
    Image.fromarray((img * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- sphere noise
W, H = 2048, 1024
lon = (np.arange(W) + 0.5) / W * 2 * np.pi
lat = (0.5 - (np.arange(H) + 0.5) / H) * np.pi
LON, LAT = np.meshgrid(lon, lat)
# same convention as the shader: lon = atan2(x, z), lat = asin(y)
PX = (np.cos(LAT) * np.sin(LON)).astype(np.float32)
PY = np.sin(LAT).astype(np.float32)
PZ = (np.cos(LAT) * np.cos(LON)).astype(np.float32)


def sphere_noise(seed, waves=110, f0=1.6, f1=48.0, stretch=(1, 1, 1), px=PX, py=PY, pz=PZ):
    """Sum of random plane waves on the sphere – seamless, isotropic (or stretched), roughly 1/f spectrum."""
    r = np.random.default_rng(seed)
    acc = np.zeros(px.shape, np.float32)
    total = 0.0
    for k in range(waves):
        f = f0 * (f1 / f0) ** (k / (waves - 1))
        d = r.normal(size=3)
        d /= np.linalg.norm(d)
        d *= np.array(stretch)
        a = 1.0 / f ** 0.72
        acc += a * np.sin(f * (d[0] * px + d[1] * py + d[2] * pz) + r.uniform(0, 2 * np.pi)).astype(np.float32)
        total += a
    return acc / total * 2.2   # roughly -1..1


def earth():
    # domain-warped continents
    wx, wy, wz = sphere_noise(3, 40, 1.5, 6), sphere_noise(4, 40, 1.5, 6), sphere_noise(5, 40, 1.5, 6)
    s = 0.22
    qx, qy, qz = PX + s * wx, PY + s * wy, PZ + s * wz
    land_n = sphere_noise(11, 160, 1.2, 70, px=qx, py=qy, pz=qz)
    sea_level = float(np.quantile(land_n, 0.64))   # about a third of the globe is land
    land = smooth(sea_level - 0.01, sea_level + 0.01, land_n)
    height = np.clip((land_n - sea_level) / (land_n.max() - sea_level), 0, 1)
    absl = np.abs(LAT) / (np.pi / 2)
    dry = sphere_noise(21, 60, 2, 20)
    # biomes: forest → savannah/desert band → mountains → polar ice
    forest = np.array([0.13, 0.30, 0.13])
    grass = np.array([0.33, 0.40, 0.18])
    desert = np.array([0.62, 0.52, 0.34])
    rock = np.array([0.42, 0.37, 0.32])
    snow = np.array([0.92, 0.94, 0.97])
    desert_band = smooth(0.12, 0.25, absl) * (1 - smooth(0.36, 0.48, absl))
    dryness = np.clip(desert_band * 1.2 + dry * 0.5, 0, 1)[..., None]
    col_land = forest * (1 - dryness) + desert * dryness
    col_land = col_land * (1 - smooth(0.0, 0.25, height)[..., None] * 0.4) + grass * smooth(0.0, 0.25, height)[..., None] * 0.4
    col_land = col_land * (1 - smooth(0.45, 0.8, height)[..., None]) + rock * smooth(0.45, 0.8, height)[..., None]
    ice = smooth(0.80, 0.88, absl + dry * 0.05)[..., None]
    col_land = col_land * (1 - ice) + snow * ice
    shallow = smooth(sea_level - 0.12, sea_level, land_n)[..., None]
    deep = np.array([0.02, 0.07, 0.20])
    sea = np.array([0.04, 0.17, 0.38])
    coast = np.array([0.07, 0.30, 0.45])
    col_sea = deep * (1 - shallow) + sea * shallow
    col_sea = col_sea * (1 - smooth(sea_level - 0.04, sea_level, land_n)[..., None]) + coast * smooth(sea_level - 0.04, sea_level, land_n)[..., None]
    col_sea = col_sea * (1 - ice * 0.9) + snow * ice * 0.9
    detail = (sphere_noise(31, 60, 30, 160) * 0.06)[..., None]
    surf = col_sea * (1 - land[..., None]) + (col_land + detail) * land[..., None]
    save_rgb(surf, "earth_surface")

    # clouds: zonal streaks plus storm cells
    c = sphere_noise(41, 120, 2, 70, stretch=(1, 2.2, 1)) * 0.7 + sphere_noise(42, 80, 3, 40) * 0.5
    q40, q85 = np.quantile(c, 0.48), np.quantile(c, 0.9)
    clouds = smooth(q40, q85, c) * (0.6 + 0.4 * smooth(-0.2, 0.6, sphere_noise(43, 30, 1, 5)))
    save_rgba(np.ones((H, W, 3)), clouds, "earth_clouds")

    # night lights: clustered along coasts and temperate land
    cn = sphere_noise(51, 120, 20, 260)
    cities = smooth(np.quantile(cn, 0.8), np.quantile(cn, 0.97), cn) * land * (1 - ice[..., 0]) * (1 - dryness[..., 0] * 0.8)
    near_coast = 1 - smooth(0.0, 0.18, height)
    lights = cities * (0.35 + 0.65 * near_coast)
    save_rgb(lights[..., None] * np.array([1.0, 0.78, 0.45]), "earth_lights")

    # the fall: ash continents, boiled seas, ember cracks
    cracks = 1 - np.abs(sphere_noise(61, 120, 6, 120))
    ember = smooth(np.quantile(cracks, 0.86), np.quantile(cracks, 0.97), cracks) * land
    ember = np.maximum(ember, (1 - smooth(0.0, 0.015, np.abs(land_n - sea_level))) * 0.7)
    ash = np.array([0.13, 0.10, 0.09]) + detail * 0.8
    boiled = np.array([0.09, 0.07, 0.08])
    burnt = boiled * (1 - land[..., None]) + ash * land[..., None]
    save_rgb(burnt, "earth_surface_burnt")
    fires = ember[..., None] * np.array([1.0, 0.38, 0.08]) + smooth(0.7, 1.0, ember)[..., None] * np.array([0.2, 0.25, 0.1])
    save_rgb(fires, "earth_fires")


# ---------------------------------------------------------------- rocks
def value_noise2(n, octaves, seed, base=4, gain=0.55):
    r = np.random.default_rng(seed)
    acc = np.zeros((n, n), np.float32)
    amp, total = 1.0, 0.0
    for o in range(octaves):
        g = base * 2 ** o
        grid = (r.random((g + 1, g + 1)) * 255).astype(np.uint8)
        acc += np.asarray(Image.fromarray(grid).resize((n, n), Image.BICUBIC), np.float32) / 255 * amp
        total += amp
        amp *= gain
    return acc / total


def rock_field(n, seed, lump=0.18, craters=40, fractures=6, basin=None):
    """Height field, alpha mask and material id for an irregular rock body."""
    r = np.random.default_rng(seed)
    y, x = (np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1).astype(np.float32)
    ang = np.arctan2(y, x)
    # asymmetric silhouette: a few broad lobes + flattened facets (fracture planes)
    rad = np.ones_like(x) * 0.80
    for k, amp in ((2, lump), (3, lump * 0.7), (5, lump * 0.35), (9, lump * 0.15), (15, lump * 0.07)):
        rad += amp * np.sin(k * ang + r.uniform(0, 6.28)) * r.uniform(0.6, 1.0)
    for _ in range(3):
        a0 = r.uniform(-np.pi, np.pi)
        cut = 0.82 + r.uniform(-0.05, 0.05)
        d = x * np.cos(a0) + y * np.sin(a0)
        rad = np.where(d > cut, np.minimum(rad, cut / np.maximum(np.cos(ang - a0), 0.2)), rad)
    rad *= 0.94 / rad.max()
    dist = np.sqrt(x * x + y * y) / rad
    inside = dist < 1
    dome = np.sqrt(np.clip(1 - dist ** 2, 0, 1)) ** 0.8
    h = dome * 0.9
    h += (value_noise2(n, 6, seed + 1, 3) - 0.5) * 0.35
    h += (value_noise2(n, 4, seed + 2, 24) - 0.5) * 0.06
    mat = value_noise2(n, 5, seed + 3, 3)
    fresh = np.zeros_like(x)
    craters_list = []
    if basin is not None:
        craters_list.append((basin[0], basin[1], basin[2], True))
    for _ in range(craters):
        cr = float(np.exp(r.uniform(np.log(0.025), np.log(0.22))))
        craters_list.append((r.uniform(-0.75, 0.75), r.uniform(-0.75, 0.75), cr, False))
    for cx, cy, cr, is_basin in craters_list:
        d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / cr
        bowl = np.where(d < 1, -np.clip(1 - d ** 2, 0, 1) ** 1.5 * cr * (0.7 if is_basin else 0.9), 0)
        rim = np.exp(-((d - 1.0) / 0.32) ** 2) * cr * 0.3
        h += bowl + rim
        if not is_basin and cr < 0.08 and r.random() < 0.35:
            fresh += np.exp(-((d - 1.4) / 0.9) ** 2) * (d > 0.8)   # bright ejecta around young craters
    for _ in range(fractures):
        a0 = r.uniform(0, np.pi)
        off = r.uniform(-0.5, 0.5)
        d = x * np.cos(a0) + y * np.sin(a0) - off + (value_noise2(n, 3, seed + 50 + _, 6) - 0.5) * 0.12
        groove = np.exp(-(d / 0.02) ** 2) * 0.025
        step = smooth(-0.02, 0.02, d) * 0.018
        h += step - groove
    h = np.where(inside, h, 0)
    edge = np.clip((1 - dist) * n / 3, 0, 1)
    return h.astype(np.float32), edge.astype(np.float32), mat, np.clip(fresh, 0, 1), (x, y)


def normals(h, strength):
    gy, gx = np.gradient(h)
    nx = -gx * strength
    ny = gy * strength     # rows grow downwards, screen y grows upwards
    nz = np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.dstack([nx / l, ny / l, nz / l]) * 0.5 + 0.5


def rock_albedo(h, mat, fresh, warm=0.0):
    regolith = np.array([0.42, 0.39, 0.36]) + warm * np.array([0.04, 0.0, -0.03])
    basalt = np.array([0.31, 0.29, 0.29])
    t = smooth(0.5, 0.66, mat)[..., None] * 0.8
    col = regolith * (1 - t) + basalt * t
    cavity = smooth(0.0, -0.08, h - ImageBlur(h, 6))[..., None]
    col = col * (1 - cavity * 0.35)
    col = col + fresh[..., None] * 0.18
    return col


def ImageBlur(a, r):
    return gaussian_filter(a.astype(np.float32), r)


def vesta():
    n = 1536
    basin = (0.22, 0.30, 0.30)     # HAVEN's crater on the lower right of the visible face
    h, a, mat, fresh, (x, y) = rock_field(n, 7, lump=0.16, craters=34, fractures=4, basin=basin)
    col = rock_albedo(h, mat, fresh, warm=0.4)
    save_rgba(col, a, "vesta")
    save_rgb(normals(gaussian_filter(h, 1.2), n * 0.55), "vesta_n")
    # HAVEN: grid-like city lights inside the basin, the dome as a thin cyan rim
    bx, by, br = basin[0], basin[1], basin[2]
    yy = -y   # image rows → up
    d = np.sqrt((x - bx) ** 2 + (y - by) ** 2) / br
    grid = (np.abs(np.sin(x * 160)) > 0.92) | (np.abs(np.sin(y * 160)) > 0.92)
    sparkle = value_noise2(n, 3, 99, 120) > 0.58
    sparkle = value_noise2(n, 3, 99, 160) > 0.66
    city = (d < 0.7) * (grid & sparkle | (value_noise2(n, 2, 98, 200) > 0.8)) * (1 - smooth(0.3, 0.7, d))
    emit = city[..., None] * np.array([1.0, 0.8, 0.45]) * 0.7
    dome = np.exp(-((d - 0.82) / 0.02) ** 2) * (y < by + 0.05)
    emit = emit + dome[..., None] * np.array([0.25, 0.85, 0.95]) * 0.8
    glow = ImageBlur(city.astype(np.float32), 6)
    emit = emit + glow[..., None] * np.array([1.0, 0.65, 0.3]) * 0.35
    save_rgb(np.clip(emit, 0, 1) * a[..., None], "vesta_e")


def rocks():
    for i in range(4):
        n = 320
        h, a, mat, fresh, _ = rock_field(n, 100 + i, lump=0.26, craters=10, fractures=3)
        save_rgba(rock_albedo(h, mat, fresh), a, "rock%d" % (i + 1))
        save_rgb(normals(h, n * 0.9), "rock%d_n" % (i + 1))
    for i in range(2):
        n = 512
        h, a, mat, fresh, _ = rock_field(n, 200 + i, lump=0.3, craters=6, fractures=2)
        img = Image.fromarray((np.dstack([np.full((n, n, 3), 0.04), a[..., None]]) * 255).astype(np.uint8), "RGBA")
        img = img.filter(ImageFilter.GaussianBlur(9))   # defocused: very close to the lens
        img.save(os.path.join(OUT, "rock_fg%d.png" % (i + 1)))
        print("wrote rock_fg%d" % (i + 1))


# ---------------------------------------------------------------- Kryth carrier (lit)
def mothership():
    w, h = 1536, 768
    SS = 2
    W2, H2 = w * SS, h * SS
    hull = Image.new("L", (W2, H2), 0)
    d = ImageDraw.Draw(hull)
    outer = [(0.5 + 0.48 * math.cos(math.pi * (0.04 + 0.92 * i / 80)), 0.86 - 0.70 * math.sin(math.pi * (0.04 + 0.92 * i / 80))) for i in range(81)]
    inner = [(0.5 + 0.34 * math.cos(math.pi * (0.96 - 0.92 * i / 80)), 0.92 - 0.42 * math.sin(math.pi * (0.96 - 0.92 * i / 80))) for i in range(81)]
    d.polygon([(px * W2, py * H2) for px, py in outer + inner], fill=255)
    for i in range(15):
        a = math.pi * (0.1 + 0.8 * i / 14)
        bx, by = 0.5 + 0.47 * math.cos(a), 0.86 - 0.69 * math.sin(a)
        tx, ty = 0.5 + (0.55 + 0.03 * (i % 2)) * math.cos(a), 0.86 - (0.79 + 0.04 * (i % 2)) * math.sin(a)
        nx, ny = -math.sin(a) * 0.011, -math.cos(a) * 0.011
        d.polygon([((bx + nx) * W2, (by + ny) * H2), (tx * W2, ty * H2), ((bx - nx) * W2, (by - ny) * H2)], fill=255)
    hull = hull.resize((w, h), Image.LANCZOS)
    a = np.asarray(hull, np.float32) / 255
    # height: bevelled body + armour bands + panel noise
    hgt = ImageBlur(a, 10) * 0.8 + ImageBlur(a, 3) * 0.4
    yy, xx = np.mgrid[0:h, 0:w]
    u, v = xx / w, yy / h
    rr = np.sqrt((u - 0.5) ** 2 + ((v - 0.92) * 1.55) ** 2)
    bands = np.zeros_like(a)
    for k in range(4):
        bands += np.exp(-((rr - (0.39 + k * 0.03)) / 0.0035) ** 2)
    panels = value_noise2(max(w, h), 4, 77, 24)[:h, :w]
    hgt += bands * 0.05 + (panels - 0.5) * 0.04
    base = np.array([0.20, 0.13, 0.24])
    col = base * (0.85 + 0.3 * panels[..., None]) + bands[..., None] * np.array([0.10, 0.07, 0.12])
    save_rgba(col, a, "mothership")
    save_rgb(normals(hgt * a, 900), "mothership_n")
    lights = np.zeros((h, w, 3), np.float32)
    img = Image.new("RGB", (w, h), (0, 0, 0))
    ld = ImageDraw.Draw(img)
    for i in range(34):
        ang = math.pi * (0.1 + 0.8 * i / 33)
        px, py = 0.5 + 0.355 * math.cos(ang), 0.915 - 0.44 * math.sin(ang)
        r = 4
        ld.ellipse([px * w - r, py * h - r, px * w + r, py * h + r], fill=(255, 70, 70))
    cx, cy = 0.5 * w, 0.30 * h
    ld.ellipse([cx - 60, cy - 34, cx + 60, cy + 34], fill=(255, 60, 50))
    ld.ellipse([cx - 30, cy - 17, cx + 30, cy + 17], fill=(255, 200, 170))
    lights = np.asarray(img, np.float32) / 255
    glow = np.dstack([ImageBlur(lights[..., c], 10) for c in range(3)])
    save_rgb(np.clip(lights + glow * 1.4, 0, 1), "mothership_e")


# ---------------------------------------------------------------- light
def light_sprites():
    n = 512
    y, x = (np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1)
    r = np.sqrt(x * x + y * y)
    # bright core, warm corona and a halo that fades to exactly zero at the edge (no visible disc)
    core = np.exp(-(r / 0.05) ** 2) + 0.5 * np.exp(-(r / 0.16) ** 2) + 0.22 * np.exp(-(r / 0.42) ** 2)
    edge = np.clip(1 - r, 0, 1) ** 2
    save_rgba(np.dstack([np.ones_like(r), 0.93 * np.ones_like(r), 0.8 * np.ones_like(r)]), np.clip(core, 0, 1) * edge, "sun")
    w, h = 1024, 64
    yy, xx = np.mgrid[0:h, 0:w]
    u = xx / (w - 1) * 2 - 1
    v = yy / (h - 1) * 2 - 1
    streak = np.exp(-(v / 0.12) ** 2) * (1 - np.abs(u)) ** 2.5
    save_rgba(np.dstack([0.75 * np.ones_like(u), 0.88 * np.ones_like(u), np.ones_like(u)]), streak, "sun_streak")
    m = 64
    yy, xx = np.mgrid[0:m, 0:m] / (m - 1) * 2 - 1
    dust = np.clip(1 - np.sqrt(xx * xx + yy * yy), 0, 1) ** 2
    save_rgba(np.ones((m, m, 3)), dust, "dust")


if __name__ == "__main__":
    light_sprites()
    rocks()
    mothership()
    vesta()
    earth()
