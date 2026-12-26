using static Panacea.Slice.Lang;

namespace Panacea.Slice;

/// <summary>How a ticket is drawn: a thin box; a dashed one; paper on ink; and one with a question mark on it.</summary>
public enum ChipLook { Certain, Likely, Hurts, Unknown }

/// <summary>A ticket at the foot of a card: a small picture by name, a few words, how it's drawn, and what it says to whoever points at it.</summary>
public sealed record Chip(string Icon, string Text, ChipLook Look, string Note, Effect? Of = null)
{
    /// <summary>Every picture that a ticket, or a cell of the strip, may ask for.</summary>
    public static readonly string[] Icons = { "coin", "note", "rosette", "speech", "heart", "figure", "tick", "heads", "grave", "line", "paper", "door", "still", "bottle", "lamp", "envelope", "back", "hole", "flag", "query", "list", "" };
}

public sealed partial class Game
{
    /// <summary>A sum as it's said on a ticket: "50c", "$6", "$7.50"; and in whole dollars, from a hundred up.</summary>
    public static string Cents(long cents) => cents < 0 ? "−" + Cents(-cents) : cents < 100 ? F($"{cents}c") : cents >= 100000 || cents % 100 == 0 ? $"${(cents / 100).ToString("#,0", Inv)}" : $"${(cents / 100).ToString("#,0", Inv)}.{cents % 100:00}";
    /// <summary>The same, with its sign: "+50c", "−$6".</summary>
    public static string Signed(long cents) => (cents < 0 ? "−" : "+") + Cents(Math.Abs(cents));
    /// <summary>Trust, as it's drawn: two points are a heart. "+½", "+1", "−1½".</summary>
    public static string Halves(double points)
    {
        var n = (int)Math.Abs(Math.Round(points, MidpointRounding.AwayFromZero));
        return (points < 0 ? "−" : "+") + (n < HeartIs && n > 0 ? "" : $"{n / HeartIs}") + (n % HeartIs == 1 ? "½" : "");
    }
    private static string Points(double n) => (n < 0 ? "−" : "+") + Math.Abs(Math.Round(n, MidpointRounding.AwayFromZero)).ToString("#,0", Inv);

    /// <summary>The order that tickets are put in.</summary>
    private static int Place(Stat s) => s switch
    {
        Stat.Fit => 0, Stat.Body => 1, Stat.Feeneys => 2, Stat.Death => 3, Stat.Till => 10, Stat.Goal => 11, Stat.Ward => 11, Stat.Debt => 12, Stat.Costs => 13, Stat.Firm => 14, Stat.Growth => 15, Stat.Truth => 16,
        Stat.Trust => 20, Stat.Leaves => 21, Stat.Name => 30, Stat.Verdict => 39, Stat.Talk => 40, Stat.Habit => 50, Stat.Risk => 51, Stat.SentBack => 52,
        Stat.Away => 55, Stat.Asks => 56, Stat.Shuts => 57, Stat.Line => 70, Stat.News => 80, Stat.Later => 90, Stat.Kept => 91, Stat.Nothing => 99, _ => 60,
    };

    /// <summary>The tickets for what something does, in their order. What there's no room for goes into one, "and two more", with the others in its note.</summary>
    /// <param name="most">Four on a card under 260 wide, and five on a wider one; nought for all of them.</param>
    public List<Chip> Chips(IEnumerable<Effect> effects, int most = 0)
    {
        var all = effects.Select((e, i) => (e, i)).OrderBy(x => Place(x.e.Kind)).ThenBy(x => x.i).Select(x => ChipOf(x.e)).Where(c => c.Text.Length > 0).ToList();
        // the last cards of all have nothing on them: it isn't for the shop to say what they change
        if (Year == 1906) all.RemoveAll(c => c.Of is { Kind: Stat.Nothing });
        // five hearts are all that there are: it's only said if there's nothing else to say
        bool Full(Chip c) => c.Of is { Kind: Stat.Trust, Amount: > 0 } e && S.People.TryGetValue(e.Who, out var p) && p.Trust >= 5 * HeartIs;
        if (all.Any(c => !Full(c))) all.RemoveAll(Full);
        // (and that a name won't rise is said once, however many things would have raised it)
        all = all.DistinctBy(c => c.Of is { Kind: Stat.Name } && c.Text == T("good name won’t rise") ? c.Text : (object)c).ToList();
        if (most == 0 || all.Count <= most) return all;
        // what can best be spared goes into the last one; what matters most is never in the small print
        var over = all.Select((c, i) => (c, i)).OrderBy(x => Matters(x.c)).ThenByDescending(x => x.i).Take(all.Count - most + 1).Select(x => x.c).ToHashSet();
        return all.Where(c => !over.Contains(c)).Append(new Chip("", F($"and {Count(over.Count)} more"), ChipLook.Certain, string.Join(T("; "), all.Where(over.Contains).Select(c => c.Text)))).ToList();
    }

