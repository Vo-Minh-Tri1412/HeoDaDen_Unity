"""Compose the slopes and valleys visible from the route on the original island terrain."""
import math

import numpy as np
from scipy.ndimage import binary_dilation, distance_transform_edt
from scipy.spatial import cKDTree

from BuildCorridor import GRID, WORLD_MIN


def soft(value):
    value = np.clip(value, 0, 1)
    return value * value * (3 - 2 * value)


def habitat(site, points, stations, lateral, grade):
    route_snow, route_forest = site.climate(stations, points)
    snow = site.mask("Snow", points)
    forest = site.mask("Forest", points)
    meadow = site.mask("Meadow", points)
    contact = soft((160 - np.abs(lateral)) / 112)
    snow = np.maximum(snow, route_snow * contact)
    forest = np.maximum(forest * 1.6, route_forest * contact).clip(0, 1) * (1 - snow)
    mask = 1 - soft(site.mask("Rivers", points) / .16)
    x, z = points.T
    beds = soft(.48 + .40 * np.sin(x * .027 + z * .017) * np.cos(x * .010 - z * .037)
                 + .21 * np.sin(x * .072 + z * .084))
    ridge = np.maximum(soft((grade - .35) / .68), site.mask("Rock", points) * .8)
    tundra = np.maximum(site.mask("Tundra", points), 1 - soft((np.maximum(meadow, forest) - .07) / .4))
    meadow_color = np.array([114, 137, 75]) + beds[:, None] * np.array([25, 22, 10])
    woodland_color = np.array([60, 95, 56]) + beds[:, None] * np.array([35, 36, 19])
    color = meadow_color + (woodland_color - meadow_color) * forest[:, None]
    color += (np.array([131, 146, 151]) + beds[:, None] * np.array([15, 13, 8]) - color) * tundra[:, None]
    color += (np.array([186, 210, 223]) + beds[:, None] * np.array([29, 22, 16]) - color) * snow[:, None]
    color += (np.array([110, 128, 135]) - color) * ridge[:, None] * (.58 + snow[:, None] * .12)
    return color, snow, forest, meadow, beds, mask


