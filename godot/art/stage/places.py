from lib import *
# Behind the doors on the round. The wall's 1320 wide (20 of it out of sight at each side); what's in the middle, from 446 to 934
# and 226 to 528, is behind what's being said, so whatever there's to see is over that, or at the right, or behind the keeper.
W,H=1320,800; X0=20
def T(b): return f'<g transform="translate({X0},0)">{b}</g>'
PAPER_UNDER=f'<rect width="{W}" height="{H}" class="p"/>'
def wall(name,o,**kw): save('door_'+name,W,H,T('\n'.join(o)),under=PAPER_UNDER,**{**dict(ink=mix(.72),wob=2.6,pitch=4.5),**kw})
def floor(o,y,c=640,step=74,spread=2.3,to=562):
    o.append(f'<path class="p" d="M-20,{y} H1300 V{to-2} H-20 Z"/>'); o.append(line(f'M-20,{y} H1300',3))
    for i in range(-24,44): t=c+i*step; o.append(line(f'M{t},{y} L{c+(t-c)*spread:.0f},{to}',1.6))
    for i in range(60): x=random.randint(0,1280); yy=random.randint(y+8,to-20); o.append(line(f'M{x},{yy} h{random.randint(8,24)}',1.0))
def bottle(x,y,h,k='k'):
    w=h*.3; return rect(round(x-w/2,1),round(y-h*.66,1),round(w,1),round(h*.66,1),k)+rect(round(x-w*.2,1),round(y-h,1),round(w*.4,1),round(h*.4,1),k)+(line(f'M{x-w*.34:.1f},{y-h*.42:.1f} h{w*.68:.1f} M{x-w*.34:.1f},{y-h*.28:.1f} h{w*.68:.1f}',1.2,'cut') if k=='k' else line(f'M{x-w/2:.1f},{y-h*.66:.1f} h{w:.1f} v{h*.66:.1f} h{-w:.1f} Z M{x-w*.2:.1f},{y-h*.66:.1f} v{-h*.34:.1f} h{w*.4:.1f} v{h*.34:.1f}',1.4))
def hat(x,y,kind):
    if kind==0: return f'<path class="k" d="M{x-22},{y} h44 v4 h-44 Z M{x-13},{y} c0,-20 26,-20 26,0 Z"/>'+line(f'M{x-12},{y-3} h24',1.4,'cut')
    if kind==1: return f'<path class="k" d="M{x-17},{y+3} c-2,-18 32,-20 34,-4 l10,4 -1,3 -20,-1 Z"/>'
    return rect(x-12,y-26,24,27)+rect(x-19,y,38,4)+line(f'M{x-12},{y-5} h24',1.6,'cut')

# ---- Kehoe's, on a Sunday: the blinds are down, and there's a street behind them
random.seed(21); o=[]; FL=318
for y in range(74,FL-60,22): # a paper with a stripe in it, and the brown up to where the backs of heads come
    for x in range(-14,1300,34): o.append(line(f'M{x},{y} v11',1.0,extra='opacity=".4"'))
o.append(rect(-20,56,1320,9)); o.append(line('M-20,69 H1300',1.4))
o.append(rect(-20,250,1320,6))
x=-20
while x<1300: o.append(line(f'M{x},{258} V{FL}',1.5)); o.append(line(f'M{x+5},{258} V{FL}',.8)); x+=30
floor(o,FL)
# the two windows. (The slits between the slats are cut out of this: the day's behind them)
for x in (24,218):
    o.append(rect(x,76,172,226)); o.append(rect(x+12,88,148,196,'p')); o.append(rect(x-8,300,188,10)); o.append(line(f'M{x+5},81 h162 v214 h-162 Z',1.4,'cut'))
    for k in range(14): y=90+k*14; o.append(poly([(x+12,y),(x+160,y),(x+160,y+9.6),(x+12,y+9.6)],'g')); o.append(line(f'M{x+12},{y+9.6} h148',1.6))
    o.append(line(f'M{x+44},88 V284 M{x+128},88 V284',1.6)); o.append(line(f'M{x+86},284 v18',2)); o.append(f'<circle cx="{x+86}" cy="305" r="4" class="p"/>')
