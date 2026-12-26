using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>Something sensible to do next, and why; and the screens that it belongs on. Met, once it's been done.</summary>
public sealed class Hint
{
    public required string Id { get; init; }
    public required int Rank { get; init; }
    public required string Say { get; set; }
    public required string Why { get; set; }
    public required Phase[] On { get; init; }
    public bool Met { get; internal set; }
    internal Func<bool> Is { get; init; } = () => false;
}

public sealed partial class Game
{
    private bool Shelf(string id) => Remedy(id) is { Made: true };
    private Remedy? Strongest => S.Remedies.Where(r => r.Made && !r.Powder && r.Opiate >= 1).OrderByDescending(r => r.Opiate).FirstOrDefault();
    private int DeadLast => LastBook is { } b ? S.Deaths.Count(d => d.Of == "bottle" && d.Person == null && d.Month == b.Month) : 0;
    private Person? Ailing => S.People.Values.Where(p => p.Id != "stranger" && p.Alive && !p.Gone && p.Harm >= 2).OrderByDescending(p => p.Harm).FirstOrDefault();
    /// <summary>Whose time of year it is.</summary>
    public string InSeason => Of(S.Month) switch { <= 3 or >= 10 => "cough", 4 or 5 => "workers", _ => "mothers" };

    /// <summary>The door that would pay best of those that nothing goes to, and that no word's been given about; for a bottle with nothing in it that anybody could mind.</summary>
    public (DoorDef Door, Remedy Bottle, int Worth)? BestDoor()
    {
        if (Year != 1886 && Year != 1887) return null;
        (DoorDef, Remedy, int)? best = null;
        foreach (var d in Doors.Where(d => D(d.Id) is { Remedy: null, Shut: false } && !S.Flags.Contains("word_" + d.Id)))
            foreach (var r in S.Remedies.Where(r => r.Made && !r.Powder && !r.Narcotic))
                if (Refusal(d.Id, r.Id) == null && Worth(d.Id, r.Id) is var w && w > 0 && (best == null || w > best.Value.Item3)) best = (d, r, w);
        return best;
    }

    /// <summary>The door that the map should open on: somebody's dying behind it; or nothing goes there, and it would pay; or nobody's looked. Null if they're all as they should be.</summary>
    public string? DoorFirst => Year is not (1886 or 1887) ? null : (Doors.Where(d => D(d.Id) is { Remedy: not null, Dead: > 0, Opiate: >= 1 }).OrderByDescending(d => D(d.Id).Dead).FirstOrDefault() ?? BestDoor()?.Door
        ?? Doors.Where(d => CanLook(d.Id)).OrderBy(d => D(d.Id).Looks).FirstOrDefault() ?? Doors.FirstOrDefault(d => D(d.Id).Remedy != null))?.Id;

