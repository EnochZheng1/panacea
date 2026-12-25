using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The back room: six jars, and a glass. Hold a jar (or its +) and it pours for as long as it's held, half an ounce at a time; and the three
/// it will be tried on answer as it goes in, before there's a word to read: his lids, her head, the cradle.
/// </summary>
public partial class BackRoom : Control
{
	private const float GlassLeft = 580, GlassRight = 720, GlassFoot = 624, GlassTop = 150, Beat = 0.26f;

	private readonly YearMain _main;
	private readonly StageSet _set;
	private readonly Remedy _r;
	private readonly SortedDictionary<string, int> _pours;
	private readonly Dictionary<string, Jar> _jars = new();
	private readonly ColorRect _liquid;
	private readonly Stream _stream = new();
	private readonly Trial _trial;
	private readonly Goods _good;
	private readonly Sums _sums;
	private readonly Label _note;
	private readonly string _how;
	private readonly Control _words = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Button _done;
	private readonly Control _row = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly List<TextureRect> _bottles = new();
	private readonly Action _then;
	private bool _corked;
	// the glass: how full it is, and is going to be; how it's stirred, and how it slops
	private float _level, _stir, _tilt, _tiltV, _water;
	private readonly float[] _tops = new float[6];
	private string? _pouring;
	private double _next;
	private int _run;

	private static readonly string[] Order = Drugs.All.Select(d => d.Id).ToArray();
	/// <summary>How strong each is printed: opium and coca are gouged darker.</summary>
	private static float Tone(string id) => id switch { "spirit" => 0.42f, "syrup" => 0.62f, "horehound" => 0.34f, "bitter" => 0.52f, "laudanum" => 1f, _ => 0.86f };
	private static bool Dry(string id) => id is "horehound" or "bitter" or "coca";

