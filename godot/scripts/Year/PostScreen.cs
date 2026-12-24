using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>An envelope, face up: who it is to, in whatever hand, and where it has come from.</summary>
public partial class Envelope : Button
{
	private readonly LetterDef _l;
	private readonly bool _open, _done;

	public Envelope(Game g, LetterDef l, Action pressed)
	{
		_l = l;
		_open = g.IsOpen(l.Id);
		_done = g.Answered(l.Id);
		FocusMode = FocusModeEnum.All;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		ClipContents = false;
		foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 4, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
		AddThemeStyleboxOverride("focus", ring);
		SetMeta("card", $"{l.Place} | {l.Outside}" + (_done ? " (answered)" : _open ? " (open)" : ""));
		Disabled = !g.CanOpen(l.Id);
		Pressed += pressed;
		MouseEntered += () => { if (!Disabled) Sfx.Play("tick", -14f, 0.15f); };
		var ink = new Color(Print.Ink, l.Hand == "pencil" ? 0.72f : 1f);
		var to = g.Fill(T("Dr. {dr}"));
		var (font, size) = l.Hand switch { "child" => (Print.Fell, 28), "copper" => (Print.FellIt, 29), "type" => (Print.Rye, 19), "pencil" => (Print.FellIt, 24), _ => (Print.FellIt, 26) };
		var lines = Kit.Column(l.Hand == "child" ? 4 : 0);
		lines.AddChild(Print.Label(l.Hand == "type" ? to.ToUpperInvariant() : to, font, size, color: ink, wrap: false));
		lines.AddChild(Print.Label(l.Hand == "type" ? T("NEW-YORK") : T("New-York"), font, size - 3, color: ink, wrap: false));
		AddChild(Kit.At(lines, l.Hand == "child" ? 34 : 62, l.Hand == "child" ? 74 : 78, 210));
		if (l.Hand == "child") lines.RotationDegrees = -4;
		AddChild(Kit.At(Kit.Italic(l.Place, 17, color: new Color(Print.Ink, 0.86f), wrap: false), 12, 6, 180));
		foreach (var c in GetChildren().OfType<Control>()) c.MouseFilter = MouseFilterEnum.Ignore;
		if (_done || _open)
		{
			var stamp = Kit.Slip(Kit.Wood(_done ? T("ANSWERED") : T("OPENED"), 17, HorizontalAlignment.Center, wrap: false), 3, 5, Kit.White);
			stamp.RotationDegrees = -7;
			stamp.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(Kit.At(stamp, 150, 122, 128));
		}
	}

	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		var ink = Print.Ink;
		var fill = _done ? new Color("cdc9bf") : IsHovered() && !Disabled ? Kit.White : Print.Paper;
		// an opened one has its flap up, and the sheet showing
		if (_open)
		{
			DrawColoredPolygon(new[] { new Vector2(0, 2), new Vector2(w / 2, -34), new Vector2(w, 2) }, fill);
			DrawPolyline(new[] { new Vector2(0, 2), new Vector2(w / 2, -34), new Vector2(w, 2) }, ink, 2.5f, true);
			DrawRect(new Rect2(26, -12, w - 52, 16), Kit.White);
			DrawRect(new Rect2(26, -12, w - 52, 16), ink, false, 1.5f);
		}
		DrawRect(new Rect2(0, 0, w, h), fill);
		var edge = _l.Hand == "black" ? 9f : 2.5f;
		DrawRect(new Rect2(edge / 2, edge / 2, w - edge, h - edge), ink, false, edge);
		// two cents, and the postmaster's opinion of it
		var s = new Rect2(w - 62, 14, 46, 56);
		DrawRect(s, Kit.White);
		DrawRect(s, ink, false, 2);
		for (var y = s.Position.Y + 5; y < s.End.Y - 3; y += 4) DrawLine(new Vector2(s.Position.X + 5, y), new Vector2(s.End.X - 5, y), new Color(ink, 0.75f), 1.6f);
		DrawCircle(s.GetCenter() - new Vector2(0, 2), 12, Kit.White);
		DrawCircle(s.GetCenter() - new Vector2(0, 5), 5.5f, ink);
		DrawRect(new Rect2(s.GetCenter() + new Vector2(-6, 2), new Vector2(12, 6)), ink);
		var m = new Vector2(w - 88, 44);
		DrawArc(m, 25, 0, Mathf.Tau, 40, new Color(ink, 0.8f), 2f, true);
		DrawArc(m, 17, 0, Mathf.Tau, 32, new Color(ink, 0.6f), 1.2f, true);
		for (var i = -2; i <= 2; i++)
			DrawPolyline(Enumerable.Range(0, 9).Select(k => new Vector2(m.X + 25 + k * 8, m.Y + i * 8 + (k % 2 == 0 ? 2 : -2))).ToArray(), new Color(ink, 0.7f), 1.6f, true);
	}
}

