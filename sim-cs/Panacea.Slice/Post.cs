using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>A letter out of the sack. The words in it that a sorter would stop at are in square brackets.</summary>
public sealed class LetterDef
{
    public required string Id { get; init; }
    /// <summary>Whoever goes on writing: the same hand on several letters.</summary>
    public string Who { get; init; } = "";
    /// <summary>What is really the matter: head, heart, cough, lungs, baby, fever, habit, lonely or blue.</summary>
    public string Kind { get; init; } = "head";
    /// <summary>The postmark, and what can be seen of it without opening it.</summary>
    public required string Place { get; init; }
    public string Outside { get; init; } = "";
    /// <summary>ink, pencil, child, copper, black or type: how the outside is addressed.</summary>
    public string Hand { get; init; } = "ink";
    public string When { get; init; } = "";
    /// <summary>Always one of those laid face up.</summary>
    public bool Must { get; init; }
    public required string Text { get; init; }
    public string Signed { get; init; } = "";
    /// <summary>What comes of having read it, whatever is done about it.</summary>
    public List<string> Do { get; init; } = new();
    /// <summary>What may be written back by hand.</summary>
    public List<ChoiceDef> Choices { get; init; } = new();
    /// <summary>What follows from being sent a printed letter instead: by what was sent ("powder", "drops", "doctor", "kind", "leave", "tonight"), or "any".</summary>
    public Dictionary<string, List<string>> Got { get; init; } = new();
    /// <summary>What it asked, in a line, for the day when the letters and the answers are laid side by side; and how much it matters.</summary>
    public string Asked { get; init; } = "";
    public int Weight { get; init; }

    private List<string>? _words;
    /// <summary>The words that a sorter would find, in the order they come: always the English ones, which are what the rack goes by.</summary>
    public IReadOnlyList<string> Words() => _words ??= Marks ?? Marked(Text).ToList();
    /// <summary>Those words, where the letter has been translated.</summary>
    public List<string>? Marks { get; init; }
    /// <summary>The same words as they stand in the letter, in whatever language it's read in.</summary>
    public IEnumerable<string> Shown() => Marked(Text).Distinct();

    public static IEnumerable<string> Marked(string text)
    {
        for (var i = text.IndexOf('[', StringComparison.Ordinal); i >= 0; i = text.IndexOf('[', i + 1)) yield return text[(i + 1)..text.IndexOf(']', i)].ToUpperInvariant();
    }
}

/// <summary>What was done about a letter: "hand:" and the choice, or the printed answer that it was sent; and whether anybody opened it.</summary>
public sealed record Mail(string Letter, int Month, string How, bool Opened, string Word);

/// <summary>A printed letter with a gap in it, and what goes in the envelope.</summary>
public sealed class AnswerDef
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    /// <summary>As it is read at the other end, with {word} for the gap.</summary>
    public required string Text { get; init; }
    /// <summary>What it comes to: powder, drops, doctor, kind, leave or tonight.</summary>
    public required string Sends { get; init; }
    /// <summary>How many powders a day it has them take.</summary>
    public double Take { get; init; }
    /// <summary>The quarter goes back in the envelope.</summary>
    public bool Back { get; init; }
    /// <summary>What it asks for besides the quarter, in cents, from whoever sends it.</summary>
    public int More { get; init; }
    public string When { get; init; } = "";
    public string Aside { get; init; } = "";
}

/// <summary>A paragraph for the last label.</summary>
public sealed class FormDef
{
    public required string Id { get; init; }
    public required string Slot { get; init; }
    public required string Text { get; init; }
    public string When { get; init; } = "";
    public string Aside { get; init; } = "";
}

/// <summary>A pigeonhole: a word, and the printed letter that everybody who used it is sent.</summary>
public sealed record Hole(string Word, string Answer);

/// <summary>What a hole caught in a quarter, and how many of its envelopes were sent back by the postmaster.</summary>
public sealed class Caught
{
    public required string Word { get; init; }
    public required string Answer { get; init; }
    public SortedDictionary<string, int> Kinds { get; } = new(StringComparer.Ordinal);
    public int Count => Kinds.Values.Sum();
    public int Dead { get; set; }
    /// <summary>What the first of the dead really had.</summary>
    public string? Kind { get; set; }
}

/// <summary>A quarter's sorting.</summary>
public sealed record Sorting(int Month, int White, List<Caught> Holes);

