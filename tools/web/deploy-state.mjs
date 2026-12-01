// CLI for autodeploy.sh: keeps the shell thin. All logic lives in deploy-lib.mjs.
//   decide <deployDir> <head> <changed 0|1> <editors>   prints "build" or "skip <reason>" (exit 0); `advance` rows also move state.commit
//                                                       reads free memory itself (/proc/meminfo); skips under MIN_FREE_GB or HL_DEPLOY_MIN_FREE_GB
//   editors <excludeProject>                            prints the number of open Unity Editors
//   publish <deployDir> <buildOut> <head> <seconds> <log>   release + link + swap + prune + state.json (result ok)
//   fail <deployDir> <head> <seconds> <log>             records the failure, keeps the old release
import path from 'node:path'; import fs from 'node:fs'; import { execFileSync } from 'node:child_process';
import { decide, countEditors, freeGBFromMeminfo, itchCommit, MIN_FREE_GB, COOLDOWN_MIN, publish, recordFailure, readState, writeState } from './deploy-lib.mjs';

const [cmd, ...a] = process.argv.slice(2);
const stateFile = d => path.join(d, 'state.json');
const logLine = (d, s) => fs.appendFileSync(path.join(d, 'deploy.log'), `${new Date().toISOString()} ${s}\n`);
if (cmd === 'decide') {
  const [dir, head, changed, editors] = a; const st = readState(stateFile(dir));
  let free = NaN; try { free = freeGBFromMeminfo(fs.readFileSync('/proc/meminfo', 'utf8')); } catch {}
  const min = Number(process.env.HL_DEPLOY_MIN_FREE_GB) || MIN_FREE_GB;
  const cd = process.env.HL_DEPLOY_COOLDOWN_MIN; const cool = cd !== undefined && cd !== '' && Number.isFinite(Number(cd)) ? Number(cd) : COOLDOWN_MIN;
  const ec = Number(process.env.HL_EDITOR_CAP) || undefined;
  const d = decide(st, head, changed === '1', Number(editors), free, min, Date.now(), cool, ec);
  if (d.advance) writeState(stateFile(dir), { ...st, commit: head, checkedAt: new Date().toISOString() });  // docs-only push: nothing to build, remember the commit
  if (d.action === 'skip' && d.reason !== 'up to date') logLine(dir, `skip ${head.slice(0, 8)}: ${d.reason}`);
  console.log(d.action === 'build' ? 'build' : 'skip ' + d.reason);
} else if (cmd === 'itch') {
  // `butler status USER/GAME | node deploy-state.mjs itch`: the commit (short sha) on every itch channel, or an empty line
  let t = ''; try { t = fs.readFileSync(0, 'utf8'); } catch {}
  console.log(itchCommit(t));
} else if (cmd === 'editors') {
  console.log(countEditors(execFileSync('ps', ['-eo', 'pid,args'], { encoding: 'utf8', maxBuffer: 1 << 28 }), a[0] || ''));
} else if (cmd === 'publish') {
  const [dir, out, head, seconds, log] = a;
  const buildId = fs.readFileSync(path.join(out, 'build-id.txt'), 'utf8').trim();
  const r = publish(dir, out, buildId); const now = new Date().toISOString();
  const st = readState(stateFile(dir)); delete st.failed;
  writeState(stateFile(dir), { ...st, commit: head, buildId, finishedAt: now, seconds: Number(seconds), result: 'ok', size: r.size, release: r.name, log });
  logLine(dir, `ok ${head.slice(0, 8)} build ${buildId} in ${seconds}s, ${(r.size / 1048576).toFixed(0)} MB, ${r.linked} old files linked -> ${r.name}`);
  console.log(`deployed ${buildId} (${r.name})`);
} else if (cmd === 'fail') {
  const [dir, head, seconds, log] = a; const now = new Date().toISOString();
  const st = recordFailure(readState(stateFile(dir)), head, now); st.lastFailure = { commit: head, at: now, seconds: Number(seconds), result: 'failed', log };
  writeState(stateFile(dir), st);
  logLine(dir, `FAILED ${head.slice(0, 8)} after ${seconds}s (attempt ${st.failed.attempts}); old release kept; log ${log}`);
  console.log(`failure recorded (attempt ${st.failed.attempts})`);
} else { console.error('usage: deploy-state.mjs decide|itch|editors|publish|fail ...'); process.exit(2); }
