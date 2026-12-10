using System.Collections.Generic;
using System.Linq;

namespace Panacea.Paper;

/// <summary>
/// Everything one edition of the paper may report, in player-visible terms only (no simulation
/// truth). Built from the simulation by <c>SimFacts</c>; kept separate so the writer and the
/// views do not depend on the simulation's types.
/// </summary>
public sealed class PaperFacts
{
    public string Seed = "";
    public int Turn;
    public int Year;
    public int Month;
    public bool FirstEdition;

    public long CashCents;
    public double Reputation;
    public double Heat;
    public bool CanAdvertise;
    public long AdSpendCents;

    public List<ProductFact> Products = new();
    public List<SaleFact> Sales = new();
    public List<PersonFact> Deaths = new();
    public List<InquestFact> Inquests = new();
    public List<PersonFact> Joined = new();
    public List<LeftFact> Left = new();
    public List<(string Headline, string Body)> Era = new();
    public List<(string Id, string Title, string Description)> Unlocks = new();
    public List<(string Product, int Bottles)> BadBatches = new();
    public int BottlesSeized;
    public bool AdsLapsed;
    public int ShutdownMonthsLeft;

    /// <summary>Regulars a reporter could quote: delighted, or unable to do without it.</summary>
    public List<PersonFact> Enthusiasts = new();
    public List<(string Name, long CostCents)> Markets = new();
    public bool Ended;
    public string? EndReason;
    /// <summary>The whole career, for the last edition: set only once the business has ended.</summary>
    public CareerFact? Career;

    /// <summary>The month's books by cause, as the Ledger keeps them.</summary>
    public long CashStartCents;
    /// <summary>
    /// The stock at cost (ingredients on hand, bottles brewing or on the shelf) now and when the
    /// month opened, so the books can show cash spent on stock as stock, not as a loss.
    /// </summary>
    public long StockValueCents;
    public long StockValueStartCents;
    /// <summary>The nearest things the shop can earn, with how far along it is (0..1).</summary>
    public List<(string Id, string Name, double Progress)> Prospects = new();
    /// <summary>Prospects the shop has earned but must still take up (the shop next door, offered in VENTURES).</summary>
    public HashSet<string> ProspectsReady = new();
    /// <summary>For a prospect, the count it waits on, in figures ("112 of 200 bottles sold").</summary>
    public Dictionary<string, string> ProspectCounts = new();
    /// <summary>The customer whose grateful letter was printed, if it was printed this month.</summary>
    public PersonFact? Testimonial;
    /// <summary>
    /// Bottles sold in the month before the one this edition reports (<see cref="Sales"/> is the
    /// month reported), so the paper can tell a slump from a steady trade. Not "last month" as the
    /// proof means it: on the proof, last month is the month this edition reports.
    /// </summary>
    public int SoldMonthBefore;
    /// <summary>The most bottles sold in any month before this one.</summary>
    public int BestSoldBefore;
    /// <summary>What the ward remembers of the shop's harm (0–100), and its tally over the last year.</summary>
    public double WardMemory;
    public int RememberedDeaths, RememberedVerdicts, RememberedInfants;
    /// <summary>
    /// Callers who asked the price and left this month: walk-ins, and regulars come for their
    /// first bottle, who liked something on the shelf but would not pay what it cost (or went to a
    /// rival's cheaper bottle).
    /// </summary>
    public int TurnedAwayByPrice;
    /// <summary>Careful callers who would not take a bottle with a narcotic in it.</summary>
    public int RefusedNarcotic;
    /// <summary>Regulars the label promised more than the bottle did (less pleased with it for that).</summary>
    public int Disappointed;
    /// <summary>Who the label disappointed this month, and by which claim, from the sim's ledger.</summary>
    public List<(string Name, string Claim)> DisappointedBy = new();
    /// <summary>Households who called at the shop this month about what the bottle has done to one of theirs.</summary>
    public int FamilyComplaints;
    /// <summary>Why the clean name ended this month ("narcotic", "label", "blamed"), or null; and the months it had stood.</summary>
    public string? CleanNameLost;
    public int CleanMonthsBefore;
    /// <summary>Inquests whose bought verdict came out this month.</summary>
    public List<PersonFact> Exposed = new();
    public List<(string Label, long Cents)> CashLines = new();
    /// <summary>The same lines by the ledger's cause ("expense.upkeep", "event"), so the paper can say where the money went.</summary>
    public List<(string Cause, long Cents)> CashCauses = new();
    /// <summary>What the counter, the post and the trade took the month before (null in the first months).</summary>
    public long? TakingsLastMonthCents;
    /// <summary>
    /// What moved suspicion over the month, cause by cause, in whole points that add up exactly to
    /// the movement of the meter as it is printed (<see cref="HeatStart"/> to <see cref="Heat"/>, each
    /// rounded as "9 of 100" is): rounded together by largest remainder (<see cref="RoundToMeter"/>),
    /// never line by line. Every cause the books record is in it; a cause too small to move the
    /// printed meter is left out.
    /// </summary>
    public List<(string Label, double Amount)> HeatLines = new();
    /// <summary>The same causes as the books keep them, unrounded.</summary>
    public List<(string Label, double Amount)> HeatExact = new();
    /// <summary>Suspicion when the month the edition reports opened.</summary>
    public double HeatStart;
    /// <summary>
    /// Suspicion's movement in the month now under way (since this edition went to press), by cause,
    /// in whole points that add up to the meter's movement from <see cref="HeatMonthStart"/> to what
    /// it shows now: a letter answered on the proof is here at once, not in next month's column.
    /// Kept current by the game each time the facts are read.
    /// </summary>
    public List<(string Label, double Amount)> HeatSoFar = new();
    /// <summary>Suspicion when the month now under way opened.</summary>
    public double HeatMonthStart;

