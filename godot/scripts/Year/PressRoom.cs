using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The press. The page has been run in under it, and there's a bar: hold it down, and it resists, and then it goes. The platen lands, the lamp
/// swings, and there's a sheet with your notice on it; and after that it's a machine. The last sheet is thrown at you, and it's the front page.
/// Three times it waits for a hand; from the fourth edition on it runs itself, and quicker; and any press at all puts the page there at once.
/// </summary>
public partial class PressRoom : Control
{
	private static readonly Vector2 Pivot = new(374, 377), Lamp = new(716, 56);
	private const float K = 0.975f, Reach = 356, Up = -9, Gives = 12, Down = 46;
	private readonly YearMain _main;
	private readonly Action _done;
	private readonly Copy? _copy;
	private readonly bool _itself;
	private readonly Control _room = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly TextureRect _platen, _bed, _bar, _hand, _lamp;
	private readonly TextureRect[] _wheels = new TextureRect[2];
	private readonly TextureRect? _string;
	private readonly ColorRect _dark;
	private readonly PressArrow _arrow = new();
	private readonly PressDust _dust = new();
	private readonly PressLine _line = new();
	private readonly Control _flying = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _mark = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly PressSheet _proof = new();
	private readonly PressTicket _count = new();
	private readonly Control _say;
	private readonly Label _how;
	private readonly SubViewport _set = new() { Size = new Vector2I((int)DeskPage.W, 980), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Disable3D = true };
	private Texture2D? _printed;
	private int _frames;
	private enum Doing { Waiting, Going, Over }
	private Doing _now = Doing.Waiting;
	private bool _held, _creaked;
	private float _pull, _grabbed, _dragFrom, _drag, _idle;
	private int _tries;
	// the lamp, on its cord; and how far down the platen is, and the bar, and how fast everything's going
	private float _swing, _swingV, _platenAt, _barAt = Up, _turns, _speed = 40, _shake = 9, _handAway, _ran = 1;
	private float _gone;

	private bool Quick => _itself || _copy == null || Motion.Now != Motion.Level.All;

	public PressRoom(YearMain main, Copy? copy, Action done)
	{
		_main = main; _copy = copy; _done = done;
		var g = main.G;
		_itself = g.S.Books.Count(b => 1885 + (b.Month - 1) / 12 >= g.From) >= 4;
		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Stop;
		MouseDefaultCursorShape = CursorShape.Drag;
		LargePrint.NoFit(this);
		AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_room);

		// what's behind it: the wall, the shaft and its wheels; and the dark, with one lamp in it
		_room.AddChild(DeskArt.Pic("press_room", -20, StripView.High, 1320, 0, 0.1f, 0.8f));
		for (var i = 0; i < 2; i++)
		{
			var w = i == 0 ? 80f : 60f;
			_room.AddChild(_wheels[i] = DeskArt.Pic("press_wheel", (i == 0 ? 864 : 1070) - w / 2, StripView.High + 62 - w / 2, w, 0, 0.1f, 0.8f));
			_wheels[i].PivotOffset = new Vector2(w / 2, w / 2);
		}
		_dark = Cutout.Sheet("lamplight", -10, StripView.High, 1300, 800 - StripView.High);
		_dark.Tell("dark", 0.66f); _dark.Tell("flicker", Motion.Boils ? 1f : 0f);
		_room.AddChild(_dark);
		_room.AddChild(_line);
		_lamp = Cutout.Pic("shop_lamp", Lamp.X - 50, Lamp.Y - 14, 100, 1, 2, 0.1f);
		_lamp.PivotOffset = new Vector2(50, 0);
		_room.AddChild(_lamp);

