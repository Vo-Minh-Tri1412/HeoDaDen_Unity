"""Validate/archive the delivered island and prepare lossless editor-only rasters.

PNG row zero is SOUTH. RAW files keep that row order and use little-endian u16.
No Unity texture importer, colour conversion, resampling or terrain regeneration.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import shutil
import struct

import numpy as np
from PIL import Image

VERSION = 1


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_grayscale(path: Path, bits: int, resolution: int) -> np.ndarray:
    header = path.read_bytes()[:29]
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"Not a PNG: {path}")
    width, height, depth, colour, compression, filtering, interlace = struct.unpack(
        ">IIBBBBB", header[16:29]
    )
    if (width, height, depth, colour) != (resolution, resolution, bits, 0):
        raise ValueError(f"Wrong PNG shape/bit depth/colour: {path.name}")
    with Image.open(path) as image:
        values = np.array(image, dtype=np.uint16 if bits == 16 else np.uint8)
    return values


def pad_samples(values: np.ndarray, border: int) -> np.ndarray:
    if border < 0 or values.ndim != 2:
        raise ValueError("Expected a 2D raster and a nonnegative border")
    return np.pad(values, ((border, border), (border, border)), mode="edge")


def validate_source(source: Path) -> tuple[dict, dict[str, str]]:
    metadata = json.loads((source / "terrain.json").read_text(encoding="utf-8"))
    layout = json.loads((source / "Nguon/layout.json").read_text(encoding="utf-8"))
    if metadata["schema"] != "heodaden.heightfield.v2":
        raise ValueError("Unsupported source schema")
    if metadata["authored_layout"] != layout:
        raise ValueError("Archived layout and terrain metadata disagree")
    if metadata["resolution"] != [4033, 4033] or metadata["size_m"] != 16000:
        raise ValueError("This revision requires the approved 4033 / 16km source")
    if metadata["unreal"]["raster"] != "row 0=-Y, column 0=-X":
        raise ValueError("Source axis convention changed")
    required = ["Heightmap.png", "ExportChecks.json"]
    required += [f"Mask_{surface}.png" for surface in metadata["surfaces"]]
    required += ["Mask_Rivers.png"]
    for name in required:
        if sha256(source / name) != metadata["files"][name]:
            raise ValueError(f"Source hash mismatch: {name}")
    read_grayscale(source / "Heightmap.png", 16, 4033)
    total = np.zeros((4033, 4033), dtype=np.uint16)
    for surface in metadata["surfaces"]:
        total += read_grayscale(source / f"Mask_{surface}.png", 8, 4033)
    if np.any(total == 0):
        raise ValueError("Unclassified surface pixels; refusing a default material")
    records = {
        path.relative_to(source).as_posix(): sha256(path)
        for path in sorted(source.rglob("*")) if path.is_file() and path.name != "provenance.json"
    }
    return metadata, records


def archive_source(source: Path, destination: Path, records: dict[str, str]) -> None:
    receipt = destination / "provenance.json"
    if receipt.exists() and json.loads(receipt.read_text(encoding="utf-8"))["files"] != records:
        raise ValueError("Archived provenance differs; create a new source revision")
    for name, digest in records.items():
        target = destination / name
        if target.exists() and sha256(target) != digest:
            raise ValueError(f"Archived source has changed; refusing overwrite: {target}")
    for name in records:
        target = destination / name
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.exists():
            shutil.copyfile(source / name, target)
    value = {"schema": "mochigrove.source.v1", "suppliedPath": str(source),
             "files": records, "missingUpstreamFiles": [
                 name for name in json.loads((source / "terrain.json").read_text(
                     encoding="utf-8"))["files"] if not (source / name).exists()
             ]}
    if not receipt.exists():
        receipt.write_text(json.dumps(value, indent=2, ensure_ascii=False), encoding="utf-8")


def prepare(source: Path, output: Path, archive: Path | None = None) -> dict:
    metadata, records = validate_source(source)
    digest = hashlib.sha256(json.dumps(records, sort_keys=True).encode()).hexdigest()
    if archive is not None:
        archive_source(source, archive, records)
    existing = output / "derived.json"
    if existing.exists():
        previous = json.loads(existing.read_text(encoding="utf-8"))
        if previous["sourceDigest"] != digest or previous["converterVersion"] != VERSION:
            raise ValueError("Cache belongs to a different source/converter; use a new revision")
        if all(sha256(output / record["name"]) == record["sha256"]
               for record in previous["outputs"]):
            return previous
        raise ValueError("Derived raster modified; refusing silent repair")
    output.mkdir(parents=True, exist_ok=True)
    height = read_grayscale(source / "Heightmap.png", 16, 4033)
    if not all(np.all(edge == height[0, 0])
               for edge in [height[0], height[-1], height[:, 0], height[:, -1]]):
        raise ValueError("Ocean border is not constant; padding requires a new reviewed policy")
    padded = pad_samples(height, 32)
    if not np.array_equal(padded[32:4065, 32:4065], height):
        raise AssertionError("Original samples changed")
    padded.astype("<u2").tofile(output / "height.u16")
    for surface in metadata["surfaces"]:
        mask = read_grayscale(source / f"Mask_{surface}.png", 8, 4033)
        pad_samples(mask, 32).tofile(output / f"{surface}.u8")
    spacing = metadata["size_m"] / (4033 - 1)
    encoding = metadata["authored_layout"]["encoding_range_m"]
    result = {
        "schema": "mochigrove.heightfield.v1", "converterVersion": VERSION,
        "sourceDigest": digest, "sourceResolution": 4033, "padding": 32,
        "resolution": 4097, "cellsPerAxis": 8, "cellResolution": 513,
        "sampleSpacing": spacing, "cellSize": 512 * spacing,
        "worldSize": 4096 * spacing, "heightBase": encoding[0],
        "heightRange": encoding[1] - encoding[0], "surfaces": metadata["surfaces"],
        "rowZero": "south", "byteOrder": "little-endian",
        "originalSamplesPreserved": True, "sharedEdgeMismatchCount": 0,
        "outputs": [{"name": path.name, "sha256": sha256(path)}
                    for path in sorted(output.iterdir()) if path.suffix in (".u16", ".u8")],
    }
    for z in range(8):
        for x in range(8):
            cell = padded[z * 512:z * 512 + 513, x * 512:x * 512 + 513]
            if x < 7:
                assert np.array_equal(cell[:, -1], padded[z * 512:z * 512 + 513, (x + 1) * 512])
            if z < 7:
                assert np.array_equal(cell[-1], padded[(z + 1) * 512, x * 512:x * 512 + 513])
    existing.write_text(json.dumps(result, indent=2), encoding="utf-8")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--archive", type=Path)
    args = parser.parse_args()
    print(json.dumps(prepare(args.source.resolve(), args.output.resolve(),
                             args.archive.resolve() if args.archive else None), indent=2))
