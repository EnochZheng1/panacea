using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The shop, as it stands in this game: the window and the street, the shelves, the door and its bell, whoever's waiting, and
/// whoever's at the counter. It's put up once, stays up behind whatever screen is on, and is only dressed again when something has
/// changed. The rules have always run before any of this moves.
/// </summary>
public partial class Shop : StageSet
{
	private const float Bay = 33.6f;
	private static readonly Vector2 Sill = new(1044, 474);
	private static readonly Vector2 Landing = new(520, 566), Given = new(332, 566), Drawer = new(1196, 522);

	private Game? _g;
	private string _dressed = "", _month = "";
	private Weather _sky = Weather.Fair;
	private bool _electric;

	// the wall
	private readonly TextureRect _muntins, _leaf, _bell, _lampPic, _stove, _bolt;
	private readonly Control _shelf = Layer(), _sills = Layer(), _hung = Layer(), _panes = Layer(), _left = Layer();
	private Lettering? _sign;
	private readonly Blind _blind;
	private readonly Fire _fire;
	private readonly TextureRect _flowers;
	private readonly Clock _clock = new();
	private readonly Calendar _calendar = new();
	private readonly Bits _bits = new();
	private readonly (TextureRect? Pic, string Kind)[] _bays = new (TextureRect?, string)[28];
	// the floor
	private readonly Control _queueOn = Layer(), _cat = Layer();
	private readonly List<Guest> _queue = new();
	private Puppet? _death;
	// the counter
	private readonly Control _pots = Layer(), _stills = Layer(), _things = Layer(), _moving = Layer();
	private readonly Puffs _steam = new(), _steam2 = new(0.9f);
	private readonly TextureRect _till, _drawer, _catBody, _catHead, _catUp, _catTail;
	private readonly Flag _flag = new() { Visible = false };
	private readonly RandomNumberGenerator _rng = new();

	private double _t, _rang = 99, _slammed = 99, _shaken = 99, _flick = 5, _ear = 99, _up = 99;
	private float _open, _ajar, _slam = 1, _way;
	/// <summary>Somebody's standing in it.</summary>
	private bool _held;
	private double _shift = 6;

	private static Control Layer() => new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>Whoever is at the counter.</summary>
	public Guest? Caller { get; private set; }
	public IReadOnlyList<Guest> Queue => _queue;
	public bool Shut { get; private set; }

	// ---------- it's put up once ----------

	private static Shop? _the;
	/// <summary>Whether there's one, and it's what is to be seen.</summary>
	public static bool Up => _the != null && IsInstanceValid(_the) && _the.Visible;

	/// <summary>The shop behind the game's screens, put up if there isn't one, and shown.</summary>
	public static Shop For(YearMain main)
	{
		if (_the == null || !IsInstanceValid(_the) || _the.GetParent() != main)
		{
			_the = new Shop();
			main.AddChild(_the);
			// over the bare paper, and under the screens
			main.MoveChild(_the, main.GetChildren().TakeWhile(c => c is not ColorRect).Count() + 1);
		}
		_the.Visible = true;
		_the.ProcessMode = ProcessModeEnum.Inherit;
		return _the;
	}

	public Shop() : base("shop")
	{
		_rng.Randomize();
		Street = new Street();
		Street.Rumbled += () => _shaken = -1.6;
		Plane(Depth.Street).AddChild(Street);

		var wall = Plane(Depth.Wall);
		wall.AddChild(_panes);
		wall.AddChild(Cutout.Pic("shop_wall", -20, 0, 1320, 1, 0, 0.1f));
		wall.AddChild(_muntins = Cutout.Pic("shop_muntins", 40, 82, 384, 1, 0, 0.1f));
		wall.AddChild(_hung);
		wall.AddChild(_sills);
		for (var i = 0; i < 2; i++) wall.AddChild(Cutout.Pic("shop_shelf", 444, 126 + i * 74, 492, 1, 0, 0.1f));
		wall.AddChild(_shelf);
		wall.AddChild(_calendar);
		wall.AddChild(_clock);
		// the door hangs on its left
		wall.AddChild(_leaf = Cutout.Pic("shop_door", 976, 129, 136, 1, 0, 0.1f));
		_blind = new Blind(102, 192) { Position = new Vector2(17, 16), Down = 0, Visible = false };
		_leaf.AddChild(_blind);
		_leaf.AddChild(Cutout.Pic("bolt_plate", 60, 210, 74, 1, 0, 0));
		_leaf.AddChild(_bolt = Cutout.Pic("bolt", 74, 214, 56, 1, 0, 0));
		_bell = Cutout.Pic("shop_bell", 1046, 82, 62, 1, 1, 0.1f);
		_bell.PivotOffset = new Vector2(4, 4);
		wall.AddChild(_bell);
		wall.AddChild(_bits);
		wall.AddChild(_left);
		_lampPic = Cutout.Pic("shop_lamp", 904, 58, 80, 1, 1.5f, 0.1f);
		_lampPic.PivotOffset = new Vector2(40, 0);

		var room = Plane(Depth.Room);
		room.AddChild(_pots);
		room.AddChild(_steam2); _steam2.Visible = false;
		room.AddChild(_stove = Cutout.Pic("shop_stove", 1164, 40, 120, 1, 2, 0.1f));
		room.AddChild(_fire = new Fire(new Rect2(1205, 393, 38, 24), 5));
		room.AddChild(_flowers = Cutout.Pic("flowers", 1200, 270, 46, 1, 2, 0.1f));
		room.AddChild(_queueOn);
		room.AddChild(_things2);
		// it's hung over the floor, in front of the wall, and lit from inside
		Plane(Depth.Dark).AddChild(_lampPic);
		HangFlame(_lampPic, new Vector2(40, 78));
		Panes(new Rect2(40, 82, 384, 336), new Rect2(994, 94, 100, 241));

		var counter = Plane(Depth.Counter);
		counter.AddChild(_stills);
		_stills.AddChild(Cutout.Pic("still", -52, 356, 214, 1, 3.5f, 0.1f));
		_steam.Position = new Vector2(24, 366);
		_stills.AddChild(_steam);
		counter.AddChild(Cutout.Pic("shop_counter", -20, 538, 1320, 1, 0, 0));
		counter.AddChild(_things);
		_catTail = Cutout.Pic("cat_tail", 1012, 496, 104, 1, 2, 0.8f); _catTail.PivotOffset = new Vector2(62, 52);
		_catBody = Cutout.Pic("cat_body", 1012, 496, 104, 1, 2, 0.8f); _catBody.PivotOffset = new Vector2(50, 56);
		_catHead = Cutout.Pic("cat_head", 1012, 496, 104, 1, 2, 0.8f); _catHead.PivotOffset = new Vector2(22, 48);
		_catUp = Cutout.Pic("cat_up", 1012, 494, 104, 1, 2, 0.8f); _catUp.PivotOffset = new Vector2(22, 48); _catUp.Visible = false;
		foreach (var p in new[] { _catTail, _catBody, _catHead, _catUp }) _cat.AddChild(p);
		counter.AddChild(_cat);
		counter.AddChild(_moving);
		_flag.Position = new Vector2(1196, 439);
		counter.AddChild(_flag);
		counter.AddChild(_till = Cutout.Pic("till", 1132, 440, 128, 1, 3, 0.1f));
		counter.AddChild(_drawer = Cutout.Pic("till_drawer", 1152, 511, 88, 1, 0, 0.1f));
	}

