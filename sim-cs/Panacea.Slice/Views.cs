using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>A figure on the strip: a small picture, the figure, whether it's more or less than when the last book was shut (1, 0, −1), and its name; Turned, it's paper on ink, and the name is a word of warning.</summary>
public sealed record Cell(string Id, string Icon, string Figure, int Trend, string Name, bool Turned, string Note, double Value);

/// <summary>The strip along the top of every screen on which there's something to decide.</summary>
public sealed record Strip(string Date, string Under, BigGoal Goal, List<Cell> Cells);

/// <summary>Whoever's at the counter, or in the queue, as far as the shop knows. Lines that aren't there are empty.</summary>
public sealed record PersonCard(string Who, string Body, string What, int Trust, int Hearts, bool Half, string TrustWord, bool Key, string Is, int Boxes, string BodyWord, string Needs, string Had, bool Known)
{
    /// <summary>How many of the four boxes are filled today: Boxes is what it'll be by the month's end, with whatever they've just been sold.</summary>
    public int BoxesNow { get; init; }
}

/// <summary>One of the kinds of people who came in, and how many; Lost, if they went away again; and Why, if there's something to say of them.</summary>
public sealed record Came(string Id, string What, int Count, bool Lost, string Why = "");
/// <summary>A line of the till, in cents, with its sign.</summary>
public sealed record TillLine(string Id, string What, int Cents, string Figure);
/// <summary>A month on the year's row of bars.</summary>
public sealed record MonthBar(int Month, string Name, int Net);
/// <summary>A reason that something moved, and by how much.</summary>
public sealed record Reason(string Why, int By, string Figure);
/// <summary>A figure that moved in the month: from, to, and every reason, the largest first, which come to the difference.</summary>
public sealed record Moved(Stat Stat, string Name, int From, int To, string Figure, List<Reason> Reasons);

/// <summary>What a month came to, for the slip that comes down over the paper.</summary>
public sealed record MonthSlip(string Head, List<Came> Came, int Total, string TotalWords, string Against, List<TillLine> Till, int Net, string Better, List<TillLine> After, List<MonthBar> Bars,
    List<Moved> Moved, BigGoal Was, BigGoal Now, BigGoal? Filled, string GoalLine, List<Ambition> List, Hint? Advice, string Next)
{
    /// <summary>In 1887, what came of the quarter's letters, as far as anybody could know: who was the better for it, who wrote again, and who was sent back, with what of. Empty in the other years.</summary>
    public List<Came> Far { get; init; } = [];
}

public sealed partial class Game
{
    private static readonly string[] MonthShort = { "", N("Jan."), N("Feb."), N("March"), N("April"), N("May"), N("June"), N("July"), N("Aug."), N("Sept."), N("Oct."), N("Nov."), N("Dec.") };

    // ---------- the strip ----------

    /// <summary>The month, or the months, as they go on the strip; and under it, how much of the year is left.</summary>
    private (string Date, string Under) Dated()
    {
        int m = Of(S.Month);
        string M(int i) => T(MonthShort[i]);
        switch (Year)
        {
            case 1885: return (F($"{MonthName}, 1885"), m == LastMonth ? S.Flags.Contains("free") || S.Flags.Contains("lost") ? T("the last of the year") : T("he comes on the 24th") : m == LastMonth - 1 ? T("a month to Christmas") : F($"{LastMonth - m} months to Christmas"));
            case 1886: return (F($"{M(m - 1)}, {M(m)} 1886"), S.Month == Last86 ? T("the last two months") : F($"{Last86 - S.Month + 2} months left"));
            case 1887: return (F($"{M(m - 2)}–{M(m)} 1887"), S.Month == Last87 ? T("the last quarter") : F($"{(Last87 - S.Month) / 3 + 1} quarters left"));
            case 1906: return (T("June, 1906"), T("the law’s in January"));
            default: return ($"{Year}", Year == 1905 ? T("a year to 1906") : F($"{1906 - Year} years to 1906"));
        }
    }

    /// <summary>What the board's headed with: how long it is till the next book's shut.</summary>
    public string ThisStep => Year >= 1888 ? T("This year") : Step switch { 1 => T("This month"), 2 => T("These two months"), _ => T("This quarter") };
    /// <summary>Whether what's in the till wouldn't meet the rent, now that the year's half over, or whether there's nothing in it.</summary>
    private bool Shortish => !(Year == 1885 && S.Flags.Contains("free")) && (S.Cash <= 0 || Of(S.Month) > 6 && S.Cash < S.Rent * Step && !Shut);

