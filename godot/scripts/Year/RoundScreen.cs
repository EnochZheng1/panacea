using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// How much the still can make, and who is having it: a crate for each dozen, black for the doors and ruled for the counter. They're
/// put down one at a time as they're promised, and whatever's past the line stands crooked, since there won't be any such crate.
/// </summary>
public partial class StillBar : Control
{
	private readonly int _can, _counter, _doors, _was;
	private int _more;
	private float _t = 9;
	/// <param name="was">How many the doors had until now.</param>
	public StillBar(Game g, int? was = null)
	{
		(_can, _counter, _doors) = (g.Capacity, g.CounterWants, g.Committed);
		_was = was ?? _doors;
		MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(0, 22);
		if (_was == _doors || Motion.Now == Motion.Level.None) return;
		Ready += () => Cues.On(this).Over(0, 0.16f + 0.03f * Math.Abs(_doors - _was), f => { _t = f * (0.16f + 0.03f * Math.Abs(_doors - _was)); QueueRedraw(); }, Ease.Even).At(0.6f, () => { _t = 9; QueueRedraw(); }).Go();
		if (_doors > _was) Sfx.Run("crate", Math.Min(4, _doors - _was), 0.07f, -5, 900, fall: 1);
	}
	/// <summary>How many more there would be, if what's being looked at were sent.</summary>
	public int Would { set { if (_more == value) return; _more = value; QueueRedraw(); } }

	public override void _Draw()
	{
		var most = (float)Math.Max(_can, Math.Max(_doors + _counter + Math.Max(0, _more), _was));
		var one = (Size.X - 6) / most; var h = Size.Y;
		DrawRect(new Rect2(0, 0, Size.X, h), Kit.White);
		DrawRect(new Rect2(1, 1, Size.X - 2, h - 2), Print.Ink, false, 2.5f);
		var gap = one > 6 ? 1.6f : 1;
		var at = 0;
		void Crate(int kind, float up = 0)
		{
			var past = at >= _can;
			var r = new Rect2(3 + at * one + gap / 2, 4 - up, Math.Max(1.6f, one - gap), h - 8);
			at++;
			DrawSetTransform(past ? r.GetCenter() + new Vector2(0, 2) : Vector2.Zero, past ? 0.22f : 0);
			if (past) r.Position = -r.Size / 2;
			if (kind == 0) DrawRect(r, Print.Ink);
			else if (kind == 1) { DrawRect(r, Print.Ink, false, 1.3f); for (var y = r.Position.Y + 3.5f; y < r.End.Y - 1; y += 3.5f) DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), Print.Ink, 1.2f); }
			else DrawRect(r.Grow(-0.4f), Print.Ink, false, 1.8f);
			DrawSetTransform(Vector2.Zero, 0);
		}
		for (var i = 0; i < _doors; i++) { var f = i < _was ? 1 : Math.Clamp((_t - 0.03f * (i - _was)) / 0.16f, 0, 1); if (f > 0) Crate(0, 30 * (1 - f * f)); else at++; }
		for (var i = 0; i < _more; i++) Crate(2);
		for (var i = 0; i < _counter; i++) Crate(1);
		// (those that aren't wanted go off the top)
		for (var i = _doors; i < _was; i++) { var f = Math.Clamp((_t - 0.03f * (_was - 1 - i)) / 0.16f, 0, 1); if (f < 1) { at = i; Crate(0, 30 * f * f); } }
		if (_can < most) { var x = 3 + _can * one; DrawRect(new Rect2(x - 3, -5, 6, h + 10), Kit.White); DrawRect(new Rect2(x - 2, -5, 4, h + 10), Print.Ink); }
	}
}

/// <summary>The keeper of a door, at the hatch in it: as much as can be seen of them.</summary>
public partial class Hatch : Control
{
	public Puppet P { get; }
	public string Who { get; }
	public VoiceDef Voice { get; }
	private static readonly Vector2 Hole = new(92, 98);
	public Hatch(CastDef who, float tall)
	{
		Who = who.Id;
		Voice = VoiceCast.Of(who.Id, who.Name, who.Cut, who.Sex);
		MouseFilter = MouseFilterEnum.Ignore;
		Size = CustomMinimumSize = new Vector2(Hole.X, tall);
		var clip = new Control { ClipContents = true, Position = new Vector2(4, 4), Size = Size - new Vector2(8, 8), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(clip);
		clip.AddChild(new ColorRect { Color = Kit.White, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		P = new Puppet(who.Cut, 286, new Vector2(clip.Size.X / 2, 300)) { Halo = 2, TalksWith = false };
		// (whoever they are, it's their face that's at the hole. They have to have stood up before they know where it is)
		P._Process(0.02);
		var stand = new Control { Position = new Vector2(clip.Size.X * 0.5f, clip.Size.Y * 0.6f) - P.Mouth, MouseFilter = MouseFilterEnum.Ignore };
		stand.AddChild(P);
		clip.AddChild(stand);
	}
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Print.Ink);
		// the little door that's been opened to look out of
		DrawRect(new Rect2(1.5f, 1.5f, Size.X - 3, Size.Y - 3), Kit.White, false, 1);
	}
}

/// <summary>What's been bought, with PAID on it, on its way to the shop.</summary>
public sealed partial class PaidFor : Prop
{
	private readonly string _what;
	public PaidFor(string what) { _what = what; Size = new Vector2(230, 58); PivotOffset = Size / 2; }
	public override void _Draw()
	{
		DrawRect(new Rect2(4, 5, 230, 58), new Color(Print.Ink, 0.2f));
		DrawRect(new Rect2(0, 0, 230, 58), Print.Ink); DrawRect(new Rect2(2.5f, 2.5f, 225, 53), Kit.White);
		var size = 17;
		while (size > 10 && Print.Rye.GetStringSize(_what, HorizontalAlignment.Left, -1, size).X > 210) size--;
		DrawString(Print.Rye, new Vector2(10, 24), _what, HorizontalAlignment.Left, 212, size, Print.Ink);
		DrawSetTransform(new Vector2(166, 40), -0.16f);
		var w = Print.Rye.GetStringSize(T("PAID"), HorizontalAlignment.Left, -1, 22).X;
		DrawRect(new Rect2(-w / 2 - 7, -13, w + 14, 25), Print.Ink, false, 2.6f);
		DrawString(Print.Rye, new Vector2(-w / 2, 8), T("PAID"), HorizontalAlignment.Left, -1, 22, Print.Ink);
	}
}

/// <summary>
/// The round: which doors in the ward get which bottle, what the shop buys, what is put by, and
/// which one door the proprietor goes and looks behind.
/// </summary>
public partial class RoundScreen : Control
{
	private readonly YearMain _main;
	private readonly WardMap _map;
	private readonly Control _panel = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _face = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _over = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private const float X = 838, W = 418;
	private Game G => _main.G;
	private string? _door;
	private Hatch? _hatch;
	private string? _close;
	private Control? _hole;
	private StillBar? _bar;
	private bool _going;

