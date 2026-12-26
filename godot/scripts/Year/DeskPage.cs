using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>What's in the frame: a part of a notice, or the whole of one.</summary>
public sealed record DeskCopy(string Remedy, string? Head, string? Claim, string? Quote, int Size)
{
	public string? Of(string kind) => kind switch { "headline" => Head, "claim" => Claim, _ => Quote };
	public DeskCopy With(string kind, string? id) => kind switch { "headline" => this with { Head = id }, "claim" => this with { Claim = id }, _ => this with { Quote = id } };
	public Copy? Whole => Head == null || Claim == null ? null : new Copy(Remedy, Head, Claim, Quote, Size);
}

/// <summary>
/// The notice, on the page: set by hand, and set again as it's changed. When a line goes in, a hole opens for it and whatever's under it moves
/// down; when it's a larger size the rules slide out. What's printed in it is always still, and always black.
/// </summary>
internal sealed partial class DeskNotice : Control
{
	private sealed class Part
	{
		public Control C = null!;
		public Rect2 From, To;
		public bool On;
	}

	/// <summary>How wide each size is on the page, and where its left side is; what its headline is set in, at the most; how much larger the rest is; and how tall its picture would like to be.</summary>
	private static readonly (float X, float W, int Head, int Lines, float Type, float Pic)[] Lay = { (202, 268, 31, 3, 0.82f, 138), (202, 352, 42, 3, 1, 252), (202, 540, 58, 2, 1.3f, 312) };
	public const float Top = 72;
	/// <summary>How far down the page it may come.</summary>
	private readonly float _most;

	private readonly Game _g;
	private readonly Label _head, _claim, _quote, _signed, _name, _terms;
	private readonly TextureRect _pic;
	private readonly Dictionary<string, Part> _parts = new();
	private readonly HashSet<string> _holes = new();
	private Rect2 _frameFrom, _frameTo;
	private float _f = 1, _pad = 14, _ruleA, _ruleB, _ruleAFrom, _ruleBFrom, _takes = 0.18f;
	private string _cut = "";
	private bool _set;
	public DeskCopy Now { get; private set; } = new("panacea", null, null, null, 0);

