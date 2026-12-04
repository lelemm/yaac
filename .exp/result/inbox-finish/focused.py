"""Report paint and anchor diagnostics separately from exact frame comparisons."""
import argparse
import ast
import csv
import json
from pathlib import Path

from PIL import Image

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('pinned', type=Path)
parser.add_argument('old', type=Path)
parser.add_argument('wpf', type=Path)
parser.add_argument('tsv', type=Path)
args = parser.parse_args()


def capture(directory, scene, theme):
    return next(f for f in directory.glob("*.png")
                if (f.stem.startswith(scene + "-integrator-") and f.stem.endswith("-" + theme))
                or f.stem in (f"{theme}--{scene}", f"{scene}-{theme}"))


def anchors(image):
    return json.loads(image.with_suffix(".anchors.json").read_text())["anchors"]


def extent(points):
    if not points:
        return None
    x, y = zip(*points)
    return (min(x), min(y), max(x) + 1 - min(x), max(y) + 1 - min(y))


def painted(image, rect, predicate):
    rgb = Image.open(image).convert("RGB")
    x0, y0, x1, y1 = rect
    return extent([(x, y) for x in range(x0, x1) for y in range(y0, y1)
                   if predicate(rgb.getpixel((x, y)))])


for theme in ("dark", "light"):
    print(f"{theme} geometry at 1 DIP and maximum per-coordinate residual")
    with args.tsv.open() as reader:
        rows = [row for row in csv.DictReader(reader, delimiter="\t") if row["case"].endswith(f"-{theme}")]
    for bound in ("visual", "hit", "text"):
        subset = [row for row in rows if row["bound"] == bound]
        comparable = [max(abs(x) for x in ast.literal_eval(row["delta"]))
                      for row in subset if row["delta"] != "None"]
        near = sum(x <= 1 for x in comparable)
        print(bound, f"{near}/{len(comparable)}", max(comparable),
              "missing WPF", sum(row["actual"] == "None" for row in subset),
              "missing reference", sum(row["reference"] == "None" for row in subset))

print("theme\tsource\tscene\ttarget\tpainted_xywh\tanchors")
for theme in ("dark", "light"):
    for source, directory in zip(("egui", "prior WPF", "final WPF"), (args.pinned, args.old, args.wpf)):
        scene = "d-inbox-inputs"
        image = capture(directory, scene, theme)
        field = anchors(image).get("dialog.inbox.field.replicas")
        ink = painted(image, (393, 365, 429, 389), lambda rgb: min(rgb) > 140) if theme == "dark" else painted(
            image, (393, 365, 429, 389), lambda rgb: max(rgb) < 130)
        print(theme, source, scene, "numeric glyph", ink, field, sep="\t")
        for scene in ("d-inbox-many28@min", "d-inbox-many@min", "d-inbox-long@min"):
            image = capture(directory, scene, theme)
            fields = anchors(image)
            scroll = fields.get("dialog.inbox.actions.scroll")
            if scene == "d-inbox-many28@min":
                # Restrict palette masks to the footer of the narrow card.
                rgb = (100, 106, 117) if theme == "dark" else (161, 167, 176)
                solid = painted(image, (720, 303, 759, 378), lambda value: value == rgb)
                background = (34, 38, 46) if theme == "dark" else (247, 248, 250)
                if solid is not None:
                    x, y, width, height = solid
                    ink = painted(image, (x, y - 2, x + width, y + height + 2), lambda value: value != background)
                else:
                    ink = None
            else:
                ink = None
            print(theme, source, scene, "footer scrollbar", ink, scroll, sep="\t")
