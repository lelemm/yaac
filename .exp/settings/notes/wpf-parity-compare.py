#!/usr/bin/env python3
import json
import os
import re
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageStat

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "wpf" / "parity"
REFERENCE = ROOT / "egui" / "s3"
FEEDBACK = ROOT / "egui" / "preview" / "feedback"
PRIMARY = {
    "commander": [REFERENCE / "settings" / "integrated"],
    "dialogs": [REFERENCE / "dialogs", REFERENCE / "shell-e"],
    "settings": [REFERENCE / "narrow" / "round-3"] + [REFERENCE / "settings" / name for name in ("terminal", "notifications", "approvals", "window", "appearance", "android", "advanced", "hubs", "skills", "providers", "keyboard", "about", "integrated")] + [REFERENCE / "settings"],
    "discovery": [REFERENCE / "discovery" / "anchor-audit" / "r2-controls", REFERENCE / "discovery"],
    "narrow": [REFERENCE / "narrow" / name for name in ("round-3", "cut-b")] + [REFERENCE / "narrow"],
    "pane": [REFERENCE / "pane" / name for name in ("review-r3", "review-r2", "review")] + [REFERENCE / "pane"],
    "shell-f6": [FEEDBACK / "f6" / "after"],
    "shell": [FEEDBACK / name for name in ("f13/after/builtin", "f13/after/overlay-regression", "f12/after", "f11/after", "f10/after/builtin", "f9/after/builtin", "f8/after/builtin", "f7/after", "f6/after", "f5", "f4-design", "f3", "f2", "f1")] + [REFERENCE / "shell-e" / "review-round5-stage2", REFERENCE / "shell-e" / "review-round4-stage2", REFERENCE / "shell-e"],
}
GEOMETRY, TEXT = 1.0, 2.0
SCENES_SOURCE = Path(os.environ.get("YAAC_PARITY_SCENES_SOURCE", ROOT.parent / "yaac" / ".wt" / "wpf-parity" /
                                    "crates" / "yaac-app" / "src" / "screenshot.rs"))
SCENES = dict(re.findall(r'^\s*\("([^"]+)", "([^"]+)"\),', SCENES_SOURCE.read_text(), re.MULTILINE))


@lru_cache(maxsize=None)
def reference_index(root):
    paths = {}
    for path in sorted(root.rglob("*.png")):
        paths.setdefault(path.name, []).append(path)
    return paths


def match_ref(roots, scene, theme):
    for root in roots:
        if scene.startswith(("pane-", "term-")):
            name = f"{theme}-{scene.split('-', 1)[1]}.png"
            files = [root / name] if (root / name).is_file() else reference_index(root).get(name, ())
            if files:
                return files[0]
        base = scene.removesuffix("@e-min").removesuffix("@e-pane").removesuffix("@e-wide-pane")
        slug = "sender" if scene == "03@from-worker" else SCENES.get(scene) or SCENES.get(base)
        exact = f"{scene}-{slug}-{theme}.png" if slug else f"{scene}-{theme}.png"
        if (root / exact).is_file():
            return root / exact
        files = reference_index(root).get(exact, ())
        if files:
            return files[0]
        for name, matches in reference_index(root).items():
            if not (name.startswith(f"{scene}-") and name.endswith(f"-{theme}.png")):
                continue
            for match in matches:
                anchors = match.with_suffix(".anchors.json")
                if anchors.is_file() and json.loads(anchors.read_text()).get("scene") == scene:
                    return match
    return None


def reference_scenes(roots, surface):
    variants = ("@e-min", "@e-pane", "@e-wide-pane")
    companion = set()
    for root in roots:
        for path in root.rglob("*-dark.png"):
            stem = path.stem.removesuffix("-dark")
            if surface == "pane" and path.name.startswith("dark-"):
                companion.update(scene for scene in SCENES
                                 if scene.startswith(("pane-", "term-")) and scene.split("-", 1)[1] == path.stem[5:])
            for scene, slug in SCENES.items():
                for variant in ("", *variants):
                    if stem == f"{scene}{variant}-{slug}" or stem == scene + variant:
                        companion.add(scene + variant)
    if surface == "commander":
        companion = {scene for scene in companion if scene.split("@")[0] in {"64", "65", "66"}}
    if surface == "settings":
        companion = {scene for scene in companion if not scene.startswith(("64", "65", "66", "narrow-"))}
    if surface == "dialogs":
        companion = {scene for scene in companion if scene.startswith("d-") or scene in {"11", "11n", "29", "29@browse", "30", "30a", "33", "42", "43", "63", "71", "78", "79"}}
    return sorted(scene for scene in companion if match_ref(roots, scene, "dark"))


