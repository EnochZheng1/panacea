using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The list, over whatever's on the table. Three leaves: what the year is for, and six other things that it might be; what the figures on the
/// strip are, and what they do; and what might be done this month. G, ? and H turn to them, and Esc puts the card away.
/// </summary>
public partial class ListCard : Control
{
	private const float X = 210, Y = 20, W = 860, H = 760, Pad = 28;
	private readonly YearMain _main;
	private readonly Control _leaf = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Button[] _tabs = new Button[3];
	private Game G => _main.G;

	public ListCard(YearMain main, int leaf)
	{
		_main = main;
		LargePrint.NoFit(this);
		var card = new Panel { MouseFilter = MouseFilterEnum.Stop };
		card.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 5, 0));
		AddChild(Kit.At(card, X, Y, W, H));
		string[] names = { T("THE LIST"), T("THE FIGURES"), G.ThisStep.ToUpperInvariant() }, keys = { "G", "?", "H" };
		var x = X + W - Pad;
		for (var i = 2; i >= 0; i--)
		{
			var n = i;
			var b = _tabs[i] = Print.Button($"{names[i]}  {keys[i]}", 14, solid: i == leaf, sound: "page_turn");
			var w = MathF.Ceiling(Print.Rye.GetStringSize(b.Text, HorizontalAlignment.Left, -1, LargePrint.Wood(14)).X) + 24;
			b.Pressed += () => { if (n != leaf) main.ShowList(n); };
			x -= w;
			AddChild(Kit.At(b, x, Y + 18, w, 36));
			x -= 8;
		}
		AddChild(_leaf);
		var head = leaf switch { 0 => G.Year < 1888 ? T("What the year is for") : T("What the years are for"), 1 => T("What the figures are"), _ => G.ThisStep };
		AddChild(Kit.At(Kit.Wood(head, 27, wrap: false), X + Pad, Y + 17, 400, 36));
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, X + Pad, Y + 63, W - 2 * Pad, 3));
		var at = new Rect2(X + Pad, Y + 76, W - 2 * Pad, H - 76 - 76);
		switch (leaf)
		{
			case 0: _leaf.AddChild(new ListLeaf(G.Big(), G.Ambitions(), at, T("And, if you’d like"), past: G.Bars().SkipLast(1))); break;
			case 1: Figures(at); break;
			default: Month(at); break;
		}
		var shut = Kit.Lever(T("BACK TO THE SHOP"), 320, 48, main.CloseCard, 20);
		shut.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
		AddChild(Kit.At(shut, X + W / 2 - 160, Y + H - 64, 320, 48));
		YearMain.Start(shut);
	}

	/// <summary>The second leaf: every figure on the strip, in words; and how to read a ticket.</summary>
	private void Figures(Rect2 at)
	{
		var v = Kit.Column(7);
		foreach (var (icon, figure, name, note) in G.FiguresNow())
		{
			var row = Kit.Row(14);
			var left = new Control { CustomMinimumSize = new Vector2(142, 44), MouseFilter = MouseFilterEnum.Ignore };
			left.Draw += () => Icon.Draw(left, icon, new Vector2(0, 2), 22, Print.Ink, Kit.White);
			left.AddChild(Kit.At(Kit.Wood(figure, 21, wrap: false), 30, -3, 110, 28));
			left.AddChild(Kit.At(Kit.Italic(name, 19, wrap: false), 0, 24, 142, 24));
			row.AddChild(left);
			row.AddChild(Kit.Roman(note, 19));
			v.AddChild(row);
			v.AddChild(Print.Rule(1, 0));
		}
		// what the tickets mean, on the tickets themselves
		v.AddChild(Kit.Wood(T("And the tickets, on the cards"), 19));
		foreach (var (chip, says) in new[]
		{
			(new Chip("coin", Game.Signed(50), ChipLook.Certain, ""), T("What’s in a box is certain.")),
			(new Chip("grave", T("about 1 in 6"), ChipLook.Likely, ""), T("What’s in a broken one is likely, or there’s a chance of it.")),
			(new Chip("figure", T("hard to wake"), ChipLook.Hurts, ""), T("What’s in black hurts somebody.")),
			(new Chip("query", T("she’ll say more"), ChipLook.Unknown, ""), T("You’ll know that one afterwards.")),
		})
		{
			var row = Kit.Row(14);
			var one = new Tickets(new[] { chip }, 178) { CustomMinimumSize = new Vector2(178, Tickets.High) };
			row.AddChild(one);
			row.AddChild(Kit.Italic(says, 19));
			v.AddChild(row);
		}
		Scroll(v, at);
	}

	/// <summary>The third: what might be done, and why.</summary>
	private void Month(Rect2 at)
	{
		var v = Kit.Column(6);
		var on = Panacea.UI.Settings.Suggestions;
		var all = on ? G.ThisMonth.Where(h => h.Say.Length > 0).ToList() : new List<Hint>();
		if (!on) v.AddChild(Kit.Roman(T("You’ve put the suggestions away. They can be had back, in the settings."), 23));
		else if (all.Count == 0) v.AddChild(Kit.Roman(G.Year > 1887 ? T("Nobody has anything to suggest any more. It’s only to be seen what becomes of it.") : T("There’s nothing that wants doing."), 23));
		foreach (var h in all) v.AddChild(new HintLine(h.Say, h.Why, h.Met));
		if (G.OnTheSpike is { } o)
		{
			v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6), MouseFilter = MouseFilterEnum.Ignore });
			v.AddChild(Kit.Wood(o.Taken ? T("An order, that you’ve taken") : T("An order, on the spike"), 21));
			v.AddChild(new HintLine(o.From + T(": ") + o.Words, (o.Say.Length > 0 ? o.Say : o.Wants) + Space + F($"{Game.Cents(o.Price)} each."), o.Taken && o.Suits));
		}
		if (all.Count > 0) v.AddChild(Kit.Italic(T("Nothing here has to be done."), 20));
		// and what it's all towards
		if (G.Big() is { Cost: > 0 } big)
		{
			v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10), MouseFilter = MouseFilterEnum.Ignore });
			v.AddChild(Print.Rule(1.4f, 0));
			var row = Kit.Row(10);
			var what = Kit.Wood(big.Title, 20, wrap: false);
			what.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			row.AddChild(what);
			row.AddChild(Kit.Wood(big.Word, 17, HorizontalAlignment.Right, wrap: false));
			v.AddChild(row);
			var bar = new Control { CustomMinimumSize = new Vector2(0, 34), MouseFilter = MouseFilterEnum.Ignore };
			bar.Draw += () => Icon.Bar(bar, new Rect2(0, 3, bar.Size.X, 20), (float)big.Black, (float)big.Lined, (float)big.MarkAt);
			v.AddChild(bar);
			v.AddChild(Kit.Italic(big.Note, 20));
		}
		Scroll(v, at);
	}

	private void Scroll(Control v, Rect2 at)
	{
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		sc.AddChild(v);
		Print.InkScrollbar(sc);
		_leaf.AddChild(Kit.At(sc, at.Position.X, at.Position.Y, at.Size.X, at.Size.Y));
	}
}

