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
rmSync(dir, { recursive: true, force: true });
if (!bad) console.log('undercity-compose-check ok: the compose script reproduces undercity.json byte for byte');
process.exit(bad ? 1 : 0);
