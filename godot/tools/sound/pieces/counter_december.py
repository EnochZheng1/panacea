#!/usr/bin/env python3
"""
The counter in December: "Silent Night" (Franz Gruber, 1818), twice through in C, which everybody in Mulberry street knew by then. Its first four notes are
sol, la, sol, mi. The jingle's are sol, fi, sol, mi. In a December when nobody has died of the bottle that year and nothing was printed that wasn't so, the
box plays the hymn (right_note). In any other it plays what's on the bottle (wrong_note), every time those notes come round.
The first verse is the box by itself; the second has the piano's right hand in it, a sixth under. Stems: bed (the piano upstairs), right_note, ?wrong_note, sleigh, fair, shade.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('counter_december', meter=3, bpm=80, rubato=.03)
p.chords('''
  C | C | C | C | G7 | G7/D | C | C | F | F/A | C | C/E | F | F/A | C | C | G7 | G7/B | C | C | C/E | G7/D | C | C |
  C | C | C/E | C | G7 | G7/D | C | C7 | F | F/A | C | C/E | F | F/A | C | C | G7 | G7/B | Am | C/G | C/E | G7/D | C | C ''')
TUNE = '''G4:1.5 {0}:.5 G4 | E4:3 | G4:1.5 {0}:.5 G4 | E4:3 | D5:2 D5 | B4:3 | C5:2 C5 | G4:3 | A4:2 A4 | C5:1.5 B4:.5 A4 | G4:1.5 {0}:.5 G4 | E4:3 |
  A4:2 A4 | C5:1.5 B4:.5 A4 | G4:1.5 {0}:.5 G4 | E4:3 | D5:2 D5 | F5:1.5 D5:.5 B4 | C5:3_ | E5:2 r | {1} | G4:1.5 F4:.5 D4 | C4:3_ | C4:2 r |'''
SIXTH = '''E4:1.5( {0}:.5( E4( | C4:3( | E4:1.5( {0}:.5( E4( | C4:3( | F4:2( F4( | D4:3( | E4:2( E4( | E4:3( | F4:2( F4( | A4:1.5( G4:.5( F4( | E4:1.5( {0}:.5( E4( | C4:3( |
  F4:2( F4( | A4:1.5( G4:.5( F4( | E4:1.5( {0}:.5( E4( | C4:3( | F4:2( F4( | D5:1.5( B4:.5( G4( | E4:3_( | G4:2( r | E4( C4( G3( | D4:1.5( D4:.5( B3( | C4:3( | r:3 '''
for name, la, fa in (('right_note', 'A4', 'F4'), ('wrong_note', 'F#4', 'D#4')):
    p.part(name, sound=MUSICBOX, vel=58, pan=.2, loose=.004, swell=.05)
    p.write(name, TUNE.format(la, 'C5 G4 E4') + TUNE.format(la, 'C5 G4 E4').rstrip('| \n'), up=12)
    p.part(name + '_hand', stem=name, sound=PIANO, vel=52, pan=.08, loose=.014, swell=.2)
    p.write(name + '_hand', 'r:3|' * 24 + SIXTH.format(fa))
p.part('left', stem='bed', sound=PIANO, vel=42, pan=-.12)
p.waltz('left', low=45, near=58, thin=(1, 3, 7, 15, 22, 23, 47)); p.at = 0
# a sleigh, going by twice: far off, then under the window, then far off
p.part('bells', stem='sleigh', sound=TINKLE, vel=40, pan=-.4, loose=.006, swell=0)
for a, n in ((16 * 3, 24), (40 * 3, 22)):
    for k in range(n * 2):
        u = (k + .5) / (n * 2)
        for x, v in ((86, 0), (91, -8)): p.parts['bells'].notes.append(Note((a + k * .5) % 144, .2, x, int(12 + 34 * np.sin(np.pi * u) ** 1.5 + v - (6 if k % 2 else 0))))
p.part('fiddle', stem='fair', sound=VIOLIN, vel=40, pan=-.35, loose=.02)
p.line('fiddle', 'G4', 'F5', against=('left', 'right_note_hand'), bars=(24, 47), slots=[[3], [2, 1]], hold=2)
p.part('clarinet', stem='fair', sound=CLARINET, vel=36, pan=.35, loose=.02)
p.line('clarinet', 'C4', 'A4', against=('left', 'fiddle', 'right_note_hand'), bars=(4, 47), slots=[[3], [2, 1]], hold=2)
p.part('organ', stem='shade', sound=REED, vel=40, loose=.03, swell=.3)
p.pad('organ', 'E3', 'D4', against=('left', 'right_note_hand'), voices=2)

HEARD = ['bed', 'right_note', 'sleigh']
def main():
    from counter_spring import CURVES
    box = [(20, -40), (110, -3), (300, 0), (2500, -1), (5000, -7), (9000, -16), (16000, -40)]
    return build(p, dict(right_note=0, wrong_note=0, bed=-4.5, sleigh=-13, fair=-7, shade=-6), 'right_note', 'left', HEARD, states=('bed',), mono=('bed', 'shade'), together=['right_note', 'right_note_hand', 'left', 'fiddle', 'clarinet'], target=-20.5,
                 curves=dict(CURVES, right_note=box, wrong_note=box, sleigh=[(20, -60), (800, -10), (2500, 0), (6000, -6), (12000, -24)]), wets=dict(sleigh=.35, fair=.2, shade=.2, right_note=.2, wrong_note=.2), sour=(67, 69))
if __name__ == '__main__': sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); main()
