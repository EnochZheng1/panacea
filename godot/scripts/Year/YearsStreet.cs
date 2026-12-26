using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The pictures that were cut for the last years: godot/art/years draws them.</summary>
public static class YearsArt
{
	public static bool Has(string name) => ResourceLoader.Exists($"res://assets/art/years/{name}.png");
	public static Texture2D Of(string name) => GD.Load<Texture2D>($"res://assets/art/years/{name}.png");
	/// <summary>A piece at a place, as wide as it was drawn unless it's said how wide.</summary>
	public static TextureRect Pic(string name, float x, float y, float w = 0, float tone = 1, float halo = 0, float life = 0.1f, bool flip = false)
	{
		var t = Of(name);
		return TitleArt.Hang(t, x, y, w > 0 ? w : t.GetWidth() / 2f, tone, halo, life, flip);
	}
	/// <summary>The same, standing with its foot on a line.</summary>
	public static TextureRect Stand(string name, float x, float foot, float w = 0, float tone = 1, float halo = 0, float life = 0.1f, bool flip = false)
	{
		var p = Pic(name, x, 0, w, tone, halo, life, flip);
		p.Position = new Vector2(x, foot - p.Size.Y);
		p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y);
		return p;
	}
	/// <summary>Somebody an inch high, over the road: as tall as it's said, with their feet at a point.</summary>
	public static TextureRect Small(string cut, float tall, Vector2 feet, float life = 0.35f, bool flip = false)
	{
		var t = Of("small_" + cut);
		// (there's a rim round them of five)
		var k = tall / (t.GetHeight() - 10);
		var p = TitleArt.Hang(t, 0, 0, t.GetWidth() * k, 1, 0, life, flip);
		p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y - 5 * k);
		p.Position = feet - p.PivotOffset;
		return p;
	}
}

/// <summary>How the street is in one of the years: what the trade has built, what the town has put up, and who's still to be seen in it.</summary>
public sealed record YearsLook(int Year, int Floors, bool Works, bool Wing, int Stacks, bool Shed, string Front, int Sign, int Queue, int Arms, bool Arc, int Towers, float Tree, int Sacks, bool Deep)
{
	/// <summary>Whether there had to be a shed for them: it's what the ledger says of 1899.</summary>
	private static bool Sheds(Game g, long back) => g.Ledger.FirstOrDefault(r => r.Year == 1899) is { } row && g.C.Copy.TryGetValue("year:1899", out var says) ? says[0].EndsWith(row.Remark, StringComparison.Ordinal) : back >= 200 && !g.S.Flags.Contains("y_drop");

	/// <summary>Read off the ledger, as far as a line of it. It isn't a rule of anything.</summary>
	public static YearsLook Of(Game g, int at)
	{
		var rows = g.Ledger;
		at = Math.Clamp(at, 0, rows.Count - 1);
		var year = rows[at].Year;
		// what has been built isn't pulled down for one bad year
		var trade = rows.Take(at + 1).Max(r => r.Boxes);
		var back = rows.Take(at + 1).Sum(r => r.Back);
		var shut = g.S.Flags.Contains("no_counter");
		var large = trade >= 14000;
		var works = large && year >= 1890;
		// they come to the door, more of them each year, until there's no need to: it all goes by post
		var queue = shut ? year switch { 1888 => 0, 1889 => 4, 1890 => 1, _ => 0 }
			: large ? year switch { 1888 => 0, <= 1892 => 5 + (year - 1888) * 3, 1893 => 11, 1894 => 4, 1895 => 1, _ => 0 }
			: year == 1888 ? 0 : 3 + (year * 5 + g.S.Books.Count) % 4;
		return new YearsLook(year, (trade >= 9000 ? 1 : 0) + (trade >= 45000 && year >= 1891 ? 1 : 0), works, trade >= 50000 && year >= 1892,
			!works || year < 1891 ? 0 : year >= 1897 && trade >= 300000 ? 3 : year >= 1897 && trade >= 60000 ? 2 : 1,
			year >= 1899 && Sheds(g, back), shut ? "front_post" : g.S.Flags.Contains("plate") || year >= 1895 ? "front_plate" : "front",
			!works || year < 1893 ? 0 : trade >= 100000 ? 2 : 1, queue, Math.Clamp(1 + (year - 1888) / 2, 1, 7), year >= 1898, year >= 1902 ? 2 : year >= 1896 ? 1 : 0,
			0.42f + (year - 1888) * 0.036f, works ? Math.Clamp((int)(Math.Log10(Math.Max(10, trade)) * 2.4 - 7.5), 1, 8) : large ? 1 : 0, year == 1888);
	}
}

/// <summary>
/// The street outside, from over the road, over the ledger: a year goes by in about a second, with its snow and its leaves, and whatever has been
/// built in it is let down on strings and stays. It goes on by itself: carts, whoever's waiting, and the people who used to come in, older.
/// </summary>
public sealed partial class YearsStreet : Control
{
	public const float High = 316;
	private const float Ground = 250, Walk = 262, Kerb = 300, ShopX = 450, WorksX = 802, Door = 624;

