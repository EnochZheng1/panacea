using System.Text.RegularExpressions;
using Xunit;

namespace Panacea.Sim.Tests;

/// <summary>
/// Round-11 balance (packages/sim/test/round11.test.ts): the honest shop's clean name, the habit that
/// shows, envelopes that compound, an honest answer that clears a mild bottle, a regular's chance of
/// dying next month, and what a wholesale order pays against what the bottle costs.
/// </summary>
public class Round11Tests
{
    private static readonly ContentPack C = Fixtures.Content;

    private static FormulaComponent[] Recipe(double alcohol, double laudanum = 0)
    {
        var parts = new List<FormulaComponent> { new("grain_alcohol", alcohol) };
        if (laudanum > 0) parts.Add(new("laudanum", laudanum));
        parts.Add(new("valerian", 1));
        parts.Add(new("sugar_syrup", 1));
        parts.Add(new("water", 6 - alcohol - laudanum));
        return parts.ToArray();
    }

    private static readonly FormulaComponent[] Clean = Recipe(2);
    private static readonly FormulaComponent[] QuarterOz = Recipe(1, 0.25);
    private static readonly FormulaComponent[] HalfOz = Recipe(1, 0.5);
    private static readonly FormulaComponent[] OneOz = Recipe(1, 1);
    private static readonly FormulaComponent[] Strong = Recipe(2, 1.5);
    /// <summary>The round-11 min-maxer's Honest Root Tonic: 20c a bottle to make.</summary>
    private static readonly FormulaComponent[] HonestRoot =
    [
        new("water", 2), new("sugar_syrup", 2), new("peppermint_oil", 0.5),
        new("gentian", 1), new("capsicum", 1.5), new("valerian", 1),
    ];

    private static GameState Start(string seed) => Game.NewGame(C, new NewGameOptions { Seed = seed });

    /// <summary>A shop with one remedy of this recipe and label, 200 bottles of it on the shelf.</summary>
    private static GameState Shop(FormulaComponent[] components, string[] claims, string seed, int priceCents = 60)
    {
        var s = Start(seed);
        s.Player.CashCents = 1_000_000;
        s.Month.StartCashCents = s.Player.CashCents;
        var (next, r) = Game.ApplyAction(s, new CreateFormula("T", components, "simple_mix", priceCents, claims), C);
        Assert.True(r.Ok, r.Error);
        s = next;
        s.Lab.Stock.Add(new Lot
        {
            Id = "lot_t",
            FormulaId = s.Lab.Formulas[0].Id,
            Components = components.ToList(),
            ProcessId = "simple_mix",
            Bottles = 200,
            Potency = 1,
            BadBatch = false,
        });
        return s;
    }

    private static Bought BottleOf(GameState s, FormulaComponent[] components) =>
        new(s.Lab.Formulas[0].Id, "lot_t", components, "simple_mix", 1, false);

    private static TurnContext Ctx(GameState s, string seed) => new() { State = s, Content = C, Rng = Rng.FromSeed(seed) };

    /// <summary>Runs the ward's month-end with this on the shelf.</summary>
    private static void Ward(GameState s, string shelf)
    {
        var ctx = Ctx(s, "w");
        ctx.Scratch.Shelf = shelf;
        WardSystem.WardPhase.Run(ctx);
    }

    private static DeathRecord Death(GameState s, bool implicated = false, string cause = DeathCauses.Natural,
        string reported = ReportedCauses.Natural, double detectability = 2, bool badBatch = false)
    {
        var d = new DeathRecord
        {
            Id = $"death_{s.Meta.NextId++}",
            Turn = s.Meta.Turn,
            Date = s.Meta.Date,
            CustomerId = "c",
            Name = "Mr. Test",
            Segment = "labourer",
            Consumer = Consumers.Self,
            Anonymous = false,
            Ailment = "rheumatism",
            Cause = cause,
            ReportedCause = reported,
            ProductImplicated = implicated,
            FormulaId = s.Lab.Formulas.Count > 0 ? s.Lab.Formulas[0].Id : null,
            BadBatch = badBatch,
            Detectability = detectability,
            Boldness = 0,
            PromisedCure = false,
            OwedCents = 0,
            Inquest = InquestStates.None,
            Verdict = null,
        };
        s.Deaths.Add(d);
        s.Month.News.Add(new DeathNews(d.Id));
        return d;
    }

    // --- a clean name ---------------------------------------------------------------------------

    [Fact]
    public void AMonthOfCleanTradeAddsToItABareShelfNeitherAddsNorEndsIt()
    {
        var s = Shop(Clean, ["soothes_nerves"], "clean");
        Assert.Equal(Shelves.Clean, Market.ShelfOf(Market.CurrentOffers(s, C), C));
        Assert.Equal(0, Market.TrustOf(s, C));
        Ward(s, Shelves.Clean);
        Ward(s, Shelves.Clean);
        Assert.Equal(2, s.Ward.CleanMonths);
        Ward(s, Shelves.Bare);
        Assert.Equal(2, s.Ward.CleanMonths);
        Assert.Null(s.Month.CleanNameLost);
        Assert.Equal(2 / C.Config.Trust.Months, Market.TrustOf(s, C), 9);
        s.Ward.CleanMonths = (int)C.Config.Trust.Months * 3;
        Assert.Equal(1, Market.TrustOf(s, C));
    }

