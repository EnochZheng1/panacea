"""What stands about in the shop, and what's hung up in it by the season."""
from lib import *
random.seed(77)
# the bolt on the door: the plate it runs in is a piece, and so is the bolt
save('bolt_plate',74,26,rect(0,3,40,20)+rect(58,3,14,20)+line('M4,7 h32 v12 h-32 Z M61,7 h8 v12 h-8 Z',1.2,'cut')+''.join(f'<circle cx="{x}" cy="{y}" r="1.6" class="p"/>' for x in (7,33) for y in (9,17)),ink=INK,wob=1)
save('bolt',60,18,rect(0,5,58,8)+line('M3,8 H54',1.2,'cut')+rect(16,0,8,18)+line('M19,2 v14',1.1,'cut'),wob=1)
# the calendar: a block of leaves on a card. What month it is, the game prints on it
save('calendar',46,58,rect(0,0,46,58)+rect(3,3,40,8)+line('M6,7 H40',1.4,'cut')+rect(4,13,38,42,'p')+line('M4,53 h38 M5,51 h36',1),ink=mix(.9),wob=1)
# a crate of a dozen, with the necks showing
c=''
for i in range(5): c+=rect(12+i*16,4,7,16)+rect(10+i*16,14,11,8)
c+=box(2,22,92,40,2.4)+line('M2,34 h92 M2,48 h92',1.4)+rect(4,24,7,36)+rect(85,24,7,36)+line('M7,26 v32 M88,26 v32',1,'cut')
save('crate',96,64,c,ink=mix(.86),wob=1.6)
# the barrel by the stove, and a stool, and a chair
b='<path class="p" d="M8,4 H72 C82,30 82,62 72,90 H8 C-2,62 -2,30 8,4 Z"/>'+line('M8,4 H72 C82,30 82,62 72,90 H8 C-2,62 -2,30 8,4 Z',3)+''.join(line(f'M{14+i*11},5 C{10+i*12.4},34 {10+i*12.4},60 {14+i*11},89',1.3) for i in range(6))+rect(3,18,74,7)+rect(3,68,74,7)+'<ellipse cx="40" cy="5" rx="32" ry="5" class="g"/>'+line('M8,5 a32,5 0 0 0 64,0 a32,5 0 0 0 -64,0',2)
save('barrel',80,94,b,ink=mix(.9),wob=1.8)
save('stool',60,60,rect(2,6,56,8)+poly([(10,14),(16,14),(10,58),(4,58)])+poly([(44,14),(50,14),(56,58),(50,58)])+rect(10,34,40,4)+line('M6,9 H54',1.1,'cut'),ink=mix(.9),wob=1.4)
save('chair',74,120,rect(8,4,8,114)+rect(56,4,8,60)+rect(12,8,48,8)+rect(12,22,48,6)+rect(12,36,48,6)+rect(6,58,62,9)+rect(58,64,8,54)+rect(14,88,46,5)+line('M10,8 v106 M60,10 v46 M10,61 H64',1.1,'cut'),ink=mix(.9),wob=1.6)
# what's hung in the window
w=''
for i in range(26):
    a=i*2*math.pi/26; r=27+3*math.sin(i*5); x,y=36+r*math.cos(a),36+r*math.sin(a)
    w+=poly([(x+9*math.cos(a+k),y+9*math.sin(a+k)) for k in (0,1.9,3.14,4.4)])
w+=line('M36,9 a27,27 0 1 0 .1,0',7)+poly([(22,58),(36,64),(50,58),(46,74),(36,66),(26,74)],'p')+line('M22,58 L36,64 L50,58 L46,74 L36,66 L26,74 Z',1.8)
save('wreath',72,78,w,wob=1.8)
def flag(x,y,s=1):
    f=rect(x,y,2.4*s,40*s)+box(x+2.4*s,y+2*s,38*s,24*s,1.4)
    for k in range(4): f+=rect(x+2.4*s,y+(5+k*6)*s,38*s,2.6*s)
    return f+rect(x+2.4*s,y+2*s,16*s,12*s)+''.join(f'<circle cx="{x+(6+4*i)*s}" cy="{y+(5+4*j)*s}" r="{1.1*s}" class="p"/>' for i in range(3) for j in range(2))
save('flags',160,56,''.join(f'<g transform="rotate({r},{x},54)">{flag(x,12)}</g>' for x,r in ((22,-16),(66,0),(108,14))),wob=1.2)
save('pumpkin',70,54,'<path class="p" d="M35,12 C10,4 -2,26 6,40 C14,54 26,50 35,50 C44,50 56,54 64,40 C72,26 60,4 35,12 Z"/>'+line('M35,12 C10,4 -2,26 6,40 C14,54 26,50 35,50 C44,50 56,54 64,40 C72,26 60,4 35,12 Z M35,12 C24,20 24,42 35,50 M35,12 C46,20 46,42 35,50 M22,10 C10,20 10,40 20,49 M48,10 C60,20 60,40 50,49',2.2)+rect(32,2,7,11),wob=1.4)
# flowers, on the stove, when it's cold
fl=poly([(12,34),(36,34),(33,58),(15,58)],'p')+line('M12,34 H36 L33,58 H15 Z',2)+line('M24,34 C22,24 20,20 14,14 M24,34 C25,22 26,18 24,8 M25,34 C28,24 32,22 37,16',1.8)
for x,y in ((13,12),(24,7),(38,14),(30,18)): fl+=''.join(f'<circle cx="{x+4.2*math.cos(k*1.26):.1f}" cy="{y+4.2*math.sin(k*1.26):.1f}" r="3" class="k"/>' for k in range(5))+f'<circle cx="{x}" cy="{y}" r="2.4" class="p"/>'
save('flowers',50,60,fl,ink=mix(.86),wob=1)
# the ice cart, for the street (200 x 110): the horse is the driver's business
ic=box(74,20,120,48,2.6)+rect(70,14,128,8)+line('M74,44 h120',1.4)+f'<text x="134" y="40" font-family="Rye" font-size="17" text-anchor="middle" fill="{INK}">ICE</text>'
for x in (96,170): ic+=line(f'M{x},66 a20,20 0 1 0 .1,0',4)+line(f'M{x-20},86 h40 M{x},66 v40 M{x-14},72 l28,28 M{x+14},72 l-28,28',1.8)
ic+=rect(8,54,68,4)+'<path class="k" d="M4,56 C2,40 14,36 20,40 L42,40 C52,40 56,46 56,56 L56,62 L52,62 L51,102 L46,102 L45,66 L24,66 L22,102 L17,102 L16,64 C8,64 6,62 4,56 Z"/><path class="k" d="M14,44 L2,22 L8,12 L14,8 L16,14 L26,40 Z"/>'+line('M12,20 l8,18 M24,46 C34,44 44,46 50,54',1.4,'cut')
save('cart_ice',200,110,ic,ink=mix(.6),wob=1.8)
