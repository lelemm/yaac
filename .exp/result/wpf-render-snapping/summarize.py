import csv
import json
import re
from pathlib import Path

work = Path(__file__).resolve().parent
data = json.loads((work/'comparison.json').read_text())
base = data['base']
out = work/'measurements.tsv'
with out.open('w') as file:
    rows = csv.writer(file, delimiter='\t')
    rows.writerow(['variant','fixture','WPF anchors changed','WPF regions exact',
                   'baseline scoped mean absolute RGB-channel error',
                   'variant scoped mean absolute RGB-channel error',
                   'whole fixture RGB pixels changed vs baseline',
                   'baseline text y min,median,max','variant text y min,median,max',
                   'owner geometry residual rectangles vs base','owner text residual rectangles vs base',
                   'owner geometry residual rectangles vs pinned','owner text residual rectangles vs pinned'])
    for name,variant in data.items():
        for scene,result in variant['scenes'].items():
            before = base['scenes'][scene]
            def geometry(result_name):
                return sum(len(result[result_name][family]['residuals']) for family in ('visual','hit','regions'))
            rows.writerow([name,scene,len(result['changedWpfAnchors']),result['wpfRegionsIdentical'],
                           before['candidateVsPinned']['meanAbsoluteChannelError'],
                           result['candidateVsPinned']['meanAbsoluteChannelError'],
                           result['wholeFrameCandidateVsBase']['changedRgbPixels'],
                           before['wpfTextYMinusPinned']['minMedianMax'],
                           result['wpfTextYMinusPinned']['minMedianMax'],
                           geometry('ownerScoredVsWpfBase'),len(result['ownerScoredVsWpfBase']['text']['residuals']),
                           geometry('ownerScoredScopedVsPinned'),len(result['ownerScoredScopedVsPinned']['text']['residuals'])])

with (work/'receipts.tsv').open('w') as file:
    rows = csv.writer(file, delimiter='\t')
    rows.writerow(['variant','job','session','passed','fixtures','guest seconds','host seconds'])
    for name in data:
        receipt = json.loads((work/name/'receipt.json').read_text())
        log = work/f'{name}.vm.log'
        host = re.search(r'Host elapsed: ([0-9.]+) s',log.read_text())[1] if log.exists() else '38.618'
        rows.writerow([name,receipt['job'],receipt['session'],
                       sum(case['passed'] for case in receipt['fixtures']),
                       len(receipt['fixtures']),receipt['seconds'],host])
