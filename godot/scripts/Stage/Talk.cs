using System;
using System.Collections.Generic;
using System.Linq;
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
	/// <summary>How fast people talk: 1 is as they say it, 2 is quicker, and 0 is all at once. From the settings.</summary>
	public static float Pace { get; set; } = 1;

	/// <summary>What has just been printed, on any slip: a syllable (or, in Chinese, a character), whether it was said or only told, and who by. For the voices.</summary>
	public static event Action<Talk, string, bool>? Speaking;
	/// <summary>The same, of this slip.</summary>
	public event Action<string, bool>? Said;
	/// <summary>All of it is there.</summary>
	public event Action? Finished;

	private const float Pad = 18, Line = 3;
	/// <summary>Where a slip hangs, and what it must keep above: the cards are under it.</summary>
	public const float Left = 446, Narrow = 488, Wide = 780, Hang = 256, Top = 226, Foot = 528;

	private readonly Label _text;
	private readonly List<Control> _heads = new(), _feet = new();
	private readonly float _left, _top, _foot;
	private readonly float[] _wide;
	private Cues? _say;
	private float _fold = 1;
	private Vector2 _mouth = new(float.NaN, 0);

	/// <summary>Whoever is talking, if there's somebody.</summary>
	public Puppet? Who { get; }
	public string Name_ { get; }
	/// <summary>How fast this one talks, beside anybody else.</summary>
	public float Quick { get; set; } = 1;
	public bool Broad { get; private set; }
	/// <summary>The size of the type that it all went in at.</summary>
	public int TypeSize { get; private set; }
	/// <summary>Set once it has been laid out: how tall it is, and where.</summary>
	public Rect2 Slip { get; private set; }

	/// <param name="name">Who it is, in wood type, or nothing.</param>
	/// <param name="stage">What they look like, in italic, or nothing.</param>
	/// <param name="text">What they say, and what's told of them.</param>
	/// <param name="who">Whose mouth it comes out of.</param>
	/// <param name="notes">Lines under it that are there from the start.</param>
	/// <param name="wide">Whether to be the wide slip in any case.</param>
	public Talk(string name, string stage, string text, Puppet? who, IEnumerable<Label>? notes = null, bool wide = false, float left = Left, float top = Hang, float foot = Foot, float[]? widths = null)
	{
		Who = who; Name_ = name; _left = left; _top = top; _foot = foot;
		_wide = widths ?? (wide ? new[] { Wide } : new[] { Narrow, Wide });
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		// it's laid out for every size of type: nobody is to step it back
		LargePrint.NoFit(this);
		if (name.Length > 0) _heads.Add(Kit.Wood(name, LargePrint.Pick(23, 25, 27)));
		if (stage.Length > 0) _heads.Add(Kit.Italic(stage, LargePrint.Pick(19, 21, 23)));
		_text = Kit.Roman(text, 23);
		_text.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
		// (it's blank until they begin: see Say)
		if (Motion.Now != Motion.Level.None && Pace > 0) _text.VisibleCharacters = 0;
		if (notes != null) _feet.AddRange(notes);
		foreach (var c in _heads) AddChild(c);
		AddChild(_text);
		foreach (var c in _feet) AddChild(c);
		foreach (var c in GetChildren().OfType<Label>()) c.MouseFilter = MouseFilterEnum.Ignore;
	}

	public override void _Ready() => Set();

	private static float Tall(Label l, float w, int size = 0)
	{
		if (size > 0) l.AddThemeFontSizeOverride("font_size", size);
		l.CustomMinimumSize = Vector2.Zero;
		l.Size = new Vector2(w, 8);
		return l.Text.Length == 0 ? 0 : l.GetLineCount() * (l.GetLineHeight() - 2) + 4;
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
			var rest = Pad * 2 - 6 + _heads.Concat(_feet).OfType<Label>().Sum(l => Tall(l, inner) + 5);
			foreach (var s in w == _wide[^1] ? sizes.Concat(new[] { 22, 21, 20, 19, 18, 17 }) : sizes)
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
		void Put(Label l, float h) { l.Position = new Vector2(_left + Pad, at); l.Size = new Vector2(width - Pad * 2, h); at += h + 5; }
		foreach (var l in _heads.OfType<Label>()) Put(l, Tall(l, width - Pad * 2));
		if (_text.Text.Length > 0) Put(_text, body);
		if (_feet.Count > 0) at = Math.Max(at, Slip.End.Y - Pad + 5 - _feet.OfType<Label>().Sum(l => Tall(l, width - Pad * 2) + 5));
		foreach (var l in _feet.OfType<Label>()) Put(l, Tall(l, width - Pad * 2));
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
		r.Size = new Vector2(r.Size.X, Math.Max(10, r.Size.Y * _fold));
		DrawRect(new Rect2(r.Position + new Vector2(5, 6), r.Size), new Color(Print.Ink, 0.16f));
		DrawRect(r, Print.Ink);
		DrawRect(r.Grow(-Line), Kit.White);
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

	private static bool Quotes(char c) => c is '“' or '「' or '『';
	private static bool Unquotes(char c) => c is '”' or '」' or '』';
	private static bool Han(char c) => c is >= '\u3400' and <= '\u9fff';
	private const string Vowels = "aeiouyAEIOUYàèéìòùáíóúäöü";

	private static float Opens(char v) => char.ToLowerInvariant(v) switch { 'a' or 'à' or 'á' or 'ä' => 0.95f, 'o' or 'ò' or 'ó' or 'ö' => 0.78f, 'u' or 'ù' or 'ú' or 'ü' or 'w' => 0.5f, 'i' or 'y' => 0.6f, _ => 0.42f };

	/// <summary>Types it. Until this is called only the name is there. What's returned is the list of it, begun.</summary>
	public Cues Say()
	{
		_say?.Finish();
		var text = _text.Text;
		_text.VisibleCharacters = 0;
		var c = _say = Cues.On(this);
		if (Pace <= 0 || Motion.Now == Motion.Level.None || text.Length == 0) { c.At(0, All); return c.Go(); }
		var pace = Pace * Quick;
		var t = 0f;
		var speech = false;
		var begun = -1;
		var opened = 0f;
		var first = true;
		void Bit(int end)
		{
			if (begun < 0) return;
			var (from, bit, said, open, start) = (begun, text[begun..end], speech, opened, first);
			begun = -1; opened = 0; first = false;
			if (bit.Trim().Length == 0) return;
			c.At(_bitAt, () => Print1(bit, said, open, start));
			_ = from;
		}
		for (var i = 0; i < text.Length; i++)
		{
			var ch = text[i];
			if (Quotes(ch))
			{
				Bit(i); speech = true; first = true;
				c.At(t, () => { if (Alive) Who!.Talking = true; });
			}
			var vowel = Vowels.Contains(ch);
			// a syllable is as much as there is up to the next vowel; in Chinese it's a character
			if (char.IsLetterOrDigit(ch))
			{
				if (speech && (Han(ch) || vowel && begun >= 0 && opened > 0 && !Vowels.Contains(text[i - 1]))) Bit(i);
				if (begun < 0) { begun = i; _bitAt = t; }
				if (vowel || Han(ch)) opened = Math.Max(opened, Han(ch) ? 0.45f + 0.1f * (ch % 6) : Opens(ch));
			}
			else if (ch is not ('’' or '\'')) Bit(i);
			var n = i + 1;
			c.At(t, () => _text.VisibleCharacters = n);
			t += (Han(ch) ? speech ? 1 / 20f : 1 / 60f : speech ? 1 / 58f : 1 / 150f) / pace;
			var last = i == text.Length - 1;
			if (!last && (speech || ch is '.' or '。'))
			{
				var hold = ch switch
				{
					',' or '，' or '、' => 0.07f, '—' or ';' or '；' or ':' or '：' => 0.10f, '.' when text[i + 1] is '.' => 0, '.' or '。' or '!' or '！' => 0.16f, '?' or '？' => 0.16f, '…' => 0.3f, _ => 0,
				};
				if (!speech) hold *= 0.4f;
				if (hold >= 0.15f) first = true;
				if (ch is '?' or '？') c.At(t, () => { if (Alive) Who!.Look(new Vector2(0.6f, -0.8f)); });
				t += hold / pace;
			}
			if (Unquotes(ch)) { Bit(n); speech = false; c.At(t, Hush); }
		}
		Bit(text.Length);
		c.At(t + 0.02f, All);
		return c.Go();
	}

	private float _bitAt;
	private bool Alive => Who != null && IsInstanceValid(Who) && Who.IsInsideTree();

	private void Print1(string bit, bool said, float open, bool start)
	{
		// (nobody hears what has been skipped)
		if (_say is not { Playing: true }) return;
		if (said && Alive)
		{
			var loud = bit.Length > 1 && bit.All(ch => !char.IsLetter(ch) || char.IsUpper(ch)) ? 1.25f : 1;
			Who!.Say(Math.Min(1, open * loud), 0.1);
			if (start) Who.Look(new Vector2(0.7f, 0.1f));
		}
		Said?.Invoke(bit, said);
		Speaking?.Invoke(this, bit, said);
	}

	private void Hush() { if (Alive) { Who!.Say(0, 0); Who.Talking = false; } }

	private void All()
	{
		_text.VisibleCharacters = -1;
		Hush();
		var f = Finished; Finished = null; f?.Invoke();
	}

	/// <summary>Whether they've got to the end of it.</summary>
	public bool Done => _text.VisibleCharacters < 0;

	/// <summary>Folds up to its own top edge, and is gone.</summary>
	public void Fold(float seconds = 0.1f)
	{
		_say?.Finish();
		Who?.Say(0, 0);
		foreach (var l in GetChildren().OfType<Label>()) l.Visible = false;
		var s = Motion.S(seconds);
		if (s <= 0 || !IsInsideTree()) { QueueFree(); return; }
		Cues.On(this).Over(0, seconds, f => { _fold = 1 - f; QueueRedraw(); }, Ease.In).At(seconds, QueueFree).Go();
	}

	/// <summary>Unfolds from it.</summary>
	public Talk Unfold(float seconds = 0.12f)
	{
		if (Motion.S(seconds) <= 0) return this;
		_fold = 0;
		foreach (var l in GetChildren().OfType<Label>()) l.Modulate = new Color(1, 1, 1, 0);
		void Begin() => Cues.On(this).Over(0, seconds, f => { _fold = f; QueueRedraw(); foreach (var l in GetChildren().OfType<Label>()) l.Modulate = new Color(1, 1, 1, f > 0.8f ? 1 : 0); }).Go();
		if (IsInsideTree()) Begin(); else Ready += Begin;
		return this;
	}

	public override void _ExitTree() { if (Alive) { Who!.Say(0, 0); Who.Talking = false; } }
}
