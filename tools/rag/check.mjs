// npm run lore:check: the lore bible lint. Errors fail (exit 1); warnings are for the narrative agent.
import { checkLore } from './lib.mjs';
const { errors, warnings, count, lines } = checkLore();
for (const w of warnings) console.log(`warn  ${w}`);
for (const e of errors) console.log(`ERROR ${e}`);
console.log(`lore check: ${count} entries, ${lines} content lines, ${errors.length} errors, ${warnings.length} warnings`);
process.exit(errors.length ? 1 : 0);
