// Metr0niks Style Guide Agent: the rule table and the code (no-model) checks.
// The text of each rule, with its GDD / decision source, is tools/style/guide.md.

export const KINDS = {
  bark: { max: 8 }, comms: { max: 25 }, item: { max: 30 }, quest: { max: 60 }, codex: { max: 150 }, art: { max: 120 },
};

// check: 'auto' (code only), 'judge' (model only), 'both' (lower of the two).
// kinds: where the rule applies (missing = every kind).
export const RULES = [
  { id: 'SG-01', name: 'Metr0niks and kr0 with a zero', check: 'auto', weight: 2, cite: 'CLAUDE.md Brand; lore/style.md' },
  { id: 'SG-02', name: 'Krew is the faction, team is the pilots', check: 'auto', weight: 2, cite: 'GDD-D151 (6)' },
  { id: 'SG-03', name: 'Player words (mission, alert, garage, extract, mech, pilot, The State)', check: 'auto', weight: 2, cite: 'GDD-D151; GDD Glossary; LORE-D7' },
  { id: 'SG-04', name: 'Uplink, UPLINK TAKEN, KREW-HELD; Upl1nk only in comms', check: 'auto', weight: 2, cite: 'LORE-D8; GDD-D151 (5)' },
  { id: 'SG-05', name: 'Name the Juggernaut, never "boss"', check: 'auto', weight: 2, cite: 'GDD Interface (Boss); terminology audit' },
  { id: 'SG-06', name: 'The four districts; Night Bazaar is a stop', check: 'auto', weight: 2, cite: 'GDD-D172; LORE-D13' },
  { id: 'SG-07', name: 'No real brands, people or cities', check: 'auto', weight: 1, cite: 'lore/style.md; art bible Never' },
  { id: 'SG-08', name: 'Banned words, gore', check: 'auto', weight: 1, cite: 'lore/style.md Banned; GDD Art direction Never' },
  { id: 'SG-09', name: 'Length by kind', check: 'auto', weight: 1, cite: 'lore/style.md Lengths' },
  { id: 'SG-10', name: 'Voice: plain, clipped, show through things', check: 'judge', weight: 1, cite: 'lore/style.md Voice', kinds: ['bark', 'comms', 'item', 'quest', 'codex'] },
  { id: 'SG-11', name: 'The cast speaks in its lane', check: 'judge', weight: 1, cite: 'GDD World and story; GDD Audio', kinds: ['bark', 'comms', 'quest', 'codex'] },
  { id: 'SG-12', name: 'Colour ownership (Krew pink/cyan, State red on gunmetal, sodium = lamps)', check: 'both', weight: 2, cite: 'GDD Art direction; art bible Palette; LORE-D1' },
  { id: 'SG-13', name: 'Ink cyberpunk look', check: 'judge', weight: 1, cite: 'GDD Art direction; art bible', kinds: ['art'] },
  { id: 'SG-14', name: 'Shape language and 8 m scale', check: 'judge', weight: 1, cite: 'GDD Art direction; art bible; LORE-D2', kinds: ['art', 'codex', 'item'] },
  { id: 'SG-15', name: 'Signs: real English/Chinese shop words, no words generated into images', check: 'both', weight: 1, cite: 'Undercity plan (kr0 2026-11-22, ASSET-101); art bible Text in images', kinds: ['art', 'codex'] },
  { id: 'SG-16', name: 'Netsight and its powers', check: 'both', weight: 1, cite: 'GDD Netsight; Glossary' },
  { id: 'SG-17', name: "The Krew's goal per district; scrap; no revive", check: 'judge', weight: 1, cite: 'GDD-D172; LORE-D13; LORE-D9' },
  { id: 'SG-18', name: 'Specific to Metr0niks', check: 'both', weight: 1, cite: 'assignment brief' },
];

export const applies = (rule, kind) => !rule.kinds || rule.kinds.includes(kind);

const REAL = ['Tokyo', 'Neo[- ]?Tokyo', 'New York', 'Hong Kong', 'Kowloon', 'London', 'Paris', 'Shanghai', 'Seoul', 'Los Angeles', 'Detroit', 'Berlin', 'Moscow', 'Chicago',
  'Sony', 'Nike', 'Coca[- ]?Cola', 'Pepsi', 'Google', 'Apple', 'Samsung', 'Tesla', 'Amazon', 'Microsoft', 'Toyota', 'Honda', 'Nvidia', 'Marlboro', 'Red Bull', 'McDonald\'?s', 'Blade Runner', 'Cyberpunk 2077', 'Gundam', 'Evangelion', 'MechWarrior', 'Titanfall'];