	// ---------- dressing it ----------

	/// <summary>Another game, or none: nobody who was in it is.</summary>
	private void Empty()
	{
		Shut = _night = false;
		// (some of them may not have come in yet)
		foreach (var q in _queue) if (IsInstanceValid(q.P) && !q.P.IsInsideTree()) q.P.Free();
		Kit.Clear(_queueOn); _queue.Clear(); _death = null;
		_dimmed = false; _aside = 0; Aside();
		if (Caller != null) { if (IsInstanceValid(Caller.P)) { if (Caller.P.IsInsideTree()) Caller.P.QueueFree(); else Caller.P.Free(); } Caller = null; }
		Kit.Clear(Plane(Depth.Front));
		Kit.Clear(_moving); _bought = null;
		_held = _stays = false;
		foreach (var w in _ward) if (IsInstanceValid(w.P)) w.P.QueueFree();
		_ward.Clear(); _down.Clear(); Kit.Clear(_things);
		if (_sitter != null) Unseat();
		Kit.Clear(Street!.Doorway);
	}

	/// <summary>The shop as the books have it: stock, coppers, plate glass, the season, and what people have left there.</summary>
	public void Dress(Game g)
	{
		if (_g != g) { Empty(); _g = g; _dressed = _month = ""; }
		// (the last pages of 1906 are the January after, though the books are at the same month)
		var month = $"{g.S.Month}|{MonthOf(g)}|{g.Year}|{Lang.Code}";
		if (month != _month)
		{
			_month = month;
			_sky = Weather.For(MonthOf(g), g.Seed);
			var m = Weather.Season(MonthOf(g));
			_electric = g.Year == 1906;
			// (it's on the glass: over the street, under the bars)
			Letter(g.Fill(T("DR. {dr}")).ToUpperInvariant());
			var warm = m is >= 5 and <= 9;
			_fire.Visible = !warm; _flowers.Visible = warm;
			_ajar = _sky.Sky == Sky.Heat ? 1 : 0;
			_open = Math.Max(_open, _ajar);
			_calendar.Month = m;
			// the day he's coming is ringed, from October
			_calendar.Ring = g.Year == 1885 && m >= 10 && g.S.Debt > 0;
			Street!.Inside = IsIn;
			Street!.People(About(g), Weather.StableHash(g.Seed) + g.S.Month);
			Kit.Clear(_hung);
			switch (m)
			{
				case 12: _hung.AddChild(Cutout.Pic("wreath", 197, 164, 70, 1, 2, 0.1f)); break;
				case 7: _hung.AddChild(Cutout.Pic("flags", 150, 366, 160, 1, 2, 0.1f)); break;
				case 10 or 11: _hung.AddChild(Cutout.Stand("pumpkin", 42, new Vector2(350, 430), 1, 2, 0.1f)); break;
			}
		}
		var plate = g.S.Flags.Contains("plate") || g.Year == 1906;
		_muntins.Visible = !plate;
		_clock.Visible = g.S.Flags.Contains("clock_shop") || g.S.Flags.Contains(g.Year < 1888 ? "clock" : "z_clock");
		var busy = _busy = 17f * (plate || g.S.Flags.Contains("boards") ? 2 : 1) * (g.S.Talk > 45 ? 0.6f : 1);
		Street!.Busy(busy);
		Seat(g);
		var now = $"{g.S.Month}|{plate}|{g.S.Bought.Count}|{string.Join(",", g.S.Remedies.Select(r => r.Made))}|{g.S.Flags.Contains("sign")}";
		if (now == _dressed) return;
		_dressed = now;
		var pots = g.S.Bought.Contains("copper3") ? 3 : g.S.Bought.Contains("copper") || g.Capacity > Game.OneCopper ? 2 : 1;
		_steam2.Visible = pots > 1;
		// (they stand behind whoever's at the counter)
		Kit.Clear(_pots);
		for (var i = pots - 1; i > 0; i--) _pots.AddChild(Cutout.Pic("still", -60 + 44 * i, 356 - 44 * i, 200 - 14 * i, 0.8f - 0.14f * i, 2.5f, 0.1f));
		_steam2.Position = new Vector2(48, 318);
		Stock(g);
	}

	/// <summary>The month that it looks like: an edition of 1886 that's two months long is served in the first of them.</summary>
	// (the last of it, when the label's been printed and somebody reads it, is the January after)
	private static int MonthOf(Game g) => g.Year is 1886 or 1887 ? g.S.Month - 1 : g.Year == 1906 && g.S.Phase is Phase.Reader or Phase.Closed ? g.S.Month + 7 : g.S.Month;

	/// <summary>Whoever the player knows, and hasn't seen this month, goes by. The dead don't.</summary>
	private static IEnumerable<string> About(Game g) => g.C.Cast.Where(c => c.Id is not ("thomas" or "stranger") && c.Year <= g.Year && g.S.People.TryGetValue(c.Id, out var p) && p.Alive && p.Visits > 0 && !g.S.Queue.Any(q => g.C.SceneBy[q].Who == c.Id)).Select(c => c.Cut).Take(3);

