using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Panacea.UI;

/// <summary>How things stand, as far as the music is concerned. All of it is read off the game; none of it is kept.</summary>
/// <param name="Dead">Everybody that the shop has buried: it's what the piano goes out of tune by.</param>
/// <param name="Mourning">Somebody with a name died last month: there's an accompaniment, and nobody plays the tune.</param>
/// <param name="Fair">0 to 1: how well it's going. Brings in the fiddle.</param>
/// <param name="Shade">0 to 1: somebody is on their last warning. Brings in the organ.</param>
public readonly record struct MusicMood(int Dead = 0, bool Mourning = false, float Fair = 0, float Shade = 0)
{
	/// <summary>0 in tune; 1 a year out; 2 nobody is going to send for the man now (and where there's no third state of it, the second).</summary>
	public int Piano => Dead >= 8 ? 2 : Dead >= 1 ? 1 : 0;
}

/// <summary>
/// The score. A piece is several stems, all of one length, going round together; what is happening decides which of them are heard.
/// </summary>
public partial class Music : Node
{
	private static Music? _i;
	private const float Off = -60;
	/// <summary>Anything shorter is played once, and let rest for so long before it comes round again: under forty seconds a tune nags.</summary>
	private const float Short = 40, Pause = 45;

	/// <summary>
	/// The stems of each piece; one that isn't here is one file and one stem. "+" comes in two or three states of tuning ("bed-0",
	/// "bed-1", "bed-2"); "?" isn't heard until it's brought in. "." before them all: it's played once, and not again.
	/// </summary>
	private static readonly Dictionary<string, string[]> Pieces = new()
	{
		["counter_winter"] = new[] { "bed+", "tune+", "frost", "fair", "shade" },
		["counter_spring"] = new[] { "bed+", "tune+", "window", "fair", "shade" },
		["counter_summer"] = new[] { "bed", "tune", "fair", "shade" },
		["counter_autumn"] = new[] { "bed+", "tune+", "rain", "fair", "shade" },
		["counter_december"] = new[] { "bed+", "right_note", "?wrong_note", "sleigh", "fair", "shade" },
		["back_room"] = new[] { "bed", "tune", "glass", "?opium", "?coca" },
		["copy_desk"] = new[] { "bed", "tune", "?puff" },
		["round"] = new[] { "bed", "tune", "?weiss", "?dispensary", "?kehoe", "?cars", "?grady", "?store", "?ship", "?feeney" },
		["post"] = new[] { "bed", "tune", "?sack", "?rack" },
		["lamp"] = new[] { "bed", "tune" },
		["reckoning"] = new[] { "bed", "tune" },
		["ledger"] = new[] { "bed", "?y1888", "?y1894", "?y1900" },
		["names"] = new[] { ".", "tune+" },
		["label"] = new[] { ".", "" },
	};
	/// <summary>Everything that can be asked for by name, for the test that it's there.</summary>
	public static IEnumerable<string> Files(string piece) => !Pieces.TryGetValue(piece, out var stems)
		? new[] { piece }
		: stems.Where(s => s != ".").SelectMany(s => s.Length == 0 ? new[] { piece } : s.EndsWith('+') ? new[] { $"{piece}-{s[..^1]}-0", $"{piece}-{s[..^1]}-1" } : new[] { $"{piece}-{s.TrimStart('?')}" });
	/// <summary>Whether a piece is there, and all of it.</summary>
	public static bool Has(string file) => ResourceLoader.Exists($"res://assets/music/{file}.ogg");

	private sealed class Deck
	{
		public required string Name; public required string[] Stems; public required int Piano;
		public required AudioStreamPlayer Player; public required AudioStreamSynchronized Sync;
		public required float[] Now, Want;
		public float Length;
		public bool Once, Goes;                // it's played once; it goes round by itself
		public double Rests;                   // seconds until it comes again
		public float At; public int Round;     // how far on it is, and how many times it has been round
		public float Fade = 1;                 // seconds for a stem to come or go
	}

	private Deck? _deck;
	private readonly List<Deck> _going = new();
	private readonly Dictionary<string, float> _left = new();
	private AudioStreamPlayer _sting = null!;
	private readonly Dictionary<string, (float Db, ulong Frame)> _brought = new();
	private ulong _rested;
	private MusicMood _mood;
	private bool _talk, _rest, _shut;
	private float _duck, _duckWant;
	private double _still;

	public override void _Ready()
	{
		_i = this;
		ProcessMode = ProcessModeEnum.Always;
		AddChild(_sting = new AudioStreamPlayer { Bus = Mixer.Music });
		Voice.Talking += Talk;
	}

