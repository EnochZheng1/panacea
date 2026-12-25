using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>Who made what: the typefaces, the engine, and their licences.</summary>
public partial class SmallPrint : Control
{
	public SmallPrint(YearMain main)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(860, 0);
		v.AddChild(Kit.Wood(T("THE SMALL PRINT"), 30, HorizontalAlignment.Center));
		var w = Kit.Column(10);
		w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		w.AddChild(Kit.Roman(F($"Panacea, {TitleScreen.Version}. Every person and every firm in it is made up, and so is every medicine. The recipes are not: things like them were sold over the counter, with no law to say what was in them, until the thirtieth of June, 1906."), 20));
		w.AddChild(Kit.Roman(T("The type is IM Fell English, by Igino Marini; Rye, by Nicole Fally; figures from Liberation Serif; and, for Chinese, faces cut from Noto Serif SC and LXGW WenKai. All of them are under the SIL Open Font License. The game runs on the Godot Engine, whose licence follows."), 20));
		w.AddChild(Kit.Roman(T("The music is our own, but for “Silent Night”, in December, which is Franz Gruber’s (1818). It’s played on FluidR3 GM, by Frank Wen (MIT). Nobody was recorded for the voices: they’re worked out from the letters of what’s said. Some of the bottles, doors, paper and coins are other people’s recordings, given to everybody (CC0): artisticdude, AntumDeluge, BMacZero, Luckius, PagDev, qubodup, rubberduck, Spring Spring, StarNinjas, Vehicle, Ylmir."), 20));
		w.AddChild(Print.Rule(1.4f, 0));
		w.AddChild(Kit.Roman(Engine.GetLicenseText(), 17));
		// the way into the game that came before this one
		var old = Print.Button(T("THE SANDBOX: AN EARLIER GAME, IN ENGLISH ONLY"), 14);
		old.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		old.Pressed += main.Sandbox;
		w.AddChild(old);
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(860, 440) };
		sc.AddChild(w);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
		var shut = Print.Button(T("SHUT IT"), 19, solid: true);
		shut.CustomMinimumSize = new Vector2(0, 46);
		shut.Pressed += main.CloseCard;
		v.AddChild(shut);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 26, Kit.White));
		AddChild(c);
		YearMain.Start(shut);
	}
}
