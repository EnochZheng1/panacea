using Panacea.Slice;

/// <summary>1887, and the years to 1906, as the scripted players find them.</summary>
static class YearThree
{
    public static void Report(int runs)
    {
        Console.WriteLine($"{"",-9} {"cash27",7} {"cash36",7} {"put by",7} {"goal",5} {"names",6} {"far",5} {"eased",6} {"open",5} {"hand",5} {"counter+doors dead 87",10}   quarters: letters/net/returned");
        foreach (var kind in Players.Kinds.Append(Players.Fickle).Append(Players.Reformer))
        {
            var games = new Game[runs];
            var at27 = new int[runs];
            Parallel.For(0, runs, i => { var j = i; games[i] = Players.Play(kind, $"{kind}{i}", g => { if (g.S.Month == Game.First87 && at27[j] == 0) at27[j] = g.S.Cash + 1; }, to: 1887); });
            double Avg(Func<Game, double> f) => games.Average(f);
            var q = string.Join("  ", Enumerable.Range(0, 4).Select(m => $"{Avg(g => g.S.Sorts[m].Holes.Sum(h => h.Count)):0}/{Avg(g => Book(g, m).Post / 100.0 - Book(g, m).Space / 100.0 - Book(g, m).Stamps / 100.0):0}/{Avg(g => g.S.Sorts[m].Holes.Sum(h => h.Dead)):0.0}"));
            Console.WriteLine($"{kind,-9} {at27.Average() / 100,7:0} {Avg(g => g.S.Cash / 100.0),7:0} {Avg(g => g.S.PutBy / 100.0),7:0} {Avg(g => g.GoalDone ? 100 : 0),4:0}% {Avg(g => g.S.Names),6:0} {Avg(g => g.S.Far.Count),5:0.0} {Avg(g => g.S.Eased),6:0} {Avg(g => g.S.Opened.Count),5:0} {Avg(g => g.S.Mail.Values.Count(m => m.How.StartsWith("hand"))),5:0} {Avg(g => g.S.Deaths.Count(d => d.Month > 24 && d.Of == "bottle")),5:0.0}   {q}");
        }
        static MonthBook Book(Game g, int m) => g.S.Books.First(b => b.Month == Game.First87 + 3 * m);
        // to the end
        var ends = new Dictionary<string, int>();
        var seen = new HashSet<string>();
        var letters = new HashSet<string>();
        var gate = new object();
        foreach (var kind in Players.Kinds.Append(Players.Fickle).Append(Players.Reformer))
            Parallel.For(0, runs * 2, i =>
            {
                var mine = new HashSet<string>();
                var g = Players.Play(kind, $"end{kind}{i}", x => { if (x.Scene is { } s) mine.Add(s.Id); }, to: 1906);
                lock (gate) { var e = $"{g.TheEnd().Head}"; ends[e] = ends.GetValueOrDefault(e) + 1; seen.UnionWith(mine); letters.UnionWith(g.S.Mail.Keys); }
            });
        foreach (var (k, v) in ends.OrderByDescending(e => e.Value)) Console.WriteLine($"  {v,4}  {k}");
        var c = Content.Load();
        Console.WriteLine("scenes never seen: " + string.Join(", ", c.Scenes.Where(s => s.Year > 1886 && !seen.Contains(s.Id)).Select(s => s.Id)));
        Console.WriteLine("letters never seen: " + string.Join(", ", c.Letters.Where(l => !letters.Contains(l.Id)).Select(l => l.Id)));
    }

    /// <summary>One game's 1887 and after, told in full.</summary>
    public static void Tell(string kind, string seed)
    {
        var last = 0;
        var g = Players.Play(kind, seed, x =>
        {
            if (x.Year == 1887 && x.S.Phase == Phase.Paper && x.S.Month != last)
            {
                last = x.S.Month;
                Console.WriteLine($"== {x.When}  cash {Game.Money(x.S.Cash)}  put by {Game.Money(x.S.PutBy)}");
                foreach (var h in x.LastSort!.Holes) Console.WriteLine($"   {(h.Word == "" ? "THE REST" : h.Word),-9} {h.Answer,-9} {h.Count,5}  dead {h.Dead}  {string.Join(" ", h.Kinds.Select(k => $"{k.Key}:{k.Value}"))}  {x.Returned(x.LastSort!, h)}");
                foreach (var t in x.Paper!.Till) Console.WriteLine("   | " + t);
            }
        }, to: 1906);
        foreach (var p in g.Pairs) Console.WriteLine($"  PAIR {p.Letter.Id} <- {p.Answer.Id} ({p.Word})");
        foreach (var b in g.S.Bundles) Console.WriteLine("  BUNDLE " + b);
        Console.WriteLine("  " + g.GoalText87 + "\n  " + g.Ending87);
        foreach (var f in g.Fates87) Console.WriteLine($"  {f.Head}: {f.Body}");
        foreach (var l in g.Ledger) Console.WriteLine($"  {l.Year}  {l.Boxes,9:#,0}  ${l.Dollars,9:#,0}  {l.Papers,5}  {l.Remark}");
        var e = g.Exposed!;
        Console.WriteLine($"  {e.Head} / {e.Deck}\n  {e.Opening}");
        foreach (var n in e.Notices) Console.WriteLine($"   [{n.Year}] {n.Head} / {n.Claim} / {n.Signed} => {n.Became}");
        Console.WriteLine($"   names {e.Named.Count}: {string.Join("; ", e.Named.Take(6))}\n   streets: {string.Join("; ", e.Streets)}\n   towns: {string.Join("; ", e.Postmarks.Take(12))}\n   rest {e.Rest}\n  {e.Closing}");
        Console.WriteLine($"  LABEL {g.Last}: {g.LabelText()}");
        foreach (var f in g.Fates06()) Console.WriteLine($"  {f.Head}: {f.Body}");
        Console.WriteLine($"  == {g.TheEnd().Head}\n  {g.TheEnd().Body}\n  {g.LastLine()}");
    }
}
