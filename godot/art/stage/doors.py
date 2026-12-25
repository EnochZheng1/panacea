from lib import *
random.seed(11)
W,H=1320,800; X0=20
def T(b): return f'<g transform="translate({X0},0)">{b}</g>'
# ---- Mrs. Grady's: the top of the house, one window, a line of washing, and somewhere to put eleven
o=[]
FL=262
o.append(poly([(1080,56),(1300,56),(1300,190)],'g','opacity=".7"')); o.append(line('M1080,56 L1300,190',3))
for y in range(84,FL-10,30):
    x=random.randint(-60,-20)
    while x<1300: l=random.randint(90,340); o.append(line(f'M{x},{y+random.randint(-4,4)} h{l}',0.9,extra='opacity=".4"')); x+=l+random.randint(20,140)
for (x,y,w,h) in ((330,196,60,34),(944,180,44,40)):
    o.append(poly([(x,y+h*.4),(x+w*.3,y),(x+w*.8,y+h*.1),(x+w,y+h*.6),(x+w*.6,y+h),(x+w*.15,y+h*.9)],'p'))
    for k in range(5): o.append(line(f'M{x+w*.15},{y+h*.25+k*h*.15} H{x+w*.88}',1.6))
o.append(rect(56,74,232,170)); o.append(rect(70,88,204,142,'p')); o.append(rect(168,88,8,142)); o.append(rect(70,154,204,8)); o.append(rect(42,240,260,12)); o.append(line('M61,79 H283 V239 H61 Z',1.4,'cut'))
o.append(f'<path class="p" d="M-20,{FL} H1300 V560 H-20 Z"/>'); o.append(rect(-20,FL-10,1320,11)); o.append(line(f'M-20,{FL-7} H1300',1.2,'cut'))
for i in range(-20,40): t=640+i*74; o.append(line(f'M{t},{FL} L{640+(t-640)*2.3:.0f},562',1.7))
for i in range(50): x=random.randint(0,1280); y=random.randint(FL+8,540); o.append(line(f'M{x},{y} h{random.randint(8,24)}',1.0))
# the shelf, for the bottle, the clock and the card
o.append(rect(1000,166,216,8)); o.append(line('M1004,169 H1212',1.2,'cut')); o.append(poly([(1018,174),(1030,174),(1021,192),(1018,192)])); o.append(poly([(1186,174),(1198,174),(1195,192),(1186,192)]))
c=(1108,136); o.append(f'<circle cx="{c[0]}" cy="{c[1]}" r="24" class="k"/><circle cx="{c[0]}" cy="{c[1]}" r="18" class="p"/>'); o.append(line(f'M{c[0]},{c[1]} l0,-12 M{c[0]},{c[1]} l8,5',2.4)); o.append(rect(1088,156,40,10))
o.append(box(1146,104,52,62,2.4)); 
for k in range(9): o.append(line(f'M1152,{111+k*6} h{random.randint(22,40)}',1.5))
o.append(line('M1152,129 h34 M1152,147 h30',2.6))
save('door_grady',W,H,T('\n'.join(o)),under=f'<rect width="{W}" height="{H}" class="p"/>',ink=mix(.72),wob=2.6,pitch=4.5)
# an iron bed, seen from its foot: the back rail, and the front that comes over whoever's in it
def bed(n,w,h):
    b=rect(6,0,7,h)+rect(w-13,0,7,h)+f'<circle cx="9.5" cy="5" r="7" class="k"/><circle cx="{w-9.5}" cy="5" r="7" class="k"/>'+rect(6,14,w-12,6)
    for x in range(30,w-20,24): b+=line(f'M{x},18 V{h*.5}',2.6)
    b+=box(16,h*.42,w-32,h*.36,2.4,'p')+line(f'M20,{h*.6} H{w-20}',1.2)
    save(n+'_back',w,h,b,ink=mix(.8),wob=2)
    f=f'<path class="p" d="M8,{h*.10} Q{w*.2},{h*.02} {w*.4},{h*.09} T{w*.8},{h*.07} T{w-8},{h*.10} V{h*.62} H8 Z"/>'+line(f'M8,{h*.10} Q{w*.2},{h*.02} {w*.4},{h*.09} T{w*.8},{h*.07} T{w-8},{h*.10}',2.6)
    for x in range(26,w-20,22): f+=line(f'M{x},{h*.14} V{h*.6}',1)
    for y in range(int(h*.2),int(h*.6),16): f+=line(f'M12,{y} H{w-12}',1)
    f+=rect(4,h*.6,w-8,8)+rect(6,h*.3,8,h*.7)+rect(w-14,h*.3,8,h*.7)+f'<circle cx="10" cy="{h*.3}" r="8" class="k"/><circle cx="{w-10}" cy="{h*.3}" r="8" class="k"/>'
    save(n+'_front',w,h,f,ink=mix(.86),wob=2)
