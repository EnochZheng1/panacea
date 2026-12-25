from lib import *
random.seed(1885)
W,H=900,340; G=300
o=[]; lit=[]
# sky, ruled
for y in range(6,120,7):
    x=random.randint(-60,0)
    while x<W:
        l=random.randint(60,200); o.append(line(f'M{x},{y} h{l}',0.9)); x+=l+random.randint(20,90)
x=-20; k=0
signs=['HATS','OYSTERS','PAWN','BOOTS','COAL','SEGARS','SHAVE 5c','ROOMS']
while x<W+20:
    w=random.choice([104,118,132,146]); top=random.randint(4,64); tone=k%3
    o.append(rect(x,top,w,G-top,'p'))
    if tone==1: o.append(rect(x,top,w,G-top,'g','opacity="0.55"'))
    if tone==2:
        for y in range(top+6,G,6): o.append(line(f'M{x},{y} h{w}',0.8))
    o.append(line(f'M{x},{top} v{G-top} M{x+w},{top} v{G-top}',2))
    o.append(rect(x-4,top-6,w+8,9)); 
    for c in range(int(x)+4,int(x+w)-4,10): o.append(rect(c,top+3,4,6))
    n=w//30; gap=(w-n*17)/(n+1); r=0; y=top+20
    while y<G-86:
        for i in range(n):
            wx=x+gap+i*(17+gap)
            o.append(rect(wx-2,y-4,21,4)); o.append(box(wx,y,17,27,1.6))
            lit.append((wx,y))
            shade=random.choice(['g','k','k','g2'])
            o.append(rect(wx+2,y+2,13,random.choice([9,13,23]),shade)); o.append(line(f'M{wx},{y+13} h17',1.4)); o.append(rect(wx-2,y+27,21,3))
        if tone!=1 and random.random()<0.7:
            fx=x+gap-6; fw=2*17+gap+12
            o.append(line(f'M{fx},{y+33} h{fw} M{fx},{y+22} h{fw}'+''.join(f' M{fx+j*5},{y+22} v11' for j in range(int(fw//5)+1)),1.2))
            o.append(line(f'M{fx+4},{y+33} l{fw-14},{-0+34}',2))
        y+=46
    # the shop below
    sy=G-62; o.append(rect(x+4,sy,w-8,14)); s=signs[k%len(signs)]
    o.append(f'<text x="{x+w/2}" y="{sy+11}" font-family="Rye" font-size="11" text-anchor="middle" fill="{PAPER}">{s}</text>')
    if k%2==0:
        a=[(x+6,sy+14),(x+w-6,sy+14),(x+w-1,sy+30),(x+1,sy+30)]; o.append(poly(a,'p')); o.append(line('M'+' L'.join(f'{p},{q}' for p,q in a)+' Z',1.5))
        for j in range(0,int(w)-12,12): o.append(poly([(x+6+j,sy+14),(x+12+j,sy+14),(x+11+j*1.02,sy+30),(x+3+j*1.02,sy+30)],'k'))
    o.append(box(x+8,sy+18 if k%2 else sy+32,w*0.5,G-sy-22 if k%2 else G-sy-36,1.6,'g')); o.append(rect(x+w*0.62,sy+18,w*0.24,G-sy-18))
    x+=w; k+=1
rr=random.Random(4); b=[rect(x+1.5,y+1.5,14,24,'p')+line(f'M{x},{y+13} h17 M{x+8.5},{y} v13',1.5) for x,y in lit if rr.random()<.3]
save('street_lit',W,H,'\n'.join(b),ink=mix(.6),wob=2,speck=12)
# washing across
o.append(line('M120,60 Q200,82 270,58',1.2)); 
for j,(dx,dw) in enumerate([(140,14),(160,20),(186,12),(204,22),(232,12)]):
    y=66+6*math.sin((dx-120)/150*3.14); o.append(poly([(dx,y),(dx+dw,y),(dx+dw-1,y+17),(dx+1,y+18)],'p')); o.append(line(f'M{dx},{y} h{dw} l-1,17 l{-dw+2},1 Z',1.2))
# pavement and road
o.append(rect(0,G,W,5)); o.append(rect(0,G+5,W,H-G-5,'p'))
for y in range(G+10,H,6):
    x=random.randint(-30,0)
    while x<W: l=random.randint(8,34); o.append(line(f'M{x},{y} h{l}',1.1)); x+=l+random.randint(5,16)
save('street_far',W,H,'\n'.join(o),under=f'<rect width="{W}" height="{H}" class="p"/>',ink=mix(.36),wob=2,pitch=4,pw=1.5,speck=9.8)
# near lamp post, and a passing car, are pieces of their own
l=[rect(27,70,6,250),rect(22,300,16,24),rect(17,322,26,10),rect(24,120,12,5),rect(24,200,12,5),line('M14,92 h32',3),poly([(16,30),(44,30),(38,66),(22,66)],'p'),line('M16,30 L22,66 H38 L44,30 Z M30,30 V66',2),poly([(12,30),(48,30),(30,12)],'k'),rect(28,4,4,10)]
save('street_lamp',60,340,'\n'.join(l),ink=mix(.55),wob=2)
