using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// One thing that there was to do with your own hands, in one of the years. It isn't in the rules, and nothing comes of it: it's answered in the
/// street, and in pencil, at the head of the page.
/// </summary>
public sealed class YearsDeed
{
	public required int Year { get; init; }
	public required string Title { get; init; }
	public required string Note { get; init; }
	/// <summary>How many times it can be done.</summary>
	public int Most { get; init; } = 1;
	public int Done { get; set; }
	/// <summary>Where in the street it is; null while it isn't to be seen.</summary>
	public required Func<Vector2?> At { get; init; }
	public float Reach { get; init; } = 46;
	/// <summary>Gets it ready.</summary>
	public Action? Begin { get; init; }
	/// <summary>The first time, the second, and so on.</summary>
	public required Action<int> Do { get; init; }
	/// <summary>What's put down about it, after so many.</summary>
	public required Func<int, string> Says { get; init; }
}

// what's done in the street, by whoever has the shop
public sealed partial class YearsStreet
{
	private TextureRect? _man, _tool;
	private Vector2 _manAt;
	private float _manHop, _manTip, _toolTurn;
	private readonly Bits _bits = new();
	private YearsHeap? _heap;
	private YearsGoer? _friend, _motor, _flag;
	private Action? _friendAgain;
	private float _friendIn;
	private YearsRing? _ring;
	private YearsSays? _says;
	private readonly List<Control> _spilt = new();

	/// <summary>The things of the shop's own that move, a frame at a time.</summary>
	private void Deeds(float dt)
	{
		if (_man != null)
		{
			_manHop = Mathf.MoveToward(_manHop, 0, dt * 60); _manTip = Mathf.MoveToward(_manTip, 0, dt * 80); _toolTurn = Mathf.MoveToward(_toolTurn, 0, dt * 260);
			_man.Position = _manAt - _man.PivotOffset - new Vector2(1.2f * MathF.Sin((float)_t * 0.8f), _manHop);
			_man.RotationDegrees = _manTip + 1.2f * MathF.Sin((float)_t * 0.9f);
			if (_tool != null) { _tool.Position = _manAt + new Vector2(13, -58 - _manHop); _tool.RotationDegrees = 14 + _toolTurn; }
		}
		if (_friend is { Gone: true }) { _friend = null; _friendIn = 0.6f; }
		if (_friend == null && _friendAgain != null && (_friendIn -= dt) < 0) _friendAgain();
	}

	/// <summary>Himself, an inch high, at a place.</summary>
	private void Man(Vector2 at, bool tool = false)
	{
		_man?.QueueFree(); _tool?.QueueFree(); _tool = null;
		_manAt = at;
		_near.AddChild(_man = YearsArt.Small(_now.Year >= 1893 ? "wc_proprietor_old" : "wc_proprietor", 78, at));
		if (!tool) return;
		_near.AddChild(_tool = YearsArt.Pic("shovel", 0, 0, 20, 1, 1.5f, 0));
		_tool.PivotOffset = new Vector2(10, 40);
		_tool.Position = at + new Vector2(13, -58);
	}

	private void Everybody(float hop, float bow = 0)
	{
		foreach (var w in _queue.Concat(_bank)) w.Bow = bow;
		foreach (var g in _go.Where(g => g.What == "walker")) { if (hop > 0) g.Jump(hop); if (bow > 0) g.Tip(bow); }
	}

	/// <summary>It's another year: whoever was in the middle of something has done with it.</summary>
	public void Leave()
	{
		foreach (var o in new Control?[] { _man, _tool, _ladder, _ring, _says }) o?.QueueFree();
		_man = _tool = _ladder = null; _ring = null; _says = null; _friendAgain = null;
		_board.Worn = 1;
		foreach (var s in _up.Values.OfType<YearsSign>()) s.Shown = 999;
		foreach (var g in new[] { _motor, _flag }) g?.Halt(0);
		_motor = _flag = null;
	}

	/// <summary>What wasn't shovelled went by itself, in the end.</summary>
	private void Thaw(Cues c, float t, float seconds)
	{
		if (_heap is not { } h) return;
		_heap = null;
		var from = h.High;
		c.Over(t, seconds, f => { if (IsInstanceValid(h)) h.High = from * (1 - f); }).At(t + seconds, h.QueueFree);
	}

