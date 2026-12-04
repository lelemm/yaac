#!/usr/bin/env python3
"""Compare the paired sidebar fixture crops and account for egui frame changes."""
import csv
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw


ROOT = Path(__file__).resolve().parent
OUT = ROOT
OUT.mkdir(exist_ok=True)
THEMES = ("dark", "light")
POSES = ("discovery", "discovery@more", "discovery@focus")
ROWS = ("36", "12", "discovery@sessions", "discovery@older")
SCENES = POSES + ROWS + ("35",)


def capture(pose, theme, renderer):
    if renderer.startswith("egui"):
        folder = ROOT / renderer
        files = list(folder.glob(f"{pose}-*-{theme}.png"))
    else:
        folder = ROOT / ("wpf-final-groups" if pose in POSES else "wpf-final-rows")
        files = [folder / f"{theme}--{pose}.png"]
    path, = files
    with Image.open(path) as png:
        pixels = png.convert("RGBA")
    anchors = json.loads(path.with_suffix(".anchors.json").read_text())
    return pixels, anchors


def bounds(region):
    x, y, w, h = region
    return tuple(map(round, (x, y, x + w, y + h)))


def delta(old, new):
    if old.size != new.size:
        return None
    channels = ImageChops.difference(old, new).split()
    mask = channels[0]
    for channel in channels[1:]:
        mask = ImageChops.lighter(mask, channel)
    return mask


def count(mask):
    return mask.width * mask.height - mask.histogram()[0]


def montage(images, labels, file):
    title_h = 26
    sheet = Image.new("RGB", (sum(im.width for im in images), max(im.height for im in images) + title_h), "#30343c")
    draw = ImageDraw.Draw(sheet)
    x = 0
    for image, label in zip(images, labels, strict=True):
        draw.text((x + 6, 6), label, fill="white")
        sheet.paste(image.convert("RGB"), (x, title_h))
        x += image.width
    sheet.save(OUT / file)


with (OUT / "frames.tsv").open("w", newline="") as ff, (OUT / "group-states.tsv").open("w", newline="") as gg:
    frames = csv.writer(ff, delimiter="\t", lineterminator="\n")
    frames.writerow(("theme", "scene", "egui_before_size", "egui_after_size", "wpf_size",
                     "egui_changed_pixels", "egui_change_bounds", "egui_outside_sidebar", "egui_outside_sidebar_and_preview",
                     "egui_changed_anchors"))
    groups = csv.writer(gg, delimiter="\t", lineterminator="\n")
    groups.writerow(("theme", "scene", "renderer", "header", "eye_paint", "eye_hit", "visible_more"))
    for theme in THEMES:
        for pose in SCENES:
            previous, prev_data = capture(pose, theme, "egui-base")
            current, curr_data = capture(pose, theme, "egui-candidate")
            diff = delta(previous, current)
            side = bounds(curr_data["regions"]["sidebar"])
            changes = set(prev_data["anchors"]) | set(curr_data["anchors"])
            changed_anchors = sum(prev_data["anchors"].get(key) != curr_data["anchors"].get(key) for key in changes)
            preview = curr_data["anchors"].get("sidebar.rail-preview")
            preview_pixels = 0
            if diff is not None and preview is not None:
                card = bounds(preview["visual"])
                preview_pixels = count(diff.crop(card))
                montage([previous.crop(card), current.crop(card)], ["egui base", "egui candidate"],
                        f"{theme}-{pose}-rail-preview.png")
            if pose != "35":
                wpf, wpf_data = capture(pose, theme, "wpf")
                montage([current.crop(side), wpf.crop(bounds(wpf_data["regions"]["sidebar"]))],
                        ["egui", "WPF"], f"{theme}-{pose}-sidebar.png")
                if pose in POSES:
                    for name, data in (("egui", curr_data), ("WPF", wpf_data)):
                        keys = data["anchors"]
                        (eye,) = [key for key in keys if "portal-api" in key and key.endswith(".discovered")]
                        title = eye.rsplit(".", 1)[0]
                        groups.writerow((theme, pose, name, keys[title]["visual"], keys[eye]["visual"], keys[eye].get("hit"),
                                         keys.get(title + ".more", {}).get("visual", "-")))
            frames.writerow((theme, pose, previous.size, current.size, wpf.size if pose != "35" else None,
                             count(diff) if diff else None, diff.getbbox() if diff else None,
                             count(diff) - count(diff.crop(side)) if diff else None,
                             count(diff) - count(diff.crop(side)) - preview_pixels if diff else None, changed_anchors))
