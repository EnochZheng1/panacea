using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>What a bottle does to one of three people: in words, as ever; and how many of the four boxes it fills.</summary>
public sealed record BodyLine(string Id, string Name, string Says, int Steps);

/// <summary>What a bottle's good for: how much of it there is, as a part of the bar, and where the mark is for its being the right one. Mark is nought if it could never be.</summary>
public sealed record GoodFor(string Id, string Name, double Has, double MarkAt, bool Right, string Note);

/// <summary>The back room, for the pours that are in the glass now.</summary>
public sealed record Bench(List<BodyLine> Bodies, List<GoodFor> Good, int Cost, int Price, int Clears, string Costs, double Expected, string Risk, bool Risky, int Again, string AgainWords, string AgainWhy);

/// <summary>A line in the case: about how many it would bring, with what else is in the frame; its tickets; and its note.</summary>
public sealed record Slug(string Id, string Kind, string Text, int About, string AboutWords, int Used, bool In, List<Chip> Chips, string Note);

/// <summary>A size of notice: what it costs, about how many it'd bring, what's cleared on it by the month's end, the sum in words, and why it's shut, if it is.</summary>
public sealed record SizeOf(int Size, string Name, int Cents, int About, int Clears, string Words, string Sum, string Shut);

/// <summary>The copy desk: what the notice will do as it stands, or why it can't go.</summary>
public sealed record Desk(string Audience, int About, string Crowd, int Back, string BackWords, int Costs, int Brings, string Sum, int Belief, string BeliefWords, List<Chip> Why, bool Whole, bool AllSo, string So, List<Chip> Does, string Says, string? Shut);

/// <summary>The scales: for so many grains, what one paper does.</summary>
public sealed record ScalesView(int Stops, string StopsWords, int Again, string AgainWords, double Hearts, string HeartsWords, string Unknown);

/// <summary>A pigeonhole: what it would catch, with this word and this letter, before it's put up; what it clears, in all; and its tickets.</summary>
public sealed record HoleView(int Hole, string Word, string Answer, int Catch, int ClearsEach, int Clears, string Words, List<Chip> Chips);
/// <summary>The whole of the rack: letters, what they clear, less the rent, and the holes.</summary>
public sealed record RackView(int Letters, int Clears, string Words, List<HoleView> Holes);

public sealed partial class Game
{
    // ---------- the back room ----------

    /// <summary>What a sale has to do to be the right one, for each thing that people come in with: the least of it, and the mark on the bar.</summary>
    private static readonly (string Id, string Name, double Mark, double Full, string Least)[] Troubled =
    {
        ("cough", N("A cough"), 3, 6.4, N("Two pours of horehound will do it.")),
        ("stomach", N("A stomach"), 3, 6.4, N("Two pours of bitter root will do it.")),
        ("pain", N("A pain"), 2.4, 6, N("Three pours of bitter root, and two of spirit.")),
        ("nerves", N("Nerves"), 3.4, 8, N("Three pours of spirit will do it.")),
        ("teething", N("Teething"), 3, 6, N("Three pours of syrup, and no spirit.")),
    };

    private static double Eases(string trouble, Remedy r) => trouble switch
    {
        "cough" or "consumption" => r.Sum(d => d.Cough),
        "stomach" => r.Sum(d => d.Stomach),
        "pain" => r.Calm + r.Sum(d => d.Stomach) * 0.4,
        "nerves" => r.Has("spirit") ? r.Calm + r.Lift : 0,
        "teething" => r.Has("spirit") ? 0 : r.Sum(d => d.Sweet),
        _ => 0,
    };

    /// <summary>A bottle with these pours in it, that isn't on the shelf yet.</summary>
    private Remedy Tried(string id, IReadOnlyDictionary<string, int> pours) =>
        new() { Id = id, Name = Remedy(id)?.Name ?? "", Price = Remedy(id)?.Price ?? 50, Pours = new(pours.Where(p => p.Value > 0).ToDictionary(p => p.Key, p => p.Value), StringComparer.Ordinal) };

