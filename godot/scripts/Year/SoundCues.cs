using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// What is heard when: how each person comes in, what each scene's line of description would sound like, who is talking when it
/// isn't the one on the page, how somebody's voice has changed, and which place and piece of music belong to where the game has
/// got to. It reads the game, and never changes it.
/// </summary>
public static class SoundCues
{
	/// <summary>
	/// A scene's own sounds, by its id: "seconds what [dB]". Up to .85 is on their way from the door to the counter, however long that
	/// takes them; after it, it's from when they've got there. "who:cough" is a noise in somebody's voice, "me:" being whoever has
	/// come in; "sting:tuttle" is a phrase of music. (How they walk, and whether the bell goes, is in staging.json.)
	/// </summary>
	private const string Scenes = """
		k1: .2 me:coughs
		k1b: .2 me:cough -4
		k_bad: .8 coins -4
		k_off: .7 bottle_down 5
		k2s: .1 me:coughs -3
		k2w: .8 cloth; 1.1 cloth -3
		k4: 1.0 chair; 1.5 me:cough -3
		k5: 1.2 steps_boots; 1.6 steps_boots; 2.0 steps_boots; 2.4 steps_boots
		k6: .8 slip; 1.1 string
		k_same2: .0 shutter -6; .9 me:cough -5
		k_same3: .8 coin; 1.2 coin; 1.7 coin; 2.1 coin
		k_same5: .8 coin; 1.0 stove_door -6
		k86_sick: .9 me:coughs
		k86_hand: .1 chair -3
		k86_hand0: .1 chair -3
		k86_hand2: .1 chair -3
		k87_ice: .9 sack; 1.5 sack -6
		k87_sick: .1 postmark -10; .5 me:cough -6
		k87_machine: .5 me:hm
		y88_kraus: .2 steps_snow; .6 steps_snow; 1.0 steps_snow; 1.4 me:coughs -6
		z05_kraus: .9 me:cough -3
		z05_kraus2: .5 slip -4
		b1: .9 cloth
		b1b: .1 chair
		b2w: .8 bottle_down
		b3: .2 bolt -4
		b4: .6 door_shut; 1.1 paper_fold
		b5: .8 clock_strike -6
		b_end: .9 bottles_run -6
		b_fee: .9 slip
		b_none: 1.0 stick -6
		b_clock: .7 clock_wind
		b_room: .8 token -4
		b_same: .8 bottle_clink
		b86_step: .4 bottles_run -8
		b86_clock: .8 clock_wind; 1.6 clock_strike -8
		z06_clock: .8 clock_wind; 1.7 clock_strike -4
		z06_clock2: .8 clock_wind; 1.7 clock_strike -4
		z06_bradford: .9 chair
		e1: .7 baby:fuss
		e_warn: 1.2 cloth
		e_warn3: .2 knock -8
		e_mild: .8 baby:coo
		e_summer: 1.0 me:sigh; .9 baby:fuss -6
		e_shoes: 1.0 steps_boy; 1.5 steps_boy; 2.2 baby:coo
		e_word: .8 baby:coo
		e_saw: .8 slip -4
		e86_five: .2 steps_boy; .5 steps_boy; .8 steps_boy; 1.2 chair -2; 1.4 scale_pan -4
		e86_girl: .0 baby:wail -5; 1.8 baby:fuss -3
		e86_yours: .9 bottle_down -4
		e87_late: .5 slip; .8 unfold -4
		e87_late2: .5 slip; .8 unfold -4
		y88_ells: .2 steps_snow; .6 steps_snow; 1.0 bottles_run -10
		s_sister: .0 baby:wail -3; 1.9 baby:wail -6
		m1: 1.0 me:coughs -4; 2.9 cloth
		m2w: .9 me:cough -3
		m_clip: .8 slip; 1.1 cloth -4
		m86_back: 1.0 me:coughs -6
		z04_marino: .9 crate; 1.4 crate -2
		p1: .9 pencil_tick
		p3: .8 slip
		p4: .9 book_shut
		p_read: .7 page_turn
		p_same5: .9 slip
		p86_liar: .9 slip; 1.2 string
		p86_bribed: .9 coin -6
		p87_rack2: .7 pencil_tick; 1.3 pencil_tick -4
		statement: .4 unfold; .9 pencil
		z08_pell2: .9 book_shut
		t1: .0 sting:tuttle; 1.0 me:hm
		t2: .0 sting:tuttle; 1.0 chair 2; 1.6 chair -4
		t3: .0 sting:tuttle; .9 me:hm
		t4: .0 sting:tuttle; 1.0 book_open
		t5: .0 sting:tuttle_paid
		t86_owns: .0 knock
		t86_free: .0 sting:tuttle_paid; 1.1 chair 2
		z12_tuttle: .6 chair 2; 1.0 token
		h1: .8 cloth; 1.1 pen
		h4: .8 slip
		h5: .9 bottle_down
		h6: .8 slip
		h86_open: .4 steps_snow; .8 steps_snow
		h86_butter: .8 unfold
		z02_haviland: .9 book_shut
		c1: .9 crate -8; 1.4 chair
		c2: .7 chair; 1.1 bottles_run -10
		c86_first: .9 book_shut -4
		c86_last: .3 paper_fold
		f1: .6 me:hm
		f1b: .2 me:laugh -4
		f3: .8 slip 4
		f86_better: .8 match
		f87_weight: .6 unfold -4; 1.0 unfold -4
		s_captain: .5 bottles_run 2; 1.9 me:cough -2
		s_rev: 1.0 slip; 1.4 slip; 1.8 slip
		s_empty: 1.0 bottle_down
		s_strong: 1.0 coin -6; 1.3 me:sniff -4
		s_wagon: .0 hooves; 1.0 snort 3
		s_sign: .5 hooves -6
		s_wife: 1.0 banknote; 1.2 coin -6
		s_labels: .9 crate -6; 1.3 coins -4
		s_soldier: .9 token -6
		s_actress: .9 cloth; 1.2 me:laugh -6
		s_lodger: .7 me:sigh; 1.4 stick
		s_voss: .5 slip -8
		s_monday: 1.0 coins -6
		a_letters: .8 slip; 1.1 slip; 1.4 slip; 1.7 slip
		c_coal: .9 coins -8
		w86_open: .9 cloth
		d86_kehoe: .8 me:cough -8
		d86_grady: .9 baby:coo -10
		d86_ship: .9 chair
		x_driver: .8 steps_boots; 1.0 steps_boots; 1.2 steps_boots
		x_pledge: .9 me:sniff
		x_girl: .9 chair; 1.1 me:sigh
		x_maid: .9 rattle
		x_tray: .9 stick; 1.3 bottles_run -8
		s86_alderman: .9 book_shut -4; 1.4 banknote
		s86_eight: .9 cloth
		s86_bride: .5 door_shut; 1.0 book_open
		s86_like: .9 bottles_run
		s86_boat: .9 cloth
		s86_school: .8 slip; 1.1 chalk -4
		s86_coal: .9 bottle_down; 1.3 powder 2
		s86_debt: .9 me:laugh -8
		n87_bunce: .1 door_shut 2; 1.0 slip
		b87_mother: .8 chair
		b87_mother2: .8 slip
		n87_rack: .4 pigeonhole; .8 pigeonhole; 1.2 pigeonhole
		l87_rack: .4 pen; 1.2 pigeonhole
		n87_cope1: .9 scale_pan
		n87_cope2: .9 scale_pan; 1.4 token
		n87_jar2: .8 bottle_down
		n87_stamps: .9 bottle_down -4; 1.2 slip
		n87_god: .9 slip; 1.3 string -4
		n87_postman: .0 hooves -4; .9 snort -6; 1.2 sack
		t87_wrote: .9 slip -6
		l87_count: .3 page_turn; .8 pencil
		y88_other: .2 steps_snow; .7 steps_snow; 1.2 me:sigh
		y90_barn: .9 token -2; 1.3 brush
		y93_small: .3 coins -6
		y93_buttons: .3 coins -6
		y98_red: .5 stick; .9 stick; 1.3 stick
		y04_bought: .9 paper_lands -4; 1.5 string -4
		z00_counter: .3 token 4; .9 token 2; 1.4 cloth
		z09_voss: .9 slip
		z10_pett: 1.0 token; 1.4 slip
		z11_feeney: .9 string; 1.4 token -6
		zz_sell: .3 cork_in -6; .9 cork_in -8; 1.5 door_bell -8
		zz_shut: .8 cloth
		zz_holm: 1.0 crate -2; 1.4 token
		zz_reader: 1.0 coins -6; 3.4 music:stop
		""";

