using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>A year, when a year has come to be a line of the ledger; the last figure is how many the postmasters sent back.</summary>
public sealed record YearLine(int Year, long Boxes, long Dollars, int Papers, long Back, string Remark);

/// <summary>One of the player's own notices, as the magazine prints it, twenty years on.</summary>
public sealed record Shown(int Year, string Head, string Claim, string Signed, string Became);

/// <summary>What the magazine printed in 1906.</summary>
public sealed class Expose
{
    public string Head { get; set; } = "";
    public string Deck { get; set; } = "";
    public string Opening { get; set; } = "";
    public List<Shown> Notices { get; } = new();
    /// <summary>The dead: those with a name, those with a street, those with a postmark, and a number for the rest.</summary>
    public List<string> Named { get; } = new();
    public List<string> Streets { get; } = new();
    public List<string> Postmarks { get; } = new();
    public long Rest { get; set; }
    public string Closing { get; set; } = "";
}

/// <summary>The last label: how large the law's line is set, and what is said under it.</summary>
public sealed record LastLabel(string Size, string Line);

public sealed partial class Game
{
    public const int June06 = 12 * 21 + 6;
    private static readonly int[] Stops = { 1888, 1890, 1893, 1898, 1901, 1904 };

    public List<YearLine> Ledger { get; } = new();
    public Expose? Exposed { get; private set; }
    public LastLabel? Labelled { get; private set; }
    /// <summary>How it ended: "label", "sell" or "shut".</summary>
    public string? Last { get; private set; }

    private double _size, _grow, _per;
    private long _far;
    /// <summary>How many newspapers the shop was in, when the ledger was begun.</summary>
    private int _papers;

    private bool ToTheYears()
    {
        foreach (var c in C.Cast.Where(c => c.Year == 1888)) S.People[c.Id] = new Person { Id = c.Id, Limit = 9 };
        S.News.Clear();
        _papers = S.Ads.LastOrDefault(a => a.Month >= First87) is { } ad ? new[] { 40, 200, 600, 1100 }[ad.Size] : 0;
        S.Month = 48;
        // the counter, the doors that are left, and whoever goes on writing
        var day = LastSort!.Holes.Max(h => C.AnswerBy[h.Answer].Take) * Grains;
        var sends = LastSort.Holes.Any(h => C.AnswerBy[h.Answer].Sends == "powder");
        _size = 1500 + Served * 700 + Letters * 5.0;
        _grow = 1.05 + (sends ? Math.Min(0.07, Grains * 0.010) : 0) + Math.Min(0.05, Drops.Habit * 0.012) + (S.Flags.Contains("list_sell") ? 0.02 : 0) + (S.Flags.Contains("goal_works") && S.Flags.Contains("goal_done") ? 0.02 : 0);
        _per = (!sends || day < 8 ? 0 : day < 14 ? 0.00012 : day < 24 ? 0.0006 : 0.0014) + Drops.Opiate * 0.0003;
        _worth88 = NameWorth;
        S.Phase = Phase.Years;
        Ahead();
        return true;
    }

    /// <summary>What the country did for trade, or to it, year by year.</summary>
    private static double Trade(int year) => year switch { 1893 => 0.80, 1894 => 0.84, 1895 => 0.97, 1899 or 1900 => 1.04, 1905 => 0.96, _ => 1.0 };

    /// <summary>Fills in the ledger as far as the next year that has something in it to decide.</summary>
    private void Ahead()
    {
        for (var y = Year; y <= 1905; y++)
        {
            _size *= _grow * Trade(y);
            var back = _rng.Round(_size * _per);
            _far += back;
            var boxes = (long)_size;
            Ledger.Add(new YearLine(y, boxes, (long)(_size * 0.23), (int)Math.Min(9200, _papers + 8 + _size / 38 * (S.Flags.Contains("y_barns") ? 1.6 : 1)), back, First("year:" + y)));
            S.Month = (y - 1885) * 12 + 12;
            if (Stops.Contains(y) && C.Scenes.FirstOrDefault(s => s.Year == y && !s.Follow && !S.Seen.Contains(s.Id) && Holds(s.When)) is { } stop) { S.Visiting = stop.Id; return; }
        }
    }

