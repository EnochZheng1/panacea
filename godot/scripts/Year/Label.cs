using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The last thing to be printed: a label, on its bottle, on the bench, with the lamp on it. What the law wants is on it already; how large, and one
/// line more, are pasted on as they're chosen. Or the name may go to Philadelphia, or the shutters may go up.
/// </summary>
public partial class LabelScreen : Control
{
	private readonly YearMain _main;
	private static string _size = "plain";
	private static string _line = "";
	private readonly StageSet _set = new("back");
	private readonly Control _bottle = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly LabelPaper _paper;
	private readonly LabelGlass _glass = new();
	private readonly Control _side = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _front = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Prompter _prompter;
	private Game G => _main.G;
	private bool _over;

	private const float X = 600, W = 656;

	public LabelScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		AddChild(_set);
		_set.Paper = new Color("f3e8d2");
		// on the bench: the ring of light, and it
		var bench = _set.Plane(Depth.Counter);
		bench.AddChild(new LabelPool { Position = new Vector2(294, 742) });
		bench.AddChild(_bottle);
		_bottle.Position = new Vector2(24, 22);
		_bottle.AddChild(YearsArt.Pic("bottle", 0, 0, 540, 1, 0, 0));
		_bottle.AddChild(_glass);
		_paper = new LabelPaper { Position = new Vector2(38, 208), Size = new Vector2(464, 512) };
		_bottle.AddChild(_paper);
		AddChild(new LabelTray { Position = new Vector2(584, 56), Size = new Vector2(696, 744) });
		AddChild(_side);
		AddChild(_front);
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => _side.GetChildren().OfType<Button>().Where(b => !b.Disabled), Hurries = false };
		AddChild(_prompter);
		Lamp(true);
		Draw(null);
	}

	/// <summary>The smaller it's printed, the less light there's wanted to be on it.</summary>
	private void Lamp(bool now)
	{
		var far = _size switch { "small" => 330f, "plain" => 520, _ => 700 };
		void At(float r) => _set.Lamps(0.62f, new Vector4(294, 330, r, 1), new Vector4(80, 120, r * 0.5f, 0.5f));
		if (now || Motion.Now == Motion.Level.None || !IsInsideTree()) { _lit = far; At(far); return; }
		var was = _lit; _lit = far;
		var c = Cues.On(this); c.Idle = true;
		c.Over(0, 0.6f, f => At(Mathf.Lerp(was, far, f)), Ease.Both).Go();
	}
	private float _lit;

	/// <summary>What's on it, from the top down.</summary>
	private List<LabelPaper.Item> Items(FormDef? line)
	{
		var law = G.Law().Append(G.Rest()).ToList();
		// as large as the name is as large as the name: there's one size for both, and it's what there's room for
		var large = law.Count > 4 || law.Count > 3 && _line == "l_names" ? 24 : 27;
		var name = string.Join(Code == "zh" && Wide(G.S.Remedies[0].Name) > 19 ? "\n" : "", LabelledCut.Pieces(G.S.Remedies[0].Name.ToUpperInvariant()));
		var all = new List<LabelPaper.Item>
		{
			new("name", name, Print.Rye, _size == "large" ? large : 34, Print.Ink),
			new("since", T("Mulberry street, New-York. Since 1885."), Print.FellIt, 19, Print.Ink),
			new("rule", "", Print.Rye, 7, Print.Ink),
		};
		for (var i = 0; i < law.Count; i++) all.Add(new("law" + i, law[i], _size == "large" ? Print.Rye : Print.Fell, _size == "large" ? large : _size == "plain" ? 21 : 14, Print.Ink));
		all.Add(new("rule2", "", Print.Rye, 2, Print.Ink));
		if (line == null) all.Add(new("room", T("There’s room for one line more."), Print.FellIt, 21, new Color(Print.Ink, 0.6f)));
		else all.Add(new("own:" + line.Id, G.Prints(line), Print.Rye, Wide(G.Prints(line)) > 50 ? 18 : 21, Print.Ink));
		// as many as will go on
		if (_line == "l_names") all.Add(new("names", string.Join(T("; "), G.LabelNames), Print.Fell, 14, Print.Ink, _size == "large" ? LargePrint.Level > 0 ? 3 : 4 : _size == "plain" ? 6 : 9));
		all.Add(new("shake", T("SHAKE WELL."), Print.Rye, 14, Print.Ink));
		return all;
	}

	private void Draw(string? focus)
	{
		if (_over) return;
		Kit.Clear(_side);
		var lines = G.LabelLines.ToList();
		var line = lines.FirstOrDefault(l => l.Id == _line);
		Control? grab = null;

		// what can be said, and how loudly
		var head = Kit.Column(0);
		head.AddChild(Kit.Wood(T("The label"), 24, color: Print.Paper));
		head.AddChild(Kit.Italic(T("From the first of January it’ll have to say what’s in it. The law says what you must put. It doesn’t say how large."), 19, color: Print.Paper));
		_side.AddChild(Kit.At(head, X, 62, W));
		var sizes = new (string Id, string Name)[] { ("small", T("AS SMALL AS THEY ALLOW")), ("plain", T("SO THAT IT CAN BE READ")), ("large", T("AS LARGE AS THE NAME")) };
		// (as wide as the words are, each of them, and what's over is shared out)
		var wide = sizes.Select(s => 14 + Math.Max(Print.Rye.GetStringSize(s.Name, HorizontalAlignment.Left, -1, LargePrint.Wood(13)).X, Print.Rye.GetStringSize(Game.LabelReads(s.Id), HorizontalAlignment.Left, -1, LargePrint.Wood(13)).X)).ToArray();
		var over = (W - 16 - wide.Sum()) / 3;
		for (var (i, x) = (0, X); i < 3; x += wide[i++] + over + 8)
		{
			var id = sizes[i].Id;
			var b = Slug(sizes[i].Name + "\n" + Game.LabelReads(id), id == _size, 13, () => { if (_over) return; _size = id; Draw("size" + id); Lamp(false); }, "quoin");
			_side.AddChild(Kit.At(b, x, 152, wide[i] + over, 52));
			if (focus == "size" + id) grab = b;
		}
		var y = 212f;
		_side.AddChild(Kit.At(Kit.Wood(T("And one line more, for yourself"), 20, color: Print.Paper), X, y, W));
		y += 30;
		var step = Math.Min(44f, 312f / Math.Max(1, lines.Count));
		foreach (var l in lines)
		{
			var id = l.Id;
			var from = y;
			var b = Slug(G.Fill(l.Text), id == _line, Wide(l.Text) > 48 ? 14 : 16, () => { if (_over) return; _line = id; _from = from; Draw("line" + id); }, "brush");
			b.Alignment = HorizontalAlignment.Left;
			// whether it's so, of what's in the bottle now
			var so = new Tickets(new[] { G.LabelTruth(id) }, 200);
			so.Position = new Vector2(W - so.Wide - 7, (step - 5 - Tickets.High) / 2);
			b.AddChild(so);
			foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed" }) { var face = (StyleBoxFlat)b.GetThemeStylebox(st).Duplicate(); face.ContentMarginRight = so.Wide + 16; b.AddThemeStyleboxOverride(st, face); }
			b.SetMeta("card", G.Fill(l.Text) + " | " + G.LabelTruth(id).Text);
			_side.AddChild(Kit.At(b, X, y, W, step - 5));
			if (focus == "line" + id) grab = b;
			y += step;
		}
		_side.AddChild(Kit.At(Kit.Italic(line == null ? "" : G.Fill(line.Aside), 20, color: Print.Paper), X, y + 4, W));

		// the back room, once more
		var room = Print.Button(T("CHANGE WHAT’S IN IT"), 15);
		Dark(room);
		room.Pressed += () => { if (!_over) _main.ShowBackRoom("panacea"); };
		_side.AddChild(Kit.At(room, X, 588, 322, 40));
		if (!G.S.Flags.Contains("y_drop") && G.Powder is { } box)
		{
			// it can go back again, until it's printed
			var has = box.Has("white");
			var was = G.LastSort?.White ?? 0;
			var b = Print.Button(has ? T("LEAVE OUT THE WHITE POWDER") : was > 0 ? T("PUT THE WHITE POWDER BACK") : T("NO WHITE POWDER IN IT NOW"), 15);
			Dark(b);
			b.Disabled = !has && was == 0;
			b.Pressed += () => { if (!_over && G.Mix("powder", has ? new Dictionary<string, int>() : new Dictionary<string, int> { ["white"] = was })) { Sfx.Play("powder"); _main.Save(); Draw("powder"); } };
			if (focus == "powder" && !b.Disabled) grab = b;
			_side.AddChild(Kit.At(b, X + 334, 588, 322, 40));
		}
		var go = Kit.Lever(T("PRINT IT ☞"), 322, 70, () => End("label"), 27, sound: "lever");
		go.Disabled = line == null;
		go.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.6f));
		go.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.5f), 2, 8));
		_side.AddChild(Kit.At(go, X, 640, 322, 142));
		var sell = Kit.Choice(T("Sell the name"), F($"To Philadelphia, for ${G.NameWorth:#,0}. They’d write it."), 322, 88, () => Ask("sell"), titleSize: 17, chips: new[] { new Chip("coin", Game.Signed(G.NameWorth * 100), ChipLook.Certain, "") });
		var shut = Kit.Choice(T("Put up the shutters"), T("Then there’d be nothing to say."), 322, 64, () => Ask("shut"), titleSize: 17);
		_side.AddChild(Kit.At(sell, X + 334, 630, 322, 88));
		_side.AddChild(Kit.At(shut, X + 334, 722, 322, 64));
		YearMain.Start(grab ?? (line == null ? _side.GetChildren().OfType<Button>().First() : go));

		// and it's pasted on
		if (IsInsideTree()) _paper.Set(Items(line), focus?.StartsWith("line", StringComparison.Ordinal) == true ? new Vector2(X - 62, _from - 230) : null); else Ready += () => _paper.Set(Items(line), null);
	}
	private float _from;

	private static void Dark(Button b)
	{
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
		b.AddThemeStyleboxOverride("focus", ring);
	}

	private static Button Slug(string text, bool on, int size, Action pressed, string sound)
	{
		var b = Print.Button(text, size, sound: sound);
		b.ClipText = false;
		b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, on ? 2 : 1, 5));
		b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 2, 5));
		foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
		Dark(b);
		b.Pressed += pressed;
		return b;
	}

	/// <summary>Neither of these can be taken back, so it's asked.</summary>
	private void Ask(string how)
	{
		if (_over) return;
		_main.ShowCard(new Sure(_main,
			how == "sell" ? F($"${G.NameWorth:#,0}, for the name") : T("Shut the shop"),
			how == "sell" ? T("They’ll have the bottle, and the face on it, and the letters. They’ll put what they like in it. You’d have to find something to do in the mornings.") : T("You wouldn’t have to print anything. Nobody’d have to be told. There’s a man after the lease, for hats."),
			how == "sell" ? T("SIGN IT ☞") : T("PUT THEM UP ☞"), () => End(how)));
	}

	// ---------- the last of it ----------

	private void End(string how)
	{
		if (_over || !G.Finish(how, how == "label" ? _size : "", how == "label" ? _line : "")) return;
		_over = true;
		_main.Save();
		if (Motion.Now == Motion.Level.None) { Sfx.Play("shutter"); _main.Show(); return; }
		// it's done already: this is only seeing it done
		foreach (var b in _side.GetChildren().OfType<Button>()) { b.MouseFilter = MouseFilterEnum.Ignore; b.FocusMode = FocusModeEnum.None; }
		var c = Cues.On(this);
		var t = how switch { "label" => Pull(c), "shut" => Shutters(c), _ => Sold(c) };
		c.At(t, () => Callable.From(() => { if (IsInstanceValid(this) && IsInsideTree()) _main.Show(); }).CallDeferred());
		c.Go();
	}

	/// <summary>A hand press, the size of a book: the bar's pulled over, and there's a dozen of them, and then there's no counting them.</summary>
	private float Pull(Cues c)
	{
		var press = new LabelPress { Position = new Vector2(294, 0) };
		_front.AddChild(press);
		c.Over(0, 0.16f, f => press.Down = 0.35f * f, Ease.Both);
		c.Over(0.2f, 0.16f, f => { press.Down = 0.35f + 0.65f * f; press.Bar = f; }, Ease.In);
		c.Sound(0.34f, "board", 2);
		c.At(0.36f, () => { _set.Knock(5); _paper.Printed(); });
		c.Over(0.62f, 0.24f, f => { press.Down = 1 - f; press.Bar = 1 - f; }, Ease.Both);
		c.At(0.9f, press.QueueFree);
		// and off they go, over the page and off it
		const int many = 16;
		for (var i = 0; i < many; i++)
		{
			var sheet = new LabelSheet { Visible = false, Modulate = new Color("f6eedd"), Size = new Vector2(464, 512), PivotOffset = new Vector2(232, 256) };
			_front.AddChild(sheet);
			var at = 0.86f + i * 0.055f;
			var way = new Vector2(1500, -120 + i * 53 % 420 - 160);
			var turn = (i % 2 == 0 ? 1 : -1) * (14 + i * 7 % 20);
			var from = _bottle.Position + _paper.Position;
			c.At(at, () => sheet.Visible = true);
			c.Over(at, 0.42f, f => { if (!IsInstanceValid(sheet)) return; sheet.Position = from + way * f; sheet.Scale = Vector2.One * (1 - 0.5f * f); sheet.RotationDegrees = turn * f; }, Ease.In);
			if (i % 4 == 0) c.Sound(at, "sheet", -3, at: 700 + i * 30);
		}
		return 0.86f + many * 0.055f + 0.42f;
	}

	/// <summary>Three boards, and each of them takes a third of the light.</summary>
	private float Shutters(Cues c)
	{
		const float each = 0.52f;
		for (var i = 0; i < 3; i++)
		{
			var n = i;
			var board = YearsArt.Pic("shutter", i * 426 - 2, 0, 432, 1, 0, 0);
			board.Visible = false;
			_front.AddChild(board);
			var t = 0.05f + i * each;
			c.At(t, () => board.Visible = true);
			c.Over(t, 0.26f, f => { if (IsInstanceValid(board)) { board.Position = new Vector2(n * 426 - 2, 56 - 770 * (1 - f)); } }, Ease.Drop);
			c.Sound(t + 0.17f, "shutter", 0, 1 - 0.05f * i, at: 210 + i * 430);
			// what's left of the light is what comes past the edge of them
			c.Over(t + 0.18f, 0.12f, f => _set.Lamps(0.62f + 0.12f * (n + f), new Vector4(294, 330, _lit * (1 - 0.3f * (n + f)), 1 - 0.3f * (n + f))));
			c.At(t + 0.2f, () => _set.Knock(3));
		}
		var dark = new ColorRect { Color = new Color(Print.Table, 0), AnchorRight = 1, AnchorBottom = 1, OffsetTop = 56, MouseFilter = MouseFilterEnum.Ignore };
		_front.AddChild(dark);
		c.Over(each * 3 + 0.1f, 0.4f, f => dark.Color = new Color(Print.Table, f), Ease.Even);
		c.Sound(each * 3 + 0.1f, "lamp_out");
		return each * 3 + 0.95f;
	}

	/// <summary>It's taken off the bench, and there's the ring that it stood in.</summary>
	private float Sold(Cues c)
	{
		var home = _bottle.Position;
		c.Sound(0, "banknote");
		c.Sound(0.3f, "bottle_down", -3, 0.7f, at: 294).Sound(0.5f, "slide", 0, 0.8f, at: 200);
		c.Over(0.3f, 0.14f, f => _bottle.Position = home - new Vector2(0, 26 * f));
		c.Over(0.46f, 0.5f, f => { _bottle.Position = home + new Vector2(-660 * f, -26); _bottle.RotationDegrees = -4 * f; }, Ease.In);
		return 1.5f;
	}
}

