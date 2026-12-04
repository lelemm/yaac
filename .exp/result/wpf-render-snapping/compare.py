import csv
import json
import math
import shutil
from pathlib import Path

import numpy as np
from PIL import Image

work = Path(__file__).resolve().parent
wt = work.parent
archive = wt/'wpf-round3-base/.exp/result/wpf-round3-base'
commander = wt/'wpf-commander-paint/.exp/result/commander-final/egui-pinned'
refs = work/'pinned'
refs.mkdir(exist_ok=True)
scenes = ('64@keyboard', '64@hover', '17@target', '03@from')
themes = ('dark', 'light')
labels = ['base', *(line.split('\t')[0] for line in (work/'variants.tsv').read_text().splitlines())]

if any(not (refs/f'{theme}--{scene}.png').exists() for theme in themes for scene in scenes):
    for scene in scenes[:2]:
        for theme in themes:
            for suffix in ('png', 'anchors.json'):
                shutil.copy2(commander/f'{scene}-commander-{theme}.{suffix}', refs/f'{theme}--{scene}.{suffix}')
    for row in csv.DictReader((archive/'artifact-paths.tsv').open(), delimiter='\t'):
        scene, theme = row['Scene'], row['Theme']
        if scene in scenes[2:]:
            for src, suffix in (('Pinned egui PNG','png'),('Pinned egui anchors','anchors.json')):
                shutil.copy2(archive/row[src], refs/f'{theme}--{scene}.{suffix}')

def read(variant, theme, scene):
    name = work/variant/f'{theme}--{scene}'
    with Image.open(Path(str(name)+'.png')) as image:
        pixels = np.asarray(image.convert('RGB'), dtype=np.int16)
    data = json.loads(Path(str(name)+'.anchors.json').read_text())
    return pixels, data

def crop(pixels, rect):
    x, y, w, h = rect
    return pixels[math.floor(y):math.ceil(y+h), math.floor(x):math.ceil(x+w)]

def stats(a, b):
    delta = np.abs(a-b)
    return {
        'changedRgbPixels': int(np.any(delta, axis=2).sum()),
        'rgbAbsoluteError': int(delta.sum()),
        'meanAbsoluteChannelError': float(delta.mean()),
    }

def text_deltas(c, r, prefixes):
    d = {
        key: c['anchors'][key]['text'][1]-a['text'][1]
        for key, a in r['anchors'].items()
        if key.startswith(prefixes) and a.get('text') and c['anchors'].get(key, {}).get('text')
    }
    vals = np.array(list(d.values()))
    return {
        'count': len(d),
        'meanAbsolute': float(np.abs(vals).mean()) if d else None,
        'minMedianMax': [float(v) for v in np.quantile(vals, [0, .5, 1])] if d else None,
        'maxAbsolute': float(np.abs(vals).max()) if d else None,
        'byAnchor': d,
    }


def geometry_scores(candidate, reference, prefixes=None):
    counts = {}
    for family in ('visual', 'hit', 'text', 'regions'):
        if family == 'regions':
            c, r = candidate['regions'], reference['regions']
        else:
            c = {key: a[family] for key, a in candidate['anchors'].items()
                 if family in a and (prefixes is None or key.startswith(prefixes))}
            r = {key: a[family] for key, a in reference['anchors'].items()
                 if family in a and (prefixes is None or key.startswith(prefixes))}
        deltas = {key: max(abs(a-b) for a,b in zip(c[key],r[key])) for key in c.keys() & r.keys()}
        residuals = {key: delta for key, delta in sorted(deltas.items())
                     if (delta > 2 if family == 'text' else delta >= 1)}
        counts[family] = {
            'shared': len(deltas),
            'residuals': residuals,
            'maxCoordinateDelta': max(deltas.values(), default=0),
            'candidateOnly': sorted(c.keys()-r.keys()),
            'referenceOnly': sorted(r.keys()-c.keys()),
        }
    return counts

