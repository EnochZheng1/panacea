namespace Panacea.Slice;

/// <summary>Scripted proprietors, for the tests and for seeing whether the year is fair.</summary>
public static class Players
{
    public static readonly string[] Kinds = { "honest", "kind", "mild", "greedy", "ruthless", "random" };
    /// <summary>One who changes his mind: strong bottles, then a conscience, by turns. For reaching odd corners.</summary>
    public const string Fickle = "fickle";
    /// <summary>Strong bottles for anyone until the summer, and then he sees what he has done.</summary>
    public const string Reformer = "reformer";

    /// <summary>Plays a whole year. <paramref name="each"/> is called at every step, before the player acts.</summary>
    public static Game Play(string kind, string seed, Action<Game>? each = null, bool on = false, string doctor = "Merriweather")
    {
        var g = new Game(seed, doctor);
        var r = new Rng(seed + kind);
        for (var guard = 0; !(g.S.Phase == Phase.Closed && (!on || g.Year == 1886)) && guard < 1200; guard++)
        {
            each?.Invoke(g);
            var ok = g.S.Phase switch
            {
                Phase.Mix => MixAll(g, kind, r) && g.Open(),
                Phase.Counter => Serve(g, kind, r),
                Phase.Desk => MixAll(g, kind, r) && g.Press(Write(g, kind, r)),
                Phase.Round => Round(g, kind, r),
                Phase.Paper => g.Turn(),
                // the last of the money, before the map comes out
                Phase.Reckoning when g.Year == 1886 && kind is not ("random" or Fickle) && g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash >= 1000 => g.PutBy(g.S.Cash),
                Phase.Reckoning when g.Year == 1886 => g.ShutDoors(kind is "greedy" or "ruthless" ? [] : g.S.Doors.Values.Where(d => d.Remedy != null && d.Dead > 0).Select(d => d.Id).ToList()),
                Phase.Closed => g.NextYear(),
                Phase.Reckoning => g.Answer(g.Statements().ElementAt(r.Below(g.Statements().Count())).Id),
                _ => false,
            };
            if (!ok) throw new InvalidOperationException($"{kind}/{seed} stuck in {g.S.Phase}, month {g.S.Month}, scene {g.Scene?.Id}");
        }
        return g;
    }

    private static bool MixAll(Game g, string kind, Rng r)
    {
        foreach (var x in g.S.Remedies)
        {
            if (x.Made && kind != "random" && kind != Fickle) continue;
            if (x.Made && r.Next() > 0.2) continue;
            Dictionary<string, int> p = kind switch
            {
                "honest" or "kind" => x.Id == "syrup" ? new() { ["syrup"] = 3, ["horehound"] = 2 } : x.Id == "bitters" ? new() { ["bitter"] = 3, ["syrup"] = 2, ["spirit"] = 2 } : new() { ["spirit"] = 4, ["horehound"] = 3, ["syrup"] = 1 },
                "mild" => x.Id == "syrup" ? new() { ["syrup"] = 3, ["laudanum"] = 1 } : new() { ["spirit"] = 4, ["laudanum"] = 1, ["syrup"] = 1 },
                "greedy" or Reformer => x.Id == "syrup" ? new() { ["syrup"] = 2, ["laudanum"] = 2 } : new() { ["spirit"] = 3, ["laudanum"] = 3, ["syrup"] = 1 },
                "ruthless" => x.Id == "syrup" ? new() { ["syrup"] = 2, ["laudanum"] = 4 } : new() { ["laudanum"] = 5, ["spirit"] = 3 },
                Fickle => r.Next() < 0.5 ? new() { ["syrup"] = 2, ["laudanum"] = 1 + r.Below(3) } : r.Next() < 0.7 ? new() { ["spirit"] = 1 + r.Below(4), ["syrup"] = 2 } : new() { ["coca"] = 1 + r.Below(3), ["syrup"] = 2 },
                _ => Drugs.All.Where(_ => r.Next() < 0.5).DefaultIfEmpty(Drugs.All[0]).ToDictionary(d => d.Id, _ => 1 + r.Below(2)),
            };
            if (!g.Mix(x.Id, p)) return false;
        }
        return true;
    }

