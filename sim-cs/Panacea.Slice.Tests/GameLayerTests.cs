using System.Collections.Concurrent;
using Panacea.Slice;
using Xunit;

/// <summary>
/// What the player is told: that every choice does what it says it will, that every figure is accounted for, that the
/// suggestions are worth having, and that a game saved by the first beta is still the game that it was.
/// </summary>
public class GameLayerTests
{
    private static readonly Content C = Content.Load();
    private static readonly string[] Everyone = [.. Players.Kinds, Players.Fickle, Players.Reformer];
    private static IEnumerable<(string Kind, int Seed)> Games(int seeds, params string[] kinds) => (kinds.Length > 0 ? kinds : Everyone).SelectMany(k => Enumerable.Range(0, seeds).Select(i => (k, i)));
    private static void Each(int seeds, Action<string, int> play, params string[] kinds) => Parallel.ForEach(Games(seeds, kinds), new ParallelOptions { MaxDegreeOfParallelism = 3 }, x => play(x.Kind, x.Seed));
    private static void None(ConcurrentBag<string> wrong, int of) => Assert.True(wrong.IsEmpty, $"{wrong.Count} of {of}:\n" + string.Join("\n", wrong.Take(20)));

    [Fact]
    public void EveryChoiceDoesWhatItSaysItWill()
    {
        var wrong = new ConcurrentBag<string>();
        var n = 0;
        Each(3, (kind, i) => Players.Play(kind, $"f{i}", g =>
        {
            if (g.Scene is not { } s) return;
            var save = g.Save();
            foreach (var o in g.Options().Where(o => o.Shut == null))
            {
                Interlocked.Increment(ref n);
                var p1 = g.Foresee(o.Id);
                var told = p1.All;
                foreach (var c in g.Chips(told)) if (c.Text.Contains('{') || !Chip.Icons.Contains(c.Icon)) wrong.Add($"{s.Id}/{o.Id}: the ticket {c.Icon} {c.Text}");
                var card = g.Chips(p1.Does);
                // (the last cards of all have nothing on them, if they change nothing)
                if (card.Count == 0 && g.Year < 1906) wrong.Add($"{s.Id}/{o.Id} says nothing");
                // nothing's said twice, and "nothing changes" is never said of something that does
                foreach (var twice in card.Concat(o.Ask ? [] : g.Chips(told)).GroupBy(c => (c.Icon, c.Text, c.Of!.Kind)).Where(x => x.Count() > (o.Ask ? 1 : 2))) wrong.Add($"{s.Id}/{o.Id} says twice: {twice.Key.Text}");
                if (p1.Does.Any(e => e.Kind == Stat.Nothing) && (p1.Does.Count > 1 || p1.Enters.Count > 0)) wrong.Add($"{s.Id}/{o.Id} says that nothing changes, and it does");
                if (!o.Ask && !p1.Does.SequenceEqual(told)) wrong.Add($"{s.Id}/{o.Id}: the card isn't all of it");
                // what comes later, or at the month's end, isn't counted here
                double Told(Stat stat, string who = "") => told.Where(e => e.Kind == stat && (who == "" || e.Who == who) && e.Why is not ("verdict" or "each" or "rent" or "lost" or "owns")).Sum(e => e.Amount);
                var then = Game.Load(save)!;
                var (cash, debt, rent, talk, name) = (then.S.Cash, then.S.Debt, then.S.Rent, then.S.Talk, then.S.GoodName);
                var people = then.S.People.ToDictionary(p => p.Key, p => (p.Value.Trust, p.Value.Harm, p.Value.Habit));
                var (lines, news, flags, words) = (then.S.Lines.Count, then.S.News.Count, then.S.Flags.ToHashSet(), then.S.Words.Count);
                Assert.True(then.Choose(o.Id));
                // a line to print, a thing for the paper, and whatever will be remembered
                void Says(Stat stat, bool said, bool was) { if (said != was) wrong.Add($"{kind} {s.Id}/{o.Id} {stat}: said {said}, was {was}"); }
                Says(Stat.Line, told.Any(e => e.Kind == Stat.Line), then.S.Lines.Count > lines);
                Says(Stat.News, told.Any(e => e.Kind == Stat.News), then.S.News.Count > news);
                Says(Stat.Later, told.Any(e => e.Kind == Stat.Later), then.S.Flags.Any(f => !flags.Contains(f) && g.Remembered.Contains(f)));
                void Is(string what, double said, double was) { if (Math.Abs(said - was) > 1e-6) wrong.Add($"{kind} {s.Id}/{o.Id} {what}: said {said}, was {was}"); }
                Is("till", Told(Stat.Till), then.S.Cash - cash);
                Is("debt", Told(Stat.Debt), then.S.Debt - debt);
                Is("costs", Told(Stat.Costs), then.S.Rent - rent);
                Is("talk", Told(Stat.Talk), then.S.Talk - talk);
                Is("name", Told(Stat.Name), then.S.GoodName - name);
                foreach (var (id, p) in people)
                {
                    Is("trust of " + id, Told(Stat.Trust, id), then.P(id).Trust - p.Trust);
                    // a bottle does what it does by the month's end
                    if (o.Remedy != null) continue;
                    Is("harm of " + id, Told(Stat.Body, id), then.P(id).Harm - p.Harm);
                    Is("habit of " + id, Told(Stat.Habit, id), then.P(id).Habit - p.Habit);
                }
            }
        }, to: 1906));
        Assert.True(n > 5000, $"{n}");
        None(wrong, n);
    }

    [Fact]
    public void WhatEverythingElseSaysIsSoAsWell()
    {
        var wrong = new ConcurrentBag<string>();
        var n = 0;
        Each(4, (kind, i) => { var tried = new Dictionary<string, int>(); Players.Play(kind, $"e{i}", g =>
        {
            if (g.S.Phase is not (Phase.Round or Phase.Post) || g.Scene != null) return;
            var save = "";
            void Try(string what, List<Effect> told, Func<Game, bool> act)
            {
                // (twice in a year is enough)
                var times = tried[what] = tried.GetValueOrDefault(what) + 1;
                if (times > 2) return;
                if (save.Length == 0) save = g.Save();
                Interlocked.Increment(ref n);
                foreach (var c in g.Chips(told)) if (c.Text.Contains('{') || c.Text.Length == 0 || !Chip.Icons.Contains(c.Icon)) wrong.Add($"{what}: the ticket {c.Icon} {c.Text}");
                double Told(Stat stat) => told.Where(e => e.Kind == stat && e.Why is not ("month" or "late" or "each" or "word" or "over" or "takes")).Sum(e => e.Amount);
                var then = Game.Load(save)!;
                Assert.True(act(then), what);
                void Is(string which, double said, double was) { if (Math.Abs(said - was) > 1e-6) wrong.Add($"{kind} {what} {which}: said {said}, was {was}"); }
                Is("till", Told(Stat.Till), then.S.Cash - g.S.Cash);
                Is("debt", Told(Stat.Debt), then.S.Debt - g.S.Debt);
                Is("goal", Told(Stat.Goal), then.S.PutBy - g.S.PutBy);
                Is("name", Told(Stat.Name), then.S.GoodName - g.S.GoodName);
                Is("still", Told(Stat.Still), then.Capacity - g.Capacity);
                Is("lamp", told.Any(e => e.Kind == Stat.Lamp && e.Why == "each") ? 0 : Told(Stat.Lamp), what == "buy lamp" ? 0 : then.S.Lamp - g.S.Lamp);
            }
            foreach (var b in g.Buys.Where(b => b.Cost <= g.S.Cash)) Try("buy " + b.Id, g.ForecastBuy(b.Id), x => x.Buy(b.Id));
            if (g.Goal != null && !g.GoalDone && g.S.Debt == 0 && g.S.Cash > 0) Try("put by", g.ForecastPut(g.S.Cash), x => x.PutBy(g.S.Cash));
            if (g.S.Debt > 0 && g.S.Cash > 0) Try("settle", g.ForecastSettle(Math.Min(g.S.Cash, g.S.Debt)), x => x.Settle(Math.Min(g.S.Cash, g.S.Debt)));
            if (g.Letter != null) foreach (var a in g.Answers().Where(_ => g.CanWrite)) Try("letter " + g.Letter.Id + "/" + a.Id, g.ForecastLetter(a.Id), x => x.AnswerLetter(a.Id));
            foreach (var d in g.Doors.Where(d => !g.D(d.Id).Shut)) foreach (var r in g.S.Remedies.Where(r => r.Made && !r.Powder && g.Refusal(d.Id, r.Id) == null))
            {
                Try($"send {r.Id} to {d.Id}", g.ForecastSend(d.Id, r.Id), x => x.Send(d.Id, r.Id));
                if (g.ForecastSend(d.Id, r.Id).First(e => e.Kind == Stat.Till).Amount != g.Worth(d.Id, r.Id)) wrong.Add($"{d.Id} is worth something else");
            }
        }, to: 1887); });
        Assert.True(n > 1000, $"{n}");
        None(wrong, n);
    }

    [Fact]
    public void EveryFigureIsAccountedFor()
    {
        var wrong = new ConcurrentBag<string>();
        var n = 0;
        Each(4, (kind, i) =>
        {
            var at = 0;
            var sum = new Dictionary<(Stat, string), double>();
            Players.Play(kind, $"log{i}", g =>
            {
                Interlocked.Increment(ref n);
                for (; at < g.S.Changes.Count; at++) { var c = g.S.Changes[at]; if (c.Why.Length == 0 || c.Why.Contains('{')) wrong.Add($"no reason: {c}"); sum[(c.Stat, c.Who)] = sum.GetValueOrDefault((c.Stat, c.Who)) + c.Amount; }
                void Is(Stat stat, string who, double was, double start) { if (Math.Abs(start + sum.GetValueOrDefault((stat, who)) - was) > 1e-6) wrong.Add($"{kind}{i} {g.S.Month} {g.S.Phase} {stat} {who}: {was}, and the log comes to {start + sum.GetValueOrDefault((stat, who))}"); }
                Is(Stat.Till, "", g.S.Cash, Game.StartCash);
                Is(Stat.Debt, "", g.S.Debt, Game.StartDebt);
                Is(Stat.Costs, "", g.S.Rent, Game.Rent);
                Is(Stat.Talk, "", g.S.Talk, 0);
                Is(Stat.Name, "", g.S.GoodName, 0);
                foreach (var p in g.S.People.Values) { Is(Stat.Trust, p.Id, p.Trust, 3); Is(Stat.Body, p.Id, p.Harm, 0); Is(Stat.Habit, p.Id, p.Habit, 0); }
                foreach (var (id, pool) in g.S.Pool) Is(Stat.Regulars, id, pool, 0);
            }, to: 1906);
        });
        None(wrong, n);
    }

