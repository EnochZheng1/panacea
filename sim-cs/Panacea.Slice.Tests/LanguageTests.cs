using System.Text.Json;
using System.Text.RegularExpressions;
using Panacea.Slice;
using Panacea.Slice.Play;
using Xunit;

namespace Panacea.Slice.Tests;

/// <summary>That every language has the whole of the game in it, and that it's the same game. They change the language, which there is one of, so they don't run beside anything else.</summary>
[CollectionDefinition("language", DisableParallelization = true)]
public sealed class LanguageCollection { }

[Collection("language")]
public sealed partial class LanguageTests
{
    private static readonly List<(string File, string Where, string Text)> English = Keys.All();
    public static IEnumerable<object[]> Languages => Lang.All.Where(l => l.Code != Lang.English).Select(l => new object[] { l.Code });

    private static Dictionary<string, string> Table(string code)
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in Directory.GetFiles(Path.Combine(Keys.Root(), "sim-cs", "Panacea.Slice", "Languages"), $"{code}-*.json").OrderBy(f => f, StringComparer.Ordinal))
            foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f))!) Assert.True(all.TryAdd(k, v), $"{Path.GetFileName(f)} has a second translation of: {k}");
        return all;
    }

    [GeneratedRegex(@"\{[^{}]*\}")] private static partial Regex Gap();

    private static T In<T>(string code, Func<T> f)
    {
        Lang.Set(code);
        try { return f(); }
        finally { Lang.Set(Lang.English); }
    }

    [Theory, MemberData(nameof(Languages))]
    public void Nothing_is_left_in_English(string code)
    {
        var table = Table(code);
        var left = English.Where(k => !table.TryGetValue(k.Text, out var t) || t.Length == 0 && k.Text.Trim().Length > 0).Select(k => $"{k.File} {k.Where}: {k.Text}").ToList();
        Assert.True(left.Count == 0, $"{left.Count} strings aren't in {code}:\n" + string.Join("\n", left.Take(40)));
    }

    [Theory, MemberData(nameof(Languages))]
    public void Nothing_is_translated_that_is_not_there(string code)
    {
        var there = English.Select(k => k.Text).ToHashSet(StringComparer.Ordinal);
        var stale = Table(code).Keys.Where(k => !there.Contains(k)).ToList();
        Assert.True(stale.Count == 0, $"{stale.Count} keys of {code} are of nothing in the game:\n" + string.Join("\n", stale.Take(40)));
    }

    [Theory, MemberData(nameof(Languages))]
    public void The_gaps_in_a_translation_are_those_in_the_English(string code)
    {
        var bad = new List<string>();
        foreach (var (k, v) in Table(code))
        {
            var gaps = Gap().Matches(k).Select(m => m.Value).ToHashSet();
            foreach (var g in Gap().Matches(v).Select(m => m.Value).Where(g => !gaps.Contains(g))) bad.Add($"{g} isn't in the English of: {k}");
            // a figure or a name that's left out is a figure that nobody is told; what only agrees with one may go
            foreach (var g in gaps.Where(g => Regex.IsMatch(g, @"^\{(dr|DR|cash|debt|putby|remedy|n|N|readers|Readers|headline|lies|ads|law|reads|word|far|Far|Sold|half)\}$") && !v.Contains(g, StringComparison.OrdinalIgnoreCase))) bad.Add($"{g} has been left out of: {k} => {v}");
            // the sorter's words are marked in the same order
            if (k.Count(c => c == '[') != v.Count(c => c == '[') || v.Count(c => c == '[') != v.Count(c => c == ']')) bad.Add($"the marked words don't agree: {k} => {v}");
            if (v.Contains("::", StringComparison.Ordinal) || v.Contains('|', StringComparison.Ordinal)) bad.Add($"a condition or a bar has got in: {v}");
        }
        Assert.True(bad.Count == 0, $"{bad.Count}:\n" + string.Join("\n", bad.Take(40)));
    }

    /// <summary>A game's figures, without a word of its text.</summary>
    private static string Figures(Game g)
    {
        var s = g.S;
        return string.Join("|", g.Actions, s.Month, s.Phase, s.Cash, s.Debt, s.PutBy, $"{s.Talk:0.000}", $"{s.GoodName:0.000}", s.Names, s.Eased, s.Far.Count, g.FarDead, g.AllSold, g.Last,
            string.Join(",", s.Flags.OrderBy(f => f, StringComparer.Ordinal)), string.Join(",", s.Deaths.Select(d => $"{d.Month}{d.Person}{d.Of}")), string.Join(",", s.Books.Select(b => b.CashEnd)), string.Join(",", s.Seen.OrderBy(x => x, StringComparer.Ordinal)));
    }

    [Theory, MemberData(nameof(Languages))]
    public void It_is_the_same_game_in_every_language(string code)
    {
        foreach (var kind in Players.Kinds)
            for (var i = 0; i < 2; i++)
            {
                var seed = $"tongue{i}";
                var en = Players.Play(kind, seed, to: 1906);
                var save = en.Save();
                var other = In(code, () => (Played: Figures(Players.Play(kind, seed, to: 1906)), Loaded: Figures(Game.Load(save)!)));
                Assert.Equal(Figures(en), other.Played);
                // a save goes over from one language to the other
                Assert.Equal(Figures(en), other.Loaded);
            }
    }

    /// <summary>The paper sets what comes before the dash as a heading.</summary>
    [Theory, MemberData(nameof(Languages))]
    public void Every_paragraph_about_the_city_has_a_heading(string code) => In(code, () =>
    {
        var bad = English.Where(k => Regex.IsMatch(k.Text, @"^[A-Z ]+\.—")).Select(k => Lang.T(k.Text)).Where(t => t.IndexOf(Lang.T(".—"), StringComparison.Ordinal) is < 1 or > 12).ToList();
        Assert.True(bad.Count == 0, string.Join("\n", bad));
        return 0;
    });

    [Theory, MemberData(nameof(Languages))]
    public void Nothing_that_is_asked_for_is_missing(string code) => In(code, () =>
    {
        Lang.Missing.Clear();
        Lang.Watching = true;
        foreach (var kind in Players.Kinds) Players.Play(kind, "watch", g => { g.Trade(); _ = g.Paper; foreach (var _ in g.Options()) { } }, to: 1906);
        Lang.Watching = false;
        var left = Lang.Missing.Where(m => m.Any(char.IsLetter)).ToList();
        Assert.True(left.Count == 0, $"{left.Count} asked for and not in {code}:\n" + string.Join("\n", left.Take(40)));
        return 0;
    });
}
