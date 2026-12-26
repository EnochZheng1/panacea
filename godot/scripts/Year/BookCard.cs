using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>The book: the money month by month, who has had what, and every notice, for whoever wants the figures.</summary>
public partial class BookCard : Control
{
	public BookCard(YearMain main)
	{
		var g = main.G;
		_years = g.Year > 1885;
		// what has been sold since the door was opened hasn't gone into the month's figures yet
		var loose = g.S.Books.Count > 0 && g.S.Books[^1].Month == g.S.Month ? new List<Sale>() : g.S.Sales.Where(s => s.Month == g.S.Month).ToList();
		var v = Kit.Column(10);
		var head = Kit.Row(12);
		var t = Kit.Wood(T("THE BOOK"), 30);
		t.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		head.AddChild(t);
		if (g.From > 1885)
		{
			var who = Print.Button(T("WHAT WENT BEFORE"), 15);
			who.Pressed += () => { main.CloseCard(); main.ShowBefore(); };
			head.AddChild(who);
		}
		var shut = Print.Button(T("SHUT IT"), 18, solid: true);
		shut.Pressed += main.CloseCard;
		head.AddChild(shut);
		v.AddChild(head);
		v.AddChild(Print.Rule(2f, 0));
		var cols = Kit.Row(34);
		var money = Kit.Column(5);
		money.CustomMinimumSize = new Vector2(500, 0);
		money.AddChild(Kit.Wood(T("The money"), 20));
		var grid = new GridContainer { Columns = 7 };
		grid.AddThemeConstantOverride("h_separation", 14);
		grid.AddThemeConstantOverride("v_separation", 1);
		foreach (var h in new[] { "", T("Sold"), T("Took"), T("Drugs, rent"), T("Page"), T("Other"), T("Till") }) grid.AddChild(Kit.Italic(h, 17, HorizontalAlignment.Right, wrap: false));
		void Row(params string[] cells) { foreach (var s in cells) grid.AddChild(Kit.Roman(s, 18, HorizontalAlignment.Right, wrap: false)); }
		// a year that's over is a line; the one that it is now is set out by its editions
		var till = Game.StartCash;
		var now = g.S.Books.Count == 0 ? 1885 : Game.YearOf(g.S.Books[^1].Month);
		foreach (var set in g.S.Books.GroupBy(b => Game.YearOf(b.Month) < now ? Game.YearOf(b.Month) : 10000 + b.Month))
		{
			var end = set.Last();
			int took = set.Sum(b => b.Taken + b.Doors + b.Post), cost = set.Sum(b => b.Drugs + b.Rent + b.Stamps), page = set.Sum(b => b.Space);
			// whatever else went out of the till or came into it: what was bought, given, put by, paid off or borrowed
			var other = end.CashEnd - till - (took - cost - page);
			till = end.CashEnd;
			Row(set.Key < 10000 ? $"{set.Key}" : Span(end.Month), set.Sum(b => b.Bottles + b.Round + b.Boxes).ToString("#,0"), Game.Money(took), Game.Money(cost), Game.Money(page), other == 0 ? "" : Game.Money(other), Game.Money(till));
		}
		foreach (var l in g.Ledger) Row($"{l.Year}", l.Boxes.ToString("#,0"), "$" + l.Dollars.ToString("#,0"), "", "", "", "");
		if (g.S.Books.Count > 0) money.AddChild(grid); else if (loose.Count == 0) money.AddChild(Kit.Italic(T("Nothing has been entered yet."), 19));
		if (loose.Count > 0) money.AddChild(Kit.Italic(loose.Count == 1 ? F($"Since the door was opened: one sold, for {Game.Money(loose[0].Price)}.") : F($"Since the door was opened: {Game.Count(loose.Count)} sold, for {Game.Money(loose.Sum(s => s.Price))}."), 19));
		if (g.Year < 1888) money.AddChild(Kit.Roman(F($"In the till, {Game.Money(g.S.Cash)}. Owed to Mr. Tuttle, {Game.Money(g.S.Debt)}. ") + (g.S.PutBy > 0 && !g.GoalDone ? F($"Put by, {Game.Money(g.S.PutBy)}. ") : "") + (g.S.Due > 0 ? F($"Harcourt’s owes you {Game.Money(g.S.Due)}. ") : "") + (g.Year == 1885 ? F($"Rent and the boy, {Game.Money(g.S.Rent)} a month.") : g.S.Rent < 0 ? F($"Mr. Tuttle’s room pays {Game.Money(-g.S.Rent)} a month more than the wages come to.") : F($"{(RoundScreen.Owns(g) ? T("Wages") : T("Rent and wages"))}, {Game.Money(g.S.Rent)} a month.")), 19));
		if (g.Year < 1888) money.AddChild(Kit.Italic(Level(g.S.Talk) + Space + Name(g.S.GoodName, g.S.Deaths.Count(d => d.Of == "bottle")) + T(" What you do for nothing puts your name up. The dead put it down, and so does a word you’ve gone back on. The talk comes of what wasn’t so."), 19));
		if (g.Year < 1888 && g.S.Books.Count > 0 && g.S.Books[^1].By.Count > 1)
		{
			var by = string.Join(T(", "), g.S.Books[^1].By.Select(b => F($"{b.Value} of the {g.Short(g.Remedy(b.Key)!)}")));
			money.AddChild(Kit.Italic(now == 1885 ? F($"Last month, over the counter: {by}.") : now == 1886 ? F($"The last two months, over the counter: {by}.") : F($"The last quarter, over the counter: {by}."), 18));
		}
		foreach (var r in g.S.Remedies.Where(r => r.Made && !r.Powder))
			money.AddChild(Kit.Roman(F($"The {g.Short(r)}: {string.Join(T(", "), r.Pours.Select(p => $"{T(Drugs.Get(p.Key).Name).ToLowerInvariant()} {Half(p.Value)}"))}, and water. Costs {g.CostOf(r)}c."), 18));
		if (g.Powder is { Made: true } box)
			money.AddChild(Kit.Roman(F($"The powder: {string.Join(T(", "), box.Pours.Select(p => F($"{T(Drugs.Get(p.Key).Name).ToLowerInvariant()} {p.Value} grain{(p.Value == 1 ? "" : "s")}")))}. A box costs {box.Cost}c."), 18));
		if (g.Year > 1885)
			foreach (var d in g.C.Doors.Where(d => g.D(d.Id).Editions > 0))
				money.AddChild(Kit.Roman(F($"{d.Name}: {g.D(d.Id).Bottles:#,0} bottles."), 18));
		// every sum that isn't in the columns, and who it was over
		var by1 = g.S.Petty.Where(p => Game.YearOf(p.Month) == g.Year).ToList();
		if (by1.Count > 0) money.AddChild(Kit.Wood(T("By hand"), 20));
		foreach (var p in by1.TakeLast(18)) money.AddChild(Kit.Roman(F($"{Abbr(p.Month)} {(p.Who.Length == 0 ? "" : p.Who.TrimEnd('.', '。') + Dot + Space)}{p.What.TrimEnd('.', '。')}{Stop(p.What.TrimEnd('.', '。'))} {(p.Cents > 0 ? "+" : "")}{Game.Money(p.Cents)}."), 17));
		if (g.Nights.Count > 0 && g.Year == 1885)
		{
			money.AddChild(Kit.Wood(T("Of an evening"), 20));
			foreach (var (month, did) in g.Nights) money.AddChild(Kit.Roman($"{Abbr(month)} {did}", 17));
		}
		cols.AddChild(money);
		var people = Kit.Column(5);
		people.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		people.AddChild(Kit.Wood(T("Who has had what"), 20));
		foreach (var c in g.C.Cast.Where(c => c.Year <= g.Year))
		{
			var p = g.P(c.Id);
			var here = loose.Where(s => s.Person == c.Id).ToList();
			int all = p.Bottles + here.Count, strong = p.Strong + here.Count(s => s.Opiate > 0);
			if (all == 0 && g.Between(c.Id).Count == 0) continue;
			people.AddChild(new Known(g, c.Id, (all == 0 ? T("None of yours.") : F($"{Game.Cap(Game.Count(all))} bottle{(all == 1 ? "" : "s")}{(strong == 0 ? "" : strong == all ? T(", with opium") : F($", {Game.Count(strong)} with opium"))}.")) + (p.Alive ? "" : Space + T("Dead."))));
		}
		if (g.S.Sales.Count == 0) people.AddChild(Kit.Italic(g.From > 1885 ? T("It’s mostly what they said. He doesn’t seem to have sold them much.") : T("Nobody yet."), 19));
		// Miss Haviland's count, when there's nobody on this side of the street in it
		if (g.S.Flags.Contains("number") && g.S.Deaths.All(d => d.Of != "bottle")) people.AddChild(Kit.Italic(T("In the margin, in pencil, not in your hand: March, eleven. October, three. This side of the street, none."), 18));
		// the dead are entered like anything else
		var dead = g.S.Deaths.Where(d => d.Of == "bottle").ToList();
		var back = g.Back;
		// what was behind the doors isn't known until the map comes out
		var behind = g.Year > 1886 || g.S.Month > Game.LastMonth && g.S.Phase == Phase.Closed ? g.C.Doors.Where(d => g.S.Doors.TryGetValue(d.Id, out var x) && x.Dead > 0).ToList() : new();
		if (dead.Count + back + behind.Count + g.ToldOf.Count > 0)
		{
			people.AddChild(Kit.Wood(T("Who died of it"), 20));
			foreach (var d in dead.Take(24)) people.AddChild(Kit.Roman(F($"{Abbr(d.Month)} {d.Name}."), 17));
			if (dead.Count > 24) people.AddChild(Kit.Italic(F($"And {Game.Count(dead.Count - 24)} more."), 17));
			foreach (var d in behind) people.AddChild(Kit.Roman(F($"By the barrow, {d.Name}, {d.Street}: {Game.Count(g.D(d.Id).Dead)}."), 17));
			foreach (var f in g.ToldOf) people.AddChild(Kit.Roman(F($"{Abbr(f.Month)} {f.Who.TrimEnd('.', '。')}."), 17));
			if (back > 0) people.AddChild(Kit.Italic(back == 1 ? T("And an envelope has come back from a postmaster.") : F($"And {Game.Count(back)} envelopes have come back from the postmasters."), 17));
		}
		people.AddChild(Kit.Wood(T("What you have printed"), 20));
		foreach (var a in g.S.Ads)
			people.AddChild(Kit.Roman(F($"{Abbr(a.Month)} {g.LineText(g.C.LineBy[a.Headline])} {g.LineText(g.C.LineBy[a.Claim])}. Brought {(a.Readers == 0 ? T("nobody") : a.Readers == 1 ? T("one person") : F($"{Game.Count(a.Readers)} people"))}.") + (a.Lie || a.QuoteLie ? Space + T("It wasn’t so.") : ""), 17));
		if (g.S.Ads.Count == 0) people.AddChild(Kit.Italic(T("Nothing yet."), 19));
		cols.AddChild(people);
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(1120, 580) };
		cols.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		// (clear of the bar, when there's one)
		var clear = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		clear.AddThemeConstantOverride("margin_right", 20);
		clear.AddChild(cols);
		sc.AddChild(clear);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
		var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		center.AddChild(Kit.Slip(v, 5, 24, Kit.White));
		AddChild(center);
		YearMain.Start(shut);
	}

	/// <summary>Somebody the shop knows: how far they trust you, how they are, what they've had, and the last things that have passed between you.</summary>
	private sealed partial class Known : VBoxContainer
	{
		public Known(Game g, string who, string had)
		{
			AddThemeConstantOverride("separation", 0);
			MouseFilter = MouseFilterEnum.Ignore;
			var card = g.CardOf(who);
			var head = new Control { CustomMinimumSize = new Vector2(0, 25), MouseFilter = MouseFilterEnum.Ignore };
			head.AddChild(Kit.At(Kit.Wood(g.Plain(who), 17, wrap: false), 0, 0, 220, 25));
			var alive = g.P(who).Alive;
			head.Draw += () =>
			{
				if (!alive) { Icon.Draw(head, "grave", new Vector2(228, 3), 18, Print.Ink, Kit.White); return; }
				// (a child trusts everybody, and it's his mother who comes in)
				if (who != "thomas") for (var i = 0; i < 5; i++) Icon.Heart(head, new Vector2(228 + i * 20, 4), 16, Print.Ink, Kit.White, Math.Clamp(card.Hearts + (card.Half ? 0.5f : 0) - i, 0, 1));
				if (card.Is.Length == 0 || card.Body != who) return;
				var done = g.P(who).Harm;
				head.DrawString(Print.FellIt, new Vector2(342, 19), T("harm"), HorizontalAlignment.Left, 48, 17, Print.Ink);
				PersonSlip.Boxes(head, new Vector2(384, 6), 12, 16, Math.Max(card.Boxes, done), done, card.Boxes);
				head.DrawString(Print.FellIt, new Vector2(454, 19), PersonSlip.Harm(card, done), HorizontalAlignment.Left, 110, 17, Print.Ink);
			};
			AddChild(head);
			AddChild(Kit.Italic(had + (alive && card.Body == who && card.Needs.Length > 0 ? Space + card.Needs : ""), 17));
			foreach (var c in g.Between(who).Take(2))
			{
				// (his name's over it already)
				var name = g.Plain(who) + T(": ");
				var why = c.Why.StartsWith(name, StringComparison.Ordinal) ? Game.Cap(c.Why[name.Length..]) : c.Why;
				var row = Kit.Row(10);
				var month = Kit.Italic(Abbr(c.Month), 17, wrap: false);
				month.CustomMinimumSize = new Vector2(62, 0);
				row.AddChild(month);
				row.AddChild(Kit.Roman(why, 17));
				var by = Kit.Wood(Game.Halves(c.Amount), 15, HorizontalAlignment.Right, wrap: false);
				by.CustomMinimumSize = new Vector2(44, 0);
				row.AddChild(by);
				AddChild(row);
			}
			AddChild(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
		}
	}

	/// <summary>The stop that goes after it, unless it has something of the sort already, inside of the quotation.</summary>
	private static string Stop(string s) => s.TrimEnd('”', '’', '」', '』').LastOrDefault() is '.' or '。' or '!' or '！' or '?' or '？' or '…' ? "" : Dot;

	private static bool _years;
	private static readonly string[] Short = { "", N("Jan."), N("Feb."), N("March"), N("April"), N("May"), N("June"), N("July"), N("Aug."), N("Sept."), N("Oct."), N("Nov."), N("Dec.") };
	/// <summary>The month that something was entered in: "March", or, after the first year, "March ’86".</summary>
	private static string Abbr(int m) => m <= Game.LastMonth && !_years ? T(Short[m]) : F($"{T(Short[Game.Of(m)])} ’{Game.YearOf(m) % 100:00}");
	/// <summary>The months that an edition covers.</summary>
	private static string Span(int m) => m <= Game.LastMonth ? T(Short[m]) : F($"{T(Short[Game.Of(m) - (Game.YearOf(m) == 1886 ? 1 : 2)])} to {T(Short[Game.Of(m)])}");

	private static string Half(int pours) => pours % 2 == 0 ? F($"{pours / 2} oz") : pours == 1 ? T("½ oz") : F($"{pours / 2}½ oz");
	private static string Level(double t) => t < 8 ? T("There’s no talk against you to speak of.") : t < 22 ? T("There’s a little talk against you.") : t < 45 ? T("There’s a good deal of talk against you.") : t < 70 ? T("The talk against you is loud.") : T("Nobody talks of anything but you.");
	private static string Name(double n, int dead) => dead >= 6 ? T("Your name is spoken quietly, and children are fetched in.") : dead >= 2 ? T("People stop saying your name when you come in.") : dead == 1 && n < 60 ? T("Your name isn’t what it was.") : n < 10 ? T("Your name isn’t much of one yet.") : n < 30 ? T("Your name is beginning to be known.") : n < 60 ? T("You’ve a good name in the ward.") : T("Your name in the ward is as good as anybody’s.");
}