    /// <summary>What would be sensible now, the most sensible first. Nothing here touches the game, and no dice are thrown.</summary>
    public List<Hint> Hints()
    {
        var l = new List<Hint>();
        // (what's said is only worked out if it's going to be)
        void Add(string id, int rank, bool when, Func<string> say, Func<string> why, Func<bool>? met, params Phase[] on) { if (when) l.Add(new Hint { Id = id, Rank = rank, Say = say(), Why = why(), On = on, Is = met ?? (() => false) }); }
        if (Year > 1887) return l;
        var big = Big();
        var month = S.Month;
        var ad = S.Ads.LastOrDefault(a => a.Month == month - Step);
        bool Printed(Func<Ad, bool>? how = null) => S.Ads.Any(a => a.Month == month && (how == null || how(a)));
        bool Pressed() => S.Books.Any(b => b.Month == month);
        string Whom(string a) => a switch { "cough" => T("coughs"), "mothers" => T("mothers"), _ => T("men who work out of doors") };
        var strong = Strongest;
        var owes = S.Debt;

        if (Year <= 1886)
        {
            // who is in danger comes before money
            if (Ailing is { } ill)
            {
                var (who, harm) = (ill.Id, ill.Harm);
                var ask = who == "thomas" ? "ellsworth" : who;
                Add("ailing", 100, strong != null, () => who == "thomas" ? F($"Don’t sell {Plain(ask)} anything with opium in it.") : F($"Don’t sell {Plain(who)} anything with opium in it."), () => harm >= 3 ? T("The next one could be the last.") : C.CastBy[who].Sex == "he" ? T("It was hard to wake him after the one before.") : T("It was hard to wake her after the one before."), () => P(who).Harm < 2, Phase.Mix, Phase.Counter);
            }
            if (strong != null)
            {
                var was = strong.Opiate;
                Add("dead", 90, DeadLast > 0, () => F($"Take a pour of opium out of the {Short(strong)}."), () => F($"{Cap(Count(DeadLast))} died of a bottle last {(Step == 1 ? T("month") : T("time"))}. Two pours do more than twice what one does, and it’s worst for infants."), () => strong.Opiate < was, Phase.Mix, Phase.Counter);
            }
            Add("talk", 80, S.Talk >= CoronerAt && strong != null, () => T("Print something plainer, and let the talk die down."), () => S.Talk >= JuryAt ? T("At this much talk a jury would find against you, whatever was in it.") : T("At this much talk, any death brings the coroner."), () => S.Talk < CoronerAt || Printed(a => C.LineBy[a.Claim].Bold == 0), Phase.Desk, Phase.Counter);
        }
        if (Year == 1885)
        {
            Add("last", 95, month == 11 && S.Cash < S.Debt, () => F($"Find {Cents(S.Debt - S.Cash)} this month."), () => T("He comes on the twenty-fourth of December, and December isn’t counted till the thirty-first."), () => S.Cash >= S.Debt, Phase.Counter, Phase.Desk);
            // on the day, what's true, and nothing that it's too late for
            if (month == LastMonth && S.Debt > 0 && !S.Flags.Contains("free") && !S.Flags.Contains("lost"))
            {
                int find = Math.Max(0, S.Debt - S.Cash), up = WardGives / 100;
                Add("eve", 102, true, () => find == 0 ? F($"Mr. Tuttle’s in today, for {Cents(S.Debt)}. There’s {Cents(S.Cash)} in the till.") : F($"Mr. Tuttle’s in today, for {Cents(S.Debt)}. There’s {Cents(S.Cash)} in the till, and {Cents(find)} wanting."),
                    () => find == 0 ? T("It’s only to be handed over.")
                        : S.Flags.Contains("buying") ? T("The shop is the security. The ward won’t find it for a man who’s buying a house.")
                        : S.GoodName < WardAt ? F($"A ward that thought well of you would find up to {Count(up)} dollars of it. That wants a good name of {WardAt}, and yours is {S.GoodName:0}.")
                        : find <= WardGives ? F($"A ward that thinks well of you will find up to {Count(up)} dollars of it. Yours does: your good name’s {S.GoodName:0}, and it wants {WardAt}.")
                        : F($"The ward thinks well of you, and would find {Count(up)} dollars of it. It hasn’t got more."), () => S.Flags.Contains("free"), Phase.Counter, Phase.Desk);
            }
            Add("poor", 88, S.Cash < 500 && month > 1 && month < LastMonth, () => T("Print a corner this month, or nothing."), () => F($"There’s {Cents(S.Cash)} in the till. What you can’t meet goes on the note, with fifteen cents on every dollar."), () => Pressed() && !Printed(a => a.Size > 0), Phase.Desk, Phase.Counter);
            Add("first", 85, month == 1, () => T("Put a notice in the Gazette. A column is $5."), () => T("It’s how anybody hears of you. A column brings about fifteen."), () => Printed(), Phase.Counter, Phase.Desk);
            Add("syrup", 75, month >= 3 && !Shelf("syrup"), () => T("Put something in the small bottles."), () => T("Two bottles on the shelf bring in a fifth more than one does."), () => Shelf("syrup"), Phase.Counter, Phase.Desk);
            Add("bitters", 75, month >= 6 && Shelf("syrup") && !Shelf("bitters"), () => T("Put something in the square bottles."), () => T("It’s for stomachs, and for people who don’t drink."), () => Shelf("bitters"), Phase.Counter, Phase.Desk);
            Add("ward", 70, month >= 9 && S.GoodName is >= 40 and < WardAt && big.Kind == "note" && big.Pace is Pace.Behind or Pace.Close, () => T("Get a better name. You want sixty."), () => T("If you’re sixty dollars short, or less, on Christmas Eve, a ward that thinks well of you will find it."), () => S.GoodName >= WardAt, Phase.Counter);
            Add("leave", 65, month is >= 5 and <= 11 && S.Debt > 0 && S.Cash >= S.Debt, () => T("You’ve got it. What’s over is yours."), () => T("There’s a hundred dollars to begin the new year on. There’s the deed, if you’d sooner."), () => Pressed() && S.Cash > S.Debt, Phase.Counter);
            Add("early", 64, month is 3 or 7 && Early1(S.Debt) && S.Cash >= 3000, () => T("Give Mr. Tuttle something on account, if it can be spared."), () => T("He takes a tenth off whatever he has before the autumn. You’d want enough left for the page."), () => S.Debt < owes, Phase.Counter);
            Add("ask", 60, month <= 3 && !S.HasAsked, () => T("Ask somebody something. The first question of a morning is free."), () => T("What they tell you can go in the paper, and they think better of you."), () => S.HasAsked, Phase.Counter);
        }
        if (Year <= 1886)
        {
            Add("printed", 68, month > 1 && ad == null && LastBook is { Month: > 1 } && Usual(null) is { } some && Enumerable.Range(0, SizesNow.Length).Any(z => CanAfford(z) && SizeOfIt(z, some.Remedy, some.Headline, some.Claim, some.Quote).Clears >= 0), () => T("Print something."), () => T("You didn’t, last time, and only whoever was passing came in."), () => Printed(), Phase.Desk, Phase.Counter);
            Add("words", 62, ad is { Quote: null } && Lines("quote").Any(q => Uses(q.Id) == 0 && !Past(q)), () => T("Put somebody’s own words in the notice."), () => T("It’s believed a third more, the first time."), () => Printed(a => a.Quote != null), Phase.Desk, Phase.Counter);
            Add("stale", 58, ad != null && Uses(ad.Headline) >= 2 && Lines("headline").Any(h => Uses(h.Id) == 0 && Season(h.Audience == "" ? "everyone" : h.Audience) >= 0.75), () => T("Use a headline that you haven’t used."), () => T("Each time that one is printed again, a fifth fewer stop to read it."), () => Printed(a => Uses(a.Headline) == 1), Phase.Desk, Phase.Counter);
            Add("ease", 55, month > 1 && strong == null && S.Remedies.Where(r => r.Made && !r.Powder).All(r => r.Sum(d => d.Cough) < 3 && r.Sum(d => d.Stomach) < 3), () => T("Put two or three pours of horehound in something."), () => T("It does ease a cough. They’ll come back for it, and it’s a thing that you could say in print."), () => S.Remedies.Any(r => r.Made && r.Sum(d => d.Cough) >= 3), Phase.Counter, Phase.Desk);
            Add("bigger", 52, ad is { Size: <= 1 } && S.Cash >= 2200 && big.Pace is Pace.Close or Pace.Behind && Usual(null) is { } u && SizeOfIt(2, u.Remedy, u.Headline, u.Claim, u.Quote).Clears >= 0, () => T("Take half the page."), () => F($"It brings about {Count((int)Math.Round((Sizes[2].Reach - Sizes[1].Reach) * 0.7))} more than a column does. It pays by the third month."), () => Printed(a => a.Size == 2), Phase.Desk, Phase.Counter);
            var season = InSeason;
            Add("season", 50, month > 1 && ad?.Audience != season && Lines("headline").Any(h => h.Audience == season && Uses(h.Id) == 0) && !(season == "mothers" && S.Remedies.Any(r => r.Id == "syrup" && r.Opiate >= 1)), () => F($"Talk to the {Whom(season)}. It’s their time of year."), () => season == "workers" ? T("A tenth more of them will read it, till October.") : season == "mothers" ? T("A third more of them will read it, till September.") : T("A quarter more of them will read it, till March."), () => Printed(a => a.Audience == season), Phase.Desk, Phase.Counter);
        }
        if (Year == 1886)
        {
            Add("what", 96, Goal == null, () => T("Decide what the money’s for."), () => T("Mr. Tuttle will be in, and he’ll ask. Whatever you tell him is what the year is for."), () => Goal != null, Phase.Counter);
            if (S.Doors.Values.Where(d => d.Remedy != null && d.Dead > 0 && d.Opiate >= 1).OrderByDescending(d => d.Dead).FirstOrDefault() is { } bad)
            {
                var (id, dead, was) = (bad.Id, bad.Dead, bad.Opiate);
                Add("behind", 88, true, () => F($"Send something weaker to {C.DoorBy[id].Name}, or nothing."), () => F($"{Cap(Count(dead))} dead behind that door, so far."), () => D(id).Remedy is not { } r || Remedy(r)!.Pours.GetValueOrDefault("laudanum") < was, Phase.Round, Phase.Counter);
            }
            Add("doors86", 79, month == First86, () => T("Say yes to somebody else’s shop."), () => F($"The still can make {Count(Capacity)} dozen a month. Your own counter wants about {Count(CounterWants)}."), () => Doors.Any(), Phase.Counter);
            if (BestDoor() is { } b) Add("door", 78, true, () => F($"Send the {Short(b.Bottle)} to {b.Door.Name}."), () => F($"It would clear {Cents(b.Worth)} a month, and {Count(D(b.Door.Id).Dozens)} dozen is within what the still can make."), () => D(b.Door.Id).Remedy != null, Phase.Round, Phase.Counter);
            else if (Served < S.Reach && Doors.FirstOrDefault(d => D(d.Id) is { Remedy: null, Shut: false } && d.Needs is "mild" or "clean" or "spirit" or "dry" && S.Remedies.All(r => r.Powder || !Suits(d.Needs, r))) is { } wants)
                Add("mix", 66, true, () => F($"Mix something that {wants.Name} would take."), () => T("Nothing on the shelf suits them. They’ve said what would."), () => S.Remedies.Any(r => !r.Powder && Suits(wants.Needs, r)), Phase.Round, Phase.Counter);
            if (LastBook is { Turned: > 5 } turned)
            {
                Add("still", 74, !S.Bought.Contains("copper") && S.Cash >= 4500, () => T("Buy the second copper."), () => F($"{Cap(Count(turned.Turned))} people were sent away, because there was none left."), () => S.Bought.Contains("copper"), Phase.Round);
                var made = Capacity;
                Add("hands", 72, S.Bought.Contains("copper"), () => T("Get somebody to mind the still, or send less out."), () => F($"{Cap(Count(turned.Turned))} people were sent away from your own counter, and it’s the counter that pays best."), () => Capacity > made || Committed <= Capacity - CounterWants, Phase.Round);
            }
            Add("owed", 70, S.Debt > 0 && S.Cash > 3000, () => T("Pay Mr. Tuttle what he lent you."), () => T("Nothing can be put by while there’s anything owing."), () => S.Debt <= 0, Phase.Round);
            if (LooksLeft > 0 && Doors.Where(d => D(d.Id) is { Looks: 0, Editions: > 0 }).OrderByDescending(d => D(d.Id).Dead).FirstOrDefault(d => CanLook(d.Id)) is { } see)
                Add("look", 64, true, () => F($"Go and look behind {see.Name}."), () => T("It costs nothing. Whoever never sees you will listen to the next man who calls."), () => D(see.Id).Looks > 0, Phase.Round);
            var (rent, by) = (S.Rent * Step, S.PutBy);
            Add("putby", 60, Goal != null && !GoalDone && S.Debt == 0 && S.Cash > rent + 4500 && month >= 16, () => F($"Put {Cents(Math.Min(GoalCost - by, (S.Cash - rent - 2500) / 500 * 500))} by, for {GoalName}."), () => T("It can’t be spent once it’s put by. The rent is still covered."), () => S.PutBy > by, Phase.Round);
            Add("glass", 45, Buys.Any(x => x.Id == "glass" && x.Cost <= S.Cash) && LastBook != null && LastBook.Bottles + LastBook.Round >= 300 && Repays("glass") != null, () => T("Buy glass by the gross."), () => F($"Two cents on every bottle. At this rate it’s paid for itself in {Count(Repays("glass") ?? 1)} months."), () => S.Bought.Contains("glass"), Phase.Round);
        }
        if (Year == 1887) Hints87(Add, month);
        // once the money's there, there's the rest of the list
        var won = big.Kind is "over" or "wish" || big.Pace == Pace.Done || Year == 1885 && S.Debt <= 0 || Year is 1886 or 1887 && Goal != null && (GoalDone || S.PutBy + S.Cash - S.Debt >= GoalCost);
        if (won && !(Year == 1885 && month == LastMonth))
            foreach (var (a, k) in Six(Year).Select(Marked).Where(a => !a.Done && !a.Lost && !a.Holds).OrderByDescending(a => a.Now / Math.Max(0.01, a.Of)).Select((a, k) => (a, k)))
                if (Open(a) is { } open) Add("list:" + a.Id, 30 - k, true, () => open.Say, () => open.Why, () => S.Ticked.ContainsKey(a.Id), Phase.Counter);
        // when there's nothing pressing, how the year is going: and nobody who's behind the mark is told to go on as he is
        var short1 = big.ToFind > 0 && big.Pace is Pace.Close or Pace.Behind;
        Add("steady", 5, month > 1 && !(Year == 1885 && month == LastMonth && S.Debt > 0), () => short1 ? big.Pace == Pace.Behind || !LikeLast(big.ToFind) ? Step == 1 ? T("Something will have to be different this month.") : T("Something will have to be different this time.") : Step == 1 ? T("A little more than last month would do it.") : T("A little more than last time would do it.")
                : won ? T("There’s nothing that you have to do.") : T("Go on as you are."),
            () => won ? S.Debt > 0 || big.Pace != Pace.Done && big.Kind == "goal" ? T("It’s all there. It’s a good time to be kind, or to be richer.") : T("What you take now is your own.")
                : big.Cost == 0 ? big.Line : short1 || big.ToFind <= 0 || big.Heading < big.Cost ? SumBy(big.ToFind)
                // (what he has had is in it, and it's said that it is)
                : big.Kind is "note" or "deed" && big.Done > 0 ? F($"At this rate he’d have had {Whole(big.Heading)} by then.") : F($"At this rate there’d be {Whole(big.Heading)} by then."), null, Phase.Counter);
        return l.OrderByDescending(h => h.Rank).ToList();
    }

