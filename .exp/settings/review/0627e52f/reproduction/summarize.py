import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw

root = Path(__file__).resolve().parent
report = root / "archive"
report.mkdir(exist_ok=True)
with (report / "native.tsv").open("w") as out:
    print("scenario\ttheme\tjob\tpid\thwnd\tsteps\tfocus_after_escape\tpassed", file=out)
    for scenario in ("baseline-fallback", "opener", "fallback", "blank-key"):
        directory = root / scenario
        receipt = json.loads((directory / "receipt.json").read_text())
        for theme in ("dark", "light"):
            scene = "13" if scenario == "opener" else "22k"
            trace = json.loads((directory / f"{theme}--{scene}.probe.json").read_text())
            events = trace["events"]
            assert trace["pid"] > 0 and trace["hwnd"]
            expected = scenario != "baseline-fallback"
            assert trace["passed"] == expected, (scenario, theme, trace["passed"])
            assert all(event["foregroundHwnd"] == trace["hwnd"] for event in events)
            assert events[-1]["key"] == "Escape"
            focused = events[-1].get("focusedId")
            if expected:
                assert all(event.get("matched", True) for event in events)
                desired = ("settings.section.ssh.action.addSsh" if scenario == "opener"
                           else "settings.row.ssh:legacy.action.setUp")
                assert focused == desired
            else:
                assert not focused
                assert not events[-1]["elements"]["settings.flow.signIn.field.keyPath"]
            print(scenario, theme, receipt["job"], trace["pid"], trace["hwnd"],
                  len(events) - 1, focused or events[-1].get("focusedName"), expected,
                  sep="\t", file=out)

with (report / "paint.tsv").open("w") as out:
    print("theme\tbase-to-fixed pixel delta\tfixed-to-egui pixel delta\tchanged box\tssh anchors changed", file=out)
    for theme in ("dark", "light"):
        scene = f"{theme}--22k"
        sources = ("egui-reference", "paint-baseline", "paint")
        loaded = [Image.open(root / source / f"{scene}.png") for source in sources]
        for frame in loaded:
            assert frame.convert("RGBA").getchannel("A").getextrema()[0] >= 254
        assert loaded[1].convert("RGBA").getchannel("A").tobytes() == loaded[2].convert("RGBA").getchannel("A").tobytes()
        reference, before, fixed = [frame.convert("RGB") for frame in loaded]
        maps = [json.loads((root / source / f"{scene}.anchors.json").read_text()) for source in sources]
        button = "settings.flow.signIn.action.connect"
        assert button in maps[2]["anchors"]
        a0, a1 = [{key: value for key, value in anchor_map["anchors"].items()
                   if key.startswith("settings.flow.signIn.")} for anchor_map in maps[1:]]
        changed = sorted(key for key in a0.keys() | a1.keys() if a0.get(key) != a1.get(key))

        def diff_pixels(first, second):
            return sum(pixel != (0, 0, 0) for pixel in ImageChops.difference(first, second).get_flattened_data())

        diff = ImageChops.difference(before, fixed)
        print(theme, diff_pixels(before, fixed), diff_pixels(fixed, reference),
              diff.getbbox(), ", ".join(changed) or "none", sep="\t", file=out)

        gap, caption_height = 10, 28
        width, height = fixed.size
        sheet = Image.new("RGB", (width * 3 + gap * 4, height + gap + caption_height), "#222222")
        draw = ImageDraw.Draw(sheet)
        for index, (frame, label) in enumerate(zip((reference, before, fixed), ("egui 210f355b", "WPF base 78903c21", "WPF review fix"))):
            x = gap + index * (width + gap)
            draw.text((x, 8), label, fill="#eee")
            sheet.paste(frame, (x, caption_height))
        sheet.save(report / f"{scene}--comparison.png")

with (report / "egui.tsv").open("w") as out:
    print("frame\tRGB identical\tanchors and regions identical", file=out)
    for reference in sorted((root / "egui-pinned").glob("*.png")):
        candidate = root / "egui-candidate" / reference.name
        png_equal = ImageChops.difference(Image.open(reference).convert("RGB"),
                                          Image.open(candidate).convert("RGB")).getbbox() is None
        anchors_equal = all(json.loads(reference.with_suffix(".anchors.json").read_text())[key] ==
                            json.loads(candidate.with_suffix(".anchors.json").read_text())[key]
                            for key in ("anchors", "regions"))
        assert png_equal and anchors_equal, reference
        print(reference.name, png_equal, anchors_equal, sep="\t", file=out)

with (report / "compact.tsv").open("w") as out:
    print("theme\tsize\talpha min\talpha max", file=out)
    for theme in ("dark", "light"):
        frame = Image.open(root / "paint" / f"{theme}--narrow-360x480-settings-targets.png")
        alpha = frame.convert("RGBA").getchannel("A").getextrema()
        assert frame.size == (360, 480) and alpha[0] >= 254
        print(theme, "360x480", *alpha, sep="\t", file=out)
