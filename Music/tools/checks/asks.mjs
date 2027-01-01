// Every key in Prima that asks before it acts (Remove from the Library…, Remove this collection…, Remove this routine…, Dismiss…,
// Claude's key's Remove…, Problems' Clear…, the three of Settings › Your data, Convert PDF's Throw away…): what a finger presses at
// each point of the key's place once the question is open, and what two real taps in one place do. The owner's rule (31 December
// 2026): a control stays put under the finger, and a second tap in the same place must never do something else. Measured on
// 1 January 2027, in eight of the twelve places where these keys stood, the key that does it came where the finger already was,
// at one screen size or another.
//
// A key is ok when, once it's asked, the key that takes the question back is in its place (in nine tenths of it or more, with no
// other key anywhere in it), and two taps at its left, its middle and its right change nothing. It's BAD when the key that does
// it or any other key lies in its place, when the keys have moved from under the finger, or when two taps changed something.
// Each key is photographed as it is and asked, into <folder>/<look>-<size>/, to look over for a label that wraps, clips or pushes
// its row. Both looks at the tablet's three sizes with motion on: about twenty minutes. The preview's data is set up here
// (/seed/fresh and what this adds to it), so nothing else should be using that preview. See README.md.
// node Music/tools/checks/asks.mjs <folder for pictures> [scene,…]      LOOKS and SIZES choose fewer: LOOKS=porcelain SIZES=1557x973
import { fileURLToPath } from 'node:url';
import { open, sleep } from './drive.mjs';

const [out = 'artifacts/checks/asks', chosen = ''] = process.argv.slice(2);
const only = chosen.split(',').filter(Boolean);
const looks = (process.env.LOOKS ?? 'porcelain,porcelain-night').split(',');
const sizes = (process.env.SIZES ?? '1557x973,1280x800,800x1280').split(',').map(size => size.split('x').map(Number));
const upload = fileURLToPath(new URL('../../tests/Prima.Core.Tests/Fixtures/verovio-from-musicxml.mei', import.meta.url));
// One of Prima's own pieces: asked to remove it, its front says so beside the keys.
const own = 'library/pdmx-QmUq8P8pvoDes682mBCKFiSSdvmfdAXak31oEPnxVNBAqv';
const js = value => JSON.stringify(value);

// In the page: a key's name and box, and the keys under each point of a box (each pixel across it, at three heights).
const helpers = `window.__ask = {
  name: el => (el.getAttribute('aria-label') || el.textContent).replace(/\\s+/g, ' ').trim().slice(0, 60),
  box: el => { const r = el.getBoundingClientRect(); const n = v => Math.round(v * 10) / 10; return { x: n(r.left), y: n(r.top), r: n(r.right), b: n(r.bottom), h: n(r.height) }; },
  shown: el => { const r = el.getBoundingClientRect(); const s = getComputedStyle(el); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none'; },
  keys: name => [...document.querySelectorAll('button, a[href]')].filter(e => __ask.shown(e) && __ask.name(e) === name),
  nearest: (name, box) => __ask.keys(name).map(e => ({ e, d: Math.abs(e.getBoundingClientRect().top - box.y) * 4 + Math.abs(e.getBoundingClientRect().left - box.x) })).sort((a, b) => a.d - b.d)[0]?.e ?? null,
  under: box => {
    const found = new Map(); let points = 0, none = 0;
    for (let x = Math.ceil(box.x) + 0.5; x < box.r; x += 1) {
      for (const part of [0.2, 0.5, 0.8]) {
        points++;
        const el = document.elementFromPoint(x, box.y + box.h * part)?.closest('button, a[href], input, select, textarea, summary, [role=button], [role=tab], [role=menuitem], [role=radio], label');
        if (!el) { none++; continue; }
        let e = found.get(el);
        if (!e) found.set(el, e = { name: __ask.name(el), off: !!el.disabled, from: x, to: x, points: 0 });
        e.from = Math.min(e.from, x); e.to = Math.max(e.to, x); e.points++;
      }
    }
    return { nothing: none / points, keys: [...found.values()].map(e => ({ ...e, from: Math.floor(e.from), to: Math.ceil(e.to), share: e.points / points })) };
  },
};`;

