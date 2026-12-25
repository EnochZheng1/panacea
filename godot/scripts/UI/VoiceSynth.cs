using System;
using System.Collections.Generic;
using System.Linq;

namespace Panacea.UI;

/// <summary>How somebody's sentences go up and down.</summary>
public enum Air { Plain, Lilt, Clipped, Song, Grand, Selling, Timid, Drawl }

/// <summary>
/// Somebody's voice. Nothing in it is a recording: it is a throat (a buzz, and some breath), a mouth
/// (five resonances, longer or shorter), and a way of going about a sentence.
/// </summary>
public sealed record VoiceDef(string Id)
{
	/// <summary>The middle of the voice, in Hz: 85 a very big man, 120 a man, 200 a woman, 300 a child.</summary>
	public float Hz { get; init; } = 120;
	/// <summary>How far it goes up and down, in semitones either side.</summary>
	public float Range { get; init; } = 3.5f;
	/// <summary>The length of the mouth and throat: under 1 a big head, 1 a man, 1.16 a woman, 1.32 a child.</summary>
	public float Tract { get; init; } = 1;
	/// <summary>Syllables to the second, as it would be in English.</summary>
	public float Rate { get; init; } = 6.6f;
	public float Breath { get; init; } = 0.15f;
	public float Rough { get; init; } = 0.1f;
	public float Nasal { get; init; } = 0.1f;
	/// <summary>−1 muffled, 0 plain, 1 hard.</summary>
	public float Bright { get; init; }
	/// <summary>An old voice, or a cold one: a wobble, of about so many semitones.</summary>
	public float Tremor { get; init; }
	/// <summary>How far each syllable runs into the next, 0 to 1.</summary>
	public float Slur { get; init; } = 0.15f;
	/// <summary>How much is made of the consonants, 0 to 1.</summary>
	public float Clear { get; init; } = 0.6f;
	/// <summary>How much longer a strong syllable is than a weak one. 0 is every syllable alike.</summary>
	public float Swing { get; init; } = 0.5f;
	/// <summary>How long the stops are at commas and periods; 1 is ordinary.</summary>
	public float Rests { get; init; } = 1;
	public Air Air { get; init; } = Air.Plain;
	/// <summary>In dB, against everybody else.</summary>
	public float Level { get; init; }
}

/// <summary>What has happened to them since. Every one is 0 to 1, and they may be mixed.</summary>
public readonly record struct VoiceState(float Harm = 0, float Want = 0, float Dosed = 0, float Grief = 0, float Anger = 0, float Hush = 0, float Loud = 0, float Drink = 0)
{
	/// <summary>The same person, as they are today.</summary>
	public VoiceDef On(VoiceDef v) => v with
	{
		Hz = v.Hz * MathF.Pow(2, (-1.5f * Harm + 1.6f * Want - 2.2f * Dosed - 1.2f * Grief + 1.6f * Anger + 3.5f * Loud - 0.8f * Drink) / 12),
		Range = Math.Max(0.5f, v.Range * (1 - 0.45f * Harm - 0.25f * Want - 0.45f * Dosed - 0.6f * Grief + 0.35f * Anger + 0.2f * Loud + 0.35f * Drink)),
		Rate = v.Rate * (1 - 0.22f * Harm + 0.14f * Want - 0.27f * Dosed - 0.2f * Grief + 0.1f * Anger - 0.12f * Loud - 0.2f * Drink),
		Breath = Math.Min(1, v.Breath + 0.35f * Harm + 0.15f * Want + 0.25f * Dosed + 0.25f * Grief + 0.05f * Drink),
		Rough = Math.Min(1, v.Rough + 0.15f * Harm + 0.1f * Want + 0.15f * Dosed + 0.2f * Anger + 0.1f * Drink),
		Bright = Math.Clamp(v.Bright - 0.35f * Harm - 0.4f * Dosed - 0.3f * Grief + 0.4f * Anger + 0.5f * Loud, -1, 1),
		Tremor = v.Tremor + 0.8f * Want + 0.25f * Grief + 0.15f * Harm,
		Slur = Math.Min(0.95f, v.Slur + 0.25f * Harm + 0.55f * Dosed + 0.6f * Drink - 0.1f * Anger),
		Clear = Math.Clamp(v.Clear - 0.2f * Harm - 0.35f * Dosed - 0.3f * Drink + 0.15f * Anger, 0.05f, 1),
		Rests = v.Rests * (1 + 0.6f * Harm - 0.2f * Want + 0.7f * Dosed + 0.8f * Grief - 0.25f * Anger + 0.3f * Drink),
		Level = v.Level - 2.5f * Harm - 2f * Dosed - 2.5f * Grief + 1.5f * Anger + 3f * Loud - 5f * Hush,
	};
}

/// <summary>A line that has been said: the sound, and when each letter of it is to be on the page.</summary>
public sealed class Spoken
{
	public required short[] Pcm { get; init; }
	/// <summary>The second at which each character of the text appears. Never goes backward.</summary>
	public required float[] At { get; init; }
	public required float Seconds { get; init; }
	/// <summary>Where a mouth would be open, a hundred to the second, 0 to 255.</summary>
	public required byte[] Mouth { get; init; }
	/// <summary>How many syllables are said out loud: none, if it's all told.</summary>
	public int Syllables { get; init; }
	/// <summary>The second at which somebody first opens their mouth, and the one at which they've done; the same if nobody does.</summary>
	public float From { get; init; }
	public float To { get; init; }
}

/// <summary>
/// Turns a line into somebody mumbling it. Only what is between quotation marks is said; everything else takes
/// a little time and makes no sound. The same line, in the same voice, always comes out the same.
/// </summary>
public static class VoiceSynth
{
	public const int Hz = 22050;
	private const int Hop = 110;               // 5 ms
	private const float Dt = Hop / (float)Hz;

	// ---------- the letters ----------

