using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>Whether what there is stands where it ought to by now. Can is of whatever's extra: nobody's behind with it.</summary>
public enum Pace { None, Good, Close, Behind, Done, Lost, Can }

/// <summary>
/// The one thing that the year is for. The sums are in cents: Done is out of the way (black on the bar), Have is there
/// towards it (lined), and Mark is where it ought to be by now; Black, Lined and MarkAt are the same as parts of one.
/// Short is what goes in the strip, with what's still to find, and Title on the list; Word is how it's going; Line, a
/// sentence; Note, for pointing at; and Stamp, on the day, what's put across the bar. Kind is "note", "deed", "wish" (the
/// deed, before he's offered it), "over", "goal", "name" or "label": two bars of one kind are one bar, a month apart.
/// </summary>
public sealed record BigGoal(string Short, string Title, string By, long Cost, long Done, long Have, long Mark, long Heading, Pace Pace, string Word, string Line, string Note, string Stamp, string Kind = "note")
{
    /// <summary>What isn't out of the way, and isn't there yet either.</summary>
    public long ToFind => Math.Max(0, Cost - Done - Have);
    private double Part(long n) => Cost <= 0 ? Pace == Pace.Done ? 1 : 0 : Math.Clamp((double)n / Cost, 0, 1);
    public double Black => Part(Done);
    public double Lined => Math.Min(1 - Black, Part(Have));
    /// <summary>Nought when there's nothing to say.</summary>
    public double MarkAt => Pace is Pace.Done or Pace.Lost or Pace.None && Mark == 0 ? 0 : Part(Mark);
}

/// <summary>
/// Something that the year might also be for. Those that are AtEnd are only ticked on the last day; until then they Hold,
/// or they're Lost, and can't be got back. The others are ticked the moment that they happen, and stay ticked.
/// </summary>
public sealed record Ambition(string Id, string Group, string Title, string Line, double Now, double Of, bool Done, bool Lost, bool AtEnd)
{
    /// <summary>It's so today, and there's the rest of the year to get through; or nothing has spoiled it so far, and there's time to do the rest.</summary>
    public bool Holds => AtEnd && !Done && !Lost && (Now >= Of || Whole);
    /// <summary>It's a thing that's kept, and hasn't been broken.</summary>
    public bool Whole { get; init; }
}

/// <summary>A year's end: what it was for, and what came of it; and one line under it.</summary>
public sealed record Tally(string Title, BigGoal Big, List<Ambition> Six, string Line);

/// <summary>One year of the last page: its goal, what was stamped on it, and two boxes under each of three heads.</summary>
public sealed record ShapeRow(string Year, string Goal, string Stamp, bool Paid, bool[] Trade, bool[] Plain, bool[] People);
public sealed record Shape(string Title, string[] Heads, List<ShapeRow> Rows, string Line);

public sealed partial class Game
{
    public const string Trades = "trade", Plainly = "plain", Folk = "people";
    /// <summary>The heads that the list is under, in the language of the day.</summary>
    public static string GroupName(string group) => group switch { Trades => T("TRADE"), Plainly => T("PLAIN DEALING"), _ => T("PEOPLE") };

    private MonthBook? LastBook => S.Books.Count == 0 ? null : S.Books[^1];

    /// <summary>What a month brings in, in cents, as things are going: the last two books of the year, the nearer counting double, without what was given, bought or bribed.</summary>
    public int Earns
    {
        get
        {
            var b = S.Books.Where(x => YearOf(x.Month) == Year).TakeLast(2).ToList();
            if (b.Count == 0) b = S.Books.TakeLast(1).ToList();
            if (b.Count == 0) return 0;
            static int By(MonthBook x) => (x.Net - x.Other) / (x.Month <= LastMonth ? 1 : x.Month <= Last86 ? 2 : 3);
            return b.Count == 1 ? By(b[0]) : (By(b[0]) + 2 * By(b[1])) / 3;
        }
    }

    /// <summary>Whether the book has been shut on the month that it still is.</summary>
    private bool Shut => S.Phase is Phase.Paper or Phase.Reckoning or Phase.Closed;

    /// <summary>Months whose takings still come in before the day. In 1885 December's don't: he comes on the twenty-fourth.</summary>
    public int MonthsLeft => Year switch
    {
        1885 => Math.Max(0, LastMonth - S.Month - (Shut ? 1 : 0)),
        1886 => Math.Max(0, (Last86 - S.Month) / 2 + (Shut ? 0 : 1)) * 2,
        1887 => Math.Max(0, (Last87 - S.Month) / 3 + (Shut ? 0 : 1)) * 3,
        _ => 0,
    };

    /// <summary>As parts of the bar: how far short of the mark it can be, and still be on course if it was; how far, and be only a little behind; and how much further, or less far, before a word that has been said is changed.</summary>
    public const double ShortOf = 0.03, LittleBehind = 0.15;
    private static string WordOf(Pace p) => p switch { Pace.Good => T("ON COURSE"), Pace.Close => T("A LITTLE BEHIND"), Pace.Behind => T("BEHIND"), Pace.Done => T("DONE"), Pace.Lost => T("NOT DONE"), Pace.Can => T("IF YOU CAN"), _ => T("NO TELLING YET") };