	public DeskNotice(Game g, float most)
	{
		_g = g; _most = most;
		MouseFilter = MouseFilterEnum.Ignore;
		var c = HorizontalAlignment.Center;
		_head = Kit.Wood("", 30, c); _claim = Kit.Wood("", 20, c); _quote = Kit.Italic("", 20, c); _signed = Kit.Roman("", 16, c); _name = Kit.Wood("", 20, c); _terms = Kit.Roman("", 17, c);
		_pic = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore };
		foreach (var (id, ctl) in new (string, Control)[] { ("headline", _head), ("pic", _pic), ("claim", _claim), ("quote", _quote), ("signed", _signed), ("name", _name), ("terms", _terms) })
		{
			ctl.MouseFilter = MouseFilterEnum.Ignore;
			_parts[id] = new Part { C = ctl };
			AddChild(ctl);
		}
	}

	/// <summary>Where its foot is, just now.</summary>
	public float Foot => Frame.End.Y;
	public Rect2 Frame => new(_frameFrom.Position.Lerp(_frameTo.Position, Eased), _frameFrom.Size.Lerp(_frameTo.Size, Eased));
	/// <summary>Where its foot is going to be.</summary>
	public Rect2 Will => _frameTo;
	private float Eased => Cues.Eased(_f, Ease.Out);

	/// <summary>Where a line is, or is going to be, on this page.</summary>
	public Rect2 At(string kind) => _parts[kind].To;
	/// <summary>The type it's set in.</summary>
	public int TypeOf(string kind) => ((Label)_parts[kind].C).GetThemeFontSize("font_size");

	/// <summary>There's a hole for it, and it's on its way.</summary>
	public void Hole(string kind) { _holes.Add(kind); Seen(); }
	/// <summary>It's home.</summary>
	public void Home(string kind) { if (_holes.Remove(kind)) Seen(); }

	private void Seen()
	{
		foreach (var (id, p) in _parts) p.C.Visible = p.On && !_holes.Contains(id == "signed" ? "quote" : id) && !(id == "pic" && _holes.Contains("headline") && _pic.Texture == null);
		QueueRedraw();
	}

	public void Set(DeskCopy copy, bool now)
	{
		Now = copy;
		var (x, w, headMost, lines, type, pic) = Lay[Math.Clamp(copy.Size, 0, 2)];
		var soft = new Color(Print.Ink, 0.55f);
		string? L(string? id) => id == null ? null : _g.LineText(_g.C.LineBy[id]);
		void Say(Label l, string? text, string or, FontFile face, FontFile orFace)
		{
			l.Text = text ?? or;
			l.AddThemeFontOverride("font", text != null ? face : orFace);
			l.AddThemeColorOverride("font_color", text != null ? Print.Ink : soft);
		}
		Say(_head, L(copy.Head), T("Your headline"), Print.Rye, Print.FellIt);
		Say(_claim, L(copy.Claim)?.ToUpperInvariant(), T("What you promise"), Print.Rye, Print.FellIt);
		var q = copy.Quote == null ? null : _g.C.LineBy[copy.Quote];
		_quote.Text = q == null ? "" : $"“{_g.LineText(q)}”";
		_signed.Text = q == null ? "" : "—" + q.Signed;
		var r = _g.Remedy(copy.Remedy);
		_name.Text = r?.Name.ToUpperInvariant() ?? "";
		_terms.Text = r == null ? "" : Notice.Terms(_g, r);
		var h = copy.Head == null ? null : _g.C.LineBy[copy.Head];
		var cut = Notice.CutOf(h == null || h.Audience == "" ? "everyone" : h.Audience, copy.Head, copy.Remedy);
		if (cut != _cut) { _cut = cut; _pic.Texture = Print.Cut(cut) ?? Print.Cut("wc_clerk")!; }

		// the headline as large as goes in so many lines; the rest by the size of the notice; and the picture gives way
		_pad = copy.Size == 0 ? 14 : 18;
		var inner = w - 2 * _pad;
		int S(float px) => LargePrint.Size((int)MathF.Round(px * type));
		int R(float px) => Math.Max(14, LargePrint.Wood((int)MathF.Round(px * type)));
		var gap = 6 + 3 * type;
		float hh = 0, ch = 0, qh = 0, sh = 0, nh = 0, th = 0, high = pic;
		for (var less = 0; less < 14; less++)
		{
			hh = copy.Head == null ? DeskArt.Tall(_head, inner, S(23)) : Lines(_head, inner, headMost - less * 2, 17, lines, L(copy.Head));
			ch = copy.Claim == null ? DeskArt.Tall(_claim, inner, S(20)) : Lines(_claim, inner, R(20 - less * 0.4f), 13, 3);
			qh = q == null ? 0 : DeskArt.Tall(_quote, inner, Math.Max(16, S(20 - less * 0.4f)));
			sh = q == null ? 0 : DeskArt.Tall(_signed, inner, Math.Max(15, S(16)));
			nh = Lines(_name, inner, R(19 - less * 0.3f), 13, 2);
			th = DeskArt.Tall(_terms, inner, Math.Max(15, S(16.5f - less * 0.2f)));
			var rest = 2 * (_pad - 4) + hh + ch + qh + sh + nh + th + gap * (q == null ? 7 : 8);
			high = Math.Min(pic - (q != null ? 34 * type : 0), _most - Top - rest);
			if (high >= pic * 0.42f) break;
		}
		high = Math.Max(60, high);

		var y = Top + _pad - 2;
		foreach (var p in _parts.Values) p.From = _set ? Now_(p) : p.To;
		(_frameFrom, _ruleAFrom, _ruleBFrom) = (Frame, Mathf.Lerp(_ruleAFrom, _ruleA, Eased), Mathf.Lerp(_ruleBFrom, _ruleB, Eased));
		void Put(string id, float tall, bool on = true)
		{
			var p = _parts[id];
			var fresh = on && !p.On;
			p.On = on;
			p.To = new Rect2(x + _pad, y, inner, tall);
			// (what's new comes up where it belongs, and doesn't slide in from nowhere)
			if (fresh || !_set) p.From = p.To;
			if (on) y += tall + gap;
		}
		Put("headline", hh);
		_ruleA = y - gap / 2 + 1; y += gap * 0.4f;
		Put("pic", high);
		Put("claim", ch);
		Put("quote", qh, q != null); if (q != null) y -= gap * 0.7f;
		Put("signed", sh, q != null);
		_ruleB = y - gap / 2 + 1; y += gap * 0.4f;
		Put("name", nh); y -= gap * 0.6f;
		Put("terms", th);
		_frameTo = new Rect2(x, Top, w, y - gap + _pad - 2 - Top);
		if (!_set || now || Motion.S(1) <= 0) { _f = 1; if (!_set) (_frameFrom, _ruleAFrom, _ruleBFrom) = (_frameTo, _ruleA, _ruleB); }
		else { _f = 0; _takes = Math.Max(0.01f, Motion.S(0.18f)); }
		_set = true;
		Seen();
		Lie();
	}

	private Rect2 Now_(Part p) => new(p.From.Position.Lerp(p.To.Position, Eased), p.From.Size.Lerp(p.To.Size, Eased));

	/// <summary>In the largest type that goes in so many lines; and, if it's a headline, broken at its comma.</summary>
	private static float Lines(Label l, float w, int from, int least, int lines, string? headline = null)
	{
		var font = l.GetThemeFont("font");
		// (it's set a good deal smaller, or has a line more, sooner than be broken in the wrong place)
		if (headline != null && DeskArt.Breaths(headline).Any())
			foreach (var most in new[] { lines, lines + 1 })
			for (var s = Math.Max(least, from); s >= Math.Max(least, from * 0.6f); s--)
			{
				var text = DeskArt.Breathe(headline, font, s, w, most);
				if (DeskArt.Wide(text, font, s) > w && !text.Contains('\n') || DeskArt.Set(text, font, s, w).Lines > most || DeskArt.Broken(text, font, s, w)) continue;
				l.Text = text;
				return DeskArt.Tall(l, w, s);
			}
		for (var s = Math.Max(least, from); ; s--)
		{
			if (headline != null) l.Text = DeskArt.Breathe(headline, font, s, w, lines);
			var tall = DeskArt.Tall(l, w, s);
			if (s <= least || DeskArt.Set(l.Text, font, s, w).Lines <= lines && !DeskArt.Broken(l.Text, font, s, w)) return tall;
		}
	}

	private void Lie()
	{
		foreach (var p in _parts.Values)
		{
			var r = Now_(p);
			// (type isn't stretched: it's put where it's going to be, at the width that it's set to)
			p.C.Position = p.C is Label ? new Vector2(r.GetCenter().X - p.To.Size.X / 2, r.Position.Y) : r.Position;
			if (p.C is Label l) DeskArt.Lay(l, p.To.Size.X, p.To.Size.Y); else p.C.Size = r.Size;
		}
		QueueRedraw();
	}

	public event Action? Moved;

	public override void _Process(double delta)
	{
		if (_f >= 1) return;
		_f = Math.Min(1, _f + (float)delta / _takes);
		Lie();
		Moved?.Invoke();
	}

	public override void _Draw()
	{
		var r = Frame;
		var line = Now.Size == 0 ? 3f : 4f;
		DrawRect(r, Print.Ink);
		DrawRect(r.Grow(-line), Kit.White);
		void Rule(float y, float thick) => DrawRect(new Rect2(r.Position.X + _pad * 0.7f, y, r.Size.X - _pad * 1.4f, thick), Print.Ink);
		Rule(Mathf.Lerp(_ruleAFrom, _ruleA, Eased), 2);
		Rule(Mathf.Lerp(_ruleBFrom, _ruleB, Eased), 1.4f);
		// where there's nothing yet, or it's on its way: an empty place, the size of a line
		foreach (var id in new[] { "headline", "claim", "quote" })
		{
			var p = _parts[id];
			var empty = _holes.Contains(id) || id != "quote" && Now.Of(id) == null;
			if (!p.On || !empty) continue;
			var h = Now_(p).Grow(2);
			DrawRect(h, new Color(Print.Ink, 0.07f));
			if (Now.Of(id) == null) Dash(h);
		}
	}

	private void Dash(Rect2 r)
	{
		var ink = new Color(Print.Ink, 0.5f);
		for (var x = r.Position.X; x < r.End.X; x += 9) { var w = Math.Min(5, r.End.X - x); DrawRect(new Rect2(x, r.Position.Y, w, 1.2f), ink); DrawRect(new Rect2(x, r.End.Y - 1.2f, w, 1.2f), ink); }
		for (var y = r.Position.Y; y < r.End.Y; y += 9) { var h = Math.Min(5, r.End.Y - y); DrawRect(new Rect2(r.Position.X, y, 1.2f, h), ink); DrawRect(new Rect2(r.End.X - 1.2f, y, 1.2f, h), ink); }
	}
}

