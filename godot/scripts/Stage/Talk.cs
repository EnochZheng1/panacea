using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// The slip somebody talks on. Their name and what they look like are there at once; what they say is typed, at the speed of
/// somebody saying it, and their mouth, head and hands go with it. Only what stands between quotation marks is said: the rest is
/// told, faster, and with the mouth shut. The tail points at whoever's mouth it is.
/// It sets itself: 488 wide if there's room for the words that way, and 780 if there isn't, in the largest type that fits.
/// </summary>
public partial class Talk : Control
{
	/// <summary>All of it is there.</summary>
	public event Action? Finished;

	private const float Pad = 18, Line = 3;
	/// <summary>Where a slip hangs, and what it must keep above: the cards are under it.</summary>
	public const float Left = 446, Narrow = 488, Wide = 780, Hang = 256, Top = 226, Foot = 528;

	private readonly Label _text;
	private readonly List<Label> _heads = new();
	private readonly List<Control> _feet = new();
	private readonly float _left, _top, _foot;
	private readonly float[] _wide;
	private readonly bool _keep;
	/// <summary>The line with a flag on it.</summary>
	private readonly Label? _flag;
	private const float Mast = 20;
	private Cues? _say;
	private float _fold = 1;
	/// <summary>How much of it is let down: till they've begun there's only their name, and what they look like, on a slip that's as high as that.</summary>
	private float _down = 1;
	private float _head;
	private Vector2 _mouth = new(float.NaN, 0);

	/// <summary>Whoever is talking, if there's somebody.</summary>
	public Puppet? Who { get; }
	public string Name_ { get; }
	public bool Broad { get; private set; }
	/// <summary>The size of the type that it all went in at.</summary>
	public int TypeSize { get; private set; }
	/// <summary>Set once it has been laid out: how tall it is, and where.</summary>
	public Rect2 Slip { get; private set; }

	/// <param name="name">Who it is, in wood type, or nothing.</param>
	/// <param name="stage">What they look like, in italic, or nothing.</param>
	/// <param name="text">What they say, and what's told of them.</param>
	/// <param name="who">Whose mouth it comes out of.</param>
	/// <param name="notes">What stands at the foot of it from the start: a line, or a row of tickets.</param>
	/// <param name="because">What was done, and when, that has brought this about: under a small flag.</param>
	/// <param name="keep">Whether to go down in type before going any wider: there's something to be seen beside it.</param>
	/// <param name="wide">Whether to be the wide slip in any case.</param>
	public Talk(string name, string stage, string text, Puppet? who, IEnumerable<Control>? notes = null, bool wide = false, float left = Left, float top = Hang, float foot = Foot, float[]? widths = null, bool keep = false, string? because = null)
	{
		Who = who; Name_ = name; _keep = keep; _left = left; _top = top; _foot = foot;
		_wide = widths ?? (wide ? new[] { Wide } : new[] { Narrow, Wide });
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		// it's laid out for every size of type: nobody is to step it back
		LargePrint.NoFit(this);
		if (name.Length > 0) _heads.Add(Kit.Wood(name, LargePrint.Pick(23, 25, 27)));
		if (stage.Length > 0) _heads.Add(Kit.Italic(stage, LargePrint.Pick(19, 21, 23)));
		if (because != null) { _heads.Add(_flag = Kit.Italic(because, LargePrint.Pick(17, 19, 21))); }
		_text = Kit.Roman(text, 23);
		_text.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
		// (it's blank until they begin: see Say)
		if (Motion.Now != Motion.Level.None) _text.VisibleCharacters = 0;
		if (Motion.Now != Motion.Level.None && _text.Text.Length > 0 && _heads.Count > 0) _down = 0;
		if (notes != null) _feet.AddRange(notes);
		foreach (var c in _heads) AddChild(c);
		AddChild(_text);
		foreach (var c in _feet) AddChild(c);
		foreach (var c in _heads.Append(_text)) c.MouseFilter = MouseFilterEnum.Ignore;
	}

	public override void _Ready() => Set();

	private static float Tall(Label l, float w, int size)
	{
		if (size > 0) l.AddThemeFontSizeOverride("font_size", size);
		l.CustomMinimumSize = Vector2.Zero;
		l.Size = new Vector2(w, 8);
		return l.Text.Length == 0 ? 0 : l.GetLineCount() * (l.GetLineHeight() - 2) + 4;
	}

	private static float Tall(Control c, float w)
	{
		if (c is Label l) return Tall(l, w, 0);
		c.Size = new Vector2(w, 0);
		return Math.Max(c.CustomMinimumSize.Y, c.GetCombinedMinimumSize().Y);
	}

