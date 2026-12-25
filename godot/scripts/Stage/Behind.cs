using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// Who's behind which door, and what they do all day. The wall's painted (art/stage/places.py); these are the people, whom the visit is
/// about: how many of them there are is said in the scene, and how awake they are is what's in the bottle.
/// </summary>
public partial class Premises
{
	/// <summary>Doors that have a wall of their own, and need no card to say where you are.</summary>
	private bool Built => Cutout.Has("door_" + _door.Id);

	/// <summary>What has to be moved, by the clock: seconds since you came in. All of it stands still with no motion.</summary>
	private readonly List<Action<float>> _goes = new();
	private readonly RandomNumberGenerator _dice = new();
	private string _bottle = "wc_bottle_panacea_plain";
	private float _since;

	private static float Droop(float life) => life < 0.3f ? 1 : life < 0.7f ? 0.55f : 0;

	/// <summary>Somebody who isn't being talked to.</summary>
	private Puppet One(Control on, string cut, Vector2 feet, float tall, float tone, float life, bool left = false, float? lids = null)
	{
		var p = new Puppet(cut, tall, feet, tone, left) { Halo = 2.5f, Life = life, Lids = lids ?? Droop(life), TalksWith = false };
		on.AddChild(p); _crowd.Add(p);
		// (a crowd's worked by one man, who gets round to each of them twenty times a second)
		if (Motion.Now != Motion.Level.None) { p._Process(0.02); p.SetProcess(false); }
		return p;
	}

	private static TextureRect Put(Control on, string art, float x, float y, float w, float tone = 1, float halo = 2, bool flip = false) { var r = Cutout.Pic(art, x, y, w, tone, halo, 0.1f, flip); on.AddChild(r); return r; }

	private int _turn; private float _owed;
	private void Work(float dt)
	{
		_owed = Mathf.Lerp(_owed <= 0 ? dt : _owed, dt, 0.1f);
		var by = Math.Clamp((int)(0.05f / Math.Max(0.004f, _owed)), 1, 5);
		_turn = (_turn + 1) % by;
		for (var i = _turn; i < _crowd.Count; i += by) if (IsInstanceValid(_crowd[i])) _crowd[i]._Process(_owed * by);
	}

	/// <summary>The same thing in a good many places: a bottle in front of each of them.</summary>
	private sealed partial class Laid : Prop
	{
		private readonly Texture2D _what; private readonly List<Vector2> _at; private readonly float _tall;
		/// <param name="at">Where each of them stands.</param>
		public Laid(string art, float tall, IEnumerable<Vector2> at) { _what = Cutout.Art(art); _tall = tall; _at = at.ToList(); TextureFilter = TextureFilterEnum.LinearWithMipmaps; Cutout.Dress(this, 1, 0, 0); }
		public override void _Draw() { var w = _tall * _what.GetWidth() / _what.GetHeight(); foreach (var p in _at) DrawTextureRect(_what, new Rect2(p.X - w / 2, p.Y - _tall, w, _tall), false); }
	}

	/// <summary>One of them coughs, or does something else that can be heard.</summary>
	private void Does(Puppet p, Mood mood, string noise, float db)
	{
		p.React(mood);
		if (!Cues.Held && noise.Length > 0) Voice.Utter(noise, VoiceCast.Of("stranger", null, p.Cut), db: db);
	}

	private void Crowd(Game g, SceneDef s, Staging how, float life)
	{
		_goes.Clear();
		_since = 0; _hush = false; _bath = null; _baths = null; _near.Clear();
		_dice.Seed = (ulong)s.Id.Length * 7 + 3;
		var r = g.D(_door.Id).Remedy ?? "panacea";
		_bottle = r is "syrup" or "bitters" ? $"wc_bottle_{r}_plain" : "wc_bottle_panacea_plain";
		foreach (var x in _hungUp) if (IsInstanceValid(x)) x.QueueFree();
		_hungUp.Clear();
		switch (_door.Id)
		{
			case "kehoe": Kehoe(s.Id == "v_kehoe2", life); break;
			case "dispensary": Dispensary(how.Hour is > 19); break;
			case "store" when s.Id is "v_store1" or "v_store2": Store(s.Id == "v_store1"); break;
			case "store": Dinner(life); break;
			case "cars": Cars(s.Id, life); break;
			case "weiss": Weiss(s.Id, life); break;
			case "ship": Boat(s.Id, how.Weather, life); break;
		}
	}
	/// <summary>They've stopped talking.</summary>
	private bool _hush;
	private Control? _bath, _baths;
	/// <summary>Whoever's nearest, and can be seen to do something about it.</summary>
	private readonly List<Puppet> _near = new();

