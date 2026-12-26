using System.Globalization;
using System.Text.Json;
using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>One thing the player can do for the person at the counter. Shut, if there isn't the money for it: it's shown in its place, with why, and can't be chosen.</summary>
public sealed record Option(string Id, string Label, string Note, string? Remedy, bool Ask, string Warning, string? Shut = null);

/// <summary>
/// 1885, in twelve editions. The whole of the rules, with no screen in it: every method is something
/// the player does, and a game is its seed, its name and the list of them.
/// </summary>
public sealed partial class Game
{
    public const int LastMonth = 12, Rent = 1150, StartCash = 2500, StartDebt = 15000;
    public static readonly (string Name, int Cents, double Reach)[] Sizes = { (N("A corner"), 200, 15), (N("A column"), 500, 29), (N("Half the page"), 1100, 50) };
    public static readonly string[] Audiences = { "mothers", "workers", "nerves", "cough", "everyone" };

    public Content C { get; }
    public State S { get; } = new();
    public string Seed { get; }
    /// <summary>The proprietor, as the player signed it.</summary>
    public string Doctor { get; }
    public Edition? Paper { get; private set; }
    private readonly Rng _rng;
    private readonly List<string> _log = new();
    private readonly List<string> _toFeeney = new();
    private string? _verdict;

    /// <summary>Which rules it's played by: 1 is how the first beta did it, and its saved games go on by those until the next New Year.</summary>
    public int Rules { get; private set; }
    public const int Latest = 2;

    public Game(string seed, string doctor, Content? content = null, int rules = Latest)
    {
        C = content ?? Content.Load();
        Rules = _opened = rules;
        Seed = seed;
        Doctor = Clean(doctor);
        _rng = new Rng(seed);
        S.Cash = StartCash;
        S.Debt = StartDebt;
        S.Remedies.Add(new Remedy { Id = "panacea", Name = F($"Dr. {Doctor}’s Panacea"), Price = 50 });
        foreach (var c in C.Cast.Where(c => c.Year == 1885)) S.People[c.Id] = new Person { Id = c.Id, Limit = c.Frame == "infant" ? 4 : 4 + _rng.Below(2) };
        NewLines();
    }

    public static string Clean(string name)
    {
        var s = new string(name.Where(ch => char.IsLetter(ch) || ch is ' ' or '-' or '\'').ToArray()).Trim();
        if (s.Length > 16) s = s[..16].Trim();
        return s.Length == 0 ? T("Merriweather") : char.ToUpperInvariant(s[0]) + s[1..];
    }

    public Remedy? Remedy(string id) => S.Remedies.FirstOrDefault(r => r.Id == id);
    public Person P(string id) => S.People[id];
    /// <summary>Whoever the bottle is really for: a mother's child, while there is one.</summary>
    public string BodyOf(string who) => C.CastBy[who].For is { } f && P(f).Alive ? f : who;

    // ---------- the back room ----------

    /// <summary>Sets what goes in a bottle. Open whenever nobody is at the counter.</summary>
    public bool Mix(string id, IReadOnlyDictionary<string, int> pours)
    {
        var r = Remedy(id);
        if (r == null || !CanMix) return false;
        var clean = pours.Where(p => p.Value > 0).ToList();
        // (at the very end the powder may be left out altogether)
        if (clean.Count == 0 && !(r.Powder && S.Phase == Phase.Label) || clean.Any(p => r.Powder ? p.Key != "white" : Drugs.All.All(d => d.Id != p.Key)) || clean.Sum(p => p.Value) > (r.Powder ? Drugs.Paper : Drugs.Capacity)) return false;
        // the white powder has to be bought of somebody
        if (r.Powder && !S.Flags.Contains("white")) return false;
        var next = new SortedDictionary<string, int>(clean.ToDictionary(p => p.Key, p => p.Value), StringComparer.Ordinal);
        if (r.Made && !r.Pours.SequenceEqual(next)) r.Changes++;
        r.Pours = next;
        Log("mix", id, string.Join(",", next.Select(p => $"{p.Key}={p.Value}")));
        return true;
    }

    /// <summary>What a bottle will do to a grown man, to somebody frail and to an infant, for the back room.</summary>
    /// <summary>What so many grains of the white powder will do: to a headache, to a weak heart, and to whoever has it every day.</summary>
    public static (string Head, string Heart, string Daily) DoesPowder(int g) => (
        g < 1 ? T("It’s an empty paper.") : g <= 3 ? T("It goes off a little. They’ll take another.") : g <= 5 ? T("It’s gone by the time that they’ve got their boots off.") : g <= 7 ? T("It’s gone before they’ve found the glass.") : T("It’s gone in ten minutes, and so is the afternoon."),
        g < 1 ? T("Nothing.") : g <= 3 ? T("It slows it. She sits down for a bit.") : g == 4 ? T("It slows it. She goes a bad color, and comes back.") : g == 5 ? T("It slows it a good deal. One or two won’t come back.") : g <= 7 ? T("It’ll stop some of them.") : T("It’ll stop a good many of them."),
        g < 1 ? T("Nothing.") : g <= 3 ? T("They’re much as they were.") : g <= 5 ? T("They wouldn’t like to be without it.") : g <= 7 ? T("They go a little blue about the lips. They send again.") : T("They go blue. They can’t leave it off."));

    public static (string Man, string Frail, string Infant) Does(Remedy r)
    {
        var o = r.Opiate;
        if (!r.Made) return ("", "", "");
        var man = o >= 6 ? T("It may stop him altogether.") : o >= 4 ? T("He will feel nothing, and be back on Friday.") : o >= 2 ? T("It stops the pain. He will want it again.") : o >= 1 ? T("It takes the edge off.") : r.Has("coca") ? T("He won’t feel tired until Thursday.") : r.Sum(d => d.Cough) >= 3 ? r.Has("spirit") ? T("It eases his cough, and it warms him.") : T("It eases his cough.") : r.Has("spirit") ? T("It warms him.") : T("It tastes of something.");
        var frail = o >= 4 ? T("She may not wake.") : o >= 2 ? T("She goes to sleep on the Tuesday. She may not wake on the Wednesday.") : o >= 1 ? T("She sleeps.") : r.Sum(d => d.Stomach) >= 3 ? T("It settles her stomach.") : r.Pours.GetValueOrDefault("spirit") >= 4 ? T("She becomes talkative.") : T("It does her no harm.");
        var infant = o >= 3 ? T("It would kill him.") : o >= 1 ? T("He goes very quiet. A few of these would kill him.") : r.Has("coca") ? T("His heart goes like a bird’s.") : r.Has("spirit") ? T("It makes him merry, and then sick.") : T("He likes the sugar.");
        return (man, frail, infant);
    }

