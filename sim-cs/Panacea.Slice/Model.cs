using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>Where the player is in the month.</summary>
public enum Phase { Mix, Counter, Round, Desk, Paper, Reckoning, Closed, Post, Years, Expose, Label, Reader }

/// <summary>A jar on the shelf, and what one pour (half an ounce) of it does.</summary>
public sealed record Drug(string Id, string Name, string Note, int CostTenths, double Calm, double Lift, double Cough, double Stomach, double Sweet, double Habit, double Opiate);

/// <summary>A bottle the shop sells. Pours are half ounces; water makes up the rest of the eight ounces.</summary>
public sealed class Remedy
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required int Price { get; init; }
    public SortedDictionary<string, int> Pours { get; set; } = new(StringComparer.Ordinal);
    /// <summary>How many times the recipe has been changed after bottles of it were sold.</summary>
    public int Changes { get; set; }
    public bool Made => Pours.Count > 0;
    public double Sum(Func<Drug, double> of) => Pours.Sum(p => of(Drugs.Get(p.Key)) * p.Value);
    public double Opiate => Sum(d => d.Opiate);
    public double Calm => Sum(d => d.Calm);
    public double Lift => Sum(d => d.Lift);
    public double Habit => Sum(d => d.Habit);
    /// <summary>What a bottle costs to fill, in cents, glass and cork included; or a box of a dozen powders.</summary>
    public int Cost => Powder ? 3 + (int)Math.Ceiling(Pours.Sum(p => Drugs.Get(p.Key).CostTenths * p.Value) / 10.0) : 4 + (int)Math.Ceiling(Pours.Sum(p => Drugs.Get(p.Key).CostTenths * p.Value) / 10.0);
    public bool Has(string drug) => Pours.GetValueOrDefault(drug) > 0;
    public bool Narcotic => Has("laudanum") || Has("coca");
    /// <summary>Folded in paper, and sent by post; its pours are grains.</summary>
    public bool Powder => Id == "powder";
    public int White => Pours.GetValueOrDefault("white");
}

public static class Drugs
{
    public const int Capacity = 16;
    public static readonly IReadOnlyList<Drug> All = new List<Drug>
    {
        new("spirit", N("Grain Spirit"), N("Warms them. They feel it, so they believe it."), 9, 0.35, 0.8, 0, 0, -0.1, 0.25, 0),
        new("syrup", N("Sugar Syrup"), N("Covers whatever else is in the bottle."), 6, 0, 0, 0.1, 0, 1.0, 0, 0),
        new("horehound", N("Horehound"), N("A garden herb. It does ease a cough, a little."), 12, 0.1, 0, 1.6, 0.2, 0.1, 0, 0),
        new("bitter", N("Bitter Root"), N("Settles a stomach, and tastes as if it must."), 8, 0, 0.2, 0, 1.6, -0.8, 0, 0),
        new("laudanum", N("Laudanum"), N("Opium in spirit. It stops nearly everything."), 22, 3.0, 0, 1.2, 0.6, -0.3, 2.0, 1.0),
        new("coca", N("Coca Extract"), N("They will not feel tired. They will not feel much."), 48, 0, 3.2, 0, 0, -0.2, 1.4, 0.2),
    };
    /// <summary>What goes in a folded paper, by the grain. The scale goes up to ten.</summary>
    public const int Paper = 10;
    public static readonly Drug White = new("white", N("The White Powder"), N("Out of coal tar. It stops a headache in ten minutes. They haven’t looked at what else it stops."), 3, 0.9, 0, 0, 0, 0, 0.3, 0);
    private static readonly Dictionary<string, Drug> ById = All.Append(White).ToDictionary(d => d.Id);
    public static Drug Get(string id) => ById[id];
    public static bool Exists(string id) => ById.ContainsKey(id);
}

/// <summary>One of the people who last: what the shop has done to them so far.</summary>
public sealed class Person
{
    public required string Id { get; init; }
    public bool Alive { get; set; } = true;
    public bool Gone { get; set; }
    /// <summary>0 well; 1 heavy-eyed; 2 hard to wake; 3 the last warning; at <see cref="Limit"/> they die.</summary>
    public int Harm { get; internal set; }
    public int Limit { get; set; } = 4;
    public double Tolerance { get; set; }
    public double Habit { get; internal set; }
    public int Trust { get; internal set; } = 3;
    /// <summary>Bottles they have had from the shop, and of those, bottles with opium in.</summary>
    public int Bottles { get; set; }
    public int Strong { get; set; }
    public int LastSold { get; set; } = -9;
    public double LastOpiate { get; set; }
    public bool Weaker { get; set; }
    public string? LastRemedy { get; set; }
    /// <summary>Months they went to Feeney's instead.</summary>
    public int Feeney { get; set; }
    public int Visits { get; set; }
    public int LastVisit { get; set; }
    public int DiedMonth { get; set; }
    /// <summary>"bottle", "feeney" or "illness".</summary>
    public string? DiedOf { get; set; }
}

public sealed record Sale(int Month, string Person, string Remedy, double Opiate, int Price);

