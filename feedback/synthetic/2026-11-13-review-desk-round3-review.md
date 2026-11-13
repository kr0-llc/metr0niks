# Review Desk round 3 review (tools/review/page.html, review/README.md)

Verdict: no blockers. No leftover `#trayb`, no `innerHTML`, no infinite loop in md(). Four small bugs.

1. page.html 776 (copyText): the execCommand fallback does not check the return value. `document.execCommand('copy')` returns false in a sandboxed iframe instead of throwing, so the button says "Copied" when nothing was copied. Fix: `if (document.execCommand('copy')) ... else 'Select and copy'`.
2. page.html:601 (earlier submissions): `s.next.map(x => x.id + ': ' + x.next)` assumes objects. A null element throws, and a string element prints "undefined: undefined". The try/catch now turns that into a whole-page error banner. Fix: `s.next.map(x => typeof x === 'string' ? x : x && x.id ? ...: '').filter(Boolean)`.
3. page.html:637: status text still says "see Submit marks". Change to "see Staged marks".
4. splitTags (~line 770), edge cases (display only, nothing breaks):
   - Needs a `\n` before `Tags:`, so an answer that is only a Tags line is not stripped.
   - A trailing period, `**` closing, or `_` in a tag leaves the line in the text. For example `Tags: #a #b.` and `**Tags: #a**` both fail.
   - A `- Tags:` bullet is not matched.
   - While streaming, a bare `Tags:` with no hashtag yet shows for a moment.
   - Tags in mid-text are never stripped (anchored on `$`), which is correct.
   Fix: allow `[.\s*]*` after the tags and an optional `[-*] ` or `>` prefix.

Checked, fine:
- Old `#submit` hash and old `rd-view` value 'submit': findView returns undefined, so the page falls back to home. No blank page, but the bookmark lands on Home and not Staged marks. Optional: map 'submit' to 'staged'.
- md() on BOARD.md: every branch consumes at least one line and the paragraph stop-conditions match the branch tests. `#tag` without a space stays a paragraph. An unclosed fence swallows the rest of the section (acceptable).
- XSS: all DOM goes through el() and createTextNode. Non-http link targets are prefixed with GH, so `javascript:` cannot be used. Pills use rel noopener.
- Search: the hashtag match is now exact on tags (it was a prefix) plus a title or id substring. `#` alone is guarded. The text-search path is unchanged. The search view with an empty query renders tagCloud and with text renders results.
- Sample options match sample.d.ts: `model` falls back to `modelTier` without error. `modelApplied` is a string, and the unused `model` field is harmless.
- Clicking a hashtag pill during an in-flight answer is fine, because go() changes the view before render().
