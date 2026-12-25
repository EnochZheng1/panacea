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

	private Premises(DoorDef door, Game g) : base("door_" + door.Id)
	{
		_door = door;
		var wall = Plane(Depth.Wall);
		var board = new Hung(door.Name.ToUpperInvariant());
		wall.AddChild(board);
		var v = Kit.Column(0);
		v.AddChild(Kit.Wood(door.Street, 21, HorizontalAlignment.Center));
		v.AddChild(Kit.Italic(door.Is, 18, HorizontalAlignment.Center));
		var gone = g.D(door.Id);
		if (gone.Bottles > 0) v.AddChild(Kit.Italic(F($"{Game.Cap(Game.Count(gone.Bottles))} bottles so far."), 18, HorizontalAlignment.Right));
		wall.AddChild(Kit.At(v, 446, 146, 488));
		Plane(Depth.Room).AddChild(_crowdOn);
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
		Lamps(hour is < 6 or > 19 ? 0.5f : 0.2f, new Vector4(690, 90, 760, 0.95f), new Vector4(230, 330, 420, 0.7f));
		Paper = hour is < 6 or > 19 ? new Color("f3e8d2") : new Color("f7f3ea");
		Kit.Clear(_crowdOn); _crowd.Clear();
		var cuts = People.GetValueOrDefault(_door.Id, Array.Empty<string>());
		for (var i = cuts.Length - 1; i >= 0; i--)
		{
			var p = new Puppet(cuts[i], Guest.Back(cuts[i]), new Vector2(1006 + i * (cuts.Length > 3 ? 78 : 94), 522), 0.82f - i * 0.08f) { Halo = 3, Life = life, Lids = life < 0.3f ? 1 : life < 0.7f ? 0.55f : 0, Left = i % 2 == 0 };
			_crowdOn.AddChild(p); _crowd.Add(p);
		}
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
	}

	/// <summary>A board on two chains, with somebody else's name on it.</summary>
	private sealed partial class Hung : Prop
	{
		private readonly string _name;
		public Hung(string name) => _name = name;
		public override void _Draw() => Board(this, new Rect2(446, 74, 488, 68), _name, 32);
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
