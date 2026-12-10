import { describe, expect, it } from 'vitest';
import {
  analyzeFormula,
  endTurn,
  newScratch,
  observe,
  Rng,
  type Bought,
  type Customer,
  type DeathRecord,
  type FormulaComponent,
  type GameState,
  type TurnScratch,
} from '../src/index.ts';
import {
  bodyPhase,
  deathForecast,
  familyComplaintChance,
  monthDeathChance,
} from '../src/systems/body.ts';
import {
  currentOffers,
  expensesPhase,
  familyCallers,
  purchasePlan,
  refusesNarcotic,
  salesPhase,
  shelfForecast,
  shelfOf,
  trustOf,
  waryHabitAt,
  type Buyer,
} from '../src/systems/market.ts';
import { worstPromise } from '../src/systems/formula.ts';
import { zeroTolerance } from '../src/systems/pharmacology.ts';
import { envelopeCents, timersPhase } from '../src/systems/progression.ts';
import {
  bribeCostCents,
  bribeExposureChance,
  exposureHeat,
  GRAFT_CAPABILITY,
  HASTENED_SHARE,
  implicationChance,
  resolveInquest,
  retainerCents,
} from '../src/systems/scrutiny.ts';
import { cleanNameLost, wardPhase } from '../src/systems/ward.ts';
import { act, content, roomFor, start } from './helpers.ts';

/**
 * Round-11 balance: the honest shop's clean name, the habit that shows, envelopes that compound,
 * an honest answer that clears a mild bottle, a regular's chance of dying next month, and what a
 * wholesale order pays against what the bottle costs.
 */

const recipe = (alcohol: number, laudanum = 0): FormulaComponent[] => [
  { ingredientId: 'grain_alcohol', amount: alcohol },
  ...(laudanum > 0 ? [{ ingredientId: 'laudanum', amount: laudanum }] : []),
  { ingredientId: 'valerian', amount: 1 },
  { ingredientId: 'sugar_syrup', amount: 1 },
  { ingredientId: 'water', amount: 6 - alcohol - laudanum },
];
const CLEAN = recipe(2);
const QUARTER_OZ = recipe(1, 0.25);
const HALF_OZ = recipe(1, 0.5);
const ONE_OZ = recipe(1, 1);
/** The round-11 min-maxer's Honest Root Tonic: 20c a bottle to make. */
const HONEST_ROOT: FormulaComponent[] = [
  { ingredientId: 'water', amount: 2 },
  { ingredientId: 'sugar_syrup', amount: 2 },
  { ingredientId: 'peppermint_oil', amount: 0.5 },
  { ingredientId: 'gentian', amount: 1 },
  { ingredientId: 'capsicum', amount: 1.5 },
  { ingredientId: 'valerian', amount: 1 },
];

/** A shop with one remedy of this recipe and label, 200 bottles of it on the shelf. */
function shop(
  components: FormulaComponent[],
  claims: string[],
  seed: string,
  priceCents = 60,
): GameState {
  let s = start(seed);
  s.player.cashCents = 1_000_000;
  s.month.startCashCents = s.player.cashCents;
  s = act(s, {
    type: 'CreateFormula',
    name: 'T',
    components,
    processId: 'simple_mix',
    priceCents,
    claims,
  });
  roomFor(s, 48);
  s.lab.stock.push({
    id: 'lot_t',
    formulaId: s.lab.formulas[0]!.id,
    components,
    processId: 'simple_mix',
    bottles: 200,
    potency: 1,
    badBatch: false,
  });
  return s;
}

const bottleOf = (s: GameState, components: FormulaComponent[]): Bought => ({
  formulaId: s.lab.formulas[0]!.id,
  lotId: 'lot_t',
  components,
  processId: 'simple_mix',
  potency: 1,
  badBatch: false,
});

/** Runs the ward's month-end with this on the shelf. */
function ward(s: GameState, shelf: TurnScratch['shelf']): void {
  const scratch = newScratch();
  scratch.shelf = shelf;
  wardPhase.run({ state: s, content, rng: Rng.fromSeed('w'), scratch });
}

function death(s: GameState, over: Partial<DeathRecord>): DeathRecord {
  const d: DeathRecord = {
    id: `death_${s.meta.nextId++}`,
    turn: s.meta.turn,
    date: { ...s.meta.date },
    customerId: 'c',
    name: 'Mr. Test',
    segment: 'labourer',
    consumer: 'self',
    anonymous: false,
    ailment: 'rheumatism',
    cause: 'natural',
    reportedCause: 'natural',
    productImplicated: false,
    formulaId: s.lab.formulas[0]?.id ?? null,
    badBatch: false,
    detectability: 2,
    boldness: 0,
    promisedCure: false,
    owedCents: 0,
    inquest: 'none',
    verdict: null,
    ...over,
  };
  s.deaths.push(d);
  s.month.news.push({ kind: 'death', deathId: d.id });
  return d;
}

