using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The end: the shop with nobody in it, and what they left there, and the lamp going down; what became of everybody; the last line in the Book; and
/// the curtain. On the curtain there's what it was all for, and after that there's the title again.
/// </summary>
public partial class EndScreen : Control
{
	private readonly YearMain _main;
	private readonly Control _page = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Prompter _prompter;
	private Shop? _shop;
	private Control? _left;
	private Game G => _main.G;

	public EndScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		Rehearsal.Begin(main);
		AddChild(_page);
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => _page.GetChildren().OfType<Button>() };
		AddChild(_prompter);
		The();
	}

	public override void _ExitTree() { Gone(); }

	/// <summary>The shop isn't what's to be seen any more.</summary>
	private void Gone()
	{
		if (_left != null && IsInstanceValid(_left)) _left.QueueFree();
		_left = null;
		if (_glass != null && IsInstanceValid(_glass)) _glass.QueueFree();
		_glass = null;
		if (_shop != null && IsInstanceValid(_shop)) _shop.Rest(this);
		_shop = null;
	}

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));

	// ---------- the shop, afterwards ----------

	private void The()
	{
		Kit.Clear(_page);
		var end = G.TheEnd();
		var shop = _shop = Shop.For(_main);
		shop.User = this;
		EndCrowd.Clear(shop);
		shop.Dress(G);
		shop.Evening(G);
		shop.Hang(G.Last == "sell" ? T("DRUGS") : G.Last == "shut" ? T("HATS") : null);
		// (it's the January after)
		shop.Street!.Set(G.Last == "label" ? new Weather(Sky.Snow, 0.22f, 0.2f) : new Weather(Sky.Rain, 0.3f, 0.3f));
		shop.Street.Lies(G.Last == "label" ? 24 : 0);
		shop.Street.Busy(1);
		_left = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		shop.Plane(Depth.Counter).AddChild(_left);
		var x = 214f;
		foreach (var (art, tall) in Left())
		{
			var p = Cutout.Stand(art, tall, Vector2.Zero, 1, 2.5f, 0);
			p.Position = new Vector2(x, 567 - tall); x += p.Size.X + 26;
			_left.AddChild(p);
		}
		// the chair's by the stove, if it was ever hers
		if (G.S.Flags.Contains("chair")) { var chair = Cutout.Stand("chair", 132, new Vector2(1150, 538), 0.9f, 2.5f); _left.AddChild(chair); _left.MoveChild(chair, 0); chair.Position += new Vector2(0, -6); }

		// what's said of it is written along the front of the counter
		var head = Kit.Wood(end.Head, Wide(end.Head) > 26 ? 30 : 40, color: Print.Paper, wrap: false);
		_page.AddChild(Kit.At(head, 44, 580, 780, 50));
		var px = LargePrint.Pick(25, 26, 28);
		while (px > 18 && Print.Fell.GetMultilineStringSize(end.Body, HorizontalAlignment.Left, 770, px).Y > 142) px--;
		var body = Kit.Roman(end.Body, px, color: Kit.White);
		body.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
		LargePrint.NoFit(_page);
		_page.AddChild(Kit.At(body, 44, 636, 780, 150));
		var gone = false;
		var on = Kit.Lever(T("WHAT BECAME OF EVERYONE ☞"), 410, 64, () => { if (gone) return; gone = true; Cues.FinishAll(); Fates(); }, 19, sound: "page_turn");
		_page.AddChild(Kit.At(on, 844, 706, 410, 64));
		YearMain.Start(on);

		// the lamp goes down a step to each thing that's said; and then there's the window, and the street
		void Light(float f) => shop.Lamps(Mathf.Lerp(0.6f, 0.82f, f), new Vector4(944, 150, Mathf.Lerp(560, 170, f), 0.98f - 0.3f * f), new Vector4(225, 250, 420, 0.34f), new Vector4(1224, 398, 150, 0.5f * (1 - f)));
		void Out() => shop.Lamps(0.8f);
		if (Motion.Now == Motion.Level.None) { Light(0.45f); return; }
		Light(0);
		var c = Cues.On(this);
		head.Modulate = Colors.Transparent;
		c.Over(0.5f, 0.5f, f => { if (IsInstanceValid(head)) head.Modulate = new Color(1, 1, 1, f); }, Ease.Even);
		body.VisibleCharacters = 0;
		var said = Sentences(end.Body);
		var t = 1.3f; var at = 0;
		for (var i = 0; i < said.Count; i++)
		{
			var (from, to, n) = (at, at + said[i], i);
			at = to;
			var long_ = Math.Max(0.5f, (to - from) * (Code == "zh" ? 0.05f : 0.021f));
			c.Over(t, long_, f => { if (IsInstanceValid(body)) body.VisibleCharacters = f >= 1 && to >= end.Body.Length ? -1 : from + (int)((to - from) * f); }, Ease.Even);
			var (a, b) = (n / (float)said.Count, (n + 1) / (float)said.Count);
			c.Over(t + long_, 0.3f, f => { if (IsInstanceValid(shop)) Light(Mathf.Lerp(a, b, f)); });
			t += long_ + 0.62f;
		}
		c.Sound(t + 0.3f, "lamp_out", at: 940);
		c.At(t + 0.34f, () => { if (IsInstanceValid(shop)) Out(); });
		// and whoever's owed it goes by, and stops, and looks in
		// (it's lighter out there than it was, once there's nothing lit in here)
		c.At(t + 0.5f, () => { if (IsInstanceValid(shop) && _shop == shop) shop.Street!.Dark(0.5f, false); });
		c.At(t + 1.1f, () => { if (IsInstanceValid(shop) && _shop == shop) LooksIn(shop, Owed()); });
		c.Go();
	}

	/// <summary>Somebody comes along the pavement, and stops, with the lamp on them, and looks in; and there's nobody there; and they go on.</summary>
	private void LooksIn(Shop shop, string who)
	{
		var glass = new Control { Position = Street.WindowAt, Size = new Vector2(384, 336), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		shop.Plane(Depth.Street).AddChild(glass);
		_glass = glass;
		var right = who is not ("wc_lady" or "wc_lady_c");
		var p = new Puppet(who, 268, new Vector2(-90, 374), 0.86f) { Halo = 2.5f };
		glass.AddChild(p);
		p.Step += () => Sfx.Play(G.Last == "label" ? "steps_snow" : Heard.Feet(who), -9, at: 220);
		void Then(float s, Action a) { var c = Cues.On(glass); c.Idle = true; c.At(s, a).Go(); }
		p.Walk(new Vector2(176, 374), 268, 3.4f, () =>
		{
			p.Look(new Vector2(right ? 0.8f : -0.8f, 0.2f));
			Then(1.5f, () => p.Look(new Vector2(0, 0.6f)));
			Then(2.6f, () => p.React(who is "wc_death" or "wc_kraus_old" or "wc_philadelphia" ? Mood.Thanks : Mood.Sad));
			Then(4.4f, () => p.Walk(new Vector2(490, 374), 268, 3.8f, glass.QueueFree));
		});
	}
	private Control? _glass;

	/// <summary>How long each thing is that's said, in letters.</summary>
	private static List<int> Sentences(string s)
	{
		var all = new List<int>(); var from = 0;
		for (var i = 0; i < s.Length; i++)
			if (s[i] is '。' || s[i] is '.' or '?' or '!' && (i + 1 >= s.Length || s[i + 1] is ' ' or '”'))
			{
				var to = i + 1;
				while (to < s.Length && s[to] is '”' or ' ') to++;
				if (to - from < 12 && to < s.Length) continue;
				all.Add(to - from); from = to; i = to - 1;
			}
		if (from < s.Length) all.Add(s.Length - from);
		return all;
	}

	/// <summary>What people left there, on the counter, from the left.</summary>
	private IEnumerable<(string Art, float Tall)> Left()
	{
		bool F(params string[] any) => any.Any(G.S.Flags.Contains);
		if (G.Last == "label") yield return ("wc_bottle_panacea_plain", 98);
		if (F("z_looked", "z_column", "z_nought")) yield return ("prop_ledger", 62);
		if (F("z_true", "z_would")) yield return ("prop_list", 74);
		if (F("z_read")) yield return ("prop_scrapbook", 70);
		if (F("z_pett")) yield return ("prop_row_of_letters", 48);
		if (F("z_ten", "z_voss")) yield return ("prop_envelope", 40);
		if (F("z_eggs", "z_lift")) yield return ("crate", 54);
		if (F("z_thomas", "z_told")) yield return ("prop_cutting", 52);
		if (F("z_glove", "z_sorry")) yield return ("prop_glove", 44);
	}

	/// <summary>Who it is that's in the street at the end.</summary>
	private string Owed()
	{
		bool Here(string who) => G.S.People.TryGetValue(who, out var p) && p.Alive && !p.Gone;
		bool F(string f) => G.S.Flags.Contains(f);
		if (G.Last == "sell") return "wc_philadelphia";
		if (G.Last == "shut") return "wc_widow_c";
		if (F("r_ask")) return "wc_reader";
		// he has been very patient
		if (F("r_sell")) return F("bad_label") || F("tar_label") ? "wc_death" : Here("kraus") ? "wc_kraus_old" : "wc_lady_c";
		return Here("thomas") && !F("thomas_wait") ? "wc_thomas_grown" : Here("lucia") ? "wc_lucia_grown" : "wc_boy";
	}

	// ---------- what became of everybody ----------

	/// <summary>
	/// Whose picture goes with what's said: as they were when they were last seen, which for most of them is that June. Whoever has died has a
	/// stone; and where it's a thing that's told of, it's the thing.
	/// </summary>
	private string Face(string key)
	{
		bool F(string f) => G.S.Flags.Contains(f);
		var gone = G.S.People.TryGetValue(key, out var p) && !p.Alive;
		return key switch
		{
			"holm" => F("holm_boy") ? "wc_doctor_holm" : "wc_reader",
			"pell" => gone ? "prop_scrapbook" : "wc_pell_old",
			"kraus" => gone && !F("z_wrote") ? "wc_widow_c" : gone || F("z_laugh") ? "wc_gravestone" : "wc_kraus_old",
			"thomas" or "bradford" or "marino" when gone => "wc_gravestone",
			"thomas" => "wc_thomas_grown", "bradford" => "wc_widow_chair", "marino" => "wc_filomena_grown", "lucia" => "wc_lucia_grown", "haviland" => "wc_lady_b",
			// (the Sergeant went in March: there's what he'd kept)
			"voss" => "wc_mailclerk", "pett" => "prop_row_of_letters", "haystack" => F("hay_saved") ? "wc_widow_b" : "wc_gravestone", "dora" => "wc_seamstress_c", "opr" => "wc_clerk_c",
			"feeney" => "wc_feeney", "tuttle" => "wc_tuttle_chair", _ => "wc_proprietor_old",
		};
	}

	private void Fates()
	{
		Gone();
		Kit.Clear(_page);
		_page.AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		_page.AddChild(Kit.At(Kit.Wood(T("The people who came in"), 32), 48, 12, 900));
		var all = G.C.Copy.Keys.Where(k => k.StartsWith("fate06:", StringComparison.Ordinal)).Select(k => (Key: k[7..], Item: G.Fate(k))).Where(f => f.Item.Body.Length > 0)
			.Select(f => new EndCall.One(Face(f.Key), f.Item.Head, f.Item.Body, f.Key == "thomas" && G.S.Flags.Contains("thomas_wait") ? Body.Well with { Life = 0.45f, Walk = 1.1f } : Body.Well)).ToList();
		_page.AddChild(new EndCall(all, 62, 640, 170));
		var on = Kit.Lever(T("THE BOOK ☞"), 420, 60, () => { Cues.FinishAll(); Book(); }, 24, sound: "page_turn");
		Ring(on);
		_page.AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	// ---------- the last line ----------

	/// <summary>The first page of the Book, where there's a line left at the foot; and it's written in, by hand.</summary>
	private void Book()
	{
		Kit.Clear(_page);
		_page.AddChild(new MagazineTable { AnchorRight = 1, AnchorBottom = 1 });
		var leaf = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_page.AddChild(leaf);
		var sold = G.S.Sales.Where(s => s.Month == 1).Take(9).ToList();
		var y = 100f;
		var ruled = Math.Max(y + 33.5f * (sold.Count + (G.From > 1885 ? 1 : 0)), 100 + 33.5f * 5);
		leaf.AddChild(new LedgerPaper { Position = new Vector2(190, 12), Size = new Vector2(900, 600), Ruled = ruled - 12 - 6, MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		// (what was written there has had time to go brown)
		var old = new Color(Print.Ink, 0.62f);
		leaf.AddChild(Kit.At(Kit.Wood(T("January, 1885."), 26, C, wrap: false), 190, 26, 900));
		// whoever came in later never saw this page, and there's somebody else's writing on it
		if (G.From > 1885)
		{
			leaf.AddChild(Kit.At(Kit.Italic(T("This page is in the other man’s hand."), 22, color: old, wrap: false), 300, y, 760));
			y += 33.5f;
		}
		foreach (var s in sold)
		{
			// who it was; one bottle; and what it came to
			leaf.AddChild(Kit.At(Kit.Italic(G.C.CastBy[s.Person].Name, 22, color: old, wrap: false), 300, y, 296));
			leaf.AddChild(Kit.At(Kit.Italic(T("Sold, one."), 21, color: old, wrap: false), 611, y, 106));
			leaf.AddChild(Kit.At(Kit.Italic(Game.Cents(s.Price), 22, HorizontalAlignment.Right, old, wrap: false), 726, y, 112));
			y += 33.5f;
		}
		y = ruled;
		var day = Kit.Wood(G.Last == "label" ? T("January, 1907.") : T("1907."), 21, wrap: false);
		var line = Kit.Italic(G.LastEntry(), 30, wrap: false);
		leaf.AddChild(Kit.At(day, 300, y, 760, 30));
		leaf.AddChild(Kit.At(line, 300, y + 30, 760, 42));
		var last = Kit.Italic(G.LastLine(), 26, C, Print.Paper);
		_page.AddChild(Kit.At(last, 190, 626, 900));
		var gone = false;
		var on = Kit.Lever(T("THE END ☞"), 300, 58, () => { if (gone) return; gone = true; Cues.FinishAll(); Curtain(); }, 24);
		_page.AddChild(Kit.At(on, 490, 700, 300, 58));
		var again = Print.Button(T("BEGIN AGAIN, IN 1885"), 14);
		again.Pressed += () => { if (!gone) { gone = true; _main.Again(); } };
		_page.AddChild(Kit.At(again, 1010, 726, 246, 36));
		YearMain.Start(on);
		if (Motion.Now == Motion.Level.None) return;

		var pen = new YearsPen();
		_page.AddChild(pen);
		day.Modulate = last.Modulate = Colors.Transparent;
		line.VisibleCharacters = 0;
		var c = Cues.On(this);
		c.Over(0.7f, 0.3f, f => day.Modulate = new Color(1, 1, 1, f), Ease.Even);
		var n = line.Text.Length;
		var each = Code == "zh" ? 0.16f : 1 / 17f;
		c.At(0.8f, () => pen.To(new Vector2(302, y + 64)));
		for (var k = 0; k * each < n * each; k += 9) c.Sound(1.3f + k * each, "pen", 0, 1, 0.08f, 400);
		c.Over(1.3f, n * each, f =>
		{
			if (!IsInstanceValid(line)) return;
			var k = Math.Min(n, (int)(n * f));
			line.VisibleCharacters = f >= 1 ? -1 : k;
			pen.To(new Vector2(302 + Print.FellIt.GetStringSize(line.Text[..k], HorizontalAlignment.Left, -1, 30).X, y + 64 - 3 * (k % 2)));
		}, Ease.Even);
		c.At(1.5f + n * each, pen.Away);
		c.Over(1.9f + n * each, 0.9f, f => last.Modulate = new Color(1, 1, 1, f), Ease.Even);
		c.Go();
	}

	// ---------- the curtain ----------

	private void Curtain()
	{
		// (a script that knows the first beta has the title next)
		if (Rehearsal.Scripted) { _main.Leave(); return; }
		foreach (var b in _page.GetChildren().OfType<Button>()) { b.FocusMode = FocusModeEnum.None; b.MouseFilter = MouseFilterEnum.Ignore; b.Disabled = false; }
		var drop = new EndCurtain();
		AddChild(drop);
		MoveChild(drop, _prompter.GetIndex());
		void Tally()
		{
			if (!IsInstanceValid(this) || !IsInsideTree()) return;
			Kit.Clear(_page);
			// what the years were for; and then every year there's been, in boxes; and there's the title again
			AddChild(new TallyCard(G, 1888, T("WHAT IT WAS ALL FOR ☞"), () => { Sfx.Play("page_turn"); AddChild(new ShapePage(G, _main.Leave)); }));
		}
		if (Motion.Now == Motion.Level.None) { drop.Down = 1; Tally(); return; }
		var c = Cues.On(this);
		c.Sound(0.02f, "flats", 0, 0.8f);
		c.Over(0.04f, 0.4f, f => drop.Down = 0.55f * f, Ease.Both);
		c.Over(0.5f, 0.42f, f => drop.Down = 0.55f + 0.45f * f, Ease.Drop);
		c.Sound(0.8f, "cloth");
		c.At(1.7f, () => Callable.From(Tally).CallDeferred());
		c.Go();
	}
}

/// <summary>The curtain that the title goes up on, coming down.</summary>
public partial class EndCurtain : Control
{
	private readonly TextureRect _cloth, _pelmet;
	public EndCurtain()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
		_cloth = TitleArt.Pic("curtain", -30, 0, 1340, 1, 0, 0.15f);
		_cloth.Size = new Vector2(1340, 800);
		AddChild(_cloth);
		_pelmet = TitleArt.Pic("wing", -26, 0, 92, 1, 2.5f, 0.2f);
		_pelmet.Visible = false;
		Down = 0;
	}
	public float Down { set => _cloth.Position = new Vector2(-30, -812 * (1 - value)); }
}

/// <summary>
/// Everybody, on one page, with a few words to each. They're alive: they come on one after another, from whichever side is nearer, and stand
/// there, and shift from one foot to the other. What's become of somebody is to be seen in how much of that they do.
/// </summary>
public partial class EndCall : Control
{
	public sealed record One(string Cut, string Head, string Says, Body Body);

	/// <summary>Somebody as high as a finger, cut out in one piece and stood up.</summary>
	private sealed class Figure { public TextureRect Pic = null!; public Vector2 Feet; public float Life, Lean, Hop, Phase, Bow, Side, Step, Turn = 1, Faces = 1; public bool Going, Chair; }
	private readonly List<Figure> _on = new();
	private readonly RandomNumberGenerator _rng = new();
	private double _next = 0.6, _t;

	/// <param name="top">Where they begin, down the page.</param>
	/// <param name="high">How much of it there is for them.</param>
	/// <param name="most">And how much one row of them may have.</param>
	public EndCall(IReadOnlyList<One> all, float top, float high, float most)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		_rng.Randomize();
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(most, high / Math.Max(1, rows));
		var c = Cues.On(this);
		var words = new List<Control>();
		for (var i = 0; i < all.Count; i++)
		{
			var one = all[i];
			var x = 36 + i % 3 * 410f; var y = top + i / 3 * h;
			var v = Kit.Column(2);
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(one.Head, 17));
			v.AddChild(Kit.Roman(one.Says, 18));
			words.Add(v);
			AddChild(Kit.At(v, x + 82, y, 314, h - 10));
			// (whoever's broad is brought down to the place there is)
			var t = YearsArt.Has("call_" + one.Cut) ? YearsArt.Of("call_" + one.Cut) : Kit.Small(one.Cut, 150);
			var thing = one.Cut.StartsWith("prop_", StringComparison.Ordinal);
			var k = Math.Min(Math.Min(150, h - 14) / t.GetHeight(), (thing ? 76f : 88f) / t.GetWidth());
			var pic = TitleArt.Hang(t, 0, 0, t.GetWidth() * k, 1, 0, 0);
			pic.PivotOffset = new Vector2(pic.Size.X / 2, pic.Size.Y);
			AddChild(pic);
			var stone = thing || one.Cut == "wc_gravestone";
			var f = new Figure { Pic = pic, Feet = new Vector2(x + 36, y + h - 10), Life = stone ? 0 : one.Body.Life, Phase = _rng.Randf() * 6, Chair = one.Cut is "wc_widow_c" or "wc_tuttle_chair" };
			_on.Add(f);
			Put(f);
			// nothing comes on for the dead. It's there
			if (stone || Motion.Now == Motion.Level.None) continue;
			var left = i % 3 == 0 || i % 3 == 1 && i / 3 % 2 == 0;
			var home = f.Feet; var from = new Vector2(left ? -60 : 1340, home.Y);
			f.Feet = from; Put(f);
			v.Modulate = Colors.Transparent;
			var at = 0.1f + i * 0.13f;
			var takes = (0.5f + Math.Abs(home.X - from.X) / 1000f) * Math.Clamp(one.Body.Walk / 0.75f, 0.9f, 1.4f);
			var paces = Math.Max(3, MathF.Round(Math.Abs(home.X - from.X) / 34));
			c.At(at, () => f.Going = true);
			c.Over(at, takes, g => { f.Feet = from.Lerp(home, g); var s = MathF.Sin(g * paces * MathF.PI); f.Hop = 5 * Math.Abs(s); f.Lean = 4 * s; if (g >= 1) { f.Going = false; f.Hop = f.Lean = 0; } Put(f); });
			c.Over(at + takes * 0.7f, 0.3f, g => v.Modulate = new Color(1, 1, 1, g), Ease.Even);
			if (i % 2 == 0) c.Sound(at + 0.1f, "shuffle", -4, at: left ? 200 : 1080);
		}
		// (the words are over whoever goes past in front of them)
		foreach (var w in words) MoveChild(w, -1);
		if (Motion.Now != Motion.Level.None) Ready += () => c.Go();
	}

	private void Put(Figure f)
	{
		var t = (float)_t;
		var breath = f.Going ? 0 : f.Life * MathF.Sin(t * 1.9f + f.Phase);
		// (whoever's in a chair rocks)
		var sway = f.Going ? 0 : f.Chair ? 4.2f * MathF.Sin(t * 1.7f + f.Phase) : 1.7f * f.Life * MathF.Sin(t * 0.9f + f.Phase);
		f.Pic.Position = f.Feet - f.Pic.PivotOffset - new Vector2(-f.Side, f.Hop);
		f.Pic.Scale = new Vector2(f.Turn, 1 + 0.012f * breath);
		f.Pic.RotationDegrees = f.Lean + sway + f.Bow;
	}

	/// <summary>Something that people do while they're stood there.</summary>
	private void Does(Figure f, int what)
	{
		if (f.Life <= 0 || f.Going) return;
		if (f.Chair) { f.Bow = 6; return; }
		switch (what)
		{
			case 0: f.Bow = f.Faces * 11; break;
			case 1: f.Hop = 9; break;
			case 2: f.Faces = -f.Faces; break;
			default: f.Step = f.Step > 0 ? -9 : 9; break;
		}
	}

	private Figure? _under;

	public override void _Process(double delta)
	{
		if (Motion.Now == Motion.Level.None) return;
		var dt = (float)Math.Min(delta, 0.1);
		_t += dt;
		foreach (var f in _on)
		{
			if (f.Life <= 0) continue;
			f.Bow = Mathf.MoveToward(f.Bow, 0, dt * 13);
			// round, as a piece of card goes round
			if (f.Turn != f.Faces) f.Turn = Mathf.MoveToward(f.Turn, f.Faces, dt * 5);
			if (!f.Going) { f.Hop = Mathf.MoveToward(f.Hop, 0, dt * 34); if (f.Side != f.Step) { f.Side = Mathf.MoveToward(f.Side, f.Step, dt * 26); f.Hop = Math.Max(f.Hop, 2.4f * Math.Abs(MathF.Sin(f.Side * 0.7f))); } }
			Put(f);
		}
		if (Cues.Busy) return;
		// whoever's pointed at knows it
		var at = GetViewport().GetMousePosition();
		var under = _on.FirstOrDefault(f => f.Life > 0 && new Rect2(f.Feet - new Vector2(38, 110), new Vector2(76, 114)).HasPoint(at));
		if (under != _under) { _under = under; if (under != null) { Does(under, 0); under.Hop = 7; Sfx.Play("shuffle", -6, at: under.Feet.X); } }
		_next -= dt * (Motion.Now == Motion.Level.Less ? 0.4f : 1);
		if (_next > 0) return;
		// one or other of them does something about it, now and then
		_next = _rng.RandfRange(0.25f, 0.7f);
		var one = _on[(int)(_rng.Randi() % (uint)_on.Count)];
		if (one.Life >= 0.5f || _rng.Randf() < 0.3f) Does(one, (int)(_rng.Randi() % 4));
	}
}