	/// <summary>Finds the width and the type that all of it fits in, and puts everything in its place.</summary>
	private void Set()
	{
		var sizes = LargePrint.Pick(new[] { 23, 22, 21 }, new[] { 25, 23, 21 }, new[] { 27, 25, 23 });
		if (Panacea.Slice.Lang.Code == "zh") sizes = LargePrint.Pick(new[] { 21, 20, 19 }, new[] { 23, 21, 20 }, new[] { 25, 23, 21 });
		var width = _wide[0]; float high = 0, body = 0;
		foreach (var w in _wide)
		{
			width = w;
			var found = false;
			var inner = w - Pad * 2;
			var rest = Pad * 2 - 6 + _heads.Sum(l => Tall(l, inner - (l == _flag ? Mast : 0), 0) + 5) + _feet.Sum(c => Tall(c, inner) + 5);
			foreach (var s in w == _wide[^1] ? sizes.Concat(new[] { 22, 21, 20, 19, 18, 17 }) : _keep ? sizes.Concat(new[] { 20, 19 }) : sizes)
			{
				body = Tall(_text, inner, s);
				TypeSize = s;
				high = rest + body;
				if (_foot - high >= Math.Min(_top, Top)) { found = true; break; }
			}
			if (found) break;
		}
		Broad = width >= Wide;
		// a word or two is a slip all the same
		var least = 104f;
		var y = Math.Min(_top, _foot - Math.Max(least, high));
		Slip = new Rect2(_left, y, width, Math.Max(least, high));
		var at = y + Pad - 5;
		void Put(Control l, float h) { l.Position = new Vector2(_left + Pad, at); l.Size = new Vector2(width - Pad * 2, h); at += h + 5; }
		foreach (var l in _heads)
		{
			var to = l == _flag ? Mast : 0;
			var h = Tall(l, width - Pad * 2 - to, 0);
			Put(l, h);
			l.Position += new Vector2(to, 0); l.Size -= new Vector2(to, 0);
		}
		_head = at + Pad - 8 - y;
		if (_text.Text.Length > 0) Put(_text, body);
		if (_feet.Count > 0) at = Math.Max(at, Slip.End.Y - Pad + 5 - _feet.Sum(c => Tall(c, width - Pad * 2) + 5));
		foreach (var c in _feet) { Put(c, Tall(c, width - Pad * 2)); c.Visible = _down > 0.9f; }
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		// the tail follows the mouth, if it has gone anywhere
		if (Who == null || !IsInstanceValid(Who) || !Who.IsInsideTree()) return;
		var at = Who.GetGlobalTransform() * (Who.Mouth - Who.Position);
		if (float.IsNaN(_mouth.X) || at.DistanceTo(_mouth) > 3) { _mouth = float.IsNaN(_mouth.X) || Who.Walking ? at : _mouth.Lerp(at, 0.5f); QueueRedraw(); }
	}

	public override void _Draw()
	{
		var r = Slip;
		if (_fold < 0.02f) return;
		r.Size = new Vector2(r.Size.X, Math.Max(10, Mathf.Lerp(Math.Min(_head, r.Size.Y), r.Size.Y, _down) * _fold));
		DrawRect(new Rect2(r.Position + new Vector2(5, 6), r.Size), new Color(Print.Ink, 0.16f));
		DrawRect(r, Print.Ink);
		DrawRect(r.Grow(-Line), Kit.White);
		if (_flag != null && _fold > 0.9f)
		{
			var m = _flag.Position + new Vector2(-15, 4);
			DrawRect(new Rect2(m, new Vector2(1.8f, 16)), Print.Ink);
			DrawColoredPolygon(new[] { m, m + new Vector2(13, 4.5f), m + new Vector2(0, 9) }, Print.Ink);
		}
		if (Who == null || float.IsNaN(_mouth.X) || _fold < 0.9f) return;
		// from the side that they're on
		var onLeft = _mouth.X < r.GetCenter().X;
		var x = onLeft ? r.Position.X : r.End.X;
		var y = Math.Clamp(_mouth.Y + 6, r.Position.Y + 26, r.End.Y - 26);
		var to = new Vector2(_mouth.X, _mouth.Y) - new Vector2(x, y);
		var len = Math.Min(38, Math.Max(16, Math.Abs(to.X) - 58));
		var tip = new Vector2(x, y) + to.Normalized() * len;
		if (onLeft ? tip.X > x - 8 : tip.X < x + 8) return;
		var into = onLeft ? Line : -Line;
		DrawColoredPolygon(new[] { new Vector2(x + into + 1 * Math.Sign(into), y - 13), new Vector2(x + into + 1 * Math.Sign(into), y + 13), tip }, Kit.White);
		DrawPolyline(new[] { new Vector2(x + into / 2, y - 14), tip, new Vector2(x + into / 2, y + 14) }, Print.Ink, Line, true);
	}

	// ---------- saying it ----------

