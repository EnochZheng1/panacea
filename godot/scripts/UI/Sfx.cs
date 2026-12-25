using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Panacea.UI;

/// <summary>
/// Things that happen, and the places they happen in. A sound with several takes (coin_1, coin_2 ...) is asked for by its
/// name, and never gives the same one twice running. Beds are the places: they fade into one another, and give way to talk.
/// (Play, After, Loop, StopLoop and SetEnabled are as they were, so nothing that calls them has to change.)
/// </summary>
public partial class Sfx : Node
{
	private static Sfx? _i;
	private readonly List<AudioStreamPlayer2D> _pool = new();
	private readonly Dictionary<string, AudioStream> _cache = new();
	private readonly Dictionary<string, AudioStreamPlayer> _loops = new();
	private readonly Dictionary<string, int> _takes = new(), _last = new();
	private readonly Dictionary<string, ulong> _when = new();
	private readonly RandomNumberGenerator _rng = new() { Seed = 1885 };
	private string? _bed;
	private int _turn;
	public static bool Enabled { get; private set; } = true;

	/// <summary>The places there are.</summary>
	public static IEnumerable<string> Places => BedLevel.Keys;

	/// <summary>How far each bed is turned down from its file, which is always −26 LUFS.</summary>
	private static readonly Dictionary<string, float> BedLevel = new()
	{
		["shop_winter"] = -15, ["shop_spring"] = -14, ["shop_summer"] = -13, ["shop_rain"] = -14, ["shop_wind"] = -14, ["street_snow"] = -15, ["back_room"] = -14, ["composing"] = -15, ["press_room"] = 2,
		["map_street"] = -12, ["saloon"] = -8, ["store"] = -10, ["car_barn"] = -11, ["grady"] = -19, ["ship"] = -9, ["dispensary"] = -11, ["grocery"] = -13,
		["post_night"] = -18, ["shop_night"] = -20, ["blizzard"] = -9, ["shop_1906"] = -13,
	};

	public override void _Ready()
	{
		_i = this;
		ProcessMode = ProcessModeEnum.Always;
		for (var n = 0; n < 20; n++)
		{
			// (2D, so that a door is on the side that the door is on; nothing gets quieter for being far off)
			var p = new AudioStreamPlayer2D { Bus = Mixer.Effects, MaxDistance = 100000, Attenuation = 0.0001f, PanningStrength = 0.7f };
			AddChild(p);
			_pool.Add(p);
		}
	}

	/// <summary>Whether there's a sound of that name, or a take of one.</summary>
	public static bool Has(string name) => ResourceLoader.Exists($"res://assets/sound/{name}.ogg") || ResourceLoader.Exists($"res://assets/sound/{name}_1.ogg") || ResourceLoader.Exists($"res://assets/sound/{name}.wav");
	/// <summary>What has been asked for and isn't there. It's silent, and it's a mistake (SoundCues.Check finds the rest).</summary>
	public static HashSet<string> Missing { get; } = new();

