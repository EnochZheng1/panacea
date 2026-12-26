using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// June, 1906. A magazine is dropped on the counter, and the clock stops. It has printed the notices again; and after them the names, and while those
/// are up nothing moves, and there's nothing to be heard after the bell; and after them a stroke for each of the rest.
/// </summary>
public partial class MagazineScreen : Control
{
	private readonly YearMain _main;
	private readonly Control _table = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _pages = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _foot = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Bits _dust = new();
	private readonly Prompter _prompter;
	private Control? _page;
	private Game G => _main.G;

	private static readonly Rect2 Open = new(24, 12, 1232, 700), Closed = new(388, 12, 504, 700);
	private static bool Still => Motion.Now == Motion.Level.None;
	/// <summary>Whoever plays it from a list knows it as it was in the first beta: the strokes are at the foot of the names.</summary>
	private static bool Scripted => Rehearsal.Scripted;

	public MagazineScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		LargePrint.NoFit(this);
		Rehearsal.Begin(main);
		AddChild(_table);
		_table.AddChild(new MagazineTable { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(_dust);
		AddChild(_pages);
		AddChild(_foot);
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => _foot.GetChildren().OfType<Button>() };
		AddChild(_prompter);
		// the music's gone before it lands; the clock isn't, till then
		Music.Play(null, default, 0.25f);
		Notices();
		if (Still) Sfx.Play("paper_lands", 3);
	}