	/// <summary>Who says which quotation, when it isn't whoever is on the page: scene, or scene/choice, then number:voice.</summary>
	private const string Speakers = """
		statement/asked: 0:proprietor
		statement/next: 0:proprietor
		b86_step/go: 0:bradford 1:bradford
		b87_mother/yes: 0:Mr. Lysander Bunce;1:Mr. Lysander Bunce
		e_word/wait: 0:infant
		v_cars1: 0:The foreman;1:The foreman
		v_cars3: 0:The foreman;1:The foreman
		v_store1/ribbon: 0:lucia;1:lucia
		v_store2: 0:The girls, at the back
		v_store5: 2:proprietor;3:lucia
		v_store5/go: 0:lucia
		x_word/find: 0:weiss;1:weiss
		z01_law/mother: 0:ellsworth;1:ellsworth;2:ellsworth
		z05_kraus2: 0:Mrs. Anna Kraus;1:Mrs. Anna Kraus;2:Mrs. Anna Kraus;3:Mrs. Anna Kraus
		z06_bradford2/good: 0:he, old
		v_store3/go: 0:she
		""";

	private static readonly Dictionary<string, string[]> Of = Scenes.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToDictionary(l => l[..l.IndexOf(':')], l => l[(l.IndexOf(':') + 1)..].Split(';', StringSplitOptions.TrimEntries));
	private static readonly Dictionary<string, Dictionary<int, string>> By = Speakers.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToDictionary(l => l[..l.IndexOf(':')], l => System.Text.RegularExpressions.Regex.Matches(l[(l.IndexOf(':') + 1)..], @"(\d+):([^;]*?)(?=;|\s+\d+:|$)").ToDictionary(m => int.Parse(m.Groups[1].Value), m => m.Groups[2].Value.Trim()));

