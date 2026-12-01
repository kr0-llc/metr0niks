// tools/web/deploy-lib.mjs and deploy-state.mjs: the decisions behind autodeploy.sh (no git, no Unity).
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import assert from 'node:assert/strict'; import { execFileSync } from 'node:child_process';
import { decide, countEditors, recordFailure, pruneList, releaseName, publish, linkOldBuild, swapSymlink, readState, ownFiles, WATCHED, MIN_FREE_GB, freeGBFromMeminfo, MAX_ATTEMPTS, itchVersions, itchCommit } from '../../tools/web/deploy-lib.mjs';
let n = 0; const ok = (c, m) => { assert.ok(c, m); n++; };
const H = 'a'.repeat(40), H2 = 'b'.repeat(40);

// changed-paths decision: a push that touches only docs does not build; one that touches Unity inputs does
ok(JSON.stringify(WATCHED) === JSON.stringify(['unity/Assets', 'unity/Packages', 'unity/ProjectSettings']), 'only Unity inputs are watched');
ok(decide({}, H, true, 0).action === 'build', 'first run builds');
ok(decide({ commit: H, buildId: 'x' }, H2, false, 0).action === 'skip' && decide({ commit: H, buildId: 'x' }, H2, false, 0).advance === true, 'docs-only push: skip and advance');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 0).action === 'build', 'Unity change: build');
ok(decide({ commit: H, buildId: 'x' }, H, true, 0).action === 'skip', 'already deployed: skip');
{ const t = Date.parse('2026-11-23T12:00:00Z'), st = { commit: H, buildId: 'x', finishedAt: '2026-11-23T11:40:00Z' };
  ok(decide(st, H2, true, 0, 99, 16, t, 45).action === 'skip' && /cooldown/.test(decide(st, H2, true, 0, 99, 16, t, 45).reason), 'cooldown: a build 20 min ago holds the next');
  ok(decide(st, H2, true, 0, 99, 16, t + 26 * 60000, 45).action === 'build', 'cooldown over: build');
  ok(decide(st, H2, true, 0, 99, 16, t, 0).action === 'build', 'cooldown 0: off');
  ok(decide({ commit: H }, H2, true, 0, 99, 16, t, 45).action === 'build', 'no finished build yet: no cooldown'); }
// no Editor cap: free memory decides
ok(decide({ commit: H, buildId: 'x' }, H2, true, 5, 40).action === 'build', '5 Editors with 40 GB free: build');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 6, 40).action === 'skip' && /cap 6/.test(decide({ commit: H, buildId: 'x' }, H2, true, 6, 40).reason), 'Editor cap full: the build waits');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 8, 40, 16, Date.now(), 0, 10).action === 'build', 'the cap can be raised');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 2, MIN_FREE_GB - 1).action === 'skip', 'under the memory floor: skip');
ok(/GB free \(needs 16\) with 2 Unity Editors/.test(decide({ commit: H, buildId: 'x' }, H2, true, 2, 15).reason), 'the skip says why');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 3, NaN).action === 'build', 'unknown memory does not block');
ok(decide({ commit: H, buildId: 'x' }, H2, true, 3, 20, 24).action === 'skip', 'the floor can be raised');
ok(Math.abs(freeGBFromMeminfo('MemTotal: 131072000 kB\nMemAvailable:   33554432 kB\n') - 32) < 1e-9 && Number.isNaN(freeGBFromMeminfo('')), 'MemAvailable parsed in GB');
// what itch already has: the VERSION column of butler status (build.sh --userversion yyyymmdd-hhmm-<sha>)
{ const row = (ch, v) => `| ${ch.padEnd(17)} | #20707755 | ✓ #2559013 (from #2546758) | ${v.padEnd(23)} |`;
  const t = (w, l) => ['+---+', '|      CHANNEL      |  UPLOAD   |           BUILD            |         VERSION         |', row('linux-hardlight', l), row('windows-hardlight', w), '+---+'].join('\n');
  ok(itchVersions(t('20261201-0130-487332a95', '20261201-0130-487332a95'))['windows-hardlight'] === '487332a95', 'itch: version column parsed to the sha');
  ok(itchCommit(t('20261201-0130-487332a95', '20261201-0130-487332a95')) === '487332a95', 'itch: both channels on one commit');
  ok(itchCommit(t('20261201-0130-487332a95', '20261129-2128-e183c8b37')) === '', 'itch: channels differ, no single commit');
  ok(itchCommit(t('20261201-0130-487332a95', '')) === '' && itchCommit('') === '' && itchCommit('butler: not logged in') === '', 'itch: a processing row or unreadable status gives none'); }
