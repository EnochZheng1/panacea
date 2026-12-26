using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>An order on the spike by the door: so many bottles, of something in particular, by the month's end.</summary>
public sealed record OrderDef(string Id, string Who, string Asks, string Wants, int Bottles, int Price, string Audience, Func<Remedy, bool> Suits, int From);

/// <summary>The order as it hangs there: who it's from, what they've written, what would do, and what they pay a bottle; whether it's been taken, whether anything on the shelf suits it, and which; a line about it; and what filling it does.</summary>
public sealed record Order(string Id, string From, string Words, string Wants, int Bottles, int Price, bool Suits, List<Chip> Chips, bool Taken, string? Remedy, string Say, List<Effect> Does);

/// <summary>Something that there'd be time for, by one lamp. Id is what's given to Evening, with whoever it's for in Who; After is what's said of it when it's done.</summary>
public sealed record EveningCard(string Id, string Title, string Note, List<Chip> Chips, string Who, List<Effect> Does, string After);

/// <summary>What the second beta put in: the right bottle, the orders, and the evening. A game saved by the first has none of it till the New Year.</summary>
public sealed partial class Game
{
    // ---------- the right bottle ----------

    /// <summary>How many have been sold the right one this morning.</summary>
    public int RightToday { get; private set; }
    /// <summary>What's stamped on the slip for the sale just made, or null: the right one, two of them, or a good morning.</summary>
    public string? RightStamp { get; private set; }
    /// <summary>What the second, and the third, right bottle of a morning do for the shop's name.</summary>
    public const int TwoRight = 2, ThreeRight = 3;

    /// <summary>Whether a bottle is the right one for somebody: it does something for what they've got, and there's nothing in it that they'd be sorry for.</summary>
    public bool RightFor(string body, Remedy r)
    {
        if (Rules < 2 || Year > 1886 || !r.Made || r.Powder || r.Narcotic) return false;
        // whatever they've come with this time, it isn't what there's a bottle for
        if (Scene is { Ails.Length: > 0 } s && BodyOf(s.Who) == body) return false;
        var trouble = C.CastBy[body].Complaint is "consumption" ? "cough" : C.CastBy[body].Complaint;
        var i = Array.FindIndex(Troubled, t => t.Id == trouble);
        return i >= 0 && Eases(trouble, r) >= Troubled[i].Mark - 1e-9;
    }

    private static int Morning(int right) => right == 2 ? TwoRight : right == 3 ? ThreeRight : 0;

    private void SoldRight(string who, string body, Remedy r)
    {
        RightStamp = null;
        if (!RightFor(body, r)) return;
        RightToday++;
        Trust(who, 1, F($"{Plain(who)}: the right one"));
        if (Morning(RightToday) is > 0 and var by) Name(Math.Min(BestName, S.GoodName + by), RightToday == 2 ? T("Two right in a morning") : T("A good morning"));
        RightStamp = RightToday switch { 1 => T("THE RIGHT ONE"), 2 => T("TWO RIGHT"), _ => T("A GOOD MORNING") };
    }

    // ---------- the spike ----------

    /// <summary>Its own dice, so that the year comes out as it would have.</summary>
    private Rng? _extra;
    private Rng Extra => _extra ??= new Rng(Seed + ":v2");

    private static readonly OrderDef[] Spike =
    {
        new("society", N("The Ladies’ Society"), N("Two dozen, for coughs. No spirit in it, and no opium: they’ll smell it."), N("Two pours of horehound, no spirit, and no opium."), 24, 35, "cough", r => !r.Narcotic && !r.Has("spirit") && r.Sum(d => d.Cough) >= 3, 2),
        new("theatre", N("Mr. Tyndall’s company"), N("A dozen and a half, and strong. It’s a long second act."), N("Three pours of spirit."), 18, 45, "nerves", r => r.Pours.GetValueOrDefault("spirit") >= 3, 2),
        new("yards", N("The Gansevoort yards"), N("Three dozen, with enough opium in it that a man would feel it."), N("Two pours of opium."), 36, 42, "workers", r => r.Pours.GetValueOrDefault("laudanum") >= 2, 2),
        new("nurses", N("The nurses at Bellevue"), N("A dozen, with a little opium. They’ve to sleep by day."), N("One pour of opium, and no more."), 12, 50, "nerves", r => r.Pours.GetValueOrDefault("laudanum") == 1 && !r.Has("coca"), 3),
        new("mission", N("The Five Points Mission"), N("Two dozen, for stomachs. No spirit, please, and no opium."), N("Two pours of bitter root, and neither."), 24, 30, "everyone", r => !r.Narcotic && !r.Has("spirit") && r.Sum(d => d.Stomach) >= 3, 4),
        new("foundry", N("The type foundry"), N("Two dozen, to keep men awake. They’re on nights."), N("Coca."), 24, 48, "workers", r => r.Has("coca"), 5),
        new("school", N("The Mott street school"), N("Three dozen, small and sweet. It’s for the treat."), N("Three pours of syrup, and nothing in it."), 36, 22, "mothers", r => !r.Narcotic && !r.Has("spirit") && r.Sum(d => d.Sweet) >= 3, 6),
    };
    /// <summary>What it does to the shop's name to say yes, and send nothing.</summary>
    public const int SentTwice = 3;

