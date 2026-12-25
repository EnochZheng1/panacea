using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>What somebody does about it.</summary>
public enum Mood { None, Glad, Sad, Angry, Shock, Ill, Thanks, Refuse, Laugh, Bow }

/// <summary>
/// One of the people, cut out in pieces and pinned together, as in a toy theatre: they breathe, blink, look about, talk
/// with their mouths and hands, walk on and off, and mind what's said to them. The pieces are cut by tools/build_rigs.py.
/// Whoever hasn't been cut up yet is moved about in one piece. It stands where <see cref="Kit.Figure"/> would have stood it.
/// </summary>
public partial class Puppet : Control
{
	private sealed class Piece
	{
		public string Id = "";
		public int Parent = -1;
		public Vector2 At, Pivot;
		public Rect2 Uv;
		public Vector2? Hand;
		// where it is and where it's going: x, y, degrees; the spring takes it there
		public Vector3 Now, Speed, Want;
		/// <summary>How far from where it was drawn it has gone to live (a child who has let go of a hand).</summary>
		public Vector2 Home;
		public Transform2D World;
		public bool Shown = true;
		/// <summary>How much of what the arm or the pupil is told to do it does: -1 is the other way about, and 0.15 is a hand on a stick.</summary>
		public float By = 1;
		/// <summary>When it's to be seen: held or empty, ill or well, sad or glad. Always, if it doesn't say.</summary>
		public string When = "";
	}

	/// <summary>A figure as it was cut: the sheet, and how the pieces lie on it.</summary>
	private sealed class Rig
	{
		public Texture2D Sheet = null!;
		public float Scale = 2, Pad = 16;
		public Rect2 Box;
		public Vector2 Feet;
		public List<(string Id, int Parent, Vector2 At, Vector2 Pivot, Rect2 Uv, Vector2? Hand, float By, string When)> Pieces = new();
		public bool Whole;
		public Vector2 Mouth;
	}

	private static readonly Dictionary<string, Rig> Rigs = new();
	private static readonly List<string> Lately = new();
	private static Shader? _boil;
	private Rig _rig;
	private readonly List<Piece> _p = new();
	private readonly Dictionary<string, Piece> _by = new();
	private readonly RandomNumberGenerator _rng = new();
	private readonly ShaderMaterial _mat;
	private float _k, _tall;
	private double _t, _drawn;
	private float _nextBlink, _blink, _nextLook, _phase;
	private Vector2 _look, _lookWant;
	private float _mouth;
	private double _mouthUntil;
	private bool _talking;
	private float _gesture;
	private Mood _mood;
	private double _moodAt;
	private Vector2 _from, _to;
	private float _tallFrom, _tallTo, _went, _takes, _stride, _paces;
	private Action? _there;
	private Texture2D? _held;
	private float _heldHeight;
	private bool _heldLeft;
	private float _handUp;
	private bool _own;
	private float _shut;

	public string Cut { get; private set; }
	/// <summary>Almost everybody was drawn looking to the right of the page. These two weren't.</summary>
	private bool DrawnLeft => Cut is "wc_lady" or "wc_lady_c";
	/// <summary>Where the feet are, on the stage.</summary>
	public Vector2 Feet { get; private set; }
	public bool Walking => _there != null;
	/// <summary>A footfall, for the sound of it.</summary>
	public event Action? Step;
	public bool Left { get; set; }

	public Puppet(string cut, float height, Vector2 feet, float ink = 1f, bool left = false)
	{
		Cut = cut;
		_rig = Load(cut);
		Feet = feet;
		Left = left;
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		_rng.Randomize();
		_phase = _rng.RandfRange(0, 6.28f);
		_nextBlink = _rng.RandfRange(0.8f, 4f);
		_nextLook = _rng.RandfRange(1.5f, 5f);
		_boil ??= GD.Load<Shader>("res://shaders/boil.gdshader");
		_mat = new ShaderMaterial { Shader = _boil };
		_mat.SetShaderParameter("tone", ink);
		_mat.SetShaderParameter("seed", _rng.RandfRange(0, 1));
		_mat.SetShaderParameter("rate", Motion.Boils ? 7f : 0f);
		Material = _mat;
		Pin();
		Tall = height;
	}