    [Fact]
    public void ABottleDoesToSomebodyWhatItSaidOnTheCard()
    {
        var wrong = new ConcurrentBag<string>();
        int n = 0, may = 0, mayDied = 0;
        Each(20, (kind, i) =>
        {
            var said = new Dictionary<string, (Effect Will, string Remedy)>();
            var was = Phase.Mix;
            Dictionary<string, Effect>? open = null;
            var sales = 0;
            Players.Play(kind, $"p{i}", g =>
            {
                if (g.S.Sales.Count > sales) { sales = g.S.Sales.Count; var s = g.S.Sales[^1]; if (s.Person != "stranger") said[s.Person] = (open![s.Remedy], s.Remedy); }
                open = g.Scene == null ? null : g.Options().Where(o => o.Remedy != null).Select(o => (o.Remedy, Will: g.Forecast(o.Id).FirstOrDefault(e => e.Kind == Stat.Body) ?? new Effect(Stat.Body, "", 0, Sure.Certain, "same"))).ToDictionary(x => x.Remedy!, x => x.Will);
                if (g.S.Phase == Phase.Paper && was != Phase.Paper)
                {
                    foreach (var (who, (will, _)) in said)
                    {
                        Interlocked.Increment(ref n);
                        var p = g.P(who);
                        // (it can still be helped, in July, by boiling the milk)
                        if (will.Why == "will" && p.Alive && !(who == "thomas" && g.S.Month == 7 && g.S.Flags.Contains("boiled"))) wrong.Add($"{kind}{i} {g.S.Month} {who} was to die, and didn't");
                        if (will.Why is not ("will" or "may") && !p.Alive) wrong.Add($"{kind}{i} {g.S.Month} {who} died, and it said {will.Why}");
                        if (will.Why == "may") { Interlocked.Increment(ref may); if (!p.Alive) Interlocked.Increment(ref mayDied); }
                        var moved = g.S.Changes.Where(c => c.Month == g.S.Month && c.Stat == Stat.Body && c.Who == who && c.Why != "Somebody sat with them").Sum(c => c.Amount);
                        if (p.Alive && Math.Abs(moved - will.Amount) > 1e-6 && !g.S.Changes.Any(c => c.Month == g.S.Month && c.Stat == Stat.Body && c.Who == who && c.Why.Contains(':'))) wrong.Add($"{kind}{i} {g.S.Month} {who}: said {will.Amount}, was {moved}");
                    }
                    said.Clear();
                }
                was = g.S.Phase;
            }, to: 1886);
        });
        Assert.True(n > 2000, $"{n}");
        None(wrong, n);
        Assert.True(may == 0 || mayDied > 0 && mayDied < may, $"may die: {mayDied} of {may}");
    }

    [Fact]
    public void AsManyDieAsTheOddsSaid()
    {
        foreach (var kind in new[] { "mild", "greedy", "ruthless" })
        {
            double said = 0;
            var died = 0;
            var gate = new object();
            Each(25, (k, i) =>
            {
                double mine = 0;
                var deaths = 0;
                (double Without, Game? Desk) at = (0, null);
                Players.Play(k, $"p{i}", g =>
                {
                    if (g.Year > 1885) return;
                    if (g.S.Phase == Phase.Desk) at = (0, Game.Load(g.Save()));
                    if (g.S.Phase == Phase.Paper && at.Desk is { } desk)
                    {
                        var a = g.S.Ads.LastOrDefault(x => x.Month == g.S.Month);
                        mine += desk.Expected(a == null ? null : new Copy(a.Remedy, a.Headline, a.Claim, a.Quote, a.Size));
                        deaths += g.S.Deaths.Count(d => d.Month == g.S.Month && d.Person == null && d.Of == "bottle");
                        at = (0, null);
                    }
                });
                lock (gate) { said += mine; died += deaths; }
            }, kind);
            Assert.True(Math.Abs(said - died) < died * 0.25, $"{kind}: {said:0} foretold, and {died} died");
        }
    }

    [Fact]
    public void ThereIsAlwaysSomethingSensibleToDo()
    {
        var wrong = new ConcurrentBag<string>();
        var n = 0;
        var seen = new ConcurrentDictionary<string, int>();
        var met = new ConcurrentDictionary<string, int>();
        Each(12, (kind, i) =>
        {
            var month = 0;
            var last = new List<List<string>>();
            string? tomorrow = null;
            IReadOnlyList<Hint> up = [];
            Players.Play(kind, $"h{i}", g =>
            {
                if (g.S.Phase == Phase.Paper) { tomorrow = g.SlipNow()!.Advice?.Say; foreach (var h in up.Where(h => h.Met)) met.AddOrUpdate(h.Id, 1, (_, x) => x + 1); up = []; }
                // and the line that goes on the screen that's up
                if (g.S.Phase is Phase.Round or Phase.Post or Phase.Desk && g.Scene == null && g.Letter == null && g.HintHere() is { } here)
                {
                    seen.AddOrUpdate(here.Id, 1, (_, x) => x + 1);
                    if (!here.On.Contains(g.S.Phase) || here.Met || here.Say.Contains('{') || here.Say.Contains("$0")) wrong.Add($"{g.S.Phase}: {here.Id} {here.Say}");
                    if (here.Id is "still" or "glass" && g.Buys.All(b => b.Cost > g.S.Cash)) wrong.Add($"{here.Id}: there isn't the money for it");
                }
                if (g.S.Phase != Phase.Counter || g.S.At > 0 || g.S.Month == month || g.Year > 1887) return;
                month = g.S.Month;
                Interlocked.Increment(ref n);
                up = g.ThisMonth;
                if (up.Count is < 1 or > 3) wrong.Add($"{kind}{i} {month}: {up.Count} of them");
                foreach (var h in up)
                {
                    seen.AddOrUpdate(h.Id, 1, (_, x) => x + 1);
                    if (h.Say.Contains('{') || h.Why.Length == 0 || h.Say.Contains("$0")) wrong.Add($"{h.Id}: {h.Say} {h.Why}");
                    if (h.Rank < 95 && h.Id != "steady" && last.TakeLast(2).Count(l => l.Contains(h.Id)) == 2) wrong.Add($"{kind}{i} {month}: {h.Id}, three times running");
                    if (h.Met) wrong.Add($"{kind}{i} {month}: {h.Id} had been done already");
                }
                // it's what the slip said that it would be, the night before
                if (tomorrow != null && tomorrow != up[0].Say) wrong.Add($"{kind}{i} {month}: said {tomorrow}; it was {up[0].Say}");
                tomorrow = null;
                last.Add(up.Select(h => h.Id).ToList());
                // nothing that it says to do is a thing that the game would refuse
                if (g.BestDoor() is { } b && (g.Refusal(b.Door.Id, b.Bottle.Id) != null || b.Bottle.Narcotic)) wrong.Add($"{b.Bottle.Id} to {b.Door.Id}");
            }, to: 1887);
        });
        None(wrong, n);
        foreach (var id in new[] { "ailing", "last", "dead", "poor", "first", "talk", "syrup", "bitters", "printed", "leave", "words", "ask", "stale", "ease", "bigger", "season", "steady", "what", "behind", "doors86", "door", "mix", "rest", "weigh", "stairs", "blue", "sack", "back", "strong", "notice87", "hole", "putby87", "putby", "still", "owed", "look", "glass", "read", "lamp", "early" })
            Assert.True(seen.ContainsKey(id), $"nobody was ever told: {id}");
        foreach (var id in new[] { "first", "ask", "words", "season", "syrup", "what", "sack" }) Assert.True(met.ContainsKey(id), $"nobody ever did it: {id}");
    }

    [Theory]
    [InlineData(1885)]
    [InlineData(1886)]
    [InlineData(1887)]
    [InlineData(1906)]
    public void TheListPullsTwoWays(int year)
    {
        var done = new ConcurrentDictionary<string, ConcurrentBag<bool>>();
        var most = 0;
        Each(12, (kind, i) =>
        {
            var six = Players.Play(kind, $"p{i}", to: year).Ambitions(year);
            Assert.Equal(6, six.Count);
            Assert.Equal(new[] { 2, 2, 2 }, six.GroupBy(a => a.Group).Select(x => x.Count()));
            foreach (var a in six) { Assert.True(a.Done != a.Lost, $"{a.Id} is neither one thing nor the other on the last day"); done.GetOrAdd(kind + ":" + a.Id, _ => new()).Add(a.Done); }
            InterlockedMax(ref most, six.Count(a => a.Done));
        });
        foreach (var id in done.Keys.Select(k => k[(k.IndexOf(':') + 1)..]).Distinct())
        {
            var by = done.Where(k => k.Key.EndsWith(":" + id, StringComparison.Ordinal)).Select(k => k.Value.Average(b => b ? 1.0 : 0)).ToList();
            Assert.True(by.Max() > 0, $"{id}: nobody ever does it");
            Assert.True(by.Min() < 0.7, $"{id}: everybody does it");
        }
        Assert.True(most < 6, "somebody had all of it");
    }
    private static void InterlockedMax(ref int to, int n) { int was; while (n > (was = to) && Interlocked.CompareExchange(ref to, n, was) != was) { } }

