using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Panacea.Game;
using Panacea.Paper;

namespace Panacea.UI;

/// <summary>
/// The month's work, done on next edition's proof. Left: the proof page (your space on it, the
/// lead story still blank) and the counter, where the regulars stand and Death waits behind the
/// one nearest the end. Right: the composing bench (type case, letters, the works, the books
/// and the press). Detailed tools open as slips laid over the proof.
/// </summary>
public partial class ProofView : Control
{
	private IGame _game = null!;
	private string? _drawer;
	public event Action? PressRequested;
	/// <summary>Raised after every rebuild (an action changed the game), so the footer can follow.</summary>
	public event Action? Changed;
	private Button? _lever;

	public void FocusLever() { if (_drawer == null && _lever != null && IsInstanceValid(_lever)) _lever.GrabFocus(); }

	/// <summary>
	/// Coming to the proof, the keyboard starts where the month's work starts: the formula book
	/// while there is no remedy, the still while it is cold and has something to brew, else the press.
	/// </summary>
	public void FocusStart()
	{
		if (_drawer != null || _game == null) { FocusLever(); return; }
		var d = _game.Desk();
		var start = d.Formulas.Count == 0 ? "formula" : d.Brewing.Count == 0 && d.StillsFree > 0 && d.Formulas.Sum(f => f.Stock) < 24 ? "still" : null;
		var b = start == null ? null : Opener(start);
		if (b != null) b.GrabFocus(); else FocusLever();
	}

	/// <summary>Closes an open tool slip; false if none was open.</summary>
	public bool CloseDrawer()
	{
		if (_drawer == null) return false;
		Sfx.Play("slip", -4f, 0.04f, 0.85f);
		var was = _drawer;
		_drawer = null;
		DropBench();
		Rebuild();
		// the keyboard goes back to the button that opened the drawer, never to the press
		// (a regular's page was opened from the counter: back to the counter, and to that regular)
		var fromCounter = was == "regulars" && _inHand != null;
		_inHand = null;
		Callable.From(() =>
		{
			// (the letters button is gone once the post is answered: then the still, not the press)
			var b = fromCounter && _counter != null && IsInstanceValid(_counter) && _counter.FocusMode == FocusModeEnum.All ? _counter : Opener(was) ?? Opener("still");
			if (b != null) b.GrabFocus(); else FocusLever();
		}).CallDeferred();
		return true;
	}

	/// <summary>Marks a ticket as the one that opens a drawer, so the keyboard can be handed back to it.</summary>
	private static T Opens<T>(T b, string drawer) where T : Control { b.SetMeta("opens", drawer); return b; }

	/// <summary>The ticket on the bench that opens a drawer, if it can be pressed.</summary>
	private Control? Opener(string drawer) =>
		Print.Focusables(this).FirstOrDefault(x => x.HasMeta("opens") && (string)x.GetMeta("opens") == drawer && !(x is BaseButton { Disabled: true }));