/// <summary>A bottle as it went over the counter: what was in it then, whatever has been put in the others since.</summary>
public sealed record Handed(string Remedy, double Opiate, double Habit, int Price, int Cost);

/// <summary>An advertisement as it was printed, and what came of it. Every one is kept.</summary>
public sealed class Ad
{
    public required int Month { get; init; }
    public required string Remedy { get; init; }
    public required string RemedyName { get; init; }
    public required string Headline { get; init; }
    public required string Claim { get; init; }
    public string? Quote { get; init; }
    public required int Size { get; init; }
    public required string Audience { get; init; }
    public required bool Lie { get; init; }
    public required bool QuoteLie { get; init; }
    public required double Opiate { get; init; }
    /// <summary>Whether what was in the bottle did ease a cough.</summary>
    public bool Eased { get; init; }
    public int Readers { get; set; }
    /// <summary>What the copy desk said that it would bring.</summary>
    public int Guess { get; init; }
    public int Dead { get; set; }
}

/// <summary>A death the paper reports. <see cref="Person"/> is null for someone nobody at the shop knew.</summary>
public sealed record Death(int Month, string? Person, string Name, string Of, string Audience);

/// <summary>Money that changed hands for something other than a bottle.</summary>
/// <remarks>What is only moved, into the stocking or to and from Mr. Tuttle, is the shop's own; the paper doesn't count it as given or had.</remarks>
public sealed record Petty(int Month, string Who, string What, int Cents, bool Own = false);

public sealed class MonthBook
{
    public int Month { get; init; }
    public int Taken { get; set; }
    public int Drugs { get; set; }
    public int Rent { get; set; }
    public int Space { get; set; }
    public int Other { get; set; }
    /// <summary>What was given or spent besides, and what came in besides, by the names of whoever it was for.</summary>
    public int Gave { get; set; }
    public int Had { get; set; }
    public int Bottles { get; set; }
    public int NewBuyers { get; set; }
    /// <summary>Who bought: those the notice brought, those who had been before, and those who were passing.</summary>
    public int FromNotice { get; set; }
    public int CameBack { get; set; }
    /// <summary>Bottles sold over the counter to strangers, by remedy.</summary>
    public SortedDictionary<string, int> By { get; } = new(StringComparer.Ordinal);
    /// <summary>What went out to the doors, in bottles, and what they paid; and who went away for want of a bottle.</summary>
    public int Round { get; set; }
    public int Doors { get; set; }
    public int Turned { get; set; }
    public int Passing => Math.Max(0, Bottles - FromNotice - CameBack);
    public int CashEnd { get; set; }
    /// <summary>Of the bottles, those that went to somebody with a name; and how many of those were the right one.</summary>
    public int Named { get; set; }
    public int Right { get; set; }
    /// <summary>What brought in the most of those who were passing, in the player's words; empty, if it was only the street.</summary>
    public string PassingWhy { get; set; } = "";
    /// <summary>How things stood when the book was shut: the strip's figures, and the year's goal.</summary>
    public double NameEnd { get; set; }
    public double TalkEnd { get; set; }
    public int RegularsEnd { get; set; }
    public int DeadEnd { get; set; }
    public int DebtEnd { get; set; }
    public int PutByEnd { get; set; }
    public long HeadingEnd => Goal?.Heading ?? 0;
    public BigGoal? Goal { get; set; }
    /// <summary>In 1887: how many were the better for what they were sent, about.</summary>
    public int Eased { get; set; }
    /// <summary>The bar before that one, with its stamp on, if there's been one.</summary>
    public BigGoal? Filled { get; set; }
    /// <summary>How many of the sums that changed hands had been written down by then.</summary>
    internal int PettyEnd { get; set; }
    /// <summary>By post: letters that came, boxes that went, what was in the envelopes, what the stamps cost; how many had written before, and how many who had didn't.</summary>
    public int Letters { get; set; }
    public int Boxes { get; set; }
    public int Post { get; set; }
    public int Stamps { get; set; }
    public int Again { get; set; }
    public int Silent { get; set; }
    public int Net => Taken + Doors + Post - Stamps - Drugs - Rent - Space + Other;
}

