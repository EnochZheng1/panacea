using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>How a thing gets where it's going.</summary>
public enum Ease { Out, In, Both, Even, Back, Drop }

/// <summary>
/// What happens when: a list of things over time, which can always be finished at once. Nothing on the stage waits for a
/// list like this one, and nobody has to wait for it: a key or a click puts all of it at its last frame, in order, in one
/// frame (<see cref="FinishAll"/>). With no motion at all it's finished as it's begun.
/// <code>Cues.On(this).At(0, …).Over(0.2f, 0.4f, f => …).Go();</code>
/// </summary>
public sealed partial class Cues : Node
{
	private sealed class Cue
	{
		public float T, Len;
		public Action? Once;
		public Action<float>? Draw;
		public Ease How;
		public bool Begun, Done;
		public Action? End;
		public bool SoundOnly;
		public Func<float, bool>? Frame;
	}

	private static readonly List<Cues> Playing_ = new();
	private readonly List<Cue> _all = new();
	private float _t;
	private bool _going, _ending;

	/// <summary>Everything that's going on that somebody might be waiting for the end of.</summary>
	public static bool Busy => Playing_.Any(c => IsInstanceValid(c) && !c.Idle && c.Playing);
	public static event Action? Finished;
	/// <summary>True while there's a card over the table: everything stops where it is, and goes on when it's taken away.</summary>
	public static bool Held { get; set; }

	/// <summary>Puts everything that's playing at its last frame, in the order that it was begun.</summary>
	public static void FinishAll()
	{
		// what's finished may begin something else, which is finished too
		for (var i = 0; i < 40; i++)
		{
			var next = Playing_.FirstOrDefault(c => IsInstanceValid(c) && !c.Idle && c.Playing);
			if (next == null) break;
			next.Finish();
		}
		Finished?.Invoke();
	}

	public static Cues On(Node owner)
	{
		var c = new Cues();
		owner.AddChild(c);
		return c;
	}

	/// <summary>Scenery going about its business: nobody waits for it, and a press doesn't finish it.</summary>
	public bool Idle { get; set; }
	public bool Playing => _going && !_ending && _all.Any(c => !c.Done);
	/// <summary>How far on it is.</summary>
	public float Now => _t;
	/// <summary>When the last of it is over.</summary>
	public float Length => _all.Count == 0 ? 0 : _all.Max(c => c.T + c.Len);
	public event Action? Done;

	/// <summary>Something that happens at once, at a time; it's done when the rest is finished, if it hasn't been yet.</summary>
	public Cues At(float t, Action once) { _all.Add(new Cue { T = t, Once = once }); return this; }

	/// <summary>Something that takes a while: <paramref name="draw"/> is called with 0 to 1.</summary>
	public Cues Over(float t, float seconds, Action<float> draw, Ease ease = Ease.Out) { _all.Add(new Cue { T = t, Len = seconds, Draw = draw, How = ease }); return this; }

	/// <summary>Something that has its own idea of how long it takes: it's asked every frame, with how long it has been, until it says that it's done. <paramref name="end"/> puts it at its end.</summary>
	public Cues Until(float t, Func<float, bool> frame, Action end) { _all.Add(new Cue { T = t, Frame = frame, End = end }); return this; }

	/// <summary>A noise, as loud as it was made unless it's to be softer than usual, and where it is across the page. There's none when it's been skipped.</summary>
	public Cues Sound(float t, string name, float db = 0, float pitch = 1, float jitter = 0.04f, float at = 640)
	{
		_all.Add(new Cue { T = t, SoundOnly = true, Once = () => Sfx.Play(name, db, jitter, pitch, at) });
		return this;
	}

	/// <summary>A noise in somebody's own voice: a cough, a sigh, a baby. There's none when it's been skipped.</summary>
	public Cues Utter(float t, string noise, VoiceDef who, VoiceState how, float db = 0)
	{
		_all.Add(new Cue { T = t, SoundOnly = true, Once = () => Voice.Utter(noise, who, how, db) });
		return this;
	}

	/// <summary>Somebody walks: they're there if it's finished early.</summary>
	public Cues Walk(float t, Puppet who, Vector2 to, float tall, float seconds, Action? then = null)
	{
		_all.Add(new Cue { T = t, Len = seconds, Once = () => { if (IsInstanceValid(who)) who.Walk(to, tall, seconds, then); }, End = () => { if (IsInstanceValid(who)) who.Arrive(); } });
		return this;
	}

	/// <summary>Another list, begun at a time in this one.</summary>
	public Cues Also(float t, Cues other)
	{
		_all.Add(new Cue { T = t, Len = other.Length, Once = () => other.Go(), End = other.Finish });
		return this;
	}

	/// <summary>Begins. With no motion, it's over before this returns.</summary>
	public Cues Go()
	{
		if (_going) return this;
		_going = true;
		Playing_.RemoveAll(c => !IsInstanceValid(c));
		Playing_.Add(this);
		if (Motion.Now == Motion.Level.None) Finish(); else Step(0);
		return this;
	}

	public void Finish()
	{
		if (_ending) return;
		_going = true;
		_ending = true;
		foreach (var c in _all.Where(c => !c.Done).OrderBy(c => c.T).ToList())
		{
			c.Done = true;
			if (c.SoundOnly) continue;
			if (!c.Begun) c.Once?.Invoke();
			c.Draw?.Invoke(1);
			c.End?.Invoke();
		}
		Over();
	}

	private bool _over;
	private void Over()
	{
		if (_over) return;
		_over = true;
		Playing_.Remove(this);
		Done?.Invoke();
		QueueFree();
	}

	public override void _Process(double delta)
	{
		if (!_going || _over || Held && !Idle) return;
		Step((float)Math.Min(delta, 0.1) * Math.Max(1, Motion.Rush) * (Motion.Now == Motion.Level.Less ? 2.5f : 1));
	}

	private void Step(float dt)
	{
		_t += dt;
		for (var i = 0; i < _all.Count && !_over; i++)
		{
			var c = _all[i];
			if (c.Done || _t < c.T) continue;
			if (!c.Begun) { c.Begun = true; c.Once?.Invoke(); }
			if (c.Frame != null)
			{
				if (!c.Frame(_t - c.T) || c.Done) continue;
				c.Done = true;
				c.End?.Invoke();
				continue;
			}
			var f = c.Len <= 0 ? 1 : Math.Min(1, (_t - c.T) / c.Len);
			if (c.Done) continue;
			c.Draw?.Invoke(Eased(f, c.How));
			if (f >= 1) c.Done = true;
		}
		if (!_over && _all.All(c => c.Done)) Over();
	}

	public override void _ExitTree() => Playing_.Remove(this);

	public static float Eased(float f, Ease how) => how switch
	{
		Ease.Even => f,
		Ease.In => f * f * f,
		Ease.Out => 1 - MathF.Pow(1 - f, 3),
		Ease.Both => f < 0.5f ? 4 * f * f * f : 1 - MathF.Pow(-2 * f + 2, 3) / 2,
		Ease.Back => 1 + 2.2f * MathF.Pow(f - 1, 3) + 1.2f * MathF.Pow(f - 1, 2),
		// falls, and bounces once
		Ease.Drop => f < 0.7f ? f / 0.7f * (f / 0.7f) : 1 - 0.12f * MathF.Sin((f - 0.7f) / 0.3f * MathF.PI),
		_ => f,
	};
}