	private static Control Layer() => new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };

	private readonly Game _g;
	private readonly Control _all = Layer(), _far = Layer(), _built = Layer(), _yard = Layer(), _line = Layer(), _walk = Layer(), _road = Layer(), _near = Layer(), _tree = Layer();
	private readonly TextureRect _leaves, _trunk, _gas, _arc, _snow, _drift, _stuck;
	private readonly ColorRect _dark, _falls;
	private readonly TextureRect _lit;
	private readonly Dictionary<string, Control> _up = new();
	private readonly List<TextureRect> _sacks = new();
	/// <summary>Somebody who's waiting: where they are, and where they're to stand.</summary>
	private sealed class Waiter { public TextureRect Pic = null!; public string Cut = ""; public float X, Home, Foot, Walked, Bow; }
	private readonly List<Waiter> _queue = new(), _bank = new();
	private readonly YearsWires _wires = new();
	private readonly YearsBirds _birds;
	private readonly YearsBoard _board;
	private readonly YearsPlaque _plaque;
	private readonly List<Puffs> _smoke = new();
	private readonly List<YearsGoer> _go = new();
	private readonly RandomNumberGenerator _rng = new() { Seed = 1888 };
	private YearsLook _now;
	private double _t, _nextCar = 1.2, _nextWalker = 0.3;
	private float _shade, _shadeTo;
	private int _turn;

	public YearsStreet(Game g, int at)
	{
		_g = g;
		_now = YearsLook.Of(g, at);
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
		Position = new Vector2(0, 56); Size = new Vector2(1280, High);
		AddChild(new ColorRect { Color = Print.Paper, Size = Size, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_all);
		// the rest of the street, paler, and what goes up behind it
		_all.AddChild(_far);
		_far.AddChild(Cutout.Pic("street_far", -6, Ground - 430, 1292, 0.86f, 0, 0.1f));
		_all.AddChild(_built);
		_all.AddChild(_yard);
		_all.AddChild(_tree);
		_tree.AddChild(_trunk = YearsArt.Stand("tree", 180, Walk + 2, 120, 1, 1.5f, 0.2f));
		_tree.AddChild(_leaves = YearsArt.Pic("leaves", 180, Walk + 2 - 190, 120, 1, 1.5f, 0.6f));
		_leaves.PivotOffset = new Vector2(60, 100);
		_all.AddChild(_wires);
		_all.AddChild(_birds = new YearsBirds(_wires));
		_all.AddChild(_line);
		_all.AddChild(_gas = Cutout.Pic("street_lamp", 836, Walk + 6 - 214, 38, 1, 1.5f, 0.1f));
		_all.AddChild(_arc = YearsArt.Stand("arc", 830, Walk + 6, 62, 1, 1.5f, 0.1f));
		_all.AddChild(_walk);
		_all.AddChild(_snow = TitleArt.Hang(TitleArt.Of("snow_back"), -30, Walk - 26, 1340, 1, 0, 0.1f));
		_all.AddChild(_road);
		_all.AddChild(_drift = YearsArt.Pic("drift", -14, High - 214, 1340, 1, 0, 0.1f));
		_drift.AddChild(_stuck = YearsArt.Pic("shovel", 704, 80, 24, 1, 1.5f, 0));
		_stuck.RotationDegrees = 14;
		_all.AddChild(_near);
		_all.AddChild(_dark = Cutout.Sheet("lamplight", 0, 0, 1280, High));
		_all.AddChild(_lit = Cutout.Pic("street_lit", -6, Ground - 430, 1292, 1, 0, 0.1f));
		_all.MoveChild(_lit, _far.GetIndex() + 1);
		_all.AddChild(_falls = Cutout.Sheet("weather", 0, 0, 1280, High));
		_board = new YearsBoard(g.Fill(T("DR. {dr}")).ToUpperInvariant());
		_dark.Tell("flicker", 0f);
		_dark.Tell("lamps", new[] { new Vector4(Door, 190, 250, 0.95f), new Vector4(856, 78, 150, 0.9f), Vector4.Zero, Vector4.Zero, Vector4.Zero, Vector4.Zero });
		AddChild(_plaque = new YearsPlaque { Position = new Vector2(24, 0) });
		AddChild(new Edge());
		Stand(_now);
	}

	// ---------- as it stands ----------

	/// <summary>One thing that's been built, put up or taken down.</summary>
	private void Have(string id, bool on, Func<Control> make)
	{
		if (on && !_up.ContainsKey(id)) _up[id] = make();
		else if (!on && _up.Remove(id, out var gone)) gone.QueueFree();
	}

	/// <summary>All of it as it is in one of the years, at once.</summary>
	public void Stand(YearsLook k)
	{
		_now = k;
		foreach (var (id, _, make) in Parts(k)) Have(id, true, make);
		foreach (var id in _up.Keys.Where(u => Parts(k).All(p => p.Id != u)).ToList()) { _up[id].QueueFree(); _up.Remove(id); }
		Order();
		_plaque.Say(k.Year);
		Kerbside(k);
		Season(k.Deep ? 0 : 0.62f, k);
		Line(k);
		Sacks(k.Sacks);
	}

	private float Roof(YearsLook k) => Ground - 112 - 66 * k.Floors;

	private static T Add<T>(Control on, T c) where T : Control { on.AddChild(c); return c; }

	/// <summary>What there is in a year, in the order that it was built, and how each piece is made: with where it comes from.</summary>
	private List<(string Id, string How, Func<Control> Make)> Parts(YearsLook k)
	{
		var all = new List<(string, string, Func<Control>)>();
		if (k.Towers > 0) all.Add(("tower", "rises", () => Add(_far, YearsArt.Stand("tower", 296, Ground, 110))));
		if (k.Towers > 1) all.Add(("tower_b", "rises", () => Add(_far, YearsArt.Stand("tower_b", 716, Ground, 84))));
		all.Add((k.Front, "drops", () => Add(_built, YearsArt.Pic(k.Front, ShopX, Ground - 112, 340, 1, 2, 0.1f))));
		if (k.Floors > 0) all.Add(("storey", "drops", () => Add(_built, YearsArt.Pic("storey", ShopX, Ground - 178, 340, 1, 2, 0.1f))));
		if (k.Floors > 1) all.Add(("storey_b", "drops", () => Add(_built, YearsArt.Pic("storey_b", ShopX, Ground - 244, 340, 1, 2, 0.1f))));
		all.Add(("cornice" + k.Floors, "drops", () => Add(_built, YearsArt.Pic("cornice", ShopX - 8, Roof(k) - 12, 356, 1, 2, 0.1f))));
		for (var i = 0; i < k.Stacks; i++) { var n = i; all.Add(("stack" + n, "rises", () => Smokes(YearsArt.Stand("stack", WorksX + new[] { 206, 262, 402 }[n], Ground - (n == 2 ? 100 : 160), 44, 0.94f, 2)))); }
		if (k.Works) all.Add(("works", "comes", () => { var w = Add(_yard, YearsArt.Stand("works", WorksX, Ground, 330, 1, 2)); w.AddChild(new YearsHands()); return w; }));
		if (k.Wing) all.Add(("wing", "comes", () => Add(_yard, YearsArt.Stand("wing", WorksX + 322, Ground, 190, 1, 2))));
		if (k.Shed) all.Add(("shed", "drops", () => Add(_yard, YearsArt.Stand("shed", 314, Ground + 2, 124, 1, 2))));
		if (k.Sign > 0) all.Add(("sign" + k.Sign, "drops", () => Add(_yard, new YearsSign(_g.S.Remedies[0].Name.ToUpperInvariant(), k.Sign > 1) { Position = new Vector2(WorksX + 4, Ground - 196) })));
		return all;
	}

	private Control Smokes(TextureRect stack)
	{
		_built.AddChild(stack);
		var s = new Puffs(0.5f, 18) { Position = new Vector2(stack.Size.X / 2, 0) };
		stack.AddChild(s);
		_smoke.Add(s);
		return stack;
	}

	/// <summary>What's behind what: the stacks and the yard are behind the shop, and its name's in front of it.</summary>
	private void Order()
	{
		foreach (var id in new[] { "stack0", "stack1", "stack2" }) if (_up.TryGetValue(id, out var s)) { if (s.GetParent() != _far) { s.GetParent()?.RemoveChild(s); _far.AddChild(s); } }
		foreach (var id in new[] { "front", "front_plate", "front_post", "storey", "storey_b", "cornice0", "cornice1", "cornice2" }) if (_up.TryGetValue(id, out var p)) _built.MoveChild(p, -1);
		foreach (var id in new[] { "wing", "works", "shed", "sign1", "sign2" }) if (_up.TryGetValue(id, out var p)) _yard.MoveChild(p, -1);
		var front = _up.First(u => u.Key.StartsWith("front", StringComparison.Ordinal)).Value;
		if (_board.GetParent() != front) { _board.GetParent()?.RemoveChild(_board); front.AddChild(_board); }
	}

	/// <summary>The lamp, the poles, and the tree, which was a stick when it was put in.</summary>
	private void Kerbside(YearsLook k)
	{
		_gas.Visible = !k.Arc; _arc.Visible = k.Arc;
		_wires.Set(k.Arms, k.Deep);
		_birds.Many = k.Deep ? 0 : Math.Min(9, 2 + k.Arms);
		_trunk.Scale = Vector2.One * k.Tree;
		_leaves.Position = new Vector2(180, Walk + 2 - 90 * k.Tree - 100);
	}

	/// <summary>How far into the year it is: 0 is January, and it's left in the summer.</summary>
	private void Season(float f, YearsLook k)
	{
		var winter = f < 0.26f ? 1 : f < 0.36f ? 1 - (f - 0.26f) / 0.1f : f > 0.94f ? (f - 0.94f) / 0.06f : 0;
		_drift.Visible = k.Deep && _deep > 0.01f;
		_drift.Position = new Vector2(-14, High - 214 * _deep);
		_snow.Visible = winter > 0.02f && !(k.Deep && _deep > 0.5f);
		_snow.Position = new Vector2(-30, Walk - 26 + 40 * (1 - winter));
		var deep = k.Deep && _deep > 0.5f;
		_falls.Visible = winter > 0.3f;
		_snowing = _falls.Visible; Dry();
		_falls.Tell("kind", 1); _falls.Tell("much", deep ? 0.8f : 0.4f); _falls.Tell("wind", deep ? 0.95f : 0.4f);
		if (!Motion.Boils) _falls.Tell("fps", 0.0001f);
		var green = k.Deep && f <= 0 ? 0 : Math.Clamp((f - 0.34f) / 0.12f, 0, 1) * (1 - Math.Clamp((f - 0.8f) / 0.08f, 0, 1));
		_leaves.Visible = green > 0.02f;
		_leaves.Scale = Vector2.One * k.Tree * (0.3f + 0.7f * green);
		// the evenings draw in, once a year
		_shadeTo = deep ? 0.27f : winter > 0.5f ? 0.24f : 0;
		if (Motion.Now == Motion.Level.None) _shade = _shadeTo;
		Darken();
	}
	private float _deep = 1;

	// ---------- the weather goes on, whether it's a new year or not ----------
	private bool _snowing, _raining;
	private float _wet;
	private double _nextRain = 6;

	private void Dry()
	{
		_wet = 0; _nextRain = _t + 3.2;
		if (_raining) { _raining = false; Sfx.StopLoop("bed_shop_rain", 0.8f); }
	}

	/// <summary>A shower, and then not.</summary>
	private void Rain(float dt)
	{
		if (_snowing || _now.Deep) return;
		if (_t > _nextRain)
		{
			_raining = !_raining;
			_nextRain = _t + (_raining ? _rng.RandfRange(7, 10) : _rng.RandfRange(6, 9));
			if (_raining) Sfx.Loop("bed_shop_rain", -19, 1.5f, Mixer.Beds); else Sfx.StopLoop("bed_shop_rain", 1.5f);
		}
		var to = _raining ? 1f : 0;
		if (_wet == to) return;
		_wet = Mathf.MoveToward(_wet, to, dt * 0.8f);
		_falls.Visible = _wet > 0.02f;
		_falls.Tell("kind", 2); _falls.Tell("much", (Motion.Now == Motion.Level.Less ? 0.12f : 0.3f) * _wet); _falls.Tell("wind", 0.5f);
		_shadeTo = 0.16f * to;
	}

	public override void _ExitTree() { if (_raining) Sfx.StopLoop("bed_shop_rain", 0.4f); }

	private void Darken()
	{
		_dark.Visible = _shade > 0.02f;
		_dark.Tell("dark", _shade);
		_lit.Visible = _shade > 0.12f;
		_lit.Modulate = new Color(1, 1, 1, Math.Clamp((_shade - 0.12f) / 0.18f, 0, 1));
	}

	// ---------- who's at the door ----------

	private static readonly string[] Waiting = { "wc_widow_b", "wc_longshoreman_b", "wc_mother_b", "wc_oldman_b", "wc_seamstress_c", "wc_boy", "wc_clerk_b", "wc_widow_c", "wc_driver", "wc_mother_c", "wc_oldman_c", "wc_lady_c", "wc_newcomer", "wc_seamstress_b", "wc_carpenter", "wc_longshoreman_c", "wc_shopgirl" };

	/// <summary>They stand along the pavement, from the door back, and as far as there are any of them. Whoever's new to it walks up, if there's anybody to see it.</summary>
	private void Line(YearsLook k, bool walk = false)
	{
		walk &= Motion.Now != Motion.Level.None;
		Stand(_queue, k.Queue, Door - 40, _g.S.Books.Count, walk);
		// the banks shut, that May. There's somewhere else with a door
		Stand(_bank, k.Year is 1893 or 1894 ? 6 : 0, 392, 5, walk);
	}

	private void Stand(List<Waiter> line, int many, float door, int first, bool walk)
	{
		while (line.Count > many)
		{
			var last = line[^1]; line.RemoveAt(line.Count - 1);
			if (walk) Go(new YearsGoer("walker", last.Pic, last.Foot, -58, 2.2f) { Feet = last.X, Row = 1 }, _walk); else last.Pic.QueueFree();
		}
		while (line.Count < many)
		{
			var i = line.Count;
			var cut = Waiting[(i + first) % Waiting.Length];
			var p = YearsArt.Small(cut, cut is "wc_boy" ? 58 : 76 - i * 5 % 7, Vector2.Zero);
			_walk.AddChild(p);
			var w = new Waiter { Pic = p, Cut = cut, Home = door - i * 27, Foot = Walk + i % 2 * 3 };
			w.X = walk ? Math.Min(door - 260, -20) - i * 34 : w.Home;
			line.Add(w);
			Set(w);
		}
	}

	private void Set(Waiter w)
	{
		var t = (float)_t; var i = w.Home * 0.013f;
		var coming = w.X < w.Home - 0.5f;
		var beat = (t * 1.3f + i * 7.31f) % 7;
		var hop = coming ? 3.2f * Math.Abs(MathF.Sin(w.Walked * 0.16f)) : beat < 1.1f ? Math.Abs(MathF.Sin(beat * 8.5f)) * 2.2f : 0;
		w.Pic.Position = new Vector2(w.X + (coming ? 0 : 1.6f * MathF.Sin(t * 0.8f + i * 5)), w.Foot - hop) - w.Pic.PivotOffset;
		w.Pic.RotationDegrees = (coming ? 3.4f * MathF.Sin(w.Walked * 0.16f) : 1.8f * MathF.Sin(t * 0.9f + i * 9)) + w.Bow;
	}

	/// <summary>What the post has brought, in the doorway of the works; or at the shop, if that's all there is.</summary>
	private void Sacks(int n)
	{
		while (_sacks.Count > n) { _sacks[^1].QueueFree(); _sacks.RemoveAt(_sacks.Count - 1); }
		while (_sacks.Count < n)
		{
			var i = _sacks.Count;
			var x = _now.Works ? WorksX + 118 + i % 4 * 24 + i / 4 * 11 : Door + 60;
			var s = YearsArt.Small("wc_sack", 30, new Vector2(x, Walk + 1 - i / 4 * 19), 0);
			_walk.AddChild(s);
			_sacks.Add(s);
		}
	}

	// ---------- a year goes by ----------

	/// <summary>
	/// Puts one year after another into a list: it snows, it thaws, the leaves come, what was built is let down and nailed, and it's summer again. As
	/// long as it takes the pen to write its line.
	/// </summary>
	public void Pass(Cues c, float t, float seconds, int at)
	{
		var k = YearsLook.Of(_g, at);
		var was = YearsLook.Of(_g, at - 1);
		Thaw(c, t, seconds * 0.25f);
		c.At(t, () => { _now = k; _plaque.Turn(k.Year); });
		c.Sound(t, "leaf", -6, 1.1f, at: 90);
		c.Over(t, seconds, f => { if (IsInstanceValid(this)) { _deep = was.Deep ? Math.Max(0, 1 - f * 4) : k.Deep ? 1 : 0; Season(f * 0.62f, was.Deep && f < 0.25f ? was : k); } }, Ease.Even);
		c.At(t + seconds * 0.2f, () => { Kerbside(k); Line(k, true); Sacks(k.Sacks); });
		c.At(t + seconds * 0.12f, () => { Mail(true); });
		// what's new: one thing after another, and what it takes the place of is gone behind it
		var before = Parts(was).Select(p => p.Id).ToHashSet();
		var fresh = Parts(k).Where(p => !before.Contains(p.Id)).ToList();
		var step = Math.Min(0.16f, seconds * 0.4f / Math.Max(1, fresh.Count));
		for (var i = 0; i < fresh.Count; i++) Raise(c, t + seconds * 0.34f + i * step, fresh[i], Math.Min(0.3f, seconds * 0.4f));
		var gone = before.Where(b => Parts(k).All(p => p.Id != b)).ToList();
		c.At(t + seconds * 0.34f + 0.2f, () => { foreach (var id in gone) if (_up.Remove(id, out var o)) o.QueueFree(); Order(); });
		Happens(c, t, seconds, k);
	}

	/// <summary>What there was in the one year, and hadn't been, and wouldn't be again.</summary>
	private void Happens(Cues c, float t, float seconds, YearsLook k)
	{
		switch (k.Year)
		{
			case 1898: c.At(t + seconds * 0.4f, () => { if (_flags == null) _built.AddChild(_flags = Cutout.Pic("flags", ShopX + 96, Roof(k) - 62, 160, 1, 2, 0.4f)); }); break;
			case 1899: c.At(t, () => { _flags?.QueueFree(); _flags = null; }); break;
			// a new century: it was thought that there'd be more in it
			case 1900:
				var up = new YearsRocket { Position = new Vector2(1000, 210) };
				c.At(t + 0.1f, () => _near.AddChild(up));
				c.Sound(t + 0.1f, "match", -2, at: 1000);
				c.Over(t + 0.1f, seconds * 0.6f, f => { if (IsInstanceValid(up)) up.Up = f; }, Ease.Even);
				c.At(t + 0.2f + seconds * 0.6f, up.QueueFree);
				break;
			// there's a man, with very bad boots
			case 1904: c.At(t + seconds * 0.35f, () => Go(new YearsGoer("walker", YearsArt.Small("wc_magazine", 78, Vector2.Zero), Walk + 14, 66, 2.2f) { Feet = 640, Row = 1, StopAt = 930, Stops = 3.4f }, _near)); break;
		}
	}
	private Control? _flags;

	private void Go(YearsGoer one, Control on)
	{
		on.AddChild(one);
		_go.Add(one);
		if (Motion.Now == Motion.Level.None) one.Still = true;
	}

	private void Raise(Cues c, float t, (string Id, string How, Func<Control> Make) part, float seconds)
	{
		Control? p = null; var home = Vector2.Zero;
		c.At(t, () => { if (_up.ContainsKey(part.Id)) return; p = _up[part.Id] = part.Make(); home = p.Position; Order(); });
		c.Over(t, seconds, f =>
		{
			if (p == null || !IsInstanceValid(p)) return;
			p.Position = home + part.How switch { "rises" => new Vector2(0, (p.Size.Y + 20) * (1 - f)), "comes" => new Vector2((1290 - home.X) * (1 - f), 0), _ => new Vector2(0, -(home.Y + p.Size.Y + 12) * (1 - f)) };
		}, part.How == "drops" ? Ease.Drop : Ease.Out);
		c.Sound(t + seconds * 0.66f, part.How == "comes" ? "flats" : "knock", part.How == "comes" ? -4 : -3, part.Id.StartsWith("stack", StringComparison.Ordinal) ? 0.7f : 0.95f, 0.08f, home.X + 200);
	}

	/// <summary>The carpenter's been: whatever was decided at the counter is to be seen from over the road.</summary>
	public void Alter(Cues c, float t, int at)
	{
		var k = YearsLook.Of(_g, at);
		var now = _now;
		if (k.Front != now.Front)
		{
			Raise(c, t, Parts(k).First(p => p.Id == k.Front), 0.3f);
			c.Sound(t + 0.5f, "knock", 0, 1, 0.06f, 640).Sound(t + 0.72f, "knock", -2, 1.05f, 0.06f, 640);
		}
		c.At(t + 0.32f, () => { Stand(k); });
	}

	/// <summary>The first of them: it comes down for four days, and up to the lamp.</summary>
	public void Snows(Cues c, float t)
	{
		if (!_now.Deep) return;
		_deep = 0;
		// (and up to the lamp over the step, and in at it)
		_all.AddChild(_heap = new YearsHeap { Position = new Vector2(0, 230) });
		_all.MoveChild(_heap, _near.GetIndex());
		c.Over(t, 1.1f, f => { _deep = f; Season(0, _now); if (_heap != null) _heap.Position = new Vector2(0, 230 * (1 - f)); }, Ease.Out);
	}

	// ---------- it goes on by itself ----------

	/// <summary>The post goes: a wagon of it, and then two.</summary>
	private void Mail(bool quick)
	{
		if (Motion.Now != Motion.Level.All || _go.Any(g => g.What == "mail" && g.Feet < 420)) return;
		Send("mail", YearsArt.Pic("mail", 0, 0, 150, 1, 2, 0.6f, flip: true), Kerb + 4, quick ? 560 : 150, true, 1.2f);
	}

	private void Send(string what, Control pic, float foot, float speed, bool right, float bob)
	{
		var one = new YearsGoer(what, pic, foot, right ? speed : -speed, bob) { Feet = right ? -20 : 1300 };
		_road.AddChild(one);
		_go.Add(one);
	}

	/// <summary>Whatever there is in the road that year: horses; then a car with none; then a motor, with a man walking in front, since that's the law.</summary>
	private void Traffic()
	{
		var right = _rng.Randf() < 0.5f;
		var year = _now.Year;
		if (_now.Deep) return;
		if (_go.Count(g => g.What != "walker") > 1 || _go.Any(g => g.What is "motor")) return;
		var what = _turn++ % 3;
		if (what == 0) { Mail(false); Sfx.Play("hooves", -12, at: 200); return; }
		if (year >= 1902 && what == 1)
		{
			Send("motor", YearsArt.Pic("motor", 0, 0, 104, 1, 2, 0.8f, flip: right), Kerb + 6, 46, right, 0.7f);
			if (year < 1905) Send("walker", YearsArt.Pic("flagman", 0, 0, 44, 1, 2, 0.6f, flip: right), Kerb + 4, 46, right, 2.4f);
			if (year < 1905) _go[^1].Feet += right ? 96 : -96;
			Sfx.Play("motor", -10, at: right ? 200 : 1080);
		}
		else if (year < 1893) { Send("horsecar", YearsArt.Small("wc_horsecar", 104, Vector2.Zero, 0.4f, flip: right), Kerb + 8, 92, right, 1); Sfx.Play("hooves", -10, at: right ? 200 : 1080); }
		else Send("trolley", YearsArt.Pic("trolley", 0, 0, 226, 1, 2, 0.2f, flip: right), Kerb + 6, 130, right, 0.5f);
	}

	/// <summary>The people who used to come in go by, as they are by then. Whoever's dead doesn't.</summary>
	private IEnumerable<(string Cut, float Tall, float Pace)> Known()
	{
		var y = _now.Year;
		bool Here(string who) => _g.S.People.TryGetValue(who, out var p) && p.Alive && !p.Gone;
		if (Here("kraus")) yield return (y < 1893 ? "wc_kraus" : "wc_kraus_old", 82, 1);
		else if (_g.S.Deaths.Any(d => d.Person == "kraus" && d.Of == "bottle")) yield return ("wc_widow_c", 74, 1.1f);
		if (Here("lucia")) yield return (y < 1892 ? "wc_girl" : "wc_lucia_grown", y < 1892 ? 60 : 76, 1.3f);
		if (Here("ellsworth")) yield return (y < 1890 && Here("thomas") ? "wc_mother_walk" : "wc_ellsworth", 76, 1);
		if (Here("thomas") && y >= 1891) yield return (y < 1897 ? "wc_boy" : "wc_thomas_grown", y < 1894 ? 50 : y < 1897 ? 62 : 78, 1.35f);
		if (Here("pell")) yield return (y < 1893 ? "wc_clerk" : "wc_pell_old", 77, 1.15f);
		if (Here("bradford")) yield return ("wc_widow", 72, y < 1896 ? 0.8f : 0.55f);
		if (Here("marino")) yield return (y < 1892 ? "wc_seamstress" : "wc_filomena_grown", 76, 1.05f);
	}
	private int _who;

	private void Stroll(bool standing = false, float at = 0)
	{
		var all = Known().ToList();
		var right = _rng.Randf() < 0.5f;
		// every other one is somebody who came in
		var (cut, tall, pace) = all.Count > 0 && _who % 2 == 0 ? all[_who / 2 % all.Count] : (Waiting[(_who * 7 + 3) % Waiting.Length], 75, 1f);
		_who++;
		if (_go.Count(g => g.What == "walker" && g.Row == 1) > 5) return;
		var p = YearsArt.Small(cut, tall, Vector2.Zero, flip: right == cut.StartsWith("wc_lady", StringComparison.Ordinal));
		var one = new YearsGoer("walker", p, Walk + 14, (right ? 1 : -1) * 44 * pace, 2.2f) { Feet = standing ? at : right ? -30 : 1310, Row = 1 };
		_near.AddChild(one);
		_go.Add(one);
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.1);
		_t += dt;
		if (Motion.Now == Motion.Level.None)
		{
			// with nothing moving there's somebody in the road all the same
			if (_go.Count == 0 && !_now.Deep) { Stroll(true, 212); Stroll(true, 1010); foreach (var g in _go) g.Still = true; }
			return;
		}
		if (Math.Abs(_shade - _shadeTo) > 0.01f) { _shade = Mathf.MoveToward(_shade, _shadeTo, dt * 1.4f * Math.Max(1, Motion.Rush)); Darken(); }
		if (_t > _nextCar && !Cues.Busy) { _nextCar = _t + _rng.RandfRange(2.2f, 4.2f) * (Motion.Now == Motion.Level.Less ? 2 : 1); Traffic(); }
		if (_t > _nextWalker) { _nextWalker = _t + _rng.RandfRange(1f, 2.4f); if (!_now.Deep) Stroll(); }
		foreach (var g in _go) g.Speeds(dt, Cues.Busy ? 1.6f : 1);
		foreach (var g in _go.Where(g => g.Gone).ToList()) { _go.Remove(g); g.QueueFree(); }
		// up to the end of the line, and then from one foot to the other
		foreach (var w in _queue.Concat(_bank))
		{
			if (w.X < w.Home) { var by = Math.Min(w.Home - w.X, dt * 270 * Math.Max(1, Motion.Rush)); w.X += by; w.Walked += by; }
			w.Bow = Mathf.MoveToward(w.Bow, 0, dt * 14);
			Set(w);
		}
		if (_leaves.Visible) _leaves.RotationDegrees = 1.8f * MathF.Sin((float)_t * 1.1f);
		Rain(dt);
		Deeds(dt);
	}

	/// <summary>A rule along the foot of the picture, where the desk begins.</summary>
	private sealed partial class Edge : Prop
	{
		public override void _Draw() => DrawRect(new Rect2(0, High - 4, 1280, 4), Print.Ink);
	}
}