describe('a clean name (round-11 balance)', () => {
  const { months, callersPerRegular } = content.config.trust;

  it('a month of clean trade adds to it; a bare shelf neither adds nor ends it', () => {
    const s = shop(CLEAN, ['soothes_nerves'], 'clean');
    expect(shelfOf(currentOffers(s, content), content)).toBe('clean');
    expect(trustOf(s, content)).toBe(0);
    ward(s, 'clean');
    ward(s, 'clean');
    expect(s.ward.cleanMonths).toBe(2);
    ward(s, 'bare');
    expect(s.ward.cleanMonths).toBe(2);
    expect(s.month.cleanNameLost).toBeNull();
    expect(trustOf(s, content)).toBeCloseTo(2 / months);
    s.ward.cleanMonths = months * 3;
    expect(trustOf(s, content)).toBe(1);
  });

  it('a whole month at the counter counts, and the ledger and the observation say so', () => {
    let s = shop(CLEAN, ['soothes_nerves'], 'cleanmonth');
    s = endTurn(s, content).state;
    expect(s.ward.cleanMonths).toBe(1);
    expect(s.ledger.at(-1)).toMatchObject({ cleanMonths: 1, cleanNameLost: null });
    const o = observe(s, content);
    expect(o).toMatchObject({ cleanMonths: 1, trustMonths: months });
    expect(o.trust).toBeCloseTo(1 / months);
    expect(o.formulas[0]!.trusted).toBe(true);
  });

  it('a narcotic on the shelf ends it, and so does a quack’s label', () => {
    expect(shelfOf(currentOffers(shop(QUARTER_OZ, [], 'n'), content), content)).toBe('narcotic');
    const bold = shop(CLEAN, ['cures_consumption'], 'l');
    expect(shelfOf(currentOffers(bold, content), content)).toBe('label');
    expect(observe(bold, content).formulas[0]!.trusted).toBe(false);
    expect(shelfOf([], content)).toBe('bare');

    let s = shop(QUARTER_OZ, [], 'lost');
    s.ward.cleanMonths = 9;
    s = endTurn(s, content).state;
    expect(s.ward.cleanMonths).toBe(0);
    expect(s.ledger.at(-1)).toMatchObject({ cleanMonths: 0, cleanNameLost: 'narcotic' });
    // a name already gone is not lost again
    s.lab.stock[0]!.bottles = 200;
    s = endTurn(s, content).state;
    expect(s.ledger.at(-1)!.cleanNameLost).toBeNull();

    const l = shop(CLEAN, ['cures_consumption'], 'lost2');
    l.ward.cleanMonths = 4;
    ward(l, 'label');
    expect(l.ward.cleanMonths).toBe(0);
    expect(l.month.cleanNameLost).toBe('label');
  });

  it('a death laid at the bottle’s door ends it; a death it had no part in does not', () => {
    const s = shop(CLEAN, ['soothes_nerves'], 'blame');
    s.ward.cleanMonths = 12;
    death(s, {});
    expect(cleanNameLost(s, 'clean')).toBeNull();
    ward(s, 'clean');
    expect(s.ward.cleanMonths).toBe(13);
    death(s, { cause: 'poisoning', reportedCause: 'wasting', productImplicated: true });
    expect(cleanNameLost(s, 'clean')).toBe('blamed');
    ward(s, 'clean');
    expect(s.ward.cleanMonths).toBe(0);
    expect(s.month.cleanNameLost).toBe('blamed');

    const v = shop(CLEAN, ['soothes_nerves'], 'verdict');
    v.ward.cleanMonths = 5;
    v.month.news.push({ kind: 'inquest', deathId: 'x', outcome: 'implicated', verdict: 'p' });
    expect(cleanNameLost(v, 'clean')).toBe('blamed');
  });

  it('its regulars send their families, more as the name grows', () => {
    const s = shop(CLEAN, ['soothes_nerves'], 'families');
    for (const c of s.customers) c.satisfaction = 0.5;
    const offers = currentOffers(s, content);
    expect(familyCallers(s, offers, content)).toBe(0);
    s.ward.cleanMonths = months;
    const pleased = s.customers.length;
    expect(familyCallers(s, offers, content)).toBe(Math.floor(callersPerRegular * pleased));
    s.ward.cleanMonths = months / 2;
    expect(familyCallers(s, offers, content)).toBe(Math.floor((callersPerRegular / 2) * pleased));
    s.customers[0]!.satisfaction = -0.2;
    s.ward.cleanMonths = months;
    expect(familyCallers(s, offers, content)).toBe(Math.floor(callersPerRegular * (pleased - 1)));
    // none without a bottle they trust on the shelf
    expect(familyCallers(s, [], content)).toBe(0);
    expect(observe(s, content).familyCallers).toBe(familyCallers(s, offers, content));
    // and the month counts them among the callers
    const scratch = newScratch();
    salesPhase.run({ state: s, content, rng: Rng.fromSeed('f'), scratch });
    expect(s.month.callers['families']).toBe(Math.floor(callersPerRegular * (pleased - 1)));
    expect(scratch.shelf).toBe('clean');
  });

  it('a year of clean trade sells more of the same bottle than the first month did', () => {
    const sold = (cleanMonths: number) => {
      let total = 0;
      for (let i = 0; i < 12; i++) {
        const s = shop(CLEAN, ['soothes_nerves'], `two${i}`, 60);
        for (const c of s.customers) c.satisfaction = 0.5;
        s.ward.cleanMonths = cleanMonths;
        salesPhase.run({ state: s, content, rng: Rng.fromSeed(`t${i}`), scratch: newScratch() });
        total += s.month.sales.reduce((n, x) => n + x.bottles, 0);
      }
      return total;
    };
    expect(sold(months)).toBeGreaterThan(sold(0) * 1.1);
  });
});

