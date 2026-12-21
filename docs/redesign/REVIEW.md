# Panacea · whole-game review, and what to redo

December 2026. A fresh look at the game as a player meets it, not another list of fixes. I read the design document
against the build, played the opening by hand from the title page (January to May 1885), looked at the proof in 1890
and 1897 and at the ending, and ran 18 full bot games to see how the 22 years unfold.

## The short version

The writing, the art, the period detail and the simulation are good. **The game built around them is not yet a good
game**, and more fix passes will not make it one. First-time scores have sat between 6.8 and 7.2 for seven rounds.

Keep the engine, the voice and the art. **Redo what the player does each month, how the 22 years are shaped, and the
screen it all happens on.** Build a short playable slice first, and only go on if it is clearly better.

## What is wrong

### 1. The game runs out after about five years, and then lasts another seventeen

| In a bot's full game (6 games each) | Shopkeeper      | Adaptive        | Cautious        |
| ----------------------------------- | --------------- | --------------- | --------------- |
| Last new venture bought (median)    | month 60        | month 43        | month 52        |
| Regulars in 1891, and in 1906       | 69, 70          | 69, 70          | 69, 69          |
| Cash in 1891, and in 1906           | $1,690, $14,933 | $3,167, $19,316 | $1,508, $12,711 |

There are nine unlocks and eight ventures for 264 months. By about 1890 everything is bought, the shop is full at 70
regulars, and money piles up with nothing to spend it on. That is roughly three-quarters of the game.

![The proof in January 1885 and in July 1897](today-1885-and-1897.png)

No tester has played past about 26 months by hand, so the scores only describe the opening. Round 7's completionist
did say it, from jump-ahead samples: "a long middle that doesn't change". We answered with new wording in the paper,
not with new things to do.

### 2. A month is mostly chores

In 89% of months the bots change nothing about the recipe, price, claims, advertising or ventures, and most of the
rest is renewing the almanac. A bot is not a person, but these bots do well: the game does not ask for more. What it
does ask for, every month, is ordering stock and lighting the still. My own months took 6 to 11 clicks, most of them
restocking.

The formula book is the best toy in the game, and it is finished in the first minute.

### 3. The core verb is a row of switches

The design says "writing the lies is the core verb" and "the player composes claims, labels and testimonials by hand".
In the build it is seven claims, each on or off. The other promises that would have carried the middle years were never
built:

| Promised in the design                                       | In the build                                                |
| ------------------------------------------------------------ | ----------------------------------------------------------- |
| Ad copy, page position and layout by hand                    | Seven claims on or off, five ad sizes                       |
| Testimonials solicited, bought, forged, and used as evidence | One kind of letter to print or file                         |
| Buying the press (the red clause)                            | Not a system                                                |
| Six regions, seven channels                                  | One shop, plus a few standing orders                        |
| Three to five rivals who act                                 | Rival ads as jokes; one rival, in letters                   |
| Recurring named people with loyalty and leverage             | Letters, some of which remember you                         |
| Four starting characters                                     | Two in the data, never offered to the player                |
| Quiet months that pass by themselves                         | Every month is played                                       |
| Endings that depend on what you did                          | Three (bankrupt, shut down, the Act), plus a career summary |

### 4. The people are rows in a table

In my first five months two regulars died, a jury sat, and the verdict went against the bottle. That is the game's
great strength. But I had never spoken to either of them. The counter shows figures with labels; you cannot do anything
with them. And the inquest, which should be the worst moment of the year, reads: "suspicion +24, good name −12, better
known +8 … about 9 in 10 for naming."

We added those numbers because testers asked for them. They made the game fair, and made a death into arithmetic.

### 5. The screen is a dashboard in costume

The proof holds about ten panels at once and 260 to 400 words. The paper adds 640 words or more, so a full run is at
least 170,000 words, about two novels. Good name, cash, stock and suspicion appear in several places each. Every round
added a panel, a note or a tooltip to explain the others.

### 6. There is nothing to want

The game never says what the proprietor is after, owes or fears. After my five months the $150.00 was $147.52. A
22-year run by a scripted shop ended on $305 and a headline about the law, not about me.

## What to keep

