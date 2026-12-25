using System;
using System.Collections.Generic;

namespace Panacea.UI;

/// <summary>Everybody's voice: the cast by who they are, a stranger by name, and failing that by picture.</summary>
public static class VoiceCast
{
	private static VoiceDef V(string id, float hz, float tract, float rate, float range, Air air, float breath = 0.15f, float rough = 0.1f, float nasal = 0.1f, float bright = 0, float clear = 0.6f, float slur = 0.15f, float swing = 0.5f, float rests = 1, float tremor = 0, float level = 0) =>
		new(id) { Hz = hz, Tract = tract, Rate = rate, Range = range, Air = air, Breath = breath, Rough = rough, Nasal = nasal, Bright = bright, Clear = clear, Slur = slur, Swing = swing, Rests = rests, Tremor = tremor, Level = level };

	private static readonly Dictionary<string, VoiceDef> All = Table();

	private static Dictionary<string, VoiceDef> Table()
	{
		var d = new Dictionary<string, VoiceDef>(StringComparer.Ordinal);
		void Add(VoiceDef v, params string[] also) { d[v.Id] = v; foreach (var a in also) d[a] = v; }

		// ---------- the cast, by id; "id/picture" where they've grown old, or grown up ----------
		Add(V("kraus", 81, 0.88f, 5.6f, 2.6f, Air.Clipped, breath: 0.2f, rough: 0.38f, bright: 0.1f, clear: 0.8f, swing: 0.2f, slur: 0.1f));
		Add(V("kraus/wc_kraus_old", 88, 0.88f, 4.9f, 2.4f, Air.Clipped, breath: 0.35f, rough: 0.5f, clear: 0.7f, swing: 0.2f, tremor: 0.3f, rests: 1.3f));
		Add(V("bradford", 204, 1.13f, 5.5f, 3.2f, Air.Timid, breath: 0.42f, bright: -0.3f, tremor: 0.35f, rests: 1.25f, clear: 0.65f));
		Add(V("ellsworth", 226, 1.17f, 8.0f, 4.0f, Air.Plain, breath: 0.25f, nasal: 0.25f, swing: 0.6f, rests: 0.8f));
		Add(V("thomas", 136, 1.03f, 7.2f, 3.8f, Air.Timid, clear: 0.75f));
		Add(V("infant", 410, 1.72f, 5.0f, 4.0f, Air.Plain, breath: 0.12f, bright: -0.1f, level: -4));
		Add(V("marino", 236, 1.18f, 7.0f, 4.8f, Air.Song, breath: 0.5f, swing: 0.12f, bright: -0.2f, level: -1.5f));
		Add(V("marino/wc_filomena_grown", 203, 1.13f, 6.6f, 5.2f, Air.Song, breath: 0.08f, swing: 0.15f, bright: 0.45f, level: 1.5f));
		Add(V("lucia", 282, 1.27f, 7.7f, 4.6f, Air.Song, breath: 0.1f, swing: 0.2f, bright: 0.35f, clear: 0.9f, rests: 0.8f));
		Add(V("lucia/wc_lucia_grown", 212, 1.16f, 6.9f, 3.6f, Air.Song, breath: 0.08f, swing: 0.3f, bright: 0.3f, clear: 0.95f));
		Add(V("pell", 140, 1.02f, 8.4f, 4.4f, Air.Plain, breath: 0.12f, nasal: 0.45f, bright: 0.4f, clear: 0.7f, rests: 0.75f));
		Add(V("pell/wc_pell_old", 124, 1.00f, 7.2f, 4.0f, Air.Plain, breath: 0.18f, rough: 0.2f, nasal: 0.45f, bright: 0.25f, clear: 0.8f));
		Add(V("tuttle", 107, 1.03f, 4.7f, 2.4f, Air.Grand, breath: 0.4f, rough: 0.05f, bright: -0.45f, clear: 0.9f, rests: 1.35f, level: -1));
		Add(V("tuttle/old", 118, 1.03f, 4.1f, 2.2f, Air.Grand, breath: 0.6f, rough: 0.2f, bright: -0.5f, clear: 0.8f, rests: 1.9f, tremor: 0.5f, level: -2));
		Add(V("haviland", 189, 1.13f, 6.9f, 3.8f, Air.Plain, breath: 0.05f, rough: 0.02f, bright: 0.5f, clear: 1f));
		Add(V("hesselbach", 99, 0.94f, 5.1f, 3.0f, Air.Drawl, rough: 0.28f, nasal: 0.5f, bright: -0.1f, clear: 0.35f, slur: 0.45f, rests: 1.2f));
		Add(V("feeney", 129, 0.99f, 7.4f, 5.6f, Air.Lilt, breath: 0.12f, rough: 0.12f, bright: 0.25f));
		Add(V("feeney/wc_feeney_sour", 120, 0.99f, 6.4f, 3.2f, Air.Lilt, rough: 0.25f, bright: 0.2f));
		Add(V("weiss", 113, 0.98f, 6.1f, 5.8f, Air.Song, nasal: 0.35f, rough: 0.18f, swing: 0.45f));
		Add(V("kehoe", 95, 0.94f, 6.5f, 4.0f, Air.Lilt, breath: 0.3f, rough: 0.5f, bright: -0.2f, level: -1));
		Add(V("strang", 118, 0.96f, 4.9f, 3.0f, Air.Grand, nasal: 0.6f, bright: 0.1f, clear: 0.95f, rests: 1.3f));
		Add(V("grady", 176, 1.07f, 5.5f, 3.0f, Air.Lilt, breath: 0.35f, rough: 0.45f, bright: -0.2f, slur: 0.3f));
		Add(V("vance", 143, 1.04f, 5.9f, 4.6f, Air.Grand, breath: 0.2f, nasal: 0.35f, clear: 1f, bright: 0.1f));
		Add(V("brandt", 107, 0.92f, 6.7f, 2.2f, Air.Clipped, breath: 0.08f, rough: 0.04f, clear: 0.9f, swing: 0.15f, bright: 0.5f, level: 1));
		Add(V("proprietor", 112, 0.98f, 6.6f, 4.0f, Air.Selling, breath: 0.32f, bright: -0.15f, clear: 0.85f));

		// ---------- strangers, by name ----------
		Add(V("Mrs. Alonzo Peck", 214, 1.11f, 5.7f, 4.2f, Air.Grand, nasal: 0.3f, clear: 0.95f, bright: 0.35f));
		Add(V("The Rev. Lucius Orme", 103, 1.00f, 5.4f, 4.5f, Air.Grand, breath: 0.3f, tremor: 0.3f, clear: 0.9f));
		Add(V("Mr. Percival Stagg", 148, 1.04f, 7.6f, 3.6f, Air.Timid, nasal: 0.3f));
		Add(V("Officer Dolan", 97, 0.92f, 5.1f, 3.2f, Air.Lilt, rough: 0.2f, clear: 0.7f, rests: 1.2f), "A policeman");
		Add(V("A woman with a bottle", 188, 1.12f, 4.8f, 0.9f, Air.Plain, breath: 0.45f, bright: -0.4f, rests: 1.6f, level: -2));
		Add(V("Miss Dora Lutz", 242, 1.18f, 8.4f, 3.0f, Air.Timid, breath: 0.55f, rests: 0.7f, level: -2));
		Add(V("Mr. Elias Crumb, Wagons", 122, 0.98f, 8.2f, 6.0f, Air.Selling, rough: 0.3f, bright: 0.5f, level: 1));
		Add(V("Mr. Otto Blum, Gold Leaf", 119, 1.00f, 5.0f, 4.6f, Air.Song, nasal: 0.3f, breath: 0.3f, swing: 0.4f, rests: 1.3f));
		Add(V("Mrs. Bridget Rourke", 194, 1.10f, 7.2f, 4.6f, Air.Lilt, rough: 0.35f, bright: 0.2f));
		Add(V("Mr. J. Sprague, Labels & Glass", 152, 1.04f, 7.8f, 5.0f, Air.Selling, bright: 0.3f, clear: 0.8f));
		Add(V("Sergeant Teel, late 69th", 104, 0.97f, 4.9f, 1.7f, Air.Clipped, rough: 0.5f, breath: 0.25f, clear: 0.85f, rests: 1.3f));
		Add(V("Miss Lily Devine, of the Variety", 218, 1.15f, 6.0f, 7.0f, Air.Grand, breath: 0.35f, bright: 0.2f, clear: 0.8f));
		Add(V("Dr. Samuel Abbott", 133, 1.02f, 6.0f, 3.2f, Air.Timid, clear: 0.95f, breath: 0.2f));
		Add(V("Mrs. Ellsworth’s sister", 233, 1.16f, 7.0f, 4.6f, Air.Plain, nasal: 0.35f, bright: 0.45f, level: 1));
		Add(V("Mrs. Gantz, Rooms", 183, 1.09f, 8.6f, 5.0f, Air.Plain, breath: 0.55f, rough: 0.35f, rests: 0.6f));
		Add(V("Mr. Voss, Funerals Furnished", 92, 1.00f, 4.3f, 1.7f, Air.Drawl, breath: 0.8f, rough: 0, bright: -0.6f, clear: 0.55f, slur: 0.35f, rests: 1.3f, level: -3));
		Add(V("A man in his socks", 105, 0.95f, 5.6f, 3.4f, Air.Lilt, rough: 0.45f, slur: 0.45f, clear: 0.4f));
		Add(V("Mr. Harkness, Fulton Ice Company", 111, 0.96f, 5.6f, 2.0f, Air.Clipped, bright: 0.35f, clear: 0.95f));
		Add(V("Lucia Marino, 13", 282, 1.27f, 7.7f, 4.6f, Air.Song, breath: 0.1f, swing: 0.2f, bright: 0.35f, clear: 0.9f, rests: 0.8f));
		Add(V("Miss Filomena Marino", 236, 1.18f, 7.0f, 4.8f, Air.Song, breath: 0.5f, swing: 0.12f, bright: -0.2f, level: -1.5f));
		Add(V("Mrs. Teresa Ricci, of the court", 199, 1.11f, 7.2f, 5.6f, Air.Song, rough: 0.25f, swing: 0.15f, bright: 0.3f));
		Add(V("The new young man", 151, 1.05f, 7.8f, 4.6f, Air.Timid, nasal: 0.2f, bright: 0.2f), "The new Mr. Pell");
		Add(V("The other Mr. Pell", 142, 1.03f, 7.4f, 4.6f, Air.Plain, bright: 0.2f));
		Add(V("Mrs. Anna Kraus", 184, 1.09f, 5.8f, 2.6f, Air.Clipped, breath: 0.2f, clear: 0.8f, swing: 0.2f));
		Add(V("The postman", 135, 0.99f, 6.8f, 4.0f, Air.Plain, breath: 0.45f, rests: 1.1f));
		Add(V("The foreman", 100, 0.93f, 6.0f, 3.2f, Air.Clipped, rough: 0.7f, bright: 0.5f, level: 2));
		Add(V("The girls, at the back", 238, 1.18f, 7.8f, 4.0f, Air.Plain, breath: 0.25f, nasal: 0.2f), "A shopgirl", "A girl with a list");
		Add(V("A car driver", 121, 0.98f, 7.0f, 3.6f, Air.Plain, rough: 0.4f, bright: 0.2f));
		Add(V("A wife", 206, 1.13f, 7.4f, 4.4f, Air.Lilt, bright: 0.4f, rough: 0.2f));
		Add(V("A man off the boat", 115, 0.99f, 4.2f, 3.0f, Air.Song, clear: 0.9f, swing: 0.1f, rests: 1.4f));
		Add(V("A housemaid", 228, 1.16f, 6.4f, 3.6f, Air.Lilt, breath: 0.4f, level: -1));
		Add(V("A gentleman from Brooklyn", 127, 1.00f, 5.8f, 3.4f, Air.Grand, breath: 0.45f, clear: 0.9f));
		Add(V("An Alderman", 102, 0.92f, 5.2f, 4.0f, Air.Drawl, nasal: 0.3f, rough: 0.25f, slur: 0.3f));
		Add(V("A cigar maker", 109, 0.97f, 6.2f, 4.2f, Air.Clipped, rough: 0.35f, bright: 0.3f, level: 1));
		Add(V("A picture agent", 146, 1.02f, 6.6f, 4.0f, Air.Selling, breath: 0.4f));
		Add(V("A man with a tray", 137, 1.00f, 8.0f, 4.8f, Air.Selling, nasal: 0.5f, bright: 0.4f));
		Add(V("A lady in oilskins", 198, 1.13f, 6.6f, 5.0f, Air.Grand, clear: 1, bright: 0.55f, level: 1));
		Add(V("A schoolmistress", 201, 1.14f, 5.6f, 3.2f, Air.Plain, clear: 1, bright: 0.3f, rests: 1.2f));
		Add(V("A traveler in chemicals", 129, 1.01f, 6.4f, 1.6f, Air.Clipped, breath: 0.08f, rough: 0, clear: 1, bright: 0.1f), "The traveler in chemicals");
		Add(V("An undertaker", 108, 1.01f, 6.0f, 4.4f, Air.Drawl, breath: 0.3f));
		Add(V("A gentleman from Philadelphia", 114, 0.98f, 5.6f, 2.2f, Air.Grand, breath: 0.1f, rough: 0, clear: 0.95f, bright: -0.1f));
		Add(V("Mr. Lysander Bunce", 141, 0.98f, 8.9f, 6.2f, Air.Selling, bright: 0.55f, clear: 0.7f, rests: 0.6f, level: 1));
		Add(V("A man from Corry", 111, 0.96f, 4.3f, 2.4f, Air.Drawl, nasal: 0.25f, rests: 1.5f));
		Add(V("A lady from Utica", 223, 1.12f, 6.6f, 6.0f, Air.Selling, nasal: 0.45f, bright: 0.5f, level: 1));
		Add(V("Mr. Cope", 104, 0.98f, 5.6f, 0.6f, Air.Clipped, rough: 0.15f, nasal: 0.3f, clear: 0.8f, swing: 0.1f));
		Add(V("A gentleman from the Post Office", 130, 1.02f, 5.4f, 3.0f, Air.Grand, nasal: 0.25f, clear: 1, breath: 0.2f));
		Add(V("Somebody in two shawls", 192, 1.10f, 5.4f, 3.4f, Air.Plain, breath: 0.55f, tremor: 0.6f, rests: 1.3f));
		Add(V("A man who does barns", 119, 0.97f, 6.2f, 5.0f, Air.Drawl, bright: 0.3f, level: 1));
		Add(V("A clerk", 216, 1.14f, 6.2f, 2.0f, Air.Plain, breath: 0.35f, level: -1));
		Add(V("A man from a magazine", 134, 1.01f, 7.2f, 2.8f, Air.Plain, clear: 0.9f, bright: 0.1f));
		Add(V("The carpenter’s son", 123, 0.97f, 5.8f, 3.2f, Air.Drawl, rough: 0.15f));
		Add(V("A young man with a badge", 137, 1.02f, 6.3f, 3.0f, Air.Timid, clear: 0.9f));
		Add(V("A man with a clock", 125, 0.99f, 6.2f, 4.2f, Air.Plain));
		Add(V("A mail clerk", 131, 1.00f, 6.6f, 1.8f, Air.Clipped, clear: 1, swing: 0.15f));
		Add(V("A landlady", 181, 1.08f, 5.2f, 3.0f, Air.Drawl, breath: 0.3f, rough: 0.2f, nasal: 0.3f));
		Add(V("A Miss Feeney", 224, 1.16f, 7.2f, 5.4f, Air.Lilt, bright: 0.2f));
		Add(V("A druggist", 122, 1.00f, 6.0f, 2.4f, Air.Plain, clear: 0.9f));
		Add(V("A lady, out of the wet", 189, 1.11f, 5.6f, 3.4f, Air.Plain, breath: 0.35f, tremor: 0.15f));
		Add(V("Mrs. Berta Holm", 193, 1.06f, 5.4f, 5.0f, Air.Song, breath: 0.05f, bright: 0.7f, clear: 1, swing: 0.25f, level: 3));
		Add(V("Somebody new", 217, 1.15f, 7.4f, 3.8f, Air.Plain, clear: 0.8f));

		// ---------- and by picture, for whoever isn't on the list yet ----------
		Add(V("he", 122, 0.99f, 6.4f, 3.6f, Air.Plain), "wc_clerk", "wc_clerk_b", "wc_carpenter", "wc_postman", "wc_magazine", "wc_mailclerk");
		Add(V("he, large", 98, 0.93f, 5.6f, 3.0f, Air.Plain, rough: 0.35f), "wc_longshoreman", "wc_longshoreman_b", "wc_longshoreman_c", "wc_foreman", "wc_driver");
		Add(V("he, old", 108, 1.00f, 5.2f, 3.4f, Air.Plain, breath: 0.3f, rough: 0.2f, tremor: 0.2f), "wc_oldman", "wc_oldman_b", "wc_oldman_c", "wc_sergeant");
		Add(V("he, young", 146, 1.03f, 7.4f, 4.0f, Air.Plain), "wc_clerk_c", "wc_newcomer");
		Add(V("he, with money", 124, 1.00f, 5.6f, 3.4f, Air.Grand, nasal: 0.3f), "wc_topper", "wc_floorwalker", "wc_philadelphia", "wc_gloves");
		Add(V("a boy", 292, 1.33f, 7.4f, 4.4f, Air.Plain, breath: 0.12f, clear: 0.6f, bright: 0.2f), "wc_boy", "The boy", "A boy", "The boy with the tray", "A boy with a basin", "The boy with the paper knife");
		Add(V("she", 212, 1.15f, 6.8f, 3.8f, Air.Plain), "wc_seamstress", "wc_seamstress_b", "wc_seamstress_c", "wc_shopgirl", "wc_mother", "wc_mother_b", "wc_mother_c", "wc_ricci", "wc_reader");
		Add(V("she, old", 190, 1.10f, 5.6f, 3.2f, Air.Plain, breath: 0.35f, tremor: 0.25f), "wc_widow", "wc_widow_b", "wc_widow_c");
		Add(V("she, with money", 210, 1.12f, 5.8f, 4.2f, Air.Grand, clear: 0.9f), "wc_lady", "wc_lady_b", "wc_lady_c", "wc_oilskins");
		return d;
	}

	/// <summary>Whose voice it is: who they are and how old, then what they're called, then how they look.</summary>
	public static VoiceDef Of(string who, string? name, string? cut, string? sex = null)
	{
		if (who != "stranger" && who.Length > 0)
		{
			if (cut != null && All.TryGetValue(who + "/" + cut, out var a)) return a;
			// (the foreman and the girls stand where Mr. Strang and Mr. Vance would)
			if (name != null && All.TryGetValue(name, out var n)) return n;
			if (All.TryGetValue(who, out var b)) return b;
		}
		if (name != null && All.TryGetValue(name, out var c)) return c;
		if (cut != null && All.TryGetValue(cut, out var e)) return e;
		return All[sex == "she" ? "she" : "he"];
	}

	public static IEnumerable<VoiceDef> Everybody => new HashSet<VoiceDef>(All.Values);
	public static VoiceDef ById(string id) => All[id];
	public static bool Knows(string id) => All.ContainsKey(id);
}