	private Cues Aside() { var c = Cues.On(this); c.Idle = true; return c; }

	/// <summary>What there is to do in a stretch of years, if one of them has something; it's the last year of them that says which.</summary>
	public YearsDeed? Deed(int year)
	{
		var rows = _g.Ledger;
		var large = rows.Where(r => r.Year <= year).Max(r => r.Boxes) >= 14000;
		return year switch
		{
			1888 => new YearsDeed
			{
				Year = 1888, Title = T("Shovel the step"), Note = T("It’s up to the lamp."), Most = 4, At = () => new Vector2(626, 214), Reach = 70,
				Begin = () => { _all.AddChild(_bits); _all.MoveChild(_bits, _near.GetIndex() + 1); },
				Do = Dig, Says = n => n < 4 ? T("The step: begun.") : T("The step, by hand. Nobody was charged for it."),
			},
			1889 or 1890 => Wave(),
			<= 1893 when large => Letters(),
			<= 1893 => new YearsDeed
			{
				Year = 1891, Title = T("Go over the sign again"), Note = T("It has had a good many winters."), Most = 5, At = () => new Vector2(ShopX + 60 + 46 * Math.Min(4, _over), Ground - 124), Reach = 60,
				Begin = () => { _over = 0; _board.Worn = 0; _built.AddChild(_ladder = YearsArt.Pic("ladder", ShopX + 40, Ground - 106, 34, 1, 2, 0)); Man(new Vector2(ShopX + 57, Ground - 12)); },
				Do = n =>
				{
					_over = n;
					Sfx.Play("brush", 0, 0.1f, 1, ShopX + n * 50);
					if (n < 5 && _ladder != null) { _ladder.Position = new Vector2(ShopX + 40 + 50 * n, _ladder.Position.Y); _manAt = new Vector2(ShopX + 57 + 50 * n, Ground - 12); }
					_manHop = 6;
					var from = _board.Worn;
					Aside().Over(0, 0.5f, f => _board.Worn = Mathf.Lerp(from, n / 5f, f), Ease.Even).Go();
					if (n == 5) { _ladder?.QueueFree(); _ladder = null; _manAt = new Vector2(Door + 34, Walk + 4); }
				},
				Says = n => n < 5 ? T("The sign: begun.") : T("The sign, gone over. The same words."),
			},
			<= 1898 => Telephone(large && !_g.S.Flags.Contains("counter")),
			<= 1901 => Remarked(1899) switch { 0 => Boy(), 1 => Rice(), _ => Hat() },
			<= 1904 => Horn(large),
			_ => new YearsDeed
			{
				Year = 1905, Title = T("Open one"), Note = T("They’re all asking the one thing."), Most = 4, At = () => _sacks.Count > 0 ? new Vector2(_now.Works ? WorksX + 150 : Door + 60, Walk - 46) : new Vector2(Door + 60, Walk - 46), Reach = 60,
				Do = n =>
				{
					Sfx.Play("slit", 0, at: 900); Sfx.After(0.16f, "unfold", 0, 900);
					var at = _now.Works ? new Vector2(WorksX + 150, Walk - 20) : new Vector2(Door + 60, Walk - 20);
					Say(n switch { 1 => T("“Is it true?”"), 2 => T("“Is it so?”"), 3 => T("“I only want to know if it’s so.”"), _ => T("“You could put yes or no.”") }, at, new Vector2(_now.Works ? 900 : 700, 78 + n % 2 * 16));
				},
				Says = n => n < 4 ? T("Opened one. Put it back.") : T("Opened four. Put them back."),
			},
		};
	}
	private TextureRect? _ladder;
	private int _over;

	/// <summary>Which of the things that could have been said of a year was.</summary>
	private int Remarked(int year)
	{
		var row = _g.Ledger.FirstOrDefault(r => r.Year == year);
		if (row == null || !_g.C.Copy.TryGetValue("year:" + year, out var all)) return -1;
		return all.ToList().FindIndex(x => x.EndsWith(row.Remark, StringComparison.Ordinal));
	}

	// ---------- the snow ----------