    /// <summary>In 1885 it takes so many books before anybody could say how the year's going, and then only if it's plain; from the next one on it's said whatever it is.</summary>
    public const int TellingFrom = 2;
    /// <summary>What's plain, after two books.</summary>
    private const double PlainlyGood = 0.05, PlainlyBehind = -0.20;

    /// <summary>
    /// The word for how it's going. It goes by the mark and by nothing else, so that the two can't say opposite things: past
    /// it is on course. It stays what it was until it's past the line by something: a dollar and a half for coal isn't news.
    /// </summary>
    private Pace Course(string kind, long cost, double there, double mark)
    {
        var r = cost <= 0 ? 1 : (there - mark) / cost;
        if (Year == 1885 && S.Books.Count < TellingFrom) return Pace.None;
        // (nor on the morning that it's chosen, with the whole of the year to come)
        if (Year is 1886 or 1887 && S.Books.All(b => b.Month < (Year == 1886 ? First86 : First87))) return r >= PlainlyGood ? Pace.Good : Pace.None;
        if (Year == 1885 && S.Books.Count == TellingFrom) return r >= PlainlyGood ? Pace.Good : r <= PlainlyBehind ? Pace.Behind : Pace.None;
        if (r >= 0) return Pace.Good;
        return (S.Course.Bar == Bar(kind, cost) ? S.Course.Pace : Pace.None) switch
        {
            Pace.Good => r >= -ShortOf ? Pace.Good : r >= -LittleBehind ? Pace.Close : Pace.Behind,
            Pace.Close => r >= -LittleBehind - ShortOf ? Pace.Close : Pace.Behind,
            Pace.Behind => r >= -LittleBehind + ShortOf ? Pace.Close : Pace.Behind,
            _ => r >= -LittleBehind ? Pace.Close : Pace.Behind,
        };
    }
    /// <summary>
    /// The mark: where it ought to be by now, if one month were like another. It sets out from what there was in the till on
    /// the year's first morning, and is at the end on the day; it only ever goes forward, whatever sort of a month it was.
    /// </summary>
    private long MarkFor(long cost, long purse)
    {
        var all = Year switch { 1885 => LastMonth - 1, 1886 => 12, _ => 12 };
        var from = Math.Clamp((double)purse / Math.Max(1, cost), 0.02, 1);
        return (long)(cost * (from + (1 - from) * (all - MonthsLeft) / all));
    }
    private static string Bar(string kind, long cost) => kind == "over" ? kind + cost : kind;

    private string BarNote(long toFind, bool lent = true, bool extra = false) => T("Black is paid. Lined is in the till.") + Space + (extra ? T("The mark is where it’d have to be by now.") : T("The mark is where it ought to be by now, if one month were like another.")) + Space + SumBy(toFind, lent);

    /// <summary>A sum to find, to the nearest dollar, and in the same words wherever it's said; in cents, when there's less than a dollar in it.</summary>
    private static string Near(long cents) => Cents(cents < 100 ? cents : (cents + 50) / 100 * 100);

    /// <summary>What's to find, over the months that there are to find it in: the sum that anybody would do with a pencil. If it's not for Mr. Tuttle, December's takings count.</summary>
    private string SumBy(long toFind, bool his = true)
    {
        var n = MonthsLeft + (Year == 1885 && !his && !(S.Month == LastMonth && Shut) ? 1 : 0);
        if (toFind <= 0) return Year == 1885 ? his ? T("It’s all there. It’s only to be left there till he comes.") : T("It’s all there. It’s only to be left there.") : T("It’s all there. It’s only to be put by.");
        if (n == 0) return Year == 1885 && his ? F($"{Near(toFind)} to find, and nothing more to come in before he does.") : F($"{Near(toFind)} to find, and it’s the last night of the year.");
        return n == 1 ? F($"{Near(toFind)} to find, and one month’s takings to find it in.") : F($"{Near(toFind)} to find, and {Count(n)} months’ takings to find it in: {Money((int)Math.Ceiling(toFind / (double)n))} a month.");
    }

    /// <summary>What goes in the strip: the thing, and what's still to find for it.</summary>
    private static string Wants(string name, long toFind) => toFind > 0 ? F($"{name}: {Near(toFind)} to find") : F($"{name}: all there");

    /// <summary>A sum that nobody could be held to, in whole dollars.</summary>
    private static string Whole(long cents) => Cents(cents / 100 * 100);

    /// <summary>The one big thing that the year is for just now: what goes in the strip.</summary>
    public BigGoal Big() => Year switch { 1885 => Bars85()[^1], 1886 or 1887 => Bars86()[^1], 1906 => Big06(), _ => BarsName()[^1] };
    /// <summary>All of the year's bars, in their order: those that have been filled, with their stamps on; and the last of them, which is the one in the strip. There's always a next thing, until it's Christmas Eve, or 1906.</summary>
    public List<BigGoal> Bars() => Year switch { 1885 => Bars85(), 1886 or 1887 => Bars86(), 1906 => [Big06()], _ => BarsName() };

    /// <summary>What he'd take for the house; and what it's worth having over, when he's had his.</summary>
    public const int HousePrice = 24000, Hundred = 10000;

