using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>A door in the ward that will take bottles by the dozen, and sell them on to people the shop never sees.</summary>
public sealed class DoorDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Street { get; init; }
    /// <summary>Who keeps it, from the cast.</summary>
    public required string Keeper { get; init; }
    /// <summary>What it is, in a line; and what they say they want.</summary>
    public required string Is { get; init; }
    public required string Asks { get; init; }
    /// <summary>Dozens a month to begin with, and cents a bottle.</summary>
    public required int Dozens { get; init; }
    public required int Price { get; init; }
    /// <summary>What they won't take a bottle without: any, mild, clean, spirit, dry, coca, strong.</summary>
    public string Needs { get; init; } = "any";
    /// <summary>What makes them order more: a condition on the shop.</summary>
    public string Pleased { get; init; } = "";
    public string Audience { get; init; } = "everyone";
    /// <summary>How much worse a bottle does behind this door than over the counter.</summary>
    public double Risk { get; init; } = 1;
    /// <summary>What an edition of sending there does for the shop's name.</summary>
    public int Good { get; init; }
    /// <summary>When this holds they will have nothing with opium in it, nor coca; and the infants no spirit either.</summary>
    public string? Closed { get; init; }
    /// <summary>The price is for a small bottle; anywhere else a small one fetches half.</summary>
    public bool Small { get; init; }
    /// <summary>They want a bottle that is felt, and leave off if it isn't.</summary>
    public bool Felt { get; init; }
    /// <summary>Pays for this edition's bottles in the next one.</summary>
    public bool Late { get; init; }
    /// <summary>Where it stands on the map, of a thousand by a thousand.</summary>
    public int X { get; init; }
    public int Y { get; init; }
}

/// <summary>What has gone to a door so far.</summary>
public sealed class Door
{
    public required string Id { get; init; }
    /// <summary>They have asked; whether anything is sent is the player's business.</summary>
    public bool Open { get; set; }
    public string? Remedy { get; set; }
    public int Dozens { get; set; }
    public int Editions { get; set; }
    /// <summary>How many of those had opium in them.</summary>
    public int Strong { get; set; }
    /// <summary>What was in the last lot: pours of opium, and whether there was any spirit or coca.</summary>
    public double Opiate { get; set; }
    public bool Spirit { get; set; }
    /// <summary>Pours of spirit in it.</summary>
    public int Proof { get; set; }
    public bool Coca { get; set; }
    /// <summary>Whether the last lot was a bottle that anybody would feel.</summary>
    public bool Felt { get; set; }
    public int Bottles { get; set; }
    public int Dead { get; set; }
    /// <summary>How many times the proprietor has been to look, and the month he last did.</summary>
    public int Looks { get; set; }
    public int LookedAt { get; set; }
    public int Changed { get; set; }
    /// <summary>Shut by the proprietor for good.</summary>
    public bool Shut { get; set; }
    /// <summary>What the last edition did to the order: dozens more or fewer, and why.</summary>
    public int Moved { get; set; }
    public string Why { get; set; } = "";
    /// <summary>They got nothing from the bottle, and have sent elsewhere.</summary>
    public bool Left { get; set; }
    /// <summary>The last lot was sent back.</summary>
    public bool Back { get; set; }
}

/// <summary>Something the shop can buy, once.</summary>
public sealed class BuyDef
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string Note { get; init; }
    public required int Cost { get; init; }
    public int Year { get; init; } = 1886;
    public string When { get; init; } = "";
    public List<string> Do { get; init; } = new();
}

/// <summary>Something to save for in 1887: a picture of it, or of whoever has it to sell; the sum, in cents; what it's for; and what else there is to be said.</summary>
public sealed record Aim(string Id, string Cut, string Title, int Cost, string For, string Note);

/// <summary>A door on the last map of the year: what it was, and where the bottles went.</summary>
public sealed record Went(DoorDef Door, bool Served, int Bottles, int Dead, string Text);

public sealed partial class Game
{
    /// <summary>1886 goes by in six editions of two months each.</summary>
    public const int First86 = 14, Last86 = 24, OneCopper = 18;