    /// <summary>The meter as it is printed: a whole number, halves away from zero ("{heat:0}").</summary>
    public static int Meter(double heat) => (int)System.Math.Round(heat, System.MidpointRounding.AwayFromZero);

    /// <summary>
    /// Rounds a month's causes to whole points that add up exactly to the printed meter's movement
    /// from <paramref name="from"/> to <paramref name="to"/>. Each line is rounded down or up to a
    /// whole number next to it (so none changes sign), and the lines rounded up are those with the
    /// largest remainders. Lines that come to nothing are dropped.
    /// </summary>
    public static List<(string Label, double Amount)> RoundToMeter(IReadOnlyList<(string Label, double Amount)> lines, double from, double to)
    {
        var target = Meter(to) - Meter(from);
        var floors = new long[lines.Count];
        var rest = new double[lines.Count];
        for (var i = 0; i < lines.Count; i++)
        {
            // (a sum of deltas that is a whole number but for the arithmetic is a whole number)
            var a = System.Math.Round(lines[i].Amount, 9);
            floors[i] = (long)System.Math.Floor(a);
            rest[i] = a - floors[i];
        }
        var up = target - floors.Sum();
        var order = Enumerable.Range(0, lines.Count).Where(i => rest[i] > 0)
            .OrderByDescending(i => rest[i]).ThenByDescending(i => System.Math.Abs(lines[i].Amount)).ThenBy(i => i).ToList();
        var result = new List<(string, double)>();
        var raised = new HashSet<int>(order.Take((int)System.Math.Clamp(up, 0, order.Count)));
        for (var i = 0; i < lines.Count; i++)
        {
            var v = floors[i] + (raised.Contains(i) ? 1 : 0);
            if (v != 0) result.Add((lines[i].Label, v));
        }
        return result;
    }

    /// <summary>Investments bought, run out, lost or burned this month: change is bought, lapsed, lost or mishap.</summary>
    public List<(string Id, string Name, string Change)> InvestmentNews = new();
    /// <summary>Investments held when the edition went to press, with month-ends left (null: for good).</summary>
    public List<(string Id, string Name, int? MonthsLeft)> Held = new();
    /// <summary>
    /// Callers at the shop this month by where they came from: "ward", "newspaper", "subscriptions",
    /// and an investment id ("branch_shop", "almanac") for those it brought.
    /// </summary>
    public List<(string Source, int Callers)> Callers = new();
    /// <summary>Bottles the druggists out of town ordered, and got, this month, and what they paid.</summary>
    public int WholesaleOrdered;
    public int WholesaleDelivered;
    public long WholesaleRevenueCents;
    /// <summary>Laid out this month rather than lost to trade (ventures, a letter's price, bribes): an outlay, not a bad month.</summary>
    public long InvestedCents;
    /// <summary>Bottles sent by post to the almanac's readers this month, and what they brought.</summary>
    public int PostDelivered;
    public long PostRevenueCents;
    /// <summary>
    /// Flags the paper prints: gold_medal_1893 and radio_active (lines on the shop's notice),
    /// feeney_closed; and what the shop has to show for its sign (gilt_sign, sign_touched,
    /// shopfront_painted), so the callers it drew are credited to the sign it has.
    /// </summary>
    public HashSet<string> Flags = new();
    /// <summary>Regulars asking for the remedy by name or shaking for want of it, when the edition went to press.</summary>
    public int CravingRegulars;
    /// <summary>Stills in the back room.</summary>
    public int Stills = 1;
    /// <summary>
    /// Everyone the shop has had at the counter in this game, living or dead, by full name: nobody
    /// the paper invents (a prisoner in the police court) may carry one of these names.
    /// </summary>
    public HashSet<string> KnownNames = new();
    /// <summary>
    /// The regulars who bought a bottle this month whose label speaks to their complaint: those the
    /// label could have disappointed. <see cref="Disappointed"/> of them (or of those who left this
    /// month) found the bottle did less than it said.
    /// </summary>
    public List<PromiseFact> Promised = new();
}

