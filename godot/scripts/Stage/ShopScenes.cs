using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

// before it's opened; what's hung in it when it isn't his; and what people do there besides stand
public partial class Shop
{
	private readonly List<TextureRect> _shades = new();
	private Hanging? _board;
	/// <summary>What stands about on the floor, in front of whoever's waiting.</summary>
	private readonly Control _things2 = Layer();

	// ---------- before the door is unbolted ----------

	/// <summary>The shop in the dark, with the blind down, and whoever's first on the step to be seen on it.</summary>
	public void Dawn(IReadOnlyList<SceneDef> waiting)
	{
		var g = _g!;
		if (Shut && !_night) { Hush(); return; }
		_night = false;
		Empty();
		Shut = true;
		_bells = 0;
		_flag.Visible = false;
		_blind.Down = 1; _blind.Visible = true;
		_bolt.Position = new Vector2(82, 214);
		_open = _way = 0;
		var ajar = _ajar; _ajar = 0; _wasAjar = ajar;
		foreach (var s in _shades) s.QueueFree();
		_shades.Clear();
		var x = 62f;
		foreach (var s in waiting.Take(2))
		{
			var cut = Guest.CutOf(g, s);
			// (a shadow is only its edge: it goes without the woodcut)
			var p = Cutout.Stand(cut, Guest.Out(cut) * 0.98f, new Vector2(x, 322));
			p.Material = null; p.Texture = Cutout.Shade(cut);
			p.Modulate = new Color(0.08f, 0.07f, 0.07f, x > 50 ? 0.6f : 0.3f);
			_blind.AddChild(p);
			_blind.MoveChild(p, 0);
			_shades.Add(p);
			x -= 42;
		}
		Street!.Set(_sky);
		Street.Lies(_sky.Snowing ? 32 : 0);
		Street.Cold = Weather.Season(MonthOf(g)) is 12 or 1 or 2 or 11 or 3;
		// (there's an order over the top half of the window: they stand farther off, so as not to have it for a head)
		Street.OnTheStep(waiting.Skip(1).Select(s => Guest.OnFoot(Guest.CutOf(g, s))), tall: g.OnTheSpike != null ? 172 : 258);
		_alone = 0; _knocks = 5.5f;
		// (they're all going to work, and the milk's going round)
		Street.Busy(30); Street.CarSoon(2.4f);
		Hush();
	}
	private float _wasAjar;

	/// <summary>What light there is, before there's any.</summary>
	private void Hush() => Before(Weather.Season(MonthOf(_g!)) is 12 or 1 or 2 or 11 or 3);

	private void Before(bool cold, float light = 0)
	{
		// (it gets lighter all the time that you stand there)
		Lamps(Mathf.Lerp(0.5f, 0.3f, light), new Vector4(225, 250, 560, 0.86f), new Vector4(944, 138, 620, 0), new Vector4(1224, 398, 210, cold ? 0.6f : 0), new Vector4(20, 520, 170, 0.5f));
		Lit = false;
		Paper = new Color("eee9de");
		Street!.Dark(Mathf.Lerp(0.16f, 0.04f, light), true);
		HideFlame();
	}

	// ---------- what goes on while nobody's being served ----------

	private float _alone, _knocks = 6, _goesBy = 3, _tick;
	private Moth? _moth;

	/// <summary>
	/// The shop by itself, before it's open and after it's shut: it gets light, and whoever's first on the step knocks; or the lamp swings a little and there's a
	/// moth at it, somebody goes by in the dark with a lantern, and whoever's trying the door is seen on the blind. The cat has her own arrangements.
	/// </summary>
	private void Alone(float dt)
	{
		if (!Motion.Boils || Cues.Held || _g == null) return;
		_alone += dt; _tick += dt;
		var step = _tick > 1 / 10f;
		if (step) _tick = 0;
		if ((_goesBy -= dt) < 0)
		{
			// she gets up, and turns round, and lies down again exactly as she was
			_goesBy = _rng.RandfRange(9, 15);
			if (_rng.Randf() < 0.6f) _up = 0;
			if (_night) { if (_rng.Randf() < 0.55f) Street!.Lantern(new[] { "wc_policeman", "wc_longshoreman_c", "wc_oldman_c", "wc_driver" }[_rng.RandiRange(0, 3)], _rng.Randf() < 0.5f); else OnTheBlind(); }
		}
		if (!_night)
		{
			if (_moth != null) { if (IsInstanceValid(_moth)) _moth.QueueFree(); _moth = null; }
			if (step && _alone < 16) Before(Street!.Cold, Math.Min(1, _alone / 15));
			if ((_knocks -= dt) > 0 || _shades.Count == 0) return;
			_knocks = _rng.RandfRange(13, 20);
			var one = _shades[^1]; var at = one.Position;
			var c = Cues.On(this); c.Idle = true;
			foreach (var t in new[] { 0f, 0.24f }) { c.Over(t, 0.16f, f => { if (IsInstanceValid(one)) one.Position = at + new Vector2(5 * MathF.Sin(f * MathF.PI), 0); }, Ease.Even); c.Sound(t + 0.07f, "knock", -9, 1.1f, at: 1044); }
			c.Go();
			return;
		}
		if (_moth == null || !IsInstanceValid(_moth)) Plane(Depth.Dark).AddChild(_moth = new Moth());
		if (!step) return;
		var swing = MathF.Sin(_alone * 1.15f);
		_lampPic.RotationDegrees = 1.6f * swing;
		var cold = Street!.Cold;
		Lamps(0.66f, new Vector4(944 - 9 * swing, 150, 470, 0.98f), new Vector4(1224, 398, 200, cold ? 0.6f : 0), new Vector4(20, 520, 150, 0.45f));
	}

