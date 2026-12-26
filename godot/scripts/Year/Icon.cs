using System;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// The small pictures that go beside a figure, on the strip and on the tickets. They're drawn, and in whatever color the type beside them is,
/// on a square of eighteen: the faces that the game is set in haven't got them. The names are <see cref="Panacea.Slice.Chip.Icons"/>.
/// </summary>
public static class Icon
{
	/// <summary>Draws one, with its top left corner at a point.</summary>
	public static void Draw(CanvasItem c, string name, Vector2 at, float size, Color ink, Color paper)
	{
		var u = size / 18;
		Vector2 P(float x, float y) => at + new Vector2(x, y) * u;
		void Line(float x, float y, float a, float b, float w = 2) => c.DrawLine(P(x, y), P(a, b), ink, w * u, true);
		void White(float x, float y, float a, float b, float w = 2) => c.DrawLine(P(x, y), P(a, b), paper, w * u, true);
		void Path(float w, params float[] xy) => c.DrawPolyline(Points(xy), ink, w * u, true);
		void Shape(Color color, params float[] xy) { var p = Points(xy); c.DrawColoredPolygon(p, color); c.DrawPolyline(p.Append(p[0]).ToArray(), color, 0.8f * u, true); }
		void Block(float x, float y, float w, float h, Color color) => c.DrawRect(new Rect2(P(x, y), new Vector2(w, h) * u), color);
		void Frame(float x, float y, float w, float h, float line = 1.8f) => c.DrawRect(new Rect2(P(x + line / 2, y + line / 2), new Vector2(w - line, h - line) * u), ink, false, line * u);
		void Disc(float x, float y, float r, Color color) => c.DrawCircle(P(x, y), r * u, color, true, -1, true);
		void Ring(float x, float y, float r, float w) => c.DrawArc(P(x, y), r * u, 0, MathF.Tau, 28, ink, w * u, true);
		Vector2[] Points(float[] xy) => Enumerable.Range(0, xy.Length / 2).Select(i => P(xy[i * 2], xy[i * 2 + 1])).ToArray();

		switch (name)
		{
			case "coin":
				Ring(9, 9, 8, 1.8f); Ring(9, 9, 5.4f, 0.9f);
				Line(9, 5.8f, 9, 12.2f, 2.2f); Line(7.4f, 12.4f, 10.6f, 12.4f, 1.2f); Line(7.6f, 7, 9, 5.8f, 1.2f);
				break;
			case "note":
				Frame(0.5f, 2.5f, 17, 13, 1.7f);
				Line(3.5f, 6.4f, 11, 6.4f, 1.4f); Line(3.5f, 9.3f, 9, 9.3f, 1.4f);
				Path(1.1f, 3.4f, 12.6f, 5, 11.6f, 6, 13, 7.4f, 11.8f, 9, 12.8f);
				Disc(13.2f, 11, 2.5f, ink);
				break;
			case "rosette":
				Shape(ink, 6, 10.5f, 3.6f, 17.6f, 6.6f, 16, 8.6f, 17.8f, 9, 11.5f);
				Shape(ink, 12, 10.5f, 14.4f, 17.6f, 11.4f, 16, 9.4f, 17.8f, 9, 11.5f);
				for (var i = 0; i < 10; i++) { var a = i * MathF.Tau / 10; Disc(9 + 5.2f * MathF.Cos(a), 6.5f + 5.2f * MathF.Sin(a), 1.7f, ink); }
				Disc(9, 6.5f, 5.4f, ink); Disc(9, 6.5f, 3.1f, paper); Disc(9, 6.5f, 1.4f, ink);
				break;
			case "speech":
				Path(1.7f, 6.2f, 12.6f, 1, 12.6f, 1, 1.8f, 17, 1.8f, 17, 12.6f, 9.4f, 12.6f, 4.4f, 17, 6.2f, 12.6f);
				Line(4, 5.4f, 14, 5.4f, 1.7f); Line(4, 8.9f, 11, 8.9f, 1.7f);
				break;
			case "heart": Heart(c, at, size, ink, paper, 1); break;
			case "figure":
				Disc(9, 4.4f, 3.7f, ink);
				Shape(ink, 2.4f, 17.4f, 3, 11.6f, 5.6f, 9.2f, 12.4f, 9.2f, 15, 11.6f, 15.6f, 17.4f);
				break;
			case "heads":
				Ring(12.8f, 6.2f, 2.9f, 1.5f);
				Path(1.5f, 12.4f, 10.7f, 15.4f, 10.7f, 17, 12.4f, 17, 16.8f, 12.6f, 16.8f);
				Disc(6.2f, 5, 3.9f, ink);
				Shape(ink, 0.6f, 17.4f, 1, 12, 3.2f, 10, 9.2f, 10, 11.2f, 12, 11.6f, 17.4f);
				break;
			case "tick": Tick(c, at, size, ink); break;
			case "list": Frame(1.4f, 2.6f, 13.8f, 13.8f, 1.9f); Path(2.5f, 4.6f, 8.8f, 7.8f, 12.6f, 16.6f, 1.6f); break;
			case "grave":
				Shape(ink, 3, 15.6f, 3, 7, 4.2f, 4, 6.4f, 1.9f, 9, 1.2f, 11.6f, 1.9f, 13.8f, 4, 15, 7, 15, 15.6f);
				Block(0.6f, 15.4f, 16.8f, 2.2f, ink);
				White(9, 4.4f, 9, 12, 1.6f); White(6.4f, 7, 11.6f, 7, 1.6f);
				break;
			case "line":
				// somebody's own words: a pair of quotation marks, cut heavy
				foreach (var x in new[] { 1.4f, 9.6f }) { Disc(x + 3.3f, 11.2f, 3.3f, ink); Shape(ink, x, 11.2f, x + 0.6f, 7, x + 3.2f, 3.6f, x + 6, 2.4f, x + 6.6f, 3.8f, x + 4.4f, 5.6f, x + 3.6f, 8); }
				break;
			case "paper":
				Frame(1, 1, 16, 16, 1.6f); Block(3.6f, 3.8f, 10.8f, 3, ink);
				Line(3.6f, 9.4f, 8.2f, 9.4f, 1.1f); Line(3.6f, 11.8f, 8.2f, 11.8f, 1.1f); Line(3.6f, 14.2f, 8.2f, 14.2f, 1.1f); Block(9.8f, 8.8f, 4.6f, 5.9f, ink);
				break;
			case "door":
				Frame(3, 0.6f, 12, 16.6f, 1.7f); Frame(5.6f, 3.2f, 6.8f, 4.8f, 1.1f); Frame(5.6f, 9.6f, 6.8f, 5.2f, 1.1f); Disc(12.7f, 9, 1.1f, ink); Line(0.6f, 17.2f, 17.4f, 17.2f, 1.5f);
				break;
			case "still":
				Disc(6.6f, 12.2f, 5.4f, ink); Shape(ink, 4, 8.6f, 9.2f, 8.6f, 8, 1.6f, 5.4f, 1.6f);
				Path(1.9f, 6.6f, 2, 11.4f, 2.6f, 15.8f, 6.4f, 16.4f, 11); Block(14.2f, 11.4f, 3.6f, 6, ink);
				White(3.4f, 11.4f, 4.6f, 9.8f, 1.2f);
				break;
			case "bottle":
				Block(7, 0.4f, 4, 2.4f, ink); Shape(ink, 7.4f, 3.6f, 10.6f, 3.6f, 10.6f, 5.8f, 13.6f, 8.6f, 13.6f, 17.4f, 4.4f, 17.4f, 4.4f, 8.6f, 7.4f, 5.8f); Block(6.2f, 10, 5.6f, 4.4f, paper);
				break;
			case "lamp":
				Path(1.5f, 6.4f, 11, 5.4f, 7.6f, 6.6f, 4.2f, 7, 0.8f, 11, 0.8f, 11.4f, 4.2f, 12.6f, 7.6f, 11.6f, 11);
				Shape(ink, 9, 3.6f, 10.8f, 7.4f, 9.9f, 9.6f, 8.1f, 9.6f, 7.2f, 7.4f);
				Block(5.4f, 11.2f, 7.2f, 1.8f, ink); Shape(ink, 4, 13.6f, 14, 13.6f, 12.4f, 16, 14.6f, 17.6f, 3.4f, 17.6f, 5.6f, 16);
				break;
			case "envelope": Frame(0.6f, 3, 16.8f, 12.4f, 1.7f); Path(1.6f, 1.4f, 4.2f, 9, 10.4f, 16.6f, 4.2f); break;
			case "back": Frame(0.6f, 3, 16.8f, 12.4f, 1.5f); Line(3.4f, 5.4f, 14.6f, 13, 2.2f); Line(14.6f, 5.4f, 3.4f, 13, 2.2f); break;
			case "hole":
				Frame(1, 1, 16, 16, 1.6f); Line(9, 1, 9, 17, 1.3f); Line(1, 9, 17, 9, 1.3f); Block(10.6f, 2.8f, 4.8f, 4.6f, ink); Line(3, 6.6f, 7.4f, 5.4f, 1.4f); Line(3, 14.8f, 7.4f, 13.6f, 1.4f);
				break;
			case "flag": Line(4, 1, 4, 17.6f, 2); Shape(ink, 5, 1.6f, 16.8f, 5.4f, 5, 9.8f); break;
			case "query":
				Ring(9, 9, 7.9f, 1.5f);
				c.DrawString(Print.Any, P(0, 13.6f), "?", HorizontalAlignment.Center, size, Math.Max(8, (int)(13 * u)), ink);
				break;
		}
	}

