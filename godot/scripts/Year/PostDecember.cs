using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The last day of 1887: what was asked, beside what was sent; then what's to be done with the letters,
/// a bundle at a time; and then what became of whoever wrote.
/// </summary>
public partial class PostDecember : Control
{
	private readonly YearMain _main;
	private readonly List<string> _what = new();
	private Game G => _main.G;

	public PostDecember(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		if (G.S.Phase == Phase.Closed) Last();
		else if (G.Goal != null && !G.GoalDone && G.S.Debt == 0 && G.S.Cash >= 100) Till();
		else Tallied();
	}

	/// <summary>The letters, and over them what the year was for, and what came of it.</summary>
	private void Tallied()
	{
		if (G.Pairs.Count > 0) Pairs(0); else List(null);
		var on = GetChildren().OfType<Button>().ToList();
		AddChild(new TallyCard(G, 1887, T("THE LETTERS ☞"), () => { if (on.FirstOrDefault(IsInstanceValid) is { } b) YearMain.Start(b); }, strip: true));
	}

	private static void Ring(Button b, int w = 6) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, w, 0));

	private void Till()
	{
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var C = HorizontalAlignment.Center;
		var wants = G.GoalCost - G.S.PutBy;
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood(T("The last of the money"), 34, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"December is in. There is {Game.Money(G.S.Cash)} in the till, and {Game.Money(G.S.PutBy)} put by for {G.GoalName}, which wants {Game.Money(wants)} more."), 25, C));
		AddChild(Kit.At(Kit.Slip(v, 4, 26), 250, 130, 780));
		var enough = G.S.Cash >= wants;
		var most = Math.Min(G.S.Cash, wants);
		void On() => Tallied();
		var pay = Kit.Choice(enough ? T("Pay it") : F($"Put by the {Game.Money(most)}"), enough ? F($"There will be {Game.Money(G.S.Cash - wants)} left to begin the year on.") : T("It won’t be enough. It would be nearer."), 380, 140, () => { G.PutBy(most); Sfx.Play("nickels"); _main.Save(); On(); }, titleSize: 24, chips: G.Chips(G.ForecastPut(most)));
		var keep = Kit.Choice(T("Keep it in the till"), T("There’s always January."), 380, 140, On, titleSize: 24, chips: new List<Chip>());
		Ring(pay, 5); Ring(keep, 5);
		AddChild(Kit.At(pay, 250, 420, 380, 140));
		AddChild(Kit.At(keep, 650, 420, 380, 140));
		YearMain.Start(pay);
	}

	/// <summary>Two letters that the rack answered, each with what it was sent laid next to it.</summary>
	private void Pairs(int from)
	{
		Kit.Clear(this);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(Kit.At(Kit.Wood(T("WHAT THEY ASKED, AND WHAT THEY HAD"), 30, HorizontalAlignment.Center, Print.Paper, wrap: false), 40, 62, 1200));
		AddChild(Kit.At(Kit.Italic(from == 0 ? T("The thirty-first of December, 1887. You’ve the sack out, and you lay some of them side by side. The rack had answered these.") : T("There are these, as well."), 20, HorizontalAlignment.Center, Print.Paper), 140, 102, 1000));
		var two = G.Pairs.Skip(from).Take(2).ToList();
		var h = two.Count == 1 ? 360f : 290f;
		var y = two.Count == 1 ? 206f : 138f;
		foreach (var p in two)
		{
			var l = p.Letter;
			var left = Kit.Column(6);
			left.AddChild(Kit.Italic(l.Place, 18, HorizontalAlignment.Right));
			var text = G.Fill(l.Text);
			left.AddChild(Print.Body(System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]", p.Word.Length > 0 ? "[u]$1[/u]" : "$1"), Wide(text) > 280 ? 19 : 22, justify: false));
			left.AddChild(Kit.Italic(G.Fill(l.Signed), 20, HorizontalAlignment.Right));
			var a = Kit.Slip(left, l.Hand == "black" ? 10 : 2, 18, Kit.White);
			a.RotationDegrees = -0.6f;
			AddChild(Kit.At(a, 34, y, 640));
			var right = Kit.Column(6);
			right.AddChild(Kit.Wood(p.Word.Length == 0 ? T("THE REST") : T(p.Word), 19));
			right.AddChild(Print.Rule(1.4f, 0));
			right.AddChild(Kit.Roman(G.Printing(p.Answer, T(p.Word)), 21));
			right.AddChild(Kit.Roman("—" + G.Fill(T("Dr. {dr}")), 19, HorizontalAlignment.Right));
			var b = Kit.Slip(right, 4, 18);
			b.RotationDegrees = 0.5f;
			AddChild(Kit.At(b, 700, y + 14, 546));
			y += h;
		}
		var more = from + 2 < G.Pairs.Count;
		var on = Kit.Lever(more ? T("THERE ARE SOME MORE ☞") : T("TIE THEM UP ☞"), 420, 60, () => { Sfx.Play(more ? "page_turn" : "string"); if (more) Pairs(from + 2); else List(null); }, 23);
		AddChild(Kit.At(on, 836, 726, 420, 60));
		YearMain.Start(on);
	}

	private static readonly string[] Ways = { "sell", "keep", "burn", "write" };

	/// <summary>The year's letters, in bundles; and Mr. Cope, who would like them.</summary>
	private void List(string? focus)
	{
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.Figure("wc_cope", 560, new Vector2(1126, 716)));
		var b = G.Bundles;
		while (_what.Count < b.Count) _what.Add("keep");
		var sum = b.Select((x, i) => _what[i] == "sell" ? x.Cents : _what[i] == "write" ? -Game.ToWrite(x) : 0).Sum();
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(T("What’s to be done with them"), 30));
		v.AddChild(Kit.Roman(F($"The boy has tied them up, by the word. There are {Game.Count(b.Sum(x => x.Count))} letters. Mr. Cope, of Newark, buys them. He sells them on to whoever has something for that. The worse they are, the more he gives."), 20));
		AddChild(Kit.At(v, 40, 62, 900));
		var y = 172f;
		var rows = Math.Max(1, b.Count);
		var rh = Math.Min(70f, 548f / rows);
		Control? grab = null;
		var told = Kit.At(new Control { MouseFilter = MouseFilterEnum.Ignore }, 40, 724, 780, 28);
		AddChild(told);
		told.AddChild(Kit.At(Kit.Italic(T("To write to them all is a stamp each: to say what was in it, and to leave it off."), 18, wrap: false), 0, 0, 780, 26));
		for (var i = 0; i < b.Count; i++)
		{
			var k = i;
			var x = b[i];
			AddChild(Kit.At(new ColorRect { Color = Kit.White, MouseFilter = MouseFilterEnum.Ignore }, 40, y, 940, rh - 6));
			AddChild(Kit.At(Kit.Wood(x.Word.Length == 0 ? T("THE REST") : T(x.Word), 21, wrap: false), 54, y + 4, 180));
			AddChild(Kit.At(Kit.Italic(x.Dead == 0 ? F($"{x.Count:#,0} letters") : F($"{x.Count:#,0} letters; {x.Dead:#,0} came back"), 17, wrap: false), 54, y + rh - 32, 260));
			for (var j = 0; j < 4; j++)
			{
				var way = Ways[j];
				var on = _what[k] == way;
				var text = way switch { "sell" => F($"SELL {Game.Money(x.Cents)}"), "keep" => T("KEEP"), "burn" => T("BURN"), _ => F($"WRITE −{Game.Money(Game.ToWrite(x))}") };
				var c = Print.Button(text, 15, sound: "string");
				c.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Ink : Kit.White, Print.Ink, 2, 3));
				c.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Ink : Print.Paper, Print.Ink, 3, 3));
				foreach (var f in new[] { "font_color", "font_hover_color", "font_focus_color" }) c.AddThemeColorOverride(f, on ? Print.Paper : Print.Ink);
				var ring = Print.Box(new Color(0, 0, 0, 0), Print.Green, 4, 0);
				c.AddThemeStyleboxOverride("focus", ring);
				var over = way == "write" && !on && G.S.Cash + G.S.PutBy + sum - (_what[k] == "sell" ? x.Cents : 0) - Game.ToWrite(x) < 0;
				c.Disabled = over;
				c.Pressed += () => { _what[k] = way; List(k + way); };
				// what it would do is under the list, for whichever's in hand
				var chips = G.Chips(G.ForecastBundle(k, way));
				c.SetMeta("card", text + " | " + Tickets.Spoken(chips));
				void Says()
				{
					Kit.Clear(told);
					told.AddChild(Kit.At(Kit.Wood(x.Word.Length == 0 ? T("THE REST") : T(x.Word), 17, wrap: false), 0, 2, 150, 26));
					var row = new Tickets(chips, 600);
					row.Position = new Vector2(Print.Rye.GetStringSize(x.Word.Length == 0 ? T("THE REST") : T(x.Word), HorizontalAlignment.Left, -1, 17).X + 14, 0);
					told.AddChild(row);
				}
				c.MouseEntered += Says;
				c.FocusEntered += Says;
				float[] at = { 322, 480, 602, 724 };
				float[] wide = { 152, 116, 116, 246 };
				AddChild(Kit.At(c, at[j], y + 6, wide[j], rh - 18));
				if (focus == k + way) grab = c;
			}
			y += rh;
		}
		var foot = Kit.Column(2);
		foot.AddChild(Kit.Roman(sum >= 0 ? F($"In the till, {Game.Money(G.S.Cash)}, and {Game.Money(sum)} from Mr. Cope.") : F($"In the till, {Game.Money(G.S.Cash)}. The stamps are {Game.Money(-sum)}.") , 20));
		AddChild(Kit.At(foot, 40, 756, 760));
		var go = Kit.Lever(T("THAT’S THE LOT ☞"), 400, 60, () => { if (G.TheList(_what)) { _main.Save(); Sfx.Play(_what.Contains("burn") ? "burn" : "nickels"); Fates(); } }, 23);
		Ring(go);
		AddChild(Kit.At(go, 836, 726, 400, 60));
		YearMain.Start(grab ?? GetChildren().OfType<Button>().FirstOrDefault() ?? go);
	}

	/// <summary>Whose picture goes with a name: most of those who wrote have never been seen.</summary>
	private string? Face(string key) => key switch
	{
		"holm" => "wc_reader", "pett" => "wc_sergeant", "voss" => "wc_boy", "opr" => "wc_clerk_c", "pruitt" => "wc_topper", "corry" or "came" => "wc_corry",
		"kraus" => "wc_kraus", "bradford" => "wc_widow", "ellsworth" => "wc_mother_walk", "feeney" => "wc_feeney", "tuttle" => "wc_oldman", "lucia" => "wc_girl", "pell" => "wc_clerk", "marino" => "wc_seamstress", "haviland" => "wc_lady_b", "basin" => "wc_boy", "utica" => "wc_lady_c", "dunphy" => "wc_postman", "round" => "wc_shopgirl", "pillow" => "wc_lady", "pike" => "wc_widow_c", "dora" => "wc_seamstress_c",
		_ => null,
	};

	private void Fates()
	{
		_main.Strips(false);
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who wrote"), 32), 48, 12, 900));
		var all = G.C.Copy.Keys.Where(k => k.StartsWith("fate87:", StringComparison.Ordinal)).Select(k => (Key: k[7..], Item: G.Fate(k))).Where(f => f.Item.Body.Length > 0).ToList();
		// as many as there's room for, with those who only called at the counter the first to go
		foreach (var least in new[] { "round", "utica", "basin", "dunphy", "pike", "dora", "pillow" }) if (all.Count > 15) all.RemoveAll(f => f.Key == least);
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(170f, 640f / rows);
		for (var i = 0; i < all.Count; i++)
		{
			var row = Kit.Row(10);
			var pic = Kit.Picture(Face(all[i].Key) ?? "wc_sack", h - 22);
			pic.CustomMinimumSize = new Vector2(62, h - 22);
			row.AddChild(pic);
			var v = Kit.Column(2);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(all[i].Item.Head, 17));
			v.AddChild(Kit.Roman(all[i].Item.Body, 18));
			row.AddChild(v);
			AddChild(Kit.At(row, 36 + i % 3 * 410, 62 + i / 3 * h, 394, h - 10));
		}
		var on = Kit.Lever(T("THE LAST OF IT ☞"), 420, 60, Last, 24);
		Ring(on);
		AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	private void Last()
	{
		Kit.Clear(this);
		Sfx.Play("stamp");
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(16);
		v.AddChild(Kit.Wood("1887", 60, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Italic(G.Ending87, 26, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"{G.S.Names:#,0} people wrote. You opened {Game.Count(G.S.Opened.Count)} of the letters, and the rack did the others.") + (G.Back == 0 ? "" : Space + F($"{G.Back:#,0} came back.")) + (G.ToldOf.Count == 0 ? "" : Space + (G.ToldOf.Count == 1 ? T("Somebody wrote to you about one more.") : F($"Somebody wrote to you about {Game.Count(G.ToldOf.Count)} more."))), 23, C));
		if (G.GoalText87.Length > 0) v.AddChild(Kit.Roman(G.GoalText87 + Space + F($"There is {Game.Money(G.S.Cash)} in the till."), 23, C));
		AddChild(Kit.At(v, 150, 28, 980));
		AddChild(Kit.At(Kit.Picture("wc_blizzard", 210), 440, 440, 400, 210));
		AddChild(Kit.At(Kit.Italic(T("It’s going to snow. After that the years go by a good deal faster."), 21, C), 170, 654, 940));
		var on = Kit.Lever(T("ON ☞"), 420, 64, _main.NextYear, 26);
		Ring(on);
		AddChild(Kit.At(on, 430, 690, 420, 64));
		var home = Print.Button(T("THE TITLE PAGE"), 15);
		home.Pressed += _main.Leave;
		AddChild(Kit.At(home, 538, 760, 204, 34));
		YearMain.Start(on);
	}
}