	/// <summary>What's to be seen of what you've just done, besides what the keeper makes of it.</summary>
	public void Answered(Cues c, string scene, string choice)
	{
		switch (scene + "/" + choice)
		{
			case "v_kehoe1/cough":
				// it goes right through the parish
				for (var i = 0; i < _crowd.Count; i++)
				{
					var p = _crowd[_crowd.Count - 1 - i];
					c.At(0.35f + i * 0.09f, () => { if (IsInstanceValid(p)) p.React(Mood.Ill); });
					if (i % 5 == 0) c.Utter(0.35f + i * 0.09f, i % 2 == 0 ? "coughs" : "cough", VoiceCast.Of("stranger", null, p.Cut), default, -9 - i * 0.3f);
				}
				break;
			case "v_cars1/stop" when _bath is { } bath && _baths is { } bottles:
				c.Sound(0.1f, "crate", 2, 0.7f, at: 1110); c.Sound(0.42f, "wash", 4, at: 1110); c.Sound(0.5f, "bottles_run", 0, at: 1000);
				bath.PivotOffset = new Vector2(20, bath.Size.Y);
				c.Over(0.1f, 0.34f, f => { bath.RotationDegrees = -38 * f; bath.Position = new Vector2(954 - 30 * f, 452 + 34 * f); }, Ease.In);
				c.Over(0.2f, 0.4f, f => { bottles.Position = new Vector2(-150 * f, 90 * f * f); bottles.Modulate = new Color(1, 1, 1, f > 0.96f ? 0 : 1); }, Ease.In);
				c.At(0.3f, () => { _hush = true; foreach (var s in _crowdOn.GetChildren().OfType<Puffs>()) s.Going = false; });
				// one of them sits down, right where he is
				if (_near.Count > 1) { var he = _near[1]; var foot = he.Feet; c.Over(1.1f, 0.5f, f => { if (IsInstanceValid(he)) he.Position = foot - new Vector2(he.Size.X / 2, he.Size.Y - 96 * f); }, Ease.In).At(1.7f, () => { if (IsInstanceValid(he)) { he.Lids = 1; he.Life = 0.2f; } }); }
				break;
			case "v_cars3/blanket":
			{
				var rug = Put(_crowdOn, "tarp_corner", 950, 330, 330, 1, 2);
				c.Sound(0.1f, "cloth", 2, at: 1100);
				c.Over(0.05f, 0.4f, f => { rug.Position = new Vector2(960, 330 + 78 * f); rug.Scale = new Vector2(1, 0.4f + 0.24f * f); }, Ease.Drop);
				break;
			}
			case "v_store2/sit":
				// one after another, all down the shop, they stop smiling, and grin
				for (var i = 0; i < _near.Count; i++) { var p = _near[_near.Count - 1 - i]; c.At(0.8f + i * 0.24f, () => { if (IsInstanceValid(p)) p.React(Mood.Laugh); }); }
				for (var i = 0; i < _line.Count; i++) { var g = _line[i]; var at = g.Position; c.Over(0.8f + i * 0.1f, 0.3f, f => { if (IsInstanceValid(g)) g.Position = at - new Vector2(0, 7 * MathF.Sin(f * MathF.PI)); }, Ease.Even); }
				break;
			case "v_store4/stop" or "v_store3/stop": c.At(0.2f, () => _hush = true); break;
			case "v_grady1/stop" or "v_grady2/stop" or "v_grady3c/stop":
				// it comes off the shelf, and for a second and a half nothing happens; and then there's one of them
				if (_shelf is { } b) { c.Sound(0.05f, "bottle_clink", at: 1040); c.Over(0, 0.3f, f => { b.Position = new Vector2(b.Position.X, 107 - 26 * f); b.Modulate = new Color(1, 1, 1, f > 0.99f ? 0 : 1); }, Ease.Out); }
				if (_loud > 0.5f) break;
				c.At(1.8f, () => Rouse(1)); c.Utter(1.85f, "fuss", VoiceCast.Of("stranger", null, "infant"), default, -10);
				c.At(2.7f, () => Rouse(4)); c.At(3.3f, () => Rouse(11)); c.Utter(3.3f, "wail", VoiceCast.Of("stranger", null, "infant"), default, -10);
				break;
		}
	}
	private readonly List<Control> _line = new();

	/// <summary>What's in the other planes, and goes with the scene.</summary>
	private readonly List<Node> _hungUp = new();
	private T Up<T>(Depth where, T n) where T : Control { Plane(where).AddChild(n); _hungUp.Add(n); return n; }

	// ---------- Kehoe's: thirty men, sitting very straight ----------

	private static readonly string[] Men = { "wc_longshoreman", "wc_oldman_c", "wc_clerk_c", "wc_longshoreman_b", "wc_driver", "wc_newcomer", "wc_oldman" };

