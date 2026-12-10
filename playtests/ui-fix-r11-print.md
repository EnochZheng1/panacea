# Round-11 fix pass · print, proof and keyboard

The print, proof and keyboard agent's fixes for review round 11 (`playtests/round11/SUMMARY.md` items 2, 3 (display) and
4, and the low-vision, keyboard, gentle, commuter and min-maxer reports). Files changed are listed at the end, with what
other files still need.

Everything measured here is in `/tmp/claude-0/s/262908319953/scratchpad/r11fix/print/`:

- `before/` (the build as reviewed) and `final/` (this build), each with `REGULAR/`, `LARGE/` and `LARGER/`: 22 screens a
  size (the title page, two editions, the proof in five months, every drawer, the menu and the settings), each with its
  type check (`-- --typecheck`) beside it as a `.txt`. `suite.sh` takes one size, `all.sh` all three.
- `keys.py`: the keyboard items, driven with `key` actions only (the script refuses any other action); results in
  `keys/REGULAR.txt`, `keys/LARGE.txt`, `keys/LARGER.txt`, with screenshots.
- `scenes.py` (the danger notes and the formula book), `claimclick.py` (the claim list), `firstclick3.py` (the first
  click), with their results beside them. `verify.sh` runs the lot, one game at a time, into `verify.log`.

## 1. TEXT SIZE reaches the controls

> "TEXT SIZE does not reach the controls. At LARGER the drawer tabs are still 8 px caps, ALL THE REGULARS is 8 px, the
> claim slugs about 7 px, MORE CLAIMS BELOW 7 px white-on-black, the Hobart's +8/+32 buttons about 6 px, and the formula
> −5c/+5c about 6 px." (low-vision #1; keyboard #9, min-maxer #13)

Round 9 left the woodtype (Rye) out of the setting: its floor was 0 at every size. It now has one, in one place
(`LargePrint.WoodFloors`): **13 px at LARGE and 15 px at LARGER**, for every ticket, tab, slug and woodtype label,
whoever built it. Rye's capitals are 0.76 em, so the smallest ticket's capitals go from 8.4 px to 9.9 and 11.4 px, a
little over the x-height of the body type beside them (7.7 and 8.6 px). The type check now counts tickets under the
floor:

| Screen (LARGER)                | Tickets | Smallest before | Smallest after | Under the floor |
| ------------------------------ | ------- | --------------- | -------------- | --------------- |
| Proof, heavy month             | 13      | 11 px           | 15 px          | 0               |
| SUPPLIES (the +8 / +32 marks)  | 56      | 11 px           | 15 px          | 0               |
| FORMULA (−5c / +5c, the jars)  | 21      | 11 px           | 15 px          | 0               |
| Letters (the reply tickets)    | 16      | 11 px           | 15 px          | 0               |
| THE STILL, VENTURES, THE BOOKS | 14–16   | 11 px           | 15 px          | 0               |

0 tickets under the floor on all 44 screens at LARGE and LARGER, and **0 type-check problems on all 66** (the check now
also reports a ticket whose words are wider than the ticket, and anything run past the side of its drawer).

Where a row of tickets no longer fits at the size, it is laid out again rather than left small:

- **The drawer tabs** are two rows of three at the larger sizes (THE STILL, FORMULA, SUPPLIES / VENTURES, BOOKS, TYPE
  CASE).
- **The type case is a drawer at the larger sizes.** Five sizes of space and ten claims do not fit the bench at 15 px.
  TYPE CASE opens like the other tools, over the proof, with the space tickets and their rates ("¼ COL · $3.00"), every
  claim, both explanatory sentences in full, and the notice "as it will be set" beside them
  (`final/LARGER/21_type.png`). At REGULAR the case is on the bench as before.
- **ALL THE REGULARS** says how many at the larger sizes ("ALL FOURTEEN REGULARS ▸"), in place of the line under the
  heading that the figures' hats covered.
- The wall cards (THE ALMANAC) and the jars' prices are drawn at the size too.

In drawers I do not own, a ticket set larger that makes its row wider than the drawer is stepped back by the fitting
pass (`LargePrint.Overflows`); none needed it on the 22 screens. **Cannot scale:** nothing found among tickets. The one
piece of hand-drawn woodtype not set through the text size is the 6 px "DR. ——" on the still's engraved bottle
(`StillBench.cs`), which is art, not a control.

