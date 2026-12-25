#!/usr/bin/env python3
"""The scenery: art/stage/*.py draw it (SVG, in the woodcut style of tools/build_woodcut.py), a browser carves it, and it's
packed down to the inks the page is printed in and written to assets/art/stage/NAME.png, with mipmaps asked for.
Usage: python3 tools/build_stage.py [NAME ...]      (all of it, without a name; the scripts are always run)
Then:  godot --headless --import"""
import glob
import os
import subprocess
import sys
import tempfile
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..'))
ART = os.path.join(ROOT, 'art', 'stage')
OUT = os.path.join(ROOT, 'assets', 'art', 'stage')
CUTS = os.path.join(ROOT, 'assets', 'art', 'cuts')
IMPORT = '''[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://assets/art/%s.png"

[params]

compress/mode=0
compress/high_quality=false
compress/lossy_quality=0.7
compress/hdr_compression=1
compress/normal_map=0
compress/channel_pack=0
mipmaps/generate=true
mipmaps/limit=-1
roughness/mode=0
roughness/src_normal=""
process/fix_alpha_border=true
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=0
'''


def small(im):
    """The tones it was drawn in, on a palette of 255: a quarter of the size, and nothing to be seen of it."""
    px = np.asarray(im.convert('RGBA')).copy()
    px[px[..., 3] < 6] = 0
    # (what's all but solid is solid)
    px[..., 3][px[..., 3] > 249] = 255
    return Image.fromarray(px, 'RGBA').quantize(255, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)


def main():
    want = sys.argv[1:]
    for script in sorted(glob.glob(os.path.join(ART, '*.py'))):
        if os.path.basename(script) != 'lib.py':
            subprocess.run([sys.executable, '-B', script], check=True, cwd=ART)
    names = want or sorted(os.path.basename(f)[:-4] for f in glob.glob(os.path.join(ART, 'src', '*.svg')))
    os.makedirs(OUT, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(['node', os.path.join(HERE, 'render_stage.mjs'), tmp, *names], check=True)
        for n in names:
            # (what goes in somebody's hand is a cut, like the bottle: it's by that name that they're given it)
            where = CUTS if n.startswith('prop_') else OUT
            to = os.path.join(where, n + '.png')
            small(Image.open(os.path.join(tmp, n + '.png'))).save(to, optimize=True)
            if not os.path.exists(to + '.import'):
                with open(to + '.import', 'w') as f:
                    f.write(IMPORT % (os.path.basename(where) + '/' + n))
            print(n, os.path.getsize(to) // 1024, 'KB')


main()
