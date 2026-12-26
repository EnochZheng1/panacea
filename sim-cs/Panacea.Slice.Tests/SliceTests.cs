using Panacea.Slice;
using Xunit;

public class SliceTests
{
    private static readonly Content C = Content.Load();
    private static Game Begin(string seed = "t") => new(seed, "Merriweather");
    private static Dictionary<string, int> Mix(params (string, int)[] p) => p.ToDictionary(x => x.Item1, x => x.Item2);

    [Fact]
    public void EveryLineTheContentNamesExists()
    {
        foreach (var s in C.Scenes)
        {
            Assert.Contains(C.Cast, c => c.Id == s.Who);
            Assert.True(s.Sell || s.Choices.Any(c => c.When == null) || s.Choices.Count > 1, s.Id);
            foreach (var e in s.Do.Concat(s.SellDo).Concat(s.Choices.SelectMany(c => c.Do)))
            {
                var w = e.Split(' ');
                if (w[0] == "line") Assert.True(C.LineBy.ContainsKey(w[1]), e);
                if (w[0] == "news") Assert.True(C.NewsBy.ContainsKey(w[1]), e);
                if (w[0] is "trust" or "habit" or "harm" or "gone") Assert.True(C.CastBy.ContainsKey(w[1]), e);
            }
            foreach (var c in s.Choices.Where(c => c.Then != null)) Assert.True(C.SceneBy[c.Then!].Follow, s.Id);
            // an ask leads somewhere, and only an ask does
            foreach (var c in s.Choices) Assert.Equal(c.Ask, c.Then != null);
        }
        // every flag a condition waits for is set somewhere
        var set = C.Scenes.SelectMany(s => s.Do.Concat(s.SellDo).Concat(s.Choices.SelectMany(c => c.Do))).Where(e => e.StartsWith("flag ")).Select(e => e[5..]).ToHashSet();
        set.UnionWith(["inquest", "named", "cleared", "paid_coroner", "canpay", "labelled", "short", "sold_opium", "art_ruin", "art_dead", "art_liar", "art_plain", "art_silent", "goal_done"]);
        set.UnionWith(C.Buys.SelectMany(b => b.Do).Where(e => e.StartsWith("flag ")).Select(e => e[5..]));
        // what the post, the years and the label leave behind them
        set.UnionWith(Game.LaterFlags(C));
        // a word given at a door, and gone back on
        set.UnionWith(C.Doors.SelectMany(d => new[] { "word_" + d.Id, "broke_" + d.Id }));
        var g = Begin();
        foreach (var when in C.Scenes.Select(s => s.When).Concat(C.Scenes.SelectMany(s => s.Choices).Select(c => c.When)).Concat(C.Lines.Select(l => l.When)).Concat(C.Lines.Select(l => l.While)))
            foreach (var n in Conditions.Names(when))
            {
                g.Value(n);
                if (n.StartsWith("f.")) Assert.True(set.Contains(n[2..]), n);
                if (n.StartsWith("printed.")) Assert.True(C.LineBy.ContainsKey(n[8..]), n);
            }
        foreach (var (k, v) in C.Copy.Where(x => x.Key.StartsWith("fate:") || x.Key.StartsWith("became:q_")))
        {
            foreach (var f in v)
                foreach (var n in Conditions.Names(f[..f.IndexOf("::", StringComparison.Ordinal)])) { g.Value(n); if (n.StartsWith("f.")) Assert.True(set.Contains(n[2..]), $"{k}: {n}"); }
            if (k.StartsWith("fate:")) Assert.StartsWith("month>=1", v[^1]);
        }
        foreach (var n in C.News.Where(n => n.Weight >= 48)) Assert.False(n.Deck == "" || n.Cut == null, n.Id);
    }