	private static string Plain(string kind) => kind switch { "syrup" => "wc_bottle_syrup_plain", "bitters" => "wc_bottle_bitters_plain", _ => "wc_bottle_panacea_plain" };
	private static float Small(string kind) => kind switch { "syrup" => 50, "bitters" => 56, _ => 60 };
	private static float Large(string kind) => kind switch { "syrup" => 98, "bitters" => 110, _ => 118 };
	private static Vector2 AtBay(int i) => new(472 + i % 14 * Bay, 133 + i / 14 * 74);

	/// <summary>The shelves fill as the trade does: what's on them went by the dozen last month.</summary>
	private void Stock(Game g)
	{
		var kinds = g.S.Remedies.Where(r => r.Made && !r.Powder).Select(r => r.Id).ToList();
		var book = g.S.Books.LastOrDefault();
		var all = Math.Clamp(9 + (book?.Bottles ?? 0) / 11, 9, 28);
		if (g.Year > 1885) all = Math.Max(all, Math.Min(28, g.Capacity));
		if (g.Year == 1906) all = 28;
		var want = new string[28];
		var much = new Dictionary<string, int>();
		foreach (var k in kinds)
		{
			var share = book == null || book.By.Count == 0 || book.By.Values.Sum() == 0 ? k == kinds[0] ? 1f : 0.35f : Math.Max(0.2f, book.By.GetValueOrDefault(k) / (float)book.By.Values.Sum());
			var sold = g.S.Sales.Count(s => s.Month == g.S.Month && s.Remedy == k);
			much[k] = Math.Max(3, (int)MathF.Round(all * share) - sold);
		}
		if (kinds.Count > 0)
		{
			var first = kinds.Contains("panacea") ? "panacea" : kinds[0];
			var most = kinds.Count == 1 ? 28 : 14;
			for (var i = 0; i < Math.Min(most, much[first]); i++) want[i] = first;
			if (kinds.Contains("syrup") && first != "syrup") for (var i = 0; i < Math.Min(kinds.Contains("bitters") ? 8 : 14, much["syrup"]); i++) want[14 + i] = "syrup";
			if (kinds.Contains("bitters") && first != "bitters") for (var i = 0; i < Math.Min(5, much["bitters"]); i++) want[27 - i] = "bitters";
		}
		for (var i = 0; i < 28; i++)
		{
			if (_bays[i].Kind == want[i] && (_bays[i].Pic != null) == (want[i] != null)) continue;
			_bays[i].Pic?.QueueFree();
			_bays[i] = (null, want[i] ?? "");
			if (want[i] == null) continue;
			var b = Cutout.Stand(Plain(want[i]), Small(want[i]), AtBay(i), 1, 1, 0.1f);
			_shelf.AddChild(b);
			_bays[i].Pic = b;
		}
		// and two or three of them in the window, for the street
		Kit.Clear(_sills);
		if (HasTheWindow(g)) { _sills.AddChild(_milk = new Boil()); return; }
		_milk = null;
		var row = new[] { 66f, 400f, 98f, 370f, 128f, 340f };
		var n = Math.Min(6, kinds.Count * 2 * (g.S.Flags.Contains("plate") ? 2 : 1));
		for (var i = 0; i < n; i++) { var k = kinds[(i / 2) % kinds.Count]; _sills.AddChild(Cutout.Stand(Plain(k), Small(k) * 0.97f, new Vector2(row[i], 427), 0.92f, 2.5f, 0.1f)); }
	}

	/// <summary>The hour, and the weather, for whoever is at the counter.</summary>
	public void Hour(Game g, Staging? how = null, bool now = false)
	{
		var sky = how?.Weather ?? _sky;
		Street!.Set(sky);
		var hour = how?.Hour ?? HourAt(MonthOf(g), g.S.At, g.S.Queue.Count);
		Light(hour, MonthOf(g), sky, _electric, now);
		var lies = sky.Snowing ? sky.Sky == Sky.Blizzard ? 150 : 30 - 20 * (g.S.Queue.Count > 1 ? g.S.At / (float)(g.S.Queue.Count - 1) : 0) : 0;
		Street.Lies(lies);
	}

	// ---------- the door ----------

	private void DoorOpens(bool bell = true)
	{
		_way = 1;
		Sfx.Play("door_open", at: 1160);
		if (_sky.Snowing) Sfx.Play("door_gust", at: 1160);
		// as much of the street as gets in with them
		Sfx.Lift(9, 0.12f);
		// the first of the morning is let ring; after that it's only the bell
		if (bell) { _rang = 0; Sfx.Play("door_bell", _bells++ == 0 ? 0 : -4, at: 1160); _ear = 0; }
		if (Street is { } && _sky.Snowing) _bits.Throw(12, new Vector2(1090, 300), new Vector2(930, 420), 120);
	}
	private void DoorShuts(float hard = 1)
	{
		_way = 0; _slam = hard;
		Sfx.Play("door_shut", hard > 1.5f ? 4 : 0, pitch: hard > 1.5f ? 0.85f : 1, at: 1160);
		Sfx.Lift(0, 0.25f);
		_slammed = 0; _shaken = 0;
		if (hard > 1.5f) Knock(3);
	}

	/// <summary>The bell over the door goes.</summary>
	public void Bell() { _rang = 0; Sfx.Play("door_bell", -4); }
	private int _bells;

	// ---------- people ----------

	/// <summary>Has somebody stand on a plane, at a place, at once.</summary>
	private static void Put(Puppet p, Control on, Vector2 feet, float tall, int index = -1)
	{
		if (p.GetParent() != on) { p.GetParent()?.RemoveChild(p); on.AddChild(p); }
		if (index >= 0) on.MoveChild(p, index);
		p.Walk(feet, tall, 0);
	}

