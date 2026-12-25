using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// Whoever sets the rest of the page. He stands at the foot of it, behind his case, with a lamp and a pipe, and a hat folded out of yesterday's
/// paper; he picks up a letter at a time, and every one of them is a word more on the page behind him. When something's dropped into the frame
/// he looks round at it. He's never been known to say what he thinks.
/// </summary>
internal sealed partial class DeskPrinter : Control
{
	private const float W = 236, Upper = 44, Fore = 60;
	private static readonly Vector2 ShoulderL = new(66, 152), ShoulderR = new(158, 152), Neck = new(112, 114), End = new(134, 190);
	private readonly TextureRect _body, _head, _eyes, _lids, _stick;
	private readonly (TextureRect Up, TextureRect Fore) _left, _right;
	private readonly Smoke _smoke = new();
	private readonly Flame _flame = new();
	private readonly Random _rng = new();
	private double _t, _blink = 1.5, _shut, _look, _step;
	private float _f, _takes = 0.3f, _nod, _turn, _turnTo;
	private Vector2 _hand = End, _from = End, _to = End, _gaze, _gazeTo = new(0.4f, 1);
	private bool _back;
	private int _picked;
	/// <summary>Another word's in.</summary>
	public event Action? Another;

	public DeskPrinter()
	{
		Size = new Vector2(W, 330);
		MouseFilter = MouseFilterEnum.Ignore;
		TextureRect Whole(string n, float life, float halo = 0) { var p = DeskArt.Pic("comp_" + n, 0, 0, W, halo, life); AddChild(p); return p; }
		AddChild(_smoke);
		_body = Whole("body", 0.7f, 2);
		_left = Arm(2);
		_head = Whole("head", 0.8f, 2);
		_head.PivotOffset = Neck;
		_eyes = DeskArt.Pic("comp_eyes", 0, 0, W); _lids = DeskArt.Pic("comp_lids", 0, 0, W);
		_head.AddChild(_eyes); _head.AddChild(_lids);
		_lids.Visible = false;
		AddChild(_stick = DeskArt.Pic("comp_stick", 0, 0, 84, 1.6f));
		_stick.PivotOffset = new Vector2(12, 20);
		Whole("case", 0, 2);
		_right = Arm(2);
		Whole("lamp", 0, 1.6f);
		_flame.Position = new Vector2(28, 168);
		AddChild(_flame);
		Pose();
	}

	private (TextureRect, TextureRect) Arm(float halo)
	{
		var up = DeskArt.Pic("comp_upper", 0, 0, 72, halo, 0.7f); up.PivotOffset = new Vector2(14, 17);
		var fore = DeskArt.Pic("comp_fore", 0, 0, 84, halo, 0.7f); fore.PivotOffset = new Vector2(12, 20);
		AddChild(up); AddChild(fore);
		return (up, fore);
	}

	/// <summary>Puts an arm where its hand is. The elbow goes out to the side that it's on.</summary>
	private static void Reach((TextureRect Up, TextureRect Fore) arm, Vector2 shoulder, Vector2 hand, bool right)
	{
		var d = hand - shoulder;
		var len = Math.Clamp(d.Length(), Math.Abs(Upper - Fore) + 2, Upper + Fore - 1);
		var way = d.Angle();
		var a = MathF.Acos(Math.Clamp((Upper * Upper + len * len - Fore * Fore) / (2 * Upper * len), -1, 1));
		var up = way + (right ? -a : a);
		var elbow = shoulder + Upper * Vector2.FromAngle(up);
		arm.Up.Position = shoulder - arm.Up.PivotOffset; arm.Up.Rotation = up;
		arm.Fore.Position = elbow - arm.Fore.PivotOffset; arm.Fore.Rotation = (hand - elbow).Angle();
		arm.Fore.Scale = new Vector2(1, right ? -1 : 1);
	}

