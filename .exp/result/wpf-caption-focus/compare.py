"""Compare the recorded rail and caption controls in captured frames."""
import hashlib
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

root = Path(__file__).resolve().parent
sources = ("baseline", "candidate", "egui-pinned")
scenes = {
    "35": ("rail", "sidebar-strip", ("sidebar.bar.expand", "sidebar.bar.back", "sidebar.bar.forward", "titlebar.add-pane")),
    "narrow-720x600-chat": ("rail", "conversation", ("sidebar.bar.expand", "sidebar.bar.search",
                             "sidebar.bar.back", "sidebar.bar.forward", "sidebar.bar.new")),
    "02@compact-open": ("caption", "compact-agents-open", ("agents.compact", "agents.compact.card")),
    "narrow-720-update": ("caption", "caption-update", ("titlebar.update", "titlebar.minimize",
                           "titlebar.maximize", "titlebar.close", "sidebar.bar.back", "sidebar.bar.forward")),
}
report = {}
(root / "crops").mkdir(exist_ok=True)
for scene, (batch, egui_name, controls) in scenes.items():
    for theme in ("dark", "light"):
        key = f"{theme}--{scene}"
        recorded = {}
        rasters = {}
        for source in sources:
            if source == "egui-pinned":
                prefix = root / source / f"{scene}-{egui_name}-{theme}"
            else:
                prefix = root / source / batch / key
            png = prefix.with_suffix(".png")
            data = json.loads(prefix.with_suffix(".anchors.json").read_text())
            with Image.open(png) as png_image:
                rasters[source] = np.array(png_image.convert("RGB"))
            recorded[source] = {
                "path": str(png.relative_to(root)),
                "sha256": hashlib.sha256(png.read_bytes()).hexdigest(),
                "dimensions": list(rasters[source].shape[:2][::-1]),
                "anchors": {name: data["anchors"].get(name) for name in controls},
            }
        report[key] = recorded
        windows_base, windows_candidate = (rasters[source] for source in sources[:2])
        if windows_base.shape == windows_candidate.shape:
            report[key]["wpf_frame_changed_pixels"] = int(np.any(
                windows_base != windows_candidate, axis=2).sum())
        crops = []
        measured = {}
        for control in controls:
            windows_rects = [recorded[source]["anchors"][control] for source in sources[:2]]
            crops_by_source = {}
            for source in sources:
                anchor = recorded[source]["anchors"][control]
                if not anchor:
                    continue
                x, y, width, height = anchor["visual"]
                pixels = rasters[source]
                left, top = max(0, math.floor(x)), max(0, math.floor(y))
                right = min(pixels.shape[1], math.ceil(x + width))
                bottom = min(pixels.shape[0], math.ceil(y + height))
                if left >= right or top >= bottom:
                    continue
                crops_by_source[source] = pixels[top:bottom, left:right]
            if windows_rects[0] and windows_rects[1]:
                before = crops_by_source.get("baseline")
                after = crops_by_source.get("candidate")
                if before is not None and after is not None and before.shape == after.shape:
                    measured[control] = int(np.any(before != after, axis=2).sum())
            if crops_by_source:
                crops.append(crops_by_source)
        report[key]["wpf_crop_changed_pixels"] = measured
        if crops:
            col_width = max(crop.shape[1] for row in crops for crop in row.values()) + 8
            row_heights = [max(crop.shape[0] for crop in row.values()) + 8 for row in crops]
            grid = Image.new("RGB", (col_width * len(sources), sum(row_heights)), "#747474")
            top = 0
            for row, height in zip(crops, row_heights):
                for column, source in enumerate(sources):
                    if source in row:
                        grid.paste(Image.fromarray(row[source]), (4 + column * col_width, top + 4))
                top += height
            grid.save(root / "crops" / f"{key}.png")
(root / "comparison.json").write_text(json.dumps(report, indent=2) + "\n")
