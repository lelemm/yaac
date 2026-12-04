#!/usr/bin/env python3
"""Compare the Arch sidebar footer captures with the pinned egui fixture suite."""
import csv
import json
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops

PINNED, REBUILT, BEFORE, AFTER, OUT = map(Path, sys.argv[1:])
FROZEN = (
    "discovery-baseline", "discovery@long", "01", "narrow-720x600-chat",
    "narrow-720x600-drawer", "36@usage", "narrow-720x600-usage", "07",
)
DIAGNOSTICS = (
    "narrow-720x600-usage-empty", "narrow-720x600-usage-one",
    "36@usage-actions", "112@usage-actions",
)
SCENES = FROZEN + DIAGNOSTICS
THEMES = ("dark", "light")
SCOPE = ("sidebar.", "menu.surface.sidebar.usage", "menu.header.sidebar.usage.", "menu.item.shell.story", "menu.item.status.components")
REGIONS = ("sidebar", "sidebar.footer.settings", "sidebar.footer.status", "sidebar.list.viewport", "menu.surface.sidebar.usage")

def fixture(directory, scene, theme):
    options = [
        png for png in directory.rglob("*.png")
        if png.name == f"{theme}--{scene}.png" or
        (png.name.endswith(f"-{theme}.png") and
         max((s for s in SCENES if png.name.startswith(s + "-")), key=len, default=None) == scene)
    ]
    if len(options) > 1:
        raise ValueError(f"Ambiguous capture for {scene} {theme} in {directory}: {options}")
    if not options:
        return None
    path = options[0]
    with Image.open(path) as png:
        image = png.convert("RGBA")
    if image.getchannel("A").getextrema()[1] == 0:
        raise ValueError(f"Fully transparent capture {path}")
    data = json.loads(path.with_suffix(".anchors.json").read_text())
    return image, data

def fields(capture):
    if capture is None:
        return {}
    return {(key, field): value for key, entries in capture[1]["anchors"].items()
            if key.startswith(SCOPE) for field, value in entries.items()}

def bounds(data, region):
    return data["regions"].get(region) or data["anchors"].get(region, {}).get("visual")

def differences(first, second, rect=None):
    if first.size != second.size:
        return ""
    if rect is not None:
        x, y, width, height = rect
        box = (math.floor(x), math.floor(y), math.ceil(x + width), math.ceil(y + height))
        first, second = first.crop(box), second.crop(box)
    channels = ImageChops.difference(first, second).split()
    mask = channels[0]
    for channel in channels[1:]:
        mask = ImageChops.lighter(mask, channel)
    return first.width * first.height - mask.histogram()[0]

def error(reference, actual):
    if reference is not None and actual is not None:
        return round(max(abs(a - b) for a, b in zip(reference, actual, strict=True)), 4)
    return None

def write(name, header, rows):
    with (OUT / (name + ".tsv")).open("w", newline="") as handle:
        writer = csv.writer(handle, delimiter="\t", lineterminator="\n")
        writer.writerow(header)
        writer.writerows(tuple("-" if value is None or value == "" else value for value in row) for row in rows)

OUT.mkdir(exist_ok=True, parents=True)
egui_rows, summaries, deltas, pixels = [], [], [], []
for scene in SCENES:
    for theme in THEMES:
        captures = [fixture(directory, scene, theme) for directory in (PINNED, REBUILT, BEFORE, AFTER)]
        pinned, rebuilt, before, after = captures
        for label, ref, actual in (("egui", pinned, rebuilt), ("wpf-before", pinned, before),
                                   ("wpf-after", pinned or rebuilt, after)):
            if ref is None or actual is None:
                continue
            first, reference_data = ref
            second, actual_data = actual
            full_diff = differences(first, second)
            pixels.append((scene, theme, label, "frame", first.size, second.size, full_diff))
            for region in REGIONS:
                if rect := bounds(reference_data, region):
                    pixels.append((scene, theme, label, region, first.size, second.size, differences(first, second, rect)))
            if label == "egui":
                egui_rows.append((scene, theme, first.size == second.size, full_diff, reference_data["regions"] == actual_data["regions"],
                                  fields(ref) == fields(actual), reference_data["anchors"] == actual_data["anchors"]))
        if after is None:
            continue
        ref, prior, current = fields(pinned or rebuilt), fields(before), fields(after)
        stable = ref.keys() & prior.keys() & current.keys()
        before_residuals = after_residuals = 0
        for key in sorted(ref.keys() | prior.keys() | current.keys()):
            anchor, field = key
            tolerance = 2 if field == "text" else 1
            a, b, c = ref.get(key), prior.get(key), current.get(key)
            old_error, new_error = error(a, b), error(a, c)
            if key in stable:
                before_residuals += old_error > tolerance
                after_residuals += new_error > tolerance
            deltas.append((scene, theme, anchor, field, tolerance, a, b, c, old_error, new_error))
        summaries.append((scene, theme, len(stable), before_residuals, after_residuals,
                          len(ref.keys() & prior.keys()), len(ref.keys() & current.keys()),
                          len(ref.keys() - prior.keys()) if before else "", len(ref.keys() - current.keys()),
                          len(current.keys() - ref.keys())))
write("egui-recheck", ("scene", "theme", "same_size", "changed_frame_pixels", "same_regions", "same_sidebar_fields", "same_all_anchors"), egui_rows)
write("summary", ("scene", "theme", "stable_fields", "stable_residuals_before", "stable_residuals_after", "comparable_before",
                  "comparable_after", "missing_before", "missing_after", "wpf_only_fields"), summaries)
write("geometry", ("scene", "theme", "anchor", "field", "tolerance", "reference", "before", "after", "before_error", "after_error"), deltas)
write("pixels", ("scene", "theme", "comparison", "region", "reference_size", "actual_size", "changed_rgba_pixels"), pixels)
