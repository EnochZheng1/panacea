import { DRUG_CLASSES, type ContentPack, type DrugClass } from '@panacea/content';
import { CAUSES } from '../core/causes.ts';
import { tanh } from '../core/dmath.ts';
import { adjust } from '../core/ledger.ts';
import type { Rng } from '../core/rng.ts';
import type {
  Body,
  Bought,
  Customer,
  DeathCause,
  GameState,
  LeaveReason,
  Phase,
} from '../core/index.ts';
import { analyzeFormula, promiseShortfall, worstPromise, type FormulaAnalysis } from './formula.ts';
import { isRuined, purchasePlan, type Offer } from './market.ts';
import {
  acuteDanger,
  dangerThreshold,
  doseContextFor,
  overdoseChance,
  reliefScore,
  zeroTolerance,
  type DoseContext,
} from './pharmacology.ts';
import { recordDeath } from './scrutiny.ts';
import { frightenedAway } from './ward.ts';

/**
 * The body model. Each month, every regular takes the bottles they bought:
 *
 * - Tolerance (per drug class) blunts the felt effect, so the same dose works less over time,
 *   and partly protects against that class's toxicity.
 * - Dependency grows with habit-forming drugs; missing doses cause withdrawal.
 * - Acute danger is weighed against health: a strong enough bottle can kill outright. A drinker
 *   whose tolerance has faded (because you weakened the formula) is suddenly vulnerable again.
 * - Accumulating toxins (heavy metals) build up and wear health down slowly.
 *
 * Satisfaction compares felt relief with what the ailment demands. Unhappy, undependent
 * regulars drift away; dependent ones stay and complain.
 */

export const bodyPhase: Phase = {
  id: 'body',
  run({ state, content, rng, scratch }) {
    const analyses = new Map<string, FormulaAnalysis>();
    const analysisOf = (b: Bought) => {
      let a = analyses.get(b.lotId);
      if (!a) {
        a = analyzeFormula(b.components, b.processId, content);
        analyses.set(b.lotId, a);
      }
      return a;
    };

    let wordOfMouth = 0;
    let complaints = 0;
    const departed = new Set<string>();

    for (const c of state.customers) {
      const outcome = monthForCustomer(
        state,
        content,
        rng,
        c,
        scratch.purchases.get(c.id) ?? [],
        analysisOf,
      );
      if (outcome.complaint) complaints += 1;
      if (outcome.died || outcome.left) departed.add(c.id);
      if (!outcome.died) wordOfMouth += c.satisfaction;
    }

    // Anonymous walk-ins: one bottle, no tolerance. A strong enough bottle still kills.
    for (const w of scratch.walkIns) {
      const a = analysisOf(w.bought);
      const seg = content.byId.segments.get(w.segmentId);
      if (!a || !seg) continue;
      const consumer = content.byId.ailments.get(w.ailmentId)?.consumer ?? 'self';
      const dose = doseContextFor({ consumer, segment: seg.id }, w.bought.potency, content);
      const danger = acuteDanger(a, zeroTolerance(), dose, content);
      if (rng.chance(overdoseChance(danger, seg.baseHealth))) {
        recordDeath(state, content, rng, {
          customerId: null,
          name: '',
          segment: seg.id,
          consumer,
          anonymous: true,
          ailment: w.ailmentId,
          cause: 'overdose',
          productImplicated: true,
          formulaId: w.bought.formulaId,
          badBatch: w.bought.badBatch,
          detectability: a.properties.detectability,
        });
      }
    }

    state.customers = state.customers.filter((c) => !departed.has(c.id));
    state.stats.complaints += complaints;
    state.month.complaints += complaints;
    if (complaints > 0) {
      adjust(
        state,
        'heat',
        complaints * content.config.scrutiny.heatPerComplaint,
        CAUSES.complaints,
      );
      adjust(state, 'reputation', -0.15 * complaints, CAUSES.complaints);
    }
    const wom = Math.max(-2, Math.min(2, 0.08 * wordOfMouth));
    if (wom !== 0) adjust(state, 'reputation', wom, CAUSES.wordOfMouth);
    const { reputationBaseline, reputationDrift } = content.config;
    const drift = (reputationBaseline - state.player.reputation) * reputationDrift;
    if (Math.abs(drift) > 1e-9) adjust(state, 'reputation', drift, CAUSES.reputationDrift);
  },
};

