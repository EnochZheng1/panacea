using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// The end of the year: Mr. Pell's article, made of the player's own notices; then what became of
/// everyone; then the last word, which he has left four lines for.
/// </summary>
public partial class ReckoningScreen : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;

	public ReckoningScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		_prompter = new Prompter { Away = () => _main.HasCard, Cards = () => Print.Descendants<Button>(this), Hurries = false };
		AddChild(_prompter);
		if (G.S.Phase == Phase.Closed) { Last(); return; }
		Article();
		// what the year was for, and what came of it, before anybody else has his say
		var on = GetChildren().OfType<Button>().LastOrDefault();
		AddChild(new TallyCard(G, 1885, T("MR. PELL HAS WRITTEN IT UP ☞"), () => { if (on != null) YearMain.Start(on); if (_knell) Sfx.After(0.3f, "knell"); }));
	}

	private readonly Prompter _prompter;

	private Control Sheet(float height)
	{
		// (whoever minds the keys stays)
		foreach (var c in GetChildren()) if (c != _prompter) { RemoveChild(c); c.QueueFree(); }
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var sheet = Kit.At(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1280, height);
		sheet.AddChild(new ColorRect { Color = Print.Paper, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(sheet);
		return sheet;
	}

	private void Article()
	{
		var a = G.Article!;
		var sheet = Sheet(716);
		var C = HorizontalAlignment.Center;
		sheet.AddChild(Kit.At(Kit.Roman(T("NEW-YORK, THURSDAY, DECEMBER 31, 1885."), 18), 40, 14, 500));
		sheet.AddChild(Kit.At(Kit.Italic(T("By Mr. Nathan Pell."), 19, HorizontalAlignment.Right), 900, 13, 340));
		sheet.AddChild(Kit.At(Print.Rule(), 40, 42, 1200));
		var v = Kit.Column(4);
		v.AddChild(Kit.Wood(a.Head, Wide(a.Head) > 20 ? 44 : 56, C));
		v.AddChild(Kit.Italic(a.Deck, 23, C));
		sheet.AddChild(Kit.At(v, 40, 50, 1200));
		var n = a.Exhibits.Count;
		var side = Kit.Column(10);
		side.AddChild(Kit.Roman(a.Opening, 20));
		if (a.Names.Count + a.Nameless > 0)
		{
			side.AddChild(Kit.Wood(T("THE NAMES."), 21, C));
			side.AddChild(Print.Rule(2f, 0));
			foreach (var name in a.Names) side.AddChild(Kit.Roman(name + Dot, a.Names.Count > 2 ? 17 : 18));
			if (a.Nameless > 0) side.AddChild(Kit.Italic(a.Names.Count > 0 ? F($"And {Game.Count(a.Nameless)} more, whom nobody at the shop knew.") : F($"{Game.Cap(Game.Count(a.Nameless))}, whom nobody at the shop knew."), 19));
		}
		// (it's read by the window, like the others)
		if (Motion.Boils) { AddChild(Kit.At(new ShadowsOver(), 0, 0, 1280, 716)); AddChild(new FlyOn(new Rect2(50, 160, 1180, 530))); }
		// (his last line is set under the page, on the black, where nothing can crowd it)
		AddChild(Kit.At(Kit.Italic(a.Closing, 21, color: Print.Paper), 40, Wide(a.Closing) > 150 ? 720 : 732, 690));
		var w = n == 0 ? 0 : n == 3 ? 276f : 300f;
		var x = 40f;
		foreach (var e in a.Exhibits)
		{
			var col = Kit.Column(10);
			col.AddChild(new Notice(G, null, e.Ad.Headline, e.Ad.Claim, e.Ad.Quote, w, LargePrint.Level > 0 ? 84 : n == 3 ? 104 : 124, 0.72f, e.Ad.Remedy));
			var month = T(Game.MonthNames[e.Ad.Month]);
			col.AddChild(Kit.Wood(month + Dot, 18));
			col.AddChild(Kit.Roman(e.Became, Wide(e.Became) > 300 ? 16 : Wide(e.Became) > 210 ? 17 : 19));
			sheet.AddChild(Kit.At(col, x, 168, w));
			x += w + 24;
		}
		sheet.AddChild(Kit.At(side, n == 0 ? 340 : x + 6, 168, n == 0 ? 600 : 1240 - x - 6));
		var on = Kit.Lever(T("WHAT BECAME OF EVERYONE ☞"), 480, 56, Fates, 21);
		AddChild(Kit.At(on, 760, 730, 480, 56));
		YearMain.Start(on);
		_knell = a.Names.Count + a.Nameless > 0;
	}

	private bool _knell;

	private void Fates()
	{
		Sfx.Play("page_turn");
		var a = G.Article!;
		var sheet = Sheet(800);
		sheet.AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		sheet.AddChild(Kit.At(Kit.Wood(T("The people who came in"), 34), 48, 20, 900));
		var i = 0;
		// they come on from the side they're on, one after another, and bow. Those who are gone don't, and don't move
		var on = Cues.On(this);
		foreach (var f in a.Fates)
		{
			var def = G.C.Cast.First(c => c.Name == f.Head);
			var alive = G.P(def.Id).Alive;
			var row = Kit.Row(14);
			var cut = def.Id is "thomas" or "ellsworth" ? Kit.Ellsworth(G) : def.Cut;
			var pic = new Control { CustomMinimumSize = new Vector2(84, 132), MouseFilter = MouseFilterEnum.Ignore };
			var at = 0.12f + i * 0.14f;
			if (alive)
			{
				var body = Body.Of(G, def.Id);
				var p = new Puppet(cut, 130, new Vector2(42, 131), left: i % 2 == 1) { Life = body.Life, Lids = body.Lids, Tremor = body.Tremor, TalksWith = false };
				var foot = new Control { MouseFilter = MouseFilterEnum.Ignore };
				foot.AddChild(p); pic.AddChild(foot);
				if (Motion.Now == Motion.Level.All)
				{
					var side = i % 2 == 0 ? -420 : 420;
					p.Visible = false;
					on.At(at, () => p.Visible = true);
					on.Over(at, 0.4f, t => foot.Position = new Vector2(side * (1 - t), -6 * MathF.Abs(MathF.Sin(t * MathF.PI * 4))));
					on.At(at + 0.4f, () => { if (IsInstanceValid(p)) p.React(Mood.Bow); });
				}
			}
			else
			{
				var gone = Kit.Picture(cut, 128);
				gone.Size = new Vector2(84, 128); gone.Modulate = new Color(1, 1, 1, 0.28f);
				pic.AddChild(gone);
			}
			row.AddChild(pic);
			var v = Kit.Column(4);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(f.Head, 20));
			v.AddChild(Kit.Roman(f.Body, 21));
			row.AddChild(v);
			// (what's said of them is said when they've come on)
			if (alive && Motion.Now == Motion.Level.All) { v.Modulate = Colors.Transparent; on.At(at + 0.3f, () => v.Modulate = Colors.White); }
			sheet.AddChild(Kit.At(row, 48 + i % 2 * 606, 84 + i / 2 * 146, 580, 134));
			i++;
		}
		on.Go();
		if (Motion.Boils) sheet.AddChild(Kit.At(new ShadowsOver(500, 1.6f), 0, 0, 1280, 534));
		// Mr. Pell, with the page still wet
		var s = G.C.SceneBy["statement"];
		var ask = Kit.Column(6);
		ask.AddChild(Kit.Italic(s.Stage + Space + s.Text, 21, color: Print.Paper));
		sheet.AddChild(Kit.At(new ColorRect { Color = Print.Ink, MouseFilter = MouseFilterEnum.Ignore }, 0, 534, 1280, 266));
		sheet.AddChild(Kit.At(ask, 48, 546, 1184));
		var options = G.Statements().ToList();
		var cols = 3;
		Button? first = null;
		for (var k = 0; k < options.Count; k++)
		{
			var o = options[k];
			var b = Kit.Choice(o.Label, o.Note, 386, 92, () => { if (G.Answer(o.Id)) { _main.Save(); Last(); } }, titleSize: 17);
			sheet.AddChild(Kit.At(b, 48 + k % cols * 399, 598 + k / cols * 100, 386, 92));
			first ??= b;
		}
		if (first != null) YearMain.Start(first);
	}

	private void Last()
	{
		Sfx.Play("stamp");
		var sheet = Sheet(800);
		var C = HorizontalAlignment.Center;
		var v = Kit.Column(16);
		v.AddChild(Kit.Wood("1885", 60, C));
		v.AddChild(Print.Rule(2f, 0));
		v.AddChild(Kit.Italic(G.Statement ?? "", 27, C));
		v.AddChild(Print.Rule(2f, 0));
		var dead = G.S.Deaths.Count(d => d.Of == "bottle");
		var lies = G.S.Ads.Count(a => a.Lie || a.QuoteLie);
		var n = G.S.Ads.Count;
		var sum = new[]
		{
			F($"{Game.Cap(Game.Count(G.S.Books.Sum(b => b.Bottles)))} bottles."),
			n == 0 ? T("No notices.") : n == 1 ? lies == 0 ? T("One notice, and it was so.") : T("One notice, and it wasn’t so.")
				: lies == 0 ? F($"{Game.Cap(Game.Count(n))} notices, all of them so.") : lies == n ? F($"{Game.Cap(Game.Count(n))} notices, none of them so.") : F($"{Game.Cap(Game.Count(n))} notices, {Game.Count(lies)} of them not so."),
			dead == 0 ? T("Nobody died of it.") : dead == 1 ? T("One person died of it.") : F($"{Game.Cap(Game.Count(dead))} people died of it."),
		};
		v.AddChild(Kit.Roman(string.Join(Space, sum), 24, C));
		v.AddChild(Kit.Roman(G.S.Flags.Contains("lost") ? F($"Mr. Tuttle has the key. There was {Game.Money(G.S.Cash)} in the till.") : (G.S.Flags.Contains("owns") ? T("The house is yours, and everybody in it. ") : G.S.Flags.Contains("building") ? T("The shop’s paid for. The building’s Mr. Tuttle’s. ") : T("The shop is nobody’s but yours. ")) + F($"There is {Game.Money(G.S.Cash)} in the till."), 24, C));
		// and what came of the rest of what it was for
		v.AddChild(new SixOf(G.TallyOf(1885).Six));
		sheet.AddChild(Kit.At(v, 190, 28, 900));
		// it's warm, and there's somebody asleep by it
		sheet.AddChild(new WarmStill(68, 594, 214));
		sheet.AddChild(new CatBy(1032, 597, 150));
		// the people who came in, those who are gone in gray
		var x = 340f;
		foreach (var (id, cut) in new[] { ("kraus", "wc_kraus"), ("bradford", "wc_widow"), ("ellsworth", Kit.Ellsworth(G)), ("marino", "wc_seamstress"), ("pell", "wc_clerk") })
		{
			// (those who are gone don't move)
			if (G.P(id).Alive) { var body = Body.Of(G, id); sheet.AddChild(new Puppet(cut, 190, new Vector2(x, 594), left: x > 640) { Halo = 2, TalksWith = false, Life = body.Life, Lids = body.Lids, Tremor = body.Tremor }); }
			else sheet.AddChild(Kit.Figure(cut, 190, new Vector2(x, 594), 0.24f));
			x += 150;
		}
		sheet.AddChild(Kit.At(Kit.Italic(T("The still is warm, and it’s only January."), 20, C), 190, 608, 900));
		if (Motion.Boils) sheet.AddChild(Kit.At(new ShadowsOver(560, 1.2f), 0, 0, 1280, 604));
		var next = Kit.Lever(T("ON TO 1886 ☞"), 420, 74, _main.NextYear, 28);
		next.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));
		sheet.AddChild(Kit.At(next, 430, 638, 420, 74));
		var again = Print.Button(T("BEGIN 1885 AGAIN"), 15);
		again.Pressed += _main.Again;
		sheet.AddChild(Kit.At(again, 430, 730, 204, 40));
		var home = Print.Button(T("THE TITLE PAGE"), 15);
		home.Pressed += _main.Leave;
		sheet.AddChild(Kit.At(home, 646, 730, 204, 40));
		YearMain.Start(next);
	}
}

