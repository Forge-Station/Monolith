#!/usr/bin/env python3
"""Draws every texture of the New Year UI skin (Content.Client/_Forge/NewYear).

Usage: python Tools/_Forge/NewYearLobby/generate_textures.py
Needs Pillow and numpy. The output is deterministic, so a rerun without changes leaves git clean.
"""
import colorsys
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Resources/Textures/_WG/Stylesheets/Interface/Wolfgate/Style"
OUT = ROOT / "Resources/Textures/_Forge/Interface/NewYear"

GOLD = (255, 210, 122)


def recolour_style():
    """Futurist chrome with its cyan turned to candle gold; the blue-grey glass is kept, slightly deeper."""
    (OUT / "Style").mkdir(parents=True, exist_ok=True)
    for path in sorted(SOURCE.glob("*.png")):
        image = Image.open(path).convert("RGBA")
        data = np.asarray(image).copy()
        for y in range(data.shape[0]):
            for x in range(data.shape[1]):
                r, g, b, a = (int(v) for v in data[y, x])
                if a == 0:
                    continue
                h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                accent = min(1, max(0, (s - 0.35) * 3)) * min(1, max(0, (v - 0.35) * 3))
                if not 0.42 < h < 0.62:
                    accent = 0
                gold = [c * v for c in GOLD]
                data[y, x, :3] = [round(c + (t - c) * accent) for c, t in zip((r, g, b), gold)]
        Image.fromarray(data).save(OUT / "Style" / path.name, optimize=True)


def layer(size):
    return Image.new("RGBA", size, (0, 0, 0, 0))


def glow(target, x, y, radius, colour, strength=1.0):
    """Adds a soft round light to an RGBA layer."""
    size = int(radius * 2)
    yy, xx = np.mgrid[0:size, 0:size]
    d = np.hypot(xx - radius + 0.5, yy - radius + 0.5) / radius
    alpha = np.clip(1 - d, 0, 1) ** 2.2 * 255 * strength
    spot = np.zeros((size, size, 4), np.uint8)
    spot[..., :3] = colour
    spot[..., 3] = alpha.astype(np.uint8)
    target.alpha_composite(Image.fromarray(spot), (max(0, int(x - radius)), max(0, int(y - radius))))


def garland(w=320, h=52):
    """One swag of fir garland; it repeats seamlessly because both ends meet at the same height."""
    k = 3
    image = layer((w * k, h * k))
    draw = ImageDraw.Draw(image)
    rnd = random.Random(4)
    strokes = []
    for _ in range(5200):
        x = rnd.uniform(0, w)
        y = 5 + 20 * math.sin(x / w * math.pi)
        a = rnd.uniform(0, math.tau)
        n = rnd.uniform(5, 13)
        shade = rnd.uniform(0.5, 1.25)
        strokes.append((shade, x, y, math.cos(a) * n, math.sin(a) * n * 0.85))
    strokes.sort()
    for shade, x, y, dx, dy in strokes:
        colour = tuple(int(c * shade) for c in (38, 116, 78)) + (255,)
        for wrap in (-w, 0, w):
            draw.line(((x + wrap) * k, y * k, (x + wrap + dx) * k, (y + dy) * k), fill=colour, width=k)
    for _ in range(70):
        x = rnd.uniform(0, w)
        y = 5 + 20 * math.sin(x / w * math.pi) - rnd.uniform(1, 7)
        r = rnd.uniform(1.2, 3.2)
        for wrap in (-w, 0, w):
            draw.ellipse(((x + wrap - r * 1.6) * k, (y - r) * k, (x + wrap + r * 1.6) * k, (y + r) * k), fill=(236, 244, 255, 235))
    image.resize((w, h), Image.LANCZOS).save(OUT / "garland.png", optimize=True)


def bulb():
    """Light bulb hanging down, in greys so the client can tint it."""
    k = 6
    image = layer((20 * k, 28 * k))
    draw = ImageDraw.Draw(image)
    draw.ellipse((3 * k, 6 * k, 17 * k, 22 * k), fill=(225, 225, 225, 255))
    draw.polygon([(5 * k, 18 * k), (15 * k, 18 * k), (10 * k, 27 * k)], fill=(225, 225, 225, 255))
    draw.ellipse((6 * k, 9 * k, 10 * k, 15 * k), fill=(255, 255, 255, 255))
    draw.rectangle((7 * k, 1 * k, 13 * k, 7 * k), fill=(90, 90, 90, 255))
    image.resize((20, 28), Image.LANCZOS).save(OUT / "bulb.png", optimize=True)


def snow_cap(w=256, h=26):
    """Snow lying on a panel edge: 32 px rounded ends and a middle that repeats."""
    k = 4
    mask = Image.new("L", (w * k, h * k), 0)
    draw = ImageDraw.Draw(mask)
    mid = w - 64
    def low(x):
        u = (x - 32) / mid * math.tau
        return 15 + 3.5 * math.sin(u * 2) + 2.5 * math.sin(u * 5 + 1) + 1.5 * math.sin(u * 9 + 2)
    def top(x):
        u = (x - 32) / mid * math.tau
        return 5 + 1.8 * math.sin(u * 3 + 0.5)
    def ends(x):
        d = min(x, w - x) / 32
        return 1 if d >= 1 else math.sqrt(max(0, 1 - (1 - d) ** 2))
    pts = [i / 2 for i in range(w * 2 + 1)]
    mids = 9
    draw.polygon([(x * k, (mids + (top(x) - mids) * ends(x)) * k) for x in pts]
                 + [(x * k, (mids + (low(x) - mids) * ends(x)) * k) for x in reversed(pts)], fill=255)
    mask = mask.resize((w, h), Image.LANCZOS)
    t = np.linspace(0, 1, h)[:, None, None]
    rgb = np.repeat(np.array((250, 253, 255)) * (1 - t) + np.array((150, 186, 222)) * t, w, 1).astype(np.uint8)
    image = Image.fromarray(rgb).convert("RGBA")
    image.putalpha(mask)
    image.save(OUT / "snow_cap.png", optimize=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    recolour_style()
    garland()
    bulb()
    snow_cap()
    soft = layer((64, 64))
    glow(soft, 32, 32, 32, (255, 255, 255))
    soft.save(OUT / "glow.png", optimize=True)


if __name__ == "__main__":
    main()
