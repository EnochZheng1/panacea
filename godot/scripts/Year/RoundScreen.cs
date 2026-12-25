using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The ward, as far as a barrow will go: the streets, the river, and a line from the shop to every door it sends to.</summary>
public partial class WardMap : Control
{
	private static readonly Vector2 Shop = new(470, 478);
	private static readonly Vector2[] Land = { new(70, 0), new(1000, 0), new(1000, 540), new(930, 690), new(740, 800), new(520, 880), new(350, 965), new(230, 950), new(130, 740), new(80, 420) };
	private readonly Game _g;
	/// <summary>Doors whose dead are marked, on the last map of the year.</summary>
	public readonly HashSet<string> Told = new();
	public bool December;
	public string? Selected;

	public WardMap(Game g) { _g = g; ClipContents = true; MouseFilter = MouseFilterEnum.Ignore; }

	public Vector2 At(float x, float y) => new(x / 1000 * Size.X, y / 1000 * Size.Y);
	public Vector2 At(DoorDef d) => At(d.X, d.Y);
	public Vector2 Home => At(Shop.X, Shop.Y);

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
		var ink = Print.Ink;
		// the rivers
		for (var y = 14f; y < 1000; y += 17)
			for (var x = (y * 7) % 60 - 60; x < 1000; x += 74)
				if (!Geometry2D.IsPointInPolygon(new Vector2(x + 18, y), Land))
					DrawPolyline(new[] { At(x, y), At(x + 9, y - 5), At(x + 18, y), At(x + 27, y - 5), At(x + 36, y) }, new Color(ink, 0.42f), 1.3f, true);
		DrawColoredPolygon(Land.Select(p => At(p.X, p.Y)).ToArray(), Kit.White);
		// the blocks, let down askew
		for (var i = -2; i < 13; i++)
			for (var j = -2; j < 13; j++)
			{
				Vector2 P(float a, float b) => new Vector2(a * 92 + b * 9 - 40, b * 84 - a * 9 + 40);
				var q = new[] { P(i + 0.07f, j + 0.09f), P(i + 0.93f, j + 0.09f), P(i + 0.93f, j + 0.91f), P(i + 0.07f, j + 0.91f) };
				if (q.Any(p => !Geometry2D.IsPointInPolygon(p, Land))) continue;
				var s = q.Select(p => At(p.X, p.Y)).ToArray();
				DrawColoredPolygon(s, new Color(ink, 0.045f));
				for (var k = 1; k < 9; k++) DrawLine(s[0].Lerp(s[3], k / 9f), s[1].Lerp(s[2], k / 9f), new Color(ink, 0.13f), 1f);
				DrawPolyline(s.Append(s[0]).ToArray(), new Color(ink, 0.34f), 1.3f, true);
			}
		DrawPolyline(Land.Append(Land[0]).Select(p => At(p.X, p.Y)).ToArray(), ink, 3f, true);
		// (street names, for whoever knows it)
		DrawString(Print.FellIt, At(772, 960), T("The East River"), HorizontalAlignment.Left, -1, 19, new Color(ink, 0.8f));
		// where the barrow goes: the more it carries, the blacker the line
		foreach (var d in _g.C.Doors)
		{
			var x = _g.D(d.Id);
			var now = x.Remedy != null;
			if (!now && !(December && x.Editions > 0)) continue;
			var to = At(d);
			var w = Math.Clamp(December ? 2 + x.Bottles / 130f : 2 + x.Dozens * 0.62f, 3, 12);
			var elbow = new Vector2(Mathf.Abs(to.X - Home.X) > Mathf.Abs(to.Y - Home.Y) ? to.X : Home.X, Mathf.Abs(to.X - Home.X) > Mathf.Abs(to.Y - Home.Y) ? Home.Y : to.Y);
			if (now) DrawPolyline(new[] { Home, elbow, to }, ink, w, true);
			else { DrawDashedLine(Home, elbow, ink, 3, 9); DrawDashedLine(elbow, to, ink, 3, 9); }
		}
		foreach (var id in Told)
		{
			var d = _g.C.DoorBy[id];
			var n = _g.D(id).Dead;
			var p = At(d) + new Vector2(-(Math.Min(n, 10) - 1) * 9, 48);
			for (var i = 0; i < n; i++)
			{
				var c = p + new Vector2(i % 10 * 18, i / 10 * 24);
				DrawRect(new Rect2(c.X - 9, c.Y - 12, 18, 24), Kit.White);
				DrawRect(new Rect2(c.X - 2, c.Y - 10, 4, 20), ink);
				DrawRect(new Rect2(c.X - 7, c.Y - 5, 14, 4), ink);
			}
		}
	}

	/// <summary>A door on the map: its name, and what goes there.</summary>
	public Button Token(string name, string note, Vector2 at, bool black, bool chosen, string? cut, Action pressed)
	{
		var large = LargePrint.Level > 0;
		// (as wide as its name)
		var size = new Vector2(Math.Clamp(Math.Max(cut == null ? 0 : Print.FellIt.GetStringSize(note, HorizontalAlignment.Left, -1, LargePrint.Size(15)).X + 48, Print.Rye.GetStringSize(name, HorizontalAlignment.Left, -1, 15).X + (cut != null ? 56 : 26)), large ? 200 : 172, 268), large ? 66 : 60);
		var b = new Button { FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand, ClipContents = true, CustomMinimumSize = size, Size = size };
		b.Position = new Vector2(Math.Clamp(at.X - size.X / 2, 4, Size.X - size.X - 4), Math.Clamp(at.Y - size.Y / 2, 4, Size.Y - size.Y - 4));
		b.SetMeta("card", name + " | " + note);
		var fill = black ? Print.Ink : Print.Paper;
		var ink = black ? Print.Paper : Print.Ink;
		b.AddThemeStyleboxOverride("normal", Print.Box(fill, Print.Ink, chosen ? 6 : 2, 0));
		b.AddThemeStyleboxOverride("hover", Print.Box(black ? new Color("3a3434") : Kit.White, Print.Ink, 5, 0));
		b.AddThemeStyleboxOverride("pressed", Print.Box(fill, Print.Ink, 6, 0));
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Ink, 3, 0);
		ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
		b.AddThemeStyleboxOverride("focus", ring);
		b.MouseEntered += () => Sfx.Play("tick", 0, 0.15f);
		b.Pressed += pressed;
		var row = Kit.Row(6);
		row.SetAnchorsPreset(LayoutPreset.FullRect);
		row.OffsetLeft = 9; row.OffsetRight = -7; row.OffsetTop = 5; row.OffsetBottom = -5;
		if (cut != null)
		{
			var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
			card.AddThemeStyleboxOverride("panel", Print.Box(Kit.White, Print.Ink, 0, 2));
			var pic = Kit.Picture(cut, 40);
			pic.CustomMinimumSize = new Vector2(20, 0);
			card.AddChild(pic);
			row.AddChild(card);
		}
		var v = Kit.Column(0);
		v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		v.Alignment = BoxContainer.AlignmentMode.Center;
		v.AddChild(Kit.Wood(name, 15, color: ink, wrap: false));
		v.AddChild(Kit.Italic(note, 15, color: ink, wrap: false));
		row.AddChild(v);
		b.AddChild(row);
		AddChild(b);
		return b;
	}

	public static string Cut(string remedy) => remedy switch { "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", "powder" => "wc_powders", _ => "wc_bottle_panacea" };
}