		// the press
		_room.AddChild(_bed = Cutout.Pic("press_bed", Pivot.X - 280 * K, 566, 560 * K, 1, 2, 0));
		_room.AddChild(_platen = Cutout.Pic("press_platen", -30, 300, 780, 1, 2, 0));
		_room.AddChild(Cutout.Pic("press_frame", -30, 92, 780, 1, 2.4f, 0));
		_room.AddChild(_dust);
		_room.AddChild(_arrow);
		_bar = Cutout.Pic("press_bar", Pivot.X - 32 * K, Pivot.Y - 20 * K, 450 * K, 1, 2.4f, 0);
		_bar.PivotOffset = new Vector2(32 * K, 20 * K);
		_room.AddChild(_bar);
		if (copy == null) { _string = DeskArt.Pic("press_string", 0, 0, 72, 1.6f, 0.1f); _string.PivotOffset = new Vector2(31, 34); _room.AddChild(_string); }
		_hand = DeskArt.Pic("press_hand", 0, 0, 226, 2.4f, 0.5f);
		_hand.PivotOffset = new Vector2(104, 56);
		_hand.Visible = copy != null;
		_room.AddChild(_hand);
		_room.AddChild(_flying);
		_proof.Visible = false;
		_room.AddChild(_proof);

		// what's to be done, and how many there are of it
		var v = Kit.Column(2);
		v.AddChild(Kit.Wood(T("PULL THE BAR"), 28, HorizontalAlignment.Center));
		_how = Kit.Italic(T("Hold it down, or hold the space bar."), LargePrint.Pick(20, 20, 21), HorizontalAlignment.Center);
		v.AddChild(_how);
		_say = Kit.Slip(v, 3, 12, Kit.White);
		_say.MouseFilter = MouseFilterEnum.Ignore;
		_say.Visible = !Quick;
		_room.AddChild(Kit.At(_say, 868, 318, 336));
		_count.Position = new Vector2(28, 706);
		_count.Under = g.PaperDate;
		_room.AddChild(_count);
		_room.AddChild(_mark);

