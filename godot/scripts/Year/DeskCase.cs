using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>A button of the desk's that's drawn, with no box of its own. What it says is on it as a card, for the keyboard's note and for a tester's list.</summary>
internal abstract partial class DeskButton : Button
{
	protected DeskButton()
	{
		FocusMode = FocusModeEnum.All;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
		MouseEntered += () => { if (!Disabled) Sfx.Play("tick", -14f, 0.15f); };
	}

	/// <summary>How far it has come up under the hand, and how far it's pushed down.</summary>
	protected float Up { get; private set; }
	protected bool Hot => !Disabled && (IsHovered() || HasFocus() && KeyboardAid.Keyboard);

	public override void _Process(double delta)
	{
		var want = Disabled ? 0 : IsPressed() ? -1f : Hot ? 1f : 0f;
		if (Math.Abs(want - Up) < 0.01f) return;
		Up = Motion.S(1) <= 0 ? want : Mathf.Lerp(Up, want, 1 - MathF.Exp(-(float)delta * 26));
		QueueRedraw();
	}

	/// <summary>A strip of type metal, with its face up: paper where it's inked, and the side of it under that.</summary>
	protected Rect2 Metal(Rect2 r, bool on)
	{
		var face = new Rect2(r.Position + new Vector2(0, 2 - 2 * Up), r.Size - new Vector2(0, 5));
		DrawRect(new Rect2(r.Position.X, face.Position.Y + 3, r.Size.X, r.End.Y - face.Position.Y - 3), new Color("8f887c"));
		DrawRect(new Rect2(r.Position.X, r.End.Y - 1.4f, r.Size.X, 1.4f), new Color("5b554d"));
		// (two nicks, so that the compositor knows which way up it is)
		foreach (var x in new[] { 26f, 34f }) DrawRect(new Rect2(r.Position.X + x, face.End.Y, 3, r.End.Y - face.End.Y), Print.Ink);
		DrawRect(face, on || Up > 0.4f ? Kit.White : Print.Paper);
		return face;
	}
}

/// <summary>
/// A line in the case, as a slug of type: what it says; whom it's to, or whether it's so; whether they've had it before; and about how many it
/// would bring. When it's in the frame its place is empty, and has only its name on it.
/// </summary>
internal sealed partial class DeskSlug : DeskButton
{
	private const float Right = 66, Pad = 10;
	public Slug S { get; private set; } = null!;
	/// <summary>Where it's to lie in the case.</summary>
	public float To { get; set; }
	public float High { get; private set; }
	private readonly float _w;
	private float _shown;
	private int _size = 15, _small = 16, _num = 21;
	private float _line;
	private readonly TextParagraph _text = new();
	private readonly List<(string Text, int Look, string Icon)> _tags = new();
	private readonly List<(string Text, int Look, string Icon, Vector2 At, int Size, bool Dot)> _set = new();
	private float _row;

	private readonly bool _post;
	public DeskSlug(Slug s, float w, bool post) { _w = w; _post = post; Set(s, true); }

	private FontFile Face => S.Kind == "quote" ? Print.FellIt : Print.Rye;
	public string Title => S.Kind == "quote" ? $"“{S.Text}”" : S.Kind == "claim" ? S.Text.ToUpperInvariant() : S.Text;
	/// <summary>Whether it isn't so, of this bottle; and what's to be said about that.</summary>
	public string? Amiss => S.Chips.FirstOrDefault(c => c.Of?.Kind == Stat.Truth && c.Of.Amount <= 0)?.Note;
	/// <summary>Where the words of it are, on the page.</summary>
	public Rect2 Words => new(GlobalPosition + new Vector2(Pad, 4), new Vector2(_w - Right - Pad * 2, High - 10));

