"""Summarize the painted rail and available controls from paired fixture screenshots."""

import csv
import json
import sys
from pathlib import Path

from PIL import Image

WINDOWS, EGUI = map(Path, sys.argv[1:3])
SCENES = sys.argv[3:]
CONTROLS = ["timeline.earlier", "timeline.later", "timeline.scrollbar"]


def inspect(png):
    data = json.loads(png.with_suffix(".anchors.json").read_text())
    anchors = data["anchors"]
    rail = anchors.get("timeline", {}).get("visual")
    cells = sorted((key for key in anchors if key.startswith("timeline.cell.")),
                   key=lambda key: anchors[key]["visual"][1])
    cells = [key.removeprefix("timeline.cell.") for key in cells]
    tabs = [name.removeprefix("timeline.") for name in CONTROLS if name in anchors]
    compactions = sum(key.startswith("timeline.compaction.") for key in anchors)
    if not rail:
        return data["viewport"], None, cells, tabs, compactions, [], []
    x, y, w, h = map(round, rail)
    image = Image.open(png).convert("L")
    # Sample the centre of the dash stroke and a background column in the same rail.
    px = image.load()
    band = 32 if "scrollbar" in tabs else 0
    active = [i for i in range(band, h - band) if abs(px[x + 10, y + i] - px[x + 3, y + i]) > 19]
    runs = [i for i, previous in zip(active, [None, *active]) if previous is None or i != previous + 1]
    pitch = sorted({b - a for a, b in zip(runs, runs[1:])})
    return data["viewport"], rail, cells, tabs, compactions, runs, pitch


table = csv.writer(sys.stdout, delimiter="\t", lineterminator="\n")
table.writerow(["scene", "theme", "renderer", "frame", "rail", "cells", "controls", "compactions",
                "visible strokes", "stroke periods", "first cell", "last cell"])
for scene in SCENES:
    for theme in ("dark", "light"):
        matches = list(EGUI.glob(f"{scene}-*-{theme}.png"))
        assert len(matches) == 1, (scene, theme, matches)
        for png, renderer in [(WINDOWS / f"{theme}--{scene}.png", "WPF"), (matches[0], "egui")]:
            viewport, rail, cells, controls, boundaries, strokes, pitch = inspect(png)
            table.writerow([scene, theme, renderer, viewport, rail, len(cells), ", ".join(controls) or "—",
                            boundaries, len(strokes), pitch, cells[0] if cells else "—", cells[-1] if cells else "—"])