	private readonly record struct Vow(float F1, float F2, float F3);
	private static readonly Vow
		I = new(280, 2250, 2950), Ih = new(400, 1950, 2550), E = new(530, 1800, 2480), Ae = new(680, 1680, 2420),
		A = new(730, 1200, 2450), O = new(560, 880, 2420), Uh = new(440, 1050, 2250), U = new(310, 900, 2250),
		V = new(630, 1200, 2400), S = new(500, 1480, 2480), Yu = new(290, 1950, 2300), Er = new(480, 1350, 1750);

	private enum Con { None, P, B, M, F, V, W, T, D, N, S, Z, L, R, Th, K, G, Ng, H, Sh, J, Y }

	private struct Syl
	{
		public Con On, Glide, Off;
		public Vow From, To;
		/// <summary>0 weak, 1 strong.</summary>
		public float Stress;
		/// <summary>For a language with tones: 1 to 4, 5 for none; 0 where there aren't any.</summary>
		public int Tone;
		public int First, Last;
	}

	private sealed class Clause
	{
		public readonly List<Syl> Syls = new();
		public char End = ' ';
		public int EndAt;
		public bool What, Loud;
		public float Rest;
		public int Quiet;                       // characters of telling that come before it
		public int QuietFrom;
		/// <summary>Which of the text's quotations this is out of, from 0.</summary>
		public int Quote;
	}

	private static readonly HashSet<string> Weak = new() { "a", "an", "the", "of", "to", "and", "in", "on", "it", "is", "was", "for", "at", "as", "he", "she", "you", "i", "that", "them", "they", "we", "her", "his", "my", "your", "be", "or", "but", "if", "so", "had", "has", "have", "with", "from", "by", "its", "are", "were", "can", "do", "me", "him", "there", "than", "then", "would", "will", "some", "not", "its", "ive", "ill", "id", "im", "its", "youre", "dont" };
	private static readonly HashSet<string> Wh = new() { "what", "who", "how", "why", "where", "when", "which", "whats", "whos", "whose" };
	private const string Vowels = "aeiouy";

	private static Con Of(string s, int i, out int took)
	{
		took = 1;
		var c = s[i]; var d = i + 1 < s.Length ? s[i + 1] : ' ';
		if (d == 'h' && c is 't' or 's' or 'c' or 'p' or 'w' or 'g' && d == 'h') { took = 2; return c switch { 't' => Con.Th, 's' => Con.Sh, 'c' => Con.J, 'p' => Con.F, 'w' => Con.W, _ => Con.None }; }
		if (c == 'n' && d is 'g' or 'k' && c == 'n') { took = d == 'g' ? 2 : 1; return Con.Ng; }
		if (c == 'q') { took = 2; return Con.K; }
		return c switch
		{
			'b' => Con.B, 'p' => Con.P, 'm' => Con.M, 'f' => Con.F, 'v' => Con.V, 'w' => Con.W, 't' => Con.T, 'd' => Con.D, 'n' => Con.N,
			's' or 'x' => Con.S, 'z' => Con.Z, 'l' => Con.L, 'r' => Con.R, 'c' => "eiy".Contains(d) ? Con.S : Con.K, 'k' => Con.K,
			'g' => d is 'e' or 'i' ? Con.J : Con.G, 'h' => Con.H, 'j' => Con.J, 'y' => Con.Y, _ => Con.None,
		};
	}

	private static (Vow From, Vow To) Sound(string g, bool open, bool magic, bool r)
	{
		if (r) return g[0] switch { 'a' => (A, A), 'o' => (O, O), 'e' or 'i' or 'u' or 'y' => (Er, Er), _ => (Er, Er) };
		return g switch
		{
			"ee" or "ea" or "ie" or "ei" => (I, I), "oo" or "ue" or "ew" => (U, U), "ou" or "ow" => (A, Uh), "oi" or "oy" => (O, Ih),
			"ai" or "ay" or "ey" => (E, I), "au" or "aw" => (O, O), "oa" or "oe" => (O, Uh), "ui" or "uy" => (U, I),
			_ => g[0] switch
			{
				'a' => magic ? (E, I) : (Ae, Ae), 'e' => open || magic ? (I, I) : (E, E), 'i' => open || magic ? (A, Ih) : (Ih, Ih),
				'o' => open || magic ? (O, Uh) : (A, A), 'u' => magic ? (Yu, U) : (V, V), 'y' => open ? (I, I) : (Ih, Ih), _ => (S, S),
			},
		};
	}