- **The Gazette.** Reading what your choices did in a newspaper is original and works. All eleven rounds praise it.
- **The writing and the research**: 180 letters, the news of each month, the ads.
- **The woodcut art**, which is far better than its current size on screen lets anyone see.
- **The simulation**: tolerance, craving, withdrawal, deaths that come later. It is tested, exact and replayable.
- The formula book, the press moment, saving, keyboard play, text sizes.

## The redesign

**One idea to build around: whatever you print is kept, and so is everyone who believed it.**

### A month in three acts

**The counter.** A few people come in, one at a time, full height, and speak. You decide what each one leaves with.
This is where recipes matter, because you are handing the bottle to someone. (Druggists really did prescribe across the
counter, and the trade had a name for it: counter prescribing.)

![Mock-up: the counter](counter.png)

**The copy desk.** The front page is the board. You build one advertisement from lines, a cut and a testimonial, in the
column beside the deaths. You can use what people said to you at the counter, whether or not they meant it that way.

![Mock-up: the copy desk](copy-desk.png)

**The press, and the paper.** As now, but shorter: a front page of about 150 words that is all consequence, with the
rest of the paper there for anyone who turns the page.

Stock, bottling and orders become a standing instruction to the boy. You touch them when something goes wrong.

### Twenty-two years in five chapters, about 60 editions

Quiet months pass by themselves. Each chapter brings one new thing to do and takes an old chore away.

| Chapter              | The new thing                                   | What you stop seeing                |
| -------------------- | ----------------------------------------------- | ----------------------------------- |
| 1885 · The Counter   | Selling face to face, to people you know        |                                     |
| 1888 · The Page      | Writing advertisements; testimonials            | The drug orders                     |
| 1893 · The Road      | Travelling men and the post; hard times         | Most customers: they become letters |
| 1898 · The Trade     | Rivals, and buying the newspapers' silence      | Letters: they become figures        |
| 1905 · The Reckoning | The exposé, the Act, and what goes on the label | The figures become names again      |

This turns growth into the point of the game: **the more you sell, the less you see.** The faces go from the counter to
the post to a column of numbers, and at the end the names come back.

### An ending made of your own words

In 1905 a reporter prints your advertisements, the ones you wrote, beside what happened to the people who believed
them. The save already records every action, so this can be exact. An honest player gets a very different article.

![Mock-up: the reckoning](reckoning.png)

### About a dozen people who last

A customer family, the boy, the coroner, the editor, the rival, the reporter. The best of the 180 letters are given to
them, so that when someone writes you know who they are. The other customers stay simulated, as now.

### Something to want

A debt with a name on it from the first page, then a choice of what the money is for.

### Numbers in the ledger, not on the people

Choices say what will happen in words. Exact figures stay one press away in the books, and a setting prints them on
every choice for players who like the arithmetic; several testers did.

## Three ways to go

|                                       | What changes                                                                                                              | What it would fix                   | Risk                                                                            |
| ------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- | ----------------------------------- | ------------------------------------------------------------------------------- |
| **A. Repair**                         | Fewer, faster months; automatic stock; more ventures                                                                      | The chores, part of the long middle | Low, but it is still the same game: I would expect small gains                  |
| **B. Rebuild the play (recommended)** | The three acts, five chapters, the cast, the ending, a new main screen. The simulation, art, writing and paper are reused | All six problems                    | Medium: balance and most screens are redone, and the current saves stop working |
| **C. Start again**                    | Everything                                                                                                                | The same as B                       | High, and it throws away the parts that work                                    |

## How to do B without betting everything

1. **A slice: 1885, twelve editions**, with the counter, the copy desk, four or five of the lasting people, the debt,
   and a small version of the reckoning at the end. The current game stays as it is.
2. **Test it against the current opening**, with the same testers playing both. Go on only if the slice clearly wins.
3. **Put it in front of a few real people.** Every tester so far has been simulated. They are good at finding bugs and
   contradictions, and they were not able to tell us the game was dull. Three to five people, watched without help,
   will say more about fun than another round of reports.
4. If it wins, build the chapters one at a time, each playable to the end before the next begins.

## Open questions

- Does the player keep choosing each month in the later chapters, or only at the turning points?
- How much should an honest run differ: a harder version of the same story, or its own?
- Sixty editions is a target of four to five hours. Is that the length you want? The design document says 8 to 12.

The three mock-ups are pictures made from the game's own art and type. None of it is playable yet, and the wording in
them is a sketch.