    public static int YearOf(int month) => 1885 + (month - 1) / 12;
    /// <summary>The month of the year, 1 to 12.</summary>
    public static int Of(int month) => (month - 1) % 12 + 1;
    public int Year => YearOf(S.Month);
    /// <summary>How many months an edition covers.</summary>
    public int Step => Year == 1885 ? 1 : Year == 1886 ? 2 : 3;
    /// <summary>"March, 1885", or "March and April, 1886".</summary>
    public string When => S.Phase == Phase.Reader ? "1907" : Year == 1906 ? T("June, 1906") : Year > 1887 ? $"{Year}" : Step == 1 ? F($"{MonthName}, 1885") : Step == 2 ? F($"{T(MonthNames[Of(S.Month) - 1])} and {MonthName}, {Year}") : F($"{T(MonthNames[Of(S.Month) - 2])} to {MonthName}, {Year}");

    /// <summary>What a bottle costs to fill, now that the glass is bought by the gross or isn't.</summary>
    public int CostOf(Remedy r) => r.Cost - (S.Flags.Contains("glass") ? 2 : 0) - _washed;

    // ---------- into the next year ----------

    /// <summary>The shop goes on into 1886, with everything 1885 did to it.</summary>
    /// <remarks>A shop that was opened in the first beta goes over to the rules of the day at the New Year, unless it's told not to.</remarks>
    public bool NextYear(int rules = Latest)
    {
        if (S.Phase != Phase.Closed || S.Month != LastMonth && S.Month != Last86 && S.Month != Last87) return false;
        if (rules > 1) Log("year", rules.ToString(Inv)); else Log("year");
        // (whatever the dead were held to have done to its name, by the first beta's rules, is where it begins)
        if (Rules == 1 && rules > 1) (S.Best, S.BestDead) = (BestName, S.Deaths.Count(d => d.Of == "bottle"));
        Rules = Math.Max(Rules, rules);
        if (S.Month == Last86) return ToThePost();
        if (S.Month == Last87) return ToTheYears();
        S.Flags.Add("art_" + Article!.Kind);
        S.Month = First86;
        S.News.Clear();
        _other = 0;
        _paid = 0;
        foreach (var c in C.Cast.Where(c => c.Year == 1886)) S.People[c.Id] = new Person { Id = c.Id, Limit = 9 };
        foreach (var d in C.Doors) S.Doors[d.Id] = new Door { Id = d.Id, Dozens = d.Dozens };
        // whoever cleared the price of the house before Christmas was never handed the deed
        if (S.Flags.Contains("buying") && S.Flags.Contains("free")) S.Flags.Add("owns");
        if (S.Flags.Contains("lost"))
        {
            // Mr. Tuttle can't make it himself, and lets it back to the only man who can
            Owe(-S.Debt, T("He has the shop"));
            if (S.Cash > 1500) S.Petty.Add(new Petty(S.Month, C.CastBy["tuttle"].Name, T("Mr. Tuttle took what was in the till"), 1500 - S.Cash, true));
            Till(Math.Min(S.Cash, 1500) - S.Cash, T("He has the shop"));
            Costs(700, T("He has the shop"));
        }
        // an owner pays himself, and the boy
        if (S.Flags.Contains("owns")) Costs(-900, T("The house is yours"));
        S.Flags.Remove("short");
        S.Purse = Math.Max(0, S.Cash - S.Debt);
        Talk(S.Talk * 0.75, T("A new year"));
        Slot("syrup");
        Slot("bitters");
        NewLines();
        S.Phase = Phase.Counter;
        Callers();
        return true;
    }

    // ---------- the round ----------