	public override void _ExitTree() { Voice.Talking -= Talk; if (_i == this) _i = null; }

	/// <summary>Plays a piece, or goes on with it if it's playing already, as things now stand. Null: nothing.</summary>
	/// <param name="resume">Takes it up from where it was left, for a screen that one goes away from and comes back to.</param>
	public static void Play(string? piece, MusicMood mood = default, float fade = 1.6f, bool resume = true)
	{
		if (_i == null) return;
		_i._mood = mood;
		// a piano is only put out of tune between one piece and the next
		if (piece != null && _i._deck?.Name == piece) { _i.Balance(1.8f); return; }
		// what was brought in for the last piece goes with it; but a screen asks for its own as it's made, just before the music's changed for it
		var now = Engine.GetProcessFrames();
		foreach (var k in _i._brought.Where(b => b.Value.Frame != now).Select(b => b.Key).ToList()) _i._brought.Remove(k);
		if (_i._rested != now) _i._rest = false;
		if (_i._deck is { } old)
		{
			_i._left[old.Name] = old.Player.Playing ? old.Player.GetPlaybackPosition() : 0;
			for (var k = 0; k < old.Want.Length; k++) old.Want[k] = Off;
			old.Fade = fade;
			_i._going.Add(old);
			_i._deck = null;
		}
		if (piece == null) return;
		var once = false;
		var stems = new List<string>(); var files = new List<string>();
		foreach (var s in Pieces.GetValueOrDefault(piece) ?? new[] { "" })
		{
			if (s == ".") { once = true; continue; }
			var file = s.Length == 0 ? piece : piece + "-" + s.TrimStart('?').TrimEnd('+');
			if (s.EndsWith('+')) { var at = mood.Piano; while (at > 0 && !Has($"{file}-{at}")) at--; file += "-" + at; }
			// (one that isn't there yet is only one that isn't heard)
			if (Has(file)) { stems.Add(s); files.Add(file); }
		}
		if (files.Count == 0) return;
		var sync = new AudioStreamSynchronized { StreamCount = files.Count };
		var length = 0f;
		var goes = false;
		for (var k = 0; k < files.Count; k++)
		{
			var s = (AudioStreamOggVorbis)GD.Load<AudioStream>($"res://assets/music/{files[k]}.ogg").Duplicate();
			if (k == 0) { length = (float)s.GetLength(); goes = !once && length >= Short; }
			s.Loop = goes;
			s.LoopOffset = 0;
			sync.SetSyncStream(k, s);
			sync.SetSyncStreamVolume(k, Off);
		}
		var player = new AudioStreamPlayer { Stream = sync, Bus = Mixer.Music };
		_i.AddChild(player);
		_i._deck = new Deck { Name = piece, Stems = stems.ToArray(), Piano = mood.Piano, Player = player, Sync = sync, Now = Enumerable.Repeat(Off, files.Count).ToArray(), Want = new float[files.Count], Length = length, Once = once, Goes = goes };
		_i.Balance(fade);
		player.Play(resume && !once && _i._left.TryGetValue(piece, out var from) && from < length - 2 ? from : 0);
	}

	/// <summary>Brings one stem in, or sends it out (null): laudanum in the glass, a door on the round, another ten years.</summary>
	public static void Bring(string stem, float? db = 0, float seconds = 1.2f)
	{
		if (_i == null) return;
		_i._brought[stem] = (db ?? Off, Engine.GetProcessFrames());
		_i.Balance(seconds);
	}

	/// <summary>Everything stops, and the piece goes on without being heard, until it's let come back.</summary>
	public static void Rest(bool on, float seconds = 0.8f)
	{
		if (_i == null) return;
		_i._rested = Engine.GetProcessFrames();
		if (_i._rest == on) return;
		_i._rest = on;
		_i.Balance(seconds);
	}

	/// <summary>Shuts the ceiling, and keeps it shut, as while there's a card over the table; or opens it.</summary>
	public static void Under(bool on)
	{
		if (_i == null || _i._shut == on) return;
		_i._shut = on;
		if (on || !_i._talk) Mixer.Ceiling(_i, on, on ? 0.35f : 0.8f);
	}

	/// <summary>The same piece, now that something has happened.</summary>
	public static void Turn(MusicMood mood, float seconds = 1.8f) { if (_i == null) return; _i._mood = mood; _i.Balance(seconds); }

