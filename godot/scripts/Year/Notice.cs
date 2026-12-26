using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>An advertisement as it is printed, on the desk, on the page and in Mr. Pell's article.</summary>
public partial class Notice : PanelContainer
{
	/// <summary>Its picture, which is the first thing to give way when the page is full.</summary>
	public readonly TextureRect Cut;

	public Notice(Game g, string? remedy, string? headline, string? claim, string? quote, float width, float picture, float scale = 1f, string? bottle = null)
	{
		AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, scale > 0.7f ? 4 : 3, (int)(14 * scale)));
		CustomMinimumSize = new Vector2(width, 0);
		MouseFilter = MouseFilterEnum.Ignore;
		int S(float px) => Math.Max(13, (int)(px * scale));
		var v = Kit.Column((int)(7 * scale));
		v.Alignment = BoxContainer.AlignmentMode.Center;
		var C = HorizontalAlignment.Center;
		var h = headline == null ? null : g.C.LineBy[headline];
		var text = h == null ? "" : g.LineText(h);
		if (h != null)
		{
			var size = S(Wide(text) > 34 ? 25 : Wide(text) > 22 ? 30 : 38);
			v.AddChild(Kit.Wood(DeskArt.Breathe(text, Print.Rye, size, width - 2 * (int)(14 * scale) - 2, 4), size, C));
		}
		else v.AddChild(Kit.Italic(T("Your headline"), S(24), C, new Color(Print.Ink, 0.5f)));
		v.AddChild(Print.Rule(2f, 0));
		var audience = h == null || h.Audience == "" ? "everyone" : h.Audience;
		v.AddChild(Cut = Kit.Picture(CutOf(audience, headline, bottle ?? remedy), picture));
		if (claim != null) v.AddChild(Kit.Wood(g.LineText(g.C.LineBy[claim]).ToUpperInvariant(), S(21), C));
		else v.AddChild(Kit.Italic(T("What you promise"), S(20), C, new Color(Print.Ink, 0.5f)));
		if (quote != null)
		{
			var q = g.C.LineBy[quote];
			v.AddChild(Kit.Italic($"“{g.LineText(q)}”", S(20), C));
			v.AddChild(Kit.Roman("—" + q.Signed, S(16), C));
		}
		if (remedy != null && g.Remedy(remedy) is { } r)
		{
			v.AddChild(Print.Rule(1.4f, 0));
			v.AddChild(Kit.Wood(r.Name.ToUpperInvariant(), S(20), C));
			v.AddChild(Kit.Roman(Terms(g, r), S(17), C));
		}
		AddChild(v);
	}

	/// <summary>The picture in it. It's a stock cut, and it's nobody that anybody knows, except where the line is somebody's own.</summary>
	public static string CutOf(string audience, string? headline, string? remedy) => headline switch
	{
		"h_hair" => "wc_oldman_b",
		"h_funerals" => "wc_death",
		"h_welcome" => "wc_proprietor",
		"h_chest" => "wc_seamstress_c",
		"h_belt" => "wc_seamstress_b",
		"h_child" or "h_two" => "wc_mother_walk",
		"h_summer" or "h_boil" => "wc_mother_c",
		"h_stand" => "wc_shopgirl",
		"h_liberty" => "wc_liberty",
		"h_bride" => "wc_lady",
		"h_aunt" => "wc_lady_c",
		"h_exposed" or "h_plate" or "h_year" => "wc_proprietor",
		_ => audience switch { "mothers" => "wc_mother_b", "workers" => "wc_longshoreman", "nerves" => "wc_clerk_b", "cough" => "wc_driver", _ => WardMap.Cut(remedy ?? "panacea") },
	};

	/// <summary>The line under the name: what it costs, and where it's to be had.</summary>
	public static string Terms(Game g, Remedy r) => g.Year == 1887 ? F($"{r.Price}c., by post. Tell the doctor everything.") : F($"{r.Price}c. At the sign of the green bottle.");
}
