#!/usr/bin/env python3
"""Cuts the three Chinese typefaces that the game ships from the two that they come from.

  tools/build_zh_fonts.py NotoSerifSC[wght].ttf LXGWWenKai-Regular.ttf

Each is cut down to the 6,763 characters of GB 2312 (so that a player may give the shop any ordinary name) and to
whatever else the translation uses, with no Latin letters or figures: those come from the English faces. The line is
made as deep as the English line, so that a screen is laid out alike in both. Both sources are under the SIL Open
Font License, which asks that a changed font has a name of its own: these are Panacea Song, Panacea Song Black and
Panacea Kai. Needs fonttools."""
import glob, json, os, sys
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

here = os.path.dirname(os.path.abspath(__file__))
root = os.path.join(here, "..", "..")
out = os.path.join(here, "..", "assets", "fonts")

chars = set("　、。〈〉《》「」『』【】〔〕〖〗·—–…‘’“”！（），．：；？～￥☞☜①②③④⑤⑥⑦⑧⑨⑩")
for hi in range(0xB0, 0xF8):
    for lo in range(0xA1, 0xFF):
        try:
            chars.add(bytes([hi, lo]).decode("gb2312"))
        except UnicodeDecodeError:
            pass
for path in glob.glob(os.path.join(root, "sim-cs", "Panacea.Slice", "Languages", "zh-*.json")):
    for value in json.load(open(path, encoding="utf-8")).values():
        chars.update(value)
chars = {c for c in chars if ord(c) > 0x7F}


def cut(font, name, file, ascent, descent):
    opt = subset.Options()
    opt.layout_features = ["ccmp", "locl", "mark", "mkmk"]
    opt.name_IDs = [0, 13, 14]
    opt.notdef_outline = True
    opt.hinting = False
    opt.drop_tables += ["vhea", "vmtx", "VORG", "DSIG", "BASE", "meta"]
    s = subset.Subsetter(opt)
    s.populate(unicodes=[ord(c) for c in chars])
    s.subset(font)
    em = font["head"].unitsPerEm
    up, down = round(em * ascent), -round(em * descent)
    font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap = up, down, 0
    o = font["OS/2"]
    o.sTypoAscender, o.sTypoDescender, o.sTypoLineGap, o.usWinAscent, o.usWinDescent = up, down, 0, up, -down
    for i, text in {1: name, 2: "Regular", 3: name + " 1.0", 4: name, 5: "Version 1.0", 6: name.replace(" ", "")}.items():
        font["name"].setName(text, i, 3, 1, 0x409)
    path = os.path.join(out, file)
    font.save(path)
    have = set(font.getBestCmap())
    lost = sorted(c for c in chars if ord(c) not in have)
    print(f"{file}: {len(have)} characters, {os.path.getsize(path) / 1e6:.1f} MB" + (f"; not in it: {''.join(lost)}" if lost else ""))


song, kai = sys.argv[1], sys.argv[2]
cut(instancer.instantiateVariableFont(TTFont(song), {"wght": 500}), "Panacea Song", "PanaceaSong-Regular.ttf", 0.94, 0.30)
cut(instancer.instantiateVariableFont(TTFont(song), {"wght": 900}), "Panacea Song Black", "PanaceaSong-Black.ttf", 0.96, 0.27)
cut(TTFont(kai), "Panacea Kai", "PanaceaKai-Regular.ttf", 0.94, 0.30)
