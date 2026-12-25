using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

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

// the rack that the letters are sorted by
public partial class PostScreen
{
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
		var (drop, read) = G.Drop(order);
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
			var count = at < 0 ? 0 : drop.Sum(d => d.Holes[at]);
			var word = rest ? T("THE REST") : h.Word.Length == 0 ? "—" : T(h.Word);
			var plate = Kit.Slip(Kit.Wood(word, w < 150 && word.Length > 7 ? 15 : 20, HorizontalAlignment.Center, wrap: false), on ? 5 : 2, 6, on ? Kit.White : Print.Paper);
			_body.AddChild(Kit.At(plate, x, 102, w, 38));
			var hole = new Pigeonhole(count, (float)(count / total), on, () => { _hole = k; Sfx.Play("card"); Draw("hole" + k); });
			hole.SetMeta("card", $"{word} | {(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label : "")} | {count}");
			_body.AddChild(Kit.At(hole, x, 143, w, 112));
			if (focus == "hole" + k) grab = hole;
			if (count > 0)
			{
				var tag = Kit.Slip(Kit.Wood(count.ToString("#,0"), 16, HorizontalAlignment.Center, wrap: false), 2, 3, Print.Paper);
				tag.MouseFilter = MouseFilterEnum.Ignore;
				_body.AddChild(Kit.At(tag, x + w / 2 - 34, 149, 68, 26));
			}
			var under = Kit.Column(2);
			under.AddChild(Kit.Roman(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label + Dot : T("Nothing to send."), 17, HorizontalAlignment.Center, Print.Paper));
			// what the word did last quarter
			if (G.LastSort is { } last && (rest ? last.Holes[^1] : last.Holes.FirstOrDefault(c => c.Word.Length > 0 && c.Word == h.Word)) is { } was)
				under.AddChild(Kit.Italic(was.Dead == 0 ? F($"Last time, {was.Count:#,0}.") : F($"Last time, {was.Count:#,0}. Sent back, {was.Dead:#,0}."), 17, HorizontalAlignment.Center, Print.Paper));
			_body.AddChild(Kit.At(under, x, 260, w));
		}
		_body.AddChild(Kit.At(Print.Rule(2f, 0, color: Print.Paper), 24, 386, 1232));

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
				var b = Print.Button(text, 15, sound: "pigeonhole");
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
				var b = Print.Button(text, 14, sound: "pigeonhole");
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
		_body.AddChild(Kit.At(side, 24, 394, 312));

		var list = Kit.Column(5);
		list.AddChild(Kit.Wood(T("What they’re sent"), 20, color: Print.Paper));
		foreach (var a in G.Printed)
		{
			var id = a.Id;
			var on = id == it.Answer;
			var b = Print.Button((on ? "☞ " : "") + a.Label, 16, sound: "pigeonhole");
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
			var clear = Kit.Wood(Game.Signed(G.Clears(a)), 15, HorizontalAlignment.Right, wrap: false);
			clear.MouseFilter = MouseFilterEnum.Ignore;
			clear.SetAnchorsPreset(LayoutPreset.FullRect);
			clear.OffsetRight = -10;
			clear.VerticalAlignment = VerticalAlignment.Center;
			b.AddChild(clear);
			var would = G.HoleFor(_hole, isRest ? "" : it.Word, id).Chips;
			KeyboardAid.Note(b, Tickets.Spoken(would));
			list.AddChild(b);
			if (focus == "answer" + id) grab = b;
		}
		if (G.Grains == 0) list.AddChild(Kit.Italic(T("There’s nothing in the box to send yet. That’s done at the scales."), 17, color: Print.Paper));
		_body.AddChild(Kit.At(list, 352, 394, 380));

		var show = Kit.Column(9);
		if (it.Answer.Length == 0) show.AddChild(Kit.Italic(it.Word.Length == 0 && !isRest ? T("Put up a word, and then say what they’re to be sent. They’ll all have the same.") : T("Nothing’s been put in here to send them."), 21));
		else
		{
			var a = G.Printed1(it.Answer);
			show.AddChild(Kit.Roman(G.Printing(a, isRest ? "" : T(it.Word)), 21));
			show.AddChild(Kit.Roman("—" + G.Fill(T("Dr. {dr}")), 20, HorizontalAlignment.Right));
			show.AddChild(Print.Rule(1.4f, 0));
			show.AddChild(Kit.Italic(G.Fill(a.Aside), 19));
			show.AddChild(new Tickets(G.HoleFor(_hole, isRest ? "" : it.Word, it.Answer).Chips.Skip(1).Where(c => c.Icon != "back").ToList(), 472, 3));
		}
		_body.AddChild(Kit.At(Kit.Slip(show, 3, 16, Kit.White), 748, 396, 508));
		if (G.LastSort is { } sort && sort.Holes.Sum(h => h.Dead) is > 0 and var dead)
		{
			var b = Print.Button(F($"SENT BACK BY THE POSTMASTERS: {dead:#,0} ☞"), 17);
			Dark(b);
			b.Pressed += () => _main.ShowCard(new ReturnedCard(_main, sort));
			_body.AddChild(Kit.At(b, 748, 680, 508, 40));
		}
		Foot(false, read > 0 ? F($"The girl who reads takes {Game.Count(read)} out of the sack first. Those aren’t in the holes.") : "");
		if (!tab && (grab ?? _body.GetChildren().OfType<Pigeonhole>().ElementAtOrDefault(_hole)) is { } start) YearMain.Start(start);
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
			list.AddChild(Kit.Roman(g.Returned(sort, h), 23));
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
		Sfx.After(0.3f, "knell");
		YearMain.Start(shut);
	}
}
