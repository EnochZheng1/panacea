using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The counter: whoever is at it, saying what they came for, and what the proprietor can do about it, on cards. The shop itself, and
/// everybody in it, is behind this (<see cref="Shop"/>), and stays there from one caller to the next. The rules always run first; what's seen
/// to happen has happened already, and any key or click puts it at its end.
/// </summary>
public partial class CounterScreen : Control
{
	private readonly YearMain _main;
	private readonly StageSet _set;
	private readonly Control _words = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _bench = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _over = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Prompter _prompter;
	private Control? _band;
	private Talk? _talk;
	private bool _out;

	private Game G => _main.G;
	private Shop? Shop => _set as Shop;

	public CounterScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		_set = Out is { } door ? Premises.For(main, door) : Year1885.Shop.For(main);
		Shop?.Dress(G);
		Shop?.Hang(Board);
		AddChild(_words);
		AddChild(_bench);
		AddChild(_over);
		_prompter = new Prompter { Away = () => _main.HasCard, Digit = Press, Cards = () => _bench.GetChildren().OfType<Button>() };
		AddChild(_prompter);
		if (G.S.At == 0 && G.CanMix) Morning(); else Serve();
	}

	public override void _ExitTree() { if (IsInstanceValid(_set)) _set.Rest(); }

	/// <summary>The door the proprietor has gone round to; null in his own shop.</summary>
	private DoorDef? Out => G.S.Visiting != null && G.C.SceneBy[G.S.Visiting].Door is { } d ? G.C.DoorBy[d] : null;

	/// <summary>What's painted over the counter at the very end, when it isn't his any more.</summary>
	private string? Board => G.S.Phase != Phase.Reader ? null : G.Last == "sell" ? T("DRUGS") : G.Last == "shut" ? T("HATS") : null;

	/// <summary>The top of the page, until there's a strip to put there: the menu, the Book, and what day it is.</summary>
	private void Band(string under)
	{
		_band?.QueueFree();
		AddChild(_band = new Control { AnchorRight = 1, MouseFilter = MouseFilterEnum.Ignore });
		_band.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1280, 56));
		_band.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 53, 1280, 3));
		var top = _main.TopLine("");
		top.OffsetTop = 11;
		_band.AddChild(top);
		var day = Kit.Wood(G.When, 20, wrap: false);
		var sub = Kit.Italic(under, 17, wrap: false);
		_band.AddChild(Kit.At(day, 196, under.Length > 0 ? 3 : 13, 460, 24));
		if (under.Length > 0) _band.AddChild(Kit.At(sub, 196, 28, 460, 20));
	}

	// ---------- before the door is unbolted ----------

	private void Morning()
	{
		var all = G.S.Queue.Select(q => G.C.SceneBy[q]).ToList();
		var late = G.Year == 1906;
		Band(all.Count == 1 ? T("One on the step.") : F($"{Game.Cap(Game.Count(all.Count))} on the step."));
		Shop!.Dawn(all);
		var news = new List<string>();
		// begun at 1886: the year before was somebody else's
		if (G.From > 1885 && G.From == G.Year && G.S.Month is Game.First86 or Game.First87) news.Add(T("Somebody else had the shop until now. He was kinder than most. If you forget who anybody is, there’s a page about it in the Book."));
		if (late)
		{
			news.Add(T("You still come down and open up yourself. It’s the same key."));
			news.Add(T("They’ve been there since seven. Most of them have the magazine, and it’s open at the one page."));
		}
		foreach (var r in G.S.Remedies.Where(r => !r.Made && !r.Powder && !late))
			news.Add(r.Id == "syrup" ? T("The boy has washed out a crate of small bottles. The mothers ask for something in a small bottle. Some of them have been buying the tall one.") : T("There is a crate of square bottles in the back. They would do for bitters."));
		if (G.S.Month == 1) news.Add(T("None of them has been in before. None of them knows what is in the bottle."));
		if (!late && G.Trade() is { Length: > 0 } trade) news.Add(trade);
		if (!late) news.Add(F($"In the till, {Game.Money(G.S.Cash)}. ") + (G.S.Debt > 0 ? G.Year == 1885 ? F($"Owed on Christmas Eve, {Game.Money(G.S.Debt)}.") + (G.S.Month >= 10 ? Space + T("He comes on the twenty-fourth. December’s takings aren’t counted until the thirty-first.") : "") : F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}.") : T("Nothing is owed to anyone.")));
		_words.AddChild(new Slate(G.S.Month == 1 ? T("The first morning") : late ? T("Twenty-one years") : G.S.Month is Game.First86 or Game.First87 ? T("Another year") : T("Before you open"), news));

		var open = Kit.Lever(T("UNBOLT THE DOOR ☞"), 408, 92, Unbolt, 28);
		_bench.AddChild(Kit.At(open, 846, 628, 408, 92));
		var x = 26f;
		foreach (var r in G.S.Remedies.Where(r => !r.Powder && !late))
		{
			var id = r.Id;
			_bench.AddChild(Kit.At(Kit.Choice(r.Made ? F($"Change the {G.Short(r)}") : (r.Id == "syrup" ? T("Mix a syrup") : T("Mix a bitters")), r.Made ? F($"Costs {G.CostOf(r)}c. Sells for {r.Price}c.") : T("There is nothing in it yet."), 248, 124, () => _main.ShowBackRoom(id), r.Id switch { "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" }), x, 612, 248, 124));
			x += 260;
		}
		// the door itself is as good
		var bolt = new Bolt(Unbolt) { Position = new Vector2(976, 129), Size = new Vector2(136, 341) };
		_words.AddChild(bolt);
		_prompter.Next = open;
		YearMain.Start(open);
	}

	private void Unbolt()
	{
		if (_words.GetChildCount() == 0 || _opened) return;
		_opened = true;
		Shop!.Unbolt();
		foreach (var w in _words.GetChildren().OfType<Control>()) if (w is Slate s) s.Away(); else w.QueueFree();
		Serve();
	}
	private bool _opened;

	// ---------- somebody at the counter ----------

	private void Serve()
	{
		var s = G.Scene;
		_prompter.Next = null;
		if (s == null) { _main.Show(); return; }
		var c = Cues.On(this);
		var how = Staging.Of(s.Id);
		var cut = Guest.CutOf(G, s);
		_main.Sound();
		// worked out while they walk up
		var line = Heard.Make(Heard.By(G, s), G.Fill(s.Text));
		var waiting = G.S.Visiting != null ? new List<SceneDef>() : G.S.Queue.Skip(G.S.At + 1).Select(q => G.C.SceneBy[q]).ToList();
		Band(G.S.Visiting != null ? "" : waiting.Count == 0 ? T("Nobody else is waiting.") : waiting.Count == 1 ? T("One more is waiting.") : F($"{Game.Cap(Game.Count(waiting.Count))} more are waiting."));
		_talk?.Fold();
		foreach (var old in _words.GetChildren().OfType<Control>().Where(w => w is not Talk and not Slate)) old.QueueFree();
		Cards.Sweep(_bench);
		var again = Shop?.Caller is { } at && s.Follow && at.Who == s.Who;
		var there = Shop?.NextUp(c, s, how, waiting) ?? ((Premises)_set).Meet(G, s, how);
		var who = Shop != null ? Shop.Caller : ((Premises)_set).Keeper;
		if (Guest.Nobody(cut))
		{
			// not a person, but what there was to see
			var frame = Kit.At(Kit.Slip(Kit.Picture(cut, 270), 3, 8, Kit.White), 34, 214, 372);
			_words.AddChild(frame);
			c.Over(0, 0.22f, f => { frame.Position = new Vector2(34 - 420 * (1 - f), 214); frame.RotationDegrees = -4 * (1 - f); });
			who = null;
		}
		var talk = _talk = new Talk(Guest.NameOf(G, s), s.Stage.Length > 0 ? G.Fill(s.Stage) : "", G.Fill(s.Text), who?.P, wide: waiting.Count == 0 && Board != null);
		_words.AddChild(talk);
		// their name is up before they've quite got there, but they aren't to walk behind it
		var up = Math.Max(0, there - 0.24f);
		if (Motion.Now != Motion.Level.None) { talk.Visible = false; c.At(up, () => { talk.Visible = true; talk.Unfold(); }); }
		// (a very long speech covers whoever's waiting)
		c.At(up, () => Shop?.Dim(talk.Broad));
		Direct(c, there, how, s);
		// a cough is let finish before they talk; the cards don't wait for it
		var may = Heard.Arrive(c, Shop?.CameIn ?? 0, there, G, s, again, (t, seconds) => { if (who != null) Shop?.Coughs(c, t, seconds, who); });
		c.At(may, () => talk.Say(line));
		var cards = Bench(G.Options());
		Cards.Deal(c, there + 0.15f, cards);
		c.Go();
	}

	/// <summary>What their own stage line has them do, once they're there.</summary>
	private void Direct(Cues c, float there, Staging how, SceneDef s) => Shop?.Direct(c, there, how);

	private List<Control> Bench(List<Option> options)
	{
		var cards = new List<Control>();
		var sells = options.Where(o => o.Remedy != null).ToList();
		var rest = options.Where(o => o.Remedy == null).ToList();
		const float top = 572, tall = 206, gap = 12, left = 26, right = 1254;
		void Put(Option o, float x, float y, float w, float h)
		{
			var r = o.Remedy == null ? null : G.Remedy(o.Remedy);
			var cut = o.Remedy switch { null => null, "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" };
			var note = o.Note;
			if (YearMain.Figures && r != null) note += Space + F($"({r.Price}c.; clears {r.Price - G.CostOf(r)}c.; {r.Pours.GetValueOrDefault("laudanum") switch { 0 => T("no opium"), 1 => T("opium 1 pour"), var n => F($"opium {n} pours") }})");
			Button b = null!;
			b = Kit.Choice(o.Label, note, w, h, () => Pick(o.Id, b), cut, o.Warning, w < 260 ? 19 : 20);
			// its number, in the corner: that key takes it
			if (options.Count > 1 && b.GetChildOrNull<Control>(0) is { } row) { row.OffsetRight = -34; b.AddChild(new Numeral(cards.Count + 1) { Position = new Vector2(w - 26, 6) }); }
			_bench.AddChild(Kit.At(b, x, y, w, h));
			cards.Add(b);
		}
		// one thing to be done takes the middle of the bench, under what was said
		if (options.Count == 1) Put(options[0], 440, 586, 500, 170);
		else
		{
			// the shelf to the left, upright cards; what else could be done to the right, in rows
			var sw = sells.Count == 0 ? 0 : sells.Count == 1 ? 300f : sells.Count == 2 ? 252f : 226f;
			var x = left;
			foreach (var o in sells) { Put(o, x, top, sw, tall); x += sw + gap; }
			if (rest.Count > 0)
			{
				var w = right - x;
				var cols = rest.Count <= 1 ? 1 : sells.Count == 0 && rest.Count == 3 ? 3 : sells.Count == 0 || rest.Count > 2 ? 2 : 1;
				var rows = (int)Math.Ceiling(rest.Count / (double)cols);
				var cw = (w - gap * (cols - 1)) / cols;
				var ch = (tall - gap * (rows - 1)) / rows;
				for (var i = 0; i < rest.Count; i++) Put(rest[i], x + i % cols * (cw + gap), top + i / cols * (ch + gap), cw, ch);
			}
		}
		if (cards.Count > 0) YearMain.Start(cards[0]);
		return cards;
	}

	private void Press(int n)
	{
		if (_bench.GetChildren().OfType<Button>().Where(b => b.HasMeta("card")).Skip(n - 1).FirstOrDefault() is { } b && Cards.Ready(b)) b.EmitSignal(BaseButton.SignalName.Pressed);
	}

	private void Pick(string id, Control card)
	{
		// the press that finished their sentence wasn't an answer to it
		if (!Cards.Ready(card) || card.GetParent() != _bench || G.Scene is not { } s) return;
		_out = G.S.Visiting != null;
		var was = Told.Was.Now(G, s.Who);
		var price = id.StartsWith("sell:") ? G.Remedy(id[5..])!.Price : 0;
		var by = Heard.By(G, s, id);
		if (!G.Choose(id)) return;
		_main.Save();
		Cues.FinishAll();
		Sfx.Play("card");
		// an answered question goes straight on; anything else is let lie a moment
		if (G.Reply is not { Length: > 0 } && G.LeftQueue == null) { Say(was, s, 0.05f); Serve(); return; }
		Answer(s, id, price, was, card, by);
	}

	/// <summary>Lets whoever keeps the figures know what has changed.</summary>
	private void Say(Told.Was was, SceneDef s, float at)
	{
		var changed = was.Since(G, s.Who).ToList();
		if (changed.Count == 0) return;
		var from = Shop?.Caller is { } who && IsInstanceValid(who.P) ? who.P.Mouth : new Vector2(300, 320);
		var c = Cues.On(this);
		for (var i = 0; i < changed.Count; i++) { var t = changed[i]; c.At(at + i * 0.09f, () => Told.Send(t, from)); }
		c.Go();
	}

	private void Answer(SceneDef s, string id, int price, Told.Was was, Control card, Speaker by)
	{
		var said = Heard.Make(by, G.Reply ?? "");
		var c = Cues.On(this);
		Cards.Sweep(_bench, card);
		_talk?.Fold();
		var guest = Shop != null ? Shop.Caller : ((Premises)_set).Keeper;
		var notes = new List<Control>();
		if (G.LeftQueue is { } left) notes.Add(Kit.Italic(F($"{G.C.CastBy[left].Name} looks at the clock, and goes. There is always Feeney’s."), 21));
		var say = Math.Min(0.25f, price > 0 ? 0.25f : 0.1f);
		var talk = _talk = new Talk(Guest.NameOf(G, s), "", G.Reply ?? "", guest?.P, notes);
		_words.AddChild(talk);
		if (Motion.Now != Motion.Level.None) { talk.Visible = false; c.At(say, () => { talk.Visible = true; talk.Unfold(); }); }
		c.At(say, () => Shop?.Dim(talk.Broad));
		c.At(say + 0.12f, () => talk.Say(said));
		var cash = G.S.Cash - was.Cash;
		if (price > 0) Shop?.Sell(c, 0, id[5..], price);
		else if (cash != 0) Shop?.Coins(c, 0.15f, cash, cash > 0);
		var mood = Staging.Of(s.Id).React is { } r && Enum.TryParse<Mood>(r, true, out var told) ? told : Body.Feels(G, s.Who, id, was.Trust, price > 0 ? 0 : cash);
		if (guest != null) c.At(price > 0 ? 0.78f : 0.2f, () => { if (IsInstanceValid(guest.P)) guest.P.React(mood); });
		if (G.LeftQueue is { } off) { Shop?.WalksOut(c, price > 0 ? 0.9f : 0.35f, off); c.Sound(2.1f, "feeney", at: 1100); }
		c.Go();
		Say(was, s, 0.7f);
		if (G.Taken is { Kind: "quote" or "headline" or "claim" } line)
		{
			var t = Kit.Column(6);
			t.AddChild(Kit.Italic(line.Kind == "quote" ? T("You write that down. It would look well in print.") : line.Kind == "claim" ? T("You could say so in print.") : T("It would make a headline."), 21, color: Print.Paper));
			t.AddChild(Kit.Slip(Kit.Wood(line.Kind == "quote" ? $"“{G.LineText(line)}”" : G.LineText(line), 22), 0, 10));
			_bench.AddChild(Kit.At(t, 32, 606, 700));
			// it comes off what they said, and drops into the stick
			if (Motion.Now != Motion.Level.None)
			{
				var tray = new Vector2(32, 606); t.Modulate = Colors.Transparent;
				talk.Finished += () => { if (IsInstanceValid(t) && t.IsInsideTree()) Cues.On(t).At(0, () => t.Modulate = Colors.White).Over(0, 0.26f, f => { t.Position = tray + new Vector2(420 * (1 - f), -250 * (1 - f)); t.RotationDegrees = -5 * (1 - f); }, Ease.In).Sound(0.1f, "taken_down", at: 300).Go(); };
			}
		}
		var more = G.Scene != null;
		var on = Kit.Lever(more ? T("NEXT ☞") : G.S.Phase == Phase.Round && _out ? T("BACK TO THE MAP ☞") : G.S.Phase == Phase.Years ? T("WRITE UP THE YEAR ☞") : G.S.Phase == Phase.Closed ? T("THAT’S ALL ☞") : T("SHUT THE DOOR ☞"), 408, 84, () => { if (_gone) return; Cues.FinishAll(); if (more) Serve(); else { _gone = true; _main.Show(); } }, 28);
		_bench.AddChild(Kit.At(on, 846, 634, 408, 84));
		var deal = Cues.On(on);
		Cards.Deal(deal, 0.12f, new[] { on });
		deal.Go();
		_prompter.Next = on;
		YearMain.Start(on);
	}
	private bool _gone;

	/// <summary>The number of a card, on a slug in its corner.</summary>
	private sealed partial class Numeral : Prop
	{
		private readonly int _n;
		public Numeral(int n) { _n = n; Size = new Vector2(20, 20); }
		public override void _Draw() { DrawRect(new Rect2(0, 0, 20, 20), Print.Ink); DrawString(Print.Rye, new Vector2(0, 15.5f), _n.ToString(), HorizontalAlignment.Center, 20, 14, Print.Paper); }
	}

	/// <summary>The bolt on the door, before it's opened: a press on the door does what the lever does, and so does drawing the bolt back.</summary>
	private sealed partial class Bolt : Control
	{
		private readonly Action _draw;
		public Bolt(Action draw) { _draw = draw; MouseDefaultCursorShape = CursorShape.PointingHand; MouseFilter = MouseFilterEnum.Stop; }
		public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) { AcceptEvent(); Callable.From(_draw).CallDeferred(); } }
	}
}