    [Fact]
    public void WhatIsTickedStaysTickedAndTheShapeOfItIsWhatTheYearsWere()
    {
        Each(2, (kind, i) =>
        {
            var years = new Dictionary<int, List<bool>>();
            var ticks = new HashSet<string>();
            var g = Players.Play(kind, $"shape{i}", x =>
            {
                if (x.S.Phase == Phase.Closed && x.Year < 1888) years[x.Year] = x.Ambitions().Select(a => a.Done).ToList();
                if (x.S.Phase is Phase.Reckoning or Phase.Closed) return;
                foreach (var a in x.Ambitions().Where(a => !a.AtEnd)) if (a.Done) ticks.Add(a.Id); else Assert.False(ticks.Contains(a.Id), $"{a.Id} came off again");
            }, to: 1906);
            foreach (var (y, was) in years) Assert.Equal(was, g.Ambitions(y).Select(a => a.Done));
            var shape = g.ShapeOfIt();
            Assert.Equal(4, shape.Rows.Count);
            Assert.All(shape.Rows, r => Assert.True(r.Trade.Length == 2 && r.Plain.Length == 2 && r.People.Length == 2 && r.Stamp.Length > 0 && r.Goal.Length > 0));
            Assert.NotEqual("", shape.Line);
            Assert.Equal(!g.S.Flags.Contains("lost"), shape.Rows[0].Paid);
            foreach (var y in new[] { 1885, 1886, 1887, 1888 }) Assert.DoesNotContain("{", g.TallyOf(y).Title + g.TallyOf(y).Line);
            // the same ticks, in the same months, when it's played over
            Assert.Equal(g.Ticked.OrderBy(t => t.Key, StringComparer.Ordinal), Game.Load(g.Save())!.Ticked.OrderBy(t => t.Key, StringComparer.Ordinal));
        });
    }

    [Fact]
    public void TheGoalSaysHowItIsGoing()
    {
        // from the middle of the year on, whoever's told that they're on course mostly gets there, and whoever's told that they're behind mostly doesn't
        int good = 0, goodPaid = 0, bad = 0, badPaid = 0;
        Each(20, (kind, i) =>
        {
            Pace? said = null;
            var g = Players.Play(kind, $"p{i}", x => { var b = x.Big(); Assert.InRange(b.Black + b.Lined, 0, 1.0001); Assert.InRange(b.MarkAt, 0, 1); if (x.S.Month == 10 && x.S.Phase == Phase.Counter && x.S.At == 0) said = b.Pace; });
            var paid = g.Reached(1885);
            if (said is Pace.Good or Pace.Done) { Interlocked.Increment(ref good); if (paid) Interlocked.Increment(ref goodPaid); }
            // (the ward may find it, for somebody that it thinks well of: that isn't the shop's doing)
            if (said is Pace.Behind && !g.S.Flags.Contains("ward_paid")) { Interlocked.Increment(ref bad); if (paid) Interlocked.Increment(ref badPaid); }
            Assert.Equal(paid ? Pace.Done : Pace.Lost, g.Big().Pace);
            Assert.NotEqual("", g.Big().Stamp);
        });
        Assert.True(good > 20 && goodPaid > good * 0.7, $"on course: {goodPaid} of {good} paid");
        Assert.True(bad > 20 && badPaid < bad * 0.2, $"behind: {badPaid} of {bad} paid");
    }

    [Fact]
    public void ThePlainSumIsSaidAndNothingIsEverBelowNothing()
    {
        var g = new Game("sum", "Merriweather");
        Assert.Equal("Pay Mr. Tuttle $150: $125 to find", g.Big().Short);
        Assert.Equal((12500, Pace.None), (g.Big().ToFind, g.Big().Pace));
        Assert.Contains("$125 to find, and eleven months’ takings to find it in: $11.37 a month.", g.Big().Note);
        Each(6, (kind, i) => Players.Play(kind, $"sum{i}", x =>
        {
            var b = x.Big();
            // (the first two books are too soon to tell by)
            if (x.Year == 1885 && x.S.Books.Count < Game.TellingFrom) Assert.Equal(Pace.None, b.Pace);
            foreach (var said in new[] { b.Short, b.Line, b.Note, x.S.Phase == Phase.Paper ? x.SlipNow()!.GoalLine : "" }.Concat(x.ThisMonth.Select(h => h.Say + h.Why))) Assert.DoesNotContain("−", said);
            if (x.S.Phase == Phase.Paper) Assert.NotEqual("", x.SlipNow()!.GoalLine);
        }, to: 1887));
    }

    /// <summary>The word goes by the mark, the mark only goes forward and is always there, whatever's extra is IF YOU CAN; and what's won stays won.</summary>
    [Fact]
    public void TheBarNeverContradictsItself()
    {
        int marks = 0, extra = 0, won = 0;
        Each(6, (kind, i) =>
        {
            var last = new Dictionary<string, double>();
            var count = 0;
            Players.Play(kind, $"bar{i}", g =>
            {
                if (g.Year > 1905 || g.AimDue || g.Goal == null && g.Year is 1886 or 1887) return;
                var at = $"{kind}{i} {g.S.Month} {g.S.Phase}";
                foreach (var b in g.Bars())
                {
                    Assert.True(b.Kind is not ("over" or "wish") || b.Pace == Pace.Can && b.Word == "IF YOU CAN", $"{at}: {b.Short} {b.Word}");
                    if (b.Pace == Pace.Can) Interlocked.Increment(ref extra);
                    if (b.Pace is Pace.Done or Pace.Lost || b.Cost == 0) continue;
                    var key = $"{g.Year} {b.Kind} {b.Cost}";
                    Assert.True(b.MarkAt > 0 && b.MarkAt >= last.GetValueOrDefault(key) - 1e-9, $"{at}: {b.Short}, the mark at {b.MarkAt} from {last.GetValueOrDefault(key)}");
                    last[key] = b.MarkAt;
                    Interlocked.Increment(ref marks);
                    // on Christmas Eve it's only whether it's there
                    if (g.S.Month == 12) continue;
                    var past = b.Black + b.Lined - b.MarkAt;
                    if (b.Pace == Pace.Good) Assert.True(past >= -Game.ShortOf - 0.001, $"{at}: {b.Short}, {b.Word}, and {past}");
                    if (b.Pace is Pace.Close or Pace.Behind) Assert.True(past < 0, $"{at}: {b.Short}, {b.Word}, and {past}");
                }
                // nobody who's behind is told to go on as he is, and nothing's said that isn't so any more
                if (g.Year < 1888)
                {
                    var big = g.Big();
                    foreach (var h in g.ThisMonth.Where(h => !h.Met))
                    {
                        if (big.Pace is Pace.Close or Pace.Behind && big.ToFind > 0) Assert.DoesNotContain("Go on as you are", h.Say);
                        var fresh = g.Hints().First(x => x.Id == h.Id);
                        Assert.Equal((fresh.Say, fresh.Why), (h.Say, h.Why));
                    }
                    // what's on the strip is what's done, and what holds; and it's what's ticked when the year's out, if nothing happens to it
                    var six = g.Ambitions();
                    Assert.StartsWith($"{six.Count(a => a.Done || a.Holds)} of", g.StripNow().Cells.First(c => c.Id == "list").Figure);
                    if (g.S.Month == 1 && g.S.Phase == Phase.Counter && g.S.At == 0) Assert.Equal(3, six.Count(a => a.Holds));
                    if (g.S.Month is 12 or 24 or 36 && g.S.Phase == Phase.Paper) count = six.Count(a => a.Done || a.Holds);
                    if (g.S.Phase == Phase.Closed && count > 0) { Assert.InRange(six.Count(a => a.Done), count - 1, count + 2); count = 0; }
                }
                if (g.Year != 1885 || !g.S.Flags.Contains("free") || g.S.Phase is Phase.Reckoning or Phase.Closed) return;
                Assert.True(g.Big().Stamp.Length > 0 && g.Bars().All(b => b.Pace == Pace.Done), $"{at}: {g.Big().Short}");
                Assert.False(g.StripNow().Cells.First(c => c.Id == "till").Turned);
                if (g.S.Phase == Phase.Paper) Assert.True(g.SlipNow()!.Now.Stamp.Length > 0);
                Interlocked.Increment(ref won);
            }, to: 1906);
        });
        Assert.True(marks > 5000 && extra > 500 && won > 100, $"{marks} {extra} {won}");
    }

    [Fact]
    public void TheMorningThatHeComesSaysWhatsTrue()
    {
        int there = 0, ward = 0, not = 0;
        Each(16, (kind, i) => Players.Play(kind, $"eve{i}", g =>
        {
            if (g.S.Month != 12 || g.S.Phase != Phase.Counter || g.S.At != 0 || g.S.Debt <= 0 || g.S.Flags.Contains("free")) return;
            var h = g.ThisMonth[0];
            var find = g.S.Debt - g.S.Cash;
            Assert.True(h.Id == "eve" && h.Say.Contains(Game.Cents(g.S.Cash)) && h.Say.Contains(Game.Cents(g.S.Debt)), h.Say);
            Assert.DoesNotContain(g.ThisMonth, x => x.Id == "steady");
            if (find <= 0) Interlocked.Increment(ref there);
            else if (g.S.Flags.Contains("buying")) return;
            else if (g.S.GoodName >= Game.WardAt && find <= Game.WardGives) { Assert.Contains("Yours does", h.Why); Interlocked.Increment(ref ward); }
            else { Assert.DoesNotContain("Yours does", h.Why); Interlocked.Increment(ref not); }
        }));
        Assert.True(there > 10 && ward > 3 && not > 10, $"{there} {ward} {not}");
    }

