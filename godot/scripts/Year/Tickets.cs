using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>
/// What a choice will do, as a row of tickets: a thin box for what's certain, a dashed one for what's likely, paper on ink for what hurts
/// somebody, and a question mark for what will only be known afterwards. Whatever there's no room for goes into one, with the rest of
/// them in its note. The same row is on the reply afterwards, and one ticket by itself is what flies to the strip.
/// </summary>
public partial class Tickets : Control
{
	/// <summary>How high one is, and how far it is from one row to the next.</summary>
	public const float High = 26, Row = 30;
	private const float Gap = 6;
	/// <summary>The type on them. It's over the floor at every size of type, so they're the same at all three.</summary>
	private const int Type = 15;

	private readonly List<(Chip Chip, Rect2 At)> _set = new();
	/// <summary>How many rows they took.</summary>
	public int Rows { get; }
	/// <summary>How many of them had to be put away under another.</summary>
	public int Folded { get; }
	/// <summary>How wide the widest row is.</summary>
	public float Wide { get; private set; }

	public Tickets(IReadOnlyList<Chip> chips, float width, int rows = 1)
	{
		// the pointer goes through to the card, but finds the note on the way
		MouseFilter = MouseFilterEnum.Pass;
		LargePrint.NoFit(this);
		_set = Spell(chips, width, Math.Max(1, rows));
		Folded = Math.Max(0, chips.Count - _set.Count + (_set.Count < chips.Count ? 1 : 0));
		Rows = _set.Count == 0 ? 0 : 1 + (int)Math.Round(_set.Max(s => s.At.Position.Y) / Row);
		Wide = _set.Count == 0 ? 0 : _set.Max(s => s.At.End.X);
		Size = CustomMinimumSize = new Vector2(width, Rows == 0 ? 0 : (Rows - 1) * Row + High);
	}

	/// <summary>
	/// The strip's own word for a figure is said on its ticket (good name +3, talk +2, trust +1), so that nobody has to know the pictures; it's left
	/// off again, the plainest picture first, only when there isn't the room.
	/// </summary>
	public static Chip Named(Chip c) => c.Text.Length > 0 && c.Text[0] is '+' or '−' ? c.Icon switch
	{
		"rosette" => c with { Text = F($"good name {c.Text}") }, "speech" => c with { Text = F($"talk {c.Text}") }, "heart" => c with { Text = F($"trust {c.Text}") }, _ => c,
	} : c;

	private static List<(Chip, Rect2)> Spell(IReadOnlyList<Chip> chips, float width, int rows)
	{
		foreach (var bare in new[] { "", "heart", "heart speech", "heart speech rosette" })
			if (Try(chips.Select(c => bare.Contains(c.Icon) && c.Icon.Length > 0 ? c : Named(c)).ToList(), width, rows) is { } set) return set;
		return Pack(chips, width, rows);
	}

	/// <summary>How wide a ticket is.</summary>
	public static float Width(Chip c) => MathF.Ceiling(Print.Rye.GetStringSize(c.Text, HorizontalAlignment.Left, -1, Type).X) + (Pictured(c) ? 32 : 16);
	private static bool Pictured(Chip c) => c.Icon.Length > 0;

