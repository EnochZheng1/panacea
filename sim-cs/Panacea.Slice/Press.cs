using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>An advertisement on the copy desk.</summary>
public sealed record Copy(string Remedy, string Headline, string Claim, string? Quote, int Size);

/// <summary>What the copy desk can say of an advertisement before it is printed.</summary>
public sealed record Reading(string Audience, bool Lie, bool QuoteLie, double Belief, int Worn, string Says, string Truth);

public sealed record Item(string Head, string Body);

/// <summary>A front page: what the month came to.</summary>
public sealed class Edition
{
    public required int Month { get; init; }
    public required string Date { get; init; }
    public string Head { get; set; } = "";
    public string Deck { get; set; } = "";
    public string Body { get; set; } = "";
    public string? Cut { get; set; }
    public List<Item> Items { get; } = new();
    public List<string> Dead { get; } = new();
    public Ad? Yours { get; set; }
    public string Feeney { get; set; } = "";
    public string City { get; set; } = "";
    public List<string> Till { get; } = new();
}

public sealed partial class Game
{
    public static readonly string[] MonthNames = { "", N("January"), N("February"), N("March"), N("April"), N("May"), N("June"), N("July"), N("August"), N("September"), N("October"), N("November"), N("December") };
    /// <summary>The last Saturday of each month of 1885: the day the Gazette comes out.</summary>
    private static readonly int[] PressDay = { 0, 31, 28, 28, 25, 30, 27, 25, 29, 26, 31, 28, 26 };
    /// <summary>And of the months of 1886 that have a paper in them.</summary>
    private static readonly int[] PressDay86 = { 27, 24, 26, 28, 30, 25 };
    private static readonly int[] PressDay87 = { 26, 25, 24, 31 };
    public string MonthName => T(MonthNames[Of(S.Month)]);
    public string PaperDate => Year == 1885 ? F($"{MonthName} {PressDay[S.Month]}, 1885") : F($"{MonthName} {(Year == 1886 ? PressDay86[(S.Month - First86) / 2] : PressDay87[(S.Month - First87) / 3])}, {Year}");

    // ---------- the copy desk ----------

    public IEnumerable<LineDef> Lines(string kind) => S.Lines.Select(l => C.LineBy[l]).Where(l => l.Kind == kind && (Year == 1887 ? l.Mail : !l.Mail && Current(l)));

    /// <summary>Whether a line is in season, and not about something that everybody has forgotten, or that has stopped.</summary>
    private bool Current(LineDef l) => Holds(l.While) && (l.Until == 0 || S.Month <= l.Until) && (l.Season.Count == 0 || l.Season.Contains(Of(S.Month)) || Step >= 2 && l.Season.Contains(Of(S.Month - 1)) || Step == 3 && l.Season.Contains(Of(S.Month - 2)));

    public string LineText(LineDef l) => Fill(l.Text);

    private void NewLines()
    {
        foreach (var l in C.Lines.Where(l => l.Month > 0 && l.Month <= S.Month && !S.Lines.Contains(l.Id) && Holds(l.When))) S.Lines.Add(l.Id);
    }

    /// <summary>Whether a line is untrue of a bottle.</summary>
    public static bool LieOf(LineDef l, Remedy r) => l.Lie switch
    {
        "never" => false,
        "always" => true,
        "laudanum" => r.Has("laudanum"),
        "white" => r.Has("white") || r.Narcotic,
        "nowhite" => r.White < 3,
        "narcotic" => r.Narcotic,
        "spirit" => r.Has("spirit") || r.Narcotic,
        "nocough" => !r.Has("horehound") && !r.Has("laudanum"),
        "nolaudanum" => !r.Has("laudanum"),
        _ => throw new InvalidOperationException($"unknown lie \"{l.Lie}\""),
    };

    /// <summary>The same, for the year it is: from 1886 coca doesn't make a lie of there being no spirit in it.</summary>
    private bool Untrue(LineDef l, Remedy r) => Year > 1885 && l.Id == "nospirit" ? r.Has("spirit") || r.Has("laudanum") : LieOf(l, r);

    /// <summary>Whether whoever said it has died of the bottle, or the child they said it of has.</summary>
    private bool Past(LineDef q) => q.By is { } by && (!P(BodyOf(by)).Alive && P(BodyOf(by)).DiedOf == "bottle" || C.CastBy[by].For is { } f && !P(f).Alive);