	private Guest Make(SceneDef s, float tone, float halo)
	{
		var g = _g!;
		var cut = Guest.CutOf(g, s);
		var how = Staging.Of(s.Id);
		var b = Body.Of(g, s.Who);
		if (how.Life is { } l) b = b with { Life = l, Lids = Math.Max(b.Lids, l < 0.8f ? 0.3f : 0) };
		var p = new Puppet(Guest.OnFoot(cut), 300, Sill, tone) { Halo = halo, Life = b.Life, Lids = b.Lids, Tremor = Motion.Boils ? b.Tremor : 0 };
		var one = new Guest { Scene = s.Id, Who = s.Who, Cut = cut, P = p, Body = b, NextCough = _rng.RandfRange(12, 30), Phase = _rng.Randf() * 6 };
		if (s.Id == "s_label") p.AddChild(new Sash());
		// (he doesn't walk: he's carried, and it's a chair that's set down)
		if (cut == Carried) return one;
		p.Step += () => { if (Visible) Sfx.Play(_sky.Snowing && p.GetParent() == Street!.Doorway ? "steps_snow" : Heard.Feet(cut), Math.Min(0, (p.Tall - 456) / 40)); };
		return one;
	}

	/// <summary>The places by the door, for so many: where, how near, and whether there's room for all of them inside.</summary>
	private (float X, float Tone, float Y)[] Places(int n)
	{
		// (with somebody in the chair by the stove, they stand over to the left of it)
		var x = _sitter != null ? n <= 3 ? new[] { 992f, 1066, 1134 } : n == 4 ? new[] { 984f, 1040, 1094, 1146 } : new[] { 980f, 1024, 1068, 1110, 1150 } : n <= 3 ? new[] { 1006f, 1100, 1196 } : n == 4 ? new[] { 1002f, 1084, 1166, 1240 } : new[] { 1000f, 1064, 1128, 1190, 1246 };
		return x.Select((v, i) => (v, Math.Max(0.5f, 0.84f - i * 0.08f), 522f - i % 2 * 5)).ToArray();
	}

	/// <summary>In through the door: they're seen in it, and then they're in the room.</summary>
	private void ThroughTheDoor(Cues c, float t, Guest one, Action into)
	{
		c.At(t, () => { Put(one.P, Street!.Doorway, Sill - Street.DoorAt + new Vector2(-96, 6), Guest.Out(one.Cut)); one.P.Tone = 0.8f; });
		c.Walk(t, one.P, Sill - Street.DoorAt + new Vector2(0, 2), Guest.Out(one.Cut), 0.26f);
		c.At(t + 0.26f, into);
	}

	/// <summary>
	/// The next one comes up to the counter, whoever was there goes, and the rest move up one. What's returned is when they've got
	/// there. A scene that goes on with the same person moves nobody.
	/// </summary>
	public float NextUp(Cues c, SceneDef s, Staging how, IReadOnlyList<SceneDef> waiting)
	{
		var g = _g!;
		var cut = Guest.CutOf(g, s);
		// (the last pages of 1906 come on in the same screen: it's January by then, on the wall and in the street)
		if (g.S.Phase == Phase.Reader) Dress(g);
		Hour(g, how);
		CameIn = 0;
		if (Caller is { } same && (same.Scene == s.Id || s.Follow && same.Who == s.Who))
		{
			// the same person, going on: they may have sat down
			same.Scene = s.Id;
			if (same.Cut != cut) { same.Cut = cut; SitDown(c, 0, same); }
			Line(c, 0, waiting, false);
			return 0.1f;
		}
		// (those who came in with the hat have given it)
		TheWardGoes(c, 0);
		var gone = Caller;
		Caller = null;
		// the flag on the till goes down for the next of them
		_flagDown = true;
		if (gone != null) { if (_stays && gone.Who == "bradford") ToTheChair(c, 0, gone); else Leave(c, 0, gone); }
		_stays = false;
		if (Guest.Nobody(cut)) { Line(c, 0.2f, waiting, false); return 0.2f; }

		var one = _queue.FirstOrDefault(q => q.Scene == s.Id);
		var (feet, tall) = Guest.At(Guest.OnFoot(cut));
		var front = Plane(Depth.Front);
		var morning = one == null && _queue.Count == 0 && gone == null;
		// the first thing in the day: the rest of them have still to come in
		var first = morning && g.S.At == 0 && g.S.Visiting == null;
		var t = 0.05f;
		float there;
		// from a save, or from the counter's own side of an afternoon: they're standing there
		if (morning && g.S.At > 0 && g.S.Visiting == null) how = how with { Enter = "there" };
		if (one != null) { _queue.Remove(one); }
		else one = Make(s, 1, 4.5f);
		if (_sitter != null && s.Who == "bradford") { Put(one.P, _queueOn, ByTheStove, Guest.Back("wc_widow")); Unseat(); }
		one.P.TalksWith = false;
		if (how.Hold is { } held) one.P.Hold(Held(held), High(held) * one.P.Tall / tall);
		Caller = one;
		var seconds = one.Body.Walk * Guest.Pace(how.Gait);
		var shy = how.StopShort ?? one.Body.Short;
		// (a big man with something in his hand would have it behind his own words)
		if (how.Hold != null && one.P.Size.X * tall / one.P.Tall > 200) shy -= 46;
		var stop = feet + new Vector2(shy, 0);
		_stand = (stop, tall);

		if (how.Enter == "there") { Put(one.P, front, stop, tall); Forward(one); there = 0.05f; }
		else if (how.Enter is "doorway" or "peek" && one.P.GetParent() != _queueOn)
		{
			// no farther than the door; or only a head, round it
			c.At(0.1f, () => DoorOpens(how.Bell));
			c.At(0.14f, () => Put(one.P, Street!.Doorway, how.Enter == "peek" ? new Vector2(166, 392) : Sill - Street.DoorAt + new Vector2(-96, 6), Guest.Out(cut)));
			if (how.Enter == "peek") c.Over(0.14f, 0.3f, f => { one.P.PivotOffset = new Vector2(one.P.Size.X / 2, one.P.Size.Y); one.P.RotationDegrees = -19 * f; }, Ease.Back);
			else c.Walk(0.14f, one.P, Sill - Street.DoorAt + new Vector2(0, 8), Guest.Out(cut) * 1.1f, 0.34f);
			_held = true;
			_unbolted = false;
			Line(c, 0.5f, waiting, first);
			return 0.5f;
		}
		else if (how.Enter is "mine" or "back_lane")
		{
			// from the back of the shop: they're on this side of it
			Put(one.P, front, new Vector2(-150, feet.Y + 20), tall * 1.03f);
			c.Walk(t, one.P, stop, tall, seconds);
			there = t + seconds;
		}
		else if (cut == Carried)
		{
			there = CarriedIn(c, t, one, stop, tall, one.P.IsInsideTree() && one.P.GetParent() == _queueOn, how.Bell);
		}
		else if (one.P.IsInsideTree() && one.P.GetParent() == _queueOn)
		{
			// out of the queue, and up
			c.At(t, () => { Put(one.P, front, one.P.Feet, one.P.Tall); one.P.Tone = 1; one.P.Halo = 4.5f; });
			c.Walk(t, one.P, stop, tall, seconds);
			there = t + seconds;
		}
		else
		{
			// past the window first, so that they're seen coming; then the door
			t = morning ? 0 : 0.1f;
			// (whoever was on the step has been seen already)
			var seen = _unbolted; _unbolted = false;
			if (!seen) c.At(t, () => Street!.Pass(cut, false, Motion.S(0.8f)));
			var at = t + (seen ? 0.24f : 0.5f);
			CameIn = at;
			c.At(at, () => DoorOpens(how.Bell));
			var fills = how.Gait == "fill" || how.Enter is "peek" or "doorway";
			ThroughTheDoor(c, at + 0.05f, one, () => { });
			if (fills) c.Walk(at + 0.34f, one.P, Sill - Street.DoorAt + new Vector2(0, 8), Guest.Out(cut) * 1.12f, 0.2f);
			var go = at + (fills ? 0.95f : 0.34f);
			c.At(go, () => { Put(one.P, front, Sill + new Vector2(0, 8), Guest.Back(cut)); one.P.Tone = 1; one.P.Halo = 4.5f; });
			c.Walk(go, one.P, stop, tall, seconds * 1.12f);
			there = go + seconds * 1.12f;
			// in backward, looking where he's been
			if (how.Enter == "backward") c.At(go + 0.02f, () => one.P.Left = false);
			c.At(go + 0.25f + waiting.Count * 0.24f, () => DoorShuts());
			if (morning) { Line(c, go + 0.2f, waiting, true); Settle(c, there, one); return there; }
		}
		Settle(c, there, one);
		_unbolted = false;
		if (first && waiting.Count > 0) { c.At(0.24f, () => DoorOpens()); c.At(0.6f + waiting.Count * 0.24f, () => DoorShuts()); }
		Line(c, 0.3f, waiting, first);
		return there;
	}