		// the sheet, set as the page was on the desk, for the press to print from
		AddChild(_set);
		_set.AddChild(new DeskPage(g, 980, 900, copy != null) { Name = "page" });
		// (there's one thing to do, and there's a hand on it: it wants no ring round it)
		KeyboardAid.MarkOn(this, _mark);
		YearMain.Start(this);
	}

	public override void _Ready()
	{
		if (_copy is { } c) _set.GetNode<DeskPage>("page").Set(new DeskCopy(c.Remedy, c.Headline, c.Claim, c.Quote, c.Size), true);
		if (Motion.S(1) <= 0) { End(); return; }
		// the music goes; and the press doesn't run till the platen has come down
		_main.Sound("slip", 0.3f);
		Pose();
		var (page, side) = _carried;
		_carried = (null, null);
		if (Motion.Now != Motion.Level.All) { page?.QueueFree(); side?.QueueFree(); return; }
		// the page comes over from the desk in its iron, is laid down on the bed, and the bed's run in under the platen
		var way = Cues.On(this);
		var home = _bed.Position;
		var (lay, run) = Quick ? (0.15f, 0f) : (0.2f, 0.16f);
		var out_ = Quick ? 0 : 170;
		_bed.Position = home - new Vector2(out_, 0);
		if (side != null)
		{
			_room.AddChild(side);
			way.Over(0, 0.16f, f => side.Position = new Vector2(500 * f, 0), Ease.In).At(0.16f, side.QueueFree);
		}
		if (page != null)
		{
			_room.AddChild(page);
			page.PivotOffset = new Vector2(412, 430);
			var to = new Vector2(Pivot.X - out_, 568) - page.PivotOffset;
			way.Over(0, lay, f => { page.Position = to * f - new Vector2(0, 90 * MathF.Sin(f * MathF.PI)); page.Scale = new Vector2(1 - 0.44f * f, 1 - 0.975f * f); }, Ease.Both).At(lay, page.QueueFree);
			way.Sound(lay, "slug", 2, 0.6f);
		}
		if (run > 0) way.Sound(lay, "slide").Over(lay, run, f => _bed.Position = home - new Vector2(out_ * (1 - f), 0));
		way.Go();
	}

	private static (Control? Page, Control? Side) _carried;
	/// <summary>The page off the desk, and the case it was set from, to be seen going: they're only pictures of themselves from here on.</summary>
	public static void Carry(Control page, Control side)
	{
		void Quiet(Node n)
		{
			if (n is Control k) { k.MouseFilter = MouseFilterEnum.Ignore; k.FocusMode = FocusModeEnum.None; }
			foreach (var x in n.GetChildren()) Quiet(x);
		}
		foreach (var c in new[] { page, side }) { Quiet(c); c.ProcessMode = ProcessModeEnum.Disabled; c.GetParent()?.RemoveChild(c); }
		_carried = (page, side);
	}

	// ---------- the hand on it ----------

	private static bool Mine(InputEventKey k) => !k.AltPressed && !k.CtrlPressed && !k.MetaPressed && k.Keycode is not (Key.Escape or Key.G or Key.H or Key.Question or Key.Slash or Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock or Key.Print) && k.Keycode is < Key.F1 or > Key.F35;

	public override void _GuiInput(InputEvent e)
	{
		switch (e)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } m: AcceptEvent(); if (m.Pressed) Grab(m.Position.Y); else Let(); break;
			case InputEventMouseMotion m when _held && _now == Doing.Waiting: _drag = Math.Max(0, m.Position.Y - _dragFrom) / 130; break;
			case InputEventKey k when Mine(k): AcceptEvent(); if (k.Echo) break; if (k.Pressed) Grab(null); else Let(); break;
		}
	}

	private void Grab(float? y)
	{
		if (_main.HasCard || Cues.Held) return;
		// (whoever's tapping at it to make it go is still tapping when it has gone: that isn't somebody who has seen enough)
		if (_now != Doing.Waiting) { if (_gone > 0.4f) End(); return; }
		_held = true; _grabbed = 0; _drag = 0; _dragFrom = y ?? 0; _idle = 0;
		if (!_creaked) { _creaked = true; Sfx.Play("lever", 0, 0.03f, 0.9f); }
	}

	private void Let()
	{
		if (!_held) return;
		_held = false; _creaked = false;
		if (_now != Doing.Waiting) return;
		// let go too soon, and it comes back up. (Nobody has to learn how: the second time, it goes)
		_tries++;
		if (_tries >= 2) _held = true;
		else { _how.Text = T("Hold on to it. It’s heavy."); }
	}

	public override void _Process(double delta)
	{
		Ink();
		if (Cues.Held || _now == Doing.Over) return;
		var dt = (float)Math.Min(delta, 0.05);
		if (_now == Doing.Waiting)
		{
			if (Quick) Go();
			else if (_held)
			{
				_grabbed += dt;
				// it gives a little, and then it's all weight
				var by = _pull < 0.3f ? 5.6f : _pull < 0.86f ? 2.4f : 4f;
				_pull = Math.Max(_pull + dt * by, Math.Min(1, _drag));
				if (_pull >= 1) Go();
			}
			else
			{
				_pull = Math.Max(0, _pull - dt * 5);
				_idle += dt;
				// (somebody has to)
				if (_idle > 6) _held = true;
			}
			if (_now == Doing.Waiting) _barAt = Mathf.Lerp(Up, Gives, _pull) + (_held && _pull > 0.3f ? 0.5f * MathF.Sin(_grabbed * 70) : 0);
		}
		// the lamp's a weight on a string
		_swingV += (-26 * _swing - 1.5f * _swingV) * dt; _swing += _swingV * dt;
		if (_now == Doing.Going && !_itself) _gone += dt; else _gone = 1;
		_shake += dt;
		_turns += _speed * dt;
		Pose();
	}

	/// <summary>Everything where it is now.</summary>
	private void Pose()
	{
		_platen.Position = new Vector2(-30, 300 + 34 * _platenAt);
		_bar.RotationDegrees = _barAt;
		var a = Mathf.DegToRad(_barAt);
		var at = Pivot + Reach * new Vector2(MathF.Cos(a), MathF.Sin(a));
		_hand.Position = at - _hand.PivotOffset + new Vector2(0, _handAway * 460 + (_now == Doing.Waiting && !_held && Motion.Boils ? 1.5f * MathF.Sin(_idle * 2.2f) : 0));
		_hand.RotationDegrees = _barAt * 0.35f - 6;
		if (_string != null) { _string.Position = Pivot + 300 * new Vector2(MathF.Cos(a), MathF.Sin(a)) - _string.PivotOffset; _string.RotationDegrees = _barAt; }
		_lamp.RotationDegrees = Mathf.RadToDeg(_swing);
		var lit = Lamp + 120 * new Vector2(MathF.Sin(-_swing), MathF.Cos(_swing));
		_dark.Tell("lamps", new[] { new Vector4(lit.X + 10, lit.Y - StripView.High, 640, 1), new Vector4(330 + 10, 250 - StripView.High, 330, 0.55f), Vector4.Zero, Vector4.Zero, Vector4.Zero, Vector4.Zero });
		var k = Motion.Now == Motion.Level.All ? _shake < 0.05f ? 8 : _shake < 0.1f ? -3 : 0 : 0;
		_room.Position = new Vector2(0, k * _ran);
		foreach (var w in _wheels) w.RotationDegrees = MathF.Floor(_turns / 9) * 9 * (w == _wheels[0] ? 1 : 1.5f);
		_arrow.Set(_barAt, _now == Doing.Waiting && !Quick, _held);
	}

	/// <summary>The sheet's made into a print as soon as it has been drawn once, with small ones for the line.</summary>
	private void Ink()
	{
		if (_printed != null || ++_frames < 4) return;
		var img = _set.GetTexture().GetImage();
		if (img == null || img.IsEmpty()) return;
		img.GenerateMipmaps();
		_printed = ImageTexture.CreateFromImage(img);
		_proof.Print_ = _line.Print_ = _printed;
		_set.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
	}

	// ---------- and it goes ----------

	private void Go()
	{
		if (_now != Doing.Waiting) return;
		_now = Doing.Going;
		_held = false;
		_say.Visible = false;
		var quick = Quick;
		var c = Cues.On(this);
		var from = _barAt;
		var bar = _copy != null;
		var lead = quick ? 0.1f : 0;
		var hit = lead + (quick ? 0.1f : 0.09f);
		// down it comes
		if (bar) c.Over(lead, hit - lead, f => _barAt = Mathf.Lerp(from, Down, f), Ease.In);
		c.Over(lead, hit - lead, f => _platenAt = f, Ease.In);
		c.At(hit, () =>
		{
			Sfx.Play("slam", 0, 0.02f);
			_shake = 0; _swingV += 2.3f; _speed = 560; _ran = 1;
			_line.Blow(1);
			if (Motion.Now == Motion.Level.All) _dust.Burst(new Vector2(374, 566), 16);
			_main.Sound("press", 0.08f);
		});
		if (bar) c.Over(hit + 0.02f, 0.16f, f => _handAway = f, Ease.In).At(hit + 0.2f, () => _hand.Visible = false).Over(hit + 0.1f, 0.2f, f => _barAt = Mathf.Lerp(Down, -14, f), Ease.Both);
		c.Over(hit + 0.05f, 0.12f, f => _platenAt = 1 - f);
		// and there it is, with the notice on it
		var out_ = hit + 0.08f;
		var fly = quick ? 0.2f : 0.26f;
		c.Sound(out_, "sheet");
		c.At(out_, () => { _proof.Visible = true; _proof.MoveTo(new Vector2(374, 566), new Vector2(0.6f, 0.02f), 0); });
		c.Over(out_, fly, f => _proof.Fly(new Vector2(374, 566), new Vector2(0.6f, 0.02f), 0, new Vector2(1016, 468), new Vector2(0.49f, 0.49f), -5, 90, f));
		// after that it's a machine: closer and closer together, on to the line, and then wherever they like
		float[] beats = quick ? new[] { 0.16f, 0.3f, 0.41f, 0.5f } : new[] { 0.3f, 0.52f, 0.7f, 0.84f, 0.95f, 1.03f, 1.1f };
		for (var i = 0; i < beats.Length; i++)
		{
			var t = hit + beats[i]; var n = i;
			c.At(t, () => { _ran = 0.35f; _shake = 0; _swingV += n % 2 == 0 ? 0.35f : -0.2f; });
			c.Over(t - 0.05f, 0.05f, f => _platenAt = f, Ease.In).Over(t, 0.05f, f => _platenAt = 1 - f);
			c.Sound(t, "sheet", -3, 1 + n * 0.04f);
			c.At(t, () => Off(n, 0.26f));
		}
		var last = hit + beats[^1] + (quick ? 0.06f : 0.07f);
		c.Over(hit, last - hit, f => _count.N = (int)(4000 * f * f), Ease.Even);
		// and that one's yours
		c.Over(last, 0.1f, f => _proof.Fly(new Vector2(1016, 468), new Vector2(0.49f, 0.49f), -5, new Vector2(820, 420), new Vector2(0.02f, 0.86f), -9, 20, f), Ease.In);
		var front = new PressFront(_main.G) { Visible = false };
		_room.AddChild(front);
		c.At(last + 0.1f, () => { _proof.Visible = false; front.Notice(_printed, _set.GetNode<DeskPage>("page").Notice?.Will); front.Visible = true; });
		c.Over(last + 0.1f, 0.16f, f => front.Lie(new Vector2(820, 420).Lerp(new Vector2(640, 394), f), new Vector2(Mathf.Lerp(0.02f, 1.16f, f), Mathf.Lerp(0.72f, 1.16f, f)), Mathf.Lerp(-9, -3.4f, f)), Ease.Out);
		c.At(last + 0.27f, End);
		c.Go();
	}

	/// <summary>One more of them: the first four are hung up, and there's nowhere to put the rest.</summary>
	private void Off(int n, float seconds)
	{
		if (_printed == null) return;
		var from = new Vector2(374, 560);
		var s = new PressSheet { Print_ = _printed };
		_flying.AddChild(s);
		var up = n < PressLine.Pegs.Length;
		var to = up ? PressLine.Pegs[n] + new Vector2(0, 66) : new Vector2(1420, 300 + n * 40);
		var size = up ? PressLine.Small : 0.4f;
		var turn = up ? PressLine.Lean(n) : 26 + n * 9;
		var c = Cues.On(s);
		c.Over(0, seconds, f => s.Fly(from, new Vector2(0.5f, 0.05f), -4, to, new Vector2(size, size), turn, up ? 150 : 210, f), up ? Ease.Out : Ease.Even);
		c.At(seconds, () => { if (up) _line.Hang(n); s.QueueFree(); });
		c.Go();
	}

	private void End()
	{
		if (_now == Doing.Over) return;
		_now = Doing.Over;
		_count.N = 4000;
		if (Motion.S(1) > 0) _main.AddChild(new PressShield());
		Callable.From(_done).CallDeferred();
	}
}

