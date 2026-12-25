from lib import *
random.seed(5)
# the hand press (900 x 700), in four pieces: the frame; the platen, which comes down 34; the bar, which is pulled; the bed, which runs in and out
f=rect(120,40,60,560)+rect(620,40,60,560)+poly([(90,40),(710,40),(690,0),(400,-6),(110,0)])+rect(100,600,600,30)+poly([(80,630),(210,630),(230,694),(60,694)])+poly([(590,630),(720,630),(740,694),(570,694)])
f+=line('M130,50 V590 M170,50 V590 M630,50 V590 M670,50 V590',2.4,'cut')+line('M120,20 Q400,4 680,20',2.4,'cut')+poly([(340,40),(460,40),(440,96),(360,96)])
for x in (150,650):
    for y in range(90,580,70): f+=line(f'M{x-12},{y} q12,-16 24,0 q-12,16 -24,0',1.8,'cut')
f+=f'<path class="p" d="M330,-2 h140 v34 h-140 Z"/><text x="400" y="23" font-family="Rye" font-size="21" text-anchor="middle" fill="{INK}">HOE &amp; HERE</text>'.replace('HOE &amp; HERE','No. 7')
save('press_frame',800,710,f'<g transform="translate(0,14)">{f}</g>',wob=3,pitch=5,speck=10.4)
p=rect(376,0,48,150)+line('M386,4 V146 M414,4 V146 '+' '.join(f'M376,{y} l48,14' for y in range(10,140,18)),2.2,'cut')+poly([(300,150),(500,150),(560,186),(240,186)])+rect(196,186,408,44)+line('M204,194 H596 M204,222 H596',2.2,'cut')
save('press_platen',800,236,p,wob=2.6)
b=rect(0,10,330,20)+line('M8,16 H320',2,'cut')+f'<circle cx="0" cy="20" r="30" class="k"/>'+'<path class="p" d="M330,4 h70 q12,16 0,32 h-70 Z"/>'+line('M330,4 h70 q12,16 0,32 h-70 Z',3)+line('M346,8 v24 M362,8 v24 M378,8 v24',1.4)
save('press_bar',450,50,f'<g transform="translate(32,0)">{b}</g>',wob=2)
d=rect(0,30,560,26)+line('M8,36 H552',2,'cut')+rect(30,6,500,24,'g')+line('M30,6 H530 V30 H30 Z',2.4)+rect(60,0,440,8,'p')+line('M60,0 H500 V8 H60 Z',1.8)
save('press_bed',560,60,d,wob=2)
