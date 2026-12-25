using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>The planes a set is hung in, from the back to the front. The words go over all of them, on the screen itself.</summary>
public enum Depth
{
	/// <summary>What's outside: printed palest.</summary>
	Street,
	/// <summary>The wall, with holes in it, and what's hung on it.</summary>
	Wall,
	/// <summary>Whoever's waiting, and what stands about.</summary>
	Room,
	/// <summary>The dark. Whoever stands in front of it can always be seen.</summary>
	Dark,
	/// <summary>Whoever's being talked to.</summary>
	Front,
	/// <summary>What's between you: the counter, and what's on it.</summary>
	Counter,
	/// <summary>The color of the paper at this hour.</summary>
	Wash,
}

/// <summary>
/// A set: flats, one behind another, that shift a hair against each other as the pointer moves; the hour, the weather, and the
/// lamps. The shop is one (<see cref="Shop"/>), and so is the back room; behind a door on the round there's another.
/// <c>new StageSet("back")</c> takes the pictures <c>back_wall</c> and <c>back_bench</c> for its wall and its counter if there are
/// such pictures, and is planked and bare if there aren't.
/// </summary>
public partial class StageSet : Control
{
	/// <summary>How far each plane goes with the pointer, in points; and whether they do. (It's been cut from this beta: it works.)</summary>
	private static readonly float[] Shift = { 1, 2, 4, 0, 7, 10, 0 };
	public static bool Parallax { get; set; }
	private readonly Control[] _planes = new Control[7];
	private readonly ColorRect _dark, _wash;
	private readonly Glow _flame = new() { Visible = false };
	private bool _hung;
	private Vector2 _ease;
	private float _in = 1, _inTo = 1, _inSpeed;
	private Vector2 _about = new(640, 330);
	private Vector2 _knock;
	private double _knocked;

	private float _d, _dTo, _sun, _sunTo;
	private Color _w = Colors.White, _wTo = Colors.White;
	private Vector4[] _lamps = new Vector4[6], _lampsTo = new Vector4[6];

	/// <summary>Which flats it was hung with.</summary>
	public string Flats { get; }
	public Street? Street { get; protected set; }
	/// <summary>Whether the lamp is.</summary>
	public bool Lit { get; protected set; }

	public StageSet(string flats)
	{
		Flats = flats;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		for (var i = 0; i < 7; i++) AddChild(_planes[i] = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_dark = Cutout.Sheet("lamplight", -20, 0, 1320, 800);
		_dark.Tell("size", new Vector2(1320, 800));
		_dark.Visible = false;
		Plane(Depth.Dark).AddChild(_dark);
		Plane(Depth.Dark).AddChild(_flame);
		_wash = new ColorRect { Position = new Vector2(-20, 0), Size = new Vector2(1320, 800), MouseFilter = MouseFilterEnum.Ignore, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul } };
		Plane(Depth.Wash).AddChild(_wash);
		if (flats == "shop") return;
		var wall = Plane(Depth.Wall);
		var art = Cutout.Has(flats + "_wall") ? flats + "_wall" : Cutout.Has(flats) ? flats : null;
		if (art != null) wall.AddChild(Cutout.Pic(art, -20, 0, 1320, flats == "back" ? 0.62f : 1, 0, 0.1f));
		else wall.AddChild(new Planks { Position = new Vector2(-20, 0), Size = new Vector2(1320, 560) });
		if (Cutout.Has(flats + "_bench")) Plane(Depth.Counter).AddChild(Cutout.Pic(flats + "_bench", -20, 636, 1320, 1, 0, 0));
		else Plane(Depth.Counter).AddChild(Cutout.Pic("shop_counter", -20, 538, 1320, 1, 0, 0));
	}

	/// <summary>Another screen is on: it's there still, and nothing in it moves.</summary>
	public virtual void Rest() { Visible = false; ProcessMode = ProcessModeEnum.Disabled; }
	/// <summary>The screen that's in front of it. When one takes over from another, the last one only goes after the next has come, and isn't to take the set with it.</summary>
	public Node? User { get; set; }
	public void Rest(Node by) { if (User == null || User == by) Rest(); }

	public Control Plane(Depth n) => _planes[(int)n];
	public Control Plane(int n) => _planes[n];

	// ---------- light ----------

	private static readonly float[] Sunset = { 16.8f, 17.5f, 18.1f, 18.7f, 19.2f, 19.5f, 19.4f, 18.9f, 18.1f, 17.3f, 16.6f, 16.5f };

	/// <summary>The hour, from where the shop has got to in the queue: the day goes by as they're served.</summary>
	public static float HourAt(int month, int at, int count) => 8.5f + (Sunset[Weather.Season(month) - 1] + 1.2f - 8.5f) * (count <= 1 ? 0.35f : Math.Min(1, at / (float)(count - 1)) * (count < 4 ? 0.8f : 1));