bed('bed_far',470,130); bed('bed_near',330,190)
# one of them, asleep (76 x 40); and awake
a='<path class="p" d="M4,36 C4,16 24,10 46,14 L50,36 Z"/>'+line('M4,36 C4,16 24,10 46,14',2.4)+line('M14,18 q8,8 8,18 M28,13 q8,8 8,22',1.4)+'<circle cx="58" cy="20" r="14" class="p"/>'+line('M58,6 a14,14 0 1 0 .1,0',2.4)
save('infant_asleep',76,40,a+line('M50,20 q3,3 7,0 M61,20 q3,3 7,0 M56,28 h5',1.8)+line('M56,7 q3,-5 7,-3',1.8),wob=1)
save('infant_awake',76,40,a+f'<circle cx="53" cy="18" r="2" class="k"/><circle cx="64" cy="18" r="2" class="k"/><ellipse cx="59" cy="27" rx="5" ry="4.4" class="k"/>'+line('M56,7 q3,-5 7,-3 M30,14 q-2,-12 6,-13 M18,17 q-8,-8 -4,-14',2.4),wob=1)
# the washing: one square, four of them on a line
save('washing',64,60,poly([(4,4),(60,4),(56,54),(8,56)],'p')+line('M4,4 H60 L56,54 L8,56 Z',2)+line('M16,8 q2,20 0,44 M44,8 q-3,20 -1,42',1)+rect(10,0,4,10)+rect(48,0,4,10),ink=mix(.7),wob=1.6)
save('curtain',110,250,poly([(4,0),(104,0),(88,120),(100,244),(10,248),(18,120)],'p')+line('M4,0 H104 L88,120 L100,244 L10,248 L18,120 Z',2)+line('M26,4 q8,110 0,238 M48,4 q4,110 0,238 M72,4 q-6,110 2,236',1.2),ink=mix(.6),wob=2)
# and sitting up against a pillow, face to the front (56 x 64)
sw='<path class="p" d="M10,64 C8,46 18,38 28,38 C38,38 48,46 46,64 Z"/>'+line('M10,64 C8,46 18,38 28,38 C38,38 48,46 46,64 M18,44 q10,8 22,6 M14,54 q12,6 30,2',2)
hd='<circle cx="28" cy="22" r="17" class="p"/>'+line('M28,5 a17,17 0 1 0 .1,0 M28,6 q1,-6 7,-4',2.6)
save('infant_up_asleep',56,64,sw+hd+line('M17,23 q4,4 8,0 M31,23 q4,4 8,0 M25,31 h6',2),wob=1)
save('infant_up_awake',56,64,sw+hd+line('M16,18 l8,3 M40,18 l-8,3',2.2)+'<circle cx="21" cy="24" r="2" class="k"/><circle cx="35" cy="24" r="2" class="k"/><path class="k" d="M20,30 q8,-5 16,0 q-2,9 -8,9 q-6,0 -8,-9 Z"/>'+line('M12,46 q-10,-8 -8,-20 M44,46 q10,-8 8,-20',5),wob=1)