/// <summary>Something that goes along the street from one side to the other, and may stop on the way.</summary>
public sealed partial class YearsGoer : Control
{
	public string What { get; }
	private readonly Control _pic;
	private readonly float _foot, _bob;
	private float _speed, _hop, _tip;
	private double _t;
	/// <summary>The front of it, whichever way it's going.</summary>
	public float Feet { get; set; }
	public float Middle => _speed > 0 ? Feet - _pic.Size.X / 2 : Feet + _pic.Size.X / 2;
	public int Row { get; init; }
	public bool Gone { get; private set; }
	public bool Still { set { if (value) Place(0); } }
	/// <summary>Where they stop to look, and for how long.</summary>
	public float StopAt { get; set; } = float.NaN;
	public float Stops { get; set; }
	public bool Standing => Stops > 0 && float.IsNaN(StopAt);
	public YearsGoer(string what, Control pic, float foot, float speed, float bob)
	{
		(What, _pic, _foot, _speed, _bob) = (what, pic, foot, speed, bob);
		MouseFilter = MouseFilterEnum.Ignore;
		if (pic.GetParent() is { } was) was.RemoveChild(pic);
		AddChild(pic);
		pic.PivotOffset = new Vector2(pic.Size.X / 2, pic.Size.Y);
	}
	public void Halt(float seconds) { StopAt = float.NaN; Stops = seconds; }
	/// <summary>They've been waved to, or hooted at: up off the ground, or over at the waist.</summary>
	public void Jump(float high) => _hop = high;
	public void Tip(float degrees) => _tip = degrees;
	public void Hurry(float by) => _speed *= by;
	public void Speeds(float dt, float hurry)
	{
		_t += dt * hurry;
		_hop = Mathf.MoveToward(_hop, 0, dt * 60); _tip = Mathf.MoveToward(_tip, 0, dt * 13);
		if (!float.IsNaN(StopAt) && (_speed > 0 ? Middle >= StopAt : Middle <= StopAt)) StopAt = float.NaN;
		if (Standing) { Stops -= dt; Place(0); return; }
		Feet += _speed * dt * hurry;
		Place(MathF.Sin((float)_t * (What == "walker" ? 7.4f : 11)));
		if (_speed > 0 ? Feet - _pic.Size.X > 1300 : Feet + _pic.Size.X < -20) Gone = true;
	}
	private void Place(float s)
	{
		_pic.Position = new Vector2(_speed > 0 ? Feet - _pic.Size.X : Feet, _foot - _pic.Size.Y - _bob * Math.Abs(s) - _hop);
		_pic.RotationDegrees = (What == "walker" ? 2.6f * s : 0.3f * s) + _tip + (Standing ? 1.2f * MathF.Sin((float)Time.GetTicksMsec() / 480) : 0);
	}
}