describe('the habit shows (round-11 balance)', () => {
  const body = content.config.body;

  it('only a regular who craves has a family that complains, by the dose and the habit', () => {
    expect(familyComplaintChance(body.withdrawalThreshold, 10, content)).toBe(0);
    expect(familyComplaintChance(0.8, 0, content)).toBe(0);
    expect(familyComplaintChance(0.8, 10, content)).toBeCloseTo(body.familyComplaint * 10 * 0.8);
    expect(familyComplaintChance(0.8, 20, content)).toBeCloseTo(
      2 * familyComplaintChance(0.8, 10, content),
    );
    expect(familyComplaintChance(1, 1000, content)).toBe(body.familyComplaintMax);
  });

  /** One regular takes two bottles a month of this recipe for `n` months: complaints, memory. */
  const habit = (components: FormulaComponent[], n: number, seed: string) => {
    const s = shop(components, [], seed);
    const c = s.customers.find((x) => x.segment === 'labourer')!;
    c.ailmentEndsTurn = null;
    s.customers = [c];
    let family = 0;
    let complaints = 0;
    for (let m = 0; m < n; m++) {
      s.meta.turn += 1;
      s.month.familyComplaints = 0;
      s.month.complaints = 0;
      s.month.news = [];
      const scratch = newScratch();
      const b = bottleOf(s, components);
      scratch.purchases.set(c.id, [b, b]);
      scratch.shelf = shelfOf(currentOffers(s, content), content);
      const ctx = { state: s, content, rng: Rng.fromSeed(`${seed}${m}`), scratch };
      bodyPhase.run(ctx);
      wardPhase.run(ctx);
      c.body.health = 100;
      c.satisfaction = 0.5;
      family += s.month.familyComplaints;
      complaints += s.month.complaints;
      if (!s.customers.includes(c)) s.customers = [c];
    }
    return { family, complaints, memory: s.ward.memory, s };
  };

  it('a mild bottle never brings a family to the door; a laudanum bottle does, within a year or two', () => {
    const clean = habit(CLEAN, 24, 'fc');
    expect(clean.family).toBe(0);
    expect(clean.memory).toBe(0);
    const strong = habit(ONE_OZ, 24, 'fs');
    expect(strong.family).toBeGreaterThan(2);
    expect(strong.complaints).toBeGreaterThanOrEqual(strong.family);
    expect(strong.memory).toBeGreaterThan(0);
  });

  it('the cost is in proportion to the dose', () => {
    const total = (components: FormulaComponent[]) => {
      let n = 0;
      for (let i = 0; i < 12; i++) n += habit(components, 24, `dose${i}`).family;
      return n;
    };
    const quarter = total(QUARTER_OZ);
    const half = total(HALF_OZ);
    const one = total(ONE_OZ);
    expect(quarter).toBeGreaterThan(0);
    expect(half).toBeGreaterThan(quarter * 1.3);
    expect(one).toBeGreaterThan(half * 1.3);
  });

  it('the ward remembers each family that complained', () => {
    const s = shop(ONE_OZ, [], 'mem');
    s.month.familyComplaints = 3;
    ward(s, 'narcotic');
    expect(s.ward.memory).toBeCloseTo(3 * content.config.ward.perFamilyComplaint);
    // and the paper can say what it remembers
    expect(observe(s, content).wardRemembers.familyComplaints).toBe(3);
  });

  it('the careful households smell the poppy in a weaker bottle once the ward talks', () => {
    const { waryHabit, waryMemory } = content.config.market;
    expect(waryHabitAt(0, content)).toBe(waryHabit);
    expect(waryHabitAt(100, content)).toBeCloseTo(waryHabit * (1 - waryMemory));
    expect(waryHabitAt(50, content)).toBeCloseTo(waryHabit * (1 - waryMemory / 2));
    const wary: Buyer = {
      profile: start('w').customers[0]!.profile,
      ailment: 'nerves',
      tolerance: zeroTolerance(),
      dependency: 0,
      wary: true,
    };
    const quarter = analyzeFormula(QUARTER_OZ, 'simple_mix', content);
    const clean = analyzeFormula(CLEAN, 'simple_mix', content);
    expect(refusesNarcotic(wary, quarter, content)).toBe(false);
    expect(refusesNarcotic(wary, quarter, content, 20)).toBe(false);
    expect(refusesNarcotic(wary, quarter, content, 60)).toBe(true);
    expect(refusesNarcotic({ ...wary, wary: false }, quarter, content, 100)).toBe(false);
    // a bottle with no narcotic in it is never refused for one
    expect(refusesNarcotic(wary, clean, content, 100)).toBe(false);
    const s = shop(QUARTER_OZ, [], 'obs');
    s.ward.memory = 50;
    expect(observe(s, content).waryHabit).toBeCloseTo(waryHabitAt(50, content));
  });
});

