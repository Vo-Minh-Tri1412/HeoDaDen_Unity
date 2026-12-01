#!/usr/bin/env python3
"""Local stdio MCP server and download helpers for CC0 Poly Haven, AmbientCG, and Sketchfab license checks."""

from __future__ import annotations

import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from mcp.server.fastmcp import FastMCP

USER_AGENT = "TheBlue-HeoDaDen-AssetMcp/1.0 (Unity6 URP)"
POLYHAVEN_API = "https://api.polyhaven.com"
AMBIENTCG_API = "https://ambientcg.com/api/v2/full_json"
SKETCHFAB_API = "https://api.sketchfab.com/v3"

CC0_SUMMARY = (
    "CC0 1.0 Universal (CC0 1.0) Public Domain Dedication\n"
    "https://creativecommons.org/publicdomain/zero/1.0/\n\n"
    "The person who associated a work with this deed has dedicated the work to the public domain\n"
    "by waiving all of his or her rights to the work worldwide under copyright law, including all\n"
    "related and neighboring rights, to the extent allowed by law.\n"
)

mcp = FastMCP("pbr-assets")


def _log(msg: str) -> None:
    print(f"[pbr-assets] {msg}", file=sys.stderr, flush=True)


def _http_get_json(url: str, headers: dict[str, str] | None = None, timeout: float = 30.0, retries: int = 3) -> Any:
    req_headers = {"User-Agent": USER_AGENT, "Accept": "application/json"}
    if headers:
        req_headers.update(headers)
    last_err: Exception | None = None
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers=req_headers)
            with urllib.request.urlopen(req, timeout=timeout) as resp:
                return json.loads(resp.read().decode("utf-8"))
        except Exception as exc:
            last_err = exc
            if attempt < retries - 1:
                time.sleep(1.0 * (attempt + 1))
    raise RuntimeError(f"GET JSON failed for {url}: {last_err}")


def _download_file(url: str, dest: Path, timeout: float = 120.0, retries: int = 3) -> dict[str, Any]:
    dest.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = dest.with_name(dest.name + ".part")
    last_err: Exception | None = None
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            h = hashlib.sha256()
            size = 0
            with urllib.request.urlopen(req, timeout=timeout) as resp, open(tmp_path, "wb") as out:
                while True:
                    chunk = resp.read(1024 * 256)
                    if not chunk:
                        break
                    out.write(chunk)
                    h.update(chunk)
                    size += len(chunk)
            if size == 0:
                raise RuntimeError(f"Downloaded 0 bytes from {url}")
            os.replace(tmp_path, dest)
            return {"bytes": size, "sha256": h.hexdigest()}
        except Exception as exc:
            last_err = exc
            if tmp_path.exists():
                try:
                    tmp_path.unlink()
                except OSError:
                    pass
            if attempt < retries - 1:
                time.sleep(1.5 * (attempt + 1))
    raise RuntimeError(f"Download failed for {url}: {last_err}")


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 256), b""):
            h.update(chunk)
    return h.hexdigest()


def _safe_extract_zip(zip_path: Path, target_dir: Path) -> list[Path]:
    extracted: list[Path] = []
    root_resolved = target_dir.resolve()
    with zipfile.ZipFile(zip_path, "r") as zf:
        for info in zf.infolist():
            if info.is_dir():
                continue
            rel = Path(info.filename)
            if rel.is_absolute() or ".." in rel.parts:
                raise RuntimeError(f"Unsafe path in zip {zip_path}: {info.filename}")
            dest = (target_dir / rel).resolve()
            if not str(dest).startswith(str(root_resolved)):
                raise RuntimeError(f"Path traversal blocked for {info.filename}")
            dest.parent.mkdir(parents=True, exist_ok=True)
            with zf.open(info, "r") as src, open(dest, "wb") as dst:
                shutil.copyfileobj(src, dst)
            extracted.append(dest)
    return extracted