	/// <summary>Somebody has come up to the door, tried it, and gone on: the street lamp's behind them.</summary>
	private void OnTheBlind()
	{
		var cut = new[] { "wc_policeman", "wc_widow_c", "wc_clerk_c", "wc_topper", "wc_boy" }[_rng.RandiRange(0, 4)];
		var p = Cutout.Stand(cut, 312, new Vector2(-70, 324));
		p.Material = null; p.Texture = Cutout.Shade(cut); p.Modulate = new Color(0.08f, 0.07f, 0.07f, 0.5f);
		_blind.AddChild(p); _blind.MoveChild(p, 0);
		var from = p.Position;
		var c = Cues.On(p); c.Idle = true;
		void To(float t, float s, float a, float b) => c.Over(t, s, f => { p.Position = from + new Vector2(a + (b - a) * f, -3 * MathF.Abs(MathF.Sin(f * MathF.PI * 3))); p.RotationDegrees = 2 * MathF.Sin(f * MathF.PI * 3); }, Ease.Even);
		To(0, 1.9f, 0, 132);
		c.Sound(2.3f, "rattle", -12, 0.8f, at: 1044);
		c.Over(2.3f, 0.3f, f => _bolt.Position = new Vector2(82 + 1.6f * MathF.Sin(f * 30), 214), Ease.Even);
		To(3.4f, 1.9f, 132, 292);
		c.At(5.4f, p.QueueFree);
		c.Go();
	}

	/// <summary>It has the one lamp to choose from.</summary>
	private sealed partial class Moth : Prop
	{
		private float _t; private double _step;
		public override void _Process(double delta)
		{
			if (!Motion.Boils || Cues.Held || (_step += delta) < 1 / 14.0) return;
			_t += (float)_step; _step = 0;
			Position = new Vector2(944 + 34 * MathF.Cos(_t * 2.3f) + 13 * MathF.Sin(_t * 5.7f), 152 + 17 * MathF.Sin(_t * 3.1f) + 7 * MathF.Cos(_t * 7.3f));
			QueueRedraw();
		}
		public override void _Draw()
		{
			var w = 5.5f * MathF.Abs(MathF.Sin(_t * 23)) + 1.5f;
			foreach (var s in new[] { -1, 1 }) { var wing = new[] { Vector2.Zero, new Vector2(s * w, -4.5f), new Vector2(s * w * 0.8f, 3) }; DrawColoredPolygon(wing, Kit.White); DrawPolyline(new[] { wing[0], wing[1], wing[2], wing[0] }, Print.Ink, 1.1f, true); }
			DrawRect(new Rect2(-1, -4, 2, 8), Print.Ink);
		}
	}

	// ---------- the window, when it's been given away ----------

	/// <summary>Miss Haviland has had the whole of it: for what's left of the month, and the next one.</summary>
	private static bool HasTheWindow(Game g) => g.Year == 1885 && g.S.Flags.Contains("boiled") && g.S.Changes.Any(c => c.Stat == Stat.Trust && c.Who == "haviland" && c.Amount >= 2 && c.Month is 7 or 8 && c.Month >= g.S.Month - 1);
	private Boil? _milk;

	/// <summary>The bottles come out of it, and she puts her cards up herself.</summary>
	public void GivesTheWindow(Cues c, float t)
	{
		foreach (var b in _sills.GetChildren().OfType<Control>()) { var at = b.Position; c.Over(t, 0.24f, f => { b.Position = at - new Vector2(0, 70 * f); b.Modulate = new Color(1, 1, 1, f > 0.95f ? 0 : 1); }, Ease.In).At(t + 0.25f, b.QueueFree); }
		c.Sound(t, "bottles_run", -4, at: 230);
		_sills.AddChild(_milk = new Boil { Up = 0 });
		var milk = _milk;
		c.Over(t + 0.35f, 19 * 0.09f, f => milk.Up = (int)MathF.Ceiling(19 * f), Ease.Even);
		for (var i = 0; i < 19; i += 2) c.Sound(t + 0.35f + i * 0.09f, "slip", -8, 1 + i * 0.012f, at: 80 + i * 37 % 330);
	}

