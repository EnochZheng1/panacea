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

	/// <summary>A figure or a bottle at a height, standing on its feet at a point.</summary>
	public static TextureRect Figure(string cut, float height, Vector2 feet, float ink = 1f, bool flip = false)
	{
		var tex = Print.Cut(cut) ?? Print.Cut("wc_clerk")!;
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
		Texture = Print.Cut(cut) ?? Print.Cut("wc_clerk")!,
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

	/// <summary>Mrs. Ellsworth, with Thomas on his feet, or where he's been put, or without him.</summary>
	public static string Ellsworth(Game g) => !g.P("thomas").Alive ? "wc_seamstress_b" : g.S.Flags.Contains("thomas_wait") ? "wc_mother" : "wc_mother_walk";

	/// <summary>What might be put by out of a till: a round sum or two, and all of it.</summary>
	public static IEnumerable<int> Sums(int most, int few) => new[] { 100, 200, 500, 1000, 2000, 5000, 10000, 20000 }.Where(c => c * 5 < most * 4).TakeLast(few).Append(most).Where(c => c > 0);

	/// <summary>
	/// A choice, as a card: what it is, in wood type, and a word on what it means, in italic under it.
	/// The whole card is the button.
	/// </summary>
	public static Button Choice(string title, string note, float w, float h, Action pressed, string? cut = null, string warning = "", int titleSize = 20)
	{
		var b = new Button { FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand, CustomMinimumSize = new Vector2(w, h), ClipContents = true };
		// (what the keyboard's note and a tester's list read: the card's words are drawn as labels)
		b.TooltipText = "";
		b.SetMeta("card", title + (note.Length > 0 ? " | " + note : ""));
		StyleBoxFlat Box(Color fill, int border) => Print.Box(fill, Print.Ink, border, 0);
		b.AddThemeStyleboxOverride("normal", Box(Print.Paper, 2));
		b.AddThemeStyleboxOverride("hover", Box(White, 4));
		b.AddThemeStyleboxOverride("pressed", Box(White, 6));
		b.AddThemeStyleboxOverride("disabled", Box(Print.Paper, 1));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 5;
		b.AddThemeStyleboxOverride("focus", ring);
		b.MouseEntered += () => Sfx.Play("tick", 0, 0.15f);
		b.Pressed += pressed;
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
