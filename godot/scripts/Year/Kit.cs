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
		b.MouseEntered += () => Sfx.Play("tick", -14f, 0.15f);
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

	/// <summary>The wood ticket used for the one main thing on a screen.</summary>
	public static Button Lever(string text, float w, float h, Action pressed, int size = 26)
	{
		var b = Print.Button(text, size, sound: "lever");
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

/// <summary>An advertisement as it is printed, on the desk, on the page and in Mr. Pell's article.</summary>
public partial class Notice : PanelContainer
{
	/// <summary>Its picture, which is the first thing to give way when the page is full.</summary>
	public readonly TextureRect Cut;

	public Notice(Game g, string? remedy, string? headline, string? claim, string? quote, float width, float picture, float scale = 1f, string? bottle = null)
	{
		AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, scale > 0.7f ? 4 : 3, (int)(14 * scale)));
		CustomMinimumSize = new Vector2(width, 0);
		MouseFilter = MouseFilterEnum.Ignore;
		int S(float px) => Math.Max(13, (int)(px * scale));
		var v = Kit.Column((int)(7 * scale));
		v.Alignment = BoxContainer.AlignmentMode.Center;
		var C = HorizontalAlignment.Center;
		var h = headline == null ? null : g.C.LineBy[headline];
		var text = h == null ? "" : g.LineText(h);
		if (h != null) v.AddChild(Kit.Wood(text, S(Wide(text) > 34 ? 25 : Wide(text) > 22 ? 30 : 38), C));
		else v.AddChild(Kit.Italic(T("Your headline"), S(24), C, new Color(Print.Ink, 0.5f)));
		v.AddChild(Print.Rule(2f, 0));
		var audience = h == null || h.Audience == "" ? "everyone" : h.Audience;
		v.AddChild(Cut = Kit.Picture(CutOf(audience, headline, bottle ?? remedy), picture));
		if (claim != null) v.AddChild(Kit.Wood(g.LineText(g.C.LineBy[claim]).ToUpperInvariant(), S(21), C));
		else v.AddChild(Kit.Italic(T("What you promise"), S(20), C, new Color(Print.Ink, 0.5f)));
		if (quote != null)
		{
			var q = g.C.LineBy[quote];
			v.AddChild(Kit.Italic($"“{g.LineText(q)}”", S(20), C));
			v.AddChild(Kit.Roman("—" + q.Signed, S(16), C));
		}
		if (remedy != null && g.Remedy(remedy) is { } r)
		{
			v.AddChild(Print.Rule(1.4f, 0));
			v.AddChild(Kit.Wood(r.Name.ToUpperInvariant(), S(20), C));
			v.AddChild(Kit.Roman(g.Year == 1887 ? F($"{r.Price}c., by post. Tell the doctor everything.") : F($"{r.Price}c. At the sign of the green bottle."), S(17), C));
		}
		AddChild(v);
	}

	public static string CutOf(string audience, string? headline, string? remedy) => headline switch
	{
		"h_hair" => "wc_oldman_b",
		"h_funerals" => "wc_death",
		"h_welcome" => "wc_proprietor",
		"h_chest" => "wc_seamstress",
		"h_belt" => "wc_seamstress_b",
		"h_boil" or "h_child" => "wc_mother_walk",
		"h_summer" => "wc_mother_awake",
		"h_stand" => "wc_shopgirl",
		"h_liberty" => "wc_liberty",
		"h_bride" => "wc_lady",
		"h_aunt" => "wc_lady_c",
		"h_two" => "wc_mother_walk",
		"h_exposed" or "h_plate" or "h_year" => "wc_proprietor",
		_ => audience switch { "mothers" => "wc_mother", "workers" => "wc_longshoreman", "nerves" => "wc_clerk", "cough" => "wc_oldman", _ => WardMap.Cut(remedy ?? "panacea") },
	};
}

/// <summary>The measuring glass in the back room: what has been poured, in layers, with water over it.</summary>
public partial class Glass : Control
{
	private Remedy? _r;
	public void Set(Remedy r) { _r = r; QueueRedraw(); }

	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		var left = w * 0.24f; var right = w * 0.76f; var top = 26f; var foot = h - 22f;
		var tall = foot - top;
		var y = foot;
		if (_r != null)
		{
			var shade = 0;
			foreach (var (id, n) in _r.Pours)
			{
				var d = tall * n / Drugs.Capacity;
				var strong = id is "laudanum" or "coca";
				DrawRect(new Rect2(left, y - d, right - left, d), new Color(Print.Green, strong ? 1f : 0.42f + 0.1f * (shade++ % 3)));
				for (var x = left + 6; x < right - 3; x += strong ? 7 : 13) DrawLine(new Vector2(x, y - d + 2), new Vector2(x, y - 2), new Color(Print.Ink, strong ? 0.55f : 0.16f), 1f);
				y -= d;
				DrawLine(new Vector2(left, y), new Vector2(right, y), new Color(Print.Ink, 0.7f), 1.5f);
			}
			if (y > top + 1)
			{
				DrawRect(new Rect2(left, top, right - left, y - top), new Color(Print.Green, 0.13f));
				DrawString(Print.FellIt, new Vector2(left, (top + y) / 2 + 6), T("water"), HorizontalAlignment.Center, right - left, 19, new Color(Print.Ink, 0.75f));
			}
		}
		var ink = Print.Ink;
		DrawPolyline(new[] { new Vector2(left - 8, top - 16), new Vector2(left, top - 6), new Vector2(left, foot), new Vector2(right, foot), new Vector2(right, top - 16) }, ink, 4f, true);
		DrawRect(new Rect2(left - 24, foot, right - left + 48, 10), ink);
		for (var i = 1; i <= 8; i++)
		{
			var yy = foot - tall * i / 8f;
			DrawLine(new Vector2(left, yy), new Vector2(left + (i % 2 == 0 ? 22 : 13), yy), ink, 2f);
		}
	}
}
