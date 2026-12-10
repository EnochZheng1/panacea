namespace Panacea.Sim;

/// <summary>The body model (systems/body.ts).</summary>
public static class BodySystem
{
    private readonly record struct MonthOutcome(bool Died, bool Left, bool Complaint);

    public static readonly Phase BodyPhase = new("body", ctx =>
    {
        var state = ctx.State;
        var content = ctx.Content;
        var rng = ctx.Rng;
        var scratch = ctx.Scratch;
        var analyses = new Dictionary<string, FormulaAnalysis>(StringComparer.Ordinal);
        FormulaAnalysis AnalysisOf(Bought b)
        {
            if (!analyses.TryGetValue(b.LotId, out var a))
            {
                a = Formulas.Analyze(b.Components, b.ProcessId, content);
                analyses[b.LotId] = a;
            }
            return a;
        }

        double wordOfMouth = 0;
        int complaints = 0;
        var departed = new HashSet<string>(StringComparer.Ordinal);

        foreach (var c in state.Customers)
        {
            var outcome = MonthForCustomer(state, content, rng, c,
                scratch.Purchases.TryGetValue(c.Id, out var p) ? p : [], AnalysisOf);
            if (outcome.Complaint) complaints += 1;
            if (outcome.Died || outcome.Left) departed.Add(c.Id);
            if (!outcome.Died) wordOfMouth += c.Satisfaction;
        }

        // Anonymous walk-ins: one bottle, no tolerance. A strong enough bottle still kills.
        foreach (var w in scratch.WalkIns)
        {
            var a = AnalysisOf(w.Bought);
            if (!content.ById.Segments.TryGetValue(w.SegmentId, out var seg)) continue;
            string consumer = content.ById.Ailments.TryGetValue(w.AilmentId, out var ail) ? ail.Consumer : Consumers.Self;
            var dose = Pharmacology.DoseContextFor(consumer, seg.Id, w.Bought.Potency, content);
            double danger = Pharmacology.AcuteDanger(a, Pharmacology.ZeroTolerance(), dose, content);
            if (rng.Chance(Pharmacology.OverdoseChance(danger, seg.BaseHealth)))
            {
                Scrutiny.RecordDeath(state, content, rng, new DeathInput
                {
                    CustomerId = null,
                    Name = "",
                    Segment = seg.Id,
                    Consumer = consumer,
                    Anonymous = true,
                    Ailment = w.AilmentId,
                    Cause = DeathCauses.Overdose,
                    ProductImplicated = true,
                    FormulaId = w.Bought.FormulaId,
                    BadBatch = w.Bought.BadBatch,
                    Detectability = a.Properties.Detectability,
                });
            }
        }

        state.Customers = state.Customers.Where(c => !departed.Contains(c.Id)).ToList();
        state.Stats.Complaints += complaints;
        state.Month.Complaints += complaints;
        if (complaints > 0)
        {
            Ledger.Adjust(state, Metrics.Heat, complaints * content.Config.Scrutiny.HeatPerComplaint, Causes.Complaints);
            Ledger.Adjust(state, Metrics.Reputation, -0.15 * complaints, Causes.Complaints);
        }
        double wom = Math.Max(-2, Math.Min(2, 0.08 * wordOfMouth));
        if (wom != 0) Ledger.Adjust(state, Metrics.Reputation, wom, Causes.WordOfMouth);
        double drift = (content.Config.ReputationBaseline - state.Player.Reputation) * content.Config.ReputationDrift;
        if (Math.Abs(drift) > 1e-9) Ledger.Adjust(state, Metrics.Reputation, drift, Causes.ReputationDrift);
    });

    /// <summary>What a body has taken so far this month (body.ts Intake; see <see cref="AbsorbBottle"/>).</summary>
    public sealed class Intake
    {
        /// <summary>Habit taken, by drug class: the bottles' habit × their strength × the dose given.</summary>
        public DrugValues Habit { get; } = Pharmacology.ZeroTolerance();
        /// <summary>Metals and the like taken, which stay in the body.</summary>
        public double Load { get; set; }
        /// <summary>Harm the bottles did to the health outright.</summary>
        public double AcuteHarm { get; set; }
        /// <summary>The habit of the most habit-forming bottle taken.</summary>
        public double StrongestHabit { get; set; }
        public int Bottles { get; set; }
    }

