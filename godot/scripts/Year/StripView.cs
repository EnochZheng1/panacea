using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The strip along the top of every screen on which there's something to decide: the menu, the Book, what day it is, what the year is for and
/// how much of it is still to find, and the shop's figures. There's one of it, it's kept by <see cref="YearMain"/>, and it stays where it is
/// while the screens change under it. When a choice moves a figure, a ticket comes up to it from wherever the choice was made, and the figure
/// rolls over; when a figure gets to be dangerous its cell is turned inside out, and has a word in place of its name.
/// </summary>
public partial class StripView : Control
{
	public const float High = 56;
	private readonly YearMain _main;
	private readonly Button _menu, _book;
	private readonly Rolling _date = new(Face.Wood, 17), _under = new(Face.Italic, 19);
	private readonly GoalCell _goal = new();
	private readonly List<FigureCell> _cells = new();
	private readonly Control _air = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly NoteSlip _note = new();
	private readonly Banner _banner = new();
	private string _set = "", _lang = "";
	private Strip? _now;
	private float _bookWide = 90;

	/// <summary>True while the figures are to be left as they were: the presses are running, or the page is being read.</summary>
	public bool Held { get; set; }

	public StripView(YearMain main)
	{
		_main = main;
		Size = CustomMinimumSize = new Vector2(1280, High);
		MouseFilter = MouseFilterEnum.Stop;
		LargePrint.NoFit(this);
		_menu = Small("☰", () => main.ShowCard(new YearMenu(main)), 17);
		_book = Small(T("THE BOOK"), () => main.ShowCard(new BookCard(main)), 14);
		foreach (var c in new Control[] { _date, _under, _goal }) AddChild(c);
		_goal.Pressed += () => main.ShowList(0);
		_goal.Shown += on => Note(on ? _goal : null);
		AddChild(_menu);
		AddChild(_book);
		AddChild(_banner);
		AddChild(_air);
		AddChild(_note);
		Told.Flew += Take;
		Cues.Finished += Home;
	}

	public override void _ExitTree() { Told.Flew -= Take; Cues.Finished -= Home; }

