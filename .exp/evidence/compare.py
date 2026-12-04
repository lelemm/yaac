import csv
import json
import runpy
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops

root = Path.home() / 'yaac-ux-shots'
out = Path(__file__).parent
compare = runpy.run_path(str(root / 'notes/wpf-parity-compare.py'))
published = root / 'egui/wpf-parity/f60551cd'
fixtures = {
    'discovery-baseline': 'discovery',
    'discovery@long': 'discovery',
    '01': 'shell',
    'narrow-720x600-chat': 'narrow',
    'narrow-720x600-drawer': 'narrow',
    '36@usage': 'shell',
    'narrow-720x600-usage': 'narrow',
    '07': 'shell',
}
scope = ('sidebar.', 'menu.surface.sidebar.usage', 'menu.header.sidebar.usage.', 'menu.item.shell.story')
target = {
    'sidebar.footer.settings', 'sidebar.footer.status', 'sidebar.scroll', 'sidebar.list.viewport',
    'sidebar.bar.needs', 'sidebar.group.muted', 'menu.surface.sidebar.usage',
    'menu.header.sidebar.usage.usage', 'menu.header.sidebar.usage.hub', 'menu.item.shell.story',
}

def fieldmap(path):
    data = json.loads(path.with_suffix('.anchors.json').read_text())['anchors']
    return {(key, field): value for key, fields in data.items() if key.startswith(scope)
            for field, value in fields.items()}

def compare_fields(reference, measured, fields):
    return sum(error(reference[key], measured[key]) > (2 if key[1] == 'text' else 1)
               for key in fields)

def error(a, b):
    return max(abs(x - y) for x, y in zip(a, b))

def write(name, columns, rows):
    with (out / (name + '.tsv')).open('w', newline='') as f:
        writer = csv.writer(f, delimiter='\t', lineterminator='\n')
        writer.writerow(columns)
        writer.writerows(rows)

summary, measurements, recheck, all_deltas = [], [], [], []
(out / 'sheets').mkdir(exist_ok=True)
for scene, surface in fixtures.items():
    for theme in ('dark', 'light'):
        reference = compare['match_ref']([published / surface, out / 'reference', out / 'reference-paired'], scene, theme)
        before, after = [out / side / f'{scene}-{theme}.png' for side in ('before', 'after')]
        paths = [reference, before, after]
        ref, prior, current = map(fieldmap, paths)
        stable = ref.keys() & prior.keys() & current.keys()
        matched_before, matched_after = ref.keys() & prior.keys(), ref.keys() & current.keys()
        row = (scene, theme, len(stable), compare_fields(ref, prior, stable),
               compare_fields(ref, current, stable), len(matched_before), len(matched_after),
               len(ref.keys() - prior.keys()), len(ref.keys() - current.keys()))
        summary.append(row)
        for key in sorted(ref.keys() | prior.keys() | current.keys()):
            a, b, c = (m.get(key) for m in (ref, prior, current))
            e1 = '' if a is None or b is None else round(error(a, b), 3)
            e2 = '' if a is None or c is None else round(error(a, c), 3)
            measurement = (scene, theme, *key, a, b, c, e1, e2)
            if key[0] in target:
                measurements.append(measurement)
            tol = 2 if key[1] == 'text' else 1
            if a is None or b is None or c is None or e1 > tol or e2 > tol:
                all_deltas.append(measurement)
        images = [Image.open(path).convert('RGBA') for path in paths]
        width, height = images[0].size
        sheet = Image.new('RGB', (3 * width + 16, height + 28), '#24262d')
        draw = ImageDraw.Draw(sheet)
        for i, (label, icon) in enumerate(zip(('Pinned egui', 'Baseline WPF', 'Updated WPF'), images)):
            x = i * (width + 8)
            if icon.getchannel('A').getextrema()[1] == 0:
                label += ' — transparent capture'
            else:
                sheet.paste(icon.convert('RGB'), (x, 28))
            draw.text((x + 4, 6), label, fill='white')
        sheet.save(out / 'sheets' / f'{scene}-{theme}.png')
        fresh = [compare['match_ref']([out / n], scene, theme)
                 for n in ('reference-paired', 'reference-rebuilt')]
        if all(fresh):
            one, two = [Image.open(path).convert('RGB') for path in fresh]
            recheck.append((scene, theme, one.size == two.size,
                            one.size == two.size and ImageChops.difference(one, two).getbbox() is None,
                            fieldmap(fresh[0]) == fieldmap(fresh[1])))
write('summary', ('scene', 'theme', 'stable_fields', 'stable_residuals_before', 'stable_residuals_after',
                  'comparable_before', 'comparable_after', 'missing_before', 'missing_after'), summary)
columns = ('scene', 'theme', 'anchor', 'field', 'reference', 'before', 'after', 'before_error', 'after_error')
write('targeted', columns, measurements)
write('residuals', columns, all_deltas)
write('egui-recheck', ('scene', 'theme', 'same_size', 'identical_pixels', 'identical_sidebar_fields'), recheck)