    /// <summary>What is wrong with somebody's words, printed over this bottle.</summary>
    private string Amiss(LineDef q)
    {
        var says = C.Copy["truth:quote"];
        return Past(q) ? says[P(q.By!).Alive ? 1 : 0] : q.Aside.Length > 0 ? q.Aside : says[2];
    }

    private int Uses(string line) => S.Ads.Count(a => a.Headline == line || a.Claim == line || a.Quote == line);

    /// <summary>How many of an audience there are to be had this month: coughs in winter, babies in summer.</summary>
    public double Season(string audience) => audience switch
    {
        "cough" => Of(S.Month) is <= 3 or >= 10 ? 1.25 : 0.55,
        "mothers" => Of(S.Month) is >= 6 and <= 9 ? 1.35 : 0.9,
        "workers" => Of(S.Month) is >= 4 and <= 10 ? 1.1 : 0.85,
        "nerves" => 1.0,
        _ => 0.75,
    };

    /// <summary>What a bottle does for an audience's complaint, as they would judge it: 0 nothing, 6 a great deal.</summary>
    public static double Relief(string audience, Remedy r) => audience switch
    {
        "mothers" => r.Calm + r.Sum(d => d.Sweet) * 0.2 + r.Sum(d => d.Stomach) * 0.4,
        "workers" => r.Calm * 0.6 + r.Lift,
        "nerves" => r.Calm * 0.9 + r.Lift * 0.4,
        "cough" => r.Sum(d => d.Cough) + r.Calm * 0.4,
        _ => r.Calm * 0.7 + r.Lift * 0.7 + r.Sum(d => d.Stomach) * 0.3,
    };

    public Reading Read(Copy c)
    {
        var (audience, lie, quoteLie, belief, worn) = Weigh(c);
        LineDef h = C.LineBy[c.Headline], k = C.LineBy[c.Claim];
        var says = C.Copy["reads:" + audience][0];
        if (worn >= 4 && Uses(h.Id) > 0) says = C.Copy["reads:worn"][0];
        else if (S.Talk >= 45) says = C.Copy["reads:talk"][0];
        else if (Uses(k.Id) >= 4) says += Space + C.Copy["reads:known"][0];
        var r = Remedy(c.Remedy)!;
        var truth = lie ? Untrue(k, r) && (k.Aside.Length > 0 || !Untrue(h, r)) ? k.Aside : h.Aside : quoteLie ? Amiss(C.LineBy[c.Quote!]) : "";
        return new Reading(audience, lie, quoteLie, belief, worn, Fill(says), Fill(truth));
    }

    /// <summary>The figures behind <see cref="Read"/>.</summary>
    public (string Audience, bool Lie, bool QuoteLie, double Belief, int Worn) Weigh(Copy c)
    {
        var r = Remedy(c.Remedy)!;
        LineDef h = C.LineBy[c.Headline], k = C.LineBy[c.Claim];
        var q = c.Quote == null ? null : C.LineBy[c.Quote];
        var audience = h.Audience == "" ? "everyone" : h.Audience;
        var lie = Untrue(h, r) || Untrue(k, r);
        // words put in the mouth of somebody who has died of it, or never said it of this bottle
        var quoteLie = q != null && (LieOf(q, r) || Past(q) || Year > 1885 && q.Id == "q_number" && (Value("babies") > 0 || Value("lost.grady") > 0));
        var belief = 0.62 + 0.11 * k.Bold + 0.05 * h.Bold;
        if (q != null) belief += (q.Audience == audience ? 0.24 : 0.14) * Math.Pow(0.45, Uses(q.Id));
        var worn = Uses(h.Id) * 2 + Uses(k.Id);
        belief *= Math.Pow(0.80, Uses(h.Id)) * Math.Pow(0.90, Uses(k.Id));
        // the last page's audience has heard from you lately
        if (S.Ads.LastOrDefault() is { } was && was.Audience == audience && was.Month == S.Month - Step) belief *= 0.85;
        // forty states away nobody has heard the talk, or the good of you either
        if (Year < 1887) belief *= 1 - S.Talk / 160 + S.GoodName / 400;
        return (audience, lie, quoteLie, belief, worn);
    }

    /// <summary>What the till will stretch to. The smallest is always to be had, and settled out of the month's trade.</summary>
    public bool CanAfford(int size) => size == 0 || S.Cash >= SizesNow[size].Cents;

