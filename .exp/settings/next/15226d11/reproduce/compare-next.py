import csv
import importlib.util
import json
import os
import re
import shutil
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

base = Path(__file__).resolve().parent
worktree = base.parents[1]
solo = worktree.parent / 'wpf-settings/target/settings-evidence'
round3 = worktree.parent / 'wpf-round3-base/target/round3/wpf'
archive = base / 'archive'
compare_source = base / 'wpf-parity-compare.py'
os.environ['YAAC_PARITY_SCENES_SOURCE'] = str(worktree / 'crates/yaac-app/src/screenshot.rs')
spec = importlib.util.spec_from_file_location('parity_compare', compare_source)
compare = importlib.util.module_from_spec(spec)
spec.loader.exec_module(compare)

def anchors(path):
    return json.loads(path.with_suffix('.anchors.json').read_text())

def egui_index(folder):
    return {(d['scene'], d['theme']): p for p in folder.glob('*.png') if (d := anchors(p))}

def image(path):
    with Image.open(path) as source:
        rgba = source.convert('RGBA')
        assert rgba.getchannel('A').getextrema()[0] >= 254, path
        rgb = rgba.convert('RGB')
        assert any(a != b for a, b in rgb.getextrema()), path
        return rgb

def percent(left, right):
    if left.size != right.size:
        return 'size mismatch'
    d = ImageChops.difference(left, right)
    mask = ImageChops.lighter(ImageChops.lighter(d.getchannel(0), d.getchannel(1)), d.getchannel(2))
    return f'{100*(1-mask.histogram()[0]/(d.width*d.height)):.2f}'

def region_for(doc, scene):
    if scene == 'term-panel-open@search':
        return (584, 458, 952, 498)
    if scene == 'term-panel-open':
        return (48, 410, 960, 587)
    region = 'pane' if scene.startswith('pane-') else 'settings'
    x, y, w, h = map(round, doc['regions'].get(region, (0, 0, *doc['viewport'][:2])))
    return x, y, x+w, y+h

def numbers(area, first, second):
    if second is None:
        return '', ''
    return tuple(re.search(r'(\d+) residual rows', compare.check_anchors(area, first, second, g)[0][0])[1]
                 for g in (1.0, 0.0))

def preserve(source, folder, stem):
    folder.mkdir(parents=True, exist_ok=True)
    for ext in ('.png', '.anchors.json'):
        shutil.copyfile(source.with_suffix(ext), folder / (stem + ext))

archive.mkdir(exist_ok=True)
pinned = egui_index(base / 'egui-pinned')
candidate = egui_index(base / 'egui-candidate')
wpf = {p.stem: p for p in (base / 'wpf').glob('batch-*/*.png')}
prior = {p.stem: p for p in round3.glob('batch-*/*.png')}
rows = list(csv.reader((base / 'scenes.tsv').open(), delimiter='\t'))
assert len(wpf) == len(pinned) == len(candidate) == len(rows)*2, (len(wpf),len(pinned),len(candidate))
fields = ['area','scene','theme','round3_diag','round3_strict','integrated_diag','integrated_strict',
          'solo_diag','solo_strict','round3_whole_pct','integrated_whole_pct','solo_whole_pct',
          'round3_scope_pct','integrated_scope_pct','solo_scope_pct','integrated_vs_solo_scope_pct',
          'egui_changed_pct','egui_anchor_changes','egui_region_changes','round3_batch','solo_capture']
with (archive / 'comparison.tsv').open('w') as tsv, (archive / 'anchor-details.txt').open('w') as details:
    writer = csv.writer(tsv, delimiter='\t', lineterminator='\n')
    writer.writerow(fields)
    for area, scene, solo_hint in rows:
        for theme in ('dark','light'):
            stem = f'{theme}--{scene}'
            ref, egui, integrated = pinned[scene,theme], candidate[scene,theme], wpf[stem]
            old = prior.get(stem)
            local = next(solo.glob(f'{solo_hint}*/{stem}.png'), None)
            a,b,c = map(image,(ref,egui,integrated))
            o = image(old) if old else None
            s = image(local) if local else None
            assert a.size == b.size == c.size, (stem,a.size,b.size,c.size)
            ra, rb = anchors(ref), anchors(egui)
            keys = sorted(k for k in ra['anchors'].keys() | rb['anchors'].keys() if ra['anchors'].get(k)!=rb['anchors'].get(k))
            regions = sorted(k for k in ra['regions'].keys() | rb['regions'].keys() if ra['regions'].get(k)!=rb['regions'].get(k))
            box = region_for(ra, scene)
            v = lambda x: percent(a,x) if x else ''
            w = lambda x: percent(a.crop(box),x.crop(box)) if x else ''
            writer.writerow([area,scene,theme,*numbers(area,ref,old),*numbers(area,ref,integrated),
                *numbers(area,ref,local),v(o),v(c),v(s),w(o),w(c),w(s),
                percent(c.crop(box),s.crop(box)) if s else '',percent(a,b),','.join(keys),
                ','.join(regions),old.parent.name if old else '',local.parent.name if local else ''])
            for tag, capture in [('round3',old),('integrated',integrated),('solo',local)]:
                if capture:
                    report,_=compare.check_anchors(area,ref,capture)
                    strict,_=compare.check_anchors(area,ref,capture,0.0)
                    details.write(f'\n{stem} {tag}\n'+'\n'.join(report)+'\nstrict\n'+'\n'.join(strict)+'\n')
            for tag, source in [('egui-pinned',ref),('egui-integrated',egui),('wpf',integrated)]:
                preserve(source, archive/tag, stem)
            strip=[('egui 210f355b',a),('WPF 15226d11',c)]
            if o: strip.append(('WPF 2d96f0b1',o))
            sheet=Image.new('RGB',(sum(im.width for _,im in strip),max(im.height for _,im in strip)+26),'#202228')
            x=0
            for title,im in strip:
                ImageDraw.Draw(sheet).text((x+8,6),f'{scene} · {theme} · {title}',fill='white')
                sheet.paste(im,(x,26)); x+=im.width
            (archive/'side-by-side').mkdir(exist_ok=True)
            sheet.save(archive/'side-by-side'/f'{stem}.png')