    /// <summary>The notice that a month like this one would have in it: whatever's in the frame; or else, of this size, the best that there is to print of what's on the shelf.</summary>
    private Copy? Usual(Remedy? instead)
    {
        var made = S.Remedies.Select(r => instead != null && r.Id == instead.Id ? instead : r).Where(r => r.Made && !r.Powder).ToList();
        if (made.Count == 0 || Year > 1886) return null;
        var on = made.FirstOrDefault(r => r.Id == S.Ads.LastOrDefault()?.Remedy) ?? instead ?? made[0];
        List<LineDef> heads = Lines("headline").ToList(), claims = Lines("claim").ToList();
        if (heads.Count == 0 || claims.Count == 0) return null;
        // (the words first, and then the promise: nobody tries every one of them with every other)
        var head = heads.MaxBy(h => Weigh(on, h, null, null) is var w ? w.Belief * Season(w.Audience) : 0)!;
        var claim = claims.MaxBy(k => Weigh(on, head, k, null).Belief)!;
        return new(on.Id, head.Id, claim.Id, null, LastSize);
    }

    /// <summary>The size of the last notice, or a column, or whatever there's the money for: what the desk has out to begin with.</summary>
    public int LastSize => Math.Min(S.Ads.LastOrDefault(a => YearOf(a.Month) == Year)?.Size ?? 1, Enumerable.Range(0, SizesNow.Length).Last(CanAfford));

    /// <summary>The bottle that was in the last notice, if it's still made; or else the first on the shelf: what the desk has out to begin with.</summary>
    public string LastRemedy => S.Remedies.FirstOrDefault(r => r.Made && !r.Powder && r.Id == S.Ads.LastOrDefault()?.Remedy)?.Id ?? "panacea";

    /// <summary>What the pours in the glass would do: to people, to the till, and to whether anybody comes back for it. The bottles are all of those that the month will sell, by the look of it: with a notice, if one's given, or else with such a one as there usually is.</summary>
    public Bench BenchFor(string remedy, IReadOnlyDictionary<string, int> pours, Copy? notice = null)
    {
        var r = Tried(remedy, pours);
        var (man, frail, infant) = Does(r);
        int Boxes(string frame) => Steps(frame, r.Opiate, 0);
        var bodies = new List<BodyLine> { new("grown", T("A grown man"), man, Boxes("grown")), new("frail", T("Somebody frail"), frail, Boxes("frail")), new("infant", T("An infant"), infant, Boxes("infant")) };
        var strong = r.Has("laudanum") || r.Has("coca");
        var good = Troubled.Select(t => new GoodFor(t.Id, T(t.Name), Math.Clamp(Eases(t.Id, r) / t.Full, 0, 1), t.Mark / t.Full, !strong && Eases(t.Id, r) >= t.Mark, strong ? T("With opium or coca in it, it’s never the right one.") : T(t.Least))).ToList();
        var cost = r.Made ? CostOf(r) : 0;
        var month = Foretell(notice ?? Usual(r), r);
        // (and those who are in the shop already)
        var (bottles, expected) = (month.Bottles + _handed.Count, month.Deaths);
        var audience = r.Id == "syrup" ? "mothers" : "everyone";
        double relief = Helped(r, audience), habit = Hooked(r);
        var again = r.Made ? (int)Math.Round(100 * Math.Max(0.1, Keeps(r, audience) - 0.12)) : 0;
        var why = !r.Made ? "" : habit > 0.08 && habit >= relief ? T("They can’t leave it off.") : relief * 100 >= (Hard ? 5 : 16) ? r.Narcotic || !Hard ? T("It does something for them.") : T("It does something for them. Some of them are well of it, and don’t need any more.") : T("It doesn’t do much, and they notice.");
        return new(bodies, good, cost, r.Price, r.Price - cost, !r.Made ? "" : F($"It costs {Cents(cost)} to fill, and sells for {Cents(r.Price)}. You clear {Cents(r.Price - cost)}."), expected, r.Made ? RiskOf(bottles, expected) : "", expected >= RiskyAt,
            again, r.Made ? F($"Of ten who try it, about {Count((int)Math.Round(again / 10.0))} come back.") : "", why);
    }

    // ---------- the copy desk ----------