    public bool CanPrint(Copy c) =>
        Remedy(c.Remedy) is { Made: true } made && (Year == 1887 ? made == Mailed : !made.Powder) && c.Size >= 0 && c.Size < SizesNow.Length && CanAfford(c.Size)
        && Has(c.Headline, "headline") && Has(c.Claim, "claim") && (c.Quote == null || Has(c.Quote, "quote"));

    private bool Has(string id, string kind) => S.Lines.Contains(id) && C.LineBy[id].Kind == kind;

    // ---------- the month ----------

    /// <summary>Sends the month to press, with an advertisement or without one.</summary>
    public bool Press(Copy? c)
    {
        if (S.Phase != Phase.Desk || c != null && !CanPrint(c)) return false;
        Log("press", c?.Remedy ?? "", c?.Headline ?? "", c?.Claim ?? "", c?.Quote ?? "", (c?.Size ?? 0).ToString(Inv));
        var book = new MonthBook { Month = S.Month, Rent = S.Rent * Step, Other = _other };
        Ad? ad = null;
        if (c != null)
        {
            var read = Read(c);
            var r = Remedy(c.Remedy)!;
            ad = new Ad { Month = S.Month, Remedy = r.Id, RemedyName = r.Name, Headline = c.Headline, Claim = c.Claim, Quote = c.Quote, Size = c.Size, Audience = read.Audience, Lie = read.Lie, QuoteLie = read.QuoteLie, Opiate = r.Opiate, Eased = r.Sum(d => d.Cough) >= 2 };
            ad.Readers = _rng.Round(SizesNow[c.Size].Reach * read.Belief * Season(read.Audience) * (Year == 1887 && S.Flags.Contains("plates") ? 1.5 : 1));
            book.Space = SizesNow[c.Size].Cents;
            S.Talk += C.LineBy[c.Claim].Bold * 0.8;
        }
        var deadBefore = S.Deaths.Count;
        if (S.Flags.Remove("lodger_dead")) S.Deaths.Add(new Death(S.Month, null, T("A lodger, second floor back, of Bayard street"), "bottle", "everyone"));
        if (Year == 1885) Strangers(ad, book);
        else
        {
            Deliver(book);
            // what the still has made since the last edition, less what went out to the doors, and to those with names
            _stock = Math.Max(0, Capacity * 12 * Step - book.Round - _sold.Count);
            Strangers(Year == 1886 ? ad : null, book);
            for (var i = 1; i < Step; i++) Strangers(null, book);
            if (Year == 1887) ByPost(ad, book);
        }
        // the barrow was stopped in the morning, and sent again by the afternoon
        if (Year > 1885 && D("grady").Remedy != null) S.News.Remove("grady_stopped");
        Bodies(book);
        if (S.Flags.Contains("milk")) S.GoodName = Math.Min(BestName, S.GoodName + 3);
        if (ad != null) S.Ads.Add(ad);
        Verdict();
        var mine = S.Deaths.Skip(deadBefore).Where(d => d.Of == "bottle").ToList();
        S.Talk += mine.Sum(d => d.Person != null ? 9 : 5);
        book.Other = _other;
        book.Gave = -S.Petty.Where(p => p.Month == S.Month && p.Cents < 0 && !p.Own).Sum(p => p.Cents);
        book.Had = S.Petty.Where(p => p.Month == S.Month && p.Cents > 0).Sum(p => p.Cents);
        if (mine.Count > 0) S.GoodName = Math.Min(BestName, Math.Max(0, S.GoodName - 6 * mine.Count));
        // an inquest is called when the ward is talking and there is a body to talk about
        if (mine.Count > 0 && (S.Talk >= 22 || mine.Any(d => d.Person != null)) && !S.Flags.Contains("inquest"))
        {
            S.Flags.Add("inquest");
            S.Evidence = S.Remedies.Where(r => r.Made && !r.Powder).Max(r => r.Opiate);
        }
        if (S.Remedies.Any(r => !r.Powder && r.Opiate >= 2)) S.Flags.Add("sold_opium");
        S.Talk = Math.Clamp(S.Talk * 0.9 - 0.5, 0, 100);
        S.Cash += book.Taken + book.Doors + book.Post - book.Stamps - book.Drugs - book.Rent - book.Space;
        if (S.Cash < 0)
        {
            // what the till can't meet goes on Mr. Tuttle's note
            S.Debt += (int)(-S.Cash * 1.15);
            S.Petty.Add(new Petty(S.Month, C.CastBy["tuttle"].Name, T("Lent you"), -S.Cash, true));
            S.Cash = 0;
            S.Flags.Add("short");
            var how = Year == 1885 ? "short" : "borrowed";
            if (!S.News.Contains(how)) S.News.Add(how);
        }
        book.CashEnd = S.Cash;
        S.Books.Add(book);
        Paper = Compose(ad, book, S.Deaths.Skip(deadBefore).ToList());
        S.Phase = Phase.Paper;
        return true;
    }