    /// <summary>Where last month's trade came from, in the shop's own words; empty before there has been any.</summary>
    public string Trade()
    {
        if (S.Books.Count == 0) return "";
        var b = S.Books[^1];
        var parts = new List<string>();
        if (b.CameBack > 0) parts.Add(F($"{Count(b.CameBack)} had been before"));
        if (b.FromNotice > 0) parts.Add(F($"{Count(b.FromNotice)} had read the notice"));
        if (b.Passing > 0) parts.Add(F($"{Count(b.Passing)} {(b.Passing == 1 ? "was" : "were")} passing"));
        if (b.Month > LastMonth)
        {
            var sold = F($"Over the counter, the last {Count(b.Month >= First87 ? 3 : 2)} months, {(b.Bottles == 0 ? T("nothing at all") : b.Bottles == 1 ? T("one bottle") : F($"{Count(b.Bottles)} bottles"))}.");
            if (b.Round > 0) sold += F($" By the barrow, {Count(b.Round / 12)} dozen{(b.Bottles == 0 ? "" : " more")}.");
            if (b.Turned > 0) sold += F($" {Cap(Count(b.Turned))} {(b.Turned == 1 ? "person was" : "people were")} sent away, because there was none left.");
            return sold;
        }
        if (parts.Count == 0) return T("Nobody bought anything last month.");
        var was = S.Books.Count > 1 ? b.Bottles - S.Books[^2].Bottles : 0;
        var who = parts.Count == 1 ? parts[0] : F($"{string.Join(T(", "), parts.Take(parts.Count - 1))}, and {parts[^1]}");
        return was > 2 ? F($"Last month {who}. That made {Count(b.Bottles)} bottle{(b.Bottles == 1 ? "" : "s")}, {Count(was)} more than the month before.")
            : was < -2 ? F($"Last month {who}. That made {Count(b.Bottles)} bottle{(b.Bottles == 1 ? "" : "s")}, {Count(-was)} fewer than the month before.")
            : F($"Last month {who}. That made {Count(b.Bottles)} bottle{(b.Bottles == 1 ? "" : "s")}.");
    }

    /// <summary>Whether somebody in the shop this month is being killed by what they buy there.</summary>
    public bool Stalked => S.Phase == Phase.Counter && S.Queue.Skip(S.At).Select(q => C.SceneBy[q].Who).Where(w => w != "stranger")
        .SelectMany(w => new[] { w, C.CastBy[w].For ?? w }).Any(w => P(w).Alive && P(w).Harm >= 2);

    private bool Infant(Death d) => d.Person == "thomas" || (C.Copy["dead:infant"].Contains(d.Name) || C.Copy["dead86:infant"].Contains(d.Name)) || d.Name == T("ELLSWORTH, Rose, nine weeks, of Mulberry street");

    /// <summary>How good a name can be: kindness adds to it, but not past what the dead allow.</summary>
    public double BestName => BestWith(S.Deaths.Count(d => d.Of == "bottle"));
    private double BestWith(int dead) => Rules == 1 ? Math.Max(0, 100 - 14 * dead) : Math.Max(0, S.Best - 14 * (dead - S.BestDead));
    /// <summary>What comes back of that, for every month that goes by without anybody dying of it.</summary>
    public const int Forgiven = 4;

    public bool CanMix => S.Phase is Phase.Mix or Phase.Desk || S.Phase == Phase.Round && S.Visiting == null || S.Phase == Phase.Post && S.Reading == null || S.Phase == Phase.Label || S.Phase == Phase.Counter && S.At == 0 && !_midScene;
    private bool _midScene;

    /// <summary>Unbolts the door: the first month opens on the back room.</summary>
    public bool Open()
    {
        if (S.Phase != Phase.Mix || !S.Remedies[0].Made) return false;
        Log("open");
        S.Phase = Phase.Counter;
        Callers();
        return true;
    }

    // ---------- the counter ----------

    public SceneDef? Scene => S.Visiting != null ? C.SceneBy[S.Visiting] : S.Phase == Phase.Counter && S.At < S.Queue.Count ? C.SceneBy[S.Queue[S.At]] : null;
    public IEnumerable<string> Waiting => S.Queue.Skip(S.At + 1).Select(q => C.SceneBy[q].Who);
    /// <summary>One question a morning costs nothing; two, once Mrs. Bradford minds the door.</summary>
    public bool CanAskFreely => S.Asked < FreeAsks;
    private int FreeAsks => (S.Flags.Contains("minds") ? 2 : 1) + _slept;

