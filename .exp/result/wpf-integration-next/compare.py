import csv, json, sys
from pathlib import Path
from PIL import Image, ImageChops

mode=sys.argv[1]
base=Path(sys.argv[2])
candidate=Path(sys.argv[3])
if mode=='egui':
    out=csv.writer(sys.stdout, delimiter='\t', lineterminator='\n')
    out.writerow(('file','dimensions','different_rgb_pixels','difference_bounds','anchors_identical','png_bytes_identical'))
    for rel in sorted(p.name for p in base.glob('*.png')):
        a,b=base/rel,candidate/rel
        left,right=(Image.open(p).convert('RGB') for p in (a,b))
        diff=ImageChops.difference(left,right)
        changed=sum(pixel!=(0,0,0) for pixel in diff.getdata())
        equal=a.with_suffix('.anchors.json').read_bytes()==b.with_suffix('.anchors.json').read_bytes()
        out.writerow((rel,left.size,changed,diff.getbbox(),equal,a.read_bytes()==b.read_bytes()))
    assert {p.name for p in base.glob('*.png')}=={p.name for p in candidate.glob('*.png')}
elif mode=='wpf':
    prefixes={
        '100':('timeline',),
        '100@group':('timeline','menu.surface.timeline.', 'menu.header.timeline.', 'menu.item.timeline.'),
        'd-inbox-inputs':('dialog.inbox',),
        'd-inbox-many28@min':('dialog.inbox',),
        '64@keyboard':('commander','menu.header.commander.', 'menu.item.'),
        '34':('composer.notice',),
        '22':('settings.flow.signIn', 'settings.section.ssh'),
        'pane-wide-files':('pane.',)
    }
    out=csv.writer(sys.stdout, delimiter='\t', lineterminator='\n')
    out.writerow(('fixture','anchor','part','component','integrated','delta'))
    for src in sorted(base.glob('*.anchors.json')):
        theme,scene=src.name.removesuffix('.anchors.json').split('--',1)
        a,b=(json.loads(p.read_bytes()) for p in (src,candidate/src.name))
        assert a['viewport']==b['viewport'],(src,a['viewport'],b['viewport'])
        for key in sorted(a['anchors'].keys() | b['anchors'].keys()):
            if not key.startswith(prefixes[scene]): continue
            left=a['anchors'].get(key,{})
            right=b['anchors'].get(key,{})
            for part in sorted(left.keys()|right.keys()):
                x,y=left.get(part),right.get(part)
                delta=[round(v-u,6) for u,v in zip(x,y)] if isinstance(x,list) and isinstance(y,list) else None
                out.writerow((f'{theme}--{scene}',key,part,x,y,delta))
else:
    raise ValueError(mode)
