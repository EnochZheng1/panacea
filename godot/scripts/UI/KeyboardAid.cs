using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static Panacea.Slice.Lang;

namespace Panacea.UI;

/// <summary>
/// The notes and the keyboard's aids, the same on every screen and in every drawer, whoever built
/// it. One node on a layer above everything, installed with the text-size hook
/// (<see cref="LargePrint.Attach"/>):
///
/// The notes. Every control's tooltip is printed here, on a slip set to a readable measure and
/// kept on the screen, in place of the engine's own tooltip. The engine sets a tooltip on one line
/// however long (2,691 px of it for the craving note) in a small window of its own, and that
/// window takes the next click made on anything under it: the "first click that does nothing".
/// A slip drawn here takes no clicks. For the mouse it opens beside the pointer when it rests; for
/// the keyboard, which never raised a tooltip at all, the note of the control in hand is printed
/// in a fixed place: at the foot of the page, or at its head when the control itself is at the
/// foot. F1 puts the keyboard's notes away and brings them back.
///
/// The mark. While the keyboard is in use, the control in hand is ringed with a heavy rule (ink
/// inside paper, so it shows on the page and on the black table alike) with a printer's fist at
/// its corner. It is drawn here, over everything, so it is the same round a ticket, a jar, a
/// column of the proof or the counter, and a ticket printed in reverse for some other reason
/// (a claim that is set, a drawer with something new in it) can never be taken for it.
///
/// The scrolls. Page Up, Page Down, Home and End move whatever scroll the control in hand is
/// printed in. A scroll with more than it shows and nothing in it to stop at (the list of the
/// regulars, the books, a column of the proof) becomes a stop itself: the arrows move it a line,
/// and at its end they move on.
/// </summary>
public partial class KeyboardAid : CanvasLayer
{
	private static KeyboardAid? _self;

	/// <summary>True while the player is using the keyboard: the last press was a key, not the mouse.</summary>
	public static bool Keyboard { get; private set; }

	/// <summary>The notes for the control in hand, put away with F1.</summary>
	public static bool NotesOff { get; private set; }

	/// <summary>How far down a note at the head of the page is printed: under the strip, where there's one.</summary>
	public static float Head { get; set; } = 8;

	/// <summary>The height of the footer, which the keyboard's notes never cover (Main's FooterHeight).</summary>
	private const float Footer = 64f;

	public static void Attach(SceneTree tree)
	{
		if (_self != null && IsInstanceValid(_self)) return;
		_self = new KeyboardAid();
		// (the root is still setting up its children when the game's first node is ready)
		tree.Root.CallDeferred(Node.MethodName.AddChild, _self);
	}

	private readonly Mark _mark = new();
	private readonly PanelContainer _slip = new();
	private readonly Label _note;
	private readonly Label _foot;

	private KeyboardAid()
	{
		Layer = 60;
		ProcessMode = ProcessModeEnum.Always;
		_mark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(_mark);
		var style = Print.Box(Print.Paper, Print.Ink, 2, 8);
		style.ShadowColor = new Color(0, 0, 0, 0.5f);
		style.ShadowSize = 6;
		_slip.AddThemeStyleboxOverride("panel", style);
		_slip.MouseFilter = Control.MouseFilterEnum.Ignore;
		_slip.Visible = false;
		var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		v.AddThemeConstantOverride("separation", 2);
		// (roman, not the italic the engine's tooltips were set in: the italic's swash capitals are hard
		// to read in a note full of names in capitals, THE REGULARS, GRAVELY ILL)
		_note = Print.Label("", Print.Fell, 15, wrap: false);
		_note.MouseFilter = Control.MouseFilterEnum.Ignore;
		v.AddChild(_note);
		_foot = Print.Label(T("F1 puts these notes away, and brings them back."), Print.FellIt, 12, HorizontalAlignment.Right, new Color(Print.Ink, 0.85f), wrap: false);
		_foot.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
		_foot.MouseFilter = Control.MouseFilterEnum.Ignore;
		v.AddChild(_foot);
		_slip.AddChild(v);
		AddChild(_slip);
	}