	/// <summary>
	/// Prints it, a letter at a time, with the mouth and the hands going: by the voice's own timetable if there's one, and by the
	/// clock if there isn't. Until this is called only the name is there. What's returned is the list of it, begun.
	/// </summary>
	public Cues Say(Task<Timing>? line = null)
	{
		_say?.Finish();
		if (_down < 1) Cues.On(this).Over(0, 0.12f, f => { _down = f; foreach (var c in _feet) c.Visible = f > 0.9f; QueueRedraw(); }).Go();
		return _say = Type(this, _text, Who, line, n => Quoted(_text.Text, n), All);
	}

	/// <summary>
	/// Types any words there are, in somebody's voice, with their mouth going: for a label that isn't on a slip. <paramref name="aloud"/>
	/// says, by how many characters are up, whether it's being said or only told; it's all said, without it.
	/// </summary>
	public static Cues Type(Node on, Label label, Puppet? who, Task<Timing>? line, Func<int, bool>? aloud = null, Action? end = null)
	{
		var c = Cues.On(on);
		var text = label.Text;
		bool Alive() => who != null && IsInstanceValid(who) && who.IsInsideTree();
		void All()
		{
			if (IsInstanceValid(label)) label.VisibleCharacters = -1;
			if (Alive()) { who!.Say(0, 0); who.Talking = false; }
			end?.Invoke();
		}
		if (Motion.Now == Motion.Level.None || text.Length == 0) { c.At(0, All); return c.Go(); }
		// (all of it has its place from the start: nothing under it moves down as it's said)
		label.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
		label.VisibleCharacters = 0;
		Timing? by = null;
		var begun = 0f; var shown = 0; var was = 0f; var talking = false;
		c.Until(0, t =>
		{
			if (!IsInstanceValid(label)) return true;
			if (by == null)
			{
				// it's worked out while they walk up. If it isn't ready by now they begin without it
				if (line is { IsCompleted: false } && t < 0.6f) return false;
				by = line is { IsCompletedSuccessfully: true } ? line.Result : Timing.Of(text);
				begun = t;
				Heard.Begin(by);
			}
			var now = Heard.Now;
			if (now < 0) now = t - begun;
			while (shown < by.At.Length && by.At[shown] <= now) shown++;
			label.VisibleCharacters = shown;
			if (Alive())
			{
				var m = (int)(now * 100);
				var open = m >= 0 && m < by.Mouth.Length ? by.Mouth[m] / 255f : 0;
				var said = aloud?.Invoke(shown) ?? true;
				if (said != talking) { talking = said; who!.Talking = said; if (said) who.Look(new Vector2(0.7f, 0.1f)); }
				if (open > 0.12f && Math.Abs(open - was) > 0.07f) who!.Say(open, 0.1);
				was = open;
			}
			return now >= by.Seconds;
		}, () => { if (by != null) Heard.Stop(); All(); });
		return c.Go();
	}

	/// <summary>Whether what's being printed is being said, or only told.</summary>
	private static bool Quoted(string text, int at)
	{
		for (var i = Math.Min(at, text.Length) - 1; i >= 0; i--) { if (Timing.Unquotes(text[i])) return false; if (Timing.Quotes(text[i])) return true; }
		return false;
	}

	private bool Alive => Who != null && IsInstanceValid(Who) && Who.IsInsideTree();

	private void All()
	{
		_text.VisibleCharacters = -1;
		if (Alive) { Who!.Say(0, 0); Who.Talking = false; }
		var f = Finished; Finished = null; f?.Invoke();
	}

	/// <summary>Whether they've got to the end of it.</summary>
	public bool Done => _text.VisibleCharacters < 0;

	/// <summary>Folds up to its own top edge, and is gone.</summary>
	public void Fold(float seconds = 0.1f)
	{
		_say?.Finish();
		Who?.Say(0, 0);
		foreach (var l in GetChildren().OfType<Control>()) l.Visible = false;
		var s = Motion.S(seconds);
		if (s <= 0 || !IsInsideTree()) { QueueFree(); return; }
		Cues.On(this).Over(0, seconds, f => { _fold = 1 - f; QueueRedraw(); }, Ease.In).At(seconds, QueueFree).Go();
	}

	/// <summary>Unfolds from it.</summary>
	public Talk Unfold(float seconds = 0.12f)
	{
		if (Motion.S(seconds) <= 0) return this;
		_fold = 0;
		foreach (var l in GetChildren().OfType<Control>()) l.Modulate = new Color(1, 1, 1, 0);
		void Begin() => Cues.On(this).Over(0, seconds, f => { _fold = f; QueueRedraw(); foreach (var l in GetChildren().OfType<Control>()) l.Modulate = new Color(1, 1, 1, f > 0.8f ? 1 : 0); }).Go();
		if (IsInsideTree()) Begin(); else Ready += Begin;
		return this;
	}

	public override void _ExitTree() { if (Alive) { Who!.Say(0, 0); Who.Talking = false; } }
}