	public void Set(Slug s, bool now)
	{
		S = s;
		if (now || Motion.S(1) <= 0) _shown = s.About;
		var room = _w - Right - Pad * 2 + 4;
		var most = s.Kind == "quote" ? LargePrint.Pick(18, 19, 20) : LargePrint.Wood(16);
		_size = DeskArt.Fit(Title, Face, room, most, s.Kind == "quote" ? 16 : Math.Min(13, most));
		// (what won't go on one line in a size that can be read is on two)
		if (DeskArt.Wide(Title, Face, _size) > room) _size = s.Kind == "quote" ? 17 : 14;
		_text.Clear();
		_text.Width = room;
		_text.LineSpacing = -2;
		_text.AddString(Title, Face, _size);
		_small = LargePrint.Pick(16, 17, 19);
		_num = DeskArt.Fit($"{s.About:#,0}", Print.Rye, Right - 12, 22, 13);
		_line = _text.GetSize().Y;
		
		_tags.Clear();
		foreach (var c in s.Chips)
		{
			if (c.Of?.Kind == Stat.Truth) _tags.Insert(0, (c.Of.Amount > 0 ? T("SO") : T("NOT SO"), c.Of.Amount > 0 ? 1 : 2, ""));
			else if (c.Text == T("new")) continue;
			else if (s.Used > 0 && c.Look == ChipLook.Likely && c == s.Chips[^1]) _tags.Add((F($"stale: {c.Text}"), 0, ""));
			else if (c.Icon == "speech") _tags.Add((c.Text.Length switch { 1 => T("a little talk"), 2 => T("some talk"), _ => T("a good deal of talk") }, 0, c.Icon));
			else _tags.Add((c.Text, 0, c.Icon));
		}
		if (s.Kind == "quote") _tags.Insert(Math.Min(1, _tags.Count), (s.Note, 0, ""));
		// set along the line, and on to a second if there's too much of it
		_set.Clear();
		_row = Print.FellIt.GetHeight(_small) - 1;
		float x = Pad, y = 0, edge = _w - Right - 2;
		var dot = false;
		foreach (var (text, look, icon) in _tags)
		{
			var size = look > 0 ? LargePrint.Wood(13) : _small;
			var font = look > 0 ? Print.Rye : Print.FellIt;
			var need = look > 0 ? DeskArt.Wide(text, font, size) + 20 : DeskArt.Wide(text, font, size) + (icon.Length > 0 ? 18 : 0);
			if (x > Pad && x + (dot ? 11 : 0) + need > edge) { x = Pad; y += _row; dot = false; }
			if (dot) x += 11;
			if (look == 0) size = DeskArt.Fit(text, font, edge - x - (icon.Length > 0 ? 18 : 0), size, 12);
			_set.Add((text, look, icon, new Vector2(x, y), size, dot));
			x += need;
			dot = look == 0;
		}
		High = MathF.Ceiling(_line + y + _row + 6);
		Size = CustomMinimumSize = new Vector2(_w, High);
		SetMeta("card", string.Join(" | ", new[] { Title + (s.Used > 0 ? $"  ({s.Used})" : ""), s.AboutWords, string.Join("; ", s.Chips.Where(c => c.Text.Length > 0).Select(c => c.Icon == "speech" ? F($"talk {c.Text}") : c.Text)), s.Kind == "quote" ? s.Note : "" }.Where(x => x.Length > 0)));
		var notes = (s.Kind == "quote" ? s.Note + Dot + "\n" : "") + Tickets.Notes(s.Chips.Where(c => c.Text != T("new")).Select(c => c.Icon == "speech" ? c with { Text = T("talk") } : c)) + (s.In ? "\n" + T("It’s in the frame. Press to lift it out.") : "");
		TooltipText = notes.Trim();
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		if (Math.Abs(_shown - S.About) > 0.5f) { _shown = Mathf.Lerp(_shown, S.About, 1 - MathF.Exp(-(float)delta * 12)); QueueRedraw(); }
		else if (_shown != S.About) { _shown = S.About; QueueRedraw(); }
	}