	/// <summary>Nineteen cards, crooked. They're for the street: from in here it's the backs of them, with the words coming through the wrong way round.</summary>
	private sealed partial class Boil : Prop
	{
		private int _up = 19;
		public int Up { set { if (_up == value) return; _up = value; QueueRedraw(); } }
		public override void _Draw()
		{
			var r = new Random(19);
			for (var i = 0; i < 19; i++)
			{
				var at = new Vector2(82 + i % 5 * 74 + r.Next(-13, 14) + i / 5 % 2 * 18, 130 + i / 5 * 78 + r.Next(-13, 14)); var turn = (r.Next(-90, 91) + (i % 2 * 2 - 1) * 30) / 1000f;
				if (i >= _up) continue;
				DrawSetTransform(at, turn, new Vector2(-1, 1));
				DrawRect(new Rect2(-33, -23, 68, 48), new Color(Print.Ink, 0.3f));
				DrawRect(new Rect2(-34, -25, 68, 48), Print.Ink); DrawRect(new Rect2(-32.4f, -23.4f, 64.8f, 44.8f), new Color("f3eee0"));
				var ink = new Color(Print.Ink, 0.42f);
				var says = T("BOIL THE MILK").Split(' ');
				if (says.Length < 2) DrawString(Print.Rye, new Vector2(-31, 5), says[0], HorizontalAlignment.Center, 62, 15, ink);
				else { DrawString(Print.Rye, new Vector2(-31, -4), says[0], HorizontalAlignment.Center, 62, 16, ink); DrawString(Print.Rye, new Vector2(-31, 13), string.Join(' ', says[1..]), HorizontalAlignment.Center, 62, 10, ink); }
				DrawCircle(new Vector2(-29, -20), 1.6f, Print.Ink); DrawCircle(new Vector2(29, -20), 1.6f, Print.Ink);
			}
			DrawSetTransform(Vector2.Zero);
		}
	}

	/// <summary>The bolt goes back and the blind goes up: whoever was on it comes in, by way of <see cref="NextUp"/>.</summary>
	public void Unbolt()
	{
		if (!Shut) return;
		Shut = false;
		if (_moth != null && IsInstanceValid(_moth)) _moth.QueueFree();
		_moth = null;
		Street!.Busy(_busy);
		_ajar = _wasAjar;
		_unbolted = true;
		var c = Cues.On(this);
		c.Sound(0, "bolt", at: 1050);
		c.Over(0, 0.12f, f => _bolt.Position = new Vector2(82 - 22 * f, 214));
		c.Sound(0.1f, "flats", 0, 1.2f, at: 1050);
		c.Over(0.1f, 0.2f, f => { _blind.Down = 1 - f; if (f >= 1) _blind.Visible = false; }, Ease.In);
		c.At(0.14f, () => { foreach (var s in _shades) s.QueueFree(); _shades.Clear(); });
		c.At(0.16f, Street!.ComeIn);
		c.Go();
	}
	private bool _unbolted;

	// ---------- when it's shut ----------

	/// <summary>
	/// The evening: everybody has gone, the blind's down, it's dark in the street, and there's the one lamp, over the counter, with the shelf in
	/// the dark. Whoever's screen it is lays its cards at 572, as for a caller. <c>Shop.For(main).Evening(main.G)</c>
	/// </summary>
	public void Evening(Game g)
	{
		if (_g != g || !_night) { Empty(); Dress(g); }
		Street!.Cold = Weather.Season(MonthOf(g)) is 12 or 1 or 2 or 11 or 3;
		Shut = _night = true;
		_alone = 0; _goesBy = 2.5f;
		Hang(null);
		_flag.Visible = false;
		_blind.Down = 1; _blind.Visible = true; _bolt.Position = new Vector2(82, 214); _open = _way = 0;
		Street!.Set(_sky); Street.Lies(_sky.Snowing ? 12 : 0); Street.Busy(5); Street.OnTheStep(Array.Empty<string>());
		var cold = Weather.Season(MonthOf(g)) is 12 or 1 or 2 or 11 or 3;
		Lamps(0.66f, new Vector4(944, 150, 470, 0.98f), new Vector4(1224, 398, 200, cold ? 0.6f : 0), new Vector4(20, 520, 150, 0.45f));
		Paper = new Color("efe2c8");
		Street.Dark(0.78f, true);
	}
	private bool _night;

	// ---------- before there's a game ----------

	/// <summary>
	/// The shop before anybody has had it: dark, the blind down, nobody on the step, a shelf of nine bottles, and it's snowing in Mulberry
	/// street. For the title page and the opening: there needn't be a game yet. <see cref="Letter"/> paints the name on the window.
	/// </summary>
	public void Vacant(string lettering = "", bool lamp = false)
	{
		Empty();
		_g = null; _dressed = _month = ""; _night = false;
		_sky = new Weather(Sky.Snow, 0.5f, 0.35f);
		Street!.Set(_sky); Street.Lies(32); Street.Busy(9); Street.OnTheStep(Array.Empty<string>());
		_calendar.Month = 1; _calendar.Ring = false; _flag.Visible = false; _clock.Visible = false; _muntins.Visible = true;
		_fire.Visible = true; _flowers.Visible = false; _steam2.Visible = false; _electric = false; _ajar = 0;
		Kit.Clear(_pots);
		if (_chair != null) _chair.Visible = false;
		Kit.Clear(_hung);
		Hang(null);
		for (var i = 0; i < 28; i++)
		{
			_bays[i].Pic?.QueueFree();
			_bays[i] = (null, i < 9 ? "panacea" : "");
			if (i < 9) { var b = Cutout.Stand(Plain("panacea"), 60, AtBay(i), 1, 1, 0.1f); _shelf.AddChild(b); _bays[i].Pic = b; }
		}
		Letter(lettering);
		Shut = true;
		_blind.Down = 1; _blind.Visible = true; _bolt.Position = new Vector2(82, 214);
		foreach (var s in _shades) s.QueueFree();
		_shades.Clear();
		Before(true);
		if (lamp) LampLit(true);
	}