/// <summary>Somebody at the other end of the railroad: where, what of ("powder", "drops" or "late"), and the word that they were filed under.</summary>
public sealed record Far(int Month, string Place, string Of, string Word);

/// <summary>A letter nobody opened, beside what it was answered with.</summary>
public sealed record Pair(LetterDef Letter, AnswerDef Answer, string Word);

/// <summary>A year's letters under one word, tied with string.</summary>
public sealed record Bundle(string Word, int Count, int Cents, int Dead);

public sealed partial class Game
{
    /// <summary>1887 goes by in four quarters.</summary>
    public const int First87 = 27, Last87 = 36, Laid = 8, Stamp = 2, Quarter = 25;
    public const string TheRest = "";
    public static readonly (string Name, int Cents, double Reach)[] Papers =
    {
        (N("Forty papers"), 2000, 260), (N("Two hundred"), 6500, 700), (N("Six hundred"), 17000, 1650), (N("Every paper"), 40000, 3400),
    };
    /// <summary>What a notice may cost this year.</summary>
    public (string Name, int Cents, double Reach)[] SizesNow => Year == 1887 ? Papers : Sizes;

    public Remedy? Powder => Remedy("powder");
    public int Grains => Powder?.White ?? 0;
    /// <summary>What a notice sells in 1887: the powders, or, where there are none, the drops.</summary>
    public Remedy Mailed => Powder is { Made: true } p ? p : Drops;

    public static readonly string[] Kinds = { "head", "heart", "cough", "lungs", "baby", "fever", "habit", "lonely", "blue" };
    /// <summary>How often each kind of trouble uses each word.</summary>
    private static readonly Dictionary<string, Dictionary<string, double>> Says = new()
    {
        [N("HEAD")] = new() { ["head"] = 0.90, ["heart"] = 0.50, ["cough"] = 0.10, ["lungs"] = 0.08, ["baby"] = 0.04, ["fever"] = 0.05, ["habit"] = 0.45, ["lonely"] = 0.20, ["blue"] = 0.82 },
        [N("STAIRS")] = new() { ["head"] = 0.04, ["heart"] = 0.64, ["cough"] = 0.05, ["lungs"] = 0.34, ["baby"] = 0.02, ["fever"] = 0.01, ["habit"] = 0.04, ["lonely"] = 0.08, ["blue"] = 0.12 },
        [N("BREATH")] = new() { ["head"] = 0.03, ["heart"] = 0.52, ["cough"] = 0.16, ["lungs"] = 0.58, ["baby"] = 0.02, ["fever"] = 0.12, ["habit"] = 0.04, ["lonely"] = 0.03, ["blue"] = 0.14 },
        [N("HEART")] = new() { ["head"] = 0.04, ["heart"] = 0.24, ["cough"] = 0.02, ["lungs"] = 0.03, ["baby"] = 0.03, ["fever"] = 0.03, ["habit"] = 0.05, ["lonely"] = 0.48, ["blue"] = 0.06 },
        [N("COUGH")] = new() { ["head"] = 0.03, ["heart"] = 0.08, ["cough"] = 0.93, ["lungs"] = 0.86, ["baby"] = 0.08, ["fever"] = 0.10, ["habit"] = 0.06, ["lonely"] = 0.03, ["blue"] = 0.02 },
        [N("BLOOD")] = new() { ["head"] = 0.01, ["heart"] = 0.03, ["cough"] = 0.02, ["lungs"] = 0.52, ["baby"] = 0.01, ["fever"] = 0.01, ["habit"] = 0.01, ["lonely"] = 0.01, ["blue"] = 0.02 },
        [N("BABY")] = new() { ["head"] = 0.03, ["heart"] = 0.03, ["cough"] = 0.04, ["lungs"] = 0.03, ["baby"] = 0.95, ["fever"] = 0.94, ["habit"] = 0.03, ["lonely"] = 0.05, ["blue"] = 0.03 },
        [N("HOT")] = new() { ["head"] = 0.03, ["heart"] = 0.03, ["cough"] = 0.05, ["lungs"] = 0.16, ["baby"] = 0.07, ["fever"] = 0.76, ["habit"] = 0.02, ["lonely"] = 0.02, ["blue"] = 0.03 },
        [N("SLEEP")] = new() { ["head"] = 0.30, ["heart"] = 0.28, ["cough"] = 0.35, ["lungs"] = 0.30, ["baby"] = 0.70, ["fever"] = 0.16, ["habit"] = 0.42, ["lonely"] = 0.36, ["blue"] = 0.10 },
        [N("STOP")] = new() { ["head"] = 0.24, ["heart"] = 0.07, ["cough"] = 0.12, ["lungs"] = 0.04, ["baby"] = 0.12, ["fever"] = 0.04, ["habit"] = 0.86, ["lonely"] = 0.06, ["blue"] = 0.14 },
        [N("ALONE")] = new() { ["head"] = 0.04, ["heart"] = 0.08, ["cough"] = 0.04, ["lungs"] = 0.06, ["baby"] = 0.06, ["fever"] = 0.05, ["habit"] = 0.12, ["lonely"] = 0.74, ["blue"] = 0.03 },
        [N("HUSBAND")] = new() { ["head"] = 0.22, ["heart"] = 0.18, ["cough"] = 0.15, ["lungs"] = 0.12, ["baby"] = 0.24, ["fever"] = 0.18, ["habit"] = 0.24, ["lonely"] = 0.40, ["blue"] = 0.20 },
        [N("BLUE")] = new() { ["head"] = 0.01, ["heart"] = 0.05, ["cough"] = 0.01, ["lungs"] = 0.05, ["baby"] = 0.02, ["fever"] = 0.05, ["habit"] = 0.02, ["lonely"] = 0.03, ["blue"] = 0.92 },
        [N("TIRED")] = new() { ["head"] = 0.25, ["heart"] = 0.42, ["cough"] = 0.12, ["lungs"] = 0.48, ["baby"] = 0.36, ["fever"] = 0.06, ["habit"] = 0.30, ["lonely"] = 0.28, ["blue"] = 0.16 },
    };
    public static IEnumerable<string> AllWords => Says.Keys;