	public override void _Draw()
	{
		var r = new Rect2(0, 0, _w, High);
		Color ink, soft; float up;
		if (S.In)
		{
			// its place in the case, with nothing in it
			ink = Print.Paper; soft = new Color(Print.Paper, 0.82f); up = 1;
			DrawRect(r.Grow(-1), new Color(Print.Paper, 0.10f + 0.06f * Math.Max(0, Up)));
			DrawRect(new Rect2(1, 1, _w - 2, 3), Print.Table);
			DrawRect(r.Grow(-1.5f), new Color(Print.Paper, 0.7f), false, 1.4f);
		}
		else
		{
			var face = Metal(r, false);
			ink = Print.Ink; soft = new Color(Print.Ink, 0.86f); up = face.Position.Y;
		}
		_text.Draw(GetCanvasItem(), new Vector2(Pad, up + 1), ink);
		// whom it's to, or whether it's so
		var top = new Vector2(0, up + _line);
		foreach (var (text, look, icon, place, size, dot) in _set)
		{
			var at = top + place;
			if (look > 0)
			{
				var box = new Rect2(at.X, at.Y + 1, DeskArt.Wide(text, Print.Rye, size) + 12, _row - 4);
				var (fill, on) = look == 2 ? S.In ? (Print.Paper, Print.Ink) : (Print.Ink, Kit.White) : (new Color(0, 0, 0, 0), ink);
				DrawRect(box, fill);
				DrawRect(box.Grow(-0.5f), ink, false, 1.2f);
				DrawString(Print.Rye, new Vector2(at.X + 6, box.GetCenter().Y + size * 0.37f), text, HorizontalAlignment.Left, -1, size, on);
				continue;
			}
			if (dot) DrawCircle(at + new Vector2(-6, _small * 0.72f), 1.4f, soft);
			if (icon.Length > 0) { Year1885.Icon.Draw(this, icon, at + new Vector2(0, 3), 14, soft, S.In ? Print.Ink : Print.Paper); at.X += 18; }
			DrawString(Print.FellIt, at + new Vector2(0, Print.FellIt.GetAscent(_small) - 1), text, HorizontalAlignment.Left, -1, size, soft);
		}
		// and about how many it would bring
		DrawRect(new Rect2(_w - Right, up + 5, 1.2f, High - 15), new Color(ink, 0.45f));
		var n = $"{MathF.Round(_shown):#,0}";
		var what = _post ? T("letters") : S.About == 1 ? T("person") : T("people");
		var tall = High - 5;
		DrawString(Print.Rye, new Vector2(_w - Right + 2, up + tall / 2 + 3), n, HorizontalAlignment.Center, Right - 6, _num, ink);
		DrawString(Print.FellIt, new Vector2(_w - Right + 2, up + tall / 2 + 17), what, HorizontalAlignment.Center, Right - 6, LargePrint.Pick(15, 15, 16), soft);
	}
}

/// <summary>The case that the lines lie in: the one that would bring the most at the top. When something else in the frame is changed they're moved about in it.</summary>
internal sealed partial class DeskCase : Control
{
	private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
	private readonly Control _lie = new() { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ExpandFill };
	private readonly List<DeskSlug> _all = new();
	private readonly Label _none;
	private string _kind = "";
	private double _in = 9;
	public event Action<DeskSlug>? Picked;
	public IReadOnlyList<DeskSlug> All => _all;

	private readonly bool _post;
	public DeskCase(Rect2 at, bool post)
	{
		_post = post;
		Position = at.Position; Size = at.Size;
		MouseFilter = MouseFilterEnum.Ignore;
		_scroll.Position = new Vector2(4, 4); _scroll.Size = at.Size - new Vector2(6, 8);
		Print.InkScrollbar(_scroll, Print.Paper);
		_scroll.GetVScrollBar().CustomMinimumSize = new Vector2(10, 0);
		_scroll.AddChild(_lie);
		AddChild(_scroll);
		_none = Kit.Italic(T("Nobody has said anything yet that you could print. They will."), 19, color: Print.Paper);
		_none.Position = new Vector2(14, 12); _none.Size = at.Size - new Vector2(30, 20); _none.Visible = false;
		AddChild(_none);
	}