	private void Dig(int n)
	{
		if (_heap == null) return;
		var from = _heap.High; var to = 1 - n / 4f;
		Sfx.Play("steps_snow", 3, 0.08f, 0.62f, 620); Sfx.After(0.12f, "cloth", -4, 660, pitch: 0.8f);
		if (n == 1) { _stuck.Visible = false; Man(new Vector2(620, 306), true); }
		_manHop = 5; _toolTurn = -70;
		var side = n % 2 == 0 ? 1 : -1;
		_bits.Throw(12, new Vector2(626, 252 + 16 * n), new Vector2(626 + side * 130, 150), 16);
		Aside().Over(0, 0.26f, f => { if (_heap != null && IsInstanceValid(_heap)) _heap.High = Mathf.Lerp(from, to, f); }).Go();
		if (n == 4) _birds.Scatter();
	}

	// ---------- somebody who used to come in ----------

	private YearsDeed Wave()
	{
		var (who, cut, tall) = ("", "wc_postman", 78f);
		foreach (var (id, c, t) in new[] { ("kraus", "wc_kraus", 82f), ("marino", "wc_seamstress", 76f), ("bradford", "wc_widow", 72f), ("pell", "wc_clerk", 77f), ("lucia", "wc_girl", 60f) })
			if (_g.S.People.TryGetValue(id, out var p) && p.Alive && !p.Gone) { (who, cut, tall) = (id, c, t); break; }
		var name = who.Length > 0 ? _g.C.CastBy[who].Name : T("the postman");
		// (a hand is put up to whoever puts one up. It depends what there's been between you)
		var warm = who.Length == 0 || _g.S.People[who].Trust >= 3;
		var right = true;
		void Come() { _friend = new YearsGoer("friend", YearsArt.Small(cut, tall, Vector2.Zero, flip: !right), Walk + 12, right ? 52 : -52, 2.4f) { Feet = Motion.Now == Motion.Level.None ? 330 : right ? -10 : 1290, Row = 2 }; right = !right; Go(_friend, _near); }
		return new YearsDeed
		{
			Year = 1889, Title = F($"Wave to {name}"), Note = who.Length > 0 ? T("Going by. You’ve not seen each other since the snow.") : T("Going by. There’s nobody else you’d know."), Most = 3, Reach = 62,
			At = () => _friend is { Gone: false } f && f.Middle is > 60 and < 1220 ? new Vector2(f.Middle, Walk - 84) : null,
			Begin = () => { _friendAgain = Come; Come(); Man(new Vector2(Door + 44, Walk + 2)); },
			Do = n =>
			{
				_manHop = 9; _manTip = -14;
				if (_friend == null) return;
				_friend.Halt(warm ? 2.2f : 0.9f);
				var f = _friend;
				Aside().At(0.35f, () => { if (IsInstanceValid(f)) { if (warm) f.Jump(10); f.Tip(warm ? 16 : 5); } }).Sound(0.35f, warm ? "steps_boots" : "shuffle", -3, at: Math.Clamp(f.Middle, 100, 1180)).Go();
				Everybody(3);
			},
			Says = n => warm ? n == 1 ? F($"{name}, going by. Waved.") : F($"{name}, going by. Waved again.") : F($"{name}, going by. Waved. Got a nod."),
		};
	}

	// ---------- the sign ----------

	private YearsDeed Letters()
	{
		YearsSign? Sign() => _up.Values.OfType<YearsSign>().FirstOrDefault();
		// the last five of them; or as far as the roof goes, if there's more of the name than there is of the roof
		var name = _g.S.Remedies[0].Name.ToUpperInvariant();
		var room = YearsSign.Room(name, YearsLook.Of(_g, _g.Ledger.FindIndex(r => r.Year == 1893)).Sign > 1);
		var most = Math.Min(5, room - 1);
		return new YearsDeed
		{
			Year = 1893, Title = T("Put another letter up"), Note = T("There’s still some roof."), Most = most, Reach = 90,
			At = () => Sign() is { } s ? new Vector2(Math.Min(1240, s.Position.X + s.End + 24), s.Position.Y - 26) : null,
			Begin = () => { if (Sign() is { } s) s.Shown = room - most; },
			Do = n =>
			{
				if (Sign() is not { } s) return;
				s.Put(room - most + n);
				Sfx.Play("knock", 0, 0.04f, 0.8f + 0.03f * n, 1000); Sfx.After(0.18f, "board", -5, 1100);
				_birds.Scatter(); Everybody(4);
			},
			Says = n => n < most ? T("The sign: another letter. It can be seen from Brooklyn.") : room < name.Length ? T("The sign: there isn’t the roof for the rest. It’s paid for.") : T("The sign: all of it. The house behind has lost its sun."),
		};
	}

