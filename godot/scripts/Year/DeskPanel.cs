using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The ones who'd read it, standing about. They're as many as it would bring, more or less, and nobody that anybody knows. Another headline,
/// and they go off to the right, and whoever that one's for comes on from the left; a promise that they believe, and they step nearer.
/// </summary>
internal sealed partial class DeskCrowd : Control
{
	private readonly bool _post;
	private readonly List<Puppet> _on = new();
	private string _for = "";
	private float _near;
	private readonly Random _rng = new(1885);
	private static readonly Dictionary<string, string[]> Who = new()
	{
		["mothers"] = new[] { "wc_mother_b", "wc_mother_c", "wc_seamstress_c" },
		["workers"] = new[] { "wc_longshoreman", "wc_driver", "wc_longshoreman_b" },
		["nerves"] = new[] { "wc_clerk_b", "wc_widow_c", "wc_shopgirl" },
		["cough"] = new[] { "wc_oldman_b", "wc_widow_c", "wc_driver" },
		["everyone"] = new[] { "wc_lady", "wc_longshoreman_b", "wc_clerk_b" },
	};

	public DeskCrowd(bool post)
	{
		_post = post;
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(0, Size.Y - 8, Size.X, 8), new Color(Print.Ink, 0.12f));
		DrawRect(new Rect2(0, Size.Y - 9, Size.X, 1.2f), new Color(Print.Ink, 0.5f));
		if (_saying == null || !IsInstanceValid(_saying)) return;
		// three short strokes, between the two of them
		var at = _saying.Feet + new Vector2(_side * 15, -_saying.Tall * 0.93f);
		var n = (int)(_t * 7) % 3;
		for (var i = 0; i <= n; i++) { var way = Vector2.FromAngle(-MathF.PI / 2 + _side * (0.25f + 0.55f * i)); DrawLine(at + way * 3, at + way * 9, Print.Ink, 1.8f, true); }
	}

	/// <summary>Where the i-th of n stands, and how tall: every other one is a row behind, and farther off.</summary>
	private (Vector2 Feet, float Tall, float Tone) Place(int i, int n)
	{
		var back = n > 3 && i % 2 == 1;
		var tall = Mathf.Lerp(70, 84, _near) * (back ? 0.86f : 1);
		var step = Math.Min(42, (Size.X - 44) / Math.Max(1, n - 1));
		var x = Size.X / 2 + (i - (n - 1) / 2f) * step;
		return (new Vector2(x, Size.Y - (back ? 7 : 2)), tall, back ? 0.62f : 1);
	}

	// whoever hasn't been in yet is sent for, and comes on when they're here: nothing stops while they're fetched
	private readonly List<string> _sent = new();
	private readonly List<Resource> _here = new();
	private (string Audience, int About, float Near)? _then;

	private bool Fetching(string[] who)
	{
		foreach (var cut in who)
			if ($"res://assets/art/rigs/{cut}.png" is var path && !_sent.Contains(path) && ResourceLoader.Exists(path) && !ResourceLoader.HasCached(path) && ResourceLoader.LoadThreadedRequest(path) == Error.Ok) _sent.Add(path);
		return _sent.Count > 0;
	}

	private void Fetched(bool all)
	{
		for (var i = _sent.Count - 1; i >= 0; i--)
		{
			if (!all && ResourceLoader.LoadThreadedGetStatus(_sent[i]) == ResourceLoader.ThreadLoadStatus.InProgress) continue;
			if (ResourceLoader.LoadThreadedGet(_sent[i]) is { } r) _here.Add(r);
			_sent.RemoveAt(i);
		}
		if (_sent.Count > 0 || all || _then is not { } t) return;
		_then = null;
		Set(t.Audience, t.About, t.Near, false);
		_here.Clear();
	}

	public override void _ExitTree() => Fetched(true);

	/// <summary><paramref name="near"/>, from 0 to 1, is how well they believe it.</summary>
	public void Set(string audience, int about, float near, bool now)
	{
		var n = about <= 0 ? 0 : Math.Clamp((int)MathF.Round(about / (_post ? 110f : 4.5f)), 1, 7);
		var who = Who.GetValueOrDefault(audience) ?? Who["everyone"];
		now |= Motion.S(1) <= 0;
		var nearer = near > _near + 0.02f;
		_near = near;
		if (audience != _for)
		{
			// these go off, and those come on
			for (var i = 0; i < _on.Count; i++) Off(_on[i], i, now);
			_on.Clear();
			_for = audience;
		}
		_then = null;
		if (n > 0 && !now && Fetching(who)) { _then = (audience, about, near); return; }
		while (_on.Count > n) { var last = _on[^1]; _on.RemoveAt(_on.Count - 1); Off(last, 0, now); }
		if (_saying != null && !_on.Contains(_saying) || _heard != null && !_on.Contains(_heard)) _saying = _heard = null;
		var was = _on.Count;
		for (var i = was; i < n; i++)
		{
			var (_, tall, tone) = Place(i, n);
			var p = new Puppet(who[i % who.Length], tall, new Vector2(-30 - (i - was) * 30, Size.Y - 2), tone, false);
			_on.Add(p);
			AddChild(p);
		}
		// (the ones at the back are behind)
		foreach (var p in _on.Where((_, i) => n > 3 && i % 2 == 1)) MoveChild(p, 0);
		for (var i = 0; i < n; i++)
		{
			var p = _on[i];
			var (feet, tall, tone) = Place(i, n);
			p.Tone = tone;
			if (now) { p.Walk(feet, tall, 0); p.Left = i % 3 == 1; continue; }
			if (feet.DistanceTo(p.Feet) < 1 && Math.Abs(tall - p.Tall) < 0.6f) continue;
			var k = i;
			p.Walk(feet, tall, i >= was ? 0.34f + 0.05f * (n - 1 - i) : 0.2f, () => p.Left = k % 3 == 1);
		}
		if (nearer && !now && was > 0 && n > 0) _on[_rng.Next(n)].Look(new Vector2(-1, -0.3f));
	}

	private void Off(Puppet p, int i, bool now)
	{
		if (now) { p.QueueFree(); return; }
		p.Walk(new Vector2(Size.X + 50 + 24 * i, p.Feet.Y), p.Tall, 0.3f + 0.03f * i, p.QueueFree);
	}

	/// <summary>They're small, and far off: the tremble of the line is as much smaller. And nobody stands about for long doing nothing.</summary>
	public override void _Process(double delta)
	{
		if (_sent.Count > 0) Fetched(false);
		foreach (var p in GetChildren().OfType<Puppet>()) ((ShaderMaterial)p.Material).SetShaderParameter("amount", 0.55f * 1000 / Math.Max(1, p.Tall));
		if (Motion.Now == Motion.Level.None) return;
		var dt = (float)Math.Min(delta, 0.05);
		_t += dt;
		// they're never quite upright: the weight goes from one foot to the other; and whoever's whispering leans over to do it
		for (var k = 0; k < _on.Count; k++)
		{
			var p = _on[k];
			var lean = p.Walking ? 0 : p == _saying ? _side * 6.5f + 1.2f * MathF.Sin((float)_t * 6) : p == _heard ? _side * -4.5f : 2.1f * MathF.Sin((float)_t * (0.9f + 0.17f * k) + k * 2.1f);
			p.PivotOffset = new Vector2(p.Size.X / 2, p.Size.Y);
			p.RotationDegrees = Mathf.Lerp(p.RotationDegrees, lean, 1 - MathF.Exp(-dt * 9));
		}
		if (_saying != null) QueueRedraw();
		_says -= dt; _word -= dt;
		if (_saying != null && _word < 0 && IsInstanceValid(_saying))
		{
			if (_says < 0) { _saying.Talking = false; _saying = _heard = null; QueueRedraw(); }
			else { _saying.Say(0.3f + 0.6f * (float)_rng.NextDouble()); _word = _rng.NextDouble() < 0.15 ? 0.32f : 0.12f; }
		}
		_next -= dt;
		if (_next > 0) return;
		_next = 0.5f + 0.9f * (float)_rng.NextDouble();
		if (_on.Count == 0 || _on.Any(p => p.Walking)) return;
		var i = _rng.Next(_on.Count);
		var one = _on[i];
		var by = _on.Where(p => p != one).OrderBy(p => Math.Abs(p.Feet.X - one.Feet.X)).FirstOrDefault();
		switch (_rng.Next(8))
		{
			// one of them has something to say about it to whoever's beside him: more, the better they believe it
			case 0 or 1 or 2 when by != null && _saying == null:
				one.Left = by.Feet.X < one.Feet.X; by.Left = !one.Left;
				one.Look(new Vector2(one.Left ? -1 : 1, 0)); by.Look(new Vector2(by.Left ? -1 : 1, 0));
				_saying = one; _heard = by; _side = one.Left ? -1 : 1; one.Talking = true; _says = 1.1f + (float)_rng.NextDouble(); _word = 0;
				by.React(_near > 0.45f ? _rng.Next(3) == 0 ? Mood.Laugh : Mood.Thanks : Mood.Refuse);
				break;
			// two of them change places
			case 6 or 7 when by != null && _saying == null:
			{
				var j = _on.IndexOf(by);
				(_on[i], _on[j]) = (_on[j], _on[i]);
				foreach (var k in new[] { i, j }) { var (feet, tall, tone) = Place(k, _on.Count); var p = _on[k]; p.Walk(feet, tall, 0.8f, () => { p.Tone = tone; p.Left = k % 3 == 1; }); }
				break;
			}
			// or has a look at the page; or gets off the one foot, on to the other; or comes a step nearer to see
			case 3: foreach (var p in _on) p.Look(new Vector2(-1, -0.6f)); one.React(Mood.Shock); break;
			default:
			{
				var (feet, tall, _) = Place(i, _on.Count);
				var to = feet + new Vector2(-9 + 18 * (float)_rng.NextDouble(), 0);
				one.Walk(to, tall, 0.45f, () => one.Left = _rng.Next(2) == 0);
				break;
			}
		}
	}
	private float _next = 0.2f, _says, _word;
	private double _t;
	private Puppet? _saying, _heard;
	private int _side = 1;

	/// <summary>It's so, and one of them takes his hat off to it; it's been read before, and they shake their heads.</summary>
	public void React(Mood mood, int howMany)
	{
		if (Motion.S(1) <= 0) return;
		foreach (var p in _on.OrderBy(_ => _rng.Next()).Take(howMany)) p.React(mood);
	}
}

