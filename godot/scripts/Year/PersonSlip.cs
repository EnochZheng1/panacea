using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// What the shop knows of somebody, over their head for as long as they're at the counter: what they came with, how far they trust you, how
/// they are, and whether they need it. The same slip, a little narrower, is over whoever's pointed at in the queue.
/// </summary>
public partial class PersonSlip : Control
{
	/// <summary>Where it hangs, over whoever's at the counter.</summary>
	public static readonly Rect2 At = new(40, 62, 384, 104);
	/// <summary>How wide it is over somebody in the queue.</summary>
	public const float Narrow = 310;

	public PersonCard Card { get; private set; }
	private readonly Label _what, _trusts, _word, _is, _body, _needs;
	private float _hearts, _heartsTo, _beat = 1, _boxes, _boxesTo, _shake = 1, _in = 1;
	private int _crack;
	private readonly bool _low;

	public PersonSlip(PersonCard card) : this(card, At.Size.X) => Position = At.Position;

	public PersonSlip(PersonCard card, float wide)
	{
		Card = card;
		// the pointer finds the note, and nothing else stops at it
		MouseFilter = MouseFilterEnum.Stop;
		LargePrint.NoFit(this);
		// (whoever doesn't buy has only the two lines, and so has a stranger)
		Size = CustomMinimumSize = new Vector2(wide, card.Known && (card.Is.Length > 0 || card.Needs.Length > 0) ? At.Size.Y : 58);
		_low = !card.Known;
		Label Line(FontFile font, int size, float x, float top, float w) { var l = Print.Label("", font, size, wrap: false); l.MouseFilter = MouseFilterEnum.Ignore; l.Position = new Vector2(x, top); l.Size = new Vector2(w, 24); l.ClipText = true; AddChild(l); return l; }
		_what = Line(Print.Rye, 17, 12, 4, wide - 20);
		_trusts = Line(Print.FellIt, 19, 12, _low ? 28 : 27, _low ? wide - 20 : 82);
		_word = Line(Print.FellIt, 19, 216, 27, wide - 222);
		_is = Line(Print.FellIt, 19, 12, 51, 82);
		_body = Line(Print.FellIt, 19, 176, 51, wide - 182);
		_needs = Line(Print.FellIt, 19, 12, 75, wide - 20);
		Set(card);
	}

	private void Set(PersonCard c)
	{
		Card = c;
		_what.Text = c.What;
		_trusts.Text = _low ? c.TrustWord : T("trusts you");
		_word.Text = _low ? "" : c.TrustWord;
		_is.Text = _low ? "" : c.Is;
		_body.Text = _low ? "" : c.BodyWord;
		_needs.Text = _low ? "" : c.Needs;
		_heartsTo = c.Hearts + (c.Half ? 0.5f : 0);
		_boxesTo = c.Boxes;
		_hearts = _heartsTo; _boxes = _boxesTo;
		// a word that's too long for its place is set a point smaller
		foreach (var l in new[] { _what, _word, _body, _needs, _trusts })
		{
			var font = l.GetThemeFont("font"); var px = l == _what ? 17 : 19;
			while (px > 15 && font.GetStringSize(l.Text, HorizontalAlignment.Left, -1, px).X > l.Size.X) px--;
			l.AddThemeFontSizeOverride("font_size", px);
		}
		TooltipText = c.Had;
		// (a heart that lands has the slip written again: they've still just had one)
		Just();
		QueueRedraw();
	}

	/// <summary>As it is now, with whatever's different done to it: a heart inked in, or cracked; a box filled.</summary>
	public void Show(PersonCard c)
	{
		var (h, b) = (_hearts, _boxes);
		Set(c);
		if (Motion.S(1) <= 0 || !IsInsideTree()) return;
		if (Math.Abs(h - _heartsTo) > 0.01f) { _hearts = h; _beat = 0; _crack = _heartsTo < h ? -1 : 1; }
		if (Math.Abs(b - _boxesTo) > 0.01f) { _boxes = b; _shake = 0; }
	}

	/// <summary>Something has moved between you, or in them, if it's theirs: a heart from their mouth, or a box.</summary>
	public void Take(Told t, Game g)
	{
		if (!Theirs(t)) return;
		var c = g.CardOf(Card.Who);
		// (the slip may have been written since it happened: it's gone over again all the same)
		if (t.Stat == Stat.Trust)
		{
			var was = Math.Clamp(c.Trust - (int)Math.Round(t.Amount), 0, 10) / 2f;
			if (Math.Abs(was - (c.Hearts + (c.Half ? 0.5f : 0))) > 0.01f) { _hearts = was; Sfx.Play("heart", t.Amount < 0 ? -3 : 0, 0.02f, t.Amount < 0 ? 0.85f : 1); }
		}
		else if (t.Stat == Stat.Body) { _boxes = Math.Clamp(c.Boxes - (int)Math.Round(t.Amount), 0, 4); Sfx.Play("fills"); }
		Show(c);
	}
	public bool Theirs(Told t) => t.Stat is Stat.Trust && t.Who == Card.Who || t.Stat is Stat.Body or Stat.Habit && (t.Who == Card.Who || t.Who == Card.Body);

	/// <summary>They've just been sold one: what the Book had to say of that is out of date.</summary>
	public void Sold() { _justHad = true; Just(); }
	private bool _justHad;
	private void Just()
	{
		if (!_justHad || _needs.Text.Length == 0) return;
		_needs.Text = T("Has just had one of yours.");
		_needs.AddThemeFontSizeOverride("font_size", 19);
	}

