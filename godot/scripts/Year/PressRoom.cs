using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Panacea;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;


namespace Year1885;

/// <summary>The presses, for as long as anyone cares to watch them.</summary>
public partial class PressRoom : Control
{
	private readonly Action _done;
	private double _t;
	private bool _over;
	private readonly Label _count;

	public PressRoom(string date, Action done)
	{
		_done = done;
		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Stop;
		AddChild(new ColorRect { Color = Print.Table, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
		var v = Kit.Column(12);
		v.AddChild(Kit.Wood(T("THE PRESSES ARE RUNNING"), 48, HorizontalAlignment.Center, Print.Paper));
		v.AddChild(Kit.Italic(date, 24, HorizontalAlignment.Center, Print.Paper));
		_count = Kit.Wood("", 30, HorizontalAlignment.Center, Print.Paper);
		v.AddChild(_count);
		AddChild(Kit.At(v, 140, 290, 1000));
		Sfx.Play("lever");
		// (the press itself is the place: SoundCues.Place("press"))
		Sfx.Run("sheet", 6, 0.4f, -4, 400, 900, after: 0.5f);
		Sfx.After(1.2f, "newsboy", 0, 1100);
		YearMain.Start(this);
	}

	public override void _Process(double delta)
	{
		_t += delta;
		_count.Text = F($"{(int)Math.Min(4000, _t * _t * 700):#,0} COPIES");
		if (_t > 2.6) End();
	}

	public override void _GuiInput(InputEvent e)
	{
		if (_t > 0.4 && (e is InputEventMouseButton { Pressed: true } || e is InputEventKey { Pressed: true })) { AcceptEvent(); End(); }
	}

	private void End()
	{
		if (_over) return;
		_over = true;
		Callable.From(_done).CallDeferred();
	}
}