const page = await open({ width: 1557, height: 973 });
await page.send('Page.addScriptToEvaluateOnNewDocument', { source: helpers });
// Motion on (a headless Chrome asks for less unless told otherwise), and the tab in front: a hidden one draws no animated panel.
await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'no-preference' }] });
await page.send('Page.bringToFront');
// A tab that's used again repeats what it logged before (a preview stopped under it, say): that isn't this run's to report.
page.logs.length = 0;
const byText = (text, within = null) => `[...(${within ? `document.querySelector(${js(within)})` : 'document'}?.querySelectorAll('button, a') ?? [])].find(b => __ask.shown(b) && __ask.name(b) === ${js(text)})`;
const count = selector => `document.querySelectorAll(${js(selector)}).length`;

// The data: a fresh Library with nothing being practised, the Routines screen's scenario, a collection with nothing in it, an
// uploaded piece, Claude's key, a backup held, no piano; and a reading waiting on a PDF, put back before each look at it.
await page.get('seed/fresh');
await page.go('library'); await sleep(6000);
for (const route of ['seed/routines', 'keys/disconnect', 'claude/key', 'copies/none', 'copies/held']) await page.get(route);
await page.go('library?by=all'); await sleep(2500);
for (let i = 0; i < 2; i++) { await page.tapSel('.lb-star[aria-pressed=false]'); await sleep(700); }
await page.go('repertoire'); await sleep(1500);
await page.tap('New collection'); await sleep(500);
await page.evaluate(`document.querySelector('.rep-name input').focus()`);
await page.send('Input.insertText', { text: 'Recital' }); await sleep(400);
await page.tap('Add'); await sleep(900);
await page.get('files/next?path=' + encodeURIComponent(upload));
await page.go('library'); await sleep(1800);
await page.tap('Import files'); await sleep(6000);
const first = async (list, link) => { await page.go(list); await sleep(2500); return await page.evaluate(`document.querySelector(${js(link)})?.getAttribute('href') ?? null`); };
const pdf = await first('library?by=pdf', 'a.mov-name[href^="library/"]');
const uploaded = await first('library?by=mine', 'a.up-title[href^="library/"]');
const routine = await first('routines?whose=yours', '[data-routine] a[href^="routines/"]');
if (!pdf || !uploaded || !routine) throw new Error(`the data isn't all there: a PDF ${pdf}, an uploaded piece ${uploaded}, a routine of yours ${routine}`);
const reading = async () => { const put = await page.get('seed/reading/' + encodeURIComponent(decodeURIComponent(pdf.replace('library/', '')))); if (!put.startsWith('a reading')) throw new Error(put); };

const front = piece => async () => {
  await page.go(piece); await sleep(3000);
  if (await page.has('.pause-keys')) { await page.tap('Finish practice'); await sleep(2500); await page.go(piece); await sleep(3000); }
  if (!await page.has('.piece-front-bar')) throw new Error("not the piece's front");
};
const settings = tab => async () => { await page.go(`settings?tab=${tab}`); await sleep(1500); };
const here = `location.pathname + '|' + `;

