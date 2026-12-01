"""Verify and copy the model packages needed by the active ecosystem samples."""
from __future__ import annotations

import argparse
import csv
import json
from pathlib import Path
from shutil import copyfile
from urllib.parse import unquote, urlsplit

from prepare_source import sha256


def dependencies(model):
    if model.suffix.lower() == ".glb":
        return []
    gltf = json.loads(model.read_text(encoding="utf-8"))
    external = []
    for node in gltf.get("buffers", []) + gltf.get("images", []):
        uri = node.get("uri", "")
        if not uri or uri.startswith("data:"):
            continue
        url = urlsplit(uri)
        path = (model.parent / unquote(url.path)).resolve()
        if url.scheme or url.netloc or url.query or url.fragment or not path.is_relative_to(model.parent):
            raise ValueError(f"Model references a file outside the package: {model.name}")
        external.append(path)
    return sorted(set(external))


def prepare(profiles, vendor, destination, bindings):
    if bindings.exists():
        raise FileExistsError(bindings)
    profile = json.loads(profiles.read_text(encoding="utf-8"))
    names = sorted({asset for sample in profile["samples"] for layer in sample["layers"] for asset in layer["assets"]})
    packages = []
    for name in names:
        sources = list(vendor.glob(f"*/{name}"))
        if len(sources) != 1:
            raise ValueError(f"Expected exactly one source package for {name}")
        source = sources[0].resolve()
        receipt = source / "PROVENANCE.json"
        data = json.loads(receipt.read_text(encoding="utf-8"))
        if data["license"] not in ("CC0-1.0", "CC-BY-4.0"):
            raise ValueError(f"Licensing is outside the sample policy: {name}")
        license_files = sorted(source.glob("LICENSE*"))
        if not license_files and not data.get("attribution"):
            raise ValueError(f"Missing license information for {name}")
        model, = sorted(path for path in source.glob("*") if path.suffix.lower() in (".glb", ".gltf"))
        expected = {record["path"]: record["sha256"] for record in data["files"]}
        files = [model, *dependencies(model)]
        for file in files:
            if expected.get(file.relative_to(source).as_posix()) != sha256(file):
                raise ValueError(f"Provenance hash failed for {file}")
        output = destination / name
        for file in [*files, receipt, *license_files]:
            target = output / file.relative_to(source)
            if target.exists() and sha256(target) != sha256(file):
                raise FileExistsError(f"Existing Unity asset differs: {target}")
        packages.append((name, source, output, model, [*files, receipt, *license_files]))
    with bindings.open("x", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["asset", "model"])
        for name, source, output, model, files in packages:
            for file in files:
                target = output / file.relative_to(source)
                target.parent.mkdir(parents=True, exist_ok=True)
                if not target.exists():
                    copyfile(file, target)
            writer.writerow([name, (output / model.relative_to(source)).as_posix()])
    print(f"Verified {len(packages)} existing source packages for runtime import.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for arg in ("profile", "vendor", "destination", "bindings"):
        parser.add_argument("--" + arg, type=Path, required=True)
    args = parser.parse_args()
    prepare(args.profile, args.vendor, args.destination, args.bindings)
