"""Download Fab assets from resolved signed URLs and stage them with provenance.

Usage:
    python Tools/AssetMcp/fab/fab_stage.py <urls.tsv> [--pack 17_Megascans_Fab] [--import-root Assets/ThirdParty/Megascans]

<urls.tsv> is the output of fab_resolve_downloads.js (slug, listing uid, file name, signed url). Each asset is
downloaded into a fresh temp directory outside the repository, hashed, then copied to
SourceArt/Vendor/RealisticEnvironment/<pack>/<slug>/ and <import-root>/<slug>/ with a PROVENANCE.json.
Public listing metadata (title, seller, license tiers) is read from Fab's public listing endpoint.
Nothing is executed from downloaded files.
"""
import argparse
import datetime
import hashlib
import json
import os
import shutil
import sys
import tempfile
import urllib.request

UA = {"User-Agent": "MochiGrove-asset-stage/1.0", "Accept": "application/json"}


def listing_meta(uid):
    try:
        req = urllib.request.Request(f"https://www.fab.com/i/listings/{uid}", headers=UA)
        return json.loads(urllib.request.urlopen(req, timeout=30).read())
    except Exception:
        return {}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("urls")
    parser.add_argument("--pack", default="17_Megascans_Fab")
    parser.add_argument("--import-root", default="Assets/ThirdParty/Megascans")
    args = parser.parse_args()

    vendor_root = os.path.join("SourceArt", "Vendor", "RealisticEnvironment", args.pack)
    os.makedirs(vendor_root, exist_ok=True)
    os.makedirs(args.import_root, exist_ok=True)
    work = tempfile.mkdtemp(prefix="fab-stage-")
    failures = 0
    for line in open(args.urls, encoding="utf-8"):
        parts = line.rstrip("\n").split("\t")
        if len(parts) < 4 or not parts[3].startswith("https://"):
            print("skip", parts[:3]); continue
        slug, uid, name, url = parts[:4]
        ext = os.path.splitext(name)[1]
        temp = os.path.join(work, slug + ext)
        try:
            urllib.request.urlretrieve(url, temp)
        except Exception as error:
            print("FAIL", slug, error); failures += 1; continue
        data = open(temp, "rb").read()
        meta = listing_meta(uid)
        provenance = {
            "provider": "Fab",
            "seller": (meta.get("user") or {}).get("sellerName") or "unknown",
            "listing_uid": uid,
            "title": meta.get("title", slug),
            "source_url": f"https://www.fab.com/listings/{uid}",
            "license": "Fab Standard License (https://www.fab.com/eula)",
            "license_tiers": [f"{l.get('slug')}:{(l.get('priceTier') or {}).get('price')}" for l in meta.get("licenses", [])],
            "file": slug + ext,
            "original_file": name,
            "sha256": hashlib.sha256(data).hexdigest(),
            "bytes": len(data),
            "retrieved_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        }
        for root in (vendor_root, args.import_root):
            folder = os.path.join(root, slug)
            os.makedirs(folder, exist_ok=True)
            shutil.copyfile(temp, os.path.join(folder, slug + ext))
            with open(os.path.join(folder, "PROVENANCE.json"), "w", encoding="utf-8") as handle:
                json.dump(provenance, handle, indent=1, ensure_ascii=False)
        os.remove(temp)
        print("ok", slug, provenance["title"], len(data))
    shutil.rmtree(work, ignore_errors=True)
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