    /// <summary>The people nobody at the shop knows by name: whom the page brought, who came back, and what became of them.</summary>
    private void Strangers(Ad? ad, MonthBook book)
    {
        var made = S.Remedies.Where(r => r.Made && !r.Powder).ToList();
        var walk = 13 + S.GoodName / 5 - S.Talk / 14 + (S.Flags.Contains("wagon") ? 14 : 0) + (S.Flags.Contains("sign") ? 11 : 0);
        // everybody read the article, and came to see
        if (Year > 1885) walk += S.GoodName / 12 + (S.Flags.Contains("wrappers") ? 6 : 0) + (S.Flags.Contains("plate") ? 14 : 0) + (S.Flags.Contains("boards") ? 11 : 0) + (S.Month == First86 ? 9 : 3);
        var asked = made.Select(Asks).ToList();
        // the counter has a bottle for everybody who asks, until the round takes them
        var room = Year == 1885 ? 1 : Math.Min(1, _stock / Math.Max(1.0, asked.Sum(x => x.Stay + x.Fresh)));
        (double Stay, double Fresh, double Keep, string Audience) Asks(Remedy r)
        {
            var who = r.Id == "syrup" ? "mothers" : "everyone";
            var audience = ad != null && ad.Remedy == r.Id ? ad.Audience : who;
            var back = S.Pool.GetValueOrDefault(r.Id);
            var fresh = Math.Max(0, walk * (made.Count == 1 ? 1 : r.Id == "panacea" ? 0.6 : 0.6 / (made.Count - 1)));
            if (ad != null && ad.Remedy == r.Id) fresh += ad.Readers;
            var relief = Relief(audience, r);
            var habit = Math.Min(0.26, r.Habit * 0.055);
            var keep = Math.Min(0.92, 0.38 + Math.Min(0.26, relief * 0.055) + habit) - S.Talk / 380;
            // a cure that was promised and didn't come is not bought twice
            if (ad != null && ad.Remedy == r.Id && C.LineBy[ad.Claim].Bold >= 2 && relief < 3) keep -= 0.14;
            return (back * keep, fresh, keep, audience);
        }
        foreach (var (r, (stay, fresh, keep, audience)) in made.Zip(asked))
        {
            var buyers = _rng.Round((stay + fresh) * room);
            if (Year > 1885) _stock -= buyers = Math.Min(buyers, _stock);
            book.Turned += (int)Math.Round((stay + fresh) * (1 - room));
            book.Bottles += buyers;
            book.By[r.Id] = book.By.GetValueOrDefault(r.Id) + buyers;
            book.CameBack += (int)Math.Round(stay * room);
            if (ad != null && ad.Remedy == r.Id) book.FromNotice += ad.Readers;
            book.NewBuyers += (int)fresh;
            book.Taken += buyers * r.Price;
            book.Drugs += buyers * CostOf(r);
            // whoever is sent away may not come back
            S.Pool[r.Id] = (stay + fresh * Math.Max(0.1, keep - 0.12)) * (0.5 + 0.5 * room);
            // whatever the notice says, a small bottle goes to mothers
            Harm(r, Year > 1885 && r.Id == "syrup" ? "mothers" : audience, buyers, ad);
        }
    }

    /// <summary>Bottles that the still has made, and nobody has had yet.</summary>
    private int _stock;

