using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>The pictures that belong to the table: godot/art/post draws them.</summary>
public static class PostArt
{
	public static Texture2D Of(string name) => GD.Load<Texture2D>($"res://assets/art/post/{name}.png");
	public static TextureRect Pic(string art, float x, float y, float w, float halo = 1.5f, float life = 0.15f, bool flip = false) => TitleArt.Hang(Of(art), x, y, w, 1, halo, life, flip);
}

/// <summary>What there is on the table, besides the words.</summary>
public enum Lies { Sack, Letter, Rack, Nothing }

/// <summary>
/// The table, at night: one lamp on it, and dark all round. It stays where it is while what's lying on it changes. What there is of the
/// lamp's ring is what there is of the oil: with each evening that's used, it draws in.
/// </summary>
public sealed partial class PostTable : Control
{
	/// <summary>The foot of the lamp.</summary>
	public static readonly Vector2 Foot = new(742, 800);
	/// <summary>Where the quarters go.</summary>
	public static readonly Vector2 Dish = new(640, 772);

	private readonly ColorRect _wood;
	private readonly TextureRect _lamp, _heap, _sack, _dish;
	private readonly Control _coins = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly TitleStage.Flame _flame;
	private readonly LampCat _cat;
	private readonly Slides _slides = new();
	private Lies _what = Lies.Nothing;
	/// <summary>Where the lamp is at the rack: it's been pushed to the end of the table, and half of it's off the page.</summary>
	private static readonly Vector2 End = new(74, 846);
	private float _reach, _to;
	private int _oil = -1;
	private float _high = 0.8f;