	public override void _Draw()
	{
		// a tray, with a rim to it
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Table);
		DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), new Color(Print.Paper, 0.8f), false, 2);
		DrawRect(new Rect2(4, 3, Size.X - 8, 1), new Color(Print.Paper, 0.25f));
	}

	public void Set(string kind, List<Slug> slugs)
	{
		var fresh = kind != _kind;
		_kind = kind;
		if (fresh || slugs.Count != _all.Count || slugs.Any(s => _all.All(a => a.S.Id != s.Id)))
		{
			foreach (var a in _all) { _lie.RemoveChild(a); a.QueueFree(); }
			_all.Clear();
			foreach (var s in slugs)
			{
				var b = new DeskSlug(s, Size.X - 22, _post);
				b.Pressed += () => Picked?.Invoke(b);
				_all.Add(b);
				_lie.AddChild(b);
			}
			_scroll.ScrollVertical = 0;
			_in = 0;
			fresh = true;
		}
		else
		{
			foreach (var b in _all) b.Set(slugs.First(s => s.Id == b.S.Id), false);
			_all.Sort((a, b) => slugs.FindIndex(s => s.Id == a.S.Id) - slugs.FindIndex(s => s.Id == b.S.Id));
			for (var i = 0; i < _all.Count; i++) _lie.MoveChild(_all[i], i);
		}
		var y = 0f;
		foreach (var b in _all) { b.To = y; if (fresh || Motion.S(1) <= 0) b.Position = new Vector2(0, y); y += b.High + 2; }
		_lie.CustomMinimumSize = new Vector2(Size.X - 22, Math.Max(0, y - 2));
		_none.Visible = _all.Count == 0;
		// up and down go along the case, whatever's in sight of it, and out at either end
		for (var i = 0; i < _all.Count; i++)
		{
			_all[i].FocusNeighborTop = i > 0 ? _all[i - 1].GetPath() : Over?.Invoke()?.GetPath() ?? new NodePath();
			_all[i].FocusNeighborBottom = i < _all.Count - 1 ? _all[i + 1].GetPath() : Below?.Invoke()?.GetPath() ?? new NodePath();
			_all[i].FocusNeighborLeft = _all[i].FocusNeighborRight = _all[i].GetPath();
		}
	}
	/// <summary>What there is above the case, and below it, for the arrow keys.</summary>
	public Func<Control?>? Over { get; set; }
	public Func<Control?>? Below { get; set; }

	public override void _Process(double delta)
	{
		_in += delta;
		var still = Motion.S(1) <= 0;
		for (var i = 0; i < _all.Count; i++)
		{
			var b = _all[i];
			var y = still || Math.Abs(b.Position.Y - b.To) < 0.4f ? b.To : Mathf.Lerp(b.Position.Y, b.To, 1 - MathF.Exp(-(float)delta * 16));
			// the drawer's pulled out, and they slide up against the end of it
			var f = still ? 1 : Math.Clamp(((float)_in - Math.Min(i, 8) * 0.022f) / Math.Max(0.01f, Motion.S(0.16f)), 0, 1);
			b.Position = new Vector2(60 * (1 - Cues.Eased(f, Ease.Out)), y);
		}
	}
}

/// <summary>A size of notice: how much of the page it takes, what it's called, and what it would bring in, less what it costs.</summary>
internal sealed partial class DeskSize : DeskButton
{
	public int N { get; }
	private readonly string _name;
	private SizeOf _s = null!;
	private bool _on, _sum;
	private readonly bool _post;
	public DeskSize(int n, string name, bool post) { N = n; _name = name; _post = post; }

	public void Set(SizeOf s, bool on, bool sum, bool shut)
	{
		_s = s; _on = on; _sum = sum; Disabled = shut;
		SetMeta("card", $"{_name} {Game.Money(s.Cents)}" + (sum ? " | " + s.Words + " | " + s.Sum : "") + (s.Shut.Length > 0 ? " | " + s.Shut : ""));
		TooltipText = s.Shut.Length > 0 ? s.Shut : sum ? s.Sum : F($"It costs {Game.Cents(s.Cents)}.");
		QueueRedraw();
	}