/// <summary>The six things that a year might have come to besides, as six boxes in a row, and how many of them it did.</summary>
public partial class SixOf : Control
{
	private readonly List<Ambition> _six;
	public SixOf(List<Ambition> six) { _six = six; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(0, 30); }
	public override void _Draw()
	{
		var says = F($"{_six.Count(a => a.Done)} of {_six.Count}");
		var w = Print.Rye.GetStringSize(says, HorizontalAlignment.Left, -1, 22).X;
		var x = (Size.X - _six.Count * 36 - 10 - w) / 2;
		foreach (var a in _six)
		{
			DrawRect(new Rect2(x, 4, 22, 22), Print.Ink, false, 2);
			if (a.Done) Icon.Tick(this, new Vector2(x + 1, -1), 28, Print.Ink);
			else if (a.Lost) DrawLine(new Vector2(x - 5, 16), new Vector2(x + 27, 14), Print.Ink, 2.6f, true);
			x += 36;
		}
		DrawString(Print.Rye, new Vector2(x + 10, 24), says, HorizontalAlignment.Left, -1, 22, Print.Ink);
	}
}

/// <summary>The still, with something in it: it steams, and it drips.</summary>
public partial class WarmStill : Control
{
	private readonly float _k;
	private readonly Vector2 _at;
	private float _t;
	/// <summary>By its left side and its foot, and as wide as it's said to be.</summary>
	public WarmStill(float x, float foot, float wide)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		var high = wide * 1140 / 1240;
		_at = new Vector2(x, foot - high); _k = wide / 1240;
		AddChild(Cutout.Pic("still", x, _at.Y, wide, 1, 0, 0.5f));
	}
	public override void _Process(double delta) { if (!Motion.Boils) return; _t += (float)Math.Min(delta, 0.05); QueueRedraw(); }
	public override void _Draw()
	{
		// out of the top of the pot, and thinner as it goes
		var from = _at + new Vector2(372, 150) * _k;
		for (var i = 0; i < 5; i++)
		{
			var f = (_t * 0.32f + i / 5f) % 1;
			var at = from + new Vector2(16 * MathF.Sin(f * 5 + i * 2.1f) - 26 * f, -110 * f);
			DrawArc(at, 5 + 17 * f, 0, MathF.Tau, 26, new Color(Print.Ink, 0.7f * (1 - f)), 1.7f, true);
		}
		// and into the jar
		var d = _t % 1.6f;
		if (d < 0.34f) DrawCircle(_at + new Vector2(1010, 872 + 90 * d / 0.34f) * _k, 2.4f, Print.Ink);
	}
}
