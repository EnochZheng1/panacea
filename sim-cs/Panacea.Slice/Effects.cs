using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>Everything that an option can touch, or that a month can move.</summary>
public enum Stat
{
    Till, Debt, Costs, Name, Talk, Trust, Body, Habit, Fit, Line, News, Door, Stop, Order, Still, Reach, Walkins, BottleCost, DoorPrice,
    Risk, Regulars, Ward, Lamp, Word, Hole, Slot, Letters, Readers, Firm, Growth, SentBack, Goal, Away, Feeneys, Leaves, Asks, Shuts, Truth, Verdict, Death, Later, Kept, Nothing,
}

/// <summary>How sure it is: certain; likely; a chance, with its odds; or something that will only be known afterwards.</summary>
public enum Sure { Certain, Likely, Chance, Unknown }

/// <summary>
/// One thing that an option does, as it's printed on it beforehand. Amount is in the stat's own unit (cents, points,
/// dozens); Why is one of the rules' own words for which kind of it this is, and Note, if there's one, is in the player's.
/// </summary>
public sealed record Effect(Stat Kind, string Who, double Amount, Sure Certain = Sure.Certain, string Why = "", double Odds = 1, string Note = "");

/// <summary>
/// What an option will do, all of it, with whatever whoever's here had come to say anyway: it's what's printed on the card.
/// Of that, Enters is what they had come with, whichever card's pressed; and Thens is what comes of having asked, which is
/// told only once it has. All is everything that did happen: the card, with the question answered.
/// </summary>
public sealed record Prospect(List<Effect> Does, List<Effect> Enters, List<Effect> Thens, List<Effect> All);

public sealed partial class Game
{
    // ---------- flags that anybody ever looks at again ----------

    private static readonly Dictionary<Content, (HashSet<string> Later, HashSet<string> Kept)> Heeded = new();

    private (HashSet<string> Later, HashSet<string> Kept) Heeds
    {
        get
        {
            lock (Heeded)
            {
                if (Heeded.TryGetValue(C, out var was)) return was;
                HashSet<string> later = new(StringComparer.Ordinal) { "labelled", "lawyer", "wagon", "sign", "lost", "owns", "buying", "free" }, kept = new(StringComparer.Ordinal);
                void Read(string? when, HashSet<string> set) { foreach (var n in Conditions.Names(when)) if (n.TrimStart('!').StartsWith("f.", StringComparison.Ordinal)) set.Add(n.TrimStart('!')[2..]); }
                foreach (var s in C.Scenes) { Read(s.When, later); foreach (var c in s.Choices) Read(c.When, later); }
                foreach (var l in C.Lines) { Read(l.When, later); Read(l.While, later); }
                foreach (var d in C.Doors) { Read(d.Pleased, later); Read(d.Closed, later); }
                foreach (var b in C.Buys) Read(b.When, later);
                foreach (var a in C.Answers) Read(a.When, later);
                foreach (var f in C.Forms) Read(f.When, later);
                foreach (var l in C.Letters) { Read(l.When, later); foreach (var c in l.Choices) Read(c.When, later); }
                foreach (var t in C.Copy.Values.SelectMany(v => v)) if (t.IndexOf("::", StringComparison.Ordinal) is > 0 and var i && t[..i].Contains("f.", StringComparison.Ordinal)) Read(t[..i], kept);
                kept.ExceptWith(later);
                return Heeded[C] = (later, kept);
            }
        }
    }

    /// <summary>Flags that a later scene, door, line, purchase, answer or letter waits for: only of these is it said that they'll come up again.</summary>
    public IReadOnlySet<string> Remembered => Heeds.Later;

    /// <summary>What the rules themselves make of a flag, from the day that it's set.</summary>
    private IEnumerable<Effect> FlagDoes(string flag) => flag switch
    {
        "haviland_friend" when WouldSend(S.Remedies) is > 0 and var she => [new(Stat.Walkins, "", she, Sure.Certain, "haviland")],
        "wagon" => [new(Stat.Walkins, "", 14)],
        "sign" => [new(Stat.Walkins, "", 11)],
        "plate" => [new(Stat.Walkins, "", 14)],
        "boards" => [new(Stat.Walkins, "", 11)],
        "wrappers" => [new(Stat.Walkins, "", 6)],
        "glass" => [new(Stat.BottleCost, "", -2)],
        "finch" => [new(Stat.DoorPrice, "", 3)],
        "phil_match" => [new(Stat.DoorPrice, "", -4)],
        "thursdays" => [new(Stat.Risk, "", -45, Sure.Certain, "fewer")],
        "labelled" => [new(Stat.Risk, "", -60, Sure.Certain, "fewer")],
        "milk" => [new(Stat.Name, "", 3, Sure.Certain, "each")],
        "minds" => [new(Stat.Asks, "", 2)],
        "b_asked" => [new(Stat.Door, "", 1, Sure.Certain, "look")],
        "mother" => [new(Stat.Letters, "", 22)],
        "plates" => [new(Stat.Readers, "", 50)],
        "reader" => [new(Stat.SentBack, "", -60, Sure.Likely, "hand")],
        "lost" => [new(Stat.Costs, "", 700, Sure.Certain, "lost")],
        "free" when S.Debt <= 0 => [new(Stat.Debt, "", 0, Sure.Certain, "free")],
        "owns" => [new(Stat.Costs, "", -900, Sure.Certain, "owns")],
        "lawyer" => [new(Stat.Verdict, "", -1, Sure.Certain, "lawyer")],
        _ => [],
    };

