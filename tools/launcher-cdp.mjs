// node tools/launcher-cdp.mjs PORT "expression" [shot.png]: the launcher started with --DEVPORT=PORT (hidden, run-hidden.ps1):
// evaluates in its real page (the system's web view, through its debugging port), prints the result; with a file, saves
// a picture of the page (the window itself does not draw on the hidden desktop, the page does).
import { writeFileSync } from 'node:fs';
const [port, expr, shot] = process.argv.slice(2);
const list = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
const page = list.find(p => p.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl);
let n = 0;
const send = (method, params) => new Promise(res => { const id = ++n; waits[id] = res; ws.send(JSON.stringify({ id, method, params })); });
const waits = {};
ws.onmessage = e => { const m = JSON.parse(e.data); if (waits[m.id]) { waits[m.id](m); delete waits[m.id]; } };
ws.onopen = async () => {
  const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true });
  console.log(JSON.stringify(r.result?.result?.value ?? r.result ?? r.error));
  if (shot) {
    const s = await send('Page.captureScreenshot', { format: 'png' });
    if (s.result?.data) { writeFileSync(shot, Buffer.from(s.result.data, 'base64')); console.log('shot saved'); }
    else console.log('no shot', JSON.stringify(s.error));
  }
  process.exit(0);
};
setTimeout(() => { console.log('timeout'); process.exit(1); }, 15000);