def compare_regions(left, right, overlay, named=None):
    if left.size != right.size:
        return [f"size mismatch\t{left.size}\t{right.size}"]
    diff = ImageChops.difference(left, right)
    mask = Image.new("L", left.size, 0)
    if overlay:
        x, y, w, h = map(round, overlay)
        ImageDraw.Draw(mask).rectangle((x, y, x + w - 1, y + h - 1), fill=255)
    changed = ImageChops.lighter(ImageChops.lighter(diff.getchannel(0), diff.getchannel(1)), diff.getchannel(2)).point(lambda v: 255 if v else 0)
    regions = [("whole", None)]
    if overlay:
        regions.extend([("card", mask), ("outside card", ImageChops.invert(mask))])
    results = []
    for name, region in regions:
        stats = ImageStat.Stat(diff, region)
        percent = ImageStat.Stat(changed, region).mean[0] * 100 / 255
        results.append(f"{name}\t{percent:.2f}% changed pixels\tRGB mean abs. difference {tuple(round(v, 2) for v in stats.mean)}")
    for name, rect in sorted((named or {}).items()):
        x, y, w, h = map(round, rect)
        box = (max(0, x), max(0, y), min(left.width, x + w), min(left.height, y + h))
        if box[0] >= box[2] or box[1] >= box[3]:
            continue
        stats = ImageStat.Stat(diff.crop(box))
        percent = ImageStat.Stat(changed.crop(box)).mean[0] * 100 / 255
        results.append(f"region pixels	{name}	{percent:.2f}% changed pixels	RGB mean abs. difference {tuple(round(v, 2) for v in stats.mean)}")
    return results


def comparison_image(path):
    with Image.open(path) as source:
        if source.convert("RGBA").getchannel("A").getextrema()[1] == 0:
            raise ValueError(f"transparent frame: {path}")
        return source.convert("RGB")


def check_anchors(surface, reference, capture, geometry=GEOMETRY):
    files = [image.with_suffix(".anchors.json") for image in (reference, capture)]
    if not all(p.is_file() for p in files):
        return [], None
    first_file, second_file = [json.loads(path.read_text()) for path in files]
    first, second = first_file["anchors"], second_file["anchors"]
    prefixes = {
        "commander": ("commander", "menu."),
        "dialogs": ("dialog.",),
        "settings": ("settings.", "menu.", "dialog."),
        "pane": ("pane.", "terminal.", "menu.surface.pane", "menu.item.pane",
                 "menu.surface.terminal", "menu.item.terminal", "dialog.paste"),
    }
    prefix = prefixes.get(surface)
    if prefix:
        first = {k: v for k, v in first.items() if k.startswith(prefix)}
        second = {k: v for k, v in second.items() if k.startswith(prefix)}
    overlay = next((rect["visual"] for key, rect in first.items()
                    if key == "commander" or key.startswith("dialog.") and key.count(".") == 1), None)
    residuals = []
    for key in sorted(first.keys() | second.keys()):
        if key not in first:
            residuals.append(f"{key}\tWPF only")
        elif key not in second:
            residuals.append(f"{key}\tegui only")
        else:
            for kind in ("visual", "hit", "text"):
                a, b = first[key].get(kind), second[key].get(kind)
                if a and b:
                    delta = [round(y - x, 2) for x, y in zip(a, b)]
                    text_bounds = kind == "visual" and a == first[key].get("text") and b == second[key].get("text")
                    tolerance = TEXT if kind == "text" or text_bounds or key.endswith(".shortcut") else geometry
                    if max(map(abs, delta)) > tolerance:
                        residuals.append(f"{key}\t{kind}\t{a}\t{b}\t{delta}")
                elif bool(a) != bool(b):
                    residuals.append(f"{key}\t{kind} recorded only by {'egui' if a else 'WPF'}")
    header = f"{len(first.keys() & second.keys())} comparable anchors, {len(residuals)} residual rows"
    first_regions, second_regions = [data.get("regions", {}) for data in (first_file, second_file)]
    region_notes = []
    if surface in ("shell", "shell-f6", "pane", "narrow", "discovery"):
        for key in sorted(first_regions.keys() & second_regions.keys()):
            a, b = first_regions[key], second_regions[key]
            delta = [round(y - x, 2) for x, y in zip(a, b)]
            region_notes.append(f"region bounds\t{key}\t{a}\t{b}\t{delta}")
    return [header, *residuals, *region_notes], overlay