	private void Kehoe(bool still, float life)
	{
		Paper = new Color("f2e9d6");
		Lamps(0.4f, new Vector4(170, 220, 420, 0.7f), new Vector4(690, 180, 340, 0.85f), new Vector4(1120, 330, 420, 0.8f));
		var row = new List<Puppet>();
		void Men_(float x, float step, int n, float head, float tall, float tone, int from)
		{
			for (var i = 0; i < n; i++)
			{
				var cut = from == 5 && i == 1 ? "wc_policeman" : Men[(i * 3 + from) % Men.Length];
				// (they're not the same height, sitting down, but nobody's slouching)
				var p = One(_crowdOn, cut, new Vector2(x + i * step, head + tall + (i * 5 + from) % 7 * 1.6f), tall, tone, life, (i + from) % 2 == 0);
				row.Add(p);
			}
		}
		Men_(474, 65, 13, 140, 216, 0.62f, 0);
		Put(_crowdOn, "table_long", 440, 244, 470, 0.8f); Put(_crowdOn, "table_long", 902, 244, 470, 0.8f);
		_crowdOn.AddChild(new Laid(_bottle, 40, Enumerable.Range(0, 13).Select(i => new Vector2(490 + i * 65, 249))));
		_crowdOn.AddChild(new Laid("spoon", 5, Enumerable.Range(0, 13).Select(i => new Vector2(468 + i * 65, 250))));
		Men_(972, 84, 4, 246, 292, 0.82f, 2);
		Put(_crowdOn, "table_long", 916, 392, 640, 0.92f);
		_crowdOn.AddChild(new Laid(_bottle, 58, Enumerable.Range(0, 4).Select(i => new Vector2(1002 + i * 84, 399))));
		_crowdOn.AddChild(new Laid("spoon", 8, Enumerable.Range(0, 4).Select(i => new Vector2(970 + i * 84, 400))));
		Men_(990, 108, 3, 360, 372, 1, 5);
		Up(Depth.Counter, new Laid(_bottle, 78, Enumerable.Range(0, 3).Select(i => new Vector2(1036 + i * 108, 556))));
		Up(Depth.Counter, new Laid("spoon", 11, Enumerable.Range(0, 3).Select(i => new Vector2(996 + i * 108, 556))));
		if (still)
		{
			// one of them has his eyes open
			var awake = row[^3];
			awake.Lids = 0; awake.Life = 0.12f;
		}
		else foreach (var p in row) p.Look(new Vector2(-0.9f, 0.1f));
		var beams = Up(Depth.Dark, new Beams());
		var clock = new Shop.Clock(new Vector2(1212, 88));
		Plane(Depth.Wall).AddChild(clock); _hungUp.Add(clock);
		var struck = 0; var next = 2.4f; var said = row[^2];
		_goes.Add(t =>
		{
			clock.Swing = t;
			// you can hear the clock, if there's nothing else to be heard
			var beat = (int)(t * 3.1f / MathF.PI);
			if (still && beat != struck) { struck = beat; if (!Cues.Held) Sfx.Play("tick", 6, 0, beat % 2 == 0 ? 0.6f : 0.52f, 1240); }
			if (still) return;
			// a car goes by in the street, and the light goes round the room
			var car = t % 11; beams.Go(0.05f * MathF.Sin(t * 0.7f) + (car > 8 ? 0.2f * MathF.Sin((car - 8) / 3 * MathF.PI) : 0), car > 8 ? (car - 8) / 3 : -1);
			if (t < next) return;
			// the policeman begins it, and then another one remembers what he's here for
			Does(said, Mood.Ill, "cough", said == row[^2] ? -9 : -14);
			next = t + _dice.RandfRange(1.6f, 4.4f);
			said = said == row[^2] ? row[_dice.RandiRange(13, row.Count - 1)] : row[^2];
		});
	}

	/// <summary>The day, between the slats of two blinds, and across a room that's been smoked in for twenty years.</summary>
	private sealed partial class Beams : Prop
	{
		private float _a, _car = -1;
		public Beams() { AnchorRight = 1; AnchorBottom = 1; }
		public void Go(float a, float car) { if (Math.Abs(a - _a) < 0.002f && car < 0 == _car < 0) return; _a = a; _car = car; QueueRedraw(); }
		public override void _Draw()
		{
			foreach (var x in new[] { 36f, 230f })
				for (var k = 0; k < 14; k++)
				{
					// (and whoever's going by is dark on them)
					var y = 90 + k * 14 + 10.6f;
					var from = x; var gap = _car < 0 ? -1 : -60 + 560 * _car - (x - 36);
					if (gap > 0 && gap < 148) { DrawRect(new Rect2(from, y, Math.Max(0, gap - 34), 2.6f), Kit.White); DrawRect(new Rect2(x + gap, y, 148 - gap, 2.6f), Kit.White); }
					else DrawRect(new Rect2(from, y, 148, 2.6f), Kit.White);
				}
			for (var k = 0; k < 6; k++)
			{
				var y = 128f + k * 27;
				var from = new Vector2(378, y);
				var way = new Vector2(1, 0.17f + _a + k * 0.028f);
				var len = 940f;
				var to = from + way * len;
				DrawColoredPolygon(new[] { from, from + new Vector2(0, 3), to + new Vector2(0, 21), to }, new Color(Kit.White, 0.17f));
			}
		}
	}

	// ---------- the Dispensary: forty people, and one window ----------

	private static readonly string[] Poor = { "wc_widow_b", "wc_oldman", "wc_seamstress_c", "wc_mother_b", "wc_newcomer", "wc_oldman_c", "wc_widow_c", "wc_boy" };