	/// <summary>What's painted on the glass, as it stands: from in here it's the wrong way round. With nothing said, the window's bare.</summary>
	public void Letter(string name, string? under = null)
	{
		if (_sign == null) { _sign = new Lettering() { Position = new Vector2(40, 96) }; _panes.AddChild(_sign); _panes.GetParent().MoveChild(_panes, 1); }
		_sign.Say(name, under ?? (name.Length > 0 ? T("the Green Bottle") : ""));
	}

	/// <summary>The lamp over the floor, lit or put out by itself, whatever the hour: a circle of light in a dark shop.</summary>
	public void LampLit(bool on)
	{
		Lamps(on ? 0.42f : 0.5f, new Vector4(225, 250, 560, 0.86f), new Vector4(944, 138, 620, on ? 0.98f : 0), new Vector4(1224, 398, 210, 0.6f), new Vector4(20, 520, 170, 0.5f));
		if (!on) HideFlame();
		Lit = on;
	}

	// ---------- when it isn't his ----------

	/// <summary>Whatever's painted over it at the end; nothing, while it's his.</summary>
	public void Hang(string? board)
	{
		var stock = board == null;
		_shelf.Visible = _sills.Visible = _stills.Visible = _pots.Visible = stock;
		if (_sign != null) _sign.Visible = stock;
		_board?.QueueFree(); _board = null;
		if (board != null) Plane(Depth.Wall).AddChild(_board = new Hanging(board));
	}

	private sealed partial class Hanging : Prop
	{
		private readonly string _name;
		public Hanging(string name) => _name = name;
		public override void _Draw() => Premises.Board(this, new Rect2(470, 82, 440, 96), _name, 46);
	}

	/// <summary>A long speech is as wide as the shop: whoever's waiting steps back out of the way of it, and so does the cat, so that nobody's hat comes out over the top.</summary>
	public void Dim(bool on)
	{
		if (_dimmed == on) return;
		_dimmed = on;
		var from = _aside; var to = on ? 1f : 0;
		// (whoever's there already is behind the slip before it's down; and they're back again when it's gone)
		Cues.On(this).Over(0, 0.2f, f => { _aside = Mathf.Lerp(from, to, f); Aside(); }, Ease.Both).Go();
	}
	private bool _dimmed;
	private float _aside;
	private void Aside()
	{
		var x = new Vector2(380 * _aside, 0);
		foreach (var on in new[] { _queueOn, _things2, _cat }) on.Position = x;
		// (and in 1906, when they don't all go home, all of those)
		foreach (var on in Plane(Depth.Room).GetChildren().OfType<Control>().Where(k => k.HasMeta("end_crowd"))) on.Position = x;
	}

	// ---------- Mrs. Bradford's chair ----------

	private static readonly Vector2 ByTheStove = new(1216, 538);
	private TextureRect? _chair;
	private Puppet? _sitter;
	private bool _stays;

	/// <summary>She's been given the chair: she isn't going anywhere this morning.</summary>
	public void GivenTheChair() => _stays = Caller?.Who == "bradford";

	/// <summary>A chair stands by the stove once it's hers, and from the spring she's in it, minding the door.</summary>
	private void Seat(Game g)
	{
		var p = g.P("bradford");
		var hers = g.S.Flags.Contains("chair") && g.Year < 1888;
		var minds = g.S.Flags.Contains("minds") && p.Alive && !p.Gone && g.Year < 1888 && Caller?.Who != "bradford";
		if (hers && _chair == null) { _chair = Cutout.Stand("chair", 132, ByTheStove, 0.86f, 2.5f); _things2.AddChild(_chair); }
		if (_chair != null) _chair.Visible = hers && _sitter == null;
		if (minds && _sitter == null) Sits(Body.Of(g, "bradford"));
		else if (!minds && _sitter != null && (!p.Alive || p.Gone)) Unseat();
	}

	private void Sits(Body b)
	{
		_sitter = new Puppet("wc_widow_chair", Guest.Back("wc_widow_chair"), ByTheStove, 0.84f) { Halo = 3, Life = b.Life, Lids = b.Lids, Left = true };
		_things2.AddChild(_sitter);
		if (_chair != null) _chair.Visible = false;
	}

	private void Unseat() { _sitter?.QueueFree(); _sitter = null; if (_chair != null) _chair.Visible = true; }

	/// <summary>She goes and sits by the stove, and is there till the shop's shut.</summary>
	private void ToTheChair(Cues c, float t, Guest one)
	{
		var p = one.P;
		p.Talking = false;
		c.At(t, () =>
		{
			if (p.Cut == "wc_widow_chair") { p.Swap("wc_widow"); p.Walk(Guest.At("wc_widow").Feet, Guest.At("wc_widow").Tall, 0); }
			Put(p, _queueOn, p.Feet, p.Tall, 0); p.Tone = 0.9f; p.Halo = 3;
		});
		// round the front of them, since there's a stove behind
		c.Walk(t, p, ByTheStove, Guest.Back("wc_widow"), 1.05f * Math.Clamp(one.Body.Walk / 0.75f, 0.9f, 1.4f), () => { p.QueueFree(); if (_sitter == null) Sits(one.Body); });
		c.Sound(t + 1.1f, "chair", at: 1216);
	}

