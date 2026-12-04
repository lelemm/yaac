import json
from pathlib import Path

from PIL import Image, ImageChops

root = Path(__file__).parent
views = ("source-hover", "source-expanded", "source-native-hover", "source-native-expanded", "source-unattributed")
source_id = "transcript.source.pl31-u"
row_id = "transcript.row.pl31-u"
comparison = {"wpf": {}, "eguiComparison": {}}
for theme in ("dark", "light"):
    def capture(scene):
        return root / "wpf" / f"{theme}--{scene}.png"

    base = capture("source-unattributed")
    base_img = Image.open(base).convert("RGB")
    base_row = json.loads(base.with_suffix(".anchors.json").read_text())["anchors"][row_id]
    entries = {}
    for scene in views:
        path = capture(scene)
        anchors = json.loads(path.with_suffix(".anchors.json").read_text())["anchors"]
        img = Image.open(path).convert("RGB")
        assert img.size == base_img.size == (1280, 800)
        assert anchors[row_id] == base_row
        source = anchors.get(source_id)
        assert (source is None) == (scene == "source-unattributed")
        delta = ImageChops.difference(base_img, img).getbbox()
        if scene in ("source-native-hover", "source-unattributed"):
            assert delta is None
        else:
            assert delta is not None
            _, row_top, _, row_height = base_row["visual"]
            _, hit_top, _, hit_height = source["hit"]
            assert hit_top + hit_height <= delta[1] < delta[3] <= row_top + row_height
        entry = {"viewport": img.size, "row": anchors[row_id], "source": source, "changedPixelsBoundsVsUnattributed": delta}
        if scene in ("source-hover", "source-expanded"):
            filename = f"{scene}-message-{scene}-{theme}.png"
            ref = root / "egui-reference" / filename
            ref_anchors = json.loads(ref.with_suffix(".anchors.json").read_text())["anchors"]
            entry["eguiReferenceSource"] = ref_anchors[source_id]
            candidate = root / "egui-candidate" / filename
            if candidate.is_file():
                comparison["eguiComparison"][filename] = {
                    "pngBytesEqual": ref.read_bytes() == candidate.read_bytes(),
                    "decodedPixelsEqual": ImageChops.difference(Image.open(ref).convert("RGBA"), Image.open(candidate).convert("RGBA")).getbbox(alpha_only=False) is None,
                    "anchorBytesEqual": ref.with_suffix(".anchors.json").read_bytes() == candidate.with_suffix(".anchors.json").read_bytes(),
                }
        entries[scene] = entry
    comparison["wpf"][theme] = entries

print(json.dumps(comparison, indent=2))