// Each key: how to get to it, the key, the key that takes the question back and the key that does it by what they say, and what
// must be the same after two taps in one place (an expression). The last, Restore this backup…, opens a panel and stays where it
// is: it's here to see that it still does.
const scenes = [
  { name: 'library-details', to: async () => { await page.go('library?by=mine'); await sleep(2200); await page.tapSel('.lb-more'); await sleep(900); },
    key: byText('Remove from the Library…', '.lb-sheet'), back: 'Cancel', does: 'Remove', still: `!!document.querySelector('.lb-sheet') + '|' + ${count('.lb-more')}` },
  { name: 'piece-front', to: front(own),
    key: byText('Remove from the Library…', '.piece-about'), back: 'Cancel', does: 'Remove', still: here + `!!document.querySelector('.piece-about')` },
  { name: 'piece-front-uploaded', to: front(uploaded),
    key: byText('Remove from the Library…', '.piece-about'), back: 'Cancel', does: 'Remove', still: here + `!!document.querySelector('.piece-about')` },
  { name: 'piece-about-pdf', to: async () => { await page.go(pdf); await sleep(3500); await page.tapSel('[data-action=about]'); await sleep(900); },
    key: byText('Remove from the Library…', '.piece-about-panel'), back: 'Cancel', does: 'Remove', still: here + `!!document.querySelector('.piece-about-panel')` },
  { name: 'repertoire-collection', to: async () => { await page.go('repertoire'); await sleep(1800); await page.evaluate(`[...document.querySelectorAll('.settings-tab')].find(t => t.textContent.startsWith('Recital')).click()`); await sleep(800); },
    key: byText('Remove this collection…'), back: 'Cancel', does: 'Remove the collection', still: `[...document.querySelectorAll('.settings-tab')].map(t => t.textContent).join('|')` },
  { name: 'routine', to: async () => { await page.go(routine); await sleep(2200); await page.tapSel('[data-action=routine-edit]'); await sleep(800); },
    key: `document.querySelector('[data-action=routine-remove]')`, back: 'Cancel', does: 'Remove', still: here + `!!document.querySelector('.rep-name')` },
  { name: 'routine-request', to: async () => { await page.go('routines'); await sleep(2200); },
    key: `document.querySelector('[data-action=routine-dismiss]')`, back: 'Cancel', does: 'Dismiss it', still: count('.routine-request') },
  { name: 'claude-key', to: settings('claude'),
    key: byText('Remove…'), back: 'Cancel', does: 'Remove key', still: `document.querySelector('.key-figure')?.className + '|' + document.querySelector('.key-figure')?.textContent.trim()` },
  { name: 'data-clear-progress', to: settings('app'),
    key: `document.querySelector('[data-setting-reset="Start over"]')`, back: 'Cancel', does: 'Clear practice progress', still: count('.copies-held') },
  { name: 'data-remove-library', to: settings('app'),
    key: `document.querySelector('[data-setting-reset="Remove library"]')`, back: 'Cancel', does: 'Remove all pieces', still: count('.copies-held') },
  { name: 'data-reset-settings', to: settings('app'),
    key: `document.querySelector('[data-setting-reset="Reset settings"]')`, back: 'Cancel', does: 'Reset settings', still: count('.copies-held') + ` + '|' + document.documentElement.dataset.theme` },
  { name: 'problems-clear', to: settings('app'),
    key: byText('Clear…'), back: 'Cancel', does: 'Clear', still: count('.problem') },
  { name: 'convert-throw-away', to: async () => { await reading(); await page.go(pdf); await sleep(3500); await page.tapSel('[data-action=convert-pdf]'); await page.until(`${byText('Throw away…')} != null`, 30000, 300); await sleep(1200); },
    key: byText('Throw away…'), back: 'Keep reviewing', does: 'Throw it away', still: here + `!!document.querySelector('.pdfread-bar') + '|' + !!document.querySelector('.pdfread-review')` },
  { name: 'backup-held-restore', to: settings('app'),
    key: `document.querySelector('[data-action=restore-held]')`, back: 'Cancel restore', does: 'Restore this backup', still: count('.copies-held') },
];

// A reading of the page once it's the same twice running (a panel still opening, or a page still scrolling, moves things).
const settled = async read => {
  let last = null;
  for (let i = 0; i < 30; i++) {
    const now = JSON.stringify(await page.evaluate(read));
    if (now === last) break;
    last = now; await sleep(220);
  }
  return JSON.parse(last);
};
// The key before it's asked: there to be pressed. Its box once the screen is opened afresh, with the key in view and still.
const resting = scene => page.evaluate(`(() => { const el = ${scene.key}; return !!el && !el.disabled && __ask.shown(el); })()`);
const fromRest = async scene => {
  await scene.to();
  if (!await page.evaluate(`(() => { const el = ${scene.key}; if (!el || el.disabled) return false; el.scrollIntoView({ block: 'center', behavior: 'instant' }); return true; })()`)) throw new Error("the asking key isn't on the screen");
  return await settled(`__ask.box(${scene.key})`);
};