    public Door D(string id) => S.Doors[id];
    /// <summary>Doors that have asked, in the order of the map.</summary>
    public IEnumerable<DoorDef> Doors => C.Doors.Where(d => D(d.Id).Open);
    /// <summary>Dozens a month the still and the hands can fill, and how many of them are promised.</summary>
    public int Capacity => S.Capacity;
    public int Committed => S.Doors.Values.Where(d => d.Remedy != null).Sum(d => d.Dozens);
    public int Served => S.Doors.Values.Count(d => d.Remedy != null);
    /// <summary>What the counter sold, or would have, in dozens a month: the last edition's reckoning.</summary>
    public int CounterWants
    {
        get
        {
            var b = S.Books[^1];
            return (int)Math.Ceiling((b.By.Values.Sum() + b.Turned) / 12.0 / (b.Month > Last86 ? 3 : b.Month > LastMonth ? 2 : 1));
        }
    }

    public static bool Suits(string needs, Remedy r) => r.Made && needs switch
    {
        "any" => true,
        "mild" => r.Pours.GetValueOrDefault("laudanum") <= 1 && !r.Has("coca"),
        "clean" => !r.Narcotic,
        "spirit" => r.Pours.GetValueOrDefault("spirit") >= 3,
        "dry" => !r.Has("spirit"),
        "coca" => r.Has("coca") && !r.Has("laudanum"),
        "strong" => r.Pours.GetValueOrDefault("laudanum") >= 2,
        _ => throw new InvalidOperationException($"unknown need \"{needs}\""),
    };

    /// <summary>Whether a door has been told what such a bottle is, and won't have it in the house.</summary>
    private bool Barred(DoorDef def, Remedy r) => def.Closed != null && Holds(def.Closed) && (r.Narcotic || def.Audience == "mothers" && r.Has("spirit"));

    /// <summary>Why a bottle can't go to a door as things stand; null if it can.</summary>
    public string? Refusal(string door, string remedy)
    {
        var def = C.DoorBy[door];
        var d = D(door);
        var r = Remedy(remedy)!;
        if (!Suits(def.Needs, r)) return C.Copy["needs:" + def.Needs][0];
        if (Barred(def, r)) return C.Copy["closed:" + door][0];
        if (d.Left && !IsFelt(r)) return C.Copy["needs:felt"][0];
        if (d.Remedy == null && Served >= S.Reach) return First("needs:reach").Replace("{n}", Count(S.Reach));
        if (Committed - (d.Remedy != null ? d.Dozens : 0) + d.Dozens > Capacity) return C.Copy["needs:room"][0].Replace("{n}", Count(d.Dozens));
        return null;
    }

    /// <summary>What a door pays for a bottle, in cents: half for a small one, more once Mr. Finch has been round, less once Philadelphia has.</summary>
    public int PriceAt(DoorDef def, string remedy)
    {
        var small = remedy == "syrup" && !def.Small;
        return (small ? def.Price / 2 + 1 : def.Price) + (S.Flags.Contains("finch") ? small ? 2 : 3 : 0) - (S.Flags.Contains("phil_match") ? small ? 2 : 4 : 0);
    }

    /// <summary>What a door is worth a month, as things stand, in cents.</summary>
    public int Worth(string door, string remedy) => D(door).Dozens * 12 * (PriceAt(C.DoorBy[door], remedy) - CostOf(Remedy(remedy)!));

    /// <summary>Whether anybody would know that they had taken it.</summary>
    public static bool IsFelt(Remedy r) => r.Narcotic || r.Pours.GetValueOrDefault("spirit") >= 3;

    /// <summary>What there is to be said for going round to see: how many have gone there, and whether anybody's been to look.</summary>
    public string SoFar(string door)
    {
        var d = D(door);
        if (d.Bottles == 0) return T("Nothing has gone there yet.");
        var n = F($"{Cap(Count(d.Bottles))} bottles so far.");
        return n + Space + (d.Looks == 0 ? T("You haven’t seen what they do.") : d.Dead == 0 ? T("Nobody has died behind it.") : d.Dead == 1 ? T("One has died behind it.") : F($"{Cap(Count(d.Dead))} have died behind it."));
    }

    /// <summary>What was said to somebody about this door, if sending this there would go back on it.</summary>
    public string? Word(string door, string remedy) => S.Flags.Contains("word_" + door) && !(door is "weiss" or "grady" or "dispensary" && !Remedy(remedy)!.Narcotic) ? C.Copy["word:" + door][0] : null;

