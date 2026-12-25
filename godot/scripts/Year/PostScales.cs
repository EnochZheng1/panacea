using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

// what goes in a paper
public partial class PostScreen
{
	// ---------- the scales ----------

	private void Scales(string? focus, bool tab)
	{
		_body.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 104, 1232, 612));
		var pic = Kit.Picture("wc_scales", 400);
		_body.AddChild(Kit.At(pic, 40, 116, 400, 400));
		var C = HorizontalAlignment.Center;
		Control? grab = null;
		if (G.S.Flags.Contains("white"))
		{
			var g = Math.Max(0, G.Grains);
			_body.AddChild(Kit.At(Kit.Wood(T("The white powder"), 28, C), 440, 118, 380));
			_body.AddChild(Kit.At(Kit.Italic(T("Out of coal tar. It stops a headache in ten minutes. They haven’t looked at what else it stops."), 20, C), 460, 160, 340));
			_body.AddChild(Kit.At(Kit.Wood(g.ToString(), 110, C, wrap: false), 540, 244, 180));
			_body.AddChild(Kit.At(Kit.Italic(g == 1 ? T("grain in each paper") : T("grains in each paper"), 22, C), 460, 384, 340));
			void Step(string text, int by, float x, string key)
			{
				var b = Print.Button(text, 40, sound: "powder");
				b.Disabled = g + by < 1 || g + by > Drugs.Paper;
				b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
				b.Pressed += () => { if (G.Mix("powder", new Dictionary<string, int> { ["white"] = g + by })) { _main.Save(); Draw(key); } };
				_body.AddChild(Kit.At(b, x, 276, 70, 70));
				if (focus == key && !b.Disabled || grab == null && !b.Disabled) grab = b;
			}
			Step("−", -1, 456, "less");
			Step("+", 1, 734, "more");
			var v = Kit.Column(14);
			v.AddChild(Kit.Wood(T("What it will do"), 24));
			var (head, heart, daily) = Game.DoesPowder(g);
			foreach (var (who, says) in new[] { (T("Somebody with a headache"), head), (T("Somebody with a weak heart"), heart), (T("Somebody who takes them every day"), daily) })
			{
				v.AddChild(Kit.Wood(who, 18));
				v.AddChild(Kit.Roman(says, 22));
			}
			_body.AddChild(Kit.At(Kit.Slip(v, 3, 14, Kit.White), 840, 114, 396));
			if (g > 0) _body.AddChild(Kit.At(new OutOfHundred(G.ScalesFor(g)), 840, 470, 396, 230));
		}
		else
		{
			var v = Kit.Column(14);
			v.AddChild(Kit.Wood(T("There’s nothing on the scales"), 28));
			v.AddChild(Kit.Roman(T("You’ve no white powder. You said no to it. Whoever has a headache will have to have the drops, or a kind word, or their quarter back."), 23));
			_body.AddChild(Kit.At(v, 480, 160, 640));
		}
		// what the drops are made of
		var d = G.Drops;
		var w = Kit.Column(6);
		w.AddChild(Kit.Wood(T("The drops"), 22));
		w.AddChild(Kit.Roman(F($"It’s the {G.Short(d)}, boiled down. What it does to a grown man: {Game.Does(d).Man} To an infant: {Game.Does(d).Infant}"), 20));
		_body.AddChild(Kit.At(w, 60, 536, 760));
		var bx = 60f;
		foreach (var r in G.S.Remedies.Where(r => !r.Powder))
		{
			var id = r.Id;
			var b = Print.Button(F($"MIX THE {G.Short(r).ToUpperInvariant()}"), 16);
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			b.Pressed += () => _main.ShowBackRoom(id);
			_body.AddChild(Kit.At(b, bx, 656, 230, 44));
			grab ??= b;
			bx += 242;
		}
		Foot(false);
		if (!tab && grab != null) YearMain.Start(grab);
	}
}

/// <summary>What so many grains come to, out of a hundred of whoever takes them: three bars, and what there's no knowing.</summary>
public partial class OutOfHundred : Control
{
	private readonly ScalesView _s;
	public OutOfHundred(ScalesView s)
	{
		_s = s;
		MouseFilter = MouseFilterEnum.Ignore;
		var y = 0f;
		foreach (var words in new[] { s.StopsWords, s.AgainWords, s.HeartsWords })
		{
			AddChild(Kit.At(Kit.Roman(words, 19), 0, y, 396, 24));
			y += words == s.HeartsWords ? 74 : 50;
		}
		AddChild(Kit.At(Kit.Italic(s.Unknown, 19), 26, y - 2, 370, 24));
	}
	public override void _Draw()
	{
		// (a weak heart is one in a hundred, or five, and wants a longer rule to be seen on)
		foreach (var (y, part) in new[] { (28f, _s.Stops / 100.0), (78f, _s.Again / 100.0), (150f, _s.Hearts / 20.0) })
		{
			DrawRect(new Rect2(0, y, 396, 13), Print.Ink, false, 2);
			DrawRect(new Rect2(2, y + 2, 392 * (float)Math.Clamp(part, 0, 1), 9), Print.Ink);
		}
		Icon.Draw(this, "query", new Vector2(0, 174), 18, Print.Ink, Kit.White);
	}
}
