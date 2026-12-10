# Paper fix after round 11: columns that add up, one name to a person, and a word for the honest shop

Files changed: `godot/scripts/Paper/EditionWriter.cs`, `godot/scripts/Paper/EditionWriter.Routine.cs`,
`godot/scripts/Paper/PaperFacts.cs`, `godot/data/paper.en.json`, `godot/scripts/UI/EditionView.cs` (one line), and the
paper-fact building in `godot/scripts/Game/SimGame.cs` (the `Facts` property, three lines of `GoToPress`, one of `Career`,
`BuildFacts` and a new `Promised`; nothing in `Desk()`).

## How it was measured

The round-10 harness was gone, so I rebuilt it in the scratch folder `r11fix/paper/`. It compiles the game's own
`SimGame`, `EditionWriter` and the C# sim into a console program and plays scripted games from January 1885 to December
1906, writing each edition twice as the game does. "Before" is the same program built against a copy of the round-10
files, so both play the same games letter for letter.

Six games (264 editions each unless the shop is shut):

- `alpha`: laudanum ¼ oz, ¼-column ad;
- `beta`: an honest remedy;
- `gamma`: laudanum ½ oz, ½-column ad;
- `delta`: laudanum ¼ oz, the front page every month;
- `epsilon`: an honest tonic with bold claims, then a second remedy with 1 oz of laudanum and a teething claim; pays the
  coroner;
- `zeta`: 1½ oz of laudanum and a teething claim (deaths, strangers, inquests; shut by the Board in month 186).

`tools/audit.py` reads the 1,512 editions and counts what a reader could catch: money columns against the books, the
suspicion reasons against the meter, invented names against the game's regulars, leads against the month's sales, and
repeats of sentence frames, lead cuts and advertisers within 1, 3, 6, 12 and 24 editions. `tools/cuts.py`,
`tools/promised.py`, `tools/names.py` and `tools/find.py` check single points. `run.sh after GAME 264 N` saves at month N,
loads, and compares 24 further editions. The new copy is in `copy/c_*.py`; `copy/merge.py` builds the JSON from the
round-10 file plus those modules.

## 1. THE TRADE adds up to Takings (min-maxer #5)

> "Aug: 22 × 30c + 24 × 65c + $7.15 = $29.35, but takings are $31.03. Only BOOKS explains the $1.68."

Two things were missing from the column, not one:

- **The craving surcharge.** A new line under the bottles, in five wordings: "Paid over the price by regulars who crave
  it: $1.68." It has its own cutting ("Paid Over the Price"): who pays it, for which bottles, and that the books enter it
  apart from the sales. The figure is the ledger's `sales.craving` line (`SaleFact` also carries it per remedy now).
- **Money a letter brought in.** A month whose letters netted a dollar counted it in Takings and nowhere else. This was
  the larger part of the misses: 436 of 1,506 editions did not add up before, in games with no craving at all.

The Takings line now itemises what came in whenever it came from more than one place: "Takings $27.45 (over the counter
$18.00, paid over the price by regulars who crave it $9.45); outgoings $16.90 (…)". "Over the counter" is the bottle lines
above it, at their prices.

Audit of the other money columns: the outgoings were already itemised; the ledger cutting lists every line; WHERE THE
MONEY WENT names its three largest and "the rest in smaller sums". All were checked in every edition.

| Check (six games, 1,506 editions)                     | Before | After |
| ----------------------------------------------------- | ------ | ----- |
| Bottle lines + surcharge + post + druggists ≠ Takings | 436    | 0     |
| Takings items ≠ Takings; outgoings items ≠ outgoings  | —      | 0     |
| Takings − outgoings ≠ the books' movement             | 0      | 0     |
| The ledger cutting's lines ≠ the books' movement      | 0      | 0     |

Takings is still the sum of the books' positive lines, as BOOKS has it, so the two agree. If BOOKS stops counting "what
the letters cost" as money taken in (gentle F1), `Receipts` in `EditionWriter.cs` should follow.

## 2. The SUSPICION reasons add up to the meter (min-maxer #6)

> "Apr: 'Rose 2 … Rose 1' is +3, but the meter went 0.1 → 2.4. Aug: 'Fell 3, Rose 3, Fell 1, Rose 1' is 0, but the meter
> went 8.6 → 7.6."