	public BackRoom(YearMain main, string remedy, Action done)
	{
		_main = main;
		_note = Kit.Italic("", 18, color: new Color(Print.Paper, 0.88f));
		_then = done;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		// the shop's pictures are had in while there's a hand on a jar
		Fetch.For(main);
		var g = main.G;
		_r = g.Remedy(remedy)!;
		_pours = new(_r.Pours, StringComparer.Ordinal);
		if (!_r.Made) _pours[remedy == "syrup" ? "syrup" : "spirit"] = 2;

		AddChild(_set = new StageSet("back"));
		_set.Paper = new Color("f7f2e6");
		var wall = _set.Plane(Depth.Wall);
		for (var i = 0; i < 2; i++)
		{
			wall.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 18, 214 + i * 262, 508, 9));
			wall.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 22, 217 + i * 262, 500, 1.4f));
		}

		// the glass, and what's in it
		AddChild(Kit.At(new ColorRect { Color = new Color(Kit.White, 0.55f), MouseFilter = MouseFilterEnum.Ignore }, GlassLeft, GlassTop, GlassRight - GlassLeft, GlassFoot - GlassTop));
		AddChild(_liquid = Cutout.Sheet("liquid", GlassLeft, GlassTop, GlassRight - GlassLeft, GlassFoot - GlassTop));
		_liquid.Tell("water", 0f);
		AddChild(_stream);
		AddChild(new Beaker());
		var lamp = Cutout.Pic("shop_lamp", 610, 36, 100, 1, 1.5f, 0.1f);
		AddChild(lamp);
		_set.HangFlame(lamp, new Vector2(50, 98));
		_set.Lamps(0.3f, new Vector4(660, 128, 660, 1), new Vector4(200, 250, 420, 0.55f));

		// the three it'll be tried on; what it's good for; and what it comes to
		AddChild(_trial = new Trial());
		AddChild(_good = new Goods());
		_good.Pointed += n => _note.Text = n ?? _how;
		AddChild(_sums = new Sums());

		// the row of bottles, which comes along the bench when it's corked
		AddChild(_row);
		var kind = remedy is "syrup" or "bitters" ? remedy : "panacea";
		for (var i = 0; i < 9; i++)
		{
			var b = Cutout.Stand($"wc_bottle_{kind}_plain", kind switch { "syrup" => 88, "bitters" => 96, _ => 102 }, new Vector2(92 + i * 78, 738 + i % 2 * 5), 0.4f, 2.5f, 0.1f);
			_row.AddChild(b);
			_bottles.Add(b);
		}
		_row.Position = new Vector2(0, 170);

		// the jars, in their bays; whichever is in the hand is over everything
		for (var i = 0; i < Drugs.All.Count; i++)
		{
			var d = Drugs.All[i];
			var jar = new Jar(d, new Vector2(24 + i % 3 * 166, 92 + i / 3 * 262));
			jar.Down += () => Begin(d.Id);
			jar.Up += End;
			jar.Out += () => Take(d.Id);
			_jars[d.Id] = jar;
			AddChild(jar);
		}
		foreach (var j in _jars.Values) { j.RemoveChild(j.Pic); AddChild(j.Pic); }

		// the bench: whose it is, how it's done, and the way on
		AddChild(_words);
		_words.AddChild(Kit.At(Kit.Wood(_r.Name, 26, color: Print.Paper, wrap: false), 32, 672, 700, 34));
		_words.AddChild(Kit.At(Kit.Italic(remedy switch { "syrup" => T("In the small bottle. It will go to mothers, whatever you put on it."), "bitters" => T("In the square bottle. For stomachs, and for people who don’t drink."), _ => T("In the tall bottle. For anyone.") }, 20, color: Print.Paper, wrap: false), 32, 706, 540, 26));
		_how = F($"Hold a jar to pour it, and let go to stop. Half an ounce at a time; there’s room for {Game.Count(Drugs.Capacity)}.");
		_words.AddChild(Kit.At(_note, 32, 744, 716, 44));
		_note.Text = _how;
		_done = Kit.Lever(g.S.Phase == Phase.Mix ? T("CORK IT, AND OPEN ☞") : T("CORK IT ☞"), 472, 76, Cork, 27);
		AddChild(Kit.At(_done, 784, 694, 472, 76));
		if (g.S.Phase != Phase.Mix)
		{
			var back = Print.Button(T("LEAVE IT AS IT WAS"), 15);
			back.Pressed += () => main.Show();
			AddChild(Kit.At(back, 590, 700, 176, 38));
		}
		AddChild(new Prompter { Away = () => main.HasCard, Hurries = false });

		// the band along the top, until there's a strip to put there
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1280, 56));
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 53, 1280, 3));
		var top = main.TopLine("");
		top.OffsetTop = 11;
		AddChild(top);
		AddChild(Kit.At(Kit.Wood(g.When, 20, wrap: false), 196, 3, 460, 24));
		AddChild(Kit.At(Kit.Italic(g.S.Phase is Phase.Mix or Phase.Counter ? T("Before you open.") : T("In the back room."), 17, wrap: false), 196, 28, 460, 20));

		Count();
		_level = Total / (float)Drugs.Capacity;
		Layers(1);
		YearMain.Start(_jars["spirit"].More);
	}

	private int Total => _pours.Values.Sum();
	private bool Full => Total >= Drugs.Capacity;

	// ---------- pouring ----------

	private void Begin(string id)
	{
		if (_corked || _pouring != null && _pouring != id) End();
		if (_corked || Full) { if (Full) _jars[id].Shrug(); return; }
		_pouring = id; _run = 0; _next = Beat;
		_jars[id].Tip(true);
		Drop(id);
	}

	private void End()
	{
		if (_pouring is not { } id) return;
		_pouring = null;
		_jars[id].Tip(false);
	}

	/// <summary>Half an ounce more of it.</summary>
	private void Drop(string id)
	{
		if (Full) return;
		_pours[id] = _pours.GetValueOrDefault(id) + 1;
		_run++;
		_stir = 1; _tiltV += Motion.Boils ? 2.2f : 0;
		// each of them sounds like itself, and a little higher as the glass fills
		Sfx.Play(id switch { "spirit" => "pour_spirit", "syrup" => "pour_syrup", "laudanum" => "pour_drops", "bitter" => "root", _ => "herb" }, 0, 0, MathF.Pow(2, Total / 24f));
		if (Full) Sfx.Play("glass_full");
		Count();
		if (Full) End();
	}

	/// <summary>Half an ounce of it out again, with a glass tube.</summary>
	private void Take(string id)
	{
		var n = _pours.GetValueOrDefault(id) - 1;
		if (n < 0 || _corked) return;
		if (n == 0) _pours.Remove(id); else _pours[id] = n;
		_stir = Math.Max(_stir, 0.5f); _tiltV -= Motion.Boils ? 1.2f : 0;
		Sfx.Play("pour_back");
		Count();
	}

	/// <summary>What's in it, what it costs, and what it will do.</summary>
	private void Count()
	{
		var g = _main.G;
		var bench = g.BenchFor(_r.Id, _pours);
		var trial = new Remedy { Id = _r.Id, Name = _r.Name, Price = _r.Price, Pours = new(_pours, StringComparer.Ordinal) };
		foreach (var (id, j) in _jars) j.Set(_pours.GetValueOrDefault(id), Full);
		_sums.Set(trial.Made ? bench.Costs : T("There is nothing in it."), bench.AgainWords, bench.Risk, bench.Risky);
		_good.Set(bench.Good);
		if (_done != null) _done.Disabled = !trial.Made;
		_trial.Try(trial, bench.Bodies);
	}

	private void Layers(float f)
	{
		var tops = new Vector4[6];
		var sum = 0f; var at = 0;
		for (var i = 0; i < 6; i++)
		{
			var n = _pours.GetValueOrDefault(Order[i]) / (float)Drugs.Capacity;
			_tops[i] = Mathf.Lerp(_tops[i], n, f);
			if (_tops[i] < 0.004f) { if (n == 0) _tops[i] = 0; continue; }
			sum += _tops[i];
			tops[at++] = new Vector4(sum, Tone(Order[i]), Order[i] is "laudanum" or "coca" ? 1 : 0, 0);
		}
		_level = sum;
		((ShaderMaterial)_liquid.Material).SetShaderParameter("pours", tops);
		_liquid.Tell("level", _level);
		_liquid.Tell("water", _water);
		_liquid.Tell("stir", Motion.Boils ? _stir : 0f);
		_liquid.Tell("tilt", _tilt);
	}

	/// <summary>Where the top of it is, on the page.</summary>
	private float Surface => GlassFoot - Math.Max(_level, _water) * (GlassFoot - GlassTop);

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.05);
		if (_pouring is { } id)
		{
			_next -= dt;
			if (_next <= 0) { _next += Beat; Drop(id); }
		}
		_stir = Math.Max(0, _stir - dt * (_pouring != null ? 0.4f : 0.9f));
		// it slops: a damped spring
		var steps = 4;
		for (var i = 0; i < steps; i++) { _tiltV += (-70 * _tilt - 3.6f * _tiltV) * dt / steps; _tilt += _tiltV * dt / steps; }
		Layers(Motion.Now == Motion.Level.None ? 1 : 1 - MathF.Exp(-dt * 9));
		_stream.Set(_jars.Values.FirstOrDefault(j => j.Over)?.Id, Surface);
	}

	public override void _Input(InputEvent e)
	{
		// + and − do it for whichever jar is in hand
		if (_main.HasCard || e is not InputEventKey k || GetViewport().GuiGetFocusOwner() is not { } on) return;
		var jar = _jars.Values.FirstOrDefault(j => j.More == on || j.Less == on);
		if (jar == null) return;
		if (k.Keycode is Key.Plus or Key.Equal or Key.KpAdd)
		{
			GetViewport().SetInputAsHandled();
			if (k.Pressed && !k.Echo) Begin(jar.Id); else if (!k.Pressed) End();
		}
		else if (k.Keycode is Key.Minus or Key.KpSubtract) { GetViewport().SetInputAsHandled(); if (k.Pressed) Take(jar.Id); }
	}

	// ---------- corking ----------

	/// <summary>The bottles fill, the corks go in, and the row goes off to the shop. It's mixed already.</summary>
	private void Cork()
	{
		End();
		if (_corked || !_main.G.Mix(_r.Id, _pours)) return;
		_corked = true;
		Sfx.Play("cork_in");
		_done.Disabled = true;
		_main.Save();
		var c = Cues.On(this);
		c.Over(0, 0.3f, f => { _water = Mathf.Lerp(_level, 1, f); _stir = 0.6f; });
		c.Over(0, 0.12f, f => _words.Modulate = new Color(1, 1, 1, 1 - f), Ease.Even);
		c.Over(0, 0.16f, f => _row.Position = new Vector2(0, 170 * (1 - f)), Ease.Out);
		for (var i = 0; i < _bottles.Count; i++)
		{
			var b = _bottles[i];
			var at = 0.16f + i * 0.05f;
			var home = b.Position;
			c.Over(at, 0.12f, f => { Cutout.Tone(b, 0.4f + 0.6f * f); b.Position = home - new Vector2(0, 9 * MathF.Sin(f * MathF.PI)); }, Ease.Even);
		}
		c.Over(0.28f, 0.36f, f => _water = 1 - f, Ease.Both);
		c.Sound(0.16f, "corks", at: 400).Sound(0.66f, "slide", at: 700);
		c.Over(0.64f, 0.3f, f => _row.Position = new Vector2(-900 * f, 0), Ease.In);
		c.At(0.94f, () => Callable.From(_then).CallDeferred());
		c.Go();
	}

	// ---------- the pieces of it ----------

	/// <summary>A jar in its bay, with its card under it: what it is, how much of it has gone in, and the way back out.</summary>
	private sealed partial class Jar : Control
	{
		public string Id { get; }
		public Button Less { get; }
		public Button More { get; }
		/// <summary>The jar itself, which goes over to the glass and comes back.</summary>
		public TextureRect Pic { get; }
		public event Action? Down, Up, Out;
		/// <summary>It's tipped far enough to pour.</summary>
		public bool Over => _way > 0.8f && (_to || _least > 0);
		private readonly Vector2 _home;
		private readonly Marks _marks = new();
		private readonly Label _n;
		private readonly Panel _card = new() { MouseFilter = MouseFilterEnum.Ignore };
		private bool _to, _hot;
		private float _way, _no = 9;
		private double _t;

		private static StyleBoxFlat Card(int rule) => Print.Box(Kit.White, Print.Ink, rule, 0);

		public Jar(Drug d, Vector2 at)
		{
			Id = d.Id;
			MouseFilter = MouseFilterEnum.Ignore;
			_home = at + new Vector2(20, 0);
			_card.AddThemeStyleboxOverride("panel", Card(2));
			AddChild(Kit.At(_card, at.X, at.Y + 131, 158, 126));
			var name = Kit.Wood(T(d.Name), 17, wrap: false);
			AddChild(Kit.At(name, at.X + 9, at.Y + 135, 122, 22));
			_n = Kit.Wood("", 17, HorizontalAlignment.Right, wrap: false);
			AddChild(Kit.At(_n, at.X + 122, at.Y + 135, 27, 22));
			AddChild(Kit.At(Kit.Italic(T(d.Note), 16), at.X + 9, at.Y + 157, 142, 66));
			Button Step(string text, string tip)
			{
				var b = Print.Button(text, 17, sound: null);
				foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) { var box = (StyleBoxFlat)b.GetThemeStylebox(s).Duplicate(); box.SetContentMarginAll(0); b.AddThemeStyleboxOverride(s, box); }
				b.TooltipText = tip;
				return b;
			}
			Less = Step("−", F($"Take half an ounce of {T(d.Name).ToLowerInvariant()} back out."));
			More = Step("+", F($"Pour half an ounce of {T(d.Name).ToLowerInvariant()}."));
			Less.Pressed += () => Out?.Invoke();
			More.ButtonDown += () => Down?.Invoke();
			More.ButtonUp += () => Up?.Invoke();
			AddChild(Kit.At(Less, at.X + 7, at.Y + 225, 30, 26));
			AddChild(Kit.At(More, at.X + 121, at.Y + 225, 30, 26));
			_marks.Position = new Vector2(at.X + 42, at.Y + 226);
			AddChild(_marks);
			foreach (var b in new[] { Less, More }) { b.FocusEntered += () => Hot(true); b.FocusExited += () => Hot(false); }
			// the jar is as good to press as the +
			var hand = new Grip { Position = at + new Vector2(4, 0), Size = new Vector2(150, 128) };
			hand.Held += on => { if (on) { More.GrabFocus(); Down?.Invoke(); } else Up?.Invoke(); };
			hand.MouseEntered += () => { _hot = true; Sfx.Play("tick", -8, 0.1f); };
			hand.MouseExited += () => _hot = false;
			AddChild(hand);
			Pic = Cutout.Pic("jar_" + d.Id, _home.X, _home.Y, 116, 1, 3, 0.1f);
			Pic.PivotOffset = new Vector2(58, 60);
			AddChild(Pic);
		}

		private void Hot(bool on) => _card.AddThemeStyleboxOverride("panel", Card(on || More.HasFocus() || Less.HasFocus() ? 4 : 2));

		public void Set(int n, bool full)
		{
			_n.Text = n == 0 ? "" : n.ToString();
			_marks.N = n;
			Less.Disabled = n == 0;
			// (a + that's held isn't taken out of the hand: it only does nothing)
			More.Disabled = full && !More.ButtonPressed && !More.IsPressed();
		}

		/// <summary>Over the lip, or home again; and not home before it has poured what it was tipped for.</summary>
		public void Tip(bool on) { _to = on; if (on) _least = 0.3f; }
		private float _least;
		/// <summary>There's no room for any more.</summary>
		public void Shrug() => _no = 0;

		public override void _Process(double delta)
		{
			var dt = (float)Math.Min(delta, 0.05) * Math.Max(1, Motion.Rush);
			_t += dt; _no += dt;
			var still = Motion.Now == Motion.Level.None;
			_least -= dt;
			var on = _to || _least > 0;
			_way = still ? 0 : Mathf.MoveToward(_way, on ? 1 : 0, dt / (on ? 0.12f : 0.2f));
			var f = Cues.Eased(_way, Ease.Both);
			// out of its bay, up, and over the lip of the glass
			var over = new Vector2(484, 84);
			var lift = (_hot || More.HasFocus()) && !still ? -3 - 1.2f * MathF.Sin((float)_t * 3) : 0;
			Pic.Position = _home.Lerp(over, f) + new Vector2(0, lift * (1 - f) - 34 * MathF.Sin(f * MathF.PI)) + (_no < 0.3f ? new Vector2(3 * MathF.Sin(_no * 60), 0) : Vector2.Zero);
			Pic.RotationDegrees = 112 * f + (_way >= 1 ? 2 * MathF.Sin((float)_t * 11) : 0);
			Pic.ZIndex = _way > 0.02f ? 2 : 0;
		}
	}

	/// <summary>What the hand closes on.</summary>
	private sealed partial class Grip : Control
	{
		public event Action<bool>? Held;
		public Grip() { MouseFilter = MouseFilterEnum.Stop; MouseDefaultCursorShape = CursorShape.Drag; }
		public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m) { AcceptEvent(); Held?.Invoke(m.Pressed); } }
	}

	/// <summary>A mark for each half ounce, in two rows of eight.</summary>
	private sealed partial class Marks : Prop
	{
		private int _n;
		public int N { set { _n = value; QueueRedraw(); } }
		public override void _Draw()
		{
			for (var i = 0; i < 16; i++) DrawRect(new Rect2(i % 8 * 9.2f, i / 8 * 13, 5.6f, 10.5f), i < _n ? Print.Ink : new Color(Print.Ink, 0.15f));
		}
	}

	/// <summary>The measuring glass, over what's in it.</summary>
	private sealed partial class Beaker : Prop
	{
		public override void _Draw()
		{
			const float l = GlassLeft, r = GlassRight, t = 134, f = GlassFoot;
			DrawPolyline(new[] { new Vector2(l - 12, t - 12), new Vector2(l, t), new Vector2(l, f), new Vector2(r, f), new Vector2(r, t - 12) }, Print.Ink, 4, true);
			DrawColoredPolygon(new[] { new Vector2(l - 10, f), new Vector2(r + 10, f), new Vector2(r + 30, f + 20), new Vector2(l - 30, f + 20) }, Print.Ink);
			for (var i = 1; i <= 16; i++) { var y = f - i * (f - GlassTop) / 16; DrawLine(new Vector2(l, y), new Vector2(l + (i % 4 == 0 ? 24 : 12), y), Print.Ink, 2); }
			DrawLine(new Vector2(r - 9, t + 20), new Vector2(r - 9, f - 30), new Color(Kit.White, 0.9f), 3);
		}
	}

	/// <summary>What's on its way down.</summary>
	private sealed partial class Stream : Prop
	{
		private string? _of, _was;
		private float _to = 400, _off = 9;
		private double _t, _step;
		public void Set(string? of, float surface) { if (of == null && _of != null) { _was = _of; _off = 0; } _of = of; _to = surface; Visible = of != null || _off < 0.5f; }
		public override void _Process(double delta) { _t += delta; _off += (float)delta; _step += delta; if (!Visible || _step < 1 / 24.0) return; _step = 0; QueueRedraw(); }
		public override void _Draw()
		{
			var t = (float)_t;
			if ((_of ?? _was) is not { } id) return;
			if (Dry(id))
			{
				if (_of == null) return;
				// chopped, it comes in bits
				for (var i = 0; i < 16; i++)
				{
					var k = (i * 0.0625f + t * 1.7f) % 1;
					var at = new Vector2(604 + 30 * MathF.Sqrt(k) + 13 * MathF.Sin(i * 2.4f), 150 + (_to - 150) * k * k);
					DrawSetTransform(at, i + t * 6, Vector2.One);
					DrawLine(new Vector2(-6, 0), new Vector2(6, 0), Print.Ink, id == "bitter" ? 4 : 2.4f);
					if (id != "bitter") { DrawLine(Vector2.Zero, new Vector2(3, -5), Print.Ink, 2); DrawLine(Vector2.Zero, new Vector2(-2, 5), Print.Ink, 2); }
				}
				DrawSetTransform(Vector2.Zero, 0, Vector2.One);
				return;
			}
			if (_of == null)
			{
				// one drop, after
				var k = _off / 0.42f;
				if (k < 1) { var d = new Vector2(606, 150 + (_to - 150) * k * k); DrawCircle(d, 5.4f, Print.Ink); DrawCircle(d, 3.8f, Print.Green); }
				return;
			}
			var a = new List<Vector2>(); var b = new List<Vector2>();
			for (var i = 0; i < 24; i++)
			{
				var k = i / 23f;
				var at = new Vector2(604 + 34 * MathF.Sqrt(k) + 1.6f * MathF.Sin(k * 21 - t * 26), 150 + k * (_to - 150));
				var w = 5.4f - 2.2f * k;
				a.Add(at - new Vector2(w, 0)); b.Insert(0, at + new Vector2(w, 0));
			}
			var pale = id == "laudanum" ? Print.Green : Print.Paper.Lerp(Print.Green, Tone(id) + 0.2f);
			DrawColoredPolygon(a.Concat(b).ToArray(), pale);
			DrawPolyline(a.ToArray(), Print.Ink, 2, true); DrawPolyline(b.ToArray(), Print.Ink, 2, true);
			for (var i = 0; i < 5; i++)
			{
				var k = (t * 2.6f + i * 0.21f) % 1;
				var at = new Vector2(638 + (i - 2) * 15 * k, _to - 4 - 22 * MathF.Sin(k * MathF.PI));
				DrawCircle(at, 4 - i * 0.3f, Print.Ink); DrawCircle(at, 2.6f - i * 0.2f, pale);
			}
		}
	}

	/// <summary>The three it's tried on, on a stage of their own: a man, somebody frail, and an infant in a cradle. The bottle's in how they stand.</summary>
	private sealed partial class Trial : Control
	{
		private const float Boards = 262;
		private readonly Puppet _man, _frail;
		private readonly Control _cradle = new() { MouseFilter = MouseFilterEnum.Ignore, PivotOffset = new Vector2(58, 84) };
		private readonly TextureRect _infant, _basket;
		private readonly Label[] _says = new Label[3];
		private readonly Label[] _who = new Label[3];
		private readonly Boxes[] _boxes = new Boxes[3];
		private float _rock = 5, _rate = 1, _sway, _heels, _tap, _frailRock = 1, _phase, _amp = 5, _sPhase;
		private bool _talks;
		private double _t, _word;
		private readonly RandomNumberGenerator _rng = new();

		public Trial()
		{
			MouseFilter = MouseFilterEnum.Ignore;
			LargePrint.NoFit(this);
			AddChild(Kit.At(Slip(3), 782, 66, 476, 350));
			AddChild(Kit.At(Kit.Wood(T("What it will do"), 22, wrap: false), 798, 74, 400, 28));
			AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 785, Boards, 470, 2));
			AddChild(_man = new Puppet("wc_longshoreman_b", 156, new Vector2(862, Boards + 1)));
			AddChild(_frail = new Puppet("wc_widow_chair", 128, new Vector2(1016, Boards + 1)));
			_cradle.Position = new Vector2(1112, Boards - 84); _cradle.Size = new Vector2(116, 93);
			_infant = Cutout.Pic("infant", 20, 7, 78, 1, 0, 1);
			_infant.PivotOffset = new Vector2(50, 28);
			_cradle.AddChild(_infant);
			_cradle.AddChild(_basket = Cutout.Pic("cradle", 0, 0, 116, 1, 2, 0.1f));
			AddChild(_cradle);
			for (var i = 0; i < 3; i++)
			{
				var x = 796 + i * 154;
				AddChild(_boxes[i] = new Boxes { Position = new Vector2(x, 269) });
				AddChild(Kit.At(_who[i] = Kit.Wood("", 16, wrap: false), x, 285, 150, 22));
				AddChild(Kit.At(_says[i] = Kit.Roman("", 19), x, 306, 148, 106));
			}
			_rng.Randomize();
		}

		public static Panel Slip(int rule)
		{
			var p = new Panel { MouseFilter = MouseFilterEnum.Ignore };
			p.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, rule, 0));
			return p;
		}

		public override void _Ready() { foreach (var l in _says) Fit(l); }

		/// <summary>In the largest type that it all goes in.</summary>
		private static void Fit(Label l)
		{
			if (!l.IsInsideTree()) return;
			for (var size = LargePrint.Pick(19, 20, 21); size > 13; size--)
			{
				l.AddThemeFontSizeOverride("font_size", size);
				l.Size = new Vector2(148, 8);
				if (l.GetLineCount() * (l.GetLineHeight() - 2) <= 106) break;
			}
			l.Size = new Vector2(148, 106);
		}

		public void Try(Remedy r, IReadOnlyList<BodyLine> bodies)
		{
			for (var i = 0; i < 3; i++) { _who[i].Text = bodies[i].Name; _says[i].Text = bodies[i].Says; _boxes[i].N = r.Made ? bodies[i].Steps : 0; Fit(_says[i]); }
			var o = r.Opiate; var coca = r.Has("coca") && !r.Has("laudanum"); var spirit = r.Pours.GetValueOrDefault("spirit");
			(_man.Life, _man.Lids) = o >= 6 ? (0f, 1f) : o >= 4 ? (0.3f, 0.8f) : o >= 2 ? (0.5f, 0.55f) : o >= 1 ? (0.75f, 0.3f) : coca ? (1.7f, 0f) : (1f, 0f);
			_heels = o >= 4 ? 0 : Math.Min(5, spirit * 0.55f);
			_tap = coca ? 1 : 0;
			(_frail.Life, _frail.Lids) = o >= 4 ? (0f, 1f) : o >= 2 ? (0.25f, 0.95f) : o >= 1 ? (0.55f, 0.6f) : coca ? (1.6f, 0f) : (1f, 0f);
			_frailRock = o >= 4 ? 0 : o >= 2 ? 0.25f : o >= 1 ? 0.55f : coca ? 2.4f : 1;
			_talks = o < 1 && spirit >= 4;
			// at what would kill him, the cradle stops
			(_rock, _rate) = o >= 3 ? (0f, 0f) : o >= 2 ? (1.2f, 0.35f) : o >= 1 ? (2.4f, 0.55f) : coca ? (3.4f, 4.6f) : r.Has("spirit") ? (7f, 1.7f) : (5f, 1f);
			Cutout.Life(_infant, o >= 3 ? 0 : o >= 1 ? 0.3f : 1);
			Cutout.Life(_basket, o >= 3 ? 0 : 0.1f);
			if (Motion.Now == Motion.Level.None) _cradle.RotationDegrees = _rock * 0.4f;
		}

		public override void _Process(double delta)
		{
			if (Motion.Now == Motion.Level.None) return;
			var dt = (float)Math.Min(delta, 0.05);
			_t += dt;
			var t = (float)_t;
			// the cradle doesn't stop dead: it runs down
			_amp = Mathf.Lerp(_amp, _rock, 1 - MathF.Exp(-dt * 2.4f));
			_phase += dt * 3.2f * Math.Max(_rate, _amp > 0.2f ? 0.4f : 0);
			_cradle.RotationDegrees = _amp * MathF.Sin(_phase);
			_infant.Position = new Vector2(20, 7 - (_rate > 1.2f ? 4 * Math.Abs(MathF.Sin(_phase * 1.3f)) : 0));
			// he rocks on his heels; or his foot goes
			_sway = Mathf.Lerp(_sway, _heels, 1 - MathF.Exp(-dt * 3));
			_man.PivotOffset = new Vector2(_man.Size.X / 2, _man.Size.Y);
			_man.RotationDegrees = _sway * MathF.Sin(t * 1.5f) + (_tap > 0 ? 0.8f * MathF.Sin(t * 31) : 0);
			_sPhase += dt * 1.7f * _frailRock;
			_frail.PivotOffset = new Vector2(_frail.Size.X / 2, _frail.Size.Y);
			_frail.RotationDegrees = 2.2f * Math.Min(1, _frailRock) * MathF.Sin(_sPhase);
			_frail.Talking = _talks;
			_word -= dt;
			if (_talks && _word < 0) { _frail.Say(_rng.RandfRange(0.3f, 0.9f)); _word = _rng.Randf() < 0.14f ? 0.4 : 0.12; }
		}
	}

	/// <summary>Four boxes, and how many of them it fills: the same four as on a person's card.</summary>
	private sealed partial class Boxes : Prop
	{
		private int _n;
		public int N { set { if (_n == value) return; _n = value; QueueRedraw(); } }
		public override void _Draw()
		{
			for (var i = 0; i < 4; i++) { var r = new Rect2(i * 15.5f, 0, 12, 12); DrawRect(r, Print.Ink); if (i >= _n) DrawRect(r.Grow(-1.8f), Kit.White); }
		}
	}

	/// <summary>What it's good for: five bars, with a mark on each where it begins to be the right bottle.</summary>
	private sealed partial class Goods : Control
	{
		private readonly List<(Bar Bar, Label Name)> _rows = new();
		private readonly List<string> _notes = new();
		public event Action<string?>? Pointed;
		public Goods()
		{
			MouseFilter = MouseFilterEnum.Ignore;
			LargePrint.NoFit(this);
			AddChild(Kit.At(Trial.Slip(3), 782, 424, 476, 88));
			AddChild(Kit.At(Kit.Wood(T("What it’s good for"), 17, wrap: false), 798, 429, 400, 22));
			for (var i = 0; i < 5; i++)
			{
				var (x, y) = (798 + i % 3 * 152, 453 + i / 3 * 27);
				var name = Kit.Italic("", LargePrint.Pick(18, 18, 19), wrap: false);
				name.ClipText = true;
				AddChild(Kit.At(name, x, y, 78, 24));
				var bar = new Bar { Position = new Vector2(x + 80, y + 5), Size = new Vector2(62, 14) };
				AddChild(bar);
				var over = new Control { MouseFilter = MouseFilterEnum.Stop };
				var n = i;
				over.MouseEntered += () => Pointed?.Invoke(n < _notes.Count ? _notes[n] : null);
				over.MouseExited += () => Pointed?.Invoke(null);
				AddChild(Kit.At(over, x, y, 146, 26));
				_rows.Add((bar, name));
			}
		}
		public void Set(IReadOnlyList<GoodFor> good)
		{
			_notes.Clear();
			for (var i = 0; i < _rows.Count && i < good.Count; i++) { _rows[i].Name.Text = good[i].Name; _rows[i].Bar.Set((float)good[i].Has, (float)good[i].MarkAt, good[i].Right); _notes.Add(good[i].Note); }
		}
		private sealed partial class Bar : Prop
		{
			private float _has, _shown, _mark; private bool _right;
			public void Set(float has, float mark, bool right) { _has = has; _mark = mark; _right = right; if (Motion.Now == Motion.Level.None || !IsInsideTree()) _shown = has; QueueRedraw(); }
			public override void _Process(double delta) { if (Math.Abs(_shown - _has) < 0.002f) return; _shown = Mathf.Lerp(_shown, _has, 1 - MathF.Exp(-(float)delta * 12)); QueueRedraw(); }
			public override void _Draw()
			{
				DrawRect(new Rect2(0, 1, 62, 12), Print.Ink);
				DrawRect(new Rect2(1.6f, 2.6f, 58.8f, 8.8f), Print.Paper);
				DrawRect(new Rect2(1.6f, 2.6f, 58.8f * _shown, 8.8f), Print.Ink);
				// where it begins to be the right one; and a tick, once it is
				if (_mark > 0) { var x = 1.6f + 58.8f * _mark; DrawRect(new Rect2(x - 2.4f, -2, 4.8f, 18), Kit.White); DrawRect(new Rect2(x - 1, -2, 2, 18), Print.Ink); }
				if (_right) DrawPolyline(new[] { new Vector2(-14, 7), new Vector2(-10, 12), new Vector2(-3, 0) }, Print.Ink, 2.4f, true);
			}
		}
	}

	/// <summary>What it costs and clears, who comes back for it, and the odds.</summary>
	private sealed partial class Sums : Control
	{
		private readonly Label _costs = Kit.Roman("", 20), _again = Kit.Roman("", 20), _risk = Kit.Italic("", 18);
		private readonly Stone _stone = new();
		public Sums()
		{
			MouseFilter = MouseFilterEnum.Ignore;
			LargePrint.NoFit(this);
			AddChild(Kit.At(Trial.Slip(3), 782, 520, 476, 110));
			AddChild(Kit.At(_costs, 798, 525, 448, 24)); AddChild(Kit.At(_again, 798, 549, 448, 24)); AddChild(Kit.At(_risk, 824, 575, 424, 48));
			_stone.Position = new Vector2(797, 580);
			AddChild(_stone);
		}
		public override void _Ready() => Fit();
		public void Set(string costs, string again, string risk, bool risky) { _costs.Text = costs; _again.Text = again; _risk.Text = risk; _stone.Visible = risk.Length > 0; _stone.Dark = risky; Fit(); }
		private void Fit()
		{
			if (!IsInsideTree()) return;
			void One(Label l, float w, float h, int from) { for (var s = from; s > 13; s--) { l.AddThemeFontSizeOverride("font_size", s); l.Size = new Vector2(w, 8); if (l.GetLineCount() * (l.GetLineHeight() - 2) <= h) break; } l.Size = new Vector2(w, h); }
			One(_costs, 448, 25, LargePrint.Pick(20, 21, 22)); One(_again, 448, 25, LargePrint.Pick(20, 21, 22)); One(_risk, 424, 48, LargePrint.Pick(18, 19, 20));
		}
		private sealed partial class Stone : Prop
		{
			private bool _dark;
			public bool Dark { set { _dark = value; QueueRedraw(); } }
			public override void _Draw()
			{
				var top = Enumerable.Range(0, 13).Select(i => new Vector2(10 - 7 * MathF.Cos(i * MathF.PI / 12), 8 - 7 * MathF.Sin(i * MathF.PI / 12))).Concat(new[] { new Vector2(17, 16), new Vector2(3, 16) }).ToArray();
				DrawColoredPolygon(top, _dark ? Print.Ink : Kit.White);
				DrawPolyline(top.Append(top[0]).ToArray(), Print.Ink, 1.8f, true);
				DrawRect(new Rect2(0, 15, 20, 3), Print.Ink);
				DrawRect(new Rect2(7, 7, 6, 1.8f), _dark ? Print.Paper : Print.Ink);
			}
		}
	}

}
