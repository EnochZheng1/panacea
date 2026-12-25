from lib import *
random.seed(9)
W,H=1320,800; X0=20   # 20 px of bleed each side, for parallax
MID=.72
def T(b): return f'<g transform="translate({X0},0)">{b}</g>'
o=[]
# ---- wall, with holes for the window (40..424, 82..418) and the door (976..1112, 94..470)
o.append(f'<path fill-rule="evenodd" class="p" d="M-20,40 H1300 V472 H-20 Z M40,82 V418 H424 V82 Z M976,94 V470 H1112 V94 Z"/>')
def wallok(x0,x1,y): 
    segs=[(x0,x1)]
    for (a,b,c,d) in [(26,82-14,438,436),(962,80,1126,472)]:
        n=[]
        for s,e in segs:
            if b<y<d:
                if s<a: n.append((s,min(e,a)))
                if e>c: n.append((max(s,c),e))
            else: n.append((s,e))
        segs=n
    return [s for s in segs if s[1]-s[0]>3]
# paper on the wall above the dado: a small printed sprig; planked dado below
for j,y in enumerate(range(74,352,26)):
    for i,x in enumerate(range(-10,1300,30)):
        px=x+(15 if j%2 else 0)
        if wallok(px-8,px+8,y)!=[(px-8,px+8)]: continue
        o.append(line(f'M{px},{y-5} v10 M{px-4},{y-1} q4,1 4,5 q0,-4 4,-5',1.0,extra='opacity="0.42"'))
for s,e in wallok(-20,1300,360): o.append(rect(s,354,e-s,7)); o.append(line(f'M{s},{365} H{e}',1.3))
for s0,e0 in wallok(-20,1300,430):
    x=s0
    while x<=e0: o.append(line(f'M{x},{366} V462',1.4)); o.append(line(f'M{x+4},{366} V462',0.8)); x+=26
for s,e in wallok(-20,1300,464): o.append(rect(s,458,e-s,14)); o.append(line(f'M{s},461 H{e}',1.2,'cut'))
# cornice
o.append(rect(-20,56,1320,10)); 
for x in range(-16,1300,12): o.append(rect(x,66,6,5))
# floor, in boards that run to the street
o.append(f'<path class="p" d="M-20,472 H1300 V560 H-20 Z"/>')
for i in range(-30,60):
    t=640+(i*46-640+20); o.append(line(f'M{t},{472} L{640+(t-640)*1.75:.0f},562',1.5))
for i in range(60):
    x=random.randint(0,1280); y=random.randint(480,540); o.append(line(f'M{x},{y} h{random.randint(8,20)}',1.0))
