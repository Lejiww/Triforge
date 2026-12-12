"""Copies the game's settings.json with some values changed (the test copies' settings from the player's).
Usage: python tools/settings_edit.py SRC DST [path=value ...]
  path: the JSON keys joined by dots (display.resolution, effects.worldMap, system.skipIntro); "group.*" sets every
  key of the group. value: JSON (true, 60, "16:9") or a bare word taken as a string (1720x720, original).
A missing SRC starts from {} (the game's defaults)."""
import json
import os
import sys


def parse(value):
    try:
        return json.loads(value)
    except ValueError:
        return value


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    src, dst, edits = sys.argv[1], sys.argv[2], sys.argv[3:]
    data = {}
    if os.path.exists(src):
        with open(src, encoding="utf-8-sig") as f:
            data = json.load(f)
    for edit in edits:
        path, _, value = edit.partition("=")
        keys = path.split(".")
        node = data
        for k in keys[:-1]:
            node = node.setdefault(k, {})
        if keys[-1] == "*":
            for k in list(node):
                if isinstance(node[k], bool):
                    node[k] = parse(value)
        else:
            node[keys[-1]] = parse(value)
    os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
    with open(dst, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)


if __name__ == "__main__":
    main()