    [Fact]
    public void AWholeMonthAtTheCounterCountsAndTheLedgerAndTheObservationSaySo()
    {
        var s = Shop(Clean, ["soothes_nerves"], "cleanmonth");
        (s, _) = Game.EndTurn(s, C);
        Assert.Equal(1, s.Ward.CleanMonths);
        Assert.Equal(1, s.Ledger[^1].CleanMonths);
        Assert.Null(s.Ledger[^1].CleanNameLost);
        var o = Machine.Observe(s, C);
        var trust = C.Config.Trust;
        Assert.Equal(1, o.CleanMonths);
        Assert.Equal(trust.Months, o.TrustMonths);
        Assert.Equal(1 / trust.Months, o.Trust, 9);
        Assert.True(o.Formulas[0].Trusted);
    }

    [Fact]
    public void ANarcoticOnTheShelfEndsItAndSoDoesAQuacksLabel()
    {
        Assert.Equal(Shelves.Narcotic, Market.ShelfOf(Market.CurrentOffers(Shop(QuarterOz, [], "n"), C), C));
        var bold = Shop(Clean, ["cures_consumption"], "l");
        Assert.Equal(Shelves.Label, Market.ShelfOf(Market.CurrentOffers(bold, C), C));
        Assert.False(Machine.Observe(bold, C).Formulas[0].Trusted);
        Assert.Equal(Shelves.Bare, Market.ShelfOf([], C));

        var s = Shop(QuarterOz, [], "lost");
        s.Ward.CleanMonths = 9;
        (s, _) = Game.EndTurn(s, C);
        Assert.Equal(0, s.Ward.CleanMonths);
        Assert.Equal(0, s.Ledger[^1].CleanMonths);
        Assert.Equal(CleanNameLosses.Narcotic, s.Ledger[^1].CleanNameLost);
        // a name already gone is not lost again
        s.Lab.Stock[0].Bottles = 200;
        (s, _) = Game.EndTurn(s, C);
        Assert.Null(s.Ledger[^1].CleanNameLost);

        var l = Shop(Clean, ["cures_consumption"], "lost2");
        l.Ward.CleanMonths = 4;
        Ward(l, Shelves.Label);
        Assert.Equal(0, l.Ward.CleanMonths);
        Assert.Equal(CleanNameLosses.Label, l.Month.CleanNameLost);
    }

    [Fact]
    public void ADeathLaidAtTheBottlesDoorEndsItADeathItHadNoPartInDoesNot()
    {
        var s = Shop(Clean, ["soothes_nerves"], "blame");
        s.Ward.CleanMonths = 12;
        Death(s);
        Assert.Null(WardSystem.CleanNameLost(s, Shelves.Clean));
        Ward(s, Shelves.Clean);
        Assert.Equal(13, s.Ward.CleanMonths);
        Death(s, true, DeathCauses.Poisoning, ReportedCauses.Wasting);
        Assert.Equal(CleanNameLosses.Blamed, WardSystem.CleanNameLost(s, Shelves.Clean));
        Ward(s, Shelves.Clean);
        Assert.Equal(0, s.Ward.CleanMonths);
        Assert.Equal(CleanNameLosses.Blamed, s.Month.CleanNameLost);

        var v = Shop(Clean, ["soothes_nerves"], "verdict");
        v.Ward.CleanMonths = 5;
        v.Month.News.Add(new InquestNews("x", InquestStates.Implicated, "p"));
        Assert.Equal(CleanNameLosses.Blamed, WardSystem.CleanNameLost(v, Shelves.Clean));
    }

    [Fact]
    public void ItsRegularsSendTheirFamiliesMoreAsTheNameGrows()
    {
        var trust = C.Config.Trust;
        int months = (int)trust.Months;
        var s = Shop(Clean, ["soothes_nerves"], "families");
        foreach (var c in s.Customers) c.Satisfaction = 0.5;
        var offers = Market.CurrentOffers(s, C);
        Assert.Equal(0, Market.FamilyCallers(s, offers, C));
        s.Ward.CleanMonths = months;
        int pleased = s.Customers.Count;
        Assert.Equal((int)Math.Floor(trust.CallersPerRegular * pleased), Market.FamilyCallers(s, offers, C));
        s.Ward.CleanMonths = months / 2;
        Assert.Equal((int)Math.Floor(trust.CallersPerRegular / 2 * pleased), Market.FamilyCallers(s, offers, C));
        s.Customers[0].Satisfaction = -0.2;
        s.Ward.CleanMonths = months;
        int expected = (int)Math.Floor(trust.CallersPerRegular * (pleased - 1));
        Assert.Equal(expected, Market.FamilyCallers(s, offers, C));
        // none without a bottle they trust on the shelf
        Assert.Equal(0, Market.FamilyCallers(s, [], C));
        Assert.Equal(expected, Machine.Observe(s, C).FamilyCallers);
        // and the month counts them among the callers
        var ctx = Ctx(s, "f");
        Market.SalesPhase.Run(ctx);
        Assert.Equal(expected, s.Month.Callers["families"]);
        Assert.Equal(Shelves.Clean, ctx.Scratch.Shelf);
    }