/// <summary>
/// Whoever's going by, outside, with nothing in the paper to stop for: the street, the weather, and people with somewhere to be. One in
/// three of them slows down, and looks up to where the notice would be, and goes on. (A long way off there are only the poles.)
/// </summary>
internal sealed partial class DeskStreet : Control
{
	private static readonly string[] Town = { "wc_lady", "wc_clerk_b", "wc_widow_c", "wc_longshoreman_b", "wc_shopgirl", "wc_oldman_b" }, Country = { "wc_longshoreman", "wc_mother_b", "wc_driver", "wc_widow_c" };
	private readonly string[] _who;
	private readonly bool _post;
	private readonly Control _far = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore }, _near = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Random _rng = new();
	private readonly List<string> _sent = new();
	private readonly List<Resource> _here = new();
	private float _next;
	private int _went;
	private string? _cut;

	public DeskStreet(bool post, Weather sky, Vector2 size)
	{
		_post = post; _who = post ? Country : Town;
		Size = size;
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		if (!post) AddChild(Cutout.Pic("street_far", -150, -132, 700, 0.34f, 0, 0));
		AddChild(_far); AddChild(_near);
		var falls = Cutout.Sheet("weather", 0, 0, size.X, size.Y);
		falls.Visible = sky.Falls || sky.Sky == Sky.Fog;
		falls.Tell("kind", sky.Snowing ? 1 : sky.Sky == Sky.Rain ? 2 : sky.Sky == Sky.Fog ? 3 : 0);
		falls.Tell("much", sky.Much * 0.8f); falls.Tell("wind", sky.Wind);
		if (!Motion.Boils) falls.Tell("fps", 0.0001f);
		AddChild(falls);
	}

	public override void _Draw()
	{
		var y = Size.Y - 9;
		DrawRect(new Rect2(0, y, Size.X, 9), new Color(Print.Ink, 0.12f));
		DrawRect(new Rect2(0, y, Size.X, 1.4f), new Color(Print.Ink, 0.6f));
		if (!_post) return;
		var ink = new Color(Print.Ink, 0.34f);
		for (var i = 0; i < 4; i++)
		{
			var x = 40 + i * 118f;
			DrawRect(new Rect2(x, 8, 4, y - 8), ink); DrawRect(new Rect2(x - 15, 18, 34, 3), ink); DrawRect(new Rect2(x - 11, 28, 26, 3), ink);
			for (var k = 0; k < 2; k++) DrawPolyline(Enumerable.Range(0, 9).Select(n => new Vector2(x + 2 + n * 14.75f, 18 + k * 10 + 9 * MathF.Sin(n / 8f * MathF.PI))).ToArray(), ink, 1, true);
		}
	}

	public override void _Process(double delta)
	{
		if (!Visible || Motion.Now == Motion.Level.None) return;
		foreach (var p in _far.GetChildren().Concat(_near.GetChildren()).OfType<Puppet>()) ((ShaderMaterial)p.Material).SetShaderParameter("amount", 0.6f * 1000 / Math.Max(1, p.Tall));
		for (var i = _sent.Count - 1; i >= 0; i--)
		{
			if (ResourceLoader.LoadThreadedGetStatus(_sent[i]) == ResourceLoader.ThreadLoadStatus.InProgress) continue;
			if (ResourceLoader.LoadThreadedGet(_sent[i]) is { } r) _here.Add(r);
			_sent.RemoveAt(i);
		}
		_next -= (float)Math.Min(delta, 0.05);
		if (_next > 0 || _sent.Count > 0) return;
		// (each of them is sent for before he's wanted)
		if (_cut is { } cut) { Pass(cut); _here.Clear(); _next = 0.35f + 0.8f * (float)_rng.NextDouble(); }
		_cut = _far.GetChildCount() + _near.GetChildCount() > 5 ? null : _who[_went++ * 5 % _who.Length];
		if (_cut == null) { _next = 0.4f; return; }
		if ($"res://assets/art/rigs/{_cut}.png" is var path && ResourceLoader.Exists(path) && !ResourceLoader.HasCached(path) && ResourceLoader.LoadThreadedRequest(path) == Error.Ok) _sent.Add(path);
	}

	private void Pass(string cut)
	{
		var left = _rng.Next(2) == 0;
		var far = _rng.Next(5) < 2;
		var tall = far ? 84 + 8 * (float)_rng.NextDouble() : 112 + 10 * (float)_rng.NextDouble();
		var y = Size.Y - (far ? 9 : 2);
		// (the first of them are half way along already)
		var from = _went < 4 ? Size.X * (0.12f + 0.25f * _went) : left ? Size.X + 50 : -50;
		var p = new Puppet(cut, tall, new Vector2(from, y), far ? 0.55f : 1, left);
		(far ? _far : _near).AddChild(p);
		var slow = 3.4f + 2 * (float)_rng.NextDouble();
		var to = new Vector2(left ? -54 : Size.X + 54, y);
		void On() => p.Walk(to, tall, slow * Math.Abs(to.X - p.Feet.X) / (Size.X + 100), p.QueueFree);
		if (_rng.Next(3) != 0) { On(); return; }
		var stop = new Vector2(Size.X * (0.3f + 0.4f * (float)_rng.NextDouble()), y);
		p.Walk(stop, tall, slow * Math.Abs(stop.X - from) / (Size.X + 100) + 0.2f, () =>
		{
			p.Look(new Vector2(-0.6f, -1));
			var wait = Cues.On(p);
			wait.Idle = true;
			wait.At(1.2f, On).Go();
		});
	}

	public override void _ExitTree() { foreach (var p in _sent) ResourceLoader.LoadThreadedGet(p); _sent.Clear(); }
}

