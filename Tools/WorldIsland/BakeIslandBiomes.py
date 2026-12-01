"""Generate coordinate-stable biome cover for the v004 island. No path input."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import struct

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "SourceArt/WorldIsland/v004"
DEFAULT = ROOT / "Assets/MochiGrove/World/BiomeCover/Profiles.json"
TILE = 512 * 16000 / 4032
MIN = -4 * TILE
RES = 4033
METRES = 16000 / 4032
MASKS = ("Snow", "Rock", "Arid", "Forest", "Meadow", "Sand", "Tundra")


class Island:
    def __init__(self, settings):
        self.seed = settings["seed"]
        self.protected = settings["protected"]
        metadata = json.loads((SOURCE / "terrain.json").read_text(encoding="utf-8"))
        def read(name, height=False):
            path = SOURCE / name
            if hashlib.sha256(path.read_bytes()).hexdigest() != metadata["files"][name]:
                raise ValueError(f"Source raster differs from v004 ledger: {name}")
            with Image.open(path) as image:
                data = np.asarray(image).astype(np.float32)
            return data * (3200 / 65535) - 180 if height else data / 255

        self.height = read("Heightmap.png", True)
        self.masks = [read(f"Mask_{mask}.png") for mask in MASKS]
        self.rivers = read("Mask_Rivers.png")
        rng = np.random.default_rng(self.seed)
        self.patch = rng.random((129, 129), dtype=np.float32)
        self.local = rng.random((601, 601), dtype=np.float32)

    def sample(self, x, z):
        pixels = [(z + 8000) / METRES, (x + 8000) / METRES]
        y = map_coordinates(self.height, pixels, order=1, mode="nearest")
        weights = np.stack([map_coordinates(r, pixels, order=1, mode="nearest") for r in self.masks])
        primary = weights.argmax(axis=0)
        water = map_coordinates(self.rivers, pixels, order=1, mode="nearest")
        allowed = (np.abs(x) < 8000) & (np.abs(z) < 8000) & (y > 1.8) & (water < .30)
        for r in self.protected:
            allowed &= ~((x > r["minX"]) & (x < r["maxX"]) & (z > r["minZ"]) & (z < r["maxZ"]))
        return y, primary, allowed, pixels, weights

    def pattern(self, x, z):
        macro = map_coordinates(self.patch, [(z + 8000) / 125, (x + 8000) / 125], order=3, mode="nearest")
        micro = map_coordinates(self.local, [(z + 8000) / 27, (x + 8000) / 27], order=3, mode="nearest")
        return np.clip(macro, 0, 1), np.clip(micro, 0, 1)

    def slope(self, pixels):
        z, x = pixels
        north, south = [map_coordinates(self.height, [z + d, x], order=1, mode="nearest") for d in (-1, 1)]
        east, west = [map_coordinates(self.height, [z, x + d], order=1, mode="nearest") for d in (-1, 1)]
        return np.degrees(np.arctan(np.hypot(north - south, east - west) / (METRES * 2)))


def objects(island, settings, x0, z0, cell):
    entries = []
    stats = Counter()
    for profile in settings["regions"]:
        category = profile["name"]
        biome = MASKS.index(category)
        for rank, layer in enumerate(("canopy", "young", "shrub", "rock")):
            spacing = profile[layer + "Spacing"]
            ix = np.arange(np.floor(x0 / spacing), np.ceil((x0 + TILE) / spacing))
            iz = np.arange(np.floor(z0 / spacing), np.ceil((z0 + TILE) / spacing))
            xx, zz = np.meshgrid(ix, iz)
            rng = np.random.default_rng(np.random.SeedSequence([island.seed, *cell, biome, rank]))
            x = (xx.ravel() + rng.uniform(.015, .985, xx.size)) * spacing
            z = (zz.ravel() + rng.uniform(.015, .985, zz.size)) * spacing
            y, region, allowed, pixels, weights = island.sample(x, z)
            macro, local = island.pattern(x, z)
            slope = island.slope(pixels)
            # Mature groves and clearings organize the lower vegetation. Weather and exposed rock thin the crown.
            habitat = np.clip((.73 * macro + .27 * local - .23) / .47, 0, 1)
            if category == "Meadow" and layer in ("canopy", "young"):
                habitat **= 2.6
            response = .07 + .93 * habitat if rank < 2 else .28 + .72 * np.sqrt(habitat)
            if rank == 3:
                response = .28 + .59 * local + .33 * np.clip((slope - 11) / 38, 0, 1)
            chance = profile[layer + "Density"] * response
            inside = (x >= x0) & (x < x0 + TILE) & (z >= z0) & (z < z0 + TILE)
            keep = inside & allowed & (region == biome) & (slope <= profile["maxSlope"] + (14 if rank == 3 else 0))
            keep &= rng.random(len(x)) < chance
            count = int(keep.sum())
            if not count:
                continue
            palette = profile[{"canopy": "mature", "young": "young", "shrub": "shrubs", "rock": "rocks"}[layer]]
            scale = ((.77, 1.43), (.27, .64), (.72, 1.57), (.50, 2.25))[rank]
            variation = rng.uniform(*scale, count) * (1 if category != "Snow" or rank > 1 else .85)
            breadth = variation * rng.uniform(.77, 1.28, count)
            rotation = rng.uniform(0, 360, count)
            for u, v, py, asset, size, width, yaw in zip((x[keep]-x0)/TILE, (z[keep]-z0)/TILE, y[keep],
                    rng.choice(palette, count), variation, breadth, rotation):
                entries.append((u, (py+180)/3200, v, size, width, yaw, int(asset), rank))
            stats[category + "/" + layer] += count
    return entries, stats


def grass(island, settings, x0, z0):
    n = settings["detailResolution"]
    line = (np.arange(n, dtype=float) + .5) / n * TILE
    x, z = np.meshgrid(x0 + line, z0 + line)
    _, biomes, allowed, pixels, weights = island.sample(x.ravel(), z.ravel())
    macro, micro = island.pattern(x.ravel(), z.ravel())
    grade = island.slope(pixels)
    short = np.zeros(n*n)
    tuft = np.zeros(n*n)
    frost = np.zeros(n*n)
    for profile in settings["regions"]:
        name = profile["name"]
        zone = (biomes == MASKS.index(name)) & allowed & (grade < profile["maxSlope"] - 3)
        if name == "Snow":
            exposed = np.maximum(0, (micro - .68) / .32)
            frost[zone] = (3 + 53 * exposed[zone]) * profile["grassCoverage"]
        else:
            shade = 1 - .44 * macro if name == "Forest" else .70 + .30 * macro
            short[zone] = 24 * profile["grassCoverage"] * shade[zone] * (.70 + .39 * micro[zone])
            tuft[zone] = (8 * np.maximum(0, micro[zone] - .31) * profile["grassClumps"])
    return [np.clip(p,0,32).round().astype("u1").reshape(n,n) for p in (short, tuft, frost)]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    parser.add_argument("--profile", type=Path, default=DEFAULT)
    args = parser.parse_args()
    settings = json.loads(args.profile.read_text(encoding="utf-8"))
    if settings["detailResolution"] not in (256, 512):
        raise ValueError("The v004 grass grid supports 256 or 512 samples per cell edge")
    island = Island(settings)
    args.output.mkdir(exist_ok=True, parents=True)
    report = {"seed": settings["seed"], "cells": [], "counts": {}, "sameColorAreaKm2": {}}
    total = Counter()
    for region in settings["regions"]:
        index = MASKS.index(region["name"])
        dominant = island.masks[index] > 0
        for competing, raster in enumerate(island.masks):
            if competing != index:
                dominant &= island.masks[index] >= raster if competing > index else island.masks[index] > raster
        report["sameColorAreaKm2"][region["name"]] = round(np.count_nonzero(dominant & (island.height > 0)) * METRES**2 / 1e6, 1)
    for z in range(8):
        for x in range(8):
            origin = MIN + x*TILE, MIN + z*TILE
            trees, stats = objects(island, settings, *origin, (x,z))
            detail = grass(island, settings, *origin)
            if not trees and not any(p.any() for p in detail):
                continue
            with (args.output / f"Biome {x}_{z}.bytes").open("wb") as sink:
                sink.write(struct.pack("<II", 0x314D4F49, len(trees)))
                for row in trees: sink.write(struct.pack("<6fBB", *row))
                for layer in detail: sink.write(layer.tobytes())
            report["cells"].append({"x":x,"z":z,"instances":len(trees),"grassPatches":[int(np.count_nonzero(p)) for p in detail],"counts":dict(stats)})
            total.update(stats)
    report["counts"] = dict(total)
    print(f"{len(report['cells'])} cells, {sum(total.values()):,} prototypes placed")
    (args.output/"coverage.json").write_text(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