    /// <summary>Turns the leaf: on to the next year that stops for anything, or to 1906.</summary>
    public bool On()
    {
        if (S.Phase == Phase.Years && S.Visiting == null)
        {
            Log("on");
            Reply = null; Taken = null;
            if (Year < 1905) { S.Month += 12; Ahead(); return true; }
            S.Month = June06;
            foreach (var c in C.Cast.Where(c => c.Year == 1906)) S.People[c.Id] = new Person { Id = c.Id, Limit = 9 };
            Exposed = Expose06();
            S.Phase = Phase.Expose;
            return true;
        }
        if (S.Phase == Phase.Expose)
        {
            Log("on");
            S.Phase = Phase.Counter;
            Callers();
            if (S.Queue.Count == 0) S.Phase = Phase.Label;
            return true;
        }
        return false;
    }

    public long FarDead => _far + S.Far.Count;
    public long AllSold => Ledger.Sum(l => l.Boxes) + S.Books.Sum(b => (long)b.Bottles + b.Round + b.Boxes);
    /// <summary>What the name is worth to Philadelphia, in dollars.</summary>
    public long NameWorth => Math.Max(400, (long)(_size * 0.23 * 1.5 / 100) * 100);

    private Expose Expose06()
    {
        var x = new Expose();
        var mine = S.Deaths.Where(d => d.Of == "bottle").ToList();
        x.Named.AddRange(mine.Where(d => d.Person != null).Select(d => d.Name));
        x.Named.AddRange(ToldOf.Select(f => f.Who));
        x.Named.AddRange(mine.Where(d => d.Person == null).Select(d => d.Name));
        // (the ":0" does nothing to the words, but it makes a key of its own of a place and its dead: Chinese wants a measure word there, and not in "The works, $700")
        foreach (var d in S.Doors.Values.Where(d => d.Dead > 0)) x.Streets.Add(F($"{C.DoorBy[d.Id].Street}, {Count(d.Dead):0}"));
        foreach (var g in S.Far.Where(f => f.Who.Length == 0).GroupBy(f => f.Place).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)) x.Postmarks.Add(g.Count() == 1 ? g.Key : F($"{g.Key}, {Count(g.Count()):0}"));
        x.Rest = _far;
        S.Flags.Add(mine.Count + S.Doors.Values.Sum(d => d.Dead) + FarDead > 0 ? "x_dead" : S.Ads.Any(a => a.Lie || a.QuoteLie) ? "x_liar" : "x_plain");
        string Full(string t) => t.Replace("{n}", Count((int)Math.Min(int.MaxValue, mine.Count + S.Doors.Values.Sum(d => d.Dead) + FarDead))).Replace("{Sold}", AllSold.ToString("#,0", Inv)).Replace("{lies}", Count(S.Ads.Count(a => a.Lie || a.QuoteLie)));
        x.Head = Full(First("x:head"));
        x.Deck = Full(First("x:deck"));
        x.Opening = Full(First("x:open"));
        x.Closing = Full(First("x:close"));
        foreach (var y in new[] { 1885, 1886, 1887 })
        {
            // the worst of each year; or, of a year with nothing in it to be ashamed of, the best read
            var ad = S.Ads.Where(a => YearOf(a.Month) == y).OrderByDescending(a => a.Dead * 10 + (a.QuoteLie ? 5 : 0) + (a.Lie ? 4 : 0) + a.Readers * 0.002).FirstOrDefault();
            if (ad == null) continue;
            var tier = ad.Dead > 0 ? "dead" : ad.Lie || ad.QuoteLie ? "lie" : "true";
            var by = ad.Quote == null ? "" : LineText(C.LineBy[ad.Quote]) + (C.LineBy[ad.Quote].Signed is { Length: > 0 } sg ? " —" + sg : "");
            x.Notices.Add(new Shown(y, LineText(C.LineBy[ad.Headline]), LineText(C.LineBy[ad.Claim]), by, Fill(C.Copy[$"x:{y}:{tier}"][0]).Replace("{n}", Count(ad.Dead)).Replace("{N}", Cap(Count(ad.Dead))).Replace("{have}", ad.Dead == 1 ? "has" : "have").Replace("{are}", ad.Dead == 1 ? "is" : "are").Replace("{readers}", Count(ad.Readers)).Replace("{Readers}", Cap(Count(ad.Readers)))));
        }
        return x;
    }

    // ---------- the label ----------

    /// <summary>What the law wants said, a line to each thing that it names, and how much of it there is.</summary>
    public List<string> Law()
    {
        var p = S.Remedies[0];
        var box = Powder!;
        var list = new List<string>();
        // of sixteen half ounces, spirit at about ninety parts in the hundred
        if (p.Has("spirit") || p.Has("laudanum")) list.Add(F($"Alcohol, {Math.Max(1, (p.Pours.GetValueOrDefault("spirit") * 90 + p.Pours.GetValueOrDefault("laudanum") * 48) / 16)} per cent."));
        if (p.Has("laudanum")) list.Add(F($"Opium, {p.Pours["laudanum"] * 19} grains to the bottle."));
        if (p.Has("coca")) list.Add(F($"Cocaine, {p.Pours["coca"]} grain{(p.Pours["coca"] == 1 ? "" : "s")} to the bottle."));
        var with = S.Flags.Contains("y_both");
        if (!S.Flags.Contains("y_drop") && box.Has("white")) list.Add(with ? F($"Acetanilid, {box.White * 12} grains to the bottle.") : F($"In each powder: acetanilid, {box.White} grain{(box.White == 1 ? "" : "s")}."));
        return list;
    }

    /// <summary>What is in it that the law doesn't ask about.</summary>
    public string Rest()
    {
        var names = new Dictionary<string, string> { ["syrup"] = T("sugar"), ["horehound"] = T("horehound"), ["bitter"] = T("bitter root") };
        var l = S.Remedies[0].Pours.Keys.Where(names.ContainsKey).Select(k => names[k]).ToList();
        l.Add(T("water"));
        return l.Count == 1 ? T("Water.") : Cap(F($"{string.Join(T(", "), l.Take(l.Count - 1))} and {l[^1]}."));
    }

    public IEnumerable<FormDef> LabelLines => C.Forms.Where(f => f.Slot == "label" && Holds(f.When));
    public static readonly string[] LabelSizes = { "small", "plain", "large" };

    /// <summary>The last act: writes the label; or sells the name; or puts up the shutters.</summary>
    public bool Finish(string how, string size = "", string line = "")
    {
        if (S.Phase != Phase.Label) return false;
        if (how == "label" ? !LabelSizes.Contains(size) || LabelLines.All(l => l.Id != line) : how is not ("sell" or "shut")) return false;
        Log("finish", how, size, line);
        Last = how;
        S.Flags.Add("end_" + how);
        if (how == "label")
        {
            Labelled = new LastLabel(size, line);
            S.Flags.Add("size_" + size);
            S.Flags.Add(line);
            if (Law().Count == 0) S.Flags.Add("nothing_to_say");
            if (S.Remedies[0].Has("laudanum") || S.Remedies[0].Has("coca")) S.Flags.Add("bad_label");
            if (!S.Flags.Contains("y_drop")) { if (Powder!.Has("white")) S.Flags.Add("tar_label"); else if (LastSort!.White > 0) S.Flags.Add("left_out"); }
        }
        S.Phase = Phase.Reader;
        S.Visiting = C.Scenes.First(s => s.Year == 1907 && Holds(s.When)).Id;
        return true;
    }

    /// <summary>Every flag that the rules themselves set from 1887 on, for the test that no condition waits for one that never comes.</summary>
    public static IEnumerable<string> LaterFlags(Content c) =>
        new[] { "goal2", "goal2_done", "came_back", "blue", "x_dead", "x_liar", "x_plain", "end_label", "end_sell", "end_shut", "nothing_to_say", "bad_label", "tar_label", "left_out" }
            .Concat(new[] { "sell", "keep", "burn", "write" }.SelectMany(w => new[] { "list_" + w, "all_" + w }))
            .Concat(LabelSizes.Select(x => "size_" + x)).Concat(c.Forms.Select(f => f.Id))
            .Concat(c.Letters.SelectMany(l => l.Choices.SelectMany(x => x.Do).Concat(l.Do).Concat(l.Got.Values.SelectMany(x => x))).Where(e => e.StartsWith("flag ", StringComparison.Ordinal)).Select(e => e[5..]));

    /// <summary>What can only be said when it's known how things came out.</summary>
    private string Later(string t)
    {
        if (!t.Contains('{', StringComparison.Ordinal)) return t;
        var far = Back;
        var lent = S.Flags.Contains("lucia_ten") ? 10 : 15;
        return t.Replace("{odds}", far == 0 ? "" : Count((int)Math.Round((double)S.Names / far)))
            .Replace("{half}", "$" + (NameWorth / 2).ToString("#,0", Inv))
            .Replace("{lucia_owes}", Money((int)Math.Round(lent * 100 * Math.Pow(1.04, 20)))).Replace("{Lucia_lent}", Cap(Count(lent)))
            .Replace("{Far}", Cap(Count(far))).Replace("{told}", Count(S.Far.Count - far)).Replace("{havefar}", far == 1 ? "has" : "have").Replace("{theirfar}", far == 1 ? "it" : T("all of them"))
            .Replace("{Names}", S.Names.ToString("#,0", Inv)).Replace("{opened}", Count(S.Opened.Count))
            .Replace("{law}", LabelText()).Replace("{reads}", S.Phase == Phase.Reader ? First("reads06") : "");
    }

    /// <summary>The label, as somebody would read it out.</summary>
    public string LabelText()
    {
        if (Labelled is not { } l) return "";
        var say = Prints(C.Forms.First(f => f.Id == l.Line));
        var names = LabelNames.ToList();
        if (l.Line == "l_names") say += Space + (names.Count > 4 ? F($"{string.Join(T("; "), names.Take(4))}; and all of the others.") : string.Join(T("; "), names).TrimEnd('.', '。') + Dot);
        return string.Join(Space, Law().Append(Rest()).Append(say).Append(T("SHAKE WELL.")));
    }

    /// <summary>A line as it's set on the label, which isn't always how it was asked for.</summary>
    public string Prints(FormDef f) => Fill(f.Prints.Length > 0 ? f.Prints : f.Text);
    /// <summary>Everybody who would go on a label, in the order that the magazine had them.</summary>
    public IEnumerable<string> LabelNames => Exposed!.Named.Concat(Exposed.Streets).Concat(Exposed.Postmarks);

    /// <summary>The last page, and the last line on it.</summary>
    public Item TheEnd() => Split(First("theend"));
    public string LastLine() => First("last");
    /// <summary>What became of somebody, by the copy's own key for them; nothing, if there's nothing to say.</summary>
    public Item Fate(string key) => Split(First(key));
    /// <summary>The last line in the Book: what was done about whoever read it out.</summary>
    public string LastEntry() => C.Copy["book06:" + (S.Flags.Contains("r_sell") ? "sell" : S.Flags.Contains("r_no") ? "no" : "ask")][0];
    public List<Item> Fates06() => C.Copy.Keys.Where(k => k.StartsWith("fate06:", StringComparison.Ordinal)).Select(k => Split(First(k))).Where(f => f.Body.Length > 0).ToList();
}
