"""Check authored corridor grade and distribution in a generated Blue Corridor mesh file."""
import argparse
import json
import struct
from collections import Counter
from pathlib import Path

import numpy as np

from BuildCorridor import AUTHORING, Route, Terrain


def scan(path, route, station_interval):
    bins = int(route.station[-1] // station_interval) + 1
    coverage = np.zeros((11, bins), dtype=np.int64)
    triangles = Counter()
    cells = set()
    with path.open("rb") as stream:
        count = struct.unpack("<i", stream.read(4))[0]
        for _ in range(count):
            x, z, surface, name_size = struct.unpack("<iiii", stream.read(16))
            cells.add((x, z))
            stream.read(name_size)
            vertices, indices = struct.unpack("<ii", stream.read(8))
            dtype = [("position", "<f4", (3,)), ("color", "u1", (4,))]
            geometry = np.frombuffer(stream.read(vertices * 16), dtype=dtype)
            stream.seek(indices * 4, 1)
            distance, point = route.tree.query(geometry["position"][:, [0, 2]])
            station_bin = np.minimum((route.station[point[distance < 32]] // station_interval).astype(int), bins - 1)
            coverage[surface] += np.bincount(station_bin, minlength=bins)
            triangles[surface] += indices // 3
        if stream.read(1):
            raise ValueError("Unexpected extra bytes in the mesh file")
    return count, sorted(cells), triangles, coverage


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("mesh_file", type=Path)
    parser.add_argument("--profile", type=Path, default=AUTHORING / "Route profile.json")
    parser.add_argument("--route", type=Path, default=AUTHORING / "Route spine.json")
    parser.add_argument("--max-grade", type=float, default=42)
    args = parser.parse_args()
    profile = json.loads(args.profile.read_text(encoding="utf-8"))
    route = Route(profile, json.loads(args.route.read_text(encoding="utf-8"))["points"])
    terrain = Terrain()
    heights = terrain.samples(route.points)
    grade = np.degrees(np.arctan(np.abs(np.diff(heights)) / np.diff(route.station)))
    spacing = 25
    count, cells, triangles, coverage = scan(args.mesh_file, route, spacing)
    expected = []
    for i in range(coverage.shape[1] - 1):
        selection = (route.station >= i * spacing) & (route.station < (i + 1) * spacing)
        if all(not route.preserve(x, z, 8) for x, z in route.points[selection]):
            expected.append(i)
    missing = {}
    for surface, label in ((0, "Trail"), (2, "Canopy"), (4, "Ground cover"), (7, "Ground paint")):
        locations = [i * spacing for i in expected if coverage[surface, i] == 0]
        if locations:
            missing[label] = locations
    print(json.dumps({
        "lengthMetres": round(float(route.station[-1]), 1),
        "grade95Degrees": round(float(np.percentile(grade, 95)), 1),
        "maximumGradeDegrees": round(float(grade.max()), 1),
        "meshSections": count,
        "triangles": sum(triangles.values()),
        "streamedCellsXZ": cells,
        "checkedBins": len(expected),
        "intervalMetres": spacing,
        "missingSurfaceAtStationMetres": missing,
    }, indent=2))
    if missing or grade.max() > args.max_grade:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
