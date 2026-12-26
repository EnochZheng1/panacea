namespace Panacea.Slice;

/// <summary>
/// Two who play 1885 as well as a person would who reads what's on the cards: they weigh the tickets against each other,
/// try every line in the case, look for the bottle that people come back for, and spend their evenings. One of them is
/// kind, and the other puts a little opium in it. In 1886 they reckon up what a door or a copper would bring in before
/// there's no more year for it to bring it in; and in 1887, what a notice would.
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
        var months = g.Year == 1885 ? 12 - g.S.Month : g.MonthsLeft;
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
                // a door's worth what it would take, if there's a bottle for it that he'd send
                Stat.Door when e.Who.Length > 0 => g.C.DoorBy[e.Who] is var d && (sly ? d.Needs is not "strong" : d.Needs is "mild" or "clean" or "spirit" or "any" && !(d.Felt && d.Needs != "spirit")) ? e.Amount * 12 * (d.Price - 15) / 100.0 * months * 0.5 : sly ? 0 : -6,
                Stat.Stop when e.Who.Length > 0 => g.D(e.Who).Remedy is { } on ? -g.Worth(e.Who, on) / 100.0 * months * (sly ? 1 : 0.4) + g.D(e.Who).Dead * (sly ? 5 : 60) : 0,
                Stat.Order => e.Amount * 12 * 0.18 * months * (sly ? 1 : 0.4),
                Stat.Still => e.Amount * 0.3,
                Stat.Reach => e.Amount * 3,
                Stat.Hole => 8,
                Stat.Word => 2,
                Stat.Lamp => e.Amount * 1.5,
                Stat.SentBack => -0.2 * e.Amount,
                Stat.Letters => 0.02 * e.Amount,
                Stat.Kept => 0.3,
                _ => 0,
            };
        return sum;
    }

    private static bool ServeWell(Game g, bool sly, string aim)
    {
        // an order's an evening's work, and it's money
        if (g.CanTake) return g.TakeOrder(g.OnTheSpike!.Suits);
        var may = May(g);
        var s = g.Scene!;
        if (g.S.Month == Game.First86 && may.FirstOrDefault(o => o.Id == (aim.Length > 0 ? aim : "works")) is { } goal && s.Id.StartsWith("t86", StringComparison.Ordinal)) return g.Choose(goal.Id);
        if (s.Who == "tuttle" && g.S.Month < 12 && g.Year == 1885)
        {
            if (may.FirstOrDefault(o => o.Id == "buy") is { } buy) return g.Choose(g.S.Cash + g.MonthsLeft * g.Earns >= Game.HousePrice * 1.1 ? buy.Id : "rent");
            // as much as leaves enough to print with, if there's something to be had for it
            var pays = may.Where(o => g.Forecast(o.Id) is var f && f.Any(e => e.Kind == Stat.Debt && e.Amount < 0) && g.S.Cash + f.Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) >= 1500
                && -f.Where(e => e.Kind == Stat.Debt).Sum(e => e.Amount) > -f.Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) + 1).OrderBy(o => g.Forecast(o.Id).First(e => e.Kind == Stat.Debt).Amount).FirstOrDefault();
            return g.Choose((pays ?? may.OrderByDescending(o => g.Forecast(o.Id).Any(e => e.Kind == Stat.Debt) ? -99 : Worth(g, o, sly)).First()).Id);
        }
        // nobody gives away what he'll want for the page
        var spend = may.Where(o => g.Forecast(o.Id).Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) is var c && (c >= 0 || g.S.Cash + c >= 600 || g.S.Month == 12)).DefaultIfEmpty(may[0]).ToList();
        if (g.Year > 1885) spend = spend.OrderBy(o => Array.IndexOf(g.Year == 1886 ? Good86 : Good87, o.Id) is >= 0 and var at ? at : 99).ToList();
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

    /// <summary>One thing at a time: whoever's next on the map; then a door, or a thing for the shop, if it's worth it by the year's end; and on the last day, whatever can be spared.</summary>
    private static bool RoundWell(Game g, bool sly, string aim)
    {
        if (g.S.Visiting != null) return ServeWell(g, sly, aim);
        if (!MixWell(g, sly)) return false;
        // whoever would work the drivers awake mixes a bottle for it
        if (sly && g.D("cars").Open && g.D("cars").Remedy == null && !g.Remedy("bitters")!.Has("coca")) return g.Mix("bitters", new Dictionary<string, int> { ["coca"] = 1, ["spirit"] = 3, ["syrup"] = 1 });
        double left = g.MonthsLeft;
        int free = g.Capacity - g.Committed - g.CounterWants, wants = g.Doors.Where(d => g.D(d.Id) is { Remedy: null, Shut: false }).Sum(d => g.D(d.Id).Dozens);
        double glass = (g.S.Books[^1].Bottles / (g.S.Books[^1].Month > Game.LastMonth ? 2.0 : 1) + g.Committed * 12) * 2, short1 = Math.Max(0, -free) + (g.Served < g.S.Reach ? wants : 0) - Math.Max(0, free);
        foreach (var b in g.Buys.Where(b => b.Cost + 2500 <= g.S.Cash))
        {
            // what it would bring in a month, in cents: a dozen's worth about two dollars, and a caller about a quarter
            double month = b.Id switch
            {
                "glass" => glass, "copper" => Math.Min(10, short1) * 200, "man" => Math.Min(12, short1) * 200 - 900, "kraus" => Math.Min(12, short1) * 200 - 800 + (sly ? 0 : 300), "copper3" => Math.Min(18, short1) * 200, "steam" => Math.Min(20, short1) * 200 - 300,
                "cart" or "horse" => g.Served >= g.S.Reach && free > 3 ? Math.Min(free, wants) * 200 - 200 : 0, "finch" => g.Committed * 12 * 3 - 800, "wrappers" => 6 * 26, "plate" => 14 * 26, "boards" => 11 * 26 - 1000, "girls" => sly ? Math.Min(11, short1) * 200 - 400 : 0, _ => 0,
            };
            if (month * left > b.Cost * 1.1 + 200) return g.Buy(b.Id);
        }
        if (g.Doors.Where(d => g.CanLook(d.Id)).OrderBy(d => g.D(d.Id).Looks).FirstOrDefault() is { } look) return g.Look(look.Id);
        // the counter comes first: it pays better, and they've walked here
        if (g.Served > 0 && free < -4) return g.Send(g.Doors.Where(d => g.D(d.Id).Remedy != null).OrderBy(d => g.PriceAt(d, g.D(d.Id).Remedy!)).First().Id, null);
        var best = g.Doors.Where(d => g.D(d.Id) is { Remedy: null, Shut: false } && g.D(d.Id).Dozens <= free + 4).SelectMany(d => g.S.Remedies.Where(x => x.Made && !x.Powder && (sly || !x.Narcotic)).Select(x => (d, x)))
            .Where(t => g.Refusal(t.d.Id, t.x.Id) == null && g.Word(t.d.Id, t.x.Id) == null && g.ExpectedAt(t.d, t.x) < (sly ? 0.7 : 0.01)).Select(t => (t.d, t.x, Worth: g.Worth(t.d.Id, t.x.Id) - 1500 * g.ExpectedAt(t.d, t.x) + (g.Pleases(t.d, t.x) is "more" ? 50 : g.Pleases(t.d, t.x) is "less" or "unfelt" or "leaves" ? -150 : 0))).Where(t => t.Worth > 0).OrderByDescending(t => t.Worth).FirstOrDefault();
        if (best.d != null) return g.Send(best.d.Id, best.x.Id);
        return Spare(g, 4500) ?? g.ToDesk();
    }

    /// <summary>What's owed, and then what the year's for: all that can be done without, and on the last day all of it.</summary>
    private static bool? Spare(Game g, int keep)
    {
        if (g.S.Debt > 0 && g.S.Cash > keep) return g.Settle(Math.Min(g.S.Debt, g.S.Cash - keep + 500));
        if (g.Goal == null || g.GoalDone || g.S.Debt > 0) return null;
        // it isn't put by until it's nearly all there: there might be something to spend it on
        return g.S.PutBy + g.S.Cash - keep >= g.GoalCost ? g.PutBy(g.GoalCost - g.S.PutBy) : null;
    }

    /// <summary>The table in 1887: he reads as "kind" and "mild" do, and buys what's worth it. Null, if it's to be done as they do it.</summary>
    private static bool? TableWell(Game g, bool sly)
    {
        if (g.Letter != null || g.S.Lamp > 0 && g.S.Sack.Any(id => !g.IsOpen(id) && !g.Answered(id)) || g.Remedy("powder") is { Made: false } && g.S.Flags.Contains("white")) return null;
        double left = g.MonthsLeft;
        foreach (var b in g.Buys.Where(b => b.Cost + 5000 <= g.S.Cash))
            if (left > 3 && b.Id is "hole4" or "hole5" or "lamp" || !sly && left > 3 && b.Id is "scales" or "reader" || b.Id == "calendar" && left > 6 && g.Letters > 400) return g.Buy(b.Id);
        var plan = Plan(g, sly ? "mild" : "kind", new Rng("well"));
        for (var i = 0; i < plan.Count - 1; i++) if (g.HoleAt(i) != plan[i] && plan[i].Word.Length > 0 && g.SetHole(i, plan[i].Word, plan[i].Answer)) return true;
        if (g.S.Rest != plan[^1].Answer) return g.SetHole(g.S.Holes, "", plan[^1].Answer);
        return Spare(g, 7000) ?? g.ToDesk();
    }

    /// <summary>The notice that would clear the most by the year's end, if any would: those who write to it write in the next quarter, and some of them again.</summary>
    private static Copy? PostWell(Game g, bool sly)
    {
        var after = (Game.Last87 - g.S.Month) / 3;
        if (after == 0) return null;
        Copy? best = null;
        double top = 0;
        var again = 1 + (after > 1 ? 0.28 : 0) + (after > 2 ? 0.09 : 0);
        foreach (var h in g.Lines("headline")) foreach (var k in g.Lines("claim")) foreach (var q in g.Lines("quote").Select(q => (string?)q.Id).Append(null))
            for (var size = 0; size < Game.Papers.Length && g.S.Cash >= Game.Papers[size].Cents + g.S.Rent * 1.2; size++)
            {
                var c = new Copy(g.Mailed.Id, h.Id, k.Id, q, size);
                var (audience, lie, quoteLie, belief, _) = g.Weigh(c);
                if (!sly && (lie || quoteLie) || !g.CanPrint(c)) continue;
                var clears = g.Crowd(size, belief, audience) * g.Each(g.Mailed, audience) * again - Game.Papers[size].Cents;
                if (clears > top) (top, best) = (clears, c);
            }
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
