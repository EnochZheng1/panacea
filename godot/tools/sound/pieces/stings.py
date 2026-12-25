#!/usr/bin/env python3
"""
Four notes over the top of whatever else is going on. good: a cornet, for a page that's pleased with you. goal: a piccolo and bells, and it has the right note in it.
year: tuba and drum, for another one. tuttle: a tuba, sol fi sol, and he doesn't finish it; tuttle_paid: he does. (There's none for a death. There's the bell.)
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

BRASS = [(20, -40), (45, -4), (90, 0), (900, 0), (1600, -3), (3000, -8), (6000, -18), (12000, -36), (16000, -50)]
def one(name, bpm, chords, level, *parts, wet=.25, curve=BRASS):
    p = Piece('sting_' + name, meter=3, bpm=bpm, rubato=0); p.chords(chords)
    for k, (sound, vel, pan, text) in enumerate(parts): p.part(f'p{k}', stem='all', sound=sound, vel=vel, pan=pan, loose=.008, swell=0); p.write(f'p{k}', text)
    out = os.environ.get('OUT', ASSETS); x = render(p, tempfile.mkdtemp(), ['all'], loop=False, curve=curve, wet=wet)['all']
    # as loud as its loudest four tenths of a second, and no longer than it's heard
    n = int(.4 * SR); c = np.cumsum(np.concatenate([[0], (x ** 2).sum(1)])); x = x * db(level + .7 - 10 * np.log10((c[n:] - c[:-n]).max() / n))
    e = np.abs(x).max(1) > db(-60); x = x[:len(x) - np.argmax(e[::-1]) + 400]; x[-800:] *= np.linspace(1, 0, len(x[-800:]))[:, None]
    print(f'{p.name}: {len(x) / SR:.1f} s, {save(x, f"{out}/{p.name}.ogg", q=2) / 1e3:.0f} kB, peak {20 * np.log10(np.abs(x).max()):.1f}')

def main():
    one('good', 126, 'C | C | C', -17, (CORNET, 72, .1, "G4:1.5 F#4:.5 G4 | E5:2> r | r:3"), (CORNET, 54, -.2, "r:3 | [G4 C5]:2 r | r:3"), (TUBA, 66, 0, "r:3 | C3' G2' r | r:3"), (DRUMS, 34, 0, "r:3 | D2 D2:.5 D2:.5 r | r:3"))
    one('goal', 120, 'C | C | C', -17, (PICCOLO, 62, .15, "G5:1.5 A5:.5 G5 | E5:2 r | r:3"), (GLOCK, 44, .3, "G5:1.5 A5:.5 G5 | [E5 G5 C6]:2* r | r:3"), (CLARINET, 48, -.2, "r:3 | [G4 C5]:2.5 r:.5 | r:3"), (TUBA, 56, 0, "r:3 | C3:1.5 r:1.5 | r:3"))
    one('year', 92, 'Bb | Bb | Bb', -17, (TUBA, 76, 0, "F2:1.5 E2:.5 F2 | D3:2> Bb2 | r:3"), (DRUMS, 48, 0, "C2:1.5 C2:.5 C2 | C2:2> r | r:3"), (TROMBONE, 52, -.2, "r:3 | [F3 Bb3]:3 | r:3"))
    one('tuttle', 72, 'Dm | Dm', -19, (TUBA, 60, -.1, "A2:1.5( G#2:.5( A2( | r:3"))
    one('tuttle_paid', 72, 'Dm | D | D', -19, (TUBA, 60, -.1, "A2:1.5( G#2:.5( A2( | F#3:3( | r:3"), (REED, 40, 0, "r:3 | [A3 D4]:3( | r:3"))
if __name__ == '__main__': main()
