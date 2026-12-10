using System.Linq;
using Godot;
using Panacea.Game;
using Panacea.Paper;

namespace Panacea.UI;

/// <summary>
/// THE REGULARS, opened from the counter: every customer who comes back for the bottle, those
/// nearest the end first, each with how they look across the counter, the danger they are in this
/// month, the bottle's hold on them, their complaint and how long they have come. The counter has
/// room for a few cards; this has them all, in the drawers' large print. Opened from one regular's
/// card (a click, or Enter at the counter), it opens at that regular's page, set out in full.
/// </summary>
public partial class RegularsList : VBoxContainer
{
	public RegularsList(IGame game, string? inHand = null)
	{
		AddThemeConstantOverride("separation", 10);
		var m = game.Desk();
		var danger = ProofView.BottleDanger(m);
		var top = new HBoxContainer();
		top.AddChild(Print.Label("THE REGULARS", Print.Rye, 22, color: Print.Paper, wrap: false));
		var count = m.Regulars.Count;
		var sub = Print.Label(count == 0 ? "none yet" : $"{EditionWriter.Words(count)} in all, those nearest the end first", Print.FellIt, 16, HorizontalAlignment.Right, Print.Paper);
		sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		top.AddChild(sub);
		AddChild(Print.Panel(top, Print.Box(Print.Ink, Print.Ink, 0, 8)));

		// the page of the regular in hand, first and in full
		var chosen = inHand == null ? null : m.Regulars.FirstOrDefault(r => r.Id == inHand);
		if (chosen != null)
		{
			var page = new VBoxContainer();
			page.AddThemeConstantOverride("separation", 6);
			page.AddChild(Row(chosen, danger));
			var peril = ProofView.DangerSentence(chosen, danger);
			if (peril.Length > 0) page.AddChild(Print.Body(Print.Escape(peril), 15, justify: false));
			if (ProofView.Habit(chosen) is { TooltipText.Length: > 0 } hold) page.AddChild(Print.Body(Print.Escape(hold.TooltipText), 15, justify: false));
			AddChild(Print.Slip(page, 16));
		}

		var sheet = new VBoxContainer();
		sheet.AddThemeConstantOverride("separation", 6);
		sheet.AddChild(Print.Body("[i]How each looks across the counter, not what a doctor would find; and how a regular looks is not a promise: the peaky die sooner than the hale, and any of them may. The dagger marks those who may die this month, from age, their complaint and the bottle together: [/i]† AT RISK[i], and [/i]† IN DANGER[i] (white on black). A complaint marked deadly kills in time whatever the bottle. A regular who asks for the bottle by name has come to crave it, one shaking wants it and has not had it, and one ruined by it has spent beyond their means on it.[/i]", 15, justify: false));
		if (count == 0)
			sheet.AddChild(Print.Label("No one has come back for a second bottle yet.", Print.FellIt, 16));
		var first = true;
		foreach (var r in ProofView.ByDanger(m.Regulars, danger))
		{
			if (r == chosen) continue;
			if (!first) sheet.AddChild(Print.Rule(1, 0));
			first = false;
			sheet.AddChild(Row(r, danger));
		}
		if (count > (chosen == null ? 0 : 1) || count == 0) AddChild(Print.Slip(sheet, 16));
	}

	private static Control Row(Regular r, double bottleDanger)
	{
		var odds = ProofView.RiskOf(r, bottleDanger);
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 14);
		var who = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		who.AddThemeConstantOverride("separation", 0);
		who.AddChild(Print.Label(r.Name, Print.Rye, LargePrint.Pick(16, 18, 20)));
		var took = r.BottlesLastMonth > 0 ? $"; {EditionWriter.Words(r.BottlesLastMonth).ToLowerInvariant()} bottle{(r.BottlesLastMonth == 1 ? "" : "s")} last month" : "; none last month";
		// (when the odds are the game's own they are printed; this screen's own reckoning is a mark, not a figure)
		var chance = odds.Exact && ProofView.PerilOf(odds) != ProofView.Peril.None ? $" {Cap(ProofView.OddsWords(odds))}, {ProofView.BottlePart(odds)}." : "";
		who.AddChild(Print.Label($"{Cap(ProofView.Complaint(r))}. {Cap(ProofView.Since(r))}{took}; {(r.MonthsAsCustomer == 0 ? "new" : r.Mood)}.{chance}", Print.Fell, 15));
		row.AddChild(who);
		// how they look, the danger they are in, and the bottle's hold on them, set as on the cards at the counter
		var marks = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
		marks.AddThemeConstantOverride("separation", 3);
		var looks = ProofView.Health(r.Looks, r.Infant ? "infant " : "");
		looks.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
		marks.AddChild(looks);
		if (ProofView.PerilChip(odds) is { } peril)
		{
			peril.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
			marks.AddChild(peril);
		}
		if (ProofView.Habit(r) is { } habit)
		{
			habit.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
			marks.AddChild(habit);
		}
		row.AddChild(marks);
		row.TooltipText = ProofView.About(r, bottleDanger) + "\n" + ProofView.LooksKey;
		row.MouseFilter = MouseFilterEnum.Pass;
		return row;
	}

	private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