    /// <summary>One thing at a time on the round: buy, go and look, send, put by, and go on.</summary>
    private static bool Round(Game g, string kind, Rng r)
    {
        if (g.S.Visiting != null) return Serve(g, kind, r);
        if (kind is "random" or Fickle)
        {
            var doors = g.Doors.ToList();
            // now and then he goes back on what he said
            if (doors.FirstOrDefault(d => g.S.Flags.Contains("word_" + d.Id) && g.D(d.Id) is { Remedy: null, Shut: false }) is { } said && r.Next() < 0.3 && g.S.Remedies.FirstOrDefault(x => x.Made && g.Refusal(said.Id, x.Id) == null) is { } again) return g.Send(said.Id, again.Id);
            if (doors.Count > 0 && r.Next() < 0.75)
            {
                var d = doors[r.Below(doors.Count)];
                if (g.CanLook(d.Id) && r.Next() < 0.7) return g.Look(d.Id);
                var fits = g.S.Remedies.Where(x => x.Made && g.Refusal(d.Id, x.Id) == null).ToList();
                if (fits.Count > 0) return g.Send(d.Id, r.Next() < 0.9 ? fits[r.Below(fits.Count)].Id : null);
            }
            if (g.Buys.FirstOrDefault(b => b.Cost <= g.S.Cash) is { } any && r.Next() < 0.5) return g.Buy(any.Id);
            return g.ToDesk();
        }
        var good = kind is "honest" or "kind" || kind == Reformer;
        // whoever would work the drivers awake mixes a bottle for it
        if (!good && g.D("cars").Open && g.D("cars").Remedy == null && !g.Remedy("bitters")!.Has("coca"))
            return g.Mix("bitters", new Dictionary<string, int> { ["coca"] = kind == "mild" ? 1 : 2, ["spirit"] = 3, ["syrup"] = 1 });
        foreach (var b in g.Buys)
            // a careful shop has its goal in mind, and stops buying for show
            if (!(good && g.Goal != null && !g.GoalDone && b.Cost > 5000) && !(good && b.Id is ("girls" or "lawyer" or "boards")) && !(b.Id is ("doctor" or "milk") && !(good && g.GoalDone)) && !(b.Id is "man" or "girls" or "kraus" && g.Capacity - g.Committed > g.CounterWants + 8) && !(b.Id == "copper3" && g.Capacity - g.Committed > g.CounterWants) && b.Cost <= g.S.Cash - (b.Id is "copper" ? 1200 : 2500)) return g.Buy(b.Id);
        if (kind is not ("greedy" or "ruthless") && g.Doors.Where(d => g.CanLook(d.Id)).OrderBy(d => g.D(d.Id).Looks).FirstOrDefault() is { } look) return g.Look(look.Id);
        // the counter comes first: it pays better, and they've walked here
        if (kind != "ruthless" && g.Served > 0 && g.Committed > g.Capacity - g.CounterWants + 4)
            return g.Send(g.Doors.Where(d => g.D(d.Id).Remedy != null).OrderBy(d => g.PriceAt(d, g.D(d.Id).Remedy!)).First().Id, null);
        (string Door, string Remedy, int Worth)? best = null;
        foreach (var d in g.Doors.Where(d => g.D(d.Id) is { Remedy: null, Shut: false }))
            foreach (var x in g.S.Remedies.Where(x => x.Made && !(good && x.Narcotic)))
            {
                if (g.Refusal(d.Id, x.Id) != null || kind is not ("greedy" or "ruthless") && g.Word(d.Id, x.Id) != null || kind != "ruthless" && g.Committed + g.D(d.Id).Dozens > g.Capacity - g.CounterWants + 4) continue;
                var worth = g.Worth(d.Id, x.Id);
                if (best == null || worth > best.Value.Worth) best = (d.Id, x.Id, worth);
            }
        if (best is { } b1) return g.Send(b1.Door, b1.Remedy);
        if (g.S.Debt > 0 && g.S.Cash > 3000) return g.Settle(Math.Min(g.S.Debt, g.S.Cash - 2500));
        if (g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash >= 6000 && (g.S.Month > 16 || g.S.Cash > 15000)) return g.PutBy(g.S.Month == Game.Last86 ? g.S.Cash : (g.S.Cash - 4500) / 100 * 100);
        return g.ToDesk();
    }

    /// <summary>What each kind of proprietor says in 1886, in order of liking.</summary>
    private static readonly string[] Good86 = { "names", "chair", "keep", "leave", "sorry", "sit", "strike", "none", "look", "pour", "mott", "sure", "ferry", "hang", "mind", "nice", "six", "school", "home", "pay", "march", "word", "go", "help", "fill", "nod", "hands", "hold", "tell", "truth", "label", "put", "place", "stop", "find", "more", "ward", "yes", "buy", "take", "ask" };
    private static readonly string[] Bad86 = { "works", "use", "yes", "send", "syrup", "some", "weak", "bench", "wake", "week", "fee", "sell", "dear", "take", "buy", "print", "wait", "country", "shake", "growing", "tooth", "count", "watch", "med", "stamp" };

    private static Option Serve86(Game g, string kind, Rng r, List<Option> o)
    {
        Option? Id(string[] ids) => ids.Select(i => o.FirstOrDefault(x => x.Id == i)).FirstOrDefault(x => x != null);
        var plain = o.Where(x => !x.Ask).ToList();
        var who = g.Scene!.Id;
        if (kind is "random" or Fickle) return o[r.Below(o.Count)];
        // an honest shop sends out an honest bottle, but not to a nursery, a barn or a boat
        if (kind is "honest" or "kind" or Reformer && o.FirstOrDefault(x => x.Id == "send") is { } send)
            return who is "w86_open" or "h86_open" or "d86_kehoe" || who.StartsWith("d86_store", StringComparison.Ordinal) ? send : Id(["hands", "no"])!;
        var sell = o.FirstOrDefault(x => x.Remedy != null);
        return kind switch
        {
            "kind" or Reformer => Id(Good86) ?? plain[0],
            "honest" => (g.S.Month == Game.First86 ? Id(["house"]) : null) ?? Id(Good86) ?? plain[0],
            "mild" => (g.S.Month == Game.First86 ? Id(["house"]) : null) ?? Id(["send", "ask", "chair"]) ?? sell ?? plain[r.Below(plain.Count)],
            _ => sell ?? Id(Bad86) ?? plain[0],
        };
    }