	// ---------- the engine's own tooltips ----------

	/// <summary>The measure a note is set to: about sixty characters of the size it is set in.</summary>
	private static float Measure => LargePrint.Size(15) * 30f;

	/// <summary>
	/// The engine's tooltip, as its label enters the tree: put away before it is drawn (the slip
	/// printed here stands in for it), so its window can never lie over a control and take the
	/// click meant for it. Its type is set to a readable measure all the same, so if it is ever
	/// shown it fits the window.
	/// </summary>
	public static void WrapTooltip(Label tip)
	{
		var px = LargePrint.Size(15);
		tip.AddThemeFontOverride("font", Print.FellIt);
		tip.AddThemeFontSizeOverride("font_size", px);
		tip.AddThemeColorOverride("font_color", Print.Ink);
		tip.AutowrapMode = TextServer.AutowrapMode.Off;
		var wrapped = Break(tip.Text, Print.FellIt, px, Measure);
		if (wrapped != tip.Text) tip.Text = wrapped;
		if (_self == null || tip.GetParent() is not Window window) return;
		Callable.From(() => { if (IsInstanceValid(window) && window.IsInsideTree()) window.Hide(); }).CallDeferred();
	}

	/// <summary>Breaks text into lines no wider than a measure, at the spaces (a line that is one long word is left whole).</summary>
	public static string Break(string text, Font font, int px, float width)
	{
		var sb = new System.Text.StringBuilder(text.Length + 8);
		var first = true;
		foreach (var para in text.Split('\n'))
		{
			if (!first) sb.Append('\n');
			first = false;
			if (font.GetStringSize(para, HorizontalAlignment.Left, -1, px).X <= width) { sb.Append(para); continue; }
			var line = "";
			foreach (var word in para.Split(' '))
			{
				var next = line.Length == 0 ? word : line + " " + word;
				if (line.Length > 0 && font.GetStringSize(next, HorizontalAlignment.Left, -1, px).X > width)
				{
					sb.Append(line).Append('\n');
					line = word;
				}
				else line = next;
			}
			sb.Append(line);
		}
		return sb.ToString();
	}

	// ---------- reading stops ----------

	/// <summary>
	/// Gives a piece of the page a note (its tooltip, for the mouse) and makes it a stop for the
	/// keyboard, so the note can be read without a mouse: the meaning of suspicion, who is frail,
	/// what the assay's readings are.
	/// </summary>
	public static T Explain<T>(T c, string note) where T : Control
	{
		c.TooltipText = note;
		c.MouseFilter = Control.MouseFilterEnum.Pass;
		c.FocusMode = note.Length > 0 ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
		return c;
	}

	/// <summary>A note for the keyboard alone (the mouse's tooltip is left as it is).</summary>
	public static void Note(Control c, string note) => c.SetMeta("key_note", note);

	/// <summary>The thing the mark is drawn round while a control is in hand, when it is not the whole of it
	/// (the counter is one stop; the mark goes round the card of the regular in hand).</summary>
	public static void MarkOn(Control c, Control target) => c.SetMeta("key_mark", target.GetInstanceId());

	// ---------- the scrolls ----------

	private static string ScrollNote => T("There is more here than fits. ▲ and ▼ move it a line; Page Up and Page Down a page; Home and End go to the top and the foot.");

	/// <summary>Keeps a scroll from becoming a stop of its own (one that is walked some other way).</summary>
	public static void NeverAStop(ScrollContainer sc) => sc.SetMeta("key_never", true);

	/// <summary>
	/// Every scroll is watched as it enters the tree: while it has more than it shows and nothing in
	/// it that the keyboard can stop at, it is a stop itself.
	/// </summary>
	public static void Watch(ScrollContainer sc)
	{
		if (sc.HasMeta("key_watch")) { Later(sc); return; }
		sc.SetMeta("key_watch", true);
		sc.GetVScrollBar().Changed += () => Later(sc);
		sc.Ready += () => Later(sc);
		sc.ChildEnteredTree += _ => Later(sc);
	}