	private void Dispensary(bool night)
	{
		Paper = night ? new Color("f0e4cb") : new Color("f7f3ea");
		if (night) Lamps(0.68f, new Vector4(390, 400, 380, 1), new Vector4(1118, 170, 420, 0.42f));
		else Lamps(0.34f, new Vector4(1118, 170, 640, 0.95f), new Vector4(200, 200, 380, 0.7f));
		if (night) Up(Depth.Wall, new ColorRect { Position = new Vector2(1078, 104), Size = new Vector2(80, 116), Color = new Color("a29c90"), MouseFilter = MouseFilterEnum.Ignore });
		// how many are on a bench, from where, how far apart, how high they come, how tall, and where the back of the next bench is
		var rows = new (int N, float X, float Step, float Head, float Tall, float Tone, float Bench, float Wide)[]
		{
			(8, 1006, 29, 192, 92, 0.52f, 239, 300), (9, 962, 41, 212, 128, 0.62f, 275, 420), (9, 866, 56, 246, 176, 0.74f, 333, 560), (7, 850, 76, 296, 240, 0.87f, 414, 700), (5, 846, 108, 372, 322, 1, 530, 820),
		};
		for (var k = 0; k < rows.Length; k++)
		{
			var (n, x, step, head, tall, tone, bench, wide) = rows[k];
			if (!night)
				for (var i = 0; i < n; i++)
				{
					var cut = Poor[(i * 3 + k * 2) % Poor.Length];
					var hold = new Control { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(x + i * step, 0) };
					_crowdOn.AddChild(hold);
					var high = (cut == "wc_boy" ? 0.8f : 1) * tall;
					var (who, of, bank, up) = (i, n, step, (i * 5 + k * 3) % 7 * tall * 0.008f);
					var beat = 1.3f + (i * 7 + k * 5) % 9 * 0.17f;
					if (k < 2)
					{
						var p = Cutout.Stand(cut, high, new Vector2(0, head + tall + up), tone, 1.5f, 0.6f, i % 2 == 0);
						hold.AddChild(p);
						_goes.Add(t => p.RotationDegrees = 1.6f * MathF.Sin(t * beat + who * 1.7f));
						continue;
					}
					One(hold, cut, new Vector2(0, head + tall + up), high, tone, 0.8f, i % 2 == 0, 0.2f);
					// every four seconds they've all moved up one
					_goes.Add(t =>
					{
						var (go, f) = ((int)(t / 4), Math.Clamp(t % 4 / 0.6f, 0, 1));
						if (t < 4) go = -1;
						var at = who - go - 1 + (1 - Cues.Eased(f, Ease.Both));
						if (t < 4) at = who;
						at = (at % of + of) % of;
						hold.Position = new Vector2(x + at * bank, f < 1 && t >= 4 ? -3 * MathF.Sin(f * MathF.PI) : 0);
					});
				}
			Put(_crowdOn, "bench_long", k < 2 ? 1118 - wide * 0.46f : 870 - k * 10, bench, wide, tone + 0.08f, 1.5f);
		}
		Up(Depth.Front, Cutout.Pic("dispensary_table", 316, 404, 150, 1, 3));
		var bottles = Up(Depth.Front, new Laid(_bottle, 62, new[] { new Vector2(402, 450), new Vector2(424, 452), new Vector2(446, 450) }));
		foreach (var n in new Control[] { bottles, (Control)Plane(Depth.Front).GetChild(-2) }) Plane(Depth.Front).MoveChild(n, 0);
		Plane(Depth.Front).MoveChild(bottles, 1);
		var spoon = Up(Depth.Front, Cutout.Pic("spoon_chain", 400, 226, 22, 1, 2));
		spoon.PivotOffset = new Vector2(11, 0);
		_goes.Add(t => spoon.RotationDegrees = (night ? 1.2f : 7) * MathF.Sin(t * 2.3f) * (night ? 1 : 0.5f + 0.5f * MathF.Sin(t * 0.37f)));
		if (Keeper is not { } she) return;
		she.P.Lids = night ? 1 : 0; she.P.Life = night ? 0.4f : 1;
	}

	/// <summary>All of them are talking, and it isn't to anybody.</summary>
	private void Chatter(IReadOnlyList<Puppet> who, float rate = 1)
	{
		var next = who.Select((_, i) => 0.4f + i * 0.13f).ToArray();
		_goes.Add(t =>
		{
			for (var i = 0; i < who.Count; i++)
			{
				if (t < next[i]) continue;
				if (_hush) { if (who[i].Talking) { who[i].Talking = false; who[i].Say(0, 0); } continue; }
				// (a phrase, and then a breath)
				var rest = MathF.Sin(t * (0.9f + i * 0.13f) * rate + i * 2.1f) < -0.72f;
				if (!rest) who[i].Say(_dice.RandfRange(0.25f, 1), 0.09);
				who[i].Talking = !rest;
				next[i] = t + (rest ? 0.5f : _dice.RandfRange(0.1f, 0.2f)) / rate;
			}
		});
	}

	// ---------- Harcourt's: sixty girls, standing; and twenty seats ----------

