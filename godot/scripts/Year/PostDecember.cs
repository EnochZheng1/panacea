using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The last day of 1887: what was asked, beside what was sent; then what's to be done with the letters,
/// a bundle at a time; and then what became of whoever wrote.
/// </summary>
public partial class PostDecember : Control
{
	private readonly YearMain _main;
	private readonly List<string> _what = new();
	private Game G => _main.G;

	public PostDecember(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => GetChildren().OfType<Button>(), Hurries = false };
		AddChild(_prompter);
		if (G.S.Phase == Phase.Closed) Last();
		else if (G.Goal != null && !G.GoalDone && G.S.Debt == 0 && G.S.Cash >= 100) Till();
		else Tallied();
	}

	/// <summary>The letters, and over them what the year was for, and what came of it.</summary>
	private void Tallied()
	{
		if (G.Pairs.Count > 0) Pairs(0); else List(null);
		var on = Print.Descendants<Button>(this).LastOrDefault();
		AddChild(new TallyCard(G, 1887, T("THE LETTERS ☞"), () => { if (on != null && IsInstanceValid(on)) YearMain.Start(on); }, strip: true));
	}

	private readonly Prompter _prompter;
	/// <summary>Another page. (Whoever minds the keys stays.)</summary>
	private void Clear() { foreach (var c in GetChildren()) if (c != _prompter) { RemoveChild(c); c.QueueFree(); } }

	/// <summary>The table, by what oil there is on the last night of the year.</summary>
	private PostTable Dark()
	{
		var t = new PostTable();
		AddChild(t);
		t.Lay(Lies.Letter, 0, 4, 0);
		return t;
	}

	private static void Ring(Button b, int w = 6) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, w, 0));

	private void Till()
	{
		Clear();
		Dark();
		var C = HorizontalAlignment.Center;
		var wants = G.GoalCost - G.S.PutBy;
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood(T("The last of the money"), 34, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"December is in. There is {Game.Money(G.S.Cash)} in the till, and {Game.Money(G.S.PutBy)} put by for {G.GoalName}, which wants {Game.Money(wants)} more."), 25, C));
		AddChild(Kit.At(Kit.Slip(v, 4, 26), 250, 130, 780));
		var enough = G.S.Cash >= wants;
		// what's in the stocking so far
		var sock = PostArt.Pic("stocking", 104, 150, 104, 2, 0.1f);
		var full = (float)Math.Clamp(G.S.PutBy / (double)Math.Max(1, G.GoalCost), 0, 1);
		sock.PivotOffset = new Vector2(52, 6); sock.Scale = new Vector2(0.78f + 0.66f * full, 0.96f + 0.12f * full);
		AddChild(sock);
		var most = Math.Min(G.S.Cash, wants);
		void On() => Tallied();
		var pay = Kit.Choice(enough ? T("Pay it") : F($"Put by the {Game.Money(most)}"), enough ? F($"There will be {Game.Money(G.S.Cash - wants)} left to begin the year on.") : T("It won’t be enough. It would be nearer."), 380, 140, () => { G.PutBy(most); Sfx.Play("nickels"); _main.Save(); On(); }, titleSize: 24, chips: G.Chips(G.ForecastPut(most)));
		var keep = Kit.Choice(T("Keep it in the till"), T("There’s always January."), 380, 140, () => { if (G.LeaveIt()) _main.Save(); On(); }, titleSize: 24, chips: new List<Chip>());
		
		AddChild(Kit.At(pay, 250, 420, 380, 140));
		AddChild(Kit.At(keep, 650, 420, 380, 140));
		YearMain.Start(pay);
	}

	/// <summary>Two letters that the rack answered, each with what it was sent laid next to it.</summary>
	private void Pairs(int from)
	{
		Clear();
		Dark();
		var laid = new List<(Control Paper, bool Left)>();
		AddChild(Kit.At(Kit.Wood(T("WHAT THEY ASKED, AND WHAT THEY HAD"), 30, HorizontalAlignment.Center, Print.Paper, wrap: false), 40, 62, 1200));
		AddChild(Kit.At(Kit.Italic(from == 0 ? T("The thirty-first of December, 1887. You’ve the sack out, and you lay some of them side by side. The rack had answered these.") : T("There are these, as well."), 20, HorizontalAlignment.Center, Print.Paper), 140, 102, 1000));
		var two = G.Pairs.Skip(from).Take(2).ToList();
		var h = two.Count == 1 ? 360f : 290f;
		var y = two.Count == 1 ? 206f : 138f;
		foreach (var p in two)
		{
			var l = p.Letter;
			var left = Kit.Column(6);
			left.AddChild(Kit.Italic(l.Place, 18, HorizontalAlignment.Right));
			var text = G.Fill(l.Text);
			left.AddChild(Print.Body(System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]", p.Word.Length > 0 ? "[u]$1[/u]" : "$1"), Wide(text) > 280 ? 19 : 22, justify: false));
			left.AddChild(Kit.Italic(G.Fill(l.Signed), 20, HorizontalAlignment.Right));
			var a = Kit.Slip(left, l.Hand == "black" ? 10 : 2, 18, Kit.White);
			a.RotationDegrees = -0.6f;
			AddChild(Kit.At(a, 34, y, 640));
			laid.Add((a, true));
			var right = Kit.Column(6);
			right.AddChild(Kit.Wood(p.Word.Length == 0 ? T("THE REST") : T(p.Word), 19));
			right.AddChild(Print.Rule(1.4f, 0));
			right.AddChild(Kit.Roman(G.Printing(p.Answer, T(p.Word)), 21));
			right.AddChild(Kit.Roman("—" + G.Fill(T("Dr. {dr}")), 19, HorizontalAlignment.Right));
			var b = Kit.Slip(right, 4, 18);
			b.RotationDegrees = 0.5f;
			AddChild(Kit.At(b, 700, y + 14, 546));
			laid.Add((b, false));
			y += h;
		}
		Lay(laid);
		var more = from + 2 < G.Pairs.Count;
		var on = Kit.Lever(more ? T("THERE ARE SOME MORE ☞") : T("TIE THEM UP ☞"), 420, 60, () => { Sfx.Play(more ? "page_turn" : "string"); if (more) Pairs(from + 2); else List(null); }, 23);
		AddChild(Kit.At(on, 836, 726, 420, 60));
		YearMain.Start(on);
	}

	/// <summary>A hand lays them down, one beside another: what was asked, from the one side, and what was sent, from the other.</summary>
	private void Lay(List<(Control Paper, bool Left)> all)
	{
		if (Motion.Now != Motion.Level.All) return;
		var c = Cues.On(this);
		for (var i = 0; i < all.Count; i++)
		{
			var (paper, left) = all[i];
			var home = paper.Position;
			var away = new Vector2(left ? -760 : 660, 60);
			var hand = PostArt.Pic("hand", 0, 0, 230, 2, 0.2f, left);
			AddChild(hand);
			var hold = left ? new Vector2(-96, 60) : new Vector2(430, 70);
			var t = 0.06f + i * 0.24f;
			void At(float f) { if (!IsInstanceValid(paper)) return; paper.Position = home + away * (1 - f); hand.Position = paper.Position + hold; }
			At(0);
			c.Over(t, 0.24f, At, Ease.Out);
			c.Sound(t + 0.1f, "slide", -4);
			c.Over(t + 0.26f, 0.2f, f => { if (IsInstanceValid(hand)) hand.Position = home + hold + new Vector2(left ? -520 : 620, 40) * f; }, Ease.In);
			c.At(t + 0.48f, hand.QueueFree);
		}
		c.Go();
	}

	private static readonly string[] Ways = { "sell", "keep", "burn", "write" };

	/// <summary>The year's letters, in bundles; and Mr. Cope, who would like them.</summary>
	private void List(string? focus)
	{
		if (_floor == null || !IsInstanceValid(_floor) || _floor.GetParent() != this)
		{
			Clear();
			AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
			AddChild(_floor = new BundleFloor(G.Bundles.Select(x => x.Word.Length == 0 ? T("THE REST") : T(x.Word)).ToList()));
			AddChild(_sheet = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
			_prompter.Cards = () => _sheet.GetChildren().OfType<Button>();
		}
		var on_ = _sheet!;
		Kit.Clear(on_);
		var b = G.Bundles;
		while (_what.Count < b.Count) _what.Add("keep");
		var sum = b.Select((x, i) => _what[i] == "sell" ? x.Cents : _what[i] == "write" ? -Game.ToWrite(x) : 0).Sum();
		var v = Kit.Column(6);
		v.AddChild(Kit.Wood(T("What’s to be done with them"), 30));
		v.AddChild(Kit.Roman(F($"The boy has tied them up, by the word. There are {Game.Count(b.Sum(x => x.Count))} letters. Mr. Cope, of Newark, buys them. He sells them on to whoever has something for that. The worse they are, the more he gives."), 20));
		on_.AddChild(Kit.At(v, 40, 62, 900));
		var y = 164f;
		var rows = Math.Max(1, b.Count);
		var rh = Math.Min(66f, 352f / rows);
		var told = new Control { MouseFilter = MouseFilterEnum.Ignore };
		on_.AddChild(Kit.At(told, 40, y + rows * rh + 2, 940, 28));
		void Tell(int i, string way)
		{
			Kit.Clear(told);
			told.AddChild(new Tickets(G.Chips(G.ForecastBundle(i, way)), 936));
		}
		Control? grab = null;
		var said = false;
		for (var i = 0; i < b.Count; i++)
		{
			var k = i;
			var x = b[i];
			on_.AddChild(Kit.At(new ColorRect { Color = Kit.White, MouseFilter = MouseFilterEnum.Ignore }, 40, y, 940, rh - 6));
			on_.AddChild(Kit.At(Kit.Wood(x.Word.Length == 0 ? T("THE REST") : T(x.Word), 20, wrap: false), 54, y + 2, 180));
			// (what it means that they came back is said once)
			var back = x.Dead > 0 && !said ? T(", ") + T("marked Deceased") : "";
			if (x.Dead > 0) said = true;
			on_.AddChild(Kit.At(Kit.Italic((x.Dead == 0 ? F($"{x.Count:#,0} letters") : F($"{x.Count:#,0} letters; {x.Dead:#,0} came back")) + back, 17, wrap: false), 54, y + rh - 32, 330));
			for (var j = 0; j < 4; j++)
			{
				var way = Ways[j];
				var on = _what[k] == way;
				var text = way switch { "sell" => F($"SELL {Game.Money(x.Cents)}"), "keep" => T("KEEP"), "burn" => T("BURN"), _ => F($"WRITE −{Game.Money(Game.ToWrite(x))}") };
				var c = Print.Button(text, 15, sound: "string");
				c.AddThemeStyleboxOverride("normal", Print.Box(on ? Print.Ink : Kit.White, Print.Ink, 2, 3));
				c.AddThemeStyleboxOverride("hover", Print.Box(on ? Print.Ink : Print.Paper, Print.Ink, 3, 3));
				foreach (var f in new[] { "font_color", "font_hover_color", "font_focus_color" }) c.AddThemeColorOverride(f, on ? Print.Paper : Print.Ink);
				var ring = Print.Box(new Color(0, 0, 0, 0), Print.Ink, 3, 0);
				ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 5;
				c.AddThemeStyleboxOverride("focus", ring);
				var over = way == "write" && !on && G.S.Cash + G.S.PutBy + sum - (_what[k] == "sell" ? x.Cents : 0) - Game.ToWrite(x) < 0;
				c.Disabled = over;
				c.Pressed += () => { _what[k] = way; _floor!.Put(k, way); List(k + way); };
				c.MouseEntered += () => Tell(k, way);
				c.FocusEntered += () => Tell(k, way);
				KeyboardAid.Note(c, Tickets.Spoken(G.Chips(G.ForecastBundle(k, way))));
				float[] at = { 390, 536, 648, 760 };
				float[] wide = { 140, 106, 106, 212 };
				on_.AddChild(Kit.At(c, at[j], y + 6, wide[j], rh - 18));
				if (focus == k + way) grab = c;
			}
			y += rh;
		}
		var foot = Kit.Column(2);
		foot.AddChild(Kit.Italic(T("To write to them all is a stamp each: to say what was in it, and to leave it off."), 18));
		foot.AddChild(Kit.Roman(sum >= 0 ? F($"In the till, {Game.Money(G.S.Cash)}, and {Game.Money(sum)} from Mr. Cope.") : F($"In the till, {Game.Money(G.S.Cash)}. The stamps are {Game.Money(-sum)}.") , 20));
		on_.AddChild(Kit.At(foot, 40, 732, 760));
		var go = Kit.Lever(T("THAT’S THE LOT ☞"), 400, 60, Lot, 23);
		Ring(go);
		on_.AddChild(Kit.At(go, 836, 730, 400, 60));
		YearMain.Start(grab ?? on_.GetChildren().OfType<Button>().FirstOrDefault() ?? go);
	}
	private BundleFloor? _floor;
	private Control? _sheet;

	/// <summary>It's done, and can't be undone; and then it's seen to be done, over the page that comes next.</summary>
	private void Lot()
	{
		if (!G.TheList(_what)) return;
		_main.Save();
		var floor = _floor!;
		_floor = null;
		RemoveChild(floor);
		_prompter.Cards = () => GetChildren().OfType<Button>();
		Fates();
		if (Motion.Now != Motion.Level.All) { Sfx.Play(_what.Contains("burn") ? "burn" : _what.Contains("sell") ? "nickels" : "string"); floor.QueueFree(); return; }
		var over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(over);
		over.AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		over.AddChild(floor);
		var c = Cues.On(over);
		var end = floor.Go(c, _what);
		c.Sound(end, "flats");
		c.Over(end, 0.3f, f => over.Position = new Vector2(-1290 * f, 0), Ease.Both);
		c.At(end + 0.3f, over.QueueFree);
		c.Go();
	}

	/// <summary>Whose picture goes with a name: most of those who wrote have never been seen.</summary>
	private string? Face(string key) => key switch
	{
		"holm" => "wc_reader", "pett" => "wc_sergeant", "voss" => "wc_boy", "opr" => "wc_clerk_c", "pruitt" => "wc_topper", "corry" or "came" => "wc_corry",
		"kraus" => "wc_kraus", "bradford" => "wc_widow", "ellsworth" => Kit.Ellsworth(G), "feeney" => "wc_feeney", "tuttle" => "wc_oldman", "lucia" => "wc_girl", "pell" => "wc_clerk", "marino" => "wc_seamstress", "haviland" => "wc_lady_b", "basin" => "wc_boy", "utica" => "wc_lady_c", "dunphy" => "wc_postman", "round" => "wc_shopgirl", "pillow" => "wc_lady", "pike" => "wc_widow_c", "dora" => "wc_seamstress_c",
		_ => null,
	};

	private void Fates()
	{
		_main.Strips(false);
		Clear();
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who wrote"), 32), 48, 12, 900));
		var all = G.C.Copy.Keys.Where(k => k.StartsWith("fate87:", StringComparison.Ordinal)).Select(k => (Key: k[7..], Item: G.Fate(k))).Where(f => f.Item.Body.Length > 0).ToList();
		// as many as there's room for, with those who only called at the counter the first to go
		foreach (var least in new[] { "round", "utica", "basin", "dunphy", "pike", "dora", "pillow" }) if (all.Count > 15) all.RemoveAll(f => f.Key == least);
		var dealt = new List<Control>();
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(170f, 640f / rows);
		for (var i = 0; i < all.Count; i++)
		{
			var row = Kit.Row(10);
			var pic = Kit.Picture(Face(all[i].Key) ?? "wc_sack", h - 22);
			pic.CustomMinimumSize = new Vector2(62, h - 22);
			row.AddChild(pic);
			var v = Kit.Column(2);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(all[i].Item.Head, 17));
			v.AddChild(Kit.Roman(all[i].Item.Body, 18));
			row.AddChild(v);
			// (it's the sheet under it that's moved: a row that's moved before its words are broken into lines keeps the height it had)
			var on_ = new Control { Position = new Vector2(36 + i % 3 * 410, 62 + i / 3 * h), Size = new Vector2(394, h - 10), MouseFilter = MouseFilterEnum.Ignore };
			AddChild(on_);
			on_.AddChild(Kit.At(row, 0, 0, 394, h - 10));
			dealt.Add(on_);
		}
		if (Motion.Now == Motion.Level.All)
		{
			// they're put down one after another, as they were in the drawer
			var c = Cues.On(this);
			c.Idle = true;
			for (var i = 0; i < dealt.Count; i++)
			{
				var row = dealt[i]; var home = row.Position;
				row.Position = home + new Vector2(0, 14); row.Modulate = Colors.Transparent;
				c.Over(0.05f + i * 0.045f, 0.16f, f => { if (!IsInstanceValid(row)) return; row.Position = home + new Vector2(0, 14 * (1 - f)); row.Modulate = new Color(1, 1, 1, f); });
				if (i % 3 == 0) c.Sound(0.06f + i * 0.045f, "deal", -6);
			}
			c.Go();
		}
		var on = Kit.Lever(T("THE LAST OF IT ☞"), 420, 60, Last, 24);
		Ring(on);
		AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	private void Last()
	{
		Clear();
		AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(16);
		var year = Kit.Wood("1887", 60, C);
		v.AddChild(year);
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Italic(G.Ending87, 26, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Roman(F($"{G.S.Names:#,0} people wrote. You opened {Game.Count(G.S.Opened.Count)} of the letters, and the rack did the others.") + (G.Back == 0 ? "" : Space + F($"{G.Back:#,0} came back.")) + (G.ToldOf.Count == 0 ? "" : Space + (G.ToldOf.Count == 1 ? T("Somebody wrote to you about one more.") : F($"Somebody wrote to you about {Game.Count(G.ToldOf.Count)} more."))), 23, C));
		if (G.GoalText87.Length > 0) v.AddChild(Kit.Roman(G.GoalText87 + Space + F($"There is {Game.Money(G.S.Cash)} in the till."), 23, C));
		AddChild(Kit.At(v, 150, 28, 980));
		AddChild(Kit.At(Kit.Picture("wc_blizzard", 210), 440, 440, 400, 210));
		// it has begun to
		var snow = Cutout.Sheet("weather", 440, 440, 400, 210);
		snow.Tell("kind", 1); snow.Tell("much", 0.42f); snow.Tell("wind", 0.3f);
		if (!Motion.Boils) snow.Tell("fps", 0.0001f);
		AddChild(snow);
		AddChild(Kit.At(Kit.Italic(T("It’s going to snow. After that the years go by a good deal faster."), 21, C), 170, 654, 940));
		var on = Kit.Lever(T("ON ☞"), 420, 64, _main.NextYear, 26);
		Ring(on);
		AddChild(Kit.At(on, 430, 690, 420, 64));
		var home = Print.Button(T("THE TITLE PAGE"), 15);
		home.Pressed += _main.Leave;
		AddChild(Kit.At(home, 538, 760, 204, 34));
		YearMain.Start(on);
		if (Motion.Now != Motion.Level.All) { Sfx.Play("stamp"); return; }
		// the year's stamped at the head of it
		var c = Cues.On(this);
		c.Idle = true;
		year.Modulate = Colors.Transparent;
		c.At(0.12f, () => { year.Modulate = Colors.White; year.PivotOffset = year.Size / 2; });
		c.Over(0.12f, 0.09f, f => year.Scale = Vector2.One * (1.7f - 0.7f * f), Ease.In);
		c.Sound(0.18f, "stamp");
		c.Over(0.21f, 0.12f, f => v.Position = new Vector2(150, 28 + 4 * MathF.Sin(f * MathF.PI)));
		c.Go();
	}
}

/// <summary>
/// The bundles, on the floor, between the stove and Mr. Cope's bag. Each stands by whatever's to be done with it; and when it has been settled, it's done.
/// </summary>
public sealed partial class BundleFloor : Control
{
	private const float Ground = 716;
	private readonly List<(Control On, TextureRect Pic, PostMail Mail)> _all = new();
	private readonly List<string> _way = new();
	private readonly Puppet _cope;
	private readonly TextureRect _bag, _stove;
	private readonly Fire _fire;
	private readonly float _gap;
	private readonly Puffs _smoke = new(0.7f, 90) { Going = false, Position = new Vector2(98, 556) };

	public BundleFloor(List<string> words)
	{
		AnchorRight = 1; AnchorBottom = 1;
		MouseFilter = MouseFilterEnum.Ignore;
		AddChild(new ColorRect { Position = new Vector2(30, Ground - 2), Size = new Vector2(1220, 3), Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore });
		// (the pipe goes up behind the paper)
		var clip = new Control { ClipContents = true, Position = new Vector2(34, 560), Size = new Vector2(132, 158), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(clip);
		clip.AddChild(_stove = Cutout.Pic("shop_stove", 14, 156 - 380, 100, 1, 2, 0.2f));
		clip.AddChild(_fire = new Fire(new Rect2(14 + 41 * 0.833f, 156 - 380 + 353 * 0.833f, 32, 20), 5));
		// (it's fed from the front, and flares about the middle of itself)
		_fire.PivotOffset = new Vector2(14 + 41 * 0.833f + 16, 156 - 380 + 353 * 0.833f + 14);
		AddChild(_smoke);
		_gap = Math.Min(100, 500f / Math.Max(1, words.Count));
		for (var i = 0; i < words.Count; i++)
		{
			var on = new Control { MouseFilter = MouseFilterEnum.Ignore };
			AddChild(on);
			var w = Math.Min(88, _gap - 12);
			var pic = PostArt.Pic("bundle", -w / 2, -w * 0.70f, w, 1.5f, 0.1f);
			on.AddChild(pic);
			var tag = Kit.Slip(Kit.Wood(words[i], 13, HorizontalAlignment.Center, wrap: false), 1, 2, Kit.White);
			tag.MouseFilter = MouseFilterEnum.Ignore;
			on.AddChild(Kit.At(tag, -w / 2 + 2, -w * 0.70f - 21, w - 6));
			var mail = new PostMail { Visible = false, Position = new Vector2(0, -20) };
			on.AddChild(mail);
			_all.Add((on, pic, mail));
			_way.Add("keep");
			on.Position = Place(i, "keep");
		}
		AddChild(_bag = PostArt.Pic("bag", 868, Ground - 94, 124, 2, 0.1f));
		AddChild(_cope = new Puppet("wc_cope", 560, new Vector2(1130, 720)));
	}

	private Vector2 Place(int i, string way) => way switch
	{
		"sell" => new Vector2(812 - i % 2 * 26, Ground - 2 - i % 3 * 12),
		"burn" => new Vector2(196 + i % 2 * 24, Ground - 2 - i % 3 * 12),
		_ => new Vector2(322 + _gap * i, Ground - 2),
	};

	/// <summary>It's put by the thing that it's for.</summary>
	public void Put(int i, string way)
	{
		var (on, _, mail) = _all[i];
		var was = _way[i];
		_way[i] = way;
		mail.Visible = way == "write";
		var from = on.Position; var to = Place(i, way);
		foreach (var x in on.GetChildren().OfType<Cues>()) x.Finish();
		if (Motion.Now != Motion.Level.All) { on.Position = to; return; }
		var c = Cues.On(on);
		c.Idle = true;
		c.Over(0, 0.3f, f => { on.Position = from.Lerp(to, f) - new Vector2(0, (from.DistanceTo(to) > 4 ? 70 : 12) * MathF.Sin(f * MathF.PI)); on.RotationDegrees = 10 * MathF.Sin(f * MathF.PI) * Math.Sign(to.X - from.X); }, Ease.Both);
		c.Sound(0.28f, way == "write" ? "pen" : "token", -4);
		c.Go();
		if (way == "sell") { _cope.Look(new Vector2(-1, 0.8f)); _cope.React(Mood.Glad); }
		else if (was == "sell") { _cope.Look(new Vector2(-1, 0.4f)); _cope.React(Mood.Sad); }
	}

	/// <summary>Into the stove, and the bag, and the post. What's returned is when it's all over.</summary>
	public float Go(Cues c, IReadOnlyList<string> what)
	{
		var t = 0.05f;
		var burnt = Enumerable.Range(0, _all.Count).Where(i => what[i] == "burn").ToList();
		var sold = Enumerable.Range(0, _all.Count).Where(i => what[i] == "sell").ToList();
		var written = Enumerable.Range(0, _all.Count).Where(i => what[i] == "write").ToList();
		var kept = Enumerable.Range(0, _all.Count).Where(i => what[i] == "keep").ToList();
		void Into(int i, float at, Vector2 to, float takes = 0.26f)
		{
			var on = _all[i].On; var from = on.Position;
			c.Over(at, takes, f => { if (!IsInstanceValid(on)) return; on.Position = from.Lerp(to, f) - new Vector2(0, 60 * MathF.Sin(f * MathF.PI)); on.Scale = Vector2.One * (1 - 0.72f * f); }, Ease.In);
			c.At(at + takes, () => on.Visible = false);
		}
		if (burnt.Count > 0)
		{
			c.Sound(t, "stove_door");
			for (var i = 0; i < burnt.Count; i++) Into(burnt[i], t + 0.08f + 0.09f * i, new Vector2(88, 660));
			var lit = t + 0.3f;
			c.Sound(lit, "burn");
			c.Over(lit, 0.7f, f => { _stove.Position = new Vector2(14 + 1.4f * MathF.Sin(f * 60) * (1 - f), _stove.Position.Y); _fire.Scale = Vector2.One * (1 + 0.9f * MathF.Sin(f * MathF.PI)); }, Ease.Even);
			for (var i = 0; i < 9; i++) c.At(lit + 0.07f * i, () => _smoke.One(7 + GD.Randf() * 6));
			t += 0.5f + 0.09f * burnt.Count;
		}
		if (sold.Count > 0)
		{
			for (var i = 0; i < sold.Count; i++) Into(sold[i], t + 0.09f * i, new Vector2(930, Ground - 56));
			var at = t + 0.24f + 0.09f * sold.Count;
			c.Over(at - 0.05f, 0.14f, f => _bag.Position = new Vector2(868, Ground - 94 + 6 * MathF.Sin(f * MathF.PI)));
			c.Sound(at, "nickels");
			c.At(at, () => _cope.React(Mood.Bow));
			t = at + 0.34f;
		}
		if (written.Count > 0)
		{
			for (var i = 0; i < written.Count; i++) { c.Sound(t + 0.12f * i, "postmark", i == 0 ? 0 : -5); Into(written[i], t + 0.1f + 0.12f * i, new Vector2(640, 860), 0.3f); }
			t += 0.3f + 0.12f * written.Count;
		}
		if (kept.Count > 0)
		{
			// they go up on the shelf, tied as they are
			for (var i = 0; i < kept.Count; i++) { var on = _all[kept[i]].On; var from = on.Position; c.Over(t + 0.05f * i, 0.24f, f => on.Position = from - new Vector2(0, 760 * f), Ease.In); }
			c.Sound(t, "string");
			t += 0.28f + 0.05f * kept.Count;
		}
		return t + 0.1f;
	}
}

/// <summary>An answer that hasn't gone yet, with a pen lying on it.</summary>
public sealed partial class PostMail : Prop
{
	public override void _Draw()
	{
		PostFlight.One1(this, new Vector2(58, 36), true);
		DrawLine(new Vector2(-8, 12), new Vector2(34, -26), Print.Paper, 7, true);
		DrawLine(new Vector2(-8, 12), new Vector2(34, -26), Print.Ink, 4, true);
		DrawLine(new Vector2(-8, 12), new Vector2(-14, 18), Print.Ink, 2, true);
	}
}
