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
			year >= 1899 && back >= 200 && !g.S.Flags.Contains("y_drop"), shut ? "front_post" : g.S.Flags.Contains("plate") || year >= 1895 ? "front_plate" : "front",
			!works || year < 1893 ? 0 : trade >= 100000 ? 2 : 1, queue, Math.Clamp(1 + (year - 1888) / 2, 1, 7), year >= 1898, year >= 1902 ? 2 : year >= 1896 ? 1 : 0,
			0.42f + (year - 1888) * 0.036f, works ? Math.Clamp((int)(Math.Log10(Math.Max(10, trade)) * 2.4 - 7.5), 1, 8) : large ? 1 : 0, year == 1888);
	}
}

/// <summary>
/// The street outside, from over the road, over the ledger: a year goes by in about a second, with its snow and its leaves, and whatever has been
/// built in it is let down on strings and stays. It goes on by itself: carts, whoever's waiting, and the people who used to come in, older.
/// </summary>
public partial class YearsStreet : Control
{
	public const float High = 316;
	private const float Ground = 250, Walk = 262, Kerb = 300, ShopX = 450, WorksX = 802, Door = 624;

	private static Control Layer() => new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };

	private readonly Game _g;
	private readonly Control _all = Layer(), _far = Layer(), _built = Layer(), _yard = Layer(), _line = Layer(), _walk = Layer(), _road = Layer(), _near = Layer(), _tree = Layer();
	private readonly TextureRect _leaves, _trunk, _gas, _arc, _snow, _drift;
	private readonly ColorRect _dark, _falls;
	private readonly TextureRect _lit;
	private readonly Dictionary<string, Control> _up = new();
	private readonly List<TextureRect> _sacks = new(), _queue = new();
	private readonly List<(TextureRect Pic, Vector2 At)> _hops = new();
	private readonly YearsWires _wires = new();
	private readonly YearsBoard _board;
	private readonly YearsPlaque _plaque;
	private readonly List<Puffs> _smoke = new();
	private readonly List<YearsGoer> _go = new();
	private readonly RandomNumberGenerator _rng = new() { Seed = 1888 };
	private YearsLook _now;
	private double _t, _nextCar = 2.4, _nextWalker = 0.6;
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
		_all.AddChild(_line);
		_all.AddChild(_gas = Cutout.Pic("street_lamp", 836, Walk + 6 - 214, 38, 1, 1.5f, 0.1f));
		_all.AddChild(_arc = YearsArt.Stand("arc", 830, Walk + 6, 62, 1, 1.5f, 0.1f));
		_all.AddChild(_walk);
		_all.AddChild(_snow = TitleArt.Hang(TitleArt.Of("snow_back"), -30, Walk - 26, 1340, 1, 0, 0.1f));
		_all.AddChild(_road);
		_all.AddChild(_drift = YearsArt.Pic("drift", -14, High - 214, 1340, 1, 0, 0.1f));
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
		if (k.Works) all.Add(("works", "comes", () => Add(_yard, YearsArt.Stand("works", WorksX, Ground, 330, 1, 2))));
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
		_trunk.Scale = Vector2.One * k.Tree;
		_leaves.Position = new Vector2(180, Walk + 2 - (190 - 104 + 100) * k.Tree - 100 + 18 * k.Tree);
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

	private void Darken()
	{
		_dark.Visible = _shade > 0.02f;
		_dark.Tell("dark", _shade);
		_lit.Visible = _shade > 0.12f;
		_lit.Modulate = new Color(1, 1, 1, Math.Clamp((_shade - 0.12f) / 0.18f, 0, 1));
	}

	// ---------- who's at the door ----------

	private static readonly string[] Waiting = { "wc_widow_b", "wc_longshoreman_b", "wc_mother_b", "wc_oldman_b", "wc_seamstress_c", "wc_boy", "wc_clerk_b", "wc_widow_c", "wc_driver", "wc_mother_c", "wc_oldman_c", "wc_lady_c", "wc_newcomer", "wc_seamstress_b", "wc_carpenter", "wc_longshoreman_c", "wc_shopgirl" };

	/// <summary>They stand along the pavement, from the door back, and as far as there are any of them.</summary>
	private void Line(YearsLook k)
	{
		while (_queue.Count > k.Queue) { var last = _queue[^1]; _queue.RemoveAt(_queue.Count - 1); _hops.RemoveAll(h => h.Pic == last); last.QueueFree(); }
		while (_queue.Count < k.Queue)
		{
			var i = _queue.Count;
			var cut = Waiting[(i + (_g.S.Books.Count)) % Waiting.Length];
			var tall = cut is "wc_boy" ? 58 : 76 - i * 5 % 7;
			var p = YearsArt.Small(cut, tall, new Vector2(Door - 40 - i * 27, Walk + i % 2 * 3));
			_walk.AddChild(p);
			_queue.Add(p);
			_hops.Add((p, p.Position));
		}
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
		c.At(t, () => { _now = k; _plaque.Turn(k.Year); });
		c.Sound(t, "leaf", -6, 1.1f, at: 90);
		c.Over(t, seconds, f => { if (IsInstanceValid(this)) { _deep = was.Deep ? Math.Max(0, 1 - f * 4) : k.Deep ? 1 : 0; Season(f * 0.62f, was.Deep && f < 0.25f ? was : k); } }, Ease.Even);
		c.At(t + seconds * 0.3f, () => { Kerbside(k); Line(k); Sacks(k.Sacks); });
		c.At(t + seconds * 0.12f, () => { Mail(true); });
		// what's new: one thing after another, and what it takes the place of is gone behind it
		var before = Parts(was).Select(p => p.Id).ToHashSet();
		var fresh = Parts(k).Where(p => !before.Contains(p.Id)).ToList();
		var step = Math.Min(0.16f, seconds * 0.4f / Math.Max(1, fresh.Count));
		for (var i = 0; i < fresh.Count; i++) Raise(c, t + seconds * 0.34f + i * step, fresh[i], Math.Min(0.3f, seconds * 0.4f));
		var gone = before.Where(b => Parts(k).All(p => p.Id != b)).ToList();
		c.At(t + seconds * 0.34f + 0.2f, () => { foreach (var id in gone) if (_up.Remove(id, out var o)) o.QueueFree(); Order(); });
		if (k.Year == 1898) c.Sound(t + seconds * 0.6f, "telephone", -4, at: 900);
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
		c.Over(t, 1.1f, f => { _deep = f; Season(0, _now); }, Ease.Out);
	}

	// ---------- it goes on by itself ----------

	/// <summary>The post goes: a wagon of it, and then two.</summary>
	private void Mail(bool quick)
	{
		if (Motion.Now != Motion.Level.All || _go.Count(g => g.What == "mail") > 1) return;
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
		if (_go.Any(g => g.What != "walker")) return;
		var what = _turn++ % 3;
		if (what == 0) { Mail(false); Sfx.Play("hooves", -12, at: 200); return; }
		if (year >= 1901 && what == 1)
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
		if (Here("ellsworth")) yield return (y < 1890 && Here("thomas") ? "wc_mother_walk" : "wc_seamstress_b", 76, 1);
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
		if (_go.Count(g => g.What == "walker" && g.Row == 1) > 3) return;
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
		if (_t > _nextCar && !Cues.Busy) { _nextCar = _t + _rng.RandfRange(4, 7) * (Motion.Now == Motion.Level.Less ? 2 : 1); Traffic(); }
		if (_t > _nextWalker) { _nextWalker = _t + _rng.RandfRange(1.6f, 3.4f); if (!_now.Deep) Stroll(); }
		foreach (var g in _go) g.Speeds(dt, Cues.Busy ? 1.6f : 1);
		foreach (var g in _go.Where(g => g.Gone).ToList()) { _go.Remove(g); g.QueueFree(); }
		// from one foot to the other
		for (var i = 0; i < _hops.Count; i++)
		{
			var (p, at) = _hops[i];
			if (!IsInstanceValid(p)) continue;
			var beat = (float)(_t * 1.3 + i * 2.31) % 7;
			p.Position = at - new Vector2(0.8f * MathF.Sin((float)_t * 0.8f + i), beat < 1.1f ? Math.Abs(MathF.Sin(beat * 8.5f)) * 1.8f : 0);
			p.Rotation = Mathf.DegToRad(1.3f * MathF.Sin((float)_t * 0.9f + i * 1.7f));
		}
		if (_leaves.Visible) _leaves.RotationDegrees = 1.2f * MathF.Sin((float)_t * 1.1f);
	}

	/// <summary>A rule along the foot of the picture, where the desk begins.</summary>
	private sealed partial class Edge : Prop
	{
		public override void _Draw() => DrawRect(new Rect2(0, High - 4, 1280, 4), Print.Ink);
	}
}

