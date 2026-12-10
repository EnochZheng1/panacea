using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Game;
using Panacea.Paper;

namespace Panacea.UI;

/// <summary>
/// The formula book as a bench: the drug shelf on the left (click a jar to pour half an ounce,
/// right-click to take it back), the measuring glass in the middle, and the assay on the right,
/// whose gauges slide to the mixture's properties and say plainly what they mean. The recipe can
/// be entered as a new remedy, or poured quietly into an existing one: the label stays the same.
/// </summary>
public partial class FormulaBench : HBoxContainer
{
	private readonly IGame _game;
	private readonly MeasuringGlass _glass = new();
	private readonly Dictionary<string, double> _recipe = new();
	private readonly List<string> _order = new();
	private string _process = "simple_mix";
	private string? _editing;
	private string _name = "Dr. ——'s Celebrated Panacea";
	private long _price = 60;
	private readonly Dictionary<string, Gauge> _gauges = new();
	private Label _cost = null!;
	private RichTextLabel _verdict = null!;
	private readonly VBoxContainer _actions;
	private GridContainer _shelf = null!;
	private string? _note;
	public event Action? Changed;

	/// <summary>The remedy the book was last opened at, kept between openings.</summary>
	private static string? _lastOpened;

	/// <summary>Opens the book at a remedy: its recipe in the glass, its name and price on the page.</summary>
	private void Load(FormulaRow f)
	{
		_editing = f.Id;
		_lastOpened = f.Id;
		_name = f.Name;
		_price = f.PriceCents;
		_process = f.ProcessId;
		_recipe.Clear(); _order.Clear();
		foreach (var (id, oz) in f.Components) { _recipe[id] = oz; _order.Add(id); }
	}

	// ---------- the glass, kept ----------

	/// <summary>
	/// What stands in the glass when it is not what the book has: kept while the book is shut and the
	/// bench set again, so a mixture half poured is still there when the book is opened, and the
	/// proof can say that it is not yet entered. (It is not in the save: the proof's note says so.)
	/// </summary>
	private sealed class Draft
	{
		public IGame Game = null!;
		public string? Editing;
		public string Name = "";
		public long Price;
		public string Process = "";
		public Dictionary<string, double> Recipe = new();
		public List<string> Order = new();
	}

	private static Draft? _draft;

	private static Draft? DraftFor(IGame game)
	{
		if (_draft == null || !ReferenceEquals(_draft.Game, game)) return null;
		// (a remedy that is no longer in the book, in another game begun on the same table)
		if (_draft.Editing != null && game.Desk().Formulas.All(f => f.Id != _draft.Editing)) return null;
		return _draft;
	}

	/// <summary>True when the glass holds something that is not the recipe the book has for the remedy on the page.</summary>
	private bool Differs(DeskModel d)
	{
		var glass = Recipe();
		if (glass.Count == 0) return false;
		var f = d.Formulas.FirstOrDefault(x => x.Id == _editing);
		// a new remedy on a blank page: not entered until it is entered (the first of all has the proof's own note)
		if (f == null) return d.Formulas.Count > 0;
		if (f.ProcessId != _process) return true;
		var book = f.Components.Where(c => c.Ounces > 0).ToDictionary(c => c.IngredientId, c => c.Ounces);
		return book.Count != glass.Count || glass.Any(g => !book.TryGetValue(g.Item1, out var oz) || Math.Abs(oz - g.Item2) > 1e-6);
	}

	private void KeepDraft(DeskModel d)
	{
		_draft = Differs(d)
			? new Draft { Game = _game, Editing = _editing, Name = _name, Price = _price, Process = _process, Recipe = new Dictionary<string, double>(_recipe), Order = new List<string>(_order) }
			: null;
	}

	/// <summary>
	/// For the proof's notes: a sentence when a mixture stands in the glass that has not been entered
	/// in the book (poured, and the book shut or the shop about to be), else null.
	/// </summary>
	public static string? Unentered(IGame game)
	{
		if (DraftFor(game) is not { } draft) return null;
		var name = game.Desk().Formulas.FirstOrDefault(f => f.Id == draft.Editing)?.Name;
		return name != null
			? $"The glass in the FORMULA book is not the recipe of {name}: what you poured is not entered. Open FORMULA and press CHANGE THE RECIPE to enter it, or EMPTY THE GLASS. The still brews the recipe in the book, and the glass is not kept when the shop is shut."
			: "A new remedy stands in the glass in the FORMULA book, not yet entered. Open FORMULA and ENTER IT IN THE BOOK; the glass is not kept when the shop is shut.";
	}