/// <summary>A pigeonhole, with as much in it as the boy has dropped there.</summary>
public partial class Pigeonhole : Button
{
	private readonly int _count;
	private readonly float _full;
	private readonly bool _on;

	public Pigeonhole(int count, float full, bool on, Action pressed)
	{
		(_count, _full, _on) = (count, full, on);
		FocusMode = FocusModeEnum.All;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
		AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Green, 4, 0));
		Pressed += pressed;
	}

	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		DrawRect(new Rect2(0, 0, w, h), Print.Paper);
		DrawRect(new Rect2(6, 6, w - 12, h - 12), Print.Ink);
		// the grain of the crate
		for (var y = 14f; y < h - 8; y += 9) DrawLine(new Vector2(8, y), new Vector2(w - 8, y), new Color(Print.Paper, 0.10f), 1);
		var n = _count == 0 ? 0 : Math.Clamp((int)Math.Ceiling(_full * 22), 1, 22);
		for (var i = 0; i < n; i++)
		{
			var y = h - 12 - i * (h - 26) / 22f;
			var off = (i * 37 % 7) - 3;
			DrawRect(new Rect2(14 + off, y - 3.4f, w - 28, 3.4f), i % 5 == 2 ? new Color("cdc9bf") : Print.Paper);
		}
		if (_on) DrawRect(new Rect2(2, 2, w - 4, h - 4), Print.Green, false, 4);
	}
}

/// <summary>
/// 1887, at the table: the sack, tipped out; the rack that the letters are sorted by; the scales; and the
/// till. Eight letters are face up, and there is oil enough to open a few of them. All of the others are
/// answered by the rack.
/// </summary>
public partial class PostScreen : Control
{
	private enum Side { Sack, Rack, Scales, Till }

	private readonly YearMain _main;
	private readonly Control _body = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private Game G => _main.G;
	/// <summary>Where the proprietor was at the table, when he went off to the back room, and which hole he was at.</summary>
	private static int _month;
	private static Side _side;
	private static int _hole;
	/// <summary>A word that has been put up with nothing under it yet, or a letter with no word.</summary>
	private static readonly Dictionary<int, Hole> Half = new();