	private static void Later(ScrollContainer sc) => Callable.From(() => Update(sc)).CallDeferred();

	private static bool Runs(ScrollContainer sc)
	{
		if (sc.VerticalScrollMode == ScrollContainer.ScrollMode.Disabled) return false;
		var bar = sc.GetVScrollBar();
		return bar.MaxValue - bar.Page > 4;
	}

	private static void Update(ScrollContainer sc)
	{
		if (!IsInstanceValid(sc) || !sc.IsInsideTree()) return;
		var stop = Runs(sc) && !sc.HasMeta("key_never") && Print.Focusables(sc).Count == 0;
		if (stop == (sc.FocusMode == Control.FocusModeEnum.All)) return;
		if (!stop && sc.HasFocus()) sc.FindNextValidFocus()?.GrabFocus();
		sc.FocusMode = stop ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
	}

	/// <summary>The scroll the page keys move: the one the control in hand is printed in, or one laid beside it (a drawer's, from its PUT IT DOWN).</summary>
	private static ScrollContainer? ScrollFor(Control? owner)
	{
		if (owner == null) return null;
		if (owner is ScrollContainer own && Runs(own)) return own;
		for (var p = owner.GetParent(); p != null; p = p.GetParent())
			if (p is ScrollContainer sc && Runs(sc)) return sc;
		for (var p = owner.GetParent(); p is Control; p = p.GetParent())
			foreach (var k in p.GetChildren())
				if (k is ScrollContainer { Visible: true } sc && Runs(sc)) return sc;
		return null;
	}

	/// <summary>True once the mouse has moved since the last key: its notes are the pointer's then, not the keyboard's.</summary>
	private bool _mouse;
	private bool _pressed;
	private ulong _movedAt;

	public override void _Input(InputEvent e)
	{
		if (e is InputEventMouseMotion motion)
		{
			// (a scroll "moves" the pointer where it stands, to have the note under it looked at again)
			if (motion.Relative != Vector2.Zero) { _mouse = true; _pressed = false; _movedAt = Time.GetTicksMsec(); }
			return;
		}
		if (e is InputEventMouseButton { Pressed: true })
		{
			Keyboard = false;
			_mouse = true;
			// a press puts the pointer's note away until the pointer moves again
			_pressed = true;
			return;
		}
		if (e is not InputEventKey { Pressed: true } key) return;
		Keyboard = true;
		_mouse = false;
		if (key.Keycode == Key.F1 && !key.Echo)
		{
			NotesOff = !NotesOff;
			GetViewport().SetInputAsHandled();
			return;
		}
		var owner = GetViewport().GuiGetFocusOwner();
		// a field being typed in keeps Home and End, and the arrows
		if (owner is LineEdit or TextEdit) return;
		var up = e.IsActionPressed("ui_up", true);
		var down = e.IsActionPressed("ui_down", true);
		var pageUp = e.IsActionPressed("ui_page_up", true);
		var pageDown = e.IsActionPressed("ui_page_down", true);
		var home = e.IsActionPressed("ui_home");
		var end = e.IsActionPressed("ui_end");
		if (!(up || down || pageUp || pageDown || home || end)) return;
		// the arrows move a scroll only while it is itself in hand; the page keys from anywhere in it
		var sc = up || down ? (owner is ScrollContainer { FocusMode: Control.FocusModeEnum.All } own && Runs(own) ? own : null) : ScrollFor(owner);
		if (sc == null) return;
		var bar = sc.GetVScrollBar();
		var max = bar.MaxValue - bar.Page;
		var line = Math.Max(40.0, LargePrint.Size(15) * 2.6);
		var page = Math.Max(line, bar.Page - line);
		var to = home ? 0 : end ? max : bar.Value + (up ? -line : down ? line : pageUp ? -page : page);
		to = Math.Clamp(to, 0, max);
		// at the end of it, the arrows move on to the next stop
		if (Math.Abs(to - bar.Value) < 0.5) { if (!(up || down)) GetViewport().SetInputAsHandled(); return; }
		sc.ScrollVertical = (int)Math.Round(to);
		GetViewport().SetInputAsHandled();
	}