    /// <summary>Whether a little more than last month, every month that's left, would come to it: a third more, or a few dollars.</summary>
    private bool LikeLast(long toFind)
    {
        if (S.Books.LastOrDefault() is not { } b) return true;
        // (what was given away, or came in as a present, isn't to be counted on either way)
        double cleared = b.Net - b.Had + b.Gave, wanted = toFind / (double)Math.Max(1, MonthsLeft) * Step;
        return cleared > 0 && wanted <= Math.Max(cleared * 1.34, cleared + 400);
    }

    /// <summary>Something on the list that isn't done, and how it's got.</summary>
    private (string Say, string Why)? Open(Ambition a) => a.Id switch
    {
        "crowd" => (T("Sell two hundred bottles in one month."), a.Line + Space + T("It’s on the list. It wants half the page, and people who come back.")),
        "own" when S.Flags.Contains("buying") => null,
        "own" => S.Debt > 0 && S.Month is >= 7 and <= 10 ? (T("Have a hundred dollars over; or the deed."), T("It’s on the list. He’d sell the house, when he’s in, for $240, and the shop’s the security.")) : (T("Have a hundred dollars over, on the last day."), a.Line + Space + T("It’s on the list.")),
        "name" => (T("Get your name to sixty."), a.Line + Space + T("The right bottle does it, and a true answer. It’s forgotten by a tenth a month.")),
        "dozens" => (T("Send out forty dozen a month by the barrow."), a.Line + Space + T("It’s on the list.")),
        "doors" => (T("Send to five doors."), a.Line + Space + T("It’s on the list.")),
        "behind" => (T("Look behind three doors."), a.Line + Space + T("It’s on the list. It costs nothing to look.")),
        "trust" => (T("Get three people to trust you with the key."), a.Line + Space + T("It’s on the list.")),
        "free" => (T("Pay for something that doesn’t pay."), a.Line + Space + T("Two of them are on the list.")),
        "letters" => (T("Get eight hundred letters in a quarter."), a.Line + Space + T("It’s on the list.")),
        "till" => (T("Have five hundred dollars in the till, on the last day."), a.Line + Space + T("It’s on the list.")),
        "hand" => (T("Answer ten letters by hand."), a.Line + Space + T("It’s on the list.")),
        "eased" => (T("Send people what does them good."), a.Line + Space + T("Three hundred of them are on the list.")),
        _ => null,
    };