	/// <summary>A page of it, with its head and its rule.</summary>
	private Control Sheet()
	{
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, Open.Position.X, Open.Position.Y, Open.Size.X, Open.Size.Y);
		sheet.AddChild(new MagazineLeaf { AnchorRight = 1, AnchorBottom = 1 });
		sheet.AddChild(Kit.At(Kit.Roman(T("HARGRAVE’S MAGAZINE. JUNE, 1906."), 17), 30, 12, 600));
		sheet.AddChild(Kit.At(Kit.Roman(T("FIFTEEN CENTS."), 17, HorizontalAlignment.Right), 900, 12, 302));
		sheet.AddChild(Kit.At(Print.Rule(), 30, 38, 1172));
		return sheet;
	}

	/// <summary>What's at the foot of the page: the one thing to do, and whatever's said last.</summary>
	private Button Foot(string words, Action pressed, string? closing = null)
	{
		Kit.Clear(_foot);
		if (closing != null) _foot.AddChild(Kit.At(Kit.Italic(closing, 20, color: Print.Paper), 24, 722, 790));
		var gone = false;
		var on = Kit.Lever(words, 420, 60, () => { if (gone) return; gone = true; Cues.FinishAll(); pressed(); }, 24, sound: "page_turn");
		_foot.AddChild(Kit.At(on, 836, 726, 420, 60));
		_prompter.Next = null;
		YearMain.Start(on);
		return on;
	}

	// ---------- it lands ----------

	private Control Cover()
	{
		var x = G.Exposed!;
		var C = HorizontalAlignment.Center;
		var cover = Kit.At(new Control { MouseFilter = MouseFilterEnum.Ignore }, Closed.Position.X, Closed.Position.Y, Closed.Size.X, Closed.Size.Y);
		cover.AddChild(new MagazineLeaf(true) { AnchorRight = 1, AnchorBottom = 1 });
		// (it's the running head, in two)
		var whole = T("HARGRAVE’S MAGAZINE. JUNE, 1906.");
		var at = whole.IndexOfAny(new[] { '.', '。' });
		var (name, date) = at > 0 ? (whole[..at], whole[(at + 1)..].Trim()) : (whole, "");
		var px = 60;
		var words = name.Split(' ', 2);
		while (px > 24 && words.Any(w => Print.Rye.GetStringSize(w, HorizontalAlignment.Left, -1, px).X > 440)) px--;
		cover.AddChild(Kit.At(Kit.Wood(string.Join("\n", words), px, C, wrap: false), 0, 26, 504, 150));
		cover.AddChild(Kit.At(Print.Rule(), 34, 184, 436));
		cover.AddChild(Kit.At(Kit.Roman(date, 19, wrap: false), 36, 196, 220));
		cover.AddChild(Kit.At(Kit.Roman(T("FIFTEEN CENTS."), 19, HorizontalAlignment.Right, wrap: false), 248, 196, 220));
		cover.AddChild(Kit.At(Kit.Picture("wc_bottle_panacea", 330), 60, 232, 384, 330));
		cover.AddChild(Kit.At(Print.Rule(2, 0), 34, 580, 436));
		var h = 40;
		while (h > 20 && Print.Rye.GetStringSize(x.Head, HorizontalAlignment.Left, -1, h).X > 860) h--;
		cover.AddChild(Kit.At(Kit.Wood(x.Head, Math.Min(h, Print.Rye.GetStringSize(x.Head, HorizontalAlignment.Left, -1, 40).X > 430 ? 30 : 40), C), 34, 594, 436));
		return cover;
	}

	private void Notices()
	{
		var x = G.Exposed!;
		var sheet = _page = Sheet();
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(x.Head, Wide(x.Head) > 24 ? 40 : 52, C));
		v.AddChild(Kit.Italic(x.Deck, 24, C));
		v.AddChild(Kit.Roman(x.Opening, 22, C));
		sheet.AddChild(Kit.At(v, 90, 46, 1052));
		var n = Math.Max(1, x.Notices.Count);
		var w = n == 1 ? 520f : (1172 - 24 * (n - 1)) / n;
		var at = n == 1 ? 356f : 30f;
		var pasted = new List<(Control Slip, Control Says, Control Year)>();
		foreach (var s in x.Notices)
		{
			var ad = Kit.Column(8);
			ad.AddChild(Kit.Wood(s.Head, Wide(s.Head) > 30 ? 21 : 25, C));
			ad.AddChild(Print.Rule(1.4f, 0));
			ad.AddChild(Kit.Wood(s.Claim, 18, C));
			if (s.Signed.Length > 0)
			{
				// what was said, and, on a line to itself, whoever said it
				var dash = s.Signed.LastIndexOf(" —", StringComparison.Ordinal);
				ad.AddChild(Kit.Italic(dash > 0 ? s.Signed[..dash] : s.Signed, 18, C));
				if (dash > 0)
				{
					var by = s.Signed[(dash + 1)..];
					var px = LargePrint.Size(18);
					while (px > 13 && Print.FellIt.GetStringSize(by, HorizontalAlignment.Left, -1, px).X > w - 36) px--;
					ad.AddThemeConstantOverride("separation", 5);
					var line = Kit.Italic(by, px, wrap: false); line.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
					ad.AddChild(line);
				}
			}
			var col = Kit.Column(12);
			var year = Kit.Wood(s.Year.ToString(), 24);
			col.AddChild(year);
			var slip = Kit.Slip(ad, 3, 14);
			col.AddChild(slip);
			var says = Kit.Roman(s.Became, 21);
			col.AddChild(says);
			sheet.AddChild(Kit.At(col, at, 262, w));
			pasted.Add((slip, says, year));
			at += w + 24;
		}
		if (x.Notices.Count == 0) sheet.AddChild(Kit.At(Kit.Italic(T("He never printed one. We’ve left the space."), 24, C), 90, 360, 1052));
		_pages.AddChild(sheet);
		var dead = x.Named.Count + x.Streets.Count + x.Postmarks.Count + x.Rest > 0;
		var names = x.Named.Count + x.Streets.Count + x.Postmarks.Count > 0;
		var on = Foot(dead ? T("TURN OVER ☞") : T("PUT IT DOWN ☞"), () => { if (!dead) On(); else if (names) Names(); else Strokes(); }, dead ? null : x.Closing);
		if (Still) return;

		// it's thrown down, and there's the slap; and after that there isn't a sound in the place, but paper
		foreach (var c0 in _foot.GetChildren().OfType<Control>()) c0.Modulate = Colors.Transparent;
		sheet.Visible = false;
		var cover = Cover();
		_pages.AddChild(cover);
		cover.PivotOffset = Closed.Size / 2;
		var home = cover.Position;
		cover.Position = home + new Vector2(120, -900);
		var c = Cues.On(this);
		const float slap = 0.42f;
		c.Over(0.14f, slap - 0.14f, f => { cover.Position = home + new Vector2(120 * (1 - f), -900 * (1 - f)); cover.Scale = Vector2.One * (1.3f - 0.3f * f); cover.RotationDegrees = -11 * (1 - f) - 1.4f * f; }, Ease.In);
		c.Sound(slap, "paper_lands", 3).Sound(slap, "slam", -4, 1.45f, 0);
		c.At(slap, () =>
		{
			foreach (var bed in Sfx.Places) Sfx.StopLoop("bed_" + bed, 0.02f);
			_dust.Throw(9, new Vector2(400, 690), new Vector2(180, 640), 40); _dust.Throw(9, new Vector2(880, 690), new Vector2(1100, 640), 40);
			_table.Position = new Vector2(0, 5);
		});
		c.At(slap + 0.06f, () => _table.Position = Vector2.Zero);
		// it's let lie; then the cover's turned, and it's opened out
		const float open = 1.75f;
		c.Sound(open, "page_turn");
		c.At(open, () => { sheet.Visible = true; _pages.MoveChild(cover, -1); cover.RotationDegrees = 0; cover.Position = home; });
		c.Over(open, 0.34f, f =>
		{
			var l = Mathf.Lerp(Closed.Position.X, Open.Position.X, f); var wide = Mathf.Lerp(Closed.Size.X, Open.Size.X, f);
			sheet.Position = new Vector2(l, Open.Position.Y); sheet.CustomMinimumSize = new Vector2(wide, Open.Size.Y); sheet.Size = new Vector2(wide, Open.Size.Y);
			foreach (var k in sheet.GetChildren().OfType<Control>().Where(k => k is not MagazineLeaf)) { if (!k.HasMeta("x")) k.SetMeta("x", k.Position.X); k.Position = new Vector2(k.GetMeta("x").AsSingle() + Open.Position.X - l, k.Position.Y); }
			if (IsInstanceValid(cover)) cover.Position = new Vector2(l, home.Y);
		}, Ease.Both);
		LeafOver.Turn(c, open, 0.34f, cover);
		c.At(open + 0.1f, () => { foreach (var k in _foot.GetChildren().OfType<Control>()) k.Modulate = Colors.White; });
		// what he printed is pasted in, one after another, and what became of them is under it
		var t = open + 0.55f;
		for (var i = 0; i < pasted.Count; i++)
		{
			var (slip, says, year) = pasted[i];
			var askew = i % 2 == 0 ? -1.1f : 0.9f;
			slip.Modulate = says.Modulate = Colors.Transparent;
			Vector2? place = null;
			c.At(t, () => { place = slip.Position; slip.PivotOffset = slip.Size / 2; slip.Modulate = Colors.White; });
			c.Over(t, 0.24f, f => { if (place is not { } p) return; slip.Position = p + new Vector2(90 * (1 - f), -300 * (1 - f)); slip.Scale = Vector2.One * (1.14f - 0.14f * f); slip.RotationDegrees = askew + 14 * (1 - f); });
			c.Sound(t + 0.2f, "paste", 0, at: 200 + i * 440);
			c.Over(t + 0.36f, 0.3f, f => says.Modulate = new Color(1, 1, 1, f), Ease.Even);
			t += 0.72f;
		}
		c.Go();
		_ = on;
	}

	// ---------- it's turned over ----------

	/// <summary>The next page is there under this one, and this one's folded over its spine.</summary>
	private void Turn(Control next, float bell)
	{
		var old = _page!;
		_page = next;
		_pages.AddChild(next);
		_pages.MoveChild(next, 0);
		if (Still) { old.QueueFree(); if (bell > 0) Sfx.After(0.4f, "knell"); return; }
		var c = Cues.On(this);
		LeafOver.Turn(c, 0, 0.3f, old);
		if (bell > 0) c.Sound(0.3f + bell, "knell", jitter: 0);
		c.Go();
	}

	private void Names()
	{
		var x = G.Exposed!;
		var sheet = Sheet();
		var count = x.Named.Count + x.Streets.Count + x.Postmarks.Count;
		// (whoever has nothing moving has the strokes at the foot of the same page, as they always were)
		var strokes = x.Rest > 0 && Scripted;
		var few = count <= 11 && (x.Rest < 100 || !strokes);
		var room = strokes ? few ? 400 : 560 : 640f;
		var blocks = new List<(string Head, string Text)>();
		void Block(string head, List<string> list)
		{
			if (list.Count == 0) return;
			// a few are given a line each
			blocks.Add((head, few ? string.Join("\n", list.Select(one => one.TrimEnd('.', '。') + Dot)) : string.Join(T("; "), list).TrimEnd('.', '。') + Dot));
		}
		Block(T("The names"), x.Named);
		Block(T("The streets"), x.Streets);
		Block(T("The towns"), x.Postmarks);
		// in the largest type that all of them go on in
		var px = few ? 27 : 25;
		float Tall(string t, int size) => Print.Fell.GetMultilineStringSize(t, HorizontalAlignment.Left, 1166, size).Y * 1.02f;
		while (px > 15 && blocks.Sum(b => Tall(b.Text, px) + 44) > room) px--;
		var v = Kit.Column(few ? 12 : 8);
		foreach (var (head, text) in blocks) { v.AddChild(Kit.Wood(head, 21)); v.AddChild(Kit.Roman(text, px)); }
		sheet.AddChild(Kit.At(v, 30, 52, 1172));
		if (strokes)
		{
			v.AddChild(Kit.Wood(T("And after that"), 21));
			var y = 52 + blocks.Sum(b => Tall(b.Text, px) + 44) + 40;
			sheet.AddChild(Kit.At(new MagazineStrokes(x.Rest, new Vector2(1172, Math.Max(40, 690 - y))), 30, y, 1172, Math.Max(40, 690 - y)));
		}
		Turn(sheet, 0.5f);
		if (x.Rest > 0 && !strokes) Foot(T("TURN OVER ☞"), Strokes);
		else Foot(T("PUT IT DOWN ☞"), On, x.Closing);
	}

	/// <summary>And for whoever hadn't a name, nor a street, nor a town: a stroke. There's somebody who does the first ten.</summary>
	private void Strokes()
	{
		var x = G.Exposed!;
		var sheet = Sheet();
		sheet.AddChild(Kit.At(Kit.Wood(T("And after that"), 21), 30, 52, 600));
		var all = new MagazineStrokes(x.Rest, new Vector2(1172, 592));
		sheet.AddChild(Kit.At(all, 30, 96, 1172, 592));
		Turn(sheet, x.Named.Count + x.Streets.Count + x.Postmarks.Count > 0 ? 0 : 0.5f);
		Foot(T("PUT IT DOWN ☞"), On, x.Closing);
		if (Still) return;
		var c = Cues.On(this);
		all.Run(c, 0.9f);
		c.Go();
	}

	private void On() { if (G.On()) { _main.Show(); Sfx.Play("book_shut"); } }
}