    /// <summary>Everything that the strip shows. It's cheap, and can be asked for on every change.</summary>
    public Strip StripNow()
    {
        var (date, under) = Dated();
        var last = LastBook;
        int Way(double now, double? was) => was is { } w ? Math.Sign(Math.Round(now) - Math.Round(w)) : 0;
        var cells = new List<Cell>();
        void Add(string id, string icon, string figure, int way, string name, string note, double value, string? turned = null) => cells.Add(new(id, icon, figure, way, turned ?? name, turned != null, note, value));
        if (Year < 1888)
        {
            Add("till", "coin", S.Cash >= 100000 ? Cents(S.Cash) : Money(S.Cash), Way(S.Cash, last?.CashEnd ?? StartCash), T("the till"), TillNote(), S.Cash, Shortish ? T("short") : null);
            Add("name", "rosette", $"{S.GoodName:0}", Way(S.GoodName, last?.NameEnd ?? 0), T("good name"), NameNote(), S.GoodName);
            Add("talk", "speech", $"{S.Talk:0}", Way(S.Talk, last?.TalkEnd ?? 0), T("talk"), TalkNote(), S.Talk, S.Talk >= DisbelievedAt ? T("not believed") : S.Talk >= JuryAt ? T("the jury") : S.Talk >= CoronerAt ? T("the coroner") : null);
            if (Year == 1886) Add("still", "still", $"{Committed}/{Capacity}", 0, T("the still"), F($"{Cap(Count(Committed))} dozen a month {(Committed == 1 ? "is" : "are")} promised to other shops, of the {Count(Capacity)} that the still can make. What’s over is for your own counter, which wants about {Count(CounterWants)}."), Committed, Committed > Capacity - CounterWants && Committed > 0 ? T("none over") : null);
            if (Year < 1887) Add("regulars", "heads", Regulars.ToString("#,0", Inv), Way(Regulars, last?.RegularsEnd ?? 0), T("regulars"), RegularsNote(), Regulars);
            else
            {
                Add("letters", "envelope", Letters.ToString("#,0", Inv), Way(Letters, last is { Month: >= First87 } l ? l.Letters : null), T("letters"), F($"In the sack this quarter: {Letters:#,0}.") + (S.Known > 0 ? Space + F($"{S.Known:#,0} of them had written before.") : "") + Space + T("A notice brings the rest, a quarter late."), Letters);
                // (the oil for the quarter is there from the first morning, whoever's in the shop)
                var oil = S.Phase == Phase.Counter ? S.Lamp + Oil : S.Lamp;
                Add("oil", "lamp", $"{oil}", 0, T("oil"), oil == 0 ? T("There’s no more oil this quarter. Whatever’s sealed goes the way that the rack sends it.") : F($"There’s oil for {Count(oil)} more evening{(oil == 1 ? "" : "s")}. One to read a letter, one to answer it."), oil, oil == 0 && S.Phase == Phase.Post ? T("out") : null);
            }
        }
        else
        {
            // (it's what the cards are paid in, still)
            if (Year < 1906) Add("name", "rosette", $"{S.GoodName:0}", 0, T("good name"), F($"What’s said for you, by whoever knew the shop: {S.GoodName:0} of 100. It doesn’t sell a box, by now. It’s only that they still come in."), S.GoodName);
            Add("worth", "coin", Cents(NameWorth * 100), 0, T("the name’s worth"), F($"What Philadelphia would give for it: {Cents(NameWorth * 100)}. It goes by the boxes."), NameWorth);
            if (Year < 1906 && Ledger.Count > 0)
            {
                var (now, was) = (Ledger[^1], Ledger.Count > 1 ? Ledger[^2] : null);
                Add("boxes", "bottle", now.Boxes.ToString("#,0", Inv), Way(now.Boxes, was?.Boxes), T("boxes"), T("Sent out this year."), now.Boxes);
                Add("papers", "paper", now.Papers.ToString("#,0", Inv), Way(now.Papers, was?.Papers), T("papers"), T("Newspapers that it’s in."), now.Papers);
            }
        }
        var six = Ambitions();
        // (what holds counts from the first, so that it's seen to go)
        int done = six.Count(a => a.Done), holds = six.Count(a => a.Holds);
        Add("list", "list", F($"{done + holds} of {six.Count}"), 0, T("the list"), F($"What the year is for, and six other things that it might be.") + Space + ListWords(done, holds), done + holds);
        return new(date, under, Big(), cells);
    }

