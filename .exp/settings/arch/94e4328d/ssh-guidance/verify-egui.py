from pathlib import Path
import sys
from PIL import Image, ImageChops

reference, candidate = map(Path, sys.argv[1:])
expected = sorted(p.name for p in reference.glob('*.png'))
actual = sorted(p.name for p in candidate.glob('*.png'))
assert len(expected) == 34 and actual == expected, (len(expected), len(actual))
for name in expected:
    with Image.open(reference / name) as original, Image.open(candidate / name) as retake:
        assert original.size == retake.size and original.mode == retake.mode, name
        difference = ImageChops.difference(original.convert('RGB'), retake.convert('RGB'))
        assert difference.getbbox() is None, (name, difference.getbbox())
        assert original.getchannel('A').getextrema() == retake.getchannel('A').getextrema() == (255, 255), name
    anchors = Path(name).with_suffix('.anchors.json')
    assert (candidate / anchors).read_bytes() == (reference / anchors).read_bytes(), anchors
print('34/34 opaque PNGs with identical decoded pixels and identical anchor JSON.')
