"""Fit sample-inspired field blocks to dry valley benches without moving the creek or route."""
import math
from random import Random

import numpy as np

from BuildCorridor import shade


def dress_fields(composition, seed):
    site = composition.site
    rng = Random(seed + 5167)
    count = 0
    for station, side, offset, length, rows in site.region.get("fields", []):
        tangent = site.location(station + 3) - site.location(station - 3)
        tangent /= np.linalg.norm(tangent)
        outward = tangent[[1, 0]] * [side, -side]
        center = site.location(station) + outward * offset
        along, across = np.meshgrid(np.linspace(-length * .5, length * .5, math.ceil(length) + 1),
                                    np.arange(rows * 5 + 1) * .52)
        across += .004 * along * along + .36 * np.sin(along * .23)
        points = center + along.ravel()[:, None] * tangent + across.ravel()[:, None] * outward
        height, _, blend, *_ = site.sample(points)
        _, lateral = site.coordinates(points)
        wet = site.mask("Rivers", points)
        valid = (blend > .91) & (wet < .03) & (abs(lateral) > site.region["halfTrail"] + 3.5)
        if valid.mean() < .73:
            continue
        rise = .11 + .16 * ((np.arange(along.shape[0]) % 5) / 4)
        height += np.repeat(rise, along.shape[1])
        for row in range(along.shape[0] - 1):
            a = row * along.shape[1]
            b = a + along.shape[1]
            for j in range(along.shape[1] - 1):
                corners = [a+j, b+j, b+j+1, a+j+1]
                if not all(valid[k] for k in corners) or max(height[corners]) - min(height[corners]) > .65:
                    continue
                part = composition.mesh.part(7, *points[a+j])
                color = (157, 126, 78) if row % 5 < 1 else (153, 155, 81) if (row // 5) % 2 == 0 else (173, 151, 87)
                vertices = []
                for k in corners:
                    x, z = points[k]
                    vertices.append(composition.mesh.vertex(part, (x, height[k], z), shade(color, rng.uniform(.90, 1.08))))
                # Orient consistently for either side of the route.
                if side == 1:
                    vertices.reverse()
                composition.mesh.quad(part, *vertices)
            for j in range(2, along.shape[1] - 2):
                k = a + j
                if not valid[k]:
                    continue
                x, z = points[k]
                if row % 5 == 0 and j % 3 != 0:
                    rock = composition.mesh.part(1, x, z)
                    size = rng.uniform(.15, .37)
                    composition.mesh.volume(rock, x, height[k] - .18, z, size * 1.45, size * .64, size,
                                            (120, 115, 90), rng, 0, 7, True)
                elif row % 5 in (2, 4):
                    crop = composition.mesh.part(4, x, z)
                    color = (174, 188, 91) if (row // 5) % 2 == 0 else (189, 176, 93)
                    for stem in range(7):
                        composition.mesh.blade(crop, x + rng.uniform(-.28, .28), height[k] - .025,
                                               z + rng.uniform(-.27, .27), stem * 2.4, rng.uniform(.08, .19),
                                               rng.uniform(.015, .023), rng.uniform(.24, .43), shade(color, rng.uniform(.8, 1.08)))
        count += 1
    return count
