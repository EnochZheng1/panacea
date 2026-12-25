using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>A notice left half made.</summary>
public sealed record DeskDraft(int Month, string Remedy, string? Head, string? Claim, string? Quote, int Size, int Tab);

/// <summary>
/// The copy desk. Next edition's page is on the left, locked up in its iron, with a hole in it, beside last month's deaths; the lines that may
/// be printed are in the case on the right, each with about how many it would bring. Lift one, and it goes over and drops into the frame; and
/// under the case are the ones who'd read it, and what it all comes to.
/// </summary>
public partial class CopyDesk : Control
{
	private const float X = 834, W = 428, PageX = 32, PageY = 80;
	private static readonly string[] Kinds = { "headline", "claim", "quote" };
	private readonly YearMain _main;
	private readonly Control _form = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _side = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _air = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly DeskPage _page;
	private readonly DeskPencil _pencil = new();
	private readonly DeskPrinter _printer = new();
	private readonly DeskMouse _mouse = new();
	private readonly TextureRect[] _quoins = new TextureRect[4];
	private readonly DeskCase _case;
	private readonly DeskPanel _panel;
	private readonly List<(string Id, DeskTab Tab)> _bottles = new();
	private readonly DeskTab[] _tabs = new DeskTab[3];
	private readonly List<DeskSize> _sizes = new();
	private readonly Label _says, _why;
	private readonly Button _go;
	private readonly Button _none;
	private readonly string _noneWas;
	private DeskCopy _copy;
	private int _tab;
	private bool _asked;
	private string _line = "", _note = "";
	private Control? _on;
	private ulong _pickedAt;
	private string _pickedId = "";
	private float _jolt = 9, _lock = 9;
	private Game G => _main.G;
	private bool Post => G.Year == 1887;

