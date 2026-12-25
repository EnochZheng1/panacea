"""The copy desk, and the press room behind it: the iron that a page is locked up in, and what there is about a hand press."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stage'))
import lib
from lib import *
lib.HERE = os.path.dirname(os.path.abspath(__file__))
random.seed(7)

# ---------- the desk ----------
# the chase: an iron frame, 20 thick, with a line cut round it, and a screw at the corners. Its foot is off the page
def iron(x, y, w, h): return rect(x, y, w, h)
t = iron(2, 2, 796, 20) + line('M12,8 H788', 1.8, 'cut') + line('M22,17 H778', .9, 'cut', 'opacity=".55"')
for x in (13, 787): t += f'<circle cx="{x}" cy="12" r="5.4" class="p"/><circle cx="{x}" cy="12" r="4" class="k"/>' + line(f'M{x-3},{10} L{x+3},{14}', 1.5, 'cut')
save('chase_top', 800, 24, t, wob=1.6, speck=11.2)
s = iron(2, 0, 20, 730) + line('M7,0 V730', 1.8, 'cut') + line('M17.5,0 V730', .9, 'cut', 'opacity=".55"')
save('chase_side', 24, 730, s, wob=1.6, speck=11.2)
# a quoin: two wedges of iron, one against the other, with teeth between them; and the key goes in the middle
def wedge(p): return poly(p) + poly([(x, y) for x, y in p], 'cutfill', 'style="fill:none;stroke:#efece4;stroke-width:1.5"')
q = poly([(1, 1), (13, 1), (8, 79), (1, 79)]) + line('M3.5,5 V75 M10.6,5 L6.4,75', 1.2, 'cut')
save('quoin_a', 16, 80, q, wob=1, speck=11.6)
q = poly([(9, 1), (15, 1), (15, 79), (3, 79)]) + line('M12.6,5 V75 M9.8,9 L5.4,75', 1.2, 'cut')
save('quoin_b', 16, 80, q, wob=1, speck=11.6)

# ---------- the press room ----------
W, H = 1320, 744
b = ''
random.seed(19)
g = ''
for r in range(9, 38):
    for c in range(-1, 35):
        x = c * 40 + (r % 2) * 20; y = r * 17
        near = math.hypot((x - 420) / 380, (y - 300) / 250)
        if random.random() < (.62 if near < 1 else .26):
            g += line(f'M{x+1},{y} h38 v16 h-38 Z', 1.3, 'ln', 'opacity=".42"')
            if random.random() < .1: g += rect(x + 2, y + 1, 36, 14, 'g', 'opacity=".38"')
b += g
# a shaft under the ceiling, with three wheels on it, and their belts going down to whatever they drive
b += rect(0, 0, W, 34) + line('M0,27 H1320', 2, 'cut')
for x in range(40, W, 190): b += rect(x, 34, 26, 26) + line(f'M{x+4},38 h18', 1.4, 'cut')
b += rect(0, 58, W, 9) + line('M0,61 H1320', 1.2, 'cut')
def wheel(x, r, y=62):
    o = f'<circle cx="{x}" cy="{y}" r="{r}" class="k"/><circle cx="{x}" cy="{y}" r="{r-6}" class="p"/><circle cx="{x}" cy="{y}" r="{r*.26:.0f}" class="k"/>'
    for k in range(6):
        a = k * math.pi / 3 + .3
        o += line(f'M{x},{y} L{x+(r-5)*math.cos(a):.1f},{y+(r-5)*math.sin(a):.1f}', 4.4)
    return o
b += line(f'M{884-34},62 L852,640 M{884+34},62 L914,640', 3.4)
b += line('M1064,62 L1070,440 M1116,62 L1114,440', 3)
# cases of type against the wall, two deep, on their frames; a stone; a bucket
def cases(x, y, w, n):
    o = poly([(x - 6, y - 12), (x + w + 6, y - 12), (x + w + 6, y), (x - 6, y)])
    for i in range(n):
        yy = y + 6 + i * 25
        o += box(x, yy, w, 21, 2, 'g') + rect(x + w * .3, yy + 6, w * .4, 9, 'p') + line(f'M{x+w*.3},{yy+6} h{w*.4} v9 h{-w*.4} Z', 1.4)
    yy = y + 6 + n * 25
    return o + rect(x, yy, 9, H - 64 - yy) + rect(x + w - 9, yy, 9, H - 64 - yy) + rect(x, yy, w, 7)
b += cases(934, 440, 176, 6) + cases(1128, 440, 176, 6)
# the floor
b += rect(0, H - 64, W, 64) + line(f'M0,{H-56} H{W}', 2.2, 'cut')
for y in (H - 40, H - 21): b += line(f'M0,{y} H{W}', 1.3, 'cut', 'opacity=".55"')
for x in range(60, W, 170): b += line(f'M{x},{H-56} l-14,16 M{x+70},{H-40} l-16,19 M{x+20},{H-21} l-18,21', 1.2, 'cut', 'opacity=".55"')
save('press_room', W, H, b, under=f'<rect width="{W}" height="{H}" class="p"/>', wob=2.4, pitch=5, speck=10.6)
# (the wheels go round, so they're pieces by themselves)
save('press_wheel', 80, 80, wheel(40, 36, 40), wob=1.6, speck=11)

# a hand on the bar, seen by whoever it belongs to: the bar goes across at y 62
f = ''
sl = [(60, 232), (166, 232), (236, 600), (40, 600)]
f += poly(sl) + line('M78,250 Q70,420 62,590 M150,250 Q176,430 210,590 M112,300 Q106,440 116,590', 2, 'cut')
f += '<path class="p" d="M60,196 L160,190 L168,232 L60,238 Z"/>' + line('M60,196 L160,190 L168,232 L60,238 Z', 3) + '<circle cx="80" cy="217" r="4" class="k"/>' + line('M100,196 V236', 1.4)
back = 'M66,84 C56,110 58,140 74,166 L76,198 L146,194 L150,164 C166,140 170,110 160,82 Z'
f += f'<path class="p" d="{back}"/>' + '<path class="g" d="M136,92 C150,120 146,150 134,196 L146,194 L150,164 C166,140 170,110 160,82 Z"/>' + line(back, 3)
thumb = 'M72,158 C50,146 34,122 30,96 C28,82 44,76 52,88 C56,104 66,118 78,126'
f += f'<path class="p" d="{thumb} Z"/>' + line(thumb, 3) + line('M36,92 q6,-6 12,0', 1.4)
for i, (x, y) in enumerate(((68, 34), (91, 26), (114, 28), (137, 38))):
    d = f'M{x},{y+11} a11.4,11.4 0 0 1 22.8,0 V{y+58} q-11,9 -22.8,0 Z'
    f += f'<path class="p" d="{d}"/>' + f'<path class="g" d="M{x+15},{y+4} q8,6 7.8,12 V{y+58} l-7,4 Z"/>' + line(d, 2.8) + line(f'M{x+5},{y+42} q6,-4 12,0', 1.4)
save('press_hand', 250, 604, f, wob=2, pitch=4.4, speck=11)

# string, tied round it, for a month with nothing to print
s = ''
for i in range(5): s += line(f'M{12+i*7},6 q10,28 -2,56', 5.4) + line(f'M{12+i*7},6 q10,28 -2,56', 2.6, 'cut')
for d in ('M26,34 C-2,14 -4,52 24,38', 'M30,34 C62,10 66,50 32,38', 'M26,38 C14,62 20,78 8,92', 'M32,38 C44,60 34,76 50,96'):
    s += line(d, 6) + line(d, 3, 'cut')
save('press_string', 72, 104, f'<g transform="translate(6,2)">{s}</g>', wob=1.4, speck=12)

# ---------- whoever sets the page ----------
# The compositor, behind his case, in a hat that he's folded out of yesterday's paper. Every piece is drawn on the one sheet (236 x 330), so that
# they lie on each other as they are; his arms are pieces by themselves, a shoulder at one end and a hand at the other.
PW, PH = 236, 330
def piece(n, b, **k): save('comp_' + n, PW, PH, b, **{**dict(wob=1.8, pitch=4.4, speck=11.2), **k})
random.seed(23)
sh = 'M112,122 C96,124 74,132 62,146 C54,170 56,206 58,240 L166,240 C168,206 170,170 162,146 C150,132 128,124 112,122 Z'
b = f'<path class="p" d="{sh}"/>' + ''.join(line(f'M{x},{138 + abs(x - 112) * .16:.0f} C{x + (x - 112) * .05:.0f},170 {x + (x - 112) * .04:.0f},200 {x + (x - 112) * .03:.0f},240', 1.1) for x in range(66, 164, 8)) + line(sh, 2.8)
# a waistcoat, open, and an apron over it
b += '<path class="k" d="M88,124 C74,130 66,138 62,148 C56,176 57,210 59,240 L92,240 C90,204 92,160 100,130 Z"/><path class="k" d="M136,124 C150,130 158,138 162,148 C168,176 167,210 165,240 L132,240 C134,204 132,160 124,130 Z"/>'
b += line('M96,134 C88,166 86,206 88,238 M128,134 C136,166 138,206 136,238 M70,152 C64,184 65,212 67,236 M154,152 C160,184 159,212 157,236', 1.4, 'cut')
b += '<path class="p" d="M86,176 L138,176 L144,240 L80,240 Z"/>' + line('M86,176 L138,176 L144,240 L80,240 Z M87,182 H137 M88,176 C92,152 98,136 104,126 M136,176 C132,152 126,136 120,126', 2.2) + line('M100,196 H124 V214 H100 Z', 1.6)
b += '<path class="p" d="M101,108 L123,108 L126,126 L112,138 L98,126 Z"/>' + line('M101,108 L99,126 M123,108 L125,126', 2.2) + '<path class="p" d="M96,120 L112,134 L128,120 L132,128 L112,146 L92,128 Z"/>' + line('M96,120 L112,134 L128,120 L132,128 L112,146 L92,128 Z', 2)
b += '<path class="k" d="M112,136 L100,130 L101,143 Z M112,136 L124,130 L123,143 Z"/>'
piece('body', b)
fc = 'M84,72 C83,52 95,46 112,46 C129,46 141,52 140,72 C140,94 130,114 112,115 C94,114 84,94 84,72 Z'
h = ''
for m in (1, -1):
    e = f'<path class="p" d="M85,70 C73,62 72,90 85,93 Z"/>' + line('M85,70 C73,62 72,90 85,93 M80,75 C77,79 78,85 81,88', 2)
    h += e if m == 1 else f'<g transform="translate(224,0) scale(-1,1)">{e}</g>'
h += f'<path class="p" d="{fc}"/><path class="g" d="M130,52 C140,62 141,80 136,94 C131,107 124,113 116,115 C127,100 132,74 130,52 Z"/>' + line(fc, 2.8)
h += '<path class="k" d="M84,62 C82,72 82,82 86,92 L90,80 C89,72 90,66 92,60 Z M140,62 C142,72 142,82 138,92 L134,80 C135,72 134,66 132,60 Z"/>'
# spectacles, well down; a nose; and a good deal of moustache
h += line('M92,68 C96,64 104,64 107,67 M117,67 C120,64 128,64 132,68', 3) + line('M94,78 a9,7.6 0 1 0 18,0 a9,7.6 0 1 0 -18,0 M112,78 a9,7.6 0 1 0 18,0 a9,7.6 0 1 0 -18,0 M94,78 L85,75 M130,78 L139,75', 1.5)
h += line('M111,76 C108,84 105,88 107,93 C110,97 116,97 118,93', 2)
h += '<path class="k" d="M112,96 C107,92 96,92 90,102 C87,107 84,107 81,105 C86,114 102,113 112,103 C122,113 138,114 143,105 C140,107 137,107 134,102 C128,92 117,92 112,96 Z"/>' + line('M108,99 C102,98 96,101 92,106 M116,99 C122,98 128,101 132,106', 1.2, 'cut')
# the hat
hat = 'M80,58 L88,26 C104,20 120,20 136,26 L144,58 C124,50 100,50 80,58 Z'
h += f'<path class="p" d="{hat}"/>' + line(hat, 2.8) + line('M88,26 L96,52 M136,26 L128,52 M83,48 C104,40 120,40 141,48', 1.6)
for y in (29, 33, 37): h += line(f'M{100 - (y - 29) * .1:.0f},{y} h{random.randint(7, 11)} M{114},{y} h{random.randint(6, 11)}', 1.7)
for y in (44, 48): h += line(f'M99,{y} h10 M113,{y} h12', 1.5)
# and a clay pipe
h += line('M126,104 L150,112', 3.4) + line('M126,104 L150,112', 1.2, 'cut') + '<path class="p" d="M147,99 L161,100 L159,116 C154,121 149,119 148,114 Z"/>' + line('M147,99 L161,100 L159,116 C154,121 149,119 148,114 Z', 2.2) + rect(148, 98, 13, 4)
piece('head', h)
piece('eyes', '<circle cx="103" cy="79" r="2.6" class="k"/><circle cx="121" cy="79" r="2.6" class="k"/>', carve=False)
piece('lids', '<path class="p" d="M95.6,78 a7.4,6 0 1 0 14.800,0 a7.4,6 0 1 0 -14.800,0 M113.600,78 a7.4,6 0 1 0 14.800,0 a7.4,6 0 1 0 -14.800,0"/>' + line('M96,79 q7,5 14,0 M114,79 q7,5 14,0', 1.8), carve=False)
# an arm above the elbow (72 x 34: the shoulder at 14,17, the elbow at 58,17), with a garter on it; and one below, with a hand to it (84 x 40: the elbow at 12,20, the fingers at 72,20)
up = 'M14,3 C30,2 46,4 60,6 C70,10 70,24 60,28 C46,31 30,32 14,31 C-1,28 -1,6 14,3 Z'
save('comp_upper', 72, 34, f'<path class="p" d="{up}"/>' + ''.join(line(f'M10,{y} C26,{y - .6} 44,{y} 58,{y + (17 - y) * .1:.1f}', 1.1) for y in (9, 15, 21, 27)) + line(up, 2.6) + '<path class="k" d="M36,3 L43,3.500 L43,30.500 L36,31 Z"/>', wob=1.4, speck=11.6)
fo = 'M10,8 C22,8 38,11 52,13 L52,27 C38,29 22,32 10,32 C0,28 0,12 10,8 Z'
hd = '<path class="p" d="M50,11 C60,8 68,9 73,14 L80,17 C83,19 82,22 79,22 L72,22 C74,25 73,28 69,28 L62,27 C60,31 54,31 50,28 Z"/>' + line('M50,11 C60,8 68,9 73,14 L80,17 C83,19 82,22 79,22 L72,22 C74,25 73,28 69,28 L62,27 C60,31 54,31 50,28 M72,22 L64,20 M69,28 L62,25', 2)
save('comp_fore', 84, 40, hd + f'<path class="p" d="{fo}"/>' + line(fo, 2.6) + '<path class="p" d="M8,6 C16,5 24,7 30,8 L30,32 C24,34 16,35 8,34 C-3,29 -3,11 8,6 Z"/>' + line('M8,6 C16,5 24,7 30,8 L30,32 C24,34 16,35 8,34 C-3,29 -3,11 8,6 Z M24,8 V33', 2.4), wob=1.3, speck=11.6)
# the stick: a little iron tray, with a line in it that isn't done
save('comp_stick', 84, 26, rect(2, 14, 80, 8) + rect(2, 2, 6, 18) + line('M10,18 H78', 1.4, 'cut') + ''.join(rect(11 + i * 6, 5 + (i * 7 % 3), 4.4, 10 - (i * 7 % 3)) + line(f'M{13.2 + i * 6},{7 + (i * 7 % 3)} v5', 1, 'cut') for i in range(7)), wob=.8, speck=12)
# his case, sloped to him, with a lamp to see it by
c = poly([(16, 208), (220, 208), (234, 232), (2, 232)]) 
for i in range(1, 12): c += line(f'M{16 + i * 17:.0f},209 L{2 + i * 19.3:.0f},231', 1.6, 'cut')
c += line('M9,220 H227 M13,213 H223', 1.4, 'cut')
for i in range(12):
    for k in range(3): x = 8 + i * 19.2 + random.random() * 9; c += line(f'M{x:.0f},{226 + random.random() * 3:.0f} l4,-3', 1.4, 'cut')
c += rect(0, 230, 236, 12) + line('M4,235 H232', 1.8, 'cut') + rect(8, 242, 220, 88) + line('M14,248 H222 V326 H14 Z M14,287 H222 M118,248 V326', 1.8, 'cut')
for x, y in ((66, 262), (170, 262), (66, 301), (170, 301)): c += box(x - 24, y - 6, 48, 15, 1.6) + ''.join(line(f'M{x - 18},{y - 1 + k * 5} h{34 - k * 8}', 1.4) for k in range(2)) + f'<circle cx="{x}" cy="{y + 17}" r="3.6" class="p"/>'
piece('case', c, speck=11.4)
l = '<path class="p" d="M22,150 C15,162 15,172 20,182 H36 C41,172 41,162 34,150 L33,128 H23 Z"/>' + line('M22,150 C15,162 15,172 20,182 H36 C41,172 41,162 34,150 L33,128 H23 Z', 2)
l += rect(17, 181, 22, 6) + '<path class="k" d="M12,206 C8,196 14,188 22,187 H34 C42,188 48,196 44,206 Z"/>' + rect(10, 205, 36, 5) + line('M17,200 C16,195 19,191 24,191', 1.6, 'cut') + line('M40,190 a5,5 0 1 1 6,6', 2)
piece('lamp', l)

# ---------- the mouse, for whom it's late enough ----------
m = '<path class="k" d="M4,22 C2,17 6,14 10,13 C10,8 16,7 17,12 C24,6 38,6 43,16 C44,20 43,23 40,24 L8,24 C6,24 5,23 4,22 Z"/><circle cx="9.500" cy="17" r="1.3" class="p"/><circle cx="13.600" cy="11.500" r="1.8" class="p"/>' + line('M22,11 C30,9 37,12 40,18', 1.1, 'cut') + line('M4,20 l-5,-2 M4,21.500 l-5,1.500', .9)
save('mouse_run', 78, 28, m + line('M42,21 C50,24 58,14 74,18', 2), wob=.6, speck=12.6)
m = '<path class="k" d="M14,30 C8,24 8,14 13,11 C11,9 10,6 12,4 C13,2 16,2 18,4 C19,1 24,1 24,5 C24,7 23,9 22,10 C31,14 34,24 30,32 L12,32 Z"/><circle cx="14" cy="7.500" r="1.2" class="p"/><circle cx="21.500" cy="4.600" r="1.4" class="p"/>' + line('M12,17 C15,18 17,17 18,15 M11,20 C14,22 17,21 19,19', 1.3, 'cut') + line('M30,30 C38,34 46,26 56,31', 2)
save('mouse_up', 60, 36, m, wob=.6, speck=12.6)