	public ProofView()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
	}

	// the proof is laid out for the text size: a change in the settings sets it again at once
	public override void _EnterTree() => LargePrint.Changed += OnTextSize;
	public override void _ExitTree() => LargePrint.Changed -= OnTextSize;

	private void OnTextSize()
	{
		if (_game == null || !IsInsideTree()) return;
		if (_drawer == "type" && LargePrint.Level == 0) _drawer = null;
		DropBench();
		Rebuild();
	}

	public void Bind(IGame game)
	{
		_note = null;
		_game = game;
		_drawer = null;
		_inHand = null;
		DropBench();
		Rebuild();
	}

	/// <summary>The month the bench was last set for: a new proof starts with every scroll at its top.</summary>
	private int _month = -1;
	/// <summary>The counter, which is one stop for the keyboard.</summary>
	private Control? _counter;
	/// <summary>Which of the counter's pages is shown, where the regulars worth a card are more than fit at the text size.</summary>
	private int _counterPage;
	/// <summary>The regular the keyboard has in hand at the counter.</summary>
	private string? _counterSel;
	/// <summary>The regular whose page THE REGULARS is open at, when it was opened from their card.</summary>
	private string? _inHand;

	private void Refresh() => Rebuild();

	/// <summary>Opens a tool over the proof: letters, still, formula or supplies.</summary>
	private bool _drawerOpened;
	private bool _skipRestore;
	private Control? _holder;
	private int _slipsScroll;
	/// <summary>The remedy whose label the type case is setting, when there is more than one.</summary>
	private string? _adFormula;

	/// <summary>
	/// While a drawer is open, Tab and Shift+Tab go round the drawer's own controls only: the bench
	/// behind the shade is out of reach until the drawer is put down.
	/// </summary>
	/// <summary>The stills and the ventures on offer when those drawers were last opened.</summary>
	private int _seenStills, _seenOffers;
	/// <summary>Whom Death stands beside at the counter this month, if anyone.</summary>
	private string? _deathBeside;
	/// <summary>The regular Death stands beside, for the warning that says why.</summary>
	private Regular? _deathRegular;

	/// <summary>
	/// The keyboard never stands nowhere: when an action takes away the focused control (the fire
	/// lit, a slip reset) focus goes to the drawer's first control, or the works, rather than to none.
	/// </summary>
	public override void _Process(double delta)
	{
		if (!KeyboardAid.Keyboard || !IsVisibleInTree()) return;
		var owner = GetViewport().GuiGetFocusOwner();
		if (owner != null && owner.IsVisibleInTree()) return;
		if (_drawer != null && _holder != null && IsInstanceValid(_holder))
			Print.Focusables(_holder).FirstOrDefault(c => !(c is BaseButton { Disabled: true }))?.GrabFocus();
		else if (_drawer == null)
			(Opener("still") ?? (_lever != null && IsInstanceValid(_lever) && _lever.IsInsideTree() ? _lever : null))?.GrabFocus();
	}

	public override void _Input(InputEvent e)
	{
		if (_drawer == null || _holder == null || !IsInstanceValid(_holder) || !IsVisibleInTree()) return;
		// (Shift+Tab is matched first, and exactly: Tab's own action matches it too, whatever is held
		// with it, and took it forwards)
		var prev = e.IsActionPressed("ui_focus_prev", false, true);
		var next = !prev && e.IsActionPressed("ui_focus_next", false, true);
		// the arrow keys walk the drawer too, in reading order, and never out onto the bench
		// behind it (a control that uses the arrows itself, a slider, a text field, a jar on the
		// shelf, keeps them)
		var owner = GetViewport().GuiGetFocusOwner();
		var ownsArrows = owner is Godot.Range or LineEdit or TextEdit or Print.IArrowKeys || owner != null && owner.HasMeta("arrows");
		if (!ownsArrows)
		{
			prev |= e.IsActionPressed("ui_up") || e.IsActionPressed("ui_left");
			next |= !prev && (e.IsActionPressed("ui_down") || e.IsActionPressed("ui_right"));
		}
		if (!next && !prev) return;
		if (Print.Step(_holder, owner, next: !prev)) GetViewport().SetInputAsHandled();
	}
	private FormulaBench? _bench;
	private Control? _tool;
	private string? _toolKind;

	private void DropBench()
	{
		if (_tool != null) { _tool.GetParent()?.RemoveChild(_tool); _tool.QueueFree(); _tool = null; _toolKind = null; }
		if (_bench == null) return;
		_bench.GetParent()?.RemoveChild(_bench);
		_bench.QueueFree();
		_bench = null;
	}

	/// <summary>True while Death stands at someone's shoulder on the counter.</summary>
	public bool DeathPresent { get; private set; }

	public void DemoPour(IReadOnlyList<string> ids) => _bench?.Demo(ids);

	public void OpenDrawer(string which)
	{
		// a game that has ended has no proof to open a drawer on
		if (_game == null) return;
		// (the type case is a drawer only at the larger sizes; at the regular size it is on the bench)
		if (which == "type" && LargePrint.Level == 0) return;
		_drawerOpened = true;
		_drawer = which;
		_drawerScroll = 0;
		Rebuild();
	}

	/// <summary>Opens THE REGULARS at one regular's page (from their card or figure at the counter).</summary>
	private void OpenRegular(string id)
	{
		_inHand = id;
		_counterSel = id;
		OpenDrawer("regulars");
	}

	/// <summary>Where the open drawer is scrolled to, kept while the bench is set again under it.</summary>
	private int _drawerScroll;

	private string? _note;
	private bool _punch;

	private void Act(string? error)
	{
		_note = error;
		_punch = error == null;
		Rebuild();
	}

	public void Rebuild()
	{
		// a keyboard player keeps their place on the bench when it is reset after a click
		var keep = Print.FocusIndex(this);
		_bench?.GetParent()?.RemoveChild(_bench);
		_tool?.GetParent()?.RemoveChild(_tool);
		foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
		var m = _game.Desk();
		// a new proof: every scroll starts at its top and the counter at its first page (within the
		// month they stay where the player left them, however often the bench is set again)
		if (m.Turn != _month)
		{
			_month = m.Turn;
			_slipsScroll = 0;
			_scrolled.Clear();
			_counterPage = 0;
			_counterSel = null;
		}

		var root = new HBoxContainer();
		root.SetAnchorsPreset(LayoutPreset.FullRect);
		root.OffsetLeft = 22; root.OffsetRight = -22; root.OffsetTop = 18; root.OffsetBottom = -14;
		root.AddThemeConstantOverride("separation", 20);
		AddChild(root);

		// the proof column; drawers are laid over exactly this area
		var leftStack = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		root.AddChild(leftStack);
		var left = new VBoxContainer();
		// the proof, the counter and the bench are laid out for every text size: their type is set
		// at the size asked for and never shrunk to fit, and what runs long there scrolls
		LargePrint.NoFit(left);
		left.SetAnchorsPreset(LayoutPreset.FullRect);
		left.AddThemeConstantOverride("separation", 12);
		leftStack.AddChild(left);
		// the counter first: it decides whom Death stands beside, and the notes on the proof say why
		var counterStrip = Counter(m);
		var warn = Warnings(m, out var nothing, out var unansweredInquests);
		left.AddChild(ProofPage(m, warn));
		left.AddChild(counterStrip);

		var bench = new VBoxContainer { CustomMinimumSize = new Vector2(BenchWidth, 0) };
		LargePrint.NoFit(bench);
		bench.AddThemeConstantOverride("separation", 10);
		root.AddChild(bench);
		// the type case takes what height is left, and scrolls under its own title; the post, the
		// drawer tickets and the lever are of fixed height for the text size, stacked from the foot of
		// the bench, so they stand in the same place in every month. At the larger sizes the case's
		// tickets (the sizes of space, ten claims) do not fit the bench at a size worth reading: the
		// case opens as a drawer, like the other tools (YOUR SPACE on the proof shows what is set), and
		// the bench has the works in full and THE MONTH SO FAR, which leaves the notes the whole of
		// the proof's middle column
		if (LargePrint.Level == 0)
		{
			bench.AddChild(TypeCase(m));
			bench.AddChild(WorksSlip(m));
		}
		else
		{
			bench.AddChild(WorksSlip(m));
			bench.AddChild(MonthSlip(m));
		}
		var post = LettersSlip(m);
		post.CustomMinimumSize = new Vector2(0, PostHeight);
		bench.AddChild(post);
		bench.AddChild(DrawerRow(m));
		bench.AddChild(Lever(nothing || unansweredInquests > 0));

		if (_drawer != null)
		{
			var drawer = Drawer(_drawer);
			// at the larger sizes the formula book is laid across the whole table: its shelf, glass,
			// assay and price need the width to be read without cutting a label short
			if (_drawer == "formula" && LargePrint.Level > 0)
			{
				drawer.SetAnchorsPreset(LayoutPreset.FullRect);
				drawer.OffsetLeft = 22; drawer.OffsetRight = -22; drawer.OffsetTop = 18; drawer.OffsetBottom = -14;
				AddChild(drawer);
			}
			else leftStack.AddChild(drawer);
			// while a drawer is open the bench is out of reach of the mouse as well as the keyboard
			// (dimmed only a little: the cash and the suspicion stay readable while a letter asks for money)
			bench.Modulate = new Color(1, 1, 1, 0.88f);
			void Lock(Node n) { foreach (var k in n.GetChildren()) { if (k is Control c) c.MouseFilter = MouseFilterEnum.Ignore; Lock(k); } }
			Lock(bench);
		}
		if (!_skipRestore) Print.RestoreFocus(this, keep);
		_skipRestore = false;
		Changed?.Invoke();
	}


	/// <summary>The compositor's notes under the case, most urgent first.</summary>
	private List<string> Warnings(DeskModel m, out bool nothing, out int unansweredInquests)
	{
		var warn = new List<string>();
		// who may die comes first, before anything else the compositor has to say: at the larger
		// sizes the box shows a few lines and scrolls, and this is the note that must not be under the fold
		warn.AddRange(DangerNotes(m));
		// bottles of an older recipe still on the shelf or the fire sell first: say so beside the danger notes
		warn.AddRange(m.Formulas.Where(f => f.HasOldRecipe).Select(f => MonthBook.OldRecipeNote(f, m.Formulas.Count > 1, false)).OfType<string>().Where(n => n.Length > 0));
		unansweredInquests = m.Letters.Count(l => l.Title.StartsWith("Inquest", StringComparison.Ordinal));
		if (unansweredInquests > 0)
		{
			// say before the reply, not after it, how far a verdict moves the meters: a jury sits at
			// once when its letter is answered, and four of them can double suspicion in a click
			var n = unansweredInquests;
			var worst = Math.Min(100, m.Heat + n * InquestHeat);
			var each = n == 1 ? "If the jury names the bottle" : "Each jury that names the bottle";
			var all = n == 1 ? "it would then stand at" : n == 2 ? "if both name it, it will stand at" : $"if all {Spell(n)} name it, it will stand at";
			warn.Add($"{Cap(Spell(n))} inquest{(n == 1 ? "" : "s")} unanswered: the coroner will proceed without you. {each}, suspicion rises {InquestHeat} (it is {m.Heat:0} now) and the good name falls {InquestGoodName}; {all} {worst:0} of 100{(worst >= 100 ? ", and at 100 the Board of Health closes the shop" : "")}. The letters print each reply's odds.");
		}
		else if (m.Letters.Count > 0) warn.Add($"{Cap(Spell(m.Letters.Count))} letter{(m.Letters.Count == 1 ? "" : "s")} unanswered: the usual reply will go out for you.");
		// a mixture poured in the formula book and not entered is not the recipe: say so before it is lost
		if (FormulaBench.Unentered(_game) is { } glass) warn.Add(glass);
		nothing = m.Formulas.Sum(f => f.Stock) == 0 && m.Brewing.Count == 0;
		// the first month: say where to begin, in so many words
		if (m.Formulas.Count == 0) warn.Add("Begin with the FORMULA book: pour a remedy and enter it. Then light THE STILL, and send the paper to press.");
		else if (nothing) warn.Add("Nothing on the shelf and nothing on the still: light THE STILL, or the shop will sell nothing this month.");
		else if (LowStock(m) is { } low) warn.Add(low);
		// what the shop earned last month and was not told about: a still, a percolator, the Gazette's space
		foreach (var (id, title, _) in _game.Facts.Unlocks)
			if (NewThing(id, title) is { } news) warn.Add(news);
		// a shelf that keeps ending bare is money left on the counter, and orders left unfilled
		if (m.ShelfBareMonths >= 2 && !nothing)
			warn.Add($"The shelf ended bare in {Spell(m.ShelfBareMonths)} of the last three months: brew more, or look in THE STILL for what the next still waits on.");
		// space the shop cannot pay for is not printed: say so before the press, not after
		if (m.CanAdvertise && m.AdSpendCents > m.CashCents)
			warn.Add($"The notice costs {EditionWriter.Money(m.AdSpendCents)} and you have {EditionWriter.Money(m.CashCents)}: the Gazette will not print it unpaid.");
		return warn;
	}

	private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

	// ---------- who may die ----------

	/// <summary>A regular's chance of dying this month, 0 to 1: of everything, and of the bottle alone.
	/// Exact when the game supplies it; otherwise this screen's own reckoning, good for an order and
	/// a warning but never printed as odds.</summary>
	public readonly record struct Odds(double Death, double Bottle, bool Exact);

	/// <summary>How much danger a regular is in this month, as the cards print it.</summary>
	public enum Peril { None, AtRisk, InDanger }

	/// <summary>The marks' thresholds: one chance in fifty of dying this month is "at risk", about one in sixteen "in danger".</summary>
	public const double AtRiskOdds = 0.02, InDangerOdds = 0.06;

	private static readonly System.Reflection.FieldInfo?
		DeadlyField = typeof(Regular).GetField("AilmentDeadly");

	/// <summary>
	/// A regular's death risk this month. The simulation's own figures when the game supplies them:
	/// <c>Regular.DeathRisk</c>, the chance of dying this month, and <c>Regular.BottleRisk</c>, the part
	/// of it that is the bottle's, both 0 to 1. Otherwise (DeathRisk below 0) a reckoning from what the counter shows (looks, age, complaint, how much they take)
	/// against the assay's Danger reading of the strongest bottle in the book
	/// (<paramref name="bottleDanger"/>), on the simulation's own rule for one bottle, and never less
	/// than the assay's own words promise ("a risk to infants", "a risk to the frail").
	/// </summary>
	public static Odds RiskOf(Regular r, double bottleDanger = 0)
	{
		if (r.DeathRisk >= 0)
			return new Odds(Math.Clamp(r.DeathRisk, 0, 1), Math.Clamp(Math.Min(r.BottleRisk, r.DeathRisk), 0, 1), true);
		// how they look is a band of health; take its low end
		var health = r.Looks switch { "gravely_ill" => 18.0, "poorly" => 32.0, "peaky" => 52.0, _ => 75.0 };
		var old = r.Segment == "elderly";
		var natural = (old ? 0.006 : 0.002) * (DeadlyAilment(r) ? 3 : 1) * (r.Infant ? 4 : 1) * (health < 40 ? 1 + (40 - health) / 10 : 1);
		// each bottle in turn: it may kill outright, and what does not kill weakens for the next
		var dose = bottleDanger * (old ? 1.6 : 1) * (r.Infant ? 1.5 : 1);
		var bottles = Math.Clamp(r.BottlesLastMonth + (r.Craving ? 1 : 0), 1, 8);
		var alive = 1.0;
		var h = health;
		for (var i = 0; i < bottles && dose > 0; i++)
		{
			var limit = Math.Max(1, h / 10);
			var x = Math.Clamp((dose / limit - 0.7) / 1.3, 0, 1);
			alive *= 1 - x * x;
			h -= Math.Max(0, dose - 0.3 * limit) * 2;
			if (h <= 0) { alive = 0; break; }
		}
		var bottle = 1 - alive;
		// and never less than the assay's own words
		var frail = r.Looks != "hale" || old || r.Infant;
		var ill = r.Looks is "poorly" or "gravely_ill";
		var words = bottleDanger >= 4.5 ? InDangerOdds
			: bottleDanger >= 2.8 ? (frail ? InDangerOdds : AtRiskOdds)
			: bottleDanger >= 1.6 ? (ill || r.Infant ? InDangerOdds : frail ? AtRiskOdds : 0)
			: bottleDanger >= 0.8 && r.Infant ? AtRiskOdds : 0;
		bottle = Math.Max(bottle, words);
		return new Odds(1 - (1 - bottle) * (1 - natural), bottle, false);
	}

	public static Peril PerilOf(Odds o) => o.Death >= InDangerOdds ? Peril.InDanger : o.Death >= AtRiskOdds ? Peril.AtRisk : Peril.None;

	/// <summary>A complaint that kills of itself, whatever the bottle (consumption). The game's own
	/// word when it gives one (<c>Regular.AilmentDeadly</c>), else the complaint's name.</summary>
	public static bool DeadlyAilment(Regular r) =>
		DeadlyField?.GetValue(r) is bool known ? known : r.Ailment.Contains("consumption", StringComparison.OrdinalIgnoreCase);

	/// <summary>The assay's Danger reading of the strongest bottle in the book: what a regular may be handed this month.</summary>
	public static double BottleDanger(DeskModel m) => m.Formulas.Count == 0 ? 0 : m.Formulas.Max(f => f.Properties.GetValueOrDefault("acuteToxicity"));

	/// <summary>The odds in words, when they are the simulation's own: "about one chance in twelve of dying this month".</summary>
	public static string OddsWords(Odds o)
	{
		if (o.Death >= 0.45) return "as likely as not to die this month";
		var n = (int)Math.Round(1 / Math.Max(o.Death, 0.001));
		return $"about one chance in {Spell(n)} of dying this month";
	}

	/// <summary>What part of the danger is the bottle's, in a clause.</summary>
	public static string BottlePart(Odds o) =>
		o.Bottle >= o.Death * 0.66 ? "and it is the bottle that does it"
		: o.Bottle >= o.Death * 0.25 ? "part of it the bottle, part age and illness"
		: o.Bottle > 0.002 ? "mostly age and illness; the bottle a little"
		: "from age and illness, not the bottle";

	private const string DeadlyNote = "Consumption is deadly: it wears the sufferer down month by month whatever is in the bottle, and nothing on the shelf cures it.";

	/// <summary>A regular's danger in a sentence, for their card's note and their line in THE REGULARS;
	/// empty when they are in none to speak of.</summary>
	public static string DangerSentence(Regular r, double bottleDanger)
	{
		var o = RiskOf(r, bottleDanger);
		var p = PerilOf(o);
		if (p == Peril.None) return DeadlyAilment(r) ? DeadlyNote : "";
		var head = p == Peril.InDanger ? "† In danger" : "† At risk";
		var why = o.Exact ? $"{OddsWords(o)}, {BottlePart(o)}"
			: o.Bottle >= o.Death * 0.5 ? $"the assay calls the bottle “{FormulaBench.Words("acuteToxicity", bottleDanger)}”, and this is one it may kill"
			: "age and illness may carry them off this month, whatever the bottle";
		return $"{head}: {why}.{(DeadlyAilment(r) ? " " + DeadlyNote : "")}";
	}

	private static string Names(IReadOnlyList<Regular> list, int most)
	{
		var named = list.Take(most).Select(r => r.Name).ToList();
		var rest = list.Count - named.Count;
		if (rest > 0) return string.Join(", ", named) + $" and {Spell(rest)} more";
		return named.Count <= 1 ? string.Concat(named) : string.Join(", ", named.Take(named.Count - 1)) + " and " + named[^1];
	}

	/// <summary>The notes that say who may die this month, and why: the first in the box.</summary>
	private List<string> DangerNotes(DeskModel m)
	{
		var notes = new List<string>();
		var danger = BottleDanger(m);
		var odds = m.Regulars.ToDictionary(r => r.Id, r => RiskOf(r, danger));
		// a recipe made stronger this month: whom it endangers, said before the press and not after
		if (RecipeNote(m, odds) is { } recipe) notes.Add(recipe);
		if (_deathRegular is { } dr)
		{
			// say why he stands there: how the customer looks, how much they take, and the odds
			var o = odds.GetValueOrDefault(dr.Id);
			var how = dr.Looks switch { "gravely_ill" => "gravely ill", "poorly" => "poorly", "peaky" => "peaky, and in more danger than that looks", _ => "hale to look at, and in danger all the same" };
			var took = dr.BottlesLastMonth > 0 ? $", {Spell(dr.BottlesLastMonth).ToLowerInvariant()} bottle{(dr.BottlesLastMonth == 1 ? "" : "s")} last month" : "";
			var habit = dr.Weaning && (dr.Withdrawal || dr.Craving) ? ", weaning off the old recipe (it passes within a season)" : dr.Withdrawal ? ", in want of the bottle" : dr.Craving ? ", craving it" : "";
			var chance = o.Exact ? $"; {OddsWords(o)}" : "";
			// every regular in danger, not only the one he stands beside
			var others = ByDanger(m.Regulars.Where(r => r != dr && (PerilOf(odds[r.Id]) != Peril.None || r.Looks is "gravely_ill" or "poorly")), danger);
			var rest = others.Count == 0 ? "" : others.Count <= 2
				? $" Also at risk: {Names(others, 2)}."
				: $" {Cap(Spell(others.Count))} more are ill or in danger: ALL THE REGULARS lists them, the nearest the end first.";
			var strong = danger >= 0.8 && o.Bottle >= o.Death * 0.4
				|| m.Formulas.Any(f => f.Components.Any(c => c.Ounces > 0 && m.Ingredients.FirstOrDefault(i => i.Id == c.IngredientId)?.DrugClass is "opiate" or "cocaine"));
			notes.Add($"Death waits beside {dr.Name}: {how}{took}{habit}{chance}.{rest} {(strong ? "Each strong bottle a frail customer takes may be the last; a milder recipe is safer." : "Any regular may die of age or illness, whatever the bottle; the frail most of all.")}");
		}
		return notes;
	}

	/// <summary>
	/// A recipe entered or changed this month that is more dangerous than the bottles sold last
	/// month: what is in it now, what the assay calls it, and which of the regulars it endangers.
	/// The cards showed them "peaky" the month they died of it; this is the warning they did not get.
	/// </summary>
	private string? RecipeNote(DeskModel m, Dictionary<string, Odds> odds)
	{
		var acts = MonthBook.ThisMonth(_game);
		foreach (var g in m.Formulas)
		{
			var entered = acts.Any(e => e.Length > 1 && e[0] == "create" && (e[1] == g.Name || e[1] == g.Id));
			var changed = acts.Any(e => e.Length > 1 && e[0] == "reformulate" && e[1] == g.Id);
			if (!entered && !changed) continue;
			var now = g.Properties.GetValueOrDefault("acuteToxicity");
			if (now < 0.8) continue;
			var was = _game.Facts.Products.FirstOrDefault(p => p.Id == g.Id)?.Danger;
			if (was is double before && now <= before + 0.25) continue;
			var drugs = g.Components.Where(c => c.Ounces > 0).Select(c => m.Ingredients.FirstOrDefault(i => i.Id == c.IngredientId))
				.Where(i => i?.DrugClass is "opiate" or "cocaine").Select(i => i!.Name.ToLowerInvariant()).ToList();
			var exposed = ByDanger(m.Regulars.Where(r => odds[r.Id].Bottle >= AtRiskOdds || r.Infant || now >= 1.6 && (r.Looks != "hale" || r.Segment == "elderly")), now);
			var what = drugs.Count > 0 ? $"has {string.Join(" and ", drugs)} in it" : "is a stronger mixture";
			var who = exposed.Count == 0 ? "Nobody at the counter looks frail enough to be hurt by it yet; the frail and the infants are harmed first."
				: exposed.Count == m.Regulars.Count && exposed.Count > 3 ? $"Every one of the {Spell(exposed.Count)} regulars is in danger from it, the frail most of all: {Names(exposed, 3)}. Their cards are marked †."
				: $"{Cap(Spell(exposed.Count))} of the regulars {(exposed.Count == 1 ? "is frail enough to be" : "are frail enough to be")} in danger from it: {Names(exposed, 3)}. {(exposed.Count == 1 ? "Their card is" : "Their cards are")} marked †.";
			var shelf = changed && g.Stock > 0 ? $" The {Spell(g.Stock)} bottle{(g.Stock == 1 ? "" : "s")} already on the shelf {(g.Stock == 1 ? "is" : "are")} the old recipe." : "";
			return $"{(entered ? $"{g.Name}, entered this month," : $"This month's recipe of {g.Name}")} {what}, and the assay calls it “{FormulaBench.Words("acuteToxicity", now)}”. {who}{shelf}";
		}
		return null;
	}

	/// <summary>
	/// The shelf will not last the month: what is on it and on the fire is fewer bottles than last
	/// month sold (or no more, when last month sold the shelf out and could have sold more).
	/// </summary>
	private string? LowStock(DeskModel m)
	{
		var f = _game.Facts;
		if (f.FirstEdition) return null;
		var sold = f.Sales.Sum(s => s.Bottles);
		if (sold <= 0) return null;
		var stock = m.Formulas.Sum(x => x.Stock);
		var brewing = m.Brewing.Sum(b => b.Bottles);
		var have = stock + brewing;
		var want = sold + Math.Max(2, sold / 10);
		if (have >= want) return null;
		var on = brewing > 0 ? $"{Spell(stock)} on the shelf and {Spell(brewing)} on the fire" : $"{Spell(stock)} bottle{(stock == 1 ? "" : "s")} on the shelf and nothing on the fire";
		return $"Low stock: {on}, and last month sold {Spell(sold)}. {(m.StillsFree > 0 ? "Light THE STILL" : "Every still is busy; brew more next month")}, or the shelf will be bare before the month is out.";
	}

	/// <summary>What a newly earned thing is, and where it is, the month it arrives.</summary>
	private static string? NewThing(string id, string title) => id switch
	{
		"second_still" => "New: a second still is yours, earned by two hundred bottles sold. Two batches a month now: light both in THE STILL.",
		"third_still" => "New: a third still is yours, earned by six hundred bottles sold. THE STILL can light all three at once.",
		"percolator" => "New: a glass percolator, earned by running ten batches. PERCOLATION is now in the FORMULA book: a stronger draw, at 2c. more a bottle. Nothing was spent.",
		"newspaper_ads" => "New: the Gazette will sell you space. Choose a size in THE TYPE CASE; it is paid at press.",
		"bulk_supplier" => "New: a wholesale supplier on Pearl street, fifteen per cent off every order.",
		"quality_control" => "New: an assistant tests each batch, and pours away a bad one before it reaches a customer.",
		"coroner_fees" => null,
		_ => title.Length > 0 ? $"New: {title}." : null,
	};

	// ---------- the proof page ----------

	/// <summary>The proof's columns, by text size: the deaths and the ward's talk, and your space.</summary>
	private static float LeftWidth => LargePrint.Pick(186f, 206f, 214f);
	private static float RightWidth => LargePrint.Pick(214f, 190f, 196f);

	private Control ProofPage(DeskModel m, List<string> notes)
	{
		var page = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
		page.AddThemeConstantOverride("separation", LargePrint.Pick(4, 3, 2));
		var date = EditionWriter.PublicationDate(m.Year, m.Month);
		var day = $"PROOF FOR {date.DayOfWeek.ToString().ToUpperInvariant()}, {date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture).ToUpperInvariant()}";
		// at the larger sizes the compositor's instruction is left off, so the date is never cut short
		var head = Print.Label(LargePrint.Level == 0 ? day + " · CORRECT AND RETURN TO THE COMPOSING ROOM" : day, Print.FellIt, 12, HorizontalAlignment.Center, wrap: false);
		head.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		page.AddChild(head);
		// the masthead gives up a little of its height to the larger type below it
		page.AddChild(Print.Label("THE BOWERY GAZETTE", Print.Rye, LargePrint.Pick(40, 32, 28), HorizontalAlignment.Center));
		page.AddChild(Print.Rule(4, 1.4f, 2));

		// three columns take whatever height is left and never push the counter down; each scrolls
		// when its matter runs long, and says so at its foot, so no line is cut off or shrunk
		var cols = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
		cols.AddThemeConstantOverride("separation", 0);
		page.AddChild(cols);

		// left column: last month's deaths and what moved suspicion; this month's set after press
		var lc = new VBoxContainer();
		lc.AddThemeConstantOverride("separation", 5);
		lc.AddChild(Head("DEATHS."));
		lc.AddChild(Pencil("set after press"));
		// last month's matter, struck out in proof marks, waits for this month's type
		var last = _game.Facts;
		Struck(lc, last.Deaths.Select(d => d.Anonymous && d.Infant ? "UNKNOWN.—An infant, the mother's name not known." : d.Anonymous ? "UNKNOWN.—A body, unclaimed." : d.Infant ? $"{SurnameOf(d.Name)}.—The infant of {d.Name}." : $"{SurnameOf(d.Name)}.—{d.Name}."), "No deaths last month.",
			last.Deaths.Select(d => BottleNote(d, last, m)).ToList());
		// what moved suspicion last month, cause by cause, as the books have it
		lc.AddChild(Head("SUSPICION."));
		foreach (var line in SuspicionLines(last)) lc.AddChild(Print.Label(line, Print.Fell, 12));
		lc.AddChild(Head("CORONER'S COURT."));
		var inquests = m.Letters.Where(l => l.Title.StartsWith("Inquest", StringComparison.Ordinal)).ToList();
		if (inquests.Count == 0) lc.AddChild(Pencil("set after press"));
		foreach (var q in inquests.Take(2))
			lc.AddChild(Print.Body($"{Print.Escape(q.Title)} sits this month. [i]See your letters.[/i]", 12, justify: false));
		if (inquests.Count > 2) lc.AddChild(Print.Body($"[i]And {inquests.Count - 2} more: see your letters.[/i]", 12, justify: false));
		lc.AddChild(Head("PERSONAL."));
		Struck(lc, last.Joined.Select(p => $"{p.Name}, a new customer.").Concat(last.Left.Select(l => $"{l.Person.Name}, gone from the shop.")), "Nothing personal last month.");
		cols.AddChild(Column(lc, "left", LeftWidth));
		cols.AddChild(VRule());

		// centre: the lead story, blank until press (or your notice, if you bought the front page),
		// with the compositor's notes pencilled in it; and the month so far in a box of its own
		var centre = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
		centre.AddThemeConstantOverride("separation", 6);
		var tier = m.CanAdvertise ? AdSpace.TierFor(m.AdSpendCents) : 0;
		var product = m.Formulas.FirstOrDefault();
		var pad = notes.Count > 0 ? LargePrint.Pick(10, 8, 7) : LargePrint.Pick(14, 9, 7);
		var lead = new Dashed(pad) { SizeFlagsVertical = SizeFlags.ExpandFill, Ink = new Color(Print.Ink, 0.4f) };
		var lv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		lv.AddThemeConstantOverride("separation", 6);
		var soFar = MonthBook.SoFar(_game, m);
		if (tier == AdSpace.Front && product != null)
		{
			lead.Accent = Print.Green;
			lv.AddChild(Print.Label("YOUR NOTICE, SET AS NEWS", Print.Rye, 13, HorizontalAlignment.Center));
			lv.AddChild(Print.Label((product.ClaimIds.Count > 0 ? m.Claims.First(c => c.Id == product.ClaimIds[0]).Name : "Never Felt Better").ToUpperInvariant() + "!", Print.Rye, LargePrint.Pick(30, 24, 22), HorizontalAlignment.Center));
			lv.AddChild(Print.Label("A Remarkable Restoration.", Print.FellIt, 18, HorizontalAlignment.Center));
			if (notes.Count == 0) lv.AddChild(Print.Body("[i]The Gazette will find a satisfied customer to quote, and end the column with a very small[/i] Adv.", 13, centre: true));
		}
		else
		{
			lv.AddChild(Print.Label("THE LEAD STORY", Print.Rye, notes.Count > 0 ? 17 : 22, HorizontalAlignment.Center, new Color(Print.Ink, 0.72f)));
			// with notes to read, the editor's line gives them its room
			if (notes.Count == 0)
				lv.AddChild(Print.Body("[i]The editor sets it when the month is out, from whatever happens in the ward.[/i]", 13, new Color(Print.Ink, 0.9f), centre: true));
		}
		// the compositor's notes to the proprietor, in the margin of the proof: what wants doing
		if (notes.Count > 0)
		{
			var nv = new VBoxContainer();
			nv.AddThemeConstantOverride("separation", 2);
			nv.AddChild(Print.Label("NOTES FOR THE PROPRIETOR", Print.Rye, LargePrint.Pick(13, 15, 16), HorizontalAlignment.Center));
			nv.AddChild(Print.Dash(60));
			foreach (var w in notes) nv.AddChild(Print.Label("☞ " + w, Print.FellIt, 13));
			lv.AddChild(nv);
			lv.Alignment = BoxContainer.AlignmentMode.Begin;
		}
		// with nothing to note or done, the box holds the editor's ghost of the month's dead
		var ghostDeath = Print.Cut("wc_death");
		if (ghostDeath != null && notes.Count == 0 && soFar.Count == 0)
			lv.AddChild(new TextureRect { Texture = ghostDeath, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(0, LargePrint.Pick(120, 90, 70)), Modulate = new Color(1, 1, 1, 0.16f) });
		lead.AddChild(Column(lv, "lead", 0, expand: true));
		centre.AddChild(lead);
		// (at the larger sizes THE MONTH SO FAR is a slip on the bench, and the notes have this column)
		if (LargePrint.Level == 0) centre.AddChild(MonthSoFar(soFar, pad));
		cols.AddChild(centre);

		// right column: your space, and the competition's, at every text size: where the larger type
		// makes it longer than the page, the column scrolls like the others and says so at its foot
		{
			cols.AddChild(VRule());
			var rc = new VBoxContainer();
			rc.AddThemeConstantOverride("separation", 5);
			rc.AddChild(YourSpace(m, tier, product));
			rc.AddChild(SmallAd("DR. GRIMSBY'S GALVANIC BELT", "Restores Lost Vigor!"));
			if (tier < 2 || product == null) rc.AddChild(SmallAd("MRS. WHITTLE'S COMPOUND", "She answers every letter."));
			cols.AddChild(Column(rc, "right", RightWidth));
		}

		var sheet = Print.Panel(page, Sheet());
		var stack = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true };
		sheet.SetAnchorsPreset(LayoutPreset.FullRect);
		stack.AddChild(sheet);
		var stamp = Print.Label("PROOF", Print.Rye, 90, HorizontalAlignment.Center, new Color(Print.Ink, 0.06f), wrap: false);
		stamp.Position = new Vector2(220, 170);
		stamp.RotationDegrees = -22;
		stamp.MouseFilter = MouseFilterEnum.Ignore;
		stack.AddChild(stamp);
		return stack;
	}

	/// <summary>
	/// THE MONTH SO FAR, for a proprietor back at the bench: what has been done since the last
	/// edition. It has a box of its own under the lead story, as tall as it needs up to a third of
	/// the column (then it scrolls), so the notes above it can never push it out of sight.
	/// </summary>
	private Control MonthSoFar(List<string> soFar, int pad)
	{
		var box = new Dashed(pad) { Ink = new Color(Print.Ink, 0.4f) };
		var hook = new VBoxContainer();
		hook.AddThemeConstantOverride("separation", 0);
		var title = Print.Label("THE MONTH SO FAR", Print.Rye, LargePrint.Pick(13, 15, 16), HorizontalAlignment.Center);
		hook.AddChild(title);
		hook.AddChild(Print.Dash(60));
		var lines = soFar.Count == 0 ? new List<string> { "Nothing done yet this month." } : soFar.Select(l => "· " + l).ToList();
		foreach (var line in lines) hook.AddChild(Print.Label(line, soFar.Count == 0 ? Print.FellIt : Print.Fell, 13, soFar.Count == 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left));
		// as tall as its lines, measured at the width they will be set in, up to the cap
		var px = LargePrint.Size(13);
		var width = 800f - LeftWidth - RightWidth - (RightWidth > 0 ? 44f : 22f) - 4 * pad - 10f;
		var need = Print.Rye.GetHeight(LargePrint.Pick(13, 15, 16)) + 6;
		foreach (var line in lines)
			need += (soFar.Count == 0 ? Print.FellIt : Print.Fell).GetMultilineStringSize(line, HorizontalAlignment.Left, width, px).Y - 2;
		var cap = LargePrint.Pick(118f, 128f, 136f);
		var frame = Column(hook, "month", 0, expand: true);
		// (the height is the scroll's own, so the "more below" line, when there is more, is extra)
		frame.GetChild<ScrollContainer>(0).CustomMinimumSize = new Vector2(0, Mathf.Ceil(Mathf.Min(need + 4, cap)));
		box.AddChild(frame);
		return box;
	}

	/// <summary>THE MONTH SO FAR as a slip on the bench (the larger sizes): it takes what height the works leave, and scrolls.</summary>
	private Control MonthSlip(DeskModel m)
	{
		var v = SlipBody("THE MONTH SO FAR");
		var soFar = MonthBook.SoFar(_game, m);
		var c = new VBoxContainer();
		c.AddThemeConstantOverride("separation", 1);
		if (soFar.Count == 0) c.AddChild(Print.Label("Nothing done yet this month.", Print.FellIt, 13, HorizontalAlignment.Center));
		foreach (var line in soFar) c.AddChild(Print.Label("· " + line, Print.Fell, 13));
		v.AddChild(Column(c, "month", 0, expand: true));
		var slip = Print.Slip(v, SlipPad);
		slip.SizeFlagsVertical = SizeFlags.ExpandFill;
		return slip;
	}

	/// <summary>A line pencilled on the proof by the compositor: italic, and dark enough to read.</summary>
	private static Label Pencil(string text) => Print.Label(text, Print.FellIt, 13, HorizontalAlignment.Center, new Color(Print.Ink, 0.9f));

	/// <summary>Where each column of the proof was scrolled to, kept while the bench is reset under the hand.</summary>
	private readonly Dictionary<string, int> _scrolled = new();

	/// <summary>
	/// A column of the proof that scrolls when its matter runs long (a scroll is never shrunk to fit,
	/// so its type stays at the size asked for), with a line at its foot that says there is more.
	/// </summary>
	private Control Column(VBoxContainer content, string key, float width, bool expand = false)
	{
		var v = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0), SizeFlagsVertical = SizeFlags.ExpandFill };
		if (expand) v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.AddThemeConstantOverride("separation", 0);
		var sc = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		Print.InkScrollbar(sc);
		// (filling the frame, so a short column's matter can still be centred in it)
		content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		content.SizeFlagsVertical = SizeFlags.ExpandFill;
		sc.AddChild(content);
		v.AddChild(sc);
		var more = Print.Label("▼ more below (scroll)", Print.FellIt, 12, HorizontalAlignment.Center, wrap: false);
		more.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		more.Visible = false;
		more.MouseFilter = MouseFilterEnum.Ignore;
		v.AddChild(more);
		var bar = sc.GetVScrollBar();
		Print.KeepScroll(sc, _scrolled.GetValueOrDefault(key), at => _scrolled[key] = at);
		void Show()
		{
			if (!IsInstanceValid(sc) || !IsInstanceValid(more)) return;
			var over = bar.MaxValue - bar.Page > 4;
			more.Visible = over;
			more.Text = bar.Value < bar.MaxValue - bar.Page - 4 ? "▼ more below (scroll)" : "▲ more above";
		}
		bar.Changed += Show;
		bar.ValueChanged += _ => Show();
		return v;
	}

	/// <summary>What moved suspicion last month, cause by cause, as the books record it.</summary>
	private static List<string> SuspicionLines(PaperFacts f)
	{
		if (f.FirstEdition) return new List<string> { "Nothing yet: the shop has only just opened." }.Concat(SoFarLines(f)).ToList();
		var moved = f.HeatLines.Where(x => Math.Abs(x.Amount) >= 0.5).OrderByDescending(x => Math.Abs(x.Amount)).ToList();
		var lines = moved.Count == 0 ? new List<string> { "No change last month." }
			: moved.Select(x => $"{(x.Amount > 0 ? "Rose" : "Fell")} {Math.Abs(x.Amount):0}: {HeatWhy(x.Label)}.").ToList();
		lines.AddRange(SoFarLines(f));
		return lines;
	}

	/// <summary>What has moved suspicion this month so far (a letter answered on the proof), cause by cause, after last month's lines.</summary>
	private static IEnumerable<string> SoFarLines(PaperFacts f)
	{
		foreach (var (label, amount) in f.HeatSoFar.Where(x => Math.Abs(x.Amount) >= 0.5))
			yield return $"This month so far: {(amount > 0 ? "rose" : "fell")} {Math.Abs(amount):0}: {HeatWhy(label)}.";
	}

	/// <summary>A cause in the ward's words, and what a newcomer needs to know of it.</summary>
	private static string HeatWhy(string label) => label switch
	{
		"Deaths among customers" => "a death the bottle had a part in. A death it had no part in is not talked of",
		"Inquest verdicts" => "the coroner's juries. A verdict against the bottle raises it; a jury that finds nothing lowers it a little",
		"Talk dies down" => "the talk dying down, as it does in a quiet month",
		"Bold claims on the label and in the paper" => "the claims on the label and in the paper: the bolder the claim, the more it is talked of",
		"Letters answered" => "replies to the post",
		"Complaints from regulars and their families" => "complaints at the counter, from regulars and their families",
		"Labels that claim to cure a deadly disease" => "a label that claims to cure a deadly disease: it is read by the Board every month it stands",
		"A customer died of what the label claimed to cure" => "a customer died of the very thing the label claims to cure",
		"Accidents on the premises" => "an accident on the premises",
		_ => label.Length > 0 ? char.ToLowerInvariant(label[0]) + label[1..] : label,
	};

	private Control YourSpace(DeskModel m, int tier, FormulaRow? product)
	{
		var box = new Dashed(8) { Accent = tier > 0 && product != null ? Print.Ink : null };
		if (_punch) { _punch = false; Anim.Punch(box, 1.07f); }
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", 3);
		var tag = Print.Panel(Print.Label($"YOUR SPACE · {AdSpace.Tiers[tier].Short}{(tier > 0 ? " · " + EditionWriter.Money(AdSpace.Tiers[tier].Cents) : "")}", Print.Rye, 11, HorizontalAlignment.Center, Print.Paper), Print.Box(Print.Ink, Print.Ink, 0, 3));
		v.AddChild(tag);
		if (product == null)
			v.AddChild(Print.Body("[i]Nothing to advertise. Enter a recipe in the formula book.[/i]", 13, centre: true));
		else if (!m.CanAdvertise)
		{
			var ads = m.NextUnlocks.FirstOrDefault(u => u.Name.Contains("Advertis"));
			var savings = m.CashCents >= 10000 ? "$100 in savings (you have it)" : $"$100 in savings (you have {EditionWriter.Money(m.CashCents)})";
			v.AddChild(Print.Body(ads.Name != null && ads.Progress >= 0.999
				? "[i]Both conditions are met. The Gazette will take your money from next month.[/i]"
				: $"[i]The Gazette will not take your money yet. It wants {savings} and a printed testimonial: print one when a grateful customer writes.[/i]", 13, centre: true));
		}
		else if (tier == 0)
			v.AddChild(Print.Body("[i]Empty. Buy space from the type case and the ward will read your claims.[/i]", 13, centre: true));
		else
		{
			if (tier >= 3) v.AddChild(Print.Label("The Wonder of the Age!", Print.FellIt, 12, HorizontalAlignment.Center));
			v.AddChild(Print.Label(product.Name.ToUpperInvariant(), Print.Rye, 16, HorizontalAlignment.Center));
			var cut = Print.Cut("wc_bottle_panacea");
			if (tier >= 2 && cut != null)
				v.AddChild(new TextureRect { Texture = cut, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(0, tier >= 3 ? 110 : 76) });
			var claims = product.ClaimIds.Select(id => m.Claims.FirstOrDefault(c => c.Id == id).Name).Where(n => n != null).ToList();
			v.AddChild(Print.Label(claims.Count > 0 ? string.Join(" · ", claims).ToUpperInvariant() : "FOR ALL COMPLAINTS", Print.Rye, 11, HorizontalAlignment.Center));
			if (tier >= 2) v.AddChild(Print.Label($"{EditionWriter.Money(product.PriceCents)} the bottle.", Print.FellIt, 11, HorizontalAlignment.Center));
		}
		box.AddChild(v);
		return box;
	}

	// ---------- the counter ----------

	/// <summary>A compositor spells out small numbers (IM Fell's old-style figures misread small).</summary>
	// numbers under a hundred are words on the bench, as in the paper
	private static string Spell(int n) => EditionWriter.Words(n);

	internal static int Risk(Regular r) =>
		(r.Looks switch { "gravely_ill" => 30, "poorly" => 20, "peaky" => 8, _ => 0 }) + (r.Withdrawal ? 6 : 0) + (r.Craving ? 3 : 0) + (r.Infant ? 4 : 0);

	/// <summary>The order of the cards and of THE REGULARS: those in danger first, then the sick, the hooked and the new.</summary>
	public static List<Regular> ByDanger(IEnumerable<Regular> regulars, double bottleDanger) =>
		regulars.Select(r => (R: r, O: RiskOf(r, bottleDanger)))
			.OrderByDescending(x => (int)PerilOf(x.O)).ThenByDescending(x => Risk(x.R)).ThenByDescending(x => x.O.Death).ThenBy(x => x.R.MonthsAsCustomer)
			.Select(x => x.R).ToList();

	private Control Counter(DeskModel m)
	{
		var strip = new Control { CustomMinimumSize = new Vector2(0, StripHeight) };
		_counter = strip;
		var bg = new ColorRect { Color = Print.Paper };
		bg.SetAnchorsPreset(LayoutPreset.FullRect);
		strip.AddChild(bg);
		var tint = new ColorRect { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/tint.gdshader") } };
		tint.SetAnchorsPreset(LayoutPreset.FullRect);
		strip.AddChild(tint);
		var large = LargePrint.Level > 0;
		var danger = BottleDanger(m);
		var count = m.Regulars.Count;
		// the heading, and to its left the ticket to the list of every regular (at the larger sizes it
		// says how many there are, in place of the line under the heading, which the hats would cover)
		var titleWide = Print.Rye.GetStringSize("AT THE COUNTER", HorizontalAlignment.Left, -1, LargePrint.Wood(14)).X;
		var allText = !large ? AllRegularsText : count == 1 ? "THE ONE REGULAR ▸" : count == 2 ? "BOTH REGULARS ▸" : $"ALL {Spell(count).ToUpperInvariant()} REGULARS ▸";
		var allWide = Print.Rye.GetStringSize(allText, HorizontalAlignment.Left, -1, LargePrint.Wood(11)).X + 2 * Mathf.Max(10, 11 * 0.7f) + 8;
		// the shelves fill as the shop grows, and each venture taken up hangs its card on the wall
		var dressing = new CounterDressing(m) { ClearRight = large ? 14 + titleWide + 12 + allWide + 16 : 350f };
		strip.AddChild(dressing);
		// at the larger sizes the counter stands higher and the people a little shorter, so the
		// cards in front of it have room for larger type
		var top = CounterTop;
		var counter = new ColorRect { Color = Print.Ink, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = top - StripHeight };
		strip.AddChild(counter);
		strip.AddChild(new ColorRect { Color = Print.Paper, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = top - StripHeight + 4, OffsetBottom = top - StripHeight + 6 });

		var title = Print.Label("AT THE COUNTER", Print.Rye, 14, HorizontalAlignment.Right, wrap: false);
		title.AnchorLeft = title.AnchorRight = 1;
		title.OffsetLeft = -300; title.OffsetRight = -14; title.OffsetTop = 8;
		strip.AddChild(title);

		// the regulars worth a card: those in danger first, then the sick, the hooked and the new.
		// Five of them at every size; at the larger sizes the cards are wider, so the counter shows
		// four or three at a time and a ticket at its end brings up the rest. Every one is in THE REGULARS
		var notable = ByDanger(m.Regulars, danger).Take(5).ToList();
		var per = LargePrint.Pick(5, 4, 3);
		var pages = notable.Count > per ? 2 : 1;
		_counterPage = Math.Clamp(_counterPage, 0, pages - 1);
		var shown = pages == 1 ? notable : _counterPage == 0 ? notable.Take(per).ToList() : notable.Skip(notable.Count - per).ToList();
		// he stands beside whoever is nearest the end, and the warning names the same customer
		// (in danger, or ill to look at: one who is only "at risk" has the mark on their card, and he waits)
		// (with the simulation's own odds to hand, looking ill is not enough: he does not wait beside one chance in 220)
		var atRisk = notable.FirstOrDefault(r =>
		{
			var o = RiskOf(r, danger);
			var peril = PerilOf(o);
			return peril == Peril.InDanger || r.Looks is "gravely_ill" or "poorly" && (!o.Exact || peril != Peril.None);
		});
		_deathBeside = atRisk?.Name;
		_deathRegular = atRisk;
		DeathPresent = atRisk != null;
		var others = count - notable.Count;
		var more = Print.Label(large ? (count == 0 ? "No one has come in yet." : "") : others > 0 ? $"and {Spell(others)} more regular{(others == 1 ? "" : "s")}" : count == 0 ? "No one has come in yet." : "", Print.FellIt, 13);
		more.HorizontalAlignment = HorizontalAlignment.Right;
		more.AnchorLeft = more.AnchorRight = 1;
		more.OffsetLeft = -300; more.OffsetRight = -14; more.OffsetTop = large ? 34 : 28;
		more.MouseFilter = MouseFilterEnum.Ignore;
		strip.AddChild(more);

		// the strip is as wide as the proof column; share it out between the figures
		const float width = 1280f - 44f - 20f - BenchWidth, start = 54f;
		var slot = Math.Min(LargePrint.Pick(172f, 200f, 240f), (width - start - 70f) / Math.Max(shown.Count, 1));
		// the people stand a little shorter when the counter stands higher
		var scale = (top - 30f) / (226f - 30f);
		var stops = new List<(Control Mark, PanelContainer? Card, string Note, string? Id)>();
		(Control Mark, string Note)? deathStop = null;
		for (var i = 0; i < shown.Count; i++)
		{
			var r = shown[i];
			var x = start + i * slot;
			var odds = RiskOf(r, danger);
			// Death stands at the shoulder of whoever is nearest the end, a head taller than anyone
			// he leans toward the one he is waiting for
			if (r == atRisk && AddFigure(strip, "wc_death", x - 44 * scale, 230 * scale, 1f) is { } death)
			{
				Anim.Sway(death, 1.4f, 4.2f, lean: 3.5f);
				death.MouseFilter = _drawer == null ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore;
				var alsoFrail = m.Regulars.Count(o => o != r && (o.Looks is "gravely_ill" or "poorly" || PerilOf(RiskOf(o, danger)) != Peril.None));
				var why = r.Looks is "gravely_ill" or "poorly" ? $"who is {(r.Looks == "gravely_ill" ? "gravely ill" : "poorly")}" : "who is in more danger this month than they look";
				death.TooltipText = $"Death, at the shoulder of {r.Name}, {why}. He stands beside whoever is nearest the end{(alsoFrail > 0 ? $"; {Spell(alsoFrail)} more regular{(alsoFrail == 1 ? " is" : "s are")} ill or in danger too" : "")}. Any regular may die of age or illness, however they look; the frail most of all.";
				deathStop = (death, death.TooltipText);
				// (his hat stands as high as the cards on the wall: they hang clear of him)
				dressing.Keep.Add((death.Position.X - 6, death.Position.X + death.Size.X + 6));
			}
			// the same stock cut twice in a row is printed the other way round
			var cut = CutFor(r);
			var flip = shown.Take(i).Count(o => CutFor(o) == cut) % 2 == 1;
			// people are not all one height, even when the printer owns one engraving of them
			var h = (176 + (int)(StableHash(r.Id) % 28u)) * scale;
			var fig = AddFigure(strip, cut, x + 10, h, 1f, flip);
			var id = r.Id;
			// what the mouse shows on hover, and the keyboard's note for the regular in hand
			var about = About(r, danger);
			if (fig != null)
			{
				// behind an open drawer the counter keeps its hover text to itself
				fig.MouseFilter = _drawer == null ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
				fig.MouseDefaultCursorShape = CursorShape.PointingHand;
				fig.TooltipText = about + "\nClick for their page in THE REGULARS.";
				fig.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Callable.From(() => OpenRegular(id)).CallDeferred(); };
				var phase = (StableHash(r.Id) % 100u) / 100f * 2f;
				if (r.Looks == "gravely_ill") Anim.Sway(fig, 1.6f, 3.0f + phase * 0.5f);
				else Anim.Breathe(fig, r.Looks == "poorly" ? 0.006f : 0.012f, 2.4f + phase * 0.4f, phase);
				if (r.Withdrawal) Anim.Shake(fig);
			}
			// the printer owns one engraving per trade: a repeat is labelled as what it is
			// (never in the right-hand slots, where it would sit on the AT THE COUNTER heading)
			if (shown.Take(i).Any(o => CutFor(o) == cut) && x + slot <= width - dressing.ClearRight + 50)
			{
				var no = Print.Label($"Cut No. {3 + StableHash(cut) % 37u}, again.", Print.FellIt, 12, HorizontalAlignment.Center, wrap: false);
				// over the figure's head, where the printer's own number would be
				no.Position = new Vector2(x, Math.Max(4, top - h - 20));
				no.CustomMinimumSize = new Vector2(slot - 10, 0);
				no.MouseFilter = MouseFilterEnum.Ignore;
				strip.AddChild(no);
				if (no.Position.Y < 30) dressing.Keep.Add((x, x + slot - 10));
			}
			// the card stands on the strip's foot and grows upward, over the counter's front, as its
			// type grows: never past the foot of the strip, where it would show under an open drawer
			var tag = Print.Slip(Tag(r, odds), LargePrint.Pick(5, 5, 6));
			tag.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			var stand = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore, AnchorBottom = 1 };
			stand.OffsetLeft = x; stand.OffsetRight = x + slot - 10; stand.OffsetTop = 4; stand.OffsetBottom = -3;
			stand.AddChild(tag);
			tag.TooltipText = _drawer != null ? "" : about + "\nClick for their page in THE REGULARS.\n" + LooksKey;
			tag.MouseFilter = _drawer != null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
			tag.MouseDefaultCursorShape = CursorShape.PointingHand;
			tag.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Callable.From(() => OpenRegular(id)).CallDeferred(); };
			strip.AddChild(stand);
			stops.Add((tag, tag, about + "\n" + LooksKey, id));
		}
		if (deathStop is { } ds) stops.Add((ds.Mark, null, ds.Note, null));
		// nobody close to the end yet: he waits at the far end of the counter, faintly
		if (atRisk == null && AddFigure(strip, "wc_death", start + shown.Count * slot + 6, 230 * scale, 0.2f) is { } waiting)
		{
			Anim.Sway(waiting, 0.8f, 5.5f);
			waiting.MouseFilter = _drawer == null ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore;
			waiting.TooltipText = "Death, at the far end of the counter. Nobody looks near the end; but any regular may die of age or illness, the peaky sooner than the hale. When someone is in danger he comes and stands beside them.";
			if (shown.Count > 0) stops.Add((waiting, null, waiting.TooltipText, null));
		}

		// every regular, with their health and habit, a click away: on the heading's line, to its
		// left, above the tallest hat
		if (count > 0)
		{
			var all = Opens(Print.Button(allText, 11), "regulars");
			all.TooltipText = $"The list of all {Spell(count)} regulars, those nearest the end first: how each looks, what danger they are in, their habit, and how long they have come.";
			all.AnchorLeft = all.AnchorRight = 1;
			if (large)
			{
				all.GrowHorizontal = GrowDirection.Begin;
				all.OffsetLeft = all.OffsetRight = -(14 + titleWide + 12);
				all.OffsetTop = 4;
			}
			else { all.OffsetLeft = -340; all.OffsetRight = -172; all.OffsetTop = 5; }
			all.Pressed += () => { _inHand = null; OpenDrawer("regulars"); };
			if (_drawer != null) all.MouseFilter = MouseFilterEnum.Ignore;
			strip.AddChild(all);
		}
		// the rest of the five, where they do not all fit at this size: a ticket on the counter's end
		if (pages == 2)
		{
			var rest = notable.Count - per;
			var pager = Print.Button(_counterPage == 0 ? $"{Spell(rest).ToUpperInvariant()}\nMORE ▸" : $"◂ THE\nFIRST\n{Spell(per).ToUpperInvariant()}", 11);
			pager.TooltipText = _counterPage == 0
				? $"The counter has room for {Spell(per)} cards at this size of type: this brings up the other {Spell(rest)} of the five most worth watching."
				: $"Back to the first {Spell(per)} at the counter.";
			Tight(pager, 6);
			pager.AnchorLeft = pager.AnchorRight = pager.AnchorTop = pager.AnchorBottom = 1;
			pager.GrowHorizontal = GrowDirection.Begin;
			pager.GrowVertical = GrowDirection.Begin;
			pager.OffsetLeft = pager.OffsetRight = -8;
			pager.OffsetTop = pager.OffsetBottom = -8;
			pager.Pressed += () => { _counterPage = 1 - _counterPage; _counterSel = null; Callable.From(Rebuild).CallDeferred(); };
			if (_drawer != null) pager.MouseFilter = MouseFilterEnum.Ignore;
			strip.AddChild(pager);
		}

		// the counter is one stop in the Tab order; the arrows walk along it. The customer in hand
		// is printed in reverse, white on black, with the mark round their card, and their note is
		// the keyboard's note; Enter opens their page
		if (stops.Count > 0)
		{
			strip.FocusMode = FocusModeEnum.All;
			var sel = Math.Max(0, stops.FindIndex(s => s.Id != null && s.Id == _counterSel));
			void Mark(int i, bool on)
			{
				var (mark, card, note, id) = stops[i];
				if (card != null)
				{
					card.AddThemeStyleboxOverride("panel", on ? Print.Box(Print.Ink, Print.Paper, 3, 4) : Print.Box(Print.Paper, Print.Ink, 3, 4));
					foreach (var l in Print.Descendants<Label>(card)) if (!l.HasMeta("chip")) l.AddThemeColorOverride("font_color", on ? Print.Paper : Print.Ink);
				}
				if (!on) return;
				if (id != null) _counterSel = id;
				KeyboardAid.MarkOn(strip, mark);
				KeyboardAid.Note(strip, note + "\n" + (stops.Count > 1 || pages == 2 ? "◀ and ▶ walk along the counter. " : "") + (id != null ? "Enter opens their page in THE REGULARS. " : "") + "▼ leaves the counter.");
			}
			strip.FocusEntered += () => Mark(sel, true);
			strip.FocusExited += () => Mark(sel, false);
			strip.GuiInput += ev =>
			{
				// Down leaves the counter for the next stop, as Tab does (the counter is the last thing on the page)
				if (ev.IsActionPressed("ui_down"))
				{
					strip.FindNextValidFocus()?.GrabFocus();
					strip.AcceptEvent();
					return;
				}
				if (ev.IsActionPressed("ui_accept"))
				{
					if (stops[sel].Id is { } id) Callable.From(() => OpenRegular(id)).CallDeferred();
					strip.AcceptEvent();
					return;
				}
				var step = ev.IsActionPressed("ui_right", true) ? 1 : ev.IsActionPressed("ui_left", true) ? -1 : 0;
				if (step == 0) return;
				strip.AcceptEvent();
				var to = sel + step;
				// past the end of what is shown, the rest of the five come up
				if (pages == 2 && (to >= stops.Count && _counterPage == 0 || to < 0 && _counterPage == 1))
				{
					_counterPage = 1 - _counterPage;
					_counterSel = _counterPage == 1 ? notable[per].Id : notable[notable.Count - per - 1].Id;
					Callable.From(Rebuild).CallDeferred();
					return;
				}
				Mark(sel, false);
				sel = (to + stops.Count) % stops.Count;
				Mark(sel, true);
			};
		}
		return strip;
	}

	/// <summary>A regular in a few sentences: complaint, how long they have come, how they look, and what danger they are in.</summary>
	public static string About(Regular r, double bottleDanger)
	{
		var peril = DangerSentence(r, bottleDanger);
		return $"{r.Name}: {(r.Infant ? "for " : "")}{r.Ailment.ToLowerInvariant()}. {Cap(Since(r))}; {Panacea.Game.SimGame.Describe(r)}.{(peril.Length > 0 ? " " + peril : "")}";
	}

	/// <summary>The counter's button to the list of every regular.</summary>
	private const string AllRegularsText = "ALL THE REGULARS ▸";

	/// <summary>How long a regular has come, in words: "new this month", "a regular for three months".</summary>
	public static string Since(Regular r) => r.MonthsAsCustomer <= 0 ? "new this month" : $"a regular for {Spell(r.MonthsAsCustomer)} month{(r.MonthsAsCustomer == 1 ? "" : "s")}";

	/// <summary>FNV-1a: the same id gives the same figure on every launch.</summary>
	private static uint StableHash(string s)
	{
		var h = 2166136261u;
		foreach (var ch in s) { h ^= ch; h *= 16777619u; }
		return h;
	}

	/// <summary>The top of the counter in the strip: higher at the larger sizes, where the cards in front of it are taller.</summary>
	private static float CounterTop => LargePrint.Pick(226f, 206f, 190f);
	private const float StripHeight = 292f;

	/// <summary>What a verdict against the bottle does (the sim's Scrutiny.ResolveInquest, Implicate(24, 12, 8)): printed before the reply.</summary>
	private const int InquestHeat = 24, InquestGoodName = 12;
	private const int BenchWidth = 372;

	private static TextureRect? AddFigure(Control parent, string cut, float x, float height, float alpha, bool flip = false)
	{
		var tex = Print.Cut(cut);
		if (tex == null) return null;
		var w = height * tex.GetWidth() / tex.GetHeight();
		var rect = new TextureRect
		{
			Texture = tex,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Position = new Vector2(x, CounterTop - height + 12),
			Size = new Vector2(w, height),
			Modulate = new Color(1, 1, 1, alpha),
			FlipH = flip,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		parent.AddChild(rect);
		return rect;
	}

	// the variant is fixed by the person's name, which the paper's death and inquest records share
	private static string CutFor(Regular r) => Cuts.For(r.Segment, !r.Name.StartsWith("Mr."), r.Name);

	/// <summary>Which stock cut the composing room uses for a customer.</summary>
	public static string CutFor(string segment, bool female) => segment switch
	{
		"mother" => "wc_mother",
		"labourer" or "dockworker" => "wc_longshoreman",
		"seamstress" => female ? "wc_seamstress" : "wc_clerk",
		"clerk" => female ? "wc_seamstress" : "wc_clerk",
		"elderly" => female ? "wc_widow" : "wc_oldman",
		// the proprietor's own likeness is never a customer
		"well_to_do" => female ? "wc_lady" : "wc_oldman",
		_ => female ? "wc_widow" : "wc_oldman",
	};

	/// <summary>What each look means, and what the danger marks mean, for the card's note. How a regular
	/// looks is not a promise: the peaky die too.</summary>
	public const string LooksKey = "How they look across the counter. Hale: well. Peaky: pale and off colour; the peaky die sooner than the hale. POORLY: ill, and may well die. GRAVELY ILL (white on black): near the end. The dagger is the danger they are in this month, from age, the complaint and the bottle together: † AT RISK, and † IN DANGER (white on black). Any regular may die, however they look.";

	/// <summary>
	/// A regular's card at the counter: name, complaint (and whether it is a deadly one), how they
	/// look, the danger they are in this month, and their habit. The card's type grows with the text
	/// size, and the health, the danger and the habit are each set heavier as they worsen, so they
	/// read without the words.
	/// </summary>
	private static Control Tag(Regular r, Odds odds)
	{
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", LargePrint.Pick(0, 1, 2));
		var name = Print.Label(r.Name, Print.Rye, LargePrint.Pick(12, 14, 15));
		name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.AddChild(name);
		v.AddChild(Print.Label(Complaint(r), Print.Fell, 12));
		// how they look (hale in italic, peaky in roman, POORLY in capitals, GRAVELY ILL reversed);
		// beside it the danger they are in, if any, and otherwise, when the bottle has no hold on
		// them, their mood
		var line = new HFlowContainer();
		line.AddThemeConstantOverride("h_separation", 4);
		line.AddThemeConstantOverride("v_separation", 1);
		// (the infant's, when the bottle is bought for one; at the regular size the card has room for
		// "INFANT POORLY" but not "INFANT GRAVELY ILL", and the line above already says "for an infant")
		var looks = Health(r.Looks, r.Infant && (LargePrint.Level > 0 || r.Looks != "gravely_ill") ? "infant " : "");
		looks.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		line.AddChild(looks);
		var habit = Habit(r);
		var peril = PerilChip(odds);
		if (peril != null)
		{
			peril.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			line.AddChild(peril);
		}
		else if (habit == null)
		{
			var mood = Print.Label("· " + (r.MonthsAsCustomer == 0 ? "new" : r.Mood), Print.FellIt, 12, wrap: false);
			mood.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			line.AddChild(mood);
		}
		v.AddChild(line);
		// the habit has a line of its own, never cut short
		if (habit != null) v.AddChild(habit);
		return v;
	}

	/// <summary>The complaint as the card prints it: a deadly one says so.</summary>
	public static string Complaint(Regular r) => (r.Infant ? "for " : "") + r.Ailment.ToLowerInvariant() + (DeadlyAilment(r) ? " (deadly)" : "");

	/// <summary>
	/// The danger a regular is in this month, as a mark of its own beside how they look: a dagger,
	/// the printer's sign for the dead, AT RISK in a ruled box and IN DANGER reversed. Null when
	/// they are in none to speak of.
	/// </summary>
	public static Control? PerilChip(Odds odds)
	{
		var p = PerilOf(odds);
		if (p == Peril.None) return null;
		var chip = Chip(p == Peril.InDanger ? "† IN DANGER" : "† AT RISK", LargePrint.Pick(11, 13, 15), inverted: p == Peril.InDanger);
		chip.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		chip.MouseFilter = MouseFilterEnum.Ignore;
		return chip;
	}

	/// <summary>How a customer looks, set heavier as it worsens.</summary>
	public static Control Health(string looks, string who = "")
	{
		var rye = LargePrint.Pick(11, 13, 15);
		return looks switch
		{
			"gravely_ill" => Chip((who + "gravely ill").ToUpperInvariant(), rye, inverted: true),
			"poorly" => Print.Label((who + "poorly").ToUpperInvariant(), Print.Rye, rye + 1, wrap: false),
			"peaky" => Print.Label(who + "peaky", Print.Fell, 12, wrap: false),
			_ => Print.Label(who + "hale", Print.FellIt, 12, wrap: false),
		};
	}

	/// <summary>
	/// The bottle's hold on a customer, set heavier as it worsens, as the health is: asking for it by
	/// name in ruled capitals, shaking for want of it reversed, white on black, and ruined by it
	/// reversed with a hand. Null when it has no hold on them.
	/// </summary>
	public static Control? Habit(Regular r)
	{
		var rye = LargePrint.Pick(11, 13, 15);
		Control? chip = r.Ruined ? Chip("☞ RUINED BY IT", rye, inverted: true)
			: r.Weaning && (r.Withdrawal || r.Craving) ? Chip("WEANING OFF IT", rye, inverted: false)
			: r.Withdrawal ? Chip("SHAKING", rye, inverted: true)
			: r.Craving ? Chip("ASKS BY NAME", rye, inverted: false)
			: null;
		if (chip != null)
		{
			chip.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
			chip.TooltipText = r.Ruined ? "Ruined by it: has spent beyond their means on the bottle. One bottle at most now, and the family complains."
				: r.Weaning && (r.Withdrawal || r.Craving) ? "Weaning off the old recipe: the bottle has no narcotic in it now, and the craving fades within a season. Shaky meanwhile, and a frail customer is weaker for it."
				: r.Withdrawal ? "Shaking: craves the bottle and has not had enough of it. Withdrawal weakens a frail customer."
				: "Asks by name: has come to crave the bottle, and takes more each month.";
			chip.MouseFilter = MouseFilterEnum.Pass;
		}
		return chip;
	}

	/// <summary>A word set in woodtype in a ruled box, or reversed, white on black.</summary>
	private static Control Chip(string text, int size, bool inverted)
	{
		var l = Print.Label(text, Print.Rye, size, color: inverted ? Print.Paper : Print.Ink, wrap: false);
		// a chip keeps its own colours when the card around it is printed in reverse
		l.SetMeta("chip", true);
		// on a reversed card a reversed chip keeps a paper rule round it, and a ruled one its paper
		return Print.Panel(l, inverted ? Print.Box(Print.Ink, Print.Paper, 1, 2) : Print.Box(Print.Paper, Print.Ink, 1, 2));
	}

	// ---------- the composing bench ----------

	/// <summary>The remedy whose label the type case is setting.</summary>
	private FormulaRow? CaseProduct(DeskModel m) => m.Formulas.FirstOrDefault(x => x.Id == _adFormula) ?? m.Formulas.FirstOrDefault();

	/// <summary>Why space cannot be bought yet, or null when it can.</summary>
	private static string? NoSpaceYet(DeskModel m, bool brief)
	{
		if (m.CanAdvertise) return null;
		var adsNext = m.NextUnlocks.FirstOrDefault(u => u.Name.Contains("Advertis"));
		var ready = adsNext.Name != null && adsNext.Progress >= 0.999;
		return ready ? (brief ? "Both conditions are met: space can be bought from next month." : "Both conditions are met: the Gazette will take your money from next month.")
			: brief ? "Not yet: the Gazette wants $100 in savings and a printed testimonial first."
			: $"The Gazette will not sell you space yet. It wants $100 in savings ({(m.CashCents >= 10000 ? "you have it" : "you have " + EditionWriter.Money(m.CashCents))}) and a printed testimonial: print one when a grateful customer writes.";
	}

	/// <summary>The tickets for the sizes of space, each pressed to buy it by the month.</summary>
	private List<Button> SpaceTickets(DeskModel m, bool withRates)
	{
		var list = new List<Button>();
		var tier = AdSpace.TierFor(m.AdSpendCents);
		for (var i = 0; i < AdSpace.Tiers.Length; i++)
		{
			var t = AdSpace.Tiers[i];
			var b = Print.Button(withRates && t.Cents > 0 ? $"{t.Short} · {EditionWriter.Money(t.Cents)}" : t.Short, 11, solid: m.CanAdvertise && i == tier);
			b.TooltipText = t.Cents == 0 ? "No notice in the Gazette." : $"{t.Name}: {EditionWriter.Money(t.Cents)} a month, paid at press.";
			Print.SetLive(b, m.CanAdvertise);
			var cents = t.Cents;
			b.Pressed += () => Act(_game.SetAdSpend(cents));
			list.Add(b);
		}
		return list;
	}

	/// <summary>The tabs that choose which remedy's label the claims are set for, when there is more than one.</summary>
	private Control? RemedyTabs(DeskModel m, FormulaRow product)
	{
		if (m.Formulas.Count <= 1) return null;
		var tabs = new HFlowContainer();
		tabs.AddThemeConstantOverride("h_separation", 4);
		tabs.AddThemeConstantOverride("v_separation", 4);
		foreach (var g in m.Formulas)
		{
			var t = Print.Button(g.Name.ToUpperInvariant(), 10, solid: g.Id == product.Id);
			var gid = g.Id;
			t.TooltipText = $"Set the claims on the label of {g.Name}.";
			t.Pressed += () => { _adFormula = gid; Refresh(); };
			tabs.AddChild(t);
		}
		return tabs;
	}

	/// <summary>The claims, each a slug of type: inked when set, pressed to set it or strike it out.</summary>
	private Control ClaimSlugs(DeskModel m, FormulaRow product, float widest)
	{
		var flow = new HFlowContainer();
		flow.AddThemeConstantOverride("h_separation", 4);
		flow.AddThemeConstantOverride("v_separation", 4);
		foreach (var (id, name) in m.Claims)
		{
			var on = product.ClaimIds.Contains(id);
			var bold = m.ClaimBoldness.GetValueOrDefault(id);
			var weight = bold >= 3 ? " !!!" : bold >= 1.5 ? " !!" : bold >= 1 ? " !" : "";
			var text = name.ToUpperInvariant() + weight;
			var b = Print.Button(text, 11, solid: on, sound: "slug");
			// a long claim wraps onto a second line of its slug rather than being cut short or running off the case
			if (Print.Rye.GetStringSize(text, HorizontalAlignment.Left, -1, LargePrint.Wood(11)).X + 24 > widest)
			{
				b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				b.CustomMinimumSize = new Vector2(Mathf.Min(widest, LargePrint.Pick(200f, 300f, 340f)), 0);
			}
			// a label too bold for the careful households ends the clean name: say so before it is set
			var weighs = product.ClaimIds.Where(x => x != id).Sum(x => m.ClaimBoldness.GetValueOrDefault(x)) + bold;
			var spends = !on && m.CleanMonths > 0 && product.Trusted && weighs > m.WaryBoldness
				? $"\nSetting it ends the clean name ({Spell(m.CleanMonths)} month{(m.CleanMonths == 1 ? "" : "s")}): the careful households do not trust so bold a label."
				: "";
			b.TooltipText = name + (bold >= 1 ? $"\nBold type ({weight.Trim()}): it sells more, and the coroner reads it too." : "\nPlain type: the coroner finds nothing in it.") + spends + (on ? "\nPress to strike it out." : "\nPress to set it in type.");
			var claim = id;
			b.Pressed += () =>
			{
				var next = on ? product.ClaimIds.Where(x => x != claim).ToList() : product.ClaimIds.Append(claim).ToList();
				Act(_game.SetClaims(product.Id, next));
			};
			flow.AddChild(b);
		}
		return flow;
	}

	private Control? Refusal()
	{
		if (_note == null) return null;
		var why = _note.Contains("At most", StringComparison.Ordinal) ? _note + " Strike one out to make room." : _note;
		return Print.Body($"[b]Refused.[/b] [i]{Print.Escape(why)}[/i]", 12, justify: false);
	}

	/// <summary>The type case on the bench, at the regular size: the sizes of space and the claims, in a scroll under its title.</summary>
	private Control TypeCase(DeskModel m)
	{
		var v = SlipBody("THE TYPE CASE");
		var product = CaseProduct(m);
		Control Done()
		{
			var s = Print.Slip(v, SlipPad);
			s.SizeFlagsVertical = SizeFlags.ExpandFill;
			return s;
		}
		if (product == null)
		{
			v.AddChild(Print.Body("[i]No remedy yet: open the formula book.[/i]", 13, justify: false));
			return Done();
		}
		// the case's matter scrolls under its title; a slug at its foot, in a row of its own that is
		// always kept, says when there is more below, and never covers a claim
		var frame = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		Print.InkScrollbar(frame);
		// the case keeps its place when the bench is set again under the hand (a claim set or struck out)
		Print.KeepScroll(frame, _slipsScroll, at => _slipsScroll = at);
		var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		c.AddThemeConstantOverride("separation", 5);
		frame.AddChild(c);
		v.AddChild(frame);

		c.AddChild(Print.Label("SPACE IN THE GAZETTE", Print.Rye, 12));
		var sizes = new HBoxContainer();
		sizes.AddThemeConstantOverride("separation", 4);
		foreach (var b in SpaceTickets(m, withRates: false))
		{
			b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			sizes.AddChild(b);
		}
		c.AddChild(sizes);
		// why the space cannot be bought yet, printed where the tickets are, not only in a tooltip
		if (NoSpaceYet(m, brief: true) is { } notYet) c.AddChild(Print.Body($"[i]{notYet}[/i]", 12, justify: false));
		// the rates, printed rather than hidden in the tooltips
		c.AddChild(Print.Label(RatesLine, Print.FellIt, 12));
		// a second remedy has its own label: choose which one the claims are set for
		if (RemedyTabs(m, product) is { } tabs) c.AddChild(tabs);
		c.AddChild(Print.Body($"[i]Claims for {Print.Escape(product.Name)}, up to four. Bolder type sells more, and the coroner reads it too.[/i]", 12, justify: false));
		c.AddChild(ClaimSlugs(m, product, BenchWidth - 2 * (8 + SlipPad) - 12));
		if (Refusal() is { } refused) c.AddChild(refused);
		// the slug: inked when there is more below, a hairline when the foot is in view
		var slugText = Print.Label("", Print.Rye, 11, HorizontalAlignment.Center, Print.Paper, wrap: false);
		slugText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		var slug = Print.Panel(slugText, Print.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 2));
		slug.CustomMinimumSize = new Vector2(0, 20);
		slug.MouseFilter = MouseFilterEnum.Ignore;
		v.AddChild(slug);
		var bar = frame.GetVScrollBar();
		void ShowMore()
		{
			if (!IsInstanceValid(frame) || !IsInstanceValid(slug)) return;
			var over = bar.MaxValue - bar.Page > 4;
			var below = over && bar.Value < bar.MaxValue - bar.Page - 4;
			slugText.Text = below ? "MORE CLAIMS BELOW ▼  (scroll)" : over ? "▲ THE TOP OF THE CASE ABOVE" : "";
			slugText.AddThemeColorOverride("font_color", below ? Print.Paper : Print.Ink);
			slug.AddThemeStyleboxOverride("panel", below ? Print.Box(Print.Ink, Print.Ink, 0, 2) : Print.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 2));
		}
		bar.Changed += ShowMore;
		bar.ValueChanged += _ => ShowMore();
		return Done();
	}

	private static string RatesLine => "Rates: " + string.Join(" · ", AdSpace.Tiers.Where(t => t.Cents > 0).Select(t => $"{t.Short.ToLowerInvariant()} {EditionWriter.Money(t.Cents)}")) + " a month.";

	/// <summary>
	/// The type case as a drawer (the larger sizes): the sizes of space with their rates, the claims,
	/// every line of explanation printed in full, and the notice as it will be set, beside them.
	/// </summary>
	private Control TypeSheet(DeskModel m)
	{
		var all = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		all.AddThemeConstantOverride("separation", 10);
		// (the drawer's own type, like the other drawers', is set at the size asked for and never shrunk)
		LargePrint.NoFit(all);
		var top = new HBoxContainer();
		top.AddChild(Print.Label("THE TYPE CASE", Print.Rye, 22, color: Print.Paper, wrap: false));
		var sub = Print.Label("your notice in the Gazette, and the claims on the label", Print.FellIt, 16, HorizontalAlignment.Right, Print.Paper);
		sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		top.AddChild(sub);
		all.AddChild(Print.Panel(top, Print.Box(Print.Ink, Print.Ink, 0, 8)));

		var product = CaseProduct(m);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 16);
		var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		left.AddThemeConstantOverride("separation", 7);
		row.AddChild(left);
		if (product == null)
			left.AddChild(Print.Body("[i]No remedy yet: open the formula book.[/i]", 15, justify: false));
		else
		{
			// the drawer's width, less the sheet's margins and the notice beside it
			const float wide = 1280f - 44f - 20f - BenchWidth - 28f - 2 * 24f - 16f - 236f;
			left.AddChild(Print.Label("SPACE IN THE GAZETTE", Print.Rye, 16));
			if (NoSpaceYet(m, brief: false) is { } notYet)
				left.AddChild(Print.Body($"[i]{notYet}[/i]", 15, justify: false));
			var sizes = new HFlowContainer();
			sizes.AddThemeConstantOverride("h_separation", 5);
			sizes.AddThemeConstantOverride("v_separation", 5);
			foreach (var b in SpaceTickets(m, withRates: true)) sizes.AddChild(b);
			left.AddChild(sizes);
			left.AddChild(Print.Body("[i]The size of your notice, bought by the month and paid at press: a quarter column, half a column, a full column, or the front page, where it is set as news. Larger space brings more strangers to the counter.[/i]", 15, justify: false));
			left.AddChild(Print.Rule(1.4f, 0));
			left.AddChild(Print.Label("THE CLAIMS ON THE LABEL", Print.Rye, 16));
			if (RemedyTabs(m, product) is { } tabs) left.AddChild(tabs);
			left.AddChild(Print.Body($"[i]Claims for {Print.Escape(product.Name)}, up to four; they are printed on the label and in your space. Bolder type (the more !) sells more, and the coroner reads it too.[/i]", 15, justify: false));
			left.AddChild(ClaimSlugs(m, product, wide));
			if (Refusal() is { } refused) left.AddChild(refused);
			// the notice as the Gazette will set it
			var tier = m.CanAdvertise ? AdSpace.TierFor(m.AdSpendCents) : 0;
			var notice = new VBoxContainer { CustomMinimumSize = new Vector2(236, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin };
			notice.AddThemeConstantOverride("separation", 6);
			notice.AddChild(Print.Label("AS IT WILL BE SET", Print.Rye, 13, HorizontalAlignment.Center));
			notice.AddChild(YourSpace(m, tier, product));
			row.AddChild(notice);
		}
		all.AddChild(Print.Slip(row, 16));
		return all;
	}

	/// <summary>The inner margin of the bench's slips: closer at the larger sizes, where the type wants the room.</summary>
	private static int SlipPad => LargePrint.Pick(10, 7, 6);

	/// <summary>
	/// The post: how many letters wait, and the button to them, on one line at the top of a slip of
	/// one height at every size, so OPEN THE LETTERS is always in the same place.
	/// </summary>
	/// <summary>What an empty post says, one line a month in turn, so it doesn't read the same every month.</summary>
	private static readonly string[] NoPost =
	{
		"Nothing in the post this month but a circular for galvanic belts.",
		"The postman brought nothing but a seed catalogue and a bill from the printer.",
		"No letters this month. A handbill for a rival's liniment was pushed under the door.",
		"Nothing in the post but a rival's almanac, with your symptoms on every page.",
		"No letters. The postman says the ward is saving its stamps.",
		"Nothing in the post this month but a card from a phrenologist, offering to read your head at a reduction.",
		"No letters this month; only a circular from a firm of undertakers, wishing the house continued prosperity.",
	};

	private Control LettersSlip(DeskModel m)
	{
		var answered = MonthBook.LettersAnswered(_game);
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", 4);
		var head = new HBoxContainer();
		head.AddThemeConstantOverride("separation", 6);
		var title = Print.Label(m.Letters.Count == 0 ? (answered > 0 ? "THE POST IS ANSWERED" : "NO LETTERS") : m.Letters.Count == 1 ? "ONE LETTER" : $"{Spell(m.Letters.Count).ToUpperInvariant()} LETTERS", Print.Rye, 17, wrap: false);
		title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		head.AddChild(title);
		if (m.Letters.Count > 0)
		{
			var open = Opens(Print.Button("OPEN THE LETTERS", 13, solid: true), "letters");
			open.Pressed += () => OpenDrawer("letters");
			head.AddChild(open);
		}
		v.AddChild(head);
		v.AddChild(Print.Rule(1.4f, 0));
		if (m.Letters.Count == 0)
		{
			var none = Print.Label(answered > 0
				? $"{Cap(Spell(answered))} letter{(answered == 1 ? "" : "s")} answered this month; nothing more in the post."
				: NoPost[(int)((uint)(m.Turn * 7 + 3) % NoPost.Length)], Print.FellIt, 13);
			v.AddChild(none);
		}
		foreach (var l in m.Letters.Take(1))
		{
			// one line: the first letter's title, shortened by whole words to fit the slip at the size
			// it is set in (the whole post is in the drawer), and how many more
			var t = EditionWriter.Set(l.Title);
			var tail = m.Letters.Count > 1 ? $"; and {Spell(m.Letters.Count - 1)} more" : "";
			if (answered > 0) tail += $" ({Spell(answered)} answered)";
			var room = BenchWidth - 2 * (4 + 8) - 2 * 3 - 4;
			float Wide(string s) => Print.Fell.GetStringSize(s, HorizontalAlignment.Left, -1, LargePrint.Size(13)).X;
			var cut = t;
			while (Wide(cut + (cut == t ? "" : "…") + tail + ".") > room && cut.Contains(' '))
				cut = cut[..cut.LastIndexOf(' ')].TrimEnd(' ', ',');
			var text = cut + (cut == t ? "" : "…") + tail + ".";
			if (Wide(text) > room) text = cut + "…";
			var line = Print.Label(text, Print.Fell, 13, wrap: false);
			line.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			line.ClipText = true;
			line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			line.TooltipText = string.Join("\n", m.Letters.Select(x => x.Title));
			line.MouseFilter = MouseFilterEnum.Pass;
			v.AddChild(line);
		}
		var slip = Print.Slip(v, 8);
		// (the line under the rule may run to two at the larger sizes: the slip's height is its own)
		slip.ClipContents = true;
		return slip;
	}

	/// <summary>The post's slip, one height at every size and in every month.</summary>
	private static int PostHeight => 88;

	private Control WorksSlip(DeskModel m)
	{
		var v = SlipBody("THE WORKS");
		v.AddThemeConstantOverride("separation", 3);
		var large = LargePrint.Level > 0;
		// in words that never break inside a phrase ("better / known: 16"): a line breaks only between them
		static string Keep(string s) => s.Replace(' ', '\u00a0');
		var stock = m.Formulas.Sum(f => f.Stock);
		var brewing = m.Brewing.Sum(b => b.Bottles);
		var shelf = $"{stock} bottle{(stock == 1 ? "" : "s")} on the shelf";
		var still = brewing > 0 ? $"{brewing} brewing" : m.StillsFree > 0 ? "the still is cold" : "the still is busy";
		var cash = Print.Label(EditionWriter.Money(m.CashCents), Print.Rye, 22, HorizontalAlignment.Right, wrap: false);
		cash.SizeFlagsVertical = SizeFlags.ShrinkBegin;
		// the good name is moved by letters and deaths: show it, not only suspicion
		var nameText = large ? $"good name: {m.Reputation:0} of 100" : $"good name in the ward: {m.Reputation:0} of 100";
		var knownText = m.Notoriety >= 0.5 ? $"better known: {m.Notoriety:0}" : null;
		// the clean name: the honest shop's own meter, from the first clean month
		var year = (int)Math.Round(m.TrustMonths);
		var cleanText = m.CleanMonths <= 0 ? null
			: m.CleanMonths >= year ? $"a clean name, {(m.CleanMonths >= 24 ? Spell(m.CleanMonths / 12) + " years" : "a year")} made"
			: $"a clean name: {m.CleanMonths} month{(m.CleanMonths == 1 ? "" : "s")} of {year}";
		var cleanTip = "A clean name: months in a row with no narcotic in any bottle on the shelf, a modest label, and no death laid at the bottle's door. "
			+ (m.FamilyCallers > 0 ? $"Regulars pleased with the bottle send their own families: about {Spell(m.FamilyCallers)} this month. " : "Regulars pleased with the bottle come to send their own families. ")
			+ $"It grows every clean month for {Spell(year)} months, and then holds. A narcotic in the bottle, a label that claims a cure, or a death the bottle is blamed for ends it, and it begins again from nothing.";
		const string nameTip = "Good name in the ward: what the ward thinks of the shop, out of 100. A good name brings callers and keeps regulars; letters and deaths move it. A letter's \"good name +1\" adds to this figure.";
		const string knownTip = "How well known the shop is, from letters answered and inquests sat. The better known, the more strangers come in to try the bottle; but a verdict bought from the coroner is likelier to come out. A letter's \"better known +1\" adds to this figure.";
		if (!large)
		{
			// two columns: the shelf and the still; the cash and the good name
			var grid = new HBoxContainer();
			grid.AddThemeConstantOverride("separation", 14);
			var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			left.AddThemeConstantOverride("separation", 0);
			left.AddChild(Print.Label(shelf, Print.Fell, 14, wrap: false));
			left.AddChild(Print.Label(still, Print.FellIt, 13, wrap: false));
			grid.AddChild(left);
			var books = new VBoxContainer();
			books.AddThemeConstantOverride("separation", -2);
			books.AddChild(cash);
			var standing = Print.Label(Keep(nameText), Print.FellIt, 13, HorizontalAlignment.Right, wrap: false);
			KeyboardAid.Explain(standing, nameTip);
			books.AddChild(standing);
			if (knownText != null)
			{
				var known = Print.Label(Keep(knownText), Print.FellIt, 13, HorizontalAlignment.Right, wrap: false);
				KeyboardAid.Explain(known, knownTip);
				books.AddChild(known);
			}
			if (cleanText != null)
			{
				var clean = Print.Label(Keep(cleanText), Print.FellIt, 13, HorizontalAlignment.Right, wrap: false);
				KeyboardAid.Explain(clean, cleanTip);
				books.AddChild(clean);
			}
			grid.AddChild(books);
			v.AddChild(grid);
		}
		else
		{
			// at the larger sizes, a line each: the cash beside the shelf and the still, then the good
			// name and how well known, breaking only between the two
			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 10);
			var left = Print.Label(Keep(shelf) + " · " + Keep(still), Print.Fell, 14);
			left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			row.AddChild(left);
			row.AddChild(cash);
			v.AddChild(row);
			var standing = Print.Label(Keep(nameText) + (knownText != null ? " · " + Keep(knownText) : ""), Print.FellIt, 13);
			KeyboardAid.Explain(standing, nameTip + (knownText != null ? "\n" + knownTip : ""));
			v.AddChild(standing);
			if (cleanText != null)
			{
				var clean = Print.Label(Keep(cleanText), Print.FellIt, 13);
				KeyboardAid.Explain(clean, cleanTip);
				v.AddChild(clean);
			}
		}
		// the regulars' health and the bottle's hold on them, at a glance: where the next deaths will
		// come from. The worse it is, the heavier it is set: the gravely ill and those shaking or ruined
		// for want of the bottle reversed, white on black; the poorly and the craving in capitals
		var grave = m.Regulars.Count(r => r.Looks == "gravely_ill");
		var poorly = m.Regulars.Count(r => r.Looks == "poorly");
		var ruined = m.Regulars.Count(r => r.Ruined);
		var shaking = m.Regulars.Count(r => !r.Ruined && r.Withdrawal);
		var craving = m.Regulars.Count(r => !r.Ruined && !r.Withdrawal && r.Craving);
		var health = new HFlowContainer();
		health.AddThemeConstantOverride("h_separation", 4);
		health.AddThemeConstantOverride("v_separation", 2);
		var rye = LargePrint.Pick(11, 13, 14);
		void Add(Control c) { c.SizeFlagsVertical = SizeFlags.ShrinkCenter; c.MouseFilter = MouseFilterEnum.Ignore; health.AddChild(c); }
		// and, first, how many are in danger of dying this month, whatever they look like
		var bottleDanger = BottleDanger(m);
		var perils = m.Regulars.Select(r => PerilOf(RiskOf(r, bottleDanger))).ToList();
		var inDanger = perils.Count(p => p == Peril.InDanger);
		var atRisk = perils.Count(p => p == Peril.AtRisk);
		if (inDanger > 0) Add(Chip($"† {inDanger} IN DANGER", rye, inverted: true));
		if (atRisk > 0) Add(Chip($"† {atRisk} AT RISK", rye, inverted: false));
		if (grave > 0) Add(Chip($"{grave} GRAVELY ILL", rye, inverted: true));
		if (poorly > 0) Add(Print.Label($"{poorly} POORLY", Print.Rye, rye, wrap: false));
		if (ruined > 0) Add(Chip($"{ruined} RUINED BY IT", rye, inverted: true));
		if (shaking > 0) Add(Chip($"{shaking} SHAKING", rye, inverted: true));
		if (craving > 0) Add(Chip($"{craving} CRAVING", rye, inverted: false));
		if (health.GetChildCount() == 0) Add(Print.Label("the regulars look well", Print.FellIt, 13, wrap: false));
		var frail = new List<string>();
		if (inDanger > 0) frail.Add($"{inDanger} in danger of dying this month");
		if (atRisk > 0) frail.Add(inDanger > 0 ? $"{atRisk} at risk of it" : $"{atRisk} at risk of dying this month");
		if (grave > 0) frail.Add($"{grave} gravely ill");
		if (poorly > 0) frail.Add($"{poorly} poorly");
		if (ruined > 0) frail.Add($"{ruined} ruined by the bottle");
		if (shaking > 0) frail.Add($"{shaking} shaking for want of it");
		if (craving > 0) frail.Add($"{craving} craving it");
		KeyboardAid.Explain(health, "The regulars across the counter: " + (frail.Count > 0 ? string.Join(", ", frail) : "all well") + ".\n† In danger and † at risk count those who may die this month, from age, their complaint and the bottle together, however they look. The gravely ill and the poorly are the likeliest: of their ailments, of age, or of a strong bottle taken once too often.\nCraving: they ask for the remedy by name and take more each month; shaking: they want it and have not had it; ruined: they have spent beyond their means on it. A bottle whose habit the assay calls \"slight\" never does it; a stronger habit does, a little at a time.\nALL THE REGULARS, at the counter, lists every one.");
		v.AddChild(health);
		v.AddChild(Suspicion(m.Heat, SuspicionLines(_game.Facts)));
		// where last month's money went, in a line, at every size; THE BOOKS has the rest
		if (TillLine() is { } till)
		{
			var t = Print.Label(till, Print.FellIt, 13);
			t.TooltipText = "Last month's takings and the books, from the edition. Open THE BOOKS for where every cent went, what a bottle earns, and the months before.";
			t.MouseFilter = MouseFilterEnum.Pass;
			v.AddChild(t);
		}
		var slip = Print.Slip(v, SlipPad);
		// at the regular size a slip of one height, whatever it holds. At the larger sizes it is as
		// tall as its lines, and the slip above it takes up the difference: the post, the drawers and
		// the lever under it stand from the foot of the bench, so they never move either way
		if (!large) slip.CustomMinimumSize = new Vector2(0, WorksHeight);
		return slip;
	}

	/// <summary>The works' height at each size: room for its fullest month (a reversed suspicion, a second line of the books).</summary>
	private static int WorksHeight => LargePrint.Pick(170, 200, 214);

	/// <summary>
	/// The drawer tickets, just above the lever, in the same place in every month: one row at the
	/// regular size, and two at the larger sizes, where their type grows with the setting and five
	/// no longer fit across the bench. Something new behind a drawer (a still, a venture on offer, a
	/// new method) is printed in reverse until looked at.
	/// </summary>
	private Control DrawerRow(DeskModel m)
	{
		var large = LargePrint.Level > 0;
		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 4);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 4);
		rows.AddChild(row);
		var stills = m.Stills > 0 ? m.Stills : m.StillsFree + m.Brewing.Count;
		if (_seenStills == 0) _seenStills = stills;
		var offers = m.Investments.Count(i => !i.Held && i.CanBuy);
		var procs = m.Processes.Count;
		if (_seenProcs == 0) _seenProcs = procs;
		var fresh = new Dictionary<string, bool>
		{
			["still"] = stills > _seenStills && _seenStills > 0,
			["formula"] = procs > _seenProcs && _seenProcs > 0,
			["ventures"] = offers > _seenOffers,
		};
		var tickets = new List<(string, string)> { ("still", "THE STILL"), ("formula", "FORMULA"), ("supplies", "SUPPLIES"), ("ventures", "VENTURES"), ("books", "BOOKS") };
		// (at the larger sizes the type case is a drawer too, the sixth)
		if (large) tickets.Add(("type", "TYPE CASE"));
		foreach (var (key, label) in tickets)
		{
			var isNew = fresh.GetValueOrDefault(key);
			var b = Opens(Print.Button(label, 11, solid: isNew), key);
			// (the second row, at the larger sizes: VENTURES, BOOKS and the TYPE CASE)
			if (large && key == "ventures")
			{
				row = new HBoxContainer();
				row.AddThemeConstantOverride("separation", 4);
				rows.AddChild(row);
			}
			b.TooltipText = isNew
				? key switch { "still" => "New: another still is yours.", "formula" => "New: a method of making in the formula book.", _ => "New: a venture is on offer." }
				: key switch
				{
					"still" => "Light the still: brew bottles for the shelf.",
					"formula" => "The formula book: the recipe, its price, and what the assay finds in it.",
					"supplies" => $"Order drugs from {m.Supplier.Name.Replace("J. & W. HOBART & CO.", "Hobart's")} of {m.Supplier.Street}.",
					"ventures" => "The prospectus: improvements a growing house may take up.",
					"type" => "The type case: the size of your notice in the Gazette, and the claims on the label.",
					_ => "The books: where last month's money went, and every month before.",
				};
			b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			Tight(b, 4);
			var k = key;
			b.Pressed += () =>
			{
				if (k == "still") _seenStills = stills;
				if (k == "ventures") _seenOffers = offers;
				if (k == "formula") _seenProcs = procs;
				OpenDrawer(k);
			};
			row.AddChild(b);
		}
		// on a strip of paper, so a ticket printed in reverse still shows its edge against the table
		return Print.Panel(rows, Print.Box(Print.Paper, Print.Ink, 2, 3));
	}

	/// <summary>A ticket set close: narrower side margins, so five fit across the bench.</summary>
	private static void Tight(Button b, int lr)
	{
		foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
			if (b.GetThemeStylebox(st) is StyleBoxFlat f) { f.ContentMarginLeft = lr; f.ContentMarginRight = lr; }
	}
	private int _seenProcs;

	/// <summary>
	/// Suspicion, set heavier as it climbs, so it reads without the words: a pencilled italic line,
	/// then roman, then a ruled box in capitals, then a reversed slug, white on black, at its worst
	/// larger still; with a rule of ink beside it that fills toward the hundred. Its tooltip says
	/// what moved it last month, cause by cause.
	/// </summary>
	private static Control Suspicion(double heat, List<string> why)
	{
		var talk = DeskView.Talk(heat);
		var n = $"{heat:0} of 100";
		// at its worst the slug runs the width of the slip, and the gauge goes under it; at the
		// larger sizes the gauge always goes under it, so the words keep the width
		var worst = heat >= 40;
		var stacked = worst || LargePrint.Level > 0;
		BoxContainer h = stacked ? new VBoxContainer() : new HBoxContainer();
		h.AddThemeConstantOverride("separation", stacked ? 3 : 8);
		Control slug;
		if (heat < 3) slug = Print.Label($"suspicion: {talk} ({n})", Print.FellIt, 13, wrap: stacked);
		else if (heat < 15) slug = Print.Label($"suspicion: {talk} ({n})", Print.Fell, 14, wrap: stacked);
		else if (heat < 40) slug = Print.Panel(Print.Label($"SUSPICION: {talk.ToUpperInvariant()} · {n.ToUpperInvariant()}", Print.Rye, LargePrint.Pick(12, 13, 14), wrap: stacked), Print.Box(new Color(0, 0, 0, 0), Print.Ink, 2, 3));
		else slug = Print.Panel(Print.Label($"☞ SUSPICION {heat:0} OF 100 · {talk.ToUpperInvariant()}", Print.Rye, heat < 70 ? LargePrint.Pick(14, 15, 16) : LargePrint.Pick(16, 17, 18), HorizontalAlignment.Center, Print.Paper), Print.Box(Print.Ink, Print.Ink, 0, 4));
		slug.SizeFlagsHorizontal = stacked ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
		slug.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		h.AddChild(slug);
		// the gauge: a ruled track, filled with ink to the figure
		var track = new Control { CustomMinimumSize = new Vector2(0, stacked ? 10 : 12), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
		var frame = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		frame.SetAnchorsPreset(LayoutPreset.FullRect);
		frame.AddThemeStyleboxOverride("panel", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 1, 0));
		track.AddChild(frame);
		var fill = new ColorRect { Color = Print.Ink, AnchorTop = 0, AnchorBottom = 1, AnchorLeft = 0, AnchorRight = (float)Math.Clamp(heat / 100.0, 0.02, 1), MouseFilter = MouseFilterEnum.Ignore };
		track.AddChild(fill);
		h.AddChild(track);
		KeyboardAid.Explain(h, $"Suspicion, {n}: what the ward and the authorities say about your bottles. The more it talks, the more inquests the coroner calls; at 100 the Board of Health moves to close the shop.\nLast month: {string.Join(" ", why)} (The proof's SUSPICION column has the same.)");
		slug.MouseFilter = MouseFilterEnum.Pass;
		foreach (var l in Print.Descendants<Label>(slug)) l.MouseFilter = MouseFilterEnum.Ignore;
		return h;
	}

	/// <summary>Last month's books in one line a non-gamer reads: what came in, and what was left.</summary>
	private string? TillLine()
	{
		var f = _game.Facts;
		if (f.FirstEdition || f.CashLines.Count == 0) return null;
		var tookIn = f.CashLines.Where(x => x.Cents > 0).Sum(x => x.Cents);
		var net = f.CashCents - f.CashStartCents;
		var fixedCents = -f.CashLines.Where(x => BooksDrawer.Fixed.Contains(x.Label)).Sum(x => x.Cents);
		var kept = net >= 0 ? $"kept {EditionWriter.Money(net)}" : $"lost {EditionWriter.Money(-net)}";
		return $"Last month: took {EditionWriter.Money(tookIn)}, {kept}" + (fixedCents > 0 ? $"; rent and charges {EditionWriter.Money(fixedCents)}." : ".");
	}

	private bool _armed;

	private Control Lever(bool nothingToSell)
	{
		var b = Print.Button("SEND TO PRESS ☞", 28, solid: true, sound: null);
		b.CustomMinimumSize = new Vector2(0, 58);
		b.TooltipText = "End the month. The lead story is written by what happens.";
		b.AddThemeStyleboxOverride("normal", Print.Box(Print.Ink, Print.Paper, 3, 10));
		b.AddThemeStyleboxOverride("hover", Print.Box(Print.Paper, Print.Paper, 3, 10));
		b.AddThemeColorOverride("font_hover_color", Print.Ink);
		// focus: a paper rule set inside the border, plainly visible on the black lever
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 10);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = -7;
		b.AddThemeStyleboxOverride("focus", ring);
		b.Pressed += () =>
		{
			// an empty month, or an unanswered coroner, asks once: press again to send anyway
			if (nothingToSell && !_armed) { _armed = true; b.Text = "SEND IT ANYWAY ☞"; Sfx.Play("ticket", 0f, 0.02f, 0.7f); return; }
			_armed = false;
			PressRequested?.Invoke();
		};
		_lever = b;
		return b;
	}

	// ---------- drawers: a tool laid over the proof ----------

	private Control Drawer(string which)
	{
		var shade = new ColorRect { Color = new Color(0, 0, 0, 0.3f) };
		shade.SetAnchorsPreset(LayoutPreset.FullRect);
		var holder = new VBoxContainer();
		holder.SetAnchorsPreset(LayoutPreset.FullRect);
		_holder = holder;
		void Fit()
		{
			if (!IsInstanceValid(holder)) return;
			holder.SetAnchorsPreset(LayoutPreset.FullRect);
			holder.OffsetLeft = 14; holder.OffsetRight = -14; holder.OffsetTop = 6; holder.OffsetBottom = 0;
		}
		Fit();
		// an anchored box keeps any size its contents once demanded (text laid out before it had a
		// width asks for a great deal); put it back to the drawer's size whenever that settles
		holder.MinimumSizeChanged += () => Callable.From(Fit).CallDeferred();
		holder.Ready += () => Callable.From(Fit).CallDeferred();
		var close = Print.Button("PUT IT DOWN", 14, solid: true);
		close.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
		close.AddThemeStyleboxOverride("normal", Print.Box(Print.Ink, Print.Paper, 2, 6));
		close.Pressed += () => CloseDrawer();
		close.TooltipText = "Close (Escape)";
		holder.AddChild(close);
		if (which == "formula")
		{
			// the bench keeps the glass as poured while the proof around it refreshes
			if (_bench == null)
			{
				_bench = new FormulaBench(_game) { SizeFlagsVertical = SizeFlags.ExpandFill };
				_bench.Changed += Rebuild;
			}
			_bench.GetParent()?.RemoveChild(_bench);
			// a scroll frame holds the bench at the drawer's size, whatever its text asks for
			var frame = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
			Print.QuietScrollbar(frame);
			// the book keeps its place when the proof is set again under it (a price changed, a recipe entered)
			Print.KeepScroll(frame, _drawerScroll, at => _drawerScroll = at);
			_bench.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			frame.AddChild(_bench);
			holder.AddChild(frame);
		}
		else
		{
			// each tool is printed matter of its own: the post, the wholesaler's order form, the still
			// (the type case and a regular's page are set afresh each time: they are the bench's own matter)
			if (_tool == null || _toolKind != which || which == "type")
			{
				_tool?.QueueFree();
				switch (which)
				{
					case "type": { _tool = TypeSheet(_game.Desk()); break; }
					case "letters": { var t = new LettersDesk(_game); t.Changed += Rebuild; _tool = t; break; }
					case "still": { var t = new StillBench(_game); t.Changed += Rebuild; _tool = t; break; }
					case "ventures": { var t = new Prospectus(_game); t.Changed += Rebuild; _tool = t; break; }
					case "books": { _tool = new BooksDrawer(_game); break; }
					case "regulars": { _tool = new RegularsList(_game, _inHand); break; }
					default: { var t = new OrderForm(_game); t.Changed += Rebuild; _tool = t; break; }
				}
				_toolKind = which;
				_tool.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			}
			_tool.GetParent()?.RemoveChild(_tool);
			var frame = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
			Print.QuietScrollbar(frame);
			// the type case keeps its place when a claim is set and the bench is set again under it
			if (which == "type") Print.KeepScroll(frame, _drawerScroll, at => _drawerScroll = at);
			frame.AddChild(_tool);
			holder.AddChild(frame);
		}
		shade.AddChild(holder);
		if (_drawerOpened)
		{
			// (inked in as it is laid down; not again each time the bench is set under it)
			Anim.SlideIn(holder, new Vector2(0, 60), 0.24f);
			_drawerOpened = false;
			Sfx.Play("slip");
			// the keyboard goes into the drawer: its first control after CLOSE, never back to the bench
			Callable.From(() =>
			{
				if (!IsInstanceValid(holder)) return;
				var inside = Print.Focusables(holder).Where(c => c != close && !(c is BaseButton { Disabled: true })).ToList();
				(inside.FirstOrDefault() ?? close).GrabFocus();
			}).CallDeferred();
			// a drawer that is all reading (the regulars, the books) has no stop but its own scroll, which
			// becomes one only once it is laid out and is found to run long: then the keyboard goes to it
			holder.Ready += () => holder.GetTree().CreateTimer(0.15).Timeout += () =>
			{
				if (!IsInstanceValid(holder) || !IsInstanceValid(close) || !close.HasFocus()) return;
				Print.Focusables(holder).FirstOrDefault(c => c != close && !(c is BaseButton { Disabled: true }))?.GrabFocus();
			};
			_skipRestore = true;
		}
		shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } mb && mb.ButtonIndex == MouseButton.Left && !holder.GetGlobalRect().HasPoint(mb.GlobalPosition)) { _drawer = null; DropBench(); CallDeferred(nameof(Refresh)); } };
		return shade;
	}

	// ---------- helpers ----------

	private static StyleBoxFlat Sheet()
	{
		var s = Print.Box(Print.Paper, new Color(0, 0, 0, 0), 0, 0);
		s.ContentMarginLeft = s.ContentMarginRight = 22;
		s.ContentMarginTop = 10;
		s.ContentMarginBottom = 14;
		s.ShadowColor = new Color(0, 0, 0, 0.6f);
		s.ShadowSize = 14;
		return s;
	}

	private static VBoxContainer Col(int width, bool expand = false)
	{
		var v = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
		if (expand) v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.AddThemeConstantOverride("separation", 5);
		var m = new MarginContainer();
		return v;
	}

	private static Control VRule()
	{
		var m = new MarginContainer { CustomMinimumSize = new Vector2(22, 0) };
		m.AddChild(new ColorRect { Color = Print.Ink, CustomMinimumSize = new Vector2(1.4f, 0), SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
		return m;
	}

	private static Control Head(string s)
	{
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", 1);
		v.AddChild(Print.Label(s, Print.Rye, LargePrint.Pick(15, 16, 17), HorizontalAlignment.Center));
		v.AddChild(Print.Dash(60));
		return v;
	}


	/// <summary>Last month's lines, struck through by the printer (nothing for the proprietor to do), with a note under each if given.</summary>
	private static void Struck(VBoxContainer col, IEnumerable<string> lines, string none, IReadOnlyList<string>? notes = null)
	{
		var all = lines.ToList();
		var list = all.Take(3).ToList();
		// the compositor's pencil is dark enough to read (it was a grey of 4.7:1 at five pixels)
		if (list.Count == 0) { col.AddChild(Pencil(none)); return; }
		if (all.Count > 3) list[^1] += $" And {Spell(all.Count - 3)} more.";
		var key = Pencil("last month's, struck out by the printer");
		key.TooltipText = "The printer strikes last month's matter from the proof (\"dele\") and sets this month's after press. Nothing for you to do.";
		key.MouseFilter = MouseFilterEnum.Pass;
		col.AddChild(key);
		for (var i = 0; i < list.Count; i++)
		{
			col.AddChild(Print.Body($"[s]{Print.Escape(EditionWriter.Set(list[i]))}[/s]", 12, new Color(Print.Ink, 0.9f), justify: false));
			if (notes != null && i < notes.Count && notes[i].Length > 0)
				col.AddChild(Print.Body($"[i]{Print.Escape(notes[i])}[/i]", 12, justify: false));
		}
	}

	/// <summary>
	/// Whether the shop's bottle played a part in a death, as far as the proprietor can know it: the
	/// register's cause, what the assay says of the remedy, and whether an inquest was called.
	/// </summary>
	private static string BottleNote(PersonFact d, PaperFacts f, DeskModel m)
	{
		var product = f.Products.FirstOrDefault(p => p.Name == d.Product) ?? (d.Product != null ? f.Products.FirstOrDefault() : null);
		var blamed = d.Cause is "overdose" or "wasting";
		var cause = d.Cause switch
		{
			"overdose" => "Found insensible after a dose: the register blames the bottle.",
			"wasting" => "Wasted away, as from a slow poison: the register blames the bottle.",
			"old_age" => "Of age, the register says.",
			"ailment" => d.Ailment.Length > 0 ? $"Of the {d.Ailment.ToLowerInvariant()}, the register says." : "Of the complaint, the register says.",
			_ => "Of a fever going about, the register says.",
		};
		var part = blamed ? ""
			: d.Product == null ? " Nothing had been bought at the shop in six months."
			: product != null && product.Danger < 0.8 && product.Accumulation < 0.3 && !d.Craving ? " The remedy is harmless by the assay; the bottle is not blamed."
			: " A strong bottle may have hastened it; nobody can say.";
		var q = f.Inquests.FirstOrDefault(x => x.Person.Id == d.Id);
		var sits = m.Letters.Any(l => l.Title.StartsWith("Inquest", StringComparison.Ordinal) && !d.Anonymous && d.Name.Length > 0 && l.Title.Contains(SurnameOf(d.Name), StringComparison.OrdinalIgnoreCase));
		var inquest = q != null ? $" The jury found: \u201c{q.Verdict}.\u201d" : sits ? " An inquest sits: see your letters." : " No inquest was called.";
		return cause + part + inquest;
	}

	private static string SurnameOf(string name)
	{
		var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		return parts.Length == 0 ? "" : (parts.Length >= 3 && parts[^2] is "Van" or "De" ? parts[^2] + " " + parts[^1] : parts[^1]).ToUpperInvariant();
	}

	private static Control Ghost(float width)
	{
		var h = new HBoxContainer();
		h.AddChild(new ColorRect { Color = new Color(Print.Ink, 0.12f), CustomMinimumSize = new Vector2(170 * width, 8) });
		return h;
	}

	private static Control SmallAd(string head, string text)
	{
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", 0);
		v.AddChild(Print.Label(head, Print.Rye, 13, HorizontalAlignment.Center));
		v.AddChild(Print.Label(text, Print.FellIt, 12, HorizontalAlignment.Center));
		var inner = Print.Panel(v, Print.Box(new Color(0, 0, 0, 0), Print.Ink, 1, 5));
		return Print.Panel(inner, Print.Box(new Color(0, 0, 0, 0), Print.Ink, 3, 2));
	}

	private static VBoxContainer SlipBody(string title)
	{
		var v = new VBoxContainer();
		// the bench's titles give up a little to the larger type under them
		v.AddThemeConstantOverride("separation", LargePrint.Pick(5, 4, 3));
		v.AddChild(Print.Label(title, Print.Rye, LargePrint.Pick(17, 15, 15), HorizontalAlignment.Center));
		v.AddChild(Print.Rule(LargePrint.Pick(2.5f, 2f, 2f), 1, 2));
		return v;
	}
}