// retries: 3 attempts per commit, then wait for a newer one
let st = {}; for (let i = 1; i <= MAX_ATTEMPTS; i++) { ok(decide(st, H, true, 0).action === 'build', 'attempt ' + i); st = recordFailure(st, H, 't'); }
ok(st.failed.attempts === 3 && decide(st, H, true, 0).action === 'skip', 'after 3 failures the same commit is not retried');
ok(decide(st, H2, true, 0).action === 'build' && recordFailure(st, H2, 't').failed.attempts === 1, 'a newer commit is tried again, attempts restart');
// counting Editors from ps: the shell that merely names the path, and the deploy clone's own run, do not count
const ps = ` 11 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -projectpath /a/unity -useHub
 12 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -projectPath /clone/unity -quit
 13 /bin/bash -c pgrep -af "Editor/Unity " -projectpath /x
 14 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -projectpath /b/unity
 15 node tools/web/serve.mjs`;
ok(countEditors(ps) === 3 && countEditors(ps, '/clone/unity') === 2, 'Editor count ignores shells and the excluded clone');
// prune keeps the newest 3 and never deletes current
const names = ['20261118T100000-a', '20261118T110000-b', '20261118T120000-c', '20261118T130000-d', '20261118T090000-z'];
ok(JSON.stringify(pruneList(names)) === JSON.stringify(['20261118T090000-z', '20261118T100000-a']), 'keep newest 3');
ok(pruneList(names, 3, '20261118T090000-z').join() === '20261118T100000-a', 'never prune current');
ok(pruneList(['a', 'b']).length === 0, 'fewer than 3: nothing pruned');
ok(releaseName(new Date('2026-11-18T10:20:30Z'), 'x/y.1') === '20261118T102030-x_y.1', 'release names sort by time');

// release, hard links, atomic swap, prune on a real folder
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'hldeploy-')); const mk = (dir, files) => { for (const [f, c] of Object.entries(files)) { fs.mkdirSync(path.dirname(path.join(dir, f)), { recursive: true }); fs.writeFileSync(path.join(dir, f), c); } };
const dep = path.join(tmp, 'deploy'); fs.mkdirSync(dep);
mk(path.join(tmp, 'out1'), { 'index.html': '1', 'build-id.txt': 'B1', 'Build/old.wasm.br': 'old', 'Build/loader1.js': 'l1' });
const r1 = publish(dep, path.join(tmp, 'out1'), 'B1', new Date('2026-11-18T10:00:00Z'));
ok(fs.realpathSync(path.join(dep, 'current')) === fs.realpathSync(r1.dest) && fs.existsSync(path.join(dep, 'current', 'Build', 'old.wasm.br')), 'first release live through the link');
mk(path.join(tmp, 'out2'), { 'index.html': '2', 'build-id.txt': 'B2', 'Build/new.wasm.br': 'new', 'Build/loader1.js': 'l1-changed' });
const r2 = publish(dep, path.join(tmp, 'out2'), 'B2', new Date('2026-11-18T11:00:00Z'));
ok(fs.readFileSync(path.join(dep, 'current', 'index.html'), 'utf8') === '2', 'link now points at release 2');
ok(r2.linked === 1 && fs.readFileSync(path.join(r2.dest, 'Build', 'old.wasm.br'), 'utf8') === 'old', 'old hashed file hard-linked into the new release');
ok(fs.statSync(path.join(r1.dest, 'Build', 'old.wasm.br')).ino === fs.statSync(path.join(r2.dest, 'Build', 'old.wasm.br')).ino, 'same inode: a link, not a copy');
ok(fs.readFileSync(path.join(r2.dest, 'Build', 'loader1.js'), 'utf8') === 'l1-changed', 'a file the new build has is never overwritten by the old one');
ok(fs.readFileSync(path.join(r1.dest, 'index.html'), 'utf8') === '1', 'old release untouched (rollback target)');
// three releases in a row: the third holds its own files and the second's own, not the first's (nothing piles up)
mk(path.join(tmp, 'out3'), { 'index.html': '3', 'build-id.txt': 'B3', 'Build/third.wasm.br': 'third', 'Build/loader3.js': 'l3' });
const r3 = publish(dep, path.join(tmp, 'out3'), 'B3', new Date('2026-11-18T11:30:00Z')); const b3 = fs.readdirSync(path.join(r3.dest, 'Build')).sort();
ok(!b3.includes('old.wasm.br'), 'third release does not contain the first release\'s files');
ok(b3.includes('new.wasm.br') && b3.includes('third.wasm.br') && b3.includes('loader3.js') && r3.linked === 2 && b3.includes('loader1.js'), 'third release has its own files plus the second\'s own');
ok(JSON.stringify(ownFiles(r3.dest)) === JSON.stringify(['loader3.js', 'third.wasm.br']), '.own lists only what the build made, not linked files');
ok(ownFiles(path.join(tmp, 'nowhere')).length === 0 && linkOldBuild(path.join(tmp, 'nowhere'), r3.dest) === 0, 'a release without .own links nothing forward');
for (const [i, t] of ['12', '13', '14'].entries()) { mk(path.join(tmp, 'o' + i), { 'build-id.txt': 'B' + t, 'index.html': t }); publish(dep, path.join(tmp, 'o' + i), 'B' + t, new Date(`2026-11-18T${t}:00:00Z`)); }
const left = fs.readdirSync(path.join(dep, 'releases')).sort(); ok(left.length === 3 && left[2].endsWith('B14') && !left.some(x => x.endsWith('-B1')), 'only the newest 3 releases remain');
ok(fs.readFileSync(path.join(dep, 'current', 'index.html'), 'utf8') === '14', 'current is the newest after pruning');
swapSymlink(path.join(dep, 'current'), path.join(dep, 'releases', left[0])); ok(fs.realpathSync(path.join(dep, 'current')).endsWith(left[0]) && !fs.readdirSync(dep).some(x => x.includes('.tmp-')), 'swap (rollback) leaves no temp link');