    /// <summary>To the nearest that anybody could guess.</summary>
    private static int Guess(double n) => n < 0.5 ? 0 : (int)(Math.Round(n / (n < 20 ? 1 : n < 200 ? 5 : 50), MidpointRounding.AwayFromZero) * (n < 20 ? 1 : n < 200 ? 5 : 50));

    /// <summary>As well believed as a notice is ever likely to be. The desk's hundred is this many of the rules' hundreds.</summary>
    private const double BelievedMost = 1.5;

    private Remedy? OnDesk(string remedy) => Year == 1887 ? Mailed : Remedy(remedy);

    /// <summary>Everything in one of the cases ("headline", "claim", "quote"), the one that would bring the most people first, given what else is in the frame.</summary>
    public List<Slug> Slugs(string kind, string remedy, string? headline, string? claim, string? quote, int size)
    {
        var r = OnDesk(remedy);
        if (r == null) return [];
        LineDef? L(string? id) => id == null ? null : C.LineBy[id];
        // (by post it isn't how many there are, but what's cleared on them: some are sent back their own quarter)
        var post = Year == 1887;
        var l = new List<(Slug Slug, double N)>();
        foreach (var line in Lines(kind))
        {
            var (h, k, q) = (kind == "headline" ? line : L(headline), kind == "claim" ? line : L(claim), kind == "quote" ? line : L(quote));
            var (audience, _, _, belief, _, _) = Weigh(r, h, k, q);
            var n = Crowd(size, belief, audience);
            var used = Uses(line.Id);
            var chips = new List<Chip>();
            if (kind == "headline")
            {
                chips.Add(new("heads", Crowds(audience), ChipLook.Certain, First1("reads:" + audience)));
                if (Season(audience) > 1) chips.Add(new("", T("their season"), ChipLook.Certain, T("There are more of them to be had at this time of year.")));
                else if (Season(audience) < 0.7) chips.Add(new("", T("not their season"), ChipLook.Likely, T("There are about half as many to be had at this time of year.")));
            }
            var so = kind == "quote" ? !(LieOf(line, r) || Past(line)) : !Untrue(line, r);
            if (kind != "headline" || !so) chips.Add(ChipOf(new(Stat.Truth, "", so ? 1 : 0)) with { Note = so ? "" : kind == "quote" ? Fill(Amiss(line)) : Fill(line.Aside) });
            if (kind == "claim" && line.Bold > 0) chips.Add(new("speech", new string('!', line.Bold), ChipLook.Certain, T("The larger it is, the more believe it, and the more is said.")));
            if (kind == "quote" && h != null && line.Audience == audience) chips.Add(new("", T("their own sort"), ChipLook.Certain, T("Whoever said it is one of the people that it’s to.")));
            chips.Add(used == 0 ? new("", T("new"), ChipLook.Certain, T("Not printed yet.")) : new("", used == 1 ? T("printed once") : used == 2 ? T("printed twice") : F($"printed {Count(used)} times"), ChipLook.Likely, kind == "headline" ? T("Each time, a fifth fewer stop to read it.") : kind == "claim" ? T("Each time, a tenth fewer believe it.") : T("Each time, it does less than half as much.")));
            l.Add((new(line.Id, kind, LineText(line), Guess(n), Year == 1887 ? F($"{Guess(n):#,0} letters") : F($"{Guess(n)} people"), used, line.Id == headline || line.Id == claim || line.Id == quote, chips, line.Signed), post ? n * Each(r, audience) : n));
        }
        return l.OrderByDescending(x => x.N).ThenBy(x => x.Slug.Used).Select(x => x.Slug).ToList();
    }
    private string First1(string key) => C.Copy.TryGetValue(key, out var v) ? Fill(v[0]) : "";

    private static string Crowds(string audience) => audience switch { "mothers" => T("mothers"), "workers" => T("workers"), "nerves" => T("nerves"), "cough" => T("coughs"), _ => T("everyone") };

