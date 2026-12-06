// First Light's crop of it (tools/maps/firstlight_crop.py, its sites included) must reproduce firstlight.json the same way.
// The Undercity is one hand-made map, edited only by hand through tools/maps/undercity_compose.py (kr0 2026-11-23, 2026-12-06): the script must
// reproduce undercity.json byte for byte, ext.ads included. It writes to UC_COMPOSE_OUT here, so the checked-in file is never touched.
// Skips (ok) where python3 or numpy is missing.
import { spawnSync } from 'node:child_process';
import { readFileSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const map = 'unity/Assets/Hardlight/Resources/Maps/undercity.json';
const probe = spawnSync('python3', ['-c', 'import numpy'], { encoding: 'utf8' });
if (probe.status !== 0) { console.log('undercity-compose-check skipped: python3 with numpy not found'); process.exit(0); }
const dir = mkdtempSync(join(tmpdir(), 'uc-compose-'));
const out = join(dir, 'undercity.json');
const run = spawnSync('python3', ['tools/maps/undercity_compose.py'], { encoding: 'utf8', env: { ...process.env, UC_COMPOSE_OUT: out } });
let bad = 0;
if (run.status !== 0) { console.error('FAIL compose script exited ' + run.status + '\n' + run.stderr); bad++; }
else if (!readFileSync(out).equals(readFileSync(map))) { console.error('FAIL undercity_compose.py does not reproduce ' + map + ' byte for byte (re-run it and commit the file, or edit the ADS table, never the JSON)'); bad++; }
// the crop reads undercity.json and writes First Light's file
const flOut = join(dir, 'firstlight.json'), fl = 'unity/Assets/Hardlight/Resources/Maps/firstlight.json';
const crop = spawnSync('python3', ['tools/maps/firstlight_crop.py'], { encoding: 'utf8', env: { ...process.env, FL_CROP_OUT: flOut } });
if (crop.status !== 0) { console.error('FAIL firstlight_crop.py exited ' + crop.status + '\n' + crop.stderr); bad++; }
else if (!readFileSync(flOut).equals(readFileSync(fl))) { console.error('FAIL firstlight_crop.py does not reproduce ' + fl + ' byte for byte (re-run it after the Undercity map or its ADS table changes)'); bad++; }
rmSync(dir, { recursive: true, force: true });
if (!bad) console.log('undercity-compose-check ok: the compose script reproduces undercity.json, and the crop script firstlight.json, byte for byte');
process.exit(bad ? 1 : 0);
