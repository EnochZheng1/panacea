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
		_set.User = this;
		Shop?.Dress(G);
		Shop?.Hang(Board);
		AddChild(_words);
		AddChild(_bench);
		AddChild(_over);
		if (Shop is { } room) AddChild(new Pointing(G, room));
		_prompter = new Prompter { Away = () => _main.HasCard, Digit = Press, Cards = () => _bench.GetChildren().OfType<Button>() };
		AddChild(_prompter);
		if (G.S.At == 0 && G.CanMix) Morning(); else Serve();
		// (come in from the street)
		if (Out != null) Ready += () => Scenery.Opens(_over, new Vector2(640, 380), seconds: 0.26f); else Scenery.Shut = null;
	}

	public override void _EnterTree()
	{
		Told.Flew += Took;
		// (whoever had it before has only just let go of it)
		if (IsInstanceValid(_set)) { _set.Visible = true; _set.ProcessMode = ProcessModeEnum.Inherit; }
	}
	private void Took(Told t, Vector2 from)
	{
		if (_slip is not { } slip || !IsInstanceValid(slip) || !slip.Theirs(t)) return;
		if (Motion.Now == Motion.Level.None) { slip.Take(t, G); return; }
		var chip = G.ChipOf(new Effect(t.Stat, "", t.Amount));
		if (t.Stat != Stat.Trust) { slip.Take(t, G); return; }
		var flier = new FlyingTicket(chip);
		_over.AddChild(flier);
		var to = slip.Of(t.Stat);
		Cues.On(this).Over(0, 0.35f, f => flier.Fly(from, to, f), Ease.Both).At(0.35f, () => { flier.QueueFree(); if (IsInstanceValid(slip)) slip.Take(t, G); }).Go();
	}

	public override void _ExitTree() { Told.Flew -= Took; if (IsInstanceValid(_set)) _set.Rest(this); }

	/// <summary>The door the proprietor has gone round to; null in his own shop.</summary>
	private DoorDef? Out => G.S.Visiting != null && G.C.SceneBy[G.S.Visiting].Door is { } d ? G.C.DoorBy[d] : null;

	/// <summary>What's painted over the counter at the very end, when it isn't his any more.</summary>
	private string? Board => G.S.Phase != Phase.Reader ? null : G.Last == "sell" ? T("DRUGS") : G.Last == "shut" ? T("HATS") : null;

	/// <summary>There's no strip along the top (it's the last reader): what it would say is said here and there.</summary>
	private bool Bare => !_main.Strip.Visible;
	private PersonSlip? _slip;

	/// <summary>The top of the page, until there's a strip to put there: the menu, the Book, and what day it is.</summary>
	private void Band(string under)
	{
		_band?.QueueFree();
		_band = null;
		if (!Bare) return;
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
		EndCrowd.Fill(Shop, G);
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
		// (until there's a strip to say it)
		if (!late && Bare) news.Add(F($"In the till, {Game.Money(G.S.Cash)}. ") + (G.S.Debt > 0 ? G.Year == 1885 ? F($"Owed on Christmas Eve, {Game.Money(G.S.Debt)}.") : F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}.") : T("Nothing is owed to anyone.")));
		var slate = new Slate(G.S.Month == 1 ? T("The first morning") : late ? T("Twenty-one years") : G.S.Month is Game.First86 or Game.First87 ? T("Another year") : G.ThisStep, news, late ? Array.Empty<Hint>() : G.ThisMonth);
		_words.AddChild(slate);
		// a leaf comes off the calendar, and the slate's let down
		if (_when != null && _when != G.When && G.S.Month > 1)
		{
			var leaf = Cues.On(this);
			slate.Down(leaf, Scenery.TearLeaf(_over, leaf, _when, G.When));
			leaf.Go();
		}
		_when = G.When;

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
		if (G.OnTheSpike != null) _words.AddChild(new SpikeSlip(_main));
		_prompter.Next = open;
		YearMain.Start(open);
	}

	/// <summary>The month that it was, the last time that a morning was seen.</summary>
	private static string? _when;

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
		if (Shop is { } full) EndCrowd.Fill(full, G);
		var who = Shop != null ? Shop.Caller : ((Premises)_set).Keeper;
		if (Guest.Nobody(cut))
		{
			// not a person, but what there was to see
			var frame = Kit.At(Kit.Slip(Kit.Picture(cut, 270), 3, 8, Kit.White), 34, 214, 372);
			_words.AddChild(frame);
			c.Over(0, 0.22f, f => { frame.Position = new Vector2(34 - 420 * (1 - f), 214); frame.RotationDegrees = -4 * (1 - f); });
			who = null;
		}
		var talk = _talk = new Talk(Guest.NameOf(G, s), s.Stage.Length > 0 ? G.Fill(s.Stage) : "", G.Fill(s.Text), who?.P, wide: waiting.Count == 0 && Board != null, keep: Out != null, because: G.Because(s));
		_words.AddChild(talk);
		if (!Bare && !Guest.Nobody(cut)) { _slip = new PersonSlip(G.CardOf(s.Who)); _words.AddChild(_slip); _slip.Drop(c, Math.Max(0, there - 0.3f)); }
		if (!Bare && G.S.Visiting == null && G.OnTheSpike is { Taken: true } o) _words.AddChild(new SpikeLine(o));
		// their name is up before they've quite got there, but they aren't to walk behind it
		var up = Math.Max(0, there - 0.24f);
		if (Motion.Now != Motion.Level.None) { talk.Visible = false; c.At(up, () => { talk.Visible = true; talk.Unfold(); }); }
		// (a very long speech covers whoever's waiting)
		c.At(up, () => Shop?.Dim(talk.Broad));
		Shop?.Direct(c, there, how);
		if (s.Id == "t4") Shop?.Outside(G.Options().Any(o => o.Id == "beg") ? 7 : G.Options().Any(o => o.Id == "beg2") ? 4 : 0);
		// a cough is let finish before they talk; the cards don't wait for it
		var may = Heard.Arrive(c, Shop?.CameIn ?? 0, there, G, s, again, (t, seconds) => { if (who != null) Shop?.Coughs(c, t, seconds, who); });
		c.At(may, () => talk.Say(line));
		var cards = Bench(G.Options());
		Cards.Deal(c, there + 0.15f, cards);
		c.Go();
	}

	private List<Control> Bench(List<Option> options)
	{
		var cards = new List<Control>();
		void Put(Option o, float x, float y, float w, float h)
		{
			var r = o.Remedy == null ? null : G.Remedy(o.Remedy);
			var cut = o.Remedy switch { null => null, "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" };
			Button b = null!;
			var narrow = w < 260;
			if (Shut(o) is { } why)
			{
				// it's there, with what's in the way of it, and its number; it says no if it's pressed
				var says = new Chip("", why, ChipLook.Likely, "");
				var fits = Tickets.Width(says) < w - 40;
				b = Kit.Choice(o.Label, fits ? o.Note : why, w, h, () => { }, cut, "", narrow ? 19 : 20, fits ? new[] { says } : Array.Empty<Chip>(), Math.Min(2, Rows(o, new Rect2(x, y, w, h))));
				b.Disabled = true; Print.Refuses(b);
				b.AddThemeStyleboxOverride("disabled", Print.Box(new Color("d9d4c6"), Print.Ink, 1, 0));
				b.SetMeta("card", o.Label + " | " + F($"shut: {why}"));
				if (b.GetChildOrNull<Control>(0) is { } face) { face.OffsetRight = -34; foreach (var l in face.GetChildren().OfType<Label>()) l.Modulate = new Color(1, 1, 1, 0.62f); }
				if (options.Count > 1) b.AddChild(new Numeral(cards.Count + 1) { Position = new Vector2(w - 26, 6), Modulate = new Color(1, 1, 1, 0.5f) });
				_bench.AddChild(Kit.At(b, x, y, w, h));
				cards.Add(b);
				return;
			}
			b = Kit.Choice(o.Label, o.Note, w, h, () => Pick(o.Id, b), cut, o.Warning, narrow ? 19 : 20, G.Chips(G.Forecast(o.Id)), Rows(o, new Rect2(x, y, w, h)));
			// its number, in the corner: that key takes it
			if (options.Count > 1 && b.GetChildOrNull<Control>(0) is { } row) { row.OffsetRight = -34; b.AddChild(new Numeral(cards.Count + 1) { Position = new Vector2(w - 26, 6) }); }
			_bench.AddChild(Kit.At(b, x, y, w, h));
			cards.Add(b);
		}
		foreach (var (o, at) in Lay(options, o => G.Chips(G.Forecast(o.Id)))) Put(o, at.Position.X, at.Position.Y, at.Size.X, at.Size.Y);
		_alone = options.Count == 1 ? cards[0].GetRect() : null;
		if (cards.OfType<Button>().FirstOrDefault(b => !b.Disabled) is { } first) YearMain.Start(first);
		return cards;
	}

	/// <summary>
	/// Three bottles, and three or four other things: two rows of them, and none of them upright. What there is to sell has the upper row, and says its little
	/// beside its bottle; the rest have the lower one. Whichever has more to say than goes on one line of tickets has more of the height; if both have, they
	/// share it. (What a bottle does to somebody isn't to be put away for want of an inch.)
	/// </summary>
	private static List<(Option Card, Rect2 At)>? Six(List<Option> options, Func<Option, IReadOnlyList<Chip>> chips)
	{
		var sells = options.Where(o => o.Remedy != null).ToList(); var rest = options.Where(o => o.Remedy == null).ToList();
		if (sells.Count != 3 || rest.Count is < 3 or > 4) return null;
		float Wide(int many) => (CardLay.Right - CardLay.Left - CardLay.Gap * (many - 1)) / many;
		bool Long(List<Option> some, float less) => some.Any(o => o.Shut == null && !Tickets.Go(chips(o), Wide(some.Count) - less, 1));
		var (much, more) = (Long(sells, 84), Long(rest, 24));
		var (top, upper, lower) = much && more ? (548f, 121f, 121f) : much ? (560f, 130f, 100f) : (560f, 100f, 130f);
		var gap = much && more ? 6 : 8;
		var all = new List<(Option, Rect2)>();
		void Row(List<Option> some, float y, float h) { var w = Wide(some.Count); for (var i = 0; i < some.Count; i++) all.Add((some[i], new Rect2(CardLay.Left + i * (w + CardLay.Gap), y, w, h))); }
		Row(sells, top, upper); Row(rest, top + upper + gap, lower);
		return all;
	}

	/// <summary>Where each of them lies on the counter; and how many rows of tickets there's room for on it.</summary>
	internal static List<(Option Card, Rect2 At)> Lay(List<Option> options, Func<Option, IReadOnlyList<Chip>> chips) => Six(options, chips) ?? CardLay.Of(options, chips);
	internal static int Rows(Option o, Rect2 at) => at.Size.Y is > 120 and < 150 ? 2 : o.Remedy != null && at.Size.Y < 150 ? 1 : CardLay.Rows(o, at);

	/// <summary>Why a card can't be taken, though it's there. (The rules say it: it's here so that there's one place to ask.)</summary>
	private static string? Shut(Option o) => o.Shut;
	/// <summary>Where the card was, if it was the only one: what comes after it's put in the same place, so that a second press goes straight on.</summary>
	private Rect2? _alone;

	private void Press(int n)
	{
		if (_bench.GetChildren().OfType<Button>().Where(b => b.HasMeta("card")).Skip(n - 1).FirstOrDefault() is { } b && Cards.Ready(b)) { if (b.Disabled) Sfx.Play("refused", at: b.GetGlobalRect().GetCenter().X); else b.EmitSignal(BaseButton.SignalName.Pressed); }
	}

	private void Pick(string id, Control card)
	{
		// the press that finished their sentence wasn't an answer to it
		if (!Cards.Ready(card) || card.GetParent() != _bench || G.Scene is not { } s) return;
		_out = G.S.Visiting != null;
		var mark = G.S.Changes.Count;
		var (cash, trust) = (G.S.Cash, G.S.People.TryGetValue(s.Who, out var p) ? p.Trust : 0);
		var price = id.StartsWith("sell:") ? G.Remedy(id[5..])!.Price : 0;
		// (as they were before: that's how they'll say what they think of it)
		var by = Heard.By(G, s, id);
		// (whatever was still in the air belongs to the one before)
		Cues.FinishAll();
		var chips = G.Chips(G.Foresee(id).All);
		if (!G.Choose(id)) return;
		_main.Save();
		Sfx.Play("card");
		// an answered question goes straight on; anything else is let lie a moment
		if (G.Reply is not { Length: > 0 } && G.LeftQueue == null) { Say(Told.Since(G, mark), 0.05f); Serve(); return; }
		Answer(s, id, price, G.S.Cash - cash, trust, Told.Since(G, mark), card, chips, by);
	}

	/// <summary>Lets whoever keeps the figures know what has moved: one after another, from whoever it was over.</summary>
	private void Say(IEnumerable<Told> moved, float at)
	{
		var c = Cues.On(this);
		foreach (var t in moved) { c.At(at, () => Told.Send(t, From)); at += 0.09f; }
		c.Go();
	}
	private Vector2 From => (Shop != null ? Shop.Caller : ((Premises)_set).Keeper) is { } who && IsInstanceValid(who.P) ? who.P.Mouth : new Vector2(300, 320);

	private void Answer(SceneDef s, string id, int price, int cash, int trust, List<Told> moved, Control card, List<Chip> chips, Speaker by)
	{
		var said = Heard.Make(by, G.Reply ?? "");
		var c = Cues.On(this);
		Cards.Sweep(_bench, card);
		_talk?.Fold();
		var guest = Shop != null ? Shop.Caller : ((Premises)_set).Keeper;
		var notes = new List<Control>();
		// (they're what there is to look at: it's read over their heads)
		var ward = Shop != null && s.Id == "t4" && id == "beg";
		if (G.LeftQueue is { } left) notes.Add(Kit.Italic(F($"{G.C.CastBy[left].Name} looks at the clock, and goes. There is always Feeney’s."), 21));
		if (price > 0) _slip?.Sold();
		// what did happen, till the next of them
		if (chips.Count > 0) notes.Add(new Tickets(chips, 452, 2));
		var say = Math.Min(0.25f, price > 0 ? 0.25f : 0.1f);
		var talk = _talk = new Talk(G.Reply is { Length: > 0 } ? Guest.NameOf(G, s) : "", "", G.Reply ?? "", ward || G.Reply is not { Length: > 0 } ? null : guest?.P, notes, wide: ward, top: ward ? 64 : Talk.Hang, foot: ward ? 252 : Talk.Foot);
		_words.AddChild(talk);
		if (Motion.Now != Motion.Level.None) { talk.Visible = false; c.At(say, () => { talk.Visible = true; talk.Unfold(); }); }
		c.At(say, () => Shop?.Dim(talk.Broad && !ward));
		c.At(say + 0.12f, () => talk.Say(said));
		// the till's figure goes when the till rings, so that it's the coins that do it; the rest of them after
		var till = moved.Where(t => t.Stat == Stat.Till).ToList();
		void Rung() { foreach (var t in till) Told.Send(t, new Vector2(1196, 440)); }
		if (price > 0 && Shop != null) Shop.Sell(c, 0, id[5..], price, Rung);
		else if (cash != 0 && Shop != null) Shop.Coins(c, 0.15f, cash, cash > 0, Rung);
		else till.Clear();
		if (_set is Premises behind) behind.Answered(c, s.Id, id);
		if (Shop is { } shop)
		{
			if (id == "chair") shop.GivenTheChair();
			if (s.Id == "h2" && id == "window") shop.GivesTheWindow(c, 0.5f);
			if (s.Id == "b5" && id == "hang") shop.HangsTheClock(c, 0.3f, 9);
			if (s.Id == "b_clock" && id == "take") shop.HangsTheClock(c, 0.9f, 0);
			// (she has washed it)
			if (s.Id == "e_dead1" && id == "truth") shop.Leaves(c, 3.2f, "bottle_empty");
			if (s.Id == "e_shoes" && id == "kneel") shop.ThreeSteps(c, 0.5f);
			if (ward) shop.TheWardPays(c, 0.7f, (int)Math.Abs(moved.Where(t => t.Stat == Stat.Debt).Sum(t => t.Amount)), by => Told.Send(new Told(Stat.Debt, "", by), new Vector2(480, 552)));
		}
		var mood = Staging.Of(s.Id).React is { } r && Enum.TryParse<Mood>(r, true, out var told) ? told : Body.Feels(G, s.Who, id, trust, price > 0 ? 0 : cash);
		if (guest != null) c.At(price > 0 ? 0.78f : 0.2f, () => { if (IsInstanceValid(guest.P)) guest.P.React(mood); });
		if (G.LeftQueue is { } off) { Shop?.WalksOut(c, price > 0 ? 0.9f : 0.35f, off); c.Sound(2.1f, "feeney", at: 1100); }
		c.Go();
		Say(moved.Except(till), 0.78f);
		if (G.Taken is { Kind: "quote" or "headline" or "claim" } line)
		{
			var t = Kit.Column(6);
			t.AddChild(Kit.Italic(line.Kind == "quote" ? T("You write that down. It would look well in print.") : line.Kind == "claim" ? T("You could say so in print.") : T("It would make a headline."), 21, color: Print.Paper));
			t.AddChild(Kit.Slip(Kit.Wood(line.Kind == "quote" ? $"“{G.LineText(line)}”" : G.LineText(line), 22), 0, 10));
			// (the lever's in the middle, if there was only the one card: then this is written down to the right of it)
			var (tx, tw) = _alone != null ? (916f, 338f) : (32f, 700f);
			_bench.AddChild(Kit.At(t, tx, 606, tw));
			// it comes off what they said, and drops into the stick
			if (Motion.Now != Motion.Level.None)
			{
				var tray = new Vector2(tx, 606); t.Modulate = Colors.Transparent;
				talk.Finished += () => { if (IsInstanceValid(t) && t.IsInsideTree()) Cues.On(t).At(0, () => t.Modulate = Colors.White).Over(0, 0.26f, f => { t.Position = tray + new Vector2(420 * (1 - f), -250 * (1 - f)); t.RotationDegrees = -5 * (1 - f); }, Ease.In).Sound(0.1f, "taken_down", at: 300).Go(); };
			}
		}
		var more = G.Scene != null;
		var on = Kit.Lever(more ? T("NEXT ☞") : G.S.Phase == Phase.Round && _out ? T("BACK TO THE MAP ☞") : G.S.Phase == Phase.Years ? T("WRITE UP THE YEAR ☞") : G.S.Phase == Phase.Closed ? T("THAT’S ALL ☞") : T("SHUT THE DOOR ☞"), 408, 84, () => { if (_gone) return; Cues.FinishAll(); if (more) Serve(); else { _gone = true; Leave(); } }, 28);
		// (after the only card there was, it lies where that lay: one press, and then one in the same place)
		if (_alone is { } was) _bench.AddChild(Kit.At(on, was.GetCenter().X - 204, was.GetCenter().Y - 42, 408, 84)); else _bench.AddChild(Kit.At(on, 846, 634, 408, 84));
		var deal = Cues.On(on);
		Cards.Deal(deal, 0.12f, new[] { on });
		deal.Go();
		_prompter.Next = on;
		YearMain.Start(on);
	}
	private bool _gone;

	/// <summary>That's all here. From behind somebody else's door it's out into the street, and up, to the map.</summary>
	private void Leave()
	{
		if (_out && G.S.Phase == Phase.Round && Motion.Now == Motion.Level.All) Scenery.Shut = new Vector2(640, 400);
		_main.Show();
	}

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