	public static VoiceDef Voice(Game g, SceneDef s) => VoiceCast.Of(s.Who, s.Name ?? g.C.CastBy[s.Who].Name, s.Cut ?? (g.Year >= 1906 && s.Who == "tuttle" ? "old" : null), s.Sex ?? g.C.CastBy[s.Who].Sex);

	public static Func<int, VoiceDef?>? Others(SceneDef s, string? choice = null) => By.TryGetValue(choice == null ? s.Id : s.Id + "/" + choice, out var who) ? q => who.TryGetValue(q, out var v) ? VoiceCast.ById(v) : null : null;

	/// <summary>How somebody is, by the sound of them. Nothing here is told to the player in any other way, and none of it is only told here.</summary>
	public static VoiceState State(Game g, SceneDef s)
	{
		switch (s.Id)
		{
			case "s_monday": return new(Drink: 0.35f);
			case "x_driver" or "x_girl": return new(Want: 0.7f);
			case "s_empty": return new(Grief: 0.8f);
			case "s_strong" or "x_maid": return new(Hush: 0.4f);
			case "s_sister": return new(Loud: 0.8f);
			case "s_lodger": return new(Want: 0.4f);
			case "x_pledge": return new(Anger: 0.6f);
			case "e86_girl" or "e86_quiet2" or "v_grady3" or "v_grady3s": return new(Loud: 0.7f);
			case "f3": return new(Anger: 0.5f, Grief: 0.2f);
			case "v_cars1" or "v_store4": return new(Want: 0.6f);
		}
		if (s.Who == "stranger" || !g.S.People.TryGetValue(s.Who, out var p)) return default;
		var harm = Math.Clamp(p.Harm / 3f, 0, 1);
		var habit = Math.Clamp((float)(p.Habit - 3) / 5f, 0, 1);
		// whether last month's is still in them, or it has worn off: there's one place that says
		var body = Body.Of(g, s.Who);
		var dosed = p.LastOpiate > 0 && body.Had;
		var grief = 0f;
		if (s.Who == "ellsworth" && !g.P("thomas").Alive) grief = Math.Clamp(1.1f - 0.05f * (g.S.Month - g.P("thomas").DiedMonth), 0.35f, 1);
		if (s.Id.StartsWith("e_warn", StringComparison.Ordinal) || s.Id == "e_dead1") grief = Math.Max(grief, 0.4f);
		return new(Harm: harm, Want: dosed ? 0.15f * habit : 0.9f * body.Want, Dosed: dosed ? 0.8f * habit : 0, Grief: grief);
	}