    private static string ListWords(int done, int holds) => done == 0 && holds == 0 ? T("None of them, so far.") : holds == 0 ? F($"{Cap(Count(done))} done.") : done == 0 ? F($"{Cap(Count(holds))} {(holds == 1 ? "is" : "are")} so, as things stand, and {(holds == 1 ? "has" : "have")} to be so on the last day.") : F($"{Cap(Count(done))} done; and {Count(holds)} so, as things stand, that {(holds == 1 ? "has" : "have")} to be so on the last day.");

    private string TillNote()
    {
        var most = Year == 1885 ? T("The rent and the boy are") : T("The rent and the wages are");
        return F($"What’s in the till: {Money(S.Cash)}. {most} {Money(S.Rent)} a month.") + Space + T("Bottles bring it up; filling them, the notice and whatever you give away bring it down. If it can’t meet a month, Mr. Tuttle does, and it goes on his note at $1.15 for every dollar.");
    }
    private string NameNote() => F($"What the ward says for you: {S.GoodName:0} of 100. A true answer or a kindness brings it up. A death takes six off it, and fourteen off the most that it can be, which is {BestName:0}.") + Space + (BestName < 100 ? F($"{Cap(Count(Forgiven))} of that comes back for every month that nobody dies of it. They forget that as well.") + Space : "") + T("It’s forgotten, like anything else, by a tenth a month.") + Space + (Year == 1885 ? F($"Every {NameDoor} of it brings in one more person a month.") : T("Every two of it bring in one more person a month."))
        + (Year == 1885 ? Space + T("At sixty the ward will find what you’re short on Christmas Eve, up to sixty dollars.") : "");
    private string TalkNote() => F($"What the ward says against you: {S.Talk:0} of 100. A death is five, or nine if they were known here. Large promises are two. It dies down by a tenth a month. At {CoronerAt}, any death brings the coroner.") + Space
        + (Year == 1886 ? F($"At {WeissAt}, Mr. Weiss begins to send for less.") + Space : "") + F($"If there’s a jury, and you say nothing, they’ll find against you at {JuryAt}; and at any figure, if there were two pours of opium in it. At {DisbelievedAt}, a quarter of those who’d have believed a notice don’t.") + (Year == 1887 ? Space + T("Forty states away, nobody has heard any of it.") : "");
    private string RegularsNote() => Year == 1885 ? F($"People who come back for it: {Regulars:#,0}. Of those who come once, between one in five and three in four come again. A bottle that does something brings some of them back, and makes some of them well. One that they can’t leave off brings them all back. Talk keeps them away, and so does a cure that was promised and didn’t come.")
        : F($"People who come back for it: {Regulars:#,0}. Of those who come once, between one in four and three in four come again. A bottle that does something brings them back, and so does one that they can’t leave off. Talk keeps them away, and so does a cure that was promised and didn’t come.");

    /// <summary>The second leaf of the list: what every figure on the strip is, and what it does.</summary>
    public List<(string Icon, string Figure, string Name, string Note)> FiguresNow()
    {
        var strip = StripNow();
        var names = new Dictionary<string, string> { ["till"] = T("the till"), ["name"] = T("good name"), ["talk"] = T("talk"), ["still"] = T("the still"), ["oil"] = T("oil") };
        return strip.Cells.Where(c => c.Id != "list").Select(c => (c.Icon, c.Figure, names.GetValueOrDefault(c.Id, c.Name), c.Note)).ToList();
    }

    // ---------- a person's card ----------

    /// <summary>Two points of trust to a heart.</summary>
    public const int HeartIs = 2;
    /// <summary>At these, somebody wants it; and can't do without it.</summary>
    public const int WantsAt = 3, HookedAt = 7;

