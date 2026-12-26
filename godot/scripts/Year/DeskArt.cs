using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The copy desk's own pictures, and how its words are measured.</summary>
internal static class DeskArt
{
	public static Texture2D Of(string name) => GD.Load<Texture2D>($"res://assets/art/desk/{name}.png");

	/// <summary>A piece of it at a place, as wide as it's said to be.</summary>
	public static TextureRect Pic(string name, float x, float y, float w, float halo = 0, float life = 0, float tone = 1) => Pic(Of(name), x, y, w, halo, life, tone);
	public static TextureRect Pic(Texture2D t, float x, float y, float w, float halo = 0, float life = 0, float tone = 1)
	{
		var r = new TextureRect
		{
			Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
			Position = new Vector2(x, y), Size = new Vector2(w, w * t.GetHeight() / t.GetWidth()), MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		return Cutout.Dress(r, tone, halo, life);
	}

	/// <summary>The table, black, with the gas on it.</summary>
	public static ColorRect Table(Vector2 lamp, Vector2 reach)
	{
		var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/art/desk/table.gdshader") };
		m.SetShaderParameter("wob", Cutout.Wobble);
		m.SetShaderParameter("lamp", lamp - new Vector2(0, StripView.High));
		m.SetShaderParameter("reach", reach);
		m.SetShaderParameter("flicker", Motion.Boils ? 1f : 0f);
		return new ColorRect { Position = new Vector2(0, StripView.High), Size = new Vector2(1280, 800 - StripView.High), Color = Print.Ink, Material = m, MouseFilter = Control.MouseFilterEnum.Ignore };
	}

	public static float Wide(string text, Font font, int size) => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

	/// <summary>A word that's too long for its line would be broken in the middle.</summary>
	public static bool Broken(string text, Font font, int size, float w) => text.Split(' ', '\n').Any(word => !word.Any(c => c > 0x2e80) && Wide(word, font, size) > w);

	private static readonly TextParagraph Rule = new();
	/// <summary>How many lines that makes, and how tall they are, as a label sets them. (A label doesn't know till it's on the page.)</summary>
	public static (int Lines, float Tall) Set(string text, Font font, int size, float w)
	{
		if (text.Length == 0) return (0, 0);
		Rule.Clear();
		Rule.BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;
		Rule.Width = w;
		Rule.AddString(text, font, size);
		var n = Rule.GetLineCount();
		return (n, MathF.Ceiling(n * (font.GetHeight(size) - 2) + 2));
	}

	/// <summary>Sets a label in a size, at a width, and says how tall that makes it.</summary>
	public static float Tall(Label l, float w, int size)
	{
		l.AddThemeFontSizeOverride("font_size", size);
		l.CustomMinimumSize = Vector2.Zero;
		var tall = l.AutowrapMode == TextServer.AutowrapMode.Off ? l.GetThemeFont("font").GetHeight(size) : Set(l.Text, l.GetThemeFont("font"), size, w).Tall;
		Lay(l, w, tall);
		return tall;
	}

	/// <summary>As wide and as tall as this. (A label that was narrower thinks that it needs a great many lines, till it has been wider for a moment.)</summary>
	public static void Lay(Label l, float w, float h)
	{
		l.Size = new Vector2(w, h);
		if (l.Size.Y <= h + 0.5f) return;
		l.UpdateMinimumSize();
		l.Size = new Vector2(w, h);
		if (l.Size.Y <= h + 0.5f) return;
		Callable.From(() => { if (GodotObject.IsInstanceValid(l) && l.Size.X == w) l.Size = new Vector2(w, h); }).CallDeferred();
	}

	/// <summary>Sets a label in the largest type, from one size down to another, that goes into so much room.</summary>
	public static float Fit(Label l, float w, float h, int from, int least)
	{
		for (var s = from; ; s--)
		{
			var tall = Tall(l, w, s);
			var font = l.GetThemeFont("font");
			if (s <= least || tall <= h && !Broken(l.Text, font, s, w) && (l.AutowrapMode != TextServer.AutowrapMode.Off || Wide(l.Text, font, s) <= w)) { Lay(l, w, Math.Max(h, tall)); return tall; }
		}
	}

	private static readonly string[] Titles = { "MR", "MRS", "DR", "ST", "REV" };
	/// <summary>Where a line draws breath: its commas and its stops, and not the last of them.</summary>
	public static IEnumerable<int> Breaths(string text) => Enumerable.Range(0, Math.Max(0, text.Length - 1)).Where(i =>
		text[i] is ',' or '.' or ';' or ':' or '?' or '!' or '，' or '。' or '；' or '：' or '？' or '！' or '、'
		&& (text[i] > 0x80 || text[i + 1] == ' ')
		&& (text[i] != '.' || !Titles.Contains(text[..i].Split(' ')[^1].ToUpperInvariant()))
		&& text[(i + 1)..].Trim().Length > 0);

	/// <summary>
	/// A headline that won't go on one line is broken where it draws breath, at a comma or a stop, before it's broken anywhere else, if that doesn't
	/// make more lines of it than there may be. (The stop after Mr. isn't one.)
	/// </summary>
	public static string Breathe(string text, Font font, int size, float w, int lines)
	{
		if (Wide(text, font, size) <= w) return text;
		string? best = null; var least = (Lines: int.MaxValue, Long: float.MaxValue);
		foreach (var i in Breaths(text))
		{
			var (a, b) = (text[..(i + 1)], text[(i + 1)..].TrimStart());
			// (what's after it may have another in it)
			b = Breathe(b, font, size, w, Math.Max(1, lines - 1));
			var n = Set(a, font, size, w).Lines + Set(b, font, size, w).Lines;
			var longest = Math.Max(Wide(a, font, size), b.Split('\n').Max(x => Wide(x, font, size)));
			if (n > lines || (n, longest).CompareTo(least) >= 0) continue;
			least = (n, longest);
			best = a + "\n" + b;
		}
		return best ?? text;
	}

	/// <summary>The largest size, from one down to another, at which a line goes into so much room.</summary>
	public static int Fit(string text, Font font, float w, int from, int least)
	{
		while (from > least && Wide(text, font, from) > w) from--;
		return from;
	}

	/// <summary>Words that are drawn, and not set as a label, for whoever reads the page out.</summary>
	public static Label Said(string text) => new() { Text = text, SelfModulate = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };
}

/// <summary>A column of type that nobody has to read: words of all lengths, in paragraphs, as they look from where you're standing. It may be only half set.</summary>
internal sealed partial class DeskGreek : Prop
{
	private readonly int _seed;
	private readonly float _ink;
	private int _set = int.MaxValue;
	public DeskGreek(int seed, float ink = 0.2f) { _seed = seed; _ink = ink; ClipContents = true; }

