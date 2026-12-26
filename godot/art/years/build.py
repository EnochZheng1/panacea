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
    subprocess.run(['node', os.path.join(ROOT, 'tools', 'render_stage.mjs'), os.path.join(tmp, 'a', 'b'), *('../../years/src/' + n for n in names if n != "small")], check=True)
    for n in (m for m in names if m != "small"):
        px = np.asarray(Image.open(os.path.join(tmp, 'years', 'src', n + '.png')).convert('RGBA')).copy()
        px[px[..., 3] < 6] = 0; px[..., 3][px[..., 3] > 249] = 255
        Image.fromarray(px, 'RGBA').quantize(255, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(os.path.join(OUT, n + '.png'), optimize=True)
        imp = os.path.join(OUT, n + '.png.import')
        if not os.path.exists(imp):
            with open(imp, 'w') as f: f.write(IMPORT % n)
        print(n, os.path.getsize(os.path.join(OUT, n + '.png')) // 1024, 'KB')

# The people in the street are an inch high: a figure drawn to be a foot high is all speckle at that size. So they're brought down here, once,
# with the rim of paper that they were cut out with.
from PIL import ImageFilter, ImageChops
SMALL = {n: 172 for n in ('wc_widow_b wc_longshoreman_b wc_mother_b wc_oldman_b wc_seamstress_c wc_boy wc_clerk_b wc_widow_c wc_driver wc_mother_c wc_oldman_c wc_lady_c wc_newcomer '
    'wc_ellsworth wc_seamstress_b wc_carpenter wc_longshoreman_c wc_shopgirl wc_kraus wc_kraus_old wc_girl wc_lucia_grown wc_mother_walk wc_thomas_grown wc_clerk wc_pell_old wc_widow wc_seamstress wc_filomena_grown wc_proprietor wc_proprietor_old wc_magazine wc_postman wc_newcomer').split()}
SMALL.update(wc_sack=84, wc_horsecar=230)
# and the ones on the two pages with everybody on them, who are half as large again
CALL = ('wc_tuttle_chair wc_doctor_holm wc_seamstress_c wc_widow_b wc_reader wc_clerk_c wc_kraus wc_kraus_old wc_widow_c wc_gravestone wc_widow_chair wc_filomena_grown wc_lucia_grown wc_lady_c wc_pell_old wc_clerk_b wc_mailclerk wc_sergeant wc_shopgirl wc_feeney wc_oldman '
    'wc_ellsworth wc_ellsworth_quiet wc_clerk wc_proprietor_old wc_thomas_grown wc_seamstress_b wc_mother wc_mother_walk wc_weiss wc_carpenter wc_oldman_b wc_philadelphia wc_bunce wc_widow wc_seamstress wc_girl wc_lady wc_lady_b wc_mother_awake wc_harkness wc_abbott').split()
for n, high, to in [(n, h, 'small_' + n) for n, h in SMALL.items()] + [(n, 300, 'call_' + n) for n in CALL]:
    if sys.argv[1:] and 'small' not in sys.argv[1:]: break
    im = Image.open(os.path.join(ROOT, 'assets', 'art', 'cuts', n + '.png')).convert('RGBA')
    a = np.asarray(im).astype(float); a[..., :3] *= a[..., 3:] / 255
    pm = Image.merge('RGBA', [Image.fromarray(a[..., k].round().astype('uint8')) for k in range(4)])
    pm = pm.resize((round(im.width * high / im.height), high), Image.BOX if False else Image.LANCZOS)
    pad = 5; big = Image.new('RGBA', (pm.width + 2 * pad, pm.height + 2 * pad)); big.paste(pm, (pad, pad))
    b = np.asarray(big).astype(float); al = b[..., 3:] / 255
    rgb = np.where(al > .01, b[..., :3] / np.maximum(al, .01), 0)
    # a little more ink than the reducing left it with
    rgb = np.clip((rgb - 128) * 1.35 + 118, 0, 255)
    rim = Image.fromarray(b[..., 3].astype('uint8')).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(.7)); r = np.asarray(rim).astype(float)[..., None] / 255
    paper = np.array([239, 236, 228.])
    out = paper * (1 - al) + rgb * al
    px = np.concatenate([out, np.maximum(r, al) * 255], -1).round().clip(0, 255).astype('uint8')
    Image.fromarray(px, 'RGBA').quantize(255, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(os.path.join(OUT, to + '.png'), optimize=True)
    imp = os.path.join(OUT, to + '.png.import')
    if not os.path.exists(imp):
        with open(imp, 'w') as f: f.write(IMPORT % to)