# ---- window casing
o.append(f'<path fill-rule="evenodd" class="k" d="M26,68 H438 V432 H26 Z M40,82 V418 H424 V82 Z"/>')
o.append(line('M31,73 H433 V427 H31 Z',1.4,'cut'))
o.append(rect(14,424,436,13)); o.append(line('M18,428 H446',1.4,'cut'))
# ---- door casing, with the light over it
o.append(f'<path fill-rule="evenodd" class="k" d="M962,80 H1126 V472 H962 Z M976,94 V470 H1112 V94 Z"/>'); o.append(line('M967,472 V85 H1121 V472',1.4,'cut'))
o.append(rect(976,122,136,7))
save('shop_wall',W,H,T('\n'.join(o)),under=T(f'<path fill-rule="evenodd" class="p" d="M-20,40 H1300 V560 H-20 Z M36,78 V422 H428 V78 Z M972,90 V470 H1116 V90 Z"/>'),ink=mix(MID),wob=2.4,pitch=4.5)
# ---- muntins: three by two, until the plate glass comes
save('shop_muntins',384,336,rect(124,0,7,336)+rect(253,0,7,336)+rect(0,164,384,7)+line('M127,0 V336 M256,0 V336',1.1,'cut'),ink=mix(MID),wob=1.6)
# ---- shelves: one board, 492 wide; used twice (y 132, 206), later a third
s=rect(0,6,492,8)+line('M4,9 H488',1.2,'cut')
for x in (22,240,456): s+=poly([(x,14),(x+14,14),(x+14,16),(x+4,28),(x,28)])
save('shop_shelf',492,30,s,ink=mix(.9),wob=1.6)
# ---- the door leaf (136 x 341), hung on its left; the glass is a hole
d=f'<path fill-rule="evenodd" class="k" d="M0,0 H136 V341 H0 Z M18,18 V206 H118 V18 Z"/>'+line('M5,5 H131 V336 H5 Z',1.4,'cut')
d+=box(18,226,44,98,0,'g')+box(74,226,44,98,0,'g')+line('M18,226 h44 v98 h-44 Z M74,226 h44 v98 h-44 Z',1.6,'cut')+rect(66,18,4,188)+rect(122,214,8,26,'p')+f'<circle cx="126" cy="220" r="6" class="p"/>'+line('M126,214 a6,6 0 1 0 .1,0',1.4)
save('shop_door',136,341,d,ink=mix(MID+.06),wob=1.8,pitch=4.5)
# ---- bell on its spring (hung from the casing)
b=line('M4,4 C20,0 34,6 40,18',4)+line('M40,18 C44,22 38,26 42,30',2)+poly([(32,48),(35,34),(42,29),(49,34),(52,48)])+rect(29,47,26,4)+f'<circle cx="42" cy="54" r="3.4" class="k"/>'+line('M38,36 L36,45',1.6,'cut')
save('shop_bell',62,62,b,ink=INK,wob=1.2)
# ---- the stove (118 x 200), and its pipe
st=rect(47,-240,26,326)+line('M53,-240 V84 M56,-240 V84',1.4,'cut')+rect(43,44,34,6)+rect(43,-110,34,6)
st+=poly([(20,86),(100,86),(108,98),(12,98)])+poly([(16,98),(104,98),(110,150),(98,190),(22,190),(10,150)])+rect(6,146,108,7)+line('M20,104 C16,130 18,150 28,186 M28,104 C24,130 28,156 36,186',1.4,'cut')
st+=f'<path class="p" d="M40,112 h40 v26 h-40 Z"/>'+line('M48,112 v26 M56,112 v26 M64,112 v26 M72,112 v26',4)+rect(38,160,44,5,'p')
st+=rect(18,190,9,18)+rect(93,190,9,18)+rect(0,206,120,7,'g')
save('shop_stove',120,456,f'<g transform="translate(0,240)">{st}</g>',ink=mix(.86),wob=2)
# ---- counter: ink, with the grain cut white. 1320 x 262, its top edge at y 540
c=rect(0,2,W,272)+line(f'M0,7 H{W}',2.2,'cut')+line(f'M0,30 H{W}',1.2,'cut','opacity="0.5"')
for y in range(12,30,5):
    x=random.randint(-60,0)
    while x<W: l=random.randint(60,260); c+=line(f'M{x},{y} q{l/2},{random.choice([-2,2])} {l},0',1.0,'cut','opacity="0.45"'); x+=l+random.randint(20,80)
for y in range(38,274,8):
    x=random.randint(-120,0)
    while x<W: l=random.randint(90,380); c+=line(f'M{x},{y} q{l/2},{random.choice([-3,0,3])} {l},0',0.9,'cut','opacity="0.2"'); x+=l+random.randint(30,160)
for kx,ky in ((214,120),(705,96),(1010,190)):
    for r in (4,8,12): c+=f'<ellipse cx="{kx}" cy="{ky}" rx="{r*2.6}" ry="{r}" class="cut" stroke-width="0.9" opacity="0.25"/>'
