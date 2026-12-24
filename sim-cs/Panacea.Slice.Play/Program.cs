using Panacea.Slice;

var runs = args.Length > 0 && int.TryParse(args[0], out var n) ? n : 60;
if (args.Contains("--length")) { Panacea.Slice.Play.Length.Report(runs); return; }
if (args.Contains("--strings")) { Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(Panacea.Slice.Play.Keys.All().Select(k => new[] { k.File, k.Where, k.Text }), new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); return; }
if (args.Contains("--1886")) { YearTwo.Report(runs); return; }
if (args.Contains("--tell86")) { Teller.Year(args[^2], args[^1]); return; }
if (args.Contains("--1887")) { YearThree.Report(runs); return; }
if (args.Contains("--tell87")) { YearThree.Tell(args[^2], args[^1]); return; }
var seen = new Dictionary<string, int>();
var picked = new Dictionary<string, int>();
Console.WriteLine($"{"",-9} {"free",5} {"cash",6} {"debt",6} {"dead",5} {"named",6} {"talk",5} {"name",5} {"lies",5} {"callers",8}  endings");
foreach (var kind in Players.Kinds)
{
    var all = new List<Game>();
    double callers = 0;
    for (var i = 0; i < runs; i++)
        all.Add(Players.Play(kind, $"{kind}{i}", g => { if (g.S.Phase == Phase.Counter && g.S.At == 0 && g.S.Asked == 0) callers += g.S.Queue.Count; if (g.Scene is { } s) seen[s.Id] = seen.GetValueOrDefault(s.Id) + 1; }));
    double Avg(Func<Game, double> f) => all.Average(f);
    Console.WriteLine($"{kind,-9} {Avg(g => g.S.Flags.Contains("free") ? 100 : 0),4:0}% {Avg(g => g.S.Cash / 100.0),6:0.0} {Avg(g => g.S.Debt / 100.0),6:0.0} {Avg(g => g.S.Deaths.Count(d => d.Of == "bottle")),5:0.0} {Avg(g => g.S.Deaths.Count(d => d.Person != null)),6:0.0} {Avg(g => g.S.Talk),5:0} {Avg(g => g.S.GoodName),5:0} {Avg(g => g.S.Ads.Count(a => a.Lie)),5:0.0} {callers / runs / 12,8:0.0}  {string.Join(" ", all.GroupBy(g => g.Article!.Kind).Select(x => $"{x.Key}:{x.Count()}"))}");
    if (args.Contains("--months"))
        Console.WriteLine("          " + string.Join(" ", Enumerable.Range(0, 12).Select(m => $"{Avg(g => g.S.Books[m].Bottles):0}b/{Avg(g => g.S.Books[m].Net / 100.0):0}$")));
}
Console.WriteLine("never seen: " + string.Join(", ", Content.Load().Scenes.Where(s => s.Id != "statement" && !seen.ContainsKey(s.Id)).Select(s => s.Id)));
if (args.Contains("--tell")) Tell(Players.Play(args.Last(), "tale"));

static void Tell(Game g) { foreach (var f in g.Article!.Fates) Console.WriteLine($"  {f.Head}: {f.Body}"); foreach (var e in g.Article.Exhibits) Console.WriteLine($"  [{e.Ad.Month}] {e.Ad.Headline}/{e.Ad.Claim}/{e.Ad.Quote}: {e.Became}"); Console.WriteLine($"  {g.Article.Head} / {string.Join("; ", g.Article.Names)} / nameless {g.Article.Nameless}"); }
