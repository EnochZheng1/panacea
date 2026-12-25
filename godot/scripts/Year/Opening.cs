using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The second card: whose shop it is. It's the shop itself, before anybody has come, in the dark, with the snow outside; and on the counter, what's
/// owed on it. Nobody should leave this page without knowing the sum, the day, and what happens otherwise.
/// </summary>
public partial class Opening : Control
{
	private readonly YearMain _main;
	private readonly Shop _set;
	private readonly OpeningLetters _letters;
	private readonly Control _words = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _band = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly HBoxContainer _ways = Kit.Row(8);
	private readonly Puppet _creditor;
	private readonly Button _go;
	private readonly LineEdit _name;
	private double _t, _nextLook = 1.5;

	/// <summary>How long the board, the lamp and the flats take, over the back room, if nobody hurries them: and then there's the strip, let down.</summary>
	public const float Takes = 1.45f;

	private static string Sign(string name) => T("DR. {dr}").Replace("{dr}", string.IsNullOrWhiteSpace(name) ? "" : Game.Clean(name)).ToUpperInvariant().Trim();

	public Opening(YearMain main, Action<string, int> signed, Action back)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);

		// ---- the shop: there's stock on the shelf, and nobody in it, and nothing on the window yet
		_set = new Shop();
		AddChild(_set);
		_set.Vacant();
		Night();
		var was = Print.Descendants<Lettering>(_set).First();
		_letters = new OpeningLetters(T("the Green Bottle"), Print.Paper) { Position = was.Position };
		_set.Plane(Depth.Street).AddChild(new OpeningPainter(_letters));
		was.GetParent().AddChild(_letters);

		// ---- what there is to know
		AddChild(_band);
		AddChild(_words);
		_band.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1280, 56));
		_band.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 53, 1280, 3));
		_band.AddChild(Kit.At(Kit.Wood("1885", 34, wrap: false), 26, 4, 110, 44));
		_band.AddChild(Kit.At(Kit.Italic(T("Mulberry street, New-York. The second of January, and snowing."), 20, wrap: false), 132, 14, 600, 30));
		_ways.Alignment = BoxContainer.AlignmentMode.End;

		var law = Kit.Column(6);
		law.AddChild(Kit.Wood(T("The shop is yours."), 27));
		law.AddChild(Kit.Roman(T("There is no law about what goes in a bottle, or about what you may say of it. Whatever you print is kept."), 21));
		var slip = Kit.Slip(law, 3, 18, Kit.White);
		_words.AddChild(Kit.At(slip, 446, 232, 488));

		// ---- what's owed: it's lying on the counter, with his face on it
		var note = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		note.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 5, 0));
		_words.AddChild(Kit.At(note, 26, 572, 610, 206));
		var frame = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		note.AddChild(Kit.At(frame, 12, 12, 142, 182));
		frame.AddChild(new Ruled { Size = new Vector2(142, 182) });
		_creditor = new Puppet("wc_oldman", 486, new Vector2(74, 496)) { Halo = 3 };
		frame.AddChild(_creditor);
		frame.AddChild(new Frame { Size = new Vector2(142, 182) });
		var owed = Kit.Column(3);
		owed.Alignment = BoxContainer.AlignmentMode.Center;
		owed.AddChild(Kit.Wood(T("$150, by Christmas Eve"), 33));
		owed.AddChild(Kit.Roman(T("You owe it to a Mr. Amos Tuttle."), 23));
		owed.AddChild(Kit.Roman(T("You have $25."), 23));
		owed.AddChild(Print.Rule(1.6f, 0));
		owed.AddChild(Kit.Wood(T("If it isn’t there, he takes the shop."), 23));
		note.AddChild(Kit.At(owed, 172, 10, 420, 186));

		// ---- and whose it is
		var ask = Kit.Column(9);
		ask.AddChild(Kit.Italic(T("What name shall the sign painter put up?"), 23, color: Print.Paper));
		var line = Kit.Row(12);
		var dr = Kit.Wood(T("DR."), 34, color: Print.Paper, wrap: false);
		dr.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		line.AddChild(dr);
		_name = new LineEdit { Text = T("Merriweather"), MaxLength = 16, CustomMinimumSize = new Vector2(330, 58), SelectAllOnFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_name.AddThemeFontOverride("font", Print.Rye);
		_name.AddThemeFontSizeOverride("font_size", 30);
		_name.AddThemeColorOverride("font_color", Print.Ink);
		_name.AddThemeColorOverride("font_selected_color", Print.Paper);
		_name.AddThemeColorOverride("selection_color", Print.Ink);
		_name.AddThemeColorOverride("caret_color", Print.Ink);
		_name.AddThemeStyleboxOverride("normal", Print.Box(Kit.White, Print.Ink, 3, 10));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 5;
		_name.AddThemeStyleboxOverride("focus", ring);
		line.AddChild(_name);
		ask.AddChild(line);
		_go = Kit.Lever(T("HANG OUT THE SIGN ☞"), 560, 76, () => Hang(signed, 1885), 28);
		ask.AddChild(_go);
		_words.AddChild(Kit.At(ask, 676, 580, 566));

		var late = Print.Button(T("BEGIN IN A LATER YEAR"), 14);
		late.Pressed += () => main.ShowCard(new LaterYear(main, year => Hang(signed, year)));
		_ways.AddChild(late);
		var leave = Print.Button(T("BACK TO THE TITLE PAGE"), 14);
		leave.Pressed += () => Away(back);
		_ways.AddChild(leave);
		foreach (var b in new[] { late, leave }) b.CustomMinimumSize = new Vector2(0, 32);
		_words.AddChild(Kit.At(_ways, 760, 10, 500, 32));

		_name.TextSubmitted += _ => Hang(signed, 1885);
		_name.TextChanged += t => _letters.Say(Sign(t));
		_letters.Say(Sign(_name.Text));
		YearMain.Start(_name);

		// ---- it's all there to be read, and pressed, from the first; it only comes to rest in the first second
		if (Motion.Now == Motion.Level.None) { Till(null); return; }
		var c = Cues.On(this);
		c.Idle = true;
		Lands(c, 0.34f, slip, new Vector2(0, -16), -1.2f);
		Lands(c, 0.5f, note, new Vector2(-60, 60), -3);
		Till(c);
		c.Go();
	}

	/// <summary>A paper is put down.</summary>
	private static void Lands(Cues c, float t, Control paper, Vector2 from, float askew)
	{
		var home = paper.Position;
		paper.Position = home + from;
		paper.RotationDegrees = askew;
		c.Over(t, 0.2f, f => { if (!IsInstanceValid(paper)) return; paper.Position = home + from * (1 - f); paper.RotationDegrees = askew * (1 - f); }, Ease.Back);
		c.Sound(t + 0.04f, "paper_lands", -3);
	}

	/// <summary>The twenty-five dollars goes in the till, and the flag on it says so.</summary>
	private void Till(Cues? c)
	{
		if (c != null) { _set.Coins(c, 0.8f, 2500, true); return; }
		var now = Cues.On(_set);
		_set.Coins(now, 0, 2500, true);
		now.Go();
	}

	/// <summary>There's the stove, the fire under the still, and what comes in from the lamp in the street.</summary>
	private void Night()
	{
		_set.Lamps(0.62f, new Vector4(330, 180, 330, 0.7f), new Vector4(944, 138, 620, 0), new Vector4(1224, 398, 300, 0.85f), new Vector4(20, 520, 210, 0.7f), new Vector4(690, 330, 340, 0.4f));
		_set.Paper = new Color("efe6d2");
		_set.Street!.Dark(0.56f, true);
		foreach (var flame in _set.Plane(Depth.Dark).GetChildren()) foreach (var f in flame.GetChildren().OfType<Control>()) f.Visible = false;
	}

	// ---------- hanging out the sign ----------

	/// <summary>
	/// It's his. The game has begun, and the back room is there behind this; what's seen meanwhile is the board coming down on its chains, and the lamp
	/// being lit. A key or a click has it over with.
	/// </summary>
	private void Hang(Action<string, int> signed, int year)
	{
		var name = _name.Text;
		if (Motion.S(1) <= 0) { signed(name, year); return; }
		var main = _main;
		var over = Off();
		signed(name, year);
		main.AddChild(over);
		// the strip's let down when this goes up, and not behind it
		var strip = main.Strip;
		if (strip.Visible) { Cues.FinishAll(); main.MoveChild(over, strip.GetIndex()); strip.Position = new Vector2(0, -StripView.High - 6); }
		Control? hand = null;
		_letters.Say(Sign(main.G.Doctor)); _letters.Finish();
		var board = new OpeningBoard(Sign(main.G.Doctor), T("the Green Bottle")) { Down = 0 };
		over.AddChild(board);
		var c = Cues.On(over);
		// (whatever has the keyboard in there has it again when it can be seen)
		c.At(0.02f, () => { hand = over.GetViewport().GuiGetFocusOwner(); hand?.ReleaseFocus(); });
		// the papers are swept off
		c.Over(0, 0.24f, f => { if (IsInstanceValid(_words)) { _words.Position = new Vector2(0, 600 * f); } }, Ease.In);
		_ways.Visible = false;
		c.Sound(0.1f, "match");
		c.Over(0.1f, 0.34f, f => board.Down = f, Ease.Drop);
		c.Sound(0.33f, "board");
		c.At(0.35f, () => { if (Motion.Now == Motion.Level.All) { board.Swing(); _set.Knock(4); } });
		// it's lit, it gutters, and it's lit
		c.At(0.46f, () => Lamp(0.7f)).At(0.52f, () => Lamp(0.15f)).At(0.6f, () => Lamp(1));
		c.Sound(1.04f, "flats");
		c.At(1.16f, () => { if (strip.Visible) strip.Hang(main.G.StripNow()); });
		c.Over(1.06f, Takes - 1.06f, f => { Apart(f); board.Position = new Vector2(640, -40 - 330 * f); _band.Position = new Vector2(0, -60 * f); }, Ease.Both);
		c.At(Takes, () => { if (hand != null && IsInstanceValid(hand) && hand.IsVisibleInTree() && over.GetViewport().GuiGetFocusOwner() == null) hand.GrabFocus(); over.QueueFree(); });
		c.Go();
	}

	private void Lamp(float f)
	{
		_set.Lamps(Mathf.Lerp(0.62f, 0.24f, f), new Vector4(330, 180, 330, 0.7f), new Vector4(944, 138, 1060, f), new Vector4(1224, 398, 300, 0.85f), new Vector4(20, 520, 210, 0.7f));
		_set.Paper = new Color("efe6d2").Lerp(new Color("f8efd9"), f);
	}

	/// <summary>The set, and what's written over it, off the page that's going, to be moved about before the one that's come.</summary>
	private Control Off()
	{
		var over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		foreach (var part in new Control[] { _set, _band, _words })
		{
			RemoveChild(part);
			over.AddChild(part);
		}
		foreach (var b in Print.Descendants<Control>(_words).Where(b => b is Button or LineEdit)) { b.FocusMode = FocusModeEnum.None; b.MouseFilter = MouseFilterEnum.Ignore; }
		return over;
	}

	/// <summary>The wall goes one way, and the counter the other.</summary>
	private void Apart(float f)
	{
		if (!IsInstanceValid(_set)) return;
		_set.ProcessMode = ProcessModeEnum.Disabled;
		for (var i = 0; i < 7; i++)
		{
			var d = (Depth)i;
			_set.Plane(d).Position = d is Depth.Counter ? new Vector2(0, 420 * f) : d is Depth.Room ? new Vector2(-1420 * f, 0) : new Vector2(-1330 * f, 0);
		}
	}

	/// <summary>Back to the title: its flats slide in over the shop.</summary>
	private void Away(Action back)
	{
		if (Motion.Now != Motion.Level.All) { back(); return; }
		var page = GetParent();
		var under = Off();
		_words.Visible = _band.Visible = false;
		back();
		_main.AddChild(under);
		_main.MoveChild(under, page.GetIndex());
		var c = Cues.On(under);
		c.Idle = true;
		c.At(0.42f, under.QueueFree).Go();
	}

	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None) return;
		_t += delta;
		if (_t < _nextLook) return;
		// he looks at the sum, and at you
		_nextLook = _t + GD.RandRange(1.6, 3.4);
		_creditor.Look(GD.Randf() < 0.55f ? new Vector2(1, -0.1f) : Vector2.Zero);
	}

	// ---------- small things ----------

	/// <summary>What a portrait is engraved on.</summary>
	private sealed partial class Ruled : Prop
	{
		public override void _Draw()
		{
			DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
			for (var y = 3f; y < Size.Y; y += 4.6f) DrawLine(new Vector2(0, y), new Vector2(Size.X, y - 9), new Color(Print.Ink, 0.5f), 1.3f, true);
		}
	}

	private sealed partial class Frame : Prop
	{
		public override void _Draw() { DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), Print.Ink, false, 3); }
	}
}

/// <summary>For whoever has been through the early years already, or wants to see a later one.</summary>
public partial class LaterYear : Control
{
	public LaterYear(YearMain main, Action<int> begin)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(620, 0);
		v.AddChild(Kit.Wood(T("A later year"), 30, HorizontalAlignment.Center));
		v.AddChild(Kit.Roman(T("The game begins in 1885, and it’s best from there: the people remember. If you begin later, somebody else will have had the shop until then. He was kinder than most."), 21, HorizontalAlignment.Center));
		foreach (var (year, title, note) in new[] { (1886, "1886", T("The round. What goes out through other people’s doors.")), (1887, "1887", T("The post. What people write, and what the rack sends them.")), (1906, T("1888, and on to the end"), T("The ledger, the magazine, and the label.")) })
		{
			var b = Kit.Choice(title, note, 620, 78, () => { main.CloseCard(); begin(year); }, titleSize: 22);
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			v.AddChild(b);
		}
		var no = Print.Button(T("BEGIN AT THE BEGINNING"), 16);
		no.CustomMinimumSize = new Vector2(0, 44);
		no.Pressed += main.CloseCard;
		v.AddChild(no);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 28));
		AddChild(c);
		YearMain.Start(no);
	}
}
