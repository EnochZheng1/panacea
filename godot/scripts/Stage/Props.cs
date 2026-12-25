using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>Small things that are drawn as they're wanted, and have no picture of their own.</summary>
public abstract partial class Prop : Control
{
	protected Prop() => MouseFilter = MouseFilterEnum.Ignore;
}

/// <summary>A coin, sliding on its edge or lying flat.</summary>
public sealed partial class Coin : Prop
{
	private readonly float _r;
	public Coin(bool dollar = false) => _r = dollar ? 13 : 9;
	/// <summary>How far it has turned over, in turns.</summary>
	public float Turn { set => Scale = new Vector2(Math.Max(0.16f, Math.Abs(MathF.Cos(value * MathF.PI * 2))), 1); }
	public override void _Draw()
	{
		DrawCircle(Vector2.Zero, _r + 2, Print.Paper);
		DrawCircle(Vector2.Zero, _r, Print.Ink);
		DrawCircle(Vector2.Zero, _r - 1.6f, Kit.White);
		DrawCircle(Vector2.Zero, _r * 0.34f, Print.Ink);
	}
}

/// <summary>The flag that goes up on the till, with the sum on it.</summary>
public sealed partial class Flag : Prop
{
	private string _sum = "";
	public string Sum { get => _sum; set { _sum = value; QueueRedraw(); } }
	public override void _Draw()
	{
		if (_sum.Length == 0) return;
		var w = Math.Max(48, Print.Rye.GetStringSize(_sum, HorizontalAlignment.Left, -1, 17).X + 18);
		DrawRect(new Rect2(-3, -2, 6, 26), Print.Ink);
		DrawRect(new Rect2(-w / 2 - 2, -26, w + 4, 28), Print.Paper);
		DrawRect(new Rect2(-w / 2, -24, w, 24), Print.Ink);
		DrawRect(new Rect2(-w / 2 + 2, -22, w - 4, 20), Kit.White);
		DrawString(Print.Rye, new Vector2(-w / 2, -5.5f), _sum, HorizontalAlignment.Center, w, 17, Print.Ink);
	}
}

/// <summary>What's painted on the window, for the street to read: from in here it's the wrong way round. It isn't a label, since it's nobody's to read.</summary>
public sealed partial class Lettering : Prop
{
	private string _name = "", _under = "";
	private Color _ink = new("3b3836");
	public Lettering() => Size = new Vector2(384, 80);
	public void Say(string name, string under) { if (_name == name && _under == under) return; _name = name; _under = under; QueueRedraw(); }
	public Color Ink { get => _ink; set { if (_ink == value) return; _ink = value; QueueRedraw(); } }
	public override void _Draw()
	{
		DrawSetTransform(new Vector2(384, 0), 0, new Vector2(-1, 1));
		var size = 28;
		while (size > 14 && Print.Rye.GetStringSize(_name, HorizontalAlignment.Left, -1, size).X > 356) size--;
		DrawString(Print.Rye, new Vector2(0, 28), _name, HorizontalAlignment.Center, 384, size, _ink);
		DrawString(Print.FellIt, new Vector2(0, 53), _under, HorizontalAlignment.Center, 384, 20, _ink);
	}
}

/// <summary>The fire, between the bars of the stove, and under the still.</summary>
public sealed partial class Fire : Prop
{
	private readonly Rect2 _at;
	private readonly int _bars;
	private double _t;
	private readonly float[] _h;
	public Fire(Rect2 at, int bars) { _at = at; _bars = bars; _h = Enumerable.Repeat(0.6f, bars).ToArray(); }
	public override void _Process(double delta)
	{
		if (!Motion.Boils) return;
		_t += delta;
		if (_t < 0.125) return;
		_t = 0;
		for (var i = 0; i < _bars; i++) _h[i] = Mathf.Lerp(_h[i], (float)GD.RandRange(0.25, 1.0), 0.7f);
		QueueRedraw();
	}
	public override void _Draw()
	{
		DrawRect(_at, Print.Ink);
		var w = _at.Size.X / _bars;
		for (var i = 0; i < _bars; i++)
		{
			var h = _at.Size.Y * (0.35f + 0.65f * _h[i]);
			var x = _at.Position.X + i * w + 1.5f;
			var foot = _at.End.Y - 1;
			DrawColoredPolygon(new[] { new Vector2(x, foot), new Vector2(x, foot - h * 0.55f), new Vector2(x + (w - 3) * 0.5f, foot - h), new Vector2(x + w - 3, foot - h * 0.6f), new Vector2(x + w - 3, foot) }, i % 2 == 0 ? Kit.White : Print.Paper);
		}
	}
}

