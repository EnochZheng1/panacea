using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>What the money is for, in 1887: the note, the goal, whatever is still sent to the ward, and what could be bought.</summary>
public partial class TillPage : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;
	private static string GoalIs(Game g) => (g.Goal, g.S.Flags.Contains("goal2")) switch
	{
		("ward", false) => T("The beds are for Miss Haviland, at the Dispensary. Some of the people who’d have died of it would get better there."),
		("ward", true) => T("There are six white beds at the Dispensary that you paid for. Some of the people who’d have died of it get better there. They’re always full."),
		("works", false) => T("There’s an engine on Water street that makes up powders. A box would cost you two cents less."),
		("works", true) => T("You have an engine on Water street that makes up the powders. A box costs you two cents less. It’s going day and night."),
		(_, false) => T("There’d be room in it for a longer rack."),
		_ => T("The house that you bought has a longer rack in it now. This one has only got tenants."),
	};

	private readonly Control _page = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore }, _purse = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly TextureRect _till, _drawer;
	private TextureRect? _stocking, _glove;
	/// <summary>How fat the stocking is.</summary>
	private float _fat;
	private static readonly Vector2 Drawer = new(552, 218);

	public TillPage(YearMain main, bool tab)
	{
		_main = main; AnchorRight = 1; AnchorBottom = 1; MouseFilter = MouseFilterEnum.Ignore;
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 104, 1232, 612));
		AddChild(_page);
		AddChild(_purse);
		// the till's a till, and whatever the money goes to is under it
		_purse.AddChild(_till = Cutout.Pic("till", 496, 120, 112, 1, 2, 0.1f));
		_purse.AddChild(_drawer = Cutout.Pic("till_drawer", 514, 182, 77, 1, 0, 0.1f));
		if (G.S.Debt > 0) _purse.AddChild(_glove = PostArt.Pic("glove", 484, 306, 132, 2, 0.4f, true));
		else if (G.Goal != null)
		{
			_purse.AddChild(_stocking = PostArt.Pic("stocking", 508, 268, 88, 2, 0.1f));
			_stocking.PivotOffset = new Vector2(44, 6);
			_fat = Full;
			_stocking.Scale = Fat(_fat);
		}
		Draw(tab ? "" : null);
	}

	private float Full => G.GoalDone ? 1 : (float)Math.Clamp(G.S.PutBy / (double)Math.Max(1, G.GoalCost), 0, 1);
	private static Vector2 Fat(float f) => new(0.78f + 0.66f * f, 0.96f + 0.12f * f);

	/// <summary>Money goes out of the drawer, and into the glove, or down the stocking, which is let out as it fills.</summary>
	private void Goes(int cents)
	{
		if (Motion.Now != Motion.Level.All) { if (_stocking != null) _stocking.Scale = Fat(_fat = Full); return; }
		foreach (var x in _purse.GetChildren().OfType<Cues>()) x.Finish();
		var c = Cues.On(_purse);
		c.Idle = true;
		c.Over(0, 0.07f, f => _drawer.Position = new Vector2(514, 182 + 9 * f)).Over(0.75f, 0.12f, f => _drawer.Position = new Vector2(514, 191 - 9 * f));
		// (what's been bought is paid for at the door)
		var n = cents == 0 ? 0 : Math.Clamp((int)Math.Ceiling(cents / 1500.0), 2, 9);
		var to = _glove != null ? new Vector2(556, 334) : new Vector2(552, 286);
		for (var i = 0; i < n; i++)
		{
			var coin = new Coin(true) { Visible = false };
			_purse.AddChild(coin);
			var at = 0.05f + i * 0.06f; var side = new Vector2(i * 11 % 26 - 13, 0);
			c.At(at, () => coin.Visible = true);
			c.Over(at, 0.24f, f => { coin.Position = Drawer.Lerp(to + side, f) - new Vector2(0, 30 * MathF.Sin(f * MathF.PI)); coin.Turn = f * 1.4f; }, Ease.In);
			if (_stocking != null) c.Over(at + 0.24f, 0.16f, f => { coin.Position = to + side * (1 - f) + new Vector2(0, 90 * f); coin.Modulate = new Color(1, 1, 1, 1 - f); }, Ease.In);
			c.At(at + (_stocking != null ? 0.4f : 0.5f), coin.QueueFree);
		}
		if (_stocking is { } sock)
		{
			var (was, now) = (_fat, Full);
			_fat = now;
			c.Over(0.3f, 0.5f, f => { sock.Scale = Fat(Mathf.Lerp(was, now, f)); sock.RotationDegrees = 3.4f * MathF.Sin(f * 11) * (1 - f); }, Ease.Even);
		}
		if (_glove is { } glove) c.Over(0.3f, 0.1f, f => glove.Position = new Vector2(484, 306 + 5 * MathF.Sin(f * MathF.PI))).Over(0.62f, 0.24f, f => { if (G.S.Debt == 0) glove.Position = new Vector2(484 + 150 * f, 306); }, Ease.In);
		c.Go();
	}

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));

	private void Draw(string? focus)
	{
		Kit.Clear(_page);
		Control? grab = null;
		var v = Kit.Column(10);
		v.AddChild(Kit.Wood(F($"In the till, {Game.Money(G.S.Cash)}"), 26));
		v.AddChild(Kit.Roman(G.S.Rent < 0 ? F($"Mr. Tuttle’s room pays the wages, and {Game.Money(-G.S.Rent * G.Step)} over. The notice is paid for on top.") : F($"{(RoundScreen.Owns(G) ? T("Wages") : T("Rent and wages"))}, {Game.Money(G.S.Rent * G.Step)}, go out before the quarter does. The notice is paid for on top."), 20));
		void Pay(string key, string title, int most, Action<int> pay, Func<int, List<Effect>> does)
		{
			v.AddChild(Kit.Wood(title, 18));
			var row = Kit.Row(8);
			foreach (var c in Kit.Sums(most, 3))
			{
				var b = Print.Button(c == most ? F($"ALL {Game.Money(c)}") : Game.Money(c), 15);
				b.CustomMinimumSize = new Vector2(82, 40);
				Ring(b);
				b.Pressed += () => { pay(c); Sfx.Play("coins"); _main.Save(); Draw(key); Goes(c); };
				row.AddChild(b);
				if (focus == key) grab = b;
			}
			if (row.GetChildCount() > 0) { v.AddChild(row); v.AddChild(new Foretold(row, 412, Kit.Sums(most, 3).Select(c => G.Chips(does(c))).ToList())); } else v.AddChild(Kit.Italic(T("There’s nothing to do it with."), 18));
		}
		if (G.S.Debt > 0) Pay("settle", F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}. Pay him:"), Math.Min(G.S.Cash, G.S.Debt), c => G.Settle(c), G.ForecastSettle);
		if (G.Goal != null)
		{
			var what = G.GoalName;
			// what it is, for anybody who wasn't there when it was thought of, and what it does
			v.AddChild(Kit.Italic(GoalIs(G), 18));
			if (G.GoalDone) v.AddChild(Kit.Wood(F($"Paid for: {what}."), 18));
			else if (G.S.Debt == 0) Pay("putby", F($"For {what}: {Game.Money(G.S.PutBy)} saved, of {Game.Money(G.GoalCost)}. Save now:"), Math.Min(G.S.Cash, G.GoalCost - G.S.PutBy), c => G.PutBy(c), G.ForecastPut);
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
			stop.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			Ring(stop);
			KeyboardAid.Note(stop, stop.TooltipText = Tickets.Spoken(G.Chips(G.ForecastShut(id))));
			stop.Pressed += () => { if (G.Send(id, null)) { Sfx.Play("struck_out"); _main.Save(); Draw("tab"); } };
			row.AddChild(stop);
			var both = Kit.Column(2);
			both.AddChild(row);
			// what it brings in, and what won't go there
			both.AddChild(new Tickets(G.Chips(G.ForecastShut(id)), 412));
			v.AddChild(both);
		}
		var lsc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		// (nothing goes under the bar)
		var clear = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
		clear.AddThemeConstantOverride("margin_right", 16);
		clear.AddChild(v);
		lsc.AddChild(clear);
		Print.InkScrollbar(lsc);
		_page.AddChild(Kit.At(lsc, 48, 118, 440, 586));
		var r = Kit.Column(8);
		r.AddChild(Kit.Wood(T("What the shop could buy"), 24));
		_page.AddChild(Kit.At(r, 624, 118, 600));
		var list = Kit.Column(9);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		foreach (var b in G.Buys.OrderBy(b => b.Cost > G.S.Cash))
		{
			var bid = b.Id;
			var c = Kit.Choice(b.Label, G.Fill(b.Note), 584, 112, () => { if (G.Buy(bid)) { SoundCues.Bought(bid); _main.Save(); Draw("bought"); Goes(0); } }, titleSize: 19, chips: G.Chips(G.ForecastBuy(bid)));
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
		_page.AddChild(Kit.At(sc, 624, 158, 606, 546));
		if (grab != null) YearMain.Start(grab);
	}
}