    private void Harm(Remedy r, string audience, int buyers, Ad? ad)
    {
        if (r.Opiate < 1) return;
        var plain = ad != null && ad.Remedy == r.Id && ad.Claim == "honest_label";
        if (plain) S.Flags.Add("labelled");
        var per = (audience == "mothers" ? 0.0050 : audience is "nerves" or "cough" ? 0.0011 : 0.0007) * Math.Pow(r.Opiate, 1.35) * (S.Flags.Contains("labelled") && ad?.Claim != "safe_infant" ? 0.4 : 1);
        if (S.Flags.Contains("thursdays")) per *= 0.55;
        var n = Math.Min(4, _rng.Round(buyers * per));
        for (var i = 0; i < n; i++)
        {
            var infant = audience == "mothers" && _rng.Next() < 0.85;
            // nobody dies twice
            var all = C.Copy[(Year == 1885 ? "dead" : "dead86") + (infant ? ":infant" : ":grown")];
            var names = all.Where(x => S.Deaths.All(d => d.Name != x)).ToList();
            if (names.Count == 0) names = all;
            S.Deaths.Add(new Death(S.Month, null, names[_rng.Below(names.Count)], "bottle", audience));
            if (ad != null && ad.Remedy == r.Id) ad.Dead++;
        }
    }

    /// <summary>What the month's bottle did to each person who lasts.</summary>
    private void Bodies(MonthBook book)
    {
        foreach (var c in C.Cast)
        {
            if (!S.People.TryGetValue(c.Id, out var p) || !p.Alive || p.Gone) continue;
            var weak = c.Frame switch { "infant" => 3.0, "frail" => 1.6, _ => 1.0 };
            var bought = _sold.TryGetValue(c.Id, out var r);
            var opiate = bought ? r!.Opiate : 0;
            if (bought) { book.Taken += r!.Price; book.Drugs += CostOf(r); book.Bottles++; }
            var feeney = !bought && _toFeeney.Contains(c.Id);
            // Feeney's cordial is a strong one, and he doesn't ask who it is for
            if (feeney) { opiate = 3; p.Feeney++; }
            if (opiate > 0)
            {
                var dose = opiate * weak / (1 + p.Tolerance * 0.28);
                p.Harm += dose > 13 ? 4 : dose > 8 ? 3 : dose > 4 ? 2 : dose > 2 ? 1 : 0;
                p.Tolerance += opiate / 2;
                p.Habit += (bought ? r!.Habit : 4) * 0.5;
            }
            else
            {
                p.Harm = Math.Max(0, p.Harm - 1);
                p.Tolerance *= 0.45;
                p.Habit = Math.Max(0, p.Habit - 2) + (bought ? r!.Habit * 0.4 : 0);
            }
            if (bought || feeney)
            {
                // only the same bottle can have been changed
                p.Weaker = bought && p.LastRemedy == r!.Id && p.Habit >= 2 && opiate < p.LastOpiate - 0.9;
                p.LastOpiate = opiate;
                p.LastSold = bought ? S.Month : p.LastSold;
                p.LastRemedy = bought ? r!.Id : "feeney";
                if (bought) { p.Bottles++; if (opiate >= 1) p.Strong++; }
            }
            if (p.Harm >= p.Limit) Die(c.Id, feeney ? "feeney" : "bottle");
        }
        Illness();
        _sold.Clear();
        _toFeeney.Clear();
    }

    /// <summary>What would have happened without a shop on the corner.</summary>
    private void Illness()
    {
        if (Year > 1885) return;
        var t = P("thomas");
        // the summer complaint: a child weak from the bottle, or on unboiled milk, does badly in July
        if (S.Month == 7 && t.Alive && !S.Flags.Contains("boiled") && t.Harm >= 2) Die("thomas", "bottle");
        var m = P("marino");
        if (m.Alive && !m.Gone && !S.Flags.Contains("country") && S.Month >= 11) Die("marino", "illness");
    }

    private void Die(string id, string of)
    {
        var p = P(id);
        if (!p.Alive) return;
        p.Alive = false;
        p.DiedMonth = S.Month;
        p.DiedOf = of;
        var c = C.CastBy[id];
        S.Deaths.Add(new Death(S.Month, id, c.Notice, of, c.Audience));
    }

    private void Verdict()
    {
        if (_verdict == null) return;
        S.Flags.Remove("inquest");
        // the jury has the bottle that did it, not the one on the shelf now
        var strong = S.Evidence;
        var named = _verdict switch { "truth" => strong >= 3, "silent" => (strong >= 2 || S.Talk >= 40) && !S.Flags.Contains("lawyer"), _ => false };
        S.News.Add(_verdict == "fee" ? "verdict_bought" : named ? _verdict == "truth" ? "verdict_truth" : "verdict_named" : "verdict_clear");
        S.Flags.Add(_verdict == "fee" ? "paid_coroner" : named ? "named" : "cleared");
        S.Talk += _verdict == "fee" ? 2 : named ? _verdict == "truth" ? 10 : 18 : -6;
        if (named) S.GoodName = Math.Max(0, S.GoodName - (_verdict == "truth" ? 2 : 8));
        _verdict = null;
    }