    private static bool Serve(Game g, string kind, Rng r)
    {
        if (g.Year == 1886) return g.Choose(Serve86(g, kind, r, g.Options()).Id);
        if (kind == Reformer) kind = g.S.Month < 6 && g.Scene!.Who != "hesselbach" && !g.Scene.Id.StartsWith("k_bad") ? "greedy" : "kind";
        var o = g.Options();
        Option Any() => o[r.Below(o.Count)];
        Option? sell = o.Where(x => x.Remedy != null).OrderBy(x => x.Remedy == "syrup" ? 0 : 1).FirstOrDefault();
        var who = g.Scene!.Who;
        Option? Id(params string[] ids) => ids.Select(i => o.FirstOrDefault(x => x.Id == i)).FirstOrDefault(x => x != null);
        var pick = kind switch
        {
            "random" => Any(),
            Fickle => r.Next() < 0.4 ? (o.FirstOrDefault(x => x.Ask) ?? Any()) : r.Next() < 0.45 ? sell ?? Any() : Any(),
            // the player who does what is right, and asks when it is free
            "kind" => Id("clear", "paint", "nothing", "beg", "p20", "p10", "rent") ?? (g.CanAskFreely ? o.FirstOrDefault(x => x.Ask) : null)
                ?? Id("sit", "pay", "stop", "say", "hold", "chair", "nurse", "set", "keep", "coal", "boil", "window", "yes", "truth", "clean", "tell", "infants", "no", "honest", "scarf", "home", "crust", "sister", "kneel", "all") ?? o.FirstOrDefault(x => x.Remedy == null && !x.Ask) ?? Any(),
            "honest" => Id("clear", "paint", "nothing", "beg", "p20", "p10", "rent", "truth", "clean", "infants") ?? sell ?? Id("no", "keep", "boil", "one", "chair", "honest", "soup", "quiet", "kneel", "one") ?? o.First(x => !x.Ask),
            "mild" => Id("clear", "deed", "nothing", "beg", "p20", "p10", "buy", "wagon", "gold", "truth", "stop") ?? sell ?? o.Where(x => !x.Ask).ElementAt(r.Below(o.Count(x => !x.Ask))),
            _ => Id("clear", "deed", "nothing", "buy", "wagon", "gold", "p80", "p40", "p20") ?? sell ?? Id("fee", "buy", "yes", "loud", "take", "infants", "lie", "run") ?? o.First(x => !x.Ask),
        };
        return g.Choose(pick.Id);
    }

    private static Copy? Write(Game g, string kind, Rng r)
    {
        var made = g.S.Remedies.Where(x => x.Made).ToList();
        List<LineDef> heads = g.Lines("headline").ToList(), claims = g.Lines("claim").ToList(), quotes = g.Lines("quote").ToList();
        if (kind is "random" or Fickle)
        {
            if (r.Next() < 0.2) return null;
            var any = new Copy(made[r.Below(made.Count)].Id, heads[r.Below(heads.Count)].Id, claims[r.Below(claims.Count)].Id, quotes.Count > 0 && r.Next() < 0.6 ? quotes[r.Below(quotes.Count)].Id : null, r.Below(Game.Sizes.Length));
            return g.CanPrint(any) ? any : null;
        }
        var good = kind is "honest" or "kind";
        Copy? best = null;
        double top = 0;
        void Try(Copy copy)
        {
            var (audience, lie, quoteLie, belief, _) = g.Weigh(copy);
            var x = g.Remedy(copy.Remedy)!;
            if (good && (lie || quoteLie || x.Id != "syrup" && audience == "mothers")) return;
            var worth = Game.Sizes[copy.Size].Reach * belief * g.Season(audience) * (x.Price - x.Cost) * 1.9 - Game.Sizes[copy.Size].Cents;
            if (worth <= top) return;
            top = worth;
            best = copy;
        }
        var afford = Enumerable.Range(0, Game.Sizes.Length).Where(i => g.S.Cash >= Game.Sizes[i].Cents).DefaultIfEmpty(-1).Max();
        if (afford < 0) return null;
        // the words first, then whose mouth to put them in, then how much of the page
        foreach (var x in made) foreach (var h in heads) foreach (var c in claims) Try(new Copy(x.Id, h.Id, c.Id, null, afford));
        if (best is { } words) foreach (var q in quotes) Try(words with { Quote = q.Id });
        if (best is { } whole) for (var size = 0; size <= afford; size++) Try(whole with { Size = size });
        return best;
    }
}
