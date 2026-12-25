using System;
using System.Collections.Generic;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>Somebody on the stage, and what they've come about.</summary>
public sealed class Guest
{
	public required string Scene { get; set; }
	public required string Who { get; init; }
	public required string Cut { get; init; }
	public required Puppet P { get; init; }
	public Body Body { get; init; } = Body.Well;
	public float NextCough = 6, Phase;

	/// <summary>The picture somebody has at the counter: a stranger's scene brings its own.</summary>
	public static string CutOf(Game g, SceneDef s) => s.Cut ?? (s.Who == "ellsworth" && (g.Year > 1885 || !g.P("thomas").Alive) ? Kit.Ellsworth(g) : g.C.CastBy[s.Who].Cut);
	public static string NameOf(Game g, SceneDef s) => s.Name ?? g.C.CastBy[s.Who].Name;

	private static readonly Dictionary<string, float> High = new();
	/// <summary>How tall somebody was drawn, on the sheet they were drawn on: 705 is Mr. Kraus.</summary>
	public static float Drawn(string cut)
	{
		if (High.TryGetValue(cut, out var h)) return h;
		return High[cut] = (Print.Cut(cut)?.GetHeight() ?? 1400) / 2f;
	}

	/// <summary>Somebody who has to be seen down to the floor: there's a child on its feet, or a chair.</summary>
	public static bool Whole(string cut) => cut is "wc_mother_walk" or "wc_widow_chair";
	public static bool Nobody(string cut) => cut is "wc_blizzard" or "wc_scales";

	/// <summary>Where they stand at the counter, and how tall.</summary>
	public static (Vector2 Feet, float Tall) At(string cut) => cut switch
	{
		"wc_mother_walk" => (new Vector2(240, 552), 384),
		"wc_widow_chair" => (new Vector2(236, 562), 346),
		_ => (new Vector2(232, 660), Math.Clamp(Drawn(cut) * 0.645f, 370, 492)),
	};
	/// <summary>And how tall in the queue, by the door.</summary>
	public static float Back(string cut) => cut == "wc_widow_chair" ? 226 : Math.Clamp(Drawn(cut) * 0.42f, 240, 322);
	/// <summary>And seen through the door.</summary>
	public static float Out(string cut) => Back(cut) * 0.96f;

	/// <summary>How they walk: how long it takes them, beside anybody else.</summary>
	public static float Pace(string gait) => gait switch { "slow" => 1.4f, "stride" => 0.82f, "run" => 0.58f, "stroll" => 1.3f, "totter" => 1.7f, "march" => 0.95f, "sweep" => 1.1f, "towed" => 0.8f, "fill" => 1.1f, _ => 1 };
	/// <summary>What their feet sound like.</summary>
	public float Tread => Cut.Contains("kraus") || Cut.Contains("longshoreman") || Cut.Contains("policeman") || Cut.Contains("foreman") ? 0.78f : Cut.Contains("boy") || Cut.Contains("girl") ? 1.35f : Cut.Contains("lady") || Cut.Contains("mother") || Cut.Contains("seamstress") || Cut.Contains("widow") ? 1.16f : 1;
}
