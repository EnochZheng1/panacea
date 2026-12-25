using System.Linq;
using System;
using System.Collections.Generic;
using Godot;

namespace Panacea.UI;

/// <summary>
/// The Gazette's print shop: shared fonts, inks and small builders for printed-matter controls.
/// Everything the player reads is real text set in these faces (never baked into art).
/// </summary>
public static class Print
{
	// Black ink on white newsprint. Scheele's green is reserved for the product.
	public static readonly Color Ink = new("141212");
	public static readonly Color Paper = new("efece4");
	public static readonly Color Table = new("0d0c0b");
	public static readonly Color Faint = new("141212", 0.78f);
	public static readonly Color Green = new("23a862");

	private static FontFile? _rye, _fell, _fellIt, _black, _song, _kai;
	private static bool Chinese => Panacea.Slice.Lang.Code == "zh";
	/// <summary>A Chinese face, with the English one that stands beside it for letters and figures.</summary>
	private static FontFile Beside(string file, FontFile latin)
	{
		var f = GD.Load<FontFile>($"res://assets/fonts/{file}.ttf");
		f.Fallbacks = new Godot.Collections.Array<Font> { latin };
		return f;
	}
	private static FontFile Woodtype => _rye ??= GD.Load<FontFile>("res://assets/fonts/Rye-Regular.ttf");
	public static FontFile Rye => Chinese ? Any : Woodtype;
	/// <summary>Display type that has every language in it.</summary>
	public static FontFile Any => _black ??= Beside("PanaceaSong-Black", Woodtype);
	// IM Fell with lining figures in place of its old-style ones, whose 1 and 0 read as I and o
	// ("$I9.8o"); see tools/make_lining_figures.py
	private static FontFile Roman => _fell ??= GD.Load<FontFile>("res://assets/fonts/IMFeENrm28P-Lining.ttf");
	private static FontFile Slanted => _fellIt ??= GD.Load<FontFile>("res://assets/fonts/IMFeENit28P-Lining.ttf");
	public static FontFile Fell => Chinese ? _song ??= Beside("PanaceaSong-Regular", Roman) : Roman;
	/// <summary>Italic; in Chinese, which has none, the brush hand that does the same work.</summary>
	public static FontFile FellIt => Chinese ? _kai ??= Beside("PanaceaKai-Regular", Slanted) : Slanted;

	public static Label Label(string text, Font font, int size, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null, bool wrap = true)
	{
		var l = new Label
		{
			Text = text,
			HorizontalAlignment = align,
			AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
			SizeFlagsHorizontal = wrap ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin,
		};
		l.AddThemeFontOverride("font", font);
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeColorOverride("font_color", color ?? Ink);
		l.AddThemeConstantOverride("line_spacing", -2);
		return l;
	}

	/// <summary>Justified body text. BBCode allowed: [font=…], [i] maps to IM Fell italic.</summary>
	/// <summary>
	/// Soft hyphens in long words, so a justified narrow column can break a word as a compositor
	/// would instead of opening rivers between three words. A plain syllable rule: break after a
	/// vowel that is followed by a consonant, never within three letters of either end.
	/// </summary>
	public static string Hyphenate(string text)
	{
		var sb = new System.Text.StringBuilder(text.Length + 16);
		var word = new System.Text.StringBuilder();
		var inTag = false;
		void Flush()
		{
			var w = word.ToString();
			word.Clear();
			if (w.Length < 6) { sb.Append(w); return; }
			sb.Append(Breaks(w));
		}
		foreach (var ch in text)
		{
			if (inTag) { sb.Append(ch); if (ch == ']') inTag = false; continue; }
			if (ch == '[') { Flush(); inTag = true; sb.Append(ch); continue; }
			if (char.IsLetter(ch)) { word.Append(ch); continue; }
			Flush();
			sb.Append(ch);
		}
		Flush();
		return sb.ToString();
	}