	// ---------- what they do ----------

	/// <summary>The picture of a thing that's held, if there's one.</summary>
	/// <summary>How high a thing is, in somebody's hand at the counter. (A parcel's a parcel, and not a trunk.)</summary>
	private static float High(string what) => what switch
	{
		"cigar" => 22, "card" => 34, "glove" or "envelope" => 46, "row_of_letters" or "parcel" => 56, "bundle" or "shawl_bundle" or "gazette" or "case_of_medals" => 64, "ice_block" or "cutting" or "ledger" or "envelopes" or "jar_white" => 70,
		"spoon" or "letter" or "forms" or "scrapbook" => 76, "bag" or "jug" => 84, "list" or "carpetbag" or "bottle_empty" or "bottle_half" or "small_scale" => 98, "clock" => 112, "clock_wrapped" => 130, _ => 74,
	};
	/// <summary>Mr. Bradford's clock goes up on the wall, from her lap or out of its shawl, and strikes whatever it likes.</summary>
	public void HangsTheClock(Cues c, float t, int strikes)
	{
		var lap = _down.OfType<TextureRect>().FirstOrDefault(d => IsInstanceValid(d) && (d.Texture == Print.Cut("prop_clock") || d.Texture == Print.Cut("prop_clock_wrapped")));
		var from = lap != null ? lap.Position : new Vector2(300, 420);
		_clock.Visible = false;
		var up = Cutout.Pic("shop_clock", from.X, from.Y, 54, 1, 3, 0.1f);
		up.Visible = false;
		_moving.AddChild(up);
		c.At(t, () => { up.Visible = true; if (lap != null && IsInstanceValid(lap)) lap.Visible = false; });
		c.Over(t, 0.7f, f => { if (IsInstanceValid(up)) { up.Position = from.Lerp(new Vector2(1138, 112), f) - new Vector2(0, 60 * MathF.Sin(f * MathF.PI)); up.RotationDegrees = 7 * (1 - f); } }, Ease.Both);
		c.At(t + 0.7f, () => { _clock.Visible = true; if (IsInstanceValid(up)) up.QueueFree(); });
		c.Sound(t + 0.7f, "clock_wind", -3, at: 1165);
		for (var i = 0; i < strikes; i++) c.Sound(t + 1.5f + i * 0.7f, "clock_stroke", -5, at: 1165);
	}

	/// <summary>They put something down on the counter, and don't take it away with them. It's there till the next one's come up.</summary>
	public void Leaves(Cues c, float t, string what)
	{
		if (Held(what) is not { } art) return;
		var pic = Cutout.Stand(art, High(what), new Vector2(372, 566), 1, 2, 0.1f);
		pic.Visible = false;
		_things.AddChild(pic); _down.Add(pic);
		var home = pic.Position;
		c.At(t, () => { if (IsInstanceValid(pic)) pic.Visible = true; });
		c.Over(t, 0.3f, f => { if (IsInstanceValid(pic)) { pic.Position = home + new Vector2(-60 * (1 - f), -70 * (1 - f)); pic.RotationDegrees = -9 * (1 - f); } });
		c.Sound(t + 0.26f, "bottle_down", -6, at: 372);
	}

	private static string? Held(string what) => Print.Cut("prop_" + what) != null ? "prop_" + what : null;

