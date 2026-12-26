using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The pieces every screen of 1885 is set from.</summary>
public static class Kit
{
	public static readonly Color White = new("fffdf6");

	/// <summary>A picture by its name; <c>stage:</c> before it, and it's a piece of the scenery.</summary>
	public static Texture2D Art(string cut) => cut.StartsWith("stage:", StringComparison.Ordinal) ? Cutout.Art(cut[6..]) : Print.Cut(cut) ?? Print.Cut("wc_clerk")!;

	private static readonly Dictionary<(string, int), Texture2D> Reduced = new();
	/// <summary>
	/// The same, reduced for a picture no taller than this, as a printer would have it done: a woodcut that's only shrunk on the page is all specks.
	/// </summary>
	public static Texture2D Small(string cut, float high)
	{
		var tex = Art(cut);
		// (a bottle with the shop's own name on it is set, and not cut)
		if (high > 320 || tex.GetHeight() < high * 2 || tex is not CompressedTexture2D) return tex;
		// (twice over, for a window that's larger than the page)
		var px = (int)MathF.Ceiling(high / 10) * 20;
		if (Reduced.TryGetValue((cut, px), out var made)) return made;
		if (tex.GetImage() is not { } img) return tex;
		if (img.IsCompressed()) img.Decompress();
		img.Convert(Image.Format.Rgba8);
		img.FixAlphaEdges();
		img.Resize(Math.Max(1, (int)MathF.Round(px * tex.GetWidth() / (float)tex.GetHeight())), px, Image.Interpolation.Lanczos);
		img.GenerateMipmaps();
		return Reduced[(cut, px)] = ImageTexture.CreateFromImage(img);
	}

