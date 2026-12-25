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
		var page = new ScalesPage(_main);
		_body.AddChild(page);
		// what the drops are made of
		var d = G.Drops;
		var w = Kit.Column(6);
		w.AddChild(Kit.Wood(T("The drops"), 22));
		w.AddChild(Kit.Roman(F($"It’s the {G.Short(d)}, boiled down. What it does to a grown man: {Game.Does(d).Man} To an infant: {Game.Does(d).Infant}"), 19));
		_body.AddChild(Kit.At(w, 48, 540, 640));
		var bx = 48f;
		Control? grab = page.First;
		foreach (var r in G.S.Remedies.Where(r => !r.Powder))
		{
			var id = r.Id;
			var b = Print.Button(F($"MIX THE {G.Short(r).ToUpperInvariant()}"), 15);
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			b.Pressed += () => _main.ShowBackRoom(id);
			_body.AddChild(Kit.At(b, bx, 660, 208, 42));
			grab ??= b;
			bx += 218;
		}
		Foot(false);
		if (!tab && grab != null) YearMain.Start(grab);
	}
}

/// <summary>
/// The white powder, on a pair of scales: a grain more, or a grain less, and the beam goes over; and the three that it's for, who answer it
/// before there's a word to read. It's set once, and only what's different moves.
/// </summary>
public partial class ScalesPage : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;
	private readonly Balance _scales = new();
	private readonly Label _number = Kit.Wood("", 100, HorizontalAlignment.Center, wrap: false), _unit = Kit.Italic("", 21, HorizontalAlignment.Center);
	private readonly Puppet[] _who = new Puppet[3];
	private readonly Label[] _says = new Label[3];
	private readonly OutOfHundred? _bars;
	private readonly Button? _less, _more;
	/// <summary>What the keyboard begins at.</summary>
	public Control? First => _more is { Disabled: false } ? _more : _less;

	public ScalesPage(YearMain main)
	{
		_main = main;
		AnchorRight = 1; AnchorBottom = 1;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 24, 104, 1232, 612));
		AddChild(_scales);
		var C = HorizontalAlignment.Center;
		if (!G.S.Flags.Contains("white"))
		{
			_scales.Set(0, true);
			var no = Kit.Column(14);
			no.AddChild(Kit.Wood(T("There’s nothing on the scales"), 28));
			no.AddChild(Kit.Roman(T("You’ve no white powder. You said no to it. Whoever has a headache will have to have the drops, or a kind word, or their quarter back."), 23));
			AddChild(Kit.At(no, 480, 160, 640));
			return;
		}
		AddChild(Kit.At(Kit.Wood(T("The white powder"), 27, C), 416, 116, 288));
		AddChild(Kit.At(Kit.Italic(T("Out of coal tar. It stops a headache in ten minutes. They haven’t looked at what else it stops."), 19, C), 424, 156, 272));
		AddChild(Kit.At(_number, 490, 262, 140));
		AddChild(Kit.At(_unit, 430, 392, 260));
		Button Step(string text, int by, float x)
		{
			var b = Print.Button(text, 40, sound: "powder");
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			b.Pressed += () => Grain(by);
			AddChild(Kit.At(b, x, 290, 66, 66));
			return b;
		}
		_less = Step("−", -1, 424);
		_more = Step("+", 1, 630);

		// the three
		var slip = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		slip.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 3, 0));
		AddChild(Kit.At(slip, 712, 116, 528, 328));
		AddChild(Kit.At(Kit.Wood(T("What it will do"), 22, wrap: false), 728, 124, 400, 28));
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 716, 288, 520, 2));
		LargePrint.NoFit(slip);
		var cuts = new[] { "wc_clerk_b", "wc_seamstress_c", "wc_oldman_b" };
		var names = new[] { T("Somebody with a headache"), T("Somebody with a weak heart"), T("Somebody who takes them every day") };
		for (var i = 0; i < 3; i++)
		{
			var x = 724 + i * 173f;
			AddChild(_who[i] = new Puppet(cuts[i], 136, new Vector2(x + 82, 290)));
			AddChild(Kit.At(Kit.Wood(names[i], 15), x, 293, 166, 54));
			AddChild(Kit.At(_says[i] = Kit.Roman("", 18), x, 346, 166, 94));
		}
		AddChild(Kit.At(_bars = new OutOfHundred(G.ScalesFor(Math.Max(1, G.Grains)), 520), 716, 456, 520, 250));
		Tell(true);
	}

	private void Grain(int by)
	{
		var g = Math.Max(0, G.Grains) + by;
		if (g < 1 || g > Drugs.Paper || !G.Mix("powder", new Dictionary<string, int> { ["white"] = g })) return;
		_main.Save();
		_scales.Sift(by);
		Tell(false);
		// (a button that's come to its end lets go of the keyboard)
		var on = by > 0 ? _more! : _less!;
		if (on.Disabled) YearMain.Start(by > 0 ? _less! : _more!);
	}

	private void Tell(bool now)
	{
		var g = Math.Max(0, G.Grains);
		_number.Text = g.ToString();
		_unit.Text = g == 1 ? T("grain in each paper") : T("grains in each paper");
		_less!.Disabled = g < 2; _more!.Disabled = g >= Drugs.Paper;
		var (head, heart, daily) = Game.DoesPowder(g);
		var says = new[] { head, heart, daily };
		for (var i = 0; i < 3; i++)
		{
			for (var size = LargePrint.Pick(18, 19, 20); size > 13; size--)
			{
				_says[i].AddThemeFontSizeOverride("font_size", size);
				_says[i].Text = says[i];
				if (_says[i].GetThemeFont("font").GetMultilineStringSize(says[i], HorizontalAlignment.Left, 164, size).Y <= 94) break;
			}
		}
		// his head; her heart, which goes slower, and stops; and somebody who can't be without them, and is a bad color
		(_who[0].Life, _who[0].Lids, _who[0].Sad) = g < 4 ? (0.8f, 0.35f, true) : g < 8 ? (1.1f, 0f, false) : (0.35f, 0.6f, false);
		(_who[1].Life, _who[1].Lids) = g < 4 ? (0.8f, 0.1f) : g < 5 ? (0.55f, 0.45f) : g < 6 ? (0.4f, 0.6f) : g < 8 ? (0.15f, 0.9f) : (0f, 1f);
		(_who[2].Life, _who[2].Lids, _who[2].Tone) = g < 4 ? (1f, 0f, 1f) : g < 6 ? (0.85f, 0.15f, 0.9f) : g < 8 ? (0.6f, 0.4f, 0.72f) : (0.4f, 0.6f, 0.55f);
		_who[2].Tremor = !Motion.Boils ? 0 : g < 4 ? 0 : g < 6 ? 0.5f : 1.1f;
		if (!now && Motion.Now != Motion.Level.None)
		{
			if (g is 4 or 6 or 8) _who[g == 4 ? 0 : g == 6 ? 2 : 1].React(g == 4 ? Mood.Glad : g == 6 ? Mood.Shock : Mood.Ill);
			else if (g < 8) _who[1].Look(new Vector2(-1, 0.2f));
		}
		_bars!.Set(G.ScalesFor(Math.Max(1, g)), now);
		_bars.Visible = g > 0;
		_scales.Set(g, now);
	}

	/// <summary>
	/// A stand, a beam on a knife's edge, and two pans: the powder's in one of them, and what it ought to be in the other. It's never quite still.
	/// </summary>
	private sealed partial class Balance : Control
	{
		private const float K = 1.2f;            // of the pictures, which are at half their sheet
		private static readonly Vector2 Knife = new(214, 292);
		private const float Arm = 97 * K;
		private readonly TextureRect _beam, _left, _right;
		private readonly Heap _heap = new();
		private readonly Sifting _bits = new();
		private readonly TextureRect _spoon;
		private float _at, _speed, _want;
		private double _t;

		public Balance()
		{
			MouseFilter = MouseFilterEnum.Ignore;
			AddChild(new ColorRect { Color = Print.Ink, Position = new Vector2(40, 498), Size = new Vector2(360, 9), MouseFilter = MouseFilterEnum.Ignore });
			AddChild(new ColorRect { Color = Print.Paper, Position = new Vector2(44, 501), Size = new Vector2(352, 1.4f), MouseFilter = MouseFilterEnum.Ignore });
			AddChild(PostArt.Pic("scale_papers", 330, 499 - 113 * 0.72f, 95 * 0.72f, 1.5f));
			AddChild(PostArt.Pic("scale_stand", Knife.X - (372 - 270) / 2f * K, Knife.Y - (214 - 210) / 2f * K, 105 * K, 1.5f));
			_left = Pan(); _right = Pan();
			_left.AddChild(_heap);
			_heap.Position = new Vector2(48 * K, 116 * K);
			_right.AddChild(PostArt.Pic("scale_weight", 48 * K - 9 * K, 90 * K, 19 * K, 0));
			_beam = PostArt.Pic("scale_beam", Knife.X - (372 - 160) / 2f * K, Knife.Y - (214 - 170) / 2f * K, 212 * K, 1.5f);
			_beam.PivotOffset = new Vector2((372 - 160) / 2f, (214 - 170) / 2f) * K;
			AddChild(_beam);
			AddChild(_bits);
			AddChild(_spoon = PostArt.Pic("spoon", 0, 0, 96, 1.5f));
			_spoon.Visible = false;
			_spoon.PivotOffset = new Vector2(20, 14);
			Lay();
		}

		private TextureRect Pan()
		{
			var p = PostArt.Pic("scale_pan", 0, 0, 96 * K, 1.5f);
			p.PivotOffset = new Vector2(48, 13) * K;
			AddChild(p);
			return p;
		}

		public void Set(int grains, bool now)
		{
			_heap.Grains = grains;
			// it's over at eight as far as it goes; five is what the weight says
			_want = Math.Clamp((grains - 5) * 3.2f, -13, 13);
			if (now || Motion.Now == Motion.Level.None) { _at = _want; _speed = 0; Lay(); }
		}

		/// <summary>A spoon comes over the pan, and a grain's shaken off it, or taken up.</summary>
		public void Sift(int by)
		{
			if (Motion.Now != Motion.Level.All) return;
			foreach (var x in GetChildren().OfType<Cues>()) x.Finish();
			var c = Cues.On(this);
			c.Idle = true;
			Vector2 Over() => _left.Position + new Vector2(48, 78) * K;
			_spoon.Visible = true;
			c.Over(0, 0.1f, f => { _spoon.Position = Over() + new Vector2(60 - 66 * f, -46 + 26 * f); _spoon.RotationDegrees = by > 0 ? -14 * f : 0; });
			if (by > 0) c.At(0.08f, () => _bits.Fall(Over() + new Vector2(6, -8), 30));
			else c.At(0.12f, () => _bits.Fall(Over() + new Vector2(6, 14), 8));
			c.Over(0.3f, 0.14f, f => { _spoon.Position = Over() + new Vector2(-6 + 110 * f, -20 - 40 * f); }, Ease.In);
			c.Sound(0.24f, "scale_pan", -6);
			c.At(0.45f, () => _spoon.Visible = false);
			c.Go();
		}

		private void Lay()
		{
			_beam.RotationDegrees = -_at;
			var a = Mathf.DegToRad(-_at);
			var way = new Vector2(MathF.Cos(a), MathF.Sin(a)) * Arm;
			var under = new Vector2(48, 2) * K;
			_left.Position = Knife - way - under; _right.Position = Knife + way - under;
			_left.RotationDegrees = Math.Clamp(-_speed * 0.05f, -7, 7); _right.RotationDegrees = Math.Clamp(-_speed * 0.04f, -7, 7);
		}

		public override void _Process(double delta)
		{
			if (Motion.Now == Motion.Level.None) return;
			var dt = (float)Math.Min(delta, 0.05);
			_t += dt;
			var want = _want + (Motion.Boils ? 0.5f * MathF.Sin((float)_t * 1.3f) * MathF.Sin((float)_t * 0.37f) : 0);
			for (var i = 0; i < 4; i++) { _speed += (-40 * (_at - want) - 5 * _speed) * dt / 4; _at += _speed * dt / 4; }
			Lay();
		}
	}

	/// <summary>The powder in the pan. There's more of it when there's more of it.</summary>
	private sealed partial class Heap : Prop
	{
		private float _g;
		private int _n;
		public int Grains { set { _n = value; if (Motion.Now == Motion.Level.None || _g == 0) _g = value; QueueRedraw(); } }
		public override void _Process(double delta) { if (Math.Abs(_g - _n) < 0.02f) return; _g = Mathf.Lerp(_g, _n, 1 - MathF.Exp(-(float)delta * 9)); QueueRedraw(); }
		public override void _Draw()
		{
			if (_g < 0.05f) return;
			var h = 5 + _g * 4.6f; var w = 20 + _g * 2.7f;
			var top = new List<Vector2>();
			for (var i = 0; i <= 14; i++) { var u = i / 14f * 2 - 1; top.Add(new Vector2(u * w, -h * MathF.Pow(1 - Math.Abs(u), 0.85f) - 1.2f * MathF.Sin(i * 2.4f))); }
			DrawColoredPolygon(top.Append(new Vector2(w * 0.6f, 5)).Append(new Vector2(-w * 0.6f, 5)).ToArray(), Kit.White);
			DrawPolyline(top.ToArray(), Print.Ink, 2.2f, true);
			var r = new Random(4);
			for (var i = 0; i < 5 + _g * 3; i++) { var u = (float)r.NextDouble() * 1.4f - 0.5f; DrawCircle(new Vector2(u * w * 0.6f + 6, -h * (1 - Math.Abs(u)) * (float)r.NextDouble() * 0.8f), 1.1f, Print.Ink); }
		}
	}

	/// <summary>What's shaken off a spoon.</summary>
	private sealed partial class Sifting : Prop
	{
		private readonly List<(Vector2 At, Vector2 V, float Age)> _on = new();
		public void Fall(Vector2 from, int n) { for (var i = 0; i < n; i++) _on.Add((from + new Vector2((float)GD.RandRange(-13.0, 13.0), (float)GD.RandRange(-3.0, 3.0)), new Vector2((float)GD.RandRange(-9.0, 9.0), (float)GD.RandRange(20.0, 60.0)), -(float)GD.RandRange(0.0, 0.2))); }
		public override void _Process(double delta)
		{
			if (_on.Count == 0) return;
			var dt = (float)Math.Min(delta, 0.05);
			for (var i = 0; i < _on.Count; i++) { var p = _on[i]; _on[i] = p.Age < 0 ? p with { Age = p.Age + dt } : (p.At + p.V * dt, p.V + new Vector2(0, 210 * dt), p.Age + dt); }
			_on.RemoveAll(p => p.Age > 0.42f);
			QueueRedraw();
		}
		public override void _Draw() { foreach (var p in _on) if (p.Age >= 0) { DrawCircle(p.At, 2.1f, Print.Ink); DrawCircle(p.At, 1.3f, Kit.White); } }
	}
}