    /// <summary>How much somebody would mind not having been told: whoever's hurt by it, and whatever the choice is really about, come before what can be read off the strip.</summary>
    private static int Matters(Chip c) => c.Look == ChipLook.Hurts ? 9 : c.Of switch
    {
        { Kind: Stat.Costs or Stat.Body or Stat.Ward or Stat.Verdict or Stat.Fit } => 8,
        { Kind: Stat.Till or Stat.Leaves or Stat.Away } => 7,
        { Kind: Stat.Name or Stat.Talk or Stat.Walkins or Stat.Door or Stat.Still or Stat.Goal } => 6,
        { Kind: Stat.Trust or Stat.Habit or Stat.Debt } => 5,
        { Kind: Stat.Line or Stat.Asks } => 3,
        { Kind: Stat.Later } => 2,
        { Kind: Stat.News or Stat.Kept or Stat.Nothing } => 1,
        _ => 4,
    };

    /// <summary>What a choice does, in the words of its tickets, for whoever has it read out.</summary>
    public string Spoken(IEnumerable<Effect> effects) => string.Join(T("; "), Chips(effects).Select(c => (c.Text.Length > 0 && c.Text[0] is '+' or '−' ? c.Icon : "") switch { "rosette" => F($"good name {c.Text}"), "speech" => F($"talk {c.Text}"), "heart" => F($"trust {c.Text}"), _ => c.Text }));