	/// <summary>Where whoever's being talked to will stand, when they've got there.</summary>
	private (Vector2 Feet, float Tall) _stand;
	private float _busy = 17;

	private static void Forward(Guest one) { one.P.Left = false; one.P.Look(new Vector2(1, 0)); }

	/// <summary>They come to a stand: they look at you. Whoever's to have the chair sits down on it.</summary>
	private static void Settle(Cues c, float t, Guest one) { c.At(t, () => { if (IsInstanceValid(one.P)) Forward(one); }); if (one.Cut != one.P.Cut) SitDown(c, t, one); }

	/// <summary>The same person, sitting: they go down a little, and there's a chair under them.</summary>
	private static void SitDown(Cues c, float t, Guest one)
	{
		var (feet, tall) = Guest.At(one.Cut);
		// (from where they'll have got to, that is, and not from where they are now)
		var up = Guest.At(Guest.OnFoot(one.Cut));
		c.Walk(t, one.P, up.Feet + new Vector2(0, 26), up.Tall, 0.12f);
		c.At(t + 0.13f, () => { if (!IsInstanceValid(one.P)) return; one.P.Swap(one.Cut); one.P.Walk(feet, tall, 0); Forward(one); });
		c.Sound(t + 0.12f, "chair", at: 240);
	}

	/// <summary>Those who are waiting close up, one after another, and the last of them last; whoever isn't here yet comes in.</summary>
	private void Line(Cues c, float t, IReadOnlyList<SceneDef> waiting, bool arriving)
	{
		var g = _g!;
		// there's room for five in here. The rest are on the step
		// (and whoever's carried isn't stood in a queue)
		var inside = waiting.Where(w => !(_sitter != null && w.Who == "bradford") && Guest.CutOf(g, w) != Carried).Take(5).ToList();
		var places = Places(inside.Count);
		foreach (var q in _queue.Where(q => inside.All(w => w.Id != q.Scene)).ToList()) { _queue.Remove(q); q.P.QueueFree(); }
		var still = _queue.Count == 0 && !arriving;
		var order = new List<Guest>();
		for (var i = 0; i < inside.Count; i++)
		{
			var s = inside[i];
			var (x, tone, y) = places[i];
			var q = _queue.FirstOrDefault(o => o.Scene == s.Id);
			var tall = Guest.Back(Guest.CutOf(g, s)) * (1 - i * 0.008f);
			var to = new Vector2(x, y);
			if (q == null)
			{
				q = Make(s, tone, 3);
				var one = q;
				if (still) { Put(one.P, _queueOn, to, tall); one.P.Left = i % 2 == 0; }
				else
				{
					var at = t + i * 0.24f;
					ThroughTheDoor(c, at, one, () => { Put(one.P, _queueOn, Sill + new Vector2(0, 10), Guest.Back(one.Cut)); one.P.Tone = tone; });
					c.Walk(at + 0.27f, one.P, to, tall, 0.4f);
				}
			}
			else if (q.P.Feet.DistanceTo(to) > 3)
			{
				var one = q;
				c.Walk(t + i * 0.09f, one.P, to, tall, 0.35f, () => one.P.Tone = tone);
				if (i == 0) c.Sound(t, "shuffle", at: 1100);
			}
			order.Add(q);
		}
		_queue.Clear();
		_queue.AddRange(order);
		// whoever's in front is drawn over whoever's behind them
		c.At(t + 0.02f, Stack);
		if (still) Stack();
		Stalk(c, t, inside.Count, places);
	}

	private void Stack()
	{
		for (var i = _queue.Count - 1; i >= 0; i--) if (_queue[i].P.GetParent() == _queueOn) _queueOn.MoveChild(_queue[i].P, -1);
		if (_death != null && _death.GetParent() == _queueOn) _queueOn.MoveChild(_death, 0);
	}

