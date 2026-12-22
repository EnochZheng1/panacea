using Panacea.Slice;

/// <summary>One proprietor's 1886, told: `-- --tell86 KIND SEED`.</summary>
static class Teller
{
    public static void Year(string kind, string seed)
    {
        string? at = null;
        var month = 0;
        var g = Players.Play(kind, seed, x =>
        {
            if (x.Year < 1886) return;
            if (x.Scene is { } s && at != s.Id) { at = s.Id; Console.WriteLine($"  {(s.Door != null ? "[" + s.Door + "] " : "")}{s.Id} {s.Name ?? x.C.CastBy[s.Who].Name}: {x.Fill(s.Text)[..Math.Min(90, x.Fill(s.Text).Length)]}"); }
            if (x.S.Phase == Phase.Paper && x.S.Month != month) { month = x.S.Month; Console.WriteLine($"{x.When}: {x.Paper!.Head}. {x.Paper.Body}\n    also: {string.Join(" / ", x.Paper.Items.Select(i => i.Head))}\n    {string.Join(" ", x.Paper.Till)}\n    {string.Join(", ", x.S.Doors.Values.Where(d => d.Remedy != null).Select(d => $"{d.Id}:{d.Dozens}{d.Remedy![0]}"))} of {x.Capacity}"); }
        }, on: true);
        foreach (var w in g.Where) Console.WriteLine($"* {w.Door.Name}: {w.Text}");
        foreach (var f in g.Fates86) Console.WriteLine($"- {f.Head}: {f.Body}");
        Console.WriteLine($"{g.GoalText}\n{g.Ending}");
    }
}