let bad = 0, checked = 0;
for (const look of looks) {
  await page.size(1280, 800);
  await page.go('settings?tab=look'); await sleep(900);
  await page.tapSel(`.look-option[data-theme=${look}]`); await sleep(700);
  for (const [width, height] of sizes) {
    await page.size(width, height);
    for (const scene of scenes) {
      if (only.length && !only.some(name => scene.name.startsWith(name))) continue;
      const where = `${look.padEnd(15)} ${`${width}x${height}`.padEnd(9)} ${scene.name.padEnd(21)}`;
      const shot = (n, box) => page.shot(`${out}/${look}-${width}x${height}/${scene.name}-${n}.png`, box ? { x: 0, y: Math.max(0, Math.round(box.y - 90)), width, height: Math.min(height, 230) } : null);
      const wrong = [];
      checked++;
      try {
        let box = await fromRest(scene);
        const asks = await page.evaluate(`__ask.name(${scene.key})`);
        const before = await page.evaluate(scene.still);
        await shot(1, box);

        // Asked: the keys under each point of where the key was.
        await page.evaluate(`(${scene.key}).click()`);
        await sleep(350);
        const under = await settled(`__ask.under(${js(box)})`);
        await shot(2, box);
        const kind = k => k.off ? 'off' : k.name === scene.does ? 'does' : k.name === scene.back ? 'back' : k.name === asks ? 'same' : 'other';
        const says = [...under.keys].sort((a, b) => a.from - b.from).map(k => `“${k.name}” ${k.from}–${k.to} (${Math.round(k.share * 100)}%)${kind(k) === 'off' ? ', off' : ''}`)
          .concat(under.nothing >= 0.005 ? [`nothing ${Math.round(under.nothing * 100)}%`] : []).join(', ');
        for (const k of under.keys.filter(k => kind(k) === 'does')) wrong.push(`“${k.name}”, the key that does it, is in its place at ${k.from}–${k.to}`);
        for (const k of under.keys.filter(k => kind(k) === 'other')) wrong.push(`another key, “${k.name}”, is in its place at ${k.from}–${k.to}`);
        const stayed = under.keys.filter(k => ['back', 'same'].includes(kind(k))).reduce((sum, k) => sum + k.share, 0);
        if (stayed < 0.9) wrong.push(`the keys moved from under the finger: “${scene.back}” is in ${Math.round(stayed * 100)}% of its place`);

        // Two real taps in one place, at the key's left, middle and right, each from the key as it is before it's asked (the
        // question taken back, or the screen opened afresh): nothing may have changed, whatever is open after them.
        for (const at of ['left', 'middle', 'right']) {
          if (!await resting(scene)) { await page.evaluate(`__ask.nearest(${js(scene.back)}, ${js(box)})?.click()`); await sleep(500); }
          box = await resting(scene) ? await settled(`__ask.box(${scene.key})`) : await fromRest(scene);
          const x = at === 'left' ? box.x + 7 : at === 'right' ? box.r - 7 : (box.x + box.r) / 2, y = box.y + box.h / 2;
          for (let tap = 0; tap < 2; tap++) {
            for (const type of ['mousePressed', 'mouseReleased']) await page.send('Input.dispatchMouseEvent', { type, x, y, button: 'left', clickCount: 1 });
            await sleep(260);
          }
          await sleep(900);
          const after = await page.evaluate(scene.still);
          if (JSON.stringify(after) !== JSON.stringify(before)) { wrong.push(`two taps at its ${at} changed something: ${js(before)} became ${js(after)}`); await shot(`two-taps-${at}`); break; }
        }
        console.log(`${wrong.length ? 'BAD' : 'ok '}  ${where} “${asks}” ${Math.floor(box.x)}–${Math.ceil(box.r)} × ${Math.floor(box.y)}–${Math.ceil(box.b)}, asked: ${says || 'nothing'}${wrong.map(w => `\n       ${w}`).join('')}`);
      } catch (e) {
        wrong.push(e.message.slice(0, 300));
        try { await shot('failed'); } catch { }
        console.log(`BAD  ${where} ${wrong[0]}`);
      }
      bad += wrong.length ? 1 : 0;
    }
  }
}
console.log(bad ? `${bad} of ${checked} BAD` : `all ${checked} ok: a second tap in the same place takes the question back`);
const logs = [...new Set(page.logs)].filter(l => !/No header found|Justification is highly compressed|System full width|justifiable width/.test(l));
if (logs.length) console.log(logs.join('\n'));
page.close();
process.exit(bad ? 1 : 0);