/// <summary>So many strokes, in fives, by hand, each a little different: a line to each, and as large as they can be with every one of them on the page.</summary>
public partial class MagazineStrokes : Control
{
	private readonly long _n;
	private readonly int _per, _rows;
	private readonly float _w, _row;
	private readonly Control _all = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly List<Line> _lines = new();
	private readonly YearsPen _pencil = new("pencil", 104);
	private const float Hand = 25;

	private sealed partial class Line : Control
	{
		public int From, Of, Shown = -1; public float W;
		/// <summary>The one that's being made: how far down it the pencil has got.</summary>
		public float Part = 1;
		public void Show(int n, float part = 1) { n = Math.Clamp(n, 0, Of); if (n == Shown && part == Part) return; Shown = n; Part = part; QueueRedraw(); }
		public (Vector2 A, Vector2 B) At(int c)
		{
			// (the same on every machine, and no two alike)
			var h = (uint)((From + c) * 2654435761u);
			float R(int k) => ((h >> (k * 6) & 63) / 63f - 0.5f);
			var x = c * W + c / 5 * W; var tall = W * 2.4f;
			return c % 5 == 4 ? (new Vector2(x - 4.45f * W + R(0) * W * 0.3f, tall * (0.78f + R(1) * 0.12f)), new Vector2(x - 0.3f * W + R(2) * W * 0.3f, tall * (0.22f + R(3) * 0.12f)))
				: (new Vector2(x + R(0) * W * 0.24f, tall * (0.02f + R(1) * 0.1f)), new Vector2(x + R(2) * W * 0.34f, tall * (0.98f + R(3) * 0.1f)));
		}
		public override void _Draw()
		{
			if (Shown <= 0) return;
			var p = new Vector2[Shown * 2];
			for (var c = 0; c < Shown; c++) { var (a, b) = At(c); p[c * 2] = a; p[c * 2 + 1] = c == Shown - 1 ? a.Lerp(b, Part) : b; }
			DrawMultiline(p, new Color(Print.Ink, 0.92f), Math.Max(1.05f, W * 0.2f));
		}
	}

