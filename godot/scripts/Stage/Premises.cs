using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// Behind somebody else's door: their board over their counter, them behind it, and whoever has been drinking what you sent there.
/// How awake those are is what the visit is about (<see cref="Staging.Crowd"/>). It has flats of its own if there's a picture called
/// <c>door_NAME</c>, and is planked if there isn't one yet.
/// </summary>
public partial class Premises : StageSet
{
	private static Premises? _the;
	private readonly DoorDef _door;
	private readonly Control _crowdOn = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly List<Puppet> _crowd = new();

	public Guest? Keeper { get; private set; }

	public static Premises For(YearMain main, DoorDef door)
	{
		if (_the == null || !IsInstanceValid(_the) || _the.GetParent() != main || _the._door.Id != door.Id || _the.Lang_ != Lang.Code)
		{
			if (_the != null && IsInstanceValid(_the)) _the.QueueFree();
			_the = new Premises(door, main.G);
			main.AddChild(_the);
			main.MoveChild(_the, main.GetChildren().TakeWhile(c => c is not ColorRect).Count() + 1);
		}
		_the.Visible = true;
		_the.ProcessMode = ProcessModeEnum.Inherit;
		return _the;
	}
	private string Lang_ { get; } = Lang.Code;

	/// <summary>One doesn't go twice in a month. The wall's taken down, and everybody in front of it goes home, unless somebody has come straight back in.</summary>
	public override void Rest()
	{
		base.Rest();
		Callable.From(() => { if (IsInstanceValid(this) && !Visible) { if (_the == this) _the = null; QueueFree(); } }).CallDeferred();
	}

	private Premises(DoorDef door, Game g) : base("door_" + door.Id)
	{
		_door = door;
		Plane(Depth.Room).AddChild(_crowdOn);
		var wall = Plane(Depth.Wall);
		if (door.Id == "grady") { Room(wall); return; }
		if (door.Id == "feeney") Feeney(wall);
		wall.AddChild(new Hung(door.Name.ToUpperInvariant(), door.Id == "ship"));
		if (Built) return;
		var v = Kit.Column(0);
		v.AddChild(Kit.Wood(door.Street, 21, HorizontalAlignment.Center));
		v.AddChild(Kit.Italic(door.Is, 18, HorizontalAlignment.Center));
		var gone = g.D(door.Id);
		if (gone.Bottles > 0) v.AddChild(Kit.Italic(F($"{Game.Cap(Game.Count(gone.Bottles))} bottles so far."), 18, HorizontalAlignment.Center));
		// (on a card, so that it can be read whatever's behind it)
		var card = Kit.Slip(v, 2, 6, Kit.White);
		wall.AddChild(Kit.At(card, 486, 146, 408));
	}

	// ---------- Mrs. Grady's: the top of the house, and eleven of them in two beds ----------

	private readonly List<(TextureRect Pic, float Turn, Vector2 At)> _eleven = new();
	private readonly List<TextureRect> _curtains = new();
	private float _loud;