    [Fact]
    public void AYearOfCleanTradeSellsMoreOfTheSameBottleThanTheFirstMonthDid()
    {
        int Sold(int cleanMonths)
        {
            int total = 0;
            for (int i = 0; i < 12; i++)
            {
                var s = Shop(Clean, ["soothes_nerves"], $"two{i}", 60);
                foreach (var c in s.Customers) c.Satisfaction = 0.5;
                s.Ward.CleanMonths = cleanMonths;
                Market.SalesPhase.Run(Ctx(s, $"t{i}"));
                total += s.Month.Sales.Sum(x => x.Bottles);
            }
            return total;
        }
        int name = Sold((int)C.Config.Trust.Months), none = Sold(0);
        Assert.True(name > none * 1.1, $"{name} vs {none}");
    }

    // --- the habit shows ------------------------------------------------------------------------

    [Fact]
    public void OnlyARegularWhoCravesHasAFamilyThatComplainsByTheDoseAndTheHabit()
    {
        var body = C.Config.Body;
        Assert.Equal(0, BodySystem.FamilyComplaintChance(body.WithdrawalThreshold, 10, C));
        Assert.Equal(0, BodySystem.FamilyComplaintChance(0.8, 0, C));
        Assert.Equal(body.FamilyComplaint * 10 * 0.8, BodySystem.FamilyComplaintChance(0.8, 10, C), 9);
        Assert.Equal(2 * BodySystem.FamilyComplaintChance(0.8, 10, C), BodySystem.FamilyComplaintChance(0.8, 20, C), 9);
        Assert.Equal(body.FamilyComplaintMax, BodySystem.FamilyComplaintChance(1, 1000, C));
    }

    /// <summary>One regular takes two bottles a month of this recipe for n months: complaints, memory.</summary>
    private static (int Family, int Complaints, double Memory) Habit(FormulaComponent[] components, int n, string seed)
    {
        var s = Shop(components, [], seed);
        var c = s.Customers.First(x => x.Segment == "labourer");
        c.AilmentEndsTurn = null;
        s.Customers = [c];
        int family = 0, complaints = 0;
        for (int m = 0; m < n; m++)
        {
            s.Meta.Turn += 1;
            s.Month.FamilyComplaints = 0;
            s.Month.Complaints = 0;
            s.Month.News = [];
            var ctx = Ctx(s, $"{seed}{m}");
            var b = BottleOf(s, components);
            ctx.Scratch.Purchases[c.Id] = [b, b];
            ctx.Scratch.Shelf = Market.ShelfOf(Market.CurrentOffers(s, C), C);
            BodySystem.BodyPhase.Run(ctx);
            WardSystem.WardPhase.Run(ctx);
            c.Body.Health = 100;
            c.Satisfaction = 0.5;
            family += s.Month.FamilyComplaints;
            complaints += s.Month.Complaints;
            if (!s.Customers.Contains(c)) s.Customers = [c];
        }
        return (family, complaints, s.Ward.Memory);
    }

    [Fact]
    public void AMildBottleNeverBringsAFamilyToTheDoorALaudanumBottleDoesWithinAYearOrTwo()
    {
        var clean = Habit(Clean, 24, "fc");
        Assert.Equal(0, clean.Family);
        Assert.Equal(0, clean.Memory);
        var strong = Habit(OneOz, 24, "fs");
        Assert.True(strong.Family > 2, $"{strong.Family}");
        Assert.True(strong.Complaints >= strong.Family);
        Assert.True(strong.Memory > 0);
    }

    [Fact]
    public void TheCostIsInProportionToTheDose()
    {
        int Total(FormulaComponent[] components)
        {
            int n = 0;
            for (int i = 0; i < 12; i++) n += Habit(components, 24, $"dose{i}").Family;
            return n;
        }
        int quarter = Total(QuarterOz), half = Total(HalfOz), one = Total(OneOz);
        Assert.True(quarter > 0);
        Assert.True(half > quarter * 1.3, $"{half} vs {quarter}");
        Assert.True(one > half * 1.3, $"{one} vs {half}");
    }

    [Fact]
    public void TheWardRemembersEachFamilyThatComplained()
    {
        var s = Shop(OneOz, [], "mem");
        s.Month.FamilyComplaints = 3;
        Ward(s, Shelves.Narcotic);
        Assert.Equal(3 * C.Config.Ward.PerFamilyComplaint, s.Ward.Memory, 9);
        // and the paper can say what it remembers
        Assert.Equal(3, Machine.Observe(s, C).WardRemembers.FamilyComplaints);
    }