	/// <summary>A tick, as it's made with a soft pencil; <paramref name="part"/> of it.</summary>
	public static void Tick(CanvasItem c, Vector2 at, float size, Color ink, float part = 1)
	{
		var u = size / 18;
		var (a, b, d) = (at + new Vector2(1.6f, 9.6f) * u, at + new Vector2(6.6f, 15.4f) * u, at + new Vector2(16.8f, 1.8f) * u);
		c.DrawLine(a, a.Lerp(b, Math.Min(1, part * 3)), ink, 3.1f * u, true);
		if (part > 1 / 3f) c.DrawLine(b, b.Lerp(d, (part - 1 / 3f) * 1.5f), ink, 3.1f * u, true);
	}

	private static readonly Vector2[] Heart1 = Enumerable.Range(0, 40).Select(i =>
	{
		var t = i / 40f * MathF.Tau;
		return new Vector2(16 * MathF.Pow(MathF.Sin(t), 3), -(13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t))) / 17f;
	}).ToArray();

	/// <summary>A heart, inked in from the left as far as it goes: 0, a half, or 1. What isn't inked is only outlined.</summary>
	public static void Heart(CanvasItem c, Vector2 at, float size, Color ink, Color paper, float full, float swell = 1)
	{
		var mid = at + new Vector2(size / 2, size * 0.47f);
		var p = Heart1.Select(v => mid + v * size / 2 * swell).ToArray();
		if (full >= 1) c.DrawColoredPolygon(p, ink);
		// (a sliver of one, as it goes, is no shape at all)
		else if (full > 0.05f)
		{
			var x = mid.X + (full - 0.5f) * size * swell;
			var half = Geometry2D.IntersectPolygons(p, new[] { new Vector2(at.X - size, at.Y - size), new Vector2(x, at.Y - size), new Vector2(x, at.Y + size * 2), new Vector2(at.X - size, at.Y + size * 2) });
			foreach (var h in half) c.DrawColoredPolygon(h, ink);
		}
		c.DrawPolyline(p.Append(p[0]).ToArray(), ink, full >= 1 ? 1 : Math.Max(1.2f, size / 13), true);
	}

	/// <summary>Up, black; down, hollow.</summary>
	public static void Trend(CanvasItem c, Vector2 at, int way, Color ink)
	{
		if (way > 0) { var p = new[] { at + new Vector2(0, 9), at + new Vector2(9.6f, 9), at + new Vector2(4.8f, 0) }; c.DrawColoredPolygon(p, ink); c.DrawPolyline(p.Append(p[0]).ToArray(), ink, 0.8f, true); }
		else if (way < 0) c.DrawPolyline(new[] { at + new Vector2(0.4f, 1), at + new Vector2(9.2f, 1), at + new Vector2(4.8f, 8.6f), at + new Vector2(0.4f, 1), at + new Vector2(9.2f, 1) }, ink, 1.5f, true);
	}

	/// <summary>The bar of the year's goal: black for what's out of the way, lined for what's there towards it, and a mark where it ought to be by now.</summary>
	public static void Bar(CanvasItem c, Rect2 r, float black, float lined, float mark, Color? stamp = null)
	{
		c.DrawRect(r, Print.Ink);
		var i = r.Grow(-2);
		c.DrawRect(i, Print.Paper);
		var a = i.Size.X * Math.Clamp(black, 0, 1);
		var b = Math.Min(i.Size.X, i.Size.X * (Math.Clamp(black, 0, 1) + Math.Max(0, lined)));
		if (b > a) { c.DrawRect(new Rect2(i.Position.X + a, i.Position.Y, b - a, i.Size.Y), Kit.White); for (var x = a + 2; x <= b - 1; x += 5) c.DrawRect(new Rect2(i.Position.X + x, i.Position.Y, 2, i.Size.Y), Print.Ink); }
		if (a > 0) c.DrawRect(new Rect2(i.Position, new Vector2(a, i.Size.Y)), Print.Ink);
		if (b > a && b < i.Size.X - 1) c.DrawRect(new Rect2(i.Position.X + b, i.Position.Y, 1.4f, i.Size.Y), Print.Ink);
		if (mark <= 0) return;
		var m = i.Position.X + i.Size.X * Math.Clamp(mark, 0, 1);
		var tall = r.Size.Y > 18 ? 9 : 7;
		c.DrawRect(new Rect2(m - 3.5f, r.Position.Y - 3, 7, r.Size.Y + 5), Kit.White);
		c.DrawRect(new Rect2(m - 1.5f, r.Position.Y - 3, 3, r.Size.Y + 5), Print.Ink);
		var p = new[] { new Vector2(m - tall * 0.9f, r.End.Y + tall), new Vector2(m + tall * 0.9f, r.End.Y + tall), new Vector2(m, r.End.Y - 0.5f) };
		c.DrawColoredPolygon(p, Print.Ink); c.DrawPolyline(p.Append(p[0]).ToArray(), Print.Ink, 0.8f, true);
	}
}
