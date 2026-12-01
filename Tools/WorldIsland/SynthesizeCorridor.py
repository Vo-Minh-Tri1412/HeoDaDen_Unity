"""Synthesize one independently reviewable interval from measured composition patches."""
import argparse
import json
import math
import struct
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates

from BuildCorridor import AUTHORING, GRID, RASTERS, Route, shade
from ComposeCorridor import Composition, CorridorSite, ease, undulation
from CorridorFields import dress_fields
from CorridorGrass import add_grass
from CorridorViewshed import surrounding_land


EXPANSION = AUTHORING.parent / "Expansion"


class ExpansionSite(CorridorSite):
    def __init__(self, config, points, profile, region, patches):
        super().__init__(config, points)
        self.route = Route(profile, points)
        self.climate_samples = np.array([self.route.coverage(s)[:2] for s in self.station])
        self.region = region
        self.patches = patches
        self.keep_out = [*profile["keepOut"], *region.get("keepOut", [])]
        if crossing := profile.get("fieldCrossing"):
            if self.first - 30 < crossing["station"] < self.last + 30:
                self.keep_out = [*self.keep_out, {"at": self.location(crossing["station"]), "radius": 19}]
        self.masks = {}
        for label in ("Snow", "Forest", "Meadow", "Rivers", "Tundra", "Rock"):
            with Image.open(RASTERS / f"Mask_{label}.png") as image:
                self.masks[label] = np.asarray(image.convert("L"))

    def mask(self, label, points):
        xy = np.asarray(points)
        return map_coordinates(self.masks[label], ((xy[:, 1] + 8000) / GRID,
                               (xy[:, 0] + 8000) / GRID), order=1, mode="nearest") / 255

    def climate(self, stations, points):
        snow = np.interp(stations, self.station, self.climate_samples[:, 0]) * (.76 + .24 * self.mask("Snow", points))
        forest = np.interp(stations, self.station, self.climate_samples[:, 1]) * (.73 + .27 * self.mask("Forest", points))
        return snow, forest

    def width(self, stations):
        return self.region["halfTrail"] + .16 * np.sin(np.asarray(stations) * .105)

    def footprint(self, points, stations, offsets):
        blend = ease((stations - self.first) / 12) * ease((self.last - stations) / 12) * ease((self.near - np.abs(offsets)) / 9)
        for spot in self.keep_out:
            blend *= ease((np.linalg.norm(points - spot["at"], axis=1) - spot["radius"]) / 4)
        return blend * (1 - ease(self.mask("Rivers", points) / .25))

    def reserved(self, point, radius=0):
        return any(np.linalg.norm(point - spot["at"]) < spot["radius"] + radius for spot in self.keep_out)

    def sample(self, points):
        points = np.atleast_2d(points)
        x, z = points.T
        s, lateral = self.coordinates(points)
        snow, forest = self.climate(s, points)
        off = np.abs(lateral)
        blend = self.footprint(points, s, lateral)
        rim = ease((off - self.width(s)) / 2.0)
        shade = np.zeros(len(points))
        bank = np.zeros(len(points))
        fields = np.zeros(len(points))
        for patch, anchor, tangent, cross in self.patches:
            delta = points - anchor
            along, across = delta @ tangent, delta @ cross
            weight = np.exp(-((along / patch["length"]) ** 2 + (across / patch["width"]) ** 2) * 2.4)
            shade = np.maximum(shade, patch["shade"] * weight)
            bank += patch["relief"] * weight
            if patch["id"] == "terrace-verge":
                curved = across + 7 - .085 * np.abs(along)
                strip = ease((patch["length"] * .78 - np.abs(along)) / 3) * ease((6 - np.abs(curved)) / 2)
                fields = np.maximum(fields, rim * strip * (.73 + .27 * np.cos(curved * 2.7)))
        texture = undulation(x, z)
        frost = np.clip(snow * (1 + .13 * texture) - .19 * shade * (1 - snow), 0, 1)
        open_meadow = self.mask("Meadow", points)
        meadow = np.stack([112 + 22 * open_meadow, 136 + 17 * open_meadow, 68 + 12 * open_meadow], axis=-1)
        meadow += fields[:, None] * np.array([39, 24, -14])
        woodland = np.array([78, 121, 65]) - shade[:, None] * np.array([33, 36, 18])
        ground = meadow + (woodland - meadow) * forest[:, None]
        ground += texture[:, None] * np.array([9, 12, 6])
        ground += (np.array([220, 233, 240]) - ground) * frost[:, None]
        soil = np.array([156, 122, 82]) + frost[:, None] * np.array([22, 56, 100])
        soil += texture[:, None] * (12 + 10 * frost[:, None])
        centre = .37 * np.sin(s * .157) + .12 * np.sin(s * .44)
        margin = ease((np.abs(lateral - centre) - self.width(s) + .29 + .49 * texture) / .88)
        color = soil + (ground - soil) * margin[:, None]
        # Keep the original walk surface and cut the shell into the terrain at its edge.
        shoulder = ease((off - self.width(s) - .85) / 2)
        height = self.terrain.samples(points) + (.24 + shoulder * (.085 * texture + bank)) * blend - .23 * (1 - blend)
        return height, color, blend, rim, shade, frost, margin


