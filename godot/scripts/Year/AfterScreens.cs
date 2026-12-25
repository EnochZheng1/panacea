using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>1888 to 1905: a ledger, a line to a year, and now and then a year with somebody in it.</summary>
public partial class LedgerScreen : Control
{
	private readonly YearMain _main;
	private static int _seen;
	private Game G => _main.G;
	public static void Forget() => _seen = 0;

	public LedgerScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		var L = HorizontalAlignment.Left; var R = HorizontalAlignment.Right;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(new LedgerPaper { Position = new Vector2(24, 64), Size = new Vector2(1232, 660), First = 104, Step = 31.5f, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(Kit.At(Kit.Wood(G.Fill(T("Dr. {dr}")), 30, HorizontalAlignment.Center, wrap: false), 24, 68, 1232));
		// the columns
		(float X, float W, HorizontalAlignment A, string Name)[] cols = { (52, 70, L, ""), (120, 150, R, T("Boxes")), (278, 150, R, T("Dollars")), (436, 110, R, T("Papers")), (556, 110, R, T("Returned")), (700, 540, L, "") };
		foreach (var c in cols) if (c.Name.Length > 0) AddChild(Kit.At(Kit.Italic(c.Name, 19, c.A, wrap: false), c.X, 112, c.W));
		var y = 142f;
		if (_seen > G.Ledger.Count) _seen = 0;
		var delay = 0.15f;
		for (var i = 0; i < G.Ledger.Count; i++)
		{
			var l = G.Ledger[i];
			var row = Kit.At(new Control { MouseFilter = MouseFilterEnum.Ignore }, 0, y, 1280, 32);
			// somebody asked what the last figure was, and it was put in smaller type
			var tiny = l.Year >= 1903;
			var cells = new (string Text, int Size)[] { (l.Year.ToString(), 22), (l.Boxes.ToString("#,0"), 21), ("$" + l.Dollars.ToString("#,0"), 21), (l.Papers.ToString("#,0"), 21), (l.Back.ToString("#,0"), tiny ? 14 : 21), (l.Remark, 20) };
			for (var k = 0; k < cells.Length; k++) row.AddChild(Kit.At(k == 0 ? Kit.Wood(cells[k].Text, 19, wrap: false) : k == 5 ? Kit.Italic(cells[k].Text, cells[k].Size, wrap: false) : Kit.Roman(cells[k].Text, cells[k].Size, R, wrap: false), cols[k].X, tiny && k == 4 ? 6 : 0, cols[k].W));
			AddChild(row);
			if (i >= _seen)
			{
				row.Modulate = new Color(1, 1, 1, 0);
				var tw = row.CreateTween();
				tw.TweenInterval(delay);
				tw.TweenProperty(row, "modulate:a", 1f, 0.3f);
				Sfx.After(delay, "pen", -4);
				delay += 0.55f;
			}
			y += 31.5f;
		}
		_seen = G.Ledger.Count;
		var visit = G.S.Visiting != null;
		var on = Kit.Lever(visit ? F($"{G.Year}. SOMEBODY’S HERE ☞") : G.Year >= 1905 ? T("1906 ☞") : T("GO ON ☞"), 440, 58, () => { if (visit) _main.Visit(); else if (G.On()) _main.Show(); }, 23, sound: "crank");
		AddChild(Kit.At(on, 816, 734, 440, 54));
		YearMain.Start(on);
	}
}

/// <summary>Ruled paper.</summary>
public partial class LedgerPaper : Control
{
	/// <summary>Where the first line is, and how far they are apart.</summary>
	public float First { get; init; } = 118;
	public float Step { get; init; } = 33.5f;
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
		for (var y = First; y < Size.Y - 6; y += Step) DrawLine(new Vector2(20, y), new Vector2(Size.X - 20, y), new Color(Print.Ink, 0.22f), 1);
		foreach (var x in new[] { 92f, 412, 530, 660 }) DrawLine(new Vector2(x, First - 60), new Vector2(x, Size.Y - 12), new Color(Print.Ink, 0.32f), 1.2f);
	}
}