	// ---------- 1898 ----------

	private YearsDeed Telephone(bool sells)
	{
		// (it's in the front office; or it's on the wall, by the shelf)
		var at = new Vector2(ShopX + 262, Ground - 60);
		void Rings() { if (_ring == null || !IsInstanceValid(_ring)) return; Sfx.Play("telephone", -2, 0.01f, 1, at.X); _ring.Go(); _birds.Scatter(); }
		return new YearsDeed
		{
			Year = 1898, Title = T("Answer it"), Note = T("It was put in on Monday. It hasn’t done that before."), At = () => at + new Vector2(0, -34), Reach = 70,
			Begin = () =>
			{
				_near.AddChild(_ring = new YearsRing { Position = at });
				var c = Aside();
				for (var i = 0; i < 4; i++) c.At(0.05f + i * 3.1f, Rings);
				c.Go();
			},
			Do = n =>
			{
				_ring?.QueueFree(); _ring = null;
				Sfx.Play("talk_up", 0, at: at.X);
				Say(T("“I was wanting the coal.”"), at, new Vector2(ShopX + 300, 22));
			},
			Says = n => sells ? T("The telephone. He’d wanted the coal man. He took six.") : T("The telephone. He’d wanted the coal man. Told him to keep warm."),
		};
	}

	/// <summary>Something that's said, or is written, on a slip over the street.</summary>
	private void Say(string text, Vector2 from, Vector2 to)
	{
		_says?.QueueFree();
		AddChild(_says = new YearsSays(text, from) { Position = to });
		var s = _says;
		if (Motion.Now == Motion.Level.None) return;
		s.Scale = Vector2.One * 0.2f;
		Aside().Over(0, 0.16f, f => { if (IsInstanceValid(s)) s.Scale = Vector2.One * (0.2f + 0.8f * f); }, Ease.Back).At(4.2f, () => { if (IsInstanceValid(s)) { if (_says == s) _says = null; s.QueueFree(); } }).Go();
	}

	// ---------- 1899: what was sent back; or the boy; or the horse ----------

	private YearsDeed Boy()
	{
		var back = _g.Ledger.First(r => r.Year == 1899).Back;
		void Spill(int n)
		{
			for (var i = 0; i < 4; i++)
			{
				var e = new YearsEnvelope { Position = new Vector2(330 + (n * 4 + i) * 37 % 132, Walk - 1 - (n * 3 + i * 5) % 11 - n * 2), RotationDegrees = (n * 31 + i * 47) % 70 - 35 };
				_walk.AddChild(e); _spilt.Add(e);
			}
		}
		return new YearsDeed
		{
			Year = 1899, Title = T("Ring for the boy"), Note = F($"{back:#,0} sent back, this year. They’re in the hall."), Most = 4, At = () => new Vector2(376, Ground - 100), Reach = 74,
			Do = n =>
			{
				Sfx.Play("door_bell", -3, 0.02f, 1.35f, 900);
				if (Motion.Now == Motion.Level.None) { Spill(n); if (n == 4) Second(); return; }
				var boy = YearsArt.Small("wc_boy", 58, Vector2.Zero, flip: true);
				var arms = new YearsEnvelope { Position = new Vector2(6, 26), Many = 3 };
				boy.AddChild(arms);
				var g = new YearsGoer("boy", boy, Walk + 6, -440, 6) { Feet = WorksX + 130, Row = 2 };
				Go(g, _near);
				var c = Aside();
				for (var i = 0; i < 5; i++) c.Sound(0.1f + i * 0.17f, "steps_boy", -3, at: 900 - i * 90);
				c.At(0.98f, () =>
				{
					if (IsInstanceValid(g)) { _go.Remove(g); g.QueueFree(); }
					Spill(n);
					Sfx.Play(n < 3 ? "door_shut" : "slip", -2, at: 376);
					if (n == 4) Second();
				});
				if (_up.TryGetValue("shed", out var shed)) { var home = shed.Position; c.Over(0.98f, 0.4f, f => { if (IsInstanceValid(shed)) shed.Position = home + new Vector2(3 * MathF.Sin(f * 40) * (1 - f), 0); }, Ease.Even); }
				c.Go();
			},
			Says = n => n switch { 1 => T("Rang. One armful, to the shed."), 2 => T("Rang. Another armful."), 3 => T("Rang. The door of it won’t shut."), _ => T("There’s to be a second shed.") },
		};
		void Second() { var c = Aside(); Raise(c, 0.3f, ("shed2", "drops", () => { var s = YearsArt.Stand("shed", 196, Ground + 2, 124, 1, 2); _yard.AddChild(s); _yard.MoveChild(s, 0); return s; }), 0.34f); c.Go(); }
	}

