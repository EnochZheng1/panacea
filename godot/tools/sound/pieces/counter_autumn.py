#!/usr/bin/env python3
"""
The counter, September to November: the waltz in A minor, and the first four notes come down (sol, fi, sol, mi), as the hymn's do. Nobody would know why it sounds
as if something were nearly remembered. A A' B A'' and six bars of nothing but the left hand and the gutters.
Stems: bed and tune (the piano upstairs), rain (plucked, a drop here and there), fair (fiddle, clarinet), shade (organ, and a cello by itself).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('counter_autumn', meter=3, bpm=88, rubato=.04)
p.chords('''
  Am | Am/E | Dm/F | E7 | Am/C | F | E7 | Am |
  Am | Am/G | F | C/G | Dm | Am/C | B7/D# | E7 |
  C | G/B | Am | Em/G | F | C/G | Dm7 | E7 |
  Am | Am/E | Dm/F | E7/G# | Am | Dm/F | E7 | Am |
  Am | Dm/A | Am | Am/G | F | E7 ''')
p.part('left', stem='bed', sound=PIANO, vel=43, pan=-.12)
p.waltz('left', low=45, near=57, thin=(7, 15, 23, 31, 32, 33, 34, 35, 36, 37))
p.part('right', stem='tune', sound=PIANO, vel=60, pan=.12, loose=.015, swell=.2)
p.write('right', '''
  E5:1.5_ D#5:.5 E5 | C5:2_ A4( | D5:1.5_ C#5:.5 D5 | B4:2_ G#4( | C5:1.5_ B4:.5 C5 | A4:2_ F4( | B4:1.5_ A4:.5 G#4 | A4:2 r |
  E5:1.5_ D#5:.5 E5 | A5:2>_ E5( | F5:1.5_ E5:.5 F5 | E5:2_ C5( | F5:1.5_ E5:.5 D5 | C5:2_ A4( | B4:1.5_ A#4:.5 B4 | E5:2_ D5( |
  G5:1.5_ F#5:.5 G5 | D5:2_ G5( | E5:1.5_ D#5:.5 E5 | B4:2_ E5( | A4:1.5_ C5:.5 F5 | E5:2>_ C5( | D5 C5( A4( | G#4:2_ B4( |
  E5:1.5_ D#5:.5 E5 | C5:2_ A4( | D5:1.5_ C#5:.5 D5 | B4:2_ E5( | C5:1.5_ B4:.5 C5 | A4:2_ D5( | B4 G#4( E4( | A4:3( |
  r:3 | r:3 | r:3 | E4:1.5_( D#4:.5( E4( | A4:2( F4( | E4:2( r ''')
p.part('thumb', stem='tune', sound=PIANO, vel=42, pan=.06)
p.write('thumb', '''
  r C5 A4 | r E4:2 | r A4 F4 | r E4:2 | r A4 E4 | r C4:2 | r D4:2 | r C4 E4 |
  r C5 A4 | r C5:2 | r C5 A4 | r G4:2 | r A4 F4 | r E4:2 | r F#4 D#4 | r G#4 B4 |
  r E5 C5 | r B4 G4 | r C5 A4 | r G4:2 | r F4:2 | r G4:2 | r F4:2 | r E4 D4 |
  r C5 A4 | r E4:2 | r A4 F4 | r G#4:2 | r A4 E4 | r F4:2 | r:3 | r C4 E4 |
  r:3 | r:3 | r:3 | r:3 | r C4:2 | r B3 G#3 ''')

p.part('drops', stem='rain', sound=PIZZ, vel=40, pan=.4, loose=.05, swell=.05)
rng = np.random.default_rng(11)
for i in range(p.bars):
    # off the beat as often as not, and never two the same
    for k in range((1, 2, 0, 2, 1, 0, 3, 1)[i % 8] + (2 if i >= 32 else 0)):
        at = float(rng.choice([.5, 1.33, 1.67, 2, 2.5, 2.75])); t = i * 3 + at; pcs, _ = chord(p.chord_at(t))
        x = int(rng.choice([q for q in range(76, 94) if q % 12 in pcs])); p.parts['drops'].notes.append(Note(t, .2, x, int(40 + rng.integers(-9, 6))))

p.part('fiddle', stem='fair', sound=VIOLIN, vel=42, pan=-.35, loose=.02)
p.line('fiddle', 'E4', 'D5', against=('right', 'left'), bars=(8, 32), slots=[[3], [2, 1], [3], [2, 1]], hold=2)
p.part('clarinet', stem='fair', sound=CLARINET, vel=38, pan=.35, loose=.02)
p.beat('clarinet', [(1, '1', .5), (2, '3', .5)], near=60, bars=(8, 32))
p.part('organ', stem='shade', sound=REED, vel=34, loose=.03, swell=.3)
p.pad('organ', 'E3', 'D4', against=('left', 'right'), voices=2)
p.part('cello', stem='shade', sound=CELLO, vel=58, pan=-.15, loose=.03, swell=.3)
p.write('cello', 'r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | E3:1.5_ D#3:.5_ E3_ | C4:3_ | C4:3 | A3:3_ | G3:3 | r:3 | r:3 | r:3 | B3:1.5_ A#3:.5_ B3_ |'
        'G3:3_ | G3:2_ B3_ | C4:3_ | B3:3 | A3:3_ | G3:3_ | F3:3_ | E3:3 | r:3 | r:3 | r:3 | r:3 | A3:3_ | F3:3_ | E3:2_ G#3_ | A3:3 | E3:1.5_ D#3:.5_ E3_ | F3:3_ | E3:3 | r:3 | C3:3_ | B2:3')

HEARD = ['bed', 'tune', 'rain']
def main():
    from counter_spring import CURVES
    return build(p, dict(tune=0, bed=-4.5, rain=-12, fair=-7, shade=-6), 'right', 'left', HEARD, states=('bed', 'tune'), mono=('bed', 'tune', 'shade'), together=['right', 'left', 'fiddle', 'clarinet', 'organ', 'organ2', 'cello'], curves=dict(CURVES, rain=[(20, -60), (300, -6), (800, 0), (2500, -3), (6000, -14), (14000, -40)]), wets=dict(rain=.3, fair=.2, shade=.2))
if __name__ == '__main__': sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); main()
