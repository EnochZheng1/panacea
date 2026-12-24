using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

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
		sheet.AddChild(Kit.At(Kit.Roman("NEW-YORK, THURSDAY, DECEMBER 31, 1885.", 18), 40, 14, 500));
		sheet.AddChild(Kit.At(Kit.Italic("By Mr. Nathan Pell.", 19, HorizontalAlignment.Right), 900, 13, 340));
		sheet.AddChild(Kit.At(Print.Rule(), 40, 42, 1200));
		var v = Kit.Column(4);
		v.AddChild(Kit.Wood(a.Head, a.Head.Length > 20 ? 44 : 56, C));
		v.AddChild(Kit.Italic(a.Deck, 23, C));
		sheet.AddChild(Kit.At(v, 40, 50, 1200));
		var n = a.Exhibits.Count;
		var side = Kit.Column(10);
		side.AddChild(Kit.Roman(a.Opening, 20));
		if (a.Names.Count + a.Nameless > 0)
		{
			side.AddChild(Kit.Wood("THE NAMES.", 21, C));
			side.AddChild(Print.Rule(2f, 0));
			foreach (var name in a.Names) side.AddChild(Kit.Roman(name + ".", a.Names.Count > 2 ? 17 : 18));
			if (a.Nameless > 0) side.AddChild(Kit.Italic(a.Names.Count > 0 ? $"And {Game.Count(a.Nameless)} more, whom nobody at the shop knew." : $"{Game.Cap(Game.Count(a.Nameless))}, whom nobody at the shop knew.", 19));
		}
		// (his last line is set under the page, on the black, where nothing can crowd it)
		AddChild(Kit.At(Kit.Italic(a.Closing, 21, color: Print.Paper), 40, a.Closing.Length > 150 ? 720 : 732, 690));
		var w = n == 0 ? 0 : n == 3 ? 276f : 300f;
		var x = 40f;
		foreach (var e in a.Exhibits)
		{
			var col = Kit.Column(10);
			col.AddChild(new Notice(G, null, e.Ad.Headline, e.Ad.Claim, e.Ad.Quote, w, LargePrint.Level > 0 ? 84 : n == 3 ? 104 : 124, 0.72f, e.Ad.Remedy));
			var month = new[] { "", "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" }[e.Ad.Month];
			col.AddChild(Kit.Wood(month + ".", 18));
			col.AddChild(Kit.Roman(e.Became, e.Became.Length > 300 ? 16 : e.Became.Length > 210 ? 17 : 19));
			sheet.AddChild(Kit.At(col, x, 168, w));
			x += w + 24;
		}
		sheet.AddChild(Kit.At(side, n == 0 ? 340 : x + 6, 168, n == 0 ? 600 : 1240 - x - 6));
		var on = Kit.Lever("WHAT BECAME OF EVERYONE ☞", 480, 56, Fates, 21);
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
		sheet.AddChild(Kit.At(Kit.Wood("The people who came in", 34), 48, 20, 900));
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
		ask.AddChild(Kit.Italic(s.Stage + " " + s.Text, 21, color: Print.Paper));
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
		v.AddChild(Kit.Roman($"{Game.Cap(Game.Count(G.S.Books.Sum(b => b.Bottles)))} bottles. {(G.S.Ads.Count == 0 ? "No notices" : G.S.Ads.Count == 1 ? "One notice, and it " + (lies == 0 ? "was so" : "wasn’t so") : Game.Cap(Game.Count(G.S.Ads.Count)) + " notices, " + (lies == 0 ? "all of them so" : lies == G.S.Ads.Count ? "none of them so" : Game.Count(lies) + " of them not so"))}. {(dead == 0 ? "Nobody died of it." : dead == 1 ? "One person died of it." : Game.Cap(Game.Count(dead)) + " people died of it.")}", 24, C));
		v.AddChild(Kit.Roman(G.S.Flags.Contains("lost") ? $"Mr. Tuttle has the key. There was {Game.Money(G.S.Cash)} in the till." : (G.S.Flags.Contains("owns") ? "The house is yours, and everybody in it. " : "The shop is nobody’s but yours. ") + $"There is {Game.Money(G.S.Cash)} in the till.", 24, C));
		sheet.AddChild(Kit.At(v, 190, 40, 900));
		// the people who came in, those who are gone in gray
		var x = 340f;
		foreach (var (id, cut) in new[] { ("kraus", "wc_longshoreman"), ("bradford", "wc_widow"), ("ellsworth", !G.P("thomas").Alive ? "wc_seamstress_b" : G.P("thomas").Harm < 2 && G.P("thomas").Strong < 2 ? "wc_mother_walk" : "wc_mother"), ("marino", "wc_seamstress"), ("pell", "wc_clerk") })
		{
			sheet.AddChild(Kit.Figure(cut, 196, new Vector2(x, 594), G.P(id).Alive ? 1f : 0.24f));
			x += 150;
		}
		sheet.AddChild(Kit.At(Kit.Italic("The still is warm, and it’s only January.", 20, C), 190, 608, 900));
		var next = Kit.Lever("ON TO 1886 ☞", 420, 74, _main.NextYear, 28);
		next.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		sheet.AddChild(Kit.At(next, 430, 638, 420, 74));
		var again = Print.Button("BEGIN 1885 AGAIN", 15);
		again.Pressed += _main.Again;
		sheet.AddChild(Kit.At(again, 430, 730, 204, 40));
		var home = Print.Button("THE TITLE PAGE", 15);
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
		var v = Kit.Column(10);
		var head = Kit.Row(12);
		var t = Kit.Wood("THE BOOK", 30);
		t.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		head.AddChild(t);
		var shut = Print.Button("SHUT IT", 18, solid: true);
		shut.Pressed += main.CloseCard;
		head.AddChild(shut);
		v.AddChild(head);
		v.AddChild(Print.Rule(2f, 0));
		var cols = Kit.Row(34);
		var money = Kit.Column(5);
		money.CustomMinimumSize = new Vector2(500, 0);
		money.AddChild(Kit.Wood("The money", 20));
		var grid = new GridContainer { Columns = 7 };
		grid.AddThemeConstantOverride("h_separation", 14);
		grid.AddThemeConstantOverride("v_separation", 1);
		foreach (var h in new[] { "", "Sold", "Took", "Drugs, rent", "Page", "Else", "Till" }) grid.AddChild(Kit.Italic(h, 17, HorizontalAlignment.Right, wrap: false));
		var months = new[] { "", "Jan.", "Feb.", "March", "April", "May", "June", "July", "Aug.", "Sept.", "Oct.", "Nov.", "Dec." };
		var names = Enumerable.Range(0, 25).Select(m => m <= 12 ? months[m] : $"{months[m - 12]} ’86").ToArray();
		// whatever else went out of the till or came into it: what was bought, given, put by, paid off or borrowed
		var was = Game.StartCash;
		foreach (var b in g.S.Books)
		{
			var other = b.CashEnd - was - (b.Taken + b.Doors - b.Drugs - b.Rent - b.Space);
			was = b.CashEnd;
			foreach (var s in new[] { b.Month > Game.LastMonth ? $"{months[b.Month - 13]} & {names[b.Month]}" : names[b.Month], (b.Bottles + b.Round).ToString(), Game.Money(b.Taken + b.Doors), Game.Money(b.Drugs + b.Rent), Game.Money(b.Space), other == 0 ? "" : Game.Money(other), Game.Money(b.CashEnd) })
				grid.AddChild(Kit.Roman(s, 18, HorizontalAlignment.Right, wrap: false));
		}
		if (g.S.Books.Count == 0) money.AddChild(Kit.Italic("Nothing has been entered yet.", 19)); else money.AddChild(grid);
		money.AddChild(Kit.Roman($"In the till, {Game.Money(g.S.Cash)}. Owed to Mr. Tuttle, {Game.Money(g.S.Debt)}. " + (g.S.PutBy > 0 && !g.GoalDone ? $"Put by, {Game.Money(g.S.PutBy)}. " : "") + (g.S.Due > 0 ? $"Harcourt’s owes you {Game.Money(g.S.Due)}. " : "") + (g.Year == 1885 ? $"Rent and the boy, {Game.Money(g.S.Rent)} a month." : g.S.Rent < 0 ? $"Mr. Tuttle’s room pays {Game.Money(-g.S.Rent)} a month more than the wages come to." : $"{(RoundScreen.Owns(g) ? "Wages" : "Rent and wages")}, {Game.Money(g.S.Rent)} a month."), 19));
		money.AddChild(Kit.Italic($"The talk against you is {Level(g.S.Talk)}. Your name in the ward is {Name(g.S.GoodName, g.S.Deaths.Count(d => d.Of == "bottle"))}." + (YearMain.Figures ? $" ({g.S.Talk:0} and {g.S.GoodName:0}, of a hundred.)" : "") + (g.Year > 1885 ? " What you do for nothing puts it up. The dead put it down, and so does a word you’ve gone back on." : ""), 19));
		if (g.S.Books.Count > 0 && g.S.Books[^1].By.Count > 1)
			money.AddChild(Kit.Italic((g.S.Books[^1].Month > Game.LastMonth ? "The last two months" : "Last month") + ", over the counter: " + string.Join(", ", g.S.Books[^1].By.Select(b => $"{b.Value} of the {g.Short(g.Remedy(b.Key)!)}")) + ".", 18));
		foreach (var r in g.S.Remedies.Where(r => r.Made))
			money.AddChild(Kit.Roman($"The {g.Short(r)}: {string.Join(", ", r.Pours.Select(p => $"{Drugs.Get(p.Key).Name.ToLowerInvariant()} {Half(p.Value)}"))}, and water. Costs {g.CostOf(r)}c.", 18));
		if (g.Year > 1885)
			foreach (var d in g.C.Doors.Where(d => g.D(d.Id).Editions > 0))
				money.AddChild(Kit.Roman($"{d.Name}: {Game.Count(g.D(d.Id).Bottles)} bottles.", 18));
		cols.AddChild(money);
		var people = Kit.Column(5);
		people.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		people.AddChild(Kit.Wood("Who has had what", 20));
		foreach (var c in g.C.Cast.Where(c => c.Year <= g.Year && g.P(c.Id).Bottles > 0))
		{
			var p = g.P(c.Id);
			people.AddChild(Kit.Roman($"{c.Name}: {Game.Count(p.Bottles)} bottle{(p.Bottles == 1 ? "" : "s")}{(p.Strong > 0 ? $", {(p.Strong == p.Bottles ? "with" : Game.Count(p.Strong) + " with")} opium" : "")}.{(p.Alive ? "" : " Dead.")}", 18));
		}
		if (g.S.Sales.Count == 0) people.AddChild(Kit.Italic("Nobody yet.", 19));
		// the dead are entered like anything else
		var dead = g.S.Deaths.Where(d => d.Of == "bottle").ToList();
		if (dead.Count > 0)
		{
			people.AddChild(Kit.Wood("Who died of it", 20));
			foreach (var d in dead.Take(24)) people.AddChild(Kit.Roman($"{names[d.Month]} {d.Name}.", 17));
			if (dead.Count > 24) people.AddChild(Kit.Italic($"And {Game.Count(dead.Count - 24)} more.", 17));
		}
		people.AddChild(Kit.Wood("What you have printed", 20));
		foreach (var a in g.S.Ads)
			people.AddChild(Kit.Roman($"{names[a.Month]} {g.LineText(g.C.LineBy[a.Headline])} {g.LineText(g.C.LineBy[a.Claim])}. Brought {(a.Readers == 0 ? "nobody" : Game.Count(a.Readers))}.", 17));
		if (g.S.Ads.Count == 0) people.AddChild(Kit.Italic("Nothing yet.", 19));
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

	private static string Half(int pours) => pours % 2 == 0 ? $"{pours / 2} oz" : pours == 1 ? "½ oz" : $"{pours / 2}½ oz";
	private static string Level(double t) => t < 8 ? "nothing to speak of" : t < 22 ? "a little" : t < 45 ? "a good deal" : t < 70 ? "loud" : "all there is";
	private static string Name(double n, int dead) => dead >= 6 ? "spoken quietly, and children are fetched in" : dead >= 2 ? "one that people stop saying when you come in" : dead == 1 && n < 60 ? "not what it was" : n < 10 ? "not much of one yet" : n < 30 ? "beginning to be known" : n < 60 ? "good" : "as good as anybody’s";
}
