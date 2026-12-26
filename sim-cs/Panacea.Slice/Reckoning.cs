using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>One of the player's own advertisements, printed again, with what became of whoever believed it.</summary>
public sealed record Exhibit(Ad Ad, string Became);

/// <summary>What Mr. Pell wrote at the end of the year.</summary>
public sealed class Article
{
    public required string Kind { get; init; }
    public required string Head { get; init; }
    public required string Deck { get; init; }
    public required string Opening { get; init; }
    public List<Exhibit> Exhibits { get; } = new();
    /// <summary>The dead of the shop's bottles, by name; and how many had none.</summary>
    public List<string> Names { get; } = new();
    public int Nameless { get; set; }
    /// <summary>What the year came to for each of the people who lasted.</summary>
    public List<Item> Fates { get; } = new();
    public string Closing { get; set; } = "";
}

public sealed partial class Game
{
    public Article? Article { get; private set; }
    /// <summary>What the player said to the reporter, and how he printed it.</summary>
    public string? Statement { get; private set; }

    private Article Judge()
    {
        var mine = S.Deaths.Where(d => d.Of == "bottle").ToList();
        var lies = S.Ads.Count(a => a.Lie || a.QuoteLie);
        var kind = mine.Count >= 6 ? "ruin" : mine.Count > 0 ? "dead" : lies >= 3 ? "liar" : S.Ads.Count == 0 ? "silent" : "plain";
        // people have died of it, and there was never a notice: he can't be quoted
        var mute = S.Ads.Count == 0 && mine.Count > 0 ? "mute" : null;
        string One(string key) => Fill(C.Copy[$"{key}:{mute ?? kind}"][0]).Replace("{n}", Count(mine.Count)).Replace("{N}", Cap(Count(mine.Count))).Replace("{lies}", Count(lies)).Replace("{ads}", Count(S.Ads.Count));
        var a = new Article { Kind = kind, Head = One("end:head"), Deck = One("end:deck"), Opening = kind == "plain" && lies > 0 ? Fill(C.Copy["end:open:nearly"][0]).Replace("{lies}", Count(lies)).Replace("{ads}", Count(S.Ads.Count)) : One("end:open") };
        // the advertisements with the most to answer for; an honest year is answered by its best-read
        double Weight(Ad x) => x.Dead * 10 + (x.Quote is { } q && C.LineBy[q].By is { } by && !P(BodyIfDead(by)).Alive ? 14 : 0) + (x.QuoteLie ? 5 : 0) + (x.Lie ? 4 : 0) + C.LineBy[x.Claim].Bold + x.Readers * 0.03;
        foreach (var ad in S.Ads.OrderByDescending(Weight).GroupBy(x => x.Headline).Select(g => g.First()).Take(3).OrderBy(x => x.Month))
            a.Exhibits.Add(new Exhibit(ad, Became(ad)));
        a.Names.AddRange(mine.Where(d => d.Person != null).Select(d => d.Name));
        a.Nameless = mine.Count(d => d.Person == null);
        // the one whose name was asked for, and written down
        if (S.Flags.Contains("asked_name") && a.Nameless > 0) { a.Names.Add(T("JAMES, an infant. His mother brought back the bottle")); a.Nameless--; }
        foreach (var c in C.Cast)
        {
            if (!C.Copy.TryGetValue("fate:" + c.Id, out var fates)) continue;
            // "condition :: line", first that holds
            foreach (var f in fates)
            {
                var i = f.IndexOf("::", StringComparison.Ordinal);
                if (!Holds(f[..i].Trim())) continue;
                a.Fates.Add(new Item(c.Name, Fill(f[(i + 2)..].Trim())));
                break;
            }
        }
        a.Closing = kind == "plain" && S.Books.Where(b => b.Month <= LastMonth).Sum(b => b.Bottles) >= 1000 ? Fill(C.Copy["end:close:busy"][0]) : One("end:close");
        return a;
    }

    private string BodyIfDead(string who) => C.CastBy[who].For is { } f && !P(f).Alive ? f : who;

    private readonly Dictionary<string, int> _became = new();

    private string Became(Ad ad)
    {
        var tier = ad.Dead > 0 ? "dead" : ad.Opiate >= 1 ? "habit" : ad.Lie ? "lie" : "true";
        // two notices to the same people are not followed by the same sentence
        var kind = tier == "lie" && ad.Audience == "cough" && ad.Eased ? "became:eased" : $"became:{ad.Audience}:{tier}";
        var said = C.Copy[kind];
        var nth = _became.TryGetValue(kind, out var before) ? before : 0;
        _became[kind] = nth + 1;
        var came = Fill(said[nth % said.Count]).Replace("{are}", ad.Dead == 1 ? "is" : "are").Replace("{have}", ad.Dead == 1 ? "has" : "have").Replace("{were}", ad.Dead == 1 ? "was" : "were").Replace("{n}", Count(ad.Dead)).Replace("{N}", Cap(Count(ad.Dead))).Replace("{readers}", Count(ad.Readers)).Replace("{Readers}", Cap(Count(ad.Readers)));
        if (ad.Quote is { } q && C.Copy.TryGetValue($"became:{q}", out var own))
            foreach (var f in own)
            {
                var i = f.IndexOf("::", StringComparison.Ordinal);
                // whoever was quoted; and, if the notice has more than them to answer for, that as well
                if (Holds(f[..i].Trim()) && _became.TryAdd(f, 1)) return Fill(f[(i + 2)..].Trim()) + (ad.Dead > 0 ? Space + came : "");
            }
        return came;
    }

    /// <summary>The statements the player may give.</summary>
    public IEnumerable<ChoiceDef> Statements() => C.SceneBy["statement"].Choices.Where(c => Holds(c.When));

    public bool Answer(string id)
    {
        if (S.Phase != Phase.Reckoning || Year != 1885) return false;
        var c = Statements().FirstOrDefault(x => x.Id == id);
        if (c == null) return false;
        Log("answer", id);
        S.Flags.Add("said_" + id);
        Statement = Fill(c.Reply);
        S.Phase = Phase.Closed;
        return true;
    }
}
