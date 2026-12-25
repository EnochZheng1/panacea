using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// A line, as it will be said: when each of its characters is printed, in seconds, and how far the mouth is open, a hundred times a
/// second. The voice makes them (<see cref="Voice.Make"/>, and then there's a <see cref="Line"/>); without one it has nobody's voice, and only keeps time.
/// </summary>
public sealed record Timing(float[] At, byte[] Mouth, float Seconds, Spoken? Line = null)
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

/// <summary>Whose voice a line is said in, how they are, and who else speaks in it: as it was before the choice was made, since that's how they'll say what they think of it.</summary>
public sealed record Speaker(VoiceDef Who, VoiceState How, Func<int, VoiceDef?>? By);

/// <summary>What the stage asks of the sound, in one place. The names are the sound list's.</summary>
public static class Heard
{
	/// <summary>Seconds into the line that's being said, by the sound card; less than nothing when it's to go by the clock.</summary>
	public static float Now => Voice.Now;
	/// <summary>Begins to say it.</summary>
	public static void Begin(Timing line) { if (line.Line is { } said) Voice.Begin(said); }
	/// <summary>It's been skipped, or there's nobody there to say it any more.</summary>
	public static void Stop() => Voice.Stop();

	/// <summary>Who says it: a scene's own words, or what's said to one of its choices.</summary>
	public static Speaker By(Game g, SceneDef s, string? choice = null) => new(SoundCues.Voice(g, s), SoundCues.State(g, s), SoundCues.Others(s, choice));
	/// <summary>Has a line worked out, while they walk up to say it. None is, if nothing's to move.</summary>
	public static Task<Timing>? Make(Speaker by, string text)
	{
		if (Motion.Now == Motion.Level.None || text.Length == 0) return null;
		return Task.Run(() => { var s = Voice.Make(text, by.Who, by.How, by.By); return new Timing(s.At, s.Mouth, s.Seconds, s); });
	}

	/// <summary>Words that are somebody's though there are no marks round them: all of it's said.</summary>
	public static Task<Timing>? Aloud(VoiceDef who, string text, VoiceState how = default)
	{
		if (Motion.Now == Motion.Level.None || text.Length == 0) return null;
		// (the voice only says what's between the marks)
		return Task.Run(() => { var s = Voice.Make("“" + text + "”", who, how); return new Timing(s.At[1..^1], s.Mouth, s.Seconds, s); });
	}

	/// <summary>What somebody's feet sound like.</summary>
	public static string Feet(string cut) => cut.Contains("boy") || cut.Contains("girl") && !cut.Contains("shop") ? "steps_boy" : cut.Contains("lady") || cut.Contains("mother") || cut.Contains("ellsworth") || cut.Contains("seamstress") || cut.Contains("widow") || cut.Contains("shopgirl") || cut.Contains("lucia") || cut.Contains("filomena") ? "steps_shoes" : "steps_boots";

	/// <summary>A noise in somebody's own voice: only the people who last do it of their own accord.</summary>
	public static void Utter(string noise, Guest who, float db = 0) { if (!Cues.Held) Voice.Utter(noise, VoiceCast.Of(who.Who, null, who.Cut), db: db); }

	/// <summary>Puts a scene's own noises in the list; <paramref name="coughs"/> is the body's part of it. What's returned is when they may begin to talk.</summary>
	public static float Arrive(Cues c, float door, float there, Game g, SceneDef s, bool again, Action<float, float> coughs) => SoundCues.Arrive(c, door, there, g, s, again, coughs);
}