def candidate(site, patches, seed):
    rng = np.random.default_rng(seed)
    region = site.region
    motifs = []
    placements = []
    occupied = []
    history = {-1: None, 1: None}
    counters = {p["id"]: 0 for p in patches}
    expected_members = 0
    intentional_gaps = 0
    grade_error = 0.0
    for station in np.arange(site.first + 10, site.last - 8, region["beat"]):
        for side in rng.permutation([-1, 1]):
            s = station + rng.uniform(-5, 5)
            if rng.random() < region["opening"]:
                intentional_gaps += 1
                continue
            tangent = site.location(s + 2) - site.location(s - 2)
            tangent /= np.linalg.norm(tangent)
            cross = tangent[[1, 0]] * [side, -side]
            anchor = site.location(s) + cross * rng.uniform(*region["anchors"])
            if site.reserved(anchor, 6) or site.mask("Rivers", [anchor])[0] > .15:
                continue
            grade = local_slope(site, anchor)
            snow, forest, *_ = site.route.coverage(s)
            biome_weight = {"snow": snow, "forest": forest, "plain": max(0, 1 - snow - forest)}
            supported = [p for p in patches if p["id"] != history[side] and p["grade"][0] <= grade <= p["grade"][1]
                         and biome_weight[p["biome"]] > .10]
            if not supported:
                continue
            weights = np.array([biome_weight[p["biome"]] / (1 + counters[p["id"]]) for p in supported])
            patch = rng.choice(supported, p=weights / weights.sum())
            cluster = []
            expected_members += len(patch["members"])
            for asset, along, lateral, height, breadth in patch["members"]:
                metres = anchor + along * tangent + lateral * cross
                radius = max(.21, height * (.12 if height > 3 else .31)) * breadth
                st, offset = site.coordinates([metres])
                if (st[0] < site.first + 4 or st[0] > site.last - 4 or
                    abs(offset[0]) < region["halfTrail"] + 1.0 + radius or
                    abs(offset[0]) + radius > site.near - 3 or site.reserved(metres, radius) or
                    site.mask("Rivers", [metres])[0] > .12 or local_slope(site, metres) > patch["grade"][1] + .12 or
                    any(np.linalg.norm(metres - other) < radius + other_radius for other, other_radius in occupied)):
                    continue
                yaw = math.degrees(math.atan2(tangent[0], tangent[1])) + rng.uniform(-35, 35)
                cluster.append((asset, metres, height * rng.uniform(.91, 1.09), yaw, breadth))
                occupied.append((metres, radius))
            if len(cluster) < max(2, math.ceil(len(patch["members"]) * .52)) or not any(p[2] > 2.4 for p in cluster):
                if cluster:
                    del occupied[-len(cluster):]
                continue
            grade_error += abs(grade - sum(patch["grade"]) * .5)
            placements.extend(cluster)
            motifs.append((patch, anchor, tangent, cross))
            counters[patch["id"]] += 1
            history[side] = patch["id"]

    foreground = middle = background = 0
    if placements:
        _, off = site.coordinates([item[1] for item in placements])
        foreground = sum(abs(off) < 9)
        middle = sum((abs(off) >= 9) & (abs(off) < 23))
        background = sum(abs(off) >= 23)
    used = sum(n > 0 for n in counters.values())
    repeat = max(counters.values(), default=0) / max(len(motifs), 1)
    retained = len(placements) / max(expected_members, 1)
    score = len(motifs) + 2 * used + 5 * retained + min(foreground, middle, background) * .17 - 4 * repeat - grade_error * .55
    report = dict(score=round(score, 3), patchCounts=counters, depth=[int(foreground), int(middle), int(background)],
                  relationshipRetention=round(retained, 3), dominantPatchShare=round(repeat, 3), openings=int(intentional_gaps))
    return motifs, placements, report


def local_slope(site, point):
    offsets = np.array([[1.25, 0], [-1.25, 0], [0, 1.25], [0, -1.25]])
    y = site.terrain.samples(point + offsets)
    return math.hypot(y[0] - y[1], y[2] - y[3]) / 2.5