    private void Callers()
    {
        S.Queue.Clear();
        S.At = 0;
        S.Asked = 0;
        S.Walked.Clear();
        RightToday = 0;
        RightStamp = null;
        _midScene = false;
        var found = new List<SceneDef>();
        foreach (var c in C.Cast)
        {
            if (!S.People.TryGetValue(c.Id, out var p) || !p.Alive || p.Gone && Year < 1906) continue;
            // (whoever went away in the ’eighties has had time to come back)
            var ready = C.Scenes.Where(x => x.Year == Year && x.Door == null && x.Who == c.Id && !x.Follow && !S.Seen.Contains(x.Id) && Holds(x.When));
            // the people who last have one thing on their mind; strangers are whoever is passing
            if (c.Id != "stranger") { if (ready.FirstOrDefault() is { } s) found.Add(s.Id.Contains("_same", StringComparison.Ordinal) ? Any(ready.Where(x => x.Id.Contains("_same", StringComparison.Ordinal)).ToList()) : s); }
            else found.AddRange(ready.Select(x => (x, k: x.Must ? -1 : _rng.Next())).OrderBy(t => t.k).Select(t => t.x).Take(Year == 1906 ? 99 : Year == 1885 ? 2 : Math.Max(2, ready.Count(x => x.Must))));
        }
        // habit has no order to it: any of the same visits may come next
        SceneDef Any(List<SceneDef> of) => of[_rng.Below(of.Count)];
        var most = Year switch { 1885 => 4, 1886 => 5, 1887 => S.Month == First87 ? 3 : 4, _ => 99 };
        // those who must be seen come first; then whoever can't stay away; then whoever has been away longest; a stranger fills a gap
        // (and before them the man with the key, or there would be no counter for them to come to)
        var must = found.Where(x => x.Must).OrderBy(x => x.Id is "t86_lost" or "n87_bunce" ? 0 : 1).ToList();
        var rest = found.Where(x => !x.Must && x.Who != "stranger").Select(x => (x, k: _rng.Next())).OrderBy(t => P(BodyOf(t.x.Who)).Habit >= 3 ? -1 : P(t.x.Who).LastVisit).ThenBy(t => t.k).Select(t => t.x).ToList();
        var chosen = must.Concat(rest).Take(Math.Max(must.Count, most - (Year > 1885 && found.Any(x => x.Who == "stranger" && !x.Must) ? 1 : 0))).ToList();
        chosen.AddRange(found.Where(x => x.Who == "stranger" && !x.Must).Take(most - chosen.Count));
        // good news comes one at a time: a month has one scene with nothing in it to decide
        var glad = chosen.Where(x => !x.Must && !x.Sell && x.Choices.Count == 1).Skip(1).ToList();
        chosen.RemoveAll(glad.Contains);
        // the queue's order is the morning's own, but nobody who must be seen is last
        var order = chosen.Where(x => !x.Must).Select(x => (x, k: _rng.Next())).OrderBy(t => t.k).Select(t => t.x).ToList();
        order.InsertRange(0, must);
        // the last morning has an order of its own
        S.Queue.AddRange((Year == 1906 ? order.OrderBy(x => x.Id, StringComparer.Ordinal) : order.AsEnumerable()).Select(x => x.Id));
        PutUp();
    }

    public string Fill(string text) => Fill(text, null);

    private string Fill(string text, Remedy? r)
    {
        var t = text.Replace("{dr}", Doctor).Replace("{DR}", Doctor.ToUpperInvariant()).Replace("{putby}", Money(S.PutBy)).Replace("{debt}", Money(S.Debt)).Replace("{cash}", Money(S.Cash)).Replace("{early}", Rules > 1 ? Space + T("Whatever I’ve had by the autumn, I take a tenth off. It’s a weakness.") : "").Replace("{rent}", Money(S.Rent)).Replace("{newrent}", Money(S.Rent + 750)).Replace("{price:works}", Cents(Price86("works"))).Replace("{price:ward}", Cents(Price86("ward"))).Replace("{price:house}", Cents(Price86("house")));
        if (t.Contains('{', StringComparison.Ordinal)) t = Owing(t);
        if (r != null) t = t.Replace("{remedy}", r.Name);
        if (S.Month >= First87) t = Later(t);
        return t.Replace("{panacea}", S.Remedies[0].Name);
    }

    /// <summary>What can't be said until it's known whether he has been paid.</summary>
    private string Owing(string t) => t
        .Replace("{whose}", S.Debt > 0 ? T("It comes out of Mr. Tuttle’s money.") : T("It comes out of your own, now."))
        .Replace("{ring}", S.Debt > 0 ? Space + T("She has seen the calendar by the stove, with a ring round the twenty-fourth. “We know you’ve your own.”") : Space + T("“We heard you’d paid yours,” she says. “It was in the paper.”"))
        .Replace("{nouse}", S.Flags.Contains("b_lives") ? T("It’s no use to anybody in the back. The still talks over it.") : T("It’s no use to me at home, I’m never there."))
        .Replace("{left20}", S.Cash - 2000 >= 1500 && Rules > 1 ? F($"It would leave you {Money(S.Cash - 2000)} to print with, and live on.") : T("It would leave you very little to print with."))
        .Replace("{due}", S.Debt > 0 ? T("Mr. Tuttle’s is due in a month.") : T("Nobody’s is due but theirs."))
        .Replace("{havent}", S.Cash >= 4000 ? T("You have.") : S.Cash < 1000 && Rules > 1 ? T("It’s true, for once.") : T("You very nearly haven’t."))
        .Replace("{paper}", S.Debt > 0 ? F($"He unfolds the paper on your counter, and turns it round so that you can read it. It says {Money(S.Debt)}. In the till there is {Money(S.Cash)}.") : T("He puts his hand in his coat for the paper, and it isn’t there. It hasn’t been there for some time. He pats the place."));

    public static string Money(int cents) => cents < 0 ? "−" + Money(-cents) : cents % 100 == 0 ? $"${(cents / 100).ToString("#,0", CultureInfo.InvariantCulture)}" : $"${(cents / 100).ToString("#,0", CultureInfo.InvariantCulture)}.{cents % 100:00}";

