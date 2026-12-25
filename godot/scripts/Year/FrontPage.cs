using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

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
		sheet.AddChild(Kit.At(Kit.Wood(T("THE BOWERY GAZETTE"), 40, C), 0, 2, 1232));
		sheet.AddChild(Kit.At(Kit.Roman(F($"NEW-YORK, {p.Date.ToUpperInvariant()}."), 17), 24, 18, 330));
		sheet.AddChild(Kit.At(Kit.Roman(T("FIVE CENTS."), 17, HorizontalAlignment.Right), 1008, 18, 200));
		sheet.AddChild(Kit.At(Print.Rule(), 24, 56, 1184));

		// the left column: the dead, and the small news
		var left = Kit.Column(8);
		left.AddChild(Kit.Wood(T("DEATHS."), 21, C));
		if (p.Dead.Count == 0) left.AddChild(Kit.Italic(T("None at this shop."), 18, C));
		foreach (var d in p.Dead.Take(7)) left.AddChild(Kit.Roman(d, p.Dead.Count > 4 ? 17 : 20));
		if (p.Dead.Count > 7) left.AddChild(Kit.Roman(F($"And {Game.Count(p.Dead.Count - 7)} more."), 17));
		left.AddChild(Print.Rule(1.4f, 0));
		foreach (var item in p.Items.Take(p.Dead.Count > 4 ? 1 : 2))
		{
			left.AddChild(Kit.Wood(item.Head.ToUpperInvariant(), 19, C));
			left.AddChild(Kit.Roman(item.Body, 19));
		}
		var i = p.City.IndexOf(T(".—"), StringComparison.Ordinal);
		if (i > 0) left.AddChild(Kit.Wood(p.City[..i] + Dot, 16, C));
		left.AddChild(Kit.Roman(i > 0 ? p.City[(i + T(".—").Length)..] : p.City, 19));
		if (p.Items.Count < 2 && p.Dead.Count < 3)
		{
			left.AddChild(Print.Rule(1.4f, 0));
			left.AddChild(Kit.Wood(T("PERSONAL."), 19, C));
			left.AddChild(Kit.Italic(g.Monthly("personal"), 20));
		}
		sheet.AddChild(Kit.At(left, 24, 72, 300));
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 338, 74, 2, 620));

		// the lead
		var mid = Kit.Column(8);
		mid.AddChild(Kit.Wood(p.Head.ToUpperInvariant(), Wide(p.Head) > 30 ? 36 : 44, C));
		if (p.Deck.Length > 0) mid.AddChild(Kit.Italic(p.Deck, 23, C));
		TextureRect? picture = null;
		if (p.Cut != null)
		{
			var frame = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
			frame.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 3, 6));
			picture = Kit.Picture(p.Cut, Wide(p.Head) > 34 ? 262 : 318);
			frame.AddChild(picture);
			mid.AddChild(frame);
		}
		var body = Kit.Roman(p.Body, Wide(p.Body) > 300 ? 21 : 23);
		mid.AddChild(body);
		sheet.AddChild(Kit.At(mid, 358, 68, 502));
		mid.Ready += () => Fit(mid, 622, picture, body);
		left.Ready += () => Fit(left, 618, null);
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 876, 74, 2, 620));

		// the notices
		var right = Kit.Column(10);
		if (p.Yours is { } ad) right.AddChild(new Notice(g, ad.Remedy, ad.Headline, ad.Claim, ad.Quote, 316, ad.Size == 0 ? 110 : (ad.Quote != null ? 190 : 230) - (ad.Size == 1 ? 40 : 0), ad.Size == 0 ? 0.74f : ad.Size == 1 ? 0.84f : 0.96f));
		else right.AddChild(Kit.Slip(Kit.Italic(T("This space was not taken."), 20, C), 2, 30));
		var rival = Kit.Roman(p.Feeney, 18, C);
		right.AddChild(Kit.Slip(rival, 3, 10));
		sheet.AddChild(Kit.At(right, 892, 72, 316));
		right.Ready += () => Fit(right, 622, (right.GetChild(0) as Notice)?.Cut, rival);

		// the till, on the black
		var till = Kit.Column(0);
		// (a long line is set smaller, so that it stops short of the lever)
		var pt = p.Till.Count > 2 ? 17 : 19;
		float Long(int at) => p.Till.Max(l => Print.FellIt.GetStringSize(l, HorizontalAlignment.Left, -1, LargePrint.Size(at)).X);
		while (pt > 14 && Long(pt) > 636) pt--;
		foreach (var line in p.Till) till.AddChild(Kit.Italic(line, pt, color: Print.Paper, wrap: Long(pt) > 636));
		var tl = main.TopLine("", dark: true);
		tl.OffsetTop = 738; tl.OffsetLeft = 24; tl.OffsetRight = -1080;
		AddChild(tl);
		AddChild(Kit.At(till, 206, Long(pt) > 636 && p.Till.Count > 2 ? 716 : p.Till.Count > 2 || Long(pt) > 636 ? 722 : 732, 638));
		var on = Kit.Lever(g.S.Month is Game.LastMonth or Game.Last86 or Game.Last87 ? T("THE LAST DAY OF THE YEAR ☞") : $"{Next(g)} ☞", 400, 58, () => { main.Door = null; g.Turn(); main.Show(); Sfx.Play("leaf"); }, g.Step > 1 ? 18 : 21);
		AddChild(Kit.At(on, 856, 730, 400, 58));
		YearMain.Start(on);
		if (p.Dead.Count > 0 && p.Head.Length > 0) Sfx.After(0.9f, "knell");
		Sfx.Play("paper_lands");
	}

	/// <summary>Keeps a column on the sheet: the picture gives way first, and then the last of the small news.</summary>
	private static async void Fit(Control column, float most, Control? picture, Label? small = null)
	{
		for (var i = 0; i < 12; i++)
		{
			if (!IsInstanceValid(column) || !column.IsInsideTree()) return;
			await column.ToSignal(column.GetTree(), SceneTree.SignalName.ProcessFrame);
			if (!IsInstanceValid(column) || !column.IsInsideTree()) return;
			if (i < 3) continue;
			var over = column.GetCombinedMinimumSize().Y - most;
			if (over <= 0) return;
			if (picture != null && picture.CustomMinimumSize.Y > 130) picture.CustomMinimumSize = new Vector2(0, Math.Max(130, picture.CustomMinimumSize.Y - over));
			else if (small != null && small.GetThemeFontSize("font_size") > 17) small.AddThemeFontSizeOverride("font_size", small.GetThemeFontSize("font_size") - 1);
			else if (column.GetChildCount() > 2) Drop(column);
		}
	}

	/// <summary>Takes the last piece of small news off a column, and its heading with it.</summary>
	private static void Drop(Control column)
	{
		void Off() { var last = column.GetChild(column.GetChildCount() - 1); column.RemoveChild(last); last.QueueFree(); }
		Off();
		while (column.GetChildCount() > 2 && column.GetChild(column.GetChildCount() - 1) is var end && (end is not Label l || l.GetThemeFont("font") == Print.Rye)) Off();
	}

	private static string Next(Game g)
	{
		string Name(int on) => T(Game.MonthNames[Game.Of(g.S.Month + on)]).ToUpperInvariant();
		return g.Step switch { 3 => T("THE NEXT QUARTER"), 2 => F($"ON TO {Name(1)} AND {Name(2)}"), _ => F($"ON TO {Name(1)}") };
	}
}
