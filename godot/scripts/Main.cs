using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Game;
using Panacea.Paper;
using Panacea.UI;

namespace Panacea;

/// <summary>
/// The game's root: the edition on the table, and the desk behind it. Reading the paper is the
/// payoff; the desk is where the month's decisions are made; pulling the lever prints the next
/// edition.
///
/// Dev arguments (after `--`): --seed S, --play N (autoplay N months with a scripted proprietor,
/// for screenshots and smoke tests), --screen desk|edition.
/// </summary>
public partial class Main : Control
{
	private IGame _game = null!;
	private EditionWriter _writer = null!;
	private EditionView _edition = null!;
	private ProofView _desk = null!;
	private Button _nav = null!;
	private static bool _yearOpened;
	private ColorRect _press = null!;
	private ColorRect _wood = null!;
	private bool _onDesk;

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		// the game has a scene of its own; this one is the sandbox that came before it, which is still opened from
		// the small print, and by the tools that test it (which all give arguments of their own)
		if (OS.GetCmdlineUserArgs() is var given && !_yearOpened && (given.Length == 0 || given.Any(a => a is "--year" or "--game" || a.StartsWith("--year-"))))
		{
			_yearOpened = true;
			Callable.From(() => GetTree().ChangeSceneToFile("res://scenes/Year.tscn")).CallDeferred();
			return;
		}
		// (it was only ever written in English)
		Panacea.Slice.Lang.Set(Panacea.Slice.Lang.English);
		// the text-size setting reaches every control as it is built, on every screen and drawer
		LargePrint.Attach(GetTree());
		// tooltips are printed slips too
		var theme = new Theme();
		theme.SetStylebox("panel", "TooltipPanel", Print.Box(Print.Paper, Print.Ink, 2, 7));
		theme.SetFont("font", "TooltipLabel", Print.FellIt);
		theme.SetFontSize("font_size", "TooltipLabel", LargePrint.Size(15));
		theme.SetColor("font_color", "TooltipLabel", Print.Ink);
		Theme = theme;
		// and for the footer and the press, which sit on their own canvas layers
		GetTree().Root.Theme = theme;
		LargePrint.Changed += () =>
		{
			theme.SetFontSize("font_size", "TooltipLabel", LargePrint.Size(15));
			UpdateStatus(null);
		};
		var args = OS.GetCmdlineUserArgs();
		string Arg(string name, string fallback)
		{
			for (var i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
			return fallback;
		}
		// dev: a text size for screenshots (a player's comes from the settings)
		if (Array.IndexOf(LargePrint.Names, Arg("--textsize", "").ToUpperInvariant()) is >= 0 and var level) LargePrint.SetLevel(level);
		HandleStopSignals();

		var sfx = new Sfx();
		_sfx = sfx;
		AddChild(sfx);
		Sfx.Loop("room", -16f, 1.5f);
		_game = args.Contains("--fake") ? new FakeGame() : SimGame.Start(Arg("--seed", "gazette-1885"));
		using (var f = FileAccess.Open("res://data/paper.en.json", FileAccess.ModeFlags.Read))
			_writer = new EditionWriter(f.GetAsText());

		AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1 });
		_wood = new ColorRect
		{
			Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/desk.gdshader") },
			AnchorRight = 1,
			AnchorBottom = 1,
			Visible = false,
		};
		AddChild(_wood);

		_edition = new EditionView { OffsetBottom = -FooterHeight };
		_edition.ClippingRequested += ShowClipping;
		AddChild(_edition);
		_desk = new ProofView { Visible = false, OffsetBottom = -FooterHeight };
		_desk.PressRequested += GoToPress;
		_desk.Changed += () => { UpdateStatus(null); if (_onDesk) Callable.From(WireDesk).CallDeferred(); };
		AddChild(_desk);

		var layer = new CanvasLayer { Layer = 5 };
		AddChild(layer);
		_press = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/press.gdshader") } };
		layer.AddChild(_press);

		// the footer strip: where you are, and the way to the other side of the table
		var ui = new CanvasLayer { Layer = 10 };
		AddChild(ui);
		var footer = new PanelContainer { AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = -FooterHeight };
		var bar = Print.Box(Print.Table, Print.Paper, 0, 0);
		bar.BorderWidthTop = 2;
		bar.ContentMarginLeft = bar.ContentMarginRight = 28;
		footer.AddThemeStyleboxOverride("panel", bar);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 18);
		// the menu: the title page, the settings, a way out (Escape opens it too)
		var menu = InvertedButton("☰ MENU");
		menu.AddThemeFontSizeOverride("font_size", 13);
		menu.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		menu.FocusMode = FocusModeEnum.All;
		menu.TooltipText = "The title page, the settings, and a way out. (Escape opens it too.)";
		menu.Pressed += () => { if (!_pressing && _card == null) ShowPause(); };
		row.AddChild(menu);
		// one line, always: what will not fit is left out (see FitStatus), never wrapped under
		_status = Print.Label("", Print.FellIt, 17, color: Print.Paper, wrap: false);
		_status.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_status.ClipText = true;
		_status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		_status.Resized += () => FitStatus();
		row.AddChild(_status);
		_nav = InvertedButton("TO THE PROOF ☞");
		_nav.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_nav.CustomMinimumSize = new Vector2(230, 0);
		_nav.Pressed += Navigate;
		var sound = InvertedButton(Band(true));
		_sound = sound;
		_edition.ChainFocus(_sound, _nav);
		sound.CustomMinimumSize = new Vector2(214, 0);
		sound.TooltipText = "Sound is on. Press to silence it.";
		sound.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		sound.AddThemeFontSizeOverride("font_size", 13);
		sound.Pressed += () => { Settings.SetSound(!Sfx.Enabled); SyncSound(); };
		row.AddChild(sound);
		row.AddChild(_nav);
		footer.AddChild(row);
		ui.AddChild(footer);
		_seed = Arg("--seed", "gazette-1885");

		var play = int.Parse(Arg("--play", "0"));
		Autoplay.AdCents = long.Parse(Arg("--ads", "300"));
		Autoplay.Modest = args.Contains("--modest");
		Autoplay.Laudanum = double.Parse(Arg("--dose", "0.25"), System.Globalization.CultureInfo.InvariantCulture);
		for (var i = 0; i < play && !_game.Ended; i++) Autoplay.OneMonth(_game);
		ShowEdition();
		// a player's launch opens on the title page; screenshot, driver and test runs go straight in
		_dev = args.Any(a => a is "--shot" or "--play" or "--driver" or "--screen" or "--drawer" or "--clip" or "--fake" or "--pour" or "--hover" or "--autopress" or "--seed")
			// --player: a driven run that takes the player's path (the title page, real saves)
			&& !args.Contains("--player");
		if (Arg("--profile", "") is { Length: > 0 } profile && profile.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'))
		{
			SaveStore.PathName = $"user://panacea-{profile}.save";
			Settings.PathName = $"user://settings-{profile}.cfg";
			Year1885.YearMain.Profile(profile);
		}
		if (!_dev)
		{
			Settings.Load();
			SyncSound();
			// the shop on the books is laid out behind the title page, so the paper behind it is that shop's
			if (SaveStore.Label() is { } l && l != "The business is closed.") LoadSaved();
			ShowTitle();
		}
		else if (args.Contains("--title")) ShowTitle();
		else if (args.Contains("--menu")) ShowPause();
		else if (args.Contains("--settings")) ShowSettings(ShowPause);
		if (Arg("--savetest", "") is { Length: > 0 } months) SaveTest(int.Parse(months));
		if (Arg("--screen", "edition") is "desk" or "proof") SetDesk(true);
		if (Arg("--drawer", "") is { Length: > 0 } drawer) _desk.OpenDrawer(drawer);
		if (int.TryParse(Arg("--driver", ""), out var port))
		{
			Engine.MaxFps = 12; // reviewers share the machine
			Driver.Start(this, port, DriverState);
		}
		if (Arg("--pour", "") is { Length: > 0 } pour) _desk.DemoPour(pour.Split(','));
		// dev: report the smallest type on screen and anything it has pushed out of place
		if (args.Contains("--typecheck")) AddChild(new TypeCheck(int.Parse(Arg("--frames", "90"))));
		if (args.Contains("--growth")) ShowGrowthPreview();
		if (Arg("--hover", "") is { Length: > 0 } hover)
		{
			// dev: move a pretend cursor to x,y after the screen settles (for hover screenshots)
			var xy = hover.Split(',');
			var at = new Vector2(float.Parse(xy[0]), float.Parse(xy[1]));
			GetTree().CreateTimer(0.4).Timeout += () =>
			{
				Input.WarpMouse(at);
				Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = new Vector2(1, 1) });
			};
		}
		if (Arg("--clip", "") is { Length: > 0 } clipKind)
		{
			// dev: open the first clipping of a kind (death, books, inquest, notice) for review
			var ed = _writer.Write(_game.Facts);
			var all = ed.Left.Concat(ed.LeadFoot).Concat(ed.Right).SelectMany(x => x.Blocks).Select(b => b.Clip).Where(c => c != null).ToList();
			var want = clipKind switch { "death" => "IN MEMORIAM", "books" => "THE LEDGER", "inquest" => "THE INQUEST", _ => "YOUR NOTICE" };
			if (all.FirstOrDefault(c => c!.Kicker == want) is { } found) ShowClipping(found);
		}
		if (float.TryParse(Arg("--autopress", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var after))
			GetTree().CreateTimer(after).Timeout += GoToPress;
	}

	private const int FooterHeight = 64;
	private Label _status = null!;
	private Button _sound = null!;

	/// <summary>
	/// On the proof, Tab runs through the bench (and any open drawer) and then out to the footer,
	/// so LAST EDITION and SOUND can be reached without a mouse.
	/// </summary>
	private void WireDesk()
	{
		if (!_onDesk) return;
		var items = Print.Focusables(_desk);
		if (items.Count == 0) return;
		_sound.FocusPrevious = items[^1].GetPath();
		items[^1].FocusNext = _sound.GetPath();
		_nav.FocusNext = items[0].GetPath();
		items[0].FocusPrevious = _nav.GetPath();
		_sound.FocusNext = _nav.GetPath();
	}

	/// <summary>The keyboard starts on each screen's main action.</summary>
	private void FocusMain()
	{
		if (_clipping != null) return;
		if (_onDesk) _desk.FocusStart();
		else _nav.GrabFocus();
	}
	private string _seed = "";
	private int _restarts;

	/// <summary>On the black footer the ticket is printed white-on-black, inking white on hover.</summary>
	/// <summary>The sound toggle: says it is the sound, in the shop's words (the press, the till and the paper heard, or hushed).</summary>
	private static string Band(bool on) => on ? "SOUND: THE SHOP HEARD" : "SOUND: HUSHED";

	private static Button InvertedButton(string text)
	{
		var b = Print.Button(text, 18, sound: null);
		b.AddThemeColorOverride("font_color", Print.Paper);
		b.AddThemeColorOverride("font_hover_color", Print.Ink);
		b.AddThemeColorOverride("font_pressed_color", Print.Ink);
		b.AddThemeColorOverride("font_focus_color", Print.Paper);
		b.AddThemeStyleboxOverride("normal", Print.Box(Print.Table, Print.Paper, 2, 8));
		b.AddThemeStyleboxOverride("hover", Print.Box(Print.Paper, Print.Paper, 2, 8));
		b.AddThemeStyleboxOverride("pressed", Print.Box(Print.Paper, Print.Paper, 3, 8));
		// focus: a second paper rule inside the first, so the keyboard's place is plain on black
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 6);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = -5;
		b.AddThemeStyleboxOverride("focus", ring);
		// locked (during the press): a dim outline on black, never lit
		b.AddThemeStyleboxOverride("disabled", Print.Box(Print.Table, new Color(Print.Paper, 0.3f), 1, 8));
		b.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.4f));
		return b;
	}

	// ---------- the front door: the title page, the menu, the settings, the save ----------

	private bool _dev;
	private FrontCard? _card;
	private CanvasLayer? _cardLayer;
	private bool _confirmNew;

	private void SyncSound()
	{
		_sound.Text = Band(Sfx.Enabled);
		_sound.TooltipText = Sfx.Enabled ? "Sound is on. Press to silence it." : "Sound is off. Press to have it back.";
	}

	private void ShowCard(FrontCard card)
	{
		CloseCard();
		_cardLayer ??= new CanvasLayer { Layer = 30 };
		if (_cardLayer.GetParent() == null) AddChild(_cardLayer);
		_card = card;
		_cardLayer.AddChild(card);
		Sfx.Play("slip", -4f);
	}

	private void CloseCard()
	{
		if (_card == null) return;
		_card.GetParent()?.RemoveChild(_card);
		_card.QueueFree();
		_card = null;
		Main.Guard(250);
		FocusMain();
	}

	private void ShowTitle()
	{
		var c = new FrontCard(640);
		if (_confirmNew) c.FocusAt = 1;
		c.Title("PANACEA", 54);
		c.Line("A business in patent medicines · New York, 1885–1906", 17);
		c.Rule();
		c.Notice("A NOTE BEFORE THE SHOP OPENS",
			"Panacea is a satire of the patent-medicine trade. It shows drug use and addiction, deaths (among them the deaths of infants) and the frauds the trade practised. The joke is on the sellers and the men who let them sell, never on the people they sold to.");
		// the caption under CONTINUE is read off the shop laid out behind the card, so the two can never
		// disagree (a save written by an older edition of the game replays to its own figures, not to
		// the line that edition left in the file); a save that cannot be laid out is not offered
		var label = _backdropIsSave && _game is SimGame onTable ? onTable.TitleLabel() : _saveUnreadable ? null : SaveStore.Label();
		var resumable = label != null && label != "The business is closed.";
		if (resumable) c.Choice("☞  CONTINUE", ContinueSaved, label, solid: true);
		c.Choice(_confirmNew ? "A NEW SHOP? PRESS AGAIN" : "A NEW SHOP", () =>
		{
			// a shop on the books is not thrown away on one press
			if (resumable && !_confirmNew) { _confirmNew = true; ShowTitle(); return; }
			_confirmNew = false;
			NewShop(null);
			CloseCard();
		}, resumable ? (_confirmNew ? "The shop on the books will be lost." : null) : "Twenty years of the trade, from January 1885.", solid: !resumable);
		if (!OS.GetCmdlineUserArgs().Contains("--no-trial")) c.Choice("☜  BACK TO THE GAME", () => GetTree().ChangeSceneToFile("res://scenes/Year.tscn"), "This is the sandbox that came before it.");
		c.Choice("SETTINGS", () => ShowSettings(ShowTitle));
		c.Choice("QUIT", () => GetTree().Quit());
		ShowCard(c);
	}

	private void ShowPause()
	{
		var c = new FrontCard(520);
		c.Title("THE MENU", 30);
		c.Line(_game.Ended ? "The business is closed." : "The game is saved as you go.", 15);
		c.OnEscape = CloseCard;
		c.Choice("☞  BACK TO THE SHOP", CloseCard, solid: true);
		c.Choice("SETTINGS", () => ShowSettings(ShowPause));
		c.Choice("SAVE, AND THE TITLE PAGE", () => { SaveNow(); _backdropIsSave = true; ShowTitle(); });
		c.Choice("SAVE, AND QUIT", () => { SaveNow(); GetTree().Quit(); });
		ShowCard(c);
	}

	private void ShowSettings(Action back, int focus = 3)
	{
		var c = new FrontCard(480) { FocusAt = focus };
		c.Title("SETTINGS", 30);
		c.OnEscape = back;
		// a toggle rebuilds the card with the keyboard still on it, so a second Enter toggles it back
		c.Choice($"THE WINDOW: {(Settings.Fullscreen ? "FULL SCREEN" : "A WINDOW")}", () => { Settings.SetFullscreen(!Settings.Fullscreen); ShowSettings(back, 0); }, "Press to change.");
		c.Choice($"SOUND: {(Settings.Sound ? "THE SHOP HEARD" : "HUSHED")}", () => { Settings.SetSound(!Settings.Sound); SyncSound(); ShowSettings(back, 1); }, "The press, the till, the paper. (The same switch as at the foot of the page.)");
		// a dev run has no settings file: it changes the size for this run only
		c.Choice($"TEXT SIZE: {LargePrint.Names[LargePrint.Level]}", () =>
		{
			var next = (LargePrint.Level + 1) % LargePrint.Names.Length;
			if (_dev) LargePrint.SetLevel(next); else Settings.SetTextSize(next);
			ShowSettings(back, 2);
		}, LargePrint.Level == 0
			? "Press for larger small print: the counter cards, the works, the drawers, the jars."
			: "The small print is set larger. Press to change.");
		c.Choice("☜  BACK", back);
		ShowCard(c);
	}

	/// <summary>Writes the save (a dev run never touches the player's save).</summary>
	private void SaveNow()
	{
		// the fresh shop laid out behind a first title page is nobody's yet: saving it would put a
		// CONTINUE on the title page, and A NEW SHOP would then ask to be pressed twice
		if (_dev || !_inPlay || _game is not SimGame sg) return;
		SaveStore.Write(sg.SaveJson());
		_savedActions = sg.Actions;
		_savedAt = Time.GetTicksMsec();
	}

	private int _savedActions = -1;
	private ulong _savedAt;
	/// <summary>Whether the shop on the table is the player's: one they continued or began, never the backdrop of a first launch.</summary>
	private bool _inPlay;

	/// <summary>
	/// The month's work is kept as it is done, not only at the press: a reply to a letter, a batch, a
	/// price, so a laptop shut mid-month loses nothing. At most one write a second and a half.
	/// </summary>
	private void SaveIfChanged()
	{
		if (_dev || _game is not SimGame sg || sg.Actions == _savedActions) return;
		if (Time.GetTicksMsec() - _savedAt < 1500) return;
		SaveNow();
	}

	/// <summary>Whether the shop on the table is the one on the books (so CONTINUE has only to lift the card).</summary>
	private bool _backdropIsSave;

	/// <summary>The file on the disk could not be laid out as a shop: CONTINUE is not offered for it.</summary>
	private bool _saveUnreadable;

	/// <summary>Set when a save is laid out mid-month: CONTINUE then opens on the proof the player was
	/// working, with last month's edition one press away; a save from a month's start opens on the edition.</summary>
	private bool _landOnProof;

	private void ContinueSaved()
	{
		if (_backdropIsSave || LoadSaved())
		{
			CloseCard();
			_backdropIsSave = false;
			if (_landOnProof && !_game.Ended) SetDesk(true, slide: false);
			_landOnProof = false;
		}
		else ShowTitle();
	}

	/// <summary>Lays out the saved shop on the table: the game replayed from its log, and its paper.</summary>
	private bool LoadSaved()
	{
		var json = SaveStore.Read();
		if (json == null) return false;
		EditionWriter writer;
		using (var f = FileAccess.Open("res://data/paper.en.json", FileAccess.ModeFlags.Read))
			writer = new EditionWriter(f.GetAsText());
		SimGame? loaded;
		// a file that is not a save of this game (cut short, or from an edition whose log this one
		// cannot follow) is left alone on the disk and not offered: the title page opens on a new shop
		try { loaded = SimGame.Load(json, facts => writer.Write(facts)); }
		catch (Exception e)
		{
			GD.PrintErr($"The save could not be laid out: {e.Message}");
			loaded = null;
		}
		_saveUnreadable = loaded == null;
		if (loaded == null) return false;
		_writer = writer;
		_game = loaded;
		_desk.Bind(_game);
		SetDesk(false, slide: false);
		ShowEdition();
		_backdropIsSave = true;
		_inPlay = true;
		_savedActions = loaded.Actions;
		// anything done since the last press (a letter, a price, a fire) means the month is under way
		_landOnProof = MonthBook.ThisMonth(loaded).Count > 0;
		return true;
	}

	/// <summary>A fresh shop: a new seed (the same one in a dev run), a fresh paper, the old save gone.</summary>
	private void NewShop(string? seed)
	{
		if (!_dev) SaveStore.Delete();
		_backdropIsSave = false;
		_saveUnreadable = false;
		_landOnProof = false;
		_inPlay = true;
		_monthDelta = null;
		using (var f = FileAccess.Open("res://data/paper.en.json", FileAccess.ModeFlags.Read))
			_writer = new EditionWriter(f.GetAsText());
		_game = SimGame.Start(seed ?? $"shop-{(long)Time.GetUnixTimeFromSystem()}-{GD.Randi() % 10000}");
		_desk.Bind(_game);
		SetDesk(false, slide: false);
		ShowEdition();
		SaveNow();
	}

	/// <summary>Dev: plays N months, saves, loads, and checks the loaded game matches.</summary>
	private void SaveTest(int months)
	{
		for (var i = 0; i < months && !_game.Ended; i++) Autoplay.OneMonth(_game);
		if (_game is not SimGame sg) return;
		var json = sg.SaveJson();
		var back = SimGame.Load(json, null);
		var opt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
		var a = System.Text.Json.JsonSerializer.Serialize(sg.Desk(), opt) + System.Text.Json.JsonSerializer.Serialize(sg.Facts, opt);
		var b = back == null ? "" : System.Text.Json.JsonSerializer.Serialize(back.Desk(), opt) + System.Text.Json.JsonSerializer.Serialize(back.Facts, opt);
		GD.Print(a == b ? $"SAVETEST OK: {months} months, {json.Length} bytes" : "SAVETEST MISMATCH");
	}

	public override void _Process(double delta) => SaveIfChanged();

	public override void _Notification(int what)
	{
		// closing the window keeps the shop
		if (what == NotificationWMCloseRequest) SaveNow();
	}

	private void Navigate()
	{
		if (_game.Ended)
		{
			_restarts++;
			NewShop(_dev ? $"{_seed}-{_restarts}" : null);
			return;
		}
		SetDesk(!_onDesk);
	}

	// ---------- the press ----------

	private Control? _pressRun;
	private Tween? _pressTween;
	private bool _pressing;

	/// <summary>
	/// The month's climax. The proof is taken away; the presses run (sheets thump down, the
	/// count of copies climbs); then the new edition is printed before the player's eyes, the
	/// headline last and hardest, and the books settle to the new figure. A click skips it.
	/// </summary>
	private void GoToPress()
	{
		if (_game.Ended || _pressing) return;
		_pressing = true;
		_nav.Disabled = true;
		_sound.Disabled = true;
		// the skip hint is in the footer for the whole run of the presses
		UpdateStatus(null);
		var cashBefore = _game.Desk().CashCents;
		Sfx.Play("lever", 0f, 0.02f);
		Sfx.StopLoop("death", 0.3f);
		_game.GoToPress();
		SaveNow();
		var edition = _writer.Write(_game.Facts);

		var run = BuildPressRun(edition, out var sheets, out var copies, out var title);
		_pressRun = run;
		var t = CreateTween();
		_pressTween = t;
		// 1. the proof goes off to the composing room
		t.TweenProperty(_desk, "position:y", -90f, 0.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.Parallel().TweenProperty(_desk, "modulate:a", 0f, 0.3f);
		// 2. the presses run
		t.TweenCallback(Callable.From(() => Sfx.Loop("press_loop", -6f, 0.4f)));
		t.TweenProperty(run, "modulate:a", 1f, 0.15f);
		var count = 0;
		var target = 1100 + (int)(_game.Facts.Turn * 37 % 400);
		foreach (var sheet in sheets)
		{
			var land = sheet.Position;
			sheet.Position = land + new Vector2(-900, -140);
			t.TweenProperty(sheet, "position", land, 0.34f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			t.TweenCallback(Callable.From(() =>
			{
				Anim.Jolt(run, 8f);
				Sfx.Play("sheet", -2f, 0.08f);
				count += target / sheets.Count;
				copies.Text = $"{count:N0} COPIES";
			}));
			t.TweenInterval(0.2f);
		}
		t.TweenCallback(Callable.From(() => copies.Text = $"{target:N0} COPIES"));
		t.TweenInterval(0.25f);
		// 3. the impression
		t.TweenCallback(Callable.From(() =>
		{
			_desk.Position = Vector2.Zero;
			_desk.Modulate = Colors.White;
			_edition.Show(edition);
			SetDesk(false, slide: false);
			Sfx.StopLoop("press_loop", 0.8f);
			Sfx.Play("roller", -3f, 0.02f);
			_edition.PlayReveal(1.6f);
			CountCash(cashBefore, _game.Desk().CashCents, 1.4f);
			// the parish bell, once for each death in the paper (three at most: the ward has only one bell)
			var deaths = System.Math.Min(3, _game.Facts.Deaths.Count);
			for (var k = 0; k < deaths; k++) Sfx.After(2.0f + k * 2.4f, "knell", -4f - k * 2f);
		}));
		t.TweenProperty(run, "modulate:a", 0f, 0.25f);
		t.TweenCallback(Callable.From(EndPress));
	}

	private void EndPress()
	{
		if (_pressRun != null && IsInstanceValid(_pressRun)) _pressRun.QueueFree();
		_pressRun = null;
		_pressing = false;
		_nav.Disabled = false;
		_sound.Disabled = false;
		// the footer stops asking for a key once the edition is out, and a key meant for the
		// press run (pressed as it ends) does not turn the page straight past the paper
		UpdateStatus(null);
		Guard(700);
		FocusMain();
	}

	/// <summary>A click during the press run goes straight to the printed paper.</summary>
	public override void _UnhandledInput(InputEvent e)
	{
		// during the press, any click or key skips to the printed edition (never past it)
		var skip = e is InputEventMouseButton { Pressed: true } || e is InputEventKey { Pressed: true, Echo: false };
		if (!_pressing || !skip) return;
		GetViewport().SetInputAsHandled();
		_pressTween?.Kill();
		// the run's own last step would have stopped the presses' noise: a skipped run must stop it too,
		// or the press is heard running on under the next month
		Sfx.StopLoop("press_loop", 0.3f);
		_desk.Position = Vector2.Zero;
		_desk.Modulate = Colors.White;
		_edition.Show(_writer.Write(_game.Facts));
		SetDesk(false, slide: false);
		_edition.FinishReveal();
		EndPress();
		// a second, impatient key must not fly straight past the edition just revealed
		_guardUntil = Time.GetTicksMsec() + 1200;
	}

	private static ulong _guardUntil;

	/// <summary>Ignore keys and clicks for a moment, so one impatient press does not do two things.</summary>
	public static void Guard(ulong ms) => _guardUntil = Math.Max(_guardUntil, Time.GetTicksMsec() + ms);

	public override void _Input(InputEvent e)
	{
		// Escape puts down whatever is in your hand: a cutting, then a drawer. Taken here, before
		// the GUI, so a tooltip left showing by the last click cannot swallow it
		if (!_pressing && e.IsActionPressed("ui_cancel") && Time.GetTicksMsec() >= _guardUntil)
		{
			if (_clipping != null) { CloseClipping(); GetViewport().SetInputAsHandled(); return; }
			if (_onDesk && _desk.CloseDrawer()) { GetViewport().SetInputAsHandled(); return; }
			if (_card == null && !_dev) { ShowPause(); GetViewport().SetInputAsHandled(); return; }
		}
		// a cutting in the hand holds the keyboard: Tab and the arrows go nowhere behind it
		if (_clipping != null && (e.IsActionPressed("ui_focus_next") || e.IsActionPressed("ui_focus_prev")
			|| e.IsActionPressed("ui_up") || e.IsActionPressed("ui_down") || e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (Time.GetTicksMsec() < _guardUntil && (e is InputEventKey { Pressed: true } || e is InputEventMouseButton { Pressed: true }))
			GetViewport().SetInputAsHandled();
	}

	private Control BuildPressRun(Edition e, out List<Control> sheets, out Label copies, out Label title)
	{
		var run = new Control { Modulate = new Color(1, 1, 1, 0), MouseFilter = MouseFilterEnum.Stop };
		run.SetAnchorsPreset(LayoutPreset.FullRect);
		run.OffsetBottom = -FooterHeight;
		run.AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1 });
		title = Print.Label("THE PRESSES ARE RUNNING", Print.Rye, 46, HorizontalAlignment.Center, Print.Paper);
		title.AnchorRight = 1; title.OffsetTop = 70;
		run.AddChild(title);
		var sub = Print.Label(e.DatelineCentre, Print.FellIt, 18, HorizontalAlignment.Center, new Color(Print.Paper, 0.7f));
		sub.AnchorRight = 1; sub.OffsetTop = 130;
		run.AddChild(sub);
		copies = Print.Label("0 COPIES", Print.Rye, 30, HorizontalAlignment.Center, Print.Paper);
		copies.AnchorRight = 1; copies.OffsetTop = 160;
		var skip = Print.Label("click, or press any key, to see the edition", Print.FellIt, 15, HorizontalAlignment.Center, new Color(Print.Paper, 0.75f));
		skip.AnchorTop = skip.AnchorBottom = 1; skip.AnchorRight = 1; skip.OffsetTop = -40; skip.OffsetBottom = -14;
		// the hint stays above the sheets as they land, for the whole run
		skip.ZIndex = 20;
		run.AddChild(skip);
		sheets = new List<Control>();
		var rng = new RandomNumberGenerator { Seed = (ulong)(e.DatelineCentre.GetHashCode() & 0x7fffffff) };
		for (var i = 0; i < 5; i++)
		{
			var sheet = new PanelContainer { Size = new Vector2(520, 330) };
			var st = Print.Box(Print.Paper, Print.Ink, 0, 18);
			st.ShadowColor = new Color(0, 0, 0, 0.6f); st.ShadowSize = 10;
			sheet.AddThemeStyleboxOverride("panel", st);
			var v = new VBoxContainer();
			v.AddThemeConstantOverride("separation", 4);
			v.AddChild(Print.Label(e.Masthead, Print.Rye, 30, HorizontalAlignment.Center));
			v.AddChild(Print.Rule(3, 1, 2));
			v.AddChild(Print.Label(e.Lead.Headline, Print.Rye, 34, HorizontalAlignment.Center));
			for (var k = 0; k < 6; k++) v.AddChild(new ColorRect { Color = new Color(Print.Ink, 0.16f), CustomMinimumSize = new Vector2(0, 7) });
			sheet.AddChild(v);
			sheet.Position = new Vector2(380 + rng.RandfRange(-30, 30), 205 + rng.RandfRange(-14, 14) - i * 3);
			sheet.PivotOffset = new Vector2(260, 165);
			sheet.RotationDegrees = rng.RandfRange(-5, 5);
			sheet.Position += new Vector2(0, 30);
			run.AddChild(sheet);
			sheets.Add(sheet);
		}
		run.AddChild(copies); // above the pile
		AddChild(run);
		return run;
	}

	/// <summary>
	/// Dev (--growth): the counter's dressing and the row of stills (ShopGrowth.cs) for this shop,
	/// laid out alone on the table for a screenshot, as the proof and the still drawer would print them.
	/// </summary>
	private void ShowGrowthPreview()
	{
		var d = _game.Desk();
		var layer = new CanvasLayer { Layer = 40 };
		AddChild(layer);
		var bg = new ColorRect { Color = Print.Table };
		bg.SetAnchorsPreset(LayoutPreset.FullRect);
		layer.AddChild(bg);
		var row = new HBoxContainer { Position = new Vector2(22, 10) };
		row.AddThemeConstantOverride("separation", 14);
		layer.AddChild(row);
		var left = new VBoxContainer();
		left.AddThemeConstantOverride("separation", 4);
		row.AddChild(left);
		Control Strip(DeskModel m)
		{
			var strip = new Control { CustomMinimumSize = new Vector2(824, 292) };
			strip.AddChild(new ColorRect { Color = Print.Paper, Size = new Vector2(824, 292) });
			strip.AddChild(new CounterDressing(m));
			strip.AddChild(new ColorRect { Color = Print.Ink, Position = new Vector2(0, 226), Size = new Vector2(824, 66) });
			var x = 64f;
			foreach (var r in m.Regulars.Take(5))
			{
				var tex = Print.Cut(Cuts.For(r.Segment, !r.Name.StartsWith("Mr."), r.Name));
				if (tex == null) continue;
				const float h = 186f;
				strip.AddChild(new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Position = new Vector2(x, 226 - h + 12), Size = new Vector2(h * tex.GetWidth() / tex.GetHeight(), h) });
				x += 140;
			}
			var title = Print.Label("AT THE COUNTER", Print.Rye, 14, HorizontalAlignment.Right, wrap: false);
			title.Position = new Vector2(824 - 300, 8); title.Size = new Vector2(286, 20);
			strip.AddChild(title);
			return strip;
		}
		string Held(DeskModel m) => string.Join(", ", m.Investments.Where(i => i.Held).Select(i => i.Id));
		left.AddChild(Print.Label($"AS THE SHOP IS · {d.Customers} regulars of {d.CustomerCapacity} · held: {Held(d)}", Print.FellIt, 15, color: Print.Paper, wrap: false));
		left.AddChild(Strip(d));
		// the same counter grown: fifty regulars and every venture taken up
		var grown = new DeskModel { Customers = 50, CustomerCapacity = 70, Regulars = d.Regulars, Investments = d.Investments.Select(i => new InvestmentRow { Id = i.Id, Name = i.Name, Held = true }).ToList() };
		left.AddChild(Print.Label($"GROWN · {grown.Customers} regulars of {grown.CustomerCapacity} · held: every venture", Print.FellIt, 15, color: Print.Paper, wrap: false));
		left.AddChild(Strip(grown));
		var still = new VBoxContainer();
		still.AddChild(Print.Label("THE STILL", Print.Rye, 22, HorizontalAlignment.Center));
		var stills = Math.Max(1, d.StillsFree + d.Brewing.Count);
		still.AddChild(new StillDrawing { Lit = d.Brewing.Count > 0, Stills = stills });
		var others = new StillRow();
		others.Set(stills - 1, Math.Max(0, d.Brewing.Count - 1));
		still.AddChild(others);
		row.AddChild(Print.Slip(still, 10, 330));
	}

	/// <summary>What the scripted reviewer may know: the screen and the game as the player sees it.</summary>
	private System.Text.Json.Nodes.JsonObject DriverState()
	{
		var d = _game.Desk();
		var f = _game.Facts;
		var o = new System.Text.Json.Nodes.JsonObject
		{
			["screen"] = _pressing ? "press" : _clipping != null ? "clipping" : _onDesk ? "proof" : "edition",
			["ended"] = _game.Ended,
			["date"] = $"{d.Year}-{d.Month:00}",
			["cashCents"] = d.CashCents,
			["reputation"] = Math.Round(d.Reputation, 1),
			["heat"] = Math.Round(d.Heat, 1),
			["regulars"] = d.Customers,
			["stillsFree"] = d.StillsFree,
			["canAdvertise"] = d.CanAdvertise,
			["adSpendCents"] = d.AdSpendCents,
			["letters"] = d.Letters.Count,
			["formulas"] = new System.Text.Json.Nodes.JsonArray(d.Formulas.Select(x => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
			{
				["name"] = x.Name, ["priceCents"] = x.PriceCents, ["unitCostCents"] = x.UnitCostCents, ["stock"] = x.Stock, ["claims"] = string.Join(",", x.ClaimIds),
				// the usual batch, and what is left of an earlier recipe (on the shelf, on the fire, and the narcotic only it holds)
				["lastBatch"] = x.LastBatch, ["oldRecipeStock"] = x.OldRecipeStock, ["oldRecipeBrewing"] = x.OldRecipeBrewing, ["oldRecipeNarcotics"] = string.Join(",", x.OldRecipeNarcotics),
			}).ToArray()),
			["lastEdition"] = new System.Text.Json.Nodes.JsonObject
			{
				["deaths"] = f.Deaths.Count, ["inquests"] = f.Inquests.Count, ["joined"] = f.Joined.Count, ["left"] = f.Left.Count,
				["bottlesSold"] = f.Sales.Sum(x => x.Bottles),
			},
		};
		return o;
	}

	private Control? _clipping;

	private void CloseClipping()
	{
		if (_clipping == null) return;
		Sfx.Play("slip", -4f, 0.04f, 0.85f);
		_clipping.QueueFree();
		_clipping = null;
		((ShaderMaterial)_press.Material).SetShaderParameter("speck", _onDesk ? 0.0f : 0.16f);
		if (_clipOpener != null && IsInstanceValid(_clipOpener) && _clipOpener.IsVisibleInTree()) _clipOpener.GrabFocus(); else FocusMain();
	}

	private Control? _clipOpener;

	/// <summary>The cutting behind a paper item: laid over the edition; any click puts it down.</summary>
	private void ShowClipping(Clipping c)
	{
		// remember what the reader took it up from, to hand the keyboard back there
		_clipOpener = GetViewport().GuiGetFocusOwner();
		_clipping?.QueueFree();
		Sfx.Play("slip");
		var shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Stop };
		shade.SetAnchorsPreset(LayoutPreset.FullRect);
		shade.OffsetBottom = -FooterHeight;
		var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
		centre.SetAnchorsPreset(LayoutPreset.FullRect);
		shade.AddChild(centre);

		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 22);
		var tex = Print.Cut(c.Cut);
		if (tex != null)
		{
			var img = new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(170, 290) };
			var framed = Print.Panel(img, Print.Box(new Color(0, 0, 0, 0), Print.Ink, 2, 8));
			framed.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			row.AddChild(framed);
			Anim.Breathe(img, 0.01f, 2.8f);
		}
		var text = new VBoxContainer { CustomMinimumSize = new Vector2(400, 0) };
		text.AddThemeConstantOverride("separation", 6);
		text.AddChild(Print.Label(c.Kicker, Print.Fell, 14));
		text.AddChild(Print.Label(c.Title, Print.Rye, 30));
		text.AddChild(Print.Rule(3, 1, 2));
		foreach (var line in c.Lines) text.AddChild(Print.Body(Print.Escape(line), 17, justify: false));
		text.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
		text.AddChild(Print.Label("Put it down. (Click, or Escape.)", Print.FellIt, 14, color: Print.Faint));
		row.AddChild(text);
		var card = Print.Slip(row, 20);
		card.RotationDegrees = -1.2f;
		centre.AddChild(card);
		shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) CloseClipping(); };
		AddChild(shade);
		_clipping = shade;
		Anim.Settle(card);
		((ShaderMaterial)_press.Material).SetShaderParameter("speck", 0.0f);
	}

	private void CountCash(long from, long to, float seconds)
	{
		// coins counted onto the pile, then the till: a bell if the month paid, a dull drawer if not
		if (to != from)
		{
			var coins = to > from ? 9 : 4;
			var ct = CreateTween();
			for (var k = 0; k < coins; k++)
			{
				var db = -8f - k * 0.8f;
				ct.TweenCallback(Callable.From(() => Sfx.Play("coin", db, 0.12f)));
				ct.TweenInterval(seconds / coins * (0.6f + 0.08f * k));
			}
			var paid = _game.Facts.CashCents >= _game.Facts.CashStartCents;
			ct.TweenCallback(Callable.From(() => { if (paid) Sfx.Play("till", -3f); else Sfx.Play("ticket", 0f, 0.02f, 0.55f); }));
		}
		var t = CreateTween();
		// the footer quotes the same figure as the books: closing cash against the month's opening,
		// purchases made at the bench included, so it can never disagree with THE MONTH IN BRIEF
		var f = _game.Facts;
		_monthDelta = f.CashCents - f.CashStartCents;
		t.TweenMethod(Callable.From<float>(v => UpdateStatus((long)Mathf.Round(v))), (float)from, (float)to, seconds)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
	}

	private void ShowEdition()
	{
		_edition.Show(_writer.Write(_game.Facts));
		SetDesk(false);
	}

	private void SetDesk(bool desk, bool slide = true)
	{
		var was = _onDesk;
		_onDesk = desk && !_game.Ended;
		if (_onDesk) _desk.Bind(_game);
		_desk.Visible = _onDesk;
		_wood.Visible = _onDesk;
		// Tab from the footer reaches into the paper only while the paper is up
		if (_onDesk) Callable.From(WireDesk).CallDeferred();
		else Callable.From(_edition.WireFocus).CallDeferred();
		_edition.Visible = !_onDesk;
		if (_onDesk && _desk.DeathPresent) Sfx.Loop("death", -14f, 2.0f);
		else Sfx.StopLoop("death", 0.8f);
		// moving across the table: the next thing slides in from the side it lies on
		if (slide && was != _onDesk)
		{
			Sfx.Play("page", -2f);
			var view = _onDesk ? (Control)_desk : _edition;
			view.Position = new Vector2(_onDesk ? 70 : -70, 0);
			view.Modulate = new Color(1, 1, 1, 0);
			var t = view.CreateTween().SetParallel();
			t.TweenProperty(view, "position:x", 0f, 0.24f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.TweenProperty(view, "modulate:a", 1f, 0.18f);
		}
		_nav.Text = _onDesk ? "☜ LAST EDITION" : (_game.Ended ? "BEGIN AGAIN" : "TO THE PROOF ☞");
		UpdateStatus(null);
		if (!_pressing) Callable.From(FocusMain).CallDeferred();
		var mat = (ShaderMaterial)_press.Material;
		mat.SetShaderParameter("speck", _onDesk ? 0.0f : 0.16f);
		mat.SetShaderParameter("wobble", _onDesk ? 0.25f : 0.55f);
	}

	/// <summary>The footer line; <paramref name="cash"/> overrides the figure while it counts.</summary>
	private long? _monthDelta;

	/// <summary>
	/// The footer's pieces in the order they are printed: each in every form it can take, the fullest
	/// first, and its turn to be shortened (the lowest first: the forms that lose nothing, the date
	/// and "cash now", before the one that loses the suspicion's word). Nothing is ever left out: the
	/// date, the cash, the suspicion, the letters waiting and the regulars are all there at every
	/// size of type, abbreviated as far as the line needs.
	/// </summary>
	private readonly List<(string[] Forms, int Turn)> _statusParts = new();

	private void UpdateStatus(long? cash)
	{
		if (_status == null || _game == null) return;
		var d = _game.Desk();
		// the bottle's label, wherever the cut is printed, carries the shop's own remedy
		LabelledCut.Remedy = d.Formulas.FirstOrDefault()?.Name;
		LabelledCut.PriceCents = d.Formulas.FirstOrDefault()?.PriceCents ?? 0;
		var inv = System.Globalization.CultureInfo.InvariantCulture;
		var first = new System.DateTime(d.Year, d.Month, 1);
		// "June 1885", "Jun. 1885", "Jun. ’85"
		var month = new[] { first.ToString("MMMM yyyy", inv), first.ToString("MMM. yyyy", inv).Replace("May.", "May"), first.ToString("MMM. ’yy", inv).Replace("May.", "May") };
		var parts = _statusParts;
		parts.Clear();
		var n = d.Letters.Count;
		var letters = n == 0 ? null : new[] { $"{n} letter{(n == 1 ? "" : "s")} waiting", $"{n} letter{(n == 1 ? "" : "s")}" };
		var regulars = new[] { $"{d.Customers} regulars", $"{d.Customers} regulars", $"{d.Customers} reg." };
		if (_pressing) parts.Add((new[] { "☞ Click, or press any key, to see the edition.", "☞ Click, or any key, for the edition." }, 0));
		else if (_game.Ended)
			parts.Add((_game.Facts.Career is { } c
				? new[]
				{
					$"The business is closed after {(c.Months >= 24 ? $"{c.Months / 12} years" : $"{c.Months} months")}: {c.Bottles:N0} bottles sold, {c.Deaths} dead. The paper has the last word.",
					$"Closed after {(c.Months >= 24 ? $"{c.Months / 12} years" : $"{c.Months} months")}: {c.Bottles:N0} bottles sold, {c.Deaths} dead.",
				}
				: new[] { "The business is closed. The paper has the last word.", "The business is closed." }, 0));
		else if (_onDesk)
		{
			// at the bench: the month, the money and the talk, which a drawer's letter may ask about, kept
			// in view here on the black, where an open drawer never dims them
			var money = EditionWriter.Money(cash ?? d.CashCents);
			parts.Add((month, 0));
			parts.Add((new[] { $"cash now {money}", $"cash {money}", $"cash {money}" }, 1));
			parts.Add((new[] { $"suspicion: {DeskView.Talk(d.Heat)} ({d.Heat:0} of 100)", $"suspicion {d.Heat:0} of 100", $"susp. {d.Heat:0} of 100" }, 3));
			if (letters != null) parts.Add((letters, 2));
			parts.Add((regulars, 4));
		}
		else
		{
			// reading the paper: say which edition it is, and quote its closing figure as the books'
			// figure, so it can never seem to disagree with the cash in hand after a month's spending
			var f = _game.Facts;
			var printed = f.FirstEdition ? EditionWriter.FirstSaturday(f.Year, f.Month) : EditionWriter.PublicationDate(f.Year, f.Month);
			var day = printed.ToString("MMM. d", inv).Replace("May.", "May");
			parts.Add((new[] { $"The Gazette of {printed.ToString("MMMM d", inv)}", $"Gazette of {day}", $"Paper of {day}" }, 0));
			var closed = cash ?? f.CashCents;
			var dm = _monthDelta ?? (f.FirstEdition ? (long?)null : f.CashCents - f.CashStartCents);
			var books = dm is long m ? (m == 0 ? ", the books even" : $", the books {(m > 0 ? "up" : "down")} {EditionWriter.Money(Math.Abs(m))}") : "";
			var since = cash == null ? d.CashCents - f.CashCents : 0;
			if (since == 0) parts.Add((new[] { $"cash {EditionWriter.Money(closed)}{books}", $"cash {EditionWriter.Money(closed)}" }, 3));
			else
			{
				parts.Add((new[] { $"the books closed at {EditionWriter.Money(closed)}", $"books closed at {EditionWriter.Money(closed)}", $"closed at {EditionWriter.Money(closed)}" }, 1));
				parts.Add((new[] { $"cash now {EditionWriter.Money(d.CashCents)}, {EditionWriter.Money(Math.Abs(since))} {(since < 0 ? "spent" : "taken")} since", $"cash now {EditionWriter.Money(d.CashCents)}", $"cash {EditionWriter.Money(d.CashCents)}" }, 3));
			}
			parts.Add((month.Select(x => "now " + x).ToArray(), 0));
			if (letters != null) parts.Add((letters, 2));
			parts.Add((regulars, 4));
		}
		FitStatus();
	}

	/// <summary>
	/// Sets the footer on one line. While it is too long, the pieces take their shorter forms, a
	/// round at a time: every piece's second form (in the order of its turn) before any piece's third.
	/// No piece is left out.
	/// </summary>
	private void FitStatus()
	{
		if (_status == null || _statusParts.Count == 0) return;
		var parts = _statusParts;
		var at = new int[parts.Count];
		string Line() => string.Join(" · ", parts.Select((p, k) => p.Forms[Math.Min(at[k], p.Forms.Length - 1)]));
		var room = _status.Size.X;
		var font = _status.GetThemeFont("font");
		var size = _status.GetThemeFontSize("font_size");
		bool TooLong() => room > 1 && font.GetStringSize(Line(), HorizontalAlignment.Left, -1, size).X > room;
		var order = Enumerable.Range(0, parts.Count).OrderBy(k => parts[k].Turn).ToList();
		var rounds = parts.Max(p => p.Forms.Length) - 1;
		for (var round = 0; round < rounds && TooLong(); round++)
			foreach (var k in order)
			{
				if (!TooLong()) break;
				if (at[k] == round && round + 1 < parts[k].Forms.Length) at[k]++;
			}
		var text = Line();
		if (_status.Text != text) _status.Text = text;
	}

	// ---------- a stop from outside (the window manager's kill, Ctrl+C in a terminal) ----------

	private static System.Runtime.InteropServices.PosixSignalRegistration? _onTerm, _onInt;

	/// <summary>
	/// A SIGTERM or SIGINT is taken as SAVE, AND QUIT: the shop is saved and the game quits from its
	/// own main loop. Left to the runtime, the signal ended the process from another thread, with
	/// the engine's threads unjoined ("A Thread object is being destroyed without its completion
	/// having been realized") and the month's last changes unsaved.
	/// </summary>
	private void HandleStopSignals()
	{
		void Stop(System.Runtime.InteropServices.PosixSignalContext ctx)
		{
			ctx.Cancel = true;
			Callable.From(() =>
			{
				if (!IsInstanceValid(this)) return;
				SaveNow();
				GetTree().Quit();
			}).CallDeferred();
		}
		try
		{
			_onTerm?.Dispose();
			_onInt?.Dispose();
			_onTerm = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGTERM, Stop);
			_onInt = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGINT, Stop);
		}
		catch (Exception) { /* a platform without POSIX signals: nothing to take */ }
	}

	public override void _ExitTree()
	{
		_onTerm?.Dispose();
		_onInt?.Dispose();
		_onTerm = _onInt = null;
		HushForExit();
	}

	/// <summary>
	/// On the way out, the room's hum (and any other sound still running) is stopped by hand, and the
	/// sound server given a moment to let go of it. Left to the engine, a player is only stopped as
	/// it is deleted, and the server lets go of a stopped sound on its own thread, at its next mix;
	/// the quit often beat it to it, and the log closed with "ObjectDB instances were leaked at exit"
	/// (an AudioStreamWAV and its playback). A tenth of a second, once, as the game closes.
	/// </summary>
	private void HushForExit()
	{
		if (_sfx == null || !IsInstanceValid(_sfx)) return;
		var any = false;
		foreach (var p in Print.Descendants<AudioStreamPlayer>(_sfx))
		{
			any |= p.Playing || p.StreamPaused;
			p.Stop();
			p.Stream = null;
		}
		if (any) OS.DelayMsec(100);
	}

	private Sfx? _sfx;
}