	public override void _Draw()
	{
		var r = new Rect2(Vector2.Zero, Size);
		var dim = Disabled ? 0.62f : 1;
		var (fill, ink) = _on ? (Print.Paper, Print.Ink) : (Hot ? new Color("3a3434") : Print.Ink, new Color(Print.Paper, dim));
		DrawRect(r, fill);
		DrawRect(r.Grow(-1), new Color(Print.Paper, Disabled ? 0.45f : 1), false, Hot && !_on ? 3 : 2);
		if (_on) DrawRect(r.Grow(-4), Print.Ink, false, 1);
		// how much of the page it is
		var pg = new Rect2(9, r.Size.Y / 2 - 17, 25, 34);
		DrawRect(pg, _on ? Kit.White : Print.Table);
		DrawRect(pg, ink, false, 1.4f);
		DrawRect(new Rect2(pg.Position + new Vector2(3, 3), new Vector2(19, 2.4f)), ink);
		var part = _post ? N switch { 0 => new Rect2(12, 9, 9, 8), 1 => new Rect2(9, 9, 12, 12), 2 => new Rect2(9, 9, 12, 22), _ => new Rect2(3, 9, 19, 22) } : N switch { 0 => new Rect2(9, 9, 7, 9), 1 => new Rect2(9, 9, 7, 21), _ => new Rect2(9, 9, 13, 21) };
		for (var y = 9f; y < 31; y += 3) DrawRect(new Rect2(pg.Position + new Vector2(3, y), new Vector2(19, 1)), new Color(ink, ink.A * 0.45f));
		DrawRect(new Rect2(pg.Position + part.Position, part.Size), ink);

		const float X = 41;
		var w = r.Size.X - X - 7;
		var net = Game.Signed(_s.Clears);
		var gets = F($"{Game.Cents(_s.Clears + _s.Cents)}, less {Game.Cents(_s.Cents)}");
		void Net(float x, float y, int px)
		{
			// a loss is turned inside out
			if (_s.Clears < 0) DrawRect(new Rect2(x - 4, y - 15, DeskArt.Wide(net, Print.Rye, px) + 8, 18), ink);
			DrawString(Print.Rye, new Vector2(x, y), net, HorizontalAlignment.Left, -1, px, _s.Clears >= 0 ? ink : _on ? Kit.White : Print.Ink);
		}
		if (_sum && _s.Shut.Length == 0 && r.Size.Y < 56)
		{
			// (a low one has it at the right)
			var ns2 = DeskArt.Fit(net, Print.Rye, w * 0.46f, 17, 11);
			var nw = DeskArt.Wide(net, Print.Rye, ns2);
			DrawString(Print.Rye, new Vector2(X, 19), _name, HorizontalAlignment.Left, -1, DeskArt.Fit(_name, Print.Rye, w, LargePrint.Wood(13), 11), ink);
			DrawString(Print.FellIt, new Vector2(X, 38), gets, HorizontalAlignment.Left, -1, DeskArt.Fit(gets, Print.FellIt, w - nw - 14, LargePrint.Pick(17, 17, 19), 12), ink);
			Net(r.Size.X - nw - 11, 38, ns2);
			return;
		}
		var size = DeskArt.Fit(_name, Print.Rye, w, LargePrint.Wood(14), 11);
		var top = r.Size.Y / 2 - (_sum && _s.Shut.Length == 0 ? 27 : 17);
		DrawString(Print.Rye, new Vector2(X, top + 13), _name, HorizontalAlignment.Left, -1, size, ink);
		if (!_sum || _s.Shut.Length > 0)
		{
			DrawString(Print.Rye, new Vector2(X, top + 33), Game.Money(_s.Cents), HorizontalAlignment.Left, -1, 17, ink);
			return;
		}
		// what comes in, less what it costs, and what that leaves
		DrawString(Print.FellIt, new Vector2(X, top + 31), gets, HorizontalAlignment.Left, -1, DeskArt.Fit(gets, Print.FellIt, w, LargePrint.Pick(17, 17, 19), 13), ink);
		Net(X, top + 50.5f, DeskArt.Fit(net, Print.Rye, w - 6, 17, 12));
	}
}

