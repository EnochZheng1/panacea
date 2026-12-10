using System;
using System.Collections.Generic;
using Panacea.Paper;

namespace Panacea.Game;

/// <summary>
/// What the screens need from a running game. Implemented over the C# simulation by
/// <see cref="SimGame"/>. Every method that changes the game goes through the simulation's
/// actions, so the screens can never bend the rules.
/// </summary>
public interface IGame
{
	/// <summary>Facts for the edition the player is reading (the month just closed).</summary>
	PaperFacts Facts { get; }
	DeskModel Desk();
	bool Ended { get; }

	/// <summary>Each returns null on success, or the reason the action was refused.</summary>
	string? Buy(string ingredientId, double ounces);
	string? CreateFormula(string name, IReadOnlyList<(string IngredientId, double Ounces)> components, string processId, long priceCents);
	string? SetPrice(string formulaId, long priceCents);
	/// <summary>Quietly changes what goes in the bottle. Stock already brewed is unaffected.</summary>
	string? Reformulate(string formulaId, IReadOnlyList<(string IngredientId, double Ounces)> components, string processId);
	string? SetClaims(string formulaId, IReadOnlyList<string> claimIds);
	string? SetAdSpend(long cents);
	string? Brew(string formulaId, int bottles);
	string? Resolve(string instanceId, string choiceId);
	/// <summary>Buys an investment (a branch, an almanac, a wholesale contract, a laboratory).</summary>
	string? Invest(string investmentId);

	/// <summary>Analyses a draft recipe without changing the game.</summary>
	FormulaPreview Preview(IReadOnlyList<(string IngredientId, double Ounces)> components, string processId);

	/// <summary>Ends the month and prints the next edition.</summary>
	void GoToPress();
}

public sealed class DeskModel
{
	public int Turn;
	public int Year;
	public int Month;
	public long CashCents;
	public double Reputation;
	public double Heat;
	/// <summary>How well known the shop is ("better known +1" in a letter): a bought verdict is likelier to come out.</summary>
	public double Notoriety;
	/// <summary>The clean name: months in a row of clean trade, the months that make the name (12), and the callers the regulars' families would send this month because of it.</summary>
	public int CleanMonths;
	public double TrustMonths;
	public int FamilyCallers;
	/// <summary>Envelopes: fees the coroner has had, envelopes paid in reply to letters, and what the men who had them call for a month now.</summary>
	public int BribesPaid;
	public int Envelopes;
	public long GraftCents;
	/// <summary>The habit at which the careful households refuse a bottle, as the ward's memory stands.</summary>
	public double WaryHabit;
	/// <summary>The most a label's claims may weigh (their boldness, summed) and the bottle keep the clean name.</summary>
	public double WaryBoldness;
	/// <summary>What each method of making does to the bottle, in a plain line, by process id.</summary>
	public Dictionary<string, string> ProcessNotes = new();
	public int StillsFree;
	/// <summary>Stills the shop has, and the most bottles one makes a batch.</summary>
	public int Stills;
	public int StillBottles = 48;
	/// <summary>What the next rung of capacity waits for, in words ("the third still: 450 of 600 bottles sold").</summary>
	public string? NextCapacity;
	/// <summary>Of the last three months, how many closed with the shelf bare.</summary>
	public int ShelfBareMonths;
	public double BottleCapacityOunces;
	public bool CanAdvertise;
	public long AdSpendCents;
	public int Customers;
	public int CustomerCapacity;
	public List<IngredientRow> Ingredients = new();
	public List<(string Id, string Name)> Processes = new();
	public List<(string Id, string Name)> Claims = new();
	public int MaxClaims;
	public List<FormulaRow> Formulas = new();
	public List<(string Formula, int Bottles)> Brewing = new();
	public List<Letter> Letters = new();
	public List<(string Name, double Progress)> NextUnlocks = new();
	public List<Regular> Regulars = new();
	public long BottleCostCents;
	public Dictionary<string, double> ClaimBoldness = new();
	/// <summary>Every investment in the content, held or not, in content order.</summary>
	public List<InvestmentRow> Investments = new();
	/// <summary>The wholesale house the shop buys from now (Hobart's of Pearl street, or a rival on trial).</summary>
	public Supplier Supplier = Supplier.Hobart;
	/// <summary>What the stock ordered this month cost, as the books record it (the free water is not an order).</summary>
	public long StockOrderedCents;
	/// <summary>Bottles sold in the month just closed, every remedy and every buyer: the figure the edition
	/// on the table and BOOKS print (0 before the first press). Not <c>PaperFacts.SoldMonthBefore</c>, which
	/// is the month before that one.</summary>
	public int BottlesSoldLastMonth;
}

