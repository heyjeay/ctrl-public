// Pairing: a QR code with everything the phone needs, plus a 6-digit PIN for typing it in by hand.
// The QR code is shown on the pairing page (http://localhost:<port>/pair, this PC only) and, when the
// agent runs in a terminal, printed there too.

import { randomInt } from 'node:crypto';
import os from 'node:os';

import QRCode from 'qrcode';

import { log } from './log.js';

const MAX_PIN_FAILURES = 5;
const PIN_LOCKOUT_MS = 60_000;

const VIRTUAL_ADAPTER = /vEthernet|VirtualBox|VMware|Hyper-V|WSL|Loopback|Bluetooth|Npcap|TAP-|vpn/i;

/** LAN IPv4 addresses, the most likely Wi-Fi/Ethernet address first. */
export function lanAddresses() {
  const scored = [];
  for (const [name, entries] of Object.entries(os.networkInterfaces())) {
    for (const entry of entries ?? []) {
      if (entry.family !== 'IPv4' || entry.internal) continue;
      const ip = entry.address;
      if (ip.startsWith('169.254.')) continue; // link-local, no DHCP
      let score = 0;
      if (/^192\.168\./.test(ip)) score += 3;
      else if (/^10\./.test(ip) || /^172\.(1[6-9]|2\d|3[01])\./.test(ip)) score += 2;
      else if (/^100\.(6[4-9]|[7-9]\d|1[01]\d|12[0-7])\./.test(ip)) score += 1; // Tailscale / CGNAT
      if (VIRTUAL_ADAPTER.test(name)) score -= 5;
      scored.push({ ip, score });
    }
  }
  return scored.sort((a, b) => b.score - a.score).map((s) => s.ip).slice(0, 4);
}

export class Pairing {
  #config;
  #pin = Pairing.#newPin();
  #failures = 0;
  #lockedUntil = 0;

  constructor(config) {
    this.#config = config;
  }

  static #newPin() {
    return String(randomInt(0, 1_000_000)).padStart(6, '0');
  }

  get pin() {
    return this.#pin;
  }

  hosts() {
    const { host } = this.#config;
    return host === '0.0.0.0' || host === '::' ? lanAddresses() : [host];
  }

  url() {
    const params = new URLSearchParams({
      v: '1',
      n: this.#config.name,
      h: this.hosts().join(','),
      p: String(this.#config.port),
      t: this.#config.token,
    });
    return `ctrl://pair?${params}`;
  }

  /** What the pairing page shows. The QR code holds the token: only ever send this to this PC. */
  async info() {
    return {
      name: this.#config.name,
      hosts: this.hosts(),
      port: this.#config.port,
      pin: this.#pin,
      qr: await QRCode.toString(this.url(), {
        type: 'svg',
        margin: 1,
        errorCorrectionLevel: 'M',
        color: { dark: '#0b1220', light: '#ffffff' },
      }),
    };
  }

  /** Checks a PIN typed on the phone. Returns the token, or throws with a user-facing message. */
  redeem(pin, address) {
    const now = Date.now();
    if (now < this.#lockedUntil) {
      throw new Error(`Too many wrong PINs. Try again in ${Math.ceil((this.#lockedUntil - now) / 1000)} s.`);
    }
    if (typeof pin !== 'string' || pin.trim() !== this.#pin) {
      this.#failures += 1;
      log.warn(`wrong pairing PIN from ${address} (${this.#failures}/${MAX_PIN_FAILURES})`);
      if (this.#failures >= MAX_PIN_FAILURES) {
        this.#failures = 0;
        this.#lockedUntil = now + PIN_LOCKOUT_MS;
        this.#pin = Pairing.#newPin();
        log.warn('pairing locked for 60 s; the pairing page shows the new PIN');
      }
      throw new Error('Wrong PIN.');
    }
    this.#failures = 0;
    log.info(`paired a new phone from ${address} with the PIN`);
    return this.#config.token;
  }

  /** In a terminal: the QR code and PIN. In the background (the CTRL tray app): where to find them. */
  async print() {
    const pageUrl = `http://localhost:${this.#config.port}/pair`;
    if (!process.stdout.isTTY) {
      log.info(`pairing page: ${pageUrl}`);
      return;
    }
    const hosts = this.hosts();
    const qr = await QRCode.toString(this.url(), { type: 'terminal', small: true, errorCorrectionLevel: 'L' });
    console.log('');
    console.log('  Pair your phone: open CTRL, tap "Scan QR Code" and point it at this code.');
    console.log(qr);
    console.log(`  Or pair by hand:  address ${hosts[0] ?? '(no network found)'}   port ${this.#config.port}   PIN ${this.#pin}`);
    if (hosts.length > 1) console.log(`  Other addresses:  ${hosts.slice(1).join(', ')}`);
    console.log(`  Pairing page:     ${pageUrl}`);
    console.log('');
  }
}