/// <summary>One of the three drawers of the case, or one of the bottles: pulled out, it's paper; and a drawer has a tick on it once there's something from it in the frame.</summary>
internal sealed partial class DeskTab : DeskButton
{
	private readonly string _says;
	private readonly int _type;
	private bool _on, _done, _wanted;
	private readonly bool _box;
	private double _t;
	public DeskTab(string says, int type, bool box) { _says = says; _type = type; _box = box; SetMeta("card", says); }
	/// <summary>The largest type that all of them go into a place in.</summary>
	public static int Common(IEnumerable<string> all, float w, bool box) => all.Min(s => DeskArt.Fit(s, Print.Rye, w - (box ? 22 : 0) - 12, LargePrint.Wood(14), 10));
	public void Set(bool on, bool done = false, bool wanted = false) { (_on, _done, _wanted) = (on, done, wanted); QueueRedraw(); }
	public override void _Process(double delta) { base._Process(delta); if (!_wanted || !Motion.Boils) return; var was = (int)(_t * 2.4); _t += delta; if ((int)(_t * 2.4) != was) QueueRedraw(); }

	public override void _Draw()
	{
		var r = new Rect2(Vector2.Zero, Size);
		var ink = _on ? Print.Ink : Print.Paper;
		DrawRect(r, _on ? Print.Paper : Hot ? new Color("3a3434") : Print.Ink);
		DrawRect(r.Grow(-1), Print.Paper, false, Hot && !_on ? 3 : 2);
		var side = _box ? 22f : 0;
		var size = _type;
		var w = DeskArt.Wide(_says, Print.Rye, size);
		var x = (r.Size.X - w - side) / 2 + side;
		if (_box)
		{
			var b = new Rect2(x - 22, r.Size.Y / 2 - 7, 14, 14);
			DrawRect(b, ink, false, 1.6f);
			if (_done) Year1885.Icon.Tick(this, b.Position + new Vector2(-1, -4), 18, ink);
			// (the next of them that's wanted is pointed at)
			else if (_wanted && (int)(_t * 2.4) % 2 == 0) DrawRect(b.Grow(-3.4f), ink);
		}
		DrawString(Print.Rye, new Vector2(x, r.Size.Y / 2 + size * 0.36f), _says, HorizontalAlignment.Left, -1, size, ink);
	}
}

/// <summary>A slug on its way from the case to the frame, or back: up off the one, over, and down on the other.</summary>
internal sealed partial class DeskFlier : Prop
{
	private readonly string _text; private readonly FontFile _font; private readonly int _a, _b;
	private float _f;
	private readonly Vector2 _size;
	public DeskFlier(string text, FontFile font, int from, int to)
	{
		(_text, _font, _a, _b) = (text, font, from, to);
		_size = new Vector2(Math.Min(360, DeskArt.Wide(text, font, from)) + 20, from + 16);
	}

	/// <summary>Part of the way from the middle of one place to the middle of another.</summary>
	public void Fly(Vector2 from, Vector2 to, float f)
	{
		_f = f;
		var over = from.Lerp(to, 0.5f) - new Vector2(0, 60 + 0.12f * from.DistanceTo(to));
		Position = from.Lerp(over, f).Lerp(over.Lerp(to, f), f);
		RotationDegrees = (to.X < from.X ? -1 : 1) * 8 * MathF.Sin(f * MathF.PI);
		Scale = Vector2.One * (Mathf.Lerp(1, _b / (float)_a, f) * (1 + 0.16f * MathF.Sin(f * MathF.PI)));
		QueueRedraw();
	}

	public override void _Draw()
	{
		var lift = 5 + 16 * MathF.Sin(_f * MathF.PI);
		var r = new Rect2(-_size / 2, _size);
		DrawRect(new Rect2(r.Position + new Vector2(lift * 0.5f, lift), r.Size), new Color(Print.Ink, 0.24f));
		DrawRect(new Rect2(r.Position.X, r.Position.Y + 4, r.Size.X, r.Size.Y), new Color("8f887c"));
		DrawRect(r, Print.Ink);
		DrawRect(r.Grow(-1.2f), Kit.White);
		DrawString(_font, new Vector2(r.Position.X + 8, _a * 0.36f), _text, HorizontalAlignment.Center, r.Size.X - 16, _a, Print.Ink);
	}
}
