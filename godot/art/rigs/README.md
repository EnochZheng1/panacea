# Puppets

Everybody in the game is a woodcut in layers (`art/templates/wc/NAME.body.svg`). A file here, `NAME.json`, says which
shapes of the drawing make which piece of a paper puppet, and where the pieces are pinned; `scripts/Year/Puppet.cs`
moves them. Whoever has no file is moved about in one piece.

```
node tools/rig_index.mjs wc_kraus /tmp/kraus.png     every shape with its number and box, and a picture with the numbers on
RIG_LOOK=/tmp python3 tools/build_rigs.py --look wc_kraus     cuts it, and a strip of poses to look at (/tmp/rig_wc_kraus.png)
tools/film.sh /tmp/k.mp4 28 --year --puppets wc_kraus,wc_feeney     (after an --import) films them going through everything
```

- `pieces` are in the order of the paint, from the back. Every shape has to be in exactly one of them (the tool says which
  aren't). `items` are numbers from `rig_index`: `"20-25,41,48"`; `"2#1"` is the second subpath of shape 2. `"36/12"` is the thirteenth thing
  inside the group 36, and `"36/12-15"` the four from there, for a group that has to go to several pieces.
- `pivot` is where a piece is pinned (the neck, a shoulder, an elbow, the crown of a hat); `parent` is what it's pinned to.
- The names that `Puppet` knows: `shadow`, `legs`, `torso` (pinned at the waist), `head` (at the neck), `hat`, `brows`,
  `eyes`, `pupils`, `face` (nose and wrinkles), `mouth` (the shut mouth), `stache`, `arm_l` / `arm_r` (the arm that is on
  the left / right of the picture, pinned at the shoulder), `fore_l` / `fore_r` (from the elbow, with the hand; its
  parent is the arm). Anything else (`hair`, `baby`, `child`, `bag`, `skirt`, `chair`) moves with its parent.
- A forearm has `hand`: the middle of the palm, where a thing that's held goes.
- `eyes` (the list outside `pieces`) says where the lids are to be drawn when they blink: `at` the middle, `w`, `h`.
  Leave it out if the eyes are shut or can't be seen.
- `mouth` says where an open mouth is drawn, and how wide the shut one is; `under` is the piece it goes behind, if there's
  a moustache or a beard over it; `skin` is the color round it, if that isn't paper.
- What moves must have something behind it. If a hole shows when an arm goes up or a head goes over, put more of the
  drawing in the piece behind, or draw the missing bit in with `draw` on a piece: `[{"tag":"path","d":"…","fill":"#efece4"}]`.
- Figures made out of another one (`_b`, `_c`, some of the mothers) are one stretched group in the drawing. Both tools open
  that group, and number its shapes with the rest, in the order of the paint; so they can be cut like anybody else. A rig
  that has the shapes of such a figure written out again in `draw`, or leaves it in one piece, was made before they did:
  cut it properly.
- A child on his feet is a piece of his own (`child`, pinned at his feet), and a baby in arms is `baby`, on the arm.
