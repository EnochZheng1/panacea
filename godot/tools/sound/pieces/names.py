#!/usr/bin/env python3
"""
The names, and then what became of everybody: the tune by itself, with one finger, in D minor. The second time there are single notes under it. It's
played once, and it stops when there's nobody left to play it for. Stem: tune (the piano upstairs).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('names', meter=3, bpm=52, rubato=.06)
p.chords('Dm | Dm | Gm/Bb | Gm | Dm/A | E7/G# | A7 | Dm | Dm | Dm/F | Gm/Bb | Gm | Dm/A | Bb | A7 | Dm | Dm | Dm ')
p.part('tune', sound=PIANO, vel=46, loose=.03, swell=.25)
p.write('tune', '''
  A4:1.5( G#4:.5( A4( | F5:2( E5( | D5:1.5( C#5:.5( D5( | Bb4:2( D5( | A4:1.5( G#4:.5( A4( | D5:2( B4( | C#5:1.5( D5:.5( E5( | D5:3( |
  A4:1.5( G#4:.5( A4( | F5:2( E5( | D5:1.5( C#5:.5( D5( | Bb4:2( D5( | F5:1.5( E5:.5( D5( | F4:2( D5( | C#5:1.5( Bb4:.5( E4( | D4:3( | r:3 | A4:3( ''')
p.part('low', stem='tune', sound=PIANO, vel=30, loose=.03, swell=.2)
p.write('low', 'r:3|' * 8 + 'D3:3 | A2:3 | Bb2:3 | G2:3 | A2:3 | Bb2:3 | A2:3 | D2:3 | r:3 | r:3 ')
HEARD = ['tune']
def main():
    return build(p, dict(tune=0), 'tune', 'low', HEARD, states=('tune',), mono=('tune',), loop=False, target=-24, wets=dict(tune=.26))
if __name__ == '__main__': main()