	public MagazineStrokes(long n, Vector2 size)
	{
		_n = n;
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
		var w = 22f;
		// (there's a margin, for the first of them to stand clear of)
		int Per(float a) => Math.Max(5, (int)((size.X - a * 1.6f) / (a * 6)) * 5);
		static float Row(float a) => a * 2.4f + Math.Max(0.8f, a * 0.62f);
		while (w > 0.3f && (n + Per(w) - 1) / Per(w) * Row(w) > size.Y) w *= 0.98f;
		(_w, _per, _row) = (w, Per(w), Row(w));
		_rows = (int)((n + _per - 1) / _per);
		AddChild(_all);
		for (var r = 0; r < _rows; r++)
		{
			var line = new Line { From = r * _per, Of = (int)Math.Min(_per, n - (long)r * _per), W = w, Position = new Vector2(w * 0.8f, r * _row + 2), MouseFilter = MouseFilterEnum.Ignore };
			line.Show(line.Of);
			_all.AddChild(line);
			_lines.Add(line);
		}
	}

	private void Upto(long n, float part = 1) { for (var r = 0; r < _rows; r++) { var k = n - (long)r * _per; _lines[r].Show((int)Math.Clamp(k, 0, _per), k <= _per ? part : 1); } }

	/// <summary>The first ten are made, close to; and then it goes on without anybody, and it's seen how many there are.</summary>
	public void Run(Cues c, float t)
	{
		var near = Math.Max(1, Hand / _w);
		void Near(float k) => _all.Scale = Vector2.One * k;
		Upto(0); Near(near);
		GetParent().AddChild(_pencil);
		var first = (int)Math.Min(10, _n);
		for (var i = 0; i < first; i++)
		{
			var n = i; var at = t + i * 0.17f + (i >= 5 ? 0.12f : 0);
			c.Over(at, 0.11f, f => { Upto(n + 1, f); var (a, b) = _lines[0].At(n); _pencil.To(Position + (a.Lerp(b, f) + _lines[0].Position) * near); }, Ease.Even);
			c.Sound(at, "chalk", 0, 1, 0.05f, 200);
		}
		t += first * 0.17f + 0.2f;
		c.At(t, _pencil.Away);
		if (_n <= first) return;
		t += 0.5f;
		var k = Math.Log(Math.Max(3, _n / 10.0));
		var seconds = Math.Clamp(1.2f + 0.62f * (float)k, 1.6f, 6.4f);
		c.Over(t, seconds, f =>
		{
			var n = first + (long)((_n - first) * (Math.Exp(k * f) - 1) / (Math.Exp(k) - 1));
			Upto(f >= 1 ? _n : n);
			// it's drawn back as far as the end of the line has got, until there's a whole line; and then there are the others
			var x = (Math.Min(n, _per) + 1) * _w * 1.2f;
			Near(f >= 1 ? 1 : Math.Clamp(Size.X * 0.94f / Math.Max(1, x), 1, near));
		}, Ease.Even);
	}
}