    /// <summary>What a notice clears for each person that it brings, on the average.</summary>
    internal double Each(Remedy r, string audience)
    {
        if (Year != 1887) return r.Price - CostOf(r);
        // by the holes that such letters would drop into
        var order = Order().Where(h => h.Answer.Length > 0).ToList();
        if (order.Count == 0) return 0;
        var heap = Kinds.Select((k, i) => (k, n: (int)Math.Round(1000 * Writers[audience][i]))).ToDictionary(x => x.k, x => x.n);
        var got = Catch(order, heap);
        return got.Sum() <= 0 ? 0 : order.Select((h, i) => got[i] * Clears(C.AnswerBy[h.Answer])).Sum() / got.Sum();
    }

    public SizeOf SizeOfIt(int size, string remedy, string? headline, string? claim, string? quote)
    {
        var (name, cents, _) = SizesNow[size];
        var r = OnDesk(remedy);
        var shut = CanAfford(size) ? "" : F($"There’s {Money(S.Cash)} in the till.");
        if (r == null) return new(size, T(name), cents, 0, 0, "", "", shut);
        var (audience, _, _, belief, _, _) = Weigh(r, headline == null ? null : C.LineBy[headline], claim == null ? null : C.LineBy[claim], quote == null ? null : C.LineBy[quote]);
        var n = Crowd(size, belief, audience);
        var clears = (int)Math.Round(n * Each(r, audience)) - cents;
        return new(size, T(name), cents, Guess(n), clears, F($"about {Guess(n):#,0}"), F($"About {Cents(clears + cents)}, less {Cents(cents)}: {Signed(clears)}."), shut);
    }

    /// <summary>What the notice will do as it stands, with whatever's in the frame: a part of it, or the whole. Shut says why it can't go to press, if it can't.</summary>
    public Desk DeskFor(string remedy, string? headline, string? claim, string? quote, int size)
    {
        var r = OnDesk(remedy);
        var post = Year == 1887;
        LineDef? h = headline == null ? null : C.LineBy[headline], k = claim == null ? null : C.LineBy[claim], q = quote == null ? null : C.LineBy[quote];
        var whole = h != null && k != null && r != null;
        var walk = Foretell(null);
        string? shut = r is not { Made: true } ? T("There’s nothing in that bottle.") : h == null ? T("There’s no headline yet.") : k == null ? T("There’s no promise yet.") : !CanAfford(size) ? F($"There’s {Money(S.Cash)} in the till, and this is {Money(SizesNow[size].Cents)}.") : null;
        if (r == null || h == null && k == null)
            return new("everyone", 0, post ? T("NOBODY WRITES") : T("NOBODY READS IT"), 0, "", 0, 0, "", 0, "", [], false, true, "", [], post ? "" : F($"With nothing in the paper, only whoever’s passing: about {Guess(walk.Passing)}."), shut);
        var (audience, lie, quoteLie, belief, worn, parts) = Weigh(r, h, k, q);
        var n = Crowd(size, belief, audience);
        var cents = SizesNow[size].Cents;
        var brings = (int)Math.Round(n * Each(r, audience));
        // how many of them are there again next month
        var back = post ? 0 : n * Math.Max(0.1, Keeps(r, audience) - (k is { Bold: >= 2 } && Relief(audience, r) < 3 ? 0.14 : 0) - 0.12);
        var why = new List<Chip>();
        foreach (var (what, by) in parts.Select(p => (p.What, By: p.By / BelievedMost)).Where(p => Math.Abs(p.By) >= 0.5))
            why.Add(what switch
            {
                "bold" => new("", F($"what it promises: {Points(by)}"), ChipLook.Certain, T("The larger it is, the more believe it, and the more is said.")),
                "quote" => new("", q!.Audience == audience ? F($"one of their own says so: {Points(by)}") : F($"somebody’s own words: {Points(by)}"), ChipLook.Certain, T("The first time that they’re printed does the most.")),
                "worn" => new("", F($"they’ve read it before: {Points(by)}"), ChipLook.Certain, T("Each time, a fifth fewer stop at a headline, and a tenth fewer believe a promise.")),
                "lately" => new("", F($"they heard from you last time: {Points(by)}"), ChipLook.Certain, T("The last one was to them as well.")),
                "talk" => new("speech", F($"the ward’s talk: {Points(by)}"), ChipLook.Certain, F($"The talk against you is {S.Talk:0}.")),
                "name" => new("rosette", F($"your good name: {Points(by)}"), ChipLook.Certain, F($"The shop’s name is {S.GoodName:0}.")),
                "lie" => new("", F($"it isn’t so, and reads the better for it: {Points(by)}"), ChipLook.Certain, T("A thing that isn’t so can be put as well as you like.")),
                "run" => new("tick", F($"{Count(Math.Min(3, Run))} true in a row: {Points(by)}"), ChipLook.Certain, T("A shop that’s told the truth lately is believed. One that isn’t so rubs it out.")),
                _ => new("", "", ChipLook.Certain, ""),
            });
        if (q == null) why.Add(new("", T("nobody’s words"), ChipLook.Likely, T("With somebody’s own words in it, it’d be believed a third more, the first time.")));
        var season = Season(audience);
        if (season > 1.01 || season < 0.99) why.Add(season > 1 ? new("", F($"their season: {Points((season - 1) * 100)}"), ChipLook.Certain, T("In a hundred. There are more of them to be had at this time of year.")) : new("", F($"not their season: {Points((season - 1) * 100)}"), ChipLook.Certain, T("In a hundred. There are fewer of them to be had at this time of year.")));
        var does = new List<Chip>();
        if (whole)
        {
            var c = new Copy(r.Id, headline!, claim!, quote, size);
            does = Chips(ForecastCopy(c).Where(e => e.Kind is Stat.Talk or Stat.Risk));
        }
        var says = !whole ? "" : Read(new Copy(r.Id, headline!, claim!, quote, size)) is var read ? read.Says : "";
        var truth = !whole ? "" : Read(new Copy(r.Id, headline!, claim!, quote, size)).Truth;
        var guess = Guess(n);
        var words = post ? F($"ABOUT {guess:#,0} LETTERS") : guess == 1 ? T("ABOUT ONE PERSON") : F($"ABOUT {guess:#,0} PEOPLE");
        return new(audience, guess, words, Guess(back), post ? S.Month == Last87 ? T("They’d write in January, and it’ll be next year.") : T("They come next quarter.") : back < 0.5 ? T("Hardly any of them come back.") : F($"About {Count(Guess(back))} of them come{(Guess(back) == 1 ? "s" : "")} back."), cents, brings, F($"Costs {Cents(cents)}. Brings in about {Cents(brings)}."),
            (int)Math.Min(100, Math.Round(belief / BelievedMost * 100)), F($"{Math.Min(100, Math.Round(belief / BelievedMost * 100)):0} in 100"), why, whole, !lie && !quoteLie, lie || quoteLie ? truth.Length > 0 ? F($"NOT SO: {truth}") : T("NOT SO.") : T("ALL SO"), does, says, shut);
    }

