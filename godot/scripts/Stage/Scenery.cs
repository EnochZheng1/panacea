using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// One screen to the next. The new one is there, and can be pressed, within a fifth of a second; the old one is moved out of the way
/// as a piece of scenery, and freed when it has gone. A press puts all of it at its end, like anything else.
/// </summary>
public static partial class Scenery
{
	public enum Change
	{
		/// <summary>At once.</summary>
		Cut,
		/// <summary>Two flats run on from the wings, and off again, with the scene changed behind them.</summary>
		Flats,
		/// <summary>An inked roller goes across, and what's behind it has been printed again.</summary>
		Roller,
		/// <summary>The leaf's torn off the calendar. (The counter does its own, of a morning: see <see cref="TearLeaf"/>.)</summary>
		Leaf,
		/// <summary>The page is folded, twice, and put on the pile.</summary>
		Fold,
		/// <summary>A slip, dropped.</summary>
		Slip,
		/// <summary>Three boards go up, and the light goes with them; and come down on the next scene.</summary>
		Shutter,
	}

	/// <summary>Puts a screen in the place of whatever's in the holder.</summary>
	public static Cues To(Control holder, Control next, Change how, Vector2? at = null)
	{
		// whatever's still going out of it is out
		foreach (var k in holder.GetChildren().Where(k => k.HasMeta("going"))) { holder.RemoveChild(k); k.QueueFree(); }
		var old = holder.GetChildren().OfType<Control>().ToList();
		next.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		var c = Cues.On(holder);
		void Swap() { foreach (var o in old) if (GodotObject.IsInstanceValid(o) && o.GetParent() == holder) { holder.RemoveChild(o); o.QueueFree(); } holder.AddChild(next); holder.MoveChild(next, 0); }
		if (how == Change.Cut || Motion.Now == Motion.Level.None || old.Count == 0) { Swap(); return c.Go(); }
		if (Motion.Now == Motion.Level.Less) how = Change.Slip;
		foreach (var o in old) Still(o);
		switch (how)
		{
			case Change.Flats or Change.Shutter:
			{
				var cover = new Wings(how == Change.Shutter);
				cover.SetMeta("going", true);
				holder.AddChild(cover);
				var shut = how == Change.Shutter ? 0.3f : 0.15f;
				c.Sound(0, how == Change.Shutter ? "shutter" : "flats");
				c.Over(0, shut, f => cover.Shut = f, Ease.Out);
				c.At(shut, () => { Swap(); holder.MoveChild(cover, -1); });
				c.Over(shut + 0.02f, how == Change.Shutter ? 0.26f : 0.18f, f => cover.Shut = 1 - f, Ease.In);
				c.At(c.Length, cover.QueueFree);
				break;
			}
			case Change.Roller:
			{
				// the new one's behind the roller, and the old one in front of it, on a sheet that's wiped away
				var sheet = Cutout.Sheet("impression", 0, 56, 1280, 744);
				sheet.SetMeta("going", true);
				holder.AddChild(sheet);
				sheet.Tell("at", -0.1f);
				c.Sound(0, "roller");
				c.At(0.04f, () => { Swap(); holder.MoveChild(sheet, -1); });
				c.Over(0.04f, 0.31f, f => sheet.Tell("at", -0.1f + 1.3f * f), Ease.Even);
				c.At(c.Length, sheet.QueueFree);
				break;
			}
			default:
			{
				// (the new one goes in under it)
				holder.AddChild(next);
				holder.MoveChild(next, 0);
				foreach (var o in old)
				{
					o.SetMeta("going", true);
					o.PivotOffset = new Vector2(640, 400);
					if (how == Change.Fold)
					{
						c.Sound(0, "paper_fold");
						// over its middle, and over again, and down on the pile
						c.Over(0, 0.12f, f => o.Scale = new Vector2(1 - 0.5f * f, 1), Ease.Both);
						c.Over(0.12f, 0.1f, f => o.Scale = new Vector2(0.5f, 1 - 0.5f * f), Ease.Both);
						c.Over(0.2f, 0.16f, f => { o.Position = new Vector2(-900 * f, 620 * f); o.RotationDegrees = -16 * f; }, Ease.In);
					}
					else c.Over(0, 0.14f, f => { o.Position = new Vector2(0, 760 * f); o.RotationDegrees = 2 * f; }, Ease.In);
				}
				c.At(c.Length, () => { foreach (var o in old) if (GodotObject.IsInstanceValid(o)) { o.GetParent()?.RemoveChild(o); o.QueueFree(); } });
				break;
			}
		}
		_ = at;
		return c.Go();
	}