	/// <summary>
	/// Sets them in rows, a short one at the end of whichever row has room for it; and if that isn't room enough, puts away under one that says how
	/// many whatever matters least, and leaves the rest as they were.
	/// </summary>
	private static List<(Chip, Rect2)> Pack(IReadOnlyList<Chip> chips, float width, int rows)
	{
		if (Try(chips, width, rows) is { } all) return all;
		// (nobody's hurt in the small print)
		var order = chips.Select((c, i) => (Chip: c, At: i)).OrderBy(x => Least(x.Chip, chips)).ThenBy(x => x.At).ToList();
		for (var keep = chips.Count - 1; keep > 0; keep--)
		{
			var kept = order.Take(keep).OrderBy(x => x.Chip.Look == ChipLook.Hurts ? 0 : 1).ThenBy(x => x.At).Select(x => x.Chip).ToList();
			// a fold that's there already is opened, and made again
			var over = order.Skip(keep).OrderBy(x => x.At).Select(x => x.Chip).ToList();
			var n = over.Sum(c => Away(c)?.Length ?? 1);
			var fold = new Chip("", F($"and {Game.Count(n)} more"), ChipLook.Certain, string.Join(T("; "), over.Select(c => Away(c) is { } ? c.Note : Named(c).Text)));
			foreach (var one in new[] { fold, fold with { Text = "…" } })
				if (Try(kept.Append(one).ToList(), width, rows) is { } set) return set;
		}
		return Try(order.Take(1).Select(x => x.Chip).ToList(), width, rows) ?? new();
	}

	/// <summary>How little it would matter if it had to be looked for: a hurt never is, and what will only come up again some day goes first.</summary>
	private static int Least(Chip c, IReadOnlyList<Chip> among) => c switch
	{
		{ Look: ChipLook.Hurts } => 0,
		{ Of.Kind: Stat.Later or Stat.Kept } => 5,
		{ Of: { Kind: Stat.Name, Why: "cap" } } => 4,
		{ Of.Kind: Stat.News or Stat.Line or Stat.Word } => 3,
		// (to have paid so much is to owe so much less)
		{ Of.Kind: Stat.Debt } when among.Any(o => o.Of?.Kind == Stat.Till) => 2,
		_ => 1,
	};

	/// <summary>Whether they'd all go into so many rows, with nothing put away.</summary>
	public static bool Go(IReadOnlyList<Chip> chips, float width, int rows) => Try(chips, width, rows) != null;

	/// <summary>In so many rows, a short one at the end of whichever has room for it; or null, if they won't go.</summary>
	private static List<(Chip, Rect2)>? Try(IReadOnlyList<Chip> some, float width, int rows)
	{
		var at = new float[rows];
		var set = new List<(Chip, Rect2)>();
		foreach (var c in some)
		{
			var w = Width(c);
			var r = Array.FindIndex(at, x => x == 0 || x + w <= width);
			if (r < 0 || w > width && some.Count > 1) return null;
			set.Add((c, new Rect2(at[r], r * Row, Math.Min(w, width), High)));
			at[r] += w + Gap;
		}
		return set;
	}

	/// <summary>What's been put away under a ticket by the rules, if it's that sort.</summary>
	private static string[]? Away(Chip c) => c.Of == null && c.Icon.Length == 0 && c.Note.Length > 0 && c.Note.Contains(T("; ")) ? c.Note.Split(T("; ")) : null;

	public override string _GetTooltip(Vector2 at) => _set.FirstOrDefault(s => s.At.Grow(2).HasPoint(at)) is { Chip: { } c } ? c.Note : "";

	/// <summary>What there is to say about them, for whoever hasn't got a mouse to point with.</summary>
	public static string Notes(IEnumerable<Chip> chips) => string.Join("\n", chips.Where(c => c.Note.Length > 0).Select(c => F($"{c.Text}: {c.Note}")));

	/// <summary>The same in one line of words, for the keyboard's note and the driver.</summary>
	public static string Spoken(IEnumerable<Chip> chips) => string.Join(T("; "), chips.Where(c => c.Text.Length > 0).Select(c => Named(c).Text));

	public override void _Draw()
	{
		foreach (var (c, r) in _set) Print1(this, c, r);
	}

