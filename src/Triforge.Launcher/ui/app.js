// The launcher's page. Every button asks the program (bridge: {id, do, args} -> {id, ok, data, error}); the program
// does the work and answers, often with the whole state again; the page draws what it is told.
'use strict';

// ------------------------------------------------------------------ the bridge to the program
const Bridge = (() => {
  let next = 1;
  const waiting = new Map();
  const listeners = [];
  const ext = window.external && typeof window.external.sendMessage === 'function' ? window.external : null;
  function receive(text) {
    let m;
    try { m = JSON.parse(text); } catch (e) { return; }
    if (m.event) { listeners.forEach(f => f(m.event, m.data)); return; }
    const w = waiting.get(m.id);
    if (!w) return;
    waiting.delete(m.id);
    m.ok ? w.resolve(m.data) : w.reject(new Error(m.error || 'Something went wrong.'));
  }
  if (ext) ext.receiveMessage(receive);
  // the tests' pages, outside the program: the state given by mock.js, the requests only noted
  const mock = !ext && window.TF_MOCK_STATE ? JSON.parse(JSON.stringify(window.TF_MOCK_STATE)) : null;
  return {
    call(what, args) {
      if (!ext) {
        if (window.TF_MOCK_CALLS) window.TF_MOCK_CALLS.push([what, args]);
        if (what === 'options.read' || what === 'options.write') return Promise.resolve(window.TF_MOCK_OPTIONS ? JSON.parse(JSON.stringify(window.TF_MOCK_OPTIONS)) : null);
        const M = window.TF_MOCK || {};
        const copy = v => v == null ? null : JSON.parse(JSON.stringify(v));
        if (M.answers && what in M.answers) return Promise.resolve(copy(M.answers[what]));   // (a test's own answers)
        if (what === 'mods.list') return Promise.resolve(copy(M.mods) || []);
        if (what === 'catalog.list') return Promise.resolve(copy(M.catalog) || { known: false, offline: true, mods: [] });
        if (what === 'mod.details') return M.details && M.details[args.id] ? Promise.resolve(copy(M.details[args.id])) : Promise.reject(new Error('This mod is no longer there.'));
        if (what === 'news') return Promise.resolve(copy(M.news) || { items: [], update: null });
        if (what === 'language') return Promise.resolve(copy(M.language));
        if (what === 'catalog.picture') return Promise.resolve((M.pictures || {})[`${args.id}|${args.kind}|${args.index}`] || null);
        if (what === 'achievements') return Promise.resolve(copy(M.achievements));
        if (what === 'ready' || what === 'state' || what === 'select') {
          if (what === 'select' && mock) mock.selected = args.profile;
          return Promise.resolve(mock);
        }
        return Promise.resolve(null);
      }
      const id = next++;
      return new Promise((resolve, reject) => {
        waiting.set(id, { resolve, reject });
        ext.sendMessage(JSON.stringify({ id, do: what, args: args || {} }));
      });
    },
    on(f) { listeners.push(f); },
  };
})();

// ------------------------------------------------------------------ icons
const I = {
  home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 11.5 12 4l9 7.5M5.5 9.5V20h13V9.5"/></svg>',
  profiles: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><rect x="3" y="4" width="8" height="7" rx="1.5"/><rect x="13" y="4" width="8" height="7" rx="1.5"/><rect x="3" y="13" width="8" height="7" rx="1.5"/><path d="M17 14v5m-2.5-2.5h5"/></svg>',
  mods: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M12 3 3 7.5l9 4.5 9-4.5L12 3ZM3 12l9 4.5 9-4.5M3 16.5 12 21l9-4.5"/></svg>',
  browse: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="11" cy="11" r="6.5"/><path d="m16 16 5 5"/></svg>',
  ach: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M12 3 3.5 18h17L12 3Zm0 0v15M7.8 10.5h8.4"/></svg>',
  data: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M6 3h12v18H6zM9 3v5h6V3M9 13h6M9 16.5h6"/></svg>',
  saves: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M5 4h11l3 3v13H5V4Zm3 0v5h7V4M8 20v-6h8v6"/></svg>',
  settings: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><path d="M4 7h10M18 7h2M4 17h4M12 17h8"/><circle cx="16" cy="7" r="2"/><circle cx="10" cy="17" r="2"/></svg>',
  folder: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 6h6l2 2.5h10V19H3V6Z"/></svg>',
  play: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M7 4.5v15l13-7.5-13-7.5Z"/></svg>',
  tools: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M4 20l4-1 11-11-3-3L5 16l-1 4Z"/><path d="m14 7 3 3"/></svg>',
  map: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3V6Z"/><path d="M9 3v15M15 6v15"/></svg>',
  doors: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M6 21V4h12v17M3 21h18"/><circle cx="14.5" cy="12.5" r="1"/></svg>',
  people: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="8" r="4"/><path d="M4.5 21c1-4 4-6 7.5-6s6.5 2 7.5 6"/></svg>',
  rooms: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><rect x="3" y="3" width="18" height="18" rx="2"/><path d="M3 10h18M10 21V10"/></svg>',
  texts: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M4 5h16v11H9l-5 4V5Z"/></svg>',
  music: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M9 18V5l11-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/></svg>',
  down: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m6 9 6 6 6-6"/></svg>',
  back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 12H5m6-6.5L4.5 12l6.5 6.5"/></svg>',
  power: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><path d="M12 3v8M6.3 6.8a8 8 0 1 0 11.4 0"/></svg>',
  log: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M14 3H6v18h12V7l-4-4ZM9 12h6M9 16h6"/></svg>',
  trash: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M4 7h16M10 7V4h4v3m-8 0 1 13h10l1-13"/></svg>',
  pen: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M4 20h4L19 9l-4-4L4 16v4ZM14 6l4 4"/></svg>',
  up: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M12 19V5m-6 6 6-6 6 6"/></svg>',
  eye: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M2.5 12S6 5 12 5s9.5 7 9.5 7-3.5 7-9.5 7-9.5-7-9.5-7Z"/><circle cx="12" cy="12" r="3"/></svg>',
  file: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M14 3H6v18h12V7l-4-4Zm0 0v4h4M12 11v6m-3-3 3 3 3-3"/></svg>',
  heart: '<svg viewBox="0 0 9 9"><path d="M4.5 8.2 0.9 4.6A2.2 2.2 0 0 1 4.5 1.8 2.2 2.2 0 0 1 8.1 4.6Z" fill="currentColor"/></svg>',
  min: '<svg viewBox="0 0 12 12"><path d="M1 6h10" stroke="currentColor" stroke-width="1.2"/></svg>',
  max: '<svg viewBox="0 0 12 12"><rect x="1.5" y="1.5" width="9" height="9" fill="none" stroke="currentColor" stroke-width="1.2"/></svg>',
  close: '<svg viewBox="0 0 12 12"><path d="M1.5 1.5l9 9m0-9-9 9" stroke="currentColor" stroke-width="1.2"/></svg>',
};

// ------------------------------------------------------------------ helpers
// esc: what a player or a mod wrote (never taken for one of our sentences); txt: a sentence of ours, with a name or a number in it
const txt = t => String(t ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const esc = t => { if (typeof t === 'string') Lang.theirs(t); return txt(t); };

// The player's language. The page is written in English; what it shows is put in their language as it appears: each text and each
// button's name looked up by its English (Languages\<code>.po, gathered by tools/texts.py), those with something put in them ("{0} mods")
// by their shape. What is not translated stays in English. T: a text put in another one, translated at once.
const Lang = (() => {
  const NAMES = ['aria-label', 'title', 'placeholder', 'data-tip'];
  const others = new Set(), done = new WeakMap(), found = new Map();
  let words = new Map(), shapes = [], watch = null;
  const plain = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  function speak(l) {
    words = new Map(l ? l.words : []);
    found.clear();
    shapes = [];
    for (const [en, to] of words) {
      const parts = en.split(/\{\d+\}/);
      if (parts.length === 1) continue;
      const letters = (parts.join('').match(/\p{L}/gu) || []).length;
      // (with almost nothing but its holes, "{0} of {1}", only numbers are taken for them)
      const hole = parts.length > 2 && letters < 4 ? '([\\d.,\\s]+)' : '(.*?)';
      shapes.push({ letters, to, part: parts.reduce((a, b) => b.length > a.length ? b : a), holes: en.match(/\{\d+\}/g), rx: new RegExp('^' + parts.map(plain).join(hole) + '$') });
    }
    shapes.sort((a, b) => b.letters - a.letters);
    document.documentElement.lang = l ? l.code : 'en';
    if (words.size && !watch) {
      watch = new MutationObserver(list => {
        for (const m of list)
          if (m.type === 'childList') m.addedNodes.forEach(all); else if (m.type === 'attributes') names(m.target); else text(m.target);
      });
      watch.observe(document.body, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: NAMES });
    } else if (!words.size && watch) { watch.disconnect(); watch = null; }
  }
  function of(t) {
    if (!words.size) return t;
    let r = found.get(t);
    if (r === undefined) { if (found.size > 20000) found.clear(); found.set(t, r = look(t)); }
    return r;
  }
  function look(t) {
    const k = t.replace(/\s+/g, ' ').trim(), kept = to => to ? t.match(/^\s*/)[0] + to + t.match(/\s*$/)[0] : t;
    if (!/\p{L}{2}/u.test(k)) return t;
    if (words.has(k)) return kept(words.get(k));
    if (others.has(k)) return t;
    for (const cut of [/(\s*\n\s*)/, /( · )/])
      if (cut.test(t.trim())) return t.split(cut).map((p, i) => i % 2 ? p : of(p)).join('');
    for (const s of shapes) {
      const m = k.includes(s.part) && s.rx.exec(k);
      if (m) return kept(s.to && s.to.replace(/\{\d+\}/g, h => of(m[s.holes.indexOf(h) + 1])));
    }
    return t;
  }
  function text(n) {
    const p = n.parentNode;
    if (!p || p.nodeName === 'TEXTAREA' || p.nodeName === 'STYLE' || done.get(n) === n.nodeValue) return;
    const t = of(n.nodeValue);
    if (t !== n.nodeValue) n.nodeValue = t;
    done.set(n, t);
  }
  function names(e) {
    for (const a of NAMES) {
      const v = e.getAttribute(a), was = done.get(e);
      if (!v || (was && was[a] === v)) continue;
      const t = of(v);
      if (t !== v) e.setAttribute(a, t);
      done.set(e, { ...was, [a]: t });
    }
  }
  function all(root) {
    if (root.nodeType === 3) { text(root); return; }
    if (root.nodeType !== 1) return;
    names(root);
    const w = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
    while (w.nextNode()) if (w.currentNode.nodeType === 3) text(w.currentNode); else names(w.currentNode);
  }
  return { speak, of, theirs: t => { if (words.size && t.length > 1) others.add(t.replace(/\s+/g, ' ').trim()); } };
})();
const T = t => Lang.of(t);
const count = n => Number(n).toLocaleString(document.documentElement.lang);
const plural = (n, one, more = one + 's') => T(`${count(n)} ${n === 1 ? one : more}`);
const time = frames => { const min = Math.floor(Math.max(0, frames) / 3600); return min < 60 ? `${min} min` : `${Math.floor(min / 60)} h ${String(min % 60).padStart(2, '0')}`; };
const size = b => T(b < 1048576 ? `${Math.max(1, Math.round(b / 1024))} KB` : `${(b / 1048576).toFixed(1)} MB`);
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
// "16 Dec", "16 Dec 2026"; the year first and the day last where it is said so
const dayMonth = (t, year) => {
  const month = T(MONTHS[t.getMonth()]), day = t.getDate();
  return /^(zh|ja)\b/i.test(document.documentElement.lang) ? `${year ? year + '年' : ''}${month}${day}日` : `${day} ${month}${year ? ' ' + year : ''}`;
};
function when(iso) {
  const t = new Date(iso), now = new Date();
  const hm = `${String(t.getHours()).padStart(2, '0')}:${String(t.getMinutes()).padStart(2, '0')}`;
  const day = d => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
  const diff = (day(now) - day(t)) / 86400000;
  return diff === 0 ? T(`today ${hm}`) : diff === 1 ? T(`yesterday ${hm}`) : `${dayMonth(t)} ${hm}`;
}
// a profile's colors, always the same for its id
const BANDS = [['#4A2340', '#7A3A5E'], ['#5A2E36', '#8A4A4E'], ['#3A2A44', '#6A4A6A'], ['#2F3A30', '#55664A'], ['#4A3320', '#7A5A2A']];
function band(p) {
  let h = 0;
  for (const c of p.id) h = (h * 31 + c.charCodeAt(0)) | 0;
  const [a, b] = BANDS[Math.abs(h) % BANDS.length];
  return `background: linear-gradient(135deg, ${a}, ${b})`;
}
const onMods = p => p.mods.filter(m => !m.off);
const icons = (mods, most) => `<div class="row-ic">${mods.filter(m => m.icon).slice(0, most).map(m => `<img class="px" src="${esc(m.icon)}" alt="">`).join('')}</div>`;
const filesOf = p => p.files.filter(f => f);
// the game file played last (the first one when none was)
const lastFile = p => filesOf(p).reduce((a, f) => !a || new Date(f.lastPlayed || 0) > new Date(a.lastPlayed || 0) ? f : a, null);
// when the profile was last played: the end of its last game when a game file says it, else when it was started
const playedAt = p => [p.lastPlayed, lastFile(p)?.lastPlayed].filter(Boolean).sort((a, b) => new Date(b) - new Date(a))[0];
const fileName = f => f.name || `File ${f.slot}`;
// versions compared as the program does: by their numbers ("1.2" is "1.2.0")
function cmpVersion(a, b) {
  const pa = String(a || '').split('.').map(n => parseInt(n, 10) || 0), pb = String(b || '').split('.').map(n => parseInt(n, 10) || 0);
  for (let i = 0; i < 3; i++) if ((pa[i] || 0) !== (pb[i] || 0)) return (pa[i] || 0) - (pb[i] || 0);
  return 0;
}
// a mod this Triforge does not load, and what it takes (`wants`: a newer Triforge, or its author's update)
const wantsText = m => m.wants === 'author' ? 'Needs an update from its author' : 'Needs a newer Triforge';
const notFor = m => `<span class="chip warn">${wantsText(m)}</span>`;
const willNotLoad = (m, name) => m.wants === 'author' ? T(`${name} will not load: it needs an update from its author.`) : T(`${name} will not load: it needs a newer Triforge.`);
// (a profile's: Play says what can be done)
const badMods = bad => !bad.length ? '' : `<div class="notice warn" role="status">${esc(bad.length === 1 ? willNotLoad(bad[0], bad[0].name) : T(`${bad.length} mods will not load with this version of Triforge.`))} ${bad.length === 1 ? 'Press Play to choose what to do, or turn it off.' : 'Press Play to choose what to do, or turn them off.'}</div>`;
// (a mod's own page; `newer`: a version of it that loads is offered there)
const badMod = (m, newer) => m.loads !== false ? '' : `<div class="notice warn" role="status">${esc(newer ? T(`${m.name} ${m.version || ''} will not load with this version of Triforge.`) : willNotLoad(m, `${m.name} ${m.version || ''}`.trim()))}</div>`;
// a mod made for the original game, in a profile that plays a hack: the game keeps it off
const offWith = m => m.offWith ? `<span class="chip">${T(`Off with ${esc(m.offWith)}: this mod is made for the original game.`)}</span>` : '';
const ORIGINS = { catalogue: 'From the catalogue', included: 'Comes with Triforge', hand: 'Added by you' };

// ------------------------------------------------------------------ the profiles' clips (the player's own game)
// A <canvas class="clip" data-p="profile" data-s="scene"> plays that clip over and over, filling its box.
const SCENES = { title: 'The title screen', water: 'Water', lights: 'A lit room', outdoors: 'Outdoors', darkworld: 'The Dark World', map: 'The map' };
const CLIPS = new Map();
function clipOf(profile, scene) {
  const key = profile + '|' + scene;
  if (!CLIPS.has(key))
    CLIPS.set(key, Bridge.call('clip', { profile, scene }).then(async c => {
      if (!c || !c.frames) return null;
      const imgs = c.frames.map(src => { const i = new Image(); i.src = src; return i; });
      await Promise.all(imgs.map(i => i.decode().catch(() => {})));
      return { fps: c.fps || 20, imgs };
    }).catch(() => null));
  return CLIPS.get(key);
}
const playing = new Set();
function mountClips(root = document) {
  const waits = [];
  root.querySelectorAll('canvas.clip').forEach(cv => {
    if (cv.dataset.mounted) return;
    cv.dataset.mounted = '1';
    waits.push(clipOf(cv.dataset.p, cv.dataset.s).then(clip => { if (clip) { cv.clipData = clip; cv.t0 = performance.now(); playing.add(cv); cv.classList.add('on'); } }));
  });
  return Promise.all(waits);
}
(function loop(now) {
  for (const cv of playing) {
    if (!cv.isConnected) { playing.delete(cv); continue; }
    const { fps, imgs } = cv.clipData, n = imgs.length;
    if (!n) continue;
    const calm = document.body.classList.contains('calm');
    const i = calm ? 0 : Math.max(0, Math.floor((now - cv.t0) / 1000 * fps)) % n;   // to its end, then from its start again
    if (cv.last === i && cv.width) continue;
    cv.last = i;
    const w = cv.clientWidth, h = cv.clientHeight, dpr = window.devicePixelRatio || 1;
    if (cv.width !== Math.round(w * dpr) || cv.height !== Math.round(h * dpr)) { cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr); }
    const img = imgs[i], ctx = cv.getContext('2d');
    const k = Math.max(cv.width / img.naturalWidth, cv.height / img.naturalHeight);
    const dw = img.naturalWidth * k, dh = img.naturalHeight * k;
    ctx.imageSmoothingEnabled = true;
    ctx.drawImage(img, (cv.width - dw) / 2, (cv.height - dh) / 2, dw, dh);
  }
  requestAnimationFrame(loop);
})(performance.now());
const coverStill = p => (p.moments.find(m => m.scene === p.cover) || {}).still;
const clipCanvas = (p, cls = '') => p.cover ? `<canvas class="clip ${cls}" data-p="${esc(p.id)}" data-s="${esc(p.cover)}"></canvas>` : '';

// ------------------------------------------------------------------ dialogs and toasts
// A dialog over the page: named for screen readers, the Tab key stays inside it, and the control that opened it gets
// the focus back when it closes (found again by what it is: the page is drawn again meanwhile).
let dlgCount = 0;
function modal(bg) {
  const dlg = bg.querySelector('.dlg, .onb-card') || bg;
  const title = dlg.querySelector('h1, h2');
  dlg.setAttribute('role', 'dialog');
  dlg.setAttribute('aria-modal', 'true');
  if (title) { title.id = title.id || `dlgt${++dlgCount}`; dlg.setAttribute('aria-labelledby', title.id); }
  const opener = focusKey(document.activeElement);
  const trap = e => {
    if (e.key !== 'Tab') return;
    const list = [...bg.querySelectorAll('button, input, select, textarea, [tabindex]')].filter(x => !x.disabled && x.tabIndex >= 0 && x.offsetParent !== null);
    if (!list.length) { e.preventDefault(); return; }
    const first = list[0], last = list[list.length - 1];
    if (!bg.contains(document.activeElement)) { e.preventDefault(); first.focus(); }
    else if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
    else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
  };
  document.addEventListener('keydown', trap, true);
  // a dialog that gave the focus to none of its controls takes it itself: the keyboard starts inside it
  setTimeout(() => { if (bg.isConnected && !bg.contains(document.activeElement)) { dlg.tabIndex = -1; dlg.focus(); } });
  return () => { document.removeEventListener('keydown', trap, true); setTimeout(() => { if (!document.querySelector('.dlg-bg')) refocus(opener); }); };
}
// what a control is, to find it again after the page is drawn again: its id, or its tag and its data- attributes
function focusKey(el) {
  if (!el || el === document.body || !el.getAttribute) return null;
  if (el.id) return '#' + CSS.escape(el.id);
  // (a case of a pair, data-sv: the one in use has nothing left to do, it is still the same case)
  const data = [...el.attributes].filter(a => a.name.startsWith('data-') && a.name !== 'data-tip' && a.name !== 'data-mounted' && !(a.name === 'data-act' && el.dataset.sv));
  if (!data.length) return null;
  return el.tagName.toLowerCase() + data.map(a => `[${a.name}="${CSS.escape(a.value)}"]`).join('');
}
function refocus(key) {
  if (!key) return;
  let el = null;
  try { el = document.querySelector(key); } catch (e) { }
  if (el && typeof el.focus === 'function') el.focus({ preventScroll: true });
}
// (`away`: the answer when it is closed without a button; the first button's unless told)
function ask({ title, text = '', html = '', buttons = ['OK'], main = -1, danger = false, wide = false, away = 0 }) {
  return new Promise(resolve => {
    const bg = document.createElement('div');
    bg.className = 'dlg-bg';
    bg.innerHTML = `<div class="dlg ${wide ? 'wide' : ''}"><h2>${txt(title)}</h2>${text ? `<p>${txt(text)}</p>` : ''}${html}
      <div class="btns">${buttons.map((b, i) => `<button class="btn ${i === main ? (danger ? 'danger' : 'gold') : ''}" data-b="${i}">${txt(b)}</button>`).join('')}</div></div>`;
    let release = () => {};
    const done = n => { bg.remove(); document.removeEventListener('keydown', key, true); release(); resolve(n); };
    const key = e => {
      if (e.key === 'Escape') { e.stopPropagation(); done(away); }
      // Enter on a button presses that button; elsewhere it is the main answer
      if (e.key === 'Enter' && main >= 0 && !['TEXTAREA', 'BUTTON', 'SELECT'].includes(e.target.tagName)) { e.preventDefault(); const b = bg.querySelector(`[data-b="${main}"]`); if (!b || !b.disabled) done(main); }
    };
    bg.addEventListener('mousedown', e => { if (e.target === bg) done(away); });
    bg.addEventListener('click', e => { const b = e.target.closest('[data-b]'); if (b) done(+b.dataset.b); });
    document.addEventListener('keydown', key, true);
    document.body.appendChild(bg);
    release = modal(bg);
    const input = bg.querySelector('input[type=text]:not([readonly]),textarea:not([readonly])'); (input || bg.querySelector(`[data-b="${main}"]`) || bg.querySelector('button'))?.focus();
    if (input && input.select) input.select();
    bg.dlg = bg;
    ask.open = bg;
  });
}
async function askText(title, value, ok) {
  const p = ask({ title, html: `<input type="text" id="askv" aria-label="${txt(title)}" value="${esc(value)}" maxlength="60">`, buttons: ['Cancel', ok], main: 1 });
  const input = document.getElementById('askv');
  const n = await p;
  const v = input.value.trim();
  return n === 1 && v ? v : null;
}
// A file or a folder chosen in the page, where the system has no dialog of its own to give (Shell/PageFiles): the program tells the folder's
// names, the page answers with their numbers.
Bridge.on((evt, d) => { if (evt === 'files') chooseFile(d); });
async function chooseFile(d) {
  let picked = new Set(), name = d.name || '';
  const accept = d.mode === 'save' ? 'Save' : d.mode === 'folder' ? 'Choose this folder' : 'Open';
  const label = p => p.replace(/^\/(home|root)\/?([^/]*)\/Downloads$/, '') ? p : txt('Downloads');
  const draw = bg => {
    const box = bg.querySelector('.files'), list = d.entries.map((e, i) => `<button data-n="${i}" class="${picked.has(i) ? 'on' : ''}" ${e.folder ? '' : `aria-pressed="${picked.has(i)}"`}><span>${e.folder ? I.folder : ''}${esc(e.name)}</span></button>`).join('');
    box.innerHTML = `<div class="places">${d.places.map((p, i) => `<button class="btn small" data-place="${i}">${esc(label(p))}</button>`).join('')}</div>
      <div class="at"><button class="btn small" data-up ${d.up ? '' : 'disabled'}>${I.back}${txt('Up')}</button><span>${esc(d.at)}</span></div>
      <div class="list">${list || `<p>${txt('Nothing to choose here.')}</p>`}</div>`;
    bg.querySelector('[data-b="1"]').disabled = d.mode === 'open' && !picked.size;
  };
  for (;;) {
    const answer = ask({ title: d.title, html: `<div class="files"></div>${d.mode === 'save' ? `<input type="text" id="filesname" aria-label="${txt('Name')}" value="${esc(name)}" maxlength="120">` : ''}`, buttons: ['Cancel', accept], main: 1, wide: true });
    const bg = ask.open, input = bg.querySelector('#filesname');
    draw(bg);
    const go = async to => {
      try { d = { ...d, ...await Bridge.call('files.go', to) }; picked = new Set(); draw(bg); (bg.querySelector('.list button') || bg.querySelector('[data-up]')).focus(); }
      catch (e) { toast(e.message, true); }
    };
    bg.querySelector('.files').addEventListener('click', e => {
      const b = e.target.closest('button');
      if (!b) return;
      if (b.dataset.place) return go({ place: +b.dataset.place });
      if ('up' in b.dataset) return go({});
      const n = +b.dataset.n;
      if (d.entries[n].folder) return go({ entry: n });
      if (d.mode === 'save') { input.value = d.entries[n].name; return; }
      if (picked.has(n) && !d.several) return bg.querySelector('[data-b="1"]').click();   // (pressed again: that one)
      if (!d.several) picked = new Set([n]); else if (!picked.delete(n)) picked.add(n);
      const at = bg.querySelector('.list').scrollTop;
      draw(bg);
      bg.querySelector('.list').scrollTop = at;
      bg.querySelector(`[data-n="${n}"]`).focus({ preventScroll: true });
    });
    if (d.mode !== 'save') (bg.querySelector('.list button') || bg.querySelector('[data-up]')).focus();
    if (await answer !== 1) { Bridge.call('files.done', { cancel: true }); return; }
    if (input) name = input.value;
    const last = { entries: [...picked], name };
    try {
      let r = await Bridge.call('files.done', last);
      if (r && r.exists && await ask({ title: 'Replace this file?', text: r.exists, buttons: ['Cancel', 'Replace'], main: 1, danger: true }) === 1)
        r = await Bridge.call('files.done', { ...last, replace: true });
      if (!r || r.done) return;
    } catch (e) { toast(e.message, true); }
  }
}
function toast(text, bad = false) {
  document.querySelectorAll('.toast').forEach(t => t.remove());
  const t = document.createElement('div');
  t.className = 'toast' + (bad ? ' bad' : '');
  t.textContent = text;
  document.body.appendChild(t);
  say(text);
  setTimeout(() => t.remove(), 3500);
}
// said to screen readers (the page's live region), without moving the focus
function say(text) { const l = document.getElementById('live'); if (l) { l.textContent = ''; setTimeout(() => { l.textContent = text; }, 30); } }