	// ---------- the iris: into a street, and out of it ----------

	/// <summary>Where the ink has closed, if it has: the next screen opens from there (<see cref="Opens"/>).</summary>
	public static Vector2? Shut { get; set; }

	/// <summary>The ink closes round a place on the page, in so many seconds, and then there's the next thing. The strip stays.</summary>
	public static Cues Closes(Control on, Vector2 at, float seconds, Action<float>? near, Action then)
	{
		var c = Cues.On(on);
		if (Motion.Now != Motion.Level.All) { c.At(0, then); return c.Go(); }
		var ink = Ink(on, at);
		Shut = at;
		c.Over(0, seconds, f => near?.Invoke(f), Ease.In);
		c.Over(seconds * 0.2f, seconds * 0.8f, f => ink.Tell("hole", 1180 * (1 - f)), Ease.Out);
		c.At(seconds, then);
		return c.Go();
	}

	/// <summary>If the ink had closed, it opens again; the screen under it's there already, and can be pressed.</summary>
	public static void Opens(Control on, Vector2? at = null, Action<float>? far = null, float seconds = 0.34f)
	{
		if (Shut is not { } was) return;
		Shut = null;
		if (Motion.Now != Motion.Level.All) { far?.Invoke(1); return; }
		var ink = Ink(on, at ?? was);
		ink.Tell("hole", 0f);
		far?.Invoke(0);
		Cues.On(on).Over(0, seconds, f => ink.Tell("hole", 1180 * f), Ease.In).Over(0, seconds * 1.15f, f => far?.Invoke(f), Ease.Out).At(seconds * 1.15f, ink.QueueFree).Go();
	}

	private static ColorRect Ink(Control on, Vector2 at)
	{
		var ink = Cutout.Sheet("iris", 0, 56, 1280, 744);
		ink.Tell("at", at - new Vector2(0, 56)); ink.Tell("ink", Print.Ink);
		on.AddChild(ink);
		return ink;
	}

	/// <summary>It's only a picture of itself from here on: nothing in it moves, can be pressed, or can be found.</summary>
	public static void Still(Control o)
	{
		o.ProcessMode = Node.ProcessModeEnum.Disabled;
		void Quiet(Node n)
		{
			if (n is Control k) { k.MouseFilter = Control.MouseFilterEnum.Ignore; k.FocusMode = Control.FocusModeEnum.None; }
			foreach (var x in n.GetChildren()) Quiet(x);
		}
		Quiet(o);
	}