	/// <summary>A figure or a bottle at a height, standing on its feet at a point.</summary>
	public static TextureRect Figure(string cut, float height, Vector2 feet, float ink = 1f, bool flip = false)
	{
		var tex = Small(cut, height);
		var w = height * tex.GetWidth() / tex.GetHeight();
		return new TextureRect
		{
			Texture = tex,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Position = feet - new Vector2(w / 2, height),
			Size = new Vector2(w, height),
			PivotOffset = new Vector2(w / 2, height),
			Modulate = new Color(1, 1, 1, ink),
			FlipH = flip,
			TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
	}

	/// <summary>A picture that takes its place in a column.</summary>
	public static TextureRect Picture(string cut, float height) => new()
	{
		Texture = Small(cut, height),
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		CustomMinimumSize = new Vector2(0, height),
		TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
		MouseFilter = Control.MouseFilterEnum.Ignore,
	};

	public static T At<T>(T c, float x, float y, float w, float h = 0) where T : Control
	{
		c.Position = new Vector2(x, y);
		c.CustomMinimumSize = new Vector2(w, h);
		c.Size = new Vector2(w, h);
		// a slip with no height of its own is as tall as its words, once they have been broken into lines
		if (h == 0) c.Ready += () => Settle(c, w, null);
		return c;
	}

	/// <summary>Draws a slip down to the height of its words, over the first few frames, keeping its foot above a line if one is given.</summary>
	public static async void Settle(Control c, float w, float? foot)
	{
		var top = c.Position.Y;
		for (var i = 0; i < 3; i++)
		{
			if (!GodotObject.IsInstanceValid(c) || !c.IsInsideTree()) return;
			await c.ToSignal(c.GetTree(), SceneTree.SignalName.ProcessFrame);
			if (!GodotObject.IsInstanceValid(c) || !c.IsInsideTree()) return;
			c.Size = new Vector2(w, 0);
			if (foot is { } f) c.Position = new Vector2(c.Position.X, Math.Min(top, f - c.Size.Y));
		}
	}

	public static VBoxContainer Column(int gap = 6)
	{
		var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		v.AddThemeConstantOverride("separation", gap);
		return v;
	}

	public static HBoxContainer Row(int gap = 8)
	{
		var h = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		h.AddThemeConstantOverride("separation", gap);
		return h;
	}

	public static PanelContainer Slip(Control body, int border = 2, int pad = 14, Color? fill = null)
	{
		if (body is Label { HorizontalAlignment: not HorizontalAlignment.Left }) body.SizeFlagsHorizontal = Control.SizeFlags.Fill;
		var p = Print.Panel(body, Print.Box(fill ?? Print.Paper, Print.Ink, border, pad));
		return p;
	}

	public static Label Wood(string text, int size, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null, bool wrap = true) => Print.Label(text, Print.Rye, size, align, color, wrap);
	public static Label Roman(string text, int size, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null, bool wrap = true) => Print.Label(text, Print.Fell, size, align, color, wrap);
	public static Label Italic(string text, int size, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null, bool wrap = true) => Print.Label(text, Print.FellIt, size, align, color, wrap);

	/// <summary>How many lines something will be broken into, in so much room: a label that isn't on the page yet couldn't say.</summary>
	public static int Lines(string text, Font font, int px, float w)
	{
		if (text.Length == 0) return 0;
		using var p = new TextParagraph { Width = w, BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive };
		p.AddString(text, font, px);
		return Math.Max(1, p.GetLineCount());
	}

	/// <summary>
	/// Mrs. Ellsworth. She's always the same woman: with Thomas awake on her arm, or on his feet, once he has any; with Thomas where he's been put, if he's
	/// had a good deal of the bottle; and without him, with her arm held as if he were on it.
	/// </summary>
	public static string Ellsworth(Game g)
	{
		var he = g.P("thomas");
		if (!he.Alive) return "wc_ellsworth";
		if (g.Year == 1885) return he.Harm >= 2 || he.Strong >= 2 ? "wc_ellsworth_quiet" : g.S.Month >= 8 ? "wc_mother_walk" : "wc_mother_awake";
		return g.S.Flags.Contains("thomas_wait") ? "wc_ellsworth_quiet" : "wc_mother_walk";
	}

	/// <summary>What might be put by out of a till: a round sum or two, and all of it.</summary>
	public static IEnumerable<int> Sums(int most, int few) => new[] { 100, 200, 500, 1000, 2000, 5000, 10000, 20000 }.Where(c => c * 5 < most * 4).TakeLast(few).Append(most).Where(c => c > 0);

	/// <summary>
	/// A choice, as a card: what it is, in wood type, and a word on what it means, in italic under it; and, if there are any, tickets along
	/// its foot that say what it will do. The whole card is the button.
	/// </summary>
	public static Button Choice(string title, string note, float w, float h, Action pressed, string? cut = null, string warning = "", int titleSize = 20, IReadOnlyList<Chip>? chips = null, int rows = 1)
	{
		var b = new Button { FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand, CustomMinimumSize = new Vector2(w, h), ClipContents = true };
		// (what the keyboard's note and a tester's list read: the card's words are drawn as labels)
		b.TooltipText = "";
		b.SetMeta("card", title + (note.Length > 0 ? " | " + note : "") + (chips is { Count: > 0 } ? " | " + Tickets.Spoken(chips) : ""));
		StyleBoxFlat Box(Color fill, int border) => Print.Box(fill, Print.Ink, border, 0);
		b.AddThemeStyleboxOverride("normal", Box(Print.Paper, 2));
		b.AddThemeStyleboxOverride("hover", Box(White, 4));
		b.AddThemeStyleboxOverride("pressed", Box(White, 6));
		b.AddThemeStyleboxOverride("disabled", Box(Print.Paper, 1));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 5;
		b.AddThemeStyleboxOverride("focus", ring);
		b.MouseEntered += () => { if (!b.Disabled) Sfx.Play("tick", 0, 0.15f); };
		Print.Refuses(b);
		b.Pressed += () => Sfx.Play("card");
		b.Pressed += pressed;
		if (chips != null)
		{
			if (Tickets.Notes(chips) is { Length: > 0 } says) { KeyboardAid.Note(b, says); b.SetMeta("key_head", true); }
			// two taps on a glass, once, over whatever somebody mightn't wake from
			if (chips.Any(c => c.Look == ChipLook.Hurts && c.Icon == "figure"))
			{
				var told = false;
				void Tap() { if (told) return; told = true; Sfx.Play("warning"); }
				b.MouseEntered += Tap;
				b.FocusEntered += () => { if (KeyboardAid.Keyboard) Tap(); };
			}
			b.AddChild(new CardFace(title, note, cut, w, h, titleSize, chips, rows));
			return b;
		}
		var row = Row(10);
		row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		row.OffsetLeft = 12; row.OffsetRight = -12; row.OffsetTop = 9; row.OffsetBottom = -9;
		// a roomy card is set in larger type
		var roomy = h >= 150 && w >= 380 || h >= 190 && w >= 280;
		if (roomy) titleSize += 4;
		if (cut != null)
		{
			var pic = Picture(cut, h - 26);
			pic.CustomMinimumSize = new Vector2(66, 0);
			pic.SizeFlagsVertical = Control.SizeFlags.Fill;
			row.AddChild(pic);
		}
		var v = Column(3);
		v.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		v.Alignment = BoxContainer.AlignmentMode.Center;
		v.AddChild(Wood(title, titleSize));
		if (note.Length > 0) v.AddChild(Italic(note, roomy ? 21 : 18));
		if (warning.Length > 0) v.AddChild(Roman(warning, roomy ? 19 : 17));
		foreach (var l in v.GetChildren()) ((Control)l).MouseFilter = Control.MouseFilterEnum.Ignore;
		row.AddChild(v);
		b.AddChild(row);
		return b;
	}

	/// <summary>The wood ticket used for the one main thing on a screen. (<paramref name="sound"/>: "lever" is only for a press.)</summary>
	public static Button Lever(string text, float w, float h, Action pressed, int size = 26, string? sound = "go")
	{
		var b = Print.Button(text, size, sound: sound);
		b.CustomMinimumSize = new Vector2(w, h);
		b.AddThemeStyleboxOverride("normal", Print.Box(Print.Paper, Print.Ink, 4, 8));
		b.AddThemeStyleboxOverride("hover", Print.Box(White, Print.Ink, 7, 8));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
		b.AddThemeStyleboxOverride("focus", ring);
		b.Pressed += pressed;
		return b;
	}

	public static void Clear(Node n)
	{
		foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
	}
}

/// <summary>The planked wall behind the counter.</summary>
public partial class Wall : Control
{
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
		for (var y = 13f; y < Size.Y; y += 14f) DrawLine(new Vector2(0, y), new Vector2(Size.X, y), new Color(Print.Ink, 0.13f), 1f);
	}
}