`PaperFacts.HeatLines` is now in whole points that sum exactly to the printed meter's movement,
`Meter(heat at close) − Meter(heat at open)`, where `Meter` rounds as `{heat:0}` does. `PaperFacts.RoundToMeter` rounds
the causes together by largest remainder: each line goes down or up to a whole number next to it (so none changes sign),
and the lines rounded up are those with the largest remainders. Every cause the ledger records is included; a line that
comes to nothing is dropped. The unrounded causes are kept in `HeatExact`, and the opening figure in `HeatStart`.

The proof needs no change for this: `ProofView.SuspicionLines` prints `HeatLines` with `{amount:0}`, and the amounts are
now whole. The ledger cutting prints the same lines and closes with "Suspicion opened the month at 9 of 100 and closed it
at 8."

**This month so far.** `PaperFacts.HeatSoFar` holds the same kind of lines for the month under way, and
`HeatMonthStart` the figure it opened at. `SimGame.Facts` brings them up to date each time the facts are read, so a
letter answered on the proof is there at once. To show it, `ProofView.SuspicionLines` can add, after last month's lines:

```csharp
foreach (var (label, amount) in _game.Facts.HeatSoFar)
    lines.Add($"This month so far: {(amount > 0 ? "rose" : "fell")} {Math.Abs(amount):0}: {HeatWhy(label)}.");
```

They sum to `Meter(m.Heat) − Meter(_game.Facts.HeatMonthStart)`.

| Check                                                              | Before        | After      |
| ------------------------------------------------------------------ | ------------- | ---------- |
| Editions whose reasons do not sum to the meter's movement          | 700 of 1,506  | 0 of 1,506 |
| Months with movement before the press whose lines do not sum to it | (not exposed) | 0 of 499   |

## 3. The inquest letter and the verdict (low-vision #6)

> "The coroner's letter is 'Inquest into the Death of an Unknown Young Mother'. The edition's Coroner's Court says 'The
> jury sitting upon the infant child of an unknown young mother'."

The sim's record is of an infant: a caller bought the bottle for a teething child, gave no name, and the child died
(`Consumer: infant`, `Anonymous`). So the verdict was right, and two other things were wrong.

**The paper's side (fixed).** The deaths column and the death lead treated every anonymous death as the adult's: "The body
of a young mother, name unknown, was found…". An anonymous infant now has its own notices (`deathAnonymousInfant`: "An
infant, name not known, the child of a young mother, died on Thursday in a rear tenement…"), its own lead ("AN INFANT DEAD
IN CHERRY STREET", decks and body), and its own cutting ("An Infant, Name Unknown"). Seen in `zeta`: the notice of
December 1886 and the verdict of January 1887 now name the same child.

**The letter's side (not my files; exact fix).**

- `godot/scripts/Game/SimGame.cs`, in `Desk()`, lines 294–295. Replace

  ```csharp
  var subject = string.IsNullOrWhiteSpace(e.SubjectName) || dead is { Anonymous: true } ? Unknown(dead?.Segment)
      : dead is { Consumer: "infant" } ? $"the Infant of {e.SubjectName}" : e.SubjectName;
  ```

  with

  ```csharp
  var nameless = string.IsNullOrWhiteSpace(e.SubjectName) || dead is { Anonymous: true };
  var parent = nameless ? Unknown(dead?.Segment) : e.SubjectName;
  var subject = dead is { Consumer: "infant" } ? $"the Infant of {parent}" : parent;
  ```

  The title then reads "Inquest into the Death of the Infant of an Unknown Young Mother".

- `godot/scripts/UI/LettersDesk.cs`, line 962, lowers the case only when the name starts with "an unknown". Replace it
  with

  ```csharp
  var unknownAt = concerns.IndexOf("an unknown", StringComparison.Ordinal);
  if (unknownAt >= 0) concerns = concerns[..unknownAt] + concerns[unknownAt..].ToLowerInvariant();
  ```

- `godot/scripts/UI/ProofView.cs`, line 383, prints "UNKNOWN.—A body, unclaimed." for every anonymous death. For
  `d.Anonymous && d.Infant` it should print "UNKNOWN.—An infant, the mother's name not known."

## 4. One name to a person (commuter #3)

> "'Mrs. Nora Sullivan, seamstress' as a new customer, and 'Nora Sullivan, a candy store keeper' in POLICE COURT."

