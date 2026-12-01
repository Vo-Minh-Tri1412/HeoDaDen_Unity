"""Bake the north-up v004 map from the same source rasters as the Unity terrain import."""

import hashlib
import json
from pathlib import Path
import re

import numpy as np
from PIL import Image, ImageFilter
import yaml


MODULE = Path(__file__).resolve().parents[1]
ROOT = MODULE.parents[2]
SOURCE = ROOT / "SourceArt/WorldIsland/v004"
OUTPUT = MODULE / "Authoring"
ISLAND_DEFINITION = ROOT / "Assets/MochiGrove/World/Authoring/v004/IslandDefinition.asset"
MAP_SIZE = 2048
BIOME_SIZE = 512
SEA_LEVEL = 0

# Byte values match the runtime MapBiome enum. Colors are a cartographic palette.
BIOMES = {
    "Snow": (2, (214, 228, 238)),
    "Rock": (3, (113, 103, 111)),
    "Arid": (4, (174, 127, 77)),
    "Forest": (5, (47, 106, 67)),
    "Meadow": (6, (130, 164, 78)),
    "Sand": (7, (201, 181, 130)),
    "Tundra": (8, (142, 144, 110)),
}


def read_raster(name, metadata):
    path = SOURCE / name
    if hashlib.sha256(path.read_bytes()).hexdigest() != metadata["files"][name]:
        raise ValueError(f"Source hash mismatch: {name}")
    with Image.open(path) as image:
        raster = np.asarray(image)
    if raster.shape != tuple(reversed(metadata["resolution"])):
        raise ValueError(f"Unexpected source resolution: {name}")
    return raster


def sample_coordinates(size, world_size, source_size, source_resolution):
    # Pixel centers cover the padded Unity grid. Repeat the source edge just as the island importer does.
    unit = (np.arange(size, dtype=np.float32) + 0.5) / size - 0.5
    return np.clip((unit * (world_size / source_size) + 0.5) * (source_resolution - 1),
                   0, source_resolution - 1)


def resample(raster, coordinates):
    lower = np.floor(coordinates).astype(np.intp)
    upper = np.minimum(lower + 1, raster.shape[0] - 1)
    weight = (coordinates - lower).astype(np.float32)
    left = raster[lower[:, None], lower].astype(np.float32)
    right = raster[lower[:, None], upper].astype(np.float32)
    bottom = left + (right - left) * weight
    left = raster[upper[:, None], lower].astype(np.float32)
    right = raster[upper[:, None], upper].astype(np.float32)
    top = left + (right - left) * weight
    return bottom + (top - bottom) * weight[:, None]


def terrain_color(elevation, masks, world_size):
    land = elevation >= SEA_LEVEL
    extent = elevation.shape + (3,)
    color = np.zeros(extent, dtype=np.float32)
    total = np.zeros(elevation.shape, dtype=np.float32)
    for surface, mask in masks.items():
        color += mask[..., None] * np.array(BIOMES[surface][1], dtype=np.float32)
        total += mask
    color /= np.maximum(total, 1)[..., None]

    # Meter-based relief under a north-west light, with faint 100 m and 500 m contours.
    dz, dx = np.gradient(elevation, world_size / elevation.shape[0])
    light = (0.52 * dx + 0.59 - 0.62 * dz) / np.sqrt(1 + dx * dx + dz * dz)
    color *= (0.75 + 0.38 * np.clip(light, -0.3, 1))[..., None]
    for interval, strength in ((100, 9), (500, 17)):
        delta = np.abs((elevation + interval / 2) % interval - interval / 2)
        width = np.clip(np.hypot(dx, dz) * (world_size / elevation.shape[0]), 1.5, 9)
        color -= (strength * np.clip(1 - delta / width, 0, 1))[..., None]

    deep = np.array((20, 20, 37), dtype=np.float32)
    shallow = np.array((34, 69, 86), dtype=np.float32)
    coast = np.clip(1 + elevation / 120, 0, 1)[..., None]
    water = deep + (shallow - deep) * coast ** 2
    # Paint the shoreline on the water side so fine islands remain visible.
    water += np.clip(1 + elevation / 10, 0, 1)[..., None] * (16, 36, 41)
    return np.clip(np.where(land[..., None], color, water), 0, 255).astype(np.uint8)


def river_color(river, elevation):
    # The source is a cartographic drainage sketch; widen by one pixel for small minimaps.
    alpha = Image.fromarray(np.clip(river, 0, 255).astype(np.uint8))
    alpha = np.asarray(alpha.filter(ImageFilter.MaxFilter(3)))
    overlay = np.zeros(river.shape + (4,), dtype=np.uint8)
    overlay[..., :3] = (47, 159, 203)
    overlay[..., 3] = np.where(elevation >= SEA_LEVEL, alpha * 0.82, 0).astype(np.uint8)
    return overlay


def biome_raster(elevation, masks, coordinates):
    # Sample at the centers of the lower-resolution lookup grid, with row zero south.
    weights = [resample(raster, coordinates) for raster in masks.values()]
    codes = np.array([BIOMES[name][0] for name in masks], dtype=np.uint8)
    return np.where(resample(elevation, coordinates) >= SEA_LEVEL, codes[np.argmax(weights, axis=0)],
                    np.uint8(1))