    private OrderDef? _order;
    private bool _took;
    /// <summary>What went out on an order last night, for the month's end to say what came of it.</summary>
    private readonly List<(Remedy Bottle, int Bottles, string Audience)> _sent = new();

    /// <summary>The cheapest thing on the shelf that would do for an order.</summary>
    private Remedy? Fills(OrderDef o) => S.Remedies.Where(r => r.Made && !r.Powder && o.Suits(r)).OrderBy(CostOf).FirstOrDefault();

    /// <summary>Every other month from February somebody has sent round, unless it's a shop that nobody would send to.</summary>
    private void OfferOrder()
    {
        _order = null;
        _took = false;
        if (Rules < 2 || Year != 1885 || S.Month % 2 != 0 || S.Month > 10 || S.Talk >= DisbelievedAt) return;
        var can = Spike.Where(o => S.Month >= o.From).ToList();
        _order = can[Extra.Below(can.Count)];
    }

    /// <summary>The order on the spike, or null.</summary>
    public Order? OnTheSpike
    {
        get
        {
            if (_order is not { } o) return null;
            var r = Fills(o);
            var say = r == null ? T("There’s nothing on the shelf that would do.") : F($"The {Short(r)} would do. It’s an evening’s work.");
            var does = r == null ? [new(Stat.Name, "", -Math.Min(SentTwice, S.GoodName), Sure.Likely, "order", 1, T("If you say yes, and there’s nothing to send by the month’s end."))] : Filling(o, r);
            return new(o.Id, T(o.Who), T(o.Asks), T(o.Wants), o.Bottles, o.Price, r != null, Chips(does), _took, r?.Id, say, does);
        }
    }

    private List<Effect> Filling(OrderDef o, Remedy r)
    {
        // (whatever was washed last night will have been sold by the time that it's filled)
        var fill = CostOf(r) + _washed;
        var l = new List<Effect> { new(Stat.Till, "", o.Bottles * (o.Price - fill), Sure.Certain, "", 1, F($"They pay {Cents(o.Bottles * o.Price)}. It costs you {Cents(o.Bottles * fill)} to fill them.")) };
        if (o.Bottles * Per(r, o.Audience, S.Flags.Contains("labelled")) is > 0 and var x) l.Add(new(Stat.Risk, "", x, Sure.Chance, "order", x));
        return l;
    }

    public bool CanTake => _order != null && !_took && S.Phase is Phase.Counter or Phase.Desk;

    /// <summary>Takes the order that's on the spike, or leaves it. It's filled in the evening.</summary>
    public bool TakeOrder(bool take)
    {
        if (!CanTake) return false;
        Log("order", take ? "take" : "leave");
        if (take) _took = true; else _order = null;
        return true;
    }

    // ---------- the evening ----------

    /// <summary>What an evening with a bucket brings in at the door, before what's said of the shop comes off it.</summary>
    public const int BillsBring = 4;
    private int _bills, _washed, _slept;
    /// <summary>Evenings in a row without going to bed; and the callers that are missed of a morning by somebody who has had two of those already.</summary>
    public int NightsUp { get; private set; }
    public const int TiredAfter = 2, Overslept = 5;
    private bool _evening;
    /// <summary>What was done of an evening, by the month that it was the end of.</summary>
    public IReadOnlyDictionary<int, string> Nights => _nights;
    private readonly SortedDictionary<int, string> _nights = new();