// Something long being done (a download): a dialog with a bar, no button; set(f, text) as it goes, close() at the end.
function progressDialog(title) {
  const bg = document.createElement('div');
  bg.className = 'dlg-bg';
  bg.innerHTML = `<div class="dlg"><h2>${txt(title)}</h2><p class="pg-t" aria-live="polite"></p>
    <span class="bar pg-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="0" aria-label="${txt(title)}"><i style="width:0%"></i></span></div>`;
  document.body.appendChild(bg);
  const release = modal(bg);
  const bar = bg.querySelector('.pg-bar'), text = bg.querySelector('.pg-t');
  return {
    set(f, t) {
      const pc = Math.round(Math.max(0, Math.min(1, f)) * 100);
      bar.firstElementChild.style.width = pc + '%';
      bar.setAttribute('aria-valuenow', pc);
      if (t && text.textContent !== t) text.textContent = t;
    },
    close() { bg.remove(); release(); },
  };
}
let progressDlg = null;
async function run(what, args, okText) {
  try {
    await writeOptions();   // the options just changed first: the game started, a copy or a file made of the profile has them
    const data = await Bridge.call(what, args);
    if (okText) toast(typeof okText === 'function' ? okText(data) : okText);
    return data;
  } catch (e) {
    await ask({ title: 'That did not work', text: e.message });
    return undefined;
  }
}

// ------------------------------------------------------------------ a profile's ROM
// The player's own copy of the game, chosen for each profile: a ROM already read, another file, or one dropped on the
// dialog. Resolves true once the profile has it.
let romDlg = null;
const isRom = f => /\.(sfc|smc)$/i.test(f.name), isPatch = f => /\.(ips|ups|zip)$/i.test(f.name);
// the files dropped to be played: a ROM, a patch, or both together (the ROM first: the patch is put on it)
const romFiles = files => {
  const given = [files.find(isRom), files.find(isPatch)].filter(f => f);
  return (given.length ? given : files.slice(0, 1)).filter(f => f.size <= 8 * 1024 * 1024);
};
const hacksText = () => (S.data?.hacks || []).length ? `<br>Or a patch of the USA version, .ips, .ups or .zip · ${esc(S.data.hacks.join(', '))}` : '';
const romAsk = () => onPhone() ? 'Your ROM, a file on this phone' : 'Drop your ROM here';
function romDialog(p) {
  return new Promise(resolve => {
    const bg = document.createElement('div');
    bg.className = 'dlg-bg';
    const known = p ? S.data.roms || [] : [];
    bg.innerHTML = `<div class="dlg romdlg"><h2>${p ? 'Your copy of the game' : 'Add game data'}</h2>
      <p>${p ? `Triforge plays <b>A Link to the Past</b> from your own copy of it. Choose the game data of “${esc(p.name)}”.` : 'Triforge makes the game data from your own ROM of <b>A Link to the Past</b>.'}</p>
      ${known.length ? `<div class="list">${known.map(r => `<button data-r="${esc(r.sha1)}" class="${p.rom && p.rom.sha1 === r.sha1 ? 'on' : ''}"><span>${esc(r.name)}</span><span class="muted">${esc(r.label)}</span></button>`).join('')}</div><div class="or">or another ROM</div>` : ''}
      <div class="romdrop"><div class="ic">${I.data}</div><div><b>${romAsk()}</b><div class="muted">.sfc or .smc · ${esc(versionsText())}${hacksText()}</div></div><button class="btn gold" data-pick="1">Choose the file…</button></div>
      <div class="rombusy"><div class="t" aria-live="polite">Reading your ROM…</div><span class="bar"><i style="width:0%"></i></span></div>
      <div class="romerr" role="alert"></div>
      <div class="btns"><button class="btn" data-cancel="1">Cancel</button></div></div>`;
    const dlg = bg.querySelector('.dlg');
    let busy = false;
    const bar = dlg.querySelector('.rombusy .bar i');
    let release = () => {};
    const done = ok => { bg.remove(); document.removeEventListener('keydown', key, true); romDlg = null; release(); resolve(ok); };
    const key = e => { if (e.key === 'Escape' && !busy) { e.stopPropagation(); done(false); } };
    const setBusy = (b, f = 0) => { busy = b; dlg.classList.toggle('busy', b); bar.style.width = Math.round(f * 100) + '%'; };
    const fail = msg => { setBusy(false); const er = dlg.querySelector('.romerr'); er.textContent = msg; er.classList.add('on'); };
    const apply = async (what, args, last = true) => {
      dlg.querySelector('.romerr').classList.remove('on');
      setBusy(true);
      try {
        const r = await Bridge.call(what, Object.assign({ profile: p ? p.id : '' }, args));
        setBusy(true, 1);
        setState(r.state || r);
        if (r.sha1) toast(r.existed ? `Already there: ${r.name}` : `✓ Added: ${r.name}`);
        if (last) done(true);
        return true;
      } catch (e) { fail(e.message); }
    };
    romDlg = {
      progress: f => { if (busy) bar.style.width = Math.round(f * 100) + '%'; },
      async drop(files) {
        if (busy) return;
        const given = romFiles(files);
        if (!given.length) { fail('This file is not a ROM of A Link to the Past.'); return; }
        for (const f of given)
          if (!await apply('rom.drop', { data: b64(new Uint8Array(await f.arrayBuffer())) }, f === given[given.length - 1])) return;
      },
    };
    bg.addEventListener('click', async e => {
      if (busy) return;
      if (e.target.closest('[data-cancel]')) return done(false);
      const r = e.target.closest('[data-r]');
      if (r) return apply('rom.use', { sha1: r.dataset.r });
      if (e.target.closest('[data-pick]')) {
        let file;
        try { file = await Bridge.call('rom.pick'); } catch (err) { return fail(err.message); }
        if (file) apply('rom.add', { file });
      }
    });
    bg.addEventListener('mousedown', e => { if (e.target === bg && !busy) done(false); });
    document.addEventListener('keydown', key, true);
    document.body.appendChild(bg);
    release = modal(bg);
    bg.querySelector('[data-pick]').focus();
  });
}
Bridge.on((evt, data) => { if (evt === 'rom.progress' && romDlg) romDlg.progress(data.f); });

// Play with several game data: which one (the profile's last one chosen first). Resolves its SHA-1, or null.
function startMenu(p) {
  const roms = S.data.roms;
  return pickOne({ title: 'Which game?', text: `“${p.name}”`, go: `${I.play} Play`, sel: (p.rom && roms.find(r => r.sha1 === p.rom.sha1) || roms[0]).sha1,
    items: roms.map(r => ({ id: r.sha1, name: r.name, note: dataKind(r) })) });
}
// One of several things (items: id, name, note), the one at sel first: its id, null when cancelled.
function pickOne({ title, text, items, sel, go }) {
  return new Promise(resolve => {
    const bg = document.createElement('div');
    bg.className = 'dlg-bg';
    const list = () => items.map(r => `<button data-r="${esc(r.id)}" class="${r.id === sel ? 'on' : ''}"><span>${esc(r.name)}</span><span class="muted">${txt(r.note || '')}</span></button>`).join('');
    bg.innerHTML = `<div class="dlg romdlg"><h2>${txt(title)}</h2><p>${txt(text)}</p><div class="list">${list()}</div>
      <div class="btns"><button class="btn" data-cancel="1">Cancel</button><button class="btn gold" data-go1="1">${go}</button></div></div>`;
    let release = () => {};
    const done = v => { bg.remove(); document.removeEventListener('keydown', key, true); release(); resolve(v); };
    const key = e => {
      if (e.key === 'Escape') { e.stopPropagation(); done(null); }
      if (e.key === 'Enter' && !e.target.closest('[data-cancel]')) { e.preventDefault(); done(sel); }
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        e.preventDefault();
        const i = items.findIndex(r => r.id === sel), n = items.length;
        sel = items[(i + (e.key === 'ArrowDown' ? 1 : n - 1)) % n].id;
        bg.querySelector('.list').innerHTML = list();
      }
    };
    bg.addEventListener('click', e => {
      if (e.target.closest('[data-cancel]')) return done(null);
      if (e.target.closest('[data-go1]')) return done(sel);
      const r = e.target.closest('[data-r]');
      if (r) { sel = r.dataset.r; bg.querySelector('.list').innerHTML = list(); }
    });
    bg.addEventListener('dblclick', e => { const r = e.target.closest('[data-r]'); if (r) done(r.dataset.r); });
    bg.addEventListener('mousedown', e => { if (e.target === bg) done(null); });
    document.addEventListener('keydown', key, true);
    document.body.appendChild(bg);
    release = modal(bg);
    bg.querySelector('[data-go1]').focus();
  });
}

// What a game data is, in a few words for the player: its version, or the tool it was changed with and what from.
const dataKind = r => r.project === 'Empty' ? 'Project · empty game' : r.project === 'Game' ? `Project · the real game (${r.label})` : r.edited ? `Changed · from ${r.baseName || r.label}` : r.label;

// ---- the Tools page: the GD Editor, what it is in plain words, and the player's projects (each opened at once).
// A tool works on a whole game data (the launcher's list): it opens one, changes it and saves it; played as any
// other, with the profile's mods.
const TOOLS = [
  ['map', 'GD Editor', 'The Game Data Editor: every map of the game: the worlds, the dungeons, the houses, drawn as the game draws them.', I.map, true],
];
function toolsPage() {
  const projects = S.data.roms.filter(r => r.edited).sort((a, b) => String(b.added || '').localeCompare(String(a.added || '')));
  const rows = projects.map(r => `<div class="trow"><i class="${r.project === 'Empty' ? 'pk-field' : 'pk-game'}"></i>
      <div class="ti"><div class="nm">${esc(r.name)}</div><div class="muted">${txt(dataKind(r))} · ${r.usedBy.length ? `played by ${esc(r.usedBy.join(', '))}` : 'in no profile yet'}</div></div>
      <button class="btn" data-act="projectOpen" data-r="${esc(r.sha1)}">Open</button></div>`).join('');
  return `<section class="screen opts"><div class="ohead"><div><h1>Tools</h1>
      <p class="muted">Make a game of your own from A Link to the Past, without writing code.</p></div></div>
    <div class="panel tfeat"><div class="tic">${I.map}</div>
      <div class="tf-t"><h2>GD Editor</h2>
        <p>The GD Editor (Game Data Editor) changes the game itself: draw its maps, place its people, chests and enemies, write what they say and what happens.</p>
        <ul><li>Start from an empty field, from the real game, or from a small example.</li>
          <li>Your game is a project of its own: your copy of the game stays as it is.</li>
          <li>Play it in any profile, and share it with other players.</li></ul></div>
      <button class="btn gold" data-act="toolOpen" data-tool="map">Open the GD Editor</button></div>
    <h3 class="sec" aria-level="2" style="margin-top:22px">Your projects</h3>
    ${rows ? `<div class="tlist">${rows}</div>` : `<div class="panel estate"><b>No project yet.</b><p class="muted">Open the GD Editor and choose “New project” to start one. It will be listed here.</p></div>`}</section>`;
}

// A tool's game data: what it is, then a new one made from another (offered first: the original stays as it is) or
// one to change. Resolves the game data's id, or null.
function toolData(tool) {
  const roms = S.data.roms;
  let tab = 'new', base = (roms.find(r => !r.edited) || roms[0] || {}).sha1, pick = (roms.find(r => r.edited) || roms[0] || {}).sha1;
  let kind = 'empty', fw = 30, fh = 30, find = '';
  const originals = roms.filter(r => !r.edited);
  // the Open tab: cards in two groups (the player's projects first, then the original game data), newest first,
  // a search when there are many; the list scrolls inside the window, the buttons stay in sight
  const byNew = (a, b) => String(b.added || '').localeCompare(String(a.added || ''));
  const card = (r, on) => `<button data-r="${esc(r.sha1)}" class="dcard ${on ? 'on' : ''}">
      <i class="${r.edited ? (r.project === 'Empty' ? 'pk-field' : 'pk-game') : 'pk-orig'}"></i>
      <span class="dn">${esc(r.name)}</span>
      <span class="dk">${txt(dataKind(r))}</span>
      <span class="dm">${r.usedBy.length ? `Played by ${esc(r.usedBy.join(', '))}` : 'In no profile'} · ${when(r.added)}</span></button>`;
  const group = (title, list) => list.length ? `<div class="dgroup"><div class="tlabel">${title} <span class="count">${list.length}</span></div><div class="dgrid">${list.map(r => card(r, r.sha1 === pick)).join('')}</div></div>` : '';
  const openBody = () => {
    const f = find.trim().toLowerCase();
    const shown = roms.filter(r => !f || (r.name + ' ' + dataKind(r)).toLowerCase().includes(f));
    const mine = shown.filter(r => r.edited).sort(byNew), orig = shown.filter(r => !r.edited).sort(byNew);
    return (roms.length > 6 ? `<input type="text" id="dfind" class="dfind" aria-label="Find a game data" placeholder="Find a game data…" value="${esc(find)}">` : '')
      + (shown.length ? group('Your projects', mine) + group('Original game data', orig) : '<p class="tnote">Nothing by that name.</p>');
  };
  return new Promise(resolve => {
    const bg = document.createElement('div');
    bg.className = 'dlg-bg';
    const body = () => tab === 'new'
      ? `<label class="tlabel" for="tname">Name</label><input type="text" id="tname" maxlength="60" value="${esc(bg.querySelector('#tname')?.value ?? 'My game')}">
         <div class="pkinds three">
           <button data-kind="empty" class="${kind === 'empty' ? 'on' : ''}"><i class="pk-field"></i><b>Empty game</b>
             <span>One field of grass, ${fw} × ${fh}. Link stands in the middle with nothing. No story, no one around. All the game's tiles, sprites, music and sounds are yours.</span></button>
           <button data-kind="game" class="${kind === 'game' ? 'on' : ''}"><i class="pk-game"></i><b>The real game</b>
             <span>A Link to the Past whole: its maps, its people, its dungeons, ready to change like an RPG Maker project. It plays the same.</span></button>
           <button data-kind="example" class="${kind === 'example' ? 'on' : ''}"><i class="pk-example"></i><b>An example</b>
             <span>“The Lost Gem”: a small game made with the GD Editor from an empty one: two maps of its own tiles, an elder, a cave, a chest, an item of its own. Open it to see how it is done.</span></button>
         </div>
         ${kind === 'empty' ? `<div class="psize"><span class="tlabel">First map</span><input type="number" id="tw" aria-label="First map: width in tiles" min="16" max="256" value="${fw}"><span>×</span><input type="number" id="th" aria-label="First map: height in tiles" min="15" max="256" value="${fh}"><span class="muted">tiles (one tile = 16 pixels)</span></div>` : ''}
         ${originals.length > 1 ? `<label class="tlabel" for="tbase">From your copy of the game</label><select id="tbase" class="tsel">${originals.map(r => `<option value="${esc(r.sha1)}" ${r.sha1 === base ? 'selected' : ''}>${esc(r.name)} · ${txt(dataKind(r))}</option>`).join('')}</select>` : ''}
         <p class="tnote">The project is a copy: your game data stays as it is.</p>`
      : openBody();
    // the first map's size typed (kept between drawings, within what the editor allows)
    const readSize = () => {
      const w = bg.querySelector('#tw'), h = bg.querySelector('#th');
      if (w) fw = Math.min(256, Math.max(16, parseInt(w.value, 10) || 30));
      if (h) fh = Math.min(256, Math.max(15, parseInt(h.value, 10) || 30));
    };
    const draw = () => {
      bg.querySelector('.tabs').innerHTML = `<button role="tab" aria-selected="${tab === 'new'}" class="${tab === 'new' ? 'on' : ''}" data-tab="new">New project</button><button role="tab" aria-selected="${tab === 'open'}" class="${tab === 'open' ? 'on' : ''}" data-tab="open">Open a project or game data</button>`;
      const tb = bg.querySelector('.tbody'), top = tb.scrollTop, typing = document.activeElement?.id === 'dfind';
      tb.innerHTML = body();
      if (tab === 'open') tb.scrollTop = top;
      bg.querySelector('.tfoot').innerHTML = tab === 'open' && !(roms.find(r => r.sha1 === pick) || {}).edited
        ? '<p class="tnote warn">An original game data: your changes go into it. Make a new project to keep it as it is.</p>' : '';
      bg.querySelector('[data-go1]').textContent = tab === 'new' ? 'Create and open' : 'Open';
      if (typing) { const i = bg.querySelector('#dfind'); i.focus(); i.setSelectionRange(i.value.length, i.value.length); }
    };
    bg.innerHTML = `<div class="dlg romdlg tooldlg"><div class="thead"><h2>${esc(tool)}</h2>
      <div class="explain"><b>A project is a game of your own</b>, made from your copy of A Link to the Past, as in RPG Maker.
        The tool changes only the project you open; to play it, choose it as the game data when you press Play.</div>
      <div class="tabs" role="tablist"></div></div><div class="tbody"></div><div class="tfoot"></div>
      <div class="btns"><button class="btn" data-cancel="1">Cancel</button><button class="btn gold" data-go1="1"></button></div></div>`;
    let release = () => {};
    const done = v => { bg.remove(); document.removeEventListener('keydown', key, true); release(); resolve(v); };
    const key = e => { if (e.key === 'Escape') { e.stopPropagation(); done(null); } };
    const go = async () => {
      if (tab === 'open') return done(pick);
      const name = bg.querySelector('#tname').value.trim();
      readSize();
      const r = await run('data.createProject', { base: originals.some(o => o.sha1 === base) ? base : (originals[0] || roms[0]).sha1, name, kind, width: fw, height: fh });
      if (!r) return;
      setState(r.state);
      toast(`✓ Made: ${r.name}`);
      done(r.sha1);
    };
    bg.addEventListener('click', e => {
      if (e.target.closest('[data-cancel]')) return done(null);
      if (e.target.closest('[data-go1]')) return go();
      const t = e.target.closest('[data-tab]');
      if (t) { tab = t.dataset.tab; return draw(); }
      const k = e.target.closest('[data-kind]');
      if (k) {
        readSize();
        const nm = bg.querySelector('#tname');
        if (nm && k.dataset.kind === 'example' && (nm.value.trim() === '' || nm.value === 'My game')) nm.value = 'The Lost Gem';
        else if (nm && k.dataset.kind !== 'example' && nm.value === 'The Lost Gem') nm.value = 'My game';
        kind = k.dataset.kind; return draw();
      }
      const r = e.target.closest('[data-r]');
      if (r) { if (tab === 'new') base = r.dataset.r; else pick = r.dataset.r; draw(); }
    });
    bg.addEventListener('input', e => { if (e.target.id === 'dfind') { find = e.target.value; draw(); } });
    bg.addEventListener('change', e => { if (e.target.id === 'tbase') base = e.target.value; });
    bg.addEventListener('dblclick', e => { if (tab === 'open' && e.target.closest('[data-r]')) done(pick); });
    bg.addEventListener('mousedown', e => { if (e.target === bg) done(null); });
    document.addEventListener('keydown', key, true);
    document.body.appendChild(bg);
    release = modal(bg);
    draw();
    bg.querySelector('#tname')?.focus();
  });
}

// ---- the Game data page: every game data made from the player's ROMs
const LANGS = { us: 'English', pw: 'English', pr: 'English', en: 'English (Europe)', ja: 'Japanese', fr: 'French', 'fr-c': 'French (Canada)', de: 'German', es: 'Spanish', it: 'Italian', nl: 'Dutch', sv: 'Swedish', ru: 'Russian', zh: 'Chinese', pt: 'Portuguese', pl: 'Polish' };
const langName = code => LANGS[String(code || '').toLowerCase()] || (code ? String(code).toUpperCase() : '—');
function dataPage() {
  const roms = S.data.roms;
  const rows = roms.map(r => `<tr>
      <td><div style="display:flex;align-items:center;gap:8px"><b>${esc(r.name)}</b><button class="ib" data-act="dataRename" data-r="${esc(r.sha1)}" data-tip="Rename">${I.pen}</button></div></td>
      <td>${txt(dataKind(r))}</td><td>${esc(langName(r.language))}</td>
      <td class="wrap">${r.usedBy.length ? r.usedBy.map(esc).join(', ') : '<span class="muted">—</span>'}</td>
      <td>${when(r.added)}</td><td>${size(r.bytes)}</td>
      <td><div style="display:flex;justify-content:flex-end"><button class="ib red" data-act="dataRemove" data-r="${esc(r.sha1)}" data-tip="Remove">${I.trash}</button></div></td></tr>`).join('');
  const table = roms.length
    ? `<table class="mtab"><thead><tr><th scope="col">Name</th><th scope="col">Version</th><th scope="col">Language</th><th scope="col">Profiles</th><th scope="col">Added</th><th scope="col">Size</th><th scope="col"><span class="sr">Actions</span></th></tr></thead><tbody>${rows}</tbody></table>`
    : '<div class="estate"><b>No game data yet.</b><p class="muted">Add your ROM of A Link to the Past with the button above: Triforge needs it to play.</p></div>';
  return `<section class="screen opts"><div class="ohead"><div><h1>Game data</h1>
      <p class="muted">Game data is the game itself as Triforge plays it, made from your own ROM of A Link to the Past. Each profile plays one.</p></div><div class="htools"><button class="btn" data-act="dataShared" data-tip="A game someone made with the GD Editor (.tfgame), played with your own ROM">Add a shared game…</button><button class="btn gold" data-act="dataAdd">+ Add game data</button></div></div>
    <div class="panel">${table}</div></section>`;
}