/// <summary>
/// Next edition's page, as it stands on the stone and as it comes off the press: last month's dead down the left of it, the coroner and another
/// shop's notice down the right, and yours in the middle; and if you take half the page, the coroner goes to the foot of it.
/// </summary>
internal sealed partial class DeskPage : Control
{
	public const float W = 760;
	private readonly float _h;
	public DeskNotice? Notice { get; }
	private readonly Control _right = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly DeskGreek _under, _beside;
	/// <summary>A word more of whatever's under the notice.</summary>
	public void Another() { if (_under.Words < 900) _under.Words++; }
	private float _slid;
	private readonly DeskLight? _light;
	private readonly Rect2[] _words = new Rect2[2];
	private readonly Vector4[] _holes = new Vector4[10];
	private void Hole(int i, float x, float y, float right, float foot) { _holes[i] = new Vector4(x, y, right, foot); if (_light != null) _holes.CopyTo(_light.Holes, 0); }
	/// <summary>How far down under the notice something has been written.</summary>
	public float Remark { get; set; }
	public void Written(float high) { Remark = high; Slide(); }

	/// <summary>The papers that the notice goes to when it is for people who will never see the shop: the top one of the pile.</summary>
	private static readonly string[] Country = { N("THE LOUP CITY LANTERN"), N("THE ALTOONA PLAIN TALKER"), N("THE CHILLICOTHE WEEKLY EAGLE"), N("THE PAINTED POST TIMES") };
	/// <summary>And what else is in it.</summary>
	private static readonly string[] Local =
	{
		N("STRAYED.—A red cow, from the schoolhouse. She knows the way."),
		N("FOUND.—A gentleman’s teeth, on the bandstand. They may be had by describing them."),
		N("LOST.—Between the church and the hotel, a Sunday hat. No questions."),
		N("NOTICE.—I am not dead, as stated. E. Pickering."),
	};