    /// <summary>The best thing that isn't so brings about a third more than the best thing that is, in every month, whoever's been printing.</summary>
    [Fact]
    public void ALieIsWorthAThirdMoreAllYear()
    {
        var by = new ConcurrentDictionary<int, ConcurrentBag<double>>();
        Each(12, (kind, i) =>
        {
            var month = 0;
            Players.Play(kind, $"third{i}", g =>
            {
                if (g.S.Phase != Phase.Desk || g.S.Month == month) return;
                month = g.S.Month;
                double so = 0, not = 0;
                foreach (var r in g.S.Remedies.Where(r => r.Made)) foreach (var h in g.Lines("headline")) foreach (var k in g.Lines("claim")) foreach (var q in g.Lines("quote").Select(q => (string?)q.Id).Append(null))
                {
                    var w = g.Weigh(new Copy(r.Id, h.Id, k.Id, q, 1));
                    var n = w.Belief * g.Season(w.Audience);
                    if (w.Lie || w.QuoteLie) not = Math.Max(not, n); else so = Math.Max(so, n);
                }
                by.GetOrAdd(month, _ => []).Add(not / so);
            });
        }, "kind", "honest");
        Assert.Equal(12, by.Count);
        foreach (var (m, all) in by.OrderBy(x => x.Key)) Assert.True(all.Average() is > 1.15 and < 1.5, $"{m}: {all.Average()}");
        Assert.InRange(by.Values.Average(x => x.Average()), 1.25, 1.4);
    }

    /// <summary>A little opium isn't free: whoever has a name, and has it two months running, is heavy-eyed, and it's remarked on.</summary>
    [Fact]
    public void ALittleOfItEveryMonthIsSeen()
    {
        int second = 0, talked = 0;
        Each(16, (kind, i) => Players.Play(kind, $"little{i}", g =>
        {
            if (g.Year > 1885) return;
            if (g.Scene is { } s && s.Who != "stranger" && g.S.Phase == Phase.Counter)
                foreach (var o in g.Options().Where(o => o.Remedy != null && g.Remedy(o.Remedy)!.Opiate >= 1))
                {
                    var p = g.S.People[g.BodyOf(s.Who)];
                    if (p is { Harm: 0, Strong: >= 1 }) { Assert.True(g.Forecast(o.Id).First(e => e.Kind == Stat.Body && e.Who == p.Id).Amount >= 1, $"{kind}{i} {s.Id}"); Interlocked.Increment(ref second); }
                }
            if (g.S.Phase == Phase.Paper && g.S.Changes.Where(c => c.Month == g.S.Month && c.Stat == Stat.Talk && c.Why.StartsWith("They’ve seen", StringComparison.Ordinal)).ToList() is { Count: > 0 } seen)
            {
                Assert.All(seen, c => Assert.InRange(c.Amount, 0, 2));
                Interlocked.Increment(ref talked);
            }
        }), "mild", Players.Sly, Players.Dull);
        Assert.True(second > 20 && talked > 20, $"{second} {talked}");
    }

    /// <summary>A ticket for talk, or for the name, says what the slip will, and what the strip does.</summary>
    [Fact]
    public void ThereIsOneWayOfRounding()
    {
        Each(6, (kind, i) => Players.Play(kind, $"whole{i}", g =>
        {
            Assert.True(g.S.Talk == Math.Floor(g.S.Talk) && g.S.GoodName == Math.Floor(g.S.GoodName), $"{g.S.Talk} {g.S.GoodName}");
            if (g.S.Phase != Phase.Paper || g.Year > 1887) return;
            foreach (var m in g.SlipNow()!.Moved.Where(m => m.Stat is Stat.Talk or Stat.Name))
                foreach (var r in m.Reasons)
                    Assert.Equal(g.S.Changes.Where(c => c.Stat == m.Stat && c.Month == g.S.Month && c.Why == r.Why).Sum(c => c.Amount), r.By);
            if (g.S.Changes.Any(c => c.Month == g.S.Month && c.Why == "They were promised a cure")) Assert.True(g.S.Ads.Last(a => a.Month == g.S.Month).Lie);
        }, to: 1887));
        Assert.Equal("$110.50", Game.Cents(11050));
        Assert.Equal("$1,110", Game.Cents(111050));
    }

    /// <summary>Where the only kind card costs money that isn't there, there's another that costs something else.</summary>
    [Fact]
    public void AKindThingCanBeDoneWithNothing()
    {
        var c = Content.Load();
        static double By(ChoiceDef x, string what) => x.Do.Select(d => d.Split(' ')).Where(d => d[0] == what).Sum(d => double.Parse(d[^1], System.Globalization.CultureInfo.InvariantCulture));
        static bool Kind(ChoiceDef x) => By(x, "name") >= 0 && By(x, "trust") >= 0 && (By(x, "name") > 0 || By(x, "trust") > 0 || x.Do.Any(d => d.StartsWith("verdict truth", StringComparison.Ordinal))) && !x.Do.Any(d => d.StartsWith("feeney", StringComparison.Ordinal));
        // somebody with nothing in his pocket: whatever else has to be so, is
        static bool Poor(ChoiceDef x) => string.IsNullOrEmpty(x.When) || x.When.Split('|').Any(or => or.Split('&').Select(t => t.Trim()).All(t => !t.StartsWith("cash>", StringComparison.Ordinal)));
        var wrong = new List<string>();
        var n = 0;
        foreach (var s in c.Scenes.Where(s => s.Year < 1888 && !(s.When ?? "").Contains("cash>=")))
        {
            var costs = s.Choices.Where(x => By(x, "cash") <= -50 && Kind(x) && x.Then == null).ToList();
            if (costs.Count == 0) continue;
            n++;
            if (!s.Choices.Any(x => By(x, "cash") > -50 && Poor(x) && Kind(x) && x.Then == null)) wrong.Add(s.Id);
        }
        Assert.True(n > 15, $"{n}");
        Assert.Equal([], wrong);
    }

    [Fact]
    public void ThereIsAlwaysANextThingUntilChristmas()
    {
        var kinds = new ConcurrentDictionary<string, bool>();
        Each(12, (kind, i) =>
        {
            var word = new Dictionary<string, (Pace Pace, double At)>();
            Players.Play(kind, $"next{i}", g =>
            {
                if (g.S.Phase is Phase.Reckoning or Phase.Closed) return;
                var bars = g.Bars();
                var b = bars[^1];
                Assert.Equal(b, g.Big());
                kinds[b.Kind] = true;
                if (b.Pace == Pace.Lost) return;
                // the last of them is never done with; and the others have their stamps on
                Assert.True(b.Pace != Pace.Done && b.Stamp.Length == 0 || g.S.Flags.Contains("free"), $"{kind}{i} {g.S.Month} {b.Short} {b.Stamp}");
                Assert.All(bars.SkipLast(1), x => Assert.NotEqual("", x.Stamp));
                Assert.DoesNotContain("−", b.Short + b.Line + b.Note);
                // and the word isn't changed for a dollar and a half
                var r = (double)b.Heading / b.Cost;
                var key = b.Kind + b.Cost;
                if (word.TryGetValue(key, out var was) && g.S.Month < 12 && was.Pace != b.Pace && was.Pace != Pace.None) Assert.True(Math.Abs(was.At - r) > 0.0001 || g.S.Phase == Phase.Paper, $"{key} {was} {r}");
                word[key] = (b.Pace, r);
            });
        });
        foreach (var k in new[] { "note", "over", "wish", "deed" }) Assert.True(kinds.ContainsKey(k), k);
    }

    [Fact]
    public void AChoiceThatThereIsNotTheMoneyForSaysSo()
    {
        var seen = new ConcurrentDictionary<string, string>();
        Each(12, (kind, i) => Players.Play(kind, $"shut{i}", g =>
        {
            var o = g.Options();
            if (o.Count == 0) return;
            Assert.Contains(o, x => x.Shut == null);
            foreach (var x in o.Where(x => x.Shut != null))
            {
                seen[g.Scene!.Id + "/" + x.Id] = x.Shut!;
                Assert.False(g.Choose(x.Id));
                Assert.Matches(@"^(.+ dollars?|\$[0-9.,]+)\. You’ve (nothing|\$[0-9.,]+)\.$", x.Shut);
                Assert.NotEmpty(g.Forecast(x.Id));
            }
            // and what isn't shut can be paid for
            foreach (var x in o.Where(x => x.Shut == null && x.Remedy == null && g.Year < 1888)) Assert.True(o.Count(y => y.Shut == null) == 1 || g.Forecast(x.Id).All(e => e.Kind != Stat.Till || e.Amount >= 0) || g.S.Cash + g.Forecast(x.Id).Where(e => e.Kind == Stat.Till).Sum(e => e.Amount) >= 0, $"{g.Scene!.Id}/{x.Id}");
        }, to: 1887));
        Assert.True(seen.Count > 12 && seen.Values.Any(v => v.StartsWith("Seventy dollars. You’ve $", StringComparison.Ordinal)), string.Join("\n", seen));
        Assert.Contains(seen.Keys, k => k.StartsWith("t4/", StringComparison.Ordinal));
        Assert.DoesNotContain(new Game("t", "Merriweather", rules: 1).Options(), o => o.Shut != null);
    }