	/// <summary>A word, as syllables: roughly what is written, said by somebody who isn't going to say it twice.</summary>
	private static void Word(string text, int from, int to, Clause c)
	{
		var letters = new List<char>(); var where = new List<int>();
		var caps = 0;
		for (var i = from; i < to; i++) if (char.IsLetter(text[i])) { if (char.IsUpper(text[i])) caps++; letters.Add(char.ToLowerInvariant(text[i])); where.Add(i); }
		if (letters.Count == 0)
		{
			// a figure is a syllable to a digit, or near enough
			for (var i = from; i < to; i++) if (char.IsDigit(text[i])) c.Syls.Add(new Syl { On = (Con)(1 + (text[i] * 7) % 14), From = E, To = Ih, Stress = 0.7f, First = i, Last = i });
			return;
		}
		if (caps > 1 && caps == letters.Count) c.Loud = true;
		var w = new string(letters.ToArray());
		if (c.Syls.Count == 0 && Wh.Contains(w)) c.What = true;
		var weak = Weak.Contains(w);
		var n = 0;
		var at = 0;
		var on = Con.None; var glide = Con.None;
		while (at < w.Length)
		{
			// the consonants up to the next vowel: the last of them begins the syllable
			while (at < w.Length && (!Vowels.Contains(w[at]) || w[at] == 'y' && at == 0 && w.Length > 1))
			{
				var k = Of(w, at, out var took);
				if (k != Con.None) { if (k is Con.L or Con.R or Con.W && on is not (Con.None or Con.L or Con.R or Con.N or Con.M)) glide = k; else { on = k; glide = Con.None; } }
				at += took;
			}
			if (at >= w.Length) break;
			var start = at;
			while (at < w.Length && Vowels.Contains(w[at]) && at - start < 2) at++;
			if (w[at - 1] is 'a' or 'e' or 'o' && at < w.Length && w[at] == 'w') at++;
			var g = w[start..at];
			// an e at the end is only there to be looked at
			if (g == "e" && at == w.Length && n > 0) break;
			var r = at < w.Length && w[at] == 'r' && (at + 1 >= w.Length || !Vowels.Contains(w[at + 1]));
			var magic = at + 1 < w.Length && !Vowels.Contains(w[at]) && w[at + 1] == 'e' && at + 2 >= w.Length || g == "i" && at < w.Length - 1 && w[at] == 'g' && w[at + 1] == 'h';
			var off = Con.None;
			if (at < w.Length)
			{
				var last = true;
				for (var j = at; j < w.Length; j++) if (Vowels.Contains(w[j]) && !(j == w.Length - 1 && w[j] == 'e')) { last = false; break; }
				if (last) off = Of(w, at, out _);
				if (off == Con.R) off = Con.None;
			}
			var (a, b) = Sound(g, at == w.Length, magic, r);
			c.Syls.Add(new Syl { On = on, Glide = glide, Off = off, From = a, To = b, Stress = weak ? 0 : n == 0 ? 1 : 0.35f, First = where[Math.Min(start, where.Count - 1)], Last = where[Math.Min(at, where.Count) - 1] });
			n++;
			on = Con.None; glide = Con.None;
			if (n == 4) break;
		}
		if (n == 0) c.Syls.Add(new Syl { On = on, From = S, To = S, Stress = 0.2f, First = where[0], Last = where[^1] });
	}

	/// <summary>Chinese: how a character is said, as pinyin with its tone ("ma1"). Null where there isn't a table for it.</summary>
	public static Func<char, string?>? Pinyin;

	private static bool Han(char c) => c >= 0x3400 && c <= 0x9FFF;

	private static void Character(char ch, int at, Clause c)
	{
		var p = Pinyin?.Invoke(ch) ?? "e4";
		var tone = char.IsDigit(p[^1]) ? p[^1] - '0' : 5;
		var s = char.IsDigit(p[^1]) ? p[..^1] : p;
		var k = 0;
		while (k < s.Length && !"aeiouv".Contains(s[k])) k++;
		var ini = s[..k]; var fin = s[k..];
		var on = ini switch
		{
			"b" => Con.B, "p" => Con.P, "m" => Con.M, "f" => Con.F, "d" => Con.D, "t" => Con.T, "n" => Con.N, "l" => Con.L, "g" => Con.G, "k" => Con.K, "h" => Con.H,
			"j" or "zh" => Con.D, "q" or "ch" => Con.J, "x" or "sh" => Con.Sh, "r" => Con.R, "z" => Con.D, "c" or "s" => Con.S, "y" => Con.Y, "w" => Con.W, _ => Con.None,
		};
		var off = fin.EndsWith("ng") ? Con.Ng : fin.EndsWith('n') ? Con.N : Con.None;
		var body = fin.Replace("ng", "").Replace("n", "").Replace("r", "");
		var front = ini is "j" or "q" or "x" or "y";
		(Vow, Vow) v = body switch
		{
			"a" => (A, A), "o" => (O, O), "e" => (S, V), "i" => ini is "zh" or "ch" or "sh" or "r" or "z" or "c" or "s" ? (Uh, Uh) : (I, I), "u" => front ? (Yu, Yu) : (U, U), "v" => (Yu, Yu),
			"ai" => (A, I), "ei" => (E, I), "ao" => (A, Uh), "ou" => (O, U), "ia" => (I, A), "ie" => (I, E), "iao" => (Ih, O), "iu" => (I, O), "ua" => (U, A), "uo" => (U, O), "uai" => (Uh, Ae), "ui" => (U, E), "ue" or "ve" => (Yu, E), "io" => (I, O), _ => (S, S),
		};
		c.Syls.Add(new Syl { On = on, Off = off, From = v.Item1, To = v.Item2, Stress = tone == 5 ? 0.1f : 0.75f, Tone = tone, First = at, Last = at });
	}

	/// <summary>Breaks a text into what is said and what isn't, and what is said into clauses.</summary>
	private static List<Clause> Read(string text, bool all)
	{
		var list = new List<Clause>();
		var c = new Clause();
		var said = all;
		var word = -1;
		var quiet = 0; var quietFrom = 0; var quote = all ? 0 : -1;
		void Close(int i) { if (word >= 0) { Word(text, word, i, c); word = -1; } }
		void End(char by, int i, float rest)
		{
			Close(i);
			if (c.Syls.Count == 0) { if (list.Count > 0 && list[^1].Rest < rest) { list[^1].Rest = rest; if (list[^1].End is ' ' or ',') list[^1].End = by; } return; }
			c.End = by; c.EndAt = i; c.Rest = rest;
			list.Add(c);
			c = new Clause { Quote = quote };
		}
		for (var i = 0; i < text.Length; i++)
		{
			var ch = text[i];
			if (ch == '“') { said = true; if (!all) quote++; c = new Clause { Quiet = quiet, QuietFrom = quietFrom, Quote = quote }; quiet = 0; continue; }
			if (ch == '”' && !all) { End(' ', i, 0.06f); said = false; quietFrom = i + 1; continue; }
			if (!said) { quiet++; continue; }
			if (ch == '\u00AD') continue;      // a soft hyphen is only for the compositor
			if (Han(ch)) { Close(i); Character(ch, i, c); continue; }
			if (char.IsLetterOrDigit(ch) || ch is '’' or '\'' && word >= 0) { if (word < 0) word = i; continue; }
			switch (ch)
			{
				case ',' or '，' or '、': End(',', i, 0.14f); break;
				case ';' or '；' or ':' or '：': End(';', i, 0.24f); break;
				case '—': End('—', i, 0.26f); break;
				case '…': End('…', i, 0.5f); break;
				case '.' or '。': if (word >= 0 && i - word <= 3 && text[word..i] is "Mr" or "Dr" or "Mrs" or "St") { Close(i); break; } End('.', i, 0.32f); break;
				case '?' or '？': End('?', i, 0.36f); break;
				case '!' or '！': End('!', i, 0.32f); break;
				default: Close(i); break;
			}
		}
		End('.', text.Length, 0);
		if (quiet > 0) list.Add(new Clause { Quiet = quiet, QuietFrom = quietFrom });
		return list;
	}