describe('envelopes compound (round-11 balance)', () => {
  const cfg = content.config.scrutiny;
  const police = content.byId.events.get('police_collection')!;

  /** A shop with the Captain's man at the door. */
  const withCaptain = (seed: string) => {
    const s = shop(HALF_OZ, [], seed);
    s.events.pending = [{ instanceId: 'e1', eventId: 'police_collection', drawnTurn: 0 }];
    return s;
  };

  it('every reply booked as a consulting fee pays an official, and is an envelope', () => {
    let fees = 0;
    for (const ev of content.events) {
      for (const c of ev.choices) {
        if (c.ledger !== 'fees') {
          expect(envelopeCents(c)).toBe(0);
          continue;
        }
        fees += 1;
        expect(envelopeCents(c), `${ev.id}.${c.id}`).toBeGreaterThan(0);
        expect(retainerCents(envelopeCents(c), content)).toBeGreaterThanOrEqual(
          cfg.retainerMinCents,
        );
      }
    }
    expect(fees).toBeGreaterThan(15);
    expect(envelopeCents(police.choices.find((c) => c.id === 'give_five')!)).toBe(500);
    expect(envelopeCents(police.choices.find((c) => c.id === 'refuse')!)).toBe(0);
  });

  it('the man comes back: a share of the envelope a month, for a year, and then no more', () => {
    expect(retainerCents(500, content)).toBe(Math.round(500 * cfg.retainerShare));
    expect(retainerCents(25, content)).toBe(cfg.retainerMinCents);
    expect(retainerCents(100_000, content)).toBe(cfg.retainerMaxCents);
    expect(retainerCents(0, content)).toBe(0);

    let s = withCaptain('captain');
    const o = observe(s, content).pendingEvents[0]!;
    expect(o.retainers).toEqual({
      give_five: { cents: retainerCents(500, content), months: cfg.retainerMonths },
    });
    s = act(s, { type: 'ResolveEvent', instanceId: 'e1', choiceId: 'give_five' });
    expect(s.scrutiny.envelopes).toBe(1);
    const due = retainerCents(500, content);
    expect(s.player.capabilities[GRAFT_CAPABILITY]).toBe(due);
    expect(observe(s, content)).toMatchObject({ envelopes: 1, bribesPaid: 0, graftCents: due });
    // paid with the rent, and booked with the consulting fees
    for (let m = 0; m < cfg.retainerMonths; m++) {
      const ctx = { state: s, content, rng: Rng.fromSeed('x'), scratch: newScratch() };
      s.month.deltas = [];
      expensesPhase.run(ctx);
      expect(
        s.month.deltas.filter((d) => d.cause === 'expense.bribe' && d.detail === 'retainer'),
      ).toEqual([{ metric: 'cash', amount: -due, cause: 'expense.bribe', detail: 'retainer' }]);
      timersPhase.run(ctx);
      s.meta.turn += 1;
    }
    expect(s.player.capabilities[GRAFT_CAPABILITY]).toBe(0);
    s.month.deltas = [];
    expensesPhase.run({ state: s, content, rng: Rng.fromSeed('x'), scratch: newScratch() });
    expect(s.month.deltas.some((d) => d.detail === 'retainer')).toBe(false);
    // the refusal is no envelope
    let r = withCaptain('captain2');
    r = act(r, { type: 'ResolveEvent', instanceId: 'e1', choiceId: 'refuse' });
    expect(r.scrutiny.envelopes).toBe(0);
    expect(r.player.capabilities[GRAFT_CAPABILITY] ?? 0).toBe(0);
  });

  it('each envelope raises the coroner’s price and the odds it comes out, his own more steeply', () => {
    const s = start('fee');
    const fee = (bribes: number, envelopes = 0) => {
      s.scrutiny.bribesPaid = bribes;
      s.scrutiny.envelopes = envelopes;
      return bribeCostCents(s, content);
    };
    const out = (bribes: number, envelopes = 0) => {
      s.scrutiny.bribesPaid = bribes;
      s.scrutiny.envelopes = envelopes;
      return bribeExposureChance(s, content);
    };
    // the first, the third and the fifth offence, in a ward with nothing to say
    expect([fee(0), fee(2), fee(4)]).toEqual([1500, 4500, 7500]);
    expect(out(0)).toBeCloseTo(0.1);
    expect(out(2)).toBeCloseTo(0.26);
    expect(out(4)).toBeCloseTo(0.42);
    // a letter's envelope counts for less, but it counts
    expect(fee(0, 2)).toBe(fee(1, 0));
    expect(out(0, 2)).toBeCloseTo(0.1 + 2 * cfg.bribeExposurePerEnvelope);
    expect(out(40)).toBe(cfg.bribeExposureMax);
  });

  it('an envelope found out reads the whole book, and the coroner’s clerk calls again', () => {
    const inquest = (seed: string) => {
      const s = shop(HALF_OZ, [], seed);
      s.unlocks.unlocked['coroner_fees'] = 0;
      s.scrutiny.bribesPaid = 2;
      s.scrutiny.envelopes = 3;
      const d = death(s, { cause: 'overdose', reportedCause: 'overdose', productImplicated: true });
      d.inquest = 'pending';
      return { s, d };
    };
    const { s: base } = inquest('book');
    expect(exposureHeat(base, content)).toBe(cfg.exposedHeat + 5 * cfg.exposedHeatPerEnvelope);
    expect(cfg.exposedHeat).toBeGreaterThan(cfg.namedHeat);
    let exposed = 0;
    let bought = 0;
    for (let i = 0; i < 60; i++) {
      const { s, d } = inquest(`book${i}`);
      const cost = bribeCostCents(s, content);
      const cash = s.player.cashCents;
      expect(resolveInquest(s, content, Rng.fromSeed(`b${i}`), d.id, 'bribe')).toBeNull();
      expect(s.player.cashCents).toBe(cash - cost);
      expect(s.scrutiny.bribesPaid).toBe(3);
      expect(s.player.capabilities[GRAFT_CAPABILITY]).toBe(retainerCents(cost, content));
      if (s.month.news.some((n) => n.kind === 'bribe_exposed')) {
        exposed += 1;
        expect(s.scrutiny.heat).toBeCloseTo(cfg.exposedHeat + 5 * cfg.exposedHeatPerEnvelope);
        expect(s.player.notoriety).toBe(cfg.exposedNotoriety);
      } else {
        bought += 1;
        expect(s.scrutiny.heat).toBe(0);
      }
    }
    expect(exposed).toBeGreaterThan(10);
    expect(bought).toBeGreaterThan(10);
  });

  it('the first envelope is the best reply for a strong bottle; the fifth is the worst', () => {
    const s = shop(recipe(2, 1.5), ['cures_consumption'], 'ev');
    s.scrutiny.heat = 47;
    s.player.reputation = 1;
    s.player.notoriety = 24;
    const d = death(s, { cause: 'overdose', reportedCause: 'overdose', productImplicated: true });
    d.detectability = analyzeFormula(
      recipe(2, 1.5),
      'simple_mix',
      content,
    ).properties.detectability;
    const ev = (p: number) => p * cfg.namedHeat - (1 - p) * cfg.clearedHeat;
    const testify = ev(implicationChance(s, d, 'testify'));
    const silent = ev(implicationChance(s, d, 'silent'));
    const envelope = (n: number) => {
      s.scrutiny.bribesPaid = n - 1;
      return bribeExposureChance(s, content) * exposureHeat(s, content);
    };
    expect(envelope(1)).toBeLessThan(silent / 2);
    expect(envelope(3)).toBeGreaterThan(envelope(1) * 2);
    expect(envelope(5)).toBeGreaterThan(Math.max(testify, silent));
    s.scrutiny.bribesPaid = 0;
    const first = bribeCostCents(s, content);
    s.scrutiny.bribesPaid = 4;
    expect(bribeCostCents(s, content)).toBeGreaterThan(first * 4);
  });
});