	/// <summary>What somebody walks in: for whoever is moving the feet (Sfx.Play, once to a step, where the foot is).</summary>
	public static string Feet(VoiceDef v) => v.Hz > 260 ? "steps_boy" : v.Hz > 165 || v.Breath > 0.7f ? "steps_shoes" : "steps_boots";

	/// <summary>
	/// Puts a scene's own noises in the list of what's to happen, and gives back the second at which they may begin to talk: a cough is
	/// let finish, and everything else goes on underneath. None of it is heard if it's skipped.
	/// </summary>
	/// <param name="door">When they're in the doorway.</param>
	/// <param name="there">When they've got to the counter.</param>
	/// <param name="again">The same person, going on: they're here already, and it all comes sooner.</param>
	/// <param name="coughs">The puppet's part of a cough: when it is, and how long.</param>
	public static float Arrive(Cues c, float door, float there, Game g, SceneDef s, bool again, Action<float, float> coughs)
	{
		var talk = there + 0.05f;
		if (!Of.TryGetValue(s.Id, out var cues)) return talk;
		var me = Voice(g, s);
		var how = State(g, s);
		foreach (var cue in cues)
		{
			var w = cue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			var when = float.Parse(w[0], CultureInfo.InvariantCulture);
			var db = w.Length > 2 ? float.Parse(w[2], CultureInfo.InvariantCulture) : 0;
			var at = again ? there + (when > 0.5f ? when * 0.4f : when) : when <= 0.85f ? door + when / 0.85f * (there - door) : there + when - 0.85f;
			if (!w[1].Contains(':')) { c.Sound(at, w[1], db, at: 420); continue; }
			var (who, what) = (w[1].Split(':')[0], w[1].Split(':')[1]);
			// (a phrase of music isn't played either, if it's been skipped)
			if (who == "sting") { c.At(at, () => { if (c.Playing) Music.Sting(what, db); }); continue; }
			// (the record stops in the middle of a bar, when she turns the bottle round to read it, and that's all there is)
			if (who == "music") { c.At(at, () => Music.Play(null, fade: 0.05f)); continue; }
			if (who == "baby")
			{
				// the thing to notice about him is when he isn't there to be heard
				var baby = s.Who == "ellsworth" && g.S.People.TryGetValue("thomas", out var t) ? !t.Alive || t.Harm >= 2 ? null : t.Harm == 1 ? "coo" : what : what;
				if (baby != null) c.Utter(at, baby, VoiceCast.ById("infant"), default, db - (baby != what ? 6 : 0));
				continue;
			}
			var by = who == "me" ? me : VoiceCast.ById(who);
			c.Utter(at, what, by, how, db);
			var takes = Panacea.UI.Voice.Length(what, by, how);
			if (what is "cough" or "coughs" && who == "me") coughs(at, takes);
			talk = Math.Max(talk, at + takes);
		}
		return Math.Min(talk, there + 3.2f);
	}

