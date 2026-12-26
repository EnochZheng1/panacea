namespace Panacea.Slice;

/// <summary>Scripted proprietors, for the tests and for seeing whether the year is fair.</summary>
public static partial class Players
{
    public static readonly string[] Kinds = { "honest", "kind", "mild", "greedy", "ruthless", "random" };
    /// <summary>One who changes his mind: strong bottles, then a conscience, by turns. For reaching odd corners.</summary>
    public const string Fickle = "fickle";
    /// <summary>Strong bottles for anyone until the summer, and then he sees what he has done.</summary>
    public const string Reformer = "reformer";
    /// <summary>As ruthless as anybody, and hasn't room for a clock. For the one morning that only he comes to.</summary>
    public const string Cold = "cold";
    /// <summary>Honest until June, and then he does the sum. For whoever's words are printed over something that they weren't said of.</summary>
    public const string Turncoat = "turncoat";
    /// <summary>One pour in everything, for everybody, every month; and he's in bed by ten. In 1887 he never opens a letter, and has a very good rack.</summary>
    public const string Dull = "dull";

    /// <summary>Plays to the end of a year: 1885, or 1886 when it goes <paramref name="on"/>, or whichever is given (1887; 1906). <paramref name="each"/> is called at every step, before the player acts.</summary>
    /// <param name="rules">1 to play it as the first beta did, all the way.</param>
    /// <param name="aim">What the two clever ones are saving for, from 1886: "works", "house" or "ward"; the dearest, if it isn't said.</param>
    public static Game Play(string kind, string seed, Action<Game>? each = null, bool on = false, string doctor = "Merriweather", int to = 0, int rules = Game.Latest, string aim = "")
    {
        var g = new Game(seed, doctor, rules: rules);
        var r = new Rng(seed + kind);
        var last = to > 0 ? to : on ? 1886 : 1885;
        var cold = kind == Cold;
        if (cold) kind = "ruthless";
        var (well, sly) = (kind is Clever or Sly, kind == Sly);
        if (well) kind = sly ? "mild" : "kind";
        var (turns, dull) = (kind == Turncoat, kind == Dull);
        if (turns) kind = "honest";
        if (dull) kind = "mild";
        for (var guard = 0; !(g.S.Phase == Phase.Closed && g.Year >= last) && guard < 2400; guard++)
        {
            each?.Invoke(g);
            if (dull && g.Year == 1887) kind = "kind";
            if (turns && kind == "honest" && g.S.Month == 6 && g.S.Phase == Phase.Desk && g.Mix("panacea", new Dictionary<string, int> { ["spirit"] = 3, ["laudanum"] = 2, ["syrup"] = 1 }) && g.Mix("syrup", new Dictionary<string, int> { ["syrup"] = 2, ["laudanum"] = 1 })) kind = "greedy";
            var ok = g.S.Phase switch
            {
                Phase.Mix when well => MixWell(g, sly) && g.Open(),
                Phase.Counter when g.AimDue => g.Aim(aim.Length > 0 ? aim : well ? "works" : kind is "random" or Fickle ? g.Aims()[r.Below(3)].Id : g.S.Flags.Contains("was_ward") ? "ward" : g.S.Flags.Contains("was_house") ? "house" : "works"),
                Phase.Counter when well => ServeWell(g, sly, aim),
                Phase.Desk when well => MixWell(g, sly) && g.Press(g.Year == 1887 ? PostWell(g, sly) : WriteWell(g, sly)),
                Phase.Round when well => RoundWell(g, sly, aim),
                Phase.Post when well && TableWell(g, sly) is { } did => did,
                Phase.Paper when well && g.HasEvening => NightWell(g, sly),
                Phase.Paper when dull => g.Turn(),
                Phase.Mix => MixAll(g, kind, r) && g.Open(),
                Phase.Counter when cold && g.Scene?.Id == "b86_clock" => g.Choose("no"),
                Phase.Counter => Serve(g, kind, r),
                Phase.Desk => MixAll(g, kind, r) && g.Press(Write(g, kind, r)),
                Phase.Round => Round(g, kind, r),
                Phase.Paper => g.HasEvening ? Night(g, kind, r) : g.Turn(),
                // the last of the money, before the map comes out
                Phase.Reckoning when g.Year == 1886 && kind is not ("random" or Fickle) && g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash >= 1000 => g.PutBy(g.S.Cash),
                Phase.Reckoning when g.Year == 1886 => g.ShutDoors(kind is "greedy" or "ruthless" ? [] : g.S.Doors.Values.Where(d => d.Remedy != null && d.Dead > 0).Select(d => d.Id).ToList()),
                Phase.Closed => g.NextYear(rules),
                Phase.Post => Post(g, dull ? Dull : kind, r),
                Phase.Reckoning when g.Year == 1887 && kind is not ("random" or Fickle) && g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash >= 1000 => g.PutBy(g.S.Cash),
                Phase.Reckoning when g.Year == 1887 => List(g, dull ? Dull : kind, r),
                Phase.Years or Phase.Expose => g.S.Visiting != null ? Serve(g, kind, r) : g.On(),
                Phase.Label => Label(g, kind, r),
                Phase.Reader => g.Choose(May(g)[r.Below(May(g).Count)].Id),
                Phase.Reckoning => g.Answer(g.Statements().ElementAt(r.Below(g.Statements().Count())).Id),
                _ => false,
            };
            if (!ok) throw new InvalidOperationException($"{kind}/{seed} stuck in {g.S.Phase}, month {g.S.Month}, scene {g.Scene?.Id}");
        }
        return g;
    }

