using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.UI;

namespace Year1885;

/// <summary>
/// A rehearsal, for whoever is cutting puppets: <c>--puppets wc_kraus,wc_feeney</c> has them walk on, talk, and go through
/// everything they can do, with the name of it over them. Film it with tools/film.sh.
/// </summary>
public partial class PuppetShow : Control
{
	private readonly List<Puppet> _on = new();
	private readonly Label _what = Kit.Wood("", 30, HorizontalAlignment.Center);
	private double _t;
	private int _at = -1;
	private float _next;
	private readonly RandomNumberGenerator _rng = new() { Seed = 7 };

	public PuppetShow(string names)
	{
		AddChild(new Wall { AnchorRight = 1, AnchorBottom = 1 });
		var all = names.Split(',', StringSplitOptions.RemoveEmptyEntries);
		for (var i = 0; i < all.Length; i++)
		{
			var x = 1280f * (i + 0.5f) / all.Length;
			var p = new Puppet(all[i], Math.Min(620, 2200f / Math.Max(3, all.Length)), new Vector2(1500 + i * 60, 740), 1) { Halo = 4 };
			AddChild(p);
			p.Walk(x, 1.9f);
			_on.Add(p);
		}
		AddChild(Kit.At(_what, 0, 20, 1280));
	}

	public override void _Process(double delta)
	{
		_t += delta;
		var moods = Enum.GetValues<Mood>();
		var at = (int)((_t - 2.6) / 1.9);
		if (_t < 2.6) { _what.Text = "WALK"; return; }
		if (at != _at)
		{
			_at = at;
			foreach (var p in _on)
			{
				p.Talking = at is 0 or 1;
				if (at is >= 2 && at - 2 < moods.Length - 1) p.React(moods[at - 1]);
				if (at == moods.Length + 1) p.Hold("wc_bottle_panacea");
				if (at == moods.Length + 2) { p.Hold(null); p.Walk(-200, 2.2f); }
			}
			_what.Text = at < 2 ? "TALK" : at - 2 < moods.Length - 1 ? moods[at - 1].ToString().ToUpperInvariant() : at == moods.Length + 1 ? "HOLD" : "GO";
		}
		if (at is 0 or 1 && _t > _next)
		{
			foreach (var p in _on) p.Say(_rng.RandfRange(0.2f, 1f));
			_next = (float)_t + (_rng.Randf() < 0.15f ? 0.32f : 0.13f);
		}
	}
}
