// Reads the live machine for the cap and the sentinel (cap-lib.mjs holds the rules). Linux only.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { execFileSync } from 'node:child_process';
import { listAll, memFromMeminfo, CAP, UTEST_MAX, START_FREE_GB, DISK_MIN_GB } from './cap-lib.mjs';

const num = (v, d) => (v !== undefined && v !== '' && Number.isFinite(Number(v)) ? Number(v) : d);
export const limits = () => ({
  cap: num(process.env.HL_EDITOR_CAP, CAP),
  utestMax: num(process.env.UTEST_MAX_RUNNERS, UTEST_MAX),
  startFreeGB: num(process.env.HL_EDITOR_START_FREE_GB, START_FREE_GB),
  diskMinGB: num(process.env.HL_EDITOR_DISK_MIN_GB, DISK_MIN_GB),
});
export const editors = () => listAll(execFileSync('ps', ['-eo', 'pid,ppid,etimes,args'], { encoding: 'utf8', maxBuffer: 1 << 28 }));
export const mem = () => { try { return memFromMeminfo(fs.readFileSync('/proc/meminfo', 'utf8')); } catch { return { availGB: NaN, totalGB: NaN, swapUsedShare: 0 }; } };
export function shm(dir = '/dev/shm') {
  try { const s = fs.statfsSync(dir); return { share: 1 - s.bfree / s.blocks, usedGB: ((s.blocks - s.bfree) * s.bsize) / 2 ** 30 }; } catch { return { share: 0, usedGB: 0 }; }
}
export const disk = (dir = '/') => { try { const s = fs.statfsSync(dir); return (s.bavail * s.bsize) / 2 ** 30; } catch { return NaN; } };
export const load1 = () => os.loadavg()[0];
export const cores = () => os.cpus().length;
export const sleep = ms => new Promise(r => setTimeout(r, ms));

// The default home of kr0's own checkout, never closed by the sentinel.
export const mainCheckout = () => path.join(os.homedir(), 'Developer/Metr0niks/unity');