	private static Button Small(string text, Action pressed, int size)
	{
		var b = Print.Button(text, size);
		foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) { var box = (StyleBoxFlat)b.GetThemeStylebox(s).Duplicate(); box.SetContentMarginAll(0); b.AddThemeStyleboxOverride(s, box); }
		b.Pressed += pressed;
		return b;
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(0, 0, 1280, High), Kit.White);
		DrawRect(new Rect2(0, 50.5f, 1280, 2.6f), Print.Ink);
		DrawRect(new Rect2(0, 55, 1280, 1), Print.Ink);
	}

	// ---------- how it stands ----------

	/// <summary>As it stands, at once.</summary>
	public void Set(Strip now)
	{
		Lay(now);
		_date.Turn(now.Date, 1);
		_under.Turn(now.Under, 1);
		_goal.Set(now.Goal);
		foreach (var (c, cell) in _cells.Zip(now.Cells)) c.Set(cell);
	}

	/// <summary>As it stands, with whatever's different rolling over to it.</summary>
	public void Move(Strip now)
	{
		Lay(now);
		_date.Turn(now.Date, 1);
		_under.Turn(now.Under, 1);
		_goal.Move(now.Goal, Filled);
		foreach (var (c, cell) in _cells.Zip(now.Cells)) c.Move(cell);
	}

	/// <summary>One figure, by its id, to so much; the slip of what the month came to counts them up with it.</summary>
	public void Roll(string id, double to)
	{
		if (_cells.FirstOrDefault(c => c.Id == id) is { } cell) { cell.Move(cell.Now with { Value = to, Figure = Figure(id, to, cell.Now.Figure) }); }
	}
	public void Roll(BigGoal goal) => _goal.Move(goal);
	/// <summary>Which bar is up.</summary>
	public string Goal => _goal.Kind;
	/// <summary>The bar of one kind that has its stamp on, if it has.</summary>
	private BigGoal? Filled(string kind) => _main.Game_?.Bars().LastOrDefault(b => b.Kind == kind && b.Stamp.Length > 0);

	private static string Figure(string id, double v, string was) => id switch
	{
		"till" => v >= 10000 ? Game.Cents((long)Math.Round(v)) : Game.Money((int)Math.Round(v)),
		"name" or "talk" => $"{v:0}",
		"regulars" or "letters" => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture),
		_ => was,
	};

	/// <summary>How wide each is, for the year that it is. Whatever's over goes to the goal.</summary>
	private static float Base(string id, int cells) => id switch
	{
		"till" => cells == 5 ? 112 : 108, "name" => cells == 5 ? 94 : 90, "talk" => cells == 5 ? 88 : 82, "regulars" => cells == 5 ? 90 : 74,
		"still" => 92, "letters" => 98, "oil" => 78, "worth" => 140, "boxes" => 124, "papers" => 104, _ => 86,
	};

	private void Lay(Strip now)
	{
		_now = now;
		if (_lang != Code)
		{
			_lang = Code;
			_book.Text = T("THE BOOK");
			foreach (var b in new[] { _menu, _book }) b.AddThemeFontOverride("font", Print.Rye);
			_set = "";
		}
		_bookWide = Math.Max(64, MathF.Ceiling(Print.Rye.GetStringSize(_book.Text, HorizontalAlignment.Left, -1, 15).X) + 14);
		var ids = string.Join(",", now.Cells.Select(c => c.Id));
		if (ids != _set)
		{
			_set = ids;
			foreach (var c in _cells) { RemoveChild(c); c.QueueFree(); }
			_cells.Clear();
			foreach (var c in now.Cells)
			{
				var cell = new FigureCell(c);
				cell.Shown += on => Note(on ? cell : null);
				cell.Pressed += () => _main.ShowList(cell.Id == "list" ? 0 : 1);
				_cells.Add(cell);
				AddChild(cell);
				MoveChild(cell, _menu.GetIndex());
			}
		}
		Kit.At(_menu, 10, 8, 34, 36);
		Kit.At(_book, 50, 8, _bookWide, 36);
		var x = 50 + _bookWide + 12;
		var dw = Math.Max(now.Cells.Count == 5 ? 172 : 150, MathF.Ceiling(Math.Max(_date.Wide(now.Date), _under.Wide(now.Under))) + 4);
		if (Code == "zh") dw = MathF.Ceiling(Math.Max(_date.Wide(now.Date), _under.Wide(now.Under))) + 12;
		_date.Put(x, 4, dw, 24, 19);
		_under.Put(x, 27, dw, 24, 17);
		x += dw + 10;
		var wide = now.Cells.Select(c => Math.Max(Base(c.Id, now.Cells.Count), FigureCell.Need(c))).ToList();
		var gw = Math.Min(418, 1276 - x - 10 - wide.Sum());
		_goal.Put(x, gw);
		x += gw + 10;
		for (var i = 0; i < _cells.Count; i++) { _cells[i].Put(x, wide[i]); x += wide[i]; }
	}

	/// <summary>What there isn't room for on it, if there's anything: for the test of every strip there is.</summary>
	public string? Tight => _goal.Cut ? $"goal {_goal.Size.X:0}: {_now?.Goal.Short} / {_now?.Goal.Word}" : _cells.Count > 0 && _cells[^1].Position.X + _cells[^1].Size.X > 1279 ? $"ends at {_cells[^1].Position.X + _cells[^1].Size.X:0}" : _date.Position.X + _date.Wide(_now!.Date) > _goal.Position.X ? "date " + _now.Date : null;

	/// <summary>Where a figure is on the page; null if it isn't on the strip.</summary>
	public Vector2? Of(Stat stat) => Id(stat) is not { } id ? null : id == "goal" ? _goal.Position + new Vector2(_goal.Size.X * 0.5f, 34) : _cells.FirstOrDefault(c => c.Id == id) is { } c ? c.Position + new Vector2(30, 24) : null;
	private static string? Id(Stat stat) => stat switch
	{
		Stat.Till => "till", Stat.Name => "name", Stat.Talk => "talk", Stat.Regulars => "regulars", Stat.Debt or Stat.Goal or Stat.Ward => "goal",
		Stat.Still => "still", Stat.Lamp => "oil", Stat.Letters => "letters", _ => null,
	};

	// ---------- what moves ----------

	/// <summary>A ticket flies up to a figure, and it rolls over by so much.</summary>
	public void Take(Told t, Vector2 from)
	{
		if (_main.Game_ is not { } g || !Visible || Of(t.Stat) is not { } to) return;
		var first = First(t.Stat);
		void Land()
		{
			_flying--;
			if (Held) return;
			var now = g.StripNow();
			_goal.Move(now.Goal, Filled);
			var id = Id(t.Stat);
			for (var i = 0; i < _cells.Count && i < now.Cells.Count; i++) if (now.Cells[i].Id == id) _cells[i].Move(now.Cells[i]);
			Sound(t);
			if (first != null) Hang(first, t.Stat);
		}
		_flying++;
		if (Motion.S(1) <= 0) { Land(); return; }
		var chip = g.ChipOf(new Effect(t.Stat, t.Who, t.Amount));
		var flier = new FlyingTicket(chip with { Look = ChipLook.Certain });
		_air.AddChild(flier);
		flier.Fly(from, to, 0);
		Cues.On(this).Over(0, 0.35f, f => flier.Fly(from, to, f), Ease.Both).At(0.35f, () => { flier.QueueFree(); Land(); }).Go();
	}
	private int _flying;

	/// <summary>A ticket of somebody else's making, flown to a figure; and then whatever it does there.</summary>
	public void Send(Stat stat, Chip chip, Vector2 from, Action land)
	{
		if (!Visible || Of(stat) is not { } to || Motion.S(1) <= 0) { land(); return; }
		var flier = new FlyingTicket(chip);
		_air.AddChild(flier);
		flier.Fly(from, to, 0);
		Cues.On(this).Over(0, 0.35f, f => flier.Fly(from, to, f), Ease.Both).At(0.35f, () => { flier.QueueFree(); land(); }).Go();
	}

	/// <summary>Everything that a press has done on some other screen than the counter, seen to be done: from wherever it was pressed.</summary>
	public void Catch(IEnumerable<Told> all, Vector2 from)
	{
		var list = all.Where(t => Of(t.Stat) != null).ToList();
		if (list.Count == 0) { if (_main.Game_ is { } g) Move(g.StripNow()); return; }
		var c = Cues.On(this);
		for (var i = 0; i < list.Count; i++) { var t = list[i]; c.At(i * 0.09f, () => Take(t, from)); }
		c.At(list.Count * 0.09f + 0.36f, () => { if (_main.Game_ is { } g) Move(g.StripNow()); });
		c.Go();
	}

	/// <summary>Everything's where it belongs: whatever was in the air has landed.</summary>
	private void Home()
	{
		if (Held || !Visible || _main.Game_ is not { } g || !IsInsideTree()) return;
		Set(g.StripNow());
	}

	private static void Sound(Told t)
	{
		var up = t.Amount > 0;
		switch (t.Stat)
		{
			case Stat.Name: Sfx.Play(up ? "name_up" : "name_down"); break;
			case Stat.Talk: Sfx.Play(up ? "talk_up" : "talk_down"); break;
			case Stat.Till: break; // the till has its own
			default: Sfx.Play(up ? "up" : "down"); break;
		}
	}

	// ---------- the first time ----------

	private readonly HashSet<string> _known = new();
	/// <summary>What there is to say of a figure the first time that it ever moves; null after that.</summary>
	private string? First(Stat stat)
	{
		if (_main.Game_ is not { } g || Id(stat) is not { } id || _known.Contains(id)) return null;
		_known.Add(id);
		// it's in the log, so nobody has to remember it: only this month's, and none before
		if (g.S.Books.Count > 1 || g.S.Changes.Any(c => c.Stat == stat && c.Month < g.S.Month)) return null;
		return id switch
		{
			"till" => T("The till. Bottles bring it up. The rent, the boy and the notice come out of it when the month’s over."),
			"name" => T("Good name: what the ward says for you. At sixty they’d find what you’re short, on Christmas Eve."),
			"talk" => T("Talk: what the ward says against you. It dies down, if it’s let. Too much, and any death brings the coroner."),
			"regulars" => T("Regulars: people who come back for it. A bottle that does something brings them, and so does one that they can’t leave off."),
			_ => null,
		};
	}
	/// <summary>Another game: nothing in it has ever moved, as far as anybody has been told.</summary>
	public void Forget(bool all) { if (all) { _known.Clear(); _now = null; _set = ""; _goal.Forget(); } _note.Away(); _banner.Away(); }
	/// <summary>It has never been set: a game that was put away in the middle of a page.</summary>
	public bool Fresh => _now == null;

	private void Hang(string words, Stat stat)
	{
		var at = Id(stat) == "goal" ? (Control)_goal : _cells.First(c => c.Id == Id(stat));
		_note.Hang(at.Position.X, at.Size.X, words);
	}

	private bool _byKey;

	/// <summary>The note under whatever's pointed at, or has the keyboard.</summary>
	private void Note(Control? of)
	{
		_byKey = of != null && KeyboardAid.Keyboard && of.HasFocus();
		if (of == null || _now == null) { _note.Put(null, "", "", 0); return; }
		if (of is GoalCell) { _note.Put(of.Position.X, _now.Goal.Title, _now.Goal.Note, of.Size.X); return; }
		var cell = (FigureCell)of;
		if (cell.Id == "list") { _note.Put(of.Position.X, T("The list"), cell.Now.Note + Space + T("G opens it, wherever you are."), of.Size.X); return; }
		var name = _main.Game_?.FiguresNow().FirstOrDefault(f => f.Icon == cell.Now.Icon) is { Name.Length: > 0 } f ? f.Name : cell.Now.Name;
		_note.Put(of.Position.X, Game.Cap(name) + T(": ") + cell.Now.Figure, cell.Now.Note, of.Size.X);
	}

	public override void _Input(InputEvent e)
	{
		if (!IsVisibleInTree()) return;
		// (a note that the keyboard brought up is put away as soon as there's a hand on the mouse)
		if (_byKey && e is InputEventMouseMotion { Relative: var by } && by.LengthSquared() > 0) Note(null);
		if (e is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }) { _note.Pressed(); _banner.Pressed(); }
		if (e is not InputEventKey { Pressed: true, Echo: false } k || k.CtrlPressed || k.AltPressed || k.MetaPressed || GetViewport().GuiGetFocusOwner() is LineEdit) return;
		var leaf = k.Unicode == '?' || k.Keycode == Key.Question || k.Keycode == Key.Slash && k.ShiftPressed ? 1 : k.Keycode == Key.G ? 0 : k.Keycode == Key.H ? 2 : -1;
		if (leaf < 0 || !_main.MayList) return;
		GetViewport().SetInputAsHandled();
		_main.ShowList(leaf);
	}

	/// <summary>Something on the list has been ticked, or has gone for good: it's set across the strip for a moment, in wood. Nothing waits for it.</summary>
	public void Announce(string what, bool lost, string under, float after = 0) => _banner.Say(what, lost, under, after);

	// ---------- the first time that it's seen ----------

	/// <summary>Let down like a board, the first time: what's owed first, counting up, and then the figures one after another.</summary>
	public void Hang(Strip now)
	{
		Set(now);
		if (Motion.S(1) <= 0) return;
		var parts = new List<Control> { _menu, _book, _date, _under };
		foreach (var p in parts.Concat(_cells)) p.Modulate = Colors.Transparent;
		_goal.Count(0);
		var c = Cues.On(this);
		c.Over(0, 0.34f, f => Position = new Vector2(0, -High * (1 - f)), Ease.Drop);
		c.Sound(0.05f, "flats", 0, 1.2f).Sound(0.2f, "board");
		c.Over(0.34f, 0.5f, _goal.Count, Ease.Out);
		foreach (var p in parts) c.Over(0.5f, 0.15f, f => p.Modulate = new Color(1, 1, 1, f));
		for (var i = 0; i < _cells.Count; i++)
		{
			var cell = _cells[i];
			var home = cell.Position;
			c.Over(0.62f + i * 0.1f, 0.18f, f => { cell.Modulate = new Color(1, 1, 1, Math.Min(1, f * 2)); cell.Position = home + new Vector2(0, -20 * (1 - f)); }, Ease.Back);
			c.Sound(0.62f + i * 0.1f, "tick", 0, 0.9f + i * 0.08f);
		}
		c.Go();
	}

	// ---------- the pieces of it ----------

	public enum Face { Wood, Roman, Italic }

	/// <summary>A line of type that turns over to the next one, letter by letter from the right, like the wheels of a till: only what's different moves.</summary>
	private sealed partial class Rolling : Control
	{
		private readonly Face _face;
		private readonly int _size;
		private string _now = "", _was = "";
		private float _f = 1, _base;
		private int _way = 1;
		private Color _ink = Print.Ink;
		public bool Right { get; set; }
		/// <summary>For whoever reads the page out: the words that are there now.</summary>
		private readonly Label _said = new() { SelfModulate = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };

		public Rolling(Face face, int size) { _face = face; _size = size; ClipContents = true; MouseFilter = MouseFilterEnum.Ignore; AddChild(_said); }
		private FontFile Font => _face switch { Face.Wood => Print.Rye, Face.Roman => Print.Fell, _ => Print.FellIt };
		public float Wide(string s) => Font.GetStringSize(s, HorizontalAlignment.Left, -1, Px).X;
		/// <summary>A point or two smaller, if it's a long one.</summary>
		public int Less { get; set; }
		private int Px => _size - Less;
		public string Text => _now;
		public Color Ink { set { if (_ink != value) { _ink = value; QueueRedraw(); } } }

		public void Put(float x, float y, float w, float h, float line) { Position = new Vector2(x, y); Size = new Vector2(w, h); _base = line; _said.Size = Size; QueueRedraw(); }
		public void Set(string s) { _now = _was = s; _f = 1; _said.Text = s; QueueRedraw(); }
		public void Turn(string s, int way)
		{
			if (s == _now) return;
			_said.Text = s;
			if (_now.Length == 0 || Motion.S(1) <= 0) { Set(s); return; }
			_was = _now; _now = s; _way = way; _f = 0;
			QueueRedraw();
		}

		public override void _Process(double delta)
		{
			if (_f >= 1) return;
			_f = Math.Min(1, _f + (float)delta / Math.Max(0.01f, Motion.S(0.38f)));
			QueueRedraw();
		}

		public override void _Draw()
		{
			var font = Font;
			if (_f >= 1) { Say(_now, 0, _base, 1); return; }
			// what's the same at either end stays where it is
			int a = 0, z = 0;
			while (a < _now.Length && a < _was.Length && _now[a] == _was[a]) a++;
			while (z < _now.Length - a && z < _was.Length - a && _now[^(z + 1)] == _was[^(z + 1)]) z++;
			float W(string s) => font.GetStringSize(s, HorizontalAlignment.Left, -1, Px).X;
			string head = _now[..a], tail = _now[(_now.Length - z)..], was = _was[a..(_was.Length - z)], now = _now[a..(_now.Length - z)];
			var e = 1 - MathF.Pow(1 - _f, 3);
			float all = Mathf.Lerp(W(_was), W(_now), e), x = Right ? Size.X - all : 0, mid = Mathf.Lerp(W(was), W(now), e);
			Say(head, x, _base, 1, true);
			x += W(head);
			for (var i = 0; i < Math.Max(was.Length, now.Length); i++)
			{
				// from the right, one wheel a little after another
				var late = Math.Min(0.4f, 0.1f * i);
				var f = Math.Clamp((_f - late) / (1 - 0.4f), 0, 1);
				f = 1 - MathF.Pow(1 - f, 3);
				var up = _way >= 0 ? 1 : -1;
				if (i < was.Length) { var n = was.Length - 1 - i; Say(was[n].ToString(), x + mid - W(was[n..]), _base - up * 26 * f, 1, true); }
				if (i < now.Length) { var n = now.Length - 1 - i; Say(now[n].ToString(), x + mid - W(now[n..]), _base + up * 26 * (1 - f), 1, true); }
			}
			Say(tail, x + mid, _base, 1, true);
			void Say(string s, float at, float line, float alpha, bool placed = false)
			{
				if (s.Length == 0) return;
				if (!placed && Right) at = Size.X - font.GetStringSize(s, HorizontalAlignment.Left, -1, Px).X;
				DrawString(font, new Vector2(at, line), s, HorizontalAlignment.Left, -1, Px, new Color(_ink, alpha));
			}
		}
	}

	/// <summary>A piece of the strip that can be pointed at, or stopped at with the keyboard, and has a note.</summary>
	private abstract partial class Piece : Control
	{
		public event Action<bool>? Shown;
		public event Action? Pressed;
		private bool _over;
		private double _t = -1;
		protected Piece()
		{
			FocusMode = FocusModeEnum.All;
			MouseFilter = MouseFilterEnum.Stop;
			MouseEntered += () => { _over = true; _t = 0; };
			MouseExited += () => { _over = false; _t = -1; Shown?.Invoke(false); };
			FocusEntered += () => { if (KeyboardAid.Keyboard) Shown?.Invoke(true); };
			FocusExited += () => Shown?.Invoke(false);
		}
		public override void _Process(double delta)
		{
			if (_t < 0) return;
			_t += delta;
			if (_t > 0.12) { _t = -1; if (_over) Shown?.Invoke(true); }
		}
		public override void _GuiInput(InputEvent e)
		{
			if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } || e.IsActionPressed("ui_accept")) { AcceptEvent(); Sfx.Play("ticket"); Callable.From(() => Pressed?.Invoke()).CallDeferred(); }
		}
	}

	/// <summary>One figure: its picture, the figure, whether it's more or less than when the last book was shut, and its name.</summary>
	private sealed partial class FigureCell : Piece
	{
		public Cell Now { get; private set; }
		public string Id => Now.Id;
		private readonly Rolling _figure = new(Face.Wood, 18), _name = new(Face.Italic, 19);
		private readonly Control _in = new() { MouseFilter = MouseFilterEnum.Ignore };
		private bool _turned, _to;
		private float _flip = 1, _hop = 1, _stamp = 1, _fell = 1;

		public FigureCell(Cell now)
		{
			Now = now; _turned = _to = now.Turned;
			if (now.Id == "list") MouseDefaultCursorShape = CursorShape.PointingHand;
			AddChild(_in);
			_in.AddChild(_figure); _in.AddChild(_name);
			_in.Draw += Print1;
			_figure.Set(now.Figure); _name.Set(now.Name);
		}

		public static float Need(Cell c) => MathF.Ceiling(Math.Max(24 + Print.Rye.GetStringSize(c.Figure, HorizontalAlignment.Left, -1, 18).X + (c.Trend != 0 ? 15 : 0), Print.FellIt.GetStringSize(c.Name, HorizontalAlignment.Left, -1, 19).X)) + 11;

		public void Put(float x, float w)
		{
			Position = new Vector2(x - 5, 0);
			Size = _in.Size = new Vector2(w, 50);
			_in.PivotOffset = new Vector2(w / 2, 26);
			_figure.Put(29, 3, w - 29, 24, 20);
			_name.Put(5, 27, w - 5, 23, 17);
			Colors_();
		}

		private void Colors_() { _figure.Ink = _name.Ink = _turned ? Kit.White : Print.Ink; _in.QueueRedraw(); }

		public void Set(Cell c)
		{
			// (one more of them, or one fewer, is always to be seen; and what's being seen is let be)
			if (c.Id == "list" && Motion.S(1) > 0 && (_fell < 1 || Math.Abs(c.Value - Now.Value) > 0.01)) { Move(c); return; }
			Now = c; _turned = _to = c.Turned; _flip = _hop = _stamp = _fell = 1;
			_in.Scale = Vector2.One; _in.Position = Vector2.Zero;
			_figure.Set(c.Figure); _name.Set(c.Name);
			Colors_();
		}

		public void Move(Cell c)
		{
			if (Motion.S(1) <= 0) { Set(c); return; }
			var way = c.Value >= Now.Value ? 1 : -1;
			if (c.Figure != Now.Figure || Math.Abs(c.Value - Now.Value) > 0.01) { _hop = 0; if (c.Id == "list") { if (way > 0) _stamp = 0; else { _fell = 0; Sfx.Play("down"); } } }
			_figure.Turn(c.Figure, way);
			if (c.Turned != _to) { _to = c.Turned; _flip = 0; if (_to) Sfx.Play("warning"); }
			else if (!_to || c.Name != Now.Name) _name.Turn(c.Name, 1);
			Now = c;
			_in.QueueRedraw();
		}

		public override void _Process(double delta)
		{
			base._Process(delta);
			if (_hop < 1) { _hop = Math.Min(1, _hop + (float)delta / Math.Max(0.01f, Motion.S(0.42f))); _in.Position = new Vector2(0, -3.4f * MathF.Sin(_hop * MathF.PI)); }
			if (_stamp < 1) { _stamp = Math.Min(1, _stamp + (float)delta / Math.Max(0.01f, Motion.S(0.4f))); _in.QueueRedraw(); }
			// (one fewer: it's black for as long as it takes to see it, and shaken)
			if (_fell < 1)
			{
				_fell = Math.Min(1, _fell + (float)delta / Math.Max(0.01f, Motion.S(1.5f)));
				var on = _fell < 0.72f;
				if (on != _turned && _to == Now.Turned && !Now.Turned) { _turned = on; Colors_(); }
				_in.Position = new Vector2(_fell < 0.3f ? 3 * MathF.Sin(_fell * 90) * (1 - _fell / 0.3f) : 0, _in.Position.Y);
				_in.QueueRedraw();
			}
			if (_flip >= 1) return;
			_flip = Math.Min(1, _flip + (float)delta / Math.Max(0.01f, Motion.S(0.34f)));
			if (_flip >= 0.5f && _turned != _to) { _turned = _to; _name.Set(Now.Name); Colors_(); }
			_in.Scale = new Vector2(1, Math.Max(0.02f, Math.Abs(MathF.Cos(_flip * MathF.PI))));
		}

		private void Print1()
		{
			var (ink, paper) = _turned ? (Kit.White, Print.Ink) : (Print.Ink, Kit.White);
			if (_turned) _in.DrawRect(new Rect2(1, 1, Size.X - 2, 48.5f), Print.Ink);
			else _in.DrawRect(new Rect2(0, 8, 1.2f, 37), Print.Ink);
			if (_stamp < 1) { var s = 18 * (1 + 0.9f * (1 - _stamp)); Icon.Draw(_in, Now.Icon, new Vector2(5 + 9 - s / 2, 6 + 9 - s / 2), s, ink, paper); }
			else Icon.Draw(_in, Now.Icon, new Vector2(5, 6), 18, ink, paper);
			if (Now.Trend != 0) Icon.Trend(_in, new Vector2(33 + Print.Rye.GetStringSize(Now.Figure, HorizontalAlignment.Left, -1, 18).X, 12), Now.Trend, ink);
		}
	}

	/// <summary>What the year is for: the words, how it's going, and the bar.</summary>
	private sealed partial class GoalCell : Piece
	{
		private readonly Rolling _short = new(Face.Roman, 19), _word = new(Face.Wood, 15) { Right = true };
		private BigGoal? _g;
		private float _b, _l, _m, _b0, _l0, _m0, _f = 1, _count = 1, _wide = 418;
		private string _stamp = "";
		private float _stamped = 1;

		public bool Cut => _g != null && _short.Wide(_g.Short) + _word.Wide(Word(_g)) + 6 > _wide || _g is { Cost: <= 0 } && Print.FellIt.GetStringSize(_g.Line, HorizontalAlignment.Left, -1, 19).X > _wide;

		public GoalCell() { AddChild(_short); AddChild(_word); }
		/// <summary>How it's going; or nothing, when that's what is stamped on it.</summary>
		private static string Word(BigGoal g) => g.Stamp.Length > 0 || g is { Cost: <= 0, Pace: Pace.None } ? "" : g.Word;

		public void Put(float x, float w)
		{
			Position = new Vector2(x - 6, 0);
			_wide = w;
			Size = new Vector2(w + 8, 50);
			Lines();
			QueueRedraw();
		}

		private void Lines()
		{
			var word = _word.Wide(_g == null ? "" : Word(_g));
			_short.Less = 0;
			while (_short.Less < 3 && _g != null && _short.Wide(_g.Short) + word + 10 > _wide) _short.Less++;
			_short.Put(6, 2, _wide - word - (word > 0 ? 8 : 0), 25, 19);
			_word.Put(6 + _wide - word - 2, 2, word + 2, 25, 18);
		}

		// what's to take its place, when it has been looked at, and for how long that is; and what the bell has been rung for
		private BigGoal? _next;
		private float _look;
		private readonly HashSet<string> _rung = new();
		public string Kind => _g?.Kind ?? "";
		public void Forget() { _next = null; _g = null; _stamp = ""; _rung.Clear(); }

		/// <summary>It's filled, and has its stamp on: nobody waits for that, and nothing that's pressed takes it off sooner.</summary>
		private bool Looking(BigGoal g)
		{
			if (_next == null) return false;
			if (g.Kind == _next.Kind && g.Cost == _next.Cost) { _next = g; return true; }
			_next = null;
			return false;
		}

		public void Set(BigGoal g)
		{
			if (Motion.S(1) > 0 && Looking(g)) return;
			_next = null;
			_g = g; _f = 1; _count = 1; _stamped = 1; _stamp = g.Stamp;
			(_b, _l, _m) = ((float)g.Black, (float)g.Lined, (float)g.MarkAt);
			Lines();
			_short.Set(g.Short); _word.Set(Word(g));
			QueueRedraw();
		}

		public void Move(BigGoal g, Func<string, BigGoal?>? filled = null)
		{
			if (_g == null || Motion.S(1) <= 0) { Set(g); return; }
			if (Looking(g) || g == _g) return;
			// one bar gives way to the next: it's filled first, and stamped, and there's time to see it
			if (g.Kind != _g.Kind && filled?.Invoke(_g.Kind) is { } full) { _next = g; _look = 1.9f; g = full; }
			var was = _g;
			_g = g;
			Lines();
			_short.Turn(g.Short, g.Kind == was.Kind && g.Have + g.Done >= was.Have + was.Done ? -1 : 1);
			_word.Turn(Word(g), 1);
			// (and if it isn't all there any more, it's seen to go down from where it was full)
			if (g.Stamp.Length == 0 && was.Kind is "over" or "wish" && g.Kind is "note" or "goal") (_b, _l) = ((float)g.Black, 1 - (float)g.Black);
			(_b0, _l0, _m0) = (_b, _l, _m);
			_f = 0;
			if (g.Stamp.Length > 0 && g.Stamp != _stamp) 
			{
				_stamped = 0;
				// (what a later year's for has a card of its own when it's bought, and the band's there)
				if (g.Pace == Pace.Lost) Sfx.Play("struck_out");
				else if (_rung.Add(g.Kind + g.Cost + g.Stamp) && g.Kind != "goal") { Sfx.Play("goal"); Music.Sting("goal", 0, -10); }
				else Sfx.Play("stamp");
			}
			_stamp = g.Stamp;
			if (g.Kind == was.Kind && g.MarkAt > 0 && was.MarkAt > 0 && was.Black + was.Lined < was.MarkAt && g.Black + g.Lined >= g.MarkAt) Sfx.Play("mark");
		}

		/// <summary>The first time: every sum in it, and the bar, part of the way up.</summary>
		public void Count(float f)
		{
			if (_g == null) return;
			_count = f;
			_short.Set(f >= 1 ? _g.Short : System.Text.RegularExpressions.Regex.Replace(_g.Short, "[0-9][0-9,]*", m => ((long)(long.Parse(m.Value.Replace(",", "")) * f)).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture)));
			_word.Modulate = new Color(1, 1, 1, f >= 1 ? 1 : 0);
			QueueRedraw();
		}

		public override void _Process(double delta)
		{
			base._Process(delta);
			if (_next != null && (_look -= (float)delta) <= 0) { var n = _next; _next = null; Move(n); }
			if (_stamped < 1) { _stamped = Math.Min(1, _stamped + (float)delta / Math.Max(0.01f, Motion.S(0.3f))); QueueRedraw(); }
			if (_f >= 1 || _g == null) return;
			_f = Math.Min(1, _f + (float)delta / Math.Max(0.01f, Motion.S(0.5f)));
			var e = 1 - MathF.Pow(1 - _f, 3);
			(_b, _l, _m) = (Mathf.Lerp(_b0, (float)_g.Black, e), Mathf.Lerp(_l0, (float)_g.Lined, e), Mathf.Lerp(_m0, (float)_g.MarkAt, e));
			QueueRedraw();
		}

		public override void _Draw()
		{
			DrawRect(new Rect2(0, 8, 1.2f, 37), Print.Ink);
			if (_g == null) return;
			if (_g.Cost <= 0)
			{
				// nothing to add up: only what it is
				DrawString(Print.FellIt, new Vector2(6, 44), _g.Line, HorizontalAlignment.Left, _wide, 19, Print.Ink);
				return;
			}
			Icon.Bar(this, new Rect2(6, 28.5f, _wide, 14.5f), _b * _count, _l * _count, _stamp.Length > 0 ? 0 : _m * (_count >= 1 ? 1 : 0));
			if (_stamp.Length == 0) return;
			var w = Print.Rye.GetStringSize(_stamp, HorizontalAlignment.Left, -1, 19).X + 22;
			var big = 1 + 0.9f * (1 - _stamped);
			DrawSetTransform(new Vector2(6 + _wide * 0.62f, 34), -0.045f, Vector2.One * big);
			DrawRect(new Rect2(-w / 2, -13, w, 26), Kit.White);
			DrawRect(new Rect2(-w / 2, -13, w, 26), Print.Ink, false, 2.4f);
			DrawRect(new Rect2(-w / 2 + 4, -9, w - 8, 18), Print.Ink, false, 0.9f);
			DrawString(Print.Rye, new Vector2(-w / 2, 7), _stamp, HorizontalAlignment.Center, w, 19, Print.Ink);
			DrawSetTransform(Vector2.Zero);
		}
	}

	/// <summary>A slip that hangs under a piece of the strip and says what it is.</summary>
	private sealed partial class NoteSlip : Control
	{
		private readonly Label _head = Kit.Wood("", 18), _body = Kit.Roman("", 19);
		private float _tail, _w = 400, _h = 60, _drop = 1;
		private bool _hung;
		private double _up;

		public NoteSlip() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; AddChild(_head); AddChild(_body); foreach (var l in new[] { _head, _body }) l.MouseFilter = MouseFilterEnum.Ignore; }

		public void Put(float? x, string head, string body, float wide)
		{
			if (x == null || body.Length + head.Length == 0) { if (!_hung) Visible = false; return; }
			_hung = false;
			Lay(x.Value, wide, head, body, 430);
		}

		public void Away() { _hung = false; Visible = false; }

		/// <summary>The same, till the next press.</summary>
		public void Hang(float x, float wide, string words)
		{
			// (two at once are on one slip)
			var more = _hung && Visible && !_body.Text.Contains(words) ? _body.Text + "\n" : "";
			_hung = true;
			Lay(x, wide, "", more + words, 380);
		}

		public void Pressed() { if (_hung && _up > 0.2) { _hung = false; Visible = false; } }

		private void Lay(float x, float wide, string head, string body, float w)
		{
			var fresh = !Visible;
			Visible = true;
			_w = w;
			foreach (var (l, f) in new[] { (_head, Print.Rye), (_body, Print.Fell) }) l.AddThemeFontOverride("font", f);
			_head.Text = head; _body.Text = body;
			_head.Visible = head.Length > 0;
			float Tall(Label l) { l.Size = new Vector2(w - 28, 8); return l.Text.Length == 0 ? 0 : l.GetLineCount() * (l.GetLineHeight() - 2) + 4; }
			float h0 = Tall(_head), h1 = Tall(_body);
			_head.Position = new Vector2(14, 10); _head.Size = new Vector2(w - 28, h0);
			_body.Position = new Vector2(14, 10 + h0); _body.Size = new Vector2(w - 28, h1);
			_h = 18 + h0 + h1;
			var left = Math.Clamp(x + wide / 2 - w / 2, 8, 1272 - w);
			_tail = Math.Clamp(x + Math.Min(wide / 2, 40) - left, 18, w - 18);
			Position = new Vector2(left, High + 8);
			Size = new Vector2(w, _h);
			if (fresh) { _drop = Motion.S(1) <= 0 ? 1 : 0; _up = 0; }
			PivotOffset = new Vector2(_tail, -8);
			Scale = new Vector2(1, _drop >= 1 ? 1 : 0.05f);
			QueueRedraw();
		}

		public override void _Process(double delta)
		{
			if (!Visible) return;
			_up += delta;
			if (_drop >= 1) return;
			_drop = Math.Min(1, _drop + (float)delta / Math.Max(0.01f, Motion.S(0.16f)));
			Scale = new Vector2(1, Cues.Eased(_drop, Ease.Back));
		}

		public override void _Draw()
		{
			DrawRect(new Rect2(4, 5, _w, _h), new Color(Print.Ink, 0.28f));
			DrawRect(new Rect2(0, 0, _w, _h), Print.Ink);
			DrawRect(new Rect2(2.5f, 2.5f, _w - 5, _h - 5), Kit.White);
			DrawColoredPolygon(new[] { new Vector2(_tail - 8, 3), new Vector2(_tail + 8, 3), new Vector2(_tail, -8) }, Kit.White);
			DrawPolyline(new[] { new Vector2(_tail - 9, 1.4f), new Vector2(_tail, -8), new Vector2(_tail + 9, 1.4f) }, Print.Ink, 2.5f, true);
		}
	}

	/// <summary>Something ticked, or struck out, set across the strip in wood for as long as it takes to read.</summary>
	private sealed partial class Banner : Control
	{
		private readonly Queue<(string What, bool Lost, string Under)> _wait = new();
		private (string What, bool Lost, string Under) _on;
		private double _t = -1;
		private const float In = 0.2f, Rest = 1.7f, Out = 0.22f;
		public Banner() { MouseFilter = MouseFilterEnum.Ignore; ClipContents = true; Size = new Vector2(1280, 50); Visible = false; }

		public void Say(string what, bool lost, string under, float after)
		{
			if (Motion.S(1) <= 0) return;
			_wait.Enqueue((what, lost, under));
			if (_t < 0 && _before <= 0) _before = Math.Max(0.01, after);
		}
		private double _before;
		public void Away() { _wait.Clear(); _t = -1; _before = 0; Visible = false; }
		/// <summary>A press puts up the next of them, or takes it down.</summary>
		public void Pressed() { if (_t > 0.35) Next(); }

		private void Next()
		{
			if (_wait.Count == 0) { _t = -1; Visible = false; return; }
			_on = _wait.Dequeue();
			_t = 0; Visible = true;
			Sfx.Play(_on.Lost ? "struck_out" : "stamp");
		}

		public override void _Process(double delta)
		{
			if (_before > 0) { _before -= delta * Math.Max(1, Motion.Rush); if (_before <= 0) { _before = 0; Next(); } }
			if (_t < 0) return;
			_t += delta * Math.Max(1, Motion.Rush);
			if (_t > In + Rest + Out) { Next(); return; }
			QueueRedraw();
		}

		public override void _Draw()
		{
			if (_t < 0) return;
			var f = (float)_t;
			var y = f < In ? -50 * (1 - Cues.Eased(f / In, Ease.Out)) : f > In + Rest ? -50 * Cues.Eased((f - In - Rest) / Out, Ease.In) : 0;
			DrawRect(new Rect2(0, y, 1280, 50), Print.Ink);
			DrawRect(new Rect2(0, y + 46, 1280, 1.2f), Kit.White);
			var px = 25;
			float Wide() => Print.Rye.GetStringSize(_on.What, HorizontalAlignment.Left, -1, px).X;
			var small = Print.FellIt.GetStringSize(_on.Under, HorizontalAlignment.Left, -1, 20).X;
			while (px > 16 && Wide() + small + 90 > 1230) px--;
			var w = 40 + Wide() + 18 + small;
			var x = 640 - w / 2;
			DrawRect(new Rect2(x + 1, y + 11, 24, 24), Kit.White, false, 2.4f);
			var part = Math.Clamp((f - In) / 0.22f, 0, 1);
			if (!_on.Lost && part > 0) Icon.Tick(this, new Vector2(x + 2, y + 5), 27, Kit.White, part);
			DrawString(Print.Rye, new Vector2(x + 40, y + 32), _on.What, HorizontalAlignment.Left, -1, px, Kit.White);
			DrawString(Print.FellIt, new Vector2(x + 58 + Wide(), y + 32), _on.Under, HorizontalAlignment.Left, -1, 20, Kit.White);
			if (_on.Lost && part > 0) DrawLine(new Vector2(x - 8, y + 25), new Vector2(x - 8 + (52 + Wide()) * part, y + 23), Kit.White, 3.2f, true);
		}
	}
}
