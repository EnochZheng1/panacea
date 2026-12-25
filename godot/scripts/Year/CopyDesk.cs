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
/// The copy desk. Next edition's page lies on the left with a hole in it, beside last month's
/// deaths; the lines that may be printed are on the right. Lift them into the frame.
/// </summary>
public partial class CopyDesk : Control
{
	private readonly YearMain _main;
	private readonly Control _page = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _case = new() { MouseFilter = MouseFilterEnum.Ignore };
	private string _remedy = "panacea";
	private string? _head, _claim, _quote;
	private int _size, _tab, _scroll;
	private static readonly string[] Kinds = { "headline", "claim", "quote" };
	private Game G => _main.G;
	private bool Post => G.Year == 1887;
	/// <summary>The papers that the notice goes to when it is for people who will never see the shop: the top one of the pile.</summary>
	private static readonly string[] Country = { N("THE LOUP CITY LANTERN"), N("THE ALTOONA PLAIN TALKER"), N("THE CHILLICOTHE WEEKLY EAGLE"), N("THE PAINTED POST TIMES") };

	/// <summary>And what else is in it.</summary>
	private static readonly string[] Local =
	{
		N("STRAYED.—A red cow, from the schoolhouse. She knows the way."),
		N("FOUND.—A gentleman’s teeth, on the bandstand. They may be had by describing them."),
		N("LOST.—Between the church and the hotel, a Sunday hat. No questions."),
		N("NOTICE.—I am not dead, as stated. E. Pickering."),
	};