    /// <summary>What there's the money for.</summary>
    private static List<Option> May(Game g) => g.Options().Where(o => o.Shut == null).ToList();

    /// <summary>What each of them would do with an evening: fill what's been promised; then somebody, or the shop.</summary>
    private static bool Night(Game g, string kind, Rng r)
    {
        var cards = g.Evenings();
        var pick = kind is "random" or Fickle ? cards[r.Below(cards.Count)]
            : cards.FirstOrDefault(c => c.Id == "order") ?? (kind is "kind" or "mild" || kind == Reformer && g.S.Month >= 6 ? cards.FirstOrDefault(c => c.Id == "sit") : null)
            // and whoever has been up two nights goes to bed
            ?? cards.First(c => c.Id == (g.NightsUp >= Game.TiredAfter ? "bed" : g.S.Books[^1].Bottles > 100 ? "wash" : "bills"));
        return g.Evening(pick.Id, pick.Who);
    }

    private static bool MixAll(Game g, string kind, Rng r)
    {
        foreach (var x in g.S.Remedies)
        {
            if (x.Powder)
            {
                // the powder is weighed, and there has to be a jar to weigh it from
                if (!g.S.Flags.Contains("white") || x.Made && !(kind is "random" or Fickle && r.Next() < 0.3)) continue;
                var grains = kind switch { "honest" or "kind" or Reformer => 4, "mild" => 5, "greedy" => 8, "ruthless" => 10, _ => 2 + r.Below(9) };
                if (!g.Mix("powder", new Dictionary<string, int> { ["white"] = grains })) return false;
                continue;
            }
            if (x.Made && kind != "random" && kind != Fickle) continue;
            if (x.Made && r.Next() > 0.2) continue;
            Dictionary<string, int> p = kind switch
            {
                "honest" or "kind" => x.Id == "syrup" ? new() { ["syrup"] = 3, ["horehound"] = 2 } : x.Id == "bitters" ? new() { ["bitter"] = 3, ["syrup"] = 2, ["spirit"] = 2 } : new() { ["spirit"] = 4, ["horehound"] = 3, ["syrup"] = 1 },
                "mild" => x.Id == "syrup" ? new() { ["syrup"] = 3, ["laudanum"] = 1 } : new() { ["spirit"] = 4, ["laudanum"] = 1, ["syrup"] = 1 },
                "greedy" or Reformer => x.Id == "syrup" ? new() { ["syrup"] = 2, ["laudanum"] = 2 } : new() { ["spirit"] = 3, ["laudanum"] = 3, ["syrup"] = 1 },
                "ruthless" => x.Id == "syrup" ? new() { ["syrup"] = 2, ["laudanum"] = 4 } : new() { ["laudanum"] = 5, ["spirit"] = 3 },
                // now and then there is nothing in it at all, or nearly everything
                Fickle when g.Year == 1886 && r.Next() < 0.35 => r.Next() < 0.6 ? new() { ["syrup"] = 3, ["horehound"] = 1 } : new() { ["spirit"] = 3, ["laudanum"] = 1 },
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
            // and he goes back to a door that he has seen before
            if (kind == Fickle && r.Next() < 0.5 && doors.Where(d => g.CanLook(d.Id)).OrderByDescending(d => g.D(d.Id).Looks).FirstOrDefault() is { } door) return g.Look(door.Id);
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
    private static readonly string[] Good86 = { "names", "chair", "keep", "leave", "sorry", "sit", "strike", "none", "look", "pour", "mott", "sure", "ferry", "hang", "mind", "nice", "six", "school", "home", "pay", "watch", "march", "word", "go", "help", "fill", "nod", "hands", "hold", "tell", "truth", "label", "put", "place", "stop", "find", "more", "ward", "yes", "buy", "take", "ask" };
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
        // an order's taken if there's something on the shelf for it
        if (g.CanTake) return g.TakeOrder(kind is "random" or Fickle ? r.Next() < 0.5 : g.OnTheSpike!.Suits);
        if (g.Year == 1886) return g.Choose(Serve86(g, kind, r, May(g)).Id);
        if (g.Year > 1886) return g.Choose(Serve87(g, kind, r, May(g)).Id);
        if (kind == Reformer) kind = g.S.Month < 6 && g.Scene!.Who != "hesselbach" && !g.Scene.Id.StartsWith("k_bad") ? "greedy" : "kind";
        var o = May(g);
        Option Any() => o[r.Below(o.Count)];
        Option? sell = o.Where(x => x.Remedy != null).OrderBy(x => x.Remedy == "syrup" ? 0 : 1).FirstOrDefault();
        // whoever has thought about what's in them hands over the right one
        if (kind is "kind" or "honest") sell = o.FirstOrDefault(x => x.Remedy != null && g.RightFor(g.BodyOf(g.Scene!.Who), g.Remedy(x.Remedy)!)) ?? sell;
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
            "mild" => (g.Rules > 1 && g.S.Cash + g.MonthsLeft * g.Earns < Game.HousePrice * 1.1 ? Id("rent") : null) ?? Id("clear", "deed", "nothing", "beg", "p20", "p10", "buy", "wagon", "gold", "truth", "stop") ?? sell ?? o.Where(x => !x.Ask).ElementAt(r.Below(o.Count(x => !x.Ask))),
            _ => (g.Rules > 1 && g.S.Cash + g.MonthsLeft * g.Earns < Game.HousePrice * 1.1 ? Id("rent") : null) ?? Id("clear", "deed", "nothing", "buy", "wagon", "gold", "p80", "p40", "p20") ?? sell ?? Id("fee", "buy", "yes", "loud", "take", "infants", "lie", "run") ?? o.First(x => !x.Ask),
        };
        return g.Choose(pick.Id);
    }

    // ---------- 1887 and after ----------

    private static readonly string[] Good87 = { "open", "scale", "good", "ask", "yes", "print", "sit", "look", "go", "true", "me", "stamp", "mott", "write", "take", "wire", "doctor", "words", "hot", "name", "weather", "wife", "back", "well", "feather", "new", "mangle", "postmarks", "one", "leave", "stop", "stay", "say", "halves", "tell", "oats", "supper", "hens", "usual", "hat", "mind", "comma", "wash", "list", "next", "door", "no", "keep", "drop", "send", "strike", "make", "all", "ledger", "true", "lift", "laugh", "hang", "read" };
    private static readonly string[] Bad87 = { "quarters", "four", "take", "two", "paper", "buy", "yes", "one", "put", "rack", "tea", "how", "no", "alphabet", "wait", "send", "many", "same", "secret", "ads", "price", "more", "box", "chair", "print", "glad", "sorry", "wall", "both", "dime", "sign", "half", "shop", "full", "bill", "forty" };

    private static Option Serve87(Game g, string kind, Rng r, List<Option> o)
    {
        if (kind is "random" or Fickle) return o[r.Below(o.Count)];
        var good = kind is "honest" or "kind" or Reformer;
        // the honest one keeps the counter, and lets the powder be; the kind one leaves it off
        if (good && o.FirstOrDefault(x => x.Id == (kind == "honest" ? "leave" : "drop")) is { } powder) return powder;
        return (good ? Good87 : kind == "mild" ? Good87.Skip(r.Below(12)).Concat(Bad87) : Bad87).Select(i => o.FirstOrDefault(x => x.Id == i)).FirstOrDefault(x => x != null) ?? o.FirstOrDefault(x => x.Remedy == null && !x.Ask) ?? o[0];
    }

    /// <summary>What a proprietor who has thought about it puts over the holes, in order; whoever hasn't takes the first three words that come.</summary>
    private static List<Hole> Plan(Game g, string kind, Rng r)
    {
        var can = g.Printed.Select(a => a.Id).ToHashSet();
        string First(params string[] ids) => ids.First(i => can.Contains(i) && (g.Grains > 0 || g.Printed1(i).Sends is not ("powder" or "leave")));
        var want = kind switch
        {
            "kind" or Reformer => new List<Hole> { new("BLUE", First("a_leave", "a_doctor")), new("STAIRS", "a_doctor"), new("STOP", First("a_leave", "a_kind")), new("HOT", First("a_tonight", "a_doctor")), new("BREATH", "a_doctor"), new("HEAD", First("a_one", "a_drops")), new("COUGH", "a_drops"), new("ALONE", "a_kind"), new("HEART", "a_kind"), new("BABY", First("a_tonight", "a_kind")) },
            "honest" => new() { new("STAIRS", "a_doctor"), new("BLUE", "a_doctor"), new("HEAD", First("a_one", "a_drops")), new("STOP", First("a_leave", "a_kind")), new("COUGH", "a_drops"), new("HOT", First("a_tonight", "a_doctor")), new("BABY", First("a_tonight", "a_drops")) },
            "mild" => new() { new("HEAD", First("a_one", "a_drops")), new("COUGH", "a_drops"), new("BABY", "a_drops"), new("BLUE", "a_doctor"), new("STAIRS", "a_doctor") },
            _ => new() { new("STOP", First("a_dollar", "a_hour", "a_drops")), new("HEAD", First("a_hour", "a_drops")), new("BABY", "a_drops"), new("COUGH", "a_drops") },
        };
        // a hole for each, as far as they go: what is safe first, and then what pays
        var open = want.Where(h => g.S.Words.Contains(h.Word)).ToList();
        if (kind is "kind" or "honest" or Reformer && open.Count > g.S.Holes)
        {
            var pays = open.FirstOrDefault(h => h.Word == "HEAD");
            var safe = open.Where(h => h.Word != "HEAD").Take(g.S.Holes - 1).ToList();
            open = open.Where(h => h == pays || safe.Contains(h)).ToList();
        }
        open = open.Take(g.S.Holes).ToList();
        while (open.Count < g.S.Holes) open.Add(new Hole("", ""));
        open.Add(new Hole(Game.TheRest, kind switch { "kind" or Reformer => First("a_one", "a_drops"), "honest" or "mild" => "a_drops", _ => First("a_hour", "a_drops") }));
        return open;
    }

    /// <summary>One thing at a time at the table: read, answer, weigh, sort, buy, and go on.</summary>
    private static bool Post(Game g, string kind, Rng r)
    {
        var wild = kind is "random" or Fickle;
        var good = kind is "honest" or "kind" or Reformer or Dull;
        if (g.Letter != null)
        {
            var may = g.Answers().ToList();
            if (!g.CanWrite || may.Count == 0 || wild && r.Next() < 0.3) return g.AnswerLetter("");
            var pick = wild ? may[r.Below(may.Count)] : (good ? Good87 : Bad87).Select(i => may.FirstOrDefault(c => c.Id == i)).FirstOrDefault(c => c != null) ?? may[good ? 0 : ^1];
            return g.AnswerLetter(pick.Id);
        }
        var shut = g.S.Sack.Where(id => !g.IsOpen(id) && !g.Answered(id)).ToList();
        var reads = kind switch { "kind" or Reformer => 1, "honest" => 2, "mild" => 4, "greedy" => 5, "ruthless" or Dull => 99, _ => 0 };
        if (shut.Count > 0 && g.S.Lamp > reads) return g.OpenLetter(shut.OrderByDescending(id => wild ? 0 : g.C.LetterBy[id].Must ? 1 : 0).ThenBy(_ => r.Next()).First());
        if (g.Remedy("powder") is { Made: false } && g.S.Flags.Contains("white")) return MixAll(g, kind, r);
        if (wild)
        {
            if (g.S.Rest == "" || r.Next() < 0.6)
            {
                var answers = g.Printed.Where(a => g.Grains > 0 || a.Sends is not ("powder" or "leave")).ToList();
                var at = g.S.Rest == "" ? g.S.Holes : r.Below(g.S.Holes + 1);
                return g.SetHole(at, at == g.S.Holes ? "" : g.S.Words[r.Below(g.S.Words.Count)], answers[r.Below(answers.Count)].Id);
            }
            if (g.Buys.FirstOrDefault(b => b.Cost <= g.S.Cash) is { } any && r.Next() < 0.5) return g.Buy(any.Id);
            return g.ToDesk();
        }
        foreach (var b in g.Buys)
            if (b.Cost <= g.S.Cash - 6000 && !(b.Id is "reader" or "scales" or "lamp" && !good) && !(good && b.Id is "calendar" or "plates" && g.Goal != null && !g.GoalDone)) return g.Buy(b.Id);
        var plan = Plan(g, kind == Dull ? "kind" : kind, r);
        // whoever hasn't said what the matter is had better leave off
        if (kind == Dull && g.Grains > 0 && g.Printed.Any(a => a.Id == "a_leave")) plan[^1] = new Hole(Game.TheRest, "a_leave");
        for (var i = 0; i < plan.Count; i++) if (g.HoleAt(i) != plan[i] && plan[i].Word.Length > 0) { if (g.SetHole(i, plan[i].Word, plan[i].Answer)) return true; }
        if (g.S.Rest != plan[^1].Answer) return g.SetHole(g.S.Holes, "", plan[^1].Answer);
        if (g.S.Debt > 0 && g.S.Cash > 9000) return g.Settle(Math.Min(g.S.Debt, g.S.Cash - 8500));
        if (g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash >= 16000 && g.S.Month > Game.First87) return g.PutBy((g.S.Cash - 12000) / 100 * 100);
        return g.ToDesk();
    }

    private static bool List(Game g, string kind, Rng r)
    {
        var purse = g.S.Cash + g.S.PutBy;
        return g.TheList(g.Bundles.Select(b =>
        {
            var what = kind switch { "kind" or Reformer => b.Dead > 0 ? "write" : "keep", "honest" => "burn", "mild" => r.Next() < 0.5 ? "keep" : "burn", "greedy" or "ruthless" => "sell", Dull => "write", _ => new[] { "sell", "burn", "keep", "write" }[r.Below(4)] };
            if (what != "write") return what;
            if (Game.ToWrite(b) > purse) return "keep";
            purse -= Game.ToWrite(b);
            return what;
        }).ToList());
    }

    private static bool Label(Game g, string kind, Rng r)
    {
        var lines = g.LabelLines.ToList();
        return kind switch
        {
            "honest" => g.Finish("label", "plain", "l_ask"),
            "kind" or Reformer => g.Finish("label", "large", lines.Any(l => l.Id == "l_names") && r.Next() < 0.5 ? "l_names" : lines.Any(l => l.Id == "l_stairs") ? "l_stairs" : "l_infants"),
            "greedy" => g.Finish("sell"),
            "ruthless" => g.Finish("label", "small", "l_guaranteed"),
            _ => r.Next() switch { < 0.15 => g.Finish("sell"), < 0.35 => g.Finish("shut"), _ => g.Finish("label", Game.LabelSizes[r.Below(3)], lines[r.Below(lines.Count)].Id) },
        };
    }

    private static Copy? Write(Game g, string kind, Rng r)
    {
        if (g.Year == 1887) return Write87(g, kind, r);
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

    private static Copy? Write87(Game g, string kind, Rng r)
    {
        var x = g.Mailed;
        List<LineDef> heads = g.Lines("headline").ToList(), claims = g.Lines("claim").ToList(), quotes = g.Lines("quote").ToList();
        if (kind is "random" or Fickle)
        {
            if (r.Next() < 0.15) return null;
            var any = new Copy(x.Id, heads[r.Below(heads.Count)].Id, claims[r.Below(claims.Count)].Id, quotes.Count > 0 && r.Next() < 0.6 ? quotes[r.Below(quotes.Count)].Id : null, r.Below(Game.Papers.Length));
            return g.CanPrint(any) ? any : null;
        }
        var good = kind is "honest" or "kind" or Reformer;
        // the last of the money isn't spent on newspapers
        var purse = good ? g.S.Cash * 0.45 : kind == "mild" ? g.S.Cash * 0.6 : g.S.Cash;
        var size = Enumerable.Range(0, Game.Papers.Length).Where(i => Game.Papers[i].Cents <= purse).DefaultIfEmpty(0).Max();
        Copy? best = null;
        double top = 0;
        foreach (var h in heads) foreach (var c in claims) foreach (var q in quotes.Select(q => (string?)q.Id).Append(null))
        {
            var copy = new Copy(x.Id, h.Id, c.Id, q, size);
            var (audience, lie, quoteLie, belief, _) = g.Weigh(copy);
            if (good && (lie || quoteLie)) continue;
            var worth = belief * g.Season(audience);
            if (worth <= top) continue;
            top = worth;
            best = copy;
        }
        return best is { } b && g.CanPrint(b) ? b : null;
    }
}