	private void Store(bool lucia)
	{
		_line.Clear();
		Paper = new Color("f3e6cb");
		Lamps(0.42f, new Vector4(1190, 130, 480, 0.95f), new Vector4(690, 170, 380, 0.8f), new Vector4(230, 300, 420, 0.85f));
		// down the shelves, as far as you can see
		var row = new List<Control>();
		for (var i = 13; i >= 0; i--)
		{
			var u = 1 - MathF.Pow(0.84f, i);
			var tall = Mathf.Lerp(330, 34, u);
			row.Insert(0, Cutout.Stand("wc_shopgirl", tall, new Vector2(Mathf.Lerp(398, 1092, u), Mathf.Lerp(142, 192, u) + tall), Mathf.Lerp(0.85f, 0.4f, u), 1.5f, 0.4f, true));
			_crowdOn.AddChild(row[0]);
		}
		for (var k = 11; k >= 0; k--) { var f = MathF.Pow(k / 11f, 1.6f); var w = Mathf.Lerp(12, 62, f); Put(_crowdOn, "seat", 1170 + 122 * f - w * 0.3f, 240 + 146 * f - w * 1.5f, w, 0.7f, 1); }
		foreach (var (n, x, step, head, tall, tone) in new[] { (6, 1012f, 33f, 202f, 98f, 0.5f), (5, 968f, 62f, 226f, 176f, 0.72f) })
			for (var i = 0; i < n; i++) { var g = Cutout.Stand("wc_shopgirl", tall, new Vector2(x + i * step, head + tall), tone, 1.5f, 0.4f, i % 2 == 0); _crowdOn.AddChild(g); row.Add(g); }
		for (var i = 0; i < 4; i++)
		{
			var hold = new Control { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(984 + i * 92, 0) };
			_crowdOn.AddChild(hold);
			// (the black frock belongs to somebody of sixteen)
			var small = lucia && i == 1;
			_near.Add(One(hold, small ? "wc_girl" : "wc_shopgirl", new Vector2(0, small ? 632 : 646), small ? 270 : 352, 1, 0.7f, i % 2 == 1));
			row.Add(hold);
		}
		_line.AddRange(row.SkipLast(4).Reverse());
		// one after another, all down the shop, they change feet
		_goes.Add(t =>
		{
			for (var i = 0; i < row.Count; i++)
			{
				var a = (t + 40 - i * 0.16f) / 5.2f; var f = Math.Clamp((a - MathF.Floor(a)) * 5.2f / 0.4f, 0, 1);
				var side = (int)MathF.Floor(a) % 2 == 0 ? 1 : -1;
				row[i].RotationDegrees = 1.5f * side * (2 * Cues.Eased(f, Ease.Both) - 1);
			}
		});
		foreach (var (x, y, w) in new[] { (1146f, 118f, 16f), (1158, 100, 26), (1176, 78, 40), (1204, 50, 62) }) Up(Depth.Dark, Cutout.Pic("gas_lamp", x, y, w, 1, 1.5f, 0.3f));
		// the money goes up on a wire, in a ball, to somebody who counts it
		var wires = Up(Depth.Dark, new Wires());
		var ball = Up(Depth.Dark, Cutout.Pic("cash_ball", 0, -99, 26, 1, 1.5f));
		_goes.Add(t =>
		{
			var a = t % 7 / 2.6f; var back = t % 14 > 7;
			ball.Visible = a < 1;
			var f = back ? 1 - a : a; f = 1 - (1 - f) * (1 - f) * 0.2f - (1 - f) * 0.8f;
			ball.Position = wires.At(f) - new Vector2(13 * (1.1f - f), 2); ball.Scale = Vector2.One * (1.1f - 0.8f * f);
		});
		Up(Depth.Front, Cutout.Pic("glass_case", 306, 414, 560, 1, 2));
		Up(Depth.Front, new Laid(_bottle, 66, new[] { new Vector2(372, 418) }));
		foreach (var _ in new[] { 0, 1 }) Plane(Depth.Front).MoveChild(Plane(Depth.Front).GetChild(-1), 0);
		Plane(Depth.Front).MoveChild(Plane(Depth.Front).GetChild(1), 0);
	}

	private sealed partial class Wires : Prop
	{
		private static readonly Vector2 A = new(936, 62), B = new(1102, 146);
		public Vector2 At(float f) => A.Lerp(B, f) + new Vector2(0, 7 * MathF.Sin(f * MathF.PI));
		public override void _Draw() => DrawPolyline(Enumerable.Range(0, 12).Select(i => At(i / 11f)).ToArray(), new Color(Print.Ink, 0.8f), 1.6f, true);
	}

	/// <summary>At the back, where they've ten minutes for their dinner; and one bottle, which goes along the row.</summary>
	private void Dinner(float life)
	{
		Paper = new Color("f3e8d2");
		var bricks = Up(Depth.Wall, Cutout.Pic("door_store_back", -20, 0, 1320, 1, 0, 0.1f));
		Plane(Depth.Wall).MoveChild(bricks, 1);
		Lamps(0.4f, new Vector4(405, 230, 480, 0.95f), new Vector4(690, 180, 330, 0.7f), new Vector4(1130, 330, 400, 0.8f));
		var row = new List<Puppet>(); var hands = new List<Vector2>();
		var girls = new[] { "wc_shopgirl", "wc_seamstress_c", "wc_shopgirl", "wc_seamstress", "wc_girl", "wc_shopgirl" };
		for (var i = 0; i < 11; i++) One(_crowdOn, girls[i % 6], new Vector2(482 + i * 80, 142 + 236 + i * 5 % 7 * 2), i % 6 == 4 ? 200 : 236, 0.66f, life, i % 2 == 0);
		for (var i = 0; i < 4; i++)
		{
			row.Add(One(_crowdOn, girls[(i * 2 + 1) % 6], new Vector2(984 + i * 90, 258 + 320 + i * 5 % 7), 320, 1, life, i % 2 == 1));
			hands.Add(new Vector2(1012 + i * 90, 436));
		}
		Put(_crowdOn, "bench_dinner", 916, 430, 620, 0.95f);
		_crowdOn.AddChild(new Crusts(Enumerable.Range(0, 4).Select(i => new Vector2(962 + i * 90, 434))));
		var bottle = Cutout.Stand(_bottle, 66, Vector2.Zero, 1, 2.5f);
		_crowdOn.AddChild(bottle);
		void Bottle(float x, float up, float tip) { bottle.Position = new Vector2(x - bottle.Size.X / 2, 438 - up - bottle.Size.Y); bottle.RotationDegrees = tip; }
		Bottle(hands[0].X, 0, 0);
		var each = life > 1.3f ? 0.8f : life < 0.5f ? 2.4f : 1.5f;
		_goes.Add(t =>
		{
			var n = (int)(t / each); var f = Math.Clamp(t % each / 0.35f, 0, 1);
			// there, and back again
			int Who(int k) { k %= 6; return k < 4 ? k : 6 - k; }
			var (a, b) = (hands[Who(n)], hands[Who(n + 1)]);
			f = Cues.Eased(f, Ease.Both);
			Bottle(Mathf.Lerp(a.X, b.X, f), 12 * MathF.Sin(f * MathF.PI), 9 * MathF.Sin(f * MathF.PI) * Math.Sign(b.X - a.X));
		});
		if (life > 1.3f) Chatter(_crowd, 1.4f); else if (life > 0.8f) Chatter(row.Take(2).ToList(), 0.8f);
	}