/// <summary>
/// What's printed on a card that has tickets: the bottle, if it's a bottle; what it is; what's said of it, which stays the largest thing after
/// that; and the tickets along the foot. It's set by hand, and in the largest type that goes in, at every size of type.
/// </summary>
public partial class CardFace : Control
{
	private readonly Label _title, _note;
	private readonly Control? _pic;
	private Tickets _tickets;
	private readonly bool _upright;
	private readonly float _w, _h;
	private readonly int _size, _rows;
	private readonly IReadOnlyList<Chip> _chips;
	private float _rule;

	/// <summary>Whether everything on it went in. For the test of every card there is.</summary>
	public bool Fits { get; private set; } = true;
	public int Folded => _tickets.Folded;
	public int Mute => _tickets.Mute;
	public string Said => _tickets.Said;
	public int TitleSize { get; private set; }
	public int NoteSize { get; private set; }

	public CardFace(string title, string note, string? cut, float w, float h, int titleSize, IReadOnlyList<Chip> chips, int rows)
	{
		(_w, _h, _size, _chips, _rows) = (w, h, titleSize, chips, rows);
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		// what's to the right of the title may be taken up (by the card's number): whoever puts something there says so with this
		OffsetRight = -12;
		LargePrint.NoFit(this);
		if (cut != null) AddChild(_pic = Kit.Picture(cut, 98));
		AddChild(_title = Kit.Wood(title, titleSize));
		AddChild(_note = Kit.Italic(note, 19));
		foreach (var l in GetChildren().OfType<Label>()) l.MouseFilter = MouseFilterEnum.Ignore;
		_upright = cut != null && h >= 160;
		_tickets = new Tickets(chips, Low ? w - 36 - Print.Rye.GetStringSize(title, HorizontalAlignment.Left, -1, 16).X : Across, _upright ? Math.Min(2, rows) : rows);
		AddChild(_tickets);
	}
	/// <summary>How far the tickets have to go, along the foot of it.</summary>
	private float Across => _w - (_upright ? 18 : 24);

	public override void _Ready() => Set();

	private static float Tall(Label? l, float w, int size)
	{
		if (l == null || l.Text.Length == 0) return 0;
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeConstantOverride("line_spacing", -3);
		l.CustomMinimumSize = Vector2.Zero;
		l.Size = new Vector2(w, 8);
		return l.GetLineCount() * (l.GetLineHeight() - 3) + 3;
	}