    /// <summary>Folds the paper away: the next month begins, or the year is over.</summary>
    public bool Turn()
    {
        if (S.Phase != Phase.Paper) return false;
        Log("turn");
        S.News.Clear();
        _other = 0;
        _paid = 0;
        if (S.Month == LastMonth) { S.Phase = Phase.Reckoning; Article = Judge(); return true; }
        if (S.Month == Last86) { S.Phase = Phase.Reckoning; JudgeRound(); return true; }
        if (S.Month == Last87) { S.Phase = Phase.Reckoning; JudgePost(); return true; }
        S.Month += Step;
        S.Looked = 0;
        if (S.Month >= 3) Slot("syrup");
        if (S.Month >= 6) Slot("bitters");
        NewLines();
        S.Phase = Phase.Counter;
        Callers();
        if (S.Queue.Count == 0) { if (Year == 1887) ToTheSack(); else S.Phase = AfterCounter; }
        return true;
    }

    // ---------- the page ----------

    private Edition Compose(Ad? ad, MonthBook book, List<Death> dead)
    {
        var e = new Edition { Month = S.Month, Date = PaperDate, Yours = ad };
        // a story that has been printed is told another way the next time
        // and when there is no other way to tell it, it isn't news
        NewsDef? Vary(string id)
        {
            var times = S.Told.TryGetValue(id, out var was) ? was.Times : 0;
            S.Told[id] = (times + 1, S.Month);
            return C.NewsBy.GetValueOrDefault(times == 0 ? id : $"{id}_{times + 1}");
        }
        var stories = S.News.Select(Vary).OfType<NewsDef>().ToList();
        void Add(string id) { if (Vary(id) is { } s) stories.Add(s); }
        foreach (var d in dead.Where(d => d.Person != null))
            stories.Add(C.NewsBy.TryGetValue($"death_{d.Person}_{d.Of}", out var own) ? own : C.NewsBy["death_any"]);
        var strangers = dead.Where(d => d.Person == null).ToList();
        if (strangers.Count > 0) Add(strangers.All(Infant) ? strangers.Count >= 2 ? "dead_infants" : "dead_infant" : strangers.Count > 1 ? "dead_some" : "dead_one");
        if (Year < 1887 && ad != null && ad.Readers >= 24 && !(S.Told.TryGetValue($"crowd_{ad.Audience}", out var lately) && S.Month - lately.Month < 3)) Add($"crowd_{ad.Audience}");
        if (Year > 1885 || stories.Count == 0 || stories.Max(s => s.Weight) < 20) stories.Add(C.NewsBy[$"month_{S.Month}"]);
        // from 1886 an edition's dead, and its crowds, are those of two months
        string Span(NewsDef s, string t) => Step == 2 && (s.Id.StartsWith("dead_", StringComparison.Ordinal) || s.Id.StartsWith("crowd_", StringComparison.Ordinal)) ? t.Replace(T("IN ONE MONTH"), T("IN TWO MONTHS")).Replace(T("this month"), T("these two months")) : t;
        string Tell(NewsDef s, string t) => Fill(Span(s, t), Remedy(ad?.Remedy ?? "panacea")).Replace("{n}", Count(strangers.Count)).Replace("{N}", Cap(Count(strangers.Count))).Replace("{readers}", Count(ad?.Readers ?? 0)).Replace("{headline}", ad == null ? "" : LineText(C.LineBy[ad.Headline]));
        var order = stories.OrderByDescending(s => s.Weight).ToList();
        e.Head = Tell(order[0], order[0].Head);
        e.Deck = Tell(order[0], order[0].Deck);
        e.Body = Tell(order[0], order[0].Body);
        e.Cut = order[0].Cut;
        foreach (var s in order.Skip(1).Take(3)) e.Items.Add(new Item(Tell(s, s.Head), Tell(s, s.Body)));
        // everybody of this edition, and whoever was entered while the counter was open
        e.Dead.AddRange(S.Deaths.Where(d => d.Month == S.Month).Select(d => d.Name + (d.Of == "bottle" ? C.Copy["dead:by"][_rng.Below(C.Copy["dead:by"].Count)] : d.Of == "feeney" ? C.Copy["dead:feeney"][0] : C.Copy["dead:ill"][0])));
        e.Feeney = Monthly("feeney");
        e.City = Monthly("city");
        // (never more than three lines: there is no room for a fourth under the sheet)
        var paid = _paid > 0 ? F($"Paid Mr. Tuttle {Money(_paid)}. ") : "";
        // whatever changed hands for something other than a bottle, so that the sum comes out
        var hand = book.Gave > 0 && book.Had > 0 ? F($" Besides that, {Money(book.Gave)} went out by hand, and {Money(book.Had)} came in.") : book.Gave > 0 ? F($" Besides that, {Money(book.Gave)} went out by hand.") : book.Had > 0 ? F($" Besides that, {Money(book.Had)} came in by hand.") : "";
        if (Year == 1887)
        {
            e.Till.Add(F($"Over the counter, {book.Bottles:#,0}. ") + (book.Round > 0 ? F($"By the barrow, {book.Round / 12:#,0} dozen. ") : "") + F($"By post, {book.Letters:#,0} letters, and {book.Boxes:#,0} boxes out."));
            e.Till.Add(F($"Took {Money(book.Taken + book.Post + book.Doors)}; paid out {Money(book.Drugs + book.Rent + book.Space + book.Stamps)}.") + hand + (book.Silent > 0 ? F($" {Cap(Count(book.Silent))} {(book.Silent == 1 ? "envelope has" : "envelopes have")} been sent back.") : ""));
        }
        else
        {
            e.Till.Add(F($"{Cap(Count(book.Bottles))} bottle{(book.Bottles == 1 ? "" : "s")} sold. Took {Money(book.Taken)}; paid out {Money(book.Drugs + book.Rent + book.Space)}.") + hand);
            if (book.Round > 0) e.Till.Add(F($"{Cap(Count(book.Round / 12))} dozen went out to {Count(_went)} door{(_went == 1 ? "" : "s")}, and {Money(book.Doors)} came back.") + (S.Due > 0 ? F($" {Money(S.Due)} is promised.") : ""));
            else if (book.Doors > 0) e.Till.Add(F($"Harcourt’s paid what was owing, {Money(book.Doors)}."));
        }
        if (Year == 1885 && _paid > 0) e.Till.Add(paid.Trim());
        e.Till.Add((Year == 1885 ? "" : paid) + F($"In the till, {Money(S.Cash)}. ") + (S.PutBy > 0 && !GoalDone ? F($"Put by, {Money(S.PutBy)}. ") : "") + (S.Debt > 0 ? Year == 1885 ? F($"Owed to Mr. Tuttle by Christmas Eve, {Money(S.Debt)}.") : F($"Owed to Mr. Tuttle, {Money(S.Debt)}.") : T("Nothing owed to anyone.")));
        return e;
    }

