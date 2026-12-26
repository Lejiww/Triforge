#!/usr/bin/env python3
"""Compares two runs of one replay (--TF_REPLAYLOG's replayed.jsonl): the first frame where they part, and what each
did around it.

    python tools/scripts/compare_replays.py BEFORE/replayed.jsonl AFTER/replayed.jsonl [LINES]

LINES: how many lines of each to show from there (10). Ends with 0 when the runs are the same, 1 when they part.
"""
import json
import sys


def read(path):
    with open(path, encoding="utf-8") as f:
        # (what the logs say is no part of the game: a build may only say it another way)
        return [o for o in map(json.loads, f) if o["kind"] in ("code", "second")]


def show(o):
    text = "[%s] " % o["buttons"] if o["kind"] == "code" and "buttons" in o else ""
    text += o.get("did", "") if o["kind"] == "code" else json.dumps({k: v for k, v in o.items() if k not in ("kind", "frame", "items", "story")})
    return "  %6d %s %s" % (o["frame"], o["kind"], text[:400])


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    before, after = read(sys.argv[1]), read(sys.argv[2])
    lines = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    at = next((i for i, (a, b) in enumerate(zip(before, after)) if a != b), min(len(before), len(after)))
    if at == len(before) == len(after):
        print("The same, to frame %d." % before[-1]["frame"] if before else "Both are empty.")
        return 0
    first = min(run[at]["frame"] for run in (before, after) if at < len(run))
    print("The same until frame %d." % first)
    for name, run in (("before", before), ("after", after)):
        print("\n%s:" % name)
        for o in run[max(0, at - 3):at + lines]:
            print(show(o))
    return 1


if __name__ == "__main__":
    sys.exit(main())