	// ---------- the mark and the notes ----------

	private Control? _in;
	private ulong _since;
	private int _follow;
	private Control? _over;
	private string _overText = "";
	private ulong _overSince;

	private static string NoteFor(Control c)
	{
		var t = c.HasMeta("key_note") ? (string)c.GetMeta("key_note") : c.TooltipText;
		if (c is ScrollContainer { FocusMode: Control.FocusModeEnum.All }) t = t.Length > 0 ? t + "\n" + ScrollNote : ScrollNote;
		return t;
	}

	/// <summary>The note under the pointer, found as the engine finds a tooltip: the control's own, or
	/// that of the nearest thing it is printed on, as far as the first that stops the mouse.</summary>
	private static (Control? Owner, string Text) NoteUnder(Control? c)
	{
		// (what is set again under a still pointer stands in one place for a frame, and the engine goes on
		// calling the last of it hovered until the pointer moves: a note is only for what the pointer is on)
		if (c != null && IsInstanceValid(c) && !new Rect2(Vector2.Zero, c.Size).HasPoint(c.GetLocalMousePosition())) return (null, "");
		while (c != null && IsInstanceValid(c))
		{
			var t = c.GetTooltip(c.GetLocalMousePosition());
			if (!string.IsNullOrEmpty(t)) return (c, t);
			if (c.MouseFilter == Control.MouseFilterEnum.Stop || c.TopLevel) break;
			c = c.GetParentControl();
		}
		return (null, "");
	}

	/// <summary>Where a control stands on the screen: what shows of it inside the scrolls and frames it is printed in.</summary>
	private static Rect2? RectOf(Control c)
	{
		var on = c.HasMeta("key_mark") && InstanceFromId((ulong)c.GetMeta("key_mark")) is Control t && IsInstanceValid(t) && t.IsInsideTree() ? t : c;
		// (a figure that sways is marked where it stands, not where it leans)
		var r = on == c ? c.GetGlobalTransform() * new Rect2(Vector2.Zero, c.Size) : on.GetGlobalRect();
		for (var p = c.GetParent(); p is Control pc; p = p.GetParent())
			if (pc is ScrollContainer || pc.ClipContents) r = r.Intersection(pc.GetGlobalRect());
		return r.Size.X > 2 && r.Size.Y > 2 ? r : null;
	}

