using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The title page: the shop as it was left, or a new one, and the language that it's all to be read in.</summary>
public partial class TitleScreen : Control
{
	public const string Version = "0.9 beta";

	public TitleScreen(YearMain main, string? saved, Action go, Action fresh)
	{
		var C = HorizontalAlignment.Center;
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(new ColorRect { Color = Print.Ink, AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1, OffsetTop = -112, MouseFilter = MouseFilterEnum.Ignore });
		AddChild(Kit.At(Kit.Wood(T("PANACEA"), 112, C, wrap: false), 0, 14, 1280));
		AddChild(Kit.At(Kit.Italic(T("A business in patent medicines. New-York, 1885 to 1906."), 25, C, wrap: false), 0, 152, 1280));
		AddChild(Kit.At(Print.Rule(), 90, 194, 1100));

		// whoever is waiting, and what for
		var x = 96f;
		foreach (var cut in new[] { "wc_longshoreman", "wc_widow", "wc_mother", "wc_seamstress", "wc_girl" })
		{
			AddChild(Kit.Figure(cut, cut == "wc_girl" ? 262 : 330, new Vector2(x, 700), 0.62f));
			x += 104;
		}
		AddChild(Kit.Figure("wc_proprietor", 468, new Vector2(648, 700)));

		var v = Kit.Column(11);
		void Add(string text, string? under, Action pressed, int size = 23)
		{
			var b = under == null ? Print.Button(text, size == 23 ? 20 : 15) : Kit.Choice(text, under, 440, 78, pressed, titleSize: size);
			if (under == null) { b.CustomMinimumSize = new Vector2(440, 42); b.Pressed += pressed; }
			b.AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 5, 0));
			v.AddChild(b);
		}
		if (saved != null) Add(T("☞ GO ON"), saved, go);
		Add(T("A NEW SHOP"), T("From January, 1885. Two or three hours, to the end."), () =>
		{
			// a shop that's on the books isn't thrown away on one press
			if (saved == null) fresh();
			else main.ShowCard(new Sure(main, T("A new shop?"), F($"The one on the books will be lost. {saved}."), T("BEGIN ANOTHER ☞"), fresh));
		});
		Add(T("SETTINGS"), null, () => main.ShowCard(new SettingsCard(main, main.CloseCard)));
		Add(T("THE SMALL PRINT"), null, () => main.ShowCard(new SmallPrint(main)));
		Add(T("QUIT"), null, () => main.GetTree().Quit());
		AddChild(Kit.At(v, 784, saved == null ? 250 : 216, 440));

		// each of the other languages, in its own words
		var tongues = Kit.Row(8);
		foreach (var (code, name) in All.Where(l => l.Code != Code))
		{
			var b = Print.Button(name, 18);
			b.AddThemeFontOverride("font", Print.Any);
			b.CustomMinimumSize = new Vector2(130, 40);
			b.Pressed += () => main.Speak(code);
			tongues.AddChild(b);
		}
		tongues.Alignment = BoxContainer.AlignmentMode.End;
		AddChild(Kit.At(tongues, 960, 22, 296));

		AddChild(Kit.At(Kit.Roman(T("This is a satire of the patent-medicine trade. There is drug use and addiction in it, and there are deaths, some of them of infants. The joke is on the men who sold it, and never on the people that they sold it to."), 19, C, Print.Paper), 90, 700, 1100));
		AddChild(Kit.At(Kit.Italic(Version, 16, HorizontalAlignment.Right, Print.Paper, wrap: false), 1140, 772, 120));
		foreach (var c in v.GetChildren().OfType<Button>().Take(1)) YearMain.Start(c);
	}
}

/// <summary>Whatever can be set: the language, the size of the type, the window, the sound, and the figures.</summary>
public partial class SettingsCard : Control
{
	public SettingsCard(YearMain main, Action back, int at = 0)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(520, 0);
		v.AddChild(Kit.Wood(T("SETTINGS"), 32, HorizontalAlignment.Center));
		var n = 0;
		Button? first = null;
		void Add(string text, Action pressed, bool solid = false)
		{
			var i = n++;
			var b = Print.Button(text, 19, solid);
			if (i == 0) b.AddThemeFontOverride("font", Print.Any);
			b.CustomMinimumSize = new Vector2(0, 46);
			b.Pressed += pressed;
			v.AddChild(b);
			if (i == at) first = b;
		}
		// a setting that's pressed is set at once, and the card stays where it was
		void Again(int i) { main.Refresh(); main.ShowCard(new SettingsCard(main, back, i)); }
		Add(F($"LANGUAGE: {All.First(l => l.Code == Code).Name}"), () => { main.Speak(Next); main.ShowCard(new SettingsCard(main, back)); });
		Add(F($"TYPE: {T(LargePrint.Names[LargePrint.Level])}"), () => { Settings.SetTextSize((LargePrint.Level + 1) % 3); Again(1); });
		Add(Settings.Fullscreen ? T("THE WINDOW: FULL SCREEN") : T("THE WINDOW: A WINDOW"), () => { Settings.SetFullscreen(!Settings.Fullscreen); Again(2); });
		Add(Sfx.Enabled ? T("SOUND: THE SHOP HEARD") : T("SOUND: HUSHED"), () => { Settings.SetSound(!Sfx.Enabled); Again(3); });
		Add(YearMain.Figures ? T("FIGURES: PRINTED ON EVERYTHING") : T("FIGURES: KEPT IN THE BOOK"), () => { YearMain.Figures = !YearMain.Figures; Again(4); });
		Add(T("☜ BACK"), back, true);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 26));
		AddChild(c);
		if (first != null) YearMain.Start(first);
	}
}

/// <summary>Who made what: the typefaces, the engine, and their licences.</summary>
public partial class SmallPrint : Control
{
	public SmallPrint(YearMain main)
	{
		var v = Kit.Column(12);
		v.CustomMinimumSize = new Vector2(860, 0);
		v.AddChild(Kit.Wood(T("THE SMALL PRINT"), 30, HorizontalAlignment.Center));
		var w = Kit.Column(10);
		w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		w.AddChild(Kit.Roman(F($"Panacea, {TitleScreen.Version}. Every person and every firm in it is made up, and so is every medicine. The recipes are not: things like them were sold over the counter, with no law to say what was in them, until the thirtieth of June, 1906."), 20));
		w.AddChild(Kit.Roman(T("The type is IM Fell English, by Igino Marini; Rye, by Nicole Fally; figures from Liberation Serif; and, for Chinese, faces cut from Noto Serif SC and LXGW WenKai. All of them are under the SIL Open Font License. The game runs on the Godot Engine, whose licence follows."), 20));
		w.AddChild(Print.Rule(1.4f, 0));
		w.AddChild(Kit.Roman(Engine.GetLicenseText(), 17));
		// the way into the game that came before this one
		var old = Print.Button(T("THE SANDBOX: AN EARLIER GAME, IN ENGLISH ONLY"), 14);
		old.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
		old.Pressed += main.Sandbox;
		w.AddChild(old);
		var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(860, 440) };
		sc.AddChild(w);
		Print.InkScrollbar(sc);
		v.AddChild(sc);
		var shut = Print.Button(T("SHUT IT"), 19, solid: true);
		shut.CustomMinimumSize = new Vector2(0, 46);
		shut.Pressed += main.CloseCard;
		v.AddChild(shut);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 26, Kit.White));
		AddChild(c);
		YearMain.Start(shut);
	}
}