/// <summary>
/// What the notice will do as it stands: at the left the ones it will bring, how many, and how many of them come back; at the right how well
/// it's believed, and why; and under that whether it's worth it, whether it's so, the talk, and the odds.
/// </summary>
internal sealed partial class DeskPanel : Control
{
	private readonly DeskCrowd _crowd;
	private readonly Label _people, _back, _sum, _belief, _believed, _empty;
	private readonly DeskReasons _why = new();
	private readonly bool _post;
	private float _bar, _barTo, _pop;
	private Control? _does, _net;
	private int _count = -1;
	private string _word = "";
	private float _roll = 1, _rollFrom, _rollTo;
	private const float Split = 210, RuleA = 137;

	private readonly DeskStreet _street;

	public DeskPanel(Rect2 at, bool post, Weather sky)
	{
		_post = post;
		Position = at.Position; Size = at.Size;
		MouseFilter = MouseFilterEnum.Pass;
		MouseExited += () => Pointed?.Invoke("");
		LargePrint.NoFit(this);
		AddChild(_crowd = new DeskCrowd(post) { Position = new Vector2(6, 5), Size = new Vector2(Split - 10, 86) });
		AddChild(_street = new DeskStreet(post, sky, new Vector2(at.Size.X - 4, at.Size.Y - 86)) { Position = new Vector2(2, 84) });
		_people = Kit.Wood("", 20, HorizontalAlignment.Center, wrap: false); _back = Kit.Italic("", 18, HorizontalAlignment.Center, wrap: false);
		_sum = Kit.Roman("", 19, wrap: false); _belief = Kit.Roman("", 18, HorizontalAlignment.Right, wrap: false); _believed = Kit.Wood(T("BELIEVED"), 15, wrap: false);
		_empty = Kit.Italic("", 20, HorizontalAlignment.Center);
		_empty.VerticalAlignment = VerticalAlignment.Center;
		_why.Position = new Vector2(Split + 10, 48); _why.Size = new Vector2(at.Size.X - Split - 20, 86);
		foreach (var l in new Control[] { _people, _back, _sum, _belief, _believed, _empty }) { l.MouseFilter = MouseFilterEnum.Ignore; AddChild(l); }
		AddChild(_why);
	}

