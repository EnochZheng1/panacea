using System;

namespace Year1885;

/// <summary>How much of it moves. Every duration in the game goes through <see cref="S"/>.</summary>
public static class Motion
{
	public enum Level { All, Less, None }
	/// <summary>From the settings; None for the tests and the driver, unless they ask for it (<c>--motion all</c>).</summary>
	public static Level Now { get; set; } = Level.All;
	/// <summary>Faster, while a key or the mouse is held down.</summary>
	public static float Rush { get; set; } = 1;
	public static float S(float seconds) => Now switch { Level.None => 0, Level.Less => Math.Min(seconds, 0.15f), _ => seconds / Math.Max(1, Rush) };
	public static bool Boils => Now == Level.All;
}