    // ---------- what an option will do ----------

    /// <summary>The figures as they'd be: the content's own effects are run on these, and what has moved is what's printed.</summary>
    private sealed class Shadow
    {
        public double Cash, Debt, Rent, Talk, Name;
        public int Dead;
        public Dictionary<string, (double Trust, double Harm, double Habit)> People = new();
        public Shadow Copy() => new() { Cash = Cash, Debt = Debt, Rent = Rent, Talk = Talk, Name = Name, Dead = Dead, People = new(People) };
    }

    private Shadow Now() => new() { Cash = S.Cash, Debt = S.Debt, Rent = S.Rent, Talk = S.Talk, Name = S.GoodName, Dead = S.Deaths.Count(d => d.Of == "bottle") };
    private (double Trust, double Harm, double Habit) In(Shadow h, string who) => h.People.TryGetValue(who, out var p) ? p : (P(who).Trust, P(who).Harm, P(who).Habit);

    /// <summary>Runs a piece of the content's effects over the shadow, and says what moved.</summary>
    private List<Effect> Work(IEnumerable<string> effects, Shadow h)
    {
        var was = h.Copy();
        var list = new List<Effect>();
        var cap = false;
        foreach (var e in effects) list.AddRange(One(e, h, ref cap));
        return Moved(was, h, cap).Concat(list).ToList();
    }

    /// <summary>What's different between two shadows.</summary>
    private List<Effect> Moved(Shadow was, Shadow h, bool cap)
    {
        var l = new List<Effect>();
        void Add(Stat s, string who, double by, string why = "", string note = "") { if (Math.Abs(by) > 1e-9) l.Add(new(s, who, by, Sure.Certain, why, 1, note)); }
        Add(Stat.Till, "", h.Cash - was.Cash);
        // whether it does any good to pay him early is a thing that he'd not say
        var early = h.Debt < was.Debt && Year == 1885 && S.Month < LastMonth;
        Add(Stat.Debt, "", h.Debt - was.Debt, "", !early ? "" : Early1(was.Debt) ? T("He takes a tenth off whatever he has before the autumn.") : F($"He charges nothing for waiting. Paid now or in December, it’s the same {Cents((int)(was.Debt - h.Debt))}."));
        if (early && h.Debt <= 0 && !S.Flags.Contains("building")) l.Add(new(Stat.Costs, "", 0, Sure.Likely, "rent"));
        Add(Stat.Costs, "", h.Rent - was.Rent);
        // (a name that's as good as it can be isn't news, unless it's the dead that stop it)
        if (Math.Abs(h.Name - was.Name) > 1e-9 || cap && h.Dead > 0 && Year < 1888) l.Add(new(Stat.Name, "", h.Name - was.Name, Sure.Certain, cap ? "cap" : ""));
        Add(Stat.Talk, "", h.Talk - was.Talk);
        foreach (var (who, now) in h.People)
        {
            var then = In(was, who);
            Add(Stat.Trust, who, now.Trust - then.Trust);
            if (Math.Abs(now.Harm - then.Harm) > 1e-9) l.Add(new(Stat.Body, who, now.Harm - then.Harm, Sure.Certain, now.Harm < then.Harm ? "better" : Bodily(now.Harm)));
            if (Math.Abs(now.Habit - then.Habit) > 1e-9) l.Add(new(Stat.Habit, who, now.Habit - then.Habit, Sure.Certain, Wants(then.Habit, now.Habit)));
        }
        return l;
    }

    /// <summary>Why a name can't go up.</summary>
    private string Capped => BestName < 100 ? T("It can’t go any higher: somebody has died of it.") : T("It can’t go any higher.");

