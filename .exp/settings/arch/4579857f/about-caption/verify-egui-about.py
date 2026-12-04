from pathlib import Path
import json
import math
import sys

from PIL import Image, ImageChops, ImageDraw


reference, candidate = map(Path, sys.argv[1:])
build_values = {
    'settings.row.component.0.value',
    'settings.row.component.1.value',
    'settings.row.applicationBuild.value',
}
names = sorted(path.name for path in reference.glob('*.png'))
assert len(names) == 16
assert names == sorted(path.name for path in candidate.glob('*.png'))
for name in names:
    original = reference / name
    rerender = candidate / name
    with Image.open(original) as left, Image.open(rerender) as right:
        assert left.size == right.size
        assert left.getchannel('A').getextrema() == right.getchannel('A').getextrema() == (255, 255)
        pixels = ImageChops.difference(left.convert('RGB'), right.convert('RGB'))
    documents = [
        json.loads(path.with_suffix('.anchors.json').read_text())
        for path in (original, rerender)
    ]
    for document in documents:
        for anchor in build_values & document['anchors'].keys():
            x, y, width, height = document['anchors'].pop(anchor)['visual']
            ImageDraw.Draw(pixels).rectangle(
                (math.floor(x) - 1, math.floor(y) - 1,
                 math.ceil(x + width) + 1, math.ceil(y + height) + 1),
                fill=(0, 0, 0),
            )
    assert pixels.getbbox() is None, name
    assert documents[0] == documents[1], name
    print(f'{name}: pixels and anchors agree outside the live build values')
