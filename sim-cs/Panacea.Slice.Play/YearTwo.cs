using Panacea.Slice;

/// <summary>How 1886 comes out for each kind of proprietor: `-- 40 --1886`.</summary>
static class YearTwo
{
    public static void Report(int runs)
    {
        Console.WriteLine($"{"",-9} {"cash",6} {"putby",6} {"goal",5} {"debt",6} {"dead",5} {"behind",6} {"doors",5} {"cap",4} {"talk",5} {"name",5} {"callers",7} {"looks",5}  editions: counter+round bottles, turned away, net");
        var seen = new HashSet<string>();
        foreach (var kind in Players.Kinds.Append(Players.Reformer))
        {
            var all = new List<Game>();
            double callers = 0;
            for (var i = 0; i < runs; i++) all.Add(Players.Play(kind, $"{kind}{i}", g => { if (g.Year == 1886 && g.S.Phase == Phase.Counter && g.S.At == 0 && g.CanMix) callers += g.S.Queue.Count; if (g.Scene is { } s) seen.Add(s.Id); }, on: true));
            double Avg(Func<Game, double> f) => all.Average(f);
            Console.WriteLine($"{kind,-9} {Avg(g => g.S.Cash / 100.0),6:0} {Avg(g => g.S.PutBy / 100.0),6:0} {Avg(g => g.GoalDone ? 100 : 0),4:0}% {Avg(g => g.S.Debt / 100.0),6:0} {Avg(g => g.S.Deaths.Count(d => d.Month > 12)),5:0.0} {Avg(g => g.S.Doors.Values.Sum(d => d.Dead)),6:0.0} {Avg(g => g.S.Doors.Values.Count(d => d.Editions > 0)),5:0.0} {Avg(g => g.Capacity),4:0} {Avg(g => g.S.Talk),5:0} {Avg(g => g.S.GoodName),5:0} {callers / runs / 6,7:0.0} {Avg(g => g.S.Doors.Values.Sum(d => d.Looks)),5:0.0}  "
                + string.Join(" ", Enumerable.Range(12, 6).Select(m => $"{Avg(g => g.S.Books[m].Bottles):0}+{Avg(g => g.S.Books[m].Round):0}-{Avg(g => g.S.Books[m].Turned):0}/{Avg(g => g.S.Books[m].Net / 100.0):0}$")));
        }
        Console.WriteLine("never seen: " + string.Join(", ", Content.Load().Scenes.Where(s => s.Year == 1886 && !seen.Contains(s.Id)).Select(s => s.Id)));
    }
}
