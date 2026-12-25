using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Panacea.UI;

/// <summary>
/// Whoever is talking. A line is worked out whole, before anybody opens their mouth (<see cref="Make"/>, on any thread: about 16 ms),
/// and what comes back says when each letter of it is to be on the page and how far the mouth is open. Then it's begun, and
/// <see cref="Now"/> is how far on it is, by the sound itself: whoever prints the letters and moves the mouth goes by that. It
/// never touches a label. One person talks at a time.
/// </summary>
public partial class Voice : Node
{
	private static Voice? _i;
	private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[2];
	private readonly List<AudioStreamPlayer> _noises = new();
	private Spoken? _line;
	private int _on, _turn;
	private double _t, _after;
	private float _end;
	private ulong _tick;
	private bool _held, _aloud, _told, _movie;

	/// <summary>How fast people talk: 1.1 slow, 1.45 as it comes, 1.8 quick. At 0 the words are there at once, and only the first of them are heard.</summary>
	public static float Pace { get; set; } = 1.45f;
	/// <summary>True while there's a line going on, whether or not it can be heard.</summary>
	public static bool Speaking => _i?._line != null;
	/// <summary>True as somebody opens their mouth, false when they've done: for the music, which gives way, if they can be heard.</summary>
	public static event Action<bool>? Talking;
	/// <summary>Seconds into the line, by the sound card; −1 when there's no line. (For a moment after its end it's still at its end, for whoever hasn't looked yet.)</summary>
	public static float Now => _i == null ? -1 : _i._line != null ? (float)_i._t : _i._after > 0 ? _i._end : -1;

	public override void _Ready()
	{
		_i = this;
		ProcessMode = ProcessModeEnum.Always;
		// before anybody who goes by it
		ProcessPriority = -100;
		// (when a film is made of it, a frame takes as long as it says, and not as long as it took)
		_movie = OS.HasFeature("movie");
		for (var n = 0; n < 2; n++) AddChild(_players[n] = new AudioStreamPlayer { Bus = Mixer.Voices });
		for (var n = 0; n < 4; n++) { var p = new AudioStreamPlayer { Bus = Mixer.Voices }; AddChild(p); _noises.Add(p); }
	}

	public override void _ExitTree() { if (_i == this) _i = null; }

	/// <summary>
	/// Works out a line: what's between quotation marks is said and the rest is told. It's the same whether or not there's any
	/// sound, and the same every time. On any thread; nothing of Godot's is touched.
	/// </summary>
	/// <param name="by">Who says each quotation, by its number from 0, where it isn't all one person (see SoundCues.Others).</param>
	public static Spoken Make(string text, VoiceDef who, VoiceState how = default, Func<int, VoiceDef?>? by = null)
	{
		VoiceSynth.Pinyin ??= Pinyin.Of;
		var pace = Pace;
		if (pace > 0) return VoiceSynth.Say(text, who, how, pace: pace, by: by);
		// all at once: the words are there, and as much of them is said as makes it theirs
		var s = VoiceSynth.Say(text, who, how, pace: 1.45f, most: 2f, told: 1e6f, between: 400, by: by);
		var n = Math.Min(s.Pcm.Length, (int)((s.To + 0.3f) * VoiceSynth.Hz));
		return new Spoken { Pcm = s.Pcm[..n], At = new float[text.Length], Seconds = n / (float)VoiceSynth.Hz, Mouth = s.Mouth[..Math.Min(s.Mouth.Length, n * 100 / VoiceSynth.Hz)], Syllables = s.Syllables, From = s.From, To = s.To };
	}

