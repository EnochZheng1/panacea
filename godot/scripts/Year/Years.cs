using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// 1888 to 1905: the street over the ledger, and a line to a year. They go by of themselves, two or three of them together, with the pen after them, up
/// to the next that has somebody in it; and in each lot there's one thing that can be done by hand. Nobody waits: a key or a click has all of it written.
/// </summary>
public partial class LedgerScreen : Control
{
	private readonly YearMain _main;
	private static int _seen;
	private static string _said = "";
	private Game G => _main.G;
	public static void Forget() { _seen = 0; _said = ""; }

	private readonly YearsStreet _street;
	private readonly Control _pages = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly YearsPen _pen = new();
	private readonly YearsHand _hand;
	private readonly Button _on;
	private readonly Prompter _prompter;
	private YearsPage _page;
	private YearsReturned? _back;
	private bool _gone;

	public LedgerScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		LargePrint.NoFit(this);
		Rehearsal.Begin(main);
		if (_seen > G.Ledger.Count) Forget();
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var rows = G.Ledger;
		var from = _seen;
		// (somebody's been in: what's said of the year may not be what was going to be said)
		var again = from == rows.Count && _said.Length > 0;
		AddChild(_street = new YearsStreet(G, Math.Max(0, from - 1)));
		AddChild(_pages);
		_pages.AddChild(_page = new YearsPage(rows, from > YearsPage.Lines ? 1 : 0, from, again ? _said : null));
		AddChild(_pen);
		_on = Kit.Lever("", 440, 58, Pressed, 23, sound: "crank");
		AddChild(Kit.At(_on, 816, 734, 440, 54));
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => _hand!.Card is { } card ? new[] { _on, card } : new[] { _on } };
		AddChild(_prompter);
		// (after it, so that it's asked first)
		AddChild(_hand = new YearsHand(main, _street, Pencil));
		_hand.Finished += () => YearMain.Start(_on);
		var c = Cues.On(this);
		if (again)
		{
			_street.Alter(c, 0.2f, rows.Count - 1);
			var t = 0.7f;
			if (_said != rows[^1].Remark) { _page.Correct(c, 0.45f, rows.Count - 1, _pen); t = 1.6f; }
			c.At(t, _pen.Away);
			// and the next of them come by themselves
			// (whoever hurries this along hasn't said that they'd sooner not see those)
			if (Goes) c.At(t + 0.5f, () => Callable.From(Advance).CallDeferred());
		}
		else Write(c, from, 0.1f);
		_said = rows[^1].Remark;
		Label();
		c.Go();
		YearMain.Start(_on);
	}

	private bool Visit => G.S.Visiting != null;
	/// <summary>Whether there's anything to wait for before the next year; not for whoever has nothing moving, who turns them over one lot at a time.</summary>
	private bool Goes => !Visit && G.S.Phase == Phase.Years && G.Year < 1905 && Motion.Now != Motion.Level.None;

	private void Label()
	{
		_on.Text = Visit ? F($"{G.Year}. SOMEBODY’S HERE ☞") : G.Year >= 1905 ? T("1906 ☞") : T("GO ON ☞");
		_prompter.Next = Visit ? null : _on;
	}

	private void Pressed()
	{
		if (_gone) return;
		if (Goes) { Advance(); return; }
		_gone = true;
		if (Visit) _main.Visit(); else if (G.On()) _main.Show();
	}

	/// <summary>On to the next year that has somebody in it, or to the last.</summary>
	private void Advance()
	{
		if (!Goes || !IsInsideTree()) return;
		var from = G.Ledger.Count;
		if (!G.On()) return;
		_hand.Offer(null);
		var c = Cues.On(this);
		// (the strip at the top doesn't know of a year until it's been written up)
		c.At(Write(c, from, 0.1f), _main.Save);
		_said = G.Ledger[^1].Remark;
		Label();
		c.Go();
	}

	/// <summary>One year after another: the street, and the line.</summary>
	private float Write(Cues c, int from, float t)
	{
		var rows = G.Ledger;
		if (from == 0) { _street.Snows(c, 0.2f); t = 0.9f; }
		var years = rows.Count - from;
		// there's time to look at two or three of them. (Four or five together don't want so long to each.)
		var each = from == 0 ? 1.4f : years switch { 1 => 2.6f, 2 => 2.5f, 3 => 2.2f, _ => 1.7f };
		var deed = _street.Deed(rows[^1].Year);
		if (_back is { } old1) { _back = null; c.Over(0, 0.25f, f => { if (IsInstanceValid(old1)) old1.Position += new Vector2(40 * f, 0); }, Ease.In).At(0.25f, old1.QueueFree); }
		var offered = false;
		for (var i = from; i < rows.Count; i++)
		{
			if (i > 0) _street.Pass(c, t, each, i);
			if (i == YearsPage.Lines)
			{
				// this side of the leaf is full
				var old = _page;
				var next = _page = new YearsPage(rows, 1, i, null) { Visible = false };
				_pages.AddChild(next);
				_pages.MoveChild(next, 0);
				c.At(t, () => next.Visible = true);
				c.Sound(t, "page_turn");
				LeafOver.Turn(c, t, 0.3f, old);
				t += 0.12f;
			}
			else if (i > 0) _page.Rule(i);
			_page.Write(c, t + each * 0.12f, Math.Min(each * 0.8f, 1.7f), i, _pen);
			if (deed != null && !offered && rows[i].Year >= deed.Year) { offered = true; c.At(t + (from == 0 ? each * 0.8f : each * 0.45f), () => _hand.Offer(deed)); }
			if (i > 0 && rows[i].Year is 1894 or 1900 or 1888) c.At(t, _main.Sound);
			t += each;
		}
		c.At(t, () => { _pen.Away(); if (_main.Strip.Visible) _main.Strip.Set(G.StripNow()); });
		_seen = rows.Count;
		// what the last figure is, once, in the hand of whoever sent it back. (It's laid where nothing has been written.)
		if (rows.Take(from).All(r => r.Back == 0) && rows.FindIndex(from, r => r.Back > 0) is >= 0 and var first)
		{
			var on = rows.Count <= YearsPage.Lines ? rows.Count : rows.Count - YearsPage.Lines + 1;
			var y = 380 + 32 + 30.6f * on + 14;
			if (y < 626)
			{
				_back = new YearsReturned { Position = new Vector2(1062, y) };
				_pages.AddChild(_back);
				_back.Lands(c, 0.9f + (first - from) * each + each * 0.8f);
			}
		}
		return t;
	}

	/// <summary>What's been done by hand is put down in pencil, at the head of the page: there's no column for it.</summary>
	private void Pencil(YearsDeed d) => _page.Pencil(d.Year, d.Says(d.Done));
}