    /// <summary>A door the man from Philadelphia has been to, where nobody from the shop ever has, though there has been a morning to do it in.</summary>
    public bool Courted(DoorDef def) => S.Flags.Contains("phil") && D(def.Id).Remedy != null && D(def.Id).Looks == 0 && D(def.Id).Editions > (S.Phase == Phase.Desk ? 1 : 0);

    /// <summary>Sends a bottle to a door from now on, or nothing.</summary>
    public bool Send(string door, string? remedy)
    {
        if (S.Phase is not (Phase.Round or Phase.Post) || S.Visiting != null || !S.Doors.TryGetValue(door, out var d) || !d.Open || d.Shut) return false;
        if (remedy != null && (Remedy(remedy) is not { Made: true } || Refusal(door, remedy) != null)) return false;
        Log("send", door, remedy ?? "");
        if (d.Remedy != remedy) { d.Changed = S.Month; d.Moved = 0; d.Why = ""; }
        if (remedy != null && d.Left) { d.Left = false; d.Dozens = Math.Max(3, C.DoorBy[door].Dozens - 3); }
        if (remedy != null) d.Back = false;
        d.Remedy = remedy;
        return true;
    }

    /// <summary>What a door that has been promised a bottle will do when the bottle has been changed under it.</summary>
    public bool Spoiled(DoorDef def) => D(def.Id).Remedy is { } id && Remedy(id) is { } r && (!Suits(def.Needs, r) || Barred(def, r));

    public int LooksLeft => Math.Max(0, (S.Flags.Contains("b_asked") && P("bradford").Alive && !P("bradford").Gone ? 2 : 1) - S.Looked);

    private SceneDef? Behind(string door) => C.Scenes.FirstOrDefault(x => x.Door == door && !x.Follow && !S.Seen.Contains(x.Id) && Holds(x.When));
    public bool CanLook(string door) => S.Phase == Phase.Round && S.Visiting == null && LooksLeft > 0 && S.Doors.TryGetValue(door, out var d) && d.Open && d.LookedAt != S.Month && Behind(door) != null;

    /// <summary>Goes round to a door, to see where the bottles go. There is time for one a morning's trade.</summary>
    public bool Look(string door)
    {
        if (!CanLook(door)) return false;
        Log("look", door);
        S.Looked++;
        D(door).Looks++;
        D(door).LookedAt = S.Month;
        S.Visiting = Behind(door)!.Id;
        Reply = null; Taken = null; LeftQueue = null;
        return true;
    }

    public IEnumerable<BuyDef> Buys => C.Buys.Where(b => b.Year == Year && !S.Bought.Contains(b.Id) && Holds(b.When));

    public bool Buy(string id)
    {
        var b = Buys.FirstOrDefault(b => b.Id == id);
        if (S.Phase is not (Phase.Round or Phase.Post) || b == null || S.Cash < b.Cost) return false;
        Log("buy", id);
        _why = _card = b.Label;
        _doing = "";
        Till(-b.Cost, _why);
        _other -= b.Cost;
        S.Petty.Add(new Petty(S.Month, "", b.Label, -b.Cost));
        S.Bought.Add(id);
        foreach (var e in b.Do) Do(e);
        return true;
    }

