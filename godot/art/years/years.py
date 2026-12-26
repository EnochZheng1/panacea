"""1888 to 1907: the shop from across the street, and what's put on it, and beside it, and in the road before it, as the years go by; and the
things that lie on the counter at the end. Drawn with the same knives as the shop (../stage/lib.py)."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stage')); sys.dont_write_bytecode = True
import lib
lib.HERE = os.path.dirname(os.path.abspath(__file__))
from lib import *
random.seed(1888)
GREEN = lib.bw.GREEN

def sash(x, y, w, h, blind=None, sill=True):
    """a window, two over two, with its blind down as far as it is"""
    o = box(x, y, w, h, 1.6)
    d = random.choice((.25, .4, .4, .7)) if blind is None else blind
    o += rect(x + 2, y + 2, w - 4, round((h - 4) * d, 1), random.choice(('g', 'k', 'g2')))
    o += line(f'M{x},{y+h/2} h{w}', 1.6)
    if sill: o += rect(x - 3, y + h, w + 6, 3.4)
    return o + rect(x - 2, y - 5, w + 4, 4.4)

def bricks(x, y, w, h, n):
    o = ''
    for _ in range(n):
        a, b = random.uniform(x + 3, x + w - 16), y + 3 + 6 * random.randint(0, int((h - 8) // 6))
        o += line(f'M{a:.0f},{b:.0f} h{random.randint(6, 11)}', .9, extra='opacity="0.75"')
    return o

W = 340
# ---- the shop, seen from over the road: the street floor of it (340 x 112). The name's put on by the game, on the board
def front(name, how):
    o = [rect(0, 0, W, 112, 'p'), line(f'M1.5,0 V112 M{W-1.5},0 V112', 3)]
    o.append(rect(-0, 0, W, 5)); o.append(rect(4, 24, W - 8, 5)); o.append(line(f'M4,5 V24 M{W-4},5 V24', 2.4))
    if how == 'post':
        # the counter's gone: there's no going in. A shutter where the window was, and a slot
        for x, w in ((14, 124), (258, 68)):
            o.append(rect(x, 36, w, 66)); o.append(''.join(line(f'M{x+i*14},38 V100', 1.1, 'cut', 'opacity="0.7"') for i in range(1, int(w // 14)))); o.append(line(f'M{x+2},52 H{x+w-2} M{x+2},86 H{x+w-2}', 2.6, 'cut'))
        o.append(rect(150, 32, 48, 80)); o.append(line('M156,38 h36 v28 h-36 Z M156,72 h36 v34 h-36 Z', 1.4, 'cut'))
        o.append(box(208, 40, 40, 42, 2.2)); o.append(rect(214, 53, 28, 7)); o.append(line('M216,67 h24 M218,73 h18', 1.4))
        o.append(rect(144, 108, 60, 4))
    else:
        # the door in the middle, a window at each side
        for x, w in ((14, 128), (206, 120)):
            o.append(box(x, 34, w, 64, 2.2)); o.append(rect(x + 3, 37, w - 6, 9, 'g'))
            if how == 'panes': o.append(line(f'M{x},{66} h{w} ' + ' '.join(f'M{x+w*k/4:.0f},34 V98' for k in (1, 2, 3)), 1.8))
            else: o.append(line(f'M{x+w*.62:.0f},50 l-26,40 M{x+w*.72:.0f},50 l-22,34', 1.1))
            o.append(rect(x - 3, 98, w + 6, 5)); o.append(rect(x + 2, 103, w - 4, 9, 'g2'))
        # what's in it: the one thing that's green
        for x, s in ((44, 1), (78, 1.24), (112, 1), (246, 1), (284, 1)):
            f = 97; o.append(f'<path fill="{GREEN}" d="M{x-6*s:.1f},{f} V{f-19*s:.1f} L{x-2.6*s:.1f},{f-24*s:.1f} V{f-32*s:.1f} H{x+2.6*s:.1f} V{f-24*s:.1f} L{x+6*s:.1f},{f-19*s:.1f} V{f} Z"/>')
            o.append(line(f'M{x-6*s:.1f},{f} V{f-19*s:.1f} L{x-2.6*s:.1f},{f-24*s:.1f} V{f-32*s:.1f} H{x+2.6*s:.1f} V{f-24*s:.1f} L{x+6*s:.1f},{f-19*s:.1f} V{f}', 1.2)); o.append(rect(round(x - 4 * s, 1), round(f - 15 * s, 1), round(8 * s, 1), round(9 * s, 1), 'p'))
        o.append(rect(150, 32, 48, 80)); o.append(box(156, 38, 36, 34, 1.6, 'cr')); o.append(line('M160,80 h28 v24 h-28 Z', 1.3, 'cut')); o.append('<circle cx="188" cy="76" r="2" class="p"/>'); o.append(rect(144, 108, 60, 4))
    save(name, W, 112, '\n'.join(o), wob=1.6, speck=11.5, pitch=4, pw=1.4)
front('front', 'panes'); front('front_plate', 'plate'); front('front_post', 'post')

# ---- a storey more (340 x 66), twice; and what's on the top of it, wherever that is (356 x 20)
for n, name in enumerate(('storey', 'storey_b')):
    o = [rect(0, 0, W, 66, 'p'), bricks(0, 0, W, 66, 58), line(f'M1.5,0 V66 M{W-1.5},0 V66', 3), rect(0, 61, W, 5)]
    for i in range(6): o.append(sash(20 + i * 53.6, 16, 30, 36, blind=(.4, .7, .25, .4, .25, .9)[i] if n == 0 else (.25, .25, .4, .25, .7, .25)[i]))
    save(name, W, 66, '\n'.join(o), wob=1.6, speck=11, pitch=4, pw=1.4)
o = rect(0, 0, 356, 9) + ''.join(rect(6 + i * 13.4, 9, 6, 8) for i in range(26)) + rect(4, 9, 348, 2)
save('cornice', 356, 20, o, wob=1.4, speck=11)

# ---- the works, that go up next door (330 x 196): three floors of it, and a door for the wagons. And a wing (190 x 128)
def works(name, w, h, cols, rows, door):
    o = [rect(0, 8, w, h - 8, 'g'), line(f'M1.5,8 V{h} M{w-1.5},8 V{h}', 3), rect(0, 0, w, 10)]
    for i in range(int(w // 11)): o.append(rect(3 + i * 11, 10, 5, 5))
    g = w / cols; top = 22; step = (h - top - 12) / rows
    for r in range(rows):
        for c in range(cols):
            x, y = c * g + 7, top + r * step
            if r == rows - 1 and door <= c < door + 2: continue
            o.append(box(round(x, 1), round(y, 1), round(g - 14, 1), round(step - 13, 1), 1.6)); a = round(g - 14, 1); b = round(step - 13, 1)
            o.append(line(f'M{x+a/3:.1f},{y:.1f} v{b} M{x+2*a/3:.1f},{y:.1f} v{b} M{x:.1f},{y+b/2:.1f} h{a}', 1.1))
            if random.random() < .45: o.append(rect(round(x + 2, 1), round(y + 2, 1), round(a - 4, 1), round(b * .42, 1), 'k'))
        o.append(rect(0, round(top + (r + 1) * step - 7, 1), w, 3.4))
    if door >= 0:
        x = door * g + 6; y = h - 52; o.append(rect(round(x, 1), y, round(2 * g - 12, 1), 52)); o.append(line(f'M{x+4:.0f},{y+5} H{x+2*g-16:.0f} V{h} M{x+4:.0f},{y+5} V{h} M{x+g-6:.0f},{y+5} V{h}', 1.5, 'cut'))
        for k in range(3): o.append(line(f'M{x+6:.0f},{y+16+k*12} H{x+2*g-18:.0f}', 1, 'cut', 'opacity="0.6"'))
    save(name, w, h, '\n'.join(o), ink=mix(.88), wob=1.8, speck=10.5, pitch=4.6, pw=2.1)
works('works', 330, 196, 7, 4, 3)
works('wing', 190, 134, 4, 3, -1)
# the stack, for the smoke to come out of (46 x 236)
o = poly([(12, 8), (34, 8), (40, 236), (6, 236)]) + rect(8, 0, 30, 10) + rect(10, 26, 26, 5) + line('M10,24 h26 M10,34 h27', 1.2, 'cut')
for y in range(42, 232, 9):
    e = (y - 8) / 228 * 6
    for k in range(3): x = 12 - e + 3 + (k * 9 + (y // 9 % 2) * 4); o += line(f'M{x:.0f},{y} h{random.randint(4, 7)}', 1, 'cut', 'opacity="0.55"') if x < 32 + e else ''
save('stack', 46, 236, o, wob=1.4, speck=11)
# the shed: there wasn't a place for what was sent back (124 x 84)
o = rect(4, 22, 116, 62, 'p') + ''.join(line(f'M{4+i*9.6:.0f},22 V84', 1.4) for i in range(13)) + poly([(0, 24), (124, 14), (124, 22), (0, 32)]) + line('M4,84 V26 M120,84 V22', 2.6)
o += rect(38, 38, 40, 46) + line('M42,42 h32 v40 h-32 Z M42,42 l32,40', 1.4, 'cut') + rect(70, 56, 12, 9, 'p') + line('M70,56 h12 v9 h-12 Z M73,56 v-4 a3,3 0 0 1 6,0 v4', 1.6)
for x, y, r in ((82, 80, -12), (94, 82, 8), (30, 80, 14), (104, 79, -20), (22, 83, -6), (88, 74, 20)): o += f'<g transform="translate({x},{y}) rotate({r})">{box(-9, -6, 18, 12, 1.4)}{line("M-9,-6 L0,1 L9,-6", 1.1)}</g>'
save('shed', 124, 86, o, ink=mix(.9), wob=1.6)
# a tower or two behind, before they'd learned to stop (110 x 300, 84 x 250)
for name, w, h in (('tower', 110, 300), ('tower_b', 84, 250)):
    o = [rect(4, 22, w - 8, h - 22, 'p'), rect(0, 16, w, 8), poly([(w * .3, 16), (w * .5, 0), (w * .7, 16)]), line(f'M4,22 V{h} M{w-4},22 V{h}', 2)]
    for y in range(32, h - 8, 13):
        for i in range(int((w - 18) // 13)): o.append(rect(11 + i * 13, y, 7, 8, random.choice('kkg')))
    save(name, w, h, '\n'.join(o), ink=mix(.34), wob=1.6, pitch=4)

# ---- what goes by. The mail, with its horse (196 x 96)
def wheel(x, y, r, n=10):
    return f'<circle cx="{x}" cy="{y}" r="{r}" class="p"/>' + line(f'M{x-r},{y} a{r},{r} 0 1 0 {2*r},0 a{r},{r} 0 1 0 {-2*r},0', 3) + ''.join(line(f'M{x},{y} L{x+r*math.cos(k*2*math.pi/n):.1f},{y+r*math.sin(k*2*math.pi/n):.1f}', 1.2) for k in range(n)) + f'<circle cx="{x}" cy="{y}" r="3" class="k"/>'
HORSE = '<path class="k" d="M58,44 C56,34 48,32 40,33 L24,33 C20,26 19,18 16,12 L15,4 L11,9 L2,20 L5,25 L12,22 C13,34 15,44 20,48 L15,64 L20,78 L16,90 L22,90 L26,78 L22,66 L30,52 L42,52 L46,66 L42,78 L46,90 L52,90 L50,78 L54,64 L56,54 C62,58 62,66 60,74 L64,74 C68,62 66,48 58,44 Z"/>' + line('M24,40 C32,36 42,38 50,44 M13,14 l5,14', 1.2, 'cut')
o = HORSE + line('M46,46 L78,62 M20,34 C40,20 70,30 84,36', 1.6)
o += rect(84, 14, 106, 50) + line('M88,18 h98 v42 h-98 Z', 1.4, 'cut') + rect(80, 8, 114, 7) + rect(78, 60, 114, 7)
o += rect(98, 26, 74, 24, 'p') + f'<g transform="translate(135,38)">{box(-13, -8, 26, 16, 1.7)}{line("M-13,-8 L0,2 L13,-8", 1.5)}</g>'
o += f'<path class="k" d="M74,60 V34 C74,28 82,28 84,34 V60 Z"/><circle cx="79" cy="24" r="6" class="p"/>' + line('M73,24 a6,6 0 1 0 12,0 a6,6 0 1 0 -12,0', 1.6) + rect(72, 15, 14, 5) + wheel(106, 76, 15) + wheel(170, 74, 17)
save('mail', 196, 96, o, ink=mix(.92), wob=1.5, speck=11)
# the electric car, that hasn't got one (250 x 118)
o = rect(18, 26, 214, 62, 'p') + line('M18,26 h214 v62 h-214 Z', 2.6) + rect(10, 20, 230, 8) + poly([(44, 20), (206, 20), (196, 10), (54, 10)]) + rect(12, 86, 226, 12)
for i in range(7): o += box(26 + i * 28.6, 34, 22, 28, 1.6) + (f'<circle cx="{37+i*28.6:.0f}" cy="54" r="5.4" class="k"/>' + rect(round(31 + i * 28.6), 47, 12, 3.4) if i in (0, 2, 3, 5) else rect(round(28 + i * 28.6), 36, 18, 10, 'g'))
o += rect(20, 70, 210, 5) + line('M150,10 L196,-22', 2.4) + rect(2, 90, 12, 5) + rect(236, 90, 12, 5) + wheel(70, 104, 11, 6) + wheel(180, 104, 11, 6) + rect(52, 97, 146, 5)
save('trolley', 250, 118, o, ink=mix(.86), wob=1.5, speck=11)
# a motor-car, 1902: there's a law about it (128 x 86)
o = '<path class="k" d="M8,62 C6,50 14,46 22,46 L78,46 L84,34 C86,30 92,30 92,34 L92,46 L112,48 C120,50 120,62 114,64 L10,66 Z"/>' + line('M14,56 H112 M26,46 V62 M60,46 V62', 1.3, 'cut')
o += '<path class="k" d="M84,46 V18 C84,10 104,10 105,20 L106,46 Z"/><circle cx="94" cy="8" r="7.4" class="p"/>' + line('M86.6,8 a7.4,7.4 0 1 0 14.8,0 a7.4,7.4 0 1 0 -14.8,0', 1.6) + rect(85, 0, 18, 4.4) + rect(86, 5.4, 9, 5) + '<circle cx="90" cy="8" r="1.4" class="p"/>'
o += line('M84,26 C74,28 66,32 62,40 L50,30', 2.4) + wheel(28, 68, 16, 12) + wheel(98, 68, 16, 12) + rect(4, 40, 9, 8) + line('M4,44 l-4,-4 M4,46 h-4', 1.2)
save('motor', 128, 86, o, ink=mix(.95), wob=1.3, speck=11)
# and the man who walks in front of it (54 x 96)
o = '<path class="k" d="M20,36 C20,28 38,28 38,36 L40,64 L18,64 Z"/>' + poly([(19, 62), (28, 62), (22, 90), (13, 90)]) + poly([(29, 62), (39, 62), (44, 88), (36, 90)]) + rect(9, 88, 14, 5) + rect(33, 87, 14, 5)
o += '<circle cx="28" cy="20" r="8" class="p"/>' + line('M20,20 a8,8 0 1 0 16,0 a8,8 0 1 0 -16,0', 1.7) + '<path class="k" d="M18,15 h22 v-3 h-4 c0,-9 -14,-9 -14,0 h-4 Z"/>' + line('M22,23 h5', 2)
o += line('M21,40 L8,34 L6,28', 5) + line('M6,54 V2', 1.8) + '<path class="k" d="M6,3 C14,-1 18,7 28,3 V19 C18,23 14,15 6,19 Z"/>' + line('M8,9 c6,-3 10,4 17,1', 1, 'cut') + line('M25,34 v26', 1, 'cut')
save('flagman', 54, 96, o, ink=mix(.95), wob=1.2, speck=11.5)

# ---- what stands along the kerb. A pole (64 x 262), with as many arms as there's got to be; and the lamp that came after the gas (70 x 214)
save('pole', 64, 262, rect(29, 0, 6, 262) + line('M31,4 V258', .9, 'cut'), ink=mix(.9), wob=1.4)
save('arm', 64, 14, rect(2, 6, 60, 4.4) + ''.join(rect(x, 0, 3.6, 7) for x in (5, 16, 27, 45, 56)), ink=mix(.9), wob=1)
o = rect(18, 30, 5, 184) + rect(12, 196, 17, 18) + rect(14, 150, 13, 4) + line('M20,34 C20,8 42,4 54,18', 3.4) + line('M20,56 C34,52 40,40 40,12', 1.6) + '<circle cx="54" cy="32" r="13" class="p"/>' + line('M41,32 a13,13 0 1 0 26,0 a13,13 0 1 0 -26,0', 2) + poly([(44, 22), (64, 22), (58, 15), (50, 15)]) + line('M49,32 l3,-5 l3,8 l4,-7', 1.4)
save('arc', 70, 214, o, ink=mix(.88), wob=1.3)
# a tree, that was a stick when it was put in (120 x 190): what's always there of it, and what's there in the summer
o = '<path class="k" d="M56,190 C58,150 55,120 58,84 L63,84 C64,120 63,150 67,190 Z"/>'
for a in ((58, 110, 30, 70), (62, 100, 92, 60), (59, 90, 46, 36), (62, 86, 74, 30), (60, 84, 60, 14), (36, 78, 18, 62), (84, 70, 104, 52), (48, 48, 34, 28), (72, 44, 88, 26)): o += line(f'M{a[0]},{a[1]} Q{(a[0]+a[2])/2+4},{(a[1]+a[3])/2+6} {a[2]},{a[3]}', 3 if a[1] > 82 else 1.8)
o += ''.join(line(f'M46,{y} V190 M78,{y} V190', 2) for y in (140,)) + rect(42, 150, 40, 3.4) + rect(42, 172, 40, 3.4)
save('tree', 120, 190, o, ink=mix(.9), wob=2)
o = ''
for cx, cy, r in ((38, 56, 26), (82, 54, 28), (60, 34, 30), (24, 72, 17), (98, 72, 18), (60, 66, 28)):
    p = [(cx + (r + random.uniform(-4, 4)) * math.cos(k * math.pi / 9), cy + (r + random.uniform(-4, 4)) * math.sin(k * math.pi / 9) * .86) for k in range(18)]; o += poly(p, 'g')
for _ in range(70):
    a = random.uniform(0, 6.28); r = random.uniform(0, 44); x, y = 60 + r * math.cos(a), 52 + r * .74 * math.sin(a); o += line(f'M{x:.0f},{y:.0f} q3,-5 7,-2', 1.6, 'cut' if random.random() < .5 else 'ln')
save('leaves', 120, 104, o, ink=mix(.8), wob=2.4, pitch=4.4)

# ---- 1888: four days of it, up to the lamp, with a way dug to the door (1340 x 226)
W2, H = 1340, 226
def top(x): return 96 + 40 * math.sin(x * .0052 + 1.1) + 16 * math.sin(x * .019) - 34 * math.exp(-((x - 1010) / 170) ** 2)
a = [(x, top(x)) for x in range(0, 594, 9)] + [(596, 150), (606, 206), (612, H)]
b = [(664, H), (668, 204), (678, 146), (690, top(690))] + [(x, top(x)) for x in range(699, W2 + 1, 9)]
o = [poly(a + [(0, H)], 'p'), poly(b + [(W2, H)], 'p')]
for s in (a, b): o.append(line('M' + ' L'.join(f'{x:.0f},{y:.0f}' for x, y in s), 2.6))
for _ in range(120):
    x = random.randint(8, 1310); y = random.uniform(top(x) + 14, H - 6)
    if 560 < x < 700: continue
    o.append(line(f'M{x},{y:.0f} q{random.randint(10, 26)},{random.choice((-6, -4, 4))} {random.randint(30, 74)},0', 1.3, extra='opacity="0.75"'))
for y in range(158, H, 9): o.append(line(f'M{601+random.randint(0,3)},{y} l-{random.randint(6,16)},5 M{674+random.randint(0,3)},{y} l{random.randint(6,16)},5', 1.4))
o.append(f'<path class="p" d="M612,{H} L620,190 H656 L664,{H} Z"/>' + line('M618,196 h38 M614,212 h48', 1.2))
# (the shovel that's stuck in it is by itself, further down: it's taken out)
save('drift', W2, H, '\n'.join(o), ink=mix(.95), wob=2, speck=12)

# ---- on the counter: a pen (150 x 150, the nib at the bottom left), and a pencil that has been used a good deal (120 x 120)
o = '<g transform="rotate(-45,0,150)">' + rect(26, 146, 160, 8) + rect(20, 145, 26, 10) + poly([(20, 145), (0, 150), (20, 155)]) + line('M4,150 H16', 1.2, 'cut') + line('M50,148 H180', 1.2, 'cut') + '</g>'
save('pen', 150, 150, o, wob=1, speck=12)
o = '<g transform="rotate(-52,0,120)">' + poly([(14, 114), (0, 120), (14, 126)]) + '<path class="p" d="M8,117 L22,112 V128 L8,123 Z"/>' + line('M8,117 L22,112 V128 L8,123', 1.4) + rect(22, 112, 92, 16) + line('M24,117 H112 M24,123 H112', 1.2, 'cut') + rect(114, 112, 12, 16, 'p') + line('M114,112 h12 v16 h-12 Z', 1.8) + '</g>'
save('pencil', 120, 120, o, wob=1, speck=12)

# ---- the bottle, as it stands on the bench (540 x 736): there's only the one thing that's green
W3, H3 = 540, 736
out = 'M206,34 H334 V64 L322,70 V128 C322,150 340,160 372,170 L500,206 C520,214 528,226 528,246 V716 Q528,732 512,732 H28 Q12,732 12,716 V246 C12,226 20,214 40,206 L168,170 C200,160 218,150 218,128 V70 L206,64 Z'
o = f'<path fill="{GREEN}" d="{out}"/>'
for i in range(12): o += line(f'M{20+i*4.4:.1f},{250+i*5} V{716-i*7}', 2.8 - i * .16)
for i in range(7): o += line(f'M{520-i*4.4:.1f},{250+i*5} V{722-i*4}', 2.2 - i * .2)
for i in range(6): o += line(f'M{222+i*4},{74+i*2} V{126+i*3}', 2)
for i in range(5): o += line(f'M{40+i*8},{212+i*5} Q{150+i*4},{176+i*4} {214-i*2},{152+i*6}', 1.8)
for i in range(30): o += line(f'M{30+i*16.4:.0f},{726-(i%3)*3} h{8+(i%4)*3}', 2)
o += line(out + ' Z', 5) + line('M206,64 H334 M218,70 H322', 3)
o += '<path fill="#8a7a5c" d="M222,34 V8 Q222,2 228,2 H312 Q318,2 318,8 V34 Z"/>' + line('M222,34 V8 Q222,2 228,2 H312 Q318,2 318,8 V34', 3.4) + ''.join(f'<circle cx="{random.randint(230,310)}" cy="{random.randint(8,30)}" r="{random.choice((1.4,2,2.6))}" class="k"/>' for _ in range(16))
save('bottle', W3, H3, o, wob=2.2, speck=13)

# ---- a shutter: one board of the three (432 x 760), as it's seen from in here
o = [rect(0, 0, 432, 760)]
for i in range(1, 6): o.append(line(f'M{i*72},0 V760', 2.4, 'cut', 'opacity="0.55"'))
for i in range(90):
    x = random.randint(4, 420); y = random.randint(4, 700); o.append(line(f'M{x},{y} q{random.uniform(-3,3):.1f},{random.randint(20,60)} 0,{random.randint(50,150)}', .9, 'cut', 'opacity="0.26"'))
for y in (118, 600):
    o.append(rect(-4, y - 3, 440, 50, 'p')); o.append(rect(-4, y, 440, 44)); o.append(line(f'M0,{y+6} H432 M0,{y+38} H432', 1.4, 'cut'))
    for i in range(12): o.append(f'<circle cx="{18+i*36}" cy="{y+22}" r="3.4" class="p"/>')
o.append(line('M1.5,0 V760 M430.5,0 V760', 3))
save('shutter', 432, 760, '\n'.join(o), wob=1.8, speck=11.5)

# ---- his own shovel (26 x 92)
save('shovel', 26, 92, rect(11, 6, 5, 60) + rect(4, 2, 19, 5.4) + '<path class="k" d="M2,60 h23 v18 l-11,12 l-12,-12 Z"/>' + line('M6,66 h15', 1.2, 'cut'), ink=mix(.95), wob=1)
# a ladder, for the sign (40 x 150)
l = poly([(4, 0), (9, 0), (5, 150), (0, 150)]) + poly([(31, 0), (36, 0), (40, 150), (35, 150)])
for i in range(9): l += rect(5, 8 + i * 16, 30, 3.6)
save('ladder', 40, 150, l, ink=mix(.92), wob=1.2)