	/// <summary>The backs of two flats: canvas on a wooden frame, as they look from this side. Or the shutters.</summary>
	private sealed partial class Wings : Prop
	{
		private readonly bool _boards;
		private float _shut;
		public Wings(bool boards) { _boards = boards; AnchorRight = 1; AnchorBottom = 1; ClipContents = true; }
		public float Shut { set { _shut = value; QueueRedraw(); } }
		public override void _Draw()
		{
			if (_boards)
			{
				for (var i = 0; i < 3; i++)
				{
					var k = Math.Clamp(_shut * 3 - i, 0, 1);
					if (k <= 0) continue;
					var r = new Rect2(i * 427 - 2, 56 + 760 * (1 - k), 430, 760);
					DrawRect(r, Print.Ink);
					for (var j = 1; j < 6; j++) DrawLine(r.Position + new Vector2(j * 72, 0), r.Position + new Vector2(j * 72, 760), new Color(Print.Paper, 0.3f), 1.6f);
					DrawRect(new Rect2(r.Position + new Vector2(20, 120), new Vector2(390, 26)), new Color("2a2624")); DrawRect(new Rect2(r.Position + new Vector2(20, 560), new Vector2(390, 26)), new Color("2a2624"));
				}
				return;
			}
			for (var side = 0; side < 2; side++)
			{
				var x = side == 0 ? -660 * (1 - _shut) : 640 + 660 * (1 - _shut) - 10;
				var r = new Rect2(x - (side == 0 ? 10 : 0), 56, 660, 750);
				DrawRect(r, new Color("ddd7c8"));
				for (var y = r.Position.Y + 8; y < 800; y += 9) DrawLine(new Vector2(r.Position.X, y), new Vector2(r.End.X, y), new Color(Print.Ink, 0.07f), 1);
				var wood = new Color("c4b99f");
				void Beam(Vector2 a, Vector2 b, float w)
				{
					var n = (b - a).Normalized().Orthogonal() * w / 2;
					var p = new[] { a + n, b + n, b - n, a - n };
					DrawColoredPolygon(p, wood);
					DrawPolyline(p.Append(p[0]).ToArray(), Print.Ink, 2.4f, true);
				}
				Vector2 At(float u, float v) => r.Position + new Vector2(u * r.Size.X, v * r.Size.Y);
				Beam(At(0.04f, 0.5f), At(0.96f, 0.5f), 26);
				Beam(At(0.05f, 0.52f), At(0.48f, 0.97f), 20); Beam(At(0.95f, 0.48f), At(0.52f, 0.03f), 20);
				Beam(At(0.03f, 0), At(0.03f, 1), 30); Beam(At(0.97f, 0), At(0.97f, 1), 30);
				DrawString(Print.Rye, At(side == 0 ? 0.12f : 0.66f, 0.42f), side == 0 ? "O.P." : "P.S.", HorizontalAlignment.Left, -1, 44, new Color(Print.Ink, 0.72f));
				DrawRect(r, Print.Ink, false, 4);
			}
		}
	}

	/// <summary>
	/// The leaf of the month that's over is torn off the block, turns over, and drops; and there's the new one behind it. What's returned
	/// is when it's gone, in the list.
	/// </summary>
	public static float TearLeaf(Control on, Cues c, string was, string now)
	{
		if (Motion.Now != Motion.Level.All) return 0;
		var block = new Block(now, true) { Position = new Vector2(640 - 150, 214) };
		var leaf = new Block(was, false) { Position = new Vector2(640 - 150, 214) };
		on.AddChild(block); on.AddChild(leaf);
		leaf.PivotOffset = new Vector2(30, 0);
		c.Sound(0.06f, "leaf");
		c.Over(0.06f, 0.1f, f => leaf.RotationDegrees = 9 * f, Ease.In);
		c.Over(0.16f, 0.26f, f => { leaf.RotationDegrees = 9 + 34 * f; leaf.Position = new Vector2(490 + 90 * f, 214 + 640 * f); leaf.Scale = new Vector2(1 - 0.6f * MathF.Sin(f * MathF.PI), 1); }, Ease.In);
		c.Over(0.5f, 0.14f, f => block.Position = new Vector2(490, 214 - 560 * f), Ease.In);
		c.At(0.64f, () => { block.QueueFree(); leaf.QueueFree(); });
		return 0.5f;
	}

	/// <summary>A leaf of a calendar, as large as life.</summary>
	private sealed partial class Block : Prop
	{
		private readonly string _says; private readonly bool _card;
		public Block(string says, bool card) { _says = says; _card = card; Size = new Vector2(300, 320); }
		public override void _Draw()
		{
			if (_card) { DrawRect(new Rect2(-14, -44, 328, 382), Print.Paper); DrawRect(new Rect2(-10, -40, 320, 374), Print.Ink); DrawCircle(new Vector2(150, -26), 5, Print.Paper); }
			DrawRect(new Rect2(0, 0, 300, 320), Print.Ink); DrawRect(new Rect2(2, 2, 296, 316), Kit.White);
			DrawRect(new Rect2(2, 2, 296, 12), Print.Ink);
			var parts = _says.Split(',', 2, StringSplitOptions.TrimEntries);
			var size = 46;
			while (size > 16 && Print.Rye.GetStringSize(parts[0], HorizontalAlignment.Left, -1, size).X > 270) size--;
			DrawString(Print.Rye, new Vector2(0, 150), parts[0], HorizontalAlignment.Center, 300, size, Print.Ink);
			DrawRect(new Rect2(60, 176, 180, 3), Print.Ink);
			if (parts.Length > 1) DrawString(Print.Rye, new Vector2(0, 236), parts[1], HorizontalAlignment.Center, 300, 42, Print.Ink);
		}
	}
}