`tools/names.py` reads every string of the copy against the sim's 181 given names and 211 surnames. The police court was
the only place the paper invents a full name, and 46 of its 63 surnames were ones the sim gives customers.

- **The pools.** The police court's surnames are now 90, none of them a surname the sim can give a customer, and none a
  near spelling of one (no Lombardo beside Lombardi). An invented person cannot share a surname with any regular of any
  game, living, dead or yet to come.
- **A guard.** `PaperFacts.KnownNames` lists everyone the shop has had at the counter (the living, the dead and those who
  left). The police court takes no surname on it. This costs nothing today and covers a name added to the sim later.
- **Fixed copy.** No full name in the written copy is one the sim could make. One advertiser I had named Pettibone was a
  sim surname and is now Peaslee.

| Check                                                              | Before | After |
| ------------------------------------------------------------------ | ------ | ----- |
| Invented full names that were a regular of the same game (6 games) | 17     | 0     |
| Police-court surnames shared with the sim                          | 46/63  | 0/90  |

## 5. Leads that name a remedy (min-maxer #10)

> "'The proprietor of Honest Root Tonic has had his best month'. Honest sold 0 that month; all 53 bottles were Mulberry."

Everything said of "the remedy" was said of the first in the formula book. Now:

- **The house's remedy** is the one that sold most this month (`Chief`); in a month that sold nothing, the last month's.
  Notices, TRADE TALK, the endings and the career review use it. The career review and the 1906 label name the remedy the
  declared drugs belong to (`CareerFact.Chief`); before, the name and the drugs could be two different remedies.
- **Each lead names the remedy it is true of** (`LeadProduct`): a new or lost customer's lead, the bottle that customer
  took; a bought verdict, the bottle in evidence; a slow month, the remedy whose sales fell furthest; a price that drove
  callers off, the remedy just put up, or the dearest; every other lead, the best seller.
- **"More bottles of it than ever"** is printed only of a remedy that beat its own best month (`ownrecord`, from the
  writer's memory of each remedy's sales). Seven headlines and bodies carry the condition; the others speak of the shop.
- **A customer is quoted only on the bottle they take**: the front-page notice quotes regulars of the advertised remedy;
  a death notice, a departure and the testimonial name the customer's own remedy (a customer who leaves now carries the
  last remedy they bought).
- THE MARKETS quotes every remedy on the list (the first three), not only the first.

The shop's own notice in the advertising column still shows the first remedy, as the proof's YOUR SPACE does.

