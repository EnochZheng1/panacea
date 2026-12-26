using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>The cards on the counter: dealt from under its edge, one after another, and swept off it.</summary>
public static class Cards
{
	/// <summary>How long a card must have been there before a press is meant for it.</summary>
	public const float Settled = 0.12f;

	/// <summary>Deals the cards that are on a bench already, in order, from a time in a list. They can be pressed as soon as they lie.</summary>
	public static void Deal(Cues c, float t, IReadOnlyList<Control> cards)
	{
		for (var i = 0; i < cards.Count; i++)
		{
			var card = cards[i];
			var home = card.Position;
			var askew = i % 2 == 0 ? 3f : -2.4f;
			var from = home + new Vector2(18 * (i % 2 == 0 ? 1 : -1), 800 - home.Y + 20);
			var n = i;
			if (Motion.Now != Motion.Level.None) { card.Position = from; card.SetMeta("dealt", ulong.MaxValue); }
			card.PivotOffset = card.Size / 2;
			c.Sound(t + i * 0.06f, "deal", 0, 1 + n * 0.04f, 0.01f, home.X + card.Size.X / 2);
			c.Over(t + i * 0.06f, 0.16f, f =>
			{
				if (!GodotObject.IsInstanceValid(card)) return;
				card.Position = from.Lerp(home, f);
				card.RotationDegrees = askew * (1 - f);
				if (f >= 1) card.SetMeta("dealt", Time.GetTicksMsec());
			});
		}
	}

	/// <summary>Whether a press on this card is meant for it: it has been lying there a moment.</summary>
	public static bool Ready(Control card) => Motion.Now == Motion.Level.None || !card.HasMeta("dealt") || Time.GetTicksMsec() - card.GetMeta("dealt").AsUInt64() is var ms && ms < ulong.MaxValue / 2 && ms > Settled * 1000 / Math.Max(1, Motion.Rush);

	/// <summary>Sweeps whatever lies on a bench off the right end of it; what was there is freed when it's gone. The one that was pressed goes last, and down.</summary>
	public static void Sweep(Control bench, Control? chosen = null)
	{
		var all = bench.GetChildren().OfType<Control>().Where(c => !c.IsQueuedForDeletion()).ToList();
		if (all.Count == 0) return;
		if (Motion.Now == Motion.Level.None || !bench.IsInsideTree()) { Kit.Clear(bench); return; }
		// they're only pictures of themselves from here on: nothing can press them, and nothing can find them
		var gone = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
		var host = bench.GetParent();
		host.AddChild(gone);
		host.MoveChild(gone, bench.GetIndex());
		var c = Cues.On(gone);
		c.Idle = true;
		foreach (var card in all)
		{
			var at = card.Position;
			bench.RemoveChild(card);
			gone.AddChild(card);
			card.Position = at;
			foreach (var b in Print.Descendants<Button>(gone)) { b.FocusMode = Control.FocusModeEnum.None; b.MouseFilter = Control.MouseFilterEnum.Ignore; b.RemoveMeta("card"); b.Disabled = false; }
			if (card == chosen) c.Over(0, 0.06f, f => card.Position = at + new Vector2(0, 4 * f)).Over(0.14f, 0.16f, f => card.Position = at + new Vector2(0, 4 + 250 * f), Ease.In);
			else c.Over(0, 0.2f, f => { card.Position = at + new Vector2(1300 * f, 14 * f); card.RotationDegrees = 5 * f; }, Ease.In);
		}
		c.At(0.32f, gone.QueueFree).Go();
	}
}

/// <summary>
/// Whoever is holding the book. A key or a click puts everything that's playing at its end; holding one down runs on, fast, through
/// whatever has nothing in it to decide, and stops where there's a choice. It never makes the choice.
/// </summary>
public partial class Prompter : Node
{
	/// <summary>The one thing there is to do next (NEXT ☞), if that's all there is: holding on presses it.</summary>
	public Button? Next { get; set; }
	/// <summary>What can be pressed while they're still talking.</summary>
	public Func<IEnumerable<Control>>? Cards { get; set; }
	/// <summary>True while there's something over the stage: a menu, or the Book.</summary>
	public Func<bool>? Away { get; set; }
	/// <summary>Whether holding on runs everything faster. Not where a thing is held for its own sake: a jar.</summary>
	public bool Hurries { get; set; } = true;
	/// <summary>A figure from 1 to 9.</summary>
	public Action<int>? Digit { get; set; }

	private bool _down;
	private double _held, _ended = 1;
	private ulong _nextSince;
	private Button? _nextWas;

	private static bool Runs(Key k) => k is Key.Enter or Key.KpEnter or Key.Space or Key.Right;

	public override void _Input(InputEvent e)
	{
		// (the menu, the list, the notes and the Book are always to be had: G, H, ? and Esc aren't for this)
		if (Away?.Invoke() == true) { Let(); return; }
		// (what's finished may be the end of the whole page, and of this with it)
		var page = GetViewport();
		if (e is InputEventKey k)
		{
			if (!k.Pressed) { if (Runs(k.Keycode)) Let(); return; }
			if (k.Echo || k.Keycode is Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock or Key.Escape or Key.Print or Key.G or Key.H or Key.Question or Key.Slash || k.Keycode is >= Key.F1 and <= Key.F35 || k.AltPressed || k.CtrlPressed || k.MetaPressed) return;
			var dealt = Cards?.Invoke().Any(Year1885.Cards.Ready) == true;
			var n = k.Keycode is >= Key.Key1 and <= Key.Key9 ? k.Keycode - Key.Key0 : k.Keycode is >= Key.Kp1 and <= Key.Kp9 ? k.Keycode - Key.Kp0 : 0;
			if (n > 0 && Digit != null)
			{
				var before = dealt;
				if (Cues.Busy) End();
				if (before) Digit((int)n);
				page.SetInputAsHandled();
				return;
			}
			if (Runs(k.Keycode)) { _down = true; _held = 0; }
			// the arrows and Tab walk about among the cards whoever's talking
			if (dealt && k.Keycode is Key.Tab or Key.Up or Key.Down or Key.Left or Key.Right) return;
			if (Cues.Busy || _ended < 0.12) { End(); page.SetInputAsHandled(); }
		}
		else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
		{
			if (!m.Pressed) { Let(); return; }
			_down = true; _held = 0;
			if (!Cues.Busy && _ended >= 0.12) return;
			// a card that's lying there may be taken in the middle of a word, and so may the menu
			var on = page.GuiGetHoveredControl();
			while (on is not null and not Button) on = on.GetParentControl();
			var ok = on is Button b && !b.Disabled && Year1885.Cards.Ready(b);
			if (Cues.Busy) End();
			if (!ok) page.SetInputAsHandled(); else _ended = 1;
		}
	}

	private void End() { if (Cues.Busy) { Cues.FinishAll(); _ended = 0; } }
	private void Let() { _down = false; _held = 0; Motion.Rush = 1; }

	public override void _Process(double delta)
	{
		_ended += delta;
		Year1885.Cues.Held = Away?.Invoke() == true;
		if (Next != _nextWas) { _nextWas = Next; _nextSince = Time.GetTicksMsec(); }
		if (!_down || !Hurries) return;
		_held += delta;
		if (_held < 0.25) return;
		Motion.Rush = 4;
		if (Next is { } n && IsInstanceValid(n) && n.IsInsideTree() && !Cues.Busy && Time.GetTicksMsec() - _nextSince > 90) { Next = null; n.EmitSignal(BaseButton.SignalName.Pressed); }
	}

	public override void _ExitTree() { Motion.Rush = 1; Year1885.Cues.Held = false; }
}
