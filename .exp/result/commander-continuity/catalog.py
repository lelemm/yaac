import json, re, sys
from pathlib import Path
source=Path(sys.argv[1]).read_text()
scenes=set()
for declaration in ('SCREENS', 'OPT_IN_SCREENS'):
    rows = re.search(rf'\bconst {declaration}:[^\n]+ = &\[(.*?)^\];', source, re.S|re.M)
    if rows is None:
        raise SystemExit(declaration)
    scenes.update(re.findall(r'^\s*\("([A-Za-z0-9@._-]+)",', rows[1], re.M))
required = {'64','64@hover','64@keyboard','64@min','64@scrolled','65','65@empty','66','66@back-hover','66@disabled','commander-open-proof','commander-type-enter-proof','commander-pointer-back-proof'}
assert required <= scenes, required - scenes
Path(sys.argv[2]).write_text(json.dumps(sorted(scenes),indent=2)+'\n')