	public CopyDesk(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_page);
		AddChild(_case);
		if (Post) _remedy = G.Mailed.Id;
		_size = Enumerable.Range(0, G.SizesNow.Length).LastOrDefault(i => i < 2 && G.CanAfford(i));
		// what was in the frame is still there after a visit to the back room
		if (main.Desk is { } d && d.Month == G.S.Month)
		{
			(_remedy, _head, _claim, _quote, _tab) = (Post ? _remedy : d.Remedy, d.Head, d.Claim, d.Quote, d.Tab);
			if (G.CanAfford(d.Size)) _size = d.Size;
			// unless what it speaks of has stopped since
			string? Still(string? id, string kind) => G.Lines(kind).Any(l => l.Id == id) ? id : null;
			(_head, _claim, _quote) = (Still(_head, "headline"), Still(_claim, "claim"), Still(_quote, "quote"));
		}
		Page();
		Case(null);
	}

	private Copy? Draft => _head == null || _claim == null ? null : new Copy(_remedy, _head, _claim, _quote, _size);

	private static Control Grey(int lines)
	{
		var v = Kit.Column(7);
		for (var i = 0; i < lines; i++)
			v.AddChild(new ColorRect { Color = new Color(Print.Ink, 0.17f), CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
		return v;
	}

	private void Page()
	{
		Kit.Clear(_page);
		_page.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 22, 16, 800, 790));
		_page.AddChild(Kit.At(Kit.Wood(Post ? T(Country[(G.S.Month - Game.First87) / 3]) : T("THE BOWERY GAZETTE"), Post ? 34 : 44, HorizontalAlignment.Center), 40, 22, 764));
		_page.AddChild(Kit.At(Print.Rule(), 48, 82, 748));
		var left = Kit.Column(9);
		// a country paper has its own dead, and nobody here has heard of them
		left.AddChild(Kit.Wood(Post ? T("HOGS AND CORN.") : T("DEATHS."), 19, HorizontalAlignment.Center));
		// the dead of the last edition, in the column beside the notice
		var dead = G.S.Deaths.Where(d => !Post && d.Month == G.S.Month - G.Step).Take(5).ToList();
		foreach (var d in dead) left.AddChild(Kit.Roman(d.Name + Dot, 17));
		left.AddChild(Grey(dead.Count == 0 ? 10 : Math.Max(3, 9 - dead.Count * 2)));
		left.AddChild(Kit.Wood(T("PERSONAL."), 19, HorizontalAlignment.Center));
		left.AddChild(Grey(30));
		var clip = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 48, 98, 186, 694);
		clip.AddChild(Kit.At(left, 0, 0, 186));
		_page.AddChild(clip);
		var right = Kit.Column(9);
		right.AddChild(Kit.Wood(Post ? T("AT THE GRANGE.") : T("CORONER’S COURT."), 17, HorizontalAlignment.Center));
		right.AddChild(Grey(9));
		var fe = Post ? T(Local[(G.S.Month - Game.First87) / 3]) : G.Monthly("feeney");
		right.AddChild(Kit.Slip(Kit.Roman(fe, 17, HorizontalAlignment.Center), 3, 9));
		right.AddChild(Grey(34));
		var clip2 = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 612, 98, 186, 694);
		clip2.AddChild(Kit.At(right, 0, 0, 186));
		_page.AddChild(clip2);
		_page.AddChild(Kit.At(new Notice(G, _remedy, _head, _claim, _quote, 352, (_quote != null ? 250 : 300) - (_size == 0 ? 130 : _size == 1 ? 50 : 0), _size == 0 ? 0.84f : _size == 1 ? 0.96f : 1.1f), 247, 98, 352));
	}

	private void Case(string? focus)
	{
		var keep = _scroll;
		Kit.Clear(_case);
		const float X = 848, W = 410;
		var top = _main.TopLine("", dark: true);
		_case.AddChild(Kit.At(Kit.Wood(G.Year == 1885 ? F($"{G.MonthName.ToUpperInvariant()}’S NOTICE") : T("THIS EDITION’S NOTICE"), 23, color: Print.Paper, wrap: false), X, 12, W));
		Control? grab = null;
		Button Tab(string text, bool on, float x, float y, float w, Action pressed, string key, int size = 15)
		{
			var b = Print.Button(text, size, solid: false, sound: key.StartsWith("size") ? "quoin" : "slip");
			b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, 2, 4));
			b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 3, 4));
			b.AddThemeColorOverride("font_color", on ? Print.Ink : Print.Paper);
			b.AddThemeColorOverride("font_hover_color", on ? Print.Ink : Print.Paper);
			b.AddThemeColorOverride("font_focus_color", on ? Print.Ink : Print.Paper);
			b.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.72f));
			b.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.45f), 1, 4));
			var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
			ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
			b.AddThemeStyleboxOverride("focus", ring);
			b.Pressed += pressed;
			_case.AddChild(Kit.At(b, x, y, w, 36));
			if (focus == key) grab = b;
			return b;
		}
		var made = Post ? new List<Remedy> { G.Mailed } : G.S.Remedies.Where(r => r.Made && !r.Powder).ToList();
		var rw = (W - 8 * (made.Count - 1)) / made.Count;
		for (var i = 0; i < made.Count; i++)
		{
			var id = made[i].Id;
			Tab(Post ? F($"THE {G.Short(made[i]).ToUpperInvariant()}, BY POST") : F($"THE {G.Short(made[i]).ToUpperInvariant()}"), id == _remedy, X + i * (rw + 8), 50, rw, () => { _remedy = id; Refresh("remedy" + id); }, "remedy" + id);
		}
		string[] names = { T("A HEADLINE"), T("A PROMISE"), T("THEIR WORDS") };
		for (var i = 0; i < 3; i++)
		{
			var t = i;
			Tab(names[i], i == _tab, X + i * 139, 100, 132, () => { _tab = t; _scroll = 0; Refresh("tab" + t); }, "tab" + t, 14);
		}

		// the lines, as slugs of type
		// newest first, and whatever has been printed already at the foot
		int Used(LineDef l) => G.S.Ads.Count(a => a.Headline == l.Id || a.Claim == l.Id || a.Quote == l.Id);
		var lines = G.Lines(Kinds[_tab]).Reverse().OrderBy(Used).ToList();
		var list = Kit.Column(7);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		if (lines.Count == 0) list.AddChild(Kit.Italic(T("Nobody has said anything yet that you could print. They will."), 19, color: Print.Paper));
		foreach (var l in lines)
		{
			var id = l.Id;
			var on = id == _head || id == _claim || id == _quote;
			var used = Used(l);
			var text = _tab == 2 ? $"“{G.LineText(l)}”" : _tab == 1 ? G.LineText(l).ToUpperInvariant() : G.LineText(l);
			var b = Print.Button(text, 15, solid: on, sound: on && l.Kind == "quote" ? "slug_out" : "slug");
			b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			b.Alignment = HorizontalAlignment.Left;
			b.CustomMinimumSize = new Vector2(W - 26, 0);
			b.TooltipText = (_tab == 2 ? l.Signed + Dot + Space : "") + (used == 0 ? T("Not printed yet.") : used == 1 ? T("Printed once already.") : F($"Printed {Game.Count(used)} times already.")) + (on && l.Kind == "quote" ? T(" Press to lift it out.") : "");
			if (used > 0) b.Text += $"  ({used})";
			if (on) { b.AddThemeStyleboxOverride("normal", Print.Box(Print.Ink, Print.Paper, 2, 7)); }
			b.Pressed += () =>
			{
				if (l.Kind == "headline") _head = id;
				else if (l.Kind == "claim") _claim = id;
				else _quote = on ? null : id;
				Refresh("line" + id);
			};
			list.AddChild(b);
			if (focus == "line" + id) grab = b;
		}
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		sc.AddChild(list);
		Print.InkScrollbar(sc, Print.Paper);
		sc.GetVScrollBar().CustomMinimumSize = new Vector2(12, 0);
		_case.AddChild(Kit.At(sc, X, 146, W, Post ? 228 : 270));
		sc.Size = new Vector2(W, Post ? 228 : 270);
		Callable.From(() => { if (IsInstanceValid(sc)) sc.ScrollVertical = keep; }).CallDeferred();
		sc.GetVScrollBar().ValueChanged += x => _scroll = (int)x;

		for (var i = 0; i < G.SizesNow.Length; i++)
		{
			var n = i;
			var (name, cents, _) = G.SizesNow[i];
			var b = Post ? Tab($"{T(name).ToUpperInvariant()} {Game.Money(cents)}", i == _size, X + i % 2 * 208, 382 + i / 2 * 42, 202, () => { _size = n; Refresh("size" + n); }, "size" + n, 11)
				: Tab($"{T(name).ToUpperInvariant()} {Game.Money(cents)}", i == _size, X + (i == 0 ? 0 : i == 1 ? 124 : 252), 426, i == 0 ? 118 : i == 1 ? 122 : 158, () => { _size = n; Refresh("size" + n); }, "size" + n, 13);
			b.Disabled = !G.CanAfford(n);
		}

		// who will read it, and what the proprietor knows
		var draft = Draft;
		var box = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, X, 470, W, 100);
		box.AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_case.AddChild(box);
		var says = Kit.Column(6);
		var poor = G.S.Cash < G.SizesNow[0].Cents;
		if (draft != null)
		{
			var read = G.Read(draft);
			var readers = G.SizesNow[_size].Reach * read.Belief * G.Season(read.Audience);
			string[] crowd = read.Audience switch
			{
				"mothers" => new[] { "wc_mother", "wc_mother_b", "wc_mother_c" },
				"workers" => new[] { "wc_longshoreman", "wc_longshoreman_c", "wc_longshoreman_b" },
				"nerves" => new[] { "wc_clerk_b", "wc_widow_b", "wc_clerk_c" },
				"cough" => new[] { "wc_oldman", "wc_seamstress", "wc_oldman_c" },
				_ => new[] { "wc_lady", "wc_clerk_b", "wc_widow_c", "wc_longshoreman_b" },
			};
			var n = Math.Clamp((int)Math.Round(readers / (Post ? 250 : 5)), 1, 12);
			for (var i = 0; i < n; i++) box.AddChild(Kit.Figure(crowd[i % crowd.Length], 86 - i % 3 * 5, new Vector2(W * (i + 0.5f) / Math.Max(n, 5), 97)));
			// about how many it will bring, to the nearest that anybody could guess
			var step = readers < 20 ? 1 : readers < 200 ? 5 : 50;
			var guess = Math.Max(1, (int)Math.Round(readers / step) * step);
			var tag = Kit.Slip(Kit.Wood(Post ? F($"ABOUT {guess:#,0} LETTERS") : guess == 1 ? T("ABOUT ONE PERSON") : F($"ABOUT {guess:#,0} PEOPLE"), 14, HorizontalAlignment.Center, wrap: false), 2, 3, Kit.White);
			box.AddChild(Kit.At(tag, W - 196, 70, 190));
			// (there is room for two of the three; the crowd in the box says who it is for)
			if (!poor || read.Truth.Length == 0) says.AddChild(Kit.Italic(read.Says + (YearMain.Figures && !poor ? F($" (About {readers:0}, at {read.Belief * 100:0} in the hundred.)") : ""), 18, color: Print.Paper));
			if (read.Truth.Length > 0) says.AddChild(Kit.Wood(read.Truth, 18, color: Print.Paper));
		}
		else if (!poor) says.AddChild(Kit.Italic(_head == null ? T("Lift a headline into the frame. It says whom the notice is for.") : T("Now a promise. It is the part they believe."), 19, color: Print.Paper));
		if (poor) says.AddChild(Kit.Italic(Post ? T("There isn’t twenty dollars in the till. They’ll print it, and wait for the money.") : T("There isn’t two dollars in the till. The Gazette will print it, and wait for the money."), 18, color: Print.Paper));
		_case.AddChild(Kit.At(says, X, 576, W));

		var go = Kit.Lever(T("SEND TO PRESS ☞"), W, 58, () => _main.Press(Draft), 25, sound: null);
		go.Disabled = draft == null || !G.CanPrint(draft);
		go.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.6f));
		go.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.5f), 2, 8));
		_case.AddChild(Kit.At(go, X, 684, W, 58));
		var none = Tab(G.Year == 1885 ? T("PRINT NOTHING THIS MONTH") : T("PRINT NOTHING"), false, X, 750, G.Year == 1885 ? 262 : 160, () => _main.Press(null), "none", 13);
		_ = none;
		void Off() => _main.Desk = new(G.S.Month, _remedy, _head, _claim, _quote, _size, _tab);
		if (Post) Tab(T("BACK TO THE TABLE"), false, X + 168, 750, 242, () => { Off(); if (G.ToRound()) _main.Show(); }, "map", 13);
		else Tab(T("BACK ROOM"), false, G.Year == 1885 ? X + 270 : X + 168, 750, G.Year == 1885 ? 140 : 122, () => { Off(); _main.ShowBackRoom(_remedy); }, "back", 13);
		if (G.Year == 1886) Tab(T("THE MAP"), false, X + 298, 750, 112, () => { Off(); if (G.ToRound()) _main.Show(); }, "map", 13);
		// the menu and the book, on the page's own corner
		top.OffsetLeft = 30;
		top.OffsetTop = 760;
		top.OffsetRight = -1050;
		_case.AddChild(top);
		YearMain.Start(grab ?? list.GetChildren().OfType<Button>().FirstOrDefault() ?? (Control)go);
	}

	private void Refresh(string focus)
	{
		// once a headline is in, the promise is what's wanted next, and then somebody's words for it
		Page();
		Case(focus);
		SoundCues.Puff(G, _claim, _size);
	}
}