    private string Troubles(string who) => who switch
    {
        // (twenty years on, nobody's come about that)
        "kraus" when Year > 1887 => T("He used to be on the ice"),
        "ellsworth" when Year > 1887 && P("thomas").Alive => T("Thomas’s mother"),
        "thomas" => T("He had a tooth, once"),
        "marino" when Year > 1887 => T("She used to have a cough"),
        "pell" when Year > 1887 => T("He used to have nerves"),
        // (whoever's well by then, or walking, isn't what he was in January)
        "kraus" when Year == 1885 && S.Month is >= 5 and <= 9 => T("A cough, when there’s ice"),
        "kraus" => T("A cough, from the ice"),
        "bradford" => T("A pain, and nobody to tell"),
        "ellsworth" => P("thomas").Alive ? Year == 1885 && S.Month < 8 ? T("Thomas: a tooth") : T("Thomas, who’s growing") : T("She can’t sleep"),
        "marino" => T("A cough that isn’t going"),
        "pell" => T("Nerves"),
        "tuttle" => S.Debt > 0 ? T("He holds the note") : T("The landlord"),
        "haviland" => T("She tests things"),
        "hesselbach" => T("The coroner"),
        "feeney" => T("Two doors down"),
        "lucia" => T("Miss Marino’s sister"),
        _ => C.Doors.FirstOrDefault(d => d.Keeper == who) is { } d ? F($"{d.Name}, {d.Street}") : "",
    };

    private static string TrustWord(int trust) => trust <= 0 ? T("not at all") : trust <= 3 ? T("not much, yet") : trust <= 6 ? T("a little") : trust < KeyAt ? T("a good deal") : T("with the key");

    /// <summary>What the shop knows of somebody: for whoever's at the counter, whoever's pointed at in the queue, and the Book's page of people.</summary>
    public PersonCard CardOf(string who)
    {
        var def = C.CastBy[who];
        if (who == "stranger" || !S.People.TryGetValue(who, out var p)) return new(who, who, who == "stranger" && Scene is { Name: { } name } at && C.Scenes.Any(x => x.Name == name && x.Id != at.Id && !x.Follow && x.Choices.All(c => c.Then != at.Id) && S.Seen.Contains(x.Id)) ? T("Has been in before") : T("Nobody that you know"), 0, 0, false, T("Whatever you do, it’ll be told about."), false, "", 0, "", "", "", false);
        var body = BodyOf(who);
        var b = P(body);
        int half = Math.Clamp(p.Trust, 0, 10);
        var buys = def.Complaint != "none" && Year < 1888;
        string needs = "", had = "";
        // a bottle that they've just had has been handed over, and hasn't done what it's going to
        var sold = _sold.TryGetValue(body, out var h);
        var harm = sold ? Math.Max(0, b.Harm + (h!.Opiate > 0 ? Down(body, h.Opiate) : -1)) : b.Harm;
        if (buys)
        {
            int bottles = b.Bottles + (sold ? 1 : 0), strong = b.Strong + (sold && h!.Opiate >= 1 ? 1 : 0);
            var since = S.Month - b.LastSold;
            needs = sold ? T("Has just had one of yours.")
                : b.LastRemedy == "feeney" ? T("Had Feeney’s, the last time.")
                : who == "ellsworth" && body == who && b.Bottles == 0 && P("thomas").Bottles > 0 ? P("thomas").Bottles == 1 ? T("Thomas had one of yours.") : F($"Thomas had {Count(P("thomas").Bottles)} of yours.")
                : b.Bottles == 0 ? T("Has never had one of yours.")
                : b.Weaker ? T("The last was weaker, and it was noticed.")
                : b.Habit >= HookedAt ? T("Can’t do without it.")
                : b.Habit >= WantsAt ? since <= 1 ? T("Wants it. It’s been a month.") : F($"Wants it. It’s been {Count(since)} months.")
                : T("Can take it or leave it.");
            if (bottles > 0) had = F($"{Cap(Count(bottles))} of yours.") + Space + (strong == 0 ? bottles == 1 ? T("Nothing in it.") : bottles == 2 ? T("Nothing in either.") : T("Nothing in any of them.")
                : strong >= bottles ? bottles == 1 ? T("It had opium in.") : bottles == 2 ? T("Both had opium in.") : T("All of them had opium in.") : F($"{Cap(Count(strong))} had opium in."));
        }
        // a scene may say what's the matter this once, and how they are with it
        var here = Scene is { } s && s.Who == who ? s : null;
        var what = here is { Ails.Length: > 0 } ? here.Ails : Troubles(who);
        var word = here is { State.Length: > 0 } && harm < 2 && !(sold && harm > 0) ? here.State : harm switch { 0 => Well(who, body), 1 => T("heavy-eyed"), 2 => T("hard to wake"), 3 => T("one from the last"), _ => T("past the last") };
        return new(who, body, what, p.Trust, half / HeartIs, half % HeartIs == 1, TrustWord(p.Trust), p.Trust >= KeyAt, !buys ? "" : sold && harm != b.Harm ? T("will be") : body == who ? T("is") : T("he is"), buys ? Math.Clamp(harm, 0, 4) : 0, buys ? word : "", needs, had, true) { BoxesNow = buys ? Math.Clamp(b.Harm, 0, 4) : 0 };
    }