	// ---------- the throat and the mouth, a frame to 5 ms ----------

	private struct Frame { public float F1, F2, F3, N, Av, Ah, Af, Ff, Fb, St; }

	private sealed class Track
	{
		public readonly List<Frame> F = new();
		public float Seconds => F.Count * Dt;
		private float _owed;
		/// <summary>So many seconds of something, changing from its beginning (0) to its end (1).</summary>
		public void Add(float seconds, Func<float, Frame> of)
		{
			_owed += seconds / Dt;
			var n = (int)_owed; _owed -= n;
			for (var i = 0; i < n; i++) F.Add(of(n == 1 ? 0.5f : i / (float)(n - 1)));
		}
	}

	private static uint Hash(string s) { var h = 2166136261u; foreach (var c in s) { h ^= c; h *= 16777619; } return h | 1; }
	private struct Dice { private uint _x; public Dice(uint seed) => _x = seed; public float Next() { _x ^= _x << 13; _x ^= _x >> 17; _x ^= _x << 5; return _x / 4294967296f; } public float Bell() => (Next() + Next() + Next() - 1.5f) / 1.5f; }

	private static float Lerp(float a, float b, float t) => a + (b - a) * t;
	private static Vow Mix(Vow a, Vow b, float t) => new(Lerp(a.F1, b.F1, t), Lerp(a.F2, b.F2, t), Lerp(a.F3, b.F3, t));
	private static float Hump(float u) => Math.Max(0, MathF.Sin(MathF.PI * Math.Clamp(u, 0, 1)));

	private static (Vow At, float Ff, float Fb) Place(Con c) => c switch
	{
		Con.P or Con.B or Con.M => (new Vow(240, 900, 2250), 900, 900), Con.F or Con.V => (new Vow(260, 1100, 2300), 3800, 3000), Con.W => (new Vow(300, 680, 2200), 700, 500),
		Con.T or Con.D or Con.N => (new Vow(240, 1720, 2650), 3900, 1400), Con.S or Con.Z => (new Vow(260, 1650, 2600), 4700, 1300), Con.Th => (new Vow(270, 1400, 2550), 3300, 2800),
		Con.L => (new Vow(350, 1250, 2750), 0, 1), Con.R => (new Vow(330, 1100, 1600), 0, 1), Con.K or Con.G or Con.Ng => (new Vow(240, 1900, 2350), 1900, 700),
		Con.Sh or Con.J => (new Vow(260, 1850, 2500), 2700, 1100), Con.Y => (new Vow(270, 2150, 2900), 0, 1), _ => (new Vow(500, 1480, 2480), 1500, 1500),
	};

	/// <summary>One syllable, laid on the track.</summary>
	private static void Lay(Track t, Syl s, float seconds, float st0, float st1, float st2, float loud, VoiceDef v)
	{
		var c = v.Clear;
		var from = Mix(s.From, S, (1 - c) * 0.35f + (s.Stress < 0.3f ? 0.3f : 0));
		var to = Mix(s.To, S, (1 - c) * 0.35f + (s.Stress < 0.3f ? 0.3f : 0));
		var k = Math.Clamp(seconds / 0.16f, 0.55f, 1.5f);
		var spent = 0f;
		Frame At(Vow q, float av, float ah, float af, float ff, float fb, float st, float n = 0) => new() { F1 = q.F1, F2 = q.F2, F3 = q.F3, Av = av * loud, Ah = ah * loud, Af = af * loud, Ff = ff, Fb = fb, St = st, N = n };
		void Put(float d, Func<float, Frame> f) { d *= k; t.Add(d, f); spent += d; }
		var (q, ff, fb) = Place(s.On);
		switch (s.On)
		{
			case Con.P or Con.T or Con.K:
				Put(0.030f, _ => At(q, 0, 0, 0, ff, fb, st0));
				Put(0.010f, _ => At(q, 0, 0.1f, 0.55f * c, ff, fb, st0));
				Put(0.024f, u => At(Mix(q, from, 0.5f + 0.5f * u), 0.1f * u, 0.45f * c, 0, ff, fb, st0));
				break;
			case Con.B or Con.D or Con.G:
				Put(0.028f, _ => At(q, 0.13f, 0, 0, ff, fb, st0));
				Put(0.007f, _ => At(q, 0.25f, 0, 0.28f * c, ff, fb, st0));
				break;
			case Con.M or Con.N or Con.Ng:
				Put(0.042f, _ => At(q, 0.5f, 0, 0, ff, fb, st0, 1));
				break;
			case Con.S or Con.Sh or Con.F or Con.Th:
				Put(0.048f, u => At(q, 0, 0.05f, (s.On is Con.S or Con.Sh ? 0.34f : 0.2f) * c * Hump(0.15f + 0.7f * u), ff, fb, st0));
				break;
			case Con.J:
				Put(0.022f, _ => At(q, 0.05f, 0, 0, ff, fb, st0));
				Put(0.034f, u => At(q, 0.1f, 0.05f, 0.4f * c * (1 - 0.6f * u), ff, fb, st0));
				break;
			case Con.V or Con.Z:
				Put(0.038f, _ => At(q, 0.4f, 0.05f, 0.14f * c, ff, fb, st0));
				break;
			case Con.L or Con.R or Con.W or Con.Y:
				Put(0.040f, _ => At(q, 0.62f, 0, 0, ff, fb, st0));
				break;
			case Con.H:
				Put(0.036f, _ => At(from, 0.12f, 0.55f, 0, ff, fb, st0));
				break;
			default:
				Put(0.008f, u => At(from, 0.3f * u, 0.1f, 0, ff, fb, st0));
				break;
		}
		if (s.Glide != Con.None) { var g = Place(s.Glide).At; Put(0.028f, _ => At(g, 0.6f, 0, 0, ff, fb, st0)); }
		var tail = s.Off == Con.None ? 0.012f : s.Off is Con.M or Con.N or Con.Ng ? 0.042f : 0.034f;
		var body = Math.Max(0.038f, seconds - spent - tail * k);
		t.Add(body, u =>
		{
			var e = Math.Min(1, 0.55f + u * 5) * (1 - 0.28f * u);
			var st = u < 0.5f ? Lerp(st0, st1, u * 2) : Lerp(st1, st2, u * 2 - 1);
			return At(Mix(from, to, Math.Clamp((u - 0.25f) / 0.6f, 0, 1)), (0.78f + 0.22f * s.Stress) * e, 0.05f, 0, ff, fb, st, s.Off is Con.M or Con.N or Con.Ng ? 0.45f * u : 0);
		});
		var (o, of, ob) = Place(s.Off);
		if (s.Off is Con.M or Con.N or Con.Ng) Put(tail, _ => At(o, 0.42f, 0, 0, of, ob, st2, 1));
		else if (s.Off is Con.S or Con.Sh or Con.F or Con.Th or Con.Z or Con.V or Con.J) Put(tail, u => At(o, s.Off is Con.Z or Con.V ? 0.25f : 0, 0.03f, 0.22f * c * (1 - 0.5f * u), of, ob, st2));
		else if (s.Off is Con.L or Con.R) Put(tail, _ => At(o, 0.5f, 0, 0, of, ob, st2));
		else if (s.Off != Con.None) Put(tail, _ => At(o, 0.02f, 0, 0, of, ob, st2));
		else Put(tail, u => At(to, 0.35f * (1 - u), 0.06f, 0, of, ob, st2));
	}

