"""Compare corresponding inbox captures and anchored rectangles in DIP."""
import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageChops

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("reference", type=Path)
parser.add_argument("actual", type=Path)
parser.add_argument("output", type=Path)
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)

def pixel_diff(expected, actual):
    diff = ImageChops.difference(expected.convert("RGB"), actual.convert("RGB"))
    red, green, blue = diff.split()
    mask = ImageChops.lighter(ImageChops.lighter(red, green), blue)
    return mask.width * mask.height - mask.histogram()[0], mask.getbbox()

def xyxy(rect):
    x, y, width, height = rect
    return math.floor(x), math.floor(y), math.ceil(x + width), math.ceil(y + height)

def inbox(anchors):
    return {key: value for key, value in anchors.items() if key == "dialog.inbox" or key.startswith("dialog.inbox.")}

with (args.output / "geometry.tsv").open("w") as geometry, (args.output / "pixels.tsv").open("w") as pixels:
    print("case\tanchor\tbound\treference\tactual\tdelta", file=geometry)
    print("case\tsize_reference\tsize_actual\tframe_changed_px\tframe_bbox\tcrop_changed_px\tcrop_bbox\tframe_anchor_equal", file=pixels)
    for pinned in sorted(args.reference.glob("*.png")):
        stem, theme = pinned.stem.rsplit("-", 1)
        scene = stem.split("-integrator-", 1)[0]
        case = f"{scene}-{theme}"
        names = (pinned.name, f"{case}.png", f"{theme}--{scene}.png")
        capture = next((args.actual / name for name in names if (args.actual / name).exists()), args.actual / pinned.name)
        if not capture.exists():
            print(f"{case}\tmissing capture", file=pixels)
            continue
        expected = Image.open(pinned)
        actual = Image.open(capture)
        if actual.convert("RGBA").getchannel("A").getextrema()[1] == 0:
            print(f"{case}\ttransparent capture", file=pixels)
            continue
        reference_anchors = json.loads(pinned.with_suffix(".anchors.json").read_text())
        actual_anchors = json.loads(capture.with_suffix(".anchors.json").read_text())
        expected_dialog = inbox(reference_anchors["anchors"])
        actual_dialog = inbox(actual_anchors["anchors"])
        for key in sorted(expected_dialog.keys() | actual_dialog.keys()):
            for bound in ("visual", "hit", "text"):
                left = expected_dialog.get(key, {}).get(bound)
                right = actual_dialog.get(key, {}).get(bound)
                if left is None and right is None:
                    continue
                delta = [round(b - a, 3) for a, b in zip(left, right)] if left is not None and right is not None else None
                print(case, key, bound, left, right, delta, sep="\t", file=geometry)
        if expected.size == actual.size:
            frame = pixel_diff(expected, actual)
            # Compare the same screen region, enclosing both modal cards. Card movements count as differences.
            left = xyxy(expected_dialog["dialog.inbox"]["visual"])
            right = xyxy(actual_dialog["dialog.inbox"]["visual"])
            region = tuple(min(left[i], right[i]) if i < 2 else max(left[i], right[i]) for i in range(4))
            crop = pixel_diff(expected.crop(region), actual.crop(region))
        else:
            frame, crop = (None, None), (None, None)
        print(case, expected.size, actual.size, *frame, *crop, reference_anchors == actual_anchors, sep="\t", file=pixels)