	/// <summary>The same, for whoever only wants to know when.</summary>
	public static float Arrive(Cues c, float door, float there, Game g, SceneDef s, bool again, Action<float> coughs) => Arrive(c, door, there, g, s, again, (t, _) => coughs(t));

	/// <summary>
	/// Half an ounce of something into the glass, or out of it. The fuller the glass is, the higher it sounds. The laudanum brings in the
	/// organ, and the coca the banjo; and when there's enough in it to kill an infant there's no music, only the clock.
	/// </summary>
	public static void Pour(string drug, int by, IReadOnlyDictionary<string, int> pours, float at = 640)
	{
		var full = pours.Values.Sum();
		var pitch = 0.86f + 0.36f * full / Drugs.Capacity;
		if (by < 0) Sfx.Play("pour_back", 0, 0.03f, pitch, at);
		else Sfx.Play(drug switch { "syrup" => "pour_syrup", "laudanum" => "pour_drops", "horehound" or "coca" => "herb", "bitter" => "root", "white" => "powder", _ => "pour_spirit" }, 0, 0.03f, pitch, at);
		if (by > 0 && full >= Drugs.Capacity) Sfx.After(0.35f, "glass_full", 0, at);
		Glass(pours);
	}

	/// <summary>What's in the glass, as far as the music is concerned: after anything is poured, or taken out.</summary>
	public static void Glass(IReadOnlyDictionary<string, int> pours)
	{
		float? How(int n) => n == 0 ? null : Math.Min(0, -12 + 4 * (n - 1));
		Music.Bring("opium", How(pours.GetValueOrDefault("laudanum")));
		Music.Bring("coca", How(pours.GetValueOrDefault("coca")));
		Music.Rest(pours.Sum(p => Drugs.Get(p.Key).Opiate * p.Value) >= 3);
	}

	/// <summary>The cornet and the tuba come in on the desk when the promise is a bold one, or it's half the page.</summary>
	public static void Puff(Game g, string? claim, int size) => Music.Bring("puff", size == 2 || claim != null && g.Lines("claim").Any(l => l.Id == claim && l.Bold >= 2) ? 0 : null, 0.4f);

	/// <summary>
	/// The page is there. If there's anybody dead on it, the bell, and there's nothing else to be heard; if it's something of your own
	/// doing that leads it, your name's the better for it, and what you printed was so, a cornet. (The first page of all is let be looked at in peace.)
	/// </summary>
	public static void Page(Game g)
	{
		Sfx.Play("paper_lands");
		if (g.Paper is not { } p) return;
		if (p.Dead.Count > 0) { if (p.Head.Length > 0) Sfx.After(0.9f, "knell"); }
		else if (p.Mine && p.Month > 1 && p.Yours is not ({ Lie: true } or { QuoteLie: true }) && g.S.Changes.Where(c => c.Month == p.Month && c.Stat == Stat.Name).Sum(c => c.Amount) > 0) Sfx.After(1.2f, "pencil_tick", -6, then: () => Music.Sting("good"));
	}

	/// <summary>Something for the shop, or for the sack: the money, and then the thing itself.</summary>
	public static void Bought(string id)
	{
		Sfx.Play("nickels");
		switch (id)
		{
			case "horse": Sfx.After(0.9f, "snort", 0, 900); Sfx.After(1.9f, "hooves", 0, 900); break;
			case "copper" or "copper3": Sfx.After(0.8f, "crate"); Sfx.After(1.4f, "scale_pan", 0, pitch: 0.6f); break;
			case "steam": Sfx.After(0.8f, "match", 0, pitch: 0.5f); Sfx.After(1.6f, "crank", 0, pitch: 0.8f); break;
			case "plate" or "glass": Sfx.After(0.8f, "crate", -3); Sfx.After(1.3f, "glass_full", 0, pitch: 0.75f); break;
			case "cart": Sfx.After(0.8f, "barrow"); break;
			case "hole4" or "hole5" or "hole6" or "boards" or "calendar": Sfx.Run("knock", 2, 0.5f, -2, after: 0.8f); break;
			case "lamp": Sfx.After(0.8f, "match"); break;
			case "scales": Sfx.After(0.8f, "scale_pan"); break;
			case "plates" or "wrappers": Sfx.Run("slug", 3, 0.16f, 0, after: 0.8f); break;
			case "milk": Sfx.After(0.8f, "bottles_run", -4); break;
			default: Sfx.After(0.9f, "pencil"); break;     // somebody's name, in the book
		}
	}

