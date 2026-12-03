"""Check or sync the two sandbox Tabby barks from the Obsidian NPC dialogue notes."""

import argparse
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
ROOM = ROOT / "Docs/HeoDaDen/CreativeDirection/sources/HeoDaDen/Xưởng viết/Câu thoại NPC"
STRINGS = ROOT / "Assets/MochiGrove/Gameplay/Content/Localization/en.json"
NOTES = {
    "Mèo mướp nhận việc trinh sát.md": "dialogue.tabby.accepted",
    "Mèo mướp từ chối trinh sát.md": "dialogue.tabby.refused",
}


def read_line(path, key):
    note = path.read_text(encoding="utf-8")
    _, header, body = note.split("---", 2)
    for field in ("kind: npc-dialogue", "mode: Bark", f"id: {key}", f"hookId: {key}", "entry: line"):
        if field not in header.splitlines():
            raise ValueError(f"{path.name}: missing {field}")
    lines = re.split(r"^## ", body, flags=re.MULTILINE)
    sections = [section for section in lines if section.startswith("Lời thoại\n")]
    if len(sections) != 1:
        raise ValueError(f"{path.name}: expected one Lời thoại section")
    content = re.sub(r"%%.*?%%", "", sections[0], flags=re.DOTALL).splitlines()[1:]
    prose = [line.strip() for line in content if line.strip() and not line.startswith(("### ", "- "))]
    if len(prose) != 1 or f"- stringKey: {key}" not in content or "### line" not in content:
        raise ValueError(f"{path.name}: expected one plain-text English line for {key}")
    return prose[0]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="Update the two existing GameStrings rows")
    args = parser.parse_args()
    original = STRINGS.read_bytes()
    separator = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    for filename, key in NOTES.items():
        line = read_line(ROOM / filename, key)
        row = re.compile(r'("id":\s*"' + re.escape(key) + r'",\s*"text":\s*)"(?:[^"\\]|\\.)*"')
        text, count = row.subn(lambda match: match[1] + json.dumps(line, ensure_ascii=False), text)
        if count != 1:
            raise ValueError(f"Expected exactly one GameStrings row for {key}")
    json.loads(text)
    updated = text.replace("\n", separator).encode("utf-8")
    if original == updated:
        print(f"{len(NOTES)} Obsidian lines match GameStrings.")
    elif args.write:
        STRINGS.write_bytes(updated)
        print(f"Updated {len(NOTES)} Obsidian lines in GameStrings.")
    else:
        raise SystemExit("GameStrings differ. Review the two Obsidian lines, then run with --write.")


if __name__ == "__main__":
    main()