    private static string Bodily(double harm) => harm >= 3 ? "last" : harm >= 2 ? "wake" : harm >= 1 ? "eyed" : "well";
    /// <summary>Whether somebody has come to want it, or stopped: only said when it's so from now on.</summary>
    private static string Wants(double was, double now) => now >= 7 && was < 7 ? "can't" : now >= 3 && was < 3 ? "wants" : now < 3 && was >= 3 ? "free" : was - now >= 2 ? "less" : "";

    private IEnumerable<Effect> One(string effect, Shadow h, ref bool cap)
    {
        var w = effect.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (w.Length == 0) return [];
        double N(int i) => double.Parse(w[i], Inv);
        switch (w[0])
        {
            case "cash": h.Cash += N(1); return [];
            case "pay": { var by = Math.Min((int)N(1), PayOffOf((int)h.Debt)); h.Cash -= by; h.Debt -= by + Off(by, (int)h.Debt); return []; }
            case "payall": { var by = PayOffOf((int)h.Debt); h.Cash -= by; h.Debt -= by + Off(by, (int)h.Debt); return []; }
            case "forgive":
            {
                var short1 = h.Debt - Math.Min(h.Cash, h.Debt);
                h.Cash -= Math.Min(h.Cash, h.Debt);
                h.Debt = 0;
                return [new(Stat.Ward, "", short1, Sure.Certain, "", 1, F($"The shop’s good name is {h.Name:0}. From sixty up, they’d find you as much as {Cents(WardGives)}."))];
            }
            case "debt": h.Debt += N(1); return [];
            case "rent": h.Rent += N(1); return [];
            case "trust": { var p = In(h, w[1]); h.People[w[1]] = p with { Trust = Trusts((int)p.Trust, (int)N(2)) }; return []; }
            case "habit": { var p = In(h, w[1]); h.People[w[1]] = p with { Habit = Math.Max(0, p.Habit + N(2)) }; return []; }
            case "harm": { var p = In(h, w[1]); h.People[w[1]] = p with { Harm = Math.Max(0, p.Harm + (int)N(2)) }; return []; }
            case "talk": h.Talk = Math.Clamp(h.Talk + N(1), 0, 100); return [];
            case "name": { var to = h.Name + N(1); h.Name = Math.Clamp(to, 0, BestWith(h.Dead)); cap |= N(1) > 0 && h.Name < to; return []; }
            case "death": h.Dead++; return [new(Stat.Death, "", 1)];
            case "line": return S.Lines.Contains(w[1]) ? [] : [new(Stat.Line, C.LineBy[w[1]].Kind, 1)];
            case "news": return S.News.Contains(w[1]) ? [] : [new(Stat.News, "", 1)];
            case "gone": return [new(Stat.Away, w[1], 1)];
            case "feeney": return [new(Stat.Feeneys, w[1], 3)];
            case "verdict": return Verdicts(w[1], h);
            case "door": return D(w[1]).Open ? [] : [new(Stat.Door, w[1], D(w[1]).Dozens)];
            case "stop": return [new(Stat.Stop, w[1], D(w[1]).Remedy == null ? 0 : -D(w[1]).Dozens)];
            case "more": return [new(Stat.Order, w[1], N(2), Sure.Certain, "dozens")];
            case "capacity": return [new(Stat.Still, "", N(1))];
            case "reach": return [new(Stat.Reach, "", N(1))];
            case "hole": return [new(Stat.Hole, "", 1)];
            case "word": return S.Words.Contains(w[1]) ? [] : [new(Stat.Word, w[1], 1)];
            case "lamp": return [new(Stat.Lamp, "", N(1))];
            case "slot": return Remedy(w[1]) != null ? [] : [new(Stat.Slot, w[1], 1)];
            case "far": return [new(Stat.Death, "", 1)];
            case "size": return [new(Stat.Firm, "", (N(1) - 1) * 100)];
            case "grow": return [new(Stat.Growth, "", N(1) * 100)];
            case "per": return [new(Stat.SentBack, "", (N(1) - 1) * 100, Sure.Likely)];
            case "unflag": return w[1] == "haviland_friend" && Haviland(S.Remedies) is > 0 and var sent ? [new(Stat.Walkins, "", -sent, Sure.Certain, "haviland")] : [];
            case "flag":
                if (S.Flags.Contains(w[1])) return [];
                var does = FlagDoes(w[1]);
                // what he's saving for is a thing that he's told on the strip
                return Heeds.Later.Contains(w[1]) ? does.Append(new(Stat.Later, w[1], 1)) : Heeds.Kept.Contains(w[1]) ? does.Append(new(Stat.Kept, w[1], 1)) : does;
            default: return [];
        }
    }