def _write_json(path: Path, data: Any) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def _get_sketchfab_api_key() -> str | None:
    env_val = os.environ.get("SKETCHFAB_API_KEY", "").strip()
    if env_val:
        return env_val
    if os.name == "nt":
        try:
            proc = subprocess.run(
                [
                    "powershell.exe",
                    "-NoProfile",
                    "-Command",
                    "[Environment]::GetEnvironmentVariable('SKETCHFAB_API_KEY', 'User')",
                ],
                capture_output=True,
                text=True,
                timeout=10,
            )
            val = proc.stdout.strip()
            return val if val else None
        except Exception:
            return None
    return None


def _is_valid_existing_provenance(asset_dir: Path, expected_id: str) -> dict[str, Any] | None:
    prov_path = asset_dir / "PROVENANCE.json"
    if not prov_path.exists():
        return None
    try:
        prov = json.loads(prov_path.read_text(encoding="utf-8"))
        if prov.get("asset_id") != expected_id:
            return None
        files = prov.get("files", [])
        if not files:
            return None
        for entry in files:
            fpath = asset_dir / entry["path"]
            if not fpath.exists() or fpath.stat().st_size == 0:
                return None
        return prov
    except Exception:
        return None


def download_polyhaven_to_dir(
    asset_id: str,
    dest_root: str | Path,
    asset_type: str = "auto",
    resolution: str = "2k",
    overwrite: bool = False,
) -> dict[str, Any]:
    """Download a Poly Haven model, texture set, or HDRI with full provenance and SHA-256."""
    asset_dir = Path(dest_root) / asset_id
    if not overwrite:
        existing = _is_valid_existing_provenance(asset_dir, asset_id)
        if existing is not None:
            return {"status": "skipped_existing", "asset_id": asset_id, "dir": str(asset_dir), "file_count": len(existing["files"])}

    info = _http_get_json(f"{POLYHAVEN_API}/info/{urllib.parse.quote(asset_id)}")
    files_data = _http_get_json(f"{POLYHAVEN_API}/files/{urllib.parse.quote(asset_id)}")

    detected_type = asset_type
    if detected_type == "auto":
        t_code = info.get("type")
        if t_code == 0 or "hdri" in files_data:
            detected_type = "hdris"
        elif t_code == 1 or "Diffuse" in files_data or "nor_gl" in files_data:
            detected_type = "textures"
        elif t_code == 2 or "gltf" in files_data:
            detected_type = "models"
        else:
            raise RuntimeError(f"Cannot infer Poly Haven asset type for {asset_id}: keys={list(files_data.keys())}")

    asset_dir.mkdir(parents=True, exist_ok=True)
    downloaded_files: list[dict[str, Any]] = []
    chosen_res = resolution

    if detected_type == "hdris":
        hdri_block = files_data.get("hdri", {})
        res_key = resolution if resolution in hdri_block else next((r for r in ("2k", "1k", "4k") if r in hdri_block), None)
        if not res_key:
            raise RuntimeError(f"No matching HDRI resolution for {asset_id}")
        chosen_res = res_key
        fmt_block = hdri_block[res_key]
        fmt_key = "hdr" if "hdr" in fmt_block else ("exr" if "exr" in fmt_block else next(iter(fmt_block.keys())))
        entry = fmt_block[fmt_key]
        rel = f"{asset_id}_{res_key}.{fmt_key}"
        stats = _download_file(entry["url"], asset_dir / rel)
        downloaded_files.append({"path": rel, "url": entry["url"], **stats})

    elif detected_type == "models":
        gltf_block = files_data.get("gltf", {})
        res_key = resolution if resolution in gltf_block else next((r for r in ("2k", "1k", "4k") if r in gltf_block), None)
        if not res_key or "gltf" not in gltf_block[res_key]:
            raise RuntimeError(f"No gltf payload for {asset_id} at {resolution}")
        chosen_res = res_key
        root_entry = gltf_block[res_key]["gltf"]
        main_name = urllib.parse.unquote(Path(urllib.parse.urlparse(root_entry["url"]).path).name)
        stats = _download_file(root_entry["url"], asset_dir / main_name)
        downloaded_files.append({"path": main_name, "url": root_entry["url"], **stats})
        for inc_rel, inc_entry in (root_entry.get("include") or {}).items():
            inc_clean = inc_rel.replace("\\", "/").lstrip("/")
            inc_stats = _download_file(inc_entry["url"], asset_dir / inc_clean)
            downloaded_files.append({"path": inc_clean, "url": inc_entry["url"], **inc_stats})

    elif detected_type == "textures":
        preferred_maps = ["Diffuse", "nor_gl", "Rough", "AO", "ao", "arm", "Displacement", "bump", "Bump", "Alpha", "alpha"]
        found_any = False
        for map_name, res_map in files_data.items():
            if map_name in ("blend", "gltf", "mtlx", "usd"):
                continue
            if not isinstance(res_map, dict):
                continue
            if map_name not in preferred_maps:
                continue
            res_key = resolution if resolution in res_map else next((r for r in ("2k", "1k", "4k") if r in res_map), None)
            if not res_key:
                continue
            chosen_res = res_key
            fmt_map = res_map[res_key]
            # Prefer jpg for Diffuse/Rough/AO to save disk/VRAM, png for normal/displacement if available, else whatever exists
            fmt_order = ("png", "jpg") if map_name in ("nor_gl", "Displacement", "Alpha", "alpha") else ("jpg", "png")
            fmt_key = next((fk for fk in fmt_order if fk in fmt_map), next(iter(fmt_map.keys()), None))
            if not fmt_key:
                continue
            entry = fmt_map[fmt_key]
            fname = urllib.parse.unquote(Path(urllib.parse.urlparse(entry["url"]).path).name)
            stats = _download_file(entry["url"], asset_dir / fname)
            downloaded_files.append({"path": fname, "map": map_name, "url": entry["url"], **stats})
            found_any = True
        if not found_any:
            raise RuntimeError(f"No PBR texture maps found for {asset_id}")
    else:
        raise RuntimeError(f"Unsupported Poly Haven type: {detected_type}")

    (asset_dir / "LICENSE-CC0.txt").write_text(CC0_SUMMARY, encoding="utf-8")
    provenance = {
        "provider": "Poly Haven",
        "asset_id": asset_id,
        "name": info.get("name", asset_id),
        "type": detected_type,
        "resolution": chosen_res,
        "authors": info.get("authors", {}),
        "categories": info.get("categories", []),
        "tags": info.get("tags", []),
        "source_url": f"https://polyhaven.com/a/{asset_id}",
        "api_url": f"{POLYHAVEN_API}/info/{asset_id}",
        "license": "CC0-1.0",
        "license_url": "https://creativecommons.org/publicdomain/zero/1.0/",
        "downloaded_at_utc": datetime.now(timezone.utc).isoformat(),
        "files": downloaded_files,
        "total_bytes": sum(f["bytes"] for f in downloaded_files),
    }
    _write_json(asset_dir / "PROVENANCE.json", provenance)
    return {
        "status": "downloaded",
        "asset_id": asset_id,
        "type": detected_type,
        "resolution": chosen_res,
        "dir": str(asset_dir),
        "file_count": len(downloaded_files),
        "total_bytes": provenance["total_bytes"],
    }