    [Fact]
    public void TheCarefulHouseholdsSmellThePoppyInAWeakerBottleOnceTheWardTalks()
    {
        var m = C.Config.Market;
        Assert.Equal(m.WaryHabit, Market.WaryHabitAt(0, C));
        Assert.Equal(m.WaryHabit * (1 - m.WaryMemory), Market.WaryHabitAt(100, C), 9);
        Assert.Equal(m.WaryHabit * (1 - m.WaryMemory / 2), Market.WaryHabitAt(50, C), 9);
        var profile = Start("w").Customers[0].Profile;
        var wary = new Buyer(profile, "nerves", Pharmacology.ZeroTolerance(), 0, true);
        var quarter = Formulas.Analyze(QuarterOz, "simple_mix", C);
        var clean = Formulas.Analyze(Clean, "simple_mix", C);
        Assert.False(Market.RefusesNarcotic(wary, quarter, C));
        Assert.False(Market.RefusesNarcotic(wary, quarter, C, 20));
        Assert.True(Market.RefusesNarcotic(wary, quarter, C, 60));
        Assert.False(Market.RefusesNarcotic(wary with { Wary = false }, quarter, C, 100));
        // a bottle with no narcotic in it is never refused for one
        Assert.False(Market.RefusesNarcotic(wary, clean, C, 100));
        var s = Shop(QuarterOz, [], "obs");
        s.Ward.Memory = 50;
        Assert.Equal(Market.WaryHabitAt(50, C), Machine.Observe(s, C).WaryHabit, 9);
    }

    // --- envelopes compound ---------------------------------------------------------------------

    /// <summary>A shop with the Captain's man at the door.</summary>
    private static GameState WithCaptain(string seed)
    {
        var s = Shop(HalfOz, [], seed);
        s.Events.Pending = [new PendingEvent { InstanceId = "e1", EventId = "police_collection", DrawnTurn = 0 }];
        return s;
    }

    [Fact]
    public void EveryReplyBookedAsAConsultingFeePaysAnOfficialAndIsAnEnvelope()
    {
        var cfg = C.Config.Scrutiny;
        int fees = 0;
        foreach (var ev in C.Events)
        {
            foreach (var c in ev.Choices)
            {
                if (c.Ledger != "fees")
                {
                    Assert.Equal(0, Progression.EnvelopeCents(c));
                    continue;
                }
                fees += 1;
                Assert.True(Progression.EnvelopeCents(c) > 0, $"{ev.Id}.{c.Id}");
                Assert.True(Scrutiny.RetainerCents(Progression.EnvelopeCents(c), C) >= cfg.RetainerMinCents);
            }
        }
        Assert.True(fees > 15);
        var police = C.ById.Events["police_collection"];
        Assert.Equal(500, Progression.EnvelopeCents(police.Choices.First(c => c.Id == "give_five")));
        Assert.Equal(0, Progression.EnvelopeCents(police.Choices.First(c => c.Id == "refuse")));
    }

    [Fact]
    public void TheManComesBackAShareOfTheEnvelopeAMonthForAYearAndThenNoMore()
    {
        var cfg = C.Config.Scrutiny;
        Assert.Equal((long)JsMath.Round(500 * cfg.RetainerShare), Scrutiny.RetainerCents(500, C));
        Assert.Equal(cfg.RetainerMinCents, Scrutiny.RetainerCents(25, C));
        Assert.Equal(cfg.RetainerMaxCents, Scrutiny.RetainerCents(100_000, C));
        Assert.Equal(0, Scrutiny.RetainerCents(0, C));

        var s = WithCaptain("captain");
        long due = Scrutiny.RetainerCents(500, C);
        var seen = Machine.Observe(s, C).PendingEvents[0];
        Assert.NotNull(seen.Retainers);
        Assert.Equal(new ObservedRetainer(due, cfg.RetainerMonths), Assert.Single(seen.Retainers!).Value);
        Assert.Equal("give_five", Assert.Single(seen.Retainers!).Key);
        var (next, r) = Game.ApplyAction(s, new ResolveEvent("e1", "give_five"), C);
        Assert.True(r.Ok, r.Error);
        s = next;
        Assert.Equal(1, s.Scrutiny.Envelopes);
        Assert.Equal((int)due, s.Player.Capabilities[Scrutiny.GraftCapability]);
        var o = Machine.Observe(s, C);
        Assert.Equal((1, 0, due), (o.Envelopes, o.BribesPaid, o.GraftCents));
        // paid with the rent, and booked with the consulting fees
        for (int m = 0; m < cfg.RetainerMonths; m++)
        {
            var ctx = Ctx(s, "x");
            s.Month.Deltas = [];
            Market.ExpensesPhase.Run(ctx);
            var paid = Assert.Single(s.Month.Deltas, d => d.Cause == Causes.Bribe && d.Detail == "retainer");
            Assert.Equal((Metrics.Cash, (double)-due), (paid.Metric, paid.Amount));
            Progression.TimersPhase.Run(ctx);
            s.Meta.Turn += 1;
        }
        Assert.Equal(0, s.Player.Capabilities[Scrutiny.GraftCapability]);
        s.Month.Deltas = [];
        Market.ExpensesPhase.Run(Ctx(s, "x"));
        Assert.DoesNotContain(s.Month.Deltas, d => d.Detail == "retainer");
        // the refusal is no envelope
        var (refused, r2) = Game.ApplyAction(WithCaptain("captain2"), new ResolveEvent("e1", "refuse"), C);
        Assert.True(r2.Ok, r2.Error);
        Assert.Equal(0, refused.Scrutiny.Envelopes);
        Assert.Equal(0, refused.Player.Capabilities.GetOr(Scrutiny.GraftCapability, 0));
    }

