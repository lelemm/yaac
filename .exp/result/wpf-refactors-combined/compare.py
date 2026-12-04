import csv
import json
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops

archive, candidate = map(Path, sys.argv[1:])
scope = {
    'commander': (('commander', 'menu.item.', 'menu.header.commander.'), ('commander',)),
    'timeline': (('timeline', 'menu.surface.timeline.', 'menu.item.timeline.', 'menu.header.timeline.',
                  'thread.title', 'thread.subtitle', 'thread.transcript', 'transcript.compaction.'), ('transcript.viewport', 'chat')),
    'sender': (('thread.title', 'thread.subtitle', 'transcript.agent.b1.from'), ('transcript.viewport',)),
    'dock': (('agents.',), ('agents',)),
    'message-source': (('transcript.source.', 'transcript.row.pl31-u', 'timeline', 'thread.transcript'), ('transcript.viewport',)),
    'transcript-combined': (('transcript.source.', 'transcript.row.pl31-u', 'timeline', 'thread.transcript'), ('transcript.viewport',)),
    'diff': (('pane.', 'shell.divider.pane'), ('pane',)),
    'composer': (('composer',), ('composer',)),
}
pixels = []
report = (archive/'geometry.tsv').open('w')
writer = csv.writer(report, delimiter='\t', lineterminator='\n')
writer.writerow(('scope', 'fixture', 'anchor_or_region', 'part', 'reference', 'combined', 'delta', 'result'))

def write(role, fixture, name, part, a, b):
    comparable = isinstance(a, list) and isinstance(b, list) and len(a) == len(b)
    delta = [y-x for x,y in zip(a,b)] if comparable else None
    if delta is None:
        label = 'missing' if b is None else 'added' if a is None else 'different'
    elif not any(delta):
        label = 'exact'
    else:
        maximum = max(map(abs,delta))
        matches = maximum <= 2.0 if part == 'text' else maximum < 1.0
        label = 'within-tolerance' if matches else 'different'
    writer.writerow((role, fixture, name, part, a, b, [round(x,6) for x in delta] if delta is not None else None, label))

def crop_of(rectangles, size):
    if not rectangles:
        return None
    width, height = size
    return (max(0,math.floor(min(x for x,y,w,h in rectangles))),
            max(0,math.floor(min(y for x,y,w,h in rectangles))),
            min(width,math.ceil(max(x+w for x,y,w,h in rectangles))),
            min(height,math.ceil(max(y+h for x,y,w,h in rectangles))))

def count_rgb(diff):
    r,g,b=diff.split()
    return ImageChops.lighter(ImageChops.lighter(r,g),b).histogram()[0]

for reference in sorted((archive/'reference').glob('*/*.anchors.json')):
    role = reference.parent.name
    fixture = reference.name.removesuffix('.anchors.json')
    old, new = [json.loads(p.read_bytes()) for p in (reference, candidate/reference.name)]
    assert old['viewport'] == new['viewport'], (fixture, old['viewport'], new['viewport'])
    anchor_prefixes, region_prefixes = scope[role]
    rects = []
    for key in sorted(old['anchors'].keys() | new['anchors'].keys()):
        if not key.startswith(anchor_prefixes):
            continue
        a,b = [document['anchors'].get(key,{}) for document in (old,new)]
        for part in sorted(a.keys() | b.keys()):
            write(role,fixture,key,part,a.get(part),b.get(part))
        if a.get('visual'): rects.append(a['visual'])
        if b.get('visual'): rects.append(b['visual'])
    a,b = [d.get('regions',{}) for d in (old,new)]
    for key in sorted(a.keys() | b.keys()):
        if key.startswith(region_prefixes):
            write(role,fixture,key,'region',a.get(key),b.get(key))
    old_img, new_img = reference.parent/(fixture+'.png'), candidate/(fixture+'.png')
    if old_img.exists():
        a,b = [Image.open(p).convert('RGB') for p in (old_img,new_img)]
        diff=ImageChops.difference(a,b)
        crop=crop_of(rects,a.size)
        pixels.append({'scope':role,'fixture':fixture,'frameBounds':diff.getbbox(),
            'rgbChangedInFrame':a.width*a.height-count_rgb(diff), 'scopeCrop':crop,
            'rgbChangedInCrop':(crop[2]-crop[0])*(crop[3]-crop[1])-count_rgb(diff.crop(crop)) if crop else None})
(archive/'paint.json').write_text(json.dumps(pixels,indent=2)+'\n')