    public Chip ChipOf(Effect e)
    {
        var a = e.Amount;
        var n = (int)Math.Round(Math.Abs(a), MidpointRounding.AwayFromZero);
        var look = e.Certain switch { Sure.Certain => ChipLook.Certain, Sure.Unknown => ChipLook.Unknown, _ => ChipLook.Likely };
        var here = Scene?.Who;
        // whoever isn't the one who's here is named
        string To(string who, string text) => who.Length == 0 || here == null || who == here || who == BodyOf(here) ? text : F($"{Plain(who)}: {text}");
        Chip Of(string icon, string text, string note = "", bool hurts = false) => new(e.Certain == Sure.Unknown ? "query" : icon, text, hurts ? ChipLook.Hurts : look, e.Note.Length > 0 ? e.Note : note, e);
        switch (e.Kind)
        {
            case Stat.Till:
                return Of("coin", e.Why switch { "month" or "late" => F($"{Signed((long)a)} a month"), "about" => F($"about {Cents((long)a)}"), _ => Signed((long)a) }, e.Why == "late" ? T("He pays in sixty days.") : a < 0 && e.Why.Length == 0 ? S.Cash + a < 0 ? T("Once. It’s more than there is in the till.") : F($"Once. There’d be {Cents(S.Cash + (long)a)} in the till.") : "");
            case Stat.Debt when e.Why == "free": return Of("note", T("nothing owed"));
            case Stat.Debt: return Of("note", a < 0 ? F($"owe {Cents(n)} less") : F($"owe {Cents(n)} more"));
            case Stat.Costs:
                if (e.Why == "lost") return Of("note", T("he takes the shop"), T("He lets it back to you, at $7 a month more. He’ll have whatever’s in the till over $15."), true);
                if (e.Why == "owns") return Of("note", T("the house is yours"), T("From the New Year there’ll be no rent on it: only the boy."));
                if (e.Why == "rent") return Of("note", T("he’ll think about the rent"), T("Whoever owes him nothing by the autumn finds that the house has gone up."));
                return Of("coin", F($"{Signed(-(long)a)} a month"), F($"Rent and wages. They’d be {Cents(S.Rent + (long)a)} a month."));
            case Stat.Name:
                return Of("rosette", e.Why switch { "each" => Year == 1885 ? F($"{Points(a)} every month") : F($"{Points(a)} each edition"), _ => Points(a) is not ("+0" or "−0") ? Points(a) : a < 0 || e.Why is "word" or "order" ? T("no good name to lose") : T("good name won’t rise") }, e.Why == "cap" || Points(a) is "+0" ? Capped : e.Why == "verdict" ? T("When they’ve sat.") : e.Why == "order" ? T("They’d have sent twice.") : F($"The shop’s name is {S.GoodName:0} now, of a hundred."));
            case Stat.Talk: return Of("speech", Points(a) is "+0" or "−0" ? a < 0 ? "−1" : "+1" : Points(a), e.Why == "verdict" ? T("When they’ve sat.") : F($"The talk against you is {S.Talk:0} now, of a hundred."));
            case Stat.Trust: return Of("heart", To(e.Who, Halves(a)), T("What they think of you, in hearts. There are five."));
            case Stat.Ward: return Of("coin", F($"{Signed((long)a)}, from the ward"));
            case Stat.Body:
            {
                var (text, note) = e.Why switch
                {
                    "better" => (T("better"), T("One step back up.")),
                    "well" => (T("well enough"), ""),
                    "eyed" => (T("heavy-eyed"), T("There’s a good way to go yet. It isn’t a long one.")),
                    "wake" => (T("hard to wake"), T("Two from the last.")),
                    "last" => (T("the last warning"), T("The next one like it would do it.")),
                    "may" => (T("may die of it"), T("There’s no saying if it’s this one or the next.")),
                    _ => (T("will die of it"), ""),
                };
                return Of("figure", To(e.Who, text), note, e.Why is "wake" or "last" or "may" or "will");
            }
            case Stat.Habit:
                return Of("bottle", To(e.Who, e.Why switch { "wants" => T("wants more"), "can't" => T("can’t do without"), "free" => T("free of it"), "less" => T("wants it less"), _ => "" }), e.Why switch { "wants" => T("They’ll be back for it, whether it did them any good or not."), "can't" => T("They’ll be back for it, whatever’s in it."), _ => "" }, e.Why is "can't");
            case Stat.Fit: return Of("tick", T("THE RIGHT ONE"), T("It does something for what they’ve got, and it does them no harm."));
            case Stat.Line: return Of("line", T("something to print"), e.Who switch { "headline" => T("A headline, for the copy desk."), "claim" => T("A promise, for the copy desk."), _ => T("Somebody’s own words, for the copy desk.") });
            case Stat.News: return Of("paper", T("in the paper"), T("It’ll be in the next one."));
            case Stat.Door:
                return e.Why == "look" ? Of("door", T("one more door to look behind"), T("Each time you go round.")) : Of("door", F($"{n} dozen a month"), F($"{C.DoorBy[e.Who].Name} would take it. Nothing goes there till you send it."));
            case Stat.Stop: return n == 0 ? Of("door", T("your word on it"), F($"If anything more like it goes to {C.DoorBy[e.Who].Name}, it’s six off your name.")) : Of("door", F($"{n} dozen less"), F($"Nothing more goes to {C.DoorBy[e.Who].Name}."));
            case Stat.Order:
                return e.Why switch
                {
                    "dozens" => Of("door", a < 0 ? F($"{n} dozen less") : F($"{n} dozen more"), C.DoorBy[e.Who].Name),
                    "more" => Of("door", T("will want more"), T("A dozen more, the next time.")),
                    "full" => Of("door", T("would have more"), T("There’s none to spare. The still makes no more than it makes.")),
                    "less" => Of("door", T("wants less"), T("A dozen less, the next time.")),
                    "unfelt" => Of("door", T("wants less"), T("They’d want one that’s felt. It’ll be two dozen less.")),
                    "phil" => Of("door", T("wants less"), T("Somebody else has been to see them, and you haven’t.")),
                    _ => Of("door", T("leaves it off"), T("They’d want one that’s felt.")),
                };
            case Stat.Still:
                return e.Why switch { "takes" => Of("still", F($"{n} dozen"), F($"A month, of the {Capacity} that the still can make.")), "over" => Of("still", F($"{n} dozen over"), T("A month, for your own counter, or somebody else’s.")), _ => Of("still", a < 0 ? F($"{n} dozen less") : F($"{n} dozen more"), T("A month, out of the still.")) };
            case Stat.Reach: return Of("door", F($"{n} more doors"), T("That can be got round to."));
            case Stat.Walkins: return e.Why == "bills" ? Of("heads", n == 1 ? T("one more caller") : F($"{n} more callers"), T("Next month. What’s said of the shop comes off it."))
                : e.Why == "late" ? Of("heads", F($"{n} fewer callers"), T("It’s a third night. You’d not be down in time to open."))
                : e.Why == "haviland" ? Of("heads", a < 0 ? F($"{n} fewer a month") : F($"{n} more a month"), a < 0 ? T("They were hers to send.") : T("Miss Haviland would send them, for as long as there’s nothing in it.")) : Of("heads", F($"{n} more a month"), T("In at the door, without a notice."));
            case Stat.BottleCost: return e.Why == "wash" ? Of("bottle", F($"{Cents(n)} less a bottle"), T("To fill, next month.")) : Of("bottle", F($"{Cents(n)} less a bottle"), T("To fill."));
            case Stat.DoorPrice: return Of("door", a < 0 ? F($"{Cents(n):0} less a bottle") : F($"{Cents(n)} more a bottle"), T("From every door."));
            case Stat.Risk:
                return e.Why == "fewer" ? Of("grave", F($"{n} in 100 fewer hurt"), T("Of whoever buys it, and doesn’t say who it’s for."))
                    : new Chip("grave", RiskShort(e.Odds), e.Odds >= RiskyAt ? ChipLook.Hurts : ChipLook.Likely, e.Why == "edition" ? F($"Behind that door, every time you go round. {RiskWords(e.Odds)}") : RiskWords(e.Odds), e);
            case Stat.Regulars: return Of("heads", a < 0 ? F($"about {Count(n)} fewer come back") : F($"about {Count(n)} come back"), T("Next month, and for as long as it does something for them."));
            case Stat.Lamp: return e.Why == "each" ? Of("lamp", F($"{n} evenings"), T("Every quarter.")) : a < 0 ? Of("lamp", T("an evening"), F($"There’s oil for {Count(S.Lamp)}.")) : Of("lamp", T("an evening more"));
            case Stat.Word when e.Why == "letter": return Of("query", T("whatever’s in it"), T("Every letter that you open gives you words to sort the others by."));
            case Stat.Word: return Of("hole", F($"a word: {T(e.Who)}"), T("It can go over a hole."));
            case Stat.Hole: return Of("hole", T("one more hole"));
            case Stat.Slot: return Of("bottle", T("another bottle to fill"));
            case Stat.Letters: return e.Why switch { "about" => Of("envelope", F($"about {n:#,0} letters"), T("Next quarter.")), "again" => Of("envelope", F($"{n} in 100 more write again")), _ => Of("envelope", F($"{n} in 100 more letters")) };
            case Stat.Readers: return e.Why == "about" ? Of("heads", F($"about {Count(n)} people")) : Of("heads", T("half as many readers again"));
            case Stat.Firm: return Of("coin", a < 0 ? F($"{n} in 100 fewer sold") : F($"{n} in 100 more sold"), T("From now on."));
            case Stat.Growth: return Of("coin", F($"{n} in 100 more, every year"));
            case Stat.SentBack:
                return e.Why == "hand" ? Of("back", F($"{n} letters, taken out by hand"), T("Every quarter: the ones that a word would get wrong."))
                    : Of("back", a switch { <= -85 => T("next to none sent back"), <= -35 => T("two in five fewer sent back"), < 0 => F($"{n} in 100 fewer sent back"), >= 55 => T("half as many again sent back"), >= 30 => T("a third more sent back"), _ => F($"{n} in 100 more sent back") }, T("By a postmaster. They’re marked Deceased."), a > 0);
            case Stat.Goal: return Of("coin", F($"{Cents(n)} nearer"));
            case Stat.Away: return Of("figure", To(e.Who, T("goes for good")));
            case Stat.Feeneys: return Of("bottle", To(e.Who, T("goes to Feeney’s")), T("His is three pours, and he doesn’t ask who it’s for."), true);
            case Stat.Leaves: return Of("figure", F($"{Plain(e.Who)} won’t wait"), "", true);
            case Stat.Asks:
                if (e.Certain == Sure.Unknown) return Of("query", C.CastBy[e.Who].Sex switch { "he" => T("he’ll say more"), "she" => T("she’ll say more"), _ => T("they’ll say more") });
                return e.Why switch { "slept" => Of("", T("one more question"), T("Tomorrow, before anybody leaves.")), "free" => Of("", T("free"), T("Nobody will leave.")), "" => Of("", T("two questions free, mornings")), _ => Of("", "") };
            case Stat.Shuts: return Of("", n == 1 ? T("puts one thing away") : F($"puts {Count(n)} things away"));
            case Stat.Truth: return a > 0 ? Of("", T("so")) : Of("", T("not so"), T("It’ll be kept."), true);
            case Stat.Verdict:
                return e.Why switch { "named" => Of("speech", T("they’ll find against you"), "", true), "cleared" => Of("speech", T("they’ll find nothing")), "lawyer" => Of("speech", T("they’ll find nothing, if you say nothing")), _ => Of("speech", T("he’ll be back")) };
            case Stat.Death: return Of("grave", T("somebody has died of it"), "", true);
            case Stat.Later: return Of("flag", T("will come up again"), T("Somebody will remember it."));
            case Stat.Kept: return Of("flag", T("it’ll be kept"), T("It’s a thing that could be told of you, at the end."));
            default: return Of("", e.Why == "laid" ? T("goes with the rest") : e.Why == "burn" ? T("can’t be sold, or answered") : T("nothing changes"));
        }
    }
}
