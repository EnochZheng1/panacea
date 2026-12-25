using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>Whatever can be set: how it's printed, and what's put up, on the left; and what's heard on the right. A press sets it there and then.</summary>
public partial class SettingsCard : Control
{
	public SettingsCard(YearMain main, Action back, int at = 0)
	{
		LargePrint.NoFit(this);
		var v = Kit.Column(14);
		v.AddChild(Kit.Wood(T("SETTINGS"), 32, HorizontalAlignment.Center));
		v.AddChild(Print.Rule(2f, 0));
		var cols = Kit.Row(18);
		v.AddChild(cols);
		var column = Kit.Column(12);
		cols.AddChild(column);
		var n = 0;
		Button? first = null;
		void Add(string what, string set, Action pressed, bool any = false)
		{
			var i = n++;
			var b = new Setting(what, set, any) { CustomMinimumSize = new Vector2(400, 54) };
			b.Pressed += pressed;
			column.AddChild(b);
			if (i == at) first = b;
		}
		// a setting that's pressed is set at once, and the card stays where it was
		void Again(int i) { main.Refresh(); main.ShowCard(new SettingsCard(main, back, i)); }
		Add(T("LANGUAGE"), All.First(l => l.Code == Code).Name, () => { main.Speak(Next); main.ShowCard(new SettingsCard(main, back)); }, true);
		Add(T("TYPE"), T(LargePrint.Names[LargePrint.Level]), () => { Settings.SetTextSize((LargePrint.Level + 1) % 3); Again(1); });
		Add(T("SCREEN"), Settings.Fullscreen ? T("FULL") : T("WINDOW"), () => { Settings.SetFullscreen(!Settings.Fullscreen); Again(2); });
		Add(T("MOTION"), Motion.Now switch { Motion.Level.All => T("ALL OF IT"), Motion.Level.Less => T("LESS"), _ => T("NONE") }, () => { Settings.SetMoving((Motion.Level)(((int)Motion.Now + 1) % 3)); Again(3); });
		Add(T("THE SUGGESTIONS"), Settings.Suggestions ? T("ON") : T("OFF"), () => { Settings.SetSuggestions(!Settings.Suggestions); Again(4); });
		column = Kit.Column(12);
		cols.AddChild(column);
		string Loud(int x) => x switch { 0 => T("OFF"), <= 5 => T("LOW"), <= 8 => T("AS IT WAS MEANT"), _ => T("LOUD") };
		int Louder(int x) => x switch { 0 => 5, <= 5 => 8, <= 8 => 10, _ => 0 };
		Add(T("SOUND"), Sfx.Enabled ? T("ON") : T("OFF"), () => { Settings.SetSound(!Sfx.Enabled); Again(5); });
		Add(T("VOICES"), Loud(Settings.Voices), () => { Settings.SetVoices(Louder(Settings.Voices)); Again(6); Heard_("hm"); });
		Add(T("MUSIC"), Loud(Settings.Music), () => { Settings.SetMusic(Louder(Settings.Music)); Again(7); });
		Add(T("EVERYTHING ELSE"), Loud(Settings.Effects), () => { Settings.SetEffects(Louder(Settings.Effects)); Again(8); Heard_("coin"); });
		Add(T("SPEECH"), Settings.Telling switch { 0 => T("ALL AT ONCE"), 1 => T("SLOW"), 3 => T("QUICK"), _ => T("AS IT COMES") }, () => { Settings.SetTelling(Settings.Telling switch { 1 => 2, 2 => 3, 3 => 0, _ => 1 }); Again(9); });
		var done = Print.Button(T("☜ BACK"), 20, solid: true);
		done.CustomMinimumSize = new Vector2(0, 50);
		done.Pressed += back;
		v.AddChild(done);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 26, Kit.White));
		AddChild(c);
		YearMain.Start(first ?? done);
	}

	/// <summary>So that somebody can tell what they've done: a word from Mr. Tuttle, or a coin.</summary>
	private static void Heard_(string what) { if (what == "coin") Sfx.Play("coin"); else Voice.Utter(what, VoiceCast.ById("tuttle")); }

	/// <summary>One of them: what it is at the left, and how it's set at the right.</summary>
	private sealed partial class Setting : Button
	{
		private readonly string _what, _set;
		private readonly bool _any;
		public Setting(string what, string set, bool any)
		{
			(_what, _set, _any) = (what, set, any);
			// (what a script presses it by)
			SetMeta("card", F($"{what}: {set}"));
			FocusMode = FocusModeEnum.All;
			MouseDefaultCursorShape = CursorShape.PointingHand;
			AddThemeStyleboxOverride("normal", Print.Box(Print.Paper, Print.Ink, 2, 0));
			AddThemeStyleboxOverride("hover", Print.Box(new Color("dcd8ce"), Print.Ink, 3, 0));
			AddThemeStyleboxOverride("pressed", Print.Box(Kit.White, Print.Ink, 4, 0));
			AddThemeStyleboxOverride("focus", Print.Box(new Color(0, 0, 0, 0), Print.Ink, 4, 0));
			MouseEntered += () => Sfx.Play("tick", 0, 0.15f);
			Pressed += () => Sfx.Play("ticket");
		}

		public override void _Draw()
		{
			var y = Size.Y / 2 + 7;
			DrawString(Print.Rye, new Vector2(16, y), _what, HorizontalAlignment.Left, -1, 18, Print.Ink);
			var a = Print.Rye.GetStringSize(_what, HorizontalAlignment.Left, -1, 18).X;
			var font = _any ? Print.Any : Print.Rye;
			var px = 18;
			while (px > 14 && font.GetStringSize(_set, HorizontalAlignment.Left, -1, px).X > Size.X - 50 - a) px--;
			var w = font.GetStringSize(_set, HorizontalAlignment.Left, -1, px).X;
			DrawRect(new Rect2(Size.X - w - 26, 11, w + 16, Size.Y - 22), Print.Ink);
			DrawString(font, new Vector2(Size.X - w - 18, y - (18 - px) / 2f), _set, HorizontalAlignment.Left, -1, px, Kit.White);
			// a leader, as in a bill of fare
			for (var x = 16 + a + 10; x < Size.X - w - 34; x += 7) DrawCircle(new Vector2(x, y - 2), 1.1f, Print.Ink);
		}
	}
}
