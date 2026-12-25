using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The end of the year: Mr. Pell's article, made of the player's own notices; then what became of
/// everyone; then the last word, which he has left four lines for.
/// </summary>
public partial class ReckoningScreen : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;

	public ReckoningScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		if (G.S.Phase == Phase.Closed) Last(); else Article();
	}

	private Control Sheet(float height)
	{
		Kit.Clear(this);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1280, height);
		sheet.AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(sheet);
		return sheet;
	}

	private void Article()
	{
		var a = G.Article!;
		var sheet = Sheet(716);
		var C = HorizontalAlignment.Center;
		sheet.AddChild(Kit.At(Kit.Roman(T("NEW-YORK, THURSDAY, DECEMBER 31, 1885."), 18), 40, 14, 500));
		sheet.AddChild(Kit.At(Kit.Italic(T("By Mr. Nathan Pell."), 19, HorizontalAlignment.Right), 900, 13, 340));
		sheet.AddChild(Kit.At(Print.Rule(), 40, 42, 1200));
		var v = Kit.Column(4);
		v.AddChild(Kit.Wood(a.Head, Wide(a.Head) > 20 ? 44 : 56, C));
		v.AddChild(Kit.Italic(a.Deck, 23, C));
		sheet.AddChild(Kit.At(v, 40, 50, 1200));
		var n = a.Exhibits.Count;
		var side = Kit.Column(10);
		side.AddChild(Kit.Roman(a.Opening, 20));
		if (a.Names.Count + a.Nameless > 0)
		{
			side.AddChild(Kit.Wood(T("THE NAMES."), 21, C));
			side.AddChild(Print.Rule(2f, 0));
			foreach (var name in a.Names) side.AddChild(Kit.Roman(name + Dot, a.Names.Count > 2 ? 17 : 18));
			if (a.Nameless > 0) side.AddChild(Kit.Italic(a.Names.Count > 0 ? F($"And {Game.Count(a.Nameless)} more, whom nobody at the shop knew.") : F($"{Game.Cap(Game.Count(a.Nameless))}, whom nobody at the shop knew."), 19));
		}
		// (his last line is set under the page, on the black, where nothing can crowd it)
		AddChild(Kit.At(Kit.Italic(a.Closing, 21, color: Print.Paper), 40, Wide(a.Closing) > 150 ? 720 : 732, 690));
		var w = n == 0 ? 0 : n == 3 ? 276f : 300f;
		var x = 40f;
		foreach (var e in a.Exhibits)
		{
			var col = Kit.Column(10);
			col.AddChild(new Notice(G, null, e.Ad.Headline, e.Ad.Claim, e.Ad.Quote, w, LargePrint.Level > 0 ? 84 : n == 3 ? 104 : 124, 0.72f, e.Ad.Remedy));
			var month = T(Game.MonthNames[e.Ad.Month]);
			col.AddChild(Kit.Wood(month + Dot, 18));
			col.AddChild(Kit.Roman(e.Became, Wide(e.Became) > 300 ? 16 : Wide(e.Became) > 210 ? 17 : 19));
			sheet.AddChild(Kit.At(col, x, 168, w));
			x += w + 24;
		}
		sheet.AddChild(Kit.At(side, n == 0 ? 340 : x + 6, 168, n == 0 ? 600 : 1240 - x - 6));
		var on = Kit.Lever(T("WHAT BECAME OF EVERYONE ☞"), 480, 56, Fates, 21);
		AddChild(Kit.At(on, 760, 730, 480, 56));
		YearMain.Start(on);
		if (a.Names.Count + a.Nameless > 0) Sfx.After(0.8f, "knell", -6f);
	}

	private void Fates()
	{
		Sfx.Play("page");
		var a = G.Article!;
		var sheet = Sheet(800);
		sheet.AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		sheet.AddChild(Kit.At(Kit.Wood(T("The people who came in"), 34), 48, 20, 900));
		var i = 0;
		foreach (var f in a.Fates)
		{
			var def = G.C.Cast.First(c => c.Name == f.Head);
			var alive = G.P(def.Id).Alive;
			var row = Kit.Row(14);
			var cut = def.Id == "thomas" ? (alive && G.P("thomas").Harm < 2 && G.P("thomas").Strong < 2 ? "wc_mother_walk" : "wc_mother_b") : def.Id == "ellsworth" && !G.P("thomas").Alive ? "wc_seamstress_b" : def.Cut;
			var pic = Kit.Picture(cut, 128);
			pic.CustomMinimumSize = new Vector2(84, 128);
			pic.Modulate = new Color(1, 1, 1, alive ? 1 : 0.28f);
			row.AddChild(pic);
			var v = Kit.Column(4);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(f.Head, 20));
			v.AddChild(Kit.Roman(f.Body, 21));
			row.AddChild(v);
			sheet.AddChild(Kit.At(row, 48 + i % 2 * 606, 84 + i / 2 * 146, 580, 134));
			i++;
		}
		// Mr. Pell, with the page still wet
		var s = G.C.SceneBy["statement"];
		var ask = Kit.Column(6);
		ask.AddChild(Kit.Italic(s.Stage + Space + s.Text, 21, color: Print.Paper));
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 534, 1280, 266));
		sheet.AddChild(Kit.At(ask, 48, 546, 1184));
		var options = G.Statements().ToList();
		var cols = 3;
		Button? first = null;
		for (var k = 0; k < options.Count; k++)
		{
			var o = options[k];
			var b = Kit.Choice(o.Label, o.Note, 386, 92, () => { if (G.Answer(o.Id)) { _main.Save(); Last(); } }, titleSize: 17);
			sheet.AddChild(Kit.At(b, 48 + k % cols * 399, 598 + k / cols * 100, 386, 92));
			first ??= b;
		}
		if (first != null) YearMain.Start(first);
	}

	private void Last()
	{
		Sfx.Play("slam", -6f);
		var sheet = Sheet(800);
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(16);
		v.AddChild(Kit.Wood("1885", 60, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Italic(G.Statement ?? "", 27, C));
		v.AddChild(Print.Rule(2f, 0));
		var dead = G.S.Deaths.Count(d => d.Of == "bottle");
		var lies = G.S.Ads.Count(a => a.Lie || a.QuoteLie);
		var n = G.S.Ads.Count;
		var sum = new[]
		{
			F($"{Game.Cap(Game.Count(G.S.Books.Sum(b => b.Bottles)))} bottles."),
			n == 0 ? T("No notices.") : n == 1 ? lies == 0 ? T("One notice, and it was so.") : T("One notice, and it wasn’t so.")
				: lies == 0 ? F($"{Game.Cap(Game.Count(n))} notices, all of them so.") : lies == n ? F($"{Game.Cap(Game.Count(n))} notices, none of them so.") : F($"{Game.Cap(Game.Count(n))} notices, {Game.Count(lies)} of them not so."),
			dead == 0 ? T("Nobody died of it.") : dead == 1 ? T("One person died of it.") : F($"{Game.Cap(Game.Count(dead))} people died of it."),
		};
		v.AddChild(Kit.Roman(string.Join(Space, sum), 24, C));
		v.AddChild(Kit.Roman(G.S.Flags.Contains("lost") ? F($"Mr. Tuttle has the key. There was {Game.Money(G.S.Cash)} in the till.") : (G.S.Flags.Contains("owns") ? T("The house is yours, and everybody in it. ") : T("The shop is nobody’s but yours. ")) + F($"There is {Game.Money(G.S.Cash)} in the till."), 24, C));
		sheet.AddChild(Kit.At(v, 190, 40, 900));
		// the people who came in, those who are gone in gray
		var x = 340f;
		foreach (var (id, cut) in new[] { ("kraus", "wc_kraus"), ("bradford", "wc_widow"), ("ellsworth", !G.P("thomas").Alive ? "wc_seamstress_b" : G.P("thomas").Harm < 2 && G.P("thomas").Strong < 2 ? "wc_mother_walk" : "wc_mother"), ("marino", "wc_seamstress"), ("pell", "wc_clerk") })
		{
			sheet.AddChild(Kit.Figure(cut, 196, new Vector2(x, 594), G.P(id).Alive ? 1f : 0.24f));
			x += 150;
		}
		sheet.AddChild(Kit.At(Kit.Italic(T("The still is warm, and it’s only January."), 20, C), 190, 608, 900));
		var next = Kit.Lever(T("ON TO 1886 ☞"), 420, 74, _main.NextYear, 28);
		next.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		sheet.AddChild(Kit.At(next, 430, 638, 420, 74));
		var again = Print.Button(T("BEGIN 1885 AGAIN"), 15);
		again.Pressed += _main.Again;
		sheet.AddChild(Kit.At(again, 430, 730, 204, 40));
		var home = Print.Button(T("THE TITLE PAGE"), 15);
		home.Pressed += _main.Leave;
		sheet.AddChild(Kit.At(home, 646, 730, 204, 40));
		YearMain.Start(next);
	}
}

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
		if (g.Year < 1888) money.AddChild(Kit.Italic(Level(g.S.Talk) + Space + Name(g.S.GoodName, g.S.Deaths.Count(d => d.Of == "bottle")) + (YearMain.Figures ? F($" ({g.S.Talk:0} and {g.S.GoodName:0}, of a hundred.)") : "") + T(" What you do for nothing puts your name up. The dead put it down, and so does a word you’ve gone back on. The talk comes of what wasn’t so."), 19));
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
		foreach (var p in by1.TakeLast(18)) money.AddChild(Kit.Roman(F($"{Abbr(p.Month)} {(p.Who.Length == 0 ? "" : p.Who.TrimEnd('.', '。') + Dot + Space)}{p.What.TrimEnd('.', '。')}{Dot} {(p.Cents > 0 ? "+" : "")}{Game.Money(p.Cents)}."), 17));
		cols.AddChild(money);
		var people = Kit.Column(5);
		people.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		people.AddChild(Kit.Wood(T("Who has had what"), 20));
		foreach (var c in g.C.Cast.Where(c => c.Year <= g.Year))
		{
			var p = g.P(c.Id);
			var here = loose.Where(s => s.Person == c.Id).ToList();
			int all = p.Bottles + here.Count, strong = p.Strong + here.Count(s => s.Opiate > 0);
			if (all == 0) continue;
			people.AddChild(Kit.Roman(F($"{c.Name}: {Game.Count(all)} bottle{(all == 1 ? "" : "s")}{(strong == 0 ? "" : strong == all ? T(", with opium") : F($", {Game.Count(strong)} with opium"))}.") + (p.Alive ? "" : Space + T("Dead.")), 18));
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
		sc.AddChild(cols);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
		var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		center.AddChild(Kit.Slip(v, 5, 24, Kit.White));
		AddChild(center);
		YearMain.Start(shut);
	}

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