/// <summary>Something to do, with a box to tick, and under it why.</summary>
public partial class HintLine : HBoxContainer
{
	public HintLine(string say, string why, bool met, bool dark = false, int size = 23)
	{
		AddThemeConstantOverride("separation", 12);
		MouseFilter = MouseFilterEnum.Ignore;
		var ink = dark ? Print.Paper : Print.Ink;
		var box = new Control { CustomMinimumSize = new Vector2(26, 30), MouseFilter = MouseFilterEnum.Ignore };
		box.Draw += () => { box.DrawRect(new Rect2(2, 6, 20, 20), ink, false, 2); if (met) Icon.Tick(box, new Vector2(4, 1), 24, ink); };
		AddChild(box);
		var v = Kit.Column(0);
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.AddChild(Kit.Roman(say, size, color: ink));
		if (why.Length > 0) v.AddChild(Kit.Italic(why, 20, color: ink));
		AddChild(v);
	}
}

/// <summary>The one of this month's suggestions that belongs to the screen that's up, on one line, with its box; why, for whoever points at it.</summary>
public partial class HintHere : Control
{
	private readonly Hint _h;
	private readonly bool _dark;
	private readonly int _px;
	public HintHere(Hint h, float wide, bool dark)
	{
		(_h, _dark) = (h, dark);
		MouseFilter = MouseFilterEnum.Stop;
		_px = 20;
		float W() => Print.Fell.GetStringSize(h.Say, HorizontalAlignment.Left, -1, _px).X + 46;
		while (_px > 15 && W() > wide) _px--;
		CustomMinimumSize = Size = new Vector2(W(), 34);
		KeyboardAid.Explain(this, h.Why);
	}
	/// <summary>The line for the screen that's up, if there's one to put up, and somebody wants them.</summary>
	public static HintHere? Of(Game g, float wide, bool dark = false) => Panacea.UI.Settings.Suggestions && g.HintHere() is { Say.Length: > 0 } h ? new HintHere(h, wide, dark) : null;
	public override void _Draw()
	{
		var ink = _dark ? Print.Paper : Print.Ink;
		if (!_dark) { DrawRect(new Rect2(3, 4, Size.X, Size.Y), new Color(Print.Ink, 0.2f)); DrawRect(new Rect2(Vector2.Zero, Size), Kit.White); DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), Print.Ink, false, 2); }
		DrawRect(new Rect2(10, 9, 16, 16), ink, false, 2);
		if (_h.Met) Icon.Tick(this, new Vector2(11, 4), 20, ink);
		DrawString(Print.Fell, new Vector2(35, 23), _h.Say, HorizontalAlignment.Left, -1, _px, ink);
	}
}