/// <summary>
/// The paper that's on the bottle, and what's printed on it. It's laid out again whenever something's chosen: what's grown shoves the others,
/// what's new is brushed on, wet, and dries.
/// </summary>
public partial class LabelPaper : Control
{
	public sealed record Item(string Id, string Text, Font Font, int Size, Color Ink, int Lines = 0);
	private sealed class Set1 { public Item It = null!; public Label? L; public float Y, H, Drawn; public int Px; }

	private const float Pad = 24;
	private List<Set1> _on = new();
	private float _bulge, _wet;
	private Rect2 _where;
	private Cues? _c;

	public LabelPaper() { MouseFilter = MouseFilterEnum.Ignore; LargePrint.NoFit(this); }

	private float Tall(Item i, int px, out int lines)
	{
		lines = 0;
		if (i.Text.Length == 0) return i.Size;
		using var p = new TextParagraph { Width = Size.X - Pad * 2 - 2, BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive };
		p.AddString(i.Text, i.Font, px);
		lines = Math.Max(1, p.GetLineCount());
		if (i.Lines > 0) lines = Math.Min(lines, i.Lines);
		return lines * (i.Font.GetHeight(px) - 2) + 4;
	}

	/// <param name="from">Where the new line comes from, on this: null if there isn't one, or nobody's to see it.</param>
	public void Set(List<Item> items, Vector2? from)
	{
		// in the type that it's asked for in, or as near to that as goes on
		var px = items.ToDictionary(i => i.Id, i => i.Text.Length == 0 ? 0 : i.Font == Print.Rye ? LargePrint.Wood(i.Size) : LargePrint.Size(i.Size));
		var gap = 11f;
		var room = Size.Y - 44;
		float All() => items.Sum(i => Tall(i, Math.Max(1, px[i.Id]), out _)) + gap * (items.Count - 1);
		for (var k = 0; k < 40 && All() > room; k++)
		{
			if (gap > 5) { gap -= 1; continue; }
			foreach (var i in items.Where(i => px[i.Id] > 14).ToList()) px[i.Id]--;
		}
		var y = 22 + Math.Max(0, (room - All()) / 2);
		var old = _on;
		var now = new List<Set1>();
		_c?.Finish();
		foreach (var i in items)
		{
			var h = Tall(i, Math.Max(1, px[i.Id]), out var lines);
			var s = new Set1 { It = i, Y = y, Drawn = y, H = h, Px = px[i.Id] };
			if (i.Text.Length > 0)
			{
				var l = s.L = Print.Label(i.Text, i.Font, px[i.Id], HorizontalAlignment.Center, i.Ink);
				l.MouseFilter = MouseFilterEnum.Ignore;
				if (i.Lines > 0) { l.MaxLinesVisible = lines; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimWordEllipsis; }
				AddChild(l);
				l.AddThemeFontSizeOverride("font_size", px[i.Id]);
				l.CustomMinimumSize = Vector2.Zero;
				l.Position = new Vector2(Pad, y); l.Size = new Vector2(Size.X - Pad * 2, h);
				l.PivotOffset = new Vector2(l.Size.X / 2, 0);
			}
			now.Add(s);
			y += h + gap;
		}
		_on = now;
		foreach (var o in old) if (o.L != null) { RemoveChild(o.L); o.L.QueueFree(); }
		QueueRedraw();
		if (old.Count == 0 || Motion.Now == Motion.Level.None || !IsInsideTree()) return;
		var c = _c = Cues.On(this);
		var grew = now.Any(n => old.FirstOrDefault(o => o.It.Id == n.It.Id) is { } was && n.Px > was.Px);
		var moved = false;
		foreach (var n in now)
		{
			var was = old.FirstOrDefault(o => o.It.Id == n.It.Id);
			// (the rules go with them)
			if (was != null && n.L == null && Math.Abs(was.Y - n.Y) > 0.5f) { var yr = was.Y; n.Drawn = yr; c.Over(0.07f, 0.3f, f => { n.Drawn = Mathf.Lerp(yr, n.Y, f); QueueRedraw(); }, Ease.Back); continue; }
			if (was == null || n.L == null) { if (was == null && n.It.Id is "names" && n.L != null) { n.L.Modulate = Colors.Transparent; c.Over(0.3f, 0.4f, f => n.L.Modulate = new Color(1, 1, 1, f), Ease.Even); } continue; }
			if (Math.Abs(was.Y - n.Y) < 0.5f && was.Px == n.Px) continue;
			moved = true;
			var (y0, k0) = (was.Y, was.Px / (float)n.Px);
			var fast = n.Px != was.Px;
			void Go(float f) { if (!IsInstanceValid(n.L)) return; n.L.Position = new Vector2(Pad, Mathf.Lerp(y0, n.Y, f)); n.L.Scale = Vector2.One * Mathf.Lerp(k0, 1, f); }
			Go(0);
			// (what's growing goes first, and what's in its way after)
			c.Over(fast ? 0.02f : 0.07f, 0.3f, Go, Ease.Back);
		}
		if (moved && grew) c.Over(0.02f, 0.42f, f => { _bulge = MathF.Sin(f * MathF.PI) * 9; QueueRedraw(); }, Ease.Even);
		// the line that's yours: it comes over from the tray, and a brush goes over it
		if (from is { } f0 && now.FirstOrDefault(n => n.It.Id.StartsWith("own", StringComparison.Ordinal)) is { L: { } mine } own)
		{
			var home = mine.Position;
			_where = new Rect2(10, own.Y - 6, Size.X - 20, own.H + 12);
			var strip = new ColorRect { Color = Kit.White, ShowBehindParent = true, Position = new Vector2(-12, -5), Size = new Vector2(Size.X - Pad * 2 + 24, own.H + 10), MouseFilter = MouseFilterEnum.Ignore };
			mine.AddChild(strip);
			var brush = TitleArt.Pic("brush", 0, 0, 34, 1, 2, 0);
			brush.PivotOffset = new Vector2(17, 10); brush.RotationDegrees = 200; brush.Visible = false;
			AddChild(brush);
			mine.Position = f0;
			c.Over(0, 0.22f, f => { if (IsInstanceValid(mine)) { mine.Position = f0.Lerp(home, f); mine.RotationDegrees = 5 * (1 - f); } }, Ease.Both);
			c.Sound(0.2f, "paste", at: 294);
			c.At(0.24f, () => brush.Visible = true);
			c.Over(0.24f, 0.44f, f =>
			{
				// over, and back
				var g = f < 0.55f ? f / 0.55f : 1 - (f - 0.55f) / 0.45f;
				if (IsInstanceValid(brush)) brush.Position = new Vector2(20 + (Size.X - 70) * g, own.Y + own.H * 0.5f - 6 + 7 * MathF.Sin(f * 17));
				_wet = Math.Max(_wet, Math.Min(1, f / 0.5f)); QueueRedraw();
			}, Ease.Even);
			c.At(0.7f, () => { brush.QueueFree(); strip.QueueFree(); });
			c.Over(0.7f, 1.4f, f => { _wet = 1 - f; QueueRedraw(); }, Ease.Even);
		}
		c.Go();
	}