/// <summary>A page of the magazine: its paper, and the shadow at the spine.</summary>
public sealed partial class MagazineLeaf : Prop
{
	private readonly bool _cover;
	public MagazineLeaf(bool cover = false) => _cover = cover;
	public MagazineLeaf() { }
	public override void _Draw()
	{
		if (_cover)
		{
			// the other pages, under it
			for (var i = 3; i > 0; i--) { DrawRect(new Rect2(new Vector2(i * 2.4f, i * 2.2f), Size), Print.Ink); DrawRect(new Rect2(new Vector2(i * 2.4f, i * 2.2f) + Vector2.One, Size - Vector2.One * 2), Print.Paper); }
			DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink);
			DrawRect(new Rect2(Vector2.One * 2, Size - Vector2.One * 4), Kit.White);
			DrawRect(new Rect2(Vector2.One * 13, Size - Vector2.One * 26), Print.Ink, false, 2);
			return;
		}
		DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
		for (var i = 0; i < 8; i++) DrawRect(new Rect2(i * 2.6f, 0, 2.6f, Size.Y), new Color(Print.Ink, 0.15f - i * 0.018f));
		for (var i = 0; i < 3; i++) DrawLine(new Vector2(Size.X - 1 - i * 3, 0), new Vector2(Size.X - 1 - i * 3, Size.Y), new Color(Print.Ink, 0.26f), 1);
	}
}

/// <summary>The counter, looked down on: there's nothing else on it.</summary>
public sealed partial class MagazineTable : Prop
{
	public override void _Draw()
	{
		DrawRect(new Rect2(-10, -10, Size.X + 20, Size.Y + 20), Print.Ink);
		var r = new Random(1906);
		for (var y = 6f; y < Size.Y + 6; y += 7)
			for (var x = -r.Next(200); x < Size.X; )
			{
				var l = r.Next(80, 320); var a = 0.05f + 0.13f * (float)r.NextDouble(); var bow = (float)(r.NextDouble() - 0.5) * 5;
				DrawPolyline(new[] { new Vector2(x, y), new Vector2(x + l * 0.5f, y + bow), new Vector2(x + l, y) }, new Color(Print.Paper, a), 1);
				x += l + r.Next(20, 140);
			}
		foreach (var y in new[] { 262f, 530 }) DrawLine(new Vector2(-10, y), new Vector2(Size.X + 10, y), new Color(Print.Table, 1), 3);
	}
}