	/// <summary>Soft hyphens wherever the American hyphenation patterns allow (see <see cref="Hyphenator"/>).</summary>
	private static string Breaks(string w)
	{
		var cuts = Hyphenator.Points(w);
		if (cuts.Count == 0) return w;
		var o = new System.Text.StringBuilder(w.Length + cuts.Count);
		for (var k = 0; k < w.Length; k++)
		{
			if (cuts.Contains(k)) o.Append('\u00ad');
			o.Append(w[k]);
		}
		return o.ToString();
	}

	public static RichTextLabel Body(string bbcode, int size = 16, Color? color = null, bool justify = true, bool centre = false)
	{
		var r = new RichTextLabel
		{
			BbcodeEnabled = true,
			FitContent = true,
			ScrollActive = false,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			MouseFilter = Control.MouseFilterEnum.Pass,
		};
		r.AddThemeFontOverride("normal_font", Fell);
		r.AddThemeFontOverride("italics_font", FellIt);
		r.AddThemeFontOverride("bold_font", Rye);
		r.AddThemeFontSizeOverride("normal_font_size", size);
		r.AddThemeFontSizeOverride("italics_font_size", size);
		r.AddThemeFontSizeOverride("bold_font_size", size - 2);
		r.AddThemeColorOverride("default_color", color ?? Ink);
		r.AddThemeConstantOverride("line_separation", -1);
		// justify full lines only: never stretch a paragraph's last (or only) line
		r.JustificationFlags = TextServer.JustificationFlag.WordBound | TextServer.JustificationFlag.Kashida | TextServer.JustificationFlag.SkipLastLine;
		var wrapped = centre ? $"[center]{bbcode}[/center]" : justify ? $"[fill]{Hyphenate(bbcode)}[/fill]" : bbcode;
		r.Text = wrapped;
		return r;
	}

	public static string Escape(string s) => s.Replace("[", "[lb]");

	/// <summary>A horizontal rule: thick over thin, or a single line.</summary>
	public static Control Rule(float thick = 5f, float thin = 1.6f, float gap = 3f, Color? color = null)
	{
		var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		box.AddThemeConstantOverride("separation", (int)gap);
		box.AddChild(new ColorRect { Color = color ?? Ink, CustomMinimumSize = new Vector2(0, thick) });
		if (thin > 0) box.AddChild(new ColorRect { Color = color ?? Ink, CustomMinimumSize = new Vector2(0, thin) });
		return box;
	}

	/// <summary>The short centred dash printed between headline decks.</summary>
	public static Control Dash(float width = 120f)
	{
		var c = new CenterContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		c.AddChild(new ColorRect { Color = Ink, CustomMinimumSize = new Vector2(width, 1.4f) });
		return c;
	}

	/// <summary>A control that uses the arrow keys itself (the still's bottle shelf): the drawers' arrow
	/// navigation leaves them to it.</summary>
	public interface IArrowKeys { }

	/// <summary>Every node of type T under a node, depth first.</summary>
	public static System.Collections.Generic.IEnumerable<T> Descendants<T>(Node n) where T : Node
	{
		foreach (var c in n.GetChildren())
		{
			if (c is T t) yield return t;
			foreach (var d in Descendants<T>(c)) yield return d;
		}
	}