    [Fact]
    public void EachEnvelopeRaisesTheCoronersPriceAndTheOddsItComesOutHisOwnMoreSteeply()
    {
        var cfg = C.Config.Scrutiny;
        var s = Start("fee");
        long Fee(int bribes, int envelopes = 0)
        {
            s.Scrutiny.BribesPaid = bribes;
            s.Scrutiny.Envelopes = envelopes;
            return Scrutiny.BribeCostCents(s, C);
        }
        double Out(int bribes, int envelopes = 0)
        {
            s.Scrutiny.BribesPaid = bribes;
            s.Scrutiny.Envelopes = envelopes;
            return Scrutiny.BribeExposureChance(s, C);
        }
        // the first, the third and the fifth offence, in a ward with nothing to say
        Assert.Equal([1500L, 4500, 7500], new[] { Fee(0), Fee(2), Fee(4) });
        Assert.Equal(0.1, Out(0), 9);
        Assert.Equal(0.26, Out(2), 9);
        Assert.Equal(0.42, Out(4), 9);
        // a letter's envelope counts for less, but it counts
        Assert.Equal(Fee(1, 0), Fee(0, 2));
        Assert.Equal(0.1 + 2 * cfg.BribeExposurePerEnvelope, Out(0, 2), 9);
        Assert.Equal(cfg.BribeExposureMax, Out(40));
    }

    [Fact]
    public void AnEnvelopeFoundOutReadsTheWholeBookAndTheCoronersClerkCallsAgain()
    {
        var cfg = C.Config.Scrutiny;
        (GameState S, DeathRecord D) Inquest(string seed)
        {
            var s = Shop(HalfOz, [], seed);
            s.Unlocks.Unlocked["coroner_fees"] = 0;
            s.Scrutiny.BribesPaid = 2;
            s.Scrutiny.Envelopes = 3;
            var d = Death(s, true, DeathCauses.Overdose, ReportedCauses.Overdose);
            d.Inquest = InquestStates.Pending;
            return (s, d);
        }
        Assert.Equal(cfg.ExposedHeat + 5 * cfg.ExposedHeatPerEnvelope, Scrutiny.ExposureHeat(Inquest("book").S, C));
        Assert.True(cfg.ExposedHeat > cfg.NamedHeat);
        int exposed = 0, bought = 0;
        for (int i = 0; i < 60; i++)
        {
            var (s, d) = Inquest($"book{i}");
            long cost = Scrutiny.BribeCostCents(s, C);
            long cash = s.Player.CashCents;
            Assert.Null(Scrutiny.ResolveInquest(s, C, Rng.FromSeed($"b{i}"), d.Id, "bribe"));
            Assert.Equal(cash - cost, s.Player.CashCents);
            Assert.Equal(3, s.Scrutiny.BribesPaid);
            Assert.Equal((int)Scrutiny.RetainerCents(cost, C), s.Player.Capabilities[Scrutiny.GraftCapability]);
            if (s.Month.News.Any(n => n is BribeExposedNews))
            {
                exposed += 1;
                Assert.Equal(cfg.ExposedHeat + 5 * cfg.ExposedHeatPerEnvelope, s.Scrutiny.Heat, 9);
                Assert.Equal(cfg.ExposedNotoriety, s.Player.Notoriety);
            }
            else
            {
                bought += 1;
                Assert.Equal(0, s.Scrutiny.Heat);
            }
        }
        Assert.True(exposed > 10, $"{exposed} exposed");
        Assert.True(bought > 10, $"{bought} bought");
    }

    [Fact]
    public void TheFirstEnvelopeIsTheBestReplyForAStrongBottleTheFifthIsTheWorst()
    {
        var cfg = C.Config.Scrutiny;
        var s = Shop(Strong, ["cures_consumption"], "ev");
        s.Scrutiny.Heat = 47;
        s.Player.Reputation = 1;
        s.Player.Notoriety = 24;
        var d = Death(s, true, DeathCauses.Overdose, ReportedCauses.Overdose,
            Formulas.Analyze(Strong, "simple_mix", C).Properties.Detectability);
        double Ev(double p) => p * cfg.NamedHeat - (1 - p) * cfg.ClearedHeat;
        double testify = Ev(Scrutiny.ImplicationChance(s, d, "testify"));
        double silent = Ev(Scrutiny.ImplicationChance(s, d, "silent"));
        double Envelope(int n)
        {
            s.Scrutiny.BribesPaid = n - 1;
            return Scrutiny.BribeExposureChance(s, C) * Scrutiny.ExposureHeat(s, C);
        }
        Assert.True(Envelope(1) < silent / 2);
        Assert.True(Envelope(3) > Envelope(1) * 2);
        Assert.True(Envelope(5) > Math.Max(testify, silent));
        s.Scrutiny.BribesPaid = 0;
        long first = Scrutiny.BribeCostCents(s, C);
        s.Scrutiny.BribesPaid = 4;
        Assert.True(Scrutiny.BribeCostCents(s, C) > first * 4);
    }