    private delegate void Adds(string id, int rank, bool when, Func<string> say, Func<string> why, Func<bool>? met, params Phase[] on);

    private void Hints87(Adds add, int month)
    {
        var order = Order();
        bool Powders(Hole h) => C.AnswerBy.TryGetValue(h.Answer, out var a) && a.Sends == "powder";
        bool Holed(string word) => Order().Any(h => h.Word == word);
        add("rest", 100, S.Rest.Length == 0, () => T("Put an answer in the last hole."), () => T("Whoever uses none of your words goes there, and the post can’t leave without it."), () => S.Rest.Length > 0, Phase.Post);
        add("aim", 98, AimDue, () => T("Say what the money’s for, this year."), () => T("There are three things that it could be."), () => !AimDue, Phase.Counter);
        add("weigh", 101, S.Flags.Contains("white") && Grains == 0, () => T("Weigh out the powder. Four grains will do it."), () => T("Four stops most headaches. Past five, it begins to stop hearts."), () => Grains > 0, Phase.Post, Phase.Counter);
        add("stairs", 88, S.Words.Contains("STAIRS") && !Holed("STAIRS") && order.Any(Powders), () => F($"Give {T("STAIRS")} a hole, and don’t send it powders."), () => T("Two in three of the weak hearts stop on the stairs, and say so."), () => Holed("STAIRS"), Phase.Post, Phase.Counter);
        add("blue", 87, S.Words.Contains("BLUE") && S.Flags.Contains("blue") && !Holed("BLUE"), () => F($"Give {T("BLUE")} a hole, and tell them to stop."), () => T("It’s the powder that does it. They write again because they can’t leave it off."), () => Holed("BLUE"), Phase.Post, Phase.Counter);
        add("sack", 86, month == First87, () => T("Read a few of them, before you print an answer."), () => F($"There’s a sack of them, behind these people. There’s oil for {Count(S.Lamp + Oil)} evenings: one to read a letter, and one to answer it."), () => S.Opened.Count >= 2, Phase.Counter);
        add("read", 85, S.Phase == Phase.Post && S.Lamp > 0 && S.Sack.Any(id => CanOpen(id) && !IsOpen(id)) && S.Words.Count < 9, () => T("Read some of them."), () => T("Every letter that you open gives you words to sort the others by."), null, Phase.Post);
        if (LastSort is { } last && last.Holes.Sum(h => h.Dead) is > 0 and var dead)
            add("back", 84, true, () => T("Open what the postmasters sent back."), () => F($"{Cap(Count(dead))} of them, last quarter. They say what they were sent, and what they’d asked."), null, Phase.Post, Phase.Counter);
        var stairs = order.FindIndex(h => h.Word == "STAIRS");
        add("order", 82, stairs > 0 && order.Take(stairs).Any(Powders), () => F($"Look for {T("STAIRS")} first."), () => T("A letter goes in the first hole that it has the word for. Half of the weak hearts say HEAD as well."), () => Order().TakeWhile(h => h.Word != "STAIRS").All(h => !Powders(h)), Phase.Post, Phase.Counter);
        add("strong", 80, Grains >= 6, () => T("Weigh out less."), () => F($"It stops {Count((int)Math.Round(HeartStops(Grains) * 100))} weak hearts in a hundred, at this. At four grains it’s fewer than one."), () => Grains < 6, Phase.Post, Phase.Counter);
        var size = Pays87();
        add("notice87", 70, month < Last87, () => size < 0 ? T("Print nothing this quarter, or as little as you can.") : F($"Take a notice in {(size switch { 0 => T("forty newspapers"), 1 => T("two hundred newspapers"), 2 => T("six hundred newspapers"), _ => T("eleven hundred newspapers") })}, for {Cents(Papers[size].Cents)}."), () => size < 0 ? Pays(0) ? T("There’s the rent to come out of the till first.") : T("It wouldn’t come back to you in quarters.") : F($"It’s about {(int)(SizesNow[size].Reach * 0.85 / 50) * 50:#,0} letters, with a quarter in each. They come next time."), () => S.Books.Any(b => b.Month == month) && (size < 0 ? !S.Ads.Any(a => a.Month == month && a.Size > 0) : S.Ads.Any(a => a.Month == month && a.Size == size)), Phase.Desk, Phase.Counter);
        var holes = S.Holes;
        add("hole", 56, Buys.Any(b => b.Id.StartsWith("hole", StringComparison.Ordinal) && b.Cost * 3 <= S.Cash) && S.Words.Count > S.Holes + 2, () => T("Buy another pigeonhole."), () => T("You’ve more words than places to put them."), () => S.Holes > holes, Phase.Post, Phase.Counter);
        var (rent, by) = (S.Rent * Step, S.PutBy);
        add("putby87", 54, Goal != null && !GoalDone && S.Debt == 0 && S.Cash > rent + 9000, () => F($"Put {Cents(Math.Min(GoalCost - by, (S.Cash - rent - 6500) / 1000 * 1000))} by, for {GoalName}."), () => T("It can’t be spent once it’s put by. The rent is still covered."), () => S.PutBy > by, Phase.Post, Phase.Counter);
        add("lamp", 50, Buys.Any(b => b.Id == "lamp" && b.Cost * 4 <= S.Cash), () => T("Buy the second lamp."), () => T("It’s two more evenings, every quarter."), () => S.Bought.Contains("lamp"), Phase.Post, Phase.Counter);
    }

