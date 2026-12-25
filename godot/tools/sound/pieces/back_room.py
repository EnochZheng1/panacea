#!/usr/bin/env python3
"""
The back room: on tiptoe, in G minor. A clarinet over plucked strings, and a drop of something falling into something else.

The form is A A' B A, and four bars at the end in which nobody plays the tune but the glass has its first four notes. B is held notes, in the
major: an hour of nothing but short ones would be unbearable. Stems: bed (plucked bass and violas), tune, glass; and two that
aren't heard until they're poured: opium (an organ, holding on) with the laudanum, coca (a banjo that can't keep still) with the coca.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('back_room', meter=4, bpm=96, rubato=.018)
p.chords('''
  Gm | Gm | Cm | D7/F# | Gm | Eb | D7 | Gm |
  Gm | Gm/Bb | Cm | D7/F# | Gm | Eb | A7/C# D7 | Gm |
  Bb | F7/A | Gm | D7/F# | Eb | Bb/D | Cm6 | D7 |
  Gm | Gm | Cm | D7/F# | Gm | Eb | D7 | Gm |
  Gm | Gm/F | Eb | D7 ''')

p.part('tune', sound=CLARINET, vel=56, loose=.012, swell=.14)
A = '''
  D5:.5' C#5:.5' D5' Bb4' r | D5:.5' C#5:.5' D5' G5' r | Eb5:.5' D5:.5' Eb5' C5' r | D5:.5' C5:.5' A4' F#4' r |
  D5:.5' C#5:.5' D5' Bb4' r | G4:.5' A4:.5' Bb4' Eb5' r | D5:.5' C#5:.5' C5' A4' F#4' | G4:1.5 r:2.5 |'''
p.write('tune', A + '''
  D5:.5' C#5:.5' D5' Bb4' r | D5:.5' C#5:.5' D5' Bb5' r | Eb5:.5' D5:.5' Eb5' G5' r | A5:.5' G5:.5' F#5' D5' r |
  G5:.5' F#5:.5' G5' D5' r | Eb5:.5' D5:.5' Eb5' Bb4' r | C#5:.5' D5:.5' E5' D5:.5' C5:.5' A4' | Bb4:.5' A4:.5' G4' r:2 |
  F5:3_ D5( | C5:1.5_ D5:.5_ Eb5:2 | D5:3_ Bb4( | A4:1.5_ Bb4:.5_ C5:2 |
  Bb4_ Eb5_ G5:2 | F5:1.5_ Eb5:.5_ D5:2 | Eb5_ C5_ A4:2 | D5:.5' C#5:.5' D5' F#5' r |''' + A + 'r:4 | r:4 | r:4 | r:4')

p.part('bass', stem='bed', sound=PIZZ, vel=72, pan=-.1, swell=.08)
B = "G2 r D3 r | G2 r Bb2 r | C3 r G2 r | F#2 r A2 r | G2 r D3 r | Eb3 r Bb2 r | D3 r F#2 r | G2 D3 G2 r |"
p.write('bass', B + "G2 r D3 r | Bb2 r G2 r | C3 r Eb3 r | F#2 r D3 r | G2 r Bb2 r | Eb3 r C3 r | C#3 r D3 r | G2 D3 G2 r |"
        "Bb2 D3 F3 D3 | A2 C3 F3 C3 | G2 Bb2 D3 Bb2 | F#2 A2 D3 A2 | Eb3 G3 Bb3 G3 | D3 F3 Bb3 F3 | C3 Eb3 G3 A3 | D3 r D3 r |" + B +
        "G2 r Bb2 r | F2 r Bb2 r | Eb3 r Bb2 r | D3 C3 Bb2 A2")
p.part('chop', stem='bed', sound=PIZZ, vel=56, pan=.25, swell=.08)
for a, b, v in ((0, 16, 0), (24, 36, -3)): p.beat('chop', [(1, '2', .3), (1, '3', .3), (3, '2', .3), (3, '3', .3)], near=60, bars=(a, b), vel=v)
p.beat('chop', [(1, '3', .3), (3, '3', .3)], near=62, bars=(16, 24), vel=-8)

p.part('glass', sound=GLOCK, vel=36, pan=.4, loose=.004, swell=0)
G = 'r:3 G6 | r:4 | r:3 C7 | r:4 | r:3 D6 | r:4 | r:3 A6 | r:2 G6 D7 |'
p.write('glass', G + 'r:4 | r:3 Bb6 | r:4 | r:3 A6 | r:4 | r:3 G6 | r:4 | r:2 D6 G6 |'
        'r:4 | r:2.5 C7:.5 A6 | r:4 | r:2.5 D7:.5 C7 | r:4 | r:2.5 Bb6:.5 F6 | r:4 | r:2 D7 r |' + G +
        'D6:1.5 C#6:.5 D6:2 | Bb6:4 | G6:1.5 F#6:.5 G6:2 | F#6 A6 D7:2')

p.part('opium', sound=REED, vel=40, loose=.03, swell=.35)
p.pad('opium', 'F3', 'Eb4', against=('tune', 'bass'), voices=3, hold=2)
p.part('coca', sound=BANJO, vel=46, pan=-.4, loose=.006, swell=.1)
p.beat('coca', [(k * .25, str(1 + (0, 2, 1, 2)[k % 4]), .2) for k in range(14)], near=69)

HEARD = ['bed', 'tune', 'glass']
def main():
    return build(p, dict(tune=0, bed=-3, glass=-11, opium=-5, coca=-7), 'tune', 'bass', HEARD, mono=('bed', 'tune', 'opium'),
                 curves=dict(tune=MELLOW, glass=[(20, -40), (500, 0), (3000, -3), (6000, -9), (12000, -30)], opium=[(20, -40), (90, -6), (200, 0), (700, 0), (1500, -6), (3000, -14), (8000, -40)]))
if __name__ == '__main__': main()