	/// <summary>He looks up, that way, and leaves off for a moment.</summary>
	public void Notice(Vector2 way, float seconds = 1.3f) { _gazeTo = way.LimitLength(1); _turnTo = way.X * 5; _look = seconds; }

	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None) return;
		var dt = (float)Math.Min(delta, 0.05);
		_t += dt;
		_look -= dt;
		// at it, unless he's looking at something
		if (_look <= 0)
		{
			_f += dt / _takes;
			if (_f >= 1)
			{
				_f = 0;
				_from = _to;
				if (_back) { _picked++; Another?.Invoke(); }
				_back = !_back;
				_to = _back ? End + new Vector2(_picked % 4 * -6, 0) : new Vector2(132 + 84 * (float)_rng.NextDouble(), 214 + 12 * (float)_rng.NextDouble());
				_takes = 0.24f + 0.16f * (float)_rng.NextDouble() + (_back ? 0.06f : 0);
				_gazeTo = _back ? new Vector2(0.3f, 1) : new Vector2((_to.X - 150) / 60, 1);
				_turnTo = _back ? 0 : (_to.X - 170) / 26;
				// now and then he has a pull at the pipe, and a look at whoever's there
				if (_picked > 0 && _picked % 9 == 0 && _back) { Notice(new Vector2(0.15f, -0.1f), 1.1f); _smoke.Puff(4); }
				else if (_picked % 3 == 0 && _back) _smoke.Puff(1);
			}
		}
		var e = Cues.Eased(_f, Ease.Both);
		_hand = _from.Lerp(_to, e) + new Vector2(0, -13 * MathF.Sin(e * MathF.PI));
		_gaze = _gaze.Lerp(_gazeTo, 1 - MathF.Exp(-dt * 12));
		_turn = Mathf.Lerp(_turn, _turnTo, 1 - MathF.Exp(-dt * 6));
		_nod = Mathf.Lerp(_nod, _look > 0 ? -2 : 3.4f, 1 - MathF.Exp(-dt * 7));
		_blink -= dt; _shut -= dt;
		if (_blink < 0) { _blink = 1.6 + 3.4 * _rng.NextDouble(); _shut = 0.13; }
		// (on twos, like everybody else)
		_step += dt; if (_step < 1 / 24.0) return; _step = 0;
		Pose();
	}

	private void Pose()
	{
		var t = (float)_t;
		var breath = 1.3f * MathF.Sin(t * 1.8f);
		_body.Position = new Vector2(0, breath);
		_head.Position = new Vector2(_turn * 0.5f, breath * 1.4f + _nod);
		_head.RotationDegrees = _turn * 0.9f + 0.9f * MathF.Sin(t * 0.7f);
		_eyes.Position = new Vector2(_gaze.X * 3.4f, _gaze.Y * 2.4f);
		_eyes.Visible = !(_lids.Visible = _shut > 0);
		var stick = new Vector2(82, 197 + breath * 0.6f);
		Reach(_left, ShoulderL + new Vector2(0, breath), stick + new Vector2(8, 4), false);
		_stick.Position = stick - _stick.PivotOffset; _stick.RotationDegrees = -7 + 1.4f * MathF.Sin(t * 1.1f);
		Reach(_right, ShoulderR + new Vector2(0, breath), _hand, true);
		_smoke.From = _head.Position + new Vector2(154, 97);
	}

	/// <summary>What comes out of the pipe: rings and curls of it, cut out of paper, going up.</summary>
	private sealed partial class Smoke : Prop
	{
		private readonly List<(Vector2 At, float Age, float Big, float Way)> _all = new();
		private readonly Random _rng = new(4);
		private double _step;
		public Vector2 From { get; set; }
		public void Puff(int n) { for (var i = 0; i < n; i++) _all.Add((From + new Vector2(i * 3, -i * 7), -i * 0.16f, 5 + 4 * (float)_rng.NextDouble(), (float)_rng.NextDouble() * 6)); }
		public override void _Process(double delta)
		{
			if (_all.Count == 0) return;
			var dt = (float)Math.Min(delta, 0.05);
			for (var i = 0; i < _all.Count; i++) { var p = _all[i]; p.Age += dt; if (p.Age > 0) p.At += new Vector2(9 + 13 * MathF.Sin(p.Age * 2.4f + p.Way), -34) * dt; else p.At = From; _all[i] = p; }
			_all.RemoveAll(p => p.Age > 3.4f);
			_step += dt; if (_step < 1 / 12.0) return; _step = 0;
			QueueRedraw();
		}
		public override void _Draw()
		{
			foreach (var (at, age, big, way) in _all)
			{
				if (age <= 0) continue;
				var r = big + 5.5f * age;
				var part = Math.Clamp((3.4f - age) / 1.6f, 0, 1);
				if (age < 2) DrawCircle(at, r, new Color(Print.Paper, 0.75f * part));
				// it's a curl, and comes undone
				DrawArc(at, r, way, way + MathF.Tau * (0.25f + 0.7f * part), 18, new Color(Print.Ink, 0.75f * part), 1.8f, true);
				DrawArc(at + new Vector2(1, 1), r * 0.45f, way + 2, way + 2 + 4 * part, 10, new Color(Print.Ink, 0.6f * part), 1.4f, true);
			}
		}
	}

	private sealed partial class Flame : Prop
	{
		private double _t; private int _n;
		public override void _Process(double delta) { if (!Motion.Boils) return; _t += delta; if (_t < 0.11) return; _t = 0; _n++; QueueRedraw(); }
		public override void _Draw()
		{
			var k = (_n * 7 % 5) switch { 0 => 0f, 1 => 1.8f, 2 => -1.4f, 3 => 0.8f, _ => -2.2f };
			var f = new[] { new Vector2(-5, 9), new Vector2(-5.5f, 2), new Vector2(-2 + k * 0.5f, -7), new Vector2(k, -15 - Math.Abs(k) * 1.6f), new Vector2(3 + k * 0.5f, -6), new Vector2(5.5f, 2), new Vector2(5, 9) };
			DrawColoredPolygon(f, Kit.White);
			DrawPolyline(f.Append(f[0]).ToArray(), Print.Ink, 1.5f, true);
			DrawLine(new Vector2(0, 9), new Vector2(k * 0.4f, 1), Print.Ink, 1.6f, true);
		}
	}
}

