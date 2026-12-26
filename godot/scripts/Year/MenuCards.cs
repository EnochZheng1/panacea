using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Panacea;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>The menu, over whatever is on the table.</summary>
public partial class YearMenu : Control
{
	public YearMenu(YearMain main)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(420, 0);
		v.AddChild(Kit.Wood(T("THE MENU"), 32, HorizontalAlignment.Center));
		v.AddChild(Kit.Italic(T("The year is saved as you go."), 18, HorizontalAlignment.Center));
		void Add(string text, Action pressed, bool solid = false)
		{
			var b = Print.Button(text, 20, solid);
			b.CustomMinimumSize = new Vector2(0, 44);
			b.Pressed += pressed;
			// (it comes up under the pointer, and nothing's in hand till that's moved)
			b.MouseFilter = MouseFilterEnum.Ignore;
			_all.Add(b);
			v.AddChild(b);
		}
		Add(T("☞ BACK TO THE SHOP"), main.CloseCard, true);
		if (main.Strip.Visible) Add(T("THE LIST, AND WHAT THE FIGURES ARE"), () => main.ShowList(0));
		Add(T("SETTINGS"), () => main.ShowCard(new SettingsCard(main, () => main.ShowCard(new YearMenu(main)))));
		var year = main.G.Year > 1887 ? 1888 : main.G.Year;
		Add(F($"BEGIN {year} AGAIN"), () => main.ShowCard(new Sure(main, F($"Begin {year} again?"), T("Everything since its first morning will be as if you hadn’t done it. The years before it stay as they were."), T("BEGIN IT AGAIN ☞"), main.YearAgain)));
		Add(T("SAVE, AND THE TITLE PAGE"), main.Leave);
		Add(T("SAVE, AND QUIT"), () => { main.Save(); main.GetTree().Quit(); });
		var card = Kit.Slip(v, 5, 26);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(card);
		AddChild(c);
		YearMain.Start((Control)v.GetChild(2));
	}
	private readonly System.Collections.Generic.List<Button> _all = new();

	public override void _Input(InputEvent e)
	{
		if (e is InputEventMouseMotion { Relative: var by } && by.LengthSquared() > 0 || e is InputEventMouseButton { Pressed: true }) foreach (var b in _all) b.MouseFilter = MouseFilterEnum.Stop;
	}
}

/// <summary>Asks before something that can't be taken back.</summary>
public partial class Sure : Control
{
	public Sure(YearMain main, string head, string body, string yes, Action done)
	{
		var v = Kit.Column(18);
		v.CustomMinimumSize = new Vector2(620, 0);
		v.AddChild(Kit.Wood(head, 30, HorizontalAlignment.Center));
		v.AddChild(Kit.Roman(body, 23, HorizontalAlignment.Center));
		var row = Kit.Row(16);
		row.Alignment = BoxContainer.AlignmentMode.Center;
		var go = Kit.Lever(yes, 290, 62, () => { main.CloseCard(); done(); }, 22);
		var no = Kit.Lever(T("NOT YET"), 290, 62, main.CloseCard, 22);
		foreach (var b in new[] { go, no }) { b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 6, 0)); row.AddChild(b); }
		v.AddChild(row);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 30));
		AddChild(c);
		YearMain.Start(no);
	}
}
