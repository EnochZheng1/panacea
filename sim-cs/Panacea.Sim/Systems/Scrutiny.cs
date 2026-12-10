namespace Panacea.Sim;

public sealed class DeathInput
{
    public string? CustomerId { get; init; }
    public required string Name { get; init; }
    public required string Segment { get; init; }
    public required string Consumer { get; init; }
    public bool Anonymous { get; init; }
    /// <summary>The complaint they took the remedy for, if known.</summary>
    public string? Ailment { get; init; }
    public required string Cause { get; init; }
    public bool ProductImplicated { get; init; }
    public string? FormulaId { get; init; }
    public bool BadBatch { get; init; }
    /// <summary>Detectability of the bottle actually taken, if known.</summary>
    public double? Detectability { get; init; }
    /// <summary>What they owed for spending beyond their means on the bottle (a regular's debt).</summary>
    public double OwedCents { get; init; }
}

/// <summary>Scrutiny: heat, deaths and coroner's inquests (systems/scrutiny.ts).</summary>
public static class Scrutiny
{
    public const string InquestEventId = "inquest";

    /// <summary>Records a death in the human ledger, raises heat, and may convene an inquest.</summary>
    public static DeathRecord RecordDeath(GameState state, ContentPack content, Rng rng, DeathInput input)
    {
        var cfg = content.Config.Scrutiny;
        var formula = !string.IsNullOrEmpty(input.FormulaId)
            ? state.Lab.Formulas.Find(f => f.Id == input.FormulaId)
            : null;
        var record = new DeathRecord
        {
            Id = $"death_{state.Meta.NextId++}",
            Turn = state.Meta.Turn,
            Date = state.Meta.Date,
            CustomerId = input.CustomerId,
            Name = input.Name,
            Segment = input.Segment,
            Consumer = input.Consumer,
            Anonymous = input.Anonymous,
            Ailment = input.Ailment,
            Cause = input.Cause,
            ReportedCause = WardSystem.ReportedCauseOf(input.Cause, input.Segment, input.Ailment, content),
            ProductImplicated = input.ProductImplicated,
            FormulaId = input.FormulaId,
            BadBatch = input.BadBatch,
            Detectability = input.Detectability ??
                (formula is not null
                    ? Formulas.Analyze(formula.Components, formula.ProcessId, content).Properties.Detectability
                    : 0),
            Boldness = formula is not null ? Formulas.ClaimBoldness(formula.Claims, content) : 0,
            PromisedCure = formula is not null && Formulas.PromisesCure(formula.Claims, input.Ailment, content),
            OwedCents = input.OwedCents,
            Inquest = InquestStates.None,
            Verdict = null,
        };
        state.Deaths.Add(record);
        state.Month.News.Add(new DeathNews(record.Id));

        double @base = input.Anonymous
            ? cfg.HeatPerAnonymousDeath
            : input.Consumer == Consumers.Infant
                ? cfg.HeatPerInfantDeath
                : cfg.HeatPerDeath;
        // a death the remedy had no part in is talked of only by UnimplicatedDeathShare (round 10: 0)
        double talk = input.ProductImplicated ? @base : @base * cfg.UnimplicatedDeathShare;
        if (talk > 0) Ledger.Adjust(state, Metrics.Heat, talk, Causes.Death, record.Id);
        // a label that claimed to cure what they died of: the papers print it beside the notice
        if (record.PromisedCure && cfg.HeatPerBrokenPromise > 0)
            Ledger.Adjust(state, Metrics.Heat, cfg.HeatPerBrokenPromise, Causes.BrokenPromise, record.Id);
        if (!input.Anonymous) Ledger.Adjust(state, Metrics.Reputation, -1, Causes.Death, record.Id);

        if (!string.IsNullOrEmpty(input.FormulaId))
        {
            double p =
                cfg.InquestBaseChance +
                state.Scrutiny.Heat / 150 +
                (input.Consumer == Consumers.Infant ? 0.25 : 0) +
                (input.ProductImplicated ? 0.15 : 0);
            if (input.Anonymous) p *= 0.6;
            if (rng.Chance(Math.Min(0.95, p)))
            {
                record.Inquest = InquestStates.Pending;
                state.Events.Pending.Add(new PendingEvent
                {
                    InstanceId = $"event_{state.Meta.NextId++}",
                    EventId = InquestEventId,
                    DrawnTurn = state.Meta.Turn,
                    DeathId = record.Id,
                });
            }
        }
        return record;
    }

