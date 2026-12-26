using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>An advertisement on the copy desk.</summary>
public sealed record Copy(string Remedy, string Headline, string Claim, string? Quote, int Size);

/// <summary>What the copy desk can say of an advertisement before it is printed.</summary>
public sealed record Reading(string Audience, bool Lie, bool QuoteLie, double Belief, int Worn, string Says, string Truth);

/// <remarks>Mine, if it came of something that the player did.</remarks>
public sealed record Item(string Head, string Body, bool Mine = false);

/// <summary>A front page: what the month came to.</summary>
public sealed class Edition
{
    public required int Month { get; init; }
    public required string Date { get; init; }
    public string Head { get; set; } = "";
    public string Deck { get; set; } = "";
    public string Body { get; set; } = "";
    /// <summary>The picture: a cut by name, or "stage:" and one of <see cref="Scenery"/>. None leads the page twice in a year.</summary>
    public string? Cut { get; set; }
    /// <summary>What there is of the shop's own scenery, to be printed as a picture.</summary>
    public static readonly string[] Scenery = { "door", "stove", "till", "cradle", "beds", "press", "window", "lamp", "still" };
    /// <summary>Whether what leads the page came of something that the player did.</summary>
    public bool Mine { get; set; }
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
        else if (S.Talk >= DisbelievedAt) says = C.Copy["reads:talk"][0];
        else if (Uses(k.Id) >= 4) says += Space + C.Copy["reads:known"][0];
        var r = Remedy(c.Remedy)!;
        var truth = lie ? Untrue(k, r) && (k.Aside.Length > 0 || !Untrue(h, r)) ? k.Aside : h.Aside : quoteLie ? Amiss(C.LineBy[c.Quote!]) : "";
        return new Reading(audience, lie, quoteLie, belief, worn, Fill(says), Fill(truth));
    }

    /// <summary>The figures behind <see cref="Read"/>.</summary>
    public (string Audience, bool Lie, bool QuoteLie, double Belief, int Worn) Weigh(Copy c)
    {
        var (audience, lie, quoteLie, belief, worn, _) = Weigh(Remedy(c.Remedy)!, C.LineBy[c.Headline], C.LineBy[c.Claim], c.Quote == null ? null : C.LineBy[c.Quote]);
        return (audience, lie, quoteLie, belief, worn);
    }

    /// <summary>The same, of whatever there is in the frame so far; and what each part of it did, in hundredths.</summary>
    private (string Audience, bool Lie, bool QuoteLie, double Belief, int Worn, List<(string What, double By)> Why) Weigh(Remedy r, LineDef? h, LineDef? k, LineDef? q)
    {
        var why = new List<(string, double)>();
        var audience = h == null || h.Audience == "" ? "everyone" : h.Audience;
        var lie = h != null && Untrue(h, r) || k != null && Untrue(k, r);
        // words put in the mouth of somebody who has died of it, or never said it of this bottle
        var quoteLie = q != null && (LieOf(q, r) || Past(q) || Year > 1885 && q.Id == "q_number" && (Value("babies") > 0 || Value("lost.grady") > 0));
        int hs = h == null ? 0 : Uses(h.Id), ks = k == null ? 0 : Uses(k.Id);
        var belief = 0.62 + 0.11 * (k?.Bold ?? 0) + 0.05 * (h?.Bold ?? 0);
        why.Add(("bold", 100 * (belief - 0.62)));
        void Now(string what, double to) { why.Add((what, 100 * (to - belief))); belief = to; }
        if (q != null) Now("quote", belief + (q.Audience == audience ? 0.24 : 0.14) * Math.Pow(0.45, Uses(q.Id)));
        var worn = hs * 2 + ks;
        Now("worn", belief * (Math.Pow(0.80, hs) * Math.Pow(0.90, ks)));
        // the last page's audience has heard from you lately
        if (S.Ads.LastOrDefault() is { } was && was.Audience == audience && was.Month == S.Month - Step) Now("lately", belief * 0.85);
        // forty states away nobody has heard the talk, or the good of you either
        if (Year < 1887)
        {
            var ward = belief * (1 - S.Talk / 160 + S.GoodName / (Hard ? NameBelief : 400));
            why.Add(("talk", -100 * belief * S.Talk / 160));
            why.Add(("name", 100 * belief * S.GoodName / (Hard ? NameBelief : 400)));
            belief = ward;
            // a shop that's told the truth lately is believed
            if (Rules > 1 && !lie && !quoteLie && Run > 0) Now("run", belief * (1 + 0.04 * Math.Min(3, Run)));
            // and one that isn't so reads better, always: by about a third, with whatever else there is to say for it
            if (Rules > 1 && (lie || quoteLie)) Now("lie", belief * Louder);
        }
        return (audience, lie, quoteLie, belief, worn, why);
    }

    /// <summary>What the till will stretch to. The smallest is always to be had, and settled out of the month's trade.</summary>
    public bool CanAfford(int size) => size == 0 || S.Cash >= SizesNow[size].Cents;

    /// <summary>How many a notice would bring, on the average: letters, in 1887.</summary>
    internal double Crowd(int size, double belief, string audience) => SizesNow[size].Reach * belief * Season(audience) * (Year == 1887 && S.Flags.Contains("plates") ? 1.5 : 1);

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
            ad = new Ad { Month = S.Month, Remedy = r.Id, RemedyName = r.Name, Headline = c.Headline, Claim = c.Claim, Quote = c.Quote, Size = c.Size, Audience = read.Audience, Lie = read.Lie, QuoteLie = read.QuoteLie, Opiate = r.Opiate, Eased = r.Sum(d => d.Cough) >= 2, Guess = Guess(Crowd(c.Size, read.Belief, read.Audience)) };
            ad.Readers = _rng.Round(Crowd(c.Size, read.Belief, read.Audience));
            book.Space = SizesNow[c.Size].Cents;
            Talk(S.Talk + Said(C.LineBy[c.Claim].Bold), F($"In print: {LineText(C.LineBy[c.Claim])}"));
        }
        book.PassingWhy = Sent();
        var deadBefore = S.Deaths.Count;
        if (S.Flags.Remove("lodger_dead")) S.Deaths.Add(new Death(S.Month, null, T("A lodger, second floor back, of Bayard street"), "bottle", "everyone"));
        if (Year == 1885) { Strangers(ad, book); Orders(); }
        else
        {
            Deliver(book);
            // what the still has made since the last edition, less what went out to the doors, and to those with names
            _stock = Math.Max(0, Capacity * 12 * Step - book.Round - (Rules > 1 ? _handed.Count : _sold.Count));
            Strangers(Year == 1886 ? ad : null, book);
            for (var i = 1; i < Step; i++) Strangers(null, book);
            if (Year == 1887) ByPost(ad, book);
        }
        // the barrow was stopped in the morning, and sent again by the afternoon
        if (Year > 1885 && D("grady").Remedy != null) S.News.Remove("grady_stopped");
        Bodies(book);
        book.Right = RightToday;
        if (S.Flags.Contains("milk")) Name(Math.Min(BestName, S.GoodName + 3), T("The milk at the door"));
        if (ad != null) S.Ads.Add(ad);
        Verdict();
        // whoever has it every month is heavy-eyed by the second of them, and it's remarked on
        if (Rules > 1 && S.People.Values.Where(p => p.Alive && !p.Gone && p.Id != "stranger" && p.Harm >= 1 && p.LastSold == S.Month && p.LastOpiate >= 1).OrderByDescending(p => p.Harm).ToList() is { Count: > 0 } eyed)
            Talk(S.Talk + Math.Min(2, eyed.Count), F($"They’ve seen {Plain(eyed[0].Id)}"));
        var mine = S.Deaths.Skip(deadBefore).Where(d => d.Of == "bottle").ToList();
        Talk(S.Talk + mine.Sum(d => d.Person != null ? 9 : 5), F($"The dead: {mine.Count}"));
        book.Other = _other;
        book.Gave = -S.Petty.Where(p => p.Month == S.Month && p.Cents < 0 && !p.Own).Sum(p => p.Cents);
        book.Had = S.Petty.Where(p => p.Month == S.Month && p.Cents > 0).Sum(p => p.Cents);
        if (mine.Count > 0) Name(Math.Min(BestName, Math.Max(0, S.GoodName - 6 * mine.Count)), F($"The dead: {mine.Count}"));
        // an inquest is called when the ward is talking and there is a body to talk about
        if (mine.Count > 0 && (S.Talk >= CoronerAt || mine.Any(d => d.Person != null)) && !S.Flags.Contains("inquest"))
        {
            S.Flags.Add("inquest");
            S.Evidence = S.Remedies.Where(r => r.Made && !r.Powder).Max(r => r.Opiate);
            // or the one that was handed to them, if it has been watered since
            if (Rules > 1) S.Evidence = Math.Max(S.Evidence, mine.Where(d => d.Person != null).Select(d => P(d.Person!).LastOpiate).DefaultIfEmpty(0).Max());
        }
        if (S.Remedies.Any(r => !r.Powder && r.Opiate >= 2)) S.Flags.Add("sold_opium");
        Talk(Rules == 1 ? Math.Clamp(S.Talk * 0.9 - 0.5, 0, 100) : Math.Floor(S.Talk * 0.9), T("They find something else to talk about"));
        // the dead are held against a shop, but not for ever
        var gone = S.Deaths.Count(d => d.Of == "bottle");
        (S.Best, S.BestDead) = (gone > S.BestDead ? BestWith(gone) : Math.Min(100, S.Best + Forgiven * Step), gone);
        // and a good name's forgotten as fast as a bad one, if nothing's done to keep it up
        if (Rules > 1) Name(Math.Floor(S.GoodName * (1 - Forgotten) + 1e-9), T("People forget"));
        // (what was sold to somebody with a name has been in it since it was)
        Till(book.Taken - S.TakenToday, T("Over the counter"));
        S.TakenToday = 0;
        Till(book.Doors, T("The doors"));
        Till(book.Post, T("The post"));
        Till(-book.Stamps, T("Stamps"));
        Till(-book.Drugs, T("The bottles, filled"));
        Till(-book.Rent, T("The rent, and the boy"));
        Till(-book.Space, T("The notice"));
        if (S.Cash < 0)
        {
            // what the till can't meet goes on Mr. Tuttle's note
            Owe((int)(-S.Cash * BorrowAt), T("Lent you"));
            S.Noted += (int)(-S.Cash * BorrowAt);
            S.Petty.Add(new Petty(S.Month, C.CastBy["tuttle"].Name, T("Lent you"), -S.Cash, true));
            Till(-S.Cash, F($"{Plain("tuttle")} lent it"));
            S.Flags.Add("short");
            var how = Year == 1885 ? "short" : "borrowed";
            if (!S.News.Contains(how)) S.News.Add(how);
        }
        book.CashEnd = S.Cash;
        S.Books.Add(book);
        Paper = Compose(ad, book, S.Deaths.Skip(deadBefore).ToList());
        S.Phase = Phase.Paper;
        book.NameEnd = S.GoodName;
        book.TalkEnd = S.Talk;
        book.RegularsEnd = Regulars;
        book.DeadEnd = S.Deaths.Count(d => d.Of == "bottle");
        book.DebtEnd = S.Debt;
        book.PutByEnd = S.PutBy;
        book.PettyEnd = S.Petty.Count;
        var bars = Bars();
        book.Goal = bars[^1];
        book.Filled = bars.Count > 1 ? bars[^2] : null;
        return true;
    }

    /// <summary>What's said of a promise, by how large it is. (Every figure on the strip is a whole one, so that a ticket, the slip and the strip are the same.)</summary>
    private double Said(int bold) => Rules == 1 ? bold * 0.8 : Math.Round(bold * 0.8, MidpointRounding.AwayFromZero);

    /// <summary>What a cent that Mr. Tuttle has had to lend is written down as.</summary>
    public const double BorrowAt = 1.15;

    /// <summary>A notice, as far as whoever reads it is concerned.</summary>
    private readonly record struct Notice(string Remedy, string Audience, double Readers, int Bold);

    /// <summary>Who comes in at the door in a month without having been sent by anything.</summary>
    private double Walk(IReadOnlyCollection<Remedy> shelf)
    {
        var walk = (Hard ? Street : 13) + S.GoodName / (Hard ? NameDoor : 5) - S.Talk / 14 + (S.Flags.Contains("wagon") ? 14 : 0) + (S.Flags.Contains("sign") ? 11 : 0);
        walk += _bills + Haviland(shelf);
        // everybody read the article, and came to see
        if (Year > 1885) walk += S.GoodName / (Rules == 1 ? 12 : Read86) + (S.Flags.Contains("wrappers") ? 6 : 0) + (S.Flags.Contains("plate") ? 14 : 0) + (S.Flags.Contains("boards") ? 11 : 0) + (S.Month == First86 ? 9 : 3);
        return walk;
    }

    /// <summary>How many Miss Haviland sends round in a month, once she has said that she would. She tests them: it's while there's no opium on the shelf, and no coca.</summary>
    public const int HavilandSends = 4;
    private int Haviland(IEnumerable<Remedy> shelf) => S.Flags.Contains("haviland_friend") ? WouldSend(shelf) : 0;
    private int WouldSend(IEnumerable<Remedy> shelf) => Rules > 1 && Here("haviland") && shelf.All(r => r.Powder || !r.Narcotic) ? HavilandSends : 0;

    /// <summary>What brings in the most of whoever's passing, over and above the street.</summary>
    private string Sent()
    {
        double name = S.GoodName / (Hard ? NameDoor : 5) + (Year > 1885 ? S.GoodName / (Rules == 1 ? 12 : Read86) : 0);
        var all = new List<(double N, Func<string, string> Say)>
        {
            (name, n => F($"{n} for your good name")), (_bills > 0 ? _bills : 0, n => F($"{n} for the bills")),
            (S.Flags.Contains("wagon") ? 14 : 0, n => F($"{n} for the wagon")), (S.Flags.Contains("sign") ? 11 : 0, n => F($"{n} for the sign")),
            (Year > 1885 && S.Flags.Contains("plate") ? 14 : 0, n => F($"{n} for the window")), (Year > 1885 && S.Flags.Contains("boards") ? 11 : 0, n => F($"{n} for the men in boards")),
            (Year > 1885 && S.Flags.Contains("wrappers") ? 6 : 0, n => F($"{n} for the wrappers")), (S.Month == First86 ? 9 : 0, n => F($"{n} for the article in the Gazette")),
        };
        var (most, say) = all.MaxBy(x => x.N);
        var first = most < 1.5 ? "" : say(Count((int)Math.Round(most * Step)));
        // she said that she'd send people, and it's only right to say that she did
        var she = Haviland(S.Remedies);
        if (she == 0) return first;
        var hers = F($"{Count(she * Step)} that Miss Haviland sent");
        return first.Length == 0 ? hers : F($"{first}, and {hers}");
    }

    /// <summary>Who will ask for a bottle: of those who've had it before, and of those who haven't; and how likely they are to come again.</summary>
    private (double Stay, double Fresh, double Keep, string Audience) Asks(Remedy r, int shelf, double walk, double back, Notice? ad)
    {
        var mine = ad is { } a && a.Remedy == r.Id;
        var audience = mine ? ad!.Value.Audience : r.Id == "syrup" ? "mothers" : "everyone";
        var fresh = Math.Max(0, walk * (shelf == 1 ? 1 : r.Id == "panacea" ? 0.6 : 0.6 / (shelf - 1)));
        if (mine) fresh += ad!.Value.Readers;
        var keep = Keeps(r, audience);
        // a cure that was promised and didn't come is not bought twice
        if (mine && ad!.Value.Bold >= 2 && Relief(audience, r) < 3) keep -= 0.14;
        return (back * keep, fresh, keep, audience);
    }

    /// <summary>How likely somebody is to come again for a bottle, if the talk doesn't stop them.</summary>
    private double Keeps(Remedy r, string audience) => !Hard ? Math.Min(0.92, 0.38 + Math.Min(0.26, Relief(audience, r) * 0.055) + Math.Min(0.26, r.Habit * 0.055)) - S.Talk / 380
        : Math.Min(0.92, ComeAnyway + Helped(r, audience) + Hooked(r)) - S.Talk / 380;

    /// <summary>
    /// 1885, by the rules of the second beta: what brings people back. Some come again whatever it was; some because it did
    /// something, but a good many of those get well of it, and don't need any more; and the rest because they can't leave it
    /// off, and nobody gets well of that. It was measured with two who play as well as a person does: the kind one has what
    /// Mr. Tuttle's owed by the end of September or October, and very little over; the other, with one pour in it, by April or May.
    /// </summary>
    private const double ComeAnyway = 0.33, HelpedBy = 0.055, HelpedMost = 0.26, Cured = 0.70, HookedBy = 0.05, HookedMost = 0.24;
    /// <summary>Who's in the street anyway; and how much of a good name brings one more in at the door, or has a notice believed.</summary>
    private const double Street = 23.6;
    public const int NameDoor = 40, NameBelief = 3000;
    /// <summary>What's forgotten of a good name between one book and the next, if nothing's done to keep it up; and what it brings in, from 1886, when everybody has read about it.</summary>
    public const double Forgotten = 0.10;
    private const double Read86 = 3;
    /// <summary>
    /// How much better a thing is believed for its not being so. It's what makes the best notice that isn't so bring about a
    /// third more than the best that is, in every month of 1885, whoever has been printing: in winter there are more large
    /// promises to be had, and they need less help.
    /// </summary>
    private double Louder => Year > 1885 ? 1.2 : S.Month switch { <= 3 => 1.05, >= 11 => 1.1, _ => 1.3 };
    private bool Hard => Rules > 1 && Year == 1885;
    private double Helped(Remedy r, string audience) => !Hard ? Math.Min(0.26, Relief(audience, r) * 0.055) : Math.Min(HelpedMost, Relief(audience, r) * HelpedBy) * (r.Narcotic ? 1 : 1 - Cured);
    private double Hooked(Remedy r) => !Hard ? Math.Min(0.26, r.Habit * 0.055) : Math.Min(HookedMost, r.Habit * HookedBy);

    /// <summary>The people nobody at the shop knows by name: whom the page brought, who came back, and what became of them.</summary>
    private void Strangers(Ad? ad, MonthBook book)
    {
        var made = S.Remedies.Where(r => r.Made && !r.Powder).ToList();
        var walk = Walk(made);
        Notice? notice = ad == null ? null : new(ad.Remedy, ad.Audience, ad.Readers, C.LineBy[ad.Claim].Bold);
        var asked = made.Select(r => Asks(r, made.Count, walk, S.Pool.GetValueOrDefault(r.Id), notice)).ToList();
        // the counter has a bottle for everybody who asks, until the round takes them
        var room = Year == 1885 ? 1 : Math.Min(1, _stock / Math.Max(1.0, asked.Sum(x => x.Stay + x.Fresh)));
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
            var pool = (stay + fresh * Math.Max(0.1, keep - 0.12)) * (0.5 + 0.5 * room);
            Regular(r, pool, stay, fresh, keep, audience, ad != null && ad.Remedy == r.Id && C.LineBy[ad.Claim].Bold >= 2, ad is { Lie: false });
            S.Pool[r.Id] = pool;
            // whatever the notice says, a small bottle goes to mothers
            Harm(r, Year > 1885 && r.Id == "syrup" ? "mothers" : audience, buyers, ad);
        }
    }

    /// <summary>What was in each bottle the last time that it was sold over the counter.</summary>
    private readonly Dictionary<string, double> _was = new();

    /// <summary>Why there are more, or fewer, who come back: the parts of it add up to the whole.</summary>
    private void Regular(Remedy r, double pool, double stay, double fresh, double keep, string audience, bool cure, bool so)
    {
        var back = S.Pool.GetValueOrDefault(r.Id);
        double relief = Relief(audience, r), habit = Hooked(r), talk = back * S.Talk / 380, promised = cure && relief < 3 ? back * 0.14 : 0;
        var weaker = _was.TryGetValue(r.Id, out var had) && r.Opiate < had - 0.9;
        _was[r.Id] = r.Opiate;
        Note(Stat.Regulars, r.Id, -talk, T("What’s said of the shop"));
        Note(Stat.Regulars, r.Id, -promised, so ? T("They’d been led to expect more") : T("They were promised a cure"));
        // a bottle that does somebody good has done itself out of a customer
        var well = Hard && !r.Narcotic ? back * Math.Min(HelpedMost, relief * HelpedBy) * Cured : 0;
        Note(Stat.Regulars, r.Id, -well, T("They’re well, and don’t need it"));
        Note(Stat.Regulars, r.Id, stay - back + talk + promised + well, weaker ? T("It isn’t what it was, and they noticed") : T("Didn’t come again"));
        var come = fresh * Math.Max(0.1, keep - 0.12);
        Note(Stat.Regulars, r.Id, come, cure && relief < 3 ? T("A few of the new ones will be back") : habit > 0.08 && habit >= Helped(r, audience) ? T("They can’t leave it off") : relief >= 3 ? T("It did something for them") : T("A few of the new ones will be back"));
        Note(Stat.Regulars, r.Id, pool - stay - come, T("Sent away with nothing"));
    }

    /// <summary>People who come back for it, and whom nobody at the shop knows by name.</summary>
    public int Regulars => (int)Math.Round(S.Pool.Values.Sum());

    /// <summary>Bottles that the still has made, and nobody has had yet.</summary>
    private int _stock;

    /// <summary>How many die of each bottle, on the average, of those that go to people nobody at the shop knows.</summary>
    private double Per(Remedy r, string audience, bool labelled)
    {
        if (r.Opiate < 1) return 0;
        var per = (audience == "mothers" ? 0.0050 : audience is "nerves" or "cough" ? 0.0011 : 0.0007) * Math.Pow(r.Opiate, 1.35) * (labelled ? 0.4 : 1);
        if (S.Flags.Contains("thursdays")) per *= 0.55;
        return per;
    }

    private void Harm(Remedy r, string audience, int buyers, Ad? ad)
    {
        if (r.Opiate < 1) return;
        var plain = ad != null && ad.Remedy == r.Id && ad.Claim == "honest_label";
        if (plain) S.Flags.Add("labelled");
        var n = Math.Min(4, _rng.Round(buyers * Per(r, audience, S.Flags.Contains("labelled") && ad?.Claim != "safe_infant")));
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
        void Count1(Handed h) { book.Taken += h.Price; book.Drugs += h.Cost; book.Bottles++; book.Named++; }
        // everything that went over the counter, whoever it was to
        if (Rules > 1) _handed.ForEach(Count1);
        foreach (var c in C.Cast)
        {
            if (!S.People.TryGetValue(c.Id, out var p) || !p.Alive || p.Gone) continue;
            // a stranger is somebody else each time
            if (Rules > 1 && c.Id == "stranger") continue;
            var bought = _sold.TryGetValue(c.Id, out var r);
            // (in the first beta it was whatever was in the jar by the month's end)
            if (bought && Rules == 1) { var now = Remedy(r!.Remedy)!; r = new Handed(now.Id, now.Opiate, now.Habit, now.Price, CostOf(now)); }
            var opiate = bought ? r!.Opiate : 0;
            if (bought && Rules == 1) Count1(r!);
            var why = bought ? F($"The {Short(Remedy(r!.Remedy)!)}") : _toFeeney.Contains(c.Id) ? T("Feeney’s") : T("A month without");
            var feeney = !bought && _toFeeney.Contains(c.Id);
            // Feeney's cordial is a strong one, and he doesn't ask who it is for
            if (feeney) { opiate = 3; p.Feeney++; }
            if (opiate > 0)
            {
                Harm(c.Id, p.Harm + Down(c.Id, opiate), why);
                p.Tolerance += opiate / 2;
                Habit(c.Id, p.Habit + (bought ? r!.Habit : 4) * 0.5, why);
            }
            else
            {
                Harm(c.Id, Math.Max(0, p.Harm - 1), why);
                p.Tolerance *= 0.45;
                Habit(c.Id, Math.Max(0, p.Habit - 2) + (bought ? r!.Habit * 0.4 : 0), why);
            }
            if (bought || feeney)
            {
                // only the same bottle can have been changed
                p.Weaker = bought && p.LastRemedy == r!.Remedy && p.Habit >= 2 && opiate < p.LastOpiate - 0.9;
                p.LastOpiate = opiate;
                p.LastSold = bought ? S.Month : p.LastSold;
                p.LastRemedy = bought ? r!.Remedy : "feeney";
                if (bought) { p.Bottles++; if (opiate >= 1) p.Strong++; }
            }
            if (p.Harm >= p.Limit) Die(c.Id, feeney ? "feeney" : "bottle");
        }
        Illness();
        _sold.Clear();
        _handed.Clear();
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
        var named = _verdict switch { "truth" => strong >= 3, "silent" => (strong >= 2 || S.Talk >= JuryAt) && !S.Flags.Contains("lawyer"), _ => false };
        S.News.Add(_verdict == "fee" ? "verdict_bought" : named ? _verdict == "truth" ? "verdict_truth" : "verdict_named" : Rules > 1 && _verdict == "truth" ? "verdict_told" : "verdict_clear");
        S.Flags.Add(_verdict == "fee" ? "paid_coroner" : named ? "named" : "cleared");
        Talk(S.Talk + (_verdict == "fee" ? 2 : named ? _verdict == "truth" ? 10 : 18 : -6), _verdict == "fee" ? T("What the coroner had") : T("The verdict"));
        if (named) Name(Math.Max(0, S.GoodName - (_verdict == "truth" ? 2 : 8)), T("The verdict"));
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
        Morning();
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
            var told = times == 0 ? id : $"{id}_{times + 1}";
            // (a crowd that has been sold nothing with opium in it isn't a quiet one)
            return id.StartsWith("crowd_", StringComparison.Ordinal) && ad is { Opiate: < 0.1 } && C.NewsBy.TryGetValue(told + "_plain", out var plain) ? plain : C.NewsBy.GetValueOrDefault(told);
        }
        var stories = S.News.Select(Vary).OfType<NewsDef>().ToList();
        // whatever isn't only the month's news, or somebody else's bottle, came of the shop
        static bool Mine(NewsDef s) => !s.Id.StartsWith("month_", StringComparison.Ordinal) && !s.Id.EndsWith("_feeney", StringComparison.Ordinal) && !s.Id.EndsWith("_illness", StringComparison.Ordinal);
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
        e.Mine = Mine(order[0]);
        e.Cut = Picture(order[0]);
        S.Leads.Add((S.Month, e.Cut));
        foreach (var s in order.Skip(1).Take(3)) e.Items.Add(new Item(Tell(s, s.Head), Tell(s, s.Body), Mine(s)));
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

    /// <summary>What else would do for a picture, by what sort of story it is; the last of them does for anything.</summary>
    private static readonly (string Story, string[] Cuts)[] Pictures =
    {
        ("dead_infant", ["stage:cradle", "wc_gravestone", "wc_mother_b", "wc_policeman", "stage:lamp"]),
        ("death_", ["wc_gravestone", "wc_policeman", "stage:beds"]),
        ("dead_", ["wc_gravestone", "wc_widow_c", "wc_policeman", "stage:lamp", "stage:beds"]),
        ("behind_grady", ["stage:cradle", "wc_gravestone", "wc_mother_b"]),
        ("behind_", ["wc_gravestone", "wc_policeman", "wc_horsecar", "stage:beds"]),
        ("verdict_", ["wc_policeman", "wc_clerk_c", "wc_clerk_b", "wc_oldman_b", "stage:lamp"]),
        ("crowd_mothers", ["wc_mother_b", "wc_widow_c", "stage:door"]),
        ("crowd_workers", ["wc_driver", "wc_longshoreman_b", "stage:door"]),
        ("crowd_nerves", ["wc_clerk_b", "wc_lady_c", "stage:door"]),
        ("crowd_cough", ["wc_driver", "wc_oldman_c", "stage:door"]),
        ("crowd_everyone", ["wc_lady", "wc_boy", "stage:door"]),
        ("short", ["stage:till"]),
        ("note_", ["wc_topper", "wc_proprietor", "stage:door"]),
        ("number", ["stage:cradle"]),
        ("milk", ["stage:window"]),
        ("coal", ["wc_mother_b", "wc_widow_c"]),
        ("goal", ["stage:beds", "stage:still", "wc_proprietor"]),
        // whoever's in the street, before anything that's only a thing
        ("", ["wc_boy", "wc_horsecar", "wc_policeman", "wc_postman", "wc_tray", "wc_proprietor", "wc_lady", "stage:door", "wc_bottle_panacea", "wc_bottle_bitters", "stage:lamp", "stage:window", "stage:still", "stage:press"]),
    };

    /// <summary>The picture for what leads the page: its own, unless that has led already this year.</summary>
    private string Picture(NewsDef lead)
    {
        bool Used(string cut) => S.Leads.Any(l => YearOf(l.Month) == Year && l.Cut == cut);
        var may = new[] { lead.Cut! }.Concat(Pictures.Where(p => lead.Id.StartsWith(p.Story, StringComparison.Ordinal)).SelectMany(p => p.Cuts)).ToList();
        return may.FirstOrDefault(c => !Used(c)) ?? lead.Cut!;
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