/// <summary>A wholesale druggist: its letterhead, and the street the shop sends to.</summary>
public sealed record Supplier(string Name, string Address, string Street, string Seal)
{
	public static readonly Supplier Hobart = new("J. & W. HOBART & CO.", "Wholesale Druggists & Importers of Drugs · 81 Pearl Street, New-York", "Pearl street", "seal_hobart");
	public static readonly Supplier LehmannStroud = new("LEHMANN & STROUD", "Wholesale Druggists · Drugs, Chemicals & Sundries · Maiden Lane, New-York", "Maiden Lane", "");
}

/// <summary>Something the proprietor can buy that pays back over months or years.</summary>
public sealed class InvestmentRow
{
	public string Id = "";
	public string Name = "";
	public string Description = "";
	/// <summary>Paid once, when bought (and again to renew one that has run out).</summary>
	public long CostCents;
	/// <summary>Paid every month-end while held (branch rent, the chemist's wages).</summary>
	public long UpkeepCents;
	/// <summary>How long it runs once bought, or null for good.</summary>
	public int? Months;
	public bool Held;
	/// <summary>Held, with a term: month-ends left, this one included.</summary>
	public int? MonthsLeft;
	public bool CanBuy;
	/// <summary>Why it cannot be bought now, as a sentence ("Not yet offered."), or null.</summary>
	public string? Refusal;
	/// <summary>Extra callers a month while held.</summary>
	public int WalkInsPerMonth;
	/// <summary>Suspicion a month per point of label boldness while held (the almanac prints the claims).</summary>
	public double HeatPerBoldness;
	/// <summary>Wholesale: bottles the druggists would order this month, at the shop's present name.</summary>
	public int? WholesaleBottles;
	/// <summary>Wholesale: what they would pay a bottle, for the bottle the shop has most of.</summary>
	public long? WholesalePriceCents;
	/// <summary>Orders by post (the almanac's readers): bottles a month, and what each brings.</summary>
	public int? PostBottles;
	public long? PostPriceCents;
	/// <summary>Wholesale and post: the remedy such orders are filled with (the one the shop has most of on
	/// the shelf), what a bottle of it costs to make by the recipe in the book, and its price on the shelf;
	/// null when the shop has no remedy yet.</summary>
	public string? OrderFormulaName;
	public long? OrderUnitCostCents;
	public long? OrderShelfPriceCents;
	/// <summary>Wholesale: the most the druggists pay a bottle, whatever the label says.</summary>
	public long? WholesaleMaxPriceCents;
	/// <summary>What it still waits for, in words ("1,120 of 1,200 bottles sold"); empty once held.</summary>
	public List<string> Progress = new();
	/// <summary>Chance of an accident each month while held (a laboratory fire).</summary>
	public double? MishapChance;
}

/// <summary>A regular as the proprietor sees them across the counter (never their true health).</summary>
public sealed class Regular
{
	public string Id = "";
	public string Name = "";
	public string Segment = "";
	public string Ailment = "";
	public bool Infant;
	/// <summary>hale, peaky, poorly or gravely_ill.</summary>
	public string Looks = "hale";
	/// <summary>delighted, content, grumbling or unhappy.</summary>
	public string Mood = "content";
	public bool Craving;
	public bool Withdrawal;
	/// <summary>Weaning off an old recipe: the bottle has no narcotic now, and the craving fades within a season.</summary>
	public bool Weaning;
	/// <summary>Has spent beyond their means on the bottle: one bottle at most, and the family complains.</summary>
	public bool Ruined;
	/// <summary>The chance this regular dies next month with the bottle now on the shelf (0..1), as the month itself works it out; -1 when the game does not say.</summary>
	public double DeathRisk = -1;
	/// <summary>The part of <see cref="DeathRisk"/> that is the bottle's doing (0 for a remedy that does them no harm).</summary>
	public double BottleRisk;
	public int MonthsAsCustomer;
	public int BottlesLastMonth;
}

