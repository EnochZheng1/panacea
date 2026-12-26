using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>An envelope, face up: who it is to, in whatever hand, and where it has come from.</summary>
public partial class Envelope : Button
{
	private readonly LetterDef _l;
	private readonly bool _open, _done;
	private readonly HashSet<string> _look;
	/// <summary>The lines of the address, and how long each is; and which was for the city.</summary>
	private readonly List<(Label Line, float Wide)> _address = new();
	private int _city;

	public Envelope(Game g, LetterDef l, Action pressed)
	{
		_l = l;
		_open = g.IsOpen(l.Id);
		_done = g.Answered(l.Id);
		_look = l.Look.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
		FocusMode = FocusModeEnum.All;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		ClipContents = false;
		foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 4, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
		AddThemeStyleboxOverride("focus", ring);
		SetMeta("card", $"{l.Place} | {l.Outside}" + (_done ? " (answered)" : _open ? " (open)" : ""));
		Disabled = !g.CanOpen(l.Id);
		Pressed += pressed;
		MouseEntered += () => { if (!Disabled) Sfx.Play("tick", 0, 0.15f); };
		if (_look.Contains("label")) Pasted(g); else Address(g);
		var black = l.Hand == "black" ? 14f : 0;
		// a long town is written smaller, clear of the postmark
		var place = Kit.Italic(l.Place, 17, color: new Color(Print.Ink, 0.86f), wrap: false);
		var hand = place.GetThemeFont("font"); var high = LargePrint.Size(17);
		while (high > 12 && hand.GetStringSize(l.Place, HorizontalAlignment.Left, -1, high).X > 172 - black) high--;
		// (once the type has been made larger for whoever wants it larger: a town still can't be longer than its envelope)
		place.Ready += () => Callable.From(() => place.AddThemeFontSizeOverride("font_size", high)).CallDeferred();
		AddChild(Kit.At(place, 12 + black, 6 + black, 180));
		// under the stamp, or by itself in the corner
		if (l.Corner.Length > 0) AddChild(Kit.At(Kit.Italic(l.Corner, Wide(l.Corner) < 5 ? 26 : 18, HorizontalAlignment.Right, wrap: false), 132, Wide(l.Corner) < 5 ? 122 : 134, 146));
		foreach (var c in GetChildren().OfType<Control>()) c.MouseFilter = MouseFilterEnum.Ignore;
		if (_done || _open)
		{
			var stamp = Kit.Slip(Kit.Wood(_done ? T("ANSWERED") : T("OPENED"), 17, HorizontalAlignment.Center, wrap: false), 3, 5, Kit.White);
			stamp.RotationDegrees = -7;
			stamp.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(Kit.At(stamp, 150, 122, 128));
		}
	}

	/// <summary>Who it's to, in whatever hand it's written in, and no wider than there's room for.</summary>
	private void Address(Game g)
	{
		var child = _l.Hand is "child" or "black";
		var pale = _l.Hand == "pencil" ? 0.72f : 1f;
		var ink = _look.Contains("brown") ? new Color("6e4f33") : new Color(Print.Ink, pale);
		var (font, size) = _l.Hand switch { "child" or "black" => (Print.Fell, 28), "copper" => (Print.FellIt, 29), "type" => (Print.Rye, 19), "pencil" => (Print.FellIt, 24), _ => (Print.FellIt, 26) };
		if (_look.Contains("small")) size = _l.Hand == "type" ? 13 : 12;
		// (there's a line more, for whoever has had to have it corrected)
		var mended = _look.Contains("mended");
		if (mended) size -= 3;
		var text = (_l.To.Length > 0 ? _l.To.Split('/') : new[] { g.Fill(T("Dr. {dr}")) }).Append(T("New-York")).Select(t => _l.Hand == "type" ? t.ToUpperInvariant() : t).ToArray();
		var at = new Vector2(child ? 34 : _look.Contains("small") ? 96 : 62, child ? 74 : _look.Contains("small") ? 88 : text.Length > 2 ? 66 : mended ? 60 : 78);
		float Width(string t, int s) => font.GetStringSize(t, HorizontalAlignment.Left, -1, s).X;
		var room = 292 - at.X - 18;
		while (size > 11 && text.Any(t => Width(t, size) > room)) size--;
		var lines = Kit.Column(child ? 4 : 0);
		for (var i = 0; i < text.Length; i++)
		{
			var last = i == text.Length - 1;
			var s = last ? size - (_look.Contains("small") ? 1 : 3) : size;
			var line = Print.Label(text[i], font, s, color: last && _look.Contains("fade") ? new Color(Print.Ink, 0.5f) : ink, wrap: false);
			lines.AddChild(line);
			_address.Add((line, Width(text[i], s)));
			if (last) _city = i;
			// struck through, and put right underneath
			if (last && mended) lines.AddChild(Print.Label("^ " + text[i].Replace('-', ' '), font, s - 4, color: ink, wrap: false));
		}
		// (they're ruled where the words are, once it's known where that is)
		lines.SortChildren += QueueRedraw;
		AddChild(Kit.At(lines, at.X, at.Y, 210));
		if (child) lines.RotationDegrees = -4;
	}