    /// <summary>What a jury will make of it: the bottle is on the table, and the ward is outside. They sit the same afternoon; in the first beta, at the month's end.</summary>
    private List<Effect> Verdicts(string say, Shadow h)
    {
        var strong = S.Evidence;
        var lawyer = say != "truth" && S.Flags.Contains("lawyer");
        var named = say != "fee" && (say == "truth" ? strong >= 3 : !lawyer && (strong >= 2 || h.Talk >= JuryAt));
        var flag = say == "fee" ? "paid_coroner" : named ? "named" : "cleared";
        double talk = say == "fee" ? 2 : named ? say == "truth" ? 10 : 18 : -6, name = named ? say == "truth" ? -2 : -8 : 0;
        // why they would: said on the ticket, since it isn't only the talk
        var why = say == "fee" ? "" : named ? strong >= 2 ? F($"There were {Count((int)Math.Round(strong))} pours of opium in it.") : F($"There’s too much talk: it’s {h.Talk:0}, and at {JuryAt} they’d find against anybody.")
            : lawyer ? T("He’ll be sitting next to it.") : say == "truth" ? T("There wasn’t so much in it as all that, and you said so.") : T("There wasn’t much in it, and there isn’t much talk.");
        var l = new List<Effect> { new(Stat.Verdict, "", say == "fee" ? 0 : named ? 1 : -1, Sure.Certain, say == "fee" ? "fee" : named ? "named" : "cleared", 1, why) };
        if (Rules > 1)
        {
            h.Talk = Math.Clamp(h.Talk + talk, 0, 100);
            h.Name = Math.Max(0, h.Name + name);
            l.Add(new(Stat.News, "", 1));
            if (Remembered.Contains(flag) && !S.Flags.Contains(flag)) l.Add(new(Stat.Later, flag, 1));
        }
        else
        {
            l.Add(new(Stat.Talk, "", Math.Max(-h.Talk, talk), Sure.Certain, "verdict"));
            if (name != 0 && h.Name > 0) l.Add(new(Stat.Name, "", -Math.Min(-name, h.Name), Sure.Certain, "verdict"));
        }
        return l;
    }

    /// <summary>How many steps down a bottle takes whoever drinks it.</summary>
    public int Steps(string body, double opiate) => Steps(C.CastBy[body].Frame, opiate, P(body).Tolerance);
    private static int Steps(string frame, double opiate, double tolerance)
    {
        if (opiate <= 0) return 0;
        var dose = opiate * (frame switch { "infant" => 3.0, "frail" => 1.6, _ => 1.0 }) / (1 + tolerance * 0.28);
        return dose > 13 ? 4 : dose > 8 ? 3 : dose > 4 ? 2 : dose > 2 ? 1 : 0;
    }

    /// <summary>The same, for somebody who has a name, and had one with opium in it before: a little of it, every month, is a step down all the same, though it's only the one.</summary>
    private int Down(string body, double opiate) => Steps(body, opiate) is > 0 and var n ? n : Rules > 1 && opiate >= 1 && body != "stranger" && P(body) is { Harm: 0, Strong: >= 1 } ? 1 : 0;

    /// <summary>What a bottle will do to somebody by the month's end, and how sure it is that they die of it.</summary>
    private Effect Drinks(string body, Remedy r)
    {
        var p = P(body);
        var after = r.Opiate > 0 ? p.Harm + Down(body, r.Opiate) : Math.Max(0, p.Harm - 1);
        var infant = C.CastBy[body].Frame == "infant";
        // a child who's weak from it, or on milk that nobody boiled, doesn't get through July
        var july = body == "thomas" && S.Month == 7 && after >= 2 && !S.Flags.Contains("boiled");
        var (why, odds) = after >= 5 || after >= 4 && infant || july ? ("will", 1.0) : after >= 4 ? ("may", 0.5) : after < p.Harm ? ("better", 0) : after == p.Harm ? ("same", 0) : (Bodily(after), 0);
        return new(Stat.Body, body, after - p.Harm, why == "may" ? Sure.Chance : Sure.Certain, why, odds);
    }

    public List<Effect> Forecast(string id) => Foresee(id).Does;