    /// <summary>"a hundred", "three hundred", "thirteen hundred"; in Chinese, which has no such thing as thirteen hundred, the sum itself.</summary>
    private static string Hundreds(int n) => n == 1 ? T("a hundred") : !IsEnglish ? Count(n * Hundred / 100) : n == 10 ? T("a thousand") : n % 10 == 0 ? F($"{Count(n / 10)} thousand") : F($"{Count(n)} hundred");

    private List<BigGoal> Bars85()
    {
        var note = Note85();
        // on the last day it's the note that the year is judged by
        if (note.Pace == Pace.Lost || S.Phase is Phase.Reckoning or Phase.Closed) return [note];
        var bars = new List<BigGoal> { note };
        var buying = S.Flags.Contains("buying");
        if (buying) bars.Add(Deed85());
        // once he's been, on Christmas Eve, it's won, and there's nothing more to find
        if (S.Flags.Contains("free")) return bars;
        // until he has been, on Christmas Eve, nothing's more to the purpose than what he's coming for
        if (bars[^1].Stamp.Length == 0 || S.Month == LastMonth && S.Debt > 0) return bars;
        long net = S.Cash - Math.Max(0, S.Debt);
        var till = S.Cash > 0 ? F($"There’s {Cents(S.Cash)} in the till.") : T("There’s nothing in the till.");
        BigGoal Next(string kind, string name, string title, string by, long cost, string line, int months)
        {
            var have = Math.Clamp(net, 0, cost);
            // (it's extra, and nobody's behind with it)
            var months12 = kind == "wish" ? LastMonth - 1 : LastMonth;
            return new(Wants(name, cost - have), title, by, cost, 0, have, cost * (months12 - months) / months12, net + (long)months * Earns, Pace.Can, WordOf(Pace.Can), line, BarNote(cost - have, kind == "wish", true), "", kind);
        }
        var all = LastMonth - S.Month + (Shut ? 0 : 1);
        if (net >= Hundred && !S.Flags.Contains("building") && Comes is { } when)
            bars.Add(Next("wish", F($"The deed, {Cents(HousePrice)}"), T("The deed to the house"), T("Christmas Eve"), HousePrice, when.Length == 0 ? T("He’s been paid. He’ll be in about the house.") : F($"He’d sell it, once he’s been paid. He’s in again in {when}."), MonthsLeft));
        else
        {
            // (on the last night it's what there is that counts, and not what there might have been)
            var over = Math.Max(1, net / Hundred + (all == 0 ? 0 : 1));
            var words = Hundreds((int)over);
            bars.Add(Next("over", F($"And {words} over"), F($"And {words} dollars over, by New Year’s Eve"), T("New Year’s Eve"), over * Hundred, S.Debt > 0 ? till + Space + T("What’s over, when he has had his, is yours.") : till + Space + T("What you take now is your own."), all));
        }
        return bars;
    }

    /// <summary>When Mr. Tuttle will next be in to be paid, before Christmas Eve; empty, if he has been paid and has only to hear of it; null, if he won't.</summary>
    private string? Comes => S.Debt <= 0 ? S.Month < LastMonth - 1 || S.Month == LastMonth - 1 && !S.Seen.Contains("t5") && !Shut ? "" : null
        : S.Month < 7 || S.Month == 7 && !S.Seen.Contains("t2") ? T(MonthNames[7]) : S.Month < 10 || S.Month == 10 && !S.Seen.Contains("t3") ? T(MonthNames[10]) : null;

    /// <summary>What Mr. Tuttle's owed for the shop: paid, all there, or still to find.</summary>
    private BigGoal Note85()
    {
        var eve = T("Christmas Eve");
        if (S.Flags.Contains("lost"))
            return new(T("He has the shop"), T("Mr. Tuttle has the shop"), eve, Math.Max(1, S.Debt), 0, Math.Clamp(S.Cash, 0, S.Debt), 0, S.Cash, Pace.Lost, WordOf(Pace.Lost), T("He’ll let it back to you. It’ll be seven dollars a month more, and he’ll have what’s in the till over fifteen."), "", T("NOT PAID"));
        long cost = S.Noted;
        if (S.Debt <= 0 || S.Flags.Contains("free") || S.Flags.Contains("buying"))
        {
            var ward = S.Flags.Contains("ward_paid");
            var line = ward ? T("The ward made it up, on account of your name. What you take now is your own.") : S.Flags.Contains("owns") ? T("The house is yours, and the drains. What you take now is your own.") : T("What you take now is your own.");
            return new(T("Nothing owed"), F($"Pay Mr. Tuttle {Cents(cost)} by Christmas Eve"), eve, cost, cost, 0, 0, S.Cash, Pace.Done, WordOf(Pace.Done), line, T("It’s paid. He has written it down."), ward ? T("THE WARD PAID") : T("PAID"));
        }
        long done = cost - S.Debt, heading = S.Cash + (long)MonthsLeft * Earns;
        var coming = S.Month == LastMonth;
        // (what he has had to lend him goes on the note, and the mark's the same part of it)
        var mark = (long)(MarkFor(StartDebt, StartCash) * (double)cost / StartDebt);
        int have = Math.Clamp(S.Cash, 0, S.Debt), find = S.Debt - have;
        var pace = coming ? S.Cash >= S.Debt ? Pace.Good : Pace.Behind : Course("note", cost, done + have, mark);
        var till = S.Cash > 0 ? F($"There’s {Cents(S.Cash)} in the till.") : T("There’s nothing in the till.");
        // what happens if it isn't there is said out loud, from the first morning
        var say = (done > 0 ? F($"He has written off {Cents(done)}.") + Space : "") + till + Space + T("He takes the shop if it isn’t there.");
        if (S.Flags.Contains("short")) say += Space + T("You were short, and he lent it to you: fifteen cents on every dollar.");
        return new(Wants(F($"Pay Mr. Tuttle {Cents(cost)}"), find), F($"Pay Mr. Tuttle {Cents(cost)} by Christmas Eve"), eve,
            cost, done, have, mark, heading + done, pace, coming ? T("HE’S COMING") : WordOf(pace), say, BarNote(find), find == 0 && !coming ? T("ALL THERE") : "");
    }

