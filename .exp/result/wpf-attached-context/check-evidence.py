import json
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

root = Path(__file__).parent
standalone = "transcript.markup.pl30-u.context"
attached = "transcript.markup.pl31-u.context"
source = "transcript.source.pl31-u"
section = "transcript.context.section.pl31-u.0"
scenes = ("context-attached", "context-expanded")
result = {"wpf": {}, "sameHostEguiControls": {}}

for base in sorted((root / "egui-base").glob("*.png")):
    candidate = root / "egui-candidate" / base.name
    same_anchors = candidate.with_suffix(".anchors.json").read_bytes() == base.with_suffix(".anchors.json").read_bytes()
    assert same_anchors
    delta = ImageChops.difference(Image.open(candidate).convert("RGB"), Image.open(base).convert("RGB")).getbbox()
    if "source-hover" in base.name:
        # The existing sidebar spinner is animated independently of the transcript.
        assert delta is None or (delta[0] >= 22 and delta[1] >= 122 and delta[2] <= 34 and delta[3] <= 134)
    else:
        assert delta is None
    result["sameHostEguiControls"][base.name] = {"pixelDeltaBounds": delta, "anchorBytesEqual": same_anchors}

receipts = {folder: json.loads((root / folder / "receipt.json").read_text()) for folder in ("wpf", "native")}
assert len(receipts["wpf"]["fixtures"]) == 4 and all(f["passed"] for f in receipts["wpf"]["fixtures"])
assert len(receipts["native"]["fixtures"]) == 2 and all(f["passed"] for f in receipts["native"]["fixtures"])
result["jobs"] = {folder: data["job"] for folder, data in receipts.items()}

for theme in ("dark", "light"):
    native = json.loads((root / "native" / f"{theme}--context-attached.probe.json").read_text())
    assert native["passed"]
    events = native["events"]
    assert [e["focusedId"] for e in events] == [
        "timeline", attached, source, standalone, standalone, source, source, attached,
        attached, attached, attached, "timeline", "timeline", "timeline", "timeline", "timeline",
    ]
    assert events[1]["focusedName"] == "Context"
    assert events[3]["focusedName"] == "System reminder"
    assert events[8]["elements"][section]["name"] == "YAAC skill catalog"
    assert [events[i]["elements"][section] is not None for i in (1, 8, 9, 10, 13, 15)] == [
        False, True, False, True, False, True,
    ]
    assert events[13]["elements"]["transcript.row.pl0-a"] is not None
    assert events[15]["elements"][source]["itemStatus"] == "14:53 · Sent from workstation (egui)"

    width, height = 820, 490
    sheet = Image.new("RGB", (width * 2, (height + 26) * 2), (25, 28, 34))
    pen = ImageDraw.Draw(sheet)
    for i, scene in enumerate(scenes):
        wpf_path = root / "wpf" / f"{theme}--{scene}.png"
        egui_path = next((root / "egui-candidate").glob(f"{scene}-*{theme}.png"))
        wpf = json.loads(wpf_path.with_suffix(".anchors.json").read_text())["anchors"]
        egui = json.loads(egui_path.with_suffix(".anchors.json").read_text())["anchors"]
        entry = {key: {"wpf": wpf[key], "egui": egui[key]} for key in (standalone, attached, source)}
        assert wpf[attached]["hit"][2:] == egui[attached]["hit"][2:] == [576, 28]
        assert wpf[source]["hit"][2] == egui[source]["hit"][2] == 600
        assert wpf[standalone]["hit"][2:] == egui[standalone]["hit"][2:] == [800, 28]
        assert "transcript.source.pl30-u" not in wpf
        with Image.open(wpf_path) as image:
            wpf_image = image.convert("RGB")
            for key in (attached, standalone):
                x, y, w, h = map(int, wpf[key]["hit"])
                colors = {wpf_image.getpixel((x + w - 30, y + offset)) for offset in (-1, 0, h // 2, h - 1, h)}
                assert len(colors) == 1
            entry["quietHeaderBackgroundVerified"] = True
        result["wpf"][f"{theme}--{scene}"] = entry
        for j, path in enumerate((wpf_path, egui_path)):
            with Image.open(path) as image:
                pen.text((width * j + 8, (height + 26) * i + 8), f"{'WPF' if j == 0 else 'egui'} / {scene}", fill="white")
                sheet.paste(image.crop((370, 120, 1190, 610)), (width * j, (height + 26) * i + 26))
    sheet.save(root / f"comparison-{theme}.png")

print(json.dumps(result, indent=2))
