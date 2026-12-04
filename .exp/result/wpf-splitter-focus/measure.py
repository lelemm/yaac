#!/usr/bin/env python3
"""Measure the opaque painted columns through each splitter's body."""
from collections import Counter
import csv
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

roots = dict(zip(("wpf-base", "wpf-candidate", "egui-base", "egui-candidate"), map(Path, sys.argv[1:5]), strict=True))
out = Path(sys.argv[5])
out.mkdir(parents=True, exist_ok=True)
(out / "crops").mkdir(exist_ok=True)

theme_tokens = {
    "dark": {"rule": (46, 51, 61, 255), "focus": (201, 206, 214, 255), "accent": (230, 232, 236, 255)},
    "light": {"rule": (218, 221, 227, 255), "focus": (58, 64, 80, 255), "accent": (26, 29, 35, 255)},
}
scenes = ("feedback-1920-dock", "feedback-1920-dock@sidebar-hover", "feedback-1920-dock@agents-hover")
sides = ("sidebar", "agents")
states = ("idle", "sidebar hover", "agents hover")


def frame(root, scene, theme):
    paths = [p for p in root.glob("*.png") if p.name == f"{theme}--{scene}.png"
             or (p.name.startswith(scene + "-") and p.name.endswith("-" + theme + ".png"))]
    path, = paths
    with Image.open(path) as image:
        pixels = image.convert("RGBA")
    if pixels.getchannel("A").getextrema()[0] <= 0:
        raise ValueError(f"Capture contains transparent pixels: {path}")
    return pixels, json.loads(path.with_suffix(".anchors.json").read_text())


def different(first, second):
    if first.size != second.size:
        return "-", "-"
    channels = ImageChops.difference(first, second).split()
    mask = channels[0]
    for channel in channels[1:]:
        mask = ImageChops.lighter(mask, channel)
    return first.width * first.height - mask.histogram()[0], mask.getbbox() or "-"


def ink_name(color, theme):
    return next((name for name, token in theme_tokens[theme].items() if token == color), None)


def columns(pixels, bounds, theme):
    x, _, width, _ = bounds
    center = round(x + width / 2)
    start, end = int(pixels.height * 0.24), int(pixels.height * 0.79)
    result = {}
    for probe in range(center - 9, center + 10):
        swatch, count = Counter(pixels.getpixel((probe, y)) for y in range(start, end)).most_common(1)[0]
        name = ink_name(swatch, theme)
        if name is not None and count / (end - start) >= 0.90:
            result[probe] = name
    return result


def write(name, rows, header):
    with (out / f"{name}.tsv").open("w", newline="") as handle:
        table = csv.writer(handle, delimiter="\t", lineterminator="\n")
        table.writerow(header)
        table.writerows(rows)


captures = {(label, theme, scene): frame(root, scene, theme)
            for label, root in roots.items() for theme in theme_tokens for scene in scenes}
paint, deltas, states_deltas = [], [], []
for theme in theme_tokens:
    for scene, state in zip(scenes, states, strict=True):
        active = state.split()[0] if state != "idle" else None
        for label in roots:
            pixels, geometry = captures[label, theme, scene]
            for side in sides:
                bounds = geometry["anchors"][f"shell.divider.{side}"]["visual"]
                found = columns(pixels, bounds, theme)
                expected = "rule" if side != active else ("accent" if label == "wpf-base" else "focus")
                count = list(found.values()).count(expected)
                layout = " ".join(f"{x}:{name}" for x, name in found.items()) or "-"
                paint.append((label, theme, state, side, pixels.size, bounds, expected, count, layout))
        for renderer in ("wpf", "egui"):
            a, a_anchors = captures[renderer+"-base", theme, scene]
            b, b_anchors = captures[renderer+"-candidate", theme, scene]
            deltas.append((renderer, theme, state, a.size, b.size, *different(a, b),
                           a_anchors["regions"] == b_anchors["regions"], a_anchors["anchors"] == b_anchors["anchors"]))

for label in roots:
    for theme in theme_tokens:
        idle, _ = captures[label, theme, scenes[0]]
        for scene, state in zip(scenes[1:], states[1:], strict=True):
            active, _ = captures[label, theme, scene]
            states_deltas.append((label, theme, state, *different(idle, active)))

write("states", states_deltas, ("renderer_revision", "theme", "state",
                                "idle_to_hover_pixels", "changed_bbox"))

write("paint", paint, ("renderer_revision", "theme", "state", "divider", "size", "anchor", "expected_ink",
                       "matching_columns", "all_token_columns"))
write("pixels", deltas, ("renderer", "theme", "state", "base_size", "candidate_size", "base_to_candidate_pixels",
                         "changed_bbox", "same_regions", "same_all_anchors"))

for theme in theme_tokens:
    panel_width, panel_height, scale = 145, 120, 5
    sheet = Image.new("RGB", (panel_width * len(scenes) * len(sides), panel_height * len(roots)), "#30343c")
    draw = ImageDraw.Draw(sheet)
    for row, label in enumerate(roots):
        for column, scene in enumerate(scenes):
            pixels, geometry = captures[label, theme, scene]
            for offset, side in enumerate(sides):
                x = round(geometry["anchors"][f"shell.divider.{side}"]["visual"][0])
                y = pixels.height // 2
                strip = pixels.crop((x-12, y-8, x+13, y+8)).convert("RGB")
                left = (column * len(sides) + offset) * panel_width
                top = row * panel_height
                sheet.paste(strip.resize((strip.width * scale, strip.height * scale), Image.Resampling.NEAREST),
                            (left+6, top+30))
                draw.text((left+6, top+3), f"{label} · {side}\n{states[column]}", fill="white")
    sheet.save(out / "crops" / f"splitter-body-{theme}.png")