    /// <summary>The house, once he has offered it and it's been taken up: the shop is the security.</summary>
    private BigGoal Deed85()
    {
        var eve = T("Christmas Eve");
        long cost = Math.Max(HousePrice, S.Debt), done = S.Flags.Contains("owns") || S.Debt <= 0 ? cost : cost - S.Debt;
        if (done == cost) return new(T("The deed"), T("Buy the house from Mr. Tuttle, by Christmas Eve"), eve, cost, cost, 0, 0, S.Cash, Pace.Done, WordOf(Pace.Done), T("The house is yours, and the drains. What you take now is your own."), T("It’s paid. He has written it down."), T("BOUGHT"), "deed");
        long have = Math.Clamp(S.Cash, 0, S.Debt), find = S.Debt - have, heading = S.Cash + (long)MonthsLeft * Earns;
        var coming = S.Month == LastMonth;
        var mark = MarkFor(cost, StartCash);
        var pace = coming ? find == 0 ? Pace.Good : Pace.Behind : Course("deed", cost, done + have, mark);
        var till = S.Cash > 0 ? F($"There’s {Cents(S.Cash)} in the till.") : T("There’s nothing in the till.");
        return new(Wants(F($"The deed, {Cents(cost)}"), find), T("Buy the house from Mr. Tuttle, by Christmas Eve"), eve, cost, done, have, mark, heading + done, pace, coming ? T("HE’S COMING") : WordOf(pace),
            till + Space + T("The shop is the security."), BarNote(find), find == 0 && !coming ? T("ALL THERE") : "", "deed");
    }

    /// <summary>What the goal of 1886 or of 1887 is called where there's little room.</summary>
    private string GoalShort => S.Flags.Contains("goal2")
        ? Goal switch { "works" => T("A second engine"), "ward" => T("Six more beds"), _ => S.Flags.Contains("owns") ? T("Another house") : T("Next door") }
        : Goal switch { "works" => S.Flags.Contains("sugar") ? T("The sugar house") : T("The works"), "ward" => T("Six beds"), _ => S.Flags.Contains("owns") ? T("Next door") : T("This house") };

    /// <summary>What the year's for; and once it's paid for, what there might be over.</summary>
    private List<BigGoal> Bars86()
    {
        var goal = Big86();
        if (Rules == 1 || goal.Pace != Pace.Done || S.Phase is Phase.Reckoning or Phase.Closed) return [goal];
        long net = S.Cash - Math.Max(0, S.Debt);
        var over = Math.Max(1, net / Hundred + (MonthsLeft == 0 ? 0 : 1));
        var words = Hundreds((int)over);
        long cost = over * Hundred, have = Math.Clamp(net, 0, cost), heading = net + (long)MonthsLeft * Earns;
        var till = S.Cash > 0 ? F($"There’s {Cents(S.Cash)} in the till.") : T("There’s nothing in the till.");
        return [goal, new(Wants(F($"And {words} over"), cost - have), F($"And {words} dollars over, by New Year’s Eve"), T("New Year’s Eve"), cost, 0, have, MarkFor(cost, 0), heading, Pace.Can, WordOf(Pace.Can),
            till + Space + (Year == 1886 ? T("It’s what you’d have to begin 1887 with.") : T("What you take now is your own.")), BarNote(cost - have, false, true), "", "over")];
    }

