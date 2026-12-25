using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The name on the window, as it's being painted: a letter at a time, from the street, so that from in here it's the wrong way round. What's been
/// taken back is rubbed out. When the last of it is dry it's where <see cref="Lettering"/> will have it for the rest of the game.
/// </summary>
public sealed partial class OpeningLetters : Prop
{
	private const float Wide = 384, Most = 356;

	private sealed partial class Letter : Prop
	{
		public string C = "";
		/// <summary>Its right-hand edge on the glass, where it begins; and where it's going to be.</summary>
		public float At, To, W, Shown;
		public int Size_;
		public bool Going;
		public Color Ink;
		public override void _Ready() => ClipContents = true;
		public void Set()
		{
			var w = (W + 4) * Math.Clamp(Shown, 0, 1);
			Position = new Vector2(At - w + 2, 0); Size = new Vector2(w, 42);
			QueueRedraw();
		}
		public override void _Draw()
		{
			DrawSetTransform(new Vector2(Size.X - 2, 0), 0, new Vector2(-1, 1));
			// (it's paint, and stands off from the night behind it)
			DrawStringOutline(Print.Rye, new Vector2(0, 28), C, HorizontalAlignment.Left, -1, Size_, 5, new Color(Print.Ink, 0.8f));
			DrawString(Print.Rye, new Vector2(0, 28), C, HorizontalAlignment.Left, -1, Size_, Ink);
			if (Shown >= 1) return;
			// the wet edge of it
			DrawRect(new Rect2(Size.X - 6, 4, 1.6f, 27), new Color(Ink, 0.55f));
		}
	}

	private readonly List<Letter> _all = new();
	private readonly string _under;
	private Color _ink;
	private double _quiet = 1;

	/// <summary>Where the brush is, from the left of the glass; and whether it's on it.</summary>
	public float Brush { get; private set; } = 330;
	public bool Painting { get; private set; }
	public bool Rubbing => _all.Any(l => l.Going);
	/// <summary>A letter has been begun.</summary>
	public event Action? Stroke;

	public OpeningLetters(string under, Color ink) { _under = under; _ink = ink; Size = new Vector2(Wide, 80); }

	public override void _Draw()
	{
		DrawSetTransform(new Vector2(Wide, 0), 0, new Vector2(-1, 1));
		DrawStringOutline(Print.FellIt, new Vector2(0, 53), _under, HorizontalAlignment.Center, Wide, 20, 4, new Color(Print.Ink, 0.7f));
		DrawString(Print.FellIt, new Vector2(0, 53), _under, HorizontalAlignment.Center, Wide, 20, _ink);
	}

	/// <summary>What it's to say. Whatever's the same at either end of it stays.</summary>
	public void Say(string words)
	{
		var want = Cut(words);
		var now = _all.Where(l => !l.Going).ToList();
		var head = 0;
		while (head < want.Count && head < now.Count && want[head] == now[head].C) head++;
		var tail = 0;
		while (tail < want.Count - head && tail < now.Count - head && want[^(tail + 1)] == now[^(tail + 1)].C) tail++;
		foreach (var l in now.Skip(head).Take(now.Count - head - tail)) l.Going = true;
		var next = now.Take(head).ToList();
		for (var i = head; i < want.Count - tail; i++)
		{
			var l = new Letter { C = want[i], Ink = _ink };
			AddChild(l);
			_all.Add(l);
			next.Add(l);
		}
		next.AddRange(now.Skip(now.Count - tail));
		// where each of them is to be, with the whole in the middle of the glass, and small enough to go on it
		var size = 28;
		while (size > 14 && Print.Rye.GetStringSize(words, HorizontalAlignment.Left, -1, size).X > Most) size--;
		var all = Print.Rye.GetStringSize(words, HorizontalAlignment.Left, -1, size).X;
		var so = "";
		foreach (var l in next)
		{
			var from = Print.Rye.GetStringSize(so, HorizontalAlignment.Left, -1, size).X;
			so += l.C;
			l.W = Print.Rye.GetStringSize(so, HorizontalAlignment.Left, -1, size).X - from;
			l.To = Wide - (Wide - all) / 2 - from;
			l.Size_ = size;
			if (l.Shown <= 0) l.At = l.To;
		}
		_order.Clear();
		_order.AddRange(next);
		if (Motion.Now == Motion.Level.None) Finish();
	}
	private readonly List<Letter> _order = new();

