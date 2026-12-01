// The lore agent on the PC desk: POST /api/ask runs Claude Code (`claude -p`) in the desk's clone with read-only tools
// (Read, Grep, Glob), after the server's own RAG search (tools/rag, the same BM25 as `npm run lore:ask`) hands it the
// best matching sections. It uses kr0's Claude login on this PC (`claude setup-token` or `claude` then /login, once).
// One question at a time; each answer is a fresh session (no history kept on the PC; the page sends the last turns).
import { spawn } from 'node:child_process';
import { buildChunks, buildIndex, search } from '../rag/lib.mjs';

export const ASK_RULES = `You are the Metr0niks lore agent, the keeper of the project's RAG (lore bible, GDD and TDD rules, prototype specs, decisions, kr0's verdicts, art specs, proposals, text). kr0, who owns every decision, is asking you on the Project Desk. You run inside the project's repository with read-only tools.
Rules: the search results below come first; read more files (Read, Grep, Glob) when they are not enough. Answer only from the repository. Say for each fact whether it is canon, a rule, proposed or only an idea, and cite the file path (and lore id) in brackets. If the repository does not say, say so plainly; never invent canon, names or numbers. Write kr0 and Metr0niks with a zero. Keep answers short and direct. Format in Markdown (short paragraphs, bullet lists, **bold**, backticks for paths and ids). End with one last line exactly like: Tags: #juggernaut #enemy #hardlight (2 to 5 lowercase hashtags, a-z 0-9 hyphens) that would group the items this answer is about.`;

const clip = (s, n) => { s = String(s || ''); return s.length > n ? s.slice(0, n) + '…' : s; };

// Runs `claude -p` and resolves with its JSON result. Tests pass their own runner.
export function runClaude(prompt, { cwd, timeoutMs = 240e3, bin = process.env.DESK_CLAUDE_BIN || 'claude', model = process.env.DESK_ASK_MODEL || 'sonnet', tools = 'Read,Grep,Glob', maxTurns = 0 } = {}) {
  return new Promise((resolve, reject) => {
    const args = ['-p', '--model', model, '--output-format', 'json', '--tools', tools, '--allowedTools', tools, '--no-session-persistence', '--max-turns', String(maxTurns || (tools ? 12 : 2))];
    const p = spawn(bin, args, { cwd, stdio: ['pipe', 'pipe', 'pipe'], env: { ...process.env, CLAUDE_CODE_ENTRYPOINT: 'metr0niks-desk' } });
    let out = '', err = '';
    const t = setTimeout(() => { p.kill('SIGTERM'); reject(new Error('the lore agent took longer than ' + timeoutMs / 1000 + ' s')); }, timeoutMs);
    p.stdout.on('data', d => { out += d; });
    p.stderr.on('data', d => { err += d; });
    p.on('error', e => { clearTimeout(t); reject(new Error(e.code === 'ENOENT' ? 'Claude Code (claude) is not installed on this PC' : e.message)); });
    p.on('close', code => {
      clearTimeout(t);
      let j = null; try { j = JSON.parse(out.trim().split('\n').pop()); } catch (e) {}
      if (!j) return reject(new Error(clip(err.trim() || `claude exited ${code} without a result`, 300)));
      if (j.is_error) return reject(Object.assign(new Error(clip(j.result || 'Claude returned an error', 300)), { code: /not logged in|login/i.test(j.result || '') ? 'not_logged_in' : 'claude_error' }));
      resolve({ text: String(j.result || ''), cost: j.total_cost_usd || 0, ms: j.duration_ms || 0 });
    });
    p.stdin.end(prompt);
  });
}

export function createAsk({ root, run = runClaude, maxIndexAgeMs = 5 * 60e3, now = () => Date.now() } = {}) {
  let index = null, builtAt = 0, busy = false;
  const getIndex = () => { if (!index || now() - builtAt > maxIndexAgeMs) { index = buildIndex(buildChunks(root)); builtAt = now(); } return index; };
  return async function ask({ question, history = [] } = {}) {
    const q = String(question || '').trim();
    if (!q) throw Object.assign(new Error('empty question'), { status: 400 });
    if (q.length > 4000) throw Object.assign(new Error('question too long (4000 characters at most)'), { status: 400 });
    if (busy) throw Object.assign(new Error('the lore agent is answering another question; ask again in a moment'), { status: 429 });
    busy = true;
    try {
      const hits = search(getIndex(), q, { k: 10 });
      const ctx = hits.map(({ chunk: c }) => `--- ${c.path}${c.heading ? ' > ' + c.heading : ''} [${c.kind}${c.status ? ', ' + c.status : ''}${c.lore_id ? ', ' + c.lore_id : ''}]\n${clip(c.text, 1800)}`).join('\n\n');
      const past = (Array.isArray(history) ? history : []).slice(-8).map(m => `${m.role === 'me' ? 'kr0' : 'You'}: ${clip(m.text, 2000)}`).join('\n\n');
      const prompt = `${ASK_RULES}\n\n# Search results for the question\n\n${ctx || '(no matches)'}\n\n${past ? '# Conversation so far\n\n' + past + '\n\n' : ''}# kr0's question\n\n${q}`;
      const r = await run(prompt, { cwd: root });
      return { text: r.text, sources: [...new Set(hits.map(h => h.chunk.path))].slice(0, 8), ms: r.ms };
    } finally { busy = false; }
  };
}