    /// <summary>
    /// A bottle that did not kill is taken in (body.ts absorbBottle): what its danger costs the
    /// health, and what it adds to the month's intake. Changes body.Health and the intake.
    /// </summary>
    public static void AbsorbBottle(Body body, FormulaAnalysis a, DoseContext dose, double danger, Intake intake, ContentPack content)
    {
        double harm = Math.Max(0, danger - 0.3 * Pharmacology.DangerThreshold(body.Health)) * content.Config.Body.AcuteHarm;
        body.Health -= harm;
        intake.AcuteHarm += harm;
        intake.StrongestHabit = Math.Max(intake.StrongestHabit, a.Properties.Habit);
        intake.Bottles += 1;
        foreach (var cls in DrugClasses.All)
            intake.Habit[cls] += a.ByClass[cls].Habit * dose.Potency * dose.DoseScale;
        intake.Load += a.Properties.Accumulation * dose.Potency * dose.DoseScale * dose.Vulnerability;
    }

    /// <summary>How a body stands when the month's bottles are taken (body.ts Settled).</summary>
    public readonly record struct Settled(
        double HabitTotal, // the habit taken this month, all classes together
        bool Weaning,
        bool Withdrawal,
        double ChronicHarm,
        double ProductHarm, // harm the remedy did this month: the bottles', the metals', the want of a dose
        double Drift, // the complaint's own drift in health a month
        double Hazard); // while the health holds: the chance of dying this month in the ordinary way

    /// <summary>
    /// The month's end for one body (body.ts settleBody): tolerance and dependency follow what was
    /// taken, a dose missed tells, the metals and the complaint wear the health, and it mends a
    /// little if nothing harmed it. Changes the body; the month's deaths and the death forecast both
    /// go through here.
    /// </summary>
    public static Settled SettleBody(string consumer, string segment, string ailmentId, Body body, Intake intake, ContentPack content)
    {
        var cfg = content.Config.Body;
        content.ById.Segments.TryGetValue(segment, out var seg);
        content.ById.Ailments.TryGetValue(ailmentId, out var ailment);

        // Tolerance and dependency.
        foreach (var cls in DrugClasses.All)
        {
            body.Tolerance[cls] = body.Tolerance[cls] * (1 - cfg.ToleranceDecay) + cfg.ToleranceGain * intake.Habit[cls];
        }
        double habitTotal = 0;
        foreach (var cls in DrugClasses.All) habitTotal = habitTotal + intake.Habit[cls];
        double before = body.Dependency;
        // Weaning (round 10): a regular still dependent on an old recipe whose bottles this month were
        // all mild loses WeaningDecay of the dependency a month; otherwise a habit fades slowly, and
        // slower still while anything habit-forming is taken.
        bool weaning = intake.Bottles > 0 && intake.StrongestHabit < cfg.HabitFloor && before > cfg.MildDependencyCap;
        double dependencyDecay = weaning ? cfg.WeaningDecay : cfg.DependencyDecay * (habitTotal > 0 ? 0.3 : 1);
        body.Dependency = Clamp01(
            before + cfg.DependencyGain * habitTotal * (1 - before) - dependencyDecay * before);
        // A mild bottle (habit under HabitFloor, as the assay reads it: "none") gives a taste for it,
        // never a craving: it can build dependency up to MildDependencyCap and no further.
        if (intake.StrongestHabit < cfg.HabitFloor && body.Dependency > before)
            body.Dependency = Math.Max(before, Math.Min(body.Dependency, cfg.MildDependencyCap));
        bool withdrawal = body.Dependency > cfg.WithdrawalThreshold && habitTotal < body.Dependency * 2;
        if (withdrawal) body.Health -= cfg.WithdrawalHarm;

        // Accumulated toxins, the illness itself, and recovery.
        body.Load = body.Load * (1 - cfg.LoadDecay) + intake.Load;
        double chronicHarm = Math.Max(0, body.Load - cfg.LoadSafe) * cfg.LoadHarm;
        body.Health -= chronicHarm;
        double drift = ailment?.HealthDriftPerMonth ?? 0;
        body.Health += drift;
        if (intake.AcuteHarm == 0 && chronicHarm == 0 && !withdrawal && body.Health < body.BaseHealth)
        {
            body.Health += (body.BaseHealth - body.Health) * cfg.Recovery;
        }
        body.Health = Math.Min(100, body.Health);
        double productHarm = intake.AcuteHarm + chronicHarm + (withdrawal ? cfg.WithdrawalHarm : 0);

        // Ordinary causes, made likelier by poor health.
        double weak = body.Health < 40 ? 1 + (40 - body.Health) / 10 : 1;
        double hazard =
            (seg?.NaturalHazard ?? 0.002) *
            (ailment?.MortalityMultiplier ?? 1) *
            (consumer == Consumers.Infant ? 2 : 1) *
            weak;
        return new Settled(habitTotal, weaning, withdrawal, chronicHarm, productHarm, drift, hazard);
    }