	/// <summary>It has been under the platen: it's as black as it's going to be.</summary>
	public void Printed() { _wet = 0; _black = true; QueueRedraw(); }
	private bool _black;

	public override void _Draw()
	{
		var b = _bulge;
		Vector2[] Edge(float g)
		{
			var p = new List<Vector2>();
			for (var i = 0; i <= 10; i++) { var f = i / 10f; p.Add(new Vector2(g + (Size.X - 2 * g) * f, g - b * MathF.Sin(f * MathF.PI))); }
			for (var i = 0; i <= 10; i++) { var f = i / 10f; p.Add(new Vector2(Size.X - g + b * MathF.Sin(f * MathF.PI), g + (Size.Y - 2 * g) * f)); }
			for (var i = 0; i <= 10; i++) { var f = i / 10f; p.Add(new Vector2(Size.X - g - (Size.X - 2 * g) * f, Size.Y - g + b * MathF.Sin(f * MathF.PI))); }
			for (var i = 0; i <= 10; i++) { var f = i / 10f; p.Add(new Vector2(g - b * MathF.Sin(f * MathF.PI), Size.Y - g - (Size.Y - 2 * g) * f)); }
			return p.ToArray();
		}
		DrawColoredPolygon(Edge(0), Print.Ink);
		DrawColoredPolygon(Edge(4), Kit.White);
		var line = Edge(9);
		DrawPolyline(line.Append(line[0]).ToArray(), Print.Ink, _black ? 1.8f : 1.1f, true);
		if (_wet > 0.01f) DrawRect(_where, new Color(0.45f, 0.42f, 0.36f, 0.22f * _wet));
		// it goes round the bottle: there's a little less light on it at the edges
		for (var i = 0; i < 7; i++) { var a = new Color(Print.Ink, 0.075f - i * 0.01f); DrawRect(new Rect2(4 + i * 5, 4, 5, Size.Y - 8), a); DrawRect(new Rect2(Size.X - 9 - i * 5, 4, 5, Size.Y - 8), a); }
		foreach (var s in _on)
		{
			if (s.It.Id == "rule") { DrawRect(new Rect2(Pad, s.Drawn, Size.X - Pad * 2, 4), Print.Ink); DrawRect(new Rect2(Pad, s.Drawn + 6, Size.X - Pad * 2, 1.4f), Print.Ink); }
			if (s.It.Id == "rule2") DrawRect(new Rect2(Pad, s.Drawn, Size.X - Pad * 2, 2), Print.Ink);
		}
	}
}