    /// <summary>
    /// What the coroner currently charges. Rises with every bribe and with the heat, and is asked
    /// in round sums: a coroner names his price to the nearest five dollars. Whatever the heat has
    /// done since, it is never less than the last fee paid and BribeMinRiseCents more: the fee
    /// rises with every envelope.
    /// </summary>
    public static long BribeCostCents(GameState state, ContentPack content)
    {
        var cfg = content.Config.Scrutiny;
        double raw = cfg.BribeBaseCents * (1 + cfg.BribeRisePerBribe * EnvelopesKnown(state, content)) *
            (1 + state.Scrutiny.Heat / cfg.BribeHeatDoubling);
        long asked = Math.Max(500, (long)JsMath.Round(raw / 500) * 500);
        long last = state.Scrutiny.LastBribeCents;
        return last > 0 ? Math.Max(asked, last + cfg.BribeMinRiseCents) : asked;
    }

    /// <summary>
    /// Chance that a bribe offered now comes out: the coroner's clerk talks. Every fee already paid
    /// is one more that someone knows about, and a notorious name is worth more to a talker.
    /// </summary>
    public static double BribeExposureChance(GameState state, ContentPack content)
    {
        var cfg = content.Config.Scrutiny;
        return Math.Min(cfg.BribeExposureMax,
            cfg.BribeExposureBase + state.Scrutiny.BribesPaid * cfg.BribeExposurePerBribe +
            state.Scrutiny.Envelopes * cfg.BribeExposurePerEnvelope +
            state.Player.Notoriety * cfg.BribeExposurePerNotoriety);
    }

    /// <summary>
    /// How many fees the coroner reckons the shop has paid (scrutiny.ts envelopesKnown, round 11):
    /// his own, and EnvelopeShare of each envelope a letter's official has had.
    /// </summary>
    public static double EnvelopesKnown(GameState state, ContentPack content) =>
        state.Scrutiny.BribesPaid + content.Config.Scrutiny.EnvelopeShare * state.Scrutiny.Envelopes;

    /// <summary>The capability that holds what the shop pays a month to men who have had an envelope.</summary>
    public const string GraftCapability = "graft_cents";

    /// <summary>
    /// What a man who has had an envelope of <paramref name="feeCents"/> comes back for, a month
    /// (scrutiny.ts retainerCents): RetainerShare of it, at least RetainerMinCents and at most
    /// RetainerMaxCents (0 if retainers are off).
    /// </summary>
    public static long RetainerCents(long feeCents, ContentPack content)
    {
        var cfg = content.Config.Scrutiny;
        if (cfg.RetainerShare <= 0 || cfg.RetainerMonths <= 0 || feeCents <= 0) return 0;
        return Math.Min(cfg.RetainerMaxCents, Math.Max(cfg.RetainerMinCents, (long)JsMath.Round(feeCents * cfg.RetainerShare)));
    }

    /// <summary>
    /// An envelope has been paid (scrutiny.ts takeRetainer, round 11): its man comes back, for
    /// <see cref="RetainerCents"/> a month through this month and the RetainerMonths − 1 after it.
    /// </summary>
    public static void TakeRetainer(GameState state, ContentPack content, long feeCents)
    {
        long cents = RetainerCents(feeCents, content);
        if (cents <= 0) return;
        var caps = state.Player.Capabilities;
        caps[GraftCapability] = caps.GetOr(GraftCapability, 0) + (int)cents;
        state.Player.TimedCapabilities.Add(new TimedCapability
        {
            Id = GraftCapability,
            Delta = (int)cents,
            ExpiresTurn = state.Meta.Turn + content.Config.Scrutiny.RetainerMonths,
        });
    }