	private void Pin()
	{
		_p.Clear(); _by.Clear(); _hops.Clear();
		foreach (var (id, parent, at, pivot, uv, hand, by, when) in _rig.Pieces)
		{
			var p = new Piece { Id = id, Parent = parent, At = at, Pivot = pivot, Uv = uv, Hand = hand, By = by, When = when };
			_p.Add(p);
			_by[id] = p;
		}
	}

	/// <summary>The same person in another drawing (sitting down, or a good deal older): the same feet on the same floor, and nobody has walked out.</summary>
	public void Swap(string cut)
	{
		if (cut == Cut) return;
		var was = _rig.Box.Size.Y;
		var held = _held; var up = _handUp;
		Cut = cut;
		_rig = Load(cut);
		Pin();
		(_held, _handUp) = (held, up);
		Tall = _tall * _rig.Box.Size.Y / was;
		QueueRedraw();
	}

	/// <summary>1 is near; less is farther off, and printed paler.</summary>
	public float Tone { get => (float)_mat.GetShaderParameter("tone"); set => _mat.SetShaderParameter("tone", value); }
	/// <summary>The rim of bare paper that they were cut out with, in points of the page.</summary>
	public float Halo { get => _halo; set { _halo = value; _mat.SetShaderParameter("halo", value * _rig.Scale / _k); } }
	private float _halo;
	/// <summary>How tall they stand. They grow as they come nearer.</summary>
	public float Tall
	{
		get => _tall;
		set
		{
			_tall = value;
			_k = value / _rig.Box.Size.Y;
			Size = new Vector2(_rig.Box.Size.X * _k, value);
			Halo = _halo;
			// the tremble of the line is nine tenths of a point of the page, however large they're standing
			_mat.SetShaderParameter("amount", 0.9f * _rig.Scale / _k);
			Put();
		}
	}
	/// <summary>How awake they are: 1 is anybody; 0.6 heavy-eyed; 0.3 hard to wake; 0 is asleep, or worse; and 1.6 is coca. What the bottle does is in this.</summary>
	public float Life { get => _life; set { _life = Math.Clamp(value, 0, 2); _mat.SetShaderParameter("life", _life); } }
	private float _life = 1;
	/// <summary>How far down the lids are, from 0 to 1.</summary>
	public float Lids { get; set; }
	/// <summary>Down at the corners, for as long as it lasts (Sad and Angry see to it for themselves).</summary>
	public bool Sad { get; set; }
	/// <summary>A shake that isn't the cold, in points.</summary>
	public float Tremor { get; set; }
	/// <summary>Where the mouth is, on the stage: for the tail of what they say.</summary>
	public Vector2 Mouth => Position + ToScreen((_by.TryGetValue("head", out var h) ? h.World : Transform2D.Identity) * _rig.Mouth);