// ---- adding game data: the first launch (no game data yet: the menu waits, the card fills the page) and the Game
// data page's "+ Add game data" (the same card over the page). The player gives a ROM, its data is made under a name
// (its version's at first) and its title screen pictured (the profiles' picture until they have their own).
const firstRun = () => !!S.data && !S.data.roms.length;
const ONB_STEPS = [['rom', 'Reading the ROM'], ['world', 'The world, the dungeons and the music'], ['pictures', 'The pictures and the text'], ['loading', 'Loading data']];

function onbCard() {
  const o = S.onb || { phase: 'pick' };
  const logo = `<img class="onb-logo" src="${LOGO}" alt="Triforge">`;
  if (o.phase === 'pick')
    return `<div class="onb-card">${logo}<h1>${firstRun() ? 'Welcome' : 'Add game data'}</h1><p class="muted">${firstRun() ? 'To play, choose your copy of <b>A Link to the Past</b>.' : 'Choose another copy of <b>A Link to the Past</b>.'}</p>
      <div class="onb-drop"><div class="big">${romAsk()}</div><div class="muted" style="font-size:12.5px">.sfc or .smc · ${esc(versionsText())}${hacksText()}</div>
        <button class="btn gold" data-act="onbPick">Choose the file…</button></div>
      <div class="romerr ${o.error ? 'on' : ''}" role="alert">${esc(o.error || '')}</div>
      ${firstRun() ? '' : '<div class="btns"><button class="btn" data-act="onbCancel">Cancel</button></div>'}</div>`;
  const i = ONB_STEPS.findIndex(s => s[0] === o.step);
  const steps = ONB_STEPS.map(([k, t], n) => `<div class="${n < i ? 'done' : n === i ? 'now' : ''}" data-s="${k}"><span class="dot">${n < i ? '✓' : ''}</span>${t}</div>`).join('');
  return `<div class="onb-card">
      <div class="onb-found">${flag(o.language)}<div><div style="font-weight:700">${(S.data?.hacks || []).includes(o.label) ? '' : 'A Link to the Past · '}${esc(o.label || '…')}</div><div class="muted" style="font-size:12px">Recognised</div></div></div>
      <div class="onb-name"><label for="onbname">Name</label><input type="text" id="onbname" maxlength="60" value="${esc(o.name || '')}"></div>
      <div class="onb-steps">${steps}</div><span class="bar onb-bar" role="progressbar" aria-label="Making the game data" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${Math.round((o.f || 0) * 100)}"><i style="width:${Math.round((o.f || 0) * 100)}%"></i></span></div>`;
}
const welcome = () => `<section class="screen onb">${onbCard()}</section>`;
// the same card over the page (the Game data page's "+ Add game data")
const onbOverlay = () => S.onbOpen && !firstRun() ? `<div class="dlg-bg onb-over" role="dialog" aria-modal="true" aria-label="Add game data">${onbCard()}</div>` : '';

// the progress told by the program: the bar and the steps, without drawing the page again (the name being typed stays)
function onbProgress(f, step) {
  if (!S.onb || S.onb.phase !== 'busy') return;
  S.onb.f = f;
  if (step) S.onb.step = step;
  const bar = document.querySelector('.onb-bar i');
  if (bar) { bar.style.width = Math.round(f * 100) + '%'; bar.parentElement.setAttribute('aria-valuenow', Math.round(f * 100)); }
  if (step && step !== onbProgress.said) { onbProgress.said = step; say((ONB_STEPS.find(x => x[0] === step) || [])[1] || ''); }
  const i = ONB_STEPS.findIndex(s => s[0] === S.onb.step);
  document.querySelectorAll('.onb-steps > div').forEach((d, n) => {
    d.className = n < i ? 'done' : n === i ? 'now' : '';
    d.querySelector('.dot').textContent = n < i ? '✓' : '';
  });
}

const bareProfile = () => { const p = (S.page === 'profile' && profileById(S.profile)) || selected(); return p && !p.rom ? p.id : ''; };   // the one shown, else the selected one, while it has no game yet
// `profile`: the one that will play it (none: added only, each profile chooses beside its Play button)
async function onbStart(args, profile = bareProfile()) {
  if (S.onb && S.onb.phase === 'busy') return;
  S.onb = { phase: 'busy', f: 0, step: 'rom' };
  render();
  try {
    const r = await Bridge.call('rom.recognise', args);
    Object.assign(S.onb, { label: r.label, language: r.language, name: r.name });
    render();
  } catch (e) { S.onb = { phase: 'pick', error: e.message }; render(); return; }
  let r;   // (the name stays the one typed while the data is made)
  try {
    r = await Bridge.call(args.file ? 'rom.add' : 'rom.drop', Object.assign({ profile }, args));
  } catch (e) { S.onb = { phase: 'pick', error: e.message }; render(); return; }
  const name = (document.getElementById('onbname')?.value || '').trim();
  let state = r.state;
  if (name && name !== r.name) {
    try { state = await Bridge.call('data.rename', { sha1: r.sha1, name }); } catch (e) { }
  }
  const first = firstRun();
  S.onb = null;
  S.onbOpen = false;
  if (first) S.page = 'home';
  setState(state);
  const shown = name || r.name;
  await ask({ title: 'Ready to play', wide: true, buttons: ["Let's go"], main: 0,
    html: `<div class="onb-ok">✓</div><p class="muted" style="text-align:center">“${esc(shown)}” has been added.</p>
      <div class="onb-hint"><span class="n">1</span><div>Other versions of the game can be added at any time from <b>Game data</b> in the menu.</div></div>
      <div class="onb-hint"><span class="n">2</span><div>Each profile chooses which game data it plays, next to its <b>Play</b> button.</div></div>` });
  document.body.classList.add('showdata');
  setTimeout(() => document.body.classList.remove('showdata'), 4000);
  takeFiles();   // (one opened with Triforge before there was any game data)
  return true;
}
Bridge.on((evt, data) => { if (evt === 'rom.progress') onbProgress(data.f, data.step); });
Bridge.on((evt, data) => { if (evt === 'state' && data && data.profiles) { S.keepScroll = true; setState(data); } });   // (a title filmed behind the page)

// ------------------------------------------------------------------ the state and the pages
const S = { data: null, lang: { code: 'en', own: false, choices: [], words: [] }, page: 'home', profile: null, ptab: 'overview', menuOpen: false, news: null, newsOpen: {}, update: null,
  catalog: null, catBusy: false, catSearch: '', catTag: '', catSort: 'new', modFrom: 'mods', trail: [],
  ach: null, achFor: null, achSource: null, achShow: 'all',
  mods: null, modId: null, mod: null, modTab: 'overview', modFilter: 'all', modSearch: '', pmodSearch: '', dataMenu: false, moreOpen: false, onb: null,
  opt: null, optFor: null, optTab: null, optSel: null, optBusy: false, optError: null, optSaved: false };
// the system the launcher runs on (windows, macos, linux, flatpak, android): a phone has no window nor GD Editor
const trialMark = () => S.data.launcher.trial ? ', trial ' + esc(S.data.launcher.trial) : '';
const onPhone = () => !!S.data && S.data.launcher.system === 'android';
const versionsText = () => { const v = S.data?.playable || []; return v.length < 2 ? (v[0] || '') : v.slice(0, -1).join(', ') + ' or ' + v[v.length - 1]; };
const profileById = id => S.data?.profiles.find(p => p.id === id);
const selected = () => profileById(S.data?.selected) || S.data?.profiles[0];

function setState(data) { if (data && data.profiles) { S.data = data; render(); } }
async function refresh() { setState(await Bridge.call('state')); }
// back to the launcher: what a tool may have changed meanwhile (a game data saved as a new one) shown
window.addEventListener('focus', () => { if (S.data && !document.querySelector('.dlg-bg')) S.keepScroll = true, refresh().catch(() => {}); });
// `back`: the page as it was left (goBack); without `kept`, a page of the menu: no way back
function go(page, profile, { back = null, kept = !!back } = {}) {
  if (onPhone()) { phGo(page, profile); return; }
  closeList();
  if (!kept) S.trail = [];
  if (page !== S.page || (profile && profile !== S.profile)) S.ptab = back?.ptab || 'overview';
  // mods looked for from a profile: the install starts with that profile ticked
  if (S.page === 'profile' && ['mods', 'browse'].includes(page)) S.forProfile = S.profile; else if (!['mods', 'browse', 'mod'].includes(page)) S.forProfile = null;
  S.page = page;
  if (profile) S.profile = profile;
  S.menuOpen = false;
  place(page === 'profile' ? `profile/${S.profile}${S.ptab !== 'overview' ? '/' + S.ptab : ''}` : page === 'mod' ? `${S.modFrom === 'browse' ? 'cmod' : 'mod'}/${encodeURIComponent(S.modId)}` : page);
  if (page === 'mods') loadMods();
  if (page === 'mod') loadMod(S.modId);
  if (page === 'browse') loadCatalog();
  render();
  const main = document.querySelector('.main');
  if (main) { main.scrollTo(0, back?.y || 0); if (!document.querySelector('.dlg-bg')) main.focus({ preventScroll: true }); }
  if (back?.focus) refocus(back.focus);
  say(document.querySelector('.main h1')?.textContent || '');
}
// (the page's name in its address, with no step of the browser's own history: the way back is ours)
const place = name => { try { history.replaceState(null, '', '#' + name); } catch (e) { location.hash = name; } };

// ---- the way back: from a page opened in another (a mod from its list, a list from a profile), that one as it was left
const PAGE_NAMES = { home: 'Home', profiles: 'Profiles', mods: 'My mods', browse: 'Browse', tools: 'Tools', data: 'Game data', settings: 'Settings' };
function enter(page, profile, also) {
  if (page !== S.page || (profile && profile !== S.profile))
    S.trail = [...S.trail, { page: S.page, profile: S.profile, ptab: S.ptab, modId: S.modId, modFrom: S.modFrom, modTab: S.modTab,
      y: document.querySelector('.main')?.scrollTop || 0, focus: focusKey(document.activeElement) }].slice(-12);
  Object.assign(S, also);
  go(page, profile, { kept: true });
}
function wayBack() {
  const b = S.trail[S.trail.length - 1];
  if (b && (b.page !== 'profile' || profileById(b.profile))) return b;
  return S.page === 'mod' ? { page: S.modFrom === 'browse' ? 'browse' : 'mods' } : S.page === 'profile' ? { page: 'profiles' } : null;
}
function goBack() {
  const b = !onPhone() && !firstRun() && wayBack();
  if (!b) return false;
  S.trail.pop();
  if (b.page === 'mod') { S.modId = b.modId; S.modFrom = b.modFrom; S.modTab = b.modTab; }
  go(b.page, b.profile, { back: b });
  return true;
}
const backButton = () => { const b = wayBack(); return b ? `<div class="goback"><button data-act="back">${I.back}<span>Back to ${b.page === 'profile' ? esc(profileById(b.profile).name) : PAGE_NAMES[b.page]}</span></button></div>` : ''; };

// (each profile's game files and their copies are in its own page: no page lists them all again)
const MENU = [['home', 'Home', I.home], ['profiles', 'Profiles', I.profiles], ['mods', 'My mods', I.mods], ['browse', 'Browse', I.browse], ['tools', 'Tools', I.tools],
  ['data', 'Game data', I.data]];

function render() {
  if (barHeld) { renderAfter = true; return; }
  const app = document.getElementById('app');
  const scroll = document.querySelector('.main')?.scrollTop || 0;
  // the control that has the keyboard keeps it when the page is drawn again
  const focused = document.querySelector('.dlg-bg:not(.onb-over)') ? null : focusKey(document.activeElement);
  const menuKey = S.page === 'profile' ? 'profiles' : S.page === 'mod' ? (wayBack().page === 'profile' ? 'profiles' : wayBack().page) : S.page;
  const locked = firstRun() ? 'disabled' : '';
  const phone = onPhone();
  const item = ([k, l, ic]) => `<button data-go="${k}" class="${!locked && menuKey === k ? 'on' : ''}" ${!locked && menuKey === k ? 'aria-current="page"' : ''} ${locked}>${ic}<span>${l}</span></button>`;
  app.innerHTML = phone ? phFrame() : `<div class="titlebar" id="titlebar"><div class="grow"></div>
      <div class="wc"><button data-w="minimize" title="Minimize" aria-label="Minimize">${I.min}</button><button data-w="maximize" title="Maximize" aria-label="Maximize">${I.max}</button><button class="x" data-w="close" title="Close" aria-label="Close">${I.close}</button></div></div>
    <div class="body"><nav class="nav ${locked ? 'locked' : ''}" aria-label="Pages"><img class="nlogo" src="${LOGO}" alt="Triforge">${MENU.map(item).join('')}
      <div class="grow"></div>${item(['settings', 'Settings', I.settings])}</nav>
    <main class="main" tabindex="-1">${page()}</main></div>${onbOverlay()}`;
  // an icon alone is named by its tip; the pictures inside buttons say nothing more
  app.querySelectorAll('[data-tip]:not([aria-label])').forEach(e => e.setAttribute('aria-label', e.dataset.tip));
  app.querySelectorAll('button svg, [role=button] svg, nav svg').forEach(e => e.setAttribute('aria-hidden', 'true'));
  const main = document.querySelector('.main');
  if (main && (S.keepScroll || phone)) main.scrollTop = scroll;   // (a phone's page moves only when another opens: phShow)
  mountClips(app);
  S.keepScroll = false;
  if (focused && !app.contains(document.activeElement)) refocus(focused);
  if (S.page === 'browse') loadCatIcons();
  if (S.page === 'mod') loadRemotePictures();
}

function page() {
  if (!S.data) return '';
  if (firstRun()) return welcome();
  switch (S.page) {
    case 'home': return home();
    case 'profiles': return profiles();
    case 'profile': return profileById(S.profile) ? profile(profileById(S.profile)) : profiles();
    case 'mods': return myMods();
    case 'mod': return modPage();
    case 'browse': return browsePage();
    case 'saves': return profiles();
    case 'data': return dataPage();
    case 'tools': return toolsPage();
    case 'settings': return launcherSettings();
  }
  return '';
}

function playButton(p, cls = '') {
  const dis = !S.data.game || S.data.playing ? 'disabled' : '';
  const label = S.data.playing ? 'Playing…' : 'Play';
  return `<button class="play ${cls}" data-act="play" data-p="${esc(p.id)}" ${dis}>${I.play} ${label}</button>`;
}

// what Play continues; withGame: its game data's name too when there are several (the home page: no list of them there)
function continueLine(p, withGame = true) {
  if (!S.data.game) return 'Triforge is not complete: install it again.';
  if (!p.rom) return S.data.roms.length ? '' : 'Add your ROM to play.';
  const f = lastFile(p);
  const game = withGame && S.data.roms.length > 1 ? ` · ${esc(p.rom.name)}` : '';
  if (!f) return 'No game file yet: a new adventure starts.' + game;
  return `Last game: file ${f.slot} <b>${esc(fileName(f))}</b>` + (playedAt(p) ? `, ${when(playedAt(p))}` : '') + game;
}

// ---- home
// a newer Triforge announced by the news: one quiet line, a button to its page
// (or, when this copy can be updated from here, a second one that does it)
// (`better`: this version already, but the one made for old computers: the right one is offered)
// (a Flatpak is updated by the system's software center, from Triforge's own repository)
const updateLine = (notes = false) => S.update ? `<div class="upd" role="status"><span>${S.update.better ? 'A Triforge made for this computer is available.' : `Triforge ${esc(S.update.version)} is available.`}${S.data.launcher.system === 'flatpak' ? '<small>Your software center (Discover, GNOME Software…) installs it: look for updates there.</small>' : ''}${notes && S.update.notes ? `<small>${esc(S.update.notes)}</small>` : ''}</span><button class="btn sm" data-act="url" data-u="${esc(S.update.url)}">See what is new</button>${S.canUpdate ? '<button class="btn sm gold" data-act="updateNow">Update</button>' : ''}</div>` : '';

// Triforge updated from here: downloaded, put in place, then the launcher starts again by itself (a phone asks first)
// (`next`: what needed it - a mod of the catalogue, {id, version}, or a file given, {token} - which the new version goes on with)
let nextName = '';
const updating = () => nextName ? T('Downloading…') + ' ' + T(`${nextName} is installed next.`) : 'Downloading…';
async function updateNow(next = {}) {
  const v = S.update.version;
  if (S.data.playing) return ask({ title: 'Close the game first', text: 'Triforge cannot be updated while a game runs.' });
  progressDlg = progressDialog(`Updating to Triforge ${v}`);
  nextName = next.name || '';
  progressDlg.set(0, updating());
  let problem = null, closes = false;
  try { closes = await Bridge.call('update.install', next); }
  catch (e) { problem = e.message; }
  if (closes) return;   // (the window is closing: what it says stays)
  progressDlg.close(); progressDlg = null;
  if (problem && await ask({ title: 'Triforge was not updated', text: problem, buttons: ['Close', 'Open the download page'], main: 1 }) === 1)
    run('open.url', { url: S.update.url });
}
// Something needs a newer Triforge than this one: it is offered with the way this copy gets it, never gone past. `other`: one more
// button, true when it is the one pressed.
async function askTriforge({ title, text, next, other }) {
  if (!S.update || S.update.better) {   // (the news read at the start may be old, or never came)
    try { const n = await Bridge.call('news', {}); S.update = (n && n.update) || null; S.canUpdate = !!(n && n.canUpdate); } catch (e) { /* said below */ }
  }
  const u = S.update && !S.update.better ? S.update : null, flatpak = S.data.launcher.system === 'flatpak';
  const how = !u ? 'No newer Triforge was found. Check your internet connection, or try again later.'
    : T(`Triforge ${u.version} is available.`) + ' ' + T(S.canUpdate ? 'Your profiles, game files and mods stay as they are.'
      : flatpak ? 'Your software center (Discover, GNOME Software…) installs it: look for updates there.' : 'Get it from its download page.');
  const go = !u || flatpak ? null : S.canUpdate ? 'Update Triforge' : 'Open the download page';
  const buttons = other || go ? ['Cancel', other, go].filter(Boolean) : ['OK'];
  const n = buttons[await ask({ title, text: `${T(text)}\n\n${T(how)}`, buttons, main: buttons.length - 1, wide: buttons.length > 2 })];
  if (n === go && go) { if (S.canUpdate) await updateNow(next); else run('open.url', { url: u.url }); }
  return !!other && n === other;
}
// A mod this Triforge does not load is not installed: why, and what to do about it (`wants`: a newer Triforge, or its author's update).
const cannotInstall = (name, v, next) => v.wants === 'author'
  ? ask({ title: 'This mod cannot be installed', main: 0, text: `${T(`${name} ${v.version} uses modding API ${String(v.api).split('.')[0]}, which this Triforge no longer supports.`)}\n\n${T('It needs an update from its author.')}` })
  : askTriforge({ title: 'Update Triforge to install this mod', text: `${name} ${v.version} was made for a newer Triforge than yours (${S.data.launcher.version}).`, next });
// Triforge was updated for a mod: its installation goes on, once
async function goOn() {
  let n = null;
  try { n = await Bridge.call('update.next'); } catch (e) { return; }
  if (!n) return;
  if (n.offer) return afterAdd(n.offer);
  await ACTS.install({ dataset: { id: n.id, v: n.version } });
}

// What is asked before a profile is played: the mods the game will not load, then those with an update. False: not played; else what "play" is told.
const modCard = (m, note) => `<div class="umod">${m.icon ? `<img class="px" src="${esc(m.icon)}" alt="">` : '<div class="noic"></div>'}<div class="tx"><div class="hd"><b>${esc(m.name)}</b><span class="num">${esc(m.version || '')}${m.to ? ` → <em>${esc(m.to)}</em>` : ''}${m.size ? ' · ' + size(m.size) : ''}</span></div>${note}</div></div>`;
async function beforePlay(p) {
  let b;
  S.starting = true;
  try { b = await Bridge.call('play.before', { profile: p.id }); } catch (e) { return {}; }   // (never what stops a game)
  finally { S.starting = false; }
  if (!b) return {};
  let without = false;
  if (b.stuck.length) {
    const one = b.stuck.length === 1, newer = b.stuck.some(m => m.wants === 'triforge');
    const cards = b.stuck.map(m => modCard(m, `<p>${m.wants === 'triforge' ? 'Made for a newer Triforge than yours.' : 'It needs an update from its author.'}</p>`)).join('');
    const title = one ? `${b.stuck[0].name} will not load` : 'Some mods will not load', off = one ? 'Play with it off' : 'Play with them off';
    if (newer && !S.update) { try { const n = await Bridge.call('news', {}); S.update = (n && n.update) || null; S.canUpdate = !!(n && n.canUpdate); } catch (e) { /* offline */ } }
    const update = newer && S.update && !S.update.better && S.canUpdate;
    const n = await ask({ title, wide: true, buttons: ['Cancel', off, update && 'Update Triforge'].filter(Boolean), main: update ? 2 : 1, html: `<div class="umods">${cards}</div>` });
    if (n === 2) { await updateNow(); return false; }
    if (n !== 1) return false;
    without = true;
  }
  const list = b.updates;
  if (list.length) {
    const n = await ask({ title: list.length === 1 ? 'One of your mods has an update' : T(`${list.length} of your mods have updates`), wide: true, main: 2, away: null, buttons: ['Skip these versions', 'Play without updating', 'Update and play'],
      html: `<div class="umods" tabindex="0" role="group" aria-label="What is new">${list.map(m => modCard(m, `${m.wants ? '<p class="warn">Will not load until it is updated.</p>' : ''}${m.versions.length === 1 ? `<p>${notesText(newOnly(m.versions[0]))}</p>` : m.versions.map(v => `<p><b>${esc(v.version)}</b> ${notesText(newOnly(v))}</p>`).join('')}`)).join('')}</div>
        <p class="after">Playing online? Everyone needs the same versions of each mod.</p>` });
    if (n === null) return false;
    if (n === 0) await Bridge.call('mod.skip', { profile: p.id, mods: list.map(m => ({ id: m.id, version: m.to })) }).catch(() => { });
    if (n === 2) {
      progressDlg = progressDialog('Updating the mods');
      const r = await run('mod.updateAll', { profile: p.id, mods: list.map(m => m.folder) });
      progressDlg.close(); progressDlg = null;
      if (!r) return false;
      setState(r.state);
      if (r.result.problems.length && await ask({ title: r.result.done.length ? 'Updated, with problems' : 'The mods could not be updated', text: r.result.problems.join('\n'), buttons: ['Cancel', 'Play anyway'], main: 1 }) !== 1) return false;
    }
    if (list.some(m => m.wants)) without = true;   // (played with one of them still not loading)
  }
  return without ? { without } : {};
}
// (many authors tell their older versions again after the new one, "1.2: … 1.1: …" or "New in 1.1: …": only what is said of that one)
function newOnly(v) {
  const t = v.changes.trim().replace(/^v?\d+\.\d+(\.\d+)?( \([^)]*\))?: +/, ''), older = t.search(/\s(New in )?\d+\.\d+(\.\d+)?( \([^)]*\))?: /);
  const said = (older > 0 ? t.slice(0, older) : t).trim();
  return said.charAt(0).toUpperCase() + said.slice(1);
}

// at the start: a version just installed is said; a new one is offered, once
async function tellUpdate() {
  const L = S.data && S.data.launcher;
  if (!L) return;
  if (L.updated) toast(`✓ Triforge ${L.version} is installed`);
  if (!S.update || !S.canUpdate) return;
  const told = S.update.version + (S.update.better ? ' 64' : '');
  if (L.updateTold === told) return;
  Bridge.call('launcher.set', { key: 'updateTold', value: told }).catch(() => { });
  if (await ask({ title: S.update.better ? 'There is a better Triforge for this computer' : `Triforge ${S.update.version} is available`, buttons: ['Later', S.update.better ? 'Get it' : 'Update now'], main: 1,
    text: (S.update.better ? 'You have the Triforge made for old 32-bit computers. Yours can run the 64-bit one: faster, and with room for more mods.\n\n'
      : S.update.notes ? S.update.notes + '\n\n' : '') + 'Your profiles, game files and mods stay as they are.' }) === 1) await updateNow();
}

