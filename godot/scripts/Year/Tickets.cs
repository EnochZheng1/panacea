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
/// somebody, and a question mark for what will only be known afterwards. If there isn't the room for all of them, they're a point smaller, and then
/// whatever matters least is only its picture, with the words in its note; what hurts somebody always has its words. The same row is on the reply
/// afterwards, and one ticket by itself is what flies to the strip.
/// </summary>
public partial class Tickets : Control
{
	/// <summary>How high one is, and how far it is from one row to the next.</summary>
	public const float High = 26, Row = 30;
	private const float Gap = 6;
	/// <summary>The type on them. It's over the floor at every size of type, so they're the same at all three, if there's room.</summary>
	private const int Type = 15;

	private readonly List<(Chip Chip, Rect2 At)> _set;
	/// <summary>How large the type on them is, here.</summary>
	public int Px { get; private set; } = Type;
	/// <summary>How many rows they took.</summary>
	public int Rows { get; }
	/// <summary>How many of them have only their picture to say it, or had to be put away under another.</summary>
	public int Folded { get; private set; }
	/// <summary>How many that cost something, or hurt somebody, have only their picture to say so: there oughtn't to be any.</summary>
	public int Mute { get; private set; }
	/// <summary>How far from as they should be: another row's better than two points off, and that's better than a picture with nothing said.</summary>
	public int Worse => Mute * 100 + Folded * 10 + (Type - Px > 1 ? 1 : 0);
	/// <summary>What's on them, as they're set: for the test of every card there is.</summary>
	public string Said => string.Join(" / ", _set.Select(s => s.Chip.Text.Length > 0 ? s.Chip.Text : $"({s.Chip.Icon})"));
	/// <summary>How wide the widest row is.</summary>
	public float Wide { get; private set; }

	public Tickets(IReadOnlyList<Chip> chips, float width, int rows = 1)
	{
		// the pointer goes through to the card, but finds the note on the way
		MouseFilter = MouseFilterEnum.Pass;
		LargePrint.NoFit(this);
		_set = Spell(chips, width, Math.Max(1, rows));
		Rows = _set.Count == 0 ? 0 : 1 + (int)Math.Round(_set.Max(s => s.At.Position.Y) / Row);
		Wide = _set.Count == 0 ? 0 : _set.Max(s => s.At.End.X);
		Size = CustomMinimumSize = new Vector2(width, Rows == 0 ? 0 : (Rows - 1) * Row + High);
	}

	/// <summary>
	/// The strip's own word for a figure is said on its ticket (good name +3, talk +2, trust +1), so that nobody has to know the pictures.
	/// </summary>
	public static Chip Named(Chip c) => c.Text.Length > 0 && c.Text[0] is '+' or '−' ? c.Icon switch
	{
		"rosette" => c with { Text = F($"good name {c.Text}") }, "speech" => c with { Text = F($"talk {c.Text}") }, "heart" => c with { Text = F($"trust {c.Text}") }, _ => c,
	} : c;

	private List<(Chip, Rect2)> Spell(IReadOnlyList<Chip> chips, float width, int rows)
	{
		var all = chips.Select(Named).ToList();
		bool Goes(IReadOnlyList<Chip> some, out List<(Chip, Rect2)> set)
		{
			for (Px = Type; Px >= LargePrint.Wood(13); Px--) if (Try(some, width, rows, Px) is { } at) { set = at; return true; }
			Px = LargePrint.Wood(13);
			set = new();
			return false;
		}
		if (Goes(all, out var set)) return set;
		// the least of them are only their pictures, one after another
		var may = all.Select((c, i) => (Chip: c, At: i)).Where(x => Pictured(x.Chip) && x.Chip.Look != ChipLook.Hurts).ToList();
		string Whole(Chip c) => c.Text + (c.Note.Length > 0 ? T(": ") + c.Note : "");
		bool Figure(int i) => chips[i].Text.Length > 0 && chips[i].Text[0] is '+' or '−';
		var some = all.ToList();
		List<(Chip, Rect2)>? Pictures(IEnumerable<(Chip Chip, int At)> order)
		{
			some = all.ToList();
			(Folded, Mute) = (0, 0);
			var bare = false;
			foreach (var (c, i) in order)
			{
				// (a figure's worth more than its name is, when its picture's beside it)
				if (!bare && Least(c, chips) <= 1)
				{
					bare = true;
					for (var k = 0; k < some.Count; k++) if (some[k].Text.Length > 0 && some[k].Text != chips[k].Text) { some[k] = chips[k] with { Note = Whole(some[k]) }; if (Goes(some, out var at)) { Folded++; return at; } }
				}
				Folded++;
				if (Least(c, chips) == 0) Mute++;
				some[i] = c with { Text = "", Note = Whole(c) };
				if (Goes(some, out var set)) return set;
			}
			return null;
		}
		if (Pictures(may.Where(x => Least(x.Chip, chips) > 0).OrderByDescending(x => Least(x.Chip, chips)).ThenBy(x => Figure(x.At)).ThenByDescending(x => x.At)) is { } fits) return fits;
		// (and if there isn't room for all of what it costs in words, there is for the figures)
		if (Pictures(may.OrderBy(x => Figure(x.At)).ThenByDescending(x => Least(x.Chip, chips)).ThenByDescending(x => x.At)) is { } figures) return figures;
		// (what hurts is better small than put away, even for somebody who's asked for large type)
		for (Px--; Px >= 13; Px--) if (Try(some, width, rows, Px) is { } small) return small;
		Px = LargePrint.Wood(13);
		// and if it's as narrow as that, whatever's over goes into one
		return Pack(some, width, rows);
	}