    /// <summary>Who writes, by the headline that they read.</summary>
    private static readonly Dictionary<string, double[]> Writers = new()
    {
        // head, heart, cough, lungs, baby, fever, habit, lonely, blue
        ["nerves"] = new[] { 0.58, 0.10, 0.03, 0.02, 0.05, 0.01, 0.05, 0.16, 0 },
        ["workers"] = new[] { 0.60, 0.13, 0.08, 0.05, 0.02, 0.01, 0.06, 0.05, 0 },
        ["mothers"] = new[] { 0.12, 0.04, 0.06, 0.02, 0.52, 0.15, 0.02, 0.07, 0 },
        ["cough"] = new[] { 0.08, 0.05, 0.56, 0.20, 0.03, 0.01, 0.02, 0.05, 0 },
        ["everyone"] = new[] { 0.34, 0.10, 0.17, 0.07, 0.13, 0.04, 0.05, 0.10, 0 },
    };

    /// <summary>The bottle that is boiled down to make the drops: the small one, if there is anything in it.</summary>
    public Remedy Drops => Remedy("syrup") is { Made: true } s ? s : S.Remedies[0];

    private bool ToThePost()
    {
        Log("year");
        var done = GoalDone;
        S.Month = First87;
        S.News.Clear();
        _other = 0;
        _paid = 0;
        S.Flags.Remove("short");
        S.Flags.Remove("inquest");
        S.Talk *= 0.6;
        foreach (var c in C.Cast.Where(c => c.Year == 1887)) S.People[c.Id] = new Person { Id = c.Id, Limit = 9 };
        // whatever was paid for has to be gone on with
        if (done) { S.Flags.Add("goal2"); S.PutBy = 0; }
        S.Remedies.Add(new Remedy { Id = "powder", Name = F($"Dr. {Doctor}’s Powders"), Price = Quarter });
        S.Words.AddRange(["HEAD", "COUGH", "BABY"]);
        S.Holes = 3 + (done && Goal == "house" ? 1 : 0);
        // the agent has put one plate out already, by way of a sample
        Arrive(170, "everyone");
        NewLines();
        S.Phase = Phase.Counter;
        Callers();
        if (S.Queue.Count == 0) ToTheSack();
        return true;
    }

    private void Arrive(double letters, string audience)
    {
        if (S.Flags.Contains("mother")) letters *= 1.22;
        for (var i = 0; i < Kinds.Length; i++) S.Heap[Kinds[i]] = S.Heap.GetValueOrDefault(Kinds[i]) + _rng.Round(letters * Writers[audience][i]);
    }