	private float W => Size.X;

	/// <summary>What there is to say about whatever's under the hand, for the line that notes go on.</summary>
	public event Action<string>? Pointed;
	private string _pointed = "";
	public override void _GuiInput(InputEvent e)
	{
		if (e is not InputEventMouseMotion m) return;
		var says = "";
		if (_why.Visible && new Rect2(_why.Position, _why.Size).HasPoint(m.Position)) says = _why.At(m.Position - _why.Position);
		foreach (var t in new[] { _does, _net }) if (t is Tickets && new Rect2(t.Position, t.Size).Grow(2).HasPoint(m.Position)) says = t._GetTooltip(m.Position - t.Position);
		if (says == _pointed) return;
		_pointed = says;
		Pointed?.Invoke(says);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Paper);
		DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), Kit.White, false, 2);
		if (_empty.Visible) { DrawRect(new Rect2(2, 82, W - 4, 2), Print.Ink); return; }
		DrawRect(new Rect2(Split, 9, 1.2f, RuleA - 16), Print.Ink);
		DrawRect(new Rect2(10, RuleA, W - 20, 1.6f), Print.Ink);
		// how well it's believed
		var r = new Rect2(Split + 10, 32, W - Split - 22, 13);
		DrawRect(r, Print.Ink);
		var i = r.Grow(-1.8f);
		DrawRect(i, Kit.White);
		DrawRect(new Rect2(i.Position, new Vector2(i.Size.X * Math.Clamp(_bar, 0, 1), i.Size.Y)), Print.Ink);
	}

	public override void _Process(double delta)
	{
		var dt = (float)delta;
		if (_bar != _barTo) { _bar = Motion.S(1) <= 0 || Math.Abs(_bar - _barTo) < 0.004f ? _barTo : Mathf.Lerp(_bar, _barTo, 1 - MathF.Exp(-dt * 11)); QueueRedraw(); }
		if (_roll < 1)
		{
			_roll = Motion.S(1) <= 0 ? 1 : Math.Min(1, _roll + dt / Math.Max(0.01f, Motion.S(0.3f)));
			_people.Text = Counted(_word, (int)MathF.Round(Mathf.Lerp(_rollFrom, _rollTo, Cues.Eased(_roll, Ease.Out))));
		}
		if (_pop > 0) { _pop = Math.Max(0, _pop - dt / 0.16f); _people.PivotOffset = _people.Size / 2; _people.Scale = Vector2.One * (1 + 0.07f * MathF.Sin(_pop * MathF.PI)); }
	}

	/// <summary>The words that the rules have for it, with another figure in the place of theirs while it's counted.</summary>
	private string Counted(string words, int n)
	{
		var to = $"{_rollTo:#,0}";
		return _roll >= 1 || !words.Contains(to) ? words : words.Replace(to, $"{n:#,0}");
	}

	/// <summary>As it stands. <paramref name="says"/> is for when it's to say only one thing: that there's nothing in it yet, or what printing nothing means.</summary>
	public void Set(Desk d, string says, bool now)
	{
		var one = says.Length > 0;
		_empty.Visible = _street.Visible = one;
		_crowd.Visible = _back.Visible = !one;
		foreach (var l in new Control[] { _sum, _belief, _believed, _why }) l.Visible = !one;
		if (d.About != _count || d.Crowd != _word)
		{
			_word = d.Crowd;
			(_rollFrom, _rollTo) = (Math.Max(0, _count), d.About);
			_roll = now || Motion.S(1) <= 0 || _count < 0 ? 1 : 0;
			_pop = _roll < 1 && d.About > _count ? 1 : 0;
			_count = d.About;
			// (it's fitted to the words that it'll end with)
			_people.Text = _word;
			Fit(_people, 6, one ? 6 : 91, one ? W - 12 : Split - 10, 25, LargePrint.Wood(20), 12);
			_people.Text = Counted(_word, (int)_rollFrom);
		}
		_back.Text = d.BackWords;
		Fit(_back, 6, 113, Split - 10, 22, LargePrint.Pick(17, 18, 19), 13);
		_crowd.Set(d.Audience, d.About, d.Belief / 100f, now);
		foreach (var c in new[] { _does, _net }) if (c != null) { RemoveChild(c); c.QueueFree(); }
		_does = _net = null;
		if (one)
		{
			_empty.Text = says;
			// (on one line, if it goes)
			var line = DeskArt.Fit(says, Print.FellIt, W - 24, LargePrint.Pick(19, 20, 21), 12);
			Fit(_empty, 12, 30, W - 24, 50, line >= 16 ? line : LargePrint.Pick(19, 20, 21), 14);
			_barTo = _bar = 0;
			QueueRedraw();
			return;
		}
		_believed.AddThemeFontSizeOverride("font_size", LargePrint.Wood(15));
		_believed.Position = new Vector2(Split + 10, 8); _believed.Size = new Vector2(110, 22);
		_belief.Text = d.BeliefWords;
		Fit(_belief, W - 112, 7, 100, 24, LargePrint.Pick(18, 19, 20), 14);
		_barTo = d.Belief / 100f;
		if (now) _bar = _barTo;
		_why.Set(d.Why);
		// whether it's worth it
		var clears = d.Brings - d.Costs;
		var net = new Tickets(new[] { new Chip("coin", Game.Signed(clears), clears < 0 ? ChipLook.Hurts : ChipLook.Certain, clears < 0 ? T("It costs more than it brings in this month. But some of them come back.") : T("What’s left, when it’s paid for."), null) }, 130);
		net.Position = new Vector2(W - 12 - net.Wide, RuleA + 8);
		net.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(_net = net);
		_sum.Text = d.Sum;
		Fit(_sum, 12, RuleA + 8, W - 34 - net.Wide, 26, LargePrint.Pick(20, 21, 22), 14);
		// what it does besides: whether it's so, the talk, and the odds that somebody dies
		var does = new List<Chip>();
		if (d.Whole || !d.AllSo) does.Add(new Chip(d.AllSo ? "tick" : "", d.AllSo ? T("ALL SO") : T("NOT SO"), d.AllSo ? ChipLook.Certain : ChipLook.Hurts, d.AllSo ? T("There’s nothing in it that isn’t so.") : d.So, null));
		if (!_post) does.AddRange(d.Does);
		AddChild(_does = new Tickets(does, W - 24, 1) { Position = new Vector2(12, RuleA + 40), MouseFilter = MouseFilterEnum.Ignore });
		QueueRedraw();
	}

	private static void Fit(Label l, float x, float y, float w, float h, int from, int least)
	{
		DeskArt.Fit(l, w, h, from, least);
		l.Position = new Vector2(x, y);
		DeskArt.Lay(l, w, h);
	}

	public void React(Mood mood, int howMany) => _crowd.React(mood, howMany);
}