	/// <summary>What the scene's own stage line has them do. What hasn't been built is passed over.</summary>
	public void Direct(Cues c, float there, Staging how)
	{
		if (_down.Count > 0) { foreach (var d in _down) d.QueueFree(); _down.Clear(); }
		if (Caller is not { } one) return;
		var p = one.P;
		var t = there + 0.1f;
		// (whoever's sitting has it on her lap: she has her hands folded)
		if (one.Cut == "wc_widow_chair" && how.Hold is { } on_ && Held(on_) is { } lap)
		{
			var it = Cutout.Stand(lap, High(on_), new Vector2(286, 520), 1, 3);
			it.Visible = false; it.RotationDegrees = 7;
			Plane(Depth.Front).AddChild(it); _down.Add(it);
			// (she's come up out of the queue since it was put here, and would be in front of it)
			c.At(there + 0.16f, () => { if (!IsInstanceValid(it)) return; it.Visible = true; it.GetParent()?.MoveChild(it, -1); });
		}
		foreach (var cue in how.Cues)
		{
			var w = cue.Split(':');
			var (what, arg) = (w[0], w.Length > 1 ? w[1] : "");
			switch (what)
			{
				case "look":
					var way = arg switch { "shelf" => new Vector2(1, -0.7f), "ceiling" => new Vector2(0.2f, -1), "floor" => new Vector2(0.2f, 1), "still" => new Vector2(-1, 0.5f), "door" => new Vector2(1, 0), "window" => new Vector2(-0.6f, -0.3f), "glove" => new Vector2(0.4f, 1), _ => Vector2.Zero };
					c.At(t, () => p.Look(way)); t += 0.55f;
					break;
				case "put" when Held(arg) is { } thing:
					// out of the hand, and onto the counter, where it stays till they've gone
					var tall = arg switch { "clock_wrapped" => 116f, "bottle_empty" or "bottle_syrup" => 96, "small_scale" => 92, "list" => 74, "row_of_letters" => 50, _ => 70 };
					var hard = w.Length > 2;
					var pic = Cutout.Stand(thing, tall, new Vector2(368, 566), 1, 2, 0.1f);
					pic.Visible = false;
					_things.AddChild(pic); _down.Add(pic);
					var home = pic.Position;
					c.At(t, () => { pic.Visible = true; p.Hold(null); });
					c.Over(t, hard ? 0.12f : 0.24f, f => { if (IsInstanceValid(pic)) { pic.Position = p.HandAt(true).Lerp(home, f) * new Vector2(1, 1) + (1 - f) * -pic.PivotOffset; pic.RotationDegrees = -10 * (1 - f); } }, hard ? Ease.In : Ease.Out);
					if (hard) c.At(t + 0.12f, () => { Knock(2); _shaken = 0; });
					t += 0.2f;
					break;
				case "wipe_feet":
					// (where he'll be standing, and not where he is now: he hasn't come up yet)
					for (var i = 0; i < 4; i++) { var k = i; c.Walk(there + k * 0.11f, p, _stand.Feet + new Vector2(k % 2 == 0 ? 9 : 0, 0), _stand.Tall, 0.1f); }
					c.Sound(there, "shuffle", at: 300).Sound(there + 0.22f, "shuffle", at: 300);
					c.At(there + 0.46f, () => Forward(one));
					break;
				case "sit":
					// the upper half of them goes down behind the counter, and the back of whatever it is stands up behind them
					var on = arg switch { "barrel" => "barrel", "stool" => "stool", _ => "chair" };
					var seat = Cutout.Stand(on, on switch { "barrel" => 178, "stool" => 130, _ => 268 }, new Vector2(_stand.Feet.X + 12, 676), 0.94f, 3);
					Plane(Depth.Front).AddChild(seat); Plane(Depth.Front).MoveChild(seat, 0); _down.Add(seat);
					c.At(there, () => { }).Walk(there + 0.12f, p, Guest.At(one.Cut).Feet + new Vector2(8, on == "chair" ? 60 : 44), Guest.At(one.Cut).Tall, 0.24f, () => Forward(one));
					break;
				case "set_down_child":
					c.At(t, () => p.Look(new Vector2(0.3f, 1)));
					break;
				case "hat_off":
					c.At(t, () => p.React(Mood.Thanks)); t += 0.8f;
					break;
				case "horsecar":
					c.At(0.2f, Street!.Horsecar);
					break;
				case "coin_first":
					Coins(c, there, 50, true);
					break;
			}
		}
	}
	private readonly List<Control> _down = new();

	/// <summary>Three steps, and a sort of dive: Thomas, toward the green.</summary>
	public void ThreeSteps(Cues c, float t)
	{
		if (Caller?.P is not { } p) return;
		for (var i = 0; i < 3; i++) { c.At(t + i * 0.34f, () => { if (IsInstanceValid(p)) p.Hop("child", new Vector2(14, 0), 0.24f); }); c.Sound(t + i * 0.34f + 0.2f, "steps_boy", at: 320); }
		c.At(t + 1.06f, () => { if (IsInstanceValid(p)) { p.Hop("child", new Vector2(12, 16), 0.2f); p.React(Mood.Glad); } });
		c.At(t + 1.2f, () => Knock(2));
		c.Utter(t + 1.35f, "coo", VoiceCast.ById("infant"), default);
	}

	// ---------- Christmas Eve ----------

	/// <summary>Those who have come in with the hat; and whoever of them was in the queue already, and has only stepped out of it.</summary>
	private readonly List<(Puppet P, Guest? Queued)> _ward = new();
	private static readonly string[] Ward = { "wc_kraus", "wc_widow_c", "wc_longshoreman", "wc_seamstress_c", "wc_boy", "wc_ricci", "wc_longshoreman_b" };

	/// <summary>Whoever would come, stands outside in the snow, while Mr. Tuttle's at the counter: all of them, or not enough, or nobody.</summary>
	public void Outside(int many) => Street!.OnTheStep(Ward.Take(many), 7);

	// ---------- Mr. Tuttle, in 1906 ----------

	/// <summary>He comes chair and all, with a dog on his knee.</summary>
	private const string Carried = "wc_tuttle_chair";
	private Puppet? _bearer;

