using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>The page: what the month came to. One sheet, no scrolling, and the notice printed beside it.</summary>
public partial class FrontPage : Control
{
	public FrontPage(YearMain main)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		var g = main.G;
		var p = g.Paper!;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 24, 12, 1232, 706);
		sheet.AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(sheet);
		var C = HorizontalAlignment.Center;
		sheet.AddChild(Kit.At(Kit.Wood("THE BOWERY GAZETTE", 40, C), 0, 2, 1232));
		sheet.AddChild(Kit.At(Kit.Roman($"NEW-YORK, {p.Date.ToUpperInvariant()}.", 17), 24, 18, 330));
		sheet.AddChild(Kit.At(Kit.Roman("FIVE CENTS.", 17, HorizontalAlignment.Right), 1008, 18, 200));
		sheet.AddChild(Kit.At(Print.Rule(), 24, 56, 1184));

		// the left column: the dead, and the small news
		var left = Kit.Column(8);
		left.AddChild(Kit.Wood("DEATHS.", 21, C));
		if (p.Dead.Count == 0) left.AddChild(Kit.Italic("None at this shop.", 18, C));
		foreach (var d in p.Dead.Take(7)) left.AddChild(Kit.Roman(d, p.Dead.Count > 4 ? 17 : 20));
		if (p.Dead.Count > 7) left.AddChild(Kit.Roman($"And {Game.Count(p.Dead.Count - 7)} more.", 17));
		left.AddChild(Print.Rule(1.4f, 0));
		foreach (var item in p.Items.Take(p.Dead.Count > 4 ? 1 : 2))
		{
			left.AddChild(Kit.Wood(item.Head, 19, C));
			left.AddChild(Kit.Roman(item.Body, 19));
		}
		var i = p.City.IndexOf(".—", StringComparison.Ordinal);
		left.AddChild(Kit.Wood(p.City[..i] + ".", 16, C));
		left.AddChild(Kit.Roman(p.City[(i + 2)..], 19));
		if (p.Items.Count < 2 && p.Dead.Count < 3)
		{
			left.AddChild(Print.Rule(1.4f, 0));
			left.AddChild(Kit.Wood("PERSONAL.", 19, C));
			left.AddChild(Kit.Italic(g.C.Copy["personal"][g.S.Month - 1], 20));
		}
		sheet.AddChild(Kit.At(left, 24, 72, 300));
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 338, 74, 2, 620));

		// the lead
		var mid = Kit.Column(8);
		mid.AddChild(Kit.Wood(p.Head.ToUpperInvariant(), p.Head.Length > 30 ? 36 : 44, C));
		if (p.Deck.Length > 0) mid.AddChild(Kit.Italic(p.Deck, 23, C));
		if (p.Cut != null)
		{
			var frame = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
			frame.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 3, 6));
			frame.AddChild(Kit.Picture(p.Cut, p.Head.Length > 34 ? 262 : 318));
			mid.AddChild(frame);
		}
		mid.AddChild(Kit.Roman(p.Body, p.Body.Length > 300 ? 21 : 23));
		sheet.AddChild(Kit.At(mid, 358, 68, 502));
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 876, 74, 2, 620));

		// the notices
		var right = Kit.Column(10);
		if (p.Yours is { } ad) right.AddChild(new Notice(g, ad.Remedy, ad.Headline, ad.Claim, ad.Quote, 316, ad.Size == 0 ? 110 : (ad.Quote != null ? 190 : 230) - (ad.Size == 1 ? 40 : 0), ad.Size == 0 ? 0.74f : ad.Size == 1 ? 0.84f : 0.96f));
		else right.AddChild(Kit.Slip(Kit.Italic("This space was not taken.", 20, C), 2, 30));
		right.AddChild(Kit.Slip(Kit.Roman(p.Feeney, 18, C), 3, 10));
		sheet.AddChild(Kit.At(right, 892, 72, 316));

		// the till, on the black
		var till = Kit.Column(0);
		foreach (var line in p.Till) till.AddChild(Kit.Italic(line, p.Till.Count > 2 ? 17 : 19, color: Print.Paper, wrap: false));
		var tl = main.TopLine("", dark: true);
		tl.OffsetTop = 738; tl.OffsetLeft = 24; tl.OffsetRight = -1080;
		AddChild(tl);
		AddChild(Kit.At(till, 206, p.Till.Count > 2 ? 722 : 732, 620));
		var on = Kit.Lever(g.S.Month == Game.LastMonth ? "THE LAST DAY OF THE YEAR ☞" : $"{Next(g)} ☞", 400, 58, () => { Sfx.Play("page"); g.Turn(); main.Show(); }, 21);
		AddChild(Kit.At(on, 856, 730, 400, 58));
		YearMain.Start(on);
		if (p.Dead.Count > 0 && p.Head.Length > 0) Sfx.After(0.5f, "knell", -8f);
	}

	private static string Next(Game g)
	{
		var names = new[] { "JANUARY", "FEBRUARY", "MARCH", "APRIL", "MAY", "JUNE", "JULY", "AUGUST", "SEPTEMBER", "OCTOBER", "NOVEMBER", "DECEMBER" };
		return "ON TO " + names[g.S.Month];
	}
}