/// <summary>A leaf of paper that's folded over its spine, at the left, and is gone: the ledger's, or a magazine's.</summary>
public static class LeafOver
{
	public static void Turn(Cues c, float t, float seconds, Control leaf, Action? then = null)
	{
		var shade = new ColorRect { Color = new Color(Print.Ink, 0), AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
		c.At(t, () => { leaf.PivotOffset = Vector2.Zero; leaf.AddChild(shade); });
		c.Over(t, seconds, f =>
		{
			if (!GodotObject.IsInstanceValid(leaf)) return;
			// it stands up on its edge, and goes over
			leaf.Scale = new Vector2(Math.Max(0.002f, MathF.Cos(f * MathF.PI / 2)), 1 + 0.03f * MathF.Sin(f * MathF.PI));
			leaf.RotationDegrees = -0.8f * MathF.Sin(f * MathF.PI);
			shade.Color = new Color(Print.Ink, 0.34f * f);
		}, Ease.In);
		c.At(t + seconds, () => { if (GodotObject.IsInstanceValid(leaf)) leaf.QueueFree(); then?.Invoke(); });
	}
}

/// <summary>A page of the ledger: nine years to a side, and the last line of one side brought forward to the next.</summary>
public partial class YearsPage : Control
{
	public const int Lines = 9;
	private const float Top = 384, Head = 32, Step = 30.6f;
	private static readonly (float X, float W)[] Cols = { (52, 70), (120, 150), (278, 150), (436, 110), (556, 110), (700, 540) };

	private sealed class Row { public readonly Label[] Cells = new Label[6]; public float Y; public YearLine Line = null!; }
	private readonly Dictionary<int, Row> _rows = new();
	private readonly IReadOnlyList<YearLine> _all;

