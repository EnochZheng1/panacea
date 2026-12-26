// What a figure is made of, for whoever is cutting it up into a puppet (see art/rigs/README.md):
// every direct child of #figure with its number, its box and how it begins, and a picture with the numbers on.
// Usage: node tools/rig_index.mjs NAME [out.png]
import { createRequire } from 'node:module';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const { chromium } = createRequire(import.meta.url)('playwright');
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const [name, out] = process.argv.slice(2);
const browser = await chromium.launch();
const page = await browser.newPage({
  viewport: { width: 1200, height: 1100 },
  deviceScaleFactor: 1.6,
});
await page.goto(pathToFileURL(join(root, 'art', 'src', `${name}.svg`)).href);
const rows = await page.evaluate(() => {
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
  // (what is drawn on top of the figure outside its group belongs to it as well)
  const all = [
    ...fig.children,
    ...[...fig.parentNode.children]
      .slice([...fig.parentNode.children].indexOf(fig) + 1)
      .filter((e) => e.id !== 'caption' && e.tagName !== 'defs'),
  ];
  const NS = 'http://www.w3.org/2000/svg';
  const marks = document.createElementNS(NS, 'g');
  // what's in a group is numbered inside it: 36/12 is the thirteenth thing in 36 (the numbers on the picture are only of the outer ones)
  const listed = all.flatMap(function open(e, i, _, at = '') {
    const n = `${at}${i}`;
    return [
      [e, n],
      ...(e.tagName === 'g' ? [...e.children].flatMap((c, k) => open(c, k, _, `${n}/`)) : []),
    ];
  });
  const r = listed.map(([e, i]) => {
    let b = { x: 0, y: 0, width: 0, height: 0 };
    try {
      b = e.getBBox();
      const outer = fig.getCTM().inverse().multiply(e.getCTM());
      const m =
        outer.a === 1 && outer.b === 0 && outer.e === 0 && outer.f === 0 && outer.d === 1
          ? null
          : outer;
      if (m) {
        const p = [
          [b.x, b.y],
          [b.x + b.width, b.y],
          [b.x, b.y + b.height],
          [b.x + b.width, b.y + b.height],
        ].map(([x, y]) => [m.a * x + m.c * y + m.e, m.b * x + m.d * y + m.f]);
        const xs = p.map((q) => q[0]),
          ys = p.map((q) => q[1]);
        b = {
          x: Math.min(...xs),
          y: Math.min(...ys),
          width: Math.max(...xs) - Math.min(...xs),
          height: Math.max(...ys) - Math.min(...ys),
        };
      }
    } catch {
      /* it has no box: it is drawn nowhere */
    }
    const t = document.createElementNS(NS, 'text');
    t.setAttribute('x', b.x + b.width / 2);
    t.setAttribute('y', b.y + b.height / 2 + 3);
    t.setAttribute('font-size', '9');
    t.setAttribute('font-family', 'sans-serif');
    t.setAttribute('font-weight', 'bold');
    t.setAttribute('fill', '#d00');
    t.setAttribute('stroke', '#fff');
    t.setAttribute('stroke-width', '2');
    t.setAttribute('paint-order', 'stroke');
    t.setAttribute('text-anchor', 'middle');
    t.textContent = String(i);
    if (!i.includes('/')) marks.appendChild(t);
    const subs = (e.getAttribute('d')?.match(/[Mm]/g) || []).length;
    return `${String(i).padStart(3)} ${e.tagName.padEnd(7)} ${(e.getAttribute('class') || e.getAttribute('fill') || '').padEnd(8)} x ${Math.round(b.x)}-${Math.round(b.x + b.width)} y ${Math.round(b.y)}-${Math.round(b.y + b.height)}${subs > 1 ? ` (${subs} subpaths)` : ''}  ${(e.getAttribute('d') || e.getAttribute('transform') || e.textContent || `r=${e.getAttribute('r') || ''}`).slice(0, 60).replace(/\s+/g, ' ')}`;
  });
  document.querySelector('svg').appendChild(marks);
  return r;
});
console.log(rows.join('\n'));
if (out) await page.locator('svg').first().screenshot({ path: out });
await browser.close();