	public PostScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		if (_month != G.S.Month) { _month = G.S.Month; _side = Side.Sack; _hole = 0; Half.Clear(); }
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_body);
		Draw(null);
	}

	/// <summary>Forgets where he was, for a game that's begun again.</summary>
	public static void Forget() => _month = 0;

	private void To(Side side, string? focus = null) { _side = side; Sfx.Play("slip", -8f); Draw(focus); }

	private void Draw(string? focus)
	{
		Kit.Clear(_body);
		if (G.Letter != null) { Reading(); return; }
		var top = _main.TopLine("", dark: true);
		top.OffsetTop = 14; top.OffsetRight = -1050;
		_body.AddChild(top);
		var tabs = new (Side Side, string Name)[] { (Side.Sack, T("THE SACK")), (Side.Rack, T("THE RACK")), (Side.Scales, T("THE SCALES")), (Side.Till, T("THE TILL")) };
		var x = 246f;
		foreach (var (side, name) in tabs)
		{
			var on = side == _side;
			var b = Print.Button(name, 16, sound: "slug");
			b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, 2, 4));
			b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 3, 4));
			foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
			Dark(b);
			b.Pressed += () => To(side, "tab" + side);
			_body.AddChild(Kit.At(b, x, 13, 164, 38));
			if (focus == "tab" + side) YearMain.Start(b);
			x += 172;
		}
		_body.AddChild(Kit.At(Kit.Italic(G.When + Dot, 18, HorizontalAlignment.Right, Print.Paper, wrap: false), 936, 20, 320));
		var tab = focus?.StartsWith("tab") == true;
		switch (_side)
		{
			case Side.Sack: Sack(tab); break;
			case Side.Rack: Rack(focus, tab); break;
			case Side.Scales: Scales(focus, tab); break;
			default: _body.AddChild(new TillPage(_main, tab)); Foot(false); break;
		}
	}

	private static void Dark(Button b)
	{
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
		b.AddThemeStyleboxOverride("focus", ring);
	}

	/// <summary>The way on, along the foot, and what is still wanted before the post can go.</summary>
	private void Foot(bool start)
	{
		string want = "";
		if (!G.CanSend) want = G.S.Rest.Length == 0 ? T("Whoever hasn’t used one of your words goes in the last hole, and there’s nothing in it to send them.") : T("There’s a hole that sends powders, and there isn’t a powder weighed out.");
		_body.AddChild(Kit.At(Kit.Italic(want, 19, color: Print.Paper), 24, 736, 800));
		var on = Kit.Lever(_side == Side.Sack ? T("TO THE RACK ☞") : T("TO THE COPY DESK ☞"), 420, 60, () => { if (_side == Side.Sack) { To(Side.Rack); return; } if (G.ToDesk()) _main.Show(); }, 23);
		on.Disabled = _side != Side.Sack && !G.CanSend;
		on.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.6f));
		on.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.5f), 2, 8));
		_body.AddChild(Kit.At(on, 836, 726, 420, 60));
		if (start) YearMain.Start(on);
	}

	// ---------- the sack ----------

	private void Sack(bool tab)
	{
		var v = Kit.Column(2);
		v.AddChild(Kit.Roman(F($"{Game.Cap(Game.Count(G.Letters))} letters, and a quarter in each. These are the eight that landed face up."), 20, color: Print.Paper));
		_body.AddChild(Kit.At(v, 24, 62, 760));
		_body.AddChild(Kit.At(new Lamps(G.S.Lamp), 792, 60, 464, 30));
		var says = G.S.Lamp == 0 ? T("There’s no more oil until the next sack.") : F($"There’s oil for {Game.Count(G.S.Lamp)} more evenings. One to read a letter, and one to answer it.");
		if (G.S.Lamp == 1) says = T("There’s oil for one more evening. One to read a letter, and one to answer it.");
		_body.AddChild(Kit.At(Kit.Italic(says, 18, HorizontalAlignment.Right, Print.Paper), 640, 92, 616));
		Control? first = null;
		for (var i = 0; i < G.S.Sack.Count; i++)
		{
			var l = G.C.LetterBy[G.S.Sack[i]];
			var x = 26 + i % 4 * 312f; var y = 152 + i / 4 * 292f;
			var e = new Envelope(G, l, () => { if (G.OpenLetter(l.Id)) { Sfx.Play("slip", -2f); _main.Save(); Draw(null); } });
			_body.AddChild(Kit.At(e, x, y, 292, 166));
			_body.AddChild(Kit.At(Kit.Italic(G.Fill(l.Outside), 17, color: new Color(Print.Paper, e.Disabled ? 0.72f : 1f)), x, y + 174, 292));
			if (!e.Disabled) first ??= e;
		}
		Foot(!tab && first == null);
		if (!tab && first != null) YearMain.Start(first);
	}

	/// <summary>A letter, open on the table, with the lamp on it.</summary>
	private void Reading()
	{
		var l = G.Letter!;
		var sheet = Kit.Column(14);
		sheet.AddChild(Kit.Italic(l.Place, 21, HorizontalAlignment.Right));
		var text = G.Fill(l.Text);
		var body = Print.Body(System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]", "[u]$1[/u]"), Wide(text) > 260 ? 25 : 28, justify: false);
		sheet.AddChild(body);
		sheet.AddChild(Kit.Italic(G.Fill(l.Signed), 25, HorizontalAlignment.Right));
		if (l.Shown().Any())
		{
			sheet.AddChild(Print.Rule(1.4f, 0));
			sheet.AddChild(Kit.Italic(F($"A sorter would stop at: {string.Join(T(", "), l.Shown())}."), 18));
		}
		var paper = Kit.Slip(sheet, l.Hand == "black" ? 14 : 2, 34, Kit.White);
		paper.RotationDegrees = -0.7f;
		_body.AddChild(Kit.At(paper, 40, 62, 700));
		_body.AddChild(Kit.At(new Lamps(G.S.Lamp), 792, 30, 464, 30));
		var may = G.CanWrite ? G.Answers().ToList() : new();
		var v = Kit.Column(10);
		v.AddChild(Kit.Wood(G.CanWrite ? T("What do you write?") : T("The lamp’s gone out"), 28, color: Print.Paper));
		v.AddChild(Kit.Italic(G.CanWrite ? T("It would take the evening.") : T("There’s no oil left to answer it by."), 20, color: Print.Paper));
		_body.AddChild(Kit.At(v, 792, 78, 464));
		var y = 166f;
		Button? first = null;
		foreach (var c in may)
		{
			var id = c.Id;
			var b = Kit.Choice(G.Fill(c.Label), G.Fill(c.Note), 464, 122, () => Write(id), titleSize: 20);
			_body.AddChild(Kit.At(b, 792, y, 464, 122));
			first ??= b;
			y += 134;
		}
		var h = G.S.Rest.Length > 0 || G.Order().Any(o => o.Word.Length > 0 && l.Words().Contains(o.Word)) ? G.Falls(l) : null;
		var goes = h == null || h.Answer.Length == 0 ? T("It’ll go wherever the rack sends it, like the others. There’s nothing on the rack yet.")
			: h.Word.Length == 0 ? F($"It’ll go in the last hole, with whatever’s left over. As the rack stands, that’s: {G.Printed1(h.Answer).Label}.")
			: F($"It’ll drop in {T(h.Word)}, with the others. As the rack stands, that’s: {G.Printed1(h.Answer).Label}.");
		var back = Kit.Choice(T("Lay it back with the rest"), goes, 464, 122, () => { G.AnswerLetter(""); _main.Save(); Sfx.Play("slip", -6f); Draw(null); }, titleSize: 20);
		_body.AddChild(Kit.At(back, 792, Math.Max(y + 14, 600), 464, 122));
		YearMain.Start(first ?? back);
	}

	private void Write(string id)
	{
		if (!G.AnswerLetter(id)) return;
		_main.Save();
		Sfx.Play("ticket", -8f);
		Kit.Clear(_body);
		_body.AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var v = Kit.Column(16);
		v.AddChild(Kit.Roman(G.Reply ?? "", 27));
		if (G.Taken is { } line) v.AddChild(Kit.Italic(F($"You copy a line out of it. It would look well in print: “{G.LineText(line)}”"), 21));
		_body.AddChild(Kit.Figure("wc_postman", 590, new Vector2(236, 776)));
		_body.AddChild(Kit.At(Kit.Slip(v, 3, 30, Kit.White), 460, 210, 740));
		var on = Kit.Lever(T("PUT IT IN THE POST ☞"), 420, 76, () => Draw(null), 25);
		_body.AddChild(Kit.At(on, 780, 690, 420, 76));
		YearMain.Start(on);
	}

	// ---------- the rack ----------

	private Hole At(int i) => Half.TryGetValue(i, out var h) ? h : G.HoleAt(i);

	private void Put(int i, string word, string answer, string focus)
	{
		var rest = i == G.S.Holes;
		Half.Remove(i);
		if (rest || word.Length > 0 == answer.Length > 0)
		{
			// a word is only over one hole
			foreach (var k in Half.Where(h => h.Value.Word == word && word.Length > 0).Select(h => h.Key).ToList()) Half.Remove(k);
			if (G.SetHole(i, word, answer)) _main.Save();
		}
		else
		{
			if (G.HoleAt(i).Word.Length > 0 && G.SetHole(i, "", "")) _main.Save();
			Half[i] = new Hole(word, answer);
		}
		Draw(focus);
	}

	private void Swap(int a, int b, string focus)
	{
		var (x, y) = (At(a), At(b));
		Half.Remove(a); Half.Remove(b);
		G.SetHole(a, "", ""); G.SetHole(b, "", "");
		void Lay(int i, Hole h) { if (h.Word.Length > 0 && h.Answer.Length > 0) G.SetHole(i, h.Word, h.Answer); else if (h.Word.Length + h.Answer.Length > 0) Half[i] = h; }
		Lay(a, y); Lay(b, x);
		_hole = b;
		_main.Save();
		Draw(focus);
	}

	private void Rack(string? focus, bool tab)
	{
		_hole = Math.Clamp(_hole, 0, G.S.Holes);
		var n = G.S.Holes + 1;
		var gap = n > 6 ? 8f : 12f;
		var w = Math.Min(230f, (1232 - gap * (n - 1)) / n);
		var left = 24 + (1232 - (w * n + gap * (n - 1))) / 2;
		// how many each would catch, going by the words, with whatever has only been half put up left out
		var order = G.Order();
		var caught = G.Catch(order, G.S.Heap);
		var total = Math.Max(1.0, G.Letters);
		Control? grab = null;
		for (var i = 0; i < n; i++)
		{
			var k = i;
			var h = At(i);
			var rest = i == n - 1;
			var on = i == _hole;
			var x = left + i * (w + gap);
			var at = rest ? order.Count - 1 : Half.ContainsKey(i) ? -1 : order.FindIndex(o => o.Word.Length > 0 && o.Word == h.Word);
			var count = at < 0 ? 0 : (int)Math.Round(caught[at]);
			var word = rest ? T("THE REST") : h.Word.Length == 0 ? "—" : T(h.Word);
			var plate = Kit.Slip(Kit.Wood(word, w < 150 && word.Length > 7 ? 15 : 20, HorizontalAlignment.Center, wrap: false), on ? 5 : 2, 6, on ? Kit.White : Print.Paper);
			_body.AddChild(Kit.At(plate, x, 62, w, 40));
			var hole = new Pigeonhole(count, (float)(count / total), on, () => { _hole = k; Sfx.Play("slug", -10f); Draw("hole" + k); });
			hole.SetMeta("card", $"{word} | {(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label : "")} | {count}");
			_body.AddChild(Kit.At(hole, x, 106, w, 116));
			if (focus == "hole" + k) grab = hole;
			if (count > 0)
			{
				var tag = Kit.Slip(Kit.Wood(count.ToString("#,0"), 16, HorizontalAlignment.Center, wrap: false), 2, 3, Print.Paper);
				tag.MouseFilter = MouseFilterEnum.Ignore;
				_body.AddChild(Kit.At(tag, x + w / 2 - 34, 112, 68, 26));
			}
			var under = Kit.Column(2);
			under.AddChild(Kit.Roman(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label + Dot : T("Nothing to send."), 17, HorizontalAlignment.Center, Print.Paper));
			// what the word did last quarter
			if (G.LastSort is { } last && (rest ? last.Holes[^1] : last.Holes.FirstOrDefault(c => c.Word.Length > 0 && c.Word == h.Word)) is { } was)
				under.AddChild(Kit.Italic(was.Dead == 0 ? F($"Last time, {was.Count:#,0}.") : F($"Last time, {was.Count:#,0}. Sent back, {was.Dead:#,0}."), 17, HorizontalAlignment.Center, Print.Paper));
			_body.AddChild(Kit.At(under, x, 228, w));
		}
		_body.AddChild(Kit.At(Print.Rule(2f, 0, color: Print.Paper), 24, 358, 1232));

		// the hole in hand
		var it = At(_hole);
		var isRest = _hole == n - 1;
		var side = Kit.Column(8);
		side.AddChild(Kit.Wood(isRest ? T("The last hole") : F($"Hole {_hole + 1}. The word"), 20, color: Print.Paper));
		if (isRest) side.AddChild(Kit.Italic(T("It hasn’t a word. It’s for whoever didn’t use one of yours."), 19, color: Print.Paper));
		else
		{
			var words = new GridContainer { Columns = 3 };
			words.AddThemeConstantOverride("h_separation", 6);
			words.AddThemeConstantOverride("v_separation", 6);
			Button Chip(string text, bool on, Action pressed, string key)
			{
				var b = Print.Button(text, 15, sound: "slug");
				b.CustomMinimumSize = new Vector2(98, 34);
				b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, on ? 2 : 1, 3));
				b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 2, 3));
				foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
				Dark(b);
				b.Pressed += pressed;
				words.AddChild(b);
				if (focus == key) grab = b;
				return b;
			}
			foreach (var word in G.S.Words)
			{
				var w0 = word;
				Chip(T(word), word == it.Word, () => Put(_hole, w0 == it.Word ? "" : w0, it.Answer, "word" + w0), "word" + w0);
			}
			side.AddChild(words);
			var move = Kit.Row(6);
			void Mover(string text, int to, string key)
			{
				var b = Print.Button(text, 14, sound: "slug");
				b.CustomMinimumSize = new Vector2(150, 34);
				b.Disabled = to < 0 || to >= G.S.Holes;
				Dark(b);
				b.Pressed += () => Swap(_hole, to, key);
				move.AddChild(b);
				if (focus == key && !b.Disabled) grab = b;
			}
			Mover(T("☜ LOOK SOONER"), _hole - 1, "sooner");
			Mover(T("LOOK LATER ☞"), _hole + 1, "later");
			side.AddChild(move);
			side.AddChild(Kit.Italic(T("A letter goes in the first hole that it has the word for, from the left."), 17, color: Print.Paper));
		}
		_body.AddChild(Kit.At(side, 24, 370, 312));

		var list = Kit.Column(5);
		list.AddChild(Kit.Wood(T("What they’re sent"), 20, color: Print.Paper));
		foreach (var a in G.Printed)
		{
			var id = a.Id;
			var on = id == it.Answer;
			var b = Print.Button((on ? "☞ " : "") + a.Label, 16, sound: "slug");
			b.Alignment = HorizontalAlignment.Left;
			b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			b.CustomMinimumSize = new Vector2(372, 34);
			b.AddThemeFontOverride("font", Print.Fell);
			b.AddThemeFontSizeOverride("font_size", 19);
			b.AddThemeStyleboxOverride("normal", Print.Box(on ? Kit.White : Print.Paper, Print.Ink, on ? 3 : 1, 4));
			b.AddThemeStyleboxOverride("disabled", Print.Box(Print.Paper, Print.Ink, 1, 4));
			Dark(b);
			b.Disabled = G.Grains == 0 && a.Sends is "powder" or "leave" && G.Grains == 0;
			b.Pressed += () => Put(_hole, it.Word, id, "answer" + id);
			list.AddChild(b);
			if (focus == "answer" + id) grab = b;
		}
		_body.AddChild(Kit.At(list, 352, 370, 380));

		var show = Kit.Column(9);
		if (it.Answer.Length == 0) show.AddChild(Kit.Italic(it.Word.Length == 0 && !isRest ? T("Put up a word, and then say what they’re to be sent. They’ll all have the same.") : T("Nothing’s been put in here to send them."), 21));
		else
		{
			var a = G.Printed1(it.Answer);
			show.AddChild(Kit.Roman(G.Printing(a, isRest ? "" : T(it.Word)), 21));
			show.AddChild(Kit.Roman("—" + G.Fill(T("Dr. {dr}")), 20, HorizontalAlignment.Right));
			show.AddChild(Print.Rule(1.4f, 0));
			var clears = G.Clears(a);
			show.AddChild(Kit.Italic(G.Fill(a.Aside) + Space + (clears >= 0 ? F($"It clears {clears}c. on each.") : F($"It loses {-clears}c. on each.")), 18));
		}
		_body.AddChild(Kit.At(Kit.Slip(show, 3, 18, Kit.White), 748, 372, 508));
		if (G.LastSort is { } sort && sort.Holes.Sum(h => h.Dead) is > 0 and var dead)
		{
			var b = Print.Button(F($"SENT BACK BY THE POSTMASTERS: {dead:#,0} ☞"), 17);
			Dark(b);
			b.Pressed += () => _main.ShowCard(new ReturnedCard(_main, sort));
			_body.AddChild(Kit.At(b, 748, 668, 508, 42));
		}
		Foot(false);
		if (!tab && (grab ?? _body.GetChildren().OfType<Pigeonhole>().ElementAtOrDefault(_hole)) is { } start) YearMain.Start(start);
	}

	// ---------- the scales ----------

	private void Scales(string? focus, bool tab)
	{
		_body.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 64, 1232, 644));
		var pic = Kit.Picture("wc_scales", 400);
		_body.AddChild(Kit.At(pic, 40, 90, 400, 400));
		var C = HorizontalAlignment.Center;
		Control? grab = null;
		if (G.S.Flags.Contains("white"))
		{
			var g = Math.Max(0, G.Grains);
			_body.AddChild(Kit.At(Kit.Wood(T("The white powder"), 28, C), 440, 84, 380));
			_body.AddChild(Kit.At(Kit.Italic(T("Out of coal tar. It stops a headache in ten minutes. They haven’t looked at what else it stops."), 20, C), 460, 128, 340));
			_body.AddChild(Kit.At(Kit.Wood(g.ToString(), 110, C, wrap: false), 540, 214, 180));
			_body.AddChild(Kit.At(Kit.Italic(g == 1 ? T("grain in each paper") : T("grains in each paper"), 22, C), 460, 356, 340));
			void Step(string text, int by, float x, string key)
			{
				var b = Print.Button(text, 40, sound: "tick");
				b.Disabled = g + by < 1 || g + by > Drugs.Paper;
				b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
				b.Pressed += () => { if (G.Mix("powder", new Dictionary<string, int> { ["white"] = g + by })) { _main.Save(); Draw(key); } };
				_body.AddChild(Kit.At(b, x, 246, 70, 70));
				if (focus == key && !b.Disabled || grab == null && !b.Disabled) grab = b;
			}
			Step("−", -1, 456, "less");
			Step("+", 1, 734, "more");
			var v = Kit.Column(14);
			v.AddChild(Kit.Wood(T("What it will do"), 24));
			var (head, heart, daily) = Game.DoesPowder(g);
			foreach (var (who, says) in new[] { (T("Somebody with a headache"), head), (T("Somebody with a weak heart"), heart), (T("Somebody who takes them every day"), daily) })
			{
				v.AddChild(Kit.Wood(who, 18));
				v.AddChild(Kit.Roman(says, 22));
			}
			_body.AddChild(Kit.At(Kit.Slip(v, 3, 20, Kit.White), 840, 84, 396));
		}
		else
		{
			var v = Kit.Column(14);
			v.AddChild(Kit.Wood(T("There’s nothing on the scales"), 28));
			v.AddChild(Kit.Roman(T("You’ve no white powder. You said no to it. Whoever has a headache will have to have the drops, or a kind word, or their quarter back."), 23));
			_body.AddChild(Kit.At(v, 480, 130, 640));
		}
		// what the drops are made of
		var d = G.Drops;
		var w = Kit.Column(6);
		w.AddChild(Kit.Wood(T("The drops"), 22));
		w.AddChild(Kit.Roman(F($"They’re the {G.Short(d)}, boiled down. A grown man: {Game.Does(d).Man} An infant: {Game.Does(d).Infant}"), 20));
		_body.AddChild(Kit.At(w, 60, 520, 760));
		var bx = 60f;
		foreach (var r in G.S.Remedies.Where(r => !r.Powder))
		{
			var id = r.Id;
			var b = Print.Button(F($"MIX THE {G.Short(r).ToUpperInvariant()}"), 16);
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			b.Pressed += () => _main.ShowBackRoom(id);
			_body.AddChild(Kit.At(b, bx, 640, 230, 44));
			grab ??= b;
			bx += 242;
		}
		Foot(false);
		if (!tab && grab != null) YearMain.Start(grab);
	}
}

