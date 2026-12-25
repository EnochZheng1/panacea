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

	public TillPage(YearMain main, bool tab) { _main = main; AnchorRight = 1; AnchorBottom = 1; MouseFilter = MouseFilterEnum.Ignore; Draw(tab ? "" : null); }

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));

	private void Draw(string? focus)
	{
		Kit.Clear(this);
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 104, 1232, 612));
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
				var b = Print.Button(c == most ? F($"ALL {Game.Money(c)}") : Game.Money(c), 16);
				b.CustomMinimumSize = new Vector2(124, 40);
				Ring(b);
				b.Pressed += () => { pay(c); Sfx.Play("coins"); _main.Save(); Draw(key); };
				row.AddChild(b);
				if (focus == key) grab = b;
			}
			if (row.GetChildCount() > 0) { v.AddChild(row); v.AddChild(new Foretold(row, 520, Kit.Sums(most, 3).Select(c => G.Chips(does(c))).ToList())); } else v.AddChild(Kit.Italic(T("There’s nothing to do it with."), 18));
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
			Ring(stop);
			KeyboardAid.Note(stop, stop.TooltipText = Tickets.Spoken(G.Chips(G.ForecastShut(id))));
			stop.Pressed += () => { if (G.Send(id, null)) { _main.Save(); Draw("tab"); } };
			row.AddChild(stop);
			v.AddChild(row);
		}
		var lsc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		lsc.AddChild(v);
		Print.InkScrollbar(lsc);
		AddChild(Kit.At(lsc, 48, 120, 540, 580));
		var r = Kit.Column(8);
		r.AddChild(Kit.Wood(T("What the shop could buy"), 24));
		AddChild(Kit.At(r, 624, 118, 600));
		var list = Kit.Column(9);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		foreach (var b in G.Buys.OrderBy(b => b.Cost > G.S.Cash))
		{
			var bid = b.Id;
			var c = Kit.Choice(b.Label, G.Fill(b.Note), 584, 112, () => { if (G.Buy(bid)) { SoundCues.Bought(bid); _main.Save(); Draw("bought"); } }, titleSize: 19, chips: G.Chips(G.ForecastBuy(bid)));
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
		AddChild(Kit.At(sc, 624, 158, 606, 546));
		if (grab != null) YearMain.Start(grab);
	}
}
