using System;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// The page is read on the counter, by the window: whoever goes past in the street goes over it, as a shadow. It's thin enough to read through, and
/// the print keeps still. Only if everything's to move.
/// </summary>
public partial class ShadowsOver : Control
{
	private static readonly string[] Anybody = { "wc_clerk_b", "wc_mother_b", "wc_oldman_b", "wc_lady", "wc_policeman", "wc_postman", "wc_seamstress_c", "wc_widow_c", "wc_boy", "wc_carpenter", "wc_clerk_c", "wc_newcomer" };
	private const float Thin = 0.15f;
	private readonly Node2D _light = new();
	private readonly RandomNumberGenerator _rng = new();
	private readonly float _tall;
	private float _next;
	private static ShaderMaterial? _shade;
	private static ShaderMaterial Shade()
	{
		var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/shadow_over.gdshader") };
		m.SetShaderParameter("thin", Thin);
		return m;
	}
	private string _last = "";

	/// <param name="tall">How long a shadow somebody has.</param>
	/// <param name="after">How long it is before the first of them.</param>
	public ShadowsOver(float tall = 620, float after = 0.5f)
	{
		_tall = tall;
		_next = after;
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
		// the light's low, and from the left
		_light.Transform = new Transform2D(new Vector2(1, 0), new Vector2(-0.34f, 1), Vector2.Zero);
		AddChild(_light);
		_rng.Randomize();
	}

	public override void _Process(double delta)
	{
		if (!Motion.Boils || !IsVisibleInTree()) return;
		_next -= (float)Math.Min(delta, 0.05);
		if (_next > 0) return;
		_next = _rng.RandfRange(2.2f, 3.6f);
		// (nobody's sent for: it's whoever has been past already, or, if it's nobody, the first two)
		var some = Anybody.Where(c => c != _last && ResourceLoader.HasCached($"res://assets/art/rigs/{c}.png")).ToList();
		if (some.Count < 2) some = Anybody.Take(2).Where(c => c != _last).ToList();
		var cut = _last = some[_rng.RandiRange(0, some.Count - 1)];
		var left = _rng.Randf() < 0.45f;
		var tall = _tall * _rng.RandfRange(0.86f, 1.08f) * (cut == "wc_boy" ? 0.7f : 1);
		// (one thickness, however many pieces there are of them)
		var all = new CanvasGroup { Material = _shade ??= Shade(), FitMargin = 60, ClearMargin = 60 };
		var foot = Size.Y + 0.16f * tall;
		var lean = 0.34f * Size.Y;
		var (from, to) = (left ? Size.X + lean + 150 : -150, left ? -150 : Size.X + lean + 150);
		var p = new Puppet(cut, tall, new Vector2(from, foot), 1, left) { TalksWith = false, Halo = 0 };
		all.AddChild(p);
		_light.AddChild(all);
		p.Walk(new Vector2(to, foot), tall, (Size.X + lean + 300) / _rng.RandfRange(230, 300), all.QueueFree);
	}
}

/// <summary>The shop's cat, wherever there's a warm place: asleep along the foot of whatever's being read, with a tail that isn't.</summary>
public partial class CatBy : Control
{
	private readonly TextureRect _tail, _body, _head, _up;
	private double _flick = 1.2, _ear = 3, _woke = 9;
	private readonly RandomNumberGenerator _rng = new();

	/// <summary>By its feet, and as wide as it's said to be.</summary>
	public CatBy(float x, float foot, float wide)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		var k = wide / 104;
		TextureRect Part(string art, float px, float py) { var t = Cutout.Pic(art, x, foot - wide * 120 / 216, wide, 1, 2, 0.8f); t.PivotOffset = new Vector2(px, py) * k; AddChild(t); return t; }
		_tail = Part("cat_tail", 62, 52); _body = Part("cat_body", 50, 56); _head = Part("cat_head", 22, 48); _up = Part("cat_up", 22, 48);
		_up.Visible = false;
		_rng.Randomize();
	}

	public override void _Process(double delta)
	{
		if (!Motion.Boils) return;
		var d = Math.Min(delta, 0.05);
		_flick += d; _ear += d; _woke -= d;
		if (_flick > 1.5 && _rng.Randf() < d * 1.4) _flick = 0;
		if (_ear > 2 && _rng.Randf() < d * 0.5) _ear = 0;
		if (_woke < -2.2) _woke = _rng.RandfRange(7, 14);
		_tail.RotationDegrees = _flick < 1.05f ? 13 * MathF.Sin((float)_flick * 9) * (1 - (float)_flick / 1.4f) : 1.5f * MathF.Sin((float)Time.GetTicksMsec() / 700f);
		_head.RotationDegrees = _ear < 0.5 ? -5 * MathF.Sin((float)_ear * 12) : 0;
		_body.Scale = new Vector2(1, 1 + 0.012f * MathF.Sin((float)Time.GetTicksMsec() / 640f));
		_up.Visible = _woke < 0; _head.Visible = !_up.Visible;
	}
}

