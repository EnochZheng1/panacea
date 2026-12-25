from lib import *
# The ward, as a pigeon has it: the map of the round, house by house, and whatever goes about on it.
W,H=792,718
random.seed(1886)
LAND=[(70,0),(1000,0),(1000,540),(930,690),(740,800),(520,880),(350,965),(230,950),(130,740),(80,420)]
def S(x,y): return (x/1000*W,y/1000*H)
def P(a,b): return S(92*a+9*b-40, 84*b-9*a+40)
def inside(x,y):
    c=False
    for i in range(len(LAND)):
        (x1,y1),(x2,y2)=LAND[i-1],LAND[i]
        if (y1>y)!=(y2>y) and x<(x2-x1)*(y-y1)/(y2-y1)+x1: c=not c
    return c
def U(px,py): return px/W*1000,py/H*1000
o=[]; lit=[]
land=[S(*p) for p in LAND]
o.append(poly(land,'p'))
# wharves, along both rivers
for (a,b),step in ((((130,740),(230,950)),34),(((80,420),(130,740)),46),(((70,0),(80,420)),52),(((350,965),(520,880)),40),(((520,880),(740,800)),36),(((740,800),(930,690)),34),(((930,690),(1000,540)),40)):
    (x1,y1),(x2,y2)=S(*a),S(*b); n=math.hypot(x2-x1,y2-y1); ux,uy=(x2-x1)/n,(y2-y1)/n
    nx,ny=-uy,ux
    if inside(*U((x1+x2)/2+nx*6,(y1+y2)/2+ny*6)): nx,ny=-nx,-ny
    t=step*.6
    while t<n-8:
        l=random.choice((14,20,26,17)); w=random.choice((6,8,9)); x,y=x1+ux*t,y1+uy*t
        q=[(x,y),(x+ux*w,y+uy*w),(x+ux*w+nx*l,y+uy*w+ny*l),(x+nx*l,y+ny*l)]
        o.append(poly(q,'p')); o.append(line('M'+' L'.join(f'{a:.1f},{b:.1f}' for a,b in q)+' Z',1.5))
        if random.random()<.45:
            mx,my=x+nx*l*.7-ux*5,y+ny*l*.7-uy*5
            o.append(line(f'M{mx-5:.1f},{my:.1f} h11 l-2,3 h-7 Z M{mx-1:.1f},{my:.1f} v-12 M{mx+3:.1f},{my:.1f} v-9 M{mx-4:.1f},{my-8:.1f} h7 M{mx-3:.1f},{my-5:.1f} h7',1.1))
        t+=step*random.uniform(.8,1.3)
def house(p,q,h,deep):
    """One front, from p to q along the street, so high; and its roof going back."""
    (x1,y1),(x2,y2)=p,q; w=x2-x1
    o.append(poly([(x1,y1-h),(x2,y2-h),(x2+1.4,y2-h-deep),(x1+1.4,y1-h-deep)],random.choice(('p','p','g'))))
    o.append(line(f'M{x1:.1f},{y1-h:.1f} L{x1+1.4:.1f},{y1-h-deep:.1f} L{x2+1.4:.1f},{y2-h-deep:.1f} L{x2:.1f},{y2-h:.1f}',.8))
    o.append(poly([(x1,y1),(x2,y2),(x2,y2-h),(x1,y1-h)],'p'))
    o.append(line(f'M{x1:.1f},{y1:.1f} V{y1-h:.1f} L{x2:.1f},{y2-h:.1f} V{y2:.1f} Z',.9)); o.append(line(f'M{x1:.1f},{y1-h:.1f} L{x2:.1f},{y2-h:.1f}',1.7))
    cols=max(1,int(w/4.6)); rows=max(1,int((h-2)/5))
    for c in range(cols):
        for r in range(rows):
            x=x1+(c+.5)*w/cols-1.1; y=y1+(y2-y1)*(c+.5)/cols-h+2.6+r*4.8
            o.append(rect(round(x,1),round(y,1),2.2,2.8))
            if random.random()<.34: lit.append((x,y))
    if random.random()<.34: o.append(rect(round(x1+w*.6,1),round(y1-h-deep-3,1),2.6,5))