    private List<Hint> _thisMonth = new();
    /// <summary>What was put up this morning: one to three things that would be sensible, and why. Those that have been done are Met.</summary>
    /// <remarks>What they say is worked out again after everything that's done, and one that isn't true any more isn't there any more.</remarks>
    public IReadOnlyList<Hint> ThisMonth
    {
        get
        {
            Tick();
            if (_shownAt == (_log.Count, S.Phase, _thisMonth)) return _shown;
            var now = Hints();
            var live = new List<Hint>();
            // (what was to be done in the last quarter of 1887 isn't still up in 1888)
            foreach (var h in Year > 1887 ? new() : _thisMonth)
            {
                if (!h.Met)
                {
                    if (now.FirstOrDefault(n => n.Id == h.Id) is not { } fresh) continue;
                    (h.Say, h.Why) = (fresh.Say, fresh.Why);
                }
                live.Add(h);
            }
            _shownAt = (_log.Count, S.Phase, _thisMonth);
            return _shown = live;
        }
    }
    private List<Hint> _shown = new();
    private (int, Phase, List<Hint>?) _shownAt;
    /// <summary>Which mornings each was put up on, by their number, and how many there have been.</summary>
    private readonly Dictionary<string, List<int>> _told = new();
    private int _mornings;

    /// <summary>Nobody's told the same thing three times running, unless it can't wait; and how the year is going is only for filling up.</summary>
    private List<Hint> UpNext()
    {
        bool Rested(Hint h)
        {
            if (h.Rank >= 95 || h.Id == "steady" || !_told.TryGetValue(h.Id, out var m)) return true;
            bool Up(int back) => m.Contains(_mornings - back);
            return !(Up(1) && Up(2) || Up(2) && Up(3));
        }
        var all = Hints().Where(h => h.On.Contains(Phase.Counter) && Rested(h)).ToList();
        var up = all.Where(h => h.Id != "steady").Take(3).ToList();
        if (up.Count < 2) up.AddRange(all.Where(h => h.Id == "steady"));
        return up;
    }