/// <summary>What there is to know before the door's unbolted, chalked on the slate: anything new, and what might be done this month, each with its box, and why.</summary>
public partial class Slate : Control
{
	private readonly Label _head;
	/// <summary>Lines, in order: what's said, whether it's a reason (smaller, and under the last), and whether it has a box, and a tick in it.</summary>
	private readonly List<(Label Say, bool Why, bool Box, bool Met)> _lines = new();
	private Rect2 _r;

	public Slate(string head, IEnumerable<string> news, IEnumerable<Hint> hints)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		AddChild(_head = Kit.Wood(head, LargePrint.Pick(25, 27, 29), color: Print.Paper));
		void Add(Label l, bool why = false, bool box = false, bool met = false) { _lines.Add((l, why, box, met)); AddChild(l); l.MouseFilter = MouseFilterEnum.Ignore; }
		foreach (var n in news) Add(Kit.Roman(n, 20, color: new Color("f6f2e8")));
		foreach (var h in hints.Where(h => h.Say.Length > 0))
		{
			Add(Kit.Roman(h.Say, 21, color: Kit.White), box: true, met: h.Met);
			if (h.Why.Length > 0) Add(Kit.Italic(h.Why, 18, color: new Color(Print.Paper, 0.9f)), why: true);
		}
	}

	public override void _Ready()
	{
		const float left = 458, wide = 464, foot = 524, inset = 30;
		foreach (var size in LargePrint.Pick(new[] { 21, 20, 19, 18, 17 }, new[] { 24, 22, 21, 20, 19, 18 }, new[] { 26, 24, 22, 21, 20, 19 }))
		{
			float Tall(Label l, int s, float w) { l.AddThemeFontSizeOverride("font_size", s); l.Size = new Vector2(w, 8); return l.GetLineCount() * (l.GetLineHeight() - 2) + 3; }
			float In(int i) => _lines[i].Box || _lines[i].Why ? inset : 0;
			var heads = Tall(_head, LargePrint.Pick(25, 27, 29), wide);
			var each = Enumerable.Range(0, _lines.Count).Select(i => Tall(_lines[i].Say, _lines[i].Why ? Math.Max(LargePrint.Pick(17, 18, 19), size - 2) : size, wide - In(i))).ToList();
			float Gap(int i) => _lines[i].Why ? 0 : 8;
			var high = heads + each.Sum() + Enumerable.Range(0, _lines.Count).Sum(Gap) + 6;
			if (foot - high < 82 && size > LargePrint.Pick(17, 18, 19)) continue;
			var y = Math.Min(foot - 12 - high, 240);
			_r = new Rect2(left - 26, y - 18, wide + 52, high + 32);
			_head.Position = new Vector2(left, y); _head.Size = new Vector2(wide, heads);
			y += heads;
			for (var i = 0; i < _lines.Count; i++) { y += Gap(i); _lines[i].Say.Position = new Vector2(left + In(i), y); _lines[i].Say.Size = new Vector2(wide - In(i), each[i]); y += each[i]; }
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
		foreach (var (say, _, box, met) in _lines)
		{
			if (!box) continue;
			// a box, in chalk
			var at = say.Position + new Vector2(-27, 6);
			var chalk = new Color(Print.Paper, 0.92f);
			DrawPolyline(new[] { at, at + new Vector2(15.4f, 0.8f), at + new Vector2(15, 16), at + new Vector2(-0.6f, 15.2f), at + new Vector2(0, -1) }, chalk, 1.8f, true);
			if (met) DrawPolyline(new[] { at + new Vector2(3, 7), at + new Vector2(7, 13), at + new Vector2(18, -4) }, chalk, 2.6f, true);
		}
	}

	/// <summary>Let down on its hooks, at a time in a list.</summary>
	public void Down(Cues c, float t)
	{
		if (t <= 0) return;
		Position = new Vector2(0, -560);
		c.Over(t, 0.2f, f => Position = new Vector2(0, -560 * (1 - f)), Ease.Back);
	}

	/// <summary>Taken down off its hooks.</summary>
	public void Away()
	{
		if (Motion.S(1) <= 0) { QueueFree(); return; }
		Cues.On(this).Over(0, 0.18f, f => Position = new Vector2(0, -540 * f), Ease.In).At(0.18f, QueueFree).Go();
	}
}