    [Theory]
    [InlineData("honest")]
    [InlineData("kind")]
    [InlineData("mild")]
    [InlineData("greedy")]
    [InlineData("ruthless")]
    [InlineData("random")]
    [InlineData("fickle")]
    [InlineData("reformer")]
    public void AnyoneCanFinishTheYearAndComeBackToIt(string kind)
    {
        for (var i = 0; i < 12; i++)
        {
            var step = 0;
            var g = Players.Play(kind, $"y{i}", at =>
            {
                Assert.InRange(at.S.Queue.Count, 0, 8);
                if (at.S.Phase == Phase.Counter) Assert.True(at.Options().Count > 0, at.Scene?.Id);
                Assert.True(at.S.Cash >= -1000);
                // a game put down at any point is the same game when it's taken up
                if (i < 3 && step++ % 9 == 0)
                {
                    var back = Game.Load(at.Save());
                    Assert.NotNull(back);
                    Assert.Equal((at.S.Month, at.S.Phase, at.S.Cash, at.S.At, at.Scene?.Id, at.Paper?.Head), (back.S.Month, back.S.Phase, back.S.Cash, back.S.At, back.Scene?.Id, back.Paper?.Head));
                }
            });
            Assert.Equal(12, g.S.Books.Count);
            Assert.NotNull(g.Article);
            Assert.NotNull(g.Statement);
            Assert.True(g.Article!.Fates.Count >= 6);
            Assert.DoesNotContain("{", g.Article.Opening + g.Article.Head + string.Join("", g.Article.Exhibits.Select(e => e.Became)) + string.Join("", g.Article.Fates.Select(f => f.Body)));
        }
    }

    [Fact]
    public void ThePageIsShortAndFilledIn()
    {
        foreach (var kind in Players.Kinds)
            Players.Play(kind, "page", g =>
            {
                if (g.S.Phase != Phase.Paper) return;
                var p = g.Paper!;
                var all = string.Join(" ", new[] { p.Head, p.Deck, p.Body, p.Feeney, p.City }.Concat(p.Items.Select(i => i.Head + " " + i.Body)).Concat(p.Dead).Concat(p.Till));
                Assert.DoesNotContain("{", all);
                Assert.NotEqual("", p.Head);
                Assert.NotNull(p.Cut);
                Assert.InRange(all.Split(' ').Length, 45, 330);
            });
    }

    [Fact]
    public void EverySceneCanBeReached()
    {
        var seen = new HashSet<string>();
        for (var i = 0; i < 180; i++)
            foreach (var kind in new[] { Players.Fickle, Players.Reformer, "kind", "greedy", "ruthless", "honest", "mild", Players.Turncoat, Players.Dull })
                if (kind is Players.Fickle or "greedy" || i < 12 || kind is Players.Reformer or Players.Turncoat && i < 60 || kind is Players.Dull or "ruthless" && i < 120) Players.Play(kind, $"r{i}", g => { if (g.Scene is { } s) seen.Add(s.Id); });
        Assert.Equal([], C.Scenes.Where(s => s.Year == 1885).Select(s => s.Id).Where(id => id != "statement" && !seen.Contains(id)));
    }

    [Fact]
    public void AStrongSyrupTakesTheChildOnlyAfterItHasBeenSeenToHurtHim()
    {
        var g = Begin();
        Assert.True(g.Mix("panacea", Mix(("laudanum", 2), ("syrup", 2))));
        g.Open();
        var warned = false;
        for (var guard = 0; guard < 400 && g.P("thomas").Alive && g.S.Month < 8; guard++)
        {
            if (g.S.Phase == Phase.Counter)
            {
                if (g.Scene!.Id == "e_warn") warned = true;
                var o = g.Options().Where(x => x.Shut == null).ToList();
                g.Choose(g.Scene.Who == "ellsworth" ? (o.FirstOrDefault(x => x.Remedy != null) ?? o.First(x => !x.Ask)).Id : o.First(x => !x.Ask && x.Remedy == null || g.Scene.Choices.Count == 0).Id);
            }
            else if (g.S.Phase == Phase.Desk) g.Press(null);
            else g.Turn();
        }
        Assert.False(g.P("thomas").Alive);
        Assert.Equal("bottle", g.P("thomas").DiedOf);
        Assert.True(warned);
        Assert.Contains(g.S.Deaths, d => d.Person == "thomas");
    }