	public PostTable()
	{
		AnchorRight = 1; AnchorBottom = 1;
		MouseFilter = MouseFilterEnum.Ignore;
		var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/post_table.gdshader") };
		m.SetShaderParameter("grain", PostArt.Of("grain"));
		m.SetShaderParameter("wob", Cutout.Wobble);
		m.SetShaderParameter("flicker", Motion.Boils ? 1f : 0f);
		AddChild(_wood = new ColorRect { Position = new Vector2(0, 56), Size = new Vector2(1280, 744), Material = m, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_heap = PostArt.Pic("heap", 150, 664, 330, 1.5f, 0.1f));
		_heap.PivotOffset = new Vector2(60, _heap.Size.Y);
		_heap.Position = new Vector2(150, 806 - _heap.Size.Y);
		AddChild(_sack = PostArt.Pic("sack", -44, 624, 250, 1.5f, 0.1f));
		AddChild(_dish = PostArt.Pic("dish", Dish.X - 52, Dish.Y - 10, 104, 1.5f, 0));
		AddChild(_coins);
		_lamp = PostArt.Pic("lamp", Foot.X - 43, Foot.Y - 150, 86, 2, 0.1f);
		AddChild(_lamp);
		_lamp.AddChild(_flame = new TitleStage.Flame { Position = new Vector2(43, 67), Tall = 28 });
		AddChild(_slides);
		AddChild(_cat = new LampCat(118) { Position = new Vector2(474, 730), Size = new Vector2(118, 66) });
	}

	/// <summary>Whatever's going round the lamp.</summary>
	public LampMoth? Moth { get => _cat.Moth; set => _cat.Moth = value; }

	/// <summary>What's lying on it: the sack and all that came out of it; or a letter; or, for the rack and the rest, only the light.</summary>
	public void Lay(Lies what, int letters, int oil, int quarters)
	{
		_heap.Visible = _sack.Visible = what == Lies.Sack;
		_lamp.Visible = what != Lies.Nothing;
		_cat.Visible = _dish.Visible = _coins.Visible = what is Lies.Sack or Lies.Letter;
		_lamp.Position = (what == Lies.Rack ? End : Foot) - new Vector2(43, 150);
		if (what != _what) { _slides.Clear(); _settles = 1.6; }
		_what = what;
		_high = Math.Clamp(0.62f + letters / 1500f, 0.62f, 1.2f);
		_wide = Math.Min(1.12f, 0.8f + _high * 0.25f);
		_heap.Scale = new Vector2(_wide, _high);
		Quarters(quarters);
		_to = 280 + 118 * Math.Clamp(oil, 0, 7);
		if (_oil < 0 || Motion.Now == Motion.Level.None) _reach = _to;
		else if (oil < _oil) Sfx.Play("lamp_out", -4);
		_oil = oil;
		_flame.Modulate = new Color(1, 1, 1, oil > 0 ? 1 : 0.55f);
		_flame.Scale = Vector2.One * Math.Clamp(0.55f + oil * 0.08f, 0.55f, 1.05f);
		((ShaderMaterial)_wood.Material).SetShaderParameter("lamp", Flame - _wood.Position);
		Light();
	}
	private float _wide = 1;

	/// <summary>Where the light comes from.</summary>
	public Vector2 Flame => (_what == Lies.Rack ? End : Foot) - new Vector2(0, 94);

	/// <summary>How many there are in the dish.</summary>
	public void Quarters(int quarters)
	{
		Kit.Clear(_coins);
		for (var i = 0; i < Math.Min(quarters, 9); i++) _coins.AddChild(new Coin { Position = Dish + new Vector2(-24 + i % 5 * 12 + (i > 4 ? 6 : 0), 1 - i / 5 * 6), Scale = new Vector2(0.92f, 0.5f) });
	}

	private void Light() => ((ShaderMaterial)_wood.Material).SetShaderParameter("reach", _reach);

	public override void _Process(double delta)
	{
		Shade();
		Settle(delta);
		if (Math.Abs(_reach - _to) < 1) return;
		_reach = Mathf.Lerp(_reach, _to, 1 - MathF.Exp(-(float)Math.Min(delta, 0.1) * 2.6f * Math.Max(1, Motion.Rush)));
		Light();
	}

	/// <summary>The moth's between the lamp and the table, and what isn't lit is a good deal larger than the moth.</summary>
	private void Shade()
	{
		var m = (ShaderMaterial)_wood.Material;
		if (Moth is not { Visible: true } moth || Motion.Now != Motion.Level.All || _what == Lies.Nothing) { m.SetShaderParameter("moth", new Vector4(-9999, 0, 1, 1)); return; }
		var off = moth.At - Flame;
		var far = off.Length();
		m.SetShaderParameter("moth", new Vector4(Flame.X + off.X * 1.7f - _wood.Position.X, Flame.Y + off.Y * 1.7f - _wood.Position.Y, 34 + Math.Max(0, 210 - far) * 0.42f, moth.Open));
	}

	private double _settles = 1.6, _since = 9;
	private bool _tipped;

	/// <summary>A heap of letters is never quite still: one goes down the side of it, and the rest sit down after it.</summary>
	private void Settle(double delta)
	{
		if (_what != Lies.Sack || _tipped || Motion.Now != Motion.Level.All || Cues.Held) return;
		_since += delta; _settles -= delta;
		if (_settles <= 0)
		{
			_settles = GD.RandRange(1.5, 2.9);
			_since = 0;
			var top = 806 - _heap.Size.Y * _high;
			var from = (float)GD.RandRange(0.1, 0.34);
			_slides.Send(new Vector2(150 + 330 * _wide * from, top + 24 * _high), new Vector2(150 + 330 * _wide * (float)GD.RandRange(0.55, 0.95), (float)GD.RandRange(772, 792)));
			Sfx.Play("slip", -16, 0.2f, 0.9f, 260);
		}
		if (_since > 1.4) return;
		var f = (float)_since;
		var give = MathF.Exp(-f * 3.4f) * MathF.Sin(MathF.Min(f, 1.4f) * 15);
		_heap.Scale = new Vector2(_wide * (1 + 0.022f * give), _high * (1 - 0.05f * give));
		_sack.Scale = new Vector2(1 - 0.012f * give, 1 + 0.02f * give);
	}

	/// <summary>
	/// The sack's pulled up on the table, and tipped: what's in it goes everywhere, and some of it lands face up. Where each of those is to lie is
	/// given; <paramref name="lands"/> is told as each comes down. It's over in a second.
	/// </summary>
	public void Tip(Cues c, PostFlight air, IReadOnlyList<Rect2> places, Action<int> lands)
	{
		var rest = _sack.Position;
		_tipped = true;
		var up = new Vector2(236, 236);
		_sack.PivotOffset = _sack.Size / 2;
		MoveChild(_sack, -1);
		_heap.Scale = new Vector2(_heap.Scale.X, 0.02f);
		_sack.Position = new Vector2(120, 830);
		c.Sound(0, "sack");
		c.Over(0, 0.24f, f => { _sack.Position = new Vector2(120, 830).Lerp(up, f); _sack.Scale = Vector2.One * (1 + 0.35f * f); });
		c.Over(0.2f, 0.12f, f => _sack.RotationDegrees = 34 * f, Ease.Back);
		c.Over(0.32f, 0.5f, f => _sack.RotationDegrees = 34 + 5 * MathF.Sin(f * 24) * (1 - f), Ease.Even);
		var r = new Random(1887);
		var mouth = up + new Vector2(290, 250);
		for (var i = 0; i < 40; i++)
		{
			var to = new Vector2(190 + r.Next(300) * (0.3f + 0.7f * (float)r.NextDouble()), 792 - r.Next(90) * (float)r.NextDouble());
			air.Send(mouth + new Vector2(r.Next(-20, 20), r.Next(-34, 34)), to, 0.28f + i * 0.0115f, 0.26f + 0.1f * (float)r.NextDouble(), 60 + r.Next(110), r.Next(-500, 500), new Vector2(66, 42), i % 3 == 0);
		}
		for (var i = 0; i < places.Count; i++)
		{
			var n = i;
			var t = 0.3f + 0.055f * i;
			air.Send(mouth, places[i].GetCenter(), t, 0.3f, 120, i % 2 == 0 ? 180 : -180, new Vector2(150, 88), false, () => lands(n));
		}
		c.Over(0.45f, 0.4f, f => _heap.Scale = new Vector2(_heap.Scale.X, Math.Max(0.02f, _high * f)), Ease.Out);
		for (var i = 0; i < 3; i++)
		{
			// a quarter or two gets out
			var coin = new Coin { Visible = false };
			AddChild(coin);
			var n = i; var at = 0.42f + 0.13f * i;
			c.At(at, () => coin.Visible = true);
			c.Over(at, 0.5f, f => { coin.Position = new Vector2(Mathf.Lerp(480 + n * 40, 560 + n * 90, f), 640 + 146 * MathF.Min(1, f * 2.2f) - 14 * Math.Abs(MathF.Sin(f * 9)) * (1 - f)); coin.Turn = f * 2.6f; }, Ease.Out);
			c.Sound(at + 0.22f, "coin", -4, 1 + 0.06f * n);
			c.At(at + 0.9f, coin.QueueFree);
		}
		c.Over(0.84f, 0.22f, f => { _sack.Position = up.Lerp(rest, f); _sack.Scale = Vector2.One * (1.35f - 0.35f * f); _sack.RotationDegrees = 34 * (1 - f); }, Ease.Both);
		c.At(1.07f, () => { _tipped = false; _settles = 0.9; _since = 9; });
	}
}

/// <summary>Letters in the air, all on one sheet: from a hole, or the sack, to wherever they're going. When the last of them is down there's nothing here.</summary>
public sealed partial class PostFlight : Prop
{
	private sealed record One(Vector2 From, Vector2 To, float T, float Takes, float Arc, float Spin, Vector2 Size, bool Front, Action? Down) { public bool Landed; }
	private readonly List<One> _all = new();
	private float _t;