def download_ambientcg_to_dir(
    asset_id: str,
    dest_root: str | Path,
    attribute: str = "2K-JPG",
    overwrite: bool = False,
) -> dict[str, Any]:
    """Download an AmbientCG material zip and extract with full provenance and SHA-256."""
    asset_dir = Path(dest_root) / asset_id
    if not overwrite:
        existing = _is_valid_existing_provenance(asset_dir, asset_id)
        if existing is not None:
            return {"status": "skipped_existing", "asset_id": asset_id, "dir": str(asset_dir), "file_count": len(existing["files"])}

    url = f"{AMBIENTCG_API}?id={urllib.parse.quote(asset_id)}&include=downloadData"
    payload = _http_get_json(url)
    found = payload.get("foundAssets") or []
    if not found:
        raise RuntimeError(f"AmbientCG asset not found: {asset_id}")
    asset = found[0]
    downloads = (
        asset.get("downloadFolders", {})
        .get("default", {})
        .get("downloadFiletypeCategories", {})
        .get("zip", {})
        .get("downloads", [])
    )
    if not downloads:
        raise RuntimeError(f"No zip downloads listed for AmbientCG asset {asset_id}")

    preferred_attrs = [attribute, "2K-JPG", "2K-PNG", "1K-JPG", "1K-PNG"]
    chosen = None
    for pattr in preferred_attrs:
        chosen = next((d for d in downloads if d.get("attribute") == pattr), None)
        if chosen:
            break
    if chosen is None:
        chosen = downloads[0]

    dl_url = chosen["downloadLink"]
    asset_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmpdir:
        zip_path = Path(tmpdir) / f"{asset_id}.zip"
        zip_stats = _download_file(dl_url, zip_path)
        extracted = _safe_extract_zip(zip_path, asset_dir)

    file_records = []
    for p in sorted(extracted):
        if p.name in ("PROVENANCE.json", "LICENSE-CC0.txt"):
            continue
        size = p.stat().st_size
        if size == 0:
            raise RuntimeError(f"Extracted 0-byte file {p}")
        file_records.append(
            {
                "path": str(p.relative_to(asset_dir)).replace("\\", "/"),
                "bytes": size,
                "sha256": sha256_file(p),
            }
        )

    (asset_dir / "LICENSE-CC0.txt").write_text(CC0_SUMMARY, encoding="utf-8")
    provenance = {
        "provider": "ambientCG",
        "asset_id": asset_id,
        "display_name": asset.get("displayName", asset_id),
        "attribute": chosen.get("attribute"),
        "tags": asset.get("tags", []),
        "categories": asset.get("categories", []),
        "source_url": asset.get("shortLink") or f"https://ambientcg.com/view?id={asset_id}",
        "download_url": dl_url,
        "archive_sha256": zip_stats["sha256"],
        "archive_bytes": zip_stats["bytes"],
        "license": "CC0-1.0",
        "license_url": "https://creativecommons.org/publicdomain/zero/1.0/",
        "downloaded_at_utc": datetime.now(timezone.utc).isoformat(),
        "files": file_records,
        "total_bytes": sum(f["bytes"] for f in file_records),
    }
    _write_json(asset_dir / "PROVENANCE.json", provenance)
    return {
        "status": "downloaded",
        "asset_id": asset_id,
        "attribute": chosen.get("attribute"),
        "dir": str(asset_dir),
        "file_count": len(file_records),
        "total_bytes": provenance["total_bytes"],
    }


