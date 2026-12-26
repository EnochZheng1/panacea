using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;

namespace Year1885;

/// <summary>
/// A moth. It has the one lamp to choose from, and goes round it; and now and then it goes off to see what else there is, and sits on that: the
/// corner of an envelope, or the rack. It never sits on a word, and it gets up if anybody comes near it.
/// </summary>
public sealed partial class LampMoth : Prop
{
	private enum Does { Round, Goes, Sits, Back }
	private Does _does = Does.Round;
	private readonly RandomNumberGenerator _rng = new();
	private readonly List<Vector2> _rests = new();
	private Vector2 _flame, _at, _from, _to, _bow;
	private float _t, _went, _takes, _for = 2.2f, _way, _wing = 1;
	private double _step;
	private int _last = -1;
	/// <summary>How far it goes on either side of the lamp, and over and under it.</summary>
	private static readonly Vector2 Wide = new(92, 50);

	public LampMoth() { AnchorRight = 1; AnchorBottom = 1; _rng.Randomize(); _t = _rng.RandfRange(0, 20); }

	/// <summary>Where it is, and how far its wings are open, for whatever it's between the lamp and.</summary>
	public Vector2 At => _at;
	public float Open => _wing;
	public bool Flying => _does != Does.Sits;

	/// <summary>Where the light is now, and what there is about it to sit on.</summary>
	public void About(Vector2 flame, IEnumerable<Vector2> rests)
	{
		var moved = flame != _flame;
		_flame = flame;
		_rests.Clear(); _rests.AddRange(rests);
		_last = -1;
		if (_at == Vector2.Zero || Motion.Now != Motion.Level.All) { _at = Motion.Now == Motion.Level.All || _rests.Count == 0 ? Round() : _rests[0]; _does = Motion.Now == Motion.Level.All ? Does.Round : Does.Sits; _wing = 0.5f; QueueRedraw(); return; }
		if (moved || _does is Does.Sits or Does.Goes) Go(Does.Back);
	}

	private Vector2 Round() => new Vector2(_flame.X, Math.Min(_flame.Y, 732)) + new Vector2(Wide.X * 0.74f * MathF.Cos(_t * 2.5f) + Wide.X * 0.26f * MathF.Sin(_t * 6.1f), 4 + Wide.Y * 0.7f * MathF.Sin(_t * 3.3f) + Wide.Y * 0.3f * MathF.Cos(_t * 7.7f));

	private void Go(Does what)
	{
		_does = what;
		_from = _at; _went = 0;
		if (what == Does.Goes)
		{
			var n = _rng.RandiRange(0, _rests.Count - 1);
			if (n == _last) n = (n + 1) % _rests.Count;
			_last = n;
			_to = _rests[n];
		}
		else _to = _flame + new Vector2(Wide.X * 0.8f * MathF.Sign(_at.X - _flame.X), -Wide.Y * 0.4f);
		var d = _from.DistanceTo(_to);
		_takes = Math.Clamp(d / 430, 0.35f, 2.1f);
		// (no moth ever went straight to anything)
		_bow = (_to - _from).Orthogonal().Normalized() * d * _rng.RandfRange(0.12f, 0.3f) * (_rng.Randf() < 0.5f ? 1 : -1);
	}