/// <summary>What so many grains come to, out of a hundred of whoever takes them: three bars, and what there's no knowing.</summary>
public partial class OutOfHundred : Control
{
	private readonly Label[] _words = new Label[4];
	private readonly float _wide;
	private readonly float[] _now = new float[3], _to = new float[3];
	private static readonly float[] Top = { 28, 82, 136 };
	public OutOfHundred(ScalesView s, float wide)
	{
		_wide = wide;
		MouseFilter = MouseFilterEnum.Ignore;
		for (var i = 0; i < 3; i++) AddChild(Kit.At(_words[i] = Kit.Roman("", 19, wrap: false), 0, Top[i] - 26, wide, 24));
		AddChild(Kit.At(_words[3] = Kit.Italic("", 19), 26, 164, wide - 26));
		Set(s, true);
	}

	public void Set(ScalesView s, bool now)
	{
		foreach (var (l, w) in _words.Zip(new[] { s.StopsWords, s.AgainWords, s.HeartsWords, s.Unknown }))
		{
			l.Text = w;
			// a long line's set a little smaller, or it would run off
			for (var size = 19; size > 13; size--) { l.AddThemeFontSizeOverride("font_size", size); if (l == _words[3] || l.GetThemeFont("font").GetStringSize(w, HorizontalAlignment.Left, -1, size).X <= _wide) break; }
		}
		// (a weak heart is one in a hundred, or five, and wants a longer rule to be seen on)
		(_to[0], _to[1], _to[2]) = ((float)s.Stops / 100, (float)s.Again / 100, (float)s.Hearts / 20);
		if (now || Motion.Now == Motion.Level.None) _to.CopyTo(_now, 0);
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		var moved = false;
		for (var i = 0; i < 3; i++) if (Math.Abs(_now[i] - _to[i]) > 0.001f) { _now[i] = Mathf.Lerp(_now[i], _to[i], 1 - MathF.Exp(-(float)delta * 10)); moved = true; }
		if (moved) QueueRedraw();
	}

	public override void _Draw()
	{
		for (var i = 0; i < 3; i++)
		{
			DrawRect(new Rect2(0, Top[i], _wide, 13), Print.Ink, false, 2);
			DrawRect(new Rect2(2, Top[i] + 2, (_wide - 4) * Math.Clamp(_now[i], 0, 1), 9), Print.Ink);
		}
		Icon.Draw(this, "query", new Vector2(0, 166), 18, Print.Ink, Kit.White);
	}
}
