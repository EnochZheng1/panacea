using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Panacea;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>The second card: whose shop it is.</summary>
public partial class Opening : Control
{
	public Opening(YearMain main, Action<string, int> signed, Action back)
	{
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(Kit.Figure("wc_proprietor", 610, new Vector2(292, 770)));
		AddChild(new ColorRect { Color = Print.Ink, AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1, OffsetTop = -34 });
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood("1885", 74));
		v.AddChild(Kit.Italic(T("Mulberry street, New-York. The second of January, and snowing."), 23));
		v.AddChild(Kit.Roman(T("The shop comes with a copper still, a stove, and a shelf of green bottles. You have $25. You owe $150, to a Mr. Amos Tuttle, who will come for it on Christmas Eve."), 23));
		v.AddChild(Kit.Roman(T("There is no law about what goes in a bottle, or about what you may say of it. Whatever you print is kept."), 23));
		v.AddChild(Kit.Italic(T("What name shall the sign painter put up?"), 21));
		var line = Kit.Row(12);
		line.AddChild(Kit.Wood(T("DR."), 34, wrap: false));
		var name = new LineEdit { Text = T("Merriweather"), MaxLength = 16, CustomMinimumSize = new Vector2(330, 54), SelectAllOnFocus = true };
		name.AddThemeFontOverride("font", Print.Rye);
		name.AddThemeFontSizeOverride("font_size", 30);
		name.AddThemeColorOverride("font_color", Print.Ink);
		name.AddThemeColorOverride("font_selected_color", Print.Paper);
		name.AddThemeColorOverride("selection_color", Print.Ink);
		name.AddThemeColorOverride("caret_color", Print.Ink);
		name.AddThemeStyleboxOverride("normal", Print.Box(Kit.White, Print.Ink, 3, 10));
		name.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 10));
		line.AddChild(name);
		v.AddChild(line);
		var go = Kit.Lever(T("HANG OUT THE SIGN ☞"), 430, 62, () => { signed(name.Text, 1885); Sfx.Play("board"); });
		go.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		v.AddChild(go);
		name.TextSubmitted += t => signed(t, 1885);
		var late = Print.Button(T("BEGIN IN A LATER YEAR"), 14);
		late.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		late.Pressed += () => main.ShowCard(new LaterYear(main, year => signed(name.Text, year)));
		v.AddChild(late);
		var leave = Print.Button(T("BACK TO THE TITLE PAGE"), 14);
		leave.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		leave.Pressed += back;
		v.AddChild(leave);
		AddChild(Kit.At(v, 560, 74, 640));
		YearMain.Start(name);
	}
}

/// <summary>For whoever has been through the early years already, or wants to see a later one.</summary>
public partial class LaterYear : Control
{
	public LaterYear(YearMain main, Action<int> begin)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(620, 0);
		v.AddChild(Kit.Wood(T("A later year"), 30, HorizontalAlignment.Center));
		v.AddChild(Kit.Roman(T("The game begins in 1885, and it’s best from there: the people remember. If you begin later, somebody else will have had the shop until then. He was kinder than most."), 21, HorizontalAlignment.Center));
		Button? first = null;
		foreach (var (year, title, note) in new[] { (1886, "1886", T("The round. What goes out through other people’s doors.")), (1887, "1887", T("The post. What people write, and what the rack sends them.")), (1906, T("1888, and on to the end"), T("The ledger, the magazine, and the label.")) })
		{
			var b = Kit.Choice(title, note, 620, 78, () => { main.CloseCard(); begin(year); }, titleSize: 22);
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			v.AddChild(b);
			first ??= b;
		}
		var no = Print.Button(T("BEGIN AT THE BEGINNING"), 16);
		no.CustomMinimumSize = new Vector2(0, 44);
		no.Pressed += main.CloseCard;
		v.AddChild(no);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 28));
		AddChild(c);
		YearMain.Start(no);
	}
}