public sealed class IngredientRow
{
	public string Id = "";
	public string Name = "";
	public string Description = "";
	public double OnHand;
	/// <summary>The price of an ounce in whole cents, as a price current prints it; never 0 for a good that costs anything.</summary>
	public long CostPerOunceCents;
	/// <summary>The exact price of an ounce (after any discount), as an order charges it; null: <see cref="CostPerOunceCents"/>.</summary>
	public double? CostPerOunceExact;
	public double CostPerOunce => CostPerOunceExact ?? CostPerOunceCents;
	/// <summary>Free, from the pump in the yard: always on hand, never ordered.</summary>
	public bool Free => CostPerOunce <= 0;
	/// <summary>What an order of so many ounces charges: each article's amount rounded to the cent, as the house bills it.</summary>
	public long OrderCents(double ounces) => (long)Panacea.Sim.JsMath.Round(Math.Round(ounces) * CostPerOunce);
	/// <summary>0..1: how much the drug colours the liquid (from the content's appearance).</summary>
	public double Opacity = 0.5;
	/// <summary>alcohol, opiate, cocaine, or empty.</summary>
	public string DrugClass = "";
}

public sealed class FormulaRow
{
	public string Id = "";
	public string Name = "";
	public long PriceCents;
	public long UnitCostCents;
	public int Stock;
	public int MaxBrewable;
	public List<string> ClaimIds = new();
	/// <summary>A bottle the clean name survives: no narcotic in it and a modest label.</summary>
	public bool Trusted;
	public Dictionary<string, double> Properties = new();
	public List<(string IngredientId, double Ounces)> Components = new();
	public string ProcessId = "simple_mix";
	/// <summary>Bottles of it sold last month, and what those bottles cost to make (the recipes they were
	/// brewed to, at the prices when the paper went to press); null before any were sold.</summary>
	public int SoldLastMonth;
	public long? SoldUnitCostCents;
	/// <summary>The size of the last batch of it lit (from the game's own record, so a loaded save has it too);
	/// null before any was brewed. <see cref="LastBatchFilledStill"/>: that batch was all the still then held.</summary>
	public int? LastBatch;
	public bool LastBatchFilledStill;
	/// <summary>Bottles on the shelf made to an earlier recipe than the one in the book now. The shop sells
	/// its oldest bottles first, so these go over the counter before any of the new recipe.</summary>
	public int OldRecipeStock;
	/// <summary>Bottles on the fire that were lit to an earlier recipe (lit, then the recipe changed).</summary>
	public int OldRecipeBrewing;
	/// <summary>Narcotics (opiates, coca) in those old bottles that the recipe in the book now leaves out
	/// altogether, by name ("laudanum"). While such bottles sell, nobody is weaned off them.</summary>
	public List<string> OldRecipeNarcotics = new();
	/// <summary>Narcotics those old bottles hold more of than the recipe in the book now (which still has some).</summary>
	public List<string> OldRecipeStrongerIn = new();
	/// <summary>True when bottles of an earlier recipe are on the shelf or on the fire.</summary>
	public bool HasOldRecipe => OldRecipeStock + OldRecipeBrewing > 0;
}

public sealed class Letter
{
	public string InstanceId = "";
	/// <summary>The kind of letter (content event id): decides the letterhead.</summary>
	public string EventId = "";
	public string Title = "";
	public string Body = "";
	/// <summary>Who wrote it, when the paper knows (a grateful customer signs her own name).</summary>
	public string? From;
	/// <summary>For an inquest: the chance the jury names your bottle, by reply id.</summary>
	public Dictionary<string, double> Odds = new();
	public List<(string Id, string Text)> Choices = new();
}

public sealed class FormulaPreview
{
	public string? Error;
	public long UnitCostCents;
	public Dictionary<string, double> Properties = new();
}