	private float CarriedIn(Cues c, float t, Guest one, Vector2 stop, float tall, bool waiting, bool bell)
	{
		_bearer?.QueueFree();
		// (a grandson: he's told that he does it wrong)
		var boy = _bearer = new Puppet("wc_clerk_b", Guest.Back("wc_clerk_b"), Sill, 0.9f) { Halo = 3, TalksWith = false, Visible = false };
		Plane(Depth.Front).AddChild(boy); Plane(Depth.Front).MoveChild(boy, 0);
		var from = waiting ? one.P.Feet : Sill + new Vector2(0, 8);
		var small = Guest.Back(Carried);
		var big = Guest.At("wc_clerk_b").Tall;
		if (!waiting) { c.At(t, () => DoorOpens(bell)); t += 0.22f; }
		c.At(t, () => { Put(one.P, Plane(Depth.Front), from, small); one.P.Tone = 1; one.P.Halo = 4.5f; });
		// (whoever's behind the chair isn't seen before it is)
		c.At(t + 0.08f, () => boy.Visible = true);
		c.Over(t, 1.35f, f =>
		{
			var at = from.Lerp(stop, f); var high = Mathf.Lerp(small, tall, f);
			// it goes up at one side, and then at the other
			one.P.Walk(at - new Vector2(0, 26 + 5 * MathF.Abs(MathF.Sin(f * 19))), high, 0);
			// (he's carried face forward, and the dog's at the one side of him all the way)
			one.P.Left = false;
			one.P.PivotOffset = new Vector2(one.P.Size.X / 2, one.P.Size.Y); one.P.RotationDegrees = 3.2f * MathF.Sin(f * 19) * (f < 1 ? 1 : 0);
			boy.Walk(at + new Vector2(66 * high / tall, 60 * f), Mathf.Lerp(Guest.Back("wc_clerk_b"), big, f), 0);
		}, Ease.Both);
		var down = t + 1.35f;
		c.Over(down, 0.12f, f => { one.P.RotationDegrees = 0; one.P.Walk(stop - new Vector2(0, 26 * (1 - f)), tall, 0); }, Ease.In);
		c.Sound(down + 0.1f, "chair", 3, 0.8f, at: 240);
		c.At(down + 0.12f, () => { Knock(2); if (IsInstanceValid(boy)) boy.React(Mood.Sad); });
		// and he goes and waits by the door
		c.At(down + 0.7f, () => { Put(boy, _queueOn, boy.Feet, boy.Tall, 0); boy.Tone = 0.7f; });
		c.Walk(down + 0.72f, boy, new Vector2(1262, 520), Guest.Back("wc_clerk_b"), 0.9f, () => boy.Left = true);
		if (!waiting) c.At(down, () => DoorShuts());
		return down + 0.14f;
	}