    // ---------- the scales, and the rack ----------

    /// <summary>What so many grains in each paper will do, in figures: how many headaches it stops, how many write again, and how many weak hearts it stops, in a hundred.</summary>
    public ScalesView ScalesFor(int grains)
    {
        int stops = grains < 1 ? 0 : (int)Math.Min(85, 20 + 13 * grains), again = (int)Math.Round(16 + Math.Min(34, 5.2 * grains));
        var hearts = Math.Round(HeartStops(grains) * 1000) / 10;
        return new(stops, F($"Stops {stops} headaches in 100."), again, F($"About {again} in 100 write again."), hearts, hearts < 1 ? F($"Stops fewer than one weak heart in 100. Every hour, it’s near twice that.") : F($"Stops {hearts:0.#} weak hearts in 100; one every hour, {hearts * HourlyWorse:0.#}."),
            S.Words.Contains("STAIRS") ? F($"{T("STAIRS")} would find two in three of the ones who have one.") : T("You can’t tell how many of them have one."));
    }

    /// <summary>How many in a hundred would write again, sent this: for powders, with a headache, and for the drops, with a cough. Null for whatever isn't meant to bring them back.</summary>
    public int? AgainFor(AnswerDef a) => a.Sends is "powder" or "drops" ? (int)Math.Round(100 * Fate(a.Sends == "powder" ? "head" : "cough", a).Again) : null;

