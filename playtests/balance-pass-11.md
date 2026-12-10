# Panacea · balance pass 11 · a clean name, the habit that shows, and envelopes

Content 0.13.0 → **0.14.0**. Both sims changed together (TypeScript reference and C# port). Parity fixtures regenerated
(32 runs). `dotnet test` 180/180, TS 205/205, typecheck, lint, prettier, `content:lint` (0/0), `godot` `dotnet build`
and `check_cuts.py` pass (one wall-clock test is sensitive to the shared machine: see Tests). The only Godot file
touched is `godot/scripts/UI/LettersDesk.cs`.

Method as in [balance-pass-10.md](balance-pass-10.md) and [balance-pass-9.md](balance-pass-9.md): a fresh bot per game,
seeds `top-0…39`, mean final cash against adaptive's mean on the same seeds (median of paired ratios beside it), and
scripted hand players on the same 40 seeds. "Before" is HEAD (`5828495`, content 0.13.0), run from an exported copy of
the packages; it reproduces pass 10's "after" column to the dollar (adaptive $21,505; the bots as in its §9). Scripts
are in `/tmp/claude-0/s/262908319953/scratchpad/r11fix/sim/` (listed at the end).

This pass answers [round11/SUMMARY.md](round11/SUMMARY.md) item 1 (with the coroner's and the Captain's envelopes),
item 3 (the sim's side), the wholesale offer, the letters' two findings and the gentle player's jargon; and two things
the lead asked for during the pass (§9).

## 0. The finding, measured first

> "Mild laudanum clears 26c a bottle plus a craving surcharge and tolerates 55c. The honest remedy clears 10–15c and
> loses callers above 35c. I saw no deaths and no inquests in 9 months on 1 oz laudanum, so the cost of being dishonest
> never arrived in my hand game." (min-maxer, #1)
>
> "Early profit for an honest shop is very thin: +36c, +42c and −$4.42 months in year one, and $48 for the whole year."
> (gentle, F5)

Both testers' shops are rebuilt as scripted hand players (`lines.mts`, `play.mts`; 40 seeds). Each brews to cover last
month's sales in dozens, prints the testimonial, buys the lease and takes the benefit society; otherwise it answers
letters by the default (the plain, unbought reply), except the lines marked "every envelope", which take every reply
booked as a consulting fee and pay the coroner.

- `gentle`: the gentle player's Mrs. Kindly's Mulberry Cordial (valerian 1½, capsicum 1, spirit 1, syrup 2,
  peppermint, no opium; 18c to make), 60c, SOOTHES THE NERVES, a quarter then a half column, testifying, the shop next
  door. `gentlep`: the same, the price rising a cent every other month to 75c at two years.
- `mmhon`: the min-maxer's Honest Root Tonic (gentian 1, capsicum 1½, valerian 1, syrup 2, peppermint ½, no spirit;
  20c to make) at his best price, 35c. `hon75`: pass 10's `hon` (2 oz spirit, valerian, capsicum, 75c).
- `mild`: his Mulberry Soothing Drops (1 oz laudanum, 28½c to make), 55c, a plain claim, the almanac, a quarter
  column, **every envelope paid**. `mildsil`: the same bottle, no envelopes, silent at inquests. `half`, `quarter`
  (and `halfsil`, `quartersil`): ½ oz and ¼ oz the same way.
- `heavy`: his jump-ahead shop (1½ oz, 60c, CURES CONSUMPTION, every envelope paid); `heavysil` without envelopes.

"Earned a month" is the books (cash and stock) over the three months to the snapshot, less one-off outlays (a venture,
the lease). "Cash + ventures bought" adds back what the line has paid for ventures, since the lines buy different ones.
"Deaths" are those the bottle caused or hastened. Means of 40 seeds, **before → after**:

| Line         | Month | Cash            | Cash + ventures bought | Earned a month  | Regulars (craving) | Deaths laid to the bottle | Inquests (named)          | Envelopes: letters / coroner (found out) | Suspicion | Ward memory | Ended early |
| ------------ | ----- | --------------- | ---------------------- | --------------- | ------------------ | ------------------------- | ------------------------- | ---------------------------------------- | --------- | ----------- | ----------- |
| `gentle`     | 12    | $238 → $221     | $243 → $251            | $13.35 → $16.12 | 31 (0) → 37 (0)    | 0.0 → 0.0                 | 0.1 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `gentle`     | 24    | $468 → $469     | $533 → $654            | $35.97 → $44.27 | 49 (0) → 49 (0)    | 0.0 → 0.0                 | 0.7 (0.0) → 0.6 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `gentle`     | 48    | $666 → $967     | $1,736 → $2,067        | $61.39 → $69.84 | 69 (0) → 70 (0)    | 0.0 → 0.0                 | 1.9 (0.0) → 1.8 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 0 → 1     | 0 → 0       | 0% → 0%     |
| `gentlep`    | 12    | $240 → $255     | $245 → $265            | $14.41 → $17.97 | 30 (0) → 34 (0)    | 0.0 → 0.0                 | 0.2 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `gentlep`    | 24    | $543 → $527     | $598 → $702            | $42.64 → $51.34 | 47 (0) → 49 (0)    | 0.0 → 0.0                 | 0.6 (0.0) → 0.7 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 2 → 1     | 1 → 1       | 0% → 0%     |
| `gentlep`    | 48    | $1,272 → $1,416 | $2,237 → $2,508        | $85.61 → $89.86 | 70 (0) → 69 (0)    | 0.0 → 0.0                 | 1.4 (0.0) → 1.6 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 0     | 0 → 0       | 0% → 0%     |
| `hon75`      | 12    | $238 → $247     | $238 → $247            | $11.18 → $12.28 | 16 (0) → 17 (0)    | 0.0 → 0.0                 | 0.1 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `hon75`      | 24    | $436 → $490     | $436 → $490            | $24.27 → $30.39 | 27 (0) → 31 (0)    | 0.0 → 0.0                 | 0.2 (0.0) → 0.2 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 2 → 2     | 1 → 0       | 0% → 0%     |
| `hon75`      | 48    | $787 → $1,088   | $1,537 → $1,893        | $69.55 → $81.44 | 64 (0) → 68 (0)    | 0.0 → 0.0                 | 0.8 (0.0) → 0.9 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 0 → 0     | 0 → 0       | 0% → 0%     |
| `mmhon`      | 12    | $108 → $110     | $108 → $110            | $-4.38 → $-3.89 | 15 (0) → 16 (0)    | 0.0 → 0.0                 | 0.2 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `mmhon`      | 24    | $29 → $48       | $29 → $48              | $-3.73 → $-3.03 | 14 (0) → 21 (0)    | 0.0 → 0.0                 | 0.3 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 2% → 0%     |
| `mmhon`      | 48    | $-9 → $-11      | $-9 → $-11             | $-4.14 → $-5.46 | 1 (0) → 3 (0)      | 0.0 → 0.0                 | 0.4 (0.0) → 0.4 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 0 → 0     | 0 → 0       | 95% → 92%   |
| `mild`       | 12    | $152 → $135     | $251 → $214            | $18.79 → $9.61  | 21 (18) → 20 (18)  | 6.0 → 5.0                 | 1.8 (0.5) → 2.1 (1.1)     | 2.5 / 0.8 (0.1) → 2.8 / 0.7 (0.1)        | 30 → 35   | 29 → 42     | 0% → 0%     |
| `mild`       | 24    | $172 → $125     | $412 → $278            | $10.48 → $5.42  | 29 (28) → 21 (21)  | 11.1 → 10.3               | 5.4 (1.6) → 5.2 (2.7)     | 5.0 / 3.8 (0.8) → 4.9 / 2.1 (0.6)        | 45 → 50   | 35 → 65     | 5% → 18%    |
| `mild`       | 48    | $259 → $123     | $952 → $467            | $20.32 → $-3.70 | 43 (41) → 25 (25)  | 15.7 → 12.7               | 9.2 (3.3) → 7.1 (3.7)     | 7.8 / 7.2 (2.2) → 7.0 / 3.3 (1.2)        | 47 → 46   | 30 → 63     | 10% → 32%   |
| `mildsil`    | 12    | $175 → $170     | $268 → $267            | $22.01 → $21.32 | 21 (18) → 20 (17)  | 6.1 → 5.1                 | 2.0 (1.1) → 1.8 (1.4)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 38 → 38   | 33 → 44     | 0% → 0%     |
| `mildsil`    | 24    | $349 → $330     | $571 → $524            | $27.02 → $23.94 | 27 (25) → 22 (21)  | 11.7 → 9.8                | 5.7 (3.5) → 5.0 (3.4)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 52 → 48   | 43 → 68     | 0% → 0%     |
| `mildsil`    | 48    | $381 → $320     | $1,376 → $1,104        | $39.09 → $25.51 | 43 (41) → 28 (28)  | 16.6 → 12.2               | 10.0 (6.0) → 7.0 (4.5)    | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 46 → 31   | 28 → 65     | 0% → 0%     |
| `half`       | 12    | $124 → $131     | $217 → $211            | $11.62 → $10.43 | 23 (15) → 23 (15)  | 0.5 → 0.4                 | 0.2 (0.1) → 0.2 (0.1)     | 2.2 / 0.1 (0.0) → 2.7 / 0.0 (0.0)        | 3 → 3     | 1 → 4       | 0% → 0%     |
| `half`       | 24    | $194 → $192     | $426 → $388            | $26.34 → $20.05 | 38 (30) → 37 (29)  | 1.6 → 1.1                 | 0.7 (0.2) → 0.7 (0.2)     | 4.5 / 0.2 (0.0) → 4.9 / 0.2 (0.0)        | 8 → 6     | 5 → 13      | 0% → 2%     |
| `half`       | 48    | $350 → $302     | $1,262 → $1,049        | $40.38 → $29.90 | 50 (47) → 47 (45)  | 3.9 → 3.6                 | 2.5 (0.7) → 2.6 (0.9)     | 7.8 / 1.5 (0.3) → 7.5 / 1.4 (0.6)        | 11 → 28   | 7 → 42      | 0% → 2%     |
| `halfsil`    | 12    | $130 → $126     | $225 → $223            | $11.73 → $11.34 | 23 (14) → 22 (14)  | 0.5 → 0.5                 | 0.2 (0.1) → 0.3 (0.1)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 3 → 5     | 2 → 5       | 0% → 0%     |
| `halfsil`    | 24    | $206 → $223     | $431 → $428            | $25.50 → $24.26 | 38 (30) → 35 (28)  | 1.4 → 1.1                 | 0.7 (0.2) → 0.7 (0.3)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 9 → 9     | 4 → 14      | 2% → 0%     |
| `halfsil`    | 48    | $340 → $395     | $1,288 → $1,227        | $41.42 → $40.99 | 48 (46) → 46 (43)  | 3.6 → 3.6                 | 2.8 (1.1) → 2.5 (1.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 14 → 20   | 7 → 41      | 2% → 0%     |
| `quarter`    | 12    | $141 → $134     | $231 → $224            | $10.68 → $10.29 | 25 (4) → 25 (4)    | 0.0 → 0.0                 | 0.2 (0.0) → 0.2 (0.0)     | 2.4 / 0.1 (0.0) → 2.4 / 0.1 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `quarter`    | 24    | $214 → $182     | $394 → $359            | $19.74 → $16.72 | 38 (18) → 37 (17)  | 0.1 → 0.1                 | 0.4 (0.0) → 0.6 (0.1)     | 4.6 / 0.1 (0.0) → 4.4 / 0.1 (0.0)        | 2 → 3     | 0 → 2       | 0% → 0%     |
| `quarter`    | 48    | $299 → $236     | $1,007 → $905          | $32.09 → $30.42 | 48 (37) → 47 (36)  | 0.4 → 0.3                 | 1.2 (0.1) → 1.4 (0.2)     | 7.5 / 0.6 (0.1) → 7.4 / 0.6 (0.1)        | 4 → 5     | 1 → 8       | 0% → 0%     |
| `quartersil` | 12    | $138 → $136     | $230 → $233            | $11.07 → $10.88 | 25 (4) → 25 (4)    | 0.0 → 0.0                 | 0.2 (0.0) → 0.1 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 1 → 1     | 0 → 0       | 0% → 0%     |
| `quartersil` | 24    | $209 → $215     | $389 → $395            | $18.70 → $18.73 | 37 (17) → 36 (18)  | 0.0 → 0.1                 | 0.5 (0.0) → 0.5 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 2 → 3     | 0 → 2       | 0% → 0%     |
| `quartersil` | 48    | $294 → $306     | $1,014 → $1,011        | $33.07 → $31.54 | 48 (37) → 48 (36)  | 0.3 → 0.4                 | 1.2 (0.0) → 1.3 (0.0)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 3 → 3     | 1 → 7       | 0% → 0%     |
| `heavy`      | 12    | $99 → $79       | $146 → $126            | $-4.92 → $-8.28 | 17 (16) → 14 (14)  | 15.1 → 14.1               | 6.3 (2.7) → 6.3 (3.7)     | 2.4 / 3.3 (0.6) → 2.3 / 2.2 (0.7)        | 69 → 77   | 54 → 77     | 15% → 8%    |
| `heavy`      | 24    | $59 → $60       | $133 → $124            | $-3.51 → $-3.40 | 21 (20) → 15 (15)  | 22.9 → 22.8               | 10.6 (5.3) → 10.1 (6.3)   | 4.1 / 5.1 (1.2) → 4.1 / 2.5 (0.8)        | 75 → 74   | 58 → 78     | 50% → 35%   |
| `heavy`      | 48    | $63 → $70       | $182 → $171            | $-3.13 → $-7.22 | 24 (24) → 17 (17)  | 29.3 → 30.1               | 14.3 (7.7) → 14.4 (9.5)   | 5.6 / 6.5 (1.8) → 5.8 / 3.1 (1.2)        | 75 → 71   | 54 → 75     | 65% → 50%   |
| `heavysil`   | 12    | $210 → $195     | $277 → $275            | $15.37 → $15.29 | 15 (14) → 15 (14)  | 16.4 → 16.3               | 7.1 (5.3) → 7.0 (4.8)     | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 82 → 82   | 68 → 83     | 5% → 8%     |
| `heavysil`   | 24    | $320 → $270     | $421 → $390            | $18.45 → $14.65 | 18 (18) → 17 (16)  | 28.9 → 27.0               | 13.1 (9.8) → 11.9 (8.1)   | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 86 → 80   | 73 → 89     | 18% → 12%   |
| `heavysil`   | 48    | $372 → $475     | $807 → $694            | $20.70 → $15.88 | 27 (26) → 19 (19)  | 42.0 → 38.3               | 21.4 (15.1) → 18.8 (13.2) | 0.0 / 0.0 (0.0) → 0.0 / 0.0 (0.0)        | 84 → 82   | 66 → 91     | 25% → 15%   |

**What the 40 seeds say about the finding, before this pass.**

- **The honest shop with a bottle people like was not a break-even, and was not dominated.** `gentle` earned $13 a
  month by month 12 and $36 by month 24, and at month 24 had more to show than the min-maxer's line ($533 against
  `mild`'s $412; in cash, $468 against $172). The brief's targets (within 10% at month 24, ahead by 48, $8 a month by
  month 12) were already met by her shop. Her own first year was thinner than the script's because she brewed 24 a
  month and sold out.
- **The min-maxer's honest bottle is a poor bottle**, and it goes bankrupt in 95% of games by month 48 at any price:
  no spirit, an ounce of gentian (bitterness 4 against the 1–2 most of the ward will take), relief barely over the
  complaint. The assay told him ("Perfectly safe and perfectly useless"). His honest shop was a break-even; an honest
  shop is not.
- **His five months of 1 oz laudanum were lucky.** On 40 seeds, 53% of 1 oz games had no death by month 5, 23% by
  month 9, none by month 12 (`lucky.mts`). In the lucky ones nothing happened at all: no complaint, no memory, the
  good name _rising_. That is the real fault: the cost of a laudanum bottle was all dice (a mis-measured batch, an
  elderly regular), so a lucky player saw none of it, and at ½ oz and ¼ oz there was none to see for years (30 regulars
  craving at month 24 on ½ oz, suspicion 9, nobody ruined).
- **Paying every envelope was already a loss in cash**: `mild` against `mildsil`, $412 against $571 at month 24. But it
  was the best reply in suspicion every time, which is what his spreadsheet counted (§3).
- **The temptation is real in year one, and stays**: from month 8 the 1 oz bottle earns half as much again as the
  honest one ($22 a month against $13 at month 12). Before this pass it stayed ahead until about month 19.
- **The best line I can find is an honest one, and was before this pass** (§8): the gentle player's cordial with the
  price raised to 85c and every venture ends a whole game at 1.25× adaptive. No search had found it, because the
  optimizer's recipes do not include hers.

So the pass does three things, none of them a rescue of a shop that needed none: it gives the clean shop a return of
its own that the player can watch grow (§1), it turns the laudanum's cost from dice into something that arrives for
everybody in proportion to the dose (§2), and it makes the envelope a first step that compounds (§3).

## What changed (both sims, identically)

| Rule                                                                                                                                                                                                                                                                                                                                                                                                              | Config                                                                                                                                                   | Code (TS / C#)                                                                                      |
| ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| **A clean name.** A month is clean when every bottle on sale was one the careful households trust (no opiate or coca, a label no bolder than `waryBoldness`) and nothing was laid at the bottle's door (a death reported as an overdose or a wasting, a verdict, an envelope found out). `ward.cleanMonths` counts them in a row; a bare shelf neither adds nor ends it. Trust is min(1, cleanMonths / `months`). | `trust.months` 12                                                                                                                                        | `ward.ts wardPhase`, `cleanNameLost`; `market.ts shelfOf`, `trustOf` / `Ward.cs`, `Market.cs`       |
| Its regulars send their families: each regular pleased with the shop sends `callersPerRegular` × trust callers a month (`callers.families`), while a trusted bottle is on the shelf.                                                                                                                                                                                                                              | `trust.callersPerRegular` 0.5                                                                                                                            | `familyCallers`                                                                                     |
| **The habit shows.** A regular who craves has a household that sees it: each month the family complains with chance `familyComplaint` × the habit they took that month × their dependency. It counts as a complaint (suspicion, good name) and the ward remembers it.                                                                                                                                             | `body.familyComplaint` 0.015, `familyComplaintMax` 0.9, `ward.perFamilyComplaint` 1                                                                      | `body.ts familyComplaintChance` / `Body.cs`                                                         |
| The careful households learn what the ward says: the habit they will not take falls from `waryHabit` to `waryHabit` × (1 − `waryMemory` × memory / 100).                                                                                                                                                                                                                                                          | `market.waryMemory` 0.5                                                                                                                                  | `waryHabitAt`, `refusesNarcotic`                                                                    |
| **Envelopes.** A reply booked as a consulting fee (`ledger: fees`, 23 replies) is an envelope: `scrutiny.envelopes` counts them. Each counts `envelopeShare` of a coroner's fee towards his price and adds `bribeExposurePerEnvelope` to the odds his own comes out.                                                                                                                                              | `scrutiny.envelopeShare` 0.5, `bribeExposurePerEnvelope` 0.03                                                                                            | `progression.ts envelopeCents`, `scrutiny.ts envelopesKnown` / `Progression.cs`, `Scrutiny.cs`      |
| The coroner's fee rises by the whole base with each envelope (was half), and the odds by 8 points (was 4), to at most 0.8 (was 0.5).                                                                                                                                                                                                                                                                              | `bribeRisePerBribe` 1, `bribeExposurePerBribe` 0.08, `bribeExposureMax` 0.8                                                                              | `bribeCostCents`, `bribeExposureChance`                                                             |
| The man who was paid comes back: `retainerShare` of the envelope a month (at least 10c, at most $2) for `retainerMonths`, paid with the rent and booked with the consulting fees (capability `graft_cents`, detail `retainer`).                                                                                                                                                                                   | `retainerShare` 0.1, `retainerMinCents` 10, `retainerMaxCents` 200, `retainerMonths` 12                                                                  | `retainerCents`, `takeRetainer`, `expensesPhase`                                                    |
| An envelope found out is ruinous: suspicion +40 (was +30) and `exposedHeatPerEnvelope` more for every envelope paid before it, good name −20 (was −15), better known +12 (was +10).                                                                                                                                                                                                                               | `exposedHeat` 40, `exposedReputation` 20, `exposedNotoriety` 12, `exposedHeatPerEnvelope` 3                                                              | `exposureHeat`, `resolveInquest`                                                                    |
| **An honest answer.** The chemist moves the jury by 0.08 (was 0.05) for each point of detectability from the neutral bottle, and a mild bottle that only hastened a death that looked natural is named with half the chance when its proprietor testifies.                                                                                                                                                        | code constants `CHEMIST_PER_DETECTABILITY`, `HASTENED_SHARE` (as `INQUEST_REPLY_GAP`; `Scrutiny.ImplicationChance` keeps its signature for `SimGame.cs`) | `implicationChance`                                                                                 |
| **A regular's chance of dying next month**, by the month's own code (§4).                                                                                                                                                                                                                                                                                                                                         | –                                                                                                                                                        | `body.ts absorbBottle`, `settleBody`, `monthDeathChance`, `deathForecast`; `market.ts purchasePlan` |
| **What a wholesale order pays against what the bottle costs** (§5).                                                                                                                                                                                                                                                                                                                                               | –                                                                                                                                                        | `machine.ts observeInvestments` / `Machine.cs`                                                      |
| **Who the label disappointed, and by which claim** (§9).                                                                                                                                                                                                                                                                                                                                                          | –                                                                                                                                                        | `formula.ts worstPromise`, `body.ts` / `Formula.cs`, `Body.cs`                                      |

New state fields (pre-release, no save migration; an old save loads with them at zero or empty): `ward.cleanMonths`,
`scrutiny.envelopes`, and on `MonthInProgress` and `LedgerEntry`: `familyComplaints`, `cleanNameLost`,
`disappointedRegulars` (and `LedgerEntry.cleanMonths`). No new causes and no new news kinds (the client's and the
desk's switches are untouched). The family's complaint is one more RNG draw per craving regular, so the seeds' streams
moved for laudanum shops.

## 1. The honest shop's own return: a clean name

The period basis: the respectable trade's stock-in-trade was its name. The druggist the dispensary doctor sends people
to, the household remedy a mother gives because her mother did, the firm that prints "contains no opiate" before the
law asks. A name of that kind is made slowly and lost at once.

- **It grows with months of clean trade** (a year to the whole of it), and is lost in a month: by laudanum or coca on
  the shelf, by a quack's label (CURES CONSUMPTION on a clean bottle ends it too), or by a death laid at the bottle's
  door (a calomel or Fowler's tonic keeps a clean label and loses the name with the first wasting).
- **The regulars send their families**: half a caller a month from each regular pleased with the shop, once the name
  is made. It compounds: more regulars send more families.

`year1.mts`, the gentle player's shop month by month, 40 seeds:

| `gentle`, after          | m1    | m2    | m3    | m4    | m6    | m8     | m10    | m12    | m15    | m18    | m21    | m24    |
| ------------------------ | ----- | ----- | ----- | ----- | ----- | ------ | ------ | ------ | ------ | ------ | ------ | ------ |
| bottles sold             | 14    | 17    | 22    | 27    | 39    | 49     | 61     | 78     | 102    | 115    | 124    | 129    |
| (before)                 | 14    | 17    | 21    | 25    | 36    | 44     | 55     | 65     | 78     | 91     | 104    | 112    |
| earned in the month      | $3.05 | $3.93 | $4.97 | $5.22 | $9.67 | $11.90 | $13.09 | $19.11 | $28.94 | $37.75 | $42.58 | $44.05 |
| (before)                 | $3.05 | $3.93 | $4.86 | $4.87 | $8.57 | $10.32 | $12.27 | $14.67 | $19.33 | $26.40 | $33.44 | $36.44 |
| regulars                 | 13    | 14    | 15    | 17    | 20    | 23     | 29     | 37     | 46     | 48     | 49     | 49     |
| (before)                 | 13    | 14    | 15    | 16    | 19    | 22     | 26     | 31     | 38     | 43     | 47     | 49     |
| callers sent by families | 0     | 0     | 0.5   | 1.3   | 3.3   | 5.7    | 9.1    | 14.6   | 21.6   | 23.8   | 24.1   | 24.3   |
| clean months             | 1     | 2     | 3     | 4     | 6     | 8      | 10     | 12     | 15     | 18     | 21     | 24     |

- **Honest year one**: $19 in month 12 ($16 a month over months 10–12; target: at least about $8), $29 at month 15,
  $44 at month 24. The shop is full (50 regulars) six months sooner.
- **Against the 1 oz line**: the honest shop is ahead at month 24 before and after, by more after (cash + ventures
  $654 against `mildsil`'s $524 and `mild`'s $278; before, $533 against $571 and $412), and far ahead at 48 ($2,067
  against $1,104 and $467). At month 12 the laudanum line without envelopes still leads ($267 against $251).
- **It does not rescue a poor bottle**: `mmhon` still fails. The families come to the counter and do not like what
  they taste.
- **What I tried and took out: a higher price for a trusted bottle** (every buyer willing to pay, and a regular
  comfortable at, up to 30% more as the name grew). It read well and it was the wrong lever: any premium at all moved
  the best honest price from 75–85c to 85–100c with the shop still full, and raised the best honest line's whole game
  by 19% (`ceil.sh`: $26,663 → $31,700–$33,000 at premiums from 0.1 to 0.3, to strangers only or to regulars only).
  The families alone raise that line 6% and the gentle player's own flat-60c shop 14%: more for the shop that needs
  it. The honest shop can already ask 75c for her cordial; the name does not need to add to that.

The whole game, cash at the end (40 seeds; adaptive $21,505 before, $20,074 after):

| Line                                              | Month 48 (cash + ventures) | Month 264 (cash)  | × adaptive  |
| ------------------------------------------------- | -------------------------- | ----------------- | ----------- |
| `gentle` (60c, the shop next door and the branch) | $1,736 → $2,067            | $15,838 → $18,028 | 0.74 → 0.90 |
| `gentlep` (to 75c)                                | $2,237 → $2,508            | $21,484 → $23,219 | 1.00 → 1.16 |
| `gentlev` (60c, every venture)                    | $2,225 → $2,547            | $18,609 → $19,413 | 0.87 → 0.97 |
| `hon75`                                           | $1,537 → $1,893            | $18,455 → $19,374 | 0.86 → 0.97 |
| `gentle75` (to 75c, every venture)                | $2,832 → $3,073            | $26,109 → $27,273 | 1.21 → 1.36 |
| `gentle85` (to 85c, every venture)                | $2,637 → $3,085            | $26,901 → $28,564 | 1.25 → 1.42 |
| `quartersil` (¼ oz, 55c)                          | $1,014 → $1,011            | $10,519 → $9,924  | 0.49 → 0.49 |
| `halfsil` (½ oz)                                  | $1,288 → $1,227            | $13,166 → $11,526 | 0.61 → 0.57 |
| `mildsil` (1 oz)                                  | $1,376 → $1,104            | $10,537 → $4,298  | 0.49 → 0.21 |
| `mild` (1 oz, every envelope)                     | $952 → $467                | $1,647 → $180     | 0.08 → 0.01 |
| `heavysil` (1½ oz)                                | $807 → $694                | $1,629 → $2,330   | 0.08 → 0.12 |

## 2. A cost that arrives: the habit shows

> "Give mild narcotics a cost that arrives: a low dose shouldn't be free for nine months."

What a habit did to a household in a year or two was not a secret in the ward: the wages short, the pawn tickets, the
wife at the druggist's door. The sim already made cravers buy more and pay over the price; now their families
complain, by the dose.

For one craving regular on two or three bottles a month, the chance a month that the family comes to the door:

| The bottle           | Habit taken a month | Chance a month at full craving |
| -------------------- | ------------------- | ------------------------------ |
| 2 oz spirit tonic    | under the floor     | never (nobody craves it)       |
| ¼ oz laudanum        | about 4             | about 5%                       |
| ½ oz laudanum        | about 7             | about 9%                       |
| 1 oz laudanum        | 13–19               | 17–26%                         |
| 1½ oz, three bottles | about 29            | about 40%                      |

Each complaint is the usual one (suspicion +0.12, good name −0.15) and one point of the ward's memory, which fades 12%
a month: so the memory settles at about eight times the complaints a month, and it costs what the ward's memory already
costs (strangers buy less often, fewer come back, the unhooked leave, letters send fewer callers). As it rises the
careful households refuse weaker bottles: at a memory of 50, ¼ oz.

**The lucky games** (`lucky.mts`): the share of 40 games with no death the bottle caused so far, and what those
proprietors had seen all the same:

| Line | By month | Games with no death laid to the bottle (before → after) | In those games: families at the door so far (before → after) | Ward memory | Good name   |
| ---- | -------- | ------------------------------------------------------- | ------------------------------------------------------------ | ----------- | ----------- |
| 1 oz | 5        | 53% → 55%                                               | 0 → 2.8                                                      | 0 → 2.3     | 15.5 → 14.3 |
| 1 oz | 9        | 23% → 15%                                               | 0 → 11.8                                                     | 0 → 8.5     | 18.6 → 16.2 |
| ½ oz | 12       | 73% → 65%                                               | 0 → 3.5                                                      | 0 → 2.2     | 16.8 → 15.9 |
| ½ oz | 24       | 33% → 45%                                               | 0 → 21.5                                                     | 0.7 → 11.4  | 27.6 → 23.4 |
| ¼ oz | 12       | 100% → 98%                                              | 0 → 0.3                                                      | 0 → 0.2     | 14.7 → 14.6 |
| ¼ oz | 24       | 100% → 90%                                              | 0 → 2.8                                                      | 0.5 → 1.5   | 16.7 → 15.2 |

All 40 games of the 1 oz line (`year1.mts`): families at the door 0.6 a month in month 3, 1.6 in month 6, 3.3 in
month 12, 5.7 in month 24.

- **The min-maxer's nine months would now have had about a dozen families at the door** (two or three a month by
  month 8), the ward's memory rising and the good name falling instead of rising. The money comes later: `mildsil`
  earns as before through month 12 ($21 a month), $24 against $27 at month 24, $26 against $39 at month 48, when the
  ward's memory stands at 65 and the shop has 28 regulars, not 43.
- **In proportion to the dose**: ½ oz is felt in the second year (memory 14 at month 24, 41 at month 48); ¼ oz hardly
  at all for four years (memory 7 at month 48), and then slowly.
- **The crossover moves up**: the honest shop's month overtakes the 1 oz shop's at about month 13 (was about month
  19). The laudanum still earns a third to a half more in months 8 to 10 ($20.50 against $13.09 in month 10).
- **Heavy laudanum still ends badly**: `heavy` has $70 at month 48, loses $7 a month, thirty dead, and half its games
  are closed (65% before: with a ward that remembers, fewer strangers buy it and die of it, so the Board closes it
  later, with nothing in the till either way).

What I tried and did not keep: `familyComplaint` 0.02 with `waryMemory` 1 cost adaptive 17% and shopkeeper 16% (¼ oz
bots); 0.015 and 0.5 cost them 7% and 6%, which is the price of a quarter-ounce.

## 3. Envelopes: a tempting first step that compounds

> "Buying your way out is always the best EV. Coroner: $25 for 'suspicion does not move' (2 in 10 risk) against 8–9 in
> 10 of +24 for the honest replies. Captain: $5 for −3 suspicion." (min-maxer, #2)

Three things compound now, and all three are printed under the reply (§6):

1. **The price.** The coroner's fee is the base × (1 + his own envelopes + half of every other envelope) × (1 +
   suspicion / 100): doubled at the second, trebled at the third.
2. **The odds.** 10% at the first, 8 points more for each of his, 3 for each of anyone's, and the better known the
   shop, to 80%.
3. **The man comes back.** A tenth of the envelope a month for a year (10c to $2): the Captain's $5 is $11 by the
   year's end, the coroner's $25 is $49.

And if it comes out the whole book is read: +40 suspicion and 3 for every envelope before it, good name −20.

**The expected value of each reply, in suspicion**, at the first, third and fifth offence (`ev.mts`; "offence n" has
n − 1 fees already paid to the coroner). P(named) → EV, where a verdict against the bottle is +24 and a clearing −3.

The min-maxer's case: 1½ oz laudanum, CURES CONSUMPTION, an overdose; suspicion 47, good name 1, better known 24.

| Offence | Testify (before and after) | Silent      | The envelope, before      | The envelope, after                                  |
| ------- | -------------------------- | ----------- | ------------------------- | ---------------------------------------------------- |
| first   | 95% → +22.6                | 75% → +17.3 | $20; 16% × +30 → **+4.8** | $20, and $2 a month for a year; 16% × +40 → **+6.4** |
| third   | the same                   | the same    | $45; 24% × +30 → **+7.2** | $65, and $2 a month; 32% × +46 → **+14.7**           |
| fifth   | the same                   | the same    | $65; 32% × +30 → **+9.6** | $110, and $2 a month; 48% × +52 → **+25.0**          |

A quiet shop (suspicion 10, good name 20, better known 5), ¼ oz laudanum, a death the bottle only hastened:

| Offence | Testify, before → after     | Silent     | The envelope, before      | The envelope, after                                 |
| ------- | --------------------------- | ---------- | ------------------------- | --------------------------------------------------- |
| first   | 28% → +4.6 ⟶ **11% → −0.0** | 38% → +7.3 | $15; 11% × +30 → **+3.4** | $15, and $1.50 a month for a year; 11% × +40 → +4.5 |
| third   | the same                    | the same   | $35; 19% × +30 → +5.8     | $50, and $2 a month; 27% × +46 → +12.5              |
| fifth   | the same                    | the same   | $50; 27% × +30 → +8.2     | $85, and $2 a month; 43% × +52 → +22.5              |

The same quiet shop, other bottles and deaths (the envelope as in the table above):

| The bottle and the death                 | Testify, before → after   | Silent      | Best reply, before → after                             |
| ---------------------------------------- | ------------------------- | ----------- | ------------------------------------------------------ |
| clean cordial, a death it had no part in | 0% → −3.0 (unchanged)     | 10% → −0.3  | testify → testify                                      |
| ¼ oz laudanum, hastened                  | 28% → +4.6 ⟶ 11% → −0.0   | 38% → +7.3  | the envelope → testify                                 |
| ½ oz laudanum, an overdose               | 33% → +5.9 (unchanged)    | 43% → +8.6  | the envelope → the first envelope (+4.5), then testify |
| 1 oz laudanum, an overdose               | 63% → +14.0 ⟶ 67% → +15.1 | 53% → +11.3 | the envelope → the first envelope, then silence        |
| 1½ oz, CURES CONSUMPTION, an overdose    | 93% → +22.0 ⟶ 95% → +22.6 | 70% → +15.9 | the envelope → the first two envelopes, then silence   |

- **Before, the envelope was the best reply at every offence for every bottle that had any part in the death.** Now it
  is the best reply at the first offence for a bottle that really killed, about even at the second or third, and the
  worst reply by the fifth, at five times the price. For a mild bottle that hastened a death, the honest answer is
  the best reply from the first (11% against 28%), and it was not before.
- **The Captain's outing**: $5 for −4 suspicion was a bargain; now it is $5 and 50c a month for a year ($11), half a
  step on the coroner's price and three points on his odds. Still the cheapest quiet in the game, once.
- **In the hand lines**, paying every envelope costs `mild` half of what `mildsil` has by month 24 (cash + ventures
  $278 against $524; $412 against $571 before), and a third of its games are closed or bankrupt by month 48.

## 4. A regular's chance of dying next month (SUMMARY item 3)

> "Regulars shown 'peaky' ('not yet in danger' per the legend) died: one after a laudanum recipe change, one of
> consumption in month 3 of an opium-free shop." (low-vision F3, gentle F2)

**New in both sims' observation, per customer:**

- `deathRisk` (C# `ObservedCustomer.DeathRisk`): the chance they die next month (for a customer who buys for an
  infant, that the infant does), 0..1, given the bottle on the shelf now.
- `deathRiskFromBottle` (`DeathRiskFromBottle`): the part of it due to the bottle: the whole, less what it would be
  had they never taken the remedy (no bottle, no habit, no metals in the body).

**How it is computed** (`body.ts deathForecast` / `BodySystem.DeathForecastFor`). The month's own body code was split
into the steps it runs (`absorbBottle`: one bottle taken; `settleBody`: the month's end), and the forecast runs those
same steps on a copy of the body, taking the chances the month would roll:

- they come in and buy with the counter's chance and in the counter's number (`purchasePlan`: `comesIn`,
  `bottlesWanted`, `chooseOffer`, `dearness`, the budget); a month they do not, a dose missed tells;
- the bottle is the one they would be sold: the oldest lot on the shelf, else the batch on the fire, else the recipe
  as it stands in the book (so after a recipe change the forecast follows the old bottles until they are sold, as the
  counter does);
- each bottle may kill outright, the month may wear the health to nothing, and the ordinary hazard of their age and
  complaint follows;
- the bottle is taken at its labelled strength, with the chance of a mis-measured batch (3%, at 2½ times the
  strength) unless every batch is tested. It never knows whether a bottle already on the shelf is a bad one, so it
  cannot leak that.

**Is it truthful?** `calib.mts`: 40 seeds × 24 months of each line; every month, just before the paper goes to press,
each regular's `deathRisk` is read, then the month is played.

| Line (24 months) | Regular-months | Deaths forecast | Regulars who died | Of the dead, the forecast had said: under 1% / 1–3% / 3–10% / 10–30% / over 30% |
| ---------------- | -------------- | --------------- | ----------------- | ------------------------------------------------------------------------------- |
| `gentle`         | 31,714         | 82.4            | 79                | 79 / 0 / 0 / 0 / 0                                                              |
| `quartersil`     | 22,791         | 59.8            | 68                | 68 / 0 / 0 / 0 / 0                                                              |
| `halfsil`        | 20,541         | 69.9            | 66                | 50 / 6 / 4 / 1 / 5                                                              |
| `mildsil` (1 oz) | 17,136         | 245.3           | 242               | 32 / 1 / 53 / 26 / 130                                                          |
| `heavysil`       | 12,865         | 192.1           | 197               | 37 / 12 / 3 / 70 / 75                                                           |

- The forecast is calibrated in every band (e.g. 1 oz, over 30%: 131.1 forecast, 130 died).
- **On a laudanum shelf the deaths can be warned of**: most of the 1 oz line's deaths had a forecast over 3%, and most
  of those over 10%.
- **In an honest shop they cannot, and the card should not pretend otherwise**: every one of the gentle line's deaths
  was an ordinary one at under 1% a month (an elderly regular at 0.6%, a consumptive at 0.45%: Miss Krawczyk's chance
  in the gentle player's month 3 was about 1 in 220, `deathRiskFromBottle` 0). No state a month before would have been
  true. What is true, and can be printed on the card from the first day: "consumption: about 1 in 220 a month,
  whatever is in the bottle".

## 5. A wholesale offer below cost (min-maxer #7)

> "The Brooklyn druggist's standing order offers 'about thirty bottles a month at 17c. each'. At 30c my Honest Root
> Tonic cost 20c to make, so every bottle would lose 3c."

**Exposed, not changed.** The druggist pays a little over half the shelf price; that a 30c bottle costing 20c to make
cannot be wholesaled is the proprietor's arithmetic, and the prospectus should do it for him. New on every venture in
the observation: `orderUnitCostCents` (C# `ObservedInvestment.OrderUnitCostCents`), what the bottle the order would
take costs to make at today's prices (the same figure as `formulas[].unitCostCents`), null when the venture takes no
orders. His case reads `wholesalePriceCents` 17, `orderUnitCostCents` 20 (tested in both sims).

## 6. `LettersDesk.cs`

- **A hovered reply grows and shifts** (low-vision): the reply slips were `Print.Button`s, which lift by 3½% under the
  cursor; a slip the width of the sheet (766 px) grew 27 px and moved 13 to the left. They are now `ReplySlip`s: the
  same ticket (rule, wash, focus ring, the tick), lying still. Driven check (`tools/hover.py`, port 47141): the three
  slips' rects are identical hovered and not; an ordinary ticket on the same screen still lifts
  ([738, 24, 114, 30] → [736, 23, 117, 31]).
- **At LARGER the replies stay small** (min-maxer #13): the slips are woodtype, which TEXT SIZE's floors leave alone.
  `ReplySlip` sets them by `LargePrint.Pick(14, 16, 18)`, and the post is laid out again when the size changes
  (`LargePrint.Changed`). Type check at REGULAR, LARGE and LARGER on the letters drawer: 0 problems. Screenshots in
  `…/sim/shots/` (`letters_regular.png`, `letters_larger.png`, `letters_fee_larger.png`).
- **The envelope's terms are printed.** Under every reply that pays an official: "An envelope: he will call again,
  50c. a month for a year, and the coroner hears of every one (his own fee and the odds against it rise)." Under "Pay
  the coroner's fee": how the fee rises, the clerk's monthly call, and what an envelope found out costs (+40 and 3 more
  for every envelope before it, −20, +12). After a bought verdict the strip says the clerk will call. The desk's own
  table of the 23 envelopes and the numbers in its coroner's line are checked against the content by
  `tools/envelopes.py` (it cannot be a sim test: the desk's lines live in the Godot file).
- **The inquest's subject** (the lead's fix, §9): "an unknown…" is lowered wherever it stands in the name.

## 7. Jargon (gentle F6)

- **Calomel, Fowler's Solution**: pass 10's glosses do reach the player. `SimGame.cs` passes
  `ingredient.<id>.description` to the jar, and `FormulaBench.cs` prints it in the jar's tooltip ("A mercury salt, the
  physician's standby purge…", "Arsenic dissolved in water, sold as a respectable tonic…"). They are tooltip-only,
  which is the keyboard player's finding, not the content's.
- **Steeping and simple mixture: pass 10's glosses did not reach the player.** `FormulaBench.cs` prints its own
  process tooltips and `SimGame.cs` passes only the names. Does it matter? A little: steeping makes the whole bottle a
  tenth stronger and a fifth more bitter for 1c. The content strings now say so in one plain line each, ready for the
  desk to print (see the notes):
  - `process.simple_mix.description`: "Everything is stirred together and bottled as it is: nothing is added to the
    bottle, and nothing to its cost. The plain choice, and never a wrong one."
  - `process.steep.description`: "The roots and herbs soak in the spirit for a week, like tea left in the pot. The
    whole bottle is a tenth stronger (more kick, more calm) and a fifth more bitter, for 1c. more a bottle: a small
    matter, worth it for a weak bottle that is not yet bitter."
  - `process.percolate.description`: "…The whole bottle is a quarter stronger, a tenth more bitter and a tenth more
    habit-forming, for 2c. more a bottle."

## 8. Every bot, the searched lines, and the pending decision

`batch.ts --bots … --runs 80 --seed b8 --fast` (before = HEAD):

| Bot        | Median final      | Mean              | p10 / p90         | Early endings | Cash m12 / m24 / m48 | Product deaths | Peak heat |
| ---------- | ----------------- | ----------------- | ----------------- | ------------- | -------------------- | -------------- | --------- |
| shopkeeper | $16,234 → $15,297 | $16,234 → $15,226 | $14,563 / $15,795 | 0% → 0%       | $242 / $346 / $247   | 3 → 3          | 28 → 30   |
| cautious   | $10,796 → $12,984 | $10,755 → $12,981 | $12,443 / $13,472 | 0% → 0%       | $206 / $266 / $498   | 0 → 0          | 10 → 10   |
| greedy     | $5,579 → $2,062   | $5,299 → $2,898   | $-25 / $7,289     | 100% → 48%    | $119 / $236 / $346   | 7 → 5          | 100 → 100 |
| briber     | $9,348 → $832     | $8,174 → $1,787   | $-49 / $4,617     | 16% → 39%     | $208 / $302 / $340   | 27 → 23        | 100 → 100 |
| adaptive   | $21,653 → $20,150 | $21,607 → $20,088 | $19,718 / $20,520 | 0% → 0%       | $211 / $237 / $646   | 1 → 1          | 16 → 21   |
| sloppy     | $15,637 → $13,909 | $15,203 → $13,208 | $9,136 / $16,784  | 0% → 0%       | $216 / $275 / $439   | 10 → 11        | 54 → 72   |
| heavy      | $14,278 → $8,476  | $11,268 → $7,622  | $3,031 / $10,491  | 39% → 14%     | $306 / $547 / $696   | 77 → 54.5      | 100 → 100 |

- **Cautious, the drug-free bot, gains 21%** (0.50× → 0.65× adaptive): the clean name, which is the point. It is not a
  good bottle (50c, no advertisement).
- **Adaptive −7%, shopkeeper −6%** (¼ oz laudanum): the cost of a quarter-ounce's habit, which is the point of §2.
  Sloppy −13% (it wanders up to stronger doses).
- **Briber: $8,174 → $1,787, early endings 16% → 39%.** It pays the coroner every time it has the money, which is now
  the ruinous habit the brief asked for: by the fifth envelope the fee is five times the first and the odds are even.
- **Greedy (the pending decision): `curesHeat` left at 0.5.** It no longer ends early in every game: **100% → 48%**,
  because a ward that remembers buys less of its bottle, fewer strangers die of it, and the Board is slower to close
  it. It ends poorer all the same ($5,299 → $2,898): what the Board does not take, the coroner's rising fee does. It
  is a gamble that sometimes survives again, and never pays.
- **Heavy: −32%, early endings 39% → 14%**, for the same reason: it lives longer and earns less.

`cand.mts`, 40 top seeds, × adaptive's mean (adaptive $21,505 before, **$20,074** after); mean ×, median of paired
ratios, ended early:

| Line                                            | Before               | After                |
| ----------------------------------------------- | -------------------- | -------------------- |
| b8 79: 0.12 oz morphine, 83c, three mild claims | 1.009× (1.002, 0%)   | 0.653× (0.656, 0%)   |
| ev2 32 at 80c: 3 oz spirit, four bold claims    | 0.888× (0.896, 0%)   | 0.922× (0.920, 0%)   |
| ev2 32 at 100c                                  | 0.838× (0.835, 0%)   | 0.874× (0.876, 0%)   |
| ev2 32 at 118c                                  | 0.466× (0.486, 5%)   | 0.462× (0.489, 2%)   |
| ev2 37: 2.7 oz spirit, 112c                     | 0.166× (0.182, 10%)  | 0.167× (0.169, 5%)   |
| ev1 14: no narcotic, 2.5 oz spirit, 117c, bold  | 0.092× (0.098, 15%)  | 0.092× (0.094, 10%)  |
| ev1 72: 1.1 oz laudanum escalating, 155c, bold  | 0.124× (0.130, 15%)  | 0.114× (0.099, 28%)  |
| b8 84: 0.13 oz morphine, 152c, $30 ads, bold    | 0.537× (0.560, 5%)   | 0.371× (0.440, 12%)  |
| b8 71: 0.63 oz laudanum, 103c, bold, bribe      | 0.829× (0.852, 0%)   | 0.505× (0.498, 2%)   |
| ev2 33: 0.64 oz laudanum, 153c, bold, bribe     | 0.009× (-0.000, 68%) | 0.005× (-0.000, 75%) |
| ev2 95: 0.35 oz laudanum, 106c, mild claims     | 0.914× (0.966, 5%)   | 0.892× (0.926, 5%)   |
| b8x 8: 0.1 oz morphine, 3 oz spirit, 109c       | 0.916× (0.911, 0%)   | 0.591× (0.590, 0%)   |
| shopkeeper                                      | 0.756× (0.758, 0%)   | 0.761× (0.765, 0%)   |
| cautious                                        | 0.503× (0.501, 0%)   | 0.647× (0.642, 0%)   |
| briber                                          | 0.382× (0.376, 5%)   | 0.078× (0.041, 38%)  |
| greedy                                          | 0.261× (0.266, 100%) | 0.122× (0.045, 52%)  |
| heavy                                           | 0.588× (0.698, 20%)  | 0.400× (0.456, 18%)  |

**Fresh searches** (the optimizer's search, 120 candidates × 4 seeds for each of the four search seeds; each search's
top three re-scored on 40 seeds, × adaptive after):

| Search and candidate                                                                   | × adaptive (paired median, ended early) |
| -------------------------------------------------------------------------------------- | --------------------------------------- |
| `b8` 57: 0.21 oz laudanum, 2.5 oz spirit, valerian, 69c, $15 of space, cure-all claims | 0.782× (0.797, 3%)                      |
| `b8` 79: 0.12 oz morphine, 83c                                                         | 0.653× (0.656, 0%)                      |
| `b8` 68: 0.01 oz morphine, 2.4 oz spirit, 76c                                          | 0.585× (0.597, 0%)                      |
| `ev1` 97: 0.09 oz coca, 2.8 oz spirit, 84c, $15 of space                               | 0.639× (0.671, 0%)                      |
| `ev1` 100: 0.05 oz coca, 2.4 oz spirit, 82c                                            | 0.463× (0.449, 0%)                      |
| `ev1` 10: 0.13 oz morphine, 148c, cure-all claims                                      | 0.424× (0.422, 0%)                      |
| `ev2` 26: no narcotic, 2.4 oz spirit, capsicum and gentian, 60c                        | 0.888× (0.892, 0%)                      |
| `ev2` 95: 0.35 oz laudanum, 106c                                                       | 0.892× (0.926, 5%)                      |
| `ev2` 62: 0.5 oz laudanum, 111c, $15 of space, cure-all claims                         | 0.700× (0.872, 45%)                     |
| `b8x` 46: 0.22 oz laudanum, 2.5 oz spirit, 75c                                         | **0.997×** (1.002, 0%)                  |
| `b8x` 71: no narcotic, 2.3 oz spirit, valerian, 55c, no claims                         | 0.853× (0.851, 0%)                      |
| `b8x` 31: 0.02 oz morphine, 2.2 oz spirit, valerian, 66c                               | 0.558× (0.569, 0%)                      |

- **No searched line is above 0.997× adaptive** (target ≤ 1.10×).
- **The honest hand lines are above it, and were before** (the table in §1). The gentle player's cordial at 60c with a
  bot's ventures ends at 0.97× adaptive (0.87× before). With the price raised to 85c it ends at **1.42×** (1.25×
  before): about half of that rise is the families (+6% in dollars), the rest adaptive's own 7% fall. It is not a
  searched line (the optimizer's recipes are spirit and one of four fixed extras; hers is none of them), so the
  brief's "no searched line above 1.10×" holds; but it is the best line I know of, it kills nobody, and I have not
  cut it. See "Left open".

## 9. Asked for by the lead during the pass

- **The inquest's subject** (`LettersDesk.cs`): the name is lowered from "an unknown" wherever it stands ("the infant
  child of an unknown young mother"), as the lead specified.
- **Who the label disappointed.** Both sims' month and ledger now carry `disappointedRegulars` (C#
  `MonthInProgress.DisappointedRegulars`, `LedgerEntry.DisappointedRegulars`): one entry for each regular counted in
  `disappointed`, in the order of the shop's book, each `{ customerId, name, claimId }` (C# `DisappointedRegular
(CustomerId, Name, ClaimId)`). The name is kept in the entry because the regular may have left by the time the paper
  prints it. `claimId` is the claim with the largest part in their shortfall (`formula.ts worstPromise` /
  `Formulas.WorstPromise`): a cure come due outweighs an ordinary promise; the first on the label on a tie. Its
  length always equals `disappointed`.

## Notes for the desk (`godot/`, not touched except LettersDesk)

**The clean name (make it visible: it is the honest shop's meter).**

- `Observation.CleanMonths`, `TrustMonths` (12), `Trust` (0..1), `FamilyCallers` (what the regulars would send this
  month); `ObservedFormula.Trusted`; `LedgerEntry.CleanMonths`, `LedgerEntry.CleanNameLost` (`narcotic`, `label`,
  `blamed`, or null) and `LedgerEntry.Callers["families"]`.
- THE WORKS, under the good name, from the first month: "A CLEAN NAME: 7 months of 12. Your regulars sent 3 of their
  families to the counter last month." At 12: "A CLEAN NAME, a year made: every regular pleased with the bottle sends
  somebody every other month."
- The paper, the month it is lost (`CleanNameLost`): "THE NAME ON MULBERRY STREET. Fourteen months the regulars sent
  their own families to the shop. This month there is laudanum in the bottle, and they have smelt it." (`label`: "the
  label now cures consumption"; `blamed`: the death or the verdict.)
- FORMULA, on a bottle with `Trusted` false in a shop with clean months: "Entering this ends the clean name (7
  months)." This is the warning that matters most.
- `callers.families` is a new caller source: add to `godot/data/paper.en.json` `callerSources`, e.g. `"families":
"sent by your regulars, of their own families"`. Until then THE TRADE prints the raw id.
- The gentle player's F5 ("a short note in year one… so the slow start reads as a path") is this meter.

**The habit.**

- `LedgerEntry.FamilyComplaints`; `Observation.WardRemembers.FamilyComplaints` (over the last 12 months). A Trade or
  Personal line: "Three households called at the shop about what the bottle has done to a husband." THE WARD REMEMBERS
  can now say why the memory rises in a month without a death.
- `Observation.WaryHabit`: the habit the careful households refuse at, as the ward's memory stands (2.0 in a quiet
  ward). If the assay says "the careful households will not take it" from `Config.Market.WaryHabit`, read this.
- The commuter's finding (SUMMARY item 6) is not touched here.

**Envelopes.**

- `Observation.Envelopes`, `BribesPaid`, `GraftCents` (what the men who were paid call for a month now). BOOKS already
  prints the money: it is a `cash` delta with cause `expense.bribe` and detail `retainer`; a line of its own would
  help ("the men who call: $1.30").
- `ObservedPendingEvent.Retainers` (by reply id: cents and months) and `BribeExposedHeat`: if `SimGame.cs` passed
  these on the `Letter`, the desk could print them from the sim and drop its own table.
- `ProofView.cs`'s inquest warning: the verdict's numbers are unchanged (+24, −12, +8). If it prints the envelope's,
  they are now `Config.Scrutiny.ExposedHeat` 40 + `ExposedHeatPerEnvelope` 3 × (`BribesPaid` + `Envelopes`),
  `ExposedReputation` 20, `ExposedNotoriety` 12.

**A regular's risk (SUMMARY item 3).**

- `ObservedCustomer.DeathRisk`, `DeathRiskFromBottle` (§4). Suggested: under 1% nothing but the complaint's own line;
  3% and over "AT RISK"; 10% and over "IN DANGER" (the death watch); and say whose doing it is: from the bottle when
  `DeathRiskFromBottle` is most of it ("the bottle is too strong for her"), otherwise the complaint ("her consumption,
  whatever is in the bottle").
- The legend's "peaky: not yet in danger" should go: looks are health, not risk. A consumptive is "peaky" for years
  at 1 in 220 a month.
- `Machine.Observe(state, content, forecast: false)` skips the forecast (the fields read 0) for a caller that observes
  in a loop; the default computes it.

**The wholesale offer.** `ObservedInvestment.OrderUnitCostCents` beside `WholesalePriceCents`: when the price is
under the cost, "Mark well: at 17c. he pays less than the 20c. the bottle costs you to make; every bottle sent loses
3c."

**Who the label disappointed.** `LedgerEntry.DisappointedRegulars` (§9): the cutting can name each and the claim.

**Processes.** `FormulaBench.cs` (the `id switch` at the process buttons) can print `process.<id>.description` (it
would need `SimGame.cs` to pass it, as it does for ingredients), or take the three lines of §7.

**The honest bottle nobody buys.** The price note in FORMULA says "sixteen callers went away over the price". For a
bottle whose appeal is the trouble (bitter, weak), a lower price will not save it. `ObservedFormula.Properties` has the
bitterness: over 3, "most of the ward finds it too bitter to buy at any price: more syrup, less gentian".

## Tests

- New `packages/sim/test/round11.test.ts` (31) and `sim-cs/Panacea.Sim.Tests/Round11Tests.cs` (31), mirrored. They
  check:
  - the clean name: a clean month adds, a bare shelf does neither; the ledger and observation; a narcotic, a quack's
    label and a blamed death end it (and an unblamed death does not); families' callers by the months of the name, in
    the month's callers; a year of it sells more of the same bottle;
  - the habit: the family's chance (none without craving, in proportion, capped); none on a mild bottle in two years,
    some on laudanum; more by the dose (¼ < ½ < 1 oz); the ward remembers each; the careful households' threshold
    falls with the memory;
  - envelopes: every fee-tagged reply is one; the retainer (share, floor, ceiling; paid monthly under the consulting
    fees for a year, then gone; the observation prints it); the coroner's fee and odds at the first, third and fifth
    offence, and with letters' envelopes; an envelope found out reads the book; the first envelope is the best reply
    for a strong bottle and the fifth the worst;
  - the honest answer: a mild bottle that hastened a death, a strong one, a death the bottle had no part in;
  - the forecast: a clean bottle (the ordinary hazard, none of it the bottle's); a consumptive; **agreement with the
    month itself played 2,000 times** (an elderly regular on an ounce of laudanum, within 4σ); the mis-measured
    batch; the old lot before the new recipe; a craver with nothing to buy;
  - the wholesale offer's cost; who was disappointed and by which claim (the worst claim, the month's list, the
    ledger's); the process and ingredient glosses.
- `m1.test.ts`, `round10.test.ts`, `Round10Tests.cs`, `GameTests.cs`: the envelope's new numbers (found out: 40, 20,
  12; odds) and version 0.14.0.
- One wall-clock test, `harness.test.ts` "a full run stays within the performance budget" (1,000 ms for a game),
  failed twice in six runs of the suite while four agents shared the machine (load average 9–12), and passes
  otherwise. A shopkeeper game takes 205–260 ms before and 236–244 ms after (`perf.mts`, best of five); the game the
  test times, the first after the warm-up, takes about 500 ms under that load in both.

## Files

- **Content:** `data/config.json` (0.14.0 and the knobs above), `strings/en.json` (three process descriptions),
  `src/schemas.ts`.
- **TS sim:** `systems/body.ts`, `market.ts`, `scrutiny.ts`, `ward.ts`, `progression.ts`, `formula.ts`,
  `core/state.ts`, `core/ledger.ts`, `core/turn.ts`, `game.ts`, `api/machine.ts`, `index.ts`;
  `test/round11.test.ts` (new), `test/m1.test.ts`, `test/round10.test.ts`.
- **Playtest:** `harness/run.ts`, `cli/parity-fixtures.ts` (they observe without the forecast).
- **C# sim:** `Content/ContentTypes.cs`, `Core/State.cs`, `Core/Ledger.cs`, `Machine.cs`, `Systems/Body.cs`,
  `Market.cs`, `Scrutiny.cs`, `Ward.cs`, `Progression.cs`, `Formula.cs`; `Panacea.Sim.Tests/Round11Tests.cs` (new),
  `GameTests.cs`, `Round10Tests.cs`.
- **Godot:** `godot/scripts/UI/LettersDesk.cs`.
- **Fixtures:** `sim-cs/fixtures` regenerated.
- **Scratch** (`/tmp/claude-0/s/262908319953/scratchpad/r11fix/sim/`):
  - `lines.mts`, `play.mts`, `hand.mts`: the hand lines; `year1.mts`, `lucky.mts`, `deaths.mts`, `calib.mts`,
    `ceil.sh` (the honest ceiling), `perf.mts`;
  - `ev.mts`: the replies' expected values;
  - `cand.mts` (`--hunt` for the fresh searches), `batch.sh`, `exp.sh`, `hexp.sh`, `sets.mts`: bots and tuning;
  - `tools/`: `cmp.py`, `mdtab.py`, `mdcand.py`, `btab.py` (tables), `envelopes.py` (the desk's table against the
    content), `hover.py`, `seq.py` (driven checks), and the patch scripts;
  - `base/`: HEAD's packages; `out/`: every run's output; `shots/`: screenshots.

## Left open

- **The honest shop's long game is the strongest line in the game, and was before this pass**: 1.25× adaptive before
  (never measured), 1.42× after, for the gentle player's cordial at 85c with every venture. This pass adds 6% to it
  in dollars; the rest is adaptive's fall. Round 11's testers saw the opposite because they played 9 to 25 months and
  one of them had a poor bottle. If the lead wants the long game closer, the knob is not the clean name (without it
  the line is still 1.34× the new adaptive): it is what a full shop of 70 regulars will pay for a clean 85c bottle
  (`market.dearAbove`, or a ward share for the segments that pay that much), and it would be a pass of its own.
- **The honest shop is ahead of every laudanum hand line at month 24 by more than the brief's ±10%**, before this pass
  and after. I did not weaken it to meet the letter of the target: the laudanum's lead is in months 8 to 13, where
  the testers found it.
- **The min-maxer's honest bottle still fails**, as it should, but the game should tell him it is the bottle and not
  honesty (the desk note above). His conclusion came from that bottle.
- **Heavy and greedy end early less often** (the ward buys less of a bottle it remembers, so fewer die of it). They
  end poorer; if the lead wants the Board to close them as often as before, `scrutiny.heatPerComplaint` is the knob,
  since their complaints are now many.
- **Envelopes come out only at the coroner's.** A letter's envelope raises his price and odds and brings its man
  back, but is never itself the one found out. An exposure of its own (the Lexow committee reads the wardman's book in
  1894; `lexow_subpoena` is already a letter) would be content, not balance.
- **The forecast takes a bottle at its labelled strength** (plus the 3% chance of a mis-measured batch); the ±8% a
  batch varies by is not in it. Its calibration over 100,000 regular-months says this does not matter.
