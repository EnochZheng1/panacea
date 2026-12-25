#!/usr/bin/env python3
"""Cuts the figures up into puppets: art/rigs/NAME.json says which shapes of art/src/NAME.svg make which piece
(see art/rigs/README.md); this renders the pieces, packs them on one sheet, and writes assets/art/rigs/NAME.png and
NAME.json for scripts/Year/Puppet.cs. Whoever hasn't changed (nor his drawing, nor the tools) since he was last cut is left alone.
Usage: python3 tools/build_rigs.py [NAME ...]        (all of them, without a name; three at a time, or RIG_JOBS)
       python3 tools/build_rigs.py --again ...       (even if nothing has changed)
       python3 tools/build_rigs.py --look NAME ...   (and two sheets in /tmp or $RIG_LOOK, to be looked at: poses, and faces)"""
import glob
import hashlib
import inspect
import json
import math
import os
import subprocess
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
OUT = os.path.join(ROOT, 'assets', 'art', 'rigs')
PAPER = (239, 236, 228)
PAD = 16        # pixels kept clear round a piece on the sheet, for the shader (the boil of the line, and the rim of paper)
MARGIN = 6      # sheet units round the figure, as in the cuts, so that a puppet stands exactly where its picture stood


def small(im):
    """Three inks and what's between them, on a palette, so that a sheet is a fifth of the size and no tone is moved."""
    ink, paper, green, white = (20, 18, 18), PAPER, (35, 168, 98), (255, 253, 246)
    ramp = lambda a, b, n: [tuple(round(a[c] + (b[c] - a[c]) * i / (n - 1)) for c in range(3)) for i in range(n)]
    tones = list(dict.fromkeys(ramp(ink, paper, 13) + ramp(ink, green, 7) + ramp(green, paper, 7) + [white]))
    pal = [(0, 0, 0, 0)] + [t + (a,) for a in (255, 191, 128, 64) for t in tones]
    px = np.asarray(im.convert('RGBA')).astype(np.uint32)
    p = np.array(pal, dtype=np.int32)
    seen, back = np.unique((px[..., 0] << 24 | px[..., 1] << 16 | px[..., 2] << 8 | px[..., 3]).reshape(-1), return_inverse=True)
    seen = np.stack([seen >> 24, seen >> 16 & 255, seen >> 8 & 255, seen & 255], 1).astype(np.int32)
    best = np.concatenate([(((q[:, None, :3] - p[None, 1:, :3]) ** 2).sum(-1) + 3 * (q[:, None, 3] - p[None, 1:, 3]) ** 2).argmin(1) + 1 for q in np.array_split(seen, len(seen) // 4096 + 1)])
    best[seen[:, 3] < 24] = 0
    out = Image.fromarray(best[back.reshape(-1)].reshape(px.shape[:2]).astype(np.uint8), 'P')
    out.putpalette([c for q in pal for c in q[:3]])
    out.info['transparency'] = bytes(q[3] for q in pal)
    return out


def pack(boxes, width):
    """Shelves, tallest first: [(w, h)] -> [(x, y)], height."""
    order = sorted(range(len(boxes)), key=lambda i: -boxes[i][1])
    at, x, y, row = {}, 0, 0, 0
    for i in order:
        w, h = boxes[i]
        if x + w > width:
            x, y, row = 0, y + row + 2, 0
        at[i] = (x, y)
        x += w + 2
        row = max(row, h)
    return [at[i] for i in range(len(boxes))], y + row


def sort_of(name):
    """What a sheet was made from, in twelve letters: the rig, the drawing, and what cuts them."""
    h = hashlib.sha1()
    for f in (os.path.join(ROOT, 'art', 'rigs', name + '.json'), os.path.join(ROOT, 'art', 'src', name + '.svg'), os.path.join(ROOT, 'tools', 'render_rigs.mjs')):
        h.update(open(f, 'rb').read())
    for f in (small, pack, build):
        h.update(inspect.getsource(f).encode())
    h.update(repr((PAPER, PAD, MARGIN)).encode())
    return h.hexdigest()[:12]


def known(name):
    """Whether it has been cut already, just as it is."""
    try:
        return os.path.exists(os.path.join(OUT, name + '.png')) and json.load(open(os.path.join(OUT, name + '.json'))).get('made') == sort_of(name)
    except (OSError, ValueError):
        return False


def build(name, tmp):
    src = json.load(open(os.path.join(ROOT, 'art', 'rigs', name + '.json')))
    info = json.load(open(os.path.join(tmp, name, 'rig.json')))
    s = info['scale']
    pieces, ims, union = [], [], None
    defs = {p['id']: p for p in src['pieces']}
    order = [p['id'] for p in src['pieces']]
    made = [i for i in info['ids'] if i not in defs]
    # the lids go over the eyes, and an open mouth where the shut one was (or under a moustache)
    for m in ('lids', 'half', 'half_2'):
        if m in made:
            after = max(order.index(i) for i in ('eyes', 'pupils', 'head', 'lids', 'half') if i in order)
            order.insert(after + 1, m)
            defs[m] = {'id': m, 'parent': 'head'}
    for m in ('open2', 'open1'):
        if m in made:
            under = src['mouth'].get('under')
            order.insert(order.index(under) if under else order.index('mouth') + 1 if 'mouth' in order else order.index('head') + 1, m)
            defs[m] = {'id': m, 'parent': 'head'}
    unseen = ('lids', 'half', 'half_2', 'open1', 'open2', 'mouth_sad')
    for pid in order:
        if pid not in info['where']:
            print(f'{name}: nothing in {pid}')
            continue
        im = Image.open(os.path.join(tmp, name, pid + '.png')).convert('RGBA')
        ax, ay = (round(v * s) for v in info['where'][pid])
        if pid != 'shadow':
            # a woodcut is printed on paper: where the ink is bare it's the paper that shows, and not whatever is behind
            solid = Image.new('RGBA', im.size, PAPER + (0,))
            solid.putalpha(Image.open(os.path.join(tmp, name, pid + '.solid.png')).convert('RGBA').getchannel('A'))
            im = Image.alpha_composite(solid, im)
        c = im.getbbox()
        if c is None:
            print(f'{name}: nothing in {pid}')
            continue
        b = (c[0] + ax, c[1] + ay, c[2] + ax, c[3] + ay)
        if pid not in unseen:
            union = b if union is None else (min(union[0], b[0]), min(union[1], b[1]), max(union[2], b[2]), max(union[3], b[3]))
        d = defs[pid]
        piece = {'id': pid, 'at': [(b[0] - PAD) / s, (b[1] - PAD) / s]}
        for k in ('parent', 'hand', 'pivot', 'when', 'by'):
            if d.get(k):
                piece[k] = d[k]
        pieces.append(piece)
        room = Image.new('RGBA', (b[2] - b[0] + 2 * PAD, b[3] - b[1] + 2 * PAD), (0, 0, 0, 0))
        room.paste(im.crop(c), (PAD, PAD))
        ims.append(room)
    area = sum(i.width * i.height for i in ims)
    width = max(max(i.width for i in ims), int(math.sqrt(area) * 1.08))
    at, height = pack([i.size for i in ims], width)
    sheet = Image.new('RGBA', (width, height), (0, 0, 0, 0))
    for p, im, (x, y) in zip(pieces, ims, at):
        sheet.paste(im, (x, y))
        p['uv'] = [x, y, im.width, im.height]
    os.makedirs(OUT, exist_ok=True)
    small(sheet).save(os.path.join(OUT, name + '.png'), optimize=True)
    # (the box is of everything they ever have on them, the bottle too, so that they don't grow when it's taken away)
    box = [union[0] / s - MARGIN, union[1] / s - MARGIN, union[2] / s + MARGIN, union[3] / s + MARGIN]
    out = {'made': sort_of(name), 'scale': s, 'box': box, 'feet': src.get('feet', [300, 866]), 'pieces': pieces}
    for k in ('mouth', 'hands', 'walk'):
        if k in src:
            out[k] = src[k] if k != 'mouth' else {'at': src['mouth']['at'], 'w': src['mouth']['w']}
    json.dump(out, open(os.path.join(OUT, name + '.json'), 'w'), separators=(',', ':'))
    return out, sheet


def draw(rig, sheet, pose, how=None, size=(400, 600), view=None, ground=(214, 200, 168)):
    """One pose, as Puppet.cs would draw it. pose: piece -> (dx, dy, degrees). how: 'lids' 0..1, 'mouth' (mouth, open1, open2, mouth_sad),
    'held' whether there's a bottle, 'ill' whether it's a cough. view: the part of the drawing to show. The ground is tinted, so that a hole can be seen."""
    s, how = rig['scale'], how or {}
    by = {p['id']: p for p in rig['pieces']}

    def matrix(pid):
        p = by[pid]
        dx, dy, a = (v * p.get('by', 1) for v in pose.get(pid, (0, 0, 0)))
        px, py = p.get('pivot', by.get(p.get('parent'), {}).get('pivot', rig['feet']))
        c, n = math.cos(math.radians(a)), math.sin(math.radians(a))
        m = (c, -n, px - c * px + n * py + dx, n, c, py - n * px - c * py + dy)
        if p.get('parent') in by:
            q = matrix(p['parent'])
            m = (q[0] * m[0] + q[1] * m[3], q[0] * m[1] + q[1] * m[4], q[0] * m[2] + q[1] * m[5] + q[2],
                 q[3] * m[0] + q[4] * m[3], q[3] * m[1] + q[4] * m[4], q[3] * m[2] + q[4] * m[5] + q[5])
        return m
    x0, y0, x1, y1 = view or (lambda x, y, w, h: (x - h * 0.35, y - 30, x + h * 0.35, y + h + 10))((rig['box'][0] + rig['box'][2]) / 2, rig['box'][1], 0, rig['box'][3] - rig['box'][1])
    k = min(size[0] / (x1 - x0), size[1] / (y1 - y0))
    out = Image.new('RGBA', size, ground + (255,))
    lids = how.get('lids', 0)
    now = {'held': 'held' if how.get('held') else 'empty', 'ill': 'ill' if how.get('ill') else 'well', 'sad': 'sad' if how.get('mouth') == 'mouth_sad' else 'glad'}
    kind = {'held': 'held', 'empty': 'held', 'ill': 'ill', 'well': 'ill', 'sad': 'sad', 'glad': 'sad'}
    mouth = how.get('mouth', 'mouth')
    if mouth not in by:
        mouth = 'mouth'
    for p in rig['pieces']:
        i, when = p['id'], p.get('when', 'held' if p['id'] == 'bottle' else None)
        lid = 'lids' if lids > 0.92 or 'half' not in by else 'half'
        if i in ('lids', 'half', 'half_2') and (lids <= 0.08 or i[:4] != lid) or i in ('mouth', 'open1', 'open2', 'mouth_sad') and i != mouth or when and when != now[kind[when]]:
            continue
        x, y, w, h = p['uv']
        ay = p['at'][1]
        if i in ('lids', 'half', 'half_2') and lids < 1:
            # heavy lids: what hasn't come down yet is up under the brow, and isn't drawn
            up = PAD + round((1 - lids) * (h - 2 * PAD) * 0.92)
            y, h, ay = y + up, h - up, ay + PAD / s
        im = sheet.crop((x, y, x + w, y + h))
        a, b, c, d, e, f = matrix(i)
        # sheet pixel -> figure units -> picture; PIL wants it the other way about
        A, B, C = k * a / s, k * b / s, k * (a * p['at'][0] + b * ay + c - x0)
        D, E, F = k * d / s, k * e / s, k * (d * p['at'][0] + e * ay + f - y0)
        det = A * E - B * D
        inv = (E / det, -B / det, (B * F - C * E) / det, -D / det, A / det, (C * D - A * F) / det)
        out.alpha_composite(im.transform(size, Image.Transform.AFFINE, inv, Image.Resampling.BILINEAR))
    return out


def grid(ims, across):
    w, h = ims[0].size
    out = Image.new('RGB', (w * min(across, len(ims)), h * ((len(ims) + across - 1) // across)), (255, 255, 255))
    for i, im in enumerate(ims):
        out.paste(im.convert('RGB'), (w * (i % across), h * (i // across)))
    return out


def look(name, rig, sheet):
    """The poses are the ends of the moves in Puppet.cs."""
    ids = {p['id'] for p in rig['pieces']}

    def arms(up, bend, **more):
        return {'arm_l': (0, 0, up), 'arm_r': (0, 0, -up), 'fore_l': (0, 0, bend), 'fore_r': (0, 0, -bend), **more}
    poses = [('at rest', {}, {}),
             ('with a bottle', {}, {'held': 1}),
             ('heavy lids, or a cough', {'head': (0, 0, 3)}, {'lids': 0.5, 'ill': 1}),
             ('talks, right', {'arm_r': (0, 0, -9), 'fore_r': (0, 0, -58), 'head': (0, 0, 2)}, {'mouth': 'open1'}),
             ('talks, left', {'arm_l': (0, 0, 9), 'fore_l': (0, 0, 58), 'head': (0, 0, -2)}, {'mouth': 'open2'}),
             ('takes it', {'arm_r': (0, 0, -8), 'fore_r': (0, 0, -26)}, {'held': 1}),
             ('glad', arms(26, 46, brows=(0, -4, 0), head=(0, -2, 3)), {'mouth': 'open1'}),
             ('thanks', {'head': (0, 6, 4), 'brows': (0, -2, 0), 'hat': (0, -17, -8), 'arm_r': (0, 0, -20), 'fore_r': (0, 0, -128)}, {}),
             ('sad', arms(-5, 0, head=(0, 9, 8), torso=(0, 4, 1.5), brows=(0, -2, 0), pupils=(0, 1.8, 0)), {'mouth': 'mouth_sad'}),
             ('angry', {'head': (0, 3, 0), 'brows': (0, 5, 0), 'arm_r': (0, 0, -14), 'fore_r': (0, 0, -96)}, {'mouth': 'mouth_sad'}),
             ('shock', arms(22, 30, brows=(0, -8, 0), hat=(0, -20, 6)), {'mouth': 'open2'}),
             ('bows', {'torso': (0, 5, 7), 'head': (0, 9, 10)}, {'lids': 1})]
    to = os.environ.get('RIG_LOOK', '/tmp')

    def said(im, words):
        ImageDraw.Draw(im).text((6, 4), words, fill=(190, 0, 0))
        return im
    grid([said(draw(rig, sheet, p, h), w) for w, p, h in poses], 6).save(os.path.join(to, f'rig_{name}.png'))
    # and the face, large
    face = [p for p in rig['pieces'] if p['id'] in ('eyes', 'mouth', 'pupils', 'brows', 'face', 'lids')] or [p for p in rig['pieces'] if p['id'] == 'head']
    x0, y0 = min(p['at'][0] for p in face) - 14, min(p['at'][1] for p in face) - 22
    x1, y1 = max(p['at'][0] + p['uv'][2] / 2 for p in face) + 14, max(p['at'][1] + p['uv'][3] / 2 for p in face) + 22
    faces = [('', {}, {}), ('looks right', {'pupils': (3.2, 0, 0)}, {}), ('looks down and left', {'pupils': (-3.2, 1.8, 0)}, {}), ('lids .25', {}, {'lids': 0.25}), ('lids .5', {}, {'lids': 0.5}),
             ('lids .7', {}, {'lids': 0.7}), ('lids 1', {}, {'lids': 1}), ('open1', {}, {'mouth': 'open1'}), ('open2', {}, {'mouth': 'open2'}), ('mouth_sad' if 'mouth_sad' in ids else '-', {}, {'mouth': 'mouth_sad'})]
    size = (400, round(400 * (y1 - y0) / (x1 - x0)))
    grid([said(draw(rig, sheet, p, h, size, (x0, y0, x1, y1)), w) for w, p, h in faces], 5).save(os.path.join(to, f'rig_{name}_face.png'))
    print('look at', os.path.join(to, f'rig_{name}.png'), 'and', f'rig_{name}_face.png')


def some(names, show):
    """A few of them, one after another: one browser to a handful."""
    os.nice(5)
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(['node', os.path.join(ROOT, 'tools', 'render_rigs.mjs'), tmp, *names], check=True)
        for n in names:
            rig, sheet = build(n, tmp)
            print(f"{n}: {len(rig['pieces'])} pieces, {sheet.width}x{sheet.height}, {os.path.getsize(os.path.join(OUT, n + '.png')) // 1024} KB", flush=True)
            if show:
                look(n, rig, sheet)


def main():
    args = sys.argv[1:]
    show, again = '--look' in args, '--again' in args
    names = [a for a in args if not a.startswith('--')] or sorted(os.path.basename(f)[:-5] for f in glob.glob(os.path.join(ROOT, 'art', 'rigs', '*.json')))
    todo = [n for n in names if again or not known(n)]
    if show:
        for n in names:
            if n not in todo:
                look(n, json.load(open(os.path.join(OUT, n + '.json'))), Image.open(os.path.join(OUT, n + '.png')).convert('RGBA'))
    if len(todo) < len(names):
        print(f'{len(names) - len(todo)} of {len(names)} are as they were')
    jobs = int(os.environ.get('RIG_JOBS', 0)) or max(1, min(3, (os.cpu_count() or 2) - 1))
    each = max(1, min(6, math.ceil(len(todo) / jobs)))
    with ProcessPoolExecutor(jobs) as pool:
        list(pool.map(some, [todo[i:i + each] for i in range(0, len(todo), each)], [show] * len(todo)))


if __name__ == '__main__':
    main()