// the folder chosen for the profiles is not there: said in their place, on Home and on the Profiles page
const foldersGone = () => `<div class="panel estate"><b>Your profiles' folder cannot be found.</b>
      <p class="muted">${esc(S.data.launcher.profilesFolder)}</p><p class="muted">Is the drive plugged in, or your cloud drive started? Nothing is lost: your profiles are still in that folder.</p>
      <div class="es-b"><button class="btn gold" data-act="profAgain">Try again</button><button class="btn" data-act="profFolder">Choose another folder…</button><button class="btn" data-act="profOwn">Use this computer's folder</button></div></div>`;

function home() {
  const P = selected();
  if (S.data.launcher.profilesMissing) return `<section class="screen mymods">${foldersGone()}</section>`;
  if (!P)
    return `<section class="screen home"><div class="noprof panel"><img class="logo" src="${LOGO}" alt="">
      <h2>No profile yet</h2><p class="muted">A profile holds its own mods, game files and options. Make one to play.</p>
      <button class="btn gold" data-act="new">+ New profile</button></div></section>`;
  const pick = `<div class="ppickwrap"><button class="ppick" data-act="pick" aria-haspopup="true" aria-expanded="${!!S.menuOpen}">${onMods(P).length ? icons(onMods(P), 4) : `<img src="${LOGO}" style="height:22px" alt="">`}
      <span class="pp-t"><span class="k">Profile</span><span class="n">${esc(P.name)}</span></span>${I.down}</button>
      ${S.menuOpen ? `<div class="menu">${S.data.profiles.map(p => `<button data-act="choose" data-p="${esc(p.id)}" class="${p.id === P.id ? 'on' : ''}">${esc(p.name)}<span class="muted" style="margin-left:auto;font-size:12px">${plural(onMods(p).length, 'mod')}</span></button>`).join('')}</div>` : ''}</div>`;
  const cards = S.data.profiles.map(p => `<div class="pcard" role="button" tabindex="0" data-go="profile" data-p="${esc(p.id)}"><div class="band" style="${band(p)}">${coverStill(p) ? `<img class="still" src="${coverStill(p)}" alt="">` : ''}${p.id === P.id ? '<span class="selb">▶ Selected</span>' : ''}${icons(onMods(p), 5)}</div>
      <div class="nm">${esc(p.name)}</div><div class="sub">${p.frames > 0 ? time(p.frames) + ' · ' : ''}${plural(filesOf(p).length, 'file')} · ${plural(onMods(p).length, 'mod')}</div></div>`).join('');
  const shown = (S.news || []).slice(0, S.allNews ? undefined : 5);
  const item = n => `<div class="k">${esc(n.kind || 'News')} · ${esc(newsDate(n.date))}</div><div class="t">${esc(n.title)}</div><div class="d">${esc(n.text || '')}</div>`;
  const folds = n => `<div class="itf${newsOpen(n) ? ' open' : ''}"><button class="it" data-act="newsFold" data-n="${esc(n.title)}" aria-expanded="${newsOpen(n)}"><span class="k">${esc(n.kind || 'News')} · ${esc(newsDate(n.date))}</span><span class="t">${esc(n.title)}</span><span class="d">${esc(n.lead || '')}</span>${I.down}</button>${newsOpen(n) ? newsMore(n) : ''}</div>`;
  const news = S.news === null ? '<div class="empty" role="status">Reading the news…</div>'
    : S.news.length ? shown.map(n => newsLists(n).length ? folds(n) : n.link ? `<button class="it lnk" data-act="url" data-u="${esc(n.link)}">${item(n)}</button>` : `<div class="it" tabindex="-1">${item(n)}</div>`).join('')
      + (shown.length < S.news.length ? '<button class="older" data-act="allNews">Older news</button>' : '')
    : `<div class="empty">No news for now.<br><button class="link under" data-act="url" data-u="${esc(S.data.launcher.links.github)}">See the project's page</button></div>`;
  return `<section class="screen home"><div class="hero">${clipCanvas(P, 'herobg')}<div class="heroshade"></div><div class="htxt"><div class="hello">${T(greeting())} ✦</div><h1 class="htitle">Ready for another adventure?</h1>${pick}
      ${playButton(P)}<div class="cont">${continueLine(P)}</div></div></div>
    <div class="grid"><div><h3 class="sec" aria-level="2">Your profiles</h3><div class="profiles">${cards}<button class="pnew" data-act="new" aria-label="New profile" title="New profile">+</button></div></div>
      <div><h3 class="sec" aria-level="2">News</h3>${updateLine()}<div class="panel news">${news}</div></div></div></section>`;
}

// A news: what it is, its title, one sentence ("lead"), then what is new, what is fixed and the thanks as short lists, folded but
// for the newest. A news with no lists (or read by a launcher that does not know them) is its text.
const newsLists = n => [['New', n.new], ['Better', n.better], ['Fixed', n.fixed]].filter(([, l]) => Array.isArray(l) && l.length);
const newsOpen = n => S.newsOpen[n.title] ?? n === (S.news || [])[0];
function newsMore(n) {
  return `<div class="nl">${newsLists(n).map(([h, l]) => `<h4>${h}</h4><ul>${l.map(x => `<li>${esc(x)}</li>`).join('')}</ul>`).join('')}${n.thanks ? `<p class="nth">${esc(n.thanks)}</p>` : ''}${
    n.link ? `<button class="link under" data-act="url" data-u="${esc(n.link)}">Read more</button>` : ''}</div>`;
}

// the home page's greeting, by the hour (a version made to be tried says so instead)
function greeting() { const h = new Date().getHours(), trial = S.data.launcher.trial; return trial ? 'Trial version ' + esc(trial) : h < 5 ? 'Good night' : h < 12 ? 'Good morning' : h < 18 ? 'Good afternoon' : 'Good evening'; }

const newsDate = d => { const t = new Date(d + 'T12:00:00'); return isNaN(t) ? (d || '') : dayMonth(t, t.getFullYear()); };

// ---- profiles
function profiles() {
  const cards = S.data.profiles.map(p => {
    const note = (p.notes || '').split('\n').map(l => l.trim()).find(l => l);
    return `<div class="plc panel" data-go="profile" data-p="${esc(p.id)}"><div class="band" style="${band(p)}">${coverStill(p) ? `<img class="still" src="${coverStill(p)}" alt="">` : ''}${p.id === S.data.selected ? '<span class="selb">▶ Selected</span>' : ''}${icons(onMods(p), 6)}</div>
      <div class="pb"><div class="t"><button class="nm" data-go="profile" data-p="${esc(p.id)}">${esc(p.name)}</button><button class="ib red" data-act="delete" data-p="${esc(p.id)}" data-tip="Delete this profile">${I.trash}</button><button class="ib goldbg" data-act="play" data-p="${esc(p.id)}" data-tip="Play this profile" ${!S.data.game || S.data.playing ? 'disabled' : ''}>${I.play}</button></div>
        <div class="meta2">${p.frames > 0 ? '⏱ ' + time(p.frames) + ' · ' : ''}${plural(filesOf(p).length, 'game file')} · ${plural(onMods(p).length, 'mod')}</div>
        <div class="nt ${note ? '' : 'none'}">${note ? `“${esc(note)}”` : 'No notes yet.'}</div></div></div>`;
  }).join('');
  const none = S.data.profiles.length ? '' : '<p class="muted" style="margin-top:14px">No profile yet. A profile holds its own mods, game files and options: make one to play.</p>';
  const coming = S.data.launcher.profilesComing;
  if (S.data.launcher.profilesMissing) return `<section class="screen mymods"><div class="head"><h1>Profiles</h1></div>${foldersGone()}</section>`;
  return `<section class="screen plist"><div class="head"><h1>Profiles</h1><div class="htools"><button class="btn" data-act="importProfile">Import a profile</button><button class="btn gold" data-act="new">+ New profile</button></div></div>
    ${coming ? `<div class="notice" role="status">${coming === 1 ? 'One more profile is' : `${coming} more profiles are`} still coming from your other computer.</div>` : none}<div class="pgrid2">${cards}<button class="plc new" data-act="new"><div aria-hidden="true">+</div><span>New profile</span></button></div></section>`;
}

// ---- a profile (its picture, then one bar for what is done with it, then its tabs)
function hearts(full, max) {
  let h = '';
  for (let i = 0; i < max; i++) h += `<span style="color:${i < full ? '#ff5d6c' : '#ffffff40'}">${I.heart}</span>`;
  return `<div class="hearts">${h}</div>`;
}

// a version's flag, by its language (the GoodSNES versions)
const FLAGS = {
  us: '<rect width="30" height="20" fill="#b22234"/><path d="M0 3h30M0 6h30M0 9h30M0 12h30M0 15h30M0 18h30" stroke="#fff" stroke-width="1.5"/><rect width="13" height="10.5" fill="#3c3b6e"/>',
  ja: '<rect width="30" height="20" fill="#fff"/><circle cx="15" cy="10" r="5.5" fill="#bc002d"/>',
  en: '<rect width="30" height="20" fill="#003399"/><circle cx="15" cy="10" r="5.5" fill="none" stroke="#ffcc00" stroke-width="1.2" stroke-dasharray="1.2 1.68"/>',
  fr: '<rect width="30" height="20" fill="#fff"/><rect width="10" height="20" fill="#2b4ea8"/><rect x="20" width="10" height="20" fill="#d4313d"/>',
  de: '<rect width="30" height="20" fill="#ffce00"/><rect width="30" height="13.3" fill="#dd0000"/><rect width="30" height="6.7" fill="#000"/>',
  'fr-c': '<rect width="30" height="20" fill="#fff"/><rect width="7.5" height="20" fill="#d52b1e"/><rect x="22.5" width="7.5" height="20" fill="#d52b1e"/><path d="M15 4.5 16.4 8l2.6-1-1 4h-6l-1-4 2.6 1z" fill="#d52b1e"/>',
};
// a hack's: the two worlds, one over the other
FLAGS.pw = '<rect width="30" height="20" fill="#2b4ea8"/><path d="M30 0v20H0z" fill="#dfeaf7"/><path d="M15 3.5 22 15.5H8z" fill="#8f7ad6"/>';
FLAGS.pr = '<rect width="30" height="20" fill="#2f7a55"/><path d="M30 0v20H0z" fill="#dff5e8"/><path d="M15 3.5 22 15.5H8z" fill="#8f7ad6"/>';   // (Parallel Remodel: the easier form of it)
const flag = lang => `<svg class="flag" viewBox="0 0 30 20" aria-hidden="true">${FLAGS[lang] || FLAGS.us}</svg>`;

// the game data a profile plays: its own, the last one chosen; a list to change it
function dataSelect(p) {
  const roms = S.data.roms, cur = p.rom ? roms.find(r => r.sha1 === p.rom.sha1) : null;
  const list = S.dataMenu ? `<div class="menu pf-menu">${roms.map(r => `<button data-act="dataChoose" data-r="${esc(r.sha1)}" class="${cur && cur.sha1 === r.sha1 ? 'on' : ''}">${flag(r.language)}<span style="flex:1">${esc(r.name)}</span><span class="muted" style="font-size:12px">${esc(r.label)}</span></button>`).join('')}
      <hr><button data-act="dataAdd">+ Add game data…</button><button data-act="dataShared">Add a shared game…</button></div>` : '';
  return `<div class="pf-selwrap"><button class="pf-select" data-act="dataMenu" aria-haspopup="true" aria-expanded="${!!S.dataMenu}" title="The game this profile plays, made from your ROM" ${S.data.playing ? 'disabled' : ''}>${cur ? flag(cur.language) : `<span class="flag nof"></span>`}
      <span class="t"><span class="k">Game data</span><span class="v">${cur ? esc(cur.name) : 'Choose…'}</span></span>${I.down}</button>${list}</div>`;
}

// the game files as cards: the one played last first
function fileCards(p) {
  const files = p.files.map((f, i) => ({ f, slot: i + 1 }));
  const last = filesOf(p).filter(f => f.lastPlayed).sort((a, b) => b.lastPlayed.localeCompare(a.lastPlayed))[0];
  if (last) files.sort((a, b) => (b.f === last) - (a.f === last));
  return files.map(({ f, slot }) => {
    if (!f) return `<div class="pf-file empty"><div class="no">File ${slot}</div><div>Empty</div></div>`;
    const marks = [...Array(3)].map((_, i) => `<span class="${i < f.pendants ? 'p' : ''}"></span>`).join('')
      + (f.crystals || f.pendants === 3 ? [...Array(7)].map((_, i) => `<span class="${i < f.crystals ? 'c' : ''}"></span>`).join('') : '');
    const meta = [f.frames > 0 ? time(f.frames) : null, f.place].filter(Boolean).map(esc).join(' · ');
    return `<div class="pf-file ${f === last ? 'last' : ''}">${f === last ? '<span class="tag">Last played</span>' : ''}<div class="no">File ${slot}</div>
      <div class="nm">${esc(fileName(f))}</div>${hearts(f.hearts, f.max)}<div class="marks">${marks}</div>${meta ? `<div class="meta">${meta}</div>` : ''}</div>`;
  }).join('');
}

function modsSummary(p) {
  const on = onMods(p), off = p.mods.length - on.length;
  if (!p.mods.length) return `<p class="muted" style="font-size:13px">No mod: the original game, as it was.</p><div class="mtab-add"><button class="btn" data-go="browse">Browse mods</button></div>`;
  const rows = on.slice(0, 3).map(m => `<div class="pf-msum">${m.icon ? `<img class="px" src="${esc(m.icon)}" alt="">` : '<div class="noic"></div>'}<span style="flex:1">${esc(m.name)}</span>${m.loads === false ? '<span class="chip warn">Will not load</span>' : m.update ? '<span class="chip gold">Update</span>' : ''}</div>`).join('');
  const more = [on.length > 3 ? `+ ${on.length - 3} more` : null, off ? `${off} turned off` : null].filter(Boolean).join(' · ');
  return rows + (more ? `<div class="muted" style="font-size:12px;margin-top:4px">${more}</div>` : '');
}

function overview(p) {
  const A = p.achievements;
  const recent = A.recent.map(a => `<div>${TRI(true)}<span>${esc(a.name)}</span><span class="muted">· ${when(a.at).replace(/ \d\d:\d\d$/, '')}</span></div>`).join('');
  const copies = p.copies;
  const pics = p.moments.length
    ? `<div class="covers">${p.moments.map(m => `<button class="cov ${m.scene === p.cover ? 'on' : ''}" data-act="cover" data-s="${esc(m.scene)}" title="${esc(SCENES[m.scene] || m.scene)}"><img src="${m.still}" alt=""><span>${esc(SCENES[m.scene] || m.scene)}</span></button>`).join('')}</div>`
    : '<p class="muted" style="font-size:12px">Play this profile to get pictures of it.</p>';
  return `<div class="pgrid"><div class="col">
      <div class="panel"><h3 class="sec" aria-level="2">Game files</h3><div class="pf-files">${fileCards(p)}</div></div>
      <div class="panel note"><h3 class="sec" aria-level="2">My notes <span class="saved" id="saved" style="margin-left:auto">✓ Saved</span></h3><textarea id="notes" aria-label="My notes" spellcheck="false" placeholder="Anything you want to remember: where you are, what's next, a seed to try...">${esc(p.notes)}</textarea></div>
    </div><div class="col">
      <div class="panel"><h3 class="sec" aria-level="2">Achievements<button class="link" data-act="ptab" data-t="achievements" style="margin-left:auto">See all</button></h3>
        ${A.total ? `<div class="pf-ach">${ring(A.done, A.total, 64)}<div class="pf-recent">${recent || '<div class="muted">None yet: play this profile.</div>'}</div></div>` : '<p class="muted" style="font-size:13px">None yet: play this profile.</p>'}</div>
      <div class="panel"><h3 class="sec" aria-level="2">Mods<button class="link" data-act="ptab" data-t="mods" style="margin-left:auto">Manage</button></h3>${modsSummary(p)}</div>
      <div class="panel"><h3 class="sec" aria-level="2">Picture</h3>${pics}</div>
      <div class="panel pf-bk"><div style="flex:1"><h3 class="sec" aria-level="2" style="margin:0">Backups</h3><div class="muted" style="font-size:12.5px">${copies.length ? `Last copy ${when(copies[0].at)} · ${plural(copies.length, 'copy', 'copies')} kept` : 'No copy yet.'}</div></div>
        ${copies.length ? '<button class="btn" data-act="backup.restore">Bring one back</button>' : ''}</div>
    </div></div>`;
}

function modsTab(p) {
  const q = (S.pmodSearch || '').trim().toLowerCase();
  const list = p.mods.filter(m => !q || (m.name + ' ' + (m.author || '') + ' ' + (m.description || '')).toLowerCase().includes(q));
  const updates = p.mods.filter(m => m.update).length;
  const bad = p.mods.filter(m => !m.off && m.loads === false);
  const rows = list.map(m => `<div class="pf-mrow ${m.off ? 'off' : ''}">${m.icon ? `<img class="ic px" src="${esc(m.icon)}" alt="">` : '<div class="ic noic"></div>'}
      <div style="min-width:0"><div class="nm">${esc(m.name)}${m.author ? ` <span class="au">by ${esc(m.author)}</span>` : ''}</div>${m.description ? `<div class="ds">${esc(m.description)}</div>` : ''}
        ${m.loads === false || m.kept || m.offWith ? `<div class="fl">${m.loads === false ? notFor(m) : ''}${offWith(m)}${m.kept ? `<span class="chip" title="No update is offered for it. Install its last version from its page to follow updates again.">Kept at ${esc(m.version || '')}</span>` : ''}</div>` : ''}</div>
      <div class="ver num">${esc(m.version || '—')}${m.update ? `<span class="up">Update available: ${esc(m.update)}</span><button class="link under" data-act="modNews" data-m="${esc(m.folder)}">What is new</button>` : ''}</div>
      <button class="tgl ${m.off ? '' : 'on'}" role="switch" aria-checked="${!m.off}" aria-label="${esc(m.name)}" data-act="mod.toggle" data-m="${esc(m.folder)}" data-tip="${m.off ? 'Turn on' : 'Turn off (it stays in the profile)'}"></button>
      <div class="acts2">${m.update ? `<button class="btn sm gold" data-act="mod.update" data-m="${esc(m.folder)}">Update</button>` : ''}
        <button class="ib" data-act="openMod" data-id="${esc(m.id)}" data-tip="Its page">${I.eye}</button>
        <button class="ib red" data-act="mod.remove" data-m="${esc(m.folder)}" data-tip="Remove from this profile">${I.trash}</button></div></div>`).join('');
  const empty = p.mods.length ? '<p class="muted" style="padding:10px 4px">None by that name.</p>'
    : `<div class="panel estate"><b>No mod in this profile.</b><p class="muted">It plays the original game, as it was. Find mods in Browse, or install one you already have from My mods.</p>
        <div class="es-b"><button class="btn gold" data-go="browse">Browse mods</button><button class="btn" data-go="mods">My mods</button></div></div>`;
  const warn = badMods(bad);
  return `<div class="pf-mtools"><input type="text" id="pmodsearch" aria-label="Search this profile's mods" placeholder="Search this profile's mods…" value="${esc(S.pmodSearch || '')}"><span style="flex:1"></span>
      ${updates ? `<button class="btn" data-act="modsUpdateAll">Update all (${updates})</button>` : ''}<button class="btn" data-go="browse">Browse</button><button class="btn gold" data-go="mods">+ Add mods</button></div>
    ${warn}<div class="pf-mlist">${rows || empty}</div>`;
}

// (a phone shows the app's files in its Files app)
const folderWords = () => ({ windows: 'Open the folder', macos: 'Show in Finder', android: 'Show in Files' }[S.data.launcher.system] || 'Open the folder');
function profile(p) {
  const mods = p.mods, on = mods.filter(m => !m.off).length, updates = mods.filter(m => m.update).length;
  const A = p.achievements;
  const chips = [p.frames > 0 ? T(`⏱ ${time(p.frames)} played`) : null, playedAt(p) ? T(`Last played ${when(playedAt(p))}`) : 'Never played',
    A.total ? T(`${A.done} / ${A.total} achievements`) : null].filter(Boolean);
  const tab = ['mods', 'achievements', 'options'].includes(S.ptab) ? S.ptab : 'overview';
  const tabBtn = (t, label, count, gold) => `<button role="tab" aria-selected="${tab === t}" data-act="ptab" data-t="${t}" class="${tab === t ? 'on' : ''}">${label}${count != null ? ` <span class="count ${gold ? 'up' : ''}">${count}</span>` : ''}</button>`;
  const more = S.moreOpen ? `<div class="menu pf-menu right">
      <button data-act="duplicate">Duplicate</button><button data-act="share">Share…</button>
      <button data-act="saves.export">Export the game files…</button><button data-act="saves.import">Import game files…</button>
      <button data-act="folder">${folderWords()}</button><button data-act="steam">Play it from Steam…</button><hr><button class="red" data-act="delete">Delete this profile…</button></div>` : '';
  const body = tab === 'options' ? `<div class="popts">${optionsOf(p)}</div>` : tab === 'achievements' ? `<div class="popts">${achievementsOf(p)}</div>`
    : tab === 'mods' ? `<div class="popts">${modsTab(p)}</div>` : overview(p);
  return `<section class="screen prof">${backButton()}<div class="phero">${p.cover ? clipCanvas(p, 'herobg') : `<div class="bgband" style="${band(p)}"></div>`}<div class="shade"></div>
      <div class="pin"><h1><span>${esc(p.name)}</span><button class="ib" data-act="rename" data-tip="Rename">${I.pen}</button></h1>
        <div class="stats">${chips.map(s => `<span class="chip dark">${esc(s)}</span>`).join('')}</div></div></div>
    <div class="pf-bar">${dataSelect(p)}${playButton(p)}<div class="cont">${continueLine(p, false)}</div><span style="flex:1"></span>
      <button class="btn" data-act="backup.make">Back up</button><div class="pf-more"><button class="btn" data-act="moreMenu" aria-haspopup="true" aria-expanded="${!!S.moreOpen}">More ${I.down}</button>${more}</div></div>
    <div class="ptabbar" role="tablist" aria-label="This profile">${tabBtn('overview', 'Overview')}${tabBtn('mods', 'Mods', mods.length ? `${on}${updates ? ` · ${plural(updates, 'update')}` : ''}` : null, updates > 0)}${tabBtn('achievements', 'Achievements', A.total ? `${A.done} / ${A.total}` : null)}${tabBtn('options', 'Game options')}
      <span class="saved ${S.optSaved ? 'on' : ''}" id="optsaved" style="margin-left:auto;font-size:12px">✓ Saved</span></div>
    <div role="tabpanel">${body}</div></section>`;
}