def tree(x,y,s=1): o.append(f'<circle cx="{x}" cy="{y}" r="{4.4*s}" class="g"/>'); o.append(line(f'M{x-4*s},{y} a{4*s},{4*s} 0 1 1 {8*s},0 M{x},{y+4*s} v{3*s}',1.1))
PARKS={(3,9),(8,1),(9,6)}
CHURCH={(2,8),(9,5)}
blocks=[]
for j in range(-2,13):
    for i in range(-2,13):
        c=[(i+.07,j+.09),(i+.93,j+.09),(i+.93,j+.91),(i+.07,j+.91)]
        # (the ward goes on, at the top and at the right: only the rivers stop it)
        if any(not inside(min(999,U(*P(*p))[0]),max(1,U(*P(*p))[1])) for p in c) or U(*P(i+.5,j+.5))[0]>1040 or U(*P(i+.5,j+.5))[1]<-50: continue
        blocks.append((i,j))
for (i,j) in blocks:
    q=[P(i+u,j+v) for u,v in ((.08,.1),(.92,.1),(.92,.92),(.08,.92))]
    o.append(line('M'+' L'.join(f'{x:.1f},{y:.1f}' for x,y in q)+' Z',.7,extra='opacity=".6"'))
    if (i,j) in PARKS:
        for _ in range(15): x,y=P(i+random.uniform(.16,.86),j+random.uniform(.2,.84)); tree(round(x,1),round(y,1),random.uniform(.8,1.2))
        continue
    for v,deep in ((.44,9),(.9,11)):
        if P(i+.5,j+v)[1]<6: continue
        u=.1
        while u<.86:
            w=random.uniform(.1,.19); w=min(w,.92-u)
            if w<.07: break
            house(P(i+u,j+v),P(i+u+w-.006,j+v),random.choice((8.5,11,13.5,13.5,16)),deep*random.uniform(.6,1))
            u+=w
    if (i,j) in CHURCH:
        x,y=P(i+.5,j+.72); o.append(rect(round(x-9,1),round(y-15,1),18,20,'p')); o.append(line(f'M{x-9:.1f},{y+5:.1f} v-20 h18 v20 Z M{x-9:.1f},{y-15:.1f} L{x:.1f},{y-23:.1f} L{x+9:.1f},{y-15:.1f}',1.3)); o.append(poly([(x-4,y-14),(x,y-46),(x+4,y-14)],'k')); o.append(line(f'M{x:.1f},{y-52:.1f} v8 M{x-2.6:.1f},{y-49:.1f} h5.2',1.3)); o.append(rect(round(x-2.4,1),round(y-4,1),4.8,9))
# the elevated, along the second street
a0,a1=P(1.35,2),P(12,2)
n=int((a1[0]-a0[0])/11)
for k in range(n): x=a0[0]+(a1[0]-a0[0])*k/n; y=a0[1]+(a1[1]-a0[1])*k/n; o.append(line(f'M{x:.1f},{y-3:.1f} v10',1.2))
o.append(line(f'M{a0[0]:.1f},{a0[1]-4:.1f} L{a1[0]:.1f},{a1[1]-4:.1f} M{a0[0]:.1f},{a0[1]-1:.1f} L{a1[0]:.1f},{a1[1]-1:.1f}',1.5))
# the shore
o.append(line('M'+' L'.join(f'{x:.1f},{y:.1f}' for x,y in [land[0]]+land[:1:-1]+[S(1000,540)]),2.8))
# Castle Garden, round as a cheese
x,y=S(196,868); o.append(f'<ellipse cx="{x}" cy="{y}" rx="21" ry="15" class="p"/>'); o.append(line(f'M{x-21},{y} a21,15 0 0 1 42,0 v9 a21,15 0 0 1 -42,0 Z M{x-21},{y} a21,15 0 0 0 42,0 M{x},{y-15} v-13 h9 l-3,3 3,3 h-9',1.8))
for k in range(7): o.append(rect(round(x-17+k*5.4,1),round(y+9+(5 if 1<k<5 else 1),1),2,4))
# the bridge, three years old
x1,y1=S(752,792); x2,y2=S(1006,868)
o.append(poly([(x1,y1-3),(x2,y2-3),(x2,y2+3),(x1,y1+3)],'p')); o.append(line(f'M{x1:.1f},{y1-3:.1f} L{x2:.1f},{y2-3:.1f} M{x1:.1f},{y1+3:.1f} L{x2:.1f},{y2+3:.1f}',1.8))
def on(t): return x1+(x2-x1)*t,y1+(y2-y1)*t
ts=[on(.3),on(.84)]
for tx,ty in ts:
    o.append(rect(round(tx-6,1),round(ty-33,1),12,46)); o.append(line(f'M{tx-2.6:.1f},{ty-5:.1f} v-16 l1.6,-4 l1.6,4 v16 M{tx+1:.1f},{ty-5:.1f} v-16 l1.4,-4 l1.4,4 v16',1.6,'cut'))