	private void CarriedOut(Cues c, float t, Guest one)
	{
		var p = one.P; var boy = _bearer; _bearer = null;
		var (from, tall) = (p.Feet, p.Tall); var to = Sill + new Vector2(0, 8); var small = Guest.Back(Carried);
		c.At(t, () => { Put(p, _queueOn, p.Feet, p.Tall, 0); p.Halo = 3; });
		if (boy != null && IsInstanceValid(boy)) c.Walk(t, boy, from + new Vector2(66, 40), Guest.At("wc_clerk_b").Tall, 0.45f);
		c.Over(t + 0.45f, 1.1f, f =>
		{
			if (!IsInstanceValid(p)) return;
			p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y); p.RotationDegrees = 3 * MathF.Sin(f * 17);
			p.Walk(from.Lerp(to, f) - new Vector2(0, 22), Mathf.Lerp(tall, small, f), 0);
			if (boy != null && IsInstanceValid(boy)) boy.Walk(from.Lerp(to, f) + new Vector2(66 * Mathf.Lerp(1, small / tall, f), 40 * (1 - f)), Mathf.Lerp(Guest.At("wc_clerk_b").Tall, Guest.Back("wc_clerk_b"), f), 0);
		}, Ease.Both);
		c.At(t + 1.3f, () => { _held = false; DoorOpens(); });
		c.At(t + 1.56f, () => { if (IsInstanceValid(p)) p.QueueFree(); if (boy != null && IsInstanceValid(boy)) boy.QueueFree(); });
		c.At(t + 1.9f, () => DoorShuts());
	}

	/// <summary>Mrs. Peck's ribbon, across her front. It's pinned to her, and goes where she goes.</summary>
	private sealed partial class Sash : Prop
	{
		public override void _Process(double delta) { if (GetParent() is Control on) Scale = Vector2.One * on.Size.Y / 440; }
		public override void _Draw()
		{
			var a = new Vector2(86, 131); var b = new Vector2(158, 211);
			var way = (b - a).Normalized(); var side = way.Orthogonal() * 10.5f;
			DrawColoredPolygon(new[] { b - side + way * 2, b + side, b + new Vector2(16, 30), b + new Vector2(6, 24), b + new Vector2(-3, 33) }, Kit.White);
			DrawPolyline(new[] { b - side + way * 2, b + new Vector2(-3, 33), b + new Vector2(6, 24), b + new Vector2(16, 30), b + side }, Print.Ink, 2, true);
			var band = new[] { a - side, a + side, b + side, b - side };
			DrawColoredPolygon(band, Kit.White);
			DrawLine(band[0], band[3], Print.Ink, 2.2f, true); DrawLine(band[1], band[2], Print.Ink, 2.2f, true);
			var says = T("TOTAL ABSTINENCE"); var long_ = a.DistanceTo(b) - 4;
			var size = 15;
			while (size > 6 && Print.Rye.GetStringSize(says, HorizontalAlignment.Left, -1, size).X > long_) size--;
			DrawSetTransform(a, way.Angle());
			DrawString(Print.Rye, new Vector2(2, size * 0.36f), says, HorizontalAlignment.Center, long_, size, Print.Ink);
			DrawSetTransform(Vector2.Zero);
		}
	}

	/// <summary>They've given what they had, and they go home; whoever was waiting goes back to where he stood.</summary>
	private void TheWardGoes(Cues c, float t)
	{
		if (_ward.Count == 0) return;
		_held = false;
		var n = 0;
		foreach (var (p, queued) in _ward)
		{
			if (!IsInstanceValid(p)) continue;
			p.Hold(null);
			if (queued != null && _queue.Contains(queued)) { Put(p, _queueOn, p.Feet, p.Tall); p.Tone = 0.84f; continue; }
			Put(p, _queueOn, p.Feet, p.Tall, 0);
			var at = t + n++ * 0.07f;
			c.Walk(at, p, Sill + new Vector2(0, 8), Guest.Back(p.Cut), 0.5f + Math.Abs(p.Feet.X - Sill.X) / 1400);
			c.At(at + 0.52f + Math.Abs(p.Feet.X - Sill.X) / 1400, p.QueueFree);
		}
		if (n > 0) { c.At(t + 0.1f, () => DoorOpens(false)); c.At(t + 0.9f + n * 0.07f, () => DoorShuts()); }
		_ward.Clear();
	}

	/// <summary>Whether two pictures are of the one person: with her child or without him, on her feet or sitting down, then or twenty years after.</summary>
	private static bool Same(string a, string b)
	{
		static string Who(string cut) => cut switch
		{
			"wc_ellsworth" or "wc_ellsworth_quiet" or "wc_mother_walk" or "wc_mother_awake" or "wc_mother_sick" or "wc_mother_cry" => "ellsworth",
			"wc_widow_chair" => "wc_widow", "wc_kraus_old" => "wc_kraus", "wc_pell_old" => "wc_clerk", "wc_lucia_grown" => "wc_girl", "wc_filomena_grown" => "wc_seamstress", "wc_tuttle_chair" => "wc_oldman", "wc_peck" => "wc_lady_c", _ => cut,
		};
		return Who(a) == Who(b);
	}

	/// <summary>Whether somebody's in here now: they can't be going past the window as well.</summary>
	private bool IsIn(string cut) => Caller is { } c && Same(c.Cut, cut) || _sitter != null && Same("wc_widow", cut) || _queue.Any(q => Same(q.Cut, cut)) || _ward.Any(w => IsInstanceValid(w.P) && Same(w.P.Cut, cut));

	/// <summary>And they come in, with a hat. It takes until nine.</summary>
	public void TheWardPays(Cues c, float t, int owed, Action<float> counted)
	{
		_held = true;
		c.At(t, () => { DoorOpens(); Street!.ComeIn(); });
		var x = new[] { 404f, 562, 640, 878, 800, 720, 948 };
		for (var i = 0; i < Ward.Length; i++)
		{
			var cut = Ward[i];
			// (it's somebody else's hat, if he's dead)
			if (cut == "wc_kraus" && !_g!.P("kraus").Alive) cut = "wc_longshoreman_c";
			if (Caller is { } at_ && Same(at_.Cut, cut) || _sitter != null && Same("wc_widow", cut)) continue;
			// nobody's here twice: whoever's waiting already steps out of the queue, and has the hat
			var queued = _queue.FirstOrDefault(q => Same(q.Cut, cut));
			var p = queued?.P ?? new Puppet(cut, Guest.Out(cut), new Vector2(-60, 392), 0.8f) { Halo = 3 };
			if (queued == null) { p.Visible = false; Street!.Doorway.AddChild(p); }
			_ward.Add((p, queued));
			var at = t + 0.3f + i * 0.26f;
			var tall = Guest.At(cut).Tall * (i == 0 ? 0.86f : 0.66f);
			var to = new Vector2(x[i], i == 0 ? 630 : 574 - i % 2 * 9);
			var hat = i == 0;
			c.At(at, () => { p.Visible = true; Put(p, Plane(Depth.Front), queued != null ? p.Feet : Sill + new Vector2(0, 10), queued != null ? p.Tall : Guest.Back(cut), 0); p.Tone = hat ? 1 : 0.92f; if (hat) p.Hold("prop_hat_of_nickels", 62, true); });
			c.Walk(at, p, to, tall, 0.9f, () => { p.Left = p.Feet.X > 300; });
		}
		c.At(t + 1.5f, () => { if (_ward.Count > 0) _ward[0].P.React(Mood.Thanks); });
		// it's counted across in five runs, and what's still to find goes down with it
		for (var i = 0; i < 5; i++)
		{
			var n = i;
			c.Sound(t + 2.0f + i * 0.62f, "nickels", -2, 1 + 0.03f * i, at: 500);
			for (var k = 0; k < 7; k++)
			{
				var coin = new Coin { Visible = false };
				_moving.AddChild(coin);
				var from = new Vector2(430 + k * 9, 552 + k * 5 % 11); var to = new Vector2(250 + k * 7, 560 + k * 7 % 12);
				var at = t + 2.0f + i * 0.62f + k * 0.05f;
				c.At(at, () => coin.Visible = true);
				c.Over(at, 0.24f, f => { coin.Position = from.Lerp(to, f); coin.Turn = f * 1.5f; }, Ease.Both);
				c.At(at + 0.5f, coin.QueueFree);
			}
			c.At(t + 2.4f + i * 0.62f, () => counted(-owed / 5f));
		}
		for (var i = 0; i < 9; i++) c.Sound(t + 4.4f + i * 0.78f, "clock_stroke", -2, at: 1165);
	}
}
