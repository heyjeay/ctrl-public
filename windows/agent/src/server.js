// WebSocket server the phone talks to.
//
// Handshake: the server greets every connection with a random nonce; the phone proves it knows the
// pairing token by answering with HMAC-SHA256(token, nonce). The token itself never crosses the
// network after pairing. A phone that only has the 6-digit PIN can trade it for the token first.
//
// Messages (JSON text frames):
//   phone -> agent  { id?, cmd, args }      id present = the phone wants { id, ok, data | error } back
//   agent -> phone  { event, data }         hello, volume, frame, screen.status

import { execFile } from 'node:child_process';
import { createHmac, randomBytes, timingSafeEqual } from 'node:crypto';
import http from 'node:http';
import os from 'node:os';

import { WebSocketServer } from 'ws';

import { CommandError, commands, normalizeVolume } from './commands.js';
import { log } from './log.js';
import { createPairingHandler } from './pair-page.js';
import { ScreenStreamer } from './screen.js';

const PROTOCOL = 1;
const AUTH_TIMEOUT_MS = 10_000;
const HEARTBEAT_MS = 15_000;
const VOLUME_POLL_MS = 1000;

class Session {
  authed = false;

  constructor(ws, address, ctx) {
    this.ws = ws;
    this.address = address;
    this.ctx = ctx;
    this.nonce = randomBytes(16).toString('hex');
    this.alive = true;
    this.authTimer = setTimeout(() => this.close(4001, 'authentication timed out'), AUTH_TIMEOUT_MS);

    ws.on('pong', () => {
      this.alive = true;
    });
    ws.on('message', (data, isBinary) => this.#onMessage(data, isBinary));
    ws.on('close', () => this.#onClose());
    ws.on('error', (err) => log.debug(`socket error from ${address}:`, err.message));

    this.sendEvent('hello', { nonce: this.nonce, name: ctx.config.name, version: ctx.version, protocol: PROTOCOL });
  }

  get bufferedAmount() {
    return this.ws.bufferedAmount;
  }

  sendRaw(text) {
    if (this.ws.readyState === this.ws.OPEN) this.ws.send(text);
  }

  sendEvent(event, data) {
    this.sendRaw(JSON.stringify({ event, data }));
  }

  close(code, reason) {
    try {
      this.ws.close(code, reason);
    } catch {
      this.ws.terminate();
    }
  }

  async #onMessage(data, isBinary) {
    if (isBinary) return this.close(1003, 'binary messages are not supported');
    let msg;
    try {
      msg = JSON.parse(data.toString('utf8'));
    } catch {
      return this.close(1007, 'invalid JSON');
    }
    if (!msg || typeof msg.cmd !== 'string') return this.close(1007, 'missing cmd');

    const reply = msg.id !== undefined && msg.id !== null;
    const respond = (ok, payload) => {
      if (!reply) return;
      this.sendRaw(JSON.stringify(ok ? { id: msg.id, ok: true, data: payload ?? null } : { id: msg.id, ok: false, error: payload }));
    };

    if (!this.authed) return this.#preAuth(msg, respond);

    const handler = Object.hasOwn(commands, msg.cmd) ? commands[msg.cmd] : undefined;
    if (!handler) return respond(false, `unknown command: ${msg.cmd}`);
    try {
      const result = await handler(msg.args ?? {}, this.ctx, { reply, session: this });
      respond(true, result);
    } catch (err) {
      if (!(err instanceof CommandError)) log.debug(`${msg.cmd} failed:`, err.message);
      respond(false, err.message);
    }
  }

  async #preAuth(msg, respond) {
    if (msg.cmd === 'pair') {
      try {
        const token = this.ctx.pairing.redeem(msg.args?.pin, this.address);
        respond(true, { token, name: this.ctx.config.name, port: this.ctx.config.port, hosts: this.ctx.pairing.hosts() });
      } catch (err) {
        respond(false, err.message);
      }
      return;
    }

    if (msg.cmd !== 'auth' || typeof msg.args?.mac !== 'string') {
      respond(false, 'not authenticated');
      return this.close(4001, 'not authenticated');
    }

    const expected = createHmac('sha256', this.ctx.config.token).update(this.nonce).digest();
    const received = Buffer.from(msg.args.mac, 'hex');
    if (received.length !== expected.length || !timingSafeEqual(received, expected)) {
      log.warn(`rejected ${this.address}: wrong pairing token (re-pair the phone)`);
      respond(false, 'This phone is not paired with this PC anymore. Pair it again.');
      return this.close(4003, 'unauthorized');
    }

    this.authed = true;
    clearTimeout(this.authTimer);
    this.ctx.sessions.add(this);
    this.ctx.onSessionsChanged();
    log.info(`phone connected from ${this.address} (${this.ctx.sessions.size} connected)`);
    try {
      respond(true, await this.ctx.getInfo());
    } catch (err) {
      respond(false, err.message);
    }
  }