	/// <summary>Where the voice is at a point in a clause, before anything is done about its syllables, in ranges.</summary>
	private static float Line(Clause c, float u, float left, VoiceDef v, bool last)
	{
		// left: syllables still to come, the present one being 0
		var y = 0.45f - 0.9f * u;
		var end = MathF.Exp(-left / 1.1f);
		var q = c.End == '?';
		y = v.Air switch
		{
			Air.Lilt => 0.15f - 0.2f * u + 0.4f * MathF.Sin(u * 7.5f),
			Air.Clipped => 0.25f - 0.4f * u,
			Air.Song => 0.3f - 0.5f * u + 0.35f * Hump(u * 1.05f),
			Air.Grand => 0.6f - 1.2f * u,
			Air.Selling => -0.35f + 0.8f * u,
			Air.Timid => 0.05f - 0.25f * u,
			Air.Drawl => 0.35f - 0.7f * u + 0.25f * MathF.Sin(u * 5),
			_ => y,
		};
		if (q) return c.What ? y + 0.75f * MathF.Exp(-u * 4) - 0.35f * end : y + 1.35f * end + 0.15f;
		if (!last) return y + (v.Air == Air.Clipped ? 0.1f : 0.45f) * end;
		return y + end * v.Air switch { Air.Lilt => 0.55f, Air.Timid => 0.6f, Air.Selling => c.End == '!' ? 0.9f : 0.35f, Air.Clipped => -1.1f, Air.Grand => -1.2f, Air.Drawl => -0.9f, _ => -0.85f };
	}