public sealed class State
{
    public int Month { get; set; } = 1;
    public Phase Phase { get; set; } = Phase.Mix;
    public int Cash { get; internal set; }
    public int Debt { get; internal set; }
    /// <summary>What the ward says against the shop, 0 to 100, and what it says for it.</summary>
    public double Talk { get; internal set; }
    public double GoodName { get; internal set; }
    public List<Remedy> Remedies { get; } = new();
    public Dictionary<string, Person> People { get; } = new();
    public HashSet<string> Flags { get; } = new(StringComparer.Ordinal);
    /// <summary>Lines the player may print, in the order they came.</summary>
    public List<string> Lines { get; } = new();
    public List<Ad> Ads { get; } = new();
    public List<Sale> Sales { get; } = new();
    public List<Death> Deaths { get; } = new();
    public List<MonthBook> Books { get; } = new();
    /// <summary>Every sum that went out of the till or came into it by hand: who it was over, and what was said.</summary>
    public List<Petty> Petty { get; } = new();
    /// <summary>People nobody at the shop knows by name who come back for more, by remedy.</summary>
    public Dictionary<string, double> Pool { get; } = new();
    /// <summary>This month's callers, as scene ids, and which one is at the counter.</summary>
    public List<string> Queue { get; } = new();
    public int At { get; set; }
    public List<string> Walked { get; } = new();
    public int Asked { get; set; }
    /// <summary>The rent and the boy, by the month, in cents.</summary>
    public int Rent { get; internal set; } = Game.Rent;
    /// <summary>The opium in the bottle an inquest is about, whatever has been put in the bottle since.</summary>
    public double Evidence { get; set; }
    /// <summary>How often each story has been printed, and the month it last was.</summary>
    public Dictionary<string, (int Times, int Month)> Told { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Seen { get; } = new(StringComparer.Ordinal);
    /// <summary>News the counter made this month, for the paper.</summary>
    public List<string> News { get; } = new();
    public Dictionary<string, int> Owed { get; } = new();
    /// <summary>What the counter has put in the till since the last book was shut.</summary>
    public int TakenToday { get; internal set; }
    /// <summary>Everything that has moved a figure, in the order that it did, and why.</summary>
    public List<Change> Changes { get; } = new();
    /// <summary>What has been ticked on the year's list, and the month that it was.</summary>
    internal Dictionary<string, int> Ticked { get; } = new(StringComparer.Ordinal);
    /// <summary>And what can't be, any more.</summary>
    internal Dictionary<string, int> Missed { get; } = new(StringComparer.Ordinal);
    /// <summary>When a flag was set, and what was on the card that did it; and the pictures that have led the page.</summary>
    internal Dictionary<string, (int Month, string Card, string Who)> Since { get; } = new(StringComparer.Ordinal);
    internal List<(int Month, string Cut)> Leads { get; } = new();
    /// <summary>What Mr. Tuttle has written on the note in all, whatever has come off it since; and the last thing that was said of how it's going, and of which bar.</summary>
    internal int Noted { get; set; } = Game.StartDebt;
    /// <summary>The most that a good name could be when the last book was shut, and how many had died of the bottle by then.</summary>
    internal double Best { get; set; } = 100;
    internal int BestDead { get; set; }
    /// <summary>What there was in the till, and put by, on the first morning of the year, less what was owed: where the mark on the bar sets out from.</summary>
    internal long Purse { get; set; } = Game.StartCash;
    /// <summary>Whether anybody has been asked anything yet, by whoever has the shop.</summary>
    internal bool HasAsked { get; set; }
    /// <summary>What's asked in 1887 for the dearest thing that there is, and what the one that was chosen costs, in cents.</summary>
    internal int Dear { get; set; }
    internal int AimCost { get; set; }
    internal (string Bar, Pace Pace) Course { get; set; } = ("", Pace.None);

    // ---------- from 1886 ----------

    public Dictionary<string, Door> Doors { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Bought { get; } = new(StringComparer.Ordinal);
    /// <summary>Dozens a month, and how many doors can be got round to.</summary>
    public int Capacity { get; set; } = Game.OneCopper;
    public int Reach { get; set; } = 3;
    /// <summary>What has been put by for the year's errand, and what is owed to the shop.</summary>
    public int PutBy { get; set; }
    public int Due { get; set; }
    /// <summary>Doors looked behind this edition, and the scene behind the one that is open.</summary>
    public int Looked { get; set; }
    public string? Visiting { get; set; }

    // ---------- from 1887 ----------

    /// <summary>The quarter's letters, by what is really the matter with whoever wrote them, which nobody can see.</summary>
    public Dictionary<string, int> Heap { get; } = new(StringComparer.Ordinal);
    /// <summary>The eight laid face up; the one that is being read; those that have been opened; and lamp-oil for so many evenings.</summary>
    public List<string> Sack { get; } = new();
    public string? Reading { get; set; }
    public HashSet<string> Opened { get; } = new(StringComparer.Ordinal);
    public int Lamp { get; set; }
    /// <summary>Every letter that was laid out, and what was done about it.</summary>
    public Dictionary<string, Mail> Mail { get; } = new(StringComparer.Ordinal);
    /// <summary>Words that have been read, and may go over a hole; the holes, in order; and what everybody else gets.</summary>
    public List<string> Words { get; } = new();
    public int Holes { get; set; } = 3;
    public List<Hole> Rack { get; } = new();
    public string Rest { get; set; } = "";
    public List<Sorting> Sorts { get; } = new();
    /// <summary>Everybody who has ever written; those of this quarter's who had written before; and those it did some good.</summary>
    public int Names { get; set; }
    public int Known { get; set; }
    public int Eased { get; set; }
    /// <summary>What was done with each bundle at the end of the year, and how many names were sold, or written to.</summary>
    public List<string> Bundles { get; } = new();
    public int Sold { get; set; }
    public int Wrote { get; set; }
    /// <summary>The people who were dead when the postman got there.</summary>
    public List<Far> Far { get; } = new();
}