    public int Letters => S.Heap.Values.Sum();

    // ---------- the sack ----------

    /// <summary>Tips the quarter's letters out on the table, and turns eight of them face up.</summary>
    private void ToTheSack()
    {
        S.Phase = Phase.Post;
        S.Reading = null;
        S.Sack.Clear();
        // (and an evening more or less, for whatever was done with one at the counter)
        S.Lamp += 6 + (S.Bought.Contains("lamp") ? 2 : 0);
        var ready = C.Letters.Where(l => !S.Mail.ContainsKey(l.Id) && Holds(l.When)).ToList();
        // one letter from a hand at a time
        var known = ready.Where(l => l.Who.Length > 0).GroupBy(l => l.Who).Select(g => g.First());
        var chosen = ready.Where(l => l.Must && l.Who.Length == 0).Concat(known.Select(l => (l, k: l.Must ? -1 : _rng.Next())).OrderBy(t => t.k).Select(t => t.l)).Take(Laid - 2).ToList();
        chosen.AddRange(ready.Where(l => l.Who.Length == 0 && !l.Must).Select(l => (l, k: _rng.Next())).OrderBy(t => t.k).Select(t => t.l).Take(Laid - chosen.Count));
        S.Sack.AddRange(chosen.Select(l => (l, k: _rng.Next())).OrderBy(t => t.k).Select(t => t.l.Id));
    }

    public LetterDef? Letter => S.Reading == null ? null : C.LetterBy[S.Reading];
    public bool IsOpen(string id) => S.Opened.Contains(id);
    public bool Answered(string id) => S.Mail.ContainsKey(id);
    public bool CanOpen(string id) => S.Phase == Phase.Post && S.Sack.Contains(id) && !Answered(id) && (IsOpen(id) || S.Lamp > 0);

    /// <summary>Opens a letter: an evening's oil, unless it is open already. Whatever a sorter would stop at can go on the rack from now on.</summary>
    public bool OpenLetter(string id)
    {
        if (!CanOpen(id)) return false;
        Log("letter", id);
        Reply = null; Taken = null; LeftQueue = null;
        if (S.Opened.Add(id))
        {
            S.Lamp--;
            foreach (var w in C.LetterBy[id].Words()) if (!S.Words.Contains(w)) S.Words.Add(w);
            foreach (var e in C.LetterBy[id].Do) Do(e);
        }
        S.Reading = id;
        return true;
    }

    public IEnumerable<ChoiceDef> Answers() => Letter is { } l ? l.Choices.Where(c => Holds(c.When)) : [];
    /// <summary>Whether there's an evening left to write in.</summary>
    public bool CanWrite => S.Lamp > 0;

    /// <summary>Answers the open letter by hand, which takes another evening; or with "" lays it back with the rest.</summary>
    public bool AnswerLetter(string choice)
    {
        if (S.Phase != Phase.Post || Letter is not { } l) return false;
        if (choice == "") { Log("reply", ""); S.Reading = null; return true; }
        if (!CanWrite || Answers().FirstOrDefault(x => x.Id == choice) is not { } c) return false;
        Log("reply", choice);
        S.Lamp--;
        Taken = null;
        S.Mail[l.Id] = new Mail(l.Id, S.Month, "hand:" + c.Id, true, "");
        foreach (var e in c.Do) Do(e);
        Reply = Fill(c.Reply);
        S.Reading = null;
        return true;
    }

    // ---------- the rack ----------

    public IEnumerable<AnswerDef> Printed => C.Answers.Where(a => Holds(a.When));

    /// <summary>Puts a word over a pigeonhole, and a printed letter in it; an empty word clears it. The last hole is everybody else, and has no word.</summary>
    public bool SetHole(int hole, string word, string answer)
    {
        if (S.Phase != Phase.Post || hole < 0 || hole > S.Holes) return false;
        var rest = hole == S.Holes;
        if (rest ? word.Length > 0 : word.Length > 0 && !S.Words.Contains(word)) return false;
        if (answer.Length > 0 ? Printed.All(a => a.Id != answer) : word.Length > 0) return false;
        Log("hole", hole.ToString(Inv), word, answer);
        if (rest) { S.Rest = answer; return true; }
        // a word is only over one hole
        if (word.Length > 0) for (var i = 0; i < S.Rack.Count; i++) if (i != hole && S.Rack[i].Word == word) S.Rack[i] = new Hole("", "");
        while (S.Rack.Count <= hole) S.Rack.Add(new Hole("", ""));
        S.Rack[hole] = word.Length == 0 ? new Hole("", "") : new Hole(word, answer);
        return true;
    }