	/// <summary>How wide a ticket is.</summary>
	public static float Width(Chip c, int px = Type) => c.Text.Length == 0 ? 26 : MathF.Ceiling(Print.Rye.GetStringSize(c.Text, HorizontalAlignment.Left, -1, px).X) + (Pictured(c) ? 32 : 16);
	private static bool Pictured(Chip c) => c.Icon.Length > 0;

	/// <summary>Sets them in rows, and puts away under one that says how many whatever matters least, and leaves the rest as they were.</summary>
	private List<(Chip, Rect2)> Pack(IReadOnlyList<Chip> chips, float width, int rows)
	{
		// (nobody's hurt in the small print)
		var order = chips.Select((c, i) => (Chip: c, At: i)).OrderBy(x => Least(x.Chip, chips)).ThenBy(x => x.At).ToList();
		for (var keep = chips.Count - 1; keep > 0; keep--)
		{
			var kept = order.Take(keep).OrderBy(x => x.Chip.Look == ChipLook.Hurts ? 0 : 1).ThenBy(x => x.At).Select(x => x.Chip).ToList();
			// a fold that's there already is opened, and made again
			var over = order.Skip(keep).OrderBy(x => x.At).Select(x => x.Chip).ToList();
			var n = over.Sum(c => Away(c)?.Length ?? 1);
			Folded = Math.Max(Folded, n);
			var fold = new Chip("", F($"and {Game.Count(n)} more"), ChipLook.Certain, string.Join(T("; "), over.Select(c => Away(c) is { } || c.Text.Length == 0 ? c.Note : c.Text)));
			if (Try(kept.Append(fold).ToList(), width, rows, Px) is { } set) return set;
		}
		// (it's as wide as its words, wherever that is: nothing's ever printed outside of its box)
		return order.Take(1).Select(x => (x.Chip, new Rect2(0, 0, Width(x.Chip, Px), High))).ToList();
	}

	/// <summary>How little it would matter if it had to be looked for: a hurt never is, and what will only come up again some day goes first.</summary>
	private static int Least(Chip c, IReadOnlyList<Chip> among) => c switch
	{
		// (nor's what may turn out to: a weak heart that nobody has asked about)
		{ Look: ChipLook.Hurts } or { Icon: "grave" } or { Of.Kind: Stat.Body } or { Look: ChipLook.Unknown, Of: null } => 0,
		// (nor's whatever it costs)
		{ Of: { } e } when Costs(e) => 0,
		{ Of.Kind: Stat.Later or Stat.Kept } => 5,
		{ Of: { Kind: Stat.Name, Why: "cap" } } => 4,
		{ Of.Kind: Stat.News or Stat.Line or Stat.Word } => 3,
		// (to have paid so much is to owe so much less)
		{ Of.Kind: Stat.Debt } when among.Any(o => o.Of?.Kind == Stat.Till) => 2,
		_ => 1,
	};

	private static bool Costs(Effect e) => e.Kind switch
	{
		Stat.Till or Stat.Trust or Stat.Name or Stat.Regulars or Stat.Walkins or Stat.Firm or Stat.Growth or Stat.DoorPrice => e.Amount < 0,
		Stat.Talk or Stat.Costs => e.Amount > 0,
		Stat.Away or Stat.Leaves or Stat.Feeneys or Stat.Shuts or Stat.SentBack => true,
		Stat.Habit => e.Why is "wants" or "can't",
		_ => false,
	};

	/// <summary>Whether they'd all go into so many rows, with nothing put away, and no more than a point off.</summary>
	public static bool Go(IReadOnlyList<Chip> chips, float width, int rows) => Try(chips.Select(Named).ToList(), width, rows, LargePrint.Wood(14)) != null;

	/// <summary>In so many rows, a short one at the end of whichever has room for it; or null, if they won't go.</summary>
	private static List<(Chip, Rect2)>? Try(IReadOnlyList<Chip> some, float width, int rows, int px)
	{
		var at = new float[rows];
		var gap = some.Any(c => c.Text.Length == 0) ? 4 : Gap;
		var set = new List<(Chip, Rect2)>();
		foreach (var c in some)
		{
			var w = Width(c, px);
			var r = Array.FindIndex(at, x => x == 0 || x + w <= width);
			if (r < 0 || w > width) return null;
			set.Add((c, new Rect2(at[r], r * Row, w, High)));
			at[r] += w + gap;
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
		foreach (var (c, r) in _set) Print1(this, c, r, Px);
	}

	/// <summary>One ticket.</summary>
	public static void Print1(CanvasItem on, Chip c, Rect2 r, int px = Type)
	{
		var hurts = c.Look == ChipLook.Hurts;
		var (ink, paper) = hurts ? (Kit.White, Print.Ink) : (Print.Ink, Kit.White);
		on.DrawRect(r, paper);
		if (c.Look == ChipLook.Likely) Dashes(on, r.Grow(-0.6f), Print.Ink);
		else if (!hurts) on.DrawRect(r.Grow(-0.5f), Print.Ink, false, 1.2f);
		var x = r.Position.X + 8;
		if (Pictured(c)) { Icon.Draw(on, c.Icon, r.Position + new Vector2(c.Text.Length > 0 ? 6 : 5, 5), 16, ink, paper); x = r.Position.X + 26; }
		if (c.Text.Length > 0) on.DrawString(Print.Rye, new Vector2(x, r.Position.Y + 18.6f - (Type - px) * 0.4f), c.Text, HorizontalAlignment.Left, -1, px, ink);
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