/// <summary>What there is on the wires, as soon as there are any.</summary>
public sealed partial class YearsBirds : Prop
{
	private readonly YearsWires _on;
	public YearsBirds(YearsWires on) => _on = on;
	private sealed class Bird { public Vector2 At, Home, V; public float Phase, Along; public bool Up; }
	private readonly List<Bird> _all = new();
	private double _t, _step, _next = 4;
	public int Many
	{
		set
		{
			while (_all.Count > value) _all.RemoveAt(_all.Count - 1);
			while (_all.Count < value) { var i = _all.Count; var f = 0.16f + i * 0.083f + i % 3 * 0.016f; var home = new Vector2(76 + 678 * f, 30.5f + 4 * 19.2f * f * (1 - f)); _all.Add(new Bird { Home = home, At = home, Phase = i * 1.7f, Along = f }); }
			QueueRedraw();
		}
	}
	/// <summary>There's been a noise.</summary>
	public void Scatter()
	{
		if (Motion.Now == Motion.Level.None) return;
		foreach (var b in _all) { b.Up = true; b.V = new Vector2((float)GD.RandRange(-190.0, 190.0), (float)GD.RandRange(-120.0, -40.0)); }
		_t = 0;
	}
	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None || _all.Count == 0) return;
		_t += delta; _step += delta; _next -= delta;
		if (_next < 0) { _next = GD.RandRange(5.0, 11.0); var b = _all[(int)(GD.Randi() % (uint)_all.Count)]; if (!b.Up) { b.Up = true; b.V = new Vector2((float)GD.RandRange(-150.0, 150.0), -70); _t = 0.4; } }
		if (_step < 1 / 15.0) return;
		var dt = (float)_step; _step = 0;
		foreach (var b in _all)
		{
			b.Phase += dt * (b.Up ? 21 : 1.4f);
			if (!b.Up) continue;
			// round, and back again: there isn't anywhere else
			var back = _t > 1.1;
			b.V = back ? b.V.Lerp((b.Home - b.At).Normalized() * 170, dt * 3.4f) : b.V + new Vector2(0, 26 * dt);
			b.At += b.V * dt;
			if (back && b.At.DistanceTo(b.Home) < 12) { b.At = b.Home; b.Up = false; }
		}
		QueueRedraw();
	}
	public override void _Draw()
	{
		foreach (var b in _all)
		{
			var o = b.At;
			if (!b.Up) o.Y += 4 * b.Along * (1 - b.Along) * _on.Sway(0, -16);
			if (b.Up) { var w = 5 * MathF.Sin(b.Phase); DrawPolyline(new[] { o + new Vector2(-9, -w), o + new Vector2(-3, 1), o, o + new Vector2(3, 1), o + new Vector2(9, -w) }, Print.Ink, 2.6f, true); continue; }
			var nod = MathF.Sin(b.Phase) > 0.8f ? 1.5f : 0;
			DrawColoredPolygon(new[] { o + new Vector2(-5, -6), o + new Vector2(2, -8), o + new Vector2(4, -3), o + new Vector2(0, 0), o + new Vector2(-8, 1) }, Print.Ink);
			DrawCircle(o + new Vector2(4 + nod, -8.4f + nod), 2.7f, Print.Ink);
		}
	}
}