	/// <summary>He waits his turn, like anybody.</summary>
	private void Stalk(Cues c, float t, int before, (float X, float Tone, float Y)[] places)
	{
		if (_g is not { Stalked: true }) { _death?.QueueFree(); _death = null; return; }
		var x = before == 0 ? 1100 : Math.Min(1244, places[before - 1].X + 72);
		if (_death == null) { _death = new Puppet("wc_death", 330, new Vector2(x, 526), 0.46f) { Halo = 3, Life = 0.4f }; _queueOn.AddChild(_death); _queueOn.MoveChild(_death, 0); }
		else c.Walk(t + 0.5f, _death, new Vector2(x, 526), 330, 0.6f);
	}

	/// <summary>Whoever was at the counter goes: behind the others, and out.</summary>
	private void Leave(Cues c, float t, Guest one)
	{
		var pace = Math.Clamp(one.Body.Walk / 0.75f, 0.9f, 1.5f);
		var p = one.P;
		p.Talking = false;
		if (!IsInstanceValid(p) || !p.IsInsideTree()) { p.QueueFree(); return; }
		if (p.GetParent() == Street!.Doorway)
		{
			// he never came in
			c.Walk(t, p, new Vector2(200, 392), p.Tall, 0.3f);
			c.At(t + 0.3f, () => { p.QueueFree(); _held = false; DoorShuts(); });
			return;
		}
		if (one.Cut == Carried) { CarriedOut(c, t, one); return; }
		if (p.Cut != Guest.OnFoot(one.Cut)) c.At(t, () => { p.Swap(Guest.OnFoot(one.Cut)); p.Walk(Guest.At("wc_widow").Feet, Guest.At("wc_widow").Tall, 0); });
		c.At(t, () => { Put(p, _queueOn, p.Feet, p.Tall, 0); p.Tone = 0.9f; p.Halo = 3; });
		var bought = _bought != null;
		if (bought) { TakeUp(c, t, one); t += 0.1f; }
		c.Walk(t, p, Sill + new Vector2(0, 8), Guest.Back(one.Cut), 0.9f * pace);
		Out(c, t + 0.9f * pace, one, 1);
	}

	private void Out(Cues c, float at, Guest one, float hard)
	{
		var p = one.P;
		var left = _rng.Randf() < 0.55f;
		c.At(at - 0.16f, () => { _held = false; DoorOpens(); });
		c.At(at, () => { Put(p, Street!.Doorway, Sill - Street.DoorAt + new Vector2(0, 4), Guest.Out(one.Cut)); p.Tone = 0.78f; });
		c.Walk(at, p, Sill - Street.DoorAt + new Vector2(left ? -130 : 150, 8), Guest.Out(one.Cut) * 0.97f, 0.36f);
		c.At(at + 0.36f, () =>
		{
			p.QueueFree();
			// and past the window, if that's their way home
			if (left) Street!.Pass(one.Cut, true, 3.4f * Math.Clamp(one.Body.Walk, 0.7f, 1.4f));
		});
		c.At(at + (hard > 1.5f ? 0.3f : 0.4f), () => DoorShuts(hard));
	}

	/// <summary>The one who won't wait: looks at the clock, turns, and goes, and the door is shut harder than it need be. The others look round.</summary>
	public void WalksOut(Cues c, float t, string who)
	{
		var one = _queue.LastOrDefault(q => q.Who == who);
		if (one == null) return;
		_queue.Remove(one);
		c.At(t, () => { one.P.Look(new Vector2(0.9f, -0.9f)); });
		c.At(t + 0.4f, () => one.P.React(Mood.Refuse));
		c.At(t + 0.85f, () => { one.P.Tone = 0.8f; });
		c.Walk(t + 0.9f, one.P, Sill + new Vector2(0, 10), Guest.Back(one.Cut), 0.42f);
		Out(c, t + 1.34f, one, 2);
		c.At(t + 1.4f, () => { foreach (var q in _queue) q.P.Look(new Vector2(0.4f, -0.3f)); Caller?.P.Look(new Vector2(1, -0.2f)); });
	}

	/// <summary>Everybody's gone, and it's the evening.</summary>
	public void Close(Cues c, float t) { if (Caller is { } last) { Caller = null; Leave(c, t, last); } }

	// ---------- across the counter ----------

	/// <summary>A bottle comes down off the shelf and along the counter, and the money goes the other way.</summary>
	public void Sell(Cues c, float t, string kind, int cents, Action? rung = null)
	{
		var i = Enumerable.Range(0, 28).Where(n => _bays[n].Kind == kind && _bays[n].Pic != null).DefaultIfEmpty(-1).Max();
		if (kind == "bitters") i = Enumerable.Range(0, 28).Where(n => _bays[n].Kind == kind && _bays[n].Pic != null).DefaultIfEmpty(-1).Min();
		var from = i < 0 ? new Vector2(700, 133) : AtBay(i);
		var small = Small(kind); var large = Large(kind);
		var b = Cutout.Stand(Plain(kind), large, Landing, 1, 2, 0.1f);
		b.Visible = false;
		_moving.AddChild(b);
		void Place(Vector2 foot, float tall, float lean)
		{
			if (!IsInstanceValid(b)) return;
			b.Scale = new Vector2(tall / large, tall / large);
			b.Position = foot - b.PivotOffset;
			b.RotationDegrees = lean;
		}
		c.At(t, () => { b.Visible = true; if (i >= 0) { _bays[i].Pic?.QueueFree(); _bays[i] = (null, ""); } });
		c.Over(t, 0.22f, f => { var at = from.Lerp(Landing, f); Place(at - new Vector2(0, 64 * MathF.Sin(f * MathF.PI) * (1 - f)), Mathf.Lerp(small, large, f), 16 * MathF.Sin(f * MathF.PI)); }, Ease.In);
		c.Sound(t + 0.21f, "bottle_down", at: 520);
		c.Over(t + 0.22f, 0.07f, f => Place(Landing - new Vector2(0, 4 * MathF.Sin(f * MathF.PI)), large, 0), Ease.Even);
		c.Sound(t + 0.29f, "slide", at: 420);
		c.Over(t + 0.29f, 0.24f, f => Place(Landing.Lerp(Given, f), large, -7 * MathF.Sin(f * MathF.PI)));
		var who = Caller;
		c.At(t + 0.5f, () => who?.P.Look(new Vector2(0.6f, 1)));
		// it stands there before them, and they take it with them when they go
		_bought = (b, kind);
		Coins(c, t + 0.36f, cents, true, rung);
	}

