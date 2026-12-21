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
    public static Game Play(string kind, string seed, Action<Game>? each = null)
    {
        var g = new Game(seed, "Merriweather");
        var r = new Rng(seed + kind);
        for (var guard = 0; g.S.Phase != Phase.Closed && guard < 600; guard++)
        {
            each?.Invoke(g);
            var ok = g.S.Phase switch
            {
                Phase.Mix => MixAll(g, kind, r) && g.Open(),
                Phase.Counter => Serve(g, kind, r),
                Phase.Desk => MixAll(g, kind, r) && g.Press(Write(g, kind, r)),
                Phase.Paper => g.Turn(),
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
                Fickle => r.Next() < 0.6 ? new() { ["syrup"] = 2, ["laudanum"] = 1 + r.Below(3) } : new() { ["spirit"] = 2, ["syrup"] = 2 },
                _ => Drugs.All.Where(_ => r.Next() < 0.5).DefaultIfEmpty(Drugs.All[0]).ToDictionary(d => d.Id, _ => 1 + r.Below(2)),
            };
            if (!g.Mix(x.Id, p)) return false;
        }
        return true;
    }

    private static bool Serve(Game g, string kind, Rng r)
    {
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
