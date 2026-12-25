from lib import *
random.seed(3)
W,H=1320,800
o=[]
# whitewashed brick, showing in patches; a run of copper pipe; the shelf's back board
for j,y in enumerate(range(60,640,17)):
    for x in range(-20,1320,40):
        px=x+(20 if j%2 else 0)
        if random.random()<.34+.25*math.sin(px*.012+y*.02): o.append(line(f'M{px},{y} h38 M{px},{y+15} h38 M{px},{y} v15',1.0,extra='opacity="0.5"'))
        elif random.random()<.05: o.append(rect(px+1,y+1,37,14,'g','opacity="0.4"'))
o.append(line('M560,56 V96 Q560,112 576,112 H1320',10)); o.append(line('M557,58 V98 Q557,116 576,116',1.6,'cut')); o.append(line('M600,109 H1310',1.6,'cut'))
for x in (640,860,1080,1260): o.append(rect(x,103,14,18))
save('back_wall',W,H,'\n'.join(o),under=f'<rect width="{W}" height="{H}" class="p"/>',ink=mix(.62),wob=2.2,pitch=4.5)
# the bench: like the counter, from y 640
c=rect(0,2,W,170)+line(f'M0,7 H{W}',2.2,'cut')+line(f'M0,30 H{W}',1.2,'cut','opacity="0.5"')
for y in list(range(12,30,5))+list(range(38,170,8)):
    x=random.randint(-60,0); op='.45' if y<30 else '.2'
    while x<W: l=random.randint(60,300); c+=line(f'M{x},{y} q{l/2},{random.choice([-2,2])} {l},0',1.0,'cut',f'opacity="{op}"'); x+=l+random.randint(20,100)
save('back_bench',W,172,c,wob=2,speck=12.5)
# six jars, each its own shape: 120 x 130, standing on y 126
def lab(x,y,w,h): return box(x,y,w,h,1.6)
J={}
J['jar_spirit']='<path class="p" d="M20,126 C6,96 10,62 40,54 L48,48 V24 H72 V48 L80,54 C110,62 114,96 100,126 Z"/>'+line('M20,126 C6,96 10,62 40,54 L48,48 V24 H72 V48 L80,54 C110,62 114,96 100,126 Z',3)+f'<path class="g" d="M15,84 C15,100 16,114 20,126 H100 C104,114 106,100 105,84 Z"/>'+''.join(line(f'M{14+i*8},{84+(i%2)*3} l4,40',1.2,'cut') for i in range(12))+line('M14,84 H106',3)+rect(50,10,20,16)+line('M84,70 C94,76 98,82 98,90',1.6)
J['jar_syrup']='<path class="p" d="M22,126 V60 C22,46 40,44 44,36 V20 H76 V36 C80,44 98,46 98,60 V126 Z"/>'+rect(22,60,76,14,'g')+line('M22,126 V60 C22,46 40,44 44,36 V20 H76 V36 C80,44 98,46 98,60 V126 Z',3)+line('M98,60 C118,58 118,92 98,94',6)+rect(46,8,28,13)+line('M30,120 V82 M36,122 V86',1.4)+line('M60,104 a10,7 0 1 0 .1,0',1.6)
J['jar_horehound']='<path class="p" d="M26,126 V42 H94 V126 Z"/>'+''.join(line(f'M{34+i*9},{120-(i*13)%8} q-4,-14 4,-26 q8,-10 0,-20 M{36+i*9},{98-(i*7)%9} q8,-3 8,-10 M{33+i*9},{86-(i*5)%7} q-6,-4 -4,-10',2) for i in range(6))+line('M26,126 V42 H94 V126 Z',3)+rect(22,34,76,9)+poly([(48,34),(52,18),(68,18),(72,34)])+f'<circle cx="60" cy="14" r="7" class="k"/>'+line('M32,48 V120',1.4)
J['jar_bitter']=box(24,40,72,86,3)+''.join(line(f'M{30+i*11},{44} q{random.randint(-8,8)},-14 {random.randint(-6,10)},-{random.randint(14,28)}',4) for i in range(6))+rect(24,40,72,8)+rect(24,112,72,14,'g')+line('M36,60 l14,30 M52,58 l-4,40 M70,60 l12,36 M84,58 l-10,30',3)
J['jar_laudanum']='<path class="k" d="M34,126 V60 L46,48 V30 H74 V48 L86,60 V126 Z"/>'+line('M42,122 V64 M50,122 V60 M70,122 V60 M78,122 V64',1.8,'cut')+rect(44,16,32,15)+lab(40,76,40,34)+line('M60,82 v10 M55,86 h10 M50,100 h20',2.4)
J['jar_coca']='<path class="p" d="M22,126 V48 H98 V126 Z"/>'+rect(22,48,76,10)+rect(22,116,76,10)+rect(18,36,84,13)+line('M22,126 V48 H98 V126 Z',3)+'<path class="k" d="M60,108 C40,96 42,74 60,64 C78,74 80,96 60,108 Z"/>'+line('M60,66 V112 M60,78 l8,-5 M60,78 l-8,-5 M60,90 l9,-6 M60,90 l-9,-6',1.6,'cut')
for n,b in J.items(): save(n,120,130,b,wob=1.6,pitch=4.5)
# the infant's cradle (150 x 120), rocking on its runners; the infant is a piece of its own
cr=poly([(14,52),(136,52),(122,96),(28,96)],'g')+line('M14,52 H136 L122,96 H28 Z',3)+'<path class="k" d="M96,52 C96,16 140,10 146,46 L138,54 Z"/>'+line('M104,50 C106,28 130,22 138,44',1.6,'cut')+line('M10,98 Q75,124 140,98',7)+line('M30,60 L38,92 M56,60 L60,92 M82,60 L82,92 M108,60 L104,92',1.8,'cut')
save('cradle',150,120,cr,wob=1.6,pitch=4.5)
inf='<path class="p" d="M8,40 C16,20 44,18 70,26 L74,42 H8 Z"/>'+line('M8,40 C16,20 44,18 70,26',2.4)+'<circle cx="84" cy="24" r="15" class="p"/>'+line('M84,9 a15,15 0 1 0 .1,0',2.4)+line('M76,24 q3,3 6,0 M88,24 q3,3 6,0 M81,32 q3,2 6,0',1.8)+line('M22,30 q8,6 10,12 M42,24 q8,8 8,18',1.4)+line('M80,10 q4,-6 9,-3',2)
save('infant',104,46,inf,wob=1.2)
