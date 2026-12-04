"""Compare the two WPF group renders and verify the repeated native keyboard plan."""
import csv
import json
from pathlib import Path
from PIL import Image, ImageChops


root = Path(__file__).resolve().parent
baseline = root / "wpf-final-groups"
candidate = root / "wpf-modality-groups"
native = root / "wpf-modality-native"
themes = ("dark", "light")
scenes = ("discovery", "discovery@more", "discovery@focus")

for folder, count in ((candidate, 6), (native, 2)):
    receipt = json.loads((folder / "receipt.json").read_text())
    assert len(receipt["fixtures"]) == count and all(fixture["passed"] for fixture in receipt["fixtures"])
    print(folder.name, receipt["job"], count)

with (root / "modality-pixels.tsv").open("w", newline="") as table:
    rows = csv.writer(table, delimiter="\t", lineterminator="\n")
    rows.writerow(("theme", "pose", "size", "changed_pixels", "same_anchors"))
    for theme in themes:
        for scene in scenes:
            name = f"{theme}--{scene}"
            with Image.open(baseline / (name+".png")) as old, Image.open(candidate / (name+".png")) as new:
                first, second = old.convert("RGBA"), new.convert("RGBA")
                assert first.size == second.size == (1280, 800)
                channels = ImageChops.difference(first, second).split()
                mask = channels[0]
                for channel in channels[1:]:
                    mask = ImageChops.lighter(mask, channel)
                difference = mask.width*mask.height-mask.histogram()[0]
            old_anchors, new_anchors = [json.loads((folder/(name+".anchors.json")).read_text()) for folder in (baseline, candidate)]
            same_anchors = old_anchors == new_anchors
            rows.writerow((theme, scene, first.size, difference, same_anchors))
            assert difference == 0 and same_anchors, name
        data = json.loads((native / f"{theme}--discovery.probe.json").read_text())
        trace = data["events"]
        assert data["passed"] and len(trace) == 22
        assert {event["foregroundHwnd"] for event in trace} == {data["hwnd"]}
        assert all(event["matched"] for event in trace[1:])
        assert trace[20]["focusedName"] == "Hide discovered sessions"
        assert trace[21]["focusedName"] == "Show 10 discovered sessions"
        print(theme, len(trace)-1, "real key steps")