/// <summary>Why it's believed as well as it is: what did the most, first, and what it did.</summary>
internal sealed partial class DeskReasons : Control
{
	private readonly List<Chip> _all = new();
	private readonly List<Label> _said = new();
	private static readonly System.Text.RegularExpressions.Regex Figure = new(@"[+−-]?\d+");

	public DeskReasons() => MouseFilter = MouseFilterEnum.Ignore;

	private static int By(Chip c) => Figure.Match(c.Text) is { Success: true } m && int.TryParse(m.Value.TrimStart('+', '−', '-'), out var n) ? n : 0;

	public void Set(IEnumerable<Chip> why)
	{
		_all.Clear();
		// (words that aren't there are the one thing here that can be put right)
		_all.AddRange(why.OrderByDescending(c => c.Look == ChipLook.Likely ? 16 : By(c)));
		var high = LargePrint.Pick(17f, 17f, 20f);
		var room = (int)(Size.Y / high);
		foreach (var l in _said) { RemoveChild(l); l.QueueFree(); }
		_said.Clear();
		var shown = _all.Count <= room ? _all.Count : room - 1;
		for (var i = 0; i < shown + (shown < _all.Count ? 1 : 0); i++)
		{
			var over = i == shown;
			var l = Kit.Italic(over ? F($"and {Game.Count(_all.Count - shown)} more") : _all[i].Text, 17, wrap: false);
			l.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(l);
			DeskArt.Fit(l, Size.X, 99, LargePrint.Pick(17, 18, 19), 13);
			l.VerticalAlignment = VerticalAlignment.Center;
			l.Position = new Vector2(0, i * high);
			l.Size = new Vector2(Size.X, high);
			_said.Add(l);
		}
		_shown = shown; _high = high;
	}
	private int _shown; private float _high = 17;

