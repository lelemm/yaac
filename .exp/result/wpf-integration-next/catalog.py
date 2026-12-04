import json, re, sys
from pathlib import Path
source=Path(sys.argv[1]).read_text()
scenes=set()
for declaration in ('SCREENS', 'OPT_IN_SCREENS'):
    rows = re.search(rf'\bconst {declaration}:[^\n]+ = &\[(.*?)^\];', source, re.S|re.M)
    if rows is None:
        raise SystemExit(declaration)
    scenes.update(re.findall(r'^\s*\("([A-Za-z0-9@._-]+)",', rows[1], re.M))
required = {'100','100@group','d-inbox-inputs','d-inbox-many28@min','64@keyboard','34','22','pane-wide-files','commander-open-proof','d-inbox-edit-proof'}
assert required <= scenes, required - scenes
Path(sys.argv[2]).write_text(json.dumps(sorted(scenes),indent=2)+'\n')
