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
		if (G.S.Phase == Phase.Closed) { Last(); return; }
		Article();
		// what the year was for, and what came of it, before anybody else has his say
		var on = GetChildren().OfType<Button>().LastOrDefault();
		AddChild(new TallyCard(G, 1885, T("MR. PELL HAS WRITTEN IT UP ☞"), () => { if (on != null) YearMain.Start(on); if (_knell) Sfx.After(0.3f, "knell", -6f); }));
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
		_knell = a.Names.Count + a.Nameless > 0;
	}

	private bool _knell;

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
