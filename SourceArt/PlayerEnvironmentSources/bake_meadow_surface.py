"""Build repeatable stylized v004 Meadow albedo and tangent normals from project sources."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter


SIZE = 512
REPO = Path(__file__).resolve().parents[2]
SOURCE = REPO / "Assets/ThirdParty/Patch/EnvironmentMaterials"
OUTPUT = REPO / "Assets/MochiGrove/PlayerEnvironment/Authoring/Textures"


def periodic_noise(rng, cells):
    lattice = rng.uniform(-1, 1, (cells, cells))
    position = np.arange(SIZE) * cells / SIZE
    low = position.astype(int)
    high = (low + 1) % cells
    blend = position - low
    blend = blend * blend * (3 - 2 * blend)
    row = lattice[:, low] * (1 - blend) + lattice[:, high] * blend
    return row[low, :] * (1 - blend[:, None]) + row[high, :] * blend[:, None]


def photo_detail(filename):
    photo = Image.open(SOURCE / filename).convert("L").resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    luma = np.asarray(photo, dtype=float)
    luma -= .55 * np.asarray(photo.filter(ImageFilter.GaussianBlur(radius=13)), dtype=float)
    # Bring interior detail across each seam without leaving a flat border around the tile.
    phase = np.sin(np.pi * (np.arange(SIZE) + .5) / SIZE)
    blend = np.minimum(1, phase / .45)
    blend = blend * blend * (3 - 2 * blend)
    luma = luma * blend + np.roll(luma, SIZE // 2, axis=1) * (1 - blend)
    luma = luma * blend[:, None] + np.roll(luma, SIZE // 2, axis=0) * (1 - blend[:, None])
    return np.clip((luma - np.mean(luma)) / (2.6 * np.std(luma)), -1, 1)


def soil_detail(rng, grain):
    y, x = np.indices((SIZE, SIZE))
    shift_x = np.rint(12 * periodic_noise(rng, 21)).astype(int)
    shift_y = np.rint(12 * periodic_noise(rng, 21)).astype(int)
    warped = periodic_noise(rng, 27)[(y + shift_y) % SIZE, (x + shift_x) % SIZE]
    crumbs = np.maximum(0, periodic_noise(rng, 83) - .35)
    return .65 * warped + .45 * crumbs + .16 * grain

def write_png(name, pixels):
    Image.fromarray(np.rint(np.clip(pixels, 0, 255)).astype(np.uint8)).save(OUTPUT / (name + ".png"))


def surface(name, palette, seed, photo=None):
    rng = np.random.default_rng(seed)
    broad = periodic_noise(rng, 7)
    detail = periodic_noise(rng, 37)
    grain = periodic_noise(rng, 119)
    micro = photo_detail(photo) if photo else soil_detail(rng, grain)
    value = 6.0 * broad + 5.0 * detail + 1.7 * grain + 12.0 * micro
    value -= np.mean(value)
    tint = broad - np.mean(broad)
    albedo = (np.array(palette) + value[:, :, None] * np.array([.98, 1.0, .82])
              + tint[:, :, None] * np.array([-2.0, -.4, 2.6]))
    write_png(name + "_Albedo", albedo)

    # Periodic central differences keep the repeating normal tile continuous.
    height = .32 * broad + .21 * detail + .035 * grain + .15 * micro
    slope_x = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) * .65
    slope_y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .65
    vector = np.stack((slope_x, slope_y, np.ones_like(height)), axis=-1)
    normal = vector / np.linalg.norm(vector, axis=-1, keepdims=True)
    write_png(name + "_Normal", (normal + 1) * 127.5)


if __name__ == "__main__":
    surface("MeadowGrass", (138, 166, 77), 101, "grass_ground_baseColor.jpg")
    surface("MeadowSoil", (161, 124, 81), 202)
    surface("MeadowRock", (87, 84, 75), 303, "rock_06_baseColor.jpg")