/// <summary>
/// What a year is for: the big goal with its bar, and the six things under it, in their three pairs. On the list it's as it stands; at a year's
/// end it's gone through, one at a time, with a stamp on the first.
/// </summary>
public partial class ListLeaf : Control
{
	private readonly BigGoal _big;
	private readonly List<Ambition> _six;
	private readonly Rect2 _at;
	private readonly List<(Ambition A, float Y, Label Title)> _rows = new();
	private readonly List<(string Group, float Y)> _groups = new();
	private readonly List<(BigGoal Goal, float Y)> _past = new();
	private readonly float[] _done;
	private readonly float _bar;
	private float _in, _stamp;
	/// <summary>When all of it's there.</summary>
	public float Ends { get; private set; }
	/// <summary>How far down it goes.</summary>
	public float Foot { get; }

	/// <param name="slow">Seconds to each of the six; nought, and they're all there at once, or nearly.</param>
	/// <param name="past">What was wanted before that, and has been got: it stays over it, with its stamp on.</param>
	public ListLeaf(BigGoal big, List<Ambition> six, Rect2 at, string and, float slow = 0, IEnumerable<BigGoal>? past = null)
	{
		(_big, _six, _at) = (big, six, at);
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		_done = new float[six.Count];
		_slow = slow;
		var x = at.Position.X; var y = at.Position.Y; var w = at.Size.X;
		foreach (var p in past ?? Enumerable.Empty<BigGoal>())
		{
			AddChild(Kit.At(Kit.Wood(p.Title, 19, wrap: false), x + 36, y, w - 200, 26));
			_past.Add((p, y));
			y += 38;
		}
		var word = big.Stamp.Length > 0 ? "" : big.Word;
		var ww = Print.Rye.GetStringSize(word, HorizontalAlignment.Left, -1, 18).X + 6;
		var px = 23;
		// (clear of what's stamped on it)
		var room0 = big.Stamp.Length > 0 && big.Cost > 0 ? w * 0.82f - Print.Rye.GetStringSize(big.Stamp, HorizontalAlignment.Left, -1, 28).X / 2 - 34 : w - ww - 10;
		while (px > 17 && Print.Rye.GetStringSize(big.Title, HorizontalAlignment.Left, -1, px).X > room0) px--;
		AddChild(Kit.At(Kit.Wood(big.Title, px, wrap: false), x, y, w - ww, 30));
		AddChild(Kit.At(Kit.Wood(word, 18, HorizontalAlignment.Right, wrap: false), x + w - ww, y + 3, ww, 26));
		_bar = big.Cost > 0 ? y + 34 : 0;
		y += big.Cost > 0 ? 66 : 32;
		if (big.Line.Length > 0)
		{
			var l = Kit.Italic(big.Line, 20);
			AddChild(Kit.At(l, x, y, w, 24));
			l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			var lines = Kit.Lines(big.Line, Print.FellIt, 20, w);
			if (big.MarkAt > 0 && big.Stamp.Length == 0 && Print.FellIt.GetStringSize(big.Line, HorizontalAlignment.Left, -1, 20).X + MarkSays.Wide < w - 24) AddChild(Kit.At(new MarkSays(), x + w - MarkSays.Wide, y, MarkSays.Wide, 26));
			y += 24 * lines + 8;
		}
		if (and.Length > 0)
		{
			AddChild(Kit.At(Kit.Wood(and, 21, wrap: false), x, y, w, 28));
			// (what a ruled box is, for as long as there's one)
			if (six.Any(a => a.Holds))
			{
				var so = Kit.Italic(T("so, as far as it’s gone"), 18, HorizontalAlignment.Right, wrap: false);
				AddChild(Kit.At(so, x + w - 400, y + 2, 400, 26));
				_ruled = new Vector2(x + w - Print.FellIt.GetStringSize(so.Text, HorizontalAlignment.Left, -1, 18).X - 26, y + 6);
			}
			y += 32;
		}
		string? group = null;
		// the rows give a little, if there's a long line over them
		var room = at.End.Y - y;
		var row = Math.Min(58f, (room - 3 * 28) / 6);
		foreach (var a in six)
		{
			if (a.Group != group) { group = a.Group; _groups.Add((Game.GroupName(group), y)); y += 28; }
			var t = Kit.Roman(a.Title, 22, wrap: false);
			AddChild(Kit.At(t, x + 36, y - 1, w - 210, 28));
			if (a.Line.Length > 0 && !(slow > 0 && a.Done)) AddChild(Kit.At(Kit.Italic(a.Line, 19, wrap: false), x + 36, y + 24, w - 40, 24));
			_rows.Add((a, y, t));
			y += row;
		}
		Foot = y;
	}
	private readonly float _slow;
	private readonly Vector2? _ruled;