    // --- an honest answer for a bottle that had little part -----------------------------------------

    private static readonly double MildDetectability = Formulas.Analyze(QuarterOz, "simple_mix", C).Properties.Detectability;
    private static readonly double StrongDetectability = Formulas.Analyze(Strong, "simple_mix", C).Properties.Detectability;

    private static double Chance(string approach, bool implicated, double detectability, string reported = ReportedCauses.Natural,
        bool badBatch = false, double heat = 20, double reputation = 20)
    {
        var s = Shop(QuarterOz, [], "honest");
        s.Scrutiny.Heat = heat;
        s.Player.Reputation = reputation;
        var d = Death(s, implicated, reported == ReportedCauses.Overdose ? DeathCauses.Overdose : DeathCauses.Natural,
            reported, detectability, badBatch);
        return Scrutiny.ImplicationChance(s, d, approach);
    }

    [Fact]
    public void AMildBottleThatOnlyHastenedADeathIsClearedFarMoreOftenThanItWas()
    {
        double p = Chance("testify", true, MildDetectability);
        double overdose = Chance("testify", true, MildDetectability, ReportedCauses.Overdose);
        Assert.True(p < 0.15, $"{p}");
        Assert.Equal(overdose * Scrutiny.HastenedShare, p, 9);
        // (round 10 gave this proprietor about one chance in three of being named)
        Assert.True(overdose < 0.3, $"{overdose}");
        // silence does not earn it, and a mis-measured batch is not excused
        Assert.True(Chance("silent", true, MildDetectability) > p * 2);
        Assert.True(Chance("testify", true, MildDetectability, badBatch: true) > p * 2);
    }

    [Fact]
    public void AStrongBottleIsNotHelpedTheChemistFindsWhatHeIsShown()
    {
        double testify = Chance("testify", true, StrongDetectability, heat: 47, reputation: 1);
        Assert.True(testify > 0.9);
        Assert.True(testify > Chance("silent", true, StrongDetectability, heat: 47, reputation: 1));
    }

    [Fact]
    public void ADeathTheBottleHadNoPartInIsAllButAlwaysClearedByTestimony()
    {
        Assert.True(Chance("testify", false, MildDetectability) < 0.02);
        Assert.True(Chance("silent", false, MildDetectability) > 0.09);
    }

    // --- a regular's chance of dying next month ---------------------------------------------------

    /// <summary>A shop of one regular, the batches tested (no mis-measured bottle).</summary>
    private static (GameState S, Customer C) One(FormulaComponent[] components, string segment, string seed)
    {
        var s = Shop(components, [], seed, 40);
        s.Player.Capabilities["quality_control"] = 1;
        var c = s.Customers.First(x => x.Segment == segment && x.Consumer == Consumers.Self);
        c.AilmentEndsTurn = null;
        s.Customers = [c];
        return (s, c);
    }

    private static double HazardOf(Customer c) =>
        C.ById.Segments[c.Segment].NaturalHazard * C.ById.Ailments[c.Ailment].MortalityMultiplier;

    private static BodySystem.DeathForecast Forecast(GameState s, Customer c) =>
        BodySystem.DeathForecastFor(s, C, c, Market.ShelfForecast(s, C));

    [Fact]
    public void OnACleanBottleItIsTheOrdinaryHazardOfTheirAgeAndComplaintNoneOfItTheBottles()
    {
        var (s, c) = One(Clean, "labourer", "safe");
        var f = Forecast(s, c);
        Assert.Equal(HazardOf(c), f.Risk, 6);
        Assert.Equal(0, f.FromBottle, 9);
        var o = Machine.Observe(s, C).Customers[0];
        Assert.Equal(f.Risk, o.DeathRisk);
        Assert.Equal(f.FromBottle, o.DeathRiskFromBottle);
        // left off for a harness that never reads it
        Assert.Equal(0, Machine.Observe(s, C, forecast: false).Customers[0].DeathRisk);
    }

