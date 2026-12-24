using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Panacea;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// 1885: the first chapter of the redesigned game, in a scene of its own. One screen at a time:
/// the back room, the counter, the copy desk, the press, the page, and at the end of the year the
/// article. The rules are all in Panacea.Slice; this shows them. It keeps its own save.
/// </summary>
public partial class YearMain : Control
{
	private static string _path = "user://year-1885.save";
	private Game? _g;
	private Control _screen = null!;
	private Control _over = null!;
	private bool _dev;
	private string _seed = "";
	private int _saved = -1;

	public Game G => _g!;
	/// <summary>The figures (odds, reach, the talk) printed on the choices, for those who like them.</summary>
	public static bool Figures;

	/// <summary>The line the title page prints under 1885, if a year is on the books.</summary>
	public static string? SavedLine()
	{
		var g = Read();
		return g == null || Done(g) ? null : g.S.Phase == Phase.Closed ? $"Dr. {g.Doctor} · 1886 is waiting · {Game.Money(g.S.Cash)}" : $"Dr. {g.Doctor} · {g.When} · {Game.Money(g.S.Cash)}";
	}

	/// <summary>Nothing further has been written: the second year is over.</summary>
	private static bool Done(Game g) => g.S.Phase == Phase.Closed && g.Year > 1887;

	private static Game? Read()
	{
		if (!FileAccess.FileExists(_path)) return null;
		using var f = FileAccess.Open(_path, FileAccess.ModeFlags.Read);
		return f == null ? null : Game.Load(f.GetAsText());
	}

