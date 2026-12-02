"""Stage a Unity Asset Store .unitypackage into SourceArt without importing it into the project.

A .unitypackage is a gzip tar: one folder per asset GUID holding `pathname` (project path), `asset` (file bytes) and
`asset.meta`. This script lists or extracts it into a staging folder, keeps the .meta files (GUIDs stay stable if the
asset is imported later) and writes PROVENANCE.json with the package SHA-256.

Usage:
  python -I stage_unitypackage.py list  <package.unitypackage>
  python -I stage_unitypackage.py stage <package.unitypackage> <out_dir> --url <listing url> --publisher <name>
                                        [--license "Standard Unity Asset Store EULA"] [--only <path prefix> ...]
The package is read as untrusted data: absolute paths and '..' segments are rejected, nothing is executed.
"""
import argparse, hashlib, json, os, sys, tarfile, datetime


def entries(package):
    with tarfile.open(package, "r:gz") as tar:
        members = {m.name: m for m in tar.getmembers() if m.isfile()}
        guids = sorted({name.split("/")[0] for name in members})
        for guid in guids:
            path_member = members.get(guid + "/pathname")
            if not path_member:
                continue
            path = tar.extractfile(path_member).read().decode("utf-8").splitlines()[0].strip().replace("\\", "/")
            yield tar, members, guid, path


def safe(path):
    parts = path.split("/")
    return path and not path.startswith("/") and ":" not in parts[0] and ".." not in parts


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("mode", choices=["list", "stage"])
    ap.add_argument("package")
    ap.add_argument("out", nargs="?")
    ap.add_argument("--url", default="")
    ap.add_argument("--publisher", default="")
    ap.add_argument("--license", default="Standard Unity Asset Store EULA")
    ap.add_argument("--only", nargs="*", default=[])
    a = ap.parse_args()

    if a.mode == "list":
        for _, members, guid, path in entries(a.package):
            size = members[guid + "/asset"].size if guid + "/asset" in members else 0
            print(f"{size:>12}  {path}")
        return

    if not a.out:
        sys.exit("stage needs <out_dir>")
    out = os.path.abspath(a.out)
    files_dir = os.path.join(out, "files")
    os.makedirs(files_dir, exist_ok=True)
    staged, skipped = [], []
    for tar, members, guid, path in entries(a.package):
        if not safe(path):
            skipped.append(path)
            continue
        if a.only and not any(path.startswith(p) for p in a.only):
            continue
        target = os.path.normpath(os.path.join(files_dir, path))
        if not target.startswith(files_dir + os.sep):
            skipped.append(path)
            continue
        asset = members.get(guid + "/asset")
        meta = members.get(guid + "/asset.meta")
        if asset:
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with open(target, "wb") as f:
                f.write(tar.extractfile(asset).read())
        else:
            os.makedirs(target, exist_ok=True)  # folder entry
        if meta:
            with open(target + ".meta", "wb") as f:
                f.write(tar.extractfile(meta).read())
        staged.append(path)

    provenance = {
        "source": "Unity Asset Store",
        "listingUrl": a.url,
        "publisher": a.publisher,
        "license": a.license,
        "package": os.path.basename(a.package),
        "packageSha256": sha256(a.package),
        "stagedAt": datetime.datetime.now().isoformat(timespec="seconds"),
        "files": len(staged),
        "skippedUnsafePaths": skipped,
    }
    with open(os.path.join(out, "PROVENANCE.json"), "w", encoding="utf-8") as f:
        json.dump(provenance, f, indent=2)
    print(json.dumps({k: v for k, v in provenance.items() if k != "skippedUnsafePaths"}, indent=2))
    if skipped:
        print("skipped unsafe paths:", len(skipped))


if __name__ == "__main__":
    main()