/// <summary>There's somebody at each of the windows of the works, and what they do is the one thing.</summary>
public sealed partial class YearsHands : Prop
{
	private double _t, _drawn;
	public override void _Process(double delta) { if (!Motion.Boils) return; _t += delta; if (_t - _drawn < 1 / 12.0) return; _drawn = _t; QueueRedraw(); }
	public override void _Draw()
	{
		// (seven to a floor, and four floors: as it's drawn in art/years)
		const float g = 330 / 7f, step = (196 - 34) / 4f;
		for (var r = 0; r < 4; r++)
			for (var c = 0; c < 7; c++)
			{
				if (r == 3 && c is 3 or 4 || (r * 5 + c * 3) % 4 == 0) continue;
				var foot = new Vector2(c * g + g / 2, 22 + r * step + step - 13.5f);
				var f = (float)_t * 4.2f + (r + c) * 0.9f;
				var bend = 1.6f * MathF.Sin(f);
				var ink = new Color("141212");
				DrawCircle(foot + new Vector2(bend, -13.5f), 3.6f, ink);
				DrawColoredPolygon(new[] { foot + new Vector2(-5, 0), foot + new Vector2(-4 + bend, -10), foot + new Vector2(4 + bend, -10), foot + new Vector2(5, 0) }, ink);
				DrawLine(foot + new Vector2(3 + bend, -8), foot + new Vector2(9 + 2.4f * MathF.Cos(f), -4 - 3 * MathF.Abs(MathF.Sin(f))), ink, 2.2f);
			}
	}
}