    private BigGoal Big86()
    {
        var eve = T("New Year’s Eve");
        if (Goal == null)
        {
            var ask = Year == 1887 ? T("It’s for you to say.") : T("Mr. Tuttle will be in, and he’ll ask.");
            return new(T("What’s it for?"), T("Something to save for"), eve, 0, 0, 0, 0, 0, Pace.None, WordOf(Pace.None), ask, ask, "", "goal");
        }
        // (what was put off until 1887 has had its price said, and there isn't the room)
        var name = Year == 1887 ? GoalShort : F($"{GoalShort}, {Cents(GoalCost)}");
        var title = F($"{Cap(GoalName)}, by New Year’s Eve");
        if (GoalDone) return new(name, title, eve, GoalCost, GoalCost, 0, 0, 0, Pace.Done, WordOf(Pace.Done), T("What you take now is your own."), T("It’s paid for."), Goal == "ward" ? T("PAINTED, AND PAID FOR") : T("BOUGHT"), "goal");
        long spare = Math.Max(0, S.Cash - S.Debt), to = S.PutBy + spare + (long)MonthsLeft * Earns;
        // the last of it can be put by until the last day is over; or until it's been said that it won't be, or there isn't enough
        var late = S.Phase == Phase.Closed || Rules > 1 && S.Phase == Phase.Reckoning && (S.PutBy + spare < GoalCost || S.Flags.Contains("left" + Year));
        // (what's all there isn't behind, whatever it was the last time)
        var mark = MarkFor(GoalCost, S.Purse);
        var pace = late ? Pace.Lost : S.PutBy + spare >= GoalCost ? Pace.Good : Course("goal", GoalCost, S.PutBy + spare, mark);
        var line = S.Debt > 0 ? F($"Mr. Tuttle comes first. You owe him {Cents(S.Debt)}.") : S.PutBy == 0 ? spare == 0 ? T("There’s nothing put by.") : F($"There’s nothing put by, and {Cents(Math.Min(spare, GoalCost))} in the till that could be.") : F($"There’s {Cents(S.PutBy)} put by, and {Cents(Math.Min(spare, GoalCost - S.PutBy))} in the till that could be.");
        var find = Math.Max(0, GoalCost - S.PutBy - spare);
        if (late && Rules > 1) line = MissedBy;
        return new(late ? name : Wants(name, find), title, eve, GoalCost, S.PutBy, Math.Min(spare, GoalCost - S.PutBy), mark, to, pace, WordOf(pace), line,
            BarNote(find), late ? T("NOT THIS YEAR") : "", "goal");
    }

    /// <summary>What the name was worth when 1888 opened, in dollars.</summary>
    private long _worth88;
    /// <summary>What it's to be worth by 1906: half as much again, to the nearest hundred.</summary>
    private long Worth06 => (long)Math.Max(500, Math.Round(_worth88 * 1.5 / 100) * 100);

    /// <summary>What the name's to be worth; and once it's worth that, the next sum, which is half as much again.</summary>
    private List<BigGoal> BarsName()
    {
        var l = new List<BigGoal>();
        long now = NameWorth * 100;
        for (long want = Worth06 * 100, k = 0; ; want = (long)Math.Round(want * 1.5 / 10000) * 10000, k++)
        {
            // the mark goes up as a thing does that grows by so much in the hundred every year
            var mark = (long)Math.Clamp(_worth88 * 100 * Math.Pow(want / (_worth88 * 100.0), Math.Clamp((Year - 1887) / 18.0, 0, 1)), 0, want);
            var full = now >= want;
            var pace = full ? Pace.Done : k > 0 ? Pace.Can : Course("name", want, now, mark);
            l.Add(new(full ? F($"The name, {Cents(want)}") : F($"The name, {Cents(want)}: {Cents(want - now)} to go"), F($"Make the name worth {Cents(want)} by 1906"), "1906", want, Math.Min(want, now), 0, mark, now, pace, WordOf(pace),
                F($"What the name’s worth is what Philadelphia would give for it. It was {Cents(_worth88 * 100)} when 1888 began, and it’s {Cents(now)} now."), F($"Black is what it’s worth. The mark is where it ought to be by now, if one year were like another."), full ? T("WORTH IT") : "", "name"));
            if (!full) return l;
        }
    }

    private BigGoal Big06() =>
        new(T("The label"), T("Say what’s in it, by the first of January"), T("the first of January"), 0, 0, 0, 0, 0, Last != null ? Pace.Done : Pace.None, Last != null ? WordOf(Pace.Done) : "", T("It’s the law."), T("Whatever’s in the bottle has to be on it. It’s the law, from the first of January."), "", "label");

    // ---------- the list ----------

    private static readonly string[] FirstSix = { "kraus", "bradford", "ellsworth", "thomas", "marino", "pell" };
    private static readonly string[] WithTheKey = { "kraus", "bradford", "ellsworth", "marino", "pell", "haviland" };
    /// <summary>Trust at which somebody would have the key.</summary>
    public const int KeyAt = 10;
    private bool Here(string who) => S.People.TryGetValue(who, out var p) && p.Alive;

    /// <summary>The year that a list is headed by: 1885, 1886, 1887; and 1888 for all of the years after.</summary>
    private int ListYear => Math.Min(Year, 1888);

    /// <summary>The six other things that this year might be for; or, given a year that's over, what came of them.</summary>
    public List<Ambition> Ambitions() => Ambitions(ListYear);
    public List<Ambition> Ambitions(int year)
    {
        Tick();
        year = Math.Min(year, 1888);
        return year == ListYear ? Six(year).Select(Marked).ToList() : year > ListYear ? [] : Six(year).Select(a => a with { Done = S.Ticked.ContainsKey(a.Id), Lost = !S.Ticked.ContainsKey(a.Id), Line = "" }).ToList();
    }
    // what's once been ticked stays so
    private Ambition Marked(Ambition a) => !a.AtEnd && S.Ticked.ContainsKey(a.Id) ? a with { Done = true, Lost = false, Now = a.Of, Line = "" } : a;

    /// <summary>What has been ticked, and the month that it was.</summary>
    public IReadOnlyDictionary<string, int> Ticked { get { Tick(); return S.Ticked; } }