    public List<Option> Options()
    {
        var s = Scene;
        var list = new List<Option>();
        if (s == null) return list;
        if (s.Sell)
            foreach (var r in S.Remedies.Where(r => r.Made && !r.Powder))
                list.Add(new Option("sell:" + r.Id, F($"Sell {Him(s)} the {Short(r)}"), SaleNote(s.Who, r, s.Sex), r.Id, false, ""));
        foreach (var c in s.Choices)
        {
            var shut = Short(c);
            if (shut == null && !Holds(c.When)) continue;
            var warn = "";
            if (c.Ask)
            {
                var last = LastWaiting();
                warn = last == null ? "" : CanAskFreely ? (FreeAsks - S.Asked > 1 && !(S.Flags.Contains("minds") && S.Asked == 0 && FreeAsks == 2) ? F($"You can ask {Count(FreeAsks - S.Asked)} things this morning, and nobody will leave.") : S.Flags.Contains("minds") && S.Asked == 0 ? T("With Mrs. Bradford at the door you can ask two things, and nobody will leave.") : S.Asked > 0 ? T("You can ask one thing more, and nobody will leave.") : T("You can ask one thing this morning, and nobody will leave.")) : F($"{C.CastBy[last].Name} will not wait.");
            }
            // a door more than the boy can get round to is still worth having, but it's as well to know
            if (Year == 1886 && c.Do.Any(d => d.StartsWith("door ", StringComparison.Ordinal)) && Served >= S.Reach) warn = F($"The boy goes to {Count(S.Reach)} already, and that’s all he can do.");
            list.Add(new Option(c.Id, Fill(c.Label), Fill(c.Note), null, c.Ask, warn, shut));
        }
        // whoever has come has to be given something to press
        // (the cheapest, if there's nothing else, and the till can owe itself the rest)
        if (list.Count > 0 && list.All(o => o.Shut != null) && s.Choices.Where(c => Holds(c.When)).MinBy(Price) is { } least) list = list.Select(o => o.Id == least.Id ? o with { Shut = null } : o).ToList();
        return list;
    }

    /// <summary>What Mr. Tuttle takes off for having a thing early: a tenth of whatever he's had before the autumn. It's a weakness.</summary>
    public const int EarlyTo = 9;
    private bool Early1(double debt) => Rules > 1 && Year == 1885 && S.Month <= EarlyTo && !S.Flags.Contains("buying") && debt > 0;
    /// <summary>What comes off the note besides, for paying so much of it.</summary>
    private int Off(int cents, int debt) => !Early1(debt) || cents <= 0 ? 0 : cents >= PayOffOf(debt) ? debt - cents : Math.Min(debt - cents, cents / 10);
    /// <summary>What it would take, to have done with him.</summary>
    private int PayOff => PayOffOf(S.Debt);
    private int PayOffOf(int debt) => Early1(debt) ? (debt * 10 + 10) / 11 : debt;

    /// <summary>Why something can't be paid for: null, if it can, or if it isn't only the money. "Seventy dollars. You’ve $65.33."</summary>
    private string? Short(ChoiceDef c)
    {
        if (Rules < 2 || Year > 1887) return null;
        static bool Money1(string name) => name is "cash" or "f.canpay";
        var wants = 0;
        if (!Holds(c.When))
        {
            // some way of its being so but for the till
            foreach (var or in c.When!.Split('|'))
            {
                var terms = or.Split('&').Select(t => t.Trim()).ToList();
                if (terms.Any(t => !Money1(Conditions.Names(t).First()) && !Conditions.Holds(t, Value)) || terms.Any(t => t is "!f.canpay")) continue;
                foreach (var t in terms.Where(t => !Conditions.Holds(t, Value))) wants = Math.Max(wants, t.StartsWith("cash>=", StringComparison.Ordinal) ? (int)(double.Parse(t[6..], Inv) * 100) : t == "f.canpay" ? PayOff : 0);
            }
            if (wants == 0) return null;
        }
        wants = Math.Max(wants, Price(c));
        return wants > 0 && S.Cash < wants ? F($"{(wants % 100 != 0 ? Money(wants) : wants == 100 ? T("One dollar") : F($"{Cap(Count(wants / 100))} dollars"))}. You’ve {(S.Cash > 0 ? Money(S.Cash) : T("nothing"))}.") : null;
    }

    /// <summary>What a choice takes out of the till, there and then.</summary>
    private int Price(ChoiceDef c)
    {
        var sum = 0;
        foreach (var w in c.Do.Select(e => e.Split(' ')))
            sum += w[0] switch { "cash" => -(int)double.Parse(w[1], Inv), "pay" => Math.Min((int)double.Parse(w[1], Inv), PayOff), "payall" => PayOff, _ => 0 };
        return Math.Max(0, sum);
    }

    private string? LastWaiting() => S.Queue.Skip(S.At + 1).Select(q => C.SceneBy[q]).LastOrDefault(x => !x.Must)?.Who;
    private string Him(SceneDef s) => (s.Sex ?? C.CastBy[s.Who].Sex) switch { "he" => T("him"), "she" => T("her"), _ => T("them") };
    public string Short(Remedy r) => r.Id switch { "panacea" => T("Panacea"), "syrup" => T("syrup"), "powder" => T("powder"), _ => T("bitters") };

    /// <summary>What the proprietor knows, handing it over: what is in it, who it is for, and how the last one went.</summary>
    private string SaleNote(string who, Remedy r, string? sex)
    {
        var body = BodyOf(who);
        var c = C.CastBy[body];
        var p = P(body);
        var o = r.Opiate;
        var he = (sex ?? c.Sex) switch { "he" => T("He"), "she" => T("She"), _ => T("They") };
        var frame = c.Frame;
        if (p.LastRemedy != null && p.Harm >= 2 && o > 0) return F($"{he} was hard to wake after the last.");
        if (p.Weaker && o > 0 && o < 2) return T("It is not what it was, and it will be noticed.");
        // coca is not opium, and doesn't do what opium does
        if (r.Has("coca") && !r.Has("laudanum")) return frame == "infant" ? T("There is coca in it. His heart will go like a bird’s.") : F($"There is coca in it. {he} won’t feel tired until Thursday.");
        if (frame == "infant")
            return o == 0 ? r.Has("spirit") ? F($"There is spirit in it. {he} will be quiet a little while.") : T("There is nothing in it to hurt him, and little to help.")
                : o < 2 ? T("There is opium in it. He will sleep.") : o < 4 ? T("He will sleep a long time. It was not made for infants.") : T("It would put a grown man on the floor.");
        if (p.Tolerance > 2 && o > 0) return o >= p.LastOpiate ? T("It takes that much now.") : T("Less than the last. It will be felt.");
        if (o >= 6) return frame == "frail" ? F($"It is very strong, and {he.ToLowerInvariant()} is not.") : T("It is very strong.");
        if (o >= 2) return frame == "frail" ? T("It will stop the pain, and a good deal else.") : T("It will do what it says. They come back for it.");
        if (o > 0) return T("A little opium. Enough to be glad of.");
        if (c.Complaint is "cough" or "consumption") return r.Sum(d => d.Cough) >= 3 ? T("It eases a cough. That is all it does.") : r.Has("horehound") ? T("It eases a cough, a little.") : T("It will warm the throat, no more.");
        if (c.Complaint == "stomach" && r.Has("bitter")) return T("It will settle the stomach. Honestly.");
        if (r.Has("spirit")) return r.Pours["spirit"] >= 8 ? T("It is mostly spirit. It will be felt, and forgotten.") : T("There is spirit in it. It will be felt, and forgotten.");
        return T("It will do no harm. It will do very little.");
    }