	public static void Profile(string name) => _path = $"user://year-1885-{name}.save";

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.Attach(GetTree());
		KeyboardAid.Attach(GetTree());
		GetTree().AutoAcceptQuit = false;
		if (GetNodeOrNull<Sfx>("Sfx") == null) AddChild(new Sfx { Name = "Sfx" });
		Sfx.Loop("room", -18f, 1.5f);
		var args = OS.GetCmdlineUserArgs();
		string Arg(string name, string or) { for (var i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1]; return or; }
		if (Arg("--profile", "") is { Length: > 0 } profile && profile.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'))
		{
			Profile(profile);
			Settings.PathName = $"user://settings-{profile}.cfg";
		}
		_dev = args.Contains("--year-seed") || args.Contains("--year-play");
		if (Array.IndexOf(LargePrint.Names, Arg("--textsize", "").ToUpperInvariant()) is >= 0 and var level) LargePrint.SetLevel(level);
		else if (!_dev) Settings.Load();
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_screen = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_screen);
		_over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_over);
		_seed = Arg("--year-seed", "");
		if (Arg("--year-play", "") is { Length: > 0 } kind)
		{
			// dev: a scripted proprietor plays up to a month and a point in it (--year-at 7:desk)
			var at = Arg("--year-at", "1:counter").Split(':');
			var stop = false;
			var month = int.Parse(at[0]);
			var phase = Enum.Parse<Phase>(at[1], true);
			var want = at.Length > 2 ? at[2] : "";
			string? held = null;
			var end = Players.Play(kind, _seed.Length > 0 ? _seed : "dev", g =>
			{
				if (stop || g.S.Month < month || g.S.Phase != phase || want.Length > 0 && g.Scene?.Id != want) return;
				stop = true;
				held = g.Save();
			}, on: month > Game.LastMonth, to: month > Game.Last87 ? 1906 : month > Game.Last86 ? 1887 : 1886);
			_g = held != null ? Game.Load(held) : phase == Phase.Closed ? Game.Load(end.Save()) : null;
		}
		else if (!_dev) _g = Read();
		if (int.TryParse(Arg("--driver", ""), out var port))
		{
			Engine.MaxFps = 20;
			Driver.Start(this, port, StateOf);
		}
		if (_g == null || Done(_g) && !_dev) ShowOpening(); else Show();
	}

	/// <summary>The game as the player sees it, for the driver.</summary>
	private JsonObject StateOf() => _g == null ? new JsonObject { ["screen"] = "opening" } : new JsonObject
	{
		["screen"] = _g.S.Phase.ToString().ToLowerInvariant(), ["month"] = _g.S.Month, ["cash"] = _g.S.Cash, ["debt"] = _g.S.Debt,
		["at"] = _g.S.At, ["waiting"] = _g.Waiting.Count(), ["notices"] = _g.S.Ads.Count, ["visiting"] = _g.S.Visiting, ["still"] = $"{_g.Committed}/{_g.Capacity}", ["putby"] = _g.S.PutBy,
	};

	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest) { Save(); GetTree().Quit(); }
	}

	public void Save()
	{
		if (_dev || _g == null || _saved == _g.Actions) return;
		var tmp = _path + ".tmp";
		using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
		{
			if (f == null) return;
			f.StoreString(_g.Save());
		}
		DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(tmp), ProjectSettings.GlobalizePath(_path));
		_saved = _g.Actions;
	}

	// ---------- the screens ----------

	private void Set(Control c)
	{
		Kit.Clear(_screen);
		c.SetAnchorsPreset(LayoutPreset.FullRect);
		_screen.AddChild(c);
	}

	/// <summary>Shows whatever the game is waiting for.</summary>
	public void Show()
	{
		Save();
		LabelledCut.Remedy = G.S.Remedies[0].Name;
		LabelledCut.PriceCents = 50;
		Set(G.S.Phase switch
		{
			Phase.Mix => new BackRoom(this, "panacea", () => { G.Open(); Show(); }),
			Phase.Counter => new CounterScreen(this),
			Phase.Round => G.S.Visiting != null ? new CounterScreen(this) : new RoundScreen(this),
			Phase.Desk => new CopyDesk(this),
			Phase.Paper => new FrontPage(this),
			Phase.Post => new PostScreen(this),
			Phase.Years => new LedgerScreen(this),
			Phase.Expose => new MagazineScreen(this),
			Phase.Label => new LabelScreen(this),
			Phase.Reader => new CounterScreen(this),
			_ when G.Year > 1887 => new EndScreen(this),
			_ when G.Year == 1887 => new PostDecember(this),
			_ => G.Year > 1885 ? new DecemberScreen(this) : new ReckoningScreen(this),
		});
	}

	/// <summary>A year with somebody in it: the counter, for as long as they're at it.</summary>
	public void Visit() => Set(new CounterScreen(this));

	public DeskDraft? Desk;
	/// <summary>The door last looked at on the map.</summary>
	public string? Door;
	public void ShowBackRoom(string remedy) => Set(new BackRoom(this, remedy, Show));

	/// <summary>The shop goes on into the next year.</summary>
	public void NextYear()
	{
		if (!G.NextYear()) return;
		Desk = null;
		Door = null;
		Show();
	}

	private void ShowOpening() => Set(new Opening((name, late) =>
	{
		var seed = _seed.Length > 0 ? _seed : Guid.NewGuid().ToString("N")[..10];
		Desk = null;
		Door = null;
		// 1886 needs an 1885 behind it: somebody kinder than most has had the shop, and here is what was written about him
		string? held = null;
		if (late) Players.Play("kind", seed, g => { if (g.S.Phase == Phase.Reckoning) held ??= g.Save(); }, doctor: name);
		_g = held != null ? Game.Load(held)! : new Game(seed, name);
		_saved = -1;
		Show();
	}, Leave));

	/// <summary>Prints the page: the presses run a moment, and then the paper is there.</summary>
	public void Press(Copy? copy)
	{
		if (!G.Press(copy)) return;
		Save();
		Set(new PressRoom(G.PaperDate, Show));
	}

	public void Again()
	{
		_g = null;
		if (!_dev && FileAccess.FileExists(_path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(_path));
		ShowOpening();
	}

	/// <summary>Back to the title page of the game as it stands.</summary>
	public void Leave()
	{
		Save();
		GetTree().AutoAcceptQuit = true;
		GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
	}

	public bool HasCard => _over.GetChildCount() > 0;

	public void ShowCard(Control card)
	{
		Kit.Clear(_over);
		var veil = new ColorRect { Color = new Color(Print.Table, 0.82f), AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Stop };
		_over.AddChild(veil);
		card.SetAnchorsPreset(LayoutPreset.FullRect);
		_over.AddChild(card);
		Sfx.Play("slip", -4f);
	}

	public void CloseCard()
	{
		Kit.Clear(_over);
		Callable.From(() => Print.Focusables(_screen).FirstOrDefault()?.GrabFocus()).CallDeferred();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!e.IsActionPressed("ui_cancel") || _g == null) return;
		GetViewport().SetInputAsHandled();
		if (HasCard) CloseCard(); else ShowCard(new YearMenu(this));
	}

	/// <summary>The strip along the top of most screens: the menu, the book, and what day it is.</summary>
	public Control TopLine(string right, bool dark = false)
	{
		var ink = dark ? Print.Paper : Print.Ink;
		var row = Kit.Row(10);
		row.SetAnchorsPreset(LayoutPreset.TopWide);
		row.OffsetLeft = 24; row.OffsetRight = -30; row.OffsetTop = 16;
		Button Small(string text, Action pressed)
		{
			var b = Print.Button(text, 14);
			b.CustomMinimumSize = new Vector2(0, 32);
			b.Pressed += pressed;
			return b;
		}
		row.AddChild(Small("☰", () => ShowCard(new YearMenu(this))));
		row.AddChild(Small("THE BOOK", () => ShowCard(new BookCard(this))));
		var gap = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		row.AddChild(gap);
		var day = Kit.Wood(right, 23, HorizontalAlignment.Right, ink, wrap: false);
		row.AddChild(day);
		return row;
	}

	/// <summary>Gives the keyboard its place once the screen is laid out.</summary>
	public static void Start(Control c) => Callable.From(() => { if (GodotObject.IsInstanceValid(c) && c.IsInsideTree()) c.GrabFocus(); }).CallDeferred();
}