	/// <summary>
	/// The light in the shop, by the hour, the month, the weather, and whether there's gas in the lamp or something newer.
	/// It comes on slowly, unless it's told to be there now.
	/// </summary>
	public void Light(float hour, int month, Weather sky, bool electric = false, bool now = false)
	{
		var m = Weather.Season(month);
		var set = Sunset[m - 1];
		float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
		var dusk = Smooth(set - 1.6f, set, hour);
		var night = Smooth(set - 0.2f, set + 0.8f, hour);
		var early = 1 - Smooth(6.2f, 8f, hour);
		dusk = Math.Max(dusk, early); night = Math.Max(night, early * 0.9f);
		var gloom = sky.Sky is Sky.Rain or Sky.Fog or Sky.Blizzard ? 0.12f : sky.Snowing ? 0.06f : 0.03f;
		var room = Mathf.Lerp(Mathf.Lerp(gloom, 0.36f, dusk), 0.52f, night);
		var outside = Mathf.Lerp(Mathf.Lerp(sky.Sky is Sky.Rain ? 0.12f : 0, 0.35f, dusk), 0.74f, night);
		Lit = dusk > 0.45f || electric;
		var cold = m is 12 or 1 or 2 or 11 or 3;
		var day = m is 12 or 1 or 2 ? new Color("f6f4f0") : m is 6 or 7 or 8 ? new Color("fbf5e4") : new Color("f7f3ea");
		var wash = day.Lerp(new Color("f5ecd8"), dusk).Lerp(new Color("f3e8d2"), night);
		if (electric) { room = 0.30f; wash = new Color("f6f2e4"); }
		// daylight comes in at the window, and at the door; the lamp, once there's none of that; the stove, when it's lit; and the fire
		// under the still. (Each keeps its own place in the list: they come up and go down where they are)
		var lamps = new[]
		{
			new Vector4(210, 270, 900 - 200 * dusk, 0.95f * (1 - night) * (1 - 0.5f * dusk)),
			electric ? new Vector4(944, 138, 900, 1) : new Vector4(944, 138, 620, Lit ? 0.98f : 0),
			new Vector4(1224, 398, Mathf.Lerp(170, 240, dusk), cold ? Mathf.Lerp(0.5f, 0.7f, dusk) : 0),
			new Vector4(20, 520, 190, 0.8f * Math.Max(0.3f, dusk)),
			new Vector4(1050, 260, 250, 0.75f * (1 - night)),
		};
		_sunTo = sky.Falls || sky.Sky == Sky.Fog ? 0 : 0.95f * (1 - dusk);
		_dark.Tell("flicker", Motion.Boils && !electric ? 1f : 0f);
		_flame.Electric = electric;
		Room(room, lamps, wash, now);
		Street?.Dark(outside, now);
	}

	/// <summary>The darkness of a room with lamps in it at these places: x, y, how far they reach, how strongly.</summary>
	public void Lamps(float dark, params Vector4[] lamps) { Lit = lamps.Length > 0; _sunTo = 0; Room(dark, lamps, _w, true); }

	/// <summary>The color of the paper: everything on the stage is printed on it.</summary>
	public Color Paper { set { _wTo = _w = value; _wash.Color = value; } }

	private void Room(float dark, IEnumerable<Vector4> lamps, Color wash, bool now)
	{
		_dTo = dark; _wTo = wash;
		_lampsTo = lamps.Take(6).Concat(Enumerable.Repeat(Vector4.Zero, 6)).Take(6).ToArray();
		if (now || Motion.Now == Motion.Level.None) { _d = _dTo; _w = _wTo; _sun = _sunTo; _lamps = _lampsTo.ToArray(); }
		Shade();
	}

	/// <summary>The two panes that have a darkness of their own.</summary>
	protected void Panes(Rect2 a, Rect2 b)
	{
		Vector4 V(Rect2 r) => new(r.Position.X + 20, r.Position.Y, r.End.X + 20, r.End.Y);
		_dark.Tell("pane", V(a)); _dark.Tell("pane2", V(b));
	}

	/// <summary>Where the flame is, for a set that has a lamp hung in it.</summary>
	public void HangFlame(Control on, Vector2 at) { _hung = true; _flame.GetParent()?.RemoveChild(_flame); _flame.Position = at; on.AddChild(_flame); }

	protected void HideFlame() => _flame.Visible = false;

	private void Shade()
	{
		_dark.Visible = _d > 0.02f;
		_dark.Tell("dark", _d);
		_dark.Tell("beam", _sun);
		// (the sheet hangs 20 out at the side)
		_dark.Tell("lamps", _lamps.Select(l => l.W <= 0 ? Vector4.Zero : new Vector4(l.X + 20, l.Y, Math.Max(1, l.Z), l.W)).ToArray());
		_wash.Color = _w;
		if (IsInstanceValid(_flame)) _flame.Visible = Lit && _hung;
	}

