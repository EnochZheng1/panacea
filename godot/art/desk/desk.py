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