    /// <summary>What was said in answer, for the screen to show before the next person steps up.</summary>
    public string? Reply { get; private set; }
    /// <summary>A line taken down at the counter just now, if there was one.</summary>
    public LineDef? Taken { get; private set; }
    /// <summary>Who left the queue just now rather than wait.</summary>
    public string? LeftQueue { get; private set; }

    public bool Choose(string id)
    {
        var s = Scene;
        if (s == null || Options().All(o => o.Id != id || o.Shut != null)) return false;
        Log("choose", id);
        Reply = null; Taken = null; LeftQueue = null; RightStamp = null;
        var had = _other;
        var label = Options().First(o => o.Id == id).Label;
        _why = NameOf(s);
        _card = "";
        if (!_midScene) { Enter(s); }
        _why = F($"{NameOf(s)}: {label}");
        _card = label;
        _doing = s.Who;
        if (id.StartsWith("sell:", StringComparison.Ordinal))
        {
            var r = Remedy(id[5..])!;
            var body = BodyOf(s.Who);
            S.Sales.Add(new Sale(S.Month, body, r.Id, r.Opiate, r.Price));
            S.Owed["sale:" + body] = 1;
            _handed.Add(_sold[body] = new Handed(r.Id, r.Opiate, r.Habit, r.Price, CostOf(r)));
            // it goes in the till when it's said to
            if (Rules > 1) { Till(r.Price, _why); S.TakenToday += r.Price; }
            SoldRight(s.Who, body, r);
            Reply = Fill(s.SellReply, r);
            foreach (var e in s.SellDo) Do(e);
            Enter(s, F($"Sold {Him(s)} the {Short(r)}"), had);
            Next();
            return true;
        }
        var c = s.Choices.First(x => x.Id == id);
        foreach (var e in c.Do) Do(e);
        Enter(s, Fill(c.Label), had);
        Reply = Fill(c.Reply);
        if (c.Ask)
        {
            if (!CanAskFreely && LastWaiting() is { } last)
            {
                var i = S.Queue.FindLastIndex(q => !C.SceneBy[q].Must);
                if (i > S.At) S.Queue.RemoveAt(i);
                S.Walked.Add(last);
                LeftQueue = last;
                var b = BodyOf(last);
                Trust(last, -1, F($"{Plain(last)}: wasn’t waited for"));
                if (P(b).Habit >= 3 || C.CastBy[b].Complaint != "none") _toFeeney.Add(b);
            }
            S.Asked++;
            S.HasAsked = true;
        }
        if (c.Then != null)
        {
            if (S.Visiting != null) S.Visiting = c.Then; else S.Queue[S.At] = c.Then;
            _midScene = true;
            S.Seen.Add(c.Then);
            foreach (var e in C.SceneBy[c.Then].Do) Do(e);
        }
        else Next();
        return true;
    }

    /// <summary>The month's bottles, by whoever they were for; and all of them, since two strangers are two people.</summary>
    private readonly Dictionary<string, Handed> _sold = new();
    private readonly List<Handed> _handed = new();

    private void Enter(SceneDef s)
    {
        S.Seen.Add(s.Id);
        P(s.Who).Visits++;
        P(s.Who).LastVisit = S.Month;
        _midScene = true;
        foreach (var e in s.Do) Do(e);
    }

    /// <summary>Writes down whatever has gone out of the till since, or come into it, and who it was over.</summary>
    private void Enter(SceneDef s, string what, int had) { if (_other != had) S.Petty.Add(new Petty(S.Month, s.Name ?? C.CastBy[s.Who].Name, what, _other - had)); }

    private Phase AfterCounter => Year switch { 1885 => Phase.Desk, 1886 => Phase.Round, 1887 => Phase.Post, _ => Phase.Label };

    private void Next()
    {
        if (S.Visiting != null)
        {
            S.Visiting = null;
            _midScene = false;
            // a year is written up when what had to be decided in it has been
            if (S.Phase == Phase.Years) Ledger[^1] = Ledger[^1] with { Remark = First("year:" + Year) };
            if (S.Phase == Phase.Reader) S.Phase = Phase.Closed;
            return;
        }
        S.At++;
        _midScene = false;
        if (S.At < S.Queue.Count) return;
        if (Year == 1887) ToTheSack(); else S.Phase = AfterCounter;
    }

    /// <summary>The card that has been pressed, in its own words, while what it does is being done.</summary>
    private string _card = "", _doing = "";