/// <summary>A fly, on the page. It walks a little way, and stops, and washes; it goes round whatever's pointing at it; and it can't read.</summary>
public partial class FlyOn : Control
{
	private readonly Rect2 _on;
	private readonly RandomNumberGenerator _rng = new();
	private Vector2 _at, _to;
	private float _way, _wait = 1.4f, _step;
	private bool _flies = true;

	public FlyOn(Rect2 on)
	{
		_on = on;
		MouseFilter = MouseFilterEnum.Ignore;
		_rng.Randomize();
		_at = new Vector2(on.End.X + 60, on.Position.Y - 90);
		_to = Somewhere();
	}

	private Vector2 Somewhere() => new(_rng.RandfRange(_on.Position.X, _on.End.X), _rng.RandfRange(_on.Position.Y, _on.End.Y));

	public override void _Process(double delta)
	{
		Visible = Motion.Boils;
		if (!Visible) return;
		var d = (float)Math.Min(delta, 0.05);
		// (it doesn't care for a hand)
		if (!_flies && GetLocalMousePosition().DistanceTo(_at) < 46) { _to = Somewhere(); _flies = true; _wait = 0; }
		_step += d;
		if (_wait > 0) { _wait -= d; QueueRedraw(); return; }
		var left = _to - _at;
		var go = (_flies ? 620 : 34) * d;
		if (left.Length() <= go + 0.5f)
		{
			_at = _to; _wait = _rng.RandfRange(0.5f, 2.6f);
			_flies = _rng.Randf() < 0.16f;
			_to = _flies ? Somewhere() : (_at + Vector2.FromAngle(_rng.RandfRange(0, MathF.Tau)) * _rng.RandfRange(16, 70)).Clamp(_on.Position, _on.End);
		}
		else { _way = left.Angle(); _at += left.Normalized() * go + (_flies ? new Vector2(0, 2.4f * MathF.Sin(_step * 30)) : Vector2.Zero); }
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawSetTransform(_at, _way + MathF.PI / 2, Vector2.One * 1.25f);
		var walks = _wait <= 0 && !_flies ? MathF.Sin(_step * 40) * 1.4f : 0;
		if (!_flies) for (var i = -1; i <= 1; i++) foreach (var s in new[] { -1, 1 }) DrawLine(new Vector2(0, i * 1.6f), new Vector2(s * 5.4f, i * 3.6f + s * i * walks), Print.Ink, 0.9f, true);
		// (it washes its hands)
		if (_wait > 0.3f && !_flies) { var w = 0.9f * MathF.Sin(_step * 26); DrawLine(new Vector2(-1, -4), new Vector2(0.8f + w, -7.6f), Print.Ink, 0.9f, true); DrawLine(new Vector2(1, -4), new Vector2(-0.8f + w, -7.6f), Print.Ink, 0.9f, true); }
		DrawColoredPolygon(Oval(new Vector2(0, 1.2f), 2.5f, 4.4f), Print.Ink);
		DrawCircle(new Vector2(0, -4), 2.1f, Print.Ink);
		var open = _flies ? 5.5f + 2 * MathF.Sin(_step * 90) : 1.7f;
		foreach (var s in new[] { -1, 1 }) { var wing = Oval(new Vector2(s * open, 3.2f), 1.9f, 4.6f); DrawColoredPolygon(wing, new Color(Kit.White, 0.85f)); DrawPolyline(wing.Append(wing[0]).ToArray(), Print.Ink, 0.7f, true); }
		DrawSetTransform(Vector2.Zero);
	}
	private static Vector2[] Oval(Vector2 at, float rx, float ry) => Enumerable.Range(0, 12).Select(i => at + new Vector2(rx * MathF.Cos(i * MathF.Tau / 12), ry * MathF.Sin(i * MathF.Tau / 12))).ToArray();
}