	private void Room(Control wall)
	{
		// what's to be seen from her window, behind the wall
		var hole = new Control { Position = new Vector2(66, 84), Size = new Vector2(212, 150), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		hole.AddChild(Cutout.Pic("street_far", -326, 10, 900, 0.8f, 0, 0.1f));
		wall.AddChild(hole);
		foreach (var (x, y, w, h) in new[] { (168f, 88f, 8f, 142f), (70f, 154f, 204f, 8f) }) wall.AddChild(Kit.At(new ColorRect { Color = new Color("4e4b49"), MouseFilter = MouseFilterEnum.Ignore }, x, y, w, h));
		foreach (var (x, w, flip) in new[] { (64f, 72f, false), (212f, 66f, true) })
		{
			var c = Cutout.Pic("curtain", x, 80, w, 1, 1.5f, 1, flip);
			c.PivotOffset = new Vector2(w / 2, 0);
			wall.AddChild(c); _curtains.Add(c);
		}
		wall.AddChild(_shelf = Cutout.Stand("wc_bottle_syrup_plain", 60, new Vector2(1040, 167), 1, 2));
		// the beds come forward of the dark, as whoever's speaking does
		var front = Plane(Depth.Front);
		void One(float x, float y, float w, int i)
		{
			var f = Cutout.Pic("infant_up_asleep", x, y, w, 1, 2, 0);
			f.PivotOffset = new Vector2(w * 0.5f, w * 1.1f);
			front.AddChild(f);
			_eleven.Add((f, new[] { -4f, 3, -2, 5, -3, 2 }[i % 6], new Vector2(x, y)));
		}
		front.AddChild(Cutout.Pic("bed_far_back", 456, 78, 470, 1, 3));
		for (var i = 0; i < 6; i++) One(486 + i * 70, 98, 56, i);
		front.AddChild(Cutout.Pic("bed_far_front", 456, 128, 470, 1, 3));
		front.AddChild(Cutout.Pic("bed_near_back", 948, 214, 326, 1, 3));
		for (var i = 0; i < 5; i++) One(960 + i * 60, 240, 58, i + 6);
		front.AddChild(Cutout.Pic("bed_near_front", 948, 286, 326, 1, 3));
	}

	/// <summary>How awake they are. At nothing, nothing in the room moves but the curtain.</summary>
	private void Wake(float life)
	{
		_loud = life; _roused = -1;
		if (_shelf != null) { _shelf.Modulate = Colors.White; _shelf.Position = new Vector2(_shelf.Position.X, 107); }
		foreach (var (pic, _, _) in _eleven) { pic.Texture = Cutout.Art(life > 0.5f ? "infant_up_awake" : "infant_up_asleep"); Cutout.Life(pic, life); }
	}

	private TextureRect? _shelf;
	private int _roused = -1;
	/// <summary>So many of them are awake, whatever the rest are.</summary>
	private void Rouse(int n)
	{
		_roused = n;
		for (var i = 0; i < _eleven.Count; i++) if (Awake(i)) { _eleven[i].Pic.Texture = Cutout.Art("infant_up_awake"); Cutout.Life(_eleven[i].Pic, 1); }
	}
	/// <summary>(It isn't the first in the bed who's the first to wake.)</summary>
	private bool Awake(int i) => (i * 4 + 8) % 11 < _roused;

	// ---------- Mr. Feeney's: it's your own shop, the other way round, and everything in it's slightly better oiled ----------

	private void Feeney(Control wall)
	{
		TextureRect Flip(string art, float x, float y, float w, float tone = 1, float halo = 0) => Cutout.Pic(art, 1280 - x - w, y, w, tone, halo, 0.1f, true);
		var hole = new Control { Position = new Vector2(1280 - 428, 78), Size = new Vector2(392, 344), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		hole.AddChild(new ColorRect { Color = Print.Paper, Size = new Vector2(392, 344), MouseFilter = MouseFilterEnum.Ignore });
		hole.AddChild(Cutout.Pic("street_far", -360, 4, 900, 0.8f, 0, 0.1f));
		wall.AddChild(hole);
		wall.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 1280 - 1116, 90, 144, 384));
		wall.AddChild(Flip("shop_wall", -20, 0, 1320));
		wall.AddChild(Flip("shop_muntins", 40, 82, 384));
		wall.AddChild(Flip("shop_door", 976, 129, 136));
		for (var i = 0; i < 2; i++) wall.AddChild(Flip("shop_shelf", 444, 126 + i * 74, 492));
		Plane(Depth.Counter).AddChild(Flip("till", 1132, 440, 128, 1, 3));
		// he has them in a row
		for (var i = 0; i < 6; i++) wall.AddChild(Cutout.Stand("wc_bottle_bitters_plain", 58, new Vector2(358 + i % 3 * 33, 133 + i / 3 * 74), 0.9f, 1));
		for (var i = 0; i < 7; i++) Plane(Depth.Counter).AddChild(Cutout.Stand("wc_bottle_bitters_plain", 88, new Vector2(952 + i * 47, 560 + i % 2 * 4), 1, 2.5f));
	}

	private static readonly Dictionary<string, string[]> People = new()
	{
		["weiss"] = new[] { "wc_mother_b", "wc_oldman_b", "wc_seamstress_c" }, ["dispensary"] = new[] { "wc_widow_c", "wc_mother_c", "wc_newcomer", "wc_clerk_c" },
		["kehoe"] = new[] { "wc_longshoreman_b", "wc_clerk_c", "wc_longshoreman" }, ["cars"] = new[] { "wc_driver", "wc_longshoreman_b", "wc_policeman" },
		["store"] = new[] { "wc_shopgirl", "wc_lady_c", "wc_seamstress_c" }, ["ship"] = new[] { "wc_newcomer", "wc_mother_c", "wc_widow_c" }, ["feeney"] = new[] { "wc_clerk_b", "wc_lady_c", "wc_widow_c" },
	};

