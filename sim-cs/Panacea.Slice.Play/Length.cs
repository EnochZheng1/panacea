using Panacea.Slice;

namespace Panacea.Slice.Play;

/// <summary>About how long the game takes: the words that a player is shown, at a reader's pace, and the presses, at a few seconds each.</summary>
static class Length
{
    private const double WordsAMinute = 230, SecondsAPress = 3.5;

    public static void Report(int runs)
    {
        Console.WriteLine($"{"",-9} {"1885",16} {"1886",16} {"1887",16} {"to 1906",16}   all");
        foreach (var kind in new[] { "honest", "kind", "mild", "greedy", "ruthless", "random" })
        {
            var words = new double[4]; var presses = new double[4];
            for (var i = 0; i < runs; i++)
            {
                string? scene = null, reply = null, letter = null; Edition? paper = null; var phase = Phase.Mix; var month = 0; var acts = 0;
                Players.Play(kind, $"len{kind}{i}", g =>
                {
                    var y = g.Year switch { 1885 => 0, 1886 => 1, 1887 => 2, _ => 3 };
                    void W(params string?[] t) { foreach (var x in t) if (!string.IsNullOrEmpty(x)) words[y] += x.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length; }
                    if (g.Scene is { } s && s.Id != scene) { W(s.Stage, g.Fill(s.Text)); foreach (var o in g.Options()) W(o.Label, o.Note); }
                    scene = g.Scene?.Id;
                    if (g.Reply != reply) W(g.Reply);
                    reply = g.Reply;
                    if (g.Letter?.Id != letter && g.Letter is { } l) { W(l.Text, l.Outside); foreach (var c in l.Choices) W(c.Label, c.Note); }
                    letter = g.Letter?.Id;
                    if (g.Paper != paper && g.Paper is { } p) { W(p.Head, p.Deck, p.Body, p.City, p.Feeney); foreach (var it in p.Items) W(it.Head, it.Body); W(p.Dead.ToArray()); W(p.Till.ToArray()); }
                    paper = g.Paper;
                    // a month's own reading: the shelf, the map, the case of type, the sack
                    if (g.S.Phase != phase || g.S.Month != month) W(string.Join(' ', Enumerable.Repeat("x", g.S.Phase switch { Phase.Counter => 40, Phase.Round => 130, Phase.Desk => 90, Phase.Post => 160, Phase.Reckoning => 500, Phase.Closed => 450, Phase.Expose => 220, Phase.Label => 120, Phase.Years => 15, _ => 20 })));
                    (phase, month) = (g.S.Phase, g.S.Month);
                    presses[y] += g.Actions - acts; acts = g.Actions;
                }, to: 1906);
            }
            // a press in the rules is about two on the screen: what's looked at, and what's done
            double Min(int y) => (words[y] / WordsAMinute + presses[y] * 2 * SecondsAPress / 60) / runs;
            Console.WriteLine($"{kind,-9} " + string.Join(" ", Enumerable.Range(0, 4).Select(y => $"{words[y] / runs,6:0}w {Min(y),5:0}min")) + $"   {words.Sum() / runs:0}w {Enumerable.Range(0, 4).Sum(Min) / 60:0.0} hours");
        }
    }
}