    /// <summary>Ticks whatever has come true. It's done before anything else is, and whenever the list is looked at, so that a game played over has the same ticks in the same months.</summary>
    private void Tick()
    {
        foreach (var h in _thisMonth) if (!h.Met && h.Is()) h.Met = true;
        var over = S.Phase is Phase.Reckoning or Phase.Closed && Year < 1888 || S.Phase == Phase.Closed;
        foreach (var a in Six(ListYear))
        {
            if (a.Lost && !S.Ticked.ContainsKey(a.Id)) S.Missed.TryAdd(a.Id, S.Month);
            if (a.Done) S.Ticked.TryAdd(a.Id, S.Month);
            // the last day's a long one, and a thing may stop being so before it's over
            else if (a.AtEnd && over) S.Ticked.Remove(a.Id);
        }
        // and the word that's on the strip, which isn't changed for nothing
        if (Year < 1888 && Big() is { Pace: Pace.Good or Pace.Close or Pace.Behind } big) S.Course = (Bar(big.Kind, big.Cost), big.Pace);
    }

    /// <summary>Which of the lines of a notice wasn't so: the promise, if it could be either.</summary>
    private string Untruth(Ad a) => !a.Lie ? a.Quote! : C.LineBy[a.Claim].Lie is "never" || C.LineBy[a.Headline].Lie == "always" && C.LineBy[a.Claim].Lie != "always" ? a.Headline : a.Claim;

