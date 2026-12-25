using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// A line, as it will be said: when each of its characters is printed, in seconds, and how far the mouth is open, a hundred times a
/// second. The voice makes them (Voice.Make, and then this is a Spoken); this is what stands in for one until there is one, and has nobody's voice: it only keeps time.
/// </summary>
public sealed record Timing(float[] At, byte[] Mouth, float Seconds)
{
	public static bool Quotes(char c) => c is '“' or '「' or '『';
	public static bool Unquotes(char c) => c is '”' or '」' or '』';
	private static bool Han(char c) => c is >= '\u3400' and <= '\u9fff';
	private static float Opens(char v) => char.ToLowerInvariant(v) switch { 'a' or 'à' or 'á' => 0.95f, 'o' or 'ò' or 'ó' => 0.78f, 'i' or 'y' => 0.6f, 'u' or 'ù' or 'ú' => 0.5f, 'e' or 'é' or 'è' => 0.42f, _ => 0 };

	/// <summary>Only what's between quotation marks is said, at about 36 letters a second with the rests; the rest is told, and faster, and fastest before anybody has opened their mouth.</summary>
	public static Timing Of(string text)
	{
		var at = new float[text.Length];
		var open = new List<(float T, float Open)>();
		var first = text.IndexOfAny(new[] { '“', '「' }); var final = text.LastIndexOfAny(new[] { '”', '」' });
		var t = 0f;
		var said = false;
		for (var i = 0; i < text.Length; i++)
		{
			var ch = text[i];
			if (Quotes(ch)) said = true;
			at[i] = t;
			var between = i > first && i < final && first >= 0;
			t += Han(ch) ? said ? 1 / 11f : between ? 1 / 26f : 1 / 60f : said ? 1 / 44f : between ? 1 / 62f : 1 / 150f;
			if (said && (Opens(ch) > 0 || Han(ch))) open.Add((at[i], Han(ch) ? 0.45f + 0.1f * (ch % 6) : Opens(ch)));
			if (i < text.Length - 1)
			{
				var hold = ch switch { ',' or '，' or '、' => 0.09f, '—' or ';' or '；' or ':' or '：' => 0.13f, '.' when text[i + 1] == '.' => 0, '.' or '。' or '!' or '！' or '?' or '？' => 0.24f, '…' => 0.34f, _ => 0f };
				t += said ? hold : between ? hold * 0.6f : hold * 0.25f;
			}
			if (Unquotes(ch) && said) said = false;
		}
		var mouth = new byte[(int)(t * 100) + 2];
		foreach (var (from, wide) in open)
			for (var k = 0; k < 9; k++) if ((int)(from * 100) + k is var m && m < mouth.Length) mouth[m] = Math.Max(mouth[m], (byte)(255 * wide * (k < 6 ? 1 : 0.5f)));
		return new(at, mouth, t + 0.02f);
	}
}

/// <summary>
/// What the stage asks of the sound, in one place. The names are the sound list's. Where that needs a voice (a cough, somebody's feet by
/// how deep they talk), it's what is done until SoundCues and Voice are here; then each of these is one line.
/// </summary>
public static class Heard
{
	/// <summary>Seconds into the line that's being said, by the sound card; less than nothing when it's to go by the clock. (Voice.Now)</summary>
	public static float Now => -1;
	/// <summary>Begins to say it. (Voice.Begin)</summary>
	public static void Begin(Timing line) { }
	/// <summary>It's been skipped, or there's nobody there to say it any more. (Voice.Stop)</summary>
	public static void Stop() { }

	/// <summary>What somebody's feet sound like. (SoundCues.Feet)</summary>
	public static string Feet(string cut) => cut.Contains("boy") || cut.Contains("girl") && !cut.Contains("shop") ? "steps_boy" : cut.Contains("lady") || cut.Contains("mother") || cut.Contains("seamstress") || cut.Contains("widow") || cut.Contains("shopgirl") || cut.Contains("lucia") || cut.Contains("filomena") ? "steps_shoes" : "steps_boots";

	/// <summary>A noise in somebody's own voice. (Voice.Utter)</summary>
	public static void Utter(string noise, Guest who, float db = 0) { }

	/// <summary>The scenes in which somebody coughs before they've said a word, when, and for how long. (SoundCues.Scenes)</summary>
	private static readonly Dictionary<string, (float At, float Long)> Coughs = new()
	{
		["k1"] = (0.2f, 2.24f), ["k1b"] = (0.2f, 0.5f), ["k2s"] = (0.1f, 1.8f), ["k4"] = (1.5f, 0.5f), ["k_same2"] = (0.9f, 0.5f), ["k86_sick"] = (0.9f, 2f), ["k87_sick"] = (0.5f, 0.5f),
		["m1"] = (1f, 2f), ["m2w"] = (0.9f, 0.6f), ["m86_back"] = (1f, 2f), ["z05_kraus"] = (0.9f, 0.5f), ["s_captain"] = (1.9f, 0.5f), ["d86_kehoe"] = (0.8f, 0.5f),
	};

	/// <summary>Puts a scene's own noises in the list; <paramref name="coughs"/> is the body's part of it. What's returned is when they may begin to talk. (SoundCues.Arrive)</summary>
	public static float Arrive(Cues c, float door, float there, SceneDef s, bool again, Action<float, float> coughs)
	{
		if (!Coughs.TryGetValue(s.Id, out var k)) return there + 0.05f;
		// up to .85 is on the way, and after it's from when they got here
		var at = again ? k.At * 0.4f : k.At <= 0.85f ? door + k.At / 0.85f * (there - door) : there + k.At - 0.85f;
		coughs(at, k.Long);
		return Math.Max(there + 0.05f, at + k.Long);
	}
}
