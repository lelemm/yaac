import json
import sys
from pathlib import Path

from PIL import Image, ImageChops

round3 = Path(sys.argv[1])
root = Path(sys.argv[2])
report = Path(sys.argv[3])
prefix = "dialog.inbox"

def anchors(path):
    return json.loads(path.with_suffix(".anchors.json").read_text())

def rows(doc):
    return {
        (name, role): rect
        for name, roles in doc["anchors"].items() if name.startswith(prefix)
        for role, rect in roles.items()
    }

def max_delta(left, right):
    return max(abs(a - b) for a, b in zip(left, right))

def cropped(path, rect):
    x, y, w, h = rect
    return Image.open(path).convert("RGB").crop((round(x), round(y), round(x + w), round(y + h)))

metrics = ["Scene\tTheme\tRound3 >2 DIP / shared\tCandidate >2 DIP / shared\tRound3-vs-candidate card RGB changes"]
geometry = ["Scene\tTheme\tAnchor\tRole\tPinned egui\tRound3 WPF\tCandidate WPF"]
intermediate = ["Scene\tTheme\tRegion\tCandidate WPF"]
hits = ["Scene\tTheme\tEditor\tInside point\tGutter point\tInterior resolves to editor\tGutter resolves to editor"]
glyph = ["Theme\tSource\tThresholded numeral x/y/w/h"]
egui = ["Scene\tTheme\tPNG exact\tAnchors exact"]
for line in (root / "scenes.tsv").read_text().splitlines():
    area, scene, label = line.split("\t")
    for theme in ("dark", "light"):
        reference, = (root / "egui").glob(f"{scene}-*-{theme}.png")
        original = round3 / "egui-pinned" / reference.name
        assert original.read_bytes() == reference.read_bytes()
        assert original.with_suffix(".anchors.json").read_bytes() == reference.with_suffix(".anchors.json").read_bytes()
        egui.append(f"{scene}\t{theme}\ttrue\ttrue")
        frame = f"{theme}--{scene}.png"
        baseline, = (round3 / "wpf").rglob(frame)
        candidate = root / "pad-wpf" / frame
        if scene == "d-inbox-inputs":
            for source, path in (("egui", reference), ("round3", baseline), ("candidate", candidate)):
                rgb = Image.open(path).convert("RGB")
                point = []
                for x in range(393, 429):
                    for y in range(365, 389):
                        pixel = rgb.getpixel((x, y))
                        if (min(pixel) > 140 if theme == "dark" else max(pixel) < 130):
                            point.append((x, y))
                xs, ys = zip(*point)
                glyph.append(f"{theme}\t{source}\t{[min(xs), min(ys), max(xs) + 1 - min(xs), max(ys) + 1 - min(ys)]}")
        reference_rows, baseline_rows, candidate_rows = (rows(anchors(path)) for path in (reference, baseline, candidate))
        common_before = reference_rows.keys() & baseline_rows.keys()
        common_after = reference_rows.keys() & candidate_rows.keys()
        before = sum(max_delta(reference_rows[k], baseline_rows[k]) > 2 for k in common_before)
        after = sum(max_delta(reference_rows[k], candidate_rows[k]) > 2 for k in common_after)
        key = (prefix, "visual")
        before_crop = cropped(baseline, baseline_rows[key])
        after_crop = cropped(candidate, candidate_rows[key])
        changes = "card size changed"
        if before_crop.size == after_crop.size:
            changes = str(sum(pixel != (0, 0, 0) for pixel in ImageChops.difference(before_crop, after_crop).get_flattened_data()))
        metrics.append(f"{scene}\t{theme}\t{before}/{len(common_before)}\t{after}/{len(common_after)}\t{changes}")
        for name, role in sorted(reference_rows.keys() | baseline_rows.keys() | candidate_rows.keys()):
            key = (name, role)
            rects = [json.dumps(row[key]) if key in row else "" for row in (reference_rows, baseline_rows, candidate_rows)]
            geometry.append("\t".join([scene, theme, name, role, *rects]))
        doc = anchors(candidate)
        for name, rect in doc["regions"].items():
            if name.startswith(prefix):
                intermediate.append(f"{scene}\t{theme}\t{name}\t{json.dumps(rect)}")
        for name, checks in doc.get("inboxEditorHitChecks", {}).items():
            hits.append(f"{scene}\t{theme}\t{name}\t{checks['inside']['point']}\t{checks['gutter']['point']}\t{checks['inside']['editor']}\t{checks['gutter']['editor']}")
for name, lines in (("geometry", geometry), ("focused", metrics), ("intermediate", intermediate), ("hits", hits), ("egui", egui), ("glyph", glyph)):
    (report / f"{name}.tsv").write_text("\n".join(lines) + "\n")