/// <summary>
/// Stands between a hand that's still pulling and the page that has just landed: for as long as it's kept up, and a moment after, a press doesn't
/// reach it. (The menu and the list are to be had all the same.)
/// </summary>
internal sealed partial class PressShield : Node
{
	private const double Least = 0.6, After = 0.35, Most = 2;
	private double _t, _last = -1;
	public override void _Process(double delta) { _t += delta; if (_t > Most || _t > Least && _t - _last > After) QueueFree(); }
	public override void _Input(InputEvent e)
	{
		var mine = e is InputEventKey { Keycode: Key.Space or Key.Enter or Key.KpEnter } || e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m && m.Position.Y > StripView.High;
		if (!mine) return;
		if (e.IsPressed()) _last = _t;
		GetViewport().SetInputAsHandled();
	}
}

/// <summary>A sheet off the press, in the air.</summary>
internal sealed partial class PressSheet : Prop
{
	private Texture2D? _print;
	public Texture2D? Print_ { get => _print; set { _print = value; QueueRedraw(); } }
	private static readonly Vector2 Whole = new(DeskPage.W, 980);
	private float _lift;
	public PressSheet() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;

	public void MoveTo(Vector2 mid, Vector2 scale, float turn) { Position = mid; Scale = scale; RotationDegrees = turn; }