    /// <summary>What an option at the counter, behind a door or in one of the years will do. Nothing here touches the game.</summary>
    public Prospect Foresee(string id)
    {
        var s = Scene;
        if (s == null || Options().All(o => o.Id != id)) return new([], [], [], []);
        // the last of them all: nothing's said of what any answer would do, for that would be to say which
        if (S.Phase == Phase.Reader) return new([], [], [], []);
        // what they bring, and what's done about it, are one thing by the time that it's done: they're added up together
        var brings = _midScene ? [] : s.Do;
        var enters = Tidied(Work(brings, Now()), false);
        var h = Now();
        var list = new List<Effect>();
        if (id.StartsWith("sell:", StringComparison.Ordinal))
        {
            var r = Remedy(id[5..])!;
            var body = BodyOf(s.Who);
            var p = P(body);
            var clears = r.Price - CostOf(r);
            if (Year < 1888 || Rules > 1) list.Add(new(Stat.Till, "", r.Price, Sure.Certain, "sale", 1, clears < 0 ? F($"It costs you {Cents(-clears)} more than that to fill.") : F($"You clear {Cents(clears)} of it.")));
            if (body != "stranger" && Year < 1888)
            {
                // (it isn't worth a ticket that nothing's changed)
                if (Drinks(body, r) is { Why: not "same" } will) list.Add(will);
                var wants = r.Opiate > 0 ? p.Habit + r.Habit * 0.5 : Math.Max(0, p.Habit - 2) + r.Habit * 0.4;
                if (Wants(p.Habit, wants) is { Length: > 0 } want) list.Add(new(Stat.Habit, body, wants - p.Habit, Sure.Certain, want));
            }
            var right = RightFor(body, r);
            if (right) list.Add(new(Stat.Fit, body, 1));
            var by = right ? Morning(RightToday + 1) : 0;
            list.AddRange(Work(brings.Concat(right ? [$"trust {s.Who} 1", $"name {by}"] : []).Concat(s.SellDo), h));
            var sold = Tidied(list);
            return new(sold, enters, [], sold);
        }
        var o = s.Choices.First(x => x.Id == id);
        var asks = new List<Effect>();
        if (o.Ask)
        {
            var last = CanAskFreely ? null : LastWaiting();
            list.Add(new(Stat.Asks, s.Who, 0, Sure.Certain, last == null ? "free" : "more"));
            asks.Add(new(Stat.Asks, s.Who, 1, Sure.Unknown, "says"));
            if (last != null)
            {
                var b = BodyOf(last);
                list.Add(new(Stat.Leaves, last, 1));
                list.Add(new(Stat.Trust, last, -1, Sure.Certain, "left"));
                if (P(b).Habit >= 3 || C.CastBy[b].Complaint != "none") list.Add(new(Stat.Feeneys, b, 3));
            }
            if (o.Then != null && PutAway(s, o) is { Count: > 0 } gone) asks.Add(new(Stat.Shuts, "", gone.Count, Sure.Certain, "", 1, F($"Once you’ve asked, you can’t: {string.Join(T("; "), gone)}.")));
        }
        var does = Work(brings.Concat(o.Do), h);
        if (o.Then == null) { var all = Tidied(list.Concat(does)); return new(all, enters, [], all); }
        var next = C.SceneBy[o.Then].Do;
        return new(Tidied(list.Concat(asks).Concat(does)), enters, Tidied(Work(next, h), false), Tidied(list.Where(e => e.Kind != Stat.Asks).Concat(Work(brings.Concat(o.Do).Concat(next), Now()))));
    }

    /// <summary>What can be done now, and can't once a question has been asked.</summary>
    private List<string> PutAway(SceneDef s, ChoiceDef ask)
    {
        var next = C.SceneBy[ask.Then!];
        var after = next.Choices.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var labels = next.Choices.Select(c => c.Label).ToHashSet(StringComparer.Ordinal);
        var gone = s.Choices.Where(c => c.Id != ask.Id && Holds(c.When) && !after.Contains(c.Id) && !labels.Contains(c.Label)).Select(c => Fill(c.Label)).ToList();
        if (s.Sell && !next.Sell) gone.Insert(0, F($"sell {Him(s)} anything"));
        return gone;
    }

    /// <summary>The same thing twice is said once; and if there's nothing to say, that's said.</summary>
    private static List<Effect> Tidied(IEnumerable<Effect> all, bool own = true)
    {
        var l = all.GroupBy(e => (e.Kind, Who: e.Kind is Stat.Later or Stat.Kept or Stat.News or Stat.Line ? "" : e.Who, e.Certain, Why: e.Kind is Stat.Later or Stat.Kept or Stat.News or Stat.Line ? "" : e.Why))
            .Select(g => g.Count() == 1 || g.Key.Kind is Stat.Later or Stat.Kept or Stat.News or Stat.Line or Stat.Away or Stat.Feeneys or Stat.Stop or Stat.Habit ? g.First() : g.First() with { Amount = g.Sum(x => x.Amount) }).ToList();
        if (l.Any(e => e.Kind == Stat.Later)) l.RemoveAll(e => e.Kind == Stat.Kept);
        if (own && l.Count == 0) l.Add(new(Stat.Nothing, "", 0));
        return l;
    }