	public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 2, int pad = 10, int radius = 0)
	{
		var s = new StyleBoxFlat { BgColor = bg, BorderColor = border };
		s.SetBorderWidthAll(borderWidth);
		s.SetContentMarginAll(pad);
		s.SetCornerRadiusAll(radius);
		return s;
	}

	public static PanelContainer Panel(Control child, StyleBox style)
	{
		var p = new PanelContainer();
		p.AddThemeStyleboxOverride("panel", style);
		p.AddChild(child);
		return p;
	}

	private static LabelledCut? _remedyCut;

	/// <summary>A stock cut by name. The remedy's bottle (<c>wc_bottle_panacea</c>) comes with the
	/// shop's own remedy set on its label (see <see cref="LabelledCut"/>).</summary>
	public static Texture2D? Cut(string name)
	{
		if (string.IsNullOrEmpty(name) || !ResourceLoader.Exists($"res://assets/art/cuts/{name}.png")) return null;
		var tex = GD.Load<Texture2D>($"res://assets/art/cuts/{name}.png");
		if (name != "wc_bottle_panacea") return tex;
		return _remedyCut ??= new LabelledCut(tex);
	}

	/// <summary>A button that's shut says so, if it's pressed: it would be silent, and it looks nearly like the rest.</summary>
	public static void Refuses(Button b) => b.GuiInput += e =>
	{
		if (b.Disabled && (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))) Sfx.Play("refused", at: b.GetGlobalRect().GetCenter().X);
	};

	/// <summary>
	/// A printed ticket: woodtype caption inside a ruled border. Hovering inks it in (the colours
	/// invert); "solid" tickets are the main action of a slip and start inked.
	/// </summary>
	public static Button Button(string text, int size = 18, bool solid = false, string? sound = "ticket")
	{
		var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
		b.AddThemeFontOverride("font", Rye);
		b.AddThemeFontSizeOverride("font_size", size);
		var fg = solid ? Paper : Ink;
		var bg = solid ? Ink : Paper;
		b.AddThemeColorOverride("font_color", fg);
		// hover thickens the rule and washes the ticket; only pressing (and being set) inks it in,
		// so a ticket under the hand never looks like one already chosen
		b.AddThemeColorOverride("font_hover_color", fg);
		b.AddThemeColorOverride("font_pressed_color", bg);
		b.AddThemeColorOverride("font_hover_pressed_color", bg);
		b.AddThemeColorOverride("font_focus_color", fg);
		// a ticket that cannot be pressed is never inked: outlined with a hairline, whatever its kind.
		// Its words stay dark enough to read (about 7:1 on the paper; at 0.6 the thin woodtype
		// measured 2.5:1), and the screen prints why it is shut, beside it
		b.AddThemeColorOverride("font_disabled_color", new Color(Ink, 0.86f));
		StyleBoxFlat Make(Color fill, Color border, int width)
		{
			var st = Box(fill, border, width, 6);
			st.ContentMarginLeft = st.ContentMarginRight = Mathf.Max(10, size * 0.7f);
			st.ContentMarginTop = st.ContentMarginBottom = Mathf.Max(4, size * 0.3f);
			return st;
		}
		b.AddThemeStyleboxOverride("normal", Make(bg, Ink, 2));
		b.AddThemeStyleboxOverride("hover", Make(solid ? new Color("3a3434") : new Color("dcd8ce"), Ink, 3));
		b.AddThemeStyleboxOverride("pressed", Make(fg, Ink, 3));
		b.AddThemeStyleboxOverride("hover_pressed", Make(fg, Ink, 3));
		// (its hairline is dark enough to find: at half ink the rule of a shut "−" on the order blank
		// measured 1.7:1 against the paper; at three quarters it is over 4.5:1)
		b.AddThemeStyleboxOverride("disabled", Make(Paper, new Color(Ink, 0.76f), 1));
		Anim.LiftOnHover(b);
		b.MouseEntered += () => { if (!b.Disabled) Sfx.Play("tick", 0, 0.15f); };
		Refuses(b);
		if (sound != null) b.Pressed += () => Sfx.Play(sound);
		// the keyboard's place is marked the same way round every control, over everything, by
		// KeyboardAid (a heavy rule and a fist): the ticket itself keeps a plain second rule under it
		var focus = Make(new Color(0, 0, 0, 0), Ink, 2);
		focus.ExpandMarginLeft = focus.ExpandMarginRight = focus.ExpandMarginTop = focus.ExpandMarginBottom = 3;
		b.AddThemeStyleboxOverride("focus", focus);
		return b;
	}

	/// <summary>
	/// Puts a scroll back where the player left it when the slip it is on is set again under the
	/// hand (a claim set, a letter answered), and reports where it is moved to afterwards. The place
	/// is restored once the matter has been laid out and is long enough to scroll that far: set any
	/// sooner, the scroll is clamped to what little there is and the list jumps back towards its top.
	/// </summary>
	public static void KeepScroll(ScrollContainer sc, int at, Action<int> moved)
	{
		var bar = sc.GetVScrollBar();
		// held where it was for a few frames, while the slip is laid out round it: its matter grows to
		// its full length and its frame settles to its height over two or three, and a place restored
		// once, too soon, is clamped to whatever there was to scroll at that moment
		var holding = at > 0 ? 6 : 0;
		SceneTree? tree = null;
		void Frame()
		{
			if (!GodotObject.IsInstanceValid(sc) || !sc.IsInsideTree()) { tree!.ProcessFrame -= Frame; return; }
			var want = (int)Math.Min(at, Math.Max(0, bar.MaxValue - bar.Page));
			if (sc.ScrollVertical != want) sc.ScrollVertical = want;
			if (--holding > 0) return;
			tree!.ProcessFrame -= Frame;
			// (shorter than it was: as far as it runs)
			if (want != at) moved(want);
		}
		sc.Ready += () =>
		{
			if (holding <= 0) return;
			tree = sc.GetTree();
			tree.ProcessFrame += Frame;
		};
		bar.ValueChanged += v => { if (holding <= 0) moved((int)v); };
	}

	/// <summary>A thin paper-white scrollbar that suits the black table.</summary>
	/// <summary>
	/// Where keyboard focus sits inside a panel that is about to be rebuilt: the focused
	/// control's path from the panel (child indices), or null. A rebuilt panel has the same shape,
	/// so the same path finds the same button. Pair with <see cref="RestoreFocus"/> so a keyboard
	/// player does not start again from the top after every action.
	/// </summary>
	public static int[]? FocusIndex(Control root)
	{
		if (!root.IsInsideTree()) return null;
		var f = root.GetViewport().GuiGetFocusOwner();
		if (f == null || !root.IsAncestorOf(f)) return null;
		var path = new List<int>();
		for (Node n = f; n != root; n = n.GetParent()) path.Insert(0, n.GetIndex());
		return path.ToArray();
	}

	/// <summary>Gives focus back to the same place in the rebuilt panel, or the nearest live control.</summary>
	public static void RestoreFocus(Control root, int[]? path)
	{
		if (path == null) return;
		Callable.From(() =>
		{
			if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree()) return;
			Node n = root;
			foreach (var i in path)
			{
				var kids = n.GetChildren().Where(k => !k.IsQueuedForDeletion()).ToList();
				if (i >= kids.Count) { n = kids.Count > 0 ? kids[^1] : n; break; }
				n = kids[i];
			}
			var list = Focusables(root);
			if (list.Count == 0) return;
			// that control, if it can still take focus; otherwise the next one after it
			var at = n is Control c ? list.IndexOf(c) : -1;
			if (at < 0) at = list.FindIndex(x => n.IsAncestorOf(x) || IsAfter(x, n));
			if (at < 0) at = list.Count - 1;
			for (var k = 0; k < list.Count; k++)
			{
				var cand = list[(at + k) % list.Count];
				if (cand is BaseButton { Disabled: true }) continue;
				cand.GrabFocus();
				return;
			}
		}).CallDeferred();
	}

	private static bool IsAfter(Node a, Node b)
	{
		// tree order: is a after b?
		var pa = new List<int>(); for (var n = a; n != null; n = n.GetParent()) pa.Insert(0, n.GetIndex());
		var pb = new List<int>(); for (var n = b; n != null; n = n.GetParent()) pb.Insert(0, n.GetIndex());
		for (var i = 0; i < Math.Min(pa.Count, pb.Count); i++) if (pa[i] != pb[i]) return pa[i] > pb[i];
		return pa.Count > pb.Count;
	}

	/// <summary>Disables a ticket and takes it out of the Tab order, or brings it back.</summary>
	public static void SetLive(BaseButton b, bool live)
	{
		b.Disabled = !live;
		b.FocusMode = live ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
	}

	private static readonly Dictionary<string, WeakReference<Control>> _groupHome = new();

	/// <summary>
	/// Makes a control one of a group that is a single stop for Tab (the jars of the drug shelf, which
	/// the arrows walk): Tab passes the rest of the group, and coming back to it lands on the member
	/// last in hand.
	/// </summary>
	public static void Group(Control c, string group)
	{
		c.SetMeta("tab_group", group);
		c.FocusEntered += () => _groupHome[group] = new WeakReference<Control>(c);
	}

	/// <summary>
	/// Moves the keyboard to the next or the previous stop under a root, in reading order and round
	/// again at the ends, passing shut tickets and treating a group as one stop. False if there is
	/// nowhere to go.
	/// </summary>
	public static bool Step(Control root, Control? owner, bool next)
	{
		var items = Focusables(root).Where(c => !(c is BaseButton { Disabled: true })).ToList();
		if (items.Count == 0) return false;
		static string? G(Control c) => c.HasMeta("tab_group") ? (string)c.GetMeta("tab_group") : null;
		int Move(int i) => (i + (next ? 1 : -1) + items.Count) % items.Count;
		var at = owner == null ? -1 : items.IndexOf(owner);
		var to = at < 0 ? (next ? 0 : items.Count - 1) : Move(at);
		var from = at >= 0 ? G(items[at]) : null;
		if (from != null)
			for (var n = 0; n < items.Count && G(items[to]) == from; n++) to = Move(to);
		if (G(items[to]) is { } g && g != from)
			to = _groupHome.TryGetValue(g, out var w) && w.TryGetTarget(out var home) && GodotObject.IsInstanceValid(home) && items.Contains(home)
				? items.IndexOf(home)
				: items.FindIndex(c => G(c) == g);
		items[to].GrabFocus();
		return true;
	}

	public static List<Control> Focusables(Control root)
	{
		var list = new List<Control>();
		void Walk(Node n)
		{
			foreach (var k in n.GetChildren())
			{
				if (k is Control c && !c.IsQueuedForDeletion())
				{
					if (!c.Visible) continue;
					if (c.FocusMode == Control.FocusModeEnum.All) list.Add(c);
				}
				Walk(k);
			}
		}
		Walk(root);
		return list;
	}

	public static void QuietScrollbar(ScrollContainer sc)
	{
		var bar = sc.GetVScrollBar();
		var track = new StyleBoxFlat { BgColor = new Color(Paper, 0.06f) };
		track.ContentMarginLeft = track.ContentMarginRight = 3;
		var grab = new StyleBoxFlat { BgColor = new Color(Paper, 0.45f) };
		grab.SetCornerRadiusAll(3);
		var hot = (StyleBoxFlat)grab.Duplicate();
		hot.BgColor = new Color(Paper, 0.8f);
		bar.AddThemeStyleboxOverride("scroll", track);
		bar.AddThemeStyleboxOverride("grabber", grab);
		bar.AddThemeStyleboxOverride("grabber_highlight", hot);
		bar.AddThemeStyleboxOverride("grabber_pressed", hot);
		bar.CustomMinimumSize = new Vector2(8, 0);
	}

	/// <summary>A thin ink scrollbar, for a scroll printed on the paper itself (a column of the proof).</summary>
	public static void InkScrollbar(ScrollContainer sc, Color? ink = null)
	{
		var on = ink ?? Ink;
		var bar = sc.GetVScrollBar();
		var track = new StyleBoxFlat { BgColor = new Color(on, 0.07f) };
		track.ContentMarginLeft = track.ContentMarginRight = 2;
		var grab = new StyleBoxFlat { BgColor = new Color(on, 0.5f) };
		grab.SetCornerRadiusAll(3);
		var hot = (StyleBoxFlat)grab.Duplicate();
		hot.BgColor = new Color(on, 0.8f);
		bar.AddThemeStyleboxOverride("scroll", track);
		bar.AddThemeStyleboxOverride("grabber", grab);
		bar.AddThemeStyleboxOverride("grabber_highlight", hot);
		bar.AddThemeStyleboxOverride("grabber_pressed", hot);
		bar.CustomMinimumSize = new Vector2(7, 0);
	}

	/// <summary>A sheet of paper with a double rule: an outer ink border and a fine inner one.</summary>
	public static PanelContainer Slip(Control body, int pad = 16, int minWidth = 0)
	{
		var inner = Panel(body, Box(new Color(0, 0, 0, 0), Ink, 1, pad));
		var outer = Panel(inner, Box(Paper, Ink, 3, 4));
		outer.CustomMinimumSize = new Vector2(minWidth, 0);
		return outer;
	}
}