	/// <summary>What's been said on the map already, so that nobody says it twice: who asked for what, and why they've ordered more.</summary>
	private static readonly HashSet<string> Said = new();

	public RoundScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_map = Kit.At(new WardMap(G), 22, 66, WardMap.Wide, WardMap.High);
		AddChild(_map);
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, X - 14, 66, W + 28, 724));
		AddChild(_panel);
		AddChild(_face);
		AddChild(_over);
		// whoever has only just asked comes first, and then the door he has been to
		_door = main.Door is { } d && (d == "" || G.D(d).Open) ? main.Door : G.DoorFirst is { } most ? most : G.Doors.FirstOrDefault(x => G.D(x.Id) is { Remedy: null, Changed: 0, Shut: false })?.Id;
		if (_door == "") _door = null;
		Draw(null);
		// (back from behind a door: up out of the street)
		var from = _door;
		Ready += () => Scenery.Opens(_over, from == null ? null : new Vector2(22, 66) + WardMap.At(G.C.DoorBy[from]), from == null ? null : f => _map.Near(from, 1 - f));
	}

	/// <summary>Any key or click puts whatever's going on at its end, and does what it does besides.</summary>
	public override void _Input(InputEvent e)
	{
		if (e is not (InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true }) || _main.HasCard || !Cues.Busy) return;
		if (e is InputEventKey { Keycode: Key.Shift or Key.Ctrl or Key.Alt or Key.Meta }) return;
		Cues.FinishAll();
	}

	public override void _Process(double delta) => Place();

	/// <summary>The hatch is let into the page wherever the words have left room for it.</summary>
	private void Place()
	{
		if (_hatch == null || _hole == null || !IsInstanceValid(_hole) || !_hole.IsInsideTree()) return;
		_hatch.Position = _hole.GlobalPosition - _face.GlobalPosition;
	}

	private void Pick(string? door)
	{
		if (_going || _door == door) { return; }
		Cues.FinishAll();
		_door = door; _main.Door = door ?? "";
		Draw("token");
	}

	/// <summary>Sets the page, and the tickets on the map; the map itself goes on with what it was doing.</summary>
	/// <param name="was">How many dozens were promised until now.</param>
	private void Draw(string? focus, int? was = null)
	{
		_map.Clear();
		Kit.Clear(_panel);
		_hole = null; _tell = null;
		Control? grab = null;
		var home = _map.Token(G.Fill(T("Dr. {dr}")), G.Buys.Any() ? T("the shop: things to buy") : T("the shop"), WardMap.Home, false, _door == null, null, () => Pick(null));
		if (_door == null) grab = home;
		foreach (var d in G.Doors)
		{
			var x = G.D(d.Id);
			var r = x.Remedy == null ? null : G.Remedy(x.Remedy);
			var note = x.Shut ? T("shut") : x.Left ? T("has sent elsewhere") : r == null ? x.Back ? T("it came back") : x.Editions == 0 && !(d.Closed != null && G.Holds(d.Closed)) ? T("would like some") : T("nothing sent") : G.Spoiled(d) ? T("will be sent back") : (LargePrint.Level > 0 ? F($"{x.Dozens} dozen, {Game.Signed(G.Worth(d.Id, r.Id))}") : F($"{x.Dozens} dozen, {Game.Signed(G.Worth(d.Id, r.Id))} a month")) + (x.Moved > 0 ? " ▲" : x.Moved < 0 ? " ▼" : "");
			var b = _map.Token(d.Name, note, WardMap.At(d), r != null, _door == d.Id, r == null ? null : WardMap.Cut(r.Id), () => Pick(d.Id), d.Id);
			if (x.Moved != 0 && G.WhyMoved(d.Id) is { Length: > 0 } why) KeyboardAid.Note(b, why);
			if (_door == d.Id) grab = b;
		}

		// the still, at the head of the page
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(G.Committed == 0 ? F($"The still makes {G.Capacity} dozen a month") : F($"{Game.Cap(Game.Count(G.Committed))} of {Game.Count(G.Capacity)} dozen are promised"), 17));
		var bar = _bar = new StillBar(G, was);
		KeyboardAid.Explain(bar, (G.Committed == 0 ? T("Nothing is promised to other shops yet.") : F($"{Game.Cap(Game.Count(G.Committed))} dozen are promised to other shops (black).")) + Space + F($"About {Game.Count(G.CounterWants)} dozen will sell at your own counter (lined)."));
		v.AddChild(bar);
		var over = G.Committed + G.CounterWants - G.Capacity;
		v.AddChild(Kit.Italic(G.Committed > G.Capacity ? F($"That’s {Game.Count(G.Committed - G.Capacity)} dozen more than there is. Somebody will have to go without.") : G.Committed == G.Capacity ? T("There’ll be nothing left for the counter.") : over > 0 ? T("Some at the counter will be turned away.") : over < 0 ? F($"Your own counter wants about {Game.Count(G.CounterWants)}. {Game.Cap(Game.Count(-over))} dozen to spare.") : T("That’s all of it."), 18));
		v.AddChild(Print.Rule(2f, 0));
		if (_door is { } id) Door(v, G.C.DoorBy[id], ref grab, focus); else Shop(v, ref grab, focus);
		if (_door == null || _hole == null) { _hatch?.QueueFree(); _hatch = null; }
		var clip = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, X, 76, W, 614);
		clip.AddChild(Kit.At(v, 0, 0, W));
		_panel.AddChild(clip);
		Place();
		_tell?.Invoke();

		var on = Kit.Lever(T("TO THE COPY DESK ☞"), W, 58, () => { if (!_going && G.ToDesk()) Leave(); }, 23);
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0);
		on.AddThemeStyleboxOverride("focus", ring);
		_panel.AddChild(Kit.At(on, X, 696, W, 54));
		// (on the water, where there's nothing sent)
		if (HintHere.Of(G, 560) is { } hint) { hint.Position = new Vector2(34, 742); _panel.AddChild(hint); }
		var made = G.S.Remedies.ToList();
		var bw = (W - 6 * (made.Count - 1)) / made.Count;
		for (var i = 0; i < made.Count; i++)
		{
			var rid = made[i].Id;
			var b = Print.Button(F($"MIX {G.Short(G.Remedy(rid)!).ToUpperInvariant()}"), 12);
			b.CustomMinimumSize = new Vector2(bw, 28);
			KeyboardAid.Note(b, T("To the back room."));
			b.Pressed += () => { if (!_going) _main.ShowBackRoom(rid); };
			_panel.AddChild(Kit.At(b, X + i * (bw + 6), 756, bw, 28));
		}
		YearMain.Start(focus == null && !G.Doors.Any() ? on : grab ?? on);
	}
	/// <summary>What whoever's at the hatch has to say, once the page is set.</summary>
	private Action? _tell;

	/// <summary>The month's round is settled: every barrow goes out at once, and the desk's behind them.</summary>
	private void Leave()
	{
		_going = true;
		Cues.FinishAll();
		var c = Cues.On(this);
		var gone = _map.Out(c);
		c.At(gone, _main.Show);
		c.Go();
	}

	/// <summary>Goes round to a door: down into its street, till there's only the door.</summary>
	private void GoAndLook(string door)
	{
		_going = true;
		Cues.FinishAll();
		_main.Door = door;
		var at = new Vector2(22, 66) + WardMap.At(G.C.DoorBy[door]);
		Sfx.Play("steps_boots", -4, at: at.X);
		Scenery.Closes(_over, at, 0.44f, f => _map.Near(door, f), () => { _main.Show(); Sfx.Play("knock"); });
	}

	/// <summary>One door: who keeps it, what they ask for, and what they are to have.</summary>
	/// <param name="tight">There's more to be said about this one than there's page: he's drawn smaller, and what would be said three times is said once.</param>
	private void Door(VBoxContainer v, DoorDef d, ref Control? grab, string? focus, bool tight = false)
	{
		var before_ = v.GetChildCount();
		// (once it's been set close for somebody it stays so, or whoever's at the hatch would be sent away and fetched again at every press)
		tight |= _close == d.Id;
		var x = G.D(d.Id);
		var keeper = G.C.CastBy[d.Keeper];
		var row = Kit.Row(12);
		var spoiled = G.Spoiled(d);
		var tall = tight ? 72 : spoiled ? 88 : LargePrint.Level > 0 ? 92 : 98;
		// (a hole in the page, for the hatch: whoever's at it stays there while the page is set again)
		var hole = _hole = new Control { CustomMinimumSize = new Vector2(92, tall), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
		if (_hatch is { } was && (was.Who != keeper.Id || was.P.Cut != keeper.Cut || was.Size.Y != tall)) { was.QueueFree(); _hatch = null; }
		var fresh = _hatch == null;
		if (_hatch == null) _face.AddChild(_hatch = new Hatch(keeper, tall));
		var hatch = _hatch;
		row.AddChild(hole);
		var w = Kit.Column(3);
		w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		w.Alignment = BoxContainer.AlignmentMode.Center;
		w.AddChild(Kit.Wood(d.Name, 22));
		w.AddChild(Kit.Italic(F($"{keeper.Name}, {(d.Street.StartsWith("Two ") || d.Street.StartsWith("The ") ? char.ToLowerInvariant(d.Street[0]) + d.Street[1..] : d.Street)}."), 17));
		if (!tight) w.AddChild(Kit.Roman(d.Is, 18));
		row.AddChild(w);
		v.AddChild(row);
		var whole = G.PriceAt(d, "panacea");
		var small = G.PriceAt(d, "syrup");
		// what they ask for is not the same once they have somebody to do without it
		var asks = d.Closed != null && G.Holds(d.Closed) && G.C.Copy.TryGetValue("asks:" + d.Id, out var now) ? now[0] : d.Asks;
		// (what it would bring in is on the tickets of whatever could go; how much goes is the same for all of them, and is said here)
		var could = G.S.Remedies.Any(r => r.Made && (x.Remedy == r.Id || G.Refusal(d.Id, r.Id) == null));
		var says = Kit.Roman(x.Left ? asks : could ? F($"{asks} Takes {Game.Count(x.Dozens)} dozen a month.") : F($"{asks} Takes {Game.Count(x.Dozens)} dozen a month, at {whole}c. a bottle{(small < whole ? F($", or {small}c. for the small one") : "")}."), 18);
		v.AddChild(says);
		if (x.Shut) { v.AddChild(Kit.Italic(T("You have shut this door."), 19)); return; }
		Label? because = null;
		if (x.Left) v.AddChild(Kit.Italic(G.C.Copy["left"][0], 18));
		else if (G.WhyMoved(d.Id) is { Length: > 0 } why && x.Remedy != null) v.AddChild(because = Kit.Italic(why, 18));
		if (fresh) _tell = () =>
		{
			// the first time he's looked at he says what he's after, and after that only what's new
			if (Said.Add($"{G.Seed} {d.Id} {asks}")) Talk.Type(says, says, hatch.P, Heard.Aloud(hatch.Voice, says.Text));
			else if (because != null && Said.Add($"{G.Seed} {G.S.Month} {d.Id}")) Talk.Type(because, because, hatch.P, Heard.Aloud(hatch.Voice, because.Text));
			if (because != null) { Said.Add($"{G.Seed} {G.S.Month} {d.Id}"); hatch.P.React(x.Moved > 0 ? Mood.Glad : Mood.Sad); }
		};
		if (spoiled) v.AddChild(Kit.Wood(T("It isn’t what they asked for now. It will come back."), 16));
		var made = G.S.Remedies.Where(r => r.Made).ToList();
		// when nothing can go, and for the one reason, it is said once
		var all = x.Remedy == null && made.Count > 1 && made.Select(r => G.Refusal(d.Id, r.Id)).Distinct().ToList() is [{ } same] ? same : null;
		if (all != null) v.AddChild(Kit.Wood(all, 16));
		// a word that was given about this door is broken by any of them: it's said once, over them all
		var given = made.Where(r => x.Remedy != r.Id && G.Refusal(d.Id, r.Id) == null).Select(r => G.Word(d.Id, r.Id)).Distinct().ToList() is [{ } word_] ? word_ : null;
		if (given != null) v.AddChild(Kit.Italic(given, 17));
		var plans = new List<(Remedy R, bool On, string? No, string Note, string Infant, List<Chip> Chips, float Tall, int Rows, int Folded)>();
		foreach (var r in made)
		{
			var on = x.Remedy == r.Id;
			var no = on ? null : G.Refusal(d.Id, r.Id);
			// what was said to somebody, and what they'll make of a bottle with nothing in it
			var word = no == null && !on && given == null ? G.Word(d.Id, r.Id) : null;
			var note = no != null && all != null ? "" : no ?? (on && spoiled ? T("It goes there, and it comes back. It clears nothing.") : on ? T("Goes there now.") : word ?? (d.Felt && !Game.IsFelt(r) ? G.C.Copy["unfelt"][0] : ""));
			// where it's infants who'll have it, what it does to one
			var infant = d.Audience == "mothers" && no == null ? Game.Does(r).Infant : "";
			if (infant.Length > 0) note = on || note.Length == 0 ? infant : infant + Space + note;
			// (the dozens are said over them; and there's no ticket for a name that hasn't anything to lose)
			var chips = no == null && !(on && spoiled) ? G.Chips(G.ForecastSend(d.Id, r.Id).Where(e => e.Kind != Stat.Still && !(e.Kind == Stat.Name && e.Amount == 0))) : new List<Chip>();
			if (tight) chips = chips.Select(c => c.Of is { Kind: Stat.Till, Why: "month" or "late" } of ? c with { Text = Game.Signed((long)of.Amount) } : c).ToList();
			// beside its name, if all of them go in there; under it, across the whole of the card, if they don't
			var lines = note.Length == 0 ? 0 : Kit.Lines(note, Print.FellIt, 18, W - 24);
			var beside = new Tickets(chips, W - 36 - Print.Rye.GetStringSize(F($"The {G.Short(r)}"), HorizontalAlignment.Left, -1, 16).X, 2);
			var low = (beside.Rows > 1 ? 66f : 42) + 22 * lines;
			var n = Enumerable.Range(1, 3).FirstOrDefault(n => new Tickets(chips, W - 24, n).Folded == 0, 3);
			plans.Add((r, on, no, note, infant, chips, beside.Folded == 0 && low < 92 ? low : Math.Max(92, 55 + 22 * lines + n * 30), beside.Folded == 0 && low < 92 ? 2 : n, beside.Folded));
		}
		// if that's more than there's page for, it's begun again with less round it; what's on the tickets is never what goes
		if (!tight && High(v) + plans.Sum(q => q.Tall + 6) + 56 + 2 * 24 > 614)
		{
			foreach (var c in v.GetChildren().Skip(before_)) { v.RemoveChild(c); c.QueueFree(); }
			_close = d.Id;
			Door(v, d, ref grab, focus, true);
			return;
		}
		foreach (var (r, on, no, note, infant, chips, tall2, rows, _) in plans)
		{
			var rid = r.Id;
			var b = Kit.Choice(F($"The {G.Short(r)}"), note, W, tall2, () =>
			{
				if (_going || on) return;
				if (no != null) { Refused(d.Id, says); return; }
				var before = G.Committed;
				if (G.Send(d.Id, rid)) Sent(d.Id, "send:" + rid, before);
			}, titleSize: 18, chips: chips, rows: rows);
			Ink(b, on);
			if (infant.Length > 0 && b.GetChildOrNull<Control>(0) is { } card) foreach (var l in card.GetChildren().OfType<Label>().Where(l => l.Text == note)) l.AddThemeFontOverride("font", Print.Fell);
			if (no != null)
			{
				// it can be tried: he'll come back with it
				b.AddThemeStyleboxOverride("normal", Print.Box(Print.Paper, Print.Ink, 1, 0)); b.AddThemeStyleboxOverride("hover", Print.Box(Print.Paper, Print.Ink, 2, 0));
				b.SetMeta("card", F($"The {G.Short(r)}") + " | " + F($"won’t be had there: {no}"));
			}
			else if (!on)
			{
				var bar = _bar; var more = d.Dozens == 0 ? 0 : x.Remedy != null ? 0 : x.Left ? Math.Max(3, d.Dozens - 3) : x.Dozens;
				void Show(int n) { if (bar != null && IsInstanceValid(bar)) bar.Would = n; }
				b.MouseEntered += () => Show(more); b.MouseExited += () => Show(0); b.FocusEntered += () => Show(more); b.FocusExited += () => Show(0);
			}
			v.AddChild(b);
			if (focus == "send:" + rid) grab = b;
		}
		var last = Kit.Row(8);
		var stop = Print.Button(x.Remedy == null ? T("NOTHING GOES THERE") : T("SEND NOTHING"), 14);
		stop.CustomMinimumSize = new Vector2((W - 8) / 2, 44);
		stop.Disabled = x.Remedy == null;
		if (x.Remedy != null) KeyboardAid.Note(stop, stop.TooltipText = Tickets.Spoken(G.Chips(G.ForecastSend(d.Id, null))));
		stop.Pressed += () =>
		{
			var before = G.Committed;
			if (_going || !G.Send(d.Id, null)) return;
			Cues.FinishAll();
			SoundCues.Stems(G); _main.Save();
			Draw("token", before);
			var c = Cues.On(_map); _map.Stop(c, d.Id); c.Go();
			hatch.P.React(Mood.Sad);
		};
		last.AddChild(stop);
		var can = G.CanLook(d.Id);
		var look = Print.Button(T("GO AND LOOK ☞"), 16, solid: can);
		look.CustomMinimumSize = new Vector2((W - 8) / 2, 44);
		look.Disabled = !can;
		look.Pressed += () => { if (!_going && G.Look(d.Id)) GoAndLook(d.Id); };
		last.AddChild(look);
		v.AddChild(last);
		v.AddChild(Kit.Italic(can ? G.SoFar(d.Id) + Space + (G.LooksLeft == 1 ? T("There’s time to go round to one door before the paper’s set.") : F($"There’s time to go round to {Game.Count(G.LooksLeft)} doors before the paper’s set.")) : G.LooksLeft == 0 ? T("You’ve been out already. The paper won’t wait for more.") : x.Editions == 0 ? G.S.Month < 20 && d.Id == "grady" && G.S.Flags.Contains("grady_hands") ? T("Bridie has only just come. Go in the summer.") : T("There’s nothing there of yours to see yet.") : x.LookedAt == G.S.Month ? T("You’ve been to that one this morning.") : x.Remedy == null ? T("Nothing goes there now.") : T("There’s nothing new to see there, for now."), 17));
	}

	/// <summary>How far down the page what's on it already comes. (It isn't laid out yet, so it's worked out.)</summary>
	private static float High(VBoxContainer v)
	{
		float Of(Control c, float w) => c switch
		{
			Label l => Kit.Lines(l.Text, l.GetThemeFont("font"), l.GetThemeFontSize("font_size"), w) * (l.GetLineHeight() + 1f),
			HBoxContainer h => h.GetChildren().OfType<Control>().Max(k => k is VBoxContainer c ? High(c, w - 104) : k.CustomMinimumSize.Y),
			_ => Math.Max(c.CustomMinimumSize.Y, 2),
		};
		static float High(VBoxContainer v, float w) => v.GetChildren().OfType<Label>().Sum(l => Kit.Lines(l.Text, l.GetThemeFont("font"), l.GetThemeFontSize("font_size"), w) * (l.GetLineHeight() + 1f) + 3);
		return v.GetChildren().OfType<Control>().Sum(c => Of(c, W) + 6);
	}

	/// <summary>It's been promised already, and saved: now the boy goes with it.</summary>
	private void Sent(string door, string focus, int before)
	{
		Cues.FinishAll();
		SoundCues.Stems(G);
		_main.Save();
		Draw(focus, before);
		var c = Cues.On(_map);
		var there = _map.Carry(c, door);
		if (_hatch is { } h) c.At(there, () => { if (IsInstanceValid(h)) h.P.React(G.Spoiled(G.C.DoorBy[door]) ? Mood.Refuse : Mood.Glad); });
		c.Go();
	}

	/// <summary>They won't have it, and he's back with the crate. Nothing's changed.</summary>
	private void Refused(string door, Label says)
	{
		Cues.FinishAll();
		Sfx.Play("refused");
		var c = Cues.On(_map);
		_map.Refuse(c, door);
		if (_hatch is { } h) c.At(0.28f, () => { if (IsInstanceValid(h)) h.P.React(Mood.Refuse); }).Utter(0.3f, "hm", h.Voice, default);
		c.Go();
		_ = says;
	}

	private static void Ink(Button b, bool on)
	{
		if (!on) { Ring(b); return; }
		b.AddThemeStyleboxOverride("normal", Print.Box(Kit.White, Print.Ink, 5, 0));
		Ring(b);
	}
	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));

	/// <summary>What the money is being put by for.</summary>
	public static string What(Game g) => g.Goal switch { "works" => T("the works on Water street"), "ward" => T("the six white beds"), _ => g.S.Flags.Contains("owns") ? T("the house next door") : T("Mr. Tuttle’s house") };
	/// <summary>Whether the proprietor pays rent to anybody but himself.</summary>
	public static bool Owns(Game g) => g.S.Flags.Contains("owns") || g.Goal == "house" && g.GoalDone;

	/// <summary>It's stamped, and carried off the page to the shop.</summary>
	private void Bought(string id, string what)
	{
		var from = _panel.GetViewport().GuiGetFocusOwner() is Button b && _panel.IsAncestorOf(b) ? b.GetGlobalRect().Position + new Vector2(20, 20) : new Vector2(X + 60, 420);
		if (!G.Buy(id)) return;
		Cues.FinishAll();
		SoundCues.Bought(id);
		_main.Save();
		Draw("bought");
		if (Motion.Now != Motion.Level.All) return;
		var slip = new PaidFor(what) { Position = from };
		_over.AddChild(slip);
		var to = new Vector2(22, 66) + WardMap.Home - slip.Size / 2;
		Cues.On(slip).Sound(0.02f, "stamp", -4, at: from.X).Over(0, 0.12f, f => slip.Scale = Vector2.One * (1.12f - 0.12f * f))
			.Over(0.3f, 0.4f, f => { slip.Position = from.Lerp(to, f) - new Vector2(0, 60 * MathF.Sin(f * MathF.PI)); slip.Scale = Vector2.One * (1 - 0.6f * f); slip.RotationDegrees = -8 * f; }, Ease.Both).At(0.72f, slip.QueueFree).Go();
	}

	/// <summary>The shop's own page: the till, what the money is for, and what it could buy.</summary>
	private void Shop(VBoxContainer v, ref Control? grab, string? focus)
	{
		var rent = G.S.Rent * G.Step;
		v.AddChild(Kit.Roman(F($"In the till, {Game.Money(G.S.Cash)}. ") + (rent < 0 ? F($"Mr. Tuttle’s room pays the wages, and {Game.Money(-rent)} over, by the time the paper’s out.") : F($"{(Owns(G) ? T("Wages") : T("Rent and wages"))}, {Game.Money(rent)}, will come out of what these two months take.")), 18));
		void Pay(string key, string title, int most, Action<int> pay, Func<int, List<Effect>> does, ref Control? grab)
		{
			v.AddChild(Kit.Wood(title, 17));
			var row = Kit.Row(6);
			foreach (var c in Kit.Sums(most, 2))
			{
				var b = Print.Button(c == most ? F($"ALL {Game.Money(c)}") : Game.Money(c), 15);
				b.CustomMinimumSize = new Vector2(118, 36);
				b.Pressed += () => { pay(c); Sfx.Play("coins"); _main.Save(); Draw(key); };
				row.AddChild(b);
				if (focus == key) grab = b;
			}
			if (row.GetChildCount() > 0) { v.AddChild(row); v.AddChild(new Foretold(row, W, Kit.Sums(most, 2).Select(c => G.Chips(does(c))).ToList())); } else v.AddChild(Kit.Italic(T("There’s nothing to do it with."), 17));
		}
		if (G.S.Debt > 0) Pay("settle", F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}. Pay him:"), Math.Min(G.S.Cash, G.S.Debt), c => G.Settle(c), G.ForecastSettle, ref grab);
		if (G.Goal != null)
		{
			var what = What(G);
			if (G.GoalDone) v.AddChild(Kit.Wood(F($"Paid for: {what}."), 17));
			else if (G.S.Debt == 0) Pay("putby", F($"For {what}: {Game.Money(G.S.PutBy)} saved, of {Game.Money(G.GoalCost)}. Save now:"), Math.Min(G.S.Cash, G.GoalCost - G.S.PutBy), c => G.PutBy(c), G.ForecastPut, ref grab);
			else v.AddChild(Kit.Italic(F($"For {what}: {Game.Money(G.S.PutBy)} put by, of {Game.Money(G.GoalCost)}. Mr. Tuttle comes first."), 17));
		}
		v.AddChild(Kit.Wood(T("What the shop could buy"), 19));
		var list = Kit.Column(7);
		list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		foreach (var b in G.Buys.OrderBy(b => b.Cost > G.S.Cash))
		{
			var bid = b.Id;
			var c = Kit.Choice(b.Label, b.Note, W - 18, new Tickets(G.Chips(G.ForecastBuy(bid)), W - 42, 2).Rows > 1 ? 132 : 104, () => { if (!_going) Bought(bid, b.Label); }, titleSize: 17, chips: G.Chips(G.ForecastBuy(bid)), rows: 2);
			Ring(c);
			c.Disabled = b.Cost > G.S.Cash;
			if (c.Disabled) c.Modulate = new Color(1, 1, 1, 0.62f);
			list.AddChild(c);
		}
		if (!G.Buys.Any()) list.AddChild(Kit.Italic(T("Nothing more that anybody is selling."), 18));
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(W, G.Goal != null && !G.GoalDone || G.S.Debt > 0 ? 300 : 372) };
		sc.AddChild(list);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
	}
}