/// <summary>The lamp in the glass: it goes across as the bottle's turned, a very little at a time.</summary>
public sealed partial class LabelGlass : Prop
{
	private double _t, _drawn;
	public override void _Process(double delta) { if (!Motion.Boils) return; _t += delta; if (_t - _drawn < 1 / 24.0) return; _drawn = _t; QueueRedraw(); }
	public override void _Draw()
	{
		// (forty across, and back, in sixteen seconds)
		var a = (float)(_t / 16 * Math.PI * 2);
		var x = 20 * MathF.Sin(a);
		void Streak(float at, float w, float top, float foot, float alpha, float lean = 0)
			=> DrawColoredPolygon(new[] { new Vector2(at + lean, top), new Vector2(at + w + lean, top + 3), new Vector2(at + w, foot), new Vector2(at, foot - 4) }, new Color(Kit.White, alpha));
		// the neck, the shoulders, and what's to be seen of the sides past the label
		Streak(246 + x * 0.8f, 11, 74, 146, 0.62f); Streak(264 + x * 0.8f, 4, 76, 140, 0.4f);
		Streak(300 + x * 0.5f, 5, 76, 138, 0.18f);
		Streak(118 + x * 2.2f, 58, 190, 204, 0.4f, 20); Streak(196 + x * 2.2f, 16, 180, 204, 0.3f, 14);
		Streak(400 + x * 2f, 26, 190, 204, 0.24f, -8);
		Streak(20 + Math.Max(0, x) * 0.5f, 4 + 0.1f * x, 256, 700, 0.42f);
		Streak(508 + x * 0.35f, 5, 262, 706, 0.5f); Streak(518 + x * 0.2f, 2.4f, 268, 690, 0.32f);
	}
}

