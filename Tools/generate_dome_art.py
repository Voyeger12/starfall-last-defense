"""
STARFALL - LAST DEFENSE : AEGIS dome texture.

A half-ellipse energy dome (bright fresnel rim, faint hex lattice, fading towards the ground).
The sprite is drawn with its pivot at the bottom centre and scaled to the dome curve in ShieldGrid.

Usage:  python Tools/generate_dome_art.py
Output: Assets/_Starfall/Art/Sprites/dome.png
"""
import os
import math
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Art", "Sprites", "dome.png")


def main():
    w, h = 1024, 256
    yy, xx = np.mgrid[0:h, 0:w]
    nx = (xx + 0.5) / w * 2 - 1            # -1..1
    ny = 1 - (yy + 0.5) / h                # 0 at the ground, 1 at the apex
    r = np.sqrt(nx ** 2 + ny ** 2)          # 1 on the dome surface
    inside = (r < 1).astype(float)
    edge_soft = np.clip((1 - r) * 60, 0, 1)
    rim = np.exp(-((r - 0.985) / 0.02) ** 2)
    fresnel = np.clip(r, 0, 1) ** 6
    # hex lattice in screen space
    q = xx / 22.0
    s = yy / 22.0
    hexv = np.abs(np.sin(q * math.pi) * np.sin((s * 1.15 + q * 0.5) * math.pi) * np.sin((s * 1.15 - q * 0.5) * math.pi))
    lines = np.clip(1 - hexv * 7, 0, 1)
    ground = np.clip(ny * 4, 0, 1)
    a = (fresnel * 0.5 + lines * 0.12 * (0.3 + fresnel) + 0.04) * edge_soft * inside * ground + rim * 0.9 * ground
    a = np.clip(a, 0, 1)
    rgb = np.dstack([np.full_like(a, 0.55), np.full_like(a, 0.95), np.full_like(a, 1.0)])
    rgb = rgb * (1 - rim[..., None] * 0.35) + rim[..., None] * 0.35
    img = np.dstack([np.clip(rgb, 0, 1), a])
    Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