def fetch_sketchfab_model_metadata(uid: str) -> dict[str, Any]:
    """Verify full Sketchfab model metadata and license from /v3/models/<uid>."""
    key = _get_sketchfab_api_key()
    headers = {"Authorization": f"Token {key}"} if key else {}
    data = _http_get_json(f"{SKETCHFAB_API}/models/{urllib.parse.quote(uid)}", headers=headers)
    lic = data.get("license") or {}
    lic_slug = lic.get("slug")
    allowed = lic_slug in ("cc0", "by") and bool(data.get("isDownloadable"))
    return {
        "uid": data.get("uid", uid),
        "name": data.get("name"),
        "user": (data.get("user") or {}).get("username"),
        "display_name": (data.get("user") or {}).get("displayName"),
        "viewer_url": data.get("viewerUrl"),
        "is_downloadable": bool(data.get("isDownloadable")),
        "license_slug": lic_slug,
        "license_label": lic.get("label"),
        "license_url": lic.get("url"),
        "cc0_or_cc_by_allowed": allowed,
        "face_count": data.get("faceCount"),
        "vertex_count": data.get("vertexCount"),
        "texture_count": data.get("textureCount"),
        "tags": [t.get("slug") for t in (data.get("tags") or []) if isinstance(t, dict)],
        "categories": [c.get("slug") for c in (data.get("categories") or []) if isinstance(c, dict)],
    }


