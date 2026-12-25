"""1887, at the table: the sack, the lamp, the scales, and what's done with money and with letters. Drawn with the shop's knives (../stage/lib.py);
the sack and the scales are the game's own cuts, taken apart (../templates/wc)."""
import os, re, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stage')); sys.dont_write_bytecode = True
import lib
HERE = lib.HERE = os.path.dirname(os.path.abspath(__file__))
from lib import *
random.seed(1887)
AS_CUT = dict(wob=6, freq=0.028, speck=9.6, pitch=7, pw=2.1)
def old(name): return open(os.path.join(HERE, '..', 'templates', 'wc', name + '.body.svg')).read()
def lift(name, x, y, w, h, body, scale=.5, extra=''):
    """a part of an old cut, at half the size of its sheet"""
    d = lib.defs(**AS_CUT)
    open(f'{HERE}/src/{name}.svg', 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{x} {y} {w} {h}" width="{w*scale:.1f}" height="{h*scale:.1f}">\n{d}\n{extra}\n<g filter="url(#carve)">\n<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none"/>\n{body}\n</g></svg>\n')
def halo(body, w=9):
    """bare paper round a thing with holes in it, so that nothing shows through"""
    return body

# ---- the sack, and what was in it
s = old('wc_sack'); L = s.split('\n'); a = next(i for i, l in enumerate(L) if 'M400,360 L410,342' in l)
first = next(i for i, l in enumerate(L) if 'M96,276 C140,226' in l)
lift('sack', 20, 160, 520, 430, '\n'.join(L[first:a]))
last = max(i for i, l in enumerate(L) if l.strip().startswith('</g>') and i > a)
lift('heap', 330, 330, 540, 250, '\n'.join(L[a:last]))

# ---- the scales, taken apart: the stand, the beam (level), a pan on its cords, the weight, the papers
s = old('wc_scales'); L = s.split('\n'); pale = re.search(r'<defs>.*?</defs>', s, re.S).group(0)
def find(*starts): return [l for l in L if any(t in l for t in starts)]
stand = find('M280,560 C280,542', 'M294,551 C332', 'M338,534 C342', 'M352,528 C358', 'M362,494 L365,250', 'M373,250 L379,250', 'M355,484 L389,484', 'M360,491 L384', 'M356,252 C352', 'M320,330 C342', 'M336,326 L333')
beam = [l for l in L if 'rotate(-11 372 214)' in l]
i = L.index(beam[0]); g = [beam[0]]; depth = beam[0].count('<g') - beam[0].count('</g>')
while depth > 0: i += 1; g.append(L[i]); depth += L[i].count('<g') - L[i].count('</g>')
beam = '\n'.join(g).replace('rotate(-11 372 214)', 'rotate(0 372 214)')
lift('scale_stand', 270, 210, 210, 356, '\n'.join(stand), extra=pale)
lift('scale_beam', 160, 170, 424, 180, beam, extra=pale)
i = next(k for k, l in enumerate(L) if 'M179.60107204425785,257.39' in l); j = next(k for k, l in enumerate(L) if 'M564.3989279557421,182.6' in l)
pan = [l for l in L[i:j] if 'M118,484 C136' not in l and '<g class="k"><circle cx="188"' not in l]
lift('scale_pan', 84, 252, 192, 262, '\n'.join(pan), extra=pale)
lift('scale_weight', 545, 360, 38, 52, '\n'.join(find('M553,407 L555,385', 'M559,388 L558,401')))
i = next(k for k, l in enumerate(L) if 'M676,560 L678,410' in l); j = next(k for k, l in enumerate(L) if 'translate(597,517)' in l)
lift('scale_papers', 640, 340, 190, 226, '\n'.join(L[i:j]), extra=pale)
save('spoon', 150, 40, '<path class="p" d="M4,22 C6,6 44,4 52,18 L146,12 L147,20 L52,25 C44,38 8,38 4,22 Z"/>' + line('M4,22 C6,6 44,4 52,18 L146,12 L147,20 L52,25 C44,38 8,38 4,22 Z', 2.6) + '<path class="g" d="M8,24 C20,34 40,34 50,25 C38,30 20,30 8,24 Z"/>', wob=1.6)

# ---- the lamp on the table: brass, a chimney, and a wick (the flame's the game's) (120 x 210)
l = '<path class="k" d="M22,204 C22,186 44,182 52,172 L68,172 C76,182 98,186 98,204 Z"/>' + line('M32,198 C40,190 52,186 58,178', 2, 'cut')
l += '<path class="k" d="M52,174 L54,160 H66 L68,174 Z"/><path class="g" d="M22,136 C22,116 40,108 60,108 C80,108 98,116 98,136 C98,152 82,162 60,162 C38,162 22,152 22,136 Z"/>' + line('M22,136 C22,116 40,108 60,108 C80,108 98,116 98,136 C98,152 82,162 60,162 C38,162 22,152 22,136 Z', 3) + line('M34,126 C40,118 48,115 56,114', 3, 'cut')
l += rect(40, 96, 40, 13) + line('M42,102 H78', 1.6, 'cut') + rect(82, 98, 12, 6) + rect(92, 94, 5, 14)
l += '<path fill="#fffdf6" d="M44,96 C32,82 34,66 44,54 C48,44 48,24 46,8 H74 C72,24 72,44 76,54 C86,66 88,82 76,96 Z"/>' + line('M44,96 C32,82 34,66 44,54 C48,44 48,24 46,8 H74 C72,24 72,44 76,54 C86,66 88,82 76,96', 2.8) + line('M42,84 C38,74 40,66 46,58 M52,12 C54,26 53,40 51,50', 1.4)
l += '<ellipse cx="60" cy="8" rx="14" ry="3.4" class="p"/>' + line('M46,8 a14,3.4 0 1 0 28,0 a14,3.4 0 1 0 -28,0', 2)
save('lamp', 120, 210, l, wob=1.8, pitch=5)

# ---- a dish for the quarters (130 x 44)
save('dish', 130, 44, '<path class="p" d="M4,12 C10,38 44,42 65,42 C86,42 120,38 126,12 Z"/><path class="g" d="M10,20 C24,38 48,41 65,42 C86,42 114,38 122,18 C110,32 84,36 65,36 C44,36 22,32 10,20 Z"/>' + line('M4,12 C10,38 44,42 65,42 C86,42 120,38 126,12', 2.8) + '<ellipse cx="65" cy="12" rx="61" ry="9" class="p"/>' + line('M4,12 a61,9 0 1 0 122,0 a61,9 0 1 0 -122,0', 2.6) + line('M16,13 a49,5.4 0 1 0 98,0 a49,5.4 0 1 0 -98,0', 1.2), wob=1.4, pitch=5)

# ---- the stocking, on its nail (120 x 220); it's let out as it fills
k = '<path class="p" d="M36,14 L80,14 C82,60 80,100 82,132 C84,150 112,160 112,182 C112,202 88,208 66,204 C44,200 36,184 36,160 C38,110 34,60 36,14 Z"/>'
for y in range(22, 150, 13): k += line(f'M37,{y} q22,6 44,0', 3.2 if (y // 13) % 2 else 1.3)
k += '<path class="g" d="M84,140 C92,150 112,160 112,182 C112,198 96,206 78,205 C96,196 98,176 84,140 Z"/>' + line('M36,14 L80,14 C82,60 80,100 82,132 C84,150 112,160 112,182 C112,202 88,208 66,204 C44,200 36,184 36,160 C38,110 34,60 36,14 Z', 3)
k += rect(33, 10, 50, 10) + line('M36,15 H80', 1.4, 'cut') + line('M58,10 C56,2 64,0 66,8', 2.4) + line('M50,196 l12,-10 M58,200 l12,-10', 2)
save('stocking', 120, 220, k, wob=2, pitch=5)

# ---- Mr. Tuttle's glove, held out (190 x 90)
g = '<path class="k" d="M0,34 L58,26 C70,24 82,24 92,30 L150,40 C160,42 160,52 150,54 L122,54 L172,60 C184,62 184,74 172,74 L104,76 C84,82 66,80 54,72 L0,74 Z"/>'
g += line('M62,32 C74,36 84,38 96,38 L146,46 M100,56 L168,67 M66,44 C82,50 90,54 118,55 M20,34 V72 M28,33 V72', 1.8, 'cut') + rect(0, 30, 16, 48, 'p') + line('M0,30 H16 V78 H0', 2.6) + line('M5,36 V72 M10,36 V72', 1.2)
save('glove', 190, 90, g, wob=1.8)

# ---- a hand that lays things down: a cuff, and four fingers (240 x 120)
h = '<path class="k" d="M240,18 L150,24 L146,92 L240,104 Z"/>' + line('M168,30 L164,88 M196,28 V94 M222,26 V98', 1.6, 'cut') + rect(132, 26, 20, 66, 'p') + line('M132,26 H152 V92 H132 Z', 2.4)
h += '<path class="p" d="M134,32 C110,24 88,22 70,28 L18,34 C6,36 6,48 18,48 L56,46 L10,54 C-1,56 0,69 12,68 L58,62 L18,74 C8,77 11,89 22,87 L66,76 L38,90 C30,95 35,105 44,102 L86,88 C106,90 122,88 134,84 Z"/>'
h += line('M134,32 C110,24 88,22 70,28 L18,34 C6,36 6,48 18,48 L56,46 L10,54 C-1,56 0,69 12,68 L58,62 L18,74 C8,77 11,89 22,87 L66,76 L38,90 C30,95 35,105 44,102 L86,88 C106,90 122,88 134,84', 2.8) + line('M70,28 C84,30 92,36 98,46 C100,54 92,58 86,52', 2.4)
save('hand', 240, 120, h, wob=1.6)

# ---- a bundle, tied with string (170 x 120); Mr. Cope's bag, open (200 x 150)
b = ''
for i in range(9):
    y = 104 - i * 10; dx = random.randint(-4, 4); b += f'<path class="p" d="M{12+dx},{y} H{152+dx} L{164+dx},{y-9} H{24+dx} Z"/>' + line(f'M{12+dx},{y} H{152+dx} L{164+dx},{y-9} M{12+dx},{y} v3 h140', 1.8) + (rect(20 + dx, y - 2, 70, 3, 'g') if i % 3 == 1 else '')
b += '<path class="p" d="M10,22 H152 L166,10 H26 Z"/>' + line('M10,22 H152 L166,10 H26 Z', 2.4)
b += line('M82,107 V22 L96,10 M10,64 H152 L164,54', 6) + f'<path d="M82,107 V22 L96,10 M10,64 H152 L164,54" fill="none" stroke="{PAPER}" stroke-width="2.6" stroke-dasharray="5 3"/>'
b += line('M84,20 C70,2 56,8 62,16 C68,22 78,20 84,20 C94,2 112,4 108,12 C104,20 92,20 84,20 M84,20 L70,34 M84,20 L102,32', 2.8)
save('bundle', 170, 120, b, wob=1.8, pitch=5)
b = '<path class="k" d="M14,58 L186,58 L176,144 H24 Z"/><path class="k" d="M20,58 C30,34 60,40 100,40 C140,40 170,34 180,58 Z"/><ellipse cx="100" cy="58" rx="82" ry="11" fill="#141212"/>' + line('M18,58 a82,11 0 1 0 164,0 a82,11 0 1 0 -164,0', 2.4, 'cut')
for i in range(4):
    for j in range(5): x = 36 + j * 32 + (i % 2) * 14; y = 84 + i * 16; b += line(f'M{x-7},{y} L{x},{y-6} L{x+7},{y} L{x},{y+6} Z', 1.6, 'cut') if x < 176 else ''
b += line('M58,44 C58,4 142,4 142,44', 7) + line('M58,44 C58,4 142,4 142,44', 2, 'cut') + rect(90, 66, 20, 12, 'p')
save('bag', 200, 150, b, wob=1.8)

# ---- the grain of the table, cut white: what light there is falls on it (1320 x 760)
W, H = 1320, 760; o = []
for y in range(8, H, 11):
    x = random.randint(-160, 0)
    while x < W: q = random.randint(80, 360); o.append(line(f'M{x},{y+random.uniform(-2,2):.0f} q{q/2},{random.choice((-4,-2,2,4))} {q},0', random.choice((1.0, 1.4, 1.9)), 'cut')); x += q + random.randint(14, 110)
for y in (186, 372, 558): o.append(rect(0, y, W, 5, 'p', 'opacity="0.55"'))
for kx, ky in ((250, 90), (930, 270), (470, 470), (1130, 660)):
    for r in (5, 10, 16, 23): o.append(f'<ellipse cx="{kx}" cy="{ky}" rx="{r*2.4}" ry="{r}" class="cut" stroke-width="1.4"/>')
save('grain', W, H, '\n'.join(o), wob=2, speck=12)
