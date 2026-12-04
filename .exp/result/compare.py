import csv
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops

baseline, rebuilt, before, final, result = map(Path, sys.argv[1:])
SCENES = ("notice-offline", "notice-recovered", "notice-result", "notice-legacy-stop", "34")
THEMES = ("dark", "light")


def shot(root, scene, theme):
    files = [path for path in root.rglob("*.png") if path.name == f"{theme}--{scene}.png"
             or (path.name.startswith(scene + "-") and path.name.endswith("-" + theme + ".png"))]
    path, = files
    with Image.open(path) as image:
        pixels = image.convert("RGBA")
    if pixels.getchannel("A").getextrema()[1] == 0:
        raise ValueError(f"Transparent capture: {path}")
    return pixels, json.loads(path.with_suffix(".anchors.json").read_text())


def difference(first, second, crop=None):
    if crop is not None:
        first, second = first.crop(crop), second.crop(crop)
    if first.size != second.size:
        return "-"
    parts = ImageChops.difference(first, second).split()
    common = parts[0]
    for channel in parts[1:]:
        common = ImageChops.lighter(common, channel)
    return first.width * first.height - common.histogram()[0]


def scoped(data):
    return {key: fields for key, fields in data["anchors"].items()
            if key.startswith(("window.notice.", "wsl.notice", "composer.notice."))}


def write(name, head, rows):
    with (result / (name + ".tsv")).open("w", newline="") as handle:
        table = csv.writer(handle, delimiter="\t", lineterminator="\n")
        table.writerow(head)
        table.writerows(rows)


result.mkdir(parents=True, exist_ok=True)
(result / "crops").mkdir(exist_ok=True)
image_rows, anchors, regressions, overlaps = [], [], [], []
for scene in SCENES:
    for theme in THEMES:
        egui0, egui1, wpf0, wpf1 = [shot(root, scene, theme) for root in (baseline, rebuilt, before, final)]
        src, dst, old, new = [item[0] for item in (egui0, egui1, wpf0, wpf1)]
        reference, baseline_wpf, measured = [scoped(item[1]) for item in (egui1, wpf0, wpf1)]
        crop = (280, 620, src.width, src.height)
        regressions.append((scene, theme, src.size, dst.size, difference(src, dst),
                            egui0[1]["anchors"] == egui1[1]["anchors"],
                            egui0[1]["regions"] == egui1[1]["regions"]))
        image_rows.append((scene, theme, dst.size, old.size, new.size, difference(dst, old),
                           difference(dst, new), difference(dst, old, crop), difference(dst, new, crop)))
        for key in sorted(reference.keys() | baseline_wpf.keys() | measured.keys()):
            for field in sorted(set().union(*(data.get(key, {}) for data in (reference, baseline_wpf, measured)))):
                a, b, c = (data.get(key, {}).get(field) for data in (reference, baseline_wpf, measured))
                delta = lambda other: "-" if a is None or other is None else round(max(abs(x-y) for x,y in zip(a, other, strict=True)), 4)
                anchors.append((scene, theme, key, field, a or "-", b or "-", c or "-", delta(b), delta(c)))
        for renderer, data, surfaces in (("egui", egui1[1], reference), ("wpf", wpf1[1], measured)):
            for name, fields in surfaces.items():
                if not name.startswith("window.notice.") or not name.rsplit(".", 1)[-1].isdigit():
                    continue
                x, y, width, height = fields["visual"]
                for control, bounds in data["anchors"].items():
                    if not control.startswith("composer.controls.") or "visual" not in bounds:
                        continue
                    control_field = "hit" if "hit" in bounds else "visual"
                    control_rect = bounds[control_field]
                    bx, by, bw, bh = control_rect
                    left, top = max(x, bx), max(y, by)
                    right, bottom = min(x + width, bx + bw), min(y + height, by + bh)
                    if right > left and bottom > top:
                        overlaps.append((scene, theme, renderer, name, control, control_field, fields["visual"], control_rect,
                                         [round(left, 3), round(top, 3), round(right-left, 3), round(bottom-top, 3)]))
        crops = [frame.crop(crop).convert("RGB") for frame in (dst, old, new)]
        collage = Image.new("RGB", (crops[0].width, sum(im.height for im in crops)))
        top = 0
        for frame in crops:
            collage.paste(frame, (0, top))
            top += frame.height
        collage.save(result / "crops" / f"{scene}-{theme}.png")

write("egui-recheck", ("scene", "theme", "before_size", "after_size", "changed_pixels", "same_anchors", "same_regions"), regressions)
write("pixels", ("scene", "theme", "egui_size", "baseline_wpf_size", "final_wpf_size", "before_full_diff",
                 "after_full_diff", "before_footer_diff", "after_footer_diff"), image_rows)
write("anchors", ("scene", "theme", "anchor", "field", "egui", "baseline_wpf", "final_wpf", "baseline_error", "final_error"), anchors)

write("composer-overlap", ("scene", "theme", "renderer", "notice", "control", "control_field", "notice_bounds",
                           "control_bounds", "overlap_bounds"), overlaps)