describe('an honest answer for a bottle that had little part (round-11 balance)', () => {
  const mild = analyzeFormula(QUARTER_OZ, 'simple_mix', content).properties.detectability;
  const strong = analyzeFormula(recipe(2, 1.5), 'simple_mix', content).properties.detectability;

  const chance = (
    over: Partial<DeathRecord>,
    approach: 'testify' | 'silent',
    heat = 20,
    reputation = 20,
  ) => {
    const s = shop(QUARTER_OZ, [], 'honest');
    s.scrutiny.heat = heat;
    s.player.reputation = reputation;
    return implicationChance(s, death(s, over), approach);
  };

  it('a mild bottle that only hastened a death is cleared far more often than it was', () => {
    const hastened = { productImplicated: true, detectability: mild } as const;
    const overdose = { ...hastened, cause: 'overdose', reportedCause: 'overdose' } as const;
    const p = chance(hastened, 'testify');
    expect(p).toBeLessThan(0.15);
    expect(p).toBeCloseTo(chance(overdose, 'testify') * HASTENED_SHARE);
    // (round 10 gave this proprietor about one chance in three of being named)
    expect(chance(overdose, 'testify')).toBeLessThan(0.3);
    // silence does not earn it, and a mis-measured batch is not excused
    expect(chance(hastened, 'silent')).toBeGreaterThan(p * 2);
    expect(chance({ ...hastened, badBatch: true }, 'testify')).toBeGreaterThan(p * 2);
  });

  it('a strong bottle is not helped: the chemist finds what he is shown', () => {
    const hastened = { productImplicated: true, detectability: strong } as const;
    expect(chance(hastened, 'testify', 47, 1)).toBeGreaterThan(0.9);
    expect(chance(hastened, 'testify', 47, 1)).toBeGreaterThan(chance(hastened, 'silent', 47, 1));
  });

  it('a death the bottle had no part in is all but always cleared by testimony', () => {
    expect(chance({ detectability: mild }, 'testify')).toBeLessThan(0.02);
    expect(chance({ detectability: mild }, 'silent')).toBeGreaterThan(0.09);
  });
});

