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
	private float _count, _of;
	private readonly bool _on;
	private readonly Label _tag;
	private readonly PanelContainer _slip;
	private double _jolt = 9;
	/// <summary>The mark of whoever'd be hurt by what's sent from here, if anybody would: the same as is on the answer.</summary>
	public string Hurts { get; init; } = "";

	/// <summary>How many are in it, as they come and go.</summary>
	public float Count { get => _count; set { _count = value; var n = (int)MathF.Round(value); _tag.Text = n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); _slip.Visible = n > 0; QueueRedraw(); } }
	/// <summary>One more has dropped in.</summary>
	public void Jolt() { _jolt = 0; QueueRedraw(); }
	public override void _Process(double delta) { if (_jolt > 0.2) return; _jolt += delta; QueueRedraw(); }

	/// <param name="of">Out of how many: a hole with all of them in it is full.</param>
	public Pigeonhole(int count, float of, bool on, Action pressed)
	{
		(_of, _on) = (of, on);
		_tag = Kit.Wood("", 16, HorizontalAlignment.Center, wrap: false);
		_slip = Kit.Slip(_tag, 2, 3, Print.Paper);
		_slip.MouseFilter = _tag.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(_slip);
		void Place() { _slip.Size = new Vector2(68, 26); _slip.Position = new Vector2(Size.X / 2 - 34, 6); }
		Resized += Place;
		Ready += Place;
		_slip.CustomMinimumSize = new Vector2(68, 26);
		Count = count;
		FocusMode = FocusModeEnum.All;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 5, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 7;
		AddThemeStyleboxOverride("focus", ring);
		Pressed += pressed;
	}

	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		DrawRect(new Rect2(0, 0, w, h), Print.Paper);
		DrawRect(new Rect2(6, 6, w - 12, h - 12), Print.Ink);
		// the grain of the crate
		for (var y = 14f; y < h - 8; y += 9) DrawLine(new Vector2(8, y), new Vector2(w - 8, y), new Color(Print.Paper, 0.10f), 1);
		var n = _count < 0.5f ? 0 : Math.Clamp((int)Math.Ceiling(_count / _of * 22), 1, 22);
		var give = _jolt < 0.16 ? 1.5f * MathF.Sin((float)_jolt / 0.16f * MathF.PI) : 0;
		for (var i = 0; i < n; i++)
		{
			var y = h - 12 - i * (h - 26) / 22f + (i == n - 1 ? -give * 2 : give);
			var off = (i * 37 % 7) - 3;
			DrawRect(new Rect2(14 + off, y - 3.4f, w - 28, 3.4f), i % 5 == 2 ? new Color("cdc9bf") : Print.Paper);
		}
		if (_on) DrawRect(new Rect2(-5, -5, w + 10, h + 10), Print.Paper, false, 3);
		if (Hurts.Length > 0) { DrawRect(new Rect2(10, 6, 26, 26), Print.Paper); DrawRect(new Rect2(11.5f, 7.5f, 23, 23), Print.Ink); Year1885.Icon.Draw(this, Hurts, new Vector2(15, 11), 16, Kit.White, Print.Ink); }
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

	/// <summary>How many there were in each before whatever's just been done; null if nobody has looked yet.</summary>
	private List<int>? _held;

	/// <summary>
	/// The letters go where the words send them: out of the holes that have lost some, and into the ones that have got some. Each in the air is so
	/// many of them. The counts run with them; nothing waits for it.
	/// </summary>
	private void Sorted(List<Pigeonhole> holes, List<int> now)
	{
		var was = _held;
		_held = now;
		_sorter?.Has(holes);
		if (holes.Count == 0 || Motion.Now != Motion.Level.All) return;
		// (a hole that's been bought since is a rack that hasn't been looked at)
		if (was != null && was.Count != now.Count) was = null;
		var from = was ?? now.Select(_ => 0).ToList();
		var out_ = new List<int>(); var in_ = new List<int>();
		var moved = now.Zip(from, (a, b) => Math.Max(0, a - b)).Sum();
		if (moved == 0) return;
		var each = Math.Max(1, (int)Math.Ceiling(moved / 34.0));
		for (var i = 0; i < now.Count; i++)
		{
			for (var k = 0; k < now[i] - from[i]; k += each) in_.Add(i);
			if (was != null) for (var k = 0; k < from[i] - now[i]; k += each) out_.Add(i);
		}
		var c = Cues.On(_body);
		c.Idle = true;
		var rng = new Random(now.Sum() * 31 + _hole);
		in_ = in_.OrderBy(_ => rng.Next()).ToList();
		Vector2 Of(int i) => holes[i].Position + new Vector2(holes[i].Size.X * (0.3f + 0.4f * (float)rng.NextDouble()), 60 + rng.Next(30));
		for (var i = 0; i < in_.Count; i++)
		{
			var to = in_[i];
			var start = out_.Count > 0 ? Of(out_[i % out_.Count]) : new Vector2(rng.Next(-40, 200), 640 + rng.Next(80));
			_air.Send(start, Of(to), 0.012f * i, 0.3f + 0.06f * (float)rng.NextDouble(), 40 + rng.Next(60), rng.Next(-260, 260), new Vector2(46, 29), i % 2 == 0, () => { if (IsInstanceValid(holes[to])) holes[to].Jolt(); });
		}
		var takes = 0.012f * in_.Count + 0.36f;
		for (var i = 0; i < holes.Count; i++) { var k = i; holes[k].Count = from[k]; c.Over(0.05f, takes, f => { if (IsInstanceValid(holes[k])) holes[k].Count = Mathf.Lerp(from[k], now[k], f); }, Ease.Both); }
		for (var i = 0; i < Math.Min(4, 1 + in_.Count / 8); i++) c.Sound(0.16f + 0.08f * i, "pigeonhole", -2, 0.94f + 0.06f * i);
		c.Go();
	}

	/// <summary>Who's hurt by it, if anybody is, in a few words, and in black, whether or not it's known how many of them there are.</summary>
	private static Chip? Kills(IEnumerable<Chip> chips) => chips.FirstOrDefault(c => c.Icon is "grave" or "query") is { } c ? c.Icon == "grave" ? c : c with { Text = T("some of these will have a weak heart"), Look = ChipLook.Hurts } : null;

	/// <summary>Whoever's at the rack goes on with it, whether or not anybody's looking.</summary>
	private Sorter? _sorter;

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
		// (there's always somebody at the end of it)
		const float hers = 150, foot = 368;
		var w = Math.Min(230f, (1256 - hers - gap * (n - 1)) / n);
		var left = hers + (1256 - hers - (w * n + gap * (n - 1))) / 2;
		// how many each would catch, going by the words, with whatever has only been half put up left out
		var order = G.Order();
		var (drop, read) = G.Drop(order);
		var total = Math.Max(1.0, G.Letters);
		Control? grab = null;
		var lucia = G.S.Flags.Contains("lucia_bench") && G.P("lucia").Alive;
		_body.AddChild(Kit.At(_sorter = new Sorter(lucia ? "wc_girl" : "wc_boy", lucia ? 262 : 290, left - 8, foot - 98, _air), 0, 98, left - 8, foot - 98));
		var told = false;
		var holes = new List<Pigeonhole>();
		var now = new List<int>();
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
			_body.AddChild(Kit.At(plate, x, 100, w, 36));
			var hole = new Pigeonhole(count, (float)total, on, () => { _hole = k; Sfx.Play("card"); Draw("hole" + k); }) { Hurts = h.Answer.Length > 0 && count > 0 && Kills(G.HoleFor(i, rest ? "" : h.Word, h.Answer).Chips) is { } kills ? kills.Icon : "" };
			holes.Add(hole); now.Add(count);
			hole.SetMeta("card", $"{word} | {(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label : "")} | {count}");
			_body.AddChild(Kit.At(hole, x, 139, w, 100));
			if (focus == "hole" + k) grab = hole;
			var under = Kit.Column(2);
			under.AddChild(OnBlack(Kit.Roman(h.Answer.Length > 0 ? G.Printed1(h.Answer).Label + Dot : T("Nothing to send."), 17, HorizontalAlignment.Center, Print.Paper)));
			// what the word did last quarter
			if (G.LastSort is { } last && (rest ? last.Holes[^1] : last.Holes.FirstOrDefault(c => c.Word.Length > 0 && c.Word == h.Word)) is { } was)
				under.AddChild(OnBlack(Kit.Italic(was.Dead == 0 ? F($"Last time, {was.Count:#,0}.") : F($"Last time, {was.Count:#,0}. Sent back, {was.Dead:#,0}."), 17, HorizontalAlignment.Center, Print.Paper)));
			// (what "sent back" is, in the postmasters' own words: it's said once)
			if (!told && G.LastSort is { } back && (rest ? back.Holes[^1] : back.Holes.FirstOrDefault(c => c.Word.Length > 0 && c.Word == h.Word)) is { Dead: > 0 })
			{
				told = true;
				under.AddChild(OnBlack(Kit.Italic(T("marked Deceased"), 17, HorizontalAlignment.Center, Print.Paper)));
			}
			_body.AddChild(Kit.At(under, x, 244, w));
		}
		_body.AddChild(Kit.At(Print.Rule(2f, 0, color: Print.Paper), 24, foot, 1232));
		Sorted(holes, now);

		// the hole in hand
		var it = At(_hole);
		var isRest = _hole == n - 1;
		var side = Kit.Column(8);
		side.AddChild(OnBlack(Kit.Wood(isRest ? T("The last hole") : F($"Hole {_hole + 1}. The word"), 20, color: Print.Paper)));
		if (isRest) side.AddChild(OnBlack(Kit.Italic(T("It hasn’t a word. It’s for whoever didn’t use one of yours."), 19, color: Print.Paper)));
		else
		{
			var words = new GridContainer { Columns = 3 };
			words.AddThemeConstantOverride("h_separation", 6);
			words.AddThemeConstantOverride("v_separation", 6);
			Button Chip(string text, bool on, Action pressed, string key)
			{
				var b = Print.Button(text, 15, sound: "pigeonhole");
				b.CustomMinimumSize = new Vector2(96, 34);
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
				b.CustomMinimumSize = new Vector2(147, 34);
				b.Disabled = to < 0 || to >= G.S.Holes;
				Dark(b);
				b.Pressed += () => Swap(_hole, to, key);
				move.AddChild(b);
				if (focus == key && !b.Disabled) grab = b;
			}
			Mover(T("☜ LOOK SOONER"), _hole - 1, "sooner");
			Mover(T("LOOK LATER ☞"), _hole + 1, "later");
			side.AddChild(move);
			side.AddChild(OnBlack(Kit.Italic(T("A letter goes in the first hole that it has the word for, from the left."), 17, color: Print.Paper)));
		}
		_body.AddChild(Kit.At(side, 24, 376, 300));

		// what they could be sent: what it's called, how many of them would write again, and what it clears; and under that, always, whoever it hurts
		const float lx = 336, lw = 448;
		Label Head(string text, float x, float w, HorizontalAlignment way, bool wood = false)
		{
			var l = OnBlack(wood ? Kit.Wood(text, 20, way, Print.Paper, wrap: false) : Kit.Italic(text, 17, way, Print.Paper, wrap: false));
			_body.AddChild(Kit.At(l, x, wood ? 374 : 376, w, 24));
			return l;
		}
		Head(T("What they’re sent"), lx, Long(T("What they’re sent"), Print.Rye, 20), HorizontalAlignment.Left, true);
		foreach (var (text, end) in new[] { (T("write again"), lx + lw - 56), (T("each"), lx + lw - 8) }) { var wide = Long(text, Print.FellIt, LargePrint.Size(17)); Head(text, end - wide, wide, HorizontalAlignment.Left); }
		// what's printed on it, and what it does: of the one that's in the hole, or of whichever is pointed at
		var sheet = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_body.AddChild(Kit.At(sheet, 792, 376, 464));
		var sent = G.LastSort?.Holes.Sum(h => h.Dead) ?? 0;
		void Sheet(string answer)
		{
			Kit.Clear(sheet);
			var show = Kit.Column(8);
			if (answer.Length == 0) show.AddChild(Kit.Italic(it.Word.Length == 0 && !isRest ? T("Put up a word, and then say what they’re to be sent. They’ll all have the same.") : T("Nothing’s been put in here to send them."), 21));
			else
			{
				var a = G.Printed1(answer);
				var chips = G.HoleFor(_hole, isRest ? "" : it.Word, answer).Chips.Skip(1).Where(c => c.Icon != "back").ToList();
				// (what it does to them, before what it does for him)
				if (Kills(chips) is { } kills) { chips.RemoveAll(c => c.Text == kills.Text); chips.Insert(0, kills); }
				var does = new Tickets(chips, 434, 4);
				var (says, aside) = (G.Printing(a, isRest ? "" : T(it.Word)), G.Fill(a.Aside));
				// all of it's to be read, over whatever's under it
				var px = 21;
				float Tall(int px) => Kit.Lines(says, Print.Fell, px, 434) * (Print.Fell.GetHeight(px) - 2) + Kit.Lines(aside, Print.FellIt, 19, 434) * (Print.FellIt.GetHeight(19) - 2) + Print.Fell.GetHeight(20) + does.Size.Y + 26 + 32 + 4;
				while (px > 17 && Tall(px) > (sent > 0 ? 680 : 716) - 376) px--;
				show.AddChild(Kit.Roman(says, px));
				show.AddChild(Kit.Roman("—" + G.Fill(T("Dr. {dr}")), 20, HorizontalAlignment.Right));
				show.AddChild(Print.Rule(1.4f, 0));
				show.AddChild(Kit.Italic(aside, 19));
				show.AddChild(does);
			}
			// (one that isn't in it yet is only held up to the light)
			sheet.AddChild(Kit.At(Kit.Slip(show, 3, 13, answer == it.Answer ? Kit.White : Print.Paper), 0, 0, 464));
		}
		Sheet(it.Answer);
		var printed = G.Printed.ToList();
		var tells = printed.ToDictionary(a => a.Id, a => G.HoleFor(_hole, isRest ? "" : it.Word, a.Id).Chips);
		var hurts = tells.ToDictionary(t => t.Key, t => Kills(t.Value));
		// as roomy as there's room for: there are five to begin with, and there may be eight
		var (low, high, between) = (36f, 62f, 6f);
		var (some, all) = (hurts.Values.Count(h => h != null), printed.Count);
		float Down() => some * high + (all - some) * low + (all - 1) * between;
		while (Down() > 732 - 403 && low > 30) { low -= 1; high -= 1; between = Math.Max(3, between - 0.5f); }
		if (Down() > 732 - 403) high = 54;
		var at_ = 403f;
		foreach (var a in printed)
		{
			var id = a.Id;
			var on = id == it.Answer;
			var tall = hurts[id] != null ? high : low;
			var b = Print.Button("", 16, sound: "pigeonhole");
			b.SetMeta("card", (on ? "☞ " : "") + a.Label);
			b.AddThemeStyleboxOverride("normal", Print.Box(on ? Kit.White : Print.Paper, Print.Ink, on ? 3 : 1, 4));
			b.AddThemeStyleboxOverride("disabled", Print.Box(Print.Paper, Print.Ink, 1, 4));
			Dark(b);
			b.Disabled = G.Grains == 0 && a.Sends is "powder" or "leave" && G.Grains == 0;
			b.Pressed += () => Put(_hole, it.Word, id, "answer" + id);
			var ink = new Color(Print.Ink, b.Disabled ? 0.6f : 1);
			var line = hurts[id] != null ? (high - Tickets.High - 26) / 2 : (low - 26) / 2;
			var again = G.AgainFor(a) is { } n100 ? new Tickets(new[] { new Chip("envelope", F($"{n100} in 100"), ChipLook.Likely, "") }, 130) { MouseFilter = MouseFilterEnum.Ignore } : null;
			// (and no longer than there's room for, beside what's at the end of it)
			var words = (on ? "☞ " : "") + a.Label;
			var room = lw - 10 - 6 - (again != null ? 56 + again.Wide : 52);
			var px = 19;
			while (px > 14 && Long(words, Print.Fell, px) > room) px--;
			var name = Kit.Roman(words, px, color: ink, wrap: false);
			if (px < 19) Held(name, px);
			var clear = Kit.Wood(Game.Signed(G.Clears(a)), 15, HorizontalAlignment.Right, ink, wrap: false);
			foreach (var l in new Control[] { name, clear }) l.MouseFilter = MouseFilterEnum.Ignore;
			b.AddChild(Kit.At(name, 10, line, room, 26));
			b.AddChild(Kit.At(clear, lw - 58, line + 3, 50, 22));
			if (again != null) b.AddChild(Kit.At(again, lw - 56 - again.Wide, line, 130, Tickets.High));
			if (hurts[id] is { } who) b.AddChild(Kit.At(new Tickets(new[] { who }, lw - 16) { MouseFilter = MouseFilterEnum.Ignore }, 8, high - Tickets.High - Math.Max(1, line - 1), lw - 16, Tickets.High));
			KeyboardAid.Note(b, (b.Disabled ? T("There isn’t a powder weighed out.") + Space : "") + Tickets.Spoken(tells[id]));
			b.MouseEntered += () => Sheet(id);
			b.MouseExited += () => { if (IsInstanceValid(sheet) && sheet.IsInsideTree()) Sheet(it.Answer); };
			b.FocusEntered += () => Sheet(id);
			b.FocusExited += () => { if (IsInstanceValid(sheet) && sheet.IsInsideTree()) Sheet(it.Answer); };
			_body.AddChild(Kit.At(b, lx, at_, lw, tall));
			at_ += tall + between;
			if (focus == "answer" + id) grab = b;
		}

		if (G.LastSort is { } sort && sort.Holes.Sum(h => h.Dead) is > 0 and var dead)
		{
			var b = Print.Button(F($"SENT BACK BY THE POSTMASTERS: {dead:#,0} ☞"), 17);
			Dark(b);
			b.Pressed += () => _main.ShowCard(new ReturnedCard(_main, sort));
			_body.AddChild(Kit.At(b, 792, 686, 464, 34));
		}
		// what all of it comes to, with whatever has been put up as it stands
		Foot(false, (G.Grains == 0 ? T("There’s nothing in the box to send yet. That’s done at the scales.") + Space : "") + G.RackNow().Words + (read > 0 ? Space + F($"The girl who reads takes {Game.Count(read)} out of the sack first. Those aren’t in the holes.") : ""));
		_moth.About(_table.Flame, holes.Select(h => h.Position + new Vector2(h.Size.X - 26, -38)).Append(_table.Flame + new Vector2(16, -44)));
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