/// <summary>Something that goes along the street from one side to the other.</summary>
public sealed partial class YearsGoer : Control
{
	public string What { get; }
	private readonly Control _pic;
	private readonly float _foot, _speed, _bob;
	private double _t;
	public float Feet { get; set; }
	public int Row { get; init; }
	public bool Gone { get; private set; }
	public bool Still { set { if (value) Place(0); } }
	public YearsGoer(string what, Control pic, float foot, float speed, float bob)
	{
		(What, _pic, _foot, _speed, _bob) = (what, pic, foot, speed, bob);
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(pic);
		pic.PivotOffset = new Vector2(pic.Size.X / 2, pic.Size.Y);
	}
	public void Speeds(float dt, float hurry)
	{
		_t += dt * hurry;
		Feet += _speed * dt * hurry;
		Place(MathF.Sin((float)_t * (What == "walker" ? 7.4f : 11)));
		if (_speed > 0 ? Feet - _pic.Size.X > 1300 : Feet + _pic.Size.X < -20) Gone = true;
	}
	private void Place(float s)
	{
		_pic.Position = new Vector2(_speed > 0 ? Feet - _pic.Size.X : Feet, _foot - _pic.Size.Y - _bob * Math.Abs(s));
		_pic.RotationDegrees = What == "walker" ? 2.6f * s : 0.3f * s;
	}
}