	/// <summary>They're behind their counter already. What's returned is when they've turned round to you.</summary>
	public float Meet(Game g, SceneDef s, Staging how)
	{
		Stand(g, s);
		var hour = how.Hour ?? 14;
		var life = how.Crowd ?? 1;
		Wake(life);
		Lamps(hour is < 6 or > 19 ? 0.5f : 0.2f, new Vector4(690, 90, 760, 0.95f), new Vector4(230, 330, 420, 0.7f));
		Paper = hour is < 6 or > 19 ? new Color("f3e8d2") : new Color("f7f3ea");
		Kit.Clear(_crowdOn); _crowd.Clear();
		if (Built && _door.Id != "grady") { Crowd(g, s, how, life); return 0.12f; }
		var cuts = People.GetValueOrDefault(_door.Id, Array.Empty<string>());
		for (var i = cuts.Length - 1; i >= 0; i--)
		{
			var p = new Puppet(cuts[i], Guest.Back(cuts[i]), new Vector2(1006 + i * (cuts.Length > 3 ? 78 : 94), 522), 0.82f - i * 0.08f) { Halo = 3, Life = life, Lids = life < 0.3f ? 1 : life < 0.7f ? 0.55f : 0, Left = i % 2 == 0 };
			_crowdOn.AddChild(p); _crowd.Add(p);
		}
		if (_door.Id == "grady") { Lamps(life < 0.5f ? 0.4f : 0.28f, new Vector4(180, 190, 620, 0.95f), new Vector4(1060, 130, 170, 0.5f)); Panes(new Rect2(70, 88, 204, 142), default); }
		return 0.12f;
	}

	private void Stand(Game g, SceneDef s)
	{
		var cut = Guest.CutOf(g, s);
		if (Keeper is { } k && k.Cut == cut) { k.Scene = s.Id; return; }
		Keeper?.P.QueueFree();
		Keeper = null;
		if (Guest.Nobody(cut)) return;
		var (feet, tall) = Guest.At(cut);
		var p = new Puppet(cut, tall, feet, 1) { Halo = 4.5f, TalksWith = false };
		Keeper = new Guest { Scene = s.Id, Who = s.Who, Cut = cut, P = p, Body = Body.Of(g, s.Who) };
		Plane(Depth.Front).AddChild(p);
		// (there from the first)
		if (Motion.Now != Motion.Level.None) p._Process(0.02);
	}

	private double _t;
	public override void _Process(double delta)
	{
		base._Process(delta);
		if (Motion.Now != Motion.Level.None && !Cues.Held && Built) Work((float)delta);
		if (Motion.Boils && !Cues.Held)
		{
			_since += (float)Math.Min(delta, 0.1);
			foreach (var go in _goes) go(_since);
		}
		if (Motion.Now == Motion.Level.None || _eleven.Count == 0) return;
		_t += delta;
		var t = (float)_t;
		for (var i = 0; i < _curtains.Count; i++) { _curtains[i].Scale = new Vector2(1 + 0.05f * MathF.Sin(t * 0.8f + i), 1 + 0.012f * MathF.Sin(t * 1.1f + i * 2)); _curtains[i].RotationDegrees = 1.4f * MathF.Sin(t * 0.6f + i); }
		for (var i = 0; i < _eleven.Count; i++)
		{
			var (pic, turn, at) = _eleven[i];
			var k = _roused > 0 && Awake(i) ? 1 : _loud;
			// each has a beat of its own, and at nothing there's none
			pic.RotationDegrees = turn * (1 + 2.6f * k * MathF.Sin(t * (3.1f + i * 0.37f) + i * 1.9f));
			pic.Position = at - new Vector2(0, k > 0.5f ? 7 * k * Math.Abs(MathF.Sin(t * (2.3f + i * 0.29f) + i)) + new[] { 2f, 9, 1, 6, 11, 4 }[i % 6] * k : 0);
		}
	}

	/// <summary>A board on two chains, with somebody else's name on it.</summary>
	private sealed partial class Hung : Prop
	{
		private readonly string _name; private readonly bool _posts;
		public Hung(string name, bool posts) { _name = name; _posts = posts; }
		public override void _Draw()
		{
			// (there's nothing to hang it from, out of doors)
			if (_posts) foreach (var x in new[] { 470f, 896 }) { DrawRect(new Rect2(x, 66, 14, 400), Print.Ink); DrawLine(new Vector2(x + 4, 70), new Vector2(x + 4, 460), new Color(Print.Paper, 0.6f), 1.4f); }
			Board(this, new Rect2(446, 74, 488, 68), _name, 32);
		}
	}

	/// <summary>A painted board, for a wall.</summary>
	public static void Board(Control on, Rect2 r, string name, int size)
	{
		foreach (var x in new[] { r.Position.X + 40, r.End.X - 40 }) on.DrawLine(new Vector2(x, 56), new Vector2(x, r.Position.Y + 2), new Color(Print.Ink, 0.75f), 2.4f);
		on.DrawRect(r, Print.Ink); on.DrawRect(r.Grow(-5), Print.Paper); on.DrawRect(r.Grow(-8), Print.Ink);
		while (size > 14 && Print.Rye.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > r.Size.X - 30) size--;
		on.DrawString(Print.Rye, new Vector2(r.Position.X, r.GetCenter().Y + size * 0.36f), name, HorizontalAlignment.Center, r.Size.X, size, Print.Paper);
	}
}
