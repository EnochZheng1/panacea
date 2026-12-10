# Panacea · round-11 fix pass · the drawers and the front door

Owner: THE STILL, SUPPLIES, VENTURES, BOOKS, THE MONTH SO FAR, the footer, the title page and CONTINUE, the driver,
and the desk model (`Main.cs`, `Driver.cs`, `FrontDoor.cs`, `StillBench.cs`, `OrderForm.cs`, `Prospectus.cs`,
`BooksDrawer.cs`, `MonthBook.cs`, `IGame.cs`, the desk part of `SimGame.cs`). Verified with driver runs on port 47143
(seed `r11d`) and screenshots in `/tmp/claude-0/s/262908319953/scratchpad/r11fix/drawers/`.

## 1. VENTURES quotes the wrong month's sales (gentle F1, min-maxer #3, low-vision #5)

> "Mark well: your stills are not yet full. Last month the shop sold fifty-nine bottles". But the edition I had just
> read, the BOOKS and THE WORKS all say 89.

**Cause.** `PaperFacts.SoldLastMonth` is the month before the one the edition reports (the paper compares the month
it prints against it). The prospectus read it as "last month".

**Change.** The desk model has `DeskModel.BottlesSoldLastMonth`, the bottles in the last closed month of the ledger,
and the "Mark well" line of A LARGER COPPER and A FOURTH STILL reads that.

**Audit.** The field's other uses are all in the paper (`EditionWriter.cs` lines 723, 724 and 761: `salesUp`, `slump`,
"SOLD AGAIN"), where "the month before the one reported" is what is meant. `FormulaRow.SoldLastMonth` on the desk model
is the month just closed, so the same name means two months. I could not rename the paper's field (it is in the paper
agent's files); see the end.

**Verified.** Seed `r11d`, `--play 5`, then one month by hand: state `lastEdition.bottlesSold: 36`, BOOKS "the
thirty-six bottles sold last month", VENTURES "Last month the shop sold thirty-six bottles". At `--play 16`: 32 and
"thirty-two".

## 2. A wholesale offer below cost (min-maxer #7)

> The Brooklyn druggist's standing order offers "about thirty bottles a month at 17c. each". At 30c my Honest Root
> Tonic cost 20c to make, so every bottle would lose 3c. The prospectus never compares the offer with your cost.

**Change.** Each contract that buys bottles (the druggist's order, the wholesale contract, the almanac's post) now
carries the remedy its orders are filled with (the one with most bottles on the shelf, as the sim chooses), what that
remedy costs to make, its price on the label and the most a druggist pays: `InvestmentRow.OrderFormulaName`,
`OrderUnitCostCents`, `OrderShelfPriceCents`, `WholesaleMaxPriceCents`. The prospectus prints one line under "It
brings…":

> The druggist pays 33c. a bottle for Dr. ——'s Celebrated Panacea, which costs 13c. to make: 20c. clear on every bottle
> sent, about $4.60 a month at twenty-three bottles.

and, when the price is under the cost:

> Mark well: the druggist pays 11c. a bottle for Dr. ——'s Celebrated Panacea, which costs 13c. to make (the label says
> 20c.; a dearer label is paid more, and ordered less). Every bottle sent loses 2c., which is about 68c. a month at
> thirty-four bottles.

**Verified.** `--play 16 --dose 0`, then the price cut from 60c. to 20c. in the formula book (`ventures_loss.png`;
both lines above are driver reads).

## 3. BOOKS lists "what the letters cost" as money taken in (gentle F3)

> "The shop took in $58.40: $43.20 from the regulars, $13.20 from callers off the street, $2.00 what the letters cost."
> That month the letters _saved_ me money.

**Change.** Every head of account in BOOKS now has two phrasings, one for money in and one for money out, and the sign
of the sum picks the phrase (`BooksDrawer.Entry`). The letters are "that the letters brought in" or "that the letters
cost". I went through all 18 causes the sim can book cash under: sales (in: "from the regulars";
out, should one ever be refunded: "returned to the regulars"), drugs, glass, rent, the Gazette, upkeep, subscriptions,
consulting fees, outlays, trade given up, accidents, current events, new fittings. A cause with no entry in the table
reads "taken in under …" or "paid out under …". In the content today only the letters' own account (`cause.event`)
goes both ways: of its cash effects, 43 are sums in and 51 sums out.

**Verified.** Played 36 months through the driver, reading BOOKS each month: Feb 1888 "It paid out $13.35: … $2.00 that
the letters cost …"; June 1888 "The shop took in $19.50: $18.00 from the regulars, $1.50 that the letters brought in."
(`books_letters_in.png`).

