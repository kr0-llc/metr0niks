// Loads API keys from a .env file that git ignores, so nothing has to be exported by hand.
// Looks in this checkout's root, then the main checkout (worktrees share it). A variable
// already set in the shell wins. Template: .env.example. Never commit a real .env.
import fs from 'node:fs';
import path from 'node:path';
import { execSync } from 'node:child_process';

const sh = (c) => { try { return execSync(c, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim(); } catch { return ''; } };
const top = sh('git rev-parse --show-toplevel');
const common = sh('git rev-parse --path-format=absolute --git-common-dir');
const dirs = [...new Set([top, common && path.dirname(common)].filter(Boolean))];
for (const d of dirs) {
  const f = path.join(d, '.env');
  if (fs.existsSync(f)) process.loadEnvFile(f);
}