	public CopyDesk(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		LargePrint.NoFit(this);
		// the size that was taken last time, or the nearest to it that the till will stretch to
		var last = G.S.Ads.LastOrDefault(a => (a.Month > Game.Last86) == Post);
		var size = Enumerable.Range(0, G.SizesNow.Length).LastOrDefault(i => i <= (last?.Size ?? 1) && G.CanAfford(i));
		_copy = new DeskCopy(Post ? G.Mailed.Id : "panacea", null, null, null, size);
		// what was in the frame is still there after a visit to the back room
		if (main.Desk is { } d && d.Month == G.S.Month)
		{
			// unless what it speaks of has stopped since
			string? Still(string? id, string kind) => G.Lines(kind).Any(l => l.Id == id) ? id : null;
			_copy = new DeskCopy(Post ? _copy.Remedy : d.Remedy, Still(d.Head, "headline"), Still(d.Claim, "claim"), Still(d.Quote, "quote"), G.CanAfford(d.Size) ? d.Size : size);
			_tab = d.Tab;
		}

		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(DeskArt.Table(new Vector2(824, 236), new Vector2(330, 420)));

		// ---------- the page, in its iron ----------
		AddChild(_form);
		_page = new DeskPage(G, 800 - PageY, 640, lit: true) { Position = new Vector2(PageX, PageY) };
		_form.AddChild(_page);
		_page.AddChild(_pencil);
		_form.AddChild(DeskArt.Pic("chase_side", PageX - 22, PageY - 2, 24, 1.6f));
		_form.AddChild(DeskArt.Pic("chase_side", PageX + DeskPage.W - 2, PageY - 2, 24, 1.6f));
		_form.AddChild(DeskArt.Pic("chase_top", PageX - 20, PageY - 22, 800, 1.6f));
		_form.AddChild(DeskArt.Pic("chase_top", PageX - 20, 780, 800, 1.6f));
		for (var i = 0; i < 2; i++)
			for (var k = 0; k < 2; k++)
				_form.AddChild(_quoins[i * 2 + k] = DeskArt.Pic(k == 0 ? "quoin_a" : "quoin_b", PageX + DeskPage.W - 16, 214 + i * 330, 16, 1.2f));
		// whoever's setting the rest of it, and whoever's waiting for him to go home
		_form.AddChild(_mouse);
		_form.AddChild(_printer);
		_printer.Position = new Vector2(-4, 474);
		_printer.Another += _page.Another;
		// pointing at a place in the notice pulls out the drawer that fills it
		for (var i = 0; i < 3; i++) { var n = i; var hand = new Spot(() => _page.Notice!.At(Kinds[n])); hand.Hit += () => Drawer(n, false); _page.AddChild(hand); }

		// ---------- the case ----------
		AddChild(_side);
		var made = Post ? new List<Remedy> { G.Mailed } : G.S.Remedies.Where(r => r.Made && !r.Powder).ToList();
		if (made.Count > 0 && made.All(r => r.Id != _copy.Remedy)) _copy = _copy with { Remedy = made[0].Id };
		var bw = (W - 8 * (made.Count - 1)) / Math.Max(1, made.Count);
		string Called(Remedy r) => Post ? F($"THE {G.Short(r).ToUpperInvariant()}, BY POST") : F($"THE {G.Short(r).ToUpperInvariant()}");
		var bt = made.Count == 0 ? 14 : DeskTab.Common(made.Select(Called), bw, false);
		for (var i = 0; i < made.Count; i++)
		{
			var id = made[i].Id;
			var b = new DeskTab(Called(made[i]), bt, false);
			b.Pressed += () => { if (_copy.Remedy == id) return; Sfx.Play("slip"); _copy = _copy with { Remedy = id }; Settle(); };
			_side.AddChild(Kit.At(b, X + i * (bw + 8), 60, bw, 25));
			_bottles.Add((id, b));
		}
		string[] names = { T("A HEADLINE"), T("A PROMISE"), T("THEIR WORDS") };
		for (var i = 0; i < 3; i++)
		{
			var t = i;
			var b = _tabs[i] = new DeskTab(names[i], DeskTab.Common(names, 138, true), true);
			b.Pressed += () => Drawer(t, true);
			_side.AddChild(Kit.At(b, X + i * 145, 89, 138, 27));
			b.Pointed += Point;
		}
		var rows = Post ? 2 : 1;
		var high = Post ? 46f : 61f;
		const float panelY = 448;
		var sizeY = panelY - 6 - rows * high - (rows - 1) * 5;
		_side.AddChild(_case = new DeskCase(new Rect2(X, 120, W, sizeY - 6 - 120), Post));
		_case.Picked += Pick;
		_case.Pointed += Point;
		// (asked of the rules, with whatever headline there is: it's the promise that does it)
		_case.Talk = s => s.Kind == "claim" && G.Lines("headline").FirstOrDefault() is { } any && G.ForecastCopy(new Copy(_copy.Remedy, any.Id, s.Id, null, 0)).FirstOrDefault(e => e.Kind == Stat.Talk && e.Amount > 0) is { } e ? G.ChipOf(e).Text : "";
		_case.Over = () => _tabs[_tab];
		_case.Below = () => _sizes[_copy.Size];
		float[] ws = Post ? new[] { 211f, 211f, 211f, 211f } : new[] { 126f, 128f, 162f };
		var sx = X;
		for (var i = 0; i < G.SizesNow.Length; i++)
		{
			var n = i;
			var b = new DeskSize(i, T(G.SizesNow[i].Name).ToUpperInvariant(), Post);
			b.Pressed += () => { if (_copy.Size == n) return; Sfx.Play("quoin"); _lock = 0; _copy = _copy with { Size = n }; Settle(); };
			_side.AddChild(Post ? Kit.At(b, X + i % 2 * 217, sizeY + i / 2 * (high + 5), ws[i], high) : Kit.At(b, sx, sizeY, ws[i], high));
			sx += ws[i] + 6;
			b.Pointed += Point;
			_sizes.Add(b);
		}
		_side.AddChild(_panel = new DeskPanel(new Rect2(X, panelY, W, 210), Post, Weather.For(G.S.Month, G.Seed)));
		_panel.Pointed += says => { _note = says; Line(); };
		_says = Kit.Italic("", 18, color: Print.Paper);
		_side.AddChild(_says);

		// ---------- the lever ----------
		_go = Kit.Lever(T("SEND TO PRESS ☞"), W, 47, () => { if (_copy.Whole is { } c && G.CanPrint(c)) Send(c); }, 25);
		_go.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.78f));
		_side.AddChild(Kit.At(_go, X, 712, W, 47));
		_why = Kit.Italic("", 18, HorizontalAlignment.Center, Print.Paper);
		_why.MouseFilter = MouseFilterEnum.Ignore;
		_go.AddChild(_why);
		_noneWas = G.Year == 1885 ? T("PRINT NOTHING THIS MONTH") : T("PRINT NOTHING");
		var wide = G.Year == 1885 ? 270 : 170;
		_none = Small(_noneWas, X, wide, Nothing);
		void Off() => _main.Desk = new(G.S.Month, _copy.Remedy, _copy.Head, _copy.Claim, _copy.Quote, _copy.Size, _tab);
		if (Post) Small(T("BACK TO THE TABLE"), X + wide + 8, W - wide - 8, () => { Off(); if (G.ToRound()) _main.Show(); });
		else Small(T("BACK ROOM"), X + wide + 8, G.Year == 1885 ? W - wide - 8 : 126, () => { Off(); _main.ShowBackRoom(_copy.Remedy); });
		if (G.Year == 1886) Small(T("THE MAP"), X + wide + 142, W - wide - 142, () => { Off(); if (G.ToRound()) _main.Show(); });
		AddChild(_air);
	}

	private Button Small(string text, float x, float w, Action pressed)
	{
		var b = Print.Button(text, 13, solid: false, sound: "slip");
		Dark(b, false);
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
		b.AddThemeStyleboxOverride("focus", ring);
		b.Pressed += pressed;
		_side.AddChild(Kit.At(b, x, 765, w, 30));
		return b;
	}

	private static void Dark(Button b, bool on)
	{
		b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, 2, 2));
		b.AddThemeStyleboxOverride("hover", Print.Box(on ? Kit.White : new Color("3a3434"), Print.Paper, 3, 2));
		b.AddThemeStyleboxOverride("pressed", Print.Box(Print.Paper, Print.Paper, 3, 2));
		foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
	}

	public override void _Ready()
	{
		Settle(true);
		Drawer(_tab, false);
		foreach (var b in _side.GetChildren().OfType<Button>().Where(b => b.Text.Length > 0 && b != _go)) b.AddThemeFontSizeOverride("font_size", DeskArt.Fit(b.Text, Print.Rye, b.Size.X - 16, LargePrint.Wood(14), 11));
		YearMain.Start(_case.All.FirstOrDefault() ?? (Control)_none);
		if (Motion.S(1) <= 0) return;
		// the page is slid on to the stone, and the case pulled up beside it. (Everything can be pressed from the start)
		Cues.On(this).Over(0, 0.26f, f => { _form.Position = new Vector2(-70 * (1 - f), 0); _side.Position = new Vector2(46 * (1 - f), 0); }).Go();
	}

	// ---------- what's done at it ----------

	/// <summary>Pulls out one of the three drawers.</summary>
	private void Drawer(int t, bool heard)
	{
		if (heard && _tab != t) Sfx.Play("slip");
		_tab = t;
		Case();
		Marks();
	}

	private void Case()
	{
		_case.Set(Kinds[_tab], G.Slugs(Kinds[_tab], _copy.Remedy, _copy.Head, _copy.Claim, _copy.Quote, _copy.Size));
		foreach (var t in _tabs) t.FocusNeighborBottom = _case.All.Count > 0 ? _case.All[0].GetPath() : _sizes[_copy.Size].GetPath();
		foreach (var b in _sizes.Take(Post ? 2 : 3)) b.FocusNeighborTop = _case.All.Count > 0 ? _case.All[^1].GetPath() : _tabs[_tab].GetPath();
	}

	private void Pick(DeskSlug b)
	{
		var (kind, id) = (b.S.Kind, b.S.Id);
		// (the second of two quick presses isn't a change of mind)
		if (_pickedId == id && Time.GetTicksMsec() - _pickedAt < 380 && Motion.S(1) > 0) return;
		(_pickedId, _pickedAt) = (id, Time.GetTicksMsec());
		var out_ = _copy.Of(kind) == id;
		var from = b.Words.GetCenter();
		var (face, type) = (kind == "quote" ? Print.FellIt : Print.Rye, kind == "quote" ? 18 : 15);
		var title = b.Title;
		var notice = _page.Notice!;
		var page = _page.GlobalPosition;
		if (out_)
		{
			var was = page + notice.At(kind).GetCenter();
			var at = notice.TypeOf(kind);
			_copy = _copy.With(kind, null);
			Settle();
			Sfx.Play("slug_out");
			if (Motion.S(1) <= 0) return;
			var back = new DeskFlier(title, face, at, type);
			_air.AddChild(back);
			Cues.On(back).Over(0, 0.17f, f => back.Fly(was, from, f), Ease.Both).At(0.17f, back.QueueFree).Go();
			return;
		}
		_copy = _copy.With(kind, id);
		notice.Hole(kind);
		// (what they make of it is what's to be read now, and not what's to be said about the slug)
		(_on, _note) = (null, "");
		// the rules have it already; the page and the crowd have it when it's home
		Settle(false, kind);
		void Home()
		{
			if (_copy.Of(kind) != id) return;
			notice.Home(kind);
			_jolt = 0;
			_printer.Notice(new Vector2(1, -0.7f));
			_mouse.Start();
			Sfx.Play("slug", 0, 0.03f, title.Length < 18 ? 1.1f : title.Length > 32 ? 0.9f : 1);
			Told(kind);
		}
		if (Motion.S(1) <= 0) { Home(); return; }
		var flier = new DeskFlier(title, face, type, notice.TypeOf(kind));
		_air.AddChild(flier);
		Vector2 To() => page + notice.At(kind).GetCenter();
		Cues.On(flier).Over(0, 0.2f, f => flier.Fly(from, To(), f), Ease.Both).At(0.2f, () => { flier.QueueFree(); Home(); }).Go();
	}

	/// <summary>What they make of what has just gone in.</summary>
	private void Told(string kind)
	{
		var d = Now;
		var slug = _case.All.FirstOrDefault(s => s.S.In);
		if (slug != null && slug.S.Kind == kind && slug.S.Used >= 2) _panel.React(Mood.Refuse, 3);
		else if (d.Whole && d.AllSo) _panel.React(Mood.Thanks, 1);
		else if (kind == "claim" && slug is { Amiss: { Length: > 0 } }) _panel.React(Mood.Glad, 2);
	}

	private Desk Now => G.DeskFor(_copy.Remedy, _copy.Head, _copy.Claim, _copy.Quote, _copy.Size);

	/// <summary>Off it goes, with or without a notice in it; and the page is seen to go.</summary>
	private void Send(Copy? c)
	{
		if (Motion.Now == Motion.Level.All && G.S.Phase == Phase.Desk) PressRoom.Carry(_form, _side);
		_main.Press(c);
	}

	/// <summary>Printing nothing: it says what that means, and then it's done if it's asked for again.</summary>
	private void Nothing()
	{
		if (_asked) { Send(null); return; }
		_asked = true;
		_printer.Notice(new Vector2(0.2f, -0.1f), 2.4f);
		Said(false);
	}

	/// <summary>Everything as it stands now. <paramref name="coming"/> is a line that's still on its way.</summary>
	private void Settle(bool now = false, string? coming = null)
	{
		_asked = false;
		_page.Set(_copy, now);
		foreach (var (id, b) in _bottles) b.Set(id == _copy.Remedy);
		Marks();
		Case();
		_ = coming;
		Said(now);
	}

	/// <summary>
	/// The one line for whatever there is to say: what the proprietor knows about them, or what's wanted next; and, while something's under the
	/// hand, what there is to say about that. It's always here, so that it never lies over a thing that could be chosen.
	/// </summary>
	private void Line()
	{
		_says.Text = _note.Length > 0 ? _note : _line;
		DeskArt.Fit(_says, W - 4, 48, LargePrint.Pick(18, 19, 20), 14);
		_says.Position = new Vector2(X + 2, _panel.Position.Y + _panel.Size.Y + 4);
	}

	private void Point(DeskButton b, bool on)
	{
		if (!on && _on != b) return;
		_on = on ? b : null;
		_note = on ? Of(b) : "";
		Line();
	}

	/// <summary>As much of it as goes on two lines, the most to the purpose first.</summary>
	private static string Of(DeskButton b)
	{
		var says = "";
		foreach (var n in b.Notes)
		{
			var more = says.Length == 0 ? n : says + Space + n;
			if (says.Length > 0 && DeskArt.Set(more, Print.FellIt, LargePrint.Pick(17, 18, 19), W - 4).Lines > 2) break;
			says = more;
		}
		return says;
	}

	private void Marks()
	{
		var want = _copy.Head == null ? 0 : _copy.Claim == null ? 1 : -1;
		for (var i = 0; i < 3; i++) _tabs[i].Set(i == _tab, _copy.Of(Kinds[i]) != null, i == want && i != _tab);
	}

	private void Said(bool now)
	{
		var d = Now;
		var poor = G.S.Cash < G.SizesNow[0].Cents;
		var some = _copy.Head != null || _copy.Claim != null;
		for (var i = 0; i < _sizes.Count; i++) _sizes[i].Set(G.SizeOfIt(i, _copy.Remedy, _copy.Head, _copy.Claim, _copy.Quote), i == _copy.Size, some, !G.CanAfford(i));
		// the panel
		var none = G.DeskFor(_copy.Remedy, null, null, null, _copy.Size);
		var means = Post ? T("With nothing in the papers, hardly anybody writes who hasn’t written before. It costs nothing.") : none.Says + Space + T("No talk, and nothing to pay.");
		if (_asked) _panel.Set(none with { BackWords = "" }, means + Space + T("Press it again, if that’s what you mean."), now);
		else if (!some) _panel.Set(none with { BackWords = "" }, Post ? T("Nobody has heard of you out there. That’s what a headline’s for.") : none.Says, now);
		else _panel.Set(d, "", now);
		_none.Text = _asked ? T("PRINT NOTHING ☞") : _noneWas;
		Dark(_none, _asked);

		// under it: what the proprietor knows about them, or what's wanted next
		var hint = G.HintHere();
		var line = poor ? Post ? T("There isn’t twenty dollars in the till. They’ll print it, and wait for the money.") : T("There isn’t two dollars in the till. The Gazette will print it, and wait for the money.")
			: d.Whole ? d.Says
			: _copy.Head == null ? !some && hint != null && Panacea.UI.Settings.Suggestions ? $"☞ {hint.Say}{Space}{hint.Why}" : T("Lift a headline into the frame. It says whom the notice is for.")
			: T("Now a promise. It is the part they believe.");
		_line = line;
		if (_on is DeskButton under) _note = Of(under);
		Line();

		// the lever says why it's shut
		var shut = _copy.Whole == null || !G.CanPrint(_copy.Whole);
		// (and comes up under the hand when it isn't any more)
		if (_go.Disabled && !shut && !now && Motion.S(1) > 0) { _go.PivotOffset = _go.Size / 2; Cues.On(_go).Over(0, 0.22f, f => _go.Scale = new Vector2(1, 0.55f + 0.45f * f), Ease.Back).Go(); }
		_go.Disabled = shut;
		_why.Visible = shut;
		_why.Text = d.Shut ?? "";
		_go.AddThemeFontSizeOverride("font_size", shut ? 16 : 25);
		var box = Print.Box(Print.Ink, new Color(Print.Paper, 0.7f), 2, 2);
		box.ContentMarginBottom = 22;
		_go.AddThemeStyleboxOverride("disabled", box);
		if (shut) { DeskArt.Fit(_why, W - 20, 24, LargePrint.Pick(18, 19, 20), 14); _why.Position = new Vector2(10, 21); _why.Size = new Vector2(W - 20, 24); }

		// and what it is, in pencil, on the proof
		string Amiss(string kind) => _copy.Of(kind) is { } id && G.Slugs(kind, _copy.Remedy, _copy.Head, _copy.Claim, _copy.Quote, _copy.Size).FirstOrDefault(s => s.Id == id) is { } s ? s.Chips.FirstOrDefault(c => c.Of?.Kind == Stat.Truth && c.Of.Amount <= 0)?.Note ?? "" : "";
		var amiss = new[] { "claim", "headline", "quote" }.Select(Amiss).FirstOrDefault(s => s.Length > 0) ?? "";
		_pencil.Set(amiss, d.Whole && d.AllSo, _page.Notice!.Will, now);
		_page.Written(amiss.Length > 0 ? 64 : d.Whole && d.AllSo ? 50 : 0);
		SoundCues.Puff(G, _copy.Claim, _copy.Size);
	}

	public override void _Process(double delta)
	{
		if (Motion.Now != Motion.Level.All) return;
		var dt = (float)delta;
		// the page answers by a point, when something drops into it
		if (_jolt < 0.2f) { _jolt += dt; _page.Position = new Vector2(PageX, PageY + (_jolt < 0.05f ? 1.6f : _jolt < 0.09f ? -0.8f : 0)); }
		// the wedges are driven past each other, and the page is tight again
		if (_lock < 1) { _lock += dt; var f = Math.Min(1, _lock / 0.24f); var k = 9 * MathF.Sin(f * MathF.PI); for (var i = 0; i < 4; i++) _quoins[i].Position = new Vector2(_quoins[i].Position.X, 214 + i / 2 * 330 + (i % 2 == 0 ? k : -k)); }
	}

	/// <summary>A place in the notice that can be pointed at.</summary>
	private sealed partial class Spot : Control
	{
		private readonly Func<Rect2> _at;
		public event Action? Hit;
		public Spot(Func<Rect2> at) { _at = at; MouseFilter = MouseFilterEnum.Stop; }
		public override void _Process(double delta) { var r = _at(); (Position, Size) = (r.Position, r.Size); }
		public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { AcceptEvent(); Hit?.Invoke(); } }
	}
}