	public override void _Process(double delta)
	{
		if (Motion.Now != Motion.Level.All || _flame == Vector2.Zero || Cues.Held || (_step += delta) < 1 / 20.0) return;
		var dt = (float)Math.Min(_step, 0.1);
		_step = 0; _t += dt; _for -= dt;
		var was = _at;
		switch (_does)
		{
			case Does.Round:
				_at = _at.Lerp(Round(), 0.55f);
				if (_for <= 0 && _rests.Count > 0) Go(Does.Goes);
				break;
			case Does.Sits:
				// (it opens and shuts them, for something to do)
				_wing = 0.42f + 0.3f * MathF.Max(0, MathF.Sin(_t * 5.2f)) * (_for % 1.4f < 0.7f ? 1 : 0);
				if (_for <= 0 || GetLocalMousePosition().DistanceTo(_at) < 44 && !Panacea.UI.KeyboardAid.Keyboard) Go(Does.Back);
				break;
			default:
				_went += dt / _takes;
				var f = Math.Min(1, _went); var e = f * f * (3 - 2 * f);
				var over = 1 - f;
				_at = _from.Lerp(_to, e) + _bow * MathF.Sin(f * MathF.PI) + new Vector2(11 * MathF.Sin(_t * 17), 13 * MathF.Cos(_t * 13)) * MathF.Min(1, over * 4) * MathF.Min(1, f * 5);
				if (f >= 1) { _for = _does == Does.Goes ? _rng.RandfRange(1.1f, 2.6f) : _rng.RandfRange(1.6f, 3.4f); _does = _does == Does.Goes ? Does.Sits : Does.Round; }
				break;
		}
		if (_does != Does.Sits)
		{
			_wing = 0.25f + 0.75f * MathF.Abs(MathF.Sin(_t * 21));
			if (_at.DistanceTo(was) > 2) _way = Mathf.LerpAngle(_way, (_at - was).Angle() + Mathf.Pi / 2, 0.5f);
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_flame == Vector2.Zero) return;
		DrawSetTransform(_at, _way, Vector2.One * 1.25f);
		var w = _wing;
		foreach (var s in new[] { -1f, 1f })
		{
			// the hind pair, and the fore pair over it
			var hind = new[] { new Vector2(s * 1.5f, 0), new Vector2(s * (3 + 8 * w), 3), new Vector2(s * (2 + 7 * w), 10), new Vector2(s * 1.5f, 8) };
			var fore = new[] { new Vector2(s * 1.5f, -5), new Vector2(s * (4 + 12 * w), -8), new Vector2(s * (3 + 12 * w), 1), new Vector2(s * (2 + 5 * w), 4), new Vector2(s * 1.5f, 2) };
			foreach (var wing in new[] { hind, fore }) { DrawColoredPolygon(wing, Kit.White); DrawPolyline(wing.Append(wing[0]).ToArray(), Panacea.UI.Print.Ink, 1.2f, true); }
			DrawCircle(new Vector2(s * (3 + 7 * w), -3.5f), 1.4f, Panacea.UI.Print.Ink);
			DrawLine(new Vector2(s * 0.6f, -8), new Vector2(s * 4, -13), Kit.White, 1.1f, true);
		}
		DrawRect(new Rect2(-1.8f, -8, 3.6f, 17), Panacea.UI.Print.Ink);
		DrawSetTransform(Vector2.Zero);
	}
}

/// <summary>The cat from the counter, by the lamp, where it's warm. It sleeps, for the most part; it looks up at the moth, when the moth's worth it.</summary>
public sealed partial class LampCat : Control
{
	private readonly TextureRect _tail, _body, _head, _up;
	private readonly RandomNumberGenerator _rng = new();
	private double _t, _flick = 1.2, _ear = 9, _nextEar = 2, _awake = 9, _bored = 2;
	private float _tilt;
	/// <summary>What there is to look at.</summary>
	public LampMoth? Moth { get; set; }
	private static readonly Vector2 Face = new(30, 30);