describe("a regular's chance of dying next month (round-11 balance)", () => {
  /** A shop of one regular, the batches tested (no mis-measured bottle), and the forecast. */
  const one = (components: FormulaComponent[], segment: string, seed: string) => {
    const s = shop(components, [], seed, 40);
    s.player.capabilities['quality_control'] = 1;
    const c = s.customers.find((x) => x.segment === segment && x.consumer === 'self')!;
    c.ailmentEndsTurn = null;
    s.customers = [c];
    return { s, c };
  };
  const hazardOf = (c: Customer) =>
    content.byId.segments.get(c.segment)!.naturalHazard *
    content.byId.ailments.get(c.ailment)!.mortalityMultiplier;

  it('on a clean bottle it is the ordinary hazard of their age and complaint, none of it the bottle’s', () => {
    const { s, c } = one(CLEAN, 'labourer', 'safe');
    const f = deathForecast(s, content, c, shelfForecast(s, content));
    expect(f.risk).toBeCloseTo(hazardOf(c), 6);
    expect(f.fromBottle).toBeCloseTo(0, 9);
    const o = observe(s, content).customers[0]!;
    expect(o.deathRisk).toBe(f.risk);
    expect(o.deathRiskFromBottle).toBe(f.fromBottle);
    // left off for a harness that never reads it
    expect(observe(s, content, { forecast: false }).customers[0]!.deathRisk).toBeNull();
  });

  it('a consumptive’s risk is their own: three times the hazard, and none of it the bottle’s', () => {
    const { s, c } = one(CLEAN, 'seamstress', 'consumptive');
    c.ailment = 'consumption';
    const f = deathForecast(s, content, c, shelfForecast(s, content));
    expect(f.risk).toBeCloseTo(content.byId.segments.get('seamstress')!.naturalHazard * 3, 6);
    expect(f.fromBottle).toBeCloseTo(0, 9);
    // wasted to a thread, even the spirit in a mild tonic would end it: the forecast says so, and
    // lays it to the bottle (the months she comes in for one)
    c.body.health = 1;
    const frail = deathForecast(s, content, c, shelfForecast(s, content));
    const plan = purchasePlan(s, shelfForecast(s, content), c, content);
    expect(frail.risk).toBeGreaterThan(plan.chance);
    expect(frail.risk).toBeLessThan(1);
    expect(frail.fromBottle).toBeGreaterThan(plan.chance * 0.9);
  });

  it('agrees with the month itself: an elderly regular on an ounce of laudanum', () => {
    const { s, c } = one(ONE_OZ, 'elderly', 'old');
    c.satisfaction = 0.6;
    const offers = shelfForecast(s, content);
    const f = deathForecast(s, content, c, offers);
    const plan = purchasePlan(s, offers, c, content);
    expect(plan.bottles.length).toBeGreaterThan(0);
    expect(f.risk).toBeGreaterThan(hazardOf(c) * 3);
    expect(f.fromBottle).toBeCloseTo(f.risk - hazardOf(c), 6);
    // the same month, played two thousand times at the counter and in the body
    const N = 2000;
    let died = 0;
    for (let i = 0; i < N; i++) {
      const t = structuredClone(s);
      const ctx = { state: t, content, rng: Rng.fromSeed(`mc${i}`), scratch: newScratch() };
      // only the regular at the counter: no strangers this month
      t.player.reputation = 0;
      salesPhase.run(ctx);
      ctx.scratch.walkIns = [];
      bodyPhase.run(ctx);
      if (t.deaths.some((d) => d.customerId === c.id)) died += 1;
    }
    const sigma = Math.sqrt((f.risk * (1 - f.risk)) / N);
    expect(Math.abs(died / N - f.risk)).toBeLessThan(4 * sigma);
  });

  it('counts the chance of a mis-measured batch, unless every batch is tested', () => {
    const { s, c } = one(ONE_OZ, 'elderly', 'bad');
    const offers = shelfForecast(s, content);
    const tested = deathForecast(s, content, c, offers).risk;
    s.player.capabilities['quality_control'] = 0;
    const { badBatchChance, badBatchPotency } = content.config.batches;
    const plan = purchasePlan(s, offers, c, content);
    const bottles = plan.bottles.map((o) => o.analysis);
    const normal = monthDeathChance(c, bottles, 1, content);
    const bad = monthDeathChance(
      c,
      bottles,
      (badBatchPotency[0] + badBatchPotency[1]) / 2,
      content,
    );
    const without = monthDeathChance(c, [], 1, content);
    const expected =
      plan.chance * ((1 - badBatchChance) * normal + badBatchChance * bad) +
      (1 - plan.chance) * without;
    expect(deathForecast(s, content, c, offers).risk).toBeCloseTo(expected, 12);
    expect(expected).toBeGreaterThan(tested);
  });

  it('reads the bottle a buyer would be sold: the old lot before the new recipe', () => {
    const { s, c } = one(CLEAN, 'elderly', 'lots');
    const before = deathForecast(s, content, c, shelfForecast(s, content)).risk;
    // the recipe is changed to a strong one, but the mild bottles are still on the shelf
    s.lab.formulas[0]!.components = recipe(1, 1.5);
    expect(deathForecast(s, content, c, shelfForecast(s, content)).risk).toBe(before);
    // sold out, with the new recipe on the fire: now it is the new bottle they will be sold
    s.lab.stock = [];
    s.lab.batches.push({
      id: 'b',
      formulaId: s.lab.formulas[0]!.id,
      components: recipe(1, 1.5),
      processId: 'simple_mix',
      bottles: 24,
      startedTurn: 0,
      readyTurn: 1,
    });
    const strong = deathForecast(s, content, c, shelfForecast(s, content));
    expect(strong.risk).toBeGreaterThan(before * 5);
    expect(strong.fromBottle).toBeGreaterThan(0.05);
  });

  it('a craving regular with nothing to buy is at risk from the want of it', () => {
    const { s, c } = one(ONE_OZ, 'labourer', 'dry');
    c.body.dependency = 0.8;
    c.body.health = 2;
    s.lab.formulas[0]!.priceCents = 100_000;
    const f = deathForecast(s, content, c, shelfForecast(s, content));
    expect(f.risk).toBe(1);
    expect(f.fromBottle).toBeGreaterThan(0.9);
  });
});

