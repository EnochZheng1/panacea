using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Panacea.Paper;
using Panacea.Sim;

namespace Panacea.Game;

/// <summary>
/// The screens' view of a real game, over the C# simulation (sim-cs/Panacea.Sim). It reads only
/// what <see cref="Machine.Observe"/> exposes (never the simulation's hidden truth), and every
/// change goes through a simulation action.
/// </summary>
public sealed class SimGame : IGame
{
	private readonly ContentPack _content;
	private readonly GameState _state;
	private readonly string _seed;

	private PaperFacts _facts = new();
	/// <summary>
	/// The facts of the edition last printed. Suspicion's movement in the month now under way
	/// (<see cref="PaperFacts.HeatSoFar"/>) is brought up to date each time they are read, so the
	/// proof can print what a letter answered this month has already done.
	/// </summary>
	public PaperFacts Facts
	{
		get
		{
			_facts.HeatMonthStart = _state.Month.StartHeat;
			_facts.HeatSoFar = PaperFacts.RoundToMeter(HeatByCause(_state.Month.Deltas), _state.Month.StartHeat, _state.Scrutiny.Heat);
			return _facts;
		}
		private set => _facts = value;
	}

	/// <summary>A month's movements of suspicion by cause, every cause the books record, in the order they first arose.</summary>
	private List<(string Label, double Amount)> HeatByCause(IEnumerable<CausalDelta> deltas)
	{
		var lines = new List<(string Label, double Amount)>();
		foreach (var g in deltas.Where(x => x.Metric == Metrics.Heat).GroupBy(x => x.Cause))
			lines.Add((_content.Text($"cause.{g.Key}"), g.Sum(x => x.Amount)));
		return lines;
	}

	public bool Ended => _state.Meta.Status != GameStatus.Running;

	private SimGame(ContentPack content, GameState state, string seed)
	{
		_content = content;
		_state = state;
		_seed = seed;
		Facts = BuildFacts(null);
	}

	public static IGame Start(string seed)
	{
		var content = Content.LoadEmbedded();
		var state = Sim.Game.NewGame(content, new NewGameOptions { Seed = seed });
		return new SimGame(content, state, seed);
	}

	// ---------- actions ----------

	private string? Do(GameAction action)
	{
		var r = Sim.Game.ApplyActionInPlace(_state, action, _content);
		return r.Ok ? null : Sentence(r.Error);
	}

	private static string? Sentence(string? error) =>
		string.IsNullOrEmpty(error) ? error : char.ToUpperInvariant(error[0]) + error[1..] + (error.EndsWith('.') ? "" : ".");

	public string? Buy(string ingredientId, double ounces) { Log("buy", ingredientId, N(ounces)); return Do(new BuyIngredient(ingredientId, (int)Math.Round(ounces))); }

	public string? CreateFormula(string name, IReadOnlyList<(string IngredientId, double Ounces)> components, string processId, long priceCents)
	{
		Log(new[] { "create", name, processId, priceCents.ToString(CultureInfo.InvariantCulture) }.Concat(Flat(components)).ToArray());
		return Do(new CreateFormula(name, Components(components), processId, (int)priceCents));
	}

	public string? SetPrice(string formulaId, long priceCents) { Log("price", formulaId, priceCents.ToString(CultureInfo.InvariantCulture)); return Do(new SetPrice(formulaId, (int)priceCents)); }
	public string? Reformulate(string formulaId, IReadOnlyList<(string IngredientId, double Ounces)> components, string processId)
	{
		Log(new[] { "reformulate", formulaId, processId }.Concat(Flat(components)).ToArray());
		return Do(new Reformulate(formulaId, Components(components), processId));
	}
	public string? SetClaims(string formulaId, IReadOnlyList<string> claimIds) { Log(new[] { "claims", formulaId }.Concat(claimIds).ToArray()); return Do(new SetClaims(formulaId, claimIds.ToList())); }
	public string? SetAdSpend(long cents) { Log("ads", cents.ToString(CultureInfo.InvariantCulture)); return Do(new SetAdSpend((int)cents)); }
	public string? Brew(string formulaId, int bottles)
	{
		Log("brew", formulaId, bottles.ToString(CultureInfo.InvariantCulture));
		var err = Do(new BrewBatch(formulaId, bottles));
		if (err == null) NoteBatch(formulaId, bottles);
		return err;
	}
	public string? Resolve(string instanceId, string choiceId) { Log("resolve", instanceId, choiceId); return Do(new ResolveEvent(instanceId, choiceId)); }
	public string? Invest(string investmentId) { Log("invest", investmentId); return Do(new Invest(investmentId)); }

	// ---------- saving: the seed and every action, replayed on loading ----------

	/// <summary>Every action the player has taken, in order; with the seed it rebuilds the game exactly.</summary>
	private readonly List<string[]> _log = new();
	private bool _replaying;

