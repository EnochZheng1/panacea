"""Scenery in the house woodcut style: the inks, gouges and the unsteady edge are the game's own (tools/build_woodcut.py), with a tone for each plane."""
import re, sys, random, math, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'tools')); sys.dont_write_bytecode = True
import build_woodcut as bw
HERE = os.path.dirname(os.path.abspath(__file__))
INK, PAPER = bw.INK, bw.PAPER
def mix(t, a=INK, b=PAPER):
    A = [int(a[i:i+2], 16) for i in (1, 3, 5)]; B = [int(b[i:i+2], 16) for i in (1, 3, 5)]
    return '#%02x%02x%02x' % tuple(round(x*t + y*(1-t)) for x, y in zip(A, B))
def defs(ink=INK, paper=PAPER, wob=3.0, freq=0.05, speck=9.2, pitch=5.0, pw=1.6):
    d = bw.DEFS.replace(INK, ink).replace(PAPER, paper)
    d = d.replace('../../assets/fonts', '../../../assets/fonts')
    d = d.replace('baseFrequency="0.028"', f'baseFrequency="{freq}"').replace('scale="6"', f'scale="{wob}"').replace('-14 0 0 0 9.6', f'-14 0 0 0 {speck}')
    d = d.replace('width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(-30)"', f'width="{pitch}" height="{pitch}" patternUnits="userSpaceOnUse" patternTransform="rotate(-30)"')
    d = d.replace('width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(32)"', f'width="{pitch}" height="{pitch}" patternUnits="userSpaceOnUse" patternTransform="rotate(32)"')
    d = d.replace(f'<rect width="7" height="7" fill="{ink}"/><path d="M0,3.5 L7,3.5" stroke="{paper}" stroke-width="2.1"/>', f'<rect width="{pitch}" height="{pitch}" fill="{ink}"/><path d="M0,{pitch/2} H{pitch}" stroke="{paper}" stroke-width="{pw}"/>')
    d = d.replace(f'<rect width="7" height="7" fill="{ink}"/><path d="M0,3.5 L7,3.5" stroke="{paper}" stroke-width="1.8"/>', f'<rect width="{pitch}" height="{pitch}" fill="{ink}"/><path d="M0,{pitch/2} H{pitch}" stroke="{paper}" stroke-width="{pw*0.85:.2f}"/>')
    return d
def save(name, w, h, body, carve=True, under='', **kw):
    f = '<g filter="url(#carve)">' if carve else '<g>'
    open(f'{HERE}/src/{name}.svg', 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">\n{defs(**kw)}\n{under}\n{f}\n<rect width="{w}" height="{h}" fill="none"/>\n{body}\n</g></svg>\n')
def poly(p, c='k', extra=''): return f'<path class="{c}" d="M' + ' L'.join(f'{x:.1f},{y:.1f}' for x, y in p) + f' Z" {extra}/>'
def rect(x, y, w, h, c='k', extra=''): return f'<path class="{c}" d="M{x},{y} h{w} v{h} h{-w} Z" {extra}/>'
def line(d, w=1.6, c='ln', extra=''): return f'<path class="{c}" d="{d}" stroke-width="{w}" {extra}/>'
def box(x, y, w, h, sw=2, fill='p'): return rect(x, y, w, h, fill) + line(f'M{x},{y} h{w} v{h} h{-w} Z', sw)
