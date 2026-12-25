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
  const size = await page.evaluate(() => { const s = document.querySelector('svg'); return [s.viewBox.baseVal.width || s.width.baseVal.value, s.viewBox.baseVal.height || s.height.baseVal.value]; });
  await page.setViewportSize({ width: Math.ceil(size[0]), height: Math.ceil(size[1]) });
  // every piece's items are marked; what a rig adds (lids, open mouths) is drawn in with the rest, so that it's carved as well
  const made = await page.evaluate((rig) => {
    const NS = 'http://www.w3.org/2000/svg', INK = '#141212', PAPER = '#efece4';
    for (const id of ['backdrop', 'caption', 'frame', 'frame-beads', 'grain-overlay', 'wear']) document.getElementById(id)?.remove();
    const fig = document.getElementById('figure');
    // a figure that was made out of another one is that one in a stretched group: the group is opened, and its shapes counted with the rest
    for (const g of [...fig.querySelectorAll(':scope > g.bld')]) {
      for (const c of [...g.children]) {
        c.setAttribute('transform', `${g.getAttribute('transform') ?? ''} ${c.getAttribute('transform') ?? ''}`.trim());
        for (const e of [c, ...c.querySelectorAll('*')]) e.setAttribute('vector-effect', 'non-scaling-stroke');
        g.before(c);
      }
      g.remove();
    }
    const after = [...fig.parentNode.children].slice([...fig.parentNode.children].indexOf(fig) + 1).filter((e) => e.tagName !== 'defs');
    const all = [...fig.children, ...after];
    const used = new Map(), problems = [];
    const el = (tag, a) => { const e = document.createElementNS(NS, tag); for (const k in a) e.setAttribute(k, a[k]); return e; };
    const mark = (e, id) => { e.setAttribute('data-piece', id); };
    // "2#1" is the second subpath of the third shape: the shape is taken apart
    const parts = new Map();
    // "36/12" is the thirteenth thing inside the group 36, and "36/12-15" the four from there: a group can go to several pieces
    const inside = new Map(), kids = (e) => { if (!inside.has(e)) inside.set(e, [...e.children]); return inside.get(e); };
    const find = (path) => path.split('/').reduce((e, n, k) => (k ? e && kids(e)[+n] : all[+n]), null);
    const take = (i, sub) => {
      if (sub === undefined) return find(i);
      if (!parts.has(i)) {
        const e = find(i); let d = e.getAttribute('d'); const ds = d.split(/(?=M)/).map((s) => s.trim()).filter(Boolean);
        const cl = ds.map((s) => { const c = e.cloneNode(true); c.setAttribute('d', s); e.parentNode.insertBefore(c, e); return c; });
        e.remove(); parts.set(i, cl);
      }
      return parts.get(i)[sub];
    };
    for (const p of rig.pieces) {
      for (const t of String(p.items ?? '').split(',').map((s) => s.trim()).filter(Boolean)) {
        const m = t.match(/^((?:\d+\/)*)(\d+)(?:-(\d+))?(?:#(\d+))?$/);
        if (!m) { problems.push(`${p.id}: "${t}"?`); continue; }
        for (let n = +m[2]; n <= +(m[3] ?? m[2]); n++) {
          const i = m[1] + n, e = take(i, m[4] === undefined ? undefined : +m[4]);
          if (!e) { problems.push(`${p.id}: there is no ${t}`); continue; }
          const key = `${i}#${m[4] ?? ''}`;
          if (used.has(key)) problems.push(`${t} is in ${used.get(key)} and in ${p.id}`);
          used.set(key, p.id); mark(e, p.id);
        }
      }
      // shapes written out in the rig itself
      for (const s of p.draw ?? []) { const { tag = 'path', ...a } = s; const e = el(tag, a); mark(e, p.id); fig.appendChild(e); }
    }
    // (of a group that was taken apart, whatever is in no piece)
    const left = (e, i) => (e.getAttribute('data-piece') || ['pattern', 'defs', 'style', 'clipPath'].includes(e.tagName) || [...used.keys()].some((k) => k.startsWith(`${i}#`)) ? [] : e.tagName === 'g' && [...used.keys()].some((k) => k.startsWith(`${i}/`)) ? kids(e).flatMap((c, n) => left(c, `${i}/${n}`)) : [i]);
    all.forEach((e, i) => {
      const box = e.getAttribute && e.tagName === 'rect' && e.getAttribute('fill') === 'none' && !e.getAttribute('stroke');
      if (!box) for (const n of left(e, String(i))) problems.push(`${n} is in no piece`);
      if (box) e.setAttribute('data-piece', '*');
    });
    const lids = [], open1 = [], open2 = [];
    for (const y of rig.eyes ?? []) {
      const [x, cy] = y.at, w = y.w / 2, h = (y.h ?? y.w * 0.5) / 2;
      lids.push(el('ellipse', { cx: x, cy, rx: w + 1, ry: h + 1.6, fill: y.lid ?? PAPER }));
      lids.push(el('path', { d: `M${x - w},${cy} Q${x},${cy + h * 1.1} ${x + w},${cy}`, fill: 'none', stroke: INK, 'stroke-width': y.line ?? 3, 'stroke-linecap': 'round' }));
    }
    if (rig.mouth) {
      const { at: [x, y], w } = rig.mouth, r = rig.mouth.tilt ?? 0;
      const g = (rx, ry, teeth) => {
        const a = [el('ellipse', { cx: x, cy: y, rx: rx + 2.4, ry: ry + 2.4, fill: rig.mouth.skin ?? PAPER, transform: `rotate(${r} ${x} ${y})` }), el('ellipse', { cx: x, cy: y, rx, ry, fill: INK, transform: `rotate(${r} ${x} ${y})` })];
        if (teeth) a.push(el('path', { d: `M${x - rx * 0.62},${y - ry * 0.62} Q${x},${y - ry * 0.86} ${x + rx * 0.62},${y - ry * 0.62} L${x + rx * 0.5},${y - ry * 0.3} Q${x},${y - ry * 0.46} ${x - rx * 0.5},${y - ry * 0.3} Z`, fill: PAPER }));
        return a;
      };
      open1.push(...g(w * 0.36, w * 0.17, false)); open2.push(...g(w * 0.42, w * 0.38, w > 14));
    }
    for (const [id, list] of [['lids', lids], ['open1', open1], ['open2', open2]]) for (const e of list) { mark(e, id); fig.appendChild(e); }
    return { problems, gen: { lids: lids.length > 0, open1: open1.length > 0, open2: open2.length > 0 } };
  }, rig);
  // the filters have the whole sheet to work on: left to themselves they take a piece's box, which leaves out how thick its lines are
  await page.evaluate(([w, h]) => { for (const f of document.querySelectorAll('filter')) for (const [k, v] of [['filterUnits', 'userSpaceOnUse'], ['x', 0], ['y', 0], ['width', w], ['height', h]]) f.setAttribute(k, v); }, size);
  // the same carving without the bare specks: what a piece covers, whatever is behind it
  await page.evaluate(() => { const c = document.getElementById('carve'), k = c.cloneNode(true); k.id = 'solid'; const fe = [...k.children]; fe.slice(2).forEach((e) => e.remove()); c.after(k); });
  const ids = [...rig.pieces.map((p) => p.id), ...Object.keys(made.gen).filter((k) => made.gen[k])];
  mkdirSync(join(outdir, name), { recursive: true });
  for (const id of ids) {
    await page.evaluate((id) => { for (const e of document.querySelectorAll('[data-piece]')) if (e.getAttribute('data-piece') !== '*') e.style.display = e.getAttribute('data-piece') === id ? '' : 'none'; }, id);
    await page.screenshot({ path: join(outdir, name, `${id}.png`), omitBackground: true });
    await page.evaluate(() => { for (const e of document.querySelectorAll('[filter="url(#carve)"]')) e.setAttribute('filter', 'url(#solid)'); });
    await page.screenshot({ path: join(outdir, name, `${id}.solid.png`), omitBackground: true });
    await page.evaluate(() => { for (const e of document.querySelectorAll('[filter="url(#solid)"]')) e.setAttribute('filter', 'url(#carve)'); });
  }
  writeFileSync(join(outdir, name, 'rig.json'), JSON.stringify({ size, scale: SCALE, ids, problems: made.problems }));
  if (made.problems.length) console.log(`${name}: ${made.problems.join('; ')}`);
}
const queue = [...names];
await Promise.all(Array.from({ length: Math.min(3, names.length) }, async () => {
  const page = await browser.newPage({ deviceScaleFactor: SCALE });
  for (let n; (n = queue.shift()); ) await one(page, n);
}));
await browser.close();