	/// <summary>Says a line. With <paramref name="all"/>, the whole of it is spoken, and not only what's quoted.</summary>
	/// <param name="pace">1 as it comes; 1.4 for quick.</param>
	/// <param name="by">Who says each quotation, by its number from 0, where it isn't all one person; null for the one who's speaking.</param>
	/// <param name="most">The most seconds of it to be said out loud; the rest is only written.</param>
	/// <param name="told">Letters to the second of what isn't said, before anybody has spoken and after they've done.</param>
	/// <param name="between">The same, between two things that are said: it's a rest, and often the joke.</param>
	public static Spoken Say(string text, VoiceDef who, VoiceState how = default, bool all = false, float pace = 1, float most = 60, float told = 150, float between = 62, Func<int, VoiceDef?>? by = null)
	{
		var v = how.On(who);
		var dice = new Dice(Hash(who.Id + text));
		var me = v;
		var t = new Track();
		var parts = new List<(VoiceDef V, Track T)>();
		var off = 0f;
		float Now() => off + t.F.Count * Dt;
		var at = new float[text.Length];
		Array.Fill(at, -1);
		var clauses = Read(text, all);
		var syllables = 0;
		var tones = clauses.Any(c => c.Syls.Any(s => s.Tone > 0));
		Frame Still() { var f = t.F.Count > 0 ? t.F[^1] : new Frame { F1 = S.F1, F2 = S.F2, F3 = S.F3, Ff = 2000, Fb = 1500 }; f.Av = f.Ah = f.Af = 0; return f; }
		var first = Still(); t.Add(0.03f, _ => first);
		var final = clauses.FindLastIndex(c => c.Syls.Count > 0);
		float opens = -1, shuts = 0;
		for (var ci = 0; ci < clauses.Count; ci++)
		{
			var c = clauses[ci];
			if (c.Quiet > 0)
			{
				var secs = c.Quiet / ((opens < 0 || ci > final ? told : between) * MathF.Sqrt(pace / 1.45f) * (tones ? 0.4f : 1));
				var from = Now();
				// (the mark that shut the last quotation goes with it: left till later, it held back everything after it)
				for (var i = c.QuietFrom - 1; i >= 0 && at[i] < 0; i--) at[i] = from;
				for (int i = c.QuietFrom, n = 0; i < text.Length && n < c.Quiet; i++) { if (at[i] >= 0) continue; at[i] = from + secs * n / c.Quiet; n++; }
				var f = Still(); f.St = 0; t.Add(secs, _ => f);
			}
			var N = c.Syls.Count;
			if (N == 0) continue;
			var next = by?.Invoke(c.Quote) ?? me;
			if (next != v) { parts.Add((v, t)); off = Now(); t = new Track(); v = next; }
			var beat = 1 / (v.Rate * pace * (tones ? 1.22f : 1));
			// nobody is kept waiting: from the sixth second a long speech gets on with it, and is a little quieter
			var on = Math.Clamp((Now() - 6) / 4, 0, 1);
			var hurry = 1 + 0.35f * on;
			var settle = 1 - 0.22f * on;
			var last = c.End is '.' or '!' or '?' or '…';
			var loud = c.Loud ? 1 : 0;
			var wide = v.Range * (c.End == '!' || c.Loud ? 1.35f : 1);
			var lift = (c.End == '!' ? 1.2f : 0) + 3f * loud + dice.Bell() * 0.5f;
			for (var i = 0; i < N; i++)
			{
				var s = c.Syls[i];
				var left = N - 1 - i;
				var u = N == 1 ? 0.6f : i / (float)(N - 1);
				var len = beat / hurry * (tones ? (s.Tone == 5 ? 0.62f : 1) : Lerp(1, Lerp(0.55f, 1.28f, s.Stress), v.Swing));
				// the last of a sentence is let go of slowly, and somebody Italian leans on the one before it
				if (left == 0 && !tones) len *= last ? 1.45f : 1.2f;
				if (left == 0 && tones) len *= last ? 1.3f : 1.12f;
				if (v.Air == Air.Song && left == 1) len *= 1.35f;
				if (v.Air == Air.Grand && s.Stress > 0.9f) len *= 1.12f;
				len *= 1 + 0.10f * dice.Bell() * (v.Air == Air.Clipped ? 0.4f : 1);
				var mid = Line(c, u, left, v, last) * wide + lift + dice.Bell() * 0.22f * v.Range;
				float a, b, d;
				if (s.Tone > 0)
				{
					var w = Math.Max(1.6f, wide * 0.62f);
					// two thirds together, and the first of them is said as a second
					var tone = s.Tone == 3 && i + 1 < N && c.Syls[i + 1].Tone == 3 ? 2 : s.Tone;
					mid *= 0.55f;
					(a, b, d) = tone switch { 1 => (1f, 1.05f, 1f), 2 => (-0.35f, 0.1f, 1f), 3 => left == 0 && last ? (-0.6f, -1.35f, -0.2f) : (-0.6f, -1.2f, -1.15f), 4 => (1.15f, 0.1f, -1.2f), _ => (0f, -0.15f, -0.4f) };
					(a, b, d) = (mid + a * w, mid + b * w, mid + d * w);
				}
				else
				{
					var hit = s.Stress * v.Air switch { Air.Lilt => 0.3f, Air.Clipped => 0.28f, Air.Song => 0.55f, Air.Grand => 0.5f, Air.Selling => 0.6f, Air.Timid => 0.2f, _ => 0.42f } * wide;
					(a, b, d) = (mid + hit * 0.4f, mid + hit, mid + hit * 0.25f);
					if (left == 0 && c.End == '?' && !c.What) d += 0.6f * wide;
				}
				var say = opens < 0 || Now() - opens < most;
				var begin = Now();
				if (say) { if (opens < 0) opens = begin; }
				Lay(t, s, len, a, b, d, (0.72f + 0.28f * s.Stress) * (1 - 0.2f * u) * settle * (say ? 1 : 0), v);
				if (say) { syllables++; shuts = Now(); }
				// its letters, and any that came before them and weren't said
				var j = s.First;
				while (j > 0 && at[j - 1] < 0) j--;
				for (var x = j; x <= s.Last; x++) if (at[x] < 0) at[x] = begin + (Now() - begin) * Math.Max(0, x - s.First) / Math.Max(1, s.Last - s.First + 1);
			}
			for (var x = 0; x <= Math.Min(c.EndAt, text.Length - 1); x++) if (at[x] < 0) at[x] = Now();
			var still = Still();
			t.Add(c.Rest * v.Rests / MathF.Sqrt(pace) / hurry, _ => still);
		}
		var end = Now();
		var floor = 0f;
		for (var i = 0; i < at.Length; i++) { if (at[i] < 0) at[i] = floor; floor = at[i] = Math.Max(floor, at[i]); }
		var g = Still(); t.Add(0.12f, _ => g);
		parts.Add((v, t));
		if (parts.Count == 1) return new Spoken { Pcm = Sound(t, v, how.Hush, dice, out var one), At = at, Seconds = end, Mouth = one, Syllables = syllables, From = Math.Max(0, opens), To = shuts };
		var pcm = new List<short>(); var mouth = new List<byte>();
		foreach (var (pv, pt) in parts) { pcm.AddRange(Sound(pt, pv, pv == me ? how.Hush : 0, dice, out var m)); mouth.AddRange(m.Take(pt.F.Count / 2)); }
		return new Spoken { Pcm = pcm.ToArray(), At = at, Seconds = end, Mouth = mouth.ToArray(), Syllables = syllables, From = Math.Max(0, opens), To = shuts };
	}

	// ---------- things that people do that aren't words ----------