/// <summary>
/// A regular who bought a remedy this month whose label makes a claim for their complaint.
/// <paramref name="Cure"/>: the label claims to cure it outright, which no bottle makes good, so a
/// regular of a month or more is certainly among the disappointed.
/// </summary>
public sealed record PromiseFact(PersonFact Person, string Product, List<string> Claims, bool Cure);

public sealed class ProductFact
{
    public string Id = "";
    public string Name = "";
    public long PriceCents;
    /// <summary>The price last month, when it was different (the markets report the change).</summary>
    public long? PrevPriceCents;
    public List<string> ClaimNames = new();
    /// <summary>Whether any claim on the label is a claim to cure outright.</summary>
    public bool ClaimsCure;
    public int Stock;
    /// <summary>The bottle as the formula bench assays it (Kick, Calm, Habit, Danger, Lingers).</summary>
    public double Kick, Calm, Habit, Danger, Accumulation;
    /// <summary>What a bottle costs to make at today's prices: ingredients and bottling.</summary>
    public long UnitCostCents;
}

/// <summary>
/// A remedy's month: all its bottles, and of them the ones sold over the counter (regulars and
/// callers; -1 if not known); and, within the revenue, what regulars who crave it paid over the
/// shelf price (the counter took CounterBottles × the price, and this besides).
/// </summary>
public sealed record SaleFact(string Product, int Bottles, long RevenueCents, int CounterBottles = -1, long CravingPremiumCents = 0);

public sealed class PersonFact
{
    public string Id = "";
    /// <summary>Full display name with title, e.g. "Mrs. Bridget Halloran". Empty if anonymous.</summary>
    public string Name = "";
    public string Segment = "";
    public string Ailment = "";
    public bool Infant;
    public bool Anonymous;
    /// <summary>A stranger out of town who drank a bottle sold by the wholesale druggists.</summary>
    public bool OutOfTown;
    public bool Female;
    /// <summary>How long they had been a regular (-1: never known at the shop).</summary>
    public int Months = -1;
    /// <summary>How they looked across the counter the last time they came in.</summary>
    public string LastSeen = "";
    /// <summary>For the dead: the cause as the ward and the register give it (overdose, wasting, ailment, old_age, natural).</summary>
    public string Cause = "";
    /// <summary>For the dead: the remedy whose bottle was theirs, if the shop's; for a customer, the remedy the shop last sold them.</summary>
    public string? Product;
    /// <summary>Asking for the remedy by name, or shaking for want of it, when last seen.</summary>
    public bool Craving;
    /// <summary>For the dead: an inquest was called on the death and waits in the letters.</summary>
    public bool InquestPending;
}

public sealed record InquestFact(PersonFact Person, string Outcome, string Verdict, string? Product);

public sealed record LeftFact(PersonFact Person, string Reason);

/// <summary>A career in figures, for the last edition's review of it.</summary>
public sealed class CareerFact
{
    public int Months;
    public int Bottles;
    public long RevenueCents;
    public int Deaths;
    public int Inquests;
    public int Named;
    public int Bribes;
    /// <summary>The remedy the house sold most of, over the whole career: the one the new label is the label of.</summary>
    public string? Chief;
    /// <summary>What the 1906 law makes the label declare, for the house's chief remedy ("Alcohol, 2 oz the bottle").</summary>
    public List<string> Declared = new();
    /// <summary>What the law did not ask after, though it was in the bottle (mercury, arsenic).</summary>
    public List<string> Undeclared = new();
}