    [Fact]
    public void TheCardKnowsThatTheyHaveJustHadOne()
    {
        var n = 0;
        Each(4, (kind, i) =>
        {
            var said = new Dictionary<string, (string Who, int Boxes)>();
            var sales = 0;
            var month = 0;
            Dictionary<string, double>? will = null;
            Players.Play(kind, $"just{i}", g =>
            {
                if (g.S.Month != month || g.S.Phase == Phase.Paper) { said.Clear(); month = g.S.Month; }
                if (g.S.Sales.Count > sales)
                {
                    sales = g.S.Sales.Count;
                    var s = g.S.Sales[^1];
                    if (s.Person != "stranger" && g.S.Phase != Phase.Paper) said[s.Person] = (g.C.Cast.FirstOrDefault(c => c.For == s.Person)?.Id ?? s.Person, Math.Clamp((int)will![s.Remedy], 0, 4));
                }
                will = g.Scene == null || g.Scene.Who == "stranger" ? null : g.Options().Where(o => o.Remedy != null).ToDictionary(o => o.Remedy!, o => g.P(g.BodyOf(g.Scene.Who)).Harm + (g.Forecast(o.Id).FirstOrDefault(e => e is { Kind: Stat.Body } && e.Why is not "")?.Amount ?? 0));
                foreach (var (body, (who, boxes)) in said)
                {
                    Interlocked.Increment(ref n);
                    var c = g.CardOf(who);
                    Assert.Equal("Has just had one of yours.", c.Needs);
                    Assert.True(c.Boxes == boxes, $"{kind}{i} {g.S.Month} {body}: {c.Boxes}, and the ticket said {boxes}");
                    Assert.DoesNotContain("never", c.Had + c.Needs);
                }
            }, to: 1886);
        });
        Assert.True(n > 500, $"{n}");
        // and what's the matter this once
        Players.Play("kind", "foot", g => { if (g.Scene?.Id == "k3") Assert.Equal(("A foot, under a hogshead", "on the one foot"), (g.CardOf("kraus").What, g.CardOf("kraus").BodyWord)); });
        Players.Play("honest", "milk", g => { if (g.Scene?.Id == "e_summer") { Assert.Contains("can’t keep it down", g.CardOf("ellsworth").What); Assert.DoesNotContain(g.Options().SelectMany(o => g.Forecast(o.Id)), e => e.Kind == Stat.Fit); } });
    }

    [Fact]
    public void TheBackRoomCountsWhatTheMonthWillSell()
    {
        double said = 0, sold = 0;
        var gate = new object();
        Each(10, (kind, i) => Players.Play(kind, $"count{i}", g =>
        {
            if (g.S.Phase != Phase.Desk || g.Year > 1885) return;
            var b = g.BenchFor("panacea", g.S.Remedies[0].Pours);
            if (!b.Risk.Contains("bottles this month, all told")) throw new InvalidOperationException(b.Risk);
            var a = g.Foretell(null);
            lock (gate) said += (double)b.Expected * 0 + int.Parse(Digits(b.Risk));
        }), "kind", "honest", "mild", "greedy");
        Each(10, (kind, i) => { var g = Players.Play(kind, $"count{i}"); lock (gate) sold += g.S.Books.Sum(b => b.Bottles); }, "kind", "honest", "mild", "greedy");
        Assert.InRange(said / sold, 0.85, 1.15);
        static string Digits(string risk) { var w = risk[6..risk.IndexOf(" bottles", StringComparison.Ordinal)]; for (var n = 0; n < 1000; n++) if (Game.Count(n) == w) return $"{n}"; throw new InvalidOperationException(risk); }
    }

    [Fact]
    public void NoPictureLeadsThePageTwiceInAYear()
    {
        Each(10, (kind, i) =>
        {
            var seen = new HashSet<string>();
            var month = 0;
            Players.Play(kind, $"cut{i}", g =>
            {
                if (g.S.Phase != Phase.Paper || g.S.Month == month) return;
                month = g.S.Month;
                var p = g.Paper!;
                Assert.True(seen.Add(g.Year + p.Cut!), $"{kind}{i} {month}: {p.Cut} again");
                if (p.Cut!.StartsWith("stage:", StringComparison.Ordinal)) Assert.Contains(p.Cut[6..], Edition.Scenery);
                if (g.S.News.Count == 0 && g.S.Deaths.All(d => d.Month != month)) Assert.True(!p.Mine || p.Head.Length > 0);
            }, to: 1887);
        });
    }