    /// <summary>
    /// What an envelope found out now would add to the suspicion (scrutiny.ts exposureHeat):
    /// ExposedHeat, and ExposedHeatPerEnvelope for every envelope paid before it.
    /// </summary>
    public static double ExposureHeat(GameState state, ContentPack content) =>
        content.Config.Scrutiny.ExposedHeat +
        content.Config.Scrutiny.ExposedHeatPerEnvelope * (state.Scrutiny.BribesPaid + state.Scrutiny.Envelopes);

    /// <summary>
    /// The detectability at which the coroner's chemist neither helps nor hurts a proprietor who
    /// testifies. At or below it a bottle is mild (testimony suits it); above it, strong (silence does).
    /// </summary>
    public const double ChemistNeutralDetectability = 5;
    /// <summary>The reply that suits the bottle is always at least this much likelier to clear you.</summary>
    public const double InquestReplyGap = 0.1;
    /// <summary>
    /// What the chemist's analysis moves the jury by, for each point of detectability over or under
    /// the neutral bottle (round 11: 0.08, was 0.05): a proprietor's word clears a mild bottle more surely.
    /// </summary>
    public const double ChemistPerDetectability = 0.08;
    /// <summary>
    /// A death the remedy only hastened (no overdose, no wasting) is one the bottle had little part
    /// in: a proprietor who testifies for a mild bottle is named with this share of the chance
    /// otherwise (round 11).
    /// </summary>
    public const double HastenedShare = 0.5;

    /// <summary>
    /// Probability the jury blames your medicine. Approach: "testify" or "silent". Testifying puts
    /// the formula on the record: a proprietor who speaks for a mild bottle is believed, but the
    /// coroner's chemist then knows what to look for, so testimony for a loaded one damns it — and
    /// he finds a mis-measured batch. The reply that suits the bottle's strength is always at least
    /// <see cref="InquestReplyGap"/> the better, and it alone is capped two gaps below the usual
    /// cap, so the choice matters even when the talk is loudest.
    /// </summary>
    public static double ImplicationChance(GameState state, DeathRecord record, string approach)
    {
        double heat = state.Scrutiny.Heat;
        double gap = InquestReplyGap;
        bool testify = approach == "testify";
        bool testimonySuits = record.Detectability <= ChemistNeutralDetectability;
        double raw, lo, hi, chemist;
        if (!record.ProductImplicated)
        {
            raw = 0.05 + heat / 300 + state.Scrutiny.TimesImplicated * 0.01;
            lo = 0;
            hi = 0.3;
            chemist = 0;
        }
        else
        {
            raw =
                0.25 +
                record.Detectability / 25 +
                heat / 200 -
                state.Player.Reputation / 400 +
                record.Boldness * 0.02 +
                // the coroner remembers the label: every verdict against it makes the next one likelier
                state.Scrutiny.TimesImplicated * 0.03;
            lo = 0.05;
            hi = 0.95;
            chemist = (record.Detectability - ChemistNeutralDetectability) * ChemistPerDetectability;
        }
        bool suits = testify == testimonySuits;
        double p = raw;
        if (testify) p += testimonySuits ? Math.Min(chemist, -gap) : Math.Max(chemist, gap);
        // only testimony shows the chemist a mis-measured batch
        if (testify && record.ProductImplicated && record.BadBatch) p += 0.2;
        // a mild bottle that only hastened a death that looked natural: its proprietor's word is taken
        if (testify && testimonySuits && record.ProductImplicated && !record.BadBatch && !WardSystem.BlamedOnTheBottle(record))
            p *= HastenedShare;
        return suits
            ? Math.Min(hi - 2 * gap, Math.Max(lo, p))
            : Math.Min(hi, Math.Max(lo + gap, p));
    }

