# Panacea

_A business in patent medicines. New York, 1885–1906._

[简体中文](README.zh.md)

You have a shop on Mulberry street, twenty-five dollars, a debt of a hundred and fifty, and six jars. One of them is laudanum. There is no
law about what goes into the bottle, or what you print on it. They call you Doctor. Nobody has asked.

![The counter: a customer, what the customer says, and what you could sell them](docs/screenshots/counter.png)

Panacea is a dark-satirical game about selling a patent medicine to people whom you get to know. It is played in
printed matter, black ink on newsprint, with Scheele's green kept for the product. It has a beginning and an end, and
takes two or three hours.

> **A note before the shop opens.** It shows drug use and addiction, deaths (among them the deaths of infants) and the
> frauds of the trade. The joke is on the sellers, and on the men who let them sell. It is never on the people they
> sold to.

## How it goes

| Year             | What you do                                                                                                                                                                                                                                             |
| ---------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **1885**         | **The counter.** Mix the bottle. Serve whoever comes in, and hear what they want it for. Then set an advertisement for the _Bowery Gazette_ out of headlines, promises and things that your customers have said. Next month's paper is what came of it. |
| **1886**         | **The round.** Other people's doors: a grocer, a dispensary, a saloon, a store with sixty girls on their feet, a woman who minds eleven infants. You choose what goes to each, and you can go and look at what it did.                                  |
| **1887**         | **The post.** You sell by mail, to people whom you'll never see. They write to you, thousands of them. There's a rack, with a word over each hole, and a printed answer for each word. Something has to go over the last hole.                          |
| **1888 to 1906** | **What became of it.** The years, one line at a time, with somebody at the door in some of them; then a magazine has a look at everything that you printed, there's a law, and you have a last label to set.                                            |

There's no score, but there's a list: what the year is for, and six other things that it might be, which pull against one another. Nobody
checks it but you. Every choice says what it will do. The game remembers what was in every bottle, who had it, what you promised in print and whether it
was so, and it's all brought up again, mostly by people who were there. Selling the truth is a way to play it. So is
the other thing.

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/desk.png" alt="The copy desk: an advertisement being set, with a headline, a promise and a testimonial"></td>
    <td width="50%"><img src="docs/screenshots/paper.png" alt="The front page of the Bowery Gazette, made out of what the shop did last month"></td>
  </tr>
  <tr>
    <td><b>The copy desk.</b> A headline, a promise, and somebody's own words. The type case only has what is on the shelf, or what somebody has said to you.</td>
    <td><b>The Bowery Gazette.</b> The deaths, the coroner's court and the front page are what your last month did.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/round.png" alt="The map of the ward in 1886, with the doors that the barrow goes to"></td>
    <td><img src="docs/screenshots/rack.png" alt="The rack in 1887: a word over each hole, and a printed answer under it"></td>
  </tr>
  <tr>
    <td><b>The round, 1886.</b> Each door has a use for the bottle, and a reason not to ask what is in it.</td>
    <td><b>The rack, 1887.</b> A sorter stops at the first word that they know. You decide which words those are.</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/month.png" alt="The end of a month: who came in, what the till took, what moved and why, and how far off the goal is"></td>
    <td><img src="docs/screenshots/years.png" alt="The later years: the street outside the shop, and the ledger being written under it"></td>
  </tr>
  <tr>
    <td><b>What the month came to.</b> Who came in, what it made, and what moved, with the reason for each.</td>
    <td><b>The years, to 1906.</b> They go by outside while the ledger is written up. Now and then somebody comes in.</td>
  </tr>
</table>

- **English and Simplified Chinese (简体中文)**, all of it, and it can be changed in the middle of a game. Another
  language is a set of files: see [Languages](sim-cs/Panacea.Slice/Languages/README.md).
- **Everybody has a voice**, and it changes with what they've been sold. There's music for every place and season, and separate volumes for
  voices, music and the rest.