    /// <summary>
    /// The chance a household complains of a regular's habit this month (body.ts
    /// familyComplaintChance, round 11): only of one who craves, by FamilyComplaint × the habit they
    /// took × their dependency.
    /// </summary>
    public static double FamilyComplaintChance(double dependency, double habitTotal, ContentPack content)
    {
        var cfg = content.Config.Body;
        if (dependency <= cfg.WithdrawalThreshold || habitTotal <= 0) return 0;
        return Math.Min(cfg.FamilyComplaintMax, cfg.FamilyComplaint * habitTotal * dependency);
    }

    private static MonthOutcome MonthForCustomer(GameState state, ContentPack content, Rng rng, Customer c,
        IReadOnlyList<Bought> bought, Func<Bought, FormulaAnalysis> analysisOf)
    {
        var cfg = content.Config.Body;
        var body = c.Body;
        content.ById.Ailments.TryGetValue(c.Ailment, out var ailment);
        var intake = new Intake();
        double reliefSum = 0;
        string? lastFormula = null;
        bool lastBadBatch = false;
        double? lastDetectability = null;

        MonthOutcome Die(string cause, bool productImplicated)
        {
            Scrutiny.RecordDeath(state, content, rng, new DeathInput
            {
                CustomerId = c.Id,
                Name = c.Name,
                Segment = c.Segment,
                Consumer = c.Consumer,
                Anonymous = false,
                Ailment = c.Ailment,
                Cause = cause,
                ProductImplicated = productImplicated,
                FormulaId = lastFormula ?? RecentFormula(state, c),
                BadBatch = lastBadBatch,
                Detectability = lastDetectability,
                OwedCents = c.DebtCents,
            });
            if (c.Consumer == Consumers.Infant)
            {
                state.Stats.CustomersLost += 1;
                state.Month.News.Add(new CustomerLeftNews(c.Id, c.Name, LeaveReasons.Bereaved));
            }
            return new MonthOutcome(c.Consumer == Consumers.Self, c.Consumer == Consumers.Infant, false);
        }

        // 1. Each bottle taken this month.
        foreach (var b in bought)
        {
            var a = analysisOf(b);
            lastFormula = b.FormulaId;
            lastDetectability = a.Properties.Detectability;
            lastBadBatch = lastBadBatch || b.BadBatch;
            var dose = Pharmacology.DoseContextFor(c.Consumer, c.Segment, b.Potency, content);
            reliefSum += Pharmacology.ReliefScore(a, body.Tolerance, c.Profile);
            double danger = Pharmacology.AcuteDanger(a, body.Tolerance, dose, content);
            if (rng.Chance(Pharmacology.OverdoseChance(danger, body.Health))) return Die(DeathCauses.Overdose, true);
            AbsorbBottle(body, a, dose, danger, intake, content);
        }

        // 2–3. Tolerance and dependency; accumulated toxins, the illness itself, and recovery.
        var settled = SettleBody(c.Consumer, c.Segment, c.Ailment, body, intake, content);
        bool withdrawal = settled.Withdrawal;
        double chronicHarm = settled.ChronicHarm;
        double productHarm = settled.ProductHarm;
        double drift = settled.Drift;
        c.Weaning = settled.Weaning;
        c.InWithdrawal = withdrawal;

        // 4. Death from wasting, or from ordinary causes made likelier by poor health.
        if (body.Health <= 0)
        {
            string cause = chronicHarm > 0 && chronicHarm >= -drift
                ? DeathCauses.Poisoning
                : intake.AcuteHarm > 0
                    ? DeathCauses.Overdose
                    : DeathCauses.Disease;
            return Die(cause, productHarm > 0);
        }
        if (rng.Chance(settled.Hazard)) return Die(DeathCauses.Natural, body.Load > cfg.LoadSafe || productHarm > 0);

        // The habit shows (round 11): a craving regular's household may complain of the bottle.
        double pFamily = FamilyComplaintChance(body.Dependency, settled.HabitTotal, content);
        bool familyComplaint = pFamily > 0 && rng.Chance(pFamily);
        if (familyComplaint) state.Month.FamilyComplaints += 1;

        // 5. Satisfaction.
        if (bought.Count > 0)
        {
            double felt = (reliefSum / bought.Count) * (1 + 0.5 * (bought.Count - 1));
            double relief = felt - (ailment?.Severity ?? 3);
            // a label that claims to cure the complaint raised what they expected (round 10), less for
            // a regular who craves the bottle (by then the label is not what they come in for)
            double shortfall = 0;
            (string ClaimId, double Shortfall)? worst = null;
            double reads = 1 - body.Dependency;
            int months = state.Meta.Turn - c.JoinedTurn;
            foreach (var b in bought)
            {
                var claims = state.Lab.Formulas.Find(f => f.Id == b.FormulaId)?.Claims ?? (IReadOnlyList<string>)[];
                shortfall += reads * Formulas.PromiseShortfall(claims, c.Ailment, relief, months, content) / bought.Count;
                var w = Formulas.WorstPromise(claims, c.Ailment, relief, months, content);
                if (w is not null && (worst is null || w.Value.Shortfall > worst.Value.Shortfall)) worst = w;
            }
            if (shortfall > 0)
            {
                state.Month.Disappointed += 1;
                // who, and by which claim on the label (round 11: the paper can name them)
                if (worst is not null)
                    state.Month.DisappointedRegulars.Add(new DisappointedRegular(c.Id, c.Name, worst.Value.ClaimId));
            }
            double judged = relief - content.Config.Market.Disappointment * shortfall;
            c.Satisfaction = 0.6 * c.Satisfaction + 0.4 * DMath.Tanh(judged / 3);
        }
        else
        {
            c.Satisfaction *= 0.8;
        }
        if (withdrawal) c.Satisfaction -= 0.4;
        c.Satisfaction = Math.Max(-1, Math.Min(1, c.Satisfaction));
        // A regular ruined by the habit has a family, and the family complains.
        bool complaint = withdrawal || (bought.Count > 0 && c.Satisfaction < -0.3) || Market.IsRuined(c, content) || familyComplaint;

        // 6. Does the customer keep coming?
        string? reason = null;
        if (c.AilmentEndsTurn is int ends && state.Meta.Turn >= ends && body.Dependency < 0.5)
        {
            reason = LeaveReasons.Recovered;
        }
        else if (body.Dependency < cfg.WithdrawalThreshold && c.Satisfaction < -0.4 && rng.Chance(cfg.LapseChance))
        {
            reason = LeaveReasons.Dissatisfied;
        }
        else if (body.Dependency < cfg.WithdrawalThreshold &&
                 (c.LastPurchaseTurn is int last ? state.Meta.Turn - last : state.Meta.Turn - c.JoinedTurn) >= 3)
        {
            reason = LeaveReasons.Drifted;
        }
        else if (WardSystem.FrightenedAway(state, c, content, rng))
        {
            // a regular who is not hooked hears what the ward says of the bottle, and goes elsewhere
            reason = LeaveReasons.Afraid;
        }
        if (reason is not null)
        {
            state.Stats.CustomersLost += 1;
            state.Month.News.Add(new CustomerLeftNews(c.Id, c.Name, reason));
            return new MonthOutcome(false, true, complaint);
        }
        return new MonthOutcome(false, false, complaint);
    }

