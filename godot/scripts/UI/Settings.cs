using System;
using System.Collections.Generic;
using System.Linq;
using Godot;


namespace Panacea.UI;

/// <summary>The player's settings, kept between sessions: the window, the sound and the size of the type.</summary>
public static class Settings
{
	public static string PathName = "user://settings.cfg";
	public static bool Fullscreen { get; private set; }
	public static bool Sound { get; private set; } = true;
	/// <summary>0 regular, 1 large, 2 larger (see <see cref="LargePrint"/>).</summary>
	public static int TextSize { get; private set; }
	/// <summary>The language, by its code; until one is chosen, the computer's own, if the game has it.</summary>
	public static string Language { get; private set; } = "";

	public static void Load()
	{
		var cfg = new ConfigFile();
		if (cfg.Load(PathName) == Error.Ok)
		{
			Fullscreen = (bool)cfg.GetValue("window", "fullscreen", false);
			Sound = (bool)cfg.GetValue("sound", "on", true);
			TextSize = Math.Clamp((int)cfg.GetValue("print", "size", 0), 0, LargePrint.Names.Length - 1);
			Language = (string)cfg.GetValue("print", "language", "");
		}
		Panacea.Slice.Lang.Set(Language.Length > 0 ? Language : OS.GetLocaleLanguage());
		Apply();
	}

	public static void SetFullscreen(bool on) { Fullscreen = on; Apply(); Save(); }
	public static void SetSound(bool on) { Sound = on; Apply(); Save(); }
	public static void SetTextSize(int level) { TextSize = Math.Clamp(level, 0, LargePrint.Names.Length - 1); Apply(); Save(); }

	public static void SetLanguage(string code) { Language = code; Panacea.Slice.Lang.Set(code); Save(); }

	private static void Apply()
	{
		// headless runs have no window to change, and a window that somebody has stretched is left as it is
		if (DisplayServer.GetName() != "headless" && _window != Fullscreen && Engine.GetMainLoop() is SceneTree { Root: { } window })
		{
			window.Mode = Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
			if (!Fullscreen) FitWindow(window);
			_window = Fullscreen;
		}
		Sfx.SetEnabled(Sound);
		LargePrint.SetLevel(TextSize);
	}

	private static bool? _window;

	/// <summary>Opens the window as large as the screen will comfortably take: the page is drawn at whatever size that is.</summary>
	private static void FitWindow(Window window)
	{
		// (the tools ask for the size that they want)
		if (OS.GetCmdlineUserArgs().Length > 0) return;
		var room = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
		if (room.Size.X < 320 || room.Size.Y < 200) return;
		var by = Math.Clamp(Math.Min(room.Size.X * 0.94f / 1280, room.Size.Y * 0.88f / 800), 0.5f, 3f);
		var size = new Vector2I((int)(1280 * by), (int)(800 * by));
		// (through the window itself, and not behind its back: the page is only drawn to the new size if the window knows of it)
		window.MinSize = new Vector2I(640, 400);
		window.Size = size;
		window.Position = room.Position + (room.Size - size) / 2;
	}

	private static void Save()
	{
		var cfg = new ConfigFile();
		cfg.SetValue("window", "fullscreen", Fullscreen);
		cfg.SetValue("sound", "on", Sound);
		cfg.SetValue("print", "size", TextSize);
		if (Language.Length > 0) cfg.SetValue("print", "language", Language);
		cfg.Save(PathName);
	}
}
