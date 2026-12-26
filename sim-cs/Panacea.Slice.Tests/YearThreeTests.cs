using Panacea.Slice;
using Xunit;

/// <summary>1887 by post, the years between, and the last morning in 1906.</summary>
public class YearThreeTests
{
    private static readonly Content C = Content.Load();
    private static readonly string[] Everyone = [.. Players.Kinds, Players.Fickle, Players.Reformer, Players.Dull];

    private static IEnumerable<string> Whens() =>
        C.Letters.Select(l => l.When).Concat(C.Letters.SelectMany(l => l.Choices).Select(c => c.When)).Concat(C.Forms.Select(f => f.When)).Concat(C.Answers.Select(a => a.When)).Concat(C.Buys.Select(b => b.When)).OfType<string>()
            .Concat(C.Copy.Where(k => k.Key.EndsWith("87", StringComparison.Ordinal) || k.Key.Contains("87:") || k.Key.Contains("06") || k.Key.StartsWith("year:") || k.Key.StartsWith("x:") || k.Key is "theend" or "last").SelectMany(k => k.Value).Where(v => v.Contains("::")).Select(v => v[..v.IndexOf("::", StringComparison.Ordinal)]));

    [Fact]
    public void EverythingTheLettersNameExists()
    {
        var set = C.Scenes.SelectMany(s => s.Do.Concat(s.SellDo).Concat(s.Choices.SelectMany(c => c.Do))).Concat(C.Buys.SelectMany(b => b.Do)).Where(e => e.StartsWith("flag ")).Select(e => e[5..])
            .Concat(Game.LaterFlags(C)).Concat(["inquest", "named", "cleared", "labelled", "short", "sold_opium", "art_ruin", "art_dead", "art_liar", "art_plain", "art_silent", "goal_done", "sugar"]).Concat(C.Doors.SelectMany(d => new[] { "word_" + d.Id, "broke_" + d.Id })).ToHashSet();
        var g = new Game("t", "Merriweather");
        foreach (var when in Whens())
            foreach (var n in Conditions.Names(when))
            {
                g.Value(n);
                if (n.StartsWith("f.")) Assert.True(set.Contains(n[2..]), $"{when}: {n}");
            }
        foreach (var e in C.Letters.SelectMany(l => l.Do.Concat(l.Choices.SelectMany(c => c.Do))))
        {
            var w = e.Split(' ');
            if (w[0] == "line") Assert.True(C.LineBy.ContainsKey(w[1]), e);
            if (w[0] == "news") Assert.True(C.NewsBy.ContainsKey(w[1]), e);
        }
    }

    [Fact]
    public void AReturnedLetterHasTheWordsItSaysItHas()
    {
        foreach (var (k, v) in C.Copy.Where(x => x.Key.StartsWith("back:", StringComparison.Ordinal) && x.Key is not ("back:word" or "back:rest")))
            foreach (var t in v)
            {
                var at = t.IndexOf("::", StringComparison.Ordinal);
                var words = t[..at].Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
                var said = System.Text.RegularExpressions.Regex.Matches(t[at..], "[A-Z]{3,}").Select(m => m.Value).Where(w => Game.AllWords.Contains(w)).ToHashSet();
                Assert.True(words.SetEquals(said), $"{k}: {t}");
            }
    }

    [Fact]
    public void ThePostAddsUp()
    {
        foreach (var kind in Everyone)
        {
            var seen = new HashSet<string>();
            var sorts = 0;
            var g = Players.Play(kind, "adds", x =>
            {
                if (x.Year != 1887 || x.S.Phase != Phase.Paper || x.S.Sorts.Count == sorts) return;
                sorts = x.S.Sorts.Count;
                var last = x.LastSort!;
                Assert.Equal(x.S.Sorts.Sum(s => s.Holes.Sum(h => h.Dead)), x.Back);
                foreach (var h in last.Holes.Where(h => h.Dead > 0))
                {
                    var said = x.Returned(last, h);
                    Assert.True(said.Length > 0 && (h.Word.Length == 0 || said.Contains(h.Word)), $"{h.Word}: {said}");
                    Assert.True(seen.Add(said), "twice: " + said);
                }
            }, to: 1906);
            Assert.Equal(g.Exposed!.Named.Count, g.S.Deaths.Count(d => d.Of == "bottle") + g.ToldOf.Count);
            // every cent that went through the till is on some page of the Book
            Assert.Equal(g.S.Petty.Where(p => !p.Own).Sum(p => p.Cents), g.S.Books.Sum(b => b.Had - b.Gave));
            // and so is what was put by, or paid back; and what was short, which Mr. Tuttle lent
            var net = g.S.Books.Sum(b => b.Taken + b.Doors + b.Post - b.Drugs - b.Rent - b.Stamps - b.Space);
            Assert.Equal(g.S.Cash, Game.StartCash + net + g.S.Petty.Sum(p => p.Cents));
        }
    }