    /// <summary>What the year's money is for, once it has been said: which it is again in 1887.</summary>
    public string? Goal => AimDue ? null : S.Flags.Contains("goal_works") ? "works" : S.Flags.Contains("goal_ward") ? "ward" : S.Flags.Contains("goal_house") ? "house" : null;
    private string? Goal86 => S.Flags.Contains("was_works") ? "works" : S.Flags.Contains("was_ward") ? "ward" : S.Flags.Contains("was_house") ? "house" : Goal;
    /// <summary>
    /// What each of them costs in 1886. By the rules of the second beta, whoever's kind and plays as well as a person does
    /// has the price of the works in the last edition, or misses it by a little; and of the house, or the beds, by the autumn.
    /// </summary>
    private int Price86(string goal) => Rules == 1 ? goal switch { "works" => 70000, "ward" => 19000, _ => 33000 } : goal switch { "works" => 110000, "ward" => 42000, _ => S.Flags.Contains("owns") ? 62000 : 48000 };
    /// <summary>What a second lot of beds costs in 1887, and another house, at the least; and what part a house is of the dearest thing that there is, and that of what the shop has and will have taken.</summary>
    private const int MoreBeds = 46000, MoreHouse = 70000;
    private const double HouseOf = 0.5, DearOf = 0.84;
    /// <summary>The first thing it is for, and when that is done, the next; what was put off until 1887 is dearer.</summary>
    public int GoalCost => Goal == null ? 0 : Year == 1887 && Rules > 1 ? S.AimCost : S.Flags.Contains("goal2") ? Goal switch { "works" => 65000, "ward" => 16000, _ => 28000 } : Price86(Goal) * (Year == 1887 ? 115 : 100) / 100;
    /// <summary>What the money is being put by for, in a few words.</summary>
    public string GoalName => S.Flags.Contains("goal2")
        ? Goal switch { "works" => T("a second engine"), "ward" => T("six more white beds"), _ => S.Flags.Contains("owns") ? T("the house after that") : T("the house next door") }
        : Goal switch { "works" => S.Flags.Contains("sugar") ? T("the sugar house on South street") : T("the works on Water street"), "ward" => T("the six white beds"), _ => S.Flags.Contains("owns") ? T("the house next door") : T("Mr. Tuttle’s house") };
    public bool GoalDone => Goal != null && S.PutBy >= GoalCost;

    /// <summary>Puts money by towards it, where the till can't get at it.</summary>
    public bool PutBy(int cents)
    {
        // the last of it may be paid on the last day of the year, out of December
        if (S.Phase is not (Phase.Round or Phase.Post) && !(S.Phase == Phase.Reckoning && Year is 1886 or 1887) || Goal == null || GoalDone || cents <= 0 || cents > S.Cash || S.Debt > 0) return false;
        Log("putby", cents.ToString(Inv));
        cents = Math.Min(cents, GoalCost - S.PutBy);
        Till(-cents, F($"Put by for {GoalName}"));
        S.PutBy += cents;
        S.Petty.Add(new Petty(S.Month, "", F($"Put by for {GoalName}"), -cents, true));
        // nobody pays rent on a house that he has bought
        if (GoalDone && Goal == "house" && !S.Flags.Contains("goal2") && !S.Flags.Contains("owns")) Costs(S.Flags.Contains("lost") ? -1600 : -900, T("The house is yours"));
        if (GoalDone && Year == 1887) { S.News.Add(S.Flags.Contains("sugar") ? "goal87_sugar" : (S.Flags.Contains("goal2") ? "goal2_" : "goal87_") + Goal); S.Flags.Add(S.Flags.Contains("goal2") ? "goal2_done" : "goal_done"); }
        else if (GoalDone) { S.Flags.Add("goal_done"); S.News.Add("goal_" + Goal + (Goal == "ward" && Value("babies86") >= 1 ? "_dead" : "")); }
        if (S.Phase == Phase.Reckoning) JudgeRound();
        return true;
    }

    /// <summary>On the last day of the year, once it's been said that what's in the till stays there: the year's missed, and may say so.</summary>
    public bool LeaveIt()
    {
        if (Rules == 1 || S.Phase != Phase.Reckoning || Year is not (1886 or 1887) || Goal == null || GoalDone || S.Flags.Contains("left" + Year)) return false;
        Log("leave");
        S.Flags.Add("left" + Year);
        return true;
    }

    // ---------- what 1887 is for ----------

    /// <summary>It has to be said again, on the first morning of 1887, what the money's for.</summary>
    public bool AimDue => Rules > 1 && Year == 1887 && S.AimCost == 0;
    /// <summary>Whether it was got, in 1886 or in 1887.</summary>
    public bool Owned(string goal) => S.Flags.Contains("have_" + goal) || S.Flags.Contains("goal_" + goal) && (S.Flags.Contains("goal_done") || S.Flags.Contains("goal2"));