	/// <summary>cough, coughs, sigh, hm, laugh, sob, gasp, sniff, snore, coo, fuss, wail.</summary>
	public static short[] Noise(string what, VoiceDef who, VoiceState how = default, int seed = 1)
	{
		var v = how.On(who);
		var dice = new Dice(Hash(who.Id + what + seed));
		var t = new Track();
		Frame F(Vow q, float av, float ah, float st, float af = 0, float ff = 2000, float fb = 1500, float n = 0) => new() { F1 = q.F1, F2 = q.F2, F3 = q.F3, Av = av, Ah = ah, St = st, Af = af, Ff = ff, Fb = fb, N = n };
		void Rest(float s) => t.Add(s, _ => F(S, 0, 0, 0));
		void Cough(float loud)
		{
			t.Add(0.02f, _ => F(V, 0, 0, 0));
			t.Add(0.045f, u => F(A, 0.45f * loud, 1.5f * loud, 5 - 4 * u, 0.5f * loud * (1 - u), 1500, 1800));
			t.Add(0.10f + 0.05f * dice.Next(), u => F(V, 0.35f * loud * (1 - u), 0.95f * loud * (1 - 0.7f * u), 1 - 5 * u));
			t.Add(0.09f, u => F(V, 0.22f * loud * Hump(u), 0.45f * loud * (1 - u), -3));
		}
		switch (what)
		{
			case "cough": Cough(1); break;
			case "coughs": for (var i = 0; i < 4; i++) { Cough(0.7f + 0.3f * dice.Next()); Rest(0.05f + 0.10f * dice.Next()); } t.Add(0.35f, u => F(S, 0, 0.35f * Hump(u), 0)); Cough(0.8f); break;
			case "sigh": t.Add(0.8f, u => F(Mix(V, S, u), 0.3f * Hump(u * 0.9f) * (1 - u), 0.5f * Hump(u), 3 - 9 * u)); break;
			case "hm": t.Add(0.34f, u => F(new Vow(260, 950, 2250), 0.6f * Hump(u), 0, -1 + 2.5f * u, n: 1)); break;
			case "laugh": for (var i = 0; i < 5; i++) { var k = i; t.Add(0.05f, _ => F(A, 0.05f, 0.6f, 4 - k)); t.Add(0.09f, u => F(A, 0.8f * Hump(0.2f + 0.8f * u) * (1 - 0.12f * k), 0.1f, 5 - 1.3f * k - u)); } break;
			case "sob": for (var i = 0; i < 3; i++) { t.Add(0.10f, u => F(S, 0, 0.5f * Hump(u), 5, 0.05f)); t.Add(0.20f, u => F(Mix(V, U, u), 0.45f * Hump(u), 0.35f, 6 - 5 * u)); Rest(0.06f + 0.1f * dice.Next()); } break;
			case "gasp": t.Add(0.28f, u => F(Mix(S, I, u * 0.4f), 0, 0.7f * MathF.Pow(Hump(u), 0.6f), 0, 0.08f, 2600, 1800)); break;
			case "sniff": t.Add(0.16f, u => F(new Vow(300, 1700, 2700), 0, 0.25f * Hump(u), 0, 0.3f * Hump(u), 3000, 1800, 1)); break;
			case "snore": t.Add(1.0f, u => F(Uh, 0.35f * Hump(u) * (0.5f + 0.5f * MathF.Sin(u * 2 * MathF.PI * 24)), 0.5f * Hump(u), -9, n: 0.7f)); Rest(0.35f); t.Add(0.9f, u => F(S, 0, 0.3f * Hump(u), 0)); break;
			case "coo": t.Add(0.42f, u => F(Mix(U, A, Hump(u)), 0.7f * Hump(u), 0.08f, -2 + 6 * Hump(u))); Rest(0.12f); t.Add(0.30f, u => F(Mix(U, V, u), 0.6f * Hump(u), 0.08f, 1 + 3 * u)); break;
			case "fuss": for (var i = 0; i < 3; i++) { t.Add(0.26f, u => F(Mix(E, Ae, Hump(u)), 0.75f * Hump(u), 0.12f, 1 + 3.5f * Hump(u), n: 0.4f)); Rest(0.10f + 0.12f * dice.Next()); } break;
			case "wail": for (var i = 0; i < 2; i++) { t.Add(0.95f, u => F(Mix(Ae, E, u), MathF.Pow(Hump(0.06f + 0.9f * u), 0.5f), 0.1f, 1 + 5 * Hump(u * 0.9f), n: 0.3f)); t.Add(0.22f, u => F(S, 0, 0.5f * Hump(u), 4)); } break;
			default: throw new ArgumentException(what);
		}
		Rest(0.1f);
		return Sound(t, v, how.Hush, dice, out _);
	}

	// ---------- the sound ----------

	private static float[] Smooth(List<Frame> f, Func<Frame, float> of, float seconds)
	{
		// there and back, so that nothing comes late
		var n = f.Count; var y = new float[n];
		var k = 1 - MathF.Exp(-Dt / Math.Max(0.001f, seconds));
		var x = of(f[0]);
		for (var i = 0; i < n; i++) y[i] = x += (of(f[i]) - x) * k;
		x = y[n - 1];
		for (var i = n - 1; i >= 0; i--) y[i] = x += (y[i] - x) * k;
		return y;
	}

	private struct Pole { private float _a, _b, _c, _1, _2; public void Set(float f, float bw) { f = Math.Min(f, Hz * 0.47f); _c = -MathF.Exp(-2 * MathF.PI * bw / Hz); _b = 2 * MathF.Exp(-MathF.PI * bw / Hz) * MathF.Cos(2 * MathF.PI * f / Hz); _a = 1 - _b - _c; } public float Run(float x) { var y = _a * x + _b * _1 + _c * _2; _2 = _1; _1 = y; return y; } }
	private struct Zero { private float _a, _b, _c, _1, _2; public void Set(float f, float bw) { var c = -MathF.Exp(-2 * MathF.PI * bw / Hz); var b = 2 * MathF.Exp(-MathF.PI * bw / Hz) * MathF.Cos(2 * MathF.PI * f / Hz); var a = 1 - b - c; _a = 1 / a; _b = -b / a; _c = -c / a; } public float Run(float x) { var y = _a * x + _b * _1 + _c * _2; _2 = _1; _1 = x; return y; } }