    /// <summary>Whether there's an evening to spend, before the next month: in 1885, once the paper has been read, until it's spent.</summary>
    public bool HasEvening => Rules > 1 && Year == 1885 && S.Phase == Phase.Paper && S.Month < LastMonth && !_evening;

    /// <summary>How many more would come in for a night's paste.</summary>
    private int Bills => (int)Math.Round(Math.Max(0, BillsBring * (1 - S.Talk / 60)), MidpointRounding.AwayFromZero);

    /// <summary>Whoever could do with somebody to sit with them, the worst of them first.</summary>
    private List<string> Ill() => S.People.Values.Where(p => p.Id != "stranger" && p.Alive && !p.Gone && (p.Harm >= 1 || p.Habit >= WantsAt)).OrderByDescending(p => 2 * p.Harm + p.Habit).ThenBy(p => p.Id, StringComparer.Ordinal).Take(2).Select(p => p.Id).ToList();
    /// <summary>Whoever it is that would think the better of it: a child's mother.</summary>
    private string Thanks(string who) => C.Cast.FirstOrDefault(c => c.For == who)?.Id ?? who;

    /// <summary>What there's time for tonight: one of these, or bed, which is the last of them.</summary>
    public List<EveningCard> Evenings()
    {
        var l = new List<EveningCard>();
        if (!HasEvening) return l;
        var tired = NightsUp >= TiredAfter;
        void Add(string id, string who, string title, string note, List<Effect> does, string after)
        {
            // whoever's up a third night running isn't down to unbolt the door
            if (tired && id != "bed") does = does.Where(e => e.Kind != Stat.Nothing).Append(new(Stat.Walkins, "", -Overslept, Sure.Certain, "late")).ToList();
            l.Add(new(id, title, note, Chips(does), who, does, after));
        }
        // the same evening isn't told in the same words twice running
        string Told(string id, params string[] of) => of[_nights.Values.Count(n => n == id) % of.Length];
        if (_took && _order is { } o && Fills(o) is { } r)
            Add("order", "", T("Fill the order."), F($"{T(o.Who)}. {Cap(Count(o.Bottles))} of the {Short(r)}, by the one lamp."), Filling(o, r), Told(T("Fill the order."), T("They’re gone by the milk, in a borrowed barrow."), T("You count them twice. There’s one over, and nobody to say whose it is."), T("The last dozen is corked by feel. The lamp went first.")));
        foreach (var who in Ill())
        {
            var p = P(who);
            var does = new List<Effect>();
            if (p.Harm > 0) does.Add(new(Stat.Body, who, -1, Sure.Certain, "better"));
            if (p.Habit > 0) does.Add(new(Stat.Habit, who, Math.Max(0, p.Habit - 2) - p.Habit, Sure.Certain, Wants(p.Habit, Math.Max(0, p.Habit - 2)) is { Length: > 0 } w ? w : "less"));
            if (Trusts(P(Thanks(who)).Trust, 2) - P(Thanks(who)).Trust is > 0 and var more) does.Add(new(Stat.Trust, Thanks(who), more));
            var (note, after) = who switch
            {
                "kraus" => (T("He’s on Water street. He’ll say that he’s well."), T("He shows you the ice tongs. He falls asleep in the middle of them.")),
                "bradford" => (T("She’s over the stables. There’s the one chair."), T("She gives you the chair. She tells you about Mr. Bradford’s hats.")),
                "thomas" => (T("He’s four flights up. He’ll want to be walked about."), T("You walk him up and down till two. Nobody says anything about medicine.")),
                "ellsworth" => (T("She’s four flights up. She’ll say that there’s no need."), T("She sleeps for three hours, sitting up. You hold the baby.")),
                "marino" => (T("She’s on Elizabeth street, and she’ll be sewing."), T("You hold the lamp, and she does the buttonholes.")),
                "pell" => (T("He’ll be at the paper. He’ll be glad of the company."), T("He reads you the deaths, for the spelling.")),
                _ => (T("There’s nobody else to."), T("You sit there. It goes by.")),
            };
            Add("sit", who, F($"Go and sit with {Plain(who)}."), note, does, after);
        }
        Add("bills", "", T("Paste up bills."), T("As far as the Bowery, with a bucket."), Bills == 0 ? [new(Stat.Nothing, "", 0, Sure.Certain, "", 1, T("At this much talk, they’d only be torn down."))] : [new(Stat.Walkins, "", Bills, Sure.Certain, "bills")], Told(T("Paste up bills."), Of(S.Month) is <= 3 or 11 ? T("The paste freezes at Grand street. They’re up, mostly the right way.") : T("It comes on to rain at Grand street. They’re up, mostly the right way."), T("Somebody has been round already, for a circus. You put yours over the lion."), T("A policeman holds the bucket. He asks if it’s any good for feet."), T("There’s one on the undertaker’s shutter. He has asked for two.")));
        Add("wash", "", T("Wash bottles."), T("They come back with all sorts in them."), [new(Stat.BottleCost, "", -1, Sure.Certain, "wash"), new(Stat.Till, "", LastBook?.Bottles ?? 0, Sure.Likely, "about")], Told(T("Wash bottles."), T("One of them had a letter in it. It was to somebody else."), T("One of them had a mouse in it. It had been a contented mouse."), T("There’s a ring inside the last of them that won’t come off. You put it at the back."), T("Three of them are Feeney’s. You wash those as well.")));
        Add("bed", "", T("Bed."), NightsUp == 0 ? T("It’s at the back, with the bottles.") : NightsUp == 1 ? T("You were up last month, as well.") : F($"You’ve been up {Count(NightsUp)} nights of it, and it shows."), [new(Stat.Asks, "", 1, Sure.Certain, "slept")], Told(T("Bed."), T("You sleep. The clock does the rest of it."), T("You dream that it’s Christmas Eve. It isn’t, yet."), T("Somebody knocks at two. You’re told about it in the morning.")));
        return l;
    }