    private List<Ambition> Six(int year)
    {
        var end = Year > 1887 ? S.Phase == Phase.Closed : S.Phase is Phase.Reckoning or Phase.Closed;
        int from = year == 1885 ? 1 : year == 1886 ? First86 : First87, to = year == 1885 ? LastMonth : year == 1886 ? Last86 : Last87;
        var books = S.Books.Where(b => b.Month >= from && b.Month <= to).ToList();
        var ads = S.Ads.Where(a => a.Month >= from && a.Month <= to).ToList();
        double Most(Func<MonthBook, double> of) => books.Select(of).DefaultIfEmpty(0).Max();
        // when it happens
        Ambition Reach(string id, string group, string title, string line, double now, double of) => new(id, group, title, now >= of ? "" : line, Math.Min(now, of), of, now >= of, end && now < of, false);
        // on the last day, if it's so
        Ambition Hold(string id, string group, string title, string line, string gone, bool ok, double now, double of) => new(id, group, title, !ok ? gone : line, Math.Min(now, of), of, ok && end && now >= of, !ok || end && now < of, true);
        Ambition Truth(string id, int of)
        {
            var lies = ads.FirstOrDefault(a => a.Lie || a.QuoteLie);
            // six are as many as there's time for, from July on
            var can = ads.Count + (to - S.Month) / Step + (Shut ? 0 : 1) >= of;
            var gone = lies == null ? can ? "" : F($"There were {Count(ads.Count)}, and all of them so. There isn’t time for {Count(of)}.") : F($"{LineText(C.LineBy[Untruth(lies)]).TrimEnd('.', '。')}, in {T(MonthNames[Of(lies.Month)])}. It’s been kept.");
            return Hold(id, Plainly, T("Nothing in print that isn’t so"), ads.Count == 0 ? F($"There’s been nothing in print. It wants {Count(of)}.") : F($"{Cap(Count(ads.Count))} notice{(ads.Count == 1 ? "" : "s")}, and all of {(ads.Count == 1 ? T("it") : T("them"))} so. It wants {Count(of)}."), gone, lies == null && (can || Year != year), ads.Count, of) with { Whole = true };
        }
        switch (year)
        {
            case 1885:
            {
                var dead = S.Deaths.Count(d => d.Of == "bottle" && d.Month <= LastMonth);
                var lost = FirstSix.FirstOrDefault(w => !P(w).Alive);
                return
                [
                    Reach("crowd", Trades, T("Two hundred bottles in one month"), Most(b => b.Bottles) < 1 ? T("There’s been no month yet.") : F($"The best so far is {Count((int)Most(b => b.Bottles))}."), Most(b => b.Bottles), 200),
                    Hold("own", Trades, T("The deed to the house, or a hundred dollars over"), S.Debt > 0 && !S.Flags.Contains("buying") ? T("He’d sell it, once he’s paid: $240.") : F($"There’s {Cents(S.Cash)}."), "", true, S.Flags.Contains("owns") ? 100 : S.Debt > 0 ? 0 : S.Cash / 100.0, 100),
                    Truth("true", 6),
                    Hold("none", Plainly, T("Nobody dies of it"), T("Nobody has."), F($"{Cap(Count(dead))} {(dead == 1 ? T("has") : T("have"))}, so far."), dead == 0, 1, 1),
                    Reach("name", Folk, T("A name worth sixty"), F($"It’s {S.GoodName:0}. At sixty the ward would find what you’re short."), S.GoodName, WardAt),
                    Hold("six", Folk, T("The first six, all here at Christmas"), T("All six.") + (!S.Flags.Contains("country") && !P("marino").Gone ? Space + T("Miss Marino’s cough isn’t going.") : ""), lost == null ? "" : F($"{Plain(lost)}, in {T(MonthNames[Of(Math.Max(1, P(lost).DiedMonth))])}."), lost == null, FirstSix.Count(Here), 6),
                ];
            }
            case 1886:
            {
                var went = S.Doors.Values.Where(d => d.Editions > 0).ToList();
                var worst = went.OrderByDescending(d => d.Dead).FirstOrDefault(d => d.Dead > 0);
                var key = WithTheKey.Where(w => Here(w) && P(w).Trust >= KeyAt).ToList();
                int looked = went.Count(d => d.Looks > 0), free = new[] { S.Bought.Contains("milk"), S.Bought.Contains("doctor"), S.Flags.Contains("lucia_learns"), S.Flags.Contains("goal_ward") && S.Flags.Contains("goal_done") }.Count(b => b);
                return
                [
                    Reach("dozens", Trades, T("Forty dozen a month by the barrow"), Most(b => b.Round / 24.0) < 1 ? T("None yet.") : F($"The most so far is {Count((int)Most(b => b.Round / 24.0))} dozen."), Most(b => b.Round / 24.0), 40),
                    Reach("doors", Trades, T("Five doors"), went.Count == 0 ? T("None yet.") : F($"{Cap(Count(went.Count))} so far."), went.Count, 5),
                    Truth("true86", 4),
                    Hold("behind", Plainly, T("Three doors looked behind, and nobody dead behind any"), looked == 0 ? T("None looked behind yet.") : F($"{Cap(Count(looked))} looked behind."), worst == null ? "" : F($"{C.DoorBy[worst.Id].Name}: {worst.Dead}."), worst == null, looked, 3) with { Whole = Shut ? S.Month < Last86 : true },
                    Reach("trust", Folk, T("Three people who’d trust you with the key"), key.Count == 0 ? T("Nobody would, yet.") : F($"{string.Join(T(", "), key.Select(Plain))}, so far."), key.Count, 3),
                    Reach("free", Folk, T("Two things that don’t pay"), T("The milk, the doctor, the school, the beds."), free, 2),
                ];
            }
            case 1887:
            {
                var hand = S.Mail.Values.Count(m => m.How.StartsWith("hand", StringComparison.Ordinal));
                var letters = Math.Max(Year == 1887 ? Letters : 0, Most(b => b.Letters));
                return
                [
                    Reach("letters", Trades, T("Eight hundred letters in a quarter"), F($"The most so far is {Count((int)letters)}."), letters, 800),
                    Hold("till", Trades, T("Five hundred dollars in the till"), F($"There’s {Cents(S.Cash)}."), "", true, S.Cash / 100.0, 500),
                    Truth("true87", 3),
                    Hold("returned", Plainly, T("Fewer than ten sent back"), Back == 0 ? T("None sent back yet.") : F($"{Cap(Count(Back))} sent back so far."), F($"{Cap(Count(Back))} sent back so far."), Back < 10, 1, 1),
                    Reach("hand", Folk, T("Ten letters answered by hand"), hand == 0 ? T("None yet. It’s an evening to read one, and an evening to answer it.") : F($"{Cap(Count(hand))} so far. It’s an evening to read one, and an evening to answer it."), hand, 10),
                    Reach("eased", Folk, T("Three hundred people the better for it"), S.Eased == 0 ? T("Nobody yet.") : F($"About {Count(S.Eased)}, going by what they had."), S.Eased, 300),
                ];
            }
            default:
            {
                var worth = _size > 0 ? NameWorth : 0;
                var papers = Ledger.Select(l => l.Papers).DefaultIfEmpty(0).Max();
                var clean = Ledger.AsEnumerable().Reverse().TakeWhile(l => l.Back == 0).Count();
                var said = S.Flags.Contains("end_label") && !S.Flags.Contains("size_small") && !S.Flags.Contains("l_same") && !S.Flags.Contains("l_guaranteed");
                var here = FirstSix.Count(w => Here(w) && !P(w).Gone);
                return
                [
                    Reach("worth", Trades, T("A name worth fifty thousand dollars"), F($"It’s worth {Cents(worth * 100)}."), worth, 50000),
                    Reach("papers", Trades, T("In a thousand newspapers"), F($"{papers:#,0} so far."), papers, 1000),
                    Hold("stopped", Plainly, T("Five years with nothing sent back"), clean == 0 ? T("Some came back this year.") : F($"{Cap(Count(clean))} so far, up to now."), "", true, clean, 5),
                    Hold("label", Plainly, T("A label that could be read out loud"), T("There’s no label yet that says what’s in it."), "", Last == null || said, said ? 1 : 0, 1),
                    Hold("counter", Folk, T("Still a counter to stand behind"), T("There’s one yet."), T("It went to the carpenter."), !S.Flags.Contains("no_counter"), 1, 1),
                    Hold("came", Folk, T("Five of the first six, still coming in"), here == 0 ? T("None of them do.") : F($"{Cap(Count(here))} of them do."), "", true, here, 5),
                ];
            }
        }
    }

    // ---------- the year's end, and the end ----------

    /// <summary>Whether a year's own goal was reached.</summary>
    public bool Reached(int year) => year switch
    {
        1885 => S.Flags.Contains("free") && !S.Flags.Contains("lost"),
        1886 => Year == 1886 ? GoalDone : (Rules > 1 ? Goal86 is { } g && S.Flags.Contains("have_" + g) : S.Flags.Contains("goal2")),
        1887 => S.Flags.Contains(S.Flags.Contains("goal2") ? "goal2_done" : "goal_done"),
        _ => _worth88 > 0 && NameWorth >= Worth06,
    };

