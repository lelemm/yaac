import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageChops

parser = argparse.ArgumentParser(description="Compare integrated Inbox captures to component evidence.")
parser.add_argument("baseline", type=Path)
parser.add_argument("candidate", type=Path)
parser.add_argument("report", type=Path)
parser.add_argument("--pinned-egui", type=Path)
args = parser.parse_args()

def scoped(doc, category):
    return {key: value for key, value in doc[category].items() if key.startswith("dialog.inbox")}

def checksum(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def changed_pixels(left, right):
    if left.size != right.size:
        return "different dimensions"
    return sum(pixel != (0, 0, 0) for pixel in ImageChops.difference(left, right).get_flattened_data())

def crop(image, rect):
    x, y, w, h = rect
    return image.crop(tuple(round(value) for value in (x, y, x + w, y + h)))

def scored_differences(reference, candidate):
    common = reference.keys() & candidate.keys()
    differences = {}
    for key in sorted(common):
        delta = max(abs(a - b) for a, b in zip(reference[key], candidate[key]))
        outside_tolerance = delta > 2 if key[-1] == "text" else delta >= 1
        if outside_tolerance:
            differences[key] = delta
    return differences, len(common)

def rectangles(doc):
    return {
        ("anchor", name, role): rect
        for name, roles in scoped(doc, "anchors").items()
        for role, rect in roles.items()
    } | {
        ("region", name, "visual"): rect
        for name, rect in scoped(doc, "regions").items()
    }

summary = ["Case\tExact scoped anchors\tExact scoped regions\tExact editor routing\tScoped anchor count\tScoped region count\tCard RGB pixels changed\tFull-frame RGB pixels changed\tExact source PNG\tScored component differences / shared\tScored egui differences / shared"]
details = {}
residuals = ["Case\tCategory\tID\tRole\tPinned egui rect\tIntegrated WPF rect\tMax DIP delta"]
capture = json.loads((args.candidate / "receipt.json").read_text())
assert len(capture["fixtures"]) == 10
assert all(fixture["passed"] and fixture["exitCode"] == 0 for fixture in capture["fixtures"])
for path in sorted(args.candidate.glob("*.png")):
    previous = args.baseline / path.name
    baseline = json.loads(previous.with_suffix(".anchors.json").read_text())
    current = json.loads(path.with_suffix(".anchors.json").read_text())
    assert baseline["viewport"] == current["viewport"]
    scopes = [(scoped(baseline, key), scoped(current, key)) for key in ("anchors", "regions")]
    checks = [doc.get("inboxEditorHitChecks", {}) for doc in (baseline, current)]
    equal = [old == new for old, new in scopes] + [checks[0] == checks[1]]
    details[path.stem] = {
        category: {key: [old.get(key), new.get(key)] for key in sorted(old.keys() | new.keys())
                   if old.get(key) != new.get(key)}
        for category, (old, new) in zip(("anchors", "regions", "editorRouting"), scopes + [checks])
    }
    baseline_image = Image.open(previous).convert("RGB")
    current_image = Image.open(path).convert("RGB")
    card = changed_pixels(crop(baseline_image, baseline["anchors"]["dialog.inbox"]["visual"]),
                          crop(current_image, current["anchors"]["dialog.inbox"]["visual"]))
    pixels = changed_pixels(baseline_image, current_image)
    current_rects = rectangles(current)
    differences, shared = scored_differences(rectangles(baseline), current_rects)
    scored_component = f"{len(differences)}/{shared}"
    scored_egui = "n/a"
    if args.pinned_egui:
        theme, scene = path.stem.split("--", 1)
        egui, = args.pinned_egui.glob(f"{scene}-*-{theme}.anchors.json")
        reference_rects = rectangles(json.loads(egui.read_text()))
        differences, shared = scored_differences(reference_rects, current_rects)
        scored_egui = f"{len(differences)}/{shared}"
        for key, delta in differences.items():
            residuals.append("\t".join(map(str, (path.stem, *key, reference_rects[key], current_rects[key], delta))))
    summary.append("\t".join(map(str, (path.stem, *equal, len(scopes[0][1]), len(scopes[1][1]),
                                      card, pixels, checksum(path) == checksum(previous),
                                      scored_component, scored_egui))))
assert len(summary) == 11
(args.report / "comparison.tsv").write_text("\n".join(summary) + "\n")
(args.report / "geometry-differences.json").write_text(json.dumps(details, indent=2) + "\n")
(args.report / "egui-scored-residuals.tsv").write_text("\n".join(residuals) + "\n")
