#!/usr/bin/env python3
"""
The label: the music box from the title page, wound once, and running down while there's something to be decided. It never gets to the end of the tune. Once, about fifty seconds.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

class Wound(Piece):
    def clock(s):
        # from 84 to the minute down to about 34, slowest at the end, as a spring is
        total = s.bars * s.meter; b = np.linspace(0, total, total * 48 + 1); bpm = 84 - 50 * (b / total) ** 1.7
        t = np.concatenate([[0], np.cumsum((60 / bpm[1:] + 60 / bpm[:-1]) / 2 * np.diff(b))]); return lambda x: np.interp(np.mod(x, total + 1e-9), b, t), t[-1]
    @property
    def samples(s): return int(s.clock()[1] * SR)
p = Wound('label', meter=3, bpm=60)
p.chords('D | D/F# | G | A7 | D/A | E7/G# | A7 | D | D | D/A | Em7/G | A7 | D | D | D ')
p.part('box', sound=MUSICBOX, vel=56, loose=.004, swell=0)
p.write('box', '''A5:1.5 G#5:.5 A5 | F#6:2 E6 | D6:1.5 C#6:.5 D6 | C#6:2 E6 | A5:1.5 G#5:.5 A5 | D6:2 B5 | C#6:1.5 D6:.5 E6 | D6:3 |
  A5:1.5 G#5:.5 A5 | F#6:2 A6 | G6:1.5 F#6:.5 G6 | E6:2 C#6 | A5:1.5( G#5:.5( A5( | F#6:3( | A5:1.5( G#5( r:.5''')
p.part('comb', stem='box', sound=MUSICBOX, vel=38, loose=.004, swell=0)
p.write('comb', 'D5 r F#5 | A5 r A5 | B4 r G5 | E5 r G5 | F#5 r D5 | G#5 r E5 | G5 r G5 | F#5 A5 r | D5 r F#5 | A5 r D5 | B4 r E5 | A4 r G5 | D5 r r | A5 r r | r:3 ')
def main():
    return build(p, dict(box=0), 'box', None, ['box'], one=True, loop=False, target=-22, curves=dict(box=[(20, -60), (300, -6), (700, 0), (2500, -1), (5000, -7), (9000, -16), (16000, -40)]), wets=dict(box=.24))
if __name__ == '__main__': main()