	private (TextureRect Pic, string Kind)? _bought;

	/// <summary>Whatever they've bought goes into their hand.</summary>
	private void TakeUp(Cues c, float t, Guest who)
	{
		if (_bought is not { } it || !IsInstanceValid(it.Pic)) return;
		_bought = null;
		var b = it.Pic;
		var large = Large(it.Kind);
		c.Over(t, 0.14f, f =>
		{
			if (!IsInstanceValid(b)) return;
			var hand = IsInstanceValid(who.P) ? who.P.HandAt() + new Vector2(0, 26) : Given;
			b.Scale = Vector2.One * Mathf.Lerp(1, 0.72f, f);
			b.Position = Given.Lerp(hand, f) - new Vector2(0, 30 * MathF.Sin(f * MathF.PI)) - b.PivotOffset;
			b.RotationDegrees = -8 * MathF.Sin(f * MathF.PI);
		}, Ease.Both);
		c.At(t + 0.14f, () => { b.QueueFree(); if (IsInstanceValid(who.P)) who.P.Hold("wc_bottle_" + (it.Kind is "syrup" or "bitters" ? it.Kind : "panacea"), large * 0.72f); });
	}

	/// <summary>Money goes over the counter: to the till, or out of it.</summary>
	public void Coins(Cues c, float t, int cents, bool toUs, Action? rung = null)
	{
		var sum = Math.Abs(cents);
		if (sum == 0) return;
		var big = sum >= 300;
		var n = Math.Clamp(big ? sum / 100 : (int)Math.Ceiling(sum / 25f), 1, 7);
		var near = new Vector2(372, 556); var far = new Vector2(1120, 556);
		if (sum >= 100) c.Sound(t + (toUs ? 0 : 0.12f), sum > 1000 ? "nickels" : "coins");
		if (!toUs) { c.Sound(t, "till_shut", at: 1196); c.At(t, () => { _flag.Visible = false; _rung = 0; rung?.Invoke(); }); t += 0.12f; }
		for (var i = 0; i < n; i++)
		{
			var coin = new Coin(big) { Visible = false };
			_moving.AddChild(coin);
			var at = t + i * 0.07f;
			var side = new Vector2(i * 13 % 34, i * 7 % 11 - 3);
			var (a, b) = toUs ? (near + side, far) : (far, near + side);
			c.At(at, () => coin.Visible = true);
			if (!toUs) c.Over(at, 0.1f, f => { coin.Position = Drawer.Lerp(a, f) - new Vector2(0, 26 * MathF.Sin(f * MathF.PI)); });
			c.Over(at + (toUs ? 0 : 0.1f), 0.3f, f => { coin.Position = a.Lerp(b, f); coin.Turn = f * 2.2f; }, toUs ? Ease.Both : Ease.Out);
			if (sum < 100 && i < 3) c.Sound(at + 0.02f, "coin", 0, 1 + 0.06f * i, at: a.X);
			if (toUs) c.Over(at + 0.3f, 0.12f, f => { coin.Position = b.Lerp(Drawer, f) - new Vector2(0, 34 * MathF.Sin(f * MathF.PI)); coin.Turn = 0.3f * f; }, Ease.Even);
			else c.Over(at + 0.62f, 0.14f, f => coin.Position = b.Lerp(new Vector2(300, 600), f), Ease.In);
			c.At(at + (toUs ? 0.42f : 0.78f), coin.QueueFree);
		}
		if (toUs) c.At(t + 0.34f + (n - 1) * 0.07f, () => { Ring(Game.Cents(sum)); rung?.Invoke(); });
	}

	/// <summary>The till: its drawer comes out, and the flag goes up, with a sum on it or without.</summary>
	private void Ring(string sum)
	{
		Sfx.Play("till");
		_flag.Sum = sum; _flag.Visible = true; _flagDown = false;
		_rung = 0;
	}
	private double _rung = 99;
	private bool _flagDown;
	private float _flagUp = 1;

	/// <summary>How they take it.</summary>
	public void React(Mood mood) { if (mood != Mood.None) Caller?.P.React(mood); }

	// ---------- it goes on by itself ----------

