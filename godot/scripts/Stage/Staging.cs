using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Panacea.Slice;

namespace Year1885;

/// <summary>
/// How somebody comes in, and what they do when they have: taken from their own stage lines, scene by scene, in data/staging.json.
/// Whoever isn't in it walks in and stands there. A direction that nobody has built yet is passed over without a word.
/// </summary>
public sealed record Staging(string Enter, string Gait, string? Hold, Weather? Weather, float? Hour, float? Crowd, string? Eyes, float? Life, float Linger, float? StopShort, string? React, bool Bell, string? Cut, IReadOnlyList<string> Cues)
{
	private static readonly Staging Plain = new("", "", null, null, null, null, null, null, 0, null, null, true, null, Array.Empty<string>());
	private static Dictionary<string, Staging>? _all;

	public static Staging Of(string scene) => (_all ??= Read()).GetValueOrDefault(scene, Plain);

	private static Dictionary<string, Staging> Read()
	{
		var all = new Dictionary<string, Staging>();
		if (!FileAccess.FileExists("res://data/staging.json")) return all;
		using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/staging.json"));
		foreach (var s in doc.RootElement.EnumerateObject())
		{
			var v = s.Value;
			string? W(string n) => v.TryGetProperty(n, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
			float? F(string n) => v.TryGetProperty(n, out var e) && e.ValueKind == JsonValueKind.Number ? e.GetSingle() : null;
			all[s.Name] = new Staging(W("enter") ?? "", W("gait") ?? "", W("hold"), W("weather") is { } w ? Year1885.Weather.Of(w) : null, F("hour"), F("crowd"), W("eyes"), F("life"), F("linger") ?? 0, F("stop_short"), W("react"),
				!v.TryGetProperty("bell", out var b) || b.ValueKind != JsonValueKind.False, W("cut"),
				v.TryGetProperty("cues", out var c) && c.ValueKind == JsonValueKind.Array ? c.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : Array.Empty<string>());
		}
		return all;
	}
}

/// <summary>What the bottle has done to somebody, as it's to be seen in them. It's worked out from the books, and it isn't a rule of anything.</summary>
/// <param name="Life">How awake they are: 1 is anybody, 0.3 is hard to wake, and 1.6 is coca.</param>
/// <param name="Lids">How far down their lids are.</param>
/// <param name="Tremor">How much they shake for want of it, in points.</param>
/// <param name="Sway">In degrees: it was mostly spirit.</param>
/// <param name="Walk">How long they take to come up to the counter.</param>
/// <param name="Short">How far off they stop: people who trust you come closer.</param>
/// <param name="Coughs">Whether they've a cough, and it hasn't been eased.</param>
/// <param name="Had">Whether last month's bottle is still in them. This is the only place that it's asked.</param>
/// <param name="Want">How badly they want for it, from 0 to 1, if it isn't.</param>
public sealed record Body(float Life = 1, float Lids = 0, float Tremor = 0, float Sway = 0, float Walk = 0.75f, float Short = 0, bool Coughs = false, bool Had = false, float Want = 0)
{
	public static readonly Body Well = new();

	/// <summary>One of the people who last, as the shop has left them. A stranger's as you find him.</summary>
	public static Body Of(Game g, string who)
	{
		if (who == "stranger" || !g.S.People.TryGetValue(who, out var p)) return Well;
		var c = g.C.CastBy[who];
		var harm = Math.Clamp(p.Harm, 0, 3);
		var life = harm switch { 0 => 1f, 1 => 0.75f, 2 => 0.5f, _ => 0.3f };
		var lids = harm switch { 0 => 0f, 1 => 0.25f, 2 => 0.5f, _ => 0.7f };
		var walk = harm switch { 0 => 0.75f, 1 => 0.85f, 2 => 1.05f, _ => 1.4f };
		var step = g.Year == 1885 ? 1 : g.Year == 1886 ? 2 : 3;
		var had = p.LastSold >= g.S.Month - step && p.LastRemedy != null;
		var last = p.LastRemedy == null ? null : g.Remedy(p.LastRemedy);
		var tremor = p.Habit >= 3 && !had ? 1.4f : 0;
		var sway = 0f;
		if (had && harm < 2 && last?.Has("coca") == true) { life = 1.6f; lids = 0; walk *= 0.75f; }
		else if (had && last?.Pours.GetValueOrDefault("spirit") >= 8) sway = 1.2f;
		var eased = had && last != null && last.Sum(d => d.Cough) >= 3;
		var coughs = c.Complaint is "cough" or "consumption" && !eased && !g.S.Flags.Contains(who + "_clean");
		// (nobody's in a hurry to come near somebody they don't trust)
		return new Body(life, lids, tremor, sway, walk, Math.Clamp(6 - p.Trust, 0, 6) / 6f * 70, coughs, had, had ? 0 : Math.Clamp((float)(p.Habit - 3) / 5f, 0, 1));
	}

	/// <summary>How they take it, where the scene doesn't say.</summary>
	public static Mood Feels(Game g, string who, string choice, int trustWas, int cash)
	{
		var p = g.S.People.GetValueOrDefault(who == "stranger" ? "" : g.BodyOf(who));
		var own = g.S.People.GetValueOrDefault(who);
		if (choice.StartsWith("sell:", StringComparison.Ordinal))
		{
			var r = g.Remedy(choice[5..]);
			if (r == null) return Mood.None;
			return p is { Habit: >= 3 } ? Mood.Thanks : r.Narcotic || r.Has("spirit") ? Mood.Glad : Mood.None;
		}
		var trust = own?.Trust ?? trustWas;
		if (cash < 0) return Mood.Thanks;
		if (trust > trustWas) return Mood.Thanks;
		if (trust < trustWas) return trust >= 3 ? Mood.Sad : Mood.Angry;
		return Mood.None;
	}
}
