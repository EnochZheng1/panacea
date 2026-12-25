#!/usr/bin/env python3
"""
The title page: straight, in D major, and sweet. A music box in a shop window has the first eight bars, all by itself; then somebody upstairs
takes it up on the piano. Eight bars of shade in the middle (B minor), and it comes back with both of them, and leaves off with a chord
that it has no business to have (G minor), which is all that anybody is told for now. One file: nothing on the title page changes it.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('title', meter=3, bpm=84, rubato=.03)
p.chords('''
  D | D/F# | G | A7 | D/A | E7/G# | A7 | D |
  D | D/A | Em7/G | A7 | Bm | G | A7 | D |
  Bm | F#7/A# | Bm/A | G | Em | F#7 | Bm | A7 |
  D | D/F# | G | G#dim7 | D/A | E7/G# | A7 | A7 |
  D | D/F# | G | A7 | D/A | E7/G# | A7 | D |
  Bm | G | D/F# | A7 | D | Gm/D | D | D ''')

p.part('box', sound=MUSICBOX, vel=56, pan=.22, loose=.003, swell=.05)
MOTTO = 'A5:1.5 G#5:.5 A5 | F#6:2 E6 | D6:1.5 C#6:.5 D6 | C#6:2 E6 | A5:1.5 G#5:.5 A5 | D6:2 B5 | C#6:1.5 D6:.5 E6 | D6:3 |'
p.write('box', MOTTO + 'r:3|' * 7 + 'r A5:.5 D6:.5 F#6 |' + 'r:3|' * 7 + 'r G5:.5 C#6:.5 E6 |' + 'r:3|' * 7 + 'r E6:.5 C#6:.5 A5 |'
        'F#6:3 | A5:3 | D6:3 | E6:3 | F#6:3 | G#6:3 | G6:3 | F#6:3 | r:3 | r:3 | r:3 | r:3 | A5:1.5 G#5:.5 A5 | r:3 | F#6:3 | r:3')
# the box plays two notes at a time where it has the page to itself
p.part('comb', stem='box', sound=MUSICBOX, vel=40, pan=.22, loose=.003, swell=.05)
p.write('comb', 'D5 r F#5 | A5 r A5 | B4 r G5 | E5 r G5 | F#5 r D5 | G#5 r E5 | G5 r G5 | F#5 A5 r |' + 'r:3|' * 40)

p.part('right', stem='piano', sound=PIANO, vel=62, pan=.08, loose=.014, swell=.2)
p.write('right', 'r:3|' * 8 + '''
  A4:1.5_ G#4:.5 A4 | F#5:2_ A5( | G5:1.5_ F#5:.5 G5 | E5:2_ C#5( | D5:1.5_ E5:.5 F#5 | G5 F#5( E5( | C#5:1.5_ D5:.5 E5 | D5:3 |
  F#5:1.5_ E#5:.5 F#5 | E5:2_ C#5( | D5:1.5_ C#5:.5 D5 | B4:3( | E5:1.5_ D#5:.5 E5 | C#5:2_ A#4( | B4:1.5_ C#5:.5 D5 | C#5:2_ r |
  F#5:1.5_ E5:.5 D5 | A4:2_ D5( | B4:1.5_ D5:.5 G5 | F5:2>_ D5( | F#5:1.5_ E5:.5 D5 | D5:2_ B4( | A4:1.5_ B4:.5 C#5 | G5:2_ C#5( |
  A4:1.5_ G#4:.5 A4 | F#5:2_ E5( | D5:1.5_ C#5:.5 D5 | C#5:2_ E5( | A4:1.5_ G#4:.5 A4 | D5:2_ B4( | C#5:1.5_ D5:.5 E5 | D5:2_ r |
  F#5:1.5_ E5:.5 D5 | B4:2_ D5( | A4:1.5_ B4:.5 D5 | E5:2_ C#5( | D5:3_ | D5:2( Bb4( | A4:3( | r:3'''.replace('E#5', 'F5'))
p.part('thumb', stem='piano', sound=PIANO, vel=42, pan=.04)
p.write('thumb', 'r:3|' * 8 + '''
  r D4 F#4 | r D5:2 | r B4:2 | r G4:2 | r B4 F#4 | r B4:2 | r G4:2 | r F#4 A4 |
  r D5:2 | r A#4:2 | r F#4:2 | r D4 G4 | r B4 G4 | r F#4 E4 | r F#4:2 | r G4 E4 |
  r D5 A4 | r F#4:2 | r G4 B4 | r B4 G#4 | r A4:2 | r G#4:2 | r E4 G4 | r C#5 E4 |
  r D4 F#4 | r A4 D5 | r B4 G4 | r G4:2 | r D4 F#4 | r G#4:2 | r G4:2 | r F#4 A4 |
  r B4 F#4 | r G4:2 | r F#4:2 | r G4:2 | r F#4 A4 | r G4:2 | r F#4 D4 | r:3 ''')
p.part('left', stem='piano', sound=PIANO, vel=42, pan=-.14)
p.waltz('left', low=43, near=57, bars=(8, 45), thin=(15, 19, 23, 31, 39, 44)); p.waltz('left', low=43, near=55, bars=(45, 47), thin=(45, 46), vel=-6)

def main():
    return build(p, dict(box=-3, piano=0), 'right', 'left', ['box', 'piano'], one=True, target=-20.5,
                 curves=dict(box=[(20, -60), (300, -6), (700, 0), (2500, -1), (5000, -7), (9000, -16), (16000, -40)]), wets=dict(box=.24), widths=dict(box=.8))
if __name__ == '__main__': main()
