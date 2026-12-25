using System;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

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
		Add(Settings.Fullscreen ? T("SCREEN: FULL") : T("SCREEN: WINDOW"), () => { Settings.SetFullscreen(!Settings.Fullscreen); Again(2); });
		Add(Sfx.Enabled ? T("SOUND: ON") : T("SOUND: OFF"), () => { Settings.SetSound(!Sfx.Enabled); Again(3); });
		string Loud(int v) => T(v switch { 0 => N("OFF"), <= 5 => N("LOW"), <= 8 => N("AS IT WAS MEANT"), _ => N("LOUD") });
		int Louder(int v) => v switch { 0 => 5, <= 5 => 8, <= 8 => 10, _ => 0 };
		Add(F($"VOICES: {Loud(Settings.Voices)}"), () => { Settings.SetVoices(Louder(Settings.Voices)); Again(4); Voice.Utter("hm", VoiceCast.ById("tuttle")); });
		Add(F($"MUSIC: {Loud(Settings.Music)}"), () => { Settings.SetMusic(Louder(Settings.Music)); Again(5); });
		Add(F($"EVERYTHING ELSE: {Loud(Settings.Effects)}"), () => { Settings.SetEffects(Louder(Settings.Effects)); Again(6); Sfx.Play("coin"); });
		Add(F($"SPEECH: {T(Settings.Telling switch { 0 => N("ALL AT ONCE"), 1 => N("SLOW"), 3 => N("QUICK"), _ => N("AS IT COMES") })}"), () => { Settings.SetTelling((Settings.Telling + 1) % 4); Again(7); });
		Add(YearMain.Figures ? T("NUMBERS: ON EVERY SCREEN") : T("NUMBERS: ONLY IN THE BOOK"), () => { YearMain.Figures = !YearMain.Figures; Again(8); });
		Add(T("☜ BACK"), back, true);
		var c = new CenterContainer { AnchorRight = 1, AnchorBottom = 1 };
		c.AddChild(Kit.Slip(v, 5, 26));
		AddChild(c);
		if (first != null) YearMain.Start(first);
	}
}