    /// <summary>What a scene comes of, if it comes of something that was done: "January: “Give her the chair by the stove.”" Null, if it doesn't.</summary>
    public string? Because(SceneDef s)
    {
        if (!s.Recalls) return null;
        foreach (var or in s.When.Split('|').Where(or => Conditions.Holds(or, Value)))
            foreach (var term in or.Split('&').Select(t => t.Trim()).Where(t => t.StartsWith("f.", StringComparison.Ordinal)))
                if (Conditions.Names(term).First()[2..] is var flag && Remembered.Contains(flag) && S.Since.TryGetValue(flag, out var was))
                {
                    var when = YearOf(was.Month) > 1887 ? $"{YearOf(was.Month)}" : YearOf(was.Month) == Year ? T(MonthNames[Of(was.Month)]) : F($"{T(MonthNames[Of(was.Month)])}, {YearOf(was.Month):0000}");
                    // if it was somebody else that it was done for, it's said who
                    return was.Who.Length > 0 && was.Who != s.Who && was.Who != "stranger" ? F($"{when}, {Plain(was.Who)}: {Quoted(was.Card)}") : F($"{when}: {Quoted(was.Card)}");
                }
        return null;
    }

    private static string Quoted(string card) => card.StartsWith('“') ? card : F($"“{card.TrimEnd('.', '。')}.”");

    // ---------- conditions and effects ----------

    public bool Holds(string? when) => Conditions.Holds(when, Value);

