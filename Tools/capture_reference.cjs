// Capture the unmodified, single-file reference using Chrome DevTools (Node 22+).
const { spawn } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const chrome = process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const out = path.resolve(process.argv[2] || 'Docs/Parity');
const width = Number(process.argv[3] || 452), height = Number(process.argv[4] || 769);
const temp = process.env.LOCALAPPDATA ? path.join(process.env.LOCALAPPDATA, 'Temp', 'opencode') : require('node:os').tmpdir();
const profile = fs.mkdtempSync(path.join(temp, 'astro-reference-'));
const child = spawn(chrome, ['--headless', '--enable-unsafe-swiftshader', '--remote-debugging-port=0', `--user-data-dir=${profile}`, 'about:blank'], { stdio: ['ignore','ignore','pipe'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
async function run() {
  const url = await new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Chrome startup timeout')), 10000);
    child.on('error', reject);
    child.stderr.on('data', data => { const m = String(data).match(/DevTools listening on ws:\/\/([^/]+)/); if (m) { clearTimeout(timer); resolve(`http://${m[1]}`); } });
  });
  const targets = await (await fetch(`${url}/json/list`)).json();
  const ws = new WebSocket(targets.find(x => x.type === 'page').webSocketDebuggerUrl);
  await new Promise((r,j) => { ws.onopen = r; ws.onerror = j; });
  let id = 0;
  const pending = new Map();
  ws.onmessage = e => { const msg = JSON.parse(e.data); const fn = pending.get(msg.id); if (fn) { pending.delete(msg.id); fn(msg); } };
  const send = (method, params = {}) => new Promise((resolve,reject) => { const key = ++id; pending.set(key, m => m.error ? reject(new Error(JSON.stringify(m.error))) : resolve(m.result)); ws.send(JSON.stringify({id:key,method,params})); });
  const evaluate = async expression => { const r = await send('Runtime.evaluate',{expression,returnByValue:true}); if(r.exceptionDetails) throw new Error(r.exceptionDetails.text); return r.result.value; };
  const selectors = ['.landing-inner','.landing-header','.brand-name','.js-theme-toggle','#webgl-container','.landing-main h1','.lede','#btn-mode-sim','#btn-mode-ar','.landing-footer','.visual-credits summary','#app-header','#floating-controls','#control-dock','#catalog-drawer','#info-card'];
  fs.mkdirSync(out, {recursive:true});
  async function capture(name) {
    const boxes = await evaluate(`Object.fromEntries(${JSON.stringify(selectors)}.map(s=>{const el=document.querySelector(s);if(!el)return [s,null];const {x,y,width,height}=el.getBoundingClientRect(), c=getComputedStyle(el);return [s,{x,y,width,height,font:c.fontFamily,size:c.fontSize,lineHeight:c.lineHeight,color:c.color,visibility:c.visibility}]}))`);
    fs.writeFileSync(path.join(out, `html-${name}-${width}x${height}.json`), JSON.stringify(boxes,null,2));
    const shot = await send('Page.captureScreenshot',{format:'png'});
    fs.writeFileSync(path.join(out, `html-${name}-${width}x${height}.png`), Buffer.from(shot.data,'base64'));
  }
  await send('Emulation.setDeviceMetricsOverride',{width,height,deviceScaleFactor:1,mobile:false});
  await send('Emulation.setEmulatedMedia',{features:[{name:'prefers-reduced-motion',value:'reduce'}]});
  await send('Page.navigate',{url:pathToFileURL(path.resolve(__dirname,'../../Refrence/Astro-Space-v1.1.1.html')).href});
  await evaluate('new Promise(resolve => { if(document.readyState === "complete")resolve();else window.addEventListener("load",resolve,{once:true}); })').catch(()=>{});
  await wait(1800);
  await capture('home');
  await evaluate('document.querySelector("#btn-mode-sim").click()');
  await wait(1100);
  await capture('explore');
  await evaluate('document.querySelector("#btn-catalog").click()');
  await wait(300);
  await capture('catalog');
  await evaluate('document.querySelector("[data-obj-id=earth]").click()');
  await wait(1400);
  await capture('earth');
  ws.close();
}
const deadline = setTimeout(() => { child.kill(); process.exit(1); }, 25000);
run().catch(e => { console.error(e); process.exitCode = 1; }).finally(() => { clearTimeout(deadline); child.kill(); });