/// <summary>What there is to know before the door's unbolted, chalked on the slate.</summary>
public partial class Slate : Control
{
	private readonly Label _head;
	private readonly List<Label> _lines = new();
	private Rect2 _r;

	public Slate(string head, IEnumerable<string> news)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		AddChild(_head = Kit.Wood(head, LargePrint.Pick(25, 27, 29), color: Print.Paper));
		foreach (var n in news) { var l = Kit.Roman(n, 21, color: new Color("f6f2e8")); _lines.Add(l); AddChild(l); }
	}

	public override void _Ready()
	{
		const float left = 458, wide = 464, foot = 520;
		foreach (var size in LargePrint.Pick(new[] { 21, 20, 19, 18, 17 }, new[] { 24, 22, 21, 20, 19, 18 }, new[] { 26, 24, 22, 21, 20, 19 }))
		{
			float Tall(Label l, int s) { l.AddThemeFontSizeOverride("font_size", s); l.Size = new Vector2(wide, 8); return l.GetLineCount() * (l.GetLineHeight() - 2) + 4; }
			var heads = Tall(_head, LargePrint.Pick(25, 27, 29));
			var each = _lines.Select(l => Tall(l, size)).ToList();
			var high = heads + 6 + each.Sum() + 8 * each.Count + 12;
			if (foot - high < 92 && size > 17) continue;
			var y = Math.Min(foot - high, 246);
			_r = new Rect2(left - 26, y - 18, wide + 52, high + 30);
			_head.Position = new Vector2(left, y); _head.Size = new Vector2(wide, heads);
			y += heads + 6;
			for (var i = 0; i < _lines.Count; i++) { _lines[i].Position = new Vector2(left, y); _lines[i].Size = new Vector2(wide, each[i]); y += each[i] + 8; }
			break;
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		// a slate in a wooden frame, on two hooks
		foreach (var x in new[] { _r.Position.X + 60, _r.End.X - 60 }) DrawLine(new Vector2(x, 60), new Vector2(x, _r.Position.Y + 4), new Color(Print.Ink, 0.8f), 2);
		DrawRect(new Rect2(_r.Position + new Vector2(5, 7), _r.Size), new Color(Print.Ink, 0.22f));
		DrawRect(_r, Print.Ink);
		DrawRect(_r.Grow(-2.5f), Print.Paper);
		DrawRect(_r.Grow(-10), Print.Ink);
		for (var i = 0; i < 4; i++) DrawCircle(new Vector2(i % 2 == 0 ? _r.Position.X + 6.5f : _r.End.X - 6.5f, i < 2 ? _r.Position.Y + 6.5f : _r.End.Y - 6.5f), 1.8f, Print.Ink);
	}

	/// <summary>Taken down off its hooks.</summary>
	public void Away()
	{
		if (Motion.S(1) <= 0) { QueueFree(); return; }
		Cues.On(this).Over(0, 0.18f, f => Position = new Vector2(0, -540 * f), Ease.In).At(0.18f, QueueFree).Go();
	}
}