	// ---------- the camera, such as it is ----------

	/// <summary>A knock: the door, the platen, the till when somebody's been cheated.</summary>
	public void Knock(float px) { if (Motion.Boils) { _knock = new Vector2(0, px); _knocked = 0; } }

	/// <summary>Comes in a little closer. Nothing's in a hurry about it.</summary>
	public void PushIn(float to, float seconds, Vector2? about = null)
	{
		if (!Motion.Boils) return;
		if (about is { } a) _about = a;
		_inTo = to;
		_inSpeed = Math.Abs(to - _in) / Math.Max(0.05f, seconds);
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.1);
		var moving = false;
		if (Math.Abs(_d - _dTo) > 0.003f || Math.Abs(_sun - _sunTo) > 0.01f || Enumerable.Range(0, 6).Any(i => (_lamps[i] - _lampsTo[i]).LengthSquared() > 0.001f))
		{
			var f = 1 - MathF.Exp(-dt * 1.6f * Math.Max(1, Motion.Rush));
			_d = Mathf.Lerp(_d, _dTo, f); _sun = Mathf.Lerp(_sun, _sunTo, f); _w = _w.Lerp(_wTo, f);
			// a lamp that wasn't there comes up where it is
			for (var i = 0; i < 6; i++) _lamps[i] = _lamps[i].W <= 0.02f ? _lampsTo[i] with { W = Mathf.Lerp(_lamps[i].W, _lampsTo[i].W, Math.Max(f, 0.08f)) } : _lamps[i].Lerp(_lampsTo[i].Z <= 1 ? _lamps[i] with { W = 0 } : _lampsTo[i], f);
			moving = true;
		}
		if (moving) Shade();
		if (!Motion.Boils) return;
		var at = GetViewport().GetMousePosition();
		var want = new Vector2(Math.Clamp((at.X - 640) / 640, -1, 1), Math.Clamp((at.Y - 400) / 400, -1, 1));
		if (!Parallax) want = Vector2.Zero;
		_ease = _ease.Lerp(want, 1 - MathF.Exp(-dt * 6));
		_in = Mathf.MoveToward(_in, _inTo, _inSpeed * dt);
		_knocked += dt;
		if (_knocked > 0.12) _knock = Vector2.Zero; else if (_knocked > 0.05 && _knock.Y > 0) _knock = new Vector2(_knock.Y * 0.3f, -_knock.Y * 0.4f);
		for (var i = 0; i < 7; i++)
		{
			_planes[i].Scale = new Vector2(_in, _in);
			_planes[i].Position = (1 - _in) * _about - new Vector2(_ease.X * Shift[i], _ease.Y * Shift[i] * 0.35f) + (i is 3 or 6 ? Vector2.Zero : _knock);
		}
	}

	/// <summary>The planked wall, for wherever nobody has painted a better one.</summary>
	private sealed partial class Planks : Control
	{
		public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
		public override void _Draw()
		{
			DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
			for (var y = 13f; y < 470; y += 14f) DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color(Print.Ink, 0.16f), 1f);
			DrawRect(new Rect2(0, 466, Size.X, 8), new Color(Print.Ink, 0.72f));
			for (var i = -14; i < 26; i++) DrawLine(new Vector2(660 + (i - 6) * 74, 474), new Vector2(660 + (i - 6) * 130, 560), new Color(Print.Ink, 0.5f), 1.4f);
		}
	}

	/// <summary>The flame in the lamp: three, cut out, and shown by turns.</summary>
	private sealed partial class Glow : Control
	{
		private double _t;
		private int _n;
		public bool Electric { get; set; }
		public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
		public override void _Process(double delta) { if (!Motion.Boils || Electric) return; _t += delta; if (_t < 0.125) return; _t = 0; _n++; QueueRedraw(); }
		public override void _Draw()
		{
			if (Electric)
			{
				DrawCircle(Vector2.Zero, 11, Kit.White);
				DrawArc(Vector2.Zero, 11, 0, 6.3f, 20, Print.Ink, 2, true);
				DrawPolyline(new[] { new Vector2(-4, 4), new Vector2(-2, -3), new Vector2(0, 3), new Vector2(2, -3), new Vector2(4, 4) }, Print.Ink, 1.3f, true);
				return;
			}
			DrawCircle(Vector2.Zero, 11, Kit.White);
			var k = (_n % 3) switch { 0 => 0f, 1 => 1.6f, _ => -1.2f };
			var f = new[] { new Vector2(-7, 3), new Vector2(-4 - k * 0.4f, -5), new Vector2(k, -13 - Math.Abs(k)), new Vector2(4 - k * 0.4f, -5), new Vector2(7, 3), new Vector2(0, 8) };
			DrawColoredPolygon(f, Kit.White);
			DrawPolyline(f.Append(f[0]).ToArray(), Print.Ink, 1.6f, true);
		}
	}
}
