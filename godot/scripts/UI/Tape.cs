using System;
using System.Linq;
using Godot;

namespace Panacea.UI;

/// <summary>
/// For whoever is mixing: with <c>--tape DIR --tape-seconds 60</c> the game records what comes out of each bus as it's played, and
/// writes voices.wav, music.wav, effects.wav, beds.wav and master.wav, for tools/sound/tape_check.py to measure (tools/sound/hear.sh does all of it).
/// </summary>
public partial class Tape : Node
{
	private static readonly string[] Buses = { "Master", Mixer.Voices, Mixer.Music, Mixer.Effects, Mixer.Beds };
	private readonly AudioEffectRecord[] _tape = Buses.Select(_ => new AudioEffectRecord()).ToArray();
	private readonly string _to;
	private double _left;
	private readonly double _all;
	private int _said = -1;
	private ulong _tick;

	public Tape(string to, double seconds) => (_to, _left, _all) = (to, seconds, seconds);

	public static void Attach(Node to)
	{
		var args = OS.GetCmdlineUserArgs();
		var i = Array.IndexOf(args, "--tape");
		var n = Array.IndexOf(args, "--tape-seconds");
		if (i >= 0) to.AddChild(new Tape(args[i + 1], n >= 0 ? double.Parse(args[n + 1]) : 60));
	}

	public override void _Ready()
	{
		for (var k = 0; k < Buses.Length; k++) { AudioServer.AddBusEffect(AudioServer.GetBusIndex(Buses[k]), _tape[k]); _tape[k].SetRecordingActive(true); }
	}

	public override void _Process(double delta)
	{
		// (a film goes by its own clock)
		var tick = Time.GetTicksUsec();
		_left -= OS.HasFeature("movie") ? delta : _tick == 0 ? 0 : (tick - _tick) / 1e6;
		_tick = tick;
		// (and what it was that was to be heard, every two seconds)
		if ((int)(_left / 2) != _said) { _said = (int)(_left / 2); GD.Print($"TAPE {_all - _left:0} s: {Music.Now}{(Voice.Speaking ? "; somebody's talking" : "")}"); }
		if (_left > 0) return;
		for (var k = 0; k < Buses.Length; k++) { _tape[k].SetRecordingActive(false); _tape[k].GetRecording().SaveToWav($"{_to}/{Buses[k].ToLowerInvariant()}.wav"); }
		GD.Print("TAPE written to " + _to);
		SetProcess(false);
	}
}
