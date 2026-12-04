import json, math, sys
from pathlib import Path
from PIL import Image, ImageChops

baseline=Path(sys.argv[1])
candidate=Path(sys.argv[2])
out=Path(sys.argv[3])
egui=Path(sys.argv[4])

def png(path):
    return Image.open(path).convert('RGB')

def anchors(path):
    return json.loads(path.with_suffix('.anchors.json').read_bytes())['anchors']

def difference(a,b):
    assert a.size==b.size,(a.size,b.size)
    return ImageChops.difference(a,b)

def points(diff):
    mask=ImageChops.lighter(ImageChops.lighter(*diff.split()[:2]),diff.split()[2])
    return {(x,y) for y in range(mask.height) for x in range(mask.width) if mask.getpixel((x,y))}

def box(rect, pad=0):
    x,y,w,h=rect
    return math.floor(x)-pad,math.floor(y)-pad,math.ceil(x+w)+pad,math.ceil(y+h)+pad

def inside(point,rect):
    return rect[0]<=point[0]<rect[2] and rect[1]<=point[1]<rect[3]

rows=[]
for old_path in sorted(baseline.glob('batch-*/*.png')):
    if 'commander-reopen-proof' in old_path.name:
        continue
    new_path=candidate/old_path.parent.name/old_path.name
    old,new=png(old_path),png(new_path)
    old_anchors,new_anchors=anchors(old_path),anchors(new_path)
    changed=points(difference(old,new))
    all_keys=sorted(old_anchors.keys() | new_anchors.keys())
    deltas={key: {'old':old_anchors.get(key),'new':new_anchors.get(key)}
        for key in all_keys if old_anchors.get(key)!=new_anchors.get(key)}
    shortcut_boxes=[box(value['visual'],1) for dataset in (old_anchors,new_anchors) for key,value in dataset.items()
        if key.endswith('.shortcut') and 'visual' in value]
    cmd_box=box(new_anchors['commander']['visual'])
    in_shortcuts=sum(any(inside(point, rect) for rect in shortcut_boxes) for point in changed)
    outside=sum(not inside(point,cmd_box) for point in changed)
    rows.append({'frame':new_path.name,'viewport':old.size,'rgbChanged':len(changed),'shortcutChanged':in_shortcuts,
        'outsideCommanderChanged':outside,'diffBounds':difference(old,new).getbbox(),'anchorDeltas':deltas})
assert len(rows)==20
(out/'wpf-diff.json').write_text(json.dumps(rows,indent=2)+'\n')

samples=[]
for theme in ('dark','light'):
    old=baseline/'batch-1'/f'{theme}--64.png'
    new=candidate/'batch-1'/f'{theme}--64.png'
    for name in ('prev-thread','next-thread'):
        key=f'menu.item.{name}.shortcut'
        rect=box(anchors(new)[key]['visual'])
        glyph=(rect[2]-12,rect[1],rect[2],rect[3])
        colors=[]
        for path in (old,new):
            segment=png(path).crop(glyph)
            bg=segment.getpixel((0,0))
            colors.append([[x,y] for y in range(segment.height) for x in range(segment.width)
                if max(abs(a-b) for a,b in zip(segment.getpixel((x,y)),bg))>24])
        samples.append({'theme':theme,'row':name,'rect':glyph,'oldMask':colors[0],'newMask':colors[1]})
(out/'arrow-paint.json').write_text(json.dumps(samples,indent=2)+'\n')

ring=[]
for theme in ('dark','light'):
    masks={}
    for renderer in ('egui','before','after'):
        if renderer=='egui':
            paths=[egui/f'64@{scene}-commander-{theme}.png' for scene in ('hover','keyboard')]
        else:
            root=baseline if renderer=='before' else candidate
            paths=[root/'batch-1'/f'{theme}--64@{scene}.png' for scene in ('hover','keyboard')]
        crops=[png(p).crop(box(anchors(p)['menu.item.fork']['visual'])) for p in paths]
        diff=difference(*crops)
        masks[renderer]=points(diff)
        ink=crops[1].getpixel((crops[1].width//2,0))
        ring.append({'theme':theme,'renderer':renderer,'crop':crops[0].size,'changedMask':len(masks[renderer]),
                     'exactFocusInk':ink,'topTwoRows':sum(y<2 for x,y in masks[renderer])})
    ring.append({'theme':theme,'wpfMaskSymmetricDifference':len(masks['before'] ^ masks['after']),
        'candidateVsEguiMaskSymmetricDifference':len(masks['after'] ^ masks['egui'])})
(out/'ring-paint.json').write_text(json.dumps(ring,indent=2)+'\n')