	/// <summary><paramref name="month"/> is the month that it's for, and <paramref name="space"/> whether there's a notice in it at all.</summary>
	public DeskPage(Game g, float high, float most, bool space = true, bool lit = false)
	{
		DeskGreek Type(int seed) => new(seed);
		(_under, _beside) = (Type(11), Type(12));
		// (what's under the notice is still being set)
		if (lit) _under.Words = 46;
		_h = high;
		Size = CustomMinimumSize = new Vector2(W, high);
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		LargePrint.NoFit(this);
		var post = g.Year == 1887;
		var at = Math.Clamp((g.S.Month - Game.First87) / 3, 0, 3);
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var name = Kit.Wood(post ? T(Country[at]) : T("THE BOWERY GAZETTE"), 44, HorizontalAlignment.Center, wrap: false);
		name.AddThemeFontSizeOverride("font_size", DeskArt.Fit(name.Text, Print.Rye, W - 60, 43, 20));
		name.VerticalAlignment = VerticalAlignment.Center;
		AddChild(Put(name, 10, 0, W - 20, 52));
		AddChild(Put(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 18, 53, W - 36, 5));
		AddChild(Put(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 18, 61, W - 36, 1.6f));

		// the left: the dead of the last edition, beside the notice. (A country paper has its own, and nobody here has heard of them)
		var y = DeskNotice.Top;
		Label Head(Control on, string text, float x, float top, float w, int size)
		{
			var l = Kit.Wood(text, size, HorizontalAlignment.Center, wrap: false);
			l.AddThemeFontSizeOverride("font_size", DeskArt.Fit(text, Print.Rye, w, LargePrint.Wood(size), 12));
			on.AddChild(Put(l, x, top, w, 24));
			return l;
		}
		Hole(0, 0, 0, W, 60);
		Head(this, post ? T("HOGS AND CORN.") : T("DEATHS."), 18, y, 170, 18);
		var from = y;
		y += 30;
		foreach (var d in g.S.Deaths.Where(d => !post && d.Month == g.S.Month - g.Step).Take(5))
		{
			var l = Kit.Roman(d.Name + Dot, 17);
			AddChild(l);
			var tall = DeskArt.Tall(l, 170, LargePrint.Size(17));
			Put(l, 18, y, 170, tall);
			y += tall + 5;
		}
		Hole(1, 26, from, 180, y - 6);
		var some = Math.Max(46, 214 - y);
		AddChild(Put(Type(3), 18, y + 3, 170, some));
		y += some + 14;
		// (in a bad month there's no room for it over the compositor's hat)
		var personal = !lit || y < 372;
		if (personal) { Head(this, T("PERSONAL."), 18, y, 170, 18); Hole(2, 40, y, 168, y + 24); y += 30; }
		AddChild(Put(Type(4), 18, y, 170, _h - y));

		// the right
		AddChild(Put(_right, 566, 0, 176, _h));
		var ry = DeskNotice.Top;
		Head(_right, post ? T("AT THE GRANGE.") : T("CORONER’S COURT."), 0, ry, 176, 17);
		_words[0] = new Rect2(576, ry, 156, 24);
		ry += 30;
		_right.AddChild(Put(Type(5), 0, ry + 3, 176, 104));
		ry += 118;
		var rival = Kit.Roman(post ? T(Local[at]) : g.Monthly("feeney"), 17, HorizontalAlignment.Center);
		_right.AddChild(rival);
		var rh = DeskArt.Tall(rival, 156, LargePrint.Size(17));
		_right.AddChild(Put(Trap(), 0, ry, 176, rh + 18));
		_right.MoveChild(rival, -1);
		Put(rival, 10, ry + 9, 156, rh);
		_words[1] = new Rect2(566, ry, 176, rh + 18);
		ry += rh + 30;
		_right.AddChild(Put(Type(6), 0, ry, 176, _h - ry));

		AddChild(_under); AddChild(_beside);
		if (lit) AddChild(_light = new DeskLight(Size));
		if (space) { AddChild(Notice = new DeskNotice(g, most)); Notice.Moved += Slide; }
		else
		{
			// nobody took it
			var none = Kit.Italic(T("This space was not taken."), 24, HorizontalAlignment.Center);
			none.VerticalAlignment = VerticalAlignment.Center;
			AddChild(Put(Trap(), 202, DeskNotice.Top, 352, 200));
			AddChild(Put(none, 220, DeskNotice.Top + 10, 316, 180));
			Put(_under, 202, DeskNotice.Top + 216, 352, _h);
		}
	}

