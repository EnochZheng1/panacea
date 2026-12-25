using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;

namespace Year1885;

/// <summary>
/// Has the shop's pictures, and those of whoever's likely to come in, loaded while the player is busy with something else: pouring,
/// or reading the page. They're kept hold of until they've been put up, and then let go.
/// </summary>
public sealed partial class Fetch : Node
{
	private static Fetch? _the;
	private readonly Queue<string> _to = new();
	private readonly List<string> _asked = new();
	private readonly List<Resource> _kept = new();
	private double _done;

	private static readonly string[] Scenery =
	{
		"wobble", "shop_wall", "shop_counter", "street_far", "street_lit", "still", "shop_muntins", "shop_shelf", "shop_door", "shop_bell", "shop_lamp", "shop_stove", "shop_clock", "street_lamp",
		"till", "till_drawer", "cat_tail", "cat_body", "cat_head", "cat_up", "bolt", "bolt_plate", "calendar", "flowers", "wc_bottle_panacea_plain", "wc_bottle_syrup_plain", "wc_bottle_bitters_plain",
	};

	public static void For(YearMain main)
	{
		if (_the != null && IsInstanceValid(_the)) return;
		_the = new Fetch();
		foreach (var s in Scenery) _the._to.Enqueue($"res://assets/art/stage/{s}.png");
		var g = main.G;
		foreach (var c in g.C.Cast.Where(c => c.Year <= g.Year && c.Id is not ("thomas" or "stranger") && g.S.People.TryGetValue(c.Id, out var p) && p.Alive && !p.Gone)) _the._to.Enqueue($"res://assets/art/rigs/{c.Cut}.png");
		// (its parent may be in the middle of being put together)
		main.CallDeferred(Node.MethodName.AddChild, _the);
	}

	public override void _Process(double delta)
	{
		// one or two at a time: there's a hand on a jar
		while (_asked.Count < 2 && _to.Count > 0)
		{
			var p = _to.Dequeue();
			if (ResourceLoader.Exists(p) && !ResourceLoader.HasCached(p) && ResourceLoader.LoadThreadedRequest(p) == Error.Ok) _asked.Add(p);
		}
		foreach (var p in _asked.ToList())
		{
			if (ResourceLoader.LoadThreadedGetStatus(p) is ResourceLoader.ThreadLoadStatus.InProgress) continue;
			_asked.Remove(p);
			if (ResourceLoader.LoadThreadedGet(p) is { } r) _kept.Add(r);
		}
		if (_to.Count + _asked.Count > 0) return;
		// by the time that somebody's been at the counter for a while, whatever's wanted is up
		if (Shop.Up) _done += delta;
		if (_done > 20) QueueFree();
	}
}
