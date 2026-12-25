#!/usr/bin/env python3
"""Cuts the figures up into puppets: art/rigs/NAME.json says which shapes of art/src/NAME.svg make which piece
(see art/rigs/README.md); this renders the pieces, packs them on one sheet, and writes assets/art/rigs/NAME.png and
NAME.json for scripts/Year/Puppet.cs.
Usage: python3 tools/build_rigs.py [NAME ...]        (all of them, without a name)
       python3 tools/build_rigs.py --look NAME ...   (and a sheet of poses in /tmp or $RIG_LOOK, to be looked at)"""
import glob
import json
import math
import os
import subprocess
import sys
import tempfile
import numpy as np
from PIL import Image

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
    px = np.asarray(im.convert('RGBA')).astype(np.int32)
    p = np.array(pal, dtype=np.int32)
    flat = px.reshape(-1, 4)
    seen, back = np.unique(flat, axis=0, return_inverse=True)
    d = ((seen[:, None, :3] - p[None, 1:, :3]) ** 2).sum(-1) + 3 * (seen[:, None, 3] - p[None, 1:, 3]) ** 2
    best = d.argmin(1) + 1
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


def build(name, tmp):
    src = json.load(open(os.path.join(ROOT, 'art', 'rigs', name + '.json')))
    info = json.load(open(os.path.join(tmp, name, 'rig.json')))
    s = info['scale']
    pieces, ims, union = [], [], None
    defs = {p['id']: p for p in src['pieces']}
    order = [p['id'] for p in src['pieces']]
    made = [i for i in info['ids'] if i not in defs]
    # the lids go over the eyes, and an open mouth where the shut one was (or under a moustache)
    if 'lids' in made:
        after = max(order.index(i) for i in ('eyes', 'pupils', 'head') if i in order)
        order.insert(after + 1, 'lids')
        defs['lids'] = {'id': 'lids', 'parent': 'head'}
    for m in ('open2', 'open1'):
        if m in made:
            under = src['mouth'].get('under')
            order.insert(order.index(under) if under else order.index('mouth') + 1 if 'mouth' in order else order.index('head') + 1, m)
            defs[m] = {'id': m, 'parent': 'head'}
    for pid in order:
        im = Image.open(os.path.join(tmp, name, pid + '.png')).convert('RGBA')
        if pid != 'shadow':
            # a woodcut is printed on paper: where the ink is bare it's the paper that shows, and not whatever is behind
            solid = Image.new('RGBA', im.size, PAPER + (0,))
            solid.putalpha(Image.open(os.path.join(tmp, name, pid + '.solid.png')).convert('RGBA').getchannel('A'))
            im = Image.alpha_composite(solid, im)
        b = im.getbbox()
        if b is None:
            print(f'{name}: nothing in {pid}')
            continue
        union = b if union is None else (min(union[0], b[0]), min(union[1], b[1]), max(union[2], b[2]), max(union[3], b[3])) if pid not in ('lids', 'open1', 'open2') else union
        d = defs[pid]
        piece = {'id': pid, 'at': [b[0] / s, b[1] / s]}
        if d.get('parent'):
            piece['parent'] = d['parent']
        if d.get('hand'):
            piece['hand'] = d['hand']
        if d.get('pivot'):
            piece['pivot'] = d['pivot']
        pieces.append(piece)
        room = Image.new('RGBA', (b[2] - b[0] + 2 * PAD, b[3] - b[1] + 2 * PAD), (0, 0, 0, 0))
        room.paste(im.crop(b), (PAD, PAD))
        piece['at'] = [(b[0] - PAD) / s, (b[1] - PAD) / s]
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
    box = [union[0] / s - MARGIN, union[1] / s - MARGIN, union[2] / s + MARGIN, union[3] / s + MARGIN]
    head = defs.get('head', {})
    out = {'scale': s, 'box': box, 'feet': src.get('feet', [300, 866]), 'pieces': pieces}
    for k in ('mouth', 'hands', 'walk'):
        if k in src:
            out[k] = src[k] if k != 'mouth' else {'at': src['mouth']['at'], 'w': src['mouth']['w']}
    json.dump(out, open(os.path.join(OUT, name + '.json'), 'w'), separators=(',', ':'))
    return out, sheet


