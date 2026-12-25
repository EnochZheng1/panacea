using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Panacea.Slice;
using Panacea.UI;

static void Wav(string path, short[] pcm)
{
	Directory.CreateDirectory(Path.GetDirectoryName(path)!);
	using var w = new BinaryWriter(File.Create(path));
	w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + pcm.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
	w.Write(VoiceSynth.Hz); w.Write(VoiceSynth.Hz * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length * 2);
	foreach (var s in pcm) w.Write(s);
}
var root = args[0];
VoiceSynth.Pinyin = Pinyin.Of;

switch (args[1])
{
	case "six":
	{
		// one line, in six voices, and then each of them on a line of their own
		const string line = "“I’ve had this cough since the ice came in. What have you got that a man can feel?”";
		foreach (var (id, own) in new[] {
			("kraus", "“Ice. The Fulton street dock, twelve hours, wet to here. The foreman says any man that coughs can cough at home. So I don’t cough. I come in here and cough.”"),
			("lucia", "“I’m thirteen. I can do decimals. I can put corks in, I’ve been watching your boy, and he does it wrong.”"),
			("tuttle", "“Amos Tuttle. I hold your paper, Doctor. A hundred and fifty dollars, by Christmas Eve. I don’t press. I find that a man who is pressed makes a poor syrup.”"),
			("ellsworth", "“It’s his teeth. He’s not slept since Sunday, and no more have I. My husband’s on nights and has to have the bed. Is there something you give them?”"),
			("Mr. Lysander Bunce", "“Eleven hundred newspapers,” says Mr. Lysander Bunce. “Nebraska. Ohio. I couldn’t tell you what’s in them. Matter, I believe!”"),
			("Mr. Voss, Funerals Furnished", "“I’ve hesitated to call. But we do seem to have so many friends in common.” Mr. Voss lays down a card with a black edge. “It’s fifty cents for each one you mention me to.”") })
		{
			var v = VoiceCast.ById(id);
			var name = id.Split(' ', ',').First(x => x.Length > 3 && x is not "Lysander" || !id.Contains(' ')).ToLowerInvariant();
			foreach (var (tag, text) in new[] { ("same", line), ("own", own) })
			{
				var s = VoiceSynth.Say(text, v);
				Wav($"{root}/{name}-{tag}.wav", s.Pcm);
				File.WriteAllText($"{root}/{name}-{tag}.json", JsonSerializer.Serialize(new { id, text, seconds = s.Seconds, syllables = s.Syllables, at = s.At }));
				Console.WriteLine($"{name,-10} {tag,-5} {s.Seconds,6:0.00}s  {s.Syllables,3} syllables  {text.Length / s.Seconds,5:0.0} letters/s");
			}
		}
		break;
	}
	case "states":
	{
		const string line = "“Two, this time. I’ve the money. Don’t look at me like that, I’ve the money. I sold the coat, what do I want with a coat?”";
		var k = VoiceCast.ById(args.Length > 2 ? args[2] : "kraus");
		foreach (var (tag, how) in new (string, VoiceState)[] { ("well", default), ("harmed", new(Harm: 1)), ("wanting", new(Want: 1)), ("dosed", new(Dosed: 1)), ("grieving", new(Grief: 1)), ("angry", new(Anger: 1)), ("whisper", new(Hush: 1)), ("loud", new(Loud: 1)), ("drunk", new(Drink: 1)) })
		{
			var s = VoiceSynth.Say(line, k, how);
			Wav($"{root}/states/{k.Id}-{tag}.wav", s.Pcm);
			Console.WriteLine($"{tag,-10} {s.Seconds:0.00}s");
		}
		break;
	}
	case "two":
	{
		var s = VoiceSynth.Say("“They’ve been talking about you,” she says. “What would you like it to do?” you say. “Could it be a chair?” says the smallest.", VoiceCast.ById("A shopgirl"), by: q => q == 1 ? VoiceCast.ById("proprietor") : q == 2 ? VoiceCast.ById("lucia") : null);
		Wav($"{root}/two-people.wav", s.Pcm); Console.WriteLine($"{s.Seconds:0.00}s; pcm {s.Pcm.Length / (float)VoiceSynth.Hz:0.00}s; mouth {s.Mouth.Length / 100f:0.00}s");
		break;
	}
	case "zh":
	{
		foreach (var (id, text) in new[] { ("kraus", "“你就是新来的大夫？我老婆说你不是大夫。我说，人家挂着牌子呢。我这咳嗽，冰一进港就有了。你这儿有什么，是人喝了觉得出来的？”"), ("lucia", "“我十三了。小数我会算。”") })
		{
			var s = VoiceSynth.Say(text, VoiceCast.ById(id));
			Wav($"{root}/zh-{id}.wav", s.Pcm);
			var q = VoiceSynth.Say(text, VoiceCast.ById(id), pace: 1.25f); Console.WriteLine($"zh {id} at 1.25: {q.Seconds:0.00}s; at 1: {s.Seconds:0.00}s {s.Syllables} {text.Length / s.Seconds:0.0} characters/s");
		}
		// the four tones, and none, on one syllable
		var keep = VoiceSynth.Pinyin; var i = 0;
		VoiceSynth.Pinyin = _ => "ma" + (i++ % 5 + 1);
		Wav($"{root}/zh-tones.wav", VoiceSynth.Say("“嘛。嘛。嘛。嘛。嘛。”", VoiceCast.ById("haviland")).Pcm);
		VoiceSynth.Pinyin = keep;
		break;
	}
	case "noises":
	{
		foreach (var (id, what) in new[] { ("kraus", "cough"), ("kraus", "coughs"), ("marino", "coughs"), ("bradford", "sigh"), ("tuttle", "hm"), ("feeney", "laugh"), ("ellsworth", "sob"), ("Miss Dora Lutz", "sniff"), ("kraus", "snore"), ("infant", "coo"), ("infant", "fuss"), ("infant", "wail"), ("haviland", "gasp") })
		{
			var p = VoiceSynth.Noise(what, VoiceCast.ById(id));
			Wav($"{root}/noises/{id.Split(' ')[^1].ToLowerInvariant()}-{what}.wav", p);
			Console.WriteLine($"{id} {what} {p.Length / (float)VoiceSynth.Hz:0.00}s");
		}
		break;
	}
	case "who":
	{
		var c = Content.Load();
		foreach (var g in c.Scenes.GroupBy(x => (x.Who, Name: x.Name ?? c.CastBy[x.Who].Name, Cut: x.Cut ?? c.CastBy[x.Who].Cut)))
		{
			var v = VoiceCast.Of(g.Key.Who, g.Key.Name, g.First().Cut, g.First().Sex ?? c.CastBy[g.Key.Who].Sex);
			Console.WriteLine($"{g.Key.Who}|{g.Key.Name}|{g.Key.Cut}|{g.Count()}|{v.Id}|{v.Hz:0}|{v.Tract:0.00}|{v.Rate:0.0}|{v.Range:0.0}|{v.Air}|{v.Breath:0.00}|{v.Rough:0.00}|{v.Nasal:0.00}|{v.Bright:+0.00;-0.00;0}|{v.Clear:0.00}|{v.Slur:0.00}|{v.Swing:0.00}|{v.Rests:0.00}|{v.Tremor:0.00}|{v.Level:0.#}");
		}
		break;
	}
	case "crowd":
	{
		// two dozen people talking at once, for the rooms: what they say is out of the scenes, and nobody could make it out
		var c = Content.Load(); var all = c.Scenes.Select(x => x.Text).Where(t => t.Contains('“')).ToList();
		var k = 0;
		foreach (var v in VoiceCast.Everybody.Where(v => v.Id is not "infant" && v.Tract < 1.25f && !v.Id.Contains('/')).Take(28))
		{
			var pcm = new List<short>();
			for (var j = 0; pcm.Count < VoiceSynth.Hz * 26; j++) { pcm.AddRange(VoiceSynth.Say(all[(k * 37 + j * 11) % all.Count], v, default, all: true).Pcm); pcm.AddRange(new short[VoiceSynth.Hz * (1 + (k + j) % 4) / 2]); }
			Wav($"{root}/crowd/{(v.Hz > 165 ? "she" : "he")}-{k++:00}.wav", pcm.ToArray());
		}
		foreach (var (n, t) in new[] { ("extra", "Extra! Bowery Gazette!"), ("extra2", "Gazette! All about it!") }) Wav($"{root}/crowd/boy-{n}.wav", VoiceSynth.Say(t, VoiceCast.ById("a boy"), new(Loud: 1), all: true, pace: 0.8f).Pcm);
		break;
	}
	case "cast":
	{
		// everybody, on the one line, for the table of who is like whom
		const string line = "“I don’t need a great deal. I only thought, since I was going by, what have you got that is good for the nerves?”";
		foreach (var v in VoiceCast.Everybody) Wav($"{root}/cast/{v.Id.Replace('/', '_')}.wav", VoiceSynth.Say(line, v).Pcm);
		break;
	}
	case "speed":
	{
		var c = Content.Load();
		var texts = c.Scenes.Select(s => s.Text).Where(t => t.Contains('“')).ToList();
		var v = VoiceCast.ById("pell"); VoiceSynth.Say(texts[0], v);
		var sw = Stopwatch.StartNew(); double secs = 0;
		foreach (var t in texts) secs += VoiceSynth.Say(t, v).Seconds;
		Console.WriteLine($"{texts.Count} scenes, {secs:0}s of speech made in {sw.Elapsed.TotalSeconds:0.00}s: {sw.Elapsed.TotalMilliseconds / texts.Count:0.0} ms a scene, {secs / sw.Elapsed.TotalSeconds:0}x faster than life");
		foreach (var g in c.Scenes.GroupBy(x => VoiceCast.Of(x.Who, x.Name ?? c.CastBy[x.Who].Name, x.Cut).Id).OrderByDescending(g => g.Count()).Take(26))
		{
			var said = g.Where(x => x.Text.Contains('“')).ToList(); double l = 0, d = 0, most = 0;
			foreach (var x in said) { var w = VoiceSynth.Say(x.Text, VoiceCast.ById(g.Key), pace: 1.25f); l += x.Text.Length; d += w.Seconds; most = Math.Max(most, w.Seconds); }
			Console.WriteLine($"  {g.Key,-32} {said.Count,3} scenes  {l / d,5:0.0} letters/s at NORMAL (1.25)   longest {most:0.0}s");
		}
		// how much talking there is in a whole game, for each way of playing it
		foreach (var kind in new[] { "kind", "greedy", "honest", "ruthless" })
		{
			double say = 0, tell = 0; var lines = 0; string? last = null; var per = new List<double>();
			void Count(Game g, string text)
			{
				if (text.Length == 0) return;
				var who = VoiceCast.ById("haviland");
				var s = VoiceSynth.Say(g.Fill(text), who); lines++;
				var quiet = text.Contains('“') ? s.Mouth.Count(m => m > 8) / 100.0 : 0;
				say += quiet; tell += s.Seconds; per.Add(s.Seconds);
			}
			Players.Play(kind, "a1", g =>
			{
				if (g.Scene is { } s && s.Id != last) { last = s.Id; Count(g, s.Text); }
				if (g.Reply is { Length: > 0 } r) Count(g, r);
			}, to: 1906);
			per.Sort();
			Console.WriteLine($"{kind,-9} {lines} lines in a game; {tell / 60:0} minutes of being told, of which {say / 60:0} are somebody's voice; half of the lines under {per[per.Count / 2]:0.0}s, nine in ten under {per[per.Count * 9 / 10]:0.0}s");
		}
		break;
	}
	case "regulars":
	{
		// the people one meets most, each with the first thing that they ever say, at the pace of the game: one after another, in one file
		var c = Content.Load(); var g = new Game("lines", "Merriweather"); var pcm = new List<short>();
		foreach (var id in new[] { "k1", "b1", "e1", "p1", "m1", "t1", "h1", "f1", "c1", "s_actress", "s_soldier", "s_voss", "v_weiss1", "v_kehoe1", "v_ship1", "n87_bunce" })
		{
			var x = c.SceneBy[id]; var v = VoiceCast.Of(x.Who, x.Name ?? c.CastBy[x.Who].Name, x.Cut, x.Sex ?? c.CastBy[x.Who].Sex);
			var said = VoiceSynth.Say(g.Fill(x.Text), v, pace: 1.45f, most: 7, told: 1e6f, between: 200);
			Console.WriteLine($"{pcm.Count / (double)VoiceSynth.Hz,6:0.0}s  {x.Name ?? c.CastBy[x.Who].Name}");
			pcm.AddRange(said.Pcm[..Math.Min(said.Pcm.Length, (int)((said.To + 0.2f) * VoiceSynth.Hz))]); pcm.AddRange(new short[VoiceSynth.Hz * 9 / 10]);
		}
		Wav($"{root}/regulars.wav", pcm.ToArray());
		break;
	}
	case "lines":
	{
		// everything that anybody ever says, in both languages, at the pace of the game: that each letter has its time, and how long it all takes
		foreach (var lang in new[] { "en", "zh" })
		{
			Lang.Set(lang);
			var c = Content.Load(); var g = new Game("lines", "Merriweather"); var secs = new List<double>(); var wait = new List<double>(); var bad = 0; var longest = (0.0, ""); var peak = 0;
			var sw = Stopwatch.StartNew(); double pcm = 0;
			void One(string id, SceneDef x, string text)
			{
				if (text.Length == 0) return;
				text = g.Fill(text);
				var v = VoiceCast.Of(x.Who, x.Name ?? c.CastBy[x.Who].Name, x.Cut, x.Sex ?? c.CastBy[x.Who].Sex);
				var s = VoiceSynth.Say(text, v, pace: 1.45f);
				var ok = s.At.Length == text.Length && s.At.Zip(s.At.Skip(1)).All(p => p.Second >= p.First) && (s.At.Length == 0 || s.At[^1] <= s.Seconds + 0.001f) && s.From <= s.To + 0.001f && s.To <= s.Seconds + 0.001f && s.Pcm.Length >= (int)(s.Seconds * VoiceSynth.Hz);
				if (!ok) { bad++; Console.WriteLine($"  {id}: At {s.At.Length} of {text.Length}, ends {s.At.LastOrDefault():0.00} of {s.Seconds:0.00}, {s.From:0.00}-{s.To:0.00}, pcm {s.Pcm.Length / (float)VoiceSynth.Hz:0.00}"); }
				if (s.Syllables > 0) { secs.Add(s.Seconds); wait.Add(s.From); }
				if (s.Seconds > longest.Item1) longest = (s.Seconds, id);
				foreach (var y in s.Pcm) peak = Math.Max(peak, Math.Abs((int)y));
				pcm += s.Seconds;
			}
			foreach (var x in c.Scenes)
			{
				One(x.Id, x, x.Text);
				One(x.Id + ".sell", x, x.SellReply);
				foreach (var o in x.Choices) One(x.Id + "." + o.Id, x, o.Reply);
			}
			secs.Sort(); wait.Sort();
			Console.WriteLine($"{lang}: {secs.Count} spoken lines, {bad} wrong; half under {secs[secs.Count / 2]:0.0}s, nine in ten under {secs[secs.Count * 9 / 10]:0.0}s, {secs.Count(t => t > 9)} over 9 s, the longest {longest.Item1:0.0}s ({longest.Item2}); nobody opens their mouth for {wait[wait.Count / 2]:0.00}s (half), {wait[wait.Count * 95 / 100]:0.0}s (95 in 100); peak {peak / 32768f:0.00}; {sw.Elapsed.TotalMilliseconds / secs.Count:0} ms a line");
		}
		break;
	}
}