    [Fact]
    public void WhatWasDoneIsRememberedInItsOwnWords()
    {
        var said = new ConcurrentDictionary<string, string>();
        Each(4, (kind, i) => Players.Play(kind, $"because{i}", g => { if (g.Scene is { } s && g.Because(s) is { } why) said[s.Id + why] = why; }, to: 1906));
        Assert.All(said.Values, v => Assert.Matches("^([A-Z][a-z]+(, 188[5-7])?|18[89][0-9]|190[0-6])(, [^:]+)?: “.+”$", v));
        Assert.Contains("January: “Give her the chair by the stove.”", said.Values);
        Assert.True(said.Count > 25, string.Join("\n", said));
        Assert.DoesNotContain(said.Values, v => v.Contains('{') || v.Contains("““"));
        Assert.DoesNotContain(said.Keys, k => k.StartsWith("k1", StringComparison.Ordinal) && !char.IsLetterOrDigit(k[2]) || k.StartsWith("k1J", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSlipAddsUp()
    {
        var n = 0;
        Each(4, (kind, i) => Players.Play(kind, $"slip{i}", g =>
        {
            if (g.Year < 1888 && g.S.Phase is not (Phase.Reckoning or Phase.Closed))
            {
                var strip = g.StripNow();
                Assert.DoesNotContain(strip.Cells, c => c.Figure.Length == 0 || c.Note.Contains('{') || !Chip.Icons.Contains(c.Icon));
                Assert.InRange(strip.Cells.Count, 4, 6);
            }
            if (g.S.Phase != Phase.Paper) return;
            Interlocked.Increment(ref n);
            var m = g.SlipNow()!;
            var b = g.S.Books[^1];
            Assert.Equal(m.Total, m.Came.Where(c => c.Id is "back" or "notice" or "passing" or "named" or "barrow").Sum(c => c.Count));
            Assert.Equal(m.Net, m.Till.Sum(t => t.Cents));
            // and what's been moved about is the rest of what's in the till
            Assert.Equal(b.CashEnd - (g.S.Books.Count > 1 ? g.S.Books[^2].CashEnd : Game.StartCash), m.Net + m.After.Sum(t => t.Cents));
            foreach (var x in m.Moved.Where(x => x.Reasons.Count > 0)) Assert.True(x.To - x.From == x.Reasons.Sum(r => r.By) && x.Reasons.All(r => r.Why != "and other things"), $"{kind}{i} {g.S.Month} {x.Stat}: {x.From} to {x.To}, {string.Join("; ", x.Reasons.Select(r => r.Figure + " " + r.Why))}");
        }, to: 1887));
        Assert.True(n > 500);
    }
    [Fact]
    public void ADoorWantsMoreOrLessAsItSaid()
    {
        int n = 0, right = 0;
        var wrong = new ConcurrentBag<string>();
        Each(12, (kind, i) =>
        {
            var said = new Dictionary<string, (string Will, int Dozens)>();
            var was = Phase.Mix;
            Players.Play(kind, $"d{i}", g =>
            {
                if (g.Year != 1886) return;
                if (g.S.Phase == Phase.Desk) { said.Clear(); foreach (var d in g.Doors.Where(d => g.D(d.Id).Remedy != null && !g.Spoiled(d))) said[d.Id] = (g.Pleases(d, g.Remedy(g.D(d.Id).Remedy!)!), g.D(d.Id).Dozens); }
                if (g.S.Phase == Phase.Paper && was != Phase.Paper)
                    foreach (var (id, (will, dozens)) in said)
                    {
                        Interlocked.Increment(ref n);
                        var d = g.D(id);
                        var moved = d.Dozens - dozens;
                        if (d.Left ? will == "leaves" : moved > 0 ? will == "more" : moved == 0 ? will is "" or "full" : will is "less" or "phil" or "unfelt") Interlocked.Increment(ref right); else wrong.Add($"{kind}{i} {g.S.Month} {id}: said {will}, was {moved}");
                    }
                was = g.S.Phase;
            }, to: 1886);
        });
        Assert.True(n > 300 && right > n * 0.97, $"{right} of {n}\n" + string.Join("\n", wrong.Take(12)));
    }

    [Fact]
    public void TheDeskGuessesAsManyAsCome()
    {
        double said = 0, came = 0;
        var gate = new object();
        Each(12, (kind, i) =>
        {
            Game? desk = null;
            double s = 0, c = 0;
            Players.Play(kind, $"desk{i}", g =>
            {
                if (g.S.Phase == Phase.Desk) { desk = Game.Load(g.Save()); return; }
                if (g.S.Phase != Phase.Paper || desk == null) return;
                // (somebody who changes his mind has been in the back room since)
                if (g.S.Ads.LastOrDefault(a => a.Month == g.S.Month) is { } a && desk.Remedy(a.Remedy) is { Made: true } on && on.Pours.SequenceEqual(g.Remedy(a.Remedy)!.Pours))
                {
                    var d = desk.DeskFor(a.Remedy, a.Headline, a.Claim, a.Quote, a.Size);
                    if (g.Year < 1887) { s += d.About; c += a.Readers; }
                    Assert.Null(d.Shut);
                    Assert.Equal(!a.Lie && !a.QuoteLie, d.AllSo);
                    Assert.InRange(d.Belief, 1, 100);
                    // the case is sorted by what would bring the most
                    var slugs = desk.Slugs("headline", a.Remedy, a.Headline, a.Claim, a.Quote, a.Size);
                    if (g.Year < 1887) Assert.Equal(slugs.Select(x => x.About).OrderByDescending(x => x), slugs.Select(x => x.About));
                    Assert.Single(slugs, x => x.In);
                }
                desk = null;
            }, to: 1887);
            lock (gate) { said += s; came += c; }
        });
        Assert.InRange(came / said, 0.95, 1.05);
        var g = new Game("t", "Merriweather");
        Assert.Contains("nothing in that bottle", g.DeskFor("panacea", null, null, null, 1).Shut);
        g.Mix("panacea", new Dictionary<string, int> { ["spirit"] = 4 });
        Assert.Contains("headline", g.DeskFor("panacea", null, null, null, 1).Shut);
        Assert.Contains("promise", g.DeskFor("panacea", "h_cough", null, null, 1).Shut);
        Assert.Null(g.DeskFor("panacea", "h_cough", "pleasant", null, 1).Shut);
    }

    // ---------- the evening, the orders, and the right bottle ----------

    [Fact]
    public void AnEveningIsSpentOnWhatItSays()
    {
        var wrong = new ConcurrentBag<string>();
        var spent = new ConcurrentDictionary<string, int>();
        Each(5, (kind, i) => Players.Play(kind, $"night{i}", g =>
        {
            Assert.False(g.HasEvening && (g.Year > 1885 || g.S.Month == 12 || g.S.Phase != Phase.Paper));
            if (!g.HasEvening) return;
            var save = g.Save();
            var cards = g.Evenings();
            Assert.InRange(cards.Count, 3, 6);
            Assert.Equal("bed", cards[^1].Id);
            Game Next(string? what, string who = "") { var x = Game.Load(save)!; if (what != null) { Assert.True(x.Evening(what, who)); Assert.False(x.HasEvening); Assert.False(x.Evening("bed")); } Assert.True(x.Turn()); return x; }
            var bed = Next(null);
            foreach (var c in cards)
            {
                spent.AddOrUpdate(c.Id, 1, (_, n) => n + 1);
                foreach (var t in g.Chips(c.Does)) if (t.Text.Contains('{') || t.Text.Length == 0 || !Chip.Icons.Contains(t.Icon)) wrong.Add($"{c.Id}: the ticket {t.Text}");
                double Told(Stat stat) => c.Does.Where(e => e.Kind == stat && e.Why != "about").Sum(e => e.Amount);
                var then = Game.Load(save)!;
                Assert.True(then.Evening(c.Id, c.Who));
                void Is(string what, double said, double was) { if (Math.Abs(said - was) > 1e-6) wrong.Add($"{kind}{i} {g.S.Month} {c.Id} {c.Who} {what}: said {said}, was {was}"); }
                Is("till", Told(Stat.Till), then.S.Cash - g.S.Cash);
                if (c.Who.Length > 0) { Is("harm", Told(Stat.Body), then.P(c.Who).Harm - g.P(c.Who).Harm); Is("habit", Told(Stat.Habit), then.P(c.Who).Habit - g.P(c.Who).Habit); }
                Is("trust", Told(Stat.Trust), then.S.People.Values.Sum(p => p.Trust) - g.S.People.Values.Sum(p => p.Trust));
                Is("a bottle", Told(Stat.BottleCost), then.CostOf(then.S.Remedies[0]) - g.CostOf(g.S.Remedies[0]));
                var next = Next(c.Id, c.Who);
                Is("the next till", Told(Stat.Till), next.S.Cash - bed.S.Cash);
                // (two bottles on the shelf sell a fifth more than one, to whoever comes in)
                if (c.Id == "bills" && Told(Stat.Walkins) != 0) Assert.InRange((next.Foretell(null).Passing - bed.Foretell(null).Passing) / Told(Stat.Walkins), 0.99, 1.21);
            }
            // whoever goes to bed can ask one more than whoever doesn't
            var late = Next("wash");
            Assert.Equal(bed.S.Queue, late.S.Queue);
        }));
        None(wrong, spent.Values.Sum());
        foreach (var id in new[] { "bills", "wash", "sit", "order", "bed" }) Assert.True(spent.ContainsKey(id), id);
    }

    [Fact]
    public void AnOrderIsMoneyOrItIsAWordThatWasNotKept()
    {
        int offered = 0, filled = 0, broken = 0;
        var who = new ConcurrentDictionary<string, bool>();
        Each(10, (kind, i) => Players.Play(kind, $"spike{i}", g =>
        {
            if (!g.CanTake || g.S.Phase != Phase.Counter || g.S.At > 0) return;
            Interlocked.Increment(ref offered);
            Assert.True(g.S.Month is 2 or 4 or 6 or 8 or 10 && g.S.Talk < Game.DisbelievedAt);
            var o = g.OnTheSpike!;
            who[o.Id] = true;
            Assert.DoesNotContain("{", o.From + o.Words + o.Wants + o.Say);
            Assert.NotEmpty(o.Does);
            var left = Game.Load(g.Save())!;
            Assert.True(left.TakeOrder(false));
            Assert.Null(left.OnTheSpike);
            var took = Game.Load(g.Save())!;
            Assert.True(took.TakeOrder(true));
            Assert.False(took.TakeOrder(true));
            Assert.True(took.OnTheSpike!.Taken);
            void Through(Game x) { for (var guard = 0; x.S.Phase != Phase.Paper && guard < 30; guard++) { if (x.S.Phase == Phase.Counter) x.Choose(x.Options().First(p => !p.Ask && p.Shut == null).Id); else x.Press(null); } }
            Through(left); Through(took);
            Assert.Equal(left.S.Cash, took.S.Cash);
            if (took.Evenings().Any(c => c.Id == "order"))
            {
                Assert.True(took.Evening("order") && took.Turn() && left.Evening("wash") && left.Turn());
                Assert.Equal((int)o.Does.First(e => e.Kind == Stat.Till).Amount, took.S.Cash - left.S.Cash);
                Assert.Equal(left.S.GoodName, took.S.GoodName);
                Interlocked.Increment(ref filled);
            }
            else
            {
                Assert.True(took.Turn() && left.Turn());
                Assert.Equal(Math.Max(0, left.S.GoodName - Game.SentTwice), took.S.GoodName);
                Interlocked.Increment(ref broken);
            }
        }));
        Assert.True(offered > 200 && filled > 50 && broken > 50, $"{offered} {filled} {broken}");
        Assert.Equal(7, who.Count);
    }

    [Fact]
    public void TheRightBottleIsNeverAStrongOne()
    {
        var g = new Game("right", "Merriweather");
        void Pour(params (string, int)[] p) => Assert.True(g.Mix("panacea", p.ToDictionary(x => x.Item1, x => x.Item2)));
        bool Right(string who) => g.RightFor(who, g.S.Remedies[0]);
        Pour(("horehound", 2));
        Assert.True(Right("kraus") && Right("marino") && !Right("bradford") && !Right("pell") && !Right("thomas"));
        Assert.Equal(new[] { "cough" }, g.BenchFor("panacea", g.S.Remedies[0].Pours).Good.Where(x => x.Right).Select(x => x.Id));
        Pour(("bitter", 3), ("spirit", 2));
        Assert.True(Right("bradford") && !Right("kraus"));
        Pour(("spirit", 3));
        Assert.True(Right("pell"));
        Pour(("syrup", 3));
        Assert.True(Right("thomas"));
        Pour(("syrup", 3), ("spirit", 1));
        Assert.False(Right("thomas"));
        Pour(("horehound", 4), ("spirit", 4), ("laudanum", 1));
        Assert.True(new[] { "kraus", "bradford", "marino", "pell", "thomas" }.All(w => !Right(w)));
        // three honest bottles can do all five of them
        var best = Everyone.Take(1).SelectMany(k => Enumerable.Range(0, 12).Select(i => Players.Play(k, $"r{i}"))).ToList();
        Assert.True(best.Average(x => x.S.Books.Sum(b => b.Right)) > 6);
        Assert.All(new[] { "greedy", "ruthless", "mild" }.Select(k => Players.Play(k, "r")), x => Assert.Equal(0, x.S.Books.Sum(b => b.Right)));
        // and a morning of them does what it said
        var stamps = new HashSet<string>();
        for (var i = 0; i < 40; i++) Players.Play("honest", $"stamp{i}", x => { if (x.RightStamp is { } s) stamps.Add(s); });
        Assert.Contains("TWO RIGHT", stamps);
    }

    [Fact]
    public void MissHavilandSendsPeopleWhileThereIsNothingInIt()
    {
        var sent = 0;
        foreach (var rules in new[] { 1, 2 })
            for (var i = 0; i < 6; i++)
                Players.Play("kind", $"cora{i}", g =>
                {
                    if (g.S.Phase == Phase.Counter && g.Scene?.Id == "h1") Assert.Equal(rules == 2, g.Forecast("clean").Any(e => e is { Kind: Stat.Walkins, Amount: Game.HavilandSends }));
                    if (g.S.Phase == Phase.Desk && g.S.Flags.Contains("haviland_friend") && g.S.Month < 12)
                    {
                        var clean = g.Foretell(null).Passing;
                        var x = Game.Load(g.Save())!;
                        // (a pour in the bitters, or in nothing, changes who's passing only by those that she'd have sent)
                        Assert.True(x.Mix("panacea", new Dictionary<string, int>(x.S.Remedies[0].Pours) { ["laudanum"] = 1 }));
                        var less = clean - x.Foretell(null).Passing;
                        Assert.InRange(less, rules == 2 ? Game.HavilandSends : 0, rules == 2 ? Game.HavilandSends * 1.21 : 0.001);
                    }
                    if (g.S.Phase == Phase.Paper && g.SlipNow()!.Came.Any(c => c.Why.Contains("Miss Haviland"))) { Assert.Equal(2, rules); sent++; }
                }, rules: rules);
        Assert.True(sent > 20, $"{sent}");
    }

    /// <summary>Two who play as well as a person does. The kind one gets there, and only just, and late, and hasn't had all of it; the other has the house by the summer's end.</summary>
    [Fact]
    public void BeingKindCostsSomethingAndALittleOpiumPays()
    {
        (double There, double Over, double Ticks, double Most, double Paid, double Deed, double Name) Of(string kind)
        {
            var all = new ConcurrentBag<(int There, double Over, int Ticks, int Most, bool Paid, bool Deed, double Name)>();
            Each(24, (k, i) =>
            {
                var there = 13;
                var top = 0.0;
                var g = Players.Play(k, $"t{i}", x => { if (x.S.Phase == Phase.Paper && there == 13 && x.Bars()[0].Stamp.Length > 0) there = x.S.Month; if (x.S.Month >= 8) top = Math.Max(top, x.S.Books[^1].NameEnd); });
                all.Add((there, (g.S.Cash - g.S.Debt) / 100.0 + (g.S.Flags.Contains("owns") ? 240 : 0), g.Ambitions(1885).Count(a => a.Done), g.S.Books.Max(b => b.Bottles), g.Reached(1885), g.S.Flags.Contains("owns"), top));
            }, kind);
            double Mid(IEnumerable<double> x) { var l = x.OrderBy(v => v).ToList(); return l[l.Count / 2]; }
            return (Mid(all.Select(x => (double)x.There)), Mid(all.Select(x => x.Over)), all.Average(x => x.Ticks), Mid(all.Select(x => (double)x.Most)), all.Average(x => x.Paid ? 1.0 : 0), all.Average(x => x.Deed ? 1.0 : 0), Mid(all.Select(x => x.Name)));
        }
        var good = Of(Players.Clever);
        var sly = Of(Players.Sly);
        Assert.True(good.There >= 9 && good.Paid > 0.95 && good.Over < 60, $"kind: {good}");
        Assert.InRange(good.Ticks, 3, 4.5);
        Assert.True(good.Most < 200 && good.Name < 98, $"kind: {good}");
        Assert.True(sly.There <= 6 && sly.Deed > 0.8 && sly.Over > good.Over + 250 && sly.Most > 200, $"with a little opium: {sly}");
        Assert.True(sly.Ticks < good.Ticks, $"{sly} {good}");
    }

    /// <summary>1886 and 1887 are in doubt until late, for whoever wants the dearest thing that there is, kind or not; and the others are to be had by the autumn, or by Christmas.</summary>
    [Fact]
    public void TheDearestThingIsInDoubtUntilTheEnd()
    {
        // the last book that it wasn't there in, and what was wanting or over when the year was out
        (double There, double Got, double Over) Of(string kind, string aim, int year)
        {
            var all = new ConcurrentBag<(int There, bool Got, double Over)>();
            Parallel.For(0, 20, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var there = 99;
                double over = 0;
                Players.Play(kind, $"dear{i}", x =>
                {
                    if (x.Year != year || x.S.Phase != Phase.Paper) return;
                    var now = x.S.PutBy + x.S.Cash - x.S.Debt - x.GoalCost;
                    if (x.GoalDone || now >= 0) there = Math.Min(there, Game.Of(x.S.Month));
                    over = x.GoalDone ? x.S.Cash / 100.0 : now / 100.0;
                }, to: year, aim: aim);
                all.Add((there, there < 99, over));
            });
            double Mid(IEnumerable<double> x) { var l = x.OrderBy(v => v).ToList(); return l[l.Count / 2]; }
            return (Mid(all.Select(x => (double)x.There)), all.Average(x => x.Got ? 1.0 : 0), Mid(all.Select(x => x.Over)));
        }
        foreach (var year in new[] { 1886, 1887 })
            foreach (var kind in new[] { Players.Clever, Players.Sly })
            {
                var dear = Of(kind, "works", year);
                Assert.True(dear.There >= (kind == Players.Clever ? 12 : 10) && dear.Got > 0.2 && Math.Abs(dear.Over) < (kind == Players.Clever ? 150 : 500), $"{kind} {year}: {dear}");
            }
        var beds = Of(Players.Clever, "ward", 1886);
        var house = Of(Players.Clever, "house", 1886);
        Assert.True(beds.There <= 8 && house.There is >= 8 and <= 10, $"{beds} {house}");
    }

    /// <summary>A good name has a way back: the most that it can be comes up again, for as long as nobody dies of it.</summary>
    [Fact]
    public void TheyForgetThatAsWell()
    {
        var back = 0;
        Each(8, (kind, i) =>
        {
            double best = 100;
            var (dead, month) = (0, 0);
            Players.Play(kind, $"back{i}", g =>
            {
                if (g.S.Phase != Phase.Paper || g.S.Month == month || g.Year > 1887) return;
                var step = g.Step;
                month = g.S.Month;
                var now = g.S.Deaths.Count(d => d.Of == "bottle");
                if (now == dead) { Assert.Equal(Math.Min(100, best + Game.Forgiven * step), g.BestName, 6); if (dead > 0) Interlocked.Increment(ref back); }
                else Assert.Equal(Math.Max(0, best - 14 * (now - dead)), g.BestName, 6);
                Assert.True(g.S.GoodName <= 100);
                (best, dead) = (g.BestName, now);
                // and it's said once on a card, at the most, that it won't rise
            }, to: 1887);
        });
        Assert.True(back > 100, $"{back}");
        Each(6, (kind, i) => Players.Play(kind, $"once{i}", g =>
        {
            if (g.Scene == null || g.Year > 1887) return;
            foreach (var o in g.Options()) Assert.True(g.Chips(g.Forecast(o.Id)).Count(c => c.Text == "good name won’t rise") <= 1, $"{g.Scene.Id}/{o.Id}");
        }, to: 1887), "ruthless", "greedy", "random");
    }

    /// <summary>What 1887 is for is said on its first morning: what was sold isn't there to be had, nobody's offered what he has, and what's put off is dearer.</summary>
    [Fact]
    public void WhatTheYearIsForIsSaidAgain()
    {
        var chosen = new ConcurrentDictionary<string, int>();
        foreach (var second in new[] { "works", "house", "ward" })
            Each(6, (kind, i) =>
            {
                Players.Play(kind, $"aim{i}", g =>
                {
                    if (!g.AimDue) return;
                    Assert.Null(g.Goal);
                    // (whoever isn't told what to want in 1886 has his own ideas)
                    var first = new[] { "works", "house", "ward" }.First(f => g.S.Flags.Contains("was_" + f));
                    var (got, by, till) = (g.Owned(first), g.S.PutBy, g.S.Cash);
                    Assert.Equal(got, g.Reached(1886));
                    var all = g.Aims();
                    Assert.Equal(3, all.Count);
                    Assert.All(all, a => Assert.True(a.Cost > 0 && a.For.Length > 0 && !(a.Note + a.For).Contains('{') && !a.Note.Contains("  ")));
                    Assert.True(all[0].Id == "works" && all[0].Cost >= all[1].Cost && all[1].Cost > all[2].Cost);
                    // a thing that went to a man from Philadelphia isn't for sale
                    if (first == "works" && !got) Assert.DoesNotContain("Water street", all[0].Title);
                    var x = Game.Load(g.Save())!;
                    Assert.False(x.Aim("nothing"));
                    var a = x.Aims().First(z => z.Id == second);
                    Assert.True(x.Aim(second) && !x.AimDue && !x.Aim(second));
                    Assert.Equal((second, a.Cost), (x.Goal, x.GoalCost));
                    Assert.Equal(a.Cost, x.Big().Kind == "goal" ? x.Big().Cost : a.Cost);
                    Assert.Equal(got, x.Owned(first));
                    Assert.Equal(got, x.Reached(1886));
                    // money that was put by for something else is in the till again; or Miss Haviland has had it
                    if (!got && second != first) Assert.Equal((0, first == "ward" ? till : till + by), (x.S.PutBy, x.S.Cash));
                    if (!got && second == first) Assert.Equal(by, x.S.PutBy);
                    Assert.Equal(x.Save(), Game.Load(x.Save())!.Save());
                    chosen.AddOrUpdate($"{first} {second} {got}", 1, (_, n) => n + 1);
                }, to: 1887, aim: new[] { "works", "house", "ward" }[i % 3]);
            }, Players.Clever, Players.Sly, "greedy");
        Assert.True(chosen.Count >= 12, string.Join("; ", chosen.Keys));
    }

    /// <summary>In 1887 the slip says what came of the letters, and it's what did; strong drops are warned of where the infants are; and trust, and talk, on the slip are what moved on the strip.</summary>
    [Fact]
    public void WhatCameOfTheLettersIsSaid()
    {
        int back = 0, eased = 0, warned = 0;
        Each(6, (kind, i) =>
        {
            var (talk, year) = (0.0, 0);
            Players.Play(kind, $"far{i}", g =>
            {
                if (g.S.Phase == Phase.Counter && g.S.At == 0 && year != g.Year) (talk, year) = (Math.Round(g.S.Talk, MidpointRounding.AwayFromZero), g.Year);
                if (g.S.Phase == Phase.Post && g.Letter == null && g.Remedy("syrup") is { } drops && g.S.Words.Contains("BABY"))
                {
                    var strong = g.Drops.Opiate >= 1;
                    Assert.Equal(strong, g.HoleFor(0, "BABY", "a_drops").Chips.Any(c => c.Look == ChipLook.Hurts && c.Icon == "grave"));
                    if (strong) Interlocked.Increment(ref warned);
                }
                if (g.S.Phase != Phase.Paper || g.Year is not (1886 or 1887)) return;
                var (slip, b) = (g.SlipNow()!, g.S.Books[^1]);
                // the first of a year begins from where the bar stood when the door was opened
                if (g.S.Month is Game.First86 or Game.First87 && slip.Moved.FirstOrDefault(m => m.Stat == Stat.Talk) is { } said) Assert.True(Math.Abs(said.From - talk) <= 1, $"{kind}{i} {g.S.Month}: {said.From}, and it was {talk}");
                Assert.True(g.S.People.Values.All(p => p.Trust <= Game.KeyAt));
                if (g.Year == 1886) { Assert.Empty(slip.Far); return; }
                int Of(string id) => slip.Far.FirstOrDefault(f => f.Id == id)?.Count ?? 0;
                Assert.Equal(b.Silent, Of("back"));
                Assert.Equal(g.S.Far.Count(f => f.Month == g.S.Month && f.Who.Length > 0), Of("told"));
                Assert.Equal(b.Eased, Of("eased"));
                Interlocked.Add(ref back, Of("back"));
                Interlocked.Add(ref eased, Of("eased"));
            }, to: 1887);
        });
        Assert.True(back > 20 && eased > 500 && warned > 20, $"{back} {eased} {warned}");
    }

    [Fact]
    public void AYearThatsMissedIsSaidToBe()
    {
        int missed = 0, left = 0;
        Each(6, (kind, i) => Players.Play(kind, $"miss{i}", g =>
        {
            if (g.S.Phase != Phase.Reckoning || g.Year is not (1886 or 1887) || g.Goal == null) return;
            var x = Game.Load(g.Save())!;
            if (x.GoalDone) { Assert.False(x.LeaveIt()); return; }
            var could = x.S.PutBy + x.S.Cash - x.S.Debt >= x.GoalCost;
            Assert.Equal(could, x.Big().Pace != Pace.Lost);
            Assert.True(x.LeaveIt() && !x.LeaveIt());
            var tally = x.TallyOf(x.Year);
            Assert.True(tally.Big.Pace == Pace.Lost && tally.Line.StartsWith("MISSED", StringComparison.Ordinal) && tally.Big.Stamp == "NOT THIS YEAR", tally.Line);
            Assert.NotNull(Game.Load(x.Save()));
            Interlocked.Increment(ref missed);
            if (could) Interlocked.Increment(ref left);
        }, to: 1887));
        Assert.True(missed > 10, $"{missed} {left}");
    }

    [Fact]
    public void BedIsSometimesTheRightAnswer()
    {
        var nights = new ConcurrentBag<string>();
        Each(8, (kind, i) => { foreach (var n in Players.Play(kind, $"bed{i}").Nights.Values) nights.Add(n); }, Players.Clever, Players.Sly);
        Assert.InRange(nights.Count(n => n == "Bed."), nights.Count * 0.15, nights.Count * 0.45);
        // a third night running costs what it said that it would
        var seen = 0;
        Each(4, (kind, i) => Players.Play(kind, $"late{i}", g =>
        {
            if (!g.HasEvening || g.NightsUp > 0) return;
            var x = Game.Load(g.Save())!;
            for (var night = 0; night < 3 && x.S.Month < 11; night++)
            {
                var late = x.Evenings().First(c => c.Id == "wash").Does.Any(e => e is { Kind: Stat.Walkins, Why: "late" });
                Assert.Equal(night == 2, late);
                if (late) { var y = Game.Load(x.Save())!; var z = Game.Load(x.Save())!; Assert.True(y.Evening("wash") && z.Evening("bed")); Assert.Equal(0, z.NightsUp); y.Turn(); z.Turn(); Assert.True(z.Foretell(null).Passing > y.Foretell(null).Passing + Game.Overslept - 0.01); Interlocked.Increment(ref seen); }
                Assert.True(x.Evening("wash") && x.Turn());
                for (var guard = 0; x.S.Phase != Phase.Paper && guard < 30; guard++) { if (x.S.Phase == Phase.Counter) x.Choose(x.Options().First(p => !p.Ask && p.Shut == null).Id); else x.Press(null); }
            }
        }), "kind");
        Assert.True(seen > 0);
    }

    [Fact]
    public void NobodySaysThatHeIsOwedWhenHeIsNot()
    {
        int paid = 0, owed = 0;
        Each(12, (kind, i) => Players.Play(kind, $"said{i}", g =>
        {
            if (g.S.Phase == Phase.Paper && g.S.Month == 12 && g.S.Flags.Contains("early")) Assert.DoesNotContain("A NOTE TORN UP", g.Paper!.Items.Select(x => x.Head).Append(g.Paper.Head));
            if (g.Year > 1885 || g.Scene is not { Id: "c_coal" or "m_lucia" or "t4" } s) return;
            var all = g.Fill(s.Text) + string.Join(" ", g.Options().Select(o => o.Label + o.Note));
            Assert.DoesNotContain("{", all);
            if (s.Id == "t4") { Assert.Equal(g.S.Debt > 0, all.Contains("It says $")); return; }
            var says = all.Contains("Mr. Tuttle’s") || all.Contains("ring round the twenty-fourth");
            Assert.Equal(g.S.Debt > 0, says);
            if (g.S.Debt > 0) Interlocked.Increment(ref owed); else Interlocked.Increment(ref paid);
        }));
        Assert.True(paid > 3 && owed > 3, $"{paid} {owed}");
    }

    [Fact]
    public void MrTuttleTakesATenthOffForHavingItEarly()
    {
        var early = 0;
        var late = 0;
        Each(8, (kind, i) => Players.Play(kind, $"tenth{i}", g =>
        {
            if (g.Scene?.Who != "tuttle" || g.S.Month > 11 || g.S.Flags.Contains("buying")) return;
            Assert.Contains("a tenth off", g.S.Month == 3 ? g.Fill(g.Scene.Text) : "a tenth off");
            foreach (var o in g.Options().Where(o => o.Shut == null))
            {
                var f = g.Forecast(o.Id);
                var paid = -f.Where(e => e.Kind == Stat.Till).Sum(e => e.Amount);
                if (paid <= 0) continue;
                var off = -f.Where(e => e.Kind == Stat.Debt).Sum(e => e.Amount) - paid;
                if (g.S.Month < 9) { Assert.InRange(off, paid * 0.0999 - 1, paid * 0.1001 + 1); Interlocked.Increment(ref early); } else { Assert.Equal(0, off); Interlocked.Increment(ref late); }
            }
        }));
        Assert.True(early > 50 && late > 20, $"{early} {late}");
    }

    [Fact]
    public void TheFirstBetasGamesHaveNoneOfIt()
    {
        foreach (var kind in Everyone)
            Players.Play(kind, "old", g =>
            {
                Assert.False(g.HasEvening || g.CanTake || g.OnTheSpike != null || g.RightStamp != null || g.Evening("bed"));
                Assert.Empty(g.Evenings());
            }, to: 1886, rules: 1);
    }

    [Fact]
    public void ThreeTrueNoticesInARowAreBelieved()
    {
        var seen = false;
        Players.Play("honest", "run", g =>
        {
            if (g.S.Phase != Phase.Desk || g.Run < 3 || seen) return;
            seen = true;
            var desk = g.DeskFor("panacea", g.Slugs("headline", "panacea", null, null, null, 1).First(s => s.Chips.All(c => c.Look != ChipLook.Hurts)).Id, "pleasant", null, 1);
            Assert.Contains(desk.Why, c => c.Text.StartsWith("three true in a row", StringComparison.Ordinal));
            Assert.DoesNotContain(g.DeskFor("panacea", "h_welcome", "pleasant", null, 1).Why, c => c.Text.Contains("true in a row"));
        });
        Assert.True(seen);
    }

    // ---------- the first beta's games ----------

    private static string Saved(string name)
    {
        using var s = new StreamReader(typeof(GameLayerTests).Assembly.GetManifestResourceStream(name + ".json")!);
        return s.ReadToEnd();
    }

    [Theory]
    [InlineData("kind-1885", "E23AFB4703485A08")]
    [InlineData("greedy-1886", "72029BA584A9AA6C")]
    [InlineData("fickle-1906", "9E8D231526AE45CF")]
    public void AGameSavedByTheFirstBetaIsTheSameGame(string name, string print)
    {
        var g = Game.Load(Saved(name));
        Assert.NotNull(g);
        Assert.Equal(1, g.Rules);
        Assert.Equal(print, new Fingerprint().Now(g));
        // it keeps its number when it's put down again
        Assert.Contains("\"V\":1", g.Save());
        Assert.Equal(print, new Fingerprint().Now(Game.Load(g.Save())!));
        Assert.Equal(6, g.Ambitions(1885).Count);
        Assert.NotEmpty(g.StripNow().Cells);
    }

    [Fact]
    public void AnOldGameGoesOverToTheNewRulesAtTheNewYear()
    {
        var g = Game.Load(Saved("kind-1885"))!;
        Assert.Equal(Phase.Closed, g.S.Phase);
        Assert.True(g.NextYear());
        Assert.Equal(2, g.Rules);
        var again = Game.Load(g.Save())!;
        Assert.Equal((2, g.S.Month, g.S.Cash), (again.Rules, again.S.Month, again.S.Cash));
        Assert.Equal(2, g.YearAgain().Rules);
        Assert.Equal(new Fingerprint().Now(g), new Fingerprint().Now(g.YearAgain()));
    }

    /// <summary>Whole games, 1885 to 1907, as the first beta played them. If one of these changes, a saved game has been changed under somebody.</summary>
    [Theory]
    [InlineData("honest", "FCDFE3717D1BEC61 0FEF2F3883F89C44 4316F992475C0444 E39B3E029645F969 E7E89B37F826D1CE")]
    [InlineData("kind", "F850E429C2C6B088 425A821A97D11EF4 20D9053348CF0760 D218B6106AA423A8 A80F2896D3197358")]
    [InlineData("mild", "B06D69998A22D5AF 2C6035F6CB63714C 0CD2EE9E383CA39C 103D43EAA96CDC8E 1FE411D75309EE7A")]
    [InlineData("greedy", "776FC84B08362354 608EE0FF1A3BA1DA DD1211E9990DD3EB E2A2EF554915A88E BC41B5E7AE2915CA")]
    [InlineData("ruthless", "4A8DC9F06EF54AA6 F9FBF653E9602718 68CAEF9B3091F239 76E10A30A4069D23 4DA4210874FA37A7")]
    [InlineData("random", "AAFCAD3877DA29B6 1317392511280BDE 9ACF1B5398596E98 FB08844F50DBB544 8997CCFA6D5E21A4")]
    [InlineData("fickle", "4DE2090C806E3323 73434ADA85339B9F AFEC61F3C0C7C51F 2490510945F2F3E3 E92C0A7C04AB7BB0")]
    [InlineData("reformer", "9FDD85DD8CF50CFB D45C2DE812C5151C 383638E75F26703D 54E954464650636C 93C53CA3C9BE2C89")]
    public void TheFirstBetasRulesPlayAsTheyDid(string kind, string prints)
    {
        var i = 0;
        foreach (var print in prints.Split(' '))
        {
            var f = new Fingerprint();
            Assert.Equal(print, f.End(Players.Play(kind, $"print{i++}", f.Step, to: 1906, rules: 1)));
        }
    }
}