	/// <summary>Which of a piece's own instruments belong to how things stand: called after Music.Play, and after anything on the map is changed.</summary>
	public static void Stems(Game g)
	{
		switch (g.S.Phase)
		{
			// (what's in the glass is the back room's to say, and what's on the form is the desk's: Glass, Puff)
			case Phase.Counter when g.S.Month % 12 == 0:
				// the hymn has its right note in it if nobody has died of the bottle since January, and nothing was printed that wasn't so
				var honest = !g.S.Deaths.Any(d => d.Of == "bottle" && d.Month > g.S.Month - 12) && !g.S.Ads.Any(a => a.Month > g.S.Month - 12 && (a.Lie || a.QuoteLie));
				Music.Bring("right_note", honest ? 0 : null, 0.1f);
				Music.Bring("wrong_note", honest ? null : 0, 0.1f);
				break;
			case Phase.Round:
				foreach (var d in g.S.Doors.Values) Music.Bring(d.Id, d.Remedy != null && !d.Shut ? 0 : null);
				break;
			case Phase.Years:
				Music.Bring("y1888", g.Year < 1894 ? 0 : null, 8);
				Music.Bring("y1894", g.Year is >= 1894 and < 1900 ? 0 : null, 8);
				Music.Bring("y1900", g.Year >= 1900 ? 0 : null, 8);
				break;
		}
	}

	// ---------- the place, and the music ----------

	public static MusicMood Mood(Game g)
	{
		var dead = g.S.Deaths.Count(d => d.Of == "bottle");
		var named = g.S.Deaths.Any(d => d.Person != null && g.S.Month - d.Month <= 1 && g.S.Phase is Phase.Mix or Phase.Counter);
		var shade = g.S.People.Values.Where(p => p.Alive && !p.Gone).Select(p => Math.Clamp((p.Harm - 1) / 2f, 0, 1)).DefaultIfEmpty(0).Max();
		var clear = g.S.Cash - g.S.Debt;
		var fair = shade > 0 || g.S.Talk > 45 ? 0 : Math.Clamp((clear + 2000f) / 12000f, 0, 1);
		return new MusicMood(dead, named, fair, shade);
	}

	/// <summary>
	/// The bed and the piece for a place that isn't one of the rules' own: "title", "opening", "wait" (the press, before the lever), "press", "evening", "slip" (what the month
	/// came to). Null music is none, and is meant.
	/// </summary>
	public static (string? Bed, string? Piece) Place(string where) => where switch
	{
		"title" => ("street_snow", "title"),
		"opening" => ("street_snow", "title"),
		"press" => ("press_room", null),
		"wait" => ("composing", "copy_desk"),
		"slip" => ("composing", "reckoning"),
		"evening" => ("shop_night", "reckoning"),
		"back_room" => ("back_room", "back_room"),
		_ => (null, null),
	};