/// <summary>The oil that's left, an evening to a lamp.</summary>
public partial class Lamps : Control
{
	private readonly int _n;
	public Lamps(int n) { _n = n; MouseFilter = MouseFilterEnum.Ignore; }
	public override void _Draw()
	{
		for (var i = 0; i < Math.Max(6, _n); i++)
		{
			var x = Size.X - 16 - i * 27;
			var lit = i < _n;
			var ink = new Color(Print.Paper, lit ? 1f : 0.32f);
			DrawRect(new Rect2(x - 7, 20, 14, 6), ink);
			DrawRect(new Rect2(x - 4, 15, 8, 5), ink);
			DrawArc(new Vector2(x, 9), 6.5f, 0, Mathf.Tau, 20, ink, 1.8f, true);
			if (lit) DrawColoredPolygon(new[] { new Vector2(x - 3, 11), new Vector2(x, 3), new Vector2(x + 3, 11), new Vector2(x, 14) }, Print.Paper);
		}
	}
}

/// <summary>The envelopes that came back: one from each hole, opened, and what it had said.</summary>
public partial class ReturnedCard : Control
{
	public ReturnedCard(YearMain main, Sorting sort)
	{
		var g = main.G;
		var v = Kit.Column(12);
		v.AddChild(Kit.Wood(T("RETURNED TO SENDER"), 30, HorizontalAlignment.Center));
		v.AddChild(Kit.Italic(T("The postmaster has written the one word on each of them. You open the top one out of each hole."), 20, HorizontalAlignment.Center));
		v.AddChild(Print.Rule(2f, 0));
		var list = Kit.Column(14);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		foreach (var h in sort.Holes.Where(h => h.Dead > 0))
		{
			list.AddChild(Kit.Wood(F($"{(h.Word.Length == 0 ? T("THE REST") : T(h.Word))}. Sent back, {h.Dead:#,0}, of {h.Count:#,0}."), 19));
			list.AddChild(Kit.Italic(F($"They’d had: {g.Printed1(h.Answer).Label}."), 18));
			list.AddChild(Kit.Roman(g.Returned(h), 23));
		}
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(860, 440) };
		sc.AddChild(list);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
		var shut = Kit.Lever(T("PUT THEM AWAY ☞"), 380, 56, main.CloseCard, 21);
		shut.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		shut.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		v.AddChild(shut);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 28, Kit.White));
		AddChild(c);
		Sfx.After(0.3f, "knell", -8f);
		YearMain.Start(shut);
	}
}