def dress_patch_edges(composition, seed):
    site = composition.site
    rng = Random(seed + 43)
    accepted = []
    for patch, anchor, tangent, cross in site.patches:
        plain = patch["biome"] == "plain"
        tall_grass = patch["id"] == "grassy-bend"
        terrace = patch["id"] == "terrace-verge"
        snow = patch["biome"] == "snow"
        # Long sheltered edges and cropped strips use different shapes and spacing.
        ref_s, ref_side = site.coordinates([anchor])
        side = math.copysign(1, ref_side[0])
        verge_offset = min(9, max(4.7, abs(ref_side[0]) * .41))
        verge = site.location(ref_s[0], side * verge_offset)
        growing_strip = low_grass_strip(patch, rng) if terrace else edge_guild(patch, rng)
        for along, across in growing_strip:
            point = verge + along * tangent + across * cross
            station, lateral = site.coordinates([point])
            if not site.first + 8 < station[0] < site.last - 8 or abs(lateral[0]) < site.width(station[0]) + .40:
                continue
            if site.reserved(point, .6) or site.mask("Rivers", [point])[0] > .1:
                continue
            spacing = .42 if terrace else .64
            if any(np.linalg.norm(point - previous) < spacing for previous in accepted):
                continue
            accepted.append(point)
            x, z = map(float, point)
            y, col, blend, _, _, _, _ = site.sample([point])
            if blend[0] < .75:
                continue
            y = float(y[0]) - .035
            if not plain and not snow and rng.random() < .57:
                asset = rng.choices([15, 12, 10, 19], [5, 1, 2, 2])[0]
                composition.items.append([asset, x, y, z, rng.uniform(.30, .83), rng.uniform(0, 360), 1.14])
                continue
            scale = rng.uniform(.17, .4) if plain else rng.uniform(.10, .25)
            if tall_grass:
                scale *= 1.55
            color = (159, 170, 87) if terrace else (138, 163, 71) if plain else (179, 201, 210) if snow else col[0]
            mesh = composition.mesh.part(4, x, z)
            for blade in range(5 if snow else 9):
                composition.mesh.blade(mesh, x + rng.uniform(-.16, .16), y, z + rng.uniform(-.16, .16),
                                       blade * 2.4 + rng.uniform(-.3, .3), rng.uniform(.09, .25),
                                       rng.uniform(.011, .024), scale * rng.uniform(.62, 1.18), shade(color, rng.uniform(.8, 1.11)))
        if patch["id"] == "scree-fringe":
            snow_shelf(composition, verge, tangent, cross, rng)


def low_grass_strip(patch, rng):
    return [(step * .69 + rng.uniform(-.15, .15), .14 + row * 1.46 + .085 * abs(step * .69) + rng.uniform(-.15, .15))
            for row in range(4) for step in range(-int(patch["length"]), int(patch["length"]))]


def edge_guild(patch, rng):
    snow = patch["biome"] == "snow"
    return [(rng.gauss(center, 1.10), rng.gauss(depth, 1.30))
            for center, depth in [(-.46 * patch["length"], .5), (.18 * patch["length"], 1.5), (.47 * patch["length"], 3.7)]
            for _ in range(8 if snow else 18)]


def snow_shelf(composition, verge, tangent, cross, rng):
    site = composition.site
    for along, outward, height, breadth in [(-3, 1.8, 1.08, 2.42), (0, 2.7, .79, 1.63), (2.0, 3.1, .53, 1.24)]:
        point = verge + along * tangent + outward * cross
        station, side = site.coordinates([point])
        y, _, blend, *_ = site.sample([point])
        if abs(side[0]) < site.width(station[0]) + 2.2 or blend[0] < .9:
            continue
        x, z = point
        composition.mesh.volume(composition.mesh.part(1, x, z), x, y[0] - .18, z, breadth,
                                height, breadth * .72, (103, 127, 151), rng, .72, 8, True)