    /// <summary>How many houses in Mulberry street are his by now.</summary>
    public int Houses => (S.Flags.Contains("owns") ? 1 : 0) + (S.Flags.Contains("have_house") ? 1 : 0) + (S.Flags.Contains("goal_house") ? (S.Flags.Contains("goal_done") ? 1 : 0) + (S.Flags.Contains("goal2_done") ? 1 : 0) : 0);

    /// <summary>What there is to save for in 1887, the dearest first: what it's called, what it costs, what it's for, and what there is to be said about the price.</summary>
    public List<Aim> Aims()
    {
        if (!AimDue) return [];
        bool Missed(string g) => S.Flags.Contains("was_" + g) && !S.Flags.Contains("have_" + g);
        string Was(string g, int now) => now > Price86(g) ? F($"It was {Cents(Price86(g))} last year.") : "";
        int ward = Owned("ward") ? MoreBeds : Up(Price86("ward")), house = Math.Max(Owned("house") ? MoreHouse : Up(Price86("house")), (int)(S.Dear * HouseOf / 5000) * 5000);
        var by = Money(S.PutBy);
        var knows = T("He knows what you took last year. It was in the paper.");
        var hers = Missed("ward") && S.PutBy > 0 ? F($"Miss Haviland keeps the {by} that she’s had.") : "";
        string Has(string g) => Missed(g) && S.PutBy > 0 ? F($"You’ve put by {by} for it.") : hers;
        string Say(params string[] of) => string.Join(Space, of.Where(x => x.Length > 0));
        var engine = Owned("works") ? new Aim("works", "wc_scales", T("A second engine"), S.Dear, T("It does ninety papers a minute, and folds them. There are a great many letters."), Say(knows, hers))
            : Missed("works") ? new Aim("works", "wc_sack", T("The sugar house, on South street"), S.Dear, T("There’s an engine in it. It’s done nothing but molasses, and it’ll take a year to get the smell out."), Say(T("The works on Water street went to a man from Philadelphia."), knows))
            : new Aim("works", "wc_proprietor", T("The works on Water street"), S.Dear, T("There’s to be an engine in it, to make the powders. A box would cost you two cents less to fill."), Say(Was("works", S.Dear), knows, hers));
        return
        [
            engine,
            Owned("house") || S.Flags.Contains("owns") ? new Aim("house", "wc_oldman", Owned("house") && S.Flags.Contains("owns") ? T("The house after that") : T("The house next door"), house, T("Nine families, and one tap. They pay you for it."), Say(Owned("house") ? "" : Was("house", house), Has("house")))
                : new Aim("house", "wc_oldman", T("This house"), house, T("Nobody could put you out of it, and there’d be no rent to pay."), Say(Was("house", house), T("Mr. Tuttle weeps when he says so."), Has("house"))),
            Owned("ward") ? new Aim("ward", "wc_lady_b", T("Six more white beds"), ward, T("There’s a wall that could come down. The first six are full."), hers)
                : new Aim("ward", "wc_lady_b", T("Six white beds, for infants"), ward, T("They get well in them. It’s chiefly the lying down."), Say(Was("ward", ward), Has("ward"))),
        ];
    }
    /// <summary>Whatever was put off for a year is fifteen in the hundred dearer.</summary>
    private static int Up(int cents) => cents * 115 / 100 / 500 * 500;

    /// <summary>Says what 1887's money is for. What was put by for something else goes back in the till, unless it was Miss Haviland who had it.</summary>
    public bool Aim(string id)
    {
        if (Aims().FirstOrDefault(a => a.Id == id) is not { } aim) return false;
        Log("aim", id);
        var second = Owned(id) || id == "house" && S.Flags.Contains("owns") && S.Flags.Contains("have_house");
        if (S.PutBy > 0 && !S.Flags.Contains("was_" + id))
        {
            if (S.Flags.Contains("was_ward")) S.Petty.Add(new Petty(S.Month, C.CastBy["haviland"].Name, T("Two beds, and a kettle"), -S.PutBy, true));
            else { S.Petty.Add(new Petty(S.Month, "", T("Out of what was put by"), S.PutBy, true)); Till(S.PutBy, T("Out of what was put by")); }
            S.PutBy = 0;
        }
        foreach (var f in new[] { "goal_works", "goal_ward", "goal_house", "goal_done", "goal2" }) S.Flags.Remove(f);
        S.Flags.Add("goal_" + id);
        if (second) S.Flags.Add("goal2");
        else if (id == "works" && S.Flags.Contains("was_works")) S.Flags.Add("sugar");
        S.AimCost = aim.Cost;
        S.Purse = Math.Max(0, S.Cash + S.PutBy - S.Debt);
        return true;
    }

