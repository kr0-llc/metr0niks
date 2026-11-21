// ASSET-055 r7 stills: node stills.mjs  (renders mockups-055-r7.html, one JPEG per frame element)
import { createRequire } from 'node:module';
const require = createRequire('/opt/node22/lib/node_modules/');
const { chromium } = require('playwright');
const root = new URL('../../../../', import.meta.url).pathname;
const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1920, height: 1080 } });
await p.goto(`file://${root}research/2026-11-13-hardlight-ui-review/mockups-055-r7.html`); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(800);
for (const el of await p.$$('.f')) { const n = await el.getAttribute('data-name'); if (!/-[abc]-/.test(n)) continue; await el.screenshot({ path: `${root}art/drafts/ASSET-055/r7/ASSET-055-${n}.jpg`, type: 'jpeg', quality: 92 }); console.log(n); }
await b.close();