	/// <summary>The bed and the piece for wherever the game is now. Null music is none, and is meant.</summary>
	public static (string? Bed, string? Piece) Place(Game g)
	{
		var month = g.Year < 1888 ? (g.S.Month - 1) % 12 + 1 : 6;
		var season = month switch { 12 => "december", 1 or 2 => "winter", <= 5 => "spring", <= 8 => "summer", _ => "autumn" };
		// the weather that's outside the window, or that this one has brought in with them
		var sky = ((g.S.Phase is Phase.Counter or Phase.Reader && g.Scene is { } on ? Staging.Of(on.Id).Weather : null) ?? Weather.For(g.Year is 1886 or 1887 ? g.S.Month - 1 : g.S.Month, g.Seed)).Sky;
		var shop = g.Year >= 1906 ? "shop_1906" : sky switch
		{
			Sky.Rain => "shop_rain", Sky.Wind => "shop_wind", Sky.Snow or Sky.Blizzard => "shop_winter",
			_ => month switch { 12 or 1 or 2 => "shop_winter", 6 or 7 or 8 => "shop_summer", _ => "shop_spring" },
		};
		if (g.S.Visiting != null && g.C.SceneBy[g.S.Visiting].Door is { } door)
			return door switch { "weiss" => ("grocery", "round"), "dispensary" => ("dispensary", null), "kehoe" => ("saloon", g.S.Visiting == "v_kehoe2" ? null : "saloon"), "cars" => ("car_barn", null), "grady" => ("grady", null), "store" => ("store", null), "ship" => ("ship", null), _ => (shop, "counter_" + season) };
		return g.S.Phase switch
		{
			Phase.Mix => ("back_room", "back_room"),
			Phase.Counter => (shop, "counter_" + season),
			Phase.Desk => ("composing", "copy_desk"),
			Phase.Paper => ("composing", null),
			Phase.Round => ("map_street", "round"),
			Phase.Post => ("post_night", g.Letter != null ? "lamp" : "post"),
			Phase.Reckoning => ("post_night", "reckoning"),
			Phase.Years => g.S.Visiting?.StartsWith("y88", StringComparison.Ordinal) == true ? ("blizzard", null) : ("post_night", "ledger"),
			Phase.Expose => (null, null),
			Phase.Label => ("shop_1906", "label"),
			Phase.Reader => ("shop_1906", "last"),
			Phase.Closed when g.Year > 1887 => ("shop_night", "names"),
			_ => ("shop_night", "reckoning"),
		};
	}

	// ---------- that all of it is there ----------

	/// <summary>Every piece that Place can ask for.</summary>
	private static readonly string[] Score = { "title", "back_room", "counter_winter", "counter_spring", "counter_summer", "counter_autumn", "counter_december", "copy_desk", "round", "saloon", "post", "lamp", "reckoning", "ledger", "label", "last", "names" };

