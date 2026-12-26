using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>Ruled paper. (The screens that were here are in Years.cs, Magazine.cs, Label.cs and End.cs.)</summary>
public partial class LedgerPaper : Control
{
	/// <summary>Where the first line is, and how far they are apart.</summary>
	public float First { get; init; } = 118;
	public float Step { get; init; } = 33.5f;
	/// <summary>How far down the columns go: it's ruled off there, twice, and what's under it goes right across. Nought: all the way.</summary>
	public float Ruled { get; init; }
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
		for (var y = First; y < Size.Y - 6; y += Step) DrawLine(new Vector2(20, y), new Vector2(Size.X - 20, y), new Color(Print.Ink, 0.22f), 1);
		foreach (var x in new[] { 92f, 412, 530, 660 }) DrawLine(new Vector2(x, First - 60), new Vector2(x, Ruled > 0 ? Ruled : Size.Y - 12), new Color(Print.Ink, 0.32f), 1.2f);
		if (Ruled > 0) foreach (var y in new[] { Ruled, Ruled + 3.4f }) DrawLine(new Vector2(20, y), new Vector2(Size.X - 20, y), new Color(Print.Ink, 0.5f), 1.2f);
	}
}