	public override void _Ready()
	{
		var c = Cues.On(this);
		// (on the list itself it's a flourish that nobody waits for)
		c.Idle = _slow <= 0;
		c.Over(0, 0.45f, f => { _in = f; QueueRedraw(); });
		var t = _slow > 0 ? 0.5f : 0.06f;
		if (_big.Stamp.Length > 0)
		{
			c.Over(t, 0.2f, f => { _stamp = f; QueueRedraw(); }, Ease.In);
			if (_slow > 0) c.Sound(t + 0.12f, "goal");
			t += _slow > 0 ? 0.6f : 0.05f;
		}
		for (var i = 0; i < _six.Count; i++)
		{
			var (n, a) = (i, _six[i]);
			c.Over(t, 0.22f, f => { _done[n] = f; QueueRedraw(); });
			if (_slow > 0 && a.Done) c.Sound(t, "stamp", -4, 0.94f + 0.05f * i);
			else if (_slow > 0 && a.Lost) c.Sound(t, "struck_out", -4);
			t += _slow > 0 ? _slow : 0.04f;
		}
		Ends = t;
		if (_slow <= 0 && Motion.S(1) <= 0) { _in = 1; _stamp = 1; Array.Fill(_done, 1); QueueRedraw(); return; }
		c.Go();
	}