/// <summary>The name over the shop, on the board that was made for it.</summary>
public sealed partial class YearsBoard : Prop
{
	private readonly string _name;
	public YearsBoard(string name) => _name = name;
	public override void _Draw()
	{
		var px = 17;
		while (px > 9 && Print.Rye.GetStringSize(_name, HorizontalAlignment.Left, -1, px).X > 316) px--;
		DrawString(Print.Rye, new Vector2(6, 20.5f), _name, HorizontalAlignment.Center, 328, px, Print.Ink);
	}
}

/// <summary>And over the works, on a frame on the roof: what it's called. There came to be more of it than there was roof.</summary>
public sealed partial class YearsSign : Prop
{
	private readonly string _name; private readonly bool _large;
	public YearsSign(string name, bool large) { _name = name; _large = large; Size = new Vector2(large ? 700 : 322, large ? 66 : 44); }
	public override void _Draw()
	{
		var high = _large ? 52f : 32;
		var wide = _large ? 760f : 322;
		for (var x = 10f; x < wide; x += 34) { DrawLine(new Vector2(x, 0), new Vector2(x, -12), Print.Ink, 2); DrawLine(new Vector2(x, 0), new Vector2(x + 17, -12), Print.Ink, 1.3f); }
		var r = new Rect2(-2, -12 - high, wide, high);
		DrawRect(r.Grow(2), Print.Paper); DrawRect(r, Print.Ink); DrawRect(r.Grow(-4), Print.Paper, false, 1.3f);
		var px = _large ? 45 : 25;
		if (!_large) while (px > 11 && Print.Rye.GetStringSize(_name, HorizontalAlignment.Left, -1, px).X > wide - 26) px--;
		DrawString(Print.Rye, new Vector2(12, -12 - high / 2 + px * 0.36f), _name, _large ? HorizontalAlignment.Left : HorizontalAlignment.Center, _large ? -1 : wide - 26, px, Print.Paper);
	}
}

/// <summary>The poles, and as many wires as there have come to be. In 1888 the snow had them down.</summary>
public sealed partial class YearsWires : Prop
{
	private int _arms; private bool _down;
	private static readonly float[] Poles = { 92, 770 };
	private readonly List<TextureRect> _pics = new();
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
				Hang(new Vector2(-40, y - 6), new Vector2(Poles[0] + off, y), 9, ink);
				Hang(new Vector2(Poles[0] + off, y), new Vector2(Poles[1] + off, y), 20 + k * 1.5f + off * 0.05f, ink);
				Hang(new Vector2(Poles[1] + off, y), new Vector2(1330, y + 4), 15 + k * 1.2f, ink);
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