	public LampCat(float w)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		TextureRect P(string art, float x, float y) { var p = Cutout.Pic(art, 0, 0, w, 1, 2, 0.8f); p.PivotOffset = new Vector2(x, y) * (w / 104); AddChild(p); return p; }
		_tail = P("cat_tail", 62, 52); _body = P("cat_body", 50, 56); _head = P("cat_head", 22, 48); _up = P("cat_up", 22, 48);
		_up.Visible = false;
	}

	public override void _Process(double delta)
	{
		if (Motion.Now != Motion.Level.All || !IsVisibleInTree() || Cues.Held) return;
		var dt = Math.Min(delta, 0.05);
		_t += dt; _ear += dt; _awake += dt; _flick -= dt; _nextEar -= dt; _bored -= dt;
		var near = Moth is { Flying: true } m && m.At.DistanceTo(Position + Face) is < 190 and var d ? d : -1;
		if (near > 0 && _bored <= 0) { _awake = 0; _bored = near < 90 ? 0.4 : _rng.RandfRange(3, 6); }
		// (with something to look at, the end of the tail has thoughts)
		if (_flick < 0) _flick = _awake < 2.4 ? 0.8 : _rng.RandfRange(2.2f, 5);
		if (_nextEar < 0) { _nextEar = _rng.RandfRange(1.8f, 5); _ear = 0; }
		_tail.RotationDegrees = _flick < 0.7 ? 11 * MathF.Sin((float)_flick * 9) : 0;
		_body.Scale = new Vector2(1, 1 + 0.035f * MathF.Sin((float)_t * 1.7f));
		_up.Visible = _awake < 2.4; _head.Visible = !_up.Visible;
		_head.RotationDegrees = _ear < 0.5 ? -5 * MathF.Sin((float)_ear * 12) : 0;
		var want = _up.Visible && Moth != null ? Math.Clamp((Moth.At.X - Position.X - Face.X) * 0.12f, -11, 15) : 0;
		_tilt = Mathf.Lerp(_tilt, want, 1 - MathF.Exp(-(float)dt * 14));
		_up.RotationDegrees = _tilt;
		_up.Position = new Vector2(0, _up.Visible ? -7 * MathF.Min(1, (float)_awake * 7) : 0);
	}
}

/// <summary>What has slid down off the heap, and lies at the foot of it till there's something else to lie there.</summary>
public sealed partial class Slides : Prop
{
	private sealed class One { public Vector2 From, To; public float T, Takes, Spin, Rest; public bool Front; public float Sinks = -1; }
	private readonly List<One> _all = new();
	private readonly RandomNumberGenerator _rng = new();
	public Slides() { AnchorRight = 1; AnchorBottom = 1; _rng.Randomize(); }

	public void Clear() { if (_all.Count == 0) return; _all.Clear(); QueueRedraw(); }

	public void Send(Vector2 from, Vector2 to)
	{
		foreach (var o in _all.Where(o => o.Sinks < 0).SkipLast(2)) o.Sinks = 0;
		_all.Add(new One { From = from, To = to, Takes = _rng.RandfRange(0.55f, 0.8f), Spin = _rng.RandfRange(-170, 170), Rest = _rng.RandfRange(-24, 24), Front = _rng.Randf() < 0.4f });
	}

	public override void _Process(double delta)
	{
		if (_all.All(o => o.T >= 1 && o.Sinks < 0) || Cues.Held) return;
		var dt = (float)Math.Min(delta, 0.05);
		foreach (var o in _all) { o.T = Math.Min(1, o.T + dt / o.Takes); if (o.Sinks >= 0) o.Sinks += dt / 0.5f; }
		_all.RemoveAll(o => o.Sinks >= 1);
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (var o in _all)
		{
			// it goes over the others like a sledge: it's off the ground twice
			var f = o.T * o.T * (1.6f - 0.6f * o.T);
			var at = o.From.Lerp(o.To, f) - new Vector2(0, 13 * MathF.Abs(MathF.Sin(f * MathF.PI * 2.5f)) * (1 - f)) + new Vector2(0, 60 * Math.Max(0, o.Sinks));
			DrawSetTransform(at, Mathf.DegToRad(o.Rest + o.Spin * (1 - f)), new Vector2(1, 0.86f));
			PostFlight.One1(this, new Vector2(62, 40), o.Front);
		}
		DrawSetTransform(Vector2.Zero);
	}
}