    // ---------- a month like this one, on the average ----------

    /// <summary>What a month's (or an edition's) trade over the counter would come to: everything that the rules do, and no dice.</summary>
    public sealed record Outlook(double Passing, double Readers, double Back, double Bottles, int Takes, int Fills, double Regulars, double Deaths, double Turned)
    {
        /// <summary>By remedy: how many bottles, and how many would die of one.</summary>
        public Dictionary<string, (double Bottles, double Deaths)> By { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>The trade there'd be, with a notice or without one, and with whatever's on the shelf, or with one bottle changed for another.</summary>
    public Outlook Foretell(Copy? c, Remedy? instead = null)
    {
        var made = S.Remedies.Select(r => instead != null && r.Id == instead.Id ? instead : r).Where(r => r.Made && !r.Powder).ToList();
        if (made.Count == 0) return new(0, 0, 0, 0, 0, 0, 0, 0, 0);
        var walk = Walk(made);
        Notice? ad = null;
        if (c != null && made.FirstOrDefault(r => r.Id == c.Remedy) is { } on)
        {
            var (audience, _, _, belief, _, _) = Weigh(on, C.LineBy[c.Headline], C.LineBy[c.Claim], c.Quote == null ? null : C.LineBy[c.Quote]);
            ad = new(c.Remedy, audience, Crowd(c.Size, belief, audience), C.LineBy[c.Claim].Bold);
        }
        var pool = made.ToDictionary(r => r.Id, r => S.Pool.GetValueOrDefault(r.Id));
        double stock = Year == 1885 ? 0 : Math.Max(0, Capacity * 12 * Step - Math.Min(Committed, Capacity) * 12 * Step - (Rules > 1 ? _handed.Count : _sold.Count));
        double passing = 0, back = 0, bottles = 0, takes = 0, fills = 0, deaths = 0, turned = 0, readers = Year == 1887 ? 0 : ad?.Readers ?? 0;
        var labelled = S.Flags.Contains("labelled");
        var by = new Dictionary<string, (double Bottles, double Deaths)>(StringComparer.Ordinal);
        for (var i = 0; i < Step; i++)
        {
            // (the notice is read in the first of the months; and in 1887, a long way off)
            Notice? now = i == 0 && Year < 1887 ? ad : null;
            var asked = made.Select(r => Asks(r, made.Count, walk, pool[r.Id], now)).ToList();
            var room = Year == 1885 ? 1 : Math.Min(1, stock / Math.Max(1.0, asked.Sum(x => x.Stay + x.Fresh)));
            foreach (var (r, (stay, fresh, keep, audience)) in made.Zip(asked))
            {
                var buyers = (stay + fresh) * room;
                stock -= buyers;
                turned += (stay + fresh) * (1 - room);
                bottles += buyers;
                back += stay * room;
                passing += (fresh - (now is { } n && n.Remedy == r.Id ? n.Readers : 0)) * room;
                takes += buyers * r.Price;
                fills += buyers * CostOf(r);
                pool[r.Id] = (stay + fresh * Math.Max(0.1, keep - 0.12)) * (0.5 + 0.5 * room);
                if (now != null && c!.Remedy == r.Id && c.Claim == "honest_label" && r.Opiate >= 1) labelled = true;
                var die = buyers * Per(r, Year > 1885 && r.Id == "syrup" ? "mothers" : audience, labelled && (now == null || c!.Claim != "safe_infant"));
                deaths += die;
                var so = by.GetValueOrDefault(r.Id);
                by[r.Id] = (so.Bottles + buyers, so.Deaths + die);
            }
        }
        var look = new Outlook(passing, readers, back, bottles, (int)Math.Round(takes), (int)Math.Round(fills), pool.Values.Sum(), deaths, turned);
        foreach (var (id, x) in by) look.By[id] = x;
        return look;
    }

    /// <summary>How many of the people nobody knows would die of this month's bottles, on the average.</summary>
    public double Expected(Copy? c, Remedy? instead = null) => Foretell(c, instead).Deaths;

    /// <summary>The odds that somebody dies of it, in the words that hundreds of months have borne out.</summary>
    public static string RiskWords(double expected) => expected <= 0 ? T("Nobody dies of it.") : expected < 0.05 ? T("Hardly any chance that somebody dies.") : expected < 0.25 ? T("About one chance in six that somebody dies.")
        : expected < 0.6 ? T("About two chances in five that somebody dies.") : expected < 1 ? T("More likely than not, somebody dies.") : expected < 2 ? T("Somebody will die of it.") : T("Two or three will die of it.");
    /// <summary>The same, of so many bottles: "About thirty bottles this month: hardly any chance that somebody dies of one."</summary>
    private string RiskOf(double bottles, double expected)
    {
        var when = Step switch { 1 => T("this month"), 2 => T("these two months"), _ => T("this quarter") };
        var odds = expected <= 0 ? T("nobody dies of one") : expected < 0.05 ? T("hardly any chance that somebody dies of one") : expected < 0.25 ? T("about one chance in six that somebody dies of one")
            : expected < 0.6 ? T("about two chances in five that somebody dies of one") : expected < 1 ? T("more likely than not, somebody dies of one") : expected < 2 ? T("somebody will die of one") : T("two or three will die of one");
        return F($"About {Count(Math.Max(1, Guess(bottles)))} bottles {when}, all told: {odds}.");
    }
    /// <summary>The same, in as few words as go on a ticket.</summary>
    public static string RiskShort(double expected) => expected <= 0 ? T("nobody dies") : expected < 0.05 ? T("hardly any") : expected < 0.25 ? T("about 1 in 6") : expected < 0.6 ? T("about 2 in 5") : expected < 1 ? T("more likely than not") : expected < 2 ? T("somebody will") : T("two or three will");
    /// <summary>At this much, the odds are shown in black.</summary>
    public const double RiskyAt = 0.6;

    /// <summary>What a notice will do, over what the month would have been without it.</summary>
    public List<Effect> ForecastCopy(Copy c)
    {
        var l = new List<Effect>();
        var (audience, lie, quoteLie, belief, _) = Weigh(c);
        var size = SizesNow[c.Size];
        l.Add(new(Stat.Till, "", -size.Cents));
        var readers = Crowd(c.Size, belief, audience);
        if (Year == 1887) l.Add(new(Stat.Letters, "", readers, Sure.Likely, "about"));
        else
        {
            l.Add(new(Stat.Readers, audience, readers, Sure.Likely, "about"));
            if (Foretell(c).Regulars - Foretell(null).Regulars is > 0.5 and var more) l.Add(new(Stat.Regulars, "", more, Sure.Likely, "about"));
            if (Expected(c) is > 0 and var x) l.Add(new(Stat.Risk, "", x, Sure.Chance, "month", x));
        }
        l.Add(new(Stat.Truth, "", lie || quoteLie ? 0 : 1));
        if (C.LineBy[c.Claim].Bold is > 0 and var bold && S.Talk < 100) l.Add(new(Stat.Talk, "", Math.Min(100 - S.Talk, Said(bold))));
        return l;
    }

    // ---------- the doors, the shop's own things, and the money ----------

    /// <summary>How many would die behind a door in an edition, on the average.</summary>
    public double ExpectedAt(DoorDef def, Remedy r) => DoseAt(def, r) is var dose && dose < 1 ? 0 : D(def.Id).Dozens * 12 * Step * PerAt(def, dose);

    /// <summary>
    /// What a door would do the next time if it were sent such a bottle now: "more", "full" (it would, but there's none to
    /// spare), "less", "unfelt", "leaves", "phil" (somebody else has been to see them), or "" for the same again.
    /// </summary>
    public string Pleases(DoorDef def, Remedy r)
    {
        var d = D(def.Id);
        if (def.Closed != null && Holds(def.Closed)) return "";
        if (def.Felt && !IsFelt(r)) return d.Dozens - 2 < 2 ? "leaves" : "unfelt";
        if (S.Flags.Contains("phil") && d.Looks == 0 && d.Editions > 0) return "phil";
        // the door as it will be when the barrow has been
        var sent = Conditions.Holds(def.Pleased, name => name == "sent." + def.Id ? d.Editions + 1 : name == "strength." + def.Id ? r.Pours.GetValueOrDefault("laudanum") : name == "proof." + def.Id ? r.Pours.GetValueOrDefault("spirit") : Value(name));
        var others = Committed - (d.Remedy != null ? d.Dozens : 0);
        return !sent ? d.Dozens <= 2 ? "" : "less" : d.Dozens >= def.Dozens + 4 ? "" : others + d.Dozens < Capacity ? "more" : "full";
    }

    public List<Effect> ForecastSend(string door, string? remedy)
    {
        var def = C.DoorBy[door];
        var d = D(door);
        var l = new List<Effect>();
        if (remedy == null)
        {
            if (d.Remedy == null) return [new(Stat.Nothing, "", 0)];
            l.Add(new(Stat.Till, "", -Worth(door, d.Remedy), Sure.Certain, "month"));
            l.Add(new(Stat.Still, "", d.Dozens, Sure.Certain, "over"));
            return l;
        }
        var r = Remedy(remedy)!;
        var worth = Worth(door, remedy);
        l.Add(new(Stat.Till, "", worth, def.Late ? Sure.Likely : Sure.Certain, def.Late ? "late" : "month", 1, F($"{PriceAt(def, remedy)}c a bottle, and {CostOf(r)}c to fill.")));
        l.Add(new(Stat.Still, "", -(d.Left ? Math.Max(3, def.Dozens - 3) : d.Dozens), Sure.Certain, "takes"));
        if (ExpectedAt(def, r) is > 0 and var x) l.Add(new(Stat.Risk, door, x, Sure.Chance, "edition", x));
        if (def.Good > 0) { var up = Math.Min(def.Good, Math.Max(0, BestName - S.GoodName)); l.Add(new(Stat.Name, "", up, Sure.Certain, up < 0.5 ? "cap" : "each", 1, up < def.Good ? Capped : "")); }
        if (Word(door, remedy) != null) l.Add(new(Stat.Name, "", -Math.Min(6, S.GoodName), Sure.Certain, "word", 1, Word(door, remedy)!));
        if (Pleases(def, r) is { Length: > 0 } p) l.Add(new(Stat.Order, door, p switch { "more" => 1, "less" => -1, "full" => 0, _ => -2 }, Sure.Likely, p));
        return l;
    }

    public List<Effect> ForecastBuy(string id)
    {
        var b = C.Buys.First(x => x.Id == id);
        var h = Now();
        var l = new List<Effect>();
        if (b.Cost > 0) l.Add(new(Stat.Till, "", -b.Cost, Sure.Certain, "", 1, Repays(id) is { } n ? F($"Paid for in about {Count(n)} month{(n == 1 ? "" : "s")}, at this rate.") : ""));
        l.AddRange(Work(b.Do, h));
        if (id == "scales") l.Add(new(Stat.SentBack, "", -40, Sure.Likely));
        if (id == "calendar") l.Add(new(Stat.Letters, "", 5, Sure.Certain, "again"));
        if (id == "lamp") { l.RemoveAll(e => e.Kind == Stat.Lamp); l.Add(new(Stat.Lamp, "", 2, Sure.Certain, "each")); }
        return Tidied(l);
    }

    /// <summary>In how many months a thing will have earned what it cost, going by the last book; null if it won't, or if it isn't that sort of thing.</summary>
    public int? Repays(string id)
    {
        if (LastBook is not { } b) return null;
        var months = b.Month > Last86 ? 3.0 : b.Month > LastMonth ? 2 : 1;
        var bottle = S.Remedies.Where(r => r.Made && !r.Powder).Select(r => (double)(r.Price - CostOf(r))).DefaultIfEmpty(0).Average();
        var gain = id switch
        {
            "glass" => 2 * (b.Bottles + b.Round) / months,
            "copper" => Math.Min(120, b.Turned / months) * bottle,
            "plate" => 14 * bottle * 1.3,
            "wrappers" => 6 * bottle * 1.3,
            _ => 0,
        };
        var cost = C.Buys.First(x => x.Id == id).Cost;
        return gain <= 0 || cost / gain > 24 ? null : Math.Max(1, (int)Math.Ceiling(cost / gain));
    }

    /// <summary>Money put by: how much nearer it is, and whether it'd be on course then.</summary>
    public List<Effect> ForecastPut(int cents)
    {
        if (Goal == null || GoalDone) return [new(Stat.Nothing, "", 0)];
        var by = Math.Min(cents, GoalCost - S.PutBy);
        return [new(Stat.Till, "", -by), new(Stat.Goal, "", by, Sure.Certain, S.PutBy + by >= GoalCost ? "done" : "", 1, S.PutBy + by >= GoalCost ? F($"That’s all of it: {GoalName}.") : F($"Then there’ll be {Money(GoalCost - S.PutBy - by)} to find."))];
    }

    /// <summary>Something off what Mr. Tuttle has had to lend.</summary>
    public List<Effect> ForecastSettle(int cents) =>
        [new(Stat.Till, "", -cents), new(Stat.Debt, "", -cents, Sure.Certain, "", 1, cents >= S.Debt ? T("Then what’s in the till can be put by.") : T("Nothing can be put by while there’s anything owing."))];
}
