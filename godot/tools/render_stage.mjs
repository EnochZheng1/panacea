// Renders the scenery (godot/art/stage/src/*.svg) at twice its size, as a browser draws it: the carving is an SVG filter.
// Used by build_stage.py: node tools/render_stage.mjs OUTDIR NAME...
import { createRequire } from 'node:module';
import { mkdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const { chromium } = createRequire(import.meta.url)('playwright');
const src = join(dirname(fileURLToPath(import.meta.url)), '..', 'art', 'stage', 'src');
const [out, ...names] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
const browser = await chromium.launch();
const page = await browser.newPage({
  deviceScaleFactor: 2,
  viewport: { width: 1400, height: 1000 },
});
for (const name of names) {
  await page.goto(pathToFileURL(join(src, `${name}.svg`)).href);
  await page.evaluate(() => document.fonts.ready);
  await page
    .locator('svg')
    .first()
    .screenshot({ path: join(out, `${name}.png`), omitBackground: true });
}
await browser.close();