// Each pattern: [regex, message]. Kinds filter where noted.
const PATTERNS = {
  'SG-01': [[/\bmetroni[ck]s\b/i, 'brand written without the zero'], [/\bkro\b/i, 'kr0 written without the zero'], [/\bmetro-?nix\b/i, 'brand misspelt']],
  'SG-02': [[/\bcrews?\b/i, '"crew" is retired: the faction is the Krew, the pilots are the team'], [/\bsquad(mates?)?\b(?! of)/i, '"squad" for the pilots: say team'], [/\bkrewmates?\b/i, 'say team or pilots']],
  'SG-03': [
    [/(?<!uplink )\braids?\b/i, '"raid" on its own: say mission (Uplink raid is allowed)'], [/\b(sorties?|exfil|evac)\b/i, 'retired word: say mission / extract'],
    [/\b(raid level|level \d)\b/i, 'say alert, not level'], [/\b(chop shop|hub)\b/i, 'say garage'], [/\bnew climb\b/i, 'say NEW CAMPAIGN'],
    [/\bsafehouse\b/i, 'say Chapel'], [/\b(robots?|mech ?suits?|power ?suits?)\b/i, 'say mech'], [/\bchassis\b/i, 'say frame'],
    [/\bplayers?\b/i, 'say pilot'], [/\bquests?\b/i, 'nothing in play is a quest'], [/\bgovernment\b/i, 'say The State'],
    [/\bthe police\b(?! walker)/i, 'the faction is The State'], [/\b(regime|empire|federation|corporation)\b/i, 'the enemy is The State (or the megacorps)'],
  ],
  'SG-04': [[/\bcrowns?\b/i, '"Crown" is retired: say Uplink'], [/\bextraction point\b/i, 'say the Uplink / the zone'], [/\buplink node\b/i, 'design word: the player reads UPLINK TAKEN / KREW-HELD']],
  'SG-05': [[/\bboss(es)?\b/i, 'name it: the Juggernaut']],
  'SG-06': [[/\bthe stacks\b/i, 'the Stacks was dropped (GDD-D172)'], [/\bsector \d+/i, 'districts have names, not sector numbers'], [/\bbazaar district\b|\bdistrict of the (night )?bazaar\b/i, 'the Night Bazaar is a stop, not a district']],
  'SG-07': [[new RegExp(`\\b(${REAL.join('|')})\\b`, 'i'), 'real-world name']],
  'SG-08': [[/lorem ipsum/i, 'placeholder text'], [/chosen one/i, 'banned cliché'], [/fourth wall/i, 'fourth-wall joke'], [/\b(blood|bloody|gore|guts|corpses?|dismember\w*|decapitat\w*|entrails)\b/i, 'gore']],
  'SG-12': [
    [/\b(state|juggernaut|walkers?|drones?|bulwarks?|snipers?|captain|ministry)\b[^.,;:!?]{0,40}\b(pink|cyan|magenta|teal)\b/i, 'pink/cyan on a State unit'],
    [/\b(pink|cyan|magenta|teal)\b[^.,;:!?]{0,25}\b(state|juggernaut|walkers?|drones?|bulwarks?|snipers?)\b/i, 'pink/cyan on a State unit'],
    [/\b(krew|our|my|your|dao's|pilot's)\b[^.,;:!?]{0,30}\bmechs?\b[^.,;:!?]{0,20}\b(red|crimson|scarlet)\b/i, 'State red on a Krew mech'],
    [/\b(red|crimson|scarlet)[- ](painted |armou?red )?(krew )?mech\b(?![^.]*\b(state|walker|enemy)\b)/i, 'red mech: red belongs to the State'],
    [/\bsodium[- ]orange\b[^.,;:!?]{0,25}\b(armou?r|plates?|paint|hull|mechs?|walkers?)\b/i, 'sodium orange is lamp light, never a unit colour'],
  ],
  'SG-15': [[/\b(signs?|banners?|posters?|billboards?)\b[^.]{0,40}\b(reads?|reading|says|saying|lettered|spelling|with the words)\b/i, 'asks the image model to write words', ['art']], [/["“][^"”]{2,}["”]/, 'quoted text in an art prompt: lettering goes in-engine', ['art']]],
  'SG-16': [[/\btrace\b[^.]{0,15}\bpower\b/i, 'Trace is a cast, not a Netsight power'], [/\bnetsight\b[^.,;]{0,30}\b(red|orange|green|purple)\b/i, 'Netsight is cyan, the Krew\'s colour']],
};

const NOUNS = /\b(krew|uplink|upl1nk|juggernaut|netsight|scrap|garage|undercity|foundry belt|ministry core|glass quarter|night bazaar|dao|dz33|spooky j|the state|krew-held|relink spike|riot captain|breaker|bandwidth|blackout)\b/gi;

export const words = (t) => (t.trim().match(/\S+/g) || []).length;

// Code score for one rule on one draft: { score 0-10 | null, reason, hits[] }.
export function autoCheck(rule, kind, text) {
  if (rule.check === 'judge') return null;
  if (rule.id === 'SG-09') {
    const n = words(text), max = KINDS[kind].max;
    if (n <= max) return { score: 10, reason: `${n} words, within the ${kind} cap of ${max}.`, hits: [] };
    const over = n - max, score = Math.max(0, 10 - Math.ceil(over / Math.max(1, max * 0.1)) * 2);
    return { score, reason: `${n} words; a ${kind} is at most ${max} (${over} over).`, hits: [`${n} words`] };
  }
  if (rule.id === 'SG-18') {
    const found = [...new Set((text.match(NOUNS) || []).map((s) => s.toLowerCase()))];
    const score = found.length >= 3 ? 10 : found.length === 2 ? 7 : found.length === 1 ? 4 : 0;
    return { score, reason: found.length ? `Game nouns found: ${found.join(', ')}.` : 'No Metr0niks nouns: this could be any cyberpunk game.', hits: found.length < 2 ? ['too few game nouns'] : [] };
  }
  const pats = [...(PATTERNS[rule.id] || [])];
  if (rule.id === 'SG-04' && !['comms', 'bark'].includes(kind)) pats.push([/upl1nk/i, 'Upl1nk is comms flavour only']);
  const hits = [];
  for (const [re, msg, kinds] of pats) {
    if (kinds && !kinds.includes(kind)) continue;
    const g = new RegExp(re.source, re.flags.includes('g') ? re.flags : re.flags + 'g');
    for (const m of text.matchAll(g)) hits.push(`"${m[0].trim()}": ${msg}`);
  }
  const score = Math.max(0, 10 - 4 * hits.length);
  return { score, reason: hits.length ? hits.join('; ') : 'No violations found by the code check.', hits };
}

export function autoReport(kind, text) {
  const out = {};
  for (const r of RULES) if (applies(r, kind)) { const a = autoCheck(r, kind, text); if (a) out[r.id] = a; }
  return out;
}

// Merge code and model scores into the final evaluation.
// judge: { 'SG-10': { score|null, reason, quote? }, ... }
export function merge(kind, auto, judge, { threshold = 90, floor = 7 } = {}) {
  const rules = [];
  for (const r of RULES) {
    if (!applies(r, kind)) continue;
    const a = auto[r.id], j = judge?.[r.id];
    let score, reason;
    if (r.check === 'auto') { score = a.score; reason = a.reason; }
    else if (r.check === 'judge') {
      if (!j || j.score === null || j.score === undefined) continue; // N/A
      score = clamp(j.score); reason = j.reason + (j.quote ? ` [quote: "${j.quote}"]` : '');
    } else {
      const js = j && j.score !== null && j.score !== undefined ? clamp(j.score) : null;
      score = js === null ? a.score : Math.min(a.score, js);
      reason = `Code: ${a.reason}` + (js === null ? '' : ` Model: ${j.reason}${j.quote ? ` [quote: "${j.quote}"]` : ''}`);
    }
    rules.push({ id: r.id, name: r.name, weight: r.weight, cite: r.cite, score, reason });
  }
  const wsum = rules.reduce((s, r) => s + r.weight, 0);
  const overall = Math.round((rules.reduce((s, r) => s + r.score * r.weight, 0) / wsum) * 10 * 10) / 10;
  const low = rules.filter((r) => r.score < floor);
  const pass = overall >= threshold && low.length === 0;
  const reason = pass
    ? `Overall ${overall} ≥ ${threshold} and every rule ≥ ${floor}.`
    : `Overall ${overall}${overall < threshold ? ` < ${threshold}` : ''}; ` + (low.length ? `below ${floor}: ${low.map((r) => `${r.id} (${r.score})`).join(', ')}.` : `no rule below ${floor}.`);
  return { overall, pass, reason, rules };
}

const clamp = (n) => Math.max(0, Math.min(10, Math.round(Number(n) * 10) / 10));
