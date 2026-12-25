using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The evening: the shop shut up, with one lamp lit, and time for one thing before bed. It's between what the month came to and the next one, and
/// whatever's done in it goes into the next month's book.
/// </summary>
public partial class EveningScreen : Control
{
	private readonly YearMain _main;
	private readonly Shop _shop;
	private readonly Control _bench = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _words = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Prompter _prompter;
	private readonly Action _then;
	private PersonSlip? _slip;
	private Game G => _main.G;

	public EveningScreen(YearMain main, Action then)
	{
		_main = main;
		_then = then;
		MouseFilter = MouseFilterEnum.Ignore;
		_shop = Shop.For(main);
		_shop.User = this;
		_shop.Evening(G);
		AddChild(_words);
		AddChild(_bench);
		_prompter = new Prompter { Away = () => main.HasCard, Digit = Press, Cards = () => _bench.GetChildren().OfType<Button>() };
		AddChild(_prompter);
		AddChild(new Settling(main, 0.45));
		Say(T("The evening"), T("The boy’s gone home, and there’s oil in the one lamp. You’ve time for one thing."));
		var cards = Deal();
		var c = Cues.On(this);
		c.Sound(0, "match");
		Cards.Deal(c, 0.4f, cards);
		c.Go();
	}

	public override void _ExitTree() { if (IsInstanceValid(_shop)) _shop.Rest(this); }

	/// <summary>A slip, where people's words are.</summary>
	private void Say(string head, string text, IReadOnlyList<Chip>? chips = null)
	{
		Kit.Clear(_words);
		_slip = null;
		var talk = new Talk(head, "", text, null, chips is { Count: > 0 } ? new Control[] { new Tickets(chips, 452, 2) } : null);
		_words.AddChild(talk);
		if (Motion.Now != Motion.Level.None) talk.Unfold();
		talk.Say();
	}

	private static string Picture(Game g, EveningCard c) => c.Id switch
	{
		"order" => "stage:crate", "bills" => "prop_gazette", "wash" => "prop_bottle_empty", "bed" => "prop_clock",
		_ => c.Who == "thomas" ? "wc_mother_walk" : c.Who == "ellsworth" ? Kit.Ellsworth(g) : g.C.CastBy[c.Who].Cut,
	};

	private List<Control> Deal()
	{
		var all = G.Evenings();
		var cards = new List<Control>();
		var gap = 12f;
		var w = Math.Min(300, (1228 - gap * (all.Count - 1)) / Math.Max(1, all.Count));
		var x = 640 - (w * all.Count + gap * (all.Count - 1)) / 2;
		for (var i = 0; i < all.Count; i++)
		{
			var e = all[i];
			Button b = null!;
			b = Kit.Choice(e.Title.TrimEnd('.', '。'), e.Note, w, CardLay.Tall, () => Pick(e, b), Picture(G, e), "", w < 230 ? 18 : 20, e.Chips, 3);
			// whoever it is, as they were last seen
			if (e.Who.Length > 0) { b.MouseEntered += () => Over(e.Who); b.FocusEntered += () => Over(e.Who); }
			else { b.MouseEntered += () => Over(""); b.FocusEntered += () => Over(""); }
			_bench.AddChild(Kit.At(b, x, CardLay.Top, w, CardLay.Tall));
			cards.Add(b);
			x += w + gap;
		}
		if (cards.Count > 0) YearMain.Start(cards[^1]);
		return cards;
	}

	private void Over(string who)
	{
		if (_gone || _slip?.Card.Who == who) return;
		if (_slip != null && IsInstanceValid(_slip)) _slip.QueueFree();
		_slip = null;
		if (who.Length == 0) return;
		_words.AddChild(_slip = new PersonSlip(G.CardOf(who)));
		var c = Cues.On(_slip);
		c.Idle = true;
		_slip.Drop(c, 0);
		c.Go();
	}
	private bool _gone;

	private void Press(int n) { if (_bench.GetChildren().OfType<Button>().ElementAtOrDefault(n - 1) is { } b && Cards.Ready(b)) b.EmitSignal(BaseButton.SignalName.Pressed); }

