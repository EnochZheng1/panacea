using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>What it's doing outside.</summary>
public enum Sky { Fair, Snow, Rain, Fog, Heat, Wind, Blizzard }

/// <summary>The weather by the month, unless a scene says otherwise.</summary>
public sealed record Weather(Sky Sky, float Much, float Wind)
{
	public static readonly Weather Fair = new(Sky.Fair, 0, 0.1f);
	public static Weather For(int month, string seed)
	{
		var m = Season(month);
		var r = new Random(StableHash(seed) * 31 + month);
		var a = r.NextDouble();
		var wind = 0.15f + 0.35f * (float)r.NextDouble();
		return m switch
		{
			1 or 12 => new(Sky.Snow, 0.5f, 0.35f),
			2 => a < 0.7 ? new(Sky.Snow, 0.38f, wind) : new(Sky.Rain, 0.4f, wind),
			3 => a < 0.5 ? new(Sky.Wind, 0.5f, 0.8f) : new(Sky.Rain, 0.5f, 0.6f),
			4 => a < 0.6 ? new(Sky.Rain, 0.42f, 0.2f) : Fair,
			7 or 8 => new(Sky.Heat, 0, 0),
			10 => new(Sky.Wind, 0.6f, 0.9f),
			11 => a < 0.65 ? new(Sky.Rain, 0.5f, 0.5f) : new(Sky.Fog, 0.8f, 0.1f),
			_ => Fair,
		};
	}

	public static Weather Of(string word) => word switch
	{
		"snow" => new(Sky.Snow, 0.5f, 0.35f), "rain" => new(Sky.Rain, 0.55f, 0.45f), "fog" => new(Sky.Fog, 0.8f, 0.1f),
		"heat" => new(Sky.Heat, 0, 0), "blizzard" => new(Sky.Blizzard, 0.95f, 0.95f), _ => Fair,
	};

	/// <summary>January is 1, in whatever year it is.</summary>
	public static int Season(int month) => (month - 1) % 12 + 1;

	/// <summary>The same number for the same words on every machine.</summary>
	public static int StableHash(string s) { unchecked { var h = 17; foreach (var c in s) h = h * 31 + c; return h & 0x7fffffff; } }
	public bool Falls => Sky is Sky.Snow or Sky.Blizzard or Sky.Rain;
	public bool Snowing => Sky is Sky.Snow or Sky.Blizzard;
}

/// <summary>
/// What's on the other side of the glass: Mulberry street, the weather, and whoever is going past. It goes on by itself. Everything
/// in it is cut off by the window's own edge, and by the door's.
/// </summary>
public partial class Street : Control
{
	/// <summary>A hole in the wall, and the street as it's seen through it.</summary>
	private sealed class Pane
	{
		public Control Clip = null!, Far = null!, Cars = null!, Near = null!;
		public ColorRect Dark = null!, Falls = null!;
		public TextureRect Lit = null!;
		public Bank Snow = null!;
	}

	/// <summary>Somebody going by: a picture on a stick.</summary>
	private sealed class Walker
	{
		public CanvasItem Item = null!;
		public string Cut = "";
		public Vector2 Feet;
		public float Tall, Speed, Stride, T, StopAt = float.NaN, Stood;
		public bool Gone;
		public Action? Passed;
	}

	private readonly Pane _window, _door;
	private readonly List<Walker> _on = new();
	private readonly TextureRect _post;
	private readonly Lamp _lamp = new() { Position = new Vector2(326, 53), Visible = false };
	private readonly RandomNumberGenerator _rng = new();
	private float _nextNear = 1.2f, _nextFar = 0.4f, _nextCar = 14, _every = 3.5f;
	private float _dark, _darkTo;
	private Weather _sky = Weather.Fair;
	private double _t;

	/// <summary>Who may go by: pictures of nobody in particular.</summary>
	private static readonly string[] Anybody = { "wc_clerk_b", "wc_clerk_c", "wc_mother_b", "wc_mother_c", "wc_oldman_b", "wc_lady", "wc_lady_c", "wc_policeman", "wc_postman", "wc_seamstress_c", "wc_widow_c", "wc_newcomer", "wc_boy", "wc_carpenter" };
	private List<string> _pool = Anybody.Take(6).ToList();
	private string? _last;