// ---- achievements (the game's own and the mods', each profile's game files)
const TRI = (on) => `<svg class="tri" viewBox="0 0 40 36" aria-hidden="true"><path d="M20 1 29.5 17.5h-19L20 1Z" fill="${on ? '#f2c17d' : '#ffffff26'}"/><path d="M10.5 18 20 34.5H1L10.5 18Zm19 0L39 34.5H20L29.5 18Z" fill="${on ? '#d4935a' : '#ffffff1a'}"/></svg>`;
function ring(done, total, size = 52) {
  const p = total ? Math.round(done / total * 100) : 0;
  return `<div class="ring" style="--p:${p};width:${size}px;height:${size}px"><span>${p}%</span></div>`;
}
async function loadAch(id) {
  if (!id) return;
  S.achFor = id; S.ach = null;
  try { S.ach = await Bridge.call('achievements', { profile: id }); } catch (e) { S.ach = { error: e.message }; }
  if (S.page === 'profile' && S.ptab === 'achievements' && S.achFor === id) { render(); toTabs(); }
}
// a tab chosen on a profile's page: its content comes into view, also when it was read since
function toTabs(chosen) {
  if (chosen) S.toTabs = S.profile + S.ptab;
  if (S.toTabs !== S.profile + S.ptab) return;
  document.querySelector('.main')?.scrollTo(0, 260);
  if (!document.querySelector('.prof .loading')) S.toTabs = null;
}
function achievementsOf(p) {
  const id = p.id;
  if (S.achFor !== id) setTimeout(() => loadAch(id));
  const A = S.ach;
  if (!A || S.achFor !== id) return `<div class="loading" role="status">Reading the achievements…</div>`;
  if (A.error) return `<div class="panel" style="padding:20px">${esc(A.error)}</div>`;
  if (!A.list.length) return `<div class="panel estate"><b>No achievement yet.</b><p class="muted">The game lists them the first time this profile is played: press Play, then come back.</p></div>`;
  const done = A.list.filter(a => a.at).length;
  const src = A.sources.find(s => s.id === S.achSource) ? S.achSource : null;
  const cards = A.sources.map(s => `<button class="panel scard ${s.id === src ? 'on' : ''}" aria-pressed="${s.id === src}" data-act="achSource" data-s="${esc(s.id)}"><div style="flex:1;min-width:0;text-align:left"><div style="font-weight:700;font-size:13.5px">${esc(s.name)}</div>
      <div class="muted" style="font-size:12px">${s.done} / ${s.total}</div><div class="bar"><i style="width:${s.total ? s.done / s.total * 100 : 0}%"></i></div></div></button>`).join('');
  let list = A.list.filter(a => (!src || a.source === src) && (S.achShow === 'all' || (S.achShow === 'done' ? a.at : !a.at)));
  list.sort((x, y) => (y.at ? 1 : 0) - (x.at ? 1 : 0) || (y.at || '').localeCompare(x.at || ''));
  const rows = list.map(a => {
    const secret = a.hidden && !a.at;
    const right = a.at ? `<span class="chip gold">${a.clean ? '★ ' : ''}${when(a.at).replace(/ \d\d:\d\d$/, '')}</span>`
      : a.goal ? `<span class="prog"><span class="muted">${a.progress} / ${a.goal}</span><span class="bar"><i style="width:${Math.min(100, a.progress / a.goal * 100)}%"></i></span></span>` : '<span class="chip">Locked</span>';
    return `<div class="arow ${a.at ? '' : 'lock'}">${TRI(!!a.at)}<div style="min-width:0"><div class="n">${secret ? '???' : esc(a.name)}</div><div class="d">${secret ? 'A secret, until it is earned.' : esc(a.description || '')}${a.files.length && a.at ? ` · file ${a.files.join(', ')}` : ''}</div></div>${right}</div>`;
  }).join('') || '<p class="muted" style="padding:10px 4px">None here.</p>';
  const show = [['all', 'All'], ['done', 'Earned'], ['todo', 'To earn']].map(([k, t]) => `<button class="fchip ${S.achShow === k ? 'on' : ''}" aria-pressed="${S.achShow === k}" data-act="achShow" data-f="${k}">${t}</button>`).join('');
  return `<div class="atop"><div class="panel abig">${ring(done, A.list.length, 96)}<div><div style="font-size:20px;font-weight:700">${done} of ${A.list.length}</div><div class="muted" style="font-size:12.5px">${A.sources.length > 1 ? plural(A.sources.length - 1, 'mod') + ' and the original game' : 'The original game'}</div>
      <div class="muted" style="font-size:11.5px;margin-top:6px">★ earned without save states or turbo</div></div></div><div class="scards">${cards}</div></div>
    <div class="fchips">${show}${src ? `<button class="fchip" data-act="achSource" data-s="">× ${esc(A.sources.find(s => s.id === src).name)}</button>` : ''}</div>
    <div class="alist">${rows}</div>`;
}

// ---- the mods of this computer
async function loadMods() {
  try { S.mods = await Bridge.call('mods.list'); } catch (e) { toast(e.message, true); }
  if (S.page === 'mods') { S.keepScroll = true; render(); }
}
async function loadMod(id) {
  S.mod = null;
  try { S.mod = await Bridge.call('mod.details', { id }); } catch (e) { S.mod = { error: e.message }; }
  if (S.page === 'mod' && S.modId === id) render();
}

function myMods() {
  const head = `<div class="head"><h1>My mods</h1><div class="htools"><input type="text" id="modsearch" aria-label="Search my mods" placeholder="Search…" value="${esc(S.modSearch)}">
      <button class="btn" data-go="browse">Browse</button><button class="btn gold" data-act="addMods">+ Add a .tfmod</button></div></div>
`;
  if (!S.mods) return `<section class="screen mymods">${head}<div class="loading" role="status">Reading the mods…</div></section>`;
  const hasUpdate = m => !!m.newer || m.profiles.some(p => p.update);
  const updates = S.mods.filter(hasUpdate).length;
  const q = S.modSearch.trim().toLowerCase();
  const list = S.mods.filter(m => (S.modFilter === 'all' || (S.modFilter === 'updates' && hasUpdate(m)))
    && (!q || (m.name + ' ' + (m.author || '') + ' ' + (m.tags || []).join(' ') + ' ' + (m.description || '')).toLowerCase().includes(q)));
  const chips = [['all', `All · ${S.mods.length}`], ['updates', `Updates · ${updates}`]]
    .map(([k, t]) => `<button class="fchip ${S.modFilter === k ? 'on' : ''}" aria-pressed="${S.modFilter === k}" data-act="modFilter" data-f="${k}">${t}</button>`).join('');
  const rows = list.map(m => {
    const prof = m.profiles.length
      ? m.profiles.map(p => `<span class="chip ${p.update ? 'gold' : p.off ? '' : 'teal'}" title="${esc(p.name)}: ${esc(p.version || '')}${p.off ? ' (off)' : ''}${p.update ? `, update available: ${esc(p.update)}` : ''}${p.kept ? ', kept at this version' : ''}">${esc(p.name)}${p.update ? ' · update' : p.off ? ' · off' : ''}</span>`).join('')
      : '<span class="muted" style="font-size:12px">In no profile</span>';
    const marks = [m.loads === false ? notFor(m) : '', m.newer ? `<span class="chip gold">Update available: ${esc(m.newer)}</span>` : '',
      m.origin ? `<span class="chip">${ORIGINS[m.origin] || ''}</span>` : !m.inLibrary ? '<span class="chip">Built here</span>' : ''].join('');
    return `<div class="mrow2 panel" data-act="openMod" data-id="${esc(m.id)}">${m.icon ? `<img class="px" src="${esc(m.icon)}" alt="">` : '<div class="noic"></div>'}
      <div class="mi"><div class="nm"><button class="nmb" data-act="openMod" data-id="${esc(m.id)}">${esc(m.name)}</button> <span class="muted ver">${esc(m.version || '')}</span></div><div class="au">${m.author ? 'by ' + esc(m.author) : ''}</div>
        ${m.description ? `<div class="ds">${esc(m.description)}</div>` : ''}<div class="fl">${marks}</div></div>
      <div class="mp">${prof}</div>
      <div class="ma">${m.inLibrary ? `<button class="btn gold" data-act="install" data-id="${esc(m.id)}">Install…</button>` : ''}</div></div>`;
  }).join('');
  const empty = S.mods.length ? '<p class="muted" role="status" style="padding:20px 4px">None by that name.</p>'
    : `<div class="panel estate"><b>No mod yet.</b><p class="muted">Find mods in Browse. If you already have a .tfmod file, add it with “Add a .tfmod” or drop it on this window.</p>
        <div class="es-b"><button class="btn gold" data-go="browse">Browse mods</button></div></div>`;
  return `<section class="screen mymods">${head}<div class="fchips">${chips}</div><div class="mlist">${rows || empty}</div></section>`;
}

// What the versions of a mod bring, the newest first: those a player does not have yet (up to the one they are offered)...
const newsSince = (m, have, upTo) => (m.versions || []).filter(v => v.changes && v.loads !== false && cmpVersion(v.version, have) > 0 && cmpVersion(v.version, upTo) <= 0);
// (many authors tell their versions one after the other, "1.2: … 1.1: …", in one go: each on its own line)
const notesText = t => esc(t.replace(/(\S) +(?=\d+\.\d+(?:\.\d+)?: )/g, '$1\n'));
const newsList = list => list.map(v => `<div class="vnew"><div class="vh"><b>${esc(v.version)}</b>${v.date ? `<small>${esc(newsDate(v.date))}</small>` : ''}</div><div class="changes selectable">${notesText(v.changes)}</div></div>`).join('');
// ...and on its page, else, the version shown (a mod's very first one has nothing new)
function modNews(m, newer) {
  const list = newer ? newsSince(m, m.version, newer) : (m.versions || []).length > 1 ? m.versions.filter(v => v.changes && cmpVersion(v.version, m.version) === 0) : [];
  return list.length ? newsList(list) : '';
}

// a mod's page: the library's or a profile's mod, or one the catalogue lists (its pictures then asked one by one)
function modPage() {
  const m = S.mod;
  if (!m) return `<section class="screen mpage">${backButton()}<div class="loading" role="status">Reading the mod…</div></section>`;
  if (m.error) return `<section class="screen soon">${backButton()}<h1>This mod</h1><p class="muted">${esc(m.error)}</p></section>`;
  const tags = (m.tags || []).map(t => `<span class="chip">${esc(t)}</span>`).join('');
  const needs = m.needs && m.needs.length ? m.needs.map(n => `${esc(n.name)}${n.min ? ' ' + esc(n.min) + ' or newer' : ''}${n.inLibrary ? '' : n.inCatalogue ? ' <span class="muted">(installed with it)</span>' : ' <span class="accent">(not in the catalogue)</span>'}`).join(', ') : 'No other mod';
  const web = u => `<button class="link under" data-act="url" data-u="${esc(u)}">${esc(u.replace(/^https?:\/\//, '').replace(/\/$/, ''))}</button>`;
  const newer = m.inLibrary && m.latest && cmpVersion(m.latest, m.version) > 0 ? m.latest : null;
  const about = `<div class="panel side"><h4 aria-level="2">About</h4><dl class="kv"><dt>Version</dt><dd>${esc(m.version || '—')}</dd>
      ${m.author ? `<dt>Author</dt><dd>${esc(m.author)}</dd>` : ''}
      <dt>Needs</dt><dd>${needs}</dd>
      ${m.license ? `<dt>License</dt><dd>${esc(m.license)}</dd>` : ''}
      ${m.bytes ? `<dt>Size</dt><dd>${size(m.bytes)}</dd>` : ''}
      ${m.downloads ? `<dt>Downloads</dt><dd>${count(m.downloads)}</dd>` : ''}
      ${m.website ? `<dt>Website</dt><dd>${web(m.website)}</dd>` : ''}
      ${m.repository ? `<dt>Source</dt><dd>${web(m.repository)}</dd>` : ''}
      ${m.inCatalogue || m.origin ? `<dt>Comes from</dt><dd>${m.inLibrary ? (ORIGINS[m.origin] || '') : 'The catalogue'}</dd>` : ''}</dl>
      ${m.inCatalogue ? '<p class="muted trust">A mod is a program. The catalogue lists what authors publish; it does not check their code. Install mods from people you trust.</p>' : ''}
      ${m.inLibrary ? '<button class="dangerlink" data-act="libRemove" style="margin-top:14px">Remove from the library…</button>' : ''}</div>`;
  const tab = m.builtHere ? 'overview' : ['versions'].includes(S.modTab) ? S.modTab : 'overview';
  const news = tab === 'overview' ? modNews(m, newer) : '';
  const vrows = (m.versions || []).map(v => `<div class="vrow"><div class="vh"><b>${esc(v.version)}</b>${v.date ? `<span class="muted">${esc(newsDate(v.date))}</span>` : ''}${v.size ? `<span class="muted">${size(v.size)}</span>` : ''}
        ${v.loads === false ? notFor(v) : ''}${v.inLibrary ? '<span class="chip teal">In your library</span>' : ''}${!v.inCatalogue ? '<span class="chip">Not in the catalogue</span>' : ''}
        <span style="flex:1"></span>${v.inLibrary || v.inCatalogue ? `<button class="btn sm" data-act="install" data-id="${esc(m.id)}" data-v="${esc(v.version)}">Install ${esc(v.version)}…</button>` : ''}</div>
      ${v.changes ? `<div class="changes selectable" tabindex="0" role="group" aria-label="What is new in ${esc(v.version)}">${notesText(v.changes)}</div>` : ''}</div>`).join('');
  let body;
  if (m.builtHere) body = `<p class="muted">This mod was built on this computer: it has no package, so there is nothing more to show.</p>`;
  else if (tab === 'versions') body = vrows ? `<p class="muted" style="font-size:13px;margin-bottom:12px">Installing an older version keeps a profile at that version: useful to join a multiplayer game that plays it.</p><div class="vlist">${vrows}</div>` : '<p class="muted">No notes about its versions.</p>';
  else body = `${badMod(m, newer)}
      ${news ? `<div class="panel mnews" tabindex="0" role="group" aria-label="What is new"><h4 aria-level="2">What is new</h4>${news}</div>` : ''}
      ${m.description ? `<p class="desc selectable">${esc(m.description)}</p>` : ''}
      ${m.screenshots.length ? `<div class="gal">${m.screenshots.map((s, i) => `<button class="shot" data-act="zoom" data-i="${i}" aria-label="Picture ${i + 1}, bigger"><img src="${s}" alt=""></button>`).join('')}</div>` : m.remote && m.remote.screenshots ? '<div class="gal" id="rgal"></div>' : '<p class="muted" style="font-size:13px">No pictures.</p>'}`;
  const canInstall = m.inLibrary || m.inCatalogue;
  const label = !m.inLibrary ? 'Install…' : newer ? `Install ${newer}…` : 'Install…';
  return `<section class="screen mpage">${backButton()}<div class="top">${m.banner ? `<img class="b px" id="mbanner" src="${m.banner}" alt="">` : `<div class="b nob" id="mbanner"></div>`}<div class="shade"></div>
      <div class="id">${m.icon ? `<img class="icon px" src="${m.icon}" alt="">` : m.remote && m.remote.icon ? '<img class="icon px" id="micon" alt="" hidden>' : ''}<div class="txt"><h1>${esc(m.name)}</h1><div class="by">${m.author ? 'by ' + esc(m.author) + ' · ' : ''}${esc(m.version || '')}${m.inLibrary && m.origin ? ' · ' + ORIGINS[m.origin] : !m.inLibrary && m.inCatalogue ? ' · From the catalogue' : ''}</div><div class="tags">${tags}</div></div>
        <div class="acts">${canInstall ? `<button class="btn gold" data-act="install" data-id="${esc(m.id)}">${label}</button>` : ''}</div></div></div>
    <div class="cols"><div><div class="ptabbar" role="tablist" style="margin:0 0 18px"><button role="tab" aria-selected="${tab === 'overview'}" data-act="modTab" data-t="overview" class="${tab === 'overview' ? 'on' : ''}">Overview</button><button role="tab" aria-selected="${tab === 'versions'}" data-act="modTab" data-t="versions" class="${tab === 'versions' ? 'on' : ''}">Versions${(m.versions || []).length > 1 ? ` <span class="count">${m.versions.length}</span>` : ''}</button></div><div role="tabpanel">${body}</div></div>${about}</div></section>`;
}

// a catalogue mod's pictures: read by the program one by one (the page loads nothing from the internet), put in place
// as they come
async function loadRemotePictures() {
  const m = S.mod;
  if (!m || !m.remote || m.remoteAsked) return;
  m.remoteAsked = true;
  const get = (kind, index) => Bridge.call('catalog.picture', { id: m.id, kind, index }).catch(() => null);
  const still = () => S.page === 'mod' && S.mod === m;
  if (m.remote.icon && !m.icon) get('icon', 0).then(d => { if (d) { m.icon = d; const i = document.getElementById('micon'); if (still() && i) { i.src = d; i.hidden = false; } } });
  if (m.remote.banner && !m.banner) get('banner', 0).then(d => { if (d) { m.banner = d; if (still()) { S.keepScroll = true; render(); } } });
  for (let i = 0; i < m.remote.screenshots; i++) {
    const d = await get('shot', i);
    if (d) m.screenshots.push(d);
  }
  m.remote.screenshots = 0;
  if (still()) { S.keepScroll = true; render(); }
}

// ---- Browse: the catalogue
async function loadCatalog(refresh) {
  if (S.catBusy) return;
  S.catBusy = true;
  if (S.page === 'browse' && refresh) { S.keepScroll = true; render(); }
  try { S.catalog = await Bridge.call('catalog.list', { refresh: !!refresh }); }
  catch (e) { S.catalog = S.catalog || { known: false, offline: true, mods: [], problem: null }; }
  S.catBusy = false;
  if (S.page === 'browse') { S.keepScroll = true; render(); }
}
// the cards' icons, a few at a time, each put in its card when it comes
let catIconsBusy = 0;
function loadCatIcons() {
  const C = S.catalog;
  if (!C) return;
  for (const m of C.mods) {
    if (catIconsBusy >= 4) return;
    if (!m.hasIcon || m.icon || m.iconAsked) continue;
    m.iconAsked = true;
    catIconsBusy++;
    Bridge.call('catalog.picture', { id: m.id, kind: 'icon', index: 0 }).catch(() => null).then(d => {
      catIconsBusy--;
      if (d) {
        m.icon = d;
        const slot = document.querySelector(`.bcard[data-id="${CSS.escape(m.id)}"] .bic`);
        if (slot) slot.outerHTML = `<img class="bic px" src="${d}" alt="">`;
      }
      if (S.page === 'browse') loadCatIcons();
    });
  }
}
// The kinds of mods a player chooses from, in this order. An author's own words (`tags`, free ones: every mod had its own) are
// gathered in them; the search finds the words themselves.
const KINDS = [
  ['Ways to play', 'gameplay|new game mode|game mode|roguelike|rpg|difficulty|hard|challenge|bosses|enemies|tower|randomizer|archipelago|multiplayer|co-op|coop|story|quest|minigame'],
  ['World and dungeons', 'world|overworld|dungeon|dungeons|rooms|map|maps|travel|seasons|weather|wildlife|nature|atmosphere|ambience|time|day and night|no transitions'],
  ['Items and menus', 'items|item|inventory|menu|menus|hud|interface|tracker|checklist|equipment'],
  ['Graphics', 'graphics|graphic|cosmetic|cosmetics|lighting|lights|sprites|sprite|visual|visuals|textures|animation|palette|hd'],
  ['Music and sound', 'music|sound|sounds|audio|voice|voices|voice acting|msu|msu-1|msu1'],
  ['Comfort', 'comfort|quality of life|qol|accessibility|controls|controller|keyboard|mouse|cheats|cheat|tools'],
  ['Languages', 'translation|translations|language|languages|english|french|german|spanish|italian|portuguese|dutch|polish|russian|japanese|korean|chinese'],
].map(([name, words]) => [name, new Set(words.split('|'))]);
const kindsOf = m => { const mine = (m.tags || []).map(t => t.trim().toLowerCase()); return KINDS.filter(([, words]) => mine.some(t => words.has(t))).map(([name]) => name); };
const catKinds = C => { const there = new Set(C.mods.flatMap(kindsOf)); return KINDS.map(([name]) => name).filter(k => there.has(k)); };
// The order they are shown in: the last ones to come or to change first, unless the player asks for another
const CAT_SORTS = [['new', 'Latest'], ['down', 'Most downloaded'], ['name', 'A to Z']];
const catSorts = C => CAT_SORTS.filter(([k]) => k !== 'down' || C.mods.some(m => m.downloads));
const catOrder = C => catSorts(C).some(([k]) => k === S.catSort) ? S.catSort : 'new';
const catSorted = (C, list) => {
  const by = catOrder(C);
  return [...list].sort((a, b) => (by === 'down' ? (b.downloads || 0) - (a.downloads || 0) : by === 'new' ? (b.date || '').localeCompare(a.date || '') : 0) || a.name.localeCompare(b.name));
};
const CAT_STATES = { installed: ['teal', 'Installed'], update: ['gold', 'Update available'] };
const catState = m => m.state === 'incompatible' ? ['warn', wantsText(m)] : CAT_STATES[m.state];
function browsePage() {
  const C = S.catalog;
  const head = (tools = '') => `<div class="head"><div><h1>Browse</h1><p class="muted" style="font-size:13.5px;margin-top:4px">Mods published by their authors. A mod is a program: install mods from people you trust.</p></div>
      <div class="htools">${tools}</div></div>`;
  if (!C) return `<section class="screen mymods">${head()}<div class="loading" role="status">Reading the catalogue…</div></section>`;
  const again = `<button class="btn" data-act="catRefresh" ${S.catBusy ? 'disabled' : ''}>${S.catBusy ? 'Reading…' : 'Try again'}</button>`;
  if (C.problem && !C.known)
    return `<section class="screen mymods">${head()}<div class="panel estate"><b>The catalogue cannot be read.</b><p class="muted">${esc(C.problem)}</p></div></section>`;
  if (!C.known)
    return `<section class="screen mymods">${head()}<div class="panel estate"><b>The catalogue could not be reached.</b>
        <p class="muted">Check your internet connection, then try again. The mods you already have still work, and a .tfmod file can be added from My mods.</p>
        <div class="es-b">${again}<button class="btn" data-go="mods">My mods</button></div></div></section>`;
  const search = `<input type="text" id="catsearch" aria-label="Search the catalogue" placeholder="Search…" value="${esc(S.catSearch)}">
      <button class="btn" data-act="catRefresh" ${S.catBusy ? 'disabled' : ''}>${S.catBusy ? 'Reading…' : 'Refresh'}</button>`;
  const offline = C.offline ? `<div class="notice" role="status">${C.problem ? esc(C.problem) : 'The catalogue could not be reached: this is the list as it was last read.'}</div>` : '';
  if (!C.mods.length)
    return `<section class="screen mymods">${head(search)}${offline}<div class="panel estate"><b>No mod in the catalogue yet.</b>
        <p class="muted">Mods appear here when their authors publish them. If you have a .tfmod file, add it from My mods.</p>
        <div class="es-b"><button class="btn" data-go="mods">My mods</button><button class="btn" data-act="url" data-u="${esc(S.data.launcher.links.catalog)}">Publish a mod</button></div></div></section>`;
  const tagList = catKinds(C), tag = tagList.includes(S.catTag) ? S.catTag : '';
  const order = `<div class="corder" role="group" aria-label="Order">${catSorts(C).map(([k, t]) => `<button class="${catOrder(C) === k ? 'on' : ''}" aria-pressed="${catOrder(C) === k}" data-act="catSort" data-k="${k}">${t}</button>`).join('')}</div>`;
  const chips = tagList.length ? `<div class="fchips" role="group" aria-label="Kinds of mods">${[['', 'All']].concat(tagList.map(t => [t, t])).map(([k, t]) => `<button class="fchip ${tag === k ? 'on' : ''}" aria-pressed="${tag === k}" data-act="catTag" data-t="${esc(k)}">${esc(t)}</button>`).join('')}</div>` : '<div style="height:14px"></div>';
  const q = S.catSearch.trim().toLowerCase();
  const list = C.mods.filter(m => (!tag || kindsOf(m).includes(tag)) && (!q || (m.name + ' ' + (m.author || '') + ' ' + (m.tags || []).join(' ') + ' ' + (m.description || '')).toLowerCase().includes(q)));
  const cards = catSorted(C, list).map(m => {
    const st = catState(m);
    return `<div class="bcard panel" role="button" tabindex="0" data-act="openCat" data-id="${esc(m.id)}">${m.icon ? `<img class="bic px" src="${esc(m.icon)}" alt="">` : '<div class="bic noic"></div>'}
      <div class="bt"><div class="nm">${esc(m.name)}</div><div class="au">${m.author ? 'by ' + esc(m.author) : ''}</div></div>
      <div class="ds">${esc(m.description || '')}</div>
      <div class="bf"><span class="chip">${esc(m.version)}</span>${st ? `<span class="chip ${st[0]}">${st[1]}</span>` : ''}<small>${[m.date ? esc(newsDate(m.date)) : '', m.downloads ? plural(m.downloads, 'download') : ''].filter(Boolean).join(' · ')}</small></div></div>`;
  }).join('');
  return `<section class="screen mymods">${head(search)}${offline}<div class="catbar">${chips}${order}</div>
    ${cards ? `<div class="bgrid">${cards}</div>` : '<p class="muted" role="status" style="padding:20px 4px">None by that name. Try another word, or choose “All”.</p>'}</section>`;
}