	/// <summary>Where a heart, or a box, goes to on the page.</summary>
	public Vector2 Of(Stat stat) => GlobalPosition + (stat == Stat.Trust ? new Vector2(94 + 23 * Math.Min(4, _heartsTo) + 9, 40) : new Vector2(120, 64));

	/// <summary>It's hung up, from the top of the window.</summary>
	public void Drop(Cues c, float t)
	{
		if (Motion.S(1) <= 0) return;
		_in = 0; Visible = false;
		PivotOffset = new Vector2(Size.X / 2, 0);
		c.At(t, () => { if (IsInstanceValid(this)) Visible = true; });
		c.Over(t, 0.24f, f => { if (!IsInstanceValid(this)) return; _in = f; Scale = new Vector2(1, Math.Max(0.02f, f)); }, Ease.Back);
	}

	public override void _Process(double delta)
	{
		if (_beat < 1) { _beat = Math.Min(1, _beat + (float)delta / Math.Max(0.01f, Motion.S(0.5f))); if (_beat >= 1) _hearts = _heartsTo; QueueRedraw(); }
		if (_shake < 1) { _shake = Math.Min(1, _shake + (float)delta / Math.Max(0.01f, Motion.S(0.4f))); if (_shake >= 1) _boxes = _boxesTo; QueueRedraw(); }
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(new Vector2(4, 5), Size), new Color(Print.Ink, 0.2f));
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink);
		DrawRect(new Rect2(Vector2.Zero, Size).Grow(-3), Kit.White);
		if (_low) return;
		var now = Mathf.Lerp(_hearts, _heartsTo, Math.Min(1, _beat * 1.6f));
		for (var i = 0; i < 5; i++)
		{
			var full = Math.Clamp(now - i, 0, 1);
			var moving = _beat < 1 && i >= Math.Min(_hearts, _heartsTo) - 0.5f && i < Math.Max(_hearts, _heartsTo);
			var swell = moving ? 1 + 0.38f * MathF.Sin(_beat * MathF.PI) : 1;
			var at = new Vector2(94 + i * 23, 31);
			if (moving && _crack < 0) at.X += MathF.Sin(_beat * 30) * 2 * (1 - _beat);
			Icon.Heart(this, at, 19, Print.Ink, Kit.White, full, swell);
		}
		if (Card.Key) Key(new Vector2(94 + 5 * 23 + 1 + _word.GetThemeFont("font").GetStringSize(_word.Text, HorizontalAlignment.Left, -1, _word.GetThemeFontSize("font_size")).X + 12, 34));
		if (Card.Is.Length == 0) return;
		var boxes = Mathf.Lerp(_boxes, _boxesTo, _shake);
		for (var i = 0; i < 4; i++)
		{
			var r = new Rect2(95 + i * 19, 56, 15, 15);
			if (_shake < 1 && i >= Math.Min(_boxes, _boxesTo) && i < Math.Max(_boxes, _boxesTo)) r = r.Grow(3 * MathF.Sin(_shake * MathF.PI));
			DrawRect(r, Print.Ink, false, 2);
			var f = Math.Clamp(boxes - i, 0, 1);
			if (f > 0) DrawRect(new Rect2(r.Position.X, r.End.Y - r.Size.Y * f, r.Size.X, r.Size.Y * f), Print.Ink);
		}
	}

	private void Key(Vector2 at)
	{
		DrawArc(at + new Vector2(5, 6), 4.4f, 0, MathF.Tau, 18, Print.Ink, 2.2f, true);
		DrawLine(at + new Vector2(9.4f, 6), at + new Vector2(22, 6), Print.Ink, 2.4f, true);
		DrawLine(at + new Vector2(17, 6), at + new Vector2(17, 11), Print.Ink, 2.2f, true);
		DrawLine(at + new Vector2(21, 6), at + new Vector2(21, 12), Print.Ink, 2.2f, true);
	}
}

/// <summary>Whoever's pointed at in the queue has their slip over them, for as long as they're pointed at.</summary>
public partial class Pointing : Control
{
	private readonly Game _g;
	private readonly Shop _shop;
	private PersonSlip? _slip;
	private string _who = "";
	private double _t;

	public Pointing(Game g, Shop shop) { (_g, _shop) = (g, shop); MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); }

	public override void _Process(double delta)
	{
		var at = GetGlobalMousePosition();
		var on = _shop.Queue.Where(q => IsInstanceValid(q.P) && !q.P.Walking && Math.Abs(at.X - q.P.Feet.X) < 46 && at.Y < q.P.Feet.Y && at.Y > q.P.Feet.Y - q.P.Tall).MinBy(q => Math.Abs(at.X - q.P.Feet.X));
		var who = on?.Who ?? "";
		if (who != _who) { _who = who; _t = 0; _slip?.QueueFree(); _slip = null; return; }
		if (on == null || _slip != null) return;
		// (nobody's asked who they are by a pointer that's only going past)
		if ((_t += delta) < 0.12) return;
		var card = _g.CardOf(who);
		_slip = new PersonSlip(card, PersonSlip.Narrow) { MouseFilter = MouseFilterEnum.Ignore };
		_slip.Position = new Vector2(Math.Clamp(on.P.Feet.X - PersonSlip.Narrow / 2, 446, 1272 - PersonSlip.Narrow), Math.Max(62, Math.Min(118, on.P.Feet.Y - on.P.Tall - _slip.Size.Y - 6)));
		AddChild(_slip);
		var c = Cues.On(_slip);
		c.Idle = true;
		_slip.Drop(c, 0);
		c.Go();
	}
}