    /// <summary>What a hole would catch if this were put up over it, what that comes to, and what'll be said of it; the last hole is the one that's as many as there are holes.</summary>
    public HoleView HoleFor(int hole, string word, string answer)
    {
        var order = Order().ToList();
        // where it'd stand among the others
        var now = Enumerable.Range(0, S.Holes).Select(i => i == hole ? new Hole(word, answer) : HoleAt(i) is var h && h.Word == word ? new Hole("", "") : h).Where(h => h.Word.Length > 0).Append(hole == S.Holes ? new Hole(TheRest, answer) : new Hole(TheRest, S.Rest)).ToList();
        var at = hole == S.Holes ? now.Count - 1 : now.FindIndex(h => h.Word == word && word.Length > 0);
        var caught = at < 0 ? 0 : Drop(now).Item1.Sum(k => k.Holes[at]);
        if (answer.Length == 0) return new(hole, word, answer, caught, 0, 0, hole == S.Holes ? F($"{caught:#,0} of them, and nothing to send.") : word.Length == 0 ? T("There’s no word over it.") : F($"{caught:#,0} of them."), []);
        var a = C.AnswerBy[answer];
        var each = Clears(a);
        var chips = new List<Chip>();
        chips.Add(new("envelope", F($"{caught:#,0} letters"), ChipLook.Certain, F($"Of the {Letters:#,0} in the sack.")));
        chips.Add(new("coin", each >= 0 ? F($"clears {Cents(each)} on each") : F($"costs you {Cents(-each)} on each"), ChipLook.Certain, F($"{Signed((long)each * caught)}, for all of them.")));
        if (a.Sends is "powder") chips.Add(new("envelope", F($"about {(int)Math.Round(100 * Fate("head", a).Again)} in 100 write again"), ChipLook.Likely, T("With a headache.")));
        else if (a.Sends is "drops") chips.Add(new("envelope", F($"about {(int)Math.Round(100 * Fate("cough", a).Again)} in 100 write again"), ChipLook.Likely, T("With a cough.")));
        // what's in either of them is weighed for somebody grown
        if (word is "BABY" or "HOT" && (a.Sends is "powder" || a.Sends is "drops" && Drops.Opiate >= 1))
            chips.Add(new("grave", T("these are infants"), ChipLook.Hurts, a.Sends is "powder" ? T("It’s weighed out for somebody grown.") : word == "HOT" ? T("There’s opium in the drops. A hot one sleeps through it.") : T("There’s opium in the drops, and it’s worst for infants. Some of them will be hot, and will sleep through it.")));
        else if (a.Sends is "drops" && Drops.Opiate >= 1) chips.Add(new("query", T("there’s opium in the drops"), ChipLook.Unknown, T("Some of these will be infants, or have a weak chest. You can’t tell how many.")));
        else if (a.Sends is "powder" && word != "STAIRS") chips.Add(S.Words.Contains("STAIRS") && now.All(h => h.Word != "STAIRS") ? new("query", F($"{T("STAIRS")} would find two in three of the weak hearts"), ChipLook.Unknown, T("Give it a hole, and don’t send it powders.")) : new("query", T("some of these will have a weak heart"), ChipLook.Unknown, T("You can’t tell how many.")));
        if (a.Sends is "powder" && word == "STAIRS") chips.Add(new("grave", T("these are the weak hearts"), ChipLook.Hurts, T("They stop on the stairs, and say so.")));
        if (LastSort?.Holes.FirstOrDefault(h => h.Word == word) is { } was) chips.Add(new("back", was.Dead == 0 ? F($"last time {was.Count:#,0}, and none sent back") : F($"last time {was.Count:#,0}, and {was.Dead:#,0} sent back"), was.Dead > 0 ? ChipLook.Hurts : ChipLook.Certain, T("By a postmaster. They’re marked Deceased.")));
        return new(hole, word, answer, caught, each, each * caught, caught == 0 ? T("no letters") : each * caught >= 0 ? F($"{caught:#,0} letters, at {Cents(each)}: {Cents((long)each * caught)}") : F($"{caught:#,0} letters, at {Cents(-each)}: costs you {Cents(-(long)each * caught)}"), chips);
    }