| Check (`epsilon`, 260 editions with two remedies)                   | Before     | After    |
| ------------------------------------------------------------------- | ---------- | -------- |
| Leads naming a remedy that was not the one the lead was true of     | 100 of 115 | 0 of 109 |
| Leads naming another remedy truly (slowest, the customer's, record) | 5          | 4        |

With six more seeds (2,524 editions, 548 with two remedies): 0 of 213.

## 6. Things that still repeat (commuter #7, gentle F8)

> "The FIRE 'careless smoker' item came up three times in ten months." "The same smiling 'THE PROPRIETOR' cut in June and
> Dec 1886, and Dr. Grimsby's Galvanic Belt, Prof. Kline's Liver Pad and the Anti-Fat Cordial in many months."

**Generated news.** Every kind of routine item has more ways of being set, so its sentence frame does not come round
within a year: shipping 6 → 19 (Castle Garden, the Barge Office and Ellis Island each in their years), weather 10 → 17,
sporting 6 → 14, police 8 → 15, mortality 6 → 14, fire 6 → 16, amusements 8 → 15, accidents 7 → 15, the Board of Health
7 → 15, buildings 6 → 15.

**The fire** changes in three ways, not one: 27 places (15), 26 causes (7; a Christmas tree in December, fire-crackers in
July, crossed electric light wires from 1889), and a new plain sentence for the outcome, 27 of them ("The tenants above
got out by the fire-escapes."; "The hydrant at the corner was frozen, and the next one was used." in winter). The
Gazette's remark, when it has one, stands in the outcome's place.

**The cut over the lead.** Each kind of trade lead has several blocks it may run over, and the writer runs the one
longest out of the lead (`StockCut`; the choice is remembered and replayed). A good month can run a regular's likeness
("MRS. HALLORAN, A REGULAR.—From a stock likeness."); the clean lead takes the proprietor, a mother of the ward, the
bottle and a rival's bottle in turn ("WHAT HE LEAVES OUT.—A rival's bottle."). Each block has captions of its own, 164
caption jokes against 81, and plain captions always carry the date.

**Advertisers.** 37 new ones, 54 in all, each in its years: remedies (Mother's Friend Soothing Syrup, Temperance Bitters
and the Little Liver Pills, which use three cuts that were in the art folder and never printed) and the other trades that
bought space in such a paper (a clothier, a pawnbroker, a burial society, a business college, a dime museum, a phonograph
parlor from 1891, a moving-picture hall from 1904). The old fashions pass: the Galvanic Belt and the Anti-Fat Cordial end
in 1899, the Liver Pad in 1894, Texas Jack in 1897. Between 32 and 46 advertisers are active in any year, against 9 to 15.

**Notices that come round.** The almanac's two notices ran every year from three to five written forms. A notice of that
kind now prints a written form only if it has rested ten years, and otherwise a plain one that carries the date
(`noticesPlain`). A routine item or a plain want that would come out word for word as one printed in the last ten years
is set another way.

| Repeats (six games)                                  | Before: within 12 / 24 | After: within 12 / 24 |
| ---------------------------------------------------- | ---------------------- | --------------------- |
| Sentence frames of routine news (about 12,800 items) | 12,205 / 12,338        | **0** / 11,291        |
| The fire's frame (1,326 items)                       | 1,440 / 1,442          | **0** / 1,180         |
| The fire's cause                                     | 1,411 / 1,436          | **0** / 42            |
| The fire's outcome (new)                             | —                      | 0 / 0                 |
| An advertiser's notice (3,024 printed)               | 2,924 / 2,924          | **0** / 2,701         |
| An advertiser's joke                                 | 0 / 0                  | 0 / 0                 |

| Pictures (1,482 leads with a cut)                             | Before   | After   |
| ------------------------------------------------------------- | -------- | ------- |
| Same cut as the edition before                                | 608      | 124     |
| …of those, trade leads (the rest are deaths and paid notices) | 490      | 15      |
| Same cut within 12 editions                                   | 1,096    | 975     |
| The proprietor's cut within 6 editions of its last use        | 36 of 65 | 6 of 54 |
| Same cut and caption within 24 editions                       | 23       | 23      |

| Whole paragraphs printed again within ten years | Before | After |
| ----------------------------------------------- | ------ | ----- |
| Written standing matter                         | 0      | 0     |
| Routine news                                    | 96     | 0     |
| Notices (the almanac, a spoiled batch)          | 193    | 0     |
| Plain wants                                     | 6      | 0     |

The examples: "careless smoker" ran every 7 editions and now runs every 25 or so; the Galvanic Belt every 5 and now every
16 to 23, until 1899. THE SPRING CLEANING prints once in a game's first twenty years and once after (months 5 and 245).
The testimonial prints once in a game.

## 7. The cutting that explained nothing (min-maxer #11)

> "Clicking 'Regulars who found the bottle did less than the label says: one.' opens the general Month's Books ledger."

The line has its own cutting, THE LABEL'S PROMISE: who, by which claim, and what it does ("a regular the label has let
down is less pleased with the bottle that month. Let down month after month, they grumble, and at last they stop
coming"), and the remedy for it.

The books count the disappointed and do not name them, so the cutting names them only when there is no doubt
(`PaperFacts.Promised`: the regulars who bought a bottle this month whose label makes a claim for their complaint):

- when those regulars are exactly as many as the count, it names each with the claim;
- when exactly that many were promised a cure (which no bottle makes good from a regular's second month), it names those;
- otherwise it lists the regulars they are among, by claim, and says which are certain.

Over the six games (1,483 months with a disappointed regular) the cutting named them exactly in 161, and in the rest
listed the candidates. It never called a regular certain who could not have been, and never missed one (0 and 0 in
`tools/promised.py`). Seen on screen at REGULAR and LARGER (`shots/h_clip.png`, `shots/d_clip.png`).

## 8. A word for the honest shop (gentle F5)

> "I worried for a long while that kindness wasn't viable… A short note in year one, so the slow start reads as a path."

`cleanWords`: 44 small notices, printed in PERSONAL when a clean shop has a quiet month, each once in a game and never
again. A clean shop is the clean lead's: nothing on the shelf that forms a habit or does harm by the assay, nobody
craving, no death laid at the bottle and no inquest in the year. A quiet month sold bottles, lost no customer, had no
inquest or warning, and closed with suspicion under 10.

- In the first year there is one in three such months of four, and every other one is written for a new shop ("SLOW AND
  SURE.—The trade has a saying that an honest bottle is a year finding its customers and ten years keeping them.").
  After that, every other month for two years, then now and then.
- They are a careful mother's word, the dispensary doctor's nod, the coroner's clerk's empty index, a rival's clerk who
  can only say the proprietor is slow to give credit.
- They speak of the bottle and the ward, never of figures, so they hold whatever the sim's numbers become. The ones that
  claim more ask more: "never been sent for" needs a shop with no inquest and no blamed death since it opened; the
  proprietor is quoted promising nothing only if no label claims to cure.
- The cutting says why it was printed, and that it comes slowly.

In `beta` the first year prints seven, the first three years 15 and the whole game 38, none twice.

## Two things from the lead

- `EditionView.Column` made a `MarginContainer` and never used it: three leaked nodes an edition. The line is gone, and
  the "3 RIDs of type CanvasItem were leaked" warning at exit with it.
- `PaperFacts.SoldLastMonth` held the sales of the month before the one the edition reports. It is now `SoldMonthBefore`,
  with a comment that says so. The writer's three uses compare the reported month with the one before it, which is what
  they meant. `Prospectus.cs` line 173 in this worktree still reads the old name, so `cd godot && dotnet build` fails
  here until it is merged with the main checkout, where the prospectus no longer reads it. I built and ran the game with
  that one line patched, then restored the file.

## The guarantees

- **The paper agrees with the books.** Every figure comes from the facts; the new facts are built in `SimGame.BuildFacts`
  from the ledger entry and the observation.
- **A loaded save prints the same paper.** The new memory (each remedy's sales, the lead's cut, routine paragraphs made
  up, clean words printed) lives in the writer and is rebuilt by replaying the editions. Saved, loaded and played 24
  months on: 0 of 24 editions differ in `alpha` at 60, `beta` at 5 and 170, `gamma` at 60, `delta` at 100, `epsilon` at 9
  and 30, `zeta` at 14. The comparison includes the facts and the writer's picks. `--savetest 16` in the game: OK.
- **A written paragraph is not printed twice within ten years**: 0 of 3,607, and now also 0 for notices, routine news and
  plain wants.

## Checks

| Check                               | Result                                                                                      |
| ----------------------------------- | ------------------------------------------------------------------------------------------- |
| `cd godot && dotnet build`          | 0 errors, 0 warnings with `Prospectus.cs:173` patched; fails on that line as it stands      |
| `cd sim-cs && dotnet test`          | 149 passed                                                                                  |
| `pnpm exec vitest run`              | 174 passed (16 files)                                                                       |
| `pnpm -s typecheck`, `pnpm -s lint` | pass                                                                                        |
| `pnpm content:lint`                 | 0 errors, 0 warnings                                                                        |
| `npx prettier --check .`            | pass                                                                                        |
| `python3 godot/tools/check_cuts.py` | up to date: 33                                                                              |
| On screen                           | `--play 7 --dose 0` and `--play 10 --dose 1 --textsize larger` by the driver; no exceptions |

No TypeScript and no content the sim reads changed, so the parity fixtures are untouched.

## Open

- **Frames and advertisers within two years.** Nothing comes round within 12 editions, but most do within 24: each kind
  of item has 14 to 19 forms and a year has 32 to 46 advertisers for two spaces. None within 24 would take about 25 forms
  a kind and 50 advertisers a year.
- **Who was disappointed, exactly.** The sim keeps a count. If `MonthInProgress` and `LedgerEntry` kept the ids
  (`DisappointedIds`, added where `Body.cs` adds one to `Disappointed`, and in the TypeScript twin), `SimGame.Promised`
  could name them in every case.
- **The letter's side of #3**, and the proof's struck deaths line: the three changes given above.
- **The proof's "this month so far"**: the facts are there; the line is `ProofView`'s to print.
- **Leads and PERSONAL notices** keep the two-year rule, as after round 10.