	private static Panel Trap()
	{
		var p = new Panel { MouseFilter = MouseFilterEnum.Ignore };
		p.AddThemeStyleboxOverride("panel", Print.Box(Print.Paper, Print.Ink, 3, 0));
		return p;
	}

	private static T_ Put<T_>(T_ c, float x, float y, float w, float h) where T_ : Control
	{
		c.Position = new Vector2(x, y); c.CustomMinimumSize = Vector2.Zero;
		if (c is Label l) DeskArt.Lay(l, w, h); else c.Size = new Vector2(w, h);
		return c;
	}

	public void Set(DeskCopy copy, bool now) { Notice!.Set(copy, now); Slide(); }

	/// <summary>The rest of the page makes room.</summary>
	private void Slide()
	{
		if (Notice == null) return;
		var f = Notice.Frame;
		var gap = 78f;
		// half the page: the coroner goes under it. A corner: there's type down the side of it
		var over = Math.Max(0, f.End.X - 554);
		_slid = over > 6 ? Math.Max(0, (f.End.Y + 12 - DeskNotice.Top) * Math.Min(1, over / 120)) : 0;
		_right.Position = new Vector2(566, _slid);
		for (var i = 0; i < 2; i++) { var r = _words[i]; Hole(3 + i, r.Position.X, r.Position.Y + _slid, r.End.X, r.End.Y + _slid); }
		Hole(5, f.Position.X, f.Position.Y, f.End.X, f.End.Y);
		if (Remark > 0) Hole(6, 230, f.End.Y, 530, f.End.Y + Remark); else Hole(6, 0, 0, 0, 0);
		var side = 554 - f.End.X - 10;
		_beside.Visible = side > 24;
		if (side > 24) Put(_beside, f.End.X + 10, DeskNotice.Top + 2, side, f.Size.Y);
		Put(_under, 202, f.End.Y + gap, 352, Math.Max(0, _h - f.End.Y - gap));
		QueueRedraw();
	}

	/// <summary>The rules between the columns, over the paper.</summary>
	public override void _Ready()
	{
		var rules = new ColumnRules(this) { AnchorRight = 1, AnchorBottom = 1 };
		AddChild(rules);
		MoveChild(rules, 1);
		if (Notice != null) Notice.Moved += rules.QueueRedraw;
	}
	private sealed partial class ColumnRules : Prop
	{
		private readonly DeskPage _p;
		public ColumnRules(DeskPage p) => _p = p;
		public override void _Draw()
		{
			var ink = new Color(Print.Ink, 0.55f);
			DrawRect(new Rect2(194.5f, DeskNotice.Top + 2, 1, _p._h), ink);
			DrawRect(new Rect2(560, DeskNotice.Top + 2 + _p._slid, 1, _p._h), ink);
		}
	}
}