	/// <summary>Part of the way from one place, size and lean to another, over a hump.</summary>
	public void Fly(Vector2 a, Vector2 sa, float ta, Vector2 b, Vector2 sb, float tb, float hump, float f)
	{
		var over = a.Lerp(b, 0.5f) - new Vector2(0, hump);
		_lift = MathF.Sin(f * MathF.PI);
		MoveTo(a.Lerp(over, f).Lerp(over.Lerp(b, f), f), sa.Lerp(sb, f), Mathf.Lerp(ta, tb, f) + 7 * _lift);
		QueueRedraw();
	}

	public override void _Draw()
	{
		var r = new Rect2(-Whole / 2, Whole);
		var off = 16 + 40 * _lift;
		DrawRect(new Rect2(r.Position + new Vector2(off, off * 1.3f), r.Size), new Color(Print.Table, 0.55f));
		DrawRect(r, Print.Paper);
		if (_print != null) DrawTextureRect(_print, r, false);
		DrawRect(r, Print.Ink, false, 4);
	}
}

/// <summary>The line across the room that the first of them are hung on, to dry.</summary>
internal sealed partial class PressLine : Prop
{
	public const float Small = 0.142f;
	public static readonly Vector2[] Pegs = { new(872, 132), new(988, 137), new(1106, 134), new(1222, 126) };
	public static float Lean(int n) => n switch { 0 => -2.4f, 1 => 1.6f, 2 => -1.2f, _ => 2.8f };
	private readonly bool[] _up = new bool[4];
	private float _blow;
	private double _t;
	public Texture2D? Print_ { get; set; }
	public PressLine() { AnchorRight = 1; AnchorBottom = 1; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
	public void Hang(int n) { if (n < 4) _up[n] = true; _blow = Math.Min(1.4f, _blow + 0.4f); }
	public void Blow(float how) => _blow = how;
	public override void _Process(double delta) { _t += delta; _blow = Math.Max(0.12f, _blow - (float)delta * 0.5f); if (Motion.Boils) QueueRedraw(); }

	public override void _Draw()
	{
		var pts = Enumerable.Range(0, 13).Select(i => { var x = 668 + i * 52f; var f = i / 12f; return new Vector2(x, 112 - 14 * f + 34 * MathF.Sin(f * MathF.PI)); }).ToArray();
		DrawPolyline(pts, Print.Ink, 4, true);
		DrawPolyline(pts, Print.Paper, 1.6f, true);
		for (var i = 0; i < 4; i++)
		{
			var lean = Lean(i) + (Motion.Boils ? 5 * _blow * MathF.Sin((float)_t * 5.2f + i * 1.7f) : 0);
			if (_up[i] && Print_ != null)
			{
				DrawSetTransform(Pegs[i], Mathf.DegToRad(lean), Vector2.One * Small);
				var r = new Rect2(-DeskPage.W / 2, 0, DeskPage.W, 980);
				DrawRect(new Rect2(r.Position + new Vector2(30, 34), r.Size), new Color(Print.Table, 0.5f));
				DrawTextureRect(Print_, r, false);
				DrawRect(r, Print.Ink, false, 12);
				DrawSetTransform(Vector2.Zero, 0, Vector2.One);
				foreach (var x in new[] { -32f, 32f }) { DrawRect(new Rect2(Pegs[i] + new Vector2(x - 3, -10), new Vector2(6, 20)), Print.Ink); DrawRect(new Rect2(Pegs[i] + new Vector2(x - 1.6f, -8.6f), new Vector2(3.2f, 17)), Print.Paper); }
			}
		}
	}
}

/// <summary>Where the bar's to go: round, and down.</summary>
internal sealed partial class PressArrow : Prop
{
	private float _bar; private bool _on, _held; private double _t;
	public PressArrow() { AnchorRight = 1; AnchorBottom = 1; }
	public void Set(float bar, bool on, bool held) { _bar = bar; if (_on != on) QueueRedraw(); _on = on; _held = held; }
	public override void _Process(double delta) { if (!_on) return; _t += delta; QueueRedraw(); }
	public override void _Draw()
	{
		if (!_on) return;
		var mid = new Vector2(374, 377);
		const float r = 214;
		var march = Motion.Boils ? (float)(_t * 22 % 9.5) : 0;
		Vector2 P(float deg, float rad) => mid + rad * new Vector2(MathF.Cos(Mathf.DegToRad(deg)), MathF.Sin(Mathf.DegToRad(deg)));
		for (var a = _bar + 9 + march; a < 39; a += 9.5f)
		{
			DrawLine(P(a, r), P(a + 5f, r), Print.Ink, 9, true);
			DrawLine(P(a, r), P(a + 5f, r), Print.Paper, 5, true);
		}
		var tip = P(49, r); var one = P(40, r - 17); var two = P(40, r + 17);
		DrawColoredPolygon(new[] { P(51, r), P(38.4f, r - 23), P(38.4f, r + 23) }, Print.Ink);
		DrawColoredPolygon(new[] { tip, one, two }, Print.Paper);
	}
}

/// <summary>Bits of paper, and whatever else was on it, when the platen lands.</summary>
internal sealed partial class PressDust : Prop
{
	private readonly List<(Vector2 At, Vector2 Go, float Turn, float Spin, float Big)> _bits = new();
	private readonly Random _rng = new(7);
	private double _step;
	public PressDust() { AnchorRight = 1; AnchorBottom = 1; }
	public void Burst(Vector2 at, int n)
	{
		for (var i = 0; i < n; i++)
		{
			var side = i % 2 == 0 ? -1 : 1;
			_bits.Add((at + new Vector2(side * (float)(150 + _rng.NextDouble() * 60), (float)_rng.NextDouble() * 8), new Vector2(side * (float)(60 + _rng.NextDouble() * 260), -(float)(120 + _rng.NextDouble() * 260)), (float)_rng.NextDouble() * 6, (float)(_rng.NextDouble() - 0.5) * 20, (float)(3 + _rng.NextDouble() * 5)));
		}
		QueueRedraw();
	}
	public override void _Process(double delta)
	{
		if (_bits.Count == 0) return;
		var dt = (float)Math.Min(delta, 0.05);
		for (var i = 0; i < _bits.Count; i++) { var b = _bits[i]; b.Go += new Vector2(-b.Go.X * 1.4f, 760) * dt; b.At += b.Go * dt; b.Turn += b.Spin * dt; _bits[i] = b; }
		_bits.RemoveAll(b => b.At.Y > 740);
		// (on twelves, as such things are)
		_step += dt; if (_step < 1 / 24.0) return; _step = 0;
		QueueRedraw();
	}
	public override void _Draw()
	{
		foreach (var b in _bits)
		{
			DrawSetTransform(b.At, b.Turn, Vector2.One);
			DrawRect(new Rect2(-b.Big / 2 - 1, -b.Big * 0.35f - 1, b.Big + 2, b.Big * 0.7f + 2), Print.Ink);
			DrawRect(new Rect2(-b.Big / 2, -b.Big * 0.35f, b.Big, b.Big * 0.7f), Print.Paper);
		}
		DrawSetTransform(Vector2.Zero, 0, Vector2.One);
	}
}

/// <summary>How many there are of it, on a ticket; and the date on them.</summary>
internal sealed partial class PressTicket : Prop
{
	private int _n;
	private readonly Label _said = new() { SelfModulate = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };
	public string Under { get; set; } = "";
	public int N { get => _n; set { _n = value; _said.Text = Text; QueueRedraw(); } }
	private string Text => F($"{_n:#,0} COPIES");
	public PressTicket() { Size = new Vector2(330, 72); AddChild(_said); }
	public override void _Draw()
	{
		DrawRect(new Rect2(5, 6, 330, 72), new Color(Print.Table, 0.6f));
		DrawRect(new Rect2(0, 0, 330, 72), Print.Ink);
		DrawRect(new Rect2(2.5f, 2.5f, 325, 67), Print.Paper);
		DrawString(Print.Rye, new Vector2(0, 36), Text, HorizontalAlignment.Center, 330, 28, Print.Ink);
		DrawString(Print.FellIt, new Vector2(0, 60), Under, HorizontalAlignment.Center, 330, LargePrint.Pick(19, 19, 20), Print.Ink);
	}
}

/// <summary>The front of it, on its way to you: too quick to read, but with everything on the page where it's going to be.</summary>
internal sealed partial class PressFront : Control
{
	private static readonly Vector2 Whole = new(1232, 660);
	private readonly Edition _p;
	private readonly int _size;
	private readonly float _head, _cut;
	private readonly TextParagraph _says = new();
	private Texture2D? _sheet;
	private Rect2? _notice;

