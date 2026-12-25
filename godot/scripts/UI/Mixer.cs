using System;
using Godot;

namespace Panacea.UI;

/// <summary>
/// The desk that everything is heard through: Voices, Music, Effects, and Beds (the street, the stove, the rain), which
/// are turned up and down with the effects. Whoever is talking is let be heard: the music and the beds give way by themselves.
/// </summary>
public static class Mixer
{
	public const string Voices = "Voices", Music = "Music", Effects = "Effects", Beds = "Beds";
	/// <summary>Where each stands when its setting is at 8 out of 10, in dB. (The places go through the effects, and are let down by as much as those are put up.)</summary>
	private const float VoicesAt = -2, MusicAt = -6, EffectsAt = 3, BedsAt = -3;
	private static AudioEffectLowPassFilter? _ceiling;
	private static bool _built;

	public static void Build()
	{
		if (_built) return;
		_built = true;
		int Bus(string name, string send)
		{
			AudioServer.AddBus();
			var i = AudioServer.BusCount - 1;
			AudioServer.SetBusName(i, name);
			AudioServer.SetBusSend(i, send);
			return i;
		}
		AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1f, PreGainDb = 2f, Release = 0.12f });
		var voices = Bus(Voices, "Master");
		// the shop is a small wooden room
		AudioServer.AddBusEffect(voices, new AudioEffectReverb { RoomSize = 0.22f, Damping = 0.7f, Spread = 0.4f, Hipass = 0.15f, Dry = 1f, Wet = 0.07f });
		var music = Bus(Music, "Master");
		// it's somebody's piano, in the flat over the shop: when there's talking, there's a ceiling in the way
		AudioServer.AddBusEffect(music, _ceiling = new AudioEffectLowPassFilter { CutoffHz = 20000, Resonance = 0.4f, Db = AudioEffectFilter.FilterDB.Filter12Db });
		AudioServer.AddBusEffect(music, new AudioEffectCompressor { Sidechain = Voices, Threshold = -26, Ratio = 1.4f, AttackUs = 25000, ReleaseMs = 650, Gain = 0 });
		Bus(Effects, "Master");
		var beds = Bus(Beds, Effects);
		AudioServer.AddBusEffect(beds, new AudioEffectCompressor { Sidechain = Voices, Threshold = -26, Ratio = 1.35f, AttackUs = 40000, ReleaseMs = 800, Gain = 0 });
		Set(8, 8, 8, true);
	}

	/// <summary>Each from 0 (off) to 10; 8 is how it was mixed.</summary>
	public static void Set(int voices, int music, int effects, bool on)
	{
		if (!_built) return;
		void One(string bus, int v, float at)
		{
			var i = AudioServer.GetBusIndex(bus);
			AudioServer.SetBusMute(i, v <= 0);
			AudioServer.SetBusVolumeDb(i, at + (v <= 0 ? -60 : 30f * MathF.Log10(v / 8f)));
		}
		One(Voices, voices, VoicesAt); One(Music, music, MusicAt); One(Effects, effects, EffectsAt);
		AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Beds), BedsAt);
		AudioServer.SetBusMute(0, !on);
	}

	/// <summary>Whether there's anything to be gained by working out a voice.</summary>
	public static bool Heard(string bus) => _built && !AudioServer.IsBusMute(0) && !AudioServer.IsBusMute(AudioServer.GetBusIndex(bus));

	/// <summary>Shuts the ceiling between the music and the shop, or opens it.</summary>
	public static void Ceiling(Node by, bool shut, float seconds = 0.5f)
	{
		if (_ceiling == null) return;
		var t = by.CreateTween();
		t.TweenProperty(_ceiling, "cutoff_hz", shut ? 1500f : 20000f, seconds).SetTrans(Tween.TransitionType.Expo).SetEase(shut ? Tween.EaseType.Out : Tween.EaseType.In);
	}
}