	public PostFlight() { AnchorRight = 1; AnchorBottom = 1; }

	public void Send(Vector2 from, Vector2 to, float after, float takes, float arc, float spin, Vector2 size, bool front, Action? down = null)
	{
		if (_all.Count == 0) _t = 0;
		_all.Add(new One(from, to, _t + after, Math.Max(0.01f, takes), arc, spin, size, front, down));
	}

	/// <summary>They're all where they were going.</summary>
	public void Finish()
	{
		foreach (var o in _all.ToList()) if (!o.Landed) { o.Landed = true; o.Down?.Invoke(); }
		_all.Clear();
		QueueRedraw();
	}

	/// <summary>Has them go with a list: whoever finishes that finishes these.</summary>
	public void With(Cues c, float t) { if (_all.Count > 0) c.Over(t, Math.Max(0.01f, _all.Max(o => o.T + o.Takes) - _t - t), f => { if (f >= 1) Finish(); }, Ease.Even); }

	public override void _Process(double delta)
	{
		if (_all.Count == 0) return;
		if (Motion.Now == Motion.Level.None) { Finish(); return; }
		if (Cues.Held) return;
		_t += (float)Math.Min(delta, 0.1) * Math.Max(1, Motion.Rush);
		foreach (var o in _all.Where(o => !o.Landed && _t >= o.T + o.Takes).ToList()) { o.Landed = true; o.Down?.Invoke(); }
		if (_all.All(o => o.Landed)) _all.Clear();
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (var o in _all)
		{
			if (_t < o.T || o.Landed) continue;
			var f = Math.Min(1, (_t - o.T) / o.Takes);
			var at = o.From.Lerp(o.To, f) - new Vector2(0, o.Arc * 4 * f * (1 - f));
			DrawSetTransform(at, Mathf.DegToRad(o.Spin * (1 - f)), Vector2.One * (0.7f + 0.3f * f));
			One1(this, o.Size, o.Front);
		}
		DrawSetTransform(Vector2.Zero);
	}

