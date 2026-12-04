// The pairing page: http://localhost:<port>/pair shows the QR code the CTRL app scans, the PIN for
// pairing by hand, and whether a phone is connected. The CTRL tray app opens it.
//
// The QR code carries the pairing token, so the page is served to this PC only: requests must come
// from the loopback address AND name localhost in the Host header (which stops DNS-rebinding tricks
// from a web page in the browser). Everyone else gets a plain 404.

import { readFileSync } from 'node:fs';
import path from 'node:path';

import { AGENT_ROOT } from './config.js';
import { log } from './log.js';

const LOOPBACK = new Set(['127.0.0.1', '::1', '::ffff:127.0.0.1']);

const SECURITY_HEADERS = {
  'Cache-Control': 'no-store',
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'no-referrer',
  'Content-Security-Policy':
    "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'",
};

let logo = null;
try {
  logo = readFileSync(path.join(AGENT_ROOT, 'assets', 'logo.png'));
} catch {
  log.debug('assets/logo.png missing: the pairing page shows no logo');
}

/** Handles plain HTTP requests on the agent's port. WebSocket upgrades never reach this. */
export function createPairingHandler({ config, pairing, connectedPhones }) {
  const allowedHosts = new Set([`localhost:${config.port}`, `127.0.0.1:${config.port}`, `[::1]:${config.port}`]);

  return async (req, res) => {
    const local = LOOPBACK.has(req.socket.remoteAddress ?? '') && allowedHosts.has((req.headers.host ?? '').toLowerCase());
    if (!local || req.method !== 'GET') {
      res.writeHead(404, { 'Content-Type': 'text/plain; charset=utf-8' }).end('Not found');
      return;
    }

    const pathname = new URL(req.url ?? '/', 'http://localhost').pathname;
    try {
      if (pathname === '/') {
        res.writeHead(302, { Location: '/pair', ...SECURITY_HEADERS }).end();
      } else if (pathname === '/pair') {
        res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', ...SECURITY_HEADERS }).end(PAGE);
      } else if (pathname === '/pair.json') {
        const body = JSON.stringify({ ...(await pairing.info()), connected: connectedPhones() });
        res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8', ...SECURITY_HEADERS }).end(body);
      } else if (pathname === '/logo.png' && logo) {
        res.writeHead(200, { 'Content-Type': 'image/png', ...SECURITY_HEADERS }).end(logo);
      } else {
        res.writeHead(404, { 'Content-Type': 'text/plain; charset=utf-8' }).end('Not found');
      }
    } catch (err) {
      log.debug('pairing page failed:', err.message);
      res.writeHead(500, { 'Content-Type': 'text/plain; charset=utf-8' }).end('Something went wrong');
    }
  };
}