    /// <summary>What a year was for, and what came of it: to be shown on its last day, before the article, the map or the letters; and for 1888 to 1906, before the last page.</summary>
    public Tally TallyOf(int year)
    {
        year = Math.Min(year, 1888);
        var six = Ambitions(year);
        var paid = Reached(year);
        int Of(string g) => six.Count(a => a.Group == g && a.Done);
        int trade = Of(Trades), plain = Of(Plainly), people = Of(Folk), all = trade + plain + people;
        var line = all == 6 ? T("All of it. Nobody will believe you.")
            : paid && people == 2 ? year == 1885 ? T("He’s paid, and they’re still speaking to you.") : year < 1888 ? T("It’s paid for, and they’re still speaking to you.") : T("It’s worth it, and they’re still speaking to you.")
            : paid && trade == 2 && plain == 0 ? year < 1888 ? T("It was a very good year. It’s been kept, all of it.") : T("They were very good years. They’ve been kept, all of them.")
            : paid ? year < 1888 ? T("It’s done. It’s what the year was for.") : T("It’s done. It’s what they were for.")
            : plain == 2 ? T("You haven’t got it. You could say how you didn’t.")
            : all == 0 && year < 1888 ? T("There’s next year.") : year < 1888 ? T("It isn’t yours. The year was, more or less.") : T("It never did come to that.");
        // a year that's been missed is said to have been, and by how much
        if (Rules > 1 && !paid && year == Year && year is 1886 or 1887 && Goal != null) line = MissedBy;
        return new(year < 1888 ? F($"What {year} was for") : T("What the years were for"), year == ListYear && year < 1888 ? Big() : Past(year), six, line);
    }

    /// <summary>What it was that wasn't got, and what it wanted, on the last night: so that nobody has to work it out.</summary>
    private string MissedBy => S.PutBy + S.Cash - S.Debt >= GoalCost ? F($"MISSED. It was in the till, all {Cents(GoalCost)} of it, and that’s where it stayed.")
        : F($"MISSED, by {Near(GoalCost - S.PutBy - Math.Max(0, S.Cash - S.Debt))}. It was to have been {GoalName}.");

    /// <summary>A goal, once its year is over.</summary>
    private BigGoal Past(int year)
    {
        var ok = Reached(year);
        var (name, title) = year switch
        {
            1885 => (T("Pay Mr. Tuttle"), T("Pay Mr. Tuttle by Christmas Eve")),
            1886 => Goal86 switch { "works" => (T("The works"), T("The works on Water street")), "ward" => (T("Six beds"), T("The six white beds")), "house" => (T("The house"), S.Flags.Contains("owns") ? T("The house next door") : T("Mr. Tuttle’s house")), _ => (T("What’s it for?"), T("It was never said.")) },
            1887 => (GoalShort, Cap(GoalName)),
            _ => (F($"The name: {Cents(Worth06 * 100)}"), F($"Make the name worth {Cents(Worth06 * 100)} by 1906")),
        };
        var stamp = year switch
        {
            1885 => S.Flags.Contains("ward_paid") ? T("THE WARD PAID") : ok ? T("PAID") : T("NOT PAID"),
            1888 => ok ? T("AND MORE") : T("NOT QUITE"),
            _ => !ok ? T("NOT THIS YEAR") : (year == 1886 ? Goal86 : Goal) == "ward" ? T("PAINTED, AND PAID FOR") : T("BOUGHT"),
        };
        long cost = year == 1888 ? Worth06 * 100 : 1, done = ok ? cost : year == 1888 ? NameWorth * 100 : 0;
        return new(name, title, "", cost, done, 0, 0, done, ok ? Pace.Done : Pace.Lost, WordOf(ok ? Pace.Done : Pace.Lost), "", "", stamp);
    }

    /// <summary>One page before the last: what you said that it was for. No total, and no mark out of ten.</summary>
    public Shape ShapeOfIt()
    {
        var rows = new List<ShapeRow>();
        int t = 0, d = 0, p = 0;
        foreach (var y in new[] { 1885, 1886, 1887, 1888 })
        {
            var six = Ambitions(y);
            bool[] Boxes(string g) => six.Where(a => a.Group == g).Select(a => a.Done).ToArray();
            var goal = Past(y);
            var row = new ShapeRow(y < 1888 ? $"{y}" : T("The years"), goal.Short, goal.Stamp, goal.Pace == Pace.Done, Boxes(Trades), Boxes(Plainly), Boxes(Folk));
            t += row.Trade.Count(b => b); d += row.Plain.Count(b => b); p += row.People.Count(b => b);
            rows.Add(row);
        }
        var line = t >= 6 && d >= 6 && p >= 6 ? T("You had nearly all of it. There’s no saying how.")
            : d >= 6 && p >= 6 ? T("It was an honest shop, and they were fond of it. It never made much.")
            : t >= 5 && d >= 5 ? T("It paid, and it was so. It can be done. It mostly isn’t.")
            : t >= 6 && p >= 5 ? T("You did very well out of them, and they liked you.")
            : t >= 6 ? T("It was a very good business.")
            : p >= 6 ? T("They’d have come in for nothing. A good many did.")
            : d >= 6 ? T("Every word of it was so. You might have said a few more.")
            : T("It’s hard to say, now, what it was for.");
        return new(T("What you said it was for"), [T("TRADE"), T("PLAIN DEALING"), T("PEOPLE")], rows, line);
    }
}