def unity_guid(path):
    return re.search(r"^guid: (\w+)$", path.read_text(), re.MULTILINE)[1]


def unity_rect(min_x, max_x, min_z, max_z):
    return (f"{{serializedVersion: 2, x: {min_x:.9g}, y: {min_z:.9g}, "
            f"width: {max_x - min_x:.9g}, height: {max_z - min_z:.9g}}}")


def definition_text(layout, definition, world_size):
    texture_guid = unity_guid(OUTPUT / "IslandV004Cartography.png.meta")
    river_guid = unity_guid(OUTPUT / "IslandV004Rivers.png.meta")
    raster_guid = unity_guid(OUTPUT / "IslandV004Biomes.bytes.meta")
    script_guid = unity_guid(MODULE / "Runtime/PlayerMapDefinition.cs.meta")
    half = world_size / 2
    lines = [
        "%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!114 &11400000",
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: 0}",
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        f"  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}",
        "  m_Name: IslandV004Map",
        "  m_EditorClassIdentifier: MochiGrove.PlayerMap.Runtime::MochiGrove.PlayerMap.Runtime.PlayerMapDefinition",
        f"  islandId: {definition['islandId']}",
        f"  texture: {{fileID: 2800000, guid: {texture_guid}, type: 3}}",
        f"  riverOverlay: {{fileID: 2800000, guid: {river_guid}, type: 3}}",
        f"  worldBounds: {unity_rect(-half, half, -half, half)}",
        f"  biomeRaster: {{fileID: 4900000, guid: {raster_guid}, type: 3}}",
        f"  biomeRasterSize: {BIOME_SIZE}",
        "  regions:",
    ]
    for region in layout["review_regions"]:
        label = json.dumps(region["label"], ensure_ascii=False)
        lines.extend([f"  - id: {region['id']}", f"    label: {label}",
                      f"    worldBounds: {unity_rect(*region['bounds_m'])}"])

    lines.append("  pointsOfInterest:")
    for source_key, poi_id, label in (
        ("city", "central_plateau", "Cao địa trung tâm"),
        ("fossil_valley", "fossil_valley", "Thung lũng hóa thạch"),
    ):
        x, z = layout[source_key]["center_m"]
        lines.extend([f"  - id: {poi_id}", f"    label: {label}", "    kind: 0",
                      f"    worldXZ: {{x: {x}, y: {z}}}"])
    return "\n".join(lines) + "\n"


def main():
    metadata = json.loads((SOURCE / "terrain.json").read_text(encoding="utf-8"))
    layout = metadata["authored_layout"]
    if metadata["unreal"]["raster"] != "row 0=-Y, column 0=-X":
        raise ValueError("Unexpected source raster orientation")
    if metadata["surfaces"] != list(BIOMES):
        raise ValueError("Terrain surfaces differ from the cartographic palette")

    definition = yaml.safe_load(ISLAND_DEFINITION.read_text().split("MonoBehaviour:", 1)[1])
    if [definition["heightBase"], definition["heightBase"] + definition["heightRange"]] != layout["encoding_range_m"]:
        raise ValueError("Unity elevation decoding differs from the source layout")
    world_size = definition["cellsPerAxis"] * (definition["cellResolution"] - 1) * definition["sampleSpacing"]
    source_size = metadata["size_m"]
    source_resolution = metadata["resolution"][0]
    if metadata["resolution"] != [source_resolution, source_resolution] or source_size > world_size:
        raise ValueError("Unexpected source extent for the Unity grid")

    map_coordinates = sample_coordinates(MAP_SIZE, world_size, source_size, source_resolution)
    biome_coordinates = sample_coordinates(BIOME_SIZE, world_size, source_size, source_resolution)
    raw_height = read_raster("Heightmap.png", metadata)
    if raw_height.dtype != np.uint16:
        raise ValueError("Expected a 16-bit heightmap")
    elevation = raw_height.astype(np.float32) * (definition["heightRange"] / 65535) + definition["heightBase"]
    masks = {name: read_raster(f"Mask_{name}.png", metadata) for name in BIOMES}
    map_height = resample(elevation, map_coordinates)
    map_masks = {name: resample(raster, map_coordinates) for name, raster in masks.items()}
    rivers = resample(read_raster("Mask_Rivers.png", metadata), map_coordinates)

    base = terrain_color(map_height, map_masks, world_size)
    overlay = river_color(rivers, map_height)
    biomes = biome_raster(elevation, masks, biome_coordinates)
    asset = definition_text(layout, definition, world_size)

    # PNG row zero is visually north; runtime biome bytes stay in south-first UV order.
    Image.fromarray(base[::-1]).save(OUTPUT / "IslandV004Cartography.png", optimize=True)
    Image.fromarray(overlay[::-1]).save(OUTPUT / "IslandV004Rivers.png", optimize=True)
    (OUTPUT / "IslandV004Biomes.bytes").write_bytes(biomes.tobytes())
    (OUTPUT / "IslandV004Map.asset").write_text(asset, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