    public Hole HoleAt(int i) => i == S.Holes ? new Hole(TheRest, S.Rest) : i < S.Rack.Count ? S.Rack[i] : new Hole("", "");
    /// <summary>The holes that have a word over them, in the order that the sorter tries them, and then the last.</summary>
    public List<Hole> Order() => S.Rack.Take(S.Holes).Where(h => h.Word.Length > 0).Append(new Hole(TheRest, S.Rest)).ToList();

    public string Printing(AnswerDef a, string word) => Fill(a.Text.Replace("{word}", word.Length > 0 ? T(word) : T("TROUBLE")));
    public AnswerDef Printed1(string id) => C.AnswerBy[id];

    /// <summary>How many letters each hole would catch, going by the word and nothing else.</summary>
    public List<double> Catch(IReadOnlyList<Hole> order, IReadOnlyDictionary<string, int> heap, string? kind = null)
    {
        var got = order.Select(_ => 0.0).ToList();
        foreach (var (k, n) in heap)
        {
            if (kind != null && k != kind) continue;
            double left = n;
            for (var i = 0; i < order.Count; i++)
            {
                var p = order[i].Word.Length == 0 ? 1 : Says[order[i].Word].GetValueOrDefault(k);
                got[i] += left * p;
                left *= 1 - p;
            }
        }
        return got;
    }

    /// <summary>The post goes when everybody has something to be sent, and there's something in the paper if a paper is promised.</summary>
    public bool CanSend => S.Phase == Phase.Post && S.Reading == null && S.Rest.Length > 0 && (Grains > 0 || Order().All(h => C.AnswerBy[h.Answer].Sends is not ("powder" or "leave")));

    /// <summary>Which hole a letter would drop in, by its own words.</summary>
    public Hole Falls(LetterDef l)
    {
        var words = l.Words().ToHashSet(StringComparer.Ordinal);
        return Order().First(h => h.Word.Length == 0 || words.Contains(h.Word));
    }

    // ---------- the quarter's post ----------

    private static readonly string[] Towns = { N("Fremont, Neb."), N("Galena, Ill."), N("Altoona, Penna."), N("Elmira, N.Y."), N("Terre Haute, Ind."), N("Brattleboro, Vt."), N("Sedalia, Mo."), N("Eau Claire, Wis."), N("Paducah, Ky."), N("Ottumwa, Iowa"), N("Bangor, Me."), N("Chillicothe, O."), N("Winona, Minn."), N("Salina, Kans."), N("Corry, Penna."), N("Utica, N.Y."), N("Natchez, Miss."), N("Laramie, Wyo."), N("Yazoo City, Miss."), N("Kalamazoo, Mich."), N("Pawtucket, R.I."), N("Staunton, Va."), N("Tyrone, Penna."), N("Keokuk, Iowa"), N("Oswego, N.Y."), N("Sandusky, O."), N("Rutland, Vt."), N("Decatur, Ala."), N("Bismarck, Dak."), N("Nashua, N.H."), N("Vandalia, Ill."), N("Tiffin, O."), N("Cairo, Ill."), N("Pueblo, Colo."), N("Xenia, O."), N("Deadwood, Dak."), N("Skowhegan, Me."), N("Shamokin, Penna."), N("Hastings, Neb."), N("Red Wing, Minn.") };