// ---- the profiles' folder: a folder of the player's cloud drive, the same on each of their computers
async function changeFolder() {
  const at = await run('profiles.look', {});
  if (!at) return;
  if (at.same) { toast('Your profiles are there already'); return; }
  if (at.own) { await ACTS.profOwn(); return; }
  const mine = S.data.profiles.length, there = at.there.length;
  if (!there) {
    if (await ask({ title: 'Keep your profiles in this folder?', buttons: ['Cancel', 'Use this folder'], main: 1,
      text: `${at.folder}\n\n${at.coming ? 'Profiles of your other computer are still coming in it. ' : ''}${mine ? `Your ${plural(mine, 'profile')} ${mine === 1 ? 'goes' : 'go'} there. ` : ''}On your other computers, choose this same folder.` }) === 1) await useFolder(at.folder, true);
    return;
  }
  const names = at.there.slice(0, 6).join(', ') + (there > 6 ? '…' : '');
  const a = await ask({ title: `${there === 1 ? 'A profile is' : `${there} profiles are`} in this folder already`, main: 1, buttons: mine ? ['Cancel', 'Use this folder', 'And add mine to it'] : ['Cancel', 'Use this folder'],
    text: `${names}\n\n${mine ? 'You find them here from now on. The profiles of the folder you leave stay in it, unless you add them to this one.' : 'You find them here from now on.'}` });
  if (a) await useFolder(at.folder, a === 2);
}
async function useFolder(folder, copy) {
  if (copy) progressDlg = progressDialog('Copying your profiles');
  const data = await run('profiles.use', { folder, copy });
  if (progressDlg) { progressDlg.close(); progressDlg = null; }
  if (data) { S.keepScroll = true; setState(data); toast(folder ? 'Your profiles are in this folder' : 'Your profiles are on this computer'); }
}
// Before playing a profile of a shared folder: one open on another computer, or whose last game has not come yet, would lose a game.
async function freeToPlay(p) {
  for (;;) {
    const e = await run('play.elsewhere', { profile: p.id });
    if (e === undefined) return false;
    if (!e) return true;
    const a = await ask(e.what === 'open'
      ? { title: 'Still open on another computer?', buttons: ['Cancel', 'Play anyway', 'Look again'], main: 2,
        text: `This profile was opened on your other computer ${when(e.at)}, and its game is not closed yet.\n\nClose it there first. If you play here too, only one of the two games is kept.` }
      : { title: 'Your last game is still coming', buttons: ['Cancel', 'Play anyway', 'Look again'], main: 2,
        text: `You played on your other computer until ${when(e.at)}. ${e.files === 1 ? 'A file' : `${e.files} files`} of that game ${e.files === 1 ? 'is' : 'are'} not here yet.\n\nWait for your cloud drive to finish. If you play now, you may lose that game.` });
    if (a !== 2) return a === 1;
  }
}

// ---- the launcher's own settings
function choiceRow(label, help, key, choices) {
  const L = S.data.launcher;
  return `<div class="lrow"><div><div class="lt">${esc(label)}</div><small>${esc(help)}</small></div>
    <div class="seg" role="group" aria-label="${esc(label)}">${choices.map(([v, t]) => `<button data-act="lset" data-k="${key}" data-v="${esc(v)}" aria-pressed="${String(L[key]) === String(v)}" class="${String(L[key]) === String(v) ? 'on' : ''}">${esc(t)}</button>`).join('')}</div></div>`;
}
function toggleRow(label, help, key) {
  return `<div class="lrow"><div><div class="lt">${esc(label)}</div><small>${esc(help)}</small></div><div class="seg2" role="group" aria-label="${esc(label)}">${[false, true].map(v => `<button class="${!!S.data.launcher[key] === v ? 'on' : ''}" aria-pressed="${!!S.data.launcher[key] === v}" data-sv="${v}" data-k="${key}" ${!!S.data.launcher[key] !== v ? 'data-act="lset"' : ''}>${v ? 'On' : 'Off'}</button>`).join('')}</div></div>`;
}
function launcherSettings() {
  const L = S.data.launcher;
  return `<section class="screen lsets"><h1 style="margin-bottom:22px">Settings</h1>
    <div class="lgrid"><div class="col">
      <div class="panel"><h3 class="sec" aria-level="2">Playing</h3>
        ${choiceRow('While playing', '', 'whilePlaying', [['minimize', 'Hide the launcher'], ['stay', 'Keep it open'], ['close', 'Close it']])}</div>
      <div class="panel"><h3 class="sec" aria-level="2">Backups</h3>
        ${toggleRow('Back up before each game', '', 'copyBeforeGame')}
        ${choiceRow('Backups kept per profile', '', 'copiesKept', L.copiesChoices.map(n => [n, String(n)]))}</div>
      <div class="panel"><h3 class="sec" aria-level="2">The launcher</h3>
        ${choiceRow('Opens on', '', 'startPage', [['home', 'Home'], ['profile', 'Last profile'], ['profiles', 'Profiles']])}
        ${toggleRow('Reduce motion', 'No animation in the launcher.', 'reduceMotion')}</div>
      <div class="panel"><h3 class="sec" aria-level="2">Language</h3>
        <div class="lrow"><div><div class="lt">${txt(languageName())}</div><small>The launcher, and the menus Triforge adds to the game.</small></div>
          <button class="btn" data-act="language">Choose…</button></div>
        ${S.lang.own ? '<div class="lrow"><div><small>From the file you added.</small></div><button class="btn" data-act="langOwn">Remove</button></div>' : ''}
        <button class="link under" data-act="url" data-u="${esc(L.links.wiki)}/Translating">Yours is not there? Any player can add it.</button></div>
    </div><div class="col">
      <div class="panel"><h3 class="sec" aria-level="2">Your profiles' folder</h3>
        <div class="lrow"><div><div class="lt">${L.profilesShared ? 'A folder you chose' : 'On this computer'}</div><small class="path">${esc(L.profilesFolder)}</small></div>
          <button class="btn" data-act="lfolder" data-text="profiles">Open</button></div>
        <div class="lrow"><div><div class="lt">Another folder</div><small>The same one of your cloud drive on each of your computers, and your profiles follow you.</small></div>
          <button class="btn" data-act="profFolder">Choose…</button></div>
        ${L.profilesShared ? '<div class="lrow"><div><div class="lt">Back on this computer only</div></div><button class="btn" data-act="profOwn">Bring them back…</button></div>' : ''}</div>
      <div class="panel"><h3 class="sec" aria-level="2">Removed profiles and mods</h3>
        <div class="lrow"><div><div class="lt">${L.deletedCount ? `${plural(L.deletedCount, 'item')}, ${size(L.deletedBytes)}` : 'None'}</div></div>
          <button class="btn" data-act="emptyDeleted" ${L.deletedCount ? '' : 'disabled'}>Delete for good…</button></div></div>
      <div class="panel"><h3 class="sec" aria-level="2">About</h3>
        <div class="lrow"><div><div class="lt">Triforge ${esc(L.version || '')}${trialMark()}</div>${S.update ? '' : S.news !== null ? '<small>No newer version announced.</small>' : ''}</div></div>
        ${updateLine(true)}
        <div class="about-l"><button class="btn" data-act="url" data-u="${esc(L.links.wiki)}">Guides</button><button class="btn" data-act="url" data-u="${esc(L.links.github)}">Project page</button>
          ${L.license ? '<button class="btn" data-act="license" data-text="license">License</button>' : ''}${L.notices ? '<button class="btn" data-act="license" data-text="notices">Other licenses</button>' : ''}</div>
        <p class="muted about-n">The guides and the project page open in your browser.</p></div>
    </div></div></section>`;
}
// no animation when the player asked for none, here or in the system's own settings
const systemCalm = window.matchMedia ? window.matchMedia('(prefers-reduced-motion: reduce)') : { matches: false };
// the language spoken, by its own name; those there are, English first
const languages = () => [{ code: 'en', name: 'English' }, ...S.lang.choices];
const languageName = () => languages().find(l => l.code === S.lang.code)?.name || 'English';
function speak(l) { S.lang = l; Lang.speak(l.words.length ? l : null); if (l.words.some(w => /[\u0400-\u04ff]/.test(w[1]))) cyrillicTitles(); }
async function setLanguage(what, args) { const l = await run(what, args); if (l) { speak(l); S.keepScroll = true; render(); } }
function applyLauncher() { document.body.classList.toggle('calm', systemCalm.matches || !!(S.data && S.data.launcher && S.data.launcher.reduceMotion)); }
if (systemCalm.addEventListener) systemCalm.addEventListener('change', applyLauncher);

// ---- the game's options of a profile (the game's own lines, through the program)
const TAB_NAMES = { 'TOUCH': 'Touch screen', 'VIDEO': 'Video', 'HD EFFECTS': 'HD effects', 'AUDIO': 'Audio', 'CONTROLS': 'Controls', 'SYSTEM': 'System', 'GAME FILE': 'New games' };
const TAB_ORDER = ['TOUCH', 'VIDEO', 'HD EFFECTS', 'AUDIO', 'CONTROLS', 'SYSTEM', 'GAME FILE'];
const isToggle = s => s.choices.length === 2 && s.choices[0] === 'Off' && s.choices[1] === 'On';
const optionOf = key => S.opt.tabs.find(t => t.tab === S.optTab).settings.find(s => s.key === key);
const optionHelp = (s, choice) => (s.choiceHelp && s.choiceHelp[choice]) || s.help;
// what changes an option: two choices side by side, a scale's bar and its cursor, else the choice in use on a button that opens the list
const optControl = s => s.choices.length === 2
  ? `<div class="seg2" role="group" aria-label="${esc(s.label)}">${[0, 1].map(v => `<button class="${s.current === v ? 'on' : ''}" aria-pressed="${s.current === v}" data-sv="${v}" data-k="${esc(s.key)}" ${s.current !== v ? 'data-act="optToggle"' : ''}>${esc(s.choices[v])}</button>`).join('')}</div>`
  : s.bar ? `<div class="obar"><input type="range" min="0" max="${s.choices.length - 1}" step="1" value="${s.current}" data-bar="${esc(s.key)}" data-names="${esc(s.choices.join('|'))}" aria-label="${esc(s.label)}" aria-valuetext="${esc(s.choices[s.current])}" style="--f:${s.current / (s.choices.length - 1) * 100}%"><output>${esc(s.choices[s.current])}</output></div>`
  : `<button class="olistb" data-act="optList" data-k="${esc(s.key)}" aria-haspopup="listbox" aria-expanded="false" aria-label="${esc(s.label)}: ${esc(s.choices[s.current])}"><span>${esc(s.choices[s.current])}</span>${I.down}</button>`;

// ---- a list that opens under what it changes, the choice in use marked and in sight: the arrows go through it, Enter or a click
// takes, Escape or a click beside leaves. `look`: called with each choice gone over (-1: none was taken)
let listOpen = null;
function closeList(taken) {
  if (!listOpen) return false;
  const l = listOpen;
  listOpen = null;
  l.box.remove(); l.back.remove();
  document.querySelector(l.key)?.setAttribute('aria-expanded', 'false');
  if (taken === undefined) { l.look?.(-1); refocus(l.key); }
  return true;
}
function openList(button, { label, choices, current, original = -1, look, take }) {
  closeList();
  const key = focusKey(button), box = document.createElement('div'), back = document.createElement('div'), r = button.getBoundingClientRect();
  back.className = 'listback';
  box.className = 'menu olistbox';
  box.setAttribute('role', 'listbox'); box.setAttribute('aria-label', label);
  box.innerHTML = choices.map((c, i) => `<button role="option" aria-selected="${i === current}" class="${i === current ? 'on' : ''}" data-i="${i}"><span>${esc(c)}</span>${i === original ? '<small>Original game</small>' : ''}</button>`).join('');
  document.body.append(back, box);
  listOpen = { box, back, key, look };
  button.setAttribute('aria-expanded', 'true');
  // under the button, or over it when there is too little room there; whole in the window, the menu's bar left in sight
  const edge = 10, need = box.scrollHeight + 4, under = innerHeight - r.bottom - 14, over = r.top - 64, up = under < Math.min(need, 280) && over > under;
  const h = Math.min(need, up ? over : under, 460);
  const w = Math.max(r.width, 240);
  Object.assign(box.style, { left: Math.max(edge, Math.min(r.left, innerWidth - w - edge)) + 'px', width: w + 'px', maxHeight: h + 'px', ...(up ? { top: 'auto', bottom: innerHeight - r.top + 4 + 'px' } : { top: r.bottom + 4 + 'px' }) });
  const all = [...box.children], at = () => all.indexOf(document.activeElement);
  const show = i => { all[i].focus({ preventScroll: true }); all[i].scrollIntoView({ block: 'nearest' }); };
  const chosen = i => { closeList(true); take(i); refocus(key); };
  box.addEventListener('focusin', e => { const b = e.target.closest('[data-i]'); if (b) look?.(+b.dataset.i); });
  box.addEventListener('click', e => { const b = e.target.closest('[data-i]'); if (b) chosen(+b.dataset.i); });
  back.addEventListener('pointerdown', e => { e.preventDefault(); closeList(); });
  back.addEventListener('wheel', e => { e.preventDefault(); box.scrollTop += e.deltaY; }, { passive: false });
  let typed = '', last = 0;
  box.addEventListener('keydown', e => {
    const i = at(), n = all.length, page = Math.max(1, Math.floor(box.clientHeight / all[0].offsetHeight) - 1);
    const to = { ArrowDown: (i + 1) % n, ArrowUp: (i + n - 1) % n, Home: 0, End: n - 1, PageDown: Math.min(n - 1, i + page), PageUp: Math.max(0, i - page) }[e.key];
    if (to !== undefined) show(to);
    else if (e.key === 'Escape' || e.key === 'Tab') closeList();
    else if (e.key.length === 1 && e.key !== ' ' && !e.ctrlKey && !e.altKey && !e.metaKey) {   // (the first letters or figures of a choice)
      typed = e.timeStamp - last < 900 ? typed + e.key.toLowerCase() : e.key.toLowerCase();
      last = e.timeStamp;
      const found = all.findIndex(b => b.firstChild.textContent.toLowerCase().startsWith(typed));
      if (found >= 0) show(found);
    } else return;
    e.preventDefault(); e.stopPropagation();
  });
  all[current].scrollIntoView({ block: 'center' });
  all[current].focus({ preventScroll: true });
}
window.addEventListener('resize', () => closeList());

async function loadOptions(id) {
  S.optFor = id; S.opt = null; S.optError = null; S.optBusy = true;
  if (optionsShown()) render();
  try { S.opt = withWaiting(await Bridge.call('options.read', { profile: id }), id); }
  catch (e) { S.optError = e.message; }
  S.optBusy = false;
  if (S.optFor === id && optionsShown()) { render(); toTabs(); }
}

const optionsShown = () => S.page === 'profile' && S.ptab === 'options';
// The changes are written one after the other, each with its profile: those made meanwhile wait, and stay shown as chosen.
let optQueue = [], optTimer = 0, optWriting = null;
function withWaiting(opt, id) {
  for (const c of optQueue) if (c.id === id) {
    const s = opt?.tabs.find(t => t.tab === c.tab)?.settings.find(x => x.key === c.key);
    const at = s ? s.choices.indexOf(c.name) : -1;
    if (at >= 0) s.current = at;
  }
  return opt;
}
function writeOptions() {
  clearTimeout(optTimer);
  if (!optWriting && optQueue.length) optWriting = writeWaiting().finally(() => { optWriting = null; });
  return optWriting || Promise.resolve();
}
async function writeWaiting() {
  while (optQueue.length) {
    const id = optQueue[0].id, changes = optQueue.filter(c => c.id === id);
    optQueue = optQueue.filter(c => c.id !== id);
    try {
      const fresh = await Bridge.call('options.write', { profile: id, changes: changes.map(c => `${c.tab}/${c.key}=${c.key === 'WindowSize' ? c.name : c.choice}`) });   // (the screen's sizes: by their name, their list may change)
      if (S.optFor === id && fresh) { S.opt = withWaiting(fresh, id); S.optSaved = !optQueue.length; }
    } catch (e) { toast(e.message, true); loadOptions(id); continue; }
    if (optionsShown()) { S.keepScroll = true; render(); }
    if (S.optSaved) setTimeout(() => { S.optSaved = false; document.getElementById('optsaved')?.classList.remove('on'); }, 1400);
  }
}
function choose(tab, key, choice) {
  const t = S.opt.tabs.find(x => x.tab === tab), s = t.settings.find(x => x.key === key);
  if (!s || s.current === choice) return;
  s.current = choice;
  S.optSel = key;
  const id = S.optFor;
  optQueue = optQueue.filter(c => c.id !== id || c.tab !== tab || c.key !== key);
  optQueue.push({ id, tab, key, choice, name: s.choices[choice] });
  S.keepScroll = true; render();
  clearTimeout(optTimer);
  optTimer = setTimeout(writeOptions, 150);
}

// a setting whose choices are all shown, side by side: a name and a few words each (the picture's presets)
const optCards = s => `<div class="ocards" role="group" aria-label="${esc(s.label)}">${s.choices.map((c, i) => (s.missing || []).includes(i) ? '' :
  `<button class="${s.current === i ? 'on' : ''}" aria-pressed="${s.current === i}" data-act="optCard" data-k="${esc(s.key)}" data-v="${i}"><b>${esc(c)}</b><small>${esc(s.cards[i] || '')}</small></button>`).join('')}</div>`;

function optionsOf(p) {
  const id = p.id;
  if (S.optFor !== id && !S.optBusy) setTimeout(() => loadOptions(id));
  if (S.optError && S.optFor === id) return `<div class="panel" style="padding:20px">${txt(S.optError)}</div>`;
  if (!S.opt || S.optFor !== id) return `<div class="loading" role="status">Reading the game's options…</div>`;
  const tabs = TAB_ORDER.map(t => S.opt.tabs.find(x => x.tab === t)).filter(Boolean);
  if (!tabs.find(t => t.tab === S.optTab)) S.optTab = tabs[0].tab;
  const tab = tabs.find(t => t.tab === S.optTab);
  let sel = tab.settings.find(s => s.key === S.optSel) || tab.settings[0];
  let rows = '', group = null;
  for (const s of tab.settings) {
    if (s.group !== group) { group = s.group; if (group) rows += `<div class="ogroup">${esc(group)}</div>`; }
    if (s.cards) { rows += optCards(s); continue; }
    const changed = s.original >= 0 && s.current !== s.original;
    rows += `<div class="orow ${sel.key === s.key ? 'sel' : ''}" data-act="optSel" data-k="${esc(s.key)}"><span>${esc(s.label)}${changed ? '<i class="dot" title="Not the original game\'s"></i>' : ''}${s.restart ? '<i class="rs">next start</i>' : ''}</span>${optControl(s)}</div>`;
  }
  const side = `<div class="panel ohelp"><h2>${esc(sel.label)}</h2><p id="opthelp">${txt(optionHelp(sel, sel.current))}</p>
      ${sel.restart ? '<p class="accent" style="font-size:12px">Takes effect when the game restarts.</p>' : ''}
      ${sel.original >= 0 ? `<p class="muted" style="font-size:12px">Original game: ${esc(sel.choices[sel.original])}</p>` : ''}
      ${S.optTab === 'GAME FILE' ? '<p class="muted" style="font-size:12px;margin-top:10px">For new game files.</p>' : ''}</div>`;
  const resettable = tab.settings.some(s => s.original >= 0 && s.current !== s.original);
  return `<div class="otabs" role="tablist" aria-label="Game options">${tabs.map(t => `<button role="tab" aria-selected="${t.tab === S.optTab}" data-act="optTab" data-t="${esc(t.tab)}" class="${t.tab === S.optTab ? 'on' : ''}">${esc(TAB_NAMES[t.tab] || t.tab)}</button>`).join('')}</div>
    <div class="ogrid"><div class="panel olist">${rows}
      <div class="ofoot"><button class="btn" data-act="optReset" ${resettable ? '' : 'disabled'}>Back to the original game's</button></div></div>${side}</div>`;
}