	/// <summary>
	/// All of the tickets are to be read, if there's any way of it: in one row more than was asked for, if the words leave that much room, or, on a card
	/// that hasn't the height for it, with what's said of it beside its name. Only if there's no way are the least of them put away.
	/// </summary>
	private void Set()
	{
		if (Low) { Along(); return; }
		var asked = _upright ? Math.Min(2, _rows) : _rows;
		var ways = new List<Way> { new(_tickets, false) };
		if (_tickets.Worse > 0 && !(_upright && _rows < 3))
		{
			var more = new Tickets(_chips, Across, asked + 1);
			ways.Add(new(more, false));
			if (!_upright) ways.Add(new(more, true));
		}
		var on = ways.OrderBy(w => w.Tickets.Worse).FirstOrDefault(w => Room(w, true)) ?? ways[0];
		if (_tickets != on.Tickets) { RemoveChild(_tickets); _tickets.QueueFree(); AddChild(_tickets = on.Tickets); }
		else if (ways.Count > 1) ways[1].Tickets.Free();
		Fits = Room(on, false);
		if (on.Beside) { Beside(); return; }
		var three = _upright && _tickets.Rows > 2;
		var foot = _tickets.Rows == 0 ? 0 : _tickets.Size.Y;
		var room = Left(_tickets);
		var (left, tw, nw) = Sides;
		var y = _upright || _h < 120 ? 7f : 7 + Math.Max(0, (room - _a - _b) / 2.4f);
		_title.Position = new Vector2(left, y); _title.Size = new Vector2(tw, _a);
		_note.Position = new Vector2(left, y + _a + 1); _note.Size = new Vector2(nw, _b);
		if (_pic != null) { var high = three ? 90 : _upright ? 98 : Math.Min(98, _h - 18); _pic.Position = new Vector2(6, _upright ? three ? 6 : 10 : (_h - high) / 2); _pic.CustomMinimumSize = Vector2.Zero; _pic.Size = new Vector2(62, high); }
		_rule = _upright && foot > 0 ? _h - (three ? 98 : 68) : 0;
		_tickets.Position = _upright ? new Vector2(9, _rule + 8) : new Vector2(left, Math.Min(_h - foot - 8, y + _a + _b + 9));
		QueueRedraw();
	}

	/// <summary>What the tickets leave for the words. (An upright card has a rule over them, always in the one place, unless there are three rows.)</summary>
	private float Left(Tickets t) => _upright ? _h - (t.Rows > 2 ? 98 : 68) - 9 : _h - 8 - (t.Rows > 0 ? t.Size.Y + 14 : 8);

	private sealed record Way(Tickets Tickets, bool Beside);
	private bool Room(Way w, bool well) => w.Beside ? _pic == null && _note.Text.Length > 0 && w.Tickets.Size.Y + 38 <= _h && Line() : Try(Left(w.Tickets), well);

	/// <summary>Whether its name and what's said of it go on the one line.</summary>
	private bool Line()
	{
		float W(Label l, int px) => l.GetThemeFont("font").GetStringSize(l.Text, HorizontalAlignment.Left, -1, px).X;
		for (var t = Math.Max(_size, LargePrint.Wood(15)); t >= 17; t--)
			for (var n = LargePrint.Pick(19, 20, 21); n >= LargePrint.Pick(17, 18, 19); n--)
			{
				(TitleSize, NoteSize) = (t, n);
				if (W(_title, t) + 14 + W(_note, n) <= Sides.Title) { _a = W(_title, t); _b = W(_note, n); return true; }
			}
		return false;
	}

	private void Beside()
	{
		foreach (var (l, px) in new[] { (_title, TitleSize), (_note, NoteSize) }) { l.AutowrapMode = TextServer.AutowrapMode.Off; l.AddThemeFontSizeOverride("font_size", px); l.VerticalAlignment = VerticalAlignment.Bottom; }
		var y = (_h - _tickets.Size.Y - 28) / 2 - 2;
		_title.Position = new Vector2(12, y); _title.Size = new Vector2(_a + 2, 26);
		_note.Position = new Vector2(12 + _a + 14, y); _note.Size = new Vector2(_b + 2, 26);
		_tickets.Position = new Vector2(12, y + 30);
		QueueRedraw();
	}

