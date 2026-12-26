using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// What the year was for has been bought. It isn't another pigeonhole: there's a picture of it, with somebody in it, and the bar runs to its end and
/// is stamped, and the band has a turn.
/// </summary>
public partial class BoughtCard : Control
{
	private const float X = 270, Y = 64, W = 740, H = 690;
	private readonly BigGoal _goal;
	private readonly Control _slip = new() { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(1280, 800), PivotOffset = new Vector2(640, 380) };
	private readonly Face _face;
	private readonly List<Control> _words = new();
	private readonly Button _on;
	private readonly YearMain _main;
	private Settling? _settled;

	/// <param name="what">Only to have a look at one of them (<c>--try-bought ward</c>).</param>
	public BoughtCard(YearMain main, string what = "")
	{
		_main = main;
		var g = main.G;
		// (there's another thing to be after already)
		_goal = g.Bars().FirstOrDefault(b => b.Kind == "goal") ?? g.Big();
		MouseFilter = MouseFilterEnum.Stop;
		LargePrint.NoFit(this);
		AddChild(_slip);
		var card = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		card.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 6, 0));
		_slip.AddChild(Kit.At(card, X, Y, W, H));
		var picture = Kit.At(new BoughtPicture(what.Length > 0 ? what : g.Goal ?? "", g.S.Flags.Contains("goal2")), X + 34, Y + 30, BoughtPicture.Wide, BoughtPicture.High);
		_slip.AddChild(picture);
		var C = HorizontalAlignment.Center;
		var name = Game.Cap(g.GoalName);
		_slip.AddChild(Kit.At(Kit.Wood(name, name.Length > 24 ? 32 : 38, C, wrap: false), X + 20, Y + 374, W - 40, 50));
		_slip.AddChild(_face = Kit.At(new Face(_goal), X + 34, Y + 430, W - 68, 70));
		void Say(string s, int px, float y) { if (s.Length == 0) return; var l = Kit.Italic(s, px, C); _slip.AddChild(Kit.At(l, X + 40, y, W - 80, 60)); _words.Add(l); }
		Say(_goal.Line, 25, Y + 520);
		_on = Kit.Lever(T("GO ON ☞"), 340, 58, Go, 24);
		_on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 7, 0));
		_slip.AddChild(Kit.At(_on, X + W / 2 - 170, Y + H - 84, 340, 58));
		Settling.Not(_on);
		_on.ButtonDown += () => _meant = _settled is { Done: true };
		YearMain.Start(_on);
	}
	private bool _meant;

	public override void _Ready()
	{
		foreach (var w in _words) w.Modulate = Colors.Transparent;
		if (Motion.S(1) <= 0) { _t = 9; Show(9); return; }
		Show(0);
	}

	// (it's a card over the table, so everything else is stopped: it keeps its own time)
	private double _t;
	private bool _rang, _shown;
	private const float Runs = 0.45f, Ran = 1.15f, Hit = 1.32f, Says = 1.75f, All = 2.3f;
	public override void _Process(double delta)
	{
		if (_shown) return;
		_t += Math.Min(delta, 0.05) * (Motion.Now == Motion.Level.Less ? 4 : 1);
		Show((float)_t);
	}

	private void Show(float t)
	{
		float In(float a, float b) => Math.Clamp((t - a) / (b - a), 0, 1);
		var drop = Cues.Eased(In(0, 0.26f), Ease.Back);
		_slip.Position = new Vector2(0, -120 * (1 - drop));
		_slip.Modulate = new Color(1, 1, 1, Math.Min(1, t / 0.12f));
		_face.Run = Cues.Eased(In(Runs, Ran), Ease.Both);
		_face.Hit = In(Hit - 0.14f, Hit);
		// everything on the table jumps, when it's stamped
		if (t > Hit && t < Hit + 0.16f && Motion.Boils) _slip.Position += new Vector2(0, 5 * MathF.Cos((t - Hit) * 60) * (1 - (t - Hit) / 0.16f));
		if (!_rang && t >= Hit) { _rang = true; Sfx.Play("slam"); Sfx.Play("goal"); Music.Sting("goal"); }
		foreach (var w in _words) w.Modulate = new Color(1, 1, 1, In(Says, Says + 0.3f));
		if (t < All) return;
		_shown = true;
		AddChild(_settled = new Settling(null, _hurried ? 0.6 : 0.2, _on));
	}

	/// <summary>Any press puts all of it at its end.</summary>
	public override void _Input(InputEvent e)
	{
		if (_shown || e is not (InputEventKey { Pressed: true, Keycode: Key.Space or Key.Enter or Key.KpEnter or Key.Right } or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })) return;
		GetViewport().SetInputAsHandled();
		// (it came up by itself)
		if (_t < 0.6 || e is InputEventKey { Echo: true }) return;
		_hurried = true;
		_t = 9;
	}
	private bool _hurried;

	private void Go() { if (_meant) _main.CloseCard(); }

	/// <summary>The bar, run to its end, and what's stamped across it.</summary>
	private sealed partial class Face : Control
	{
		private readonly BigGoal _g;
		private float _run, _hit;
		public float Run { set { _run = value; QueueRedraw(); } }
		public float Hit { set { _hit = value; QueueRedraw(); } }
		public Face(BigGoal g) { _g = g; MouseFilter = MouseFilterEnum.Ignore; }
		public override void _Draw()
		{
			Icon.Bar(this, new Rect2(0, 20, Size.X, 26), 0.7f + 0.3f * _run, 0.3f * (1 - _run), 0);
			if (_hit > 0) ListLeaf.Stamp(this, new Vector2(Size.X / 2, 33), _g.Stamp.Length > 0 ? _g.Stamp : T("BOUGHT"), 32, _hit);
		}
	}
}