## 2. LARGER drops nothing

> "LARGER removes information instead of reflowing it … THE WORKS line 'Last month: took $16.80 …'; the 'YOUR SPACE'
> ad preview; the type-case lines 'Rates: …' and 'Bolder type sells more, and the coroner reads it too.'; and two of the
> five counter cards" (low-vision #2; commuter #5, gentle #4, min-maxer #13)

The bench and the proof are laid out again for the larger sizes (`final/LARGER/06_proof_heavy.png`):

- **THE WORKS** has its last-month money line at every size. It is as tall as its lines; the post, the drawers and the
  lever stand from the foot of the bench, so they do not move from month to month.
- **YOUR SPACE and the rival notices** are back at LARGE and LARGER, in a column that scrolls like the others.
- **The rates and both sentences** are printed in the type case's drawer.
- **Five counter cards at every size.** The counter has room for four at LARGE and three at LARGER; a ticket lying on
  the counter's end ("TWO MORE ▸", "◂ THE FIRST THREE") brings up the rest, and ▶ past the last card does the same.
- **NOTES FOR THE PROPRIETOR** has the whole middle column: THE MONTH SO FAR is a slip on the bench at the larger
  sizes. In the heavy month the box showed about 3 lines at LARGER; it now shows 8, **and the risk note is always
  first** (it was second, under the fold).

The footer still drops the month at LARGER when letters are waiting. That is `Main.cs` (see the end).

## 3. Notes that stay on the screen, and the first click