def cable(p,q,sag):
    mx,my=(p[0]+q[0])/2,(p[1]+q[1])/2+sag; o.append(line(f'M{p[0]:.1f},{p[1]:.1f} Q{mx:.1f},{my:.1f} {q[0]:.1f},{q[1]:.1f}',1.5))
    for k in range(1,9):
        t=k/9; x=(1-t)**2*p[0]+2*t*(1-t)*mx+t*t*q[0]; y=(1-t)**2*p[1]+2*t*(1-t)*my+t*t*q[1]; f=(x-x1)/(x2-x1); o.append(line(f'M{x:.1f},{y:.1f} V{y1+(y2-y1)*f-3:.1f}',.7))
tp=[(tx,ty-33) for tx,ty in ts]
cable((x1,y1-3),tp[0],8); cable(tp[0],tp[1],52); cable(tp[1],(x2+20,y2+2),6)
save('ward_land',W,H,'\n'.join(o),ink=mix(.46),wob=1.1,freq=.09,pitch=3,pw=1.3,speck=9.6)
save('ward_lit',W,H,'\n'.join(rect(round(x-.5,1),round(y-.5,1),3.2,3.8,'p') for x,y in lit),carve=False)
print(len(blocks),'blocks',len(lit),'lit')
# ---- the boy, with the barrow; and Admiral, with the wagon
def crate(x,y,w=34,h=22): return rect(x,y,w,h,'p')+line(f'M{x},{y} h{w} v{h} h-{w} Z M{x},{y+h/2} h{w}',2.6)+''.join(rect(x+5+k*8,y-6,4,7) for k in range(int((w-6)/8)))
def boy(step):
    legs='M20,42 L10,56 L7,68 M24,42 L33,55 L35,68' if step else 'M21,42 L19,56 L15,67 M24,42 L25,56 L24,68'
    return line(legs,5)+poly([(14,22),(27,21),(31,42),(16,45)])+line('M22,26 L30,36 L42,36',4)+'<circle cx="23" cy="13" r="7.4" class="k"/>'+poly([(13,10),(33,9),(36,13),(14,14)])+f'<circle cx="26" cy="15.5" r="3.4" class="p"/>'
def cart(full):
    b=(crate(50,14) if full else '')+line('M36,36 L52,41 H92',4)+rect(50,38,42,6)+'<circle cx="70" cy="55" r="13" class="k"/><circle cx="70" cy="55" r="9.6" class="p"/>'+line('M70,45 V65 M60,55 H80 M63,48 L77,62 M77,48 L63,62',1.8)+line('M50,44 L46,60',3)
    return b
for full in (0,1):
    for s in (0,1): save(f'barrow_{"full" if full else "bare"}_{"ab"[s]}',96,72,cart(full)+boy(s),wob=1.2)
def horse(s):
    legs='M100,48 L96,60 L98,72 M106,48 L112,60 L110,72 M126,48 L122,60 L126,72 M131,46 L138,58 L136,72' if s else 'M100,48 L102,60 L99,72 M106,48 L105,60 L107,72 M126,48 L128,60 L125,72 M131,46 L131,60 L134,72'
    return line(legs,4.4)+'<path class="k" d="M96,34 C100,28 122,30 130,30 L142,12 C144,8 148,10 148,13 L158,22 C158,27 153,28 150,26 L144,24 L136,44 C130,52 104,52 98,46 C94,44 94,38 96,34 Z"/>'+line('M97,36 q-7,4 -6,18',3)+line('M88,40 H130 M130,30 L134,46',2,'cut')