/// <summary>A plain scripted proprietor, for screenshots and end-to-end smoke tests.</summary>
public static class Autoplay
{
	/// <summary>Ounces of laudanum per bottle in the scripted recipe (--dose).</summary>
	public static double Laudanum = 0.25;
	public static long AdCents = 300;
	/// <summary>Dev (--modest): the scripted proprietor sets only a modest claim, so a narcotic-free game keeps a clean name.</summary>
	public static bool Modest;

	private static (string, double)[] Recipe(double capacity) =>
		new (string, double)[] { ("grain_alcohol", 2), ("sugar_syrup", 1), ("peppermint_oil", 0.5), ("laudanum", Laudanum), ("water", capacity - 3.5 - Laudanum) };

	private static void Try(string what, string? error)
	{
		if (error != null) GD.Print($"autoplay: {what} refused: {error}");
	}

	public static void OneMonth(IGame game)
	{
		var d = game.Desk();
		foreach (var l in d.Letters) Try("resolve", game.Resolve(l.InstanceId, l.Choices[0].Id));
		if (d.Formulas.Count == 0)
		{
			var recipe = Recipe(d.BottleCapacityOunces);
			foreach (var (id, oz) in recipe) Try("buy " + id, game.Buy(id, oz * 40));
			Try("create formula", game.CreateFormula("Dr. ——'s Celebrated Panacea", recipe, "simple_mix", 60));
			d = game.Desk();
			if (d.Formulas.Count == 0) { game.GoToPress(); return; }
		}
		var f = d.Formulas[0];
		if (f.ClaimIds.Count == 0)
		{
			// the usual scripted proprietor promises a cure; --modest keeps a label the careful households trust
			var claims = d.Claims.Select(c => c.Id).Where(c => c is "soothes_nerves" || !Modest && c is "cures_consumption").ToList();
			Try("claims", game.SetClaims(f.Id, claims));
		}
		if (d.CanAdvertise && d.AdSpendCents != AdCents) Try("ads", game.SetAdSpend(AdCents));
		var recipeNow = Recipe(d.BottleCapacityOunces);
		if (f.MaxBrewable < 30)
			foreach (var (id, oz) in recipeNow)
				Try("restock " + id, game.Buy(id, oz * 30));
		d = game.Desk();
		var max = d.Formulas[0].MaxBrewable;
		if (d.StillsFree > 0 && max > 0) Try("brew", game.Brew(f.Id, max));
		GD.Print($"autoplay: {d.Year}-{d.Month:00} cash {EditionWriter.Money(d.CashCents)}, regulars {d.Customers}, stock {d.Formulas[0].Stock}, brewed {max}");
		game.GoToPress();
	}
}