	private AudioStream? Stream(string name, bool loop = false)
	{
		var key = loop ? name + "*" : name;
		if (_cache.TryGetValue(key, out var s)) return s;
		foreach (var ext in new[] { "ogg", "wav" })
		{
			var path = $"res://assets/sound/{name}.{ext}";
			if (!ResourceLoader.Exists(path)) continue;
			var stream = GD.Load<AudioStream>(path);
			if (loop)
			{
				stream = (AudioStream)stream.Duplicate();
				if (stream is AudioStreamWav wav) { wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopBegin = 0; wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate); }
				else if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
			}
			return _cache[key] = stream;
		}
		if (Missing.Add(name)) GD.PushWarning($"there's no sound called {name}");
		return null;
	}

	/// <summary>One of the takes of a sound, and not the one there was last time.</summary>
	private string Take(string name)
	{
		if (!_takes.TryGetValue(name, out var n))
		{
			n = 0;
			while (ResourceLoader.Exists($"res://assets/sound/{name}_{n + 1}.ogg")) n++;
			_takes[name] = n;
		}
		if (n == 0) return name;
		var k = 1 + _rng.RandiRange(0, n - 1);
		if (n > 1 && k == _last.GetValueOrDefault(name)) k = k % n + 1;
		_last[name] = k;
		return $"{name}_{k}";
	}

	/// <summary>Plays a one-shot. <paramref name="jitter"/> varies the pitch a little each time.</summary>
	/// <param name="at">Where on the page, from left to right (640 is the middle).</param>
	public static void Play(string name, float db = 0f, float jitter = 0.04f, float pitch = 1f, float at = 640)
	{
		if (_i == null || !Enabled) return;
		// the same thing twice within a twentieth of a second is once
		var now = Time.GetTicksMsec();
		if (now - _i._when.GetValueOrDefault(name) < 45 && _i._when.ContainsKey(name)) return;
		_i._when[name] = now;
		if (_i.Stream(_i.Take(name)) is not { } s) return;
		var free = _i._pool.Find(p => !p.Playing) ?? _i._pool.MaxBy(p => p.GetPlaybackPosition())!;
		free.Stream = s;
		free.VolumeDb = db;
		free.PitchScale = pitch * (1f + _i._rng.RandfRange(-jitter, jitter));
		free.Position = new Vector2(at, 400);
		free.Play();
	}

	/// <summary>The same, on the side of the page that a thing is on.</summary>
	public static void Play(string name, Control where, float db = 0f, float pitch = 1f) => Play(name, db, 0.04f, pitch, where.IsInsideTree() ? where.GetGlobalRect().GetCenter().X : 640);

	/// <summary>Plays <paramref name="name"/> after <paramref name="seconds"/>, unless the screen has gone by then.</summary>
	/// <param name="then">Something else to be done at the same moment.</param>
	public static void After(float seconds, string name, float db = 0f, float at = 640, Action? then = null, float pitch = 1f)
	{
		if (_i == null) return;
		var turn = _i._turn;
		_i.GetTree().CreateTimer(seconds).Timeout += () => { if (turn != _i._turn) return; Play(name, db, pitch: pitch, at: at); then?.Invoke(); };
	}

	/// <summary>So many of something, one after another: steps, coins, letters.</summary>
	public static void Run(string name, int times, float every, float db = 0f, float at = 640, float to = 640, float fall = 0f, float after = 0f)
	{
		for (var k = 0; k < times; k++) After(after + k * every, name, db - k * fall, times < 2 ? at : at + (to - at) * k / (times - 1));
	}

	/// <summary>Forgets whatever was still to come: called when one screen gives way to another.</summary>
	public static void Clear() { if (_i != null) _i._turn++; }

	/// <summary>Where we are. The last place goes as this one comes. Null for nowhere.</summary>
	public static void Bed(string? place, float fade = 1.4f, float db = 0f)
	{
		if (_i == null) return;
		if (_i._bed is { } old && old != place) StopLoop("bed_" + old, fade);
		_i._bed = place;
		if (place != null) Loop("bed_" + place, BedLevel.GetValueOrDefault(place, -14) + db, fade, Mixer.Beds);
	}

	/// <summary>The place comes up by so many dB, as when its door is opened, or goes back (0).</summary>
	public static void Lift(float db, float seconds)
	{
		if (_i?._bed is { } b && _i._loops.TryGetValue("bed_" + b, out var p) && p.Playing) Fade(p, BedLevel.GetValueOrDefault(b, -14) + db, seconds);
	}

	/// <summary>Starts (or keeps) a loop, fading it to <paramref name="db"/>.</summary>
	public static void Loop(string name, float db, float fadeSeconds = 0.6f, string bus = Mixer.Effects)
	{
		if (_i == null) return;
		if (!_i._loops.TryGetValue(name, out var p))
		{
			var s = _i.Stream(name, loop: true);
			if (s == null) return;
			p = new AudioStreamPlayer { Stream = s, VolumeDb = -60, Bus = bus };
			_i.AddChild(p);
			_i._loops[name] = p;
		}
		p.SetMeta("target", db);
		if (!Enabled) return;
		// (a bed doesn't begin at its beginning every time that one comes in)
		if (!p.Playing) { p.VolumeDb = -60; p.Play(bus == Mixer.Beds ? _i._rng.Randf() * (float)p.Stream.GetLength() : 0); }
		Fade(p, db, fadeSeconds);
	}

	/// <summary>One fade at a time to a player: the last asked for is the one that counts.</summary>
	private static void Fade(AudioStreamPlayer p, float db, float seconds, Action? then = null)
	{
		if (p.HasMeta("fade") && p.GetMeta("fade").AsGodotObject() is Tween old && old.IsValid()) old.Kill();
		var t = _i!.CreateTween();
		p.SetMeta("fade", t);
		t.TweenMethod(Callable.From((float v) => p.VolumeDb = Mathf.LinearToDb(v)), Mathf.DbToLinear(p.VolumeDb), Mathf.DbToLinear(db), Math.Max(0.01f, seconds));
		if (then != null) t.TweenCallback(Callable.From(then));
	}

	public static void StopLoop(string name, float fadeSeconds = 0.6f)
	{
		if (_i == null || !_i._loops.TryGetValue(name, out var p)) return;
		p.RemoveMeta("target");
		if (p.Playing) Fade(p, -60f, fadeSeconds, p.Stop);
	}

	public static void SetEnabled(bool on)
	{
		Enabled = on;
		if (_i == null) return;
		if (on)
			foreach (var (name, p) in _i._loops)
				if (p.HasMeta("target") && !p.Playing) Loop(name, (float)p.GetMeta("target"), bus: p.Bus);
	}
}
