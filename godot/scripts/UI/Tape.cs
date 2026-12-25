using System;
using System.Linq;
using Godot;

namespace Panacea.UI;

/// <summary>
/// For whoever is mixing: with <c>--tape DIR --tape-seconds 60</c> the game records what comes out of each bus as it's played, and
/// writes voices.wav, music.wav, effects.wav, beds.wav and master.wav, for checks/tape_check.py to measure.
/// </summary>
public partial class Tape : Node
{
	private static readonly string[] Buses = { "Master", Mixer.Voices, Mixer.Music, Mixer.Effects, Mixer.Beds };
	private readonly AudioEffectRecord[] _tape = Buses.Select(_ => new AudioEffectRecord()).ToArray();
	private readonly string _to;
	private readonly double _until;

	public Tape(string to, double seconds) => (_to, _until) = (to, Time.GetTicksMsec() / 1000.0 + seconds);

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
		if (Time.GetTicksMsec() / 1000.0 < _until) return;
		for (var k = 0; k < Buses.Length; k++) { _tape[k].SetRecordingActive(false); _tape[k].GetRecording().SaveToWav($"{_to}/{Buses[k].ToLowerInvariant()}.wav"); }
		GD.Print("TAPE written to " + _to);
		SetProcess(false);
	}
}