def surrounding_land(composition, patches, seed):
    site = composition.site
    radius = site.region["viewRadius"]
    rng = np.random.default_rng(seed + 8909)
    seen = set()
    lattice = 15
    distances = np.arange(20, radius, 8)
    yaw = np.arange(0, math.tau, .063)
    directions = np.stack((np.cos(yaw), np.sin(yaw)), axis=-1)
    for station in np.arange(site.first + 8, site.last, 30):
        for across in (-5, 5):
            eye = site.location(station, across)
            grade_y = site.terrain.point(*eye) + 2.5
            rays = eye + directions[:, None, :] * distances[None, :, None]
            height = site.terrain.samples(rays.reshape(-1, 2)).reshape(rays.shape[:2])
            elevation = (height - grade_y) / distances
            horizon = np.maximum.accumulate(elevation, axis=1)
            seen.update(map(tuple, np.floor(rays[elevation >= horizon - .029] / lattice).astype(int)))
    if not seen:
        raise ValueError("No surrounding landscape is visible from the route")
    ids = np.array(sorted(seen))
    low, high = ids.min(0) - 4, ids.max(0) + 4
    reached = np.zeros(tuple(high - low + 1), dtype=bool)
    reached[tuple((ids - low).T)] = True
    coverage = distance_transform_edt(binary_dilation(reached, iterations=3))
    points = (ids + .5) * lattice
    walk = cKDTree([site.location(station) for station in np.arange(site.first, site.last + 2, 3)])
    distances, _ = walk.query(points)

    # Keep the size of the paint lattice independent of the detailed corridor shell.
    tiles = 12
    lo, hi = np.floor((np.stack([low, high]) * lattice - WORLD_MIN) / (GRID * tiles)).astype(int)
    for i in range(lo[0], hi[0] + 1):
        for j in range(lo[1], hi[1] + 1):
            xx, zz = np.meshgrid(np.arange(i * tiles, i * tiles + tiles + 1), np.arange(j * tiles, j * tiles + tiles + 1))
            grid = np.stack((xx.ravel(), zz.ravel()), -1) * GRID + WORLD_MIN
            bins = (np.floor(grid / lattice).astype(int) - low).clip([0, 0], high - low)
            alpha = soft(coverage[tuple(bins.T)] / 3.8)
            if not np.any(alpha):
                continue
            heights = site.terrain.samples(grid)
            grade = np.hypot(*np.gradient(heights.reshape(tiles + 1, tiles + 1), GRID)).ravel()
            s, off = site.coordinates(grid)
            color, _, _, _, _, dry = habitat(site, grid, s, off, grade)
            distance, _ = walk.query(grid)
            alpha *= dry * soft((distance - site.near + 10) / 14)
            for spot in site.keep_out:
                alpha *= soft((np.linalg.norm(grid - spot["at"], axis=1) - spot["radius"]) / 8)
            if not np.any(alpha > .07):
                continue
            mesh = composition.mesh.part(5, *grid[len(grid) // 2])
            vertices = [composition.mesh.vertex(mesh, (x, y + .29, z), c, round(a * 255))
                        for (x, z), y, c, a in zip(grid, heights, color, alpha)]
            rows = np.arange(len(grid)).reshape((tiles + 1, tiles + 1))
            for row in range(tiles):
                for column in range(tiles):
                    corners = [rows[row, column], rows[row + 1, column], rows[row + 1, column + 1], rows[row, column + 1]]
                    if max(alpha[k] for k in corners) > .07:
                        composition.mesh.quad(mesh, *(vertices[k] for k in corners))

    # Coherent stands serve as midground masses. The center-to-edge tree proportions come from the source patches.
    s, off = site.coordinates(points)
    grade = hill_grade(site, points)
    _, snow, forest, meadow, beds, dry = habitat(site, points, s, off, grade)
    cover = np.clip(.13 + .39 * beds + .64 * forest + .38 * snow - meadow * .41 - grade * .43, 0, .93)
    occupied = set()
    stands = 0
    crowns = 0
    for point, distance, winter, canopy, green, suit, water, slope in zip(points, distances, snow, forest, meadow, cover, dry, grade):
        if distance < site.near - 7 or water < .75 or slope > .92 or rng.random() > suit or site.reserved(point, 4):
            continue
        if winter < .18 and canopy < .17 and green < .25:
            continue
        biome = "snow" if winter > .42 else "forest" if canopy > .29 and green < .57 else "plain"
        choices = [patch for patch in patches if patch["biome"] == biome]
        if not choices:
            continue
        patch = rng.choice(choices)
        angle = rng.uniform(0, math.tau)
        tangent = np.array([math.cos(angle), math.sin(angle)])
        cross = tangent[::-1] * [1, -1]
        overstory = [(asset, along, lateral, height, breadth) for asset, along, lateral, height, breadth in patch["members"] if height > 2.5]
        scale = rng.uniform(.84, 1.11)
        placed = False
        for asset, along, lateral, height, breadth in overstory:
            at = point + (along * tangent + lateral * cross) * .83
            dist, _ = walk.query(at)
            cell = tuple(np.floor(at / (3.7 if biome == "plain" else 3.1)).astype(int))
            if cell in occupied or dist < site.near - 10 or site.reserved(at, 3) or site.mask("Rivers", [at])[0] > .16:
                continue
            if hill_grade(site, np.array([at]))[0] > 1.02:
                continue
            occupied.add(cell)
            x, z = map(float, at)
            y = site.terrain.point(x, z) - .10
            h = height * scale
            if biome == "forest" and asset in (5, 6):
                asset = 4
            if dist < site.region["meshTreeRadius"]:
                composition.items.append([asset, x, y, z, h, math.degrees(angle), breadth])
            else:
                silhouette = 2 + asset % 3 if biome == "snow" else asset % 2
                crown_cards(composition, x, y, z, h, breadth, angle, silhouette, rng)
            crowns += 1
            placed = True
        stands += int(placed)
    return {"visibleLatticeCells": len(seen), "vistasMetres": radius, "standCount": stands, "crownCount": crowns}


def hill_grade(site, points):
    dx = site.terrain.samples(points + [2, 0]) - site.terrain.samples(points - [2, 0])
    dz = site.terrain.samples(points + [0, 2]) - site.terrain.samples(points - [0, 2])
    return np.hypot(dx, dz) / 4


def crown_cards(composition, x, y, z, height, breadth, yaw, silhouette, rng):
    target = composition.mesh.part(20 + silhouette, x, z)
    tint = rng.integers(199, 232)
    for angle in (yaw, yaw + math.pi / 2):
        dx = math.cos(angle) * height * breadth * (.47 if silhouette < 2 else .31)
        dz = math.sin(angle) * height * breadth * (.47 if silhouette < 2 else .31)
        k = composition.mesh.vertex(target, (x - dx, y, z - dz), (tint,) * 3)
        composition.mesh.vertex(target, (x + dx, y, z + dz), (tint,) * 3)
        composition.mesh.vertex(target, (x + dx, y + height, z + dz), (tint,) * 3)
        composition.mesh.vertex(target, (x - dx, y + height, z - dz), (tint,) * 3)
        composition.mesh.quad(target, k, k + 1, k + 2, k + 3)