/// <summary>The first card: whose shop it is.</summary>
public partial class Opening : Control
{
	public Opening(Action<string, bool> signed, Action back)
	{
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.Figure("wc_proprietor", 610, new Vector2(292, 770)));
		AddChild(new ColorRect { Color = Print.Ink, AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1, OffsetTop = -34 });
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood("1885", 74));
		v.AddChild(Kit.Italic("Mulberry street, New-York. The second of January, and snowing.", 23));
		v.AddChild(Kit.Roman("The shop comes with a copper still, a stove, and a shelf of green bottles. You have $25. You owe $150, to a Mr. Amos Tuttle, who will come for it on Christmas Eve.", 23));
		v.AddChild(Kit.Roman("There is no law about what goes in a bottle, or about what you may say of it. Whatever you print is kept.", 23));
		v.AddChild(Kit.Italic("What name shall the sign painter put up?", 21));
		var line = Kit.Row(12);
		line.AddChild(Kit.Wood("DR.", 34, wrap: false));
		var name = new LineEdit { Text = "Merriweather", MaxLength = 16, CustomMinimumSize = new Vector2(330, 54), SelectAllOnFocus = true };
		name.AddThemeFontOverride("font", Print.Rye);
		name.AddThemeFontSizeOverride("font_size", 30);
		name.AddThemeColorOverride("font_color", Print.Ink);
		name.AddThemeColorOverride("font_selected_color", Print.Paper);
		name.AddThemeColorOverride("selection_color", Print.Ink);
		name.AddThemeColorOverride("caret_color", Print.Ink);
		name.AddThemeStyleboxOverride("normal", Print.Box(Kit.White, Print.Ink, 3, 10));
		name.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 10));
		line.AddChild(name);
		v.AddChild(line);
		var go = Kit.Lever("HANG OUT THE SIGN ☞", 430, 62, () => signed(name.Text, false));
		go.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		v.AddChild(go);
		name.TextSubmitted += t => signed(t, false);
		var late = Print.Button("BEGIN AT 1886, WITH SOMEBODY ELSE’S 1885", 14);
		late.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		late.Pressed += () => signed(name.Text, true);
		v.AddChild(late);
		var leave = Print.Button("BACK TO THE TITLE PAGE", 14);
		leave.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		leave.Pressed += back;
		v.AddChild(leave);
		AddChild(Kit.At(v, 560, 74, 640));
		YearMain.Start(name);
	}
}