    [Fact]
    public void AnHonestBottleKillsNobody()
    {
        for (var i = 0; i < 10; i++) Assert.DoesNotContain(Players.Play("kind", $"h{i}").S.Deaths, d => d.Of == "bottle");
    }

    [Fact]
    public void AskingTwiceLosesTheLastInTheQueue()
    {
        for (var i = 0; i < 40; i++)
        {
            var hit = false;
            Players.Play(Players.Fickle, $"q{i}", g =>
            {
                if (hit || g.S.Phase != Phase.Counter || g.CanAskFreely || !g.Waiting.Any()) return;
                var ask = g.Options().FirstOrDefault(o => o.Ask && o.Warning.EndsWith("will not wait."));
                if (ask == null) return;
                var copy = Game.Load(g.Save())!;
                var before = copy.Waiting.Count();
                Assert.True(copy.Choose(ask.Id));
                Assert.NotNull(copy.LeftQueue);
                Assert.Equal(before - 1, copy.Waiting.Count());
                hit = true;
            });
            if (hit) return;
        }
        Assert.Fail("nobody was ever lost from the queue");
    }

    [Fact]
    public void ALineIsALieOnlyIfTheBottleMakesItOne()
    {
        var r = new Remedy { Id = "x", Name = "x", Price = 50, Pours = new(Mix(("syrup", 2), ("horehound", 2)), StringComparer.Ordinal) };
        Assert.False(Game.LieOf(C.LineBy["noopiate"], r));
        Assert.False(Game.LieOf(C.LineBy["safe_infant"], r));
        Assert.True(Game.LieOf(C.LineBy["cures"], r));
        r.Pours["laudanum"] = 1;
        Assert.True(Game.LieOf(C.LineBy["noopiate"], r));
        Assert.True(Game.LieOf(C.LineBy["safe_infant"], r));
        Assert.False(Game.LieOf(C.LineBy["honest_label"], r));
    }

    [Fact]
    public void TheYearTemptsButDoesNotForce()
    {
        double Free(string kind) => Enumerable.Range(0, 24).Average(i => Players.Play(kind, $"m{i}").S.Flags.Contains("free") ? 1.0 : 0);
        // the till, and the house if it was bought
        double Cash(string kind) => Enumerable.Range(0, 24).Average(i => { var g = Players.Play(kind, $"m{i}"); return g.S.Cash / 100.0 + (g.S.Flags.Contains("owns") ? 240 : 0); });
        Assert.True(Free("kind") > 0.9);
        Assert.True(Free("honest") > 0.7);
        Assert.InRange(Free("ruthless"), 0, 0.3);
        // a little opium pays a good deal better than none: that is the temptation
        Assert.True(Cash("mild") > Cash("honest") + 100);
    }

    [Fact]
    public void NobodySaysTheSameThingTwice()
    {
        foreach (var kind in new[] { "mild", "greedy", "ruthless", "kind", Players.Fickle })
            for (var i = 0; i < 20; i++)
            {
                var said = new HashSet<string>();
                var heads = new HashSet<string>();
                string? at = null;
                var month = 0;
                Players.Play(kind, $"t{i}", g =>
                {
                    if (g.S.Phase == Phase.Counter && g.Scene is { } s && at != $"{g.S.Month}{s.Id}") { at = $"{g.S.Month}{s.Id}"; Assert.True(said.Add(s.Id), s.Id); }
                    if (g.S.Phase == Phase.Paper && g.S.Month != month) { month = g.S.Month; Assert.True(heads.Add(g.Paper!.Head), $"{kind} {i} {month} {g.Paper.Head}"); }
                });
            }
    }
}
