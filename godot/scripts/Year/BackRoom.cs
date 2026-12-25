using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>The back room: six jars, a glass, and what the bottle will do to three people.</summary>
public partial class BackRoom : Control
{
	private readonly YearMain _main;
	private readonly Remedy _r;
	private readonly SortedDictionary<string, int> _pours;
	private readonly Glass _glass = new();
	private readonly Dictionary<string, Label> _counts = new();
	private readonly Dictionary<string, Button> _less = new(), _more = new();
	private readonly VBoxContainer _does = Kit.Column(10);
	private readonly Label _cost = Kit.Italic("", 21);
	private readonly Button _done;

	public BackRoom(YearMain main, string remedy, Action done)
	{
		_main = main;
		MouseFilter = MouseFilterEnum.Ignore;
		var g = main.G;
		_r = g.Remedy(remedy)!;
		_pours = new(_r.Pours, StringComparer.Ordinal);
		if (!_r.Made) _pours[remedy == "syrup" ? "syrup" : "spirit"] = 2;
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		AddChild(main.TopLine(""));
		var head = Kit.Column(0);
		head.AddChild(Kit.Wood(_r.Name, 34, HorizontalAlignment.Center));
		head.AddChild(Kit.Italic(remedy switch { "syrup" => T("In the small bottle. It will go to mothers, whatever you put on it."), "bitters" => T("In the square bottle. For stomachs, and for people who don’t drink."), _ => T("In the tall bottle. For anyone.") }, 21, HorizontalAlignment.Center));
		AddChild(Kit.At(head, 260, 14, 760));

		// the jars
		var i = 0;
		foreach (var d in Drugs.All)
		{
			var id = d.Id;
			var row = Kit.Row(10);
			var words = Kit.Column(1);
			words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			words.AddChild(Kit.Wood(T(d.Name), 21));
			words.AddChild(Kit.Italic(T(d.Note), 17));
			row.AddChild(words);
			Button Step(string text, int by)
			{
				var b = Print.Button(text, 24, sound: by > 0 ? "pour" : "tick");
				b.CustomMinimumSize = new Vector2(46, 46);
				b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
				b.TooltipText = by > 0 ? F($"Pour half an ounce of {T(d.Name).ToLowerInvariant()}.") : F($"Take half an ounce of {T(d.Name).ToLowerInvariant()} back out.");
				b.Pressed += () => Pour(id, by);
				return b;
			}
			row.AddChild(_less[id] = Step("−", -1));
			_counts[id] = Kit.Wood("0", 26, HorizontalAlignment.Center, wrap: false);
			_counts[id].CustomMinimumSize = new Vector2(34, 0);
			_counts[id].SizeFlagsVertical = SizeFlags.ShrinkCenter;
			row.AddChild(_counts[id]);
			row.AddChild(_more[id] = Step("+", 1));
			AddChild(Kit.At(Kit.Slip(row, 2, 10, Kit.White), 30, 108 + i * 101, 470, 92));
			i++;
		}
		AddChild(Kit.At(Kit.Italic(F($"Each pour is half an ounce, and there’s room for {Game.Count(Drugs.Capacity)}."), 18), 34, 718, 480));
		AddChild(Kit.At(_glass, 512, 116, 270, 520));
		var v = Kit.Column(12);
		v.AddChild(Kit.Wood(T("What it will do"), 26));
		v.AddChild(_does);
		AddChild(Kit.At(Kit.Slip(v, 3, 20, Kit.White), 800, 116, 450, 456));
		_cost.HorizontalAlignment = HorizontalAlignment.Center;
		AddChild(Kit.At(_cost, 800, 590, 450));
		_done = Kit.Lever(g.S.Phase == Phase.Mix ? T("CORK IT, AND OPEN ☞") : T("CORK IT ☞"), 450, 84, () => { if (g.Mix(_r.Id, _pours)) { Sfx.Play("ticket", -4f); done(); } });
		AddChild(Kit.At(_done, 800, 660, 450, 84));
		if (g.S.Phase != Phase.Mix)
		{
			var back = Print.Button(T("LEAVE IT AS IT WAS"), 15);
			back.Pressed += () => main.Show();
			AddChild(Kit.At(back, 540, 700, 214, 40));
		}
		Refresh();
		YearMain.Start(_more["spirit"]);
	}

	private void Pour(string id, int by)
	{
		var n = _pours.GetValueOrDefault(id) + by;
		if (n < 0 || by > 0 && _pours.Values.Sum() >= Drugs.Capacity) return;
		if (n == 0) _pours.Remove(id); else _pours[id] = n;
		Refresh();
	}

	private void Refresh()
	{
		var trial = new Remedy { Id = _r.Id, Name = _r.Name, Price = _r.Price, Pours = new(_pours, StringComparer.Ordinal) };
		var full = _pours.Values.Sum() >= Drugs.Capacity;
		foreach (var d in Drugs.All)
		{
			var n = _pours.GetValueOrDefault(d.Id);
			_counts[d.Id].Text = n.ToString();
			_less[d.Id].Disabled = n == 0;
			_more[d.Id].Disabled = full;
		}
		_glass.Set(trial);
		Kit.Clear(_does);
		var (man, frail, infant) = Game.Does(trial);
		foreach (var (cut, who, says) in new[] { ("wc_longshoreman", T("A grown man"), man), ("wc_widow", T("Somebody frail"), frail), ("wc_mother", T("An infant"), infant) })
		{
			var row = Kit.Row(16);
			var pic = Kit.Picture(cut, 112);
			pic.CustomMinimumSize = new Vector2(70, 112);
			row.AddChild(pic);
			var w = Kit.Column(2);
			w.Alignment = BoxContainer.AlignmentMode.Center;
			w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			w.AddChild(Kit.Wood(who, 19));
			w.AddChild(Kit.Roman(says, 22));
			row.AddChild(w);
			_does.AddChild(row);
		}
		_cost.Text = trial.Made ? F($"It costs {_main.G.CostOf(trial)}c. to fill, and sells for {_r.Price}c.") : T("There is nothing in it.");
		_done.Disabled = !trial.Made;
	}
}