	/// <summary>
	/// What would be silent that shouldn't be: a sound, a place, a piece, a voice or a character that's asked for by a name that nothing
	/// has. Null if there's nothing. The names in the code are read out of the sources where there are any, which is in the
	/// project and not in a build of it. For YearMain.SelfTest.
	/// </summary>
	public static string? Check()
	{
		var no = new SortedSet<string>(StringComparer.Ordinal);
		var c = Content.Load();
		// the scenes' own noises, and who speaks in them
		var noises = new HashSet<string> { "cough", "coughs", "sigh", "hm", "laugh", "sob", "gasp", "sniff", "snore", "coo", "fuss", "wail" };
		foreach (var (id, cues) in Of)
		{
			if (!c.SceneBy.ContainsKey(id)) no.Add($"scene {id}");
			foreach (var w in cues.Select(x => x.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
				if (w[1] == "music:stop") continue;
				else if (w[1].Split(':') is ["sting", var phrase]) { if (!Music.Has("sting_" + phrase)) no.Add($"music sting_{phrase}"); }
				else if (w[1].Split(':') is [var who, var what]) { if (!noises.Contains(what)) no.Add($"noise {what}"); if (who is not ("me" or "baby") && !VoiceCast.Knows(who)) no.Add($"voice {who}"); }
				else if (!Sfx.Has(w[1])) no.Add($"sound {w[1]}");
		}
		foreach (var (id, who) in By)
		{
			if (!c.SceneBy.TryGetValue(id.Split('/')[0], out var s) || id.Contains('/') && s.Choices.All(o => o.Id != id.Split('/')[1])) no.Add($"scene {id}");
			foreach (var v in who.Values) if (!VoiceCast.Knows(v)) no.Add($"voice {v}");
		}
		// everybody has a voice that's more than "a man" or "a woman"
		foreach (var s in c.Scenes)
			if (VoiceCast.Of(s.Who, s.Name ?? c.CastBy[s.Who].Name, s.Cut, s.Sex ?? c.CastBy[s.Who].Sex).Id is "he" or "she") no.Add($"voice for {s.Name ?? s.Who} ({s.Id})");
		// the places, and the pieces, and every state of them
		foreach (var bed in Sfx.Places) if (!Sfx.Has("bed_" + bed)) no.Add($"place {bed}");
		foreach (var piece in Score) foreach (var f in Music.Files(piece)) if (!Music.Has(f)) no.Add($"music {f}");
		// and whatever the code asks for by name
		foreach (var (name, file) in Asked()) if (name.StartsWith("sting:", StringComparison.Ordinal) ? !Music.Has("sting_" + name[6..]) : !Sfx.Has(name)) no.Add($"sound {name} ({file})");
		// every character that's printed in Chinese can be said
		var was = Lang.Code;
		Lang.Set("zh");
		var mute = new string(Lang.Printed.SelectMany(x => x).Concat("零一二三四五六七八九十百两").Where(ch => ch is >= '\u3400' and <= '\u9fff' && Pinyin.Of(ch) == null).Distinct().ToArray());
		Lang.Set(was);
		if (mute.Length > 0) no.Add($"way of saying {mute} (run tools/sound/make_pinyin.py)");
		return no.Count == 0 ? null : $"{no.Count} things that would be silent: {string.Join(", ", no)}";
	}

	/// <summary>Every sound that the code asks for by name, and where.</summary>
	private static IEnumerable<(string Name, string File)> Asked()
	{
		// which of what's in the brackets is the name
		var calls = new (string Call, int At)[] { ("Sfx.Play(", 0), ("Sfx.After(", 1), ("Sfx.Run(", 0), ("Sfx.Loop(", 0), (".Sound(", 1), ("sound: ", -1), ("Music.Sting(", 0) };
		foreach (var file in Sources("res://scripts"))
		{
			var text = Godot.FileAccess.GetFileAsString(file);
			foreach (var (call, at) in calls)
				for (var i = text.IndexOf(call, StringComparison.Ordinal); i >= 0; i = text.IndexOf(call, i + 1, StringComparison.Ordinal))
					foreach (var name in Names(Argument(text, i + call.Length, Math.Max(0, at))))
						yield return (call == "Music.Sting(" ? "sting:" + name : name, file[(file.LastIndexOf('/') + 1)..]);
		}
	}

	private static IEnumerable<string> Sources(string dir)
	{
		using var d = Godot.DirAccess.Open(dir);
		if (d == null) yield break;
		foreach (var f in d.GetFiles()) if (f.EndsWith(".cs", StringComparison.Ordinal)) yield return dir + "/" + f;
		foreach (var sub in d.GetDirectories()) foreach (var f in Sources(dir + "/" + sub)) yield return f;
	}

	/// <summary>One of the things between a pair of brackets, as it's written.</summary>
	private static string Argument(string text, int from, int which)
	{
		int deep = 0, n = 0, begun = from; var quoted = false;
		for (var i = from; i < text.Length; i++)
		{
			var ch = text[i];
			if (ch == '"') quoted = !quoted;
			if (quoted) continue;
			if (ch is '(' or '{' or '[') deep++;
			else if (ch is ')' or '}' or ']' && --deep < 0) return n == which ? text[begun..i] : "";
			else if (ch is ',' or ';' && deep == 0) { if (n++ == which) return text[begun..i]; begun = i + 1; }
		}
		return "";
	}

	/// <summary>The names in it: what's in quotation marks and could be a file, but not what's only being compared with.</summary>
	private static IEnumerable<string> Names(string argument)
	{
		foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(argument, "(?<before>(==|!=|\\bis|\\bor|\\bnot|\\bcase|Contains\\(|StartsWith\\()\\s*)?\"(?<name>[a-z][a-z0-9_]*)\"(?<after>\\s*(=>|or\\b))?"))
			if (!m.Groups["before"].Success && !m.Groups["after"].Success) yield return m.Groups["name"].Value;
	}
}