save('shop_counter',W,274,c,wob=2,speck=12.5)
# ---- the till (130 x 118): a drawer, a bell, and a flag that says how much
t=rect(4,104,122,12)+line('M8,108 H122',1.2,'cut')+poly([(10,104),(14,64),(116,64),(120,104)])+rect(22,74,86,22)
t+=poly([(18,64),(28,34),(102,34),(112,64)],'p')+line('M18,64 L28,34 H102 L112,64 Z',2.4)
for r in range(3):
    for q in range(6): t+=f'<circle cx="{33+q*12.6+(-1 if r==2 else 0):.1f}" cy="{41+r*8}" r="3" class="k"/>'
t+=rect(30,6,70,28)+line('M34,10 H96 V30 H34 Z',1.6,'cut')+rect(40,13,50,14,'p')+poly([(56,6),(74,6),(70,0),(60,0)])
save('till',130,118,t,wob=1.5,pitch=4.5)
# the drawer is a piece of its own, and comes out
save('till_drawer',90,26,box(2,2,86,22,0,'g')+line('M2,2 h86 v22 h-86 Z',1.8,'cut')+'<circle cx="45" cy="13" r="5" class="p"/>',wob=1.5,pitch=4.5)
# the cat (104 x 58), asleep; head, ear and tail are cut apart by the rig
cat='<g id="tail">'+line('M84,40 C104,42 106,54 88,54 C76,55 66,52 62,54',8)+'</g>'
cat+='<g id="body"><path class="k" d="M10,54 C4,34 22,16 50,16 C80,16 96,32 92,54 Z"/>'+line('M50,22 C70,22 84,32 86,46 M54,28 C68,28 78,36 80,46 M34,30 C30,38 30,44 33,50',1.4,'cut')+'</g>'
cat+='<g id="head"><path class="k" d="M4,46 C2,34 8,26 12,18 L18,26 C22,24 28,24 32,26 L39,19 C42,28 44,36 41,46 C36,56 10,57 4,46 Z"/>'+line('M11,39 q4,3 8,0 M27,39 q4,3 8,0 M23,45 v3 M6,46 l-6,1 M6,49 l-6,4 M39,46 l8,1 M39,49 l8,4',1.6,'cut')+'</g>'
for part in ('tail','body','head'): save('cat_'+part,108,60,re.search(f'<g id="{part}">.*?</g>',cat,re.S).group(0),wob=1.6)
# awake: he lifts his head, and has his eyes open
save('cat_up',108,60,'<path class="k" d="M4,40 C2,28 8,20 12,8 L19,17 C22,15 28,15 32,17 L39,8 C42,20 44,30 41,40 C36,52 10,52 4,40 Z"/><circle cx="15" cy="31" r="4" class="p"/><circle cx="31" cy="31" r="4" class="p"/><circle cx="16" cy="31" r="1.6" class="k"/><circle cx="30" cy="31" r="1.6" class="k"/>'+line('M23,38 v3 M6,40 l-6,1 M6,43 l-6,4 M39,40 l8,1 M39,43 l8,4',1.6,'cut'),wob=1.4)
# the lamp over the queue (80 x 96)
la=rect(38,0,4,40)+poly([(12,64),(26,40),(54,40),(68,64)])+line('M18,60 L30,44',1.6,'cut')+rect(8,62,64,6)+f'<path class="p" d="M28,68 h24 l-4,16 h-16 Z"/>'+line('M28,68 h24 l-4,16 h-16 Z',2)+rect(34,84,12,5)
save('shop_lamp',80,96,la,wob=1.5)
# the clock (54 x 104): the hands are the game's
k=rect(2,8,50,88)+poly([(2,8),(27,0),(52,8)])+f'<circle cx="27" cy="33" r="20" class="p"/>'+box(14,60,26,30,0,'p')
for i in range(12):
    a=i*math.pi/6; k+=line(f'M{27+16*math.sin(a):.1f},{33-16*math.cos(a):.1f} L{27+18.5*math.sin(a):.1f},{33-18.5*math.cos(a):.1f}',1.6)
save('shop_clock',54,98,k,ink=mix(.9),wob=1)
