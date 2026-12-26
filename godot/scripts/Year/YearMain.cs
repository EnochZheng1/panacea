using System;
using System.Collections.Generic;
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
	/// <summary>Puts a game on the table that nobody's playing, for a test to look at.</summary>
	public void Lay(Game g) => _g = g;
	private int _saved = -1;

	public Game G => _g!;
	/// <summary>The game that's on the table, if there's one.</summary>
	public Game? Game_ => _g;
	/// <summary>The strip along the top, over whatever screen is on.</summary>
	public StripView Strip { get; private set; } = null!;

	/// <summary>The line the title page prints under 1885, if a year is on the books.</summary>
	public static string? SavedLine() => SavedLine(OnTheBooks());
	private static string? SavedLine(Game? g)
	{
		return g == null ? null : g.S.Phase == Phase.Closed ? F($"Dr. {g.Doctor} · {g.Year + 1} is waiting · {Game.Money(g.S.Cash)}") : F($"Dr. {g.Doctor} · {g.When} · {Game.Money(g.S.Cash)}");
	}

	/// <summary>The game that's on the books, if there's any more of it to play: the title page shows whoever is left in it.</summary>
	private static Game? OnTheBooks() => Read() is { } g && !Done(g) ? g : null;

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
		Rehearsal.Begin(this);
		Theme = Tips();
		GetTree().Root.Theme = Theme;
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_screen = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_screen);
		AddChild(Strip = new StripView(this) { Visible = false });
		_over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_over);
		if (args.Contains("--try-scenery")) { _screen.AddChild(new SceneryShow()); return; }
		if (args.Contains("--try-cards")) { _screen.AddChild(new CardsFit(this)); return; }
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
			// (with nothing to draw, a player that only reads can go as fast as it likes)
			Engine.MaxFps = DisplayServer.GetName() == "headless" ? 0 : 20;
			Driver.Start(this, port, StateOf);
		}
		if (_dev && _g != null) { _title = false; Known(); Show(); if (Arg("--try-bought", "") is { Length: > 0 } what) GetTree().CreateTimer(0.5).Timeout += () => ShowCard(new BoughtCard(this, what)); } else if (_dev) ShowOpening(); else ShowTitle();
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
		var gone = c.Cast.Select(x => x.Cut).Concat(c.Scenes.Select(x => x.Cut ?? "")).Concat(c.News.Select(x => x.Cut ?? "")).Append("wc_still_card").Append("wc_scales").Append("wc_sack").Append("wc_gravestone").Where(n => n.Length > 0 && (n.StartsWith("stage:", StringComparison.Ordinal) ? !Edition.Scenery.Contains(n[6..]) : Print.Cut(n) == null)).Distinct().ToList();
		if (gone.Count > 0) return "YEARTEST: no picture of " + string.Join(", ", gone);
		return "YEARTEST OK " + first;
	}

	private bool _title = true;

	/// <summary>The title page, with whatever is on the books to go on with.</summary>
	private void ShowTitle()
	{
		_title = true;
		Quiet();
		Strips(false);
		var g = OnTheBooks();
		Set(new TitleScreen(this, SavedLine(g), () => { _title = false; _g = Read(); Begin(); }, ShowOpening, g));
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
		Known();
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
		Caught();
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
		// one place gives way to the next as the scenery does in a theatre, where it has been built; everything else is simply there
		var was = _screen.GetChildCount() > 0 ? _screen.GetChild(_screen.GetChildCount() - 1).GetType().Name : "";
		var how = (was, c.GetType().Name) switch
		{
			("BackRoom", "CounterScreen") or ("CounterScreen", "BackRoom") or ("CounterScreen", "CopyDesk") or ("CopyDesk", "BackRoom") or ("BackRoom", "CopyDesk") => Scenery.Change.Flats,
			("FrontPage", "CounterScreen") => Scenery.Change.Fold,
			// the shutters go up on the day
			("FrontPage", "EveningScreen") => Scenery.Change.Shutter,
			_ => Scenery.Change.Cut,
		};
		Scenery.To(_screen, c, how);
	}

	/// <summary>Whether there's something to decide where the game is now: if there is, the strip's up.</summary>
	private bool Deciding => G.S.Phase switch
	{
		Phase.Expose or Phase.Reader or Phase.Closed => false,
		Phase.Reckoning => G.Year is 1886 or 1887,
		_ => true,
	};

	/// <summary>The strip put up over a screen, or taken down. A page that only has something to say has the whole of the paper.</summary>
	public void Strips(bool on)
	{
		if (Strip.Visible && !on) Strip.Forget(false);
		Strip.Visible = on;
		KeyboardAid.Head = on ? StripView.High + 8 : 8;
	}

	private bool _hang;
	private int _mark;
	private HashSet<string> _ticked = new(), _missed = new(), _met = new();
	private bool _bought;
	/// <summary>What was so on the list when it was last looked at, done or only holding: when one of them isn't any more, that's to be seen.</summary>
	private Dictionary<string, string> _so = new();
	/// <summary>What stopped being so while the presses were running, for the month's slip to say. (What's gone for good is on the rules' own list.)</summary>
	public List<string> Undone { get; private set; } = new();
	private List<string> NotSo() => _so.Where(o => _g!.Ambitions().FirstOrDefault(a => a.Id == o.Key) is { Done: false, Holds: false, Lost: false }).Select(o => o.Value).ToList();

	/// <summary>What has been told of already: whatever's ticked, struck out, or done, from here on, is news.</summary>
	private void Known()
	{
		if (_g == null) return;
		_mark = _g.S.Changes.Count;
		_bought = _g.GoalDone;
		_so = _g.Ambitions().Where(a => a.Done || a.Holds).ToDictionary(a => a.Id, a => a.Title);
		_ticked = _g.Ticked.Keys.ToHashSet();
		_missed = _g.Ambitions().Where(a => a.Lost).Select(a => a.Id).ToHashSet();
		_met = _g.ThisMonth.Where(h => h.Met).Select(h => $"{_g.S.Month}{h.Id}").ToHashSet();
	}

	/// <summary>Something has been done: the strip has whatever moved, from wherever it was pressed, and says so if it's something on the list.</summary>
	private void Caught()
	{
		if (_g == null) return;
		var mark = _mark;
		// what the year's for has just been bought: that's an occasion
		if (_g.GoalDone && !_bought && !_title && !Rehearsal.Scripted)
		{
			var of = _g;
			GetTree().CreateTimer(Motion.S(0.9f)).Timeout += () => { if (_g == of && !HasCard) ShowCard(new BoughtCard(this)); };
		}
		// (what the presses bring is for the month's slip to say)
		if (Strip.Held || !Strip.Visible) { Known(); return; }
		var counter = _screen.GetChildOrNull<Control>(0) is CounterScreen;
		if (!counter)
		{
			var at = KeyboardAid.Keyboard && GetViewport().GuiGetFocusOwner() is { } on ? on.GetGlobalRect().GetCenter() : GetViewport().GetMousePosition();
			Strip.Catch(Told.Since(_g, Math.Min(mark, _g.S.Changes.Count)), at);
		}
		var after = counter ? 1.3f : 0.5f;
		foreach (var a in _g.Ambitions())
			if (a.Done && !_ticked.Contains(a.Id) && a.Group.Length > 0) Strip.Announce(a.Title, false, T("ticked, on the list"), after);
			else if (a.Lost && !_missed.Contains(a.Id)) Strip.Announce(a.Title, true, T("struck off the list"), after);
		foreach (var what in NotSo()) Strip.Announce(what, true, T("it isn’t so any more"), after);
		foreach (var h in _g.ThisMonth)
			if (_g.S.Phase != Phase.Years && h.Met && h.Id != "eve" && !_met.Contains($"{_g.S.Month}{h.Id}") && h.Say.Length > 0 && Panacea.UI.Settings.Suggestions) Strip.Announce(First(h.Say), false, T("that’s done"), after);
		Known();
	}

	/// <summary>The first thing that's said in it, without its stop.</summary>
	private static string First(string say)
	{
		var end = say.IndexOfAny(new[] { '.', '。' });
		// (the stop after Mr. isn't one)
		while (end > 0 && end < say.Length - 1 && say[end] == '.' && end > 1 && (say[..end].EndsWith("Mr") || say[..end].EndsWith("Mrs") || say[..end].EndsWith("Dr"))) end = say.IndexOf('.', end + 1);
		return end > 0 ? say[..end] : say;
	}

	/// <summary>Shows whatever the game is waiting for.</summary>
	public void Show()
	{
		Save();
		Quiet();
		Strip.Held = G.S.Phase == Phase.Paper && !_night;
		Strips(Deciding);
		if (G.S.Phase == Phase.Paper) Undone = NotSo();
		Known();
		LabelledCut.Remedy = G.S.Remedies[0].Name;
		LabelledCut.PriceCents = 50;
		Control next = G.S.Phase switch
		{
			Phase.Mix => new BackRoom(this, "panacea", () => { G.Open(); Show(); }),
			Phase.Counter when G.AimDue => new AimScreen(this),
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
		};
		// (a page that only has something to say has come up by itself, and isn't to be gone past by whoever's still tapping)
		if (!Strip.Visible && next is not CounterScreen) next.AddChild(new Settling(this));
		Set(next);
		Sound();
		if (!Strip.Visible) return;
		if (Strip.Held && !Strip.Fresh) return;
		if (_hang) Strip.Hang(G.StripNow()); else Strip.Set(G.StripNow());
		_hang = false;
	}
	private bool _night;

	/// <summary>The shop, at night, with one lamp lit, and an evening to spend; and then whatever comes after it.</summary>
	public void ShowEvening(Action then)
	{
		_night = true;
		Quiet();
		Strip.Held = false;
		Strips(true);
		Set(new EveningScreen(this, () => { _night = false; then(); }));
		Strip.Set(G.StripNow());
		Sound("evening");
	}

	/// <summary>Where we are, and what's playing there, as things now stand: from Show, and after anything that changes money, harm, deaths or doors.</summary>
	public void Sound()
	{
		if (_g == null) return;
		var (bed, piece) = SoundCues.Place(G);
		Sfx.Bed(bed);
		Music.Bare(false);
		Music.Play(piece, SoundCues.Mood(G));
		SoundCues.Stems(G);
	}

	/// <summary>The same, for a place that isn't one of the rules' own: "title", "opening", "press", "slip", "evening", "back_room" (see SoundCues.Place).</summary>
	public void Sound(string where, float fade = 1.6f)
	{
		var (bed, piece) = SoundCues.Place(where);
		Sfx.Bed(bed, fade);
		Music.Bare(where == "wait");
		Music.Play(piece, _g == null ? default : SoundCues.Mood(_g), fade);
	}

	/// <summary>A year with somebody in it: the counter, for as long as they're at it.</summary>
	public void Visit() { Quiet(); Set(new CounterScreen(this)); Sound(); }

	public DeskDraft? Desk;
	/// <summary>Begun in a later year, with somebody else's behind it.</summary>
	/// <summary>The door last looked at on the map.</summary>
	public string? Door;
	/// <summary>Who everybody is, for somebody who came in on a later year.</summary>
	public void ShowBefore() { Quiet(); Strips(false); Set(new Before(this, Show)); }
	public void ShowBackRoom(string remedy) { Quiet(); Set(new BackRoom(this, remedy, Show)); Sound("back_room"); }

	/// <summary>The shop goes on into the next year.</summary>
	public void NextYear()
	{
		if (!G.NextYear()) return;
		Desk = null;
		Door = null;
		Show();
		Music.Sting("year");
	}

	private void ShowOpening()
	{
		_title = false;
		_g = null;
		Quiet();
		Strips(false);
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
		_night = false;
		Strip.Forget(true);
		Strip.Held = false;
		Known();
		// it's let down the first time that there's a shop to hang it in
		_hang = G.Actions == 0 || G.From == G.Year && G.S.Month is Game.First86 or Game.First87;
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
		// the figures stay as they were till the slip that says what the month came to
		Strip.Held = true;
		if (!G.Press(copy)) { Strip.Held = false; return; }
		Save();
		Quiet();
		// (it sees to its own noise: nothing runs till the bar's been pulled)
		Set(new PressRoom(this, copy, Show));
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

	private Control? _back;

	public void ShowCard(Control card)
	{
		if (!HasCard) _back = GetViewport().GuiGetFocusOwner();
		Kit.Clear(_over);
		// whatever was playing stops where it is, and goes on after
		Cues.Held = true;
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
		Cues.Held = false;
		var back = _back;
		_back = null;
		Callable.From(() =>
		{
			if (back != null && IsInstanceValid(back) && back.IsInsideTree() && back.IsVisibleInTree() && !back.IsQueuedForDeletion() && back is not BaseButton { Disabled: true }) back.GrabFocus();
			else Print.Focusables(_screen).FirstOrDefault(c => c is not BaseButton { Disabled: true })?.GrabFocus();
		}).CallDeferred();
	}

	/// <summary>Whether the list may be opened: there's a game, and nothing else over it.</summary>
	public bool MayList => _g != null && !_title && (!HasCard || _over.GetChildren().Any(c => c is ListCard));

	/// <summary>The list: what the year is for (0), what the figures are (1), and what might be done this month (2).</summary>
	public void ShowList(int leaf) => ShowCard(new ListCard(this, leaf));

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

	/// <summary>Gives the keyboard its place once the screen is laid out; or, if it's still behind the shutters, as soon as it's out from behind them.</summary>
	public static void Start(Control c) => Callable.From(() =>
	{
		if (!GodotObject.IsInstanceValid(c)) return;
		if (c.IsInsideTree()) { c.GrabFocus(); return; }
		c.Connect(Node.SignalName.TreeEntered, Callable.From(() => Start(c)), (uint)GodotObject.ConnectFlags.OneShot);
	}).CallDeferred();
}
