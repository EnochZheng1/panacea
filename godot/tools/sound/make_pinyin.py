#!/usr/bin/env python3
"""
How every Chinese character that the game prints is said, one line to a syllable: writes the table in scripts/UI/Pinyin.cs over again.
Run it whenever a string has been added to sim-cs/Panacea.Slice/Languages (YEARTEST says when it's needed). It wants pypinyin:

    python3 -m venv /tmp/v && /tmp/v/bin/pip install pypinyin && /tmp/v/bin/python make_pinyin.py

A character that's said in two ways is given the one that it has most often here.
"""
import collections, glob, json, os, re, sys, textwrap
from pypinyin import pinyin, Style
HERE = os.path.dirname(os.path.abspath(__file__)); CS = HERE + '/../../scripts/UI/Pinyin.cs'
han = lambda ch: '\u3400' <= ch <= '\u9fff'
c = collections.defaultdict(collections.Counter)
texts = [s for f in sorted(glob.glob(HERE + '/../../../sim-cs/Panacea.Slice/Languages/zh-*.json')) for s in json.load(open(f, encoding='utf8')).values()]
# (and what's made up as it goes: numbers in words, and what the words are put together with)
texts += re.findall('[\u3400-\u9fff]+', open(HERE + '/../../../sim-cs/Panacea.Slice/Lang.cs', encoding='utf8').read())
for s in texts:
    py = pinyin(s, style=Style.TONE3, neutral_tone_with_five=True, errors=lambda x: [[y] for y in x])
    if len(py) != len(s): sys.exit(f'{len(py)} for {len(s)}: {s}')
    for ch, p in zip(s, py):
        if han(ch): c[ch][p[0].replace('ü', 'v')] += 1
by = collections.defaultdict(list)
for ch, k in c.items(): by[k.most_common(1)[0][0]].append(ch)
if any(not re.fullmatch('[a-z]+[1-5]', p) for p in by): sys.exit('not said: ' + str([(p, v) for p, v in by.items() if not re.fullmatch('[a-z]+[1-5]', p)]))
rows = textwrap.wrap(' '.join(p + ':' + ''.join(sorted(by[p])) for p in sorted(by)), 150)
s = open(CS, encoding='utf8').read()
i, j = s.index('"""') + 4, s.index('\t\t""";')
open(CS, 'w', encoding='utf8').write(s[:i] + ''.join(f'\t\t{r}\n' for r in rows) + s[j:])
tot = sum(sum(k.values()) for k in c.values())
print(sum(map(len, by.values())), 'characters,', len(by), 'syllables;', f'{sum(k.most_common(1)[0][1] for k in c.values()) / tot:.1%} of all that is printed is said the usual way')