    [Fact]
    public void AConsumptivesRiskIsTheirOwnThreeTimesTheHazardAndNoneOfItTheBottles()
    {
        var (s, c) = One(Clean, "seamstress", "consumptive");
        c.Ailment = "consumption";
        var f = Forecast(s, c);
        Assert.Equal(C.ById.Segments["seamstress"].NaturalHazard * 3, f.Risk, 6);
        Assert.Equal(0, f.FromBottle, 9);
        // wasted to a thread, even the spirit in a mild tonic would end it: the forecast says so, and
        // lays it to the bottle (the months she comes in for one)
        c.Body.Health = 1;
        var frail = Forecast(s, c);
        var plan = Market.PurchasePlan(s, Market.ShelfForecast(s, C), c, C);
        Assert.True(frail.Risk > plan.Chance);
        Assert.True(frail.Risk < 1);
        Assert.True(frail.FromBottle > plan.Chance * 0.9);
    }

    [Fact]
    public void AgreesWithTheMonthItselfAnElderlyRegularOnAnOunceOfLaudanum()
    {
        var (s, c) = One(OneOz, "elderly", "old");
        c.Satisfaction = 0.6;
        var offers = Market.ShelfForecast(s, C);
        var f = BodySystem.DeathForecastFor(s, C, c, offers);
        var plan = Market.PurchasePlan(s, offers, c, C);
        Assert.NotEmpty(plan.Bottles);
        Assert.True(f.Risk > HazardOf(c) * 3);
        Assert.Equal(f.Risk - HazardOf(c), f.FromBottle, 6);
        // the same month, played two thousand times at the counter and in the body
        const int N = 2000;
        int died = 0;
        for (int i = 0; i < N; i++)
        {
            var t = s.Clone();
            var ctx = Ctx(t, $"mc{i}");
            // only the regular at the counter matters: strangers are set aside
            t.Player.Reputation = 0;
            Market.SalesPhase.Run(ctx);
            ctx.Scratch.WalkIns.Clear();
            BodySystem.BodyPhase.Run(ctx);
            if (t.Deaths.Any(d => d.CustomerId == c.Id)) died += 1;
        }
        double sigma = Math.Sqrt(f.Risk * (1 - f.Risk) / N);
        Assert.True(Math.Abs((double)died / N - f.Risk) < 4 * sigma, $"{died} of {N} against {f.Risk}");
    }

    [Fact]
    public void CountsTheChanceOfAMisMeasuredBatchUnlessEveryBatchIsTested()
    {
        var (s, c) = One(OneOz, "elderly", "bad");
        var offers = Market.ShelfForecast(s, C);
        double tested = BodySystem.DeathForecastFor(s, C, c, offers).Risk;
        s.Player.Capabilities["quality_control"] = 0;
        var batches = C.Config.Batches;
        var plan = Market.PurchasePlan(s, offers, c, C);
        var bottles = plan.Bottles.Select(o => o.Analysis).ToList();
        double normal = BodySystem.MonthDeathChance(c, bottles, 1, C);
        double bad = BodySystem.MonthDeathChance(c, bottles, (batches.BadBatchPotency[0] + batches.BadBatchPotency[1]) / 2, C);
        double without = BodySystem.MonthDeathChance(c, [], 1, C);
        double expected = plan.Chance * ((1 - batches.BadBatchChance) * normal + batches.BadBatchChance * bad) +
            (1 - plan.Chance) * without;
        Assert.Equal(expected, BodySystem.DeathForecastFor(s, C, c, offers).Risk, 12);
        Assert.True(expected > tested);
    }

    [Fact]
    public void ReadsTheBottleABuyerWouldBeSoldTheOldLotBeforeTheNewRecipe()
    {
        var (s, c) = One(Clean, "elderly", "lots");
        double before = Forecast(s, c).Risk;
        // the recipe is changed to a strong one, but the mild bottles are still on the shelf
        s.Lab.Formulas[0].Components = Recipe(1, 1.5).ToList();
        Assert.Equal(before, Forecast(s, c).Risk);
        // sold out, with the new recipe on the fire: now it is the new bottle they will be sold
        s.Lab.Stock = [];
        s.Lab.Batches.Add(new Batch
        {
            Id = "b",
            FormulaId = s.Lab.Formulas[0].Id,
            Components = Recipe(1, 1.5).ToList(),
            ProcessId = "simple_mix",
            Bottles = 24,
            StartedTurn = 0,
            ReadyTurn = 1,
        });
        var strong = Forecast(s, c);
        Assert.True(strong.Risk > before * 5);
        Assert.True(strong.FromBottle > 0.05);
    }

    [Fact]
    public void ACravingRegularWithNothingToBuyIsAtRiskFromTheWantOfIt()
    {
        var (s, c) = One(OneOz, "labourer", "dry");
        c.Body.Dependency = 0.8;
        c.Body.Health = 2;
        s.Lab.Formulas[0].PriceCents = 100_000;
        var f = Forecast(s, c);
        Assert.Equal(1, f.Risk);
        Assert.True(f.FromBottle > 0.9);
    }

    // --- a wholesale offer against what the bottle costs ------------------------------------------