interface MonthOutcome {
  died: boolean;
  left: boolean;
  complaint: boolean;
}

/** What a body has taken so far this month (see `absorbBottle`). */
export interface Intake {
  /** Habit taken, by drug class: the bottles' habit × their strength × the dose given. */
  habit: Record<DrugClass, number>;
  /** Metals and the like taken, which stay in the body. */
  load: number;
  /** Harm the bottles did to the health outright. */
  acuteHarm: number;
  /** The habit of the most habit-forming bottle taken. */
  strongestHabit: number;
  bottles: number;
}

export const newIntake = (): Intake => ({
  habit: zeroTolerance(),
  load: 0,
  acuteHarm: 0,
  strongestHabit: 0,
  bottles: 0,
});

/**
 * A bottle that did not kill is taken in: what its danger costs the health, and what it adds to
 * the month's intake. Changes `body.health` and `intake`.
 */
export function absorbBottle(
  body: Body,
  a: FormulaAnalysis,
  dose: DoseContext,
  danger: number,
  intake: Intake,
  content: ContentPack,
): void {
  const harm =
    Math.max(0, danger - 0.3 * dangerThreshold(body.health)) * content.config.body.acuteHarm;
  body.health -= harm;
  intake.acuteHarm += harm;
  intake.strongestHabit = Math.max(intake.strongestHabit, a.properties.habit);
  intake.bottles += 1;
  for (const cls of DRUG_CLASSES)
    intake.habit[cls] += a.byClass[cls].habit * dose.potency * dose.doseScale;
  intake.load += a.properties.accumulation * dose.potency * dose.doseScale * dose.vulnerability;
}

/** How a body stands when the month's bottles are taken (see `settleBody`). */
export interface Settled {
  /** The habit taken this month, all classes together. */
  habitTotal: number;
  weaning: boolean;
  withdrawal: boolean;
  chronicHarm: number;
  /** Harm the remedy did this month: the bottles', the metals', the want of a dose. */
  productHarm: number;
  /** The complaint's own drift in health a month. */
  drift: number;
  /** While the health holds (over 0): the chance of dying this month in the ordinary way. */
  hazard: number;
}

/**
 * The month's end for one body: tolerance and dependency follow what was taken, a dose missed
 * tells, the metals and the complaint wear the health, and it mends a little if nothing harmed
 * it. Changes `body`; the month's deaths and the death forecast both go through here.
 */