> "The tooltip on the '7 CRAVING' tag is a single line 2,691 px wide." (commuter #1) "The suspicion tooltip at LARGER
> runs off the right edge of the screen and is cut mid-word." (low-vision #4) "Sometimes the first click on a control
> after a scroll or a tooltip did nothing ('EMPTY THE GLASS', the first claim click)." (min-maxer #14)

These are one cause. The engine sets a tooltip on one line, in a small window of its own, and **that window takes the
next click made on anything under it**. Reproduced on the reviewed build: hover ENTER IT AS A NEW REMEDY until its
tooltip is up, click EMPTY THE GLASS under it: **3 first clicks of 3 lost** (`firstclick3.py`); the second click worked.

`KeyboardAid` (new, installed with the text-size hook, so it covers every screen and drawer) prints every control's
tooltip itself, on a slip set to a measure of about sixty characters and kept on the screen, and puts the engine's own
tooltip away before it is drawn. A slip takes no clicks.

| Check                                                | Before     | After      |
| ---------------------------------------------------- | ---------- | ---------- |
| The CRAVING note, REGULAR: width                     | 2,691 px   | 448 px     |
| The suspicion note, LARGER: width, and where it ends | off-screen | 561 px, on |
| First click on a control under a tooltip, lost       | 3 of 3     | 0 of 3     |

(`tip_craving_REGULAR.png`, `tip_suspicion_LARGER.png`.) The notes are set in roman, not the engine's italic: IM Fell's
swash italic capitals are hard to read in a note full of GRAVELY ILL and THE REGULARS.

## 4. The keyboard reaches everything shown

`keys.py`, with key presses only: **REGULAR 39 of 39, LARGE 41 of 41, LARGER 41 of 41** pass.

- **Scrolls.** Every scroll is watched as it enters the tree. One that has more than it shows and nothing in it to stop
  at (ALL THE REGULARS, THE BOOKS, a column of the proof) becomes a stop: ▲ ▼ move it a line, and at its end move on;
  Page Up, Page Down, Home and End move whatever scroll the control in hand is printed in, from anywhere in it. Driven:
  the notes column moved 98 px on two presses of ▼; End in THE BOOKS reaches "Jan 1885"; Page Down pages the regulars.
  A drawer that is all reading opens with the keyboard on its list.
- **The notes on focus.** The note of the control in hand is printed in a fixed place: the foot of the page, or its
  head when the control is at the foot. F1 puts the notes away and brings them back. What was hover-only is now a stop
  with a note: suspicion (what it means, what moved it), the regulars' health line (who is frail), the good name, and
  THE ASSAY (what each reading is). The counter's note is the regular in hand, with the looks key; a jar's is its price
  the ounce, its stock and what it is.
- **The mark.** One mark for every control, drawn over everything: a heavy rule (ink inside paper, so it shows on the
  page and on the black table) and a printer's fist at the corner. A tab printed in reverse because something is new
  can no longer be taken for it (`keys/LARGER_suspicion.png`, `keys/REGULAR_jar.png`).
- **The formula book.** The keyboard's instructions are printed under the mouse's. The arrows walk the shelf as a
  shelf (▼ goes to the jar below); the shelf is one stop for Tab; **the − and + keys change the price from anywhere in
  the book** (it was about 18 presses away; the ticket itself is now 1 press from a jar at the larger sizes, 4 at
  REGULAR); H pours half a measure without a chord.
- **The counter.** Enter on the regular in hand opens their page in THE REGULARS, set out in full; Escape returns to
  the counter. A click on a card or a figure does the same.
- **Shift+Tab in a drawer** went forwards (the lead's note): Tab's action matches Shift+Tab too. The previous-stop
  action is now matched first and exactly. The driver in this worktree sends no modifiers, so this is by reading; it
  needs one press after the merge.

## 5. Deaths with a warning

> "O'Brien and Sullivan were on the counter as 'peaky', which the legend defines as '… not yet in danger'. Next edition
> both were dead" (low-vision #3) "The first death came in month 3 … the same 'peaky' every other regular wore for two
> years" (gentle F2)

- **`ProofView.RiskOf(Regular, bottleDanger)`** returns the chance of dying this month and the bottle's part of it. It
  reads `Regular.DeathRisk` and `Regular.BottleRisk` (0 to 1) by name, so it uses the sim's figures as soon as the
  fields exist and builds without them. Until then it reckons from looks, age, complaint and bottles taken against the
  assay's Danger, on the sim's own rule for one bottle, and never less than the assay's words promise ("a risk to
  infants", "a risk to the frail").
- **A mark of its own, beside how they look:** `† AT RISK` (ruled) from 1 chance in 50, `† IN DANGER` (reversed) from
  about 1 in 16 (`AtRiskOdds`, `InDangerOdds`). On the card, in ALL THE REGULARS (now ordered by it), and counted first
  in THE WORKS ("† 14 IN DANGER"). When the figures are the sim's, the list and the notes print the odds in words
  ("about one chance in twelve of dying this month, and it is the bottle that does it"); my own reckoning is shown as a
  mark and never as a figure.
- **Consumption says it is deadly** on the card ("consumption (deadly)"), with why in the note
  (`Regular.AilmentDeadly`, if the game ever supplies it, else the complaint's name).
- **A recipe made stronger this month** leads NOTES. Driven (`scenes.py`): "This month's recipe of Dr. ——'s
  Celebrated Panacea has laudanum in it, and the assay calls it 'fatal in a large dose'. Every one of the twenty
  regulars is in danger from it, the frail most of all: … Their cards are marked †. The sixty-eight bottles already on
  the shelf are the old recipe."
- **The legend** no longer promises safety: "Peaky: pale and off colour; the peaky die sooner than the hale … Any
  regular may die, however they look."
- Death stands beside whoever is in danger or ill, not only the gravest-looking.

## 6. The lists keep their place

> "The claim list jumps back to the top after each click … I set 'COMFORT FOR TEETHING BABES !' by accident"
> (min-maxer #4) "The type case keeps an old scroll position" (low-vision #11)

The place was restored once, before the slip had been laid out, and clamped to what little there was to scroll.
`Print.KeepScroll` now holds it for a few frames while the slip settles. `claimclick.py`, three clicks after scrolling:
the clicked claim moved **0, 1 and 0 px** (before: 1, 22 and 42 px). The proof's columns and the type-case drawer use
the same. Every scroll starts at its top on a new proof and stays put within the month (driven: scrolled, a drawer
opened and shut, still scrolled; after the press, at the top).

## 7. Smaller items

- **A new remedy's price note** reads "Entered this month: nobody has been asked its price yet."
- **The counter's caption** ("for one / th") is gone: the regular in hand is described in the keyboard's note, on a
  slip that stands clear of the cards.
- **THE ALMANAC wall card** hangs clear of Death's hat and of a printer's cut number (`almanac_LARGER_crop.png`).
- **The glass is kept, and the proof warns.** What is poured and not entered is still in the glass when the book is
  opened again, the book says "The glass is not yet entered." (on a line that is always kept, so no button moves: 0 of
  29 jars and tickets moved over three pours), and NOTES says the still brews the book's recipe and that the glass is
  not kept when the shop is shut. It is not in the save.
- **Shut tickets.** The hairline of a shut ticket was ink at one half: the shut "−" on the order blank measured 3.5:1
  my way (1.7:1 the reviewer's). It is 8.0:1 now, and still told from a live ticket by its one-pixel rule.
- At REGULAR the assay column was 3 px taller than the drawer, so the wheel, run off the end of the shelf, moved every
  button in the book by 3 px. Closed up.
- The jars and the shelf's instructions spell their measures ("half an ounce", "by the eighth"): the face's ½ and ⅛
  were misread as ⅓ and ⅙.
- Three jars to a row at every size (commuter #5: a jar was in a different place at LARGER).
- From the lead: the name field no longer leaks while a remedy on the shelf is open; an anonymous infant's death is
  struck out as "UNKNOWN.—An infant, the mother's name not known."

## Checks

All pass in this worktree: `pnpm exec vitest run` (174), `pnpm -s typecheck`, `pnpm -s lint`, `npx prettier --check .`,
`pnpm content:lint`, `cd sim-cs && dotnet test` (149), `cd godot && dotnet build` (0 warnings, 0 errors, full rebuild),
`python3 godot/tools/check_cuts.py`. No sim or content change. No save profile was created. The last driver log has no
exception.

## Left open, and changes needed in other files

- **`Main.cs`: the footer** still drops the month at LARGER with letters waiting, and clips "Gazette of Nov. 28 ·…"
  on the paper (keyboard #9). Its `FooterHeight` (64) is repeated as a constant in `KeyboardAid.Footer`.
- **`IGame.cs` / `SimGame.cs`: the death risk.** Add `public double DeathRisk; public double BottleRisk;` to `Regular`
  and fill them: nothing else is needed, `RiskOf` reads them by name. If the sim's scale is not "chance of dying this
  month, 0 to 1", change `AtRiskOdds` and `InDangerOdds` in `ProofView.cs`.
- **Two hooks for the lead**, both in `ProofView.cs`:
  - `ProofView.ExtraNotes` (`Func<IGame, DeskModel, IEnumerable<string>>`): notes printed after the danger notes. For
    the old-recipe note, set once at start-up:
    `ProofView.ExtraNotes = (game, desk) => desk.Formulas.Where(f => f.HasOldRecipe).Select(f => MonthBook.OldRecipeNote(f, desk.Formulas.Count > 1, false));`
  - `SoFarLines`: the SUSPICION column and suspicion's note add "This month so far: rose 2: …" from
    `PaperFacts.HeatSoFar`, read by name. Nothing to wire if the field is a `List<(string Label, double Amount)>`.
- **`FrontDoor.cs`** matches Tab's action before Shift+Tab's, as `ProofView` did.
- **Tooltips on things that are not stops in other drawers** (an article's description on the order blank) show for
  the mouse only. `KeyboardAid.Explain(control, note)` makes one a stop with a note.
- **Driver.** `targets` and `read` now also list the engine's hidden tooltip label and the note slip. Harmless, but a
  reviewer's script may see a note's text twice.
- Not done: the glass is not written to the save (the proof says so instead). The dagger is thin at 11 px.

## Files changed

- New: `godot/scripts/UI/KeyboardAid.cs` (and its `.uid`): the notes for mouse and keyboard, the focus mark, the keys
  that scroll, reading stops.
- `godot/scripts/UI/LargePrint.cs`: the woodtype floor, `Wood`, the sideways-overflow fitting, the hooks for
  `KeyboardAid`.
- `godot/scripts/UI/Print.cs`: `KeepScroll`, `Group` and `Step` (one stop for a group), shut tickets darker.
- `godot/scripts/UI/ProofView.cs`: the larger sizes' bench and proof, the type case as a drawer, the counter's pages,
  `RiskOf` and the danger marks and notes, reading stops, the scrolls' places, Shift+Tab, the two hooks.
- `godot/scripts/UI/FormulaBench.cs`: the keyboard on the shelf, the price keys, the kept glass, the new remedy's
  note, three jars a row.
- `godot/scripts/UI/RegularsList.cs`: ordered by danger, the marks, a regular's page.
- `godot/scripts/UI/ShopGrowth.cs`: the wall cards hang clear, at the text size.
- `godot/scripts/UI/TypeCheck.cs`: tickets under the floor, tickets cut, type past the side of a drawer.