    /// <summary>Pays down whatever Mr. Tuttle has had to lend.</summary>
    public bool Settle(int cents)
    {
        if (S.Phase is not (Phase.Round or Phase.Post) || cents <= 0 || cents > S.Cash || cents > S.Debt) return false;
        Log("settle", cents.ToString(Inv));
        Repay(cents);
        return true;
    }

    public bool ToDesk()
    {
        if (S.Phase == Phase.Post && CanSend) { Log("desk"); S.Phase = Phase.Desk; return true; }
        if (S.Phase != Phase.Round || S.Visiting != null) return false;
        Log("desk");
        S.Phase = Phase.Desk;
        return true;
    }

    public bool ToRound()
    {
        if (S.Phase != Phase.Desk || Year == 1885) return false;
        Log("round");
        S.Phase = Year == 1886 ? Phase.Round : Phase.Post;
        return true;
    }

    /// <summary>How many doors something was left at, the last time round.</summary>
    private int _went;

    /// <summary>The two months' round: what went out, what it brought in, and what it did where nobody was looking.</summary>
    private void Deliver(MonthBook book)
    {
        book.Doors += S.Due;
        S.Due = 0;
        var left = Capacity;
        _went = 0;
        foreach (var def in C.Doors)
        {
            var d = D(def.Id);
            if (d.Remedy == null) continue;
            var r = Remedy(d.Remedy)!;
            // a bottle that isn't what they asked for comes back
            if (Spoiled(def)) { d.Remedy = null; d.Back = true; d.Dozens = Math.Max(2, d.Dozens - 2); if (!S.News.Contains("sent_back")) S.News.Add("sent_back"); continue; }
            // the still may make less than it did when they were promised it
            var sent = Math.Min(d.Dozens, left);
            if (sent <= 0) { d.Moved = 0; d.Why = ""; continue; }
            left -= sent;
            _went++;
            if (Word(def.Id, d.Remedy) != null)
            {
                // it was said to somebody's face, and now the barrow has gone
                S.Flags.Remove("word_" + def.Id);
                S.Flags.Add("broke_" + def.Id);
                Name(Math.Max(0, S.GoodName - 6), F($"You’d said that nothing more would go to {def.Name}"));
            }
            var n = sent * 12 * Step;
            var owed = n * PriceAt(def, d.Remedy);
            if (def.Late) S.Due += owed; else book.Doors += owed;
            book.Drugs += n * CostOf(r);
            book.Round += n;
            d.Editions++;
            d.Bottles += n;
            // coca is no sort of opium, whatever it does to the dose
            d.Opiate = r.Pours.GetValueOrDefault("laudanum");
            if (r.Has("laudanum")) d.Strong++;
            d.Spirit = r.Has("spirit");
            d.Proof = r.Pours.GetValueOrDefault("spirit");
            d.Coca = r.Has("coca");
            d.Felt = IsFelt(r);
            if (def.Good > 0) Name(Math.Min(BestName, S.GoodName + def.Good), def.Name);
            var dose = DoseAt(def, r);
            if (dose >= 1)
            {
                var dead = Math.Min(4, _rng.Round(n * PerAt(def, dose)));
                d.Dead += dead;
                if (dead > 0) { S.News.Add("behind_" + def.Id); Talk(S.Talk + dead, F($"Behind {def.Name}")); }
            }
            Reorder(def, d, r);
        }
    }