def draw(rig, sheet, pose, show, size=(440, 720)):
    """One pose, as Puppet.cs would draw it. pose: piece -> (dx, dy, degrees); show: which of lids/open1/open2, and hide."""
    s = rig['scale']
    by = {p['id']: p for p in rig['pieces']}

    def matrix(pid):
        p = by[pid]
        dx, dy, a = pose.get(pid, (0, 0, 0))
        px, py = p.get('pivot', by.get(p.get('parent'), {}).get('pivot', rig['feet']))
        c, n = math.cos(math.radians(a)), math.sin(math.radians(a))
        m = (c, -n, px - c * px + n * py + dx, n, c, py - n * px - c * py + dy)
        if p.get('parent') in by:
            q = matrix(p['parent'])
            m = (q[0] * m[0] + q[1] * m[3], q[0] * m[1] + q[1] * m[4], q[0] * m[2] + q[1] * m[5] + q[2],
                 q[3] * m[0] + q[4] * m[3], q[3] * m[1] + q[4] * m[4], q[3] * m[2] + q[4] * m[5] + q[5])
        return m
    x0, y0, x1, y1 = rig['box']
    k = min(size[0] / (x1 - x0 + 60), size[1] / (y1 - y0 + 40))
    out = Image.new('RGBA', size, (239, 236, 228, 255))
    for p in rig['pieces']:
        if p['id'] in ('lids', 'open1', 'open2') and p['id'] not in show or p['id'] in show.get('hide', ()):
            continue
        x, y, w, h = p['uv']
        im = sheet.crop((x, y, x + w, y + h))
        a, b, c, d, e, f = matrix(p['id'])
        # sheet pixel -> figure units -> picture; PIL wants it the other way about
        ox, oy = -x0 + 30, -y0 + 20
        A, B, C = k * a / s, k * b / s, k * (a * p['at'][0] + b * p['at'][1] + c + ox)
        D, E, F = k * d / s, k * e / s, k * (d * p['at'][0] + e * p['at'][1] + f + oy)
        det = A * E - B * D
        inv = (E / det, -B / det, (B * F - C * E) / det, -D / det, A / det, (C * D - A * F) / det)
        out.alpha_composite(im.transform(size, Image.Transform.AFFINE, inv, Image.Resampling.BICUBIC))
    return out


def look(name, rig, sheet):
    ids = {p['id'] for p in rig['pieces']}
    mouth = [i for i in ('mouth',) if i in ids]
    arms = [i for i in ids if i.startswith('arm')]
    up = {a.replace('arm', 'fore'): (0, 0, 118 if a.endswith('l') else -118) for a in arms if a.replace('arm', 'fore') in ids}
    poses = [({}, {}),
             ({'head': (0, 0, 3)}, {'lids': 1}),
             ({'head': (0, 2, -4), 'brows': (0, -3, 0), 'stache': (0, 2, 0)}, {'open2': 1, 'hide': mouth}),
             ({**{a: (0, 0, 14 if a.endswith('l') else -14) for a in arms}, 'head': (0, 0, 5), 'torso': (0, 0, 2), 'pupils': (2, 0, 0)}, {'open1': 1, 'hide': mouth}),
             ({**{a: (0, 0, 12 if a.endswith('l') else -8) for a in arms}, **up}, {'open1': 1, 'hide': mouth}),
             ({**{a: (0, 0, -10 if a.endswith('l') else 10) for a in arms}, 'head': (0, 6, -6), 'brows': (0, 2, 0), 'hat': (4, -8, 9)}, {'lids': 1})]
    ims = [draw(rig, sheet, p, s) for p, s in poses]
    strip = Image.new('RGB', (sum(i.width for i in ims), ims[0].height), (239, 236, 228))
    x = 0
    for i in ims:
        strip.paste(i.convert('RGB'), (x, 0))
        x += i.width
    to = os.environ.get('RIG_LOOK', '/tmp')
    strip.save(os.path.join(to, f'rig_{name}.png'))
    print('look at', os.path.join(to, f'rig_{name}.png'))


def main():
    args = sys.argv[1:]
    show = '--look' in args
    names = [a for a in args if a != '--look'] or sorted(os.path.basename(f)[:-5] for f in glob.glob(os.path.join(ROOT, 'art', 'rigs', '*.json')))
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(['node', os.path.join(ROOT, 'tools', 'render_rigs.mjs'), tmp, *names], check=True)
        for n in names:
            rig, sheet = build(n, tmp)
            print(f"{n}: {len(rig['pieces'])} pieces, {sheet.width}x{sheet.height}, {os.path.getsize(os.path.join(OUT, n + '.png')) // 1024} KB")
            if show:
                look(n, rig, sheet)


if __name__ == '__main__':
    main()