	/// <summary>One ticket.</summary>
	public static void Print1(CanvasItem on, Chip c, Rect2 r)
	{
		var hurts = c.Look == ChipLook.Hurts;
		var (ink, paper) = hurts ? (Kit.White, Print.Ink) : (Print.Ink, Kit.White);
		on.DrawRect(r, paper);
		if (c.Look == ChipLook.Likely) Dashes(on, r.Grow(-0.6f), Print.Ink);
		else if (!hurts) on.DrawRect(r.Grow(-0.5f), Print.Ink, false, 1.2f);
		var x = r.Position.X + 8;
		if (Pictured(c)) { Icon.Draw(on, c.Icon, r.Position + new Vector2(6, 5), 16, ink, paper); x = r.Position.X + 26; }
		on.DrawString(Print.Rye, new Vector2(x, r.Position.Y + 18.6f), c.Text, HorizontalAlignment.Left, -1, Type, ink);
	}

	private static void Dashes(CanvasItem on, Rect2 r, Color ink)
	{
		void Side(Vector2 a, Vector2 b)
		{
			var len = a.DistanceTo(b); var way = (b - a) / len;
			var n = Math.Max(2, MathF.Round(len / 7)); var step = len / n;
			for (var i = 0; i < n; i++) on.DrawLine(a + way * step * i, a + way * (step * i + step * 0.56f), ink, 1.8f);
		}
		Side(r.Position, new Vector2(r.End.X, r.Position.Y)); Side(new Vector2(r.End.X, r.Position.Y), r.End);
		Side(new Vector2(r.Position.X, r.End.Y), r.End); Side(r.Position, new Vector2(r.Position.X, r.End.Y));
	}
}

/// <summary>A ticket in the air, on its way to the figure that it moves. It comes in small, and goes in smaller.</summary>
public partial class FlyingTicket : Control
{
	private readonly Chip _chip;
	private readonly Rect2 _r;
	public FlyingTicket(Chip chip)
	{
		_chip = chip = Tickets.Named(chip);
		MouseFilter = MouseFilterEnum.Ignore;
		_r = new Rect2(0, 0, Tickets.Width(chip), Tickets.High);
		Size = _r.Size;
		PivotOffset = Size / 2;
	}
	public override void _Draw()
	{
		DrawRect(new Rect2(_r.Position + new Vector2(3, 4), _r.Size), new Color(Print.Ink, 0.25f));
		Tickets.Print1(this, _chip, _r);
	}

	/// <summary>Where it is, part of the way from one place to another: up and over, and it's stamped down at the end.</summary>
	public void Fly(Vector2 from, Vector2 to, float f)
	{
		var over = new Vector2(Mathf.Lerp(from.X, to.X, 0.35f), Math.Min(from.Y, to.Y) - 26 + 0.12f * Math.Abs(from.Y - to.Y));
		var at = from.Lerp(over, f).Lerp(over.Lerp(to, f), f);
		Position = at - Size / 2;
		Scale = Vector2.One * (f < 0.15f ? Mathf.Lerp(0.5f, 1.12f, f / 0.15f) : f > 0.8f ? Mathf.Lerp(1, 0.72f, (f - 0.8f) / 0.2f) : Mathf.Lerp(1.12f, 1, (f - 0.15f) / 0.65f));
		RotationDegrees = (to.X > from.X ? 1 : -1) * 9 * MathF.Sin(f * MathF.PI);
	}
}

/// <summary>Under a row of buttons that haven't room for tickets of their own: what the one in hand would do, or, till there's one in hand, the last of them.</summary>
public partial class Foretold : Control
{
	private readonly List<Tickets> _all = new();
	public Foretold(Control row, float wide, List<List<Chip>> chips)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(wide, Tickets.High);
		foreach (var c in chips) { var t = new Tickets(c, wide) { Visible = false }; _all.Add(t); AddChild(t); }
		var i = 0;
		foreach (var b in row.GetChildren().OfType<Button>())
		{
			if (i >= _all.Count) break;
			var n = i++;
			KeyboardAid.Note(b, Tickets.Notes(chips[n]));
			b.MouseEntered += () => Show(n);
			b.FocusEntered += () => Show(n);
		}
		Show(_all.Count - 1);
	}
	private void Show(int n) { for (var i = 0; i < _all.Count; i++) _all[i].Visible = i == n; }
}