export function settleBody(
  c: Pick<Customer, 'consumer' | 'segment' | 'ailment'>,
  body: Body,
  intake: Intake,
  content: ContentPack,
): Settled {
  const cfg = content.config.body;
  const seg = content.byId.segments.get(c.segment);
  const ailment = content.byId.ailments.get(c.ailment);

  // Tolerance and dependency.
  for (const cls of DRUG_CLASSES) {
    body.tolerance[cls] =
      body.tolerance[cls] * (1 - cfg.toleranceDecay) + cfg.toleranceGain * intake.habit[cls];
  }
  const habitTotal = DRUG_CLASSES.reduce((s, cls) => s + intake.habit[cls], 0);
  const before = body.dependency;
  // Weaning (round 10): a regular still dependent on an old recipe whose bottles this month were
  // all mild loses `weaningDecay` of the dependency a month, so the craving is gone within a
  // season of the narcotic leaving the bottle. Otherwise a habit fades slowly, and slower still
  // while anything habit-forming is taken.
  const weaning =
    intake.bottles > 0 && intake.strongestHabit < cfg.habitFloor && before > cfg.mildDependencyCap;
  const dependencyDecay = weaning
    ? cfg.weaningDecay
    : cfg.dependencyDecay * (habitTotal > 0 ? 0.3 : 1);
  body.dependency = clamp01(
    before + cfg.dependencyGain * habitTotal * (1 - before) - dependencyDecay * before,
  );
  // A mild bottle (habit under `habitFloor`, as the assay reads it: "none") gives a taste for it,
  // never a craving: it can build dependency up to `mildDependencyCap` and no further.
  if (intake.strongestHabit < cfg.habitFloor && body.dependency > before) {
    body.dependency = Math.max(before, Math.min(body.dependency, cfg.mildDependencyCap));
  }
  const withdrawal = body.dependency > cfg.withdrawalThreshold && habitTotal < body.dependency * 2;
  if (withdrawal) body.health -= cfg.withdrawalHarm;

  // Accumulated toxins, the illness itself, and recovery.
  body.load = body.load * (1 - cfg.loadDecay) + intake.load;
  const chronicHarm = Math.max(0, body.load - cfg.loadSafe) * cfg.loadHarm;
  body.health -= chronicHarm;
  const drift = ailment?.healthDriftPerMonth ?? 0;
  body.health += drift;
  if (intake.acuteHarm === 0 && chronicHarm === 0 && !withdrawal && body.health < body.baseHealth) {
    body.health += (body.baseHealth - body.health) * cfg.recovery;
  }
  body.health = Math.min(100, body.health);
  const productHarm = intake.acuteHarm + chronicHarm + (withdrawal ? cfg.withdrawalHarm : 0);

  // Ordinary causes, made likelier by poor health.
  const weak = body.health < 40 ? 1 + (40 - body.health) / 10 : 1;
  const hazard =
    (seg?.naturalHazard ?? 0.002) *
    (ailment?.mortalityMultiplier ?? 1) *
    (c.consumer === 'infant' ? 2 : 1) *
    weak;
  return { habitTotal, weaning, withdrawal, chronicHarm, productHarm, drift, hazard };
}

/**
 * The chance a household complains of a regular's habit this month (round 11): only of one who
 * craves, by `body.familyComplaint` × the habit they took × their dependency.
 */
export function familyComplaintChance(
  dependency: number,
  habitTotal: number,
  content: ContentPack,
): number {
  const cfg = content.config.body;
  if (dependency <= cfg.withdrawalThreshold || habitTotal <= 0) return 0;
  return Math.min(cfg.familyComplaintMax, cfg.familyComplaint * habitTotal * dependency);
}