	public PressFront(Game g)
	{
		_p = g.Paper!;
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		LargePrint.NoFit(this);
		Size = Whole; PivotOffset = Whole / 2;
		_size = Wide(_p.Head) > 30 ? 36 : 44;
		_says.Width = 502; _says.Alignment = HorizontalAlignment.Center;
		_says.AddString(_p.Head.ToUpperInvariant(), Print.Rye, _size);
		_head = _says.GetSize().Y;
		_cut = _p.Cut == null ? 0 : _size == 36 ? 234 : 284;
		void Type(int seed, float x, float y, float w, float h) { if (h > 0) AddChild(new DeskGreek(seed, 0.42f) { Position = new Vector2(x, y), Size = new Vector2(w, h) }); }
		var under = 68 + _head + 40 + _cut + 14;
		Type(21, 24, 108, 300, 220); Type(22, 24, 372, 300, 270); Type(23, 358, under, 502, 646 - under);
	}

	/// <summary>Where the notice is on the sheet that it was printed on.</summary>
	public void Notice(Texture2D? sheet, Rect2? at) { _sheet = sheet; _notice = at; QueueRedraw(); }

	public void Lie(Vector2 mid, Vector2 scale, float turn) { Position = mid - Whole / 2; Scale = scale; RotationDegrees = turn; }

