using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>The pictures that were cut for the title page and for the sign painter: godot/art/title draws them.</summary>
public static class TitleArt
{
	public static Texture2D Of(string name) => GD.Load<Texture2D>($"res://assets/art/title/{name}.png");

	/// <summary>A piece of scenery at a place, as wide as it's said to be.</summary>
	public static TextureRect Pic(string art, float x, float y, float w, float tone = 1, float halo = 0, float life = 0.3f, bool flip = false) => Hang(Of(art), x, y, w, tone, halo, life, flip);

	public static TextureRect Hang(Texture2D t, float x, float y, float w, float tone = 1, float halo = 0, float life = 0.3f, bool flip = false)
	{
		var r = new TextureRect
		{
			Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
			Position = new Vector2(x, y), Size = new Vector2(w, w * t.GetHeight() / t.GetWidth()), FlipH = flip, MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		return Cutout.Dress(r, tone, halo, life);
	}
}

/// <summary>
/// The paper theatre that the title page is: Mulberry street after the lamps are lit, whoever is waiting in it, and the man they're
/// waiting for. What stands behind the words is this; what hangs before them is <see cref="Front"/>. It all goes on by itself, and
/// nothing on the page waits for any of it.
/// </summary>
public partial class TitleStage : Control
{
	/// <summary>Where the stage begins, under the pelmet, and where its floor is.</summary>
	private const float Top = 190, Floor = 690;

	/// <summary>One of those who are waiting, where they always stand. Whoever has died has left the place.</summary>
	private sealed class One
	{
		public string Who = "";
		public Puppet P = null!;
		public Body Body = Body.Well;
		public Puffs Breath = null!;
		public float NextBreath, NextCough, Phase, Eyes;
		public bool Coughs;
	}

	/// <summary>Everybody who's only passing.</summary>
	private sealed class Passer { public Puppet P = null!; public bool Near; }

	private readonly Control _street = Layer(), _pavement = Layer(), _queue = Layer(), _fore = Layer(), _bills = Layer();
	private readonly Control _wings = Layer(), _drop = Layer(), _pelmet = Layer(), _apron = Layer();
	private readonly Control _far = Layer(), _near = Layer();
	private readonly ColorRect _dark, _wash;
	private readonly TextureRect _bottle;
	private readonly Strings _wires;
	private readonly List<TextureRect> _lit = new();
	private readonly float[] _litTo;
	private readonly List<One> _people = new();
	private readonly List<Passer> _passing = new();
	private readonly Puppet _doctor;
	private readonly Puffs _hisBreath = new(0.7f, 18) { Going = false };
	private readonly RandomNumberGenerator _rng = new();
	private readonly Weather _sky;
	private readonly bool _cold;
	private readonly string[] _pool;
	private string? _last;
	private Cues? _rise;
	private double _t;
	private float _hang, _hangTo = 1, _hangV;
	private double _nextGlance = 1.2, _nextStamp = 2.2, _nextNear = 5.5, _nextFar = 0.2, _nextLight = 1.5, _nextBow = 9, _hisNext = 2, _movedAt = -9;
	private Vector2 _pointer, _ease;
	private bool _on, _going, _crossed;

	/// <summary>What hangs before the words: the drapes, the curtain, the pelmet, and the front of the stage.</summary>
	public Control Front { get; } = Layer();
	/// <summary>Whatever is pasted on the hoarding goes with it when it goes.</summary>
	public Control Bills => _bills;
	/// <summary>The board along the top, for the name of the piece.</summary>
	public Control Pelmet => _pelmet;
	/// <summary>The front of the stage, for what has to be said before it begins.</summary>
	public Control Apron => _apron;

	private static Control Layer() => new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>With the people of a game, as it has left them; or everybody, if there isn't one.</summary>
	public TitleStage(Game? of, bool curtain, bool again = false)
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		_rng.Randomize();
		var month = of == null ? 1 : of.Year is 1886 or 1887 ? of.S.Month - 1 : of.S.Month;
		_sky = of == null ? Weather.Of("snow") : Weather.For(month, of.Seed);
		_cold = Weather.Season(month) is 12 or 1 or 2 or 3 or 11;
		var night = new Color(_cold ? "f3ead6" : "f5ecd8");