	private void Talk(bool on)
	{
		_talk = on;
		_still = 0;
		// (between two lines the tune doesn't come rushing back: see _Process)
		if (on) { Balance(0.35f); Mixer.Ceiling(this, true, 0.35f); }
	}

	/// <summary>Every third time round, whoever it is upstairs only keeps time: an hour of anybody's tune is too much of it.</summary>
	private static bool Breather(Deck k) => k.Round % 3 == 2 && k.Stems.Any(s => s is "bed" or "bed+");

	/// <summary>How loud each stem is wanted.</summary>
	/// <summary>Only what's underneath, with nobody playing the tune: while something waits to be done.</summary>
	public static void Bare(bool on) { if (_i == null || _i._bare == on) return; _i._bare = on; _i.Balance(1.2f); }
	private bool _bare;

	private void Balance(float seconds)
	{
		if (_deck == null) return;
		var breather = Breather(_deck);
		_deck.Fade = seconds;
		for (var k = 0; k < _deck.Stems.Length; k++)
			_deck.Want[k] = _rest ? Off : _deck.Stems[k] switch
			{
				// what goes on under somebody talking, and when nobody plays the tune
				"bed+" or "bed" => _talk || breather ? -1 : 0,
				"" => _talk ? -9 : 0,
				"tune+" or "tune" => _talk || breather || _bare || _mood.Mourning ? Off : _mood.Shade > 0.5f ? -3 : 0,
				"fair" => _talk || breather || _mood.Mourning || _mood.Fair <= 0 ? Off : -9 + 9 * _mood.Fair,
				"shade" => _mood.Shade <= 0 && !_mood.Mourning ? Off : (_talk ? -8 : 0) - 9 + 9 * Math.Max(_mood.Shade, _mood.Mourning ? 1 : 0),
				_ => _talk || _mood.Mourning ? Off : _brought.TryGetValue(_deck.Stems[k].TrimStart('?'), out var b) ? b.Db : _deck.Stems[k][0] == '?' ? Off : 0,
			};
	}

	/// <summary>One phrase over the top of everything, and the piece gives way to it: a cornet, a hymn, a bell.</summary>
	public static void Sting(string name, float db = 0, float under = -14)
	{
		if (_i == null || !Has("sting_" + name)) return;
		_i._sting.Stream = GD.Load<AudioStream>($"res://assets/music/sting_{name}.ogg");
		_i._sting.VolumeDb = db;
		_i._sting.Play();
		_i._duckWant = under;
	}

	public override void _Process(double delta)
	{
		var d = (float)delta;
		if (!_talk && _still < 1.1) { _still += delta; if (_still >= 1.1) { Balance(1.6f); if (!_shut) Mixer.Ceiling(this, false, 1.2f); } }
		if (!_sting.Playing) _duckWant = 0;
		_duck = Mathf.MoveToward(_duck, _duckWant, d * (_duckWant < _duck ? 60 : 9));
		void Move(Deck k)
		{
			for (var n = 0; n < k.Want.Length; n++)
			{
				// in even steps of loudness, and the last of it quickly
				var speed = k.Fade <= 0 ? 999 : (k.Now[n] < -30 ? 90 : 30) / k.Fade;
				k.Now[n] = Mathf.MoveToward(k.Now[n], k.Want[n], d * speed);
				k.Sync.SetSyncStreamVolume(n, k.Now[n] <= Off + 0.5f ? -80 : k.Now[n]);
			}
			k.Player.VolumeDb = _duck;
		}
		if (_deck != null)
		{
			Move(_deck);
			var at = _deck.Player.GetPlaybackPosition();
			if (_deck.Goes && at < _deck.At - 5) { _deck.Round++; if (Breather(_deck) || _deck.Round % 3 == 0) Balance(1.2f); }
			_deck.At = at;
			if (!_deck.Goes && !_deck.Once && !_deck.Player.Playing && (_deck.Rests += delta) >= Pause) { _deck.Rests = 0; _deck.Player.Play(); }
		}
		for (var i = _going.Count - 1; i >= 0; i--)
		{
			Move(_going[i]);
			if (_going[i].Now.All(v => v <= Off + 0.5f)) { _going[i].Player.QueueFree(); _going.RemoveAt(i); }
		}
	}

	/// <summary>For the tests: the piece, and its stems as they stand.</summary>
	public static string Now => _i?._deck is { } k ? $"{k.Name} {k.At:0} s, round {k.Round}, piano {k.Piano}: " + string.Join(" ", k.Stems.Select((s, n) => $"{s.TrimEnd('+')} {k.Now[n]:0}")) : "silence";
}
