using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>What went before: who everybody is, and what's been done about them, for somebody who comes in on a later year.</summary>
public partial class Before : Control
{
	public Before(YearMain main, Action done)
	{
		var g = main.G;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("What went before"), 34), 48, 12, 700));
		AddChild(Kit.At(Kit.Italic(T("Somebody else had the shop until now. He was kinder than most. These are the people he’s left you."), 20), 48, 58, 1180));
		var all = g.Before().Where(x => x.Item.Body.Length > 0).ToList();
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(200f, 610f / rows);
		for (var i = 0; i < all.Count; i++)
		{
			var row = Kit.Row(10);
			var pic = Kit.Picture(Face(g, all[i].Key), Math.Min(150, h - 18));
			pic.CustomMinimumSize = new Vector2(64, Math.Min(150, h - 18));
			row.AddChild(pic);
			var v = Kit.Column(2);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(all[i].Item.Head, 17));
			v.AddChild(Kit.Roman(all[i].Item.Body, 18));
			row.AddChild(v);
			AddChild(Kit.At(row, 36 + i % 3 * 412, 94 + i / 3 * h, 396, h - 8));
		}
		var on = Kit.Lever(T("TO THE SHOP ☞"), 420, 60, done, 24);
		on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	private static string Face(Game g, string key) => key switch
	{
		"ellsworth" => Kit.Ellsworth(g),
		"round" => "wc_weiss",
		"goal" => g.Goal == "ward" ? "wc_lady_c" : g.Goal == "works" ? "wc_carpenter" : "wc_oldman_b",
		"phil" => "wc_philadelphia",
		"post" => "wc_bunce",
		_ => g.C.CastBy[key].Cut,
	};
}
