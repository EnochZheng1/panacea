using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The first morning of 1887, before the shutters are down: what there is to save for, what each of them costs, and what it's for. It has to be said
/// again every year, and nobody can say it for you.
/// </summary>
public partial class AimScreen : Control
{
	private const float Top = 162, High = 560, Wide = 396, Gap = 20;
	private readonly YearMain _main;
	private readonly Control _bench = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private bool _gone;

	public AimScreen(YearMain main)
	{
		_main = main;
		var g = main.G;
		MouseFilter = MouseFilterEnum.Ignore;
		LargePrint.NoFit(this);
		AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(Cutout.Pic("shop_counter", -20, 530, 1320, 1, 0, 0));
		var C = HorizontalAlignment.Center;
		var big = g.Big();
		AddChild(Kit.At(Kit.Wood(big.Short, 36, C, Print.Paper, wrap: false), 40, 68, 1200, 48));
		AddChild(Kit.At(Kit.Italic(big.Line, 23, C, Print.Paper, wrap: false), 40, 116, 1200, 30));
		AddChild(_bench);
		// (whoever's in the street already goes over them)
		if (Motion.Boils) AddChild(Kit.At(new ShadowsOver(620, 1), 0, StripView.High, 1280, 800 - StripView.High));
		AddChild(new Prompter { Away = () => main.HasCard, Digit = n => { if (_bench.GetChildren().OfType<Button>().ElementAtOrDefault(n - 1) is { } b && Cards.Ready(b)) b.EmitSignal(BaseButton.SignalName.Pressed); }, Cards = () => _bench.GetChildren().OfType<Button>(), Hurries = false });
		AddChild(new Settling(main, 0.45));
		var aims = g.Aims();
		var cards = new List<Control>();
		var x = 640 - (Wide * aims.Count + Gap * (aims.Count - 1)) / 2;
		foreach (var a in aims)
		{
			var b = Card(g, a, cards.Count + 1);
			_bench.AddChild(Kit.At(b, x, Top, Wide, High));
			cards.Add(b);
			x += Wide + Gap;
		}
		var c = Cues.On(this);
		Cards.Deal(c, 0.15f, cards);
		c.Go();
		if (cards.Count > 0) YearMain.Start(cards[0]);
	}

	/// <summary>How somebody would have it printed, if he had it to sell: a picture of it, what it is, what he wants for it, and what it's for.</summary>
	private Button Card(Game g, Aim a, int n)
	{
		var b = new Button { FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand, CustomMinimumSize = new Vector2(Wide, High), ClipContents = true };
		b.SetMeta("card", $"{a.Title}, {Game.Cents(a.Cost)} | {a.For}{(a.Note.Length > 0 ? Space + a.Note : "")}");
		foreach (var (state, fill, wide) in new[] { ("normal", Print.Paper, 2), ("hover", Kit.White, 5), ("pressed", Kit.White, 7) }) b.AddThemeStyleboxOverride(state, Print.Box(fill, Print.Ink, wide, 0));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 5;
		b.AddThemeStyleboxOverride("focus", ring);
		b.MouseEntered += () => Sfx.Play("tick", 0, 0.15f);
		b.Pressed += () => Pick(a, b);
		const float pad = 16, w = Wide - 2 * pad;
		var k = w / BoughtPicture.Wide;
		b.AddChild(new BoughtPicture(a.Id, g.Owned(a.Id)) { Position = new Vector2(pad, 40), Size = new Vector2(BoughtPicture.Wide, BoughtPicture.High), Scale = Vector2.One * k });
		var C = HorizontalAlignment.Center;
		var y = 40 + BoughtPicture.High * k + 12;
		void Put(Label l, float h) { l.MouseFilter = MouseFilterEnum.Ignore; b.AddChild(Kit.At(l, pad, y, w, h)); y += h; }
		int px = 27;
		while (px > 19 && Kit.Lines(a.Title, Print.Rye, px, w) > 1) px--;
		Put(Kit.Wood(a.Title, px, C), Kit.Lines(a.Title, Print.Rye, px, w) * (px * 1.3f) + 2);
		Put(Kit.Wood(Game.Cents(a.Cost), 46, C, wrap: false), 62);
		var rule = y; y += 14;
		b.Draw += () => b.DrawRect(new Rect2(pad, rule + 4, w, 1.6f), Print.Ink);
		int For = 25, Note = 22;
		float Tall(string s, Font f, int size) => s.Length == 0 ? 0 : Kit.Lines(s, f, size, w) * f.GetHeight(size) + 6;
		while (For > 18 && y + Tall(a.For, Print.Fell, For) + Tall(a.Note, Print.FellIt, Note) + 10 > High - pad) { For--; Note = Math.Max(LargePrint.Size(17), Note - 1); }
		Put(Kit.Roman(a.For, For), Tall(a.For, Print.Fell, For) + 6);
		if (a.Note.Length > 0) Put(Kit.Italic(a.Note, Note), Tall(a.Note, Print.FellIt, Note));
		// its number: that key takes it
		var no = new Control { Position = new Vector2(Wide - 32, 10), Size = new Vector2(22, 22), MouseFilter = MouseFilterEnum.Ignore };
		no.Draw += () => { no.DrawRect(new Rect2(0, 0, 22, 22), Print.Ink); no.DrawString(Print.Rye, new Vector2(0, 17), n.ToString(), HorizontalAlignment.Center, 22, 15, Print.Paper); };
		b.AddChild(no);
		return b;
	}

	private void Pick(Aim a, Button card)
	{
		if (_gone || !Cards.Ready(card)) return;
		Cues.FinishAll();
		if (!_main.G.Aim(a.Id)) return;
		_gone = true;
		_main.Save();
		Sfx.Play("card");
		Cards.Sweep(_bench, card);
		if (Motion.S(1) <= 0) { _main.Show(); return; }
		Cues.On(this).At(0.55f, _main.Show).Go();
	}
}