def save_sheet(folder, theme, index, rows):
    sheet = Image.new("RGB", (1304, sum(max(left.height, right.height) + 32 for _, left, right in rows)), "#24262d")
    draw = ImageDraw.Draw(sheet)
    y = 0
    for scene, left, right in rows:
        draw.text((8, y + 8), f"{scene} · egui", fill="white")
        draw.text((656, y + 8), f"{scene} · WPF", fill="white")
        sheet.paste(left, (8, y + 28))
        sheet.paste(right, (656, y + 28))
        y += max(left.height, right.height) + 32
    suffix = f"-{index}" if index > 1 else ""
    sheet.save(folder / f"sheet-{theme}{suffix}.png")


def build_surface(surface, roots, reference_commit=None):
    folder = BASE / surface
    if not folder.is_dir():
        return
    report = [f"{surface}: visual/hit tolerance {GEOMETRY} DIP, text/shortcut tolerance {TEXT} DIPs.",
              "Pixel metrics are exact, including rasterized text, antialiasing, shadows and background differences."]
    strict = [f"{surface}: zero geometric allowance at 0.01 DIP precision; text/shortcut tolerance {TEXT} DIPs."]
    if reference_commit:
        provenance = f"egui reference commit {reference_commit} at 1 px/DIP."
        report.append(provenance)
        strict.append(provenance)
    manifest = roots[0] / "scenes.txt"
    scenes = manifest.read_text().splitlines() if reference_commit and manifest.is_file() else reference_scenes(roots, surface)
    for scene in scenes:
        for theme in ("dark", "light"):
            if reference_commit and not match_ref(roots, scene, theme):
                report.append(f"{scene} {theme}: egui reference missing")
            elif match_ref(roots, scene, theme) and not (folder / f"{scene}-{theme}.png").is_file():
                report.append(f"{scene} {theme}: WPF capture missing")
    for theme in ("dark", "light"):
        tiles = []
        index = 1
        for capture in sorted(folder.glob(f"*-{theme}.png")):
            if capture.name.startswith("sheet-"):
                continue
            scene = capture.name.removesuffix(f"-{theme}.png")
            if surface == "pane" and not scene.startswith(("pane-", "term-")):
                continue
            reference = match_ref(roots, scene, theme)
            if not reference:
                report.append(f"\n{scene} {theme}: egui reference missing")
                continue
            try:
                left = comparison_image(reference)
                right = comparison_image(capture)
            except (OSError, ValueError) as error:
                invalid = f"\n{scene} {theme}: invalid image ({error})"
                report.append(invalid)
                strict.append(invalid)
                continue
            report.append(f"\n{scene} {theme}: {reference.relative_to(ROOT)} | {capture.relative_to(ROOT)}")
            anchors, overlay = check_anchors(surface, reference, capture)
            report.extend(anchors or ["Anchor comparison unavailable"])
            exact, _ = check_anchors(surface, reference, capture, geometry=0.0)
            strict.append(f"\n{scene} {theme}: {reference.relative_to(ROOT)} | {capture.relative_to(ROOT)}")
            strict.extend(exact or ["Anchor comparison unavailable"])
            anchor_path = reference.with_suffix(".anchors.json")
            regions = json.loads(anchor_path.read_text()).get("regions", {}) if anchor_path.is_file() else {}
            report.extend(compare_regions(left, right, overlay, regions))
            left.thumbnail((640, 480))
            right.thumbnail((640, 480))
            tiles.append((scene, left, right))
            if len(tiles) == 20:
                save_sheet(folder, theme, index, tiles)
                index += 1
                tiles.clear()
        if tiles:
            save_sheet(folder, theme, index, tiles)
    (folder / "comparison.tsv").write_text("\n".join(report) + "\n")
    (folder / "comparison-strict.tsv").write_text("\n".join(strict) + "\n")


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument("surfaces", nargs="*")
    parser.add_argument("--reference-root", type=Path)
    parser.add_argument("--reference-commit")
    args = parser.parse_args()
    if bool(args.reference_root) != bool(args.reference_commit):
        parser.error("--reference-root and --reference-commit must be used together")
    for surface in args.surfaces or PRIMARY:
        roots = [args.reference_root / surface] if args.reference_root else PRIMARY[surface]
        if args.reference_root and not roots[0].is_dir():
            parser.error(f"Missing reference folder {roots[0]}")
        build_surface(surface, roots, args.reference_commit)