	public override void _Draw()
	{
		float x = _at.Position.X, w = _at.Size.X;
		if (_bar > 0) Icon.Bar(this, new Rect2(x, _bar, w, 21), (float)_big.Black * _in, (float)_big.Lined * _in, _big.Stamp.Length > 0 ? 0 : (float)_big.MarkAt);
		if (_ruled is { } at) { DrawRect(new Rect2(at, new Vector2(17, 17)), Print.Ink, false, 1.8f); for (var k = 3.5f; k < 16; k += 3.4f) DrawRect(new Rect2(at.X + k, at.Y + 2.5f, 1.6f, 12), Print.Ink); }
		foreach (var (p, y) in _past)
		{
			DrawRect(new Rect2(x + 1, y + 2, 22, 22), Print.Ink, false, 2);
			Icon.Tick(this, new Vector2(x + 2, y - 3), 28, Print.Ink, _in);
			var says = Print.Rye.GetStringSize(p.Stamp, HorizontalAlignment.Left, -1, 17).X + 17 * 1.4f;
			Stamp(this, new Vector2(x + w - says / 2 - 6, y + 13), p.Stamp, 17, 1);
		}
		foreach (var (name, y) in _groups)
		{
			DrawString(Print.Rye, new Vector2(x, y + 20), name, HorizontalAlignment.Left, -1, 15, Print.Ink);
			var n = Print.Rye.GetStringSize(name, HorizontalAlignment.Left, -1, 15).X;
			DrawRect(new Rect2(x + n + 10, y + 14, w - n - 10, 1), Print.Ink);
		}
		for (var i = 0; i < _rows.Count; i++)
		{
			var (a, y, title) = _rows[i];
			var f = _done[i];
			var box = new Rect2(x + 1, y + 2, 22, 22);
			DrawRect(box, Print.Ink, false, 2);
			if (a.Holds) for (var k = 4; k < 21; k += 4) DrawRect(new Rect2(box.Position.X + k, box.Position.Y + 3, 1.8f, 16 * f), Print.Ink);
			if (a.Done) Icon.Tick(this, box.Position + new Vector2(1, -5), 28, Print.Ink, f);
			if (a.Lost)
			{
				var end = Print.Fell.GetStringSize(title.Text, HorizontalAlignment.Left, -1, 22).X + 44;
				DrawLine(new Vector2(x - 6, y + 14), new Vector2(x - 6 + (end + 8) * f, y + 12), Print.Ink, 2.8f, true);
				continue;
			}
			if (_slow > 0) continue;
			// how far it's got
			var bar = new Rect2(x + w - 160, y + 7, 160, 12);
			DrawRect(bar, Print.Ink, false, 2);
			if (a.Of > 0) DrawRect(new Rect2(bar.Position + new Vector2(2, 2), new Vector2(156 * (float)Math.Clamp(a.Now / a.Of, 0, 1) * _in, 8)), Print.Ink);
		}
		if (_big.Stamp.Length > 0 && _stamp > 0) Stamp(this, new Vector2(x + w * 0.82f, _bar > 0 ? _bar + 4 : _at.Position.Y + 14), _big.Stamp, 28, _stamp);
	}

	/// <summary>What's stamped across something, on the day.</summary>
	public static void Stamp(CanvasItem on, Vector2 mid, string words, int px, float f)
	{
		var w = Print.Rye.GetStringSize(words, HorizontalAlignment.Left, -1, px).X + px * 1.4f;
		var h = px * 1.5f;
		on.DrawSetTransform(mid, -0.05f, Vector2.One * (1 + 1.1f * (1 - f)));
		var ink = new Color(Print.Ink, Math.Min(1, f * 2));
		on.DrawRect(new Rect2(-w / 2, -h / 2, w, h), new Color(Kit.White, Math.Min(1, f * 2)));
		on.DrawRect(new Rect2(-w / 2, -h / 2, w, h), ink, false, 3.4f);
		if (px > 19) on.DrawRect(new Rect2(-w / 2 + 6, -h / 2 + 6, w - 12, h - 12), ink, false, 1.2f);
		on.DrawString(Print.Rye, new Vector2(-w / 2, px * 0.36f), words, HorizontalAlignment.Center, w, px, ink);
		on.DrawSetTransform(Vector2.Zero);
	}
}