	private void Pick(EveningCard e, Control card)
	{
		if (_gone || !Cards.Ready(card)) return;
		Cues.FinishAll();
		var mark = G.S.Changes.Count;
		var chips = e.Chips.ToList();
		if (!G.Evening(e.Id, e.Who)) return;
		_gone = true;
		_main.Save();
		Sfx.Play("card");
		Cards.Sweep(_bench, card);
		var who = _slip;
		if (who != null) _words.RemoveChild(who);
		// (to go to bed is only to go to bed)
		Say(e.Title.TrimEnd('.', '。'), G.Reply ?? e.After, e.Id == "bed" ? null : chips);
		if (who != null) { _words.AddChild(who); _slip = who; }
		var c = Cues.On(this);
		switch (e.Id)
		{
			case "bed": c.At(0.5f, () => _shop.LampLit(false)); c.Sound(0.5f, "lamp_out"); break;
			case "wash": c.Sound(0.1f, "bottles_run"); break;
			case "order": c.Sound(0.1f, "crate").Sound(0.5f, "bottles_run"); break;
			default: c.Sound(0.1f, "door_open").Sound(0.5f, "steps_boots", at: 1000).Sound(0.8f, "steps_boots", -2, at: 1100).Sound(1.0f, "door_shut"); break;
		}
		if (who != null) c.At(0.8f, () => { foreach (var t in Told.Since(G, mark)) if (IsInstanceValid(who)) who.Take(t, G); });
		c.Go();
		var name = T(Game.MonthNames[Game.Of(G.S.Month + 1)]).ToUpperInvariant();
		var on = Kit.Lever(F($"ON TO {name}") + " ☞", 408, 84, () => { Cues.FinishAll(); _then(); }, 26);
		_bench.AddChild(Kit.At(on, 846, 634, 408, 84));
		var deal = Cues.On(on);
		Cards.Deal(deal, 0.12f, new[] { on });
		deal.Go();
		_prompter.Next = on;
		YearMain.Start(on);
	}
}

/// <summary>
/// An order, on the spike by the door, before the door's unbolted: who it's from, what they want, and what it would bring in. It's taken, or it's
/// left; and if it's taken it's to be filled of an evening.
/// </summary>
public partial class SpikeSlip : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;
	public static readonly Rect2 At = new(40, 62, 384, 150);

	public SpikeSlip(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Stop;
		LargePrint.NoFit(this);
		Position = At.Position; Size = At.Size;
	}

	public override void _Ready() => Draw_();

	private void Draw_()
	{
		Kit.Clear(this);
		if (G.OnTheSpike is not { } o) { QueueFree(); return; }
		var y = 9f;
		void Put(Label l, float give)
		{
			l.MouseFilter = MouseFilterEnum.Ignore;
			l.AddThemeConstantOverride("line_spacing", -4);
			AddChild(l);
			l.Position = new Vector2(14, y);
			l.Size = new Vector2(give, 8);
			var h = l.GetLineCount() * (l.GetLineHeight() - 4) + 4;
			l.Size = new Vector2(give, h);
			y += h;
		}
		Put(Kit.Wood(o.From, 17, wrap: false), 320);
		Put(Kit.Roman(o.Words, 20), 356);
		Put(Kit.Italic(o.Say.Length > 0 ? o.Say : F($"What would do: {o.Wants}"), 19), 356);
		var tickets = new Tickets(o.Chips, 356);
		tickets.Position = new Vector2(14, y + 5);
		AddChild(tickets);
		y += tickets.Rows > 0 ? 39 : 6;
		var open = !o.Taken && G.CanTake;
		Size = new Vector2(At.Size.X, y + (open ? 40 : 4));
		if (open)
		{
			Button B(string text, float x, float w, bool take)
			{
				var b = Print.Button(text, 15, solid: take);
				b.Pressed += () => { if (!G.TakeOrder(take)) return; Sfx.Play(take ? "stamp" : "slip"); _main.Save(); Draw_(); };
				AddChild(Kit.At(b, x, y, w, 30));
				return b;
			}
			B(T("TAKE IT"), 14, 172, true);
			B(T("LEAVE IT"), 196, 174, false);
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (G.OnTheSpike is not { } o) return;
		DrawRect(new Rect2(5, 6, Size.X, Size.Y), new Color(Print.Ink, 0.25f));
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink);
		DrawRect(new Rect2(Vector2.Zero, Size).Grow(-2.5f), Kit.White);
		// the spike
		var x = Size.X - 30;
		DrawLine(new Vector2(x, -4), new Vector2(x, 20), Print.Ink, 3, true);
		DrawCircle(new Vector2(x, 20), 4, Print.Ink, true, -1, true);
		DrawColoredPolygon(new[] { new Vector2(x - 3, -4), new Vector2(x + 3, -4), new Vector2(x, -12) }, Print.Ink);
		if (o.Taken) ListLeaf.Stamp(this, new Vector2(Size.X - 70, Size.Y - 26), T("TAKEN"), 18, 1);
	}
}

/// <summary>An order that's been taken, chalked on the lip of the counter while there's anybody to serve; with a tick, if there's anything on the shelf that would do for it.</summary>
public partial class SpikeLine : Control
{
	private readonly Order _o;
	public SpikeLine(Order o)
	{
		_o = o;
		MouseFilter = MouseFilterEnum.Pass;
		Position = new Vector2(520, 543); Size = new Vector2(300, 24);
		TooltipText = o.Words + Space + o.Say;
	}
	public override void _Draw()
	{
		DrawRect(new Rect2(2, 5, 14, 14), Print.Paper, false, 1.6f);
		if (_o.Suits) Icon.Tick(this, new Vector2(3, 0), 18, Print.Paper);
		DrawString(Print.FellIt, new Vector2(24, 18), F($"{_o.From}, tonight"), HorizontalAlignment.Left, 276, 19, new Color(Print.Paper, 0.92f));
	}
}