	public override void _Process(double delta)
	{
		var owner = Keyboard ? GetViewport().GuiGetFocusOwner() : null;
		if (owner != null && (!IsInstanceValid(owner) || !owner.IsVisibleInTree())) owner = null;
		var rect = owner == null ? null : RectOf(owner);
		if (rect != _mark.At) { _mark.At = rect; _mark.QueueRedraw(); }

		var now = Time.GetTicksMsec();
		if (owner != _in) { _in = owner; _since = now; _follow = owner == null ? 0 : 2; }
		// every scroll the control in hand is printed in is moved to show it, a frame or two after the
		// keyboard lands (once what was built under it has been laid out, so the scroll knows where it is)
		if (_follow > 0 && --_follow == 0 && owner != null)
			for (var p = owner.GetParent(); p != null; p = p.GetParent())
				if (p is ScrollContainer sc && sc != owner) sc.EnsureControlVisible(owner);
		var view = GetViewport().GetVisibleRect().Size;

		if (_mouse)
		{
			// the pointer's note: half a second after it comes to rest on something that has one
			var (over, tip) = _pressed ? (null, "") : NoteUnder(GetViewport().GuiGetHoveredControl());
			if (over != _over || tip != _overText) { _over = over; _overText = tip; _overSince = now; }
			if (tip.Length == 0 || now - Math.Max(_overSince, _movedAt) < 500) { _slip.Visible = false; return; }
			Set(Break(tip, Print.Fell, LargePrint.Size(15), Measure), foot: false);
			var size = _slip.Size;
			var m = GetViewport().GetMousePosition();
			// below and to the right of the pointer; on its other side where that would run off the window
			var x = m.X + 14;
			if (x + size.X > view.X - 4) x = m.X - size.X - 10;
			if (x < 4) x = Mathf.Max(4, view.X - size.X - 4);
			var y = m.Y + 20;
			if (y + size.Y > view.Y - 4) y = m.Y - size.Y - 12;
			if (y < 4) y = 4;
			_slip.Position = new Vector2(Mathf.Round(x), Mathf.Round(y));
			_slip.Visible = true;
			return;
		}

		var text = owner == null || NotesOff || rect == null ? "" : NoteFor(owner);
		// a moment after the keyboard lands, as the pointer's note waits for the mouse to rest; a
		// scroll's own note (which only says which keys move it) is put away again after a few seconds
		var waited = now - _since;
		var hintOnly = owner is ScrollContainer && owner.TooltipText.Length == 0 && !owner.HasMeta("key_note");
		if (text.Length == 0 || waited < 350 || hintOnly && waited > 8000) { _slip.Visible = false; return; }
		// (how to put the notes away is said under the first few, and under any long one)
		var broken = Break(text, Print.Fell, LargePrint.Size(15), owner!.HasMeta("key_head") ? 428 : Mathf.Min(view.X - 80, LargePrint.Size(15) * 44f));
		if (text != _counted) { _counted = text; _notes++; }
		Set(broken, foot: _notes <= 4 || broken.Count(ch => ch == '\n') >= 2);
		{
			var size = _slip.Size;
			var x = Mathf.Round((view.X - size.X) / 2);
			// at the foot of the page; at its head when the control in hand is at the foot
			var foot = new Rect2(x, view.Y - Footer - 8 - size.Y, size);
			var head = new Rect2(x, Head, size);
			// (clear of the whole of the control in hand, not only the part of it that is marked: the
			// counter's note stands clear of every card, whichever regular is in hand)
			// (a card on the counter: its note’s over the shelves, clear of the other cards, of whoever’s there, and of the lamp and the bell)
			if (owner!.HasMeta("key_head") && rect!.Value.Position.Y > 540) { _slip.Position = new Vector2(446, Head); _slip.Visible = true; return; }
			var mark = (owner!.GetGlobalTransform() * new Rect2(Vector2.Zero, owner.Size)).Grow(10);
			float Covered(Rect2 a) => a.Intersects(mark) ? a.Intersection(mark).Area : 0f;
			_slip.Position = (Covered(foot) <= Covered(head) ? foot : head).Position;
			_slip.Visible = true;
		}
	}

	private string _set = "";
	private string _counted = "";
	private int _notes;

	private void Set(string text, bool foot)
	{
		if (text != _set) { _set = text; _note.Text = text; }
		_foot.Visible = foot;
		// (the language may have been changed since the note was first set)
		var says = T("F1 puts these notes away, and brings them back.");
		if (foot && _foot.Text != says) { _foot.Text = says; _foot.AddThemeFontOverride("font", Print.FellIt); }
		_slip.Size = _slip.GetCombinedMinimumSize();
	}

	/// <summary>The focus mark: a heavy rule round the control in hand, and a fist at its corner.</summary>
	private sealed partial class Mark : Control
	{
		public Rect2? At;

		public Mark() { MouseFilter = MouseFilterEnum.Ignore; }

		public override void _Draw()
		{
			if (At is not { } r) return;
			// ink inside paper: on the page it reads as a second, heavier rule round the ticket's own;
			// on the black table the paper rule shows
			DrawRect(r.Grow(6.5f), Print.Paper, false, 2f);
			DrawRect(r.Grow(3.5f), Print.Ink, false, 4f);
			// the fist, on a small slug of its own at the upper left corner, pointing in
			var slug = new Rect2(Mathf.Max(2, r.Position.X - 22), Mathf.Max(2, r.Position.Y - 17), 27, 21);
			DrawRect(slug.Grow(1.5f), Print.Paper);
			DrawRect(slug, Print.Ink);
			DrawString(Print.Rye, new Vector2(slug.Position.X + 3, slug.Position.Y + 16), "☞", HorizontalAlignment.Left, -1, 17, Print.Paper);
		}
	}
}
