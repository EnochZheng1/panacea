#!/usr/bin/env python3
"""The scenery of the last years: years.py draws it into src/, a browser carves it (tools/render_stage.mjs, as for the shop's), and it's packed down
to assets/art/years/NAME.png.  Usage: python3 art/years/build.py [NAME ...]    Then: godot --headless --import"""
import glob, os, subprocess, sys, tempfile
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ROOT, 'assets', 'art', 'years')
text = open(os.path.join(ROOT, 'tools', 'build_stage.py')).read()
IMPORT = text.split("IMPORT = '''", 1)[1].split("'''", 1)[0].replace('art/stage/', 'art/years/')
subprocess.run([sys.executable, '-B', os.path.join(HERE, 'years.py')], check=True, cwd=HERE)
names = sys.argv[1:] or sorted(os.path.basename(f)[:-4] for f in glob.glob(os.path.join(HERE, 'src', '*.svg')))
os.makedirs(OUT, exist_ok=True)
with tempfile.TemporaryDirectory() as tmp:
    subprocess.run(['node', os.path.join(ROOT, 'tools', 'render_stage.mjs'), os.path.join(tmp, 'a', 'b'), *('../../years/src/' + n for n in names)], check=True)
    for n in names:
        px = np.asarray(Image.open(os.path.join(tmp, 'years', 'src', n + '.png')).convert('RGBA')).copy()
        px[px[..., 3] < 6] = 0; px[..., 3][px[..., 3] > 249] = 255
        Image.fromarray(px, 'RGBA').quantize(255, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(os.path.join(OUT, n + '.png'), optimize=True)
        imp = os.path.join(OUT, n + '.png.import')
        if not os.path.exists(imp):
            with open(imp, 'w') as f: f.write(IMPORT % n)
        print(n, os.path.getsize(os.path.join(OUT, n + '.png')) // 1024, 'KB')
