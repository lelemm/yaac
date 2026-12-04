import json
from pathlib import Path
import sys

from PIL import Image, ImageChops

base, candidate, egui = map(Path, sys.argv[1:])
scenes = ('side', 'fold', 'expanded')
themes = ('dark', 'light')

def anchors(folder, name):
    return json.loads((folder / name).read_text())['anchors']

print('scene\ttheme\tcolumn\tbase WPF thumb\tcandidate WPF thumb\tapproved egui thumb\tcandidate minus egui\tWPF track\tapproved egui track')
for scene in scenes:
    for theme in themes:
        name = f'{theme}--pane-wide-diff@{scene}.anchors.json'
        before = anchors(base, name)
        after = anchors(candidate, name)
        reference = anchors(egui, f'{theme}-wide-diff@{scene}.anchors.json')
        diff_rows = lambda a: {key:value for key,value in a.items() if key.startswith('pane.diff.')}
        assert diff_rows(before) == diff_rows(after), (scene, theme)
        name = name.replace('.anchors.json', '.png')
        with Image.open(base / name) as image_before, Image.open(candidate / name) as image_after:
            # Pane source viewport at the reference capture dimensions. Exclude the scrollbar lane.
            viewport = (496, 138, 960, 573)
            assert ImageChops.difference(image_before.crop(viewport).convert('RGB'),
                image_after.crop(viewport).convert('RGB')).getbbox() is None, (scene, theme)
        for column in ('left', 'right') if scene == 'side' else ('left',):
            key = f'pane.document.scrollbar.{column}'
            values = [data[key]['visual'][2] for data in (before, after, reference)]
            assert before[key]['hit'] == after[key]['hit']
            hit = [after[key]['hit'], reference[key]['hit']]
            if scene == 'side':
                assert hit[0] == hit[1]
                assert abs(values[1] - values[2]) < 2
            else:
                assert after[key] == before[key]
            fields = scene, theme, column, *(f'{v:.3f}' for v in values), f'{values[1]-values[2]:+.3f}', *map(str,hit)
            print('\t'.join(fields))

for theme in themes:
    for folder in (base, candidate):
        collapsed = anchors(folder, f'{theme}--pane-wide-diff@fold.anchors.json')
        expanded = anchors(folder, f'{theme}--pane-wide-diff@expanded.anchors.json')
        for line in range(5, 17):
            key = f'pane.diff.unified.{line}.{line}.number.old'
            assert key not in collapsed and key in expanded, (folder, theme, key)