	/// <summary>The address, when it's a label off one of the bottles.</summary>
	private void Pasted(Game g)
	{
		var v = Kit.Column(0);
		var name = LabelledCut.Pieces(g.S.Remedies[0].Name.ToUpperInvariant());
		v.AddChild(Kit.Wood(string.Join(Space, name), name.Sum(Wide) > 22 ? 12 : 15, HorizontalAlignment.Center));
		v.AddChild(Print.Rule(1, 2));
		v.AddChild(Kit.Italic(T("Mulberry street, New-York. Since 1885."), 13, HorizontalAlignment.Center));
		var slip = Kit.Slip(v, 2, 8, Kit.White);
		slip.RotationDegrees = 3;
		AddChild(Kit.At(slip, 46, 80, 186));
	}

	public override void _Draw()
	{
		var w = Size.X; var h = Size.Y;
		var ink = Print.Ink;
		var fill = _done ? new Color("cdc9bf") : IsHovered() && !Disabled ? Kit.White : Print.Paper;
		// an opened one has its flap up, and the sheet showing (not so far up that it's over the line above it)
		if (_open)
		{
			DrawColoredPolygon(new[] { new Vector2(0, 2), new Vector2(w / 2, -24), new Vector2(w, 2) }, fill);
			DrawPolyline(new[] { new Vector2(0, 2), new Vector2(w / 2, -24), new Vector2(w, 2) }, ink, 2.5f, true);
			DrawRect(new Rect2(26, -9, w - 52, 13), Kit.White);
			DrawRect(new Rect2(26, -9, w - 52, 13), ink, false, 1.5f);
		}
		DrawRect(new Rect2(0, 0, w, h), fill);
		// the black line is ruled inside the edge, or on a dark table nobody could see it
		if (_l.Hand == "black") DrawRect(new Rect2(8.5f, 8.5f, w - 17, h - 17), ink, false, 7);
		DrawRect(new Rect2(1.25f, 1.25f, w - 2.5f, h - 2.5f), ink, false, 2.5f);
		var soft = new Color(ink, 0.3f);
		if (Has("wet") && _drip > 1.4 && Motion.Boils) { var y = h + 3 + 30 * (float)Math.Pow((_drip - 1.4) / 1.2, 2); DrawColoredPolygon(new[] { new Vector2(66, y + 6), new Vector2(69, y - 3), new Vector2(72, y + 6) }, Print.Paper); DrawCircle(new Vector2(69, y + 6), 3, Print.Paper); }
		if (Has("wire"))
		{
			// a form, with its lines to fill in
			DrawRect(new Rect2(10, 30, w - 96, 7), ink);
			for (var y = 52f; y < h - 8; y += 20) DrawLine(new Vector2(12, y), new Vector2(w - 12, y), soft, 1.2f);
			DrawRect(new Rect2(8, 26, w - 16, h - 34), soft, false, 1.2f);
		}
		if (Has("wet"))
			foreach (var (at, r) in new[] { (new Vector2(70, 120), 46f), (new Vector2(212, 118), 34f), (new Vector2(140, 60), 28f) }) DrawArc(at, r, 0.3f, 5.4f, 30, new Color("8f8672"), 3f, true);
		// two cents, and the postmaster's opinion of it
		var inset = _l.Hand == "black" ? 6f : 0;
		var centre = new Vector2(w - 39 - inset, 42 + inset);
		Stamp(centre, Has("down"));
		if (Has("two")) Stamp(centre - new Vector2(50, -1), false);
		Mark(new Vector2(w - (Has("two") ? 138 : 88) - inset, 44 + inset));
		if (Has("twice")) Mark(new Vector2(54, 128));
		if (Has("blots"))
		{
			// one is a cat now, and the other's a bird
			DrawCircle(new Vector2(232, 132), 10, ink); DrawCircle(new Vector2(232, 117), 6.5f, ink);
			DrawColoredPolygon(new[] { new Vector2(226, 114), new Vector2(227, 105), new Vector2(231, 111) }, ink);
			DrawColoredPolygon(new[] { new Vector2(233, 111), new Vector2(237, 105), new Vector2(238, 114) }, ink);
			DrawArc(new Vector2(246, 130), 8, 1.6f, 4.4f, 12, ink, 2.4f, true);
			DrawCircle(new Vector2(262, 100), 6, ink);
			DrawLine(new Vector2(267, 99), new Vector2(273, 101), ink, 2); DrawLine(new Vector2(261, 105), new Vector2(260, 112), ink, 1.6f); DrawLine(new Vector2(256, 100), new Vector2(250, 95), ink, 3);
		}
		if (Has("straw")) foreach (var d in new[] { -6f, 0f, 7f }) DrawLine(new Vector2(w - 74 + d, 58 + d * 0.6f), new Vector2(w - 8 + d, 82 - d), new Color("8a7a4c"), 2.2f, true);
		if (Has("feather"))
		{
			var a = new Vector2(196, 2); var b = new Vector2(168 + 9 * _stir, -34 + 3 * _stir);
			DrawLine(a, b, Print.Paper, 2.2f, true);
			for (var i = 1; i < 9; i++) { var p = a.Lerp(b, 0.2f + i * 0.09f); DrawLine(p, p + new Vector2(-13 + i * 0.8f, -5), Print.Paper, 2.4f, true); DrawLine(p, p + new Vector2(4, -13 + i * 0.8f), Print.Paper, 2.4f, true); }
		}
		if (Has("eagle"))
		{
			var c = new Vector2(146, 46);
			foreach (var s in new[] { -1f, 1f })
				for (var i = 0; i < 5; i++) DrawLine(c + new Vector2(s * 3, -2 + i * 2), c + new Vector2(s * (34 - i * 4), -14 + i * 6), ink, 3f, true);
			DrawColoredPolygon(new[] { c + new Vector2(-5, -5), c + new Vector2(5, -5), c + new Vector2(3, 12), c + new Vector2(8, 20), c + new Vector2(-8, 20), c + new Vector2(-3, 12) }, ink);
			DrawCircle(c + new Vector2(0, -11), 5, ink);
			DrawColoredPolygon(new[] { c + new Vector2(4, -14), c + new Vector2(12, -10), c + new Vector2(4, -8) }, ink);
		}
		for (var i = 0; i < _address.Count; i++)
		{
			var (line, wide) = _address[i];
			var at = ((Control)line.GetParent()).Position + line.Position; var high = line.Size.Y;
			if (i == 0 && Has("under")) foreach (var d in new[] { 0f, 4.5f }) DrawLine(at + new Vector2(0, high - 3 + d), at + new Vector2(wide * 0.5f, high - 5 + d), ink, 1.8f, true);
			if (Has("ruled")) DrawLine(new Vector2(30, at.Y + high - 2), new Vector2(262, at.Y + high - 2), new Color(ink, 0.45f), 1.2f, true);
			if (i == _city && Has("mended")) DrawLine(at + new Vector2(-3, high * 0.56f), at + new Vector2(wide + 3, high * 0.5f), ink, 1.8f, true);
		}
	}