	private static AudioStreamWav Wav(short[] pcm)
	{
		var bytes = new byte[pcm.Length * 2];
		Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
		return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = VoiceSynth.Hz };
	}

	/// <summary>Begins a line: whoever was talking stops, and it's heard if voices are on. The clock goes either way.</summary>
	public static void Begin(Spoken line)
	{
		if (_i == null) return;
		foreach (var q in _i._players) _i.Hush(q);
		if (_i._told) { _i._told = false; Talking?.Invoke(false); }
		(_i._line, _i._t, _i._tick, _i._told) = (line, 0, Time.GetTicksUsec(), false);
		_i._aloud = line.Syllables > 0 && Mixer.Heard(Mixer.Voices);
		_i._on ^= 1;
		if (!_i._aloud) return;
		var p = _i._players[_i._on];
		if (p.HasMeta("fade") && p.GetMeta("fade").AsGodotObject() is Tween old && old.IsValid()) old.Kill();
		p.Stream = Wav(line.Pcm);
		p.VolumeDb = 0;
		p.StreamPaused = _i._held;
		p.Play();
	}

	public override void _Process(double delta)
	{
		var tick = Time.GetTicksUsec();
		// by the clock and not by the frames: on a slow machine a frame owns up to less than it took, and the sound doesn't wait
		var passed = _movie ? delta : (tick - _tick) / 1e6;
		_tick = tick;
		_after -= passed;
		if (_line == null || _held) return;
		_t += passed;
		var p = _players[_on];
		if (_aloud && p.Playing)
		{
			// what's heard is a little behind what has been played
			var at = p.GetPlaybackPosition() + (_movie ? 0 : Math.Min(0.1, AudioServer.GetTimeSinceLastMix()) - Math.Min(0.15, AudioServer.GetOutputLatency()));
			// drawn to it, and never backward
			_t = Math.Abs(at - _t) > 0.12 ? Math.Max(_t - passed, at) : Math.Max(_t - passed, _t + (at - _t) * 0.25);
		}
		// (the music has a third of a second to get out of the way)
		if (!_told && _aloud && _t >= _line.From - 0.3f) { _told = true; Talking?.Invoke(true); }
		if (_told && _t >= _line.To) { _told = false; Talking?.Invoke(false); }
		if (_line != null && _t >= _line.Seconds) (_end, _after, _line) = (_line.Seconds, 0.5, null);
	}

	/// <summary>That's all: skipped, or held down, or the screen has gone. A breath, and not a click. Coughs go with it, and any that were to come.</summary>
	public static void Stop()
	{
		if (_i == null) return;
		_i._turn++;
		_i._after = 0;
		foreach (var p in _i._players) _i.Hush(p);
		foreach (var p in _i._noises) _i.Hush(p);
		if (_i._line == null) return;
		_i._line = null;
		if (_i._told) { _i._told = false; Talking?.Invoke(false); }
	}

	private void Hush(AudioStreamPlayer p)
	{
		if (!p.Playing) return;
		if (p.HasMeta("fade") && p.GetMeta("fade").AsGodotObject() is Tween old && old.IsValid()) return;
		var t = CreateTween();
		p.SetMeta("fade", t);
		t.TweenProperty(p, "volume_db", -50f, 0.07f);
		t.TweenCallback(Callable.From(p.Stop));
	}

	/// <summary>While there's a card over the table everybody holds their tongue, and goes on after.</summary>
	public static void Hold(bool on)
	{
		if (_i == null) return;
		_i._held = on;
		_i._tick = Time.GetTicksUsec();
		foreach (var p in _i._players) p.StreamPaused = on;
		foreach (var p in _i._noises) p.StreamPaused = on;
	}

	// ---------- whatever isn't a word ----------

	private static readonly ConcurrentDictionary<(string, string, VoiceState, int), short[]> Made = new();

	private static short[] Noise(string noise, VoiceDef who, VoiceState how, int seed)
	{
		if (Made.Count > 60) Made.Clear();
		return Made.GetOrAdd((noise, who.Id, how, seed), _ => VoiceSynth.Noise(noise, who, how, seed));
	}

	/// <summary>How long a noise is, in seconds, in the voice of whoever makes it. (Mr. Kraus’s cough is 2.2.)</summary>
	public static float Length(string noise, VoiceDef who, VoiceState how = default, int seed = 1) => Noise(noise, who, how, seed).Length / (float)VoiceSynth.Hz;

	/// <summary>A cough, a sigh, a laugh, in the voice of whoever does it: cough coughs sigh hm laugh sob gasp sniff snore coo fuss wail.</summary>
	public static async void Utter(string noise, VoiceDef who, VoiceState how = default, float db = 0, float after = 0, int seed = 1)
	{
		if (_i == null || !Mixer.Heard(Mixer.Voices)) return;
		var turn = _i._turn;
		var pcm = await Task.Run(() => Noise(noise, who, how, seed));
		if (_i == null || !IsInstanceValid(_i)) return;
		if (after > 0) await _i.ToSignal(_i.GetTree().CreateTimer(after), SceneTreeTimer.SignalName.Timeout);
		if (_i == null || !IsInstanceValid(_i) || turn != _i._turn) return;
		var p = _i._noises.Find(x => !x.Playing) ?? _i._noises[0];
		if (p.HasMeta("fade") && p.GetMeta("fade").AsGodotObject() is Tween old && old.IsValid()) old.Kill();
		p.Stream = Wav(pcm);
		p.VolumeDb = db;
		// (if there's a card over the table, it's the card that has asked)
		p.StreamPaused = false;
		p.Play();
	}
}