**Left open.** The line is the month's net for the letters, so a month with one letter that paid and one that cost
prints only the difference. THE WORKS and the paper have their own words for the same accounts (min-maxer #12); those
are not my files.

## 4. THE STILL's batch resets to 24 every month (commuter #4)

**Cause.** The mark was kept in a static table, so it lasted one session; a relaunch (every commuter session) went
back to 24. The same table was never cleared, so a new shop inherited the last shop's mark.

**Change.** The game itself now remembers the last batch lit of each remedy (`FormulaRow.LastBatch`, kept as each
fire is lit and so rebuilt when a save is replayed) and whether it filled the still (`LastBatchFilledStill`, so a full
batch stays full after A LARGER COPPER). THE STILL opens on that batch. A mark made but not lit lasts the month and
belongs to the shop it was made in.

**Verified** (`--player --profile r11drawers`): marked 36, ordered, lit, pressed; next month THE STILL read "You have
marked 36"; `drive_stop`, relaunch, CONTINUE: "You have marked 36" (`still_36_insession.png`,
`still_36_relaunch.png`). `--savetest 30` and `--dose 1 --savetest 40`: "SAVETEST OK".

## 5. "The claims on … reset." (commuter #8, min-maxer #8)

**Change.** THE MONTH SO FAR compares the label now with the label when the month opened and names what changed, in
the type case's own setting:

> · PURIFIES THE BLOOD ! added to the label of Dr. ——'s Celebrated Panacea; CURES CONSUMPTION !!! struck from it.

A claim set and struck again within the month is no change and prints nothing.

**Verified.** Driver read after two clicks in the type case (`claims_sofar.png`).

## 6. The narcotic arc doesn't explain itself (commuter #2)

> After I removed laudanum, craving climbed from 2 to 7 and four regulars left. Nothing on the proof or in the paper
> said why: that the old strong bottles still on the shelf were selling first.

**Change.** The desk model says what is left of an earlier recipe. New fields on `FormulaRow`:

| Field                                 | Meaning                                                                         |
| ------------------------------------- | ------------------------------------------------------------------------------- |
| `OldRecipeStock`                      | bottles on the shelf brewed to an earlier recipe than the book's                |
| `OldRecipeBrewing`                    | bottles on the fire lit to an earlier recipe                                    |
| `OldRecipeNarcotics`                  | opiates or coca in those bottles that the recipe now leaves out, by name        |
| `OldRecipeStrongerIn`                 | narcotics those bottles hold more of than the recipe now (which still has some) |
| `HasOldRecipe`                        | either count is above zero                                                      |
| `MonthBook.OldRecipeNote(row, named)` | the sentence both screens print; `brief: true` for the one-line form            |

A lot or a batch is "old" when its ingredients or its process differ from the recipe in the book. The sim sells the
oldest lot first, so these go over the counter before any of the new.

THE STILL prints a boxed note at the head of its card:

> THE OLD RECIPE. 47 bottles of the old recipe are still on the shelf and will sell first. They hold laudanum, which
> the recipe in the book now leaves out: until they are sold, nobody is weaned off it, and the craving may still spread.

THE MONTH SO FAR prints the short form as a standing line (in every month the shelf holds old bottles, not only the
month of the change):

> · 47 bottles of the old recipe are still on the shelf and will sell first. They hold laudanum; the recipe in the book
> has none.

With a fire lit before the change: "39 bottles of the old recipe are still on the shelf, and 30 more on the fire were
lit to it: they will sell before any of the new."

**Verified.** `--play 5` (¼ oz laudanum), laudanum taken out in the formula book: 47 old bottles; brewed 30 to the new
recipe and pressed: 36 sold, "11 bottles of the old recipe are still on the shelf" (the old sold first)
(`still_oldrecipe_regular.png`, `still_oldrecipe_larger.png`, `larger_proof_oldrecipe.png`). The driver's `state` now
carries `lastBatch`, `oldRecipeStock`, `oldRecipeBrewing` and `oldRecipeNarcotics` for each remedy.

**For the lead.** NOTES FOR THE PROPRIETOR is in `ProofView.cs`. A note there can use
`MonthBook.OldRecipeNote(row, named: m.Formulas.Count > 1, brief: true)`, or the fields directly.

## 7. The footer at LARGER drops the month (keyboard #9, low-vision)

**Change.** Nothing is left out any more. Each piece of the footer has up to three forms, and while the line is too
long the pieces take the next form a round at a time, the ones that lose nothing first: "June 1885" → "Jun. 1885" →
"Jun. ’85"; "cash now" → "cash"; "2 letters waiting" → "2 letters"; "suspicion: none to speak of (3 of 100)" →
"suspicion 3 of 100" → "susp. 3 of 100"; "20 regulars" → "20 reg.". On the paper: "The Gazette of May 30" → "Gazette of
May 30" → "Paper of May 30"; "the books closed at" → "books closed at" → "closed at".

