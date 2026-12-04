import json
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

root = Path(__file__).parent
base = root / "wpf-base"
paint = root / "wpf-candidate"
egui = root / "egui-candidate"
scenes = ("short", "long", "wrap", "code", "file")
result = {}
for theme in ("dark", "light"):
    fixture = f"user-bubbles-user-bubble-widths-{theme}"
    wpf_path = paint / f"{theme}--user-bubbles.png"
    egui_path = egui / f"{fixture}.png"
    wpf = json.loads(wpf_path.with_suffix(".anchors.json").read_text())["anchors"]
    approved = json.loads(egui_path.with_suffix(".anchors.json").read_text())["anchors"]
    wpf_image = Image.open(wpf_path).convert("RGB")
    egui_image = Image.open(egui_path).convert("RGB")
    item = {}
    for sample in scenes:
        key = f"transcript.source.bubble-{sample}"
        native_box, egui_box = (a[key]["hit"] for a in (wpf, approved))
        item[sample] = {"wpf": native_box, "egui": egui_box}
        assert native_box[2] == egui_box[2]
        assert native_box[0] + native_box[2] == egui_box[0] + egui_box[2] == 1180
    assert item["short"]["wpf"] == item["short"]["egui"] == [1052, 88, 128, 38]
    assert item["long"]["wpf"][3] == item["long"]["egui"][3] == 38
    assert all(item[s]["wpf"][2] == 600 for s in ("wrap", "code", "file"))
    x, y, width, _ = item["short"]["wpf"]
    straight = [int(x + width / 2), y]
    interior = [straight[0], y + 5]
    top = {label: im.getpixel(tuple(straight)) for label, im in (("wpf", wpf_image), ("egui", egui_image))}
    fills = {label: im.getpixel(tuple(interior)) for label, im in (("wpf", wpf_image), ("egui", egui_image))}
    assert top == fills
    old_source = json.loads((base / f"{theme}--source-hover.anchors.json").read_text())["anchors"]["transcript.source.pl31-u"]
    new_source = json.loads((paint / f"{theme}--source-hover.anchors.json").read_text())["anchors"]["transcript.source.pl31-u"]
    team_sender = f"{theme}--03@from.png"
    assert (paint / team_sender).read_bytes() == (base / team_sender).read_bytes()
    assert (paint / team_sender).with_suffix(".anchors.json").read_bytes() == (base / team_sender).with_suffix(".anchors.json").read_bytes()
    controls = {}
    for pattern in ("03@from*", "source-hover*"):
        prior = next((root / "egui-base").glob(f"{pattern}{theme}.png"))
        current = egui / prior.name
        assert prior.with_suffix(".anchors.json").read_bytes() == current.with_suffix(".anchors.json").read_bytes()
        diff = ImageChops.difference(Image.open(prior).convert("RGB"), Image.open(current).convert("RGB"))
        bbox = diff.getbbox()
        if "source-hover" in prior.name:
            assert bbox is None or (bbox[0] >= 22 and bbox[1] >= 122 and bbox[2] <= 34 and bbox[3] <= 134)
        else:
            assert bbox is None
        controls[prior.name] = {"bbox": bbox, "changedPixels": sum(pixel != (0, 0, 0) for pixel in diff.get_flattened_data())}
    result[theme] = {
        "bubbleHits": item, "straightTopRgb": top, "interiorFillRgb": fills,
        "oldWpfSource": old_source, "newWpfSource": new_source, "sameHostEguiControls": controls,
    }
    sheet = Image.new("RGB", (820 * 2, 525), (27, 29, 33))
    draw = ImageDraw.Draw(sheet)
    for i, (label, im) in enumerate((("WPF", wpf_image), ("Same-host egui", egui_image))):
        draw.text((i * 820 + 10, 10), label, fill="white")
        sheet.paste(im.crop((370, 72, 1190, 560)), (i * 820, 30))
    sheet.save(root / f"bubble-comparison-{theme}.png")
print(json.dumps(result, indent=2))