	private static Rig Load(string cut)
	{
		if (Rigs.TryGetValue(cut, out var known)) { Lately.Remove(cut); Lately.Add(cut); return known; }
		var rig = new Rig();
		var path = $"res://assets/art/rigs/{cut}";
		if (ResourceLoader.Exists(path + ".png") && FileAccess.FileExists(path + ".json"))
		{
			using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path + ".json"));
			var r = doc.RootElement;
			Vector2 V(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle());
			rig.Sheet = GD.Load<Texture2D>(path + ".png");
			rig.Scale = r.GetProperty("scale").GetSingle();
			var b = r.GetProperty("box");
			rig.Box = new Rect2(V(b), new Vector2(b[2].GetSingle(), b[3].GetSingle()) - V(b));
			rig.Feet = V(r.GetProperty("feet"));
			if (r.TryGetProperty("mouth", out var mo)) rig.Mouth = V(mo.GetProperty("at"));
			var ids = new List<string>();
			foreach (var p in r.GetProperty("pieces").EnumerateArray()) ids.Add(p.GetProperty("id").GetString()!);
			var pivots = new Dictionary<string, Vector2>();
			foreach (var p in r.GetProperty("pieces").EnumerateArray()) if (p.TryGetProperty("pivot", out var v)) pivots[p.GetProperty("id").GetString()!] = V(v);
			foreach (var p in r.GetProperty("pieces").EnumerateArray())
			{
				var id = p.GetProperty("id").GetString()!;
				var up = p.TryGetProperty("parent", out var q) ? q.GetString()! : "";
				var uv = p.GetProperty("uv");
				rig.Pieces.Add((id, ids.IndexOf(up), V(p.GetProperty("at")), pivots.TryGetValue(id, out var pv) || pivots.TryGetValue(up, out pv) ? pv : rig.Feet,
					new Rect2(V(uv), uv[2].GetSingle(), uv[3].GetSingle()), p.TryGetProperty("hand", out var h) ? V(h) : null,
					p.TryGetProperty("by", out var by) ? by.GetSingle() : 1, p.TryGetProperty("when", out var when) ? when.GetString()! : id == "bottle" ? "held" : ""));
				if (rig.Mouth == Vector2.Zero && id is "open1" or "mouth") rig.Mouth = rig.Pieces[^1].At + rig.Pieces[^1].Uv.Size / rig.Scale / 2;
			}
			if (rig.Mouth == Vector2.Zero) rig.Mouth = new Vector2(rig.Feet.X, rig.Box.Position.Y + rig.Box.Size.Y * 0.2f);
		}
		else
		{
			// nobody has cut this one up yet
			rig.Sheet = Print.Cut(cut) ?? Print.Cut("wc_clerk")!;
			var size = rig.Sheet.GetSize() / 2;
			rig.Box = new Rect2(Vector2.Zero, size);
			rig.Feet = new Vector2(size.X / 2, size.Y - 10);
			rig.Whole = true;
			rig.Mouth = new Vector2(size.X / 2, size.Y * 0.2f);
			rig.Pieces.Add(("whole", -1, Vector2.Zero, rig.Feet, new Rect2(Vector2.Zero, rig.Sheet.GetSize()), null, 1, ""));
		}
		// the sheets of whoever hasn't been in lately are let go of (one that's still on the stage keeps its own)
		if (Rigs.Count >= 20) foreach (var old in Lately.GetRange(0, Lately.Count - 16)) { Rigs.Remove(old); Lately.Remove(old); }
		Lately.Add(cut);
		return Rigs[cut] = rig;
	}

	// ---------- what they can be told to do ----------

	/// <summary>
	/// Walks to a place on the stage, growing or shrinking to <paramref name="tall"/> as they come nearer or go off, and then
	/// does what's next. <paramref name="seconds"/> is as long as it takes for somebody who's in no hurry to be finished.
	/// </summary>
	public void Walk(Vector2 to, float tall, float seconds, Action? then = null)
	{
		_from = Feet; _to = to; _tallFrom = _tall; _tallTo = tall; _went = 0; _stride = 0;
		_takes = Motion.S(seconds);
		// a step is a third of their own height, or thereabouts, and nobody goes anywhere in less than two
		_paces = Math.Clamp(MathF.Round(to.DistanceTo(Feet) / (Math.Max(tall, _tall) * 0.34f)), 2, 14);
		if (Math.Abs(to.X - Feet.X) > 4 && !_rig.Whole) Left = to.X < Feet.X != DrawnLeft;
		var before = _there; _there = null; before?.Invoke();
		_there = then ?? (() => { });
		if (_takes <= 0.01f) Arrive();
	}
	public void Walk(float x, float seconds, Action? then = null) => Walk(new Vector2(x, Feet.Y), _tall, seconds, then);

	/// <summary>One piece of them, by itself, jumps by so much and comes down again: a child who's on his feet for the first time.</summary>
	public void Hop(string piece, Vector2 by, float seconds, Action? then = null)
	{
		if (!_by.TryGetValue(piece, out var p) || Motion.S(seconds) <= 0.01f) { if (_by.TryGetValue(piece, out var q)) { var off = by / _k * new Vector2(Left ? -1 : 1, 1); q.Home += off; q.Now += new Vector3(off.X, off.Y, 0); } then?.Invoke(); return; }
		_hops.Add(new Hopping { Piece = p, By = by / _k * new Vector2(Left ? -1 : 1, 1), Takes = Motion.S(seconds), Then = then });
	}
	private sealed class Hopping { public Piece Piece = null!; public Vector2 By; public float Takes, Went; public Action? Then; }
	private readonly List<Hopping> _hops = new();

	/// <summary>Whatever they were on the way to, they're there.</summary>
	public void Arrive()
	{
		if (_there == null) return;
		Feet = _to;
		Tall = _tallTo;
		var then = _there; _there = null; then();
	}

	/// <summary>One syllable: the mouth opens this far (0 to 1), and is shut again shortly unless there's another.</summary>
	public void Say(float open, double seconds = 0.085)
	{
		_mouth = Math.Clamp(open, 0f, 1f);
		_mouthUntil = _t + seconds;
		if (_by.TryGetValue("head", out var h) && Motion.Now == Motion.Level.All) h.Speed += new Vector3(_rng.RandfRange(-6, 6), 22 * open, _rng.RandfRange(-26, 26) * open);
	}

	/// <summary>Whether they're in the middle of saying something: they use their hands.</summary>
	public bool Talking
	{
		get => _talking;
		set { _talking = value; _gesture = 0; if (!value) _mouthUntil = _t; }
	}

	/// <summary>The hand that they use when they talk: true for the one on the right of the page, false for the left, null for either. The one that's away from the slip.</summary>
	public bool? TalksWith { get; set; }

	public void Look(Vector2 way) { _lookWant = way.LimitLength(1); _nextLook = (float)_t + 2.2f; }

	public void React(Mood mood) { _mood = mood; _moodAt = _t; }

	/// <summary>Puts something in a hand, and holds it out; null takes it away.</summary>
	public void Hold(string? cut, float height = 120, bool left = false)
	{
		// some of them were drawn with a bottle in the hand: it's only there once they have one
		_own = cut?.StartsWith("wc_bottle") == true && _by.ContainsKey("bottle");
		// (an old gentleman's goes in his pocket, and a longshoreman's arm is up already)
		if (_own) { _held = null; _heldLeft = Takes == "_l"; _handUp = Takes == "" ? 0 : 0.35f; return; }
		_held = cut == null ? null : Print.Cut(cut);
		_heldHeight = height / _k;
		_heldLeft = left;
		_handUp = cut == null ? 0 : 1;
	}

	/// <summary>The hand that their own bottle goes in: _l, _r, or neither.</summary>
	private string Takes => _by.TryGetValue("bottle", out var b) && b.Parent >= 0 && _p[b.Parent].Id is var on && (on.StartsWith("fore_") || on.StartsWith("arm_")) ? on[^2..] : "";

	/// <summary>Where a hand is, on the stage: for something to be put in it. The one they'd take a bottle with, if it isn't said which.</summary>
	public Vector2 HandAt(bool? which = null)
	{
		var left = which ?? Takes == "_l";
		var f = _by.GetValueOrDefault(left ? "fore_l" : "fore_r") ?? _by.GetValueOrDefault(left ? "arm_l" : "arm_r");
		var at = f?.Hand is { } h ? f.World * h : _rig.Box.Position + _rig.Box.Size * new Vector2(left ? 0.3f : 0.7f, 0.55f);
		return Position + ToScreen(at);
	}

	private Vector2 ToScreen(Vector2 v)
	{
		var x = (v.X - _rig.Box.Position.X) * _k;
		return new Vector2(Left ? Size.X - x : x, (v.Y - _rig.Box.Position.Y) * _k);
	}

	// ---------- how they do it ----------

	private void Put() => Position = Feet - new Vector2(Size.X / 2, Size.Y);

	public override void _Process(double delta)
	{
		var dt = (float)Math.Min(delta, 0.05);
		_t += dt;
		if (_there != null)
		{
			var was = MathF.Floor(_stride);
			_went = Math.Min(_takes, _went + dt);
			var f = _went / _takes;
			// off at once, and slowing at the end
			var e = f < 0.7f ? f / 0.7f * 0.78f : 0.78f + 0.22f * (1 - (1 - f) * (1 - f) / 0.09f);
			_stride = e * _paces;
			if (MathF.Floor(_stride) > was) Step?.Invoke();
			Feet = _from.Lerp(_to, e);
			Tall = Mathf.Lerp(_tallFrom, _tallTo, e);
			if (f >= 1) Arrive();
		}
		Pose(dt);
		// drawn on twos, as such things are, except when somebody is going somewhere
		if (_there != null || _t - _drawn > 1 / 24.0) { _drawn = _t; QueueRedraw(); }
	}

	private bool OnRight(string id) => _by[id].Pivot.X > _rig.Feet.X != Left;
	/// <summary>An arm of their own (and not a baby's) with nothing to lean on in the hand.</summary>
	private bool Free(string id) => _by.TryGetValue(id, out var p) && p.Shown && Math.Abs(p.By) > 0.3f && p.Parent >= 0 && _p[p.Parent].Id == "torso";

	private void Want(string id, float x = 0, float y = 0, float deg = 0)
	{
		if (_by.TryGetValue(id, out var p)) p.Want += new Vector3(x, y, deg) * p.By;
	}

	private void Pose(float dt)
	{
		foreach (var p in _p) p.Want = new Vector3(p.Home.X, p.Home.Y, 0);
		var t = (float)_t;
		var alive = Motion.Now == Motion.Level.None ? 0f : Math.Min(_life, 1.3f);
		var root = Vector3.Zero;

		// breath, and the weight going from one foot to the other
		var breath = MathF.Sin(t * 1.9f * Math.Max(0.45f, Math.Min(1.5f, _life)) + _phase) * alive;
		Want("torso", 0, -1.3f * breath, 0.35f * MathF.Sin(t * 0.7f + _phase) * alive);
		Want("arm_l", 0, 0, 0.9f * breath); Want("arm_r", 0, 0, -0.9f * breath);
		Want("head", 0, 0, 1.0f * MathF.Sin(t * 0.53f + _phase * 2) * alive);
		if (_rig.Whole) root += new Vector3(0, 0, 0.5f * MathF.Sin(t * 0.8f + _phase) * alive);

		// the eyes
		if (_blink > 0) _blink -= dt;
		else if (t > _nextBlink && _life > 0) { _blink = _life < 0.7f ? 0.34f : 0.13f; _nextBlink = t + (_rng.Randf() < 0.18f ? 0.28f + _blink : _rng.RandfRange(1.8f, 5.5f)); }
		if (t > _nextLook)
		{
			_lookWant = _rng.Randf() < 0.55f ? Vector2.Zero : new Vector2(_rng.RandfRange(-1, 1), _rng.RandfRange(-0.4f, 0.5f));
			_nextLook = t + _rng.RandfRange(1.2f, 4.5f) / Math.Max(0.2f, _life);
		}
		_look = _look.Lerp(_lookWant, 1 - MathF.Exp(-dt * 14));
		Want("pupils", _look.X * 3.2f, _look.Y * 1.8f);
		Want("head", _look.X * 1.6f, 0, _look.X * 1.4f);

		// talking: a hand comes up now and then, and goes down again
		if (_talking && alive > 0)
		{
			_gesture -= dt;
			if (_gesture < -0.9f && _rng.Randf() < dt * 1.3f) { _gesture = _rng.RandfRange(0.7f, 1.6f); _phase += 0.3f; }
			if (_gesture > 0)
			{
				// (the hand is said by the side of the page it's on, whatever the arm is called and whichever way they're turned about;
				// and whoever has a stick in one hand talks with the other)
				var right = Free("arm_r") && (!Free("arm_l") || (TalksWith is { } hand ? OnRight("arm_r") == hand : ((int)(_phase * 10) & 1) == 0));
				var wag = MathF.Sin(t * 9) * 5;
				Want(right ? "arm_r" : "arm_l", 0, 0, right ? -9 : 9);
				Want(right ? "fore_r" : "fore_l", 0, 0, (right ? -1 : 1) * (58 + wag));
			}
			Want("brows", 0, -1.6f * _mouth);
		}
		if (_t > _mouthUntil) _mouth = 0;

		// walking, as a paper man on a stick walks
		if (_there != null)
		{
			var s = MathF.Sin(_stride * MathF.PI);
			root += new Vector3(0, -5.5f * MathF.Abs(s), 3.4f * s + (Left ? -1.4f : 1.4f));
			Want("arm_l", 0, 0, 9 * s); Want("arm_r", 0, 0, 9 * s);
			Want("head", 0, 0, -2.6f * s);
		}
		if (_handUp > 0)
		{
			Want(_heldLeft ? "arm_l" : "arm_r", 0, 0, (_heldLeft ? 8 : -8) * _handUp);
			Want(_heldLeft ? "fore_l" : "fore_r", 0, 0, (_heldLeft ? 74 : -74) * _handUp);
		}
		if (Tremor > 0) { root += new Vector3(Tremor * MathF.Sin(t * 47) / _k * 0.5f, 0, 0); Want("head", Tremor * 0.4f * MathF.Sin(t * 39)); }
		for (var i = _hops.Count - 1; i >= 0; i--)
		{
			var jump = _hops[i];
			jump.Went = Math.Min(jump.Takes, jump.Went + dt);
			var f = jump.Went / jump.Takes;
			jump.Piece.Want += new Vector3(jump.By.X * f, jump.By.Y * f - 26 * MathF.Sin(f * MathF.PI), 9 * MathF.Sin(f * MathF.PI * 2));
			if (f < 1) continue;
			// where it comes down is where it is from now on, and so is whatever's pinned to it (a head, an arm)
			jump.Piece.Home += jump.By;
			_hops.RemoveAt(i);
			jump.Then?.Invoke();
		}
		// (his shadow goes along the ground with him, and doesn't jump)
		if (_by.TryGetValue("child_shadow", out var under) && _by.TryGetValue("child", out var kid)) under.Want = new Vector3(kid.Want.X, 0, 0);
		root += Reaction(t);

		// everything is on a spring, so that a head comes to rest after the shoulders do (in small steps, or a slow frame throws them)
		var steps = Math.Max(1, (int)MathF.Ceiling(dt * 120));
		var h = dt / steps;
		foreach (var p in _p)
		{
			if (p.Id is "pupils" or "lids" or "half" or "half_2" or "open1" or "open2" or "mouth_sad") { p.Now = p.Want; continue; }
			var loose = p.Id is "hat" or "head" || p.Id.StartsWith("arm") || p.Id.StartsWith("fore");
			var stiff = p.Id is "hat" ? 150f : p.Id.StartsWith("fore") ? 130f : 190f;
			var damp = 2 * MathF.Sqrt(stiff) * (loose ? 0.55f : 0.8f);
			for (var i = 0; i < steps; i++)
			{
				p.Speed += ((p.Want - p.Now) * stiff - p.Speed * damp) * h;
				p.Now += p.Speed * h;
			}
		}
		var rootAt = Turn(root, _rig.Feet);
		// (a parent may be drawn after its child: the matrices are made from the top down whatever the order of the paint)
		foreach (var p in _p) p.World = World(p, rootAt);

		_shut = _blink > 0 || _life <= 0 || _mood == Mood.Ill && _t - _moodAt < 1.3 ? 1 : Lids;
		var ill = _mood == Mood.Ill;
		var sad = Sad || _mood is Mood.Sad or Mood.Angry;
		var half = _shut < 0.92f && _by.ContainsKey("half");
		var mouth = _mouth >= 0.6f && _by.ContainsKey("open2") ? "open2" : _mouth > 0.12f && _by.ContainsKey("open1") ? "open1" : sad && _by.ContainsKey("mouth_sad") ? "mouth_sad" : "mouth";
		foreach (var p in _p)
			p.Shown = p.When switch { "held" => _own, "empty" => !_own, "ill" => ill, "well" => !ill, "sad" => sad, "glad" => !sad, _ => true } && p.Id switch
			{
				"lids" => _shut > 0.08f && !half,
				"half" or "half_2" => _shut > 0.08f && half,
				"mouth" or "mouth_sad" or "open1" or "open2" => p.Id == mouth,
				_ => true,
			};
		Want2("stache", _mouth);
	}

	/// <summary>A moustache goes up and down with what's under it.</summary>
	private void Want2(string id, float open) { if (_by.TryGetValue(id, out var p)) p.Speed += new Vector3(0, (-2.2f * open - p.Now.Y) * 2.4f, 0); }

	private Vector3 Reaction(float now)
	{
		if (_mood == Mood.None) return Vector3.Zero;
		var a = (float)(_t - _moodAt);
		var root = Vector3.Zero;
		float Fade(float len) => a < len ? 1 : Math.Max(0, 1 - (a - len) / 0.3f);
		// (at the counter there's the slip on one side of them: the arm on that side doesn't go up behind it)
		float Room(string arm) => TalksWith is { } hand && _by.ContainsKey(arm) && OnRight(arm) != hand ? 0.22f : 1;
		void Arms(float up, float bend) { float l = Room("arm_l"), r = Room("arm_r"); Want("arm_l", 0, 0, up * l); Want("arm_r", 0, 0, -up * r); Want("fore_l", 0, 0, bend * l); Want("fore_r", 0, 0, -bend * r); }
		var f = 0f;
		switch (_mood)
		{
			case Mood.Glad:
				f = Fade(1.0f);
				root = new Vector3(0, -13 * MathF.Abs(MathF.Sin(a * 8.5f)) * f, 0);
				Arms(26 * f, 46 * f); Want("brows", 0, -4 * f); Want("head", 0, -2 * f, MathF.Sin(a * 9) * 3 * f);
				// (whoever grins already only grins)
				if (a < 0.7f && !_by.ContainsKey("smile")) { _mouth = 0.5f; _mouthUntil = _t + 0.05; }
				break;
			case Mood.Laugh:
				f = Fade(1.3f);
				Want("torso", 0, 2.4f * MathF.Sin(a * 26) * f); Want("head", 0, 0, -7 * f); Want("brows", 0, -3 * f); Arms(7 * f, 16 * f);
				if (!_by.ContainsKey("smile")) { _mouth = (0.55f + 0.4f * MathF.Sin(a * 26)) * f; _mouthUntil = _t + 0.05; }
				break;
			case Mood.Sad:
				f = Fade(1.9f);
				Want("head", 0, 9 * f, 8 * f); Want("torso", 0, 4 * f, 1.5f * f); Want("brows", 0, -2 * f); Arms(-5 * f, 0); _look = new Vector2(0, 1);
				break;
			case Mood.Angry:
				f = Fade(1.1f);
				root = new Vector3(1.6f * MathF.Sin(a * 52) * f, 0, 0);
				Want("head", 0, 3 * f, 0); Want("brows", 0, 5 * f); Want("arm_r", 0, 0, -14 * f); Want("fore_r", 0, 0, (-96 + 14 * MathF.Sin(a * 17)) * f);
				break;
			case Mood.Shock:
				f = Fade(0.8f);
				root = new Vector3(0, -16 * MathF.Max(0, MathF.Sin(MathF.Min(a, 0.33f) * 9.5f)), 0);
				Want("brows", 0, -8 * f); Want("hat", 0, -20 * MathF.Max(0, MathF.Sin(MathF.Min(a, 0.45f) * 7)), 6 * f); Arms(22 * f, 30 * f);
				if (a < 0.9f) { _mouth = 1; _mouthUntil = _t + 0.05; }
				break;
			case Mood.Ill:
				f = Fade(1.6f);
				root = new Vector3(1.1f * MathF.Sin(a * 41) * f, 0, 2.6f * MathF.Sin(a * 2.6f) * f);
				Want("head", 0, 7 * f, 9 * MathF.Sin(a * 2.6f) * f);
				break;
			case Mood.Thanks:
				f = Fade(0.9f);
				Want("head", 0, 6 * f * MathF.Max(0, MathF.Sin(a * 5.5f)), 4 * f); Want("brows", 0, -2 * f);
				Want("hat", 0, -17 * f, -8 * f); Want("arm_r", 0, 0, -20 * f); Want("fore_r", 0, 0, -128 * f);
				break;
			case Mood.Refuse:
				f = Fade(0.85f);
				Want("head", 6 * MathF.Sin(a * 15) * f, 0, 3 * MathF.Sin(a * 15) * f); Want("brows", 0, 2.5f * f); Arms(8 * f, 34 * f);
				break;
			case Mood.Bow:
				f = Fade(0.7f);
				Want("torso", 0, 5 * f, 7 * f); Want("head", 0, 9 * f, 10 * f); Want("hat", 0, 0, 0);
				break;
		}
		if (_rig.Whole) root += new Vector3(0, 0, _mood switch { Mood.Sad => 3, Mood.Refuse => 3 * MathF.Sin(a * 15), Mood.Thanks or Mood.Bow => 5, _ => 0 } * f);
		if (f <= 0) _mood = Mood.None;
		return root;
	}

	private static Transform2D Turn(Vector3 v, Vector2 about)
	{
		var r = Mathf.DegToRad(v.Z);
		return new Transform2D(0, about + new Vector2(v.X, v.Y)) * new Transform2D(r, Vector2.Zero) * new Transform2D(0, -about);
	}

	private Transform2D World(Piece p, Transform2D root)
	{
		var own = Turn(p.Now, p.Pivot);
		return p.Id.EndsWith("shadow") ? own : p.Parent >= 0 ? World(_p[p.Parent], root) * own : root * own;
	}

	public override void _Draw()
	{
		// sheet units to the stage, turned about if they're facing the other way
		var view = new Transform2D(new Vector2(Left ? -_k : _k, 0), new Vector2(0, _k), new Vector2(Left ? Size.X + _rig.Box.Position.X * _k : -_rig.Box.Position.X * _k, -_rig.Box.Position.Y * _k));
		// the rim first, of all of them, or it would run between a sleeve and a hand (the shader knows it by the black)
		if (_halo > 0)
			foreach (var p in _p)
				if (p.Shown && !p.Id.EndsWith("shadow") && p.Id is not ("lids" or "half" or "half_2" or "open1" or "open2" or "mouth_sad" or "pupils")) Piece1(p, view, Colors.Black);
		foreach (var p in _p)
		{
			if (!p.Shown) continue;
			Piece1(p, view, Colors.White);
			if (_held != null && p.Hand is { } h && p == Holder)
			{
				// what's held stands up, whatever the arm is doing
				var at = p.World * h;
				var w = _heldHeight * _held.GetWidth() / _held.GetHeight();
				DrawSetTransformMatrix(view);
				DrawTextureRect(_held, new Rect2(at - new Vector2(w / 2, _heldHeight * 0.72f), w, _heldHeight), false);
			}
		}
		DrawSetTransformMatrix(Transform2D.Identity);
	}

	private Piece? Holder => _by.GetValueOrDefault(_heldLeft ? "fore_l" : "fore_r") ?? _by.GetValueOrDefault(_heldLeft ? "arm_l" : "arm_r");

	private void Piece1(Piece p, Transform2D view, Color how)
	{
		var size = p.Uv.Size / _rig.Scale;
		var at = p.At;
		var uv = p.Uv;
		// heavy lids: what hasn't come down yet is up under the brow, and isn't drawn
		if ((p.Id is "lids" or "half" or "half_2") && _shut < 0.999f)
		{
			var up = _rig.Pad + (1 - _shut) * (uv.Size.Y - 2 * _rig.Pad) * 0.92f;
			uv = new Rect2(uv.Position + new Vector2(0, up), uv.Size - new Vector2(0, up));
			size.Y -= up / _rig.Scale;
			at.Y += _rig.Pad / _rig.Scale;
		}
		DrawSetTransformMatrix(view * p.World);
		DrawTextureRectRegion(_rig.Sheet, new Rect2(at, size), uv, how);
	}
}