/// <summary>Puffs of steam, or smoke, or breath: paper ones, turned over by hand.</summary>
public sealed partial class Puffs : Prop
{
	private readonly List<(float X, float Y, float R, float Age)> _on = new();
	private readonly float _every, _up;
	private double _t, _step;
	public bool Going { get; set; } = true;
	public Puffs(float every = 0.7f, float up = 26) { _every = every; _up = up; }
	public void One(float r = 5) => _on.Add((0, 0, r, 0));
	public override void _Process(double delta)
	{
		if (!Motion.Boils) { return; }
		_t += delta; _step += delta;
		if (Going && _t > _every) { _t = -GD.Randf() * 0.4f; One(2.4f + GD.Randf() * 1.6f); }
		// (twelve a second: it's a paper cloud on a wire)
		if (_step < 1 / 12.0 || _on.Count == 0) return;
		var dt = (float)_step; _step = 0;
		for (var i = 0; i < _on.Count; i++) { var p = _on[i]; _on[i] = (p.X + (6 * MathF.Sin(p.Age * 3 + i) + 5) * dt, p.Y - _up * dt, p.R + 2.6f * dt, p.Age + dt); }
		_on.RemoveAll(p => p.Age > 1.9f);
		QueueRedraw();
	}
	public override void _Draw()
	{
		foreach (var (x, y, r, age) in _on)
		{
			// it breaks up rather than fading
			var whole = age < 1.3f;
			DrawCircle(new Vector2(x, y), r + 1.2f, new Color(Print.Ink, 0.7f));
			DrawCircle(new Vector2(x + r * 0.7f, y + 1), r * 0.7f + 1.2f, new Color(Print.Ink, 0.7f));
			DrawCircle(new Vector2(x, y), r, Kit.White);
			DrawCircle(new Vector2(x + r * 0.7f, y + 1), r * 0.7f, Kit.White);
			if (!whole) DrawCircle(new Vector2(x - r * 0.2f, y + r * 0.3f), r * (age - 1.3f) * 1.5f, Print.Paper);
		}
	}
}

/// <summary>Bits of paper, thrown: the snow that comes in at the door, or the dust when the press comes down.</summary>
public sealed partial class Bits : Prop
{
	private readonly List<(Vector2 At, Vector2 V, float R, float Age)> _on = new();
	private double _step;
	public void Throw(int n, Vector2 from, Vector2 to, float spread)
	{
		if (!Motion.Boils) return;
		for (var i = 0; i < n; i++) _on.Add((from + new Vector2(0, (float)GD.RandRange(-1.0, 1.0) * spread), (to - from) * (float)GD.RandRange(0.5, 1.4), (float)GD.RandRange(1.5, 3.4), (float)GD.RandRange(-0.25, 0.0)));
	}
	public override void _Process(double delta)
	{
		if (_on.Count == 0) return;
		_step += delta;
		if (_step < 1 / 12.0) return;
		var dt = (float)_step; _step = 0;
		for (var i = 0; i < _on.Count; i++)
		{
			var p = _on[i];
			if (p.Age < 0) { _on[i] = p with { Age = p.Age + dt }; continue; }
			_on[i] = (p.At + p.V * dt + new Vector2(5 * MathF.Sin(p.Age * 6 + i), 0), p.V * MathF.Exp(-dt * 1.7f) + new Vector2(0, 46 * dt), p.R, p.Age + dt);
		}
		_on.RemoveAll(p => p.Age > 1.7f);
		QueueRedraw();
	}
	public override void _Draw()
	{
		foreach (var p in _on) if (p.Age >= 0) { DrawCircle(p.At, p.R + 1, new Color(Print.Ink, 0.55f)); DrawCircle(p.At, p.R, Kit.White); }
	}
}

/// <summary>A blind on a roller. Whoever is waiting outside is seen on it.</summary>
public sealed partial class Blind : Prop
{
	private float _down = 1;
	private readonly float _w, _h;
	public Blind(float w, float h) { _w = w; _h = h; ClipContents = true; Size = new Vector2(w, h); }
	public float Down { get => _down; set { _down = value; Size = new Vector2(_w, Math.Max(12, _h * Math.Max(0, value))); QueueRedraw(); } }
	public override void _Draw()
	{
		var h = _h * Math.Max(0, _down);
		DrawRect(new Rect2(0, 0, _w, h), new Color("d6d0c2"));
		for (var y = 9f; y < h; y += 7) DrawLine(new Vector2(0, y), new Vector2(_w, y), new Color(Print.Ink, 0.14f), 1);
		DrawRect(new Rect2(0, Math.Max(0, h - 7), _w, 5), Print.Ink);
		DrawRect(new Rect2(0, 0, _w, 9), Print.Ink);
		DrawLine(new Vector2(2, 3), new Vector2(_w - 2, 3), Print.Paper, 1.2f);
	}
}
