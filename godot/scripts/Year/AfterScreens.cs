using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>Ruled paper.</summary>
public partial class LedgerPaper : Control
{
	/// <summary>Where the first line is, and how far they are apart.</summary>
	public float First { get; init; } = 118;
	public float Step { get; init; } = 33.5f;
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), Kit.White);
		for (var y = First; y < Size.Y - 6; y += Step) DrawLine(new Vector2(20, y), new Vector2(Size.X - 20, y), new Color(Print.Ink, 0.22f), 1);
		foreach (var x in new[] { 92f, 412, 530, 660 }) DrawLine(new Vector2(x, First - 60), new Vector2(x, Size.Y - 12), new Color(Print.Ink, 0.32f), 1.2f);
	}
}

/// <summary>The end: what it came to, what became of everybody, and the last line in the Book.</summary>
public partial class EndScreen : Control
{
	private readonly YearMain _main;
	private Game G => _main.G;

	public EndScreen(YearMain main)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		The();
	}

	private static void Ring(Button b) => b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0));

	private void The()
	{
		Kit.Clear(this);
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var end = G.TheEnd();
		AddChild(Kit.Figure(G.Last switch { "sell" => "wc_philadelphia", "shut" => "wc_proprietor_old", _ => "wc_reader" }, 600, new Vector2(230, 770)));
		var v = Kit.Column(20);
		v.AddChild(Kit.Wood(end.Head, Wide(end.Head) > 26 ? 38 : 50));
		v.AddChild(Print.Rule());
		v.AddChild(Kit.Roman(end.Body, 28));
		AddChild(Kit.At(Kit.Slip(v, 4, 34, Kit.White), 440, 110, 780));
		var on = Kit.Lever(T("WHAT BECAME OF EVERYONE ☞"), 480, 64, Fates, 22);
		Ring(on);
		AddChild(Kit.At(on, 740, 706, 480, 64));
		YearMain.Start(on);
	}

	private string Face(string key) => key switch
	{
		"holm" => G.S.Flags.Contains("holm_boy") ? "wc_thomas_grown" : "wc_reader", "thomas" => "wc_clerk_c", "kraus" => "wc_kraus_old", "bradford" => "wc_gravestone", "marino" => "wc_filomena_grown", "lucia" => "wc_lucia_grown", "haviland" => "wc_lady_c",
		"pell" => G.P("pell").Alive ? "wc_pell_old" : "wc_clerk_b", "voss" => "wc_mailclerk", "pett" => "wc_sergeant", "haystack" => "wc_widow_c", "dora" => "wc_shopgirl", "feeney" => "wc_feeney", "tuttle" => "wc_oldman", "opr" => "wc_clerk", _ => "wc_proprietor_old",
	};

	private void Fates()
	{
		Kit.Clear(this);
		Sfx.Play("page_turn");
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.At(Kit.Wood(T("The people who came in"), 32), 48, 12, 900));
		var all = G.C.Copy.Keys.Where(k => k.StartsWith("fate06:", StringComparison.Ordinal)).Select(k => (Key: k[7..], Item: G.Fate(k))).Where(f => f.Item.Body.Length > 0).ToList();
		var rows = (int)Math.Ceiling(all.Count / 3.0);
		var h = Math.Min(170f, 640f / rows);
		for (var i = 0; i < all.Count; i++)
		{
			var row = Kit.Row(10);
			var dead = all[i].Key is "thomas" or "bradford" or "marino" && !G.P(all[i].Key).Alive;
			var pic = Kit.Picture(dead ? "wc_gravestone" : all[i].Key == "bradford" ? "wc_widow_chair" : all[i].Key == "kraus" && !G.P("kraus").Alive && !G.S.Flags.Contains("z_wrote") && !G.S.Flags.Contains("z_laugh") ? "wc_widow_c" : Face(all[i].Key), h - 22);
			pic.CustomMinimumSize = new Vector2(62, h - 22);
			row.AddChild(pic);
			var v = Kit.Column(2);
			v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			v.Alignment = BoxContainer.AlignmentMode.Center;
			v.AddChild(Kit.Wood(all[i].Item.Head, 17));
			v.AddChild(Kit.Roman(all[i].Item.Body, 18));
			row.AddChild(v);
			AddChild(Kit.At(row, 36 + i % 3 * 410, 62 + i / 3 * h, 394, h - 10));
		}
		var on = Kit.Lever(T("THE BOOK ☞"), 420, 60, Book, 24);
		Ring(on);
		AddChild(Kit.At(on, 812, 726, 420, 60));
		YearMain.Start(on);
	}

	/// <summary>The first page of the Book, where there's a line left at the foot.</summary>
	private void Book()
	{
		Kit.Clear(this);
		Sfx.Play("page_turn");
		AddChild(new ColorRect { Color = Print.Ink, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(new LedgerPaper { Position = new Vector2(190, 12), Size = new Vector2(900, 600), MouseFilter = MouseFilterEnum.Ignore });
		var C = HorizontalAlignment.Center;
		AddChild(Kit.At(Kit.Wood(T("January, 1885."), 26, C, wrap: false), 190, 26, 900));
		var y = 100f;
		// whoever came in later never saw this page, and there's somebody else's writing on it
		if (G.From > 1885)
		{
			AddChild(Kit.At(Kit.Italic(T("This page is in the other man’s hand."), 22, wrap: false), 300, y, 760));
			y += 33.5f;
		}
		foreach (var s in G.S.Sales.Where(s => s.Month == 1).Take(9))
		{
			AddChild(Kit.At(Kit.Italic(F($"{G.C.CastBy[s.Person].Name}. Sold, one. {Game.Money(s.Price)}."), 22, wrap: false), 300, y, 760));
			y += 33.5f;
		}
		var last = Kit.At(Kit.Column(2), 300, Math.Max(y, 100 + 33.5f * 5), 760);
		last.AddChild(Kit.Wood(G.Last == "label" ? T("January, 1907.") : T("1907."), 21));
		last.AddChild(Kit.Italic(G.LastEntry(), 30));
		last.Modulate = new Color(1, 1, 1, 0);
		AddChild(last);
		var tw = last.CreateTween();
		tw.TweenInterval(1.1f);
		tw.TweenProperty(last, "modulate:a", 1f, 1.2f);
		Sfx.After(1.1f, "slip");
		AddChild(Kit.At(Kit.Italic(G.LastLine(), 26, C, Print.Paper), 190, 626, 900));
		var on = Kit.Lever(T("THE END ☞"), 300, 58, _main.Leave, 24);
		AddChild(Kit.At(on, 490, 700, 300, 58));
		var again = Print.Button(T("BEGIN AGAIN, IN 1885"), 14);
		again.Pressed += _main.Again;
		AddChild(Kit.At(again, 1010, 726, 246, 36));
		YearMain.Start(on);
	}
}