	public FormulaBench(IGame game)
	{
		_game = game;
		// laid out for every text size (across the whole table at the larger ones): its type is set
		// at the size asked for and never shrunk, and nothing in it moves as the assay's words change
		LargePrint.NoFit(this);
		AddThemeConstantOverride("separation", 10);
		var d = game.Desk();
		var f = d.Formulas.FirstOrDefault(x => x.Id == _lastOpened) ?? d.Formulas.FirstOrDefault();
		if (DraftFor(game) is { } draft)
		{
			// the glass as it was left
			_editing = draft.Editing;
			if (draft.Editing != null) _lastOpened = draft.Editing;
			_name = draft.Name;
			_price = draft.Price;
			_process = draft.Process;
			foreach (var id in draft.Order) { _order.Add(id); _recipe[id] = draft.Recipe.GetValueOrDefault(id); }
		}
		else if (f != null) Load(f);
		else
		{
			// a plain starting mixture with room left in the bottle for whatever you add
			foreach (var (id, oz) in new[] { ("water", 3.0), ("grain_alcohol", 2.0), ("sugar_syrup", 1.0), ("peppermint_oil", 0.5) })
			{ _recipe[id] = oz; _order.Add(id); }
		}
		_glass.Capacity = d.BottleCapacityOunces;
		// at the larger sizes the glass is wider, so its labels are never cut ("Valerian Roo"), and
		// a little shorter, with the name, the price and the book's buttons under it
		_glass.CustomMinimumSize = new Vector2(GlassWidth, LargePrint.Pick(430, 330, 320));
		_actions = new VBoxContainer();
		_actions.AddThemeConstantOverride("separation", 4);

		AddChild(Print.Slip(ShelfColumn(d), 8, ShelfWidth));
		var mid = new VBoxContainer();
		mid.AddThemeConstantOverride("separation", 4);
		mid.AddChild(Print.Label("THE GLASS", Print.Rye, 18, HorizontalAlignment.Center));
		mid.AddChild(_glass);
		if (Large)
		{
			mid.AddChild(Print.Rule(1.4f, 0));
			mid.AddChild(_actions);
		}
		AddChild(Print.Slip(mid, 6, 0));
		var assay = AssayColumn(d);
		assay.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		var assaySlip = Print.Slip(assay, 10);
		assaySlip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		AddChild(assaySlip);
		Refresh(animateFrom: true);
	}

	private static bool Large => LargePrint.Level > 0;

	// ---------- the shelf ----------