function monthForCustomer(
  state: GameState,
  content: ContentPack,
  rng: Rng,
  c: Customer,
  bought: readonly Bought[],
  analysisOf: (b: Bought) => FormulaAnalysis,
): MonthOutcome {
  const cfg = content.config.body;
  const body = c.body;
  const ailment = content.byId.ailments.get(c.ailment);
  const intake = newIntake();
  let reliefSum = 0;
  let lastFormula: string | null = null;
  let lastBadBatch = false;
  let lastDetectability: number | undefined;

  const die = (cause: DeathCause, productImplicated: boolean): MonthOutcome => {
    recordDeath(state, content, rng, {
      customerId: c.id,
      name: c.name,
      segment: c.segment,
      consumer: c.consumer,
      anonymous: false,
      ailment: c.ailment,
      cause,
      productImplicated,
      formulaId: lastFormula ?? recentFormula(state, c),
      badBatch: lastBadBatch,
      ...(lastDetectability === undefined ? {} : { detectability: lastDetectability }),
      owedCents: c.debtCents,
    });
    if (c.consumer === 'infant') {
      state.stats.customersLost += 1;
      state.month.news.push({
        kind: 'customer_left',
        customerId: c.id,
        name: c.name,
        reason: 'bereaved',
      });
    }
    return { died: c.consumer === 'self', left: c.consumer === 'infant', complaint: false };
  };

  // 1. Each bottle taken this month.
  for (const b of bought) {
    const a = analysisOf(b);
    lastFormula = b.formulaId;
    lastDetectability = a.properties.detectability;
    lastBadBatch = lastBadBatch || b.badBatch;
    const dose = doseContextFor(c, b.potency, content);
    reliefSum += reliefScore(a, body.tolerance, c.profile);
    const danger = acuteDanger(a, body.tolerance, dose, content);
    if (rng.chance(overdoseChance(danger, body.health))) return die('overdose', true);
    absorbBottle(body, a, dose, danger, intake, content);
  }

  // 2–3. Tolerance and dependency; accumulated toxins, the illness itself, and recovery.
  const settled = settleBody(c, body, intake, content);
  const { withdrawal, chronicHarm, productHarm, drift } = settled;
  c.weaning = settled.weaning;
  c.inWithdrawal = withdrawal;

  // 4. Death from wasting, or from ordinary causes made likelier by poor health.
  if (body.health <= 0) {
    const cause: DeathCause =
      chronicHarm > 0 && chronicHarm >= -drift
        ? 'poisoning'
        : intake.acuteHarm > 0
          ? 'overdose'
          : 'disease';
    return die(cause, productHarm > 0);
  }
  if (rng.chance(settled.hazard)) {
    return die('natural', body.load > cfg.loadSafe || productHarm > 0);
  }

  // The habit shows (round 11): a craving regular's household may complain of the bottle.
  const pFamily = familyComplaintChance(body.dependency, settled.habitTotal, content);
  const familyComplaint = pFamily > 0 && rng.chance(pFamily);
  if (familyComplaint) state.month.familyComplaints += 1;

  // 5. Satisfaction. A label that claims to cure the complaint raised what they expected: what the
  // bottle fell short of its promise counts against it (round 10), less for a regular who craves
  // the bottle (by then the label is not what they come in for).
  if (bought.length > 0) {
    const felt = (reliefSum / bought.length) * (1 + 0.5 * (bought.length - 1));
    const relief = felt - (ailment?.severity ?? 3);
    let shortfall = 0;
    let worst: { claimId: string; shortfall: number } | null = null;
    const reads = 1 - body.dependency;
    const months = state.meta.turn - c.joinedTurn;
    for (const b of bought) {
      const claims = state.lab.formulas.find((f) => f.id === b.formulaId)?.claims ?? [];
      shortfall +=
        (reads * promiseShortfall(claims, c.ailment, relief, months, content)) / bought.length;
      const w = worstPromise(claims, c.ailment, relief, months, content);
      if (w && (!worst || w.shortfall > worst.shortfall)) worst = w;
    }
    if (shortfall > 0) {
      state.month.disappointed += 1;
      // who, and by which claim on the label (round 11: the paper can name them)
      if (worst) {
        state.month.disappointedRegulars.push({
          customerId: c.id,
          name: c.name,
          claimId: worst.claimId,
        });
      }
    }
    const judged = relief - content.config.market.disappointment * shortfall;
    c.satisfaction = 0.6 * c.satisfaction + 0.4 * tanh(judged / 3);
  } else {
    c.satisfaction *= 0.8;
  }
  if (withdrawal) c.satisfaction -= 0.4;
  c.satisfaction = Math.max(-1, Math.min(1, c.satisfaction));
  // A regular ruined by the habit has a family, and the family complains.
  const complaint =
    withdrawal ||
    (bought.length > 0 && c.satisfaction < -0.3) ||
    isRuined(c, content) ||
    familyComplaint;

  // 6. Does the customer keep coming?
  let reason: LeaveReason | null = null;
  if (c.ailmentEndsTurn !== null && state.meta.turn >= c.ailmentEndsTurn && body.dependency < 0.5) {
    reason = 'recovered';
  } else if (
    body.dependency < cfg.withdrawalThreshold &&
    c.satisfaction < -0.4 &&
    rng.chance(cfg.lapseChance)
  ) {
    reason = 'dissatisfied';
  } else if (
    body.dependency < cfg.withdrawalThreshold &&
    (c.lastPurchaseTurn === null
      ? state.meta.turn - c.joinedTurn
      : state.meta.turn - c.lastPurchaseTurn) >= 3
  ) {
    reason = 'drifted';
  } else if (frightenedAway(state, c, content, (p) => rng.chance(p))) {
    // a regular who is not hooked hears what the ward says of the bottle, and goes elsewhere
    reason = 'afraid';
  }
  if (reason) {
    state.stats.customersLost += 1;
    state.month.news.push({ kind: 'customer_left', customerId: c.id, name: c.name, reason });
    return { died: false, left: true, complaint };
  }
  return { died: false, left: false, complaint };
}