	private void Log(params string[] entry) { if (!_replaying) _log.Add(entry); }
	/// <summary>How many actions the save holds: it changes whenever the player does something.</summary>
	public int Actions => _log.Count;
	private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);
	private static IEnumerable<string> Flat(IReadOnlyList<(string IngredientId, double Ounces)> c) => c.SelectMany(x => new[] { x.IngredientId, N(x.Ounces) });
	private static List<(string, double)> Unflat(string[] e, int from)
	{
		var list = new List<(string, double)>();
		for (var i = from; i + 1 < e.Length; i += 2) list.Add((e[i], double.Parse(e[i + 1], CultureInfo.InvariantCulture)));
		return list;
	}

	/// <summary>The game as a save: a small JSON document of the seed, a label for the title card, and the log.</summary>
	public string SaveJson() =>
		System.Text.Json.JsonSerializer.Serialize(new SaveFile { Version = 1, Seed = _seed, Label = TitleLabel(), Ended = Ended, Log = _log });

	/// <summary>The line the title card prints under CONTINUE, from the game as it stands: "March 1887 · $312.40 · 22 regulars".</summary>
	public string TitleLabel()
	{
		if (Ended) return "The business is closed.";
		var d = Desk();
		return $"{new DateTime(d.Year, d.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture)} · {EditionWriter.Money(d.CashCents)} · {d.Customers} regulars";
	}

	public sealed class SaveFile
	{
		public int Version { get; set; }
		public string Seed { get; set; } = "";
		public string Label { get; set; } = "";
		public bool Ended { get; set; }
		public List<string[]> Log { get; set; } = new();
	}

	/// <summary>
	/// Rebuilds a saved game by replaying its actions from the seed. <paramref name="onEdition"/>
	/// sees every edition the player read (the first, and one after each press), so the paper's
	/// memory of what it printed is rebuilt with it.
	/// </summary>
	public static SimGame? Load(string json, Action<PaperFacts>? onEdition)
	{
		var save = System.Text.Json.JsonSerializer.Deserialize<SaveFile>(json);
		if (save == null || save.Version != 1) return null;
		var g = (SimGame)Start(save.Seed);
		onEdition?.Invoke(g.Facts);
		foreach (var e in save.Log)
		{
			g._log.Add(e);
			g._replaying = true;
			try
			{
				switch (e[0])
				{
					case "buy": g.Buy(e[1], double.Parse(e[2], CultureInfo.InvariantCulture)); break;
					case "create": g.CreateFormula(e[1], Unflat(e, 4), e[2], long.Parse(e[3], CultureInfo.InvariantCulture)); break;
					case "price": g.SetPrice(e[1], long.Parse(e[2], CultureInfo.InvariantCulture)); break;
					case "reformulate": g.Reformulate(e[1], Unflat(e, 3), e[2]); break;
					case "claims": g.SetClaims(e[1], e.Skip(2).ToList()); break;
					case "ads": g.SetAdSpend(long.Parse(e[1], CultureInfo.InvariantCulture)); break;
					case "brew": g.Brew(e[1], int.Parse(e[2], CultureInfo.InvariantCulture)); break;
					case "resolve": g.Resolve(e[1], e[2]); break;
					case "invest": g.Invest(e[1]); break;
					case "press": g.GoToPress(); onEdition?.Invoke(g.Facts); break;
				}
			}
			finally { g._replaying = false; }
		}
		return g;
	}

	public FormulaPreview Preview(IReadOnlyList<(string IngredientId, double Ounces)> components, string processId)
	{
		var comps = Components(components);
		var error = Formulas.Validate(comps, processId, _state, _content);
		if (error != null) return new FormulaPreview { Error = Sentence(error) };
		var a = Formulas.Analyze(comps, processId, _content);
		// at today's prices, what an order would really charge
		return new FormulaPreview { UnitCostCents = (long)Math.Ceiling(Lab.FormulaUnitCost(_state, comps, processId, _content)), Properties = Props(a.Properties) };
	}

	/// <summary>Everyone ever seen at the counter, as last seen (the paper remembers them).</summary>
	private readonly Dictionary<string, Regular> _known = new();
	/// <summary>By regular's name: the remedy the shop last sold them, as of the last press.</summary>
	private readonly Dictionary<string, string> _lastRemedy = new();
	private bool _testimonialPrinted;
	private string? _gratefulWriter;
	/// <summary>Each remedy's price when the last edition went to press.</summary>
	private readonly Dictionary<string, long> _lastPrice = new();

	public void GoToPress()
	{
		if (Ended) return;
		Log("press");
		foreach (var r in Desk().Regulars) _known[r.Name] = r;
		// the remedy each regular last took, so a notice of one who leaves names the right bottle
		foreach (var c in _state.Customers)
			if (c.LastFormulaId is { } fid && _state.Lab.Formulas.Find(x => x.Id == fid)?.Name is { } remedy) _lastRemedy[c.Name] = remedy;
		foreach (var p in Facts.Products) _lastPrice[p.Id] = p.PriceCents;
		var before = Facts.Sales.Sum(x => x.Bottles);
		var shelf = ShelfBeforePress();
		var report = Sim.Game.EndTurnInPlace(_state, _content);
		CostSold(shelf, report);
		Facts = BuildFacts(report);
		Facts.SoldMonthBefore = before;
		// the best month before this one, from the books: a record is beaten, not just last month
		Facts.BestSoldBefore = _state.Ledger.Take(Math.Max(0, _state.Ledger.Count - 1)).Select(e => e.Sales.Sum(x => x.Bottles)).DefaultIfEmpty(0).Max();
	}

	private static List<FormulaComponent> Components(IReadOnlyList<(string IngredientId, double Ounces)> components) =>
		components.Where(c => c.Ounces > 0).Select(c => new FormulaComponent(c.IngredientId, c.Ounces)).ToList();

	private static Dictionary<string, double> Props(Properties p) => Properties.Keys.ToDictionary(k => k, k => p[k]);

	// ---------- the desk ----------

	public DeskModel Desk()
	{
		var o = Machine.Observe(_state, _content);
		var specs = Machine.LegalActions(_state, _content);
		var maxBrew = specs.OfType<BrewBatchSpec>().ToDictionary(s => s.FormulaId, s => s.MaxBottles);
		var claimSpec = specs.OfType<SetClaimsSpec>().FirstOrDefault();
		var d = new DeskModel
		{
			Turn = o.Turn,
			Year = o.Date.Year,
			Month = o.Date.Month,
			CashCents = o.CashCents,
			Reputation = o.Reputation,
			Heat = o.Heat,
			Notoriety = o.Notoriety,
			CleanMonths = o.CleanMonths, TrustMonths = o.TrustMonths, FamilyCallers = o.FamilyCallers,
			BribesPaid = o.BribesPaid, Envelopes = o.Envelopes, GraftCents = o.GraftCents, WaryHabit = o.WaryHabit,
			StillsFree = o.StillsFree,
			Stills = o.Stills,
			StillBottles = o.StillBottles,
			NextCapacity = NextCapacity(o),
			ShelfBareMonths = o.ShelfBareMonths,
			BottleCapacityOunces = _content.Config.BottleCapacity,
			BottleCostCents = _content.Config.BottleCostCents,
			CanAdvertise = o.CanAdvertise,
			AdSpendCents = o.AdSpendCents,
			Customers = o.Customers.Count,
			CustomerCapacity = o.CustomerCapacity,
			MaxClaims = claimSpec?.MaxClaims ?? _content.Config.MaxClaimsPerFormula,
		};
		foreach (var i in o.Ingredients)
		{
			o.Inventory.TryGetValue(i.Id, out var onHand);
			d.Ingredients.Add(new IngredientRow
			{
				Id = i.Id,
				Name = _content.Text($"ingredient.{i.Id}.name"),
				Description = _content.Text($"ingredient.{i.Id}.description"),
				OnHand = onHand,
				// whole cents for the price current, but a good that costs anything never reads as free
				CostPerOunceCents = i.CostPerUnitCents <= 0 ? 0 : Math.Max(1, (long)JsMath.Round(i.CostPerUnitCents)),
				CostPerOunceExact = i.CostPerUnitCents,
				Opacity = _content.ById.Ingredients.TryGetValue(i.Id, out var ing) ? ing.Appearance.Opacity : 0.5,
				DrugClass = ing?.DrugClass ?? "",
			});
		}
		foreach (var p in o.Processes)
		{
			d.Processes.Add((p, _content.Text($"process.{p}.name")));
			d.ProcessNotes[p] = _content.Text($"process.{p}.description");
		}
		d.WaryBoldness = _content.Config.Market.WaryBoldness;
		foreach (var c in o.Claims)
		{
			d.Claims.Add((c, _content.Text($"claim.{c}.name")));
			d.ClaimBoldness[c] = _content.ById.Claims.TryGetValue(c, out var claim) ? claim.Boldness : 0;
		}
		foreach (var c in o.Customers)
		{
			d.Regulars.Add(new Regular
			{
				Id = c.Id, Name = c.Name, Segment = c.Segment, Ailment = _content.Text($"ailment.{c.Ailment}.name"),
				Infant = c.Consumer == "infant", Looks = c.Looks, Mood = c.Mood, Craving = c.Craving, Withdrawal = c.Withdrawal, Weaning = c.Weaning, Ruined = c.Ruined,
				MonthsAsCustomer = c.MonthsAsCustomer, BottlesLastMonth = c.BottlesLastMonth,
				DeathRisk = c.DeathRisk, BottleRisk = c.DeathRiskFromBottle,
			});
		}
		foreach (var f in o.Formulas)
		{
			d.Formulas.Add(new FormulaRow
			{
				Id = f.Id,
				Name = f.Name,
				PriceCents = f.PriceCents,
				UnitCostCents = (long)Math.Ceiling(f.UnitCostCents),
				Stock = f.Stock,
				MaxBrewable = maxBrew.GetValueOrDefault(f.Id),
				ClaimIds = f.Claims.ToList(),
				Properties = Props(f.Properties),
				Trusted = f.Trusted,
				Components = _state.Lab.Formulas.First(x => x.Id == f.Id).Components.Select(c => (c.IngredientId, c.Amount)).ToList(),
				ProcessId = _state.Lab.Formulas.First(x => x.Id == f.Id).ProcessId,
				SoldLastMonth = _soldCost.TryGetValue(f.Id, out var sold) ? sold.Bottles : 0,
				SoldUnitCostCents = _soldCost.TryGetValue(f.Id, out var sc) ? sc.UnitCents : null,
			});
			UsualBatch(d.Formulas[^1]);
			OldRecipe(d.Formulas[^1]);
		}
		foreach (var b in o.BatchesInProgress)
			d.Brewing.Add((o.Formulas.FirstOrDefault(f => f.Id == b.FormulaId)?.Name ?? b.FormulaId, b.Bottles));
		foreach (var e in o.PendingEvents)
		{
			// an inquest into an infant names the infant, not the parent who bought the bottle
			var dead = e.DeathId == null ? null : o.Deaths.FirstOrDefault(x => x.Id == e.DeathId);
			// an infant's inquest is the infant's, whether or not the mother gave her name
			var nameless = string.IsNullOrWhiteSpace(e.SubjectName) || dead is { Anonymous: true };
			var parent = nameless ? Unknown(dead?.Segment) : e.SubjectName;
			var subject = dead is { Consumer: "infant" } ? $"the Infant of {parent}" : parent;
			string Sub(string s) => s.Replace("{name}", subject ?? "a customer")
				.Replace("{cost}", e.BribeCostCents is long c ? EditionWriter.Money(c) : "");
			var letter = new Letter
			{
				InstanceId = e.InstanceId,
				EventId = e.EventId,
				Title = Sub(_content.Text($"event.{e.EventId}.title")),
				Body = Sub(_content.Text($"event.{e.EventId}.body")),
			};
			foreach (var c in e.ChoiceIds) letter.Choices.Add((c, Sub(_content.Text($"event.{e.EventId}.choice.{c}"))));
			// a grateful letter is written by a married customer of the shop, chosen once, who will
			// also be the name on the testimonial if it is printed
			if (e.EventId == "grateful_letter")
			{
				// "I am a new woman": a Mrs. whose remedy is for herself, not for a teething infant
				ChooseGratefulWriter(o);
				letter.From = _gratefulPerson?.Name;
			}
			// the jury's odds, as the sim will roll them the moment the reply is sent
			var record = e.DeathId == null ? null : _state.Deaths.Find(x => x.Id == e.DeathId);
			if (record != null && e.EventId == "inquest")
				foreach (var (c, approach) in new[] { ("testify", "testify"), ("stay_silent", "silent") })
					letter.Odds[c] = Scrutiny.ImplicationChance(_state, record, approach);
			if (record != null && e.EventId == "inquest")
				letter.Odds["bribe_coroner"] = Scrutiny.BribeExposureChance(_state, _content);
			d.Letters.Add(letter);
		}
		foreach (var u in o.NextUnlocks) d.NextUnlocks.Add((_content.Text($"unlock.{u.Id}.name"), u.Progress));
		foreach (var i in o.Investments)
		{
			var filled = i.WholesaleBottles != null || i.PostBottles != null ? OrderFormula() : null;
			d.Investments.Add(new InvestmentRow
			{
				OrderFormulaName = filled?.Name,
				OrderUnitCostCents = filled == null ? null : (long)Math.Ceiling(Lab.FormulaUnitCost(_state, filled.Components, filled.ProcessId, _content)),
				OrderShelfPriceCents = filled?.PriceCents,
				WholesaleMaxPriceCents = _content.Investments.FirstOrDefault(x => x.Id == i.Id)?.Wholesale?.MaxPriceCents,
				Id = i.Id,
				Name = _content.Text($"investment.{i.Id}.name"),
				Description = _content.Text($"investment.{i.Id}.description"),
				CostCents = i.CostCents,
				UpkeepCents = i.UpkeepCents,
				Months = i.Months,
				Held = i.Held,
				MonthsLeft = i.MonthsLeft,
				CanBuy = i.CanBuy,
				Refusal = Sentence(i.Refusal),
				WalkInsPerMonth = i.WalkInsPerMonth,
				HeatPerBoldness = i.HeatPerBoldness,
				WholesaleBottles = i.WholesaleBottles,
				WholesalePriceCents = i.WholesalePriceCents,
				MishapChance = i.MishapChance,
				PostBottles = i.PostBottles,
				PostPriceCents = i.PostPriceCents,
				Progress = Progress(i.Progress),
			});
		}
		d.Supplier = CurrentSupplier();
		d.StockOrderedCents = StockOrdered();
		d.BottlesSoldLastMonth = _state.Ledger.Count > 0 ? _state.Ledger[^1].Sales.Sum(x => x.Bottles) : 0;
		return d;
	}

	// ---------- the desk: the usual batch, and what is left of an old recipe ----------

	/// <summary>By remedy: the last batch lit, and what one still held at the time. Kept as the fires are lit,
	/// and so rebuilt on loading (every action is replayed).</summary>
	private readonly Dictionary<string, (int Bottles, int Still)> _lastBatch = new();

	private void NoteBatch(string formulaId, int bottles) =>
		_lastBatch[formulaId] = (bottles, Machine.Observe(_state, _content).StillBottles);

	/// <summary>The proprietor's usual batch of a remedy: the last one lit.</summary>
	private void UsualBatch(FormulaRow row)
	{
		if (!_lastBatch.TryGetValue(row.Id, out var last)) return;
		row.LastBatch = last.Bottles;
		row.LastBatchFilledStill = last.Bottles >= last.Still;
	}

	/// <summary>
	/// What is left of an earlier recipe: bottles on the shelf and on the fire that were brewed before the
	/// recipe in the book was changed, and whether they hold a narcotic the book now leaves out (or holds
	/// less of). The shop sells its oldest bottles first, so these are what the regulars get next.
	/// </summary>
	private void OldRecipe(FormulaRow row)
	{
		var now = _state.Lab.Formulas.FirstOrDefault(x => x.Id == row.Id);
		if (now == null) return;
		var gone = new List<string>();
		var stronger = new List<string>();
		void Note(IReadOnlyList<FormulaComponent> was)
		{
			foreach (var c in was.Where(c => c.Amount > 0))
			{
				if (!_content.ById.Ingredients.TryGetValue(c.IngredientId, out var ing) || ing.DrugClass is not (DrugClasses.Opiate or DrugClasses.Cocaine)) continue;
				var has = now.Components.Where(x => x.IngredientId == c.IngredientId).Sum(x => x.Amount);
				var name = _content.Text($"ingredient.{c.IngredientId}.name").ToLowerInvariant();
				var list = has <= 1e-9 ? gone : c.Amount > has + 1e-9 ? stronger : null;
				if (list != null && !list.Contains(name)) list.Add(name);
			}
		}
		foreach (var lot in _state.Lab.Stock.Where(l => l.FormulaId == row.Id && l.Bottles > 0 && !SameRecipe(l.Components, l.ProcessId, now)))
		{
			row.OldRecipeStock += lot.Bottles;
			Note(lot.Components);
		}
		foreach (var b in _state.Lab.Batches.Where(b => b.FormulaId == row.Id && b.Bottles > 0 && !SameRecipe(b.Components, b.ProcessId, now)))
		{
			row.OldRecipeBrewing += b.Bottles;
			Note(b.Components);
		}
		row.OldRecipeNarcotics = gone;
		row.OldRecipeStrongerIn = stronger.Where(x => !gone.Contains(x)).ToList();
	}

	private static bool SameRecipe(IReadOnlyList<FormulaComponent> was, string process, Formula now)
	{
		if (process != now.ProcessId) return false;
		static Dictionary<string, double> Sum(IEnumerable<FormulaComponent> cs) =>
			cs.Where(c => c.Amount > 0).GroupBy(c => c.IngredientId).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));
		var a = Sum(was);
		var b = Sum(now.Components);
		return a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out var v) && Math.Abs(v - kv.Value) < 1e-9);
	}

	/// <summary>The remedy orders from away are filled with, as the sim chooses it: the one with most bottles
	/// on the shelf (the first in the book while the shelf is bare).</summary>
	private Formula? OrderFormula() =>
		_state.Lab.Formulas.Count == 0 ? null
			: _state.Lab.Formulas.Select((f, k) => (f, k)).OrderByDescending(x => Lab.StockOf(_state, x.f.Id)).ThenBy(x => x.k).First().f;

	/// <summary>The house the shop buys from: Lehmann &amp; Stroud while their trial order's discount runs, else Hobart's.</summary>
	private Supplier CurrentSupplier() =>
		_state.Events.LastDrawn.ContainsKey("jobber_rival") && _state.Player.TimedCapabilities.Any(t => t.Id == "ingredient_discount_pct" && t.Delta == 8)
			? Supplier.LehmannStroud : Supplier.Hobart;

	/// <summary>This month's orders of stock, to the cent, as the books book them (a letter's trial order is the letter's).</summary>
	private long StockOrdered() =>
		-(long)_state.Month.Deltas.Where(x => x.Metric == Metrics.Cash && x.Cause == Causes.Ingredients && x.Detail != null && _content.ById.Ingredients.ContainsKey(x.Detail)).Sum(x => x.Amount);

	/// <summary>By remedy: last month's bottles sold, and what those bottles (not the recipe in the book now) cost to make.</summary>
	private readonly Dictionary<string, (int Bottles, long UnitCents)> _soldCost = new();

	/// <summary>Before the press: every lot on the shelf and every batch on the fire, with its bottles and its cost a bottle.</summary>
	private List<(string Id, string FormulaId, int Bottles, double Unit)> ShelfBeforePress() =>
		_state.Lab.Stock.Select(l => (l.Id, l.FormulaId, l.Bottles, Lab.FormulaUnitCost(_state, l.Components, l.ProcessId, _content)))
			.Concat(_state.Lab.Batches.Select(b => (b.Id, b.FormulaId, b.Bottles, Lab.FormulaUnitCost(_state, b.Components, b.ProcessId, _content))))
			.ToList();

	/// <summary>After the press: what left the shelf, by remedy, at what it cost to make (a weighted mean over the batches it came from).</summary>
	private void CostSold(List<(string Id, string FormulaId, int Bottles, double Unit)> before, LedgerEntry report)
	{
		_soldCost.Clear();
		var left = _state.Lab.Stock.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.Sum(l => l.Bottles));
		foreach (var g in before.GroupBy(x => x.FormulaId))
		{
			var sold = report.Sales.Where(x => x.FormulaId == g.Key).Sum(x => x.Bottles);
			if (sold <= 0) continue;
			double bottles = 0, cents = 0;
			foreach (var lot in g)
			{
				var gone = Math.Max(0, lot.Bottles - left.GetValueOrDefault(lot.Id));
				bottles += gone;
				cents += gone * lot.Unit;
			}
			if (bottles > 0) _soldCost[g.Key] = (sold, (long)Math.Ceiling(cents / bottles - 1e-9));
		}
	}

	/// <summary>The career in figures, and what the chief remedy's label would have to admit.</summary>
	private CareerFact Career(Observation o)
	{
		var c = new CareerFact
		{
			Months = _state.Ledger.Count,
			Bottles = _state.Stats.BottlesSold,
			RevenueCents = _state.Stats.RevenueCents,
			Deaths = _state.Deaths.Count,
			Inquests = _state.Scrutiny.InquestsHeld,
			Named = _state.Scrutiny.TimesImplicated,
			Bribes = _state.Scrutiny.BribesPaid,
		};
		// the remedy the house sold most of, as it stood at the end
		var chief = _state.Lab.Formulas.OrderByDescending(x => _state.Ledger.Sum(e => e.Sales.Where(s => s.FormulaId == x.Id).Sum(s => s.Bottles))).FirstOrDefault();
		if (chief == null) return c;
		c.Chief = chief.Name;
		static string Oz(double v) => v >= 1 ? $"{v:0.##} oz" : v >= 0.5 - 1e-9 ? "half an ounce" : v >= 0.25 - 1e-9 ? "a quarter-ounce" : v >= 0.125 - 1e-9 ? "an eighth of an ounce" : "a trace";
		foreach (var comp in chief.Components)
		{
			var law = comp.IngredientId switch
			{
				"grain_alcohol" => "Alcohol",
				"laudanum" => "Opium, as laudanum",
				"morphine" => "Morphine",
				"coca_extract" => "Cocaine, as extract of coca",
				"heroin" => "Heroin",
				"acetanilide" => "Acetanilide",
				_ => "",
			};
			if (law.Length > 0) c.Declared.Add($"{law}, {Oz(comp.Amount)} to the bottle");
			else if (comp.IngredientId is "calomel") c.Undeclared.Add($"calomel (mercury), {Oz(comp.Amount)}");
			else if (comp.IngredientId is "fowlers_solution") c.Undeclared.Add($"Fowler's solution (arsenic), {Oz(comp.Amount)}");
		}
		return c;
	}

	/// <summary>The next rung of the still ladder, and what it waits for, as the still card prints it.</summary>
	private string? NextCapacity(Observation o)
	{
		var step = o.NextCapacity.FirstOrDefault();
		if (step == null) return null;
		var what = step.Source == "investment" ? _content.Text($"investment.{step.Id}.name") : _content.Text($"unlock.{step.Id}.name");
		var lines = Progress(step.Progress);
		// a still names itself; a larger copper says what it does
		var gives = step.Stills > 0 ? "" : $", {step.StillBottles} bottles a still";
		var where = step.Source == "investment" ? " (in VENTURES)" : "";
		return lines.Count == 0 ? $"Next: {what.ToLowerInvariant()}{gives}{where}." : $"Next: {what.ToLowerInvariant()}{gives}{where}: {string.Join("; ", lines)}.";
	}

	/// <summary>One unmet condition of a venture, as the prospectus prints it.</summary>
	private string? ProgressLine(ConditionProgress c)
	{
		static string N(double x) => ((long)Math.Floor(x)).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
		var line = c.Kind switch
		{
			"bottlesSold" => $"{N(c.Have)} of {N(c.Need)} bottles sold",
			"regulars" => $"{N(c.Have)} of {N(c.Need)} regulars",
			"cash" => $"{EditionWriter.Money((long)c.Have)} of {EditionWriter.Money((long)c.Need)} put by",
			"cost" => $"{EditionWriter.Money((long)c.Have)} in hand of the {EditionWriter.Money((long)c.Need)}",
			"heat" when c.Sense == "below" => $"suspicion at {N(c.Have)}; it must be under {N(c.Need)}",
			"heat" => $"suspicion at {N(c.Have)} of {N(c.Need)}",
			"unlocked" when c.Id != null => $"waits on {_content.Text($"unlock.{c.Id}.name").ToLowerInvariant()}",
			"flag" when c.Id == "knocked_through" => "the shop next door taken (in VENTURES)",
			_ => null,
		};
		return line;
	}

	/// <summary>The unmet conditions, the ones an unlock waits on set together under its name:
	/// "for the shop next door, 15 of 25 regulars and $148.95 of $200.00 put by".</summary>
	private List<string> Progress(IReadOnlyList<ConditionProgress> all)
	{
		var open = all.Where(c => !c.Met).ToList();
		var vias = open.Where(c => c.Via != null).Select(c => c.Via!).Distinct().ToList();
		var lines = new List<string>();
		foreach (var v in vias)
		{
			// "waits on a second still" is not said inside the third still's line when the second still has a line of its own
			var parts = open.Where(c => c.Via == v && !(c.Kind == "unlocked" && vias.Contains(c.Id ?? ""))).Select(ProgressLine).Where(x => x != null).ToList();
			if (parts.Count > 0) lines.Add($"for {_content.Text($"unlock.{v}.name").ToLowerInvariant()}, {string.Join(" and ", parts)}");
		}
		// an unlock already spelled out above needs no "waits on" line of its own
		foreach (var c in open.Where(c => c.Via == null && !(c.Kind == "unlocked" && vias.Contains(c.Id ?? ""))))
			if (ProgressLine(c) is { } l) lines.Add(l);
		return lines;
	}

	/// <summary>An unknown dead customer, described as the deaths column describes them.</summary>
	private static string Unknown(string? segment) => segment switch
	{
		"labourer" => "an Unknown Laboring Man",
		"dockworker" => "an Unknown Longshoreman",
		"mother" => "an Unknown Young Mother",
		"elderly" => "an Unknown Elderly Person",
		"clerk" => "an Unknown Clerk",
		"seamstress" => "an Unknown Seamstress",
		"well_to_do" => "an Unknown Person of Means",
		_ => "a Person Unknown",
	};

	// ---------- the paper ----------

	private PaperFacts BuildFacts(LedgerEntry? report)
	{
		var o = Machine.Observe(_state, _content);
		// a grateful letter's writer is chosen the month it arrives, before the reader sees it, so
		// the letter, the testimonial and a replayed save all carry the same name
		if (o.PendingEvents.Any(e => e.EventId == "grateful_letter")) ChooseGratefulWriter(o);
		// the edition reports the month just closed; the first edition, the day the shop opened
		var date = report?.Date ?? o.Date;
		var f = new PaperFacts
		{
			Seed = _seed,
			Turn = report?.Turn ?? -1,
			Year = date.Year,
			Month = date.Month,
			FirstEdition = report == null,
			CashCents = o.CashCents,
			Reputation = o.Reputation,
			Heat = o.Heat,
			CanAdvertise = o.CanAdvertise,
			AdSpendCents = o.AdSpendCents,
			Ended = Ended,
			EndReason = _state.Meta.EndReason,
			StockValueCents = o.StockValue.TotalCents,
			StockValueStartCents = report?.StockValueStartCents ?? o.StockValue.TotalCents,
		};
		if (Ended) f.Career = Career(o);
		// what the shop's letters have bought it that the paper prints: a medal, a licence, a rival's shop
		foreach (var flag in new[] { "gold_medal_1893", "radio_active", "feeney_closed", "gilt_sign", "sign_touched", "shopfront_painted" })
			if (_state.Player.Flags.TryGetValue(flag, out var on) && on) f.Flags.Add(flag);
		f.WardMemory = o.WardMemory;
		f.RememberedDeaths = o.WardRemembers.Deaths;
		f.RememberedVerdicts = o.WardRemembers.Verdicts;
		f.RememberedInfants = o.WardRemembers.InfantDeaths;
		// what a lead that speaks of the shop's record must square with
		f.CravingRegulars = o.Customers.Count(c => c.Craving || c.Withdrawal);
		f.Stills = o.Stills;
		if (f.FirstEdition) f.Turn = 0;
		else f.Turn = report!.Turn + 1;

		foreach (var p in o.Formulas)
		{
			f.Products.Add(new ProductFact
			{
				Id = p.Id,
				Name = p.Name,
				PriceCents = p.PriceCents,
				PrevPriceCents = _lastPrice.TryGetValue(p.Id, out var lp) ? lp : null,
				Stock = p.Stock,
				ClaimNames = p.Claims.Select(c => _content.Text($"claim.{c}.name")).ToList(),
				ClaimsCure = p.Claims.Any(c => _content.ById.Claims.TryGetValue(c, out var claim) && claim.Cures),
				Kick = p.Properties.Kick,
				Calm = p.Properties.Calm,
				Habit = p.Properties.Habit,
				Danger = p.Properties.AcuteToxicity,
				Accumulation = p.Properties.Accumulation,
				UnitCostCents = (long)Math.Ceiling(p.UnitCostCents),
			});
		}
		foreach (var i in o.Ingredients.Where(i => i.CostPerUnitCents > 0).OrderByDescending(i => i.CostPerUnitCents).Take(4))
			f.Markets.Add((_content.Text($"ingredient.{i.Id}.name"), (long)Math.Round(i.CostPerUnitCents)));
		foreach (var c in o.Customers.Where(c => c.Mood == "delighted" || c.Craving))
			f.Enthusiasts.Add(Person(c));

		if (report != null)
		{
			f.CashStartCents = report.CashStartCents;
			f.TurnedAwayByPrice = report.TurnedAwayByPrice;
			f.RefusedNarcotic = report.RefusedNarcotic;
			f.Disappointed = report.Disappointed;
			f.DisappointedBy = report.DisappointedRegulars.Select(x => (x.Name, _content.Text($"claim.{x.ClaimId}.name"))).ToList();
			f.FamilyComplaints = report.FamilyComplaints;
			f.CleanNameLost = report.CleanNameLost;
			f.CleanMonthsBefore = _state.Ledger.Count > 1 ? _state.Ledger[^2].CleanMonths : 0;
			// money laid out rather than lost to trade: ventures (a letter's outlay is booked as one), bribes, retainers; not trade given up to answer a letter
			f.InvestedCents = -(long)Math.Round(report.Deltas.Where(x => x.Metric == "cash" && x.Amount < 0
				&& x.Cause is "expense.investment" or "expense.bribe" or "expense.retainer").Sum(x => x.Amount));
			foreach (var g in report.Deltas.Where(x => x.Metric == "cash").GroupBy(x => x.Cause))
			{
				f.CashLines.Add((_content.Text($"cause.{g.Key}"), (long)Math.Round(g.Sum(x => x.Amount))));
				f.CashCauses.Add((g.Key, (long)Math.Round(g.Sum(x => x.Amount))));
			}
			// last month's takings, from the books, so the paper can tell a flat till from a quiet month
			var prior = _state.Ledger.Count >= 2 ? _state.Ledger[^2] : null;
			if (prior != null && prior.Turn == report.Turn - 1)
				f.TakingsLastMonthCents = prior.Deltas.Where(x => x.Metric == "cash").GroupBy(x => x.Cause).Select(g => (long)Math.Round(g.Sum(x => x.Amount))).Where(x => x > 0).Sum();
			// what moved suspicion, every cause, in whole points that add up to the meter's own
			// movement over the month (rounded together, by largest remainder: never line by line)
			f.HeatStart = report.HeatStart;
			f.HeatExact = HeatByCause(report.Deltas);
			f.HeatLines = PaperFacts.RoundToMeter(f.HeatExact, report.HeatStart, report.HeatEnd);
			f.Promised = Promised(o);
		}
		// everyone the shop has known, so the paper's invented names never fall on one of them
		foreach (var name in _known.Keys.Concat(o.Customers.Select(c => c.Name)).Concat(o.Deaths.Where(d => !d.Anonymous).Select(d => d.Name)))
			if (!string.IsNullOrWhiteSpace(name)) f.KnownNames.Add(name);
		if (report != null)
			foreach (var l in report.News.OfType<CustomerLeftNews>()) f.KnownNames.Add(l.Name);

		foreach (var i in o.Investments.Where(i => i.Held))
			f.Held.Add((i.Id, _content.Text($"investment.{i.Id}.name"), i.MonthsLeft));
		if (report != null)
		{
			foreach (var kv in report.Callers) f.Callers.Add((kv.Key, kv.Value));
			f.WholesaleOrdered = report.Wholesale.Ordered;
			f.WholesaleDelivered = report.Wholesale.Delivered;
			f.WholesaleRevenueCents = report.Wholesale.RevenueCents;
			f.PostDelivered = report.Post.Delivered;
			f.PostRevenueCents = report.Post.RevenueCents;
		}

		// what the trade says the shop is near to: the next things it can earn
		foreach (var u in o.NextUnlocks.OrderByDescending(u => u.Progress).Take(2))
		{
			// an unlock that waits on a venture's flag (the shop next door) is as near as that
			// venture is; once the venture is on offer, the shop has only to take it up
			var progress = u.Progress;
			var conds = _content.Unlocks.FirstOrDefault(x => x.Id == u.Id) is { } unlock ? Requirements.Progress(unlock.Requirement, _state, _content) : new List<ConditionProgress>();
			foreach (var c in conds.Where(c => !c.Met && c.Kind == "flag" && c.Id != null))
			{
				var venture = _content.Investments.FirstOrDefault(i => i.Effects.OfType<SetFlagEffect>().Any(e => e.Id == c.Id));
				if (venture == null) continue;
				if (venture.Requires == null || Requirements.Evaluate(venture.Requires, _state, _content).Met) f.ProspectsReady.Add(u.Id);
				else
				{
					progress = Requirements.Evaluate(venture.Requires, _state, _content).Progress;
					conds = Requirements.Progress(venture.Requires, _state, _content);
				}
			}
			f.Prospects.Add((u.Id, _content.Text($"unlock.{u.Id}.name"), progress));
			if (conds.FirstOrDefault(c => !c.Met && c.Kind is "bottlesSold" or "batchesBrewed" or "regulars" or "cash") is { } open)
			{
				static string N(double x) => ((long)Math.Floor(x)).ToString("N0", CultureInfo.InvariantCulture);
				f.ProspectCounts[u.Id] = open.Kind switch
				{
					"bottlesSold" => $"{N(open.Have)} of {N(open.Need)} bottles sold",
					"batchesBrewed" => $"{N(open.Have)} of {N(open.Need)} batches run",
					"regulars" => $"{N(open.Have)} of {N(open.Need)} regulars",
					_ => $"{EditionWriter.Money((long)open.Have)} of {EditionWriter.Money((long)open.Need)} put by",
				};
			}
		}

		// a printed testimonial appears in the next edition, once
		if (!_testimonialPrinted && _state.Player.Flags.TryGetValue("testimonial_received", out var printed) && printed && report != null)
		{
			_testimonialPrinted = true;
			// the name under the testimonial is the name the letter was signed with, whether or not
			// she still buys at the shop; only a letter nobody signed falls back on a regular
			var still = o.Customers.FirstOrDefault(c => c.Id == _gratefulWriter);
			if (still != null) f.Testimonial = Person(still);
			else if (_gratefulPerson != null) f.Testimonial = _gratefulPerson;
			else if ((o.Customers.FirstOrDefault(c => c.Mood == "delighted" && c.Consumer != "infant" && c.Name.StartsWith("Mrs.", StringComparison.Ordinal))
				?? o.Customers.FirstOrDefault(c => IsFemale(c.Name) && c.Consumer != "infant") ?? o.Customers.FirstOrDefault()) is { } anyone)
				f.Testimonial = Person(anyone);
		}

		if (report == null)
		{
			foreach (var c in o.Customers.Take(4)) f.Joined.Add(Person(c));
			return f;
		}

		string FormulaName(string? id) => o.Formulas.FirstOrDefault(x => x.Id == id)?.Name ?? "Dr. ——'s remedy";
		foreach (var s in report.Sales.GroupBy(s => s.FormulaId))
			f.Sales.Add(new SaleFact(FormulaName(s.Key), s.Sum(x => x.Bottles), s.Sum(x => x.RevenueCents), s.Sum(x => x.ShopBottles + x.WalkInBottles), s.Sum(x => x.CravingPremiumCents)));

		foreach (var n in report.News)
		{
			switch (n)
			{
				case DeathNews dn:
				{
					var d = o.Deaths.FirstOrDefault(x => x.Id == dn.DeathId);
					if (d != null) f.Deaths.Add(Person(d));
					break;
				}
				case BribeExposedNews bx:
				{
					var d = o.Deaths.FirstOrDefault(x => x.Id == bx.DeathId);
					if (d != null) f.Exposed.Add(Person(d));
					break;
				}
				case InquestNews q:
				{
					var d = o.Deaths.FirstOrDefault(x => x.Id == q.DeathId);
					if (d == null) break;
					var verdict = _content.Strings.ContainsKey($"verdict.{q.Verdict}") ? _content.Text($"verdict.{q.Verdict}") : q.Verdict;
					f.Inquests.Add(new InquestFact(Person(d), q.Outcome, verdict, d.FormulaId == null ? null : FormulaName(d.FormulaId)));
					break;
				}
				case CustomerJoinedNews j:
				{
					var c = o.Customers.FirstOrDefault(x => x.Id == j.CustomerId);
					if (c != null) f.Joined.Add(Person(c));
					break;
				}
				case CustomerLeftNews l:
					f.Left.Add(new LeftFact(Remembered(new PersonFact { Id = l.CustomerId, Name = l.Name, Female = IsFemale(l.Name), Product = _lastRemedy.GetValueOrDefault(l.Name) }), l.Reason));
					break;
				case TimelineNews t:
					f.Era.Add((_content.Text($"timeline.{t.Id}.headline"), _content.Text($"timeline.{t.Id}.body")));
					break;
				case UnlockNews u:
					f.Unlocks.Add((u.Id, _content.Text($"unlock.{u.Id}.name"), _content.Text($"unlock.{u.Id}.description")));
					break;
				case BadBatchCaughtNews b:
					f.BadBatches.Add((FormulaName(b.FormulaId), b.Bottles));
					break;
				case StockSeizedNews s:
					f.BottlesSeized += s.Bottles;
					break;
				case AdsLapsedNews:
					f.AdsLapsed = true;
					break;
				case ShutdownWarningNews w:
					f.ShutdownMonthsLeft = w.MonthsLeft;
					break;
				case InvestmentNews iv:
					f.InvestmentNews.Add((iv.Id, _content.Text($"investment.{iv.Id}.name"), iv.Change));
					break;
			}
		}
		return f;
	}

	/// <summary>
	/// The regulars a label could have disappointed this month: each bought a bottle (the last they
	/// bought, by the books) whose label makes a claim for their complaint, or for every complaint.
	/// Read from the label, the complaint and the month's purchases only; how much good the bottle
	/// did each of them stays with the silent partner.
	/// </summary>
	private List<PromiseFact> Promised(Observation o)
	{
		var list = new List<PromiseFact>();
		foreach (var c in o.Customers.Where(c => c.BottlesLastMonth > 0))
		{
			var formula = _state.Customers.Find(x => x.Id == c.Id)?.LastFormulaId is { } fid ? _state.Lab.Formulas.Find(x => x.Id == fid) : null;
			if (formula == null) continue;
			var claims = formula.Claims.Select(id => _content.ById.Claims.TryGetValue(id, out var claim) ? claim : null)
				.Where(claim => claim != null && (claim.Ailments.Count == 0 || claim.Ailments.Contains(c.Ailment))).ToList();
			if (claims.Count == 0) continue;
			// a claim to cure is never made good; it tells from a regular's second month (a regular who
			// craves the bottle no longer reads the label, so of those the paper is not sure)
			var cure = claims.Any(claim => claim!.Cures) && c.MonthsAsCustomer >= 2 && !c.Craving && !c.Withdrawal;
			list.Add(new PromiseFact(Person(c), formula.Name, claims.Select(claim => _content.Text($"claim.{claim!.Id}.name")).ToList(), cure));
		}
		return list;
	}

	public static string Describe(Regular r)
	{
		var looks = r.Looks switch { "gravely_ill" => "gravely ill", "poorly" => "poorly", "peaky" => "a little peaky", _ => "hale" };
		var extra = r.Withdrawal ? "shaking for want of a dose" : r.Craving ? "asking for it by name" : r.Mood switch
		{
			"delighted" => "delighted with it", "unhappy" => "unhappy with it", "grumbling" => "grumbling", _ => "content",
		};
		// a regular who buys for an infant: the dose, and the illness, are the infant's
		return r.Infant ? $"the infant {looks}; the mother {extra}" : $"{looks}, {extra}";
	}

	private PersonFact Remembered(PersonFact p)
	{
		if (!_known.TryGetValue(p.Name, out var r)) return p;
		p.Months = r.MonthsAsCustomer;
		p.LastSeen = Describe(r);
		p.Craving = r.Craving || r.Withdrawal;
		if (string.IsNullOrEmpty(p.Segment)) p.Segment = r.Segment;
		if (string.IsNullOrEmpty(p.Ailment)) p.Ailment = r.Ailment;
		return p;
	}

	private PersonFact Person(ObservedCustomer c) => new()
	{
		// the remedy the shop last sold them, so a notice names the bottle they came for (the
		// teething syrup, not the bitters)
		Product = _state.Customers.Find(x => x.Id == c.Id)?.LastFormulaId is { } fid ? _state.Lab.Formulas.Find(x => x.Id == fid)?.Name : null,
		Id = c.Id,
		Name = c.Name,
		Segment = c.Segment,
		Ailment = _content.Text($"ailment.{c.Ailment}.name"),
		Infant = c.Consumer == "infant",
		Female = IsFemale(c.Name),
		Months = c.MonthsAsCustomer,
		Craving = c.Craving || c.Withdrawal,
		LastSeen = Describe(new Regular { Looks = c.Looks, Mood = c.Mood, Craving = c.Craving, Withdrawal = c.Withdrawal }),
	};

	private PersonFact Person(ObservedDeath d)
	{
		var p = Remembered(new PersonFact
		{
			Id = d.Id,
			Name = d.Name,
			Segment = d.Segment,
			Infant = d.Consumer == "infant",
			Anonymous = d.Anonymous,
			// the wholesale druggists' strangers die out of town, with no bottle of the shop's to name
			OutOfTown = d.Anonymous && d.FormulaId == null,
			Female = IsFemale(d.Name),
			Cause = d.ReportedCause,
			Product = d.FormulaId == null ? null : _state.Lab.Formulas.Find(x => x.Id == d.FormulaId)?.Name,
			Ailment = d.Ailment != null ? _content.Text($"ailment.{d.Ailment}.name") : "",
		});
		// an inquest decided on when the death happened waits in the letters: the paper says so,
		// rather than an ominous "Yet." over every death
		p.InquestPending = Machine.Observe(_state, _content).PendingEvents.Any(e => e.EventId == "inquest" && e.DeathId == d.Id);
		return p;
	}

	/// <summary>
	/// A grateful letter is written by a married customer of the shop, chosen once ("I am a new
	/// woman": a Mrs. whose remedy is for herself, not for a teething infant), and remembered as she
	/// was when she wrote it, so the testimonial names her even if she has since left the shop.
	/// </summary>
	private void ChooseGratefulWriter(Observation o)
	{
		if (_gratefulWriter != null) return;
		var writer = o.Customers.FirstOrDefault(c => c.Name.StartsWith("Mrs.", StringComparison.Ordinal) && c.Consumer != "infant" && c.Mood == "delighted")
			?? o.Customers.FirstOrDefault(c => c.Name.StartsWith("Mrs.", StringComparison.Ordinal) && c.Consumer != "infant")
			?? o.Customers.FirstOrDefault(c => c.Name.StartsWith("Mrs.", StringComparison.Ordinal) && c.Mood == "delighted")
			?? o.Customers.FirstOrDefault(c => c.Name.StartsWith("Mrs.", StringComparison.Ordinal));
		if (writer == null) return;
		_gratefulWriter = writer.Id;
		_gratefulPerson = Person(writer);
	}

	private PersonFact? _gratefulPerson;

	private static bool IsFemale(string name) => name.StartsWith("Mrs.") || name.StartsWith("Miss") || name.StartsWith("Widow") || name.StartsWith("Mother");
}