		// ---- the street
		AddChild(_street);
		_street.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, -30, Top - 6, 1340, 530));
		var far = Cutout.Pic("street_far", -40, Top, 1360, 0.95f, 0, 0.5f);
		_street.AddChild(far);
		_dark = Cutout.Sheet("lamplight", -30, Top - 6, 1340, 530);
		_dark.Tell("dark", 0.5f);
		_dark.Tell("flicker", Motion.Boils ? 1f : 0f);
		// (in the sheet's own measure: the two street lamps, the brazier of a sky, and a shop or two that's open late)
		_dark.Tell("lamps", new[] { new Vector4(745, 104, 250, 0.98f), new Vector4(74, 150, 170, 0.95f), new Vector4(470, 470, 330, 0.35f), Vector4.Zero, Vector4.Zero, Vector4.Zero });
		_street.AddChild(_dark);
		// the lit windows, a house at a time
		var lit = Cutout.Art("street_lit");
		const int houses = 10;
		_litTo = new float[houses];
		for (var i = 0; i < houses; i++)
		{
			var part = new AtlasTexture { Atlas = lit, Region = new Rect2(lit.GetWidth() / (float)houses * i, 0, lit.GetWidth() / (float)houses, lit.GetHeight()) };
			var pic = new TextureRect { Texture = part, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Position = new Vector2(-40 + 136 * i, Top), Size = new Vector2(136, 1360f * lit.GetHeight() / lit.GetWidth()), MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
			_litTo[i] = i % 4 == 2 ? 0 : 1;
			pic.Modulate = new Color(1, 1, 1, _litTo[i]);
			_street.AddChild(pic);
			_lit.Add(pic);
		}
		_street.AddChild(_far);
		_street.AddChild(Lamp(24, 312, 60));
		_street.AddChild(Fall(-30, Top - 6, 1340, 530, 1, _sky.Much * 0.9f));

		// ---- the pavement, and whoever goes by on it
		AddChild(_pavement);
		if (_sky.Snowing || _cold) _pavement.AddChild(TitleArt.Pic("snow_back", -30, 634, 1340, 1, 0, 0.1f));
		else _pavement.AddChild(new Flags { Position = new Vector2(-30, 648) });
		_pavement.AddChild(Lamp(681, 246, 78));

		// ---- those who are waiting
		AddChild(_queue);
		_wires = new Strings();
		_queue.AddChild(_wires);
		var bottle = Print.Cut("wc_bottle_panacea")!;
		_bottle = TitleArt.Hang(bottle, 0, 0, 98, 1, 0, 0.2f);
		_bottle.Material = null;
		_bottle.PivotOffset = new Vector2(49, 0);
		_queue.AddChild(_bottle);
		foreach (var (who, cut, x, tall, body) in Waiting(of))
		{
			var p = new Puppet(cut, tall, new Vector2(x, Floor - (int)(x / 84) % 2 * 5), 0.96f) { Halo = 3.5f, Life = body.Life, Lids = body.Lids, Tremor = Motion.Boils ? body.Tremor : 0 };
			var one = new One { Who = who, P = p, Body = body, Breath = new Puffs(9, 20) { Going = false }, NextBreath = _rng.RandfRange(0.5f, 4), NextCough = _rng.RandfRange(3, 9), Phase = _rng.Randf() * 6, Coughs = body.Coughs || of == null && who is "kraus" or "marino" };
			p.Step += () => Tread(p, -7);
			_people.Add(one);
			_queue.AddChild(p);
		}
		foreach (var one in _people) _queue.AddChild(one.Breath);
		// (five of them for one evening, since every one is a sheet of pictures; and nobody who could be taken for somebody who used to stand here)
		_pool = new[] { "wc_lady", "wc_lady_c", "wc_policeman", "wc_postman", "wc_newcomer", "wc_boy", "wc_carpenter", "wc_driver", "wc_oldman_b" }.OrderBy(_ => _rng.Randi()).Take(5).ToArray();
		_doctor = new Puppet(of?.Year >= 1893 ? "wc_proprietor_old" : "wc_proprietor", 440, new Vector2(646, Floor + 4)) { Halo = 4.5f };
		_queue.AddChild(_doctor);
		_queue.AddChild(_hisBreath);

		// ---- what's nearer than they are
		AddChild(_fore);
		_fore.AddChild(_near);
		_fore.AddChild(Fall(-30, Top - 6, 880, 540, 1.6f, _sky.Much * 0.13f));
		if (_sky.Snowing || _cold) _fore.AddChild(TitleArt.Pic("snow_front", -30, 678, 1340, 1, 0, 0.1f));
		AddChild(_wash = new ColorRect { Position = new Vector2(-30, Top - 6), Size = new Vector2(1340, 540), Color = night, MouseFilter = MouseFilterEnum.Ignore, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul } });
		AddChild(_bills);
		_bills.AddChild(TitleArt.Pic("hoarding", 762, 224, 530, 1, 3, 0.15f));
		if (_sky.Snowing || _cold) _bills.AddChild(TitleArt.Pic("cap", 760, 220, 534, 1, 0, 0.1f));

		// ---- the front of the house
		Front.AddChild(_drop);
		_drop.AddChild(TitleArt.Pic("curtain", -30, 176, 1340, 1, 0, 0.15f));
		Front.AddChild(_wings);
		_wings.AddChild(TitleArt.Pic("wing", -26, Top - 4, 92, 1, 2.5f, 0.2f));
		_wings.AddChild(TitleArt.Pic("wing", 1280 + 26 - 92, Top - 4, 92, 1, 2.5f, 0.2f, true));
		Front.AddChild(_apron);
		_apron.AddChild(TitleArt.Pic("apron", -30, 700, 1340, 1, 0, 0));
		for (var i = 0; i < 6; i++)
		{
			var x = 96 + i * 124f;
			_apron.AddChild(new Flame { Position = new Vector2(x, 686), Tall = 22 });
			_apron.AddChild(TitleArt.Pic("shell", x - 21, 681, 42, 1, 2, 0.1f));
		}
		Front.AddChild(_pelmet);
		_pelmet.AddChild(TitleArt.Pic("pelmet", -30, 0, 1340, 1, 0, 0));
		Hang(0);

		if (Motion.Now == Motion.Level.None) { _hang = 1; Hang(0); _drop.Visible = false; Crowd(); return; }
		if (!curtain) _drop.Visible = false;
		// (whoever has only changed a setting finds it as it was)
		if (again) { _t = 1.2; _hang = 1; Hang(0); }
	}

	/// <summary>Who's there, where they stand, and what has been done to them.</summary>
	private static IEnumerable<(string Who, string Cut, float X, float Tall, Body Body)> Waiting(Game? g)
	{
		var all = new (string Who, string Cut, float X, float Tall)[] { ("kraus", "wc_kraus", 114, 312), ("bradford", "wc_widow", 202, 290), ("ellsworth", "wc_mother_awake", 286, 298), ("pell", "wc_clerk", 368, 302), ("marino", "wc_seamstress", 440, 286), ("lucia", "wc_girl", 508, 230) };
		foreach (var (who, cut, x, tall) in all)
		{
			if (g == null) { yield return (who, cut, x, tall, Body.Well); continue; }
			var known = g.S.People.TryGetValue(who, out var p);
			if (known && (!p!.Alive || p.Gone)) continue;
			var now = who switch
			{
				"ellsworth" when g.Year > 1885 || !g.P("thomas").Alive => Kit.Ellsworth(g),
				"kraus" when g.Year >= 1893 => "wc_kraus_old",
				"pell" when g.Year >= 1893 => "wc_pell_old",
				"marino" when g.Year >= 1893 => "wc_filomena_grown",
				"lucia" when g.Year >= 1893 => "wc_lucia_grown",
				_ => cut,
			};
			yield return (who, now, x, now is "wc_lucia_grown" ? 306 : tall, known ? Body.Of(g, who) : Body.Well);
		}
	}

	/// <summary>A lamp-post, with its flame.</summary>
	private static Control Lamp(float x, float y, float w)
	{
		var post = Cutout.Pic("street_lamp", x, y, w, 1, 1.5f, 0.3f);
		var k = w / 60;
		post.AddChild(new ColorRect { Position = new Vector2(20, 33) * k, Size = new Vector2(20, 31) * k, Color = Kit.White, MouseFilter = MouseFilterEnum.Ignore });
		post.AddChild(new Flame { Position = new Vector2(30, 62) * k, Tall = 19 * k });
		return post;
	}

	/// <summary>What's coming down. Nearer, it's larger.</summary>
	private ColorRect Fall(float x, float y, float w, float h, float near, float much)
	{
		var s = Cutout.Sheet("weather", x, y, w / near, h / near);
		s.Scale = new Vector2(near, near);
		s.Tell("kind", _sky.Snowing ? 1 : _sky.Sky == Sky.Rain ? 2 : _sky.Sky == Sky.Fog && near <= 1 ? 3 : 0);
		s.Tell("much", much);
		s.Tell("wind", _sky.Wind);
		s.Visible = _sky.Falls || _sky.Sky == Sky.Fog;
		if (!Motion.Boils) s.Tell("fps", 0.0001f);
		return s;
	}

	// ---------- it begins, and it ends ----------

	/// <summary>The curtain goes up, in two pulls. Nothing waits for it: the words behind it can be pressed.</summary>
	public void Rise()
	{
		if (!_drop.Visible) { _on = true; return; }
		_on = true;
		_rise = Cues.On(this);
		_rise.Idle = true;
		_rise.Sound(0.12f, "flats", 0, 0.8f);
		_rise.Over(0.14f, 0.3f, f => _drop.Position = new Vector2(0, -250 * f), Ease.Both);
		_rise.Over(0.5f, 0.36f, f => _drop.Position = new Vector2(0, -250 - 300 * f), Ease.Both);
		_rise.At(0.9f, () => { _drop.Visible = false; _rise = null; });
		_rise.At(0.75f, () => { foreach (var o in _people) Turn(o, new Vector2(0.3f, 0.3f)); });
		_rise.Go();
	}
	/// <summary>Whoever has seen it go up before.</summary>
	public void Up() => _rise?.Finish();

	/// <summary>The flats slide in, for whoever has come back.</summary>
	public void Return() { _on = true; if (Motion.Now != Motion.Level.All) return; var c = Cues.On(this); c.Idle = true; _going = true; c.Over(0, 0.36f, f => Apart(1 - f)).At(0.36f, () => _going = false).Go(); Apart(1); }

	/// <summary>
	/// He bows, and the flats part: the street goes off to the left and the hoarding to the right, and the next page is there behind them. It
	/// has been there all the while, and can be used: this is only what's in front of it.
	/// </summary>
	public static void Part(TitleStage stage, YearMain main, Action next)
	{
		// (nor does anything the size of the page go anywhere, for whoever has asked for less of it)
		if (Motion.Now != Motion.Level.All) { next(); return; }
		stage._rise?.Finish();
		var over = Layer();
		foreach (var part in new[] { stage, stage.Front }) { part.GetParent()?.RemoveChild(part); over.AddChild(part); }
		// they're only pictures of themselves from here on
		foreach (var b in Print.Descendants<Button>(over)) { b.FocusMode = FocusModeEnum.None; b.MouseFilter = MouseFilterEnum.Ignore; if (b.HasMeta("card")) b.RemoveMeta("card"); }
		next();
		main.AddChild(over);
		stage._going = true;
		stage._doctor.React(Mood.Bow);
		var c = Cues.On(over);
		c.Idle = true;
		c.Sound(0.1f, "flats");
		c.Over(0.12f, 0.46f, stage.Apart, Ease.Both);
		c.At(0.6f, over.QueueFree);
		c.Go();
	}

	/// <summary>How far apart the pieces are: 1 is off the page.</summary>
	private void Apart(float f)
	{
		_street.Position = new Vector2(-1330 * f, 0);
		_pavement.Position = new Vector2(-1330 * f, 26 * f);
		_queue.Position = new Vector2(-1420 * f, 0);
		_fore.Position = new Vector2(-1330 * f, 40 * f);
		_bills.Position = new Vector2(560 * f, 0);
		_pelmet.Position = new Vector2(0, -240 * f);
		_apron.Position = new Vector2(0, 130 * f);
		if (_wings.GetChildOrNull<Control>(0) is { } l && _wings.GetChildOrNull<Control>(1) is { } r) { l.Position = new Vector2(-26 - 100 * f, l.Position.Y); r.Position = new Vector2(1214 + 100 * f, r.Position.Y); }
		_wash.Position = new Vector2(-30 - 1330 * f, Top - 6);
	}

	// ---------- what they do while nobody's looking, and when somebody is ----------

	private static void Turn(One o, Vector2 way) { if (o.Body.Life >= 0.4f) o.P.Look(way * Math.Min(1, o.Body.Life)); }
	private static Vector2 Head(Puppet p) => p.Position + new Vector2(p.Size.X / 2, p.Size.Y * 0.14f);

	/// <summary>Somebody coughs, in their own voice, as they are now. (Not while there's a card over it all.)</summary>
	private void Cough(One o, float db = 0)
	{
		o.P.React(Mood.Ill);
		o.Breath.One(5);
		if (Cues.Held) return;
		Voice.Utter("cough", VoiceCast.Of(o.Who, null, o.P.Cut), new VoiceState(Harm: Math.Clamp((1 - o.Body.Life) / 0.7f, 0, 1), Want: Math.Clamp(o.Body.Want, 0, 1)), db, seed: 1 + (int)(_rng.Randi() % 5));
	}

	private void Tread(Puppet p, float db) { if (_on && !Cues.Held) Sfx.Play(_cold ? "steps_snow" : Heard.Feet(p.Cut), db, 0.08f, 1, Math.Clamp(p.Feet.X, 0, 1280)); }

	/// <summary>From one foot to the other.</summary>
	private static void Stamp(Puppet p, float seconds = 0.62f) { if (!p.Walking) p.Walk(p.Feet, p.Tall, seconds); }

	/// <summary>Somebody has been pressed on. They answer as they can.</summary>
	public bool Poke(Vector2 at)
	{
		if (Motion.Now == Motion.Level.None) return false;
		if (new Rect2(_doctor.Position, _doctor.Size).Grow(-30).HasPoint(at)) { _doctor.React(Mood.Laugh); Voice.Utter("laugh", VoiceCast.Of("proprietor", null, null), db: -3, seed: 1 + (int)(_rng.Randi() % 5)); return true; }
		var o = _people.LastOrDefault(o => new Rect2(o.P.Position, o.P.Size).Grow(-14).HasPoint(at));
		if (o == null) return false;
		// (whoever is hard to wake isn't woken by it)
		if (o.Body.Life < 0.4f) return true;
		o.P.Look(new Vector2(0, 0.2f));
		if (o.Coughs) Cough(o);
		else o.P.React(o.Who switch { "bradford" => Mood.Bow, "pell" => Mood.Shock, "ellsworth" => Mood.Refuse, "lucia" => Mood.Laugh, _ => Mood.Thanks });
		return true;
	}

	/// <summary>With no motion, there's somebody in the road all the same.</summary>
	private void Crowd()
	{
		Pass(false, 0.04f, false); Pass(false, 0.88f, true);
	}

	private void Pass(bool near, float? standing = null, bool? left = null)
	{
		var free = _pool.Where(c => c != _last && _passing.All(p => p.P.Cut != c)).ToList();
		_last = free[(int)(_rng.Randi() % (uint)free.Count)];
		var toLeft = left ?? _rng.Randf() < 0.5f;
		// (whoever goes by in front of them is as large as life, and is in nobody's way for long)
		var tall = near ? _rng.RandfRange(326, 346) : _rng.RandfRange(98, 112);
		var y = near ? 712f : _rng.RandfRange(648, 658);
		var from = toLeft ? 880f : -80f; var to = toLeft ? -80f : 880f;
		var p = new Puppet(_last, tall, new Vector2(standing is { } s ? 840 * s : from, y), near ? 1 : 0.55f, toLeft) { Halo = near ? 4.5f : 1.6f };
		(near ? _near : _far).AddChild(p);
		var one = new Passer { P = p, Near = near };
		_passing.Add(one);
		// (the ladies were drawn looking the other way)
		void Face() => p.Left = p.Cut.StartsWith("wc_lady", StringComparison.Ordinal) ? !toLeft : toLeft;
		Face();
		if (standing != null) return;
		if (near) p.Step += () => Tread(p, 0);
		p.Walk(to, 960 / (near ? _rng.RandfRange(128, 170) : _rng.RandfRange(30, 44)), () => { _passing.Remove(one); p.QueueFree(); });
		Face();
	}

	/// <summary>It hangs by two threads, and sways.</summary>
	private void Hang(float turn)
	{
		_bottle.Position = new Vector2(450, Mathf.Lerp(-90, 246, _hang));
		_bottle.RotationDegrees = turn;
		_wires.From(new Vector2(478, 180), new Vector2(522, 180), _bottle.Position + new Vector2(39, 40), _bottle.Position + new Vector2(59, 40));
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.1);
		_t += dt;
		if (Motion.Now == Motion.Level.None) return;
		var few = Motion.Now == Motion.Level.Less ? 2.4f : 1;
		var at = GetViewport().GetMousePosition();
		if (at.DistanceTo(_pointer) > 2) { _movedAt = _t; _pointer = at; }
		if (Motion.Boils && !_going)
		{
			var want = new Vector2(Math.Clamp((at.X - 640) / 640, -1, 1), Math.Clamp((at.Y - 400) / 400, -1, 1));
			_ease = _ease.Lerp(want, 1 - MathF.Exp(-dt * 6));
			void Shift(Control on, float by) => on.Position = -_ease * new Vector2(by, by * 0.3f);
			Shift(_street, 2); Shift(_pavement, 4); Shift(_queue, 6); Shift(_fore, 10); Shift(_bills, 0);
		}

		// it comes down out of the flies, and stays there, for them to look at
		_hangV += ((_hangTo - _hang) * 26 - _hangV * 6.2f) * dt;
		if (_t > 1.1) _hang += _hangV * dt; else _hangV = 0;
		Hang(2.2f * MathF.Sin((float)_t * 1.15f) + _hangV * 3);

		// whoever is under the hand looks at it; otherwise they look at each other, at the bottle, or at nothing
		var watched = _t - _movedAt < 2.6;
		foreach (var o in _people)
		{
			var p = o.P;
			if (o.Body.Sway > 0 && !p.Walking) { p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y); p.RotationDegrees = o.Body.Sway * MathF.Sin((float)_t * 1.3f + o.Phase); }
			o.Eyes -= dt;
			if (watched && o.Eyes < 0 && _pointer.Y > 170 && _pointer.X < 780)
			{
				o.Eyes = _rng.RandfRange(0.08f, 0.3f) / Math.Max(0.4f, o.Body.Life);
				Turn(o, ((_pointer - Head(p)) / 150).LimitLength(1));
			}
			// (what they breathe out can be seen: there's less of it, the less awake they are)
			if (_cold)
			{
				o.NextBreath -= dt * Math.Max(0.35f, o.Body.Life);
				o.Breath.Position = p.Mouth + new Vector2(p.Left ? -26 : 26, 6);
				if (o.NextBreath < 0) { o.NextBreath = _rng.RandfRange(2.6f, 3.8f); o.Breath.One(2.4f); }
			}
			if (!o.Coughs || !_on) continue;
			o.NextCough -= dt;
			if (o.NextCough < 0) { o.NextCough = _rng.RandfRange(9, 19); Cough(o, -5); if (_people.FirstOrDefault(n => n != o && Math.Abs(n.P.Feet.X - p.Feet.X) < 100) is { } next) Turn(next, new Vector2(Math.Sign(p.Feet.X - next.P.Feet.X), 0)); }
		}
		if (_cold) { _hisBreath.Position = _doctor.Mouth + new Vector2(46, 8); _hisNext -= dt; if (_hisNext < 0) { _hisNext = _rng.RandfRange(2.4f, 3.4f); _hisBreath.One(3.4f); } }
		if (_t > _nextGlance && !watched && _people.Count > 0)
		{
			_nextGlance = _t + _rng.RandfRange(0.7f, 1.9f);
			var o = _people[(int)(_rng.Randi() % (uint)_people.Count)];
			var how = _rng.Randf();
			if (how < 0.4f) Turn(o, ((_bottle.Position + new Vector2(49, 90) - Head(o.P)) / 200).LimitLength(1));
			else if (how < 0.6f) Turn(o, new Vector2(1, -0.1f));
			else if (_people.Where(n => n != o).MinBy(n => Math.Abs(n.P.Feet.X - o.P.Feet.X) + _rng.Randf() * 60) is { } other)
			{
				var side = Math.Sign(other.P.Feet.X - o.P.Feet.X);
				Turn(o, new Vector2(side, 0)); Turn(other, new Vector2(-side, 0));
			}
		}
		if (_t > _nextStamp)
		{
			_nextStamp = _t + _rng.RandfRange(1.6f, 3.6f) * (_cold ? 1 : 2.5f);
			var up = _people.Where(o => o.Body.Life >= 0.6f && !o.P.Walking).ToList();
			if (up.Count > 0) Stamp(up[(int)(_rng.Randi() % (uint)up.Count)].P, _rng.RandfRange(0.5f, 0.95f));
		}
		// him: he looks them over, and at you
		var near = watched && new Rect2(_doctor.Position, _doctor.Size).Grow(-40).HasPoint(_pointer);
		if (near && !_crossed) _doctor.React(Mood.Laugh);
		_crossed = near;
		if (watched) _doctor.Look(((_pointer - Head(_doctor)) / 170).LimitLength(1));
		if (_t > _nextBow && !watched)
		{
			_nextBow = _t + _rng.RandfRange(7, 12);
			_doctor.React(_rng.Randf() < 0.5f ? Mood.Bow : Mood.Laugh);
			foreach (var o in _people) if (_rng.Randf() < 0.7f) Turn(o, new Vector2(1, -0.1f));
		}

		// the street
		if (_t > _nextNear) { _nextNear = _t + _rng.RandfRange(9, 16) * few; if (!_passing.Any(p => p.Near)) Pass(true); }
		if (_t > _nextFar) { _nextFar = _t + _rng.RandfRange(4, 9) * few; if (_passing.Count(p => !p.Near) < 3) Pass(false); }
		if (_t > _nextGlance - 0.5 && _passing.FirstOrDefault(p => p.Near) is { } by && _people.FirstOrDefault(o => Math.Abs(o.P.Feet.X - by.P.Feet.X) is > 60 and < 170 && o.Eyes < 0) is { } sees)
		{
			sees.Eyes = 1.4f;
			Turn(sees, new Vector2(Math.Sign(by.P.Feet.X - sees.P.Feet.X), 0.1f));
		}
		if (_t > _nextLight) { _nextLight = _t + _rng.RandfRange(1.4f, 4); var i = (int)(_rng.Randi() % (uint)_lit.Count); _litTo[i] = _litTo[i] > 0.5f ? 0.12f : 1; }
		for (var i = 0; i < _lit.Count; i++) _lit[i].Modulate = new Color(1, 1, 1, Mathf.MoveToward(_lit[i].Modulate.A, _litTo[i], dt * 5));
	}

	// ---------- small things ----------

	/// <summary>A flame, cut out: three of them, shown by turns.</summary>
	private sealed partial class Flame : Prop
	{
		private double _t = GD.Randf();
		private float _k;
		public float Tall { get; init; } = 16;
		public override void _Process(double delta) { if (!Motion.Boils) return; _t += delta; if (_t < 0.13) return; _t = 0; _k = (float)GD.RandRange(-1.0, 1.0); QueueRedraw(); }
		public override void _Draw()
		{
			var h = Tall * (1 + 0.14f * _k); var w = Tall * 0.3f; var lean = w * 0.3f * _k;
			var f = new[] { new Vector2(0, 0), new Vector2(-w, -h * 0.28f), new Vector2(-w * 0.55f + lean * 0.4f, -h * 0.62f), new Vector2(lean, -h), new Vector2(w * 0.6f + lean * 0.4f, -h * 0.58f), new Vector2(w, -h * 0.26f) };
			DrawColoredPolygon(f, Kit.White);
			DrawPolyline(f.Append(f[0]).ToArray(), Print.Ink, 1.4f, true);
		}
	}

	/// <summary>What the bottle hangs by.</summary>
	private sealed partial class Strings : Prop
	{
		private Vector2 _a, _b, _c, _d;
		public void From(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { (_a, _b, _c, _d) = (a, b, c, d); QueueRedraw(); }
		public override void _Draw() { DrawLine(_a, _c, Print.Paper, 3.4f, true); DrawLine(_b, _d, Print.Paper, 3.4f, true); DrawLine(_a, _c, Print.Ink, 1.6f, true); DrawLine(_b, _d, Print.Ink, 1.6f, true); }
	}

	/// <summary>The flagstones, when there's no snow on them.</summary>
	private sealed partial class Flags : Prop
	{
		public override void _Draw()
		{
			DrawRect(new Rect2(0, 0, 1340, 60), Print.Paper);
			DrawLine(new Vector2(0, 0), new Vector2(1340, 0), new Color(Print.Ink, 0.8f), 3);
			DrawLine(new Vector2(0, 26), new Vector2(1340, 26), new Color(Print.Ink, 0.45f), 1.4f);
			for (var i = 0; i < 24; i++) { DrawLine(new Vector2(670 + (i - 12) * 58, 0), new Vector2(670 + (i - 12) * 66, 26), new Color(Print.Ink, 0.4f), 1.3f); DrawLine(new Vector2(670 + (i - 11.5f) * 66, 26), new Vector2(670 + (i - 11.5f) * 78, 60), new Color(Print.Ink, 0.4f), 1.3f); }
		}
	}
}