    /// <summary>The house is his own: there's nobody to pay for the room, only the boys.</summary>
    public bool RentFree => S.Flags.Contains("owns") || Goal == "house" && GoalDone;

    /// <summary>What the rack comes to as it stands, in a line, with the rent beside it.</summary>
    public RackView RackNow()
    {
        var holes = Enumerable.Range(0, S.Holes + 1).Select(i => HoleAt(i) is var h ? HoleFor(i, h.Word, h.Answer) : null!).ToList();
        var clears = holes.Where(h => h.Answer.Length > 0).Sum(h => h.Clears);
        return new(Letters, clears, S.Rent <= 0 ? F($"This quarter’s post clears {Money(clears)}.")
            : RentFree ? F($"This quarter’s post clears {Money(clears)}. The wages are {Money(S.Rent * Step)}.") : F($"This quarter’s post clears {Money(clears)}. The rent and the wages are {Money(S.Rent * Step)}."), holes);
    }

    /// <summary>What it is to open a sealed letter: an evening, and there's no telling; nothing, if it's been opened.</summary>
    public List<Effect> ForecastOpen(string id) => IsOpen(id) ? [] : [new(Stat.Lamp, "", -1), new(Stat.Word, "", 0, Sure.Unknown, "letter")];

    /// <summary>What answering the open letter by hand will do; or, with "", laying it back with the rest.</summary>
    public List<Effect> ForecastLetter(string choice)
    {
        if (Letter is not { } l) return [];
        if (choice.Length == 0) return [new(Stat.Nothing, "", 0, Sure.Likely, "laid", 1, Falls(l) is { Answer.Length: > 0 } h ? F($"As the rack stands, it’d get this: {C.AnswerBy[h.Answer].Label}.") : T("There’s nothing on the rack yet for it to be sent."))];
        var c = Answers().FirstOrDefault(x => x.Id == choice);
        return c == null ? [] : Tidied(Work(c.Do, Now()).Prepend(new(Stat.Lamp, "", -1, Sure.Certain, "spent")));
    }

    // ---------- the last days ----------

    /// <summary>What's done with a bundle: "sell", "write", "keep" or "burn".</summary>
    public List<Effect> ForecastBundle(int bundle, string what)
    {
        var b = Bundles[bundle];
        return what switch
        {
            "sell" => [new(Stat.Till, "", b.Cents), new(Stat.Kept, "list_sell", 1)],
            "write" => [new(Stat.Till, "", -ToWrite(b)), new(Stat.Kept, "list_write", 1)],
            "burn" => [new(Stat.Nothing, "burn", 0, Sure.Certain, "burn")],
            _ => [new(Stat.Nothing, "keep", 0)],
        };
    }

    /// <summary>What a door on the last map brings in and has done, and what shutting it would lose.</summary>
    public List<Effect> ForecastShut(string door) => D(door) is { Remedy: { } r } d ? [new(Stat.Till, "", -Worth(door, r), Sure.Certain, "month"), new(Stat.Stop, door, -d.Dozens)] : [new(Stat.Nothing, "", 0)];

    /// <summary>Whether a line of the last label is so, of what's in the bottle; what's said of it is in its aside.</summary>
    public Chip LabelTruth(string line)
    {
        var changed = S.Remedies.Any(r => r.Changes > 0) || S.Flags.Contains("y_both") || S.Flags.Contains("y_drop");
        return line switch
        {
            "l_guaranteed" => ChipOf(new(Stat.Truth, "", 0)) with { Text = T("the Government doesn’t"), Note = T("It only means that you do.") },
            "l_same" when changed => ChipOf(new(Stat.Truth, "", 0)),
            _ => ChipOf(new(Stat.Truth, "", 1)),
        };
    }
    /// <summary>Who'll read the law's line, at each size of type.</summary>
    public static string LabelReads(string size) => size switch { "small" => T("one in ten will read it"), "plain" => T("half of them will"), _ => T("they’ll all have to") };

    /// <summary>How many true notices there have been in a row, up to now.</summary>
    public int Run => S.Ads.AsEnumerable().Reverse().TakeWhile(a => !a.Lie && !a.QuoteLie).Count();
}