    /// <summary>Fixes the month's list, first thing.</summary>
    private void PutUp()
    {
        _thisMonth = UpNext();
        foreach (var h in _thisMonth) { if (!_told.TryGetValue(h.Id, out var l)) _told[h.Id] = l = new(); l.Add(_mornings); }
        _mornings++;
    }

    /// <summary>The one line that belongs on the screen that's up: something of this month's that hasn't been done, or whatever's most sensible here; null if there's nothing.</summary>
    public Hint? HintHere()
    {
        if (S.Phase is not (Phase.Mix or Phase.Counter or Phase.Desk or Phase.Round or Phase.Post)) return null;
        return ThisMonth.FirstOrDefault(h => !h.Met && h.Id != "steady" && h.On.Contains(S.Phase)) ?? Hints().FirstOrDefault(h => h.Id != "steady" && h.On.Contains(S.Phase) && !h.Is());
    }

    /// <summary>What a notice of this size would clear, with the best headline that there is, going by the rack as it stands; or by the drops, if there's nothing on it yet.</summary>
    private double Best87(int size) => Lines("headline").Select(h => Weigh(Mailed, h, null, null) is var w ? Crowd(size, w.Belief, w.Audience) * (S.Rest.Length > 0 ? Each(Mailed, w.Audience) : Clears(C.AnswerBy["a_drops"])) : 0).DefaultIfEmpty(0).Max() - Papers[size].Cents;
    private bool Pays(int size) => Best87(size) > 0;
    /// <summary>The notice that would clear the most, and leave the rent in the till; or -1.</summary>
    private int Pays87() => Enumerable.Range(0, Papers.Length).Where(i => S.Cash >= Papers[i].Cents + S.Rent * 1.5 && Pays(i)).Select(i => (i, Best: Best87(i))).OrderByDescending(x => x.Best).Select(x => x.i).DefaultIfEmpty(-1).First();
}