	private static short[] Sound(Track t, VoiceDef v, float hush, Dice dice, out byte[] mouth)
	{
		var f = t.F;
		if (f.Count == 0) f.Add(default);
		var glide = 0.007f + 0.030f * v.Slur;
		var F1 = Smooth(f, x => x.F1, glide); var F2 = Smooth(f, x => x.F2, glide); var F3 = Smooth(f, x => x.F3, glide);
		var St = Smooth(f, x => x.St, 0.012f + 0.02f * v.Slur); var N = Smooth(f, x => x.N, 0.008f);
		var Av = Smooth(f, x => x.Av, 0.004f + 0.012f * v.Slur); var Ah = Smooth(f, x => x.Ah, 0.004f); var Af = Smooth(f, x => x.Af, 0.0025f);
		var n = f.Count * Hop;
		var y = new float[n];
		Pole r1 = default, r2 = default, r3 = default, r4 = default, r5 = default, np = default, fr = default; Zero nz = default;
		float phase = 1, period = 1, shim = 1, tilt = 0, tilt2 = 0, wob = 0, hp = 0, hpx = 0, lp = 0, lp2 = 0, body = 0;
		var odd = false;
		var open = Math.Clamp(0.56f + 0.22f * v.Breath - 0.12f * v.Bright, 0.38f, 0.82f);
		var dark = Math.Clamp(3600 * MathF.Pow(2, 1.3f * v.Bright - 0.8f * v.Breath), 900, 8500);
		var kt = 1 - MathF.Exp(-2 * MathF.PI * dark / Hz);
		var top = 1 - MathF.Exp(-2 * MathF.PI * (5600 + 1200 * v.Bright) / Hz);
		var shake = 0f;
		for (var i = 0; i < f.Count; i++)
		{
			var tr = v.Tract;
			var narrow = 1 + 0.5f * v.Breath + 0.9f * N[i] * v.Nasal;
			r1.Set(F1[i] * MathF.Pow(tr, 0.8f), 70 * narrow); r2.Set(F2[i] * tr, 100 * narrow); r3.Set(F3[i] * tr, 150 * narrow); r4.Set(3450 * tr, 260); r5.Set(4400 * tr, 380);
			var nose = Math.Clamp(N[i] + 0.55f * v.Nasal, 0, 1);
			np.Set(275, 110); nz.Set(275 + 220 * nose, 110);
			fr.Set(Math.Max(300, f[i].Ff), Math.Max(200, f[i].Fb));
			// a wobble of five or six to the second, that is never quite the same twice
			wob += 2 * MathF.PI * (5.2f + 1.2f * MathF.Sin(i * 0.013f) + (v.Tremor > 0.7f ? 2 : 0)) * Dt;
			shake = shake * 0.9f + 0.1f * dice.Bell();
			var hz = v.Hz * MathF.Pow(2, (St[i] + v.Tremor * 0.75f * MathF.Sin(wob) + 1.2f * shake * (0.3f + v.Rough)) / 12);
			// low in the voice, and at the end of a breath, it creaks
			var creak = Math.Clamp(v.Rough * 1.1f + (St[i] < -v.Range * 0.9f ? 0.25f : 0), 0, 1);
			var av = hush > 0.5f ? 0 : Av[i];
			var ah = hush > 0.5f ? Ah[i] + 0.55f * Av[i] : Ah[i] + v.Breath * 0.42f * Av[i];
			var trem = 1 + 0.22f * v.Tremor * MathF.Sin(wob + 1);
			for (var j = 0; j < Hop; j++)
			{
				phase += 1 / period;
				if (phase >= 1)
				{
					phase -= 1; odd = !odd;
					period = Math.Max(20, Hz / hz * (1 + (0.006f + 0.045f * creak) * dice.Bell()));
					shim = (1 + (0.04f + 0.3f * creak) * dice.Bell()) * (odd ? 1 : 1 - 0.38f * creak);
				}
				var p = phase / open;
				var g = p < 1 ? 2 * p - 3 * p * p : 0;
				tilt += (g * shim - tilt) * kt; tilt2 += (tilt - tilt2) * Math.Min(1, kt * 3);
				var hiss = dice.Next() * 2 - 1;
				var src = tilt2 * av * trem * 1.5f + hiss * ah * 0.17f * (p < 1 ? 1 : 0.45f);
				var x = nz.Run(np.Run(src));
				x = r5.Run(r4.Run(r3.Run(r2.Run(r1.Run(x)))));
				x += fr.Run(hiss) * Af[i] * 0.42f;
				hp = 0.975f * (hp + x - hpx); hpx = x;
				// lifted above 1,500, or a small loudspeaker has nothing to say it with
				body += (hp - body) * 0.35f;
				lp += (hp + 1.3f * (hp - body) - lp) * top; lp2 += (lp - lp2) * top;
				y[i * Hop + j] = lp2;
			}
		}
		// everybody is as loud as everybody else, over the part of it that is sound, and then as loud as they are
		double sum = 0; var on = 0;
		for (var i = 0; i < f.Count; i++) { double e = 0; for (var j = 0; j < Hop; j++) e += y[i * Hop + j] * y[i * Hop + j]; e /= Hop; if (Av[i] + Ah[i] > 0.12f) { sum += e; on++; } }
		var rms = Math.Sqrt(sum / Math.Max(1, on));
		var gain = (float)(0.105 / Math.Max(1e-5, rms)) * MathF.Pow(10, v.Level / 20);
		var pcm = new short[n];
		mouth = new byte[f.Count / 2 + 1];
		for (var i = 0; i < n; i++)
		{
			var x = y[i] * gain;
			// (a peak is leaned on, and not cut off)
			x = MathF.Abs(x) < 0.45f ? x : MathF.Sign(x) * (0.45f + 0.45f * MathF.Tanh((MathF.Abs(x) - 0.45f) / 0.45f));
			pcm[i] = (short)(x * 32000);
		}
		for (var i = 0; i < f.Count; i++) mouth[i / 2] = (byte)Math.Clamp(255 * Av[i] * Math.Clamp((F1[i] - 220) / 480, 0.05f, 1), 0, 255);
		return pcm;
	}
}
