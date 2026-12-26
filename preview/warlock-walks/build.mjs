// Builds the playable pages in this folder from the untouched originals in realms/original/gemini.
//   node preview/warlock-walks/build.mjs            all realms
//   node preview/warlock-walks/build.mjs sepia-gloaming-v2
// Every patch is an exact string that must appear exactly once in the original; if one doesn't,
// the build stops with an error rather than writing a page that half works.
// Without ?watch or ?warlock in the address, window.Walk is null and every patch falls back to
// the original's own code.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import realms from './patches.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const src = path.resolve(here, '../../realms/original/gemini');

function once(html, find, put, where) {
  const n = html.split(find).length - 1;
  if (n !== 1) throw new Error(`${where}: expected this text once, found it ${n} times:\n${find.slice(0, 240)}`);
  return html.replace(find, () => put);
}

const only = process.argv.slice(2);
for (const id of Object.keys(realms)) {
  if (only.length && !only.includes(id)) continue;
  const r = realms[id];
  let html = fs.readFileSync(path.join(src, r.from || id + '.html'), 'utf8').replace(/\r\n/g, '\n');
  for (const [find, put] of r.patches) html = once(html, find, put, id);

  // Page furniture only the original's own screens need is fetched only when they show.
  const extras = [];
  html = html.replace(/<script src="(https:\/\/cdn\.tailwindcss\.com[^"]*)"><\/script>\s*/, (m, u) => { extras.push(['script', u]); return ''; });
  html = html.replace(/<link rel="preconnect"[^>]*>\s*/g, '');
  html = html.replace(/<link href="(https:\/\/fonts\.googleapis\.com[^"]*)" rel="stylesheet">\s*/, (m, u) => { extras.push(['link', u]); return ''; });
  html = html.replace(/@import url\('(https:\/\/fonts\.googleapis\.com[^']*)'\);\s*/, (m, u) => { extras.push(['link', u]); return ''; });

  const three = /<script src="https:\/\/cdnjs\.cloudflare\.com\/ajax\/libs\/three\.js\/r128\/three\.min\.js"><\/script>/;
  const head = r.three || three;
  const tags = [
    '<script src="../shared/watch.js"></script>',
    extras.length ? `<script>if (!window.Watch) ${JSON.stringify(extras)}.forEach(function (x) { var e = document.createElement(x[0]); if (x[0] === 'link') { e.rel = 'stylesheet'; e.href = x[1]; } else e.src = x[1]; document.head.appendChild(e); });</script>` : '',
    '<script src="https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js"></script>',
    '<script src="vendor/GLTFLoader.js"></script>',
    '<script src="../shared/commuter.js"></script>',
    '<script src="walk.js"></script>',
    `<script src="${id}.js"></script>`,
  ].filter(Boolean).join('\n  ');
  if (!head.test(html)) throw new Error(`${id}: could not find where three.js is loaded`);
  html = html.replace(head, () => tags);
  html = html.replace(/<!DOCTYPE html>/i, (m) => `${m}\n<!-- Built by build.mjs from realms/original/gemini/${r.from || id + '.html'}. Edit that script or ${id}.js, not this page. -->`);
  fs.writeFileSync(path.join(here, id + '.html'), html);
  console.log('built', id + '.html', (html.length / 1024).toFixed(0) + ' KB');
}

// Work out how long each realm's walks last from its own route file, and write that into tour.js.
const ORDER = ['sepia-gloaming-v2', 'blackreach-sunken-mycelium', 'stillness-of-the-void-orbital', 'cathedral-of-the-pale-peak', 'cenote-of-the-bleeding-root'];
const anything = new Proxy(function () {}, { get: (t, k) => (k === Symbol.toPrimitive ? () => 0 : k === Symbol.iterator ? function* () {} : k === 'length' ? 0 : anything), apply: () => anything, set: () => true });
const tours = { long: [], wide: [], wander: [] };
for (const id of ORDER) {
  const Walk = { chapter: (o) => ({ title: o.title, secs: o.secs || o.shots.reduce((n, s) => n + s.secs, 0) }) };
  new Function('window', 'Walk', fs.readFileSync(path.join(here, id + '.js'), 'utf8'))({ Walk, Watch: anything }, Walk);
  const styles = Walk.route(Walk, anything);
  for (const k in tours) tours[k].push([id, styles[k].chapters.reduce((n, c) => n + c.secs, 0)]);
  console.log(id, Object.keys(tours).map((k) => k + ' ' + styles[k].chapters.map((c) => c.secs).join('+')).join('  '));
}
const at = path.join(here, 'tour.js'), t = fs.readFileSync(at, 'utf8');
const stops = Object.keys(tours).map((k) => `  TOURS.${k}.stops = ${JSON.stringify(tours[k]).replace(/"/g, "'").replace(/,/g, ', ')};`).join('\n');
const marked = /(\/\/ STOPS .*\n)[\s\S]*?(  \/\/ END STOPS)/;
if (!marked.test(t)) throw new Error('tour.js: could not find the list of stops');
fs.writeFileSync(at, t.replace(marked, (m, a, b) => a + stops + '\n' + b));
console.log('tour', Object.keys(tours).map((k) => k + ' ' + tours[k].reduce((n, s) => n + s[1], 0) + ' s').join(', '));
