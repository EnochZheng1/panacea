# Languages

Everything in the game is written in English, and the English is the key. A language is a set of tables from each
English string to its translation, in files named for its code (`zh-scenes.json`, `zh-screens.json`, and so on: every
file that starts with `zh-` is read). The rules never look at what a string says, so a game is the same game, and a
save the same save, in every language.

To add a language:

1. Add its code and its own name for itself to `All` in `Lang.cs`, and, if it isn't written in Latin letters, a typeface
   for it to `Print.cs` (`tools/build_zh_fonts.py` shows how the Chinese ones were cut).
2. Get the list of everything to translate: `dotnet run --project sim-cs/Panacea.Slice.Play -c Release -- --strings`
   prints `[file, where, English]` for each string, content first and the screens after it.
3. Write the tables. `{dr}`, `{n}` and the like are filled in by the game, and so are `{0}`, `{1}`: keep the ones that
   carry a name or a figure, in whatever order the language wants, and drop the ones that only make the English agree
   (`{are}`, `{have}`, the `{1}` that is an "s"). Words in `[square brackets]` in the letters are the ones that a sorter
   would stop at: mark the same ones, in the same order, using the words of the rack.
4. Run the tests. They fail if anything has been left in English, if a gap has gone missing, or if a game comes out
   differently from the same game in English.

`zh.md` is the guide that the Chinese was made to.