# the back of the bar: a glass, with the bottles standing before it (they're half of them in the glass)
o.append(rect(440,146,500,150)); o.append(rect(452,156,476,118,'p')); 
for k in range(26): x=random.randint(456,900); y=random.randint(160,210); o.append(line(f'M{x},{y} l{random.randint(8,26)},{-random.randint(6,16)}',1,extra='opacity=".5"'))
o.append(rect(440,226,500,8)); random.seed(4); x=462
while x<924: h=random.choice((44,52,58,48)); o.append(bottle(x,226,h,random.choice('kkkp'))); x+=random.choice((22,25,30))
for x in (440,934): o.append(rect(x-6,142,16,160)); o.append(f'<circle cx="{x+2}" cy="138" r="8" class="k"/>')
# hooks, with thirty hats
o.append(rect(956,92,220,7)); 
for i,x in enumerate(range(970,1172,34)): o.append(line(f'M{x},99 v5 q0,6 7,5',2.4)); o.append(hat(x+4,114,(0,1,0,2,1,0,1)[i]))
o.append(rect(956,142,220,7)); 
for i,x in enumerate(range(970,1172,34)): o.append(line(f'M{x},149 v5 q0,6 7,5',2.4)); o.append(hat(x+4,166,(1,0,0,1,0,2,1)[i]))
wall('kehoe',o)
# a long table, from the side that they're not sitting on
def table(n,w,h):
    b=rect(0,0,w,9)+line(f'M4,4 H{w-4}',1.3,'cut')+rect(8,11,w-16,h*.62,'p')+line(f'M8,11 H{w-8} V{11+h*.62:.0f} H8 Z',2)+line(f'M10,{h*.42:.0f} H{w-10}',1.2)
    for x in range(26,w-20,34): b+=line(f'M{x},{h*.2:.0f} h{random.randint(10,22)}',1)
    for x in (18,w//2-5,w-30): b+=rect(x,11+h*.62,11,h-11-h*.62)
    save(n,w,h,b,ink=mix(.9),wob=1.8)
table('table_long',520,96)
save('spoon',34,10,'<ellipse cx="8" cy="5" rx="7" ry="3.6" class="p"/>'+line('M8,1.4 a7,3.6 0 1 0 .1,0 M15,5 H32',1.8),wob=.5)

# ---- the Dispensary: a long room, with a window at one end
random.seed(33); o=[]; V=(1118,176)
def to(x,y,t): return x+(V[0]-x)*t,y+(V[1]-y)*t
E=(1040,92,1196,250)   # the end of it
o.append(line(f'M-20,{to(-20,40,0)[1]} L{E[0]},{E[1]} H{E[2]} L1300,20',2.6)); o.append(line(f'M{E[0]},{E[1]} V{E[3]} H{E[2]} V{E[1]}',2.6))
# boards, going away from you down the wall, and coming back up the other
for k in range(15):
    y=60+k*34; e=E[1]+(E[3]-E[1])*(k+.5)/15; o.append(line(f'M-20,{y} L{E[0]},{e:.0f}',1.1,extra='opacity=".55"'))
    y=30+k*40; o.append(line(f'M1300,{y} L{E[2]},{e:.0f}',1.1,extra='opacity=".55"'))
for k in range(9): x=1040-1060*(1-(1-k/9)**1.9)
for x in (-6,196,374,528,662,778,876,958): t=(x+20)/(1040+20); o.append(line(f'M{x},{40+t*52:.0f} V{562-t*312:.0f}',1.2,extra='opacity=".5"'))
o.append(f'<path class="p" d="M-20,562 L{E[0]},{E[3]} H{E[2]} L1300,440 V562 Z"/>'); o.append(line(f'M-20,562 L{E[0]},{E[3]} H{E[2]} L1300,440',3))
for k in range(-16,24): x=E[0]+(k+.5)*13; o.append(line(f'M{x},{E[3]} L{V[0]+(x-V[0])*(562-V[1])/(E[3]-V[1]):.0f},562',1.2)) if E[0]<x<E[2] else None
# the window: the only one
wx,wy,ww,wh=1078,104,80,116
o.append(rect(wx-7,wy-7,ww+14,wh+14)); o.append(rect(wx,wy,ww,wh,'p')); o.append(rect(wx+ww/2-2,wy,4,wh)); 
for k in (1,2): o.append(rect(wx,wy+wh*k/3-1.5,ww,3))
o.append(rect(wx-12,wy+wh+6,ww+24,5))
# on the near wall: the cupboard, what you're to do with your throat, and a basin
o.append(rect(20,84,176,196)); o.append(rect(29,93,158,178,'p')); 
for y in (150,208,262): o.append(rect(29,y,158,6))
random.seed(8)
for y in (150,208,262):
    x=42
    while x<180: h=random.choice((28,36,42,33)); o.append(bottle(x,y,h,random.choice('kkp'))); x+=random.choice((18,21,25))
o.append(line('M108,93 V271',3)); 
o.append(rect(236,96,130,166,'p')); o.append(line('M236,96 h130 v166 h-130 Z',2.4)); o.append(rect(228,90,146,8)); o.append(rect(228,260,146,8))
o.append('<path class="k" d="M262,132 q40,-30 78,0 q10,40 -10,62 q-28,20 -56,0 q-22,-22 -12,-62 Z"/><path class="p" d="M272,140 q30,-20 58,0 l-4,10 q-24,-12 -50,0 Z"/><path class="p" d="M281,186 q20,-34 40,0 q-20,16 -40,0 Z"/>'); o.append(line('M301,152 v14',4,'cut'))
for y in (216,226,236,246): o.append(line(f'M250,{y} h{random.randint(70,100)}',1.8))
wall('dispensary',o)
# a bench with a back to it, from in front
def bench(n,w,h):
    b=rect(0,0,w,8)+line(f'M4,3.5 H{w-4}',1.2,'cut')+rect(6,10,w-12,h-20,'p')+line(f'M6,10 H{w-6} V{h-10} H6 Z',2)+line(f'M8,{h*.45:.0f} H{w-8}',1.4)
    for x in range(40,w-10,66): b+=line(f'M{x},10 V{h-10}',1.6)
    for x in range(16,w-20,60): b+=line(f'M{x},{h*.28:.0f} h{random.randint(12,30)} M{x+14},{h*.62:.0f} h{random.randint(12,30)}',.9)
    save(n,w,h,b,ink=mix(.86),wob=1.8)
bench('bench_long',560,56)
# where she gives it them: the table, the book, the bottles
b=rect(0,60,170,10)+line('M4,64 H166',1.3,'cut')+rect(8,72,154,50,'p')+line('M8,72 H162 V122 H8 Z',2)+rect(14,122,10,78)+rect(146,122,10,78)+poly([(20,60),(26,46),(74,42),(80,56),(78,60)],'p')+line('M20,60 L26,46 L74,42 L80,56 L78,60 Z M50,44 L52,60',2)+line('M31,50 l14,-2 M30,54 l15,-1 M56,48 l14,-1 M57,52 l15,-1',1.3)
save('dispensary_table',170,200,b,ink=mix(.95),wob=1.8)
# a spoon, on a chain
c=''.join(f'<ellipse cx="12" cy="{8+k*9}" rx="{3.6 if k%2 else 1.8}" ry="5" fill="none" class="ln" stroke-width="1.8"/>' for k in range(12))
save('spoon_chain',24,176,c+line('M12,112 V146',3.4)+'<ellipse cx="12" cy="158" rx="8" ry="13" class="p"/>'+line('M12,145 a8,13 0 1 0 .1,0',2.4)+line('M9,152 q-2,6 1,12',1.4),wob=.8)

# ---- Harcourt's, by gaslight: as long as a street, and polished
random.seed(44); o=[]; V=(1110,196); E=(1052,140,1168,238)
o.append(line(f'M-20,28 L{E[0]},{E[1]} H{E[2]} L1300,40 M{E[0]},{E[1]} V{E[3]} H{E[2]} V{E[1]}',2.6))
o.append(f'<path class="p" d="M-20,562 L{E[0]},{E[3]} H{E[2]} L1300,372 V562 Z"/>')
# the ceiling, in panels; and the floor in squares
for k in range(9): x=-20+k*165; o.append(line(f'M{x},56 L{E[0]+(E[2]-E[0])*k/8:.0f},{E[1]}',1,extra='opacity=".5"'))
for t in (0,.3,.52,.68,.79,.87,.93): y=E[3]+(562-E[3])*(1-t); o.append(line(f'M{E[0]-(E[0]+20)*(1-t):.0f},{y:.0f} H1300',1.1,extra='opacity=".6"'))
for k in range(-8,16): x=E[0]+(E[2]-E[0])*k/7; o.append(line(f'M{x:.0f},{E[3]} L{V[0]+(x-V[0])*(562-V[1])/(E[3]-V[1]):.0f},562',1.1,extra='opacity=".6"')) if 0<=k<=7 else None
# the shelves, down the long wall: boxes, bolts of ribbon, gloves in drawers
def sh(x,y,t0=0): t=(x+20)/(E[0]+20); top=28+(E[1]-28)*t; bot=562+(E[3]-562)*t; return top+(bot-top)*y
cols=[-20,96,204,304,396,480,556,626,690,748,802,850,894,934,970,1002,1030,1052]
for k in range(5):
    v=.14+k*.155; o.append(line(f'M-20,{sh(-20,v):.0f} L{E[0]},{sh(E[0],v):.0f}',4-.0))
for i in range(len(cols)-1):
    a,b=cols[i],cols[i+1]; o.append(line(f'M{b},{sh(b,.10):.0f} V{sh(b,.80):.0f}',max(1,4-i*.2)))
    for k in range(4):
        v0,v1=.14+k*.155,.14+(k+1)*.155; kind=(i*3+k*5+random.randint(0,1))%4; n=3 if i<8 else 2
        for j in range(n):
            u0=a+(b-a)*(j+.12)/n; u1=a+(b-a)*(j+.88)/n; h=random.uniform(.5,.8)
            q=[(u0,sh(u0,v1)-2),(u1,sh(u1,v1)-2),(u1,sh(u1,v1-(v1-v0)*h)),(u0,sh(u0,v1-(v1-v0)*h))]
            if kind==0: o.append(poly(q,'g'))
            elif kind==1: o.append(poly(q,'p')); o.append(line('M'+' L'.join(f'{x:.0f},{y:.0f}' for x,y in q)+' Z',1.4))
            elif kind==2:
                cx=(u0+u1)/2; cy=sh(cx,v1)-2-(u1-u0)*.42; r=(u1-u0)*.42; o.append(f'<circle cx="{cx:.0f}" cy="{cy:.0f}" r="{r:.0f}" class="k"/><circle cx="{cx:.0f}" cy="{cy:.0f}" r="{r*.35:.0f}" class="p"/>')
            else: o.append(poly(q,'k'))
# the seats, all along the other wall: twenty, and there's nobody on them
o.append(poly([(E[2],E[1]),(1300,40),(1300,372),(E[2],E[3])],'p')); o.append(line(f'M{E[2]},{E[1]} L1300,40 M{E[2]},{E[3]} L1300,372',2.6))
for k in range(1,8): o.append(line(f'M{E[2]},{E[1]+(E[3]-E[1])*k/8:.0f} L1300,{40+332*k/8:.0f}',1,extra='opacity=".45"'))
# the far end: an arch, and a clock over it
o.append(f'<path class="k" d="M1084,238 V188 q26,-26 52,0 V238 Z"/><circle cx="1110" cy="156" r="11" class="k"/><circle cx="1110" cy="156" r="8" class="p"/>'); o.append(line('M1110,156 v-6 M1110,156 h-4',1.4))
wall('store',o,ink=mix(.66))
# one of the seats; a gas lamp, on its pipe; what the money goes about in
save('seat',54,88,'<path class="k" d="M6,34 h42 v7 h-42 Z M10,41 h5 l-4,46 h-5 Z M39,41 h5 l4,46 h-5 Z"/>'+rect(12,62,30,4)+'<path class="p" d="M8,4 q19,-6 38,0 l-3,28 h-32 Z"/>'+line('M8,4 q19,-6 38,0 l-3,28 h-32 Z M20,3 v28 M34,3 v28',2)+line('M9,37 h36',1.2,'cut'),ink=mix(.8),wob=1.2)
save('gas_lamp',70,96,rect(33,0,4,34)+poly([(12,58),(58,58),(46,30),(24,30)])+line('M18,55 H52',1.3,'cut')+'<path class="p" d="M20,58 h30 l-4,24 q-11,8 -22,0 Z"/>'+line('M20,58 l4,24 q11,8 22,0 l4,-24',2.2)+line('M35,64 q-6,8 0,14 q6,-6 0,-14',2)+rect(30,86,10,4),ink=mix(.9),wob=1.2)
save('cash_ball',30,34,line('M15,0 V10',2)+'<circle cx="15" cy="20" r="11" class="k"/>'+line('M5,20 H25 M8,15 q7,-5 12,-1',1.6,'cut'),wob=.8)
# the case at the front of the shop: gloves, with nobody's hands in them
random.seed(6); b=rect(0,0,560,10)+line('M6,4.5 H554',1.4,'cut')+rect(0,10,560,150,'p')+line('M4,10 V160 H556 V10 M188,10 V160 M372,10 V160',3.4)+line('M20,150 L70,22 M34,150 L84,22 M214,150 L250,40 M400,150 L446,26',1,extra='opacity=".5"')
def glove(x,y,s=1): return f'<path class="p" d="M{x},{y} v-{34*s} q3,-4 6,0 l1,-12 q4,-3 6,1 l2,-3 q4,-2 6,2 l0,4 q5,-2 6,3 l-1,{39*s} Z"/>'+line(f'M{x},{y} v-{34*s} q3,-4 6,0 l1,-12 q4,-3 6,1 l2,-3 q4,-2 6,2 l0,4 q5,-2 6,3 l-1,{39*s} Z M{x},{y-9} h26',1.8)
for i,x in enumerate(range(26,540,62)): b+=glove(x,146) if i%3 else f'<path class="k" d="M{x-4},146 q22,-60 44,0 Z"/>'
save('glass_case',560,164,b,ink=mix(.92),wob=1.6)
# and at the back, where they have their dinner: a passage, with a gas ring
random.seed(45); o=[]; FL=356
for j,y in enumerate(range(66,FL,17)):
    for x in range(-20-(j%2)*22,1300,44):
        if random.random()<.72: o.append(line(f'M{x},{y} h40',1,extra='opacity=".55"'))
        if random.random()<.4: o.append(line(f'M{x},{y} v15',1,extra='opacity=".55"'))
        if random.random()<.06: o.append(rect(x+2,y+2,38,13,'g'))
floor(o,FL,step=66)
o.append(rect(-20,FL-12,1320,12))
o.append(rect(960,96,326,8)); 
for i,x in enumerate(range(980,1290,44)): o.append(line(f'M{x},104 v6 q0,7 9,6',2.6)); o.append(hat(x+5,124,1) if i%2 else f'<path class="k" d="M{x-8},114 q14,-10 26,0 l8,58 h-42 Z"/>'+line(f'M{x+2},118 v50 M{x+12},118 v50',1.2,'cut'))
o.append(rect(40,84,150,196)); o.append(rect(50,94,130,176,'p')); o.append(line('M50,94 h130 M115,94 v176 M50,182 h130',3)); o.append(line('M60,170 l40,-60 M126,258 l40,-60',1.2)); o.append(rect(30,280,170,9))
o.append(line('M330,-10 V250 H400',5)); o.append(rect(372,246,66,8)); o.append(rect(386,238,38,9)); 
o.append(f'<circle cx="640" cy="110" r="26" class="k"/><circle cx="640" cy="110" r="20" class="p"/>')
wall('store_back',o)
bench('bench_dinner',620,64)

# ---- the car barn, at a quarter past four
random.seed(55); o=[]; FL=338
for x in range(-20,1300,38): o.append(line(f'M{x},150 V{FL}',1.4,extra='opacity=".6"')); o.append(line(f'M{x+3},{random.randint(160,240)} v{random.randint(20,80)}',.8,extra='opacity=".6"'))
# the roof, and what holds it up
o.append(rect(-20,146,1320,11)); 
for x in range(-40,1300,220):
    o.append(poly([(x,150),(x+110,60),(x+124,60),(x+16,150)])); o.append(poly([(x+230,150),(x+120,60),(x+106,60),(x+214,150)])); o.append(rect(x+108,60,10,90)); o.append(line(f'M{x+112},104 L{x+60},146 M{x+112},104 L{x+168},146',4))
    o.append(line(f'M{x+18},146 L{x+112},66',1.2,'cut'))
o.append(rect(-20,56,1320,8))
floor(o,FL,step=90)
for i in range(190): x=random.randint(-10,1290); y=random.randint(FL+4,548); o.append(line(f'M{x},{y} l{random.randint(-16,18)},{random.randint(-5,6)}',1.2))
# rails, for the cars
o.append(line(f'M380,{FL} L180,562 M470,{FL} L330,562',4)); 
# harness, on its pegs
for x in (24,82,392): o.append(line(f'M{x},176 v7 q0,6 8,5',3)); o.append(line(f'M{x+4},186 c-26,30 -20,74 4,76 c24,-2 30,-46 4,-76 M{x-6},236 l-8,40 M{x+16},238 l6,46',4)); o.append(line(f'M{x+4},196 c-14,24 -12,50 2,54 c14,-4 16,-30 2,-54',2.4))
wall('cars',o)
# a stall, from in front: posts, and a half door; the horse is another piece
def stall(n,w,h):
    b=rect(0,0,12,h)+rect(w-12,0,12,h)+rect(0,0,w,10)+line('M5,8 V%d M%d,8 V%d'%(h-6,w-7,h-6),1.3,'cut')+rect(10,h*.5,w-20,h*.5-4,'p')+line(f'M12,{h*.5} H{w-12} V{h-4} H12 Z',2.6)
    for x in range(30,w-14,20): b+=line(f'M{x},{h*.5+4} V{h-8}',1.4)
    b+=line(f'M14,{h-10} L{w-14},{h*.5+8}',7)+line(f'M14,{h-10} L{w-14},{h*.5+8}',1.2,'cut')
    save(n,w,h,b,ink=mix(.88),wob=1.8)
stall('stall',168,236)
save('stall_dark',168,130,rect(4,4,160,122,'g')+rect(4,4,160,40),ink=mix(.7),wob=1.6)
# the horse's head and neck; and an ear, which has its own ideas
hh='<path class="k" d="M58,150 C44,112 50,74 66,46 C76,28 96,18 110,24 L116,34 C126,48 140,78 148,96 C152,108 144,118 132,114 L122,106 C112,102 104,96 98,90 C96,112 104,132 112,150 Z"/>'
hh+=line('M66,48 C52,78 50,112 60,146 M72,52 C62,82 62,112 70,146',2,'cut')+'<circle cx="104" cy="50" r="4.4" class="p"/><circle cx="105" cy="51" r="2" class="k"/>'+line('M141,102 l4,3 M96,40 q9,-4 16,2 M100,88 l24,16 M112,30 L128,100',1.8,'cut')
save('horse_head',160,150,hh,wob=1.6)
save('horse_ear',20,34,'<path class="k" d="M4,32 C2,16 8,4 13,1 C18,12 18,24 15,33 Z"/>'+line('M9,28 q-1,-12 4,-20',1.4,'cut'),wob=.8)
# one that's lying down in the straw, and won't touch it
l='<path class="k" d="M20,92 C10,66 40,48 84,50 C130,46 170,50 196,62 C206,44 216,28 232,20 L238,8 L246,20 C258,26 268,44 278,60 C280,68 272,74 264,70 L246,60 C244,78 236,92 214,98 C150,108 60,108 20,92 Z"/>'+line('M30,84 C60,70 100,76 124,96 M196,66 C200,80 194,92 184,98 M232,24 C222,40 214,56 212,72 M60,60 q30,-6 60,0',2,'cut')+line('M248,34 q4,3 8,1',2.4,'cut')+line('M60,98 q20,14 50,6 M150,102 q26,10 50,-4',7)+line('M22,88 q-16,4 -14,20',5)
save('horse_down',290,118,l,wob=1.8)
# the tin bath
t='<path class="k" d="M10,16 h300 l-22,84 h-256 Z"/><path class="p" d="M18,24 h284 l-19,68 h-246 Z"/>'+line('M40,34 L52,86 M90,30 v58 M160,30 v60 M230,30 v58 M280,34 l-12,52',1.4)+line('M34,56 H288 M40,70 H282',1,extra='opacity=".6"')+'<ellipse cx="160" cy="15" rx="156" ry="11" class="k"/><ellipse cx="160" cy="15" rx="146" ry="7" class="g"/>'+line('M2,26 q-6,18 14,18 M318,26 q6,18 -14,18',4)
save('tin_bath',320,104,t,ink=mix(.95),wob=1.6)
# the straw they sleep on
random.seed(9); s=''
for i in range(170): x=random.gauss(200,86); y=46+random.gauss(0,12)+abs(x-200)*.06; s+=line(f'M{x:.0f},{y:.0f} l{random.randint(-22,22)},{random.randint(-10,10)}',1.7)
save('straw',400,90,s,ink=mix(.9),wob=1)
# the car with the tarpaulin on it; and the corner that lifts
c='<path class="p" d="M16,60 C20,24 60,12 110,20 C190,8 280,14 330,24 C360,30 366,60 364,96 L372,190 C330,200 300,184 260,196 C200,186 150,200 100,190 C70,198 40,190 8,194 L14,120 Z"/>'+line('M16,60 C20,24 60,12 110,20 C190,8 280,14 330,24 C360,30 366,60 364,96 L372,190 C330,200 300,184 260,196 C200,186 150,200 100,190 C70,198 40,190 8,194 L14,120 Z',3)
c+=line('M40,50 C60,90 44,140 52,188 M104,24 C96,80 116,130 104,188 M170,18 C178,70 160,130 176,190 M240,18 C232,80 252,120 246,190 M304,22 C316,80 300,130 318,188 M20,104 C120,120 260,92 366,112',1.7)+line('M12,150 C120,142 250,168 368,146',4)+line('M12,150 C120,142 250,168 368,146',1.3,'cut')
for x in (84,292): c+=f'<circle cx="{x}" cy="206" r="24" class="k"/><circle cx="{x}" cy="206" r="16" class="p"/>'+line(f'M{x-16},206 h32 M{x},190 v32 M{x-11},195 l22,22 M{x+11},195 l-22,22',2)
save('car_covered',384,232,c,ink=mix(.9),wob=2)
save('tarp_corner',92,70,'<path class="p" d="M0,4 C30,0 60,8 90,2 L84,62 C56,50 30,70 6,56 Z"/>'+line('M0,4 C30,0 60,8 90,2 L84,62 C56,50 30,70 6,56 Z M26,6 q8,28 2,52 M58,6 q-4,28 2,48',2.2),ink=mix(.9),wob=1.6)

# ---- Weiss's: there's nowhere to stand that hasn't something on it
random.seed(66); o=[]; FL=404
for y,h in ((66,2),):
    pass
for k,y in enumerate((138,204,270,336)):
    o.append(rect(-20,y,1192,7)); o.append(line(f'M-16,{y+3} H1168',1.2,'cut'))
    x=-14
    while x<1160:
        kind=random.randint(0,6); 
        if kind in (0,1):  # tins
            n=random.randint(2,4); w=random.choice((20,24)); h=random.choice((34,42,48))
            for i in range(n):
                xx=x+i*(w+2); o.append(rect(xx,y-h,w,h,'p')); o.append(line(f'M{xx},{y-h} h{w} v{h} h-{w} Z M{xx},{y-h+5} h{w}',1.5)); o.append(rect(xx,round(y-h*.66,1),w,round(h*.34,1),'k' if kind else 'g'))
            x+=n*(w+2)+8
        elif kind==2: w=44; o.append(rect(x,y-46,w,46)); o.append(rect(x+5,y-38,w-10,20,'p')); o.append(line(f'M{x+9},{y-32} h24 M{x+9},{y-26} h18',1.5)); x+=w+7
        elif kind==3: # a pyramid of soap
            for r in range(4):
                for c in range(4-r): xx=x+c*17+r*8.5; yy=y-11-r*11.5; o.append(rect(round(xx,1),round(yy,1),15,10,'p')); o.append(line(f'M{xx:.1f},{yy:.1f} h15 v10 h-15 Z M{xx+4:.1f},{yy+5:.1f} h7',1.3))
            x+=76
        elif kind==4: # jars
            for i in range(2): xx=x+i*32; o.append(f'<path class="p" d="M{xx},{y} v-32 q2,-8 8,-9 h12 q6,1 8,9 v32 Z"/>'); o.append(line(f'M{xx},{y} v-32 q2,-8 8,-9 h12 q6,1 8,9 v32 Z',1.7)); o.append(rect(xx+6,y-47,16,7)); [o.append(f'<circle cx="{xx+6+(j%3)*8}" cy="{y-6-(j//3)*8}" r="3.4" class="k"/>') for j in range(9)]
            x+=72
        else: # loaves
            for i in range(3): xx=x+i*25; o.append(f'<path class="p" d="M{xx},{y} q-3,-22 11,-22 q15,0 12,22 Z"/>'); o.append(line(f'M{xx},{y} q-3,-22 11,-22 q15,0 12,22 Z M{xx+6},{y-17} l5,6 M{xx+12},{y-18} l5,6',1.6))
            x+=84
for x in (-20,232,470,708,946,1166): o.append(rect(x,72,9,FL-72))
o.append(rect(-20,64,1320,8))
# the way through to the back, where they live
o.append(rect(1172,96,120,FL-90)); o.append(rect(1184,108,100,FL-104,'g'))
floor(o,FL,step=70)
wall('weiss',o,ink=mix(.66))
save('broom',40,150,rect(17,0,6,84)+'<path class="p" d="M12,80 h16 l10,64 q-18,8 -36,0 Z"/>'+line('M12,80 h16 l10,64 q-18,8 -36,0 Z M12,96 H29 M10,104 H30 M14,108 L8,142 M20,108 V146 M26,108 l6,34',2),ink=mix(.9),wob=1.2)
save('ham',44,96,line('M22,0 V22',3)+'<path class="k" d="M18,20 h8 c2,12 16,22 16,46 c0,18 -10,28 -20,28 c-12,0 -20,-10 -20,-28 c0,-24 14,-34 16,-46 Z"/>'+line('M12,60 q10,8 22,0 M10,72 q12,8 26,0',1.6,'cut'),wob=1.2)
save('bucket',60,58,'<path class="p" d="M6,16 h48 l-7,40 h-34 Z"/>'+line('M6,16 h48 l-7,40 h-34 Z M9,30 h43 M6,16 q24,-28 48,0',2.4),ink=mix(.9),wob=1.2)
random.seed(3); b=rect(0,30,470,12)+line('M6,35 H464',1.4,'cut')+rect(6,42,458,110,'p')+line('M6,42 V152 H464 V42 M120,42 V152 M236,42 V152 M350,42 V152',2.6)
for x in (16,132,248,362): b+=line(f'M{x},58 h88 M{x},76 h70 M{x},94 h84',1)
b+='<path class="k" d="M26,30 h52 v-6 h-52 Z M34,24 h36 l-6,-12 h-24 Z M20,12 h64 v-4 h-64 Z"/>'+rect(380,4,60,26,'p')+line('M380,4 h60 v26 h-60 Z M386,10 h40 M386,16 h34 M386,22 h44',1.8)
save('grocer_counter',470,152,b,ink=mix(.95),wob=1.6)

# ---- Castle Garden, on the Thursday: a ship, some planks, and a good deal of white where they've been told that the city is
random.seed(77); o=[]; FL=430
o.append(f'<path class="p" d="M-20,{FL} H1300 V560 H-20 Z"/>'); o.append(rect(-20,FL-6,1320,12)); o.append(line(f'M-20,{FL} H1300',1.4,'cut'))
for y in (452,480,514): o.append(line(f'M-20,{y} H1300',1.8))
for i in range(60): x=random.randint(-10,1290); y=random.choice((441,466,497,530)); o.append(line(f'M{x},{y-9} v{random.choice((20,24,28))}',1.2)); o.append(line(f'M{x+20},{y} h{random.randint(8,30)}',1))
for i in range(22): x=random.randint(-10,680); y=FL-10-random.randint(0,40); o.append(line(f'M{x},{y} q8,-5 16,0 t16,0',1.2,extra='opacity=".5"'))
for x in (60,330): o.append(rect(x,FL-30,26,36)); o.append(rect(x-5,FL-36,36,9)); o.append(line(f'M{x+4},{FL-20} h18',1.4,'cut')); 
o.append(line(f'M86,{FL-14} q120,34 246,0 M356,{FL-18} C480,{FL+10} 600,{FL-120} 706,{FL-210}',4))
wall('ship',o)
# her side: she goes up and down with the river, so she's a piece by herself (640 x 440)
random.seed(78); b='<path class="k" d="M0,64 C30,58 60,56 100,56 H640 V440 H86 C40,330 14,190 0,64 Z"/>'
for y in (92,150,214,284,356): b+=line(f'M{10+(y-64)*.25:.0f},{y} H640',1.4,'cut')
for x in range(110,640,24): b+=''.join(line(f'M{x+(y%7)},{y+4} v3',2,'cut') for y in (92,150,214,284))
for x in range(140,640,86): b+=f'<circle cx="{x}" cy="182" r="17" class="p"/><circle cx="{x}" cy="182" r="11" class="k"/>'+line(f'M{x-6},176 l7,7',2,'cut')
b+=rect(96,20,544,6)+''.join(rect(x,20,5,38) for x in range(100,640,42))+line('M100,38 H640',3)+rect(250,-10,8,70)+line('M30,60 q10,30 30,40',3,'cut')
save('ship_side',640,440,b,ink=mix(.9),wob=2.4)
g=poly([(0,268),(330,0),(352,8),(24,286)],'p')+line('M0,268 L330,0 L352,8 L24,286 Z',3)
for k in range(1,17): t=k/17; g+=line(f'M{330*(1-t):.0f},{268*t:.0f} l23,{9+t*9:.0f}',2.4)
g+=line('M30,236 L322,-2 M14,262 V226 M100,196 V152 M190,122 V80 M280,50 V8 M14,228 L280,10',3)
save('gangway',356,290,g,ink=mix(.95),wob=1.8)
save('bed_roll',86,56,'<path class="p" d="M12,8 h58 q14,20 0,42 h-58 q-14,-20 0,-42 Z"/>'+line('M12,8 h58 q14,20 0,42 h-58 q-14,-20 0,-42 Z M12,8 q14,20 0,42 M28,8 q10,20 0,42 M58,8 q12,20 0,42 M18,20 h50 M20,34 h50',2.4),wob=1.4)
save('box_trunk',96,62,rect(0,8,96,54)+rect(5,14,86,42,'p')+rect(0,24,96,6)+rect(18,8,7,54)+rect(70,8,7,54)+rect(42,20,12,14)+line('M40,8 q8,-10 16,0',3)+line('M20,12 v46 M72,12 v46',1.2,'cut'),ink=mix(.95),wob=1.4)