	private sealed partial class Crusts : Prop
	{
		private readonly List<Vector2> _at;
		public Crusts(IEnumerable<Vector2> at) => _at = at.ToList();
		public override void _Draw()
		{
			foreach (var p in _at)
			{
				var loaf = Enumerable.Range(0, 9).Select(i => p + new Vector2(15 * MathF.Cos(MathF.PI * i / 8), -11 * MathF.Sin(MathF.PI * i / 8))).ToArray();
				DrawColoredPolygon(loaf, Kit.White); DrawPolyline(loaf.Append(loaf[0]).ToArray(), Print.Ink, 2, true);
				DrawLine(p + new Vector2(-4, -9), p + new Vector2(0, -4), Print.Ink, 1.3f); DrawLine(p + new Vector2(3, -9), p + new Vector2(7, -4), Print.Ink, 1.3f);
			}
		}
	}

	// ---------- the Car Barn, at a quarter past four ----------

	private void Cars(string scene, float life)
	{
		var day = scene == "v_cars2";
		Paper = day ? new Color("f5f1e8") : new Color("efe3cb");
		if (day) Lamps(0.2f, new Vector4(640, 200, 900, 0.9f));
		else Lamps(0.6f, new Vector4(300, 470, 420, 1), new Vector4(1120, 400, 420, 1), new Vector4(690, 190, 300, 0.7f));
		if (day)
		{
			for (var i = 0; i < 5; i++) One(_crowdOn, Men[(i * 2 + 1) % Men.Length], new Vector2(500 + i * 96, 146 + 250), 250, 0.6f, 0.8f, i % 2 == 0);
			Put(_crowdOn, "car_covered", 934, 176, 430, 0.8f);
			var flap = Put(_crowdOn, "tarp_corner", 944, 356, 96, 0.86f, 1.5f); flap.PivotOffset = new Vector2(80, 4);
			// (it's only the one side)
			_goes.Add(t => { var f = MathF.Max(0, MathF.Sin(t * 0.8f)); flap.RotationDegrees = 26 * f * f + 3 * f * MathF.Sin(t * 9); flap.Scale = new Vector2(1, 1 - 0.2f * f); });
			var he = One(_crowdOn, "wc_driver", new Vector2(1120, 700), 380, 1, 1.3f);
			Chatter(new[] { he }, 0.9f);
			return;
		}
		var dry = scene == "v_cars3";
		for (var i = 0; i < 2; i++)
		{
			var x = 946f + i * 172;
			Put(_crowdOn, "stall_dark", x + 4, 172, 164, 0.8f, 0);
			var head = new Control { Position = new Vector2(x + (i == 0 ? 6 : 150), 178), MouseFilter = MouseFilterEnum.Ignore, Scale = new Vector2(i == 0 ? 1 : -1, 1) };
			_crowdOn.AddChild(head);
			var ear = Cutout.Pic("horse_ear", 80, -4, 17, 0.9f, 2); ear.PivotOffset = new Vector2(8, 28); head.AddChild(ear);
			head.AddChild(Cutout.Pic("horse_head", 0, 0, 142, 0.9f, 2));
			var breath = new Puffs(1.9f, 9) { Position = new Vector2(134, 104) }; head.AddChild(breath);
			Put(_crowdOn, "stall", x, 158, 172, 0.86f, 1.5f);
			var k = i;
			_goes.Add(t => { ear.RotationDegrees = (t * 1.1f + k * 1.7f) % 3.1f < 0.3f ? -24 * MathF.Sin((t * 1.1f + k * 1.7f) % 3.1f / 0.3f * MathF.PI) : 0; head.Position = head.Position with { Y = 178 + 4 * MathF.Sin(t * 0.7f + k * 2) }; });
		}
		var row = new List<Puppet>();
		for (var i = 0; i < 6; i++) row.Add(One(_crowdOn, Men[(i * 2) % Men.Length], new Vector2(496 + i * 84, 146 + 244 + i * 3 % 5 * 3), 244, 0.66f, dry ? 0.6f : life, i % 2 == 0));
		// the one that's lying down
		Put(_crowdOn, "straw", dry ? 900 : 264, dry ? 452 : 440, 340, 0.9f, 0);
		Put(_crowdOn, "horse_down", dry ? 960 : 296, dry ? 396 : 402, dry ? 300 : 216, 0.92f, 2);
		if (dry)
		{
			// (the coffee, and nothing stood in it)
			Put(_crowdOn, "tin_bath", 318, 458, 250, 0.95f, 2);
			_crowdOn.AddChild(new Puffs(0.5f, 30) { Position = new Vector2(400, 458) });
			// two of them, on the straw, with their hands out in front of them
			for (var i = 0; i < 2; i++)
			{
				var lie = new Control { Position = new Vector2(1296 + i * 10, 470 + i * 58), RotationDegrees = -86, MouseFilter = MouseFilterEnum.Ignore };
				_crowdOn.AddChild(lie);
				One(lie, "wc_driver", new Vector2(0, 0), 300, 1, 0.16f, false, 1);
			}
			Put(_crowdOn, "straw", 930, 486, 380, 1, 0);
			return;
		}
		var near = new List<Puppet>();
		for (var i = 0; i < 4; i++) near.Add(One(_crowdOn, new[] { "wc_driver", "wc_longshoreman_b", "wc_driver", "wc_longshoreman" }[i], new Vector2(980 + i * 94, 284 + 350 + i * 3 % 5 * 3), 350, 1, life, i % 2 == 1));
		_crowdOn.AddChild(_baths = new Laid(_bottle, 58, Enumerable.Range(0, 6).Select(i => new Vector2(996 + i * 44, 474 + i % 2 * 3))));
		_bath = Put(_crowdOn, "tin_bath", 954, 452, 316, 1, 2);
		_near.AddRange(near);
		foreach (var x in new[] { 1010f, 1110, 1210 }) { var steam = new Puffs(0.42f, 34) { Position = new Vector2(x, 452) }; _crowdOn.AddChild(steam); }
		// nobody's listening
		Chatter(row.Concat(near).ToList(), 1.5f);
	}

