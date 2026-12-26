// Renders a figure in the pieces that art/rigs/NAME.json cuts it into, one transparent picture to a piece,
// all of them on the figure's own sheet, so that they lie on top of one another as they were drawn.
// (The carving is worked out from where a thing is on the sheet, so a piece has the same edges as the whole.)
// Used by build_rigs.py: node tools/render_rigs.mjs OUTDIR NAME...
import { createRequire } from 'node:module';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const { chromium } = createRequire(import.meta.url)('playwright');
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const [outdir, ...names] = process.argv.slice(2);
const SCALE = 2;
const browser = await chromium.launch();
async function one(page, name) {
  const rig = JSON.parse(readFileSync(join(root, 'art', 'rigs', `${name}.json`), 'utf8'));
  await page.goto(pathToFileURL(join(root, 'art', 'src', `${name}.svg`)).href);
  await page.evaluate(() => document.fonts.ready);
  const size = await page.evaluate(() => {
    const s = document.querySelector('svg');
    return [
      s.viewBox.baseVal.width || s.width.baseVal.value,
      s.viewBox.baseVal.height || s.height.baseVal.value,
    ];
  });
  await page.setViewportSize({ width: Math.ceil(size[0]), height: Math.ceil(size[1]) });
  // every piece's items are marked; what a rig adds (lids, open mouths) is drawn in with the rest, so that it's carved as well
  const made = await page.evaluate((rig) => {
    const NS = 'http://www.w3.org/2000/svg',
      INK = '#141212',
      PAPER = '#efece4';
    for (const id of ['backdrop', 'caption', 'frame', 'frame-beads', 'grain-overlay', 'wear'])
      document.getElementById(id)?.remove();
    const fig = document.getElementById('figure');
    // a figure that was made out of another one is that one in a stretched group: the group is opened, and its shapes counted with the rest
    for (const g of [...fig.querySelectorAll(':scope > g.bld')]) {
      for (const c of [...g.children]) {
        c.setAttribute(
          'transform',
          `${g.getAttribute('transform') ?? ''} ${c.getAttribute('transform') ?? ''}`.trim(),
        );
        for (const e of [c, ...c.querySelectorAll('*')])
          e.setAttribute('vector-effect', 'non-scaling-stroke');
        g.before(c);
      }
      g.remove();
    }
    const after = [...fig.parentNode.children]
      .slice([...fig.parentNode.children].indexOf(fig) + 1)
      .filter((e) => e.tagName !== 'defs');
    const all = [...fig.children, ...after];
    const used = new Map(),
      problems = [];
    const el = (tag, a) => {
      const e = document.createElementNS(NS, tag);
      for (const k in a) e.setAttribute(k, a[k]);
      return e;
    };
    const mark = (e, id) => {
      e.setAttribute('data-piece', id);
    };
    const seat = (e, like) => {
      const as = take(String(like)),
        m = fig.getCTM().inverse().multiply(as.getCTM());
      e.setAttribute(
        'transform',
        `matrix(${m.a},${m.b},${m.c},${m.d},${m.e},${m.f}) ${e.getAttribute('transform') ?? ''}`.trim(),
      );
      if (as.getAttribute('vector-effect')) e.setAttribute('vector-effect', 'non-scaling-stroke');
    };
    // "2#1" is the second subpath of the third shape: the shape is taken apart
    const parts = new Map();
    // "36/12" is the thirteenth thing inside the group 36, and "36/12-15" the four from there: a group can go to several pieces
    const inside = new Map(),
      kids = (e) => {
        if (!inside.has(e)) inside.set(e, [...e.children]);
        return inside.get(e);
      };
    const find = (path) =>
      path.split('/').reduce((e, n, k) => (k ? e && kids(e)[+n] : all[+n]), null);
    const take = (i, sub) => {
      if (sub === undefined) return find(i);
      if (!parts.has(i)) {
        const e = find(i);
        let d = e.getAttribute('d');
        const ds = d
          .split(/(?=M)/)
          .map((s) => s.trim())
          .filter(Boolean);
        const cl = ds.map((s) => {
          const c = e.cloneNode(true);
          c.setAttribute('d', s);
          e.parentNode.insertBefore(c, e);
          return c;
        });
        e.remove();
        parts.set(i, cl);
      }
      return parts.get(i)[sub];
    };
    // what's left out of the puppet altogether ("drop") is listed as if it were a piece
    for (const p of [{ id: 'drop', items: rig.drop }, ...rig.pieces]) {
      for (const t of String(p.items ?? '')
        .split(',')
        .map((s) => s.trim())
        .filter(Boolean)) {
        const m = t.match(/^((?:\d+\/)*)(\d+)(?:-(\d+))?(?:#(\d+))?$/);
        if (!m) {
          problems.push(`${p.id}: "${t}"?`);
          continue;
        }
        for (let n = +m[2]; n <= +(m[3] ?? m[2]); n++) {
          const i = m[1] + n,
            e = take(i, m[4] === undefined ? undefined : +m[4]);
          if (!e) {
            problems.push(`${p.id}: there is no ${t}`);
            continue;
          }
          const key = `${i}#${m[4] ?? ''}`;
          if (used.has(key)) problems.push(`${t} is in ${used.get(key)} and in ${p.id}`);
          used.set(key, p.id);
          mark(e, p.id);
        }
      }
      // shapes written out in the rig itself: over the piece's own, or under them; "like": "8" puts one where the shape 8 is, stretched as it is
      const mine = [...fig.querySelectorAll(`[data-piece="${p.id}"]`)];
      for (const s of p.draw ?? []) {
        const { tag = 'path', under, like, ...a } = s,
          e = el(tag, a);
        if (like !== undefined) seat(e, like);
        mark(e, p.id);
        let first = under && mine[0];
        while (first && first.parentNode !== fig) first = first.parentNode;
        if (first) first.before(e);
        else fig.appendChild(e);
      }
    }
    // (of a group that was taken apart, whatever is in no piece)
    const left = (e, i) =>
      e.getAttribute('data-piece') ||
      ['pattern', 'defs', 'style', 'clipPath'].includes(e.tagName) ||
      [...used.keys()].some((k) => k.startsWith(`${i}#`))
        ? []
        : e.tagName === 'g' && [...used.keys()].some((k) => k.startsWith(`${i}/`))
          ? kids(e).flatMap((c, n) => left(c, `${i}/${n}`))
          : [i];
    all.forEach((e, i) => {
      const box =
        e.getAttribute &&
        e.tagName === 'rect' &&
        e.getAttribute('fill') === 'none' &&
        !e.getAttribute('stroke');
      if (!box) for (const n of left(e, String(i))) problems.push(`${n} is in no piece`);
      if (box) e.setAttribute('data-piece', '*');
    });
    const own = new Set(rig.pieces.map((p) => p.id));
    const lids = [],
      half = [],
      half_2 = [],
      open1 = [],
      open2 = [];
    for (const y of rig.eyes ?? []) {
      const [x, cy] = y.at,
        w = y.w / 2,
        h = (y.h ?? y.w * 0.5) / 2;
      lids.push(el('ellipse', { cx: x, cy, rx: w + 1, ry: h + 1.6, fill: y.lid ?? PAPER }));
      lids.push(
        el('path', {
          d: `M${x - w},${cy} Q${x},${cy + h * 1.1} ${x + w},${cy}`,
          fill: 'none',
          stroke: INK,
          'stroke-width': y.line ?? 3,
          'stroke-linecap': 'round',
        }),
      );
      if (y.line === 0) continue;
      // heavy lids: a lid with a nearly level edge, that Puppet lets down as far as it's wanted (what's not down yet isn't drawn)
      const [hw, hh, dy] = y.half ?? [y.w, h * 2, 0],
        a = hw / 2,
        top = cy + (dy ?? 0) - hh / 2,
        low = top + hh,
        c = y.edge ?? hh * 0.18;
      // (where one eye is higher than the other each lid is a piece of its own, or they wouldn't come down together)
      const to =
        y !== rig.eyes[0] && (y.like !== undefined || Math.abs(cy - rig.eyes[0].at[1]) > 1.5)
          ? half_2
          : half;
      to.push(
        el('path', {
          d: `M${x - a},${low} L${x - a},${top + hh * 0.35} Q${x - a * 0.7},${top} ${x},${top} Q${x + a * 0.7},${top} ${x + a},${top + hh * 0.35} L${x + a},${low} Q${x},${low - c} ${x - a},${low} Z`,
          fill: y.lid ?? PAPER,
        }),
      );
      to.push(
        el('path', {
          d: `M${x - a + 0.5},${low} Q${x},${low - c} ${x + a - 0.5},${low}`,
          fill: 'none',
          stroke: INK,
          'stroke-width': Math.min(3, y.line ?? 3),
          'stroke-linecap': 'round',
        }),
      );
      if (y.like !== undefined)
        for (const e of [...lids.slice(-2), ...to.slice(-2)]) seat(e, y.like);
    }
    if (own.has('lids')) lids.length = 0;
    if (own.has('half')) half.length = half_2.length = 0;
    if (rig.mouth) {
      const {
          at: [x, y],
          w,
        } = rig.mouth,
        r = rig.mouth.tilt ?? 0;
      const g = (rx, ry, teeth) => {
        const a = [
          el('ellipse', {
            cx: x,
            cy: y,
            rx: rx + 2.4,
            ry: ry + 2.4,
            fill: rig.mouth.skin ?? PAPER,
            transform: `rotate(${r} ${x} ${y})`,
          }),
          el('ellipse', { cx: x, cy: y, rx, ry, fill: INK, transform: `rotate(${r} ${x} ${y})` }),
        ];
        if (teeth)
          a.push(
            el('path', {
              d: `M${x - rx * 0.62},${y - ry * 0.62} Q${x},${y - ry * 0.86} ${x + rx * 0.62},${y - ry * 0.62} L${x + rx * 0.5},${y - ry * 0.3} Q${x},${y - ry * 0.46} ${x - rx * 0.5},${y - ry * 0.3} Z`,
              fill: PAPER,
            }),
          );
        return a;
      };
      open1.push(...g(w * 0.36, w * 0.17, false));
      open2.push(...g(w * 0.42, w * 0.38, w > 14));
    }
    for (const [id, list] of [
      ['lids', lids],
      ['half', half],
      ['half_2', half_2],
      ['open1', open1],
      ['open2', open2],
    ])
      for (const e of list) {
        mark(e, id);
        fig.appendChild(e);
      }
    return {
      problems,
      gen: {
        lids: lids.length > 0,
        half: half.length > 0,
        half_2: half_2.length > 0,
        open1: open1.length > 0,
        open2: open2.length > 0,
      },
    };
  }, rig);
  // the filters are told how much of the sheet to work on, piece by piece: left to themselves they take the box, which leaves out how
  // thick its lines are. (The whole sheet would do, but it takes three times as long. The grain is the same wherever the edge is.)
  const region = (x, y, w, h) =>
    page.evaluate(
      ([x, y, w, h]) => {
        for (const f of document.querySelectorAll('filter'))
          for (const [k, v] of [
            ['filterUnits', 'userSpaceOnUse'],
            ['x', x],
            ['y', y],
            ['width', w],
            ['height', h],
          ])
            f.setAttribute(k, v);
      },
      [x, y, w, h],
    );
  // the same carving without the bare specks: what a piece covers, whatever is behind it
  await page.evaluate(() => {
    const c = document.getElementById('carve'),
      k = c.cloneNode(true);
    k.id = 'solid';
    const fe = [...k.children];
    fe.slice(2).forEach((e) => e.remove());
    c.after(k);
  });
  const ids = [...rig.pieces.map((p) => p.id), ...Object.keys(made.gen).filter((k) => made.gen[k])];
  mkdirSync(join(outdir, name), { recursive: true });
  const where = {};
  for (const id of ids) {
    // only this piece, and where it is
    const b = await page.evaluate((id) => {
      const s = document.querySelector('svg'),
        up = s.getScreenCTM().inverse();
      let q = null;
      for (const e of document.querySelectorAll('[data-piece]')) {
        const mine = e.getAttribute('data-piece') === id;
        if (e.getAttribute('data-piece') !== '*') e.style.display = mine ? '' : 'none';
        if (!mine) continue;
        const r = e.getBoundingClientRect(),
          t =
            10 +
            3 *
              Math.max(
                ...[e, ...e.querySelectorAll('*')].map(
                  (c) => parseFloat(getComputedStyle(c).strokeWidth) || 0,
                ),
              );
        if (!r.width && !r.height) continue;
        const c = [
          r.left * up.a + up.e - t,
          r.top * up.d + up.f - t,
          r.right * up.a + up.e + t,
          r.bottom * up.d + up.f + t,
        ];
        q = q
          ? [Math.min(q[0], c[0]), Math.min(q[1], c[1]), Math.max(q[2], c[2]), Math.max(q[3], c[3])]
          : c;
      }
      return q;
    }, id);
    if (!b) continue;
    const at = [Math.max(0, Math.floor(b[0])), Math.max(0, Math.floor(b[1]))],
      clip = {
        x: at[0],
        y: at[1],
        width: Math.min(size[0], Math.ceil(b[2])) - at[0],
        height: Math.min(size[1], Math.ceil(b[3])) - at[1],
      };
    await region(clip.x, clip.y, clip.width, clip.height);
    where[id] = at;
    await page.screenshot({ path: join(outdir, name, `${id}.png`), omitBackground: true, clip });
    await page.evaluate(() => {
      for (const e of document.querySelectorAll('[filter="url(#carve)"]'))
        e.setAttribute('filter', 'url(#solid)');
    });
    await page.screenshot({
      path: join(outdir, name, `${id}.solid.png`),
      omitBackground: true,
      clip,
    });
    await page.evaluate(() => {
      for (const e of document.querySelectorAll('[filter="url(#solid)"]'))
        e.setAttribute('filter', 'url(#carve)');
    });
  }
  writeFileSync(
    join(outdir, name, 'rig.json'),
    JSON.stringify({ size, scale: SCALE, ids, where, problems: made.problems }),
  );
  if (made.problems.length) console.log(`${name}: ${made.problems.join('; ')}`);
}
const page = await browser.newPage({ deviceScaleFactor: SCALE });
for (const n of names) await one(page, n);
await browser.close();