- **Three sizes of type**, strong contrast, nothing told by color alone, and every screen worked from the keyboard if
  you'd rather.
- **It keeps your place by itself**, one shop at a time.

## Play the beta

1. Go to the [**Releases**](https://github.com/EnochZheng1/panacea/releases) page, and take the download for your
   system from the newest one.
2. Unpack it, all of it, into a folder of its own, and run it from there.

| System  | To run it                                                                                                                                                                                                     |
| ------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Windows | Run `Panacea.exe`. The build isn't signed, so SmartScreen may ask: choose **More info**, then **Run anyway**.                                                                                                 |
| macOS   | Open `Panacea.app` (Intel or Apple silicon). It isn't notarized, so the first time it has to be allowed under **System Settings → Privacy & Security → Open Anyway**. It hasn't been tried on a real Mac yet. |
| Linux   | `tar -xzf` the archive, and run `./Panacea.x86_64` (x86-64).                                                                                                                                                  |

**F11** is full screen, **Esc** is the menu, and the menu has the settings: the language, the size of type, the sound, and how much moves.
The game needs a graphics card that can do Vulkan, Direct3D 12 or Metal; without one, it falls back on OpenGL.

Your shop is kept in Godot's folder for the game:

| System  | Folder                                                      |
| ------- | ----------------------------------------------------------- |
| Windows | `%APPDATA%\Godot\app_userdata\Panacea\`                     |
| macOS   | `~/Library/Application Support/Godot/app_userdata/Panacea/` |
| Linux   | `~/.local/share/godot/app_userdata/Panacea/`                |

`year-1885.save` in it is a list of what you did, in plain text. If something goes wrong, that file is the best thing
that you could send with the report. A shop from the first beta opens in the second.

Every change to the game is also built, and the builds are attached to each run of the
[**Build the game** workflow](https://github.com/EnochZheng1/panacea/actions/workflows/build.yml) for thirty days.

## Run it from source

You need [Godot 4.7.2, the .NET build](https://godotengine.org/download), and the .NET 8 SDK.

```bash
cd godot && dotnet build
```

```bash
godot --headless --path godot --import
```

```bash
godot --path godot
```

The import is needed once, and again after art changes. Or open `godot/project.godot` in the Godot editor and press
Play. To export a build yourself, install Godot's export
templates for 4.7.2 (.NET) and run, for example:

```bash
cd godot && godot --headless --export-release Linux ../build/linux/Panacea.x86_64
```

The presets are `Linux`, `Windows` and `macOS`. Builds go to `build/`, which git ignores.

Arguments after `--` are for development, and never touch your shop:

| Argument                                 | What it does                                                                                   |
| ---------------------------------------- | ---------------------------------------------------------------------------------------------- |
| `--year-seed NAME`                       | A shop from a named seed                                                                       |
| `--year-play KIND --year-at MONTH:PHASE` | Let a scripted proprietor (`honest`, `kind`, `greedy` and others) play up to a point, and stop |
| `--lang zh`                              | Start in a language                                                                            |
| `--textsize larger`                      | Start at a size of type (`regular`, `large`, `larger`)                                         |
| `--shot out.png --frames 40`             | Save a picture of the screen, and quit                                                         |
| `--driver PORT`                          | Take clicks and keys over a local socket (see `godot/tools/drive.py`)                          |
| `--year-test`                            | Play whole games in every language, with no window, and say whether anything is missing        |

## How it's built

The rules and the words are in one small C# library with no screen in it (`Panacea.Slice`): the scenes, the letters and
the papers are JSON, with conditions on what the player has done. A save is a seed and a list of actions, and loading
it plays them again, so a shop comes back exactly, in any language. The screens are Godot.

| Path                       | What it is                                                                                    |
| -------------------------- | --------------------------------------------------------------------------------------------- |
| `godot/scripts/Year/`      | The screens of the game                                                                       |
| `sim-cs/Panacea.Slice/`    | Its rules, its content (`Content/`) and its translations (`Languages/`)                       |
| `sim-cs/Panacea.Slice.*`   | Its tests, and the scripted players that go through thousands of games to see what can happen |
| `godot/art`, `godot/tools` | The woodcuts, authored as SVG, and what builds them                                           |
| `docs/redesign/`           | The design of the game as it is now                                                           |

Before it there was a sandbox: the same shop, 264 months long, with a deeper market and no story. It can still be
played, from **THE SMALL PRINT** on the title page. It lives in the rest of `godot/scripts`, in `sim-cs/Panacea.Sim`
(ported from the TypeScript in `packages/`, and held to the same results by recorded games in `sim-cs/fixtures`), and
in the older documents.

### Checks

Requires Node 22.12+ and pnpm 10 for the TypeScript side, and the .NET 8 SDK for the C# side.

```bash
pnpm install
```

```bash
pnpm check
```

```bash
cd sim-cs && dotnet test
```

`pnpm check` runs formatting, lint, typecheck, the content linter and the TypeScript tests. Other commands:

| Command                                                      | What it does                                                         |
| ------------------------------------------------------------ | -------------------------------------------------------------------- |
| `pnpm content:lint`                                          | Validate the game data and its cross-references                      |
| `pnpm sim:batch --runs 100`                                  | Run every bot over many seeded games and print a balance report      |
| `pnpm sim:optimize --candidates 60 --seeds 4`                | Search for the most profitable strategy (the exploit hunter)         |
| `pnpm exec tsx packages/playtest/src/cli/parity-fixtures.ts` | Re-record the parity fixtures after a change to the rules or content |
| `python3 godot/tools/check_cuts.py`                          | Check the cropped art is up to date with its sources                 |
| `pnpm client:dev`                                            | The debug client                                                     |

Two workflows run on GitHub: `ci.yml` runs the checks on every push, and `build.yml` exports the game.

## Playtesting

The game has been reviewed so far by scripted players, and by panels of simulated first-time players, each with a
persona (a historian, a min-maxer, a low-vision player, a keyboard-only player). They play a build by hand through the
driver, and write a report. The reports are in [`playtests/`](playtests/). What it hasn't had yet is people. That's
what the beta is for.

## Documents

- [The redesign](docs/redesign/): the game as it is now, year by year
- [Game design](docs/GAME_DESIGN.md): the sandbox, and the rules the satire keeps
- [Technical plan](docs/TECHNICAL_PLAN.md): architecture and milestones (written for the first, TypeScript client;
  the engine note at its top describes the move to Godot)
- [Playtest and release pipeline](docs/PLAYTEST_PIPELINE.md)
- [Art pipeline](godot/art/README.md): the Gazette direction, how the woodcuts are made, and the asset log

## Credits

The art, the writing and the sounds are original to this repository; the woodcuts are authored as SVG and the sounds
are synthesised (`godot/tools`). Third-party material:

| Material                                    | Licence     | Notice                                   |
| ------------------------------------------- | ----------- | ---------------------------------------- |
| IM Fell English (and its lining-figure cut) | SIL OFL 1.1 | `godot/assets/fonts/OFL.txt`             |
| Liberation Serif figures                    | SIL OFL 1.1 | `godot/assets/fonts/OFL-Liberation.txt`  |
| Rye                                         | SIL OFL 1.1 | `godot/assets/fonts/OFL-Rye.txt`         |
| Noto Serif SC (cut down, as Panacea Song)   | SIL OFL 1.1 | `godot/assets/fonts/OFL-NotoSerifSC.txt` |
| LXGW WenKai (cut down, as Panacea Kai)      | SIL OFL 1.1 | `godot/assets/fonts/OFL-LXGWWenKai.txt`  |
| Poly Haven models and textures              | CC0 1.0     | `godot/assets/polyhaven/LICENSES.json`   |

Built with [Godot Engine](https://godotengine.org) (MIT).