/// <summary>The menu, over whatever is on the table.</summary>
public partial class YearMenu : Control
{
	public YearMenu(YearMain main)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(420, 0);
		v.AddChild(Kit.Wood("THE MENU", 32, HorizontalAlignment.Center));
		v.AddChild(Kit.Italic("The year is saved as you go.", 18, HorizontalAlignment.Center));
		void Add(string text, Action pressed, bool solid = false)
		{
			var b = Print.Button(text, 20, solid);
			b.CustomMinimumSize = new Vector2(0, 44);
			b.Pressed += pressed;
			v.AddChild(b);
		}
		Add("☞ BACK TO THE SHOP", main.CloseCard, true);
		Add($"TYPE: {LargePrint.Names[LargePrint.Level]}", () => { Settings.SetTextSize((LargePrint.Level + 1) % 3); main.Show(); main.ShowCard(new YearMenu(main)); });
		Add($"FIGURES: {(YearMain.Figures ? "PRINTED ON EVERYTHING" : "KEPT IN THE BOOK")}", () => { YearMain.Figures = !YearMain.Figures; main.Show(); main.ShowCard(new YearMenu(main)); });
		Add(Sfx.Enabled ? "SOUND: THE SHOP HEARD" : "SOUND: HUSHED", () => { Settings.SetSound(!Sfx.Enabled); main.ShowCard(new YearMenu(main)); });
		Add("SAVE, AND THE TITLE PAGE", main.Leave);
		Add("SAVE, AND QUIT", () => { main.Save(); main.GetTree().Quit(); });
		var card = Kit.Slip(v, 5, 26);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(card);
		AddChild(c);
		YearMain.Start((Control)v.GetChild(2));
	}
}

/// <summary>The presses, for as long as anyone cares to watch them.</summary>
public partial class PressRoom : Control
{
	private readonly Action _done;
	private double _t;
	private bool _over;
	private readonly Label _count;

	public PressRoom(string date, Action done)
	{
		_done = done;
		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Stop;
		AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var v = Kit.Column(12);
		v.AddChild(Kit.Wood("THE PRESSES ARE RUNNING", 48, HorizontalAlignment.Center, Print.Paper));
		v.AddChild(Kit.Italic(date, 24, HorizontalAlignment.Center, Print.Paper));
		_count = Kit.Wood("", 30, HorizontalAlignment.Center, Print.Paper);
		v.AddChild(_count);
		AddChild(Kit.At(v, 140, 290, 1000));
		Sfx.Play("lever");
		Sfx.Loop("press_loop", -6f, 0.2f);
		YearMain.Start(this);
	}

	public override void _Process(double delta)
	{
		_t += delta;
		_count.Text = $"{(int)Math.Min(4000, _t * _t * 700):#,0} COPIES";
		if (_t > 2.6) End();
	}

	public override void _GuiInput(InputEvent e)
	{
		if (_t > 0.4 && (e is InputEventMouseButton { Pressed: true } || e is InputEventKey { Pressed: true })) { AcceptEvent(); End(); }
	}

	private void End()
	{
		if (_over) return;
		_over = true;
		Sfx.StopLoop("press_loop", 0.4f);
		Sfx.Play("slam", -4f);
		Callable.From(_done).CallDeferred();
	}

	public override void _ExitTree() => Sfx.StopLoop("press_loop", 0.2f);
}