// CLI: decide / publish / fail with state.json
// a tiny memory floor by default so the checks do not depend on this machine's free memory
const cliEnv = (min, ...a) => execFileSync('node', [path.resolve('tools/web/deploy-state.mjs'), ...a], { encoding: 'utf8', env: { ...process.env, HL_DEPLOY_MIN_FREE_GB: min, HL_DEPLOY_COOLDOWN_MIN: '0' } }).trim();
const cli = (...a) => cliEnv('0.001', ...a);
const d2 = path.join(tmp, 'd2'); fs.mkdirSync(d2);
ok(cli('decide', d2, H, '1', '0') === 'build', 'cli: first build');
mk(path.join(tmp, 'c1'), { 'build-id.txt': '2026-11-18.aaaaaaa\n', 'index.html': 'c' });
ok(/deployed 2026-11-18.aaaaaaa/.test(cli('publish', d2, path.join(tmp, 'c1'), H, '42', '/log/x')), 'cli: publish');
let s = readState(path.join(d2, 'state.json')); ok(s.commit === H && s.buildId === '2026-11-18.aaaaaaa' && s.result === 'ok' && s.seconds === 42 && s.log === '/log/x' && s.size > 0 && s.finishedAt, 'state.json has commit, buildId, finishedAt, seconds, result, size, log');
ok(cli('decide', d2, H2, '0', '0').startsWith('skip') && readState(path.join(d2, 'state.json')).commit === H2, 'cli: docs-only push advances the commit without building');
ok(/^skip cooldown/.test(execFileSync('node', [path.resolve('tools/web/deploy-state.mjs'), 'decide', d2, H2 + 'x', '1', '0'], { encoding: 'utf8', env: { ...process.env, HL_DEPLOY_MIN_FREE_GB: '0.001', HL_DEPLOY_COOLDOWN_MIN: '' } }).trim()), 'cli: default cooldown holds a build right after a publish');
ok(cli('decide', d2, H2 + 'x', '1', '20').startsWith('skip 20 Unity Editors open (cap'), 'cli: twenty Editors: the build waits for the cap');
ok(cli('decide', d2, H2 + 'x', '1', '2') === 'build', 'cli: two Editors with memory free: build');
ok(/GB free \(needs 1000000\) with 5 Unity Editors open/.test(cliEnv('1000000', 'decide', d2, H2 + 'x', '1', '5')), 'cli: under the memory floor: skip and say why');
const H3 = 'c'.repeat(40); for (let i = 0; i < 3; i++) cli('fail', d2, H3, '9', '/log/f');
s = readState(path.join(d2, 'state.json')); ok(s.failed.attempts === 3 && s.buildId === '2026-11-18.aaaaaaa' && fs.existsSync(path.join(d2, 'current')), 'cli: failure keeps the old release and counts attempts');
ok(cli('decide', d2, H3, '1', '0').startsWith('skip'), 'cli: third failure stops the retries');
ok(/FAILED/.test(fs.readFileSync(path.join(d2, 'deploy.log'), 'utf8')) && /ok /.test(fs.readFileSync(path.join(d2, 'deploy.log'), 'utf8')), 'deploy.log is appended to');
ok((await import('../../tools/web/deploy-lib.mjs')).EDITOR_CAP === (await import('../../tools/editors/cap-lib.mjs')).CAP, 'deploy Editor cap matches tools/editors/cap-lib.mjs');
fs.rmSync(tmp, { recursive: true, force: true }); console.log(`web-deploy-check: ${n} checks pass`);