// ------------------------------------------------------------------ what the buttons do
const ACTS = {
  async rom() { const p = profileById(S.profile); if (p) await romDialog(p); },
  async onbPick() {
    let file;
    try { file = await Bridge.call('rom.pick'); } catch (e) { S.onb = { phase: 'pick', error: e.message }; render(); return; }
    if (file) onbStart({ file });
  },
  dataMenu(el) { if (el.hasAttribute('disabled')) return; S.dataMenu = !S.dataMenu; S.moreOpen = false; S.keepScroll = true; render(); },
  async dataChoose(el) {
    S.dataMenu = false;
    const p = profileById(S.profile);
    if (!p || (p.rom && p.rom.sha1 === el.dataset.r)) { S.keepScroll = true; render(); return; }
    S.keepScroll = true;
    setState(await run('rom.use', { profile: p.id, sha1: el.dataset.r }));
  },
  moreMenu() { S.moreOpen = !S.moreOpen; S.dataMenu = false; S.keepScroll = true; render(); },
  async modsUpdateAll() {
    const p = profileById(S.profile);
    if (!p) return;
    S.keepScroll = true;
    progressDlg = progressDialog('Updating the mods');
    const r = await run('mod.updateAll', { profile: p.id });
    progressDlg.close(); progressDlg = null;
    if (!r) return;
    setState(r.state);
    if (r.result.problems.length) await ask({ title: r.result.done.length ? 'Updated, with problems' : 'The mods could not be updated', text: r.result.problems.join('\n') });
    else toast(`✓ Updated: ${r.result.done.join(', ')}`);
  },
  async projectOpen(el) { const st = await run('editor.open', { sha1: el.dataset.r }, 'Opening the GD Editor…'); if (st) setState(st); },
  async license(el) {
    let r;
    try { r = await Bridge.call('license.text', { which: el.dataset.text }); } catch (e) { return ask({ title: 'Not shown', text: e.message }); }
    await ask({ title: el.textContent.trim(), wide: true, buttons: ['Close'], main: 0, html: `<div class="ltext" tabindex="0" role="document">${esc(onPhone() ? phReflow(r.text) : r.text)}</div>` });
  },
  catRefresh() { loadCatalog(true); },
  catTag(el) { S.catTag = el.dataset.t; S.keepScroll = true; render(); },
  catSort(el) { S.catSort = el.dataset.k; S.keepScroll = true; render(); },
  // what an update offered in a profile brings, before it is made
  async modNews(el) {
    const p = profileById(S.profile), m = p && p.mods.find(x => x.folder === el.dataset.m);
    if (!m || !m.update) return;
    let d;
    try { d = await Bridge.call('mod.details', { id: m.id }); } catch (e) { return ask({ title: 'That did not work', text: e.message }); }
    const list = newsSince(d, m.version, m.update);
    if (await ask({ title: `What is new in ${m.name}`, text: list.length ? '' : 'Its author wrote nothing about it.', wide: true, main: 1, buttons: ['Close', `Update to ${m.update}`],
      html: list.length ? `<div class="vnews" tabindex="0" role="group" aria-label="What is new">${newsList(list)}</div>` : '' }) === 1) ACTS['mod.update'](el);
  },
  openCat(el) { enter('mod', null, { modId: el.dataset.id, modTab: 'overview', modFrom: 'browse' }); },
  async toolOpen(el) {
    if (!S.data.roms.length) return ask({ title: 'No game data yet', text: 'Add your ROM of A Link to the Past first (Game data).' });
    const tool = TOOLS.find(t => t[0] === el.dataset.tool);
    const id = await toolData(tool ? tool[1] : 'Tool');
    if (id) { const st = await run('editor.open', { sha1: id }, 'Opening the GD Editor…'); if (st) setState(st); }
  },
  dataAdd() { S.dataMenu = false; S.onb = { phase: 'pick' }; S.onbOpen = true; render(); },
  async dataShared() {
    S.dataMenu = false;
    if (!S.data.roms.some(r => !r.edited)) return ask({ title: 'Add your ROM first', text: 'A shared game holds only what its author made: it is played with your own ROM of A Link to the Past. Add it first (Game data).' });
    let file;
    try { file = await Bridge.call('data.pickShared'); } catch (e) { return ask({ title: 'Not added', text: e.message }); }
    if (!file) return render();
    const r = await run('data.addShared', { file });
    if (!r) return;
    setState(r.state);
    toast(`✓ Added: ${r.name}`);
    const p = profileById(S.profile);
    if (p && await ask({ title: `“${r.name}” is added`, text: 'Play it in this profile? (It can be chosen in any profile, as its game data.)', buttons: ['Not now', 'Play it here'], main: 1 }) === 1)
      setState(await run('rom.use', { profile: p.id, sha1: r.sha1 }));
  },
  onbCancel() { if (S.onb && S.onb.phase === 'busy') return; S.onb = null; S.onbOpen = false; render(); },
  async dataRename(el) {
    const r = S.data.roms.find(x => x.sha1 === el.dataset.r);
    if (!r) return;
    const name = await askText('Rename this game data', r.name, 'Rename');
    if (name) setState(await run('data.rename', { sha1: r.sha1, name }));
  },
  async dataRemove(el) {
    const r = S.data.roms.find(x => x.sha1 === el.dataset.r);
    if (!r) return;
    const used = r.usedBy.length ? `\n${r.usedBy.join(', ')} will ask for game data before playing.` : '';
    if (await ask({ title: `Remove “${r.name}”?`, text: `It can be added again from its ROM.${used}`, buttons: ['Cancel', 'Remove'], main: 1, danger: true }) === 1)
      setState(await run('data.remove', { sha1: r.sha1 }));
  },
  achSource(el) { S.achSource = el.dataset.s || null; render(); },
  achShow(el) { S.achShow = el.dataset.f; render(); },
  async cover(el) { S.keepScroll = true; setState(await run('cover', { profile: S.profile, scene: el.dataset.s })); },
  openMod(el) { enter('mod', null, { modId: el.dataset.id, modTab: 'overview', modFrom: 'mods' }); },
  back() { goBack(); },
  modTab(el) { S.modTab = el.dataset.t; render(); },
  modFilter(el) { S.modFilter = el.dataset.f; render(); },
  url(el) { run('open.url', { url: el.dataset.u }); },
  updateNow() { updateNow(); },
  newsFold(el) {
    const n = S.news.find(x => x.title === el.dataset.n);
    S.newsOpen[n.title] = !newsOpen(n);
    S.keepScroll = true; render();
    refocus(`[data-act="newsFold"][data-n="${CSS.escape(n.title)}"]`);
  },
  // every news: the first of the older ones takes the focus, the button being gone
  allNews() {
    const n = document.querySelectorAll('.news .it, .m-news').length;
    S.allNews = S.keepScroll = true; render();
    document.querySelectorAll('.news .it, .m-news')[n]?.focus({ preventScroll: true });
  },
  zoom(el) { ask({ title: S.mod.name, html: `<img src="${S.mod.screenshots[+el.dataset.i]}" style="width:100%;border-radius:10px;image-rendering:pixelated" alt="">`, buttons: ['Close'], main: 0, wide: true }); },
  async addMods() {
    const r = await run('library.addFile', {});
    if (r) afterAdd(r);
  },
  // Installing a mod: the version (the one asked by its number, else the newest this game loads), what must be
  // downloaded first (itself and the mods it needs, from the catalogue: asked once, checked by the program), then
  // which profiles.
  async install(el) {
    const id = el.dataset.id, asked = el.dataset.v || null;
    let d = S.mod && S.mod.id === id && !S.mod.error ? S.mod : null;
    if (!d) {
      try { d = await Bridge.call('mod.details', { id }); } catch (e) { return ask({ title: 'That did not work', text: e.message }); }
    }
    if (!d) return;
    const name = d.name;
    const version = asked || (d.latest && (!d.inLibrary || cmpVersion(d.latest, d.version) > 0) ? d.latest : d.version) || '';
    const row = (d.versions || []).find(v => cmpVersion(v.version, version) === 0);
    const newest = (d.versions || [])[0];
    if (row && row.wants) return cannotInstall(name, row, { id, version: asked, name });
    // its newest version needs a newer Triforge, an older one does not: the player chooses
    if (!asked && row && !row.inLibrary && newest.wants === 'triforge' && await askTriforge({ title: T(`${name} ${newest.version} needs a newer Triforge`), other: `Install ${version} instead`, next: { id, name },
      text: `You have Triforge ${S.data.launcher.version}. ${name} ${version} is the last one made for it.` }) !== true) return;
    // an older version asked by its number: the profiles keep it (no update offered)
    const keep = !!asked && !!newest && cmpVersion(asked, newest.version) < 0;
    if (d.inCatalogue && row && row.inCatalogue) {
      let plan;
      try { plan = await Bridge.call('catalog.plan', { id, version }); } catch (e) { return ask({ title: 'That did not work', text: e.message }); }
      if (plan) {
        const others = plan.downloads.filter(x => !x.self);
        if (plan.newer.length) return askTriforge({ title: 'Update Triforge to install this mod', text: `${name} needs ${plan.newer.join(', ')}, made for a newer Triforge than yours (${S.data.launcher.version}).`, next: { id, version: asked, name } });
        if (plan.missing.length && await ask({ title: `${name} needs mods the catalogue does not have`, buttons: ['Cancel', 'Continue'], main: 1,
          text: `${plan.missing.join(', ')}\nWithout them ${name} may not work. If you have their .tfmod files, add them from My mods.` }) !== 1) return;
        if (others.length && await ask({ title: `${name} needs ${others.length === 1 ? 'another mod' : `${others.length} other mods`}`, buttons: ['Cancel', 'Install all'], main: 1,
          text: 'They are downloaded and installed with it.',
          html: `<div class="ilist">${others.map(o => `<div class="irow has" style="opacity:1"><div style="flex:1"><div class="nm">${esc(o.name)}</div><div class="meta">${esc(o.version)}${o.size ? ' · ' + size(o.size) : ''}</div></div></div>`).join('')}</div>` }) !== 1) return;
        if (plan.downloads.length) {
          progressDlg = progressDialog(`Downloading ${name}`);
          try { await Bridge.call('catalog.fetch', { id, version }); }
          catch (e) { progressDlg.close(); progressDlg = null; return ask({ title: 'Not installed', text: e.message }); }
          progressDlg.close(); progressDlg = null;
          S.mods = null;
        }
      }
    }
    const forProfile = onPhone() ? phFrom() : S.forProfile;
    const rows = S.data.profiles.map(p => {
      const has = p.mods.find(x => x.id.toLowerCase() === id.toLowerCase());
      const c = has ? cmpVersion(has.version, version) : 0;
      const same = has && !has.off && c === 0;
      const note = !has ? '' : same ? '<span class="chip teal">Already in it</span>' : c < 0 ? `<span class="chip gold">Update ${esc(has.version)} → ${esc(version)}</span>`
        : c > 0 ? `<span class="chip">Replaces ${esc(has.version)}</span>` : '<span class="chip">Off: turned on</span>';
      return `<label class="irow ${same ? 'has' : ''}"><input type="checkbox" data-ip="${esc(p.id)}" ${(has ? c <= 0 : p.id === forProfile) ? 'checked' : ''} ${same ? 'disabled' : ''}><span class="box"></span>
        <div style="flex:1"><div class="nm">${esc(p.name)}</div><div class="meta">${plural(onMods(p).length, 'mod')}</div></div>${note}</label>`;
    }).join('');
    const wait = ask({ title: `Install ${name} ${version}`, text: keep ? `In which profiles? They will stay at ${version} until you install another version.` : 'In which profiles?', main: 1, buttons: ['Cancel', 'Install'],
      html: `<div class="ilist">${rows}<label class="irow"><input type="checkbox" data-ip="new" ${S.data.profiles.length ? '' : 'checked'}><span class="box"></span><div style="flex:1"><div class="nm">A new profile</div><div class="meta">“${esc(name)}”</div></div></label></div>` });
    const boxes = () => [...document.querySelectorAll('.dlg [data-ip]')];
    const picked = () => boxes().filter(b => b.checked && !b.disabled).map(b => b.dataset.ip);
    let chosen = [];
    const okBtn = document.querySelector('.dlg [data-b="1"]');
    const upd = () => { const n = boxes().filter(b => b.checked && !b.disabled).length; okBtn.textContent = n ? `Install in ${plural(n, 'profile')}` : 'Choose a profile'; okBtn.disabled = !n; };
    document.querySelector('.dlg').addEventListener('change', () => { upd(); chosen = picked(); }); upd();
    chosen = picked();
    // (nothing ticked yet: the keyboard starts on the first profile, the Install button waits)
    setTimeout(() => { if (okBtn.disabled) boxes().find(b => !b.disabled)?.focus(); }, 60);
    const answer = await wait;
    const after = async () => { await refresh(); if (S.page === 'mods') loadMods(); if (S.page === 'mod') loadMod(S.modId); if (S.page === 'browse') loadCatalog(); };
    if (answer !== 1 || !chosen.length) return after();   // (a version downloaded stays in the library: shown)
    toast(`Installing ${name}…`);
    const r = await run('mod.install', { id, version, keep, profiles: chosen.filter(x => x !== 'new'), newProfile: chosen.includes('new') });
    if (!r) return after();
    await after();
    if (r.problems.length) await ask({ title: r.done.length ? `${name}: installed, with problems` : `${name} could not be installed`, text: r.problems.join('\n'), buttons: ['OK'], main: 0 });
    else toast(`✓ ${name} installed in ${r.done.join(', ')}`);
  },
  async libRemove() {
    const m = S.mod;
    const n = await ask({ title: `Remove ${m.name} from the library?`, danger: true, main: 1, buttons: ['Cancel', 'Remove'],
      text: 'The profiles that have it keep it.' });
    if (n !== 1) return;
    if (await run('library.remove', { id: m.id }) === undefined) return;
    await refresh(); goBack(); toast(`${m.name} removed from the library`);
  },
  async ['mod.update'](el) {
    S.keepScroll = true;
    progressDlg = progressDialog('Updating the mod');
    const d = await run('mod.update', { profile: S.profile, mod: el.dataset.m }, 'Updated');
    progressDlg.close(); progressDlg = null;
    if (d) setState(d); else refresh().catch(() => {});
  },
  ptab(el) { S.ptab = el.dataset.t; S.optSel = null; place(`profile/${S.profile}${S.ptab !== 'overview' ? '/' + S.ptab : ''}`); render(); toTabs(true); refocus(`button[data-act="ptab"][data-t="${S.ptab}"]`); },
  optTab(el) { S.optTab = el.dataset.t; S.optSel = null; render(); },
  optSel(el) { if (S.optSel !== el.dataset.k) { S.optSel = el.dataset.k; S.keepScroll = true; render(); } },
  optToggle(el) { const s = optionOf(el.dataset.k); choose(S.optTab, s.key, s.current ? 0 : 1); },
  optCard(el) { S.optSel = el.dataset.k; choose(S.optTab, el.dataset.k, +el.dataset.v); },
  optList(el) {
    const key = el.dataset.k, s = optionOf(key), tab = S.optTab;
    if (S.optSel !== key) { ACTS.optSel(el); el = document.querySelector(`.olistb[data-k="${CSS.escape(key)}"]`); }   // (its help beside)
    openList(el, { label: s.label, choices: s.choices, current: s.current, original: s.original,
      look: i => { const p = document.getElementById('opthelp'); if (p) p.innerHTML = txt(optionHelp(s, i < 0 ? s.current : i)); }, take: i => choose(tab, key, i) });
  },
  async optReset() {
    const tab = S.opt.tabs.find(t => t.tab === S.optTab);
    const n = await ask({ title: `${TAB_NAMES[tab.tab] || tab.tab}: back to the original game's?`, text: 'Every option of this page goes back to the original game\'s.', buttons: ['Cancel', 'Reset'], main: 1 });
    if (n === 1) for (const s of tab.settings) if (s.original >= 0 && s.current !== s.original) choose(tab.tab, s.key, s.original);
  },
  async play(el) {
    let p = profileById(el.dataset.p);
    if (!p || S.starting) return;   // (pressed twice)
    const roms = S.data.roms;
    if (!roms.length) {
      if (!(await romDialog(p))) return;
    } else if (!p.rom) {
      const sha1 = roms.length > 1 ? await startMenu(p) : roms[0].sha1;
      if (!sha1) return;
      if (!p.rom || p.rom.sha1 !== sha1) {
        const st = await run('rom.use', { profile: p.id, sha1 });
        if (!st) return;
        setState(st);
      }
    }
    p = profileById(el.dataset.p) || p;
    if (S.data.launcher.profilesShared && !(await freeToPlay(p))) return;
    // its mods the game will not load, and those with an update: the player decides
    const how = await beforePlay(p);
    if (!how) return;
    S.starting = true;
    try { setState(await run('play', { profile: el.dataset.p, ...how })); } finally { S.starting = false; }
  },
  pick() { S.menuOpen = !S.menuOpen; render(); },
  async choose(el) { S.menuOpen = false; setState(await run('select', { profile: el.dataset.p })); },
  async new() {
    const name = await askText('New profile', 'New profile', 'Create');
    if (!name) return;
    const id = await run('create', { name });
    if (id) { await refresh(); go('profile', id); }
  },
  // a shared profile: what it brings is shown first (its mods are programs), then it is made
  async importProfile() {
    const r = await run('importProfile', {});
    if (!r) return;
    if (r.mods.length) {
      const unlisted = r.mods.filter(m => !m.fromCatalogue).length;
      const list = r.mods.map(m => `<div class="irow has" style="opacity:1"><div style="flex:1"><div class="nm">${esc(m.name)}</div><div class="meta">${esc(m.version || '')}${m.off ? ' · turned off' : ''}</div></div>
        <span class="chip ${m.fromCatalogue ? 'teal' : 'warn'}">${m.fromCatalogue ? 'From the catalogue' : 'Not from the catalogue'}</span></div>`).join('');
      const n = await ask({ title: `Import “${r.name}”?`, buttons: ['Cancel', 'Import'], main: unlisted ? -1 : 1,
        text: `This profile brings ${plural(r.mods.length, 'mod')}.` + (unlisted ? `\n${unlisted === 1 ? 'One of them does' : `${unlisted} of them do`} not come from the catalogue. A mod is a program: only import profiles from people you trust.` : ''),
        html: `<div class="ilist">${list}</div>` });
      if (n !== 1) return;
    }
    const id = await run('importProfile.confirm', { token: r.token });
    if (id) { await refresh(); go('profile', id); toast('Profile imported'); }
  },
  async rename() {
    const p = profileById(S.profile);
    const name = await askText('Rename the profile', p.name, 'Rename');
    if (name && name !== p.name) setState(await run('rename', { profile: p.id, name }));
  },
  async duplicate() {
    const id = await run('duplicate', { profile: S.profile });
    if (id) { await refresh(); go('profile', id); toast('Profile copied'); }
  },
  async share() { const f = await run('share', { profile: S.profile }); if (f) toast(`Shared as ${f}`); },
  folder() { run('folder', { profile: S.profile }); },
  // started by another program (Steam, a shortcut): which program, and the words that make it play this profile
  async steam() {
    const d = await run('steam', { profile: S.profile });
    if (!d) return;
    const line = (label, value, copied) => `<div class="cpl"><div>${txt(label)}</div><div><input type="text" readonly value="${esc(value)}" aria-label="${txt(label)}"><button class="btn" data-copy="${esc(value)}" data-copied="${txt(copied)}">Copy</button></div></div>`;
    const open = ask({ title: 'Play it from Steam', wide: true, buttons: ['Close'], main: 0,
      text: `The game starts on “${profileById(S.profile).name}” at once, without this window. When you close it, you are back in Steam.`,
      html: (d.program ? line('1. In Steam, press “Add a game”, “Add a non-Steam game”, “Browse”, and choose this file:', d.program, '✓ File copied')
        : `<div class="cpl"><div>${txt('1. In your applications\' menu, right-click Triforge and choose “Add to Steam”.')}</div></div>`)
        + line(d.program ? '2. In Steam, right-click it, choose “Properties”, and paste this in its launch options:' : '2. In Steam, right-click it, choose “Properties”, and paste this at the end of its launch options:', d.arguments, '✓ Launch options copied') });
    ask.open.addEventListener('click', e => { const b = e.target.closest('[data-copy]'); if (b) toast(copyText(b.dataset.copy) ? b.dataset.copied : 'It could not be copied.'); });
    await open;
  },
  async delete(el) {
    const p = profileById(el && el.dataset.p || S.profile);
    if (!p) return;
    const n = await ask({ title: `Delete "${p.name}"?`, danger: true, main: 1, buttons: ['Cancel', 'Delete'],
      text: 'Its mods, game files, settings and notes go with it.' + (S.data.launcher.profilesShared ? '\n\nIt goes away on your other computers too.' : '') });
    if (n !== 1) return;
    const data = await run('delete', { profile: p.id });
    if (data) { S.data = data; go('profiles'); toast('Profile deleted'); }
  },
  async lset(el) {
    const L = S.data.launcher, key = el.dataset.k;
    let value;
    if (el.dataset.v !== undefined) value = key === 'copiesKept' ? +el.dataset.v : el.dataset.v;
    else value = !L[key];
    S.keepScroll = true;
    setState(await run('launcher.set', { key, value }));
    applyLauncher();
  },
  async language() {
    const all = languages(), pick = onPhone() ? phSheet({ title: 'Language', lines: all.map(l => ({ v: l.code, title: l.name, on: l.code === S.lang.code })) })
      : pickOne({ title: 'Language', text: '', go: 'Choose', sel: S.lang.code, items: all.map(l => ({ id: l.code, name: l.name })) });
    const code = await pick;
    if (code) await setLanguage('language.set', { code });
  },
  async langOwn() { await setLanguage('language.remove', {}); },
  lfolder(el) { run('launcher.folder', { which: el.dataset.text }); },
  async profAgain() { await refresh(); if (S.data.launcher.profilesMissing) toast('Not there yet', true); },
  profFolder() { return changeFolder(); },
  async profOwn() {
    const n = S.data.profiles.length;
    if (S.data.launcher.profilesMissing || !n) {
      if (await ask({ title: 'Use this computer\'s folder?', buttons: ['Cancel', 'Use it'], main: 1, text: 'Your profiles stay in the folder you had chosen: choose it again to find them.' }) === 1) await useFolder(null, false);
      return;
    }
    const a = await ask({ title: 'Back on this computer only?', buttons: ['Cancel', 'Without them', `Copy ${n === 1 ? 'it' : 'them'} here`], main: 2,
      text: `Your ${plural(n, 'profile')} can be copied back to this computer. What is in the folder you had chosen stays there, for your other computers.` });
    if (a) await useFolder(null, a === 2);
  },
  async emptyDeleted() {
    const L = S.data.launcher;
    const n = await ask({ title: 'Delete them for good?', danger: true, main: 1, buttons: ['Cancel', 'Delete for good'],
      text: `${plural(L.deletedCount, 'item')} (${size(L.deletedBytes)}). This cannot be undone.` });
    if (n === 1) { S.keepScroll = true; setState(await run('launcher.emptyDeleted', {}, 'Deleted')); }
  },
  async ['mod.toggle'](el) { S.keepScroll = true; setState(await run('mod.toggle', { profile: S.profile, mod: el.dataset.m })); },
  async ['mod.remove'](el) {
    const m = profileById(S.profile).mods.find(x => x.folder === el.dataset.m);
    const n = await ask({ title: `Remove ${m.name}?`, danger: true, main: 1, buttons: ['Cancel', 'Remove'],
      text: 'It leaves this profile.' });
    if (n === 1) { S.keepScroll = true; setState(await run('mod.remove', { profile: S.profile, mod: m.folder })); }
  },

  async ['backup.make']() { S.keepScroll = true; setState(await run('backup.make', { profile: S.profile }, 'Copy made')); },
  async ['backup.restore']() {
    const p = profileById(S.profile);
    let pick = p.copies[0].name;
    const list = p.copies.map((c, i) => `<button data-c="${esc(c.name)}" class="${i === 0 ? 'on' : ''}"><span>${when(c.at)}</span><span class="muted">${size(c.bytes)}</span></button>`).join('');
    const wait = ask({ title: 'Bring a copy back', text: 'It takes the place of the current game files.', html: `<div class="list">${list}</div>`, buttons: ['Cancel', 'Bring it back'], main: 1 });
    document.querySelector('.dlg .list').addEventListener('click', e => {
      const b = e.target.closest('[data-c]');
      if (!b) return;
      pick = b.dataset.c;
      document.querySelectorAll('.dlg .list button').forEach(x => x.classList.toggle('on', x === b));
    });
    if (await wait === 1) { S.keepScroll = true; setState(await run('backup.restore', { profile: p.id, copy: pick }, 'Copy brought back')); }
  },
  async ['saves.export']() { const f = await run('saves.export', { profile: S.profile }); if (f) toast(`Exported as ${f}`); },
  async ['saves.import']() {
    const n = await ask({ title: 'Import game files?', text: 'They take the place of the current game files.', buttons: ['Cancel', 'Choose the file'], main: 1 });
    if (n === 1) { S.keepScroll = true; const d = await run('saves.import', { profile: S.profile }); if (d) { setState(d); toast('Game files imported'); } }
  },
};

document.addEventListener('click', e => {
  if (e.target.closest('.dlg-bg') && !e.target.closest('.onb-over')) return;
  const w = e.target.closest('[data-w]');
  if (w) { Bridge.call('window.' + w.dataset.w); return; }
  const a = e.target.closest('[data-act]');
  const open = S.dataMenu || S.moreOpen;
  if (open && !(a && ['dataMenu', 'moreMenu', 'dataChoose'].includes(a.dataset.act))) { S.dataMenu = S.moreOpen = false; S.keepScroll = true; render(); }
  if (a && !a.disabled && !a.hasAttribute('disabled')) { e.stopPropagation(); (onPhone() && PHONE_ACTS[a.dataset.act] || ACTS[a.dataset.act])?.(a); return; }
  const g = e.target.closest('[data-go]');
  if (g && !g.disabled) { (g.closest('.nav') ? go : enter)(g.dataset.go, g.dataset.p); return; }
  if (S.menuOpen) { S.menuOpen = false; render(); }
});

document.addEventListener('keydown', e => {
  const t = e.target;
  if ((e.key === 'Enter' || e.key === ' ') && t.getAttribute && t.getAttribute('role') === 'button' && t.tagName !== 'BUTTON') { e.preventDefault(); t.click(); return; }
  if ((e.key === 'ArrowRight' || e.key === 'ArrowLeft') && t.getAttribute && t.getAttribute('role') === 'tab') {
    const tabs = [...t.parentElement.querySelectorAll('[role=tab]')], i = tabs.indexOf(t);
    const next = tabs[(i + (e.key === 'ArrowRight' ? 1 : tabs.length - 1)) % tabs.length];
    if (next) { e.preventDefault(); next.focus(); next.click(); }
  }
  if (document.querySelector('.dlg-bg') || e.defaultPrevented) return;
  if (e.key === 'Escape' && (S.menuOpen || S.dataMenu || S.moreOpen)) { S.menuOpen = S.dataMenu = S.moreOpen = false; S.keepScroll = true; render(); return; }
  if (e.key === 'Escape' && /^(INPUT|TEXTAREA|SELECT)$/.test(t.tagName) && t.type !== 'range') { t.blur(); return; }
  if (e.key === 'Escape' || e.altKey && e.key === 'ArrowLeft') { if (goBack()) e.preventDefault(); }
});
// the mouse's own back button
for (const what of ['mousedown', 'mouseup', 'auxclick']) window.addEventListener(what, e => {
  if (e.button !== 3 && e.button !== 4) return;
  e.preventDefault();
  if (what === 'mouseup' && e.button === 3 && !document.querySelector('.dlg-bg') && !closeList()) goBack();
}, true);