def wagon(full):
    b=''.join(crate(x,16,24,20) for x in ((10,38,64) if full else ()))
    return b+rect(4,36,88,9)+line('M92,40 H124',3)+''.join(f'<circle cx="{x}" cy="56" r="15" class="k"/><circle cx="{x}" cy="56" r="11" class="p"/>'+line(f'M{x},45 v22 M{x-11},56 h22 M{x-8},48 l16,16 M{x+8},48 l-16,16',1.8) for x in (24,74))+poly([(84,8),(94,8),(97,34),(82,36)])+'<circle cx="90" cy="3" r="6" class="k"/>'
for full in (0,1):
    for s in (0,1): save(f'wagon_{"full" if full else "bare"}_{"ab"[s]}',162,76,'<g transform="translate(0,3)">'+wagon(full)+horse(s)+'</g>',wob=1.2)
# ---- on the water
save('boat_ferry',120,66,poly([(4,44),(116,44),(106,58),(14,58)])+rect(16,30,88,15,'p')+line('M16,30 h88 v15 h-88 Z',2.4)+''.join(rect(22+k*9,35,4,6) for k in range(9))+rect(24,20,70,10,'p')+line('M24,20 h70 v10 h-70 Z M20,20 h80',2.2)+rect(55,2,9,18)+'<path class="k" d="M44,46 a15,15 0 0 1 30,0 Z"/>'+line('M59,44 V33 M59,44 L50,36 M59,44 L68,36',1.8,'cut')+line('M0,60 q8,-4 16,0 t16,0 t16,0 t16,0 t16,0 t16,0 t16,0',1.8)+rect(100,8,2,22)+poly([(102,8),(114,11),(102,15)]),wob=1.2)
save('boat_schooner',96,84,poly([(4,64),(92,60),(82,76),(14,76)])+line('M34,64 V8 M62,62 V4',2.8)+poly([(36,12),(36,58),(58,56),(48,18)],'p')+line('M36,12 V58 L58,56 L48,18 Z M38,30 h14 M37,44 h18',1.8)+poly([(64,8),(64,56),(88,54),(76,14)],'p')+line('M64,8 V56 L88,54 L76,14 Z M66,28 h14 M66,42 h18',1.8)+poly([(32,14),(32,56),(10,60)],'p')+line('M32,14 V56 L10,60 Z',1.8)+line('M0,78 q8,-4 16,0 t16,0 t16,0 t16,0 t16,0 t16,0',1.8),wob=1.2)
save('boat_steamer',170,96,poly([(4,54),(164,48),(156,76),(16,78)])+line('M8,60 L160,55',1.8,'cut')+''.join(f'<circle cx="{22+k*13}" cy="{66-k*.4}" r="2.4" class="p"/>' for k in range(11))+rect(52,40,64,13,'p')+line('M52,40 h64 v12 h-64 Z',2.2)+''.join(rect(57+k*9,43,4,5) for k in range(7))+poly([(76,40),(78,10),(92,10),(94,40)])+rect(77,16,16,5,'p')+line('M34,54 V4 M132,50 V2 M34,8 L78,40 M34,8 L6,54 M132,6 L94,38 M132,6 L163,48 M26,18 H42 M124,16 H140',1.8)+line('M0,80 q8,-5 17,0 t17,0 t17,0 t17,0 t17,0 t17,0 t17,0 t17,0 t17,0 t17,0',2),wob=1.4)
save('ward_train',150,30,rect(112,8,34,15)+rect(134,0,5,9)+rect(116,3,13,8,'p')+line('M116,3 h13 v8 h-13 Z',1.6)+''.join(rect(x,5,50,17,'p')+line(f'M{x},5 h50 v17 h-50 Z M{x-1},4 h52',2)+''.join(rect(x+4+k*9,9,5,6) for k in range(5)) for x in (4,58))+line('M54,20 h4 M108,20 h4',2.4)+''.join(f'<circle cx="{x}" cy="25" r="3.6" class="k"/>' for x in (12,22,40,48,66,76,94,102,118,128,140)),wob=.9)
