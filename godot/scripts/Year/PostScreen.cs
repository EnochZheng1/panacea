using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// 1887, at the table: the sack, tipped out; the rack that the letters are sorted by; the scales; and the
/// till. Eight letters are face up, and there is oil enough to open a few of them. All of the others are
/// answered by the rack.
/// </summary>
public partial class PostScreen : Control
{
	private enum Side { Sack, Rack, Scales, Till }

	private readonly YearMain _main;
	private readonly Control _body = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly PostTable _table = new();
	/// <summary>Whatever's in the air over it: letters, for the most part.</summary>
	private readonly PostFlight _air = new();
	private Game G => _main.G;
	/// <summary>Where the proprietor was at the table, when he went off to the back room, and which hole he was at.</summary>
	private static int _month;
	private static Side _side;
	private static int _hole;
	/// <summary>A word that has been put up with nothing under it yet, or a letter with no word.</summary>
	private static readonly Dictionary<int, Hole> Half = new();

	public PostScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		var fresh = _month != G.S.Month;
		if (fresh) { _month = G.S.Month; _side = Side.Sack; _hole = 0; Half.Clear(); }
		Rehearsal.Begin(main);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(_table);
		AddChild(_body);
		AddChild(_air);
		AddChild(new Prompter { Away = () => _main.HasCard, Cards = () => _body.GetChildren().OfType<Button>(), Hurries = false });
		// the sack's only tipped out once in a quarter
		_tip = fresh && G.S.Sack.All(id => !G.S.Opened.Contains(id));
		Draw(null);
	}
	private bool _tip;

	public override void _ExitTree() => Voice.Stop();

	/// <summary>Forgets where he was, for a game that's begun again.</summary>
	public static void Forget() => _month = 0;

	private void To(Side side, string? focus = null) { _side = side; Sfx.Play("page_turn"); Draw(focus); }

	private void Draw(string? focus)
	{
		Kit.Clear(_body);
		// (a fiddle while there's the sack to go through, and a xylophone at the rack)
		Music.Bring("sack", _side == Side.Sack ? 0 : null);
		Music.Bring("rack", _side == Side.Rack ? 0 : null);
		_air.Finish();
		_table.Lay(G.Letter == null && _side == Side.Sack, G.Letter != null || _side == Side.Sack, G.Letters, G.S.Lamp, G.S.Sack.Count(G.IsOpen) - (_from != null && _shut && Motion.Now == Motion.Level.All ? 1 : 0));
		if (G.Letter != null) { Reading(); return; }
		var tabs = new (Side Side, string Name)[] { (Side.Sack, T("THE SACK")), (Side.Rack, T("THE RACK")), (Side.Scales, T("THE SCALES")), (Side.Till, T("THE TILL")) };
		var x = 24f;
		foreach (var (side, name) in tabs)
		{
			var on = side == _side;
			var b = Print.Button(name, 16, sound: "slip");
			b.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Paper : Print.Ink, Print.Paper, 2, 4));
			b.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Paper : new Color("3a3434"), Print.Paper, 3, 4));
			foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(c, on ? Print.Ink : Print.Paper);
			Dark(b);
			b.Pressed += () => To(side, "tab" + side);
			_body.AddChild(Kit.At(b, x, 62, 180, 34));
			if (focus == "tab" + side) YearMain.Start(b);
			x += 188;
		}
		var tab = focus?.StartsWith("tab") == true;
		switch (_side)
		{
			case Side.Sack: Sack(tab); break;
			case Side.Rack: Rack(focus, tab); break;
			case Side.Scales: Scales(focus, tab); break;
			default: _body.AddChild(new TillPage(_main, tab)); Foot(false); break;
		}
	}

	/// <summary>Words on the table have a bit of the dark to themselves, or the grain would run through them.</summary>
	private static Label OnBlack(Label l)
	{
		var box = Print.Box(new Color(Print.Ink, 0.88f), Print.Ink, 0, 0);
		box.ExpandMarginLeft = box.ExpandMarginRight = 5; box.ExpandMarginTop = box.ExpandMarginBottom = 1;
		l.AddThemeStyleboxOverride("normal", box);
		return l;
	}

	private static void Dark(Button b)
	{
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 2, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 4;
		b.AddThemeStyleboxOverride("focus", ring);
	}

	/// <summary>The way on, along the foot, and what is still wanted before the post can go.</summary>
	private void Foot(bool start, string want = "")
	{
		var sack = _side == Side.Sack;
		if (!G.CanSend) want = G.S.Rest.Length == 0 ? T("Whoever hasn’t used one of your words goes in the last hole, and there’s nothing in it to send them.") : T("There’s a hole that sends powders, and there isn’t a powder weighed out.");
		// (the heap's where it would be, at the sack)
		if (sack) _body.AddChild(Kit.At(OnBlack(Kit.Italic(want, 18, color: Print.Paper)), 836, 676, 420)); else _body.AddChild(Kit.At(OnBlack(Kit.Italic(want, 19, color: Print.Paper)), 24, 736, 800));
		var on = Kit.Lever(sack ? T("TO THE RACK ☞") : T("TO THE COPY DESK ☞"), 420, 60, () => { if (sack) { To(Side.Rack); return; } if (G.ToDesk()) _main.Show(); }, 23);
		on.Disabled = !sack && !G.CanSend;
		on.AddThemeColorOverride("font_disabled_color", new Color(Print.Paper, 0.6f));
		on.AddThemeStyleboxOverride("disabled", Print.Box(Print.Ink, new Color(Print.Paper, 0.5f), 2, 8));
		_body.AddChild(Kit.At(on, 836, 726, 420, 60));
		if (on.Disabled)
		{
			// the lever says itself what it's waiting for
			var words = on.Text;
			var lacks = G.S.Rest.Length == 0 ? T("There’s nothing in the last hole.") : T("There isn’t a powder weighed out.");
			on.Text = "";
			on.SetMeta("card", words + " | " + lacks);
			foreach (var (l, y) in new[] { (Kit.Wood(words, 19, HorizontalAlignment.Center, new Color(Print.Paper, 0.7f), wrap: false), 6f), (Kit.Italic(lacks, 18, HorizontalAlignment.Center, Print.Paper, wrap: false), 32f) }) { l.MouseFilter = MouseFilterEnum.Ignore; on.AddChild(Kit.At(l, 0, y, 420, 24)); }
		}
		if (start) YearMain.Start(on);
	}

	// ---------- the sack ----------

	private void Sack(bool tab)
	{
		var v = Kit.Column(2);
		v.AddChild(OnBlack(Kit.Roman(F($"{Game.Cap(Game.Count(G.Letters))} letters, and a quarter in each. These are the eight that landed face up."), 19, color: Print.Paper)));
		_body.AddChild(Kit.At(v, 24, 102, 840));
		// it's the same of all of them, so it's said once
		if (G.S.Sack.FirstOrDefault(id => !G.S.Opened.Contains(id)) is { } any && G.S.Lamp > 0)
		{
			var opens = G.Chips(G.ForecastOpen(any));
			var row = new Tickets(opens, 400);
			_body.AddChild(Kit.At(row, 1256 - row.Wide, 100, 400, Tickets.High));
			_body.AddChild(Kit.At(OnBlack(Kit.Italic(T("To open one:"), 20, HorizontalAlignment.Right, Print.Paper, wrap: false)), 1256 - row.Wide - 208, 101, 200));
		}
		else _body.AddChild(Kit.At(OnBlack(Kit.Italic(T("There’s no more oil until the next sack."), 19, HorizontalAlignment.Right, Print.Paper)), 756, 102, 500));
		Control? first = null;
		var places = new List<Rect2>();
		var lying = new List<(Envelope Face, Label Says)>();
		for (var i = 0; i < G.S.Sack.Count; i++)
		{
			var l = G.C.LetterBy[G.S.Sack[i]];
			var x = 26 + i % 4 * 312f; var y = 140 + i / 4 * 292f;
			Envelope? it = null;
			it = new Envelope(G, l, () => Open(l, it!));
			_body.AddChild(Kit.At(it, x, y, 292, 166));
			it.Lie(i);
			var says = OnBlack(Kit.Italic(G.Fill(l.Outside), 17, color: new Color(Print.Paper, it.Disabled ? 0.72f : 1f)));
			_body.AddChild(Kit.At(says, x, y + 174, 292));
			places.Add(new Rect2(x, y, 292, 166));
			lying.Add((it, says));
			if (!it.Disabled) first ??= it;
		}
		if (_tip && Motion.Now == Motion.Level.All)
		{
			// (they can be taken up from the first, whatever they look like)
			foreach (var (face, says) in lying) face.Modulate = says.Modulate = Colors.Transparent;
			var c = Cues.On(_body);
			_table.Tip(c, _air, places, n => { if (n < lying.Count && IsInstanceValid(lying[n].Face)) { lying[n].Face.Turn(); lying[n].Says.Modulate = Colors.White; } });
			_air.With(c, 0);
			c.Go();
		}
		_tip = false;
		Foot(!tab && first == null);
		if (!tab && first != null) YearMain.Start(first);
	}

}
