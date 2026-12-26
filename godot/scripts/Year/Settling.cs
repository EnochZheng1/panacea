using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// A page that has just come up by itself, and wasn't asked for. It takes no press till it has been there for a moment, so that nobody who's still
/// tapping at whatever was there before it goes past it without having seen it; nor does a key that was down before it came count for anything till
/// it's let go. Whoever's tapping yet is given a little longer, and never more than so much. What goes on from here is faint until it can be pressed.
/// The menu, the Book and the figures (1 to 9) are always to be had.
/// </summary>
public partial class Settling : Node
{
	private const double More = 0.35, Most = 1.6;
	private const float Faint = 0.35f;
	private readonly YearMain? _main;
	private readonly Control[] _levers;
	private readonly HashSet<Key> _down = new();
	private double _for, _been;
	private bool _first = true;
	private static readonly Key[] Runs = { Key.Space, Key.Enter, Key.KpEnter, Key.Right };

	/// <summary>Whether it can be pressed.</summary>
	public bool Done { get; private set; }

	/// <param name="levers">What goes on from here, if it should look as if it can't be pressed yet.</param>
	public Settling(YearMain? main, double seconds = 0.6, params Control[] levers)
	{
		_main = main;
		_for = seconds;
		_levers = levers;
		// (a script that knows the first beta doesn't wait for anything)
		if (Rehearsal.Scripted) { Done = true; return; }
		foreach (var k in Runs) if (Input.IsKeyPressed(k)) _down.Add(k);
		foreach (var l in levers) Not(l);
	}

	/// <summary>A lever that can't be pressed yet, and looks it.</summary>
	public static void Not(Control lever)
	{
		if (Rehearsal.Scripted) return;
		lever.Modulate = new Color(1, 1, 1, Faint);
		lever.SetMeta("dealt", ulong.MaxValue);
	}

	public override void _Input(InputEvent e)
	{
		if (Done && _down.Count == 0 || _main?.HasCard == true) return;
		var press = false;
		if (e is InputEventKey k && Runs.Contains(k.Keycode))
		{
			if (!k.Pressed) { _down.Remove(k.Keycode); return; }
			if (_down.Contains(k.Keycode) && k.Echo) { GetViewport().SetInputAsHandled(); return; }
			press = true;
		}
		else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } m) press = m.Position.Y > StripView.High;
		if (!press || Done) return;
		// whatever was landing has landed; but that's all that it does
		GetViewport().SetInputAsHandled();
		_for = Math.Min(Most, Math.Max(_for, _been + More));
		if (Cues.Busy) Cues.FinishAll();
	}

	public override void _Process(double delta)
	{
		if (Done) return;
		// (from when it's first seen: it may have taken a while to set)
		if (_first) { _first = false; return; }
		_been += Math.Min(delta, 0.1);
		if (_been < _for) return;
		Done = true;
		foreach (var l in _levers) if (IsInstanceValid(l)) { l.RemoveMeta("dealt"); if (Motion.S(1) <= 0) l.Modulate = Colors.White; else l.CreateTween().TweenProperty(l, "modulate", Colors.White, 0.12); }
	}
}
