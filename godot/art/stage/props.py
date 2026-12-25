from lib import *
G=os.path.join(HERE, '..', 'templates', 'wc', '')
def plain(n,w=400,h=760):
    b=open(G+n+'.body.svg').read()
    b=re.sub(r'<g class="grl".*?</g>','',b,count=1,flags=re.S); b=re.sub(r'<ellipse cx="200" cy="580"[^>]*/>','',b)
    b=b.replace('url(#gouge)','url(#gouge)')
    open(f'{HERE}/src/{n}_plain.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="110 140 180 446" width="180" height="446">\n{defs(wob=6,freq=.028,speck=11.5,pitch=7,pw=2.1)}\n{b}</svg>')
for n in ('wc_bottle_panacea','wc_bottle_syrup','wc_bottle_bitters'): plain(n)
# the still, without its floor, seen from this side of the counter
b=open(G+'wc_still.body.svg').read()
open(f'{HERE}/src/still.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 90 620 570" width="620" height="570">\n{defs(wob=6,freq=.028,speck=11,pitch=7,pw=2.1)}\n{b}</svg>')