    public double Value(string name)
    {
        double B(bool b) => b ? 1 : 0;
        var lastAd = S.Ads.LastOrDefault(a => a.Month == S.Month - Step);
        switch (name)
        {
            case "month": return S.Month;
            case "cash": return S.Cash / 100.0;
            case "debt": return S.Debt / 100.0;
            case "talk": return S.Talk;
            // what the till lacks of the note
            case "short": return Math.Max(0, S.Debt - S.Cash) / 100.0;
            case "spirit": return B(S.Remedies.Any(r => r.Has("spirit")));
            case "name": return S.GoodName;
            case "dead": return S.Deaths.Count(d => d.Of == "bottle");
            case "babies": return S.Deaths.Count(d => d.Of == "bottle" && Infant(d));
            case "ads": return S.Ads.Count;
            case "lies": return S.Ads.Count(a => a.Lie || a.QuoteLie);
            case "opiate": return S.Remedies.Where(r => r.Made && !r.Powder).Select(r => r.Opiate).DefaultIfEmpty(0).Max();
            case "sent": return S.People.Values.Sum(p => p.Feeney);
            case "coca": return B(S.Remedies.Any(r => r.Has("coca")));
            case "horehound": return B(S.Remedies.Any(r => r.Has("horehound")));
            case "clean": return B(S.Remedies.Any(r => r.Made && !r.Narcotic));
            case "asked": return S.Asked;
            // since the New Year of 1886
            case "dead86": return S.Deaths.Count(d => d.Of == "bottle" && d.Month > LastMonth);
            case "babies86": return S.Deaths.Count(d => d.Of == "bottle" && d.Month > LastMonth && Infant(d));
            case "refused": return S.Doors.Values.Count(d => !d.Open);
            case "lies86": return S.Ads.Count(a => (a.Lie || a.QuoteLie) && a.Month > LastMonth);
            case "behind": return S.Doors.Values.Sum(d => d.Dead);
            case "served": return S.Doors.Values.Count(d => d.Editions > 0);
            case "sending": return Served;
            case "shut": return ShutLast.Count;
            case "looks": return S.Doors.Values.Sum(d => d.Looks);
            case "putby": return S.PutBy / 100.0;
            case "rules": return Rules;
            case "capacity": return S.Capacity;
            // by post: the grains in a paper; how many letters came, and how many people have written; and how many of them the post has killed
            case "white": return Grains;
            case "letters": return Letters;
            case "names": return S.Names;
            case "far": return FarDead;
            case "returned": return Back;
            case "told": return S.Far.Count - Back;
            // the dead with a name, whether they were met or only heard of; and those of the years after 1887, who are a figure
            case "named": return S.Deaths.Count(d => d.Of == "bottle") + S.Far.Count - Back;
            case "after": return _far;
            case "lately": return LastSort?.Holes.Sum(h => h.Dead) ?? 0;
            case "opened": return S.Opened.Count;
            case "byhand": return S.Mail.Values.Count(m => m.How.StartsWith("hand", StringComparison.Ordinal));
            case "holes": return S.Holes;
            case "eased": return S.Eased;
            case "sold": return S.Sold;
            case "wrote": return S.Wrote;
            // the most a day that any printed letter tells them to take
            case "day": return LastSort is { } ls0 ? ls0.Holes.Max(h => C.AnswerBy[h.Answer].Take) * ls0.White : 0;
            case "dropsopiate": return Drops.Opiate;
            case "all": return S.Deaths.Count(d => d.Of == "bottle") + S.Doors.Values.Sum(d => d.Dead) + FarDead;
            case "firm": return _size;
            case "last.any": return B(lastAd != null);
            case "last.lie": return B(lastAd is { } l && (l.Lie || l.QuoteLie));
            case "last.size": return lastAd?.Size ?? -1;
        }
        var i = name.IndexOf('.');
        if (i < 0) throw new InvalidOperationException($"unknown condition \"{name}\"");
        string head = name[..i], tail = name[(i + 1)..];
        switch (head)
        {
            // whether the till covers the note: asked on Christmas Eve
            case "f" when tail == "canpay": return B(S.Cash >= PayOff);
            case "f": return B(S.Flags.Contains(tail));
            // how many houses: this one, and those along the row
            case "houses" when tail == "all": return Houses;
            // what was bought to do it all for, whichever year that was
            case "own": return B(Owned(tail));
            // somebody's words, printed over a bottle with opium in it
            case "misused": return S.Ads.Count(a => a.Quote == tail && a.Opiate >= 1);
            case "printed": return S.Ads.Count(a => a.Headline == tail || a.Claim == tail || a.Quote == tail);
            case "last": return B(lastAd != null && (lastAd.Headline == tail || lastAd.Claim == tail || lastAd.Quote == tail || lastAd.Audience == tail));
            case "r": return B(Remedy(tail) is { Made: true });
            // what is in one bottle, whatever is in the others: pours of opium, and whether there is nothing in it that anybody could mind
            case "opium": return Remedy(tail)?.Pours.GetValueOrDefault("laudanum") ?? 0;
            case "plain": return B(Remedy(tail) is { Made: true } bare && !bare.Narcotic && !bare.Has("spirit"));
            case "slot": return B(Remedy(tail) != null);
            case "line": return B(S.Lines.Contains(tail));
            case "open": return B(S.Doors.TryGetValue(tail, out var o) && o.Open);
            case "at": return B(S.Doors.TryGetValue(tail, out var at) && at.Remedy != null);
            // as "at", or stopped only this morning, with the last lot still on the shelf
            case "stock": return B(S.Doors.TryGetValue(tail, out var sk) && (sk.Remedy != null || sk.Editions > 0 && sk.Changed == S.Month));
            case "sent": return S.Doors.TryGetValue(tail, out var st) ? st.Editions : 0;
            // how many of the lots that went to a door had opium in them
            case "strong": return S.Doors.TryGetValue(tail, out var sr) ? sr.Strong : 0;
            case "proof": return S.Doors.TryGetValue(tail, out var pf) ? pf.Proof : 0;
            case "strength": return S.Doors.TryGetValue(tail, out var sg) ? sg.Opiate : 0;
            case "spirit": return B(S.Doors.TryGetValue(tail, out var sp) && sp.Spirit);
            case "coca": return B(S.Doors.TryGetValue(tail, out var cc) && cc.Coca);
            case "lost": return S.Doors.TryGetValue(tail, out var ls) ? ls.Dead : 0;
            case "seen": return S.Doors.TryGetValue(tail, out var sn) ? sn.Looks : 0;
            // whether the last bottle that went to a door is one that anybody would feel
            case "felt": return B(S.Doors.TryGetValue(tail, out var fe) && fe.Felt);
            case "left": return B(S.Doors.TryGetValue(tail, out var le) && le.Left);
            case "bought": return B(S.Bought.Contains(tail));
            case "hand": return B(S.Mail.TryGetValue(tail, out var mh) && mh.How.StartsWith("hand", StringComparison.Ordinal));
            case "unopened": return B(S.Mail.TryGetValue(tail, out var ms) && !ms.Opened);
            case "got": return B(S.Mail.ContainsKey(tail));
            case "word": return B(S.Words.Contains(tail));
            case "hole": return B(LastSort is { } hs && hs.Holes.Any(h => h.Word == tail));
            // what was sent, to a letter, or to a word
            case "powder" or "drops" or "doctor" or "kind" or "leave" or "tonight":
                return B(S.Mail.TryGetValue(tail, out var mg) ? C.AnswerBy.TryGetValue(mg.How, out var ga) && ga.Sends == head : LastSort is { } hw && hw.Holes.Any(h => h.Word == tail && C.AnswerBy[h.Answer].Sends == head));
            case "answer": return B(LastSort is { } an && an.Holes.Any(h => h.Answer == tail));
        }
        if (!S.People.TryGetValue(head, out var p)) throw new InvalidOperationException($"unknown condition \"{name}\"");
        return tail switch
        {
            "alive" => B(p.Alive),
            "dead" => B(!p.Alive),
            "gone" => B(p.Gone),
            "harm" => p.Harm,
            "habit" => p.Habit,
            "trust" => p.Trust,
            "bottles" => p.Bottles,
            "strong" => p.Strong,
            "since" => S.Month - p.LastSold,
            "opiate" => p.LastOpiate,
            "weaker" => B(p.Weaker),
            "feeney" => p.Feeney,
            "visits" => p.Visits,
            "ofbottle" => B(p.DiedOf == "bottle"),
            "offeeney" => B(p.DiedOf == "feeney"),
            "ofillness" => B(p.DiedOf == "illness"),
            _ => throw new InvalidOperationException($"unknown condition \"{name}\""),
        };
    }

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>One effect, as the content writes it: "cash -200", "trust kraus 2", "flag boiled", "line mercy", "news clock" ...</summary>
    private void Do(string effect)
    {
        var w = effect.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double N(int i) => double.Parse(w[i], Inv);
        switch (w[0])
        {
            case "cash": Till((int)N(1), _why); _other += (int)N(1); break;
            case "pay": Repay(Math.Min((int)N(1), PayOff)); break;
            case "payall": Repay(PayOff); break;
            case "debt": Owe((int)N(1), _why); break;
            // the till goes first, and the ward makes up the rest
            case "forgive": Repay(Math.Min(S.Cash, S.Debt)); Owe(-S.Debt, T("The ward")); break;
            case "rent": Costs((int)N(1), _why); break;
            case "trust": Trust(w[1], (int)N(2), _why); break;
            case "habit": Habit(w[1], P(w[1]).Habit + N(2), _why); break;
            case "harm": Harm(w[1], P(w[1]).Harm + (int)N(2), _why); break;
            case "bottles": P(w[1]).Bottles += (int)N(2); if (P(w[1]).LastOpiate >= 1) P(w[1]).Strong += (int)N(2); break;
            case "flag": if (S.Flags.Add(w[1]) && _card.Length > 0) S.Since[w[1]] = (S.Month, _card, _doing); break;
            case "unflag": S.Flags.Remove(w[1]); break;
            case "talk": Talk(Math.Clamp(S.Talk + N(1), 0, 100), _why); break;
            case "name": Name(Math.Clamp(S.GoodName + N(1), 0, BestName), _why); break;
            case "line": if (!S.Lines.Contains(w[1])) { S.Lines.Add(w[1]); Taken = C.LineBy[w[1]]; } break;
            case "news": if (!S.News.Contains(w[1])) S.News.Add(w[1]); break;
            case "gone": P(w[1]).Gone = true; break;
            case "feeney": _toFeeney.Add(w[1]); break;
            case "verdict": _verdict = w[1]; if (Rules > 1) Verdict(); break;
            case "slot": Slot(w[1]); break;
            case "death": S.Deaths.Add(new Death(S.Month, null, T(effect[6..]), "bottle", "mothers")); break;
            case "door": D(w[1]).Open = true; break;
            // every one of these is said to somebody
            case "stop": if (D(w[1]).Remedy != null) D(w[1]).Changed = S.Month; D(w[1]).Remedy = null; S.Flags.Add("word_" + w[1]); break;
            case "more": D(w[1]).Dozens += (int)N(2); break;
            case "capacity": S.Capacity += (int)N(1); break;
            case "reach": S.Reach += (int)N(1); break;
            case "bought": S.Bought.Add(w[1]); break;
            case "hole": S.Holes++; break;
            case "word": if (!S.Words.Contains(w[1])) S.Words.Add(w[1]); break;
            case "lamp": S.Lamp += (int)N(1); break;
            // somebody that the shop was told of: "far Altoona, Penna. | voss"
            case "far": var at = effect[4..].Split(" | "); S.Far.Add(new Far(S.Month, T(at[0]), "powder", "", C.Copy["told:" + at[1]][0])); break;
            case "grow": _grow += N(1); break;
            case "size": _size *= N(1); break;
            case "per": _per *= N(1); break;
            default: throw new InvalidOperationException($"unknown effect \"{effect}\"");
        }
    }