/// <summary>How much the still can make, and who is having it.</summary>
public partial class StillBar : Control
{
	private readonly int _can, _counter, _doors;
	public StillBar(Game g) { (_can, _counter, _doors) = (g.Capacity, g.CounterWants, g.Committed); MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(0, 22); }
	public override void _Draw()
	{
		var most = (float)Math.Max(_can, _doors + _counter);
		var w = Size.X; var h = Size.Y;
		var a = w * _doors / most; var b = w * (_doors + _counter) / most; var end = w * _can / most;
		DrawRect(new Rect2(0, 0, w, h), Kit.White);
		DrawRect(new Rect2(0, 0, a, h), Print.Ink);
		for (var x = a + 5; x < b; x += 6) DrawLine(new Vector2(x, 2), new Vector2(x, h - 2), Print.Ink, 2f);
		DrawRect(new Rect2(1, 1, w - 2, h - 2), Print.Ink, false, 2.5f);
		if (end < w - 2) { DrawRect(new Rect2(end - 3, -5, 6, h + 10), Print.Ink); }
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
	private const float X = 838, W = 418;
	private Game G => _main.G;
	private string? _door;

	public RoundScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		_map = Kit.At(new WardMap(G), 22, 66, 792, 718);
		AddChild(_map);
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, X - 14, 66, W + 28, 724));
		AddChild(_panel);
		// whoever has only just asked comes first, and then the door he has been to
		_door = main.Door is { } d && (d == "" || G.D(d).Open) ? main.Door : G.Doors.FirstOrDefault(x => G.D(x.Id) is { Remedy: null, Changed: 0, Shut: false })?.Id;
		if (_door == "") _door = null;
		Draw(null);
	}

	private void Pick(string? door) { _door = door; _main.Door = door ?? ""; Draw("token"); }

	private void Draw(string? focus)
	{
		Kit.Clear(_map);
		Kit.Clear(_panel);
		_map.Selected = _door;
		_map.QueueRedraw();
		Control? grab = null;
		var home = _map.Token(G.Fill(T("Dr. {dr}")), G.Buys.Any() ? T("the shop: things to buy") : T("the shop"), _map.Home, false, _door == null, null, () => Pick(null));
		if (_door == null) grab = home;
		foreach (var d in G.Doors)
		{
			var x = G.D(d.Id);
			var r = x.Remedy == null ? null : G.Remedy(x.Remedy);
			var note = x.Shut ? T("shut") : x.Left ? T("has sent elsewhere") : r == null ? x.Back ? T("it came back") : x.Editions == 0 && !(d.Closed != null && G.Holds(d.Closed)) ? T("promised, not sent") : T("nothing sent") : G.Spoiled(d) ? T("will be sent back") : F($"{x.Dozens} dozen, {Game.Signed(G.Worth(d.Id, r.Id))} a month") + (x.Moved > 0 ? " ▲" : x.Moved < 0 ? " ▼" : "");
			var b = _map.Token(d.Name, note, _map.At(d), r != null, _door == d.Id, r == null ? null : WardMap.Cut(r.Id), () => Pick(d.Id));
			if (_door == d.Id) grab = b;
		}
		if (!G.Doors.Any()) _panel.AddChild(new Control());

		// the still, at the head of the page
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(G.Committed == 0 ? F($"The still makes {G.Capacity} dozen a month") : F($"{Game.Cap(Game.Count(G.Committed))} of {Game.Count(G.Capacity)} dozen are promised"), 17));
		var bar = new StillBar(G);
		KeyboardAid.Explain(bar, (G.Committed == 0 ? T("Nothing is promised to other shops yet.") : F($"{Game.Cap(Game.Count(G.Committed))} dozen are promised to other shops (black).")) + Space + F($"About {Game.Count(G.CounterWants)} dozen will sell at your own counter (lined)."));
		v.AddChild(bar);
		var over = G.Committed + G.CounterWants - G.Capacity;
		v.AddChild(Kit.Italic(G.Committed > G.Capacity ? F($"That’s {Game.Count(G.Committed - G.Capacity)} dozen more than there is. Somebody will have to go without.") : G.Committed == G.Capacity ? T("There’ll be nothing left for the counter.") : over > 0 ? T("Some at the counter will be turned away.") : over < 0 ? F($"Your own counter wants about {Game.Count(G.CounterWants)}. {Game.Cap(Game.Count(-over))} dozen to spare.") : T("That’s all of it."), 18));
		v.AddChild(Print.Rule(2f, 0));
		if (_door is { } id) Door(v, G.C.DoorBy[id], ref grab, focus); else Shop(v, ref grab, focus);
		var clip = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, X, 76, W, 614);
		clip.AddChild(Kit.At(v, 0, 0, W));
		_panel.AddChild(clip);

		var on = Kit.Lever(T("TO THE COPY DESK ☞"), W, 58, () => { if (G.ToDesk()) _main.Show(); }, 23);
		var ring = Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0);
		on.AddThemeStyleboxOverride("focus", ring);
		_panel.AddChild(Kit.At(on, X, 696, W, 54));
		// (on the water, where there's nothing sent)
		if (HintHere.Of(G, 620) is { } hint) { hint.Position = new Vector2(34, 740); _panel.AddChild(hint); }
		var made = G.S.Remedies.ToList();
		var bw = (W - 6 * (made.Count - 1)) / made.Count;
		for (var i = 0; i < made.Count; i++)
		{
			var rid = made[i].Id;
			var b = Print.Button(F($"MIX {G.Short(G.Remedy(rid)!).ToUpperInvariant()}"), 12);
			b.CustomMinimumSize = new Vector2(bw, 28);
			b.TooltipText = T("To the back room.");
			b.Pressed += () => _main.ShowBackRoom(rid);
			_panel.AddChild(Kit.At(b, X + i * (bw + 6), 756, bw, 28));
		}
		YearMain.Start(focus == null && !G.Doors.Any() ? on : grab ?? on);
	}

	/// <summary>One door: who keeps it, what they ask for, and what they are to have.</summary>
	private void Door(VBoxContainer v, DoorDef d, ref Control? grab, string? focus)
	{
		var x = G.D(d.Id);
		var keeper = G.C.CastBy[d.Keeper];
		var row = Kit.Row(12);
		var spoiled = G.Spoiled(d);
		var tall = spoiled ? 88 : LargePrint.Level > 0 ? 92 : 98;
		var pic = Kit.Picture(keeper.Cut, tall);
		pic.CustomMinimumSize = new Vector2(84, tall);
		row.AddChild(pic);
		var w = Kit.Column(3);
		w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		w.Alignment = BoxContainer.AlignmentMode.Center;
		w.AddChild(Kit.Wood(d.Name, 22));
		w.AddChild(Kit.Italic(F($"{keeper.Name}, {(d.Street.StartsWith("Two ") || d.Street.StartsWith("The ") ? char.ToLowerInvariant(d.Street[0]) + d.Street[1..] : d.Street)}."), 17));
		w.AddChild(Kit.Roman(d.Is, 18));
		row.AddChild(w);
		v.AddChild(row);
		var whole = G.PriceAt(d, "panacea");
		var small = G.PriceAt(d, "syrup");
		// what they ask for is not the same once they have somebody to do without it
		var asks = d.Closed != null && G.Holds(d.Closed) && G.C.Copy.TryGetValue("asks:" + d.Id, out var now) ? now[0] : d.Asks;
		// (what it would bring in is on the tickets of whatever could go; how much goes is the same for all of them, and is said here)
		var could = G.S.Remedies.Any(r => r.Made && (x.Remedy == r.Id || G.Refusal(d.Id, r.Id) == null));
		v.AddChild(Kit.Roman(x.Left ? asks : could ? F($"{asks} Takes {Game.Count(x.Dozens)} dozen a month.") : F($"{asks} Takes {Game.Count(x.Dozens)} dozen a month, at {whole}c. a bottle{(small < whole ? F($", or {small}c. for the small one") : "")}."), 18));
		if (x.Shut) { v.AddChild(Kit.Italic(T("You have shut this door."), 19)); return; }
		if (x.Left) v.AddChild(Kit.Italic(G.C.Copy["left"][0], 18));
		else if (G.WhyMoved(d.Id) is { Length: > 0 } why && x.Remedy != null) v.AddChild(Kit.Italic(why, 18));
		if (spoiled) v.AddChild(Kit.Wood(T("It isn’t what they asked for now. It will come back."), 16));
		var made = G.S.Remedies.Where(r => r.Made).ToList();
		// when nothing can go, and for the one reason, it is said once
		var all = x.Remedy == null && made.Count > 1 && made.Select(r => G.Refusal(d.Id, r.Id)).Distinct().ToList() is [{ } same] ? same : null;
		if (all != null) v.AddChild(Kit.Wood(all, 16));
		foreach (var r in made)
		{
			var rid = r.Id;
			var on = x.Remedy == rid;
			var no = on ? null : G.Refusal(d.Id, rid);
			if (no != null && all != null) no = "";
			// what was said to somebody, and what they'll make of a bottle with nothing in it
			var word = no == null && !on ? G.Word(d.Id, rid) : null;
			var note = no ?? (on && spoiled ? T("It goes there, and it comes back. It clears nothing.") : on ? T("Goes there now.") : word ?? (d.Felt && !Game.IsFelt(r) ? G.C.Copy["unfelt"][0] : ""));
			var chips = no == null && !(on && spoiled) ? G.Chips(G.ForecastSend(d.Id, rid).Where(e => e.Kind != Stat.Still)) : new List<Chip>();
			var one = new Tickets(chips, W - 36 - Print.Rye.GetStringSize(F($"The {G.Short(r)}"), HorizontalAlignment.Left, -1, 16).X, 2).Rows;
			var tall2 = (one > 1 ? 66f : 42) + (note.Length == 0 ? 0 : Wide(note) > 52 ? 42 : 22);
			var b = Kit.Choice(F($"The {G.Short(r)}"), note, W, tall2, () => { if (!on && G.Send(d.Id, rid)) { Sfx.Play("token", at: 300); Sfx.After(0.3f, "barrow", 0, 500); SoundCues.Stems(G); _main.Save(); Draw("send:" + rid); } }, titleSize: 18, chips: chips, rows: 2);
			Ink(b, on);
			b.Disabled = no != null;
			v.AddChild(b);
			if (focus == "send:" + rid) grab = b;
		}
		var last = Kit.Row(8);
		var stop = Print.Button(x.Remedy == null ? T("NOTHING GOES THERE") : T("SEND NOTHING"), 14);
		stop.CustomMinimumSize = new Vector2((W - 8) / 2, 44);
		stop.Disabled = x.Remedy == null;
		if (x.Remedy != null) KeyboardAid.Note(stop, stop.TooltipText = Tickets.Spoken(G.Chips(G.ForecastSend(d.Id, null))));
		stop.Pressed += () => { if (G.Send(d.Id, null)) { SoundCues.Stems(G); _main.Save(); Draw("token"); } };
		last.AddChild(stop);
		var can = G.CanLook(d.Id);
		var look = Print.Button(T("GO AND LOOK ☞"), 16, solid: can);
		look.CustomMinimumSize = new Vector2((W - 8) / 2, 44);
		look.Disabled = !can;
		look.Pressed += () => { if (G.Look(d.Id)) { _main.Door = d.Id; _main.Show(); Sfx.Play("knock"); } };
		last.AddChild(look);
		v.AddChild(last);
		v.AddChild(Kit.Italic(can ? (G.LooksLeft == 1 ? T("There’s time to go round to one door before the paper’s set.") : F($"There’s time to go round to {Game.Count(G.LooksLeft)} doors before the paper’s set.")) : G.LooksLeft == 0 ? T("You’ve been out already. The paper won’t wait for more.") : x.Editions == 0 ? G.S.Month < 20 && d.Id == "grady" && G.S.Flags.Contains("grady_hands") ? T("Bridie has only just come. Go in the summer.") : T("There’s nothing there of yours to see yet.") : x.LookedAt == G.S.Month ? T("You’ve been to that one this morning.") : x.Remedy == null ? T("Nothing goes there now.") : T("There’s nothing new to see there, for now."), 17));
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
			var c = Kit.Choice(b.Label, b.Note, W - 18, new Tickets(G.Chips(G.ForecastBuy(bid)), W - 42, 2).Rows > 1 ? 132 : 104, () => { if (G.Buy(bid)) { SoundCues.Bought(bid); _main.Save(); Draw("bought"); } }, titleSize: 17, chips: G.Chips(G.ForecastBuy(bid)), rows: 2);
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
		Door(0);
		var on = GetChildren().OfType<Button>().ToList();
		AddChild(new TallyCard(G, 1886, T("THE MAP ☞"), () => { if (on.FirstOrDefault(IsInstanceValid) is { } b) YearMain.Start(b); }, strip: true));
	}

	/// <summary>December's takings come in after the last round, and there is still something to be done with them.</summary>
	private void Till()
	{
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var C = HorizontalAlignment.Center;
		var what = RoundScreen.What(G);
		var wants = G.GoalCost - G.S.PutBy;
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood(T("The last of the money"), 34, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"December is in. There is {Game.Money(G.S.Cash)} in the till, and {Game.Money(G.S.PutBy)} put by for {what}, which wants {Game.Money(wants)} more."), 25, C));
		AddChild(Kit.At(Kit.Slip(v, 4, 26), 250, 130, 780));
		var enough = G.S.Cash >= wants;
		var most = Math.Min(G.S.Cash, wants);
		var pay = Kit.Choice(enough ? T("Pay it") : F($"Put by the {Game.Money(most)}"), enough ? F($"There will be {Game.Money(G.S.Cash - wants)} left to begin the year on.") : T("It won’t be enough. It would be nearer."), 380, 140, () => { G.PutBy(most); Sfx.Play("nickels"); _main.Save(); Tallied(); }, titleSize: 24, chips: G.Chips(G.ForecastPut(most)));
		var keep = Kit.Choice(T("Keep it in the till"), T("There’s always January."), 380, 140, Tallied, titleSize: 24, chips: new List<Chip>());
		foreach (var b in new[] { pay, keep }) b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
		AddChild(Kit.At(pay, 250, 420, 380, 140));
		AddChild(Kit.At(keep, 650, 420, 380, 140));
		YearMain.Start(pay);
	}

	private void Door(int i)
	{
		Kit.Clear(this);
		var all = G.Where;
		var here = all[i];
		var d = here.Door;
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var map = Kit.At(new WardMap(G) { December = true }, 22, 66, 792, 716);
		for (var k = 0; k <= i; k++) map.Told.Add(all[k].Door.Id);
		AddChild(map);
		map.Token(G.Fill(T("Dr. {dr}")), T("the shop"), map.Home, false, false, null, () => { }).FocusMode = FocusModeEnum.None;
		foreach (var w in all)
		{
			var x = G.D(w.Door.Id);
			var b = map.Token(w.Door.Name, _shut.Contains(w.Door.Id) ? T("shut, from today") : w.Served ? F($"{w.Bottles:#,0} bottles") : T("nothing from here"), map.At(w.Door), w.Served && !_shut.Contains(w.Door.Id), w == here, null, () => { });
			b.FocusMode = FocusModeEnum.None;
			b.MouseFilter = MouseFilterEnum.Ignore;
		}
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 824, 66, 446, 720));
		var v = Kit.Column(12);
		v.AddChild(Kit.Italic(i == 0 ? T("The thirty-first of December, 1886. You have the map out, on the counter.") : F($"{Game.Cap(Game.Count(i + 1))} of {Game.Count(all.Count)}."), 19));
		v.AddChild(Print.Rule(2f, 0));
		var row = Kit.Row(14);
		var pic = Kit.Picture(G.C.CastBy[d.Keeper].Cut, 190);
		pic.CustomMinimumSize = new Vector2(104, 190);
		row.AddChild(pic);
		var h = Kit.Column(4);
		h.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		h.Alignment = BoxContainer.AlignmentMode.Center;
		h.AddChild(Kit.Wood(d.Name, 28));
		h.AddChild(Kit.Italic(d.Street + Dot, 21));
		row.AddChild(h);
		v.AddChild(row);
		v.AddChild(Kit.Roman(here.Text, Wide(here.Text) > 300 ? 22 : 25));
		AddChild(Kit.At(v, 842, 80, 410));
		void Next() { Sfx.Play("page_turn"); if (i + 1 < all.Count) { Door(i + 1); return; } if (G.ShutDoors(_shut.ToList())) { _main.Save(); Fates(); } }
		Button first;
		if (G.D(d.Id).Remedy != null)
		{
			first = Kit.Choice(T("Go on sending to it"), F($"{Game.Cap(Game.Count(G.D(d.Id).Dozens))} dozen in January."), 410, 66, () => { _shut.Remove(d.Id); Next(); }, chips: new List<Chip>());
			var shut = Kit.Choice(T("Shut this door"), T("They’ll get it somewhere else, or they won’t."), 410, 90, () => { _shut.Add(d.Id); Sfx.Play("door_shut", 3, pitch: 0.85f); Next(); }, chips: G.Chips(G.ForecastShut(d.Id)));
			foreach (var b in new[] { first, shut }) b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			AddChild(Kit.At(first, 842, 610, 410, 66));
			AddChild(Kit.At(shut, 842, 684, 410, 90));
		}
		else
		{
			first = Kit.Lever(i + 1 < all.Count ? T("THE NEXT DOOR ☞") : T("THE PEOPLE WHO CAME IN ☞"), 410, 64, Next, i + 1 < all.Count ? 23 : 19);
			first.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
			AddChild(Kit.At(first, 842, 706, 410, 64));
		}
		YearMain.Start(first);
		if (here.Dead > 0) Sfx.After(0.4f, "knell");
	}

	private void Fates()
	{
		_main.Strips(false);
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who came in"), 34), 48, 18, 900));
		var i = 0;
		foreach (var f in G.Fates86)
		{
			var def = G.C.Cast.First(c => c.Name == f.Head);
			var alive = G.P(def.Id).Alive;
			var row = Kit.Row(14);
			var pic = Kit.Picture(def.Id == "ellsworth" ? Kit.Ellsworth(G) : def.Cut, 164);
			pic.CustomMinimumSize = new Vector2(104, 164);
			pic.Modulate = new Color(1, 1, 1, alive ? 1 : 0.28f);
			row.AddChild(pic);
			var v = Kit.Column(4);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(f.Head, 21));
			v.AddChild(Kit.Roman(f.Body, 21));
			row.AddChild(v);
			AddChild(Kit.At(row, 48 + i % 2 * 606, 82 + i / 2 * 206, 580, 180));
			i++;
		}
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
			AddChild(Kit.Figure(cut, id == "lucia" ? 160 : 196, new Vector2(x, 610), G.P(id).Alive ? 1f : 0.24f));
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
