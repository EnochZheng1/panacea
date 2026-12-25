using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The title page: the shop as it was left, or a new one, and the language that it's all to be read in. Behind the words is <see cref="TitleStage"/>.</summary>
public partial class TitleScreen : Control
{
	public static string Version => T("0.9 beta");

	/// <summary>The one that's up, so that a setting that's pressed doesn't bring the curtain down.</summary>
	private static TitleScreen? _here;
	private static bool _seen;

	private readonly TitleStage _stage;
	private readonly bool _again;

	/// <param name="of">The game that's on the books, for the people in it: null when there isn't one.</param>
	public TitleScreen(YearMain main, string? saved, Action go, Action fresh, Game? of = null)
	{
		Rehearsal.Begin(main);
		_again = _here is { } h && IsInstanceValid(h) && h.IsInsideTree();
		_here = this;
		LabelledCut.Remedy = of?.S.Remedies[0].Name ?? T("Panacea");
		LabelledCut.PriceCents = 50;
		var C = HorizontalAlignment.Center;
		AddChild(_stage = new TitleStage(of, !_seen));

		var v = Kit.Column(11);
		void Add(string text, string? under, Action pressed, int size = 23)
		{
			var b = under == null ? Print.Button(text, size == 23 ? 20 : 15) : Kit.Choice(text, under, 436, 78, pressed, titleSize: size);
			if (under == null) { b.CustomMinimumSize = new Vector2(436, 42); b.Pressed += pressed; }
			// (they're bills, on a dark hoarding: the ring that says which is in hand is paper, and stands off from it)
			var ring = Print.Box(new Color(0, 0, 0, 0), Print.Paper, 3, 0);
			ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 6;
			b.AddThemeStyleboxOverride("focus", ring);
			v.AddChild(b);
		}
		// whatever's chosen is there at once, behind the flats: they only have to get out of the way
		void Leave(Action next) => TitleStage.Part(_stage, main, next);
		if (saved != null) Add(T("☞ GO ON"), saved, () => Leave(go));
		Add(T("A NEW SHOP"), T("From January, 1885. Two or three hours, to the end."), () =>
		{
			// a shop that's on the books isn't thrown away on one press
			if (saved == null) Leave(fresh);
			else main.ShowCard(new Sure(main, T("A new shop?"), F($"The one on the books will be lost. {saved}."), T("BEGIN ANOTHER ☞"), () => Leave(fresh)));
		});
		Add(T("SETTINGS"), null, () => main.ShowCard(new SettingsCard(main, main.CloseCard)));
		Add(T("THE SMALL PRINT"), null, () => main.ShowCard(new SmallPrint(main)));
		Add(T("QUIT"), null, () => main.GetTree().Quit());
		_stage.Bills.AddChild(Kit.At(v, 780, saved == null ? 304 : 296, 436));

		AddChild(_stage.Front);
		_stage.Pelmet.AddChild(Kit.At(Kit.Wood(T("PANACEA"), 112, C, wrap: false), 0, 8, 1280));
		_stage.Pelmet.AddChild(Kit.At(Kit.Italic(T("A business in patent medicines. New-York, 1885 to 1906."), 25, C, wrap: false), 0, 144, 1280));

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
		_stage.Pelmet.AddChild(Kit.At(tongues, 940, 26, 296));

		_stage.Apron.AddChild(Kit.At(Kit.Roman(T("This is a satire of the patent-medicine trade. There is drug use and addiction in it, and there are deaths, some of them of infants. The joke is on the men who sold it, and never on the people that they sold it to."), 19, C, Print.Paper), 90, 724, 1100));
		_stage.Apron.AddChild(Kit.At(Kit.Italic(Version, 16, HorizontalAlignment.Right, Print.Paper, wrap: false), 1140, 776, 120));
		foreach (var c in v.GetChildren().OfType<Button>().Take(1)) YearMain.Start(c);
	}

	public override void _Ready()
	{
		if (_seen && !_again) _stage.Return(); else _stage.Rise();
		_seen = true;
	}

	/// <summary>Any key or click has the curtain up at once; and it's still that key, or that click.</summary>
	public override void _Input(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }) _stage.Up();
	}

	public override void _GuiInput(InputEvent e)
	{
		if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m && _stage.Poke(m.Position)) AcceptEvent();
	}
}