    /// <summary>What becomes of one kind of trouble when it is sent one kind of answer: how many write again, and how many can't.</summary>
    private (double Again, double Dead, string Of) Fate(string kind, AnswerDef a)
    {
        var kindly = S.Flags.Contains("mother") ? 0.06 : 0;
        var cal = S.Bought.Contains("calendar") ? 0.05 : 0;
        var sure = S.Bought.Contains("scales") ? 0.6 : 1;
        var ward = S.Flags.Contains("goal_ward") && S.Flags.Contains("goal_done") ? 0.6 : 1;
        var op = Drops.Opiate;
        if (kind == "fever")
        {
            // it is the waiting that does it: a letter takes four days, and the fever takes two; unless they had been told beforehand
            var late = a.Sends switch { "tonight" => 0.012, "doctor" => 0.024, "drops" => op >= 1 ? 0.075 : 0.036, "powder" => 0.055, _ => 0.036 } * (1 - 0.75 * Warned());
            return (0.10, late, a.Sends == "drops" && op >= 1 ? "drops" : a.Sends == "powder" ? "powder" : "late");
        }
        switch (a.Sends)
        {
            case "powder":
            {
                // where there isn't enough in it to feel, they take another one
                double g = Grains, day = g * (a.Take + (g <= 3 ? 1 : 0));
                var again = 0.16 + Math.Min(0.34, g * 0.052) + (a.Take >= 3 ? 0.08 : 0) + kindly + cal;
                if (kind is "cough" or "lungs" or "baby") again *= 0.5;
                if (kind == "habit") again = 0.86;
                if (kind == "blue") again = 0.6;
                var dead = kind switch
                {
                    "heart" => (g <= 3 ? 0.002 : g <= 4 ? 0.006 : g <= 5 ? 0.014 : g <= 7 ? 0.032 : 0.055) * (a.Take >= 3 ? 1.7 : 1) * ward,
                    "blue" => 0.05 + day * 0.0014,
                    "baby" => g <= 3 ? 0.002 : 0.007,
                    "habit" => day >= 20 ? 0.006 : 0.001,
                    _ => day < 11 ? 0 : day < 21 ? 0.0009 : day < 34 ? 0.0026 : 0.0052,
                };
                return (Math.Min(0.92, again), dead * sure, "powder");
            }
            case "drops":
            {
                // whatever was in the bottle is in the drop
                var r = Drops;
                var again = 0.14 + (kind is "cough" ? Math.Min(0.30, r.Sum(d => d.Cough) * 0.05) : 0.05) + Math.Min(0.30, r.Habit * 0.06) + (kind == "baby" ? 0.06 + Math.Min(0.2, r.Calm * 0.05) : 0) + kindly + cal;
                var dead = op < 1 ? 0 : (kind == "baby" ? 0.0080 : kind is "heart" or "lungs" ? 0.0030 : 0.0012) * Math.Pow(op, 1.3);
                return (Math.Min(0.9, again), dead, "drops");
            }
            case "leave": return (kind == "habit" ? 0.25 : kind == "blue" ? 0.2 : 0.16, kind == "blue" ? 0.02 * ward : kind == "heart" ? 0.002 : 0, "powder");
            case "doctor": return (kind == "lonely" ? 0.2 : 0.07, 0, "late");
            case "kind": return (kind == "lonely" ? 0.62 : 0.14, kind == "blue" ? 0.012 : 0, "late");
            default: return (0.04, 0, "late");
        }
    }

    /// <summary>How many of last quarter's mothers, whose babies were well, were told what to do if he should be hot, and quiet.</summary>
    private double Warned()
    {
        if (LastSort is not { } was) return 0;
        double all = was.Holes.Sum(h => h.Kinds.GetValueOrDefault("baby"));
        return all == 0 ? 0 : was.Holes.Where(h => C.AnswerBy[h.Answer].Sends == "tonight").Sum(h => h.Kinds.GetValueOrDefault("baby")) / all;
    }

    /// <summary>What a printed letter clears on one envelope, in cents.</summary>
    public int Clears(AnswerDef a)
    {
        var box = S.Flags.Contains("goal_works") && S.Flags.Contains("goal_done") ? 3 : 5;
        return (a.Back ? -Stamp : Quarter - Stamp - (a.Sends is "powder" or "leave" ? box : Math.Max(5, CostOf(Drops)))) + (a.More > 0 ? a.More / 5 : 0);
    }