    /// <summary>What does it, behind a door: at the barn it is the waking.</summary>
    private static double DoseAt(DoorDef def, Remedy r) => Math.Max(r.Opiate, def.Needs == "coca" ? r.Pours.GetValueOrDefault("coca") : 0);
    private static double PerAt(DoorDef def, double dose) => (def.Audience == "mothers" ? 0.0050 : 0.0009) * Math.Pow(dose, 1.2) * def.Risk;

    /// <summary>Whoever is pleased wants more, and whoever isn't wants less, and either way there is a reason for it.</summary>
    private void Reorder(DoorDef def, Door d, Remedy r)
    {
        var was = d.Dozens;
        // a house that has been told doesn't want it felt, or want more of it
        if (def.Closed != null && Holds(def.Closed)) d.Why = "";
        else if (def.Felt && !IsFelt(r))
        {
            // they were given it to be quiet with, and it doesn't do it
            d.Dozens -= 2;
            d.Why = "unfelt";
            if (d.Dozens < 2) { d.Dozens = 0; d.Remedy = null; d.Left = true; d.Changed = S.Month; if (!S.News.Contains("door_left")) S.News.Add("door_left"); }
        }
        else if (Courted(def)) { d.Dozens = Math.Max(2, d.Dozens - 2); d.Why = "phil"; }
        else if (Holds(def.Pleased))
        {
            d.Why = d.Dozens >= def.Dozens + 4 ? "" : Committed < Capacity ? "more" : "full";
            if (d.Why == "more") d.Dozens++;
        }
        else { d.Dozens = Math.Max(2, d.Dozens - 1); d.Why = "less"; }
        d.Moved = d.Dozens - was;
    }

    /// <summary>Why a door's order is not what it was, in its keeper's words; empty if it is.</summary>
    public string WhyMoved(string door)
    {
        var d = D(door);
        return d.Why.Length == 0 ? "" : C.Copy.TryGetValue($"why:{door}:{d.Why}", out var own) ? own[0] : C.Copy["why:" + d.Why][0];
    }

    // ---------- the last map ----------

    /// <summary>Where the bottles went, door by door.</summary>
    public List<Went> Where { get; private set; } = new();
    public List<Item> Fates86 { get; private set; } = new();
    /// <summary>The doors shut on the last day of the year.</summary>
    public List<string> ShutLast { get; private set; } = new();

    private string First(string key)
    {
        foreach (var f in C.Copy[key])
        {
            var i = f.IndexOf("::", StringComparison.Ordinal);
            if (Holds(f[..i].Trim())) return Fill(f[(i + 2)..].Trim());
        }
        return "";
    }

    private void JudgeRound()
    {
        Where = C.Doors.Where(d => C.Copy.ContainsKey("went:" + d.Id)).Select(d =>
        {
            var x = D(d.Id);
            return new Went(d, x.Editions > 0, x.Bottles, x.Dead, First("went:" + d.Id).Replace("{have}", x.Dead == 1 ? "has" : "have").Replace("{are}", x.Dead == 1 ? "is" : "are").Replace("{people}", x.Dead == 1 ? "person" : "people").Replace("{n}", Count(x.Dead)).Replace("{N}", Cap(Count(x.Dead))).Replace("{bottles}", Cap(Count(x.Bottles))));
        }).ToList();
        Fates86 = C.Cast.Where(c => C.Copy.ContainsKey("fate86:" + c.Id)).Select(c => new Item(c.Name, First("fate86:" + c.Id))).Where(f => f.Body.Length > 0).ToList();
    }

    /// <summary>How the year's own errand came out.</summary>
    public string GoalText => First("goal86");
    public string Ending => First("end86");

    /// <summary>The last act of the year: which doors are shut, now that it is known what is behind them.</summary>
    public bool ShutDoors(IReadOnlyCollection<string> doors)
    {
        if (S.Phase != Phase.Reckoning || Year != 1886 || doors.Any(d => !S.Doors.TryGetValue(d, out var x) || x.Remedy == null)) return false;
        Log("shut", string.Join(",", doors));
        foreach (var d in doors) { D(d).Remedy = null; D(d).Shut = true; }
        ShutLast = doors.ToList();
        S.Phase = Phase.Closed;
        return true;
    }
}
