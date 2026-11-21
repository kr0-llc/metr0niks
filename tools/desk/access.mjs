// Cloudflare Access JWT check (plan section 8, the second lock). Off unless DESK_ACCESS_TEAM and DESK_ACCESS_AUD are set.
// Every request then needs a token (header Cf-Access-Jwt-Assertion, or the CF_Authorization cookie) that is:
// RS256-signed by one of the team's keys (https://<team>.cloudflareaccess.com/cdn-cgi/access/certs, cached for an hour),
// for this application (aud), from this team (iss), not expired, and for an allowed email (DESK_ACCESS_EMAILS).
// node:crypto only; no dependency.
import crypto from 'node:crypto';

const b64urlJson = s => JSON.parse(Buffer.from(s, 'base64url').toString('utf8'));

export function teamOrigin(team) {
  const t = String(team || '').trim().replace(/^https?:\/\//, '').replace(/\/.*$/, '');
  if (!t) throw new Error('access: team is empty');
  return 'https://' + (t.includes('.') ? t : `${t}.cloudflareaccess.com`);
}

// keys: async () => ({ keys: [jwk...] }) (tests pass their own); default fetches the team's certs endpoint.
// Key fetches (review F4): one at a time (single flight), each with a timeout, at most one try per retryMs after a
// failure, and on failure the last good keys stay in use (stale-if-error), so a certs blip never locks kr0 out.
export function createAccessVerifier({ team, aud, emails, fetchKeys, now = () => Date.now(), leewaySec = 60, timeoutMs = 5000, retryMs = 30e3, maxAgeMs = 3600e3 } = {}) {
  if (!team || !aud) throw new Error('access: team and aud are required');
  const allowed = new Set((Array.isArray(emails) ? emails : String(emails || '').split(',')).map(e => e.trim().toLowerCase()).filter(Boolean));
  if (!allowed.size) throw new Error('access: set at least one allowed email (DESK_ACCESS_EMAILS)');
  const iss = teamOrigin(team);
  const certsUrl = iss + '/cdn-cgi/access/certs';
  const getKeys = fetchKeys || (async () => { const r = await fetch(certsUrl, { signal: AbortSignal.timeout(timeoutMs) }); if (!r.ok) throw new Error('certs HTTP ' + r.status); return r.json(); });
  let cache = null, cachedAt = 0, lastTry = -Infinity, inflight = null, lastError = null;
  const withTimeout = p => new Promise((resolve, reject) => { const t = setTimeout(() => reject(new Error('certs fetch timed out')), timeoutMs); p.then(v => { clearTimeout(t); resolve(v); }, e => { clearTimeout(t); reject(e); }); });
  function refresh() {
    if (inflight) return inflight;
    lastTry = now();
    inflight = withTimeout(Promise.resolve().then(getKeys)).then(j => {
      const keys = new Map();
      for (const k of (j && j.keys) || []) if (k.kty === 'RSA' && k.kid) try { keys.set(k.kid, crypto.createPublicKey({ key: k, format: 'jwk' })); } catch (e) {}
      if (!keys.size) throw new Error('certs had no RSA keys');
      cache = keys; cachedAt = now(); lastError = null;
    }).catch(e => { lastError = e.message; }).finally(() => { inflight = null; });
    return inflight;
  }
  async function keyFor(kid) {
    const stale = !cache || now() - cachedAt >= maxAgeMs;
    const unknown = cache && !cache.has(kid);
    if ((stale || unknown) && now() - lastTry >= retryMs) await refresh();
    else if (!cache && inflight) await inflight;
    if (!cache) throw new Error('signing keys unavailable' + (lastError ? ` (${lastError})` : ''));
    return cache.get(kid);   // stale-if-error: the last good keys
  }
  // Resolves to the verified claims, or throws an Error whose message says why (never logged with the token).
  return async function verify(token) {
    if (typeof token !== 'string' || !token) throw new Error('missing token');
    const parts = token.split('.');
    if (parts.length !== 3) throw new Error('malformed token');
    let head, claims;
    try { head = b64urlJson(parts[0]); claims = b64urlJson(parts[1]); } catch (e) { throw new Error('malformed token'); }
    if (head.alg !== 'RS256') throw new Error('alg must be RS256');
    const key = await keyFor(head.kid);
    if (!key) throw new Error('unknown key id');
    const ok = crypto.verify('RSA-SHA256', Buffer.from(parts[0] + '.' + parts[1]), key, Buffer.from(parts[2], 'base64url'));
    if (!ok) throw new Error('bad signature');
    const auds = Array.isArray(claims.aud) ? claims.aud : [claims.aud];
    if (!auds.includes(aud)) throw new Error('wrong aud');
    if (claims.iss !== iss) throw new Error('wrong iss');
    const t = now() / 1000;
    if (typeof claims.exp !== 'number' || claims.exp + leewaySec < t) throw new Error('expired');
    if (typeof claims.nbf === 'number' && claims.nbf - leewaySec > t) throw new Error('not yet valid');
    if (!allowed.has(String(claims.email || '').toLowerCase())) throw new Error('email not allowed');
    return claims;
  };
}

export function tokenOf(req) {
  const h = req.headers['cf-access-jwt-assertion'];
  if (h) return String(h);
  const m = String(req.headers.cookie || '').match(/(?:^|;\s*)CF_Authorization=([^;]+)/);
  return m ? m[1] : '';
}

// From the environment: null (off) unless both DESK_ACCESS_TEAM and DESK_ACCESS_AUD are set.
export function accessFromEnv(env = process.env) {
  if (!env.DESK_ACCESS_TEAM && !env.DESK_ACCESS_AUD) return null;
  if (!env.DESK_ACCESS_TEAM || !env.DESK_ACCESS_AUD) throw new Error('access: set both DESK_ACCESS_TEAM and DESK_ACCESS_AUD (or neither)');
  return createAccessVerifier({ team: env.DESK_ACCESS_TEAM, aud: env.DESK_ACCESS_AUD, emails: env.DESK_ACCESS_EMAILS });
}