  #onClose() {
    clearTimeout(this.authTimer);
    this.ctx.screen.stop(this);
    if (this.ctx.sessions.delete(this)) {
      this.ctx.onSessionsChanged();
      log.info(`phone disconnected (${this.address})`);
    }
  }
}

function queryRdp() {
  return new Promise((resolve) => {
    execFile(
      'reg',
      ['query', 'HKLM\\SYSTEM\\CurrentControlSet\\Control\\Terminal Server', '/v', 'fDenyTSConnections'],
      { windowsHide: true, timeout: 3000 },
      (err, stdout) => {
        if (err) return resolve({ enabled: null, port: 3389 });
        const m = /fDenyTSConnections\s+REG_DWORD\s+0x([0-9a-f]+)/i.exec(stdout);
        resolve({ enabled: m ? parseInt(m[1], 16) === 0 : null, port: 3389 });
      },
    );
  });
}

export function startServer({ config, helper, pairing, version }) {
  return new Promise((resolve, reject) => {
    const sessions = new Set();
    const screen = new ScreenStreamer(helper);
    let rdpCache = null;
    let volumeTimer = null;
    let lastVolume = null;
    let volumeBusy = false;

    const broadcast = (event, data) => {
      const text = JSON.stringify({ event, data });
      for (const s of sessions) s.sendRaw(text);
    };

    const publishVolume = (volume) => {
      lastVolume = volume;
      broadcast('volume', volume);
    };

    // Volume changes made on the PC itself (keyboard, flyout) show up on the phone within a second.
    // The poll only runs while a phone is connected, so an idle agent costs nothing.
    const pollVolume = async () => {
      if (volumeBusy) return;
      volumeBusy = true;
      try {
        const v = normalizeVolume(await helper.request('volume.get', [], 2000));
        if (!lastVolume || v.level !== lastVolume.level || v.muted !== lastVolume.muted) publishVolume(v);
      } catch {
        // no audio device, or helper restarting: try again next tick
      } finally {
        volumeBusy = false;
      }
    };

    const ctx = {
      config,
      version,
      helper,
      pairing,
      screen,
      sessions,
      publishVolume,
      onSessionsChanged() {
        if (sessions.size > 0 && !volumeTimer) {
          volumeTimer = setInterval(pollVolume, VOLUME_POLL_MS);
        } else if (sessions.size === 0 && volumeTimer) {
          clearInterval(volumeTimer);
          volumeTimer = null;
          lastVolume = null;
        }
      },
      async getInfo() {
        if (!rdpCache || Date.now() - rdpCache.at > 60_000) rdpCache = { at: Date.now(), value: await queryRdp() };
        const [monitors, volume, state] = await Promise.all([
          helper.request('monitors'),
          helper.request('volume.get').then(normalizeVolume, () => null),
          helper.request('state').catch(() => ({ locked: false })),
        ]);
        if (volume) lastVolume = volume;
        return {
          name: config.name,
          version,
          protocol: PROTOCOL,
          os: `Windows ${os.release()}`,
          monitors,
          volume,
          locked: state.locked,
          rdp: rdpCache.value,
          dryRun: config.dryRun,
        };
      },
    };

    // One port for both: WebSocket upgrades from the phone, and the pairing page for this PC only.
    const httpServer = http.createServer(createPairingHandler({ config, pairing, connectedPhones: () => sessions.size }));
    const wss = new WebSocketServer({
      server: httpServer,
      maxPayload: 64 * 1024,
      perMessageDeflate: false, // JPEG frames do not compress; deflate would only burn CPU
    });

    // Drops phones that vanished without closing (Wi-Fi off, app killed), so nothing leaks.
    const heartbeat = setInterval(() => {
      for (const ws of wss.clients) {
        const session = ws.session;
        if (!session) continue;
        if (!session.alive) {
          ws.terminate();
          continue;
        }
        session.alive = false;
        ws.ping();
      }
    }, HEARTBEAT_MS);

    wss.on('connection', (ws, req) => {
      const address = (req.socket.remoteAddress ?? '?').replace(/^::ffff:/, '');
      log.debug(`connection from ${address}`);
      ws.session = new Session(ws, address, ctx);
    });

    wss.once('listening', () => {
      resolve({
        close() {
          clearInterval(heartbeat);
          clearInterval(volumeTimer);
          volumeTimer = null;
          for (const ws of wss.clients) ws.terminate();
          return new Promise((done) =>
            wss.close(() => {
              httpServer.closeAllConnections();
              httpServer.close(() => done());
            }),
          );
        },
      });
    });

    wss.once('error', (err) => {
      clearInterval(heartbeat);
      reject(err);
    });

    httpServer.listen(config.port, config.host);
  });
}