	private static List<string> Cut(string s)
	{
		var all = new List<string>();
		var e = StringInfo.GetTextElementEnumerator(s);
		while (e.MoveNext()) all.Add(e.GetTextElement());
		return all;
	}

	/// <summary>All of it's there.</summary>
	public void Finish()
	{
		foreach (var l in _all.Where(l => l.Going).ToList()) { _all.Remove(l); l.QueueFree(); }
		foreach (var l in _all) { l.Shown = 1; l.At = l.To; l.Set(); }
		Painting = false;
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.05);
		_quiet += dt;
		foreach (var l in _all.Where(l => l.Going).ToList())
		{
			l.Modulate = new Color(1, 1, 1, l.Modulate.A - dt / 0.13f);
			l.Position += new Vector2(((int)(_quiet * 30) & 1) == 0 ? 1.4f : -1.4f, 0);
			if (l.Modulate.A <= 0.02f) { _all.Remove(l); l.QueueFree(); }
		}
		foreach (var l in _all.Where(l => !l.Going && Math.Abs(l.At - l.To) > 0.1f)) { l.At = Mathf.Lerp(l.At, l.To, 1 - MathF.Exp(-dt * 16)); l.Set(); }
		var left = _order.Count(l => l.Shown < 1);
		Painting = left > 0;
		if (!Painting) return;
		var on = _order.First(l => l.Shown < 1);
		if (on.Shown <= 0) { on.At = on.To; Stroke?.Invoke(); if (_quiet > 0.15) { Sfx.Play("brush", 0, 0.12f, 1, 40 + on.At); _quiet = 0; } }
		// (he keeps up with whoever is telling him, however fast they type)
		on.Shown = Math.Min(1, Math.Max(0.02f, on.Shown) + dt / Math.Max(0.035f, 0.11f - left * 0.004f));
		if (on.C == " ") on.Shown = 1;
		on.Set();
		Brush = on.At - on.W * on.Shown;
	}

	/// <summary>Where it ends, for the man to stand at.</summary>
	public float End => _order.Count == 0 ? 300 : _order[^1].To - _order[^1].W;
}

/// <summary>
/// The sign painter, on a stool in the snow, on the other side of the glass. He goes along as he paints, and waits, looking in, when there's
/// nothing more to put up. (He's a puppet of his own, title_painter, for the sake of the one arm: art/title/painter.py.)
/// </summary>
public sealed partial class OpeningPainter : Control
{
	private readonly Control _all = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Puppet _man;
	private readonly TextureRect _brush, _pot;
	private readonly OpeningLetters _letters;
	private readonly Puffs _breath = new(9, 18) { Going = false };
	private float _x = 330, _v;
	private double _t, _nextBreath = 1, _nextLook = 0.8, _stroke = 9;

	public OpeningPainter(OpeningLetters letters)
	{
		_letters = letters;
		Position = StreetAt; Size = new Vector2(384, 336); ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(_all);
		_all.AddChild(Cutout.Pic("stool", -32, 311, 64, 0.8f, 2, 0.2f));
		_man = new Puppet("title_painter", 262, new Vector2(0, 318), 0.82f) { Halo = 2.5f };
		_all.AddChild(_man);
		_all.AddChild(_pot = TitleArt.Pic("pot", 0, 0, 30, 1, 1.5f, 0.2f));
		_all.AddChild(_breath);
		_all.AddChild(_brush = TitleArt.Pic("brush", 0, 0, 14, 1, 1.5f, 0));
		_brush.PivotOffset = new Vector2(7, 48);
		letters.Stroke += () => _stroke = 0;
		if (Motion.Now == Motion.Level.None) _x = Rest;
		Stand();
	}
	private static readonly Vector2 StreetAt = new(40, 82);

	/// <summary>Where his hand is when there's nothing to do: at the end of it, or as near as keeps him in the window.</summary>
	private float Rest => Math.Clamp(_letters.End - 74, 24, 300);

