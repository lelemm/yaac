import csv
import json
import shutil
from pathlib import Path

base=Path(__file__).resolve().parent
worktree=base.parents[1]
archives=base/'archive'
solo=worktree.parent/'wpf-settings/target/settings-evidence'
round3=worktree.parent/'wpf-round3-base/target/round3/wpf'
groups=('wsl','ssh','browser','terminal')
receipts=archives/'receipts'
for category in ('integrated','round3','solo'):
    (receipts/category).mkdir(parents=True,exist_ok=True)
for f in sorted((base/'wpf').glob('batch-*/receipt.json')):
    d=json.loads(f.read_text())
    assert len(d['fixtures'])==6 and all(r['passed'] and r['png'] and r['anchors'] for r in d['fixtures']), f
    shutil.copy(f,receipts/'integrated'/f'{f.parent.name}.json')
with (archives/'comparison.tsv').open() as data:
    rows=list(csv.DictReader(data,delimiter='\t'))
for batch in sorted({r['round3_batch'] for r in rows} - {''}):
    shutil.copy(round3/batch/'receipt.json',receipts/'round3'/f'{batch}.json')
for folder in sorted({r['solo_capture'] for r in rows} - {''}):
    f=solo/folder/'receipt.json'
    if f.is_file():
        shutil.copy(f,receipts/'solo'/f'{folder}.json')
plans={'wsl':'wsl-chooser-order','ssh':'ssh-key-file-navigation','browser':'browser-loaded-tab-order',
       'terminal':'terminal-search-query'}
with (archives/'native-results.tsv').open('w') as out:
    writer=csv.writer(out,delimiter='\t',lineterminator='\n')
    writer.writerow(['name','theme','job','passed','foreground','focus'])
    for group in groups:
        f=base/'native'/group
        dest=archives/'native'/group
        dest.mkdir(parents=True,exist_ok=True)
        shutil.copy(solo/'probes'/(plans[group]+'.json'),dest/'plan.json')
        receipt=f/'receipt.json'
        if not receipt.is_file():
            log=base/'native'/f'{group}.log'
            if log.is_file(): shutil.copy(log,dest/'log.txt')
            writer.writerow([group,'','','missing receipt','',''])
            continue
        shutil.copy(receipt,dest/'receipt.json')
        job=json.loads(receipt.read_text())['job']
        for probe in sorted(f.glob('*.probe.json')):
            d=json.loads(probe.read_text()); stem=probe.name
            shutil.copy(probe,dest/stem)
            exact=d.get('pid',0)>0 and bool(d.get('hwnd')) and all(e.get('foregroundHwnd')==d['hwnd'] for e in d['events'])
            writer.writerow([group,stem.split('--')[0],job,bool(d['passed'] and exact),d.get('hwnd',''),
                             ' → '.join(e.get('focusedId','') or 'window' for e in d['events'])])