    /// <summary>Spends the evening: "bills", "wash", "sit" with somebody, "order" or "bed". What it does is written in the next month's book.</summary>
    public bool Evening(string what, string who = "")
    {
        if (Evenings().FirstOrDefault(c => c.Id == what && c.Who == who) is not { } card) return false;
        if (who.Length > 0) Log("evening", what, who); else Log("evening", what);
        _evening = true;
        _nights[S.Month] = card.Title;
        _night = 1;
        switch (what)
        {
            case "bills": _bills = Bills; break;
            case "wash": _washed = 1; break;
            case "bed": _slept = 1; NightsUp = 0; break;
            case "sit":
                Harm(who, P(who).Harm - 1, T("Somebody sat with them"));
                Habit(who, P(who).Habit - 2, T("Somebody sat with them"));
                Trust(Thanks(who), 2, F($"{Plain(Thanks(who))}: you went and sat"));
                break;
            case "order":
            {
                var (o, r) = (_order!, Fills(_order!)!);
                var net = o.Bottles * (o.Price - CostOf(r));
                Till(net, T(o.Who));
                _nightly += net;
                S.Petty.Add(new Petty(S.Month + 1, T(o.Who), T("An order, filled"), net));
                if (r.Opiate >= 1) _sent.Add((Tried(r.Id, r.Pours), o.Bottles, o.Audience));
                _order = null;
                break;
            }
        }
        if (what != "bed") { if (NightsUp >= TiredAfter) _bills -= Overslept; NightsUp++; }
        _night = 0;
        Reply = card.After;
        return true;
    }
    /// <summary>What came into the till after the book was shut: it goes in the next one.</summary>
    private int _nightly;

    /// <summary>The next morning: whoever said nothing about it went to bed, and whoever was promised something has sent again.</summary>
    private void Morning()
    {
        if (Rules < 2 || Year != 1885) return;
        if (!_evening) { _slept = 1; NightsUp = 0; }
        _evening = false;
        _other += _nightly;
        _nightly = 0;
        if (_took && _order is { } o) Name(Math.Max(0, S.GoodName - SentTwice), F($"{T(o.Who)}: they sent twice"));
        OfferOrder();
    }

    /// <summary>What came of the bottles that went out on an order: they're nobody that the shop knows, and it has its own dice.</summary>
    private void Orders()
    {
        foreach (var (r, bottles, audience) in _sent)
        {
            var n = Math.Min(2, Extra.Round(bottles * Per(r, audience, S.Flags.Contains("labelled"))));
            var names = C.Copy["dead:grown"].Where(x => S.Deaths.All(d => d.Name != x)).ToList();
            for (var i = 0; i < n && names.Count > 0; i++)
            {
                var name = names[Extra.Below(names.Count)];
                names.Remove(name);
                S.Deaths.Add(new Death(S.Month, null, name, "bottle", audience));
            }
        }
        _sent.Clear();
        _bills = _washed = _slept = 0;
    }
}