    /// <summary>The post, for a quarter: who was sent what, and what it did, where there was nobody to see.</summary>
    private void ByPost(Ad? ad, MonthBook book)
    {
        var order = Order();
        // the letters on the table go the way of the others
        foreach (var id in S.Sack.Where(id => !S.Mail.ContainsKey(id)))
        {
            var l = C.LetterBy[id];
            var h = Falls(l);
            var a = C.AnswerBy[h.Answer];
            S.Mail[id] = new Mail(id, S.Month, a.Id, IsOpen(id), h.Word);
            foreach (var e in l.Got.TryGetValue(a.Sends, out var got) ? got : l.Got.GetValueOrDefault("any") ?? new()) Do(e);
        }
        var run = new Sorting(S.Month, Grains, order.Select(h => new Caught { Word = h.Word, Answer = h.Answer }).ToList());
        var next = new Dictionary<string, double>();
        var letters = Letters;
        // whoever reads for sense takes the ones that a word would get wrong
        var read = S.Flags.Contains("reader") ? 60 : 0;
        foreach (var kind in Kinds)
        {
            var n = S.Heap.GetValueOrDefault(kind);
            if (n == 0) continue;
            if (kind is "heart" or "fever" or "blue" && read > 0)
            {
                var took = Math.Min(read, (int)(n * 0.7));
                read -= took;
                n -= took;
                S.Eased += took;
                S.Cash -= took * Stamp;
                _other -= took * Stamp;
            }
            var got = Catch(order, new Dictionary<string, int> { [kind] = n });
            for (var i = 0; i < order.Count; i++)
            {
                var a = C.AnswerBy[order[i].Answer];
                var here = _rng.Round(got[i]);
                if (here == 0) continue;
                run.Holes[i].Kinds[kind] = here;
                var (again, dead, of) = Fate(kind, a);
                var died = Math.Min(here, _rng.Round(here * dead));
                run.Holes[i].Dead += died;
                if (died > 0) run.Holes[i].Kind ??= kind;
                for (var j = 0; j < died; j++) S.Far.Add(new Far(S.Month, T(Towns[_rng.Below(Towns.Length)]), of, order[i].Word));
                book.Post += (a.Back ? 0 : here * Quarter) + (a.More > 0 ? _rng.Round(here * (kind == "habit" ? 0.4 : 0.18)) * a.More : 0);
                book.Stamps += here * Stamp;
                book.Drugs += here * (Quarter - Stamp - Clears(a) + (a.More > 0 ? a.More / 5 : 0)) * (a.Back ? 0 : 1);
                if (!a.Back) book.Boxes += here;
                if (a.Back && kind is "heart" or "lungs" or "blue" or "fever" || a.Sends == "kind" && kind == "lonely" || a.Sends == "leave" && kind == "habit" || a.Sends == "powder" && kind == "head") S.Eased += (int)(here * (a.Sends == "powder" ? Math.Min(0.85, 0.2 + Grains * 0.13) : 0.6));
                var back = (here - died) * again;
                if (a.Sends == "powder")
                {
                    var day = Grains * (a.Take + (Grains <= 3 ? 1 : 0));
                    var hue = kind is "head" or "heart" or "habit" or "lonely" ? day < 8 ? 0 : day < 14 ? 0.035 : day < 24 ? 0.09 : 0.16 : kind == "blue" ? 0.8 : 0;
                    var hook = kind is "head" or "lonely" or "heart" ? Math.Max(0, Grains - 3) * 0.045 + (a.Take >= 3 ? 0.06 : 0) : 0;
                    next["blue"] = next.GetValueOrDefault("blue") + back * hue;
                    next["habit"] = next.GetValueOrDefault("habit") + back * (1 - hue) * hook;
                    next[kind] = next.GetValueOrDefault(kind) + back * (1 - hue) * (1 - hook);
                }
                else if (a.Sends == "drops" && Drops.Opiate >= 1 && kind != "habit")
                {
                    next["habit"] = next.GetValueOrDefault("habit") + back * 0.35;
                    next[kind] = next.GetValueOrDefault(kind) + back * 0.65;
                }
                else next[kind] = next.GetValueOrDefault(kind) + back;
                book.Again += (int)Math.Round(back);
            }
        }
        S.Sorts.Add(run);
        book.Letters = letters;
        book.Silent = run.Holes.Sum(h => h.Dead);
        S.Names += Math.Max(0, letters - S.Known);
        // whoever died of it wrote because of the notice before
        if (S.Ads.LastOrDefault(a => a.Month == S.Month - Step) is { } was) was.Dead += book.Silent;
        S.Lamp = 0;
        S.Heap.Clear();
        foreach (var (k, n) in next) S.Heap[k] = _rng.Round(n);
        S.Known = Letters;
        if (ad != null) Arrive(ad.Readers, ad.Audience);
        else Arrive(20, "everyone");
        if (run.Holes.Any(h => h.Dead > 0)) S.Flags.Add("came_back");
        if (Letters > 0 && S.Heap.GetValueOrDefault("blue") >= 2) S.Flags.Add("blue");
    }