	/// <summary>What there is to say about the one that's there.</summary>
	public string At(Vector2 at)
	{
		var i = (int)(at.Y / _high);
		if (i < _shown) return _all[i].Note;
		return i == _shown && _shown < _all.Count ? string.Join(Space, _all.Skip(_shown).Select(c => F($"{c.Text}: {c.Note}"))) : "";
	}
}

/// <summary>What the proprietor knows about it, in pencil, on the proof: written by hand, across the foot of the notice.</summary>
internal sealed partial class DeskPencil : Control
{
	private readonly Label _l = Kit.Italic("", 23, HorizontalAlignment.Center, new Color("45403e"));
	private string _says = "";
	private bool _tick;
	private float _f = 1, _takes = 0.5f;
	public DeskPencil() { MouseFilter = MouseFilterEnum.Ignore; LargePrint.NoFit(this); AddChild(_l); _l.MouseFilter = MouseFilterEnum.Ignore; _l.LabelSettings = null; }

	/// <summary>Under this, on the page: a remark, or a tick if there's none to be made.</summary>
	public void Set(string says, bool tick, Rect2 under, bool now)
	{
		var same = says == _says && tick == _tick;
		_says = says; _tick = tick;
		// (it keeps to the middle column, whatever the notice does)
		const float W = 336;
		Position = new Vector2(210, under.End.Y + 7);
		Size = new Vector2(W, 72); PivotOffset = new Vector2(W / 2, 20);
		_l.Text = says;
		var tall = says.Length == 0 ? 0 : DeskArt.Fit(_l, W - 44, 58, LargePrint.Pick(24, 24, 25), 16);
		_l.Position = new Vector2(30, 6); _l.Size = new Vector2(W - 44, tall);
		_wide = Math.Min(W - 44, DeskArt.Wide(says, Print.FellIt, _l.GetThemeFontSize("font_size")));
		RotationDegrees = says.Length == 0 ? 0 : -1.8f;
		if (!same) { _f = now || Motion.S(1) <= 0 ? 1 : 0; _takes = Math.Clamp(says.Length * 0.016f, 0.22f, 0.8f); if (_f < 1 && (says.Length > 0 || tick)) Sfx.Play("pencil"); }
		Write();
	}
	private float _wide;

	private void Write() { _l.VisibleRatio = _f; QueueRedraw(); }

	public override void _Process(double delta)
	{
		if (_f >= 1) return;
		_f = Math.Min(1, _f + (float)delta / Math.Max(0.01f, Motion.S(_takes)));
		Write();
	}

	public override void _Draw()
	{
		var lead = new Color("45403e", 0.85f);
		var w = Size.X;
		if (_tick)
		{
			var a = new Vector2(w / 2 - 20, 26);
			Icon.Tick(this, a, 34, lead, _f);
			return;
		}
		if (_says.Length == 0) return;
		// a stroke up to what it's about
		var f = Math.Min(1, _f * 2.4f);
		var at = new Vector2(30 + (Size.X - 44 - _wide) / 2 - 8, 12);
		DrawArc(at, 15, MathF.PI * 0.62f, MathF.PI * (0.62f + 0.9f * f), 14, lead, 2, true);
		if (f >= 1) { DrawLine(at + new Vector2(5, -14), at + new Vector2(-4, -17), lead, 2, true); DrawLine(at + new Vector2(5, -14), at + new Vector2(-1, -7), lead, 2, true); }
	}
}
