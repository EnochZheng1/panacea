#!/usr/bin/env python3
"""The sign painter: the horsecar's driver (assets/art/rigs/wc_driver), with one arm up. Nothing is drawn again; the pieces of that sheet are turned
about and pinned together as a raised arm, and put at the foot of a sheet of his own (assets/art/rigs/title_painter.png and .json).
Usage: python3 art/title/painter.py      Then: godot --headless --import"""
import json, math, os
from PIL import Image
RIGS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'assets', 'art', 'rigs')
d = json.load(open(os.path.join(RIGS, 'wc_driver.json')))
sheet = Image.open(os.path.join(RIGS, 'wc_driver.png')).convert('RGBA')
by = {p['id']: p for p in d['pieces']}
S = d['scale']
def piece(id):
    p = by[id]; x, y, w, h = p['uv']
    return sheet.crop((x, y, x + w, y + h)), p['at']
W, H = 420, 640; X, Y = 110, 180                     # the arm's own sheet, at twice the size, and where on the figure it begins
arm = Image.new('RGBA', (W, H))
def pin(id, frm, to, turn):
    """puts a piece with the point `frm` (of the figure as it was drawn) at `to`, turned clockwise about it"""
    global arm
    im, at = piece(id); R = max(im.size) * 2
    big = Image.new('RGBA', (R * 2, R * 2)); big.paste(im, (round(R - (frm[0] - at[0]) * S), round(R - (frm[1] - at[1]) * S)))
    big = big.rotate(-turn, resample=Image.BICUBIC)
    lay = Image.new('RGBA', (W, H)); lay.paste(big, (round((to[0] - X) * S - R), round((to[1] - Y) * S - R)))
    arm = Image.alpha_composite(arm, lay)
def way(a, b): return math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
shoulder, elbow0, up1 = (274, 455), (229, 487), 1.15
e = (shoulder[0] - 34, shoulder[1] - 50)
pin('arm_l', shoulder, shoulder, way(shoulder, e) - way(shoulder, elbow0))
elbow, hand0 = tuple(by['fore_r']['pivot']), tuple(by['fore_r']['hand'])
n = math.dist(elbow, hand0); hand = (e[0] - n * .2, e[1] - n * .98)
pin('fore_r', elbow, e, way(e, hand) - way(elbow, hand0))
box = arm.getbbox(); pad = 16; box = (max(0, box[0] - pad), max(0, box[1] - pad), min(W, box[2] + pad), min(H, box[3] + pad))
arm = arm.crop(box)
out = Image.new('RGBA', (max(sheet.width, arm.width), sheet.height + arm.height)); out.paste(sheet, (0, 0)); out.paste(arm, (0, sheet.height))
out.quantize(64, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(os.path.join(RIGS, 'title_painter.png'), optimize=True)
pieces = []
for p in d['pieces']:
    if p['id'] == 'fore_l': continue
    if p['id'] == 'arm_l': p = {'id': 'arm_l', 'at': [X + box[0] / S, Y + box[1] / S], 'parent': 'torso', 'hand': [round(hand[0], 1), round(hand[1], 1)], 'pivot': list(shoulder), 'uv': [0, sheet.height, arm.width, arm.height]}
    pieces.append(p)
d['pieces'] = pieces; d['box'][0] = min(d['box'][0], X + box[0] / S)
json.dump(d, open(os.path.join(RIGS, 'title_painter.json'), 'w'))
imp = open(os.path.join(RIGS, 'wc_driver.png.import')).read().split('[params]')[1]
if not os.path.exists(os.path.join(RIGS, 'title_painter.png.import')):
    open(os.path.join(RIGS, 'title_painter.png.import'), 'w').write('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://assets/art/rigs/title_painter.png"\n\n[params]' + imp)
print('hand', hand, 'arm', arm.size, out.size)