/// <summary>The last day of 1886: the same map, door by door, and what was behind it.</summary>
public partial class DecemberScreen : Control
{
	private readonly YearMain _main;
	private readonly HashSet<string> _shut = new();
	private Game G => _main.G;

	public DecemberScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		if (G.S.Phase == Phase.Closed) Last(); else if (G.Goal != null && !G.GoalDone && G.S.Debt == 0 && G.S.Cash >= 100) Till(); else Tallied();
	}

	/// <summary>The map, and over it what the year was for, and what came of it.</summary>
	private void Tallied()
	{
		// (nobody has taken up the lantern yet)
		Door(0, still: true);
		AddChild(new TallyCard(G, 1886, T("THE MAP ☞"), () => Door(0), strip: true));
	}

	/// <summary>December's takings come in after the last round, and there is still something to be done with them.</summary>
	private void Till()
	{
		Kit.Clear(this);
		// the shop, shut, with the lamp over the till; and the money on the counter
		_shop = Year1885.Shop.For(_main);
		_shop.Evening(G);
		var C = HorizontalAlignment.Center;
		var what = RoundScreen.What(G);
		var wants = G.GoalCost - G.S.PutBy;
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood(T("The last of the money"), 34, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"December is in. There is {Game.Money(G.S.Cash)} in the till, and {Game.Money(G.S.PutBy)} put by for {what}, which wants {Game.Money(wants)} more."), 25, C));
		AddChild(Kit.At(Kit.Slip(v, 4, 26, Kit.White), 446, 236, 780));
		var enough = G.S.Cash >= wants;
		var most = Math.Min(G.S.Cash, wants);
		var pay = Kit.Choice(enough ? T("Pay it") : F($"Put by the {Game.Money(most)}"), enough ? F($"There will be {Game.Money(G.S.Cash - wants)} left to begin the year on.") : T("It won’t be enough. It would be nearer."), 602, 150, () => { G.PutBy(most); Sfx.Play("nickels"); _main.Save(); Tallied(); }, titleSize: 24, chips: G.Chips(G.ForecastPut(most)));
		var keep = Kit.Choice(T("Keep it in the till"), T("There’s always January."), 602, 150, () => { if (G.LeaveIt()) _main.Save(); Tallied(); }, titleSize: 24, chips: new List<Chip>());
		foreach (var b in new[] { pay, keep }) b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
		AddChild(Kit.At(pay, 32, 596, 602, 150));
		AddChild(Kit.At(keep, 646, 596, 602, 150));
		YearMain.Start(pay);
	}

	private Shop? _shop;
	public override void _ExitTree() { if (_shop != null && IsInstanceValid(_shop)) _shop.Rest(); }

	private WardMap? _map;
	private readonly Control _page = new() { MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>Any key or click puts whatever's going on at its end, and does what it does besides.</summary>
	public override void _Input(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: not (Key.Shift or Key.Ctrl or Key.Alt or Key.Meta) } or InputEventMouseButton { Pressed: true } && !_main.HasCard && Cues.Busy) Cues.FinishAll();
	}

	/// <summary>From door to door, with a lantern: there's nothing to be seen of the ward but what it falls on, and a lamp in every door that you've sent to.</summary>
	private void Door(int i, bool still = false)
	{
		var all = G.Where;
		var here = all[i];
		var d = here.Door;
		if (_map == null)
		{
			Kit.Clear(this);
			_shop?.Rest(); _shop = null;
			AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
			_map = Kit.At(new WardMap(G, night: true), 22, 66, WardMap.Wide, WardMap.High);
			AddChild(_map);
			AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 824, 66, 446, 720));
			AddChild(_page);
			_map.Lantern = WardMap.Home;
		}
		var map = _map;
		map.Clear();
		Kit.Clear(_page);
		var shop = map.Token(G.Fill(T("Dr. {dr}")), T("the shop"), WardMap.Home, false, false, null, () => { });
		shop.FocusMode = FocusModeEnum.None; shop.MouseFilter = MouseFilterEnum.Ignore; shop.Modulate = new Color("a39d93");
		Button? lit = null;
		foreach (var w in all)
		{
			var x = G.D(w.Door.Id);
			var b = map.Token(w.Door.Name, _shut.Contains(w.Door.Id) ? T("shut, from today") : w.Served ? F($"{w.Bottles:#,0} bottles") : T("nothing from here"), WardMap.At(w.Door), w.Served && !_shut.Contains(w.Door.Id), w == here, null, () => { }, w.Door.Id);
			b.FocusMode = FocusModeEnum.None;
			b.MouseFilter = MouseFilterEnum.Ignore;
			// (they're there, and that's all, until the lantern has come to them)
			b.Modulate = w == here ? Colors.White : new Color("a39d93");
			if (w == here) lit = b;
		}
		// what's behind this one is chalked up when you've got there; the others have been
		for (var k = 0; k < i; k++) map.Mark(all[k].Door.Id, 99);
		var c = Cues.On(this);
		var (from, to) = (map.Lantern, WardMap.At(d));
		if (lit != null) lit.Modulate = new Color("a39d93");
		c.Sound(0, "steps_snow", -3, at: 22 + from.X);
		c.Over(0, 0.5f, f => { map.Lantern = from.Lerp(to, f) - new Vector2(0, 16 * MathF.Abs(MathF.Sin(f * MathF.PI * 3)) * (1 - f)); if (lit != null && IsInstanceValid(lit) && f > 0.8f) lit.Modulate = Colors.White; }, Ease.Both);
		var strokes = here.Dead * 2;
		// (a door with a great many behind it isn't any slower for that)
		var each = Math.Min(0.12f, 3f / Math.Max(1, strokes));
		for (var k = 1; k <= strokes; k++)
		{
			var n = k;
			c.At(0.5f + k * each, () => map.Mark(d.Id, n));
			if (k % 2 == 1) c.Sound(0.5f + k * each, "chalk", -6, k % 4 == 1 ? 1 : 1.12f, at: 22 + to.X);
		}
		if (here.Dead > 0) c.Sound(0.75f + strokes * each, "knell");
		if (still) c.QueueFree(); else c.Go();
		var v = Kit.Column(12);
		v.AddChild(Kit.Italic(i == 0 ? T("The thirty-first of December, 1886. You have the map out, on the counter.") : F($"{Game.Cap(Game.Count(i + 1))} of {Game.Count(all.Count)}."), 19));
		v.AddChild(Print.Rule(2f, 0));
		var row = Kit.Row(14);
		var pic = new Control { CustomMinimumSize = new Vector2(104, 190), MouseFilter = MouseFilterEnum.Ignore };
		pic.AddChild(new Puppet(G.C.CastBy[d.Keeper].Cut, 186, new Vector2(52, 188)) { Sad = here.Dead > 0, TalksWith = false });
		row.AddChild(pic);
		var h = Kit.Column(4);
		h.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		h.Alignment = BoxContainer.AlignmentMode.Center;
		h.AddChild(Kit.Wood(d.Name, 28));
		h.AddChild(Kit.Italic(d.Street + Dot, 21));
		row.AddChild(h);
		v.AddChild(row);
		v.AddChild(Kit.Roman(here.Text, Wide(here.Text) > 300 ? 22 : 25));
		_page.AddChild(Kit.At(v, 842, 80, 410));
		void Next() { Sfx.Play("page_turn"); if (i + 1 < all.Count) { Door(i + 1); return; } if (G.ShutDoors(_shut.ToList())) { _main.Save(); Fates(); } }
		Button first;
		if (G.D(d.Id).Remedy != null)
		{
			// (all that it does is on it: there's no room for a door to be shut on something that wasn't said)
			var does = G.Chips(G.ForecastShut(d.Id));
			var rows = Enumerable.Range(1, 3).FirstOrDefault(n => new Tickets(does, 410 - 24, n).Folded == 0, 3);
			var high = Math.Max(92, 55 + 22 + rows * 30f);
			first = Kit.Choice(T("Go on sending to it"), F($"{Game.Cap(Game.Count(G.D(d.Id).Dozens))} dozen in January."), 410, 66, () => { _shut.Remove(d.Id); map.Unlit.Remove(d.Id); Next(); }, chips: new List<Chip>());
			var shut = Kit.Choice(T("Shut this door"), T("They’ll get it somewhere else, or they won’t."), 410, high, () => { _shut.Add(d.Id); map.Unlit.Add(d.Id); map.Lamps(); Sfx.Play("door_shut", 3, pitch: 0.85f, at: 22 + to.X); Sfx.After(0.12f, "lamp_out", 0, 22 + to.X); Next(); }, chips: does, rows: rows);
			foreach (var b in new[] { first, shut }) b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			_page.AddChild(Kit.At(first, 842, 780 - high - 74, 410, 66));
			_page.AddChild(Kit.At(shut, 842, 780 - high, 410, high));
		}
		else
		{
			first = Kit.Lever(i + 1 < all.Count ? T("THE NEXT DOOR ☞") : T("THE PEOPLE WHO CAME IN ☞"), 410, 64, Next, i + 1 < all.Count ? 23 : 19);
			first.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
			_page.AddChild(Kit.At(first, 842, 706, 410, 64));
		}
		YearMain.Start(first);
	}

	private void Fates()
	{
		_main.Strips(false);
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who came in"), 34), 48, 18, 900));
		var i = 0;
		var c = Cues.On(this);
		foreach (var f in G.Fates86)
		{
			var def = G.C.Cast.First(c => c.Name == f.Head);
			var alive = G.P(def.Id).Alive;
			var row = Kit.Row(14);
			var pic = new Control { CustomMinimumSize = new Vector2(104, 164), MouseFilter = MouseFilterEnum.Ignore };
			var cut = def.Id == "ellsworth" ? Kit.Ellsworth(G) : def.Cut;
			if (alive)
			{
				// they come on from the side they're on, one after another, and bow. The others don't
				var body = Body.Of(G, def.Id);
				var p = new Puppet(cut, 164, new Vector2(52, 164), left: i % 2 == 1) { Life = body.Life, Lids = body.Lids, Tremor = body.Tremor, TalksWith = false };
				pic.AddChild(p);
				var at = 0.12f + i * 0.16f; var side = i % 2 == 0 ? -420 : 420;
				if (Motion.Now == Motion.Level.All) { p.Visible = false; c.At(at, () => p.Visible = true); var foot = new Control { MouseFilter = MouseFilterEnum.Ignore }; pic.RemoveChild(p); foot.AddChild(p); pic.AddChild(foot); c.Over(at, 0.4f, f => foot.Position = new Vector2(side * (1 - f), -6 * MathF.Abs(MathF.Sin(f * MathF.PI * 4)))); c.At(at + 0.4f, () => { if (IsInstanceValid(p)) p.React(Mood.Bow); }); }
			}
			else
			{
				var gone = Kit.Picture(cut, 164);
				gone.Size = new Vector2(104, 164); gone.Modulate = new Color(1, 1, 1, 0.28f);
				pic.AddChild(gone);
			}
			row.AddChild(pic);
			var v = Kit.Column(4);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(f.Head, 21));
			v.AddChild(Kit.Roman(f.Body, 21));
			row.AddChild(v);
			// (what's said of them is said when they've come on)
			if (alive && Motion.Now == Motion.Level.All) { v.Modulate = Colors.Transparent; c.At(0.44f + i * 0.16f, () => v.Modulate = Colors.White); }
			AddChild(Kit.At(row, 48 + i % 2 * 606, 82 + i / 2 * 206, 580, 180));
			i++;
		}
		c.Go();
		var on = Kit.Lever(T("THE LAST OF IT ☞"), 420, 64, Last, 24);
		on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		AddChild(Kit.At(on, 812, 714, 420, 64));
		YearMain.Start(on);
	}

	private void Last()
	{
		Kit.Clear(this);
		Sfx.Play("stamp");
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(16);
		v.AddChild(Kit.Wood("1886", 60, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Italic(G.Ending, 27, C));
		v.AddChild(Print.Rule(2f, 0));
		var books = G.S.Books.Where(b => b.Month > Game.LastMonth).ToList();
		var dead = G.S.Deaths.Count(d => d.Of == "bottle" && d.Month > Game.LastMonth);
		var behind = G.S.Doors.Values.Sum(d => d.Dead);
		string People(int n) => n == 0 ? T("nobody") : n == 1 ? T("one person") : F($"{Game.Count(n)} people");
		var doors = G.S.Doors.Values.Count(d => d.Editions > 0);
		var over = Game.Cap(Game.Count(books.Sum(b => b.Bottles)));
		var sent = Game.Count(books.Sum(b => b.Round));
		v.AddChild(Kit.Roman((doors == 0 ? F($"{over} bottles over the counter, and not one through anybody else’s door.") : doors == 1 ? F($"{over} bottles over the counter, and {sent} through somebody else’s door.") : F($"{over} bottles over the counter, and {sent} through other people’s doors."))
			+ Space + (dead + behind == 0 ? T("Nobody died of it.") : F($"{Game.Cap(People(dead))} died of it that you had seen, and {People(behind)} that you hadn’t.")), 23, C));
		v.AddChild(Kit.Roman(F($"{G.GoalText} There is {Game.Money(G.S.Cash)} in the till.") + (G.S.Due > 0 ? F($" Harcourt’s owes you {Game.Money(G.S.Due)}. They’ll pay in February, like gentlemen.") : "") + (G.S.Debt > 0 ? F($" You owe Mr. Tuttle {Game.Money(G.S.Debt)}.") : ""), 23, C));
		AddChild(Kit.At(v, 170, 34, 940));
		// the people of the two years, those who are gone in gray
		var x = 265f;
		foreach (var (id, cut) in new[] { ("kraus", "wc_kraus"), ("bradford", "wc_widow"), ("ellsworth", Kit.Ellsworth(G)), ("marino", "wc_seamstress"), ("lucia", "wc_girl"), ("pell", "wc_clerk") })
		{
			// (those who are gone don't move)
			if (G.P(id).Alive) AddChild(new Puppet(cut, id == "lucia" ? 160 : 196, new Vector2(x, 610)) { Halo = 2, TalksWith = false });
			else AddChild(Kit.Figure(cut, id == "lucia" ? 160 : 196, new Vector2(x, 610), 0.24f));
			x += 150;
		}
		AddChild(Kit.At(Kit.Italic((G.S.Flags.Contains("jar") ? T("There’s a jar on the shelf, of something white, from coal.") : T("They’re making something white, in Strasburg, from coal.")) + T(" And somebody has written to you, from Ohio."), 20, C), 170, 628, 940));
		var on = Kit.Lever(T("ON TO 1887 ☞"), 420, 74, _main.NextYear, 28);
		on.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		AddChild(Kit.At(on, 430, 664, 420, 74));
		var home = Print.Button(T("THE TITLE PAGE"), 15);
		home.Pressed += _main.Leave;
		AddChild(Kit.At(home, 538, 750, 204, 36));
		YearMain.Start(on);
	}
}