	private YearsDeed Rice()
	{
		YearsGoer? he = null, she = null;
		void Out()
		{
			he = new YearsGoer("walker", YearsArt.Small("wc_newcomer", 78, Vector2.Zero, flip: true), Walk + 10, -30, 2.4f) { Feet = Door - 22, Row = 1 };
			she = new YearsGoer("walker", YearsArt.Small("wc_shopgirl", 74, Vector2.Zero, flip: true), Walk + 12, -30, 2.4f) { Feet = Door - 64, Row = 1 };
			Go(he, _near); Go(she, _near);
			he.Halt(7); she.Halt(7);
		}
		return new YearsDeed
		{
			Year = 1899, Title = T("Throw some rice"), Note = T("It’s the boy with the sack. He can’t look at anybody."), Most = 3, Reach = 90,
			At = () => she is { Gone: false } s && s.Middle > 60 ? new Vector2(s.Middle + 26, Walk - 92) : null,
			Begin = () => { if (_bits.GetParent() == null) { _all.AddChild(_bits); _all.MoveChild(_bits, _near.GetIndex() + 1); } Out(); Man(new Vector2(Door + 34, Walk + 4)); },
			Do = n =>
			{
				_manHop = 8; _manTip = -12;
				var to = she is { Gone: false } s && IsInstanceValid(s) ? s.Middle : 500;
				_bits.Throw(26, _manAt + new Vector2(-14, -52), new Vector2(to - 30, 120), 10);
				Sfx.Play("rattle", -4, 0.1f, 1.7f, 560);
				foreach (var g in new[] { he, she }) if (g != null && IsInstanceValid(g)) { g.Jump(7); g.Tip(6); g.Halt(3); }
				Everybody(5);
			},
			Says = n => n switch { 1 => T("Rice, a cup."), 2 => T("Rice, two cups."), _ => T("Rice, the bag.") },
		};
	}

	private YearsDeed Hat()
	{
		return new YearsDeed
		{
			Year = 1899, Title = T("Take your hat off"), Note = T("It’s for a horse. Nobody’s looking."), At = () => new Vector2(Door + 34, Walk - 84), Reach = 80,
			Begin = () => Man(new Vector2(Door + 34, Walk + 4)),
			Do = n => { _manTip = 20; foreach (var g in _go.Where(g => g.What is "walker" or "friend")) { g.Halt(2.6f); g.Tip(18); } foreach (var w in _queue.Concat(_bank)) w.Bow = 18; },
			Says = n => T("The horse. A minute, by the clock."),
		};
	}

	// ---------- the motor ----------

	private YearsDeed Horn(bool own)
	{
		const int most = 4;
		return new YearsDeed
		{
			Year = 1902, Title = T("Sound the horn"), Note = own ? T("There’s a man to walk in front of it. It’s the law.") : T("It’s somebody’s. It has stopped outside."), Most = most, Reach = 80,
			At = () => _motor is { Gone: false } m && m.Middle < 1230 ? new Vector2(m.Middle, Kerb - 92) : null,
			Begin = () =>
			{
				_motor = new YearsGoer("motor", YearsArt.Pic("motor", 0, 0, 112, 1, 2, 0.8f, flip: true), Kerb + 6, 46, 0.8f) { Feet = 330, StopAt = 560, Stops = 9999 };
				_flag = new YearsGoer("friend", YearsArt.Pic("flagman", 0, 0, 46, 1, 2, 0.6f, flip: true), Kerb + 4, 46, 2.4f) { Feet = 446, StopAt = 700, Stops = 9999 };
				Go(_motor, _road); Go(_flag, _road);
				Sfx.Play("motor", -6, at: 400);
			},
			Do = n =>
			{
				Sfx.Play("horn", 0, 0.05f, 1, 600);
				_birds.Scatter(); Everybody(8);
				_flag?.Jump(20);
				if (n < most) return;
				_motor?.Halt(0); _flag?.Halt(0);
				_motor?.Hurry(1.5f); _flag?.Hurry(3.2f);
				Sfx.After(0.3f, "motor", -4, 800);
			},
			Says = n => own ? n < most ? T("The motor: four miles an hour, behind a man.") : T("The motor: as far as the corner. He was there first.")
				: n < most ? T("Somebody’s motor. Tried the horn.") : T("Somebody’s motor. He came out to see who it was."),
		};
	}
}