    [Fact]
    public void ALetterSaysTheWordsItIsSortedBy()
    {
        foreach (var l in C.Letters)
        {
            // whoever writes to say thank you, or that it’s too late, hasn’t used any of them
            Assert.True(l.Words().Any() || l.Who.Length > 0 || l.Weight <= 5, l.Id);
            foreach (var w in l.Words()) Assert.True(Game.AllWords.Contains(w), $"{l.Id}: no sorter knows {w}");
            Assert.Contains(l.Kind, Game.Kinds);
            foreach (var k in l.Got.Keys) Assert.True(k == "any" || C.Answers.Any(a => a.Sends == k), $"{l.Id}: {k}");
        }
    }

    [Fact]
    public void AnybodyCanGoOnToTheVeryEnd()
    {
        foreach (var kind in Everyone)
            for (var i = 0; i < 4; i++)
            {
                var step = 0;
                var g = Players.Play(kind, $"end{i}", at =>
                {
                    Assert.True(at.S.Cash >= -1500);
                    if (at.Year > 1886 && at.S.Phase == Phase.Counter) Assert.True(at.Options().Count > 0, at.Scene?.Id);
                    if (at.Year > 1886 && at.Scene is { } s)
                    {
                        Assert.DoesNotContain("{", at.Fill(s.Text));
                        foreach (var o in at.Options()) Assert.DoesNotContain("{", o.Label + o.Note);
                    }
                    if (i > 0 || at.Year < 1887 || step++ % 11 != 0) return;
                    var back = Game.Load(at.Save());
                    Assert.NotNull(back);
                    Assert.Equal((at.S.Month, at.S.Phase, at.S.Cash, at.S.At, at.Scene?.Id, at.Letter?.Id), (back.S.Month, back.S.Phase, back.S.Cash, back.S.At, back.Scene?.Id, back.Letter?.Id));
                }, to: 1906);
                Assert.Equal(1906, g.Year);
                Assert.DoesNotContain("{", g.TheEnd().Head + g.TheEnd().Body + g.LastLine() + g.LabelText() + g.Exposed!.Opening + g.Exposed.Closing + string.Join("", g.Fates06().Concat(g.Fates87).Select(f => f.Body)) + string.Join("", g.Ledger.Select(l => l.Remark)));
                Assert.NotEqual("", g.TheEnd().Head);
                Assert.True(g.Fates06().Count() >= 6);
            }
    }

    [Fact]
    public void EveryLetterAndSceneCanBeReached()
    {
        var gate = new object();
        HashSet<string> seen = [], letters = [], ends = [];
        Parallel.For(0, 480, i =>
        {
            HashSet<string> mine = [];
            var g = Players.Play(i < 4 ? Players.Cold : i % 2 == 0 ? Players.Fickle : Everyone[i / 2 % Everyone.Length], $"all{i}", x => { if (x.Year > 1886 && x.Scene is { } s) mine.Add(s.Id); }, to: 1906);
            lock (gate) { seen.UnionWith(mine); letters.UnionWith(g.S.Mail.Keys); ends.Add(g.TheEnd().Head); }
        });
        Assert.Equal([], C.Scenes.Where(s => s.Year > 1886 && !seen.Contains(s.Id)).Select(s => s.Id));
        Assert.Equal([], C.Letters.Where(l => !letters.Contains(l.Id)).Select(l => l.Id));
        Assert.True(ends.Count >= 10, string.Join(" | ", ends));
    }

    [Fact]
    public void AStrongPowderKillsMoreThanACarefulOne()
    {
        int Far(string kind) => Enumerable.Range(0, 12).Sum(i => Players.Play(kind, $"far{i}", to: 1887).S.Far.Count);
        int hard = Far("ruthless"), mild = Far("mild"), kind = Far("kind");
        Assert.True(kind * 3 < mild * 2 && mild * 2 < hard, $"{kind} {mild} {hard}");
    }
}