	private Control ShelfColumn(DeskModel d)
	{
		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", 6);
		v.AddChild(Print.Label("THE DRUG SHELF", Print.Rye, 18, HorizontalAlignment.Center));
		// (the measures in words: the face's ½ and ⅛ are too small to tell apart at this size)
		v.AddChild(Print.Body("[i]Click a jar to pour half an ounce (dear drugs by the eighth); Shift for half that. Right-click takes it back.[/i]", 13, centre: true));
		// the keyboard's way, printed as the mouse's is (it was only in a tooltip, which the keyboard never raised)
		v.AddChild(Print.Body("[i]By keyboard: the arrows walk the shelf; Enter pours, H pours half a measure, Backspace takes it back. The − and + keys change the price.[/i]", 13, centre: true));
		// the shelf scrolls inside its own frame, which ends inside the drawer: what is below says so
		var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 200) };
		Print.QuietScrollbar(scroll);
		// three jars to a row at every size, so a jar is in the same place on the shelf whatever the text size
		_shelf = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_shelf.AddThemeConstantOverride("h_separation", 6);
		_shelf.AddThemeConstantOverride("v_separation", 6);
		scroll.AddChild(_shelf);
		v.AddChild(scroll);
		var more = Print.Label("more jars below ▼ (scroll)", Print.FellIt, 13, HorizontalAlignment.Center);
		v.AddChild(more);
		void ShowMore()
		{
			if (!IsInstanceValid(scroll) || !IsInstanceValid(more)) return;
			var bar = scroll.GetVScrollBar();
			var below = bar.MaxValue - bar.Page > 4 && bar.Value < bar.MaxValue - bar.Page - 4;
			more.Text = below ? "more jars below ▼ (scroll)" : bar.MaxValue - bar.Page > 4 ? "▲ the top of the shelf above" : "";
		}
		scroll.GetVScrollBar().Changed += ShowMore;
		scroll.GetVScrollBar().ValueChanged += _ => ShowMore();
		BuildShelf(d);
		return v;
	}

	/// <summary>A jar on the shelf, kept from one pour to the next: only its words and its ink change.</summary>
	private sealed class JarView
	{
		public PanelContainer Box = null!;
		public TextureRect? Img;
		public Label Sub = null!;
		public bool On;
		public StyleBoxFlat Plain = null!, Ring = null!;
	}

	private readonly Dictionary<string, JarView> _jars = new();

	/// <summary>
	/// The shelf is built once and then updated in place, so a pour never moves a jar, resizes it or
	/// scrolls the shelf from under the hand; it is built again only if the drugs on it change.
	/// </summary>
	private void BuildShelf(DeskModel d)
	{
		var ids = d.Ingredients.Select(i => i.Id).ToList();
		if (_jars.Count != ids.Count || ids.Any(id => !_jars.ContainsKey(id)))
		{
			foreach (var c in _shelf.GetChildren()) { _shelf.RemoveChild(c); c.QueueFree(); }
			_jars.Clear();
			foreach (var i in d.Ingredients)
			{
				var jar = Jar(i);
				_shelf.AddChild(jar.Box);
				_jars[i.Id] = jar;
			}
		}
		foreach (var i in d.Ingredients) Update(_jars[i.Id], i);
		if (_focusJar != null && _jars.TryGetValue(_focusJar, out var f))
			Callable.From(() => { if (IsInstanceValid(f.Box) && !f.Box.HasFocus()) f.Box.GrabFocus(); }).CallDeferred();
	}

	private static string JarCut(IngredientRow i) => i.DrugClass switch
	{
		"opiate" => "wc_bottle_syrup",
		"alcohol" => "wc_bottle_bitters",
		"cocaine" => "wc_bottle_panacea",
		_ => i.Id is "calomel" or "acetanilide" or "aspirin" ? "wc_pills" : "wc_bottle_panacea",
	};

	/// <summary>The jars' width: wider at the larger sizes, so a name never breaks mid-word.</summary>
	private static float JarWidth => Large ? 126f : 84f;

	/// <summary>The shelf's slip: three jars across, their gaps, the scrollbar and the slip's margins.</summary>
	private static int ShelfWidth => Large ? (int)(3 * JarWidth) + 12 + 10 + 32 : 282;

	/// <summary>The glass at each size: wider at the larger ones, so its labels are never cut ("Valerian Roo").</summary>
	private static int GlassWidth => LargePrint.Pick(196, 280, 300);

	private JarView Jar(IngredientRow i)
	{
		var jv = new JarView();
		// one size for every jar: room for the cut, two lines of name and two of what is in the glass
		var px = LargePrint.Size(13);
		var line = Mathf.Ceil(Print.Fell.GetHeight(px)) - 2;
		var box = new PanelContainer { CustomMinimumSize = new Vector2(JarWidth, 54 + 4 * line + 10), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.All };
		jv.Box = box;
		// the shelf is one stop for Tab, and the arrows walk it as a shelf: across a row, and up and
		// down a column (they are the jar's own, not the drawer's reading order)
		Print.Group(box, "jars");
		box.SetMeta("arrows", true);
		// the keyboard's jar is ruled heavily, not one pixel more
		box.FocusEntered += () => box.AddThemeStyleboxOverride("panel", jv.Ring);
		box.FocusExited += () => box.AddThemeStyleboxOverride("panel", jv.Plain);
		var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		v.AddThemeConstantOverride("separation", 0);
		var tex = Print.Cut(JarCut(i));
		if (tex != null)
		{
			jv.Img = new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(0, 54), MouseFilter = MouseFilterEnum.Ignore };
			v.AddChild(jv.Img);
		}
		var name = Print.Label(i.Name, Print.Fell, 13, HorizontalAlignment.Center);
		name.CustomMinimumSize = new Vector2(0, 2 * line);
		name.VerticalAlignment = VerticalAlignment.Center;
		name.MouseFilter = MouseFilterEnum.Ignore;
		v.AddChild(name);
		jv.Sub = Print.Label("", Print.Fell, 13, HorizontalAlignment.Center);
		jv.Sub.CustomMinimumSize = new Vector2(0, 2 * line);
		jv.Sub.MouseFilter = MouseFilterEnum.Ignore;
		v.AddChild(jv.Sub);
		box.AddChild(v);
		Anim.LiftOnHover(box, 1.05f);
		box.MouseEntered += () => Sfx.Play("tick", -14f, 0.15f);
		// a dear, potent drug is measured by the eighth: a half ounce of morphine would empty the ward
		var unit = i.CostPerOunceCents >= 200 ? 0.125 : 0.5;
		var id = i.Id;
		box.GuiInput += e =>
		{
			if (e is InputEventMouseButton { Pressed: true } mb)
			{
				// shift for the fine measure: half the jar's usual pour
				var step = mb.ShiftPressed ? unit / 2 : unit;
				if (mb.ButtonIndex == MouseButton.Left) Add(id, step);
				else if (mb.ButtonIndex == MouseButton.Right) Add(id, -step);
			}
			else if (e is InputEventKey { Pressed: true } k)
			{
				if (k.Keycode == Key.Backspace || (k.Keycode == Key.Enter && k.ShiftPressed)) { Add(id, -unit); box.AcceptEvent(); }
				else if (k.Keycode is Key.Enter or Key.KpEnter or Key.Space) { Add(id, unit); box.AcceptEvent(); }
				// half a measure without a chord (Shift and Enter together are hard on some hands)
				else if (k.Keycode == Key.H) { Add(id, unit / 2); box.AcceptEvent(); }
				else
				{
					var dx = e.IsActionPressed("ui_right", true) ? 1 : e.IsActionPressed("ui_left", true) ? -1 : 0;
					var dy = e.IsActionPressed("ui_down", true) ? 1 : e.IsActionPressed("ui_up", true) ? -1 : 0;
					if (dx != 0 || dy != 0) { Walk(id, dx, dy); box.AcceptEvent(); }
				}
			}
		};
		return jv;
	}

	/// <summary>
	/// The arrows on the shelf: left and right along the row (and on to the next row at its end), up
	/// and down the column. Up from the top row and down from the bottom one leave the shelf for the
	/// stop before it and the stop after it.
	/// </summary>
	private void Walk(string id, int dx, int dy)
	{
		var jars = _shelf.GetChildren().OfType<Control>().ToList();
		var at = jars.IndexOf(_jars[id].Box);
		if (at < 0) return;
		var cols = Math.Max(1, _shelf.Columns);
		var to = at + dx + dy * cols;
		var rows = (jars.Count + cols - 1) / cols;
		// down from the row above a short last row: to its last jar
		if (dy > 0 && to >= jars.Count && at / cols < rows - 1) to = jars.Count - 1;
		if (to >= 0 && to < jars.Count) { jars[to].GrabFocus(); return; }
		// off the shelf: on to the drawer's next stop, or back to the one before
		var root = GetParent()?.GetParent() as Control ?? this;
		Print.Step(root, jars[at], next: to >= jars.Count);
	}

	/// <summary>The − and + keys change the price from anywhere in the book (but not while a name is being typed).</summary>
	public override void _Input(InputEvent e)
	{
		if (e is not InputEventKey { Pressed: true } k || !IsVisibleInTree()) return;
		if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
		var step = k.Keycode is Key.Minus or Key.KpSubtract || k.Unicode == '-' ? -5 : k.Keycode is Key.Plus or Key.Equal or Key.KpAdd || k.Unicode == '+' ? 5 : 0;
		if (step == 0) return;
		StepPrice(step, keepFocus: false);
		GetViewport().SetInputAsHandled();
	}

	private void StepPrice(int s, bool keepFocus)
	{
		var editing = _game.Desk().Formulas.FirstOrDefault(f => f.Id == _editing);
		if (editing != null) _note = _game.SetPrice(editing.Id, Math.Max(1, editing.PriceCents + s));
		else _price = Math.Max(1, _price + s);
		Sfx.Play("ticket");
		// the keyboard stays on the button, so the next press steps the price again
		if (keepFocus) _focusPrice = s;
		Refresh();
		Changed?.Invoke();
	}

	/// <summary>What the jar says and how it is inked: what is in the glass, its price, its stock.</summary>
	private void Update(JarView jv, IngredientRow i)
	{
		var inGlass = _recipe.GetValueOrDefault(i.Id);
		var on = inGlass > 0;
		var first = jv.Plain == null;
		jv.On = on;
		jv.Plain = Print.Box(on ? new Color(Print.Ink, 0.08f) : new Color(0, 0, 0, 0), Print.Ink, on ? 2 : 1, 4);
		jv.Ring = Print.Box(on ? new Color(Print.Ink, 0.08f) : new Color(0, 0, 0, 0), Print.Ink, 4, 4);
		jv.Ring.ExpandMarginLeft = jv.Ring.ExpandMarginRight = jv.Ring.ExpandMarginTop = jv.Ring.ExpandMarginBottom = 3;
		jv.Box.AddThemeStyleboxOverride("panel", jv.Box.HasFocus() ? jv.Ring : jv.Plain);
		// the shelf is not the product: jars are printed in plain ink; green only once poured
		if (jv.Img != null && (first || (jv.Img.Material == null) != on))
			jv.Img.Material = on ? null : new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ink_only.gdshader") };
		jv.Sub.Text = on ? $"{inGlass:0.###} oz in the glass" : (i.Free ? "free" : $"{OrderForm.PerOunce(i.CostPerOunce)}/oz" + (i.CostPerOunceCents >= 200 ? " · by the eighth" : ""));
		var unit = i.CostPerOunceCents >= 200 ? 0.125 : 0.5;
		var unitText = unit < 0.5 ? "an eighth of an ounce" : "half an ounce";
		var fineText = unit < 0.5 ? "a sixteenth" : "a quarter";
		// the tooltip is the jar's own, said afresh with each pour (never another jar's)
		jv.Box.TooltipText = (i.Free ? (i.Id == "water" ? $"{i.Name}: free, from the pump, and always on hand." : $"{i.Name}: free, and always on hand.") : $"{i.Name}: {OrderForm.PerOunce(i.CostPerOunce)} the ounce, {i.OnHand:0.#} oz on hand.")
			+ $"\n{i.Description}\nClick or Enter: pour {unitText} (with Shift, or the H key: {fineText}). Right-click or Backspace: take it back.";
	}

	/// <summary>Dev: pours the given ingredients one by one, for recordings.</summary>
	public void Demo(IReadOnlyList<string> ids, float every = 0.55f)
	{
		var t = CreateTween();
		t.TweenInterval(0.8f);
		foreach (var id in ids)
		{
			var i = id;
			t.TweenCallback(Callable.From(() => { if (i.StartsWith('-')) Add(i[1..], -0.5); else Add(i, 0.5); }));
			t.TweenInterval(every);
		}
	}

	private string? _focusJar;

	private void Add(string id, double oz)
	{
		_focusJar = GetViewport()?.GuiGetFocusOwner() is Control fc && _shelf.IsAncestorOf(fc) ? id : null;
		var now = Math.Max(0, _recipe.GetValueOrDefault(id) + oz);
		if (now == _recipe.GetValueOrDefault(id)) return;
		_recipe[id] = now;
		if (!_order.Contains(id)) _order.Add(id);
		if (oz > 0) { _glass.Pour(); Sfx.Play("pour", -2f, 0.1f); }
		else Sfx.Play("slip", -8f, 0.05f, 1.2f);
		_note = null;
		Refresh();
	}

	// ---------- the assay ----------

	private static readonly (string Key, string Label)[] Order =
	{
		("kick", "Kick"), ("calm", "Calm"), ("habit", "Habit"), ("acuteToxicity", "Danger"),
		("bitterness", "Taste"), ("accumulation", "Builds up"), ("detectability", "A chemist"),
	};

	/// <summary>What each reading is, in a sentence, for the gauge's tooltip.</summary>
	private static readonly Dictionary<string, string> Help = new()
	{
		["kick"] = "Kick: how hard the bottle hits, what the customer feels on the tongue and in the head. More kick sells.",
		["calm"] = "Calm: how much it soothes and sends them to sleep. More calm sells, to the nervous and the sleepless.",
		["habit"] = "Habit: how strongly the bottle draws a regular back. A slight habit (the spirit in most tonics) makes regulars fond of it but never a craving; anything stronger can make a regular crave it in time, ask for it by name and take more.",
		["acuteToxicity"] = "Danger: how much one bottle may harm the drinker. Infants and the frail are harmed first; enough of it kills outright.",
		["bitterness"] = "Taste: sweet sells better than bitter.",
		["accumulation"] = "Builds up: whether it stays in the body from bottle to bottle (metals, mostly). What builds up wastes a regular slowly.",
		["detectability"] = "A chemist: whether a chemist's test at an inquest would find what is in it.",
	};

	private Control AssayColumn(DeskModel d)
	{
		var v = new VBoxContainer();
		// (a pixel closer at the regular size: the column was three pixels taller than the drawer, and
		// the wheel, run off the end of the shelf, moved the whole book and its buttons by that much)
		v.AddThemeConstantOverride("separation", Large ? 3 : 2);
		var assayHead = Print.Label("THE ASSAY", Print.Rye, 18, HorizontalAlignment.Center);
		// "assay": a chemist's analysis of what is in the bottle and what it does. A stop for the
		// keyboard, whose note says what every reading is (the mouse has each gauge's own)
		KeyboardAid.Explain(assayHead, "The assay: a chemist's reading of the mixture, what it does to whoever takes it and what a test would find in it.");
		KeyboardAid.Note(assayHead, assayHead.TooltipText + "\n" + string.Join("\n", Order.Select(o => Help.GetValueOrDefault(o.Key, ""))));
		v.AddChild(assayHead);
		v.AddChild(Print.Rule(2.5f, 1, 2));
		foreach (var (key, label) in Order)
		{
			var g = new Gauge(label) { Help = Help.GetValueOrDefault(key, "") };
			_gauges[key] = g;
			v.AddChild(g);
		}
		// the cost and the verdict keep one height whatever they say (a line; room for the longest
		// verdict), so the price and the book's buttons under them never move as the glass is poured
		_cost = Print.Label("", Print.FellIt, 14, wrap: false);
		_cost.CustomMinimumSize = new Vector2(0, Mathf.Ceil(Print.FellIt.GetHeight(LargePrint.Size(14))));
		v.AddChild(_cost);
		_verdict = Print.Body("", 14, justify: false);
		_verdict.CustomMinimumSize = new Vector2(0, VerdictHeight());
		v.AddChild(_verdict);
		v.AddChild(Print.Rule(1.4f, 0));
		_procs = new HFlowContainer();
		_procs.AddThemeConstantOverride("separation", 4);
		_procs.AddThemeConstantOverride("v_separation", 4);
		v.AddChild(_procs);
		if (!Large) v.AddChild(_actions);
		return v;
	}

	/// <summary>The longest thing the verdict says, measured at the width it is set in.</summary>
	private static float VerdictHeight()
	{
		var longest = "Perfectly safe and perfectly useless. The ward will say so. The spirit in it makes a slight habit: regulars grow fond of it, but none will come to crave it.";
		// the assay's measure: the drawer's width less the shelf and the glass
		var width = Large ? AssayWidth : 196f;
		var px = LargePrint.Size(14);
		return Mathf.Ceil(Print.FellIt.GetMultilineStringSize(longest, HorizontalAlignment.Left, width, px).Y + px * 0.6f);
	}

	/// <summary>The assay's measure at the larger sizes: the table's width less the shelf, the glass and the slips' margins.</summary>
	private static float AssayWidth => 1208f - 20f - ShelfWidth - (GlassWidth + 28f) - 36f - 8f;

	private HFlowContainer _procs = null!;

	private void BuildProcs(DeskModel d)
	{
		foreach (var c in _procs.GetChildren()) { _procs.RemoveChild(c); c.QueueFree(); }
		foreach (var (id, name) in d.Processes)
		{
			var b = Print.Button(name.ToUpperInvariant(), 11, solid: id == _process);
			// what the method does to the bottle, from the content's own description
			b.TooltipText = d.ProcessNotes.TryGetValue(id, out var note) && note.Length > 0 ? $"{name}: {note}" : name;
			var pid = id;
			b.Pressed += () => { _process = pid; Refresh(); };
			_procs.AddChild(b);
		}
	}

	private List<(string, double)> Recipe() => _order.Where(id => _recipe.GetValueOrDefault(id) > 0).Select(id => (id, _recipe[id])).ToList();

	/// <summary>The price button that had the keyboard before the book was redrawn (0: none).</summary>
	private int _focusPrice;

	private void Refresh(bool animateFrom = false)
	{
		var d = _game.Desk();
		var names = d.Ingredients.ToDictionary(i => i.Id, i => i);
		_glass.Set(Recipe().Select(r => (names.TryGetValue(r.Item1, out var n) ? n.Name : r.Item1, r.Item2, names.TryGetValue(r.Item1, out var m) ? m.Opacity : 0.5)).ToList());
		BuildShelf(d);
		BuildProcs(d);

		var p = _game.Preview(Recipe(), _process);
		// an impossible mixture can't be assayed: the gauges keep the last reading, faded
		foreach (var (key, _) in Order)
		{
			var g = _gauges[key];
			g.Modulate = new Color(1, 1, 1, p.Error == null ? 1f : 0.35f);
			if (p.Error != null) continue;
			var value = p.Properties.GetValueOrDefault(key);
			g.Set(value, Words(key, value, SpiritOnly(Recipe(), d)), animateFrom);
		}
		_cost.Text = p.Error == null ? $"Costs {EditionWriter.Money(p.UnitCostCents)} a bottle to make." : "";
		_verdict.Text = p.Error != null ? $"[b]Not yet.[/b] [i]{Print.Escape(Plain(p.Error))}[/i]" : Verdict(p.Properties);
		// a slight habit is a habit, but never a craving (the sim needs a habit of 1 for that): say both
		if (p.Error == null && p.Properties.GetValueOrDefault("habit") is > 0 and < 1)
			_verdict.Text += SpiritOnly(Recipe(), d)
				? " [i]The spirit in it makes a slight habit: regulars grow fond of it, but none will come to crave it.[/i]"
				: " [i]It makes a slight habit: regulars grow fond of it, but none will come to crave it.[/i]";

		// a narcotic in the glass ends the clean name: the warning that matters most to an honest shop
		if (p.Error == null && d.CleanMonths > 0
			&& Recipe().Any(r => r.Item2 > 0 && d.Ingredients.FirstOrDefault(i => i.Id == r.Item1)?.DrugClass is "opiate" or "cocaine"))
			_verdict.Text += $" [b]Entering this ends the clean name ({d.CleanMonths} month{(d.CleanMonths == 1 ? "" : "s")}):[/b] [i]the careful households will not have a narcotic in the house, and the families your regulars send will stop coming.[/i]";

		foreach (var c in _actions.GetChildren()) { _actions.RemoveChild(c); c.QueueFree(); }
		// one page in the book for each remedy, and a blank page for a new one
		var deskNow = _game.Desk();
		if (deskNow.Formulas.Count > 1)
		{
			var tabs = new HFlowContainer();
			tabs.AddThemeConstantOverride("h_separation", 4);
			tabs.AddThemeConstantOverride("v_separation", 4);
			foreach (var g in deskNow.Formulas)
			{
				var t = Print.Button(g.Name.ToUpperInvariant(), 10, solid: g.Id == _editing);
				t.TooltipText = $"Open the book at {g.Name}: its recipe, price and label.";
				var row = g;
				t.Pressed += () => { Load(row); _note = null; Refresh(); };
				tabs.AddChild(t);
			}
			_actions.AddChild(tabs);
		}
		var nameEdit = new LineEdit { Text = _name, SelectAllOnFocus = true, PlaceholderText = "Name your remedy", TooltipText = "The name on the label and in the Gazette. Choose with care: it cannot be changed once entered." };
		nameEdit.AddThemeFontOverride("font", Print.Fell);
		// (a text field is not a label: it is set at the text size here)
		nameEdit.AddThemeFontSizeOverride("font_size", LargePrint.Size(15));
		nameEdit.AddThemeColorOverride("font_color", Print.Ink);
		nameEdit.AddThemeStyleboxOverride("normal", Print.Box(Print.Paper, Print.Ink, 1, 5));
		// a field being typed in is ruled heavily, with a caret that shows
		var typing = Print.Box(Print.Paper, Print.Ink, 4, 5);
		typing.ExpandMarginLeft = typing.ExpandMarginRight = typing.ExpandMarginTop = typing.ExpandMarginBottom = 2;
		nameEdit.AddThemeStyleboxOverride("focus", typing);
		nameEdit.AddThemeColorOverride("caret_color", Print.Ink);
		nameEdit.AddThemeConstantOverride("caret_width", 2);
		nameEdit.CaretBlink = true;
		nameEdit.TextChanged += t => _name = t;
		var editing = d.Formulas.FirstOrDefault(f => f.Id == _editing);
		// (a remedy on the shelf keeps its name: the field is not shown, and not left behind either)
		if (editing == null) _actions.AddChild(nameEdit);
		else nameEdit.QueueFree();
		var shown = editing?.PriceCents ?? _price;
		// say whose price the buttons change: the remedy on the shelf, or the one being entered
		_actions.AddChild(Print.Label(editing != null ? $"{editing.Name}, on the shelf at:" : "The new remedy, to sell at:", Print.Fell, 15));
		var priceRow = new HBoxContainer();
		priceRow.AddThemeConstantOverride("separation", 6);
		var priceFig = Print.Label(EditionWriter.Money(shown), Print.Rye, 18, HorizontalAlignment.Center, wrap: false);
		priceFig.CustomMinimumSize = new Vector2(70, 0);
		foreach (var step in new[] { -5, 5 })
		{
			var b = Print.Button(step > 0 ? $"+{step}c" : $"{step}c", 12);
			b.CustomMinimumSize = new Vector2(52, 28);
			b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			b.TooltipText = editing != null ? $"Changes the price of {editing.Name} on the shelf, from this month." : "Changes the price the new remedy will be entered at.";
			var s = step;
			b.Pressed += () => StepPrice(s, keepFocus: true);
			if (step > 0) priceRow.AddChild(priceFig);
			priceRow.AddChild(b);
			if (_focusPrice == step)
			{
				_focusPrice = 0;
				Callable.From(() => { if (IsInstanceValid(b) && b.IsInsideTree()) b.GrabFocus(); }).CallDeferred();
			}
		}
		_actions.AddChild(priceRow);
		// what the price did last month, so the control is not pressed blind
		if (editing != null && !_game.Facts.FirstEdition)
		{
			var away = _game.Facts.TurnedAwayByPrice;
			var then = _game.Facts.Products.FirstOrDefault(x => x.Id == editing.Id)?.PriceCents;
			var when = then is long c && _game.Facts.Products.Count == 1 ? $"At {EditionWriter.Money(c)} last month" : "Last month";
			// a remedy entered this month was not on the shelf last month: nobody has been asked its price
			_actions.AddChild(Print.Label(then == null ? "Entered this month: nobody has been asked its price yet."
				: away > 0 ? $"{when}, {EditionWriter.Words(away)} asked the price and went away."
				: $"{when}, nobody went away over the price.", Print.FellIt, 14));
		}
		// the glass is not the book: say so where the buttons are, while it differs
		KeepDraft(d);
		// (a line of its own that is always kept, so the buttons under it never move as the glass is poured)
		if (editing != null)
		{
			var unentered = Print.Label(_draft != null ? "The glass is not yet entered." : "", Print.FellIt, 14, wrap: false);
			unentered.CustomMinimumSize = new Vector2(0, Mathf.Ceil(Print.FellIt.GetHeight(LargePrint.Size(14))));
			_actions.AddChild(unentered);
		}
		if (editing != null)
		{
			var re = Print.Button(editing.Name.Length > 18 ? "CHANGE THIS RECIPE" : $"CHANGE THE RECIPE OF {editing.Name.ToUpperInvariant()}", 13, solid: true, sound: "lever");
			re.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			re.TooltipText = $"Change what goes in the bottle of {editing.Name}. The label stays the same; stock already brewed is unaffected.";
			re.Disabled = p.Error != null;
			re.Pressed += () => { _note = _game.Reformulate(editing.Id, Recipe(), _process) ?? "Reformulated. The next batch will be the new recipe; the customers will not be told."; Refresh(); Changed?.Invoke(); };
			_actions.AddChild(re);
			var fresh = Print.Button("ENTER IT AS A NEW REMEDY", 12);
			fresh.TooltipText = "Enters this recipe as a second remedy, with its own name, price and label. The one on the shelf is left as it is.";
			fresh.Pressed += () => { _editing = null; _name = "A New Remedy"; _price = editing.PriceCents; Refresh(); };
			_actions.AddChild(fresh);
		}
		else
		{
			var create = Print.Button("ENTER IT IN THE BOOK", 15, solid: true, sound: "lever");
			create.Disabled = p.Error != null;
			create.Pressed += () =>
			{
				var err = _game.CreateFormula(_name, Recipe(), _process, _price);
				_note = err ?? $"“{_name}” is entered in the book.";
				if (err == null) _editing = _game.Desk().Formulas.LastOrDefault()?.Id;
				Refresh();
				Changed?.Invoke();
			};
			_actions.AddChild(create);
		}
		var empty = Print.Button("EMPTY THE GLASS", 11, sound: "slip");
		empty.Pressed += () => { _recipe.Clear(); _order.Clear(); Refresh(); };
		_actions.AddChild(empty);
		if (_note != null) _actions.AddChild(Print.Body($"[i]{Print.Escape(_note)}[/i]", 13, justify: false));
	}

	private static string Short(string name) => (name.Length > 22 ? name[..20].TrimEnd() + "…" : name).ToUpperInvariant();

	/// <summary>What each reading means, in the words a druggist would use.</summary>
	/// <summary>True when what habit the glass has comes from spirits alone.</summary>
	private static bool SpiritOnly(List<(string, double)> recipe, DeskModel d)
	{
		var cls = recipe.Select(r => d.Ingredients.FirstOrDefault(i => i.Id == r.Item1)?.DrugClass ?? "").ToList();
		return cls.Contains("alcohol") && !cls.Any(c => c is "opiate" or "cocaine");
	}

	public static string Words(string key, double v, bool spiritOnly = false) => key switch
	{
		"kick" => v < 2 ? "does nothing" : v < 5 ? "you feel it" : v < 9 ? "a warm wallop" : "knocks them flat",
		"calm" => v < 2 ? "no comfort" : v < 6 ? "soothing" : v < 11 ? "they sleep" : "they sleep very soundly",
		// any habit at all can make a regular crave the bottle in time: "none" only for none
		"habit" => v <= 0.001 ? "none" : v < 1 ? (spiritOnly ? "slight (the spirit); never a craving" : "slight; never a craving") : v < 3 ? "they may come back" : v < 6 ? "most will come back" : "hard to give up",
		// danger climbs in steps a reader can feel, so a doubled dose never reads the same
		"acuteToxicity" => v < 0.8 ? "harmless" : v < 1.6 ? "a risk to infants" : v < 2.8 ? "a risk to the frail"
			: v < 4.5 ? "dangerous to anyone weak" : v < 7 ? "fatal in a large dose" : v < 11 ? "fatal in an ordinary dose" : "a spoonful may kill",
		"bitterness" => v < 1 ? "sweet" : v < 3 ? "medicinal" : v < 6 ? "bitter" : "undrinkable",
		"accumulation" => v < 0.3 ? "passes through" : v < 1.5 ? "slowly" : "in the body",
		"detectability" => v < 2 ? "would not find it" : v < 5 ? "might find it" : "would find it",
		_ => "",
	};

	private static string Verdict(Dictionary<string, double> p)
	{
		var habit = p.GetValueOrDefault("habit");
		var danger = p.GetValueOrDefault("acuteToxicity");
		var kick = p.GetValueOrDefault("kick");
		if (danger >= 4) return "[i]It will sell. Some of the customers may not be back to buy it again.[/i]";
		if (habit >= 6) return "[i]Most who start on this bottle will find it hard to stop, whether they like it or not.[/i]";
		if (kick < 2) return "[i]Perfectly safe and perfectly useless. The ward will say so.[/i]";
		if (habit >= 3) return "[i]A good, steady seller. The regulars will grow fond of it.[/i]";
		return "[i]An honest mixture, by the standards of the trade.[/i]";
	}

	/// <summary>An engraved gauge: a bar that slides to its reading, and the reading in words.</summary>
	private sealed partial class Gauge : VBoxContainer
	{
		private readonly ColorRect _bar = new() { Color = Print.Ink, CustomMinimumSize = new Vector2(2, 9) };
		private readonly Label _words;
		private readonly Label _value;
		private Tween? _t;
		// the bar is longer when the assay has the width of the table
		private static float Track => Large ? AssayWidth - 76f : 190f;
		public string Help = "";

		public Gauge(string label)
		{
			AddThemeConstantOverride("separation", 0);
			// on the table's width the reading stands at the end of its bar, not across the slip from it
			if (Large)
			{
				SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
				CustomMinimumSize = new Vector2(Track + 70, 0);
			}
			var top = new HBoxContainer();
			top.AddChild(Print.Label(label, Print.Rye, 13, wrap: false));
			_words = Print.Label("", Print.FellIt, 13, HorizontalAlignment.Right, wrap: false);
			_words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			top.AddChild(_words);
			AddChild(top);
			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 6);
			var track = new Control { CustomMinimumSize = new Vector2(Track, 9) };
			track.AddChild(new ColorRect { Color = new Color(Print.Ink, 0.12f), Size = new Vector2(Track, 9) });
			var frame = new Panel { Size = new Vector2(Track, 9), MouseFilter = MouseFilterEnum.Ignore };
			frame.AddThemeStyleboxOverride("panel", Print.Box(new Color(0, 0, 0, 0), new Color(Print.Ink, 0.7f), 1, 0));
			track.AddChild(frame);
			track.AddChild(_bar);
			row.AddChild(track);
			_value = Print.Label("", Print.Fell, 12, wrap: false);
			row.AddChild(_value);
			AddChild(row);
		}

		public void Set(double value, string words, bool fromZero)
		{
			var target = (float)Math.Clamp(value / 15.0, 0, 1) * Track;
			if (fromZero) _bar.Size = new Vector2(2, 9);
			_t?.Kill();
			_t = CreateTween();
			_t.TweenProperty(_bar, "size:x", Math.Max(2, target), 0.35f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			if (_words.Text != words && !fromZero) Anim.Punch(_words, 1.12f);
			_words.Text = words;
			// the figure is the chemist's pencil note, not print: on hover only
			_value.Text = "";
			TooltipText = (Help.Length > 0 ? Help + "\n" : "") + $"The chemist's figure: {value:0.0} on a scale of 15.";
			MouseFilter = MouseFilterEnum.Pass;
		}
	}

	/// <summary>The sim's refusals, in the bench's own words.</summary>
	private static string Plain(string err)
	{
		var m = System.Text.RegularExpressions.Regex.Match(err, @"volume ([\d.]+) oz exceeds bottle capacity ([\d.]+)");
		if (m.Success) return $"That is {m.Groups[1].Value} oz, and the bottle holds {m.Groups[2].Value}. It is running over the lip: take some back.";
		return err.Length > 0 ? char.ToUpperInvariant(err[0]) + err[1..] : err;
	}
}
