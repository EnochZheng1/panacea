namespace Panacea.Slice;

/// <summary>
/// Two who play 1885 as well as a person would who reads what's on the cards: they weigh the tickets against each other,
/// try every line in the case, look for the bottle that people come back for, and spend their evenings. One of them is
/// kind, and the other puts a little opium in it. After 1885 they do as "kind" and "mild" do.
/// </summary>
public static partial class Players
{
    public const string Clever = "clever", Sly = "sly";

    /// <summary>What a bottle's worth to somebody who's thinking of the next month as well: what it clears, over all the times that it'll be sold.</summary>
    private static double Pays(Game g, Remedy r)
    {
        var b = g.BenchFor(r.Id, r.Pours);
        var again = b.Again / 100.0;
        return b.Clears * (1 + again / Math.Max(0.12, 1 - again - 0.12));
    }

    /// <summary>The recipe that does best, of those that a careful person would try: it has to be the right one for somebody.</summary>
    private static Dictionary<string, int> Recipe(Game g, string id, bool sly)
    {
        Dictionary<string, int>? best = null;
        double top = -1;
        var remedy = g.Remedy(id)!;
        int[] few = [0, 2, 3, 4], none = [0];
        foreach (var spirit in id == "syrup" ? none : new[] { 0, 2, 3, 4, 5, 6 })
            foreach (var hore in new[] { 0, 2, 3 })
                foreach (var bitter in id == "syrup" ? none : few)
                    foreach (var syrup in id == "syrup" ? [3, 4] : none)
                        foreach (var laudanum in sly && id != "syrup" ? new[] { 0, 1 } : none)
                        {
                            var p = new Dictionary<string, int> { ["spirit"] = spirit, ["horehound"] = hore, ["bitter"] = bitter, ["syrup"] = syrup, ["laudanum"] = laudanum }.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);
                            if (p.Count == 0) continue;
                            var r = new Remedy { Id = id, Name = remedy.Name, Price = remedy.Price, Pours = new(p, StringComparer.Ordinal) };
                            var good = g.BenchFor(id, p).Good.Count(x => x.Right);
                            if (!sly && good == 0) continue;
                            var pays = Pays(g, r) * (1 + 0.04 * good);
                            if (pays > top + 1e-9) (top, best) = (pays, p);
                        }
        return best ?? new() { ["horehound"] = 2, ["spirit"] = 3 };
    }

    private static bool MixWell(Game g, bool sly)
    {
        foreach (var r in g.S.Remedies.Where(r => !r.Made && !r.Powder)) if (!g.Mix(r.Id, Recipe(g, r.Id, sly))) return false;
        return true;
    }

    /// <summary>What a card's worth, in dollars, going by its tickets.</summary>
    private static double Worth(Game g, Option o, bool sly)
    {
        double sum = 0;
        var months = 12 - g.S.Month;
        var p = g.Foresee(o.Id);
        foreach (var e in p.Does.Except(p.Enters))
            sum += e.Kind switch
            {
                Stat.Till => e.Amount / 100 * (sly ? 1 : 0.4),
                // what's written off the note is as good as money, on the day
                Stat.Debt => e.Why == "free" ? 0 : -e.Amount / 100 * (sly ? 1 : 0.4),
                Stat.Costs => e.Why is "rent" ? -1 : e.Why is "lost" ? -100 : e.Why is "owns" ? 50 : -e.Amount / 100 * months * (sly ? 1 : 0.4),
                Stat.Ward => 200,
                Stat.Name => e.Amount * (sly ? 0.18 : 1),
                Stat.Talk => -e.Amount * (sly ? 0.3 : 0.8),
                Stat.Trust => e.Amount * (sly ? 0.1 : 1),
                Stat.Body => -e.Amount * (sly ? 1.5 : 10) - (e.Why is "may" ? 12 : e.Why is "will" ? 40 : 0),
                Stat.Habit => e.Amount * (sly ? 0.05 : -0.5),
                Stat.Walkins => e.Amount * 0.4 * months,
                Stat.Feeneys => sly ? -0.3 : -4,
                Stat.Leaves => -1.5,
                Stat.Away => sly ? -1 : 0,
                Stat.Line => 1,
                Stat.Later => 0.3,
                Stat.Risk => 1,
                Stat.Asks => e.Certain == Sure.Unknown ? 1.6 : 0.2,
                Stat.Shuts => -1.4 * e.Amount,
                _ => 0,
            };
        return sum;
    }

    private static bool ServeWell(Game g, bool sly)
    {
        // an order's an evening's work, and it's money
        if (g.CanTake) return g.TakeOrder(g.OnTheSpike!.Suits);
        var may = May(g);
        var s = g.Scene!;
        if (s.Who == "tuttle" && g.S.Month < 12)
        {
            if (may.FirstOrDefault(o => o.Id == "buy") is { } buy) return g.Choose(g.S.Cash + g.MonthsLeft * g.Earns >= Game.HousePrice * 1.1 ? buy.Id : "rent");
            // as much as leaves enough to print with, if there's something to be had for it
            var pays = may.Where(o => g.Forecast(o.Id) is var f && f.Any(e => e.Kind == Stat.Debt && e.Amount < 0) && g.S.Cash + f.Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) >= 1500
                && -f.Where(e => e.Kind == Stat.Debt).Sum(e => e.Amount) > -f.Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) + 1).OrderBy(o => g.Forecast(o.Id).First(e => e.Kind == Stat.Debt).Amount).FirstOrDefault();
            return g.Choose((pays ?? may.OrderByDescending(o => g.Forecast(o.Id).Any(e => e.Kind == Stat.Debt) ? -99 : Worth(g, o, sly)).First()).Id);
        }
        // nobody gives away what he'll want for the page
        var spend = may.Where(o => g.Forecast(o.Id).Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) is var c && (c >= 0 || g.S.Cash + c >= 600 || g.S.Month == 12)).DefaultIfEmpty(may[0]);
        return g.Choose(spend.MaxBy(o => Worth(g, o, sly))!.Id);
    }

    private static Copy? WriteWell(Game g, bool sly)
    {
        Copy? best = null;
        double top = 0;
        var size = Enumerable.Range(0, Game.Sizes.Length).Last(g.CanAfford);
        if (g.S.Cash < Game.Sizes[0].Cents) return null;
        List<LineDef> heads = g.Lines("headline").ToList(), claims = g.Lines("claim").ToList(), quotes = g.Lines("quote").ToList();
        double Value(Copy c)
        {
            var (audience, lie, quoteLie, _, _) = g.Weigh(c);
            if (!sly && (lie || quoteLie)) return -1;
            Game.Outlook with = g.Foretell(c), without = g.Foretell(null);
            var clears = with.Bottles > 0 ? (with.Takes - with.Fills) / with.Bottles : 0;
            // what it brings in now, and those who come again; less what's said of it, and whoever dies
            return with.Takes - with.Fills - without.Takes + without.Fills + (with.Regulars - without.Regulars) * clears * 1.1 - Game.Sizes[c.Size].Cents - g.C.LineBy[c.Claim].Bold * (sly ? 15 : 40) - (with.Deaths - without.Deaths) * 300;
        }
        void Try(Copy c) { if (g.CanPrint(c) && Value(c) is var v && v > top) (top, best) = (v, c); }
        foreach (var r in g.S.Remedies.Where(r => r.Made && !r.Powder)) foreach (var h in heads) foreach (var k in claims) Try(new(r.Id, h.Id, k.Id, null, size));
        if (best is { } words) foreach (var q in quotes) Try(words with { Quote = q.Id });
        if (best is { } whole) for (var z = 0; z < size; z++) Try(whole with { Size = z });
        return best;
    }

    private static bool NightWell(Game g, bool sly)
    {
        double Value(EveningCard c) => c.Does.Sum(e => e.Kind switch
        {
            Stat.Till => e.Certain == Sure.Certain ? e.Amount / 100 : 0,
            Stat.BottleCost => -e.Amount * (g.S.Books[^1].Bottles) / 100.0,
            Stat.Walkins => e.Amount * 0.55,
            Stat.Trust => e.Amount * (sly ? 0.1 : 0.7),
            Stat.Body => -e.Amount * (sly ? 1.2 : 4),
            Stat.Asks => 0.7 * e.Amount,
            Stat.Name => e.Amount * (sly ? 0.18 : 0.6),
            _ => 0,
        });
        var pick = g.Evenings().MaxBy(Value)!;
        return g.Evening(pick.Id, pick.Who);
    }
}