	public override void _Process(double delta)
	{
		base._Process(delta);
		var dt = (float)Math.Min(delta, 0.1);
		var rush = Math.Max(1, Motion.Rush);
		_t += dt;
		var still = Motion.Now == Motion.Level.None;
		if (_sign != null) _sign.Ink = Lit && !_electric ? Print.Paper : new Color("3b3836");
		// the door, and what it does to everything else
		if (_way == 1 && still) _way = 0;
		var to = _held ? 1 : Math.Max(_way, _ajar);
		_open = still ? to : Mathf.MoveToward(_open, to, dt * rush / 0.15f);
		_leaf.Scale = new Vector2(1 - 0.8f * _open, 1);
		if (still) return;
		if (Shut) Alone(dt);
		_rang += dt; _slammed += dt; _shaken += dt; _ear += dt; _up += dt; _rung += dt * rush;
		_bell.RotationDegrees = _rang < 1.2 ? 15 * MathF.Exp(-(float)_rang * 3.2f) * MathF.Sin((float)_rang * 24) : 0;
		_lampPic.RotationDegrees = (_slammed < 4 ? 2.4f * _slam * MathF.Exp(-(float)_slammed * 1.1f) * MathF.Sin((float)_slammed * 4.4f) : 0) + (_ajar > 0 ? 0.6f * MathF.Sin((float)_t * 0.9f) : 0);
		_shelf.Position = _shaken < 0.35 && _shaken > -1.6 ? new Vector2(((int)(_t * 24) & 1) == 0 ? 0.9f : -0.9f, 0) : Vector2.Zero;
		// the till's drawer, out and in; the flag, up
		_drawer.Position = new Vector2(1152, 511 + 11 * (_rung < 0.08 ? (float)_rung / 0.08f : _rung < 0.75 ? 1 : Math.Max(0, 1 - ((float)_rung - 0.75f) / 0.15f)));
		_flagUp = _flagDown ? Math.Max(0, _flagUp - dt / 0.12f) : Cues.Eased(Math.Clamp((float)_rung / 0.14f, 0, 1), Ease.Back);
		_flag.Position = new Vector2(1196, 439 + 28 * (1 - _flagUp));
		if (_flagDown && _flagUp <= 0) _flag.Visible = false;
		for (var i = 0; i < _shades.Count; i++)
			if (IsInstanceValid(_shades[i])) { _shades[i].RotationDegrees = 1.4f * MathF.Sin((float)_t * 0.8f + i * 2) + (_t * 0.23 % 1 < 0.1 ? 0.8f * MathF.Sin((float)_t * 22) : 0); }
		// the cat
		_flick -= dt;
		if (_flick < 0) _flick = _rng.RandfRange(6, 14);
		_catTail.RotationDegrees = _flick < 0.7f ? 9 * MathF.Sin((float)_flick * 9) : 0;
		_catBody.Scale = new Vector2(1, 1 + 0.02f * MathF.Sin((float)_t * 1.5f));
		_catHead.RotationDegrees = _ear < 0.5 ? -4 * MathF.Sin((float)_ear * 12) : 0;
		_catUp.Visible = _up < 2.4; _catHead.Visible = !_catUp.Visible;
		_clock.Swing = (float)_t;
		// whoever's waiting
		var busy = Cues.Busy;
		foreach (var q in Caller == null ? _queue : _queue.Append(Caller))
		{
			var p = q.P;
			if (q.Body.Sway > 0 && !p.Walking) { p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y); p.RotationDegrees = q.Body.Sway * MathF.Sin((float)_t * 1.3f + q.Phase); }
			if (!q.Body.Coughs || p.Talking || busy) continue;
			q.NextCough -= dt;
			if (q.NextCough > 0) continue;
			q.NextCough = _rng.RandfRange(18, 40);       // (it can be heard now, and there may be two of them)
			Cough(q);
		}
		_shift -= dt;
		if (_shift < 0 && !busy)
		{
			// somebody looks at the shelf, or the clock, or at you
			_shift = _rng.RandfRange(2, 5);
			var all = Caller == null ? _queue : _queue.Append(Caller).ToList();
			if (all.Count > 0)
			{
				var one = all[(int)(_rng.Randi() % (uint)all.Count)];
				one.P.Look(one.Body.Tremor > 0 ? new Vector2(1, -0.7f) : one == Caller ? new Vector2(1, _rng.Randf() < 0.5f ? 0.2f : -0.8f) : new Vector2(_rng.RandfRange(-1, 1), -0.3f));
			}
		}
	}

	/// <summary>When the door was opened for whoever's at the counter now, in the list of their coming in.</summary>
	public float CameIn { get; private set; }

	/// <summary>Somebody coughs, for so long, at a time in a list; the bottles feel it, if it's Mr. Kraus.</summary>
	public void Coughs(Cues c, float t, float seconds, Guest who)
	{
		for (var k = 0f; k < seconds - 0.3f; k += 1.1f) c.At(t + k, () => { if (IsInstanceValid(who.P)) who.P.React(Mood.Ill); if (who.Who == "kraus" && seconds > 1) _shaken = -0.9; });
		who.NextCough = _rng.RandfRange(25, 45);
	}

	private void Cough(Guest q)
	{
		q.P.React(Mood.Ill);
		Heard.Utter(_rng.Randf() < 0.25f ? "coughs" : "cough", q, q == Caller ? -6 : -11);
	}

	/// <summary>Mr. Bradford's clock, which is wrong. The pendulum doesn't know.</summary>
	internal sealed partial class Clock : Control
	{
		private readonly Pendulum _p = new();
		public Clock(Vector2? at = null)
		{
			var p = at ?? new Vector2(1138, 112);
			MouseFilter = MouseFilterEnum.Ignore;
			AddChild(Cutout.Pic("shop_clock", p.X, p.Y, 54, 1, 1, 0.1f));
			_p.Position = p + new Vector2(27, 33);
			AddChild(_p);
		}
		public float Swing { set => _p.At = 9 * MathF.Sin(value * 3.1f); }
		private sealed partial class Pendulum : Prop
		{
			private float _at;
			public float At { set { if (Math.Abs(value - _at) < 0.6f) return; _at = value; QueueRedraw(); } }
			public override void _Draw()
			{
				DrawLine(Vector2.Zero, new Vector2(7, -3.3f), Print.Ink, 3.5f);
				DrawLine(Vector2.Zero, new Vector2(12.6f, -8), Print.Ink, 1.8f);
				var a = Mathf.DegToRad(_at);
				var foot = new Vector2(MathF.Sin(a) * 26, 28 + MathF.Cos(a) * 20);
				DrawLine(new Vector2(0, 28), foot, Print.Ink, 1.6f);
				DrawCircle(foot, 4, Print.Ink);
			}
		}
	}

	/// <summary>What month it is.</summary>
	private sealed partial class Calendar : Control
	{
		private readonly Leaf _leaf = new();
		public Calendar() { MouseFilter = MouseFilterEnum.Ignore; AddChild(Cutout.Pic("calendar", 1238, 150, 42, 1, 1, 0.1f)); _leaf.Position = new Vector2(1236, 149); AddChild(_leaf); }
		public int Month { set => _leaf.Month = value; }
		public bool Ring { set { _leaf.Ring = value; _leaf.QueueRedraw(); } }
		private sealed partial class Leaf : Prop
		{
			private int _m = 1;
			public int Month { set { _m = value; QueueRedraw(); } }
			public bool Ring { get; set; }
			public override void _Draw()
			{
				var s = Lang.Code == "zh" ? $"{_m}月" : new[] { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" }[_m - 1];
				DrawString(Print.Rye, new Vector2(4, Ring ? 28 : 38), s, HorizontalAlignment.Center, 38, 14, Print.Ink);
				if (!Ring) return;
				DrawString(Print.Rye, new Vector2(4, 46), "24", HorizontalAlignment.Center, 38, 13, Print.Ink);
				var loop = Enumerable.Range(0, 27).Select(i => i / 25f * MathF.Tau - 1.2f).Select((a, i) => new Vector2(23.5f + (12 + i * 0.05f) * MathF.Cos(a), 41.5f + (8.4f - i * 0.04f) * MathF.Sin(a))).ToArray();
				DrawPolyline(loop, new Color(Print.Ink, 0.85f), 1.5f, true);
			}
		}
	}
}