/// <summary>So many strokes, in fives, as they'd be kept on a wall: put down a little at a time.</summary>
public partial class Tally : Control
{
	private readonly long _n;
	private double _t;
	public Tally(long n) { _n = n; MouseFilter = MouseFilterEnum.Ignore; }
	public override void _Process(double delta)
	{
		if (_t > 5) return;
		_t += delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_n <= 0) return;
		var show = Math.Min(_n, (long)(_n * Math.Pow(Math.Min(1, _t / 4.5), 1.6)) + 1);
		// as large as they can be with every one of them on the page: five take six widths, and a row is about three
		var w = 9f;
		int Per() => Math.Max(5, (int)(Size.X / (w * 6)) * 5);
		float Row() => w * 2.4f + Math.Max(0.8f, w * 0.5f);
		while (w > 0.3f && (_n + Per() - 1) / Per() * Row() > Size.Y) w *= 0.97f;
		var h = w * 2.4f;
		var per = Per();
		var pts = new List<Vector2>();
		for (long i = 0; i < show; i++)
		{
			var c = (int)(i % per); var r = (int)(i / per);
			var x = c * w + c / 5 * w; var y = r * Row();
			if (c % 5 == 4) { pts.Add(new Vector2(x - 4.4f * w, y + h * 0.8f)); pts.Add(new Vector2(x - 0.4f * w, y + h * 0.2f)); }
			else { pts.Add(new Vector2(x, y)); pts.Add(new Vector2(x, y + h)); }
		}
		if (pts.Count > 1) DrawMultiline(pts.ToArray(), Print.Ink, Math.Max(0.8f, w * 0.28f));
	}
}

/// <summary>June, 1906. A magazine has printed the notices again, and after them the names.</summary>
public partial class MagazineScreen : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;

	public MagazineScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Notices();
		// (it lands, and then there's nothing to be heard at all)
		Sfx.Play("paper_lands", 3);
	}

	private Control Sheet()
	{
		Kit.Clear(this);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 24, 12, 1232, 700);
		sheet.AddChild(new ColorRect { Color = Kit.White, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		sheet.AddChild(Kit.At(Kit.Roman(T("HARGRAVE’S MAGAZINE. JUNE, 1906."), 17), 30, 12, 600));
		sheet.AddChild(Kit.At(Kit.Roman(T("FIFTEEN CENTS."), 17, HorizontalAlignment.Right), 900, 12, 302));
		sheet.AddChild(Kit.At(Print.Rule(), 30, 38, 1172));
		AddChild(sheet);
		return sheet;
	}

	private void Notices()
	{
		var x = G.Exposed!;
		var sheet = Sheet();
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(x.Head, Wide(x.Head) > 24 ? 40 : 52, C));
		v.AddChild(Kit.Italic(x.Deck, 24, C));
		v.AddChild(Kit.Roman(x.Opening, 22, C));
		sheet.AddChild(Kit.At(v, 90, 46, 1052));
		var n = Math.Max(1, x.Notices.Count);
		var w = n == 1 ? 520f : (1172 - 24 * (n - 1)) / n;
		var at = n == 1 ? 356f : 30f;
		foreach (var s in x.Notices)
		{
			var ad = Kit.Column(8);
			ad.AddChild(Kit.Wood(s.Head, Wide(s.Head) > 30 ? 21 : 25, C));
			ad.AddChild(Print.Rule(1.4f, 0));
			ad.AddChild(Kit.Wood(s.Claim, 18, C));
			if (s.Signed.Length > 0) ad.AddChild(Kit.Italic(s.Signed, 18, C));
			var col = Kit.Column(10);
			col.AddChild(Kit.Wood(s.Year.ToString(), 24));
			col.AddChild(Kit.Slip(ad, 3, 14));
			col.AddChild(Kit.Roman(s.Became, 21));
			sheet.AddChild(Kit.At(col, at, 270, w));
			at += w + 24;
		}
		if (x.Notices.Count == 0) sheet.AddChild(Kit.At(Kit.Italic(T("He never printed one. We’ve left the space."), 24, C), 90, 360, 1052));
		var dead = x.Named.Count + x.Streets.Count + x.Postmarks.Count + x.Rest > 0;
		var on = Kit.Lever(dead ? T("TURN OVER ☞") : T("PUT IT DOWN ☞"), 420, 60, () => { if (dead) Names(); else On(); Sfx.Play("page_turn"); }, 24);
		AddChild(Kit.At(on, 836, 726, 420, 60));
		if (!dead) AddChild(Kit.At(Kit.Italic(x.Closing, 20, color: Print.Paper), 24, 724, 780));
		YearMain.Start(on);
	}

	private void Names()
	{
		var x = G.Exposed!;
		var sheet = Sheet();
		var v = Kit.Column(10);
		var count = x.Named.Count + x.Streets.Count + x.Postmarks.Count;
		var few = count <= 11 && x.Rest < 100;
		var print = few ? 25 : count <= 30 ? 23 : 20;
		void Block(string head, IEnumerable<string> what, int size)
		{
			var list = what.ToList();
			if (list.Count == 0) return;
			v.AddChild(Kit.Wood(head, 21));
			// a few are given a line each
			if (few) foreach (var one in list) v.AddChild(Kit.Roman(one.TrimEnd('.', '。') + Dot, size));
			else v.AddChild(Kit.Roman(string.Join(T("; "), list).TrimEnd('.', '。') + Dot, list.Count > 40 ? size - 2 : size));
		}
		Block(T("The names"), x.Named, print);
		Block(T("The streets"), x.Streets, print);
		Block(T("The towns"), x.Postmarks, print);
		var space = Kit.At(v, 30, 50, 1172);
		sheet.AddChild(space);
		if (x.Rest > 0)
		{
			v.AddChild(Kit.Wood(T("And after that"), 21));
			var t = new Tally(x.Rest) { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			v.AddChild(t);
			// whatever room is left on the page is theirs
			Fill(v, t);
			Sfx.After(0.4f, "knell");
		}
		else Sfx.After(0.4f, "knell");
		AddChild(Kit.At(Kit.Italic(x.Closing, 20, color: Print.Paper), 24, 722, 790));
		var on = Kit.Lever(T("PUT IT DOWN ☞"), 420, 60, On, 24);
		AddChild(Kit.At(on, 836, 726, 420, 60));
		YearMain.Start(on);
	}

	private static async void Fill(VBoxContainer v, Tally t)
	{
		for (var i = 0; i < 3; i++)
		{
			await v.ToSignal(v.GetTree(), SceneTree.SignalName.ProcessFrame);
			if (!IsInstanceValid(v) || !v.IsInsideTree()) return;
		}
		t.CustomMinimumSize = new Vector2(0, Math.Max(60, 640 - v.GetCombinedMinimumSize().Y));
	}

	private void On() { if (G.On()) { _main.Show(); Sfx.Play("book_shut"); } }
}

