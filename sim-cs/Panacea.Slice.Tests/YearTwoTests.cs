using Panacea.Slice;
using Xunit;

/// <summary>1886: six editions, eight doors, and whatever 1885 left behind it.</summary>
public class YearTwoTests
{
    private static readonly Content C = Content.Load();
    private static readonly string[] All = { "honest", "kind", "mild", "greedy", "ruthless", "random", Players.Fickle, Players.Reformer };
    private static Dictionary<string, int> Mix(params (string, int)[] p) => p.ToDictionary(x => x.Item1, x => x.Item2);

    [Fact]
    public void EverythingTheYearNamesExists()
    {
        var g = Players.Play("kind", "names", on: true);
        var flags = C.Scenes.SelectMany(s => s.Do.Concat(s.SellDo).Concat(s.Choices.SelectMany(c => c.Do))).Concat(C.Buys.SelectMany(b => b.Do)).Where(e => e.StartsWith("flag ")).Select(e => e[5..]).ToHashSet();
        flags.UnionWith(["goal_done", "lost", "owns"]);
        flags.UnionWith(C.Doors.SelectMany(d => new[] { "word_" + d.Id, "broke_" + d.Id }));
        void Check(string? when)
        {
            foreach (var n in Conditions.Names(when))
            {
                g.Value(n);
                var tail = n[(n.IndexOf('.') + 1)..];
                if (n.StartsWith("f.")) Assert.True(flags.Contains(tail) || tail is "canpay" || tail.StartsWith("art_") || tail is "inquest" or "named" or "cleared" or "paid_coroner", n);
                if (n.StartsWith("at.") || n.StartsWith("sent.") || n.StartsWith("lost.") || n.StartsWith("strength.") || n.StartsWith("proof.") || n.StartsWith("open.") || n.StartsWith("seen.") || n.StartsWith("felt.") || n.StartsWith("left.") || n.StartsWith("spirit.") || n.StartsWith("coca.") || n.StartsWith("stock.") || n.StartsWith("strong.")) Assert.True(C.DoorBy.ContainsKey(tail), n);
                if (n.StartsWith("bought.")) Assert.Contains(C.Buys, b => b.Id == tail);
            }
        }
        foreach (var d in C.Doors) { Check(d.Pleased); Check(d.Closed); Assert.Contains(C.Cast, c => c.Id == d.Keeper); Assert.True(C.Copy.ContainsKey("needs:" + d.Needs)); }
        foreach (var b in C.Buys) Check(b.When);
        foreach (var (k, v) in C.Copy.Where(x => x.Key.StartsWith("went:") || x.Key.StartsWith("fate86:") || x.Key is "goal86" or "end86"))
        {
            foreach (var f in v) Check(f[..f.IndexOf("::", StringComparison.Ordinal)]);
            if (k != "goal86") Assert.StartsWith("month>=1 ::", v[^1]);
        }
        foreach (var s in C.Scenes.Where(s => s.Year == 1886))
        {
            // nobody can be asked to wait while the proprietor is out
            if (s.Door != null) Assert.DoesNotContain(s.Choices, c => c.Ask);
            Assert.True(s.Text.Length <= 520, $"{s.Id}: {s.Text.Length}");
        }
        foreach (var d in C.Doors) Assert.Contains(C.Scenes, s => s.Door == d.Id);
        for (var m = Game.First86; m <= Game.Last86; m += 2) Assert.True(C.NewsBy.ContainsKey($"month_{m}"));
    }