/// <summary>What the mark on a bar is, for whoever hasn't pointed at it.</summary>
public partial class MarkSays : Control
{
	private const int Px = 18;
	private static string Says => T("where it ought to be by now");
	public static float Wide => MathF.Ceiling(Print.FellIt.GetStringSize(Says, HorizontalAlignment.Left, -1, Px).X) + 20;
	public MarkSays() => MouseFilter = MouseFilterEnum.Ignore;
	public override void _Draw()
	{
		DrawColoredPolygon(new[] { new Vector2(0, 19), new Vector2(14, 19), new Vector2(7, 9) }, Print.Ink);
		DrawString(Print.FellIt, new Vector2(20, 20), Says, HorizontalAlignment.Left, -1, Px, Print.Ink);
	}
}

/// <summary>What a year was for, and what came of it, on its last day: a card over whatever comes next, gone through one thing at a time.</summary>
public partial class TallyCard : Control
{
	private readonly ListLeaf _leaf;
	private readonly Label _line;
	private readonly Button _on;
	private readonly Action _then;

	public TallyCard(Game g, int year, string on, Action then, bool strip = false)
	{
		var t = g.TallyOf(year);
		_then = then;
		// (a script that knows the first beta presses what's under it, and gets it)
		MouseFilter = Rehearsal.Scripted ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		AddChild(new ColorRect { Color = new Color(Print.Table, 0.82f), AnchorRight = 1, AnchorBottom = 1, OffsetTop = strip ? StripView.High : 0, MouseFilter = MouseFilterEnum.Ignore });
		const float X = 210, W = 860;
		float Y = strip ? StripView.High + 8 : 30, H = strip ? 728 : 740;
		var card = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		card.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 5, 0));
		AddChild(Kit.At(card, X, Y, W, H));
		AddChild(Kit.At(Kit.Wood(t.Title, 34, HorizontalAlignment.Center, wrap: false), X, Y + 14, W, 44));
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, X + 28, Y + 64, W - 56, 3));
		AddChild(_leaf = new ListLeaf(t.Big.Line == t.Line ? t.Big with { Line = "" } : t.Big, t.Six, new Rect2(X + 40, Y + 82, W - 80, 540), "", 0.35f));
		var px = 25;
		while (px > 19 && Print.FellIt.GetStringSize(t.Line, HorizontalAlignment.Left, -1, px).X > W - 48) px--;
		_line = Kit.Italic(t.Line, px, HorizontalAlignment.Center, wrap: false);
		AddChild(Kit.At(_line, X + 20, Y + H - 118, W - 40, 34));
		_on = Kit.Lever(on, 440, 54, Go, 22);
		_on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		AddChild(Kit.At(_on, X + W / 2 - 220, Y + H - 72, 440, 54));
		Settling.Not(_on);
		YearMain.Start(_on);
	}
	private Settling? _settled;

	public override void _Ready()
	{
		_line.Modulate = Colors.Transparent;
		// (it comes up by itself, over whatever was being looked for: whoever's still tapping hasn't seen it)
		AddChild(new Settling(null));
		var c = Cues.On(this);
		c.Over(_leaf.Ends + 0.1f, 0.4f, f => _line.Modulate = new Color(1, 1, 1, f), Ease.Even);
		c.At(_leaf.Ends + 0.5f, () => AddChild(_settled = new Settling(null, 0.6, _on)));
		c.Go();
	}

	private void Go()
	{
		if (Cues.Busy) { Cues.FinishAll(); return; }
		if (_settled is not { Done: true }) return;
		QueueFree();
		_then();
	}

	public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); Callable.From(Go).CallDeferred(); } }
}

