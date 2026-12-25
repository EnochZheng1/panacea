"""The title page's theatre, and what the sign painter brings to the opening: drawn with the same knives as the shop (../stage/lib.py)."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stage')); sys.dont_write_bytecode = True
import lib
lib.HERE = os.path.dirname(os.path.abspath(__file__))
from lib import *
random.seed(1906)

def snowy(pts, w=2.2):
    """a line of snow: paper, with an inked edge"""
    return 'M' + ' L'.join(f'{x:.1f},{y:.1f}' for x, y in pts)

# ---- the pelmet: a board for the name, and the drapery under it (1340 x 240, thirty of it off the page at each side)
W, H = 1340, 240; o = []
o.append(rect(0, 0, W, 190, 'p'))
o.append(rect(0, 0, W, 7)); o.append(line(f'M0,12 H{W}', 1.4))
o.append(rect(0, 184, W, 9)); o.append(line(f'M0,178 H{W}', 1.4))
# corner pieces, cut like the brackets of a shopfront
for s, x in ((1, 40), (-1, W - 40)):
    for a, b in ((22, 1), (168, -1)):
        o.append(line(f'M{x},{a} h{s*64} M{x},{a} v{b*46} M{x+s*8},{a+b*8} h{s*40} M{x+s*8},{a+b*8} v{b*28}', 2.6))
        o.append(f'<circle cx="{x+s*22}" cy="{a+b*22}" r="6" class="k"/><circle cx="{x+s*22}" cy="{a+b*22}" r="2.2" class="p"/>')
n = 18; w = W / n
for i in range(n):
    x = i * w; d = 34 if i % 2 == 0 else 26
    o.append(f'<path class="k" d="M{x:.1f},190 H{x+w:.1f} C{x+w-4:.1f},{190+d*.8:.1f} {x+w*.75:.1f},{190+d:.1f} {x+w/2:.1f},{190+d:.1f} C{x+w*.25:.1f},{190+d:.1f} {x+4:.1f},{190+d*.8:.1f} {x:.1f},190 Z"/>')
    for k in (.2, .35, .5, .65, .8):
        o.append(line(f'M{x+w*k:.1f},195 q{(k-.5)*-8:.1f},{d*.4:.1f} {(k-.5)*-14:.1f},{d*(.92-abs(k-.5)*1.1):.1f}', 1.3, 'cut', 'opacity="0.6"'))
    # the fringe
    for k in range(3, 18):
        f = k / 20; y = 190 + d * (1 - abs(2 * f - 1) ** 2.6)
        o.append(line(f'M{x+w*f:.1f},{y:.1f} v6', 1.5))
    o.append(rect(x - 4, 190, 8, 24)); o.append(line(f'M{x-3:.1f},214 v12 M{x:.1f},214 v14 M{x+3:.1f},214 v12', 1.6)); o.append(line(f'M{x-3:.1f},200 h6 M{x-3:.1f},206 h6', 1.2, 'cut'))
save('pelmet', W, H, '\n'.join(o), wob=1.6, speck=11.5)

# ---- the side drapes: one, hung at the left, and turned about for the right (92 x 530)
W, H = 92, 530
out = [(0, 0), (84, 0), (78, 90), (66, 190), (50, 280), (36, 336), (40, 400), (52, 470), (58, H), (0, H)]
o = [f'<path class="k" d="M0,0 H84 C82,110 66,230 36,336 C44,390 56,450 58,{H} H0 Z"/>']
for i, x in enumerate((8, 18, 29, 40, 52, 64, 75)):
    t = 4 + x * .42
    o.append(line(f'M{x},0 C{x-1},120 {t+x*.14:.0f},240 {t:.0f},330', 1.3 + (i % 2) * .7, 'cut', 'opacity="0.55"'))
for i, x in enumerate((8, 19, 30, 41, 50)):
    t = 5 + x * .62
    o.append(line(f'M{t:.0f},346 C{t+2:.0f},400 {x},450 {x},{H}', 1.2 + (i % 2) * .7, 'cut', 'opacity="0.55"'))
o.append(rect(-2, 328, 42, 17, 'p')); o.append(line('M-2,328 H40 V345 H-2 M-2,333 H40 M-2,340 H40', 1.8)); o.append(line('M30,345 v26 M34,345 v30 M38,345 v26', 2.4))
for y in range(8, H, 9):
    e = 84 - (84 - 36) * min(1, y / 336) ** 1.6 if y < 336 else 36 + 22 * ((y - 336) / 194) ** .8
    o.append(line(f'M{e-2:.0f},{y} l7,3', 1.6))
save('wing', W, H, '\n'.join(o), wob=1.8, speck=11)

# ---- the curtain that goes up (1340 x 530): folds, a band, and a fringe
W, H = 1340, 530; o = [rect(0, 0, W, H - 26)]
x = 6
while x < W:
    b = random.choice((10, 14, 19)); lean = random.uniform(-7, 7)
    o.append(line(f'M{x},0 q{lean},{H*.5:.0f} 0,{H-30}', random.choice((1, 1.4, 2.4)), 'cut', f'opacity="{random.choice((.35,.5,.7))}"'))
    if b > 13: o.append(line(f'M{x+5},{random.randint(40,200)} q{lean},{H*.3:.0f} 0,{random.randint(150,260)}', 1, 'cut', 'opacity="0.35"'))
    x += b
o.append(rect(0, H - 78, W, 34, 'p')); o.append(line(f'M0,{H-78} H{W} M0,{H-44} H{W} M0,{H-73} H{W} M0,{H-49} H{W}', 1.8))
for i in range(0, W, 38): o.append(poly([(i + 19, H - 71), (i + 31, H - 61), (i + 19, H - 51), (i + 7, H - 61)])); o.append(f'<circle cx="{i}" cy="{H-61}" r="2.4" class="k"/>')
for i in range(2, W, 6): o.append(line(f'M{i},{H-27} v{random.randint(17,24)}', 2.6))
save('curtain', W, H, '\n'.join(o), wob=2, speck=11.5)

# ---- the hoarding, where the bills go (530 x 520), and where they aren't to
W, H = 530, 520; o = []
cols = 12; w = (W - 24) / cols
for i in range(cols):
    x = 12 + i * w; top = 20 + random.randint(-7, 7)
    o.append(rect(round(x + 1, 1), top, round(w - 2, 1), H - top)); 
    for k in range(5): 
        gx = x + 5 + k * (w - 10) / 4 + random.uniform(-2, 2); y0 = random.randint(top + 4, 240); 
        o.append(line(f'M{gx:.1f},{y0} q{random.uniform(-3,3):.1f},60 0,{random.randint(70,240)}', 1, 'cut', 'opacity="0.34"'))
    if i % 4 == 1: 
        for r in (3, 6, 9): o.append(f'<ellipse cx="{x+w/2:.0f}" cy="{430+i*3}" rx="{r}" ry="{r*1.9:.0f}" class="cut" stroke-width="0.9" opacity="0.4"/>')
    for y in (54, 470): o.append(f'<circle cx="{x+w/2:.1f}" cy="{y}" r="2.2" class="p"/>')
o.append(rect(4, 44, W - 8, 20)); o.append(line(f'M6,47 H{W-6} M6,61 H{W-6}', 1.4, 'cut')); o.append(rect(4, 460, W - 8, 20)); o.append(line(f'M6,463 H{W-6} M6,477 H{W-6}', 1.4, 'cut'))
for i in range(cols):
    x = 12 + (i + .5) * w
    for y in (54, 470): o.append(f'<circle cx="{x:.1f}" cy="{y}" r="2" class="p"/>')
o.append(f'<text x="{W/2}" y="430" font-family="Rye" font-size="38" letter-spacing="3" text-anchor="middle" fill="{PAPER}">POST NO BILLS</text>')
# what's left of the old ones
def bill(x, y, w, h, turn, type_):
    e = [(0, 0), (w * .4, -2), (w, 3), (w - 3, h * .5), (w + 2, h * .8), (w * .7, h - 5), (w * .55, h + 5), (w * .3, h - 3), (4, h), (-2, h * .4)]
    return f'<g transform="translate({x},{y}) rotate({turn})">{poly(e, "p")}{type_}</g>'
o.append(bill(20, 340, 92, 62, -5, f'<text x="8" y="26" font-family="Rye" font-size="20" fill="{INK}">HATS</text>' + line('M8,36 h70 M8,43 h62 M8,50 h40', 1.6)))
o.append(bill(432, 330, 84, 74, 4, f'<text x="6" y="24" font-family="Rye" font-size="17" fill="{INK}">LOST,</text>' + line('M8,34 h64 M8,41 h58 M8,48 h66 M8,55 h30', 1.6)))
o.append(bill(150, 488, 64, 30, 3, line('M6,9 h50 M6,16 h44', 1.6)))
under = f'<path class="p" d="M12,30 H{W-12} V{H} H12 Z"/>'
save('hoarding', W, H, '\n'.join(o), under=under, ink=mix(.86), wob=2, speck=11, pitch=4.5)
# the snow on the top of it
top = [(4, 24)] + [(x, 13 + 5 * math.sin(x * .05) + 3 * math.sin(x * .13 + 1)) for x in range(10, 526, 10)] + [(528, 24)]
low = [(x, 25 + 3 * math.sin(x * .09)) for x in range(526, 0, -12)]
save('cap', W, 40, poly(top + low, 'p') + line(snowy(top), 2) + line(snowy(low), 1), wob=1.4, carve=True)

# ---- what's lying in the street: behind their feet, and before them (1340 x 90, 1340 x 44)
def drift(name, H, base, amps, ink, marks):
    top = [(x, base + sum(a * math.sin(x * f + p) for a, f, p in amps)) for x in range(0, 1341, 10)]
    o = [poly(top + [(1340, H), (0, H)], 'p'), line(snowy(top), 2.4)]
    for _ in range(marks):
        x = random.randint(0, 1300); y = random.uniform(base + 14, H - 6); o.append(line(f'M{x},{y:.0f} q{random.randint(8,18)},{random.choice((-4,-3,3))} {random.randint(22,60)},0', 1.2, extra='opacity="0.7"'))
    save(name, 1340, H, '\n'.join(o), ink=mix(ink), wob=1.6, speck=12)
drift('snow_back', 90, 20, ((7, .013, .4), (3, .041, 2)), .62, 46)
drift('snow_front', 44, 18, ((6, .017, 2.2), (3, .06, .3)), .9, 14)

# ---- the front of the stage (1340 x 130), and the shells of the footlights (52 x 34)
W, H = 1340, 130; o = [rect(0, 0, W, H), line(f'M0,6 H{W}', 2.4, 'cut'), line(f'M0,11 H{W}', 1, 'cut', 'opacity="0.6"')]
for y in range(20, H, 7):
    x = random.randint(-100, 0)
    while x < W: l = random.randint(90, 380); o.append(line(f'M{x},{y} q{l/2},{random.choice((-3,0,3))} {l},0', .9, 'cut', 'opacity="0.16"')); x += l + random.randint(30, 160)
save('apron', W, H, '\n'.join(o), wob=1.6, speck=13)
s = f'<path class="k" d="M3,33 C1,14 12,2 26,2 C40,2 51,14 49,33 Z"/>'
for a in (-62, -42, -21, 0, 21, 42, 62):
    r = math.radians(a); s += line(f'M{26+5*math.sin(r):.1f},{31-5*math.cos(r):.1f} L{26+25*math.sin(r):.1f},{32-27*math.cos(r):.1f}', 1.5, 'cut')
s += rect(18, 26, 16, 8)
save('shell', 52, 34, s, wob=1)

# ---- the sign painter's things: a ladder (96 x 330), a pot, a brush
l = poly([(14, 0), (22, 0), (12, 330), (0, 330)]) + poly([(74, 0), (82, 0), (96, 330), (84, 330)])
for i in range(8):
    y = 24 + i * 40; a = 20 - y * .036; b = 76 + y * .036; l += rect(round(a), y, round(b - a), 7)
save('ladder', 96, 330, l, ink=mix(.7), wob=1.6)
save('pot', 40, 44, '<path class="k" d="M4,14 H36 L33,42 H7 Z"/>' + line('M5,14 C6,-4 34,-4 35,14', 2) + line('M8,22 H32', 1.3, 'cut') + f'<path class="p" d="M8,9 h24 v5 h-24 Z"/>' + line('M8,9 h24 v5 h-24 Z', 1.4) + '<path class="p" d="M14,14 v10 q3,4 5,0 v-10 Z"/>', ink=mix(.8), wob=1.2)
save('brush', 20, 78, poly([(8, 30), (12, 30), (13, 76), (7, 76)]) + rect(5, 18, 10, 13, 'p') + line('M5,18 h10 v13 h-10 Z M5,24 h10', 1.6) + poly([(5, 18), (15, 18), (13, 5), (10, 0), (7, 5)]), ink=mix(.95), wob=1)

# ---- the board that's hung out: chains are drawn by the game, the name is set in type (560 x 150)
W, H = 560, 150
b = f'<path class="k" d="M20,8 H{W-20} L{W-6},26 V{H-26} L{W-20},{H-8} H20 L6,{H-26} V26 Z"/>'
b += line(f'M26,17 H{W-26} L{W-15},31 V{H-31} L{W-26},{H-17} H26 L15,{H-31} V31 Z', 2.6, 'cut') + line(f'M31,23 H{W-31} L{W-21},36 V{H-36} L{W-31},{H-23} H31 L21,{H-36} V36 Z', 1.1, 'cut')
for y in (48, 78, 106):
    x = 34
    while x < W - 40: q = random.randint(40, 160); b += line(f'M{x},{y} q{q/2},{random.choice((-2,2))} {min(q, W-40-x)},0', .8, 'cut', 'opacity="0.18"'); x += q + random.randint(20, 90)
for x in (70, W - 70): b += f'<circle cx="{x}" cy="8" r="7" class="k"/><circle cx="{x}" cy="6" r="3" class="p"/>'
save('board', W, H, b, wob=1.6, speck=12)