/// <summary>What has filled up the way to the door.</summary>
public sealed partial class YearsHeap : Prop
{
	private float _high = 1;
	/// <summary>1 is up to the lamp, and 0 is a clean step.</summary>
	public float High { get => _high; set { _high = value; QueueRedraw(); } }
	public override void _Draw()
	{
		if (_high < 0.02f) return;
		var top = Mathf.Lerp(312, 196, _high);
		var p = new List<Vector2>();
		// (it's between two walls of it, that lean)
		float L(float y) => Mathf.Lerp(598, 582, (316 - y) / 120); float R(float y) => Mathf.Lerp(650, 672, (316 - y) / 120);
		var l = L(top) - 3; var r = R(top) + 3;
		for (var i = 0; i <= 12; i++) { var f = i / 12f; p.Add(new Vector2(Mathf.Lerp(l, r, f), top - 11 * MathF.Sin(f * MathF.PI) - 3 * MathF.Sin(f * 9 + _high * 8))); }
		var edge = p.ToArray();
		p.Add(new Vector2(R(316) + 3, 316)); p.Add(new Vector2(L(316) - 3, 316));
		DrawColoredPolygon(p.ToArray(), Print.Paper);
		DrawPolyline(edge, Print.Ink, 2.2f, true);
		for (var y = top + 14; y < 312; y += 12) DrawPolyline(new[] { new Vector2(L(y) + 8 + y * 3 % 11, y), new Vector2(L(y) + 24, y - 3), new Vector2(R(y) - 14 - y * 5 % 13, y) }, new Color(Print.Ink, 0.7f), 1.3f, true);
	}
}

/// <summary>A noise that hasn't been heard before.</summary>
public sealed partial class YearsRing : Prop
{
	private double _t = 9;
	public void Go() => _t = 0;
	public override void _Process(double delta) { _t += delta; QueueRedraw(); }
	public override void _Draw()
	{
		var on = _t < 1.6;
		var k = on ? 2 * MathF.Sin((float)_t * 60) : 0;
		// two bells, and a horn
		var o = new Vector2(k, 0);
		DrawRect(new Rect2(o + new Vector2(-10, -13), new Vector2(20, 28)), Print.Paper); DrawRect(new Rect2(o + new Vector2(-9, -12), new Vector2(18, 26)), Print.Ink);
		foreach (var x in new[] { -4.4f, 4.4f }) { DrawCircle(o + new Vector2(x, -14), 5, Print.Ink); DrawCircle(o + new Vector2(x, -14), 3, Kit.White); }
		DrawCircle(o + new Vector2(0, 2), 4, Kit.White); DrawCircle(o + new Vector2(0, 2), 2, Print.Ink);
		if (!on) return;
		for (var i = 0; i < 3; i++)
		{
			var r = 20 + i * 9 + (float)(_t * 30 % 9);
			DrawArc(new Vector2(0, -6), r, -0.5f, 0.5f, 10, Print.Paper, 5, true); DrawArc(new Vector2(0, -6), r, MathF.PI - 0.5f, MathF.PI + 0.5f, 10, Print.Paper, 5, true);
			DrawArc(new Vector2(0, -6), r, -0.5f, 0.5f, 10, Print.Ink, 2.4f, true); DrawArc(new Vector2(0, -6), r, MathF.PI - 0.5f, MathF.PI + 0.5f, 10, Print.Ink, 2.4f, true);
		}
	}
}