const PAGE = /* html */ `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Pair your iPhone · CTRL</title>
<link rel="icon" href="/logo.png">
<style>
  :root { color-scheme: dark; --bg: #0b1017; --card: rgba(255,255,255,0.06); --line: rgba(255,255,255,0.12);
          --text: #f3f6fa; --dim: rgba(225,232,242,0.66); --steel: #9fb4cc; }
  * { box-sizing: border-box; }
  body { margin: 0; min-height: 100vh; font: 16px/1.5 system-ui, -apple-system, "Segoe UI", sans-serif; color: var(--text);
         background: radial-gradient(1200px 700px at 15% -10%, #26364a 0%, transparent 60%),
                     radial-gradient(900px 600px at 110% 110%, #1d2a3a 0%, transparent 55%), var(--bg);
         display: grid; place-items: center; padding: 32px 16px; }
  main { width: min(920px, 100%); display: grid; grid-template-columns: 1fr 340px; gap: 40px; align-items: center; }
  @media (max-width: 760px) { main { grid-template-columns: 1fr; } }
  header { display: flex; align-items: center; gap: 14px; margin-bottom: 28px; }
  header img { width: 52px; height: 52px; }
  header span { color: var(--dim); font-size: 15px; }
  h1 { font-size: 34px; line-height: 1.15; margin: 0 0 12px; letter-spacing: -0.02em; }
  p { margin: 0 0 18px; color: var(--dim); }
  ol { margin: 0 0 24px; padding: 0; list-style: none; counter-reset: step; }
  li { counter-increment: step; display: flex; gap: 12px; margin: 0 0 12px; }
  li::before { content: counter(step); flex: none; width: 26px; height: 26px; border-radius: 50%; display: grid; place-items: center;
               font-size: 13px; font-weight: 600; background: var(--card); border: 1px solid var(--line); }
  .card { background: var(--card); border: 1px solid var(--line); border-radius: 28px; padding: 22px;
          backdrop-filter: blur(24px); box-shadow: 0 30px 80px rgba(0,0,0,0.35); }
  .qr { background: #fff; border-radius: 18px; padding: 10px; aspect-ratio: 1; display: grid; place-items: center; }
  .qr svg { width: 100%; height: 100%; display: block; }
  dl { display: grid; grid-template-columns: auto 1fr; gap: 6px 16px; margin: 18px 4px 0; font-size: 15px; }
  dt { color: var(--dim); }
  dd { margin: 0; font-variant-numeric: tabular-nums; font-weight: 600; text-align: right; }
  .pin { letter-spacing: 0.18em; }
  .status { display: flex; align-items: center; gap: 10px; padding: 12px 16px; border-radius: 999px; background: var(--card);
            border: 1px solid var(--line); width: fit-content; font-size: 15px; }
  .dot { width: 9px; height: 9px; border-radius: 50%; background: var(--steel); animation: pulse 1.6s ease-in-out infinite; }
  .ok .dot { background: #7ee0a1; animation: none; }
  @keyframes pulse { 50% { opacity: 0.35; } }
  small { display: block; margin-top: 18px; color: var(--dim); font-size: 13px; }
</style>
</head>
<body>
<main>
  <section>
    <header><img src="/logo.png" alt=""><span id="pc">CTRL for Windows</span></header>
    <h1>Pair your iPhone</h1>
    <p>Your iPhone and this PC need to be on the same Wi-Fi or network.</p>
    <ol>
      <li><span>Open <strong>CTRL</strong> on your iPhone.</span></li>
      <li><span>Tap <strong>Scan QR Code</strong> and point the camera at the code.</span></li>
      <li><span>If Windows asks whether Node.js may use the network, allow it on <strong>private networks</strong>.</span></li>
    </ol>
    <div class="status" id="status"><span class="dot"></span><span id="status-text">Waiting for your iPhone…</span></div>
    <small>This page is only available on this PC. Keep the code private: it lets a phone control this computer.</small>
  </section>
  <aside class="card">
    <div class="qr" id="qr" aria-label="Pairing QR code"></div>
    <dl>
      <dt>Address</dt><dd id="address">…</dd>
      <dt>Port</dt><dd id="port">…</dd>
      <dt>PIN</dt><dd id="pin" class="pin">…</dd>
    </dl>
  </aside>
</main>
<script>
  let lastQr = '';
  async function refresh() {
    try {
      const res = await fetch('/pair.json', { cache: 'no-store' });
      if (!res.ok) throw new Error(res.status);
      const info = await res.json();
      if (info.qr !== lastQr) { document.getElementById('qr').innerHTML = info.qr; lastQr = info.qr; }
      document.getElementById('pc').textContent = 'CTRL for Windows on ' + info.name;
      document.getElementById('address').textContent = info.hosts[0] || 'No network found';
      document.getElementById('port').textContent = info.port;
      document.getElementById('pin').textContent = info.pin;
      const status = document.getElementById('status');
      status.classList.toggle('ok', info.connected > 0);
      document.getElementById('status-text').textContent = info.connected > 0
        ? (info.connected === 1 ? 'Your iPhone is connected' : info.connected + ' phones are connected')
        : 'Waiting for your iPhone…';
    } catch {
      document.getElementById('status-text').textContent = 'CTRL is not running. Start it from the Start menu.';
    }
  }
  refresh();
  setInterval(refresh, 2000);
</script>
</body>
</html>
`;