/// <summary>What the money is for, in 1887: the note, the goal, whatever is still sent to the ward, and what could be bought.</summary>
public partial class TillPage : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;
	public TillPage(YearMain main, bool tab) { _main = main; AnchorRight = 1; AnchorBottom = 1; MouseFilter = MouseFilterEnum.Ignore; Draw(tab ? "" : null); }

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));

	private void Draw(string? focus)
	{
		Kit.Clear(this);
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 64, 1232, 644));
		Control? grab = null;
		var v = Kit.Column(10);
		v.AddChild(Kit.Wood(F($"In the till, {Game.Money(G.S.Cash)}"), 26));
		v.AddChild(Kit.Roman(F($"Rent and wages, {Game.Money(G.S.Rent * G.Step)}, go out before the quarter does. The notice is paid for on top."), 20));
		void Pay(string key, string title, int most, Action<int> pay)
		{
			v.AddChild(Kit.Wood(title, 18));
			var row = Kit.Row(8);
			foreach (var c in new[] { 1000, 5000, 10000, most }.Where(c => c <= most && c > 0).Distinct())
			{
				var b = Print.Button(c == most ? F($"ALL {Game.Money(c)}") : Game.Money(c), 16);
				b.CustomMinimumSize = new Vector2(124, 40);
				Ring(b);
				b.Pressed += () => { pay(c); Sfx.Play("coin", -8f); _main.Save(); Draw(key); };
				row.AddChild(b);
				if (focus == key) grab = b;
			}
			if (row.GetChildCount() > 0) v.AddChild(row); else v.AddChild(Kit.Italic(T("There’s nothing to do it with."), 18));
		}
		if (G.S.Debt > 0) Pay("settle", F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}. Pay him:"), Math.Min(G.S.Cash, G.S.Debt), c => G.Settle(c));
		if (G.Goal != null)
		{
			var what = G.GoalName;
			if (G.GoalDone) v.AddChild(Kit.Wood(F($"Paid for: {what}."), 18));
			else if (G.S.Debt == 0) Pay("putby", F($"For {what}: {Game.Money(G.S.PutBy)} put by, of {Game.Money(G.GoalCost)}. Put by:"), Math.Min(G.S.Cash, G.GoalCost - G.S.PutBy), c => G.PutBy(c));
		}
		v.AddChild(Print.Rule(2f, 0));
		var doors = G.Doors.Where(d => G.D(d.Id).Remedy != null).ToList();
		v.AddChild(Kit.Wood(T("The round"), 20));
		if (doors.Count == 0) v.AddChild(Kit.Italic(T("Nothing goes out to the ward any more. The barrow’s got a hen in it."), 19));
		foreach (var d in doors)
		{
			var id = d.Id;
			var row = Kit.Row(10);
			var t = Kit.Roman(F($"{d.Name}: {Game.Count(G.D(id).Dozens)} dozen a month of the {G.Short(G.Remedy(G.D(id).Remedy!)!)}."), 19);
			t.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			row.AddChild(t);
			var stop = Print.Button(T("STOP IT"), 14);
			stop.CustomMinimumSize = new Vector2(96, 34);
			Ring(stop);
			stop.Pressed += () => { if (G.Send(id, null)) { _main.Save(); Draw("tab"); } };
			row.AddChild(stop);
			v.AddChild(row);
		}
		var lsc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		lsc.AddChild(v);
		Print.InkScrollbar(lsc);
		AddChild(Kit.At(lsc, 48, 84, 540, 604));
		var r = Kit.Column(8);
		r.AddChild(Kit.Wood(T("What the shop could buy"), 24));
		AddChild(Kit.At(r, 624, 84, 600));
		var list = Kit.Column(9);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		foreach (var b in G.Buys.OrderBy(b => b.Cost > G.S.Cash))
		{
			var bid = b.Id;
			var c = Kit.Choice(b.Label, (b.Cost > 0 ? Game.Money(b.Cost) + Dot + Space : "") + G.Fill(b.Note), 584, LargePrint.Level > 0 ? 112 : 94, () => { if (G.Buy(bid)) { Sfx.Play("coin", -4f); _main.Save(); Draw("bought"); } }, titleSize: 19);
			Ring(c);
			c.Disabled = b.Cost > G.S.Cash;
			if (c.Disabled) c.Modulate = new Color(1, 1, 1, 0.62f);
			list.AddChild(c);
			if (focus == null && !c.Disabled) grab ??= c;
		}
		if (!G.Buys.Any()) list.AddChild(Kit.Italic(T("Nothing more that anybody is selling."), 20));
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		sc.AddChild(list);
		Print.InkScrollbar(sc);
		AddChild(Kit.At(sc, 624, 128, 606, 566));
		if (grab != null) YearMain.Start(grab);
	}
}