	/// <param name="side">0 or 1: 1888 to 1896, or what comes after.</param>
	/// <param name="written">How many lines there are already.</param>
	/// <param name="said">What was said of the last year before somebody came in and it was decided otherwise.</param>
	public YearsPage(IReadOnlyList<YearLine> all, int side, int written, string? said)
	{
		_all = all;
		MouseFilter = MouseFilterEnum.Ignore;
		Position = new Vector2(24, Top - 4); Size = new Vector2(1232, 724 - Top + 4);
		AddChild(new Sheet { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var names = new[] { "", T("Boxes"), T("Dollars"), T("Papers"), T("Returned"), "" };
		for (var k = 1; k < 5; k++) AddChild(Kit.At(Kit.Italic(names[k], 19, HorizontalAlignment.Right, wrap: false), Cols[k].X - 24, 6, Cols[k].W, 26));
		var first = side * Lines;
		for (var i = Math.Max(0, first - 1); i < Math.Min(all.Count, first + Lines); i++)
		{
			var row = Set(i, i < first ? 0 : i - first + side);
			if (i < first) foreach (var cell in row.Cells) cell.Modulate = new Color(1, 1, 1, 0.5f);
			if (i >= written) foreach (var cell in row.Cells) cell.VisibleCharacters = 0;
			if (i == all.Count - 1 && i < written && said != null) row.Cells[5].Text = said;
		}
	}

	/// <summary>A line that there wasn't yet when the page was made.</summary>
	public void Rule(int i)
	{
		if (_rows.ContainsKey(i)) return;
		var side = i >= Lines ? 1 : 0;
		foreach (var cell in Set(i, i - side * Lines + side).Cells) cell.VisibleCharacters = 0;
	}

	private Label? _note;
	private YearsPen? _pencil;

	/// <summary>In your own hand, over the last column.</summary>
	public void Pencil(int year, string says)
	{
		_note?.QueueFree();
		var said = year + (Code == "zh" ? "年。" : ". ") + says;
		var px = 20;
		while (px > 14 && Print.FellIt.GetStringSize(said, HorizontalAlignment.Left, -1, px).X > 528) px--;
		var l = _note = Kit.Italic(said, px, color: new Color(Print.Ink, 0.72f), wrap: false);
		AddChild(Kit.At(l, Cols[5].X - 24, 5, Cols[5].W, 26));
		l.AddThemeFontSizeOverride("font_size", px);
		if (Motion.Now == Motion.Level.None) return;
		if (_pencil == null) GetParent().AddChild(_pencil = new YearsPen("pencil", 66));
		var pencil = _pencil;
		var n = said.Length;
		var c = Cues.On(this); c.Idle = true;
		c.Sound(0, "pencil", 0, at: 900);
		l.VisibleCharacters = 0;
		c.Over(0, Math.Min(0.9f, n / 60f + 0.2f), f =>
		{
			if (!IsInstanceValid(l) || l.IsQueuedForDeletion()) return;
			var k = (int)(n * f);
			l.VisibleCharacters = f >= 1 ? -1 : k;
			if (IsInstanceValid(pencil)) pencil.To(Position + new Vector2(Cols[5].X - 22 + Print.FellIt.GetStringSize(said[..k], HorizontalAlignment.Left, -1, px).X, 28 - k % 2 * 2));
		}, Ease.Even);
		c.At(1.3f, () => { if (IsInstanceValid(pencil)) pencil.Away(); });
		c.Go();
	}

	private Row Set(int i, int at)
	{
		var l = _all[i];
		// somebody asked what the last figure was, and it was put in smaller type
		var tiny = l.Year >= 1903;
		var row = new Row { Y = Head + at * Step + 2, Line = l };
		var cells = new[] { l.Year.ToString(), l.Boxes.ToString("#,0"), "$" + l.Dollars.ToString("#,0"), l.Papers.ToString("#,0"), l.Back.ToString("#,0"), l.Remark };
		for (var k = 0; k < 6; k++)
		{
			var c = row.Cells[k] = k == 0 ? Kit.Wood(cells[k], 19, wrap: false) : k == 5 ? Kit.Italic(cells[k], 20, wrap: false) : Kit.Roman(cells[k], tiny && k == 4 ? 14 : 21, HorizontalAlignment.Right, wrap: false);
			c.VerticalAlignment = VerticalAlignment.Bottom;
			AddChild(Kit.At(c, Cols[k].X - 24, row.Y, Cols[k].W, Step));
		}
		_rows[i] = row;
		return row;
	}

	/// <summary>A line is written: the figures run up like a tram conductor's register, and what's said of the year goes in after them.</summary>
	public void Write(Cues c, float t, float seconds, int i, YearsPen pen)
	{
		var row = _rows[i];
		var l = row.Line;
		var was = i > 0 ? _all[i - 1] : null;
		void Show(int k) { if (IsInstanceValid(row.Cells[k])) row.Cells[k].VisibleCharacters = -1; }
		c.At(t, () => Show(0));
		c.Sound(t, "pen", 0, at: 200);
		var figures = new (int K, long From, long To, string Lead)[] { (1, was?.Boxes ?? 0, l.Boxes, ""), (2, was?.Dollars ?? 0, l.Dollars, "$"), (3, was?.Papers ?? 0, l.Papers, ""), (4, was?.Back ?? 0, l.Back, "") };
		var each = seconds * 0.5f / 4;
		foreach (var (k, a, b, lead) in figures)
		{
			var at = t + (k - 1) * each * 0.8f;
			c.At(at, () => Show(k));
			c.Over(at, each * 1.7f, f => { if (IsInstanceValid(row.Cells[k])) row.Cells[k].Text = lead + ((long)Math.Round(a + (b - a) * (double)f)).ToString("#,0"); }, Ease.Out);
			c.At(at, () => pen.To(Position + new Vector2(Cols[k].X - 24 + Cols[k].W, row.Y + Step - 8)));
		}
		Say(c, t + seconds * 0.5f, seconds * 0.5f, row, pen);
	}

	private void Say(Cues c, float t, float seconds, Row row, YearsPen pen)
	{
		var cell = row.Cells[5];
		var n = cell.Text.Length;
		c.Sound(t, "pen", 0, 1.06f, at: 900);
		c.Over(t, seconds, f =>
		{
			if (!IsInstanceValid(cell)) return;
			var k = (int)(n * f);
			cell.VisibleCharacters = f >= 1 ? -1 : k;
			var w = Print.FellIt.GetStringSize(cell.Text[..Math.Min(k, cell.Text.Length)], HorizontalAlignment.Left, -1, 20).X;
			pen.To(Position + new Vector2(Cols[5].X - 24 + w + 3, row.Y + Step - 8 - 2 * (k % 2)));
		}, Ease.Even);
	}

	/// <summary>It didn't turn out as it was going to: a slip's pasted over what was there, and it's written again.</summary>
	public void Correct(Cues c, float t, int i, YearsPen pen)
	{
		if (!_rows.TryGetValue(i, out var row)) return;
		var cell = row.Cells[5];
		var slip = new ColorRect { Color = Kit.White, Position = cell.Position + new Vector2(-4, 5), Size = new Vector2(0, Step - 6), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(slip);
		MoveChild(slip, cell.GetIndex());
		var over = Math.Max(120, Print.FellIt.GetStringSize(cell.Text, HorizontalAlignment.Left, -1, 20).X + 14);
		c.Sound(t, "paste", at: 900);
		c.Over(t, 0.2f, f => { if (IsInstanceValid(slip)) slip.Size = new Vector2(over * f, Step - 6); cell.VisibleRatio = 1; });
		c.At(t + 0.2f, () => { cell.Text = row.Line.Remark; cell.VisibleCharacters = 0; });
		Say(c, t + 0.28f, 0.6f, row, pen);
	}

	/// <summary>Ruled paper, with its columns, and the leaves under it.</summary>
	private sealed partial class Sheet : Control
	{
		public override void _Draw()
		{
			DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
			for (var i = 0; i < 11; i++) DrawLine(new Vector2(20, Head + i * Step), new Vector2(Size.X - 20, Head + i * Step), new Color(Print.Ink, i == 0 ? 0.6f : 0.22f), i == 0 ? 1.6f : 1);
			foreach (var x in new[] { 92f, 412, 530, 660 }) DrawLine(new Vector2(x, 6), new Vector2(x, Size.Y - 6), new Color(Print.Ink, 0.32f), 1.2f);
			// the spine, and the pages that are to come
			for (var i = 0; i < 6; i++) DrawRect(new Rect2(i * 2.4f, 0, 2.4f, Size.Y), new Color(Print.Ink, 0.16f - i * 0.026f));
			for (var i = 0; i < 3; i++) DrawLine(new Vector2(Size.X - 2 - i * 3, 0), new Vector2(Size.X - 2 - i * 3, Size.Y), new Color(Print.Ink, 0.3f), 1);
		}
	}
}

/// <summary>The pen that it's all written with: it's wherever the writing has got to.</summary>
public partial class YearsPen : Control
{
	private readonly TextureRect _pic;
	private Vector2 _to, _at;
	private bool _on, _away;
	private double _t;

	public YearsPen(string art = "pen", float w = 118)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_pic = YearsArt.Pic(art, 0, 0, w, 1, 2, 0);
		_pic.Position = new Vector2(0, -_pic.Size.Y);
		AddChild(_pic);
		Visible = false;
	}

	/// <summary>The nib goes there.</summary>
	public void To(Vector2 at)
	{
		if (Motion.Now == Motion.Level.None) return;
		_to = at;
		if (_on) return;
		_on = true; _away = false; Visible = true; _at = at + new Vector2(160, 190); Position = _at;
	}
	/// <summary>It's laid down.</summary>
	public void Away() { _away = true; _to = new Vector2(_at.X + 260, 900); }

	public override void _Process(double delta)
	{
		if (!_on) return;
		var dt = (float)Math.Min(delta, 0.05) * Math.Max(1, Motion.Rush);
		_t += dt;
		_at = _at.Lerp(_to, 1 - MathF.Exp(-dt * (_away ? 6 : 30)));
		Position = _at + (_away ? Vector2.Zero : new Vector2(0, 1.6f * MathF.Sin((float)_t * 41)));
		_pic.RotationDegrees = _away ? 8 : 2.2f * MathF.Sin((float)_t * 17);
		if (_away && _at.Y > 860) { _on = false; Visible = false; }
	}
}

/// <summary>One of those that came back. It's said once what that is, by whoever had to write it.</summary>
public partial class YearsReturned : Control
{
	private readonly Label _says;
	public YearsReturned()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Size = new Vector2(166, 88);
		PivotOffset = Size / 2;
		_says = Kit.Italic(T("Deceased."), 25, HorizontalAlignment.Center, wrap: false);
		AddChild(Kit.At(_says, 0, 42, 166, 34));
		RotationDegrees = 4;
	}
	public void Lands(Cues c, float t)
	{
		if (Motion.Now == Motion.Level.None) return;
		var home = Position;
		Visible = false;
		c.At(t, () => Visible = true);
		c.Sound(t + 0.14f, "slip", at: 1140);
		c.Over(t, 0.26f, f => { if (!IsInstanceValid(this)) return; Position = home + new Vector2(280 * (1 - f), -120 * (1 - f)); RotationDegrees = 4 - 30 * (1 - f); });
		c.Sound(t + 0.42f, "postmark", at: 1140);
	}
	public override void _Draw()
	{
		DrawRect(new Rect2(4, 5, 166, 88), new Color(Print.Ink, 0.2f));
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink, false, 2);
		// the stamp, and where it's been
		DrawRect(new Rect2(136, 8, 22, 26), Print.Ink); DrawRect(new Rect2(139, 11, 16, 20), Print.Paper, false, 1.4f);
		DrawArc(new Vector2(118, 24), 15, 0, 6.3f, 28, Print.Ink, 1.8f, true);
		for (var i = 0; i < 4; i++) DrawLine(new Vector2(128, 14 + i * 6), new Vector2(162, 13 + i * 6), Print.Ink, 1.6f);
		// who it was to, struck out
		foreach (var (y, w) in new[] { (18f, 74f), (28f, 58f), (38f, 66f) }) DrawLine(new Vector2(14, y), new Vector2(14 + w, y - 1), new Color(Print.Ink, 0.75f), 1.8f, true);
		DrawLine(new Vector2(8, 40), new Vector2(94, 14), Print.Ink, 2, true);
	}
}