/// <summary>The last thing to be printed: a label. Or the name may go to Philadelphia, or the shutters may go up.</summary>
public partial class LabelScreen : Control
{
	private readonly YearMain _main;
	private static string _size = "plain";
	private static string _line = "";
	private Game G => _main.G;

	public LabelScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Draw(null);
	}

	private void Draw(string? focus)
	{
		Kit.Clear(this);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		var lines = G.LabelLines.ToList();
		var line = lines.FirstOrDefault(l => l.Id == _line);
		Control? grab = null;

		// the label, on its bottle
		var law = G.Law().Append(G.Rest()).ToList();
		var v = Kit.Column(_size == "large" && law.Count > 3 ? 7 : 11);
		v.Alignment = BoxContainer.AlignmentMode.Center;
		// as large as the name is as large as the name: there's one size for both, and it's what there's room for
		var large = law.Count > 4 || law.Count > 3 && _line == "l_names" ? 24 : 27;
		v.AddChild(Kit.Wood(string.Join(Code == "zh" && Wide(G.S.Remedies[0].Name) > 19 ? "\n" : "", LabelledCut.Pieces(G.S.Remedies[0].Name.ToUpperInvariant())), _size == "large" ? large : 34, C));
		v.AddChild(Kit.Italic(T("Mulberry street, New-York. Since 1885."), 19, C));
		v.AddChild(Print.Rule());
		foreach (var l in law) v.AddChild(_size == "large" ? Kit.Wood(l, large, C) : Kit.Roman(l, _size == "plain" ? 21 : 14, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(line == null ? Kit.Italic(T("There’s room for one line more."), 21, C, new Color(Print.Ink, 0.6f)) : Kit.Wood(G.Prints(line), Wide(G.Prints(line)) > 50 ? 18 : 21, C));
		if (_line == "l_names")
		{
			// as many as will go on
			var names = Kit.Roman(string.Join(T("; "), G.LabelNames), 14, C);
			names.MaxLinesVisible = _size == "large" ? LargePrint.Level > 0 ? 3 : 4 : _size == "plain" ? 6 : 9;
			names.TextOverrunBehavior = TextServer.OverrunBehavior.TrimWordEllipsis;
			v.AddChild(names);
		}
		v.AddChild(Kit.Wood(T("SHAKE WELL."), 14, C));
		AddChild(new BottleShape { Position = new Vector2(24, 30), Size = new Vector2(540, 756), MouseFilter = MouseFilterEnum.Ignore });
		var slip = Kit.Slip(v, 4, 24, Kit.White);
		AddChild(Kit.At(slip, 62, 226, 464, 480));

		// what can be said, and how loudly
		const float X = 600, W = 656;
		var head = Kit.Column(6);
		head.AddThemeConstantOverride("separation", 0);
		head.AddChild(Kit.Wood(T("The label"), 24, color: Print.Paper));
		head.AddChild(Kit.Italic(T("From the first of January it’ll have to say what’s in it. The law says what you must put. It doesn’t say how large."), 19, color: Print.Paper));
		AddChild(Kit.At(head, X, 62, W));
		var sizes = new (string Id, string Name)[] { ("small", T("AS SMALL AS THEY ALLOW")), ("plain", T("SO THAT IT CAN BE READ")), ("large", T("AS LARGE AS THE NAME")) };
		for (var i = 0; i < 3; i++)
		{
			var id = sizes[i].Id;
			var b = Slug(sizes[i].Name + "\n" + Game.LabelReads(id), id == _size, 13, () => { _size = id; Draw("size" + id); });
			// (as wide as their words are, in the largest type)
			AddChild(Kit.At(b, X + new[] { 0, 232, 452 }[i], 152, new[] { 228, 216, 204 }[i], 52));
			if (focus == "size" + id) grab = b;
		}
		var y = 212f;
		AddChild(Kit.At(Kit.Wood(T("And one line more, for yourself"), 20, color: Print.Paper), X, y, W));
		y += 30;
		var step = Math.Min(44f, 312f / Math.Max(1, lines.Count));
		foreach (var l in lines)
		{
			var id = l.Id;
			var b = Slug(G.Fill(l.Text), id == _line, Wide(l.Text) > 48 ? 14 : 16, () => { _line = id; Draw("line" + id); });
			b.Alignment = HorizontalAlignment.Left;
			// whether it's so, of what's in the bottle now
			var so = new Tickets(new[] { G.LabelTruth(id) }, 200);
			so.Position = new Vector2(W - so.Wide - 7, (step - 5 - Tickets.High) / 2);
			b.AddChild(so);
			foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed" }) { var face = (StyleBoxFlat)b.GetThemeStylebox(st).Duplicate(); face.ContentMarginRight = so.Wide + 16; b.AddThemeStyleboxOverride(st, face); }
			b.SetMeta("card", G.Fill(l.Text) + " | " + G.LabelTruth(id).Text);
			AddChild(Kit.At(b, X, y, W, step - 5));
			if (focus == "line" + id) grab = b;
			y += step;
		}
		AddChild(Kit.At(Kit.Italic(line == null ? "" : G.Fill(line.Aside), 20, color: Print.Paper), X, y + 4, W));

		// the back room, once more
		var room = Print.Button(T("CHANGE WHAT’S IN IT"), 15);
		Dark(room);
		room.Pressed += () => _main.ShowBackRoom("panacea");
		AddChild(Kit.At(room, X, 588, 322, 40));
		if (!G.S.Flags.Contains("y_drop") && G.Powder is { } box)
		{
			// it can go back again, until it's printed
			var has = box.Has("white");
			var was = G.LastSort?.White ?? 0;
			var b = Print.Button(has ? T("LEAVE OUT THE WHITE POWDER") : was > 0 ? T("PUT THE WHITE POWDER BACK") : T("NO WHITE POWDER IN IT NOW"), 15);
			Dark(b);
			b.Disabled = !has && was == 0;
			b.Pressed += () => { if (G.Mix("powder", has ? new Dictionary<string, int>() : new Dictionary<string, int> { ["white"] = was })) { Sfx.Play("powder"); _main.Save(); Draw("powder"); } };
			if (focus == "powder" && !b.Disabled) grab = b;
			AddChild(Kit.At(b, X + 334, 588, 322, 40));
		}
		var go = Kit.Lever(T("PRINT IT ☞"), 322, 70, () => End("label"), 27, sound: "lever");
		go.Disabled = line == null;
		go.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.6f));
		go.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.5f), 2, 8));
		AddChild(Kit.At(go, X, 640, 322, 142));
		var sell = Kit.Choice(T("Sell the name"), F($"To Philadelphia, for ${G.NameWorth:#,0}. They’d write it."), 322, 88, () => Ask("sell"), titleSize: 17, chips: new[] { new Chip("coin", Game.Signed(G.NameWorth * 100), ChipLook.Certain, "") });
		var shut = Kit.Choice(T("Put up the shutters"), T("Then there’d be nothing to say."), 322, 64, () => Ask("shut"), titleSize: 17);
		AddChild(Kit.At(sell, X + 334, 630, 322, 88));
		AddChild(Kit.At(shut, X + 334, 722, 322, 64));
		YearMain.Start(grab ?? (line == null ? GetChildren().OfType<Button>().First() : go));
	}

	private static void Dark(Button b)
	{
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
		b.AddThemeStyleboxOverride("focus", ring);
	}

	private static Button Slug(string text, bool on, int size, Action pressed)
	{
		var b = Print.Button(text, size, sound: "brush");
		b.ClipText = false;
		b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, on ? 2 : 1, 5));
		b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 2, 5));
		foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
		Dark(b);
		b.Pressed += pressed;
		return b;
	}

	/// <summary>Neither of these can be taken back, so it's asked.</summary>
	private void Ask(string how) => _main.ShowCard(new Sure(_main,
		how == "sell" ? F($"${G.NameWorth:#,0}, for the name") : T("Shut the shop"),
		how == "sell" ? T("They’ll have the bottle, and the face on it, and the letters. They’ll put what they like in it. You’d have to find something to do in the mornings.") : T("You wouldn’t have to print anything. Nobody’d have to be told. There’s a man after the lease, for hats."),
		how == "sell" ? T("SIGN IT ☞") : T("PUT THEM UP ☞"), () => End(how)));

	private void End(string how)
	{
		if (!G.Finish(how, how == "label" ? _size : "", how == "label" ? _line : "")) return;
		Sfx.Play("shutter");
		_main.Save();
		_main.Show();
	}
}