	/// <summary>Too low for a row of tickets under the words: they go at the right of the title.</summary>
	private bool Low => !_upright && _pic == null && _h < 92;

	private void Along()
	{
		var px = _size;
		float W(int p) => _title.GetThemeFont("font").GetStringSize(_title.Text, HorizontalAlignment.Left, -1, p).X;
		// (clear of whatever's in the corner)
		var right = _w + Math.Min(-11, OffsetRight);
		while (px > 15 && W(px) + _tickets.Wide + 20 > right) px--;
		if (W(px) + _tickets.Wide + 17 > right)
		{
			// they're packed again, for what room there is
			px = Math.Min(_size, 17);
			RemoveChild(_tickets); _tickets.QueueFree();
			AddChild(_tickets = new Tickets(_chips, right - 24 - W(px), _rows));
		}
		// two rows of them at the right, with the words beside them, before any of them's only a picture
		if (_tickets.Worse > 0 && _h >= 66)
		{
			px = Math.Min(_size, 17);
			var two = new Tickets(_chips, right - 30 - W(px), 2);
			var side = right - 26 - two.Wide;
			NoteSize = LargePrint.Pick(18, 18, 19);
			_b = Tall(_note, side, NoteSize);
			while (_b + 30 > _h && NoteSize > LargePrint.Pick(16, 17, 18)) _b = Tall(_note, side, --NoteSize);
			if (two.Worse < _tickets.Worse && _b + 30 <= _h)
			{
				RemoveChild(_tickets); _tickets.QueueFree(); AddChild(_tickets = two);
				Fits = true; TitleSize = px;
				_title.AutowrapMode = TextServer.AutowrapMode.Off;
				_title.AddThemeFontSizeOverride("font_size", px);
				var top = Math.Max(3, (_h - 26 - _b) / 2);
				_title.Position = new Vector2(12, top); _title.Size = new Vector2(side, 26);
				_note.Position = new Vector2(12, top + 25); _note.Size = new Vector2(side, _b);
				_tickets.Position = new Vector2(right - two.Wide, (_h - two.Size.Y) / 2);
				QueueRedraw();
				return;
			}
			two.Free();
		}
		TitleSize = px;
		_title.AutowrapMode = TextServer.AutowrapMode.Off;
		_title.AddThemeFontSizeOverride("font_size", px);
		var foot = _tickets.Rows == 0 ? 24 : _tickets.Size.Y;
		NoteSize = LargePrint.Pick(18, 18, 19);
		_b = Tall(_note, _w - 24, NoteSize);
		while (_b + foot + 12 > _h && NoteSize > 16) _b = Tall(_note, _w - 24, --NoteSize);
		Fits = _b + foot + 8 <= _h && W(px) + _tickets.Wide + 17 <= right;
		var y = Math.Max(4, (_h - foot - _b - (_b > 0 ? 1 : 0)) / 2);
		_title.Position = new Vector2(12, y + (foot - 26) / 2); _title.Size = new Vector2(_w - 24 - _tickets.Wide, 26);
		_title.VerticalAlignment = VerticalAlignment.Center;
		_tickets.Position = new Vector2(right - _tickets.Wide, y);
		_note.Position = new Vector2(12, y + foot); _note.Size = new Vector2(_w - 24, _b);
		QueueRedraw();
	}

	private (float Left, float Title, float Note) Sides
	{
		get
		{
			var left = _pic == null ? 12f : _upright ? _w < 210 ? 68 : 74 : 72;
			return (left, _w + Math.Min(-10, OffsetRight) - left, _w - (_upright ? 7 : 11) - left);
		}
	}
	private float _a, _b;