    /// <summary>The standing matter of a month: Feeney's notice, the city's paragraph, the personals.</summary>
    public string Monthly(string kind)
    {
        if (Year == 1885) return C.Copy[kind][S.Month - 1];
        if (Year == 1887) return kind == "feeney" ? First("feeney87:" + S.Month) : C.Copy[kind + "87"][(S.Month - First87) / 3];
        // what Mr. Feeney has to say depends on whether he is open, and on whose bottle it is
        if (kind == "feeney" && S.Flags.Contains("f_no")) return C.Copy["feeney86:shut"][S.Month == Last86 ? 1 : 0];
        if (kind == "feeney" && D("feeney").Editions > 0) return C.Copy["feeney86:yours"][S.Month == Last86 ? 1 : 0];
        return C.Copy[kind + "86"][(S.Month - First86) / 2];
    }

    private static readonly string[] Words = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen" };
    private static readonly string[] Tens = { "", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };
    public static string Count(int n) => !IsEnglish ? Lang.Count(n) : n < 0 ? n.ToString(Inv) : n < 20 ? Words[n] : n < 100 ? Tens[n / 10] + (n % 10 > 0 ? "-" + Words[n % 10] : "") : n < 1000 ? Words[n / 100] + " hundred" + (n % 100 > 0 ? " and " + Count(n % 100) : "") : n.ToString("#,0", Inv);
    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