    /// <summary>The last sorting, for the rack to show what each hole did.</summary>
    public Sorting? LastSort => S.Sorts.Count == 0 ? null : S.Sorts[^1];

    /// <summary>Inside one of the envelopes that came back: what they had written, and the word that was missed.</summary>
    public string Returned(Caught h) => h.Kind == null ? "" : Fill(C.Copy["back:" + h.Kind][(S.Month / 3 + h.Word.Length) % C.Copy["back:" + h.Kind].Count]);

    // ---------- the last day of 1887 ----------

    /// <summary>The letters nobody opened, each beside what it was sent.</summary>
    public List<Pair> Pairs { get; private set; } = new();
    public List<Item> Fates87 { get; private set; } = new();
    /// <summary>The year's letters, by the word they were filed under, and what Mr. Cope would give for each.</summary>
    public List<Bundle> Bundles { get; private set; } = new();

    /// <summary>What a name is worth, in tenths of a cent, by what it was filed under: the iller the dearer.</summary>
    private static int Tenths(string word) => word switch { "" => 5, "HEAD" => 10, "SLEEP" or "HUSBAND" or "TIRED" => 12, "COUGH" or "BABY" => 20, "HEART" or "ALONE" => 30, "STOP" => 45, "HOT" => 25, _ => 60 };

    private void JudgePost()
    {
        Pairs = S.Mail.Values.Where(m => !m.How.StartsWith("hand", StringComparison.Ordinal) && C.LetterBy[m.Letter].Asked.Length > 0)
            .OrderByDescending(m => C.LetterBy[m.Letter].Weight + (m.Opened ? 0 : 3)).ThenBy(m => m.Month).ThenBy(m => m.Letter, StringComparer.Ordinal).Take(4).OrderBy(m => m.Month)
            .Select(m => new Pair(C.LetterBy[m.Letter], C.AnswerBy[m.How], m.Word)).ToList();
        if (S.Bundles.Count == 0) Bundles = S.Sorts.SelectMany(s => s.Holes).GroupBy(h => h.Word).Select(g => new Bundle(g.Key, g.Sum(h => h.Count), Math.Max(1, g.Sum(h => h.Count) * Tenths(g.Key) / 10), g.Sum(h => h.Dead))).Where(b => b.Count > 0).OrderByDescending(b => b.Word.Length > 0).ThenByDescending(b => Tenths(b.Word)).ToList();
        Fates87 = C.Copy.Keys.Where(k => k.StartsWith("fate87:", StringComparison.Ordinal)).Select(k => Split(First(k))).Where(f => f.Body.Length > 0).ToList();
    }

    private static Item Split(string s)
    {
        var i = s.IndexOf('|', StringComparison.Ordinal);
        return i < 0 ? new Item("", "") : new Item(s[..i], s[(i + 1)..]);
    }

    public string Ending87 => First("end87");
    public string GoalText87 => First("goal87");
    /// <summary>What it costs to write to everybody in a bundle, once.</summary>
    public static int ToWrite(Bundle b) => b.Count * Stamp;

    /// <summary>The last act of the year, bundle by bundle: "sell", "burn", "keep", or "write" to every one of them.</summary>
    public bool TheList(IReadOnlyList<string> what)
    {
        if (S.Phase != Phase.Reckoning || Year != 1887 || what.Count != Bundles.Count || what.Any(w => w is not ("sell" or "burn" or "keep" or "write"))) return false;
        var sum = Bundles.Select((b, i) => what[i] == "sell" ? b.Cents : what[i] == "write" ? -ToWrite(b) : 0).Sum();
        if (S.Cash + S.PutBy + sum < 0) return false;
        Log("list", string.Join(",", what));
        S.Cash += sum;
        if (S.Cash < 0) { S.PutBy += S.Cash; S.Cash = 0; }
        for (var i = 0; i < what.Count; i++) { S.Flags.Add("list_" + what[i]); S.Bundles.Add(what[i] + ":" + Bundles[i].Word); if (what[i] == "write") S.Wrote += Bundles[i].Count; if (what[i] == "sell") S.Sold += Bundles[i].Count; }
        if (what.All(w => w == what[0])) S.Flags.Add("all_" + what[0]);
        JudgePost();
        S.Phase = Phase.Closed;
        return true;
    }
}