/** A regular's chance of dying next month (see `deathForecast`). */
export interface DeathForecast {
  /** The chance they (or the infant in their care) die next month, 0..1. */
  risk: number;
  /** The part of it due to the bottle: `risk` less what it would be had they never taken it. */
  fromBottle: number;
}

/**
 * The chance a body dies in a month in which it takes these bottles at this strength: each bottle
 * may kill outright, the month may wear the health to nothing, and the ordinary hazard follows.
 * The same steps as the month itself (`absorbBottle`, `settleBody`), on a copy of the body.
 */
export function monthDeathChance(
  c: Pick<Customer, 'consumer' | 'segment' | 'ailment' | 'body'>,
  bottles: readonly FormulaAnalysis[],
  potency: number,
  content: ContentPack,
  clean = false,
): number {
  const body: Body = { ...c.body, tolerance: { ...c.body.tolerance } };
  if (clean) {
    body.dependency = 0;
    body.load = 0;
  }
  const intake = newIntake();
  let survive = 1;
  for (const a of bottles) {
    const dose = doseContextFor(c, potency, content);
    const danger = acuteDanger(a, body.tolerance, dose, content);
    survive *= 1 - overdoseChance(danger, body.health);
    absorbBottle(body, a, dose, danger, intake, content);
  }
  const settled = settleBody(c, body, intake, content);
  if (body.health <= 0) return 1;
  return 1 - survive * (1 - Math.min(1, settled.hazard));
}

/**
 * The chance a regular dies next month given the bottle on the shelf now (round 11), by the code
 * the month uses. They come in and buy with the chance and in the number the counter would sell
 * them (`purchasePlan`); a month they do not, a dose missed tells. The bottle is taken at its
 * labelled strength, with the chance of a mis-measured batch (`batches.badBatchChance`, at the
 * middle of its strength) unless every batch is tested: the forecast never knows whether a bottle
 * already on the shelf is one. `fromBottle` is the part the remedy adds: the whole, less the
 * chance had they never taken it (no bottle, no habit, no metals in the body).
 */
export function deathForecast(
  state: GameState,
  content: ContentPack,
  c: Customer,
  offers: readonly Offer[],
): DeathForecast {
  const plan = purchasePlan(state, offers, c, content);
  const bottles = plan.bottles.map((o) => o.analysis);
  const { badBatchChance, badBatchPotency } = content.config.batches;
  const tested = (state.player.capabilities['quality_control'] ?? 0) > 0;
  const pBad = tested ? 0 : badBatchChance;
  let taking = monthDeathChance(c, bottles, 1, content);
  if (pBad > 0 && bottles.length > 0) {
    const bad = (badBatchPotency[0] + badBatchPotency[1]) / 2;
    taking = (1 - pBad) * taking + pBad * monthDeathChance(c, bottles, bad, content);
  }
  const without = bottles.length > 0 ? monthDeathChance(c, [], 1, content) : taking;
  const risk = plan.chance * taking + (1 - plan.chance) * without;
  const never = monthDeathChance(c, [], 1, content, true);
  return { risk, fromBottle: Math.max(0, risk - never) };
}

/** The formula a customer took recently, to attribute a death in a month without purchases. */
function recentFormula(state: GameState, c: Customer): string | null {
  if (c.lastPurchaseTurn === null || state.meta.turn - c.lastPurchaseTurn > 6) return null;
  return c.lastFormulaId;
}

const clamp01 = (x: number) => Math.max(0, Math.min(1, x));