    /// <summary>How somebody is whom no bottle has done anything to: which isn't always well.</summary>
    private string Well(string who, string body) => who == "marino" && !S.Flags.Contains("country") ? T("no better") : who == "ellsworth" && body == who && !P("thomas").Alive ? T("as you’d think") : T("well enough");

    /// <summary>What has moved between somebody and the shop, the last of it first.</summary>
    public List<Change> Between(string who) => S.Changes.Where(c => c.Stat == Stat.Trust && c.Who == who).Reverse().ToList();

    // ---------- what the month came to ----------

    /// <summary>The month, or months, of a book in words: "May", "March and April", "January to March".</summary>
    private static string Months(int month) => month <= LastMonth ? T(MonthNames[Of(month)]) : month <= Last86 ? F($"{T(MonthNames[Of(month) - 1])} and {T(MonthNames[Of(month)])}") : F($"{T(MonthNames[Of(month) - 2])} to {T(MonthNames[Of(month)])}");

    /// <summary>What the book that's just been shut came to; null if there's none.</summary>
    public MonthSlip? SlipNow() => S.Books.Count == 0 ? null : SlipOf(S.Books.Count - 1);
    public MonthSlip SlipOf(int book)
    {
        var b = S.Books[book];
        var was = book > 0 ? S.Books[book - 1] : null;
        var same = was != null && YearOf(was.Month) == YearOf(b.Month) ? was : null;

        // who came in: whatever's been rounded, they come to the bottles
        int left = b.Bottles - b.Named, back = Math.Min(b.CameBack, left), read = Math.Min(b.FromNotice, left -= back);
        left -= read;
        var came = new List<Came>();
        void Who(string id, string what, int n, bool lost = false, string why = "") { if (n > 0) came.Add(new(id, what, n, lost, why)); }
        Who("back", T("had been before"), back);
        // what was foretold is said again, now that it's known
        Who("notice", T("had read the notice"), read, false, S.Ads.LastOrDefault(a => a.Month == b.Month) is { Guess: > 0 } ad ? F($"you’d have said {Count(ad.Guess)}") : "");
        Who("passing", T("were passing"), left, false, b.PassingWhy);
        Who("named", T("by name"), b.Named);
        Who("barrow", F($"by the barrow, {Count(b.Round / 12)} dozen"), b.Round);
        Who("turned", T("were sent away"), b.Turned, true);
        Who("letters", T("letters"), b.Letters);
        Who("boxes", T("boxes, by the post"), b.Boxes);
        // (whatever went out on the barrow was filled, and sold, like the others)
        static int All(MonthBook x) => x.Bottles + x.Round;
        int n1 = All(b);
        var total = n1 == 1 ? T("One bottle") : F($"{Cap(Count(n1))} bottles");
        var year = S.Books.Take(book).Where(x => YearOf(x.Month) == YearOf(b.Month)).ToList();
        var best = year.Count >= 2 && year.All(x => All(x) < n1);
        var against = same == null ? "" : best ? F($"the best yet: {Count(n1 - year.Max(All))} more than there’s been this year") : n1 == All(same) ? F($"the same as {Months(same.Month)}") : n1 > All(same) ? F($"{Count(n1 - All(same))} more than {Months(same.Month)}") : F($"{Count(All(same) - n1)} fewer than {Months(same.Month)}");
        var far = new List<Came>();
        if (YearOf(b.Month) == 1887)
        {
            void Far(string id, string what, int n, bool lost = false, string why = "") { if (n > 0) far.Add(new(id, what, n, lost, why)); }
            Far("eased", T("the better for it, about"), b.Eased);
            Far("again", T("wrote again"), b.Again);
            var sent = S.Far.Where(f => f.Month == b.Month).ToList();
            // (what of; and how many of each, if it wasn't all the one thing)
            string Of(IEnumerable<Far> l)
            {
                var by = l.GroupBy(f => f.Of).OrderByDescending(g => g.Count()).ToList();
                return by.Count == 1 ? by[0].Key switch { "powder" => T("of the powders"), "drops" => T("of the drops"), _ => T("of having waited") }
                    : string.Join(T(", "), by.Select(g => g.Key switch { "powder" => F($"{Count(g.Count())} of the powders"), "drops" => F($"{Count(g.Count())} of the drops"), _ => F($"{Count(g.Count())} of having waited") }));
            }
            Far("back", T("sent back by the postmasters"), sent.Count(f => f.Who.Length == 0), true, Of(sent.Where(f => f.Who.Length == 0)));
            Far("told", T("that you were told of"), sent.Count(f => f.Who.Length > 0), true, Of(sent.Where(f => f.Who.Length > 0)));
        }

        List<TillLine> till = new(), after = new();
        void Line(List<TillLine> to, string id, string what, int cents) { if (cents != 0) to.Add(new(id, what, cents, Signed(cents))); }
        Line(till, "counter", T("over the counter"), b.Taken);
        Line(till, "doors", T("the doors"), b.Doors);
        Line(till, "post", T("the post"), b.Post);
        Line(till, "filled", T("the bottles, filled"), -b.Drugs);
        Line(till, "rent", b.Month <= LastMonth ? T("the rent, and the boy") : RentFree ? T("the wages") : T("the rent, and the wages"), -b.Rent);
        Line(till, "notice", T("the notice"), -b.Space);
        Line(till, "stamps", T("stamps"), -b.Stamps);
        Line(till, "gave", T("given, or spent"), -b.Gave);
        Line(till, "had", T("had, by hand"), b.Had);
        // what was only moved: it's in the till or out of it, and the shop is no better or worse for it
        var from = was?.PettyEnd ?? 0;
        foreach (var g in S.Petty.Skip(from).Take(b.PettyEnd - from).Where(p => p.Own).GroupBy(p => p.What)) Line(after, "own", g.Key, g.Sum(p => p.Cents));

        var moved = new List<Moved>();
        var changes = S.Changes.Where(c => c.Month > (was?.Month ?? 0) && c.Month <= b.Month).ToList();
        void Move(Stat stat, string name, double from, double to, Func<Change, bool>? of = null)
        {
            // what the New Year did was done before the door was opened: it isn't the month's
            var opened = changes.Where(c => c.Stat == stat && of == null && (c.Why == T("A new year") || c.Why == T("He has the shop"))).ToList();
            from += opened.Sum(c => c.Amount);
            int a = (int)Math.Round(from, MidpointRounding.AwayFromZero), z = (int)Math.Round(to, MidpointRounding.AwayFromZero);
            var why = changes.Except(opened).Where(of ?? (c => c.Stat == stat)).GroupBy(c => c.Why).Select(g => (Why: g.Key, By: g.Sum(c => c.Amount))).OrderByDescending(g => Math.Abs(g.By)).ThenBy(g => g.Why, StringComparer.Ordinal).ToList();
            // every one of them, the largest first; whoever prints it cuts it to what there's room for
            var reasons = why.Select(g => (g.Why, By: (int)Math.Round(g.By, MidpointRounding.AwayFromZero))).Where(g => g.By != 0).ToList();
            var rest = z - a - reasons.Sum(g => g.By);
            // a point that's only there from the rounding goes with the one that it's nearest to being true of, so that what was a whole number on the card is the same one here
            for (; rest != 0 && reasons.Count > 0; rest -= Math.Sign(rest))
            {
                var by = Math.Sign(rest);
                var near = Enumerable.Range(0, reasons.Count).Where(i => reasons[i].By + by != 0).OrderBy(i => Math.Round(Math.Abs(why.First(g => g.Why == reasons[i].Why).By - reasons[i].By - by), 6)).ThenBy(i => i).Select(i => (int?)i).FirstOrDefault();
                if (near is not { } at) break;
                reasons[at] = (reasons[at].Why, reasons[at].By + by);
            }
            if (rest != 0 && why.Count > 0) reasons.Add((why[0].Why, rest));
            if (a == z && reasons.Count == 0) return;
            string Said(int by) => stat == Stat.Trust ? Halves(by) : Points(by);
            moved.Add(new(stat, name, a, z, Said(z - a), reasons.Select(g => new Reason(g.Why, g.By, Said(g.By))).ToList()));
        }
        Move(Stat.Name, T("Good name"), was?.NameEnd ?? 0, b.NameEnd);
        if (b.Month <= Last86 || Math.Round(b.TalkEnd) != Math.Round(was?.TalkEnd ?? 0)) Move(Stat.Talk, T("Talk"), was?.TalkEnd ?? 0, b.TalkEnd);
        Move(Stat.Regulars, T("Regulars"), was?.RegularsEnd ?? 0, b.RegularsEnd);
        var trust = changes.Where(c => c.Stat == Stat.Trust).Sum(c => c.Amount);
        Move(Stat.Trust, T("Trust"), 0, trust);
        if (b.DeadEnd > (was?.DeadEnd ?? 0)) moved.Add(new(Stat.Death, T("The dead"), was?.DeadEnd ?? 0, b.DeadEnd, Points(b.DeadEnd - (was?.DeadEnd ?? 0)), []));

        var now = b.Goal!;
        var start = same?.Goal is { } g0 && g0.Kind == now.Kind && g0.Cost == now.Cost ? g0 : Before(now, same);
        // the bar that was filled this month has its stamp put on it before the next one's begun
        var filled = same != null && same.Goal!.Kind != now.Kind || same == null && now.Kind == "over" ? b.Filled : null;
        var by = now.Cost == 0 || now.Pace is Pace.Done or Pace.Lost ? now.Line : book == S.Books.Count - 1 && Shut ? SumBy(now.ToFind, now.Kind != "over") : F($"{Near(now.ToFind)} to find.");
        var ticks = Ambitions(YearOf(b.Month)).Where(a => S.Ticked.TryGetValue(a.Id, out var t) && t > (was?.Month ?? 0) && t <= b.Month || a.Lost && S.Missed.TryGetValue(a.Id, out var m) && m > (was?.Month ?? 0) && m <= b.Month).Take(3).ToList();
        var last = b.Month is LastMonth or Last86 or Last87;
        return new(F($"What {Months(b.Month)} came to"), came, n1, total, against, till, b.Net, b.Net >= 0 ? T("the better by") : T("the worse by"), after,
            S.Books.Where(x => YearOf(x.Month) == YearOf(b.Month) && x.Month <= b.Month).Select(x => new MonthBar(x.Month, T(MonthShort[Of(x.Month)]), x.Net)).ToList(),
            moved, start, now, filled, by, ticks, last || b.Month != S.Month ? null : Tomorrow(), last ? "" : Months(b.Month + (b.Month < LastMonth ? 1 : b.Month < Last86 ? 2 : 3))) { Far = far };
    }