	private void Stand()
	{
		var hand = _man.HandAt(true);
		_all.Position = new Vector2(_x - hand.X, 0);
		var on = _stroke < 0.13;
		var turn = (float)_stroke / 0.13f * MathF.PI * 2;
		_brush.Position = hand + new Vector2(-7 + (on ? 4 * MathF.Sin(turn) : 2), (on ? -47 + 6 * MathF.Cos(turn) : -40));
		_brush.RotationDegrees = on ? 9 * MathF.Sin(turn) : 9;
		_pot.Position = _man.HandAt(false) - new Vector2(16, 4);
	}

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.05);
		if (Motion.Now == Motion.Level.None) { _x = Rest; Stand(); return; }
		_t += dt; _stroke += dt;
		// the brush is at the letter, and he's wherever that puts him
		var want = _letters.Painting ? Math.Max(8, _letters.Brush) : Rest;
		for (var i = 0; i < 4; i++) { _v += ((want - _x) * 420 - _v * 38) * dt / 4; _x += _v * dt / 4; }
		_all.PivotOffset = new Vector2(0, 318);
		_all.RotationDegrees = 1.6f * Math.Min(1, Math.Abs(_v) / 160) * MathF.Sin((float)_t * 19);
		if (_letters.Painting || _letters.Rubbing) { _man.Look(new Vector2(-0.6f, -1)); _nextLook = _t + 0.35; }
		else if (_t > _nextLook)
		{
			// he looks at it, and in at you: is that right?
			_nextLook = _t + GD.RandRange(1.3, 3.0);
			_man.Look(GD.Randf() < 0.65f ? new Vector2(1, 0.6f) : new Vector2(0.4f, -0.9f));
		}
		if (_t > _nextBreath) { _nextBreath = _t + GD.RandRange(2.2, 3.2); _breath.Position = _man.Mouth + new Vector2(-9, 0); _breath.One(2.6f); }
		Stand();
	}
}

/// <summary>The board that's hung out, on its two chains.</summary>
public sealed partial class OpeningBoard : Control
{
	private double _t = 99;
	private readonly Control _swing = new() { MouseFilter = MouseFilterEnum.Ignore };
	private const float W = 560, H = 150, Chain = 128;

	public OpeningBoard(string name, string under)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Position = new Vector2(640, -40);
		AddChild(_swing);
		_swing.AddChild(new Chains());
		_swing.AddChild(TitleArt.Pic("board", -W / 2, Chain, W, 1, 4, 0));
		var size = 54;
		while (size > 24 && Print.Rye.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > W - 84) size--;
		var l = Kit.Wood(name, size, HorizontalAlignment.Center, Print.Paper, wrap: false);
		l.VerticalAlignment = VerticalAlignment.Center;
		_swing.AddChild(Kit.At(l, -W / 2, Chain + 22, W, 70));
		_swing.AddChild(Kit.At(Kit.Italic(under, 25, HorizontalAlignment.Center, Print.Paper, wrap: false), -W / 2, Chain + 90, W, 34));
	}

	/// <summary>How far down it has come: 1 is all the way.</summary>
	public float Down { set => _swing.Position = new Vector2(0, -(Chain + H + 40) * (1 - value)); }
	public void Swing() => _t = 0;

	public override void _Process(double delta)
	{
		_t += delta;
		_swing.RotationDegrees = _t > 4 ? 0 : 3.4f * MathF.Exp(-(float)_t * 1.5f) * MathF.Sin((float)_t * 5.2f);
	}

	private sealed partial class Chains : Prop
	{
		public override void _Draw()
		{
			foreach (var x in new[] { -W / 2 + 70, W / 2 - 70 })
				for (var i = 0; i < 9; i++)
				{
					var y = 4 + i * 14f;
					if (i % 2 == 0) { DrawArc(new Vector2(x, y), 6.5f, 0, 6.3f, 14, Print.Paper, 6, true); DrawArc(new Vector2(x, y), 6.5f, 0, 6.3f, 14, Print.Ink, 3, true); }
					else { DrawLine(new Vector2(x, y - 7), new Vector2(x, y + 7), Print.Paper, 7); DrawLine(new Vector2(x, y - 7), new Vector2(x, y + 7), Print.Ink, 3.6f); }
				}
		}
	}
}
