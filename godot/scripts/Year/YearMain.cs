using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Panacea;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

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
		return g == null || Done(g) ? null : g.S.Phase == Phase.Closed ? F($"Dr. {g.Doctor} · {g.Year + 1} is waiting · {Game.Money(g.S.Cash)}") : F($"Dr. {g.Doctor} · {g.When} · {Game.Money(g.S.Cash)}");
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
		Mixer.Build();
		if (GetNodeOrNull<Sfx>("Sfx") == null) { AddChild(new Sfx { Name = "Sfx" }); AddChild(new Voice { Name = "Voice" }); AddChild(new Music { Name = "Music" }); Tape.Attach(this); }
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
		if (Arg("--lang", "") is { Length: > 0 } code) Lang.Set(code);
		if (args.Contains("--year-test"))
		{
			GD.Print(SelfTest());
			GetTree().Quit();
			return;
		}
		Theme = Tips();
		GetTree().Root.Theme = Theme;
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_screen = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_screen);
		_over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_over);
		if (Arg("--puppets", "") is { Length: > 0 } cast) { _screen.AddChild(new PuppetShow(cast)); return; }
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
		if (int.TryParse(Arg("--driver", ""), out var port))
		{
			Engine.MaxFps = 20;
			Driver.Start(this, port, StateOf);
		}
		if (_dev && _g != null) { _title = false; Show(); } else if (_dev) ShowOpening(); else ShowTitle();
	}

	/// <summary>For a build that has just been made: that every language is in it, with the type to print it, and is the same game.</summary>
	private static string SelfTest()
	{
		// everything that's asked for by name, from the scenes or out of the code
		if (SoundCues.Check() is { } silent) return "YEARTEST: " + silent;
		string? first = null;
		foreach (var (code, _) in Lang.All)
		{
			Lang.Set(code);
			if (Lang.Code != code) return $"YEARTEST: {code} isn't there";
			Lang.Missing.Clear();
			Lang.Watching = true;
			var played = string.Join(" ", Players.Kinds.Select(kind => { var g = Players.Play(kind, "yeartest", to: 1906); return $"{g.S.Month}:{g.Actions}:{g.S.Cash}"; }));
			Lang.Watching = false;
			if (played != (first ??= played)) return $"YEARTEST: another game in {code}: {played}, not {first}";
			if (Lang.Missing.Where(m => m.Any(char.IsLetter)).ToList() is { Count: > 0 } left) return $"YEARTEST: {left.Count} strings aren't in {code}: {left[0]}";
			foreach (var font in new[] { Print.Rye, Print.Fell, Print.FellIt })
				if (Lang.Printed.SelectMany(s => s).Distinct().Where(c => c > ' ' && !font.HasChar(c)).ToArray() is { Length: > 0 } none) return $"YEARTEST: {font.GetFontName()} has no {new string(none)}";
		}
		Lang.Set(Lang.English);
		// every picture that somebody has, or that the paper runs
		var c = Content.Load();
		var gone = c.Cast.Select(x => x.Cut).Concat(c.Scenes.Select(x => x.Cut ?? "")).Concat(c.News.Select(x => x.Cut ?? "")).Append("wc_still_card").Append("wc_scales").Append("wc_sack").Append("wc_gravestone").Where(n => n.Length > 0 && Print.Cut(n) == null).Distinct().ToList();
		if (gone.Count > 0) return "YEARTEST: no picture of " + string.Join(", ", gone);
		return "YEARTEST OK " + first;
	}

	private bool _title = true;

	/// <summary>The title page, with whatever is on the books to go on with.</summary>
	private void ShowTitle()
	{
		_title = true;
		Quiet();
		Set(new TitleScreen(this, SavedLine(), () => { _title = false; _g = Read(); Begin(); }, ShowOpening));
		Sound("title");
	}

	/// <summary>Sets everything again, as after a change of type.</summary>
	public void Refresh()
	{
		Theme = Tips();
		GetTree().Root.Theme = Theme;
		if (_title) ShowTitle(); else if (_g == null) ShowOpening(); else Show();
	}

	/// <summary>Goes over to another language, there and then: the game is what has been done, so it's only told again.</summary>
	public void Speak(string code)
	{
		if (_g != null) Save();
		if (_dev) Lang.Set(code); else Settings.SetLanguage(code);
		if (_g != null) _g = Game.Load(_g.Save());
		_saved = _g?.Actions ?? -1;
		Refresh();
	}

	/// <summary>What the keyboard's notes and the mouse's are printed on.</summary>
	private static Theme Tips()
	{
		var theme = new Theme();
		theme.SetStylebox("panel", "TooltipPanel", Print.Box(Print.Paper, Print.Ink, 2, 7));
		theme.SetFont("font", "TooltipLabel", Print.FellIt);
		theme.SetFontSize("font_size", "TooltipLabel", LargePrint.Size(17));
		theme.SetColor("font_color", "TooltipLabel", Print.Ink);
		return theme;
	}

	/// <summary>The game that came before this one.</summary>
	public void Sandbox()
	{
		GetTree().AutoAcceptQuit = true;
		GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
	}

	/// <summary>The game as the player sees it, for the driver.</summary>
	private JsonObject StateOf() => _title || _g == null ? new JsonObject { ["screen"] = _title ? "title" : "opening" } : new JsonObject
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

	/// <summary>Whatever was being said, or was still to be heard, on the screen that's going. Before the next one is made: that one has things of its own to say.</summary>
	private static void Quiet() { Voice.Stop(); Sfx.Clear(); }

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
		Quiet();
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
		Sound();
	}

	/// <summary>Where we are, and what's playing there, as things now stand: from Show, and after anything that changes money, harm, deaths or doors.</summary>
	public void Sound()
	{
		if (_g == null) return;
		var (bed, piece) = SoundCues.Place(G);
		Sfx.Bed(bed);
		Music.Play(piece, SoundCues.Mood(G));
		SoundCues.Stems(G);
	}

	/// <summary>The same, for a place that isn't one of the rules' own (see SoundCues.Place).</summary>
	public void Sound(string where, float fade = 1.6f)
	{
		var (bed, piece) = SoundCues.Place(where);
		Sfx.Bed(bed, fade);
		Music.Play(piece, _g == null ? default : SoundCues.Mood(_g), fade);
	}

	/// <summary>A year with somebody in it: the counter, for as long as they're at it.</summary>
	public void Visit() { Quiet(); Set(new CounterScreen(this)); Sound(); }

	public DeskDraft? Desk;
	/// <summary>Begun in a later year, with somebody else's behind it.</summary>
	/// <summary>The door last looked at on the map.</summary>
	public string? Door;
	/// <summary>Who everybody is, for somebody who came in on a later year.</summary>
	public void ShowBefore() { Quiet(); Set(new Before(this, Show)); }
	public void ShowBackRoom(string remedy)
	{
		Quiet();
		Set(new BackRoom(this, remedy, Show));
		Sfx.Bed("back_room");
		Music.Play("back_room", SoundCues.Mood(G));
	}

	/// <summary>The shop goes on into the next year.</summary>
	public void NextYear()
	{
		if (!G.NextYear()) return;
		Desk = null;
		Door = null;
		Show();
	}

	private void ShowOpening()
	{
		_title = false;
		_g = null;
		Quiet();
		Set(new Opening(this, (name, year) =>
		{
		var seed = _seed.Length > 0 ? _seed : Guid.NewGuid().ToString("N")[..10];
		// a later year needs the ones before it: somebody kinder than most has had the shop
		_g = year == 1885 ? new Game(seed, name) : Players.Play("kind", seed, doctor: name, to: year == 1906 ? 1887 : year - 1);
		if (year > 1885) { _g.NextYear(); _g.TakeOver(); }
		Begin();
		if (year > 1885) ShowBefore();
	}, ShowTitle));
		Sound("opening");
	}

	/// <summary>Shows a game that has just been put on the table, and forgets where the last one had got to.</summary>
	private void Begin()
	{
		Desk = null;
		Door = null;
		PostScreen.Forget();
		LedgerScreen.Forget();
		_saved = -1;
		Show();
	}

	/// <summary>The year over again, from its first morning.</summary>
	public void YearAgain()
	{
		var from = G.From;
		_g = G.YearAgain();
		if (from == G.Year && from > 1885) _g.TakeOver();
		Begin();
	}

	/// <summary>Prints the page: the presses run a moment, and then the paper is there.</summary>
	public void Press(Copy? copy)
	{
		if (!G.Press(copy)) return;
		Save();
		Quiet();
		Set(new PressRoom(G.PaperDate, Show));
		Sound("press", 0.3f);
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
		CloseCard();
		ShowTitle();
	}

	public bool HasCard => _over.GetChildCount() > 0;

	public void ShowCard(Control card)
	{
		Kit.Clear(_over);
		var veil = new ColorRect { Color = new Color(Print.Table, 0.82f), AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Stop };
		_over.AddChild(veil);
		card.SetAnchorsPreset(LayoutPreset.FullRect);
		_over.AddChild(card);
		Hush(true);
		Sfx.Play("card_over");
	}

	/// <summary>Whoever's talking stops where they are while there's a card over the table, and the music goes on, next door.</summary>
	private static void Hush(bool on) { Cues.Held = on; Voice.Hold(on); Music.Under(on); }

	public void CloseCard()
	{
		if (HasCard) Sfx.Play("slip");
		Hush(false);
		Kit.Clear(_over);
		Callable.From(() => Print.Focusables(_screen).FirstOrDefault()?.GrabFocus()).CallDeferred();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Echo: false } k && (k.Keycode == Key.F11 || k.Keycode == Key.Enter && k.AltPressed))
		{
			GetViewport().SetInputAsHandled();
			Settings.SetFullscreen(!Settings.Fullscreen);
			return;
		}
		if (!e.IsActionPressed("ui_cancel") || (_g == null || _title) && !HasCard) return;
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
		row.AddChild(Small(T("THE BOOK"), () => ShowCard(new BookCard(this))));
		var gap = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		row.AddChild(gap);
		var day = Kit.Wood(right, 23, HorizontalAlignment.Right, ink, wrap: false);
		row.AddChild(day);
		return row;
	}

	/// <summary>Gives the keyboard its place once the screen is laid out.</summary>
	public static void Start(Control c) => Callable.From(() => { if (GodotObject.IsInstanceValid(c) && c.IsInsideTree()) c.GrabFocus(); }).CallDeferred();
}