	// ---------- Weiss's: they come for the bottle, and they stay an hour ----------

	private void Weiss(string scene, float life)
	{
		var late = scene == "v_weiss3"; var hush = scene == "v_weiss2";
		Paper = new Color("f7f0e0");
		Lamps(0.24f, new Vector4(700, 160, 800, 0.95f), new Vector4(230, 330, 500, 0.8f));
		foreach (var (art, x, w, tall) in new[] { ("broom", 958f, 40f, 0f), ("ham", 1006, 36, 0), ("broom", 1050, 40, 0), ("bucket", 1092, 50, 0), ("broom", 1138, 38, 0), ("ham", 30, 36, 60), ("broom", 400, 38, 0) })
		{
			var h = Up(Depth.Room, Cutout.Pic(art, x, 70 + tall, w, 0.86f, 1.5f)); h.PivotOffset = new Vector2(w / 2, 0);
			Plane(Depth.Room).MoveChild(h, 0);
			var k = x * 0.031f;
			_goes.Add(t => h.RotationDegrees = 2.4f * MathF.Sin(t * (1.1f + k % 0.5f) + k));
		}
		_crowdOn.AddChild(new Laid(_bottle, 54, Enumerable.Range(0, 5).Select(i => new Vector2(956 + i * 30, 337))));
		var beads = new Beads { Position = new Vector2(1184, 108) };
		_crowdOn.AddChild(beads);
		var who = late ? new[] { "wc_oldman_b", "wc_mother_b", "wc_widow_b", "wc_seamstress_c", "wc_oldman" } : hush ? new[] { "wc_mother_b", "wc_oldman_b", "wc_seamstress_c" } : new[] { "wc_mother_b", "wc_oldman_b", "wc_widow_b", "wc_widow_c" };
		var row = new List<Puppet>();
		for (var i = 0; i < who.Length; i++)
		{
			var back = late ? i < 3 : i < who.Length - 2;
			var x = back ? 1000 + i * 92f : 1010 + (i - (late ? 3 : who.Length - 2)) * 150f + (late ? 90 : 50);
			row.Add(One(_crowdOn, who[i], new Vector2(x, back ? 210 + 300 : 238 + 400), back ? 300 : 400, back ? 0.78f : 1, hush ? 0.7f : 1, i % 2 == 0));
		}
		// the pickles; and, after a while, a chair beside them
		Put(_crowdOn, "barrel", 940, 446, 96, 1, 2);
		if (late)
		{
			var she = One(_crowdOn, "wc_widow_chair", new Vector2(1030, 604), 290, 1, 1);
			row.Add(she);
		}
		if (hush) { foreach (var p in row) p.Look(new Vector2(-0.8f, 0.2f)); return; }
		// one of them's talking, and it's mostly about her daughter-in-law
		var tells = row[^1]; var hears = row[^2];
		Chatter(new[] { tells }, 1.1f);
		if (late) Chatter(row.Take(3).ToList(), 1);
		var nod = 2.2f;
		_goes.Add(t => { beads.Stir(t); if (t < nod) return; nod = t + _dice.RandfRange(2.6f, 4.6f); hears.React(late ? Mood.Laugh : Mood.Thanks); });
	}

	/// <summary>A curtain of beads, over the way to the back.</summary>
	private sealed partial class Beads : Prop
	{
		private float _t;
		public void Stir(float t) { if (t - _t < 0.1f) return; _t = t; QueueRedraw(); }
		public override void _Draw()
		{
			for (var i = 0; i < 12; i++)
			{
				var a = 0.03f * MathF.Sin(_t * 1.3f + i * 0.5f) * (1 + 1.6f * MathF.Max(0, MathF.Sin(_t * 0.31f)));
				for (var k = 0; k < 21; k++)
				{
					var y = 6 + k * 14f;
					var p = new Vector2(5 + i * 8.2f + a * y, y);
					if (p.X is < 0 or > 100) continue;
					DrawCircle(p, k % 5 == i % 5 ? 4 : 3, k % 3 == 0 ? Kit.White : Print.Paper);
					if (k % 3 != 0) DrawCircle(p, 2, Print.Ink);
				}
			}
		}
	}

	// ---------- Castle Garden, on the Thursday ----------

	private static readonly string[] Landed = { "wc_newcomer", "wc_mother_c", "wc_oldman_b", "wc_widow_c", "wc_newcomer", "wc_seamstress_c", "wc_boy" };