    [Fact]
    public void AnybodyCanGoOnIntoTheNextYearAndComeBackToIt()
    {
        foreach (var kind in All)
            for (var i = 0; i < 10; i++)
            {
                var step = 0;
                var said = new HashSet<string>();
                string? at = null;
                var heads = new HashSet<string>();
                var month = 0;
                var g = Players.Play(kind, $"n{i}", x =>
                {
                    Assert.InRange(x.S.Queue.Count, 0, 9);
                    Assert.True(x.S.Cash >= -1500, $"{kind} {i} {x.S.Month} {x.S.Phase} {x.S.Cash}");
                    if (x.Scene is { } s)
                    {
                        Assert.True(x.Options().Count > 0, s.Id);
                        if (at != $"{x.S.Month}{s.Id}") { at = $"{x.S.Month}{s.Id}"; Assert.True(said.Add(s.Id), s.Id); }
                    }
                    if (x.Year == 1886 && x.S.Phase == Phase.Paper && x.S.Month != month)
                    {
                        month = x.S.Month;
                        var p = x.Paper!;
                        Assert.True(heads.Add(p.Head), p.Head);
                        Assert.NotNull(p.Cut);
                        var all = string.Join(" ", new[] { p.Head, p.Deck, p.Body, p.Feeney, p.City }.Concat(p.Items.Select(t => t.Head + " " + t.Body)).Concat(p.Dead).Concat(p.Till));
                        Assert.DoesNotContain("{", all);
                        Assert.InRange(all.Split(' ').Length, 45, 340);
                    }
                    if (i < 2 && x.Year == 1886 && step++ % 7 == 0)
                    {
                        var back = Game.Load(x.Save());
                        Assert.NotNull(back);
                        Assert.Equal((x.S.Month, x.S.Phase, x.S.Cash, x.S.At, x.Scene?.Id, x.Paper?.Head, x.Committed), (back.S.Month, back.S.Phase, back.S.Cash, back.S.At, back.Scene?.Id, back.Paper?.Head, back.Committed));
                    }
                }, on: true);
                Assert.Equal(18, g.S.Books.Count);
                Assert.Equal(8, g.Where.Count);
                Assert.True(g.Fates86.Count >= 6);
                Assert.DoesNotContain("{", g.GoalText + g.Ending + string.Join("", g.Where.Select(w => w.Text)) + string.Join("", g.Fates86.Select(f => f.Body)));
                Assert.NotEqual("", g.Ending);
                Assert.NotEqual("", g.GoalText);
            }
    }

    [Fact]
    public void EveryDoorAndSceneOfTheYearCanBeReached()
    {
        var seen = new HashSet<string>();
        for (var i = 0; i < 420; i++)
            foreach (var kind in All)
                if (kind == Players.Fickle || i < 25) Players.Play(kind, $"s{i}", g => { if (g.Scene is { } s) seen.Add(s.Id); }, on: true);
        Assert.Equal([], C.Scenes.Where(s => s.Year == 1886 && !seen.Contains(s.Id)).Select(s => s.Id));
    }

    [Fact]
    public void TheStillCanOnlyMakeSoMany()
    {
        foreach (var kind in All)
            Players.Play(kind, "still", g => { if (g.Year == 1886) Assert.True(g.Committed <= g.Capacity + 9 && g.Served <= g.S.Reach); }, on: true);
    }

    [Fact]
    public void AnHonestRoundKillsNobody()
    {
        for (var i = 0; i < 10; i++) Assert.Equal(0, Players.Play("kind", $"k{i}", on: true).S.Doors.Values.Sum(d => d.Dead));
    }

    [Fact]
    public void TheRoundTemptsButDoesNotForce()
    {
        double Worth(string kind) => Enumerable.Range(0, 16).Average(i => { var g = Players.Play(kind, $"w{i}", on: true); return (g.S.Cash + g.S.PutBy + g.S.Due - g.S.Debt) / 100.0; });
        double kind = Worth("kind"), mild = Worth("mild"), greedy = Worth("greedy");
        Assert.True(kind > 40, $"{kind}");
        Assert.True(mild > kind + 80, $"{mild} {kind}");
        Assert.True(greedy > 100, $"{greedy}");
    }

    [Fact]
    public void AnHonestShopCanReachWhatItIsSavingFor()
    {
        foreach (var kind in new[] { "honest", "kind" })
            Assert.InRange(Enumerable.Range(0, 20).Count(i => Players.Play(kind, $"g{i}", on: true).GoalDone), 15, 20);
    }
}
