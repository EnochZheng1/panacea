#!/usr/bin/env python3
"""The copy desk's pictures and the press room's: desk.py draws them (SVG, in the woodcut style of art/stage/lib.py), a browser carves them,
and they're packed down to the inks of the page and written to assets/art/desk/NAME.png, with mipmaps asked for.
Usage: python3 art/desk/build.py [NAME ...]      Then: godot --headless --import"""
import os, subprocess, sys, tempfile, glob, re
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'assets', 'art', 'desk')
IMPORT = re.search(r"IMPORT = '''(.*?)'''", open(os.path.join(HERE, '..', '..', 'tools', 'build_stage.py')).read(), re.S).group(1)


def small(im):
    px = np.asarray(im.convert('RGBA')).copy()
    px[px[..., 3] < 6] = 0
    px[..., 3][px[..., 3] > 249] = 255
    return Image.fromarray(px, 'RGBA').quantize(255, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)


subprocess.run([sys.executable, '-B', os.path.join(HERE, 'desk.py')], check=True, cwd=HERE)
names = sys.argv[1:] or sorted(os.path.basename(f)[:-4] for f in glob.glob(os.path.join(HERE, 'src', '*.svg')))
os.makedirs(OUT, exist_ok=True)
with tempfile.TemporaryDirectory() as tmp:
    subprocess.run(['node', os.path.join(HERE, 'render.mjs'), tmp, *names], check=True)
    for n in names:
        to = os.path.join(OUT, n + '.png')
        small(Image.open(os.path.join(tmp, n + '.png'))).save(to, optimize=True)
        if not os.path.exists(to + '.import'):
            open(to + '.import', 'w').write(IMPORT % ('desk/' + n))
        print(n, os.path.getsize(to) // 1024, 'KB')