	private void Boat(string scene, Weather? sky, float life)
	{
		var sit = scene is "v_ship2" or "v_ship2b"; var weep = scene is "v_ship2b" or "v_ship3";
		Paper = new Color("f6f6f2");
		Lamps(0.1f, new Vector4(300, 260, 700, 0.6f));
		// her side, behind the edge of the quay; she lifts with the river, and the gangway with her
		var water = Up(Depth.Wall, new Control { Position = new Vector2(0, 56), Size = new Vector2(1300, 370), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore });
		var side = Cutout.Pic("ship_side", 676, -16, 640, 0.86f, 1.5f, 0.1f);
		water.AddChild(side);
		Plane(Depth.Wall).MoveChild(water, 1);
		var plank = Put(_crowdOn, "gangway", 938, 196, 376, 0.95f, 2); plank.PivotOffset = new Vector2(10, 290);
		_goes.Add(t => { var up = 4 * MathF.Sin(t * 0.9f); side.Position = new Vector2(676, -16 + up); plank.RotationDegrees = -up * 0.17f; });
		var gulls = Up(Depth.Wall, new Gulls());
		_goes.Add(gulls.Fly);
		// down they come, with their beds on their backs, and every one of them has put on his best hat
		if (!sit)
		{
			var line = new List<(Control On, Puppet P, float Tall)>();
			for (var i = 6; i >= 0; i--)
			{
				var on = new Control { MouseFilter = MouseFilterEnum.Ignore };
				_crowdOn.AddChild(on);
				var cut = Landed[i];
				var tall = (cut == "wc_boy" ? 0.78f : 1) * 230;
				if (cut != "wc_boy") on.AddChild(Cutout.Pic("bed_roll", -6, -tall * 0.78f, 78, 1, 2));
				var p = One(on, cut, Vector2.Zero, tall, 1, life, true); p.Sad = weep;
				line.Add((on, p, tall));
			}
			void Along(float t)
			{
				for (var i = 0; i < line.Count; i++)
				{
					// a step, and a wait while somebody has a ticket put on him, and a step
					var beat = t / 2.4f; var go = MathF.Floor(beat) + Cues.Eased(Math.Clamp((beat - MathF.Floor(beat)) * 2.6f, 0, 1), Ease.Both);
					var u = ((i + go) / 7f % 1 + 1) % 1;
					var at = new Vector2(1330, 206).Lerp(new Vector2(880, 556), u);
					var moving = (beat - MathF.Floor(beat)) * 2.6f < 1;
					line[i].On.Position = at - new Vector2(0, moving ? 4 * MathF.Abs(MathF.Sin(t * 9)) : 0);
					line[i].On.Scale = Vector2.One * Mathf.Lerp(0.72f, 1.18f, u);
					line[i].On.ZIndex = 0;
				}
			}
			Along(0); _goes.Add(Along);
			var next = 3f;
			if (weep) _goes.Add(t => { if (t < next) return; next = t + _dice.RandfRange(3, 6); var p = line[_dice.RandiRange(0, 6)].P; Does(p, Mood.Sad, "sob", -14); });
			if (scene == "v_ship1")
			{
				var boy = One(_crowdOn, "wc_tray", new Vector2(1212, 632), 330, 1, 1);
				Chatter(new[] { boy }, 1.2f);
			}
		}
		else
		{
			// they've sat down on their boxes, and it doesn't go forward at all
			for (var i = 0; i < 4; i++)
			{
				var cut = Landed[i];
				var p = One(_crowdOn, cut, new Vector2(988 + i * 92, 286 + 330 + i * 5 % 7 * 2), 330, 1, weep ? 0.6f : 0.3f, i % 2 == 0, weep ? 0.3f : 0.7f);
				if (weep) p.Sad = true; else p.React(Mood.Glad);
				Put(_crowdOn, "box_trunk", 940 + i * 92, 474 + i % 2 * 6, 98, 1, 2);
			}
			for (var i = 0; i < 4; i++) One(_crowdOn, Landed[(i + 3) % 7], new Vector2(1010 + i * 78, 470 - i * 66), 190 - i * 12, 0.8f, weep ? 0.6f : 0.25f, true, 0.7f);
			var again = 2.5f;
			if (!weep) _goes.Add(t => { if (t < again) return; again = t + 2.2f; _crowd[_dice.RandiRange(0, 3)].React(Mood.Glad); });
		}
		if (sky is { } w && w.Sky == Sky.Rain)
		{
			var rain = Cutout.Sheet("weather", 0, 56, 1280, 490); rain.Tell("kind", 2); rain.Tell("much", 0.34f); rain.Tell("wind", -0.3f); rain.Tell("ink", new Color("8a8780"));
			Up(Depth.Dark, rain);
		}
	}

	private sealed partial class Gulls : Prop
	{
		private float _t;
		public void Fly(float t) { if (t - _t < 1 / 12f) return; _t = t; QueueRedraw(); }
		public override void _Draw()
		{
			for (var i = 0; i < 4; i++)
			{
				var a = _t * (0.22f + i * 0.05f) + i * 1.9f;
				var p = new Vector2(500 + i * 40 + 230 * MathF.Cos(a), 176 + i * 12 + 44 * MathF.Sin(a * 1.7f));
				var s = 9 + i * 2.5f; var up = 5.5f * MathF.Sin(_t * (5 + i) + i);
				if (MathF.Sin(a * 0.9f) > 0.3f) up = 3;
				DrawPolyline(new[] { p + new Vector2(-s, -up), p + new Vector2(-s * 0.45f, -up * 0.5f - 3), p, p + new Vector2(s * 0.45f, -up * 0.5f - 3), p + new Vector2(s, -up) }, Print.Ink, 2.2f, true);
			}
		}
	}
}
