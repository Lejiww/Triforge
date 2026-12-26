// The controller in the launcher. The cross or the left stick moves the ring to the nearest control that way; two buttons press it and
// go back, at the same places as in the game's own menus (the right one presses, the bottom one goes back, or the other way round where
// the player chose so for the chosen profile's menus: the game's Buttons page, Confirm); the shoulders turn the menu's
// pages, the right stick scrolls, and a field to fill opens a keyboard on the screen. Nothing is listened to while a game is played, nor while
// another program is in front. (Android has no use for it: the system gives its page a controller as keys.)
'use strict';

const PAD = (() => {
  const HOLD = 400, AGAIN = 90;   // milliseconds: before a way held repeats, then between two
  const WAYS = { up: [0, -1], down: [0, 1], left: [-1, 0], right: [1, 0] };
  const root = document.documentElement;
  let on = false, armed = false, looping = false, held = null, since = 0, times = 0, before = [], last = null, menuFrom = null, inMenu = false, where = '', id = '';

  // ---- what can be reached: the dialog on top, else the menu that is open, else the page
  const isMenu = s => s.classList.contains('menu');
  const scope = () => [...document.querySelectorAll('.dlg-bg')].pop() || document.querySelector('.menu') || document.getElementById('app');
  // (a value between its two arrows is one control, that left and right change: one of its arrows has the focus for both)
  const stepper = x => x.closest('.stepper');
  const controls = s => [...s.querySelectorAll('button, input, select, textarea, a[href], [tabindex]')]
    .filter(x => !x.disabled && x.tabIndex >= 0 && x.offsetParent !== null && getComputedStyle(x).visibility !== 'hidden')
    .filter((x, i, all) => !stepper(x) || x === (stepper(x).contains(document.activeElement) && !document.activeElement.disabled ? document.activeElement : all.find(y => stepper(y) === stepper(x))));
  // where it is seen (a box to tick: its whole line)
  const seenAs = x => x.type === 'checkbox' && x.closest('label') || stepper(x) || x;
  const rectOf = x => seenAs(x).getBoundingClientRect();
  const current = s => { const a = document.activeElement; return a && s.contains(a) && a.tabIndex >= 0 && !a.disabled ? a : null; };
  const scroller = x => { for (let e = x; e; e = e.parentElement) if (e.scrollHeight > e.clientHeight + 4 && /auto|scroll/.test(getComputedStyle(e).overflowY)) return e; return null; };

  // the nearest control that way: how far it is, and three times how far aside (left and right: about the same height, never the page's other end)
  function nearest(list, a, [dx, dy]) {
    let best = null, least = Infinity;
    for (const x of list) {
      const b = rectOf(x);
      const far = dx > 0 ? b.left - a.right : dx < 0 ? a.left - b.right : dy > 0 ? b.top - a.bottom : a.top - b.bottom;
      if (far < -6 || !b.width) continue;
      const aside = dx ? Math.max(0, b.top - a.bottom, a.top - b.bottom) : Math.max(0, b.left - a.right, a.left - b.right);
      if (dx && aside > 150) continue;
      const off = dx ? Math.abs(b.top + b.bottom - a.top - a.bottom) / 2 : Math.abs(b.left + b.right - a.left - a.right) / 2;
      const score = Math.max(0, far) + aside * 3 + off * 0.2;
      if (score < least) [best, least] = [x, score];
    }
    return best;
  }
  // the control reached from another by a way (a card holds buttons of its own: down goes in, up comes out)
  function next(s, from, way) {
    const list = controls(s).filter(x => x !== from), inside = list.filter(x => from.contains(x)), a = rectOf(from);
    if (way === 'down' && inside.length) return inside[0];
    const card = list.filter(x => x.contains(from)).pop();
    if (card) {
      const beside = nearest(list.filter(x => card.contains(x) && x !== card), a, WAYS[way]);
      if (beside) return beside;
      if (way === 'up') return card;
    }
    return nearest(list.filter(x => !x.contains(from) && !from.contains(x)), card && way !== 'down' ? rectOf(card) : a, WAYS[way]);
  }
  // where the ring begins: what is most wanted there
  function first(s) {
    const seen = x => { const b = rectOf(x); return b.bottom > 0 && b.top < innerHeight; };
    const list = controls(s), page = s.id === 'app' ? list.filter(x => x.closest('.main')) : list;
    const pick = q => page.find(x => x.matches(q) && seen(x));
    return isMenu(s) ? pick('.on') || page[0] : pick('.play') || pick('.btn.gold') || page.find(seen) || page[0] || list[0];
  }
  function focus(x) {
    if (!x) return;
    x.focus({ preventScroll: true });
    x = current(scope()) || x;   // (an option reached: its page is drawn again, with its help)
    seenAs(x).scrollIntoView({ block: 'nearest', inline: 'nearest' });
    last = rectOf(x);
  }
  // the ring is always somewhere: the page drawn again, a button gone or not pressable any more
  function keep() {
    const s = scope(), page = S.page + '/' + S.profile + '/' + S.modId, menu = isMenu(s);
    if (inMenu && !menu && menuFrom) { refocus(menuFrom); menuFrom = null; }
    inMenu = menu;
    const x = current(s);
    if (x) { last = rectOf(x); where = page; return x; }
    let to = null;
    if (last && where === page && s.id === 'app') {
      const cx = (last.left + last.right) / 2, cy = (last.top + last.bottom) / 2, away = x => { const b = rectOf(x); return Math.hypot((b.left + b.right) / 2 - cx, (b.top + b.bottom) / 2 - cy); };
      to = controls(s).reduce((m, x) => !m || away(x) < away(m) ? x : m, null);
    }
    where = page;
    focus(to || first(s));
    return current(s);
  }

  // ---- what the buttons do
  function move(way) {
    const x = keep();
    if (!x) return;
    const [dx, dy] = WAYS[way], value = stepper(x);
    if (dx && value) { value.querySelector(dx > 0 ? 'button:last-child' : 'button')?.click(); return; }
    // a text longer than its box is read first
    if (dy && scroller(x) === x && scroll(x, dy * 60)) return;
    const s = scope(), to = next(s, x, way), box = scroller(x) || s.querySelector('.main');
    // far below what is seen: the page scrolls there little by little (what is between is read)
    if (dy && box && box !== x) {
      const v = box.getBoundingClientRect(), b = to && box.contains(to) && rectOf(to);
      if ((!b || (dy > 0 ? b.top - v.bottom : v.top - b.bottom) > v.height * 0.4) && scroll(box, dy * Math.max(120, v.height * 0.3))) { last = rectOf(x); return; }
    }
    focus(to);
  }
  const scroll = (box, by) => { const y = box.scrollTop; box.scrollTop = y + by; return Math.abs(box.scrollTop - y) > 1; };
  function press() {
    const s = scope(), had = current(s), x = keep();
    if (!x || !had) return;   // (the ring was nowhere: it is shown first)
    if (x.tagName === 'SELECT') { x.selectedIndex = (x.selectedIndex + 1) % x.options.length; x.dispatchEvent(new Event('change', { bubbles: true })); return; }
    if (x.tagName === 'TEXTAREA' || x.tagName === 'INPUT' && x.type !== 'checkbox') { letters(x); return; }
    if (stepper(x)) { move('right'); return; }
    if (!isMenu(s) && x.tagName === 'BUTTON') menuFrom = focusKey(x);
    x.click();
  }
  function back() {
    const s = scope();
    if (s.keysOver) { s.keysOver(); return; }
    if (s.id !== 'app') { (current(s) || document.body).dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true })); return; }
    if (!S.data || firstRun()) return;
    const from = [...s.querySelectorAll('.main .crumb button.link')].pop();
    if (from) from.click(); else if (S.page !== 'home') go('home');
  }
  function shoulder(by) {
    const s = scope();
    if (isMenu(s) || s.keysOver) return;
    const list = [...s.querySelectorAll(s.id === 'app' ? '.nav button[data-go]' : '[role=tab]')].filter(x => !x.disabled);
    if (list.length < 2) return;
    list[(Math.max(0, list.findIndex(x => x.classList.contains('on'))) + by + list.length) % list.length].click();
  }

  // ---- the keyboard on the screen, for a field
  function letters(field) {
    const number = field.type === 'number', long = field.tagName === 'TEXTAREA', most = field.maxLength > 0 ? field.maxLength : 100000;
    const key = focusKey(field), bg = document.createElement('div');
    let text = field.value, big = !text && !number;
    bg.className = 'dlg-bg padkeys';
    const name = field.getAttribute('aria-label') || field.labels?.[0]?.textContent || '';
    const rows = number ? ['12345', '67890'] : ['1234567890', 'qwertyuiop', "asdfghjkl'", 'zxcvbnm,.-'];
    bg.innerHTML = `<div class="dlg"><h2>${esc(name)}</h2><div class="kt ${long ? 'long' : ''}"><span></span><i></i></div>
      ${rows.map(r => `<div class="kr">${[...r].map(c => `<button data-k="${esc(c)}">${esc(c)}</button>`).join('')}</div>`).join('')}
      <div class="kr">${number ? '' : '<button data-k="big">Capitals</button><button class="w" data-k="space">Space</button>'}${long ? '<button data-k="line">New line</button>' : ''}
        <button data-k="erase">Erase</button><button class="ok" data-k="ok">Done</button></div></div>`;
    const draw = () => {
      const t = bg.querySelector('.kt'), b = bg.querySelector('[data-k=big]');
      t.firstChild.textContent = text;
      t.scrollTop = t.scrollHeight;
      if (b) { b.classList.toggle('on', big); b.setAttribute('aria-pressed', big); }
      bg.querySelectorAll('.kr button').forEach(x => { if (x.dataset.k.length === 1) x.textContent = big ? x.dataset.k.toUpperCase() : x.dataset.k; });
    };
    const put = c => { if (text.length < most) text += big ? c.toUpperCase() : c; big = false; draw(); };
    const over = () => {
      window.removeEventListener('keydown', typed, true);
      bg.remove();
      release();
      const f = document.querySelector(key) || field;
      if (f.value !== text) { f.value = text; f.dispatchEvent(new Event('input', { bubbles: true })); f.dispatchEvent(new Event('change', { bubbles: true })); }
      refocus(key);
    };
    const act = k => k === 'ok' ? over() : k === 'erase' ? (text = [...text].slice(0, -1).join(''), draw()) : k === 'big' ? (big = !big, draw())
      : put(k === 'space' ? ' ' : k === 'line' ? '\n' : k);
    // (a real keyboard goes on typing in it)
    const typed = e => {
      if (e.ctrlKey || e.metaKey || e.altKey) return;
      const k = e.key === 'Escape' || e.key === 'Enter' && !e.target.dataset?.k ? 'ok' : e.key === 'Backspace' ? 'erase' : [...e.key].length === 1 && e.key !== ' ' && (!number || /\d/.test(e.key)) ? e.key : null;
      if (!k) return;
      e.preventDefault(); e.stopPropagation();
      if ([...k].length === 1) big = false;
      act(k);
    };
    bg.keysOver = over;
    bg.addEventListener('click', e => { const b = e.target.closest('[data-k]'); if (b) act(b.dataset.k); else if (e.target === bg) over(); });
    window.addEventListener('keydown', typed, true);
    document.body.appendChild(bg);
    draw();
    const release = modal(bg);
    bg.querySelector(`[data-k="${rows[1][0]}"]`).focus();
  }

  // ---- the signs of the controller held: the names its maker gave the buttons
  const nintendo = id => /057e|nintendo|switch|joy-con/i.test(id);
  // the bottom button presses: the game reads a controller's buttons by their names, and Nintendo's bottom one is B
  const bottomPresses = id => (S.data?.profiles?.find(p => p.id === S.data.selected)?.confirms || '') === (nintendo(id) ? 'B' : 'A');
  const names = id => { const [a, b, ...s] = signs(id); return bottomPresses(id) ? [b, a, ...s] : [a, b, ...s]; };
  const signs = id => /054c|sony|dualshock|dualsense|playstation/i.test(id) ? ['○', '✕', 'L1', 'R1'] : nintendo(id) ? ['A', 'B', 'L', 'R'] : ['B', 'A', 'LB', 'RB'];
  function hints(id) {
    let h = document.getElementById('padhints');
    if (!h) { h = document.createElement('div'); h.id = 'padhints'; h.setAttribute('aria-hidden', 'true'); document.body.appendChild(h); }
    const [a, b, l, r] = names(id);
    const page = scope().id === 'app' && !firstRun();
    const html = `<b>${a}</b>Choose` + (page && S.page === 'home' ? '' : `<b>${b}</b>Back`) + (page ? `<b class="s">${l}</b><b class="s">${r}</b>Page` : '');
    h.classList.toggle('top', scope().id !== 'app');
    if (h.innerHTML !== html) h.innerHTML = html;
  }
  function show(yes) { on = yes; root.classList.toggle('pad', yes); }

  // ---- reading it
  function read(gp) {
    const b = gp.buttons.map(x => x.pressed || x.value > 0.5), ax = gp.axes, hat = gp.mapping !== 'standard' && ax.length > 9 ? Math.round((ax[9] + 1) * 3.5) : -1;
    const x = ax[0] || 0, y = ax[1] || 0, side = Math.abs(x) > Math.abs(y);
    const way = b[12] || hat === 0 || !side && y < -0.6 ? 'up' : b[13] || hat === 4 || !side && y > 0.6 ? 'down' : b[14] || hat === 6 || side && x < -0.6 ? 'left' : b[15] || hat === 2 || side && x > 0.6 ? 'right' : null;
    const [press, back] = bottomPresses(gp.id) ? [b[0], b[1]] : [b[1], b[0]];
    return { way, press, back, l: b[4], r: b[5], any: b.some(Boolean) || !!way, scroll: Math.abs(ax[3] || 0) > 0.25 && gp.mapping === 'standard' ? ax[3] : 0, id: gp.id };
  }
  function tick(now) {
    const pads = [...(navigator.getGamepads?.() || [])].filter(g => g && g.connected);
    if (!pads.length) { looping = false; show(false); return; }
    requestAnimationFrame(tick);
    // (the game played, whatever is said of the focus: a system may leave it to this page with the game in front)
    if (S.data?.playing || !document.hasFocus() || document.getElementById('splash')) { armed = false; held = null; return; }
    const all = pads.map(read), p = all.find(q => q.any || q.scroll) || all[0];
    // back in front: what is still held from the game is not for here
    if (!armed) { armed = !all.some(q => q.any); before = p; return; }
    if (p.any || p.scroll) {
      id = p.id;
      if (!on) { show(true); hints(id); if (!p.scroll) { keep(); before = p; held = p.way; since = now; times = 0; return; } }
    }
    if (!on) return;
    if (p.scroll) { const s = scope(), box = scroller(current(s)) || s.querySelector('.main, .dlg, .tbody'); if (box) box.scrollTop += p.scroll * 16; }
    if (p.way !== held) { held = p.way; since = now; times = 0; if (held) move(held); }
    else if (held && now - since > HOLD + times * AGAIN) { times++; move(held); }
    const hit = k => p[k] && !before[k];
    hints(id);
    if (hit('press')) press(); else if (hit('back')) back(); else if (hit('l')) shoulder(-1); else if (hit('r')) shoulder(1);
    before = p;
    keep();
  }
  // A system may type keys of its own for the controller's buttons (Steam's desktop layout: Escape for one, Enter for the other): the
  // button does its work here already, that key does nothing. One that comes with no button is the player's: the ring goes, the next is taken.
  const typedKeys = new Set();
  const pressed = () => [...(navigator.getGamepads?.() || [])].some(g => g && g.connected && read(g).any);
  function typedForIt(e) {
    if (!typedKeys.has(e.code)) {
      if (e.type === 'keyup' || !on && !pressed() || !/^(Enter|NumpadEnter|Escape|Space|Tab|Backspace|Page|Arrow)/.test(e.code)) return false;
      typedKeys.add(e.code);
      let button = pressed();
      const until = performance.now() + 60, look = () => { button ||= pressed(); if (!button && performance.now() < until) setTimeout(look, 8); else if (!button) show(false); };
      look();
    }
    e.preventDefault();
    e.stopImmediatePropagation();
    return true;
  }
  const start = () => { if (!looping) { looping = true; requestAnimationFrame(tick); } };
  window.addEventListener('gamepadconnected', start);
  start();
  // the mouse or a key: its own ring again
  let mx = -1, my = -1;
  window.addEventListener('pointermove', e => { if (mx >= 0 && Math.hypot(e.screenX - mx, e.screenY - my) > 6) show(false); [mx, my] = [e.screenX, e.screenY]; }, true);
  window.addEventListener('pointerdown', () => show(false), true);
  window.addEventListener('keydown', e => { if (e.isTrusted && !typedForIt(e)) show(false); }, true);
  window.addEventListener('keyup', e => { if (e.isTrusted && typedForIt(e)) typedKeys.delete(e.code); }, true);
  return { scope, controls, next, first, focus, rectOf };
})();