/// <summary>One rocket.</summary>
public sealed partial class YearsRocket : Prop
{
	private float _up;
	public float Up { set { _up = value; QueueRedraw(); } }
	public override void _Draw()
	{
		var rise = Math.Min(1, _up / 0.45f);
		var tip = new Vector2(38 * rise, -178 * (1 - (1 - rise) * (1 - rise)));
		if (_up < 0.5f) { for (var i = 0; i < 9; i++) { var at = tip * (1 - i * 0.05f * (1 + rise)); DrawCircle(at, 3.4f - i * 0.3f, Print.Ink); DrawCircle(at, 2.2f - i * 0.2f, Kit.White); } return; }
		// that's all there is of it
		var f = (_up - 0.5f) / 0.5f;
		for (var i = 0; i < 9; i++)
		{
			var a = i * 0.7f; var from = tip + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (8 + 34 * f) + new Vector2(0, 40 * f * f);
			if (f > 0.55f + i % 3 * 0.15f) continue;
			DrawCircle(from, 3.4f * (1 - f * 0.6f), Print.Ink); DrawCircle(from, 2 * (1 - f * 0.6f), Kit.White);
		}
	}
}

/// <summary>The name over the shop, on the board that was made for it.</summary>
public sealed partial class YearsBoard : Prop
{
	private readonly string _name;
	private float _worn = 1;
	/// <summary>How much of it has been gone over, from the left: what hasn't is as the winters have left it.</summary>
	public float Worn { get => _worn; set { _worn = value; QueueRedraw(); } }
	public YearsBoard(string name) => _name = name;
	public override void _Draw()
	{
		var px = 17;
		while (px > 9 && Print.Rye.GetStringSize(_name, HorizontalAlignment.Left, -1, px).X > 316) px--;
		var wide = Print.Rye.GetStringSize(_name, HorizontalAlignment.Left, -1, px).X;
		var x = 170 - wide / 2; var so = "";
		for (var i = 0; i < _name.Length; i++)
		{
			var at = x + Print.Rye.GetStringSize(so, HorizontalAlignment.Left, -1, px).X; so += _name[i];
			DrawString(Print.Rye, new Vector2(at, 20.5f), _name[i].ToString(), HorizontalAlignment.Left, -1, px, _worn >= 1 || (i + 1f) / _name.Length <= _worn + 0.01f ? Print.Ink : new Color(Print.Ink, 0.3f));
		}
	}
}