	private bool Has(string look) => _look.Contains(look);

	// ---------- how it lies ----------

	private Vector2 _home;
	private float _lift, _speed, _turn = 1, _tilt = -1.4f;
	private double _t, _drawn, _drip = 1;
	private float _stir;

	/// <summary>It's been laid down here, and goes back to it.</summary>
	public void Lie(int n) { _home = Position; PivotOffset = new Vector2(146, 83); _tilt = n % 2 == 0 ? -1.4f : 1.3f; _t = n * 0.7; }

	/// <summary>It comes down, and it's the side with the writing on it.</summary>
	public void Turn() { Modulate = Colors.White; if (Motion.Now == Motion.Level.All) _turn = 0.06f; }

	/// <summary>Whoever takes hold of one lifts it, and tips it to the light; and they've business of their own: a feather stirs, a wet one drips.</summary>
	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None || _home == Vector2.Zero) return;
		var dt = (float)Math.Min(delta, 0.05);
		_t += dt;
		var want = !Disabled && (IsHovered() || HasFocus()) ? 1f : 0f;
		_speed += ((want - _lift) * 260 - _speed * 20) * dt;
		_lift += _speed * dt;
		_turn = Math.Min(1, _turn + dt / 0.11f);
		Position = _home - new Vector2(0, 9 * _lift);
		RotationDegrees = _tilt * _lift;
		Scale = new Vector2(_turn, 1);
		if (!Motion.Boils || _t - _drawn < 0.12) return;
		_drawn = _t;
		_drip = (_drip + 0.12) % 2.6;
		_stir = MathF.Sin((float)_t * 2.1f) * (0.5f + 0.5f * MathF.Sin((float)_t * 0.7f));
		if (Has("feather") || Has("wet") && !_done) QueueRedraw();
	}

	/// <summary>The gentleman on the two cents, whichever way up he has been put.</summary>
	private void Stamp(Vector2 at, bool down)
	{
		DrawSetTransform(at, down ? Mathf.Pi + 0.06f : 0);
		var s = new Rect2(-23, -28, 46, 56);
		DrawRect(s, Kit.White);
		DrawRect(s, Print.Ink, false, 2);
		for (var y = -23f; y < 13; y += 4) DrawLine(new Vector2(-18, y), new Vector2(18, y), new Color(Print.Ink, 0.75f), 1.6f);
		DrawCircle(new Vector2(0, -5), 15, Kit.White);
		DrawCircle(new Vector2(0, -11), 5.5f, Print.Ink);
		DrawColoredPolygon(new[] { new Vector2(-4, -6), new Vector2(4, -6), new Vector2(11, 5), new Vector2(11, 9), new Vector2(-11, 9), new Vector2(-11, 5) }, Print.Ink);
		DrawRect(new Rect2(-19, 15, 38, 9), Print.Ink);
		DrawRect(new Rect2(-13, 17.5f, 26, 4), Kit.White);
		DrawSetTransform(Vector2.Zero);
	}

	private void Mark(Vector2 m)
	{
		var ink = Print.Ink;
		DrawArc(m, 25, 0, Mathf.Tau, 40, new Color(ink, 0.8f), 2f, true);
		DrawArc(m, 17, 0, Mathf.Tau, 32, new Color(ink, 0.6f), 1.2f, true);
		for (var i = -2; i <= 2; i++)
			DrawPolyline(Enumerable.Range(0, 9).Select(k => new Vector2(m.X + 25 + k * 8, m.Y + i * 8 + (k % 2 == 0 ? 2 : -2))).ToArray(), new Color(ink, 0.7f), 1.6f, true);
	}
}