	/// <summary>Sets the words in the largest type that goes into so much room.</summary>
	private bool Try(float room, bool well = false)
	{
		var (_, tw, nw) = Sides;
		// a roomy card is set in larger type
		var roomy = !_upright && _h >= 150;
		var most = LargePrint.Pick(19, 20, 21) + (roomy ? 3 : 0);
		var least = LargePrint.Pick(16, 17, 17);
		for (var t = Math.Max(_size, LargePrint.Wood(15)) + (roomy ? 4 : 0); t >= 15; t--)
			for (var n = most; n >= least; n--)
			{
				// (the words don't get smaller than they need for the sake of a larger title)
				if (t > 16 && n < Math.Min(most, 21) - 2) break;
				_a = Tall(_title, tw, t); _b = Tall(_note, nw, n);
				(TitleSize, NoteSize) = (t, n);
				if (_a + _b + (_b > 0 ? 1 : 0) <= room && !Broken(_title, tw, t) && !Broken(_note, nw, n)) return true;
			}
		if (well) return false;
		// (as a last resort: it's better small than cut off)
		for (var n = least - 1; n >= 14; n--)
		{
			_a = Tall(_title, tw, 15); _b = Tall(_note, nw, n);
			(TitleSize, NoteSize) = (15, n);
			if (_a + _b <= room + 1) return true;
		}
		return false;
	}

	/// <summary>A word that's too long for its line would be broken in the middle.</summary>
	private static bool Broken(Label l, float w, int size) => l.Text.Split(' ').Any(word => !word.Any(c => c > 0x2e80) && l.GetThemeFont("font").GetStringSize(word, HorizontalAlignment.Left, -1, size).X > w);

	public override void _Draw()
	{
		if (_rule > 0) DrawRect(new Rect2(10, _rule, _w - 20, 1.4f), Print.Ink);
	}
}

/// <summary>Where the cards lie on a bench: what can be sold at the left, upright, and whatever else could be done at the right of it, in rows.</summary>
public static class CardLay
{
	public const float Top = 572, Tall = 206, Gap = 12, Left = 26, Right = 1254;

	/// <param name="chips">What each of them has on it, if it's known: a row where there's more to say than goes on one line has more of the height.</param>
	public static List<(Option Card, Rect2 At)> Of(List<Option> options, Func<Option, IReadOnlyList<Chip>>? chips = null)
	{
		var all = new List<(Option, Rect2)>();
		// one thing to be done takes the middle of the bench, under what was said
		if (options.Count == 1) { all.Add((options[0], new Rect2(440, 586, 500, 170))); return all; }
		var sells = options.Where(o => o.Remedy != null).ToList();
		var rest = options.Where(o => o.Remedy == null).ToList();
		// (three bottles, and three other things: everybody moves up a little)
		var many = sells.Count == 3 && rest.Count > 2;
		var sw = sells.Count == 0 ? 0 : sells.Count == 1 ? 300f : sells.Count == 2 ? 252f : many ? rest.Count == 3 ? 184 : 196 : 226f;
		var x = Left + sells.Count * (sw + Gap);
		var w = Right - x;
		var cols = rest.Count <= 1 ? 1 : sells.Count == 0 && rest.Count is 3 or 5 or 6 ? 3 : sells.Count == 0 || rest.Count > 2 ? 2 : 1;
		var rows = (int)Math.Ceiling(rest.Count / (double)cols);
		var cw = (w - Gap * (cols - 1)) / cols;
		// which row has a card that can't say all of it on one line, if it's only one of them
		var deep = rows != 2 || chips == null || many ? new List<int>() : Enumerable.Range(0, 2).Where(r => rest.Skip(r * cols).Take(cols).Any(o => o.Shut == null && !Tickets.Go(chips(o), cw - 24, 1))).ToList();
		var tall = many || deep.Count == 1 ? Tall + 20 : Tall;
		for (var i = 0; i < sells.Count; i++) all.Add((sells[i], new Rect2(Left + i * (sw + Gap), Top, sw, tall)));
		if (rest.Count == 0) return all;
		var ch = (tall - Gap * (rows - 1)) / rows;
		// (of three in two rows, the two that are side by side have the more to say, and the other's along the foot of them, all the way)
		var foot = many && rest.Count == 3;
		var first = foot ? tall - Gap - 64 : deep.Count != 1 ? ch : deep[0] == 0 ? ch + 15 : ch - 15;
		for (var i = 0; i < rest.Count; i++) all.Add((rest[i], new Rect2(x + i % cols * (cw + Gap), Top + (i / cols == 0 ? 0 : first + Gap + (i / cols - 1) * (ch + Gap)), foot && i == 2 ? w : cw, i / cols == 0 ? first : 2 * ch - first)));
		return all;
	}

	/// <summary>How many rows of tickets there's room for on one.</summary>
	public static int Rows(Option o, Rect2 at) => o.Remedy != null ? 3 : at.Size.Y > 150 ? 2 : 1;
}
