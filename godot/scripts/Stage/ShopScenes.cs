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
			p.Material = null;
			p.Modulate = new Color(0.08f, 0.07f, 0.07f, x > 50 ? 0.6f : 0.3f);
			_blind.AddChild(p);
			_blind.MoveChild(p, 0);
			_shades.Add(p);
			x -= 42;
		}
		Street!.Set(_sky);
		Street.Lies(_sky.Snowing ? 32 : 0);
		Street.OnTheStep(waiting.Skip(1).Select(s => Guest.CutOf(g, s)));
		Hush();
	}
	private float _wasAjar;

	/// <summary>What light there is, before there's any.</summary>
	private void Hush() => Before(Weather.Season(MonthOf(_g!)) is 12 or 1 or 2 or 11 or 3);

	private void Before(bool cold)
	{
		Lamps(0.5f, new Vector4(225, 250, 560, 0.86f), new Vector4(944, 138, 620, 0), new Vector4(1224, 398, 210, cold ? 0.6f : 0), new Vector4(20, 520, 170, 0.5f));
		Lit = false;
		Paper = new Color("eee9de");
		Street!.Dark(0.16f, true);
		HideFlame();
	}

	/// <summary>The bolt goes back and the blind goes up: whoever was on it comes in, by way of <see cref="NextUp"/>.</summary>
	public void Unbolt()
	{
		if (!Shut) return;
		Shut = false;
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
		Shut = _night = true;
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
		foreach (var c in _stills.GetChildren().Where(c => c.HasMeta("extra"))) c.QueueFree();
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

	/// <summary>After the shutters are up: nobody in it, the blind down, and the one lamp.</summary>
	public void Night()
	{
		Empty();
		_blind.Down = 1; _blind.Visible = true; _flag.Visible = false;
		foreach (var s in _shades) s.QueueFree();
		_shades.Clear();
		Hour(_g!, Staging.Of("") with { Hour = 21.7f, Weather = null }, now: true);
		Street!.OnTheStep(Array.Empty<string>());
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
		_shelf.Visible = _sills.Visible = stock;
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

	/// <summary>A long speech covers whoever's waiting: they're printed paler behind it.</summary>
	public void Dim(bool on)
	{
		var places = Places(_queue.Count);
		for (var i = 0; i < _queue.Count && i < places.Length; i++) _queue[i].P.Tone = on ? 0.35f : places[i].Tone;
		_dimmed = on;
	}
	private bool _dimmed;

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
	private static string? Held(string what) => Print.Cut("prop_" + what) != null ? "prop_" + what : null;

	/// <summary>What the scene's own stage line has them do. What hasn't been built is passed over.</summary>
	public void Direct(Cues c, float there, Staging how)
	{
		if (_down.Count > 0) { foreach (var d in _down) d.QueueFree(); _down.Clear(); }
		if (Caller is not { } one) return;
		var p = one.P;
		var t = there + 0.1f;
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
					for (var i = 0; i < 4; i++) { var k = i; c.Walk(there + k * 0.11f, p, p.Feet + new Vector2(k % 2 == 0 ? 9 : 0, 0), p.Tall, 0.1f); }
					c.Sound(there, "shuffle", at: 300).Sound(there + 0.22f, "shuffle", at: 300);
					c.At(there + 0.46f, () => Forward(one));
					break;
				case "sit":
					// the upper half of them goes down behind the counter, and the back of whatever it is stands up behind them
					var on = arg switch { "barrel" => "barrel", "stool" => "stool", _ => "chair" };
					var seat = Cutout.Stand(on, on switch { "barrel" => 178, "stool" => 130, _ => 268 }, new Vector2(p.Walking ? 244 : p.Feet.X + 12, 676), 0.94f, 3);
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
	}

	// ---------- Christmas Eve ----------

	private readonly List<Puppet> _ward = new();
	private static readonly string[] Ward = { "wc_kraus", "wc_widow_c", "wc_longshoreman", "wc_seamstress_c", "wc_boy", "wc_ricci", "wc_longshoreman_b" };

	/// <summary>Whoever would come, stands outside in the snow, while Mr. Tuttle's at the counter: all of them, or not enough, or nobody.</summary>
	public void Outside(int many) => Street!.OnTheStep(Ward.Take(many), 7);

	/// <summary>And they come in, with a hat. It takes until nine.</summary>
	public void TheWardPays(Cues c, float t, int owed, Action<float> counted)
	{
		_held = true;
		c.At(t, () => { DoorOpens(); Street!.ComeIn(); });
		var x = new[] { 404f, 562, 640, 878, 800, 720, 948 };
		for (var i = 0; i < Ward.Length; i++)
		{
			var cut = Ward[i];
			var p = new Puppet(cut, Guest.Out(cut), new Vector2(-60, 392), 0.8f) { Halo = 3 };
			p.Visible = false;
			Street!.Doorway.AddChild(p);
			_ward.Add(p);
			var at = t + 0.3f + i * 0.26f;
			var tall = Guest.At(cut).Tall * (i == 0 ? 0.86f : 0.66f);
			var to = new Vector2(x[i], i == 0 ? 630 : 574 - i % 2 * 9);
			c.At(at, () => { p.Visible = true; Put(p, Plane(Depth.Front), Sill + new Vector2(0, 10), Guest.Back(cut), 0); p.Tone = i == 0 ? 1 : 0.92f; if (cut == "wc_kraus") p.Hold("prop_hat_of_nickels", 62, true); });
			c.Walk(at, p, to, tall, 0.9f, () => { p.Left = p.Feet.X > 300; });
		}
		c.At(t + 1.5f, () => { if (_ward.Count > 0) _ward[0].React(Mood.Thanks); });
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
		for (var i = 0; i < 9; i++) c.Sound(t + 5.2f + i * 0.42f, "clock_stroke", -2, at: 1165);
	}
}
