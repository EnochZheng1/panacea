#!/usr/bin/env python3
"""
The post: a train with quarters in it, in E minor. The left hand is wheels, and doesn't stop for anything; a flute looks out of the window.
A A' B A'' and eight bars of only wheels. Stems: bed (piano), tune, and two that come in with what's on the table: sack (a fiddle, while there's a
heap of letters still to open) and rack (a xylophone: tick, tick, into the holes).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('post', meter=4, bpm=112, rubato=.008)
p.chords('''
  Em | Em/G | Am | B7/D# | Em | C | B7 | Em | Em | Em/D | C | Am/C | Em/B | F#7/A# | B7 | B7 |
  G | D | Em | Bm/D | C | G/B | Am | B7 | Em | Em/G | Am | B7/D# | Em | Am | B7 | Em |
  Em | Em/G | Am/C | B7 | Em | Em/G | Am/C | B7 ''')
p.part('tune', sound=FLUTE, vel=54, pan=.12, loose=.014)
p.write('tune', '''
  B4:1.5_ A#4:.5 B4 G4( | E5:3_ D5( | C5:1.5_ B4:.5 C5 A4( | B4:3_ D#5( | E5:1.5_ D#5:.5 E5 B4( | G4:2_ C5:2 | B4:1.5_ A4:.5 F#4 D#4( | E4:3 r |
  B4:1.5_ A#4:.5 B4 E5( | G5:3_ F#5( | E5:1.5_ D#5:.5 E5 G5( | A5:3_ E5( | G5:1.5_ F#5:.5 E5 B4( | C#5:2_ E5:2( | D#5:1.5_ C#5:.5 B4 F#5( | B4:3( r |
  D5:1.5_ C#5:.5 D5 G5( | F#5:3_ D5( | E5:1.5_ D#5:.5 E5 G5( | F#5:3_ B4( | E5:1.5_ D5:.5 C5 E5( | D5:3_ G5( | C5:1.5_ B4:.5 A4 E5( | D#5:3( r |
  B4:1.5_ A#4:.5 B4 G4( | E5:3_ D5( | C5:1.5_ B4:.5 C5 A4( | B4:3_ F#5( | G5:1.5_ F#5:.5 E5 B4( | C5:2_ A4:2( | B4:1.5_ A4:.5 F#4 D#4( | E4:3 r |''' + 'r:4 |' * 8)
p.part('wheels', stem='bed', sound=PIANO, vel=46, pan=-.1, loose=.006, swell=.06)
# over the joints in the rail: long, short-short
p.beat('wheels', [(0, 'b', .5), (.5, '2', .35), (1, '1', .35), (1.5, '3', .35), (2, 'f', .5), (2.5, '2', .35), (3, '1', .35), (3.5, '3', .35)], low=43, near=59)
p.part('fiddle', stem='sack', sound=FIDDLE, vel=44, pan=-.35, loose=.018)
p.line('fiddle', 'G4', 'F#5', against=('tune', 'wheels'), slots=[[2, 2], [3, 1], [2, 2], [4]], hold=2)
p.part('ticks', stem='rack', sound=XYLO, vel=40, pan=.4, loose=.004, swell=.05)
for i in range(p.bars):
    pcs, _ = chord(p.chord_at(i * 4)); v = [x for x in range(76, 92) if x % 12 in pcs]
    for b, k in (((1.5, 1), (2, 0), (3.5, 2)), ((.5, 2), (1, 1), (2.5, 0)), ((1.5, 0), (2, 2), (3, 1), (3.5, 2)), ((1, 0),))[i % 4]: p.parts['ticks'].notes.append(Note(i * 4 + b, .2, v[k % len(v)], 38 + (b % 1 == 0) * 4))

HEARD = ['bed', 'tune']
def main():
    fl = [(20, -60), (200, -6), (400, 0), (1200, 0), (2400, -6), (5000, -16), (9000, -30), (16000, -50)]
    return build(p, dict(tune=0, bed=-4, sack=-8, rack=-11), 'tune', 'wheels', HEARD, mono=('bed', 'tune', 'sack'), curves=dict(tune=fl, sack=[(20, -40), (150, -4), (300, 0), (1200, 0), (2500, -6), (5000, -14), (9000, -28), (16000, -50)], rack=[(20, -60), (500, -6), (900, 0), (3000, -5), (6000, -14), (14000, -40)]))
if __name__ == '__main__': main()
