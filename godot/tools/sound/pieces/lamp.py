#!/usr/bin/env python3
"""
A letter, by the lamp: E minor, very slow, one hand and an organ that breathes twice a phrase. It has to go under reading, so it leaves
more out than it puts in; the middle is in the major, for whatever was meant kindly. A B A', 26 bars.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('lamp', meter=3, bpm=60, rubato=.05)
p.chords('Em | Em | Em/G | G | Am | Am/C | B7 | Em | C | G/B | Am | Em/G | F#m7b5 | B7/D# | Em | D7 | G | D/F# | C/E | G/D | Am/C | B7 | Em | Am/E | Em | Em ')
p.part('tune', sound=PIANO, vel=48, pan=.06, loose=.03, swell=.25)
p.write('tune', '''
  B4:2_ A#4( | B4:3( | G4:2_ A4( | B4:3( | C5:2_ B4( | A4:3( | F#4:2_ A4( | G4:3( |
  E5:2_ D#5( | D5:3( | C5:2_ B4( | B4:3( | A4:2_ C5( | B4:3( | E4:2_ G4( | F#4:3( |
  D5:2_ C#5( | D5:3( | G4:2_ C5( | B4:3( | E4:2_ A4( | D#4:3( | E4:3( | r:3 | G4 F#4( E4( | r:3 ''')
p.part('low', stem='tune', sound=PIANO, vel=36, pan=-.1, loose=.03, swell=.2)
for i in range(0, 24, 2):
    b = chord(p.harmony[i][0])[1]; p.parts['low'].notes.append(Note(i * 3 + 1, 1.95, min((x for x in range(35, 54) if x % 12 == b), key=lambda x: abs(x - 43)), 36))
p.part('organ', stem='bed', sound=REED, vel=34, loose=.04, swell=.4)
p.pad('organ', 'G3', 'E4', against=('tune',), voices=2, hold=2, bars=(0, 24))
HEARD = ['bed', 'tune']
def main():
    return build(p, dict(tune=0, bed=-7), 'tune', None, HEARD, states=(), mono=('bed', 'tune'), target=-23, curves=dict(bed=[(20, -40), (100, -4), (200, 0), (600, 0), (1500, -8), (3000, -16), (8000, -40)]), wets=dict(tune=.22, bed=.25))
if __name__ == '__main__': main()