	/// <summary>How many words of it have been set.</summary>
	public int Words { get => _set; set { _set = value; QueueRedraw(); } }

	public override void _Draw()
	{
		var rng = new Random(_seed);
		var ink = new Color(Print.Ink, _ink);
		var left = 0;
		var first = true;
		var n = 0;
		for (var y = 1f; y < Size.Y; y += 11.5f)
		{
			if (left == 0) { left = rng.Next(3, 9); first = true; }
			left--;
			var x = first ? 12f : 0;
			first = false;
			var end = left == 0 ? Size.X * (0.25f + 0.6f * (float)rng.NextDouble()) : Size.X;
			while (x < end - 5)
			{
				var w = Math.Min(end - x, 7 + 30 * (float)rng.NextDouble());
				// (a full line is spaced out to the edge)
				if (left > 0 && end - x - w < 12) w = end - x;
				if (n++ >= _set) return;
				DrawRect(new Rect2(x, y, w, 5), ink);
				x += w + 4.5f;
			}
		}
	}
}

/// <summary>
/// The light that a page lies in, from the lamp on the compositor's case and from one that's hung over the notice on a long cord. It trembles, and
/// swings, and so does the dark in the corners; but it's never dark on a word that's there to be read.
/// </summary>
internal sealed partial class DeskLight : ColorRect
{
	private double _t = 1;
	/// <summary>The words, and how near it may come to them.</summary>
	public Vector4[] Holes { get; } = new Vector4[10];
	public DeskLight(Vector2 size)
	{
		Size = size;
		MouseFilter = MouseFilterEnum.Ignore;
		Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/art/desk/page.gdshader") };
		this.Tell("wob", Cutout.Wobble); this.Tell("size", size);
	}

	public override void _Process(double delta)
	{
		_t += delta;
		if (_t < (Motion.Boils ? 1 / 12.0 : 0.2)) return;
		_t = 0;
		var now = Motion.Boils ? Time.GetTicksMsec() / 1000f : 0;
		var swing = Motion.Boils ? MathF.Sin(now * 1.35f) : 0;
		var gust = Motion.Boils ? 1 + 0.05f * MathF.Sin(now * 5.1f) + 0.04f * MathF.Sin(now * 8.3f + 1) + 0.03f * MathF.Sin(now * 13.7f) : 1;
		this.Tell("lamps", new[] { new Vector4(4, 560, 300 * gust, 1), new Vector4(372 + 62 * swing, 210 - 6 * Math.Abs(swing), 500 + 14 * gust, 1), Vector4.Zero });
		this.Tell("holes", Holes);
	}
}