// a bar dragged: its value goes with the cursor and is kept when it is let go; the page waits to be drawn again
let barHeld = false, renderAfter = false;
const showBar = r => { const v = r.dataset.names.split('|')[+r.value]; r.style.setProperty('--f', r.value / r.max * 100 + '%'); r.setAttribute('aria-valuetext', v); r.nextElementSibling.textContent = v; };
document.addEventListener('pointerdown', e => { if (e.target.matches?.('input[type=range]')) barHeld = true; }, true);
for (const what of ['pointerup', 'pointercancel']) window.addEventListener(what, () => setTimeout(() => {
  if (!barHeld) return;
  barHeld = false;
  if (renderAfter) { renderAfter = false; S.keepScroll = true; render(); }
}), true);
document.addEventListener('input', e => { if (e.target.dataset?.bar) showBar(e.target); });
document.addEventListener('change', e => { if (e.target.dataset?.bar) choose(S.optTab, e.target.dataset.bar, +e.target.value); });
document.addEventListener('wheel', e => {
  const r = e.target.closest?.('.obar')?.querySelector('input');
  if (!r || document.activeElement !== r) return;   // (the page scrolls over the others)
  e.preventDefault();
  const v = Math.max(0, Math.min(+r.max, +r.value + (e.deltaY < 0 ? 1 : -1)));
  if (v !== +r.value) { r.value = v; choose(S.optTab, r.dataset.bar, v); }
}, { passive: false });

// an option reached by the keys or the controller is the one explained beside, as one clicked
document.addEventListener('focusin', e => {
  const row = !onPhone() && e.target.closest('.orow');
  if (row && !row.classList.contains('sel') && (document.documentElement.classList.contains('pad') || e.target.matches(':focus-visible'))) ACTS.optSel(row);
});

// the notes: kept as they are typed (a moment after the last key)
let notesTimer = 0;
document.addEventListener('input', e => {
  if (e.target.id !== 'notes') return;
  const p = profileById(S.profile), text = e.target.value;
  p.notes = text;
  clearTimeout(notesTimer);
  notesTimer = setTimeout(async () => {
    try {
      await Bridge.call('notes', { profile: p.id, text });
      const s = document.getElementById('saved');
      if (s) { s.classList.add('on'); setTimeout(() => s.classList.remove('on'), 1400); }
    } catch (err) { toast(err.message, true); }
  }, 600);
});

// ------------------------------------------------------------------ the window: moved by its title bar, resized by its corner
(() => {
  let drag = null;
  // the page counts in its own pixels; Windows places a window in the screen's (the others in the page's)
  const scale = () => /Windows/.test(navigator.userAgent) ? devicePixelRatio : 1;
  document.addEventListener('pointerdown', e => {
    const bar = e.target.closest('#titlebar') || (e.target.closest('.nav') && !e.target.closest('button')), grip = e.target.id === 'grip';
    if ((!bar || e.target.closest('.wc')) && !grip) return;
    drag = { x: e.screenX, y: e.screenY, kind: grip ? 'resize' : 'drag', dx: 0, dy: 0, raf: 0 };
    e.target.setPointerCapture(e.pointerId);
  });
  document.addEventListener('pointermove', e => {
    if (!drag) return;
    drag.dx += e.screenX - drag.x; drag.dy += e.screenY - drag.y;
    drag.x = e.screenX; drag.y = e.screenY;
    if (drag.raf) return;
    drag.raf = requestAnimationFrame(() => {
      const d = drag;
      if (!d) return;
      d.raf = 0;
      const k = scale(), x = Math.round(d.dx * k), y = Math.round(d.dy * k);
      if (x || y)
        Bridge.call(d.kind === 'resize' ? 'window.resize' : 'window.drag', d.kind === 'resize' ? { dw: x, dh: y } : { dx: x, dy: y });
      d.dx -= x / k; d.dy -= y / k;   // (what is left of a pixel waits for the next move)
    });
  });
  document.addEventListener('pointerup', () => { drag = null; });
  document.addEventListener('dblclick', e => { if (e.target.closest('#titlebar') && !e.target.closest('.wc')) Bridge.call('window.maximize'); });
  // the whole screen and back, by the keys of any program
  document.addEventListener('keydown', e => {
    if (onPhone() || e.repeat || !(e.key === 'F11' || e.key === 'Enter' && e.altKey)) return;
    e.preventDefault();
    e.stopPropagation();
    Bridge.call('window.maximize');
  }, true);
})();

// ------------------------------------------------------------------ .tfmod files dropped on the window
// What came of .tfmod files given by hand: those added, and those the catalogue does not list, each asked about once
// (a yes is remembered for that very file).
async function afterAdd(r) {
  const all = { added: [...(r.added || [])], problems: [...(r.problems || [])] };
  for (const a of r.asked || []) {
    if (a.wants) {   // (this game does not load it: never added; kept for the newer Triforge when the player gets it)
      await cannotInstall(a.name, a, { token: a.token, name: a.name });
      Bridge.call('library.confirm', { token: a.token, yes: false }).catch(() => { });
      continue;
    }
    const n = await ask({ title: `Add ${a.name} ${a.version}?`, buttons: ['Cancel', 'Add it'],
      text: 'This mod does not come from the catalogue. A mod is a program: only add mods from people you trust.' });
    try {
      const c = await Bridge.call('library.confirm', { token: a.token, yes: n === 1 });
      if (c) { all.added.push(...c.added); all.problems.push(...c.problems); }
    } catch (e) { all.problems.push(`${a.file}: ${e.message}`); }
  }
  await refresh();
  S.mods = null;
  if (all.added.length && S.page !== 'mods') go('mods'); else if (S.page === 'mods') loadMods();
  if (all.added.length) toast('✓ Added: ' + all.added.map(a => `${a.name} ${a.version}${a.before ? ` (was ${a.before})` : ''}`).join(', '));
  if (all.problems.length) await ask({ title: 'Some files could not be added', text: all.problems.join('\n'), buttons: ['OK'], main: 0 });
}
const b64 = bytes => { let s = ''; for (let i = 0; i < bytes.length; i += 0x8000) s += String.fromCharCode.apply(null, bytes.subarray(i, i + 0x8000)); return btoa(s); };
document.addEventListener('dragover', e => { e.preventDefault(); if ([...(e.dataTransfer?.types || [])].includes('Files')) document.body.classList.add('dropping'); });
document.addEventListener('dragleave', e => { if (!e.relatedTarget) document.body.classList.remove('dropping'); });
document.addEventListener('drop', async e => {
  e.preventDefault();
  document.body.classList.remove('dropping');
  if (romDlg) { romDlg.drop([...(e.dataTransfer?.files || [])]); return; }
  if (firstRun() || S.onbOpen) {
    const given = romFiles([...(e.dataTransfer?.files || [])]);
    if (!given.length) { S.onb = { phase: 'pick', error: 'This file is not a ROM of A Link to the Past.' }; render(); return; }
    const profile = bareProfile();
    for (const f of given) {
      if (f !== given[0]) S.onbOpen = true;
      if (!await onbStart({ data: b64(new Uint8Array(await f.arrayBuffer())) }, profile)) return;
    }
    return;
  }
  const isMod = f => f.name.toLowerCase().endsWith('.tfmod');
  const files = [...(e.dataTransfer?.files || [])], mods = files.filter(isMod), others = files.filter(f => !isMod(f));
  const all = { added: [], asked: [], problems: [] };
  for (const f of mods) {
    if (f.size > 200 * 1024 * 1024) { all.problems.push(`${f.name}: this file is too big to be a mod.`); continue; }
    try {
      const r = await sendFile('library.drop', f, true);
      if (r) { all.added.push(...r.added); all.asked.push(...(r.asked || [])); all.problems.push(...r.problems); }
    } catch (err) { all.problems.push(`${f.name}: ${err.message}`); }
  }
  if (mods.length) await afterAdd(all);
  // the others are for a mod: which profile plays them is asked below (but a language of Triforge's, *.po)
  for (const f of others) {
    if (/\.po$/i.test(f.name)) {
      try { speak(await sendFile('language.add', f, false)); S.keepScroll = true; render(); toast(`✓ Added: ${languageName()}`); }
      catch (err) { toast(err.message, true); }
      continue;
    }
    if (f.size > 64 * 1024 * 1024) { toast(`${f.name} is too big.`, true); continue; }
    try { await sendFile('files.drop', f, false); }
    catch (err) { toast(`${f.name}: ${err.message}`, true); }
  }
  if (others.length) takeFiles();
});
// A file's bytes to the program, piece by piece; what it answers to the last one.
async function sendFile(what, f, said) {
  const token = Math.random().toString(36).slice(2), CH = 2 * 1024 * 1024;
  for (let at = 0; ; at += CH) {
    const part = new Uint8Array(await f.slice(at, at + CH).arrayBuffer()), last = at + CH >= f.size;
    if (said) toast(`Adding ${f.name}… ${Math.min(100, Math.round((at + part.length) / Math.max(1, f.size) * 100))}%`);
    const r = await Bridge.call(what, { token, name: f.name, data: b64(part), last });
    if (last) return r;
  }
}

// ------------------------------------------------------------------ files for the mods (a seed, settings...)
// Dropped here, or opened with Triforge from outside: they go to a profile whose mods open them, and the game shows them.
let takingFiles = false, moreFiles = false;
async function takeFiles() {
  if (!S.data) return;
  moreFiles = true;
  if (takingFiles) return;   // (others come while these are asked about: after them)
  takingFiles = true;
  try { while (moreFiles) { moreFiles = false; await takeOnce(); } }
  catch (err) { toast(err.message, true); }
  finally { takingFiles = false; }
}
async function takeOnce() {
  const all = await Bridge.call('files.waiting') || [], rom = all.find(f => f.rom);
  if (rom && !(S.onb && S.onb.phase === 'busy')) {   // the game itself: a game data to add
    const p = profileById(S.data.selected);
    S.onbOpen = !firstRun();
    await onbStart({ file: rom.rom, profile: p && !p.rom ? p.id : '' });   // (a profile keeps the one it plays)
    await Bridge.call('files.forget', { keys: all.filter(f => f.rom).map(f => f.key) });
    moreFiles = !S.onb;
    return;
  }
  if (firstRun()) return;   // (the first game data first: the others are asked about once it is there)
  const mods = all.filter(f => f.mod), files = all.filter(f => !f.mod);
  if (mods.length) { const r = await run('files.mods', { keys: mods.map(f => f.key) }); if (r) await afterAdd(r); }
  if (!files.length) return;
  const forget = () => Bridge.call('files.forget', { keys: files.map(f => f.key) });
  const named = files.length === 1 ? `“${files[0].name}”` : `these ${files.length} files`;
  const may = files[0].profiles.filter(p => files.every(f => f.profiles.some(q => q.id === p.id)));
  if (!may.length) {
    await forget();
    await ask({ title: `No profile opens ${named}`, text: 'None of your profiles has a mod for this kind of file. Add the mod it was made for to a profile, then open the file again.', buttons: ['OK'], main: 0 });
    return;
  }
  const playing = S.data.playing, give = async id => { for (const f of files) await Bridge.call('files.give', { key: f.key, profile: id }); };
  if (playing) {
    if (may.some(p => p.id === playing)) { await give(playing); toast(`Given to the game: ${files.map(f => f.name).join(', ')}`); return; }
    await forget();
    await ask({ title: `The profile being played does not open ${named}`, text: `Close the game, then open the file again with ${may.map(p => p.name).join(' or ')}.`, buttons: ['OK'], main: 0 });
    return;
  }
  const first = (may.find(p => p.id === S.data.selected) || may[0]).id;
  const text = `The game starts${may.length > 1 ? '' : ` with the profile ${may[0].name}`} and shows ${files.length > 1 ? 'them' : 'it'}.`;
  const id = may.length > 1
    ? await pickOne({ title: `Open ${named}?`, text: `${text} With which profile?`, go: `${I.play} Play`, sel: first, items: may.map(p => ({ id: p.id, name: p.name, note: p.mods.join(', ') })) })
    : await ask({ title: `Open ${named}?`, text, buttons: ['Cancel', 'Play'], main: 1 }) === 1 ? first : null;
  if (!id) { await forget(); return; }
  await give(id);
  await ACTS.play({ dataset: { p: id } });
}
Bridge.on((evt, names) => {
  if (evt === 'files') takeFiles();
  if (evt === 'files.given') toast(`Given to the game: ${names.join(', ')}`);
});
document.addEventListener('input', e => {
  const id = e.target.id;
  if (id !== 'modsearch' && id !== 'pmodsearch' && id !== 'catsearch') return;
  if (id === 'modsearch') S.modSearch = e.target.value; else if (id === 'catsearch') S.catSearch = e.target.value; else S.pmodSearch = e.target.value;
  const pos = e.target.selectionStart;
  S.keepScroll = true;
  render();
  const box = document.getElementById(id);
  if (box) { box.focus(); box.setSelectionRange(pos, pos); }
});

// Escape closes the card over the page (not while it works)
document.addEventListener('keydown', e => { if (e.key === 'Escape' && S.onbOpen && !document.querySelector('.dlg-bg:not(.onb-over)')) ACTS.onbCancel(); });

// A phone's Back: closes what is open, else goes to the page this one was opened from; false when there is nothing left
// to go back to (the app is left).
window.__back = () => {
  if (document.querySelector('.dlg-bg')) {
    (document.activeElement || document.body).dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    return true;
  }
  return !!S.data && !firstRun() && phBack();
};
// the ring around what has the focus: on a phone, only while a controller or a keyboard moves it
document.addEventListener('keydown', e => { if (/^(Arrow|Tab)/.test(e.key)) document.documentElement.classList.add('keys'); }, true);
document.addEventListener('pointerdown', () => document.documentElement.classList.remove('keys'), true);
// a finger leaves the pointer's looks on what it touched: a phone has none of them
if (document.documentElement.classList.contains('android'))
  for (const sheet of document.styleSheets)
    for (let i = sheet.cssRules.length - 1; i >= 0; i--) {
      const rule = sheet.cssRules[i];
      if (!rule.selectorText || !rule.selectorText.includes(':hover')) continue;
      const left = rule.selectorText.split(/,(?![^(]*\))/).filter(x => !x.includes(':hover'));
      if (left.length) rule.selectorText = left.join(','); else sheet.deleteRule(i);
    }

// no zoom, no browser keys: it must feel like a program
document.addEventListener('wheel', e => { if (e.ctrlKey) e.preventDefault(); }, { passive: false });
document.addEventListener('keydown', e => {
  if ((e.ctrlKey || e.metaKey) && ['+', '-', '=', '0', 'r', 'p', 'f', 'g', 'u', 's'].includes(e.key.toLowerCase())) e.preventDefault();
  if (e.key === 'F5' || e.key === 'F3' || e.key === 'F7' || (e.key === 'F12' && !window.TF_DEVTOOLS)) e.preventDefault();
});
document.addEventListener('dragstart', e => { if (!e.target.closest('textarea,input')) e.preventDefault(); });
Bridge.on((evt, data) => { if (evt === 'state') setState(data); });
// a profile asked for at the start (Steam, a shortcut) that cannot be played: why
Bridge.on((evt, data) => { if (evt === 'notice') ask({ title: 'The game did not start', text: data, main: 0 }); });
// the game stopped on an error (now, or while the launcher was closed): its report, to be sent
Bridge.on(evt => { if (evt === 'game.over') { optionsAgain(); tellCrash(); } });
// (the options may have been changed in the game: read again, else the page showed the old ones)
function optionsAgain() {
  if (S.optFor && optionsShown()) loadOptions(S.optFor); else S.optFor = null;
}
async function tellCrash() {
  let c = null;
  try { c = await Bridge.call('crash.next'); } catch (e) { }
  if (!c) return;
  const n = await ask({ title: 'The game stopped on an error', buttons: ['Close', folderWords(), 'Copy the report'], main: 2, wide: true,
    text: `Sorry about that. A report was written in the folder of the profile “${c.name}” (${c.file}): what happened, your system and the mods that were on. Sent with a few words on what you were doing, on Triforge's Discord or its GitHub page, it helps to correct the error.`,
    html: `<textarea class="crash-t" readonly aria-label="The report" rows="9">${esc(c.text)}</textarea>` });
  if (n === 1) run('folder', { profile: c.profile });
  if (n === 2) toast(copyText(c.text) ? '✓ Report copied' : 'It could not be copied: the file is in the folder of the profile.');
}
function copyText(text) {
  const t = document.createElement('textarea');
  t.value = text;
  t.style.cssText = 'position:fixed;opacity:0';
  document.body.appendChild(t);
  t.select();
  let done = false;
  try { done = document.execCommand('copy'); } catch (e) { }
  t.remove();
  return done;
}
Bridge.on((evt, data) => { if (evt === 'profiles.progress' && progressDlg) progressDlg.set(data.f, ''); });
Bridge.on((evt, data) => { if (evt === 'update.progress' && progressDlg) progressDlg.set(data.f, data.done ? 'Putting it in place… Triforge opens again by itself.' : updating()); });
// a download going on: its dialog told how far it is; the catalogue read behind the page: the lists that show it again
Bridge.on((evt, data) => {
  if (evt === 'download' && progressDlg) progressDlg.set(data.f, `${data.name} ${data.version}` + (data.count > 1 ? ` · ${data.index} of ${data.count}` : ''));
  if (evt === 'catalog') { if (S.page === 'browse') loadCatalog(); if (S.page === 'mods') loadMods(); if (S.page === 'mod' && S.mod && !S.mod.remoteAsked) loadMod(S.modId); }
});

// ------------------------------------------------------------------ the interface's pictures and font
// Inside the program they come through the bridge (base64); outside (the tests' pages) from the files beside the page.
let LOGO = '__LOGO__'.startsWith('data:') ? '__LOGO__' : 'img/logo.png';
if (!LOGO.startsWith('data:')) document.getElementById('splashlogo').src = LOGO;
const fromBase64 = b => Uint8Array.from(atob(b), c => c.charCodeAt(0));
// the GD Editor's New project: its three pictures, as CSS variables (--pk-empty, --pk-game, --pk-example)
const PROJECT_PICTURES = ['empty', 'game', 'example'];
async function loadAssets() {
  const root = document.documentElement.style;
  if (!(window.external && typeof window.external.sendMessage === 'function')) {
    PROJECT_PICTURES.forEach(k => root.setProperty('--pk-' + k, `url(img/project-${k}.jpg)`));
    return;
  }
  PROJECT_PICTURES.forEach(async k => {
    try {
      const p = await Bridge.call('asset', { name: `img/project-${k}.jpg` });
      if (p) root.setProperty('--pk-' + k, `url(data:${p.type};base64,${p.base64})`);
    } catch (e) { /* the card keeps its plain colour */ }
  });
  const fonts = [['Nunito', 'Nunito.ttf', {}], ['Fraunces', 'Fraunces.ttf', {}], ['Fraunces', 'Fraunces-Italic.ttf', { style: 'italic' }]];
  await Promise.all(fonts.map(async ([family, file, desc]) => {
    try {
      const font = await Bridge.call('asset', { name: 'fonts/' + file });
      const face = new FontFace(family, fromBase64(font.base64).buffer, { weight: '100 1000', ...desc });
      document.fonts.add(await face.load());
    } catch (e) { /* the page still works with the system's font */ }
  }));
}

// The titles' font has no Cyrillic letters: those of the nearest one take their place in it, asked for once a language needs them.
let cyrillicAsked = false;
async function cyrillicTitles() {
  if (cyrillicAsked || !(window.external && typeof window.external.sendMessage === 'function')) return;
  cyrillicAsked = true;
  try {
    const font = await Bridge.call('asset', { name: 'fonts/Vollkorn-Bold.ttf' });
    const face = new FontFace('Fraunces', fromBase64(font.base64).buffer, { weight: '100 1000', unicodeRange: 'U+0400-04FF' });
    document.fonts.add(await face.load());
  } catch (e) { cyrillicAsked = false; }
}

// Every picture of a part of the page decoded and every clip able to play, or a few seconds at most.
function ready(root) {
  const imgs = [...root.querySelectorAll('img')].map(i => i.decode ? i.decode().catch(() => {}) : Promise.resolve());
  const vids = [...root.querySelectorAll('video')].map(v => v.readyState >= 4 ? Promise.resolve()
    : new Promise(r => { v.addEventListener('canplaythrough', r, { once: true }); v.addEventListener('error', r, { once: true }); }));
  return Promise.race([Promise.all([...imgs, ...vids, document.fonts.ready]), new Promise(r => setTimeout(r, 8000))]);
}

// ------------------------------------------------------------------ start
(async () => {
  await loadAssets();
  try { speak(await Bridge.call('language', { system: navigator.language }) || S.lang); } catch (e) { /* in English */ }
  const h = location.hash.slice(1);
  if (h.startsWith('mod/')) { S.page = 'mod'; S.modId = decodeURIComponent(h.slice(4)); }
  else if (h.startsWith('cmod/')) { S.page = 'mod'; S.modFrom = 'browse'; S.modId = decodeURIComponent(h.slice(5)); }
  else if (h.startsWith('modv/')) { S.page = 'mod'; S.modFrom = 'browse'; S.modTab = 'versions'; S.modId = decodeURIComponent(h.slice(5)); }
  else if (h === 'saves') S.page = 'profiles';
  else if (h.startsWith('profile/')) {
    const [id, tab] = h.slice(8).split('/');
    S.page = 'profile'; S.profile = decodeURIComponent(id); S.ptab = ['options', 'achievements', 'mods'].includes(tab) ? tab : 'overview';
  }
  else if (h) S.page = h;
  if (S.ptab === 'options' && window.TF_MOCK_OPTIONS) { S.opt = JSON.parse(JSON.stringify(window.TF_MOCK_OPTIONS)); S.optFor = S.profile; }
  const shown = Date.now();
  const what = () => {};
  what('Reading your profiles…');
  const data = await Bridge.call('ready', {});
  what('Reading the news…');
  try {
    const n = await Promise.race([Bridge.call('news', {}), new Promise(r => setTimeout(() => r(null), 6000))]);
    S.news = (n && n.items) || [];
    S.update = (n && n.update) || null;
    S.canUpdate = !!(n && n.canUpdate);
  } catch (e) { S.news = []; }
  if (!h && data && data.launcher) {
    const sp = data.launcher.startPage;
    if (sp === 'profiles') S.page = 'profiles';
    else if (sp === 'profile' && data.selected) { S.page = 'profile'; S.profile = data.selected; }
  }
  setState(data);
  applyLauncher();
  if (S.page === 'mods') await loadMods();
  if (S.page === 'mod') await loadMod(S.modId);
  if (S.page === 'browse') await loadCatalog();
  if (!data) render();
  what('Getting the pictures ready…');
  await Promise.race([mountClips(document.getElementById('app')), new Promise(r => setTimeout(r, 8000))]);
  await ready(document.getElementById('app'));
  const rest = 1400 - (Date.now() - shown);   // never a flash: the start screen stays a moment
  if (rest > 0) await new Promise(r => setTimeout(r, rest));
  const sp = document.getElementById('splash');
  sp.classList.add('gone');
  setTimeout(async () => { sp.remove(); await tellCrash(); await tellUpdate(); await goOn(); takeFiles(); }, 700);
  setTimeout(() => Bridge.call('rendered', { page: S.page, profiles: data ? data.profiles.length : -1, cards: document.querySelectorAll('.pcard').length,
    font: document.fonts.check('14px Nunito') && document.fonts.check('20px Fraunces'), logo: !!document.querySelector('.nlogo')?.naturalWidth,
    icons: [...document.querySelectorAll('.row-ic img')].filter(i => i.naturalWidth > 0).length }), 1500);

})();
