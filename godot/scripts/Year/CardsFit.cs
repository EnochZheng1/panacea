using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// <c>--try-cards</c>: has every sort of proprietor play the game through, and sets every card that any of them would have been shown, as wide as it would
/// be, in the size of type and the language that it was started in; and says which of them hadn't room for its words, or put its tickets away.
/// </summary>
public partial class CardsFit : Control
{
	private readonly YearMain _main;
	public CardsFit(YearMain main) => _main = main;

	public override void _Ready()
	{
		LargePrint.NoFit(this);
		int n = 0, bad = 0, folded = 0, steps = 0, strips = 0, months = 0, spilt = 0;
		var small = new SortedDictionary<string, int>();
		var shapes = new SortedDictionary<string, int>();
		var seen = new HashSet<string>();
		void Try(string where, string label, string note, string warning, string? cut, float w, float h, int size, List<Chip> chips, int rows)
		{
			if (!seen.Add($"{label}|{note}|{w}|{h}|{string.Join(",", chips.Select(c => c.Text))}")) return;
			var f = new CardFace(label, note, cut, w, h, size, chips, rows);
			var box = new Control { Size = new Vector2(w, h) };
			AddChild(box);
			f.OffsetRight = -34;
			box.AddChild(f);
			n++;
			var key = $"title {f.TitleSize}, note {f.NoteSize}";
			small[key] = small.GetValueOrDefault(key) + 1;
			if (!f.Fits) { bad++; if (bad <= 40) GD.Print($"HUD card {w:0}x{h:0} {where}: “{label}” “{note}” {warning}"); }
			if (f.Mute > 0) GD.Print($"HUD mute {f.Mute} at {w:0}x{h:0} {where}: “{label}”: {f.Said}");
			if (f.Folded > 0) { folded++; if (folded <= 25) GD.Print($"HUD folded {f.Folded} at {w:0}x{h:0} {where}: “{label}”: {f.Said}"); }
			RemoveChild(box); box.Free();
		}
		foreach (var kind in Players.Kinds)
			for (var seed = 0; seed < 2; seed++)
				Players.Play(kind, "fits" + seed, g =>
				{
					steps++;
					_main.Lay(g);
					if (g.S.Phase is not (Phase.Closed or Phase.Expose or Phase.Reader)) { _main.Strip.Set(g.StripNow()); if (_main.Strip.Tight is { } t && seen.Add(t)) { strips++; GD.Print("HUD strip " + t); } }
					if (g.S.Phase == Phase.Paper && g.SlipNow() != null) { months++; var m = new MonthCard(_main, "ON TO SEPTEMBER AND OCTOBER", () => { }); if (m.Spills is { } over) { spilt++; GD.Print($"HUD slip {g.S.Month} {over}"); } m.Free(); }
					if (g.Scene is not { } s) return;
					var options = g.Options();
					shapes[$"{options.Count(o => o.Remedy != null)} to sell, {options.Count(o => o.Remedy == null)} more"] = shapes.GetValueOrDefault($"{options.Count(o => o.Remedy != null)} to sell, {options.Count(o => o.Remedy == null)} more") + 1;
					foreach (var (o, r) in CounterScreen.Lay(options, o => g.Chips(g.Forecast(o.Id))))
					{
						var narrow = r.Size.X < 260;
						// (one that's shut has only why on it)
						var says = o.Shut is { } why ? new Chip("", why, ChipLook.Likely, "") : null;
						var fits = says != null && Tickets.Width(says) < r.Size.X - 40;
						Try($"{kind} fits{seed} {g.S.Month}:{g.S.Phase.ToString().ToLowerInvariant()}:{s.Id}.{o.Id}", o.Label, o.Shut == null || fits ? o.Note : o.Shut, o.Warning, o.Remedy == null ? null : "wc_bottle_syrup", r.Size.X, r.Size.Y, narrow ? 19 : 20, says == null ? g.Chips(g.Forecast(o.Id)) : fits ? new List<Chip> { says } : new(), says == null ? CounterScreen.Rows(o, r) : 2);
					}
				}, to: 1906);
		GD.Print($"HUD {n} cards from {steps} steps: {bad} hadn’t room, {folded} put a ticket away");
		GD.Print($"HUD {strips} strips too tight; {spilt} slips of {months} that spilt");
		foreach (var (k, v) in small) GD.Print($"HUD   {k}: {v}");
		foreach (var (k, v) in shapes) GD.Print($"HUD   {k}: {v}");
		GetTree().Quit();
	}
}
