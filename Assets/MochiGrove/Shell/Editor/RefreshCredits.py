import json
from pathlib import Path
import re

assets = Path("Assets")
root = assets / "MochiGrove" / "Shell"
pattern = re.compile(r"\bCC(?:[ -]?BY(?:[ -]\d\.\d)?|[ -]?0(?:[ -]\d\.\d)?)\b|creativecommons\.org/(?:licenses/by/|publicdomain/zero/)", re.I)
def scoped(p):
    return p.parts[1] == "ThirdParty" or (p.parts[1] == "MochiGrove" and ("Art" in p.parts or p.parts[2] == "Audio"))

lines = set()
def add(text):
    if text.strip():
        lines.add(text.strip())

def scan(value, title):
    if isinstance(value, list):
        for entry in value:
            scan(entry, title)
    elif isinstance(value, dict):
        license = value.get("license", "")
        if isinstance(license, str) and pattern.search(license):
            name = value.get("name") or value.get("display_name") or value.get("title") or value.get("id") or title
            authors = value.get("author") or value.get("authors") or value.get("provider")
            if isinstance(authors, list):
                authors = ", ".join(str(x) for x in authors)
            url = next((value[k] for k in ("source_url", "sourceUrl", "author_page", "source", "download_url") if isinstance(value.get(k), str)), "")
            license_url = value.get("license_url") or value.get("licenseUrl")
            if not license_url:
                version = "3.0" if "3.0" in license else "4.0"
                license_url = "https://creativecommons.org/licenses/by/" + version + "/" if re.search("by", license, re.I) else "https://creativecommons.org/publicdomain/zero/1.0/"
            if value.get("attribution"):
                add(value["attribution"])
            else:
                details = [str(x) for x in (authors, license, url, license_url) if x]
                if "processing" in value:
                    details.append("Edited for HeoDaDen.")
                add(f"{name}\n" + " · ".join(details))
        for key, child in value.items():
            if isinstance(child, (list, dict)):
                scan(child, Path(key).name if "/" in key else title)

for source in sorted(assets.rglob("PROVENANCE.json")):
    if scoped(source):
        scan(json.loads(source.read_text(encoding="utf-8-sig")), source.parent.name)
for source in sorted(assets.rglob("*")):
    if not source.is_file() or source.suffix.lower() not in (".txt", ".md") or not scoped(source):
        continue
    if not re.search("license|credits|attribution", source.name, re.I):
        continue
    for raw in source.read_text(encoding="utf-8-sig", errors="replace").splitlines():
        if not pattern.search(raw) or raw.startswith("#") or "SHA-256" in raw or "copyright and related" in raw:
            continue
        if raw.startswith("|"):
            # Audio provides detailed per-file metadata in PROVENANCE.json.
            if source.parts[2] == "Audio":
                continue
        if raw.startswith(("-", "*", "|")) or " by " in raw or "Author" in raw:
            text = re.sub(r"\[([^\]]+)\]\(<?([^)>]+)>?\)", r"\1 (\2)", raw.lstrip("-* ").replace(chr(96), ""))
            add(text)
for raw in Path("SourceArt/Vendor/RealisticEnvironment/ATTRIBUTION_CC_BY.md").read_text(encoding="utf-8").splitlines():
    if raw.startswith("|") and pattern.search(raw):
        add(raw.split("|")[-2].strip())
add("Source Sans 3 · Adobe · SIL Open Font License 1.1\nhttps://github.com/adobe-fonts/source-sans")
(root / "Content" / "CreditsManifest.txt").write_text("\n\n".join(sorted(lines, key=str.casefold)) + "\n", encoding="utf-8")
print(f"{len(lines)} credit entries")