/// <summary>What was bought, with somebody in it.</summary>
public partial class BoughtPicture : Control
{
	/// <summary>What size it's drawn, whatever size it's shown.</summary>
	public const float Wide = 672, High = 306;
	private readonly TextureRect[] _wheels = Array.Empty<TextureRect>();
	private double _t;

	public BoughtPicture(string what, bool second)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
		var floor = High;
		Puppet Somebody(string cut, float tall, float x, bool left = false) { var p = new Puppet(cut, tall, new Vector2(x, floor), 1, left) { TalksWith = false, Halo = 2.5f }; return p; }
		switch (what)
		{
			case "works":
				AddChild(Cutout.Pic("street_far", -20, 20, 720, 0.45f, 0, 0));
				_wheels = new[] { (238f, 60f, 40f), (110f, 330f, 26f) }.Select(w => { var r = DeskArt.Pic("press_wheel", w.Item2, w.Item3, w.Item1, 1, 0.1f, 1); r.PivotOffset = r.Size / 2; AddChild(r); return r; }).ToArray();
				AddChild(Cutout.Pic("still", 392, floor - 232, 252, 1, 2, 0.4f));
				if (second) AddChild(Cutout.Pic("still", 560, floor - 180, 196, 1, 2, 0.4f));
				AddChild(Somebody("wc_proprietor", 214, 330, true));
				break;
			case "ward":
				AddChild(new Wall { Size = new Vector2(Wide, High) });
				// six of them, in two rows; or twelve, in three
				for (var row = second ? 0 : 1; row < 3; row++)
				{
					var (many, w, foot) = row switch { 0 => (5, 96f, 168f), 1 => (second ? 4 : 3, second ? 126f : 150f, 226f), _ => (3, 176f, 300f) };
					for (var i = 0; i < many; i++)
					{
						var (x, y) = (18 + i * (w + 14) + (2 - row) * 16, foot - w * 380 / 660);
						var tone = row switch { 0 => 0.5f, 1 => 0.75f, _ => 1 };
						AddChild(Cutout.Pic("bed_near_back", x, y, w, tone, 0, 0.1f));
						AddChild(Cutout.Pic((i + row) % 3 == 0 ? "infant_awake" : "infant_asleep", x + w * 0.3f, y + w * 0.12f, w * 0.42f, tone, 0, 0.9f));
						AddChild(Cutout.Pic("bed_near_front", x, y, w, tone, 0, 0.1f));
					}
				}
				AddChild(Somebody("wc_lady_b", 236, 600, true));
				break;
			default:
				AddChild(Cutout.Pic("street_far", -240, -60, 1150, 1, 0, 0.1f));
				AddChild(Somebody("wc_proprietor", 230, 470));
				AddChild(Somebody(second ? "wc_mother_b" : "wc_oldman", 216, 600, true));
				break;
		}
	}

	public override void _Process(double delta)
	{
		if (!Motion.Boils) return;
		_t += Math.Min(delta, 0.05);
		for (var i = 0; i < _wheels.Length; i++) _wheels[i].RotationDegrees = (float)_t * (i == 0 ? 46 : -46 * 238 / 110f);
	}

	public override void _Ready()
	{
		var frame = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = Size };
		frame.Draw += () => { frame.DrawRect(new Rect2(0, 303, Size.X, 3), Print.Ink); frame.DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink, false, 6); };
		AddChild(frame);
	}

	public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
}