/// <summary>One that came back; or an armful of them.</summary>
public sealed partial class YearsEnvelope : Prop
{
	public int Many { get; init; } = 1;
	public override void _Draw()
	{
		for (var i = 0; i < Many; i++)
		{
			var r = new Rect2(-9 + i % 2 * 3, -6 - i * 7, 18, 12);
			DrawRect(r, Print.Ink); DrawRect(r.Grow(-1.4f), Kit.White);
			DrawPolyline(new[] { r.Position + new Vector2(1, 1), r.GetCenter() + new Vector2(0, 1), new Vector2(r.End.X - 1, r.Position.Y + 1) }, Print.Ink, 1.2f);
		}
	}
}

/// <summary>A few words on a slip, and whose they are.</summary>
public partial class YearsSays : Control
{
	private readonly Vector2 _from;
	private readonly float _w;
	public YearsSays(string text, Vector2 from)
	{
		_from = from;
		MouseFilter = MouseFilterEnum.Ignore;
		_w = Print.Fell.GetStringSize(text, HorizontalAlignment.Left, -1, 23).X + 34;
		Size = new Vector2(_w, 44);
		PivotOffset = new Vector2(_w / 2, 44);
		AddChild(Kit.At(Kit.Roman(text, 23, HorizontalAlignment.Center, wrap: false), 0, 6, _w, 32));
	}
	public override void _Draw()
	{
		var tip = _from - Position;
		var x = Math.Clamp(tip.X, 24, _w - 24);
		DrawRect(new Rect2(3, 4, _w, 44), new Color(Print.Ink, 0.2f));
		DrawRect(new Rect2(0, 0, _w, 44), Print.Ink); DrawRect(new Rect2(2.5f, 2.5f, _w - 5, 39), Kit.White);
		if (tip.Y < 52) return;
		var end = new Vector2(x, 43).MoveToward(tip, 30);
		DrawColoredPolygon(new[] { new Vector2(x - 8, 41), new Vector2(x + 8, 41), end }, Kit.White);
		DrawPolyline(new[] { new Vector2(x - 9, 42), end, new Vector2(x + 9, 42) }, Print.Ink, 2.5f, true);
	}
}

/// <summary>
/// The card that says what there is to do, at the foot of the page, and the mark over it in the street. Either will do, or its number: and whatever
/// else is going on goes on.
/// </summary>
public partial class YearsHand : Control
{
	private readonly YearMain _main;
	private readonly YearsStreet _street;
	private readonly Action<YearsDeed> _told;
	private readonly Mark _mark = new() { Visible = false };
	private Button? _card;
	private YearsDeed? _deed;
	private const float High = 54, Wide = 560;

	public YearsHand(YearMain main, YearsStreet street, Action<YearsDeed> told)
	{
		(_main, _street, _told) = (main, street, told);
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		LargePrint.NoFit(this);
		AddChild(_mark);
	}

	public Button? Card => _card;

	public void Offer(YearsDeed? deed)
	{
		if (_card != null) { RemoveChild(_card); _card.QueueFree(); _card = null; }
		_deed = deed;
		_mark.Visible = false;
		_street.Leave();
		if (deed == null) return;
		deed.Begin?.Invoke();
		var b = _card = Kit.Lever("", Wide, High, () => Do(), sound: null);
		b.AddThemeStyleboxOverride("normal", Print.Box(Print.Paper, Print.Ink, 2, 0));
		b.AddThemeStyleboxOverride("hover", Print.Box(Kit.White, Print.Ink, 4, 0));
		b.SetMeta("card", deed.Title + " | " + deed.Note);
		b.AddChild(new Slug { Position = new Vector2(12, 14) });
		var title = Kit.Wood(deed.Title, 19, wrap: false); title.MouseFilter = MouseFilterEnum.Ignore;
		var note = Kit.Italic(deed.Note, 18, wrap: false); note.MouseFilter = MouseFilterEnum.Ignore;
		var px = LargePrint.Size(18);
		while (px > 14 && Print.FellIt.GetStringSize(deed.Note, HorizontalAlignment.Left, -1, px).X > Wide - 62) px--;
		note.AddThemeFontSizeOverride("font_size", px);
		b.AddChild(Kit.At(title, 50, 2, Wide - 62, 26)); b.AddChild(Kit.At(note, 50, 26, Wide - 62, 24));
		AddChild(Kit.At(b, 24, 734, Wide, High));
		if (Motion.Now == Motion.Level.None) return;
		var home = b.Position;
		b.Position = home + new Vector2(0, 80);
		var c = Cues.On(this); c.Idle = true;
		c.Sound(0, "deal", at: 200).Over(0, 0.18f, f => { if (IsInstanceValid(b)) b.Position = home + new Vector2(0, 80 * (1 - f)); }).Go();
	}

