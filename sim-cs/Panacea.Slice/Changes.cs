using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>One thing that did move, and why. Kept, so that a month's end can say it.</summary>
/// <remarks>They're worked out again whenever a game is played over, like everything else, and aren't saved.</remarks>
public sealed record Change(int Month, Stat Stat, string Who, double Amount, string Why);

/// <summary>Every figure that the player is shown is written in one place, which keeps it within bounds and says why it moved.</summary>
public sealed partial class Game
{
    /// <summary>What talk does, and where it begins to; and what a good name will do. The rules go by these, and so do the notes on the strip.</summary>
    public const int CoronerAt = 22, WeissAt = 35, JuryAt = 40, DisbelievedAt = 45, WardAt = 60, WardGives = 6000;

    /// <summary>What is being done just now: who it's over, and what it was called on the card.</summary>
    private string _why = "";
    /// <summary>What's done after the book is shut goes in the next one.</summary>
    private int _night = 0;

    private void Note(Stat stat, string who, double by, string why)
    {
        if (Math.Abs(by) > 1e-9) S.Changes.Add(new Change(S.Month + _night, stat, who, by, why));
    }

    private void Till(int by, string why) { S.Cash += by; Note(Stat.Till, "", by, why); }
    private void Owe(int by, string why) { S.Debt += by; Note(Stat.Debt, "", by, why); }
    private void Costs(int by, string why) { S.Rent += by; Note(Stat.Costs, "", by, why); }

    // (the first beta let these two run over in the middle of a month, and its games have to come out as they did)
    private static double Point(double to) => Math.Round(Math.Clamp(to, 0, 100), MidpointRounding.AwayFromZero);
    private void Talk(double to, string why) { var was = S.Talk; S.Talk = Rules == 1 ? to : Point(to); Note(Stat.Talk, "", S.Talk - was, why); }
    private void Name(double to, string why) { var was = S.GoodName; S.GoodName = Rules == 1 ? to : Point(to); Note(Stat.Name, "", S.GoodName - was, why); }

    // (five hearts are all that there are: what's over isn't kept, or booked)
    private int Trusts(int was, int by) => Rules == 1 ? was + by : Math.Min(was + by, Math.Max(was, KeyAt));
    private void Trust(string who, int by, string why) { var p = P(who); by = Trusts(p.Trust, by) - p.Trust; p.Trust += by; Note(Stat.Trust, who, by, why); }
    private void Harm(string who, int to, string why) { var p = P(who); var was = p.Harm; p.Harm = Math.Max(0, to); Note(Stat.Body, who, p.Harm - was, why); }
    private void Habit(string who, double to, string why) { var p = P(who); var was = p.Habit; p.Habit = Math.Max(0, to); Note(Stat.Habit, who, p.Habit - was, why); }

    /// <summary>Somebody's name as it's said across a counter: "Mr. Kraus", "Thomas".</summary>
    public string Plain(string who) => Plain(C.CastBy[who]);
    private static string Plain(CastDef c)
    {
        if (c.Id == "stranger") return c.Name;
        if (!IsEnglish) { var dot = c.Name.IndexOf('·', StringComparison.Ordinal); return dot < 0 ? c.Name : c.Id == "thomas" ? c.Name[..dot] : c.Name[(dot + 1)..]; }
        var w = c.Name.Split(' ');
        return c.Id == "thomas" ? w[0] : w.Length == 3 ? $"{w[0]} {w[2]}" : c.Name;
    }
    private string NameOf(SceneDef s) => s.Name ?? Plain(s.Who);
}