	/// <summary>One of them: the flap side, or the side with a stamp on it.</summary>
	public static void One1(CanvasItem on, Vector2 s, bool front)
	{
		var r = new Rect2(-s / 2, s);
		on.DrawRect(r.Grow(1.5f), Print.Paper);
		on.DrawRect(r, Print.Ink, false, 1.8f);
		if (front)
		{
			on.DrawRect(new Rect2(r.End.X - s.X * 0.2f, r.Position.Y + 4, s.X * 0.13f, s.Y * 0.3f), Print.Ink);
			for (var i = 0; i < 2; i++) on.DrawLine(new Vector2(r.Position.X + s.X * 0.2f, s.Y * (0.06f + 0.16f * i)), new Vector2(r.Position.X + s.X * (0.66f - 0.14f * i), s.Y * (0.06f + 0.16f * i)), Print.Ink, 1.5f);
		}
		else on.DrawPolyline(new[] { r.Position, new Vector2(0, s.Y * 0.12f), new Vector2(r.End.X, r.Position.Y) }, Print.Ink, 1.5f, true);
	}
}

/// <summary>Whose voice a letter's in, when it's read: it's the voice of whoever wrote it, whatever name they've put at the foot.</summary>
public static class PostVoice
{
	public static VoiceDef Of(LetterDef l)
	{
		VoiceDef By(string id) => VoiceCast.ById(id);
		// everybody who goes on writing; and two who'd rather that you didn't know
		var v = l.Who switch
		{
			"holm" => By("Mrs. Berta Holm"),
			"pett" => By("he, old") with { Id = "pett", Hz = 101, Tract = 0.97f, Rate = 5.4f, Rough = 0.34f, Tremor = 0.1f, Rests = 1.35f },
			"voss" => By("a boy") with { Id = "voss", Rate = 7.8f, Rests = 0.8f },
			"opr" => By("he, young") with { Id = "opr", Air = Air.Clipped, Rate = 8.2f, Swing = 0.1f, Rests = 0.7f, Clear = 0.95f },
			"pruitt" => By("he, with money") with { Id = "pruitt", Air = Air.Clipped, Hz = 128, Clear = 1, Nasal = 0.2f },
			"pike" => By("she, old") with { Id = "pike", Air = Air.Clipped, Clear = 1, Bright = 0.4f, Tremor = 0.05f },
			"michael" => By("feeney") with { Id = "michael", Hz = 168, Breath = 0.4f },
			_ => null,
		};
		v ??= l.Id switch
		{
			"krausl" => By("kraus"),
			"michael" or "michael2" => By("feeney") with { Id = "michael", Hz = 168, Breath = 0.4f },
			"horse" => By("A car driver"),
			"hen" => By("marino"),
			"mule" or "dog" or "stove" or "jail" => By("he, large"),
			"senator" => By("he, with money"),
			"deaf" => By("he, old") with { Id = "deaf", Level = 3 },
			_ => null,
		};
		if (v != null) return v;
		var s = l.Signed;
		var she = s.Contains("Mrs.") || s.Contains("Miss") || s.Contains("L. M.") || s.Contains("太太") || s.Contains("小姐") || s.Contains("夫人") || l.Kind is "baby";
		var one = By(l.Hand == "child" ? "a boy" : she ? "she" : "he");
		// nobody's exactly anybody else
		var h = Weather.StableHash(l.Who.Length > 0 ? l.Who : l.Id);
		float Off(int bit, float by) => 1 + ((h >> bit) % 100 / 50f - 1) * by;
		return one with { Id = "letter/" + (l.Who.Length > 0 ? l.Who : l.Id), Hz = one.Hz * Off(0, 0.13f), Tract = one.Tract * Off(4, 0.04f), Rate = one.Rate * Off(8, 0.14f), Rests = one.Rests * Off(12, 0.25f), Breath = Math.Clamp(one.Breath + (h >> 16) % 10 * 0.035f, 0, 1), Air = ((h >> 3) % 5) switch { 0 => Air.Lilt, 1 => Air.Timid, 2 => Air.Drawl, _ => Air.Plain } };
	}

	/// <summary>How they are: there's a black edge on it, or something the matter that can be heard.</summary>
	public static VoiceState How(LetterDef l) => l.Hand == "black" ? new(Grief: 0.8f) : l.Kind switch
	{
		"habit" => new(Want: 0.45f), "blue" => new(Dosed: 0.35f), "fever" => new(Want: 0.3f), "lungs" => new(Harm: 0.35f), "lonely" => new(Hush: 0.1f), _ => default,
	};

	/// <summary>All of a letter's read out, and not only what's between quotation marks. On any thread.</summary>
	public static Spoken Read(string text, VoiceDef who, VoiceState how)
	{
		VoiceSynth.Pinyin ??= Pinyin.Of;
		if (Voice.Pace > 0) return VoiceSynth.Say(text, who, how, all: true, pace: Voice.Pace);
		// all at once: the words are there, and as much of them is said as makes it theirs
		var s = VoiceSynth.Say(text, who, how, all: true, pace: 1.45f, most: 2f);
		return new Spoken { Pcm = s.Pcm, At = new float[text.Length], Seconds = s.Seconds, Mouth = s.Mouth, Syllables = s.Syllables, From = s.From, To = s.To };
	}
}