    /// <summary>A regular's chance of dying next month (body.ts DeathForecast; see <see cref="DeathForecastFor"/>).</summary>
    public readonly record struct DeathForecast(
        double Risk, // the chance they (or the infant in their care) die next month, 0..1
        double FromBottle); // the part of it due to the bottle: Risk less what it would be had they never taken it

    /// <summary>
    /// The chance a body dies in a month in which it takes these bottles at this strength (body.ts
    /// monthDeathChance): each bottle may kill outright, the month may wear the health to nothing,
    /// and the ordinary hazard follows. The same steps as the month itself (<see cref="AbsorbBottle"/>,
    /// <see cref="SettleBody"/>), on a copy of the body. With <paramref name="clean"/>, as if they
    /// had never taken the remedy: no habit, no metals in the body.
    /// </summary>
    public static double MonthDeathChance(Customer c, IReadOnlyList<FormulaAnalysis> bottles, double potency, ContentPack content, bool clean = false)
    {
        var body = new Body
        {
            Health = c.Body.Health,
            BaseHealth = c.Body.BaseHealth,
            Tolerance = new DrugValues { Alcohol = c.Body.Tolerance.Alcohol, Opiate = c.Body.Tolerance.Opiate, Cocaine = c.Body.Tolerance.Cocaine },
            Dependency = clean ? 0 : c.Body.Dependency,
            Load = clean ? 0 : c.Body.Load,
        };
        var intake = new Intake();
        double survive = 1;
        foreach (var a in bottles)
        {
            var dose = Pharmacology.DoseContextFor(c.Consumer, c.Segment, potency, content);
            double danger = Pharmacology.AcuteDanger(a, body.Tolerance, dose, content);
            survive *= 1 - Pharmacology.OverdoseChance(danger, body.Health);
            AbsorbBottle(body, a, dose, danger, intake, content);
        }
        var settled = SettleBody(c.Consumer, c.Segment, c.Ailment, body, intake, content);
        if (body.Health <= 0) return 1;
        return 1 - survive * (1 - Math.Min(1, settled.Hazard));
    }

