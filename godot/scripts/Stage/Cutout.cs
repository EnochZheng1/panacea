using System.Collections.Generic;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// A picture on the stage: printed, cut out, and moved by hand. How black it's printed says how near it is, and the rim of bare
/// paper where the scissors went round it keeps it clear of what's behind. (People go through <see cref="Puppet"/>.)
/// </summary>
public static class Cutout
{
	private static ShaderMaterial? _mat, _still;
	private static Texture2D? _wobble;

	public static Texture2D Wobble => _wobble ??= GD.Load<Texture2D>("res://assets/art/stage/wobble.png");
	public static Texture2D Art(string name) => (ResourceLoader.Exists($"res://assets/art/stage/{name}.png") ? GD.Load<Texture2D>($"res://assets/art/stage/{name}.png") : null) ?? Print.Cut(name) ?? Print.Cut("wc_clerk")!;
	public static bool Has(string name) => ResourceLoader.Exists($"res://assets/art/stage/{name}.png");

	private static ShaderMaterial Made(float fps)
	{
		var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/cutout.gdshader") };
		m.SetShaderParameter("wob", Wobble);
		m.SetShaderParameter("fps", fps);
		return m;
	}

	/// <summary>One material for all of them, with four numbers of its own to each.</summary>
	private static ShaderMaterial Mat => Motion.Boils ? _mat ??= Made(7) : _still ??= Made(0);

	/// <summary>Puts a picture on the stage. <paramref name="tone"/> is how black, <paramref name="halo"/> the rim in points, and <paramref name="life"/> how much the line trembles.</summary>
	public static T Dress<T>(T piece, float tone = 1, float halo = 0, float life = 1) where T : CanvasItem
	{
		piece.Material = Mat;
		piece.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
		// (they must be given floats: a whole number goes in as nonsense, and says nothing)
		piece.SetInstanceShaderParameter("tone", tone);
		piece.SetInstanceShaderParameter("halo", halo);
		piece.SetInstanceShaderParameter("life", Motion.Boils ? life : 0f);
		if (piece is TextureRect { Texture: { } t } r) piece.SetInstanceShaderParameter("px", r.Size.X / t.GetWidth());
		return piece;
	}

	public static void Life(CanvasItem piece, float life) => piece.SetInstanceShaderParameter("life", Motion.Boils ? life : 0f);
	public static void Tone(CanvasItem piece, float tone) => piece.SetInstanceShaderParameter("tone", tone);

	/// <summary>A piece of scenery at a place, as wide as it's said to be.</summary>
	public static TextureRect Pic(string art, float x, float y, float w, float tone = 1, float halo = 0, float life = 0.1f, bool flip = false)
	{
		var t = Art(art);
		var r = new TextureRect
		{
			Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
			Position = new Vector2(x, y), Size = new Vector2(w, w * t.GetHeight() / t.GetWidth()), FlipH = flip, MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		return Dress(r, tone, halo, life);
	}

	/// <summary>A thing standing on its foot at a point, as tall as it's said to be.</summary>
	public static TextureRect Stand(string art, float tall, Vector2 foot, float tone = 1, float halo = 0, float life = 0.1f, bool flip = false)
	{
		var t = Art(art);
		var w = tall * t.GetWidth() / t.GetHeight();
		var r = Pic(art, foot.X - w / 2, foot.Y - tall, w, tone, halo, life, flip);
		r.PivotOffset = new Vector2(w / 2, tall);
		return r;
	}

	private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Shades = new();

	/// <summary>
	/// Somebody's shadow: the shape of them, with nothing left out of the middle. (In a woodcut the paper between a collar and a chin may be a hole, and
	/// on a blind it would be a grin.) What's filled is whatever's in the middle of them, over the waist, and anything small up there; the crook of an arm stays open, and so does what's
	/// between two legs.
	/// </summary>
	public static Texture2D Shade(string cut)
	{
		if (Shades.TryGetValue(cut, out var known)) return known;
		var art = Art(cut);
		if (art.GetImage() is not { } img || img.IsEmpty()) return art;
		if (img.IsCompressed()) img.Decompress();
		img.ClearMipmaps();
		img.Convert(Image.Format.Rgba8);
		const int high = 400;
		var wide = System.Math.Max(8, img.GetWidth() * high / img.GetHeight());
		img.Resize(wide, high, Image.Interpolation.Bilinear);
		var px = img.GetData();
		var seen = new bool[wide * high];
		var todo = new System.Collections.Generic.Stack<int>();
		for (var from = 0; from < seen.Length; from++)
		{
			if (seen[from] || px[from * 4 + 3] > 110) continue;
			var hole = new List<int>(); var out_ = false; long down = 0; var (left, right) = (wide, 0);
			todo.Push(from); seen[from] = true;
			while (todo.Count > 0)
			{
				var i = todo.Pop(); hole.Add(i);
				var (x, y) = (i % wide, i / wide);
				down += y; left = System.Math.Min(left, x); right = System.Math.Max(right, x);
				if (x == 0 || y == 0 || x == wide - 1 || y == high - 1) out_ = true;
				void To(int a, int b) { if (a < 0 || b < 0 || a >= wide || b >= high) return; var j = b * wide + a; if (!seen[j] && px[j * 4 + 3] <= 110) { seen[j] = true; todo.Push(j); } }
				To(x + 1, y); To(x - 1, y); To(x, y + 1); To(x, y - 1);
			}
			var middle = System.Math.Abs((left + right) / 2f / wide - 0.5f) < 0.08f;
			if (!out_ && down / (float)hole.Count < high * 0.62f && (hole.Count < 320 || middle)) foreach (var i in hole) px[i * 4 + 3] = 255;
		}
		for (var i = 0; i < px.Length; i += 4) { px[i] = px[i + 1] = px[i + 2] = 255; if (px[i + 3] > 60) px[i + 3] = 255; }
		return Shades[cut] = ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.Rgba8, px));
	}

	/// <summary>A sheet of one of the shaders, over a part of the page.</summary>
	public static ColorRect Sheet(string shader, float x, float y, float w, float h)
	{
		var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") };
		m.SetShaderParameter("wob", Wobble);
		if (shader != "impression") m.SetShaderParameter("size", new Vector2(w, h));
		return new ColorRect { Position = new Vector2(x, y), Size = new Vector2(w, h), Material = m, MouseFilter = Control.MouseFilterEnum.Ignore };
	}

	/// <summary>One of a sheet's numbers.</summary>
	public static void Tell(this ColorRect sheet, string name, Variant v) => ((ShaderMaterial)sheet.Material).SetShaderParameter(name, v);
}