/// <summary>June, 1906: the shop's full. Whoever has been served stays, along the wall; and those who can't get in are at the window.</summary>
public static class EndCrowd
{
	private static readonly string[] Anybody = { "wc_oldman_b", "wc_lady_c", "wc_longshoreman_b", "wc_mother_c", "wc_clerk_b", "wc_seamstress_c", "wc_newcomer", "wc_driver", "wc_mother_b", "wc_oldman_c", "wc_longshoreman_c", "wc_lady" };
	private const string Name = "end_crowd";

	/// <summary>As many as there ought to be, as things now stand; and nobody, in any other year.</summary>
	public static void Fill(Shop shop, Game g)
	{
		var room = shop.Plane(Depth.Room);
		var on = room.GetChildren().OfType<Control>().FirstOrDefault(k => k.HasMeta(Name) && !k.IsQueuedForDeletion());
		var druggist = g.S.Phase == Phase.Reader && g.Last == "sell";
		if (g.Year != 1906 || g.S.Phase is not Phase.Counter && !druggist) { if (on != null) { on.QueueFree(); shop.Street!.OnTheStep(Array.Empty<string>()); } return; }
		if (on == null)
		{
			on = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
			on.SetMeta(Name, true);
			room.AddChild(on);
			room.MoveChild(on, 0);
		}
		// (before it's opened they're all on the step)
		if (shop.Shut) { Kit.Clear(on); shop.Street!.OnTheStep(Anybody.Skip(2).Take(7), 7); return; }
		// those who've been served, first to last; and then whoever only wanted to be there
		var served = g.S.Queue.Take(Math.Max(0, g.S.At)).Select(q => Guest.CutOf(g, g.C.SceneBy[q])).Where(c => !Guest.Nobody(c) && c != "wc_widow_chair").ToList();
		var all = Anybody.Take(druggist ? 5 : 4).Concat(served).Take(10).ToList();
		var k = on.GetChildCount();
		for (var i = k; i < all.Count; i++)
		{
			// they stand along the wall, under the shelf, and look over each other
			var x = 452 + (i * 4 % 10) * 50f + i % 3 * 4;
			var p = Cutout.Stand(all[i], Guest.Back(all[i]) * 1.02f + i % 4 * 5, new Vector2(x, 508 + i % 2 * 8), 0.52f + i % 3 * 0.05f, 2, 0.35f, i % 2 == 0);
			on.AddChild(p);
			if (i % 2 == 0) on.MoveChild(p, 0);
			if (k == 0 && g.S.At > 0 || Motion.Now == Motion.Level.None) continue;
			// in at the door, with the first of them; or it's the last to be served, who goes over there from the counter
			var home = p.Position; var way = k == 0 ? new Vector2(p.Position.X - 960, 0) : new Vector2(220, 0);
			p.Position = home - way; p.Modulate = Colors.Transparent;
			var c = Cues.On(p); c.Idle = true;
			c.Over(k == 0 ? 0.5f + i * 0.16f : 0.35f, 0.7f, f => { p.Position = home - way * (1 - f) - new Vector2(0, 5 * Math.Abs(MathF.Sin(f * 12))); p.Modulate = new Color(1, 1, 1, Math.Min(1, f * 4)); }).Go();
		}
		shop.Street!.OnTheStep(Anybody.Reverse().Take(druggist ? 2 : Math.Clamp(9 - g.S.At, 3, 7)), 7);
	}

	public static void Clear(Shop shop) { foreach (var k in shop.Plane(Depth.Room).GetChildren().OfType<Control>().Where(k => k.HasMeta(Name))) k.QueueFree(); }
}