@mcp.tool()
def search_polyhaven(query: str = "", asset_type: str = "all", categories: str = "", limit: int = 25) -> str:
    """Search Poly Haven CC0 assets (models, textures, hdris). asset_type: all|models|textures|hdris."""
    params = {}
    if asset_type in ("models", "textures", "hdris"):
        params["t"] = asset_type
    if categories.strip():
        params["c"] = categories.strip()
    qs = f"?{urllib.parse.urlencode(params)}" if params else ""
    catalog = _http_get_json(f"{POLYHAVEN_API}/assets{qs}")
    q_terms = [t.lower() for t in query.split() if t.strip()]
    results = []
    for asset_id, meta in catalog.items():
        haystack = " ".join(
            [
                asset_id,
                str(meta.get("name", "")),
                " ".join(meta.get("tags", [])),
                " ".join(meta.get("categories", [])),
            ]
        ).lower()
        if all(term in haystack for term in q_terms):
            results.append(
                {
                    "id": asset_id,
                    "name": meta.get("name"),
                    "type": meta.get("type"),
                    "categories": meta.get("categories", []),
                    "tags": meta.get("tags", [])[:8],
                    "download_count": meta.get("download_count", 0),
                }
            )
    results.sort(key=lambda r: r.get("download_count", 0), reverse=True)
    return json.dumps(results[: max(1, min(limit, 100))], indent=2)


@mcp.tool()
def get_polyhaven_files(asset_id: str) -> str:
    """Inspect available download formats and resolutions for a Poly Haven asset."""
    data = _http_get_json(f"{POLYHAVEN_API}/files/{urllib.parse.quote(asset_id)}")
    summary: dict[str, Any] = {}
    for k, v in data.items():
        if isinstance(v, dict):
            summary[k] = list(v.keys())
    return json.dumps({"asset_id": asset_id, "keys": summary}, indent=2)


@mcp.tool()
def download_polyhaven_asset(
    asset_id: str,
    dest_dir: str,
    asset_type: str = "auto",
    resolution: str = "2k",
    overwrite: bool = False,
) -> str:
    """Download a Poly Haven CC0 asset (model/texture/hdri) into dest_dir/<asset_id> with PROVENANCE.json and SHA-256."""
    res = download_polyhaven_to_dir(asset_id, dest_dir, asset_type=asset_type, resolution=resolution, overwrite=overwrite)
    return json.dumps(res, indent=2)


@mcp.tool()
def search_ambientcg(query: str, asset_type: str = "Material", limit: int = 20) -> str:
    """Search AmbientCG CC0 PBR materials/assets."""
    url = (
        f"{AMBIENTCG_API}?q={urllib.parse.quote(query)}"
        f"&type={urllib.parse.quote(asset_type)}&limit={max(1, min(limit, 50))}&include=downloadData"
    )
    payload = _http_get_json(url)
    out = []
    for item in payload.get("foundAssets") or []:
        zips = (
            item.get("downloadFolders", {})
            .get("default", {})
            .get("downloadFiletypeCategories", {})
            .get("zip", {})
            .get("downloads", [])
        )
        out.append(
            {
                "assetId": item.get("assetId"),
                "displayName": item.get("displayName"),
                "categories": item.get("categories", []),
                "tags": item.get("tags", [])[:8],
                "attributes": [z.get("attribute") for z in zips if z.get("attribute")],
            }
        )
    return json.dumps(out, indent=2)


@mcp.tool()
def download_ambientcg_asset(
    asset_id: str,
    dest_dir: str,
    attribute: str = "2K-JPG",
    overwrite: bool = False,
) -> str:
    """Download an AmbientCG CC0 material zip into dest_dir/<asset_id>, extract, and write PROVENANCE.json + SHA-256."""
    res = download_ambientcg_to_dir(asset_id, dest_dir, attribute=attribute, overwrite=overwrite)
    return json.dumps(res, indent=2)


@mcp.tool()
def check_sketchfab_license(model_uid_or_url: str) -> str:
    """Check full /v3/models/<uid> metadata and verify CC0 or CC-BY license before downloading from Sketchfab."""
    uid = model_uid_or_url.strip().rstrip("/").split("-")[-1].split("/")[-1]
    return json.dumps(fetch_sketchfab_model_metadata(uid), indent=2)


if __name__ == "__main__":
    _log("Starting pbr-assets stdio MCP server")
    mcp.run(transport="stdio")
