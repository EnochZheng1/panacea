using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

// before it's opened; what's hung in it when it isn't his; and what people do there besides stand
public partial class Shop
{
	private readonly List<TextureRect> _shades = new();
	private Hanging? _board;

	// ---------- before the door is unbolted ----------

	/// <summary>The shop in the dark, with the blind down, and whoever's first on the step to be seen on it.</summary>
	public void Dawn(IReadOnlyList<SceneDef> waiting)
	{
		var g = _g!;
		if (Shut) { Hush(); return; }
		Empty();
		Shut = true;
		_flag.Visible = false;
		_blind.Down = 1; _blind.Visible = true;
		_bolt.Position = new Vector2(82, 214);
		_open = _way = 0;
		var ajar = _ajar; _ajar = 0; _wasAjar = ajar;
		foreach (var s in _shades) s.QueueFree();
		_shades.Clear();
		var x = 62f;
		foreach (var s in waiting.Take(2))
		{
			var cut = Guest.CutOf(g, s);
			// (a shadow is only its edge: it goes without the woodcut)
			var p = Cutout.Stand(cut, Guest.Out(cut) * 0.98f, new Vector2(x, 322));
			p.Material = null;
			p.Modulate = new Color(0.08f, 0.07f, 0.07f, x > 50 ? 0.6f : 0.3f);
			_blind.AddChild(p);
			_blind.MoveChild(p, 0);
			_shades.Add(p);
			x -= 42;
		}
		Street!.Set(_sky);
		Street.Lies(_sky.Snowing ? 32 : 0);
		Street.OnTheStep(waiting.Skip(1).Select(s => Guest.CutOf(g, s)));
		Hush();
	}
	private float _wasAjar;

	/// <summary>What light there is, before there's any.</summary>
	private void Hush()
	{
		var cold = Weather.Season(MonthOf(_g!)) is 12 or 1 or 2 or 11 or 3;
		Lamps(0.5f, new Vector4(225, 250, 560, 0.86f), new Vector4(944, 138, 620, 0), new Vector4(1224, 398, 210, cold ? 0.6f : 0), new Vector4(20, 520, 170, 0.5f));
		Lit = false;
		Paper = new Color("eee9de");
		Street!.Dark(0.16f, true);
		HideFlame();
	}

	/// <summary>The bolt goes back and the blind goes up: whoever was on it comes in, by way of <see cref="NextUp"/>.</summary>
	public void Unbolt()
	{
		if (!Shut) return;
		Shut = false;
		_ajar = _wasAjar;
		_unbolted = true;
		var c = Cues.On(this);
		c.Sound(0, "bolt", -6);
		c.Over(0, 0.12f, f => _bolt.Position = new Vector2(82 - 22 * f, 214));
		c.Sound(0.1f, "blind", -8);
		c.Over(0.1f, 0.2f, f => { _blind.Down = 1 - f; if (f >= 1) _blind.Visible = false; }, Ease.In);
		c.At(0.14f, () => { foreach (var s in _shades) s.QueueFree(); _shades.Clear(); });
		c.At(0.16f, Street!.ComeIn);
		c.Go();
	}
	private bool _unbolted;

	// ---------- when it isn't his ----------

	/// <summary>Whatever's painted over it at the end; nothing, while it's his.</summary>
	public void Hang(string? board)
	{
		var stock = board == null;
		_shelf.Visible = _sills.Visible = stock;
		if (_sign != null) _sign.Visible = stock;
		_board?.QueueFree(); _board = null;
		if (board != null) Plane(Depth.Wall).AddChild(_board = new Hanging(board));
	}

	private sealed partial class Hanging : Prop
	{
		private readonly string _name;
		public Hanging(string name) => _name = name;
		public override void _Draw() => Premises.Board(this, new Rect2(470, 82, 440, 96), _name, 46);
	}

	/// <summary>A long speech covers whoever's waiting: they're printed paler behind it.</summary>
	public void Dim(bool on)
	{
		var places = Places(_queue.Count);
		for (var i = 0; i < _queue.Count && i < places.Length; i++) _queue[i].P.Tone = on ? 0.35f : places[i].Tone;
		_dimmed = on;
	}
	private bool _dimmed;

	// ---------- what they do ----------

	/// <summary>What the scene's own stage line has them do. What hasn't been built is passed over.</summary>
	public void Direct(Cues c, float there, Staging how)
	{
		ClearCounter();
		if (Caller is not { } one) return;
		var p = one.P;
		var t = there + 0.1f;
		foreach (var cue in how.Cues)
		{
			var w = cue.Split(':');
			var (what, arg) = (w[0], w.Length > 1 ? w[1] : "");
			switch (what)
			{
				case "cough":
					// before the door, or once he's in
					if (arg == "before_door") c.Sound(0.1f, "cough", -14, one.Tread);
					else { c.At(t, () => Cough(one)); t += 0.5f; }
					break;
				case "look":
					var way = arg switch { "shelf" => new Vector2(1, -0.7f), "ceiling" => new Vector2(0.2f, -1), "floor" => new Vector2(0.2f, 1), "still" => new Vector2(-1, 0.5f), "door" => new Vector2(1, 0), "window" => new Vector2(-0.6f, -0.3f), "glove" => new Vector2(0.4f, 1), _ => Vector2.Zero };
					c.At(t, () => p.Look(way)); t += 0.5f;
					break;
			}
		}
	}
}