    /// <summary>
    /// The chance a regular dies next month given the bottle on the shelf now (body.ts
    /// deathForecast, round 11), by the code the month uses. They come in and buy with the chance
    /// and in the number the counter would sell them (<see cref="Market.PurchasePlan"/>); a month
    /// they do not, a dose missed tells. The bottle is taken at its labelled strength, with the
    /// chance of a mis-measured batch (at the middle of its strength) unless every batch is tested:
    /// the forecast never knows whether a bottle already on the shelf is one. FromBottle is the part
    /// the remedy adds: the whole, less the chance had they never taken it.
    /// </summary>
    public static DeathForecast DeathForecastFor(GameState state, ContentPack content, Customer c, IReadOnlyList<Offer> offers)
    {
        var plan = Market.PurchasePlan(state, offers, c, content);
        var bottles = plan.Bottles.Select(o => o.Analysis).ToList();
        var batches = content.Config.Batches;
        bool tested = state.Player.Capabilities.GetOr("quality_control", 0) > 0;
        double pBad = tested ? 0 : batches.BadBatchChance;
        double taking = MonthDeathChance(c, bottles, 1, content);
        if (pBad > 0 && bottles.Count > 0)
        {
            double bad = (batches.BadBatchPotency[0] + batches.BadBatchPotency[1]) / 2;
            taking = (1 - pBad) * taking + pBad * MonthDeathChance(c, bottles, bad, content);
        }
        double without = bottles.Count > 0 ? MonthDeathChance(c, [], 1, content) : taking;
        double risk = plan.Chance * taking + (1 - plan.Chance) * without;
        double never = MonthDeathChance(c, [], 1, content, true);
        return new DeathForecast(risk, Math.Max(0, risk - never));
    }

    /// <summary>The formula a customer took recently, to attribute a death in a month without purchases.</summary>
    private static string? RecentFormula(GameState state, Customer c)
    {
        if (c.LastPurchaseTurn is not int last || state.Meta.Turn - last > 6) return null;
        return c.LastFormulaId;
    }

    private static double Clamp01(double x) => Math.Max(0, Math.Min(1, x));
}