	private bool Do()
	{
		if (_deed is not { } d || d.Done >= d.Most || _card == null) return false;
		d.Do(++d.Done);
		_told(d);
		if (d.Done < d.Most) { if (Motion.Now != Motion.Level.None) { var b = _card; var c = Cues.On(this); c.Idle = true; c.Over(0, 0.12f, f => { if (IsInstanceValid(b)) b.Position = new Vector2(24, 734 + 4 * MathF.Sin(f * MathF.PI)); }, Ease.Even).Go(); } return true; }
		// that's all there is of it
		var card = _card; _card = null; _mark.Visible = false;
		var had = card.HasFocus();
		card.FocusMode = FocusModeEnum.None; card.MouseFilter = MouseFilterEnum.Ignore; card.RemoveMeta("card");
		if (Motion.Now == Motion.Level.None) card.QueueFree();
		else { var c = Cues.On(this); c.Idle = true; c.Over(0.1f, 0.2f, f => { if (IsInstanceValid(card)) card.Position = new Vector2(24, 734 + 80 * f); }, Ease.In).At(0.32f, card.QueueFree).Go(); }
		if (had) Finished?.Invoke();
		return true;
	}
	/// <summary>There's no more of it to do, and the keyboard was on it.</summary>
	public event Action? Finished;

	/// <summary>It's got at before the prompter is: a hand put to this isn't a hand put up to have done with the rest.</summary>
	public override void _Input(InputEvent e)
	{
		if (_card == null || _main.HasCard) return;
		switch (e)
		{
			case InputEventKey { Pressed: true } k when k.Keycode is Key.Key1 or Key.Kp1 || _card.HasFocus() && k.Keycode is Key.Enter or Key.KpEnter or Key.Space && _card.HasFocus():
				if (!k.Echo) Do();
				GetViewport().SetInputAsHandled();
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
				var at = GetViewport().GetMousePosition();
				if (!_card.GetGlobalRect().HasPoint(at) && !(Target is { } t && at.DistanceTo(t + new Vector2(0, 40)) < _deed!.Reach)) break;
				Do();
				GetViewport().SetInputAsHandled();
				break;
		}
	}

	private Vector2? Target => _deed?.At() is { } a ? a + _street.Position : null;

	public override void _Process(double delta)
	{
		if (_card == null) return;
		_mark.Visible = Target != null;
		if (Target is { } t) { _mark.Position = t + new Vector2(0, Motion.Now == Motion.Level.All ? 3 * MathF.Sin(Time.GetTicksMsec() / 170f) : 0); }
	}

	/// <summary>Its number.</summary>
	private sealed partial class Slug : Prop
	{
		public override void _Draw() { DrawRect(new Rect2(0, 0, 26, 26), Print.Ink); DrawString(Print.Rye, new Vector2(0, 19.5f), "1", HorizontalAlignment.Center, 26, 17, Print.Paper); }
	}

	/// <summary>The same, over the thing itself, with a point to it.</summary>
	private sealed partial class Mark : Prop
	{
		public override void _Draw()
		{
			DrawColoredPolygon(new[] { new Vector2(-16, -30), new Vector2(16, -30), new Vector2(16, 0), new Vector2(8, 0), new Vector2(0, 11), new Vector2(-8, 0), new Vector2(-16, 0) }, Print.Paper);
			DrawColoredPolygon(new[] { new Vector2(-13, -27), new Vector2(13, -27), new Vector2(13, -3), new Vector2(7, -3), new Vector2(0, 6), new Vector2(-7, -3), new Vector2(-13, -3) }, Print.Ink);
			DrawString(Print.Rye, new Vector2(-13, -9), "1", HorizontalAlignment.Center, 26, 17, Print.Paper);
		}
	}
}
