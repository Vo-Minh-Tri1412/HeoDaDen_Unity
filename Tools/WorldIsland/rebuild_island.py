"""Generate a new Unity heightfield and habitat rasters using only the v004 coastline."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import tempfile

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt, map_coordinates

from prepare_source import read_grayscale, sha256, validate_source

SURFACES = ("Snow", "Rock", "Arid", "Forest", "Meadow", "Sand", "Tundra")
REVIEW_COLOURS = np.array(
    [(220, 232, 236), (105, 102, 102), (102, 65, 62), (38, 90, 68),
     (135, 167, 84), (207, 179, 133), (128, 148, 137)],
    dtype=np.float32,
)


def write_json(path: Path, data: dict) -> None:
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def smooth_band(low, high, values):
    alpha = np.clip((values - low) / (high - low), 0, 1)
    return alpha * alpha * (3 - 2 * alpha)


def coherent_noise(generator, resolution):
    result = np.zeros((resolution, resolution), dtype=np.float32)
    for lattice, amplitude in ((12, .62), (32, .25), (88, .10), (232, .03)):
        points = generator.uniform(-1, 1, (lattice, lattice)).astype(np.float32)
        axis = np.linspace(0, lattice - 1, resolution, dtype=np.float32)
        rows, cols = np.meshgrid(axis, axis, indexing="ij", copy=False)
        result += amplitude * map_coordinates(points, (rows, cols), order=3, mode="nearest")
    return result


def area_distance(x, z, area):
    center_x, center_z = area["centerXZ"]
    radius_x, radius_z = area["radiiXZ"]
    return ((x - center_x) / radius_x) ** 2 + ((z - center_z) / radius_z) ** 2


def generate_fields(layout, land, spacing):
    axis = np.linspace(-layout["sizeMetres"] / 2, layout["sizeMetres"] / 2,
                       land.shape[0], dtype=np.float32)
    x, z = axis[None, :], axis[:, None]
    rng = np.random.default_rng(layout["seed"])
    shape = coherent_noise(rng, land.shape[0])
    land_dist = distance_transform_edt(land).astype(np.float32) * spacing
    coast = smooth_band(0, layout["coastBlendMetres"], land_dist - spacing / 2)

    # Regional relief blends before the coast envelope is applied. The old interior
    # elevations are never read by this pass.
    total = np.full(land.shape, .09, dtype=np.float32)
    heights = np.full(land.shape, .09 * 245, dtype=np.float32)
    habitat = {name: np.zeros(land.shape, dtype=np.float32) for name in SURFACES}
    for region in layout["terrainRegions"]:
        distance = area_distance(x, z, region)
        influence = np.exp(-1.35 * (distance + .21 * shape))
        relief = shape
        if region["habitat"] in ("Arid", "Snow"):
            relief = .65 * shape + .35 * (1 - np.clip(np.abs(2.8 * shape), 0, 1))
        heights += influence * (region["heightMetres"] + region["reliefMetres"] * relief)
        total += influence
        habitat[region["habitat"]] += influence
    heights /= total

    reserve = np.zeros(land.shape, dtype=np.float32)
    for area in layout["reservedAreas"]:
        strength = 1 - smooth_band(.55, 1.55, area_distance(x, z, area))
        heights += (area["targetElevationMetres"] - heights) * strength
        np.maximum(reserve, strength, out=reserve)
    seabed = distance_transform_edt(~land).astype(np.float32) * spacing
    heights = np.where(land, .5 + coast * heights, -np.minimum(
        layout["oceanDepthMetres"], seabed * .23))

    dz, dx = np.gradient(heights, spacing)
    slope = np.degrees(np.arctan(np.hypot(dx, dz)))
    snowline = 885 + 160 * shape
    snow_domain = habitat["Snow"]
    habitat["Tundra"] = snow_domain * (1 - smooth_band(snowline - 190, snowline + 80, heights))
    habitat["Snow"] = snow_domain * smooth_band(snowline - 80, snowline + 180, heights)
    habitat["Forest"] *= (1 - reserve) * (1 - smooth_band(29, 50, slope))
    habitat["Meadow"] += reserve * 1.5 + .05
    habitat["Rock"] = smooth_band(23, 48, slope) * (.4 + habitat["Arid"])
    habitat["Sand"] = 1.6 * (1 - smooth_band(12, 150, land_dist))
    for name in SURFACES:
        habitat[name][~land] = 1 if name == "Sand" else 0
    return heights, habitat


def generate(source: Path, recipe: Path, output: Path) -> dict:
    if output.exists():
        raise FileExistsError(f"Choose a fresh output directory: {output}")
    layout = json.loads(recipe.read_text(encoding="utf-8"))
    original = json.loads((source / "terrain.json").read_text(encoding="utf-8"))
    if layout["schema"] != "mochigrove.island-rebuild-layout.v1" or original["size_m"] != layout["sizeMetres"]:
        raise ValueError("Incompatible layout or reference dimensions")
    depth = original["authored_layout"]["encoding_range_m"]
    resolution = original["resolution"][0]
    height_source = source / "Heightmap.png"
    source_hash = sha256(height_source)
    if source_hash != layout["sources"]["coastHeightmapSha256"] or source_hash != original["files"]["Heightmap.png"]:
        raise ValueError("Coast reference no longer matches the authored source")
    old = read_grayscale(height_source, 16, resolution)
    height_range = depth[1] - depth[0]
    coast_code = int(np.ceil((layout["seaLevelMetres"] - depth[0]) * 65535 / height_range))
    land = old >= coast_code
    height, habitat = generate_fields(layout, land, layout["sizeMetres"] / (resolution - 1))
    quantized = np.rint((height - depth[0]) * 65535 / height_range)
    if np.any((quantized < 0) | (quantized > 65535)):
        raise ValueError("Generated elevations exceed the 16-bit encoding range")
    quantized = quantized.astype(np.uint16)
    if not np.array_equal(quantized >= coast_code, land):
        raise ValueError("Generated shoreline differs from the v004 coastline")

    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="island-rebuild-", dir=output.parent) as scratch:
        staged = Path(scratch) / output.name
        staged.mkdir()
        Image.fromarray(quantized).save(staged / "Heightmap.png")
        totals = sum(habitat.values())
        for name in SURFACES:
            raster = np.rint(255 * habitat[name] / totals).astype(np.uint8)
            Image.fromarray(raster).save(staged / f"Mask_{name}.png")
        # Drainage is authored against the new relief in a later pass. The importer
        # requires a channel raster even in a terrain-only revision.
        Image.new("L", old.shape[::-1]).save(staged / "Mask_Rivers.png")
        stats = {
            "revision": layout["revision"], "seed": layout["seed"],
            "recipeSha256": sha256(recipe), "coastHeightmapSha256": source_hash,
            "coastMismatchPixels": 0, "landPixels": int(land.sum()),
            "interiorHeightChangedPixels": int(np.count_nonzero((old != quantized) & land)),
            "landElevationMetres": [float(height[land].min()), float(height[land].max())],
            "drainage": "pending",
        }
        write_json(staged / "ExportChecks.json", stats)
        authored = {**layout, "encoding_range_m": depth}
        (staged / "Nguon").mkdir()
        write_json(staged / "Nguon/layout.json", authored)
        files = {file.name: sha256(file) for file in sorted(staged.iterdir()) if file.is_file()}
        metadata = {
            "schema": "heodaden.heightfield.v2", "authored_layout": authored,
            "resolution": [resolution, resolution], "size_m": layout["sizeMetres"],
            "surfaces": list(SURFACES), "unreal": {"raster": "row 0=-Y, column 0=-X"},
            "files": files,
        }
        write_json(staged / "terrain.json", metadata)
        review_map(staged / "Review_TopDown.png", height, habitat, land, layout)
        _, records = validate_source(staged)
        write_json(staged / "provenance.json", {
            "schema": "mochigrove.source.v1", "files": records,
            "reference": layout["sources"], "generatorSha256": sha256(Path(__file__)),
        })
        staged.rename(output)
    return stats


def review_map(path, height, habitat, land, layout):
    # Downsample and flip from Unity source order to north-up for review.
    stride = 4
    sample = np.s_[::-stride, ::stride]
    weights = np.stack([habitat[name][sample] for name in SURFACES], axis=-1)
    colour = (weights @ REVIEW_COLOURS) / weights.sum(axis=-1, keepdims=True)
    north, east = np.gradient(height[sample], layout["sizeMetres"] / (height.shape[0] - 1) * stride)
    shade = np.clip((.82 + .38 * (east + north) / np.sqrt(1 + east**2 + north**2)), .5, 1.15)
    colour *= shade[..., None]
    colour[~land[sample]] = (36, 87, 113)
    image = Image.fromarray(np.clip(colour, 0, 255).astype(np.uint8))
    draw = ImageDraw.Draw(image)
    font = ImageFont.truetype("DejaVuSans.ttf", 20)
    size = layout["sizeMetres"]
    for area in layout["terrainRegions"] + layout["reservedAreas"]:
        x, z = area["centerXZ"]
        px, py = (x / size + .5) * image.width, (.5 - z / size) * image.height
        draw.ellipse((px - 4, py - 4, px + 4, py + 4), fill="#ffdfa8", outline="#18252b")
        draw.text((px, py - 7), area["name"], anchor="mb", font=font, fill="white",
                  stroke_width=2, stroke_fill="#17252b")
    draw.text((20, 18), f"{layout['revision']}   |   16 km × 16 km   |   Bắc ↑",
              font=font, fill="white", stroke_width=2, stroke_fill="#17252b")
    image.save(path)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--coast-source", type=Path, required=True)
    parser.add_argument("--layout", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    print(json.dumps(generate(args.coast_source.resolve(), args.layout.resolve(), args.output.resolve()), indent=2))
