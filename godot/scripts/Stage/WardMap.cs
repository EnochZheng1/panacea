using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The ward, as far as a barrow will go, and everything that goes about in it by itself: the rivers and what's on them, the elevated, the
/// smoke, and people too small to know. From the shop to every door that it sends to there's a line, as thick as what goes along it, and a
/// boy who's always somewhere on it. What the hand does is done here by the boy (<see cref="Carry"/>, <see cref="Refuse"/>,
/// <see cref="Stop"/>, <see cref="Out"/>); after dark there are lamps, and on the last night of the year there's only a lantern.
/// </summary>
public partial class WardMap : Control
{
	public const float Wide = 792, High = 718;
	private readonly Game _g;
	private readonly bool _night;
	private readonly Control _in = new() { Size = new Vector2(Wide, High), MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _walk = Layer(), _tokens = Layer(), _over = Layer();
	private readonly Lines _lines; private readonly About _about; private readonly Doorsteps _steps; private readonly Chalk _chalk;
	private readonly TextureRect _ferry, _schooner, _steamer, _train, _lit;
	private readonly ColorRect _dark;
	private readonly Dictionary<string, Haul> _hauls = new();
	private readonly Dictionary<string, Rect2> _at = new();
	private float _t, _lantern;
	private Vector2 _held;

	/// <summary>How dark it is out, by the month.</summary>
	public float Dark { get; }

	private static Control Layer() => new() { Size = new Vector2(Wide, High), MouseFilter = MouseFilterEnum.Ignore };

	/// <param name="night">The last night of the year.</param>
	public WardMap(Game g, bool night = false)
	{
		_g = g; _night = night;
		ClipContents = true; MouseFilter = MouseFilterEnum.Ignore;
		var month = (g.S.Month - 1) % 12 + 1;
		// (it's the end of the day's trade, and the end of the two months)
		Dark = night ? 1 : month switch { 11 or 12 or 1 => 0.62f, 2 => 0.42f, 10 => 0.3f, 9 or 3 => 0.16f, _ => 0 };
		AddChild(_in);
		var water = Cutout.Sheet("ward_water", 0, 0, Wide, High);
		water.Tell("paper", Kit.White); water.Tell("going", Motion.Boils ? 1f : 0f);
		_in.AddChild(water);
		TextureRect Plain(string art) => new() { Texture = Cutout.Art(art), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new Vector2(Wide, High), TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore };
		_in.AddChild(_schooner = Cutout.Pic("boat_schooner", 0, 0, 44, 0.86f, 1.5f, 0.6f));
		_in.AddChild(_ferry = Cutout.Pic("boat_ferry", 0, 0, 50, 0.86f, 1.5f, 0.6f));
		_in.AddChild(Plain("ward_land"));
		_in.AddChild(_steamer = Cutout.Pic("boat_steamer", 0, 0, 98, 0.86f, 1.5f, 0.6f));
		_in.AddChild(_about = new About(this));
		_in.AddChild(_lines = new Lines(this));
		_in.AddChild(_train = Cutout.Pic("ward_train", 0, 0, 84, 0.86f, 1.5f, 0.6f));
		if (month is 12 or 1 or 2 && Motion.Boils)
		{
			var snow = Cutout.Sheet("weather", 0, 0, Wide, High);
			snow.Tell("kind", 1); snow.Tell("much", night ? 0.1f : 0.16f); snow.Tell("wind", 0.25f); snow.Tell("ink", new Color("8f8a84"));
			_in.AddChild(snow);
		}
		_in.AddChild(_dark = Cutout.Sheet("ward_night", 0, 0, Wide, High));
		_dark.Tell("dark", Dark); _dark.Tell("flicker", Motion.Boils ? 1f : 0f);
		_in.AddChild(_lit = Plain("ward_lit"));
		// (which of them are lit is on the map; how brightly is by the dark)
		_lit.SelfModulate = new Color(1, 1, 1, night ? 0.9f : Dark > 0.3f ? 0.8f : 0);
		// (they've a lantern on the handle)
		_in.AddChild(_walk);
		_in.AddChild(_chalk = new Chalk(this));
		_in.AddChild(_steps = new Doorsteps(this));
		_in.AddChild(new River(night));
		_in.AddChild(_tokens);
		_in.AddChild(_over);
		Lay();
		foreach (var h in _hauls.Values.Where(h => h.Served)) h.Drawn = 1;
		// the first of them has just gone out; the rest are wherever they'd be
		var n = 0;
		foreach (var h in _hauls.Values.Where(h => h.Served)) { h.Along = h.Len * (0.15f + 0.37f * n % 1); h.Way = n % 2 == 0 ? 1 : -1; n++; }
		_lantern = 0;
		Boats(); Lamps(); Boys(0);
	}

	// ---------- where things are ----------

	/// <summary>Where a door is, on the page of the map.</summary>
	public static Vector2 At(DoorDef d) => new(d.X / 1000f * Wide, d.Y / 1000f * High);
	public static Vector2 Home => new(372, 343);
	/// <summary>A corner, by how many streets across it is and how many down; and anything between two.</summary>
	private static Vector2 P(float a, float b) => new((92 * a + 9 * b - 40) / 1000 * Wide, (84 * b - 9 * a + 40) / 1000 * High);
	private const float HomeA = 5, HomeB = 6;

	private static (float A, float B, bool Down) Street(DoorDef d)
	{
		// (P, the other way about)
		float u = d.X + 40, v = d.Y - 40, det = 92 * 84 + 81;
		var a = (84 * u - 9 * v) / det; var b = (9 * u + 92 * v) / det;
		return Math.Abs(a - MathF.Round(a)) <= Math.Abs(b - MathF.Round(b)) ? (MathF.Round(a), b, true) : (a, MathF.Round(b), false);
	}

	/// <summary>A line of the map, and whoever's on it.</summary>
	private sealed class Haul
	{
		public required DoorDef Door;
		public Vector2[] Way_ = Array.Empty<Vector2>();
		public float Len, Width, Drawn, Along, Wait;
		public int Way = 1;
		public bool Served, Spoiled, Acting, Full = true;
		public TextureRect? Boy;
		public string Pic = "";
		public Vector2 On(float along)
		{
			for (var i = 1; i < Way_.Length; i++)
			{
				var n = Way_[i - 1].DistanceTo(Way_[i]);
				if (along <= n || i == Way_.Length - 1) return Way_[i - 1].Lerp(Way_[i], n <= 0 ? 1 : Math.Clamp(along / n, 0, 1));
				along -= n;
			}
			return Way_.Length > 0 ? Way_[^1] : Home;
		}
		public Vector2[] To(float share)
		{
			var left = Len * Math.Clamp(share, 0, 1);
			var p = new List<Vector2> { Way_[0] };
			for (var i = 1; i < Way_.Length && left > 0; i++)
			{
				var n = Way_[i - 1].DistanceTo(Way_[i]);
				p.Add(Way_[i - 1].Lerp(Way_[i], Math.Min(1, left / Math.Max(0.01f, n))));
				left -= n;
			}
			return p.ToArray();
		}
	}

	private Haul Of(string door)
	{
		if (_hauls.TryGetValue(door, out var h)) return h;
		return _hauls[door] = new Haul { Door = _g.C.DoorBy[door] };
	}

	/// <summary>
	/// Rules the lines again. Those that leave by the one street go down it side by side, and each turns off where it has to without crossing
	/// another: so that what the shop sends that way altogether is as thick as all of them.
	/// </summary>
	private void Lay()
	{
		foreach (var d in _g.C.Doors)
		{
			var x = _g.D(d.Id);
			var on = _night ? x.Editions > 0 && x.Bottles > 0 : x.Remedy != null;
			if (!on && !_hauls.ContainsKey(d.Id)) continue;
			var h = Of(d.Id);
			h.Served = on; h.Spoiled = !_night && _g.Spoiled(d);
			if (on) h.Width = Math.Clamp(_night ? 2 + x.Bottles / 170f : 1.6f + x.Dozens * 0.42f, 2.4f, 8);
			else if (h.Width == 0) h.Width = 1.6f + Math.Max(3, d.Dozens) * 0.42f;
		}
		var legs = _hauls.Values.Select(h =>
		{
			var (a, b, down) = Street(h.Door);
			// the first leg is along one of the shop's own two streets, and the second is the door's
			var across = down && Math.Abs(a - HomeA) > 0.1f;
			var way = across ? (a > HomeA ? 0 : 1) : (b > HomeB ? 2 : 3);
			var corner = across ? P(a, HomeB) : down ? P(HomeA, b) : P(HomeA, b);
			var turn = across ? Math.Sign(b - HomeB) : down ? 0 : Math.Sign(a - HomeA);
			var far = across ? Math.Abs(a - HomeA) : Math.Abs(b - HomeB);
			return (H: h, Way: way, Corner: corner, End: P(a, b), Turn: turn, Far: far);
		}).ToList();
		foreach (var g in legs.GroupBy(l => l.Way))
		{
			var dir = g.Key switch { 0 => P(HomeA + 1, HomeB), 1 => P(HomeA - 1, HomeB), 2 => P(HomeA, HomeB + 1), _ => P(HomeA, HomeB - 1) } - P(HomeA, HomeB);
			dir = dir.Normalized();
			var side = dir.Orthogonal();
			// (which side of the street it turns off on: the nearest turning is on the outside)
			float Turns((Haul H, int Way, Vector2 Corner, Vector2 End, int Turn, float Far) l) => l.Turn == 0 ? 0 : Math.Sign((l.End - l.Corner).Dot(side)) / (0.1f + l.Far);
			var row = g.OrderBy(Turns).ToList();
			var at = -row.Sum(l => l.H.Width) / 2;
			foreach (var l in row)
			{
				var off = side * (at + l.H.Width / 2);
				at += l.H.Width;
				var h = l.H;
				h.Way_ = l.Turn == 0 ? new[] { P(HomeA, HomeB) + off, l.End + off } : new[] { P(HomeA, HomeB) + off, l.Corner + off, l.End };
				h.Len = 0;
				for (var i = 1; i < h.Way_.Length; i++) h.Len += h.Way_[i - 1].DistanceTo(h.Way_[i]);
			}
		}
		_lines.QueueRedraw();
	}

	// ---------- what the hand does ----------

	/// <summary>The boy takes a crate there, and the line's drawn behind him. What's returned is when he has put it down.</summary>
	public float Carry(Cues c, string door)
	{
		Lay();
		_steps.QueueRedraw();
		var h = Of(door);
		if (Motion.Now == Motion.Level.None) { h.Drawn = 1; h.Along = h.Len; h.Way = -1; _lines.QueueRedraw(); Boys(0); return 0; }
		var from = h.Drawn;
		h.Acting = true; h.Full = true; h.Way = 1; h.Along = 0;
		c.Sound(0, "barrow", 3, at: 22 + At(h.Door).X);
		c.Over(0, 0.4f, f => { h.Along = h.Len * f; h.Drawn = Math.Max(from, f); _lines.QueueRedraw(); Boys(0); }, Ease.Both);
		c.At(0.4f, () => { h.Acting = false; h.Drawn = 1; h.Along = h.Len; h.Way = -1; h.Wait = 0.7f; h.Full = false; });
		c.Sound(0.38f, "token", at: 22 + At(h.Door).X);
		Knock(c, 0.38f, door);
		return 0.4f;
	}

	/// <summary>They won't have it: he's as far as the corner, and back, with the crate still on.</summary>
	public void Refuse(Cues c, string door)
	{
		// (he may never have been that way before)
		var h = Of(door);
		Lay();
		if (Motion.Now == Motion.Level.None || h.Acting) return;
		var was = h.Along; var on = h.Served;
		h.Acting = true; h.Full = true; h.Way = 1;
		c.Sound(0, "barrow", 2, at: 22 + At(h.Door).X);
		c.Over(0, 0.3f, f => { h.Along = h.Len * 0.86f * f; h.Way = 1; Boys(0); }, Ease.Out);
		Knock(c, 0.3f, door);
		c.Over(0.42f, 0.42f, f => { h.Along = h.Len * 0.86f * (1 - f); h.Way = -1; Boys(0); }, Ease.Both);
		c.At(0.84f, () => { h.Acting = false; h.Along = on ? was : 0; Boys(0); });
	}

	/// <summary>Nothing goes there any more: the line's taken up behind him.</summary>
	public void Stop(Cues c, string door)
	{
		var h = Of(door);
		Lay();
		_steps.QueueRedraw();
		if (Motion.Now == Motion.Level.None) { h.Drawn = 0; _lines.QueueRedraw(); Boys(0); return; }
		h.Acting = true; h.Full = false; h.Way = -1;
		c.Sound(0, "barrow", 0, at: 22 + At(h.Door).X);
		c.Over(0, 0.32f, f => { h.Drawn = 1 - f; h.Along = h.Len * (1 - f); _lines.QueueRedraw(); Boys(0); }, Ease.Both);
		c.At(0.32f, () => { h.Acting = false; h.Drawn = 0; h.Along = 0; Boys(0); });
	}

	/// <summary>Every one of them at once.</summary>
	public float Out(Cues c)
	{
		var all = _hauls.Values.Where(h => h.Served).ToList();
		if (all.Count == 0 || Motion.Now == Motion.Level.None) return 0;
		foreach (var h in all) { h.Acting = true; h.Full = true; h.Way = 1; }
		c.Sound(0, "barrow", 6, at: 400);
		c.Over(0, 0.42f, f => { foreach (var h in all) h.Along = h.Len * f; Boys(0); }, Ease.In);
		return 0.38f;
	}

	/// <summary>A knock on a ticket: it jumps.</summary>
	private void Knock(Cues c, float t, string door)
	{
		if (Token(door) is not { } b) return;
		b.PivotOffset = b.Size / 2;
		c.Over(t, 0.16f, f => { if (IsInstanceValid(b)) b.Scale = Vector2.One * (1 + 0.07f * MathF.Sin(f * MathF.PI)); }, Ease.Even);
	}

	private Button? Token(string door) => _tokens.GetChildren().OfType<Button>().LastOrDefault(b => !b.IsQueuedForDeletion() && b.HasMeta("door") && b.GetMeta("door").AsString() == door);

	/// <summary>Down into the street where a door is: how near, from 0 to 1.</summary>
	public void Near(string door, float f)
	{
		var at = door.Length == 0 ? Home : At(_g.C.DoorBy[door]);
		var k = 1 + 2.2f * f;
		// (it comes to the middle of the map as it comes nearer)
		var mid = at.Lerp(new Vector2(Wide / 2, High / 2), f * 0.6f);
		_in.Scale = new Vector2(k, k);
		_in.Position = mid - at * k;
	}

	// ---------- the last night of the year ----------

	/// <summary>The dead, chalked under a door; how many strokes of them are there. Two to each.</summary>
	public void Mark(string door, int strokes) => _chalk.Set(door, strokes);
	/// <summary>Doors with no lamp in them any more.</summary>
	public HashSet<string> Unlit { get; } = new();
	/// <summary>Where the lantern is.</summary>
	public Vector2 Lantern { get => _held; set { _held = value; _lantern = 1; Lamps(); _over.QueueRedraw(); } }

	public void Lamps()
	{
		var l = new Vector4[11];
		if (Dark > 0.05f)
		{
			var n = 0;
			l[n++] = new Vector4(Home.X, Home.Y, _night ? 90 : 150, _night ? 0.5f : 0.9f);
			foreach (var d in _g.C.Doors)
			{
				var x = _g.D(d.Id);
				if (n > 9 || x.Shut || Unlit.Contains(d.Id) || !(_night || x.Open)) continue;
				var at = At(d);
				l[n++] = new Vector4(at.X, at.Y + 6, _night ? 84 : 128, _night ? 0.55f : 0.85f);
			}
			if (_lantern > 0) l[10] = new Vector4(_held.X, _held.Y, 176, 1);
		}
		_dark.Tell("lamps", l);
	}

	// ---------- what goes on by itself ----------

	public override void _Process(double delta)
	{
		if (!Motion.Boils || Cues.Held) return;
		var dt = (float)Math.Min(delta, 0.1);
		_t += dt;
		Boats();
		Boys(dt);
	}

	/// <summary>Everything on rails and on the water is where the time says that it is.</summary>
	private void Boats()
	{
		static float Bob(float t, float k) => 1.3f * MathF.Sin(t * 1.7f + k);
		// the ferry: over in eleven seconds, and it lies there three
		var f = (_t + 4) % 28;
		var over = f < 11 ? Cues.Eased(f / 11, Ease.Both) : f < 14 ? 1 : f < 25 ? 1 - Cues.Eased((f - 14) / 11, Ease.Both) : 0;
		_ferry.Position = new Vector2(700, 494).Lerp(new Vector2(800, 552), over) + new Vector2(0, Bob(_t, 0));
		_ferry.FlipH = f is > 12.5f and < 26.5f;
		// the schooner goes down the river, and by and by there's another
		var s = (_t + 14) % 52 / 46;
		_schooner.Position = new Vector2(808 - 520 * s, 628 + 32 * s) + new Vector2(0, Bob(_t, 2));
		_schooner.FlipH = false; _schooner.RotationDegrees = 2.2f * MathF.Sin(_t * 0.9f); _schooner.Visible = s < 1;
		_steamer.Position = new Vector2(26, 654) + new Vector2(0, Bob(_t, 4));
		// a train each quarter of a minute, one up and the next one down
		var e = _t % 34; var up = e < 17; var g = (up ? e : e - 17) / 11;
		_train.Visible = g < 1;
		var on = P(1.35f, 2).Lerp(P(12, 2), up ? g * 1.16f - 0.08f : 1.08f - g * 1.16f);
		_train.Position = on - new Vector2(42, 19); _train.FlipH = !up; _train.RotationDegrees = -5.1f;
	}

	/// <summary>The boys, each on his line: out with it, and back for the next, all day.</summary>
	private void Boys(float dt)
	{
		var horse = _g.S.Bought.Contains("horse");
		foreach (var h in _hauls.Values)
		{
			if (!h.Served && !h.Acting) { if (h.Boy != null) h.Boy.Visible = false; continue; }
			if (_night) continue;
			if (!h.Acting && dt > 0)
			{
				if (h.Wait > 0) h.Wait -= dt;
				else
				{
					h.Along += h.Way * dt * (horse ? 46 : h.Way > 0 ? 30 : 40);
					if (h.Along >= h.Len) { h.Along = h.Len; h.Way = -1; h.Wait = 1.6f; h.Full = h.Spoiled; }
					else if (h.Along <= 0) { h.Along = 0; h.Way = 1; h.Wait = 1.1f; h.Full = true; }
				}
			}
			else if (!h.Acting && h.Wait <= 0) h.Full = h.Way > 0 || h.Spoiled;
			if (h.Boy == null) { h.Boy = Cutout.Pic("barrow_full_a", 0, 0, 46, 1, 2, 0.5f); _walk.AddChild(h.Boy); }
			var fast = h.Acting ? 16 : 7;
			var step = (h.Wait > 0 && !h.Acting) || !Motion.Boils ? 0 : (int)(_t * fast + h.Door.X) % 2;
			var pic = $"{(horse ? "wagon" : "barrow")}_{(h.Full ? "full" : "bare")}_{(step == 0 ? "a" : "b")}";
			if (pic != h.Pic) { h.Pic = pic; h.Boy.Texture = Cutout.Art(pic); h.Boy.Size = horse ? new Vector2(66, 31) : new Vector2(46, 34.5f); }
			var at = h.On(h.Along); var ahead = h.On(h.Along + h.Way * 4f);
			var dx = ahead.X - at.X;
			if (Math.Abs(dx) > 1.2f) h.Boy.FlipH = dx < 0;
			// (they walk on the line, and not under it)
			h.Boy.Position = at - new Vector2(h.Boy.Size.X / 2, h.Boy.Size.Y - 2 + (step == 1 ? 1.4f : 0));
			// at the two ends he's indoors
			h.Boy.Visible = h.Along > 26 && h.Along < h.Len - 8 || h.Acting;
		}
	}

	// ---------- the tickets ----------

	/// <summary>Takes the tickets up, to put them down again: nothing else on the map is disturbed.</summary>
	public void Clear() { Kit.Clear(_tokens); _at.Clear(); _steps.QueueRedraw(); }

	/// <summary>A door on the map: its name, and what goes there.</summary>
	public Button Token(string name, string note, Vector2 at, bool black, bool chosen, string? cut, Action pressed, string door = "")
	{
		var large = LargePrint.Level > 0;
		// (as wide as its name)
		var size = new Vector2(Math.Clamp(Math.Max(cut == null ? 0 : Print.FellIt.GetStringSize(note, HorizontalAlignment.Left, -1, LargePrint.Size(15)).X + 48, Print.Rye.GetStringSize(name, HorizontalAlignment.Left, -1, 15).X + (cut != null ? 56 : 26)), large ? 200 : 172, 268), large ? 66 : 60);
		var b = new Button { FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand, ClipContents = true, CustomMinimumSize = size, Size = size };
		b.Position = new Vector2(Math.Clamp(at.X - size.X / 2, 4, Wide - size.X - 4), Math.Clamp(at.Y - size.Y / 2, 4, High - size.Y - 4));
		b.SetMeta("card", name + " | " + note);
		b.SetMeta("door", door);
		_at[door] = new Rect2(b.Position, size);
		var fill = black ? Print.Ink : Print.Paper;
		var ink = black ? Print.Paper : Print.Ink;
		b.AddThemeStyleboxOverride("normal", Print.Box(fill, Print.Ink, chosen ? 6 : 2, 0));
		b.AddThemeStyleboxOverride("hover", Print.Box(black ? new Color("3a3434") : Kit.White, Print.Ink, 5, 0));
		b.AddThemeStyleboxOverride("pressed", Print.Box(fill, Print.Ink, 6, 0));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Ink, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
		b.AddThemeStyleboxOverride("focus", ring);
		b.MouseEntered += () => Sfx.Play("tick", 0, 0.15f);
		b.Pressed += pressed;
		var row = Kit.Row(6);
		row.SetAnchorsPreset(LayoutPreset.FullRect);
		row.OffsetLeft = 9; row.OffsetRight = -7; row.OffsetTop = 5; row.OffsetBottom = -5;
		if (cut != null)
		{
			var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
			card.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 0, 2));
			var pic = Kit.Picture(cut, 40);
			pic.CustomMinimumSize = new Vector2(20, 0);
			card.AddChild(pic);
			row.AddChild(card);
		}
		var v = Kit.Column(0);
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.Alignment = BoxContainer.AlignmentMode.Center;
		v.AddChild(Kit.Wood(name, 15, color: ink, wrap: false));
		v.AddChild(Kit.Italic(note, 15, color: ink, wrap: false));
		row.AddChild(v);
		b.AddChild(row);
		_tokens.AddChild(b);
		return b;
	}

	public static string Cut(string remedy) => remedy switch { "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", "powder" => "wc_powders", _ => "wc_bottle_panacea" };

	// ---------- what's drawn as it's wanted ----------

	/// <summary>Where it goes: the more it carries, the blacker the line. What will be sent back goes by a broken one.</summary>
	private sealed partial class Lines : Prop
	{
		private readonly WardMap _m;
		public Lines(WardMap m) => _m = m;
		public override void _Draw()
		{
			var all = _m._hauls.Values.Where(h => h.Drawn > 0.01f && h.Way_.Length > 1).ToList();
			// a rim of bare paper, so that it's clear of the houses
			foreach (var h in all) { var p = h.To(h.Drawn); if (p.Length > 1) { DrawPolyline(p, Kit.White, h.Width + 5, true); foreach (var q in p) DrawCircle(q, (h.Width + 5) / 2, Kit.White); } }
			foreach (var h in all)
			{
				var p = h.To(h.Drawn);
				if (p.Length < 2) continue;
				if (h.Spoiled || _m._night && _m._g.D(h.Door.Id).Remedy == null) { for (var i = 1; i < p.Length; i++) DrawDashedLine(p[i - 1], p[i], Print.Ink, Math.Max(3, h.Width - 1), 9); continue; }
				DrawPolyline(p, Print.Ink, h.Width, true);
				for (var i = 1; i < p.Length - 1; i++) DrawCircle(p[i], h.Width / 2, Print.Ink);
			}
		}
	}

	/// <summary>Smoke, and people about their own business.</summary>
	private sealed partial class About : Prop
	{
		private readonly WardMap _m;
		private readonly (float A, float B, bool Down, float Long, float Pace, float From, int Kind)[] _who;
		private readonly (Vector2 At, float Size, float From)[] _chimneys;
		private double _step;
		public About(WardMap m)
		{
			_m = m;
			var r = new Random(7);
			_who = Enumerable.Range(0, 46).Select(i =>
			{
				var down = r.Next(2) == 0;
				return (down ? r.Next(2, 10) : 1.6f + 4 * (float)r.NextDouble(), down ? 1.4f + 4 * (float)r.NextDouble() : r.Next(1, 9), down, 1.6f + 2.6f * (float)r.NextDouble(), (5 + 9 * (float)r.NextDouble()) * (r.Next(2) == 0 ? 1 : -1), 100 * (float)r.NextDouble(), r.Next(5));
			}).ToArray();
			_chimneys = Enumerable.Range(0, 14).Select(i => (P(1.4f + i * 0.73f % 8.2f, 0.8f + i * 2.37f % 8.4f), i % 5 == 0 ? 1.7f : 1, (float)r.NextDouble() * 9)).ToArray();
		}
		public override void _Process(double delta)
		{
			if (!Motion.Boils || Cues.Held) return;
			_step += delta;
			if (_step < 1 / 8.0) return;
			_step = 0;
			QueueRedraw();
		}
		public override void _Draw()
		{
			var t = _m._t;
			var ink = new Color(Print.Ink, 0.7f);
			foreach (var (a, b, down, far, pace, from, kind) in _who)
			{
				// up the street, and down it again: nobody here goes far
				var s = (t * Math.Abs(pace) / 74 + from) % (far * 2);
				var back = s > far;
				if (back) s = far * 2 - s;
				var at = down ? P(a, b + s) : P(a + s, b);
				at += down ? new Vector2(kind % 2 == 0 ? 3 : -3, 0) : new Vector2(0, kind % 2 == 0 ? 3 : -1);
				var hop = (int)(t * 8 + from) % 2;
				if (kind == 4)
				{
					// a cart
					var way = down ? 1 : back ? -1 : 1;
					DrawRect(new Rect2(at.X - 5, at.Y - 7, 8, 4.4f), ink); DrawCircle(at + new Vector2(-1, -1.6f), 2.2f, ink); DrawRect(new Rect2(at.X + (way > 0 ? 4 : -11), at.Y - 5.4f, 6, 3), ink); DrawRect(new Rect2(at.X + (way > 0 ? 9 : -12.5f), at.Y - 7.6f, 2.2f, 3), ink);
					DrawLine(at + new Vector2(way * 5.5f, -3), at + new Vector2(way * (5.5f + hop), 0.6f), ink, 1); DrawLine(at + new Vector2(way * 9, -3), at + new Vector2(way * (9 - hop), 0.6f), ink, 1);
					continue;
				}
				DrawColoredPolygon(kind == 1 ? new[] { at + new Vector2(-1.2f, -6.4f), at + new Vector2(1.2f, -6.4f), at + new Vector2(2.6f, 0), at + new Vector2(-2.6f, 0) } : new[] { at + new Vector2(-1.5f, -6.4f), at + new Vector2(1.5f, -6.4f), at + new Vector2(1.2f + hop * 0.7f, 0), at + new Vector2(-1.2f - hop * 0.7f, 0) }, ink);
				DrawCircle(at + new Vector2(0, -7.6f - hop * 0.5f), 1.6f, ink);
			}
			for (var i = 0; i < _chimneys.Length; i++)
			{
				var (at, size, from) = _chimneys[i];
				for (var k = 0; k < 4; k++)
				{
					var age = ((t * 0.34f + from + k * 0.25f) % 1 + 1) % 1;
					var q = at + new Vector2(age * 26 * size + 3 * MathF.Sin(age * 7 + from), -age * 23 * size);
					var r = (1.6f + age * 4.4f) * size;
					if (age > 0.86f) r *= (1 - age) / 0.14f;
					DrawCircle(q, r + 0.9f, new Color(Print.Ink, 0.42f)); DrawCircle(q, Math.Max(0, r), Kit.White);
				}
			}
			// the boat's own, at Castle Garden
			for (var k = 0; k < 6; k++)
			{
				var age = (t * 0.22f + k / 6f) % 1;
				var q = new Vector2(75 + age * 40, 658 - age * 34 + 2 * MathF.Sin(age * 8 + k)); var r = 2.4f + age * 8;
				DrawCircle(q, r + 1, new Color(Print.Ink, 0.5f)); DrawCircle(q, r, Kit.White);
			}
		}
	}

	/// <summary>Who's waiting at a door for it: one for each dozen that goes there. And the lamp over it, after dark.</summary>
	private sealed partial class Doorsteps : Prop
	{
		private readonly WardMap _m;
		private double _step;
		public Doorsteps(WardMap m) => _m = m;
		public override void _Process(double delta)
		{
			if (!Motion.Boils || Cues.Held || _m._night) return;
			_step += delta;
			if (_step < 1 / 5.0) return;
			_step = 0;
			QueueRedraw();
		}
		public override void _Draw()
		{
			if (_m._night) return;
			foreach (var (door, r) in _m._at)
			{
				if (_m.Dark > 0.25f)
				{
					// a lamp on a bracket, at the end of the board
					var at = new Vector2(r.End.X - 14, r.Position.Y);
					DrawLine(at, at - new Vector2(0, 9), Print.Ink, 2.4f);
					DrawColoredPolygon(new[] { at + new Vector2(-4, -9), at + new Vector2(4, -9), at + new Vector2(6, -20), at + new Vector2(-6, -20) }, Print.Ink);
					DrawColoredPolygon(new[] { at + new Vector2(-2.4f, -10.5f), at + new Vector2(2.4f, -10.5f), at + new Vector2(4, -18.5f), at + new Vector2(-4, -18.5f) }, Kit.White);
					DrawColoredPolygon(new[] { at + new Vector2(-7, -20), at + new Vector2(7, -20), at + new Vector2(0, -25) }, Print.Ink);
				}
				if (door.Length == 0 || _m._g.D(door) is not { Remedy: not null } d) continue;
				var t = _m._t;
				for (var i = 0; i < Math.Min(d.Dozens, 15); i++)
				{
					var x = r.Position.X + 12 + i * 12.5f;
					if (x > r.End.X - 4) break;
					var up = (int)(t * 5 + i * 3.7f) % 9 == 0 ? 1.6f : 0;
					var at = new Vector2(x + ((int)(t * 1.3f + i * 1.9f) % 5 == 0 ? 1.5f : 0), r.End.Y + 14);
					var skirt = (i * 7 + door.Length) % 3 == 0;
					DrawColoredPolygon(skirt ? new[] { at + new Vector2(-2.2f, -8.6f), at + new Vector2(2.2f, -8.6f), at + new Vector2(4.6f, 0), at + new Vector2(-4.6f, 0) } : new[] { at + new Vector2(-3, -9), at + new Vector2(3, -9), at + new Vector2(2.8f, 0), at + new Vector2(-2.8f, 0) }, Print.Ink);
					DrawCircle(at + new Vector2(0, -11.4f - up), 2.7f, Print.Ink);
					if (!skirt) DrawRect(new Rect2(at.X - 3.6f, at.Y - 14 - up, 7.2f, 1.5f), Print.Ink);
				}
			}
		}
	}

	/// <summary>(What it's called, for whoever knows it.)</summary>
	private sealed partial class River : Prop
	{
		private readonly bool _night;
		public River(bool night) => _night = night;
		public override void _Draw()
		{
			if (_night) { DrawString(Print.FellIt, new Vector2(611, 690), T("The East River"), HorizontalAlignment.Left, -1, 19, new Color(Kit.White, 0.8f)); return; }
			var w = Print.FellIt.GetStringSize(T("The East River"), HorizontalAlignment.Left, -1, 19).X;
			DrawRect(new Rect2(604, 672, w + 14, 25), Kit.White);
			DrawString(Print.FellIt, new Vector2(611, 690), T("The East River"), HorizontalAlignment.Left, -1, 19, new Color(Print.Ink, 0.85f));
		}
	}

	/// <summary>The dead of the round, in chalk, on the dark. Each is two strokes.</summary>
	private sealed partial class Chalk : Prop
	{
		private readonly WardMap _m;
		private readonly Dictionary<string, int> _on = new();
		public Chalk(WardMap m) => _m = m;
		public void Set(string door, int strokes) { if (_on.GetValueOrDefault(door, -1) == strokes) return; _on[door] = strokes; QueueRedraw(); }
		public override void _Draw()
		{
			var white = new Color(Kit.White, 0.94f);
			foreach (var (door, strokes) in _on)
			{
				var n = _m._g.D(door).Dead;
				var at = At(_m._g.C.DoorBy[door]);
				var row = Math.Min(n, 10);
				// (under the ticket; and over it, at the foot of the map)
				var p = new Vector2(Math.Clamp(at.X - (row - 1) * 9.5f, 16, Wide - 16 - (row - 1) * 19), at.Y > 560 ? at.Y - 52 : at.Y + 52);
				for (var i = 0; i < n && i * 2 < strokes; i++)
				{
					var c = p + new Vector2(i % 10 * 19, i / 10 * 27 * (at.Y > 560 ? -1 : 1));
					// (nobody chalks two alike)
					var k = i * 7 % 5 - 2;
					// (on a scrap of the dark, since the lantern's on them)
					DrawLine(c + new Vector2(k * 0.5f, -13), c + new Vector2(-k * 0.4f, 14), Print.Ink, 9);
					if (strokes > i * 2 + 1) DrawLine(c + new Vector2(-10, -4 + k * 0.4f), c + new Vector2(10, -5 - k * 0.4f), Print.Ink, 9);
					DrawLine(c + new Vector2(k * 0.5f, -11), c + new Vector2(-k * 0.4f, 12), white, 3.4f, true);
					if (strokes > i * 2 + 1) DrawLine(c + new Vector2(-7, -4 + k * 0.4f), c + new Vector2(7, -5 - k * 0.4f), white, 3.2f, true);
				}
			}
		}
	}
}
