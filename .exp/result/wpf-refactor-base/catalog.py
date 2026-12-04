import json, re, sys
from pathlib import Path
source=Path(sys.argv[1]).read_text()
scenes=set()
for declaration in ('SCREENS', 'OPT_IN_SCREENS'):
    rows = re.search(rf'\bconst {declaration}:[^\n]+ = &\[(.*?)^\];', source, re.S|re.M)
    if rows is None:
        raise SystemExit(declaration)
    scenes.update(re.findall(r'^\s*\("([A-Za-z0-9@._-]+)",', rows[1], re.M))
required = {'64@keyboard','d-inbox-inputs','settings-hubs@rename','commander-open-proof','commander-type-enter-proof'}
assert required <= scenes, required - scenes
Path(sys.argv[2]).write_text(json.dumps(sorted(scenes),indent=2)+'\n')