	/// <summary>Seen at the door, while it's open: whoever is coming in or going out stands in here.</summary>
	public Control Doorway => _door.Near;
	/// <summary>Where the door's own hole begins, on the page: what's in <see cref="Doorway"/> is measured from it.</summary>
	public static readonly Vector2 DoorAt = new(976, 94);
	public static readonly Vector2 WindowAt = new(40, 82);
	/// <summary>A car has gone by, close.</summary>
	public event Action? Rumbled;

	public Street()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_rng.Randomize();
		_window = Hole(new Rect2(36, 78, 392, 344), -146, 4, 300);
		_door = Hole(new Rect2(972, 90, 144, 384), -520, 4, 340);
		// the lamp-post, and what's nearer than it
		_post = Cutout.Pic("street_lamp", 300, 8, 60, 1, 1, 0.1f);
		_window.Clip.AddChild(_post);
		_window.Clip.MoveChild(_post, _window.Near.GetIndex());
		_window.Clip.AddChild(_lamp);
		_window.Clip.MoveChild(_lamp, _window.Falls.GetIndex());
	}

	private Pane Hole(Rect2 at, float slide, float top, float ground)
	{
		Control Layer() => new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		var p = new Pane { Clip = new Control { Position = at.Position, Size = at.Size, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore } };
		p.Clip.AddChild(new ColorRect { Color = Print.Paper, Size = at.Size, MouseFilter = MouseFilterEnum.Ignore });
		p.Clip.AddChild(Cutout.Pic("street_far", slide, top, 900, 0.8f, 0, 0.1f));
		p.Clip.AddChild(p.Far = Layer());
		p.Clip.AddChild(p.Cars = Layer());
		p.Clip.AddChild(p.Near = Layer());
		p.Clip.AddChild(p.Snow = new Bank(at.Size, ground) { Visible = false });
		p.Clip.AddChild(p.Dark = Cutout.Sheet("lamplight", 0, 0, at.Size.X, at.Size.Y));
		p.Dark.Visible = false;
		p.Clip.AddChild(p.Lit = Cutout.Pic("street_lit", slide, top, 900, 1, 0, 0.1f));
		p.Lit.Visible = false;
		p.Clip.AddChild(p.Falls = Cutout.Sheet("weather", 0, 0, at.Size.X, at.Size.Y));
		p.Falls.Visible = false;
		AddChild(p.Clip);
		return p;
	}

	// ---------- how it is out there ----------

	/// <summary>Whoever is about this month.</summary>
	public void People(IEnumerable<string> cuts, int seed)
	{
		var r = new Random(seed);
		_pool = cuts.Concat(Anybody.OrderBy(_ => r.Next())).Distinct().Take(8).ToList();
	}

	/// <summary>There'll be a car, or a cart, before long.</summary>
	public void CarSoon(float seconds) => _nextCar = (float)_t + seconds;

	/// <summary>How many go by, near the window, in a minute.</summary>
	public void Busy(float perMinute) => _every = 60 / Math.Max(1, perMinute);

	public void Set(Weather w)
	{
		_sky = w;
		foreach (var p in new[] { _window, _door })
		{
			p.Falls.Visible = w.Falls || w.Sky == Sky.Fog;
			p.Falls.Tell("kind", w.Snowing ? 1 : w.Sky == Sky.Rain ? 2 : w.Sky == Sky.Fog ? 3 : 0);
			p.Falls.Tell("much", w.Much);
			p.Falls.Tell("wind", w.Wind);
			if (!Motion.Boils) p.Falls.Tell("fps", 0.0001f);
		}
	}

	/// <summary>Snow lies on the sill, and there's less of it by the evening.</summary>
	public void Lies(float high) { _window.Snow.High = high; _door.Snow.High = high > 0 ? 12 : 0; }

	/// <summary>0 is day, and 0.74 is as dark as it gets.</summary>
	public void Dark(float to, bool now) { _darkTo = to; if (now || Motion.Now == Motion.Level.None) { _dark = to; Darken(); } }

	private void Darken()
	{
		var on = _dark > 0.03f;
		var lamp = _dark > 0.3f;
		foreach (var p in new[] { _window, _door })
		{
			p.Dark.Visible = on;
			p.Dark.Tell("dark", _dark);
			p.Dark.Tell("flicker", Motion.Boils ? 1f : 0f);
			p.Lit.Visible = _dark > 0.12f;
			p.Lit.Modulate = new Color(1, 1, 1, Mathf.Clamp((_dark - 0.12f) / 0.35f, 0, 1));
		}
		var lamps = new Vector4[6];
		if (lamp) lamps[0] = new Vector4(330, 50, 120, 0.95f);
		if (_bearer is { } b) lamps[1] = new Vector4(b.Feet.X + 38 * Math.Sign(b.Speed), 250, 150, 0.95f);
		((ShaderMaterial)_window.Dark.Material).SetShaderParameter("lamps", lamps);
		((ShaderMaterial)_door.Dark.Material).SetShaderParameter("lamps", new Vector4[6]);
		_lamp.Visible = lamp;
	}

	// ---------- who goes by ----------

	/// <summary>Somebody goes past, close to the glass. The one who's coming in next goes past first.</summary>
	public void Pass(string cut, bool left, float seconds, Action? then = null, bool stops = false)
	{
		var from = left ? 392 + 90f : -90f;
		var to = left ? -90f : 392 + 90f;
		if (Motion.Now == Motion.Level.None) { then?.Invoke(); return; }
		var w = Put(cut, _window.Near, 262, new Vector2(from, 376), 0.66f, 2.5f);
		w.Speed = (to - from) / seconds;
		if (stops) w.StopAt = _rng.RandfRange(120, 250);
		w.Passed = then;
	}

	private readonly List<Walker> _step = new();

	/// <summary>Those who are waiting for the door to be opened stand along the pavement, and stamp their feet.</summary>
	public void OnTheStep(IEnumerable<string> cuts, int most = 4, float tall = 258)
	{
		foreach (var w in _step) { w.Gone = true; if (IsInstanceValid(w.Item)) w.Item.QueueFree(); _on.Remove(w); }
		_step.Clear();
		var x = 336f;
		foreach (var cut in cuts.Take(most))
		{
			var feet = new Vector2(x, 376);
			// (they look about them, and in at you: people, and not pictures of them; and in the cold you can see them breathe)
			var p = new Puppet(cut, tall, feet, 0.7f, x < 200) { Halo = 2.5f, TalksWith = false };
			_window.Near.AddChild(p);
			if (Cold) p.AddChild(new Puffs(2.3f, 9) { Position = p.Mouth - p.Position + new Vector2(10, 0) });
			var w = new Walker { Item = p, Cut = cut, Feet = feet, Tall = tall, T = x };
			_on.Add(w); _step.Add(w); x -= most > 4 ? 50 : 84;
		}
	}

	/// <summary>Whether it's a morning for keeping one's hands in one's pockets.</summary>
	public bool Cold { get; set; }

	/// <summary>Somebody going home along the dark street with a lantern: what it falls on goes along with them.</summary>
	public void Lantern(string cut, bool left)
	{
		if (Motion.Now != Motion.Level.All || _bearer != null) return;
		Pass(cut, left, 9.5f, () => { _bearer = null; Darken(); });
		_bearer = _on[^1];
		_window.Near.AddChild(_light = new Lit());
	}
	private Walker? _bearer;
	private Lit? _light;
	/// <summary>It, itself: a flame in a frame, at the end of an arm.</summary>
	private sealed partial class Lit : Prop
	{
		public override void _Draw()
		{
			DrawLine(new Vector2(0, -14), new Vector2(0, -7), Print.Ink, 2);
			DrawRect(new Rect2(-7, -8, 14, 20), Print.Ink); DrawRect(new Rect2(-4.6f, -5, 9.2f, 14), Kit.White);
			DrawColoredPolygon(new[] { new Vector2(-2, 6), new Vector2(0, -3), new Vector2(2, 6) }, Print.Ink);
		}
	}

	/// <summary>And in they come.</summary>
	public void ComeIn()
	{
		var i = 0;
		foreach (var w in _step) { w.Speed = 230; w.T = 0; w.Stood = 0.12f * i++; }
		_step.Clear();
		if (Motion.Now == Motion.Level.None) { foreach (var w in _on) if (IsInstanceValid(w.Item)) w.Item.QueueFree(); _on.Clear(); }
	}

	/// <summary>Everybody who's only passing is gone, and whoever was to come in has.</summary>
	public void Hurry()
	{
		foreach (var w in _on.Where(w => w.Passed != null).ToList()) { var then = w.Passed; w.Passed = null; w.Gone = true; then!(); }
	}

	private Walker Put(string cut, Control on, float tall, Vector2 feet, float tone, float halo)
	{
		var pic = Cutout.Stand(cut, tall, feet, tone, halo, 1);
		on.AddChild(pic);
		var w = new Walker { Item = pic, Cut = cut, Feet = feet, Tall = tall };
		_on.Add(w);
		return w;
	}

	public void Horsecar()
	{
		if (Motion.Now == Motion.Level.None) return;
		var left = _rng.Randf() < 0.5f;
		var w = Put("wc_horsecar", _window.Cars, 150, new Vector2(left ? 392 + 170 : -170, 330), 0.52f, 1.5f);
		((TextureRect)w.Item).FlipH = !left;
		w.Speed = left ? -118 : 118;
		w.Tall = 520;
		Sfx.Play("hooves", -8);
		Rumbled?.Invoke();
	}

	/// <summary>Nobody comes to look at a slide: with no motion, two people are standing in the road all the same.</summary>
	private void Stand()
	{
		if (_on.Any(w => w.Tall < 100)) return;
		Put(_pool[0], _window.Far, 74, new Vector2(150, 322), 0.5f, 1.5f);
		Put(_pool[1], _window.Far, 68, new Vector2(236, 320), 0.42f, 1.5f);
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.1);
		_t += dt;
		if (Math.Abs(_dark - _darkTo) > 0.002f) { _dark = Mathf.MoveToward(_dark, _darkTo, dt * 0.5f * Math.Max(1, Motion.Rush)); Darken(); }
		if (Motion.Now == Motion.Level.None) { Stand(); return; }
		var few = Motion.Now == Motion.Level.Less || _sky.Sky is Sky.Blizzard ? 3f : _sky.Sky is Sky.Rain or Sky.Heat ? 1.5f : 1f;
		if (_t > _nextNear)
		{
			_nextNear = (float)_t + _every * few * _rng.RandfRange(0.6f, 1.5f);
			var cut = Next();
			if (_on.Count(w => w.Tall > 200) < 3)
			{
				var left = _rng.Randf() < 0.5f;
				Pass(cut, left, 572 / _rng.RandfRange(62, 98), stops: _rng.Randf() < 0.17f);
			}
		}
		if (_t > _nextFar)
		{
			_nextFar = (float)_t + _every * 0.8f * few * _rng.RandfRange(0.5f, 1.6f);
			if (_on.Count(w => w.Tall < 100) < 4)
			{
				var left = _rng.Randf() < 0.5f;
				var w = Put(Next(), _window.Far, _rng.RandfRange(64, 76), new Vector2(left ? 420 : -28, _rng.RandfRange(312, 324)), 0.5f, 1.5f);
				w.Speed = (left ? -1 : 1) * _rng.RandfRange(17, 30);
			}
		}
		if (_t > _nextCar) { _nextCar = (float)_t + _rng.RandfRange(22, 42) * few; Horsecar(); }

		foreach (var w in _on)
		{
			if (!IsInstanceValid(w.Item)) { w.Gone = true; continue; }
			var c = (Control)w.Item;
			w.T += dt;
			if (w.Speed == 0)
			{
				// from one foot to the other: it's cold
				var beat = w.T * 2.1f % 9;
				var hop = beat < 1.6f ? Math.Abs(MathF.Sin(beat * 7.8f)) * 3.4f : 0;
				c.Position = w.Feet - new Vector2(c.Size.X / 2 + 1.6f * MathF.Sin(w.T * 0.7f), c.Size.Y + hop);
				c.Rotation = Mathf.DegToRad(1.1f * MathF.Sin(w.T * 0.9f));
				continue;
			}
			if (!float.IsNaN(w.StopAt) && (w.Speed > 0 ? w.Feet.X >= w.StopAt : w.Feet.X <= w.StopAt))
			{
				// they've stopped to look in
				w.Stood += dt;
				c.Rotation = Mathf.DegToRad(1.2f * MathF.Sin(w.T * 1.7f));
				c.Position = w.Feet - new Vector2(c.Size.X / 2, c.Size.Y);
				if (w.Stood > 1.8f) w.StopAt = float.NaN;
				continue;
			}
			w.Feet.X += w.Speed * dt * (w.Passed != null ? Math.Max(1, Motion.Rush) : 1);
			var car = w.Tall > 500;
			// a pace is a third of their height
			var s = MathF.Sin((w.Stride += Math.Abs(w.Speed) * dt / (w.Tall * (car ? 0.1f : 0.32f))) * MathF.PI);
			c.Position = w.Feet - new Vector2(c.Size.X / 2, c.Size.Y + (car ? 1.2f : w.Tall * 0.018f) * Math.Abs(s));
			c.Rotation = Mathf.DegToRad((car ? 0.5f : 3.2f) * s);
			var room = car ? 180 : 95;
			if (w.Speed > 0 ? w.Feet.X > 392 + room : w.Feet.X < -room) { w.Gone = true; var then = w.Passed; w.Passed = null; then?.Invoke(); }
		}
		if (_light != null)
		{
			if (_bearer is { } b) { _light.Position = new Vector2(b.Feet.X + 38 * Math.Sign(b.Speed), 244 + 3 * MathF.Sin(b.Stride * MathF.PI)); _light.RotationDegrees = 9 * MathF.Sin(b.Stride * MathF.PI); Darken(); }
			else { _light.QueueFree(); _light = null; }
		}
		foreach (var w in _on.Where(w => w.Gone)) if (IsInstanceValid(w.Item)) w.Item.QueueFree();
		_on.RemoveAll(w => w.Gone);
	}

	/// <summary>Whether somebody's in the shop: then they aren't in the street.</summary>
	public Func<string, bool>? Inside { get; set; }

	private string Next()
	{
		// (nobody's in two places at once)
		var from = _pool.Where(c => c != _last && _on.All(w => w.Cut != c) && Inside?.Invoke(c) != true).ToList();
		if (from.Count == 0) from = Anybody.Where(c => Inside?.Invoke(c) != true && _on.All(w => w.Cut != c)).DefaultIfEmpty(Anybody[0]).ToList();
		return _last = from[(int)(_rng.Randi() % (uint)from.Count)];
	}

	/// <summary>What has fallen, and stayed.</summary>
	private sealed partial class Bank : Control
	{
		private readonly Vector2 _size;
		private readonly float _ground;
		private float _high;
		public Bank(Vector2 size, float ground) { _size = size; _ground = ground; MouseFilter = MouseFilterEnum.Ignore; }
		public float High { get => _high; set { _high = value; Visible = value > 0.5f; QueueRedraw(); } }
		public override void _Draw()
		{
			var top = new List<Vector2>();
			var foot = _size.Y - 4;
			for (var i = 0; i <= 64; i++) { var a = i * _size.X / 64; top.Add(new Vector2(a, foot - High * (1 + 0.34f * MathF.Sin(a * 0.031f + 0.6f) + 0.14f * MathF.Sin(a * 0.083f)))); }
			var all = new List<Vector2>(top) { new(_size.X, _size.Y), new(0, _size.Y) };
			DrawColoredPolygon(all.ToArray(), Kit.White);
			DrawPolyline(top.ToArray(), new Color(Print.Ink, 0.6f), 2, true);
		}
	}

	/// <summary>The lamp in the street, when it's lit.</summary>
	private sealed partial class Lamp : Control
	{
		private double _t;
		public Lamp() => MouseFilter = MouseFilterEnum.Ignore;
		public override void _Process(double delta) { if (!Motion.Boils) return; _t += delta; if (_t > 0.14) { _t = 0; QueueRedraw(); } }
		public override void _Draw()
		{
			DrawColoredPolygon(new[] { new Vector2(-11, -13), new Vector2(11, -13), new Vector2(7, 15), new Vector2(-7, 15) }, Kit.White);
			var k = Motion.Boils ? GD.Randf() * 2 : 1;
			DrawPolyline(new[] { new Vector2(-4, 9), new Vector2(-3, 2), new Vector2(0, -6 - k), new Vector2(3, 2), new Vector2(4, 9) }, Print.Ink, 1.4f, true);
		}
	}
}