/// <summary>The bottle, standing behind its label.</summary>
public partial class BottleShape : Control
{
	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		var p = new[] { new Vector2(w * 0.38f, 0), new Vector2(w * 0.62f, 0), new Vector2(w * 0.62f, h * 0.05f), new Vector2(w * 0.595f, h * 0.06f), new Vector2(w * 0.595f, h * 0.16f), new Vector2(w * 0.95f, h * 0.24f), new Vector2(w, h * 0.29f), new Vector2(w, h), new Vector2(0, h), new Vector2(0, h * 0.29f), new Vector2(w * 0.05f, h * 0.24f), new Vector2(w * 0.405f, h * 0.16f), new Vector2(w * 0.405f, h * 0.06f), new Vector2(w * 0.38f, h * 0.05f) };
		DrawColoredPolygon(p, Print.Green);
		for (var i = 0; i < 9; i++) DrawLine(new Vector2(12 + i * 5, h * 0.32f + i * 3), new Vector2(12 + i * 5, h - 14 - i * 2), new Color(Print.Ink, 0.42f - i * 0.035f), 2);
		for (var i = 0; i < 6; i++) DrawLine(new Vector2(w - 12 - i * 5, h * 0.32f + i * 3), new Vector2(w - 12 - i * 5, h - 14), new Color(Kit.White, 0.5f - i * 0.07f), 2);
		DrawPolyline(p.Append(p[0]).ToArray(), Print.Paper, 3, true);
		DrawRect(new Rect2(w * 0.40f, -10, w * 0.20f, 12), new Color("8a7a5c"));
	}
}