def synthesize(region, palette, profile, points, patches, seed, output):
    config = {**palette, "first": region["first"], "last": region["last"], "seed": seed,
              "formations": [], "nearRadius": region["radius"], "meshStep": .85, "chunk": 34}
    config["grassLayers"] = {**palette["grassLayers"], "seed": seed + 79, "cardSpacingMetres": .47}
    config["grassLayers"]["forest"] = {**palette["grassLayers"]["forest"], "surfaceCoverage": .57}
    site = ExpansionSite(config, points, profile, region, [])
    library = [p for p in patches if p["biome"] in region["biomes"]]
    if len(library) < 3:
        raise ValueError(f"{region['id']} requires three distinct example compositions")
    attempts = [candidate(site, library, seed + i * 1009) for i in range(12)]
    viable = [x for x in attempts if sum(x[2]["patchCounts"].values()) >= 4 and
              sum(n > 0 for n in x[2]["patchCounts"].values()) >= 3 and x[2]["openings"] >= 1 and
              x[2]["dominantPatchShare"] <= .67 and x[2]["relationshipRetention"] >= .48 and
              all(n >= 2 for n in x[2]["depth"])]
    if not viable:
        raise ValueError(f"{region['id']} failed composition checks: {[x[2] for x in attempts]}")
    site.patches, assets, quality = max(viable, key=lambda x: x[2]["score"])
    composition = Composition(site)
    rock_rng = Random(seed)
    for asset, at, size, yaw, breadth in assets:
        y = site.height(*at)
        x, z = map(float, at)
        if asset == -1:
            composition.mesh.volume(composition.mesh.part(1, x, z), x, y - .15, z, size * breadth,
                                    size, size * .8, (116, 141, 157), rock_rng, .82, 9, True)
        else:
            if "forest" in region["biomes"] and "snow" not in region["biomes"] and asset in (5, 6):
                asset = 4
            composition.items.append([asset, x, y - .055, z, size, yaw, breadth])
    composition.floor()
    add_grass(composition)
    dress_patch_edges(composition, seed)
    field_count = dress_fields(composition, seed)
    vista = surrounding_land(composition, patches, seed)
    output.mkdir(parents=True, exist_ok=True)
    for key in [key for key, (_, faces) in composition.mesh.parts.items() if not faces]:
        del composition.mesh.parts[key]
    composition.mesh.save(output / "land.bin")
    keys = ("id", "x", "y", "z", "height", "yaw", "breadth")
    (output / "layout.json").write_text(json.dumps(dict(items=[dict(zip(keys, row)) for row in composition.items])), encoding="utf-8")
    (output / "review.json").write_text(json.dumps(dict(region=region, seed=seed, candidates=len(attempts),
                                                        quality=quality, viewshed=vista, fieldCount=field_count,
                                                        visualStatus="pending"), indent=2), encoding="utf-8")
    write_replacement_footprint(site, output / "replacement.bin")
    with (output / "views.csv").open("w", encoding="utf-8") as file:
        for station in np.linspace(site.first + 18, site.last - 18, 4):
            for direction in (1, -1):
                p = site.location(station)
                target = site.location(station + 15 * direction)
                file.write(f"{region['id']},{station:.1f},{p[0]:.3f},{p[1]:.3f},{target[0]:.3f},{target[1]:.3f}\n")
        for station in np.linspace(site.first + 25, site.last - 25, 3):
            for side in (-1, 1):
                p = site.location(station)
                target = site.location(station + 10, side * 27)
                file.write(f"{region['id']},{station:.1f},{p[0]:.3f},{p[1]:.3f},{target[0]:.3f},{target[1]:.3f}\n")
    print(f"{region['id']}: {quality}, {len(composition.items)} prefab placements")


def write_replacement_footprint(site, path):
    stations = np.linspace(site.first, site.last, math.ceil((site.last - site.first) / 2) + 1)
    sites = np.array([site.location(station) for station in stations])
    lo = np.floor(sites.min(axis=0) - site.near - 2).astype(int)
    hi = np.ceil(sites.max(axis=0) + site.near + 2).astype(int)
    x, z = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
    loc = np.column_stack((x.ravel(), z.ravel()))
    station, offset = site.coordinates(loc)
    quality = site.footprint(loc, station, offset)
    with path.open("wb") as file:
        file.write(struct.pack("<iiii", *lo, x.shape[1], x.shape[0]))
        file.write(np.rint(quality * 255).astype(np.uint8).tobytes())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("region")
    parser.add_argument("output", type=Path)
    parser.add_argument("--seed", type=int)
    args = parser.parse_args()
    def load(path):
        return json.loads(path.read_text(encoding="utf-8-sig"))
    regions = {r["id"]: r for r in load(EXPANSION / "Regions.json")["regions"]}
    if args.region not in regions:
        parser.error(f"unknown region {args.region!r}; choose from {', '.join(regions)}")
    region = regions[args.region]
    palette = load(AUTHORING / "Timberline composition.json")
    profile = load(AUTHORING / "Route profile.json")
    points = load(AUTHORING / "Route spine.json")["points"]
    patches = load(EXPANSION / "Examples.json")["patches"]
    synthesize(region, palette, profile, points, patches, region["seed"] if args.seed is None else args.seed, args.output)


if __name__ == "__main__":
    main()
