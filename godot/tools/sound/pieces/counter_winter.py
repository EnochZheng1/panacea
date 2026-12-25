#!/usr/bin/env python3
"""
The Green Bottle: the counter, in winter. A slow waltz in D minor, for the piano in the flat over the shop.

The tune begins with four notes that are the whole score's: A, G sharp, A, and up to F. Say 'Pan-a-ce-a' to them. They come back
as a march, a galop, a rag and an advertisement; here they're only somebody practising upstairs.

Stems, all of one length, played together:  bed (the left hand)  tune (the right)  frost (a music box, answering)
fair (a fiddle and a clarinet, when things are going well)  shade (a reed organ and a cello, when they aren't)
bed and tune are made three times over, as the piano goes out of tune.
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('counter_winter', meter=3, bpm=92, rubato=.035)
p.chords('''
  Dm | Dm/F | Gm/Bb | Gm | Dm/A | E7/G# | A7 | Dm |
  Dm | Dm/F | Gm/Bb | C7 | F | Bb | Gm6 | A7 |
  F | F/A | C7/E | C7 | Dm | Gm | C7 | F A7 |
  Dm | Dm/F | Gm/Bb | Gm | Dm/A | Bb | A7 | Dm |
  Dm | Dm7/C | Bb | A7 ''')

p.part('left', stem='bed', sound=PIANO, vel=44, pan=-.12)
p.waltz('left', low=43, near=58, thin=(7, 15, 31, 32, 33, 34, 35))

p.part('right', stem='tune', sound=PIANO, vel=62, pan=.12, loose=.014, swell=.2)
p.write('right', '''
  A4:1.5_ G#4:.5 A4 | F5:2_ E5( | D5:1.5_ C#5:.5 D5 | Bb4:2_ D5( |
  A4:1.5_ G#4:.5 A4 | D5:2_ B4( | C#5:1.5_ D5:.5 E5 | D5:2 r |
  A4:1.5_ G#4:.5 A4 | F5:2_ A5 | G5:1.5_ F#5:.5 G5 | E5:2_ Bb4( |
  A4:1.5_ C5:.5 F5 | D5:2_ Bb4( | Bb4 A4( G4( | A4:3( |
  C5:1.5_ B4:.5 C5 | A5:2>_ G5 | G5:1.5_ F#5:.5 G5 | E5:2_ C5( |
  F5:1.5_ E5:.5 F5 | Bb5:2>_ A5 | G5 F5( E5( | F5:2_ E5( |
  A4:1.5_ G#4:.5 A4 | F5:2_ E5( | D5:1.5_ C#5:.5 D5 | Bb5:2>~ G5 |
  A5:1.5_ G#5:.5 A5 | F5 D5( Bb4( | C#5:1.5_ D5:.5 E5( | D5:3 |
  r:3 | r:3 | D4:2( F4( | E4:2( r ''')
# the second hand's thumb: a note or two under the tune where it stands still
p.part('thumb', stem='tune', sound=PIANO, vel=42, pan=.06)
p.write('thumb', '''
  r:3 | r F4 A4 | r:3 | r F4:0.0 G4:2 | r:3 | r G#4:2 | r:3 | r A4 F4 |
  r:3 | r A4 D5 | r:3 | r G4:2 | r:3 | r F4:2 | r:3 | r E4 C#4 |
  r:3 | r C5:2 | r:3 | r G4 Bb4 | r:3 | r D5:2 | r:3 | r A4 C#5 |
  r:3 | r F4 A4 | r:3 | r D5:2 | r:3 | r:3 | r:3 | r F4 A4 |
  r:3 | r:3 | r:3 | r:3 '''.replace('F4:0.0 ', ''))

p.part('box', stem='frost', sound=MUSICBOX, vel=46, pan=.35, loose=.004, swell=.05)
p.write('box', '''
  r:3 | r:3 | r:3 | r r D6:.5 Bb5:.5 | r:3 | r:3 | r:3 | r A5:.5 D6:.5 F6 |
  r:3 | r:3 | r:3 | r r G5:.5 E5:.5 | r:3 | r:3 | r:3 | r E6:.5 C#6:.5 A5 |
  r:3 | r:3 | r:3 | r G5:.5 Bb5:.5 E6 | r:3 | r:3 | r:3 | r:3 |
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 |
  A5:1.5 G#5:.5 A5 | F6:3 | D6:1.5 C#6:.5 D6 | A5:3 ''')

p.part('fiddle', stem='fair', sound=VIOLIN, vel=40, pan=-.4, loose=.02)
p.write('fiddle', '''
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r r A4 |
  D5:3_ | D5:2_ C5 | Bb4:3_ | Bb4:2_ G4 | C5:3_ | Bb4:2_ D5 | E5:2_ D5 | C#5:3 |
  A4:2_ C5 | F5:3_ | E5:2_ D5 | C5:3 | A4:2_ D5 | G5:3_ | Bb4:3_ | A4:2_ G4 |
  F4:3_ | A4:2_ C5 | Bb4:3_ | D5:3_ | F5:3_ | D5:3_ | G4:3_ | F4:3 |
  r:3 | r:3 | r:3 | r:3 ''')
p.part('clarinet', stem='fair', sound=CLARINET, vel=38, pan=.4, loose=.02)
p.write('clarinet', '''
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 |
  r F4' A4' | r A4' F4' | r D4' G4' | r E4' G4' | r F4' A4' | r F4' D4' | r D4' E4' | r E4' C#4' |
  r F4' A4' | r A4' C5' | r G4' Bb4' | r Bb4' G4' | r F4' A4' | r G4' Bb4' | r E4' G4' | r F4' E4' |
  r F4' A4' | r A4' F4' | r D4' G4' | r G4' D4' | r F4' A4' | r F4' D4' | r E4' G4' | r F4' D4' |
  r:3 | r:3 | r:3 | r:3 ''')

p.part('organ', stem='shade', sound=REED, vel=40, pan=0, loose=.03, swell=.3)
p.write('organ', '''
  [D3 A3]:3_ | [D3 A3]:3_ | [D3 G3]:3_ | [D3 Bb3]:3_ | [D3 A3]:3_ | [D3 G#3]:3_ | [C#3 G3]:3_ | [D3 A3]:3 |
  [D3 A3]:3_ | [D3 A3]:3_ | [D3 G3]:3_ | [E3 Bb3]:3_ | [F3 A3]:3_ | [F3 Bb3]:3_ | [E3 Bb3]:3_ | [E3 A3]:3 |
  [F3 A3]:3_ | [F3 C4]:3_ | [E3 C4]:3_ | [E3 Bb3]:3_ | [F3 A3]:3_ | [G3 Bb3]:3_ | [E3 Bb3]:3_ | [F3 A3]:2_ [E3 G3] |
  [D3 A3]:3_ | [D3 A3]:3_ | [D3 G3]:3_ | [D3 Bb3]:3_ | [D3 A3]:3_ | [D3 Bb3]:3_ | [C#3 G3]:3_ | [D3 A3]:3_ |
  [D3 A3]:3_ | [C3 A3]:3_ | [Bb2 F3]:3_ | [A2 E3]:3 ''')
p.part('cello', stem='shade', sound=CELLO, vel=46, pan=-.2, loose=.03, swell=.3)
p.write('cello', '''
  r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | r:3 | Bb3:3_ | A3:3 |
  r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | Bb3:3_ | A3:3_ | D3:3 | r:3 | r:3 | Bb2:3_ | A2:3 ''')

if __name__ == '__main__':
    out = os.environ.get('OUT', ASSETS)
    if proofread(p, 'right', 'left') and '--strict' in sys.argv: sys.exit(1)
    size = {}
    gain = dict(bed=1.5, tune=1.5, frost=.55, fair=.9, shade=.8)
    got = {}
    for level in (0, 1, 2):
        for s, x in render(p, out, ['bed', 'tune'] if level else None, level=level).items(): got[f'{p.name}-{s}' + (f'-{level}' if s in ('bed', 'tune') else '')] = (s, x * gain[s])
    # what is heard when nobody is talking is -20 LUFS in the files; the game turns the whole of the music down from there
    up = 10 ** ((-20 - loudness(sum(got[f'{p.name}-{s}'][1] for s in ('bed-0', 'tune-0', 'frost')))) / 20)
    for n, (s, x) in got.items(): size[n] = save(x * up, f'{out}/{n}.ogg', q=2, mono=s in ('bed', 'tune', 'shade'))
    for k, v in size.items(): print(f'  {k:28} {v / 1e6:.2f} MB')
    print(f'  all of it {sum(size.values()) / 1e6:.2f} MB; {p.samples} samples each; gain {20 * np.log10(up):.1f} dB')