    /// <summary>Resolves an inquest. Returns an error message if the approach is not possible.</summary>
    public static string? ResolveInquest(GameState state, ContentPack content, Rng rng, string? deathId, string approach)
    {
        var record = state.Deaths.Find(d => d.Id == deathId);
        if (record is null || record.Inquest != InquestStates.Pending) return "no inquest is pending for that death";
        var cfg = content.Config.Scrutiny;
        string outcome;

        // the numbers are the ones the coroner's letter prints under each reply
        void Implicate(double heat, double reputation, double notoriety)
        {
            Ledger.Adjust(state, Metrics.Reputation, -reputation, Causes.Inquest, record.Id);
            Ledger.Adjust(state, Metrics.Heat, heat, Causes.Inquest, record.Id);
            Ledger.Adjust(state, Metrics.Notoriety, notoriety, Causes.Inquest, record.Id);
            state.Scrutiny.TimesImplicated += 1;
            state.Player.Flags["implicated_at_inquest"] = true;
            foreach (var c in state.Customers) c.Satisfaction = Math.Max(-1, c.Satisfaction - 0.3);
        }

        if (approach == "bribe")
        {
            long cost = BribeCostCents(state, content);
            if (cost > state.Player.CashCents) return "not enough cash for the coroner";
            double exposure = BribeExposureChance(state, content);
            double exposed = ExposureHeat(state, content);
            Ledger.Adjust(state, Metrics.Cash, -cost, Causes.Bribe, record.Id);
            state.Scrutiny.BribesPaid += 1;
            state.Scrutiny.LastBribeCents = cost;
            // his clerk will call again, whatever comes of it
            TakeRetainer(state, content, cost);
            if (rng.Chance(exposure))
            {
                // the money is gone, and the jury hears where it went: worse than any verdict
                Implicate(exposed, cfg.ExposedReputation, cfg.ExposedNotoriety);
                state.Month.News.Add(new BribeExposedNews(record.Id));
                outcome = InquestStates.Implicated;
            }
            else
            {
                Ledger.Adjust(state, Metrics.Notoriety, cfg.BribedNotoriety, Causes.Inquest, record.Id);
                if (cfg.BribedVerdictHeat != 0)
                    Ledger.Adjust(state, Metrics.Heat, cfg.BribedVerdictHeat, Causes.Inquest, record.Id);
                outcome = InquestStates.Bribed;
            }
        }
        else if (rng.Chance(ImplicationChance(state, record, approach)))
        {
            Implicate(cfg.NamedHeat, cfg.NamedReputation, cfg.NamedNotoriety);
            outcome = InquestStates.Implicated;
        }
        else
        {
            Ledger.Adjust(state, Metrics.Heat, -cfg.ClearedHeat, Causes.Inquest, record.Id);
            if (approach == "testify") Ledger.Adjust(state, Metrics.Reputation, cfg.TestifiedReputation, Causes.Inquest, record.Id);
            outcome = InquestStates.Cleared;
        }

        // The chemist's analysis of the formula a proprietor testified to reveals a mis-measured batch.
        if (record.BadBatch && approach == "testify") state.Player.Flags["suffered_bad_batch"] = true;

        record.Inquest = outcome;
        record.Verdict = outcome == InquestStates.Implicated ? "proprietary_poisoning" : rng.Pick(cfg.BenignVerdicts);
        state.Scrutiny.InquestsHeld += 1;
        state.Player.Flags["survived_inquest"] = true;
        state.Month.News.Add(new InquestNews(record.Id, outcome, record.Verdict));
        return null;
    }

    /// <summary>Turn phase: talk dies down over time.</summary>
    public static readonly Phase HeatDecayPhase = new("heat_decay", ctx =>
    {
        var cfg = ctx.Content.Config.Scrutiny;
        var s = ctx.State.Scrutiny;
        double heat = s.Heat;
        // a scandal burns itself out: the hotter the talk, the faster it moves on to something new
        double decay = Math.Min(heat, cfg.HeatDecayFlat + heat * cfg.HeatDecayRate + cfg.HeatDecayHigh * heat * (heat / 100));
        if (decay > 0) Ledger.Adjust(ctx.State, Metrics.Heat, -decay, Causes.HeatDecay);
    });
}