    /// <summary>The same bar as it would have stood when the book before this was shut.</summary>
    private static BigGoal Before(BigGoal now, MonthBook? was)
    {
        int cash = was?.CashEnd ?? StartCash, debt = was?.DebtEnd ?? StartDebt;
        return now.Kind switch
        {
            "note" => now with { Done = Math.Min(now.Done, Math.Max(0, now.Cost - debt)), Have = Math.Clamp(cash, 0, Math.Min(debt, now.Cost)) },
            "goal" => now with { Done = Math.Min(now.Done, was?.PutByEnd ?? 0), Have = Math.Clamp(cash - debt, 0, now.Cost) },
            "name" or "label" => now,
            _ => now with { Done = 0, Have = Math.Clamp(cash - Math.Max(0, debt), 0, now.Cost) },
        } with { Stamp = "" };
    }

    /// <summary>What will be put up first tomorrow morning, going by how things stand tonight.</summary>
    private Hint? Tomorrow()
    {
        // the calendar's turned over to look, and turned back
        var (month, phase, lines) = (S.Month, S.Phase, S.Lines.Count);
        try
        {
            S.Month += Step;
            S.Phase = Phase.Counter;
            NewLines();
            return UpNext().FirstOrDefault();
        }
        finally { S.Month = month; S.Phase = phase; S.Lines.RemoveRange(lines, S.Lines.Count - lines); }
    }
}