/// <summary>One page before the last: what you said that it was for, year by year. Boxes, and no total.</summary>
public partial class ShapePage : Control
{
	private readonly Shape _s;
	private readonly float[] _in = new float[4];
	private readonly Label _line;
	private const float X = 120, W = 1040, Top = 190, Row = 104;
	private static readonly float[] Cols = { 640, 830, 1020 };

	public ShapePage(Game g, Action then)
	{
		_s = g.ShapeOfIt();
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		AddChild(new Paper { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(_s.Title, 46, HorizontalAlignment.Center, wrap: false), 0, 44, 1280, 60));
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, X, 116, W, 3));
		for (var i = 0; i < 3; i++) AddChild(Kit.At(Kit.Wood(_s.Heads[i], 17, HorizontalAlignment.Center, wrap: false), Cols[i] - 40, 134, 180, 26));
		for (var i = 0; i < _s.Rows.Count; i++)
		{
			var r = _s.Rows[i];
			AddChild(Kit.At(Kit.Wood(r.Year, 30, wrap: false), X, Top + i * Row + 10, 160, 42));
			AddChild(Kit.At(Kit.Roman(r.Goal, 23), X + 170, Top + i * Row + 4, 330, 60));
		}
		_line = Kit.Italic(_s.Line, 28, HorizontalAlignment.Center);
		AddChild(Kit.At(_line, 140, Top + 4 * Row + 22, 1000, 40));
		AddChild(new Boxes(this));
		var on = Kit.Lever(T("THE LAST OF IT ☞"), 420, 64, () => { if (Cues.Busy) Cues.FinishAll(); else then(); }, 24);
		on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		AddChild(Kit.At(on, 430, 706, 420, 64));
		YearMain.Start(on);
	}

	public override void _Ready()
	{
		_line.Modulate = Colors.Transparent;
		var c = Cues.On(this);
		for (var i = 0; i < 4; i++) { var n = i; c.Over(0.3f + i * 0.55f, 0.45f, f => _in[n] = f); c.Sound(0.3f + i * 0.55f, i < _s.Rows.Count && _s.Rows[i].Paid ? "stamp" : "struck_out", -5); }
		c.Over(2.7f, 0.5f, f => _line.Modulate = new Color(1, 1, 1, f), Ease.Even);
		c.Go();
	}

	private sealed partial class Boxes : Control
	{
		private readonly ShapePage _p;
		public Boxes(ShapePage p) { _p = p; MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); }
		public override void _Process(double delta) => QueueRedraw();
		public override void _Draw()
		{
			for (var i = 0; i < _p._s.Rows.Count; i++)
			{
				var r = _p._s.Rows[i];
				var y = Top + i * Row;
				DrawRect(new Rect2(X, y + Row - 16, W, 1.2f), Print.Ink);
				var k = 0;
				for (var g = 0; g < 3; g++)
					foreach (var on in g switch { 0 => r.Trade, 1 => r.Plain, _ => r.People })
					{
						var box = new Rect2(Cols[g] + k % 2 * 52, y + 14, 38, 38);
						DrawRect(box, Kit.White); DrawRect(box, Print.Ink, false, 3);
						var f = Math.Clamp(_p._in[i] * 6 - k, 0, 1);
						if (on && f > 0) Icon.Tick(this, box.Position + new Vector2(2, -8), 48, Print.Ink, f);
						k++;
					}
				if (r.Stamp.Length > 0 && _p._in[i] > 0) ListLeaf.Stamp(this, new Vector2(X + 380, y + 56), r.Stamp, 17, Math.Min(1, _p._in[i] * 2));
			}
		}
	}

	private sealed partial class Paper : Control
	{
		public Paper() { MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
	}
}