    private int _other, _paid;

    /// <summary>Something off what Mr. Tuttle is owed, and a line in the Book for it.</summary>
    private void Repay(int cents)
    {
        Till(-cents, F($"{Plain("tuttle")}, on account"));
        var off = Off(cents, S.Debt);
        Owe(-cents, T("Paid back"));
        if (off > 0) Owe(-off, T("A tenth off, for having it early"));
        _paid += cents;
        if (cents != 0) S.Petty.Add(new Petty(S.Month, C.CastBy["tuttle"].Name, T("Paid back"), -cents, true));
    }

    private void Slot(string id)
    {
        if (Remedy(id) != null) return;
        S.Remedies.Add(id == "syrup"
            ? new Remedy { Id = "syrup", Name = F($"Mother {Doctor}’s Syrup"), Price = 25 }
            : new Remedy { Id = "bitters", Name = F($"Dr. {Doctor}’s Bitters"), Price = 50 });
    }

    // ---------- saving ----------

    /// <summary>What's ticked is ticked before anything else is done.</summary>
    private void Log(params string[] w) { Tick(); _log.Add(string.Join("|", w)); }
    public int Actions => _log.Count;

    /// <summary>The year in which whoever is playing came in. Until then somebody else had the shop.</summary>
    public int From { get; private set; } = 1885;
    public bool TakeOver()
    {
        Log("late");
        From = Year;
        return true;
    }
    /// <summary>What somebody who has only just come in should be told, a line or two to each: the people first, and then the rest of it.</summary>
    public List<(string Key, Item Item)> Before() => C.Copy.Keys.Where(k => k.StartsWith("before86:", StringComparison.Ordinal) || Year > 1886 && k.StartsWith("before87:", StringComparison.Ordinal) || Year > 1887 && k.StartsWith("before06:", StringComparison.Ordinal))
        .Select(k => (k[(k.IndexOf(':', StringComparison.Ordinal) + 1)..], Split(First(k)))).ToList();

    /// <summary>The rules that the shop was opened under, which is the number on its saved games.</summary>
    private readonly int _opened;
    public string Save() => JsonSerializer.Serialize(new Saved(_opened, Seed, Doctor, _log));
    private sealed record Saved(int V, string Seed, string Doctor, List<string> Log);

    /// <summary>The same shop, on the first morning of the year that it's in, with everything since then not done.</summary>
    public Game YearAgain()
    {
        var log = _log.Take(_log.FindLastIndex(l => l == "year" || l.StartsWith("year|", StringComparison.Ordinal)) + 1).ToList();
        return Load(JsonSerializer.Serialize(new Saved(_opened, Seed, Doctor, log)))!;
    }

    /// <summary>Plays a saved game's actions again. Null if it isn't one, or no longer plays the same.</summary>
    public static Game? Load(string json)
    {
        try
        {
            var s = JsonSerializer.Deserialize<Saved>(json);
            if (s is not { V: >= 1 and <= Latest }) return null;
            var g = new Game(s.Seed, s.Doctor, rules: s.V);
            foreach (var line in s.Log)
            {
                var w = line.Split('|');
                var ok = w[0] switch
                {
                    "mix" => g.Mix(w[1], w[2].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=')).ToDictionary(p => p[0], p => int.Parse(p[1], Inv))),
                    "open" => g.Open(),
                    "choose" => g.Choose(w[1]),
                    "press" => g.Press(w[1] == "" ? null : new Copy(w[1], w[2], w[3], w[4] == "" ? null : w[4], int.Parse(w[5], Inv))),
                    "turn" => g.Turn(),
                    "answer" => g.Answer(w[1]),
                    "year" => g.NextYear(w.Length > 1 ? int.Parse(w[1], Inv) : 1),
                    "send" => g.Send(w[1], w[2] == "" ? null : w[2]),
                    "look" => g.Look(w[1]),
                    "buy" => g.Buy(w[1]),
                    "order" => g.TakeOrder(w[1] == "take"),
                    "evening" => g.Evening(w[1], w.Length > 2 ? w[2] : ""),
                    "putby" => g.PutBy(int.Parse(w[1], Inv)),
                    "leave" => g.LeaveIt(),
                    "aim" => g.Aim(w[1]),
                    "settle" => g.Settle(int.Parse(w[1], Inv)),
                    "desk" => g.ToDesk(),
                    "round" => g.ToRound(),
                    "shut" => g.ShutDoors(w[1] == "" ? [] : w[1].Split(',')),
                    "letter" => g.OpenLetter(w[1]),
                    "reply" => g.AnswerLetter(w[1]),
                    "hole" => g.SetHole(int.Parse(w[1], Inv), w[2], w[3]),
                    "list" => g.TheList(w[1].Split(',')),
                    "on" => g.On(),
                    "late" => g.TakeOver(),
                    "finish" => g.Finish(w[1], w[2], w[3]),
                    _ => false,
                };
                if (!ok) return null;
            }
            return g;
        }
        catch (Exception e) when (e is JsonException or FormatException or IndexOutOfRangeException or KeyNotFoundException) { return null; }
    }
}
