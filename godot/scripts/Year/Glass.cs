using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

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
