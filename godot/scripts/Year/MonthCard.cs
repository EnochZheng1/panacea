using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// What the month came to: a slip over the paper, once it's been read. Whoever came in walks on, a few at a time, and is counted; the till is
/// added up; whatever moved says why; and the bar of what the year is for runs on from where it was. The strip follows it, figure by figure.
/// It has all happened already, and a press puts all of it at its end; and it's another one, begun once it has all been there a moment, that goes on.
/// </summary>
public partial class MonthCard : Control
{
	private const float X = 110, Y = 66, W = 1060, H = 726;
	private const float C1 = X + 24, C2 = X + 364, C3 = X + 702, Head = Y + 70, Foot = Y + 474;
	private readonly YearMain _main;
	private readonly MonthSlip _s;
	private readonly Control _slip = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly ColorRect _veil = new() { Color = new Color(Print.Table, 0.78f), MouseFilter = MouseFilterEnum.Stop };
	private readonly Button _on;
	private readonly Action _then;
	private readonly List<Row> _rows = new();
	private readonly List<Label> _tillLines = new();
	private readonly List<(Moved M, List<Control> All, float Y)> _moved = new();
	private readonly Counting _net;
	private readonly GoalBar _bar;
	private readonly Bars _bars;
	private readonly List<TickLine> _ticks = new();
	private readonly List<Control> _last = new();
	private Settling? _settled;
	private ulong _came;
	private bool _meant;
	private Game G => _main.G;

	/// <summary>One of the kinds of people who came in: how many, what they were, and some of them.</summary>
	private sealed record Row(Came Who, Counting N, List<Control> Words, Walkers People);

