using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The counter. One person at a time, full height, saying what they came for; the shelf behind;
/// whoever is waiting; and what the proprietor can do about it.
/// </summary>
public partial class CounterScreen : Control
{
	private readonly YearMain _main;
	private readonly Control _stage = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _bench = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private const float Floor = 528, Band = 536;
	private string? _figure;
	private bool _out;

	private Game G => _main.G;

	public CounterScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new Wall { AnchorRight = 1, OffsetBottom = Band });
		AddChild(_stage);
		AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, Band, 1280, 264));
		AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 0, Band + 5, 1280, 2));
		AddChild(_bench);
		AddChild(main.TopLine(""));
		if (G.S.At == 0 && G.CanMix) Morning(); else Serve();
	}

	/// <summary>Who somebody is at the counter: a stranger's scene brings its own name and picture.</summary>
	private (string Name, string Cut) Who(SceneDef s) => (s.Name ?? G.C.CastBy[s.Who].Name, s.Cut ?? (s.Who == "ellsworth" && (G.Year > 1885 || !G.P("thomas").Alive) ? Kit.Ellsworth(G) : G.C.CastBy[s.Who].Cut));

	private void Shelf()
	{
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 176, 420, 5));
		var x = 50f;
		foreach (var r in G.S.Remedies.Where(r => r.Made && !r.Powder))
			for (var i = 0; i < (G.S.Remedies.Count(q => q.Made) > 2 ? 1 : 2); i++)
			{
				var cut = r.Id switch { "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" };
				_stage.AddChild(Kit.Figure(cut, r.Id == "syrup" ? 82 : 98, new Vector2(x, 176)));
				x += 74;
			}
		if (G.S.Flags.Contains("sign"))
		{
			var board = G.Fill(T("DR. {dr}")).ToUpperInvariant();
			// the back of Mr. Blum's fourteen feet, through the fanlight
			_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 446, 70, 380, 78));
			_stage.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 452, 76, 368, 66));
			_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 456, 80, 360, 58));
			_stage.AddChild(Kit.At(Kit.Wood(board, Math.Min(34, 34 * 13 / board.Length), HorizontalAlignment.Center, color: Print.Paper, wrap: false), 456, 84, 360));
		}
		// what has been left with the shop (the one that was taken against four bottles went out of the window, some time after 1887)
		if (G.S.Flags.Contains("clock_shop") || G.S.Flags.Contains(G.Year < 1888 ? "clock" : "z_clock")) _stage.AddChild(new Clock { Position = new Vector2(388, 112) });
	}

	/// <summary>The door the proprietor has gone round to; null in his own shop.</summary>
	private DoorDef? Out => G.S.Visiting != null && G.C.SceneBy[G.S.Visiting].Door is { } d ? G.C.DoorBy[d] : null;

	/// <summary>What's painted over the counter at the very end, when it isn't his any more.</summary>
	private string? Board => G.S.Phase != Phase.Reader ? null : G.Last == "sell" ? T("DRUGS") : G.Last == "shut" ? T("HATS") : null;

	/// <summary>Somebody else's premises: their board, and where it is.</summary>
	private void Street(DoorDef d)
	{
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 424, 34, 500, 84));
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 430, 40, 488, 72));
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 434, 44, 480, 64));
		_stage.AddChild(Kit.At(Kit.Wood(d.Name.ToUpperInvariant(), 32, HorizontalAlignment.Center, Print.Paper, wrap: false), 434, 52, 480));
		var v = Kit.Column(2);
		v.AddChild(Kit.Wood(d.Street, 23, HorizontalAlignment.Right));
		v.AddChild(Kit.Italic(d.Is, 19, HorizontalAlignment.Right));
		var gone = G.D(d.Id);
		if (gone.Bottles > 0) v.AddChild(Kit.Italic(F($"{Game.Cap(Game.Count(gone.Bottles))} bottles so far."), 19, HorizontalAlignment.Right));
		_stage.AddChild(Kit.At(v, 950, 34, 300));
	}

	private void Queue(IEnumerable<SceneDef> waiting, float from)
	{
		// they close up, when there are more of them than there's room for
		var all = waiting.ToList();
		float Wide1(SceneDef s) => Who(s).Cut is "wc_widow_chair" or "wc_mother_walk" ? 138 : 107;
		var x = from;
		var room = 1206 - from - (G.Stalked ? 60 : 0);
		var need = all.Take(Math.Max(0, all.Count - 1)).Sum(Wide1);
		var close = need > room ? room / need : 1;
		var ink = 0.62f;
		foreach (var s in all)
		{
			var fig = Kit.Figure(Who(s).Cut, 300, new Vector2(x, Floor), ink);
			fig.Name = "queue_" + s.Id;
			_stage.AddChild(fig);
			x += Wide1(s) * close;
			ink = Math.Max(0.34f, ink - 0.13f);
		}
		// he waits his turn, like anybody
		if (G.Stalked) _stage.AddChild(Kit.Figure("wc_death", 330, new Vector2(Math.Min(x + 6, 1226), Floor), 0.5f));
	}

	private void Date(string under)
	{
		var v = Kit.Column(0);
		v.AddChild(Kit.Wood(G.When, G.Year == 1885 ? 25 : 20, HorizontalAlignment.Right));
		v.AddChild(Kit.Italic(under, 20, HorizontalAlignment.Right));
		_stage.AddChild(Kit.At(v, 850, 12, 402));
	}

	// ---------- before the door is unbolted ----------

	private void Morning()
	{
		Kit.Clear(_stage); Kit.Clear(_bench);
		Shelf();
		var all = G.S.Queue.Select(q => G.C.SceneBy[q]).ToList();
		var late = G.Year == 1906;
		Date(all.Count == 1 ? T("One on the step.") : F($"{Game.Cap(Game.Count(all.Count))} on the step."));
		Queue(all, 780);
		var news = new List<string>();
		// begun at 1886: the year before was somebody else's
		if (G.From > 1885 && G.From == G.Year && G.S.Month is Game.First86 or Game.First87) news.Add(T("Somebody else had the shop until now. He was kinder than most. If you forget who anybody is, there’s a page about it in the Book."));
		if (late)
		{
			news.Add(T("You still come down and open up yourself. It’s the same key."));
			news.Add(T("They’ve been there since seven. Most of them have the magazine, and it’s open at the one page."));
		}
		foreach (var r in G.S.Remedies.Where(r => !r.Made && !r.Powder && !late))
			news.Add(r.Id == "syrup" ? T("The boy has washed out a crate of small bottles. The mothers ask for something in a small bottle. Some of them have been buying the tall one.") : T("There is a crate of square bottles in the back. They would do for bitters."));
		if (G.S.Month == 1) news.Add(T("None of them has been in before. None of them knows what is in the bottle."));
		if (!late && G.Trade() is { Length: > 0 } trade) news.Add(trade);
		if (!late) news.Add(F($"In the till, {Game.Money(G.S.Cash)}. ") + (G.S.Debt > 0 ? G.Year == 1885 ? F($"Owed on Christmas Eve, {Game.Money(G.S.Debt)}.") + (G.S.Month >= 10 ? Space + T("He comes on the twenty-fourth. December’s takings aren’t counted until the thirty-first.") : "") : F($"Owed to Mr. Tuttle, {Game.Money(G.S.Debt)}.") : T("Nothing is owed to anyone.")));
		var v = Kit.Column(10);
		v.AddChild(Kit.Wood(G.S.Month == 1 ? T("The first morning") : late ? T("Twenty-one years") : G.S.Month is Game.First86 or Game.First87 ? T("Another year") : T("Before you open"), 26));
		foreach (var n in news) v.AddChild(Kit.Roman(n, 21));
		var slip = Kit.At(Kit.Slip(v, 3, 20, Kit.White), 60, 232, 520);
		// two new crates and a long account are kept clear of the bench, like a long speech
		slip.Ready += () => Kit.Settle(slip, 520, Band - 12);
		_stage.AddChild(slip);
		var open = Kit.Lever(T("UNBOLT THE DOOR ☞"), 420, 96, () => { Sfx.Play("coin", -10f); Serve(); }, 28);
		_bench.AddChild(Kit.At(open, 828, 620, 420, 96));
		var x = 32f;
		foreach (var r in G.S.Remedies.Where(r => !r.Powder && !late))
		{
			var id = r.Id;
			_bench.AddChild(Kit.At(Kit.Choice(r.Made ? F($"Change the {G.Short(r)}") : (r.Id == "syrup" ? T("Mix a syrup") : T("Mix a bitters")), r.Made ? F($"Costs {G.CostOf(r)}c. Sells for {r.Price}c.") : T("There is nothing in it yet."), 248, 124, () => _main.ShowBackRoom(id), r.Id switch { "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" }), x, 606, 248, 124));
			x += 260;
		}
		YearMain.Start(open);
	}

	// ---------- somebody at the counter ----------

	private void Serve()
	{
		Kit.Clear(_stage); Kit.Clear(_bench);
		var s = G.Scene;
		if (s == null) { _main.Show(); return; }
		var (name, cut) = Who(s);
		if (Out is { } door) Street(door); else if (Board is { } board) Sign(board); else Shelf();
		var waiting = G.S.Queue.Skip(G.S.At + 1).Select(q => G.C.SceneBy[q]).ToList();
		if (Out == null) Date(G.S.Visiting != null ? "" : waiting.Count == 0 ? T("Nobody else is waiting.") : waiting.Count == 1 ? T("One more is waiting.") : F($"{Game.Cap(Game.Count(waiting.Count))} more are waiting."));
		if (Out == null) Queue(waiting, 1006);
		// a child on his feet, or a woman in a chair, is seen down to the floor
		var whole = cut is "wc_mother_walk" or "wc_widow_chair" or "wc_boy" or "wc_girl";
		if (cut is "wc_blizzard" or "wc_scales")
		{
			// not a person, but what there was to see
			var frame = Kit.Slip(Kit.Picture(cut, 270), 3, 8, Kit.White);
			_stage.AddChild(Kit.At(frame, 36, 208, 362));
			if (_figure != cut + name) Anim.SlideIn(frame, new Vector2(-60, 0), 0.32f);
			_figure = cut + name;
		}
		else Stand(cut, name, whole);
		var v = Kit.Column(8);
		v.AddChild(Kit.Wood(name, 24));
		if (s.Stage.Length > 0) v.AddChild(Kit.Italic(G.Fill(s.Stage), 20));
		if (s.Text.Length > 0) v.AddChild(Kit.Roman(G.Fill(s.Text), 24));
		// a very long speech takes up the room of whoever isn't waiting
		var wide = waiting.Count == 0 && (Board != null || Wide(G.Fill(s.Text)) > 380) ? 780 : 500;
		var slip = Kit.At(Kit.Slip(v, 3, 20, Kit.White), 424, 206, wide);
		// long speeches are kept clear of the bench
		slip.Ready += () => Kit.Settle(slip, wide, Band - 12);
		_stage.AddChild(slip);
		Bench(G.Options());
	}

	/// <summary>A board over somebody else's shop.</summary>
	private void Sign(string text)
	{
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 806, 96, 420, 96));
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Paper, MouseFilter = MouseFilterEnum.Ignore }, 812, 102, 408, 84));
		_stage.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 816, 106, 400, 76));
		_stage.AddChild(Kit.At(Kit.Wood(text, 42, HorizontalAlignment.Center, Print.Paper, wrap: false), 816, 114, 400));
	}

	private void Stand(string cut, string name, bool whole)
	{
		var fig = Kit.Figure(cut, whole ? 338 : 456, new Vector2(226, whole ? Floor : Floor + 118));
		var clip = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 0, 184, 520, Band - 184);
		fig.Position -= clip.Position;
		clip.AddChild(fig);
		_stage.AddChild(clip);
		if (_figure != cut + name) { Anim.SlideIn(fig, new Vector2(150, 0), 0.32f); Sfx.Play("till", -22f, 0.1f, 1.6f); }
		_figure = cut + name;
		Anim.Breathe(fig, 0.006f, 3.4f);
	}

	private void Bench(List<Option> options)
	{
		var sells = options.Where(o => o.Remedy != null).ToList();
		var rest = options.Where(o => o.Remedy == null).ToList();
		const float top = 560, tall = 220, gap = 12, left = 26, right = 1254;
		Button? first = null;
		void Put(Option o, float x, float y, float w, float h)
		{
			var r = o.Remedy == null ? null : G.Remedy(o.Remedy);
			var cut = o.Remedy switch { null => null, "syrup" => "wc_bottle_syrup", "bitters" => "wc_bottle_bitters", _ => "wc_bottle_panacea" };
			var note = o.Note;
			if (YearMain.Figures && r != null) note += Space + F($"({r.Price}c.; clears {r.Price - G.CostOf(r)}c.; {r.Pours.GetValueOrDefault("laudanum") switch { 0 => T("no opium"), 1 => T("opium 1 pour"), var n => F($"opium {n} pours") }})");
			var b = Kit.Choice(o.Label, note, w, h, () => Pick(o.Id), cut, o.Warning, w < 260 ? 19 : 20);
			_bench.AddChild(Kit.At(b, x, y, w, h));
			first ??= b;
		}
		// one thing to be done takes the middle of the bench, under what was said
		if (options.Count == 1) { Put(options[0], 424, 582, 500, 176); YearMain.Start(first!); return; }
		// the shelf to the left, upright cards; what else could be done to the right, in rows
		var sw = sells.Count == 0 ? 0 : sells.Count == 1 ? 300f : sells.Count == 2 ? 252f : 226f;
		var x = left;
		foreach (var o in sells) { Put(o, x, top, sw, tall); x += sw + gap; }
		if (rest.Count > 0)
		{
			var w = right - x;
			var cols = rest.Count <= 1 ? 1 : sells.Count == 0 && rest.Count == 3 ? 3 : sells.Count == 0 || rest.Count > 2 ? 2 : 1;
			var rows = (int)Math.Ceiling(rest.Count / (double)cols);
			var cw = (w - gap * (cols - 1)) / cols;
			var ch = (tall - gap * (rows - 1)) / rows;
			for (var i = 0; i < rest.Count; i++) Put(rest[i], x + i % cols * (cw + gap), top + i / cols * (ch + gap), cw, ch);
		}
		if (first != null) YearMain.Start(first);
	}

	private void Pick(string id)
	{
		var s = G.Scene!;
		var (name, _) = Who(s);
		_out = G.S.Visiting != null;
		var last = G.S.Queue.LastOrDefault();
		var price = id.StartsWith("sell:") ? G.Remedy(id[5..])!.Price : 0;
		if (!G.Choose(id)) return;
		_main.Save();
		if (id.StartsWith("sell:")) Sfx.Play("coin", -6f); else Sfx.Play("slip", -8f);
		if (G.LeftQueue != null && last != null)
			foreach (var c in _stage.GetChildren().OfType<TextureRect>().Where(c => c.Name == "queue_" + last))
				c.CreateTween().TweenProperty(c, "modulate:a", 0f, 0.7f);
		// an answered question goes straight on; anything else is let lie a moment
		if (G.Reply is not { Length: > 0 } reply) { if (G.LeftQueue == null) { Serve(); return; } reply = ""; }
		Answer(name, reply, price);
	}

	private void Answer(string name, string reply, int price)
	{
		Kit.Clear(_bench);
		foreach (var p in _stage.GetChildren().OfType<PanelContainer>()) p.QueueFree();
		var v = Kit.Column(12);
		if (reply.Length > 0) v.AddChild(Kit.Roman(reply, 25));
		if (price > 0) v.AddChild(Kit.Wood(F($"{Game.Money(price)}, in the till."), 19, HorizontalAlignment.Right));
		if (G.LeftQueue is { } left) v.AddChild(Kit.Italic(F($"{G.C.CastBy[left].Name} looks at the clock, and goes. There is always Feeney’s."), 21));
		_stage.AddChild(Kit.At(Kit.Slip(v, 3, 22, Kit.White), 424, 226, 500));
		if (G.Taken is { Kind: "quote" or "headline" or "claim" } line)
		{
			var t = Kit.Column(6);
			t.AddChild(Kit.Italic(line.Kind == "quote" ? T("You write that down. It would look well in print.") : line.Kind == "claim" ? T("You could say so in print.") : T("It would make a headline."), 21, color: Print.Paper));
			var slug = Kit.Slip(Kit.Wood(line.Kind == "quote" ? $"“{G.LineText(line)}”" : G.LineText(line), 22), 0, 10);
			t.AddChild(slug);
			_bench.AddChild(Kit.At(t, 32, 600, 700));
		}
		var more = G.Scene != null;
		var on = Kit.Lever(more ? T("NEXT ☞") : G.S.Phase == Phase.Round && _out ? T("BACK TO THE MAP ☞") : G.S.Phase == Phase.Years ? T("WRITE UP THE YEAR ☞") : G.S.Phase == Phase.Closed ? T("THAT’S ALL ☞") : T("SHUT THE DOOR ☞"), 380, 84, () => { if (more) Serve(); else _main.Show(); }, 28);
		_bench.AddChild(Kit.At(on, 868, 622, 380, 84));
		YearMain.Start(on);
	}
}

/// <summary>Mr. Bradford's clock, which is wrong.</summary>
public partial class Clock : Control
{
	public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
	public override void _Draw()
	{
		DrawRect(new Rect2(-24, -26, 48, 90), Print.Ink);
		DrawCircle(Vector2.Zero, 19, Print.Paper);
		// ten past two, whatever it is
		DrawLine(Vector2.Zero, new Vector2(7, -3.3f), Print.Ink, 4);
		DrawLine(Vector2.Zero, new Vector2(12.6f, -8), Print.Ink, 1.8f);
		DrawLine(new Vector2(0, 26), new Vector2(0, 50), Print.Paper, 2);
		DrawCircle(new Vector2(0, 52), 5, Print.Paper);
	}
}