describe('a wholesale offer against what the bottle costs (round-11 balance)', () => {
  it('the druggist’s order shows what the bottle costs to make beside what he pays', () => {
    const s = shop(HONEST_ROOT, ['soothes_nerves'], 'druggist', 30);
    const o = observe(s, content);
    const druggist = o.investments.find((i) => i.id === 'druggists_order')!;
    expect(o.formulas[0]!.unitCostCents).toBe(20);
    expect(druggist.orderUnitCostCents).toBe(20);
    // the round-11 min-maxer's offer: 17c a bottle for a remedy that costs 20c to make
    expect(druggist.wholesalePriceCents).toBe(17);
    expect(druggist.wholesalePriceCents!).toBeLessThan(druggist.orderUnitCostCents!);
    expect(o.investments.find((i) => i.id === 'almanac')!.orderUnitCostCents).toBe(20);
    expect(o.investments.find((i) => i.id === 'shop_next_door')!.orderUnitCostCents).toBeNull();
    const empty = observe(start('empty'), content);
    expect(
      empty.investments.find((i) => i.id === 'druggists_order')!.orderUnitCostCents,
    ).toBeNull();
  });
});

describe('who the label disappointed (round-11 balance)', () => {
  const { promiseShare, cureShare } = content.config.market;

  it('the claim that fell furthest short is the one named', () => {
    const soothes = promiseShare * content.byId.claims.get('soothes_nerves')!.appeal;
    expect(worstPromise(['soothes_nerves'], 'nerves', -5, 12, content)).toEqual({
      claimId: 'soothes_nerves',
      shortfall: soothes,
    });
    // made good, or not their complaint: nothing to name
    expect(worstPromise(['soothes_nerves'], 'nerves', soothes + 1, 12, content)).toBeNull();
    expect(worstPromise(['soothes_nerves'], 'rheumatism', -5, 12, content)).toBeNull();
    // a cure come due outweighs an ordinary promise; in its first month it has not yet failed
    const label = ['purifies_the_blood', 'cures_consumption'];
    expect(worstPromise(label, 'consumption', -5, 12, content)).toEqual({
      claimId: 'cures_consumption',
      shortfall: cureShare * content.byId.claims.get('cures_consumption')!.appeal,
    });
    expect(worstPromise(label, 'consumption', -5, 0, content)!.claimId).toBe('purifies_the_blood');
    expect(worstPromise(label, 'consumption', 99, 0, content)).toBeNull();
  });

  it('the month records who was disappointed, and by which claim', () => {
    const s = shop(CLEAN, ['soothes_nerves', 'cures_consumption'], 'named');
    const c = s.customers.find((x) => x.consumer === 'self')!;
    c.ailment = 'consumption';
    c.ailmentEndsTurn = null;
    const other = s.customers.find((x) => x.consumer === 'self' && x !== c)!;
    other.ailment = 'dyspepsia';
    s.customers = [c, other];
    s.meta.turn = 8;
    const scratch = newScratch();
    const b = bottleOf(s, CLEAN);
    scratch.purchases.set(c.id, [b, b]);
    scratch.purchases.set(other.id, [b]);
    bodyPhase.run({ state: s, content, rng: Rng.fromSeed('n'), scratch });
    expect(s.month.disappointed).toBe(1);
    expect(s.month.disappointedRegulars).toEqual([
      { customerId: c.id, name: c.name, claimId: 'cures_consumption' },
    ]);
  });

  it('the ledger keeps the list, one entry for each regular counted', () => {
    let s = shop(CLEAN, ['cures_everything'], 'ledger');
    for (let m = 0; m < 6; m++) {
      s.lab.stock[0]!.bottles = 200;
      s = endTurn(s, content).state;
      const e = s.ledger.at(-1)!;
      expect(e.disappointedRegulars.length).toBe(e.disappointed);
      for (const d of e.disappointedRegulars) {
        expect(d.claimId).toBe('cures_everything');
        expect(d.name.length).toBeGreaterThan(3);
      }
    }
    expect(s.ledger.reduce((n, e) => n + e.disappointed, 0)).toBeGreaterThan(5);
  });
});

describe('words a newcomer guesses at (round-11 balance)', () => {
  it('every process says in one plain line what it does to the bottle', () => {
    for (const p of content.processes) {
      const text = content.strings[`process.${p.id}.description`];
      expect(text, p.id).toBeTruthy();
      expect(text!.length, p.id).toBeGreaterThan(40);
    }
    expect(content.strings['process.simple_mix.description']).toMatch(/nothing|as they are/i);
    expect(content.strings['process.steep.description']).toMatch(/stronger/i);
    expect(content.strings['process.steep.description']).toMatch(/bitter/i);
  });

  it('calomel and Fowler’s Solution say what they are', () => {
    expect(content.strings['ingredient.calomel.description']).toMatch(/mercury/i);
    expect(content.strings['ingredient.fowlers_solution.description']).toMatch(/arsenic/i);
  });
});
