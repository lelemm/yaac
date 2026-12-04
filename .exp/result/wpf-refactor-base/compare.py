import csv, json, sys
from pathlib import Path

baseline, candidate = map(Path, sys.argv[1:])
prefixes = {
    '64@keyboard': ('commander', 'menu.header.commander.', 'menu.item.'),
    'd-inbox-inputs': ('dialog.inbox',),
    'settings-hubs@rename': ('settings.',)
}
out = csv.writer(sys.stdout, delimiter='\t', lineterminator='\n')
out.writerow(('fixture', 'anchor', 'part', 'reference', 'combined', 'delta'))
for source in sorted(baseline.glob('*.anchors.json')):
    _, scene = source.name.removesuffix('.anchors.json').split('--', 1)
    old, new = (json.loads(p.read_bytes()) for p in (source, candidate/source.name))
    assert old['viewport'] == new['viewport'], (source.name, old['viewport'], new['viewport'])
    old, new = old['anchors'], new['anchors']
    for key in sorted(old.keys() | new.keys()):
        if not key.startswith(prefixes[scene]):
            continue
        a, b = old.get(key, {}), new.get(key, {})
        for part in sorted(a.keys() | b.keys()):
            left, right = a.get(part), b.get(part)
            delta = [round(y-x, 6) for x,y in zip(left,right)] if isinstance(left,list) and isinstance(right,list) else None
            out.writerow((source.name.removesuffix('.anchors.json'), key, part, left, right, delta))