    [Fact]
    public void TheDruggistsOrderShowsWhatTheBottleCostsToMakeBesideWhatHePays()
    {
        var s = Shop(HonestRoot, ["soothes_nerves"], "druggist", 30);
        var o = Machine.Observe(s, C);
        var druggist = o.Investments.Single(i => i.Id == "druggists_order");
        Assert.Equal(20, o.Formulas[0].UnitCostCents);
        Assert.Equal(20, druggist.OrderUnitCostCents);
        // the round-11 min-maxer's offer: 17c a bottle for a remedy that costs 20c to make
        Assert.Equal(17, druggist.WholesalePriceCents);
        Assert.True(druggist.WholesalePriceCents < druggist.OrderUnitCostCents);
        Assert.Equal(20, o.Investments.Single(i => i.Id == "almanac").OrderUnitCostCents);
        Assert.Null(o.Investments.Single(i => i.Id == "shop_next_door").OrderUnitCostCents);
        var empty = Machine.Observe(Start("empty"), C);
        Assert.Null(empty.Investments.Single(i => i.Id == "druggists_order").OrderUnitCostCents);
    }

    // --- who the label disappointed ----------------------------------------------------------------

    [Fact]
    public void TheClaimThatFellFurthestShortIsTheOneNamed()
    {
        var m = C.Config.Market;
        double soothes = m.PromiseShare * C.ById.Claims["soothes_nerves"].Appeal;
        Assert.Equal(("soothes_nerves", soothes), Formulas.WorstPromise(["soothes_nerves"], "nerves", -5, 12, C));
        // made good, or not their complaint: nothing to name
        Assert.Null(Formulas.WorstPromise(["soothes_nerves"], "nerves", soothes + 1, 12, C));
        Assert.Null(Formulas.WorstPromise(["soothes_nerves"], "rheumatism", -5, 12, C));
        // a cure come due outweighs an ordinary promise; in its first month it has not yet failed
        string[] label = ["purifies_the_blood", "cures_consumption"];
        Assert.Equal(("cures_consumption", m.CureShare * C.ById.Claims["cures_consumption"].Appeal),
            Formulas.WorstPromise(label, "consumption", -5, 12, C));
        Assert.Equal("purifies_the_blood", Formulas.WorstPromise(label, "consumption", -5, 0, C)!.Value.ClaimId);
        Assert.Null(Formulas.WorstPromise(label, "consumption", 99, 0, C));
    }

    [Fact]
    public void TheMonthRecordsWhoWasDisappointedAndByWhichClaim()
    {
        var s = Shop(Clean, ["soothes_nerves", "cures_consumption"], "named");
        var c = s.Customers.First(x => x.Consumer == Consumers.Self);
        c.Ailment = "consumption";
        c.AilmentEndsTurn = null;
        var other = s.Customers.First(x => x.Consumer == Consumers.Self && x != c);
        other.Ailment = "dyspepsia";
        s.Customers = [c, other];
        s.Meta.Turn = 8;
        var ctx = Ctx(s, "n");
        var b = BottleOf(s, Clean);
        ctx.Scratch.Purchases[c.Id] = [b, b];
        ctx.Scratch.Purchases[other.Id] = [b];
        BodySystem.BodyPhase.Run(ctx);
        Assert.Equal(1, s.Month.Disappointed);
        Assert.Equal(new DisappointedRegular(c.Id, c.Name, "cures_consumption"), Assert.Single(s.Month.DisappointedRegulars));
    }

    [Fact]
    public void TheLedgerKeepsTheListOneEntryForEachRegularCounted()
    {
        var s = Shop(Clean, ["cures_everything"], "ledger");
        for (int m = 0; m < 6; m++)
        {
            s.Lab.Stock[0].Bottles = 200;
            (s, _) = Game.EndTurn(s, C);
            var e = s.Ledger[^1];
            Assert.Equal(e.Disappointed, e.DisappointedRegulars.Count);
            foreach (var d in e.DisappointedRegulars)
            {
                Assert.Equal("cures_everything", d.ClaimId);
                Assert.True(d.Name.Length > 3);
            }
        }
        Assert.True(s.Ledger.Sum(e => e.Disappointed) > 5);
    }

    // --- words a newcomer guesses at -------------------------------------------------------------

    [Fact]
    public void EveryProcessSaysInOnePlainLineWhatItDoesToTheBottle()
    {
        foreach (var p in C.Processes)
        {
            Assert.True(C.Strings.TryGetValue($"process.{p.Id}.description", out var text), p.Id);
            Assert.True(text!.Length > 40, p.Id);
        }
        Assert.Matches(new Regex("nothing|as they are", RegexOptions.IgnoreCase), C.Strings["process.simple_mix.description"]);
        Assert.Matches(new Regex("stronger", RegexOptions.IgnoreCase), C.Strings["process.steep.description"]);
        Assert.Matches(new Regex("bitter", RegexOptions.IgnoreCase), C.Strings["process.steep.description"]);
    }

    [Fact]
    public void CalomelAndFowlersSolutionSayWhatTheyAre()
    {
        Assert.Matches(new Regex("mercury", RegexOptions.IgnoreCase), C.Strings["ingredient.calomel.description"]);
        Assert.Matches(new Regex("arsenic", RegexOptions.IgnoreCase), C.Strings["ingredient.fowlers_solution.description"]);
    }
}