/// <summary>The light that's on the bench, where it stands.</summary>
public sealed partial class LabelPool : Prop
{
	public override void _Draw()
	{
		for (var i = 0; i < 6; i++)
		{
			DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.17f));
			DrawArc(Vector2.Zero, 306 - i * 9, 0, 6.3f, 72, new Color(Print.Paper, 0.34f - i * 0.05f), 4, true);
		}
		DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.17f));
		DrawCircle(Vector2.Zero, 292, new Color(Print.Paper, 0.08f));
		DrawSetTransform(Vector2.Zero);
	}
}

/// <summary>What the type's laid out on, beside it.</summary>
public sealed partial class LabelTray : Prop
{
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink);
		DrawLine(new Vector2(1.5f, 0), new Vector2(1.5f, Size.Y), Print.Paper, 2);
		DrawLine(new Vector2(6, 0), new Vector2(6, Size.Y), new Color(Print.Paper, 0.4f), 1);
	}
}

/// <summary>A press the size of a book: a platen, on a screw, with a bar through it.</summary>
public sealed partial class LabelPress : Prop
{
	private float _down, _bar;
	public float Down { get => _down; set { _down = value; QueueRedraw(); } }
	public float Bar { set { _bar = value; QueueRedraw(); } }
	public override void _Draw()
	{
		var y = 56 + 178 * _down;
		// the screw, the bar, and the block
		DrawRect(new Rect2(-20, 0, 40, y + 30), Print.Paper); DrawRect(new Rect2(-17, 0, 34, y + 30), Print.Ink);
		for (var s = 8f; s < y + 24; s += 11) DrawLine(new Vector2(-15, s + 4), new Vector2(15, s - 3), Print.Paper, 1.6f);
		var a = Mathf.DegToRad(-16 + 34 * _bar);
		var tip = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 330; var at = new Vector2(0, y - 26);
		if (_down > 0.02f) { DrawLine(at - tip * 0.28f, at + tip, Print.Paper, 21, true); DrawLine(at - tip * 0.28f, at + tip, Print.Ink, 15, true); DrawCircle(at + tip, 19, Print.Paper); DrawCircle(at + tip, 16, Print.Ink); DrawArc(at + tip, 10, 3.4f, 5.4f, 10, Print.Paper, 2, true); }
		var r = new Rect2(-262, y, 524, 520);
		DrawRect(r.Grow(3), Print.Paper); DrawRect(r, Print.Ink);
		DrawRect(r.Grow(-12), Print.Paper, false, 1.8f);
		for (var i = 1; i < 12; i++) DrawLine(new Vector2(r.Position.X + 24, r.Position.Y + i * 43), new Vector2(r.End.X - 24, r.Position.Y + i * 43 - 5), new Color(Print.Paper, 0.13f), 1.4f);
	}
}

/// <summary>One of them, on its way: it can't be read from here.</summary>
public sealed partial class LabelSheet : Prop
{
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink); DrawRect(new Rect2(Vector2.One * 4, Size - Vector2.One * 8), Kit.White); DrawRect(new Rect2(Vector2.One * 10, Size - Vector2.One * 20), Print.Ink, false, 1.6f);
		DrawRect(new Rect2(74, 46, Size.X - 148, 26), Print.Ink); DrawRect(new Rect2(110, 84, Size.X - 220, 24), Print.Ink);
		DrawRect(new Rect2(26, 130, Size.X - 52, 5), Print.Ink); DrawRect(new Rect2(26, 390, Size.X - 52, 3), Print.Ink);
		for (var i = 0; i < 5; i++) DrawRect(new Rect2(120 - i * 13 % 30, 164 + i * 42, Size.X - 240 + i * 26 % 60, 9), new Color(Print.Ink, 0.8f));
		DrawRect(new Rect2(90, 416, Size.X - 180, 18), Print.Ink);
	}
}