/// <summary>
/// Somebody at the rack: the boy, or Lucia Marino, if she's at the bench. They take one off the bundle, look who it's from, look where it goes, and
/// put it there; and after a few they look at you.
/// </summary>
public sealed partial class Sorter : Control
{
	private readonly Puppet _who;
	private readonly Bundle _bundle = new(), _one = new() { Many = 1 };
	private readonly PostFlight _air;
	private readonly RandomNumberGenerator _rng = new();
	private readonly bool _boy;
	private List<Pigeonhole> _holes = new();
	private Pigeonhole? _to;
	private float _t = -0.8f, _next = 1;
	private int _done;

	public Sorter(string cut, float tall, float w, float h, PostFlight air)
	{
		_air = air;
		_boy = cut == "wc_boy";
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(_who = new Puppet(cut, tall, new Vector2(w / 2, h + tall * 0.075f)) { Halo = 3 });
		AddChild(_bundle); AddChild(_one);
		_one.Visible = false;
	}

	/// <summary>The rack that's there now.</summary>
	public void Has(List<Pigeonhole> holes) => _holes = holes;

	public override void _Ready() => Bear();

	/// <summary>What's in either hand.</summary>
	private void Bear()
	{
		_bundle.Position = _who.HandAt(true) + new Vector2(2, -4);
		_one.Position = _who.HandAt(false) + (_boy ? new Vector2(14, -20) : new Vector2(0, -8));
	}

	public override void _Process(double delta)
	{
		Bear();
		if (Motion.Now != Motion.Level.All || Cues.Held) return;
		var was = _t;
		_t += (float)Math.Min(delta, 0.1);
		bool At(float t) => was < t && _t >= t;
		if (At(0))
		{
			var full = _holes.Where(h => IsInstanceValid(h) && h.IsInsideTree() && h.Count >= 1).ToList();
			_to = full.Count == 0 ? null : full[_rng.RandiRange(0, full.Count - 1)];
			_who.Hold("a letter");
			_who.Look(new Vector2(0.35f, 0.9f));
			_one.Visible = _to != null;
			_one.Turned = 0;
		}
		if (At(0.42f)) _who.Look(new Vector2(1, _to == null ? 0.5f : 0.1f));
		if (_to != null && _t is > 0.42f and < 0.62f) _one.Turned = (_t - 0.42f) / 0.2f;
		if (At(0.62f))
		{
			_who.Hold(null);
			_one.Visible = false;
			if (_to is { } to && IsInstanceValid(to) && to.IsInsideTree())
				_air.Send(Position + _one.Position, to.Position + new Vector2(to.Size.X * _rng.RandfRange(0.35f, 0.65f), 66), 0, 0.34f + 0.0002f * to.Position.X, 40, 200, new Vector2(50, 32), true, () => { if (IsInstanceValid(to)) to.Jolt(); });
			_done++;
			// (and there you are)
			_next = _done % 3 == 0 ? 2.5f : _rng.RandfRange(0.95f, 1.35f);
		}
		if (_done % 3 == 0 && _done > 0)
		{
			if (At(1.05f)) _who.Look(new Vector2(0, 0.12f));
			if (At(1.3f)) _who.React(_done % 9 == 0 ? Mood.Laugh : _boy && _done % 6 == 0 ? Mood.Thanks : Mood.Glad);
		}
		if (_t >= _next) _t = -0.01f;
	}

	/// <summary>Letters, in a hand: a few of them, or the one.</summary>
	private sealed partial class Bundle : Prop
	{
		public int Many { get; init; } = 5;
		private float _turned;
		/// <summary>Held up to be read, and then held out.</summary>
		public float Turned { set { _turned = value; QueueRedraw(); } }
		public override void _Draw()
		{
			for (var i = 0; i < Many; i++)
			{
				DrawSetTransform(new Vector2(-1 + i * 0.8f, 6 - i * 4.4f), -0.12f + 0.05f * i + 0.7f * _turned, Vector2.One);
				PostFlight.One1(this, new Vector2(46, 30), i == Many - 1);
			}
			DrawSetTransform(Vector2.Zero);
		}
	}
}
