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
		Rehearsal.Begin(main);
		var g = main.G;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("What went before"), 34), 48, 12, 700));
		AddChild(Kit.At(Kit.Italic(T("Somebody else had the shop until now. He was kinder than most. These are the people he’s left you."), 20), 48, 58, 1180));
		// they're brought on, one after another, as the other man left them
		var all = g.Before().Where(x => x.Item.Body.Length > 0).Select(x => new EndCall.One(Face(g, x.Key), x.Item.Head, x.Item.Body, g.S.People.ContainsKey(x.Key) ? Body.Of(g, x.Key) : Body.Well)).ToList();
		AddChild(new EndCall(all, 94, 610, 200));
		AddChild(new Prompter { Away = () => main.HasCard, Cards = () => GetChildren().OfType<Button>() });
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