/// <summary>A mouse, along the foot of the frame, when it thinks that everybody's busy.</summary>
internal sealed partial class DeskMouse : Control
{
	private readonly TextureRect _run = DeskArt.Pic("mouse_run", 0, 0, 50, 1.6f, 0.4f), _up = DeskArt.Pic("mouse_up", 0, 0, 44, 1.6f, 0.4f);
	private readonly Random _rng = new();
	private double _t, _next = 5;
	private float _x = 900, _to = 900, _washes;
	private bool _left = true;
	/// <summary>How far to the left it comes, and where it goes out of sight.</summary>
	private const float Least = 262, Out = 850, Runs = 210;

	public DeskMouse() { MouseFilter = MouseFilterEnum.Ignore; AddChild(_run); AddChild(_up); _run.PivotOffset = new Vector2(16, 14); Visible = false; }

	/// <summary>Something's been dropped: it isn't there.</summary>
	public void Start() { if (!Visible) return; _to = Out; _washes = 0; _left = false; }

	public override void _Process(double delta)
	{
		if (Motion.Now != Motion.Level.All) return;
		var dt = (float)Math.Min(delta, 0.05);
		_t += dt;
		if (!Visible)
		{
			if (_t < _next) return;
			Visible = true; _x = Out; _to = 420 + 300 * (float)_rng.NextDouble(); _left = true;
		}
		if (Math.Abs(_x - _to) > 2) _x = Mathf.MoveToward(_x, _to, Runs * dt);
		else if (_x >= Out - 3) { Visible = false; _t = 0; _next = 7 + 9 * _rng.NextDouble(); return; }
		else if (_washes <= 0) _washes = 1.2f + 1.8f * (float)_rng.NextDouble();
		else if ((_washes -= dt) <= 0)
		{
			_washes = 0;
			_to = _x > Least + 120 && _rng.NextDouble() < 0.55 ? Math.Max(Least, _x - 70 - 160 * (float)_rng.NextDouble()) : Out;
			_left = _to < _x;
		}
		var still = Math.Abs(_x - _to) <= 2;
		_up.Visible = still; _run.Visible = !still;
		var y = 784f;
		_run.Position = new Vector2(_x - 16, y - 17 - (still ? 0 : 2.5f * Math.Abs(MathF.Sin((float)_t * 22))));
		_run.Scale = new Vector2(_left ? 1 : -1, 1);
		_up.Position = new Vector2(_x - 14, y - 24 + (MathF.Sin((float)_t * 17) > 0.2f ? 0.8f : 0));
	}
}
