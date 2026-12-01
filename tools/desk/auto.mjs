// Automatic feedback intake: every few minutes the desk pulls new reports from every game (Hardlight, Hardlight Lab,
// SailOut, FoundryLab, web and desktop all post to the same intake), and when there are new ones it runs the analysis
// (triage, Sonnet presort, summary) on its own when `analyze` is on (DESK_AUTO_ANALYZE=1; off by default since kr0 2026-12-01: no tokens
// spent on a timer, the Analyze button does it when kr0 is ready). It only reads and commits feedback reports and triage files to main:
// it never uploads, deploys or sends priorities. kr0's manual steps stay: Pull latest (an immediate refresh), and
// committing to or adjusting priorities. State lives in the desk store (collection pulse, doc auto).
import { feedbackIndex } from './feedback.mjs';

export function createAuto({ analyze = false, root, store, pull, gitPull, pulse, busy = () => false, everyMs = 5 * 60e3, firstMs = 60e3, retryFailedMs = 15 * 60e3, now = () => new Date(), log = () => {}, setT = setTimeout, clearT = clearTimeout }) {
  let timer = null, stopped = false;
  const read = () => store.get('pulse', 'auto') || { enabled: true };
  const save = patch => store.set('pulse', 'auto', { ...read(), ...patch });
  async function tick() {
    const st = read(); let result = '', error = null, failures = st.failures || 0;
    if (!st.enabled) result = 'off';
    else if (busy() || pulse.busy()) result = 'busy, skipped';
    else {
      try {
        try { await pull(); } catch (e) { log('desk: auto pull failed, using what the repo has:', e.message); }
        try { await gitPull(); } catch (e) { log('desk: auto git pull failed:', e.message); }
        const n = feedbackIndex(root).counts.unrouted;
        const last = pulse.state();
        if (!n) result = 'nothing new';
        else if (!analyze) result = `${n} new reports pulled and waiting; press Analyze new reports`;
        else if (last.state === 'failed' && now().getTime() - Date.parse(last.finishedAt || 0) < retryFailedMs) result = `${n} new reports waiting; the last analysis failed (${String(last.error || '').slice(0, 80)}), retrying in under 15 minutes`;
        else { const r = pulse.start({ pull: false }); result = r.already ? 'an analysis is already running' : `analyzing ${n} new reports`; }
        failures = 0;
      } catch (e) { failures++; error = String(e.message).slice(0, 200); result = 'check failed'; }
    }
    const delay = everyMs * (1 + Math.min(failures, 3));
    save({ lastTick: now().toISOString(), lastResult: result, lastError: error, failures, everyMin: Math.round(everyMs / 60e3), nextTick: new Date(now().getTime() + delay).toISOString() });
    return { result, delay };
  }
  const loop = ms => { if (stopped) return; timer = setT(async () => { let d = everyMs; try { d = (await tick()).delay; } catch (e) { log('desk: auto tick error:', e.message); } loop(d); }, ms); timer.unref?.(); };
  return {
    tick, state: read,
    start() { stopped = false; save({ everyMin: Math.round(everyMs / 60e3), nextTick: new Date(now().getTime() + firstMs).toISOString() }); loop(firstMs); },
    stop() { stopped = true; clearT(timer); },
    setEnabled(b) { save({ enabled: !!b, failures: 0 }); return read(); },
  };
}