	public override void _Draw()
	{
		DrawRect(new Rect2(new Vector2(14, 18), Whole), new Color(Print.Table, 0.5f));
		DrawRect(new Rect2(Vector2.Zero, Whole), Print.Paper);
		DrawString(Print.Rye, new Vector2(0, 43), T("THE BOWERY GAZETTE"), HorizontalAlignment.Center, Whole.X, 40, Print.Ink);
		DrawRect(new Rect2(24, 56, 1184, 5), Print.Ink); DrawRect(new Rect2(24, 64, 1184, 1.6f), Print.Ink);
		DrawRect(new Rect2(338, 74, 2, 572), Print.Ink); DrawRect(new Rect2(876, 74, 2, 572), Print.Ink);
		DrawString(Print.Rye, new Vector2(24, 94), T("DEATHS."), HorizontalAlignment.Center, 300, 21, Print.Ink);
		DrawString(Print.Rye, new Vector2(24, 358), T("PERSONAL."), HorizontalAlignment.Center, 300, 19, Print.Ink);
		_says.Draw(GetCanvasItem(), new Vector2(358, 68), Print.Ink);
		if (_cut > 0)
		{
			var r = new Rect2(358, 68 + _head + 38, 502, _cut);
			DrawRect(r, Kit.White); DrawRect(r.Grow(-1.5f), Print.Ink, false, 3);
			var tex = _p.Cut!.StartsWith("stage:", StringComparison.Ordinal) ? Cutout.Art(_p.Cut[6..]) : Print.Cut(_p.Cut);
			if (tex != null) { var k = Math.Min((_cut - 14) / tex.GetHeight(), 480f / tex.GetWidth()); var size = tex.GetSize() * k; DrawTextureRect(tex, new Rect2(r.GetCenter() - size / 2, size), false); }
		}
		if (_sheet != null && _notice is { } n)
		{
			var high = 316 * n.Size.Y / n.Size.X;
			DrawTextureRectRegion(_sheet, new Rect2(892, 72, 316, Math.Min(high, 560)), new Rect2(n.Position, new Vector2(n.Size.X, n.Size.Y * Math.Min(1, 560 / high))));
		}
		else DrawRect(new Rect2(892, 72, 316, 86), Print.Ink, false, 2);
	}
}