/// <summary>And over the works, on a frame on the roof: what it's called. There came to be more of it than there was roof.</summary>
public sealed partial class YearsSign : Prop
{
	private readonly string _name; private readonly bool _large;
	private readonly float[] _x;
	private readonly int _px;
	private int _shown = 999;
	private double _swing = 9;
	public YearsSign(string name, bool large)
	{
		_name = name; _large = large; Size = new Vector2(large ? 700 : 322, large ? 66 : 44);
		(_px, _x) = Set(name, large);
	}
	private static (int, float[]) Set(string name, bool large)
	{
		var px = large ? 45 : 25;
		float W(string t, int p) => Print.Rye.GetStringSize(t, HorizontalAlignment.Left, -1, p).X;
		if (!large) while (px > 11 && W(name, px) > 296) px--;
		var from = large ? 12 : (322 - W(name, px)) / 2;
		return (px, Enumerable.Range(0, name.Length + 1).Select(i => from + W(name[..i], px)).ToArray());
	}
	/// <summary>How many letters go on before the edge of the page.</summary>
	public static int Room(string name, bool large) { var x = Set(name, large).Item2; var n = x.TakeWhile(v => v < 462).Count(); return Math.Min(name.Length, n); }
	/// <summary>How many of them are up.</summary>
	public int Shown { get => _shown; set { _shown = value; QueueRedraw(); } }
	/// <summary>Where the last of them ends.</summary>
	public float End => _x[Math.Clamp(_shown, 0, _name.Length)];
	/// <summary>One more's hoisted, and swings till it's nailed.</summary>
	public void Put(int n) { Shown = Math.Min(n, _name.Length); _swing = Motion.Now == Motion.Level.None ? 9 : 0; }
	public override void _Process(double delta) { if (_swing > 0.7) return; _swing += delta; QueueRedraw(); }
	public override void _Draw()
	{
		var high = _large ? 52f : 32;
		var wide = _large ? 760f : 322;
		for (var x = 10f; x < wide; x += 34) { DrawLine(new Vector2(x, 0), new Vector2(x, -12), Print.Ink, 2); DrawLine(new Vector2(x, 0), new Vector2(x + 17, -12), Print.Ink, 1.3f); }
		var r = new Rect2(-2, -12 - high, wide, high);
		DrawRect(r.Grow(2), Print.Paper); DrawRect(r, Print.Ink); DrawRect(r.Grow(-4), Print.Paper, false, 1.3f);
		var foot = -12 - high / 2 + _px * 0.36f;
		var last = Math.Min(_shown, _name.Length);
		for (var i = 0; i < last; i++)
		{
			var swing = i == last - 1 && _swing < 0.7 ? (float)_swing : 9;
			var drop = swing < 0.22f ? -70 * (1 - swing / 0.22f) : 0;
			var turn = swing < 0.7f ? 0.32f * MathF.Exp(-swing * 5) * MathF.Sin(swing * 26) : 0;
			DrawSetTransform(new Vector2(_x[i], foot + drop), turn);
			DrawString(Print.Rye, Vector2.Zero, _name[i].ToString(), HorizontalAlignment.Left, -1, _px, Print.Paper);
		}
		DrawSetTransform(Vector2.Zero);
	}
}