/// <summary>The end: what it came to, what became of everybody, and the last line in the Book.</summary>
public partial class EndScreen : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;

	public EndScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		// what it was all for: the years, and then every year there's been, in boxes; and then what became of it
		if (Rehearsal.Scripted) { The(); return; }
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(new TallyCard(G, 1888, T("WHAT IT WAS ALL FOR ☞"), () => { Kit.Clear(this); AddChild(new ShapePage(G, The)); }));
	}

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));

	private void The()
	{
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var end = G.TheEnd();
		AddChild(Kit.Figure(G.Last switch { "sell" => "wc_philadelphia", "shut" => "wc_proprietor_old", _ => "wc_reader" }, 600, new Vector2(230, 770)));
		var v = Kit.Column(20);
		v.AddChild(Kit.Wood(end.Head, Wide(end.Head) > 26 ? 38 : 50));
		v.AddChild(Print.Rule());
		v.AddChild(Kit.Roman(end.Body, 28));
		AddChild(Kit.At(Kit.Slip(v, 4, 34, Kit.White), 440, 110, 780));
		var on = Kit.Lever(T("WHAT BECAME OF EVERYONE ☞"), 480, 64, Fates, 22);
		Ring(on);
		AddChild(Kit.At(on, 740, 706, 480, 64));
		YearMain.Start(on);
	}

	private string Face(string key) => key switch
	{
		"holm" => G.S.Flags.Contains("holm_boy") ? "wc_thomas_grown" : "wc_reader", "thomas" => "wc_clerk_c", "kraus" => "wc_kraus_old", "bradford" => "wc_gravestone", "marino" => "wc_filomena_grown", "lucia" => "wc_lucia_grown", "haviland" => "wc_lady_c",
		"pell" => G.P("pell").Alive ? "wc_pell_old" : "wc_clerk_b", "voss" => "wc_mailclerk", "pett" => "wc_sergeant", "haystack" => "wc_widow_c", "dora" => "wc_shopgirl", "feeney" => "wc_feeney", "tuttle" => "wc_oldman", "opr" => "wc_clerk", _ => "wc_proprietor_old",
	};

	private void Fates()
	{
		Kit.Clear(this);
		Sfx.Play("page_turn");
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who came in"), 32), 48, 12, 900));
		var all = G.C.Copy.Keys.Where(k => k.StartsWith("fate06:", StringComparison.Ordinal)).Select(k => (Key: k[7..], Item: G.Fate(k))).Where(f => f.Item.Body.Length > 0).ToList();
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(170f, 640f / rows);
		for (var i = 0; i < all.Count; i++)
		{
			var row = Kit.Row(10);
			var dead = all[i].Key is "thomas" or "bradford" or "marino" && !G.P(all[i].Key).Alive;
			var pic = Kit.Picture(dead ? "wc_gravestone" : all[i].Key == "bradford" ? "wc_widow_chair" : all[i].Key == "kraus" && !G.P("kraus").Alive && !G.S.Flags.Contains("z_wrote") && !G.S.Flags.Contains("z_laugh") ? "wc_widow_c" : Face(all[i].Key), h - 22);
			pic.CustomMinimumSize = new Vector2(62, h - 22);
			row.AddChild(pic);
			var v = Kit.Column(2);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(all[i].Item.Head, 17));
			v.AddChild(Kit.Roman(all[i].Item.Body, 18));
			row.AddChild(v);
			AddChild(Kit.At(row, 36 + i % 3 * 410, 62 + i / 3 * h, 394, h - 10));
		}
		var on = Kit.Lever(T("THE BOOK ☞"), 420, 60, Book, 24);
		Ring(on);
		AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	/// <summary>The first page of the Book, where there's a line left at the foot.</summary>
	private void Book()
	{
		Kit.Clear(this);
		Sfx.Play("page_turn");
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(new LedgerPaper { Position = new Vector2(190, 12), Size = new Vector2(900, 600), MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		AddChild(Kit.At(Kit.Wood(T("January, 1885."), 26, C, wrap: false), 190, 26, 900));
		var y = 100f;
		// whoever came in later never saw this page, and there's somebody else's writing on it
		if (G.From > 1885)
		{
			AddChild(Kit.At(Kit.Italic(T("This page is in the other man’s hand."), 22, wrap: false), 300, y, 760));
			y += 33.5f;
		}
		foreach (var s in G.S.Sales.Where(s => s.Month == 1).Take(9))
		{
			AddChild(Kit.At(Kit.Italic(F($"{G.C.CastBy[s.Person].Name}. Sold, one. {Game.Money(s.Price)}."), 22, wrap: false), 300, y, 760));
			y += 33.5f;
		}
		var last = Kit.At(Kit.Column(2), 300, Math.Max(y, 100 + 33.5f * 5), 760);
		last.AddChild(Kit.Wood(G.Last == "label" ? T("January, 1907.") : T("1907."), 21));
		last.AddChild(Kit.Italic(G.LastEntry(), 30));
		last.Modulate = new Color(1, 1, 1, 0);
		AddChild(last);
		var tw = last.CreateTween();
		tw.TweenInterval(1.1f);
		tw.TweenProperty(last, "modulate:a", 1f, 1.2f);
		Sfx.After(1.1f, "slip");
		AddChild(Kit.At(Kit.Italic(G.LastLine(), 26, C, Print.Paper), 190, 626, 900));
		var on = Kit.Lever(T("THE END ☞"), 300, 58, _main.Leave, 24);
		AddChild(Kit.At(on, 490, 700, 300, 58));
		var again = Print.Button(T("BEGIN AGAIN, IN 1885"), 14);
		again.Pressed += _main.Again;
		AddChild(Kit.At(again, 1010, 726, 246, 36));
		YearMain.Start(on);
	}
}