all_runs = {}
for variant in labels:
    if not (work/variant/'receipt.json').exists():
        continue
    result = {'scenes': {}, 'ring': {}}
    for theme in themes:
        for scene in scenes:
            bp, ba = read('base', theme, scene)
            rp, ra = read('pinned', theme, scene)
            vp, va = read(variant, theme, scene)
            assert rp.shape == bp.shape == vp.shape
            assert ra['viewport'] == ba['viewport'] == va['viewport']
            if scene.startswith('64@'):
                rect = ra['anchors']['commander']['visual']
                prefixes = ('commander', 'menu.')
            elif scene == '17@target':
                rect = ra['regions']['settings']
                prefixes = ('settings.', 'menu.')
            else:
                rect = ba['regions']['transcript.viewport']
                prefixes = ('transcript.',)
            anchor_changes = {
                key: [ba['anchors'].get(key), va['anchors'].get(key)]
                for key in sorted(ba['anchors'].keys() | va['anchors'].keys())
                if ba['anchors'].get(key) != va['anchors'].get(key)
            }
            shortcut_crops = {}
            if scene.startswith('64@'):
                for key, anchor in ra['anchors'].items():
                    if not key.endswith('.shortcut') or 'text' not in anchor:
                        continue
                    x, y, w, h = anchor['text']
                    bounds = [x-2, y-2, w+4, h+4]
                    shortcut_crops[key] = stats(crop(vp,bounds),crop(rp,bounds))
            result['scenes'][f'{theme}:{scene}'] = {
                'crop': rect,
                'shortcutCropsVsPinned': shortcut_crops,
                'candidateVsPinned': stats(crop(vp, rect),crop(rp, rect)),
                'candidateVsBase': stats(crop(vp, rect),crop(bp, rect)),
                'wholeFrameCandidateVsPinned': stats(vp,rp),
                'wholeFrameCandidateVsBase': stats(vp,bp),
                'changedWpfAnchors': anchor_changes,
                'wpfRegionsIdentical': va['regions'] == ba['regions'],
                'wpfTextYMinusPinned': text_deltas(va,ra,prefixes),
                'ownerScoredVsWpfBase': geometry_scores(va,ba),
                'ownerScoredScopedVsPinned': geometry_scores(va,ra,prefixes),

            }
        pv, pa = read('pinned', theme, '64@keyboard')
        rect = pa['anchors']['menu.item.fork']['visual']
        ref_k, ref_h, var_k, var_h = (crop(p,rect) for p in (
            pv, read('pinned', theme, '64@hover')[0],
            read(variant, theme, '64@keyboard')[0], read(variant, theme, '64@hover')[0],
        ))
        mr, mv = np.any(ref_k != ref_h, axis=2), np.any(var_k != var_h, axis=2)
        both = mr & mv
        ring = {
            'crop': rect,
            'referenceMask': int(mr.sum()),
            'candidateMask': int(mv.sum()),
            'maskSymmetricDifference': int((mr ^ mv).sum()),
            'overlapPixels': int(both.sum()),
            'overlapPixelsWithRgbDifference': int((both & np.any(ref_k!=var_k,axis=2)).sum()),
            'overlapMaxChannelDifference': int(np.abs(ref_k[both]-var_k[both]).max()) if both.any() else None,
        }
        result['ring'][theme] = ring
    all_runs[variant] = result
contrasts = {}
for left,right in (('ideal-clear','ideal-gray'), ('display-clear','display-gray'),
                   ('ideal-clear','display-clear'), ('ideal-gray','display-gray')):
    if left not in all_runs or right not in all_runs:
        continue
    contrasts[f'{left} vs {right}'] = {
        f'{theme}:{scene}': stats(read(left,theme,scene)[0], read(right,theme,scene)[0])
        for theme in themes for scene in scenes
    }
(work/'factorial-contrasts.json').write_text(json.dumps(contrasts,indent=2)+'\n')
(work/'comparison.json').write_text(json.dumps(all_runs,indent=2)+'\n')
for variant, run in all_runs.items():
    print(variant, 'ring', [v['maskSymmetricDifference'] for v in run['ring'].values()])
    for name,v in run['scenes'].items():
        print(name, 'anchors',len(v['changedWpfAnchors']), 'regions',v['wpfRegionsIdentical'],
              'crop MAE',round(v['candidateVsPinned']['meanAbsoluteChannelError'],6),
              'RGB vs base',v['wholeFrameCandidateVsBase']['changedRgbPixels'],
              'text y',v['wpfTextYMinusPinned']['minMedianMax'])