	public MonthCard(YearMain main, string on, Action then)
	{
		_main = main;
		_then = then;
		_s = G.SlipNow()!;
		MouseFilter = MouseFilterEnum.Stop;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		// (not over the strip, which has its own part in this)
		AddChild(Kit.At(_veil, 0, StripView.High, 1280, 800 - StripView.High));
		_slip.Size = new Vector2(1280, 800);
		_slip.PivotOffset = new Vector2(640, Y);
		AddChild(_slip);
		_slip.AddChild(new Paper());
		Put(Kit.Wood(_s.Head, 30, HorizontalAlignment.Center, wrap: false), X, Y + 10, W, 40);
		Put(Kit.Wood(T("WHO CAME IN"), 17, wrap: false), C1, Head + 2, 300, 24);
		Put(Kit.Wood(T("THE TILL"), 17, wrap: false), C2, Head + 2, 300, 24);
		Put(Kit.Wood(T("WHAT MOVED, AND WHY"), 17, wrap: false), C3, Head + 2, 334, 24);
		Who();
		_net = Till(out var under);
		if (_s.Far.Count > 0) under = Far(under);
		_bars = new Bars(_s.Bars);
		var tall = Math.Min(86, Foot - under - 34);
		Put(_bars, C2, Foot - 26 - tall, 300, tall + 24);
		_bars.Visible = tall > 24 && _s.Bars.Count > 0;
		Why();

		// the goal
		var y = Foot + 10;
		var word = Kit.Wood(_s.Now.Word, 19, HorizontalAlignment.Right, wrap: false);
		var ww = Wide(Print.Rye, _s.Now.Word, 19) + 8;
		var title = Kit.Wood(_s.Now.Title, Fit(Print.Rye, _s.Now.Title, 20, W - 60 - ww), wrap: false);
		Put(title, C1, y, W - 48 - ww, 28);
		Put(word, X + W - 24 - ww, y, ww, 28);
		_last.Add(word);
		_bar = new GoalBar(_s.Was, _s.Now);
		Put(_bar, C1, y + 32, W - 48, 36);
		// (what was filled in the month is stamped first, and gives way to what's wanted next)
		if (_s.Filled is { } f)
		{
			var before = G.S.Books.LastOrDefault(b => b.Month < G.S.Month)?.Goal is { } g && g.Kind == f.Kind ? g : f with { Done = 0, Have = Math.Min(Game.StartCash, f.Cost), Stamp = "" };
			_filled = new GoalBar(before, f);
			Put(_filled, C1, y + 32, W - 48, 36);
			_filledTitle = Kit.Wood(f.Title, Fit(Print.Rye, f.Title, 20, W - 60), wrap: false);
			Put(_filledTitle, C1, y, W - 48, 28);
			_next.Add(_bar); _next.Add(title);
		}
		y += _s.Now.Cost > 0 ? 70 : 32;
		var line = Kit.Italic(_s.GoalLine, Fit(Print.FellIt, _s.GoalLine, 21, W - 50), wrap: false);
		Put(line, C1, y, W - 48, 28);
		_last.Add(line);
		if (_s.Now.MarkAt > 0 && Wide(Print.FellIt, _s.GoalLine, 21) + MarkSays.Wide < W - 80) { var says = new MarkSays(); Put(says, X + W - 24 - MarkSays.Wide, y, MarkSays.Wide, 28); _last.Add(says); }
		y += 29;
		var ticked = _s.List.Select(a => (Title: a.Title, Lost: a.Lost, Open: false)).ToList();
		if (_s.Filled is { } full) ticked.Insert(0, (full.Title, false, false));
		// (and what was so when the presses were started, and isn't)
		foreach (var what in _main.Undone.Take(Math.Max(0, 3 - ticked.Count))) ticked.Add((what + T(": ") + T("it isn’t so any more"), false, true));
		var tp = 21;
		while (tp > 15 && ticked.Sum(k => Wide(Print.Fell, k.Title, tp) + 60) > W - 48) tp--;
		var tx = C1;
		foreach (var (what, lost, open) in ticked)
		{
			var t = new TickLine(what, lost, open, tp);
			Put(t, tx, y, t.Wide, 26);
			_ticks.Add(t);
			tx += Math.Max(t.Wide + 24, ticked.Count < 3 ? (W - 48) / 2 : 0);
		}
		if (ticked.Count > 0) y += 28;
		_rule = y + 5;

		// one line of advice, for the one that's coming
		if (_s.Advice is { Say.Length: > 0 } h && Panacea.UI.Settings.Suggestions)
		{
			var room = Y + H - 12 - _rule - 8;
			var (say, why) = (Kit.Roman(h.Say, 22), Kit.Italic(h.Why, 20));
			float a = 0, z = 0;
			for (var p = 0; p < 5; p++)
			{
				a = Tall(say, Print.Fell, 22 - p / 2, 650); z = Tall(why, Print.FellIt, 20 - p, 650);
				if (a + z <= room) break;
			}
			var top = _rule + 8 + Math.Max(0, (room - a - z) / 2);
			Put(say, C1, top, 650, a); Put(why, C1, top + a, 650, z);
			_last.Add(say); _last.Add(why);
		}
		// (whoever goes past in the street goes over this as well)
		if (Motion.Boils) _slip.AddChild(Kit.At(new ShadowsOver(560, 1.6f), X + 5, Y + 5, W - 10, H - 10));
		_on = Kit.Lever(on, 346, 64, Go, Fit(Print.Rye, on, 23, 316));
		_on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 7, 0));
		Put(_on, X + W - 370, Math.Min(Y + H - 78, _rule + 12), 346, 64);
		// (holding on isn't enough to go past it: what it came to is for reading)
		_on.ButtonDown += () => _meant = _settled is { Done: true };
		Settling.Not(_on);
		AddChild(new Prompter { Away = () => main.HasCard });
		YearMain.Start(_on);
	}
	private readonly float _rule;
	private readonly GoalBar? _filled;
	private readonly Label? _filledTitle;
	private readonly List<Control> _next = new();

	/// <summary>What doesn't go into its column, if there's anything: for the test of every month there is.</summary>
	public string? Spills => _total + 52 > Foot + 2 ? $"who came in, to {_total + 52 - Foot:0} below" : _why > Foot + 3 ? $"what moved, to {_why - Foot:0} below" : _sum + 40 + 23 * Math.Min(2, _s.After.Count) > Foot ? "the till" : _far > 0 ? "those who wrote" : null;
	private float _why;

	private void Put(Control c, float x, float y, float w, float h) { if (c is Label) c.MouseFilter = MouseFilterEnum.Ignore; _slip.AddChild(Kit.At(c, x, y, w, h)); }
	private static float Wide(Font f, string s, int px) => f.GetStringSize(s, HorizontalAlignment.Left, -1, px).X;
	/// <summary>The largest type, up to a size, that a line goes into so much room in.</summary>
	private static int Fit(Font f, string s, int px, float w) { while (px > 15 && Wide(f, s, px) > w) px--; return px; }
	private static float Tall(Label l, Font font, int px, float w)
	{
		l.AddThemeConstantOverride("line_spacing", -4);
		l.AddThemeFontSizeOverride("font_size", px);
		return Kit.Lines(l.Text, font, px, w) * (font.GetHeight(px) - 4) + 4;
	}

	// ---------- who came in ----------

	private void Who()
	{
		var n = Math.Max(1, _s.Came.Count);
		// what's too long to go beside the figure goes under it, right across; and so does whatever there is to say of them
		bool Long(Came c) => Wide(Print.FellIt, c.What, 17) > 138;
		string Under(Came c) => (Long(c) ? c.What : "") + (Long(c) && c.Why.Length > 0 ? Space : "") + (c.Why.Length > 0 ? F($"({c.Why})") : "");
		int Deep(Came c) => Under(c).Length == 0 ? 0 : Broken(Under(c), 18, 316);
		var step = Math.Min(53f, (Foot - Head - 26 - 60 - _s.Came.Sum(Deep) * 21) / n);
		var y = Head + 30;
		foreach (var c in _s.Came)
		{
			var tall = Math.Min(40, step - 6);
			var people = new Walkers(G, c, tall);
			Put(people, C1, y, 172, step);
			var count = new Counting(20) { To = c.Count };
			Put(count, C1 + 182, y + (step - 46) / 2 - 1 + (Long(c) ? 14 : 0), 130, 25);
			var words = new List<Control>();
			if (!Long(c))
			{
				var what = Kit.Italic(c.What, Fit(Print.FellIt, c.What, 19, 136), wrap: false);
				Put(what, C1 + 182, y + (step - 46) / 2 + 21, 138, 24);
				words.Add(what);
			}
			y += step;
			if (Deep(c) > 0)
			{
				var why = Kit.Italic(Under(c), 18, HorizontalAlignment.Right);
				why.AddThemeConstantOverride("line_spacing", -4);
				Put(why, C1, y - 3, 316, 21 * Deep(c) + 1);
				words.Add(why);
				y += 21 * Deep(c);
			}
			_rows.Add(new(c, count, words, people));
		}
		_total = y + 6;
		var all = Kit.Wood(_s.TotalWords, Fit(Print.Rye, _s.TotalWords, 19, 312), HorizontalAlignment.Right, wrap: false);
		Put(all, C1, _total + 5, 316, 26);
		_totals.Add(all);
		if (_s.Against.Length > 0)
		{
			var than = Kit.Italic(_s.Against, 19, HorizontalAlignment.Right);
			than.AddThemeConstantOverride("line_spacing", -5);
			Put(than, C1, _total + 29, 316, 44);
			_totals.Add(than);
		}
	}
	private readonly List<Control> _totals = new();
	private float _total;

	// ---------- the till ----------

	private Counting Till(out float under)
	{
		var step = Math.Min(30f, 190f / Math.Max(1, _s.Till.Count));
		var y = Head + 30;
		foreach (var l in _s.Till)
		{
			var fig = Kit.Wood(l.Figure, 17, HorizontalAlignment.Right, wrap: false);
			var fw = Wide(Print.Rye, l.Figure, 17) + 6;
			var what = Kit.Roman(l.What, Fit(Print.Fell, l.What, 20, 296 - fw), wrap: false);
			Put(what, C2, y, 300 - fw, 26); Put(fig, C2 + 300 - fw, y + 1, fw, 26);
			_tillLines.Add(what); _tillLines.Add(fig);
			y += step;
		}
		_sum = y + 3;
		var better = Kit.Roman(_s.Better, 21, wrap: false);
		Put(better, C2, y + 8, 170, 28);
		_net2.Add(better);
		var net = new Counting(24) { To = Math.Abs(_s.Net), Money = true, Right = true };
		Put(net, C2 + 130, y + 5, 170, 32);
		y += 40;
		foreach (var l in _s.After.Take(2))
		{
			var words = F($"{l.What}: {l.Figure}");
			var after = Kit.Italic(words, Fit(Print.FellIt, words, 19, 300), wrap: false);
			Put(after, C2, y, 300, 24);
			_net2.Add(after);
			y += 23;
		}
		under = y + 6;
		return net;
	}
	/// <summary>In the year of the letters: what came of them, as far as anybody could know, and who was sent back. Whoever's dead of it is in black.</summary>
	private float Far(float y)
	{
		var head = Kit.Wood(T("OF THOSE WHO WROTE"), 16, wrap: false);
		Put(head, C2, y, 300, 22);
		_net2.Add(head);
		y += 23;
		string N(Came f) => f.Count.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
		var w = Math.Max(44, _s.Far.Max(f => Wide(Print.Rye, N(f), 16)) + 14);
		// (what they'd had is said of as many of them as there's room for)
		var (px, told) = (18, _s.Far.Count);
		string Says(int i) => _s.Far[i].Why.Length > 0 && i < told ? F($"{_s.Far[i].What}: {_s.Far[i].Why}") : _s.Far[i].What;
		int Deep(int i) => Math.Min(3, Broken(Says(i), px, 296 - w));
		bool Over() => y + _s.Far.Select((_, i) => Deep(i) * (px + 2) + 2).Sum() > Foot + 1;
		while (Over() && px > LargePrint.Pick(17, 17, 18)) px--;
		while (Over() && told > 0) told--;
		_far = Over() ? 1 : 0;
		for (var i = 0; i < _s.Far.Count; i++)
		{
			var f = _s.Far[i];
			var (n, says, lines) = (N(f), Says(i), Deep(i));
			var fig = new Control();
			fig.Draw += () => { if (f.Lost) fig.DrawRect(new Rect2(0, 1, w - 6, 20), Print.Ink); fig.DrawString(Print.Rye, new Vector2(0, 17), n, HorizontalAlignment.Center, w - 6, 16, f.Lost ? Kit.White : Print.Ink); };
			Put(fig, C2, y, w, 22);
			var what = Kit.Italic(says, px);
			what.AddThemeConstantOverride("line_spacing", -5);
			Put(what, C2 + w + 2, y - 1, 298 - w, lines * (px + 2) + 3);
			_net2.Add(fig); _net2.Add(what);
			y += lines * (px + 2) + 2;
		}
		return y + 4;
	}
	private int _far;
	private readonly List<Control> _net2 = new();
	private float _sum;

	// ---------- what moved ----------

	private void Why()
	{
		const float wide = 334;
		// all of the reasons, if they go in, closer together and a point or two smaller if need be; and if they still don't, the
		// smallest that there is of them, on whichever figure, is put with the other things
		var named = _s.Moved.Select(m => m.Reasons.Count).ToArray();
		var (px, gap) = (19, 9);
		float High(int i) => 25 + gap + Reasons(_s.Moved[i], named[i]).Sum(r => Lines(r.Why, px) * (px + 2f) + 1);
		bool Over() => Enumerable.Range(0, named.Length).Sum(High) - gap > Foot - Head - 32;
		if (Over()) gap = 5;
		while (Over() && px > LargePrint.Pick(17, 18, 19)) px--;
		// (the first time it's two of them, or there'd be no fewer lines than there were)
		int Left(int i) => Math.Max(1, named[i] - (named[i] == _s.Moved[i].Reasons.Count ? 2 : 1));
		double Loss(int i) => Math.Abs(_s.Moved[i].Reasons[Left(i)].By) * (_s.Moved[i].Stat switch { Stat.Regulars => 0.4, Stat.Trust => 2, _ => 1 });
		while (Over() && Enumerable.Range(0, named.Length).Where(n => named[n] > 1 && _s.Moved[n].Reasons.Count > 2).OrderBy(Loss).ThenByDescending(High).FirstOrDefault(-1) is >= 0 and var least) named[least] = Left(least);
		// (when they're all long ones, and there's nothing more to be left out)
		while (Over() && px > 17) px--;
		if (Over()) gap = 1;
		var y = Head + 30;
		for (var i = 0; i < named.Length; i++)
		{
			var m = _s.Moved[i];
			var all = new List<Control>();
			var icon = m.Stat switch { Stat.Name => "rosette", Stat.Talk => "speech", Stat.Regulars => "heads", Stat.Trust => "heart", Stat.Death => "grave", _ => "tick" };
			var pic = new Control { MouseFilter = MouseFilterEnum.Ignore };
			pic.Draw += () => Icon.Draw(pic, icon, Vector2.Zero, 19, Print.Ink, Kit.White);
			Put(pic, C3, y + 2, 20, 20); all.Add(pic);
			var name = Kit.Wood(m.Name, 18, wrap: false);
			Put(name, C3 + 27, y - 2, 200, 26); all.Add(name);
			var fig = Kit.Wood(m.Stat == Stat.Death ? $"{m.To - m.From}" : m.Figure, 18, HorizontalAlignment.Right, wrap: false);
			Put(fig, C3 + wide - 100, y - 2, 100, 26); all.Add(fig);
			var top = y;
			y += 25;
			foreach (var r in Reasons(m, named[i]))
			{
				var lines = Lines(r.Why, px);
				var why = Kit.Italic(r.Why, px);
				why.AddThemeConstantOverride("line_spacing", -5);
				Put(why, C3 + 27, y, wide - 27 - 44, lines * (px + 2) + 4); all.Add(why);
				if (r.Figure.Length > 0) { var by = Kit.Roman(r.Figure, px, HorizontalAlignment.Right, wrap: false); Put(by, C3 + wide - 60, y, 60, 24); all.Add(by); }
				y += lines * (px + 2) + 1;
			}
			y += gap;
			_moved.Add((m, all, top));
		}
		_why = y - gap;
		if (_s.Moved.Count == 0) { var none = Kit.Italic(T("Nothing did."), 20); Put(none, C3, y, wide, 26); }
	}

	/// <summary>The largest of them, by name; and whatever they leave over, in one.</summary>
	private static List<Reason> Reasons(Moved m, int named)
	{
		if (m.Reasons.Count <= named) return m.Reasons;
		var rest = m.Reasons.Skip(named).Sum(r => r.By);
		return m.Reasons.Take(named).Append(new Reason(T("and other things"), rest, rest == 0 ? "" : m.Stat == Stat.Trust ? Game.Halves(rest) : (rest < 0 ? "−" : "+") + Math.Abs(rest))).ToList();
	}
	private static int Lines(string why, int px) => Math.Min(3, Broken(why, px, 334 - 27 - 44));
	private static int Broken(string text, int px, float w) => Kit.Lines(text, Print.FellIt, px, w);

	// ---------- the show ----------

	public override void _Ready()
	{
		var strip = _main.Strip;
		foreach (var c in _rows.SelectMany(r => r.Words).Concat(_tillLines).Concat(_totals).Concat(_net2).Concat(_moved.SelectMany(m => m.All)).Concat(_last)) c.Modulate = Colors.Transparent;
		var show = Cues.On(this);
		void In(float t, IEnumerable<Control> all, float seconds = 0.12f) { foreach (var c in all) show.Over(t, seconds, f => c.Modulate = new Color(1, 1, 1, f), Ease.Even); }
		void Drops(float t, Control c, float from = -10) { var home = c.Position; show.Over(t, 0.16f, f => { c.Modulate = new Color(1, 1, 1, Math.Min(1, f * 1.6f)); c.Position = home + new Vector2(0, from * (1 - f)); }); }
		show.Over(0, 0.26f, f => { _slip.Position = new Vector2(0, -90 * (1 - f)); _slip.Modulate = new Color(1, 1, 1, Math.Min(1, f * 2.4f)); _veil.Color = new Color(Print.Table, 0.78f * f); }, Ease.Back);
		show.Sound(0, "card_over");

		// they walk on, and are counted
		var t = 0.24f;
		foreach (var r in _rows)
		{
			show.Over(t, 0.55f, f => r.People.At = f, Ease.Even);
			show.Over(t + 0.06f, 0.42f, r.N.Count, Ease.Out);
			In(t, r.Words);
			for (var i = 0; i < Math.Min(3, r.People.Many); i++) show.Sound(t + 0.1f + i * 0.09f, "steps_shoes", -5, 0.92f + 0.08f * i);
			t += 0.12f;
		}
		show.Over(t + 0.1f, 0.18f, f => { _ruleA = f; QueueAll(); });
		In(t + 0.2f, _totals);

		// the till is added up
		t = 0.75f;
		for (var i = 0; i < _tillLines.Count; i += 2)
		{
			Drops(t, _tillLines[i]); Drops(t, _tillLines[i + 1]);
			show.Sound(t + 0.04f, _s.Till[i / 2].Cents > 0 ? "coin" : "tick", -2, 1 + 0.03f * i);
			t += 0.07f;
		}
		show.Over(t, 0.16f, f => { _ruleB = f; QueueAll(); });
		In(t + 0.05f, _net2);
		show.Over(t + 0.05f, 0.4f, _net.Count, Ease.Out);
		show.Over(t, 0.45f, f => _bars.Up = f, Ease.Out);
		var paid = G.S.Cash;
		show.At(t + 0.42f, () => strip.Send(Stat.Till, new Chip("coin", (_s.Net < 0 ? "−" : "+") + Game.Cents(Math.Abs(_s.Net)), ChipLook.Certain, ""), new Vector2(C2 + 240, _sum + 24), () => { strip.Roll("till", paid); Sfx.Play("till"); }));

		// what moved
		t = Math.Max(t + 0.25f, 1.35f);
		foreach (var (m, all, top) in _moved)
		{
			foreach (var c in all) Drops(t, c, -6);
			if (strip.Of(m.Stat) != null)
			{
				var (chip, id) = (new Chip(m.Stat switch { Stat.Name => "rosette", Stat.Talk => "speech", _ => "heads" }, m.Figure, ChipLook.Certain, ""), m.Stat switch { Stat.Name => "name", Stat.Talk => "talk", _ => "regulars" });
				var from = new Vector2(C3 + 300, top + 12);
				show.At(t + 0.14f, () => strip.Send(m.Stat, chip, from, () => { strip.Roll(id, m.To); Sfx.Play(m.Stat == Stat.Name ? m.To >= m.From ? "name_up" : "name_down" : m.Stat == Stat.Talk ? m.To > m.From ? "talk_up" : "talk_down" : m.To >= m.From ? "up" : "down"); }));
			}
			else if (m.Stat == Stat.Death) show.Sound(t + 0.1f, "knell");
			else show.Sound(t + 0.1f, "heart", -3);
			t += 0.15f;
		}

		// and the bar runs on
		t = Math.Max(t + 0.05f, 2f);
		if (_filled is { } done && _filledTitle is { } its)
		{
			foreach (var c in _next) c.Modulate = Colors.Transparent;
			show.Over(t, 0.5f, f => done.At = f, Ease.Both);
			// (if it was filled over the counter the strip has said so, and gone on)
			show.At(t + 0.3f, () => { if (strip.Goal != _s.Now.Kind) strip.Roll(_s.Filled!); });
			show.Sound(t + 0.46f, "goal");
			show.Over(t + 1.25f, 0.2f, f => { foreach (var c in new Control[] { done, its }) c.Modulate = new Color(1, 1, 1, 1 - f); foreach (var c in _next) c.Modulate = new Color(1, 1, 1, f); });
			t += 1.4f;
		}
		show.Over(t, 0.5f, f => _bar.At = f, Ease.Both);
		show.At(t + 0.3f, () => strip.Roll(_s.Now));
		if (_s.Was.Black + _s.Was.Lined < _s.Was.MarkAt && _s.Now.MarkAt > 0 && _s.Now.Black + _s.Now.Lined >= _s.Now.MarkAt) show.Sound(t + 0.45f, "mark");
		var first = _last.Take(_last.Any(l => l is MarkSays) ? 3 : 2).ToList();
		In(t + 0.35f, first, 0.2f);
		t += 0.45f;
		foreach (var k in _ticks)
		{
			show.Over(t, 0.26f, f => k.In = f);
			show.Sound(t, k.Lost || k.Open ? "struck_out" : "stamp");
			t += 0.18f;
		}
		In(t + 0.05f, _last.Skip(first.Count), 0.25f);
		show.At(t + 0.3f, () =>
		{
			// from here on the strip's as it stands
			strip.Held = false;
			strip.Move(G.StripNow());
			// (whoever pressed to see the end of it hasn't seen it yet)
			AddChild(_settled = new Settling(_main, Time.GetTicksMsec() - _came < 1000 * Motion.S(t + 0.25f) ? 0.6 : 0.25, _on));
		});
		_came = Time.GetTicksMsec();
		show.Go();
	}

	private float _ruleA, _ruleB;
	private void QueueAll() { foreach (var p in _slip.GetChildren().OfType<Paper>()) p.QueueRedraw(); }

	/// <summary>The first press finishes it. One that's begun after that goes on.</summary>
	private void Go()
	{
		if (Cues.Busy) { Cues.FinishAll(); return; }
		if (!_meant) return;
		_main.Strip.Held = false;
		_then();
	}

	// ---------- the pieces of it ----------

	/// <summary>The slip itself, and its rules.</summary>
	private sealed partial class Paper : Control
	{
		public Paper() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); }
		public override void _Draw()
		{
			var c = GetParent().GetParent<MonthCard>();
			DrawRect(new Rect2(X + 7, Y + 9, W, H), new Color(0, 0, 0, 0.35f));
			DrawRect(new Rect2(X, Y, W, H), Print.Ink);
			DrawRect(new Rect2(X + 5, Y + 5, W - 10, H - 10), Kit.White);
			DrawRect(new Rect2(X + 20, Y + 56, W - 40, 3), Print.Ink);
			DrawRect(new Rect2(C2 - 18, Head, 1.2f, Foot - Head - 4), Print.Ink);
			DrawRect(new Rect2(C3 - 18, Head, 1.2f, Foot - Head - 4), Print.Ink);
			DrawRect(new Rect2(X + 20, Foot + 2, W - 40, 3), Print.Ink);
			DrawRect(new Rect2(X + 20, c._rule, W - 40, 1.2f), Print.Ink);
			if (c._ruleA > 0) DrawRect(new Rect2(C1, c._total, 316 * c._ruleA, 2), Print.Ink);
			if (c._ruleB > 0) DrawRect(new Rect2(C2, c._sum, 300 * c._ruleB, 2), Print.Ink);
		}
	}

	/// <summary>A figure that counts up to what it is.</summary>
	private sealed partial class Counting : Label
	{
		public long To { get; init; }
		public bool Money { get; init; }
		public bool Right { init { if (value) HorizontalAlignment = HorizontalAlignment.Right; } }
		public Counting(int size) { AddThemeFontOverride("font", Print.Rye); AddThemeFontSizeOverride("font_size", size); AddThemeColorOverride("font_color", Print.Ink); MouseFilter = MouseFilterEnum.Ignore; }
		public void Count(float f) { var n = (long)Math.Round(To * f); Text = Money ? Game.Cents(n) : n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); }
	}

	/// <summary>Some of whoever came, walking on: one for every seven, and no more than nine. Whoever's known here is himself. Those who were sent away walk off again.</summary>
	private sealed partial class Walkers : Control
	{
		private readonly List<(Texture2D Pic, float W)> _all = new();
		private readonly float _tall;
		private readonly bool _lost;
		private float _at;
		public int Many => _all.Count;
		public float At { set { _at = value; QueueRedraw(); } }
		private static readonly string[] Crowd = { "wc_longshoreman", "wc_widow_c", "wc_clerk_b", "wc_oldman_b", "wc_lady", "wc_longshoreman_c", "wc_mother_b", "wc_topper", "wc_seamstress_c", "wc_driver" };

		public Walkers(Game g, Came c, float tall)
		{
			MouseFilter = MouseFilterEnum.Ignore;
			ClipContents = true;
			_tall = tall; _lost = c.Lost;
			var each = c.Id switch { "barrow" => 36, "letters" or "boxes" => 60, "named" => 1, _ => 7 };
			var n = Math.Clamp((int)Math.Round(c.Count / (double)each), 1, 9);
			var known = c.Id == "named" ? g.S.Sales.Where(s => s.Month == g.S.Month).Select(s => g.C.CastBy.TryGetValue(s.Person, out var p) ? p.Id is "thomas" or "ellsworth" ? Kit.Ellsworth(g) : p.Cut : "wc_clerk_b").Distinct().ToList() : new List<string>();
			for (var i = 0; i < n; i++)
			{
				var cut = c.Id switch { "barrow" => "stage:crate", "letters" => "wc_sack", "boxes" => "wc_powders", "named" => known.ElementAtOrDefault(i) ?? "", _ => Crowd[(i * 3 + c.Id.Length + g.S.Month) % Crowd.Length] };
				if (cut.Length == 0) continue;
				var t = Kit.Small(cut, tall);
				_all.Add((t, tall * t.GetWidth() / t.GetHeight()));
			}
			// (crates and sacks aren't stood on one another)
			if (c.Id is "barrow" or "letters") while (_all.Count > 1 && _all.Sum(a => a.W + 4) > 166) _all.RemoveAt(_all.Count - 1);
			TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		}

		// having been counted, they stand about: one shifts from foot to foot, and another looks round to see who's behind him
		private readonly float[] _turn = new float[12], _sway = new float[12];
		private float _t, _next = 0.4f, _drawn;
		public override void _Process(double delta)
		{
			if (_at < 1 || !Motion.Boils || _all.Count == 0) return;
			var d = (float)Math.Min(delta, 0.05);
			_t += d; _next -= d;
			if (_next <= 0) { _next = 0.3f + 0.8f * GD.Randf(); var i = (int)(GD.Randi() % (uint)_all.Count); if (GD.Randf() < 0.3f && !_lost) _turn[i] = 1 - _turn[i]; else _sway[i] = 1; }
			for (var i = 0; i < _sway.Length; i++) _sway[i] = Math.Max(0, _sway[i] - d / 0.7f);
			if (_t - _drawn > 1 / 14f) { _drawn = _t; QueueRedraw(); }
		}

		public override void _Draw()
		{
			if (_at <= 0) return;
			var foot = Size.Y - 4;
			DrawRect(new Rect2(0, foot, 168 * Math.Min(1, _at * 2), 1), new Color(Print.Ink, 0.5f));
			var room = 160f / Math.Max(1, _all.Count);
			var step = Math.Min(room, _all.Count == 0 ? 0 : _all.Max(a => a.W) + 3);
			for (var i = _all.Count - 1; i >= 0; i--)
			{
				var (pic, w) = _all[i];
				var home = 2 + i * step;
				// the first of them has the furthest to go
				var f = Math.Clamp(_at * 1.5f - (_all.Count - 1 - i) * 0.05f, 0, 1);
				var x = _lost ? home + 190 * f * f : Mathf.Lerp(-40 - w, home, 1 - (1 - f) * (1 - f));
				var hop = f < 1 ? Math.Abs(MathF.Sin(f * 14)) * 2.6f : 0;
				if (_lost) { x = Mathf.Lerp(home, home + 6, f); }
				var r = new Rect2(x, foot - _tall - hop, w, _tall);
				var lean = f < 1 ? 0 : 0.022f * MathF.Sin(_t * 2.1f + i * 1.9f) + 0.1f * MathF.Sin(_sway[i] * MathF.Tau) * _sway[i];
				DrawSetTransform(new Vector2(r.GetCenter().X, foot), lean, new Vector2(_lost != _turn[i] > 0.5f ? -1 : 1, 1));
				DrawTextureRect(pic, new Rect2(-w / 2, -_tall - hop, w, _tall), false, new Color(1, 1, 1, _lost ? 0.42f : 1));
			}
			DrawSetTransform(Vector2.Zero);
		}
	}

	/// <summary>The months of the year so far: the better by, above the line and black; the worse by, below it and hollow. The last of them's this one.</summary>
	private sealed partial class Bars : Control
	{
		private readonly List<MonthBar> _all;
		private float _up;
		public float Up { set { _up = value; QueueRedraw(); } }
		public Bars(List<MonthBar> all) { _all = all; MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Draw()
		{
			if (_all.Count == 0) return;
			float most = Math.Max(1, _all.Max(b => Math.Max(0, b.Net))), least = Math.Max(0, _all.Max(b => -b.Net));
			var room = Size.Y - 24;
			var by = room / (most + least);
			var line = most * by;
			var step = Math.Min(50f, Size.X / Math.Max(6, _all.Count));
			for (var i = 0; i < _all.Count; i++)
			{
				var b = _all[i];
				var h = Math.Max(2, Math.Abs(b.Net) * by) * (i == _all.Count - 1 ? _up : 1);
				var r = b.Net >= 0 ? new Rect2(i * step + 3, line - h, step - 9, h) : new Rect2(i * step + 3, line, step - 9, h);
				if (b.Net >= 0) DrawRect(r, Print.Ink); else { DrawRect(r, Kit.White); DrawRect(r.Grow(-0.8f), Print.Ink, false, 1.6f); }
				var name = Code == "zh" ? b.Name.TrimEnd('月') : b.Name[..1];
				DrawString(Print.Rye, new Vector2(i * step, Size.Y - 3), name, HorizontalAlignment.Center, step - 3, i == _all.Count - 1 ? 16 : 14, Print.Ink);
			}
			DrawRect(new Rect2(0, line - 0.8f, Size.X, 1.8f), Print.Ink);
		}
	}

	/// <summary>The bar, on its way from last month's end to this one's.</summary>
	private sealed partial class GoalBar : Control
	{
		private readonly BigGoal _was, _now;
		private float _at;
		public float At { set { _at = value; QueueRedraw(); } }
		public GoalBar(BigGoal was, BigGoal now) { (_was, _now) = (was, now); MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Draw()
		{
			if (_now.Cost <= 0) return;
			var r = new Rect2(0, 3, Size.X, 23);
			var mark = _now.MarkAt > 0 && _was.MarkAt > 0 ? Mathf.Lerp((float)_was.MarkAt, (float)_now.MarkAt, _at) : _now.MarkAt > 0 ? (float)_now.MarkAt * (_at > 0.5f ? 1 : 0) : 0;
			Icon.Bar(this, r, Mathf.Lerp((float)_was.Black, (float)_now.Black, _at), Mathf.Lerp((float)_was.Lined, (float)_now.Lined, _at), mark);
			if (_now.Stamp.Length > 0 && _at > 0.8f) ListLeaf.Stamp(this, r.GetCenter(), _now.Stamp, 22, (_at - 0.8f) * 5);
			// where it was, last month
			var x = (float)(_was.Black + _was.Lined) * (Size.X - 4) + 2;
			if (_at > 0.2f && x > 6 && Math.Abs(_was.Black + _was.Lined - _now.Black - _now.Lined) > 0.004) DrawDashedLine(new Vector2(x, 0), new Vector2(x, 30), Print.Ink, 1.4f, 3);
		}
	}

	/// <summary>Something on the list that was ticked, or struck out, in the month.</summary>
	private sealed partial class TickLine : Control
	{
		private readonly string _what;
		private readonly int _px;
		private float _in;
		public float Wide { get; }
		public bool Lost { get; }
		/// <summary>It was so, and may be again.</summary>
		public bool Open { get; }
		public float In { set { _in = value; QueueRedraw(); } }
		public TickLine(string what, bool lost, bool open, int px) { (_what, Lost, Open, _px) = (what, lost, open, px); Wide = MonthCard.Wide(Print.Fell, what, px) + 36; MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Draw()
		{
			if (_in <= 0) return;
			DrawRect(new Rect2(1, 3, 19, 19), Print.Ink, false, 2);
			DrawString(Print.Fell, new Vector2(30, 20), _what, HorizontalAlignment.Left, -1, _px, Print.Ink);
			if (Lost) DrawLine(new Vector2(-4, 13), new Vector2(-4 + (Wide + 4) * _in, 11), Print.Ink, 2.6f, true);
			else if (!Open) Icon.Tick(this, new Vector2(2, -4), 25, Print.Ink, _in);
		}
	}
}