**Verified** at LARGER, `--play 5`, two letters waiting. Before: "cash now $163.70 · suspicion: none to speak of (3 of 100) · 2 letters waiting · 20 regulars" (`base_larger_proof.png`). After: "Jun. 1885 · cash $163.70 · suspicion: none
to speak of (3 of 100) · 2 letters waiting · 20 regulars" (`footer_larger_proof_crop.png`). On the paper after an
order: "Paper of May 30 · closed at $163.70 · cash now $160.70 · now Jun. ’85 · 2 letters · 20 regulars", whole, where
it was cut to "Gazette of Nov. 28 ·…" (`footer_larger_edition_crop.png`).

## 8. Disabled "−" buttons at 1.70:1 (low-vision #8)

**Cause.** A one-pixel rule at half ink, and a hairline minus, on a sheet that lies 0.4° askew: the tilt blurs both.

**Change.** The mark reads "−8" (beside "+8" and "+32"). With nothing to strike out it keeps a two-pixel rule at 0.6
ink and type at 0.85 ink. A row with an order is marked three ways: a manicule before the article, the quantity boxed
and washed where it is written in, and the amount at the end of the line.

**Verified.** Measured on the screenshots (`contrast.py`, darkest 5% of the glyph's box against the paper): 1.53:1
before, 7.76:1 after; the whole button 3.51:1 before, 5.55:1 after (`supplies_before.png`, `supplies_after.png`,
`larger_supplies.png`).

## 9. Leak warnings at exit (commuter #9, min-maxer #15)

Everything the log listed hangs on nodes that were made and never set in the tree. Such a node is never freed, and it
keeps its fonts (with their glyph textures and shaped-text caches) and style boxes alive, which is where "RID
allocations of type Texture / ShapedText / Font" came from. There were four sources:

| Source                                                                                                                                    | Leaks                                                                                                     | Whose            |
| ----------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------- | ---------------- |
| `OrderForm`: the "written in" label was made for the Water row and never added                                                            | 1 Label each time SUPPLIES is redrawn                                                                     | mine             |
| The sound loops: the engine stops a player only as it is deleted, and the sound server lets go at its next mix, which the quit often beat | an AudioStreamWAV and its playback, in 3 quick quits of 4                                                 | mine (`Main.cs`) |
| `EditionView.cs:339`: `var m = new MarginContainer();` in `Column`, never used                                                            | 3 MarginContainers an edition                                                                             | not mine         |
| `FormulaBench.cs:414–428`: the name field is always made, and added only when a new remedy is being entered                               | 1 LineEdit each time the formula book is redrawn on an existing remedy, with its fonts and their textures | not mine         |

**Changed** (mine): the label is made only for a row that has marks; `Main._ExitTree` stops every sound and gives the
sound server a tenth of a second (`HushForExit`).

**Also found.** Skipping the press run (a click or a key, which every tester does) killed the tween whose last step
stops the press loop, so the presses were heard running on under the next month. The skip now stops the loop.

**New tool.** The driver answers `{"orphans":true}` with the orphaned nodes by kind, so a leak can be seen while the
game runs. Unpatched, after a tour of the drawers: `MarginContainer ×3, LineEdit ×3`; after 36 editions:
`MarginContainer ×108` (the log: "216 ObjectDB instances were leaked").

**Verified.** With the two lines below applied temporarily (then reverted): a tour of every drawer, the letters, the
regulars, a press, the menu, the settings, the title page and CONTINUE, then `drive_stop`: no leak lines in a
`--verbose` log (`leak_a.log`); a new shop at LARGER, a remedy entered, a clipping, a skipped press, SAVE, AND QUIT:
none (`leak_b.log`); eight `--shot` runs in a row: none.

**As my worktree stands** (without those two lines) a quit still logs the MarginContainers, and the LineEdit's chain
if the formula book was opened on an existing remedy. The two changes are in
`/tmp/claude-0/s/262908319953/scratchpad/r11fix/drawers/leak-fix-for-lead.patch`.

## 10. CONTINUE over a stranger's paper (gentle F7, min-maxer #16)

Checked the real paths (`--player --profile …`):

- **Fresh install.** No save: the title card offers A NEW SHOP, SETTINGS, QUIT, and no CONTINUE (`title_fresh.png`).
- **With a save.** The backdrop is that save's paper and footer, and the caption matches: caption "March 1885 · $145.92
  · 13 regulars", footer "cash $145.92 … now March 1885 … 13 regulars" (`title_withsave2.png`).

The min-maxer's mismatch ("July 1886 · $399.90 · 20 regulars" over "17 regulars") is what a save written by an older
build looks like: the caption was a line stored in the file, and the backdrop is the log replayed by today's rules.

**Change.** The caption under CONTINUE is now read off the shop laid out behind the card (`SimGame.TitleLabel`), so the
two cannot disagree. A file that cannot be laid out at all (cut short, or a log this build cannot follow) threw out of
`SimGame.Load` with nothing to catch it (by reading the code; I did not run the old build on one); it is now caught,
logged, left on the disk, and CONTINUE is not offered for it.

**Verified.** A copy of the save with its label changed to "July 1886 · $399.90 · 20 regulars": the caption reads
"March 1885 · $145.92 · 13 regulars" (`title_stale.png`). A save whose log is `[["create"]]`: no CONTINUE, "The save
could not be laid out" in the log (`title_broken.png`). All test profiles deleted.

**Left open.** A save from an older build still replays to a different shop than the player left. The save has no
record of the build or the content that wrote it; adding one (and refusing or warning on a mismatch) is a decision for
the lead.

## 11. Modifier keys in the driver (keyboard #10)

**Change.** A key or a click takes `"shift"`, `"ctrl"`, `"alt"`, `"meta"`, as fields or in the key's name:
`{"key":"Tab","shift":true}`, `{"key":"Shift+Enter"}`, `{"click":[270,460],"shift":true}`. The modifier is pressed
before and released after, and the event carries its flag, so both `Input.IsKeyPressed` and `e.ShiftPressed` see it.
The reply to a key names the key and its modifiers; an unknown key or modifier is an error, not a silent no-op.
`tools/drive.py` passes the fields through already; its usage text now shows them.

**What it found at once.** Shift+Tab walked the title card, the menu and the settings forwards: `FrontCard` matched
`ui_focus_next` loosely, and Shift+Tab matches Tab loosely. Fixed (exact match, and the way back wins).

**Verified.** On the title card: Tab, Tab → SETTINGS; Shift+Tab → A NEW SHOP; Shift+Tab → CONTINUE; Shift+Tab → QUIT.
On the proof: Tab, Tab → SUPPLIES; Shift+Tab → FORMULA.

## Changes needed in files I don't own

- **`EditionView.cs:339`**: delete `var m = new MarginContainer();` (leak, §9). **`ProofView.cs:1473`** has the same
  dead line in `Col`, which nothing calls.
- **`FormulaBench.cs:428`**: `if (editing == null) _actions.AddChild(nameEdit); else nameEdit.QueueFree();` (or build
  the field only when `editing == null`) (leak, §9).
- **`ProofView.cs:131–132`**: Shift+Tab goes forwards in every drawer, for the same reason as on the cards. In THE
  STILL: Tab, Tab → PUT IT DOWN; Shift+Tab → the bottle shelf (the next stop, wrapped) where ORDER was expected. Use
  `e.IsActionPressed("ui_focus_prev", exactMatch: true)` and `e.IsActionPressed("ui_focus_next", exactMatch: true)`,
  and let `prev` win.
- **`PaperFacts.cs:62`, `EditionWriter.cs:723, 724, 761`, `SimGame.cs` in `GoToPress`**: rename `SoldLastMonth` to
  `SoldMonthBefore` (§1). The paper's uses are right; only the name misleads.
- **`ProofView.cs`**, NOTES FOR THE PROPRIETOR: a note from `OldRecipeNote` (§6).

## Checks

- `cd godot && dotnet build`: 0 errors, 0 warnings.
- `--savetest 30` and `--dose 1 --savetest 40`: "SAVETEST OK".
- `pnpm exec vitest run --testTimeout=60000`: 174 passed. `cd sim-cs && dotnet test`: 149 passed.
- `pnpm -s typecheck`, `pnpm -s lint`, `npx prettier --check .`, `pnpm content:lint` (0 errors, 0 warnings),
  `python3 godot/tools/check_cuts.py` (up to date): all pass.
- `--typecheck` on SUPPLIES, THE STILL, VENTURES and BOOKS at REGULAR and LARGER: nothing pushed out of place by these
  changes. It still lists the 11 px controls (the "−8 / +8 / +32" marks among them), which do not grow with TEXT SIZE;
  that is the print agent's finding. On THE STILL it reports one overlap, the bottle shelf's own tooltip (the pointer
  rests on the shelf in the shot), which these changes do not lay out.
- No sim or content change, so no parity fixtures to regenerate.
