import json
from pathlib import Path
import sys

base_dir, tip_dir = map(Path, sys.argv[1:])

def probes(folder, theme):
    p = folder / f'{theme}--pane-wide-diff@side.renderer.stderr'
    log = p.read_text(encoding='utf-8-sig')
    return {r['side']:r for r in (json.loads(line.split('DIFF PAN ',1)[1]) for line in log.splitlines() if 'DIFF PAN ' in line)}

print('theme\tside\tbase range\tcandidate range\tbase end\tcandidate end\tbase home\tcandidate home\tbase pan\tcandidate pan\tbase travel\tcandidate travel')
for theme in ('dark','light'):
    base = probes(base_dir, theme)
    tip = probes(tip_dir, theme)
    for side in ('left','right'):
        values = (base[side], tip[side])
        results = [
            [x['range'] for x in values],
            [x['afterEnd']['offset'] for x in values],
            [x['afterHome']['offset'] for x in values],
            [x['afterTrack']['offset'] for x in values],
            [x['travel'] for x in values],
        ]
        print('\t'.join((theme,side,*(f'{v:.3f}' for pair in results for v in pair))))
        for x in values:
            assert abs(x['range'] - x['amount']) < .01, (theme, side, x)
            assert abs(x['range'] - x['afterTrack']['offset']) < .01, (theme, side, x)
            assert abs(x['otherOffset'] - x['otherBefore']) < .01, (theme, side, x)
        for pair in results[:-1]:
            assert abs(pair[0] - pair[1]) < .01, (theme, side, pair)

from PIL import Image, ImageChops
for theme in ('dark', 'light'):
    start_dirs = (base_dir.parent / 'base', tip_dir.parent / 'final')
    folders = (*start_dirs, base_dir, tip_dir)
    stem = f'{theme}--pane-wide-diff@side'
    anchors = [json.loads((folder / f'{stem}.anchors.json').read_text())['anchors'] for folder in folders]
    for before, after in ((anchors[0], anchors[2]), (anchors[1], anchors[3])):
        rows = lambda items: {key: value for key, value in items.items() if key.startswith('pane.diff.')}
        assert rows(before) == rows(after)
        for side in ('left', 'right'):
            key = f'pane.document.scrollbar.{side}'
            assert before[key]['hit'] == after[key]['hit']
            assert before[key]['visual'][2:] == after[key]['visual'][2:]
            expected_right = after[key]['hit'][0] + after[key]['hit'][2]
            actual_right = after[key]['visual'][0] + after[key]['visual'][2]
            assert abs(actual_right - expected_right) < .01
    panes = [Image.open(folder / f'{stem}.png').convert('RGB').crop((496, 138, 960, 573)) for folder in folders]
    assert ImageChops.difference(panes[2], panes[3]).getbbox() is None
    assert ImageChops.difference(panes[1], panes[3]).getbbox() is not None