/// <summary>The poles, and as many wires as there have come to be. In 1888 the snow had them down.</summary>
public sealed partial class YearsWires : Prop
{
	private int _arms; private bool _down;
	private static readonly float[] Poles = { 92, 770 };
	private readonly List<TextureRect> _pics = new();
	private double _t, _drawn;
	/// <summary>There's always a bit of a wind, up there: how far down the middle of one has been let.</summary>
	public float Sway(int arm, float off) => Motion.Now == Motion.Level.None ? 0 : 2.6f * MathF.Sin((float)_t * 1.5f + arm * 0.55f + off * 0.03f) + 1.2f * MathF.Sin((float)_t * 0.63f + arm);
	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None || _down) return;
		_t += delta * (Motion.Now == Motion.Level.Less ? 0.5 : 1);
		if (_t - _drawn < 1 / 12.0) return;
		_drawn = _t;
		QueueRedraw();
	}
	public void Set(int arms, bool down)
	{
		if (_arms == arms && _down == down) return;
		(_arms, _down) = (arms, down);
		foreach (var p in _pics) p.QueueFree();
		_pics.Clear();
		for (var i = 0; i < 2; i++)
		{
			var pole = YearsArt.Stand("pole", Poles[i] - 30, 268, 60, 1, 1.5f, 0.1f);
			pole.RotationDegrees = down ? i == 0 ? 11 : -7 : 0;
			for (var k = 0; k < arms; k++) pole.AddChild(YearsArt.Pic("arm", -2, 8 + k * 13, 64, 1, 0, 0));
			AddChild(pole);
			_pics.Add(pole);
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		var ink = new Color(Print.Ink, 0.82f);
		for (var k = 0; k < _arms; k++)
			foreach (var off in new[] { -27f, -16, 16, 27 })
			{
				var y = 31 + k * 13f;
				if (_down)
				{
					// what's left of them
					if (off < 0) Hang(new Vector2(Poles[0] + 46 + off, y + 6), new Vector2(Poles[0] + 150 - off * 3, 268), 30, ink);
					else Hang(new Vector2(Poles[1] - 30 + off, y), new Vector2(1330, y + 60), 60, ink);
					continue;
				}
				Hang(new Vector2(-40, y - 6), new Vector2(Poles[0] + off, y), 9 + Sway(k, off) * 0.5f, ink);
				Hang(new Vector2(Poles[0] + off, y), new Vector2(Poles[1] + off, y), 20 + k * 1.5f + off * 0.05f + Sway(k, off), ink);
				Hang(new Vector2(Poles[1] + off, y), new Vector2(1330, y + 4), 15 + k * 1.2f + Sway(k, off + 40), ink);
			}
	}

	private void Hang(Vector2 a, Vector2 b, float sag, Color ink)
	{
		var p = new Vector2[17];
		for (var i = 0; i < 17; i++) { var f = i / 16f; p[i] = a.Lerp(b, f) + new Vector2(0, sag * 4 * f * (1 - f)); }
		DrawPolyline(p, ink, 1.1f, true);
	}
}

/// <summary>What year it is, on a card that's turned over for the next.</summary>
public sealed partial class YearsPlaque : Control
{
	private int _year, _was;
	private float _f = 1;
	public YearsPlaque() { MouseFilter = MouseFilterEnum.Ignore; Size = new Vector2(132, 62); }
	public void Say(int year) { _year = _was = year; _f = 1; QueueRedraw(); }
	public void Turn(int year) { _was = _year; _year = year; _f = Motion.Now == Motion.Level.None ? 1 : 0; QueueRedraw(); }
	public override void _Process(double delta) { if (_f >= 1) return; _f = Math.Min(1, _f + (float)delta * Math.Max(1, Motion.Rush) / 0.2f); QueueRedraw(); }
	public override void _Draw()
	{
		foreach (var x in new[] { 20f, 112 }) DrawLine(new Vector2(x, 0), new Vector2(x, 12), Print.Ink, 2);
		DrawRect(new Rect2(-2, 8, 136, 50), Print.Paper); DrawRect(new Rect2(0, 10, 132, 46), Print.Ink); DrawRect(new Rect2(3, 13, 126, 40), Kit.White);
		var s = Math.Abs(1 - 2 * _f);
		DrawSetTransform(new Vector2(0, 33), 0, new Vector2(1, Math.Max(0.03f, s)));
		DrawString(Print.Rye, new Vector2(0, 13), (_f < 0.5f ? _was : _year).ToString(), HorizontalAlignment.Center, 132, 34, Print.Ink);
		DrawSetTransform(Vector2.Zero);
		DrawLine(new Vector2(3, 33), new Vector2(129, 33), new Color(Print.Ink, 0.28f), 1);
	}
}
