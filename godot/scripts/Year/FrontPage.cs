using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The page. One sheet, no scrolling, and the notice printed beside it; and whatever's in it because of something that the player did has a ring
/// round it, in pencil. What the month came to is on a slip that comes down over it afterwards (<see cref="MonthCard"/>).
/// </summary>
public partial class FrontPage : Control
{
	private readonly Control _sheet;
	private readonly List<(Control Round, float Out)> _mine = new();

	public FrontPage(YearMain main)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		var g = main.G;
		var p = g.Paper!;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		// (it's on the counter)
		AddChild(Cutout.Pic("shop_counter", -20, 640, 1320, 1, 0, 0));
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 24, 64, 1232, 660);
		_sheet = sheet;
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
			var head = Kit.Wood(item.Head.ToUpperInvariant(), 19, C);
			left.AddChild(head);
			if (item.Mine) _mine.Add((head, 7));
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
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 338, 74, 2, 572));

		// the lead
		var mid = Kit.Column(8);
		var lead = Kit.Wood(p.Head.ToUpperInvariant(), Wide(p.Head) > 30 ? 36 : 44, C);
		mid.AddChild(lead);
		if (p.Mine) _mine.Add((lead, 5));
		if (p.Deck.Length > 0) mid.AddChild(Kit.Italic(p.Deck, 23, C));
		Control? picture = null;
		if (p.Cut != null)
		{
			var frame = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
			frame.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 3, 6));
			var high = Wide(p.Head) > 34 ? 222 : 272;
			picture = p.Cut.StartsWith("stage:", StringComparison.Ordinal) ? new Scenery_(p.Cut[6..], high) : Kit.Picture(p.Cut, high);
			frame.AddChild(picture);
			mid.AddChild(frame);
		}
		var body = Kit.Roman(p.Body, Wide(p.Body) > 300 ? 21 : 23);
		mid.AddChild(body);
		sheet.AddChild(Kit.At(mid, 358, 68, 502));
		mid.Ready += () => Fit(mid, 574, picture, body);
		left.Ready += () => Fit(left, 570, null);
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 876, 74, 2, 572));

		// the notices
		var right = Kit.Column(10);
		if (p.Yours is { } ad) right.AddChild(new Notice(g, ad.Remedy, ad.Headline, ad.Claim, ad.Quote, 316, ad.Size == 0 ? 106 : (ad.Quote != null ? 170 : 206) - (ad.Size == 1 ? 40 : 0), ad.Size == 0 ? 0.74f : ad.Size == 1 ? 0.84f : 0.96f));
		else right.AddChild(Kit.Slip(Kit.Italic(T("This space was not taken."), 20, C), 2, 30));
		var rival = Kit.Roman(p.Feeney, 18, C);
		right.AddChild(Kit.Slip(rival, 3, 10));
		sheet.AddChild(Kit.At(right, 892, 72, 316));
		right.Ready += () => Fit(right, 574, (right.GetChild(0) as Notice)?.Cut, rival);

		// and what's alive beside it: the print keeps still
		if (Motion.Boils) { AddChild(Kit.At(new ShadowsOver(), 24, 64, 1232, 660)); AddChild(new FlyOn(new Rect2(50, 90, 1180, 610))); }
		AddChild(new CatBy(66, 797, 150));

		// what it came to is for the slip to say
		var next = g.S.Month is Game.LastMonth or Game.Last86 or Game.Last87 ? T("THE LAST DAY OF THE YEAR ☞") : $"{Next(g)} ☞";
		void Turn() { Sfx.Play("leaf"); main.Strip.Held = false; main.Door = null; g.Turn(); main.Show(); }
		var levers = new List<Button>();
		void On()
		{
			if (_slip != null) return;
			// (what's under the slip can't be pressed, and nobody's to think it can)
			foreach (var b in levers) b.Visible = false;
			// an evening first, if there's one; and to go to bed is only to turn the page
			main.Sound("slip");
			AddChild(_slip = new MonthCard(main, g.HasEvening ? T("SHUT UP FOR THE NIGHT ☞") : next, () => { if (g.HasEvening) main.ShowEvening(Turn); else Turn(); }));
		}
		var on = Kit.Lever(T("WHAT IT CAME TO ☞"), 400, 54, On, 23);
		AddChild(Kit.At(on, 856, 734, 400, 54));
		levers.Add(on);
		YearMain.Start(on);
		// (it came up by itself: whoever was still tapping at the press hasn't asked for what's next)
		AddChild(new Settling(main, 0.6, on));
		// (a script that knows the first beta goes straight on, as it did)
		if (Rehearsal.Scripted)
		{
			var past = Print.Button(next, 14);
			past.Pressed += Turn;
			AddChild(Kit.At(past, 24, 746, 330, 34));
			levers.Add(past);
		}
		SoundCues.Page(g);
	}

	private MonthCard? _slip;

	public override void _Ready()
	{
		if (Motion.S(1) <= 0) { Ring(1); return; }
		// it's thrown down on the counter: the press lets go of it at just this size, and this much askew
		_sheet.PivotOffset = _sheet.Size / 2;
		var c = Cues.On(this);
		c.Over(0, 0.3f, f => { _sheet.Scale = Vector2.One * (1.16f - 0.16f * f); _sheet.RotationDegrees = -3.4f * (1 - f); });
		c.At(0.5f, () => Ring(0));
		c.Go();
	}

	/// <summary>A pencil goes round whatever came of the player's own doing.</summary>
	private void Ring(float now)
	{
		foreach (var (what, wide) in _mine) if (IsInstanceValid(what) && what.IsInsideTree()) _sheet.AddChild(new Pencil(what, wide, now));
		_mine.Clear();
	}

	/// <summary>Once round something, with a soft pencil, a little past where it began.</summary>
	private sealed partial class Pencil : Control
	{
		private readonly Control _of;
		private readonly float _out;
		private float _f;
		private int _still;
		public Pencil(Control of, float wide, float now) { _of = of; _out = wide; _f = now; MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Process(double delta)
		{
			// (the columns take a few frames to settle)
			if (_f >= 1 && _still++ > 20) return;
			_f = Math.Min(1, _f + (float)delta / Math.Max(0.01f, Motion.S(0.55f)));
			QueueRedraw();
		}
		public override void _Draw()
		{
			if (!IsInstanceValid(_of) || !_of.IsInsideTree()) return;
			var at = GetGlobalTransform().AffineInverse() * _of.GetGlobalRect().Position;
			var r = new Rect2(at, _of.Size).Grow(_out);
			var text = _of is Label l ? Math.Min(r.Size.X, Print.Rye.GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X + 34) : r.Size.X;
			var (cx, cy, rx, ry) = (r.GetCenter().X, r.GetCenter().Y, text / 2 + 2, r.Size.Y / 2 + 3);
			var pts = new List<Vector2>();
			for (var i = 0; i <= 80 * _f; i++)
			{
				var a = -2.3f + i / 80f * (MathF.Tau + 0.55f);
				// not quite an oval, and it doesn't quite meet
				var k = 1 + 0.05f * MathF.Sin(a * 2 + 0.7f) + 0.028f * i / 80f;
				float Side(float v, float p) => MathF.Sign(v) * MathF.Pow(Math.Abs(v), p);
				pts.Add(new Vector2(cx + rx * k * Side(MathF.Cos(a), 0.62f), cy + ry * k * Side(MathF.Sin(a), 0.74f)));
			}
			if (pts.Count < 2) return;
			DrawPolyline(pts.ToArray(), new Color("4a4644", 0.62f), 2.6f, true);
			DrawPolyline(pts.Select(p => p + new Vector2(0.8f, 0.7f)).ToArray(), new Color("4a4644", 0.3f), 1.2f, true);
		}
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

/// <summary>A piece of the shop's own scenery, cut down to the size of a picture in the paper.</summary>
public partial class Scenery_ : Control
{
	private readonly Rect2 _view;
	private readonly List<(string Art, float X, float Y, float W)> _all;

	public Scenery_(string name, float high)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(0, high);
		ClipContents = true;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		const string wall = "shop_wall", counter = "shop_counter";
		// where the shop's own pieces stand on its own stage, and how much of that is in the picture
		(_view, _all) = name switch
		{
			"door" => (new Rect2(886, 74, 330, 404), new List<(string, float, float, float)> { (wall, -20, 0, 1320), ("shop_door", 976, 129, 136), ("shop_bell", 1046, 82, 62), ("shop_lamp", 904, 58, 80) }),
			"window" => (new Rect2(30, 74, 404, 366), new List<(string, float, float, float)> { ("street_far", 20, 120, 620), (wall, -20, 0, 1320), ("shop_muntins", 40, 82, 384) }),
			"stove" => (new Rect2(1084, 60, 196, 440), new List<(string, float, float, float)> { (wall, -20, 0, 1320), ("shop_stove", 1164, 40, 120) }),
			"till" => (new Rect2(1086, 420, 194, 150), new List<(string, float, float, float)> { (wall, -20, 0, 1320), (counter, -20, 538, 1320), ("till", 1132, 440, 128), ("till_drawer", 1152, 511, 88) }),
			"still" => (new Rect2(-20, 350, 270, 232), new List<(string, float, float, float)> { (wall, -20, 0, 1320), ("still", -52, 356, 214), (counter, -20, 538, 1320) }),
			"lamp" => (new Rect2(712, 50, 240, 180), new List<(string, float, float, float)> { (wall, -20, 0, 1320), ("shop_lamp", 792, 58, 80) }),
			"beds" => (new Rect2(0, 0, 480, 250), new List<(string, float, float, float)> { ("bed_far_back", 6, 14, 470), ("bed_far_front", 6, 14, 470), ("bed_near_back", 76, 62, 330), ("bed_near_front", 76, 62, 330) }),
			"press" => (new Rect2(60, 0, 680, 712), new List<(string, float, float, float)> { ("press_bed", 120, 470, 560), ("press_platen", 0, 236, 800), ("press_frame", 0, 0, 800), ("press_bar", 330, 330, 450) }),
			_ => (new Rect2(-8, 0, 166, 130), new List<(string, float, float, float)> { ("infant_asleep", 38, 22, 78), ("cradle", 0, 10, 150) }),
		};
	}

	public override void _Draw()
	{
		var k = Math.Min(Size.X / _view.Size.X, Size.Y / _view.Size.Y);
		var from = new Vector2((Size.X - _view.Size.X * k) / 2, (Size.Y - _view.Size.Y * k) / 2);
		var frame = new Rect2(from, _view.Size * k);
		foreach (var (art, x, y, w) in _all)
		{
			if (!Cutout.Has(art)) continue;
			var t = Cutout.Art(art);
			var at = new Rect2(from + (new Vector2(x, y) - _view.Position) * k, new Vector2(w, w * t.GetHeight() / t.GetWidth()) * k);
			// only as much of it as is in the picture
			var on = at.Intersection(frame);
			if (on.Size.X <= 0 || on.Size.Y <= 0) continue;
			var s = new Vector2(t.GetWidth(), t.GetHeight()) / at.Size;
			DrawTextureRectRegion(t, on, new Rect2((on.Position - at.Position) * s, on.Size * s));
		}
	}
}

/// <summary><c>--try-scenery</c>: every picture of that sort that the paper may ask for, side by side.</summary>
public partial class SceneryShow : Control
{
	public SceneryShow()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		var i = 0;
		foreach (var name in Edition.Scenery)
		{
			var (x, y) = (20 + i % 5 * 252, 70 + i / 5 * 360);
			AddChild(Kit.At(Kit.Slip(new Scenery_(name, 272), 3, 6, Kit.White), x, y, 240, 290));
			AddChild(Kit.At(Kit.Italic(name, 20, HorizontalAlignment.Center), x, y + 300, 240, 26));
			i++;
		}
	}
}
